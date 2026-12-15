#!/usr/bin/env bash
# Sandbox de UAT (ARQ-01): levanta la API de retención (.NET, 127.0.0.1:5080) y la web (Node, 127.0.0.1:3000)
# como procesos locales, sin Docker. Requiere .NET SDK 10 y Node >= 24. Detener con Ctrl+C.
set -euo pipefail
RAIZ="$(cd "$(dirname "$0")/.." && pwd)"
cd "$RAIZ"
[ -f .env ] || cp .env.example .env
set -a; . ./.env; set +a
mkdir -p datos
command -v dotnet >/dev/null || { echo "Falta .NET SDK 10"; exit 1; }
command -v node >/dev/null || { echo "Falta Node 24 o superior"; exit 1; }
[ -d web/node_modules ] || (cd web && npm ci)

(cd api/src/Retencion.Api && TRAZA_SQLITE="$RAIZ/${TRAZA_SQLITE:-datos/traza.db}" dotnet run --no-launch-profile) &
API_PID=$!
trap 'kill $API_PID 2>/dev/null || true' EXIT INT TERM

for i in $(seq 1 60); do
  curl -s -o /dev/null "${RETENCION_API_URL:-http://127.0.0.1:5080}/" && break
  sleep 1
done
echo "Web en http://127.0.0.1:${WEB_PUERTO:-3000}"
(cd web && npm start)
