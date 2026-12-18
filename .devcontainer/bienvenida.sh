#!/usr/bin/env sh
# Espera a que la API responda y muestra cómo probarla en Swagger.
set -eu
cd "$(dirname "$0")/.."
printf 'Esperando a que la API arranque (la primera vez tarda unos minutos)'
i=0
until curl -fsS http://localhost:8080/health >/dev/null 2>&1; do
  i=$((i + 1))
  if [ "$i" -ge 300 ]; then
    echo
    echo "La API no respondió. Revisa el log con: docker compose logs api" >&2
    exit 1
  fi
  printf '.'
  sleep 2
done
echo

if [ -n "${CODESPACE_NAME:-}" ]; then
  base="https://${CODESPACE_NAME}-8080.${GITHUB_CODESPACES_PORT_FORWARDING_DOMAIN}"
else
  base="http://localhost:8080"
fi
valor() { grep "^$1=" .env | cut -d= -f2-; }

cat <<FIN

Librería API lista.

  Swagger:  $base/swagger
  Admin:    admin@libreria.local / $(valor ADMIN_PASSWORD)
  Vendedor: vendedor@libreria.local / $(valor VENDEDOR_PASSWORD)

En Swagger, inicia sesión en POST /api/auth/login, copia el token y pégalo en Authorize.
Las contraseñas son aleatorias y solo existen en este Codespace (archivo .env).
FIN
