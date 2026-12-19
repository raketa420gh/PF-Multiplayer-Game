// Проверка макета: растр 0,2 м, поверхности для тела с запасом до стен 0,6 и высотой 1,8, подъём за шаг 0,3 м. Два прохода:
// закрытый (секреты заперты, лифт стоит) и открытый (плиты сдвинуты, лифт соединяет остановки).
// В комнате с options.jump платформы связывает прыжок: вверх или вниз до HOP_UP на HOP_RUN по горизонтали, через щель на одной высоте
// до GAP_RUN (прыжок игрока — 1,05 м вверх и 2,2 м вдаль), над линией прыжка нужно место для тела.
const { doorways, MIN_Y, MAX_Y, PITCH } = require('./roomkit');
const STEP = 0.2, EXT = 17.4, N = Math.round(2 * EXT / STEP), R_CELLS = 2, BODY = 1.8, CLIMB = 0.31, MIN_FLIGHT_W = 1.6, LANDING = 1.5, HOP_UP = 0.85, HOP_RUN = 1.4, GAP_RUN = 1.6;
// Растр N × NZ: у длинного зала (1 × 2 клетки) он тянется по z на шаг клетки дальше.
let NZ = N;
const toI = v => Math.floor((v + EXT) / STEP), toV = i => -EXT + (i + 0.5) * STEP;
const idx = (i, j) => i * NZ + j;
// Наклонный блок (q — кватернион Unity [x, y, z, w]): поворот вектора и отрезок вертикали (x, z) внутри блока.
const turn = ([x, y, z, w], [a, b, c]) => { const tx = 2 * (y * c - z * b), ty = 2 * (z * a - x * c), tz = 2 * (x * b - y * a); return [a + w * tx + y * tz - z * ty, b + w * ty + z * tx - x * tz, c + w * tz + x * ty - y * tx]; };
const span = (o, x, z) => {
  const inv = [-o.q[0], -o.q[1], -o.q[2], o.q[3]], p = turn(inv, [x - o.p[0], -o.p[1], z - o.p[2]]), d = turn(inv, [0, 1, 0]), lo = [-o.s[0] / 2, 0, -o.s[2] / 2], hi = [o.s[0] / 2, o.s[1], o.s[2] / 2];
  let t0 = -1e9, t1 = 1e9;
  for (let k = 0; k < 3; k++) {
    if (Math.abs(d[k]) < 1e-9) { if (p[k] < lo[k] || p[k] > hi[k]) return null; continue; }
    const a = (lo[k] - p[k]) / d[k], b = (hi[k] - p[k]) / d[k]; t0 = Math.max(t0, Math.min(a, b)); t1 = Math.min(t1, Math.max(a, b));
  }
  return t1 > t0 ? [t0, t1] : null;
};
const footprint = o => {
  if (o.q) { const c = [0, 1, 2, 3, 4, 5, 6, 7].map(i => turn(o.q, [(i & 1 ? 0.5 : -0.5) * o.s[0], i & 2 ? o.s[1] : 0, (i & 4 ? 0.5 : -0.5) * o.s[2]])); return [o.p[0] + Math.min(...c.map(v => v[0])), o.p[2] + Math.min(...c.map(v => v[2])), o.p[0] + Math.max(...c.map(v => v[0])), o.p[2] + Math.max(...c.map(v => v[2]))]; }
  const yaw = (o.ry || 0) * Math.PI / 180, c = Math.abs(Math.cos(yaw)), s = Math.abs(Math.sin(yaw));
  const w = o.s[0] * c + o.s[2] * s, d = o.s[0] * s + o.s[2] * c;
  return [o.p[0] - w / 2, o.p[2] - d / 2, o.p[0] + w / 2, o.p[2] + d / 2];
};
// Точка внутри повёрнутого прямоугольника: описанный прямоугольник закрывал бы диагональным граням лишнее.
const inside = (o, x, z) => {
  const yaw = (o.ry || 0) * Math.PI / 180, dx = x - o.p[0], dz = z - o.p[2];
  return Math.abs(dx * Math.cos(yaw) - dz * Math.sin(yaw)) <= o.s[0] / 2 && Math.abs(dx * Math.sin(yaw) + dz * Math.cos(yaw)) <= o.s[2] / 2;
};
const SOLID = new Set(['wall', 'column', 'floor', 'platform', 'pit', 'ceiling', 'upper', 'bars']);

