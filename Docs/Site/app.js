'use strict';
// Marrowdeep dev wiki: content = markdown files listed in content/manifest.json, status tags in content/tags.json.
// Served by server.py (saves to disk) or opened as file:// (bundle.js snapshot, edits kept as browser drafts).
const MANIFEST = 'Site/content/manifest.json', TAGS = 'Site/content/tags.json', DRAFTS = 'marrowdeep-wiki-drafts';
const $ = (s, r = document) => r.querySelector(s), $$ = (s, r = document) => [...r.querySelectorAll(s)];
const B = window.SITE_BUNDLE || { files: {} };
const S = { server: false, files: B.files, manifest: B.manifest, tags: B.tags, edit: null, dirty: false };

// ---------- storage ----------
const drafts = () => JSON.parse(localStorage.getItem(DRAFTS) || '{}');
const setDrafts = d => Object.keys(d).length ? localStorage.setItem(DRAFTS, JSON.stringify(d)) : localStorage.removeItem(DRAFTS);
async function api(path, body) {
  const r = await fetch('/api/' + path, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
  if (!r.ok) throw new Error(await r.text());
}
async function save(file, text) {
  S.files[file] = text;
  if (file === MANIFEST) S.manifest = JSON.parse(text);
  if (file === TAGS) S.tags = JSON.parse(text);
  if (S.server) { try { await api('save', { file, text }); return toast('Сохранено'); } catch (e) { toast('Ошибка сохранения: ' + e.message, true); } }
  const d = drafts(); d[file] = text; setDrafts(d); banner(); toast('Сохранено в браузере');
}
const saveManifest = () => save(MANIFEST, JSON.stringify(S.manifest, null, 1));
const saveTags = () => save(TAGS, JSON.stringify(S.tags, null, 1));
async function removeFile(file) {
  delete S.files[file];
  if (S.server && file.startsWith('Site/content/')) await api('delete', { file }).catch(e => toast(e.message, true));
}

// ---------- model ----------
const pages = () => S.manifest.sections.flatMap(s => s.pages.map(p => ({ ...p, section: s })));
const pageById = id => pages().find(p => p.id === id);
const tagDef = id => S.tags.defs.find(d => d.id === id) || { id, label: id, color: '#777' };
const tagsOf = key => S.tags.items[key] || [];
function headings(text) {
  const out = [], ids = {}; let fence = false;
  (text || '').split('\n').forEach((l, line) => {
    if (/^\s*```/.test(l)) fence = !fence;
    const m = !fence && /^(#{1,6})\s+(.*?)\s*#*$/.exec(l);
    if (!m) return;
    let id = MD.slug(m[2]); const n = ids[id] = (ids[id] || 0) + 1; if (n > 1) id += '-' + n;
    out.push({ level: m[1].length, text: m[2].replace(/[*`]/g, ''), id, line });
  });
  return out;
}
const translit = s => s.toLowerCase().replace(/[а-яё]/g, c => ('a|b|v|g|d|e|zh|z|i|y|k|l|m|n|o|p|r|s|t|u|f|h|ts|ch|sh|sch||y||e|yu|ya'.split('|')[c.charCodeAt(0) - 1072] ?? (c === 'ё' ? 'e' : '')))
  .replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '') || 'page';

// ---------- ui helpers ----------
const h = (tag, attrs = {}, ...kids) => {
  const e = document.createElement(tag);
  for (const [k, v] of Object.entries(attrs)) k.startsWith('on') ? e.addEventListener(k.slice(2), v) : v != null && e.setAttribute(k, v);
  kids.flat().forEach(k => k != null && e.append(k.nodeType ? k : document.createTextNode(k)));
  return e;
};
const chip = (id, attrs = {}) => { const d = tagDef(id); return h('span', { class: 'tag', style: `--c:${d.color}`, ...attrs }, d.label); };
function toast(msg, bad) {
  const t = h('div', { class: 'toast' + (bad ? ' bad' : '') }, msg); document.body.append(t); setTimeout(() => t.remove(), 2600);
}
function banner() {
  const n = Object.keys(drafts()).length, b = $('#banner');
  b.replaceChildren(); b.hidden = S.server ? !n : false;
  if (!S.server) b.append('Сайт открыт без сервера: изменения сохраняются только в этом браузере — запусти ', h('code', {}, 'Docs/Site/start.bat'), n ? ` (черновиков: ${n})` : '');
  else if (n) b.append(`В браузере есть несохранённые на диск черновики (${n}). `,
    h('button', { onclick: pushDrafts }, 'Записать на диск'), h('button', { class: 'ghost', onclick: () => { if (confirm('Удалить черновики браузера?')) { setDrafts({}); banner(); } } }, 'Удалить'));
}
async function pushDrafts() {
  const d = drafts();
  for (const [file, text] of Object.entries(d)) {
    try { await api('save', { file, text }); delete d[file]; S.files[file] = text; } catch (e) { toast(file + ': ' + e.message, true); }
  }
  setDrafts(d); S.manifest = JSON.parse(S.files[MANIFEST]); S.tags = JSON.parse(S.files[TAGS]); banner(); nav(); route();
}

