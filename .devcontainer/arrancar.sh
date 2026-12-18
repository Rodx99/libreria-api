#!/usr/bin/env sh
# Levanta PostgreSQL y la API cuando arranca el Codespace.
set -eu
cd "$(dirname "$0")/.."
# Docker dentro del contenedor puede tardar unos segundos en estar listo.
i=0
until docker info >/dev/null 2>&1; do
  i=$((i + 1))
  [ "$i" -ge 60 ] && { echo "Docker no arrancó." >&2; exit 1; }
  sleep 1
done
docker compose up -d --build