function buildColumns(items, isOpen) {
  const solids = Array.from({ length: N * NZ }, () => []), tops = Array.from({ length: N * NZ }, () => []), ramps = new Set();
  const each = (o, fn) => {
    const [a, b, c, d] = footprint(o);
    for (let i = Math.max(0, toI(a + 1e-3)); i <= Math.min(N - 1, toI(c - 1e-3)); i++)
      for (let j = Math.max(0, toI(b + 1e-3)); j <= Math.min(NZ - 1, toI(d - 1e-3)); j++)
        if (toV(i) >= a && toV(i) <= c && toV(j) >= b && toV(j) <= d && ((o.ry || 0) % 90 === 0 || inside(o, toV(i), toV(j)))) fn(i, j);
  };
  for (const o of items) {
    if (!o.s) continue;
    const y0 = o.p[1], y1 = y0 + o.s[1];
    if (o.cat === 'stairs') {
      const yaw = (o.ry || 0) * Math.PI / 180, sn = Math.sin(yaw), cs = Math.cos(yaw);
      each(o, (i, j) => {
        const t = ((toV(i) - o.p[0]) * sn + (toV(j) - o.p[2]) * cs + o.s[2] / 2) / o.s[2], y = y0 + o.s[1] * Math.max(0, Math.min(1, t));
        tops[idx(i, j)].push(y); ramps.add(`${idx(i, j)}|${Math.round(y * 100)}`); solids[idx(i, j)].push([y0 - 0.6, y - 0.02]);
      });
    } else if (SOLID.has(o.cat)) {
      const isWalk = o.cat === 'floor' || o.cat === 'platform';
      each(o, (i, j) => { solids[idx(i, j)].push([y0, y1 - (isWalk ? 0.001 : 0)]); if (isWalk) tops[idx(i, j)].push(y1); });
    } else if (o.q) each(o, (i, j) => { const s = span(o, toV(i), toV(j)); if (s) solids[idx(i, j)].push(s); });
    else if (o.cat === 'prop' && o.s[1] > 0.3) each(o, (i, j) => solids[idx(i, j)].push([y0, y1]));
    else if (o.cat === 'trap' && o.name === 'SecretDoor' && !isOpen) each(o, (i, j) => solids[idx(i, j)].push([y0, y1]));
    else if (o.cat === 'trap' && o.name === 'Lift') {
      for (const y of [y0, y0 + (isOpen ? o.travel : 0)]) each(o, (i, j) => tops[idx(i, j)].push(y));
      if (!isOpen) each(o, (i, j) => { for (let k = 0; k < tops[idx(i, j)].length; k++) if (Math.abs(tops[idx(i, j)][k] - y0) < 1e-6) tops[idx(i, j)][k] = y0; });
    }
  }
  return { solids, tops, ramps };
}

function nodes({ solids, tops, ramps }) {
  // Высота, на которой тело умещается в столбце; затем эрозия по радиусу.
  // Настоящая поверхность марша идёт до 0,35 м выше линии «низ → верх» (призма в CatacombKit).
  const free = (c, y, body, margin) => !solids[c].some(([a, b]) => b > y + margin && a < y + body);
  const ok = new Map();
  for (let i = R_CELLS; i < N - R_CELLS; i++) for (let j = R_CELLS; j < NZ - R_CELLS; j++) {
    for (const y of tops[idx(i, j)]) {
      let good = true;
      const body = BODY + (ramps.has(`${idx(i, j)}|${Math.round(y * 100)}`) ? 0.4 : 0);
      for (let a = -R_CELLS; a <= R_CELLS && good; a++) for (let b = -R_CELLS; b <= R_CELLS && good; b++)
        if (a * a + b * b <= R_CELLS * R_CELLS + 1) good = free(idx(i + a, j + b), y, body, a || b ? 0.55 : 0.31);
      if (good) { const c = idx(i, j); if (!ok.has(c)) ok.set(c, []); ok.get(c).push(y); }
    }
  }
  return ok;
}

/// Узлы, куда из узла (c, y) можно допрыгнуть.
const hopper = (ok, { solids }) => (c, y) => {
  const out = [], ci = Math.floor(c / NZ), cj = c % NZ, r = Math.ceil(GAP_RUN / STEP);
  for (let a = -r; a <= r; a++) for (let b = -r; b <= r; b++) {
    const i = ci + a, j = cj + b, dist = Math.hypot(a, b) * STEP, list = i < 0 || j < 0 || i >= N || j >= NZ ? null : ok.get(idx(i, j));
    if (!list || dist > GAP_RUN || dist < STEP * 1.5) continue;
    for (const y2 of list) {
      const dy = Math.abs(y2 - y), top = Math.max(y, y2), steps = Math.max(Math.abs(a), Math.abs(b));
      if (dy > HOP_UP || dist > (dy > CLIMB ? HOP_RUN : GAP_RUN)) continue;
      let clear = true;
      for (let t = 0; t <= steps && clear; t++) clear = !solids[idx(Math.round(ci + a * t / steps), Math.round(cj + b * t / steps))].some(([s0, s1]) => s1 > top + 0.05 && s0 < top + BODY);
      if (clear) out.push([idx(i, j), y2]);
    }
  }
  return out;
};

