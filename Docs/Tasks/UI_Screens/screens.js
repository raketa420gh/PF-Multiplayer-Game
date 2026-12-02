// Port of DungeonUiBuilder (Assets/Game/Scripts/Editor/Dungeon). Every rect keeps the builder's name, anchor, position and size;
// texts and fills show an example state taken from the views (data.js).
const CELL = 50, EQUIP_SCALE = .83, EQUIP_WIDTH = 607, EQUIP_TOP = 14;
const ICON = n => `../../../Assets/Game/Textures/Icons/${n}.png`;
const ABIL = n => `../../../Assets/Game/Textures/Icons/Painted/${n}.png`;
const ABIL2 = n => `../../../Assets/Game/Textures/Icons/Abilities/${n}.png`;
const MINI = n => `../../../Assets/Game/Textures/Minimap/${n}.png`;
const LINE = [.6, .57, .5, 1];

// ---------- shared pieces ----------
function itemView(parent, x, y, w, h, it, o = {}) {
  const r = rect('ItemView', parent, TOPLEFT, V(x, -y), V(w, h));
  const hidden = it.hidden !== undefined, frame = hidden ? [.35, .31, .25, 1] : D.rarity[it.rarity || 'Common'].frame;
  paint(r, [.09, .08, .07, .95], {});
  const f = rect('Frame', r, CENTER, V(0, 0), V(0, 0), { stretch: 0 }); f.el.style.boxShadow = `inset 0 0 0 1px ${rgba(frame)}`; f.el.style.borderRadius = '3px';
  if (hidden) {} else if (it.icon) img('Icon', r, CENTER, V(0, 0), V(0, 0), COL.white, { stretch: 3, src: ICON(it.icon) });
  else txt('Glyph', r, CENTER, V(0, 0), V(0, 0), Math.min(26, Math.max(10, h * .4)), 'Center', it.glyph || it.name.slice(0, 2), { stretch: 2, bold: true });
  if (it.count) txt('Count', r, BOTTOMRIGHT, V(-3, 2), V(40, 16), 12, 'BottomRight', String(it.count));
  if (it.hidden !== undefined) {
    const hid = rect('Hidden', r, CENTER, V(0, 0), V(0, 0), { stretch: 0 });
    img('RingBack', hid, CENTER, V(0, 0), V(38, 38), [0, 0, 0, .55], { sprite: 'Knob' });
    arc('Ring', hid, CENTER, V(0, 0), 38, [.85, .72, .45, .9], it.hidden, 3);
    img('Eye', hid, CENTER, V(0, 0), V(26, 26), [.8, .76, .66, 1], { sprite: 'Eye' });
  }
  if (o.dim) r.el.style.opacity = .45;
  return r;
}

// Progress ring as an outline, not a filled pie: faint full track + the arc clockwise from 12 o'clock.
function arc(name, parent, anchor, pos, d, color, fill, w = 4) {
  const n = rect(name, parent, anchor, pos, V(d, d)), r = (d - w) / 2, L = 2 * Math.PI * r, c = `cx="${d / 2}" cy="${d / 2}" r="${r}" fill="none" stroke-width="${w}"`;
  n.el.innerHTML = `<svg width="${d}" height="${d}" style="position:absolute;left:0;top:0;transform:rotate(-90deg)"><circle ${c} stroke="${rgba([...color.slice(0, 3), .22])}"/>`
    + `<circle ${c} stroke="${rgba(color)}" stroke-linecap="round" stroke-dasharray="${L * fill} ${L}"/></svg>`;
  return n;
}

// Belt pouch of n cells = a 2-wide block under the backpack (4 → 2×2).
function grid(parent, name, pos, w, h, items, pouch = 0, cell = CELL) {
  const pw = Math.min(2, pouch), ph = pouch ? Math.ceil(pouch / pw) : 0;
  const g = rect(name, parent, TOPLEFT, pos, V(w * cell, h * cell + (ph ? ph * cell + 12 : 0)));
  const cells = rect('Cells', g, TOPLEFT, V(0, 0), V(0, 0)), its = rect('Items', g, TOPLEFT, V(0, 0), V(0, 0));
  const cy = y => y * cell + (y >= h ? 12 : 0);
  for (let y = 0; y < h + ph; y++) for (let x = 0; x < (y < h ? w : pw); x++)
    img('Cell', cells, TOPLEFT, V(x * cell + 1, -cy(y) - 1), V(cell - 2, cell - 2), [.16, .14, .11, .85]);
  for (const it of items) itemView(its, it.x * cell, cy(it.y), (it.w || 1) * cell, (it.h || 1) * cell, it);
  return g;
}

// Polygon wheel (H5, O1): an n-gon cut into n sectors by divider strips, sector i centred at 90° - i·360°/n.
// look(i) → { fill, stroke, glow }; the whole sector is the slot frame and lights up on hover / selection.
// No outer frame: every sector is the same trapezoid with an equal 12 px gap to its neighbours; fill and stroke fade
// from the colour at the centre to transparent at the rim (radial gradient over the whole wheel).
let wheelIds = 0;
function polyWheel(parent, R, r, n, look) {
  const box = rect('Polygon', parent, CENTER, V(0, 0), V(2 * R, 2 * R)), step = 2 * Math.PI / n, g = 12;
  const pt = (d, a, s = 0) => `${R + d * Math.cos(a) + (s ? g / 2 * Math.cos(s) : 0)},${R - d * Math.sin(a) - (s ? g / 2 * Math.sin(s) : 0)}`;
  const ring = d => Array.from({ length: n }, (_, i) => pt(d, Math.PI / 2 - (i - .5) * step)).join(' ');
  const fade = (c, k) => { const id = 'wg' + wheelIds++; return [id, `<radialGradient id="${id}" gradientUnits="userSpaceOnUse" cx="${R}" cy="${R}" r="${R}">`
    + `<stop offset="${r / R}" stop-color="${rgba([...c.slice(0, 3), 1])}" stop-opacity="${Math.min(1, c[3] * k)}"/><stop offset="1" stop-color="${rgba([...c.slice(0, 3), 1])}" stop-opacity="0"/></radialGradient>`]; };
  let defs = '', body = '';
  for (let i = 0; i < n; i++) {
    const s = Math.PI / 2 - i * step, a1 = s + step / 2, a2 = s - step / 2, L = look(i), [fi, fd] = fade(L.fill, 1.6), [si, sd] = fade(L.stroke, 1.2);
    const pts = [pt(R, a1, a1 - Math.PI / 2), pt(R, a2, a2 + Math.PI / 2), pt(r, a2, a2 + Math.PI / 2), pt(r, a1, a1 - Math.PI / 2)].join(' ');
    const edge = [pt(R, a1, a1 - Math.PI / 2), pt(r, a1, a1 - Math.PI / 2), pt(r, a2, a2 + Math.PI / 2), pt(R, a2, a2 + Math.PI / 2)].join(' ');
    defs += fd + sd;
    body += `<g${L.glow ? ` style="filter:drop-shadow(0 0 10px ${rgba(L.glow)})"` : ''}><polygon points="${pts}" fill="url(#${fi})"/>`
      + `<polyline points="${edge}" fill="none" stroke="url(#${si})" stroke-width="${L.glow ? 3 : 2}" stroke-linejoin="round"/></g>`;
  }
  body += `<polygon points="${ring(r - g / Math.cos(step / 2))}" fill="${rgba([.08, .07, .06, .95])}" stroke="${rgba(LINE)}" stroke-width="2" stroke-linejoin="round"/>`;
  box.el.innerHTML = `<svg width="${2 * R}" height="${2 * R}" style="position:absolute;left:0;top:0;overflow:visible"><defs>${defs}</defs>${body}</svg>`;
  const d = (r + (R - r) * .62) * Math.cos(step / 2);
  return i => V(d * Math.cos(Math.PI / 2 - i * step), d * Math.sin(Math.PI / 2 - i * step));
}
const SECTOR = { fill: [.08, .07, .06, .85], stroke: LINE }, SECTOR_ON = { fill: [.85, .66, .3, .32], stroke: COL.gold, glow: [1, .8, .4, .85] };

function hexChart(parent, radius, values) {
  const n = rect('Chart', parent, CENTER, V(0, 0), V(2 * radius, 2 * radius));
  const c = i => { const a = i * Math.PI / 3, r = values[i] * radius; return [radius + Math.sin(a) * r, radius - Math.cos(a) * r]; };
  let svg = `<svg width="${2 * radius}" height="${2 * radius}" style="position:absolute;left:0;top:0;overflow:visible">`;
  for (let i = 0; i < 6; i++) {
    const a = c(i), b = c((i + 1) % 6), col = D.stats[D.attributes[i]].color;
    svg += `<polygon points="${radius},${radius} ${a} ${b}" fill="${rgba([...col.slice(0, 3), .42])}"/><line x1="${a[0]}" y1="${a[1]}" x2="${b[0]}" y2="${b[1]}" stroke="${rgba(col)}" stroke-width="2.5"/>`;
  }
  n.el.innerHTML = svg + '</svg>';
}

