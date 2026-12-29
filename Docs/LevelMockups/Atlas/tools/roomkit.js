// Конструктор макетов катакомб. Комната описывается в tools/rooms/<Name>.js, tools/build.js пишет data/<Name>.js и проверяет её.
// Координаты Unity: x восток, z север, метры от центра клетки, y вверх; pivot снизу по центру; ry по часовой.
// Ярус (level) — это скала всей клетки, из которой вырезаны пустоты (carve); скала становится блоками Wall, пол кладётся
// только под пустотами (иначе NavMesh получает острова внутри стен).
const INNER = 16.8, EDGE = 17.1, DOOR_OFFSET = 8.4, OPENING = 2, DOOR_W = 1.1, DOOR_H = 2.4, TH = 0.6, MIN_Y = -10, MAX_Y = 24;
/// Клетка модуля (комната 33,6 + по полстены 0,3 с каждой стороны) и зазор между клетками: шаг сетки = клетка + зазор.
/// Сторона между клетками (CatacombSide в Unity) — толстая стена SIDE_TH во весь зазор, в ней на месте открытого проёма коридор-перемычка
/// TUNNEL_W × TUNNEL_H насквозь, дверь в раме посередине его длины. Числа те же, что в DungeonMapBuilder / CatacombRoomBuilder.
const CELL = 34.2, GAP = 1.8, PITCH = CELL + GAP, SIDE_TH = TH + GAP, TUNNEL_W = 1.8, TUNNEL_H = 2.8, FRAME_D = 0.4, SIDE_H = 6, SIDE_Y = MIN_Y - TH, POST_GAP = 0.01;
const r3 = v => Math.round(v * 1000) / 1000;

/// Части стороны клетки с открытыми проёмами doorways (бит 0 — проём на −X, бит 1 — на +X), как их пишет экспорт Unity: низ по центру,
/// длина по локальной X, толщина по Z. Глухая стена уходит до низа ярусов (−10,6), чтобы снизу не было видно зазора.
function sideParts(doorways) {
  const out = [], counters = {}, end = (PITCH - SIDE_TH) / 2;
  const add = (cat, name, x, y, z, w, h, d) => {
    const key = cat[0].toUpperCase() + cat[1];
    counters[key] = (counters[key] || 0) + 1;
    out.push({ id: `${key}${counters[key]}`, cat, name, p: [r3(x), r3(y), r3(z)], ry: 0, s: [r3(w), r3(h), r3(d)] });
  };
  const wall = (a, b) => add('wall', 'Wall', (a + b) / 2, SIDE_Y, 0, b - a, SIDE_H - SIDE_Y, SIDE_TH);
  let from = -end;
  for (let i = 0; i < 2; i++) {
    if (!(doorways & (1 << i))) continue;
    const m = (i * 2 - 1) * DOOR_OFFSET, jamb = (TUNNEL_W - DOOR_W) / 2;
    wall(from, m - TUNNEL_W / 2);
    add('shell', 'Wall Footing', m, SIDE_Y, 0, TUNNEL_W, -TH - SIDE_Y, SIDE_TH);
    add('floor', 'Floor', m, -TH, 0, TUNNEL_W, TH, GAP);
    add('shell', 'Lintel', m, TUNNEL_H, 0, TUNNEL_W, SIDE_H - TUNNEL_H, SIDE_TH);
    for (const s of [-1, 1]) add('shell', 'Wall Jamb', m + s * (DOOR_W + jamb) / 2, 0, 0, jamb, DOOR_H, FRAME_D);
    add('shell', 'Arch', m, DOOR_H, 0, TUNNEL_W, TUNNEL_H - DOOR_H, FRAME_D);
    from = m + TUNNEL_W / 2;
  }
  wall(from, end);
  return out;
}