// ---------- sidebar ----------
function nav() {
  const cur = location.hash.slice(2).split('#')[0];
  const tree = $('#tree'); tree.replaceChildren();
  for (const s of S.manifest.sections) {
    const open = s.pages.some(p => p.id === cur) || s.open;
    const det = h('details', open ? { open: '' } : {},
      h('summary', {}, h('span', {}, s.title),
        h('button', { class: 'mini', title: 'Новая страница', onclick: e => { e.preventDefault(); newPage(s); } }, '+')),
      h('ul', {}, s.pages.map(p => h('li', {}, h('a', { href: '#/' + p.id, class: p.id === cur ? 'cur' : null },
        h('span', {}, p.title), h('i', { class: 'dots' }, tagsOf(p.id).map(t => h('b', { style: `background:${tagDef(t).color}`, title: tagDef(t).label })))))))
    );
    det.addEventListener('toggle', () => { s.open = det.open; });
    tree.append(det);
  }
  const counts = {};
  Object.values(S.tags.items).forEach(ts => ts.forEach(t => counts[t] = (counts[t] || 0) + 1));
  $('#tagnav').replaceChildren(...S.tags.defs.filter(d => counts[d.id]).map(d =>
    h('a', { href: '#/tag/' + d.id }, chip(d.id), h('span', { class: 'n' }, counts[d.id]))));
}

// ---------- routing ----------
window.addEventListener('hashchange', () => { if (S.dirty && !confirm('Есть несохранённые правки. Уйти?')) return; S.dirty = false; S.edit = null; route(); nav(); });
function route() {
  const [path, anchor] = decodeURIComponent(location.hash.slice(2)).split('#');
  const main = $('#main'); main.replaceChildren(); main.classList.remove('full'); window.scrollTo(0, 0);
  if (path.startsWith('tag/')) return tagView(path.slice(4));
  if (path.startsWith('search/')) return searchView(path.slice(7));
  if (path.startsWith('edit/') && pageById(path.slice(5))) { S.edit = path.slice(5); return pageView(pageById(S.edit)); }
  const p = pageById(path) || pageById('overview/home') || pages()[0];
  if (p.frame) return frameView(p, anchor);
  pageView(p);
  if (anchor) { const t = document.getElementById(anchor); t && setTimeout(() => t.scrollIntoView(), 0); }
}

// ---------- embedded tool (manifest page with "frame"): its own hash rides after the page id, #/<id>#<tool hash> ----------
function frameView(p, anchor) {
  const main = $('#main'), f = h('iframe', { class: 'frame', allow: 'fullscreen', src: p.frame + (anchor ? '#' + anchor : '') });
  document.title = p.title + ' — Marrowdeep';
  f.onload = () => {
    try {
      const w = f.contentWindow, sync = () => history.replaceState(null, '', '#/' + p.id + w.location.hash);
      w.addEventListener('hashchange', sync); sync();
    } catch (e) { /* file:// — адрес вики не следует за инструментом */ }
  };
  main.classList.add('full');
  main.append(h('div', { class: 'crumbs' }, h('a', { href: '#/' }, 'Marrowdeep'), ' › ', p.section.title, ' › ', h('b', {}, p.title), ' · ',
    h('a', { href: p.frame, target: '_blank' }, 'открыть отдельно'), ' · ', h('a', { href: '#/edit/' + p.id }, 'описание')), f);
}

