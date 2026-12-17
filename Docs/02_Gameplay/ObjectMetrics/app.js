// Метрики объектов: сцена, карточка, таблица и анализ. Данные — data/*.js (экспорт из Unity), оценки — notes.js.
// Хеш: #<id> — фокус, #cmp=a,b,c — сравнение, #table, #report; добавки &colliders &levels &eyes &noghost &clean.
const $ = s => document.querySelector(s), D = window.METRICS, G = D.game, NOTES = window.NOTES;
const GROUPS = { figures: 'Персонажи', monsters: 'Враги', doors: 'Двери и проёмы', containers: 'Сундуки и контейнеры', altars: 'Порталы и алтари', mechanisms: 'Механизмы и ловушки',
  props: 'Обстановка', weapons: 'Оружие', consumables: 'Расходники', valuables: 'Ценности' };
const ROWS = [['valuables'], ['consumables'], ['weapons'], ['containers'], ['figures', 'monsters'], ['altars'], ['mechanisms'], ['props'], ['doors']]; // от зрителя вглубь
const COUNTER = 0.9, GAP = 1.1, SMALL_GAP = 0.3, FOV = 35, GAME_FOV = 75;
const VERDICT = { ok: 'в норме', check: 'проверить', fix: 'исправить' };
const byId = Object.fromEntries(D.objects.map(o => [o.id, o])), isSmall = o => o.group === 'consumables' || o.group === 'valuables';
const PLAYER = byId.player, BODY = PLAYER.colliders.find(c => c.kind === 'body'), BLOCK = PLAYER.colliders.find(c => c.kind === 'capsule');
// Висящее (маятник, факел на стене, летающая голова) остаётся на своей высоте, предметы лежат на прилавке, остальное стоит на полу.
const lift = o => isSmall(o) ? COUNTER : !o.cells && o.min[1] > 0.05 ? o.min[1] : 0;
const note = id => NOTES.objects[id] || {};
const num = (v, d = 2) => v.toFixed(d).replace('.', ','), len = m => m < 0.995 ? `${num(m * 100, m < 0.1 ? 1 : 0)} см` : `${num(m)} м`;
const el = (tag, props = {}, ...kids) => { const e = Object.assign(document.createElement(tag), props); e.append(...kids); return e; };
const mark = v => v ? `<span class="mark ${v}">${VERDICT[v]}</span>` : '';

// ---------- models ----------
const bytes = s => Uint8Array.from(atob(s), c => c.charCodeAt(0)).buffer;
const half = h => { const s = h & 0x8000 ? -1 : 1, e = h >> 10 & 31, f = h & 1023; return s * (e ? 2 ** (e - 15) * (1 + f / 1024) : 2 ** -14 * f / 1024); };
const textures = [], materials = [];
function material(i, tinted) {
  const key = i + (tinted ? 't' : ''), m = MODELS.materials[i];
  if (materials[key]) return materials[key];
  if (m.kind === 'glow') return materials[key] = new THREE.MeshBasicMaterial({ color: new THREE.Color(...m.c), transparent: true, opacity: 0.35, blending: THREE.AdditiveBlending, depthWrite: false });
  const r = new THREE.MeshStandardMaterial({ color: new THREE.Color(...m.c).convertSRGBToLinear(), roughness: 0.82, metalness: 0, vertexColors: tinted });
  if (m.kind === 'cut') Object.assign(r, { alphaTest: 0.5, side: THREE.DoubleSide });
  if (m.e.some(v => v > 0)) r.emissive.setRGB(...m.e).multiplyScalar(0.3);
  if (m.t >= 0) {
    const t = textures[m.t] ??= Object.assign(new THREE.TextureLoader().load(MODELS.textures[m.t], () => draw()), { wrapS: THREE.RepeatWrapping, wrapT: THREE.RepeatWrapping, encoding: THREE.sRGBEncoding, anisotropy: 4 });
    r.map = t;
  }
  return materials[key] = r;
}
// Unity is left-handed: z is mirrored, the winding turned round; then the object is turned to face the viewer.
function model(id) {
  const g = new THREE.Group();
  for (const p of MODELS[id]) {
    const geo = new THREE.BufferGeometry(), q = new Uint16Array(bytes(p.p)), d = new Int8Array(bytes(p.d)), pos = new Float32Array(p.n * 3), nor = new Float32Array(p.n * 3);
    for (let i = 0; i < p.n * 3; i++) {
      const a = i % 3, sign = a === 2 ? -1 : 1;
      pos[i] = sign * (p.lo[a] + (p.hi[a] - p.lo[a]) * q[i] / 65535); nor[i] = sign * d[i] / 127;
    }
    const idx = p.n > 65535 ? new Uint32Array(bytes(p.i)) : new Uint16Array(bytes(p.i));
    for (let i = 0; i < idx.length; i += 3) [idx[i], idx[i + 1]] = [idx[i + 1], idx[i]];
    geo.setAttribute('position', new THREE.BufferAttribute(pos, 3)); geo.setAttribute('normal', new THREE.BufferAttribute(nor, 3)); geo.setIndex(new THREE.BufferAttribute(idx, 1));
    if (p.u) geo.setAttribute('uv', new THREE.BufferAttribute(Float32Array.from(new Uint16Array(bytes(p.u)), half), 2));
    if (p.c) geo.setAttribute('color', new THREE.BufferAttribute(new Uint8Array(bytes(p.c)), 3, true));
    const mesh = new THREE.Mesh(geo, material(p.m, !!p.c)); mesh.castShadow = mesh.receiveShadow = MODELS.materials[p.m].kind !== 'glow'; g.add(mesh);
  }
  g.rotation.y = Math.PI;
  return g;
}

