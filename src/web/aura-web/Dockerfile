FROM node:24-alpine AS build
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
ARG VITE_ENABLE_SIMULATED_CONCLUSIONS=false
ARG VITE_FIREBASE_API_KEY
ARG VITE_FIREBASE_AUTH_DOMAIN
ARG VITE_FIREBASE_PROJECT_ID
ARG VITE_FIREBASE_MESSAGING_SENDER_ID
ARG VITE_FIREBASE_APP_ID
ARG VITE_FIREBASE_VAPID_KEY
RUN npm run build

FROM nginxinc/nginx-unprivileged:stable-alpine
USER root
# The upstream image pins nginx and unused dynamic modules, so a generic upgrade leaves nginx unchanged.
RUN apk del nginx-module-geoip nginx-module-image-filter nginx-module-njs nginx-module-xslt \
    && apk add --upgrade --no-cache 'nginx>=1.30.7-r0' \
    && apk upgrade --no-cache
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY nginx-policy.conf /etc/nginx/conf.d/00-aura-policy.conf
COPY nginx-site.conf /etc/nginx/aura/site.conf
COPY --from=build /app/dist /usr/share/nginx/html
USER 101
EXPOSE 8080
