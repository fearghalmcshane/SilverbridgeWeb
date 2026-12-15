#!/usr/bin/env bash
# Pushes a Docker Compose file and its .env to a Dokploy "Compose" service, deploys it, waits for the deployment to
# finish, then checks the site answers.
#
# Usage: dokploy-deploy.sh <docker-compose.yaml> <.env file>
# Environment: DOKPLOY_URL, DOKPLOY_API_KEY, DOKPLOY_COMPOSE_ID, SITE_URL, DEPLOY_TITLE (optional)
set -euo pipefail

compose_file="$1"
env_file="$2"

: "${DOKPLOY_URL:?DOKPLOY_URL is required}"
: "${DOKPLOY_API_KEY:?DOKPLOY_API_KEY is required}"
: "${DOKPLOY_COMPOSE_ID:?DOKPLOY_COMPOSE_ID is required}"
: "${SITE_URL:?SITE_URL is required}"

api="${DOKPLOY_URL%/}/api"
headers=(-H "x-api-key: ${DOKPLOY_API_KEY}" -H "Content-Type: application/json" -H "Accept: application/json")

# For calls that are safe to repeat: ride out a panel that is briefly unreachable. Starting the deployment is not retried.
retry=(--connect-timeout 15 --retry 8 --retry-delay 10 --retry-connrefused)

list_deployments() {
    # --fail, not --fail-with-body: the body of a failed attempt would end up in front of the JSON from the retry.
    curl --silent --show-error --fail "${retry[@]}" "${headers[@]}" \
        "${api}/deployment.allByCompose?composeId=${DOKPLOY_COMPOSE_ID}"
}

# Remember existing deployments so the new one can be told apart.
previous_ids="$(list_deployments | jq -c '[.[].deploymentId]')"

echo "Updating compose service ${DOKPLOY_COMPOSE_ID}..."
jq -n \
    --arg id "${DOKPLOY_COMPOSE_ID}" \
    --rawfile compose "${compose_file}" \
    --rawfile env "${env_file}" \
    '{composeId: $id, sourceType: "raw", composeFile: $compose, env: $env}' |
    curl --silent --show-error --fail-with-body "${retry[@]}" "${headers[@]}" -X POST "${api}/compose.update" --data @- >/dev/null

echo "Starting deployment..."
jq -n \
    --arg id "${DOKPLOY_COMPOSE_ID}" \
    --arg title "${DEPLOY_TITLE:-GitHub Actions deploy}" \
    '{composeId: $id, title: $title}' |
    curl --silent --show-error --fail-with-body "${headers[@]}" -X POST "${api}/compose.deploy" --data @- >/dev/null

# Dokploy queues the deployment; poll until it is done or failed (up to 15 minutes).
status=""
for _ in $(seq 1 90); do
    sleep 10
    status="$(list_deployments | jq -r --argjson previous "${previous_ids}" \
        '[.[] | select(.deploymentId as $id | $previous | any(. == $id) | not)] | sort_by(.createdAt) | last | .status // "queued"')"
    echo "Deployment status: ${status}"
    case "${status}" in
        done) break ;;
        error)
            echo "::error::Dokploy deployment failed. See the deployment log in Dokploy."
            exit 1
            ;;
    esac
done

if [[ "${status}" != "done" ]]; then
    echo "::error::Timed out waiting for the Dokploy deployment."
    exit 1
fi

# The containers are up; give the API time to finish starting behind the migrator, then check the site.
echo "Checking ${SITE_URL}..."
curl --silent --show-error --fail --output /dev/null \
    --retry 18 --retry-delay 10 --retry-all-errors --max-time 30 \
    "${SITE_URL}"
echo "Site is up."