// BuildStats: hexagram with attribute badges and stat dots on its sides, then the list.
function buildStats(parent, position, width, radius, compact, listHeight = 0) {
  const chartHeight = 2 * radius + 116;
  const root = rect('StatSheet', parent, TOP, position, V(width, chartHeight));
  const chartRoot = rect('Hexagram', root, TOP, V(0, -chartHeight * .5), V(0, 0), { pivot: CENTER });
  const web = 2 * radius / .84;
  img('Web', chartRoot, CENTER, V(0, 0), V(web, web), COL.white, { sprite: 'Hexagram' });
  hexChart(chartRoot, radius, D.attributes.map(a => D.chart[a] ?? .5));
  const badge = compact ? 50 : 58, dot = compact ? 10 : 12, pitch = compact ? 15 : 18;
  const corner = i => V(Math.sin(i * Math.PI / 3) * radius, Math.cos(i * Math.PI / 3) * radius);
  const statDot = (s, p) => img(s, chartRoot, CENTER, p, V(...Array(2).fill(D.stats[s].edge ? dot * 1.5 : dot)), D.stats[s].color, { sprite: D.stats[s].edge ? 'Circle' : 'Knob' });
  for (let i = 0; i < 6; i++) {
    const next = (i + 1) % 6, a = corner(i), b = corner(next), mid = V((a[0] + b[0]) / 2, (a[1] + b[1]) / 2);
    const len = Math.hypot(b[0] - a[0], b[1] - a[1]), al = V((b[0] - a[0]) / len * pitch, (b[1] - a[1]) / len * pitch);
    const own = D.own[D.attributes[i]] || [], nextOwn = D.own[D.attributes[next]] || [];
    for (let k = Math.floor(own.length / 2); k < own.length; k++) statDot(own[k], V(mid[0] - al[0] * (own.length - k), mid[1] - al[1] * (own.length - k)));
    if (D.edge[i]) statDot(D.edge[i], mid);
    for (let k = 0; k < Math.floor(nextOwn.length / 2); k++) statDot(nextOwn[k], V(mid[0] + al[0] * (k + 1), mid[1] + al[1] * (k + 1)));
  }
  D.attributes.forEach((s, i) => statNode(chartRoot, s, corner(i), badge, compact ? 17 : 19, compact ? 14 : 15));

  if (!listHeight) return root;
  // Sectioned list in a scrolled viewport between the hexagram and the bottom of the sheet.
  const list = D.listGroups.flatMap(([h, ids]) => [{ h }, ...ids.map(s => ({ s }))]);
  // Two columns (compact) split at the section header nearest the middle, so a section never breaks across columns.
  const cols = compact ? 2 : 1, rowH = compact ? 17 : 23, ts = compact ? 12 : 15;
  const split = cols < 2 ? list.length : list.reduce((b, e, i) => e.h && Math.abs(i - list.length / 2) < Math.abs(b - list.length / 2) ? i : b, 0);
  const rows = Math.max(split, list.length - split), colW = (width - 40 - (cols - 1) * 16) / cols;
  const vp = rect('Viewport', root, TOP, V(0, -chartHeight - 4), V(width, listHeight), { pivot: TOP }); vp.el.classList.add('scroll');
  const content = rect('Content', vp, TOP, V(0, 0), V(width, rows * rowH + 6));
  list.forEach((e, i) => {
    const col = i < split ? 0 : 1, p = V(-width * .5 + 20 + col * (colW + 16), -(i - col * split) * rowH - 2);
    if (e.h) return txt(e.h, content, TOP, p, V(colW, rowH), ts, 'MidlineLeft', e.h.toUpperCase(), { pivot: TOPLEFT, color: COL.gold, bold: true });
    const prev = list[i - 1], indent = prev && prev.s && D.result[prev.s] === e.s ? ts : 0;
    if (D.result[e.s]) statLink(content, e.s, p, V(colW, rowH), ts);
    statRow(content, e.s, V(p[0] + indent, p[1]), V(colW - indent, rowH), ts);
  });
  return root;
}

function statNode(parent, s, position, size, valueSize, nameSize) {
  const st = D.stats[s], node = img(s, parent, CENTER, position, V(size, size), st.color, { sprite: 'Diamond' });
  txt('Value', node, CENTER, V(0, 0), V(size + 16, size), valueSize, 'Center', D.values[s] ?? '10', { bold: true });
  const len = Math.hypot(...position), dir = V(position[0] / len, position[1] / len), atSide = Math.abs(dir[0]) > .8;
  const side = Math.abs(dir[0]) < .1 ? 0 : Math.sign(dir[0]);
  const o = { color: st.color, bold: true };
  if (atSide) txt('Name', node, CENTER, V(side * (size * .5 + 4), 0), V(120, nameSize + 6), nameSize, side > 0 ? 'MidlineLeft' : 'MidlineRight', st.name, { ...o, pivot: V(side > 0 ? 0 : 1, .5) });
  else txt('Name', node, CENTER, V(side * 10, Math.sign(dir[1]) * (size * .5 + nameSize * .5 + 5)), V(120, nameSize + 6), nameSize, 'Center', st.name, o);
}

function statRow(parent, s, position, size, ts) {
  const st = D.stats[s], row = img(s, parent, TOP, position, size, [1, 1, 1, .025], { pivot: TOPLEFT });
  img('Dot', row, LEFT, V(ts * .5, 0), V(ts * .6, ts * .6), st.color, { sprite: st.edge ? 'Circle' : 'Knob' });
  txt('Name', row, LEFT, V(ts * 1.2, 0), V(size[0] - ts * 1.2 - 60, size[1]), ts, 'MidlineLeft', st.name, { pivot: LEFT, color: [.8, .77, .7, 1] });
  txt('Value', row, RIGHT, V(-4, 0), V(70, size[1]), ts, 'MidlineRight', D.values[s] ?? '0', { pivot: RIGHT, bold: true });
}

function statLink(parent, s, position, rowSize, ts) {
  const c = D.stats[s].color;
  const plate = img(s + 'Link', parent, TOP, V(position[0] - 4, position[1] + 1), V(rowSize[0] + 4, rowSize[1] * 2 + 2), [c[0], c[1], c[2], .1], { pivot: TOPLEFT });
  img('Accent', plate, LEFT, V(1, 0), V(2, rowSize[1] * 2), c);
  const x = ts * .5 + 4;
  img('Down', plate, TOP, V(x - (rowSize[0] + 4) * .5, -1 - rowSize[1] * .5), V(2, rowSize[1]), c, { pivot: TOP });
  img('Across', plate, TOP, V(x - (rowSize[0] + 4) * .5, -1 - rowSize[1] * 1.5), V(ts, 2), c, { pivot: LEFT });
}

function abilityIcon(name, parent, anchor, position, sprite, size, a = {}) {
  const r = rect(name, parent, anchor, position, V(104, 104), { pivot: CENTER });
  img('Frame', r, CENTER, V(0, 0), V(size, size), a.frame || [.5, .42, .3, 1], { sprite });
  if (a.icon) img('Icon', r, CENTER, V(0, 0), V(size * (sprite === 'Diamond' ? .56 : .72), size * (sprite === 'Diamond' ? .56 : .72)), COL.white, { src: a.icon });
  if (a.glyph) txt('Glyph', r, CENTER, V(0, 0), V(size, 36), 25, 'Center', a.glyph, { bold: true });
  if (a.badge) txt('Badge', r, CENTER, V(0, sprite === 'Diamond' ? -26 : -size * .5 - 9), V(size, 18), 13, 'Center', a.badge, { bold: true, color: COL.gold });
  if (a.dim) r.el.style.opacity = .4;
  return r;
}

function tooltip(parent, name, anchor, pos, w, h, text) {
  const t = rect(name, parent, anchor, pos, V(w, h), { pivot: TOPLEFT });
  img('Back', t, CENTER, V(0, 0), V(0, 0), [.03, .03, .03, .96], { stretch: 0 });
  img('Frame', t, TOP, V(0, 0), V(w, 3), COL.frame);
  txt('Text', t, CENTER, V(0, 0), V(0, 0), 15, 'TopLeft', text, { stretch: 12, color: COL.text });
  return t;
}

// ---------- loading ----------
function buildLoading(root, title, status, progress) {
  const p = rect('Loading', root, CENTER, V(0, 0), V(0, 0), { stretch: 0 });
  img('Back', p, CENTER, V(0, 0), V(0, 0), COL.black, { stretch: 0 });
  img('Vignette', p, CENTER, V(0, 0), V(0, 0), [.45, .3, .12, .35], { stretch: 0, sprite: 'Glow' });
  txt('Title', p, CENTER, V(0, 60), V(1400, 80), 58, 'Center', title, { color: COL.gold, bold: true });
  img('Rule', p, CENTER, V(0, 8), V(420, 2), COL.frame);
  txt('Status', p, CENTER, V(0, -30), V(1000, 34), 22, 'Center', status, { color: COL.text });
  img('BarBack', p, CENTER, V(0, -74), V(424, 12), COL.frame);
  img('BarInner', p, CENTER, V(0, -74), V(420, 8), [.05, .04, .03, 1]);
  img('BarFill', p, CENTER, V(0, -74), V(420, 8), COL.gold, { fill: progress });
  scales(p, BOTTOMRIGHT, V(-90, 90), 120);
  txt('Tip', p, BOTTOM, V(0, 60), V(1200, 30), 16, 'Center', 'Containers open at once, but their loot has to be searched. Perception makes the search faster.', { color: COL.textDim });
}

// Loading icon: scales with a bone on one pan and a pinch of coins on the other, tipping from side to side (keyframes in index.html).
function scales(parent, anchor, pos, size) {
  const n = rect('Scales', parent, anchor, pos, V(size, size), { pivot: CENTER }), g = rgba(COL.gold), f = rgba(COL.frame);
  const pan = (x, cls, load) => `<g class="${cls}"><path d="M${x} 30L${x - 13} 63M${x} 30L${x + 13} 63" stroke="${f}" stroke-width="1.2"/>${load}<path d="M${x - 15} 63Q${x} 76 ${x + 15} 63Z" fill="${g}"/></g>`;
  const bone = '<g fill="#e8dcc0"><rect x="12" y="57" width="16" height="3.4" rx="1.5"/><circle cx="12" cy="56.6" r="2.4"/><circle cx="12" cy="60.6" r="2.4"/><circle cx="28" cy="56.6" r="2.4"/><circle cx="28" cy="60.6" r="2.4"/></g>';
  const coins = [[95, 61], [105, 61], [100, 61], [97.5, 57.5], [102.5, 57.5], [100, 54]]
    .map(([x, y]) => `<ellipse cx="${x}" cy="${y}" rx="4.6" ry="2.1" fill="#f0c860" stroke="#8a6a24" stroke-width=".8"/>`).join('');
  n.el.innerHTML = `<svg viewBox="0 0 120 120" width="${size}" height="${size}" style="position:absolute;left:0;top:0;overflow:visible">
    <path d="M42 106H78L71 98H49Z" fill="${f}"/><rect x="58.5" y="28" width="3" height="72" fill="${f}"/><circle cx="60" cy="24" r="4" fill="${g}"/>
    <g class="beam"><path d="M20 30H100" stroke="${g}" stroke-width="3" stroke-linecap="round"/><circle cx="60" cy="30" r="3" fill="${g}"/></g>
    ${pan(20, 'panL', bone)}${pan(100, 'panR', coins)}</svg>`;
  return n;
}

// ---------- HUD ----------
function abilitySlot(parent, anchor, position, key, s = {}) {
  const slot = rect('Ability' + key, parent, anchor, position, V(72, 72));
  img('Frame', slot, CENTER, V(0, 0), V(76, 76), COL.frame);
  img('Back', slot, CENTER, V(0, 0), V(72, 72), COL.panelLight);
  if (s.icon) img('Icon', slot, CENTER, V(0, 0), V(64, 64), COL.white, { src: s.icon });
  if (s.glyph) txt('Glyph', slot, CENTER, V(0, 0), V(72, 72), 26, 'Center', s.glyph, { bold: true });
  if (s.cd) img('Cooldown', slot, CENTER, V(0, 0), V(72, 72), [0, 0, 0, .7], { sprite: 'Knob', fill: s.cd, radial: true });
  img('KeyBack', slot, TOP, V(0, 14), V(24, 16), [.1, .08, .06, .9], { pivot: BOTTOM });
  txt('Key', slot, TOP, V(0, 14), V(30, 16), 12, 'Center', key, { pivot: BOTTOM, color: [1, .9, .6, 1] });
  if (s.charges) txt('Charges', slot, BOTTOMRIGHT, V(-4, 2), V(40, 16), 13, 'BottomRight', s.charges, { pivot: BOTTOMRIGHT });
}