function flood(ok, seeds, extra = [], hop) {
  const seen = new Set(), q = [...seeds], key = (c, y) => `${c}|${Math.round(y * 100)}`;
  seeds.forEach(([c, y]) => seen.add(key(c, y)));
  while (q.length) {
    const [c, y] = q.pop();
    for (const e of extra) if (e.from.has(c) && Math.abs(e.y0 - y) < 0.05) for (const n of e.to) if (!seen.has(key(n[0], n[1]))) { seen.add(key(n[0], n[1])); q.push(n); }
    for (const d of [NZ, -NZ, 1, -1]) {
      const n = c + d; const list = ok.get(n); if (!list) continue;
      for (const y2 of list) if (Math.abs(y2 - y) <= CLIMB && !seen.has(key(n, y2))) { seen.add(key(n, y2)); q.push([n, y2]); }
    }
    if (hop) for (const n of hop(c, y)) if (!seen.has(key(n[0], n[1]))) { seen.add(key(n[0], n[1])); q.push(n); }
  }
  return seen;
}

const near = (ok, seen, x, y, z, reach, up = 1.8) => {
  const ci = toI(x), cj = toI(z), r = Math.ceil(reach / STEP);
  for (let a = -r; a <= r; a++) for (let b = -r; b <= r; b++) {
    const c = idx(ci + a, cj + b); const list = ok.get(c); if (!list) continue;
    for (const yy of list) if (Math.abs(yy - y) <= up && seen.has(`${c}|${Math.round(yy * 100)}`)) return true;
  }
  return false;
};

