#!/usr/bin/env sh
# Crea un .env con secretos aleatorios para desarrollo local.
set -eu
cd "$(dirname "$0")"
[ -e .env ] && { echo ".env ya existe; no lo sobrescribo."; exit 0; }
secreto() { openssl rand -hex "$1"; }
umask 077
cat > .env <<FIN
POSTGRES_PASSWORD=$(secreto 16)
JWT_KEY=$(secreto 32)
ADMIN_PASSWORD=$(secreto 10)
VENDEDOR_PASSWORD=$(secreto 10)
FIN
echo ".env creado."
