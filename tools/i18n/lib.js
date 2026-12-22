// Analizador mínimo de literales de C# y XAML para la localización (ver README.md de esta carpeta).
const fs = require('fs'), path = require('path');
exports.root = path.resolve(__dirname, '..', '..');
const skip = new Set(['obj', 'bin', 'Bot', 'Assets']);
exports.files = (ext) => {
  const out = [];
  const walk = d => { for (const e of fs.readdirSync(d, { withFileTypes: true })) {
    if (e.isDirectory()) { if (!skip.has(e.name)) walk(path.join(d, e.name)); }
    else if (e.name.endsWith(ext)) out.push(path.join(d, e.name)); } };
  walk(path.join(exports.root, 'src', 'ArkanoBot.App')); walk(path.join(exports.root, 'src', 'ArkanoBot.Legacy'));
  return out;
};
const esc = { n: '\n', t: '\t', r: '\r', '"': '"', '\\': '\\', "'": "'", '0': '\0' };
// Lee un literal en s[i]; devuelve null o { end, text, args } (text con {0}... si es interpolado).
function literal(s, i) {
  let j = i, inter = false, verb = false;
  while (s[j] === '$' || s[j] === '@') { if (s[j] === '$') inter = true; else verb = true; j++; }
  if (s[j] !== '"') return null;
  if (s.startsWith('"""', j)) { const k = s.indexOf('"""', j + 3); return { end: k + 3, raw: true, text: '', args: [] }; }
  j++;
  let text = ''; const args = [];
  for (;;) {
    const c = s[j];
    if (c === undefined) throw new Error('literal sin cerrar');
    if (c === '"') { if (verb && s[j + 1] === '"') { text += '"'; j += 2; continue; } return { end: j + 1, text, args, inter }; }
    if (c === '\\' && !verb) {
      if (s[j + 1] === 'u') { text += String.fromCharCode(parseInt(s.substr(j + 2, 4), 16)); j += 6; continue; }
      text += esc[s[j + 1]] ?? s[j + 1]; j += 2; continue; }
    if (inter && c === '{') {
      if (s[j + 1] === '{') { text += '{{'; j += 2; continue; }
      let depth = 0, k = j + 1, colon = -1;
      for (;;) {
        const lit = /["$@]/.test(s[k]) ? literal(s, k) : null;
        if (lit) { k = lit.end; continue; }
        if (s[k] === "'" ) { k += s[k + 1] === '\\' ? 4 : 3; continue; }
        if ('([{'.includes(s[k])) depth++;
        else if (s[k] === '}' && depth === 0) break;
        else if (')]}'.includes(s[k])) depth--;
        else if (s[k] === ':' && depth === 0) { colon = k; k = s.indexOf('}', k); break; }
        k++;
      }
      const expr = s.slice(j + 1, colon < 0 ? k : colon).trim();
      text += '{' + args.length + (colon < 0 ? '' : s.slice(colon, k)) + '}';
      args.push(expr); j = k + 1; continue;
    }
    if (inter && c === '}' && s[j + 1] === '}') { text += '}}'; j += 2; continue; }
    text += c; j++;
  }
}
// Une "a" + $"b{x}" en una sola plantilla.
function merge(parts) {
  const inter = parts.some(p => p.args.length); let text = ''; const args = [];
  for (const p of parts) {
    let t = p.text;
    if (inter && !p.inter) t = t.replace(/[{}]/g, m => m + m);
    if (!inter && p.inter) t = t.replace(/\{\{/g, '{').replace(/\}\}/g, '}');
    text += t.replace(/(\{\{)|\{(\d+)/g, (m, d, n) => d ? m : '{' + (+n + args.length));
    args.push(...p.args);
  }
  return { text, args };
}
// Recorre el código y llama a fn(entry) por cada (grupo de) literal; fn devuelve el reemplazo o null.
exports.csharp = function csharp(s, fn) {
  let out = '', i = 0;
  while (i < s.length) {
    if (s.startsWith('//', i)) { const k = s.indexOf('\n', i); const e = k < 0 ? s.length : k; out += s.slice(i, e); i = e; continue; }
    if (s.startsWith('/*', i)) { const e = s.indexOf('*/', i) + 2; out += s.slice(i, e); i = e; continue; }
    if (s[i] === "'") { const m = /^'(\\u[0-9a-fA-F]{4}|\\.|[^\\])'/.exec(s.slice(i, i + 10)); if (m) { out += m[0]; i += m[0].length; continue; } }
    const first = /["$@]/.test(s[i]) ? literal(s, i) : null;
    if (!first) { out += s[i++]; continue; }
    const parts = [first]; let end = first.end;
    if (!first.raw) for (;;) {
      const m = /^\s*\+\s*(?=[$@"])/.exec(s.slice(end, end + 200)); if (!m) break;
      const n = literal(s, end + m[0].length); if (!n || n.raw) break;
      parts.push(n); end = n.end;
    }
    if (first.raw) { out += s.slice(i, end); i = end; continue; }
    const e = { ...merge(parts), before: out, after: s.slice(end, end + 40) };
    e.args = e.args.map(a => csharp(a, fn));
    const r = fn(e);
    if (r != null) out += r;
    else if (parts.length === 1 && first.args.length === 0) out += s.slice(i, end);
    else {
      // Sin traducción: se conserva, pero procesando los literales anidados.
      let src = s.slice(i, end);
      const orig = []; for (const p of parts) orig.push(...p.args);
      orig.forEach((a, n) => { if (a !== e.args[n]) { const at = src.indexOf(a); src = src.slice(0, at) + e.args[n] + src.slice(at + a.length); } });
      out += src;
    }
    i = end;
  }
  return out;
};
const ATTR = 'Text|Content|Header|Title|Message|ToolTipService\\.ToolTip|ToolTip|PlaceholderText|Description|OnContent|OffContent|AutomationProperties\\.Name|PaneTitle|Label|Unit';
const decode = t => t.replace(/&quot;/g, '"').replace(/&apos;/g, "'").replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&#x([0-9a-f]+);/gi, (_, h) => String.fromCodePoint(parseInt(h, 16))).replace(/&#(\d+);/g, (_, d) => String.fromCodePoint(+d)).replace(/&amp;/g, '&');
const encode = t => t.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;').replace(/\n/g, '&#x0a;');
exports.xaml = (s, fn) => {
  const ext = t => encode("{loc:T Text='" + t.replace(/\\/g, '\\\\').replace(/'/g, "\\'") + "'}");
  s = s.replace(new RegExp('(\\s(?:' + ATTR + ')=")([^"{][^"]*)"', 'g'), (m, a, v) => { const t = decode(v); return fn(t) ? a + ext(t) + '"' : m; });
  return s.replace(/<x:String>([^<]+)<\/x:String>/g, (m, v) => { const t = decode(v); return fn(t) ? '<ComboBoxItem Content="' + ext(t) + '" />' : m; });
};
