# 0008: Deploy to VPSs with Dokploy, keeping Aspire as the model

**Status:** Accepted (December 2026). Production still runs on Azure Container Apps until the cutover.

## Context

Azure cost about £88–114 a month for a low-traffic club site (usage export, 12 Oct–12 Nov 2026). Container Apps compute was £81, and the WebUI was billed at the active rate all day on most days. Azure PostgreSQL cost £14, Log Analytics £14 and Container Registry £4. A restart-looping migrator added £25 before it was fixed. Nearly all of this is the cost of keeping things running, not traffic. There was also no test environment where admins could try changes before production.

## Decision

- Keep the Aspire AppHost as the single description of the system. Add a Docker Compose target (`DeployTarget=compose`, `Aspire.Hosting.Docker`) next to the Azure one. `aspire publish` generates the compose file in CI.
- Run it with **Dokploy**: a dev VPS hosts the Dokploy panel and the dev site, and a production VPS is added to the same panel as a remote server. Only 80/443 are public on production, and SSH is limited to the dev VPS.
- PostgreSQL runs in the generated compose stack (volume `postgres-data`), so a deploy needs nothing created by hand. A separate Dokploy database service with managed S3 backups was considered, and may replace it for production. News media stays in Azure Storage. Traefik (Dokploy) terminates TLS.
- Images are built once per commit and pushed to GHCR. `main` deploys to dev, and a GitHub Release deploys the same images to production after approval. See [deployment.md](../deployment.md).

## Consequences

- A flat cost of roughly £10–20 a month for two VPSs. The cost no longer grows with traffic, but the capacity is capped by the VPS size.
- The club now owns OS patching, backups (test restores) and uptime. The dev VPS holds the panel that controls production, so it needs the stronger hardening.
- Apps run behind a TLS-terminating proxy: the compose target sets `ASPNETCORE_FORWARDEDHEADERS_ENABLED`. The WebUI keeps its data protection keys in Redis so cookies survive deploys.
- The migrator must not be restarted by the platform (`restart: "no"`), and it waits for the PostgreSQL health check.
- Database backups are ours to set up: a nightly `pg_dump` off the VPS is needed before production moves.
- The Azure path stays in the AppHost until the cutover, then gets removed.
