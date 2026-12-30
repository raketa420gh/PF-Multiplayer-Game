'use strict';
// Catalogue of CC0 clips retargeted onto our skeleton. Data: data/*.js. Decisions: picks.json {id: 'yes' | 'no'} through the wiki server.
const $ = s => document.querySelector(s), el = (t, p = {}, ...c) => { const e = Object.assign(document.createElement(t), p); e.append(...c); return e; };
const CATS = { idle: 'Покой', move: 'Передвижение', one: 'Удары одной рукой', two: 'Двуручные и древковые', claw: 'Без оружия', shield: 'Щит и блок', range: 'Лук и арбалет', magic: 'Магия', hit: 'Получает удар', death: 'Смерть', rise: 'Пробуждение', taunt: 'Угроза' };
const SRC = {
  KK: ['KayKit Character Animations 1.1', 'https://kaylousberg.itch.io/kaykit-character-animations'], OUT: ['Skeleton Outlaw', 'https://opengameart.org/content/skeleton-outlaw-3d-character'],
  M2M: ['Mesh2Motion', 'https://github.com/Mesh2Motion/mesh2motion-app'], UAL1: ['Universal Animation Library', 'https://quaternius.com/packs/universalanimationlibrary.html'], UAL2: ['Universal Animation Library 2', 'https://quaternius.com/packs/universalanimationlibrary2.html'] };
const ALL = ['idle', 'move', 'hit', 'death', 'rise', 'taunt'];
const MOBS = { sword: ['Мечник', c => c.cat === 'one' || (c.cat === 'shield' && c.w === 's')], warrior: ['Щитовой', c => c.cat === 'one' || c.cat === 'shield'], archer: ['Лучник', c => c.cat === 'range' && c.w === 'bow'],
  xbow: ['Арбалетчик', c => c.cat === 'range' && c.w === 'xbow'], mage: ['Маг', c => c.cat === 'magic'], heavy: ['Тяжёлый / новый моб', c => c.cat === 'two' || c.cat === 'claw' || c.id.startsWith('kkl-')] };
const FITS = { sword: ['', 's'], warrior: ['', 's', 'ss'], archer: ['', 'bow'], xbow: ['', 'xbow'], mage: ['', 'staff'], heavy: ['', '2h', 'spear'] };
const FILE = 'Tasks/SkeletonAnimations/picks.json', KEY = 'skeleton-anim-picks', served = location.protocol.startsWith('http');
const F = { cat: 'all', mob: 'all', stat: 'active', src: 'all', weapons: true, pair: false }, args = new URLSearchParams(location.hash.slice(1).replace(/^([\w-]+)$/, 'id=$1')), freeze = args.has('t') ? +args.get('t') : null;
if (CATS[args.get('cat')]) F.cat = args.get('cat');
let picks = {};

// ---------- 3D ----------
const bin = s => Uint8Array.from(atob(s), c => c.charCodeAt(0)).buffer, SK = window.SKELETON;
const body = k => { const g = new THREE.BufferGeometry(), B = (n, a) => g.setAttribute(n, a);
  B('position', new THREE.BufferAttribute(new Float32Array(bin(k.pos)), 3)); B('normal', new THREE.BufferAttribute(new Int8Array(bin(k.nor)), 3, true)); if (k.uv) B('uv', new THREE.BufferAttribute(new Float32Array(bin(k.uv)), 2));
  B('skinIndex', new THREE.BufferAttribute(new Uint8Array(bin(k.si)), 4)); B('skinWeight', new THREE.BufferAttribute(new Uint8Array(bin(k.sw)), 4, true)); g.setIndex(new THREE.BufferAttribute(new Uint32Array(bin(k.idx)), 1)); return g; };
const geo = body(SK), RIG = {}, origs = {}, orig = id => origs[id] || (origs[id] = (c => ({ ...c, q: new Int16Array(bin(c.q)), p: new Float32Array(bin(c.p)) }))(window.ORIG[id]));
const clips = {}, clip = id => clips[id] || (clips[id] = (c => ({ ...c, q: new Int16Array(bin(c.q)), p: new Float32Array(bin(c.p)) }))(window.CLIPS[id]));

