#!/usr/bin/env bash
# Base setup of a fresh Ubuntu 24.04 server for Termorai. Run as root, in two phases:
#
#   base      updates, timezone, swap, admin user (gets root's SSH keys, passwordless sudo), firewall
#             (keeps the SSH port sshd really uses open), fail2ban, automatic security updates, Docker.
#             Root and password logins still work.
#   lockdown  SSH: keys only, no root login, only the admin user. The SSH port is not changed. Run it only
#             after `ssh -p PORT <ADMIN_USER>@<server> sudo true` works from a new terminal.
#   status    prints what is in place.
#
# Examples (from the machine that can reach the server):
#   ssh -p PORT root@SERVER 'bash -s -- base' < deploy/server/bootstrap.sh
#   ssh -p PORT ADMIN@SERVER 'sudo bash -s -- lockdown' < deploy/server/bootstrap.sh
#
# Settings (environment variables): ADMIN_USER (tmadmin), TIMEZONE (Europe/Istanbul), SWAP_SIZE (4G: the local model needs headroom; 0 skips),
# SSH_PORT (detected).
# Every step is idempotent; running a phase again is safe.
set -euo pipefail

ADMIN_USER="${ADMIN_USER:-tmadmin}"
TIMEZONE="${TIMEZONE:-Europe/Istanbul}"
SWAP_SIZE="${SWAP_SIZE:-4G}"
SSHD_DROPIN=/etc/ssh/sshd_config.d/00-termorai.conf

log() { printf '\n==> %s\n' "$*"; }
fail() { printf '\nERROR: %s\n' "$*" >&2; exit 1; }

require_root() { [[ $EUID -eq 0 ]] || fail "run as root (or with sudo)"; }

require_ubuntu() {
  # shellcheck source=/dev/null
  . /etc/os-release
  [[ "${ID:-}" == ubuntu ]] || fail "Ubuntu expected, found ${ID:-unknown}"
}

# Every port sshd may be listening on: the one this session came in on (it certainly works), the sshd
# configuration and the systemd socket (Ubuntu 24.04 can socket-activate ssh). Providers often move SSH
# off 22, so the firewall must never assume it. SSH_PORT overrides the detection.
ssh_ports() {
  if [[ -n "${SSH_PORT:-}" ]]; then echo "$SSH_PORT"; return; fi
  {
    [[ -n "${SSH_CONNECTION:-}" ]] && awk '{print $4}' <<<"$SSH_CONNECTION"
    sshd -T 2>/dev/null | awk '$1 == "port" {print $2}'
    if systemctl is-enabled --quiet ssh.socket 2>/dev/null || systemctl is-active --quiet ssh.socket 2>/dev/null; then
      systemctl show -p Listen --value ssh.socket | grep -oE '[0-9]+ \(Stream\)' | awk '{print $1}'
    fi
  } | { grep -E '^[0-9]+$' || true; } | sort -un | tr '\n' ' ' | sed 's/ $//'
}

# A fresh VPS often runs unattended-upgrades right after boot; wait for its lock instead of failing.
APT_OPTS=(-y -q -o DPkg::Lock::Timeout=600 -o Dpkg::Options::=--force-confdef -o Dpkg::Options::=--force-confold)

apt_install() {
  DEBIAN_FRONTEND=noninteractive apt-get "${APT_OPTS[@]}" install "$@"
}

