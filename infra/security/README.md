# SCRUM-398 — patched infrastructure TEST profile

Use `compose.security.yaml` **last** in the existing Compose file list. It replaces only PostgreSQL, Redis, RabbitMQ and Azurite image identities; it does not supply credentials, change ports/TLS or prove host encryption. Default development Compose alone is not this security candidate.

## Identities and builds

| Service | Source / change |
|---|---|
| PostgreSQL 17.12 | `images/postgres.Dockerfile`: pinned official 17 base, Alpine security updates; replace the entrypoint's Go-based `gosu` with Alpine `su-exec`, preserving UID switch |
| Redis 7.4.12 | `images/redis.Dockerfile`: pinned official 7.4 base plus Alpine security updates |
| RabbitMQ 4.4.1 | Official immutable digest in CI/profile; compatibility tested on a copy of 4.3.6 data |
| Azurite 3.38.0 | Official immutable digest in CI/profile; no `latest` lookup at runtime; TEST emulator only |

Build the two local derivatives from the repository root:

```powershell
docker build --provenance=false -f infra/security/images/postgres.Dockerfile -t aura-security-postgres:20261130 .
docker build --provenance=false -f infra/security/images/redis.Dockerfile -t aura-security-redis:20261130 .
```

The Dockerfiles pin their base; `apk upgrade` consumes current Alpine security packages. Rebuilds can produce different image IDs. **Scan the actual rebuilt ID and update the candidate profile/evidence before use**; do not pretend a rebuild is identical to the tested artifact. CI scans every rebuilt derivative and each pinned official image without waivers; source/dependency and application image gates remain separate jobs.

For the exact tested candidate, load the supplied image archive after verifying its SHA-256 sidecar. Confirm all four image IDs from `compose.security.yaml` exist with `docker image inspect`. `pull_policy: never` prevents a missing local derivative from silently turning into a different remote/tagged image. Loading an archive is not a fresh-machine acceptance test.

```powershell
# Run only after local image IDs, storage/credentials and the normal TEST preflight have been checked.
docker compose -f compose.yaml -f compose.dev.yaml -f compose.adr005.yaml -f compose.workers.yaml -f compose.pipeline.yaml -f compose.capacity.yaml -f compose.security.yaml config --quiet
# Use the same file list for up; never print resolved config containing credentials.
```

## Data and rollback

Use copied, owned TEST volumes for the first run. Keep old image IDs and source volumes. RabbitMQ minor-version upgrades may migrate stored state: **do not downgrade 4.4 onto a volume already upgraded by 4.4**. Roll back the complete old TEST image/snapshot set; do not overwrite shared live data or discard post-snapshot transactions. No `down -v`, image prune or volume prune is part of this procedure.

Before provisioning RabbitMQ users/topology, wait for `rabbitmq-diagnostics -q check_running`; `ping` alone can succeed before the broker app is ready. Pass credentials through the private provisioning flow and suppress/redact error argv. Refresh inspected dynamic host ports after container restart; do not assume the previous ephemeral port is retained.

The inspected storage target uses Docker's D-drive VHDX for named volumes/writable layers/logs and C-drive bind mounts for secrets/certificates/configuration. [NFR-9](../../docs/requirements/nfr9_xts128_amendment_20261130.md) still requires current administrator evidence for both C/D, 100% conversion and Protection On. A clean Trivy report does not establish at-rest protection or clinical readiness.