/// Столб на углу четырёх клеток: квадрат толщины стороны с запасом 0,1, чуть ниже стен.
const postParts = () => [{ id: 'Sh1', cat: 'shell', name: 'Wall Post', p: [0, SIDE_Y, 0], ry: 0, s: [r3(SIDE_TH + 0.2), r3(SIDE_H - POST_GAP - SIDE_Y), r3(SIDE_TH + 0.2)] }];
/// Проёмы клетки: [x, z, ось стены ('x' — стена вдоль X)]. Длинный зал (1 × 2 клетки вдоль +Z) несёт по два проёма на каждой из шести сторон.
const doorways = (corner, long) => {
  const out = [];
  for (const s of [-1, 1]) {
    out.push([s * DOOR_OFFSET, long ? PITCH + EDGE : EDGE, 'x'], [EDGE, s * DOOR_OFFSET, 'z']);
    if (!corner) out.push([s * DOOR_OFFSET, -EDGE, 'x'], [-EDGE, s * DOOR_OFFSET, 'z']);
    if (long) out.push([EDGE, PITCH + s * DOOR_OFFSET, 'z'], [-EDGE, PITCH + s * DOOR_OFFSET, 'z']);
  }
  return out;
};
const round = v => Math.round(v * 1000) / 1000;
const rect = (x1, z1, x2, z2) => ({ x1: Math.min(x1, x2), z1: Math.min(z1, z2), x2: Math.max(x1, x2), z2: Math.max(z1, z2) });

/// Прямоугольники области outer минус cut и только внутри keep (если задан), жадно слитые.
function subtract(outer, cut, keep) {
  const pts = (a, b) => [...new Set([a, b].flat().map(round))].sort((p, q) => p - q);
  const all = [...cut, ...(keep || [])];
  const xs = pts([outer.x1, outer.x2], all.flatMap(r => [r.x1, r.x2]).filter(v => v > outer.x1 && v < outer.x2));
  const zs = pts([outer.z1, outer.z2], all.flatMap(r => [r.z1, r.z2]).filter(v => v > outer.z1 && v < outer.z2));
  const inR = (r, x, z) => x > r.x1 && x < r.x2 && z > r.z1 && z < r.z2;
  const on = xs.slice(0, -1).map((x, i) => zs.slice(0, -1).map((z, j) => {
    const cx = (x + xs[i + 1]) / 2, cz = (z + zs[j + 1]) / 2;
    return !cut.some(r => inR(r, cx, cz)) && (!keep || keep.some(r => inR(r, cx, cz)));
  }));
  const out = [];
  for (let i = 0; i < on.length; i++) for (let j = 0; j < on[i].length; j++) {
    if (!on[i][j]) continue;
    let j2 = j; while (j2 + 1 < on[i].length && on[i][j2 + 1]) j2++;
    let i2 = i; while (i2 + 1 < on.length) { let ok = true; for (let k = j; k <= j2; k++) ok = ok && on[i2 + 1][k]; if (!ok) break; i2++; }
    for (let a = i; a <= i2; a++) for (let b = j; b <= j2; b++) on[a][b] = false;
    out.push(rect(xs[i], zs[j], xs[i2 + 1], zs[j2 + 1]));
  }
  return out;
}

class Level {
  constructor(y, h) { this.y = y; this.h = h; this.carved = []; this.holes = []; }
  /// Вырезать пустоту.
  carve(x1, z1, x2, z2) { this.carved.push(rect(x1, z1, x2, z2)); return this; }
  /// Дыра в полу этого яруса: лестничный пролёт, шахта лифта, провал. Под ней нужна пустота нижнего яруса.
  hole(x1, z1, x2, z2) { this.holes.push(rect(x1, z1, x2, z2)); return this; }
}