function beltSlot(parent, anchor, position, key, s = {}) {
  const slot = rect('Belt' + key, parent, anchor, position, V(44, 44));
  img('Frame', slot, CENTER, V(0, 0), V(48, 48), s.active ? COL.gold : COL.frame);
  img('Back', slot, CENTER, V(0, 0), V(44, 44), COL.panelLight);
  if (s.icon) img('Icon', slot, CENTER, V(0, 0), V(40, 40), COL.white, { src: ICON(s.icon) });
  txt('Key', slot, TOPLEFT, V(3, -1), V(20, 14), 10, 'TopLeft', key, { pivot: TOPLEFT, color: [1, .9, .6, 1] });
  if (s.count) txt('Count', slot, BOTTOMRIGHT, V(-3, 1), V(30, 14), 11, 'BottomRight', s.count, { pivot: BOTTOMRIGHT });
  if (s.fuel !== undefined) { const fb = img('FuelBack', slot, BOTTOM, V(0, 5), V(36, 5), [.08, .06, .04, .9]); img('Fuel', fb, CENTER, V(0, 0), V(34, 3), [1, .6, .2, 1], { fill: s.fuel }); }
}

function buildHud(root, o = {}) {
  const h = D.hud, hud = rect('HUD', root, CENTER, V(0, 0), V(0, 0), { stretch: 0 });
  if (o.hurt) { const v = img('Vignette', hud, CENTER, V(0, 0), V(0, 0), [.5, 0, 0, .0], { stretch: 0 }); v.el.style.background = 'radial-gradient(ellipse at center, transparent 55%, rgba(128,0,0,.45))'; }
  // Compass
  const strip = rect('Compass', hud, TOP, V(0, -14), V(560, 30), { pivot: TOP });
  strip.el.style.overflow = 'hidden';
  img('Center', strip, TOP, V(0, 0), V(2, 8), [.95, .85, .6, 1], { pivot: TOP });
  for (const l of h.compass) txt('Label', strip, CENTER, V(l.x, 0), V(40, 24), l.size, 'Center', l.label, { color: [...l.color.slice(0, 3), l.alpha] });

  img('Crosshair', hud, CENTER, V(0, 0), V(4, 4), [1, 1, 1, .75]);
  if (o.prompt) {
    arc('PromptRing', hud, CENTER, V(0, 0), 60, [1, .9, .6, .9], .62, 4);
    txt('Prompt', hud, CENTER, V(0, -58), V(700, 30), 20, 'Center', h.prompt);
  }
  if (o.cast) {
    const cast = rect('CastBar', hud, BOTTOM, V(0, 190), V(240, 60));
    txt('Name', cast, CENTER, V(0, 20), V(300, 24), 18, 'Center', h.cast, { color: [.95, .9, .85, 1] });
    img('Back', cast, CENTER, V(0, 0), V(240, 14), [0, 0, 0, .7]);
    img('Fill', cast, CENTER, V(0, 0), V(236, 10), [.78, .1, .42, 1], { fill: .55 });
    txt('Cancel', cast, CENTER, V(0, -22), V(300, 20), 14, 'Center', '[F] Cancel', { color: [.8, .8, .8, 1] });
  }
  const fl = img('HealthFlash', hud, BOTTOM, V(0, 40), V(540, 84), [.9, .05, .03, o.hurt ? .5 : 0], { sprite: 'SoftBar' });
  img('HealthFrame', hud, BOTTOM, V(0, 40), V(470, 40), COL.frame);
  img('HealthBack', hud, BOTTOM, V(0, 40), V(462, 32), [.06, .03, .02, .95]);
  img('RecoverableFill', hud, BOTTOM, V(0, 40), V(452, 22), [.75, .1, .08, .35], { fill: h.recoverable });
  img('HealthFill', hud, BOTTOM, V(0, 40), V(452, 22), [.75, .1, .08, 1], { fill: h.health });
  txt('HealthText', hud, BOTTOM, V(0, 40), V(452, 22), 15, 'Center', h.healthText);
  // Name line clear of the bar: name 88–110, rest ring at the left end of the bar, effects 124–166, readied 176–204.
  txt('Name', hud, BOTTOM, V(0, 88), V(600, 22), 17, 'Center', h.name, { color: [.92, .88, .78, 1] });
  arc('RestRing', hud, BOTTOM, V(-212, 86), 24, [.6, .6, .6, .9], 1, 3);
  txt('RestKey', hud, BOTTOM, V(-212, 86), V(24, 24), 11, 'Center', 'G');
  // Q / E 72 px, a size up from the 44 px belt slots.
  abilitySlot(hud, BOTTOM, V(-290, 36), 'Q', h.q);
  abilitySlot(hud, BOTTOM, V(290, 36), 'E', h.e);
  txt('Readied', hud, BOTTOM, V(0, 176), V(800, 28), 15, 'Center', o.readied ? h.readied : '');
  // Belt 3 left of Q, belt 4 right of E.
  for (let i = 0; i < 6; i++) beltSlot(hud, BOTTOM, V((i < 3 ? -460 : 356) + i % 3 * 52, 50), String(3 + Math.floor(i / 3)), h.belt[i]);
  const fx = rect('Effects', hud, BOTTOM, V(0, 124), V(h.effects.length * 46, 42));
  h.effects.forEach((e, i) => {
    const c = rect('Effect' + i, fx, LEFT, V(i * 46 + 2, 0), V(42, 42), { pivot: LEFT });
    img('Frame', c, CENTER, V(0, 0), V(42, 42), e.debuff ? [.55, .16, .12, 1] : COL.frame);
    img('Back', c, CENTER, V(0, 0), V(38, 38), COL.panelLight);
    img('Icon', c, CENTER, V(0, 0), V(36, 36), COL.white, { src: e.icon });
    if (e.stacks) txt('Stacks', c, BOTTOMRIGHT, V(-2, 1), V(30, 14), 11, 'BottomRight', String(e.stacks), { pivot: BOTTOMRIGHT });
  });

  // Row centred over the weapon name: name centre = 1920 - 270 - 130, row centre = 1920 - 355 - 45.
  const row = rect('WeaponRow', hud, BOTTOMRIGHT, V(-355, 56), V(90, 40));
  h.weaponSets.forEach((set, i) => {
    const on = i === h.weaponSlot, s = rect('Slot' + (i + 1), row, LEFT, V(i * 62, 0), V(28, 28), { pivot: LEFT });
    img('Frame', s, CENTER, V(0, 0), V(32, 32), on ? COL.gold : COL.frame);
    img('Back', s, CENTER, V(0, 0), V(28, 28), COL.panelLight);
    txt('Key', s, CENTER, V(0, 0), V(28, 28), 14, 'Center', String(i + 1), { color: on ? COL.gold : COL.white });
    const w = rect('Weapons', s, CENTER, V(0, 70), V(54, 96));
    img('Frame', w, CENTER, V(0, 0), V(56, 98), on ? COL.gold : COL.frame);
    img('Back', w, CENTER, V(0, 0), V(52, 94), COL.panelLight);
    const a = [1, 1, 1, on ? 1 : .6];
    if (set.main) img('Main', w, CENTER, V(0, 0), V(50, 90), a, { src: ICON(set.main) });
    if (set.off) {
      img('OffBack', w, BOTTOMRIGHT, V(-2, 2), V(24, 24), COL.frame, { pivot: BOTTOMRIGHT });
      img('Off', w, BOTTOMRIGHT, V(-3, 3), V(22, 22), a, { pivot: BOTTOMRIGHT, src: ICON(set.off) });
    }
    if (i === 0) img('Line', row, LEFT, V(30, 0), V(30, 2), [.5, .45, .35, .8], { pivot: LEFT });
  });
  img('WeaponBack', hud, BOTTOMRIGHT, V(-270, 22), V(260, 26), [.05, .04, .03, .85]);
  txt('Weapon', hud, BOTTOMRIGHT, V(-270, 22), V(260, 26), 16, 'Center', h.weapon);

  if (!o.hub) {
    const mm = rect('Minimap', hud, BOTTOMRIGHT, V(-24, 50), V(230, 230), { pivot: BOTTOMRIGHT });
    img('Frame', mm, CENTER, V(0, 0), V(238, 238), COL.frame);
    const map = img('Map', mm, CENTER, V(0, 0), V(230, 230), [.9, .85, .7, 1]);
    map.el.style.overflow = 'hidden';
    const m = rect('Floor', map, CENTER, V(-60, 40), V(3 * 230, 3 * 230), { pivot: CENTER }); floorTiles(m, 3, D.minimap);
    if (o.swarm) img('Swarm', map, CENTER, V(0, 0), V(0, 0), [.75, .3, 1, .95], { stretch: 0 }).el.style.cssText += ';background:none;box-shadow:inset 0 0 0 4px rgba(190,76,255,.9), inset 0 0 40px rgba(190,76,255,.5)';
    const ar = img('Arrow', mm, CENTER, V(0, 0), V(14, 14), [.95, .75, .2, 1], { sprite: 'Knob' });
    img('Tip', ar, CENTER, V(0, 9), V(4, 10), [.95, .75, .2, 1]);
    img('TimerBack', hud, BOTTOMRIGHT, V(-24, 284), V(230, 26), [.05, .04, .03, .9], { pivot: BOTTOMRIGHT });
    txt('Timer', hud, BOTTOMRIGHT, V(-24, 284), V(230, 26), 18, 'Center', h.timer, { pivot: BOTTOMRIGHT });
    txt('Swarm', hud, BOTTOMRIGHT, V(-24, 312), V(360, 22), 13, 'MidlineRight', o.swarm ? h.swarm : '', { pivot: BOTTOMRIGHT });
    img('ModuleBack', hud, BOTTOMRIGHT, V(-24, 22), V(230, 26), [.3, .22, .1, .95], { pivot: BOTTOMRIGHT });
    txt('Module', hud, BOTTOMRIGHT, V(-24, 22), V(230, 26), 15, 'Center', h.module, { pivot: BOTTOMRIGHT, color: COL.gold });
  }
  const tab = rect('TabHint', hud, TOPLEFT, V(24, -24), V(60, 70), { pivot: TOPLEFT });
  img('Back', tab, TOP, V(0, 0), V(52, 52), COL.panelLight, { pivot: TOP });
  txt('Icon', tab, TOP, V(0, -8), V(52, 36), 16, 'Center', 'Bag', { pivot: TOP });
  txt('Key', tab, TOP, V(0, -54), V(60, 16), 12, 'Center', 'Tab', { pivot: TOP });
  if (!o.hub) txt('Floor', hud, TOPRIGHT, V(-30, -24), V(400, 24), 16, 'MidlineRight', h.floor);
  txt('Kills', hud, TOPRIGHT, V(-30, -48), V(400, 22), 14, 'MidlineRight', o.hub ? '' : h.kills);
  if (o.boss) {
    const b = rect('Boss', hud, TOP, V(0, -70), V(520, 40));
    txt('Name', b, CENTER, V(0, 12), V(520, 20), 16, 'Center', h.boss, { color: [1, .6, .5, 1] });
    img('Back', b, CENTER, V(0, -8), V(520, 12), [0, 0, 0, .7]);
    img('Fill', b, CENTER, V(0, -8), V(514, 8), [.8, .15, .1, 1], { fill: .72 });
  }
  if (o.aim) { const a = rect('AimCrosshair', hud, CENTER, V(0, 0), V(0, 0)); img('Left', a, CENTER, V(-10, 0), V(12, 2), [1, 1, 1, .75], { pivot: RIGHT }); img('Right', a, CENTER, V(10, 0), V(12, 2), [1, 1, 1, .75], { pivot: LEFT }); }
  if (o.swing) swingHint(hud);
  return hud;
}