function weapon(kind) {
  const steel = new THREE.MeshStandardMaterial({ color: 0x9aa0a6, roughness: .45, metalness: .5 }), wood = new THREE.MeshStandardMaterial({ color: 0x6b4a2c, roughness: .8 });
  const g = new THREE.Group(), add = (geom, m, x = 0, y = 0, z = 0) => { const o = new THREE.Mesh(geom, m); o.position.set(x, y, z); g.add(o); return o; }, B = (x, y, z) => new THREE.BoxGeometry(x, y, z), C = (r, h) => new THREE.CylinderGeometry(r, r, h, 10);
  // every weapon points along +Z of the hand: the thumb side of a T-posed fist
  if (kind === 'sword' || kind === 'great') { const L = kind === 'great' ? .72 : .44, h = kind === 'great' ? .2 : .09; add(B(.006, .024, L), steel, 0, 0, .04 + L / 2); add(B(.012, .1, .012), steel, 0, 0, .04); add(C(.009, h), wood, 0, 0, .04 - h / 2).rotation.x = Math.PI / 2; }
  if (kind === 'staff' || kind === 'spear') { const L = kind === 'spear' ? 1 : .85, z = kind === 'spear' ? .12 : .15; add(C(.009, L), wood, 0, 0, z).rotation.x = Math.PI / 2; kind === 'spear' ? add(new THREE.ConeGeometry(.018, .1, 6), steel, 0, 0, z + L / 2 + .04).rotation.x = Math.PI / 2 : add(new THREE.SphereGeometry(.03, 12, 8), new THREE.MeshStandardMaterial({ color: 0x7d5fc0, emissive: 0x2c1a55 }), 0, 0, z + L / 2); }
  if (kind === 'shield') { const d = add(new THREE.CylinderGeometry(.17, .17, .014, 28), wood, 0, .045, 0); d.scale.set(1, 1, 1); add(new THREE.TorusGeometry(.17, .008, 6, 32), steel, 0, .045, 0).rotation.x = Math.PI / 2; add(new THREE.SphereGeometry(.035, 14, 8), steel, 0, .05, 0); }
  if (kind === 'bow') { const a = add(new THREE.TorusGeometry(.36, .008, 6, 28, 1.75), wood); a.rotation.set(Math.PI / 2, 0, 0); const w = new THREE.Group(); g.remove(a); a.rotation.set(0, 0, -1.75 / 2); a.position.set(-.36, 0, 0); w.add(a); const s = new THREE.Mesh(C(.002, .553), steel); s.position.x = -.129; w.add(s); w.rotation.x = Math.PI / 2; g.add(w); }
  if (kind === 'xbow') { add(B(.025, .5, .03), wood, 0, .12, 0); const b = add(B(.36, .014, .014), steel, 0, .33, .01); b.name = 'limb'; }
  return g;
}
const HANDS = { s: ['sword'], ss: ['sword', 'shield'], '2h': ['great'], dd: ['sword', 'sword'], bow: [null, 'bow'], xbow: ['xbow'], staff: ['staff'], spear: ['spear'] };

