#!/usr/bin/env bash
# Prepares the server to run Termorai (after bootstrap.sh). Run as root from a directory that holds the
# contents of deploy/ (deploy.sh setup uploads it and runs this). Every step is idempotent; secrets and keys
# that already exist are never replaced.
#
#   WEB_HOST, API_HOST (required the first time)  host names of the web client and the API, e.g.
#                                        WEB_HOST=termorai.example.com.tr API_HOST=termorai-api.example.com.tr;
#                                        kept in .env afterwards. Keep both one level below the Cloudflare zone:
#                                        the free edge certificate covers *.zone only, not *.*.zone.
#   /opt/termorai/.env                   generated secrets (0600); SMTP settings are filled in by termorai-smtp
#   /opt/termorai/compose.yml            deploy/docker-compose.prod.yml
#   /opt/termorai/secrets/openiddict.pfx token signing/encryption certificate (owned by the API's user)
#   /opt/termorai/data/blobs             contract files and their extracted page text
#   /opt/termorai/data/keys              ASP.NET data-protection keys (password-reset links survive redeploys)
#   /etc/ssl/termorai/origin.{key,csr}   key and CSR for the Cloudflare Origin CA certificate
#   /etc/ssl/termorai/origin.pem         that certificate (self-signed placeholder until it is installed)
#   /var/www/termorai/current            the web client release nginx serves
set -euo pipefail

HERE="$(cd "$(dirname "$0")" && pwd)"   # deploy/server
DEPLOY_ROOT="$(cd "$HERE/.." && pwd)" # deploy
APP_DIR=/opt/termorai
WEB_DIR=/var/www/termorai
TLS_DIR=/etc/ssl/termorai
APP_UID=1654 # the unprivileged user of the .NET runtime image

log() { printf '\n==> %s\n' "$*"; }
[[ $EUID -eq 0 ]] || { echo "run as root (sudo)" >&2; exit 1; }
secret() { openssl rand -hex 24; }

HOST_NAME='^[a-z0-9]([a-z0-9-]*[a-z0-9])?(\.[a-z0-9]([a-z0-9-]*[a-z0-9])?)+$'
for name in WEB_HOST API_HOST; do
  if [[ -z "${!name:-}" && -f "$APP_DIR/.env" ]]; then
    printf -v "$name" '%s' "$(grep "^$name=" "$APP_DIR/.env" | cut -d= -f2- || true)"
  fi
  [[ "${!name:-}" =~ $HOST_NAME ]] \
    || { echo "set WEB_HOST and API_HOST (for example WEB_HOST=termorai.example.com.tr API_HOST=termorai-api.example.com.tr)" >&2; exit 1; }
done
[[ "$WEB_HOST" != "$API_HOST" ]] || { echo "WEB_HOST and API_HOST must differ" >&2; exit 1; }

log "Packages"
DEBIAN_FRONTEND=noninteractive apt-get -o DPkg::Lock::Timeout=600 install -y -q nginx openssl >/dev/null

log "Directories"
install -d -m 755 "$APP_DIR" "$APP_DIR/data" "$WEB_DIR" "$WEB_DIR/releases"
install -d -m 700 "$APP_DIR/secrets" "$APP_DIR/backups" "$APP_DIR/build"
install -d -m 750 -o "$APP_UID" -g "$APP_UID" "$APP_DIR/data/blobs" "$APP_DIR/data/keys"
install -m 644 "$DEPLOY_ROOT/docker-compose.prod.yml" "$APP_DIR/compose.yml"

log "Secrets ($APP_DIR/.env)"
if [[ ! -f "$APP_DIR/.env" ]]; then
  umask 077
  # Hex only: the values end up in connection strings and command lines without any quoting.
  # The admin password also has to satisfy ABP's policy (upper, lower, digit, symbol).
  cat > "$APP_DIR/.env" <<ENV
WEB_HOST=$WEB_HOST
API_HOST=$API_HOST
POSTGRES_PASSWORD=$(secret)
OPENIDDICT_CERT_PASSWORD=$(secret)
ADMIN_EMAIL=admin@$WEB_HOST
ADMIN_PASSWORD=Tm-$(openssl rand -hex 10)-X9
MAIL_FROM_ADDRESS=noreply@$WEB_HOST
SMTP_HOST=
SMTP_PORT=587
SMTP_USERNAME=
SMTP_PASSWORD=
LOCAL_LLM_MODEL=qwen3:1.7b
LOCAL_LLM_THINK=false
LOCAL_EMBEDDING_MODEL=qwen3-embedding:0.6b
LOCAL_LLM_NUM_THREAD=4
OLLAMA_CPUS=4
OLLAMA_MEMORY_LIMIT=6g
API_TAG=latest
ENV
  umask 022
  echo "generated; the first admin password is in ADMIN_PASSWORD"
else
  for name in WEB_HOST API_HOST; do
    grep -q "^$name=" "$APP_DIR/.env" || echo "$name=${!name}" >> "$APP_DIR/.env"
  done
  echo "kept the existing file"
fi
chmod 600 "$APP_DIR/.env"