// ---------- scene ----------
const gl = $('#gl'), renderer = new THREE.WebGLRenderer({ canvas: gl, antialias: true, preserveDrawingBuffer: true });
renderer.outputEncoding = THREE.sRGBEncoding; renderer.shadowMap.enabled = true; renderer.shadowMap.type = THREE.PCFSoftShadowMap; renderer.setPixelRatio(Math.min(devicePixelRatio, 2));
const scene = new THREE.Scene(), camera = new THREE.PerspectiveCamera(FOV, 1, 0.02, 400); scene.background = new THREE.Color('#1a1816');
scene.add(new THREE.HemisphereLight('#dfe6ee', '#6b5f50', 0.85));
const sun = new THREE.DirectionalLight('#fff1d8', 1.25); sun.castShadow = true; sun.shadow.mapSize.set(2048, 2048); sun.shadow.bias = -0.0004; sun.shadow.normalBias = 0.01; scene.add(sun, sun.target);
// Пол: плита 1 м с делением по 25 см.
const tile = el('canvas', { width: 512, height: 512 }), pen = tile.getContext('2d');
pen.fillStyle = '#3d3832'; pen.fillRect(0, 0, 512, 512); pen.strokeStyle = '#474139'; pen.lineWidth = 2;
for (const k of [128, 256, 384]) { pen.strokeRect(k, -9, 0, 530); pen.strokeRect(-9, k, 530, 0); }
pen.strokeStyle = '#7d7161'; pen.lineWidth = 5; pen.strokeRect(0, 0, 512, 512);
const floor = new THREE.CanvasTexture(tile); Object.assign(floor, { wrapS: THREE.RepeatWrapping, wrapT: THREE.RepeatWrapping, anisotropy: 16, encoding: THREE.sRGBEncoding }); floor.repeat.set(200, 200);
const ground = new THREE.Mesh(new THREE.PlaneGeometry(200, 200), new THREE.MeshStandardMaterial({ map: floor, roughness: 1 })); ground.rotation.x = -Math.PI / 2; ground.receiveShadow = true; scene.add(ground);
scene.fog = new THREE.Fog('#1a1816', 40, 95);
const things = {}, stands = new THREE.Group(), marks = new THREE.Group(), ghost = model('player'), rows = []; scene.add(stands, marks, ghost);
for (const o of D.objects) {
  const g = model(o.id), [x, y, z] = o.min, [w, h, d] = o.size;
  g.position.set(x + w / 2, -y, -(z + d / 2)); // развёрнутая на 180° модель встаёт серединой в ноль, низом на пол
  things[o.id] = { o, root: new THREE.Group().add(g), w, h, d }; things[o.id].root.userData.id = o.id; scene.add(things[o.id].root);
}

