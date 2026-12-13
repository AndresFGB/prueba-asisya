#!/usr/bin/env bash
# Verificación del sistema desplegado con Docker Compose:
# R14NF, R15NF, R03NF, R04NF, R09NF, R32NF, R40NF, R41F y R07NF.
#
# DETIENE LA BASE DE DATOS y agota el límite del inicio de sesión: ejecútela en un proyecto de
# compose desechable. Desde la raíz del repositorio, con el sistema ya levantado:
#
#   COMPOSE_PROJECT_NAME=catalog-pruebas bash docker/pruebas/verificar-despliegue.sh
#
# WEB_URL indica dónde escucha la entrada (por defecto http://localhost:8080).
# Requiere curl y lee el usuario y la contraseña del administrador de .env.
set -u

WEB_URL=${WEB_URL:-http://localhost:8080}
valor() { grep "^$1=" .env | head -n1 | cut -d= -f2- | tr -d '\r'; }
codigo() { curl -s -o /dev/null -w '%{http_code}' "$@"; }
fallos=0
comprobar() { # descripción, obtenido, esperado
  if [ "$2" = "$3" ]; then echo "OK   $1: $2"; else echo "FAIL $1: obtenido $2, esperado $3"; fallos=$((fallos + 1)); fi
}
esperar_salud() {
  local intento
  for intento in $(seq 60); do [ "$(codigo "$WEB_URL/api/health")" = 200 ] && return 0; sleep 1; done
  return 1
}

esperar_salud || { echo "La API no responde en $WEB_URL"; exit 1; }

echo "== Arranque (R14NF, R15NF, R41F)"
comprobar "SPA" "$(codigo "$WEB_URL/")" 200
comprobar "Ruta de la SPA sin archivo" "$(codigo "$WEB_URL/products")" 200
comprobar "Documentación de la API" "$(codigo -L "$WEB_URL/api/swagger")" 200
comprobar "Imagen de categoría" "$(codigo "$WEB_URL/img/categorias/cloud.svg")" 200
token=$(curl -s "$WEB_URL/api/auth/login" -H 'Content-Type: application/json' \
  -d "{\"userName\":\"$(valor Admin__UserName)\",\"password\":\"$(valor Admin__Password)\"}" |
  sed -n 's/.*"accessToken":"\([^"]*\)".*/\1/p')
comprobar "Inicio de sesión del administrador sembrado" "$([ -n "$token" ] && echo con-token || echo sin-token)" con-token

echo "== Contrato sin entidades del Dominio (R07NF)"
esquemas=$(curl -s "$WEB_URL/api/openapi/v1.json" | tr -d ' \n\r' | grep -oE '"(Product|Category|Supplier|User|BulkLoad)":\{' | wc -l | tr -d ' ')
comprobar "Esquemas OpenAPI con nombre de entidad" "$esquemas" 0

echo "== Contraseña con hash (R09NF)"
hash=$(docker compose exec -T db sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB" -tAc "SELECT \"PasswordHash\" FROM \"Users\""' | tr -d '\r')
comprobar "Usuarios" "$(echo "$hash" | grep -c .)" 1
comprobar "La columna no contiene la contraseña" "$(echo "$hash" | grep -cF "$(valor Admin__Password)")" 0
comprobar "Formato de ASP.NET Core Identity v3 (PBKDF2 con sal)" "${hash:0:2}" AQ

echo "== Tres réplicas (R03NF, R04NF)"
docker compose up -d --scale api=3 >/dev/null 2>&1
docker compose restart web >/dev/null 2>&1
esperar_salud
respuestas=$(for _ in $(seq 100); do
  curl -s -o /dev/null -D - -H "Authorization: Bearer $token" "$WEB_URL/api/products/bulk-loads/999999" |
    tr -d '\r' | awk '/^HTTP/{estado=$2} /^X-Upstream/{replica=$2} END{print estado, replica}'
done)
# 404 significa que el token se aceptó y la carga no existe.
comprobar "Peticiones aceptadas con el mismo token" "$(echo "$respuestas" | grep -c '^404 ')" 100
comprobar "Réplicas que atendieron" "$(echo "$respuestas" | awk '{print $2}' | sort -u | grep -c .)" 3
echo "$respuestas" | awk '{print $2}' | sort | uniq -c

echo "== Límite de tasa (R40NF)"
login=$(for ruta in login LOGIN login/ Login login login login login login login; do
  codigo "$WEB_URL/api/auth/$ruta" -H 'Content-Type: application/json' -d '{"userName":"x","password":"y"}'
  echo
done)
comprobar "Inicios de sesión rechazados con 429, de 10" "$(echo "$login" | grep -c 429)" 5
# Un solo proceso: lanzar 200 procesos curl puede ser tan lento que no supere el ritmo permitido.
rafaga=$(curl -s --parallel --parallel-max 100 -o /dev/null -w '%{http_code}\n' "$WEB_URL/api/health?n=[1-200]" | tr -d '\r')
comprobar "La ráfaga de 200 recibe algún 429" "$(echo "$rafaga" | grep -q 429 && echo sí || echo no)" sí
echo "$rafaga" | sort | uniq -c
sleep 5

echo "== Caída de la base de datos (R32NF)"
docker compose stop db >/dev/null 2>&1
comprobar "health sin base" "$(codigo "$WEB_URL/api/health")" 503
comprobar "listado sin base" "$(codigo "$WEB_URL/api/products")" 503
docker compose start db >/dev/null 2>&1
esperar_salud
sleep 2
comprobar "health al volver" "$(codigo "$WEB_URL/api/health")" 200
comprobar "listado al volver" "$(codigo "$WEB_URL/api/products")" 200
reinicios=$(for c in $(docker compose ps -q api); do docker inspect -f '{{.RestartCount}}' "$c"; done | awk '{s+=$1} END{print s}')
comprobar "Reinicios de la API" "$reinicios" 0

echo "== $fallos comprobación(es) fallida(s)"
[ "$fallos" -eq 0 ]
