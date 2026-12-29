# Deployment

Two environments, both generated from the same Aspire AppHost ([decision 0008](decisions/0008-dokploy-vps-deployment.md)):

| Environment | Site | Runs on | Deployed by |
|---|---|---|---|
| **development** | `dev.silverbridgeharps.club` (test site for admins) | Dev VPS, Dokploy project `silverbridge-dev` | Every push to `main` ([deploy-dev.yml](../.github/workflows/deploy-dev.yml)), or by hand for any branch |
| **production** | `silverbridgeharps.club` | Production VPS, a Dokploy *remote server* managed from the dev VPS's panel | Publishing a GitHub Release ([release-production.yml](../.github/workflows/release-production.yml)) |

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
2. [deploy-dokploy.yml](../.github/workflows/deploy-dokploy.yml) runs `aspire publish`, which turns the AppHost into `docker-compose.yaml`. It writes the `.env` from the GitHub environment's secrets and variables, and fails if the compose file expects a variable it doesn't set.
3. [eng/deploy/dokploy-deploy.sh](../eng/deploy/dokploy-deploy.sh) sends both files to the Dokploy Compose service (`compose.update`, raw source), calls `compose.deploy`, waits for the deployment to finish, then checks the site responds.

What the generated compose file contains (see the `isPublishMode` branches in the [AppHost](../src/Aspire/SilverbridgeWeb.AppHost/Program.cs)):

| Service | Notes |
|---|---|
| `silverbridgeweb-migrator` | `restart: "no"`. On `dokploy-network` to reach the database. Applies migrations once per deploy and exits; the API waits for it to complete successfully. |
| `silverbridgeweb-api` | Private. On `dokploy-network` to reach the database. |
| `silverbridgeweb-webui` | Port 8080, no host port. **Dokploy adds the Traefik labels and the network when you add the domain in its UI.** No Traefik labels are written in the compose file. |
| `redis` | Password from `ASPIRE_REDIS_PASSWORD`, volume `redis-data`. Also holds the WebUI's data protection keys, so sign-ins survive deploys. |
| `silverbridgeweb-dashboard` | Aspire dashboard for logs and traces (kept in memory). No host port. Give it a Dokploy domain if you want it; it asks for a login token, which is in its container logs. |