function stage(canvas, alpha) {
  const r = new THREE.WebGLRenderer({ canvas, antialias: true, alpha }), scene = new THREE.Scene(), cam = new THREE.PerspectiveCamera(28, 1, .05, 20);
  r.setPixelRatio(Math.min(devicePixelRatio, 1.5)); r.outputEncoding = THREE.sRGBEncoding; r.setClearColor(0x1a1815, 1);
  scene.add(new THREE.HemisphereLight(0xdfe6ee, 0x4a3f33, .95)); const sun = new THREE.DirectionalLight(0xfff0d8, .95); sun.position.set(1.5, 3, 2.5); scene.add(sun);
  const grid = new THREE.GridHelper(4, 16, 0x4a4136, 0x2b2621); scene.add(grid);
  const map = new THREE.TextureLoader().load(SK.tex); map.encoding = THREE.sRGBEncoding; map.flipY = true;
  const V = a => new THREE.Vector3(...a), rig = (k, g, mat) => { const bones = k.bones.map(n => { const b = new THREE.Bone(); b.name = n; return b; }), root = new THREE.Group(), all = new THREE.Group();
    bones.forEach((b, i) => { const p = k.parent[i]; b.position.copy(V(k.rest[i])); if (p >= 0) { b.position.sub(V(k.rest[p])); bones[p].add(b); } else root.add(b); });
  const inv = k.rest.map(p => new THREE.Matrix4().makeTranslation(-p[0], -p[1], -p[2])), mesh = new THREE.SkinnedMesh(g, mat);
  mesh.frustumCulled = false; all.add(root, mesh); root.scale.setScalar(k.scale || 1); mesh.bindMode = 'detached'; mesh.bind(new THREE.Skeleton(bones, inv), new THREE.Matrix4()); scene.add(all); return { bones, root: all }; };
  const ours = rig(SK, geo, new THREE.MeshStandardMaterial({ map, roughness: .85, skinning: true })), bones = ours.bones, natives = {};
  const armer = (hands, seats, scale, turn) => { const props = [{}, {}]; return (side, kind) => { for (const k in props[side]) props[side][k].visible = false; if (!kind) return; let g = props[side][kind];
    if (!g) { g = props[side][kind] = weapon(kind); g.position.set(...seats[side]).divideScalar(scale); g.scale.setScalar(1 / scale); if (turn && kind === 'bow') g.rotation.x = -Math.PI / 2; hands[side].add(g); } g.visible = true; }; };
  const arm = armer(['Right_Hand', 'Left_Hand'].map(n => bones[SK.bones.indexOf(n)]), [[-.054, -.024, 0], [.054, -.024, 0]], 1);
  const q1 = new THREE.Quaternion(), q2 = new THREE.Quaternion(), hips = new THREE.Vector3(), root = bones.findIndex((b, i) => SK.parent[i] < 0);
  const pose = (c, u) => { // u = 0..1 of the clip
    const d = clip(c.id), f = Math.min(u, 1) * (d.n - 1), i = Math.min(Math.floor(f), d.n - 1), j = Math.min(i + 1, d.n - 1), k = f - i, n = d.an.length, S = 1 / 32767;
    bones.forEach(b => b.quaternion.identity()); for (const b in d.st) bones[b].quaternion.fromArray(d.st[b]);
    d.an.forEach((b, x) => { const a = (i * n + x) * 4, e = (j * n + x) * 4; q1.set(d.q[a] * S, d.q[a + 1] * S, d.q[a + 2] * S, d.q[a + 3] * S); q2.set(d.q[e] * S, d.q[e + 1] * S, d.q[e + 2] * S, d.q[e + 3] * S); bones[b].quaternion.copy(q1.slerp(q2, k)); });
    hips.set(0, 0, 0); for (let a = 0; a < 3; a++) hips.setComponent(a, d.p[i * 3 + a] * (1 - k) + d.p[j * 3 + a] * k); bones[root].position.copy(hips);
    const w = F.weapons ? HANDS[c.w] || [] : []; arm(0, w[0]); arm(1, w[1]);
    ours.root.visible = true; for (const k in natives) natives[k].root.visible = false;
  };
  const poseOrig = (c, u) => { // the pack's own mannequin, the author's untouched motion
    const d = orig(c.id), K = window.RIGS[d.rig], N = natives[d.rig] || (natives[d.rig] = (x => ({ ...x, arm: armer(K.hand.map(b => x.bones[b]), K.grip || [[-.06, -.02, 0], [.06, -.02, 0]], K.scale, d.rig.startsWith('kk')) }))(rig(K, RIG[d.rig] || (RIG[d.rig] = body(K)), new THREE.MeshStandardMaterial({ color: 0x7f97a8, roughness: .75, skinning: true }))));
    const f = Math.min(u, 1) * (clip(c.id).n - 1), i = Math.floor(f), j = Math.min(i + 1, clip(c.id).n - 1), k = f - i, S = 1 / 32767, n = d.an.length, m = d.pa.length;
    N.bones.forEach(b => b.quaternion.identity()); for (const b in d.st) N.bones[b].quaternion.fromArray(d.st[b]);
    d.an.forEach((b, x) => { const a = (i * n + x) * 4, e = (j * n + x) * 4; q1.set(d.q[a] * S, d.q[a + 1] * S, d.q[a + 2] * S, d.q[a + 3] * S); q2.set(d.q[e] * S, d.q[e + 1] * S, d.q[e + 2] * S, d.q[e + 3] * S); N.bones[b].quaternion.copy(q1.slerp(q2, k)); });
    d.pa.forEach((b, x) => { const a = (i * m + x) * 3, e = (j * m + x) * 3; N.bones[b].position.set(...[0, 1, 2].map(y => d.p[a + y] * (1 - k) + d.p[e + y] * k)); });
    const w = F.weapons ? HANDS[c.w] || [] : []; N.arm(0, w[0]); N.arm(1, w[1]); ours.root.visible = false; for (const k in natives) natives[k].root.visible = natives[k] === N;
    N.root.updateMatrixWorld(true); hips.setFromMatrixPosition(N.bones[K.hip].matrixWorld);
  };
  const grip = new THREE.Vector3(), hand = (c, side, native) => { const K = native && window.RIGS[orig(c.id).rig], b = native ? natives[orig(c.id).rig].bones[K.hand[side]] : bones[SK.bones.indexOf(side ? 'Left_Hand' : 'Right_Hand')]; b.updateWorldMatrix(true, false); return b.localToWorld(grip.set(side ? .05 : -.05, -.01, 0).divideScalar(native ? K.scale : 1)); };
  return { r, scene, cam, pose, poseOrig, hips, hand };
}
const HOLD = .6, phase = (c, t) => c.pose ? 0 : freeze !== null ? freeze : c.loop ? (t / c.dur) % 1 : Math.min(1, (t % (c.dur + HOLD)) / c.dur);
const look = (cam, h, yaw, pitch, dist) => { const y = .46 + Math.max(0, h.y - .66); cam.position.set(h.x + Math.sin(yaw) * Math.cos(pitch) * dist, y + Math.sin(pitch) * dist, h.z + Math.cos(yaw) * Math.cos(pitch) * dist); cam.lookAt(h.x, y, h.z); };

