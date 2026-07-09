#!/usr/bin/env python3
"""Tiny static server for the WebGL playable.

Serves Builds/WebGL and sends the right headers for Brotli/Gzip pre-compressed
files so the browser decompresses them natively (fast). Opens the browser on
start. Used by run.command.
"""
import http.server
import os
import socketserver
import sys
import threading
import webbrowser

PORT = 8080
# Serve the folder passed as the first argument, else the default build dir.
if len(sys.argv) > 1:
    ROOT = os.path.abspath(sys.argv[1])
else:
    ROOT = os.path.abspath(
        os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Builds", "WebGL"))

TYPES = {
    ".wasm": "application/wasm",
    ".js": "application/javascript",
    ".data": "application/octet-stream",
    ".html": "text/html",
    ".json": "application/json",
}


class Handler(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=ROOT, **kwargs)

    def end_headers(self):
        path = self.translate_path(self.path)
        enc = None
        if path.endswith(".br"):
            enc = "br"
            path = path[:-3]
        elif path.endswith(".gz"):
            enc = "gzip"
            path = path[:-3]
        if enc:
            self.send_header("Content-Encoding", enc)
            ext = os.path.splitext(path)[1]
            if ext in TYPES:
                # overwrite the guessed content-type for the .br/.gz wrapper
                self._ctype = TYPES[ext]
        super().end_headers()

    def guess_type(self, path):
        for suffix in (".br", ".gz"):
            if path.endswith(suffix):
                inner = os.path.splitext(path[: -len(suffix)])[1]
                return TYPES.get(inner, "application/octet-stream")
        ext = os.path.splitext(path)[1]
        return TYPES.get(ext, super().guess_type(path))

    def log_message(self, *args):
        pass  # keep the console quiet


def main():
    if not os.path.isdir(ROOT):
        print("No build found at", ROOT)
        print("Build it first in Unity:  Build > WebGL Playable")
        sys.exit(1)

    url = f"http://localhost:{PORT}/index.html"
    socketserver.TCPServer.allow_reuse_address = True
    with socketserver.TCPServer(("127.0.0.1", PORT), Handler) as httpd:
        print("Cut The Rope playable running at", url)
        print("Press Ctrl+C to stop.")
        threading.Timer(0.8, lambda: webbrowser.open(url)).start()
        try:
            httpd.serve_forever()
        except KeyboardInterrupt:
            print("\nStopped.")


if __name__ == "__main__":
    main()
