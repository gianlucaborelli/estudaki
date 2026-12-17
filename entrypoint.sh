#!/bin/bash
set -e

dotnet /app/backend/Estudaki.Api.dll &
BACKEND_PID=$!

# ADDRESS_HEADER/XFF_DEPTH: the visitor's IP is the last X-Forwarded-For entry (added by
# Traefik); it is forwarded to the API for per-client rate limiting.
PORT=3000 HOST=0.0.0.0 HOST_HEADER=x-forwarded-host PROTOCOL_HEADER=x-forwarded-proto \
    ADDRESS_HEADER=x-forwarded-for XFF_DEPTH=1 \
    node /app/frontend/build/index.js &
FRONTEND_PID=$!

PORT=4000 node /app/backoffice/server/server.mjs &
BACKOFFICE_PID=$!

shutdown() {
    kill -TERM "$BACKEND_PID" "$FRONTEND_PID" "$BACKOFFICE_PID" 2>/dev/null
}
trap shutdown TERM INT

# Exit as soon as any process dies, so the container restarts and all three come back up together.
wait -n "$BACKEND_PID" "$FRONTEND_PID" "$BACKOFFICE_PID"
EXIT_CODE=$?

shutdown
wait
exit $EXIT_CODE
