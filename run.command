#!/bin/bash
# Double-click to play: starts a local server and opens the game in your browser.
cd "$(dirname "$0")" || exit 1
exec python3 tools/server.py
