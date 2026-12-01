// Новая: колосс императора в 41,6 м под сводом 44 м. Фигура по канону восьми голов из курсов тёсаного камня: правая нога полая, вход
// с пятки, внутри подъём прыжками по настилам до головы; снаружи две башни лесов, по настилам идут и прыгают, двое мостков между башнями.
const { subtract, rect } = require('../roomkit');
const P = 3.2, HOP = 0.8, CEIL = 44, DEG = Math.PI / 180, SEG = 12, STD = 0.34, TH_LEG = 0.45, TH_BODY = 0.5, TH_HEAD = 0.4;
// Полы внутри: таз, настил в поясе, грудь, голова — на высотах настилов подъёма (шаг HOP от постамента).
const F1 = P + 24 * HOP, F1B = P + 30 * HOP, F2 = P + 34 * HOP, FH = P + 43 * HOP;
// Профили тела [y, ширина по x, глубина по z, x центра, z центра], между строками линейно. Фигура лицом на юг, её правая сторона — запад:
// у ноги и руки x центра задан для левой (восточной), правая зеркальна.
const LEG = [[3.2, 3.5, 3.9, 2.8, 0.5], [5.6, 3.4, 3.8, 2.8, 0.5], [8, 4.1, 4.6, 2.75, 0.7], [9.2, 4.2, 4.7, 2.7, 0.7], [11.6, 3.5, 3.8, 2.6, 0.3], [12.8, 3.7, 4.1, 2.55, 0.05], [14, 3.6, 4, 2.5, -0.05], [18, 4.2, 4.8, 2.25, -0.1], [21.2, 4.2, 5.1, 2.1, 0], [22.4, 4.2, 5.1, 2.1, 0]];
const TORSO = [[22.4, 8.4, 5.5, 0, 0], [23.6, 8.6, 5.8, 0, 0.1], [25.6, 7.6, 5, 0, 0], [27.2, 6.6, 4.6, 0, -0.1], [28.8, 7.8, 5, 0, -0.2], [31, 9.2, 5.8, 0, -0.3], [32.8, 9.4, 5.6, 0, -0.2], [33.6, 8.8, 5.2, 0, 0], [34.4, 7.2, 4.6, 0, 0.3], [35.2, 5.4, 4.2, 0, 0.5]];
const NECK = [[35.2, 3.5, 3.7, 0, 0.6], [36.8, 3.3, 3.5, 0, 0.6]];
const HEAD = [[36.8, 3, 4.2, 0, 0.2], [37.4, 3.4, 4.4, 0, 0.1], [38, 3.6, 4.5, 0, 0.05], [38.6, 3.8, 4.6, 0, 0], [40.4, 3.8, 4.6, 0, 0.05], [41, 3.4, 4.2, 0, 0.1], [41.6, 2.4, 3, 0, 0.1]];
const ARM = [[18.8, 2, 2.6, 6.2, -1], [19.6, 2.3, 2.9, 6.2, -1], [21.2, 2.2, 2.8, 6.15, -0.9], [21.8, 1.9, 2.2, 6.15, -0.6], [23.6, 2.6, 2.9, 6.1, -0.4], [25.4, 2.3, 2.6, 6.05, -0.2], [26.4, 2.4, 2.8, 6.05, -0.1], [27.4, 2.5, 2.9, 6.05, 0], [29.6, 3, 3.4, 6, 0], [31, 2.8, 3.2, 5.85, 0], [31.6, 3.2, 3.6, 5.65, 0], [33.2, 3.5, 3.9, 5.35, 0], [34.4, 3, 3.4, 5.05, 0.1], [35, 2, 2.6, 4.75, 0.2]];
// Подол из ремней поверх бёдер: только вид.
const KILT = [[20.2, 9, 5.7, 0, 0], [24.6, 8.8, 5.95, 0, 0.05]];
const lerp = (a, b, t) => a + (b - a) * t;
const prof = (tab, y, side = 1) => {
  let i = 0; while (i < tab.length - 2 && y > tab[i + 1][0]) i++;
  const a = tab[i], b = tab[i + 1], t = Math.max(0, Math.min(1, (y - a[0]) / (b[0] - a[0])));
  return { wx: lerp(a[1], b[1], t), wz: lerp(a[2], b[2], t), cx: side * lerp(a[3], b[3], t), cz: lerp(a[4], b[4], t) };
};
// Шахта подъёма [x1, z1, x2, z2] на высоте y: в правой ноге, в западной половине торса, от плеч — под шеей и в шее.
const NECK_BOX = (() => { const q = prof(NECK, 36), hx = 0.88 * (q.wx / 2 - TH_HEAD), hz = 0.88 * (q.wz / 2 - TH_HEAD); return [-hx, q.cz - hz, hx, q.cz + hz]; })();
const shaft = y => {
  if (y < F1) { const q = prof(LEG, y, -1), hx = 0.88 * (q.wx / 2 - TH_LEG), hz = 0.88 * (q.wz / 2 - TH_LEG); return [q.cx - hx, q.cz - hz, q.cx + hx, q.cz + hz]; }
  if (y > P + 36.5 * HOP) return NECK_BOX;
  const q = prof(TORSO, y), x1 = -0.9 * (q.wx / 2 - TH_BODY), hz = 0.88 * (q.wz / 2 - TH_BODY);
  return [x1, q.cz - hz, Math.max(-0.5, x1 + 2.6), q.cz + hz];
};
// Настил подъёма i (верх на P + i·HOP): четверть шахты по кругу ЮЗ → ЮВ → СВ → СЗ. 37-й тянется на запад до 36-го.
const quadBox = i => {
  let [x1, z1, x2, z2] = shaft(P + i * HOP - 0.1);
  const mx = (x1 + x2) / 2, mz = (z1 + z2) / 2, east = i % 4 === 2 || i % 4 === 3, north = i % 4 === 0 || i % 4 === 3;
  if (i === 37) { const b = shaft(P + 36 * HOP - 0.1); x1 = (b[0] + b[2]) / 2; }
  return [east ? mx : x1, north ? mz : z1, east ? x2 : mx, north ? z2 : mz];
};
const LAST = 42;
const ovalOf = (q, k = 0.97) => [[0.92, 0.38], [0.71, 0.71], [0.38, 0.92]].map(([a, b]) => rect(q.cx - q.wx / 2 * a * k, q.cz - q.wz / 2 * b * k, q.cx + q.wx / 2 * a * k, q.cz + q.wz / 2 * b * k));
const quad = i => {
  const y = P + i * HOP, [x1, z1, x2, z2] = quadBox(i), [tab, th, side] = y < F1 + 0.01 ? [LEG, TH_LEG, -1] : i >= 40 ? [NECK, TH_HEAD, 1] : [TORSO, TH_BODY, 1], q = prof(tab, y - 0.1, side);
  return subtract(rect(x1, z1, x2, z2), [], ovalOf({ ...q, wx: q.wx - 2 * th + 0.4, wz: q.wz - 2 * th + 0.4 }, 1));
};
// Сырой торец недостроенного левого плеча [x1, y1, z1, x2, y2, z2].
const RAW = [[4.9, 28.8, -1.2, 7.1, 29.6, 1.2]];
const isRaw = o => RAW.some(([x1, y1, z1, x2, , z2]) => Math.abs(o.p[0] - (x1 + x2) / 2) < 0.01 && Math.abs(o.p[1] - y1) < 0.01 && Math.abs(o.p[2] - (z1 + z2) / 2) < 0.01);
// Леса — две башни на сетке пролётов X × Z. Подъём кольцом из четырёх настилов (прямоугольники клеток [i1, j1, i2, j2]), каждый следующий
// на HOP выше: по настилу идут пролёт-два, с его конца прыгают на следующий. Настил k стоит на высотах ≡ phase[k] (mod RING), так что
// над каждой клеткой следующий настил не ниже чем через RING. Восток у недостроенной руки: два ряда по шесть пролётов 2,4 м, настилы
// прямые вдоль статуи, до плеча. Запад: 4 × 4 пролёта по 2 м вокруг пустого ядра, настилы Г-образные (угол и по пролёту в обе стороны),
// в ядре два настила-кладовых — короткий путь через ядро. Мостки между башнями: за спиной на WTOP и перед ногами на FB, вровень с обеими.
const RING = 4 * HOP, IN = 0.14, ETOP = 35.2, WTOP = 25 * HOP, FB = 16 * HOP, EX = [8.3, 10.7, 13.1], PX = [-9.3, -6.4, 0.8, 4.8];
const TOWERS = [
  { X: EX, Z: [-6, -3.6, -1.2, 1.2, 3.6, 6, 8.4], face: 8.3, top: ETOP, phase: [0, 0.8, 1.6, 2.4], gates: [], std: z => Math.abs(z + 3.6) < 0.01 ? 38.6 : ETOP + 1.2,
    parts: [[[0, 0, 0, 2]], [[0, 3, 0, 5]], [[1, 3, 1, 5]], [[1, 0, 1, 2]]] },
  { X: [-16.3, -14.3, -12.3, -10.3, -8.3], Z: [-4, -2, 0, 2, 4], face: -8.3, top: WTOP, phase: [2.4, 0, 0.8, 1.6], gates: [[-10.3, 4, -8.3, 4, WTOP], [-10.3, -4, -8.3, -4, FB]], std: () => WTOP + 1.2,
    parts: [[[0, 0, 0, 1], [1, 0, 1, 0]], [[2, 0, 3, 0], [3, 1, 3, 1]], [[3, 2, 3, 3], [2, 3, 2, 3]], [[0, 2, 0, 3], [1, 3, 1, 3]]], core: [[1, 1, 2, 2], [9 * HOP, 21 * HOP]] },
];
for (const T of TOWERS) {
  // Настил: клетки и доски; прямоугольник, примыкающий к предыдущему того же настила, дотягивается до него.
  const deck = (rects, y, core) => ({ y: Math.round(y * 100) / 100, core, cells: rects.flatMap(([a, b, c, d]) => { const o = []; for (let i = a; i <= c; i++) for (let j = b; j <= d; j++) o.push([i, j]); return o; }),
    rects: rects.map(([i1, j1, i2, j2], k) => { const has = (i, j) => rects.slice(0, k).some(([a, b, c, d]) => i >= a && i <= c && j >= b && j <= d), e = (i, j) => has(i, j) ? -IN : IN;
      return [T.X[i1] + e(i1 - 1, j1), T.Z[j1] + e(i1, j1 - 1), T.X[i2 + 1] - e(i2 + 1, j1), T.Z[j2 + 1] - e(i1, j2 + 1)]; }) });
  T.decks = T.parts.flatMap((rects, k) => { const out = []; for (let y = T.phase[k] || RING; y <= T.top + 0.01; y += RING) out.push(deck(rects, y)); return out; });
  if (T.core) T.core[1].forEach(y => T.decks.push(deck([T.core[0]], y, true)));
  const by = {};
  for (const d of T.decks) for (const c of d.cells) (by[c] = by[c] || []).push(d.y);
  for (const [c, ys] of Object.entries(by)) ys.sort((a, b) => a - b).forEach((y, k) => { if (k && y - ys[k - 1] < RING - 1e-6) throw new Error(`леса: клетка ${c}, настилы ${ys[k - 1]} и ${y}`); });
}
// Барабан локтя на стреле: x, низ, z. Готовая кисть на полу: x, z, поворот. Барабаны предплечья у восточной стены: x, z.
const DRUM = [6.5, 25.6, -3.5];
const HAND = [2.6, -12.2, 20];
const DRUMS = [15.4, -6.6];

