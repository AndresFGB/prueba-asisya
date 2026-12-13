#!/usr/bin/env bash
# R27NF: el pico de memoria de la API con 1.000.000 de registros difiere en menos del 20 % del pico
# con 100.000, al generar, importar y exportar.
#
# BORRA LOS PRODUCTOS: ejecútela en un proyecto de compose desechable. Desde la raíz del repositorio,
# con el sistema ya levantado:
#
#   COMPOSE_PROJECT_NAME=catalog-pruebas bash docker/pruebas/verificar-memoria.sh
#
# Requiere curl y awk. La memoria es el máximo residente del proceso de la API (VmHWM), medido en un
# proceso recién reiniciado.
set -eu

WEB_URL=${WEB_URL:-http://localhost:8080}
MENOR=${MENOR:-100000}
MAYOR=${MAYOR:-1000000}
# Como Compose: sin las comillas que rodeen el valor.
valor() { grep "^$1=" .env | head -n1 | cut -d= -f2- | tr -d '\r' | sed "s/^\([\"']\)\(.*\)\1\$/\2/"; }
temporal=$(mktemp -d)
trap 'rm -rf "$temporal"' EXIT

# Deja pedir un millón por carga mientras dura la medición.
printf 'services:\n  api:\n    environment:\n      BulkLoad__MaxProducts: "%s"\n' "$MAYOR" > "$temporal/memoria.yml"
compose() { docker compose -f docker-compose.yml -f "$temporal/memoria.yml" "$@"; }
sql() { compose exec -T db sh -c "psql -q -U \"\$POSTGRES_USER\" -d \"\$POSTGRES_DB\" -c '$1'" >/dev/null; }
reiniciar() {
  compose up -d --force-recreate --no-deps api >/dev/null 2>&1
  compose restart web >/dev/null 2>&1
  for _ in $(seq 90); do
    [ "$(curl -s -o /dev/null -w '%{http_code}' "$WEB_URL/api/health")" = 200 ] && return 0
    sleep 1
  done
  echo "La API no responde en $WEB_URL" >&2
  exit 1
}
# La orden va dentro de sh -c para que Git Bash no convierta la ruta.
pico() { compose exec -T api sh -c 'cat /proc/1/status' | awk '/VmHWM/{print $2}'; }
campo() { sed -n "s/.*\"$1\":\"\{0,1\}\([^,\"}]*\).*/\1/p"; }
esperar_carga() {
  local estado
  while :; do
    estado=$(curl -s -H "Authorization: Bearer $token" "$WEB_URL/api/products/bulk-loads/$1" | campo status)
    case "$estado" in
      Completada) return 0 ;;
      Pendiente | EnProceso) sleep 2 ;;
      *) echo "La carga $1 terminó en '$estado'" >&2; exit 1 ;;
    esac
  done
}

reiniciar
usuario=$(valor Admin__UserName || true)
token=$(curl -s "$WEB_URL/api/auth/login" -H 'Content-Type: application/json' \
  -d "{\"userName\":\"${usuario:-admin}\",\"password\":\"$(valor Admin__Password)\"}" | campo accessToken)
[ -n "$token" ] || { echo "No se pudo iniciar sesión con las credenciales de .env" >&2; exit 1; }
for nombre in SERVIDORES CLOUD; do
  curl -s -o /dev/null -H "Authorization: Bearer $token" -H 'Content-Type: application/json' \
    -d "{\"categoryName\":\"$nombre\"}" "$WEB_URL/api/categories"
done
categoria=$(curl -s "$WEB_URL/api/categories" | grep -o '"categoryId":[0-9]*' | head -n1 | cut -d: -f2)

declare -A memoria
for n in "$MENOR" "$MAYOR"; do
  echo "== N = $n"
  sql 'TRUNCATE "Products" CASCADE'
  reiniciar
  id=$(curl -s -H "Authorization: Bearer $token" -H 'Content-Type: application/json' \
    -d "{\"count\":$n}" "$WEB_URL/api/products/bulk-loads/generate" | campo bulkLoadId)
  esperar_carga "$id"
  memoria[generar,$n]=$(pico)

  sql 'TRUNCATE "Products" CASCADE'
  awk -v n="$n" -v c="$categoria" 'BEGIN {
    print "ProductName,CategoryId,UnitPrice,UnitsInStock"
    for (i = 1; i <= n; i++) print "Producto " i "," c ",10.50,5"
  }' > "$temporal/productos.csv"
  reiniciar
  id=$(cd "$temporal" && curl -s -H "Authorization: Bearer $token" -F 'file=@productos.csv' \
    "$WEB_URL/api/products/bulk-loads/import" | campo bulkLoadId)
  esperar_carga "$id"
  memoria[importar,$n]=$(pico)

  reiniciar
  lineas=$(curl -s -H "Authorization: Bearer $token" "$WEB_URL/api/products/export" | wc -l | tr -d ' ')
  [ "$lineas" -eq $((n + 1)) ] || { echo "Exportadas $lineas líneas, se esperaban $((n + 1))" >&2; exit 1; }
  memoria[exportar,$n]=$(pico)
done

fallos=0
for operacion in generar importar exportar; do
  menor=${memoria[$operacion,$MENOR]}
  mayor=${memoria[$operacion,$MAYOR]}
  diferencia=$(awk -v a="$menor" -v b="$mayor" 'BEGIN { d = (b - a) / a * 100; printf "%.1f", d < 0 ? -d : d }')
  if awk -v d="$diferencia" 'BEGIN { exit !(d < 20) }'; then resultado=OK; else resultado=FAIL; fallos=$((fallos + 1)); fi
  echo "$resultado $operacion: $((menor / 1024)) MiB con $MENOR, $((mayor / 1024)) MiB con $MAYOR ($diferencia %)"
done

compose up -d --force-recreate --no-deps api >/dev/null 2>&1
exit "$fallos"