// Ряды экспозиции: или все объекты по группам, или только отмеченные в одном ряду с игроком.
let picked = new Set(), comparing = false, focus = null;
function layout() {
  const lists = comparing ? [['player', ...[...picked].filter(id => id !== 'player')].map(id => byId[id])] : ROWS.map(groups => groups.flatMap(g => D.objects.filter(o => o.group === g)));
  stands.clear(); rows.length = 0; let z = 0;
  Object.values(things).forEach(t => t.root.visible = false);
  for (const list of lists) {
    const gaps = list.map(o => comparing ? 0.4 : isSmall(o) ? SMALL_GAP : GAP), width = list.reduce((s, o, i) => s + o.size[0] + gaps[i], 0), depth = Math.max(...list.map(o => o.size[2]), 0.5);
    let x = -width / 2; z -= depth / 2;
    list.forEach((o, i) => {
      const t = things[o.id]; x += o.size[0] / 2 + gaps[i] / 2;
      t.root.position.set(x, lift(o), z); t.root.visible = true; t.row = rows.length; x += o.size[0] / 2 + gaps[i] / 2;
    });
    const small = list.filter(isSmall);
    if (small.length) {
      const a = things[small[0].id].root.position.x - small[0].size[0] / 2 - 0.25, b = things[small[small.length - 1].id].root.position.x + small[small.length - 1].size[0] / 2 + 0.25;
      const top = new THREE.Mesh(new THREE.BoxGeometry(b - a, COUNTER, 0.6), new THREE.MeshStandardMaterial({ color: new THREE.Color('#5a4a3a').convertSRGBToLinear(), roughness: 1 })); top.position.set((a + b) / 2, COUNTER / 2 - 0.001, z); top.receiveShadow = top.castShadow = true;
      const lines = []; // сетка 10 см на прилавке
      for (let gx = Math.ceil(a * 10) / 10; gx <= b; gx += 0.1) lines.push(gx, COUNTER + 0.001, z - 0.3, gx, COUNTER + 0.001, z + 0.3);
      for (let gz = -0.3; gz <= 0.301; gz += 0.1) lines.push(a, COUNTER + 0.001, z + gz, b, COUNTER + 0.001, z + gz);
      const net = segments(lines, '#7a6a55'); net.userData.row = top.userData.row = rows.length; stands.add(top, net);
    }
    rows.push({ z, width }); z -= depth / 2 + 2.6;
  }
}
const segments = (points, color, over) => new THREE.LineSegments(new THREE.BufferGeometry().setAttribute('position', new THREE.Float32BufferAttribute(points, 3)), new THREE.LineBasicMaterial({ color, depthTest: !over, transparent: true }));

