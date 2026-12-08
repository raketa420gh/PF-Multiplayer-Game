'use strict';
// Diagram fences of the wiki → inline SVG (no libraries, works from file://). Colours: style.css, block "diagrams".
//   ```diagram    boxes in rows + arrows (routed through the gaps between rows, never across a box)
//   ```sequence   lanes + messages in time order
// Syntax with examples: content/code/diagrams.md ("Как рисовать схемы").
const Diagram = (() => {
  const CH = 0.55, FS = 12, FL = 11, LH = 16, LL = 14, PAD = 10;   // Consolas: every glyph is 0.55 em wide
  const NODE = /^([\w.]+)\s*=\s*(.*?)(?:\s+@(\w+))?$/, ARROW = /^([\w.]+)\s*(<->|-->|->|--)\s*([\w.]+)(?:\s*:\s*(.*?))?(?:\s+@(\w+))?$/;
  const esc = s => s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
  const split = s => s.split('|').map(x => x.trim());
  const width = (ls, fs = FS) => Math.ceil(Math.max(...ls.map(l => l.length)) * fs * CH);
  const cls = c => c ? ` c-${c}` : '';
  const fail = msg => { throw new Error(msg); };
  const svg = (W, H, body) => `<svg class="dg" xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${W} ${H}" width="${W}" height="${H}" role="img">${body}</svg>`;
  const size = n => Object.assign(n, { w0: width(n.text) + PAD * 2, h0: n.text.length * LH + PAD * 2 - 4 });
  // A box with its text: the first line is the title, the rest are muted.
  const box = n => `<rect class="box${cls(n.color)}" x="${n.x}" y="${n.y}" width="${n.w}" height="${n.h}" rx="4"/>` + n.text.map((l, i) =>
    `<text x="${n.x + n.w / 2}" y="${n.y + (n.h - n.text.length * LH) / 2 + 12 + i * LH}" text-anchor="middle" class="${i ? 'sub' : 't'}">${esc(l)}</text>`).join('');
  // Arrow label centred on (x, y) over a background plate, kept inside the picture.
  const label = (ls, x, y, W) => {
    if (!ls || !ls.join('')) return '';
    const w = width(ls, FL) + 8, h = ls.length * LL + 2;
    x = Math.min(Math.max(x, w / 2 + 2), W - w / 2 - 2);
    return `<rect class="lbg" x="${x - w / 2}" y="${y - h / 2}" width="${w}" height="${h}" rx="2"/>` +
      ls.map((l, i) => `<text class="lbl" x="${x}" y="${y - h / 2 + LL * (i + 1) - 3}" text-anchor="middle">${esc(l)}</text>`).join('');
  };
  const head = ([x, y], [px, py]) => {
    const dx = Math.sign(x - px), dy = Math.sign(y - py);
    return `<path class="head" d="M${x},${y}l${-dx * 8 - dy * 4},${-dy * 8 - dx * 4}l${dy * 8},${dx * 8}z"/>`;
  };
  const line = (p, op, color) => `<g class="ar${cls(color)}"><path class="ln${op === '-->' ? ' dash' : ''}" d="M${p.map(q => q.join(',')).join('L')}"/>` +
    (op !== '--' ? head(p[p.length - 1], p[p.length - 2]) : '') + (op === '<->' ? head(p[0], p[1]) : '') + '</g>';

  function grid(src) {
    const nodes = {}, rows = [], arrows = [];
    let gx = 34, gy = 46, m;
    for (const l of src) {
      if ((m = /^gap\s+(\d+)(?:\s+(\d+))?$/.exec(l))) { gx = +m[1]; gy = +(m[2] || gy); }
      else if ((m = /^row(?:\s+([^:]+))?:(.*)$/.exec(l))) rows.push({ cap: (m[1] || '').trim().toUpperCase(), cells: m[2].split(',').map(c => c.trim()), nodes: [] });
      else if ((m = ARROW.exec(l))) arrows.push({ a: m[1], op: m[2], b: m[3], text: m[4] ? split(m[4]) : null, color: m[5] });
      else if ((m = NODE.exec(l))) nodes[m[1]] = { text: split(m[2]), color: m[3] };
      else fail('непонятная строка: ' + l);
    }
    if (!rows.length) fail('нет ни одной строки «row: a, b, c»');
    let cols = 0;
    rows.forEach((row, r) => {
      let c = 0;
      for (const cell of row.cells) {
        const k = cell === '.' ? null : /^([\w.]+)(?:\*(\d+))?$/.exec(cell) || fail('непонятная ячейка: ' + cell), span = k ? +(k[2] || 1) : 1;
        if (k) {
          const n = nodes[k[1]] || (nodes[k[1]] = { text: [k[1]] });
          if (n.r != null) fail('блок стоит дважды: ' + k[1]);
          row.nodes.push(size(Object.assign(n, { id: k[1], r, c0: c, c1: c + span - 1 })));
        }
        c += span;
      }
      cols = Math.max(cols, c);
    });
    const N = id => nodes[id] && nodes[id].r != null ? nodes[id] : fail('блок не стоит ни в одной row: ' + id);
    const beside = (p, q) => p.r === q.r && !rows[p.r].nodes.some(n => n.c0 > Math.min(p.c1, q.c1) && n.c1 < Math.max(p.c0, q.c0));
    const A = arrows.map(a => ({ ...a, p: N(a.a), q: N(a.b) }));
    A.forEach(a => { if (a.p === a.q) fail('стрелка в себя: ' + a.a); if (a.text && beside(a.p, a.q)) gx = Math.max(gx, width(a.text, FL) + 18); });

    // Columns are shared by every row: a column is as wide as its widest one-cell box; a spanning box widens its columns.
    const cw = Array(cols).fill(0), all = rows.flatMap(r => r.nodes), cx = [];
    all.filter(n => n.c0 === n.c1).forEach(n => { cw[n.c0] = Math.max(cw[n.c0], n.w0); });
    all.filter(n => n.c0 < n.c1).forEach(n => {
      const s = n.c1 - n.c0 + 1, have = cw.slice(n.c0, n.c1 + 1).reduce((a, b) => a + b, 0) + gx * (s - 1);
      if (n.w0 > have) for (let c = n.c0; c <= n.c1; c++) cw[c] += Math.ceil((n.w0 - have) / s);
    });
    const capW = Math.max(0, ...rows.map(r => r.cap ? Math.ceil(r.cap.length * 10.5 * CH) + 22 : 0));
    cw.reduce((x, w, c) => (cx[c] = x, x + w + gx), capW + 4);
    const far = A.filter(a => !beside(a.p, a.q) && Math.abs(a.p.r - a.q.r) > 1).length;
    const right = cx[cols - 1] + cw[cols - 1], W = right + (far ? 14 + far * 10 : capW ? 10 : 4);
    let y = 12;
    rows.forEach(row => { row.h = Math.max(0, ...row.nodes.map(n => n.h0)); row.y = y; y += row.h + gy; });
    const last = rows.length - 1, H = y - gy + (A.some(a => a.p.r === last && a.q.r === last && !beside(a.p, a.q)) ? 36 : 12);
    all.forEach(n => { n.x = cx[n.c0]; n.w = cx[n.c1] + cw[n.c1] - n.x; n.y = rows[n.r].y; n.h = rows[n.r].h; n.cx = n.x + n.w / 2; n.cy = n.y + n.h / 2; n.b = n.y + n.h; });

    // Arrows: neighbours in a row — straight; adjacent rows — straight down or an elbow through the gap between the rows;
    // anything else — along the gaps and round the right edge. Lines sharing a gap are spread by `lane`.
    const used = {}, lane = k => [0, 9, -9, 18, -18, 27, -27][used[k] = (used[k] ?? -1) + 1] || 0;
    const mid = r => rows[r].y + rows[r].h + (r < last ? gy / 2 : 18);
    const lean = (p, q, part = 4, max = 40) => p.cx + Math.sign(q.cx - p.cx || 1) * Math.min(p.w / part, max);
    let lines = '', labels = '', k = 0;
    for (const a of A) {
      const { p, q } = a, t = p.r <= q.r ? p : q, u = t === p ? q : p;
      let pts, lx, ly;
      if (beside(p, q)) {
        const off = lane('h' + p.r + ':' + Math.min(p.c0, q.c0)) * 2, yy = p.cy + off, l2r = p.c0 < q.c0, half = a.text ? a.text.length * LL / 2 + 5 : 0;
        pts = [[l2r ? p.x + p.w : p.x, yy], [l2r ? q.x : q.x + q.w, yy]];
        lx = (pts[0][0] + pts[1][0]) / 2; ly = off > 0 ? yy + half : yy - half;      // a second arrow of the pair carries its label below
      } else if (u.r - t.r === 1 && Math.min(t.x + t.w, u.x + u.w) - Math.max(t.x, u.x) >= 30) {
        const x = (Math.max(t.x, u.x) + Math.min(t.x + t.w, u.x + u.w)) / 2 + lane('v' + t.id + '>' + u.id) * 1.6;
        pts = [[x, t.b], [x, u.y]]; lx = x; ly = (t.b + u.y) / 2;
      } else if (u.r - t.r <= 1) {
        const ym = mid(t.r) + lane('g' + t.r), x1 = lean(t, u), x2 = lean(u, t);
        pts = [[x1, t.b], [x1, ym], [x2, ym], [x2, u.r === t.r ? u.b : u.y]]; lx = (x1 + x2) / 2; ly = ym;
      } else {
        const xm = right + 12 + 10 * k++, y1 = mid(t.r) + lane('g' + t.r), y2 = mid(u.r - 1) + lane('g' + (u.r - 1)), x1 = lean(t, { cx: W }, 2.8, 56), x2 = lean(u, { cx: W }, 2.8, 56);
        pts = [[x1, t.b], [x1, y1], [xm, y1], [xm, y2], [x2, y2], [x2, u.y]]; lx = (x1 + xm) / 2; ly = y1;
      }
      if (t !== p) pts.reverse();
      lines += line(pts, a.op, a.color); labels += label(a.text, lx, ly, W);
    }
    const bands = rows.map(r => r.cap ? `<rect class="band" x="1" y="${r.y - 9}" width="${W - 2}" height="${r.h + 18}" rx="5"/><text class="cap" x="10" y="${r.y + r.h / 2 + 4}">${esc(r.cap)}</text>` : '').join('');
    return svg(W, H, bands + lines + all.map(box).join('') + labels);
  }

  function seq(src) {
    const lanes = [], ix = {}, steps = [];
    let m;
    for (const l of src) {
      if ((m = /^==\s*(.*?)\s*==$/.exec(l))) steps.push({ sep: m[1] });
      else if ((m = ARROW.exec(l))) steps.push({ a: m[1], b: m[3], op: m[2], text: split(m[4] || ''), color: m[5] });
      else if ((m = NODE.exec(l))) { ix[m[1]] = lanes.length; lanes.push(size({ text: split(m[2]), color: m[3] })); }
      else if ((m = /^([\w.]+)\s*:\s*(.*?)(?:\s+@(\w+))?$/.exec(l))) steps.push({ a: m[1], b: m[1], text: split(m[2]), color: m[3] });
      else fail('непонятная строка: ' + l);
    }
    if (!lanes.length) fail('нет участников «id = Название»');
    const at = id => id in ix ? ix[id] : fail('нет участника: ' + id);
    let S = Math.max(130, ...lanes.map(l => l.w0 + 14));
    steps.forEach(s => { if (s.sep == null && at(s.a) !== at(s.b)) S = Math.max(S, (width(s.text, FL) + 26) / Math.abs(at(s.a) - at(s.b))); });
    S = Math.ceil(S);
    const W = lanes.length * S + 8, X = i => 4 + S / 2 + i * S, hh = Math.max(...lanes.map(l => l.h0));
    let y = hh + 16, body = '';
    for (const s of steps) {
      if (s.sep != null) { y += 10; body += `<path class="sep" d="M4,${y}H${W - 4}"/>` + label([s.sep], W / 2, y, W); y += 18; continue; }
      const i = at(s.a), j = at(s.b), n = s.text.length;
      if (i === j) {            // a step inside one lane: a plate on its lifeline
        const w = Math.min(width(s.text, FL) + 14, W - 8), h = n * LL + 8, x = Math.min(Math.max(X(i) - w / 2, 4), W - 4 - w);
        body += `<rect class="note${cls(s.color || lanes[i].color)}" x="${x}" y="${y}" width="${w}" height="${h}" rx="3"/>` +
          s.text.map((l, k) => `<text class="lbl" x="${x + w / 2}" y="${y + 4 + LL * (k + 1) - 3}" text-anchor="middle">${esc(l)}</text>`).join('');
        y += h + 10;
      } else {                  // a message: label above its arrow
        y += n * LL + 6;
        body += line([[X(i), y], [X(j), y]], s.op, s.color) + label(s.text, (X(i) + X(j)) / 2, y - 5 - (n * LL + 2) / 2, W);
        y += 12;
      }
    }
    const H = y + 6;
    return svg(W, H, lanes.map((l, i) => `<path class="life" d="M${X(i)},${hh + 6}V${H - 4}"/>`).join('') + body +
      lanes.map((l, i) => box(Object.assign(l, { x: X(i) - l.w0 / 2, y: 6, w: l.w0, h: hh }))).join(''));
  }

  function render(kind, src) {
    try { return (kind === 'sequence' ? seq : grid)(src.map(l => l.trim()).filter(l => l && l[0] !== '#')); }
    catch (e) { return `<pre class="dg-err"><b>Схема не нарисована — ${esc(e.message)}</b>\n${esc(src.join('\n'))}</pre>`; }
  }
  return { render };
})();