// ---------- page ----------
function pageView(p) {
  const main = $('#main'), text = S.files[p.file] ?? '', kept = S.manifest.kept.includes(p.file);
  document.title = p.title + ' — Marrowdeep';
  main.append(
    h('div', { class: 'crumbs' }, h('a', { href: '#/' }, 'Marrowdeep'), ' › ', p.section.title, ' › ', h('b', {}, p.title)),
    h('div', { class: 'pagebar' },
      h('div', { class: 'tags', 'data-key': p.id }),
      h('div', { class: 'actions' },
        h('button', { onclick: () => editView(p) }, 'Редактировать'),
        h('button', { class: 'ghost', onclick: () => renamePage(p) }, 'Переименовать'),
        h('button', { class: 'ghost danger', onclick: () => deletePage(p) }, 'Удалить'))),
    kept ? h('div', { class: 'note' }, 'Исходный файл пайплайна: ', h('code', {}, 'Docs/' + p.file), ' — на него ссылается код/инструменты, поэтому он лежит на месте; сайт редактирует его напрямую.') : '');
  if (S.edit === p.id) return editor(p, text);
  const body = h('article', { class: 'doc' + (p.section.cards ? ' cards' : '') });
  body.innerHTML = /\.txt$/.test(p.file) ? `<div class="plain">${MD.esc(text)}</div>` : MD.render(text).replace('<p>{{статусы}}</p>', '<div id="statsum"></div>');
  if (!text.trim()) body.append(h('p', { class: 'muted' }, 'Страница пуста — нажми «Редактировать».'));
  main.append(h('div', { class: 'layout' }, body, toc(body) || ''));
  if (p.section.cards) cardify(body);
  enhance(body);
  decorate(p, body);
  fillTags(main);
  if (p.deck || p.section.deck) deckify(p, body);
  const sum = $('#statsum'); if (sum) statusSummary(sum);
}
function cardify(body) {
  let card = null;
  [...body.children].forEach(el => {
    if (el.tagName === 'H2') { card = h('section', { class: 'card' }); el.before(card); }
    else if (el.tagName === 'H1' || el.tagName === 'HR') card = null;
    if (card) card.append(el);
  });
}
function decorate(p, body) {
  $$('h2,h3', body).forEach(hd => {
    hd.append(h('span', { class: 'tags', 'data-key': `${p.id}#${hd.id}` }), h('a', { class: 'anchor', href: `#/${p.id}#${hd.id}`, title: 'Ссылка' }, '¶'));
  });
  $$('input[type=checkbox][data-line]', body).forEach(cb => cb.addEventListener('change', () => {
    const L = S.files[p.file].split('\n'), i = +cb.dataset.line;
    L[i] = L[i].replace(/\[([ xX])\]/, cb.checked ? '[x]' : '[ ]');
    save(p.file, L.join('\n'));
  }));
}
function toc(body) {
  const hs = $$('h2', body);
  if (hs.length < 3) return null;
  return h('nav', { class: 'toc' }, h('div', { class: 'cap' }, 'На странице'),
    hs.map(x => h('a', { href: '#', onclick: e => { e.preventDefault(); x.scrollIntoView(); } }, x.textContent.replace('¶', ''))));
}
function fillTags(root) {
  $$('.tags[data-key]', root).forEach(box => {
    const key = box.dataset.key;
    box.replaceChildren(...tagsOf(key).map(t => chip(t, { title: 'Клик — снять', onclick: e => { e.stopPropagation(); toggleTag(key, t); } })),
      h('button', { class: 'addtag', title: 'Статус', onclick: e => { e.stopPropagation(); tagMenu(key, e.currentTarget); } }, '+ статус'));
  });
}
function toggleTag(key, t) {
  const cur = tagsOf(key), next = cur.includes(t) ? cur.filter(x => x !== t) : [...cur, t];
  if (next.length) S.tags.items[key] = next; else delete S.tags.items[key];
  saveTags(); fillTags(document); nav();
}
function tagMenu(key, anchor) {
  $('.menu')?.remove();
  const r = anchor.getBoundingClientRect();
  const label = h('input', { placeholder: 'свой тег' }), color = h('input', { type: 'color', value: '#c9a45c' });
  const m = h('div', { class: 'menu', style: `left:${Math.min(r.left, innerWidth - 300) + scrollX}px;top:${r.bottom + scrollY + 4}px`, onclick: e => e.stopPropagation() },
    h('div', { class: 'opts' }, S.tags.defs.map(d => chip(d.id, { class: 'tag' + (tagsOf(key).includes(d.id) ? ' on' : ''), onclick: e => { toggleTag(key, d.id); e.target.classList.toggle('on'); } }))),
    h('form', { onsubmit: e => {
      e.preventDefault(); const l = label.value.trim().toUpperCase(); if (!l) return;
      let d = S.tags.defs.find(x => x.label === l);
      if (!d) S.tags.defs.push(d = { id: translit(l) + '-' + Date.now().toString(36).slice(-3), label: l, color: color.value });
      m.remove(); if (!tagsOf(key).includes(d.id)) toggleTag(key, d.id); else saveTags();
    } }, label, color, h('button', {}, 'Добавить')));
  document.body.append(m);
}
document.addEventListener('click', () => $('.menu')?.remove());