// ---------- focus ----------
const show = { ghost: true, size: true, levels: false, colliders: false, eyes: false, tape: false, names: true };
const cam = { target: new THREE.Vector3(), yaw: 0.35, pitch: 0.2, dist: 30 }, labels = []; let tween = null, tape = [];
const label = (text, pos, cls = '') => { const s = el('span', { textContent: text, className: cls }); $('#labels').append(s); labels.push({ s, pos }); };
const boxOf = t => { const p = t.root.position; return { lo: new THREE.Vector3(p.x - t.w / 2, p.y, p.z - t.d / 2), hi: new THREE.Vector3(p.x + t.w / 2, p.y + t.h, p.z + t.d / 2) }; };
function rebuild() {
  marks.clear(); labels.length = 0; $('#labels').replaceChildren();
  const t = focus && things[focus], seen = t ? t.row : -1;
  for (const k of Object.values(things)) k.root.visible = k.root.visible && k.row !== undefined && (comparing ? k.o.id === 'player' || picked.has(k.o.id) : true);
  for (const k of Object.values(things)) if (!comparing || k.o.id === 'player' || picked.has(k.o.id)) k.root.visible = seen < 0 || k.row >= seen; // ряды перед объектом не загораживают его
  stands.children.forEach(s => s.visible = seen < 0 || s.userData.row >= seen);
  ghost.visible = !!t && show.ghost && !show.eyes && focus !== 'player' && !comparing;
  if (t) {
    const { lo, hi } = boxOf(t), small = isSmall(t.o);
    ghost.position.set(small ? (lo.x + hi.x) / 2 : lo.x - 0.5, 0, small ? lo.z - 0.55 : (lo.z + hi.z) / 2);
    if (show.size) dimensions(lo, hi);
    if (show.levels) levels(lo, hi);
    if (show.colliders) { colliders(t.o, t.root.position); if (ghost.visible && !small) colliders(PLAYER, ghost.position, true); }
  }
  if (show.names) for (const k of Object.values(things)) if (k.root.visible && k.o.id !== focus && (!t || k.row === seen)) { const b = boxOf(k); label(k.o.title, new THREE.Vector3((b.lo.x + b.hi.x) / 2, b.hi.y + (isSmall(k.o) ? 0.05 : 0.14), (b.lo.z + b.hi.z) / 2), 'name'); }
  drawTape(); draw();
}
function dimensions(lo, hi) {
  const s = hi.clone().sub(lo), k = Math.max(s.x, s.y, s.z) * 0.05, e = Math.min(k, 0.12), P = [];
  const line = (a, b, tick) => { P.push(...a.toArray(), ...b.toArray()); for (const p of [a, b]) P.push(...p.clone().sub(tick).toArray(), ...p.clone().add(tick).toArray()); };
  const v = (x, y, z) => new THREE.Vector3(x, y, z), y0 = lo.y + 0.004, z1 = hi.z + e * 1.6, x1 = hi.x + e * 1.6;
  line(v(lo.x, y0, z1), v(hi.x, y0, z1), v(0, 0, e * 0.6)); label(len(s.x), v((lo.x + hi.x) / 2, y0, z1));
  line(v(x1, y0, lo.z), v(x1, y0, hi.z), v(e * 0.6, 0, 0)); label(len(s.z), v(x1, y0, (lo.z + hi.z) / 2));
  line(v(x1, lo.y, hi.z), v(x1, hi.y, hi.z), v(e * 0.6, 0, 0)); label(len(s.y), v(x1, (lo.y + hi.y) / 2, hi.z));
  marks.add(segments(P, '#ffce73', true));
  const box = new THREE.Box3Helper(new THREE.Box3(lo, hi), '#7d6a45'); box.material.transparent = true; box.material.opacity = 0.5; marks.add(box);
}
const LEVELS = () => [['шаг', BODY.step], ['прыжок', G.jump], ['глаза сидя', G.crouchEye], ['рост сидя', G.crouch], ['глаза', G.eye], ['капсула', G.stand]];
function levels(lo, hi) {
  const a = lo.x - 1.0, b = hi.x + 0.35, z = lo.z - 0.02, P = [];
  for (const [name, y] of LEVELS()) { P.push(a, y, z, b, y, z); label(`${name} ${num(y)}`, new THREE.Vector3(b + 0.05, y, z), 'level'); }
  marks.add(segments(P, '#6cc6dc'));
}
function colliders(o, at, isGhost) {
  const color = c => c.trigger ? '#63d08a' : c.kind === 'body' ? '#6cc6dc' : c.kind === 'capsule' ? '#b58cff' : '#ff8d5c', off = isGhost ? [0, 0, 0] : [o.min[0] + o.size[0] / 2, o.min[1], o.min[2] + o.size[2] / 2];
  for (const c of o.colliders || []) {
    const P = []; let geo;
    if (c.kind === 'box' || c.kind === 'mesh') geo = new THREE.EdgesGeometry(new THREE.BoxGeometry(...c.s));
    else {
      const half = c.kind === 'sphere' ? 0 : Math.max(c.h / 2 - c.r, 0), n = 32, pt = (i, f) => { const t = i / n * Math.PI * 2; return f(Math.cos(t) * c.r, Math.sin(t) * c.r); };
      const ring = f => { for (let i = 0; i < n; i++) P.push(...pt(i, f), ...pt(i + 1, f)); };
      ring((u, w) => [u, half, w]); ring((u, w) => [u, -half, w]); ring((u, w) => [u, w + Math.sign(w) * half, 0]); ring((u, w) => [0, w + Math.sign(w) * half, u]);
      geo = new THREE.BufferGeometry().setAttribute('position', new THREE.Float32BufferAttribute(P, 3));
      if (c.axis === 0) geo.rotateZ(Math.PI / 2); if (c.axis === 2) geo.rotateX(Math.PI / 2);
    }
    const m = new THREE.LineSegments(geo, new THREE.LineBasicMaterial({ color: color(c), depthTest: false, transparent: true })), g = new THREE.Group();
    if (c.kind !== 'mesh' && c.kind !== 'body') m.quaternion.set(-c.q[0], -c.q[1], c.q[2], c.q[3]);
    m.position.set(c.c[0] - off[0], c.c[1] - off[1], -(c.c[2] - off[2])); g.rotation.y = Math.PI; g.position.copy(at); g.add(m); marks.add(g);
  }
}
// Наименьшее расстояние, с которого все коробки попадают в кадр.
function fit(boxes, { target, yaw, pitch }, aspect) {
  const tan = Math.tan(FOV / 2 * Math.PI / 180) * 0.88, back = new THREE.Vector3(Math.sin(yaw) * Math.cos(pitch), Math.sin(pitch), Math.cos(yaw) * Math.cos(pitch)), right = new THREE.Vector3(Math.cos(yaw), 0, -Math.sin(yaw)), up = back.clone().cross(right);
  let dist = 0.2;
  for (const { lo, hi } of boxes) for (let i = 0; i < 8; i++) { const p = new THREE.Vector3(i & 1 ? lo.x : hi.x, i & 2 ? lo.y : hi.y, i & 4 ? lo.z : hi.z).sub(target); dist = Math.max(dist, p.dot(back) + Math.max(Math.abs(p.dot(right)) / aspect, Math.abs(p.dot(up))) / tan); }
  return dist;
}
function view(instant) {
  const aspect = gl.clientWidth / Math.max(gl.clientHeight, 1), to = { yaw: 0.38, pitch: 0.16 }; let lo, hi, all;
  camera.fov = show.eyes && focus ? GAME_FOV : FOV;
  if (show.eyes && focus) { // глаза игрока в 2 м от передней грани объекта, взгляд в его середину
    const b = boxOf(things[focus]), eye = new THREE.Vector3((b.lo.x + b.hi.x) / 2, G.eye, b.hi.z + 2), mid = b.lo.clone().add(b.hi).multiplyScalar(0.5), d = eye.clone().sub(mid);
    if (mid.y > G.eye) { mid.y = G.eye; d.y = 0; }
    Object.assign(to, { target: mid, dist: d.length(), yaw: 0, pitch: Math.asin(d.y / d.length()) });
  } else {
    if (focus) { ({ lo, hi } = boxOf(things[focus])); if (ghost.visible && !isSmall(byId[focus])) { lo.x -= 0.85; hi.y = Math.max(hi.y, lo.y + PLAYER.size[1]); } }
    else { all = Object.values(things).filter(t => t.root.visible).map(boxOf); lo = all[0].lo.clone(); hi = all[0].hi.clone(); all.forEach(b => { lo.min(b.lo); hi.max(b.hi); }); to.pitch = comparing ? 0.12 : 0.5; to.yaw = comparing ? 0.1 : 0.3; }
    if (focus && show.levels) { hi.x += 0.9; hi.y = Math.max(hi.y, G.stand); lo.y = 0; }
    to.target = lo.clone().add(hi).multiplyScalar(0.5); to.dist = fit(all || [{ lo, hi }], to, aspect) * (focus ? 1.12 : 1);
  }
  tween = instant ? null : { from: { target: cam.target.clone(), yaw: cam.yaw, pitch: cam.pitch, dist: cam.dist }, to, t0: performance.now() };
  if (instant) { cam.target.copy(to.target); Object.assign(cam, { yaw: to.yaw, pitch: to.pitch, dist: to.dist }); }
  draw();
}
function select(id, instant) {
  focus = id; if (!id) show.eyes = false;
  rebuild(); card(); sync(); view(instant);
  document.querySelectorAll('#list div').forEach(d => { d.classList.toggle('on', d.dataset.id === id); if (d.dataset.id === id) d.scrollIntoView({ block: 'nearest' }); });
}
function compare(on, instant) { comparing = on && picked.size > 0; layout(); select(null, instant); }

