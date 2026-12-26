// Новая, по референсу пользователя (видео зала с пирамидой): кольцевой обход вокруг ступенчатой пирамиды, глыбы, рычаг открывает лаз в полу.
const TOP = 3, TIERS = 16, RISE = 0.25, TREAD = 0.45, H = TIERS * RISE, BASE = TOP + (TIERS - 1) * TREAD;
const VAULT = 13, RING = 6, DEEP = -6, LANE = 1.35;
const rnd = seed => () => (seed = (seed * 1664525 + 1013904223) >>> 0) / 4294967296;

exports.options = {};
exports.build = r => {
  r.desc('Посреди зала ступенчатая пирамида 19,5 × 19,5 м высотой 4 м: шестнадцать уступов по 0,25 м, по ним можно подняться с любой стороны. На каждой грани два наклонных ребра выделяют средний подъём шириной 2,2 м. Наверху площадка 6 × 6 м: парапет из блоков с востока и юга, в его углу главный сундук, по западным углам две жаровни. Вокруг пирамиды кольцевой обход шириной 7 м, все восемь проёмов выходят в него. Над пирамидой каменная сень: четыре столпа по её углам уступами сходятся к середине и несут кольцо из глыб на +8, над ним второе кольцо поуже и замковый камень на +11, с кромок висят каменные сосульки; до вершины от них не меньше 3 м. Обход ломают глыбы — кучи стоячих каменных столбов: у подножий столпов, на склонах пирамиды, гряда вдоль западной стены с глухим карманом за ней, наросты у всех четырёх стен, по куче посреди южной и восточной полос. Свод зала над обходом 6 м, над пирамидой уходит колодцем до 13 м. В юго-западном кармане на выступе стены рычаг: он сдвигает плиту в полу, под ней марш на −6 в большую камеру под пирамидой.');
  const hall = r.level(0, VAULT), deep = r.level(DEEP);
  hall.carve(-16.8, -16.8, 16.8, 16.8);

  // Пирамида: уступы-плиты, выше 0,25 перепадов нет. Рёбра — наклонные брусья (q), у подножия каждого тумба.
  r.mat('hewn', () => {
    for (let i = 0; i < TIERS; i++) { const half = BASE - i * TREAD; r.add('platform', 'Platform', [0, i * RISE, 0], [half * 2, RISE, half * 2]); }
    const run = 7.2, pitch = Math.atan2(H, run), mid = BASE + 0.36 - run / 2, sx = Math.sin(-pitch / 2), cx = Math.cos(pitch / 2);
    for (const yaw of [0, 90, 180, 270]) for (const s of [-1, 1]) {
      const a = yaw * Math.PI / 180, sy = Math.sin(a / 2), cy = Math.cos(a / 2);
      const at = d => [-d * Math.sin(a) + s * LANE * Math.cos(a), -d * Math.cos(a) - s * LANE * Math.sin(a)];
      r.add('prop', 'Ребро', [at(mid)[0], H / 2 - 0.2, at(mid)[1]], [0.5, 0.55, Math.hypot(run, H)], { q: [cy * sx, cx * sy, -sy * sx, cy * cx].map(v => Math.round(v * 1e5) / 1e5) });
      r.prop('Тумба', ...at(BASE + 0.45), 0.7, 0.7, 0.7, { ry: yaw });
    }
    // Вершина: парапет с востока и юга, в его углу ниша главного сундука.
    r.prop('Парапет', 2.6, 2.15, 0.8, 1.7, 1.1, { y: H }); r.prop('Парапет', 2.6, -2.15, 0.8, 1.7, 1.2, { y: H }); r.prop('Парапет', 1.65, -2.6, 1.1, 0.8, 1, { y: H });
  });
  r.chest('GoldenChest', 1.5, -1.5, { y: H, ry: 315 });
  r.chest('SmallOakChest', 1.7, 2.1, { y: H, ry: 270 });

  // Глыбы: куча стоячих столбов, к середине выше; core — сплошной ствол до высоты top.
  const shards = (x, z, seed, { n, spread, h, top }) => r.mat('rock', () => r.boulders(() => {
    const R = rnd(seed), fit = v => Math.max(-15.9, Math.min(15.9, v));
    if (top) r.block(x, z, 2.2 + R() * 0.6, 1.8 + R() * 0.6, { h: top, ry: Math.round(R() * 5) * 15 });
    for (let i = 0; i < n; i++) {
      const a = (i + R() * 0.7) / n * 2 * Math.PI, d = spread * (0.35 + 0.65 * R()), w = 0.7 + R() * 0.7;
      r.block(fit(x + Math.cos(a) * d), fit(z + Math.sin(a) * d), w, 0.7 + R() * 0.6, { h: Math.round(h * (1.15 - 0.6 * d / spread) * (0.8 + 0.4 * R()) * 10) / 10, ry: Math.round(R() * 11) * 15 });
    }
  }));
  // Столпы по углам пирамиды: три яруса камня, каждый выше шире и ближе к середине, сходятся под сень; у подножия глыбы.
  const pillar = (sx, sz, seed, n) => {
    const R = rnd(seed), at = d => [sx * (8.8 - d) + (R() - 0.5) * 0.4, sz * (8.8 - d) + (R() - 0.5) * 0.4].map(v => Math.round(v * 10) / 10);
    r.mat('rock', () => r.boulders(() => [[0, 2.6, 0, 4.6], [0.8, 3, 4.6, 2.4], [1.8, 3.6, 7, 1.4]].forEach(([d, w, y, h]) => r.block(...at(d), w + Math.round(R() * 4) / 10, w - 0.3 + Math.round(R() * 4) / 10, { y, h, ry: Math.round(R() * 4) * 10 }))));
    shards(sx * 9.5, sz * 9.5, seed + 40, { n, spread: 2.2, h: 4.2 });
  };
  pillar(-1, 1, 11, 9); pillar(1, 1, 12, 8); pillar(-1, -1, 13, 7); pillar(1, -1, 14, 6);
  // Сень над пирамидой, как в референсе: столпы несут каменное кольцо, над ним второе, уже, и замковый камень; с кромок висят сосульки.
  r.mat('rock', () => r.boulders(() => {
    const R = rnd(7);
    const course = (half, depth, y, h, hang) => {
      for (const yaw of [0, 90, 180, 270]) {
        const a = yaw * Math.PI / 180, n = Math.max(2, Math.round(2 * half / 3.4)), w = 2 * half / n;
        const put = (t, d) => [t * Math.cos(a) + d * Math.sin(a), -t * Math.sin(a) + d * Math.cos(a)].map(v => Math.round(v * 10) / 10);
        for (let i = 0; i < n; i++) {
          const t = -half + (i + 0.5) * w, lift = Math.round(R() * 6) / 10;
          r.block(...put(t, half - depth / 2), w + 0.5, depth + Math.round(R() * 5) / 10, { y: y + lift, h, ry: yaw + Math.round(R() * 2 - 1) * 5 });
          for (let k = 0; k < hang; k++) {
            const len = Math.round((0.6 + R() * 2) * 10) / 10;
            r.block(...put(t + (R() - 0.5) * w, half - (R() < 0.5 ? 0.4 : depth - 0.4)), 0.5 + Math.round(R() * 6) / 10, 0.5 + Math.round(R() * 5) / 10, { y: y + lift - len, h: len + 0.2, ry: Math.round(R() * 5) * 15 });
          }
        }
      }
    };
    course(8.6, 3.4, 8, 1.8, 2);
    course(5.6, 3, 9.6, 1.6, 1);
    r.block(0, 0, 6, 6, { y: 10.9, h: 1.3, ry: 15 });
  }));
  // На склонах: у северной грани справа от подъёма и у вершины с юго-запада.
  shards(5.6, 7.4, 15, { n: 6, spread: 1.3, h: 4.6 });
  shards(-4.7, -5.3, 16, { n: 5, spread: 1.1, h: 6.4 });
  // Гряда вдоль западной стены: за ней глухой карман с входом с юга, перед ней дорога у пирамиды.
  shards(-13.4, -2.2, 17, { n: 5, spread: 0.9, h: 3.4 });
  shards(-13.4, 0.8, 18, { n: 6, spread: 0.9, h: 4.6 });
  shards(-13.4, 3.8, 19, { n: 5, spread: 0.9, h: 3.2 });
  shards(-15.4, 5, 23, { n: 5, spread: 0.9, h: 3.8 });
  // У стен и в полосах обхода.
  shards(3.2, 15.5, 20, { n: 7, spread: 1.3, h: 3.8 });
  shards(4.4, -13.2, 21, { n: 7, spread: 1.1, h: 4.2 });
  shards(13.5, 4.6, 22, { n: 6, spread: 1.1, h: 3.2 });
  shards(15.8, 11.9, 24, { n: 5, spread: 1, h: 4.4 });
  shards(-3.4, -15.8, 25, { n: 6, spread: 1.1, h: 3.6 });
  shards(-15.8, 11.7, 26, { n: 5, spread: 1, h: 4 });
  r.mat('rock', () => {
    // Северо-восточный угол срезан скалой, выступ с рычагом у западной стены.
    r.boulders(() => { r.block(15.5, 15.5, 2.6, 2.6, { h: RING }); r.block(14.3, 14.3, 5, 2.4, { ry: 45, h: RING }); });
    // Не глыба: на его плоскости висит рычаг.
    r.block(-16.1, -10.9, 1.4, 1.4, { h: RING });
    // Свод зала: над обходом 6 м, над пирамидой колодец до 13 м, в нём стоит сень.
    const ceil = (x1, z1, x2, z2, y) => r.add('ceiling', 'Ceiling', [(x1 + x2) / 2, y, (z1 + z2) / 2], [x2 - x1, VAULT - y, z2 - z1]);
    ceil(-16.8, 12, 16.8, 16.8, RING); ceil(-16.8, -16.8, 16.8, -12, RING); ceil(-16.8, -12, -12, 12, RING); ceil(12, -12, 16.8, 12, RING);
  });

  // Лаз: плита в полу юго-западного кармана уходит на юг в толщу пола, под ней марш в камеру под пирамидой.
  hall.hole(-15.2, -14.6, -10.1, -12.6);
  deep.carve(-15.2, -14.6, -7.8, -12.6).carve(-7.8, -14.6, -4.6, -9).carve(-9, -9, 9, 9);
  r.stairs(-11.5, -13.6, 2, 7.4, -DEEP, 270, DEEP);
  r.secretDoor(-12.65, -0.55, -13.6, 5.1, 0.5, 2, [0, 0, -2.1]);
  r.lever(-16.1, 0, -11.7, 180);
  r.chest('Barrel', -14.9, -11.6);
  for (const x of [-4.5, 4.5]) for (const z of [-4.5, 4.5]) r.column(x, z, { y: DEEP, h: -DEEP - 0.6, round: true });
  r.chest('LargeOakChest', 0, 6.8, { y: DEEP, ry: 180 });

  // Обход: сундуки в карманах и нишах, настенные факелы.
  r.chest('LargeOakChest', -16.1, -15.8, { ry: 90 }); r.chest('SmallOakChest', -12, -15.9);
  r.chest('Coffin', -15.6, 3.2, { ry: 180 });
  r.chest('LargeOakChest', -15.7, 15.7, { ry: 135 });
  r.chest('SmallOakChest', -1.4, 16, { ry: 180 });
  r.chest('Barrel', 16.1, 0.4); r.chest('LargeOakChest', 16.1, -4.4, { ry: 270 });
  r.chest('SmallOakChest', 15.8, -15.8, { ry: 315 });
  // Свет. Ориентир комнаты — вершина: две жаровни снизу освещают сень. Обход: по факелу у каждой пары проёмов, свечи на тумбах отмечают
  // четыре подъёма. Тёмными остаются середина склонов, северо-западный угол за глыбами и карман с черепом (его факел можно погасить).
  const soft = { i: 4.5, r: 10 };
  r.steady(() => {
    r.brazier(-2.4, 2.4, H); r.brazier(-2.4, -2.4, H); r.brazier(0, 0, DEEP);
    r.torch(-16.8, -13.6, 90); r.torch(-13.6, 16.8, 180); r.torch(6, 16.8, 180, 0, soft); r.torch(16.8, 6.2, 270, 0, soft); r.torch(16.8, -13.8, 270); r.torch(6.4, -16.8, 0); r.torch(-6.4, -16.8, 0, 0, soft);
    const foot = BASE + 0.45;
    for (const s of [-1, 1]) { r.candle(s * LANE, -foot, 0.7); r.candle(s * LANE, foot, 0.7); r.candle(-foot, s * LANE, 0.7); r.candle(foot, s * LANE, 0.7); }
    r.torch(-4.6, -11.8, 270, DEEP, { i: 6, r: 10 }); r.candle(-1.3, 7, DEEP);
  });
  r.switched(() => { r.torch(-0.6, 16.8, 180); r.torch(16.8, -2.4, 270); r.torch(-16.8, 0.6, 90); r.torch(-16.8, -6.4, 90); r.torch(9, 3, 270, DEEP); });
  // Мобы: на вершине у главного сундука щитоносец. Обход держат три мечника (север, восток, запад — у каждой полосы свой), арбалетчик
  // в юго-восточном углу простреливает южную и восточную полосы, в глухом кармане за западной грядой череп. В камере под пирамидой маг и череп.
  r.monster('Warrior', -0.6, 0, { y: H, ry: 270 });
  r.monster('Sword', -0.4, 13.2, { ry: 0 }); r.monster('Sword', 13.6, -2, { ry: 270 }); r.monster('Sword', -11.4, 5.4, { ry: 180 });
  r.monster('Crossbow', 14.2, -13.8, { ry: 315 }); r.monster('Skull', -15.7, -1, { ry: 180 });
  r.monster('Mage', 0, 4.6, { y: DEEP, ry: 180 }); r.monster('Skull', 6.4, -6.4, { y: DEEP, ry: 315 });
  r.start(8.4, -14.4, 0);
};
