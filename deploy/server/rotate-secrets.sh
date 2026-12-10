#!/usr/bin/env bash
# Replaces every generated secret of the running stack: the PostgreSQL password, the seed admin password (used
# only when the admin user is first created) and the OpenIddict signing certificate. Data is kept. Tokens signed
# with the old certificate stop working, so everyone signs in once more. SMTP settings and other hand-edited
# values in .env are left alone. Use it when secrets may have leaked, and to renew the certificate before it
# expires. Run as root.
set -euo pipefail

APP_DIR=/opt/termorai
ENV_FILE="$APP_DIR/.env"
PFX="$APP_DIR/secrets/openiddict.pfx"
APP_UID=1654
compose=(docker compose -f "$APP_DIR/compose.yml" --env-file "$ENV_FILE")

log() { printf '\n==> %s\n' "$*"; }
[[ $EUID -eq 0 ]] || { echo "run as root (sudo)" >&2; exit 1; }
secret() { openssl rand -hex 24; }
set_value() { # KEY VALUE FILE
  if grep -q "^$1=" "$3"; then sed -i "s|^$1=.*|$1=$2|" "$3"; else echo "$1=$2" >> "$3"; fi
}

work="$(mktemp -d /root/termorai-rotate.XXXXXX)"
cp -a "$ENV_FILE" "$work/old.env"
cp -a "$PFX" "$work/old.pfx"
cp -a "$ENV_FILE" "$work/new.env"
trap 'echo >&2; echo "FAILED. Old .env and certificate: $work/old.*; the new values: $work/new.env. PostgreSQL may already use the new password." >&2' ERR

postgres_password="$(secret)"
cert_password="$(secret)"
set_value POSTGRES_PASSWORD "$postgres_password" "$work/new.env"
set_value OPENIDDICT_CERT_PASSWORD "$cert_password" "$work/new.env"
set_value ADMIN_PASSWORD "Tm-$(openssl rand -hex 10)-X9" "$work/new.env"

# The container only reads the password when its data directory is first created, so the user inside it is
# changed first. The new value goes through stdin, never onto a command line of the host.
log "PostgreSQL password"
printf "ALTER USER termorai WITH PASSWORD '%s';\n" "$postgres_password" \
  | "${compose[@]}" exec -T postgres psql -q -v ON_ERROR_STOP=1 -U termorai -d termorai

log "OpenIddict certificate"
openssl req -x509 -newkey rsa:3072 -sha256 -days 730 -nodes -subj "/CN=Termorai OpenIddict" \
  -addext "keyUsage=critical,digitalSignature,keyEncipherment" \
  -keyout "$work/key.pem" -out "$work/cert.pem" 2>/dev/null
CERT_PASS="$cert_password" openssl pkcs12 -export -inkey "$work/key.pem" -in "$work/cert.pem" \
  -out "$work/new.pfx" -passout env:CERT_PASS
install -m 400 -o "$APP_UID" -g "$APP_UID" "$work/new.pfx" "$PFX"
install -m 600 "$work/new.env" "$ENV_FILE"

# Every service whose settings changed is recreated (volumes stay).
log "Restarting the stack"
"${compose[@]}" up -d --wait --wait-timeout 600
echo "health: $(curl -fsS http://127.0.0.1:8080/health)"

trap - ERR
rm -rf "$work"
log "Done. Certificate valid until $(date -d '+730 days' +%F); everyone has to sign in again."
