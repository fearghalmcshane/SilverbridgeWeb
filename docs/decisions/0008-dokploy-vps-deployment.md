# 0008: Deploy to VPSs with Dokploy, keeping Aspire as the model

**Status:** Accepted (December 2026). Production moved from Azure Container Apps on 15 December 2026.

## Context

Azure cost about £88–114 a month for a low-traffic club site (usage export, 12 Oct–12 Nov 2026). Container Apps compute was £81, and the WebUI was billed at the active rate all day on most days. Azure PostgreSQL cost £14, Log Analytics £14 and Container Registry £4. A restart-looping migrator added £25 before it was fixed. Nearly all of this is the cost of keeping things running, not traffic. There was also no test environment where admins could try changes before production.

## Decision

- Keep the Aspire AppHost as the single description of the system. `aspire publish` generates a Docker Compose file from it in CI (`Aspire.Hosting.Docker`).
- Run it with **Dokploy**: a dev VPS hosts the Dokploy panel and the dev site, and a production VPS is added to the same panel as a remote server. Only 80/443 are public on production, and SSH is limited to the dev VPS.
- PostgreSQL is a Dokploy database service, separate from the compose stack, with scheduled backups to Cloudflare R2. The dev pilot first ran it inside the stack; moving it out gives managed backups and keeps app deploys away from the data. News media stays in Azure Storage. Traefik (Dokploy) terminates TLS.
- Images are built once per commit and pushed to GHCR. `main` deploys to dev, and a GitHub Release deploys the same images to production after approval. See [deployment.md](../deployment.md).

## Consequences

- A flat cost of roughly £10–20 a month for two VPSs. The cost no longer grows with traffic, but the capacity is capped by the VPS size.
- The club now owns OS patching, backups (test restores) and uptime. The dev VPS holds the panel that controls production, so it needs the stronger hardening.
- Apps run behind a TLS-terminating proxy: the AppHost sets `ASPNETCORE_FORWARDEDHEADERS_ENABLED`. The WebUI keeps its data protection keys in Redis so cookies survive deploys.
- The migrator must not be restarted by the platform (`restart: "no"`).
- The database service has to exist, with its connection string in GitHub, before an environment's first deploy.
- Only news media still depends on Azure. Its storage account must stay, because articles store full blob URLs.
