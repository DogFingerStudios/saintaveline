#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")"
for command in dotnet node npm curl; do
    command -v "$command" >/dev/null || { echo "Missing $command"; exit 1; }
done
if [[ ! -x Client/node_modules/.bin/vite || Client/package-lock.json -nt Client/node_modules/.package-lock.json ]]; then
    (cd Client && npm ci --no-audit --no-fund)
fi
export DOTNET_HOSTBUILDER__RELOADCONFIGONCHANGE=false DOTNET_USE_POLLING_FILE_WATCHER=1
dotnet build Server --nologo -p:UseSharedCompilation=false
api=http://127.0.0.1:5180
ui=http://127.0.0.1:5173
for url in "$api" "$ui"; do
    if curl -s --max-time 1 "$url" >/dev/null; then
        echo "$url already in use"; exit 1
    fi
done
cleanup() {
    trap - EXIT INT TERM
    for pid in ${client:-} ${server:-}; do
        kill "$pid" 2>/dev/null || true
    done
    wait || true
}
trap cleanup EXIT
trap 'exit 0' INT TERM
(cd Server && exec dotnet bin/Debug/net10.0/Server.dll) &
server=$!
(cd Client && exec node node_modules/vite/bin/vite.js) &
client=$!
ready=false
for i in {1..450}; do
    kill -0 "$server" "$client" || exit 1
    if curl --max-time 2 -fs "$api/api/plan" >/dev/null && curl --max-time 2 -fs "$ui/" >/dev/null; then
        ready=true; break
    fi
    sleep .2
done
$ready || { echo "Startup timed out"; exit 1; }
echo "Saint Aveline NPC Simulator   $ui   |   Ctrl+C to stop"
if [[ "${NO_OPEN:-0}" != 1 ]]; then
    if [[ $(uname) == Darwin ]]; then
        open "$ui" || true
    elif command -v xdg-open >/dev/null; then
        xdg-open "$ui" || true
    fi
fi
while kill -0 "$client" "$server" 2>/dev/null; do sleep 1; done
