#!/usr/bin/env bash
# Starts the application on a virtual screen, waits for its window, and fails when any part of it
# tries to use the internet. Local sockets (AF_UNIX) are needed to draw a window on Linux.
set -euo pipefail

application=$(realpath "$1")
work=$(mktemp -d)
export work application XDG_DATA_HOME="$work/data"
mkdir -p "$XDG_DATA_HOME"

xvfb-run --auto-servernum bash -euo pipefail -c '
  strace -f -qq -e trace=connect,sendto,sendmsg,bind -o "$work/trace.txt" "$application" &
  tracer=$!
  timeout 60 xdotool search --sync --onlyvisible --name "^LocalCashbook$" > /dev/null
  sleep 10
  pkill -x LocalCashbook
  wait "$tracer" || true
'

if ! grep -q "AF_UNIX" "$work/trace.txt"; then
  echo "Nothing was recorded, so this check proves nothing." >&2
  exit 1
fi

if grep -E "AF_INET6?|AF_PACKET" "$work/trace.txt"; then
  echo "The application tried to use the network." >&2
  exit 1
fi

echo "The window opened, and no internet connection was attempted."
