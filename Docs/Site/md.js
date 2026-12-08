// Compact markdown → HTML: headings, paragraphs, lists (nested, task boxes), tables, fences, quotes, hr, inline.
// Headings get ids (slug); task boxes carry their source line (data-line) so the app can toggle them.
'use strict';
const MD = (() => {
  const esc = s => s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
  const slug = s => {
    const dd = /^(DD-\d+)/.exec(s);
    if (dd) return dd[1].toLowerCase();
    return s.replace(/[*`_\[\]()]/g, '').trim().toLowerCase().replace(/ /g, '-').replace(/[^\p{L}\p{N}_-]/gu, '');
  };

  function inline(s) {
    const codes = [];
    s = s.replace(/`([^`]+)`/g, (_, c) => `\u0000${codes.push(esc(c)) - 1}\u0000`);
    s = esc(s)
      .replace(/!\[([^\]]*)\]\(([^)\s]+)\)/g, '<img alt="$1" src="$2">')
      .replace(/\[([^\]]+)\]\(([^)\s]+)\)/g, (_, t, h) => `<a href="${h}"${/^(https?:|\.\.\/)/.test(h) ? ' target="_blank" rel="noopener"' : ''}>${t}</a>`)
      .replace(/(^|[\s(])(https?:\/\/[^\s<)]+)/g, '$1<a href="$2" target="_blank" rel="noopener">$2</a>')
      .replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>')
      .replace(/(^|[^\w*])\*([^*\s][^*]*?)\*(?!\w)/g, '$1<em>$2</em>')
      .replace(/~~([^~]+)~~/g, '<del>$1</del>')
      .replace(/(^|[^\w#/-])(DD-\d{3})(?![\w-])/g, '$1<a class="dd" href="#/decisions/log#$2">$2</a>')
      .replace(/ {2,}$/, '');
    return s.replace(/\u0000(\d+)\u0000/g, (_, i) => `<code>${codes[i]}</code>`);
  }
  const fixDD = h => h.replace(/#(DD-\d{3})"/g, (_, d) => `#${d.toLowerCase()}"`);

  function render(src) {
    const L = src.replace(/\r/g, '').split('\n'), out = [], ids = {};
    let i = 0;
    const isBlockStart = l => /^(#{1,6} |```|>|\s*([-*+]|\d+[.)]) |\|.*\||---+\s*$|\*\*\*+\s*$)/.test(l);
    while (i < L.length) {
      const l = L[i];
      if (!l.trim()) { i++; continue; }
      let m;
      if ((m = /^(#{1,6})\s+(.*?)\s*#*$/.exec(l))) {
        let id = slug(m[2]); const n = ids[id] = (ids[id] || 0) + 1; if (n > 1) id += '-' + n;
        out.push(`<h${m[1].length} id="${id}" data-line="${i}">${inline(m[2])}</h${m[1].length}>`); i++; continue;
      }
      if ((m = /^(\s*)```\s*(\S*)/.exec(l))) {
        const buf = []; i++;
        while (i < L.length && !/^\s*```/.test(L[i])) buf.push(L[i++]);
        i++;
        // ---------- diagrams ---------- ```diagram / ```sequence fences → inline SVG (diagram.js)
        if (/^(diagram|sequence)$/.test(m[2]) && typeof Diagram !== 'undefined') { out.push(Diagram.render(m[2], buf)); continue; }
        out.push(`<pre><code${m[2] ? ` class="lang-${m[2]}"` : ''}>${esc(buf.join('\n'))}</code></pre>`); continue;
      }
      if (/^(-{3,}|\*{3,}|_{3,})\s*$/.test(l)) { out.push('<hr>'); i++; continue; }
      if (/^>/.test(l)) {
        const buf = []; while (i < L.length && /^>/.test(L[i])) buf.push(L[i++].replace(/^>\s?/, ''));
        out.push(`<blockquote>${render(buf.join('\n'))}</blockquote>`); continue;
      }
      if (/^\|.*\|\s*$/.test(l) && i + 1 < L.length && /^\|?[\s:|-]+\|[\s:|-]*$/.test(L[i + 1])) {
        const cells = r => r.trim().replace(/^\||\|$/g, '').split(/(?<!\\)\|/).map(c => inline(c.trim().replace(/\\\|/g, '|')));
        const al = L[i + 1].trim().replace(/^\||\|$/g, '').split('|').map(c => /^\s*:.*:\s*$/.test(c) ? 'center' : /:\s*$/.test(c) ? 'right' : '');
        const td = (t, c, k) => `<${t}${al[k] ? ` style="text-align:${al[k]}"` : ''}>${c}</${t}>`;
        let h = `<div class="tbl"><table><thead><tr>${cells(l).map((c, k) => td('th', c, k)).join('')}</tr></thead><tbody>`;
        i += 2;
        while (i < L.length && /^\|.*\|\s*$/.test(L[i])) h += `<tr>${cells(L[i++]).map((c, k) => td('td', c, k)).join('')}</tr>`;
        out.push(h + '</tbody></table></div>'); continue;
      }
      if (/^\s*([-*+]|\d+[.)])\s+/.test(l)) { i = list(L, i, out); continue; }
      const buf = [];
      while (i < L.length && L[i].trim() && !(buf.length && isBlockStart(L[i]))) buf.push(L[i++]);
      out.push(`<p>${buf.map(inline).join('\n')}</p>`);
    }
    return fixDD(out.join('\n'));
  }

  function list(L, i, out) {
    const ind = l => /^\s*/.exec(l)[0].replace(/\t/g, '    ').length;
    const base = ind(L[i]), ordered = /^\s*\d/.test(L[i]);
    const start = ordered ? parseInt(/\d+/.exec(L[i])[0], 10) : 1;
    let h = ordered ? `<ol${start !== 1 ? ` start="${start}"` : ''}>` : '<ul>';
    while (i < L.length) {
      const l = L[i];
      const m = /^\s*([-*+]|\d+[.)])\s+(.*)$/.exec(l);
      if (!m || ind(l) < base) break;
      if (ind(l) > base) { const sub = []; i = list(L, i, sub); h = h.replace(/<\/li>$/, '') + sub.join('') + '</li>'; continue; }
      let text = m[2], line = i; i++;
      while (i < L.length && L[i].trim() && !/^\s*([-*+]|\d+[.)])\s+/.test(L[i]) && ind(L[i]) > base && !/^\s*```/.test(L[i])) text += '\n' + L[i++].trim();
      const t = /^\[([ xX])\]\s*(.*)$/s.exec(text);
      h += t ? `<li class="task"><input type="checkbox" data-line="${line}"${t[1] !== ' ' ? ' checked' : ''}> <span>${inline(t[2])}</span></li>`
             : `<li>${text.split('\n').map(inline).join('\n')}</li>`;
      if (i < L.length && !L[i].trim() && i + 1 < L.length && (ordered ? /^\s*\d+[.)]\s+/ : /^\s*[-*+]\s+/).test(L[i + 1]) && ind(L[i + 1]) >= base) i++;
    }
    out.push(h + (ordered ? '</ol>' : '</ul>'));
    return i;
  }
  return { render, slug, esc };
})();