function floorTiles(parent, n, names) {
  const s = parent.w / n;
  names.slice(0, n * n).forEach((m, i) => img('Module', parent, TOPLEFT, V(i % n * s, -Math.floor(i / n) * s), V(s, s), COL.white, { src: MINI(m), cover: true }));
}

function swingHint(hud) {
  const s = D.swing; if (!s) return;
  const r = rect('SwingHint', hud, CENTER, s.pos, s.size);
  if (s.draw) s.draw(r);
}

// ---------- inventory ----------
function equipRect(name, parent, x, y, w, h) {
  const k = parent.eqScale || EQUIP_SCALE;
  return rect(name, parent, TOP, V((x - EQUIP_WIDTH * .5) * k, (-y - EQUIP_TOP) * k), V(w * k, h * k), { pivot: TOPLEFT });
}
function equipHeader(parent, number, x, y, width) {
  const r = equipRect('Header' + number, parent, x, y, width, 20); paint(r, [.16, .13, .1, .95], {});
  txt('Number', r, CENTER, V(0, 0), V(0, 0), 14, 'Center', number, { stretch: 0, color: COL.gold });
}
function equipSlot(parent, slot, label, x, y, w, h, item) {
  const r = equipRect('Slot' + slot, parent, x, y, w, h);
  img('Frame', r, CENTER, V(0, 0), V(r.w + 4, r.h + 4), [.3, .25, .18, .9]);
  paint(r, [0, 0, 0, .6], {}); r.el.style.background = 'none';
  img('Background', r, CENTER, V(0, 0), V(0, 0), [0, 0, 0, .6], { stretch: 0 });
  txt('Label', r, CENTER, V(0, 0), V(0, 0), 12, 'Center', label, { stretch: 2, color: [1, 1, 1, .35] });
  if (item) itemView(r, 0, 0, r.w, r.h, item);
}

const EQUIP_SLOTS = [
  ['Weapon1Main', '', 0, 24, 76, 186], ['Weapon1Off', '', 78, 24, 76, 186], ['Weapon2Main', '', 453, 24, 76, 186], ['Weapon2Off', '', 531, 24, 76, 186],
  // Armour slots = their bag footprint at 54 per cell: head / feet / hands 2×2, chest / legs / cloak 2×3, neck / rings 1×1.
  // Centred column head → chest + cloak (pair centred over the legs) → legs, 18 px gaps; neck right of the head;
  // hands / feet either side of the legs on their bottom edge, two rings above each.
  ['Head', 'Head', 250, 88, 108, 108], ['Chest', 'Chest', 187, 214, 108, 162], ['Back', 'Cloak', 313, 214, 108, 162],
  ['Legs', 'Legs', 250, 394, 108, 162], ['Necklace', 'Neck', 376, 115, 54, 54],
  ['Hands', 'Hands', 124, 448, 108, 108], ['Ring1', 'Ring', 121, 388, 54, 54], ['Ring2', 'Ring', 181, 388, 54, 54],
  ['Feet', 'Feet', 376, 448, 108, 108], ['Ring3', 'Ring', 373, 388, 54, 54], ['Ring4', 'Ring', 433, 388, 54, 54],
  ['Pouch1', 'Bag', 0, 226, 78, 78], ['Pouch2', 'Bag', 529, 226, 78, 78],
  ['Utility1', '', 0, 334, 78, 74], ['Utility2', '', 0, 410, 78, 74], ['Utility3', '', 0, 486, 78, 74],
  ['Utility4', '', 529, 334, 78, 74], ['Utility5', '', 529, 410, 78, 74], ['Utility6', '', 529, 486, 78, 74],
];

function dollPlaceholder(parent, name, anchor, pos, size, o = {}) {
  const r = img(name, parent, anchor, pos, size, [.05, .04, .035, 1], o);
  r.el.style.background = 'radial-gradient(ellipse at 50% 40%, #2b241c, #0c0a08 70%)';
  const sil = rect('Silhouette', r, CENTER, V(0, -size[1] * .04), V(size[0] * .45, size[1] * .86));
  sil.el.style.cssText += ';background:linear-gradient(#0000,#0000),radial-gradient(circle at 50% 9%, #6d5f4c 0 9%, transparent 9.5%),linear-gradient(#5a4e3e,#3a3229);-webkit-mask:radial-gradient(circle at 50% 9%,#000 9%,transparent 9.5%),linear-gradient(90deg,transparent 22%,#000 22% 78%,transparent 78%) 0 18%/100% 46% no-repeat,linear-gradient(90deg,transparent 30%,#000 30% 47%,transparent 47% 53%,#000 53% 70%,transparent 70%) 0 100%/100% 38% no-repeat;opacity:.55';
  txt('Note', r, BOTTOM, V(0, 6), V(size[0], 18), 12, 'Center', '3D preview (RenderTexture)', { color: [.6, .55, .45, .7], italic: true });
  return r;
}

// H6 and D4 share one layout: stats 480 | doll 200 + equipment 440 over the bag 650 | stash / container 680.
// Every grid has 50 px cells. H6: full-height stash 10×10 under book tabs; D4: container level with the bag, tooltip above it.
function buildInventory(root, fullscreen, st) {
  const panel = rect((fullscreen ? 'Inventory' : 'Kit') + 'Panel', root, CENTER, V(0, fullscreen ? 0 : -60), V(1920, 1080));
  if (fullscreen) img('Back', panel, CENTER, V(0, 0), V(0, 0), [.02, .02, .02, .82], { stretch: 0 });
  const T = fullscreen ? -58 : -36, H = 964, gx = (680 - 10 * CELL) / 2;
  const sheet = img('Stats', panel, TOPLEFT, V(20, T), V(480, H), COL.white, { sprite: 'Panel' });
  buildStats(sheet, V(0, -34), 480, 120, false, 550);

  const doll = rect('Doll', panel, TOPLEFT, V(520, T), V(200, 440));
  img('Back', doll, CENTER, V(0, 0), V(0, 0), COL.panel, { stretch: 0 });
  img('ArchFrame', doll, TOP, V(0, -10), V(184, 384), COL.frame); dollPlaceholder(doll, 'Preview', TOP, V(0, -14), V(176, 376));
  txt('Title', doll, TOP, V(0, -402), V(196, 30), 20, 'Center', st.title, { color: COL.gold });

  const eq = rect('Equipment', panel, TOPLEFT, V(730, T), V(440, 440)); eq.eqScale = 440 / EQUIP_WIDTH;
  img('Back', eq, CENTER, V(0, 0), V(0, 0), COL.panel, { stretch: 0 });
  [['1', 0, 0], ['2', 453, 0], ['3', 0, 310], ['4', 529, 310]].forEach(([n, x, y]) => equipHeader(eq, n, x, y, n === '1' || n === '2' ? 154 : 78));
  EQUIP_SLOTS.forEach(([s, l, x, y, w, h]) => equipSlot(eq, s, l, x, y, w, h, st.equip[s]));

  const bag = rect('BagPanel', panel, TOPLEFT, V(520, T - 450), V(650, H - 450));
  img('Back', bag, CENTER, V(0, 0), V(0, 0), COL.panel, { stretch: 0 });
  txt('BagTitle', bag, TOPLEFT, V(16, -8), V(300, 24), 16, 'MidlineLeft', 'Backpack', { pivot: TOPLEFT, color: COL.gold });
  txt('Value', bag, TOPRIGHT, V(-112, -8), V(300, 24), 14, 'MidlineRight', st.value, { pivot: TOPRIGHT });
  btn('Sort', bag, TOPRIGHT, V(-12, -7), V(84, 26), 'Sort', { pivot: TOPRIGHT });
  grid(bag, 'Bag', V((650 - 10 * CELL) / 2, -48), 10, 5, st.bag, st.pouch);
  txt('Hints', bag, BOTTOM, V(0, 8), V(630, 56), 12, 'Center', fullscreen
    ? '[Drag] move   [R Click] equip / use / unequip   [Shift + L Click] quick transfer\n[Ctrl + Drag] split stack   [Drag outside] drop   ·   eye = not searched yet'
    : '[Drag] move   [R Click] equip / unequip   [Shift + L Click] to the stash and back   [Ctrl + Drag] split a stack\nA belt pouch opens its cells under the backpack; it comes off only while they are empty', { color: COL.textDim });

  // D4 container sits level with the bag (tooltip above it); the H6 stash runs the full height.
  const o = st.other, oy = fullscreen ? 450 : 0, other = rect('OtherPanel', panel, TOPLEFT, V(1220, T - oy), V(680, H - oy));
  img('Back', other, CENTER, V(0, 0), V(0, 0), COL.panel, { stretch: 0 });
  txt('Title', other, TOPLEFT, V(16, -10), V(400, 30), 20, 'MidlineLeft', o.title, { pivot: TOPLEFT, color: COL.gold });
  if (fullscreen) {
    btn('TakeAll', other, TOPRIGHT, V(-10, -10), V(140, 32), 'Take all', { pivot: TOPRIGHT });
    grid(other, 'Other', V(gx, -50), 10, o.rows, o.items);
  } else {
    // Book tabs: page bookmarks sticking out of the stash's left edge, the open one merges with the panel.
    o.pages.forEach((p, i) => {
      const on = i === o.page, tab = img('Tab' + (i + 1), other, TOPLEFT, V(0, -60 - i * 104), V(on ? 46 : 40, 96), on ? COL.panel : COL.panelLight, { pivot: TOPRIGHT });
      if (on) img('Accent', tab, LEFT, V(0, 0), V(3, 96), COL.gold, { pivot: LEFT });
      txt('Label', tab, CENTER, V(0, 0), V(30, 90), 20, 'Center', p, { color: on ? COL.gold : COL.textDim, bold: true });
    });
    txt('Coins', other, TOPRIGHT, V(-15, -10), V(200, 30), 18, 'MidlineRight', o.coins, { pivot: TOPRIGHT, color: COL.gold });
    const vh = Math.min(o.rows, Math.floor((H - 220) / CELL)) * CELL + 8, vp = rect('Viewport', other, TOPLEFT, V(gx, -50), V(10 * CELL + 14, vh)); vp.el.classList.add('scroll');
    grid(vp, 'Other', V(0, 0), 10, o.rows, o.items);
    img('Frame', other, TOPLEFT, V(10, -54 - vh), V(660, 2), COL.frame, { pivot: TOPLEFT });
    txt('Used', other, TOPLEFT, V(16, -62 - vh), V(400, 26), 15, 'MidlineLeft', o.used, { pivot: TOPLEFT, color: COL.textDim });
    txt('Hints', other, TOPLEFT, V(16, -96 - vh), V(648, 120), 14, 'TopLeft', o.hint, { pivot: TOPLEFT, color: COL.textDim });
  }
  if (st.tooltip) {
    const t = rect('Tooltip', panel, TOPLEFT, st.tooltip.pos, V(380, st.tooltip.h || 240));
    img('Back', t, CENTER, V(0, 0), V(0, 0), [.03, .03, .03, .96], { stretch: 0 });
    img('Frame', t, TOP, V(0, 0), V(380, 3), COL.frame);
    txt('Text', t, CENTER, V(0, 0), V(0, 0), 15, 'TopLeft', st.tooltip.text, { stretch: 12 });
  }
  return panel;
}