// ---------- drawing ----------
let queued = false, dirty = true;
const draw = () => { dirty = true; if (!queued) { queued = true; requestAnimationFrame(frame); } };
function frame(now) {
  queued = false;
  if (tween) {
    const k = Math.min((now - tween.t0) / 550, 1), s = k * k * (3 - 2 * k), { from, to } = tween;
    cam.target.lerpVectors(from.target, to.target, s); for (const p of ['yaw', 'pitch']) cam[p] = from[p] + (to[p] - from[p]) * s; cam.dist = from.dist * (to.dist / from.dist) ** s;
    if (k >= 1) tween = null;
  }
  const w = gl.clientWidth, h = gl.clientHeight;
  if (!w || !h) return;
  const ratio = renderer.getPixelRatio(); if (gl.width !== Math.floor(w * ratio) || gl.height !== Math.floor(h * ratio)) renderer.setSize(w, h, false);
  camera.aspect = w / h; camera.near = Math.max(cam.dist / 200, 0.01); camera.far = cam.dist + 200; scene.fog.near = cam.dist + 25; scene.fog.far = cam.dist + 75; camera.updateProjectionMatrix();
  camera.position.set(Math.sin(cam.yaw) * Math.cos(cam.pitch), Math.sin(cam.pitch), Math.cos(cam.yaw) * Math.cos(cam.pitch)).multiplyScalar(cam.dist).add(cam.target);
  camera.position.y = Math.max(camera.position.y, 0.05); camera.lookAt(cam.target); camera.updateMatrixWorld();
  const r = Math.min(Math.max(cam.dist * 0.8, 1.5), 40), c = sun.shadow.camera; Object.assign(c, { left: -r, right: r, top: r, bottom: -r, near: 0.1, far: 120 }); c.updateProjectionMatrix();
  sun.target.position.copy(cam.target); sun.position.copy(cam.target).add(new THREE.Vector3(-22, 45, 28)); sun.target.updateMatrixWorld();
  renderer.render(scene, camera);
  const seen = [];
  for (const { s, pos } of labels) {
    const p = pos.clone().project(camera), x = (p.x + 1) / 2 * w, y = (1 - p.y) / 2 * h, isName = s.className === 'name', clash = isName && seen.some(q => Math.abs(q[0] - x) < q[2] + s.textContent.length * 3.6 + 10 && Math.abs(q[1] - y) < 18);
    s.hidden = p.z > 1 || x < 0 || x > w || y < 40 || y > h || clash; if (!s.hidden) { seen.push([x, y, s.textContent.length * 3.6]); s.style.left = x + 'px'; s.style.top = y + 'px'; }
  }
  if (tween) draw();
}

