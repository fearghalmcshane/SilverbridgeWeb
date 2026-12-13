# Deployment

Two environments, both generated from the same Aspire AppHost ([decision 0008](decisions/0008-dokploy-vps-deployment.md)):

| Environment | Site | Runs on | Deployed by |
|---|---|---|---|
| **development** | `dev.silverbridgeharps.club` (test site for admins) | Dev VPS, Dokploy project `silverbridge-dev` | Every push to `main` ([deploy-dev.yml](../.github/workflows/deploy-dev.yml)), or by hand for any branch |
| **production** | `silverbridgeharps.club` | Production VPS, a Dokploy *remote server* managed from the dev VPS's panel | Publishing a GitHub Release ([release-production.yml](../.github/workflows/release-production.yml)) |

Until the production cutover, production still runs on Azure Container Apps and deploys on every push to `main` ([deploy-production.yml](../.github/workflows/deploy-production.yml), `aspire deploy`). `release-production.yml` does nothing until the repository variable `PRODUCTION_DEPLOY_TARGET` is `dokploy`.

## Release cycle

```
feature branch ─PR (CI + review)─▶ main ─▶ deploy-dev.yml: build images once (ghcr.io/…:sha-<commit>) ─▶ dev site
                                                                     │
                       GitHub Release vYYYY.MM.N from main ─▶ release-production.yml: same images ─▶ approve ─▶ production
```