// ---------- catalogue ----------
const visible = c => F.check ? CHECK.includes(c.id) : (F.cat === 'all' || c.cat === F.cat) && (F.src === 'all' || c.src === F.src) && (F.mob === 'all' || MOBS[F.mob][1](c) || (ALL.includes(c.cat) && FITS[F.mob].includes(c.w)))
  && (F.stat === 'all' || (F.stat === 'active' ? picks[c.id] !== 'no' : F.stat === 'new' ? !picks[c.id] : picks[c.id] === F.stat));
const CHECK = ['kk-skeletons-walking', 'ual2-zombie-walk-fwd-loop', 'm2m-walk-injured', 'out-walk00', 'ual1-jog-fwd-loop', 'kk-skeletons-idle', 'ual2-idle-shield-loop', 'kk-1h-attack-slice-diagonal', 'ual2-sword-regular-combo', 'out-attack00', 'm2m-two-handed-overhead-slam', 'kk-2h-attack-chop', 'kk-bow-draw', 'm2m-death-b', 'kk-skeletons-awaken-floor', 'm2m-turn-left-90'];
const cards = new Map(), seen = new Set(), io = new IntersectionObserver(es => es.forEach(e => e.isIntersecting ? seen.add(e.target.dataset.id) : seen.delete(e.target.dataset.id)), { rootMargin: '40px' });
const LIST = window.LIST, byId = Object.fromEntries(LIST.map(c => [c.id, c])), secs = c => c.pose ? 'поза' : c.dur.toFixed(1).replace('.', ',') + ' с' + (c.loop ? ', цикл' : '');
let shown = [];
function render() {
  io.disconnect(); seen.clear(); cards.clear(); shown = LIST.filter(visible); const out = $('#list'); out.replaceChildren();
  for (const k in CATS) { const l = shown.filter(c => c.cat === k); if (!l.length) continue; const g = el('div', { className: 'grid' }); out.append(el('h2', {}, CATS[k], el('small', {}, String(l.length))), g);
    for (const c of l) { const v = el('button', { className: 'v', ariaLabel: 'Открыть: ' + c.title, onclick: () => open(c) }), y = el('button', { className: 'y', textContent: 'Беру', onclick: () => pick(c, 'yes') }), x = el('button', { className: 'x', textContent: 'Убрать', onclick: () => pick(c, 'no') });
      v.dataset.id = c.id; const card = el('div', { className: 'card' }, v, el('div', { className: 't' }, c.title), el('div', { className: 'm' }, SRC[c.src][0] + ' · ' + secs(c)), c.note ? el('div', { className: 'n' }, c.note) : '', el('div', { className: 'b' }, y, x)); g.append(card); cards.set(c.id, { card, v, y, x, c }); io.observe(v); } }
  if (!shown.length) out.append(el('div', { className: 'empty' }, 'Под этот фильтр ничего не подходит. Выберите другой раздел или покажите все.')); marks();
}
function marks() {
  for (const { card, y, x, c } of cards.values()) { const p = picks[c.id]; card.classList.toggle('yes', p === 'yes'); card.classList.toggle('no', p === 'no'); y.classList.toggle('on', p === 'yes'); x.classList.toggle('on', p === 'no'); }
  const n = s => LIST.filter(c => picks[c.id] === s).length; $('#sum').textContent = `Показано ${shown.length} из ${LIST.length} · беру ${n('yes')} · убрано ${n('no')}`;
  if (cur) { $('#by').classList.toggle('on', picks[cur.id] === 'yes'); $('#bx').classList.toggle('on', picks[cur.id] === 'no'); }
}
function pick(c, v) {
  if (picks[c.id] === v) delete picks[c.id]; else picks[c.id] = v;
  const e = cards.get(c.id); if (e && !visible(c)) { e.card.remove(); cards.delete(c.id); seen.delete(c.id); io.unobserve(e.v); shown = shown.filter(s => s !== c); } marks(); save();
}
let queue = Promise.resolve();
function save() {
  const text = JSON.stringify(picks, null, 1) + '\n'; localStorage.setItem(KEY, text); if (!served) return state('Выбор хранится в этом браузере: сайт открыт без сервера', true);
  queue = queue.then(() => fetch('/api/save', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ file: FILE, text }) })).then(r => { if (!r.ok) throw r.status; localStorage.removeItem(KEY + '-unsaved'); state('Сохранено'); }).catch(e => { localStorage.setItem(KEY + '-unsaved', '1'); state('Не сохранилось в файл (' + e + '). Перезапустите start.bat, выбор пока в браузере', true); });
}
const state = (t, bad) => { $('#state').textContent = t; $('#state').classList.toggle('bad', !!bad); };