// ---------- hub pages ----------
function hubPages(root, title, build) {
  const panel = rect('Pages', root, CENTER, V(0, 0), V(0, 0), { stretch: 0 });
  img('Back', panel, CENTER, V(0, 0), V(0, 0), COL.black, { stretch: 0 });
  build(panel);
  const bar = rect('TopBar', panel, TOP, V(0, 0), V(0, 82), { xStretch: true });
  img('Back', bar, CENTER, V(0, 0), V(0, 0), [0, 0, 0, .94], { stretch: 0 });
  img('Rule', bar, BOTTOM, V(0, 0), V(0, 2), COL.frame, { xStretch: true });
  txt('Title', bar, LEFT, V(40, 0), V(900, 60), 30, 'MidlineLeft', title, { color: COL.gold });
  txt('Close', bar, RIGHT, V(-30, 0), V(300, 60), 18, 'MidlineRight', '[Esc] Close', { color: COL.textDim });
}

// A hub page as a see-through window over the world (Party Board, Book of Descents).
function hubWindow(root, title, size, build) {
  img('Dim', root, CENTER, V(0, 0), V(0, 0), [0, 0, 0, .3], { stretch: 0 });
  const w = img('Window', root, CENTER, V(0, 0), size, [.03, .025, .02, .78]);
  w.el.style.boxShadow = `inset 0 0 0 2px ${rgba(COL.frame)}, 0 24px 70px rgba(0,0,0,.6)`;
  build(w);
  const bar = rect('TopBar', w, TOP, V(0, 0), V(0, 64), { xStretch: true });
  img('Back', bar, CENTER, V(0, 0), V(0, 0), [0, 0, 0, .45], { stretch: 0 });
  img('Rule', bar, BOTTOM, V(0, 0), V(0, 2), COL.frame, { xStretch: true });
  txt('Title', bar, LEFT, V(28, 0), V(800, 50), 28, 'MidlineLeft', title, { color: COL.gold });
  txt('Close', bar, RIGHT, V(-24, 0), V(300, 50), 17, 'MidlineRight', '[Esc] Close', { color: COL.textDim });

  return w;
}

const memberText = (m, big) => `<color=${m.me ? '#ffd98c' : '#f2ede0'}>${m.name}</color>\n<size=75%><color=#c8e632>Lv. ${m.lv}</color> ${m.cls}</size>`
  + (big && m.xp ? `\n<size=62%><color=#b9b29a>${m.xp}</color>  ·  <color=#7fd4c8>${m.gear}</color></size>` : '');

// Party Board: three full-height slots, you in the middle; an empty side slot is a big "+" that invites a player.
function buildParty(w) {
  const b = D.board;
  b.members.forEach((m, i) => {
    const me = m && m.me, size = me ? V(340, 600) : V(290, 540);
    const c = rect(me ? 'You' : 'Slot' + i, w, TOP, V((i - 1) * 375, me ? -100 : -130), size);
    img('Back', c, CENTER, V(0, 0), V(0, 0), [.02, .02, .02, m ? .75 : .35], { stretch: 0 })
      .el.style.boxShadow = `inset 0 0 0 ${me ? 3 : 2}px ${rgba(me ? COL.gold : m ? COL.frame : [.45, .36, .22, .5])}`;
    if (m) {
      dollPlaceholder(c, 'Preview', TOP, V(0, -6), V(size[0] - 12, size[1] - (me ? 110 : 90))).el.style.background = 'radial-gradient(ellipse at 50% 45%, #2a231a, #0a0806 75%)';
      const band = img('NameBand', c, BOTTOM, V(0, 3), V(size[0] - 6, me ? 104 : 84), [0, 0, 0, .6]);
      txt('Name', band, CENTER, V(0, 0), V(0, 0), me ? 25 : 21, 'Center', memberText(m, me), { stretch: 4 });
      if (m.leader) txt('Leader', c, TOP, V(0, -12), V(200, 22), 14, 'Center', 'LEADER', { color: COL.gold, bold: true });
    } else {
      const plus = btn('Invite', c, CENTER, V(0, 30), V(150, 150), '+', { sprite: 'Knob', color: [.85, .72, .45, .12], fs: 120, textColor: [.85, .72, .45, .8] });
      plus.label.el.style.lineHeight = '1';
      txt('Caption', c, CENTER, V(0, -80), V(260, 28), 18, 'Center', 'Invite a player', { color: COL.textDim });
    }
  });
  btn('LeaveParty', w, TOP, V(0, -718), V(300, 46), 'Leave Party', { fs: 18 });
  txt('Notice', w, BOTTOM, V(0, 26), V(900, 30), 18, 'Center', b.notice, { color: [1, .78, .45, 1] });
}

// Book of Descents: map page on the left, run page on the right, a thin footer for the dev buttons.
function buildDescent(w) {
  const b = D.board, dim = { color: COL.textDim, bold: true };
  img('Spine', w, TOP, V(0, -90), V(2, 540), [.45, .36, .22, .6]);
  const L = rect('MapPage', w, TOP, V(-300, -86), V(540, 560));
  txt('Label', L, TOP, V(0, 0), V(540, 24), 15, 'Center', 'MAP', dim);
  const pic = img('Picture', L, TOP, V(0, -32), V(500, 260), COL.frame);
  // Placeholder for the map's key art (picture icon + caption) until the art exists.
  const art = rect('Art', pic, CENTER, V(0, 0), V(0, 0), { stretch: 2 });
  art.el.style.background = 'radial-gradient(ellipse at 50% 35%, #3a2f22, #120e0a 80%)';
  art.el.innerHTML = '<svg viewBox="0 0 120 90" width="120" height="90" style="position:absolute;left:188px;top:66px;opacity:.45" fill="none" stroke="#d9b873" stroke-width="3" stroke-linejoin="round">'
    + '<rect x="4" y="4" width="112" height="82" rx="6"/><circle cx="82" cy="28" r="9"/><path d="M10 78L42 40L64 64L78 52L110 78Z" fill="#d9b873" fill-opacity=".35"/></svg>';
  txt('Note', art, BOTTOM, V(0, 50), V(400, 20), 13, 'Center', 'map art (placeholder)', { color: [.6, .55, .45, .7], italic: true });
  ['Prev', 'Next'].forEach((n, i) => btn(n, pic, i ? RIGHT : LEFT, V(0, 0), V(40, 64), i ? '›' : '‹', { pivot: CENTER, fs: 34, color: [0, 0, 0, .75], textColor: COL.gold }));
  txt('Title', L, TOP, V(0, -306), V(500, 36), 28, 'Center', b.mapTitle, { color: COL.gold, bold: true });
  txt('Info', L, TOP, V(0, -350), V(500, 100), 16, 'Top', b.mapInfo, { color: [.75, .71, .62, 1] });

  const R = rect('RunPage', w, TOP, V(300, -86), V(540, 560));
  txt('Label', R, TOP, V(0, 0), V(540, 24), 15, 'Center', 'QUEUE', dim);
  ['Solo', 'Trio'].forEach((q, i) => {
    const on = i === b.queue, t = btn('Queue' + q, R, TOP, V((i - .5) * 170, -32), V(160, 48), q, { fs: 21, color: on ? [.3, .24, .14, .97] : COL.panelLight, textColor: on ? COL.gold : COL.text });
    if (on) t.el.style.boxShadow = `inset 0 0 0 2px ${rgba(COL.gold)}`;
  });
  txt('QueueNote', R, TOP, V(0, -88), V(540, 22), 14, 'Center', b.queueNote, { color: COL.textDim });
  txt('PartyLabel', R, TOP, V(0, -134), V(540, 24), 15, 'Center', 'PARTY  ' + b.partyCode, dim);
  [b.members[1], b.members[0], b.members[2]].forEach((m, i) => {
    const c = img('Member' + i, R, TOP, V((i - 1) * 170, -166), V(160, 64), [.02, .02, .02, m ? .7 : .3]);
    c.el.style.boxShadow = `inset 0 0 0 1px ${rgba(m && m.me ? COL.gold : COL.frame)}`;
    txt('Text', c, CENTER, V(0, 0), V(0, 0), 17, 'Center', m ? memberText(m) : '<color=#6f6a5f>+  Open</color>', { stretch: 4 });
  });
  txt('Notice', R, BOTTOM, V(0, 108), V(540, 28), 17, 'Center', b.notice, { color: [1, .78, .45, 1] });
  btn('Start', R, BOTTOM, V(0, 0), V(500, 92), 'Start', { fs: 40, bold: true, color: [.3, .22, .1, .97], textColor: COL.gold }).el.style.boxShadow = `inset 0 0 0 2px ${rgba(COL.gold)}`;

  img('FooterRule', w, BOTTOM, V(0, 58), V(1160, 1), [.45, .36, .22, .6]);
  ['Wipe Save', 'Squire Kit', 'Max Level'].forEach((t, i) => btn(t.replace(' ', ''), w, BOTTOMRIGHT, V(-20 - i * 128, 12), V(120, 34), t, { fs: 14, color: [.22, .1, .07, .9], textColor: [.9, .75, .65, 1] }));
  txt('Dev', w, BOTTOMRIGHT, V(-20 - 3 * 128, 12), V(60, 34), 13, 'MidlineRight', 'DEV', dim);
}