class Room {
  /// opts.mats: материалы скалы яруса и его пола, { rock, floor }. opts.maxY — своя высота зала вместо MAX_Y, opts.jump — в комнате есть
  /// путь прыжками по платформам (проверка связывает их, см. validate.js). opts.long — зал 1 × 2 клетки: z от −17,1 до PITCH + 17,1 (53,1), стороны
  /// с проёмами (shell) и верх стен входят в сам макет. opts.stretch — у длинного зала линия z (между проёмами первой клетки и второй),
  /// за которой всё сдвигается на зазор GAP: зал рисуется в старой раскладке (вторая клетка в 34,2 м от первой), а собирается под шаг PITCH.
  constructor(name, opts = {}) {
    this.name = name; this.corner = !!opts.corner; this.items = []; this.levels = []; this.counters = {}; this.text = null;
    this.expected = opts.expect || {}; this.m = undefined; this.mats = opts.mats || {}; this.maxY = opts.maxY || MAX_Y; this.jump = !!opts.jump; this.long = !!opts.long; this.stretch = opts.stretch;
  }
  /// Материал (вид в атласе, поле m) для всего, что добавит fn: rock, stone, brick, cobble, planks, wood, moss, dirt, iron, cloth…
  mat(m, fn) { const prev = this.m; this.m = m; fn(); this.m = prev; return this; }
  /// Стены, которые добавит fn, в игре — природные глыбы: на место блока встаёт DungeonRock того же габарита.
  boulders(fn) { this.boulder = true; fn(); this.boulder = false; return this; }
  /// Готовая модель: на место каждого объекта, который добавит fn, игра ставит префаб name, растянутый до его габарита (PlaceModels в Unity).
  model(name, fn) { this.ready = name; fn(); this.ready = undefined; return this; }
  desc(text) { this.text = text; return this; }

  /// Ярус с полом на высоте y. h по умолчанию — до пола следующего яруса (минус плита 0,6), у верхнего 6 м.
  level(y, h) { const l = new Level(y, h); this.levels.push(l); return l; }

  add(cat, name, p, size, extra = {}) {
    const key = cat[0].toUpperCase() + cat[1];
    this.counters[key] = (this.counters[key] || 0) + 1;
    const o = { id: `${key}${this.counters[key]}`, cat, name, p: p.map(round) };
    if (extra.q === undefined) o.ry = extra.ry || 0;
    if (size) o.s = size.map(round);
    for (const k of Object.keys(extra)) if (k !== 'ry' && extra[k] !== undefined) o[k] = extra[k];
    if (o.m === undefined && this.m) o.m = this.m;
    if (cat === 'light' && this.role) o.role = this.role;
    if (cat === 'wall' && this.boulder) o.boulder = true;
    if (this.ready) o.model = this.ready;
    this.items.push(o);
    return o;
  }

  /// Глухая стена от точки к точке вдоль X или Z. th толщина, y низ, h высота.
  wall(x1, z1, x2, z2, { th = TH, y = 0, h = 6 } = {}) {
    if (x1 === x2) return this.add('wall', 'Wall', [x1, y, (z1 + z2) / 2], [th, h, Math.abs(z2 - z1)]);
    if (z1 !== z2) throw new Error(`${this.name}: wall must be axis-aligned`);
    return this.add('wall', 'Wall', [(x1 + x2) / 2, y, z1], [Math.abs(x2 - x1), h, th]);
  }

