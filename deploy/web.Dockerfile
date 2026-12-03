# Build-Kontext ist das Repo-Wurzelverzeichnis (siehe docker-compose.yml)
FROM node:22-alpine AS build
WORKDIR /web

# .npmrc wird gebraucht, sonst bricht npm ci am Peer-Graph-Bug ab
COPY web/package.json web/package-lock.json web/.npmrc ./
RUN npm ci

COPY web/ ./
RUN npx ng build --configuration production

FROM nginx:1.27-alpine
COPY deploy/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /web/dist/web/browser /usr/share/nginx/html
EXPOSE 80
