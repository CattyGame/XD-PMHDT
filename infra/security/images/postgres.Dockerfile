FROM postgres@sha256:f9cf3e1f0066f0eb0c48707d864f0ac5941e9ff454a072077d97a4d278d07d73
USER root
# gosu embeds vulnerable Go stdlib; Alpine su-exec performs the same local UID switch.
RUN apk upgrade --no-cache \
    && apk add --no-cache su-exec \
    && sed -i 's/exec gosu postgres/exec su-exec postgres/' /usr/local/bin/docker-entrypoint.sh \
    && ! grep -q 'exec gosu' /usr/local/bin/docker-entrypoint.sh \
    && rm /usr/local/bin/gosu