  /// Стена с проёмами 2 × 2,4 м в точках at (координата вдоль стены); в каждом проёме дверь, door:false — пустой проём,
  /// double:true — двойная. Над проёмом перемычка. windows: окна [t, ширина, низ, верх] от низа стены, проёмы не должны пересекаться.
  doorWall(x1, z1, x2, z2, at, { th = TH, y = 0, h = 6, door = true, double = false, windows = [] } = {}) {
    const alongX = z1 === z2, from = alongX ? Math.min(x1, x2) : Math.min(z1, z2), to = alongX ? Math.max(x1, x2) : Math.max(z1, z2);
    const seg = (a, b, yy, hh) => { if (b - a > 0.01) alongX ? this.wall(a, z1, b, z1, { th, y: yy, h: hh }) : this.wall(x1, a, x1, b, { th, y: yy, h: hh }); };
    const gaps = [...at.map(t => ({ t, w: OPENING, y0: 0, y1: DOOR_H, door })), ...windows.map(([t, w, y0, y1]) => ({ t, w, y0, y1 }))].sort((a, b) => a.t - b.t);
    let cur = from;
    for (const g of gaps) {
      if (windows.length && g.t - g.w / 2 < cur - 1e-6) throw new Error(`${this.name}: openings overlap at ${g.t}`);
      seg(cur, g.t - g.w / 2, y, h);
      if (g.y0 > 0.01) seg(g.t - g.w / 2, g.t + g.w / 2, y, g.y0);
      // Перемычка над дверью ставится всегда, даже нулевая: от неё зависят номера объектов в готовых макетах.
      if (g.door !== undefined || h - g.y1 > 0.01) seg(g.t - g.w / 2, g.t + g.w / 2, y + g.y1, h - g.y1);
      if (g.door) { const px = alongX ? g.t : x1, pz = alongX ? z1 : g.t; double ? this.doubleDoor(px, pz, alongX ? 0 : 90, { y }) : this.door(px, pz, alongX ? 0 : 90, { y }); }
      cur = g.t + g.w / 2;
    }
    seg(cur, to, y, h);
  }

  column(x, z, { s = 1.2, y = 0, h = 6, round: isRound = false } = {}) { return this.add('column', 'Wall Column', [x, y, z], [s, h, s], { round: isRound || undefined }); }
  /// Произвольный глухой блок (может висеть над полом).
  block(x, z, w, d, { y = 0, h = 6, ry = 0 } = {}) { return this.add('wall', 'Wall', [x, y, z], [w, h, d], { ry }); }
  /// Марш: центр (x, z), ширина w, длина len, подъём rise вдоль локальной +Z (ry 0 — на север, 90 — на восток, 180 — на юг, 270 — на запад) от y0.
  stairs(x, z, w, len, rise, ry = 0, y0 = 0) { return this.add('stairs', 'Stairs', [x, y0, z], [w, rise, len], { ry }); }

  /// Приподнятый участок с верхом top, стопка слоёв ≤ 1,5 м от y0 (NavMesh видит только грани коллайдеров).
  platform(x1, z1, x2, z2, top, y0 = 0) {
    const r = rect(x1, z1, x2, z2), total = top - (y0 - TH), layers = Math.ceil(total / 1.5), t = total / layers;
    for (let i = 0; i < layers; i++) this.add('platform', 'Platform', [(r.x1 + r.x2) / 2, y0 - TH + i * t, (r.z1 + r.z2) / 2], [r.x2 - r.x1, t, r.z2 - r.z1]);
  }

  /// Плита пола без опор: мостки, галерея, балкон.
  slab(x1, z1, x2, z2, y) { const r = rect(x1, z1, x2, z2); return this.add('floor', 'Floor', [(r.x1 + r.x2) / 2, y - TH, (r.z1 + r.z2) / 2], [r.x2 - r.x1, TH, r.z2 - r.z1]); }
  /// Мелкая вода (замедляет): пол на y, поверхность на y + 0,12; мостки над ней — platform с верхом y + 0,25.
  water(x1, z1, x2, z2, y = 0) { const r = rect(x1, z1, x2, z2); return this.add('water', 'Water', [(r.x1 + r.x2) / 2, y + 0.12, (r.z1 + r.z2) / 2], [r.x2 - r.x1, 0, r.z2 - r.z1]); }
  bars(x1, z1, x2, z2, y = 0) { const alongX = z1 === z2; return this.add('bars', 'Bars', [(x1 + x2) / 2, y, (z1 + z2) / 2], alongX ? [Math.abs(x2 - x1), 3, 0.12] : [0.12, 3, Math.abs(z2 - z1)]); }

