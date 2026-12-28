// Макет хаба «Устье»: план (SVG), 3D-разрез и прогулка по данным hub.js, проверка достижимости станций и выгрузка в игру.
// Хэш: #m=cut|walk|tour & at=x,z,yaw,pitch & full (только 3D) & clean (без меток ID) & raw (без слоя live.js) & t=секунда & quake (толчок сразу) & check (итог проверки в title) & export (блокаут) и exportlive (слой «Оживление») — JSON в pre#export для tools/export.js.
// Каждый меш и огонь несёт userData.t — ID элемента (TAG в момент создания): по нему выгрузка раскладывает их в игре. У реквизита станции свой ID — в игре это модель, на которую наводят перекрестие.
// Флаги меша для выгрузки: nc — в игре без коллизии, inv — лицевая сторона вывернута (пол, свод и стенки провала смотрят внутрь), flat — гранёные нормали, skip — только для страницы.
'use strict';
(() => {
const $ = s => document.querySelector(s), V = HUB;
const HASH = {}; location.hash.slice(1).split('&').forEach(s => { const [k, val] = s.split('='); if (k) HASH[k] = val === undefined ? '1' : val; });
const EXPORT = 'export' in HASH;
let live = !EXPORT && !HASH.raw && !!window.LIVE;   // слой «Оживление» (live.js): в выгрузку блокаута не идёт, у него своя — #exportlive
const GC = { A: '#5fa8ff', B: '#e8a23c', C: '#d4b25e', D: '#e6dfcc', E: '#e0604a', F: '#86c070', G: '#aab3bd', N: '#5fb3a3', M: '#f4f1e8' };
const ROUTES = [['G2', 'A3', 'Прибытие → спуск'], ['F1', 'A3', 'Койка → спуск'], ['A4', 'C1.1', 'Из рейда → скупка'], ['A4', 'F2', 'Из рейда → сундук'], ['D2', 'A3', 'Лазарет → спуск']];
const LOOP = ['A4', 'C1.1', 'F2', 'C3.4', 'M2', 'C4.1', 'M4', 'E7', 'A3'];

// ───────── геометрия ─────────
const inPoly = (p, x, z) => { let c = false; for (let i = 0, j = p.length - 1; i < p.length; j = i++) if ((p[i][1] > z) !== (p[j][1] > z) && x < (p[j][0] - p[i][0]) * (z - p[i][1]) / (p[j][1] - p[i][1]) + p[i][0]) c = !c; return c; };
const segDist = (x, z, a, b) => { const dx = b[0] - a[0], dz = b[1] - a[1], t = Math.max(0, Math.min(1, ((x - a[0]) * dx + (z - a[1]) * dz) / (dx * dx + dz * dz || 1))); return Math.hypot(x - a[0] - dx * t, z - a[1] - dz * t); };
const crosses = (p, q, a, b) => { const d = (q[0] - p[0]) * (b[1] - a[1]) - (q[1] - p[1]) * (b[0] - a[0]); if (Math.abs(d) < 1e-9) return false; const t = ((a[0] - p[0]) * (b[1] - a[1]) - (a[1] - p[1]) * (b[0] - a[0])) / d, u = ((a[0] - p[0]) * (q[1] - p[1]) - (a[1] - p[1]) * (q[0] - p[0])) / d; return t > 0 && t < 0.93 && u >= 0 && u <= 1; };
const groundY = (x, z) => { for (let i = V.levels.length - 1; i >= 0; i--) { const l = V.levels[i]; if (inPoly(l.p, x, z) && !(l.hole && inPoly(l.hole, x, z))) return l.y; } for (let i = V.rooms.length - 1; i >= 0; i--) if (inPoly(V.rooms[i].p, x, z)) return V.rooms[i].y || 0; return null; };
const gy = (x, z) => groundY(x, z) ?? 0;
const bbox = () => { const b = [1e9, 1e9, -1e9, -1e9]; V.rooms.forEach(r => r.p.forEach(p => { b[0] = Math.min(b[0], p[0]); b[1] = Math.min(b[1], p[1]); b[2] = Math.max(b[2], p[0]); b[3] = Math.max(b[3], p[1]); })); return b; };

// Стены: каждое ребро комнаты режется проёмами (doors) и окнами-прилавками (wins).
let PC, CI;
function pieces() {
  if (PC) return PC;
  PC = [];
  V.rooms.forEach((r, ri) => r.p.forEach((a, i) => {
    const b = r.p[(i + 1) % r.p.length], L = Math.hypot(b[0] - a[0], b[1] - a[1]), ux = (b[0] - a[0]) / L, uz = (b[1] - a[1]) / L, cuts = [];
    const add = (list, kind) => list.forEach(o => { const t = (o[0] - a[0]) * ux + (o[1] - a[1]) * uz, d = Math.abs((o[0] - a[0]) * uz - (o[1] - a[1]) * ux); if (d < 0.3 && t > 0.2 && t < L - 0.2) cuts.push([Math.max(0, t - o[2] / 2), Math.min(L, t + o[2] / 2), kind, o[3]]); });
    add(V.doors, 'door'); add(V.wins, 'win'); cuts.sort((m, n) => m[0] - n[0]);
    let t0 = 0;
    const push = (s, e, kind, id) => { if (e - s > 0.02) PC.push({ a: [a[0] + ux * s, a[1] + uz * s], b: [a[0] + ux * e, a[1] + uz * e], kind, id, r, ri, ea: s === 0, eb: e === L }); };
    cuts.forEach(c => { push(t0, c[0], 'wall'); push(c[0], c[1], c[2], c[3]); t0 = c[1]; }); push(t0, L, 'wall');
  }));

  return PC;
}
// Что не обойти в прогулке и в расчёте маршрутов: круги вокруг реквизита.
const BR = { scales: 1, forge: 1, altar: 0.9, anvil: 0.5, deck: 1.2 };
function circles() {
  if (CI) return CI;
  CI = [];
  V.props.forEach(o => { const r = o.t === 'pit' ? o.r + 0.4 : o.t === 'anchor' ? 0.6 : BR[o.t]; if (r) CI.push([o.x, o.z, r]); });
  for (const id in V.st) { const t = ST[id].t, s = V.st[id], r = t === 'fire' ? 0.8 : t === 'anchor' ? 0.6 : t === 'dummy' ? 0.45 : t === 'book' ? 0.35 : 0; if (r) CI.push([s[0], s[1], r]); }
  if (live) CI.push(...LIVE.circles);

  return CI;
}
function free(x, z, rad) {
  for (const s of pieces()) if (s.kind !== 'door' && segDist(x, z, s.a, s.b) < rad) return false;
  for (const c of circles()) if (Math.hypot(x - c[0], z - c[1]) < c[2] + rad - 0.15) return false;

  return true;
}

// ───────── проверка: сетка 0,5 м, Дейкстра от места прибытия ─────────
function grid() {
  const b = bbox(), S = 0.5, x0 = b[0] - 1, z0 = b[1] - 1, nx = Math.ceil((b[2] - b[0] + 2) / S) + 1, nz = Math.ceil((b[3] - b[1] + 2) / S) + 1, ok = new Uint8Array(nx * nz);
  for (let j = 0; j < nz; j++) for (let i = 0; i < nx; i++) ok[j * nx + i] = free(x0 + i * S, z0 + j * S, 0.45) ? 1 : 0;

  return { S, nx, nz, ok, pos: k => [x0 + (k % nx) * S, z0 + Math.floor(k / nx) * S] };
}
function dijkstra(g, src) {
  const d = new Float64Array(g.nx * g.nz).fill(Infinity), heap = [[0, src]]; d[src] = 0;
  const N = [[1, 0, 1], [-1, 0, 1], [0, 1, 1], [0, -1, 1], [1, 1, 1.414], [1, -1, 1.414], [-1, 1, 1.414], [-1, -1, 1.414]];
  while (heap.length) {
    let m = 0; for (let i = 1; i < heap.length; i++) if (heap[i][0] < heap[m][0]) m = i;
    const [cd, k] = heap[m]; heap[m] = heap[heap.length - 1]; heap.pop();
    if (cd > d[k]) continue;
    const i = k % g.nx, j = Math.floor(k / g.nx);
    for (const [di, dj, w] of N) {
      const a = i + di, b = j + dj; if (a < 0 || b < 0 || a >= g.nx || b >= g.nz) continue;
      const n = b * g.nx + a; if (!g.ok[n] || (di && dj && (!g.ok[j * g.nx + a] || !g.ok[b * g.nx + i]))) continue;
      const nd = cd + w * g.S; if (nd < d[n]) { d[n] = nd; heap.push([nd, n]); }
    }
  }

  return d;
}
let CH;
function check() {
  if (CH) return CH;
  const g = grid(), walls = pieces().filter(s => s.kind === 'wall'), near = (x, z) => { let best = -1, bd = 1e9; for (let k = 0; k < g.ok.length; k++) if (g.ok[k]) { const p = g.pos(k), dd = Math.hypot(p[0] - x, p[1] - z); if (dd < bd) { bd = dd; best = k; } } return best; };
  const d0 = dijkstra(g, near(V.st.G2[0], V.st.G2[1])), acc = {}, bad = [];
  let leak = 0; for (let k = 0; k < d0.length; k++) if (d0[k] < Infinity) { const p = g.pos(k); if (groundY(p[0], p[1]) === null) leak++; }
  // перепад пола на шаге сетки: ступени 0,18 м по 0,35–0,4 м, больше двух ступеней разом быть не должно
  let cliff = 0; for (let k = 0; k < d0.length; k++) if (d0[k] < Infinity) { const p = g.pos(k); [[g.S, 0], [0, g.S]].forEach(e => { if (free(p[0] + e[0], p[1] + e[1], 0.45)) cliff = Math.max(cliff, Math.abs(gy(...p) - gy(p[0] + e[0], p[1] + e[1]))); }); } if (cliff > 0.39) bad.push('перепад пола ' + cliff.toFixed(2));
  for (const id in ST) {
    if (!V.st[id]) { bad.push(id + ': нет'); continue; }
    if (ST[id].skip) continue;
    const s = V.st[id]; let best = -1, bd = 2.6;
    for (let k = 0; k < d0.length; k++) if (d0[k] < Infinity) { const p = g.pos(k), dd = Math.hypot(p[0] - s[0], p[1] - s[1]); if (dd < bd && !walls.some(w => crosses(p, s, w.a, w.b))) { bd = dd; best = k; } }
    if (best < 0) bad.push(id + ': не достать'); else acc[id] = best;
  }
  // точки появления: свободное место, до которого доходят от G2; ID не повторяются; у каждого окна есть станция
  for (const id in V.spawns) { const s = V.spawns[id]; if (!free(s[0], s[1], 0.5) || d0[near(s[0], s[1])] === Infinity) bad.push(id + ': точка появления занята'); }
  const ids = [...V.rooms.map(r => r.id), ...Object.keys(V.st), ...V.props.map(o => o.id)]; ids.forEach((id, i) => { if (ids.indexOf(id) !== i) bad.push(id + ': ID повторяется'); });
  V.wins.forEach(w => { if (!ST[w[3]]) bad.push('окно без станции: ' + w[3]); });
  const dist = {}, from = id => dist[id] || (dist[id] = dijkstra(g, acc[id])), len = (a, b) => acc[a] === undefined || acc[b] === undefined ? NaN : from(a)[acc[b]], b = bbox();

  return CH = { bad, leak, size: [b[2] - b[0], b[3] - b[1]], routes: ROUTES.map(r => len(r[0], r[1])), loop: LOOP.slice(1).reduce((s, id, i) => s + len(LOOP[i], id), 0) };
}

// ───────── план ─────────
function plan() {
  const b = bbox(), pad = 3.5, f = n => +n.toFixed(2), P = p => p.map(q => f(q[0]) + ',' + f(q[1])).join(' ');
  let s = '';
  V.rooms.forEach(r => { s += `<polygon points="${P(r.p)}" fill="#2d2c30"/>`; if (r.ff) s += `<polygon points="${P(r.p)}" fill="#e0604a" opacity=".1"/>`;
    if (r.hole) s += `<circle cx="${r.hole[0]}" cy="${r.hole[1]}" r="${r.hole[2]}" fill="#07090d" stroke="#5fa8ff" stroke-width=".25"/>`; });
  V.levels.forEach(l => { s += `<g><title>${l.id}: уровень ${l.y > 0 ? '+' : ''}${l.y} м</title><polygon points="${P(l.p)}" fill="${l.y < 0 ? '#1d1c20' : '#ffffff'}" fill-opacity="${l.y < 0 ? 0.6 : 0.05}" stroke="#77726a" stroke-width=".08"/></g>`; });
  V.rooms.filter(r => r.hole).forEach(r => { s += `<circle cx="${r.hole[0]}" cy="${r.hole[1]}" r="${r.hole[2]}" fill="#07090d" stroke="#5fa8ff" stroke-width=".25"/>`; });
  pieces().forEach(c => {
    if (c.kind === 'wall') s += `<line x1="${f(c.a[0])}" y1="${f(c.a[1])}" x2="${f(c.b[0])}" y2="${f(c.b[1])}" stroke="#d6cdb9" stroke-width=".5" stroke-linecap="square"/>`;
    if (c.kind === 'win') s += `<line x1="${f(c.a[0])}" y1="${f(c.a[1])}" x2="${f(c.b[0])}" y2="${f(c.b[1])}" stroke="#d4b25e" stroke-width=".7" stroke-dasharray=".35 .2"/>`; });
  V.lites.forEach(l => { s += `<g><title>Окно верхнего света: ${l[3]}–${l[4]} м</title><circle cx="${l[0]}" cy="${l[1]}" r=".4" fill="#bcd3ea"/></g>`; });
  const K = Math.max(1, Math.max(b[2] - b[0], b[3] - b[1]) / 42);
  V.props.forEach(o => { let g = '';
    const box = (w, d, fill) => `<rect x="${-w / 2}" y="${-d / 2}" width="${w}" height="${d}" fill="${fill}" transform="translate(${o.x} ${o.z}) rotate(${-(o.a || 0)})"/>`;
    if (o.t === 'scales') g = `<circle cx="${o.x}" cy="${o.z}" r="1.1" fill="none" stroke="#d4b25e" stroke-width=".2"/><line x1="${o.x - 1.4}" y1="${o.z}" x2="${o.x + 1.4}" y2="${o.z}" stroke="#d4b25e" stroke-width=".2"/>`;
    if (o.t === 'forge') g = box(1.8, 1.3, '#b0432a');
    if (o.t === 'anvil') g = box(0.75, 0.4, '#8a8f96');
    if (o.t === 'altar') g = box(2, 1.3, '#e6dfcc');
    if (o.t === 'counter') g = box(o.w, 0.6, '#a8804a');
    if (o.t === 'mirror') g = box(0.95, 0.12, '#8fb4d6');
    if (o.t === 'deck') g = box(2.6, 2.2, '#a8804a');
    if (o.t === 'anchor') g = `<circle cx="${o.x}" cy="${o.z}" r=".55" fill="none" stroke="#5fa8ff" stroke-width=".2" stroke-dasharray=".25 .2"/>`;
    if (o.t === 'wheel') g = `<line x1="${-DA}" y1="${o.z}" x2="${DA}" y2="${o.z}" stroke="#a8804a" stroke-width=".3" stroke-dasharray=".8 .5" opacity=".6"/><line x1="${o.x}" y1="${o.z - 3.4}" x2="${o.x}" y2="${o.z + 3.4}" stroke="#a8804a" stroke-width=".4" opacity=".8"/>`;
    if (o.t === 'torch') g = `<circle cx="${o.x}" cy="${o.z}" r=".22" fill="${o.c === 'candle' ? '#ffd9a0' : '#ff8a3c'}"/>`;
    if (!g) return;
    const lab = o.t === 'torch' ? '' : `<text x="${o.x}" y="${f(o.z + (o.t === 'wheel' ? -3.9 : 1.5) * K)}" class="pid" style="font-size:${f(0.72 * K)}px">${o.id}</text>`;
    s += `<g><title>${o.id} — ${o.n}${o.d ? ': ' + o.d : ''}</title>${g}${lab}</g>`; });
  V.rooms.forEach(r => { const cx = r.p.reduce((a, q) => a + q[0], 0) / r.p.length, cz = r.p.reduce((a, q) => a + q[1], 0) / r.p.length, big = r.p.length > 4;
    s += `<text x="${f(cx)}" y="${f(big ? cz - 10.6 : cz + 0.4)}" class="rn room" font-size="${big ? 1.1 : 0.8}">${r.id} · ${r.n}${r.ff ? ' · FF' : ''}</text>`; });
  if (live) LIVE.ITEMS.filter(i => i[5]).forEach(i => { s += `<g><title>${i[0]} — ${i[1]}${i[2] ? ': ' + i[2] : ''}</title><circle cx="${i[3]}" cy="${i[4]}" r="${i[5] * 0.7}" fill="#6b5a3c" stroke="#a8804a" stroke-width=".1"/><text x="${i[3]}" y="${f(i[4] + 0.25)}" class="pid" style="font-size:${f(0.55 * K)}px">${i[0]}</text></g>`; });
  for (const id in V.st) { const q = V.st[id], t = ST[id], col = GC[id[0]]; let up = true;
    if (t.t === 'npc') { let bd = 1e9; for (const o in V.st) { const w = V.st[o], d = Math.hypot(w[0] - q[0], w[1] - q[1]); if (o !== id && d < bd) { bd = d; up = w[1] > q[1] + 0.3; } } }
    if (t.t === 'zone') s += `<circle cx="${q[0]}" cy="${q[1]}" r="${q[3]}" fill="${col}" opacity=".12"/><circle cx="${q[0]}" cy="${q[1]}" r="${q[3]}" fill="none" stroke="${col}" stroke-width=".15" stroke-dasharray=".5 .3"/>`;
    s += `<g><title>${id} — ${t.n}: ${t.d}</title><circle cx="${q[0]}" cy="${q[1]}" r="${f((t.t === 'npc' ? 0.42 : 0.5) * K)}" fill="${t.t === 'npc' ? '#17181b' : col}" stroke="${col}" stroke-width=".16"/><text x="${q[0]}" y="${f(q[1] + (up ? -0.75 : 1.45) * K)}" class="sid" style="font-size:${f(0.95 * K)}px" fill="${col}">${id}</text></g>`; }
  for (const id in V.spawns) { const q = V.spawns[id], a = Math.atan2(q[3] - q[1], q[2] - q[0]); s += `<g><title>Появление ${id}: игрок встаёт здесь</title><path d="M${f(q[0] + Math.cos(a) * 0.7)} ${f(q[1] + Math.sin(a) * 0.7)} L${f(q[0] + Math.cos(a + 2.5) * 0.45)} ${f(q[1] + Math.sin(a + 2.5) * 0.45)} L${f(q[0] + Math.cos(a - 2.5) * 0.45)} ${f(q[1] + Math.sin(a - 2.5) * 0.45)}Z" fill="none" stroke="#fff" stroke-width=".12"/></g>`; }
  const x1 = b[2] + pad - 13, y1 = b[3] + pad - 1.2;
  s += `<line x1="${x1}" y1="${y1}" x2="${x1 + 10}" y2="${y1}" stroke="#d6cdb9" stroke-width=".2"/><text x="${x1 + 5}" y="${y1 - 0.5}" class="rn" font-size="${f(0.9 * K)}">10 м</text>`;
  s += `<text x="${b[0] - pad + 1.2}" y="${b[1] - pad + 2.2}" class="rn" font-size="${f(1.1 * K)}" style="text-anchor:start">↑ вглубь горы</text><text x="${b[0] - pad + 1.2}" y="${b[3] + pad - 1}" class="rn" font-size="${f(1.1 * K)}" style="text-anchor:start">↓ тракт, долина</text>`;
  const svg = $('#plan'); svg.setAttribute('viewBox', `${b[0] - pad} ${b[1] - pad} ${b[2] - b[0] + pad * 2} ${b[3] - b[1] + pad * 2}`); svg.innerHTML = s;
}

// ───────── 3D ─────────
let R, scene, cam, root, M, MB, TAG = '', mode = EXPORT ? 'walk' : ['walk', 'tour'].includes(HASH.m) ? HASH.m : live && !HASH.m ? 'tour' : 'cut', flick = [], labelsOn = !HASH.clean;
const orbit = { yaw: 35, pitch: 55, dist: 60, c: [0, 0] }, walk = { x: 0, z: 0, y: 0, yaw: 0, pitch: 0 }, keys = {};
let tour = 0;
const LC = { fire: 0xff7a30, warm: 0xffa050, candle: 0xffc890, blue: 0x5fa8ff };
function rnd(seed) { let a = seed; return () => { a |= 0; a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; }
function tex(draw) { const c = document.createElement('canvas'); c.width = c.height = 256; draw(c.getContext('2d'), rnd(7)); const t = new THREE.CanvasTexture(c); t.wrapS = t.wrapT = THREE.RepeatWrapping; t.anisotropy = 4; return t; }
// Имя материала уходит в выгрузку: по нему HubBlockoutBuilder подбирает поверхность кита (stone, flag, ceil, rock, wood) или красит ровным цветом.
function mats() {
  const blocks = (bw, bh, base, amp) => tex((g, r) => { g.fillStyle = '#2a2724'; g.fillRect(0, 0, 256, 256); for (let y = 0, row = 0; y < 256; y += bh, row++) for (let x = -bw; x < 256; x += bw) { const k = base + (r() - 0.5) * amp; g.fillStyle = `rgb(${k * 1.04 | 0},${k | 0},${k * 0.94 | 0})`; g.fillRect(x + (row % 2 ? bw / 2 : 0) + 2, y + 2, bw - 3, bh - 3); } });
  const noise = (base, amp, n, tint) => tex((g, r) => { g.fillStyle = `rgb(${base * tint[0] | 0},${base * tint[1] | 0},${base * tint[2] | 0})`; g.fillRect(0, 0, 256, 256); for (let i = 0; i < n; i++) { const k = base + (r() - 0.5) * amp; g.fillStyle = `rgba(${k * tint[0] | 0},${k * tint[1] | 0},${k * tint[2] | 0},.5)`; const s = 8 + r() * 34; g.beginPath(); g.ellipse(r() * 256, r() * 256, s, s * (0.4 + r() * 0.6), r() * 3, 0, 7); g.fill(); } });
  const planks = tex((g, r) => { for (let x = 0; x < 256; x += 32) { const k = 70 + r() * 30; g.fillStyle = `rgb(${k * 1.25 | 0},${k * 0.92 | 0},${k * 0.6 | 0})`; g.fillRect(x, 0, 31, 256); g.fillStyle = '#1c140c'; g.fillRect(x + 31, 0, 1, 256); } });
  const ph = (map, o) => new THREE.MeshPhongMaterial(Object.assign({ map, shininess: 4, specular: 0x111111 }, o)), flat = (color, o) => new THREE.MeshPhongMaterial(Object.assign({ color, shininess: 6, specular: 0x111111 }, o));
  const basic = (color, o) => new THREE.MeshBasicMaterial(Object.assign({ color, fog: false }, o)), D = { side: THREE.DoubleSide };
  M = {
    stone: ph(blocks(128, 64, 118, 34)), stoneD: ph(blocks(128, 64, 118, 34), D), rock: ph(noise(84, 50, 420, [1.02, 1, 0.97]), D), wood: ph(planks), flag: ph(blocks(86, 86, 92, 30), D), ceil: flat(0x2a2826, D),
    iron: flat(0x4a4d52, { shininess: 30 }), brass: flat(0xb8923e, { shininess: 40 }), paper: flat(0xd9d0b8), pill: flat(0x8a857c), pale: flat(0xcfc8b6), skin: flat(0xc49a7a), robe: flat(0x6a4a30), nun: flat(0xd8d4c8),
    cloth: flat(0x6e5a44, D), straw: flat(0xa8905a), dark: flat(0x15130f), eFire: basic(0xffa040), eBlue: basic(0x7fc0ff), eMirror: basic(0x556070),
    ...Object.fromEntries([0.1, 0.16, 0.3, 1].map((a, i) => ['pit' + i, basic(0x4f9cff, { transparent: a < 1, opacity: a, depthWrite: false })])),
    ...Object.fromEntries(Object.entries(GC).map(([k, c]) => ['ring' + k, basic(c, D)])),
  };
  for (const k in M) M[k].name = k === 'stoneD' ? 'stone' : k;
  M.iron.userData.metal = 0.5; M.brass.userData.metal = 0.7;
}
const mk = (g, m, x, y, z, u) => { const o = new THREE.Mesh(g, m); o.position.set(x || 0, y || 0, z || 0); o.userData = Object.assign({ t: TAG }, u); return o; };
function box(w, h, d, m, x, y, z, u) {
  const g = new THREE.BoxGeometry(w, h, d), uv = g.attributes.uv, s = [[d, h], [d, h], [w, d], [w, d], [w, h], [w, h]];
  for (let k = 0; k < 24; k++) uv.setXY(k, uv.getX(k) * s[k >> 2][0] / 2, uv.getY(k) * s[k >> 2][1] / 2);

  return mk(g, m, x, y, z, u);
}
const cyl = (r1, r2, h, m, x, y, z, seg) => mk(new THREE.CylinderGeometry(r1, r2, h, seg || 10), m, x, y, z);
const ball = (r, m, x, y, z) => mk(new THREE.SphereGeometry(r, 10, 8), m, x, y, z);
const cone = (r, h, seg, m, x, y, z) => mk(new THREE.ConeGeometry(r, h, seg), m, x, y, z, { flat: 1 });
const turn = (o, ax, a) => { o.rotation[ax] = a; return o; };
function grp(x, y, z, a, kids) { const g = new THREE.Group(); g.position.set(x, y, z); g.rotation.y = (a || 0) * Math.PI / 180; kids.forEach(k => k && g.add(k)); root.add(g); return g; }
// Плоскость по контуру: после поворота смотрит вниз — так нужен потолок; пол выворачивается флагом inv.
function flatMesh(p, y, m, hole, u) {
  const s = new THREE.Shape(p.map(q => new THREE.Vector2(q[0], q[1])));
  if (hole) { const h = new THREE.Path(); h.absarc(hole[0], hole[1], hole[2], 0, Math.PI * 2, true); s.holes.push(h); V.holes.forEach(p => s.holes.push(new THREE.Path(p.map(q => new THREE.Vector2(q[0], q[1]))))); }
  const g = new THREE.ShapeGeometry(s, 32), uv = g.attributes.uv; for (let k = 0; k < uv.count; k++) uv.setXY(k, uv.getX(k) / 2, uv.getY(k) / 2);
  g.rotateX(Math.PI / 2); root.add(mk(g, m, 0, y, 0, u));
}
function light(x, y, z, c, i, d, fl) { const l = new THREE.PointLight(LC[c], i * (mode === 'cut' ? 0.55 : 1), d, 1.5); l.position.set(x, y, z); l.userData = { t: TAG, i, f: +!!fl }; root.add(l); if (fl) flick.push([l, l.intensity, Math.random() * 9]); }
function label(id, x, y, z) {
  if (EXPORT) return;
  const c = document.createElement('canvas'); c.width = 160; c.height = 64; const g = c.getContext('2d'), col = GC[id[0]];
  g.fillStyle = 'rgba(8,9,11,.82)'; g.strokeStyle = col; g.lineWidth = 3; g.beginPath(); g.rect(3, 8, 154, 48); g.fill(); g.stroke();
  g.fillStyle = col; g.font = 'bold 34px Consolas,monospace'; g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillText(id, 80, 33);
  const s = new THREE.Sprite(new THREE.SpriteMaterial({ map: new THREE.CanvasTexture(c), depthTest: mode !== 'cut', fog: false })); const k = mode === 'cut' ? 3 : 0.62;
  s.scale.set(k, k * 0.4, 1); s.position.set(x, y, z); s.userData.label = 1; s.visible = labelsOn; root.add(s);
}
function slab(c, y0, y1, m, th, ext) {
  let a = c.a, b = c.b; const L0 = Math.hypot(b[0] - a[0], b[1] - a[1]), ux = (b[0] - a[0]) / L0, uz = (b[1] - a[1]) / L0;
  if (ext) { if (c.ea) a = [a[0] - ux * th / 2, a[1] - uz * th / 2]; if (c.eb) b = [b[0] + ux * th / 2, b[1] + uz * th / 2]; }
  if (y1 - y0 < 0.05) return;
  const L = Math.hypot(b[0] - a[0], b[1] - a[1]); root.add(turn(box(L, y1 - y0, th, m, (a[0] + b[0]) / 2, (y0 + y1) / 2, (a[1] + b[1]) / 2), 'y', -Math.atan2(uz, ux)));
}
// Стена с окнами верхнего света: l = [от начала до середины, ширина, низ, верх]
function panel(c, y0, y1, m, th, ext, list) {
  const L = Math.hypot(c.b[0] - c.a[0], c.b[1] - c.a[1]), at = t => [c.a[0] + (c.b[0] - c.a[0]) * t / L, c.a[1] + (c.b[1] - c.a[1]) * t / L], part = (s, e, a, b) => slab({ a: at(s), b: at(e), ea: c.ea && s === 0, eb: c.eb && e === L }, a, b, m, th, ext);
  let t0 = 0; list.filter(l => l[2] < y1).sort((p, q) => p[0] - q[0]).forEach(l => { const s = l[0] - l[1] / 2, e = l[0] + l[1] / 2; part(t0, s, y0, y1); part(s, e, y0, l[2]); part(s, e, l[3], y1); t0 = e; }); part(t0, L, y0, y1);
}
const lites = c => { const L = Math.hypot(c.b[0] - c.a[0], c.b[1] - c.a[1]), ux = (c.b[0] - c.a[0]) / L, uz = (c.b[1] - c.a[1]) / L; return V.lites.map(l => { const t = (l[0] - c.a[0]) * ux + (l[1] - c.a[1]) * uz, d = Math.abs((l[0] - c.a[0]) * uz - (l[1] - c.a[1]) * ux); return d < 0.3 && t > 0 && t < L && [t, l[2], l[3], l[4]]; }).filter(Boolean); };
function build() {
  if (root) scene.remove(root);
  root = new THREE.Group(); scene.add(root); flick = [];
  M = live ? LIVE.materials(MB) : MB;
  const cut = mode === 'cut', CUT = 2.7;
  scene.fog = cut ? null : new THREE.FogExp2(0x050608, 0.02);
  root.add(new THREE.AmbientLight(cut ? 0xb0b4c0 : 0x7080a0, cut ? 0.62 : 0.2));
  if (cut) { const d = new THREE.DirectionalLight(0xfff0dd, 0.5); d.position.set(30, 60, 20); root.add(d); }

  V.rooms.forEach((r, ri) => {
    const y = r.y || 0; TAG = r.id;
    flatMesh(r.p, y + ri * 0.004, M.flag, r.hole, { inv: 1 });
    if (cut) return;
    // скат, барабан с окнами и гранёный свод: вершины встают на углы правильного многоугольника с центром в нуле
    if (r.dome) { const n = r.p.length, k = Math.cos(Math.PI / n), [ap, vy] = r.vault, a0 = Math.atan2(r.p[0][0], r.p[0][1]), u = { inv: 1, nc: 1, flat: 1 }, w = V.drumWin, R8 = (ap + 0.25) / k, q = r.p.map(p => { const f = R8 / Math.hypot(...p); return [p[0] * f, p[1] * f]; }), L = 2 * R8 * Math.sin(Math.PI / n);
      root.add(mk(new THREE.CylinderGeometry(ap / k, Math.hypot(...r.p[0]), vy - r.h, n, 1, true).rotateY(a0), M.ceil, 0, (r.h + vy) / 2, 0, u));
      q.forEach((a, i) => panel({ a, b: q[(i + 1) % n], ea: true, eb: true }, vy - 0.1, r.drum, M.stone, 0.5, true, w.u.map(x => [L / 2 + x, w.w, ...w.y])));
      root.add(mk(new THREE.ConeGeometry((ap + 0.1) / k, r.dome, n, 1, true).rotateY(a0), M.ceil, 0, r.drum + r.dome / 2, 0, u)); }
    else flatMesh(r.p, y + r.h - ri * 0.004, M.ceil, null, { nc: 1 });
  });
  V.levels.forEach(l => { TAG = l.id; const V2 = q => new THREE.Vector2(q[0], q[1]), s = new THREE.Shape(l.p.map(V2)); if (l.hole) s.holes.push(new THREE.Path(l.hole.map(V2))); root.add(mk(new THREE.ExtrudeGeometry(s, { depth: l.y - l.b, bevelEnabled: false }).rotateX(Math.PI / 2), M.flag, 0, l.y, 0, { flat: 1 })); });
  pieces().forEach(c => {
    const r = c.r, th = 0.5 + c.ri * 0.014, y0 = r.y || 0, full = y0 + r.h, top = cut ? Math.min(full, y0 + CUT) : full, w = Math.hypot(c.b[0] - c.a[0], c.b[1] - c.a[1]); TAG = r.id;
    if (c.kind === 'wall') panel(c, y0, top, M[r.m || 'stone'], th, true, lites(c));
    else if (c.kind === 'door') { if (!cut) slab(c, c.id || y0 + Math.min(3.4, r.h - 0.7), full, M.stone, th); }
    else { slab(c, y0, y0 + 1, M.stone, th); if (!cut) slab(c, y0 + 2.3, full, M.stone, th);
      // доска прилавка — модель станции окна; ребро общее у зала и комнаты, доска одна
      if (c.ri) { TAG = c.id; slab(c, y0 + 1, y0 + 1.08, M.wood, 0.95); } }
  });
  V.props.forEach(o => { TAG = o.id; prop(o); });
  for (const id in V.st) { TAG = id; station(id); }
  TAG = '';
  const before = HASH.exportlive ? [] : null; if (before) { root.updateMatrixWorld(true); root.traverse(o => o.isMesh && before.push({ o, t: o.userData.t, m: o.matrixWorld.clone() })); }
  if (live) LIVE.build({ root, M, R, cam, mode, label, gy });
  if (before) LIVE.dump(before);
  frame();
}
function station(id) {
  const q = V.st[id], t = ST[id].t, x = q[0], z = q[1], a = q[2], y = gy(x, z), big = id === 'F3' ? 1.35 : 1;
  let top = 2.1;
  if (t === 'book') grp(x, y, z, a, [box(0.7, 0.14, 0.6, M.stone, 0, 0.07, 0), box(0.34, 0.86, 0.3, M.wood, 0, 0.55, -0.02), turn(box(0.86, 0.06, 0.62, M.wood, 0, 1.04, 0.02), 'x', 0.42), turn(box(0.86, 0.09, 0.04, M.wood, 0, 0.94, 0.31), 'x', 0.42), ...[-1, 1].map(k => { const p = turn(box(0.36, 0.05, 0.48, M.paper, k * 0.18, 1.1, 0.02), 'x', 0.42); p.rotation.z = k * 0.09; return p; })]);
  if (t === 'board') grp(x, y, z, a, [box(0.1, 2.2, 0.1, M.wood, -0.85, 1.1, 0), box(0.1, 2.2, 0.1, M.wood, 0.85, 1.1, 0), box(1.8, 1.15, 0.07, M.wood, 0, 1.55, 0), box(0.34, 0.44, 0.02, M.paper, -0.45, 1.6, 0.05), box(0.3, 0.36, 0.02, M.paper, 0.1, 1.5, 0.05), box(0.3, 0.4, 0.02, M.paper, 0.55, 1.65, 0.05)]);
  if (t === 'fire') { grp(x, y, z, a, [cyl(0.65, 0.45, 0.5, M.iron, 0, 0.55, 0), cyl(0.08, 0.08, 0.4, M.iron, 0, 0.2, 0), cyl(0.55, 0.55, 0.1, M.eFire, 0, 0.82, 0), cone(0.34, 0.9, 6, M.eFire, 0, 1.3, 0)]); light(x, y + 1.9, z, 'fire', 1.5, 22, true); }
  if (t === 'npc') { const m = id === 'M4' ? M.nun : M.robe; grp(x, y, z, a, [cyl(0.26, 0.33, 1.45, m, 0, 0.72, 0), ball(0.16, M.skin, 0, 1.62, 0), box(0.62, 0.18, 0.3, m, 0, 1.32, 0)]); top = 2; }
  if (t === 'bed') grp(x, y, z, a, [box(0.95, 0.4, 2, M.wood, 0, 0.2, 0), box(0.9, 0.12, 1.45, id === 'D2' ? M.nun : M.cloth, 0, 0.46, 0.25), box(0.6, 0.12, 0.36, M.pale, 0, 0.47, -0.76)].concat(id === 'D2' ? [box(0.95, 0.4, 2, M.wood, 1.5, 0.2, 0), box(0.9, 0.12, 1.45, M.nun, 1.5, 0.46, 0.25), box(0.6, 0.12, 0.36, M.pale, 1.5, 0.47, -0.76)] : []));
  if (t === 'chest') grp(x, y, z, a, [box(0.95 * big, 0.6 * big, 0.6 * big, M.wood, 0, 0.3 * big, 0), box(big, 0.08, 0.64 * big, id === 'F3' ? M.brass : M.iron, 0, 0.6 * big, 0), box(0.1, 0.5 * big, 0.66 * big, id === 'F3' ? M.brass : M.iron, 0, 0.3 * big, 0)]);
  if (t === 'rack') grp(x, y, z, a, [box(0.08, 1.9, 0.08, M.wood, -0.75, 0.95, 0), box(0.08, 1.9, 0.08, M.wood, 0.75, 0.95, 0), box(1.6, 0.07, 0.07, M.wood, 0, 1.7, 0), box(1.6, 0.07, 0.07, M.wood, 0, 0.5, 0), box(0.06, 1.3, 0.05, M.iron, -0.4, 1.1, 0.08), box(0.06, 1.5, 0.05, M.iron, 0, 1, 0.08), box(0.3, 0.4, 0.05, id === 'E6' ? M.paper : M.iron, 0.42, 1.3, 0.08)]);
  if (t === 'shelf') grp(x, y, z, a, [box(1.4, 0.06, 0.3, M.wood, 0, 0.8, 0), box(1.4, 0.06, 0.3, M.wood, 0, 1.3, 0), box(1.4, 0.06, 0.3, M.wood, 0, 1.8, 0), box(0.06, 1.9, 0.3, M.wood, -0.7, 0.95, 0), box(0.06, 1.9, 0.3, M.wood, 0.7, 0.95, 0), ball(0.12, M.pale, -0.3, 1.45, 0), box(0.2, 0.26, 0.04, M.paper, 0.3, 0.96, 0)]);
  if (t === 'dummy') grp(x, y, z, a, [cyl(0.07, 0.07, 1.2, M.wood, 0, 0.6, 0), box(0.5, 0.65, 0.28, id === 'E3' ? M.iron : M.straw, 0, 1.3, 0), ball(0.17, id === 'E3' ? M.iron : M.straw, 0, 1.8, 0), box(1.1, 0.1, 0.1, M.wood, 0, 1.45, 0)]);
  if (t === 'anchor') { anchor(x, y, z, false); top = 2.9; }
  if (t === 'gate') { grp(x, y, z, a, [box(1.8, 4.2, 0.2, M.wood, -0.92, 2.1, 0.32), box(1.8, 4.2, 0.2, M.wood, 0.92, 2.1, 0.32), box(3.7, 0.14, 0.26, M.iron, 0, 1.1, 0.32), box(3.7, 0.14, 0.26, M.iron, 0, 3.1, 0.32), box(0.5, 4.4, 0.6, M.stone, -2.1, 2.2, 0.2), box(0.5, 4.4, 0.6, M.stone, 2.1, 2.2, 0.2)]); top = 3; }
  // кольцо зоны остаётся в игре рисунком на полу; кольцо места прибытия — только метка страницы
  if (t === 'spawn' || t === 'zone') { const r = q[3] || 0.8; root.add(turn(mk(new THREE.RingGeometry(r - 0.12, r, 40), M['ring' + id[0]], x, y + 0.05, z, { nc: 1, skip: +(t === 'spawn') }), 'x', -Math.PI / 2)); top = 1.2; }
  if (t === 'win') top = 2;
  label(id, x, y + top + (mode === 'cut' ? 1.2 : 0), z);
}
function anchor(x, y, z, dim) {
  const o = mk(new THREE.OctahedronGeometry(dim ? 0.4 : 0.55), dim ? M.pill : M.eBlue, 0, dim ? 1.5 : 1.75, 0); o.scale.y = 1.6;
  grp(x, y, z, 0, [cyl(0.7, 0.85, 0.5, M.stone, 0, 0.25, 0), cyl(0.12, 0.2, dim ? 0.6 : 0.8, M.iron, 0, 0.8, 0), o]);
  if (!dim) light(x, y + 2, z, 'blue', 1.5, 22);
}
function prop(o) {
  const x = o.x, z = o.z, y = gy(x, z), a = o.a || 0, cut = mode === 'cut';
  if (o.t === 'torch') { const c = o.c || 'warm', h = c === 'candle' ? 1.5 : 2.1; grp(x, y, z, 0, [box(0.08, h, 0.08, M.iron, 0, h / 2, 0), ball(0.11, M.eFire, 0, h + 0.12, 0)]); light(x, y + h + 0.3, z, c, c === 'candle' ? 0.8 : 1, c === 'candle' ? 10 : 13, true); }
  if (o.t === 'light') light(x, o.y, z, o.c, o.i, o.r);
  if (o.t === 'scales') grp(x, y, z, a, [box(1.6, 0.9, 1.4, M.stone, 0, 0.45, 0), cyl(0.34, 0.5, 2.6, M.stone, 0, 2.2, 0), box(3.4, 0.15, 0.15, M.wood, 0, 4.3, 0), box(0.03, 1.6, 0.03, M.iron, -1.55, 3.5, 0), box(0.03, 1.6, 0.03, M.iron, 1.55, 3.5, 0), cyl(0.6, 0.5, 0.08, M.brass, -1.55, 2.6, 0, 14), cyl(0.6, 0.5, 0.08, M.brass, 1.55, 2.6, 0, 14)]);
  if (o.t === 'forge') { grp(x, y, z, a, [box(1.8, 1, 1.3, M.stone, 0, 0.5, 0), box(1.1, 0.1, 0.8, M.eFire, 0, 1.03, 0), cut ? null : box(2, 1.1, 1.5, M.stone, 0, 2.7, 0), cut ? null : box(0.7, 2, 0.7, M.stone, 0, 4, 0)]); light(x, y + 1.6, z, 'fire', 1.3, 13, true); }
  if (o.t === 'anvil') grp(x, y, z, a, [box(0.5, 0.6, 0.38, M.wood, 0, 0.3, 0), box(0.75, 0.22, 0.26, M.iron, 0, 0.71, 0)]);
  if (o.t === 'counter') grp(x, y, z, a, [box(o.w, 1, 0.6, M.wood, 0, 0.5, 0), box(0.18, 0.24, 0.18, M.eBlue, -0.5, 1.12, 0), box(0.18, 0.3, 0.18, M.eFire, 0.3, 1.15, 0)]);
  if (o.t === 'altar') grp(x, y, z, a, [box(2, 0.3, 1.3, M.stone, 0, 0.15, 0), box(1.7, 0.9, 0.8, M.pale, 0, 0.75, 0), box(0.12, 1.5, 0.12, M.brass, 0, 1.95, 0), box(0.7, 0.12, 0.12, M.brass, 0, 2.3, 0), ball(0.07, M.eFire, -0.6, 1.3, 0), ball(0.07, M.eFire, 0.6, 1.3, 0)]);
  // зеркало в игре ставит HubSceneBuilder (MirrorComponent) по месту и повороту из выгрузки; меши — только для страницы
  if (o.t === 'mirror') grp(x, y, z, a, [box(0.95, 2, 0.07, M.wood, 0, 1.05, 0.035, { skip: 1 }), box(0.78, 1.8, 0.02, M.eMirror, 0, 1.05, 0.075, { skip: 1 })]);
  if (o.t === 'deck') grp(x, y, z, a, [box(2.4, 0.12, 2.2, M.wood, 0, 1.2, 0), box(0.1, 1, 0.1, M.iron, -1.1, 1.7, 1), box(0.1, 1, 0.1, M.iron, 1.1, 1.7, 1)]);
  if (o.t === 'anchor') anchor(x, y, z, o.dim);
  if (o.t === 'pit') {
    const r = o.r, b = RISE, tube = (rad, h, m, yc, u) => root.add(mk(new THREE.CylinderGeometry(rad, rad, h, 32, 1, true), m, x, yc, z, u));
    tube(r, 40, M.rock, -20, { inv: 1, nc: 1 }); tube(r + 0.35, 1 + b, M.stoneD, (1 + b) / 2); tube(r, 1 + b, M.stoneD, (1 + b) / 2, { inv: 1, nc: 1 });
    root.add(turn(mk(new THREE.RingGeometry(r, r + 0.35, 32), M.stoneD, x, 1 + b, z), 'x', -Math.PI / 2));
    [-4, -9, -16, -26].forEach((d, i) => root.add(turn(mk(new THREE.CircleGeometry(r, 32), M['pit' + i], x, d, z, { nc: 1 }), 'x', -Math.PI / 2)));
  }
  if (o.t === 'wheel') { if (cut) return; const L = o.y + 14;
    grp(x, o.y, z, 0, [turn(mk(new THREE.TorusGeometry(3.4, 0.22, 6, 20), M.wood, 0, 0, 0, { nc: 1 }), 'y', Math.PI / 2), box(0.3, 6.8, 0.3, M.wood), turn(box(0.3, 6.8, 0.3, M.wood), 'x', Math.PI / 2), box(2 * DA + 0.4, 0.5, 0.5, M.wood),
      box(0.07, L, 0.07, M.dark, 0, -L / 2, 3.4, { nc: 1 }), box(0.07, L, 0.07, M.dark, 0, -L / 2, -3.4, { nc: 1 })]); }
}

// ───────── выгрузка в игру ─────────
// Координаты Unity: x — восток, z — север, то есть −z плана. Меш — куб, цилиндр, шар или сырая сетка; материал — имя и цвет (у текстуры средний);
// огни в единицах макета (1 = настенный факел); метки ID на полу; точки появления; рамка фехтовального зала; место зеркала. Читает HubBlockoutBuilder.
function exportJson() {
  scene.updateMatrixWorld(true);
  const r3 = v => +v.toFixed(3), r4 = v => +v.toFixed(4), U = (x, y, z) => [r3(x), r3(y), r3(-z)], rgb = c => [c.r, c.g, c.b];
  const avg = m => { if (!m.map) return [1, 1, 1]; const im = m.map.image, d = im.getContext('2d').getImageData(0, 0, im.width, im.height).data, s = [0, 0, 0]; for (let i = 0; i < d.length; i += 4) for (let c = 0; c < 3; c++) s[c] += d[i + c]; return s.map(v => v / (d.length / 4) / 255); };
  const mats = {}, geos = [], meshes = [], lights = [], P3 = new THREE.Vector3(), Q4 = new THREE.Quaternion(), S3 = new THREE.Vector3();
  const mid = m => { if (!mats[m.name]) { const a = avg(m); mats[m.name] = { c: rgb(m.color).map((v, k) => r3(v * a[k])), glow: +!!m.isMeshBasicMaterial, metal: m.userData.metal || 0, rough: r3(1 - (m.shininess || 0) / 100), a: m.transparent ? m.opacity : 1, ds: +(m.side === THREE.DoubleSide) }; } return m.name; };
  root.traverse(o => {
    if (o.isPointLight) { o.getWorldPosition(P3); lights.push({ t: o.userData.t, p: U(P3.x, P3.y, P3.z), c: rgb(o.color).map(r3), i: o.userData.i, d: o.distance, f: o.userData.f }); }
    if (!o.isMesh || o.userData.skip) return;
    o.matrixWorld.decompose(P3, Q4, S3); const g = o.geometry, gp = g.parameters || {}, e = { t: o.userData.t, m: mid(o.material), p: U(P3.x, P3.y, P3.z), q: [r4(-Q4.x), r4(-Q4.y), r4(Q4.z), r4(Q4.w)] }; let s = [S3.x, S3.y, S3.z];
    if (g.type === 'BoxGeometry') { e.k = 'box'; s = [s[0] * gp.width, s[1] * gp.height, s[2] * gp.depth]; }
    else if (g.type === 'CylinderGeometry' && gp.radiusTop === gp.radiusBottom && !gp.openEnded) { e.k = 'cyl'; s = [s[0] * gp.radiusTop * 2, s[1] * gp.height / 2, s[2] * gp.radiusTop * 2]; }
    else if (g.type === 'SphereGeometry') { e.k = 'sph'; s = s.map(v => v * gp.radius * 2); }
    else { e.k = 'raw'; e.g = geos.length; const a = g.attributes.position, v = [], ix = g.index ? [...g.index.array] : [...Array(a.count).keys()]; for (let i = 0; i < a.count; i++) v.push(...U(a.getX(i), a.getY(i), a.getZ(i)));
      // отражение по z выворачивает треугольники: обход меняется, чтобы лицо осталось лицом; у inv остаётся вывернутым
      if (!o.userData.inv) for (let i = 0; i < ix.length; i += 3) [ix[i + 1], ix[i + 2]] = [ix[i + 2], ix[i + 1]];
      geos.push({ v, i: ix, flat: +(!g.index || !!o.userData.flat) }); }
    if (o.userData.nc) e.nc = 1;
    e.s = s.map(r3); meshes.push(e);
  });
  const markers = Object.keys(V.st).map(id => { const q = V.st[id]; return { id, n: ST[id].n, p: U(q[0], gy(q[0], q[1]), q[1]), yaw: r3(180 - q[2]) }; })
    .concat(V.props.map(o => ({ id: o.id, n: o.n, p: U(o.x, gy(o.x, o.z), o.z), yaw: r3(180 - (o.a || 0)) })));
  const spawns = Object.keys(V.spawns).map(id => { const q = V.spawns[id]; return { id, p: U(q[0], gy(q[0], q[1]), q[1]), yaw: r3(Math.atan2(q[2] - q[0], q[1] - q[3]) * 180 / Math.PI) }; });
  const ff = V.rooms.find(r => r.ff), mid4 = k => ff.p.reduce((s, q) => s + q[k], 0) / 4, mir = V.props.find(o => o.t === 'mirror');
  const pre = document.createElement('pre'); pre.id = 'export';
  pre.textContent = JSON.stringify({ meshes, geos, mats: Object.entries(mats).map(([n, m]) => ({ n, ...m })), lights, markers, spawns,
    hall: { p: U(mid4(0), ff.y || 0, mid4(1)), yaw: ff.at, s: [ff.w, ff.h, ff.d] }, mirror: { p: U(mir.x, gy(mir.x, mir.z), mir.z), yaw: r3(180 - mir.a) } });
  document.body.append(pre);
}

function frame() {
  const cv = $('#gl'), w = cv.clientWidth, h = cv.clientHeight; if (!w) return;
  if (cv.width !== w || cv.height !== h) { R.setSize(w, h, false); cam.aspect = w / h; cam.updateProjectionMatrix(); }
  if (mode === 'cut') { const y = orbit.yaw * Math.PI / 180, p = orbit.pitch * Math.PI / 180; cam.position.set(orbit.c[0] + orbit.dist * Math.sin(y) * Math.cos(p), orbit.dist * Math.sin(p), orbit.c[1] + orbit.dist * Math.cos(y) * Math.cos(p)); cam.rotation.set(0, 0, 0); cam.lookAt(orbit.c[0], 0, orbit.c[1]); }
  else if (mode === 'tour') LIVE.tour(tour, cam);
  else { cam.position.set(walk.x, walk.y + 1.7, walk.z); cam.rotation.set(walk.pitch * Math.PI / 180, walk.yaw * Math.PI / 180, 0); }
  if (live) LIVE.render(R, scene, cam, w, h); else R.render(scene, cam);
}
function tick(t) {
  requestAnimationFrame(tick);
  const dt = Math.min(0.05, (t - (tick.t || t)) / 1000); tick.t = t;
  if (mode === 'walk') {
    const f = (keys.KeyW || keys.ArrowUp ? 1 : 0) - (keys.KeyS || keys.ArrowDown ? 1 : 0), s = (keys.KeyD || keys.ArrowRight ? 1 : 0) - (keys.KeyA || keys.ArrowLeft ? 1 : 0);
    if (f || s) { const y = walk.yaw * Math.PI / 180, sp = (keys.ShiftLeft ? 7 : 3.6) * dt / Math.hypot(f, s), dx = (-Math.sin(y) * f + Math.cos(y) * s) * sp, dz = (-Math.cos(y) * f - Math.sin(y) * s) * sp;
      if (free(walk.x + dx, walk.z + dz, 0.45)) { walk.x += dx; walk.z += dz; } else if (free(walk.x + dx, walk.z, 0.45)) walk.x += dx; else if (free(walk.x, walk.z + dz, 0.45)) walk.z += dz; }
    const g = groundY(walk.x, walk.z); if (g !== null) walk.y += (g - walk.y) * Math.min(1, dt * 12);
    if (!HASH.full && !live) flick.forEach(q => { q[0].intensity = q[1] * (0.9 + 0.1 * Math.sin(t / 90 + q[2]) * Math.sin(t / 37 + q[2] * 2)); });
    $('#pos').textContent = `#m=walk&at=${walk.x.toFixed(1)},${walk.z.toFixed(1)},${Math.round(walk.yaw)},${Math.round(walk.pitch)}`;
  }
  if (live) { tour += dt; LIVE.tick(t, dt); }
  frame();
}
function setMode(m) {
  mode = m; document.querySelectorAll('#modes button[data-m]').forEach(b => b.classList.toggle('on', b.dataset.m === m));
  $('#hint').textContent = m === 'cut' ? 'Разрез на 2,7 м: тяните мышью — поворот, колесо — масштаб' : m === 'tour' ? 'Облёт зала: камера идёт сама. Звук — кнопка справа вверху' : 'Прогулка: щёлкните по виду, мышь — взгляд, WASD — ход, Shift — бег, F — на весь экран, Esc — отпустить мышь';
  $('#pos').textContent = ''; build();
}
function tables() {
  const m = check(), row = (id, n, d) => `<tr><td style="color:${GC[id[0]] || '#8d8a82'}"><b>${id}</b></td><td>${n}</td><td>${d || ''}</td></tr>`;
  $('#stations').innerHTML = Object.keys(ST).map(id => row(id, ST[id].n, ST[id].d)).join('');
  $('#elements').innerHTML = V.rooms.map(r => row(r.id, r.n, `комната, высота ${r.h} м${r.dome ? `, над ней барабан с окнами до ${r.drum} м и свод до ${r.drum + r.dome} м` : ''}${r.y ? `; пол +${r.y} м` : ''}${r.ff ? '; зона friendly fire' : ''}`)).join('') + V.props.filter(o => !/\.[2-9]$/.test(o.id) || o.t !== 'torch' || !o.id.startsWith('B5')).map(o => row(o.id.replace(/^B5\.1$/, 'B5.1–8'), o.n, o.d)).join('');
  $('#livelist').innerHTML = window.LIVE ? LIVE.ITEMS.map(i => row(i[0], i[1], i[2])).join('') : '';
  $('#routes').innerHTML = `<p>${ROUTES.map((r, i) => `${r[2]}: <b>${Math.round(m.routes[i])} м</b>`).join(' · ')} · Полный круг между рейдами: <b>${Math.round(m.loop)} м</b></p>
    <p class="dim">Габарит ${Math.round(m.size[0])} × ${Math.round(m.size[1])} м. Проверка: ${m.bad.length ? '<span class="err">' + m.bad.join('; ') + '</span>' : 'все станции достижимы от G2, точки появления свободны'}${m.leak ? ', <span class="err">выход за контур: ' + m.leak + '</span>' : ', выхода за контур нет'}.</p>`;
}

function init() {
  if (HASH.exportlive) { LIVE.dumping = 1; mode = 'walk'; }
  mats(); MB = M;
  const cv = $('#gl'); R = new THREE.WebGLRenderer({ canvas: cv, antialias: true, preserveDrawingBuffer: true }); R.setPixelRatio(1);
  scene = new THREE.Scene(); scene.background = new THREE.Color(0x050608); cam = new THREE.PerspectiveCamera(70, 1, 0.08, 500); cam.rotation.order = 'YXZ';
  $('#modes').onclick = e => { const b = e.target.closest('button'); if (!b) return; if (b.dataset.m) setMode(b.dataset.m); else { labelsOn = !labelsOn; b.classList.toggle('on', labelsOn); root.traverse(o => { if (o.userData.label) o.visible = labelsOn; }); } };
  $('#livebar').onclick = async e => { const b = e.target.closest('button'); if (!b) return;
    if (b.id === 'livebtn') { live = !live; if (!live) { LIVE.off(R, scene); $('#sndbtn').classList.remove('on'); scene.background = new THREE.Color(0x050608); cam.rotation.z = 0; } b.classList.toggle('on', live); CI = CH = null; tables(); plan(); setMode(!live && mode === 'tour' ? 'walk' : mode); }
    if (b.id === 'sndbtn' && live) { b.textContent = 'Звук…'; b.classList.toggle('on', await LIVE.sound.toggle()); b.textContent = 'Звук'; }
    if (b.id === 'quakebtn' && live) LIVE.shake(); };
  $('#livebtn').classList.toggle('on', live);
  const fs = () => document.fullscreenElement ? document.exitFullscreen() : $('#glpane').requestFullscreen();
  $('#fsbtn').onclick = e => { fs(); e.currentTarget.blur(); };
  document.addEventListener('fullscreenchange', () => $('#fsbtn').classList.toggle('on', !!document.fullscreenElement));
  let drag = null;
  cv.onmousedown = e => { if (mode === 'walk' && cv.requestPointerLock) cv.requestPointerLock(); drag = [e.clientX, e.clientY]; };
  addEventListener('mouseup', () => drag = null);
  addEventListener('mousemove', e => {
    const locked = document.pointerLockElement === cv; if (!drag && !locked) return;
    const dx = locked ? e.movementX : e.clientX - drag[0], dy = locked ? e.movementY : e.clientY - drag[1]; if (!locked) drag = [e.clientX, e.clientY];
    if (mode === 'cut') { orbit.yaw -= dx * 0.4; orbit.pitch = Math.max(12, Math.min(89, orbit.pitch + dy * 0.3)); } else { walk.yaw -= dx * 0.18; walk.pitch = Math.max(-80, Math.min(80, walk.pitch - dy * 0.18)); }
  });
  cv.addEventListener('wheel', e => { if (mode === 'cut') { orbit.dist = Math.max(12, Math.min(160, orbit.dist * (e.deltaY > 0 ? 1.1 : 0.9))); e.preventDefault(); } }, { passive: false });
  addEventListener('blur', () => { for (const k in keys) keys[k] = 0; });
  addEventListener('keydown', e => { keys[e.code] = 1; if (e.code === 'KeyF' && !e.repeat && !e.ctrlKey) fs(); if (mode === 'walk' && document.pointerLockElement === cv && /^Arrow|Space/.test(e.code)) e.preventDefault(); });
  addEventListener('keyup', e => keys[e.code] = 0);
  if (HASH.full) document.body.classList.add('full');
  $('#idbtn').classList.toggle('on', labelsOn);
  const b = bbox(); orbit.c = [(b[0] + b[2]) / 2, (b[1] + b[3]) / 2]; orbit.dist = Math.max(b[2] - b[0], b[3] - b[1]) * 0.95; orbit.yaw = V.view[0]; orbit.pitch = V.view[1];
  const at = HASH.at ? HASH.at.split(',').map(Number) : V.start; Object.assign(walk, { x: at[0], z: at[1], yaw: at[2] || 0, pitch: at[3] || 0, y: gy(at[0], at[1]) });
  if (live && HASH.t) { LIVE.time = +HASH.t; tour = +HASH.t; }
  if (live && HASH.quake) LIVE.shake();
  tables(); plan(); setMode(mode);
  if (EXPORT) exportJson();
  if (HASH.check) { const m = check(); document.title = `CHECK bad=[${m.bad.join('|')}] leak=${m.leak} size=${m.size.map(Math.round).join('x')} routes=${m.routes.map(Math.round).join(',')} loop=${Math.round(m.loop)}${live ? ' clash=[' + LIVE.clashes().join('|') + ']' : ''}`; }
  requestAnimationFrame(tick);
}
try { init(); } catch (e) { document.title = 'ERROR ' + e.message + ' @' + (e.stack || '').split('\n')[1]; throw e; }
})();