// ---------- big view ----------
let focus = -1, bigPair = true, big, cur, t0 = 0, u = 0, play = true, rate = 1, yaw = .6, pitch = .16, dist = 2.7;
function open(c) { cur = c; u = 0; t0 = 0; play = true; big = big || stage($('#stage')); $('#big').classList.add('on'); $('#bt').textContent = c.title; $('#bm').textContent = `${SRC[c.src][0]} · ${c.clip || c.file} · ${secs(c)}`; $('#play').textContent = 'Пауза'; marks(); $('#play').focus(); }
const close = () => { $('#big').classList.remove('on'); cur = null; }, step = d => { const i = shown.indexOf(cur); if (shown.length) open(shown[(i + d + shown.length) % shown.length]); };
$('#close').onclick = close; $('#big').onclick = e => { if (e.target.id === 'big') close(); }; $('#prev').onclick = () => step(-1); $('#next').onclick = () => step(1);
$('#by').onclick = () => pick(cur, 'yes'); $('#bx').onclick = () => pick(cur, 'no'); const toggle = () => { play = !play; $('#play').textContent = play ? 'Пауза' : 'Пуск'; }; $('#play').onclick = toggle;
$('#seek').oninput = e => { if (play) toggle(); u = +e.target.value; t0 = u * cur.dur; };
const RATES = [.25, .5, 1]; RATES.forEach(x => $('#rates').append(el('button', { textContent: '×' + String(x).replace('.', ','), onclick: () => setRate(x) }))); const setRate = x => { rate = x; [...$('#rates').children].forEach((b, i) => b.classList.toggle('on', RATES[i] === x)); }; setRate(1);
const st = $('#stage'); st.onpointerdown = e => { st.setPointerCapture(e.pointerId); st.onpointermove = m => { yaw -= m.movementX * .008; pitch = Math.max(-.1, Math.min(1.45, pitch + m.movementY * .006)); }; }; st.onpointerup = st.onpointercancel = () => st.onpointermove = null; st.addEventListener('wheel', e => { e.preventDefault(); dist = Math.max(.9, Math.min(6, dist * (1 + e.deltaY * .001))); }, { passive: false });
addEventListener('keydown', e => { if (!cur) return; if (e.code === 'Escape') close(); else if (e.target.id !== 'seek' && e.code === 'ArrowLeft') step(-1); else if (e.target.id !== 'seek' && e.code === 'ArrowRight') step(1); else if (e.code === 'Space' && e.target.tagName !== 'BUTTON') { e.preventDefault(); toggle(); } });