// ---------- class pages: fenced widgets + icon entries ----------
// A fenced block whose language is a key of WIDGETS is replaced by the element the widget builds from its text.
const WIDGETS = {
  // ```hex — "Name value" per line: radar of the attributes, the dashed ring is the neutral 10.
  hex(text) {
    const A = text.split('\n').map(l => /^(.+?)\s+(\d+(?:\.\d+)?)\s*$/.exec(l.trim())).filter(Boolean).map(m => [m[1], +m[2]]);
    if (A.length < 3) return null;
    const cx = 180, cy = 116, R = 76, MAX = Math.max(16, ...A.map(a => a[1])), f = n => n.toFixed(1);
    const pt = (i, v) => { const a = (-90 + i * 360 / A.length) * Math.PI / 180, r = R * v / MAX; return [cx + r * Math.cos(a), cy + r * Math.sin(a)]; };
    const ring = v => A.map((a, i) => pt(i, v ?? a[1]).map(f).join(',')).join(' ');
    const fig = h('figure', { class: 'hexagram' });
    fig.innerHTML = `<svg viewBox="0 0 360 232" role="img" aria-label="${MD.esc(A.map(a => a.join(' ')).join(', '))}">
      <polygon class="grid" points="${ring(MAX)}"/><polygon class="grid" points="${ring(5)}"/><polygon class="neutral" points="${ring(10)}"/>
      ${A.map((a, i) => { const p = pt(i, MAX); return `<line class="grid" x1="${cx}" y1="${cy}" x2="${f(p[0])}" y2="${f(p[1])}"/>`; }).join('')}
      <polygon class="shape" points="${ring()}"/>
      ${A.map((a, i) => { const p = pt(i, a[1]); return `<circle class="dot" cx="${f(p[0])}" cy="${f(p[1])}" r="2.6"/>`; }).join('')}
      ${A.map((a, i) => { const p = pt(i, MAX + 2.4), dx = p[0] - cx, dy = p[1] < cy - R ? -2 : p[1] > cy + R ? 14 : 5;
        return `<text x="${f(p[0])}" y="${f(p[1] + dy)}" text-anchor="${Math.abs(dx) < 1 ? 'middle' : dx > 0 ? 'start' : 'end'}">${MD.esc(a[0])} <tspan class="v">${a[1]}</tspan></text>`; }).join('')}
    </svg><figcaption>Гексаграмма: сумма ${A.reduce((s, a) => s + a[1], 0)}, пунктир — нейтральные 10</figcaption>`;
    return fig;
  },
  // ```track — optional caption line, then "level | text" per line; "30* | …" is a milestone.
  track(text) {
    const L = text.split('\n').map(l => l.trim()).filter(Boolean), cap = L.length && !L[0].includes('|') ? L.shift() : null;
    const steps = L.map(l => l.split('|').map(s => s.trim())).filter(s => s.length > 1);
    return h('div', { class: 'trackbox' }, cap ? h('div', { class: 'cap' }, cap) : null,
      h('ol', { class: 'track', style: `--n:${steps.length}` }, steps.map(([lvl, ...t]) =>
        h('li', { class: lvl.endsWith('*') ? 'key' : null }, h('b', {}, lvl.replace('*', '')), t.join(' | ')))));
  }
};
// Widgets, then icon entries: `![icon](path)` right under an H2/H3 turns that block (up to the next heading) into an .entry with the icon on the left.
function enhance(body) {
  $$('pre > code[class^="lang-"]', body).forEach(c => { const w = WIDGETS[c.className.slice(5)], e = w && w(c.textContent); if (e) c.parentNode.replaceWith(e); });
  $$('h2,h3', body).forEach(hd => {
    const p = hd.nextElementSibling, img = p && p.tagName === 'P' && p.firstChild?.nodeName === 'IMG' && p.firstChild.alt === 'icon' ? p.firstChild : null;
    if (!img) return;
    img.remove(); img.alt = hd.textContent;
    if (p.firstChild && p.firstChild.nodeType === 3) p.firstChild.textContent = p.firstChild.textContent.replace(/^\s+/, '');
    if (!p.textContent.trim() && !p.children.length) p.remove();
    const box = h('div', { class: 'entry-body' }), e = h('section', { class: 'entry ' + hd.tagName.toLowerCase() }, img, box);
    hd.before(e);
    for (let n = hd, next; n && (n === hd || !/^(H[1-6]|HR|SECTION)$/.test(n.tagName)); n = next) { next = n.nextElementSibling; box.append(n); }
  });
  $$('h4', body).forEach(x => x.nextElementSibling?.classList.contains('entry') && x.classList.add('seclabel'));
}