// ---------- tape ----------
function drawTape() {
  if (!tape.length) return;
  const P = []; for (const p of tape) for (const a of ['x', 'y', 'z']) { const q = p.clone(), r = p.clone(), k = cam.dist * 0.006; q[a] -= k; r[a] += k; P.push(...q.toArray(), ...r.toArray()); }
  if (tape[1]) { const [a, b] = tape; P.push(...a.toArray(), ...b.toArray()); label(`${len(a.distanceTo(b))} · по высоте ${len(Math.abs(a.y - b.y))}`, a.clone().add(b).multiplyScalar(0.5), 'tape'); }
  marks.add(segments(P, '#ff9a66', true));
}
function pick(e) {
  const r = gl.getBoundingClientRect(), ray = new THREE.Raycaster(); ray.setFromCamera(new THREE.Vector2((e.clientX - r.left) / r.width * 2 - 1, 1 - (e.clientY - r.top) / r.height * 2), camera);
  return ray.intersectObjects([...Object.values(things).filter(t => t.root.visible).map(t => t.root), ...(ghost.visible ? [ghost] : []), ...stands.children.filter(s => s.isMesh && s.visible), ground], true)[0];
}
function click(e) {
  const hit = pick(e); if (!hit) return;
  if (show.tape) { if (tape.length > 1) tape = []; tape.push(hit.point); return rebuild(); }
  let n = hit.object; while (n && !n.userData.id) n = n.parent;
  if (n) select(n.userData.id);
}

