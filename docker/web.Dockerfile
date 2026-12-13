FROM node:22-alpine AS build
WORKDIR /src
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

FROM nginx:1.29-alpine
# La imagen sustituye las variables de entorno de las plantillas al arrancar.
COPY docker/nginx/default.conf.template /etc/nginx/templates/
COPY --from=build /src/dist /usr/share/nginx/html
