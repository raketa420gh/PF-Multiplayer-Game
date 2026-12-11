// Вид макета хаба поверх блокаута — те же правила, что у модулей атласа (Docs/LevelMockups/Atlas/tools/README.md, «Одевание»).
// Ни одной ровной плоскости: грань стены — блоки кладки, штукатурка или доски; крыша — черепица по одной; пол — плиты, доски, булыжник; скала — рёбра,
// глыбы и осыпь. Сырость и мох тянутся к воде и вниз, копоть — к огню. У каждого дома сцены его дела (scenes.js).
// Детали не твёрдые и в игру не выгружаются: на #export страница их не строит. Наборы деталей — общий tools/detail.js атласа (module.exports).
window.HubLook = (() => {
  const detail = module.exports, T = THREE, DEG = Math.PI / 180, LIM = { x: [-1e5, 1e5], z: [-1e5, 1e5] };
  // материалы: ключи и рисунок как MATS атласа (viewer.js); lime — побелка, slate — сланец, shake — дранка, mortar — раствор в швах
  const MATS = {
    rock: { color: '#6e6a62', tile: 3.2, world: true, jitter: .22, paint: 'rock' }, stone: { color: '#8f8a80', tile: 2.4, world: true, jitter: .16, paint: 'ashlar' },
    slab: { color: '#85817a', tile: 1.1, jitter: .2, paint: 'dirt' }, pebble: { color: '#5a5650', tile: .7, jitter: .28, paint: 'plain' },
    cobble: { color: '#615d57', tile: 2.4, world: true, jitter: .12, paint: 'cobble' }, planks: { color: '#5d4b3a', tile: 1.3, world: true, jitter: .08, paint: 'planks' },
    studs: { color: '#2b231c', tile: 1.3, world: true, jitter: .05, paint: 'planks' }, wood: { color: '#6c5843', tile: 1.1, jitter: .32, paint: 'grain' },
    timber: { color: '#45372a', tile: 1.1, jitter: .18, paint: 'grain' }, moss: { color: '#46592b', tile: 1, world: true, jitter: .35, paint: 'moss' },
    dirt: { color: '#4d4033', tile: 2, world: true, jitter: .15, paint: 'dirt' }, iron: { color: '#4f433a', tile: .6, jitter: .18, paint: 'rust', metal: .55 },
    cloth: { color: '#8f8571', tile: .8, jitter: .3, paint: 'cloth' }, clothRed: { color: '#6e4337', tile: .8, jitter: .3, paint: 'cloth' }, clothBlue: { color: '#47535e', tile: .8, jitter: .3, paint: 'cloth' },
    rope: { color: '#8c7852', tile: .5, jitter: .1, paint: 'grain' }, clay: { color: '#9c6040', tile: .6, jitter: .28, paint: 'plain' }, straw: { color: '#b49b58', tile: .7, jitter: .2, paint: 'grain' },
    bone: { color: '#d9d0b6', tile: .6, jitter: .12, paint: 'plain' }, soot: { color: '#1e1b18', tile: .6, jitter: .1, paint: 'plain' },
    fungus: { color: '#d2caa4', tile: .5, jitter: .2, paint: 'plain', emissive: '#55502a' }, ossarite: { color: '#a9d9ff', tile: .5, jitter: .15, paint: 'plain', emissive: '#3f9dff' },
    ember: { color: '#ff8a3a', tile: .5, jitter: .3, paint: 'plain', emissive: '#ff5a14' }, marble: { color: '#8d8a82', tile: 2.4, world: true, jitter: .1, paint: 'ashlar' },
    plaster: { color: '#857e6d', tile: 3, world: true, jitter: .12, paint: 'dirt' }, sand: { color: '#8a7a5c', tile: 2.2, world: true, jitter: .12, paint: 'dirt' },
    ash: { color: '#5f5c58', tile: 2, world: true, jitter: .18, paint: 'dirt' }, gold: { color: '#c9a23f', tile: .5, jitter: .22, paint: 'plain', metal: .7, emissive: '#3a2a05' },
    bronze: { color: '#7a5c36', tile: .7, jitter: .18, paint: 'rust', metal: .6 }, brass: { color: '#a08240', tile: .7, jitter: .15, paint: 'rust', metal: .6 },
    lead: { color: '#5c6066', tile: .7, jitter: .12, paint: 'plain', metal: .45 }, glass: { color: '#7fa08f', tile: .5, jitter: .25, paint: 'plain', metal: .3 },
    paper: { color: '#cdbf9a', tile: .6, jitter: .18, paint: 'plain' }, leather: { color: '#4a3024', tile: .6, jitter: .25, paint: 'grain' }, root: { color: '#3a2c1c', tile: .8, jitter: .2, paint: 'grain' },
    blood: { color: '#3d1512', tile: .6, jitter: .2, paint: 'plain' }, wet: { color: '#2c3c45', tile: .6, jitter: .06, paint: 'plain', metal: .75 },
    wax: { color: '#d8cfb0', tile: .4, jitter: .12, paint: 'plain' }, lime: { color: '#c4bdad', tile: 1.6, world: true, jitter: .07, paint: 'face' },
    slate: { color: '#55575d', tile: .8, jitter: .2, paint: 'plain' }, shake: { color: '#6e5c49', tile: .8, jitter: .3, paint: 'grain' },
    crag: { color: '#ffffff', tile: 3.2, jitter: .1, paint: 'rock' }, bark: { color: '#4d453c', tile: 1.1, jitter: .22, paint: 'grain' }, crow: { color: '#151517', tile: .5, jitter: .1, paint: 'plain' }, earth: { color: '#5c4b3a', tile: 1.3, world: true, jitter: .15, paint: 'face' }, block: { color: '#8f8a80', tile: 1.4, jitter: .16, paint: 'face' }, mortar: { color: '#4a463f', tile: 2, world: true, jitter: 0, paint: 'dirt' }, grass: { color: '#6b6a3c', tile: .5, jitter: .3, paint: 'grain' }
  };
  const hex = h => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16));
  const texCache = {};
  // бесшовная текстура материала на холсте (как paintMat атласа): тон, кладка или доски, пятна и сколы
  const paint = key => texCache[key] || (texCache[key] = (() => {
    const def = MATS[key], S = 256, c = document.createElement('canvas'); c.width = c.height = S;
    const g = c.getContext('2d'), base = hex(def.color);
    let seed = [...key].reduce((h, ch) => Math.imul(h ^ ch.charCodeAt(0), 16777619), 2166136261) >>> 0;
    const rnd = () => { seed = seed + 0x6D2B79F5 | 0; let t = Math.imul(seed ^ seed >>> 15, 1 | seed); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
    const tone = k => `rgb(${base.map(v => Math.max(0, Math.min(255, Math.round(v * k)))).join(',')})`;
    const wrap = fn => { for (const dx of [-S, 0, S]) for (const dy of [-S, 0, S]) { g.save(); g.translate(dx, dy); fn(); g.restore(); } };
    const blots = (n, min, max, alpha, lo = .6, hi = 1.4) => { for (let i = 0; i < n; i++) { const x = rnd() * S, y = rnd() * S, rx = min + rnd() * (max - min), ry = rx * (.5 + rnd()), a = rnd() * 3;
      g.fillStyle = tone(lo + rnd() * (hi - lo)); g.globalAlpha = alpha * (.4 + rnd() * .6); wrap(() => { g.beginPath(); g.ellipse(x, y, rx, ry, a, 0, 7); g.fill(); }); } g.globalAlpha = 1; };
    const lines = (n, alongV, alpha, len = S) => { for (let i = 0; i < n; i++) { const p = rnd() * S, q = rnd() * S, run = len * (.3 + rnd()), drift = (rnd() - .5) * 3;
      g.strokeStyle = tone(rnd() < .5 ? .6 : 1.3); g.globalAlpha = alpha * rnd(); g.lineWidth = .6 + rnd() * 1.4;
      wrap(() => { g.beginPath(); if (alongV) { g.moveTo(p, q); g.lineTo(p + drift, q + run); } else { g.moveTo(q, p); g.lineTo(q + run, p + drift); } g.stroke(); }); } g.globalAlpha = 1; };
    const courses = (cols, rows, joint, spread) => { const bw = S / cols, bh = S / rows; g.fillStyle = tone(.38); g.fillRect(0, 0, S, S);
      for (let j = 0; j < rows; j++) for (let i = -1; i <= cols; i++) { const x = (i + (j % 2 ? .5 : 0) + (rnd() - .5) * .08) * bw, y = j * bh, k = 1 + (rnd() - .5) * 2 * spread;
        g.fillStyle = tone(k); wrap(() => g.fillRect(x + joint, y + joint, bw - joint * 2, bh - joint * 2)); g.fillStyle = tone(k * 1.18); g.globalAlpha = .5; wrap(() => g.fillRect(x + joint, y + joint, bw - joint * 2, 1.5)); g.globalAlpha = 1; } };
    g.fillStyle = tone(1); g.fillRect(0, 0, S, S);
    const kind = def.paint;
    if (kind === 'rock') { blots(30, 18, 60, .1, .65, 1.25); lines(110, false, .5, 120); lines(40, true, .4, 50); blots(110, .5, 1.6, .3, .5, 1.4); }
    else if (kind === 'ashlar') { courses(3, 6, 1.2, .13); blots(50, 5, 22, .2); lines(20, true, .4, 30); blots(180, .8, 2.5, .4, .5, 1.35); }
    else if (kind === 'cobble') { g.fillStyle = tone(.34); g.fillRect(0, 0, S, S); blots(60, 4, 14, .5, .25, .5); const n = 13, cell = S / n;
      for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) { const x = (i + .5 + (j % 2) * .5 + (rnd() - .5) * .3) * cell, y = (j + .5 + (rnd() - .5) * .3) * cell, a0 = rnd() * 6, m = 9, pts = [], k = .72 + rnd() * .36, warm = rnd() < .3 ? 1.06 : 1;
        for (let q = 0; q < m; q++) { const a = a0 + q / m * 2 * Math.PI, rr = cell * (.36 + rnd() * .12); pts.push([x + Math.cos(a) * rr, y + Math.sin(a) * rr * (.8 + rnd() * .2)]); }
        const gr = g.createRadialGradient(x - cell * .12, y - cell * .14, 1, x, y, cell * .55); gr.addColorStop(0, tone(k * 1.08 * warm)); gr.addColorStop(.7, tone(k * warm)); gr.addColorStop(1, tone(k * .7));
        g.fillStyle = gr; wrap(() => { g.beginPath(); pts.forEach((p, q) => (q ? g.lineTo(p[0], p[1]) : g.moveTo(p[0], p[1]))); g.closePath(); g.fill(); }); }
      blots(260, .6, 2, .35, .5, 1.3); blots(30, 10, 34, .14, .5, .9); }
    else if (kind === 'planks') { const n = 5, bw = S / n; for (let i = 0; i < n; i++) { g.fillStyle = tone(.78 + rnd() * .44); g.fillRect(i * bw, 0, bw, S); g.fillStyle = tone(.25); g.fillRect(i * bw, 0, 2 + rnd() * 1.5, S); }
      lines(150, true, .5, 120); blots(10, 3, 6, .5, .35, .7); blots(30, 6, 20, .15); }
    else if (kind === 'face') { blots(40, 8, 30, .12, .82, 1.12); blots(500, .5, 1.6, .35, .6, 1.35); lines(24, false, .18, 50); blots(12, 2, 5, .5, .45, .7); }
    else if (kind === 'grain') { lines(130, true, .55, 140); blots(8, 2, 5, .45, .4, .75); blots(20, 6, 18, .14); }
    else if (kind === 'moss') { blots(120, 5, 20, .5, .5, 1.6); blots(260, 1, 3, .6, .4, 1.9); }
    else if (kind === 'dirt') { blots(80, 6, 30, .35, .6, 1.3); blots(200, 1, 3, .45, .4, 1.5); }
    else if (kind === 'rust') { blots(40, 10, 40, .25, .7, 1.5); blots(300, .6, 2.2, .5, .5, 1.6); }
    else if (kind === 'cloth') { lines(110, true, .3, S); lines(110, false, .3, S); blots(18, 8, 30, .2, .6, 1.1); }
    else blots(60, 3, 14, .2);
    const t = new T.CanvasTexture(c); t.wrapS = t.wrapT = T.RepeatWrapping; t.colorSpace = T.SRGBColorSpace; t.anisotropy = 8;

    return t; })());
  const matCache = {};
  const matOf = key => matCache[key] || (matCache[key] = (() => { const d = MATS[key], map = paint(key);
    if (key === 'crag') return triMat(new T.MeshStandardMaterial({ vertexColors: true, flatShading: true, roughness: 1 }), 'rock', .75);
    return new T.MeshStandardMaterial({ map, bumpMap: map, bumpScale: 1.2, roughness: d.metal ? .55 : .93, metalness: d.metal || 0, vertexColors: true, emissive: d.emissive || '#000', emissiveIntensity: d.emissive ? 1.4 : 0 }); })());

  const triMat = (mt, key, gain) => { const t = paint(key); mt.onBeforeCompile = sh => { sh.uniforms.tmap = { value: t }; sh.uniforms.tsc = { value: 1 / MATS[key].tile };
      sh.vertexShader = 'varying vec3 vWP; varying vec3 vWN;\n' + sh.vertexShader.replace('#include <fog_vertex>', '#include <fog_vertex>\nvWP = (modelMatrix * vec4(transformed, 1.)).xyz; vWN = normalize(mat3(modelMatrix) * objectNormal);');
      sh.fragmentShader = 'uniform sampler2D tmap; uniform float tsc; varying vec3 vWP; varying vec3 vWN;\n' + sh.fragmentShader.replace('#include <map_fragment>',
        `vec3 bw = pow(abs(normalize(vWN)), vec3(4.)); bw /= bw.x + bw.y + bw.z; diffuseColor.rgb *= ${gain.toFixed(2)} * (texture2D(tmap, vWP.zy * tsc).rgb * bw.x + texture2D(tmap, vWP.xz * tsc).rgb * bw.y + texture2D(tmap, vWP.xy * tsc).rgb * bw.z);`); };
    mt.customProgramCacheKey = () => 'tri' + key + gain; mt.needsUpdate = true; return mt; };
  // векторы плана [x, z] и мира [x, y, z]
  const add = (a, b) => a.map((v, i) => v + b[i]), mul = (a, k) => a.map(v => v * k), dot = (a, b) => a.reduce((s, v, i) => s + v * b[i], 0), len = a => Math.hypot(...a), norm = a => mul(a, 1 / (len(a) || 1));
  const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  const qrot = (q, v) => { const [x, y, z, w] = q, t = mul(cross([x, y, z], v), 2); return add(add(v, mul(t, w)), cross([x, y, z], t)); };

  return ctx => {
    const t0 = performance.now(), { scene } = ctx;
    let sd = 977; const rnd = () => { sd = sd + 0x6D2B79F5 | 0; let t = Math.imul(sd ^ sd >>> 15, 1 | sd); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
    const R = (a, b) => a + (b - a) * rnd(), J = v => R(-v, v), chance = p => rnd() < p, pick = a => a[Math.floor(rnd() * a.length)];

    // ---------- материалы блокаута: те же рисунки с рельефом; у блокаута 1 единица развёртки = 3 м. Гора и скала — по миру с трёх сторон ----------
    const re = (mt, key, tone = 0xffffff) => { const t = paint(key).clone(); t.needsUpdate = true; t.repeat.setScalar(3 / MATS[key].tile); Object.assign(mt, { map: t, bumpMap: t, bumpScale: 1.2 }); mt.color.set(tone); mt.needsUpdate = true; };
    const tri = triMat;
    const { M } = ctx;
    re(M.cobble, 'cobble'); M.cobble.bumpScale = 3; re(M.earth, 'earth'); re(M.strawF, 'straw'); re(M.planks, 'planks'); re(M.wood, 'wood'); re(M.timber, 'timber'); re(M.flag, 'stone'); re(M.stone, 'stone'); re(M.lime, 'lime');
    tri(M.mount, 'rock', 6); tri(M.rock, 'rock', 1.6); tri(M.rockF, 'rock', 1.6);

    // ---------- сборка: детали одного материала — один меш ----------
    const B = new Map(), OUT = ctx.export ? [] : null; let TONE = 1, count = 0;
    const bat = k => { if (!B.has(k)) B.set(k, { p: [], n: [], u: [], c: [], i: [] }); return B.get(k); };
    const vert = (b, p, n, uv, tone) => { b.p.push(p[0], p[1], p[2]); b.n.push(n[0], n[1], n[2]); b.u.push(uv[0], uv[1]); b.c.push(tone, tone, tone); return b.p.length / 3 - 1; };
    const face = (b, i0, i1, i2, n, i3) => { const P = i => [b.p[i * 3], b.p[i * 3 + 1], b.p[i * 3 + 2]], c = cross(add(P(i1), mul(P(i0), -1)), add(P(i2), mul(P(i0), -1)));
      if (dot(c, n) >= 0) { b.i.push(i0, i1, i2); if (i3 !== undefined) b.i.push(i0, i2, i3); } else { b.i.push(i0, i2, i1); if (i3 !== undefined) b.i.push(i0, i3, i2); } };
    const wuv = (p, n, k) => { const ax = Math.abs(n[0]), ay = Math.abs(n[1]), az = Math.abs(n[2]); return ay >= ax && ay >= az ? [p[0] * k, p[2] * k] : ax >= az ? [p[2] * k, p[1] * k] : [p[0] * k, p[1] * k]; };
    /// Деталь: P — середина низа, w × h × d по осям X, Y, Z (единичные, мировые); round — цилиндр вдоль Y
    const piece = (m, P, w, h, d, X, Y, Z, round) => {
      const def = MATS[m] || MATS.wood, b = bat(MATS[m] ? m : 'wood'), tone = Math.max(.05, TONE * (1 + (rnd() - .5) * 2 * def.jitter)), sh = rnd(), k = 1 / def.tile, C = add(P, mul(Y, h / 2)); count++;
      if (OUT) { OUT.push([MATS[m] ? m : 'wood', P, w, h, d, X, Y, Z, !!round]); return; }
      if (round) { const N = w + d > .5 ? 12 : 8, ring = [];
        for (let i = 0; i <= N; i++) { const a = i / N * 2 * Math.PI, dir = add(mul(X, Math.cos(a)), mul(Z, Math.sin(a))), q = add(P, add(mul(X, Math.cos(a) * w / 2), mul(Z, Math.sin(a) * d / 2))), s = i / N * Math.PI * (w + d) / 2 * k + sh;
          ring.push([vert(b, q, dir, def.world ? wuv(q, dir, k) : [s, sh * 7], tone), vert(b, add(q, mul(Y, h)), dir, def.world ? wuv(add(q, mul(Y, h)), dir, k) : [s, h * k + sh * 7], tone)]); }
        for (let i = 0; i < N; i++) face(b, ring[i][0], ring[i + 1][0], ring[i + 1][1], add(mul(X, Math.cos((i + .5) / N * 6.283)), mul(Z, Math.sin((i + .5) / N * 6.283))), ring[i][1]);
        for (const [y, n] of [[0, mul(Y, -1)], [h, Y]]) { const c0 = add(P, mul(Y, y)), ci = vert(b, c0, n, [sh, sh], tone), rim = [];
          for (let i = 0; i < N; i++) { const a = i / N * 2 * Math.PI, q = add(c0, add(mul(X, Math.cos(a) * w / 2), mul(Z, Math.sin(a) * d / 2))); rim.push(vert(b, q, n, [Math.cos(a) * w / 2 * k + sh, Math.sin(a) * d / 2 * k + sh], tone)); }
          for (let i = 0; i < N; i++) face(b, ci, rim[i], rim[(i + 1) % N], n); }
        return; }
      const AX = [X, Y, Z], EX = [w / 2, h / 2, d / 2], grain = w >= h && w >= d ? 0 : h >= d ? 1 : 2;
      for (let a = 0; a < 3; a++) for (const s of [-1, 1]) {
        const bi = (a + 1) % 3, ci = (a + 2) % 3, n = mul(AX[a], s), fc = add(C, mul(n, EX[a])), ids = [];
        for (const [sb, sc] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) { const lb = sb * EX[bi], lc = sc * EX[ci], q = add(fc, add(mul(AX[bi], lb), mul(AX[ci], lc)));
          ids.push(vert(b, q, n, def.world ? wuv(q, n, k) : bi === grain ? [lc * k + sh, lb * k + sh * 7] : [lb * k + sh, lc * k + sh * 7], tone)); }
        face(b, ids[0], ids[1], ids[2], n, ids[3]); }
    };
    /// Брус между точками мира a и b, сечение th × th2
    const beam = (m, a, b, th, th2 = th) => { const Y = norm(add(b, mul(a, -1))), X = Math.abs(Y[1]) > .98 ? [1, 0, 0] : norm(cross(Y, [0, 1, 0])), Z = cross(X, Y); piece(m, a, th, len(add(b, mul(a, -1))), th2, X, Y, Z); };

    // ---------- рамки: местные оси Unity (x вдоль e, z вдоль n = (e.z, −e.x)) → мир; detail.js пишет в такую рамку ----------
    const frameOf = (O, e, y = 0) => { const n = [e[1], -e[0]]; return { O, e, n, pt: (x, yy, z) => [O[0] + x * e[0] + z * n[0], yy + y, O[1] + x * e[1] + z * n[1]], dir: v => [v[0] * e[0] + v[2] * n[0], v[1], v[0] * e[1] + v[2] * n[1]] }; };
    const rec = F => ({ decor: (name, x, y, z, w, h, d, o = {}) => {
      let X = [1, 0, 0], Y = [0, 1, 0], Z = [0, 0, 1];
      if (o.q) [X, Y, Z] = [X, Y, Z].map(v => qrot(o.q, v)); else { const a = (o.ry || 0) * DEG, c = Math.cos(a), s = Math.sin(a); X = [c, 0, -s]; Z = [s, 0, c]; }
      piece(o.m, F.pt(x, y, z), w, h, d, F.dir(X), F.dir(Y), F.dir(Z), o.round); } });
    let seedN = 1; const Dof = F => detail(rec(F), seedN++ * 7919, LIM);
    const W = Dof(frameOf([0, 0], [1, 0]));                       // мир: x — восток, z Unity = −z плана
    const put = (m, x, y, z, w, h, d, o = {}) => W.put('', m, x, y, -z, w, h, d, o);
    /// рамка дома fr: u, v плана → x = u, z = −v
    const inFrame = (Fr, y = 0) => { const F = frameOf(Fr.p(0, 0), [Math.cos(Fr.a), Math.sin(Fr.a)], y), D = Dof(F); return { F, D, put: (m, u, yy, v, w, h, d, o = {}) => D.put('', m, u, yy, -v, w, h, d, o), at: (u, v, yy = 0) => F.pt(u, yy, -v) }; };
    /// грань: отрезок a–b плана, нормаль N наружу; u от 0 до L, детали стены — D.tile('N', 0, u, y, …)
    const faceOf = (a, b, N, y = 0) => { const U = [-N[1], N[0]], ab = [b[0] - a[0], b[1] - a[1]], L = Math.hypot(...ab), O = ab[0] * U[0] + ab[1] * U[1] >= 0 ? a : b, F = frameOf(O, U, y); return { F, D: Dof(F), L, N, U }; };

    // ---------- что уже стоит: коробки блокаута (по ним прячутся закрытые грани), сырость, огонь, земля ----------
    scene.updateMatrixWorld(true);
    const NAME = new Map(Object.entries(ctx.M).map(([k, v]) => [v, k])), boxes = [], cyls = [], arches = [], fires = [], P3 = new T.Vector3(), Q4 = new T.Quaternion(), S3 = new T.Vector3();
    scene.traverse(o => {
      if (o.isPointLight) { o.getWorldPosition(P3); if (o.color.r > .9 && o.color.b < .6) fires.push([P3.x, P3.y, P3.z]); }
      if (!o.isMesh) return;
      o.matrixWorld.decompose(P3, Q4, S3); const g = o.geometry, gp = g.parameters || {}, q = [Q4.x, Q4.y, Q4.z, Q4.w], ax = [[1, 0, 0], [0, 1, 0], [0, 0, 1]].map(v => qrot(q, v)), c = [P3.x, P3.y, P3.z], m = NAME.get(o.material);
      if (g.type === 'BoxGeometry') boxes.push({ o, m, c, ax, hs: [gp.width * S3.x / 2, gp.height * S3.y / 2, gp.depth * S3.z / 2] });
      else if (g.type === 'CylinderGeometry' && gp.radiusTop === gp.radiusBottom) cyls.push({ o, m, c, ax, r: gp.radiusTop * S3.x, h: gp.height * S3.y, open: gp.openEnded, n: gp.radialSegments });
      else if (g.type === 'ExtrudeGeometry' && o.userData.nc) { g.computeBoundingBox(); arches.push({ o, m, c, ax, r: (g.boundingBox.max.x - g.boundingBox.min.x) / 2, th: g.boundingBox.max.z - g.boundingBox.min.z }); }
    });
    const GRID = new Map(), gk = (x, z) => (Math.floor(x / 2) + 500) * 2000 + Math.floor(z / 2) + 500;
    for (const b of boxes) { const ex = [0, 2].map(i => Math.abs(b.ax[0][i]) * b.hs[0] + Math.abs(b.ax[1][i]) * b.hs[1] + Math.abs(b.ax[2][i]) * b.hs[2]);
      for (let x = b.c[0] - ex[0]; x < b.c[0] + ex[0] + 2; x += 2) for (let z = b.c[2] - ex[1]; z < b.c[2] + ex[1] + 2; z += 2) { const k = gk(Math.min(x, b.c[0] + ex[0]), Math.min(z, b.c[2] + ex[1])); if (!GRID.has(k)) GRID.set(k, new Set()); GRID.get(k).add(b); } }
    const inBox = (p, except, pad = 0) => { for (const b of GRID.get(gk(p[0], p[2])) || []) { if (b === except || b.hs[0] < .03 || b.hs[1] < .03 || b.hs[2] < .03) continue;
      const d = add(p, mul(b.c, -1)); if (Math.abs(dot(d, b.ax[0])) < b.hs[0] + pad && Math.abs(dot(d, b.ax[1])) < b.hs[1] + pad && Math.abs(dot(d, b.ax[2])) < b.hs[2] + pad) return b; } return null; };
    // гора: пласты уступами и шум поверх поля высот (только на странице; у подошвы и у скалы над залом A сдвиг гаснет)
    { const A = ctx.ground.attributes.position;
      for (let i = 0; i < A.count; i++) { const x = A.getX(i), z = A.getZ(i), h = A.getY(i), k = Math.min(1, Math.max(0, (h - .4) / 3)) * Math.min(1, Math.max(0, Math.max(30 - x, x - 51, z - 16) / 5));
        if (!k || inPoly(x, z, PT)) continue;
        const t = h / 2.4 + .35 * vn(x / 9, 0, z / 9), f = t - Math.floor(t), step = (Math.floor(t) + f * f * f) * 2.4 - .35 * vn(x / 9, 0, z / 9) * 2.4 - h;
        A.setY(i, h + k * (step * .7 + 1.1 * vn(x / 5, h / 4, z / 5) + .45 * vn(x / 1.7 + 3, h / 1.5, z / 1.7))); }
      A.needsUpdate = true; ctx.ground.computeVertexNormals(); }
    const G = ctx.ground.attributes.position, ground = (x, z) => { const fx = Math.max(0, Math.min(159.999, x + 38)), fz = Math.max(0, Math.min(179.999, z + 80)), i = Math.floor(fx), j = Math.floor(fz), u = fx - i, v = fz - j, Y = (a, b) => G.getY(b * 161 + a);
      return (Y(i, j) * (1 - u) + Y(i + 1, j) * u) * (1 - v) + (Y(i, j + 1) * (1 - u) + Y(i + 1, j + 1) * u) * v; };
    const rockE = edges({ p: PT, w: PWT }).filter(e => e.k === '-'), dRock = (x, z) => rockE.reduce((m, e) => Math.min(m, dSeg(x, z, ...e.a, ...e.c)), 1e9);
    const gut = GUTTER.split(' ').map(s => s.split(',').map(Number)), dLine = (x, z, l) => l.reduce((m, p, i) => i ? Math.min(m, dSeg(x, z, ...l[i - 1], ...p)) : m, 1e9);
    const WATER = [[28, 28, 1.6], [...FS.p(2.3, -1.25), 1.8], [...FC.p(3, 3.8), 1.2], [...FC.p(2.2, 4.9), 1]];
    const damp = (x, y, z) => Math.max(0, Math.min(1, .1 + .45 * Math.max(0, 1 - dRock(x, z) / 3) + .5 * Math.max(0, 1 - dLine(x, z, gut) / 1.6) + WATER.reduce((m, [a, b, r]) => Math.max(m, .55 * (1 - Math.hypot(x - a, z - b) / (r + 1.5))), 0) - Math.max(0, y - .6) * .12));
    const soot = (x, y, z) => fires.reduce((m, f) => Math.max(m, y > f[1] - .6 ? 1 - Math.hypot(x - f[0], z - f[2]) / 2.4 - Math.max(0, y - f[1] - 3) * .2 : 0), 0);
    const homes = Z.flatMap(q => q.id === 'B' ? [] : q.b || []), inHouse = (x, z) => homes.find(b => inPoly(x, z, b.p));
    const free = (x, z, r = .3) => ctx.solids.every(s => dSeg(x, z, s[0], s[1], s[2], s[3]) > s[4] + r);
    const wantTop = new Set();

    // ---------- кладка, штукатурка и доски по грани: u 0…L, y0…y1; clip(u, y) — грань не прямоугольная (щипец) ----------
    const AGE = 1, archHit = (p, N) => arches.some(a => { const d = add(p, mul(a.c, -1)); return Math.abs(dot(d, a.ax[2])) < a.th / 2 + .25 && Math.hypot(dot(d, a.ax[0]), dot(d, a.ax[1])) < a.r + .28; });
    const course = (f, y0, y1, { bh = .4, plinth = false, self, clip, depth = [.03, .08], m = 'block' } = {}) => {
      const { D, F, L } = f, { tile } = D;
      for (let y = y0, row = 0; y < y1 - .05; row++) {
        const rh = Math.min(row === 0 && plinth ? bh * 1.3 : bh * R(.9, 1.1), y1 - y); if (rh < .07) break;
        for (let u = row % 2 ? -R(.1, .5) * bh : 0; u < L - .02;) {
          const bw = Math.min(R(1.25, 2.4) * bh, L - u), lo = Math.max(0, u), w = bw - Math.max(0, -u), uc = lo + w / 2; u += bw;
          if (w < .06 || clip && !clip(uc + w * .4, y + rh) || clip && !clip(uc - w * .4, y + rh)) continue;
          const p = F.pt(uc, y + rh / 2, .03); if (inBox(p, self) || archHit(p, f.N)) continue;
          const wet = damp(p[0], y, p[2]), sooty = soot(p[0], y, p[2]), roll = rnd(); TONE = sooty > 0 && chance(sooty) ? R(.35, .6) : y - y0 < .5 && wet > .3 ? R(.78, .9) : 1;
          let d = R(...depth) * (chance(.08) ? 1.7 : 1) + (row === 0 && plinth ? .05 : 0); if (inBox(F.pt(uc, y + rh / 2, d + .01), self)) d = .015;
          if (roll < .006 * AGE && rh > .2) { tile('Гнездо', 'mortar', 'N', 0, uc, y + .01, w - .03, rh - .02, .012, { sink: 0 }); if (y - y0 < 2.5) { const q = F.pt(uc + J(.3), 0, R(.4, .8)); if (!inBox([q[0], .2, q[2]])) put('stone', q[0], ctx.gy(q[0], q[2]), q[2], w * R(.8, 1), rh * R(.8, 1), Math.min(.4, w * .6), { ry: R(0, 360), roll: chance(.4) ? J(14) : 0 }); } }
          else if (roll < .03 * AGE && w > .3) { const cut = R(.35, .65) * w; tile('Блок', m, 'N', 0, uc - w / 2 + cut / 2, y, cut - .02, rh - .015, d, { sink: .01, roll: J(1.5) }); tile('Блок', m, 'N', 0, uc + cut / 2, y - .012, w - cut - .02, rh - .015, d * R(.5, 1.4), { sink: .01, roll: J(3) }); }
          else { tile('Блок', m, 'N', 0, uc, y + .006, w - R(.015, .035), rh - R(.012, .03), d, { sink: .012, roll: J(.9), yaw: J(1.6), pitch: J(1.2) });
            if (roll > .99 - .006 * AGE) tile('Скол', 'mortar', 'N', 0, uc + pick([-1, 1]) * w * .33, y + pick([.02, rh * .6]), w * R(.12, .22), rh * R(.2, .32), d + .002, { sink: 0, roll: J(14) });
            const mo = wet * (y - y0 < 1.4 ? 1 : .45); TONE = 1;
            if (chance(mo * .7)) tile('Мох', 'moss', 'N', 0, uc + J(w * .2), y + rh - .01, w * R(.4, .8), R(.02, .04), Math.min(d + .02, .1), { sink: .012, round: true });
            if (chance(mo * .35)) { TONE = R(.7, 1); D.blot('Мох', 'moss', 'N', d - .005, uc + J(w * .2), y + rh * R(.3, .7), w * R(.25, .5), rh * R(.3, .6), .02, y); TONE = 1; } }
          TONE = 1; }
        y += rh; }
      // трещины осадки: ломаная из тёмных штрихов сверху вниз
      for (let i = 0, n = Math.round(L * (y1 - y0) / 70 * AGE + rnd() * .4); i < n; i++) { let u = R(.3, L - .3), y = R(y0 + 1, y1 - .2);
        for (let j = 0, c = Math.round(R(3, 7)); j < c && y > y0 + .3; j++) { const h = R(.25, .6), lean = J(28); if (clip && !clip(u, y)) break; D.tile('Трещина', 'soot', 'N', 0, u, y - h, R(.01, .02), h + .03, .1, { sink: 0, roll: lean }); u += Math.sin(lean * DEG) * h; y -= h * Math.cos(lean * DEG); } }
    };
    const plaster = (f, y0, y1, { self, clip } = {}) => {
      const { D, F, L } = f;
      for (let y = y0, row = 0; y < y1 - .05; row++) { const rh = Math.min(R(.55, 1.1), y1 - y);
        for (let u = row % 2 ? -R(.2, .6) : 0; u < L - .02;) { const bw = Math.min(R(.7, 1.7), L - u), lo = Math.max(0, u), w = bw - Math.max(0, -u), uc = lo + w / 2; u += bw;
          if (w < .08 || clip && (!clip(uc - w * .45, y + rh) || !clip(uc + w * .45, y + rh))) continue;
          const p = F.pt(uc, y + rh / 2, .03); if (inBox(p, self) || archHit(p, f.N)) continue;
          if (chance(.035 * AGE) && rh > .4) { for (let k = 0, n = Math.round(w * rh / .14); k < n; k++) D.tile('Камень под штукатуркой', 'stone', 'N', 0, uc + J(w / 2 - .15), y + R(.02, rh - .22), R(.25, .4), R(.16, .22), .04, { sink: .02, roll: J(3) }); continue; }   // отвалилась: под ней имперский камень
          const wet = damp(p[0], y, p[2]), low = y - y0 < .9; TONE = (low ? R(.72, .85) * (1 - wet * .25) : R(.92, 1.05)) * (soot(p[0], y, p[2]) > .2 ? .55 : 1);
          D.tile('Штукатурка', 'lime', 'N', 0, uc, y + .002, w - .004, rh - .004, R(.02, .03), { sink: .01, roll: J(.25), yaw: J(.4), pitch: J(.4) }); TONE = 1;
          if (low && chance(wet * .8)) D.tile('Мох', 'moss', 'N', 0, uc + J(w * .3), y, w * R(.3, .7), R(.08, .3), .045, { sink: .01 }); }
        y += rh; }
      for (let i = 0, n = Math.round(L * (y1 - y0) / 45); i < n; i++) { let u = R(.3, L - .3), y = R(y0 + 1, y1 - .3);
        for (let j = 0, c = Math.round(R(2, 6)); j < c && y > y0 + .3; j++) { const h = R(.2, .5), lean = J(30); if (clip && !clip(u, y)) break; D.tile('Трещина', 'soot', 'N', 0, u, y - h, R(.012, .025), h + .03, .05, { sink: 0, roll: lean }); u += Math.sin(lean * DEG) * h; y -= h * Math.cos(lean * DEG); } }
    };
    const boardsOn = (f, y0, y1, { clip, posts = true, wear = 1, bw = .26 } = {}) => {
      const { D, L } = f;
      if (!clip) D.boards('N', 0, 0, L, y0 + .02, y1, { wear, bw });
      else for (let u = 0; u < L - .08; u += bw) { const w = Math.min(bw, L - u) - .02, c = u + w / 2; let top = y0; while (top < y1 && clip(c, top + .05)) top += .05; if (top - y0 > .15) D.tile('Доска', 'wood', 'N', 0, c, y0, w, top - y0, .035, { sink: 0, roll: J(.7) }); }
      if (posts && y1 - y0 > 1.6) for (const u of [.09, L - .09]) D.tile('Стойка каркаса', 'timber', 'N', 0, u, y0, .18, y1 - y0, .1, { sink: .02, roll: J(.5) });
    };

    // ---------- проход по коробкам блокаута: каждая видимая грань одета по своему материалу ----------
    const STONE = new Set(['stone', 'flag', 'gateM']), dressed = new Set();
    for (const b of boxes) {
      const style = STONE.has(b.m) ? 'course' : b.m === 'lime' ? 'plaster' : b.m === 'planks' ? 'boards' : b.m === 'wood' ? 'wood' : null;
      if (!style || Math.abs(b.ax[1][1]) < .99) continue;
      const [hx, hy, hz] = b.hs, y0 = b.c[1] - hy, y1 = b.c[1] + hy, big = Math.min(hx, hz) * 2;
      if (Math.max(hx, hz) * 2 < .35 || hy * 2 < .2) continue;
      for (const [ai, s] of [[0, 1], [0, -1], [2, 1], [2, -1]]) {
        const N3 = mul(b.ax[ai], s), N = [N3[0], N3[2]], half = ai === 0 ? hx : hz, along = ai === 0 ? hz : hx, U3 = b.ax[ai === 0 ? 2 : 0], c = add(b.c, mul(N3, half));
        if (along * 2 < (style === 'course' ? .3 : .25)) continue;
        const a = [c[0] - U3[0] * along, c[2] - U3[2] * along], e = [c[0] + U3[0] * along, c[2] + U3[2] * along], mid = add(c, mul(N3, .12));
        if (!inPoly(mid[0], mid[2], P)) continue;
        const probes = [-.4, 0, .4].map(t => [add(mid, add(mul(U3, t * along * 2), [0, Math.min(.4, hy) - hy, 0])), add(mid, mul(U3, t * along * 2))]).flat();
        if (probes.filter(p => inBox(p, b)).length >= 4) continue;
        const f = faceOf(a, e, N, 0); dressed.add(b);
        if (style === 'course') course(f, y0, y1, { self: b, bh: hy * 2 < 1.2 ? Math.max(.17, hy * 2 / Math.max(1, Math.round(hy * 2 / .28))) : big >= .7 ? .5 : .4, plinth: y0 < .6 && hy * 2 > 2.5, depth: hy * 2 < 1.2 ? [.02, .05] : [.03, .08], m: b.m === 'flag' ? 'slab' : 'block' });
        else if (style === 'plaster') plaster(f, y0, y1, { self: b });
        else if (style === 'boards') boardsOn(f, y0, y1, { posts: hy * 2 > 2.4, wear: hy * 2 > 2.4 ? 1 : .5 });
        else { if (hy * 2 > .45) f.D.boards('N', 0, .02, f.L - .02, y0 + .01, y1 - .01, { wear: .25, bw: .2 }); else f.D.tile('Доска', 'wood', 'N', 0, f.L / 2, y0 + .01, f.L - .02, hy * 2 - .02, .03, { sink: 0 }); }
      }
      // верх: низкие коробки и зубцы видны сверху — плиты или доски
      if (y1 < 2.7 || hy * 2 < 1.1 && y1 < 13) { const top = add(b.c, [0, hy + .05, 0]); if (inBox(top, b)) continue;
        const L = inFrame({ p: (u, v) => [b.c[0] + b.ax[0][0] * u + b.ax[2][0] * v, b.c[2] + b.ax[0][2] * u + b.ax[2][2] * v], a: Math.atan2(b.ax[0][2], b.ax[0][0]) }, 0);
        if (style === 'course') { const n = Math.max(1, Math.round(hx * 2 / .6)), k = Math.max(1, Math.round(hz * 2 / .5));
          for (let i = 0; i < n; i++) for (let j = 0; j < k; j++) L.put(b.m === 'flag' ? 'slab' : 'stone', -hx + (i + .5) * hx * 2 / n, y1 - .03, -hz + (j + .5) * hz * 2 / k, hx * 2 / n - .025, R(.05, .08), hz * 2 / k - .025, { ry: J(1.2), roll: J(1), pitch: J(1) }); }
        else if (style !== 'plaster') L.D.deck(-hx, -hz, hx, hz, y1 - .005, { along: hx >= hz ? 'x' : 'z', bw: .22, wear: .3 });
        else L.put('lime', 0, y1 - .02, 0, hx * 2 + .03, .05, hz * 2 + .03, { ry: J(.6) }); }
    }
    // под одетой кладкой — тёмный раствор, под досками — тёмный каркас, под штукатуркой — имперский камень
    const MORTAR = matOf('mortar'), STUDS = matOf('studs'), UNDER = { stone: MORTAR, flag: MORTAR, gateM: MORTAR, planks: STUDS, wood: STUDS, lime: matOf('lime') };
    for (const b of dressed) b.o.material = UNDER[b.m];

    // ---------- цилиндры: башни, колодец — кладка кольцами ----------
    for (const c of cyls) {
      if (!STONE.has(c.m) || c.r < .8 || c.h < .8 || Math.abs(c.ax[1][1]) < .99) continue;
      const y0 = c.c[1] - c.h / 2, y1 = c.c[1] + c.h / 2;
      for (let y = y0, row = 0; y < y1 - .05; row++) { const rh = Math.min(R(.42, .52), y1 - y), n = Math.max(6, Math.round(2 * Math.PI * c.r / R(.7, .95))), a0 = rnd() * 6.283;
        for (let i = 0; i < n; i++) { const a = a0 + i / n * 6.283, dir = [Math.cos(a), 0, Math.sin(a)], d = R(.04, .09), p = add(c.c, add(mul(dir, c.r + d / 2 - .015), [0, y - c.c[1], 0]));
          if (!inPoly(p[0] + dir[0] * .5, p[2] + dir[2] * .5, P) && !c.open) continue;
          const wet = damp(p[0], y, p[2]); TONE = y - y0 < .6 && wet > .3 ? .82 : 1;
          piece('block', add(p, [0, .006, 0]), 2 * Math.PI * c.r / n - R(.02, .04), rh - R(.015, .03), d, [-dir[2], 0, dir[0]], [0, 1, 0], dir);
          if (chance(wet * (y - y0 < 1.2 ? .8 : .25))) piece('moss', add(p, [0, rh - .01, 0]), 2 * Math.PI * c.r / n * R(.5, .9), R(.03, .05), d + .03, [-dir[2], 0, dir[0]], [0, 1, 0], dir);
          if (c.open) { const pi = add(c.c, add(mul(dir, c.r - d / 2 + .015), [0, y - c.c[1], 0])); piece('block', add(pi, [0, .006, 0]), 2 * Math.PI * c.r / n - .03, rh - .02, d, [-dir[2], 0, dir[0]], [0, 1, 0], dir); }
          TONE = 1; }
        y += rh; }
      c.o.material = MORTAR;
    }

    // ---------- арки: клинчатые камни и замок, в толщину стены ----------
    for (const a of arches) { const n = Math.max(5, Math.round(Math.PI * (a.r + .2) / .34) | 1), up = a.ax[1], X = a.ax[0], Zx = a.ax[2], keyM = a.m === 'lime' || a.m === 'stone' ? 'block' : 'slab';
      for (let i = 0; i < n; i++) { const t = Math.PI * (i + .5) / n, rad = add(mul(X, Math.cos(t)), mul(up, Math.sin(t))), tan = add(mul(X, -Math.sin(t)), mul(up, Math.cos(t))), key = i === (n - 1) / 2, h = key ? .52 : R(.38, .44);
        piece(keyM, add(a.c, mul(rad, a.r - .005)), Math.PI * (a.r + .2) / n - .03, h, a.th + (key ? .24 : .17), tan, rad, Zx); }
      for (const s of [-1, 1]) piece(keyM, add(a.c, add(mul(X, s * (a.r + .2)), [0, -.2, 0])), .5, .2, a.th + .1, X, [0, 1, 0], Zx); }

    // ---------- проёмы по рёбрам Z: окна (рама, ставни, решётки, витражи), двери (полотна, пороги) ----------
    for (const z of Z) for (const b of z.b || []) { const E = edges(b), y0 = b.y || 0, cIn = b.p.reduce((s, p) => [s[0] + p[0] / b.p.length, s[1] + p[1] / b.p.length], [0, 0]);
      for (const e of E) { if (e.k === '-' || e.k === 'o' || !e.ops.length) continue;
        const cw = e.k === 'c' || e.k === 'p', th = cw ? .8 : .36, t = [(e.c[0] - e.a[0]) / e.L, (e.c[1] - e.a[1]) / e.L]; let nIn = [-t[1], t[0]]; const m0 = e.at(e.L / 2);
        if (z.id === 'B' ? !inPoly(m0[0] + nIn[0], m0[1] + nIn[1], P) : !inPoly(m0[0] + nIn[0] * .5, m0[1] + nIn[1] * .5, b.p)) nIn = mul(nIn, -1);
        for (const [s1, s2, dh, sill] of e.ops) { const w = s2 - s1, mid = e.at((s1 + s2) / 2), y1 = y0 + sill, y2 = y1 + dh;
          if (dh >= b.h || w > 3 || z.id === 'G') continue;
          for (const side of [1, -1]) { const N = mul(nIn, side), out = side < 0, o = add(mid, mul(N, th / 2)), f = faceOf(add(o, mul(t, -w / 2 - 1)), add(o, mul(t, w / 2 + 1)), N, 0), u = f.L / 2;
            if (!inPoly(o[0] + N[0] * .4, o[1] + N[1] * .4, P)) continue;
            if (sill > 0) {   // окно
              if (b.m === 'lime') { if (side === 1) { f.D.tile('Витраж', 'glass', 'N', 0, u, y1, w - .04, dh - w / 2, .03, { sink: th / 2 }); for (let k = 1; k < 5; k++) f.D.tile('Свинцовая жила', 'lead', 'N', 0, u, y1 + (dh - w / 2) * k / 5, w - .04, .02, .05, { sink: th / 2 + .01 }); f.D.tile('Свинцовая жила', 'lead', 'N', 0, u, y1, .02, dh - w / 2, .05, { sink: th / 2 + .01 }); }
                f.D.tile('Подоконник', 'stone', 'N', 0, u, y1 - .12, w + .25, .12, .2, { sink: .05 }); continue; }
              if (b.m === 'wood') { f.D.window('N', 0, u, y1, y2, w, out ? pick(['open', 'one', 'hang']) : 'frame'); continue; }
              f.D.tile('Подоконник', 'slab', 'N', 0, u, y1 - .1, w + .3, .1, .18, { sink: .04, roll: J(1) }); f.D.tile('Перемычка', 'slab', 'N', 0, u, y2, w + .5, .3, .1, { sink: .04, roll: J(.8) });
              if (out) { if (chance(.5)) for (let k = 0; k < Math.round(w / .16); k++) f.D.tile('Прут решётки', 'iron', 'N', 0, u - w / 2 + (k + .5) * w / Math.round(w / .16), y1, .025, dh, .025, { sink: th / 2 - .06 }); else f.D.window('N', 0, u, y1, y2, w, pick(['open', 'shut', 'one'])); }
            } else {   // дверь: полотно распахнуто внутрь и лежит вдоль стены
              const hl = dh - (b.m === 'wood' ? 0 : w * .15) - .05, leaf = (u0, dir) => { const lw = w / (w > 1.5 ? 2 : 1);
                if (![.3, .7].every(k => free(...[0, 2].map(i => f.F.pt(u0 + dir * (lw * k), 0, .25)[i]), .05))) return;
                f.D.tile('Полотно двери', 'planks', 'N', 0, u0 + dir * lw / 2, y1 + .03, lw - .04, hl, .06, { sink: -.06 });
                for (const yy of [.35, hl - .45]) f.D.tile('Навеска', 'iron', 'N', 0, u0 + dir * lw * .42, y1 + yy, lw * .8, .07, .02, { sink: -.12 });
                f.D.tile('Кольцо', 'iron', 'N', 0, u0 + dir * (lw - .15), y1 + 1.05, .12, .12, .02, { sink: -.12 }); };
              if (!out) { leaf(u - w / 2 - .02, -1); if (w > 1.5) leaf(u + w / 2 + .02, 1); }
              if (b.m === 'wood') f.D.doorFrame('N', 0, u, { y: y1, w, h: dh }); }
            if (sill === 0 && side === 1) f.D.tile('Порог', 'slab', 'N', 0, u, y1, w + .1, .05, th + .1, { sink: th / 2 + .05, roll: J(.6) });
          } } } }

    // ---------- крыши: черепица по одной, конёк, причелины, концы стропил; щипцы кладкой или досками ----------
    for (const z of Z) for (const b of z.b || []) { const y0 = b.y || 0, H = b.h + y0, open = b.top === 'open';
      for (const [q, rise, no = []] of b.roofs || (b.g ? [[(b.gq || [0, 1, 2, 3]).map(i => b.p[i]), b.g]] : [])) {
        const y = H + (open ? 0 : .3), ln = i => Math.hypot(q[(i + 1) % 4][0] - q[i][0], q[(i + 1) % 4][1] - q[i][1]), k = ln(0) + ln(2) <= ln(1) + ln(3) ? 0 : 1;
        const c = q.reduce((s, p) => [s[0] + p[0] / 4, s[1] + p[1] / 4], [0, 0]), base = [0, 1, 2, 3].map(i => q[(i + k) % 4]), ex = base.map(p => [p[0] + (p[0] - c[0]) * .08, p[1] + (p[1] - c[1]) * .08]);
        const V = (p, h) => [p[0], y + h, p[1]], md = (a, bb) => [(a[0] + bb[0]) / 2, (a[1] + bb[1]) / 2], m1 = V(md(ex[0], ex[1]), rise), m2 = V(md(ex[2], ex[3]), rise);
        const slate = b.m === 'lime', sm = slate ? 'slate' : 'shake', expo = slate ? .24 : .27;
        for (const [E0, E1, R0, R1] of [[V(ex[1], 0), V(ex[2], 0), m1, m2], [V(ex[3], 0), V(ex[0], 0), m2, m1]]) {
          const Uv = norm(add(E1, mul(E0, -1))), Le = len(add(E1, mul(E0, -1))), S0 = add(R0, mul(E0, -1)), Ls = len(S0), Sv = norm(S0); let Nv = norm(cross(Uv, Sv)); if (Nv[1] < 0) Nv = mul(Nv, -1);
          const north = Nv[2] < -.2, tl = 4 * DEG;
          for (let s = -.02, row = 0; s < Ls - .06; s += expo, row++) { const sl = Math.min(expo * 1.9, Ls - s + .04);
            for (let u = -R(0, .2); u < Le;) { const w = slate ? R(.26, .4) : R(.2, .36), uc = Math.max(0, u) + (Math.min(Le, u + w) - Math.max(0, u)) / 2, ww = Math.min(Le, u + w) - Math.max(0, u) - .015; u += w;
              if (ww < .06 || chance(.022)) continue;
              let ss = s, X = Uv, Zs = add(mul(Sv, Math.cos(tl)), mul(Nv, -Math.sin(tl))), Ys = add(mul(Nv, Math.cos(tl)), mul(Sv, Math.sin(tl)));
              if (chance(.02)) { ss -= R(.05, .12); const a = J(8) * DEG; X = add(mul(Uv, Math.cos(a)), mul(Zs, Math.sin(a))); Zs = cross(X, Ys); if (dot(Zs, Sv) < 0) Zs = mul(Zs, -1); }
              const P0 = add(add(add(E0, mul(Uv, uc)), mul(Sv, ss + sl / 2)), mul(Nv, .012 + Math.sin(tl) * sl / 2));
              TONE = chance(.04) ? 1.35 : 1; piece(sm, P0, ww, .025, sl, X, Ys, Zs); TONE = 1;
              if (chance((north ? .1 : .035) * (row < 4 ? 1.6 : 1))) piece('moss', add(P0, mul(Ys, .024)), ww * R(.5, .9), R(.015, .03), sl * R(.4, .7), X, Ys, Zs, true); } }
          // конёк, свес и концы стропил
          piece(slate ? 'lead' : 'timber', add(add(mul(add(R0, R1), .5), mul(Sv, -.2)), mul(Nv, .05)), Math.max(.1, len(add(R1, mul(R0, -1)))), .04, .26, norm(add(R1, mul(R0, -1))), Nv, Sv);
          beam('timber', add(E0, mul(Nv, -.08)), add(E1, mul(Nv, -.08)), .05, .2);
          for (let u = .3; u < Le - .2; u += .62) { const a = add(add(E0, mul(Uv, u)), mul(Nv, -.1)); beam('timber', a, add(a, mul(Sv, Math.min(1.2, Ls))), .09, .13); }
          if (open) for (let u = .3; u < Le - .2; u += .62) { const a = add(add(E0, mul(Uv, u)), mul(Nv, -.16)); beam('timber', add(a, mul(Sv, 1.2)), add(a, mul(Sv, Ls - .2)), .1, .15); }
        }
        // причелины по наклонным краям щипцов
        for (const [a, bb] of [[V(ex[0], 0), m1], [V(ex[1], 0), m1], [V(ex[2], 0), m2], [V(ex[3], 0), m2]]) beam('timber', add(a, [0, .02, 0]), add(bb, [0, .06, 0]), .05, .24);
        // щипцы: треугольник над стеной, снаружи всегда, изнутри — только под открытой кровлей
        for (const [A, Bp] of [[base[0], base[1]], [base[2], base[3]]].filter((e, i) => !no.includes(i))) { const tt = norm([Bp[0] - A[0], Bp[1] - A[1]]); let nO = [tt[1], -tt[0]]; const mdl = md(A, Bp);
          if (inPoly(mdl[0] + nO[0] * .5, mdl[1] + nO[1] * .5, b.p)) nO = mul(nO, -1);
          for (const N of open ? [nO, mul(nO, -1)] : [nO]) { const off = (b.m === 'wood' ? .02 : .18), o1 = [A[0] + N[0] * off, A[1] + N[1] * off], o2 = [Bp[0] + N[0] * off, Bp[1] + N[1] * off];
            if (!inPoly(md(o1, o2)[0] + N[0] * .4, md(o1, o2)[1] + N[1] * .4, P)) continue;
            const f = faceOf(o1, o2, N, 0), Lh = f.L / 2, clip = (u, yy) => yy - y <= rise * (1 - Math.abs(u - Lh) / Lh) - .04;
            if (b.m === 'lime') plaster(f, y, y + rise, { clip }); else if (b.m === 'wood' || b.w.includes('t')) boardsOn(f, y, y + rise, { clip, posts: false }); else course(f, y, y + rise, { clip }); } }
      } }
    // кровля апсиды (b.cone): сланец рядами по каждому скату веера, свинец по рёбрам, карнизный брус, под открытой кровлей стропила сходятся к вершине
    for (const z of Z) for (const b of z.b || []) if (b.cone) { const [A2, q, rise] = b.cone, y = b.h + (b.y || 0) + (b.top === 'open' ? 0 : .3), Ap = [A2[0], y + rise, A2[1]], tl = 4 * DEG;
      q.slice(1).forEach((p1, i) => { const E0 = [q[i][0], y, q[i][1]], E1 = [p1[0], y, p1[1]], Uv = norm(add(E1, mul(E0, -1))), Le = len(add(E1, mul(E0, -1))), toA = add(Ap, mul(E0, -1));
        const Sv = norm(add(toA, mul(Uv, -dot(toA, Uv)))), Ls = dot(toA, Sv), uA = dot(toA, Uv); let Nv = norm(cross(Uv, Sv)); if (Nv[1] < 0) Nv = mul(Nv, -1);
        const Zs = add(mul(Sv, Math.cos(tl)), mul(Nv, -Math.sin(tl))), Ys = add(mul(Nv, Math.cos(tl)), mul(Sv, Math.sin(tl)));
        for (let s = -.02; s < Ls - .08; s += .24) { const sl = Math.min(.46, Ls - s + .04), t = Math.min(1, (s + sl / 2) / Ls), lo = uA * t, hi = Le + (uA - Le) * t;
          for (let u = lo - R(0, .2); u < hi;) { const w = R(.26, .4), a = Math.max(lo, u), c = Math.min(hi, u + w), ww = c - a - .015; u += w;
            if (ww < .06 || chance(.022)) continue;
            const P0 = add(add(add(E0, mul(Uv, (a + c) / 2)), mul(Sv, s + sl / 2)), mul(Nv, .012 + Math.sin(tl) * sl / 2));
            TONE = chance(.04) ? 1.35 : 1; piece('slate', P0, ww, .025, sl, Uv, Ys, Zs); TONE = 1;
            if (chance(.06)) piece('moss', add(P0, mul(Ys, .024)), ww * R(.5, .9), R(.015, .03), sl * R(.4, .7), Uv, Ys, Zs, true); } }
        if (i < q.length - 2) beam('lead', add(E1, mul(Nv, .04)), add(Ap, mul(Nv, .04)), .24, .05);
        beam('timber', add(E0, mul(Nv, -.08)), add(E1, mul(Nv, -.08)), .05, .2);
        if (b.top === 'open') for (let u = .3; u < Le - .1; u += .62) { const a = add(add(E0, mul(Uv, u)), mul(Nv, -.16)); beam('timber', a, add(Ap, mul(Nv, -.16)), .1, .15); } }); }
    ctx.M.shingle.color.set(0x2a241e);
    // потолок под закрытой крышей: доски по низу плиты, поперёк длинной стороны дома
    for (const z of Z) for (const b of z.b || []) { if (z.id === 'B' || b.top) continue; const Fr = [FK, FC, FS, FQ, FE, FF, FG, FH].find(F => F.poly === b.p); if (!Fr) continue;
      const L = inFrame(Fr), uv = b.p.map(p => Fr.q(...p)), us = uv.map(p => p[0]), vs = uv.map(p => p[1]), H = b.h + (b.y || 0), along = Math.max(...us) - Math.min(...us) < Math.max(...vs) - Math.min(...vs) ? 'x' : 'z';
      L.D.deck(Math.min(...us) + .05, -Math.max(...vs) + .05, Math.max(...us) - .05, -Math.min(...vs) - .05, H - .04, { along, bw: .26, wear: .6 }); }
    // скальный потолок (top: 'rock'): выступы породы снизу, кое-где сочится вода
    for (const z of Z) for (const b of z.b || []) if (b.top === 'rock') { const H = b.h + (b.y || 0), xs = b.p.map(p => p[0]), zs = b.p.map(p => p[1]);
      for (let x = Math.min(...xs) + .4; x < Math.max(...xs); x += .9) for (let q = Math.min(...zs) + .4; q < Math.max(...zs); q += .9) { const px = x + J(.35), pz = q + J(.35);
        if (!inPoly(px, pz, b.p) || dPoly(px, pz, b.p) < .4) continue; const k = R(.4, 1.1), qq = new T.Quaternion().setFromEuler(new T.Euler(R(0, 6.3), R(0, 6.3), R(0, 6.3))), ax = [[1, 0, 0], [0, 1, 0], [0, 0, 1]].map(v => qrot([qq.x, qq.y, qq.z, qq.w], v));
        TONE = R(.8, 1.1); piece('crag', add([px, H + k * .15, pz], mul(ax[1], -k * .4)), k * R(.8, 1.4), k * .8, k * R(.8, 1.3), ...ax); TONE = 1; } }

    // ---------- полы домов: плиты вперевязку по рамке дома, доски, земля, солома ----------
    const FRAMES = [FK, FC, FS, FQ, FE, FF, FG, FH], frameFor = p => p === DP || p === DT ? FD : p === AH ? fr() : FRAMES.find(F => F.poly === p);
    const pave = (Fr, poly, y, { m = 'slab', rh = [.5, .75], worn = 0 } = {}) => {
      const L = inFrame(Fr), uv = poly.map(p => Fr.q(...p)), [u0, v0, u1, v1] = [Math.min(...uv.map(p => p[0])), Math.min(...uv.map(p => p[1])), Math.max(...uv.map(p => p[0])), Math.max(...uv.map(p => p[1]))];
      const ins = (u, v) => { const [x, z] = Fr.p(u, v); return inPoly(x, z, poly) && dPoly(x, z, poly) > .04; };
      for (let v = v0; v < v1 - .1;) { const h = R(...rh);
        for (let u = u0 - R(0, .4); u < u1;) { const w = R(.55, 1.05), uc = u + w / 2, vc = v + h / 2; u += w;
          if (![[-1, -1], [1, -1], [1, 1], [-1, 1]].every(([a, b]) => ins(uc + a * (w / 2 - .02), vc + b * (h / 2 - .02)))) { if (ins(uc, vc)) L.put(m, uc, y - .03, vc, Math.min(w, .45), R(.04, .055), Math.min(h, .45), { ry: R(0, 90) }); continue; }
          const roll = rnd(); TONE = R(.85, 1.1);
          if (roll < .015) L.put('dirt', uc, y - .005, vc, w - .03, .012, h - .03);                                            // выбита: земля в гнезде
          else if (roll < .05) { const c = R(.35, .65) * w; L.put(m, uc - w / 2 + c / 2, y - .035, vc, c - .02, .055, h - .025, { roll: J(2) }); L.put(m, uc + c / 2, y - .045, vc, w - c - .02, .055, h - .025, { pitch: J(2.5) }); }
          else L.put(m, uc, y - (roll > .9 ? R(.01, .035) : .03), vc, w - R(.018, .035), R(.045, .06), h - R(.018, .03), { ry: J(1.2), roll: J(roll > .94 ? 2.5 : .8), pitch: J(roll > .94 ? 2.5 : .8) });
          TONE = 1; }
        v += h; }
    };
    for (const z of Z) for (const b of z.b || []) { if (z.id === 'B') continue;
      const Fr = frameFor(b.p), y = (b.y || 0) + .015; if (!Fr) continue;
      if (b.fl === 'flag') pave(Fr, b.p, y, { m: b.m === 'lime' ? 'stone' : 'slab' });
      else if (b.fl === 'planks') { const L = inFrame(Fr), uv = b.p.map(p => Fr.q(...p)), us = uv.map(p => p[0]), vs = uv.map(p => p[1]); L.D.deck(Math.min(...us) + .03, -Math.max(...vs) + .03, Math.max(...us) - .03, -Math.min(...vs) - .03, y - .01, { along: 'x', bw: .24, wear: 1.2 }); }
      else { const L = inFrame(Fr), uv = b.p.map(p => Fr.q(...p)), us = uv.map(p => p[0]), vs = uv.map(p => p[1]);
        for (let u = Math.min(...us) + .3; u < Math.max(...us) - .2; u += .55) for (let v = Math.min(...vs) + .3; v < Math.max(...vs) - .2; v += .55) { const uu = u + J(.25), vv = v + J(.25), r = rnd();
          if (b.fl === 'straw') { for (let i = 0, n = Math.round(R(3, 9)); i < n; i++) L.put('straw', uu + J(.3), y, vv + J(.3), .012, .01, R(.15, .35), { ry: R(0, 180), pitch: J(6) }); }
          else if (z.id === 'E' && r < .5) L.put(chance(.5) ? 'sand' : 'dirt', uu, y - .006, vv, R(.03, .07), .012, R(.3, .8), { ry: R(0, 180) });
          else if (r < .3) L.put(z.id === 'C' ? 'soot' : 'pebble', uu, y - .01, vv, R(.04, .1), R(.02, .04), R(.04, .09), { ry: R(0, 180), pitch: J(20), roll: J(20) });
          } } }

    // ---------- двор: булыжник навыпуск, грязь, мох и трава к стенам и воде, края троп, водосток ----------
    const paths = PATHS.map(s => s.split(' ').map(q => q.split(',').map(Number))), dPath = (x, z) => paths.reduce((m, l) => Math.min(m, dLine(x, z, l)), 1e9);
    const nearWall = (x, z) => Math.min(dRock(x, z), ...homes.map(b => dPoly(x, z, b.p)), dPoly(x, z, P));
    const tuft = (x, z, y = 0, n = 7, m = 'grass') => { for (let i = 0; i < n; i++) put(m, x + J(.12), y - .01, z + J(.12), R(.01, .02), R(.07, .24), .02, { ry: R(0, 180), pitch: J(28), roll: J(28) }); };
    for (let x = -2; x < 87; x += .8) for (let z = 8; z < 66; z += .8) { const px = x + J(.35), pz = z + J(.35);
      if (!inPoly(px, pz, P) || inHouse(px, pz) || inPoly(px, pz, ROCK) || inPoly(px, pz, FURO) || dPoly(px, pz, P) < .5) continue;
      const wet = damp(px, 0, pz), dw = nearWall(px, pz), dp = dPath(px, pz), r = rnd();
      if (inBox([px, .03, pz])) continue;
      if (dp < .75) continue;
      if (r < .07) { TONE = R(.85, 1.2); put('stone', px, -.03, pz, R(.16, .26), R(.05, .07), R(.14, .24), { ry: R(0, 180), pitch: J(5), roll: J(5) }); TONE = 1; }
      
      else if (dw < .7 && r < .07 + wet * .2) W.patch(px, -pz, R(.12, .3), { y: .004, n: 3 });
      else if (wet > .45 && r < .5) put('wet', px, .002, pz, R(.4, 1.1), .008, R(.3, .8), { ry: R(0, 180), round: true });
      if (dw < 1.2 && chance(.35 * (1.3 - dw))) tuft(px, pz); }
    scene.traverse(o => { if (o.isMesh && o.material === M.earth && o.geometry.type === 'BoxGeometry' && o.geometry.parameters.height < .02) o.visible = false; });
    paths.forEach(l => l.reduce((a, b) => { const L = Math.hypot(b[0] - a[0], b[1] - a[1]), t = [(b[0] - a[0]) / L, (b[1] - a[1]) / L], ry = Math.atan2(t[0], -t[1]) / DEG;
      for (let s = 0; s < L - .2;) { const h = R(.45, .7), cut = R(-.25, .25); s += h;
        for (const [o, w] of [[-.65, .65 + cut], [cut, .65 - cut]]) { const c = o + w / 2, x = a[0] + t[0] * (s - h / 2) - t[1] * c, z = a[1] + t[1] * (s - h / 2) + t[0] * c, roll = rnd();
          if (inHouse(x, z) || inBox([x, .05, z]) || inPoly(x, z, FURO) || roll < .04) continue;
          TONE = R(.82, 1.12); put('slab', x, -.02, z, h - R(.025, .04), R(.045, .06), w - R(.025, .04), { ry: ry + 90 + J(2.5), roll: J(roll > .9 ? 2.5 : .7), pitch: J(roll > .9 ? 2.5 : .7) }); TONE = 1;
          if (chance(damp(x, 0, z) * .5)) put('moss', x + t[0] * h / 2, .015, z + t[1] * h / 2, R(.15, .4), .012, .05, { ry: ry + 90 + J(10) }); } }
      return b; }));
    gut.reduce((a, b) => { const L = Math.hypot(b[0] - a[0], b[1] - a[1]), t = [(b[0] - a[0]) / L, (b[1] - a[1]) / L], ry = Math.atan2(t[0], -t[1]) / DEG;
      for (let s = 0; s < L - .2; s += .46) { const p = [a[0] + t[0] * (s + .23), a[1] + t[1] * (s + .23)];
        for (const k of [-1, 1]) put('slab', p[0] - t[1] * k * .31, -.03, p[1] + t[0] * k * .31, .14, R(.08, .11), .43, { ry: ry + J(2), roll: J(2) });
        TONE = R(.4, .6); put('slab', p[0], .02, p[1], .48, .035, .44, { ry: ry + J(2), roll: J(1.5) }); TONE = 1; put('wet', p[0], .056, p[1], .14, .004, .46, { ry }); if (chance(.3)) W.patch(p[0] + J(.2), -p[1], R(.15, .3), { y: .02, n: 2 }); }
      return b; });

    // ---------- скала: глыбы у подошвы, рёбра по склону, осыпь, мох; выше — валуны по всей горе ----------
    /// глыба по склону: ось Y — нормаль горы, тело наполовину в земле, поворот вокруг нормали случайный
    const onSlope = (x, z, w, h, d, sink = .55) => { const g = ground(x, z), n = norm([ground(x - .6, z) - ground(x + .6, z), 1.2, ground(x, z - .6) - ground(x, z + .6)]), a = R(0, 6.283);
      let X = norm(cross(n, [Math.cos(a), 0, Math.sin(a)])); const Zv = cross(X, n); piece('crag', add([x, g, z], mul(n, -h * sink)), w, h, d, X, n, Zv); return [g, n]; };
    const lump = (x, z, k, m = 'rock') => { const g = ground(x, z); if (Math.hypot(ground(x + .7, z) - ground(x - .7, z), ground(x, z + .7) - ground(x, z - .7)) > 1.4) return; const q = new T.Quaternion().setFromEuler(new T.Euler(R(0, 6.3), R(0, 6.3), R(0, 6.3))), ax = [[1, 0, 0], [0, 1, 0], [0, 0, 1]].map(v => qrot([q.x, q.y, q.z, q.w], v)), sz = [k * R(.8, 1.5), k * R(.6, 1.1), k * R(.8, 1.4)];
      TONE = R(.85, 1.1); piece('crag', add([x, g - k * .3, z], mul(ax[1], -sz[1] / 2)), sz[0], sz[1], sz[2], ...ax); TONE = 1; };
    const near = (x, z, r) => homes.some(b => dPoly(x, z, b.p) < r || inPoly(x, z, b.p));
    for (const e of rockE) { const t = [(e.c[0] - e.a[0]) / e.L, (e.c[1] - e.a[1]) / e.L], m0 = e.at(e.L / 2); let n = [-t[1], t[0]]; if (!inPoly(m0[0] + n[0], m0[1] + n[1], P)) n = mul(n, -1);
      const ry = Math.atan2(n[0], -n[1]) / DEG;
      for (let s = R(.2, 1); s < e.L; s += R(1, 2.2)) { const p = e.at(s);
        if (near(p[0], p[1], 1.6) || inPoly(p[0], p[1], AH) || p[0] > 29 && p[0] < 52 && p[1] < 16) continue;
        const wet = damp(p[0], 0, p[1]);
        if (chance(.75)) { const k = R(.45, 1.5), x = p[0] + n[0] * R(-.3, .35), z = p[1] + n[1] * R(-.3, .35), h = k * R(.7, 1.2); put('crag', x, -k * .3, z, k * R(1, 1.7), h, k * R(.8, 1.3), { ry: R(0, 360), pitch: J(12), roll: J(12) });
          if (chance(wet + .15)) put('moss', x, h - k * .3 - .05, z, k * R(.5, .8), R(.06, .09), k * R(.4, .7), { ry: R(0, 180), round: true }); }
        if (chance(.5)) for (let i = 0, c = Math.round(R(1, 3)), d = R(.4, .9); i < c; i++, d += R(.7, 1.5)) lump(p[0] - n[0] * d + t[0] * J(.5), p[1] - n[1] * d + t[1] * J(.5), R(.7, 1.4));
        if (chance(.35)) W.rubble(p[0] + n[0] * .6, -(p[1] + n[1] * .6), R(.5, 1.1), Math.round(R(5, 12)), { m: 'rock', pile: .35 });
        if (chance(.5)) tuft(p[0] + n[0] * R(.3, .9), p[1] + n[1] * R(.3, .9)); } }
    for (let x = -14; x < 100; x += 2.2) for (let z = -24; z < 82; z += 2.2) { const px = x + J(1), pz = z + J(1);
      if (inPoly(px, pz, PT) || px > 30 && px < 51 && pz < 15) continue;
      const d = dPoly(px, pz, PT), g = ground(px, pz); if (d < 1 || d > 34 || g < .4 || !chance(.32)) continue;
      if (d < 6) lump(px, pz, R(.6, 1.2)); }
    // I9: по краю вала булыжник вывернут на ребро, на валу и по дну кратера щебень и камни; вокруг кратера выброс (больше вперёд по ходу), у подошвы валуна отколотое
    FURO.forEach((a, i) => { const b = FURO[(i + 1) % FURO.length], L = Math.hypot(b[0] - a[0], b[1] - a[1]), ry = Math.atan2(b[0] - a[0], -(b[1] - a[1])) / DEG;
      for (let s = R(0, .3); s < L; s += R(.25, .5)) { const x = a[0] + (b[0] - a[0]) * s / L + J(.15), z = a[1] + (b[1] - a[1]) * s / L + J(.15); if (inPoly(x, z, ROCK) || chance(.25)) continue;
        TONE = R(.8, 1.15); put('stone', x, -.12, z, R(.18, .3), R(.06, .09), R(.16, .26), { ry: ry + J(30), pitch: J(55), roll: J(55) }); TONE = 1; } });
    const fx = FURO.map(p => p[0]), fz = FURO.map(p => p[1]), onTrack = (x, z) => [TRACK, SIDING].some(s => dLine(x, z, s.split(' ').map(q => q.split(',').map(Number))) < 1.2);
    for (let x = Math.min(...fx); x < Math.max(...fx); x += .5) for (let z = Math.min(...fz); z < Math.max(...fz); z += .5) { const px = x + J(.25), pz = z + J(.25); if (!inPoly(px, pz, FURO) || inPoly(px, pz, ROCK)) continue;
      const [r, w, d] = furAt(px, pz), y = furY(px, pz), k = d > .5 ? 1.4 : 1;
      if (chance(.22)) { TONE = R(.75, 1.1); put(chance(.5) ? 'crag' : 'stone', px, y - .06, pz, R(.12, .4) * k, R(.08, .25) * k, R(.12, .35) * k, { ry: R(0, 360), pitch: J(30), roll: J(30) }); TONE = 1; }
      else if (chance(.25)) put('pebble', px, y - .01, pz, R(.05, .12), R(.03, .05), R(.05, .1), { ry: R(0, 180), pitch: J(20), roll: J(20) });
      if (r < w * .6 && d > .5 && chance(.06)) { const s = R(.35, .7); put('crag', px, y - s * .35, pz, s * R(1, 1.5), s, s * R(.8, 1.3), { ry: R(0, 360), pitch: J(15), roll: J(15) }); } }
    /// камень на мощении у I9: не в доме, не на колее, не в постаменте и не в самом валуне
    const debris = (x, z, s, tone) => { if (inHouse(x, z) || onTrack(x, z) || inBox([x, .05, z]) || inPoly(x, z, ROCK) || inPoly(x, z, FURO)) return;
      TONE = tone; put(chance(.85) ? 'crag' : 'stone', x, -s * .3, z, s * R(.9, 1.5), s * R(.5, .9), s * R(.7, 1.2), { ry: R(0, 360), pitch: J(25), roll: J(25) }); TONE = 1; };
    { const [cx, cz, w] = FUR[0], fw = [-.36, .93];
      for (let i = 0; i < 90; i++) { const a = R(0, 6.283), dir = [Math.cos(a), Math.sin(a)], f = 1 + Math.max(0, dir[0] * fw[0] + dir[1] * fw[1]) * 1.4, rr = w * (1 + FRIM) + R(0, 1) ** 1.6 * 4.5 * f;
        debris(cx + dir[0] * rr, cz + dir[1] * rr, R(.08, .32) * (rr < w * 2.2 ? 1.3 : 1), R(.8, 1.2)); }
      ROCK.forEach((p, i) => { const n = [p[0] - MB[0], p[1] - MB[2]], l = Math.hypot(...n);
        for (let k = 0, c = Math.round(R(1, 3)); k < c; k++) { const o = R(.15, 1.6) ** 1.3; debris(p[0] + n[0] / l * o + J(.3), p[1] + n[1] / l * o + J(.3), R(.12, .5), R(.85, 1.25)); } }); }

    // ---------- окрестности: голые деревья за южной стеной (кроны над стеной видно со двора), снег на вершинах, туман у вершин, вороны ----------
    const perch = [], twig = (a, b, r) => { const Y = norm(add(b, mul(a, -1))), X = Math.abs(Y[1]) > .98 ? [1, 0, 0] : norm(cross(Y, [0, 1, 0])), Zv = cross(X, Y), L = len(add(b, mul(a, -1)));
      piece('bark', a, r * 2, L + (r > .045 ? r * .5 : 0), r * 2, X, Y, Zv, r > .045); };
    const bend = (d, a) => { const b1 = norm(cross(d, Math.abs(d[1]) > .9 ? [1, 0, 0] : [0, 1, 0])), b2 = cross(d, b1), f = R(0, 6.283); return norm(add(mul(d, Math.cos(a)), mul(add(mul(b1, Math.cos(f)), mul(b2, Math.sin(f))), Math.sin(a)))); };
    /// ветвь: несколько изогнутых звеньев, на конце 2–3 ветви тоньше и короче; у кончиков пучок прутьев; горизонтальные сучья — насесты ворон
    const grow = (p, d, L, r, lvl) => { const n = lvl < 2 ? 3 : lvl < 4 ? 2 : 1; let q = p;
      for (let i = 0; i < n; i++) { d = norm(add(d, [J(.22), lvl ? .02 : .08, J(.22)])); const e = add(q, mul(d, L / n)); twig(q, e, r * (1 - .1 * i)); q = e; }
      if (lvl > 1 && lvl < 4 && Math.abs(d[1]) < .75) perch.push([q, d]);
      if (lvl === 5) { for (let i = 0, c = 1 + (rnd() * 2 | 0); i < c; i++) twig(q, add(q, mul(bend(d, R(.3, .8)), R(.3, .7))), .012);

        return; }
      for (let i = 0, c = lvl === 0 ? 3 : chance(.25) ? 3 : 2; i < c; i++) grow(q, norm(add(bend(d, R(.4, .85)), [0, lvl < 3 ? .25 : .1, 0])), L * R(.62, .78), r * R(.55, .68), lvl + 1);
      if (lvl < 2 && chance(.6)) grow(q, norm(add(d, [J(.1), .15, J(.1)])), L * .8, r * .72, lvl + 1); };
    // по одному дереву через ~3.6 м вдоль всей южной стены (рёбра P[31..37]), отступ от стены случайный — без рощ
    for (let i = 31; i < 38; i++) { const a = P[i], b = P[(i + 1) % P.length], L = Math.hypot(b[0] - a[0], b[1] - a[1]), t = [(b[0] - a[0]) / L, (b[1] - a[1]) / L], m = [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2];
      let n = [-t[1], t[0]]; if (inPoly(m[0] + n[0], m[1] + n[1], P)) n = mul(n, -1);
      for (let s = R(.5, 2.5); s < L; s += R(3.2, 4)) { const o = R(4, 24), px = a[0] + t[0] * s + n[0] * o + J(1), pz = a[1] + t[1] * s + n[1] * o + J(1);
        if (inPoly(px, pz, P) || dPoly(px, pz, P) < 3.5 || Math.abs(px - 43.3 - (pz - 67) * .08) < 4.5) continue;
        const g = ground(px, pz); if (g > -7) grow([px, g - .3, pz], norm([J(.12), 1, J(.12)]), R(5.2, 7), R(.3, .44), 0); } }
    // снег: выше 0.44 высоты горы, граница рвётся шумом, на отвесах только присыпка
    const Gc = ctx.ground.attributes.color, Gn = ctx.ground.attributes.normal; let top = 0; for (let i = 0; i < G.count; i++) top = Math.max(top, G.getY(i));
    // поверх побелённых вершин — шапка отдельной сеткой: светится сама и туманится вдвое слабее, иначе на сотне метров дымка делает снег серым
    const snow = new Float32Array(G.count), sP = [], sI = [], gi = ctx.ground.index.array;
    for (let i = 0; i < G.count; i++) { const h = G.getY(i) + 14 * (vn(G.getX(i) / 14, 1, G.getZ(i) / 14) - .5), s = snow[i] = Math.min(1, Math.max(0, (h - top * .44) / 8)) * Math.min(1, Math.max(.3, (Gn.getY(i) - .05) / .35));
      if (s) Gc.setXYZ(i, ...[.95, .97, 1.02].map((v, k) => Gc.array[i * 3 + k] + (v - Gc.array[i * 3 + k]) * s)); }
    Gc.needsUpdate = true;
    for (let q = 0; q < gi.length; q += 3) if (snow[gi[q]] + snow[gi[q + 1]] + snow[gi[q + 2]] > 1.1) for (let e = 0; e < 3; e++) { const i = gi[q + e]; sI.push(sP.length / 3); sP.push(G.getX(i) + Gn.getX(i) * .08, G.getY(i) + Gn.getY(i) * .08, G.getZ(i) + Gn.getZ(i) * .08); }
    { const g = new T.BufferGeometry(); g.setAttribute("position", new T.Float32BufferAttribute(sP, 3)); g.computeVertexNormals();
      const m = new T.MeshLambertMaterial({ color: 0xdfe3ea, emissive: 0x5d6068, flatShading: true }); m.onBeforeCompile = sh => sh.fragmentShader = sh.fragmentShader.replace('#include <fog_fragment>', '#ifdef USE_FOG\ngl_FragColor.rgb = mix(gl_FragColor.rgb, fogColor, .45 * smoothstep(fogNear, fogFar, vFogDepth));\n#endif');
      const sm = new T.Mesh(g, m); sm.receiveShadow = true; sm.userData.t = 'I1'; scene.add(sm); }
    // туман: мягкие клочья над верхней половиной горы, медленно плывут
    const fogT = (() => { const c = document.createElement('canvas'); c.width = c.height = 128; const g2 = c.getContext('2d');
      for (let i = 0; i < 14; i++) { const x = 64 + J(30), y = 64 + J(14), r = R(18, 40), gr = g2.createRadialGradient(x, y, 0, x, y, r); gr.addColorStop(0, 'rgba(255,255,255,.35)'); gr.addColorStop(1, 'rgba(255,255,255,0)'); g2.fillStyle = gr; g2.fillRect(0, 0, 128, 128); }

      return new T.CanvasTexture(c); })(), mist = [];
    for (let x = -30; x < 118; x += 6) for (let z = -78; z < 10; z += 6) { const px = x + J(3), pz = z + J(3), g = ground(px, pz); if (g < top * .36 || !chance(.75)) continue;
      const s = new T.Sprite(new T.SpriteMaterial({ map: fogT, color: 0xb4b7c0, transparent: true, opacity: R(.4, .7), depthWrite: false })), w = R(28, 52);
      s.scale.set(w, w * R(.35, .5), 1); s.position.set(px, g + R(3, 14), pz + R(0, 8)); scene.add(s); mist.push([s, px, R(0, 6.3)]); }
    // вороны: сидят стаями на зубцах стены, на башнях, на коньке часовни, на сучьях; хвост вниз, клюв, лапы
    const crow = (p, a, k = R(1.15, 1.35)) => { const f = [Math.cos(a), 0, Math.sin(a)], X = [-f[2], 0, f[0]], up = [0, 1, 0], t = R(15, 30) * DEG, Zb = add(mul(f, Math.cos(t)), mul(up, Math.sin(t))), Yb = add(mul(up, Math.cos(t)), mul(f, -Math.sin(t))), o = (u, v) => add(add(p, mul(f, u * k)), [0, v * k, 0]);
      piece('crow', o(0, .04), .12 * k, .13 * k, .3 * k, X, Yb, Zb); piece('crow', o(.15, .15), .085 * k, .09 * k, .1 * k, X, up, f); piece('crow', o(.22, .17), .022 * k, .028 * k, .07 * k, X, up, f);
      piece('crow', o(-.2, .07), .09 * k, .015 * k, .17 * k, X, Yb, Zb); for (const sd of [-1, 1]) piece('crow', add(o(0, 0), mul(X, .03 * sd * k)), .012, .05 * k, .012, X, up, f); };
    const WB = Z.flatMap(q => q.b || []).find(b => b.p === P), WE = edges(WB).filter(e => e.k === 'c' || e.k === 'p');
    for (let n = 0; n < 9; n++) { const e = pick(WE), s0 = R(1, e.L - 1), n2 = [-(e.c[1] - e.a[1]) / e.L, (e.c[0] - e.a[0]) / e.L];
      for (let i = 0, c = Math.round(R(3, 8)); i < c; i++) { const s = s0 + J(3.5); if (s < .3 || s > e.L - .3 || e.ops.some(o => s > o[0] - 1 && s < o[1] + 1)) continue;
        const m = .5 + Math.round((s - .5) / 1.7) * 1.7, onM = Math.abs(s - m) < .3, p = e.at(onM ? m + J(.15) : s), l = J(.2);
        crow([p[0] + n2[0] * l, onM ? WB.h + .8 : WB.h, p[1] + n2[1] * l], R(0, 6.283)); } }
    TOWERS.forEach(([x, z]) => { for (let i = 0; i < 8; i++) if (chance(.4)) crow([x + Math.cos(i * Math.PI / 4) * 2, 10.4, z + Math.sin(i * Math.PI / 4) * 2], R(0, 6.283)); });
    for (let i = 0; i < 5; i++) { const p = FD.p(4, R(1, 13)); crow([p[0], 8 + LIFT + 4.2 + .1, p[1]], FD.a + Math.PI / 2 * (chance(.5) ? 1 : -1) + J(.5)); }
    for (let i = 0; i < Math.min(14, perch.length); i++) { const [q, d] = perch.splice(rnd() * perch.length | 0, 1)[0]; crow(q, Math.atan2(d[2], d[0]) + Math.PI / 2 * (chance(.5) ? 1 : -1)); }
    // стаи в небе: кружат над деревьями за воротами, над часовней, у горы; крылья то машут, то планируют
    const flyM = new T.MeshStandardMaterial({ color: 0x141416, roughness: .8 }), BX = (w, h, d, x, y, z, par) => { const m = new T.Mesh(new T.BoxGeometry(w, h, d), flyM); m.position.set(x, y, z); par.add(m); return m; }, flocks = [], wings = [];
    [[38, 76, 18, 12, .16], [68, 40, 24, 9, -.2], [34, -16, 44, 14, .12], [10, 64, 21, 7, -.18]].forEach(([cx, cz, cy, n, w]) => { const g = new T.Group(); g.position.set(cx, cy, cz); scene.add(g); flocks.push([g, w]);
      for (let i = 0; i < n; i++) { const b = new T.Group(), r = R(4, 14), a = R(0, 6.283); b.position.set(Math.cos(a) * r, J(3), Math.sin(a) * r); b.rotation.y = w > 0 ? Math.PI - a : -a; b.rotation.z = J(.25); b.scale.setScalar(R(1.1, 1.4)); g.add(b);
        BX(.14, .12, .4, 0, 0, 0, b); BX(.1, .1, .12, 0, .03, .25, b); BX(.14, .02, .18, 0, 0, -.28, b);
        const pv = [-1, 1].map(sd => { const q = new T.Group(); q.position.x = .06 * sd; b.add(q); BX(.6, .02, .22, .3 * sd, 0, 0, q); return q; }); wings.push([...pv, R(0, 6.3), R(7, 10)]); } });
    const tA = performance.now(), anim = () => { const t = (performance.now() - tA) / 1000;
      flocks.forEach(([g, w]) => g.rotation.y = t * w);
      wings.forEach(([L, Rw, ph, k]) => { const f = Math.sin(t * .6 + ph) > -.3 ? .15 + .55 * Math.sin(t * k + ph) : .12; L.rotation.z = -f; Rw.rotation.z = f; });
      mist.forEach(([s, x0, ph]) => s.position.x = x0 + 4 * Math.sin(t * .04 + ph)); requestAnimationFrame(anim); };
    if (OUT) flocks.forEach(([g]) => scene.remove(g)); else anim();

    console.log(`[look] стены и крыши: ${count} деталей, ${(performance.now() - t0).toFixed(0)} мс`);
    ctx.detail = { piece, beam, put, inFrame, faceOf, Dof, W, R, J, chance, pick, rnd, damp, soot, ground, dRock, rockE, inBox, free, inHouse, matOf, paint, MATS, TONE: v => TONE = v, course, plaster, boardsOn, add, mul, norm, cross, dot, len };
    (ctx.more || []).forEach(fn => fn(ctx.detail, ctx));
    // сборка мешей; в выгрузке — список деталей (ctx.pieces), меши не строятся
    if (OUT) { ctx.pieces = OUT; console.log(`[look] выгрузка: ${OUT.length} деталей`);

      return; }
    let verts = 0;
    for (const [k, b] of B) { const g = new T.BufferGeometry(); g.setAttribute('position', new T.Float32BufferAttribute(b.p, 3)); g.setAttribute('normal', new T.Float32BufferAttribute(b.n, 3));
      g.setAttribute('uv', new T.Float32BufferAttribute(b.u, 2)); g.setAttribute('color', new T.Float32BufferAttribute(b.c, 3)); g.setIndex(b.p.length / 3 > 65535 ? new T.Uint32BufferAttribute(b.i, 1) : new T.Uint16BufferAttribute(b.i, 1));
      const m = new T.Mesh(g, matOf(k)); m.castShadow = !MATS[k].emissive && k !== 'glass'; m.receiveShadow = true; scene.add(m); verts += b.p.length / 3; }
    console.log(`[look] всего ${count} деталей, ${(verts / 1e6).toFixed(2)} M вершин, ${B.size} материалов, ${(performance.now() - t0).toFixed(0)} мс`);
  };
})();