  /// Проп по размерам: Стол, Лавка, Табурет, Койка, Скамья, Саркофаг, Гроб, Алтарь, Обломки, Штабель ящиков, Бочки, Мешки, Парапет, Стойка с оружием, Полки с припасами, Кости, Черепа, Очаг, Котёл.
  prop(name, x, z, w, d, h, { y = 0, ry = 0, round: isRound } = {}) { return this.add('prop', name, [x, y, z], [w, h, d], { ry, round: isRound }); }
  /// Деталь окружения, только вид: камень кладки, доска, мох, цепь, посуда. Не твёрдая, проверка проходимости и Unity её пока не читают.
  /// y — низ, q — поворот кватернионом Unity [x, y, z, w] вместо ry, m — материал.
  decor(name, x, y, z, w, h, d, { ry = 0, q, m, round: isRound } = {}) {
    const r2 = v => Math.round(v * 100) / 100;
    return this.add('decor', name, [x, y, z].map(r2), [w, h, d].map(r2), { ry: Math.round(ry), q, m, round: isRound || undefined, own: this.owner });
  }
  /// Контейнер: GoldenChest, LargeOakChest, SmallOakChest, Coffin, Bookshelf, Barrel, Crate, Urn, GoldPile.
  chest(name, x, z, { y = 0, ry = 0 } = {}) { return this.add('chest', name, [x, y, z], [0.9, 0.8, 0.9], { ry }); }
  /// Sword, Archer, Crossbow, Warrior, Mage, Skull.
  monster(name, x, z, { y = 0, ry = 0 } = {}) { return this.add('monster', name, [x, y, z], [0.7, 1.8, 0.7], { ry, round: true }); }
  /// Spike, Blade (y — пол под маятником, ry — плоскость качания), Vent, Collapse (y — верх плиты).
  trap(name, x, z, { y = 0, ry = 0 } = {}) { return this.add('trap', name, [x, y, z], [0.8, 0.8, 0.8], { ry }); }
  start(x, z, ry = 0) { return this.add('start', 'Start', [x, 0, z], [1, 0.1, 1], { ry, round: true }); }
  /// Роль ламп, которые добавит fn: steady — всегда горят, свет запечён в камень; switched — гасятся F, в игре свет реального времени.
  /// Комната, где роли расставлены, случайно не делится: какие лампы на макете, такие и в игре.
  steady(fn) { this.role = 'bake'; fn(); this.role = undefined; return this; }
  switched(fn) { this.role = 'switch'; fn(); this.role = undefined; return this; }
  /// Факел на грани стены: y — пол, ry — куда смотрит. i, r — сила и дальность (только у запечённого).
  torch(x, z, ry, y = 0, { i = 9, r = 12 } = {}) { return this.add('light', 'Torch', [x, y + 3.2, z], null, { ry, color: '#FFC280', i, r }); }
  candle(x, z, y = 0) { return this.add('light', 'Candle', [x, y + 0.3, z], null, { color: '#FFB259', i: 1.1, r: 4 }); }
  /// Жаровня: свет на 1,6 м над дном чаши, как у детали в Unity.
  brazier(x, z, y = 0) { return this.add('light', 'Brazier', [x, y + 1.6, z], null, { color: '#FF9A4D', i: 6, r: 11 }); }
  /// Огонь в очаге, всегда запечён: y — верх очага.
  fire(x, z, y = 0, { i = 7, r = 11 } = {}) { return this.add('light', 'Fire', [x, y + 0.8, z], null, { color: '#FF9A4D', i, r }); }
  /// Люстра под потолком, всегда запечена: y — где свет (корпус и цепь на 1,6 м выше), i и r — сила и дальность на весь зал.
  chandelier(x, z, y, { i = 90, r = 30 } = {}) { return this.add('light', 'Chandelier', [x, y, z], null, { color: '#FFC280', i, r }); }
  /// Луч с поверхности из трещины в своде (crack): прожектор в p светит на точку at, a — полный угол конуса; всегда запечён.
  shaft(x, y, z, at, { i = 600, r = 70, a = 64, color = '#D9E6FF' } = {}) { return this.add('light', 'Shaft', [x, y, z], null, { color, i, r, at, a }); }
  /// Трещина в своде: дыры [x1, z1, x2, z2] в потолке, над ними колодец в скале высотой up, под его крышкой свечение неба (fx Sky).
  crack(rects, up = 5) { this.cracks = rects.map(a => rect(...a)); this.crackUp = up; return this; }

