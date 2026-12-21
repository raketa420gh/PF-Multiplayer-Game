// Выгрузка макета хаба в игру: открывает index.html#export в headless Edge и пишет export/hub.json, который читает HubBlockoutBuilder
// (Tools/Game/Dungeon/Hub/Apply Mockup), слой «Оживление» index.html#exportlive → export/live.json.gz и пустой файл деталей Assets/Game/Meshes/Dungeon/Detail/Hub.catdetail (формат CatacombDetailBuilder.Write: число деталей, затем детали).
// Запуск: node Docs/02_Gameplay/HubMockup/tools/export.js
const { execFileSync } = require('child_process'), fs = require('fs'), os = require('os'), path = require('path');
const root = path.join(__dirname, '..'), edge = 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe';
const page = hash => {
  const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'hub-export-'));
  const dom = execFileSync(edge, ['--headless=new', '--dump-dom', '--virtual-time-budget=5000', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--window-size=1280,720',
    `--user-data-dir=${profile}`, `file:///${path.join(root, 'index.html').replace(/\\/g, '/')}#${hash}`], { maxBuffer: 1 << 28, encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] });
  fs.rmSync(profile, { recursive: true, force: true });

  return [dom.match(/<pre id="export">([\s\S]*?)<\/pre>/), (dom.match(/<title>([\s\S]*?)<\/title>/) || [])[1] || ''];
};
const [match, title] = page('export&check');

if (!match)
  throw new Error(`В DOM нет <pre id="export">: three.js не загрузился или в 3D-блоке ошибка (${title})`);

// страница сама проверяет раскладку: станции достижимы от G2, точки появления свободны, выхода за контур нет
if (!/bad=\[\] leak=0 /.test(title))
  throw new Error(`Макет не прошёл проверку: ${title}`);

const json = match[1].replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&amp;/g, '&'), data = JSON.parse(json);
fs.mkdirSync(path.join(root, 'export'), { recursive: true });
fs.writeFileSync(path.join(root, 'export', 'hub.json'), json);
// слоя детализации у макета нет: файл деталей пишется пустым, чтобы в игре не остались детали прошлой раскладки
const detail = path.join(root, '../../../Assets/Game/Meshes/Dungeon/Detail/Hub.catdetail');
fs.writeFileSync(detail, Buffer.alloc(4));
console.log(title);
console.log(`hub.json: ${(json.length / 1024).toFixed(0)} KB, meshes ${data.meshes.length}, raw ${data.geos.length}, materials ${data.mats.length}, lights ${data.lights.length}, markers ${data.markers.length}`);

// слой «Оживление» (live.js): его читает HubLifeBuilder (Tools/Game/Dungeon/Hub/Apply Life)
const [life, state] = page('exportlive');

if (!life)
  throw new Error(`Слой «Оживление» не выгрузился: ${state}`);

fs.writeFileSync(path.join(root, 'export', 'live.json.gz'), require('zlib').gzipSync(life[1], { level: 9 }));
const l = JSON.parse(life[1]);
console.log(`live.json: ${(life[1].length / 1024).toFixed(0)} KB, nodes ${l.nodes.length}, meshes ${l.geos.length}, vertices ${l.geos.reduce((s, g) => s + g.v.length * 0.75 / 32, 0) | 0}, triangles ${l.geos.reduce((s, g) => s + g.i.length * 0.75 / 12, 0) | 0}, lights ${l.lights.length}, colliders ${l.cols.length}, dropped ${l.drop.length}`);
