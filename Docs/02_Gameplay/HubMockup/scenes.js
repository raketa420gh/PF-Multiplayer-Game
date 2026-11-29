// Сцены хаба поверх блокаута: у каждого дома вещи его дела и след жизни (правило атласа «ни одной пустой комнаты»).
// Всё — детали (не твёрдые): крупное стоит у стены, в углу или на пропе, проходы к прилавкам и дверям свободны. Координаты — рамки fr домов (u, v) и план (x, z).
// Вызывается из look.js с его инструментами (d) после проходов по геометрии. Истину об оссарите вещи не проговаривают (Lore.md).
window.HubScenes = d => {
  const { inFrame, faceOf, put, R, J, chance, pick, beam, W: DW } = d;
  /// дом в рамке Fr размером W × Dp на высоте y: L.put(m, u, y, v, …) и L.w(u, v, y) — в рамке; L.kit(имя, u, v, w, d, h, ry); стены L.wall(e) изнутри и L.out(e) снаружи
  /// (e: 0 — v = 0, 1 — u = W, 2 — v = Dp, 3 — u = 0); f.tile(m, s, y, w, h, d, o) — плитка на стене, s — u или v рамки вдоль этой стены
  const room = (Fr, Wd, Dp, y = 0, th = .36) => {
    const L = inFrame(Fr, y), A = [[0, 0], [Wd, 0], [Wd, Dp], [0, Dp]], NI = [[0, 1], [-1, 0], [0, -1], [1, 0]];
    const face = (e, k) => { const n = NI[e].map(v => v * k), a = A[e], b = A[(e + 1) % 4], ins = th / 2, o = Fr.p(0, 0), q = Fr.p(n[0], n[1]);
      const f = faceOf(Fr.p(a[0] + n[0] * ins, a[1] + n[1] * ins), Fr.p(b[0] + n[0] * ins, b[1] + n[1] * ins), [q[0] - o[0], q[1] - o[1]], y);
      f.at = s => { const p = e % 2 ? Fr.p(a[0] + n[0] * ins, s) : Fr.p(s, a[1] + n[1] * ins); return (p[0] - f.F.O[0]) * f.U[0] + (p[1] - f.F.O[1]) * f.U[1]; };
      f.tile = (m, s, yy, w, h, dd, o = {}) => f.D.tile('', m, 'N', 0, f.at(s), yy, w, h, dd, o);
      return f; };
    L.wall = e => face(e, 1); L.out = e => face(e, -1);
    L.kit = (name, u, v, w, dd, h, ry = 0, yy = 0) => L.D.kit[name](u, yy, -v, w, dd, h, ry);
    L.w = (u, v, yy = 0) => L.at(u, v, yy);
    return L; };
  /// стена по ребру a–b плана изнутри многоугольника poly (толщина th)
  const edgeIn = (a, b, poly, th = .36) => { const L = Math.hypot(b[0] - a[0], b[1] - a[1]); let n = [-(b[1] - a[1]) / L, (b[0] - a[0]) / L]; const m = [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2];
    if (!inPoly(m[0] + n[0], m[1] + n[1], poly)) n = n.map(v => -v); return faceOf([a[0] + n[0] * th / 2, a[1] + n[1] * th / 2], [b[0] + n[0] * th / 2, b[1] + n[1] * th / 2], n, 0); };
  const Y = (p, y) => [p[0], y, p[2]];
  const at = (m, p, y, ...r) => put(m, p[0], y, p[2], ...r);
  // мелочь в мировых координатах
  const candle = (x, y, z, h = R(.08, .25)) => { put('wax', x, y, z, .045, h, .045, { round: true }); put('ember', x, y + h, z, .018, .045, .018, { round: true }); if (chance(.5)) put('wax', x + J(.03), y, z + J(.03), R(.07, .12), .012, R(.07, .12), { round: true }); };
  const candles = (x, y, z, n, s = .25) => { for (let i = 0; i < n; i++) candle(x + J(s), y, z + J(s)); };
  /// книга: раскрытая — переплёт и два листа; ry — курс Unity (рамка дома: ry = угол рамки)
  const book = (x, y, z, ry, open) => { const c = Math.cos(ry * Math.PI / 180), s = Math.sin(ry * Math.PI / 180);
    if (!open) return put(pick(['leather', 'clothRed', 'clothBlue']), x, y, z, .2, .06, .27, { ry: ry + J(10) });
    put('leather', x, y, z, .42, .025, .3, { ry }); for (const k of [-1, 1]) put('paper', x + c * k * .1, y + .025, z + s * k * .1, .19, .02, .27, { ry, roll: k * 3 }); };
  /// стог: комья соломы кучей, к середине выше, сверху торчат пучки
  const hay = (L, u, v, r, h) => { for (let i = 0, n = Math.round(r * r * 22); i < n; i++) { const a = R(0, 6.28), t = Math.sqrt(chance(.5) ? R(0, 1) : R(0, .4)), p = L.w(u + Math.cos(a) * r * t, v + Math.sin(a) * r * t);
    at('straw', p, (1 - t * t) * h * R(.5, .9) - .1, R(.25, .55), R(.15, .3), R(.25, .5), { ry: R(0, 180), pitch: J(25), roll: J(25) }); }
    for (let i = 0; i < r * 30; i++) { const a = R(0, 6.28), t = R(0, 1.1), p = L.w(u + Math.cos(a) * r * t, v + Math.sin(a) * r * t); at('straw', p, Math.max(0, (1 - t * t) * h * .75), .012, R(.15, .3), .012, { ry: R(0, 180), pitch: J(50), roll: J(50) }); } };
  const sackAt = (p, y = 0, m = 'cloth') => put(m, p[0], y, p[2], R(.42, .55), R(.32, .45), R(.55, .7), { round: true, ry: R(0, 180), roll: J(8) });
  const bucket = (p, water) => { const [x, y, z] = p; put('wood', x, y, z, .3, .3, .3, { round: true }); put('iron', x, y + .06, z, .32, .03, .32, { round: true }); put('iron', x, y + .22, z, .32, .03, .32, { round: true }); if (water) put('wet', x, y + .26, z, .26, .01, .26, { round: true }); };
  const rope = (p, y = p[1]) => { for (let i = 0; i < 5; i++) put('rope', p[0], y + i * .045, p[2], .5 - i * .03, .045, .5 - i * .03, { round: true }); };
  const lantern = (p, y) => { at('iron', p, y, .2, .04, .2); at('glass', p, y + .04, .16, .2, .16); at('ember', p, y + .07, .06, .1, .06, { round: true }); at('iron', p, y + .24, .22, .05, .22, { round: true }); };
  /// вывеска на кронштейне: рука из стены на высоте y, доска поперёк стены на двух цепях, знак на обеих сторонах доски
  const sign = (f, s, y, sym) => { const u = f.at(s), T = (m, du, yy, w, h, out, dd = .02, o = {}) => f.D.tile('', m, 'N', 0, u + du, yy, w, h, dd, { sink: -(out - dd / 2), ...o });
    T('iron', 0, y, .05, .05, .5, 1); T('iron', 0, y - .42, .04, .04, .42, .5, { pitch: 40 });
    for (const o of [.25, .75]) T('iron', 0, y - .24, .015, .24, o, .015);
    T('wood', 0, y - .86, .06, .62, .2, .62); for (const k of [-1, 1]) sym((m, dy, h, out, dd) => T(m, k * .036, y - .55 + dy, .012, h, out, dd)); };
  const scalesSym = E => { E('brass', .14, .025, .2, .44); E('brass', -.12, .27, .48, .025); for (const o of [.3, .66]) E('brass', -.1, .03, o - .06, .12); };
  const hammerSym = E => { E('iron', -.16, .3, .5, .035); E('iron', .12, .1, .38, .2); };

  // ---------- C4 каптёрка: книга выдачи, стопки рубах, жетоны, доска номеров, тюки, метла, дрова у фасада ----------
  { const L = room(FQ, 7.5, 6), ry = 78;
    book(...L.w(2.3, .58).map((v, i) => i === 1 ? 1.03 : v), ry, true); at('soot', L.w(2.85, .45), 1.03, .06, .07, .06, { round: true }); beam('paper', Y(L.w(2.85, .45), 1.1), Y(L.w(2.95, .5), 1.32), .008);
    for (let i = 0; i < 4; i++) at(pick(['cloth', 'cloth', 'clothBlue']), L.w(1.6 + J(.02), .6 + J(.02)), 1.03 + i * .07, .42, .07, .32, { ry: ry + J(6) });
    for (let i = 0; i < 9; i++) at('brass', L.w(3 + J(.12), .5 + J(.12)), 1.03, .035, .006, .035, { round: true });
    const w3 = L.wall(3); w3.tile('wood', 4.6, 1.2, 1.1, .8, .04); for (let r = 0; r < 4; r++) for (let k = 0; k < 6; k++) if (chance(.85)) w3.tile('brass', 4.15 + k * .17, 1.3 + r * .17, .07, .1, .01, { sink: -.04 });
    const w1 = L.wall(1); w1.D.shelf('N', 0, w1.at(1.5), { y: 1.55, w: 1.2, items: 4 });
    L.kit('Мешки', 4.6, 4.6, 1.1, .8, .7); rope(L.w(5.6, 4.9));
    beam('wood', L.w(7, .35), L.w(7.12, .45, 1.45), .04); for (let i = 0; i < 9; i++) at('straw', L.w(6.98 + J(.05), .33 + J(.05)), 0, .015, .3, .015, { pitch: J(14), roll: J(14) });
    L.kit('Поленница', 4.2, -.52, 1.6, .5, 1.05, 0); L.kit('Бочки', -.6, 4.4, .7, 1.3, .9, 0);
    sign(L.out(0), 4.95, 3.1, scalesSym); }

  // ---------- C2 кузня: уголь и окалина у горна, фартук, подковы на верстаке, клещи на стене, мешки угля ----------
  { const L = room(FC, 8, 6.5);
    for (let i = 0; i < 80; i++) at(chance(.6) ? 'soot' : 'iron', L.w(R(2.6, 6.4), R(3.6, 4.7)), .01, R(.03, .08), R(.015, .03), R(.03, .07), { ry: R(0, 180) });
    bucket(L.w(2.4, 3.2), true); L.kit('Мешки', 7.4, 4.55, .9, .6, .6); for (let i = 0; i < 3; i++) at('soot', L.w(7.4 + J(.3), 4.5 + J(.2)), .55, .3, .05, .2, { ry: R(0, 180), round: true });
    const w3 = L.wall(3); w3.tile('timber', 5.7, 1.75, .3, .05, .12); w3.tile('leather', 5.7, .95, .55, .8, .02, { sink: -.08, roll: J(2) }); w3.tile('leather', 6.1, 1.35, .18, .26, .03, { sink: -.06 });
    for (let i = 0; i < 6; i++) at('iron', L.w(R(.45, .95), R(2.8, 4.6)), .86, .13, .02, .11, { ry: R(0, 180) });
    for (let i = 0; i < 5; i++) at('iron', L.w(.7 + J(.2), 3.6 + J(.3)), .86, .05, .012, .12, { ry: R(0, 180) });
    const w2 = L.wall(2); for (let i = 0; i < 5; i++) w2.tile('iron', 2.2 + i * .3, 1.35 + (i % 2) * .1, .05, .55, .03, { sink: -.03, roll: J(4) });
    sign(L.out(3), 1, 3.0, hammerSym); }

  // ---------- C3 конюшни: сено, вилы, попона на перегородке, вёдра, сбруя на стене, инструмент бронника, фонарь ----------
  { const L = room(FS, 16.9, 6.5);
    hay(L, 1.6, 4.5, 1.2, 1.1); hay(L, 4.2, -1.3, .6, .7); hay(L, 15.2, 2.2, .5, .5);
    beam('timber', L.w(3.2, 1.2), L.w(3.25, 1.4, 1.7), .04); [-.07, 0, .07].forEach(k => beam('iron', L.w(3.25 + k, 1.4, 1.7), L.w(3.25 + k, 1.45, 2.05), .015));
    L.put('clothRed', 3.38, 1.5, 2.6, .16, .02, 1.5); for (const s of [-.07, .07]) L.put('clothRed', 3.38 + s, .95, 2.6, .02, .56, 1.5); bucket(L.w(2.6, 1.6)); bucket(L.w(6.2, 1.1), true);
    const w2 = L.wall(2); for (const s of [7.2, 7.9, 8.6, 9.3]) { w2.tile('timber', s, 1.75, .06, .06, .2); w2.tile('leather', s, 1.1, .05, .62, .025, { sink: -.12, roll: J(4) }); w2.tile('leather', s + .08, 1.2, .05, .5, .025, { sink: -.14, roll: J(6) }); }
    for (let i = 0; i < 6; i++) w2.tile('iron', 11 + i * .35, 1.5 + (i % 2) * .12, .05, R(.22, .32), .025, { sink: -.03, roll: J(5) });
    L.put('leather', 12.1, .86, 5.3, .5, .02, .35, { ry: 20 }); L.put('iron', 11.3, .86, 5.4, .2, .04, .1);
    { const p = L.w(14.8, 3.2); beam('rope', Y(p, 3.6), Y(p, 2.62), .015); lantern(p, 2.35); }
    bucket(L.w(.6, -1.7), true); }

  // ---------- C1 весовая контора: раскрытая книга и бумаги на конторке, полки книг, гири, лоток проб, мел у грузового окна, мешки ----------
  { const L = room(FK, 6.7, 7.4), ry = T1.h;
    book(...L.w(3.4, .85).map((v, i) => i === 1 ? .86 : v), ry, true); at('soot', L.w(3.95, .7), .86, .06, .07, .06, { round: true });
    for (let i = 0; i < 5; i++) at('paper', L.w(2.9 + i * .05, .75), .86 + i * .004, .21, .004, .3, { ry: ry + J(12) });
    const w2 = L.wall(2); [3, 3.9, 4.8].forEach(s => { w2.tile('wood', s, 1.55, .85, .035, .26); w2.tile('timber', s, 1.48, .8, .07, .04); });
    for (const s of [2.65, 3.55, 4.45]) for (let i = 0; i < 9; i++) { if (chance(.12)) continue; at(pick(['leather', 'clothRed', 'leather', 'clothBlue']), L.w(s + i * .075, 7.1), 1.59, .06, R(.22, .3), .2, { ry, roll: chance(.1) ? 12 : 0 }); }
    [[.34, .3], [.26, .24], [.2, .18], [.14, .13]].forEach(([r, h], i) => at(i % 2 ? 'iron' : 'brass', L.w(5.7, 6.7), [0, .3, .54, .72][i], r, h, r, { round: true }));
    L.kit('Стол', 5.2, 4.6, .9, .6, .8, 0); { const t = L.w(5.2, 4.6); for (let i = 0; i < 7; i++) put(pick(['lead', 'rock', 'iron']), t[0] + J(.3), .8, t[2] + J(.2), R(.08, .16), R(.06, .12), R(.08, .14), { ry: R(0, 180), pitch: J(20) }); }
    const o0 = L.out(0); for (let i = 0; i < 17; i++) o0.tile('bone', 4.9 + i * .055 + Math.floor(i / 5) * .05, 1.3, .015, .16, .008, { sink: -.002, roll: i % 5 === 4 ? 60 : J(4) });
    for (let i = 0; i < 3; i++) sackAt(L.w(5.3 + i * .5, -.6));
    sign(L.out(3), 1.2, 3.0, scalesSym); }

  // ---------- F келья: одеяло, сапоги у койки, одежда на колышках, ужин на столе, дрова и котелок у очага ----------
  { const L = room(FF, 7.2, 5.7), ry = -12;
    L.put('clothBlue', 1.65, .5, 4.75, .9, .06, 1.1, { ry: 3 });
    for (const s of [-.08, .08]) at('leather', L.w(2.45 + s, 3.85), 0, .1, .3, .22, { ry: ry + 90 + J(8) });
    const w2 = L.wall(2); [3.2, 3.6, 4.0].forEach((s, i) => { w2.tile('timber', s, 1.8, .05, .05, .16); w2.tile(pick(['cloth', 'clothRed', 'leather']), s, 1.05 + i * .05, .3, .72, .03, { sink: -.1, roll: J(3) }); });
    at('clay', L.w(2.85, 1.55), .75, .18, .05, .18, { round: true }); at('clay', L.w(3.35, 1.8), .75, .08, .1, .08, { round: true }); at('straw', L.w(3.4, 1.45), .75, .22, .07, .14, { ry: ry + 30 }); book(...L.w(2.85, 1.85).map((v, i) => i === 1 ? .75 : v), ry, false);
    L.kit('Поленница', 1.45, .45, .5, .6, .55, 0); at('iron', L.w(.6, .6), 1.1, .32, .26, .32, { round: true }); }

  // ---------- E фехтовальный зал: мешок на цепи с балки, бочка с водой и черпак, мел счёта ударов, солома у манекенов, учебные мечи, знамя Дома ----------
  { const L = room(FE, 13, 19), bag = L.w(11.4, 3.12);
    beam('iron', Y(bag, 5.7), Y(bag, 2.05), .025); at('leather', bag, .95, .45, 1.1, .45, { round: true }); at('rope', bag, 1.95, .48, .06, .48, { round: true });
    const bw = L.w(12.2, 12.4); DW.barrel(bw[0], 0, -bw[2]); at('wet', bw, .9, .5, .01, .5, { round: true }); at('wood', bw, .93, .07, .07, .45, { ry: 30 });
    const w3 = L.wall(3); for (let r = 0; r < 3; r++) for (let i = 0; i < 12; i++) w3.tile('bone', 10.3 + i * .06 + Math.floor(i / 5) * .1, 1.6 + r * .2, .014, .14, .006, { sink: -.002, roll: i % 5 === 4 ? 60 : J(5) });
    for (const [u, v] of [[4.2, 1.8], [8.8, 1.8]]) for (let i = 0; i < 30; i++) at('straw', L.w(u + J(1), v + J(1)), .005, .012, .008, R(.12, .28), { ry: R(0, 180) });
    for (let i = 0; i < 4; i++) beam('wood', L.w(.36, 7.6 + i * .22), L.w(.55, 7.5 + i * .22, 1.3), .05);
    const w0 = L.wall(0); w0.tile('timber', 6.5, 4.5, 1.6, .08, .1); w0.tile('clothRed', 6.5, 2.3, 1.3, 2.2, .02, { sink: -.06 });
    w0.tile('brass', 6.5, 3.55, .7, .04, .02, { sink: -.08 }); w0.tile('brass', 6.5, 3.05, .04, .5, .02, { sink: -.08 }); for (const k of [-.3, .3]) w0.tile('brass', 6.5 + k, 3.2, .2, .04, .02, { sink: -.08 }); }

  // ---------- D часовня: свечи у стен нефа, на алтаре и у стены черепов; подушка для колен; травы на жерди у стола сестры; ступка; лазарет ----------
  { const L = room(FD, 8, 18, LIFT), ry = -67.5;
    for (const u of [.45, 7.55]) for (const v of [1, 2.6, 4.2, 5.8]) if (chance(.8)) { const p = L.w(u, v); candles(p[0], LIFT + .015, p[2], Math.round(R(3, 7)), .15); }
    for (let i = 0; i < 18; i++) { const p = L.w(R(2.8, 5.2), R(15.65, 16.5)); candle(p[0], LIFT + 1.3, p[2], R(.06, .22)); }
    for (let i = 0; i < 12; i++) { const p = L.w(R(2.6, 5.4), R(17.1, 17.4)); candle(p[0], LIFT + .2, p[2]); }
    L.put('clothRed', 4, .2, 14.9, .5, .1, .35);
    beam('timber', L.w(-2.9, 7.4, 2.5), L.w(-2.9, 11.6, 2.5), .05); for (let v = 7.7; v < 11.4; v += R(.25, .45)) { const p = L.w(-2.9, v), len = R(.15, .3); beam('rope', Y(p, LIFT + 2.5), Y(p, LIFT + 2.5 - len), .01); at(pick(['straw', 'grass', 'grass']), p, LIFT + 2.1 - len, .14, .4, .14, { round: true, ry: R(0, 90) }); }
    const tp = L.w(-1.55, 11.65); at('stone', tp, LIFT + .9, .18, .14, .18, { round: true }); at('wood', tp, LIFT + 1, .03, .22, .03, { roll: 20 }); for (let i = 0; i < 6; i++) at('grass', L.w(-2.2 + J(.1), 11.65 + J(.1)), LIFT + .9, .12, .03, .03, { ry: R(0, 180) });
    for (let i = 0; i < 3; i++) L.put('cloth', 8.7 + i * 1.07, .45, 10.5, .84, .06, 1.1, { ry: J(4) });
    at('iron', L.w(8.7, 7.5), LIFT + .8, .4, .1, .4, { round: true }); at('wet', L.w(8.7, 7.5), LIFT + .88, .34, .01, .34, { round: true }); at('clay', L.w(9.2, 7.45), LIFT + .8, .16, .3, .16, { round: true });
    for (let i = 0; i < 3; i++) L.put('cloth', 9.05 + i * .13, .86, 7.6, .1, .1, .22, { round: true, pitch: 90 });
    bucket(L.w(10.9, 7.5)); }
  { const L = room(FD, 8, 18); for (let i = 0; i < 14; i++) { const p = L.w(R(-2.05, -1), R(12.42, 12.55)); candle(p[0], .2, p[2], R(.05, .18)); }
    for (let i = 0; i < 3; i++) at(pick(['grass', 'straw']), L.w(-2.6 + i * .25, 15.1), .02, .1, .35, .1, { round: true, pitch: J(20) }); }

  // ---------- A привратный зал: скамья ожидания, куски свинцовой печати, бухты верёвок и фонари на дорогу, плита империи, счёт спусков ----------
  { const L = room(fr(), 50, 20);
    L.kit('Лавка', 35.05, 4.6, .4, 2.2, .45, 0);
    for (let i = 0; i < 14; i++) put('lead', R(38.6, 42.2), .02, R(-1.6, -.4), R(.05, .2), R(.02, .05), R(.05, .16), { ry: R(0, 180), pitch: J(20), roll: J(20) });
    put('lead', 39.4, .02, -1, .55, .06, .3, { ry: 30, roll: 8 });
    rope([45.9, 0, 6.6]); rope([46.15, .23, 6.7]); for (const z of [7.5, 8.1]) lantern([46.3, 0, z], 0);
    edgeIn(AH[0], AH[1], AH).D.plaque('N', 0, 4.2, 1.3);
    const w1 = edgeIn(AH[4], AH[5], AH); for (let i = 0; i < 23; i++) w1.D.tile('', 'bone', 'N', 0, 3.2 + i * .055 + Math.floor(i / 5) * .06, 1.75, .014, .15, .006, { sink: -.002, roll: i % 5 === 4 ? 60 : J(4) }); }

  // ---------- G ворота: скамья стражи, копья у стены, бочки, колеи в плитах ----------
  { const L = room(FG, 8.8, 7.4);
    L.kit('Лавка', .55, 3.6, .4, 1.6, .45, 0); for (let i = 0; i < 4; i++) beam('timber', L.w(.3, 1.4 + i * .25), L.w(.42, 1.35 + i * .25, 2.4), .035);
    L.wall(3).tile('timber', 1.75, 1.6, 1.1, .06, .12); L.kit('Бочки', 8.1, 1.1, .7, 1.3, .9, 0);
    for (const u of [3.6, 5.2]) for (let v = -.1; v < 7.3; v += .35) L.put('dirt', u + J(.03), .02, v, .14, .008, .37, { ry: J(3) }); }

  // ---------- H склады: ящики и бочки у опечатанной двери, указы на двери, паутина по углам ----------
  { const L = room(FH, 9.8, 4.2), o = L.out(2);
    L.kit('Штабель ящиков', 2.6, 5.2, 1.1, 1.1, 1.6, 8); L.kit('Бочки', 7.3, 5.4, .7, .7, .9, 0);
    o.tile('paper', 4.4, 1.5, .3, .42, .01, { sink: .22, roll: 4 }); o.tile('paper', 5.4, 1.62, .26, .34, .01, { sink: .22, roll: -3 });
    for (const s of [3.95, 5.85]) for (let i = 0; i < 5; i++) o.tile('cloth', s, 2.25 + i * .07, .32 - i * .05, .005, .005, { sink: .2, roll: (s > 5 ? -1 : 1) * R(30, 60) }); }

  // ---------- I4 леса: корыто раствора, камни и ящики на подъём, укосина с блоком и верёвкой, вёдра на настилах ----------
  { const L = room(FI, 10, 1.5); L.kit('Корыто', 3, -2.5, 1.4, .6, .4, 0); at('ash', L.w(3, -2.5), .3, 1.3, .04, .5, { ry: -8.28 });
    L.kit('Штабель ящиков', 6.2, -2.6, .8, .8, .8, 0); for (let i = 0; i < 5; i++) L.put('block', 7.4 + (i % 3) * .45, Math.floor(i / 3) * .3, -2.4, .4, .28, .3, { ry: J(5) });
    beam('timber', L.w(4.8, -.7, 5.6), L.w(4.8, -2.2, 5.6), .12); { const p = L.w(4.8, -1.8); at('wood', p, 5.25, .28, .28, .08, { round: true, pitch: 90, ry: -8.28 }); beam('rope', Y(p, 5.25), Y(p, 1.1), .015); at('stone', p, .8, .35, .3, .3); }
    bucket(L.w(3, -.6, 2.47)); bucket(L.w(7.5, -.8, 4.87)); }

  // ---------- B двор: ведро на срубе и корыто у колодца, котёл на треноге над костром, тачка у складов ----------
  put('wood', 28.6, .9, 28.6, .3, .28, .3, { round: true }); { const L = room(fr(), 1, 1); L.kit('Корыто', 26.1, 29.6, 1.6, .55, .45, 30); put('wet', 26.1, .38, 29.6, 1.45, .01, .4, { ry: 30 }); L.kit('Тачка', 29.6, 18.4, .7, 1.4, .7, 200); }
  { const fx = 45.8, fz = 50.2; for (let i = 0; i < 3; i++) { const a = i * 2.094 + .3; beam('timber', [fx + Math.cos(a) * 1.05, 0, fz + Math.sin(a) * 1.05], [fx, 1.75, fz], .05); }
    beam('iron', [fx, 1.75, fz], [fx, 1.15, fz], .015); put('iron', fx, .82, fz, .42, .34, .42, { round: true }); put('iron', fx, 1.13, fz, .46, .03, .46, { round: true });
    for (let i = 0; i < 16; i++) { const a = R(0, 6.28), r = R(1, 1.3); put('ash', fx + Math.cos(a) * r, .003, fz + Math.sin(a) * r, R(.2, .4), .01, R(.15, .3), { ry: R(0, 180), round: true }); } }
};
