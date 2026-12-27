"""Package only the Sakura WebGL runtime, then optionally run it from the ZIP."""
import argparse
import gzip
import os
import subprocess
import tempfile
import threading
from functools import partial
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parents[1]
FILES = ["index.html", "Build/web.loader.js", "Build/web.framework.js.unityweb",
         "Build/web.wasm.unityweb", "Build/web.data.unityweb"]


def package(src, archive):
    html = (src / "index.html").read_text(encoding="utf-8")
    for name in FILES[1:]:
        path = src / name
        if name not in html or not path.stat().st_size:
            raise ValueError(f"Missing reference or empty file: {name}")
        if name.endswith(".unityweb"):
            with gzip.open(path) as data:
                first = data.read(4)
                if not first or (".wasm." in name and first != b"\0asm"):
                    raise ValueError(f"Invalid payload: {name}")
                while data.read(1024 * 1024):
                    pass  # Read through EOF to verify gzip length and CRC.
    with ZipFile(archive, "w") as z:
        for name in FILES:
            z.write(src / name, name)
    with ZipFile(archive) as z:
        if z.testzip():
            raise ValueError("ZIP integrity check failed")


def smoke(archive, directory):
    with ZipFile(archive) as z:
        z.extractall(directory)
    # Plain static hosting: exercise Unity's decompression fallback.
    class Handler(SimpleHTTPRequestHandler):
        protocol_version = "HTTP/1.1"

    handler = partial(Handler, directory=str(directory))
    with ThreadingHTTPServer(("127.0.0.1", 0), handler) as server:
        threading.Thread(target=server.serve_forever, daemon=True).start()
        try:
            subprocess.run(["node", str(ROOT / "Tools/web_smoke.cjs"),
                            f"http://127.0.0.1:{server.server_port}"], check=True, timeout=150)
        finally:
            server.shutdown()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, default=ROOT / "Builds/web")
    parser.add_argument("--smoke", action="store_true")
    args = parser.parse_args()
    out = ROOT / "Builds/sakurakagami-web.zip"
    out.parent.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir=out.parent) as tmp:
        archive = Path(tmp) / "game.zip"
        package(args.source, archive)
        if args.smoke:
            smoke(archive, Path(tmp) / "preview")
        os.replace(archive, out)
    print(f"OK: {out} ({out.stat().st_size:,} bytes)")