exports.options = { maxY: CEIL, jump: true };
exports.build = r => {
  r.desc('Зал 44 м, посреди него колосс императора в 41,6 м лицом на юг: постамент 3,2 м, ноги в поножах, подол из ремней, мускульный панцирь, правая рука опущена и держит меч остриём в постамент, левая недостроена и обрывается у локтя, голова в венце с высеченным лицом. Вход один: в пятке правой ноги с севера. Внутри по настилам прыжками вверх: голень и бедро, таз с тайником, настил в поясе, камера в груди, шея и голова с лучшей добычей, где через зрачки виден зал. Маршей на лесах нет: настилы стоят уступами по 0,8 м, по каждому идут пролёт-два и прыгают на следующий. Восточная башня у недостроенной руки — два ряда по шесть пролётов, длинные настилы вдоль статуи кольцом до плеча на +35, с неё мостки на плечо; западная ниже, до кисти на +20, — квадрат вокруг пустого ядра с Г-образными настилами, в ядре две кладовые-перемычки. Башни связывают двое мостков: перед ногами на +12,8 и за спиной на +20. На постамент — парадный марш с юга и нижние настилы обеих башен. На полу каменоломня: готовая кисть на катках, барабаны руки, мастерская Левия, артель каменщиков, контора десятника, навес тёсчиков и стоянка жильщиков.');
  r.level(0, CEIL).carve(-16.8, -16.8, 16.8, 16.8);
  const box = (x1, y1, z1, x2, y2, z2, ry) => r.block((x1 + x2) / 2, (z1 + z2) / 2, x2 - x1, z2 - z1, { y: y1, h: y2 - y1, ry });
  const steps = (a, b, h) => { const out = []; for (let i = 0; a + i * h < b - 1e-6; i++) out.push([a + i * h, Math.min(b, a + (i + 1) * h)]); return out; };
  const pairs = list => list.slice(0, -1).map((y, i) => [y, list[i + 1]]);
  // Курс камня: сплошной барабан-эллипс или кольцо из SEG стенок с вершинами на том же эллипсе (skip — пропущенные грани, от востока к северу).
  const drum = (q, y1, y2) => r.add('column', 'Wall Column', [q.cx, y1, q.cz], [q.wx, y2 - y1, q.wz], { round: true });
  const shell = (q, y1, y2, th, skip = []) => {
    const pt = i => [q.cx + q.wx / 2 * Math.cos(i * 2 * Math.PI / SEG), q.cz + q.wz / 2 * Math.sin(i * 2 * Math.PI / SEG)];
    for (let i = 0; i < SEG; i++) {
      if (skip.includes(i)) continue;
      const [x0, z0] = pt(i), [x1, z1] = pt(i + 1), len = Math.hypot(x1 - x0, z1 - z0), tx = (x1 - x0) / len, tz = (z1 - z0) / len, mx = (x0 + x1) / 2, mz = (z0 + z1) / 2;
      const out = tz * (mx - q.cx) - tx * (mz - q.cz) > 0 ? 1 : -1;
      r.block(mx - out * tz * th / 2, mz + out * tx * th / 2, len + 0.1, th, { y: y1, h: y2 - y1, ry: Math.round(Math.atan2(-tz, tx) / DEG * 100) / 100 });
    }
  };
  // Прямоугольники, вписанные в эллипс курса: пол камеры и крышка плеч.
  const cover = (q, holes = [], x1 = -99) => subtract(rect(Math.max(x1, q.cx - q.wx / 2), q.cz - q.wz / 2, q.cx + q.wx / 2, q.cz + q.wz / 2), holes, ovalOf(q));
  const inner = (tab, y, th) => { const q = prof(tab, y); return { ...q, wx: q.wx - 2 * th, wz: q.wz - 2 * th }; };
  const plank = (x1, z1, x2, z2, y) => r.add('floor', 'Floor', [(x1 + x2) / 2, y - 0.2, (z1 + z2) / 2], [Math.abs(x2 - x1), 0.2, Math.abs(z2 - z1)]);

  // ---------- Статуя ----------
  r.platform(-8, -6, 8, 6, P);
  r.stairs(-3.4, -7.9, 4, 3.8, P, 0);                                    // парадный подъём с юга
  // Ступни: подъём и носок перед щиколоткой.
  for (const s of [-1, 1]) { box(s * 2.8 - 1.6, P, -2.6, s * 2.8 + 1.6, P + 1.5, -0.9); box(s * 2.8 - 1.7, P, -4.1, s * 2.8 + 1.7, P + 0.9, -2.6); }
  // Ноги: правая (запад) полая, вход в пятке с севера на два курса; левая сплошная.
  for (const [y1, y2] of steps(P, F1, 1.2)) { shell(prof(LEG, (y1 + y2) / 2, -1), y1, y2, TH_LEG, y1 < P + 2.3 ? [2, 3] : []); drum(prof(LEG, (y1 + y2) / 2), y1, y2); }
  box(-0.6, 21.2, -2.2, 0.6, F1, 2.2);
  // Торс: бёдра, талия, грудь, плечи; над плечами крышка с отверстием шеи.
  for (const [y1, y2] of pairs([22.4, 23.6, 24.8, 26, 27.2, 28.4, 29.6, 30.8, 32, 33.2, 33.6, 34, 34.4, 34.8, 35.2])) shell(prof(TORSO, (y1 + y2) / 2), y1, y2, TH_BODY);
  for (const a of cover(prof(TORSO, 35), [rect(-1.35, -0.85, 1.35, 2.05)])) box(a.x1, 34.9, a.z1, a.x2, 35.2, a.z2);
  // Шея и голова: кольца до темени, курс глаз с двумя щелями зрачков по сторонам переносицы, темя сплошное.
  for (const [y1, y2] of pairs([35.2, 36, 36.8])) shell(prof(NECK, (y1 + y2) / 2), y1, y2, TH_HEAD);
  for (const [y1, y2] of pairs([36.8, 37.4, 38, 38.6, 39.1, 39.5, 40.1, 40.7, 41.1])) shell(prof(HEAD, (y1 + y2) / 2), y1, y2, TH_HEAD, y1 === 39.1 ? [8, 9] : []);
  for (const [y1, y2] of pairs([41.1, 41.35, 41.6])) drum(prof(HEAD, (y1 + y2) / 2), y1, y2);
  box(-0.5, 36.8, -1.85, 0.5, 37.1, -1.45); box(-1, 36.8, -1.5, 1, 37.1, -1);
  { const q = prof(HEAD, 39.3); box(-0.4, 39.1, q.cz - q.wz / 2, 0.4, 39.5, q.cz - q.wz / 2 + 0.45); }
  // Руки: правая опущена, кулак на рукояти меча; левая — плечо до середины, ниже сырой торец.
  for (const [y1, y2] of pairs([18.8, 19.6, 20.4, 21.2, 21.8, 22.6, 23.6, 24.6, 25.4, 26.4, 27.4, 28.4, 29.6, 30.6, 31.4, 32.4, 33.2, 33.8, 34.4, 35])) { drum(prof(ARM, (y1 + y2) / 2, -1), y1, y2); if (y1 >= 29.6) drum(prof(ARM, (y1 + y2) / 2), y1, y2); }
  box(...RAW[0]);
  box(-6.65, P, -2.22, -5.75, 18.3, -1.98); box(-7.7, 18.3, -2.4, -4.7, 18.8, -1.8); r.column(-6.2, -2.1, { s: 0.9, y: 21.3, h: 0.9, round: true });
  // Барабан локтя висит на стреле перед недостроенной рукой.
  r.add('column', 'Wall Column', [DRUM[0], DRUM[1], DRUM[2]], [2.4, 1.2, 2.8], { round: true });

  // ---------- Подъём внутри: настилы по четвертям шахты, камеры к востоку от неё ----------
  for (let i = 1; i <= LAST; i++) for (const a of quad(i)) plank(a.x1, a.z1, a.x2, a.z2, P + i * HOP);
  for (const a of cover(inner(TORSO, F1 + 0.3, TH_BODY), [], -0.5)) r.slab(a.x1, a.z1, a.x2, a.z2, F1);
  for (const a of cover(inner(TORSO, F1B + 0.1, TH_BODY), [], shaft(F1B - 0.1)[2] + 0.02)) plank(a.x1, a.z1, a.x2, a.z2, F1B);
  for (const a of cover(inner(TORSO, F2 + 0.2, TH_BODY), [], -0.5)) r.slab(a.x1, a.z1, a.x2, a.z2, F2);
  { const [, , x2, z2] = NECK_BOX, [, z1] = NECK_BOX; plank(0, (z1 + z2) / 2, x2, z2, FH); plank(-1.2, -1.3, 1.2, z1, FH); plank(-0.7, -1.75, 0.7, -1.3, FH); }
  r.chest('Urn', 2.7, -1.3, { y: F1 }); r.prop('Кости', 1.7, 1.4, 1.2, 0.8, 0.2, { y: F1 }); r.candle(2.9, 0.9, F1);
  r.chest('SmallOakChest', 1.7, -0.9, { y: F1B, ry: 0 }); r.candle(1.2, 1, F1B);
  r.chest('LargeOakChest', 3, -1.1, { y: F2, ry: 270 }); r.trap('Spike', 0.5, -1.4, { y: F2 }); r.trap('Vent', 0.4, 1.3, { y: F2 }); r.brazier(3, 1.2, F2);
  r.chest('GoldenChest', -0.65, -1.05, { y: FH, ry: 0 }); r.chest('GoldPile', 0.6, 1.25, { y: FH }); r.candle(0.85, -1, FH);
  for (const i of [8, 16]) { const [x1, z1, x2, z2] = quadBox(i); r.candle((x1 + x2) / 2, (z1 + z2) / 2, P + i * HOP); }

  // ---------- Леса: настилы кольцом, стойки по узлам пролётов (в ядре западной башни стойки нет), мостки между башнями ----------
  const std = (x, z, top, y = 0) => r.column(x, z, { s: STD, y, h: top - y });
  for (const T of TOWERS) {
    for (const d of T.decks) for (const a of d.rects) plank(...a, d.y);
    const ring = new Set(T.decks.flatMap(d => d.core ? [] : d.cells.map(String)));
    T.X.forEach((x, a) => T.Z.forEach((z, b) => { if ([[a - 1, b - 1], [a, b - 1], [a - 1, b], [a, b]].some(c => ring.has(String(c)))) std(x, z, T.std(z)); }));
  }
  plank(7.9, -1.03, 8.44, 1.03, P); plank(-8.44, -1.83, -7.9, -0.17, P);   // с нижних настилов на постамент
  plank(5.5, -1.1, 8.42, 1.06, ETOP);                                      // мостки на левое плечо
  for (const [s, y] of [[1, WTOP], [-1, FB]]) {                            // мостки за спиной и перед ногами
    plank(-10.13, s * 4.6, 8.44, s * 5.7, y); plank(-10.13, s * 3.86, -8.47, s * 4.6, y);
    for (const x of PX) std(x, s * 5.84, y + 1.1, Math.abs(x) > 8 ? 0 : P);
  }
  r.chest('Crate', 12.5, 7.8, { y: 14 * HOP }); r.chest('Urn', 9.5, 7.9, { y: 21 * HOP }); r.chest('SmallOakChest', 12.5, -5.4, { y: 31 * HOP, ry: 90 }); r.chest('LargeOakChest', 6.1, 0, { y: ETOP, ry: 90 });
  r.chest('Urn', -13.4, -0.9, { y: 9 * HOP }); r.chest('Crate', -11.4, 0.9, { y: 21 * HOP });
  r.candle(9.5, -0.2, 2 * RING); r.candle(9.5, 0.6, 7 * RING); r.candle(9.5, -2.8, 10 * RING); r.candle(-9.5, 2.9, 9 * HOP); r.candle(3, 5.2, WTOP); r.candle(-3, -5.2, FB);

  // ---------- Каменоломня ----------
  // Хижина: одна комната под кровлей.
  const hut = (x1, z1, x2, z2, { N, S, E, W }, h = 3.2) => {
    const o = { th: 0.4, h };
    if (z2 < 16.8) r.doorWall(Math.max(x1 - 0.2, -16.8), z2, Math.min(x2 + 0.2, 16.8), z2, N || [], o);
    if (z1 > -16.8) r.doorWall(Math.max(x1 - 0.2, -16.8), z1, Math.min(x2 + 0.2, 16.8), z1, S || [], o);
    if (x2 < 16.8) r.doorWall(x2, z1 + 0.2, x2, z2 - 0.2, E || [], o);
    if (x1 > -16.8) r.doorWall(x1, z1 + 0.2, x1, z2 - 0.2, W || [], o);
    r.slab(Math.max(x1 - 0.3, -16.8), Math.max(z1 - 0.3, -16.8), Math.min(x2 + 0.3, 16.8), Math.min(z2 + 0.3, 16.8), h + 0.6);
  };
  const post = (x, z, h = 2.7) => r.column(x, z, { s: 0.24, h });
  // Мастерская Левия (север, западнее оси): мастерская и за перегородкой его угол; навес с пробной головой на востоке.
  hut(-6.8, 11.8, 0.4, 16.8, { S: [-4.6] }); r.doorWall(-1.8, 12, -1.8, 16.8, [13.6], { th: 0.3, h: 3.2 });
  r.prop('Верстак', -5.4, 16.2, 2.4, 0.9, 0.9); r.prop('Койка', -0.7, 16.1, 1.9, 0.9, 0.5); r.chest('LargeOakChest', -0.3, 12.5, { ry: 270 });
  post(3.6, 13.1); post(3.6, 16.5); r.block(2.2, 14.8, 1.2, 1.2, { h: 1 });
  // Артель каменщиков (северо-запад): нары, стол, общий ящик.
  hut(-16.8, 12.4, -10.6, 16.8, { S: [-12.6] }); r.prop('Койка', -15.9, 15.6, 0.9, 1.9, 0.5); r.prop('Койка', -14.6, 15.6, 0.9, 1.9, 0.5); r.prop('Стол', -12, 15.6, 1.2, 0.8, 0.8); r.chest('Crate', -16, 13.4);
  // Контора десятника и склад (юго-запад): стол с книгой нарядов, полки, бочка, сундук артели.
  hut(-16.8, -16.8, -11.4, -10.8, { E: [-13.4] }); r.prop('Полки с припасами', -14.4, -16.2, 3.4, 0.5, 2.2); r.prop('Стол', -12.6, -15.6, 1.2, 0.8, 0.8); r.chest('Barrel', -16, -11.8); r.chest('SmallOakChest', -16, -13.6, { ry: 90 });
  // Навес тёсчиков у южной стены: верстак-банкер, стойка с инструментом.
  post(-6.4, -14.6); post(-2.2, -14.6); r.prop('Верстак', -4.6, -16.2, 2.6, 0.9, 0.9); r.prop('Стойка с оружием', -2.9, -16.4, 1.4, 0.5, 1.8);
  // Стоянка жильщиков (северо-восток): полог на двух стойках, ящики.
  post(12.2, 12.6, 2.2); post(16.2, 12.6, 2.2); r.prop('Штабель ящиков', 15.8, 15.8, 1.3, 1.3, 1.6);
  // Блоки у стен рвут кольцо (на западе его рвёт башня лесов), штабеля прикрывают проёмы.
  for (const [x, z, w, d, h, ry] of [[15.4, -3, 2.8, 3.4, 3.6, 0], [14, -13.2, 5.6, 7.2, 2.6, 0], [8.4, -9.4, 3.2, 2, 1.8, 12], [-7.6, -9.6, 2.4, 1.8, 2, 345], [7.4, 11.6, 2.2, 1.6, 1.8, 20], [-12.4, 9, 1.6, 2, 1.4, 10], [1.6, 8.5, 3.4, 1.4, 2.2, 6]]) r.block(x, z, w, d, { h, ry });
  r.prop('Обломки', -11, 6.8, 1.6, 1.2, 0.9, { ry: 20 }); r.prop('Рудная вагонетка', 14.8, 10.4, 2, 1.2, 1.2, { ry: 95 }); r.prop('Обломки', 11.6, -8, 1.8, 1.2, 0.9, { ry: 35 }); r.prop('Стойка с оружием', -13, -9.6, 2, 0.6, 1.8);
  // Готовая кисть левой руки на катках перед постаментом и два барабана предплечья у восточной стены.
  r.block(HAND[0], HAND[1], 2.6, 3.2, { h: 1.3, ry: HAND[2] });
  for (const y of [0, 1.2]) r.add('column', 'Wall Column', [DRUMS[0], y, DRUMS[1]], [2.4 - y * 0.1, 1.2, 2.7 - y * 0.1], { round: true });

  r.brazier(-10, 9.6); r.brazier(9.8, -10.4); r.torch(-16.6, 6, 90, 0); r.torch(16.6, 2, 270, 2);
  r.start(8.4, 14, 180);
};