  // ---------- механизмы: один на комнату, спавнится хостом, см. CatacombRoomBuilder.Apply ----------

  /// Деревянная дверь 1,1 × 2,4 в проёме 2 × 2,4: finish ставит по бокам каменные косяки. ry 0 — полотно вдоль X, 90 — вдоль Z.
  door(x, z, ry = 0, { y = 0 } = {}) { return this.add('trap', 'Door', [x, y, z], [DOOR_W, DOOR_H, 0.12], { ry }); }
  /// Двойных дверей больше нет (одна створка модели): то же, что door.
  doubleDoor(x, z, ry = 0, opts = {}) { return this.door(x, z, ry, opts); }
  /// Рычаг на стене: p на уровне пола, ry — куда смотрит. order > 0 — номер в правильной последовательности. action:'lift' — управляет лифтом.
  /// gear > 0 — узел большого механизма: плита открывается, когда включены все узлы комнаты, порядок не важен.
  lever(x, y, z, ry, { order, action, gear } = {}) { return this.add('trap', 'SecretLever', [x, y, z], [0.3, 1.2, 0.2], { ry, order, action, gear }); }
  /// Подвижная плита секрета: x, y (низ), z — закрытое положение, open — смещение при открытии.
  secretDoor(x, y, z, w, h, d, open, { ry = 0 } = {}) { return this.add('trap', 'SecretDoor', [x, y, z], [w, h, d], { ry, open }); }
  /// Нажимная плита на полу; order — номер в правильной последовательности.
  plate(x, z, order, { y = 0, w = 1.6, d = 1.6 } = {}) { return this.add('trap', 'FloorPlate', [x, y, z], [w, 0.1, d], { order }); }
  /// Лифт: пол кабины w × d на высоте y (верхняя остановка), едет на travel вниз (< 0). cage — железная клеть на цепи: сквозная вдоль X, стороны по Z закрыты.
  lift(x, y, z, w, d, travel, { cage } = {}) { return this.add('trap', 'Lift', [x, y, z], [w, 0.2, d], { travel, cage }); }
  /// Точка, откуда за ошибку в последовательности падает монстр (люк в потолке).
  drop(x, y, z) { return this.add('trap', 'MonsterDrop', [x, y, z], [1.4, 0.3, 1.4]); }