- **`main` is the development branch.** Merging deploys to dev. There are no long-lived `develop` or `release` branches.
- **Release** by publishing a GitHub Release from `main` with a calendar tag such as `v2026.12.1` and generated notes. The `production` environment's required reviewer approves the deploy. Production gets the images that were built and tested on dev. [build-images.yml](../.github/workflows/build-images.yml) skips the build when the images for that commit already exist.
- **Roll back** by running *Release to Production* by hand with an older tag. This only works if the database is still compatible with the older release. Write migrations expand-then-contract: add the new columns or tables in one release and remove the old ones in a later release.
- **Hotfix** (when `main` holds changes that aren't ready for production): branch `hotfix/<name>` from the last release tag, fix, and publish a release whose target is that branch (the workflow builds it). Then merge the hotfix back into `main` through a PR.
- **Deploy a branch to dev** before merging: Actions → *Deploy to Dev* → *Run workflow* → pick the branch. The branch must be allowed in the `development` environment's deployment branches.

## How a deploy works

1. [build-images.yml](../.github/workflows/build-images.yml) publishes the API, WebUI and Migrator with `dotnet publish -t:PublishContainer` and pushes them to GHCR as `ghcr.io/<owner>/silverbridgeweb-{api,webui,migrator}:sha-<commit>`.
2. [deploy-dokploy.yml](../.github/workflows/deploy-dokploy.yml) runs `aspire publish` with `DeployTarget=compose`, which turns the AppHost into `docker-compose.yaml`. It writes the `.env` from the GitHub environment's secrets and variables, and fails if the compose file expects a variable it doesn't set.
3. [eng/deploy/dokploy-deploy.sh](../eng/deploy/dokploy-deploy.sh) sends both files to the Dokploy Compose service (`compose.update`, raw source), calls `compose.deploy`, waits for the deployment to finish, then checks the site responds.

What the generated compose file contains (see the `publishToCompose` branch in the [AppHost](../src/Aspire/SilverbridgeWeb.AppHost/Program.cs)):

| Service | Notes |
|---|---|
| `silverbridgeweb-migrator` | `restart: "no"`. Runs once per deploy; the API waits for it to complete successfully. |
| `silverbridgeweb-api` | Private. On `dokploy-network` to reach the Dokploy-managed PostgreSQL. |
| `silverbridgeweb-webui` | Port 8080, no host port. **Dokploy adds the Traefik labels and the network when you add the domain in its UI.** No Traefik labels are written in the compose file. |
| `redis` | Password from `ASPIRE_REDIS_PASSWORD`, volume `redis-data`. Also holds the WebUI's data protection keys, so sign-ins survive deploys. |
| `silverbridgeweb-dashboard` | Aspire dashboard for logs and traces (kept in memory). No host port. Give it a Dokploy domain if you want it; it asks for a login token, which is in its container logs. |

PostgreSQL is a Dokploy **database service** (scheduled backups to S3/R2), not part of the compose file. News media stays in an Azure Storage account. Both arrive as connection strings.

## GitHub settings per environment

Secrets (environment secrets on `development` and `production`):

| Secret | Value |
|---|---|
| `DOKPLOY_API_KEY` | Dokploy → Profile → API keys |
| `ASPIRE_SILVERBRIDGEDB_CONNECTION_STRING` | Npgsql key/value format, e.g. `Host=<internal host>;Port=5432;Database=<db>;Username=<user>;Password=<password>` (Dokploy shows a `postgresql://` URL; convert it) |
| `ASPIRE_NEWSMEDIA_CONNECTION_STRING` | Storage account connection string with the container appended: `DefaultEndpointsProtocol=https;AccountName=…;AccountKey=…;EndpointSuffix=core.windows.net;ContainerName=news-media` |
| `ASPIRE_REDIS_PASSWORD` | Any long random string (`openssl rand -hex 32`) |
| `ASPIRE_CLERK_AUTHORITY`, `ASPIRE_CLERK_API_KEY`, `ASPIRE_CLERK_CLIENT_ID`, `ASPIRE_CLERK_CLIENT_SECRET`, `ASPIRE_CLERK_WEBHOOK_SIGNING_SECRET` | Clerk. Dev uses the Clerk **development** instance. |
| `ASPIRE_STRIPE_SECRET_KEY`, `ASPIRE_STRIPE_WEBHOOK_SIGNING_SECRET` | Stripe. Dev uses **test mode**. Any non-empty placeholder lets the site start; payments then fail. |
| `ASPIRE_TEAM_TALLY_WEBHOOK_SIGNING_SECRET` | Team Tally. A placeholder is fine where Team Tally doesn't send webhooks. |
| `ASPIRE_FOIREANN_PRIMARY_API_KEY`, `ASPIRE_FOIREANN_SECONDARY_API_KEY` | Foireann |

Variables:

| Variable | development | production |
|---|---|---|
| `DOKPLOY_URL` | Panel URL, e.g. `https://ops.silverbridgeharps.club` | same |
| `DOKPLOY_COMPOSE_ID` | ID of the dev Compose service (in its URL in Dokploy) | ID of the prod Compose service |
| `SITE_DOMAIN` | `dev.silverbridgeharps.club` | `silverbridgeharps.club` |
| `TEST_SITE` | `true` (banner, `noindex`, disallow-all `robots.txt`) | `false` |
| `CLERK_BACKFILL_ON_STARTUP` | `true` (imports existing Clerk users each deploy) | `false` |

Repository variable `PRODUCTION_DEPLOY_TARGET=dokploy` switches on `release-production.yml`.

Deployment branches: `development` must allow `main` (and any branch you deploy by hand). `production` must allow tags `v*` (and `hotfix/*` if you release from hotfix branches).

## Dokploy setup for an environment

1. Create a project (`silverbridge-dev` / `silverbridge-prod`, on the production remote server for prod).
2. Add a **PostgreSQL** database service with no external port. Turn on scheduled backups to the S3/R2 destination (daily for production). Its internal host, database, user and password make up `ASPIRE_SILVERBRIDGEDB_CONNECTION_STRING`.
3. Add a **Compose** service (any source; the workflow replaces it with the raw generated file). Its ID is `DOKPLOY_COMPOSE_ID`.
4. Run the deploy workflow once, then add the domain to the Compose service:
   - host `SITE_DOMAIN`, path `/`
   - service `silverbridgeweb-webui`, container port `8080`
   - HTTPS on, certificate Let's Encrypt

   Redeploy so Traefik picks it up. For production also add `www.silverbridgeharps.club`.
5. Settings → Registry: GHCR (`ghcr.io`) with a token that has `read:packages`, so the server can pull the images.

## First admin on a fresh database

New users get the `Member` role. To make yourself an administrator after signing in once, run this in the Dokploy PostgreSQL terminal:

```sql
INSERT INTO users.user_roles (role_name, user_id)
SELECT 'Administrator', id FROM users.users WHERE email = '<your email>'
ON CONFLICT DO NOTHING;
```

After that, grant roles to other admins from the site.

## Generate the compose file locally

```bash
DeployTarget=compose aspire publish --apphost ./src/Aspire/SilverbridgeWeb.AppHost/SilverbridgeWeb.AppHost.csproj -o ./artifacts/compose
```