// ---------- loop ----------
const small = stage($('#gl'), true); small.r.setClearColor(0, 0); let last = 0, prev = 0;
function frame(now) {
  requestAnimationFrame(frame); now /= 1000; const dt = Math.min(.1, now - prev); prev = now;
  if (cur) { const w = st.clientWidth, h = st.clientHeight; if (play) t0 += dt * rate; u = play ? phase(cur, t0) : u; const s = big.r.getSize(new THREE.Vector2()); if (s.x !== w || s.y !== h) big.r.setSize(w, h, false); const n = bigPair ? 2 : 1; big.r.setScissorTest(true); for (let k = 0; k < n; k++) { const x = k * w / n; big.r.setViewport(x, 0, w / n, h); big.r.setScissor(x, 0, w / n, h); big.cam.aspect = w / n / h; big.cam.updateProjectionMatrix(); bigPair && !k ? big.poseOrig(cur, u) : big.pose(cur, u); if (focus < 0) look(big.cam, big.hips, yaw, pitch, dist); else { const h = big.hand(cur, focus, bigPair && !k), d = dist * .17; big.cam.position.set(h.x + Math.sin(yaw) * Math.cos(pitch) * d, h.y + Math.sin(pitch) * d, h.z + Math.cos(yaw) * Math.cos(pitch) * d); big.cam.lookAt(h); } big.r.render(big.scene, big.cam); } $('#seek').value = u; $('#time').textContent = `${(u * cur.dur).toFixed(2)} / ${cur.dur.toFixed(2)} с`; return; }
  if (now - last < 1 / 34) return; last = now;
  const W = document.documentElement.clientWidth, H = document.documentElement.clientHeight, s = small.r.getSize(new THREE.Vector2()), top = $('#bar').offsetHeight; if (s.x !== W || s.y !== H) small.r.setSize(W, H, false);
  small.r.setScissorTest(false); small.r.clear(); small.r.setScissorTest(true);
  for (const id of seen) { const c = byId[id], card = cards.get(id); if (!card) continue; const b = card.v.getBoundingClientRect(), y0 = Math.max(b.top, top), y1 = Math.min(b.bottom, H); if (y1 <= y0) continue;
    const n = F.pair ? 2 : 1, w = b.width / n, u = phase(c, now); for (let k = 0; k < n; k++) { const x = b.left + k * w; small.r.setViewport(x, H - b.bottom, w, b.height); small.r.setScissor(x, H - y1, w, y1 - y0); small.cam.aspect = w / b.height; small.cam.updateProjectionMatrix(); F.pair && !k ? small.poseOrig(c, u) : small.pose(c, u); look(small.cam, small.hips, .6, .16, 2.75); small.r.render(small.scene, small.cam); } }
}