function buildSkills(lobby, mode) {
  const k = D.skills, page = rect('Skills', lobby, CENTER, V(0, 0), V(0, 0), { stretch: 0 });
  const sheet = img('Stats', page, TOPLEFT, V(20, -96), V(530, 964), COL.white, { sprite: 'Panel' });
  buildStats(sheet, V(0, -34), 530, 130, false, 530);
  const bar = rect('Tabs', page, TOP, V(0, -104), V(620, 40));
  ['Perks and Skills', 'Spell Wheels'].forEach((m, i) => {
    const on = (mode === 'wheels') === (i === 1);
    const t = btn('Tab' + m.replace(/ /g, ''), bar, LEFT, V(i * 320, 0), V(300, 40), m, { sprite: 'Glow', color: on ? COL.white : COL.clear, fs: 23, pivot: LEFT, textColor: on ? COL.white : COL.textDim });
  });
  img('TitleRule', page, TOP, V(0, -146), V(620, 2), COL.frame);
  txt('SubclassText', page, TOP, V(0, -160), V(900, 24), 13, 'Center', k.subclassText, { color: COL.textDim });

  if (mode !== 'wheels') {
    const ch = rect('Character', page, CENTER, V(0, 0), V(0, 0), { stretch: 0 });
    dollPlaceholder(ch, 'Doll', TOP, V(0, -205), V(480, 590)).el.style.background = 'radial-gradient(ellipse at 50% 45%, #241e17, #000 70%)';
    img('Arch', ch, TOP, V(0, -190), V(532, 620), LINE, { sprite: 'Arch' });
    img('ArchBase', ch, TOP, V(0, -811), V(440, 2), LINE);
    k.subclasses.forEach((s, i) => {
      const t = btn('Subclass' + i, page, TOP, V((i - 1) * 150, -828), V(60, 60), '', { sprite: 'Knob', color: i === k.subclass ? [.55, .45, .28, 1] : [.12, .1, .08, 1] });
      img('Rim', t, CENTER, V(0, 0), V(60, 60), i === k.subclass ? COL.gold : LINE, { sprite: 'Circle' });
      if (s.icon) img('Icon', t, CENTER, V(0, 0), V(40, 40), COL.white, { src: s.icon });
      txt('Name', t, BOTTOM, V(0, -24), V(150, 22), 14, 'Center', s.name, { color: i === k.subclass ? COL.gold : COL.text });
    });
    k.perkSlots.forEach((p, i) => abilityIcon('PerkSlot' + i, ch, TOP, V((i - 1.5) * 122, -992), 'Diamond', 104, p));
    k.skillSlots.forEach((p, i) => abilityIcon('SkillSlot' + i, ch, TOP, V(i === 0 ? -330 : 330, -984), 'Square', 88, p));
  } else buildSpells(page);

  const pool = img('Pool', page, TOPRIGHT, V(-20, -96), V(530, 964), COL.white, { sprite: 'Panel' });
  const content = rect('Content', pool, TOP, V(0, 0), V(0, 0), { stretch: 0 });
  let y = 9;
  const section = (name, cell, cols, sp, items) => {
    const band = img(name + 'Band', content, TOP, V(0, -y), V(470, 38), [0, 0, 0, .35], { pivot: TOP });
    txt(name + 'Title', band, CENTER, V(0, 0), V(0, 0), 22, 'Center', name, { stretch: 0, color: COL.text });
    y += 48;
    const rows = Math.ceil(items.length / cols), gw = cols * cell + (cols - 1) * sp[0];
    const g = rect(name, content, TOP, V(0, -y), V(470, rows * cell + (rows - 1) * sp[1]), { pivot: TOP });
    items.forEach((a, i) => abilityIcon(a.name || name, g, TOPLEFT, V((470 - gw) / 2 + i % cols * (cell + sp[0]) + cell / 2, -Math.floor(i / cols) * (cell + sp[1]) - cell / 2), a.sprite, a.size, a));
    y += rows * cell + (rows - 1) * sp[1] + 14;
  };
  section('Perks', 104, 4, [18, 14], k.perks);
  section('Skills', 104, 4, [18, 14], k.skills);
  if (k.spells.length) section('Spells', 92, 5, [2, 20], k.spells);
  txt('Hint', pool, TOP, V(0, -918), V(470, 40), 12, 'Center',
    'Drag a perk, a skill or a spell onto a slot  ·  click a perk to equip or remove it  ·  LMB / RMB on a skill binds it to Q / E, RMB on a Q / E slot empties it, LMB / RMB on a spell puts it into wheel I / II', { color: COL.textDim });
  if (k.tooltip && mode !== 'wheels') tooltip(page, 'Tooltip', TOPLEFT, V(1390 - 340 - 20, -300), 340, 112, k.tooltip);
}

function buildSpells(page) {
  const k = D.skills, sp = rect('Spells', page, CENTER, V(0, 0), V(0, 0), { stretch: 0 });
  const g = rect('Wheels', sp, CENTER, V(0, 0), V(0, 0), { stretch: 0 });
  txt('Info', g, TOP, V(0, -232), V(820, 24), 13, 'Center', `Each wheel holds ${k.wheelSize} spells  ·  wheel I opens with the memory skill put on Q, wheel II with the one on E`, { color: COL.textDim });
  for (let w = 0; w < 2; w++) {
    const ring = rect('Wheel' + (w + 1), g, TOP, V((w * 2 - 1) * 205, -600), V(520, 520), { pivot: CENTER, scale: .78 });
    if (k.wheelInactive[w]) ring.el.style.opacity = .35;
    const slots = k.wheels[w], at = polyWheel(ring, 250, 96, k.wheelSize, i => i === k.wheelHover[w] ? SECTOR_ON
      : slots[i] && slots[i].icon ? { ...SECTOR, stroke: slots[i].frame || LINE } : SECTOR);
    txt('Numeral', ring, CENTER, V(0, 18), V(140, 50), 38, 'Center', w ? 'II' : 'I', { color: COL.gold, bold: true });
    txt('Title', ring, CENTER, V(0, -22), V(150, 36), 13, 'Center', k.wheelTitles[w], { color: COL.text });
    for (let i = 0; i < k.wheelSize; i++) {
      const s = img('Slot' + i, ring, CENTER, at(i), V(84, 84), [.05, .045, .04, .92]);
      s.el.style.boxShadow = `inset 0 0 0 2px ${rgba(slots[i] && slots[i].icon && slots[i].frame || LINE)}`;
      if (slots[i] && slots[i].icon) img('Icon', s, CENTER, V(0, 0), V(76, 76), COL.white, { src: slots[i].icon });
    }
    if (k.wheelInactive[w]) txt('Inactive' + (w + 1), g, TOP, V((w * 2 - 1) * 205, -600), V(320, 50), 28, 'Center', 'INACTIVE', { pivot: CENTER, color: COL.textDim, bold: true });
  }
  txt('Hint', g, TOP, V(0, -990), V(820, 40), 13, 'Center', 'Drag a spell onto a wheel slot  ·  click a slot or drag it off to remove the spell  ·  LMB / RMB on a spell puts it into wheel I / II', { color: COL.textDim });
}

function buildMerchants(lobby) {
  const m = D.merchant, page = rect('Merchants', lobby, CENTER, V(0, 0), V(0, 0), { stretch: 0 });
  const counter = img('Counter', page, TOP, V(-270, -96), V(940, 964), COL.white, { sprite: 'Panel' });
  txt('Title', counter, TOP, V(0, -30), V(460, 36), 26, 'Center', m.title, { color: COL.gold, bold: true });
  txt('Description', counter, TOP, V(0, -68), V(840, 24), 15, 'Center', m.description, { color: COL.textDim });
  ['All', 'Weapons', 'Armor', 'Consumables', 'Utility', 'Treasure'].forEach((f, i) =>
    btn('Filter' + f, counter, TOP, V((i - 2.5) * 140, -104), V(132, 34), f, { color: i === m.filter ? m.filterOn : [.05, .045, .04, .9], textColor: i === m.filter ? COL.gold : COL.white }));
  const vp = rect('Viewport', counter, TOP, V(0, -154), V(80 * 10 + 8 * 9, 774)); vp.el.style.overflow = 'hidden';
  m.wares.forEach((w, i) => {
    const r = img('Ware', vp, TOPLEFT, V(i % 10 * 88, -Math.floor(i / 10) * 88), V(80, 80), w.bg || [.09, .08, .07, .95]);
    r.el.style.boxShadow = `inset 0 0 0 1px ${rgba(D.rarity[w.rarity || 'Common'].frame)}`;
    if (w.hover) r.el.style.boxShadow = `inset 0 0 0 2px ${rgba(COL.gold)}`;
    if (w.icon) img('Icon', r, CENTER, V(0, 0), V(68, 68), COL.white, { src: ICON(w.icon) });
    txt('Price', r, BOTTOMRIGHT, V(-5, 3), V(60, 16), 13, 'BottomRight', String(w.price), { color: [1, .85, .4, 1], bold: true });
    if (w.cant) r.el.style.opacity = .45;
  });
  const purse = img('Purse', page, TOP, V(480, -96), V(520, 964), COL.white, { sprite: 'Panel' });
  txt('Title', purse, TOP, V(0, -34), V(460, 36), 23, 'Center', 'Your Purse', { color: COL.gold });
  img('CoinsIcon', purse, TOP, V(-84, -84), V(64, 64), COL.white, { src: ICON('GoldCoins') });
  txt('Coins', purse, TOP, V(54, -98), V(200, 44), 36, 'MidlineLeft', m.coins);
  txt('Note', purse, TOP, V(0, -160), V(420, 44), 14, 'Top', 'Purchases land in the stash. Coins are taken from the stash first, then from the kit bag.', { color: COL.textDim });
  img('Rule', purse, TOP, V(0, -216), V(420, 2), COL.frame);
  img('DetailsIcon', purse, TOP, V(0, -236), V(150, 150), COL.white, { src: ICON(m.detailsIcon) });
  txt('Details', purse, TOP, V(0, -400), V(420, 420), 16, 'TopLeft', m.details, { color: COL.text });
  txt('Status', purse, BOTTOM, V(0, 44), V(440, 50), 17, 'Center', m.status);
}