phase_base() {
  require_root
  require_ubuntu
  [[ -s /root/.ssh/authorized_keys ]] || fail "/root/.ssh/authorized_keys is empty; add your SSH key first"

  log "System updates"
  apt-get -o DPkg::Lock::Timeout=600 update -q
  DEBIAN_FRONTEND=noninteractive apt-get "${APT_OPTS[@]}" upgrade
  apt_install ca-certificates curl gnupg ufw fail2ban python3-systemd unattended-upgrades

  log "Timezone: $TIMEZONE"
  timedatectl set-timezone "$TIMEZONE"

  if [[ "$SWAP_SIZE" == 0 ]]; then
    log "Swap: skipped (SWAP_SIZE=0)"
  else
    local existing
    existing="$(swapon --show=NAME --noheadings | grep -vx /swapfile | paste -sd ' ' || true)"
    if [[ -n "$existing" ]]; then
      # Many provider images ship their own swap (/swap.img); a second file would only take disk space.
      log "Swap: keeping the existing $existing"
    else
      log "Swap: $SWAP_SIZE"
      if ! swapon --show=NAME --noheadings | grep -qx /swapfile; then
        [[ -f /swapfile ]] || fallocate -l "$SWAP_SIZE" /swapfile
        chmod 600 /swapfile
        mkswap /swapfile >/dev/null
        swapon /swapfile
      fi
      grep -q '^/swapfile ' /etc/fstab || echo '/swapfile none swap sw 0 0' >> /etc/fstab
    fi
    # Use RAM first; swap is a safety net against out-of-memory kills, not extra memory.
    echo 'vm.swappiness=10' > /etc/sysctl.d/99-termorai.conf
    sysctl -q -p /etc/sysctl.d/99-termorai.conf
  fi

  log "Admin user: $ADMIN_USER"
  id "$ADMIN_USER" &>/dev/null || adduser --disabled-password --gecos "" "$ADMIN_USER"
  usermod -aG sudo "$ADMIN_USER"
  local keys="/home/$ADMIN_USER/.ssh/authorized_keys"
  install -d -m 700 -o "$ADMIN_USER" -g "$ADMIN_USER" "/home/$ADMIN_USER/.ssh"
  # Merge, never replace: keys added to the admin user later survive a re-run. (The admin file does not
  # exist on the first run; an `if` keeps that from failing the pipeline under pipefail.)
  # Keys pasted from Windows can end in CR; strip it so the lines stay clean and deduplicate properly.
  {
    cat /root/.ssh/authorized_keys
    if [[ -f "$keys" ]]; then cat "$keys"; fi
  } | tr -d '\r' | grep -v '^[[:space:]]*$' | sort -u > "$keys.new"
  install -m 600 -o "$ADMIN_USER" -g "$ADMIN_USER" "$keys.new" "$keys"
  rm -f "$keys.new"
  # The account has no password (key-only), so sudo cannot ask for one.
  echo "$ADMIN_USER ALL=(ALL) NOPASSWD:ALL" > "/etc/sudoers.d/90-$ADMIN_USER"
  chmod 440 "/etc/sudoers.d/90-$ADMIN_USER"
  visudo -cqf "/etc/sudoers.d/90-$ADMIN_USER" || fail "invalid sudoers file"

  local ports
  ports="$(ssh_ports)"
  [[ -n "$ports" ]] || fail "could not detect the SSH port; set SSH_PORT and run again"
  if [[ -n "${SSH_CONNECTION:-}" ]]; then
    local current
    current="$(awk '{print $4}' <<<"$SSH_CONNECTION")"
    [[ " $ports " == *" $current "* ]] || fail "this session's port $current is not in [$ports]; refusing to enable the firewall"
  fi

  log "Firewall (ufw): SSH on $ports, HTTP, HTTPS"
  ufw default deny incoming >/dev/null
  ufw default allow outgoing >/dev/null
  for port in $ports; do ufw allow "$port/tcp" comment 'SSH' >/dev/null; done
  ufw allow 80/tcp >/dev/null
  ufw allow 443/tcp >/dev/null
  ufw allow 443/udp >/dev/null # HTTP/3
  ufw --force enable >/dev/null

  log "fail2ban (SSH on $ports)"
  # Bans must block the port sshd really uses, not the default "ssh" (22).
  cat > /etc/fail2ban/jail.d/termorai-sshd.local <<EOF
[sshd]
enabled  = true
port     = ${ports// /,}
backend  = systemd
maxretry = 5
findtime = 10m
bantime  = 1h
EOF
  systemctl enable --now fail2ban >/dev/null
  systemctl restart fail2ban

  log "Automatic security updates"
  cat > /etc/apt/apt.conf.d/20auto-upgrades <<'EOF'
APT::Periodic::Update-Package-Lists "1";
APT::Periodic::Unattended-Upgrade "1";
APT::Periodic::AutocleanInterval "7";
EOF
  # Kernel and libc fixes need a reboot; do it at night instead of never. Containers come back on their own.
  cat > /etc/apt/apt.conf.d/52termorai-unattended <<'EOF'
Unattended-Upgrade::Automatic-Reboot "true";
Unattended-Upgrade::Automatic-Reboot-Time "04:30";
Unattended-Upgrade::Remove-Unused-Dependencies "true";
EOF
  systemctl enable --now unattended-upgrades >/dev/null

  log "Docker Engine + Compose (official repository)"
  if ! command -v docker >/dev/null; then
    install -m 0755 -d /etc/apt/keyrings
    curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o /etc/apt/keyrings/docker.asc
    chmod a+r /etc/apt/keyrings/docker.asc
    # shellcheck source=/dev/null
    . /etc/os-release
    echo "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/docker.asc] https://download.docker.com/linux/ubuntu ${VERSION_CODENAME} stable" \
      > /etc/apt/sources.list.d/docker.list
    apt-get -o DPkg::Lock::Timeout=600 update -q
    apt_install docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
  fi
  # Cap container logs so they cannot fill the disk; keep containers running while dockerd restarts.
  install -d -m 755 /etc/docker
  cat > /etc/docker/daemon.json <<'EOF'
{
  "log-driver": "json-file",
  "log-opts": { "max-size": "10m", "max-file": "3" },
  "live-restore": true
}
EOF
  systemctl enable docker >/dev/null
  systemctl restart docker
  usermod -aG docker "$ADMIN_USER"

  log "Done. Next: from a NEW terminal run  ssh $ADMIN_USER@<server> sudo true  and, if it works, the lockdown phase."
  print_status
}

phase_lockdown() {
  require_root
  [[ -s "/home/$ADMIN_USER/.ssh/authorized_keys" ]] || fail "$ADMIN_USER has no SSH keys; run the base phase first"
  id -nG "$ADMIN_USER" | grep -qw sudo || fail "$ADMIN_USER is not in the sudo group"

  log "SSH: keys only, no root login, only $ADMIN_USER"
  # sshd uses the first value it reads; 00- sorts before cloud-init's 50-cloud-init.conf.
  cat > "$SSHD_DROPIN" <<EOF
PermitRootLogin no
PasswordAuthentication no
KbdInteractiveAuthentication no
PubkeyAuthentication yes
AuthenticationMethods publickey
MaxAuthTries 3
X11Forwarding no
AllowUsers $ADMIN_USER
EOF
  chmod 644 "$SSHD_DROPIN"
  if ! sshd -t; then
    rm -f "$SSHD_DROPIN"
    fail "sshd rejected the configuration; nothing changed"
  fi
  # The port is left exactly as the provider configured it. reload keeps open sessions; restart covers a
  # socket-activated sshd that is not running yet.
  systemctl reload-or-restart ssh
  log "Done. Open sessions stay connected; new logins need the admin user and a key."
  print_status
}

print_status() {
  log "Status"
  . /etc/os-release
  echo "OS:          ${PRETTY_NAME}"
  echo "Timezone:    $(timedatectl show -p Timezone --value)"
  echo "Swap:        $(swapon --show=NAME,SIZE --noheadings | tr '\n' ' ')"
  echo "Admin user:  $(id "$ADMIN_USER" 2>/dev/null || echo missing)"
  echo "SSH ports:   $(ssh_ports)"
  echo "SSH:         $(sshd -T 2>/dev/null | grep -E '^(permitrootlogin|passwordauthentication|allowusers) ' | tr '\n' ' ')"
  echo "Firewall:    $(ufw status | head -1)"
  ufw status | grep -E 'ALLOW' | sed 's/^/             /'
  echo "fail2ban:    $(systemctl is-active fail2ban) ($(fail2ban-client status sshd 2>/dev/null | grep -E 'Currently banned' | tr -s ' \t' ' ' | sed 's/^ *//'))"
  echo "Auto update: $(systemctl is-active unattended-upgrades)"
  echo "Docker:      $(docker --version 2>/dev/null || echo missing); $(docker compose version 2>/dev/null || echo 'compose missing')"
}

case "${1:-}" in
  base) phase_base ;;
  lockdown) phase_lockdown ;;
  status) require_root; print_status ;;
  *) echo "usage: $0 base|lockdown|status" >&2; exit 2 ;;
esac
