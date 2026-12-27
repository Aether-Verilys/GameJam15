#!/usr/bin/env python3
"""
Local HTTP preview server for Unity WebGL builds.
Properly sets MIME types and Content-Encoding headers for .gz / .br / .wasm files.

Usage:
    python3 scripts/serve_webgl.py [build_dir] [port]
    python3 scripts/serve_webgl.py Builds/WebGL 8080
"""

import http.server
import os
import socketserver
import sys
import webbrowser


class UnityWebGLRequestHandler(http.server.SimpleHTTPRequestHandler):
    def end_headers(self):
        path = self.path.split("?", 1)[0]
        if path.endswith(".gz"):
            self.send_header("Content-Encoding", "gzip")
        elif path.endswith(".br"):
            self.send_header("Content-Encoding", "br")
        self.send_header("Cache-Control", "no-store")
        super().end_headers()

    def guess_type(self, path):
        clean_path = path
        if clean_path.endswith(".gz"):
            clean_path = clean_path[:-3]
        elif clean_path.endswith(".br"):
            clean_path = clean_path[:-3]

        if clean_path.endswith(".wasm"):
            return "application/wasm"
        if clean_path.endswith(".js"):
            return "application/javascript"
        if clean_path.endswith(".data"):
            return "application/octet-stream"
        return super().guess_type(clean_path)


def main():
    build_dir = sys.argv[1] if len(sys.argv) > 1 else "Builds/WebGL"
    port = int(sys.argv[2]) if len(sys.argv) > 2 else 8080

    abs_dir = os.path.abspath(build_dir)
    if not os.path.isdir(abs_dir):
        print(f"[Error] Build directory not found: {abs_dir}")
        print("请先在 Unity 菜单栏运行 GameJam -> Build WebGL 构建网页版。")
        sys.exit(1)

    os.chdir(abs_dir)
    socketserver.TCPServer.allow_reuse_address = True
    with socketserver.TCPServer(("127.0.0.1", port), UnityWebGLRequestHandler) as httpd:
        url = f"http://127.0.0.1:{port}/"
        print(f"Serving Unity WebGL build from: {abs_dir}")
        print(f"Open in browser: {url}")
        print("Press Ctrl+C to stop.")
        try:
            webbrowser.open(url)
        except Exception:
            pass
        try:
            httpd.serve_forever()
        except KeyboardInterrupt:
            print("\nServer stopped.")


if __name__ == "__main__":
    main()