// ---------- panels ----------
function facts(o) {
  const [w, h, d] = o.size, R = [], add = (k, v) => R.push([k, v]), solid = (o.colliders || []).filter(c => !c.trigger), body = solid.find(c => c.kind === 'body'), block = solid.find(c => c.kind === 'capsule');
  if (o.id === 'player') {
    add('капсула', `⌀ ${num(BODY.r * 2)} × ${num(BODY.h)} м`); add('глаза стоя / сидя', `${num(G.eye)} / ${num(G.crouchEye)} м`); add('рост сидя', `${num(G.crouch)} м`);
    add('прыжок', `${num(G.jump)} м, ${num(G.airTime)} с`); add('шаг без прыжка', `${num(BODY.step)} м`); add('бег', `${num(G.run)} м/с`); add('дотягивается', `${num(G.interact)} м от глаз`);
    add('между бойцами', `${num(BODY.r + BLOCK.r)} м`); return R;
  }
  if (o.group === 'weapons' || isSmall(o)) { const l = Math.max(w, h, d); add(o.group === 'weapons' ? 'длина' : 'наибольший размер', len(l)); add('доля роста игрока', `${num(l / PLAYER.size[1] * 100, 0)} %`); }
  else add('к росту игрока', `${num(h / PLAYER.size[1] * 100, 0)} %`);
  if (lift(o) && !isSmall(o)) add('низ над полом', len(lift(o)));
  if (!o.cells && o.min[1] < -0.05) add('ниже пола', len(-o.min[1]));
  if (o.tip) add('кончик в ударе', `до ${num(o.tip)} м`);
  if (o.reach) add('Reach (дистанция ИИ)', `${num(o.reach)} м`);
  if (o.cells) add('клетки инвентаря', `${o.cells[0]} × ${o.cells[1]}`);
  if (body) { add('капсула', `⌀ ${num(body.r * 2)} × ${num(body.h)} м`); if (block) add('подпускает игрока на', `${num(BODY.r + block.r)} м`); add('запас в двери', `${len(G.doorWidth - body.r * 2)} / ${len(Math.max(G.doorHeight - body.h, 0))}`); }
  else if (['containers', 'props', 'altars', 'mechanisms'].includes(o.group) && solid.length && o.min[1] > -0.1) {
    add('запрыгнуть', h <= BODY.step ? 'перешагивает' : h <= G.jump ? 'можно' : 'нельзя'); add('укрывает', h >= G.stand ? 'стоя' : h >= G.crouch ? 'сидя' : 'нет');
  }
  if (o.id === 'door' || o.id === 'doorway') { add('проём', `${num(G.doorWidth)} × ${num(G.doorHeight)} м`); add('зазор капсулы', `${len((G.doorWidth - BODY.r * 2) / 2)} с каждой стороны`); add('над головой', len(G.doorHeight - PLAYER.size[1])); }
  const mesh = solid.length; if (o.group !== 'weapons' && !isSmall(o)) add('коллайдер', mesh ? `${mesh} шт.` : 'нет');
  return R;
}
function card() {
  const o = byId[focus], c = $('#card');
  if (!o) { c.innerHTML = `<h2>${comparing ? 'Сравнение' : 'Экспозиция'}</h2><p>Выберите объект в списке слева или щёлкните по нему в сцене: камера перейдёт к нему, рядом встанет игрок.</p>
    <p>Галочками в списке отмечаются объекты, которые нужно поставить рядом, — кнопка «Сравнить отмеченные».</p><dl>${facts(PLAYER).map(([k, v]) => `<dt>${k}</dt><dd>${v}</dd>`).join('')}</dl>`; return; }
  const n = note(o.id);
  c.innerHTML = `<h2>${o.title}</h2><div class="path">${o.prefab}</div><div class="size">${['ширина', 'высота', 'глубина'].map((t, i) => `<div><b>${len(o.size[i])}</b><span>${t}</span></div>`).join('')}</div>
    <dl>${facts(o).map(([k, v]) => `<dt>${k}</dt><dd>${v}</dd>`).join('')}${n.ref ? `<dt>ориентир</dt><dd>${n.ref}</dd>` : ''}</dl>${n.v ? `<div class="note">${mark(n.v)} ${n.text || ''}</div>` : ''}`;
}
function list() {
  for (const [g, title] of Object.entries(GROUPS)) {
    $('#list').append(el('h3', { textContent: title }));
    for (const o of D.objects.filter(o => o.group === g)) {
      const box = el('input', { type: 'checkbox', title: 'Отметить для сравнения', checked: picked.has(o.id) }), n = note(o.id), row = el('div', { onclick: () => select(o.id) }, box, o.title); row.dataset.id = o.id;
      box.onclick = e => { e.stopPropagation(); box.checked ? picked.add(o.id) : picked.delete(o.id); buttons(); if (comparing) compare(true); };
      if (n.v) row.append(el('i', { className: n.v, title: VERDICT[n.v] })); $('#list').append(row);
    }
  }
}
function table() {
  let html = '<table><thead><tr><th>Объект</th><th>Ш × В × Г, м</th><th>Ориентир</th><th>Оценка</th><th>Комментарий</th></tr></thead><tbody>';
  for (const [g, title] of Object.entries(GROUPS)) html += `<tr class="group"><td colspan="5">${title}</td></tr>` + D.objects.filter(o => o.group === g).map(o => { const n = note(o.id), d = Math.max(...o.size) < 0.6 ? 3 : 2;
    return `<tr><td><a data-go="${o.id}">${o.title}</a></td><td class="num">${o.size.map(v => num(v, d)).join(' × ')}</td><td>${n.ref || ''}</td><td>${mark(n.v)}</td><td>${n.text || ''}</td></tr>`; }).join('');
  $('#table').innerHTML = html + '</tbody></table>';
}
function report() {
  const R = NOTES.report;
  $('#report').innerHTML = `<h2>Метрики игрока</h2><p>${R.intro}</p><table><tbody>${R.player(G, BODY, BLOCK, PLAYER, num).map(([k, v, t]) => `<tr><td>${k}</td><td class="num">${v}</td><td>${t}</td></tr>`).join('')}</tbody></table>
    <h2>Что исправить и проверить</h2>${R.findings.map(f => `<div class="find"><div>${mark(f.v)}</div><div><b>${f.title}</b><p>${f.text} ${(f.ids || []).map(id => `<a data-go="${id}">${byId[id].title}</a>`).join(' · ')}</p></div></div>`).join('')}
    <h2>Как читать оценки</h2><p>${R.method}</p>`;
}
const buttons = () => { for (const k of ['ghost', 'size', 'levels', 'colliders', 'eyes', 'tape']) $('#t-' + k).classList.toggle('on', show[k]); $('#t-compare').textContent = `Сравнить отмеченные${picked.size ? ` (${picked.size})` : ''}`; $('#t-compare').classList.toggle('on', comparing);
  $('#t-all').classList.toggle('on', !focus && !comparing); gl.classList.toggle('tape', show.tape);
  $('#hint').textContent = show.tape ? 'Рулетка: щёлкните две точки' : show.eyes ? `Взгляд игрока: глаза ${num(G.eye)} м, 2 м до объекта, угол обзора ${GAME_FOV}°` : 'ЛКМ — вращение, ПКМ — сдвиг, колесо — масштаб, ← → — соседний объект · клетка пола 1 м, прилавка 10 см'; };