function validate(room) {
  const items = room.items, errors = [], warnings = [], maxY = room.maxY || MAX_Y, far = room.long ? PITCH : 0;
  NZ = N + Math.round(far / STEP);
  for (const o of items) {
    if (o.cat !== 'ceiling' && o.name !== 'Sky' && (o.p[1] < MIN_Y - 0.61 || o.p[1] + (o.s ? o.s[1] : 0) > maxY + 0.61)) errors.push(`${o.id} ${o.name}: y вне ${MIN_Y}…${maxY}`);
    if (o.cat === 'decor') { if (Math.abs(o.p[0]) > 17.1 || o.p[2] < -17.1 || o.p[2] > far + 17.1) errors.push(`${o.id} ${o.name}: вне клетки`); }
    else if (o.s && o.cat !== 'upper' && o.cat !== 'ceiling' && o.cat !== 'shell') { const f = footprint(o); if (Math.min(...f) < -17.11 || Math.max(f[0], f[2]) > 17.11 || f[3] > far + 17.11) errors.push(`${o.id} ${o.name}: вне клетки`); }
    if (o.cat === 'stairs') {
      if (o.s[0] < MIN_FLIGHT_W) errors.push(`${o.id}: марш уже ${MIN_FLIGHT_W} м`);
      if (o.s[1] / o.s[2] > 0.85) errors.push(`${o.id}: марш круче 40° (${o.s[1]}/${o.s[2]})`);
      if ((o.ry || 0) % 90) errors.push(`${o.id}: марш не по осям`);
    }
    if (o.cat === 'prop' && o.s[1] > 0.3 && o.s[1] < 0.3) warnings.push(o.id);
  }
  const closedCols = buildColumns(items, false), openCols = buildColumns(items, true);
  const closed = nodes(closedCols), open = nodes(openCols);
  const doors = doorways(room.corner, room.long).map(([x, z, axis]) => axis === 'x' ? [x, z - Math.sign(z) * 0.7] : [x - Math.sign(x) * 0.7, z]);
  const seedOf = (ok, x, z) => { const c = idx(toI(x), toI(z)), l = ok.get(c); return l && l.some(y => Math.abs(y) < 0.3) ? [[c, l.find(y => Math.abs(y) < 0.3)]] : []; };
  const seeds = doors.flatMap(([x, z]) => seedOf(closed, x, z));
  if (seeds.length < doors.length) errors.push(`свободных проёмов ${seeds.length} из ${doors.length}`);
  const seen = flood(closed, seeds.slice(0, 1), [], room.jump && hopper(closed, closedCols));
  doors.forEach(([x, z]) => { const s = seedOf(closed, x, z)[0]; if (s && !seen.has(`${s[0]}|${Math.round(s[1] * 100)}`)) errors.push(`проём (${x}, ${z}) не связан с остальными`); });

  const lifts = items.filter(o => o.name === 'Lift'), extra = [];
  for (const l of lifts) {
    const cells = y => { const out = []; const [a, b, c, d] = footprint(l); for (let i = toI(a); i <= toI(c); i++) for (let j = toI(b); j <= toI(d); j++) { const list = open.get(idx(i, j)); if (list && list.some(v => Math.abs(v - y) < 0.05)) out.push([idx(i, j), y]); } return out; };
    const top = cells(l.p[1]), bottom = cells(l.p[1] + l.travel);
    if (!top.length || !bottom.length) errors.push(`${l.id}: кабине негде стоять (верх ${top.length}, низ ${bottom.length})`);
    extra.push({ from: new Set(top.map(n => n[0])), y0: l.p[1], to: bottom }, { from: new Set(bottom.map(n => n[0])), y0: l.p[1] + l.travel, to: top });
  }
  const openSeeds = doors.flatMap(([x, z]) => seedOf(open, x, z)).slice(0, 1);
  const seenOpen = flood(open, openSeeds, extra, room.jump && hopper(open, openCols));
  const secretDoors = items.filter(o => o.name === 'SecretDoor').length;
  if ((secretDoors || lifts.length) && seenOpen.size <= seen.size + 20) errors.push(`секрет ничего не открывает: узлов закрыто ${seen.size}, открыто ${seenOpen.size}`);
  const closedY = new Set([...seen].map(k => +k.split('|')[1] / 100));
  const unreachable = [];
  let secretOnly = 0;
  for (const o of items) {
    if (!['chest', 'monster', 'start'].includes(o.cat) && o.name !== 'SecretLever' && o.name !== 'FloorPlate') continue;
    const reach = o.name === 'SecretLever' ? 1.5 : 1.3;
    const inClosed = near(closed, seen, o.p[0], o.p[1], o.p[2], reach), inOpen = near(open, seenOpen, o.p[0], o.p[1], o.p[2], reach);
    if (!inOpen) unreachable.push(`${o.id} ${o.name} (${o.p})`);
    else if (!inClosed) { secretOnly++; if ((o.name === 'SecretLever' && o.action !== 'lift') || o.name === 'FloorPlate') errors.push(`${o.id}: ${o.name} доступен только внутри секрета`); }
  }
  if (unreachable.length) errors.push(`недоступны: ${unreachable.slice(0, 8).join('; ')}${unreachable.length > 8 ? ` … всего ${unreachable.length}` : ''}`);

  // Прямая видимость между проёмами на уровне глаз, сквозь двери не видно.
  const eye = 1.7, blocks = items.filter(o => o.name === 'Door' || o.name === 'DoorHalf' || o.name === 'SecretDoor');
  const blocked = (x, z) => {
    const c = idx(toI(x), toI(z));
    return closedCols.solids[c].some(([a, b]) => a <= eye && b >= eye) || blocks.some(o => { if (o.p[1] > eye || o.p[1] + o.s[1] < eye) return false; const f = footprint(o); return x >= f[0] && x <= f[2] && z >= f[1] && z <= f[3]; });
  };
  let sight = 0, pairs = 0;
  for (let a = 0; a < doors.length; a++) for (let b = a + 1; b < doors.length; b++) {
    pairs++;
    const [x1, z1] = doors[a], [x2, z2] = doors[b], steps = Math.ceil(Math.hypot(x2 - x1, z2 - z1) / 0.1);
    let clear = true;
    for (let t = 0; t <= steps && clear; t++) clear = !blocked(x1 + (x2 - x1) * t / steps, z1 + (z2 - z1) * t / steps);
    sight += clear ? 1 : 0;
  }
  // Оба конца марша: сразу за торцом должна быть доступная поверхность на его высоте, иначе марш обрывается, даже если обе части достижимы иначе.
  const landed = (o, sign, y) => {
    const yaw = (o.ry || 0) * Math.PI / 180, dx = Math.sin(yaw), dz = Math.cos(yaw), far = o.s[2] / 2, f = footprint(o);
    for (let u = -o.s[0] / 2 - 1; u <= o.s[0] / 2 + 1 + 1e-6; u += 0.2) for (let d = -0.3; d <= 1; d += 0.2) {
      const x = o.p[0] + dx * sign * (far + d) + dz * u, z = o.p[2] + dz * sign * (far + d) - dx * u, c = idx(toI(x), toI(z));
      if (x >= f[0] && x <= f[2] && z >= f[1] && z <= f[3]) continue;
      if ((open.get(c) || []).some(v => Math.abs(v - y) <= 0.31 && seenOpen.has(`${c}|${Math.round(v * 100)}`))) return true;
    }
    return false;
  };
  const dangling = items.filter(o => o.cat === 'stairs').flatMap(o => [[-1, o.p[1], 'низ'], [1, o.p[1] + o.s[1], 'верх']].filter(([sign, y]) => !landed(o, sign, y)).map(([, y, end]) => `${o.id} (${o.p[0]}, ${o.p[2]}) ry${o.ry || 0} ${end} ${y}`));
  dangling.forEach(d => warnings.push(`марш обрывается: ${d}`));
  // Марш не упирается: за обоими торцами LANDING м свободного пола во всю ширину, без стен, мебели и сундуков.
  const chests = items.filter(o => o.cat === 'chest'), furniture = items.filter(o => o.cat === 'chest' || o.cat === 'prop' && o.s[1] > 0.3);
  const clear = (x, z, y) => {
    const c = idx(toI(x), toI(z));
    return closedCols.tops[c].some(t => Math.abs(t - y) <= CLIMB) && !closedCols.solids[c].some(([a, b]) => b > y + 0.35 && a < y + BODY) && !chests.some(o => Math.abs(o.p[1] - y) < 1 && inside(o, x, z));
  };
  for (const o of items.filter(o => o.cat === 'stairs')) {
    const yaw = (o.ry || 0) * Math.PI / 180, dx = Math.sin(yaw), dz = Math.cos(yaw);
    for (const [sign, y, end] of [[-1, o.p[1], 'низ'], [1, o.p[1] + o.s[1], 'верх']]) {
      let run = LANDING;
      for (let u = 0.3 - o.s[0] / 2; u <= o.s[0] / 2 - 0.3 + 1e-6; u += 0.2) for (let t = 0.1; t < run - 0.05; t += 0.2)
        if (!clear(o.p[0] + dx * sign * (o.s[2] / 2 + t) + dz * u, o.p[2] + dz * sign * (o.s[2] / 2 + t) - dx * u, y)) run = t - 0.1;
      if (run < LANDING) warnings.push(`марш упирается: ${o.id} (${o.p[0]}, ${o.p[2]}) ${end}, свободно ${run.toFixed(1)} м из ${LANDING}`);
    }
  }
  // Проход не загорожен: по метру с обеих сторон двери и за проёмом клетки нет сундуков и мебели.
  const ways = [...items.filter(o => o.name === 'Door'), ...doors.map(([x, z]) => ({ id: 'проём', p: [x, 0, z], ry: Math.abs(x) < 16 ? 0 : 90 }))];
  for (const d of ways) {
    const alongX = (d.ry || 0) % 180 === 0, found = new Set();
    for (const s of [-1, 1]) for (let t = 0.5; t <= 1.11; t += 0.2) for (const u of [-0.4, 0, 0.4]) {
      const x = d.p[0] + (alongX ? u : s * t), z = d.p[2] + (alongX ? s * t : u);
      furniture.filter(o => o.p[1] < d.p[1] + BODY && o.p[1] + o.s[1] > d.p[1] + 0.3 && inside(o, x, z)).forEach(o => found.add(`${o.id} ${o.name}`));
    }
    if (found.size) warnings.push(`проход загорожен: ${d.id} (${d.p[0]}, ${d.p[2]}) — ${[...found].join(', ')}`);
  }
  const floors = [...new Set([...seenOpen].map(k => Math.round(+k.split('|')[1] / 50) / 2))].length;
  const levels = [...closedY].filter(y => Number.isInteger(y * 4)).sort((a, b) => a - b);
  const cat = c => items.filter(o => o.cat === c).length;
  return { errors, warnings, stats: { items: items.length, walkClosed: Math.round(seen.size * STEP * STEP), walkOpen: Math.round(seenOpen.size * STEP * STEP), walkHeights: levels.length, floors, sightPairs: `${sight}/${pairs}`, secretOnly, doors: items.filter(o => o.name === 'Door' || o.name === 'DoorHalf').length, stairs: cat('stairs'), lights: cat('light') } };
}

module.exports = { validate };
