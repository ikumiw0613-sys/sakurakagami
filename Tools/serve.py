# 書き出した Web 版を手元で配信する: python Tools/serve.py [ポート]
# 標準の http.server は大きなファイルの最後で接続が切れることがあるため、接続を保つ HTTP/1.1 で送り、圧縮の印も付ける
import functools, os, sys
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Builds', 'web')
class H(SimpleHTTPRequestHandler):
    protocol_version = 'HTTP/1.1'
    def guess_type(self, path):
        for end, t in (('.wasm.unityweb', 'application/wasm'), ('.js.unityweb', 'text/javascript'), ('.data.unityweb', 'application/octet-stream')):
            if path.endswith(end): return t
        return super().guess_type(path)
    def end_headers(self):
        if self.path.split('?')[0].endswith('.unityweb'): self.send_header('Content-Encoding', 'gzip')
        self.send_header('Cache-Control', 'no-cache'); super().end_headers()
port = int(sys.argv[1]) if len(sys.argv) > 1 else 8123
print('http://localhost:%d' % port, flush=True); ThreadingHTTPServer(('127.0.0.1', port), functools.partial(H, directory=ROOT)).serve_forever()
