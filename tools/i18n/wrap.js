// Envuelve en L.T/L.F (C#) y {loc:T} (XAML) los textos que son claves de en.json y aún no lo están.
//   node tools/i18n/wrap.js          aplica los cambios
//   node tools/i18n/wrap.js --check  sólo lista lo pendiente
const fs = require('fs'), path = require('path'), i18n = require('./lib.js');
const catalog = JSON.parse(fs.readFileSync(path.join(i18n.root, 'src/ArkanoBot.App/Localization/en.json'), 'utf8'));
const has = t => Object.prototype.hasOwnProperty.call(catalog, t);
const check = process.argv.includes('--check');
const quote = t => '"' + t.replace(/\\/g, '\\\\').replace(/"/g, '\\"').replace(/\n/g, '\\n') + '"';
let pending = 0;
for (const f of [...i18n.files('.cs'), ...i18n.files('.xaml')]) {
  const src = fs.readFileSync(f, 'utf8'); let out;
  if (f.includes('Localization')) continue;
  if (f.endsWith('.cs')) {
    out = i18n.csharp(src, e => {
      if (!has(e.text)) return null;
      const line = e.before.slice(e.before.lastIndexOf('\n') + 1);
      if (/\bL\.(T|F)\($/.test(e.before) || /AppLog\.\w+\(/.test(line) || /\.(Str|Int|Bool|Double|Date)\($/.test(line)
        || /\b(case|is|or) $|[=!]= $|\[$/.test(e.before) && !/=> \[$/.test(e.before) || /^\s*=>/.test(e.after) || /\bconst /.test(line)) return null;
      return e.args.length ? `L.F(${[quote(e.text), ...e.args].join(', ')})` : `L.T(${quote(e.text)})`;
    });
  } else {
    out = i18n.xaml(src, has);
    if (out !== src && !out.includes('xmlns:loc=')) {
      const ns = f.includes('ArkanoBot.Legacy') ? 'clr-namespace:ArkanoBot.Localization' : 'using:ArkanoBot.Localization';
      out = out.replace(/(\r?\n)(\s*)xmlns:x="[^"]+"/, (m, nl, ind) => `${m}${nl}${ind}xmlns:loc="${ns}"`);
    }
  }
  if (out !== src) { pending++; console.log(path.relative(i18n.root, f)); if (!check) fs.writeFileSync(f, out); }
}
process.exitCode = check && pending ? 1 : 0;
