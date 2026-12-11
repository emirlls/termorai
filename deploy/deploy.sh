#!/usr/bin/env bash
# Ships Termorai to the production server from a developer machine (Git Bash on Windows, Linux or macOS).
#
#   deploy/deploy.sh setup              upload deploy/ and run server/app-setup.sh (once, and after changing it)
#   deploy/deploy.sh api                build the API and AI images on the server and restart the stack
#   deploy/deploy.sh web                build the web client here and publish it
#   deploy/deploy.sh all                api, then web (the default)
#   deploy/deploy.sh origin-cert FILE   install the Cloudflare Origin CA certificate (PEM) and reload nginx
#   deploy/deploy.sh rotate-secrets     new passwords and signing certificate (everyone signs in again)
#   deploy/deploy.sh status             containers, health and disk
#
# The working tree is shipped as it is (tracked plus untracked, non-ignored files); the image tag and the web
# release are named after the commit, with -dirty when there are uncommitted changes.
# Settings: DEPLOY_HOST (required), DEPLOY_PORT, DEPLOY_USER, DEPLOY_KEY, DEPLOY_WEB_HOST and DEPLOY_API_HOST
# (first setup only),
# WEB_DIR (path of the web client checkout, built with npm into dist/).
set -euo pipefail

API_REPO="$(cd "$(dirname "$0")/.." && pwd)"
WEB_REPO="${WEB_DIR:-$API_REPO/../termorai-ui}"
HOST="${DEPLOY_HOST:?set DEPLOY_HOST to the server address}"
PORT="${DEPLOY_PORT:-22}"
USER_NAME="${DEPLOY_USER:-tmadmin}"
KEY="${DEPLOY_KEY:-$HOME/.ssh/termorai_ed25519}"
# The known-hosts path is explicit: Git Bash's ssh derives its own home folder, which breaks on non-ASCII user names.
KNOWN_HOSTS=(-o UserKnownHostsFile="$HOME/.ssh/known_hosts")
SSH_OPTS=(-p "$PORT" -i "$KEY" -o IdentitiesOnly=yes -o ServerAliveInterval=30 "${KNOWN_HOSTS[@]}")

log() { printf '\n==> %s\n' "$*"; }
remote() { ssh "${SSH_OPTS[@]}" "$USER_NAME@$HOST" "$@"; }
upload() { scp -q -P "$PORT" -i "$KEY" -o IdentitiesOnly=yes "${KNOWN_HOSTS[@]}" "$1" "$USER_NAME@$HOST:$2"; }

revision() {
  local rev
  rev="$(git -C "$1" rev-parse --short=12 HEAD)"
  [[ -z "$(git -C "$1" status --porcelain)" ]] || rev="$rev-dirty"
  echo "$rev"
}

# Tracked and untracked-but-not-ignored files, so local build output and secrets never leave the machine.
pack() {
  (cd "$1" && git ls-files -z --cached --others --exclude-standard | tar --null -T - -czf "$2")
}

deploy_setup() {
  log "Uploading deploy/ and running app-setup.sh"
  local archive
  archive="$(mktemp)"
  tar -C "$API_REPO/deploy" -czf "$archive" .
  upload "$archive" /tmp/termorai-deploy.tar.gz
  rm -f "$archive"
  remote "set -e; rm -rf /tmp/termorai-deploy; mkdir -p /tmp/termorai-deploy
    tar -xzf /tmp/termorai-deploy.tar.gz -C /tmp/termorai-deploy
    sudo WEB_HOST='${DEPLOY_WEB_HOST:-}' API_HOST='${DEPLOY_API_HOST:-}' bash /tmp/termorai-deploy/server/app-setup.sh
    rm -rf /tmp/termorai-deploy /tmp/termorai-deploy.tar.gz"
}

