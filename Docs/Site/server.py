"""Marrowdeep dev wiki server (stdlib only).

Serves the whole Docs/ folder read-only at http://127.0.0.1:8765/ (the wiki is /Site/, tool pages keep their own paths)
and saves wiki edits: POST /api/save {file, text}, POST /api/delete {file}. Paths are relative to Docs/; writes go only
to Site/content/**, to the pipeline source files listed in manifest "kept" or to TOOL_FILES (atlas notes, skeleton animation picks). bundle.js (content snapshot for file://)
is generated live when served and rewritten on disk at start and after every change.
    py server.py            serve and open nothing
    py server.py --bundle   only rewrite bundle.js
"""
import http.server, json, os, sys

PORT = 8765
SITE = os.path.dirname(os.path.abspath(__file__))
DOCS = os.path.dirname(SITE)
CONTENT = os.path.join(SITE, 'content')
MANIFEST = os.path.join(CONTENT, 'manifest.json')
TOOL_FILES = ('LevelMockups/Atlas/notes.json', 'Tasks/SkeletonAnimations/picks.json')  # files embedded tools save through /api/save


def read(path):
    with open(path, encoding='utf-8-sig') as f:
        return f.read()


def bundle():
    manifest = json.loads(read(MANIFEST))
    files = {'Site/content/manifest.json': read(MANIFEST), 'Site/content/tags.json': read(os.path.join(CONTENT, 'tags.json'))}
    for s in manifest['sections']:
        for p in s['pages']:
            path = os.path.join(DOCS, p['file'])
            files[p['file']] = read(path) if os.path.isfile(path) else ''
    return 'window.SITE_BUNDLE = ' + json.dumps({'files': files}, ensure_ascii=False) + ';\n'


def write_bundle():
    with open(os.path.join(SITE, 'bundle.js'), 'w', encoding='utf-8', newline='\n') as f:
        f.write(bundle())


def target(rel):
    """Absolute path for a writable wiki file, or None."""
    if not isinstance(rel, str) or '\\' in rel or not rel.endswith(('.md', '.txt', '.json')):
        return None
    path = os.path.realpath(os.path.join(DOCS, rel))
    if path.startswith(os.path.realpath(CONTENT) + os.sep):
        return path
    kept = json.loads(read(MANIFEST)).get('kept', []) + list(TOOL_FILES)
    return path if rel in kept and path == os.path.realpath(os.path.join(DOCS, rel)) else None


class Handler(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *a, **kw):
        super().__init__(*a, directory=DOCS, **kw)

    def end_headers(self):
        self.send_header('Cache-Control', 'no-store')
        super().end_headers()

    def reply(self, code, body, ctype='text/plain; charset=utf-8'):
        data = body.encode('utf-8')
        self.send_response(code)
        self.send_header('Content-Type', ctype)
        self.send_header('Content-Length', str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def do_GET(self):
        path = self.path.split('?')[0]
        if path == '/':
            self.send_response(302)
            self.send_header('Location', '/Site/')
            self.end_headers()
        elif path == '/api/ping':
            self.reply(200, 'ok')
        elif path == '/Site/bundle.js':
            self.reply(200, bundle(), 'text/javascript; charset=utf-8')
        else:
            super().do_GET()

    def do_POST(self):
        if self.headers.get('Origin', 'http://127.0.0.1:%d' % PORT) not in ('http://127.0.0.1:%d' % PORT, 'http://localhost:%d' % PORT):
            return self.reply(403, 'foreign origin')
        try:
            req = json.loads(self.rfile.read(int(self.headers.get('Content-Length', 0))).decode('utf-8'))
        except ValueError:
            return self.reply(400, 'bad json')
        path = target(req.get('file'))
        if not path:
            return self.reply(403, 'path not allowed: %r' % req.get('file'))
        if self.path == '/api/save':
            text = req.get('text')
            if not isinstance(text, str):
                return self.reply(400, 'no text')
            if path.endswith('.json'):
                try:
                    json.loads(text)
                except ValueError:
                    return self.reply(400, 'invalid json')
            os.makedirs(os.path.dirname(path), exist_ok=True)
            with open(path, 'w', encoding='utf-8', newline='\n') as f:
                f.write(text.replace('\r\n', '\n'))
        elif self.path == '/api/delete':
            if not path.startswith(os.path.realpath(CONTENT) + os.sep) or path.endswith('.json'):
                return self.reply(403, 'not deletable')
            if os.path.isfile(path):
                os.remove(path)
        else:
            return self.reply(404, 'unknown api')
        write_bundle()
        self.reply(200, 'ok')

    def log_message(self, fmt, *args):
        if self.command == 'POST':
            super().log_message(fmt, *args)


if __name__ == '__main__':
    write_bundle()
    if '--bundle' in sys.argv:
        sys.exit(0)
    print('Marrowdeep wiki: http://127.0.0.1:%d/Site/  (Ctrl+C to stop)' % PORT)
    http.server.ThreadingHTTPServer(('127.0.0.1', PORT), Handler).serve_forever()