News media stays in an Azure Storage account and arrives as a connection string (see [Azure blob storage](#azure-blob-storage-for-news-media)).

PostgreSQL is a separate Dokploy **database service**, not part of the compose file, and also arrives as a connection string. Redeploying or deleting the Compose service doesn't touch the data. Dokploy backs it up daily to a private Cloudflare R2 bucket. The dumps hold members' personal data, so limit the R2 token to that bucket and keep a limited number of backups. Test a restore before relying on them.

This only applies to deployments. Running the AppHost locally still starts its own PostgreSQL container with pgAdmin.

## GitHub settings per environment

Secrets (environment secrets on `development` and `production`):

| Secret | Value |
|---|---|
| `DOKPLOY_API_KEY` | Dokploy → Profile → API keys |
| `ASPIRE_SILVERBRIDGEDB_CONNECTION_STRING` | `Host=<internal host>;Port=5432;Database=<database>;Username=<user>;Password=<password>`, from the Dokploy database service's internal credentials (not its `postgresql://` URL) |
| `ASPIRE_NEWSMEDIA_CONNECTION_STRING` | Storage account connection string with the container appended: `DefaultEndpointsProtocol=https;AccountName=…;AccountKey=…;EndpointSuffix=core.windows.net;ContainerName=news-media` |
| `ASPIRE_COACHINGFILES_CONNECTION_STRING` | Optional. The same kind of value, ending `;ContainerName=coaching-files`. Without it, coaches can add drills, guides and links but not files. See [below](#private-storage-for-coaching-files). |
| `ASPIRE_REDIS_PASSWORD` | Letters, digits, `-` and `_` only (`openssl rand -hex 32`) |
| `ASPIRE_CLERK_AUTHORITY`, `ASPIRE_CLERK_API_KEY`, `ASPIRE_CLERK_CLIENT_ID`, `ASPIRE_CLERK_CLIENT_SECRET`, `ASPIRE_CLERK_WEBHOOK_SIGNING_SECRET` | Clerk. Dev uses the Clerk **development** instance. |
| `ASPIRE_STRIPE_SECRET_KEY`, `ASPIRE_STRIPE_WEBHOOK_SIGNING_SECRET` | Stripe. Dev uses **test mode**. Any non-empty placeholder lets the site start; payments then fail. |
| `ASPIRE_TEAM_TALLY_WEBHOOK_SIGNING_SECRET` | Team Tally. A placeholder is fine where Team Tally doesn't send webhooks. |
| `ASPIRE_SOCIAL_AI_API_KEY` | Optional. An OpenAI key for social post drafts, used with the `SOCIAL_AI_MODEL` variable. Without both, posts are written by hand. |
| `ASPIRE_FOIREANN_PRIMARY_API_KEY`, `ASPIRE_FOIREANN_SECONDARY_API_KEY` | Foireann |

Variables:

| Variable | development | production |
|---|---|---|
| `DOKPLOY_URL` | Panel URL, e.g. `https://ops.silverbridgeharps.club` | same |
| `DOKPLOY_COMPOSE_ID` | ID of the dev Compose service (in its URL in Dokploy) | ID of the prod Compose service |
| `SITE_DOMAIN` | `dev.silverbridgeharps.club` | `silverbridgeharps.club` |
| `TEST_SITE` | `true` (banner, `noindex`, disallow-all `robots.txt`) | `false` |
| `CLERK_BACKFILL_ON_STARTUP` | `true` (imports existing Clerk users each deploy) | `false` |
| `SOCIAL_AI_MODEL` | Optional. The OpenAI model for social post drafts | Optional |
| `CONTACT_EMAIL` | Optional. Club email address shown on the contact page. Without it, the page only offers Facebook and WhatsApp | Optional |

Deployment branches: `development` must allow `main` (and any branch you deploy by hand). `production` must allow tags `v*` (and `hotfix/*` if you release from hotfix branches).

## Dokploy setup for an environment

1. Create the environment in the project. For production, pick the production remote server when creating each service: the database and the Compose service must be on the same server.
2. Add a **PostgreSQL** database service, image `postgres:18` (the major version the AppHost runs locally), with no external port, and deploy it. Its internal host, database, user and password make up `ASPIRE_SILVERBRIDGEDB_CONNECTION_STRING`. On its **Backups** tab, schedule a daily backup to the R2 destination.
3. Add a **Compose** service (any source; the workflow replaces it with the raw generated file). Its ID is `DOKPLOY_COMPOSE_ID`. Run the deploy workflow once, then add the domain to it:
   - host `SITE_DOMAIN`, path `/`
   - service `silverbridgeweb-webui`, container port `8080`
   - HTTPS on, certificate Let's Encrypt

   Redeploy so Traefik picks it up. For production also add `www.silverbridgeharps.club`.
4. Settings → Registry: GHCR (`ghcr.io`) with a token that has `read:packages`, so the server can pull the images.

## First admin on a fresh database

New users get the `Member` role. To make yourself an administrator after signing in once, open `psql` in the database service's container (on the VPS: `docker exec -it <database container> psql -U <user> -d <database>`) and run:

```sql
INSERT INTO users.user_roles (role_name, user_id)
SELECT 'Administrator', id FROM users.users WHERE email = '<your email>'
ON CONFLICT DO NOTHING;
```

After that, grant roles to other admins from the site.

## Azure blob storage for news media

News images are served straight from blob storage, so each environment needs its own storage account (pennies a month). In the [Azure portal](https://portal.azure.com):

1. **Create a resource → Storage account.** Resource group: new, e.g. `silverbridge-dev`. Name: globally unique, lowercase letters and digits, e.g. `silverbridgedevmedia`. Region: UK South. Primary service: Azure Blob Storage. Performance: Standard. Redundancy: LRS.
2. On the **Advanced** tab, tick **Allow enabling anonymous access on individual containers**. Leave everything else, then **Review + create → Create**.
3. In the new account, **Data storage → Containers → + Add container**: name `news-media`, anonymous access level **Blob (anonymous read access for blobs only)**.
4. **Security + networking → Access keys**: show and copy the key1 **Connection string**.
5. Add `;ContainerName=news-media` to the end and save it as the `ASPIRE_NEWSMEDIA_CONNECTION_STRING` secret.

**Production uses `storageuu3gxdzllmccs`** in the resource group `silverbridgeweb-prod-rg`. Skip steps 1–3 for it, and **never delete that account or its resource group**: articles store full blob URLs, so every news image would break.

Or with the Azure CLI (after `az login`):

```bash
az group create -n silverbridge-dev -l uksouth
az storage account create -n silverbridgedevmedia -g silverbridge-dev -l uksouth --sku Standard_LRS --kind StorageV2 --allow-blob-public-access true
az storage container create --account-name silverbridgedevmedia -n news-media --public-access blob --auth-mode key
az storage account show-connection-string -n silverbridgedevmedia -g silverbridge-dev -o tsv
```

## Private storage for coaching files

Optional: without it the site works, but coaches can't upload files. It can use the storage account that holds the news images.

1. Copy the account's connection string (step 4 above).
2. Add `;ContainerName=coaching-files` to the end and save it as the `ASPIRE_COACHINGFILES_CONNECTION_STRING` secret.
3. Deploy. The API creates the container, private, when it starts. If you create it yourself, set its anonymous access level to **Private (no anonymous access)**.

## Generate the compose file locally

```bash
aspire publish --apphost ./src/Aspire/SilverbridgeWeb.AppHost/SilverbridgeWeb.AppHost.csproj -o ./artifacts/compose
```
