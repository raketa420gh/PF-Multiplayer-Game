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
  const main = $('#main'); main.replaceChildren(); window.scrollTo(0, 0);
  if (path.startsWith('tag/')) return tagView(path.slice(4));
  if (path.startsWith('search/')) return searchView(path.slice(7));
  if (path.startsWith('edit/') && pageById(path.slice(5))) { S.edit = path.slice(5); return pageView(pageById(S.edit)); }
  const p = pageById(path) || pageById('overview/home') || pages()[0];
  pageView(p);
  if (anchor) { const t = document.getElementById(anchor); t && setTimeout(() => t.scrollIntoView(), 0); }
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
  decorate(p, body);
  fillTags(main);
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

// ---------- edit ----------
function editView(p) { location.hash = '#/edit/' + p.id; }
function editor(p, text) {
  const ta = h('textarea', { spellcheck: 'false' }), prev = h('article', { class: 'doc preview' });
  ta.value = text;
  const draw = () => { prev.innerHTML = /\.txt$/.test(p.file) ? `<div class="plain">${MD.esc(ta.value)}</div>` : MD.render(ta.value); };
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
  draw(); ta.focus();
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
