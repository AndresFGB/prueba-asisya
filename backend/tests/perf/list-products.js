// Prueba de carga del listado: R02NF y R39NF (escenario S-06, meta S-07).
//
// 50 usuarios virtuales durante 60 s por escenario, sin pausa entre peticiones, sobre
// 100.000 productos. Meta por escenario: p95 <= 300 ms y 0 % de errores.
//
// Antes de ejecutarla: la API levantada y los 100.000 productos cargados con
// POST /api/products/bulk-loads/generate. Desde la raíz del repositorio (bash):
//
//   MSYS_NO_PATHCONV=1 docker run --rm -i -e BASE_URL=http://host.docker.internal:5092 \
//     grafana/k6 run - < backend/tests/perf/list-products.js
//
// Termina con código distinto de 0 si algún umbral no se cumple.

import http from 'k6/http';
import { check } from 'k6';

const BASE_URL = __ENV.BASE_URL || 'http://localhost:5092';
const LIST = `${BASE_URL}/api/products`;
const PRODUCTS = 100000;
const PAGE_SIZE = 20;
const DURATION_SECONDS = 60;
const GAP_SECONDS = 10;

// R02NF: el listado paginado. R39NF: búsqueda, orden por nombre y por precio, y última página.
const SCENARIOS = ['listado', 'busqueda_serv', 'orden_nombre', 'orden_precio', 'ultima_pagina'];

export const options = {
  summaryTrendStats: ['avg', 'med', 'p(95)', 'p(99)', 'max'],
  scenarios: {},
  thresholds: {},
};

SCENARIOS.forEach((name, index) => {
  options.scenarios[name] = {
    executor: 'constant-vus',
    vus: 50,
    duration: `${DURATION_SECONDS}s`,
    startTime: `${index * (DURATION_SECONDS + GAP_SECONDS)}s`,
    gracefulStop: `${GAP_SECONDS}s`,
    exec: 'list',
    env: { SCENARIO: name },
  };
  options.thresholds[`http_req_duration{scenario:${name}}`] = ['p(95)<=300'];
  options.thresholds[`http_req_failed{scenario:${name}}`] = ['rate==0'];
  options.thresholds[`http_reqs{scenario:${name}}`] = ['count>0'];
  options.thresholds[`checks{scenario:${name}}`] = ['rate==1'];
});

export function setup() {
  const response = http.get(`${LIST}?page=1&pageSize=${PAGE_SIZE}`);
  if (response.status !== 200) {
    throw new Error(`El listado respondió ${response.status}`);
  }

  const page = response.json();
  if (page.totalCount !== PRODUCTS) {
    throw new Error(`Se esperaban ${PRODUCTS} productos y hay ${page.totalCount}`);
  }

  return { lastPage: page.totalPages };
}

export function list(data) {
  const queries = {
    listado: 'page=1',
    busqueda_serv: 'page=1&search=serv',
    orden_nombre: 'page=1&sortBy=name',
    orden_precio: 'page=1&sortBy=price',
    ultima_pagina: `page=${data.lastPage}`,
  };

  const response = http.get(`${LIST}?${queries[__ENV.SCENARIO]}&pageSize=${PAGE_SIZE}`, {
    tags: { name: __ENV.SCENARIO },
  });

  check(response, {
    'responde 200 con productos': (r) => r.status === 200 && r.json('items.#') > 0,
  });
}