const tab = name => { for (const t of ['scene', 'table', 'report']) { $('#' + t).hidden = t !== name; document.querySelector(`[data-tab=${t}]`).classList.toggle('on', t === name); } if (name === 'scene') draw(); };
function sync() { buttons(); const hash = comparing ? 'cmp=' + [...picked].join(',') : focus || ''; own = '#' + hash; if (location.hash.split('&')[0] !== own) location.hash = hash; }
let own = null;
function route(instant) {
  const [main, ...flags] = decodeURIComponent(location.hash.slice(1)).split('&');
  for (const f of flags) if (f === 'noghost') show.ghost = false; else if (f === 'clean') show.names = show.size = false; else if (f in show) show[f] = true;
  if (main === 'table' || main === 'report') return tab(main), compare(false, true), void (location.hash = main);
  tab('scene');
  if (main.startsWith('cmp=')) { picked = new Set(main.slice(4).split(',').filter(id => byId[id])); document.querySelectorAll('#list div').forEach(d => d.querySelector('input').checked = picked.has(d.dataset.id)); return compare(true, instant); }
  if (comparing) { comparing = false; } layout(); select(byId[main] ? main : null, instant);
}

// ---------- input ----------
let drag = null;
gl.onpointerdown = e => { gl.setPointerCapture(e.pointerId); drag = { x: e.clientX, y: e.clientY, pan: e.button !== 0 || e.shiftKey, moved: 0, button: e.button }; tween = null; };
gl.onpointermove = e => {
  if (!drag) return;
  const dx = e.clientX - drag.x, dy = e.clientY - drag.y; drag.x = e.clientX; drag.y = e.clientY; drag.moved += Math.abs(dx) + Math.abs(dy);
  if (drag.pan) { const k = cam.dist * 2 * Math.tan(camera.fov / 2 * Math.PI / 180) / gl.clientHeight, m = camera.matrixWorld.elements; cam.target.add(new THREE.Vector3(m[0], m[1], m[2]).multiplyScalar(-dx * k)).add(new THREE.Vector3(m[4], m[5], m[6]).multiplyScalar(dy * k)); }
  else { cam.yaw -= dx * 0.006; cam.pitch = Math.min(Math.max(cam.pitch + dy * 0.006, -0.35), 1.5); }
  draw();
};
gl.onpointerup = e => { if (drag && drag.moved < 5 && drag.button === 0) click(e); drag = null; };
gl.oncontextmenu = e => e.preventDefault();
gl.addEventListener('wheel', e => { e.preventDefault(); tween = null; cam.dist = Math.min(Math.max(cam.dist * Math.exp(e.deltaY * 0.0012), 0.12), 150); draw(); }, { passive: false });
addEventListener('keydown', e => {
  const step = { ArrowRight: 1, ArrowLeft: -1 }[e.key]; if (!step || $('#scene').hidden) return;
  const order = comparing ? ['player', ...[...picked].filter(id => id !== 'player')] : ROWS.slice().reverse().flat().flatMap(g => D.objects.filter(o => o.group === g)).map(o => o.id);
  e.preventDefault(); select(order[(Math.max(order.indexOf(focus), focus ? 0 : -1) + step + order.length) % order.length]);
});
addEventListener('resize', draw); addEventListener('hashchange', () => location.hash !== own && !['#table', '#report'].includes(own = location.hash) ? route() : null);
document.addEventListener('click', e => { const t = e.target.dataset; if (t.tab) { tab(t.tab); if (t.tab !== 'scene') { own = '#' + t.tab; location.hash = t.tab; } else sync(); } if (t.go) { tab('scene'); if (comparing) { comparing = false; layout(); } select(t.go); } });
for (const k of ['ghost', 'size', 'levels', 'colliders']) $('#t-' + k).onclick = () => { show[k] = !show[k]; rebuild(); buttons(); if (k === 'levels' || k === 'ghost') view(); };
$('#t-tape').onclick = () => { show.tape = !show.tape; tape = []; rebuild(); buttons(); };
$('#t-eyes').onclick = () => { if (!focus) return; show.eyes = !show.eyes; rebuild(); buttons(); view(); };
$('#t-all').onclick = () => compare(false); $('#t-compare').onclick = () => compare(!comparing);

$('#date').textContent = `Размеры сняты с префабов ${D.date.split('-').reverse().join('.')}`;
list(); table(); report(); route(true); addEventListener('load', () => view(true));
