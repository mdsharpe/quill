#!/usr/bin/env python3
import base64
import os
import re
import select
import shutil
import socket
import socketserver
import subprocess
import sys
import threading
from pathlib import Path
from urllib.parse import unquote, urlsplit

REPO_ROOT = Path(__file__).resolve().parent.parent


def sanitize(text):
    return re.sub(r"(?i)(https?://)[^\s@]+@", r"\1<redacted>@", text)


def read_headers(connection):
    data = b""
    while b"\r\n\r\n" not in data:
        chunk = connection.recv(65536)
        if not chunk:
            break
        data += chunk
        if len(data) > 1048576:
            raise ValueError("Header too large")
    if b"\r\n\r\n" in data:
        head, rest = data.split(b"\r\n\r\n", 1)
        return head + b"\r\n\r\n", rest
    return data, b""


def relay_connection(client, upstream_address, proxy_authorization):
    upstream = None
    try:
        client.settimeout(30)
        request, request_rest = read_headers(client)
        lines = request.split(b"\r\n")
        request_parts = lines[0].split(b" ")
        if len(request_parts) < 2 or request_parts[0].upper() != b"CONNECT":
            client.sendall(b"HTTP/1.1 405 Method Not Allowed\r\nContent-Length: 0\r\n\r\n")
            return

        destination = request_parts[1].decode("ascii", "replace")
        hostname, separator, port = destination.rpartition(":")
        hostname = hostname.lower()
        allowed_host = hostname == "nuget.org" or hostname.endswith(".nuget.org")
        if not separator or port != "443" or not allowed_host:
            client.sendall(b"HTTP/1.1 403 Forbidden\r\nContent-Length: 0\r\n\r\n")
            return

        headers = [
            line
            for line in lines[1:]
            if line and not line.lower().startswith(b"proxy-authorization:")
        ]
        headers.append(b"Proxy-Authorization: " + proxy_authorization)
        outbound_request = b"\r\n".join([lines[0]] + headers) + b"\r\n\r\n" + request_rest

        upstream = socket.create_connection(upstream_address, timeout=30)
        upstream.settimeout(30)
        upstream.sendall(outbound_request)
        response, response_rest = read_headers(upstream)
        status_line = response.split(b"\r\n", 1)[0].decode("ascii", "replace")
        status_parts = status_line.split(" ")
        client.sendall(response + response_rest)
        if len(status_parts) < 2 or status_parts[1] != "200":
            return

        client.settimeout(None)
        upstream.settimeout(None)
        while True:
            readable, _, exceptional = select.select(
                [client, upstream], [], [client, upstream], 120
            )
            if exceptional or not readable:
                return
            for source in readable:
                data = source.recv(65536)
                if not data:
                    return
                destination_socket = upstream if source is client else client
                destination_socket.sendall(data)
    except (OSError, ValueError):
        return
    finally:
        client.close()
        if upstream is not None:
            upstream.close()


class RelayHandler(socketserver.BaseRequestHandler):
    def handle(self):
        relay_connection(
            self.request,
            self.server.upstream_address,
            self.server.proxy_authorization,
        )


class RelayServer(socketserver.ThreadingMixIn, socketserver.TCPServer):
    daemon_threads = True
    allow_reuse_address = True

    def __init__(self, upstream_url):
        parsed = urlsplit(upstream_url)
        username = unquote(parsed.username or "")
        password = unquote(parsed.password or "")
        credential = base64.b64encode(f"{username}:{password}".encode()).decode()
        self.upstream_address = (parsed.hostname, parsed.port or 80)
        self.proxy_authorization = f"Basic {credential}".encode()
        super().__init__(("127.0.0.1", 0), RelayHandler)

    def handle_error(self, request, client_address):
        pass


def run_restore(dotnet, arguments, env):
    process = subprocess.Popen(
        [dotnet, "restore", *arguments],
        cwd=REPO_ROOT,
        env=env,
        stdout=subprocess.PIPE,
        stderr=subprocess.STDOUT,
        text=True,
        errors="replace",
    )
    output = []
    for line in process.stdout:
        clean_line = sanitize(line)
        output.append(clean_line)
        print(clean_line, end="", flush=True)
    return process.wait(), "".join(output)


def main():
    arguments = sys.argv[1:]
    env = os.environ.copy()
    local_bin = Path.home() / ".local" / "bin"
    env["PATH"] = str(local_bin) + os.pathsep + env.get("PATH", "")
    dotnet = shutil.which("dotnet", path=env["PATH"])
    if dotnet is None:
        print("dotnet was not found. Run scripts/bootstrap-dotnet.sh first.", file=sys.stderr)
        return 1

    return_code, output = run_restore(dotnet, arguments, env)
    if return_code == 0:
        return 0

    failure = output.lower()
    if not all(token in failure for token in ("nu1301", "proxy tunnel", "403")):
        return return_code

    upstream_url = env.get("HTTPS_PROXY") or env.get("https_proxy")
    if not upstream_url:
        return return_code
    parsed = urlsplit(upstream_url)
    if not parsed.hostname or parsed.username is None:
        print("The proxy failure matches, but no authenticated upstream proxy is available.", file=sys.stderr)
        return return_code

    print(
        "Normal restore hit the known proxy CONNECT 403; retrying with a loopback-only authentication relay.",
        flush=True,
    )
    subprocess.run(
        [dotnet, "build-server", "shutdown"],
        cwd=REPO_ROOT,
        env=env,
        stdout=subprocess.DEVNULL,
        stderr=subprocess.DEVNULL,
        check=False,
    )

    try:
        server = RelayServer(upstream_url)
    except OSError as error:
        print(f"Could not start the loopback relay: {type(error).__name__}", file=sys.stderr)
        return return_code

    thread = threading.Thread(target=server.serve_forever, daemon=True)
    thread.start()
    relay_env = env.copy()
    local_proxy = f"http://127.0.0.1:{server.server_address[1]}"
    for name in ("HTTP_PROXY", "HTTPS_PROXY", "http_proxy", "https_proxy"):
        relay_env[name] = local_proxy
    relay_env["DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER"] = "1"
    relay_env["MSBUILDDISABLENODEREUSE"] = "1"
    if any(argument.startswith("-nodeReuse:") for argument in arguments):
        fallback_arguments = arguments
    else:
        fallback_arguments = [*arguments, "-nodeReuse:false"]

    try:
        fallback_code, _ = run_restore(dotnet, fallback_arguments, relay_env)
        return fallback_code
    finally:
        server.shutdown()
        server.server_close()
        thread.join(timeout=5)


if __name__ == "__main__":
    sys.exit(main())