const gear = require('../sets/works');

// Вид. Колосс — император из курсов крупного тёсаного камня в скальном зале каменоломни: поножи, подол из ремней, мускульный панцирь,
// венец, меч. Леса — стойки с ригелями и раскосами по наружным граням, настилы уступами. История: Левий оставил напоследок левую руку.
// Она обрывается у локтя: торец на подмостях, барабан локтя висит на стреле, готовая кисть лежит на катках перед постаментом, в его
// мастерской глиняная модель кисти. Лицо он высек по монетам. Тайник каменщика в тазу и поясе статуи, вход в пятке прикрывала плита.
// Надпись на постаменте не дописана, Спящие перечеркнули её руной; жильщики ночуют под пологом на северо-востоке.
exports.dress = S => {
  const { D } = S, { put, tile, beam, R, J, chance } = D, G = gear(S), on = (w, fn) => w && fn(...w);
  const inStatue = o => Math.abs(o.p[0]) < 7.8 && Math.abs(o.p[2]) < 4.7 && o.p[1] >= P - 0.01;
  S.theme({ rock: 'rock', wall: 'stone', floor: 'rock', platform: 'hewn', arch: 'stone', age: 0.5, density: 1, damp: 0.06, mat: o => {
    const y = o.p[1], top = y + o.s[1], thin = Math.min(o.s[0], o.s[2]) < 0.5;
    if (o.cat === 'column' && thin) { if (Math.abs(o.s[0] - STD) < 0.01) o.bare = true; return 'timber'; }
    if (o.cat === 'floor' && o.s[1] < 0.3) return 'planks';
    if (o.cat === 'stairs') return 'hewn';
    if (isRaw(o)) { o.bare = true; return 'slab'; }
    if (inStatue(o) && (o.cat === 'wall' || o.cat === 'column')) { o.bare = true; return 'hewn'; }
    if (o.cat === 'floor') return Math.abs(top - 3.8) < 0.01 ? 'planks' : top > 4.9 ? 'hewn' : undefined;
    if (o.cat === 'column') { o.bare = true; return 'hewn'; }
    if (o.cat !== 'wall') return undefined;
    if (Math.min(o.s[0], o.s[2]) <= 0.46 && top <= 3.21) return 'studs';
    return y === 0 ? (o.s[0] > 5 ? 'rock' : 'hewn') : undefined;
  } });
  S.auto({ skip: ['crowns'] });
  const level = (x, z, y) => { const f = S.floor(x, z, y); return f !== undefined && Math.abs(f - y) < 0.05; }, off = (k, p, d = 0.04) => p + (k === 'N' || k === 'E' ? d : -d);
  G.traps();

  // Кожа статуи. Точка на курсе: a — от лица по часовой, если смотреть сверху (0 — юг, 90 — восток, 180 — спина), out — наружу.
  const sk = (tab, side, a, y, out = 0) => {
    const q = prof(tab, y, side), ax = q.wx / 2, az = q.wz / 2, sa = Math.sin(a * DEG), ca = Math.cos(a * DEG), n = Math.hypot(sa / ax, ca / az), nx = sa / ax / n, nz = -ca / az / n;
    return [q.cx + ax * sa + nx * out, q.cz - az * ca + nz * out, Math.atan2(nx, nz) / DEG];
  };
  // Плита на коже (y — низ), диск лицом наружу (y — центр), пояс из плит вокруг курса, брус по коже между двумя точками [a, y].
  const plate = (name, m, tab, side, a, y, w, h, d, { sink = d * 0.35, roll = 0, round } = {}) => { const [x, z, ry] = sk(tab, side, a, y + h / 2, d / 2 - sink); return put(name, m, x, y, z, w, h, d, { ry, roll, round }); };
  const disc = (name, m, tab, side, a, y, w, h, th, sink = th * 0.4) => { const [x, z, ry] = sk(tab, side, a, y, -sink); return put(name, m, x, y, z, w, th, h, { round: true, pitch: 90, ry }); };
  const band = (name, m, tab, side, y, h, d, { a0 = 0, a1 = 360, n = 14, sink = d * 0.35 } = {}) => {
    for (let i = 0; i < n; i++) { const da = (a1 - a0) / n, a = a0 + da * (i + 0.5), p = sk(tab, side, a - da / 2, y + h / 2), q = sk(tab, side, a + da / 2, y + h / 2); plate(name, m, tab, side, a, y, Math.hypot(q[0] - p[0], q[1] - p[1]) + d * 0.3, h, d, { sink }); }
  };
  const rib = (name, m, tab, side, p0, p1, th, th2 = th, out = 0) => { const a = sk(tab, side, p0[0], p0[1], out), b = sk(tab, side, p1[0], p1[1], out); return beam(name, m, [a[0], p0[1], a[1]], [b[0], p1[1], b[1]], th, th2); };

  // --- Леса: доски и лаги настилов, прогоны и вязки по краям настилов, лееры по наружным граням, ригели и раскосы, подпятники ---
  const stds = S.room.items.filter(o => o.cat === 'column' && Math.abs(o.s[0] - STD) < 0.01).map(o => ({ x: o.p[0], z: o.p[2], y: o.p[1], top: o.p[1] + o.s[1] }));
  const node = (x, z) => stds.find(q => Math.abs(q.x - x) < 0.3 && Math.abs(q.z - z) < 0.3);
  const rope = (a, b, y, m = 'rope') => { beam('Леер', m, [a[0], y + 1, a[1]], [b[0], y + 0.96 + J(0.02), b[1]], 0.035); beam('Нижний леер', m, [a[0], y + 0.52, a[1]], [b[0], y + 0.5, b[1]], 0.03); };
  const inBody = o => Math.abs(o.p[0]) < 4.5 && Math.abs(o.p[2]) < 3;
  for (const o of S.room.items.filter(q => q.cat === 'floor' && q.s[1] < 0.3)) {
    const [x, y0, z] = o.p, y = y0 + 0.2, x1 = x - o.s[0] / 2, x2 = x + o.s[0] / 2, z1 = z - o.s[2] / 2, z2 = z + o.s[2] / 2, ax = o.s[0] >= o.s[2], inner = inBody(o), len = ax ? o.s[0] : o.s[2];
    D.deck(x1 + 0.01, z1 + 0.01, x2 - 0.01, z2 - 0.01, y, { along: ax ? 'x' : 'z', bw: 0.3, wear: inner ? 0.5 : 1.3 });
    if (len < 0.5) continue;
    const e = inner ? 0.1 : 0.14;
    for (let i = 0, n = Math.max(2, Math.round(len / 1.3) + 1); i < n; i++) { const t = 0.12 + (len - 0.24) * i / (n - 1); ax ? put('Лага настила', 'timber', x1 + t, y0 - 0.14, z, 0.14, 0.14, o.s[2] + 2 * e) : put('Лага настила', 'timber', x, y0 - 0.14, z1 + t, o.s[0] + 2 * e, 0.14, 0.14); }
    if (inner) continue;
    for (let i = 0, n = Math.round(o.s[0] * o.s[2] / 5); i < n; i++) {
      const sx = R(x1 + 0.3, x2 - 0.3), sz = chance(0.5) ? z1 + 0.3 : z2 - 0.3, kind = D.rnd(), fy = y + 0.035;
      if (kind < 0.4) for (let j = 0; j < 4; j++) put('Каменный скол', 'hewn', sx + J(0.2), fy, sz + J(0.2), R(0.06, 0.2), R(0.04, 0.1), R(0.05, 0.15), { ry: R(0, 180), roll: J(20) });
      else if (kind < 0.55) put('Зубило', 'iron', sx, fy, sz, 0.03, 0.03, 0.26, { ry: R(0, 180) }); else if (kind < 0.67) { put('Киянка', 'wood', sx, fy, sz, 0.12, 0.1, 0.2, { ry: R(0, 180) }); put('Рукоять киянки', 'timber', sx, fy + 0.03, sz, 0.035, 0.035, 0.34, { ry: R(0, 180) }); }
      else if (kind < 0.77) G.bucket(sx, fy, sz); else if (kind < 0.87) G.coil(sx, fy, sz, 'rope', 0.4); else put('Каменная пыль', 'plaster', sx, fy, sz, R(0.4, 0.8), 0.012, R(0.3, 0.6), { round: true, ry: R(0, 180) });
    }
  }
  // Края настилов: прогон под каждой гранью, вязки в узлах; на наружных гранях башни, кроме грани к статуе и входов мостков, леер и бортовая доска.
  // Наружные грани башни: ригели через 2,4 м и раскосы зигзагом, у входа мостков проход свободен.
  const same = (g, ax, az, bx, bz) => [[g[0], g[2], ax, bx], [g[1], g[3], az, bz]].every(([p, q, u, v]) => Math.abs(Math.min(p, q) - Math.min(u, v)) < 0.01 && Math.abs(Math.max(p, q) - Math.max(u, v)) < 0.01);
  for (const T of TOWERS) {
    const nx = T.X.length - 1, nz = T.Z.length - 1;
    for (const d of T.decks) {
      const edges = new Map(), knots = new Set(), y = d.y;
      for (const [i, j] of d.cells) for (const ed of [[i, j, i + 1, j, 0, 1], [i + 1, j, i + 1, j + 1, -1, 0], [i, j + 1, i + 1, j + 1, 0, -1], [i, j, i, j + 1, 1, 0]]) { const k = ed.slice(0, 4).join(); edges.set(k, edges.has(k) ? null : ed); }
      for (const ed of edges.values()) {
        if (!ed) continue;
        const [a, b, c, e, ix, iz] = ed, ax = T.X[a], az = T.Z[b], bx = T.X[c], bz = T.Z[e];
        beam('Прогон лесов', 'timber', [ax, y - 0.46, az], [bx, y - 0.44, bz], 0.13); knots.add(a + ',' + b); knots.add(c + ',' + e);
        const hull = a === c ? (a === 0 || a === nx) && Math.abs(ax - T.face) > 0.01 : b === 0 || b === nz;
        if (!hull || T.gates.some(g => Math.abs(g[4] - y) < 0.01 && same(g, ax, az, bx, bz))) continue;
        const sx = ix * 0.2, sz = iz * 0.2, len = Math.hypot(bx - ax, bz - az) - 0.3;
        rope([ax + sx, az + sz], [bx + sx, bz + sz], y); put('Бортовая доска', 'wood', (ax + bx) / 2 + sx * 1.4, y, (az + bz) / 2 + sz * 1.4, a === c ? 0.04 : len, 0.16, a === c ? len : 0.04, { roll: J(1) });
      }
      for (const k of knots) { const [a, b] = k.split(',').map(Number); put('Вязка лесов', 'rope', T.X[a], y - 0.56, T.Z[b], 0.46, 0.2, 0.46, { round: true }); }
    }
    const segs = [];
    for (let j = 0; j < nz; j++) for (const i of [0, nx]) if (Math.abs(T.X[i] - T.face) > 0.01) segs.push([T.X[i], T.Z[j], T.X[i], T.Z[j + 1]]);
    for (let i = 0; i < nx; i++) for (const j of [0, nz]) segs.push([T.X[i], T.Z[j], T.X[i + 1], T.Z[j]]);
    segs.forEach(([ax, az, bx, bz], f) => {
      const top = Math.min(node(ax, az).top, node(bx, bz).top), g = T.gates.find(q => same(q, ax, az, bx, bz)), gy = g ? g[4] : -99;
      for (let yy = 2.4, j = 0; yy < top - 0.3; yy += 2.4, j++) {
        if (yy > gy && yy < gy + 2.3) continue;
        beam('Ригель лесов', 'timber', [ax, yy, az], [bx, yy + 0.03, bz], 0.1);
        if ((j + f) % 2 === 0 && yy + 2.4 < top - 0.3 && !(yy > gy - 2.5 && yy < gy + 2.3)) (j + f) % 4 < 2 ? beam('Раскос лесов', 'timber', [ax, yy + 0.08, az], [bx, yy + 2.34, bz], 0.08) : beam('Раскос лесов', 'timber', [bx, yy + 0.08, bz], [ax, yy + 2.34, az], 0.08);
      }
    });
  }
  for (const s of stds) {
    if (s.y < 0.1) { put('Подпятник стойки', 'hewn', s.x, 0, s.z, 0.62, 0.12, 0.62, { ry: R(0, 40) }); put('Клин под стойкой', 'wood', s.x + 0.24, 0.12, s.z, 0.14, 0.06, 0.2, { ry: R(0, 180) }); }
    else put('Подкладка стойки', 'wood', s.x, s.y, s.z, 0.7, 0.07, 0.5, { ry: R(0, 30) });
    for (let yy = 6 + R(0, 1); yy < s.top - 1; yy += 6) { put('Стык стойки', 'rope', s.x, yy, s.z, 0.44, 0.5, 0.44, { round: true }); put('Накладка стыка', 'timber', s.x + 0.2, yy - 0.3, s.z, 0.08, 1.1, 0.2); }
    put('Оголовок стойки', 'rope', s.x, s.top - 0.12, s.z, 0.4, 0.1, 0.4, { round: true });
    if (s.y < 0.1 && chance(0.3)) { put('Сгнившая подошва стойки', 'soot', s.x, 0.1, s.z, 0.38, 0.4, 0.38); for (let i = 0; i < 3; i++) put('Щепа', 'wood', s.x + J(0.4), 0, s.z + J(0.4), R(0.15, 0.4), 0.03, 0.06, { ry: R(0, 180) }); }
  }
  // Мостки между башнями (за спиной и перед ногами): леера по обе стороны на своих стойках, прогоны и ригель по стойкам, пальцы и подкосы в статую.
  const railRun = (x1, x2, z, y) => { const n = Math.round((x2 - x1) / 2.2); for (let i = 0; i <= n; i++) { const x = x1 + (x2 - x1) * i / n; put('Стойка леера', 'timber', x, y, z, 0.08, 1.05, 0.08, { roll: J(2) }); if (i) rope([x1 + (x2 - x1) * (i - 1) / n, z], [x, z], y); } };
  for (const [s, y] of [[1, WTOP], [-1, FB]]) {
    railRun(-10.07, 8.4, s * 5.64, y); railRun(-8.4, 8.3, s * 4.66, y);
    for (const x of PX) { beam('Прогон мостков', 'timber', [x, y - 0.26, s * 5.84], [x, y - 0.26, s * 4.5], 0.14); put('Вязка лесов', 'rope', x, y - 0.4, s * 5.84, 0.46, 0.2, 0.46, { round: true }); }
    for (const x of [-2.6, 2.6]) { beam('Палец мостков', 'timber', [x, y - 0.3, s * 5.6], [x, y - 0.3, s * 2.2], 0.16); beam('Подкос мостков', 'timber', [x, y - 0.36, s * 4.6], [x, y - 2.6, s * 2.3], 0.12); }
    [-10.13, ...PX, 8.3].forEach((x, i, a) => { if (i) beam('Ригель мостков', 'timber', [a[i - 1], y - 0.36, s * 5.84], [x, y - 0.36, s * 5.84], 0.12); });
  }
  // Мостки на плечо: леера, пальцы от башни; подмости под торцом руки: два бруса от стоек, поперечины, клинья, подкосы.
  for (const z of [-1.04, 1]) { for (const x of [5.6, 7]) put('Стойка леера', 'timber', x, ETOP, z, 0.08, 1.05, 0.08, { roll: J(2) }); rope([5.6, z], [7, z], ETOP); rope([7, z], [8.3, z < 0 ? -1.2 : 1.2], ETOP); beam('Палец мостков', 'timber', [8.3, ETOP - 0.28, z], [5.2, ETOP - 0.26, z], 0.14); }
  for (const z of [-1.2, 1.2]) { beam('Брус подмостей', 'timber', [8.3, 28.5, z], [4.7, 28.5, z * 0.85], 0.22); beam('Подкос подмостей', 'timber', [8.3, 25.6, z], [5.6, 28.4, z * 0.85], 0.16); put('Вязка лесов', 'rope', 8.3, 28.34, z, 0.5, 0.3, 0.5, { round: true }); }
  for (const x of [5.2, 6, 6.8]) { put('Поперечина подмостей', 'timber', x, 28.58, 0, 0.22, 0.2, 2.7); for (const z of [-0.8, 0.8]) put('Клин подмостей', 'wood', x, 28.74, z, 0.3, 0.06, 0.16, { ry: R(0, 30) }); }
  // Стрела на южных стойках восточной башни: балка над рукой, подкос, блок, канат к стропам барабана локтя, ворот на верхнем настиле.
  beam('Стрела', 'timber', [13.3, 38.3, -3.6], [5.4, 38.3, -3.6], 0.3); beam('Подкос стрелы', 'timber', [8.3, 36.2, -3.6], [6, 38.2, -3.6], 0.2); beam('Подкос стрелы', 'timber', [10.7, 36.6, -3.6], [12.6, 38.2, -3.6], 0.16);
  for (const x of EX) put('Вязка стрелы', 'rope', x, 38.1, -3.6, 0.5, 0.4, 0.5, { round: true });
  put('Блок стрелы', 'iron', DRUM[0] - 0.1, 37.75, -3.6, 0.6, 0.2, 0.6, { round: true, roll: -90 }); beam('Канат стрелы', 'rope', [DRUM[0], 37.8, -3.58], [DRUM[0], DRUM[1] + 2.4, DRUM[2]], 0.05);
  for (const [dx, dz] of [[-0.9, 0], [0.9, 0], [0, -1.1], [0, 1.1]]) beam('Строп', 'rope', [DRUM[0] + dx, DRUM[1] + 1.2, DRUM[2] + dz], [DRUM[0], DRUM[1] + 2.4, DRUM[2]], 0.045);
  for (const dy of [0.25, 0.9]) put('Обвязка барабана', 'rope', DRUM[0], DRUM[1] + dy, DRUM[2], 2.46, 0.07, 2.86, { round: true });
  put('Кованый гак', 'iron', DRUM[0], DRUM[1] + 2.36, DRUM[2], 0.14, 0.3, 0.1);
  beam('Ходовой канат', 'rope', [12.8, 38.2, -3.55], [12.2, 35.1, -2.4], 0.045);
  for (const z of [-2.9, -1.9]) put('Станина ворота', 'timber', 12.2, 34.44, z, 0.18, 0.9, 0.18); put('Барабан ворота', 'timber', 12.2, 35.04, -2.95, 0.42, 1.1, 0.42, { round: true, pitch: 90 }); beam('Рукоять ворота', 'iron', [12.2, 35.04, -1.8], [12.5, 35.44, -1.6], 0.04);
  // Пылевые завесы на наружной грани башни у руки, ящики раствора на общих настилах.
  for (const [x, y, z, w] of [[13.12, 27.2, -2.4, 2], [13.12, 31.2, 0, 2]]) { put('Мешковина', 'cloth', x, y - 1.2, z, 0.03, 2.2, w, { roll: J(2) }); for (let i = 0; i < 3; i++) put('Подвязка', 'rope', x, y + 0.9, z - w / 2 + 0.1 + i * (w - 0.2) / 2, 0.06, 0.2, 0.06); }
  for (const [x, y, z] of [[9.4, 5 * RING, 0.2], [9.4, 10 * RING, 0.4], [9.4, ETOP, -4.8]]) { put('Ящик раствора', 'wood', x, y + 0.035, z, 0.9, 0.28, 0.6, { ry: J(6) }); put('Раствор', 'plaster', x, y + 0.24, z, 0.8, 0.06, 0.5, { ry: J(6) }); put('Мастерок', 'iron', x + 0.3, y + 0.32, z, 0.1, 0.02, 0.24, { ry: 30 }); }

  // --- Постамент: карниз и цоколь, недописанная надпись в рамке, руна Спящих поверх, кольца с гирляндами ---
  for (const [k, p, a, b] of [['S', -6, -8, 8], ['N', 6, -8, 8], ['W', -8, -6, 6], ['E', 8, -6, 6]]) {
    for (let u = a; u < b - 0.01; u += 2.4) { const w = Math.min(2.4, b - u); tile('Карниз постамента', 'hewn', k, p, u + w / 2, P - 0.42, w - 0.02, 0.32, 0.28, { sink: 0.01 }); tile('Цоколь постамента', 'hewn', k, p, u + w / 2, 0, w - 0.02, 0.5, 0.22, { sink: 0.01 }); }
  }
  tile('Рамка надписи', 'hewn', 'S', -6, 3.6, 1.05, 7.6, 0.14, 0.08, { sink: 0.01 }); tile('Рамка надписи', 'hewn', 'S', -6, 3.6, 2.75, 7.6, 0.14, 0.08, { sink: 0.01 });
  for (let r = 0; r < 3; r++) for (let u = 0.6, w = 0; u < (r < 2 ? 6.8 : 3.4); u += w + 0.18) { w = R(0.3, 0.9); tile('Высеченная строка', 'soot', 'S', -6, u + w / 2, 2.35 - r * 0.42, w, 0.2, 0.012, { sink: -0.05 }); }
  for (const y of [1.45, 1.75]) tile('Меловая разметка строки', 'paper', 'S', -6, 5.2, y, 3.2, 0.015, 0.012, { sink: -0.05 }); for (const a of [20, 80, 140]) tile('Руна Спящих', 'rune', 'S', -6, 3.6, 2, 1.8, 0.06, 0.012, { sink: -0.055, roll: a });
  for (let i = 0; i < 5; i++) { const h = R(0.06, 0.2); put('Свеча Спящих', 'bone', 2.8 + i * 0.4, 0, -6.35 + J(0.06), 0.05, h, 0.05, { round: true }); put('Наплыв воска', 'bone', 2.8 + i * 0.4, 0, -6.35, 0.14, 0.012, 0.12, { round: true }); }
  for (const [k, p] of [['W', -8], ['E', 8]]) { const zs = [-4.2, -1.4, 1.4, 4.2]; zs.forEach((u, i) => { tile('Кольцо для гирлянд', 'bronze', k, p, u, 2.4, 0.16, 0.16, 0.06, { sink: -0.03 }); if (i) { const a = D.at(k, p, zs[i - 1], 0.1), b = D.at(k, p, u, 0.1), m = [(a[0] + b[0]) / 2, 1.95, (a[1] + b[1]) / 2]; beam('Высохшая гирлянда', 'straw', m, [a[0], 2.42, a[1]], 0.07); beam('Высохшая гирлянда', 'straw', m, [b[0], 2.42, b[1]], 0.07); } }); }

  // --- Статуя: черты поверх курсов камня ---
  for (const s of [-1, 1]) {
    // Ступня в сандалии: подошва, пальцы с ногтями, ремни через подъём и вокруг щиколотки, косточка.
    put('Подошва сандалии', 'hewn', s * 2.8, P, -2.55, 3.7, 0.24, 3.6);
    [0.72, 0.6, 0.56, 0.52, 0.46].forEach((w, i) => { const x = s * (1.42 + [0, 0.74, 1.38, 1.98, 2.52][i]); put('Палец ноги', 'hewn', x, P + 0.24 + w * 0.42, -4.75 + i * 0.09, w, 0.85, w * 0.84, { round: true, pitch: 90 }); put('Ноготь', 'hewn', x, P + 0.24 + w * 0.8, -4.66 + i * 0.09, w * 0.6, 0.05, 0.3, { pitch: 8 }); });
    for (const z of [-3.3, -1.9]) put('Ремень сандалии', 'hewn', s * 2.8, P + (z < -3 ? 0.9 : 1.5), z, 3.52, 0.1, 0.42);
    put('Узел ремней', 'bronze', s * 2.8, P + 1.5, -1.9, 0.5, 0.16, 0.5, { round: true });
    for (const y of [4.7, 5.3]) band('Ремень сандалии', 'hewn', LEG, s, y, 0.3, 0.14, { n: 12 });
    disc('Косточка щиколотки', 'hewn', LEG, s, 90 * s, 4.6, 0.8, 0.8, 0.3);
    // Понож: кромки, ребро по голени, наколенник с розеткой; мышцы бедра над коленом.
    band('Кромка поножи', 'hewn', LEG, s, 5.9, 0.36, 0.2, { n: 12 }); band('Кромка поножи', 'hewn', LEG, s, 11.5, 0.4, 0.24, { a0: -110, a1: 110, n: 8 });
    for (let y = 6.3; y < 11.4; y += 1.02) plate('Ребро поножи', 'hewn', LEG, s, 0, y, 0.5, 1, 0.36, { sink: 0.1 });
    for (const a of [-55, 55]) for (let y = 6.5; y < 11; y += 1.5) plate('Пластина поножи', 'hewn', LEG, s, a, y, 1.3, 1.3, 0.14, { sink: 0.04 });
    disc('Наколенник', 'hewn', LEG, s, 0, 12.7, 2.3, 2.2, 0.5); disc('Розетка наколенника', 'bronze', LEG, s, 0, 12.7, 0.7, 0.7, 0.72, 0.16);
    for (const a of [-34, 30]) disc('Мышца бедра', 'hewn', LEG, s, a * s, 15.4, 1.5, 2.6, 0.34);
    disc('Икра', 'hewn', LEG, s, 180 - 22 * s, 9, 1.6, 3, 0.3); disc('Икра', 'hewn', LEG, s, 180 + 24 * s, 8.6, 1.5, 2.6, 0.3);
  }
  // Подол: ремни с бляхами от пояса до середины бедра, поверх короткий ряд язычков панциря; пояс с пряжкой.
  band('Туника под ремнями', 'hewn', KILT, 1, 21.2, 3.1, 0.14, { n: 26, sink: 0.2 });
  for (let i = 0; i < 34; i++) { const a = (i + 0.5) * 360 / 34, y = 20.5 + (i % 2) * 0.3 + J(0.06), d = i % 2 ? 0.2 : 0.3; plate('Ремень подола', 'hewn', KILT, 1, a, y, 0.56, 24.3 - y, d, { sink: 0.03, roll: J(1.5) }); plate('Бляха ремня', 'bronze', KILT, 1, a, y + 0.14, 0.3, 0.3, d + 0.1, { sink: 0.03 }); }
  for (let i = 0; i < 24; i++) { const a = i * 360 / 24; plate('Язычок панциря', 'hewn', KILT, 1, a, 23.2, 0.9, 1.3, 0.4, { sink: 0.05, round: true }); }
  band('Пояс', 'hewn', TORSO, 1, 24.3, 0.6, 0.3, { n: 26 }); disc('Пряжка пояса', 'bronze', TORSO, 1, 0, 24.6, 1, 0.9, 0.5, 0.1);
  // Панцирь по телу: грудные мышцы, ключицы, рёберная дуга, три ряда мышц живота, косые, пупок, печать на груди, кромки у шеи и плеч.
  for (const s of [-1, 1]) {
    disc('Грудная мышца', 'hewn', TORSO, 1, 25 * s, 31.9, 3.9, 2.5, 0.6); rib('Ключица', 'hewn', TORSO, 1, [5 * s, 33.9], [58 * s, 34.3], 0.3, 0.34, 0.05);
    rib('Рёберная дуга', 'hewn', TORSO, 1, [3 * s, 30.3], [42 * s, 28.7], 0.26, 0.26, 0.02);
    [28.9, 27.6, 26.3].forEach((y, i) => plate('Мышца живота', 'hewn', TORSO, 1, (9.5 + i) * s, y, 1.08 - i * 0.06, 1.1, 0.34, { sink: 0.08, round: false }));
    for (let i = 0; i < 3; i++) plate('Зубчатая мышца', 'hewn', TORSO, 1, (50 + i * 9) * s, 29.4 + i * 0.5, 0.9, 0.5, 0.22, { sink: 0.05, roll: -24 * s });
    disc('Косая мышца', 'hewn', TORSO, 1, 60 * s, 26.2, 1.5, 2.4, 0.34); rib('Паховая складка', 'hewn', TORSO, 1, [62 * s, 25.9], [20 * s, 24.9], 0.2, 0.2, 0.02);
    disc('Лопатка', 'hewn', TORSO, 1, 180 + 28 * s, 32, 2.4, 2.6, 0.4); rib('Мышца спины', 'hewn', TORSO, 1, [180 + 6 * s, 25.4], [180 + 7 * s, 33.2], 0.5, 0.3, 0.02);
    beam('Трапеция', 'hewn', [s * 1.3, 35.9, 0.7], [s * 4.3, 34.85, 0.4], 0.9, 2.4);
  }
  disc('Пупок', 'soot', TORSO, 1, 0, 26.9, 0.34, 0.3, 0.1, 0.04); for (let y = 26.3; y < 30; y += 0.9) plate('Белая линия', 'soot', TORSO, 1, 0, y, 0.07, 0.8, 0.05, { sink: 0.01 });
  disc('Медальон на груди', 'hewn', TORSO, 1, 0, 33.1, 1.3, 1.3, 0.5); disc('Печать Морнхейма', 'bronze', TORSO, 1, 0, 33.1, 0.7, 0.7, 0.7, 0.2);
  band('Кромка панциря у шеи', 'hewn', TORSO, 1, 34.5, 0.3, 0.22, { a0: -70, a1: 70, n: 8 }); disc('Кадык', 'hewn', NECK, 1, 0, 36, 0.5, 0.6, 0.24);
  for (let y = 25.2; y < 33.6; y += 0.7) plate('Борозда хребта', 'soot', TORSO, 1, 180, y, 0.1, 0.6, 0.05, { sink: 0.01 });
  // Руки: ламели наплечника, кромка рукава, браслеты, бицепс и локоть; кулак с пальцами на рукояти, меч с долом; у левой — сырой торец.
  for (const s of [-1, 1]) {
    for (let i = 0; i < 3; i++) band('Ламель наплечника', 'hewn', ARM, s, 33.5 - i * 0.75, 0.6, 0.2 + i * 0.03, { a0: s > 0 ? -20 : 160, a1: s > 0 ? 200 : 380, n: 8 });
    disc('Бляха наплечника', 'bronze', ARM, s, 90 * s, 34.1, 0.7, 0.7, 0.3, 0.06);
    band('Кромка рукава', 'hewn', ARM, s, 30.5, 0.4, 0.2, { n: 12 }); disc('Бицепс', 'hewn', ARM, s, 12 * s, 29.9, 1.6, 1.9, 0.3);
  }
  band('Браслет', 'bronze', ARM, -1, 28.5, 0.4, 0.16, { n: 12 }); band('Браслет запястья', 'bronze', ARM, -1, 21.7, 0.46, 0.18, { n: 10 });
  disc('Локоть', 'hewn', ARM, -1, 180, 26.3, 1.2, 1.3, 0.34); disc('Мышца предплечья', 'hewn', ARM, -1, -60, 24, 1.3, 2.4, 0.26);
  { const q = prof(ARM, 20, -1), zf = q.cz - q.wz / 2;
    for (let i = 0; i < 4; i++) put('Палец на рукояти', 'hewn', q.cx + 1.2, 19.15 + i * 0.6, zf - 0.02, 0.54, 2.4, 0.62, { round: true, roll: 90 });
    put('Большой палец', 'hewn', q.cx + 0.9, 20.2, zf + 0.1, 0.56, 1.3, 0.6, { round: true, pitch: -18 }); for (let i = 0; i < 4; i++) put('Костяшка', 'hewn', q.cx - 1.05, 19.15 + i * 0.6, zf + 0.5, 0.5, 0.3, 0.5, { round: true, roll: 90 }); }
  put('Навершие меча', 'bronze', -6.2, 22.2, -2.1, 0.7, 0.3, 0.7, { round: true }); for (const s of [-1, 1]) put('Шар крестовины', 'bronze', -6.2 + s * 1.55, 18.3, -2.1, 0.56, 0.5, 0.56, { round: true });
  put('Дол клинка', 'soot', -6.2, P + 1.2, -2.235, 0.16, 13.6, 0.02); for (const s of [-1, 1]) put('Лезвие', 'hewn', -6.2 + s * 0.47, P, -2.1, 0.06, 15.1, 0.12);
  for (let i = 0; i < 6; i++) put('Каменный скол', 'hewn', -6.2 + J(0.5), P, -2.1 + J(0.5), R(0.08, 0.2), 0.08, R(0.06, 0.14), { ry: R(0, 180) });
  { const [x1, y1, z1, x2, y2, z2] = RAW[0];
    for (const [k, p, u] of [['S', z1, (x1 + x2) / 2], ['E', x2, 0], ['N', z2, (x1 + x2) / 2]]) { for (const dy of [0.25, 0.55]) tile('Разметка суриком', 'clothRed', k, p, u, y1 + dy, 1.8, 0.025, 0.012, { sink: -0.005 }); for (let i = 0; i < 8; i++) tile('След шпунта', 'soot', k, p, u + J(0.9), y1 + R(0.08, 0.7), 0.05, 0.05, 0.012, { sink: -0.005 }); }
    for (const [dx, dz] of [[-0.6, -0.6], [0.6, -0.6], [-0.6, 0.6], [0.6, 0.6]]) put('Бронзовый пирон', 'bronze', (x1 + x2) / 2 + dx, y1 - 0.2, dz, 0.12, 0.3, 0.12, { round: true }); }
  // Лицо. Надбровья, нос от переносицы (её камень стоит между зрачками-щелями), веки, скулы, губы, подбородок, челюсть, уши.
  { const face = (a, y, out = 0) => sk(HEAD, 1, a, y, out), fz = y => face(0, y)[1];
    beam('Спинка носа', 'hewn', [0, 39.65, fz(39.65) + 0.05], [0, 38.5, fz(38.5) - 0.62], 0.46, 0.5); put('Кончик носа', 'hewn', 0, 38.32, fz(38.4) - 0.56, 0.66, 0.4, 0.6, { round: true });
    for (const s of [-1, 1]) {
      put('Крыло носа', 'hewn', s * 0.36, 38.3, fz(38.4) - 0.2, 0.34, 0.34, 0.46, { round: true }); put('Ноздря', 'soot', s * 0.2, 38.29, fz(38.4) - 0.5, 0.16, 0.03, 0.2, { round: true });
      rib('Надбровье', 'hewn', HEAD, 1, [4 * s, 39.62], [24 * s, 39.84], 0.3, 0.42, 0.06); rib('Надбровье', 'hewn', HEAD, 1, [24 * s, 39.84], [47 * s, 39.66], 0.28, 0.36, 0.04);
      rib('Верхнее веко', 'hewn', HEAD, 1, [11 * s, 39.5], [25 * s, 39.58], 0.12, 0.26, 0.03); rib('Верхнее веко', 'hewn', HEAD, 1, [25 * s, 39.58], [39 * s, 39.44], 0.12, 0.24, 0.03);
      rib('Нижнее веко', 'hewn', HEAD, 1, [12 * s, 39.08], [26 * s, 39.0], 0.1, 0.2, 0.02); rib('Нижнее веко', 'hewn', HEAD, 1, [26 * s, 39.0], [38 * s, 39.1], 0.1, 0.2, 0.02);
      disc('Скула', 'hewn', HEAD, 1, 37 * s, 38.62, 1, 0.56, 0.3, 0.16); plate('Тень глазницы', 'soot', HEAD, 1, 35 * s, 39.14, 0.5, 0.34, 0.05, { sink: 0.01 }); rib('Ресницы', 'soot', HEAD, 1, [12 * s, 39.46], [38 * s, 39.42], 0.05, 0.2, 0.02); rib('Носогубная складка', 'hewn', HEAD, 1, [10 * s, 38.5], [18 * s, 37.9], 0.14, 0.2, 0.02);
      rib('Челюсть', 'hewn', HEAD, 1, [14 * s, 37.0], [74 * s, 37.75], 0.36, 0.34, 0.02); rib('Уголок губ', 'soot', HEAD, 1, [15 * s, 37.98], [19 * s, 37.92], 0.06, 0.1, 0.06);
      plate('Ухо', 'hewn', HEAD, 1, 93 * s, 38.5, 0.7, 1.3, 0.34, { sink: 0.06, round: true }); plate('Раковина уха', 'soot', HEAD, 1, 93 * s, 38.85, 0.3, 0.6, 0.06, { sink: -0.3 });
      plate('Висок', 'hewn', HEAD, 1, 62 * s, 39.2, 0.9, 1, 0.12, { sink: 0.04 });
    }
    rib('Верхняя губа', 'hewn', HEAD, 1, [-14, 38.0], [0, 38.06], 0.2, 0.3, 0.05); rib('Верхняя губа', 'hewn', HEAD, 1, [0, 38.06], [14, 38.0], 0.2, 0.3, 0.05);
    rib('Линия рта', 'soot', HEAD, 1, [-15, 37.93], [0, 37.94], 0.05, 0.26, 0.1); rib('Линия рта', 'soot', HEAD, 1, [0, 37.94], [15, 37.93], 0.05, 0.26, 0.1);
    rib('Нижняя губа', 'hewn', HEAD, 1, [-10, 37.74], [0, 37.72], 0.24, 0.34, 0.05); rib('Нижняя губа', 'hewn', HEAD, 1, [0, 37.72], [10, 37.74], 0.24, 0.34, 0.05);
    disc('Подбородок', 'hewn', HEAD, 1, 0, 37.2, 1.4, 0.8, 0.5, 0.14); plate('Лоб', 'hewn', HEAD, 1, 0, 39.85, 1.5, 0.5, 0.1, { sink: 0.03 });
    // Волосы короткими завитками, чёлка, лавровый венец с пробным листом в позолоте, на темени — завитки.
    for (let row = 0; row < 5; row++) for (let a = 58 + row * 3; a < 304; a += 9.5) { const y = 37.9 + row * 0.56 + J(0.05); if (y > (a > 112 && a < 248 ? 37.6 : 39.55)) disc('Завиток волос', 'hewn', HEAD, 1, a + J(2), y, 0.54, 0.5, 0.26, 0.08); }
    for (let a = -44; a <= 44; a += 9.5) plate('Прядь чёлки', 'hewn', HEAD, 1, a, 40.0 + Math.abs(a) * 0.004, 0.52, 0.56, 0.2, { sink: 0.04, roll: a * 0.4, round: true });
    for (let i = 0; i < 36; i++) { const a = 10 + i * 9.6; if (a > 350) break; for (const up of [0, 1]) plate(i === 3 && up ? 'Лист венца, проба позолоты' : 'Лист венца', i === 3 && up ? 'gold' : 'hewn', HEAD, 1, a + up * 4.8, 40.42 + up * 0.26, 0.72, 0.3, 0.28, { sink: 0.04, roll: (a < 180 ? -1 : 1) * (up ? 34 : 24) }); }
    for (let i = 0; i < 26; i++) { const a = R(0, 6.28), d = Math.sqrt(D.rnd()), q = prof(HEAD, 41.2); put('Завиток волос', 'hewn', q.cx + Math.cos(a) * d * q.wx * 0.42, 41.3 + (1 - d) * 0.28, q.cz + Math.sin(a) * d * q.wz * 0.42, 0.56, 0.24, 0.56, { round: true }); } }
  // Бронзовые скобы в швах курсов и следы шпунта по готовому камню.
  for (const [tab, side, y1, k, n] of [[LEG, -1, 5.6, 13, 46], [LEG, 1, 5.6, 13, 46], [TORSO, 1, 23.6, 8, 60], [ARM, -1, 22.6, 9, 26], [ARM, 1, 30.6, 3, 10]]) {
    for (let i = 0; i < n; i++) { const a = R(0, 360), y = y1 + Math.round(R(0, k)) * 1.2; chance(0.6) ? plate('Скоба в шве', 'bronze', tab, side, a, y - 0.03, 0.26, 0.06, 0.08, { sink: 0.03 }) : plate('След шпунта', 'soot', tab, side, a, y + R(0.2, 0.9), 0.06, 0.06, 0.04, { sink: 0.02 }); }
  }
  // Вход в пятке: плиту, что его прятала, отвалили к голени; борозды на постаменте, огарок у порога.
  { const q = prof(LEG, 4.4, -1), zb = q.cz + q.wz / 2;
    beam('Отваленная плита входа', 'hewn', [q.cx - 2.3, P, zb + 0.9], [q.cx - 1.7, P + 2.2, zb - 0.1], 0.2, 1.5); for (let i = 0; i < 4; i++) put('Борозда от плиты', 'soot', q.cx - 1.2 + J(0.1), P + 0.004, zb + 0.5 + i * 0.16, 1.4, 0.012, 0.03, { ry: J(8) });
    put('Огарок', 'bone', q.cx + 0.7, P, zb - 0.15, 0.05, 0.08, 0.05, { round: true }); put('Наплыв воска', 'bone', q.cx + 0.7, P, zb - 0.15, 0.16, 0.012, 0.14, { round: true });
    for (const s of [-1, 1]) beam('Косяк входа', 'hewn', [q.cx + s * 0.92, P, zb - 0.32], [q.cx + s * 0.92, P + 2.4, zb - 0.32], 0.26, 0.5);
    put('Перемычка входа', 'hewn', q.cx, P + 2.34, zb - 0.3, 2.3, 0.3, 0.5); }
  // Скол и пыль у постамента и на нём.
  for (const [x, z, r] of [[-8.6, -4, 0.6], [-8.6, 5.2, 0.5], [2, -6.6, 0.5], [6.4, -6.55, 0.55], [-5.6, 6.6, 0.5], [0.4, 6.55, 0.45]]) G.heap(x, z, r, 'hewn', 'Каменный скол', { h: 0.45, n: 16 });
  for (let i = 0; i < 80; i++) { const a = R(0, 6.28), d = R(6, 14), x = Math.cos(a) * d, z = Math.sin(a) * d * 0.85; if (level(x, z, 0)) put('Каменная пыль', 'plaster', x, 0, z, R(0.5, 1.4), 0.012, R(0.4, 1), { round: true, ry: R(0, 180) }); }
  for (let i = 0; i < 40; i++) { const x = R(-7.8, 7.8), z = R(-5.8, 5.8); if (level(x, z, P)) chance(0.5) ? put('Каменная пыль', 'plaster', x, P, z, R(0.4, 1), 0.012, R(0.3, 0.8), { round: true, ry: R(0, 180) }) : put('Каменный скол', 'hewn', x, P, z, R(0.06, 0.2), R(0.04, 0.1), R(0.05, 0.15), { ry: R(0, 180), roll: J(20) }); }

  // --- Готовая кисть на катках: пальцы, большой палец, запястье с гнёздами пиронов, стропы, волокуша; барабаны предплечья с номерами ---
  { const h = G.frame(HAND[0], 0, HAND[1], HAND[2]);
    for (let i = 0; i < 4; i++) { h('Палец кисти', 'hewn', -0.96 + i * 0.64, 0.72, -1.5, 0.58, 2, 0.6, { round: true, pitch: -90 }); h('Сустав пальца', 'hewn', -0.96 + i * 0.64, 0.98, -2.5, 0.62, 0.2, 0.4, { round: true }); h('Ноготь', 'hewn', -0.96 + i * 0.64, 1.0, -3.3, 0.36, 0.05, 0.4); }
    h('Большой палец кисти', 'hewn', 1.25, 0.6, -0.4, 0.66, 1.7, 0.66, { round: true, pitch: -90, ry: -38 }); h('Запястье', 'hewn', 0, 0.02, 2.1, 2.1, 1.1, 1.2, { round: true });
    for (const [dx, dy] of [[-0.5, 0.3], [0.5, 0.3], [-0.5, 0.8], [0.5, 0.8]]) h('Гнездо пирона', 'soot', dx, dy, 2.71, 0.16, 0.16, 0.02);
    for (const z of [-0.9, 0.9]) h('Строп на кисти', 'rope', 0, 0, z, 2.7, 1.34, 0.08); for (let i = 0; i < 4; i++) h('Каток', 'timber', 1.8, 0.13, -1.2 + i * 0.85, 0.26, 3.6, 0.26, { round: true, roll: 90 });
    h('Тяговый канат', 'rope', 0.2, 0.03, 3.6, 0.05, 0.05, 2.2, { ry: 10 }); for (let i = 0; i < 5; i++) h('Меловой номер', 'paper', -0.4 + i * 0.1, 1.302, 0.6, 0.02, 0.012, 0.22, { ry: J(8) }); }
  for (const y of [1.2, 2.4]) { put('Прокладка барабана', 'wood', DRUMS[0], y - 0.03, DRUMS[1], 0.2, 0.06, 2.3); for (let i = 0; i < 3 + y; i++) put('Меловой номер', 'paper', DRUMS[0] - 0.4 + i * 0.1, y + 0.002, DRUMS[1] - 0.4, 0.02, 0.012, 0.2, { ry: J(8) }); }
  for (const dy of [0.3, 1.5]) put('Обвязка барабана', 'rope', DRUMS[0], dy, DRUMS[1], 2.44, 0.07, 2.74, { round: true });
  // --- Каменоломня: блок с клиньями в расколе, тренога над блоком, катки, волокуша, меловые номера ---
  const sq = G.frame(8.4, 1.8, -9.4, 12);
  sq('Трещина раскола', 'soot', 0, 0.002, 0.05, 3, 0.012, 0.035); for (let i = 0; i < 7; i++) sq('Клин в расколе', 'iron', -1.2 + i * 0.4, 0, 0.05, 0.06, 0.12, 0.1, { roll: J(6) }); sq('Кувалда', 'iron', 0.9, 0, 0.6, 0.2, 0.12, 0.12, { ry: 30 }); sq('Рукоять кувалды', 'timber', 0.9, 0.04, 0.6, 0.04, 0.04, 0.9, { ry: 30 });
  for (const [x, z, h, ry, n] of [[15.4, -3, 3.6, 0, 4], [-7.6, -9.6, 2, 345, 5], [7.4, 11.6, 1.8, 20, 6], [-12.4, 9, 1.4, 10, 3], [1.6, 8.5, 2.2, 6, 7]]) { const q = G.frame(x, h, z, ry); for (let i = 0; i < n; i++) q('Меловой номер', 'paper', -0.3 + i * 0.09, 0.002, 0.2, 0.02, 0.012, 0.2, { ry: J(8) }); for (let i = 0; i < 5; i++) q('Гнездо клина', 'soot', -0.5 + i * 0.25, 0.002, -0.45, 0.1, 0.012, 0.05); }
  for (const [x, z] of [[5.9, 10.5], [8.9, 10.6], [7.4, 13.3]]) { beam('Нога треноги', 'timber', [x, 0, z], [7.4, 4.6, 11.6], 0.14); put('Подпятник', 'stone', x, 0, z, 0.4, 0.08, 0.4); } put('Блок треноги', 'iron', 7.32, 4.1, 11.6, 0.4, 0.16, 0.4, { round: true, roll: -90 }); D.chain(7.4, 4.1, 11.6, 2); put('Крюк', 'iron', 7.4, 1.94, 11.6, 0.08, 0.16, 0.06); put('Вязка треноги', 'rope', 7.4, 4.4, 11.6, 0.4, 0.24, 0.4, { round: true });
  for (let i = 0; i < 3; i++) put('Каток', 'timber', 9.6, 0.13, 13.4 + i * 0.32, 0.26, 2.4, 0.26, { round: true, pitch: 90, ry: 90 + J(4) });
  const wq = G.frame(15.75, 0, 0.5, 0);
  for (const s of [-1, 1]) wq('Полоз волокуши', 'timber', s * 0.4, 0, 0, 0.12, 0.14, 2.6); for (let i = 0; i < 4; i++) wq('Поперечина волокуши', 'wood', 0, 0.14, -0.9 + i * 0.6, 1, 0.05, 0.2); wq('Блок на волокуше', 'hewn', 0, 0.19, -0.2, 0.9, 0.6, 1.4, { ry: 4 }); wq('Тяговый канат', 'rope', 0.1, 0.05, 1.9, 0.05, 0.05, 1.4, { ry: 12 }); wq('Канат на блоке', 'rope', 0, 0.19, -0.2, 0.96, 0.63, 0.06);
  S.set('Бочки', -15.95, -2.5, 0.7, 0.7, 0.9);
  put('Станина точила', 'timber', -15.9, 0, 3.3, 0.3, 0.5, 0.7); put('Точильный круг', 'slab', -15.96, 0.55, 3.3, 0.62, 0.12, 0.62, { round: true, roll: -90 }); G.chalk(S.wall(-15, -4.4, 'W'), 1.5); G.chalk(S.wall(15, 7, 'E'), 1.5, -1);
  for (const [x, z, k] of [[-14, -9, 'W'], [14, 9.6, 'E'], [-9, 16, 'N'], [9.2, -16, 'S']]) on(S.wall(x, z, k, 3.2), (kk, p, u) => { tile('Кованая скоба', 'iron', kk, p, u, 3.3, 0.3, 0.3, 0.44, { sink: 0.02 }); const [cx, cz] = D.at(kk, p, u, 0.42); D.chain(cx, 3.3, cz, R(0.8, 1.8)); });
  for (let i = 0; i < 150; i++) { const x = R(-16.3, 16.3), z = R(-16.3, 16.3); if (level(x, z, 0)) put('Каменный скол', 'hewn', x, 0, z, R(0.05, 0.18), R(0.03, 0.09), R(0.05, 0.14), { ry: R(0, 180), roll: J(20) }); }

  // --- Мастерская Левия: стена набросков, гипсовая маска императора, глиняная модель кисти на поворотном круге, монеты-образцы; за перегородкой его угол ---
  on(S.wall(-4.2, 16.5, 'N'), (k, p, u) => { S.board([k, p, u], { y: 1.35, w: 2.2, h: 1, sheets: 8, name: 'Наброски кисти и лица' }); D.blot('Гипсовая маска императора', 'bone', k, p, u + 1.7, 1.8, 0.3, 0.4, 0.1, -99); });
  put('Глиняная модель кисти', 'clay', -5.8, 0.93, 16.15, 0.3, 0.12, 0.34); for (let i = 0; i < 4; i++) put('Палец модели', 'clay', -5.92 + i * 0.08, 0.99, 15.98, 0.06, 0.26, 0.06, { round: true, pitch: -90 }); put('Большой палец модели', 'clay', -5.62, 0.97, 16.1, 0.07, 0.2, 0.07, { round: true, pitch: -90, ry: -40 }); put('Поворотный круг', 'wood', -5.8, 0.9, 16.15, 0.5, 0.03, 0.5, { round: true });
  for (let i = 0; i < 5; i++) put('Монета с профилем', 'gold', -5 + i * 0.09, 0.9, 15.95, 0.06, 0.012, 0.06, { round: true }); put('Линза в оправе', 'glass', -4.6, 0.9, 16.3, 0.16, 0.02, 0.16, { round: true }); put('Кронциркуль', 'iron', -4.3, 0.9, 16.3, 0.02, 0.02, 0.32, { ry: 25 }); for (let i = 0; i < 4; i++) put('Стек', 'timber', -6.4 + i * 0.06, 0.9, 15.95, 0.02, 0.02, 0.2, { ry: J(15) });
  for (let i = 0; i < 11; i++) put('Скомканный лист', 'paper', -4.6 + J(0.5), 0, 12.6 + J(0.5), 0.12, 0.1, 0.12, { round: true, ry: R(0, 180) });
  S.set('Табурет', -5.2, 14.9, 0.4, 0.4, 0.45); S.rug(-4.4, 13.8, 1.6, 2.2, { m: 'clothBlue' }); put('Ведро с глиной', 'wood', -6.3, 0, 12.5, 0.34, 0.3, 0.34, { round: true }); put('Глина', 'clay', -6.3, 0.3, 12.5, 0.28, 0.06, 0.28, { round: true });
  S.pegs(S.wall(-0.6, 13, 'S'), { n: 2, w: 0.8 }); put('Сапоги', 'leather', -1.2, 0, 14, 0.26, 0.3, 0.28, { ry: 20 }); S.bottles(-1.4, 0, 16.3, 3, { spread: 0.12, m: 'clay' }); S.books(-0.2, 0.5, 16.35, 3, { spread: 0.1 });
  // Навес Левия: кровля на двух стойках к стене мастерской, пробная голова на камне — лицо, которое он потом высек наверху.
  for (let i = 0; i < 12; i++) put('Доска навеса', 'planks', 2.05, 2.75 - (i % 2) * 0.03, 12.95 + i * 0.32, 3.5, 0.05, 0.3, { roll: -8 + J(1) });
  beam('Прогон навеса', 'timber', [3.6, 2.68, 12.9], [3.6, 2.68, 16.7], 0.14); for (const z of [13.1, 16.5]) beam('Подкос навеса', 'timber', [3.6, 2.1, z], [3, 2.68, z], 0.08);
  put('Пробная голова', 'hewn', 2.2, 1, 14.8, 0.6, 0.75, 0.66, { round: true }); put('Шея пробы', 'hewn', 2.2, 1, 14.8, 0.36, 0.2, 0.36, { round: true }); put('Нос пробы', 'hewn', 2.2, 1.35, 14.44, 0.08, 0.18, 0.1); for (let i = 0; i < 5; i++) put('Лист венца пробы', 'hewn', 1.95 + i * 0.12, 1.65, 14.5, 0.1, 0.08, 0.06, { roll: (i % 2 ? 1 : -1) * 25 });
  for (let i = 0; i < 8; i++) put('Каменный скол', 'hewn', 2.2 + J(0.9), 0, 14.8 + J(0.9), R(0.05, 0.14), 0.05, R(0.05, 0.1), { ry: R(0, 180) }); G.lean(S.wall(1, 16.5, 'N'), 0, 'Отвес', 1.6, { m: 'timber' });
  // Артель каменщиков: общий стол, нары, зарубки дней, крюки с одеждой.
  D.tableSet(-12, 15.6, 0.8, 1.2, 0.8, { places: 3 }); S.pegs(S.wall(-13.6, 16.4, 'N'), { n: 4, w: 1.6 }); on(S.wall(-16, 14, 'W'), (k, p, u) => { D.tally(k, p, u, 1.5, 28); D.tally(k, p, u, 1.25, 16); }); put('Спальник', 'cloth', -13.2, 0.01, 13.4, 0.7, 0.08, 1.8, { ry: 80 }); S.set('Табурет', -11.4, 14.5, 0.4, 0.4, 0.45);
  // Контора десятника: книга нарядов, кошель артели, план лесов углём на стене.
  put('Книга нарядов', 'leather', -12.6, 0.8, -15.6, 0.3, 0.06, 0.4, { ry: 5 }); put('Чернильница', 'clay', -12.2, 0.8, -15.4, 0.08, 0.08, 0.08, { round: true }); put('Кошель артели', 'leather', -13, 0.8, -15.7, 0.2, 0.12, 0.16); S.set('Табурет', -12.6, -14.8, 0.4, 0.4, 0.45);
  on(S.wall(-12.4, -11.2, 'N'), (k, p, u) => { const pl = off(k, p); tile('План лесов углём', 'paper', k, pl, u, 1.2, 1.1, 0.9, 0.012, { sink: 0 }); for (let i = 0; i < 4; i++) { tile('Ярус на плане', 'soot', k, pl, u, 1.32 + i * 0.2, 0.9, 0.015, 0.012, { sink: -0.013 }); tile('Стойка на плане', 'soot', k, pl, u - 0.4 + i * 0.27, 1.25, 0.015, 0.8, 0.012, { sink: -0.013 }); } });
  G.coil(-15.8, 0, -15.2, 'rope', 0.6); put('Ящик клиньев', 'wood', -14.2, 0, -12, 0.5, 0.3, 0.4, { ry: 8 }); for (let i = 0; i < 6; i++) put('Клин', 'iron', -14.2 + J(0.15), 0.3, -12 + J(0.1), 0.06, 0.05, 0.14, { ry: R(0, 180) });
  // Навес тёсчиков: кровля к южной стене, банкер с начатым блоком, инструмент на стене, обрезки.
  for (let i = 0; i < 15; i++) put('Доска навеса', 'planks', -6.6 + i * 0.3, 2.78, -15.7, 0.28, 0.05, 2.5, { pitch: 8 + J(1) });
  beam('Прогон навеса', 'timber', [-6.6, 2.7, -14.6], [-2, 2.7, -14.6], 0.14); for (const x of [-6.4, -2.2]) beam('Подкос навеса', 'timber', [x, 2.1, -14.6], [x, 2.7, -15.2], 0.08);
  put('Начатый блок', 'hewn', -4.8, 0.9, -16.2, 0.9, 0.5, 0.6, { ry: 4 }); put('Начатая капитель', 'hewn', -3.9, 0.9, -16.2, 0.5, 0.4, 0.5, { round: true });
  on(S.wall(-4, -16.5, 'S'), (k, p, u) => G.rack([k, off(k, p), u], ['Кирка', 'Скарпель', 'Киянка', 'Шпунт', 'Отвес', 'Угольник'], 6, 1.8)); for (let i = 0; i < 20; i++) put('Каменный скол', 'hewn', -4.4 + J(1.8), 0, -15.2 + J(0.6), R(0.05, 0.16), R(0.03, 0.08), R(0.05, 0.12), { ry: R(0, 180) });
  // Стоянка жильщиков: полог на двух стойках к стене, костёр, мелом свои знаки.
  for (let i = 0; i < 6; i++) put('Полог', i % 2 ? 'cloth' : 'clothBlue', 14.2, 2.1 - i * 0.02, 13 + i * 0.6, 4.2, 0.03, 0.62, { pitch: -12 + J(2) });
  beam('Жердь полога', 'timber', [12.2, 2.2, 12.6], [16.2, 2.2, 12.6], 0.08); G.camp(14.2, 14.4, 0, 180); on(S.wall(14, 16.4, 'N'), (k, p, u) => { G.chalk([k, off(k, p), u], 1.5); D.tally(k, off(k, p), u + 0.6, 1.3, 5); });

  // --- Внутри статуи ---
  // Нога: канат подъёмника от таза до пятки с бадьёй, огарки на настилах.
  beam('Канат в ноге', 'rope', [-2.75, P + 0.6, 0.5], [-2.12, F1 + 2.2, 0.02], 0.04); beam('Перекладина каната', 'timber', [-3.3, F1 + 2.2, 0], [-0.4, F1 + 2.2, 0], 0.16);
  put('Бадья', 'wood', -2.75, P + 0.1, 0.5, 0.5, 0.5, 0.5, { round: true }); put('Обруч бадьи', 'iron', -2.75, P + 0.42, 0.5, 0.52, 0.04, 0.52, { round: true });
  for (const i of [4, 12, 20, 28, 38]) { const [x1, z1, x2, z2] = quadBox(i), x = x1 + (x2 - x1) * 0.3, z = z1 + (z2 - z1) * 0.7, y = P + i * HOP + 0.035; put('Огарок', 'bone', x, y, z, 0.05, R(0.06, 0.12), 0.05, { round: true }); put('Наплыв воска', 'bone', x, y, z, 0.16, 0.012, 0.14, { round: true }); }
  // Таз: тайник каменщика — припас, бухта каната, кувшин, мешки.
  G.coil(0.2, F1, 1.6, 'rope', 0.5); put('Кувшин', 'clay', 3.3, F1, 0.2, 0.24, 0.34, 0.24, { round: true }); for (const [x, z] of [[0.3, -1.7], [0.9, -1.9]]) put('Мешок', 'cloth', x, F1, z, 0.5, 0.36, 0.4, { round: true, ry: R(0, 90) });
  put('Ящик припаса', 'wood', 2.2, F1, 2, 0.8, 0.5, 0.5, { ry: 4 }); put('Ящик припаса', 'wood', 2.25, F1 + 0.5, 2, 0.7, 0.4, 0.45, { ry: -7 });
  // Пояс: лёжка — спальник, скатка, бутыли, свёрток с инструментом.
  put('Спальник', 'cloth', 1.9, F1B + 0.045, 0.7, 0.7, 0.08, 1.8, { ry: 82 }); put('Скатка', 'clothRed', 2.6, F1B + 0.125, 0.75, 0.24, 0.14, 0.5); S.bottles(0.7, F1B + 0.035, -1.2, 4, { spread: 0.15, m: 'clay' });
  put('Свёрток с инструментом', 'leather', 0.9, F1B + 0.035, 1.3, 0.5, 0.08, 0.2, { ry: 12 }); for (let i = 0; i < 3; i++) put('Скарпель', 'iron', 0.75 + i * 0.1, F1B + 0.115, 1.3, 0.025, 0.025, 0.24, { ry: 12 });
  // Грудь: вынутые из кладки блоки и лом, монеты у сундука, огарки.
  put('Вынутый блок', 'hewn', 0.4, F2, -0.1, 0.8, 0.4, 0.5, { ry: 8 }); put('Вынутый блок', 'hewn', 0.45, F2 + 0.4, -0.05, 0.8, 0.4, 0.5, { ry: -6 }); beam('Лом', 'iron', [1, F2, -0.2], [0.75, F2 + 1.1, 0.1], 0.035);
  for (let i = 0; i < 12; i++) { const x = R(2, 3.6), z = R(-1.8, 0); if (level(x, z, F2)) put('Монета', 'gold', x, F2, z, 0.06, 0.012, 0.06, { round: true }); }
  for (const [x, z] of [[3.4, 0.2], [1, 1.9], [2.2, -2]]) { put('Огарок', 'bone', x, F2, z, 0.05, R(0.06, 0.14), 0.05, { round: true }); put('Наплыв воска', 'bone', x, F2, z, 0.16, 0.012, 0.14, { round: true }); }
  // Голова: монеты на настиле за зрачками, огарки.
  for (let i = 0; i < 14; i++) { const x = R(-1, 1), z = R(-1.6, -0.75); put('Монета', 'gold', x, FH + 0.035, z, 0.06, 0.012, 0.06, { round: true }); }
  for (const [x, z] of [[-1, -0.8], [1, -1.2]]) { put('Огарок', 'bone', x, FH + 0.035, z, 0.05, R(0.06, 0.14), 0.05, { round: true }); put('Наплыв воска', 'bone', x, FH + 0.035, z, 0.16, 0.012, 0.14, { round: true }); }
};