log "OpenIddict certificate"
if [[ ! -f "$APP_DIR/secrets/openiddict.pfx" ]]; then
  pass="$(grep '^OPENIDDICT_CERT_PASSWORD=' "$APP_DIR/.env" | cut -d= -f2-)"
  work="$(mktemp -d)"
  # One certificate signs and encrypts tokens, so it needs both key usages. Valid for two years.
  openssl req -x509 -newkey rsa:3072 -sha256 -days 730 -nodes -subj "/CN=Termorai OpenIddict" \
    -addext "keyUsage=critical,digitalSignature,keyEncipherment" \
    -keyout "$work/key.pem" -out "$work/cert.pem" 2>/dev/null
  CERT_PASS="$pass" openssl pkcs12 -export -inkey "$work/key.pem" -in "$work/cert.pem" \
    -out "$APP_DIR/secrets/openiddict.pfx" -passout env:CERT_PASS
  rm -rf "$work"
  echo "created; expires $(date -d '+730 days' +%F)"
fi
chown "$APP_UID:$APP_UID" "$APP_DIR/secrets/openiddict.pfx"
chmod 400 "$APP_DIR/secrets/openiddict.pfx"

log "Origin TLS key and certificate request"
install -d -m 755 "$TLS_DIR"
if [[ ! -f "$TLS_DIR/origin.key" ]]; then
  openssl req -new -newkey rsa:2048 -nodes -subj "/CN=$WEB_HOST" \
    -addext "subjectAltName=DNS:$WEB_HOST,DNS:$API_HOST" \
    -keyout "$TLS_DIR/origin.key" -out "$TLS_DIR/origin.csr" 2>/dev/null
fi
chmod 600 "$TLS_DIR/origin.key"
if [[ ! -f "$TLS_DIR/origin.pem" ]]; then
  # Lets nginx start before the Cloudflare certificate is installed (deploy.sh origin-cert).
  openssl x509 -req -days 30 -in "$TLS_DIR/origin.csr" -signkey "$TLS_DIR/origin.key" \
    -copy_extensions copy -out "$TLS_DIR/origin.pem" 2>/dev/null
  echo "placeholder certificate in place; install the Cloudflare Origin CA certificate for this CSR:"
  cat "$TLS_DIR/origin.csr"
fi

log "Web client directory"
if [[ ! -e "$WEB_DIR/current" ]]; then
  install -d -m 755 "$WEB_DIR/releases/initial"
  echo '<!doctype html><title>Termorai</title><p>Termorai is being deployed.</p>' > "$WEB_DIR/releases/initial/index.html"
  ln -sfn "$WEB_DIR/releases/initial" "$WEB_DIR/current"
fi

log "Helper scripts"
install -m 755 "$HERE/cloudflare-sync.sh" /usr/local/sbin/termorai-cloudflare-sync
install -m 755 "$HERE/backup.sh" /usr/local/sbin/termorai-backup
install -m 755 "$HERE/bootstrap.sh" /usr/local/sbin/termorai-bootstrap
install -m 755 "$HERE/rotate-secrets.sh" /usr/local/sbin/termorai-rotate-secrets
install -m 755 "$HERE/smtp-setup.sh" /usr/local/sbin/termorai-smtp
install -m 755 "$HERE/evaluate.sh" /usr/local/sbin/termorai-evaluate
cat > /etc/cron.d/termorai <<'CRON'
# Daily database and contract file backup; weekly refresh of Cloudflare's address ranges (firewall + real client IP).
SHELL=/bin/bash
PATH=/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin
30 3 * * * root /usr/local/sbin/termorai-backup >> /var/log/termorai-backup.log 2>&1
17 5 * * 1 root /usr/local/sbin/termorai-cloudflare-sync >> /var/log/termorai-cloudflare-sync.log 2>&1
CRON
chmod 644 /etc/cron.d/termorai

log "nginx ($WEB_HOST, $API_HOST)"
render() { sed -e "s/__WEB_HOST__/$WEB_HOST/g" -e "s/__API_HOST__/$API_HOST/g" "$1" > "$2"; chmod 644 "$2"; }
render "$HERE/nginx/termorai.conf" /etc/nginx/sites-available/termorai.conf
render "$HERE/nginx/termorai-tls.conf" /etc/nginx/snippets/termorai-tls.conf
render "$HERE/nginx/termorai-web-headers.conf" /etc/nginx/snippets/termorai-web-headers.conf
render "$HERE/nginx/termorai-api-headers.conf" /etc/nginx/snippets/termorai-api-headers.conf
render "$HERE/nginx/termorai-proxy.conf" /etc/nginx/snippets/termorai-proxy.conf
ln -sfn /etc/nginx/sites-available/termorai.conf /etc/nginx/sites-enabled/termorai.conf
rm -f /etc/nginx/sites-enabled/default
sed -i 's/^\s*#\s*server_tokens off;/\tserver_tokens off;/' /etc/nginx/nginx.conf

log "Cloudflare ranges: firewall and real client IP"
/usr/local/sbin/termorai-cloudflare-sync

nginx -t
systemctl enable --now nginx >/dev/null
systemctl reload nginx

log "Done"
echo "Next: deploy.sh api (the first start downloads the model, ~2.5 GB). E-mail: sudo termorai-smtp (interactive)."
