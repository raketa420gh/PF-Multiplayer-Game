// План (SVG), 3D-разрез и прогулка по вариантам из variants.js; проверка достижимости станций и длины маршрутов.
// Хэш: #v=1..4 & m=cut|walk & at=x,z,yaw,pitch & full (только 3D) & check (итог проверки в title).
'use strict';
(() => {
const $ = s => document.querySelector(s);
const HASH = {}; location.hash.slice(1).split('&').forEach(s => { const [k, val] = s.split('='); if (k) HASH[k] = val === undefined ? '1' : val; });
const GC = { A: '#5fa8ff', B: '#e8a23c', C: '#d4b25e', D: '#e6dfcc', E: '#e0604a', F: '#86c070', G: '#aab3bd', M: '#f4f1e8' };
const ROUTES = [['G2', 'A3', 'Прибытие → спуск'], ['F1', 'A3', 'Койка → спуск'], ['A4', 'C1.1', 'Из рейда → скупка'], ['A4', 'F2', 'Из рейда → сундук'], ['D2', 'A3', 'Лазарет → спуск']];
const LOOP = ['A4', 'C1.1', 'F2', 'C3.4', 'M2', 'C4.1', 'M4', 'E7', 'A3'];

// ───────── геометрия ─────────
const polyOf = r => r.p || [[r.r[0], r.r[1]], [r.r[0] + r.r[2], r.r[1]], [r.r[0] + r.r[2], r.r[1] + r.r[3]], [r.r[0], r.r[1] + r.r[3]]];
const inPoly = (p, x, z) => { let c = false; for (let i = 0, j = p.length - 1; i < p.length; j = i++) if ((p[i][1] > z) !== (p[j][1] > z) && x < (p[j][0] - p[i][0]) * (z - p[i][1]) / (p[j][1] - p[i][1]) + p[i][0]) c = !c; return c; };
const segDist = (x, z, a, b) => { const dx = b[0] - a[0], dz = b[1] - a[1], t = Math.max(0, Math.min(1, ((x - a[0]) * dx + (z - a[1]) * dz) / (dx * dx + dz * dz || 1))); return Math.hypot(x - a[0] - dx * t, z - a[1] - dz * t); };
const crosses = (p, q, a, b) => { const d = (q[0] - p[0]) * (b[1] - a[1]) - (q[1] - p[1]) * (b[0] - a[0]); if (Math.abs(d) < 1e-9) return false; const t = ((a[0] - p[0]) * (b[1] - a[1]) - (a[1] - p[1]) * (b[0] - a[0])) / d, u = ((a[0] - p[0]) * (q[1] - p[1]) - (a[1] - p[1]) * (q[0] - p[0])) / d; return t > 0 && t < 0.93 && u >= 0 && u <= 1; };
const floorY = (r, z) => r.ramp ? r.ramp[0] + (r.ramp[1] - r.ramp[0]) * (r.r[1] + r.r[3] - z) / r.r[3] : (r.y || 0);
const baseY = r => r.ramp ? Math.min(r.ramp[0], r.ramp[1]) : (r.y || 0);
function groundY(v, x, z) { for (let i = v.rooms.length - 1; i >= 0; i--) { const r = v.rooms[i]; if (r.k !== 'fence' && inPoly(polyOf(r), x, z)) return floorY(r, z); } return null; }
function bbox(v) { const b = [1e9, 1e9, -1e9, -1e9]; v.rooms.forEach(r => polyOf(r).forEach(p => { b[0] = Math.min(b[0], p[0]); b[1] = Math.min(b[1], p[1]); b[2] = Math.max(b[2], p[0]); b[3] = Math.max(b[3], p[1]); })); return b; }

// Стены: каждое ребро комнаты режется проёмами (doors) и окнами-прилавками (wins).
function pieces(v) {
  if (v._pc) return v._pc;
  const out = [];
  v.rooms.forEach((r, ri) => { const p = polyOf(r); p.forEach((a, i) => {
    const b = p[(i + 1) % p.length], L = Math.hypot(b[0] - a[0], b[1] - a[1]), ux = (b[0] - a[0]) / L, uz = (b[1] - a[1]) / L, cuts = [];
    const add = (list, kind) => list.forEach(o => { const t = (o[0] - a[0]) * ux + (o[1] - a[1]) * uz, d = Math.abs((o[0] - a[0]) * uz - (o[1] - a[1]) * ux); if (d < 0.3 && t > 0.2 && t < L - 0.2) cuts.push([Math.max(0, t - o[2] / 2), Math.min(L, t + o[2] / 2), kind]); });
    add(v.doors, 'door'); add(v.wins, 'win'); cuts.sort((m, n) => m[0] - n[0]);
    const ek = r.ek ? r.ek[i] : null; let t0 = 0;
    const push = (s, e, kind) => { if (e - s > 0.02) out.push({ a: [a[0] + ux * s, a[1] + uz * s], b: [a[0] + ux * e, a[1] + uz * e], kind, r, ri, ek, ea: s === 0, eb: e === L }); };
    cuts.forEach(c => { push(t0, c[0], 'wall'); push(c[0], c[1], c[2]); t0 = c[1]; }); push(t0, L, 'wall');
  }); });
  return v._pc = out;
}
const BR = { pillar: 0.75, scales: 1.1, tent: 1.7, forge: 1, altar: 0.9, stall: 1.3, anvil: 0.5, cart: 0.9 };
function circles(v) {
  if (v._ci) return v._ci;
  const c = [];
  v.props.forEach(o => { const r = o.t === 'stalag' ? o.r : o.t === 'pit' ? o.r + 0.4 : o.t === 'anchor' ? 0.6 : BR[o.t]; if (r) c.push([o.x, o.z, r]); });
  for (const id in v.st) { const t = ST[id].t, s = v.st[id], r = t === 'fire' ? 0.8 : t === 'anchor' ? 0.6 : t === 'dummy' ? 0.45 : 0; if (r) c.push([s[0], s[1], r]); }
  return v._ci = c;
}
function free(v, x, z, rad) {
  for (const s of pieces(v)) if (s.kind !== 'door' && segDist(x, z, s.a, s.b) < rad) return false;
  for (const c of circles(v)) if (Math.hypot(x - c[0], z - c[1]) < c[2] + rad - 0.15) return false;

  return true;
}

// ───────── проверка: сетка 0,5 м, Дейкстра от места прибытия ─────────
function grid(v) {
  const b = bbox(v), S = 0.5, x0 = b[0] - 1, z0 = b[1] - 1, nx = Math.ceil((b[2] - b[0] + 2) / S) + 1, nz = Math.ceil((b[3] - b[1] + 2) / S) + 1, ok = new Uint8Array(nx * nz);
  for (let j = 0; j < nz; j++) for (let i = 0; i < nx; i++) ok[j * nx + i] = free(v, x0 + i * S, z0 + j * S, 0.45) ? 1 : 0;

  return { S, x0, z0, nx, nz, ok, cell: (x, z) => Math.round((z - z0) / S) * nx + Math.round((x - x0) / S), pos: k => [x0 + (k % nx) * S, z0 + Math.floor(k / nx) * S] };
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
function check(v) {
  if (v.m) return v.m;
  const g = grid(v), walls = pieces(v).filter(s => s.kind === 'wall' && s.r.k !== 'fence'), near = (x, z) => { let best = -1, bd = 1e9; for (let k = 0; k < g.ok.length; k++) if (g.ok[k]) { const p = g.pos(k), dd = Math.hypot(p[0] - x, p[1] - z); if (dd < bd) { bd = dd; best = k; } } return best; };
  const d0 = dijkstra(g, near(v.st.G2[0], v.st.G2[1])), acc = {}, bad = [];
  let leak = 0; for (let k = 0; k < d0.length; k++) if (d0[k] < Infinity) { const p = g.pos(k); if (groundY(v, p[0], p[1]) === null) leak++; }
  for (const id in ST) {
    if (!v.st[id]) { bad.push(id + ': нет'); continue; }
    if (ST[id].skip) continue;
    const s = v.st[id]; let best = -1, bd = 2.6;
    for (let k = 0; k < d0.length; k++) if (d0[k] < Infinity) { const p = g.pos(k), dd = Math.hypot(p[0] - s[0], p[1] - s[1]); if (dd < bd && !walls.some(w => crosses(p, s, w.a, w.b))) { bd = dd; best = k; } }
    if (best < 0) bad.push(id + ': не достать'); else acc[id] = best;
  }
  const dist = {}, from = id => dist[id] || (dist[id] = dijkstra(g, acc[id])), len = (a, b) => acc[a] === undefined || acc[b] === undefined ? NaN : from(a)[acc[b]];
  const b = bbox(v);

  return v.m = { bad, leak, size: [b[2] - b[0], b[3] - b[1]], routes: ROUTES.map(r => len(r[0], r[1])), loop: LOOP.slice(1).reduce((s, id, i) => s + len(LOOP[i], id), 0) };
}

// ───────── план ─────────
function plan(v) {
  const b = bbox(v), pad = 3.5, f = n => +n.toFixed(2), P = p => p.map(q => f(q[0]) + ',' + f(q[1])).join(' ');
  let s = '';
  v.rooms.forEach(r => { const p = polyOf(r), fill = r.k === 'rock' ? '#26221f' : r.k === 'wood' ? '#3a2d20' : r.k === 'fence' ? 'none' : r.ramp ? 'url(#steps)' : r.y ? '#1f2530' : '#2d2c30';
    s += `<polygon points="${P(p)}" fill="${fill}"/>`; if (r.ff) s += `<polygon points="${P(p)}" fill="#e0604a" opacity=".1"/>`;
    if (r.hole) s += `<circle cx="${r.hole[0]}" cy="${r.hole[1]}" r="${r.hole[2]}" fill="#07090d" stroke="#5fa8ff" stroke-width=".25"/>`; });
  pieces(v).forEach(c => { const fence = c.r.k === 'fence', col = c.ek === 'p' ? '#a8804a' : c.ek === 'r' || (c.r.k === 'rock' && c.ek !== 's') ? '#6f665c' : c.r.k === 'wood' || fence ? '#a8804a' : '#d6cdb9';
    if (c.kind === 'wall') s += `<line x1="${f(c.a[0])}" y1="${f(c.a[1])}" x2="${f(c.b[0])}" y2="${f(c.b[1])}" stroke="${col}" stroke-width="${fence ? 0.18 : c.ek === 'r' || c.r.k === 'rock' && !c.ek ? 0.9 : 0.5}" stroke-linecap="square"/>`;
    if (c.kind === 'win') s += `<line x1="${f(c.a[0])}" y1="${f(c.a[1])}" x2="${f(c.b[0])}" y2="${f(c.b[1])}" stroke="#d4b25e" stroke-width=".7" stroke-dasharray=".35 .2"/>`; });
  v.props.forEach(o => {
    if (o.t === 'pillar') s += `<circle cx="${o.x}" cy="${o.z}" r=".6" fill="#d6cdb9"/>`;
    if (o.t === 'stalag') s += `<circle cx="${o.x}" cy="${o.z}" r="${o.r}" fill="#6f665c"/>`;
    if (o.t === 'tent') s += `<polygon points="${P([[o.x, o.z - 1.7], [o.x + 1.6, o.z + 1.2], [o.x - 1.6, o.z + 1.2]])}" fill="#7a6a4c" stroke="#a8946a" stroke-width=".12"/>`;
    if (o.t === 'awning') s += `<rect x="${o.x - o.w / 2}" y="${o.z - o.d / 2}" width="${o.w}" height="${o.d}" fill="#7a6a4c" opacity=".35" stroke="#a8946a" stroke-width=".12" stroke-dasharray=".4 .3"/>`;
    if (o.t === 'scales') s += `<circle cx="${o.x}" cy="${o.z}" r="1.1" fill="none" stroke="#d4b25e" stroke-width=".2"/><line x1="${o.x - 1.4}" y1="${o.z}" x2="${o.x + 1.4}" y2="${o.z}" stroke="#d4b25e" stroke-width=".2"/>`;
    if (o.t === 'forge') s += `<rect x="${o.x - 0.8}" y="${o.z - 0.8}" width="1.6" height="1.6" fill="#b0432a"/>`;
    if (o.t === 'altar') s += `<rect x="${o.x - 0.5}" y="${o.z - 0.9}" width="1" height="1.8" fill="#e6dfcc"/>`;
    if (o.t === 'stall') s += `<rect x="${o.x - 1.3}" y="${o.z - 1.3}" width="2.6" height="2.6" fill="#7a6a4c" opacity=".5" stroke="#d4b25e" stroke-width=".12"/>`;
    if (o.t === 'rails') s += `<polyline points="${P(o.pts)}" fill="none" stroke="#8a8f96" stroke-width=".5" stroke-dasharray=".25 .5"/>`;
    if (o.t === 'glass') s += `<circle cx="${o.x}" cy="${o.z}" r=".5" fill="${o.c === 'cold' ? '#dfe9ff' : '#b78cff'}"/>`;
    if (o.t === 'anchor') s += `<circle cx="${o.x}" cy="${o.z}" r=".55" fill="none" stroke="#5fa8ff" stroke-width=".2"/>`;
  });
  v.rooms.forEach(r => { const p = polyOf(r), cx = p.reduce((a, q) => a + q[0], 0) / p.length, cz = p.reduce((a, q) => a + q[1], 0) / p.length, big = (Math.max(...p.map(q => q[0])) - Math.min(...p.map(q => q[0]))) > 9;
    s += `<text x="${f(cx)}" y="${f(cz + 0.4)}" class="rn room" font-size="${big ? 1.25 : 0.8}">${r.n}${r.ff ? ' · FF' : ''}</text>`; });
  const K = Math.max(1, Math.max(b[2] - b[0], b[3] - b[1]) / 42);
  for (const id in v.st) { const q = v.st[id], t = ST[id], col = GC[id[0]]; let up = true;
    if (t.t === 'npc') { let bd = 1e9; for (const o in v.st) { const w = v.st[o], d = Math.hypot(w[0] - q[0], w[1] - q[1]); if (o !== id && d < bd) { bd = d; up = w[1] > q[1] + 0.3; } } }
    if (t.t === 'zone') { s += `<circle cx="${q[0]}" cy="${q[1]}" r="${q[3]}" fill="${col}" opacity=".12"/><circle cx="${q[0]}" cy="${q[1]}" r="${q[3]}" fill="none" stroke="${col}" stroke-width=".15" stroke-dasharray=".5 .3"/>`; }
    s += `<g><title>${id} — ${t.n}: ${t.d}</title><circle cx="${q[0]}" cy="${q[1]}" r="${f((t.t === 'npc' ? 0.42 : 0.5) * K)}" fill="${t.t === 'npc' ? '#17181b' : col}" stroke="${col}" stroke-width=".16"/><text x="${q[0]}" y="${f(q[1] + (up ? -0.75 : 1.45) * K)}" class="sid" style="font-size:${f(0.95 * K)}px" fill="${col}">${id}</text></g>`; }
  const x1 = b[2] + pad - 13, y1 = b[3] + pad - 1.2;
  s += `<line x1="${x1}" y1="${y1}" x2="${x1 + 10}" y2="${y1}" stroke="#d6cdb9" stroke-width=".2"/><text x="${x1 + 5}" y="${y1 - 0.5}" class="rn" font-size="${f(0.9 * K)}">10 м</text>`;
  s += `<text x="${b[0] - pad + 1.2}" y="${b[1] - pad + 2.2}" class="rn" font-size="${f(1.1 * K)}" style="text-anchor:start">↑ вглубь горы</text><text x="${b[0] - pad + 1.2}" y="${b[3] + pad - 1}" class="rn" font-size="${f(1.1 * K)}" style="text-anchor:start">↓ долина</text>`;
  const svg = $('#plan'); svg.setAttribute('viewBox', `${b[0] - pad} ${b[1] - pad} ${b[2] - b[0] + pad * 2} ${b[3] - b[1] + pad * 2}`);
  svg.innerHTML = '<defs><pattern id="steps" width="1" height=".7" patternUnits="userSpaceOnUse"><rect width="1" height=".7" fill="#2d2c30"/><line x1="0" y1="0" x2="1" y2="0" stroke="#6b6860" stroke-width=".12"/></pattern></defs>' + s;
}

// ───────── 3D ─────────
let R, scene, cam, root, M, cur, mode = HASH.m === 'walk' ? 'walk' : 'cut', flick = [], labelsOn = true;
const orbit = { yaw: 35, pitch: 55, dist: 60, c: [0, 0] }, walk = { x: 0, z: 0, y: 0, yaw: 0, pitch: 0 }, keys = {};
const LC = { fire: 0xff7a30, warm: 0xffa050, candle: 0xffc890, blue: 0x5fa8ff, cold: 0xcfe0ff, glass: 0xb78cff };
function rnd(seed) { let a = seed; return () => { a |= 0; a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; }
function tex(draw) { const c = document.createElement('canvas'); c.width = c.height = 256; draw(c.getContext('2d'), rnd(7)); const t = new THREE.CanvasTexture(c); t.wrapS = t.wrapT = THREE.RepeatWrapping; t.anisotropy = 4; return t; }
const shade = (g, r, base, amp) => { const k = base + (r() - 0.5) * amp; g.fillStyle = `rgb(${k * 1.04 | 0},${k | 0},${k * 0.94 | 0})`; };
function mats() {
  const blocks = (bw, bh, base, amp, warm) => tex((g, r) => { g.fillStyle = '#2a2724'; g.fillRect(0, 0, 256, 256); for (let y = 0, row = 0; y < 256; y += bh, row++) for (let x = -bw; x < 256; x += bw) { shade(g, r, base, amp); if (warm) g.fillStyle = `rgb(${base + 14 + r() * amp | 0},${base + r() * amp | 0},${base - 16 + r() * amp | 0})`; g.fillRect(x + (row % 2 ? bw / 2 : 0) + 2, y + 2, bw - 3, bh - 3); } });
  const noise = (base, amp, n, tint) => tex((g, r) => { g.fillStyle = `rgb(${base * tint[0] | 0},${base * tint[1] | 0},${base * tint[2] | 0})`; g.fillRect(0, 0, 256, 256); for (let i = 0; i < n; i++) { const k = base + (r() - 0.5) * amp; g.fillStyle = `rgba(${k * tint[0] | 0},${k * tint[1] | 0},${k * tint[2] | 0},.5)`; const s = 8 + r() * 34; g.beginPath(); g.ellipse(r() * 256, r() * 256, s, s * (0.4 + r() * 0.6), r() * 3, 0, 7); g.fill(); } });
  const planks = tex((g, r) => { for (let x = 0; x < 256; x += 32) { const k = 70 + r() * 30; g.fillStyle = `rgb(${k * 1.25 | 0},${k * 0.92 | 0},${k * 0.6 | 0})`; g.fillRect(x, 0, 31, 256); g.fillStyle = '#1c140c'; g.fillRect(x + 31, 0, 1, 256); } });
  const ph = (map, o) => new THREE.MeshPhongMaterial(Object.assign({ map, shininess: 4, specular: 0x111111 }, o)), flat = (color, o) => new THREE.MeshPhongMaterial(Object.assign({ color, shininess: 6, specular: 0x111111 }, o));
  const basic = (color, o) => new THREE.MeshBasicMaterial(Object.assign({ color, fog: false }, o));
  M = {
    stone: ph(blocks(128, 64, 118, 34)), ashlar: ph(blocks(128, 86, 142, 26, true)), rock: ph(noise(84, 50, 420, [1.02, 1, 0.97])), wood: ph(planks),
    flag: ph(blocks(86, 86, 92, 30), { side: THREE.DoubleSide }), earth: ph(noise(74, 34, 500, [1.12, 1, 0.84]), { side: THREE.DoubleSide }), boards: ph(planks, { side: THREE.DoubleSide, color: 0xb0a898 }),
    ceil: flat(0x2a2826, { side: THREE.DoubleSide }), cloth: flat(0x8a7650, { side: THREE.DoubleSide }), cloth2: flat(0x6e5a44, { side: THREE.DoubleSide }), iron: flat(0x4a4d52, { shininess: 30 }), brass: flat(0xb8923e, { shininess: 40 }),
    paper: flat(0xd9d0b8), pill: flat(0x8a857c), pale: flat(0xcfc8b6), skin: flat(0xc49a7a), robe: flat(0x6a4a30), nun: flat(0xd8d4c8), straw: flat(0xa8905a), dark: flat(0x15130f),
    eFire: basic(0xffa040), eBlue: basic(0x7fc0ff), eCold: basic(0xe4eeff, { side: THREE.DoubleSide }), eGlass: basic(0xb78cff, { side: THREE.DoubleSide }), eMirror: basic(0x556070),
  };
}
function box(w, h, d, m, x, y, z) {
  const g = new THREE.BoxGeometry(w, h, d), uv = g.attributes.uv, s = [[d, h], [d, h], [w, d], [w, d], [w, h], [w, h]];
  for (let k = 0; k < 24; k++) uv.setXY(k, uv.getX(k) * s[k >> 2][0] / 2, uv.getY(k) * s[k >> 2][1] / 2);
  const o = new THREE.Mesh(g, m); o.position.set(x || 0, y || 0, z || 0);

  return o;
}
const cyl = (r1, r2, h, m, x, y, z, seg) => { const o = new THREE.Mesh(new THREE.CylinderGeometry(r1, r2, h, seg || 10), m); o.position.set(x || 0, y || 0, z || 0); return o; };
const ball = (r, m, x, y, z) => { const o = new THREE.Mesh(new THREE.SphereGeometry(r, 10, 8), m); o.position.set(x, y, z); return o; };
const cone = (r, h, seg, m, x, y, z) => { const o = new THREE.Mesh(new THREE.ConeGeometry(r, h, seg), m); o.position.set(x, y, z); return o; };
function grp(x, y, z, a, kids) { const g = new THREE.Group(); g.position.set(x, y, z); g.rotation.y = (a || 0) * Math.PI / 180; kids.forEach(k => k && g.add(k)); root.add(g); return g; }
function flatMesh(p, y, m, hole) {
  const s = new THREE.Shape(p.map(q => new THREE.Vector2(q[0], q[1])));
  if (hole) { const h = new THREE.Path(); h.absarc(hole[0], hole[1], hole[2], 0, Math.PI * 2, true); s.holes.push(h); }
  const g = new THREE.ShapeGeometry(s, 32), uv = g.attributes.uv; for (let k = 0; k < uv.count; k++) uv.setXY(k, uv.getX(k) / 2, uv.getY(k) / 2);
  g.rotateX(Math.PI / 2); const o = new THREE.Mesh(g, m); o.position.y = y; root.add(o);
}
function light(x, y, z, c, i, d, fl) { const l = new THREE.PointLight(LC[c], i * (mode === 'cut' ? 0.55 : 1), d, 1.5); l.position.set(x, y, z); root.add(l); if (fl) flick.push([l, l.intensity, Math.random() * 9]); }
function label(id, x, y, z) {
  const c = document.createElement('canvas'); c.width = 160; c.height = 64; const g = c.getContext('2d'), col = GC[id[0]];
  g.fillStyle = 'rgba(8,9,11,.82)'; g.strokeStyle = col; g.lineWidth = 3; g.beginPath(); g.rect(3, 8, 154, 48); g.fill(); g.stroke();
  g.fillStyle = col; g.font = 'bold 34px Consolas,monospace'; g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillText(id, 80, 33);
  const s = new THREE.Sprite(new THREE.SpriteMaterial({ map: new THREE.CanvasTexture(c), depthTest: mode === 'walk', fog: false })); const k = mode === 'cut' ? 3 : 0.62;
  s.scale.set(k, k * 0.4, 1); s.position.set(x, y, z); s.userData.label = 1; s.visible = labelsOn; root.add(s);
}

function wallMat(c) { const k = c.ek === 's' ? 'stone' : c.ek === 'r' ? 'rock' : c.ek === 'p' ? 'wood' : c.r.k === 'fence' ? 'wood' : c.r.k || 'stone'; return M[k]; }
function slab(c, y0, y1, m, th, ext) {
  let a = c.a, b = c.b; const L0 = Math.hypot(b[0] - a[0], b[1] - a[1]), ux = (b[0] - a[0]) / L0, uz = (b[1] - a[1]) / L0;
  if (ext) { if (c.ea) a = [a[0] - ux * th / 2, a[1] - uz * th / 2]; if (c.eb) b = [b[0] + ux * th / 2, b[1] + uz * th / 2]; }
  if (y1 - y0 < 0.05) return;
  const L = Math.hypot(b[0] - a[0], b[1] - a[1]), o = box(L, y1 - y0, th, m, (a[0] + b[0]) / 2, (y0 + y1) / 2, (a[1] + b[1]) / 2); o.rotation.y = -Math.atan2(uz, ux); root.add(o);
}
function build(v) {
  if (root) scene.remove(root);
  root = new THREE.Group(); scene.add(root); flick = [];
  const cut = mode === 'cut', CUT = 2.7;
  scene.fog = cut ? null : new THREE.FogExp2(0x050608, 0.02);
  root.add(new THREE.AmbientLight(cut ? 0xb0b4c0 : 0x7080a0, cut ? 0.62 : 0.2));
  if (cut) { const d = new THREE.DirectionalLight(0xfff0dd, 0.5); d.position.set(30, 60, 20); root.add(d); }

  v.rooms.forEach((r, ri) => {
    const p = polyOf(r), y = baseY(r);
    if (r.k === 'fence') return;
    if (r.ramp) { const n = 14, run = r.r[3] / n; for (let i = 0; i < n; i++) { const top = r.ramp[0] + (r.ramp[1] - r.ramp[0]) * (i + 0.5) / n; root.add(box(r.r[2], 0.8, run, M.stone, r.r[0] + r.r[2] / 2, top - 0.4, r.r[1] + r.r[3] - (i + 0.5) * run)); } }
    else flatMesh(p, y + ri * 0.004, r.k === 'rock' ? M.earth : r.k === 'wood' ? M.boards : M.flag, r.hole);
    if (!cut) flatMesh(p, (r.ramp ? Math.max(...r.ramp) : y) + r.h - ri * 0.004, r.k === 'wood' ? M.boards : M.ceil);
  });
  pieces(v).forEach(c => {
    const r = c.r, fence = r.k === 'fence', th = fence ? 0.12 : 0.5 + c.ri * 0.014, y0 = fence ? groundY(v, (c.a[0] + c.b[0]) / 2, (c.a[1] + c.b[1]) / 2) || 0 : baseY(r), mz = (c.a[1] + c.b[1]) / 2, fy = fence ? y0 : floorY(r, mz);
    const full = r.ramp ? Math.max(...r.ramp) + r.h : y0 + r.h, top = fence ? y0 + r.h : c.ek === 'p' ? y0 + (cut ? CUT : 4.5) : cut ? Math.min(full, fy + CUT) : full, m = wallMat(c);
    if (c.kind === 'wall') { slab(c, y0, top, m, th, true);
      if (fence) return;
      if (c.ek === 'p' && !cut) { const L = Math.hypot(c.b[0] - c.a[0], c.b[1] - c.a[1]), g = new THREE.Mesh(new THREE.PlaneGeometry(L + 6, 5.5), M.eCold); g.position.set((c.a[0] + c.b[0]) / 2, y0 + 7.2, mz + 0.7); root.add(g); slab(c, y0 + 9.6, full, M.rock, 1.2, true); }
    } else if (c.kind === 'door') { const w = Math.hypot(c.b[0] - c.a[0], c.b[1] - c.a[1]), dh = w < 2 ? 2.3 : Math.min(3.4, r.h - 0.7); if (!cut && !fence) slab(c, fy + dh, full, m, th); }
    else { slab(c, y0, fy + 1, m, th); if (!cut) slab(c, fy + 2.3, full, m, th); slab(c, fy + 1, fy + 1.08, M.wood, 0.95); }
  });

  v.props.forEach(o => prop(v, o));
  for (const id in v.st) station(v, id);
  frame();
}
function station(v, id) {
  const q = v.st[id], t = ST[id].t, x = q[0], z = q[1], a = q[2], y = groundY(v, x, z) ?? groundY(v, x, z - 0.6) ?? groundY(v, x, z + 0.6) ?? 0, big = id === 'F3' ? 1.35 : 1;
  let top = 2.1;
  if (t === 'book') grp(x, y, z, a, [box(0.6, 1.05, 0.45, M.wood, 0, 0.52, 0), (() => { const b = box(0.72, 0.07, 0.52, M.paper, 0, 1.13, 0.02); b.rotation.x = 0.35; return b; })()]);
  if (t === 'board') grp(x, y, z, a, [box(0.1, 2.2, 0.1, M.wood, -0.85, 1.1, 0), box(0.1, 2.2, 0.1, M.wood, 0.85, 1.1, 0), box(1.8, 1.15, 0.07, M.wood, 0, 1.55, 0), box(0.34, 0.44, 0.02, M.paper, -0.45, 1.6, 0.05), box(0.3, 0.36, 0.02, M.paper, 0.1, 1.5, 0.05), box(0.3, 0.4, 0.02, M.paper, 0.55, 1.65, 0.05)]);
  if (t === 'fire') { grp(x, y, z, a, [cyl(0.65, 0.45, 0.5, M.iron, 0, 0.55, 0), cyl(0.08, 0.08, 0.4, M.iron, 0, 0.2, 0), cyl(0.55, 0.55, 0.1, M.eFire, 0, 0.82, 0), cone(0.34, 0.9, 6, M.eFire, 0, 1.3, 0)]); light(x, y + 1.9, z, 'fire', 1.5, 22, true); }
  if (t === 'npc') { const m = id === 'M4' ? M.nun : M.robe; grp(x, y, z, a, [cyl(0.26, 0.33, 1.45, m, 0, 0.72, 0), ball(0.16, M.skin, 0, 1.62, 0), box(0.62, 0.18, 0.3, m, 0, 1.32, 0)]); top = 2; }
  if (t === 'bed') grp(x, y, z, a, [box(0.95, 0.4, 2, M.wood, 0, 0.2, 0), box(0.9, 0.12, 1.45, id === 'D2' ? M.nun : M.cloth2, 0, 0.46, 0.25), box(0.6, 0.12, 0.36, M.pale, 0, 0.47, -0.76)].concat(id === 'D2' ? [box(0.95, 0.4, 2, M.wood, 1.5, 0.2, 0), box(0.9, 0.12, 1.45, M.nun, 1.5, 0.46, 0.25), box(0.6, 0.12, 0.36, M.pale, 1.5, 0.47, -0.76)] : []));
  if (t === 'chest') grp(x, y, z, a, [box(0.95 * big, 0.6 * big, 0.6 * big, M.wood, 0, 0.3 * big, 0), box(big, 0.08, 0.64 * big, id === 'F3' ? M.brass : M.iron, 0, 0.6 * big, 0), box(0.1, 0.5 * big, 0.66 * big, id === 'F3' ? M.brass : M.iron, 0, 0.3 * big, 0)]);
  if (t === 'rack') grp(x, y, z, a, [box(0.08, 1.9, 0.08, M.wood, -0.75, 0.95, 0), box(0.08, 1.9, 0.08, M.wood, 0.75, 0.95, 0), box(1.6, 0.07, 0.07, M.wood, 0, 1.7, 0), box(1.6, 0.07, 0.07, M.wood, 0, 0.5, 0), box(0.06, 1.3, 0.05, M.iron, -0.4, 1.1, 0.08), box(0.06, 1.5, 0.05, M.iron, 0, 1, 0.08), box(0.3, 0.4, 0.05, id === 'E6' ? M.paper : M.iron, 0.42, 1.3, 0.08)]);
  if (t === 'shelf') grp(x, y, z, a, [box(1.4, 0.06, 0.3, M.wood, 0, 0.8, 0), box(1.4, 0.06, 0.3, M.wood, 0, 1.3, 0), box(1.4, 0.06, 0.3, M.wood, 0, 1.8, 0), box(0.06, 1.9, 0.3, M.wood, -0.7, 0.95, 0), box(0.06, 1.9, 0.3, M.wood, 0.7, 0.95, 0), ball(0.12, M.pale, -0.3, 1.45, 0), box(0.2, 0.26, 0.04, M.paper, 0.3, 0.96, 0)]);
  if (t === 'dummy') grp(x, y, z, a, [cyl(0.07, 0.07, 1.2, M.wood, 0, 0.6, 0), box(0.5, 0.65, 0.28, id === 'E3' ? M.iron : M.straw, 0, 1.3, 0), ball(0.17, id === 'E3' ? M.iron : M.straw, 0, 1.8, 0), box(1.1, 0.1, 0.1, M.wood, 0, 1.45, 0)]);
  if (t === 'anchor') { anchor(x, y, z, false); top = 2.9; }
  if (t === 'gate') { grp(x, y, z, a, [box(1.8, 4.2, 0.2, M.wood, -0.92, 2.1, 0.32), box(1.8, 4.2, 0.2, M.wood, 0.92, 2.1, 0.32), box(3.7, 0.14, 0.26, M.iron, 0, 1.1, 0.32), box(3.7, 0.14, 0.26, M.iron, 0, 3.1, 0.32), box(0.5, 4.6, 0.6, M.stone, -2.1, 2.3, 0.2), box(0.5, 4.6, 0.6, M.stone, 2.1, 2.3, 0.2), box(4.7, 0.5, 0.6, M.stone, 0, 4.6, 0.2)]); top = 3; }
  if (t === 'spawn' || t === 'zone') { const r = q[3] || 0.8, g = new THREE.Mesh(new THREE.RingGeometry(r - 0.12, r, 40), new THREE.MeshBasicMaterial({ color: GC[id[0]], side: THREE.DoubleSide, fog: false })); g.rotation.x = -Math.PI / 2; g.position.set(x, y + 0.05, z); root.add(g); top = 1.2; }
  if (t === 'win') top = 2;
  label(id, x, y + top + (mode === 'cut' ? 1.2 : 0), z);
}
function anchor(x, y, z, dim) {
  const o = new THREE.Mesh(new THREE.OctahedronGeometry(dim ? 0.4 : 0.55), M.eBlue); o.position.y = dim ? 1.5 : 1.75; o.scale.y = 1.6;
  grp(x, y, z, 0, [cyl(0.7, 0.85, 0.5, M.stone, 0, 0.25, 0), cyl(0.12, 0.2, dim ? 0.6 : 0.8, M.iron, 0, 0.8, 0), o]);
  light(x, y + 2, z, 'blue', dim ? 0.5 : 1.5, dim ? 9 : 22);
}
function prop(v, o) {
  const x = o.x, z = o.z, y = o.y !== undefined && o.t !== 'glass' && o.t !== 'wheel' && o.t !== 'light' ? o.y : groundY(v, x, z) ?? 0, a = o.a || 0;
  if (o.t === 'pillar') grp(x, y, z, 0, [cyl(0.5, 0.5, o.h, M.pill, 0, o.h / 2, 0, 8), box(1.3, 0.5, 1.3, M.stone, 0, 0.25, 0), mode === 'cut' ? null : box(1.4, 0.5, 1.4, M.stone, 0, o.h - 0.25, 0)].map(k => { if (k && mode === 'cut') k.scale.y = k.geometry.type === 'CylinderGeometry' ? 2.7 / o.h : 1; if (k && mode === 'cut' && k.geometry.type === 'CylinderGeometry') k.position.y = 1.35; return k; }));
  if (o.t === 'torch') { const c = o.c || 'warm', h = c === 'candle' ? 1.5 : 2.1; grp(x, y, z, 0, [box(0.08, h, 0.08, M.iron, 0, h / 2, 0), ball(0.11, M.eFire, 0, h + 0.12, 0)]); light(x, y + h + 0.3, z, c, c === 'candle' ? 0.8 : 1, c === 'candle' ? 10 : 13, true); }
  if (o.t === 'light') light(x, o.y, z, o.c, o.i, o.d);
  if (o.t === 'scales') grp(x, y, z, a, [box(1.6, 0.3, 1.6, M.stone, 0, 0.15, 0), box(0.25, 3.4, 0.25, M.wood, 0, 1.9, 0), box(3, 0.15, 0.15, M.wood, 0, 3.4, 0), box(0.03, 1.6, 0.03, M.iron, -1.35, 2.6, 0), box(0.03, 1.6, 0.03, M.iron, 1.35, 2.6, 0), cyl(0.6, 0.5, 0.08, M.brass, -1.35, 1.8, 0, 14), cyl(0.6, 0.5, 0.08, M.brass, 1.35, 1.8, 0, 14)]);
  if (o.t === 'stall') grp(x, y, z, a, [box(2.4, 1, 0.6, M.wood, 0, 0.5, 0.3), box(0.1, 2.5, 0.1, M.wood, -1.3, 1.25, 0.7), box(0.1, 2.5, 0.1, M.wood, 1.3, 1.25, 0.7), box(0.1, 2.5, 0.1, M.wood, -1.3, 1.25, -1.5), box(0.1, 2.5, 0.1, M.wood, 1.3, 1.25, -1.5), box(3, 0.08, 2.6, M.cloth, 0, 2.52, -0.4), box(0.5, 0.7, 0.3, M.iron, -0.7, 1.35, 0.3), ball(0.15, M.iron, 0.6, 1.18, 0.3)]);
  if (o.t === 'forge') { grp(x, y, z, a, [box(1.8, 1, 1.3, M.stone, 0, 0.5, 0), box(1.1, 0.1, 0.8, M.eFire, 0, 1.03, 0), mode === 'cut' ? null : box(2, 1.1, 1.5, M.stone, 0, 2.7, 0), mode === 'cut' ? null : box(0.7, 2, 0.7, M.stone, 0, 4, 0)]); light(x, y + 1.6, z, 'fire', 1.3, 13, true); }
  if (o.t === 'anvil') grp(x, y, z, a, [box(0.5, 0.6, 0.38, M.wood, 0, 0.3, 0), box(0.75, 0.22, 0.26, M.iron, 0, 0.71, 0)]);
  if (o.t === 'counter') grp(x, y, z, a, [box(o.w, 1, 0.6, M.wood, 0, 0.5, 0), box(0.18, 0.24, 0.18, M.eGlass, -0.5, 1.12, 0), box(0.18, 0.3, 0.18, M.eFire, 0.3, 1.15, 0)]);
  if (o.t === 'altar') grp(x, y, z, a, [box(2, 0.3, 1.3, M.stone, 0, 0.15, 0), box(1.7, 0.9, 0.8, M.pale, 0, 0.75, 0), box(0.12, 1.5, 0.12, M.brass, 0, 1.95, 0), box(0.7, 0.12, 0.12, M.brass, 0, 2.3, 0), ball(0.07, M.eFire, -0.6, 1.3, 0), ball(0.07, M.eFire, 0.6, 1.3, 0)]);
  if (o.t === 'mirror') grp(x, y, z, a, [box(0.95, 2, 0.07, M.wood, 0, 1, 0), box(0.78, 1.8, 0.02, M.eMirror, 0, 1, 0.04)]);
  if (o.t === 'bench') grp(x, y, z, a, [box(2.2, 0.08, 0.45, M.wood, 0, 0.45, 0), box(0.1, 0.45, 0.4, M.wood, -0.9, 0.22, 0), box(0.1, 0.45, 0.4, M.wood, 0.9, 0.22, 0)]);
  if (o.t === 'tent') { const c = cone(2.1, 2.4, 4, M.cloth, 0, 1.2, 0); c.rotation.y = Math.PI / 4; grp(x, y, z, a, [c, box(0.9, 1.3, 0.05, M.dark, 0, 0.65, 1.42)]); }
  if (o.t === 'awning') { const m = o.c === 'wood' ? M.wood : M.cloth, w = o.w / 2 - 0.15, d = o.d / 2 - 0.15, c = cone(Math.max(o.w, o.d) * 0.74, 1.5, 4, m, 0, 3.2, 0); c.rotation.y = Math.PI / 4; grp(x, y, z, a, [[-w, -d], [w, -d], [w, d], [-w, d]].map(q => box(0.14, 2.5, 0.14, M.wood, q[0], 1.25, q[1])).concat(mode === 'cut' ? [] : [c])); }
  if (o.t === 'stalag') grp(x, y, z, 0, [cone(o.r, mode === 'cut' ? 2.7 : o.r * 6, 7, M.rock, 0, mode === 'cut' ? 1.35 : o.r * 3, 0)]);
  if (o.t === 'cart') grp(x, y, z, a, [box(1.2, 0.7, 1.9, M.wood, 0, 0.75, 0), box(1.3, 0.12, 0.12, M.iron, 0, 0.3, -0.6), box(1.3, 0.12, 0.12, M.iron, 0, 0.3, 0.6)]);
  if (o.t === 'rails') for (let i = 0; i + 1 < o.pts.length; i++) { const p = o.pts[i], q = o.pts[i + 1], L = Math.hypot(q[0] - p[0], q[1] - p[1]), g = grp((p[0] + q[0]) / 2, 0, (p[1] + q[1]) / 2, 0, [box(L, 0.05, 1.1, M.dark, 0, 0.03, 0), box(L, 0.1, 0.07, M.iron, 0, 0.08, -0.4), box(L, 0.1, 0.07, M.iron, 0, 0.08, 0.4)]); g.rotation.y = -Math.atan2(q[1] - p[1], q[0] - p[0]); }
  if (o.t === 'glass') { if (mode === 'cut') return; const g = new THREE.Mesh(new THREE.PlaneGeometry(o.w, o.h), o.c === 'cold' ? M.eCold : M.eGlass); g.position.set(x, (groundY(v, x, z) ?? 0) + o.y, z); g.rotation.y = a * Math.PI / 180; root.add(g); }
  if (o.t === 'anchor') anchor(x, y, z, o.dim);
  if (o.t === 'pit') {
    const r = o.r, side = m => Object.assign(m.clone(), { side: THREE.DoubleSide }), shaft = new THREE.Mesh(new THREE.CylinderGeometry(r, r, 40, 32, 1, true), side(M.rock)); shaft.position.set(x, -20, z); root.add(shaft);
    const par = new THREE.Mesh(new THREE.CylinderGeometry(r + 0.35, r + 0.35, 1, 32, 1, true), side(M.stone)); par.position.set(x, 0.5, z); root.add(par);
    const par2 = new THREE.Mesh(new THREE.CylinderGeometry(r, r, 1, 32, 1, true), side(M.stone)); par2.position.set(x, 0.5, z); root.add(par2);
    const rim = new THREE.Mesh(new THREE.RingGeometry(r, r + 0.35, 32), side(M.stone)); rim.rotation.x = -Math.PI / 2; rim.position.set(x, 1, z); root.add(rim);
    [-4, -9, -16, -26].forEach((d, i) => { const g = new THREE.Mesh(new THREE.CircleGeometry(r, 32), new THREE.MeshBasicMaterial({ color: 0x4f9cff, transparent: true, opacity: [0.1, 0.16, 0.3, 1][i], fog: false, depthWrite: false })); g.rotation.x = -Math.PI / 2; g.position.set(x, d, z); root.add(g); });
    grp(x, 0, z, 0, [box(2.6, 0.2, 2.2, M.wood, 0, 0.9, r + 0.2), box(0.1, 1, 0.1, M.iron, -1.2, 1.5, r - 0.8), box(0.1, 1, 0.1, M.iron, 1.2, 1.5, r - 0.8)]);
  }
  if (o.t === 'wheel') { if (mode === 'cut') return; const t = new THREE.Mesh(new THREE.TorusGeometry(3.4, 0.22, 6, 20), M.wood); t.rotation.y = Math.PI / 2; grp(x, o.y, z, 0, [t, box(0.3, 6.8, 0.3, M.wood, 0, 0, 0), (() => { const b = box(0.3, 6.8, 0.3, M.wood, 0, 0, 0); b.rotation.x = Math.PI / 2; return b; })(), box(12, 0.5, 0.5, M.wood, 0, 0, 0), box(0.07, 24, 0.07, M.dark, 0, -12, 1.2), box(0.07, 24, 0.07, M.dark, 0, -12, -1.2)]); }
}

function frame() {
  const cv = $('#gl'), w = cv.clientWidth, h = cv.clientHeight; if (!w) return;
  if (cv.width !== w || cv.height !== h) { R.setSize(w, h, false); cam.aspect = w / h; cam.updateProjectionMatrix(); }
  if (mode === 'cut') { const y = orbit.yaw * Math.PI / 180, p = orbit.pitch * Math.PI / 180; cam.position.set(orbit.c[0] + orbit.dist * Math.sin(y) * Math.cos(p), orbit.dist * Math.sin(p), orbit.c[1] + orbit.dist * Math.cos(y) * Math.cos(p)); cam.rotation.set(0, 0, 0); cam.lookAt(orbit.c[0], 0, orbit.c[1]); }
  else { cam.position.set(walk.x, walk.y + 1.7, walk.z); cam.rotation.set(walk.pitch * Math.PI / 180, walk.yaw * Math.PI / 180, 0); }
  R.render(scene, cam);
}
function tick(t) {
  requestAnimationFrame(tick);
  const dt = Math.min(0.05, (t - (tick.t || t)) / 1000); tick.t = t;
  if (mode === 'walk') {
    const f = (keys.KeyW || keys.ArrowUp ? 1 : 0) - (keys.KeyS || keys.ArrowDown ? 1 : 0), s = (keys.KeyD || keys.ArrowRight ? 1 : 0) - (keys.KeyA || keys.ArrowLeft ? 1 : 0);
    if (f || s) { const y = walk.yaw * Math.PI / 180, sp = (keys.ShiftLeft ? 7 : 3.6) * dt / Math.hypot(f, s), dx = (-Math.sin(y) * f + Math.cos(y) * s) * sp, dz = (-Math.cos(y) * f - Math.sin(y) * s) * sp;
      if (free(cur, walk.x + dx, walk.z + dz, 0.45)) { walk.x += dx; walk.z += dz; } else if (free(cur, walk.x + dx, walk.z, 0.45)) walk.x += dx; else if (free(cur, walk.x, walk.z + dz, 0.45)) walk.z += dz; }
    const gy = groundY(cur, walk.x, walk.z); if (gy !== null) walk.y += (gy - walk.y) * Math.min(1, dt * 12);
    if (!HASH.full) flick.forEach(q => { q[0].intensity = q[1] * (0.9 + 0.1 * Math.sin(t / 90 + q[2]) * Math.sin(t / 37 + q[2] * 2)); });
    $('#pos').textContent = `#v=${cur.key}&m=walk&at=${walk.x.toFixed(1)},${walk.z.toFixed(1)},${Math.round(walk.yaw)},${Math.round(walk.pitch)}`;
  }
  frame();
}
function setMode(m) {
  mode = m; document.querySelectorAll('#modes button[data-m]').forEach(b => b.classList.toggle('on', b.dataset.m === m));
  $('#hint').textContent = m === 'cut' ? 'Разрез на 2,7 м: тяните мышью — поворот, колесо — масштаб' : 'Прогулка: щёлкните по виду, мышь — взгляд, WASD — ход, Shift — бег, Esc — отпустить мышь';
  $('#pos').textContent = ''; build(cur);
}
function show(v) {
  cur = v; const b = bbox(v), m = check(v);
  orbit.c = [(b[0] + b[2]) / 2, (b[1] + b[3]) / 2]; orbit.dist = Math.max(b[2] - b[0], b[3] - b[1]) * 0.95; orbit.yaw = v.view[0]; orbit.pitch = v.view[1];
  Object.assign(walk, { x: v.start[0], z: v.start[1], yaw: v.start[2], pitch: 0, y: groundY(v, v.start[0], v.start[1]) || 0 });
  if (HASH.at && HASH.v === v.key) { const q = HASH.at.split(',').map(Number); Object.assign(walk, { x: q[0], z: q[1], yaw: q[2] || 0, pitch: q[3] || 0, y: groundY(v, q[0], q[1]) || 0 }); }
  document.querySelectorAll('#tabs button').forEach(t => t.classList.toggle('on', t.dataset.v === v.key));
  $('#vname').innerHTML = `<b>${v.key}.</b> ${v.name} <span>— ${v.sub}</span>`;
  const li = a => a.map(s => `<li>${s}</li>`).join('');
  $('#cards').innerHTML = `<div class="card wide"><h3>Лор</h3><p>${v.lore}</p><p class="dim">${v.src}</p><p class="dim"><b>Дописать:</b> ${v.add}</p></div>
    <div class="card"><h3>Свет</h3><p>${v.light}</p></div><div class="card"><h3>Арт и сборка</h3><p>${v.art}</p></div>
    <div class="card"><h3>Что с итерацией 6</h3><p>${v.fate}</p></div><div class="card"><h3>Рост</h3><p>${v.grow}</p></div>
    <div class="card good"><h3>Плюсы</h3><ul>${li(v.pro)}</ul></div><div class="card bad"><h3>Минусы</h3><ul>${li(v.con)}</ul></div>
    <div class="card wide"><h3>Маршруты (считает страница, сетка 0,5 м)</h3><p>${ROUTES.map((r, i) => `${r[2]}: <b>${Math.round(m.routes[i])} м</b>`).join(' · ')} · Полный круг между рейдами: <b>${Math.round(m.loop)} м</b></p>
    <p class="dim">Габарит ${Math.round(m.size[0])} × ${Math.round(m.size[1])} м. Проверка: ${m.bad.length ? '<span class="err">' + m.bad.join('; ') + '</span>' : 'все станции достижимы от G2'}${m.leak ? ', <span class="err">выход за контур: ' + m.leak + '</span>' : ', выхода за контур нет'}.</p></div>`;
  plan(v); build(v);
}
function compare() {
  const row = (n, f) => `<tr><th>${n}</th>${VARIANTS.map(v => `<td>${f(v, check(v))}</td>`).join('')}</tr>`;
  $('#cmp').innerHTML = `<tr><th></th>${VARIANTS.map(v => `<th><b>${v.key}. ${v.name}</b><br><span>${v.sub}</span></th>`).join('')}</tr>` +
    row('Габарит', (v, m) => `${Math.round(m.size[0])} × ${Math.round(m.size[1])} м`) + ROUTES.map((r, i) => row(r[2], (v, m) => Math.round(m.routes[i]) + ' м')).join('') +
    row('Полный круг между рейдами', (v, m) => `<b>${Math.round(m.loop)} м</b>`) +
    row('Внешний мир в кадре', v => ({ 1: 'бойницы над воротами (белый свет)', 2: 'белая щель выхода из грота', 3: 'мутные окна и витраж; можно убрать', 4: 'нет вообще' })[v.key]) +
    row('Арт', v => ({ 1: 'кит катакомб', 2: 'новый: грот + срубы', 3: 'кит + свой набор замка', 4: 'кит + гранёный зал и провал' })[v.key]) +
    row('Отличие от подземелья', v => ({ 1: 'слабое', 2: 'сильное', 3: 'самое сильное', 4: 'среднее' })[v.key]) +
    row('Из итерации 6 остаётся', v => ({ 1: 'только станции', 2: 'почти всё, кроме замка и горы', 3: 'замок (изнутри), идея дома', 4: 'только станции' })[v.key]) +
    row('Рост', v => v.grow) + row('Главный риск', v => v.risk);
}

function init() {
  mats();
  const cv = $('#gl'); R = new THREE.WebGLRenderer({ canvas: cv, antialias: true, preserveDrawingBuffer: true }); R.setPixelRatio(1);
  scene = new THREE.Scene(); scene.background = new THREE.Color(0x050608); cam = new THREE.PerspectiveCamera(70, 1, 0.08, 500); cam.rotation.order = 'YXZ';
  $('#tabs').innerHTML = VARIANTS.map(v => `<button data-v="${v.key}"><b>${v.key}</b> ${v.name}</button>`).join('');
  $('#tabs').onclick = e => { const b = e.target.closest('button'); if (b) show(VARIANTS.find(v => v.key === b.dataset.v)); };
  $('#modes').onclick = e => { const b = e.target.closest('button'); if (!b) return; if (b.dataset.m) setMode(b.dataset.m); else { labelsOn = !labelsOn; b.classList.toggle('on', labelsOn); root.traverse(o => { if (o.userData.label) o.visible = labelsOn; }); } };
  $('#stations').innerHTML = Object.keys(ST).map(id => `<tr><td style="color:${GC[id[0]]}"><b>${id}</b></td><td>${ST[id].n}</td><td>${ST[id].d}</td></tr>`).join('');
  let drag = null;
  cv.onmousedown = e => { if (mode === 'walk' && cv.requestPointerLock) cv.requestPointerLock(); drag = [e.clientX, e.clientY]; };
  addEventListener('mouseup', () => drag = null);
  addEventListener('mousemove', e => {
    const locked = document.pointerLockElement === cv; if (!drag && !locked) return;
    const dx = locked ? e.movementX : e.clientX - drag[0], dy = locked ? e.movementY : e.clientY - drag[1]; if (!locked) drag = [e.clientX, e.clientY];
    if (mode === 'cut') { orbit.yaw -= dx * 0.4; orbit.pitch = Math.max(12, Math.min(89, orbit.pitch + dy * 0.3)); } else { walk.yaw -= dx * 0.18; walk.pitch = Math.max(-80, Math.min(80, walk.pitch - dy * 0.18)); }
  });
  cv.addEventListener('wheel', e => { if (mode === 'cut') { orbit.dist = Math.max(12, Math.min(160, orbit.dist * (e.deltaY > 0 ? 1.1 : 0.9))); e.preventDefault(); } }, { passive: false });
  addEventListener('keydown', e => { keys[e.code] = 1; if (mode === 'walk' && document.pointerLockElement === cv && /^Arrow|Space/.test(e.code)) e.preventDefault(); });
  addEventListener('keyup', e => keys[e.code] = 0);
  if (HASH.full) document.body.classList.add('full');
  document.querySelectorAll('#modes button[data-m]').forEach(b => b.classList.toggle('on', b.dataset.m === mode));
  compare(); show(VARIANTS.find(v => v.key === HASH.v) || VARIANTS[0]); setMode(mode);
  if (HASH.check) document.title = 'CHECK ' + VARIANTS.map(v => { const m = check(v); return `${v.key}: bad=[${m.bad.join('|')}] leak=${m.leak} size=${m.size.map(Math.round).join('x')} routes=${m.routes.map(Math.round).join(',')} loop=${Math.round(m.loop)}`; }).join(' ;; ');
  requestAnimationFrame(tick);
}
try { init(); } catch (e) { document.title = 'ERROR ' + e.message + ' @' + (e.stack || '').split('\n')[1]; throw e; }
})();
