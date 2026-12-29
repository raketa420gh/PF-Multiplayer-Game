// Макет утверждён (2026-12-29); код повторяет его раскладку. Правка: болванки окружения заменены готовыми моделями — поле model у колонн
// (Unity ставит префаб вместо блока), завалы из универсального камня (boulders).
exports.options = {};
exports.build = r => {
  const g = r.level(0), C = 1.2;
  g.carve(-16.8, -16.8, 16.8, 16.8);
  const pillar = (x, z, h = 6) => r.model(h === 6 ? 'PillarWhole' : h > 2.5 ? 'PillarStumpHigh' : h > 1.8 ? 'PillarStumpMid' : 'PillarStumpLow', () => r.column(x, z, { s: C, h }));
  // Упавший ствол: лежит вдоль своей z.
  const fallen = (x, z, ry, len) => r.model(len > 4 ? 'PillarFallenLong' : len > 3.2 ? 'PillarFallenTop' : 'PillarFallenShaft', () => r.add('column', 'Wall Column', [x, 0, z], [C, C, len], { ry }));
  // Завал выше глаз: две глыбы в основании, одна сверху, осколок сбоку; w × d — габарит, ry — поворот.
  const heap = (x, z, w, d, ry) => {
    const a = ry * Math.PI / 180, at = (u, v) => [x + u * Math.cos(a) + v * Math.sin(a), z - u * Math.sin(a) + v * Math.cos(a)];
    const rock = (u, v, sw, sd, y, h, turn) => { const [px, pz] = at(u, v); r.block(px, pz, sw, sd, { y, h, ry: Math.round((ry + turn + 360) % 360) }); };
    r.boulders(() => {
      rock(-w * 0.21, 0.05, w * 0.58, d * 0.95, 0, 1.75, 0);
      rock(w * 0.25, -0.08, w * 0.5, d * 0.82, 0, 1.5, 9);
      rock(-w * 0.02, 0, w * 0.62, d * 0.66, 1.35, 1.05, -14);
    });
  };
  const shard = (x, z, w, d, h, ry) => r.boulders(() => r.block(x, z, w, d, { h, ry }));

  const N = [-10.5, -6.3, -2.1, 2.1, 6.3, 10.5], broken = { '-10.5,6.3': 2.2, '-10.5,10.5': 1.4, '-6.3,10.5': 3 };
  for (const x of N) for (const z of N) if (Math.abs(x) > 3 || Math.abs(z) > 3) pillar(x, z, broken[`${x},${z}`] || 6);
  for (const s of [-1, 1]) for (const o of [-2.1, 2.1]) { pillar(s * 14.7, o); pillar(o, s * 14.7); }
  for (const s of [-1, 1]) { r.add('column', 'Wall Column', [0, 0, s * 16.1], [1.2, 6, 1.4]); r.add('column', 'Wall Column', [s * 16.1, 0, 0], [1.4, 6, 1.2]); }

  // Закуток на северо-западе.
  fallen(-10.7, 13.85, 3, 4.9); fallen(-13.1, 10.7, 92, 3.5);
  heap(-11.1, 11.1, 2.6, 2.6, 30); shard(-8.3, 12.2, 1.5, 1.1, 1.1, 65); shard(-12.4, 8.2, 1.3, 1.5, 1, 20);
  heap(-10.7, 14.9, 1.7, 3.2, 3);
  r.prop('Саркофаг', -13.1, 13.3, 1.1, 2.3, 1, { ry: 45 });
  r.chest('LargeOakChest', -15, 15, { ry: 135 });
  // Четыре завала вокруг жаровни.
  heap(2.3, 4.2, 3, 2.7, 18); fallen(0.5, 3.6, 78, 3.4); shard(4.3, 5, 1.3, 1.4, 1.1, 40);
  heap(-4.3, 2.2, 3, 2.7, 104); fallen(-3.5, 0.6, 172, 3.4); shard(-5, 4.4, 1.3, 1.4, 1.1, 131);
  heap(2.1, -4.3, 3, 2.7, 348); fallen(0.6, -3.5, 104, 3.4); shard(4.5, -4.9, 1.3, 1.4, 1.1, 320);
  heap(-4.2, -2.3, 3, 2.7, 76); fallen(-3.4, -0.5, 355, 3.4); shard(-5, -4.3, 1.3, 1.4, 1.1, 232);
  // Завалы между рядами и в углах.
  heap(8.4, 0, 3.6, 2.4, 8); fallen(8.7, 1.4, 72, 3); heap(-8.4, 0.2, 3.6, 2.4, 348); fallen(-8.1, 1.6, 52, 3);
  heap(-0.2, 8.4, 3.6, 2.4, 97); fallen(1.2, 8.7, 161, 3); heap(0.2, -8.4, 3.6, 2.4, 84); fallen(1.6, -8.1, 148, 3);
  heap(12.4, 12.4, 3.6, 2.4, 315); heap(12.4, -12.4, 3.6, 2.4, 45); heap(-12.4, -12.4, 3.6, 2.4, 315);
  r.chest('Barrel', 15.2, -15.2); r.chest('Crate', 13.8, -15.4, { ry: 20 });

  // Свет: жаровня в середине — ориентир, факелы на стенах у проёмов и на колоннах боковых рядов; тёмными остаются углы и проходы за завалами.
  const soft = { i: 4.5, r: 10 };
  r.steady(() => {
    r.brazier(0, 0); r.candle(-14.6, 13.2);
    r.torch(-5.6, 16.8, 180, 0, soft); r.torch(11, 16.8, 180); r.torch(-11, -16.8, 0); r.torch(5.6, -16.8, 0, 0, soft);
    r.torch(-16.8, 5.6, 90, 0, soft); r.torch(-16.8, -11, 90, 0, soft); r.torch(16.8, 5.6, 270, 0, soft); r.torch(16.8, -5.6, 270, 0, soft);
    // На внутренних столбах, лицом в проходы между рядами.
    r.torch(-6.3, -9.92, 0); r.torch(6.3, 9.92, 180); r.torch(9.92, -6.3, 270); r.torch(-9.92, 2.1, 90); r.torch(2.1, 9.92, 180); r.torch(-2.1, -9.92, 0); r.torch(11.08, 6.3, 90, 0, soft); r.torch(-11.08, -6.3, 270, 0, soft);
  });
  r.switched(() => { r.torch(6.3, 5.72, 180); r.torch(-6.3, -5.72, 0); r.torch(5.72, -6.3, 270); r.torch(-10.5, -1.52, 0); });
  r.monster('Archer', 8.4, 8.4, { ry: 225 }); r.monster('Sword', -8.4, -8.4, { ry: 45 }); r.monster('Warrior', -8.4, 8.4, { ry: 135 });
  r.start(0, -12);
};