// ---------- overlays ----------
function buildWheelHud(root) {
  const w = D.wheel, p = rect('SpellWheel', root, CENTER, V(0, 0), V(500, 500));
  txt('Title', p, TOP, V(0, 0), V(400, 30), 20, 'Center', w.title, { pivot: TOP, color: COL.gold });
  const at = polyWheel(p, 220, 72, w.slots.length, i => i === w.selected ? SECTOR_ON : SECTOR);
  const slots = rect('Slots', p, CENTER, V(0, 0), V(0, 0));
  w.slots.forEach((s, i) => {
    const [name, info] = s.name.split('\n'), p0 = at(i), r = img('Slot', slots, CENTER, V(p0[0], p0[1] + 10), V(68, 68), [.05, .045, .04, .92]);
    r.el.style.boxShadow = `inset 0 0 0 2px ${rgba(i === w.selected ? COL.gold : LINE)}`;
    if (s.charges === 0) r.el.style.opacity = .5;
    if (s.icon) img('Icon', r, CENTER, V(0, 0), V(60, 60), COL.white, { src: s.icon });
    if (info) txt('Info', r, BOTTOMRIGHT, V(-4, 6), V(60, 16), 12, 'BottomRight', info.replace(/<\/?size[^>]*>/g, ''), { color: COL.white, bold: true });
    const bar = img('Bar', r, BOTTOM, V(0, 2), V(64, 4), [0, 0, 0, .8]);
    img('Fill', bar, CENTER, V(0, 0), V(64, 4), COL.gold, { sprite: 'UISprite', fill: s.fill });
    txt('Name', r, BOTTOM, V(0, -20), V(130, 18), 12, 'Center', name, { color: s.charges === 0 ? COL.textDim : COL.white });
  });
  img('Cursor', p, CENTER, w.cursor, V(14, 14), COL.gold, { sprite: 'Knob' });
  txt('Center', p, CENTER, V(0, 0), V(110, 40), 16, 'Center', w.center);
}

// Ornamental rule above / below the result title: fading line, end ticks, diamond in the middle.
function ornament(parent, y, w, c, flip) {
  const n = rect('Ornament', parent, CENTER, V(0, y), V(w, 24)), m = w / 2, k = flip ? -1 : 1, col = rgba([...c.slice(0, 3), 1]), id = 'orn' + wheelIds++;
  n.el.innerHTML = `<svg width="${w}" height="24" style="position:absolute;left:0;top:0;overflow:visible"><defs><linearGradient id="${id}">`
    + `<stop offset="0" stop-color="${col}" stop-opacity="0"/><stop offset=".5" stop-color="${col}"/><stop offset="1" stop-color="${col}" stop-opacity="0"/></linearGradient></defs>`
    + `<path d="M0 12H${w}M${m - 120} 12v${k * 8}M${m + 120} 12v${k * 8}" stroke="url(#${id})" stroke-width="2" fill="none"/>`
    + `<path d="M${m - 60} 12H${m + 60}" stroke="${col}" stroke-width="1" transform="translate(0 ${k * 6})" opacity=".7"/>`
    + `<polygon points="${m},2 ${m + 10},12 ${m},22 ${m - 10},12" fill="${rgba([.06, .05, .04, 1])}" stroke="${col}" stroke-width="2"/>`
    + `<polygon points="${m},8 ${m + 4},12 ${m},16 ${m - 4},12" fill="${col}"/></svg>`;
}

function buildResult(root, r, details) {
  const p = rect('Result', root, CENTER, V(0, 0), V(0, 0), { stretch: 0 });
  img('Back', p, CENTER, V(0, 0), V(0, 0), [0, 0, 0, .85], { stretch: 0 });
  ornament(p, 196, 760, r.color, false);
  const t = txt('Title', p, CENTER, V(0, 120), V(1200, 110), 84, 'Center', r.title, { bold: true, color: r.color });
  Object.assign(t.el.style, { fontFamily: '"Trajan Pro", "Cinzel", Georgia, "Times New Roman", serif', letterSpacing: '16px', paddingLeft: '16px', textShadow: `0 0 28px ${rgba([...r.color.slice(0, 3), .55])}, 0 3px 0 #000` });
  ornament(p, 44, 760, r.color, true);
  btn('Details', p, CENTER, V(0, -40), V(300, 48), 'Show details', { color: [.05, .045, .04, .9], textColor: COL.text }).el.style.boxShadow = `inset 0 0 0 1px ${rgba(LINE)}`;
  btn('Return', p, CENTER, V(0, -104), V(300, 54), 'Return to the hub');
  if (!details) return;

  const w = img('DetailsWindow', p, CENTER, V(0, -40), V(900, 560), COL.white, { sprite: 'Panel' });
  txt('Title', w, TOP, V(0, -30), V(600, 36), 26, 'Center', 'Run Details', { color: COL.gold, bold: true });
  txt('Stub', w, CENTER, V(0, 0), V(700, 120), 20, 'Center', 'Placeholder — the contents of this window are not decided yet', { color: COL.textDim, italic: true });
  btn('Close', w, BOTTOM, V(0, 40), V(200, 44), 'Close');
}

function buildPause(root, settings) {
  const p = rect('Pause', root, CENTER, V(0, 0), V(0, 0), { stretch: 0 });
  img('Back', p, CENTER, V(0, 0), V(0, 0), [0, 0, 0, .6], { stretch: 0 });
  if (!settings) {
    const m = img('Main', p, CENTER, V(0, 0), V(360, 220), COL.panel);
    txt('Title', m, TOP, V(0, -36), V(320, 50), 30, 'Center', 'Menu', { color: COL.gold });
    btn('Resume', m, CENTER, V(0, 0), V(260, 48), 'Resume');
    btn('Settings', m, CENTER, V(0, -64), V(260, 48), 'Settings');
  } else {
    const s = img('Settings', p, CENTER, V(0, 0), V(460, 320), COL.panel);
    txt('Title', s, TOP, V(0, -36), V(420, 50), 30, 'Center', 'Settings', { color: COL.gold });
    txt('Volume', s, CENTER, V(0, 66), V(380, 30), 20, 'Left', D.pause.volume, { color: COL.text }); slider('Slider', s, CENTER, V(0, 30), V(380, 24), D.pause.volumeValue);
    txt('Sensitivity', s, CENTER, V(0, -14), V(380, 30), 20, 'Left', D.pause.sensitivity, { color: COL.text }); slider('Slider', s, CENTER, V(0, -50), V(380, 24), D.pause.sensitivityValue);
    btn('Back', s, CENTER, V(0, -118), V(200, 44), 'Back');
  }
}

function buildMap(root) {
  const size = 760, p = rect('Map', root, CENTER, V(0, 0), V(size + 40, size + 90));
  img('Back', p, CENTER, V(0, 0), V(0, 0), COL.panel, { stretch: 0 });
  txt('Title', p, TOP, V(0, -12), V(size, 34), 24, 'Center', D.map.title, { pivot: TOP, color: COL.gold });
  img('Frame', p, CENTER, V(0, -15), V(size + 8, size + 8), COL.frame);
  const map = img('Floor', p, CENTER, V(0, -15), V(size, size), [.9, .85, .7, 1]);
  map.el.style.overflow = 'hidden';
  const tiles = rect('Tiles', map, CENTER, V(0, 0), V(0, 0), { stretch: 0 }); floorTiles(tiles, 7, D.floor); tiles.el.style.filter = 'sepia(.55) brightness(.95)';
  const s = size / 7;
  D.floor.forEach((m, i) => txt('Module' + i, map, TOPLEFT, V(i % 7 * s + 4, -Math.floor(i / 7) * s - s / 2 + 20), V(s - 8, 40), 14, 'Center', D.moduleName(m), { color: [.25, .16, .08, 1], bold: true, pivot: TOPLEFT }));
  const pm = img('PortalMarker', map, TOPLEFT, V(5.5 * s, -1.5 * s), V(24, 24), [.35, .6, 1, 1], { sprite: 'Knob', pivot: CENTER }); pm.el.style.boxShadow = '0 0 0 1px #1a0f08';
  const ar = img('Arrow', map, TOPLEFT, V(3.4 * s, -3.6 * s), V(18, 18), [.95, .75, .2, 1], { sprite: 'Knob', pivot: CENTER });
  img('Tip', ar, CENTER, V(0, 12), V(5, 12), [.95, .75, .2, 1]); ar.el.style.transform = 'rotate(35deg)';
  txt('Hint', p, BOTTOM, V(0, 6), V(size, 20), 13, 'Center', 'M / Esc close', { pivot: BOTTOM, color: COL.textDim });
}

function buildHelp(root) {
  const p = rect('Help', root, TOPLEFT, V(100, -30), V(1100, 150), { pivot: TOPLEFT });
  img('Back', p, CENTER, V(0, 0), V(0, 0), [0, 0, 0, .75], { stretch: 0 });
  txt('Text', p, CENTER, V(0, 0), V(0, 0), 16, 'TopLeft', D.help, { stretch: 12 });
}

// ---------- character select ----------
function characterPage(root, name, title, mainLabel, secondLabel, nameText, o = {}) {
  const page = rect(name, root, CENTER, V(0, 0), V(0, 0), { stretch: 0 });
  if (o.back) img('Background', page, CENTER, V(0, 0), V(0, 0), [.035, .03, .027, 1], { stretch: 0 });
  txt('Title', page, TOPLEFT, V(56, -48), V(600, 60), 34, 'MidlineLeft', title, { color: COL.gold, bold: true });
  img('TitleRule', page, TOPLEFT, V(56, -112), V(380, 2), COL.frame);
  txt('Name', page, TOP, V(0, -150), V(900, 60), 36, 'Center', nameText, { color: COL.text });
  img('NameRule', page, TOP, V(0, -214), V(260, 2), COL.frame);
  btn(mainLabel, page, BOTTOM, V(0, 40), V(360, 86), mainLabel, { color: [.17, .16, .15, .97], fs: 32 });
  btn(secondLabel, page, BOTTOMLEFT, V(56, 40), V(220, 64), secondLabel, { fs: 22 });
  return page;
}
function characterCard(page, name, row, label, on) {
  const c = btn(name, page, TOPLEFT, V(56, -140 - row * 108), V(380, 96), label, { fs: 24, align: 'MidlineLeft', margin: [22, 0, 12, 0], textColor: COL.text, color: on ? [.3, .24, .14, .97] : COL.panelLight });
  if (on) c.el.style.boxShadow = `inset 0 0 0 2px ${rgba(COL.gold)}`;
  return c;
}

