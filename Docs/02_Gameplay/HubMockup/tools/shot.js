// Снимок макета в headless Edge: node tools/shot.js out.png x,z,yaw[,pitch] [ширина,высота]   — прогулка из точки плана
//                                 node tools/shot.js out.png cut [ширина,высота]               — разрез сверху с метками ID
// yaw 0 — на север, 90 — на запад. Ошибки страницы печатаются из лога Edge (строки Uncaught и console).
const { spawnSync } = require('child_process'), fs = require('fs'), os = require('os'), path = require('path');
const [out, at, size = '1280,720'] = process.argv.slice(2), root = path.join(__dirname, '..'), profile = fs.mkdtempSync(path.join(os.tmpdir(), 'hub-shot-'));
const edge = 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', url = `file:///${path.join(root, 'index.html').replace(/\\/g, '/')}#${at === 'cut' ? 'm=cut' : `m=walk&at=${at}&clean`}&full`;
const r = spawnSync(edge, ['--headless=new', `--screenshot=${path.resolve(out)}`, '--virtual-time-budget=40000', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--hide-scrollbars',
  `--window-size=${size}`, '--enable-logging=stderr', '--v=0', `--user-data-dir=${profile}`, url], { encoding: 'utf8', timeout: 240000 }), log = (r.stderr || '') + (r.stdout || '');
log.split('\n').filter(l => /Uncaught|Error/.test(l)).forEach(l => console.log(l.replace(/^.*?(Uncaught|"[^"]*")/, '$1').slice(0, 400)));
fs.rmSync(profile, { recursive: true, force: true });
console.log(fs.existsSync(out) ? `${out}: ${(fs.statSync(out).size / 1024).toFixed(0)} KB` : 'нет снимка');
