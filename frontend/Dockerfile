# syntax=docker/dockerfile:1

# ---------- 1) Build: Node ile statik dosyaları üret ----------
FROM node:24-alpine AS build
WORKDIR /app

COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npm run build

# ---------- 2) Serve: nginx statik dosyaları sunar, /api'yi backend'e yönlendirir ----------
FROM nginx:1.31-alpine AS runtime
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 80