// ---------- screen list ----------
const SCREENS = [
  { group: 'Выбор персонажа', id: 'C1', name: 'Загрузка', meta: 'CharacterSelectScene · <code>LoadingView</code> · BuildLoading — чёрный экран с первого кадра · значок загрузки: весы, кость против горстки монет, качаются',
    build: r => buildLoading(r, D.loadingTitles.select, D.loadingStatus[0], .35) },
  { group: 'Выбор персонажа', id: 'C2', name: 'Выбор персонажа', meta: 'CharacterSelectScene · <code>CharacterSelectView</code> · фон = рендер таверны (3D, здесь заглушка) + Vignette',
    build: r => {
      const bd = img('Backdrop', r, CENTER, V(0, 0), V(0, 0), COL.black, { stretch: 0 }); bd.el.style.background = 'radial-gradient(ellipse at 52% 48%, #5a3b1c 0%, #22160c 35%, #050403 75%)';
      dollPlaceholder(bd, 'Character', CENTER, V(40, -60), V(420, 760)).el.style.background = 'none';
      img('Vignette', r, CENTER, V(0, 0), V(0, 0), COL.white, { stretch: 0, sprite: 'Vignette' }).el.style.background = 'radial-gradient(ellipse at center, transparent 45%, #000 100%)';
      const p = characterPage(r, 'Select', 'Select Character', 'Enter Hub', 'Delete', D.select.name);
      D.select.slots.forEach((t, i) => characterCard(p, 'Slot' + i, i, t, i === D.select.selected));
    } },
  { group: 'Выбор персонажа', id: 'C3', name: 'Создание персонажа', meta: 'CharacterSelectScene · <code>CharacterCreateView</code> · классы слева, в центре только гексаграмма класса и под ней описание (список статов убран)',
    build: r => {
      const p = characterPage(r, 'Create', 'Create Character', 'Create', 'Back', D.create.name, { back: true });
      D.classes.forEach((c, i) => characterCard(p, 'Class' + c.name, i, c.name, i === D.create.selected));
      const sheet = img('Class', p, TOP, V(0, -236), V(560, 560), COL.white, { sprite: 'Panel' });
      buildStats(sheet, V(0, -24), 560, 115, true, false);
      img('Rule', sheet, TOP, V(0, -386), V(420, 2), COL.frame);
      txt('Description', sheet, TOP, V(0, -404), V(480, 140), 19, 'Top', D.create.description, { color: COL.text });
      input('Nickname', p, BOTTOM, V(0, 150), V(360, 56), 'Nickname', { color: COL.panelLight, value: D.create.nickname, fs: 24 });
    } },

  { group: 'Хаб «Устье»', id: 'H1', name: 'HUD в хабе + подсказка станции', world: true, meta: 'HubScene · <code>DungeonHudView</code> без Minimap/Timer/Swarm/Floor · пояс 3 слева от Q, пояс 4 справа от E, эффекты ниже · <code>HubUiRoot</code>: StationPrompt, Notice',
    build: r => {
      buildHud(r, { hub: true });
      txt('StationPrompt', r, CENTER, V(0, -110), V(700, 30), 20, 'Center', D.hub.prompt, { color: COL.text });
      txt('Notice', r, TOP, V(0, -120), V(900, 30), 18, 'Center', D.hub.notice, { color: [1, .78, .45, 1] });
    } },
  { group: 'Хаб «Устье»', id: 'H2', name: 'Доска отряда', world: true, meta: 'HubScene · <code>HubBoardView</code> (режим Party) — полупрозрачное окно поверх хаба: ты в центре, по бокам слоты с «+» (пригласить), Leave Party под тобой',
    build: r => hubWindow(r, `${D.titles.board}  <size=60%><color=#9a9283>${D.board.partyCode}</color></size>`, V(1240, 860), buildParty) },
  { group: 'Хаб «Устье»', id: 'H3', name: 'Книга спусков', world: true, meta: 'HubScene · <code>HubBoardView</code> (режим Descent) — полупрозрачная книга: слева арт карты (заглушка), справа очередь Solo / Trio, отряд и Start; внизу только dev-кнопки',
    build: r => hubWindow(r, D.titles.descent, V(1200, 720), buildDescent) },
  { group: 'Хаб «Устье»', id: 'H4', name: 'Перки и навыки', meta: 'HubScene · <code>SkillsView</code> · лист атрибутов (список статов под гексаграммой листается: Defense / Offense / Speed / Healing / Other), кукла в арке, пул класса',
    build: r => hubPages(r, D.titles.skills, p => buildSkills(p, 'perks')) },
  { group: 'Хаб «Устье»', id: 'H5', name: 'Колёса заклинаний', meta: 'HubScene · <code>SpellsView</code> — вкладка Spell Wheels страницы навыков (класс с заклинаниями) · колесо — пятиугольник из секторов без внешней рамки, зазоры между секторами одинаковые, заливка — градиент от центра в прозрачность, под курсором светится весь сектор',
    build: r => hubPages(r, D.titles.skills, p => buildSkills(p, 'wheels')) },
  { group: 'Хаб «Устье»', id: 'H6', name: 'Снаряжение и сундук', meta: 'HubScene · <code>InventoryView</code> (LayoutLobbyStash) + <code>StashPagesView</code> · все ячейки 50 px, слоты брони = их размер в сумке, 4 кольца · сумка на поясе 2×2 · сундук напротив рюкзака: 100 ячеек (10×10), окно на 7 строк листается, страницы — закладки слева',
    build: r => hubPages(r, D.titles.kit, p => buildInventory(p, false, D.kit)) },
  { group: 'Хаб «Устье»', id: 'H7', name: 'Торговец', meta: 'HubScene · <code>MerchantsView</code> — один торговец на страницу',
    build: r => hubPages(r, D.titles.merchant, p => buildMerchants(p)) },

  { group: 'Подземелье', id: 'D1', name: 'Загрузка', meta: 'DungeonScene · <code>LoadingView</code>',
    build: r => buildLoading(r, D.loadingTitles.dungeon, D.loadingStatus[1], .72) },
  { group: 'Подземелье', id: 'D2', name: 'HUD', world: true, meta: 'DungeonScene · <code>DungeonHudView</code> · компас, здоровье, Q/E крупнее слотов пояса, пояс, оружие, миникарта, таймер, рой',
    build: r => buildHud(r, { prompt: true, swarm: true, readied: true }) },
  { group: 'Подземелье', id: 'D3', name: 'HUD — бой', world: true, meta: 'Тот же HUD: каст, полоса босса, прицел дальнего оружия, красная виньетка урона, кулдауны',
    build: r => buildHud(r, { cast: true, boss: true, aim: true, hurt: true, swing: true }) },
  { group: 'Подземелье', id: 'D4', name: 'Инвентарь + контейнер', meta: 'DungeonScene · <code>InventoryView</code> на весь экран (Tab) — раскладка как у H6: статы | кукла + снаряжение над рюкзаком | контейнер напротив рюкзака, тултип над ним · ячейки 50 px',
    build: r => { const w = img('World', r, CENTER, V(0, 0), V(0, 0), COL.black, { stretch: 0 }); w.el.className += ' world'; buildInventory(r, true, D.inv); } },
  { group: 'Подземелье', id: 'D5', name: 'Карта этажа', world: true, meta: 'DungeonScene · <code>MapView</code> (M)',
    build: r => buildMap(r) },
  { group: 'Подземелье', id: 'D6', name: 'Итог — выбрался', world: true, meta: 'DungeonScene · <code>ResultView</code>',
    build: r => buildResult(r, D.result.escaped) },
  { group: 'Подземелье', id: 'D7', name: 'Итог — погиб', world: true, meta: 'DungeonScene · <code>ResultView</code>',
    build: r => buildResult(r, D.result.died) },
  { group: 'Подземелье', id: 'D8', name: 'Итог — подробности', world: true, meta: 'DungeonScene · <code>ResultView</code> → Show details · заглушка, содержимое окна не решено',
    build: r => buildResult(r, D.result.escaped, true) },

  { group: 'Общие оверлеи', id: 'O1', name: 'Колесо заклинаний', world: true, meta: 'Hub + Dungeon · <code>SpellWheelView</code> — удержание Q/E у класса с заклинаниями · пятиугольник из секторов, выбранный сектор светится целиком',
    build: r => { buildHud(r, { hub: true }); buildWheelHud(r); } },
  { group: 'Общие оверлеи', id: 'O2', name: 'Меню паузы', world: true, meta: 'Hub + Dungeon · <code>PauseMenuView</code> (Esc)',
    build: r => buildPause(r, false) },
  { group: 'Общие оверлеи', id: 'O3', name: 'Настройки', world: true, meta: 'Hub + Dungeon · <code>PauseMenuView</code> → Settings',
    build: r => buildPause(r, true) },
  { group: 'Общие оверлеи', id: 'O4', name: 'Подсказка управления', world: true, meta: 'Hub + Dungeon · <code>HelpView</code> (H)',
    build: r => { buildHud(r, {}); buildHelp(r); } },

  { group: 'Служебные (dev)', id: 'X1', name: 'Dungeon Test · F2', world: true, meta: 'Тестовый матч · <code>DungeonTestView</code> (OnGUI, GUILayout.Window Rect(20,120,260,600)) + <code>FpsCounter</code> (только в редакторе)',
    build: r => {
      buildHud(r, {});
      const w = img('Window', r, TOPLEFT, V(20, -120), V(260, 600), [.2, .2, .2, .92], { sprite: 'UISprite', pivot: TOPLEFT });
      txt('Title', w, TOP, V(0, -4), V(260, 20), 13, 'Center', 'Dungeon Test · F2', { pivot: TOP, color: [.85, .85, .85, 1] });
      ['Skeleton Warrior', 'Skeleton Swordsman', 'Skeleton Archer', 'Skeleton Crossbowman', 'Bone Spider', 'Flying Head', 'Iron Juggernaut', 'Clear monsters'].forEach((n, i) =>
        btn(n, w, TOPLEFT, V(8, -30 - i * 24), V(244, 21), n, { pivot: TOPLEFT, color: [.33, .33, .33, 1], fs: 12, textColor: [.9, .9, .9, 1] }));
      txt('Fps', r, TOPLEFT, V(10, -10), V(300, 50), 27, 'TopLeft', '<color=#4f4>72 FPS  13.9 ms</color>', { pivot: TOPLEFT });
    } },
];