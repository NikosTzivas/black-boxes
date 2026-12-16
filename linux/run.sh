#!/usr/bin/env bash
# Starts Black Boxes from this folder (no installation needed).
cd "$(dirname "$0")" || exit 1
exec python3 -m blackboxes "$@"
