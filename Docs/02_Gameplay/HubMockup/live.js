// Слой «Оживление» макета хаба: декор, механизм, свет, частицы и звук поверх блокаута из hub.js. В игру уходит отдельно: #exportlive → dump() → export/live.json.gz → HubLifeBuilder.
// engine.js зовёт: LIVE.build(kit) после постройки блокаута, LIVE.tick(t, dt) каждый кадр, LIVE.render() вместо простого рендера. Без слоя: #raw или кнопка «Оживление».
// Тяга Ствола крутит вертушку A5.2 → вал с цевочной шестернёй A5.1 → колесо A5 → нория A5.3.
'use strict';
window.LIVE = (() => {
const { PI, sin, cos, min, max, hypot, random } = Math, V3 = THREE.Vector3, rad = d => d * PI / 180, clamp = (v, a, b) => max(a, min(b, v)), smooth = (a, b, v) => { const t = clamp((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };

// Элементы слоя: [ID, имя, что это, x, z, радиус обхода]. У напольных есть место: его обходят прогулка и расчёт маршрутов.
const at = (deg, u, v, r) => [...oc(deg, u, v), r];
const ITEMS = [
  ['A5.1', 'Цевочная шестерня', 'вал от вертушки к колесу'], ['A5.2', 'Вертушка тяги', 'шесть лопастей в горле Ствола: их крутит тяга из глубины, лопасти режут синий свет на лучи по своду'],
  ['A5.3', 'Нория', 'цепь ковшей: черпает со дна синюю пыль, в верхней точке часть просыпается обратно; людей не поднимает'], ['A5.4', 'Балка и подкосы', 'балка колеса в барабане, каменные кронштейны под концами'],
  ['A10', 'Лучи и туман Ствола', 'вращающиеся лучи, туман в горле, пыль'], ['A11', 'Оборванные цепи клети', 'то, что осталось от клети; качаются под балкой'], ['A12', 'Венец парапета', 'восемь тумб с железным обручем'],
  ['B6', 'Столбы и рёбра', 'стиль C: тёсаные блоки на уступчатой базе, железные обручи, капитель раструбом; рёбра идут к барабану'], ['B7', 'Карнизы', 'стиль C: кронштейны с перехватом под плитой, тяга на 5,5 м, цоколь'], ['B8', 'Порталы проёмов', 'стиль C: косяки со срезанными углами, столбы с обручами, притолока под скобами, плита с ремеслом комнаты'],
  ['B9', 'Знамёна', 'Дом Весов у лавок и ворот, Собор у капеллы'], ['B10', 'Люстры-колёса', 'четыре люстры на цепях'], ['B11', 'Короли Морнхейма', 'шесть статуй в нишах над порталами'], ['B12', 'Мозаика пола', 'два латунных кольца и лучи к проёмам'],
  ['B13.1', 'Скамья у очага', '', HEARTH[0] - 0.66, HEARTH[1] - 1.26, 0.5], ['B13.2', 'Скамья у очага', '', HEARTH[0] - 1.35, HEARTH[1] + 0.43, 0.5],
  ['B19', 'Барабан', 'над залом: стены до 24 м, по два окна на грань, свод до 28 м; внутри колесо'], ['B20', 'Окна зала', 'шесть окон над воротами, каптёркой и счётной — со стороны долины; стекло мутное, неба не видно'], ['B21', 'Дневной свет', 'косые столбы света с юго-запада, пятна ложатся к якорям и входу в жилой ряд'],
  ['N3', 'Дверь соседа', 'знак рудокопа'], ['N4', 'Дверь соседа', 'знак подмастерья кузни; окно закрыто ставнем'], ['N5', 'Дверь соседки', 'знак Собора; за окном кто-то ходит'], ['N6', 'Дверь соседа', 'знак ключника'], ['N7', 'Соседка', 'безымянная, провожает взглядом', ...at(45, -2.9, 10.35, 0.4)], ['N8', 'Галерея', 'второй этаж жилого ряда, живут и там'], ['N9', 'Бельё', 'верёвки между галереями'], ['N10.1', 'Скарб', '', ...at(45, -3.6, 13.6, 0.5)], ['N10.2', 'Лавка', '', ...at(45, 3.7, 10.4, 0.5)],
  ['F0', 'Фасад дома', 'портал с ключом, фонари, окна, коврик'], ['F8', 'Очаг дома', '', ...at(45, 3.5, 17.2, 0.7)], ['F9', 'Заложенный проём', 'задел под вторую комнату, когда дом начнут прокачивать'], ['F10', 'Стол', '', ...at(45, 1.6, 17.1, 0.6)],
  ['D14', 'Окна капеллы', 'два окна по сторонам алтаря'],
  ['B14.1', 'Бочки каптёрки', 'припасы у окна выдачи', ...at(225, 2.9, -0.95, 0.65)], ['B14.2', 'Ящики каптёрки', 'припасы у окна выдачи', ...at(225, -2.9, -0.9, 0.65)],
  ['B15', 'Рудная тележка', 'оссарит, вынутый из жилы, мёртв и не светит', ...at(270, 3.7, -1.2, 0.8)], ['B16', 'Стойка щитов бронника', '', ...at(315, 3.3, -0.65, 0.55)],
  ['B17', 'Крысы', 'две, бегают вдоль стен'], ['C2.3', 'Подмастерье', 'безымянный, бьёт по наковальне', ...at(270, 2.2, 3.5, 0.4)], ['C2.4', 'Мехи', 'раздувают горн', ...at(270, 1.75, 7, 0.6)],
  ['C2.5', 'Верстак кузни', 'заготовки и клещи', ...at(270, -3.7, 5.2, 0.8)], ['C2.6', 'Закалочная бочка', '', ...at(270, 3.5, 2.2, 0.45)],
  ['D11', 'Кадило', 'качается перед алтарём, дымит'], ['D12', 'Свечи алтаря', 'свечи на ступени и на стойках'], ['D13.1', 'Скамья капеллы', '', ...at(90, -1.9, 7.6, 0.55)], ['D13.2', 'Скамья капеллы', '', ...at(90, -1.9, 6.3, 0.55)],
  ['E9', 'Щиты и клинки на стенах', ''], ['G4', 'Поднятая решётка ворот', ''], ['X1', 'Толчок Хребта', 'раз в полторы минуты: гул, пыль со свода, люстры качаются, Ствол вспыхивает'],
];
const IT = Object.fromEntries(ITEMS.map(i => [i[0], i])), circles = ITEMS.filter(i => i[5]).map(i => [i[3], i[4], i[5]]);

let DUMP = 0, K, root, cut, L, ML, dyn, lights, flames, parts, SUN = new V3(0.5, -0.7071, -0.5), quake = -99, nextQuake = 45, amp = 0.012, T = 0, hit = -99, U;

// ───────── материалы ─────────
const texCache = {};
function tx(name, tile, srgb, oy) {
  const t = new THREE.Texture(); t.userData = { name, tile, oy: oy || 0 }; t.wrapS = t.wrapT = THREE.RepeatWrapping; t.repeat.set(1 / tile, 1 / tile); if (oy) t.offset.y = oy; t.anisotropy = 8; if (srgb) t.encoding = THREE.sRGBEncoding;
  const im = texCache[name] || (texCache[name] = Object.assign(new Image(), { src: HUB_ASSETS.tex[name] })), done = () => { t.image = im; t.needsUpdate = true; };
  if (im.complete && im.width) done(); else im.addEventListener('load', done);

  return t;
}
const col = (hex, k = 1) => new THREE.Color(hex).convertSRGBToLinear().multiplyScalar(k), plane = new THREE.Plane(new V3(0, -1, 0), 2.72);
function materials(base) {
  if (ML) return ML;
  const std = (o, tex, tile, oy) => { const m = new THREE.MeshStandardMaterial(Object.assign({ roughness: 0.92, metalness: 0, envMapIntensity: 0.5, side: THREE.DoubleSide }, o)); if (tex) { m.map = tx(tex + '_Color', tile, true, oy); m.normalMap = tx(tex + '_Normal', tile, false, oy); } m.userData.bake = 1; return m; };
  const g = (r, gg, b) => new THREE.Color(r, gg, b), wall = std({ color: g(1.25, 1.2, 1.12) }, 'wall', 4.8, 1 - 5.72 / 4.8 % 1);
  const floor = std({ color: g(0.95, 0.92, 0.9), roughness: 0.85 }, 'floor', 3.4); floor.roughnessMap = tx('floor_ARM', 3.4);
  L = {
    wall, carve: std({ color: g(1.35, 1.5, 1.6), roughness: 0.85 }, 'carve', 1.6), dome: std({ color: g(1.05, 1.02, 1) }, 'wall', 4.8), inlay: std({ color: g(0.4, 0.38, 0.38), roughness: 0.5 }, 'carve', 1.2),
    timber: std({ color: g(0.75, 0.58, 0.42) }, 'wood', 1.3), iron: std({ color: g(0.55, 0.57, 0.62), roughness: 0.5, metalness: 0.55, envMapIntensity: 1.4 }, 'rust', 1.25), brass: std({ color: col(0xc79a48), roughness: 0.38, metalness: 0.5, envMapIntensity: 1.5 }),
    wax: std({ color: col(0xd9c9a0) }), bone: std({ color: col(0xb9ab8c) }), mortar: std({ color: g(0.36, 0.38, 0.4) }, 'carve', 1.6), hew0: std({ color: g(1.0, 1.08, 1.12), roughness: 0.9 }, 'carve', 1.5), hew1: std({ color: g(0.84, 0.92, 0.97), roughness: 0.9 }, 'carve', 1.7), hew2: std({ color: g(1.14, 1.2, 1.22), roughness: 0.9 }, 'carve', 1.3), black: std({ color: col(0x0c0b0a) }), leather: std({ color: col(0x4a2f1c), roughness: 0.7 }), ore: std({ color: col(0x5d6f82), roughness: 0.35 }),
    red: std({ color: col(0x5e1a16) }), blue: std({ color: col(0x22344e) }), rope: std({ color: col(0x7a6340) }), apron: std({ color: col(0x3c2a1c), roughness: 0.75 }), fur: std({ color: col(0x1c1714) }),
  };
  L.timber.userData.grain = 1;
  const m = { stone: L.wall, stoneD: L.wall, rock: std({ color: g(0.75, 0.78, 0.85) }, 'rock', 2.5), wood: std({ color: g(1, 0.76, 0.52) }, 'wood', 1), flag: floor, ceil: L.dome, iron: L.iron, brass: L.brass,
    paper: std({ color: col(0xc9b98e) }), pill: std({ color: col(0x3a4048), roughness: 0.3, envMapIntensity: 1 }), pale: L.carve, skin: std({ color: col(0xb98a68), roughness: 0.65 }), robe: std({ color: col(0x4a3524) }), nun: std({ color: col(0xa9a496) }),
    cloth: std({ color: col(0x5a4632) }), straw: std({ color: col(0x9a7f48) }), dark: L.black, eMirror: std({ color: col(0x8c98a8), roughness: 0.12, metalness: 0.8, envMapIntensity: 2 }) };
  m.wood.userData.grain = 1;
  m.eFire = new THREE.MeshBasicMaterial({ color: g(5, 1.5, 0.3), fog: false }); [[0.62, 0.74, 0.9], [0.42, 0.52, 0.66], [0.2, 0.26, 0.34]].forEach((c, i) => m['glass' + i] = new THREE.MeshBasicMaterial({ color: g(...c.map(v => v * 1.5)), fog: false, side: THREE.DoubleSide })); m.eWarm = new THREE.MeshBasicMaterial({ color: g(1.05, 0.46, 0.13), fog: false, side: THREE.DoubleSide }); m.eBlue = new THREE.MeshBasicMaterial({ color: g(0.45, 1.25, 2.7), fog: false });
  for (const k in base) if (!m[k]) m[k] = base[k];
  [m, L].forEach(set => { for (const k in set) set[k].userData.key = k; }); ['glass0', 'glass1', 'glass2', 'eWarm'].forEach(k => m[k].userData.bake = 1); if (DUMP) m.eFire.userData.bake = m.eBlue.userData.bake = 1;

  return ML = m;
}

// ───────── сборка сеток ─────────
// Свести неподвижные меши в одну сетку на материал; UV — в метрах: у камня по плоскости грани, у дерева волокно вдоль длинной стороны.
// Для выгрузки сетки корня режутся на куски: комната по граням, зал по четвертям и ярусам, — чтобы игра отсекала невидимое.
const CB = new THREE.Box3(), CC = new V3(), chunk = o => { CB.setFromObject(o).getCenter(CC); const a = Math.atan2(CC.x, -CC.z) / PI * 180 + 382.5; return o.material.userData.key + (hypot(CC.x, CC.z) > 14.8 ? ' R' + Math.floor(a / 45) % 8 : ' H' + Math.floor(a / 90) % 4 + (CC.y > 4.5 ? 'T' : 'B')); };
function bake(from, into, keep) {
  const by = new Map(), inv = new THREE.Matrix4().copy(into.matrixWorld).invert(), gone = [];
  (function walk(o) { if (o.userData.dyn && o !== from) return; if (o.isMesh && !o.isInstancedMesh && o.material.userData.bake && !(keep && keep(o))) { const k = DUMP && from === root ? chunk(o) : o.material; if (!by.has(k)) by.set(k, []); by.get(k).push(o); gone.push(o); } o.children.forEach(walk); })(from);
  by.forEach((list, key) => { const mat = list[0].material;
    const P = [], N = [], W = [], a = new V3(), b = new V3(), c = new V3(), n = new V3(), tu = new V3(), tv = new V3(), m = new THREE.Matrix4(), nm = new THREE.Matrix3(), up = new V3(0, 1, 0);
    list.forEach(o => {
      const g = o.geometry.index ? o.geometry.toNonIndexed() : o.geometry, p = g.attributes.position, q = g.attributes.normal, flat = o.userData.flat, wood = mat.userData.grain;
      m.multiplyMatrices(inv, o.matrixWorld); nm.getNormalMatrix(m);
      let ax = 1; if (wood) { g.computeBoundingBox(); const s = g.boundingBox.getSize(new V3()).toArray(); ax = s.indexOf(max(...s)); }
      const off = wood ? (o.id * 0.37) % 1 : 0;
      for (let i = 0; i < p.count; i += 3) {
        const v = [a, b, c].map((r, k) => r.fromBufferAttribute(p, i + k)); n.crossVectors(tu.subVectors(b, a), tv.subVectors(c, a)).normalize(); const loc = v.map(r => r.toArray()), ln = n.toArray().map(Math.abs);
        v.forEach(r => r.applyMatrix4(m)); n.crossVectors(tu.subVectors(b, a), tv.subVectors(c, a)).normalize(); const face = n.clone(); if (Math.abs(n.y) > 0.98) { tu.set(1, 0, 0); tv.set(0, 0, 1); } else { tu.crossVectors(up, n).normalize(); tv.crossVectors(n, tu); }
        const e = [0, 1, 2].filter(k => k !== ax).sort((s, t) => ln[s] - ln[t])[0];
        v.forEach((r, k) => { P.push(r.x, r.y, r.z); if (flat || !q) N.push(face.x, face.y, face.z); else { n.fromBufferAttribute(q, i + k).applyMatrix3(nm).normalize(); N.push(n.x, n.y, n.z); } if (wood) W.push(loc[k][e] + off, loc[k][ax] + off * 3); else W.push(r.dot(tu), r.dot(tv)); });
      }
    });
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(P, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(N, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(W, 2));
    const o = new THREE.Mesh(g, mat); o.castShadow = !mat.isMeshBasicMaterial; o.receiveShadow = true; o.userData.baked = 1; o.name = typeof key === 'string' ? key : ''; into.add(o);
  });
  gone.forEach(o => o.parent.remove(o));
}
const M4 = (x, y, z, ax, a) => { const g = new THREE.Object3D(); g.position.set(x || 0, y || 0, z || 0); if (ax) g.rotation[ax] = a; return g; };
const mesh = (g, m, x, y, z, rx, ry, rz, flat) => { const o = new THREE.Mesh(g, m); o.position.set(x || 0, y || 0, z || 0); o.rotation.set(rx || 0, ry || 0, rz || 0); if (flat) o.userData.flat = 1; return o; };
const bx = (w, h, d, m, x, y, z, rx, ry, rz) => mesh(new THREE.BoxGeometry(w, h, d), m, x, y, z, rx, ry, rz);
const cy = (r1, r2, h, m, x, y, z, s, rx, rz) => mesh(new THREE.CylinderGeometry(r1, r2, h, s || 10), m, x, y, z, rx, 0, rz);
const sp = (r, m, x, y, z, sy) => { const o = mesh(new THREE.SphereGeometry(r, 10, 8), m, x, y, z); o.scale.y = sy || 1; return o; };
const tor = (r, t, m, x, y, z, rx, ry, arc, seg) => mesh(new THREE.TorusGeometry(r, t, 6, seg || 28, arc || PI * 2), m, x, y, z, rx, ry);
const lat = (pts, m, x, y, z, s) => mesh(new THREE.LatheGeometry(pts.map(p => new THREE.Vector2(p[0], p[1])), s || 14), m, x, y, z);
function groupAt(x, y, z, a, kids, isDyn) { const g = M4(x, y, z, 'y', rad(a || 0)); kids.flat(4).forEach(k => k && g.add(k)); if (isDyn) g.userData.dyn = 1; if (CL) g.userData.cl = CL; root.add(g); return g; }
const group = (x, y, z, ...o) => groupAt(x, y + K.gy(x, z), z, ...o), FL = (x, y, z, ...o) => flames.push([x, y + K.gy(x, z), z, ...o]);   // y — от пола в этой точке
// группа у грани зала: x — вправо вдоль стены, z — в зал, ноль — середина грани; лицо стены на z = 0.3
const faceG = (deg, u, v, a, y, kids) => groupAt(oc(deg, u, v)[0], y, oc(deg, u, v)[1], a, kids), wallG = (deg, kids) => faceG(deg, 0, 0, -deg, 0, kids);   // -deg — лицом к залу, 180 - deg — от зала
const live = (g, ...on) => { g.userData.dyn = 1; g.updateMatrixWorld(true); bake(g, g); on.forEach(f => dyn.push(f)); return g; };
const named = (n, o) => { o.name = n; return o; };
const range = n => [...Array(n).keys()];
const tag = (id, x, y, z) => { if (!cut) K.label(id, x, y, z); };

// ───────── рельефы и части декора ─────────
function skull(x, y, z, s, m = L.bone) { return [sp(0.17 * s, m, x, y, z, 1.05), bx(0.17 * s, 0.13 * s, 0.17 * s, m, x, y - 0.17 * s, z + 0.05 * s), ...[-1, 1].map(k => sp(0.05 * s, L.black, x + k * 0.07 * s, y - 0.02 * s, z + 0.145 * s)), bx(0.035 * s, 0.05 * s, 0.03 * s, L.black, x, y - 0.09 * s, z + 0.155 * s)]; }
const EMB = {
  scales: m => [bx(0.08, 1, 0.1, m, 0, 0, 0), bx(1, 0.07, 0.1, m, 0, 0.36, 0), bx(0.4, 0.08, 0.12, m, 0, -0.5, 0), ...[-1, 1].flatMap(k => [bx(0.03, 0.42, 0.06, m, k * 0.46, 0.15, 0, 0, 0, 0.28), bx(0.03, 0.42, 0.06, m, k * 0.34, 0.15, 0, 0, 0, -0.28), bx(0.36, 0.08, 0.12, m, k * 0.4, -0.08, 0)]), sp(0.08, m, 0, 0.48, 0)],
  hammer: m => [bx(0.1, 1.05, 0.1, m, 0, -0.05, 0, 0, 0, 0.6), bx(0.52, 0.26, 0.16, m, -0.3, 0.38, 0, 0, 0, 0.6), bx(0.08, 1.05, 0.08, m, 0, -0.05, -0.03, 0, 0, -0.6), bx(0.26, 0.09, 0.1, m, 0.3, 0.38, 0, 0, 0, -0.6)],
  shield: m => [cy(0.46, 0.46, 0.1, m, 0, 0.12, 0, 6, PI / 2), mesh(new THREE.ConeGeometry(0.42, 0.5, 4), m, 0, -0.36, 0, PI, PI / 4, 0, 1), sp(0.13, L.brass, 0, 0.08, 0.06), bx(0.07, 0.9, 0.04, L.brass, 0, 0, 0.06), bx(0.8, 0.07, 0.04, L.brass, 0, 0.12, 0.06)],
  swords: m => [-1, 1].flatMap(k => { const g = M4(0, 0, k * 0.03, 'z', k * 0.75); [bx(0.09, 1.1, 0.05, m, 0, 0.15, 0), bx(0.36, 0.07, 0.08, m, 0, -0.42, 0), bx(0.06, 0.26, 0.07, m, 0, -0.56, 0), sp(0.06, m, 0, -0.72, 0)].forEach(o => g.add(o)); return [g]; }),
  sack: m => [lat([[0.28, -0.5], [0.4, -0.2], [0.42, 0], [0.4, 0.2], [0.28, 0.5], [0, 0.5]], m, 0, 0, -0.12, 14), ...[-0.3, 0.3].map(y => tor(0.4, 0.045, L.iron, 0, y, -0.12, PI / 2)), sp(0.07, L.iron, 0, 0, 0.3)],
  key: m => [tor(0.22, 0.06, m, 0, 0.32, 0), bx(0.1, 0.75, 0.1, m, 0, -0.22, 0), bx(0.24, 0.09, 0.1, m, 0.13, -0.5, 0), bx(0.18, 0.09, 0.1, m, 0.1, -0.32, 0)],
  cross: m => [bx(0.13, 1.1, 0.1, m, 0, 0, 0), bx(0.6, 0.13, 0.1, m, 0, 0.2, 0), tor(0.24, 0.04, m, 0, 0.2, 0)],
  wheel: m => [tor(0.44, 0.06, m, 0, 0, 0), sp(0.1, m, 0, 0, 0), ...range(4).map(i => bx(0.06, 0.86, 0.06, m, 0, 0, 0, 0, 0, i * PI / 4))],
};
const scaleG = (kids, x, y, z, s) => { const g = M4(x, y, z); g.scale.set(s, s, s); kids.flat(3).forEach(k => g.add(k)); return g; };
function statue(k) { // король-надсмотрщик: ряса, корона, в руках фонарь или кирка
  const S = L.carve;
  return [bx(1.5, 0.22, 0.9, S, 0, 0.11, 0), bx(1.7, 0.12, 1, S, 0, 0.27, 0), lat([[0.52, 0], [0.5, 0.3], [0.38, 1.1], [0.36, 1.5], [0.42, 1.85], [0.3, 2.05], [0.1, 2.12]], S, 0, 0.33, 0, 12),
    ...range(7).map(i => cy(0.035, 0.06, 1.3, S, 0.44 * sin((i - 3) * 0.42), 0.98, 0.44 * cos((i - 3) * 0.42) - 0.02, 6, 0.05)), sp(0.21, S, 0, 2.6, 0.03, 1.25), lat([[0.3, -0.34], [0.29, 0], [0.2, 0.24], [0, 0.3]], S, 0, 2.64, -0.06, 10), ...range(5).map(i => mesh(new THREE.ConeGeometry(0.05, 0.24, 4), L.brass, 0.22 * sin((i - 2) * 0.62), 2.98, 0.2 * cos((i - 2) * 0.62) - 0.02)),
    ...[-1, 1].flatMap(s => [cy(0.1, 0.13, 0.75, S, s * 0.42, 1.88, 0.1, 8, -0.5, s * 0.22), cy(0.08, 0.1, 0.55, S, s * 0.27, 1.55, 0.42, 8, 1.3, -s * 0.5)]),
    k ? [cy(0.035, 0.035, 2.3, L.iron, 0, 1.45, 0.62, 6), bx(0.9, 0.08, 0.08, L.iron, 0, 2.5, 0.62)] : [bx(0.3, 0.36, 0.3, L.iron, 0, 1.32, 0.62), bx(0.24, 0.26, 0.32, K.M.eBlue, 0, 1.32, 0.62), tor(0.1, 0.02, L.iron, 0, 1.6, 0.62)]];
}
const chainGeo = () => { const g = new THREE.TorusGeometry(0.075, 0.02, 5, 8); g.scale(0.7, 1.35, 1); return g; };
const chain = (len, step = 0.17) => range(Math.floor(len / step)).map(i => mesh(chainGeo(), L.iron, 0, -i * step, 0, 0, i % 2 ? PI / 2 : 0));
const barrel = (x, z, s = 1) => [lat([[0.27, 0], [0.33, 0.25], [0.35, 0.45], [0.33, 0.65], [0.27, 0.9], [0, 0.9]].map(p => [p[0] * s, p[1] * s]), K.M.wood, x, 0, z, 12), ...[0.18, 0.72].map(h => tor(0.325 * s, 0.018, L.iron, x, h * s, z, PI / 2))];
const crate = (x, y, z, s, a) => { const g = M4(x, y, z, 'y', a); [bx(s, s, s, K.M.wood, 0, s / 2, 0), ...[-1, 1].flatMap(k => [bx(0.08, s, s + 0.04, L.timber, k * (s / 2 - 0.03), s / 2, 0), bx(s + 0.04, 0.08, s + 0.04, L.timber, 0, s / 2 + k * (s / 2 - 0.03), 0)])].forEach(o => g.add(o)); return g; };
const bench = (w = 1.6) => [bx(w, 0.08, 0.38, K.M.wood, 0, 0.46, 0), ...[-1, 1].map(k => bx(0.1, 0.44, 0.34, L.timber, k * (w / 2 - 0.2), 0.22, 0)), bx(w - 0.4, 0.07, 0.06, L.timber, 0, 0.24, 0)];

// ───────── тёсаный камень: стиль C (Docs/References/No Sorted/dungeon_design_ref_2.webp) — те же приёмы, что у порталов модулей (Tools/PortalGen/portal.py) ─────────
// Лицо стены — z = WF в осях группы; блоки уходят за него на 0,1 м. Мелкие блоки без коллизии (nc), тело держат сердечники.
const WF = 0.3; let hs = 5; const hr = () => { hs = hs + 0x6D2B79F5 | 0; let t = Math.imul(hs ^ hs >>> 15, 1 | hs); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
// блок x0..x1, y0..y1, z0..z1. o: n = 1 — без фаски (для высоты), tx и tz — ширина и вынос верха в долях низа, waist — перехват кронштейна
function hb(x0, x1, y0, y1, z0, z1, o = {}) {
  const g = 0.006, H = [(x1 - x0) / 2 - g, (y1 - y0) / 2 - g, (z1 - z0) / 2], c = min(o.c || 0.035, min(...H) * 0.45), n = H.map((h, i) => o.n ? 1 : min(5, 2 + max(o.waist && i === 1 ? 2 : 1, Math.round(h / 0.45)))), geo = new THREE.BoxGeometry(H[0] * 2, H[1] * 2, H[2] * 2, ...n), p = geo.attributes.position, sd = hr() * 999, a = o.a === undefined ? 0.011 : o.a;
  const h3 = (v, k) => { const s = sin(v[0] * 127.1 + v[1] * 311.7 + v[2] * 74.7 + sd + k * 53) * 43758.5453; return (s - Math.floor(s)) * 2 - 1; };
  for (let i = 0; i < p.count; i++) {
    const s = [p.getX(i), p.getY(i), p.getZ(i)].map((v, k) => { if (o.n) return v; const m = n[k], j = Math.round((v / H[k] + 1) / 2 * m); return j === 0 ? -H[k] : j === m ? H[k] : -H[k] + c + (j - 1) / (m - 2) * 2 * (H[k] - c); }), e = s.filter((v, k) => Math.abs(Math.abs(v) - H[k]) < 1e-6).length, r = s.map(v => Math.round(v * 500) / 500);
    let q = s.map((v, k) => (e > 1 && !o.n && Math.abs(Math.abs(v) - H[k]) < 1e-6 ? v - Math.sign(v) * c * (e > 2 ? 0.6 : 0.45) : v) + a * h3(r, k)); const t = q[1] / H[1] / 2 + 0.5, back = -H[2];
    if (o.tx) q[0] *= 1 + (o.tx - 1) * t; if (o.tz) q[2] = back + (q[2] - back) * (1 + (o.tz - 1) * t); if (o.waist) { const k = 1 - o.waist * sin(PI * t) ** 2; q[0] *= k; q[2] = back + (q[2] - back) * k; }
    p.setXYZ(i, ...q);
  }
  // нормали с весом по площади: грани остаются плоскими, фаска скругляет ребро, вершины у блока общие
  if (!o.n) { const ix = geo.index.array, key = i => [p.getX(i), p.getY(i), p.getZ(i)].map(v => v.toFixed(4)).join(), acc = {}, A = new V3(), B = new V3(), C = new V3(); for (let i = 0; i < ix.length; i += 3) { A.fromBufferAttribute(p, ix[i]); B.fromBufferAttribute(p, ix[i + 1]).sub(A); C.fromBufferAttribute(p, ix[i + 2]).sub(A); B.cross(C); for (let j = 0; j < 3; j++) { const k = key(ix[i + j]); (acc[k] = acc[k] || new V3()).add(B); } } for (let i = 0; i < p.count; i++) { A.copy(acc[key(i)]).normalize(); geo.attributes.normal.setXYZ(i, A.x, A.y, A.z); } }
  const m = mesh(geo, L['hew' + Math.floor(hr() * 3)], (x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2, 0, 0, 0, o.n); m.userData.nc = 1; return m;
}
const cuts = (a, b, n, j = 0.14) => { const c = range(n + 1).map(i => a + (b - a) * i / n + (i && i < n ? (hr() - 0.5) * 2 * j * (b - a) / n : 0)); return range(n).map(i => [c[i], c[i + 1]]); };
const row = (x0, x1, n, y0, y1, f, o) => cuts(x0, x1, n).map(([a, b]) => hb(a, b, y0, y1, WF - 0.1, f - hr() * 0.012, o));
const stack = (x0, x1, y0, y1, n, f, o) => cuts(y0, y1, n).map(([a, b]) => { if (x1 - x0 < 0.3 || hr() < 0.5) return hb(x0, x1, a, b, WF - 0.1, f, o); const m = x0 + (x1 - x0) * (0.38 + hr() * 0.24); return [hb(x0, m, a, b, WF - 0.1, f, o), hb(m, x1, a, b, WF - 0.1, f - 0.01, o)]; });
const heart = (x0, x1, y0, y1, f) => bx(x1 - x0, y1 - y0, f - WF + 0.1, L.mortar, (x0 + x1) / 2, (y0 + y1) / 2, (f + WF - 0.1) / 2);
const rivet = (x, y, z, r = 0.028, side) => { const o = mesh(new THREE.SphereGeometry(r, 6, 4), L.iron, x, y, z); o.scale[side ? 'x' : 'z'] = 0.6; return o; };
// железный обруч по трём сторонам столба
const strap = (x0, x1, f, y, h = 0.1, back = WF - 0.05) => [bx(x1 - x0 + 0.036, h, f + 0.018 - back, L.iron, (x0 + x1) / 2, y, (f + 0.018 + back) / 2), range(3).map(i => rivet(x0 + (x1 - x0) * (0.14 + 0.36 * i), y, f + 0.02))];
// треугольный камень, срезающий верхний угол проёма; k — сторона
const chamfer = (k, w, h, c, z0, z1) => { const s = new THREE.Shape([[k * w / 2, h], [k * (w / 2 - c), h], [k * w / 2, h - c]].map(p => new THREE.Vector2(...p))), m = mesh(new THREE.ExtrudeGeometry(s, { depth: z1 - z0, bevelEnabled: false }), L.hew1, 0, 0, z0, 0, 0, 0, 1); m.userData.nc = 1; return m; };
// обрамление проёма w × (y0..y1): косяки, срезанные углы, притолока с железными скобами
function surround(w, y0, y1, o = {}) {
  const jw = o.jw || 0.3, f = WF + (o.f || 0.2), c = o.c === undefined ? min(0.36, w * 0.26) : o.c, lh = o.lh || 0.36, n = o.n, x = w / 2, out = [];
  [-1, 1].forEach(k => { const a = min(k * x, k * (x + jw)), b = a + jw; out.push(stack(a, b, y0, y1, max(2, Math.round((y1 - y0) / 0.55)), f, { n }), c && chamfer(k, w, y1, c, WF - 0.45, f - 0.05));
    if (!o.bare) out.push(bx(0.1, lh + 0.1, f + 0.06 - WF, L.iron, k * x * 0.72, y1 + lh / 2, (f + 0.06 + WF) / 2), [0.2, 0.8].map(t => rivet(k * x * 0.72, y1 + lh * t, f + 0.07))); });
  out.push(row(-x - jw - 0.08, x + jw + 0.08, max(2, Math.round(w / 0.8) + 1), y1, y1 + lh, f + 0.05, { n }));
  if (o.sill) out.push(row(-x - jw - 0.12, x + jw + 0.12, 2, y0 - 0.22, y0, f + 0.12, { n }));
  return out;
}
// портал: внутренние косяки со срезанными углами, внешние столбы на базах с обручами, притолока из крупных камней под скобами, железная обойма, плита с ремеслом комнаты
function portal(w, h, emb, win) {
  const x = w / 2, out = [], N = Math.round((h - 0.4) / 0.52), c = win ? 0.26 : 0.36, top = h + 0.2, lt = top + 0.44;
  [-1, 1].forEach(k => { const at = (a, b) => [min(k * (x + a), k * (x + b)), max(k * (x + a), k * (x + b))], [p0, p1] = at(0.22, 0.6);
    out.push(heart(...at(0.03, 0.56), 0, top, WF + 0.16), stack(...at(0, 0.24), 0, h - c, N, WF + 0.13), hb(...at(0.18, 0.66), 0, 0.42, WF - 0.1, WF + 0.31, { c: 0.05 }), stack(p0, p1, 0.42, top - 0.01, N, WF + 0.24), [h * 0.32, h * 0.72].map(y => strap(p0, p1, WF + 0.24, y, 0.09)), chamfer(k, w, h, c, WF - 0.56, WF + 0.13), hb(...at(-0.02, 0.24), h - c, top, WF - 0.1, WF + 0.125));
    // обойма: полоса по косяку и по срезу
    if (!win) { out.push(bx(0.03, h - c, 0.62, L.iron, k * (x - 0.012), (h - c) / 2, WF - 0.14), bx(0.08, h - c, 0.03, L.iron, k * (x + 0.03), (h - c) / 2, WF + 0.145), bx(0.03, c * 1.42, 0.62, L.iron, k * (x - c / 2 - 0.012), h - c / 2 - 0.012, WF - 0.14, 0, 0, k * PI / 4)); for (let y = 0.25; y < h - c; y += 0.42) out.push(rivet(k * (x + 0.035), y, WF + 0.16, 0.022)); }
    const s = k * (x * 0.62); out.push(bx(0.12, 0.56, 0.36, L.iron, s, top + 0.2, WF + 0.17), [0.04, 0.22, 0.38].map(y => rivet(s, top + y, WF + 0.355, 0.03))); });
  out.push(heart(-x - 0.68, x + 0.68, top + 0.02, lt - 0.02, WF + 0.29), row(-x + c, x - c, max(2, Math.round((w - 2 * c) / 0.7)), h, top, WF + 0.135), row(-x - 0.72, x + 0.72, max(3, Math.round(w / 0.8) + 1), top, lt, WF + 0.32, { c: 0.05 }));
  if (emb) { const s = win ? 0.66 : 0.52, y = lt + 0.09 + s; out.push(hb(-s, s, y - s, y + s, WF - 0.1, WF + 0.12, { c: 0.05 }), [-1, 1].map(k => [bx(0.07, s * 2 + 0.05, 0.05, L.iron, k * (s - 0.07), y, WF + 0.125), [-0.8, 0.8].map(t => rivet(k * (s - 0.07), y + t * s, WF + 0.155, 0.024))]), scaleG(EMB[emb](L.brass), 0, y, WF + 0.19, s * 1.02)); }
  if (win) out.push(row(-x - 0.1, x + 0.1, 3, 0.72, 0.99, WF + 0.22), row(-x, x, 3, 0.02, 0.72, WF + 0.06), [-1, 0, 1].map(k => hb(k * w * 0.36 - 0.1, k * w * 0.36 + 0.1, 0.4, 0.73, WF - 0.1, WF + 0.24, { tz: 1.3 })), bx(w, 0.05, 0.05, L.iron, 0, 2.2, 0.1), range(3).map(i => cy(0.02, 0.02, 0.5, L.iron, (i - 1) * w * 0.3, 1.98, 0.1, 6)));
  return out.flat(3);
}
// столб в углу: база уступами, кладка с обручами, шейка, капитель раструбом, плита
function pier(top, W, D, bands, o = {}) {
  const x = W / 2, f = WF + D, nk = top - 0.95, n = o.n, b = WF - 0.1;
  return [bx(W * 0.9, top - 0.1, D * 0.9 + 0.1, L.mortar, 0, top / 2, b + D * 0.45), hb(-x - 0.13, 0.02, 0, 0.5, b, f + 0.14, { c: 0.06, n }), hb(0.02, x + 0.13, 0, 0.5, b, f + 0.14, { c: 0.06, n }), hb(-x - 0.08, x + 0.08, 0.5, 0.7, b, f + 0.09, { n }), hb(-x - 0.07, x + 0.07, 0.7, 0.9, b, f + 0.08, { tx: 0.86, tz: 0.9, n }),
    stack(-x, x, 0.9, nk, Math.round((nk - 0.9) / 0.72), f, { c: 0.045, n }), bands.map(y => strap(-x, x, f, y, 0.13)), hb(-x - 0.05, x + 0.05, nk, nk + 0.14, b, f + 0.05, { n }), hb(-x, x, nk + 0.14, nk + 0.55, b, f, { tx: 1.32, tz: 1.2, n }), hb(-x - 0.17, x + 0.17, nk + 0.55, top, b, f + 0.17, { c: 0.06, n })].flat(3);
}
// карниз: валик, фриз, кронштейны с перехватом, плита; top — верх
const crown = (W, top, o) => [row(-W / 2, W / 2, 5, top - 0.94, top - 0.78, WF + 0.24, o), row(-W / 2, W / 2, 6, top - 0.78, top - 0.26, WF + 0.12, { n: 1 }), range(Math.round(W / 0.62)).map(i => { const n = Math.round(W / 0.62), x = (i - (n - 1) / 2) * W / n; return hb(x - 0.13, x + 0.13, top - 0.78, top - 0.26, WF - 0.1, WF + 0.42, o && o.n ? o : { waist: 0.3 }); }), row(-W / 2, W / 2, 5, top - 0.26, top, WF + 0.58, o)].flat(3);
// камни вдоль отрезка a → b (рёбра свода)
function spine(a, b, n, w, h) { const g = new THREE.Group(), d = a.distanceTo(b); g.position.lerpVectors(a, b, 0.5); g.up.set(0, 1, 0); g.lookAt(b); cuts(-d / 2, d / 2, n).forEach(([p, q]) => g.add(hb(-w / 2, w / 2, -h / 2, h / 2, p, q, { n: 1 }))); g.userData.cl = CL; root.add(g); return g; }
// бордюр по дуге: n камней, r0..r1, y0..y1
const kerb = (x, z, r0, r1, y0, y1, n, o) => range(n).map(i => { const w = 2 * PI * r1 / n, g = M4(x, 0, z, 'y', (i + 0.5) * 2 * PI / n); g.add(hb(-w / 2, w / 2, y0, y1, r0, r1, { a: 0.005, c: 0.02, ...o })); return g; });
// окно верхнего света: обрамление, свинцовые переплёты, мутное стекло — неба за ним не видно
function lancet(w, y0, y1, o = {}) {
  const c = min(0.36, w * 0.28), nx = Math.round(w / 0.3), ny = Math.round((y1 - y0) / 0.36), dx = w / nx, dy = (y1 - y0) / ny, z = 0.02, out = [surround(w, y0, y1, { sill: 1, c, ...o })];
  range(nx).forEach(i => range(ny).forEach(j => { const m = mesh(new THREE.PlaneGeometry(dx, dy), K.M['glass' + (hr() < 0.08 ? 2 : hr() < 0.45 ? 1 : 0)], (i + 0.5) * dx - w / 2, y0 + (j + 0.5) * dy, z); m.userData.pane = 1; out.push(m); }));
  range(nx - 1).forEach(i => out.push(bx(0.025, y1 - y0, 0.03, L.iron, (i + 1) * dx - w / 2, (y0 + y1) / 2, z + 0.02))); range(ny - 1).forEach(j => out.push(bx(w, j % 4 === 3 ? 0.07 : 0.022, j % 4 === 3 ? 0.07 : 0.03, L.iron, 0, y0 + (j + 1) * dy, z + 0.025)));
  return out.flat(3);
}
// пересечения: коробки деталей разных элементов (cl) не должны входить друг в друга глубже 4 см; пары, стоящие друг на друге по замыслу, — в OKAY
let CL = '', CLASH = []; const cl = n => CL = n, OKAY = new Set(['B6×B7', 'B11×B7', 'B6×B6d', 'B19×B6', 'B6d×B7d', 'B19×B6d', 'B6d×B6k', 'F×F10', 'A5×A5.4', 'A12×A5']);
function findClashes() {
  const list = [], q = new V3(); root.updateMatrixWorld(true);
  (function walk(o, c) { c = o.userData.cl || c; const t = o.userData.t; if (t !== undefined) c = HUB.st[t] || (P_(t) && !['A1', 'A5', 'A8'].includes(t)) ? t : ''; if (o.isMesh && c && !o.isInstancedMesh && o.geometry.type !== 'RingGeometry' && !(o.material.userData || {}).kind) { o.geometry.computeBoundingBox(); const b = o.geometry.boundingBox, e = o.matrixWorld.elements, h = b.getSize(q).toArray(), ax = [0, 1, 2].map(k => new V3(e[k * 4], e[k * 4 + 1], e[k * 4 + 2])), half = ax.map((a, k) => a.length() * h[k] / 2); ax.forEach(a => a.normalize()); list.push({ c, p: b.getCenter(new V3()).applyMatrix4(o.matrixWorld), ax, half, w: new THREE.Box3().setFromObject(o) }); } o.children.forEach(k => walk(k, c)); })(root, '');
  const pairs = {}, d = new V3(), cr = new V3(), ext = (a, n) => a.half.reduce((s, h, k) => s + h * Math.abs(a.ax[k].dot(n)), 0); list.sort((a, b) => a.w.min.x - b.w.min.x);
  list.forEach((a, i) => { for (let j = i + 1; j < list.length && list[j].w.min.x < a.w.max.x; j++) { const b = list[j]; if (a.c === b.c || !a.w.intersectsBox(b.w)) continue; const k = [a.c, b.c].sort().join('×'); if (OKAY.has(k)) continue; d.subVectors(b.p, a.p); let pen = 9; const test = n => { const l = n.length(); if (l < 0.02) return; n.divideScalar(l); pen = min(pen, ext(a, n) + ext(b, n) - Math.abs(d.dot(n))); }; a.ax.concat(b.ax).forEach(n => test(cr.copy(n))); a.ax.forEach(n => b.ax.forEach(m => test(cr.crossVectors(n, m)))); if (pen > 0.04 && !(pairs[k] && pairs[k][0] > pen)) pairs[k] = [pen, d.copy(a.p).add(b.p).multiplyScalar(0.5).toArray().map(v => v.toFixed(1)).join(',')]; } });
  return Object.entries(pairs).map(([k, v]) => `${k} ${v[0].toFixed(2)} @${v[1]}`);
}

// ───────── шейдеры ─────────
const NOISE = 'float h2(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}float vn(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h2(i),h2(i+vec2(1,0)),f.x),mix(h2(i+vec2(0,1)),h2(i+1.),f.x),f.y);}float fbm(vec2 p){return vn(p)*.55+vn(p*2.1+3.)*.3+vn(p*4.3+7.)*.15;}';
const shader = (vs, fs, u, kind) => Object.assign(new THREE.ShaderMaterial({ uniforms: Object.assign({ t: U.t, q: U.q, hit: U.hit }, u), vertexShader: vs, fragmentShader: 'uniform float t,q;' + NOISE + fs, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, side: THREE.DoubleSide }), { userData: { kind } });
// пламя: один набор билбордов на группу; f = [x, y, z, ширина, высота, яркость]
function flameMesh(list, parent) {
  const c = [], s = [], uv = [], ix = []; list.forEach((f, i) => { const sd = random() * 50; [[0, 0], [1, 0], [1, 1], [0, 1]].forEach(k => { c.push(f[0], f[1], f[2]); s.push(f[3], f[4], sd, f[5] || 1); uv.push(...k); }); ix.push(i * 4, i * 4 + 1, i * 4 + 2, i * 4, i * 4 + 2, i * 4 + 3); });
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(c, 3)); g.setAttribute('s', new THREE.Float32BufferAttribute(s, 4)); g.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2)); g.setIndex(ix);
  const m = mesh(g, shader('attribute vec4 s;varying vec2 v;varying vec2 k;void main(){v=uv;k=s.zw;vec4 p=modelViewMatrix*vec4(position,1.);vec3 up=(viewMatrix*vec4(0,1,0,0)).xyz;p.xyz+=up*(uv.y-.08)*s.y;p.x+=(uv.x-.5)*s.x;gl_Position=projectionMatrix*p;}',
    'varying vec2 v;varying vec2 k;void main(){float s=k.x,n=fbm(vec2(v.x*2.4+s,v.y*1.7-t*(1.5+.4*fract(s))+s*3.));vec2 p=vec2(v.x*2.-1.,v.y);p.x+=(n-.5)*(1.1+q)*p.y;float w=mix(.62,.02,pow(p.y,.85))*smoothstep(0.,.16,p.y);float d=smoothstep(w+.02,w*.2,abs(p.x))*smoothstep(1.,.45,p.y+(n-.5)*.75);vec3 c=mix(vec3(1.5,.22,.02),vec3(3.2,1.5,.42),d*d);c=mix(c,vec3(.5,.7,2.),smoothstep(.16,.0,p.y)*.5);gl_FragColor=vec4(c*k.y*(1.-.45*q),d);}', {}, 'flame')); m.userData.list = list;
  m.frustumCulled = false; m.renderOrder = 5; parent.add(m);
}
// частицы без состояния: место считается в шейдере из времени. kind: 0 — обычная, 1 — искры удара (с момента hit), 2 — пыль толчка (видна при q)
function particles() {
  const A = { o: [], v: [], p: [], c: [] }, add = (n, f) => range(n).forEach(i => { const r = f(i); A.o.push(...r.o); A.v.push(...r.v, r.g || 0); A.p.push(r.life, random() * r.life, r.size, r.kind || 0); A.c.push(...r.c, r.w || 0); }), R = (a, b) => a + random() * (b - a), disk = r => { const a = R(0, 2 * PI), k = r * Math.sqrt(random()); return [k * cos(a), k * sin(a)]; };
  const fireAt = (x, y, z, n, s) => add(n, () => ({ o: [x + R(-s, s), y, z + R(-s, s)], v: [R(-0.15, 0.15), R(0.7, 1.7), R(-0.15, 0.15)], life: R(1.4, 3), size: R(1.2, 2.6), c: [4, 1.2, 0.2], w: 0.35 }));
  fireAt(V_.B3[0], 1.1 - RISE, V_.B3[1], 70, 0.35); const f = P_('C2.1'); fireAt(f.x, 1.2, f.z, 60, 0.4);
  if (!cut) {
    add(520, () => { const d = disk(4.2); return { o: [d[0], R(-9, -1), d[1]], v: [0, R(0.5, 1.3), 0], life: R(8, 15), size: R(1, 2.8), c: [0.35, 1, 2.6], w: 0.7 }; });       // пыль, что тянет вверх из Ствола
    add(260, () => ({ o: [R(-0.35, 0.35), R(20.3, 21.1), R(-2.2, -0.7)], v: [R(-0.15, 0.15), R(-0.4, 0), R(-0.9, -0.3)], g: -3.2, life: R(1.8, 2.7), size: R(1, 2.4), c: [0.5, 1.4, 3.4] }));   // просыпь с нории
    add(700, () => { const y = R(0.3, 20), d = disk(y > 12 ? 7.5 : 13.5); return { o: [d[0], y, d[1]], v: [R(-0.06, 0.06), R(-0.05, 0.05), R(-0.06, 0.06)], life: R(12, 24), size: R(0.6, 1.3), c: [0.5, 0.42, 0.34], w: 0.5 }; });
    add(1100, () => { const d = disk(13); return { o: [d[0], R(10.5, 11.5), d[1]], v: [R(-0.2, 0.2), R(-0.8, -0.2), R(-0.2, 0.2)], g: -1.1, life: R(2.4, 4), size: R(1, 5), c: [0.34, 0.3, 0.25], w: 0.2, kind: 2 }; });
  }
  const h = P_('C2.2'); add(80, () => { const a = R(0, 2 * PI), s = R(0.8, 3.4); return { o: [h.x, 0.86, h.z], v: [cos(a) * s, R(0.8, 3), sin(a) * s], g: -9, life: 0.75, size: R(1.2, 2.6), c: [6, 2.4, 0.6], kind: 1 }; });
  const g = new THREE.BufferGeometry(); [['position', A.o, 3], ['v', A.v, 4], ['p', A.p, 4], ['c', A.c, 4]].forEach(a => g.setAttribute(a[0], new THREE.Float32BufferAttribute(a[1], a[2])));
  parts = new THREE.Points(g, shader('uniform float t,q,hit,px;attribute vec4 v,p,c;varying vec4 k;void main(){float a=p.w==1.?t-hit:mod(t+p.y,p.x),f=clamp(a/p.x,0.,1.);vec3 o=position+v.xyz*a+vec3(0,.5*v.w*a*a,0);o.xz+=c.w*vec2(sin(a*.9+p.y*7.),cos(a*.7+p.y*5.))*(.3+f*.7);float al=smoothstep(0.,.12,f)*smoothstep(1.,.6,f);if(p.w==1.)al=a<p.x?1.-f:0.;if(p.w==2.)al*=q;if(o.y<.02&&p.w>0.)al=0.;vec4 m=modelViewMatrix*vec4(o,1.);k=vec4(c.rgb,al);gl_Position=projectionMatrix*m;gl_PointSize=al<=0.?0.:max(1.2,p.z*px*.012/-m.z);}',
    'varying vec4 k;void main(){float d=min(.5,length(gl_PointCoord-.5));gl_FragColor=vec4(k.rgb,k.a*smoothstep(.5,.0,d));}', { px: U.px }, 'particles')); parts.userData.list = A;
  parts.frustumCulled = false; parts.renderOrder = 6; root.add(parts);
}
// кристалл оссарита: тёмная грань, светлое ребро; пульсирует и вспыхивает при толчке
const crystalMat = () => { const m = shader('varying vec3 n,e;varying float y;void main(){vec4 p=modelViewMatrix*vec4(position,1.);n=normalize(normalMatrix*normal);e=normalize(-p.xyz);y=position.y;gl_Position=projectionMatrix*p;}', 'varying vec3 n,e;varying float y;void main(){float f=pow(1.-abs(dot(normalize(n),normalize(e))),1.6),v=fbm(vec2(n.x*3.+y*5.,n.z*3.-t*.25));vec3 c=mix(vec3(.05,.22,.62),vec3(.55,1.35,2.6),clamp(f+.55*v,0.,1.));gl_FragColor=vec4(c*(.62+.14*sin(t*1.6)+1.6*q),1.);}', {}, 'crystal'); m.blending = THREE.NormalBlending; m.transparent = false; m.depthWrite = true; return m; };
const smokeMesh = (x, y, z, w, h, c, k) => { const g = new THREE.PlaneGeometry(w, h); g.translate(0, h / 2, 0); const m = mesh(g, shader('varying vec2 v;void main(){v=uv;vec4 p=modelViewMatrix*vec4(0,0,0,1);vec3 up=(viewMatrix*vec4(0,1,0,0)).xyz;p.xyz+=up*position.y;p.x+=position.x;gl_Position=projectionMatrix*p;}', 'uniform vec3 c;uniform float k;varying vec2 v;void main(){float n=fbm(vec2(v.x*2.5+fbm(v*3.+t*.1),v.y*3.-t*.35));float a=smoothstep(.5,.05,abs(v.x-.5+(n-.5)*.5*v.y)/(.25+.75*v.y))*smoothstep(0.,.15,v.y)*smoothstep(1.,.3,v.y)*smoothstep(.3,.75,n);gl_FragColor=vec4(c,a*k);}', { c: { value: new THREE.Color(...c) }, k: { value: k } }, 'smoke'), x, y, z); m.renderOrder = 4; return m; };

// ───────── сборка сцены ─────────
let V_, P_;
function build(kit) {
  K = kit; root = K.root; cut = K.mode === 'cut'; dyn = []; lights = []; flames = []; V_ = HUB.st; P_ = id => HUB.props.find(o => o.id === id); const A = K.M;
  L.wall.clippingPlanes = null; for (const k in L) L[k].clippingPlanes = cut && k !== 'wall' && k !== 'dome' ? [plane] : null; A.wood.clippingPlanes = cut ? [plane] : null; K.R.localClippingEnabled = true;
  baseChanges(A); hs = 5; cl(''); hall(A); rooms(A); quarter(A); people(A); if (!cut) mechanism(A);
  cl(''); if (/check/.test(location.hash)) CLASH = findClashes();
  flameMesh(flames, root); particles();
  root.updateMatrixWorld(true); if (DUMP) cols = colliders(); bake(root, root, DUMP && (o => o.userData.t !== undefined));
  root.traverse(o => { if (o.isMesh && o.userData.baked && !o.parent.userData.noCast && !o.material.isMeshBasicMaterial) o.castShadow = o.receiveShadow = true; });
  setLights();
}
// Блокаут: огни-шарики становятся пламенем, старое колесо и синие диски Ствола уходят.
function baseChanges(A) {
  const drop = []; root.traverse(o => { const t = o.userData.t; if (!o.isMesh) return; if (t === 'A5' || (t === 'A1' && /^pit/.test(o.material.name)) || (/^M\d$/.test(t || '')) || t === 'B1' || (o.material === A.eFire && o.geometry.type !== 'BoxGeometry' && t !== 'B3') || (t === 'B3' && o.geometry.type === 'ConeGeometry') || (t === 'A4' && o.material === A.eBlue)) drop.push(o); });
  drop.forEach(o => o.parent.remove(o));
  HUB.props.filter(o => o.t === 'torch').forEach(o => { const candle = o.c === 'candle', h = candle ? 1.5 : 2.1;
    cl(o.id); group(o.x, 0, o.z, 0, candle ? [cy(0.05, 0.05, 0.22, L.wax, 0, h + 0.1, 0, 8), cy(0.14, 0.05, 0.05, L.iron, 0, h, 0), cy(0.22, 0.26, 0.06, L.iron, 0, 0.03, 0)] : [cy(0.2, 0.08, 0.26, L.iron, 0, h + 0.05, 0, 8), tor(0.21, 0.02, L.iron, 0, h + 0.18, 0, PI / 2), cy(0.26, 0.32, 0.12, L.iron, 0, 0.06, 0, 8)]);
    FL(...(candle ? [o.x, h + 0.2, o.z, 0.13, 0.28, 1.3] : [o.x, h + 0.08, o.z, 0.6, 0.95, 1])); });
  const b = V_.B3; range(5).forEach(i => FL(b[0] + 0.24 * cos(i * 1.26), 0.82, b[1] + 0.24 * sin(i * 1.26), 0.7, 1 + 0.35 * (i % 2), 0.8)); FL(b[0], 0.85, b[1], 1, 1.7, 1);
  const f = P_('C2.1'); range(4).forEach(i => flames.push([f.x + 0.1 * (i % 2), 1.05, f.z - 0.42 + i * 0.28, 0.5, 0.7 + 0.2 * (i % 2), 0.9]));
}
const wp = (deg, u, z) => oc(deg, u, -z);   // точка у стены зала: u вдоль, z в зал
function hall(A) {
  const S = L.carve, RC = 14.83, hd = v => [sin(v), -cos(v)], corner = (deg, r, y) => new V3(r * sin(rad(deg)), y, -r * cos(rad(deg)));
  // B6 столбы в углах, рёбра ската
  cl('B6'); range(8).forEach(i => { const deg = 22.5 + 45 * i, [x, z] = hd(rad(deg)); groupAt(x * (RC + 0.12), 0, z * (RC + 0.12), -deg, pier(11, 0.9, 0.62, [1.5, 3.2, 5.6, 8.2])); if (!cut) spine(corner(deg, 14.6, 10.95), corner(deg, 8.45, 13.95), 5, 0.42, 0.5); });
  // A13, B18, N1 — тёсаные кромки ступеней
  cl(''); groupAt(0, 0, 0, 0, [kerb(0, 0, 8.24, 8.61, -0.1, 0.187, 30), kerb(0, 0, 7.84, 8.21, 0, RISE + 0.007, 30), kerb(...HEARTH, 2.18, 2.52, -0.5, 0.05, 10), kerb(...HEARTH, 1.83, 2.18, -0.6, -STEP + 0.007, 10)]);
  [1.8, 2.2, 2.6].forEach((v, i) => groupAt(...[oc(45, 0, v)[0], 0, oc(45, 0, v)[1]], -45, cuts(-1.13, 1.13, 3).map(([a, b]) => hb(a, b, i ? (i - 1) * STEP : -0.1, (i + 1) * STEP + 0.007, -0.38, 0.01, { a: 0.005, c: 0.02 }))));
  // B12 мозаика
  const band = (r0, r1, y, m, a = 0, l = 2 * PI) => root.add(mesh(new THREE.RingGeometry(r0, r1, 64, 1, a, l), m, 0, y, 0, -PI / 2));
  band(5.35, 5.5, RISE + 0.03, L.brass); band(5.5, 6.25, RISE + 0.026, L.inlay); band(6.25, 6.4, RISE + 0.03, L.brass); band(11.9, 12.05, 0.03, L.brass, rad(173), rad(329));
  range(8).forEach(i => { groupAt(0, 0, 0, -45 * i, [bx(0.5, 0.02, 4.5, L.inlay, 0, 0.012, 11), ...[-1, 1].map(k => bx(0.05, 0.02, 4.5, L.brass, k * 0.3, 0.016, 11))]); });
  // A12 венец парапета: тумбы с кристаллами, обручи и крышка из камней
  cl('A12'); const PC = crystalMat();
  range(8).forEach(i => { const deg = 22.5 + 45 * i, [x, z] = hd(rad(deg)); group(x * 4.8, 0, z * 4.8, -deg, [bx(0.6, 1.2, 0.5, L.mortar, 0, 0.6, 0), hb(-0.46, 0.46, 0, 0.3, -0.42, 0.42, { c: 0.05 }), cuts(0.3, 1.16, 2).map(([a, b]) => hb(-0.38, 0.38, a, b, -0.34, 0.34)), hb(-0.46, 0.46, 1.16, 1.32, -0.42, 0.42, { c: 0.05 }), bx(0.8, 0.09, 0.72, L.iron, 0, 0.74, 0), mesh(new THREE.OctahedronGeometry(0.17), PC, 0, 1.6, 0), ...[-1, 1].map(k => bx(0.05, 0.42, 0.05, L.iron, k * 0.2, 1.55, 0, 0, 0, k * 0.25))]); });
  groupAt(0, RISE, 0, 0, range(8).map(i => range(3).map(j => { const g = M4(0, 0, 0, 'y', rad(45 * i - 22.5 + 45 * (j + 1) / 4)); g.add(hb(-0.47, 0.47, 1, 1.12, 4.48, 5.06)); return i === 6 ? null : g; })));
  root.add(tor(4.99, 0.045, L.iron, 0, RISE + 0.5, 0, PI / 2, 0, 0, 64));
  // B8 порталы: в зале — с плитой ремесла, изнутри комнат — без неё
  cl('B8'); [[180, 3.2, 3.4, 'wheel'], [270, 4, 3.4, 'hammer'], [0, 3, 3.4, 'swords'], [45, 2, 2.9, 'key'], [90, 3, 3.4, 'cross'], [225, 2.2, 2.3, 'sack', 1], [315, 2.6, 2.3, 'shield', 1], [135, 2.2, 2.3, 'scales', 1]].forEach(p => { wallG(p[0], portal(...p.slice(1))); if (!p[4] && p[0] !== 45 && !cut) faceG(p[0], 0, 0, 180 - p[0], 0, surround(p[1], 0, p[2], { jw: 0.34 })); });
  // припасы и мебель зала
  cl('B13'); const put = (id, a, kids) => { const i = IT[id]; cl(id); group(i[3], 0, i[4], a, kids); tag(id, i[3], 1.5 + K.gy(i[3], i[4]), i[4]); };
  put('B13.1', 27.5, bench()); put('B13.2', 107.5, bench()); put('B14.1', -225, [barrel(-0.3, -0.15), barrel(0.4, 0.05, 0.9), barrel(0.02, 0.45, 0.72)]); put('B14.2', -225, [crate(0, 0, 0, 0.75, 0.1), crate(0.1, 0.75, 0, 0.5, 0.5), lat([[0.25, 0], [0.32, 0.2], [0.22, 0.45], [0.08, 0.5]], A.cloth, 0.62, 0, 0.2, 10)]);
  put('B15', -250, [bx(1.3, 0.5, 0.8, A.wood, 0, 0.62, 0), ...[-1, 1].flatMap(k => [bx(1.36, 0.06, 0.05, L.iron, 0, 0.85, k * 0.41), cy(0.24, 0.24, 0.07, L.iron, -0.4, 0.24, k * 0.44, 12, PI / 2), cy(0.24, 0.24, 0.07, L.iron, 0.4, 0.24, k * 0.44, 12, PI / 2)]), ...range(16).map(i => { const o = mesh(new THREE.OctahedronGeometry(0.12 + (i % 4) * 0.04), L.ore, ((i * 0.37) % 1 - 0.5) * 1.1, 0.88 + (i % 3) * 0.07, ((i * 0.61) % 1 - 0.5) * 0.6, i, i * 2, 0, 1); return o; })]);
  put('B16', -315, [bx(1.1, 0.06, 0.3, L.timber, 0, 0.4, 0), ...[-1, 1].map(k => bx(0.07, 1.3, 0.07, L.timber, k * 0.5, 0.65, -0.1)), ...[-0.3, 0.3].map((x, i) => scaleG(EMB.shield(i ? L.red : L.blue), x, 0.85, 0.1, 0.62))]);
  cl('A3'); { const [x, z] = V_.A3; group(x, 0, z, 0, [-1, 1].map(k => [cy(0.045, 0.05, 0.16, L.wax, k * 0.36, 1.32, -0.24, 7), cy(0.09, 0.05, 0.04, L.iron, k * 0.36, 1.23, -0.24, 8), range(7).map(j => bx(0.13, 0.004, 0.012, L.black, k * 0.18, 1.255 - j * 0.026, -0.12 + j * 0.055, 0.42))])); [-1, 1].forEach(k => FL(x + k * 0.36, 1.4, z - 0.24, 0.13, 0.28, 1.2)); }
  if (cut) return;
  // A4 кристалл якоря
  cl(''); const an = V_.A4, ay = 1.95 + RISE, cr = named('A4', groupAt(an[0], ay, an[1], 0, [], 1)), CR = crystalMat(), core = mesh(new THREE.OctahedronGeometry(0.5), CR); core.scale.y = 1.7; cr.add(core); const shards = range(9).map(i => { const o = mesh(new THREE.OctahedronGeometry(0.07 + 0.03 * (i % 3)), CR); o.scale.y = 1.8; cr.add(o); return o; }), rune = tor(0.95, 0.018, A.eBlue, 0, -0.9, 0, PI / 2, 0, 0, 40); cr.add(rune);
  dyn.push(t => { core.rotation.y = t * 0.5; cr.position.y = ay + 0.08 * sin(t * 0.9); shards.forEach((o, i) => { const a = t * (0.35 + 0.05 * (i % 3)) + i * 0.7, r = 0.85 + 0.2 * sin(t * 0.6 + i); o.position.set(r * cos(a), 0.5 * sin(t * 0.7 + i * 1.7), r * sin(a)); o.rotation.y = a * 2; }); });
  // B7 карнизы, тяга и цоколь; B11 короли в нишах; B20 окна зала; B9 знамёна между тягой (верх 5,62) и карнизом (низ 10,06)
  range(8).forEach(i => { const deg = 45 * i, half = { 180: 2.3, 270: 2.7, 0: 2.2, 45: 1.7, 90: 2.2, 225: 1.8, 315: 2, 135: 1.8 }[deg], light = HUB.lites.some(l => hypot(l[0] - wp(deg, 3.6, 0)[0], l[1] - wp(deg, 3.6, 0)[1]) < 0.1);
    cl('B7'); wallG(deg, [crown(10.5, 11), row(-5.15, 5.15, 7, 5.4, 5.6, WF + 0.17), [-1, 1].map(k => [row(min(k * half, k * 5.1), max(k * half, k * 5.1), 3, -0.03, 0.34, WF + 0.16), row(min(k * half, k * 5.1), max(k * half, k * 5.1), 2, 0.34, 0.48, WF + 0.12, { tz: 0.72 })])]);
    if (deg === 90 || deg === 270) { cl('B10r'); wallG(deg, [range(8).map(j => { const g = M4(0, 7.85, 0, 'z', j * PI / 4); g.add(hb(-0.52, 0.52, 0.98, 1.3, WF - 0.1, WF + 0.18)); return g; }), mesh(new THREE.CircleGeometry(1.08, 8).rotateZ(PI / 8), L.inlay, 0, 7.85, WF + 0.03), scaleG(EMB[deg === 90 ? 'cross' : 'scales'](L.brass), 0, 7.85, WF + 0.12, 1.3)]); }
    else { cl('B11'); const g = wallG(deg, [bx(2.1, 3.5, 0.04, L.inlay, 0, 7.6, WF), surround(2.1, 5.86, 9.35, { c: 0.5, f: 0.24 }), row(-1.15, 1.15, 3, 5.62, 5.86, WF + 0.86), [-0.6, 0.6].map(k => hb(k - 0.16, k + 0.16, 5.22, 5.62, WF - 0.1, WF + 0.45, { tz: 1.7 }))]), st = M4(0, 5.87, 0.7); statue(i % 2).flat(3).forEach(o => st.add(o)); g.add(st);
      [-0.88, 0.88].forEach(k => { const [x, z] = wp(deg, k, 1); groupAt(x, 5.87, z, 0, [cy(0.05, 0.05, 0.2, L.wax, 0, 0.1, 0, 8)]); flames.push([x, 6.07, z, 0.16, 0.34, 1.3]); }); }
    if (light) { cl('B20'); wallG(deg, [-3.6, 3.6].map(u => shift(lancet(1.3, 6.3, 9.3), u))); }
    else { cl('B9'); if (deg) [-1, 1].forEach(k => banner(deg, k * 3.6, deg === 90)); else wallG(0, [scaleG(EMB.swords(L.iron), -3.6, 7.7, 0.45, 1.5), scaleG(EMB.swords(L.iron), 3.6, 7.7, 0.45, 1.5)]); } });
  dyn.push(t => BG.forEach((g, j) => { const p = g.attributes.position, b = g.userData.b; for (let i = 0; i < p.count; i++) { const v = b[i * 3 + 1], u = b[i * 3], k = -v / 4; p.setZ(i, k * (0.1 * sin(t * 0.9 + v * 1.4 + j * 2 + u) + 0.05 * sin(t * 2.1 + u * 4 + j) + (0.12 + amp * 4) * (0.5 + 0.5 * sin(t * 0.37 + j * 2.1)))); } p.needsUpdate = true; g.computeVertexNormals(); }));
  // B19 барабан: кольцо по нижней кромке, по два окна на грань, столбы в углах, карниз и рёбра свода
  const F = V => DA - OA + V, top = HUB.rooms[0].drum, W = HUB.drumWin; range(8).forEach(i => { const deg = 45 * i, drumG = kids => faceG(deg, 0, F(WF), -deg, 0, kids);
    cl('B19'); drumG([row(-3.05, 3.05, 4, 13.5, 14.15, WF + 0.5, { c: 0.06 }), row(-3, 3, 5, 14.15, 14.35, WF + 0.3), W.u.map(u => shift(lancet(W.w, ...W.y, { n: 1, jw: 0.26 }), u))]); cl('B7d'); drumG(crown(5.9, top, { n: 1 }));
    cl('B6d'); const c = deg + 22.5, r = DA / cos(PI / 8) + 0.12, [x, z] = hd(rad(c)); groupAt(x * r, 14.1, z * r, -c, pier(top - 14.1, 0.7, 0.42, [1.6, 4.4, 7.2], { n: 1 })); spine(corner(c, 8.3, top - 0.1), corner(c, 1.5, top + 3.45), 5, 0.36, 0.45); });
  cl('B6k'); groupAt(0, top - 24, 0, 0, [kerb(0, 0, 1.3, 1.9, 27.1, 27.6, 8), tor(1.6, 0.12, L.brass, 0, 27.06, 0, PI / 2)]);
  // B10 люстры
  range(4).forEach(i => { cl('B10'); const t = rad(45 + 90 * i), r = 9.6, topY = 13, x = r * sin(t), z = -r * cos(t), h = 6.6, g = groupAt(x, topY, z, 0, [chain(h - 1.1), range(3).map(k => cy(0.018, 0.018, 1.55, L.iron, 0.55 * cos(k * 2.09), -h + 0.55, 0.55 * sin(k * 2.09), 5, sin(k * 2.09) * -0.78, cos(k * 2.09) * 0.78)), tor(1.1, 0.07, L.timber, 0, -h, 0, PI / 2, 0, 0, 24), tor(1.18, 0.025, L.iron, 0, -h, 0, PI / 2, 0, 0, 24), [0, 1].map(k => bx(k ? 0.09 : 2.2, 0.07, k ? 2.2 : 0.09, L.timber, 0, -h, 0)), range(8).map(k => [cy(0.045, 0.05, 0.24, L.wax, 1.1 * cos(k * PI / 4), -h + 0.2, 1.1 * sin(k * PI / 4), 7), cy(0.11, 0.06, 0.04, L.iron, 1.1 * cos(k * PI / 4), -h + 0.08, 1.1 * sin(k * PI / 4), 8)])]);
    live(named('B10.' + i, g), tt => { g.rotation.x = amp * sin(tt * 1.25 + i * 1.7); g.rotation.z = amp * 0.8 * sin(tt * 1.13 + i * 2.3); }); flameMesh(range(8).map(k => [1.1 * cos(k * PI / 4), -h + 0.31, 1.1 * sin(k * PI / 4), 0.16, 0.36, 1.3]), g); addLight(x, topY - h - 0.25, z, 0xffa860, 16, 13, 0.06); if (!i) tag('B10', x, topY - h - 0.7, z); });
  // B21 дневной свет: косые столбы из окон юго-запада, направление одно с огнём sun
  cl(''); const beam = (deg, v, u, w, y0, y1, k) => { const len = (y0 + y1) / 2 / -SUN.y, n = 4, P = [], U2 = [], I = []; range(n).forEach(i => { const [x, z] = oc(deg, u + ((i + 0.5) / n - 0.5) * w * 0.9, v), b = P.length / 3; [[y0, 0], [y1, 0], [y1, len], [y0, len]].forEach(([y, l], j) => { P.push(x + SUN.x * l, y + SUN.y * l, z + SUN.z * l); U2.push(l / len, j === 0 || j === 3 ? 0 : 1); }); I.push(b, b + 1, b + 2, b, b + 2, b + 3); });
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(P, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(U2, 2)); g.setIndex(I); g.computeVertexNormals();
    const m = mesh(g, shader('varying vec2 v;varying vec3 p;void main(){v=uv;p=position;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}', 'uniform float k;uniform vec3 c;varying vec2 v;varying vec3 p;void main(){float n=.55+.9*fbm(p.xy*.35+vec2(t*.05,p.z*.3-t*.03));gl_FragColor=vec4(c,k*n*pow(clamp(1.-v.x,0.,1.),1.3)*smoothstep(0.,.12,v.y)*smoothstep(1.,.88,v.y)*smoothstep(0.,.02,v.x));}', { k: { value: k }, c: { value: new THREE.Color(0.62, 0.7, 0.8) } }, 'shaft')); m.renderOrder = 3; root.add(m); };
  [180, 225, 270].forEach(d => W.u.forEach(u => beam(d, DA - OA, u, W.w, ...W.y, d === 225 ? 0.075 : 0.055))); [180, 225].forEach(d => [-3.6, 3.6].forEach(u => beam(d, -0.3, u, 1.3, 6.3, 9.3, 0.06)));
  // B17 крысы: бегут отрезками вдоль стены, замирают, возвращаются
  RATS.forEach(([deg, u0, u1, ph]) => { const g = groupAt(0, 0, 0, 0, [sp(0.075, L.fur, 0, 0.07, 0, 0.85), sp(0.05, L.fur, 0, 0.075, 0.11), cy(0.012, 0.004, 0.24, L.apron, 0, 0.05, -0.2, 5, PI / 2)], 1); live(named('B17.' + (ph ? 1 : 0), g), t => { const c = (t + ph) % 17, k = c < 8.5 ? smooth(2, 3.6, c) * 0.55 + smooth(5, 6.2, c) * 0.45 : 1 - smooth(10, 11.4, c) * 0.4 - smooth(14, 15.6, c) * 0.6, p = oc(deg, u0 + (u1 - u0) * k, -0.62); g.position.set(p[0], 0.008 * sin(t * 40), p[1]); g.rotation.y = -rad(deg) + (c < 8.5 === u1 > u0 ? PI / 2 : -PI / 2); }); });
}
// N жилой ряд: ход с крепью, двор с дверями соседей и галереей, фасад дома игрока
function quarter(A) {
  const Y = HOME, side4 = (k, v) => kids => faceG(45, k * 4.5, v, k < 0 ? 45 : -135, Y, kids), glow = (w, h, x, y, z) => { const m = mesh(new THREE.PlaneGeometry(w, h), K.M.eWarm, x, y, z); m.userData.pane = 1; return m; };
  const leaf = (w, h, m = A.wood) => [range(4).map(i => bx(w / 4 - 0.012, h, 0.06, m, (i - 1.5) * w / 4, h / 2, WF + 0.05)), [0.2, 0.78].map(t => [bx(w - 0.06, 0.08, 0.03, L.iron, 0, h * t, WF + 0.09), [-0.36, 0.36].map(x => rivet(x * w, h * t, WF + 0.11, 0.02))]), tor(0.07, 0.014, L.iron, w * 0.34, h * 0.48, WF + 0.11)];
  const pane = (x, y, w, h, on) => [shift(surround(w, y, y + h, { jw: 0.16, f: 0.1, lh: 0.18, c: 0, bare: 1 }), x), on ? glow(w, h, x, y + h / 2, WF + 0.02) : bx(w, h, 0.05, A.wood, x, y + h / 2, WF + 0.02), bx(0.035, h, 0.04, L.timber, x, y + h / 2, WF + 0.05), bx(w, 0.035, 0.04, L.timber, x, y + h * 0.55, WF + 0.05)];
  const lamp = (x, y) => [bx(0.05, 0.05, 0.36, L.iron, x, y + 0.26, WF + 0.16), bx(0.17, 0.24, 0.17, K.M.eWarm, x, y, WF + 0.3), [-1, 1].flatMap(a => [-1, 1].map(b => bx(0.02, 0.27, 0.02, L.iron, x + a * 0.09, y, WF + 0.3 + b * 0.09))), mesh(new THREE.ConeGeometry(0.16, 0.12, 4), L.iron, x, y + 0.19, WF + 0.3, 0, PI / 4, 0, 1)];
  // двери соседей: [сторона, v, знак ремесла, цвет створки, свет в окне]
  [['N3', -1, 8.4, 'wheel', A.wood, 1], ['N4', -1, 12.3, 'hammer', L.red, 0], ['N5', 1, 8.4, 'cross', L.blue, 1], ['N6', 1, 12.3, 'key', A.wood, 1]].forEach(([id, k, v, e, m, on]) => { cl(id); side4(k, v)([surround(0.95, 0, 2.05, { jw: 0.24, lh: 0.3, c: 0.2 }), leaf(0.95, 2.05, m), hb(-0.62, 0.62, -0.02, 0.1, WF - 0.1, WF + 0.5), pane(1.35 * -k, 1.05, 0.62, 0.8, on), scaleG(EMB[e](L.brass), 1.15 * k, 1.75, WF + 0.06, 0.24)]); const p = oc(45, k * 3.6, v); tag(id, p[0], Y + 2.3, p[1]); });
  if (cut) { return; }
  // N1 крепь хода: стойки и перекладины рудничной штольни
  cl('N1'); [0.95, 3.4, 5.6].forEach(v => { const y = K.gy(...oc(45, 0, v)); faceG(45, 0, v, -45, 0, [...[-1, 1].map(k => [bx(0.2, 3.2 - y, 0.2, L.timber, k * 1.1, y + (3.2 - y) / 2, 0), bx(0.14, 0.6, 0.14, L.timber, k * 0.88, 2.98, 0, 0, 0, k * 0.8)]), bx(2.46, 0.22, 0.24, L.timber, 0, 3.31, 0), v > 5 || v < 1 ? null : [bx(0.03, 0.34, 0.03, L.iron, 0, 3.05, 0), bx(0.16, 0.22, 0.16, K.M.eWarm, 0, 2.78, 0)]]); }); { const p = oc(45, 0, 3.4); addLight(p[0], 2.6, p[1], 0xffa860, 13, 8, 0.08); }
  // N8 галерея второго этажа: настил на кронштейнах, перила, двери и окна
  cl('N8'); [-1, 1].forEach(k => side4(k, 10.5)([range(5).map(i => bx(7.3, 0.07, 0.19, A.wood, 0, 2.86, WF + 0.12 + i * 0.2)), [-3.35, -0.6, 0.6, 3.35].map(x => [bx(0.14, 0.16, 1.15, L.timber, x, 2.74, WF + 0.5), bx(0.12, 0.12, 1.05, L.timber, x, 2.42, WF + 0.36, -0.72)]), range(8).map(i => bx(0.06, 0.92, 0.06, L.timber, (i - 3.5) * 1.02, 3.35, WF + 1)), bx(7.3, 0.08, 0.09, L.timber, 0, 3.82, WF + 1), bx(7.3, 0.05, 0.05, L.timber, 0, 3.35, WF + 1),
    [-2.4, 0.4, 2.6].map((x, i) => i === 1 ? [shift(surround(0.8, 2.9, 4.65, { jw: 0.18, lh: 0.22, c: 0, bare: 1 }), x), M4s(x, 2.9, 0, leaf(0.8, 1.75, k < 0 ? L.blue : A.wood))] : pane(x, 3.55, 0.7, 0.85, (i + (k > 0)) % 2 === 0))]));
  // N9 бельё на верёвке, домашний скарб
  cl('N9'); [[9.3, 0], [11.7, 1]].forEach(([v, j]) => faceG(45, 0, v, -45, Y, [cy(0.012, 0.012, 6.35, L.rope, 0, 3.86, 0, 5, 0, PI / 2), range(5).map(i => bx(0.42 + 0.14 * (i % 2), 0.6 + 0.2 * ((i + j) % 3), 0.02, [A.cloth, L.red, A.nun, L.blue, A.robe][(i + j * 2) % 5], (i - 2) * 1.05, 3.84 - (0.6 + 0.2 * ((i + j) % 3)) / 2, 0, 0.05 * (i - 2)))]));
  const put = (id, a, kids) => { const i = IT[id]; cl(id); groupAt(i[3], Y, i[4], a, kids); tag(id, i[3], Y + 1.3, i[4]); };
  put('N10.1', 45, [barrel(0, 0, 0.85), crate(0, 0, 0.62, 0.5, 0.2)]); put('N10.2', -135, [bench(1.3), [-0.35, 0.3].map(x => bx(0.1, 0.12, 0.26, L.leather, x, 0.06, 0.32))]);
  // F0 фасад дома: портал с ключом, фонари, окно, лавка, коврик
  cl('F0'); faceG(45, 0, 14.5, -45, Y, [portal(1.6, 2.3, 'key'), leafAjar(A), pane(-2.75, 1, 0.9, 1, 1), pane(2.75, 1, 0.9, 1, 1), lamp(-1.75, 2.25), lamp(1.75, 2.25), bx(1.3, 0.02, 0.8, L.red, 0, 0.02, 1.1), row(-4.1, -1.4, 3, -0.03, 0.34, WF + 0.14), row(1.4, 4.1, 3, -0.03, 0.34, WF + 0.14), crown(8.1, 5.1)]); { const p = oc(45, 0, 12.3); addLight(p[0], Y + 2.4, p[1], 0xffa860, 24, 9, 0.07); } { const p = oc(45, 0, 13.6); tag('F0', p[0], Y + 2.9, p[1]); }
  { const p = oc(45, 0, 10.5); addLight(p[0], Y + 4.6, p[1], 0xffb070, 22, 12, 0.05); }
  // кто-то ходит за окном N5
  cl(''); const sil = faceG(45, 4.5, 8.4, -135, Y, [], ''), man = named('N5.s', M4(-1.35, 1.2, WF + 0.028)); man.userData.dyn = 1; [mesh(new THREE.CircleGeometry(0.09, 12), L.black, 0, 0.3, 0), mesh(new THREE.PlaneGeometry(0.22, 0.4), L.black, 0, 0.03, 0)].forEach(o => man.add(o)); sil.add(man); dyn.push(t => { const c = t % 13; man.position.x = -1.35 + 0.19 * sin(t * 0.55) * smooth(0, 2, c); man.scale.x = 0.8 + 0.2 * Math.abs(cos(t * 0.55)); });
}
const M4s = (x, y, z, kids) => { const g = M4(x, y, z); kids.flat(3).forEach(k => k && g.add(k)); return g; }, shift = (kids, x) => M4s(x, 0, 0, kids);
const leafAjar = A => { const g = M4(-0.78, 0, WF - 0.55, 'y', 1.75); range(4).forEach(i => g.add(bx(0.33, 2.24, 0.06, A.wood, 0.17 + i * 0.34, 1.13, 0))); [0.5, 1.7].forEach(y => g.add(bx(1.32, 0.09, 0.09, L.iron, 0.68, y, 0))); return g; };
const BG = [], BM = {}, RATS = [[225, 3.4, -5.2, 0], [135, -5, -2, 7]];   // грань, откуда и куда вдоль стены, сдвиг по времени
function banner(deg, u, holy) {
  const kind = holy ? 'holy' : 'scales';
  if (!BG.length) range(3).forEach(() => { const g = new THREE.PlaneGeometry(1.35, 3.6, 6, 14); g.translate(0, -1.8, 0); g.userData.b = g.attributes.position.array.slice(); BG.push(g); });
  if (!BM[kind]) { const c = document.createElement('canvas'); c.width = 270; c.height = 840; const g = c.getContext('2d'), ink = holy ? '#5b4a2a' : '#b98f3c'; g.beginPath(); g.moveTo(0, 0); g.lineTo(270, 0); g.lineTo(270, 740); g.lineTo(135, 840); g.lineTo(0, 740); g.closePath(); g.clip(); g.fillStyle = holy ? '#a59c86' : '#4b1512'; g.fillRect(0, 0, 270, 840); for (let i = 0; i < 2600; i++) { g.fillStyle = `rgba(0,0,0,${random() * 0.1})`; g.fillRect(random() * 270, random() * 840, 1 + random() * 3, 8 + random() * 40); } g.strokeStyle = ink; g.lineWidth = 9; g.beginPath(); g.moveTo(16, 0); g.lineTo(16, 732); g.lineTo(135, 818); g.lineTo(254, 732); g.lineTo(254, 0); g.stroke(); g.lineWidth = 13; g.beginPath();
    if (holy) { g.moveTo(135, 200); g.lineTo(135, 560); g.moveTo(60, 310); g.lineTo(210, 310); g.moveTo(195, 310); g.arc(135, 310, 60, 0, 7); } else { g.moveTo(135, 210); g.lineTo(135, 520); g.moveTo(90, 520); g.lineTo(180, 520); g.moveTo(50, 270); g.lineTo(220, 270); [60, 210].forEach(x => { g.moveTo(x, 270); g.lineTo(x - 26, 390); g.moveTo(x, 270); g.lineTo(x + 26, 390); g.moveTo(x + 32, 390); g.arc(x, 390, 32, 0, PI); }); } g.stroke();
    const t = new THREE.CanvasTexture(c); t.encoding = THREE.sRGBEncoding; t.anisotropy = 8; BM[kind] = new THREE.MeshStandardMaterial({ map: t, alphaTest: 0.5, side: THREE.DoubleSide, roughness: 0.95, envMapIntensity: 0.4 }); }
  const p = oc(deg, u, -0.52), o = mesh(BG[(Math.abs(deg / 45) + (u > 0)) % 3], BM[kind], p[0], 9.68, p[1], 0, -rad(deg)); o.castShadow = o.receiveShadow = true; o.frustumCulled = false; o.userData.banner = [kind, (Math.abs(deg / 45) + (u > 0)) % 3]; o.userData.cl = 'B9'; root.add(o);
  groupAt(p[0], 9.71, p[1], -deg, [cy(0.045, 0.045, 1.6, L.iron, 0, 0, 0, 8, 0, PI / 2), ...[-1, 1].map(k => sp(0.09, L.brass, k * 0.82, 0, 0)), ...[-1, 1].map(k => bx(0.05, 0.05, 0.4, L.iron, k * 0.55, 0.02, -0.18))]);
}
function rooms(A) {
  // балки и карниз в каждой комнате
  if (!cut) HUB.rooms.filter(r => r.at !== undefined && r.id !== 'N1').forEach(r => { cl(''); const g = faceG(r.at, 0, r.v || 0, -r.at, r.y || 0, []), n = Math.round(r.d / 1.9); range(n).forEach(i => { const z = -(i + 0.5) * r.d / n; g.add(bx(r.w, 0.3, 0.26, L.timber, 0, r.h - 0.16, z)); [-1, 1].forEach(k => g.add(bx(0.16, 0.8, 0.16, L.timber, k * (r.w / 2 - 0.5), r.h - 0.6, z, 0, 0, -k * 0.75), bx(0.3, 0.3, 0.34, L.carve, k * (r.w / 2 - 0.32), r.h - 1.02, z))); }); [-1, 1].forEach(k => g.add(bx(0.2, 0.18, r.d, L.carve, k * (r.w / 2 - 0.34), r.h - 0.08, -r.d / 2), bx(0.12, 0.36, r.d - 0.3, L.carve, k * (r.w / 2 - 0.32), 0.18, -r.d / 2))); g.add(bx(r.w, 0.18, 0.2, L.carve, 0, r.h - 0.08, -r.d + 0.36)); });
  const put = (id, a, kids, y = 1.7) => { const i = IT[id]; group(i[3], 0, i[4], a, kids); tag(id, i[3], y, i[4]); }, room = (deg, u, v, a, kids, y = 0) => { const p = oc(deg, u, v); return group(p[0], y, p[1], a, kids); }; cl('room');
  // кузня
  put('C2.5', 0, [bx(0.8, 0.1, 1.7, A.wood, 0, 0.85, 0), ...[-1, 1].flatMap(i => [-1, 1].map(k => bx(0.1, 0.8, 0.1, L.timber, i * 0.3, 0.4, k * 0.7))), ...range(4).map(i => bx(0.6, 0.02, 0.06, L.iron, 0, 0.92, -0.6 + i * 0.22, 0, 0.2 * i, 0)), cy(0.03, 0.03, 0.4, L.timber, 0, 0.95, 0.5, 6, 0, 1.57), bx(0.12, 0.12, 0.2, L.iron, 0.2, 0.96, 0.5)], 1.4);
  put('C2.6', 0, [barrel(0, 0, 0.95), cy(0.27, 0.27, 0.02, A.eMirror, 0, 0.87, 0, 14)], 1.3);
  const fb = IT['C2.4'], fg = group(fb[3], 0.75, fb[4], 90, [], 1), lid = M4(0, 0, 0.5); [bx(0.7, 0.05, 1, A.wood, 0, 0.18, -0.5), bx(0.62, 0.2, 0.86, L.leather, 0, 0.06, -0.52)].forEach(o => lid.add(o)); fg.add(lid, bx(0.7, 0.05, 1, A.wood, 0, -0.06, 0), bx(0.12, 0.7, 0.12, L.timber, 0, -0.4, 0), cy(0.05, 0.09, 0.5, L.iron, 0, 0, 0.7, 8, PI / 2)); live(named('C2.4', lid), t => { lid.rotation.x = 0.16 + 0.16 * sin(t * 1.7); }); live(fg); tag('C2.4', fb[3], 1.4, fb[4]);
  if (!cut) root.add(smokeMesh(P_('C2.1').x, 1.7, P_('C2.1').z, 1.4, 2.4, [0.1, 0.085, 0.075], 0.7));
  room(270, -4.1, 2.2, 180 - 0, [bx(0.06, 0.1, 1.8, L.timber, 0, 1.8, 0), ...range(5).map(i => [bx(0.03, 0.9 - 0.1 * (i % 2), 0.09, L.iron, 0, 1.3, -0.7 + i * 0.35), bx(0.05, 0.05, 0.2, L.brass, 0, 1.7, -0.7 + i * 0.35)])]).rotation.y = PI / 2;
  // капелла
  put('D13.1', -90, bench(2.4), 1); put('D13.2', -90, bench(2.4), 1);
  const al = P_('D1'); [[-1.5, 1.1], [1.5, 1.1], [-1.9, 0.5], [1.9, 0.5]].forEach(([u, h], i) => { const p = oc(90, u, 9.9); group(p[0], 0, p[1], 0, [cy(0.04, 0.04, h, L.brass, 0, h / 2, 0, 8), cy(0.2, 0.24, 0.05, L.brass, 0, 0.03, 0), cy(0.13, 0.04, 0.06, L.brass, 0, h, 0), cy(0.05, 0.05, 0.3, L.wax, 0, h + 0.17, 0, 8)]); flames.push([p[0], h + 0.3, p[1], 0.15, 0.34, 1.3]); });
  range(14).forEach(i => { const p = oc(90, -1.1 + (i * 0.618 % 1) * 2.2, 9.1 + (i % 3) * 0.12), h = 0.1 + (i * 0.37 % 1) * 0.2; group(p[0], 0, p[1], 0, [cy(0.04, 0.05, h, L.wax, 0, h / 2, 0, 7)]); flames.push([p[0], h - 0.01, p[1], 0.12, 0.26, 1.2]); }); [-0.6, 0.6].forEach(u => { const p = oc(90, u, 10); flames.push([p[0], 1.3, p[1], 0.15, 0.32, 1.3]); }); tag('D12', al.x - 0.8, 1.6, al.z);
  if (!cut) { const c = oc(90, 0, 7.4), g = group(c[0], 6.7, c[1], 0, [chain(4.1), sp(0.17, L.brass, 0, -4.3, 0, 0.8), cy(0.03, 0.17, 0.2, L.brass, 0, -4.14, 0, 8), cy(0.07, 0.1, 0.06, L.brass, 0, -4.46, 0, 8)]), s = smokeMesh(0, -4.2, 0, 0.9, 2.6, [0.16, 0.15, 0.14], 0.8); live(named('D11', g), t => { g.rotation.x = (0.13 + amp) * sin(t * 1.53); }); g.add(s); tag('D11', c[0], 2, c[1]); }
  room(90, 0, 10.62, -90, [scaleG(EMB.cross(L.brass), 0, 4.4, 0.05, 2.4), tor(1.7, 0.1, L.carve, 0, 4.6, 0)]);
  // фехтовальный зал, привратная, келья
  [[-5.4, 90], [5.4, -90]].forEach(([u, a]) => [3, 8].forEach((v, i) => { if (u > 0) return; room(0, u, v, a, [scaleG(EMB.shield(i ? L.red : L.blue), 0, 2.5, 0.05, 1.1), scaleG(EMB.swords(L.iron), 0, 2.45, -0.02, 1.5)]); }));
  room(0, 0, 10.55, 0, [-3.2, 3.2].map(x => [scaleG(EMB.shield(x < 0 ? L.red : L.blue), x, 2.6, 0.05, 1.1), scaleG(EMB.swords(L.iron), x, 2.55, -0.02, 1.5)]));
  { const p = oc(0, 0, 6.3); [2.6, 1.3].forEach(r => root.add(mesh(new THREE.RingGeometry(r, r + 0.08, 48), L.bone, p[0], 0.05, p[1], -PI / 2))); }
  if (!cut) room(180, 0, 6.3, 0, [range(9).map(i => bx(0.07, 1.3, 0.07, L.iron, (i - 4) * 0.42, 3.85, 0)), [3.4, 3.9].map(y => bx(3.6, 0.07, 0.09, L.iron, 0, y, 0)), range(9).map(i => mesh(new THREE.ConeGeometry(0.06, 0.2, 4), L.iron, (i - 4) * 0.42, 3.1, 0, PI))]);
  home(A, room); if (!cut) { cl('D14'); faceG(90, 0, 11, -90, 0, [-3.7, 3.7].map(u => shift(lancet(1.1, 2.4, 5.4), u))); }
  cl('F'); room(45, 0.3, 18, -45, [bx(2.6, 0.02, 1.8, L.red, 0, 0.03, 0), bx(2.3, 0.02, 1.5, L.leather, 0, 0.036, 0), bx(1.9, 0.02, 1.1, L.red, 0, 0.042, 0)]);
  // B1 Весовщик: слепая фигура в капюшоне держит коромысло над головой; чаши качаются
  cl('B1'); const b = P_('B1'), S = L.carve, g = group(b.x, 0, b.z, 0, [heartBox(1.5, 0.9, 1.3, 0.45), hb(-0.85, 0, 0, 0.3, -0.75, 0.75, { c: 0.05 }), hb(0, 0.85, 0, 0.3, -0.75, 0.75, { c: 0.05 }), hb(-0.72, 0.1, 0.3, 0.78, -0.62, 0.62), hb(0.1, 0.72, 0.3, 0.78, -0.62, 0.62), hb(-0.8, 0.8, 0.78, 0.95, -0.7, 0.7, { c: 0.05 }), bx(1.5, 0.08, 1.3, L.iron, 0, 0.54, 0), scaleG(EMB.scales(L.brass), 0, 0.55, 0.67, 0.34),
    lat([[0.58, 0], [0.54, 0.4], [0.4, 1.2], [0.37, 1.6], [0.45, 2], [0.32, 2.24], [0.1, 2.3]], S, 0, 0.95, 0, 14), range(9).map(i => cy(0.03, 0.06, 1, S, 0.47 * sin((i - 4) * 0.36), 1.48, 0.47 * cos((i - 4) * 0.36), 6, -0.12)), sp(0.2, S, 0, 3.42, 0.05, 1.25), lat([[0.34, -0.4], [0.32, 0], [0.22, 0.27], [0, 0.34]], S, 0, 3.46, -0.05, 12), bx(0.36, 0.09, 0.1, L.inlay, 0, 3.47, 0.2),
    // руки подняты к серьге коромысла
    [-1, 1].map(k => [limb([k * 0.4, 2.98, 0], [k * 0.52, 3.5, 0.16], 0.15, 0.12, S), limb([k * 0.52, 3.5, 0.16], [k * 0.12, 4.08, 0.12], 0.12, 0.07, S), sp(0.085, S, k * 0.11, 4.12, 0.12)]), cy(0.045, 0.045, 0.5, L.brass, 0, 4.24, 0.12, 8), tor(0.1, 0.025, L.brass, 0, 4.5, 0.12)]);
  [-0.62, -0.46, 0.5, 0.64].forEach((u, i) => { group(b.x + u, 0, b.z + 0.55, 0, [cy(0.045, 0.05, 0.12 + 0.05 * (i % 2), L.wax, 0, 1.02, 0, 7)]); FL(b.x + u, 1.1 + 0.05 * (i % 2), b.z + 0.55, 0.13, 0.28, 1.2); }); if (!cut) addLight(b.x, 2.6, b.z + 2.3, 0xffa860, 11, 6.5, 0.07);
  const beam = named('B1', M4(0, 4.36, 0.12)); beam.userData.dyn = 1; const pans = [-1, 1].map(k => { const p = named('pan' + (k > 0 ? 1 : 0), M4(k * 1.55, 0, 0)); p.userData.dyn = 1; range(3).forEach(i => p.add(cy(0.012, 0.012, 1.66, L.iron, 0.29 * cos(i * 2.09), -0.8, 0.29 * sin(i * 2.09), 5, -sin(i * 2.09) * 0.36, cos(i * 2.09) * 0.36))); p.add(lat([[0, 0], [0.4, 0.02], [0.58, 0.12], [0.62, 0.2]], L.brass, 0, -1.72, 0, 18)); range(k < 0 ? 26 : 5).forEach(i => p.add(k < 0 ? cy(0.05, 0.05, 0.014, L.brass, 0.3 * sin(i * 2.4) * (i / 26), -1.66 + 0.012 * (26 - i) * 0.6, 0.3 * cos(i * 2.4) * (i / 26), 9, 0.3 * sin(i), 0.3 * cos(i)) : mesh(new THREE.OctahedronGeometry(0.13), L.ore, 0.2 * cos(i * 1.3), -1.6, 0.2 * sin(i * 1.3), i, i, 0, 1))); beam.add(p); return p; });
  beam.add(bx(3.3, 0.13, 0.1, L.brass, 0, 0, 0), ...[-1, 1].map(k => bx(0.1, 0.22, 0.18, L.iron, k * 1.55, 0, 0)), sp(0.13, L.brass, 0, 0.02, 0), bx(0.05, 0.4, 0.04, L.brass, 0, -0.22, 0.08)); g.add(beam); g.updateMatrixWorld(true); pans.forEach(p => bake(p, p)); bake(beam, beam);
  dyn.push(t => { beam.rotation.z = 0.05 * sin(t * 0.8) + 0.03 * sin(t * 0.37) + amp * sin(t * 3); pans.forEach(p => { p.rotation.z = -beam.rotation.z; p.rotation.x = 0.03 * sin(t * 1.4 + p.position.x); }); });
}
const heartBox = (w, h, d, y) => bx(w, h, d, L.mortar, 0, y, 0), limb = (a, b, r0, r1, m) => { const A3 = new V3(...a), B3 = new V3(...b), o = mesh(new THREE.CylinderGeometry(r1, r0, A3.distanceTo(B3), 8), m, 0, 0, 0); o.position.lerpVectors(A3, B3, 0.5); o.quaternion.setFromUnitVectors(new V3(0, 1, 0), B3.sub(A3).normalize()); return o; };
// F дом: очаг, стол, заложенный проём в будущую комнату
function home(A, room) {
  const put = (id, a, kids) => { const i = IT[id]; cl(id); group(i[3], 0, i[4], a, kids); tag(id, i[3], 1.7 + HOME, i[4]); };
  cl('F8'); const y = HOME, h = faceG(45, 4, 17.2, -135, y, [surround(1.1, 0, 1.05, { jw: 0.3, f: 0.45, c: 0.2, bare: 1 }), bx(1.1, 1.05, 0.04, L.black, 0, 0.52, WF + 0.01), hb(-0.95, 0.95, -0.02, 0.1, WF - 0.1, WF + 0.8), cut ? null : [hb(-0.8, 0.8, 1.45, 2.2, WF - 0.1, WF + 0.45, { tx: 0.62, tz: 0.7 }), stack(-0.48, 0.48, 2.2, 3.7, 3, WF + 0.26)], range(3).map(i => cy(0.06, 0.07, 0.62, L.timber, 0, 0.17 + 0.07 * (i === 2), WF + 0.18 + 0.1 * i, 7, 0, PI / 2 + 0.12 * (i - 1)))]), f = oc(45, 3.45, 17.2);
  [-0.15, 0.05, 0.2].forEach((k, i) => flames.push([...wAt(f, k, y + 0.2), 0.42, 0.55 + 0.15 * (i % 2), 0.9])); if (!cut) addLight(oc(45, 2.9, 17.2)[0], y + 0.8, oc(45, 2.9, 17.2)[1], 0xff8a3c, 34, 9, 0.16); tag('F8', oc(45, 3.2, 17.2)[0], y + 1.8, oc(45, 3.2, 17.2)[1]);
  cl('F9'); faceG(45, -2, 21.5, -45, y, [surround(1.2, 0, 2.1, { jw: 0.26, lh: 0.3 }), cuts(0, 2.1, 6).map(([a, b], j) => cuts(-0.6, 0.6, 2 + j % 2).map(([c, d]) => hb(c, d, a, b, WF - 0.1, WF + 0.03 + hr() * 0.05, { a: 0.02 })))]); { const p = oc(45, -2, 20.8); tag('F9', p[0], y + 2.3, p[1]); }
  put('F10', -45, [bx(1.2, 0.07, 0.7, A.wood, 0, 0.76, 0), [-1, 1].flatMap(i => [-1, 1].map(k => bx(0.08, 0.74, 0.08, L.timber, i * 0.5, 0.37, k * 0.26))), cy(0.05, 0.05, 0.16, L.wax, 0.3, 0.87, 0, 7), cy(0.12, 0.09, 0.07, L.brass, -0.25, 0.83, 0.05, 10), bx(0.3, 0.03, 0.22, A.paper, 0, 0.81, 0.1, 0, 0.3), cy(0.17, 0.15, 0.06, A.wood, 0.1, 0.46, 0.68, 10), range(3).map(i => cy(0.025, 0.03, 0.44, L.timber, 0.1 + 0.11 * cos(i * 2.1), 0.22, 0.68 + 0.11 * sin(i * 2.1), 6))]); { const i = IT.F10, p = new V3(0.3, 0, 0).applyAxisAngle(new V3(0, 1, 0), -PI / 4); FL(i[3] + p.x, 0.94, i[4] + p.z, 0.13, 0.28, 1.2); }
}
const wAt = (p, k, y) => [p[0] - k * 0.7, y, p[1] + k * 0.7 * -1];
// Люди: дышат, поворачивают голову к игроку ближе 6 м; подмастерье C2.3 бьёт по наковальне.
function people(A) {
  const person = (id, x, z, a, o) => { cl(id); const m = o.robe, body = M4(), head = M4(0, 1.52, 0.02), arms = [-1, 1].map(k => M4(k * 0.25, 1.36, 0)), g = group(x, 0, z, a, [body], 1); [body, head, ...arms].forEach((p, i) => { p.userData.dyn = 1; named(['Body', 'Head', 'ArmL', 'ArmR'][i], p); }); named(id, g);
    [lat([[0.33, 0], [0.3, 0.2], [0.23, 0.85], [0.21, 1], [0.27, 1.3], [0.2, 1.43], [0.07, 1.5]], m, 0, 0, 0, 14), tor(0.225, 0.03, L.leather, 0, 0.95, 0, PI / 2), o.apron && bx(0.36, 0.95, 0.05, o.apron, 0, 0.82, 0.22, -0.08), o.badge && scaleG(EMB[o.badge](L.brass), 0, 1.2, 0.27, 0.16)].forEach(p => p && body.add(p));
    [sp(0.125, A.skin, 0, 0.1, 0, 1.22), bx(0.035, 0.06, 0.05, A.skin, 0, 0.09, 0.125), ...[-1, 1].map(k => sp(0.016, L.black, k * 0.045, 0.125, 0.112)), o.hood ? lat([[0.2, -0.14], [0.19, 0.08], [0.13, 0.25], [0, 0.3]], o.hood, 0, 0, -0.05, 12) : sp(0.135, o.hair || L.fur, 0, 0.15, -0.025, 1.05), o.beard && sp(0.09, o.beard, 0, -0.01, 0.07, 1.3)].forEach(p => p && head.add(p));
    arms.forEach((p, i) => { const s = i ? 1 : -1; [cy(0.06, 0.085, 0.36, m, s * 0.03, -0.17, 0, 8), cy(0.05, 0.06, 0.32, m, s * 0.02 - s * 0.05, -0.38, 0.13, 8, -0.95), sp(0.055, A.skin, -s * 0.05, -0.47, 0.27)].forEach(q => p.add(q)); body.add(p); }); body.add(head); [body, head, ...arms].forEach(p => { g.updateMatrixWorld(true); bake(p, p); });
    const ph = x * 1.7 + z, wx = g.position; dyn.push(t => { body.scale.y = 1 + 0.008 * sin(t * 1.5 + ph); body.rotation.z = 0.02 * sin(t * 0.5 + ph); body.rotation.y = 0.05 * sin(t * 0.31 + ph); const dx = K.cam.position.x - wx.x, dz = K.cam.position.z - wx.z, d = hypot(dx, dz); let y = 0.35 * sin(t * 0.23 + ph) * smooth(-0.2, 0.5, sin(t * 0.17 + ph)); if (d < 6 && K.mode !== 'cut' && !o.busy) { y = Math.atan2(dx, dz) - rad(a); y = clamp(Math.atan2(sin(y), cos(y)), -1.1, 1.1); } head.rotation.y += (y - head.rotation.y) * 0.06; if (!o.busy) arms.forEach((p, i) => p.rotation.x = -0.12 + 0.05 * sin(t * 0.7 + ph + i)); });
    return { arms, body, head }; };
  const st = (id, o) => person(id, V_[id][0], V_[id][1], V_[id][2], o);
  st('M1', { robe: L.red, badge: 'scales', beard: L.fur }); st('M2', { robe: A.robe, apron: L.apron, hair: L.leather }); st('M3', { robe: A.cloth, apron: L.leather, beard: A.nun, hair: A.nun }); st('M4', { robe: A.nun, hood: A.nun, badge: 'cross' }); st('M5', { robe: L.blue, badge: 'scales', hood: L.blue });
  { const n = IT.N7; person('N7', n[3], n[4], 45, { robe: A.cloth, apron: A.nun, hair: L.leather }); tag('N7', n[3], HOME + 2, n[4]); }
  const s = IT['C2.3'], sm = person('C2.3', s[3], s[4], -270, { robe: A.robe, apron: L.apron, busy: 1 }), h = M4(0.05, -0.47, 0.27); [cy(0.02, 0.02, 0.5, L.timber, 0, 0.02, 0.16, 6, PI / 2), bx(0.1, 0.1, 0.2, L.iron, 0, 0, 0.42, PI / 2)].forEach(o => h.add(o)); sm.arms[0].add(h); live(named('Hammer', h)); tag('C2.3', s[3], 2.1, s[4]); sm.arms[1].rotation.x = -0.45;
  let last = 0; dyn.push(t => { const c = t % 10.4, n = Math.floor(c / 1.3), f = c % 1.3 / 1.3, on = n < 5, up = on ? (f < 0.62 ? smooth(0, 0.5, f) : 1 - ((f - 0.62) / 0.13) ** 2) : 0; sm.arms[0].rotation.x = -0.35 - 1.5 * clamp(f > 0.75 ? 0 : up, 0, 1); sm.body.rotation.x = 0.1 + 0.06 * (1 - clamp(up, 0, 1)); sm.head.rotation.x = 0.3; const k = Math.floor(t / 10.4) * 8 + n; if (on && f > 0.75 && last !== k) { last = k; hit = t; const an = P_('C2.2'); S.at(n % 2 ? 'hammer1' : 'hammer2', an.x, 1, an.z, 0.8, 0.96 + random() * 0.08); } });
}
// Колесо, цевочная шестерня, вертушка и нория; все скорости связаны зацеплением.
function mechanism(A) {
  cl('A5'); const R = 3.8, Y = P_('A5').y, w = 2 * PI / 38, r1 = 1.2, X1 = 1.4, w1 = w * R / r1, WY = Y - R - 0.25;   // WY — середина цевочной шестерни; не S: S — звук
  // A5.4 балка и опоры
  cl('A5.4'); groupAt(0, 0, 0, 0, [bx(2 * DA + 0.1, 0.55, 0.55, L.timber, 0, Y, 0), [-1, 1].map(k => [bx(3.4, 0.34, 0.34, L.timber, k * 6.35, Y - 1.05, 0, 0, 0, k * -0.5), bx(4.6, 0.3, 0.3, L.timber, k * 5.1, Y + 1.7, 0, 0, 0, k * -0.62), [2.8, 5].map(x => bx(0.12, 0.64, 0.64, L.iron, k * x, Y, 0)), bx(0.3, 4.4, 0.3, L.timber, k * 2.9, Y + 2.2, 0)]), bx(6.4, 0.3, 0.3, L.timber, 0, Y + 4.4, 0)]); [90, 270].forEach(d => faceG(d, 0, DA - OA + WF, -d, 0, [hb(-0.42, 0.42, Y - 0.85, Y - 0.29, WF - 0.1, WF + 0.95, { tz: 1.15 }), hb(-0.38, 0.38, Y - 1.45, Y - 0.85, WF - 0.1, WF + 0.62, { tz: 1.35 }), hb(-0.32, 0.32, Y - 2.05, Y - 1.45, WF - 0.1, WF + 0.36, { tz: 1.6 })])); cl('A5');
  // A5 колесо
  const wheel = group(0, Y, 0, 0, [[-0.2, 0.2].map(x => tor(R - 0.12, 0.12, L.timber, x, 0, 0, 0, PI / 2, 0, 48)), tor(R - 0.02, 0.07, L.iron, 0, 0, 0, 0, PI / 2, 0, 48), tor(1.7, 0.1, L.timber, 0, 0, 0, 0, PI / 2, 0, 32), range(12).map(i => { const g = M4(0, 0, 0, 'x', i * PI / 6); [bx(0.2, R - 0.5, 0.24, L.timber, 0, R / 2 + 0.15, 0), bx(0.3, 0.3, 0.32, L.iron, 0, R - 0.18, 0), bx(0.26, 0.14, 0.3, L.iron, 0, 1.7, 0)].forEach(o => g.add(o)); return g; }), range(34).map(i => { const g = M4(0, 0, 0, 'x', i * 2 * PI / 34); g.add(bx(0.34, 0.34, 0.2, L.timber, 0, R + 0.12, 0)); return g; }), cy(0.62, 0.62, 0.7, L.timber, 0, 0, 0, 12, 0, PI / 2), [-0.3, 0.3].map(x => cy(0.66, 0.66, 0.1, L.iron, x, 0, 0, 16, 0, PI / 2)), [-0.36, 0.36].map(x => cy(0.42, 0.42, 0.1, L.brass, x, 0, 0, 16, 0, PI / 2))]); live(named('A5', wheel), t => { wheel.rotation.x = -w * t; });
  // A5.1 вал с цевочной шестернёй, A5.2 вертушка
  const shaft = group(X1, 0, 0, 0, [cy(0.14, 0.14, Y + 3.4, L.timber, 0, (Y - 3.8) / 2 + 0.05, 0, 10), [WY + 0.6, WY - 0.6].map(y => [cy(1.3, 1.3, 0.16, L.timber, 0, y, 0, 20), tor(1.3, 0.05, L.iron, 0, y, 0, PI / 2)]), range(12).map(i => cy(0.07, 0.07, 1.1, L.iron, r1 * cos(i * PI / 6), WY, r1 * sin(i * PI / 6), 8)), [10.6, 8.6, 6.6, 4.6, 2.6, 0.6, -1.4].map(y => cy(0.18, 0.18, 0.14, L.iron, 0, y, 0, 10)),
    cy(0.5, 0.4, 0.5, L.iron, 0, -3.2, 0, 12), tor(2.72, 0.05, L.iron, 0, -3.2, 0, PI / 2, 0, 0, 40), range(6).map(i => { const g = M4(0, -3.2, 0, 'y', i * PI / 3); g.add(bx(2.3, 0.05, 1.05, L.timber, 1.55, 0, 0, 0.42), bx(2.5, 0.09, 0.09, L.iron, 1.5, 0.04, 0)); return g; })]); live(named('A5.1', shaft), t => { shaft.rotation.y = w1 * t; });
  group(X1, 0, 0, 0, [bx(0.6, 0.4, 0.6, L.iron, 0, Y - 0.42, 0), cy(0.3, 0.3, 0.2, L.brass, 0, Y - 0.7, 0, 12), bx(0.22, 0.22, 8.8, L.timber, 0, -2, 0), cy(0.28, 0.28, 0.3, L.iron, 0, -2, 0, 12)]);
  // A5.3 нория: длина петли — вверх, полукруг, вниз; ковш опрокидывается вместе с цепью
  const deep = -13, str = Y - deep, arc = PI * (R + 0.18), len = 2 * str + arc, RR = R + 0.18, speed = w * RR, O = new THREE.Object3D(), where = s => { s = ((s % len) + len) % len; let z, y, a; if (s < str) { z = RR; y = deep + s; a = 0; } else if (s < str + arc) { a = (s - str) / RR; z = RR * cos(a); y = Y + RR * sin(a); } else { z = -RR; y = Y - (s - str - arc); a = PI; } O.position.set(0, y, z); O.rotation.set(-a, 0, 0); O.updateMatrix(); return O; };
  const inst = (name, src, n, step, off) => { const g = M4(); src.forEach(o => g.add(o)); g.updateMatrixWorld(true); bake(g, g); return g.children.map(o => { const m = new THREE.InstancedMesh(o.geometry, o.material, n); m.castShadow = m.receiveShadow = true; m.frustumCulled = false; m.userData.dyn = 1; m.name = name; root.add(m); return [m, step, off]; }); };
  const nb = 30, nl = 2 * Math.round(len / 0.36 / 2), sets = [...inst('bucket', [bx(0.86, 0.06, 0.42, A.wood, 0, -0.26, 0.2), ...[-1, 1].map(k => bx(0.05, 0.5, 0.42, A.wood, k * 0.42, -0.02, 0.2)), bx(0.86, 0.5, 0.05, A.wood, 0, -0.02, 0), bx(0.86, 0.42, 0.05, A.wood, 0, -0.06, 0.41, 0.2), bx(0.92, 0.05, 0.5, L.iron, 0, -0.12, 0.2)], nb, len / nb, 0), ...[-0.32, 0.32].flatMap(x => inst('link', [tor(0.12, 0.028, L.iron, x, 0, 0, 0, PI / 2, 0, 8)], nl, len / nl, 0))];
  // светящаяся пыль в ковше — отдельный меш без освещения: bake его не берёт
  const dust = new THREE.InstancedMesh(new THREE.BoxGeometry(0.72, 0.05, 0.3).translate(0, 0.16, 0.2), A.eBlue, nb); dust.frustumCulled = false; dust.userData.dyn = 1; dust.name = 'dust'; root.add(dust);
  let step = -1; dyn.push(t => { const s = speed * t; sets.forEach(([m, d, o]) => { for (let i = 0; i < m.count; i++) m.setMatrixAt(i, where(s + i * d + o).matrix); m.instanceMatrix.needsUpdate = true; }); for (let i = 0; i < nb; i++) { const o = where(s + i * len / nb), full = o.rotation.x > -1.5; o.scale.setScalar(full ? 1 : 0.001); o.updateMatrix(); dust.setMatrixAt(i, o.matrix); o.scale.setScalar(1); } dust.instanceMatrix.needsUpdate = true; const k = Math.floor((s - str - arc / 2) / (len / nb)); if (k !== step) { if (step !== -1) S.at('clank' + (1 + (k % 3 + 3) % 3), 0, Y + R, 0, 0.5, 0.85 + random() * 0.15); step = k; } });
  // A11 цепи клети
  [[-5.4, 0.42, 9.5], [4.6, -0.42, 7], [-4.3, -0.42, 4.4]].forEach(([x, z, l], i) => { const g = groupAt(x, Y - 0.3, z, 0, [chain(l, 0.2), i === 0 ? [bx(1.1, 0.08, 0.08, L.iron, 0.2, -l - 0.05, 0, 0, 0, 0.35), bx(0.08, 0.7, 0.08, L.iron, 0.55, -l - 0.25, 0, 0, 0, 0.2)] : tor(0.12, 0.03, L.iron, 0, -l - 0.05, 0, 0, 0, 4.4)]); live(named('A11.' + i, g), t => { g.rotation.z = (0.025 + amp * 1.6) * sin(t * (1.3 + i * 0.2) + i); g.rotation.x = (0.02 + amp) * sin(t * (1.1 + i * 0.15) + i * 2); }); if (!i) tag('A11', x, Y - l - 1, z); });
  tag('A5.1', X1 + 1.6, WY, 0); tag('A5.3', 0.9, 3.4, R);
  // A10 туман в горле, лучи
  const disc = (r, y, k, c) => { const m = mesh(new THREE.CircleGeometry(r, 40), shader('varying vec2 v;void main(){v=position.xy;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}', 'uniform float k,r;uniform vec3 c;varying vec2 v;void main(){float a=atan(v.y,v.x),d=length(v);float n=fbm(vec2(cos(a+t*.05+d*.25),sin(a+t*.05+d*.25))*d*.55+t*.06);gl_FragColor=vec4(c*(1.+1.3*q),k*smoothstep(.25,.75,n)*smoothstep(r,r*.7,d));}', { k: { value: k }, r: { value: r }, c: { value: new THREE.Color(...c) } }, 'mist'), 0, y, 0, -PI / 2); m.renderOrder = 2; root.add(m); };
  disc(4.6, -0.4, 0.1, [0.15, 0.4, 0.9]); disc(4.6, -2.2, 0.2, [0.15, 0.45, 1]); disc(4.6, -5, 0.45, [0.2, 0.6, 1.4]); disc(4.6, -8, 0.7, [0.3, 0.85, 2]); disc(4.6, -12, 1, [0.5, 1.3, 3]); disc(8, RISE + 0.2, 0.055, [0.2, 0.4, 0.75]);
  const cone = (r0, r1, y0, y1, k) => { const m = mesh(new THREE.CylinderGeometry(r1, r0, y1 - y0, 96, 1, true), shader('varying vec3 p;varying vec2 v;varying float f;void main(){p=position;v=uv;vec4 m=modelViewMatrix*vec4(position,1.);f=abs(dot(normalize(normalMatrix*normal),normalize(m.xyz)));gl_Position=projectionMatrix*m;}', 'uniform float w,k;varying vec3 p;varying vec2 v;varying float f;void main(){float a=atan(-p.z,p.x)-w*t,b=.5+.5*cos(a*6.);b=smoothstep(.35,.95,b);float n=fbm(vec2(a*3.,v.y*4.-t*.25));gl_FragColor=vec4(vec3(.15,.36,.8)*(1.+1.6*q),k*b*(.5+n)*pow(clamp(1.-v.y,0.,1.),1.6)*smoothstep(0.,.05,v.y)*f*smoothstep(0.,.35,f));}', { w: { value: w1 }, k: { value: k } }, 'rays'), 0.4, (y0 + y1) / 2, 0); m.renderOrder = 3; root.add(m); };
  cone(3.7, 7.3, 0.4, 22, 0.3); cone(2.4, 5.4, 0.4, 24, 0.24); cone(1.2, 3.2, 0.4, 25, 0.2);
}

// ───────── свет ─────────
function addLight(x, y, z, c, i, d, fl) { const l = new THREE.PointLight(c, i, d, 2); l.color = col(c); l.position.set(x, y, z); root.add(l); lights.push({ l, i, fl: fl || 0, ph: random() * 9, x, z }); return l; }
function setLights() {
  const old = []; root.traverse(o => { if ((o.isPointLight && o.userData.t !== undefined) || o.isAmbientLight || o.isDirectionalLight) old.push(o); }); old.forEach(o => o.parent.remove(o));
  root.add(new THREE.HemisphereLight(col(cut ? 0xc4cde0 : 0x6f8fc4), col(cut ? 0x8a7a66 : 0x5a3a22), cut ? 2.6 : 0.2));
  if (cut) { const d = new THREE.DirectionalLight(0xffe2bd, 2.2); d.position.set(26, 50, 18); d.castShadow = true; Object.assign(d.shadow.camera, { left: -30, right: 30, top: 30, bottom: -30, far: 120 }); d.shadow.mapSize.set(2048, 2048); d.shadow.bias = -0.0006; d.shadow.normalBias = 0.05; root.add(d); }
  const k = cut ? 0.6 : 1; let sh = 0;
  const shadow = (l, size, dynamic) => { if (cut) return; l.castShadow = true; l.shadow.mapSize.set(size, size); l.shadow.bias = -0.004; l.shadow.normalBias = 0.05; l.shadow.camera.near = 0.12; l.shadow.autoUpdate = !!dynamic; l.shadow.needsUpdate = true; };
  old.filter(o => o.isPointLight).forEach(o => { const t = o.userData.t, p = o.position, c = { 0xffc890: 0xffbe7e, 0xffa050: 0xffa257, 0xff7a30: 0xff6a20 }[o.color.getHex()] || 0x4f98ff;
    if (t === 'B3') return shadow(addLight(p.x, p.y - 0.15, p.z, 0xff9145, 120 * k, 26, 0.16), 1024, true);
    if (t === 'C2.1') return shadow(addLight(p.x + 1, 1.8, p.z, 0xff8038, 75 * k, 16, 0.2), 512);
    if (t === 'A4') return shadow(addLight(p.x, p.y + 0.1, p.z, 0x4f98ff, 60 * k, 20, 0.02), 512);
    if (t === 'A8') return addLight(0, 0.7, 0, 0x3f86ff, 45 * k, 18, 0);
    if (t === 'D5') return shadow(addLight(p.x, 2, p.z, c, 46 * k, 14, 0.08), 512);
    const candle = o.userData.i < 1; addLight(p.x, p.y + 0.15, p.z, c, (candle ? 20 : t.startsWith('B5') ? 30 : 38) * k, candle ? 8 : 13, candle ? 0.07 : 0.14); });
  if (cut) return;
  const s = new THREE.SpotLight(col(0x5a9cff), 4200, 46, 0.62, 0.35, 2); s.position.set(0.9, -8.6, 0); s.target.position.set(0.55, 16, 0); s.castShadow = true; s.shadow.mapSize.set(2048, 2048); s.shadow.bias = -0.0008; s.shadow.normalBias = 0.04; s.shadow.camera.near = 0.5; s.shadow.radius = 2; root.add(s, s.target); lights.push({ l: s, i: 4200, fl: 0.03, ph: 1, x: 0, z: 0, pit: 1 });
  // B21: пасмурный день из окон юго-запада; стекло тени не бросает, свод и стены — бросают
  const u = new THREE.DirectionalLight(col(0xdde6f0), 5); u.position.copy(SUN).multiplyScalar(-58).add(new V3(0, 8, 0)); u.target.position.set(0, 8, 0); u.castShadow = true; Object.assign(u.shadow.camera, { left: -24, right: 24, top: 24, bottom: -24, near: 8, far: 100 }); u.shadow.mapSize.set(2048, 2048); u.shadow.bias = -0.0008; u.shadow.normalBias = 0.06; u.shadow.autoUpdate = false; u.shadow.needsUpdate = true; root.add(u, u.target); lights.push({ l: u, i: 5, fl: 0, ph: 0, x: u.position.x, z: u.position.z, sun: 1 });
  addLight(0, 19.5, 0, 0xc4d4e8, 60, 16, 0);
}
function environment() { // тёмная комната с тёплыми и синей панелями — отражения для железа и латуни
  const s = new THREE.Scene(), p = (c, k, x, y, z, w, h) => { const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, 0.1), new THREE.MeshBasicMaterial({ color: col(c, k) })); m.position.set(x, y, z); m.lookAt(0, 0, 0); s.add(m); };
  s.add(new THREE.Mesh(new THREE.BoxGeometry(20, 20, 20), new THREE.MeshBasicMaterial({ color: col(0x2a2c36), side: THREE.BackSide }))); p(0xff8c3a, 9, -8, 1, -3, 3, 3); p(0xff8c3a, 7, 8, 2, 4, 2, 3); p(0xffa860, 6, 2, 6, 8, 3, 1); p(0x4f98ff, 1.6, 0, -8, -1, 7, 7);
  const g = new THREE.PMREMGenerator(K.R), t = g.fromScene(s, 0.04).texture; g.dispose(); return t;
}

// ───────── кадр ─────────
let env, post;
function tick(t, dt) {
  T += dt; if (T > nextQuake) shake();
  const e = T - quake, q = e < 0 || e > 9 ? 0 : smooth(0, 0.7, e) * (1 - smooth(3, 7.5, e)); U.t.value = T; U.q.value = q; U.hit.value = hit; amp += ((0.012 + 0.11 * q) - amp) * min(1, dt * (q > 0.1 ? 1.2 : 0.16));
  dyn.forEach(f => f(T)); const fl = document.body.classList.contains('noflick') ? 0 : 1;
  lights.forEach(o => { const n = sin(T * 11 + o.ph) * sin(T * 6.3 + o.ph * 2) + 0.5 * sin(T * 23 + o.ph * 3); o.l.intensity = o.i * (1 + fl * o.fl * n * (1 + 2 * q)) * (o.pit ? 1 + 1.1 * q : 1 - 0.35 * q * (o.fl > 0.05)); if (o.fl > 0.13) { o.l.position.x = o.x + 0.03 * sin(T * 9 + o.ph); o.l.position.z = o.z + 0.03 * sin(T * 7.7 + o.ph); } });
  S.tick(q); return q;
}
function shake() { quake = T; nextQuake = T + 80 + random() * 25; S.at('quake', 0, -2, 0, 1.6, 1); setTimeout(() => S.at('creak', -5, 15, 0, 1.2, 0.8), 900); }
const QV = 'varying vec2 v;void main(){v=uv;gl_Position=vec4(position.xy,0.,1.);}';
function makePost(R) {
  const quad = new THREE.Mesh(new THREE.PlaneBufferGeometry(2, 2), null), cam = new THREE.OrthographicCamera(-1, 1, 1, -1, 0, 1), sc = new THREE.Scene(); quad.frustumCulled = false; sc.add(quad);
  const mat = (fs, u) => new THREE.ShaderMaterial({ uniforms: u, vertexShader: QV, fragmentShader: 'varying vec2 v;' + fs, depthTest: false, depthWrite: false }), opt = { type: THREE.HalfFloatType, minFilter: THREE.LinearFilter, magFilter: THREE.LinearFilter };
  const main = new THREE.WebGLMultisampleRenderTarget(4, 4, opt), b = range(6).map(() => new THREE.WebGLRenderTarget(4, 4, Object.assign({ depthBuffer: false }, opt)));
  const bright = mat('uniform sampler2D a;uniform vec2 d;void main(){vec3 c=vec3(0.);for(int x=0;x<2;x++)for(int y=0;y<2;y++)c+=min(texture2D(a,v+(vec2(x,y)-.5)*d*2.).rgb,vec3(12.));c*=.25;float l=max(c.r,max(c.g,c.b));gl_FragColor=vec4(c*smoothstep(.75,1.9,l),1.);}', { a: { value: null }, d: { value: new THREE.Vector2() } });
  const blur = mat('uniform sampler2D a;uniform vec2 d;void main(){vec3 c=texture2D(a,v).rgb*.227;c+=(texture2D(a,v+d*1.385).rgb+texture2D(a,v-d*1.385).rgb)*.316;c+=(texture2D(a,v+d*3.23).rgb+texture2D(a,v-d*3.23).rgb)*.0703;gl_FragColor=vec4(c,1.);}', { a: { value: null }, d: { value: new THREE.Vector2() } });
  const out = mat('uniform sampler2D a,b0,b1,b2;uniform float t,ex;vec3 aces(vec3 x){return clamp(x*(2.51*x+.03)/(x*(2.43*x+.59)+.14),0.,1.);}void main(){vec3 c=texture2D(a,v).rgb+texture2D(b0,v).rgb*.35+texture2D(b1,v).rgb*.3+texture2D(b2,v).rgb*.3;vec2 p=v-.5;c*=1.-dot(p,p)*.95;c=aces(c*ex);float l=dot(c,vec3(.3,.59,.11));c=mix(c,c*mix(vec3(.88,.97,1.16),vec3(1.06,1.,.93),smoothstep(0.,.5,l)),.6);c=mix(12.92*c,1.055*pow(max(c,vec3(0.)),vec3(1./2.4))-.055,step(.0031308,c));c+=(fract(sin(dot(v+fract(t),vec2(12.9898,78.233)))*43758.5453)-.5)*.018;gl_FragColor=vec4(c,1.);}', { a: { value: main.texture }, b0: { value: b[0].texture }, b1: { value: b[2].texture }, b2: { value: b[4].texture }, t: { value: 0 }, ex: { value: 1 } });
  let W = 0, H = 0; const pass = (m, to) => { quad.material = m; R.setRenderTarget(to); R.render(sc, cam); };

  return (scene, camera, w, h, ex) => {
    if (w !== W || h !== H) { W = w; H = h; main.setSize(w, h); b.forEach((x, i) => { const k = [2, 2, 4, 4, 10, 10][i]; x.setSize(max(1, w / k | 0), max(1, h / k | 0)); }); }
    R.setRenderTarget(main); R.clear(); R.render(scene, camera); let src = main;
    [0, 2, 4].forEach(i => { bright.uniforms.a.value = src.texture; bright.uniforms.d.value.set(1 / src.width, 1 / src.height); if (i) { blur.uniforms.a.value = src.texture; blur.uniforms.d.value.set(1 / src.width, 1 / src.height); pass(blur, b[i]); } else pass(bright, b[i]); for (let k = 0; k < 2; k++) { blur.uniforms.a.value = b[i].texture; blur.uniforms.d.value.set((1 + k) / b[i].width, 0); pass(blur, b[i + 1]); blur.uniforms.a.value = b[i + 1].texture; blur.uniforms.d.value.set(0, (1 + k) / b[i].height); pass(blur, b[i]); } src = b[i]; });
    out.uniforms.t.value = T % 10; out.uniforms.ex.value = ex; pass(out, null);
  };
}
function render(R, scene, cam, w, h) {
  const q = U.q.value; U.px.value = h * 1.2; if (!env) env = environment(); scene.environment = env; scene.background = scene.userData.dark || (scene.userData.dark = new THREE.Color(0x020306));
  if (!cut) { scene.fog = scene.userData.fog || (scene.userData.fog = new THREE.FogExp2(col(0x121a28), 0.009)); if (q > 0) { cam.position.x += q * 0.02 * sin(T * 47); cam.position.y += q * 0.025 * sin(T * 53); cam.rotation.z = q * 0.004 * sin(T * 41); } else cam.rotation.z = 0; }
  R.physicallyCorrectLights = true; R.shadowMap.enabled = true; R.shadowMap.type = THREE.PCFSoftShadowMap; (post || (post = makePost(R)))(scene, cam, w, h, cut ? 0.8 : 1.15);
}
function off(R, scene) { R.physicallyCorrectLights = false; R.shadowMap.enabled = false; scene.environment = null; S.mute(true); }
// облёт зала по кругу; высота и взгляд плывут от парапета к своду
function tour(t, cam) { const a = t * 2 * PI / 80 + 2.9, r = 12; cam.position.set(r * sin(a), 1.9 + 2.3 * (0.5 - 0.5 * cos(t * 2 * PI / 53)), -r * cos(a)); cam.up.set(0, 1, 0); cam.lookAt(0, 8 + 5 * sin(t * 2 * PI / 47), 0); }

// ───────── звук ─────────
const S = (() => {
  let ac, bus, wet, on = false, buf = {}, last = [0, 0], walked = 0, stepN = 0;
  const pan = (x, y, z, ref = 2.2, roll = 1.3) => { const p = ac.createPanner(); p.panningModel = 'HRTF'; p.distanceModel = 'inverse'; p.refDistance = ref; p.rolloffFactor = roll; p.setPosition(x, y, z); p.connect(bus); const s = ac.createGain(); s.gain.value = 0.28; p.connect(s); s.connect(wet); return p; };
  const play = (name, node, gain, rate, loop) => { if (!buf[name]) return; const s = ac.createBufferSource(), g = ac.createGain(); s.buffer = buf[name]; s.playbackRate.value = rate || 1; g.gain.value = gain; s.connect(g); g.connect(node); s.loop = !!loop; s.start(0, loop ? random() * s.buffer.duration : 0); return g; };
  async function start() {
    ac = new (window.AudioContext || window.webkitAudioContext)(); bus = ac.createGain(); bus.gain.value = 0; const lim = ac.createDynamicsCompressor(); bus.connect(lim); lim.connect(ac.destination);
    wet = ac.createConvolver(); const n = ac.sampleRate * 3.2, ir = ac.createBuffer(2, n, ac.sampleRate); for (let c = 0; c < 2; c++) { const d = ir.getChannelData(c); let y = 0; for (let i = 0; i < n; i++) { const k = i / n; y += ((random() * 2 - 1) - y) * (0.65 - 0.55 * k); d[i] = y * (1 - k) ** 3.2; } } wet.buffer = ir; wet.connect(bus);
    await Promise.all(Object.entries(HUB_ASSETS.snd).map(async ([k, v]) => { const s = atob(v.split(',')[1]), a = new Uint8Array(s.length); for (let i = 0; i < a.length; i++) a[i] = s.charCodeAt(i); buf[k] = await ac.decodeAudioData(a.buffer); }));
    play('ambient', bus, 0.3, 0.9, 1); play('ambient', pan(0, -6, 0, 6, 1), 0.7, 0.55, 1); play('mech', pan(0, 16, 0, 9), 0.6, 1, 1); play('mech', pan(1.4, -2, 0, 3), 0.35, 0.7, 1);
    const b = V_.B3, f = P_('C2.1'), a = V_.A4, d = P_('D1'); play('fire', pan(b[0], 1, b[1]), 0.8, 1, 1); play('fire', pan(f.x, 1, f.z), 0.9, 0.8, 1); play('anchor', pan(a[0], 2, a[1], 1.6), 0.4, 1, 1); play('hum', pan(d.x, 2, d.z, 2), 0.3, 0.8, 1); play('drips', pan(8, 6, -8, 5), 0.6, 1, 1);
    HUB.props.filter(o => /^B5/.test(o.id)).forEach((o, i) => i % 2 || play('fire', pan(o.x, 2.2, o.z, 1), 0.35, 1.15, 1));
    const cy = P_('B1'); setInterval(() => on && !document.hidden && random() < 0.4 && at('coins' + (1 + Math.floor(random() * 3)), cy.x + 1.5, 1.2, cy.z + 2.5, 0.35, 0.95 + random() * 0.1), 5000); setInterval(() => on && !document.hidden && random() < 0.35 && at('creak', 5, 17, 0, 0.5, 0.7 + random() * 0.25), 13000);
  }
  function at(name, x, y, z, gain, rate) { if (on && ac && buf[name]) play(name, pan(x, y, z, 3), gain, rate); }
  function mute(m) { on = !m; if (ac) bus.gain.setTargetAtTime(on ? 0.9 : 0, ac.currentTime, 0.15); }
  function tick(q) {
    if (!ac || !on) return; const c = K.cam.position, l = ac.listener, d = K.cam.getWorldDirection(new V3()); if (K.mode === 'cut') { l.setPosition(0, 5, 6); l.setOrientation(0, 0, -1, 0, 1, 0); return; } l.setPosition(c.x, c.y, c.z); l.setOrientation(d.x, d.y, d.z, 0, 1, 0);
    if (K.mode === 'walk') { const m = hypot(c.x - last[0], c.z - last[1]); if (m < 1) walked += m; if (walked > 1.55) { walked = 0; play('step' + (1 + stepN++ % 4), bus, 0.4, 0.94 + random() * 0.12); } last = [c.x, c.z]; }
  }

  return { at, tick, mute, async toggle() { if (!ac) await start(); if (ac.state === 'suspended') await ac.resume(); mute(on); return on; }, get state() { return { on, loaded: Object.keys(buf).length, ctx: ac && ac.state }; } };
})();
// ───────── выгрузка в игру ─────────
// Координаты Unity (z вывернут, обход треугольников тоже). Узел — то, что движется или рисуется своим шейдером: место в родителе и сетки в своих осях.
// Сетка: base64 Float32 [место, нормаль, uv в метрах] на вершину и Uint32 индексов. drop — детали блокаута, которые слой заменил; cols — коробки коллизий.
let cols = [];
const F4 = v => +v.toFixed(4), PQ = m => { const p = new V3(), q = new THREE.Quaternion(), s = new V3(); m.decompose(p, q, s); return { p: [F4(p.x), F4(p.y), F4(-p.z)], q: [F4(-q.x), F4(-q.y), F4(q.z), F4(q.w)], s: s.toArray().map(F4) }; };
const b64 = a => { const u = new Uint8Array(a.buffer); let s = ''; for (let i = 0; i < u.length; i += 32768) s += String.fromCharCode(...u.subarray(i, i + 32768)); return btoa(s); };
// Коробки: всё неподвижное ниже 3,4 м крупнее прута; мелочь и настил пола тело не задевает.
function colliders() {
  const out = [], b = new THREE.Box3(); root.traverse(o => { if (!o.isMesh || o.userData.t !== undefined || !o.material.userData.bake || !/^(Box|Cylinder|Lathe)/.test(o.geometry.type) || o.userData.nc) return; for (let p = o; p; p = p.parent) if (p.userData.dyn) return;
    b.setFromObject(o); if (b.min.y > 3.4 || b.max.y < 0.12) return; o.geometry.computeBoundingBox(); const g = o.geometry.boundingBox, c = g.getCenter(new V3()), s = g.getSize(new V3()), t = PQ(o.matrixWorld.clone().multiply(new THREE.Matrix4().makeTranslation(c.x, c.y, c.z))), e = s.toArray().map((v, i) => F4(v * t.s[i])), k = [...e].sort((x, y) => x - y); if (k[2] < 0.3 || k[1] < 0.12) return; out.push({ p: t.p, q: t.q, s: e, wood: +['wood', 'timber'].includes(o.material.userData.key) }); });
  return out;
}
function dump(before) {
  root.updateMatrixWorld(true); const nodes = [], geos = [], mats = {}, banners = [], here = new Set(); root.traverse(o => here.add(o));
  const geo = (o, m) => { const g = o.geometry.index ? o.geometry.toNonIndexed() : o.geometry, p = g.attributes.position, n = g.attributes.normal, u = g.attributes.uv, rock = /^(hew|mortar)/.test(o.material.userData.key || ''), nm = new THREE.Matrix3().getNormalMatrix(m), V = [], I = [], seen = new Map(), a = new V3(), b = new V3();
    for (let i = 0; i < p.count; i++) { a.fromBufferAttribute(p, i).applyMatrix4(m); b.fromBufferAttribute(n, i).applyMatrix3(nm).normalize(); const v = [F4(a.x), F4(a.y), F4(-a.z), +b.x.toFixed(2), +b.y.toFixed(2), +(-b.z).toFixed(2), rock ? 0 : +u.getX(i).toFixed(3), rock ? 0 : +u.getY(i).toFixed(3)], k = v.join(); if (!seen.has(k)) { seen.set(k, V.length / 8); V.push(...v); } I.push(seen.get(k)); }
    for (let i = 0; i < I.length; i += 3) [I[i + 1], I[i + 2]] = [I[i + 2], I[i + 1]]; geos.push({ v: b64(new Float32Array(V)), i: b64(new Uint32Array(I)) }); return geos.length - 1; };
  const mat = m => { const d = m.userData, u = m.uniforms || {}, k = d.key || d.kind + Object.keys(mats).length; if (!d.id) { d.id = k; const c = d.kind ? (u.c ? u.c.value : { r: 1, g: 1, b: 1 }) : m.color; mats[k] = { n: k, kind: d.kind || (m.isMeshBasicMaterial ? 'glow' : 'lit'), c: [c.r, c.g, c.b].map(F4), rough: m.roughness ?? 1, metal: m.metalness ?? 0, tex: m.map ? m.map.userData.name.split('_')[0] : '', tile: m.map ? m.map.userData.tile : 1, oy: m.map ? m.map.userData.oy : 0, k: u.k ? u.k.value : 0, r: u.r ? u.r.value : 0, w: u.w ? F4(u.w.value) : 0 }; } return d.id; };
  const node = (n, parent, m, x) => nodes.push({ n, parent, ...PQ(m), meshes: [], flames: [], ...x }) - 1, I4 = () => new THREE.Matrix4(), one = node('Static', -1, I4());
  (function walk(o, at, inv) {
    const rel = I4().multiplyMatrices(inv, o.matrixWorld), d = o.userData;
    if (d.t !== undefined && o.isMesh) return;
    if (d.banner) { const t = PQ(o.matrixWorld); banners.push({ p: t.p, q: t.q, len: 3.6, kind: d.banner[0], phase: d.banner[1] }); return; }
    if (o === parts) return;
    if (o.isMesh && d.list) { nodes[at].flames = d.list.flatMap(f => [f[0], f[1], -f[2], f[3], f[4], f[5] || 1]); return; }
    if (d.dyn && !o.isMesh || (o.isMesh && o.material.userData.kind)) { at = node(o.name || (o.isMesh ? o.material.userData.kind : 'Node'), at, rel); inv = I4().copy(o.matrixWorld).invert(); rel.identity(); }
    if (o.isInstancedMesh) { at = node(o.name, 0, I4()); rel.identity(); }
    if (o.isMesh) nodes[at].meshes.push({ m: mat(o.material), g: geo(o, rel), n: o.name });
    o.children.forEach(c => walk(c, at, inv));
  })(root, one, I4());
  const A = parts.userData.list, flip = (a, n) => a.map((v, i) => F4(i % n === 2 ? -v : v));
  const out = { rig: { axle: P_('A5').y, wheel: 3.8, gear: 1.2, buckets: 30 }, nodes, geos, mats: Object.values(mats), banners, cols, bannerTex: Object.keys(BM).map(k => ({ n: k, png: BM[k].map.image.toDataURL('image/png').split(',')[1] })),
    rats: RATS.map(r => ({ from: oc(r[0], r[1], -0.62).map((v, i) => i ? -v : v), to: oc(r[0], r[2], -0.62).map((v, i) => i ? -v : v), phase: r[3] })),
    drop: before.filter(b => !here.has(b.o)).map(b => ({ t: b.t, p: PQ(b.m).p })), particles: { o: flip(A.o, 3), v: flip(A.v, 4), p: A.p.map(F4), c: A.c.map(F4) },
    lights: lights.map(o => ({ p: [F4(o.l.position.x), F4(o.l.position.y), F4(-o.l.position.z)], sun: +!!o.sun, to: o.pit || o.sun ? [o.l.target.position.x, o.l.target.position.y, -o.l.target.position.z] : [], c: [o.l.color.r, o.l.color.g, o.l.color.b].map(F4), i: o.i, d: o.l.distance || 100, fl: o.fl, angle: o.pit ? o.l.angle : 0 })) };
  const pre = document.createElement('pre'); pre.id = 'export'; pre.textContent = JSON.stringify(out); document.body.append(pre);
}
U = { t: { value: 0 }, q: { value: 0 }, hit: { value: -99 }, px: { value: 800 } };

return { set dumping(v) { DUMP = v; }, dump, clashes: () => CLASH, ITEMS, circles, materials, build, tick, render, off, tour, shake, sound: S, set time(v) { T = v; nextQuake = max(nextQuake, v + 20); }, get time() { return T; } };
})();