// ---------- mob deck ----------
// A page (or section) with "deck": true in the manifest: every H2 block above the first `---` is a card, shown one at a time
// (roster strip, ‹ › buttons and arrow keys, the card in the URL as #/page#card); «Все» lists them, «Таблица» compares their key numbers.
// Card markdown: optional picture line `![name](assets/….png)` (no file → monogram), a line of labels split by " · " (the first one is
// the family and gives the colour), a parameter table whose **bold** rows become stat tiles, `**Label.** text` paragraphs become rows.
const DECK_HUES = ['#d28e05', '#338ced', '#00a888', '#e24d8b', '#9887ef', '#e76624'], DECK_VIEWS = { one: 'По одной', all: 'Все', table: 'Таблица' };
function deckify(p, body) {
  const cards = []; let card = null, open = true;
  [...body.children].forEach(el => {
    if (!open) return;
    if (el.tagName === 'H2') { card = h('section', { class: 'card deck-card' }); el.before(card); cards.push(card); }
    else if (card && (el.tagName === 'H1' || el.tagName === 'HR')) { open = false; return; }
    if (card) card.append(el);
  });
  if (!cards.length) return;
  const store = 'deck:' + p.id, n = cards.length, groups = [], labels = [];
  const deck = h('div', { class: 'deck' }), roster = h('div', { class: 'deck-roster' });
  cards[0].before(deck);
  const items = cards.map(card => {
    const hd = card.firstElementChild, name = [...hd.childNodes].filter(x => x.nodeType === 3 || !/tags|anchor/.test(x.className)).map(x => x.textContent).join('').trim();
    let el = hd.nextElementSibling;
    const pic = el && el.tagName === 'P' && el.children.length === 1 && el.firstElementChild.tagName === 'IMG' && !el.textContent.trim() ? el : null;
    if (pic) el = pic.nextElementSibling;
    const lead = el && el.tagName === 'P' && el.innerHTML.includes(' · ') ? el : null, badges = h('div', { class: 'deck-badges' });
    if (lead) badges.innerHTML = lead.innerHTML.split(' · ').map(b => `<span>${b}</span>`).join('');
    const group = lead ? badges.firstChild.textContent.trim() : '';
    if (group && !groups.includes(group)) groups.push(group);
    const color = group ? DECK_HUES[groups.indexOf(group) % DECK_HUES.length] : null, src = pic && pic.firstElementChild.getAttribute('src');
    const mono = name.split(/[\s/-]+/).filter(Boolean).slice(0, 2).map(w => w[0]).join('').toUpperCase();
    const face = () => h('span', { class: 'deck-face' }, mono, src ? h('img', { src, alt: '', onerror: e => e.target.remove() }) : null);
    const tiles = $$('tr', $('table', card) || h('i')).filter(tr => tr.cells.length > 1 && tr.cells[0].firstElementChild?.tagName === 'STRONG'
      && tr.cells[0].textContent === tr.cells[0].firstElementChild.textContent)
      .map(tr => ({ tr, label: tr.cells[0].textContent.trim(), full: tr.cells[1].textContent.trim(), head: tr.cells[1].textContent.trim().split(/\s+[—(]/)[0] }));
    // A row the tile shows in full is not repeated in the table of the card.
    tiles.forEach(t => t.tr.classList.toggle('tiled', t.tr.cells.length === 2 && t.full === t.head));
    tiles.forEach(t => labels.includes(t.label) || labels.push(t.label));
    $$(':scope > p', card).forEach(x => {
      const s = x.firstChild;
      if (x === lead || !s || s.nodeName !== 'STRONG' || !/[.:]$/.test(s.textContent.trim())) return;
      const rest = h('div'); while (s.nextSibling) rest.append(s.nextSibling);
      s.textContent = s.textContent.trim().replace(/[.:]$/, ''); x.classList.add('fact'); x.append(rest);
    });
    const tileBox = h('div', { class: 'deck-tiles' + (tiles.length > 4 ? ' many' : '') }), dots = h('i', { class: 'dots' });
    card.prepend(h('header', { class: 'deck-head' }, face(), h('div', {}, hd, badges)), tileBox);
    pic?.remove(); lead?.remove();
    if (color) card.style.setProperty('--c', color);
    const chip = h('button', { class: 'deck-chip', style: color ? `--c:${color}` : null, title: group ? `${name} — ${group}` : name }, face(), h('span', {}, name), dots);
    const paint = () => dots.replaceChildren(...tagsOf(`${p.id}#${hd.id}`).map(t => h('b', { style: `background:${tagDef(t).color}`, title: tagDef(t).label })));
    paint(); const box = $('.tags', hd); if (box) new MutationObserver(paint).observe(box, { childList: true });
    roster.append(chip);
    return { card, hd, id: hd.id, name, group, color, tiles, tileBox, chip };
  });
  // A thin meter under a tile when every card gives that parameter as a plain number in the same unit.
  const num = s => /^(\d+(?:[.,]\d+)?)\s*(\D*)$/.exec(s), val = m => parseFloat(m[1].replace(',', '.'));
  labels.forEach(l => {
    const own = items.map(it => it.tiles.find(t => t.label === l)).filter(Boolean), ms = own.map(t => num(t.head));
    if (own.length < 2 || !ms.every(m => m && m[2] === ms[0][2])) return;
    const max = Math.max(...ms.map(val));
    own.forEach((t, k) => { t.part = max ? val(ms[k]) / max : 0; t.max = `${max} ${ms[0][2]}`.trim(); });
  });
  items.forEach(it => it.tileBox.append(...it.tiles.map(t => h('div', { class: 'deck-tile' + (t.head.length > 9 ? ' xs' : t.head.length > 6 ? ' sm' : ''), title: t.full + (t.max ? ` · максимум среди карточек: ${t.max}` : '') },
    h('span', {}, t.label), h('b', {}, t.head), t.max ? h('i', { style: `width:${Math.round(t.part * 100)}%` }) : null))));

  const prev = h('button', { class: 'ghost deck-nav', title: 'Предыдущая (←)', onclick: () => step(-1) }), next = h('button', { class: 'ghost deck-nav', title: 'Следующая (→)', onclick: () => step(1) });
  const count = h('div', { class: 'deck-count' });
  const modes = h('div', { class: 'deck-modes' }, Object.entries(DECK_VIEWS).map(([v, t]) => h('button', { class: 'ghost', 'data-view': v, onclick: () => setView(v) }, t)));
  const bar = h('div', { class: 'deck-bar' }, prev, count, next, modes);
  // The table compares the parameters that at least two cards have.
  const cols = labels.filter(l => n < 2 || items.filter(it => it.tiles.some(t => t.label === l)).length > 1);
  const table = h('div', { class: 'tbl deck-table' }, h('table', {}, h('thead', {}, h('tr', {}, h('th', {}, 'Карточка'), cols.map(l => h('th', {}, l)))),
    h('tbody', {}, items.map((it, i) => h('tr', { title: 'Открыть карточку', onclick: e => { e.preventDefault(); setView('one'); pick(i); } },
      h('td', {}, h('b', { class: 'deck-dot', style: it.color ? `background:${it.color}` : null }), h('a', { href: `#/${p.id}#${it.id}` }, it.name), it.group ? h('small', {}, it.group) : null),
      cols.map(l => h('td', {}, it.tiles.find(t => t.label === l)?.head ?? '—')))))));
  deck.append(roster, bar, table, ...cards);

  let cur = 0, view = sessionStorage.getItem(store + ':view');
  function pick(i, quiet) {
    cur = (i + n) % n;
    items.forEach((it, k) => { it.card.classList.toggle('on', k === cur); it.chip.classList.toggle('on', k === cur); });
    prev.replaceChildren('‹', h('span', {}, items[(cur + n - 1) % n].name)); next.replaceChildren(h('span', {}, items[(cur + 1) % n].name), '›');
    count.replaceChildren(h('b', {}, `${cur + 1} / ${n}`), h('span', {}, items[cur].name));
    sessionStorage.setItem(store, items[cur].id); fit();
    if (quiet) return;
    try { history.replaceState(null, '', `#/${p.id}#${items[cur].id}`); } catch (e) { /* file:// may refuse: the card still switches */ }
    if (view === 'all') items[cur].hd.scrollIntoView(); else if (deck.getBoundingClientRect().top < 0) deck.scrollIntoView();
  }
  function setView(v) {
    view = DECK_VIEWS[v] ? v : 'one'; sessionStorage.setItem(store + ':view', view);
    deck.className = 'deck ' + view;
    $$('button', modes).forEach(b => b.classList.toggle('on', b.dataset.view === view));
    fit();
  }
  // Scroll margin of the card heading: a link to a card lands with the roster in view (one) or with the card under the sticky bar (all).
  function fit() {
    const y = e => e.getBoundingClientRect().top, it = items[cur];
    deck.style.setProperty('--deck-top', Math.round(view === 'one' ? y(it.hd) - y(deck) + 12 : y(it.hd) - y(it.card) + bar.offsetHeight + 14) + 'px');
  }
  const step = d => { if (view !== 'table') pick(cur + d); };
  deck._step = step;
  items.forEach((it, i) => it.chip.addEventListener('click', () => { if (view === 'table') setView('one'); pick(i); }));
  const find = id => id ? items.findIndex(it => it.card.querySelector('#' + CSS.escape(id))) : -1, at = find(decodeURIComponent(location.hash.slice(2)).split('#')[1]);
  setView(at >= 0 && view === 'table' ? 'one' : view);
  pick(at >= 0 ? at : Math.max(0, find(sessionStorage.getItem(store))), true);

  // The roster is the contents of the cards: the page TOC keeps only the plain sections.
  const tocEl = $('.toc', body.parentNode);
  if (tocEl) {
    const links = $$('a', tocEl); $$('h2', body).forEach((x, i) => x.closest('.deck-card') && links[i]?.remove());
    $('.cap', tocEl).after(h('a', { href: '#', onclick: e => { e.preventDefault(); deck.scrollIntoView(); } }, `Карточки · ${n}`));
  }
}
document.addEventListener('keydown', e => {
  const d = $('.deck'), dir = { ArrowLeft: -1, ArrowRight: 1 }[e.key];
  if (!d || !dir || e.altKey || e.ctrlKey || e.metaKey || e.shiftKey || /^(INPUT|TEXTAREA|SELECT)$/.test(document.activeElement?.tagName)) return;
  e.preventDefault(); d._step(dir);
});
// The editor of a deck page opens at the card that was on screen.
function deckSeek(p, ta, prev) {
  const id = (p.deck || p.section.deck) && sessionStorage.getItem('deck:' + p.id), hd = id && headings(ta.value).find(x => x.id === id);
  if (!hd) return;
  const full = ta.value, off = full.split('\n').slice(0, hd.line).join('\n').length + 1;
  ta.style.height = '0'; ta.value = full.slice(0, off); const y = ta.scrollHeight; ta.value = full; ta.style.height = '';
  ta.setSelectionRange(off, off); ta.scrollTop = y - 40;
  const t = prev.querySelector('#' + CSS.escape(id)); if (t) prev.scrollTop += t.getBoundingClientRect().top - prev.getBoundingClientRect().top - 8;
}

// ---------- edit ----------
function editView(p) { location.hash = '#/edit/' + p.id; }
function editor(p, text) {
  const ta = h('textarea', { spellcheck: 'false' }), prev = h('article', { class: 'doc preview' });
  ta.value = text;
  const draw = () => { prev.innerHTML = /\.txt$/.test(p.file) ? `<div class="plain">${MD.esc(ta.value)}</div>` : MD.render(ta.value); enhance(prev); };
  let tm; ta.addEventListener('input', () => { S.dirty = true; clearTimeout(tm); tm = setTimeout(draw, 150); });
  const done = async ok => { if (ok) await save(p.file, ta.value); S.dirty = false; S.edit = null; if (location.hash.startsWith('#/edit/')) location.hash = '#/' + p.id; else { route(); nav(); } };
  ta.addEventListener('keydown', e => {
    if (e.ctrlKey && e.key === 's') { e.preventDefault(); done(true); }
    if (e.key === 'Tab') { e.preventDefault(); ta.setRangeText('  ', ta.selectionStart, ta.selectionEnd, 'end'); }
  });
  $('#main').append(h('div', { class: 'editbar' }, h('button', { onclick: () => done(true) }, 'Сохранить (Ctrl+S)'),
    h('button', { class: 'ghost', onclick: () => (!S.dirty || confirm('Отменить правки?')) && done(false) }, 'Отмена'),
    h('span', { class: 'muted' }, 'Markdown: # заголовки, **жирный**, `код`, | таблицы |, - [ ] задачи, [ссылка](#/раздел/страница)')),
    h('div', { class: 'editor' }, ta, prev));
  draw(); ta.focus(); deckSeek(p, ta, prev);
}
async function newPage(s) {
  const title = prompt(`Новая страница в «${s.title}»:`); if (!title) return;
  let id = `${s.id}/${translit(title)}`; while (pageById(id)) id += '-2';
  const file = `Site/content/${id}.md`;
  await save(file, `# ${title}\n\n`);
  s.pages.push({ id, title, file }); await saveManifest();
  location.hash = '#/edit/' + id;
}
async function renamePage(p) {
  const title = prompt('Новое название:', p.title); if (!title || title === p.title) return;
  p.section.pages.find(x => x.id === p.id).title = title; await saveManifest(); nav(); route();
}
async function deletePage(p) {
  if (!confirm(`Удалить страницу «${p.title}»?`)) return;
  p.section.pages.splice(p.section.pages.findIndex(x => x.id === p.id), 1);
  Object.keys(S.tags.items).filter(k => k === p.id || k.startsWith(p.id + '#')).forEach(k => delete S.tags.items[k]);
  await saveManifest(); await saveTags();
  if (!S.manifest.kept.includes(p.file)) await removeFile(p.file);
  location.hash = '#/';
}
async function newSection() {
  const title = prompt('Название нового раздела:'); if (!title) return;
  let id = translit(title); while (S.manifest.sections.some(s => s.id === id)) id += '-2';
  const s = { id, title, pages: [] }; S.manifest.sections.push(s); await saveManifest(); newPage(s);
}

// ---------- tag view / search / home summary ----------
function tagItems(t) {
  const res = [];
  for (const p of pages()) {
    if (tagsOf(p.id).includes(t)) res.push({ p, hd: null });
    for (const hd of headings(S.files[p.file])) if (tagsOf(`${p.id}#${hd.id}`).includes(t)) res.push({ p, hd });
  }
  return res;
}
function tagView(t) {
  const d = tagDef(t), res = tagItems(t);
  document.title = d.label + ' — Marrowdeep';
  $('#main').append(h('div', { class: 'crumbs' }, h('a', { href: '#/' }, 'Marrowdeep'), ' › Статус'),
    h('h1', {}, chip(t), ` ${res.length}`),
    res.length ? h('ul', { class: 'results' }, res.map(({ p, hd }) => h('li', {},
      h('a', { href: `#/${p.id}${hd ? '#' + hd.id : ''}` }, hd ? hd.text : p.title),
      h('span', { class: 'muted' }, ` — ${p.section.title} › ${p.title}`)))) : h('p', { class: 'muted' }, 'Ничего не помечено.'));
}
function searchView(q) {
  const main = $('#main'), words = q.toLowerCase().split(/\s+/).filter(Boolean), res = [];
  document.title = 'Поиск — Marrowdeep';
  for (const p of pages()) {
    const text = S.files[p.file] || '', low = text.toLowerCase();
    if (!words.every(w => low.includes(w) || p.title.toLowerCase().includes(w))) continue;
    const hs = headings(text), lines = text.split('\n');
    let hits = 0;
    lines.forEach((l, i) => {
      if (hits >= 4 || !words.some(w => l.toLowerCase().includes(w))) return;
      hits++;
      const hd = [...hs].reverse().find(x => x.line <= i), all = s => words.every(w => s.toLowerCase().includes(w));
      res.push({ p, hd, line: l.replace(/^[#>\s-]+|\*\*|`|\|/g, ' ').replace(/\s+/g, ' ').trim().slice(0, 220),
        score: words.filter(w => l.toLowerCase().includes(w)).length + (all(p.title) ? 4 : 0) + (hd && all(hd.text) ? 6 : 0) + (hd && hd.line === i ? 2 : 0) });
    });
    if (!hits) res.push({ p, hd: null, line: '', score: 3 });
  }
  res.sort((a, b) => b.score - a.score);
  const mark = s => { let x = MD.esc(s); words.forEach(w => { x = x.replace(new RegExp(w.replace(/[.*+?^${}()|[\]\\]/g, '\\$&'), 'gi'), m => `<mark>${m}</mark>`); }); return x; };
  main.append(h('div', { class: 'crumbs' }, h('a', { href: '#/' }, 'Marrowdeep'), ' › Поиск'), h('h1', {}, `«${q}» — ${res.length}`));
  const ul = h('ul', { class: 'results' });
  res.slice(0, 150).forEach(({ p, hd, line }) => {
    const li = h('li', {}, h('a', { href: `#/${p.id}${hd ? '#' + hd.id : ''}` }, p.title + (hd ? ' › ' + hd.text : '')), h('span', { class: 'muted' }, ` — ${p.section.title}`));
    if (line) { const s = h('div', { class: 'snip' }); s.innerHTML = mark(line); li.append(s); }
    ul.append(li);
  });
  main.append(ul);
}
function statusSummary(box) {
  box.className = 'statsum';
  S.tags.defs.forEach(d => { const n = tagItems(d.id).length; if (n) box.append(h('a', { href: '#/tag/' + d.id }, chip(d.id), h('b', {}, n))); });
}

// ---------- boot ----------
async function boot() {
  if (location.protocol.startsWith('http')) S.server = await fetch('/api/ping').then(r => r.ok).catch(() => false);
  if (!S.server) for (const [f, t] of Object.entries(drafts())) S.files[f] = t;
  S.manifest = JSON.parse(S.files[MANIFEST]); S.tags = JSON.parse(S.files[TAGS]);
  $('#mode').textContent = S.server ? '● сервер: правки пишутся в файлы' : '○ без сервера: правки только в браузере';
  $('#mode').className = S.server ? 'mode on' : 'mode';
  let t;
  $('#q').addEventListener('input', e => { clearTimeout(t); t = setTimeout(() => { if (e.target.value.trim().length > 1) location.hash = '#/search/' + encodeURIComponent(e.target.value.trim()); }, 250); });
  $('#newsec').onclick = newSection;
  addEventListener('beforeunload', e => { if (S.dirty) e.preventDefault(); });
  banner(); nav(); route();
}
boot();