  /// Сборка: скала, полы, потолок, стены верхней части клетки.
  finish() {
    if (this.long) this.stretchZ();
    const levels = this.levels.sort((a, b) => a.y - b.y), far = this.long ? PITCH : 0, ways = doorways(this.corner, this.long);
    if (!levels.some(l => l.y === 0)) throw new Error(`${this.name}: no level at y=0`);
    levels.forEach((l, i) => {
      const next = levels[i + 1];
      if (l.h === undefined) l.h = next ? next.y - TH - l.y : 6;
      else if (next && Math.abs(l.h - (next.y - TH - l.y)) > 1e-6) throw new Error(`${this.name}: level ${l.y} h must reach the slab of the level above`);
      const bound = l.y < 0 ? EDGE : INNER, outer = rect(-bound, -bound, bound, far + bound);
      // Подход к проёму: полоса 1,8 м внутрь от стороны клетки.
      const strip = ([x, z, axis], a, b) => axis === 'x' ? rect(x - 1.2, z - Math.sign(z) * a, x + 1.2, z - Math.sign(z) * b) : rect(x - Math.sign(x) * a, z - 1.2, x - Math.sign(x) * b, z + 1.2);
      if (l.y === 0) for (const w of ways) { const a = strip(w, EDGE - INNER, EDGE - INNER + 1.8); l.carve(a.x1, a.z1, a.x2, a.z2); }
      for (const r of subtract(outer, l.carved)) this.add('wall', 'Wall', [(r.x1 + r.x2) / 2, l.y - TH, (r.z1 + r.z2) / 2], [r.x2 - r.x1, l.h + TH, r.z2 - r.z1], { m: this.mats.rock });
      const floorArea = rect(-EDGE, -EDGE, EDGE, far + EDGE), thresholds = l.y === 0 ? ways.map(w => strip(w, 0, EDGE - INNER)) : [];
      for (const r of subtract(floorArea, l.holes, [...l.carved, ...thresholds])) this.add('floor', 'Floor', [(r.x1 + r.x2) / 2, l.y - TH, (r.z1 + r.z2) / 2], [r.x2 - r.x1, TH, r.z2 - r.z1], { m: this.mats.floor });
    });
    const topLevel = levels[levels.length - 1], top = topLevel.y + topLevel.h;
    if (!this.cracks) this.add('ceiling', 'Ceiling', [0, top, far / 2], [CELL, TH, CELL + far], { m: this.mats.rock });
    else {
      const slab = (a, y, h) => this.add('ceiling', 'Ceiling', [(a.x1 + a.x2) / 2, y, (a.z1 + a.z2) / 2], [a.x2 - a.x1, h, a.z2 - a.z1], { m: this.mats.rock });
      subtract(rect(-EDGE, -EDGE, EDGE, far + EDGE), this.cracks).forEach(a => slab(a, top, TH));
      const b = this.cracks.reduce((s, c) => rect(Math.min(s.x1, c.x1), Math.min(s.z1, c.z1), Math.max(s.x2, c.x2), Math.max(s.z2, c.z2))), y = top + TH, h = this.crackUp;
      subtract(rect(b.x1 - 1, b.z1 - 1, b.x2 + 1, b.z2 + 1), [b]).forEach(a => slab(a, y, h));
      slab(rect(b.x1 - 1, b.z1 - 1, b.x2 + 1, b.z2 + 1), y + h, TH);
      this.add('fx', 'Sky', [(b.x1 + b.x2) / 2, y + h - 0.05, (b.z1 + b.z2) / 2], [b.x2 - b.x1, 0.02, b.z2 - b.z1]);
    }
    if (top > 6) for (const [x, z, sx, sz] of [[0, far + EDGE, 34.78, TH], [0, -EDGE, 34.78, TH], [-EDGE, far / 2, TH, 33.6 + far], [EDGE, far / 2, TH, 33.6 + far]])
      this.add('upper', 'Wall Upper', [x, 6, z], [sx, top - 6, sz], { m: this.mats.rock });
    if (this.long) this.sides();
    this.items.filter(o => o.name === 'Door').forEach(d => this.jambs(d));
    return this;
  }

  /// Стороны длинного зала, как их ставит генератор ключевой комнате (CatacombSide3 на середине зазора): толстая стена с двумя коридорами-перемычками.
  sides() {
    const h = PITCH / 2;
    for (const [x, z, ry] of [[0, -h, 180], [h, 0, 90], [-h, 0, 270], [0, PITCH + h, 0], [h, PITCH, 90], [-h, PITCH, 270]]) {
      const yaw = ry * Math.PI / 180, c = Math.cos(yaw), sn = Math.sin(yaw);
      for (const o of sideParts(3)) this.add('shell', 'Wall Doorways', [x + o.p[0] * c + o.p[2] * sn, o.p[1], z - o.p[0] * sn + o.p[2] * c], o.s, { ry, m: this.mats.rock });
    }
  }