deploy_api() {
  local tag archive
  tag="$(revision "$API_REPO")"
  log "API $tag: uploading sources"
  archive="$(mktemp)"
  pack "$API_REPO" "$archive"
  upload "$archive" "/tmp/termorai-api-$tag.tar.gz"
  rm -f "$archive"

  log "API $tag: building and starting on the server"
  remote "sudo bash -s -- '$tag'" <<'REMOTE'
set -euo pipefail
tag="$1"
app=/opt/termorai
src="$app/build/api-$tag"
rm -rf "$src" && mkdir -p "$src"
tar -xzf "/tmp/termorai-api-$tag.tar.gz" -C "$src"
rm -f "/tmp/termorai-api-$tag.tar.gz"

docker build -q -t "termorai-api:$tag" "$src" >/dev/null
docker build -q -t "termorai-ai:$tag" "$src/ai" >/dev/null
install -m 644 "$src/deploy/docker-compose.prod.yml" "$app/compose.yml"

# Migrations run on start-up and cannot be undone; keep a dump of the state before them. This script arrives
# on stdin, so nothing it starts may read stdin (docker compose exec would swallow the rest of the script).
if docker compose -f "$app/compose.yml" --env-file "$app/.env" ps --status running --services 2>/dev/null < /dev/null | grep -qx postgres; then
  /usr/local/sbin/termorai-backup < /dev/null
fi

# The models are pulled before the stack starts (a no-op when the volume already has them), so a new model in .env
# never leaves the AI service answering 503 behind a healthy-looking deploy.
model="$(grep '^LOCAL_LLM_MODEL=' "$app/.env" | cut -d= -f2-)"
embedding_model="$(grep '^LOCAL_EMBEDDING_MODEL=' "$app/.env" | cut -d= -f2-)"
docker compose -f "$app/compose.yml" --env-file "$app/.env" up -d --wait --wait-timeout 300 ollama < /dev/null
docker compose -f "$app/compose.yml" --env-file "$app/.env" exec -T ollama ollama pull "${model:-qwen3:1.7b}" < /dev/null
docker compose -f "$app/compose.yml" --env-file "$app/.env" exec -T ollama ollama pull "${embedding_model:-qwen3-embedding:0.6b}" < /dev/null

previous="$(grep '^API_TAG=' "$app/.env" | cut -d= -f2-)"
sed -i "s/^API_TAG=.*/API_TAG=$tag/" "$app/.env"
if ! docker compose -f "$app/compose.yml" --env-file "$app/.env" up -d --remove-orphans --wait --wait-timeout 600; then
  echo "the new API did not become healthy; its log:" >&2
  docker compose -f "$app/compose.yml" --env-file "$app/.env" logs --tail 80 api >&2
  echo "rolling back to $previous" >&2
  sed -i "s/^API_TAG=.*/API_TAG=$previous/" "$app/.env"
  docker compose -f "$app/compose.yml" --env-file "$app/.env" up -d --wait --wait-timeout 600 || true
  exit 1
fi

# Keep the three newest builds and images for rollbacks.
ls -1dt "$app"/build/api-* | tail -n +4 | xargs -r rm -rf
docker image ls termorai-api --format '{{.Tag}}' | grep -vx "$tag" | grep -vx latest | tail -n +3 \
  | xargs -r -I{} docker image rm "termorai-api:{}" >/dev/null || true
docker image prune -f >/dev/null
echo "API $tag is up: $(curl -fsS http://127.0.0.1:8080/health); AI: $(curl -s -o /dev/null -w '%{http_code}' http://127.0.0.1:8080/health/ready)"
REMOTE
}

deploy_web() {
  local tag archive
  tag="$(revision "$WEB_REPO")"
  log "Web $tag: building"
  (cd "$WEB_REPO" && npm ci --no-audit --no-fund && npm run build)

  log "Web $tag: publishing"
  archive="$(mktemp)"
  tar -C "$WEB_REPO/dist" -czf "$archive" .
  upload "$archive" "/tmp/termorai-web-$tag.tar.gz"
  rm -f "$archive"
  remote "sudo bash -s -- '$tag'" <<'REMOTE'
set -euo pipefail
tag="$1"
web=/var/www/termorai
release="$web/releases/$tag"
rm -rf "$release" && mkdir -p "$release"
tar -xzf "/tmp/termorai-web-$tag.tar.gz" -C "$release"
rm -f "/tmp/termorai-web-$tag.tar.gz"
# Tabs opened before this deploy still run an older build and lazily load its page chunks; without them the
# page fails. Keep the chunks of builds from the last 30 days next to the new ones: names carry a content hash,
# so they never clash. -p keeps the build time, so carried files still age out.
for old in "$web"/releases/*/assets; do
  [ "$old" = "$release/assets" ] && continue
  find "$old" -type f -mtime -30 -exec cp -p --update=none -t "$release/assets" {} +
done
chmod -R a+rX "$release"
# Swap the symlink in one rename so no request sees a half-published release.
ln -sfn "$release" "$web/current.new" && mv -T "$web/current.new" "$web/current"
ls -1dt "$web"/releases/* | tail -n +6 | xargs -r rm -rf
echo "web $tag is live"
REMOTE
}

deploy_origin_cert() {
  local file="${1:?usage: deploy.sh origin-cert FILE}"
  grep -q 'BEGIN CERTIFICATE' "$file" || { echo "$file is not a PEM certificate" >&2; exit 1; }
  upload "$file" /tmp/termorai-origin.pem
  remote 'set -e
    key=/etc/ssl/termorai/origin.key
    # The certificate must belong to the key generated on the server.
    if [ "$(sudo openssl x509 -noout -pubkey -in /tmp/termorai-origin.pem | sha256sum)" != "$(sudo openssl pkey -pubout -in $key | sha256sum)" ]; then
      echo "the certificate does not match the server key (was it made from origin.csr?)" >&2; rm -f /tmp/termorai-origin.pem; exit 1
    fi
    sudo install -m 644 /tmp/termorai-origin.pem /etc/ssl/termorai/origin.pem
    rm -f /tmp/termorai-origin.pem
    sudo nginx -t && sudo systemctl reload nginx
    sudo openssl x509 -noout -subject -issuer -enddate -in /etc/ssl/termorai/origin.pem'
}

deploy_status() {
  remote 'sudo docker compose -f /opt/termorai/compose.yml --env-file /opt/termorai/.env ps
    echo; echo "health: $(curl -fsS http://127.0.0.1:8080/health || echo unreachable)"
    echo "ai:     $(curl -s -o /dev/null -w "%{http_code}" http://127.0.0.1:8080/health/ready)"
    echo "web:    $(readlink /var/www/termorai/current)"
    echo; free -h | head -2; df -h / | tail -1'
}

case "${1:-all}" in
  setup) deploy_setup ;;
  api) deploy_api ;;
  web) deploy_web ;;
  all) deploy_api; deploy_web ;;
  origin-cert) deploy_origin_cert "${2:-}" ;;
  rotate-secrets) remote 'sudo /usr/local/sbin/termorai-rotate-secrets' ;;
  status) deploy_status ;;
  *) sed -n '2,15p' "$0" >&2; exit 2 ;;
esac