// ---------- filters ----------
function chips(host, items, key) { items.forEach(([k, t]) => $(host).append(el('button', { textContent: t, className: F[key] === k ? 'on' : '', onclick: e => { F[key] = k; [...$(host).children].forEach(b => b.classList.toggle('on', b === e.target)); render(); scrollTo(0, 0); } }))); }
chips('#cats', [['all', 'Все'], ...Object.entries(CATS)], 'cat'); chips('#mobs', [['all', 'Все'], ...Object.entries(MOBS).map(([k, v]) => [k, v[0]])], 'mob'); chips('#stat', [['active', 'Без убранных'], ['new', 'Не решено'], ['yes', 'Беру'], ['no', 'Убранные'], ['all', 'Все']], 'stat');
$('#src').append(el('option', { value: 'all', textContent: 'Все источники' }), ...Object.entries(SRC).map(([k, v]) => el('option', { value: k, textContent: v[0] }))); $('#src').onchange = e => { F.src = e.target.value; render(); };
$('#weap').classList.add('on'); $('#weap').onclick = e => { F.weapons = !F.weapons; e.target.classList.toggle('on', F.weapons); };
const setPair = v => { F.pair = v; document.body.classList.toggle('pair', v); $('#pair').classList.toggle('on', v); };
$('#pair').onclick = () => setPair(!F.pair); $('#check').onclick = e => { F.check = !F.check; e.target.classList.toggle('on', F.check); setPair(F.check || F.pair); render(); scrollTo(0, 0); }; $('#bp').onclick = e => { bigPair = !bigPair; e.target.classList.toggle('on', bigPair); $('#cap').hidden = !bigPair; };
const FOCUS = ['Кисть крупно', 'Правая кисть', 'Левая кисть']; $('#bh').onclick = e => { focus = focus === 1 ? -1 : focus + 1; e.target.textContent = FOCUS[focus + 1]; e.target.classList.toggle('on', focus >= 0); };
if (args.has('check')) { F.check = true; $('#check').classList.add('on'); setPair(true); } if (args.has('pair')) setPair(true);
$('#copy').onclick = async () => { const t = Object.keys(CATS).map(k => [CATS[k], LIST.filter(c => c.cat === k && picks[c.id] === 'yes')]).filter(g => g[1].length).map(g => g[0] + '\n' + g[1].map(c => `- ${c.title} (${c.id})`).join('\n')).join('\n\n'); if (!t) return state('Пока ничего не отмечено «Беру»', true); try { await navigator.clipboard.writeText(t); state('Список скопирован'); } catch (e) { state('Браузер не дал доступ к буферу обмена', true); } };
$('#about').innerHTML = `<table><tr><th>Источник</th><th>Клипов</th><th>Подтверждение CC0</th></tr>${Object.entries(SRC).map(([k, v]) => `<tr><td><a href="${v[1]}" target="_blank" rel="noopener">${v[0]}</a></td><td>${LIST.filter(c => c.src === k).length}</td><td>${{ KK: 'License.txt в архиве и страница itch.io', OUT: 'Поле лицензии на OpenGameArt', M2M: 'LICENSE-CC0 в репозитории: модели, риги, анимации', UAL1: 'Страница пака; пак уже лежит в проекте', UAL2: 'Страница пака; пак уже лежит в проекте' }[k]}</td></tr>`).join('')}</table>
<p><b>Не вошли из-за лицензии.</b> Male City Zombie на OpenGameArt помечен CC0, но внутри клипы Mixamo. RancidMilk (мокап CMU) — своя лицензия, не CC0. 100STYLE и ACCAD в KinemIQ — CC BY, нужна подпись автора. Ultimate Animation Library — своя коммерческая лицензия.</p>
<p><b>Как читать превью.</b> Клипы перенесены на нашу модель скелета по поворотам костей. Оружие условное. Вторая рука на двуручном и древке может не лежать на рукояти, это правится при переносе в Unity. У KayKit и Skeleton Outlaw другие пропорции, поэтому руки местами проходят ближе к телу, чем в оригинале.</p>`;

(async () => {
  try { picks = JSON.parse(localStorage.getItem(KEY)) || {}; } catch (e) { picks = {}; }
  if (served && localStorage.getItem(KEY + '-unsaved')) save(); // the last save did not reach the file
  else if (served) try { const r = await fetch('picks.json'); if (r.ok) picks = await r.json(); } catch (e) { state('picks.json не прочитан', true); }
  else state('Сайт открыт без сервера: выбор хранится в этом браузере', true);
  render(); requestAnimationFrame(frame); if (byId[args.get('id')]) open(byId[args.get('id')]);
})();