  /// Длинный зал под шаг PITCH: всё севернее линии stretch уезжает на GAP, длинное (полы, скала, стены от 3 м), что её пересекает, растягивается.
  /// Мелочь на линии едет по своему центру; марш на линии — ошибка (линию надо сдвинуть).
  stretchZ() {
    const s = this.stretch, dz = PITCH - CELL;
    if (s === undefined) throw new Error(`${this.name}: long room needs options.stretch`);
    const move = r => { if (r.z1 > s) r.z1 += dz; if (r.z2 > s) r.z2 += dz; };
    this.levels.forEach(l => { l.carved.forEach(move); l.holes.forEach(move); });
    (this.cracks || []).forEach(move);
    const long = new Set(['wall', 'floor', 'platform', 'water', 'column']);
    for (const o of this.items) {
      if (Array.isArray(o.at) && o.at[2] > s) o.at[2] = round(o.at[2] + dz);
      const turned = !o.q && (o.ry || 0) % 180 !== 0, depth = o.s ? (turned ? o.s[0] : o.s[2]) : 0, a = o.p[2] - depth / 2, b = o.p[2] + depth / 2;
      if (a >= s || b <= s) { if (a >= s) o.p[2] = round(o.p[2] + dz); continue; }
      if (o.cat === 'stairs') throw new Error(`${this.name}: ${o.id} stairs cross the stretch line ${s}`);
      if (long.has(o.cat) && !o.q && depth >= 3) { o.p[2] = round(o.p[2] + dz / 2); o.s[turned ? 0 : 2] = round(depth + dz); }
      else if (o.p[2] > s) o.p[2] = round(o.p[2] + dz);
    }
  }

  /// Полотно уже проёма: два косяка закрывают остаток, толщиной и смещением как стена сбоку (без стены или в скале — TH по оси двери).
  jambs(d) {
    const alongX = d.ry % 180 === 0, w = (OPENING - DOOR_W) / 2, [x, y, z] = d.p;
    const walls = this.items.filter(o => o.cat === 'wall' || o.cat === 'upper').map(o => {
      const [sx, sy, sz] = o.ry % 180 ? [o.s[2], o.s[1], o.s[0]] : o.s;
      return { x1: o.p[0] - sx / 2, x2: o.p[0] + sx / 2, y1: o.p[1], y2: o.p[1] + sy, z1: o.p[2] - sz / 2, z2: o.p[2] + sz / 2, m: o.m };
    });
    for (const s of [-1, 1]) {
      const px = alongX ? x + s * (OPENING / 2 + 0.1) : x, pz = alongX ? z : z + s * (OPENING / 2 + 0.1);
      const b = walls.find(b => px >= b.x1 && px <= b.x2 && pz >= b.z1 && pz <= b.z2 && y + 1 >= b.y1 && y + 1 <= b.y2);
      const th = b ? (alongX ? b.z2 - b.z1 : b.x2 - b.x1) : TH, isWall = th <= 1.5, t = isWall ? th : TH;
      const off = b && isWall ? (alongX ? (b.z1 + b.z2) / 2 - z : (b.x1 + b.x2) / 2 - x) : 0, along = s * (DOOR_W + w) / 2;
      this.add('wall', 'Wall', alongX ? [x + along, y, z + off] : [x + off, y, z + along], alongX ? [w, DOOR_H, t] : [t, DOOR_H, w], { m: b && b.m });
    }
  }

  /// Блокаут без деталей: категория decor в файл не пишется.
  toFile() { return `// "edited":true\nATLAS.room("${this.name}",[\n${this.items.filter(o => o.cat !== 'decor').map(o => JSON.stringify(o)).join(',\n')}\n]);\n`; }
}

module.exports = { Room, subtract, rect, doorways, sideParts, postParts, INNER, EDGE, DOOR_OFFSET, OPENING, DOOR_W, DOOR_H, TH, MIN_Y, MAX_Y, CELL, GAP, PITCH };
