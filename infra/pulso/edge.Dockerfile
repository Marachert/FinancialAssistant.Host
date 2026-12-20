FROM node:22-bookworm-slim AS client
WORKDIR /client
COPY web/pulso/package*.json ./
RUN npm ci --ignore-scripts --no-audit --no-fund
COPY web/pulso/tsconfig.json web/pulso/build.mjs web/pulso/test.mjs ./
COPY web/pulso/public/ ./public/
COPY web/pulso/src/ ./src/
RUN npm test

FROM caddy:2-alpine
COPY --from=client /client/dist/ /srv/
COPY infra/pulso/Caddyfile /etc/caddy/Caddyfile
ENV XDG_DATA_HOME=/tmp/data XDG_CONFIG_HOME=/tmp/config
USER 10001:10001
ENTRYPOINT ["caddy", "run", "--config", "/etc/caddy/Caddyfile"]
