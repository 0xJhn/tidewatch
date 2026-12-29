// Writes compare.html: every candidate at 16, 32 and 128 px, on dark, on colour and beside the wordmark.
import { readFileSync, readdirSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const logos = readdirSync(here).filter((f) => /^logo-.*\.svg$/.test(f));
const at = (svg, size) => svg.replace('<svg ', `<svg width="${size}" height="${size}" `);
const rows = logos.map((file) => {
  const svg = readFileSync(join(here, file), 'utf8');
  const sizes = [16, 32, 128].map((s) => `<span>${at(svg, s)}</span>`).join('');
  return `<section><h2>${file}</h2>
    <div class="dark">${sizes}<b>${at(svg, 28)}TideWatch</b></div>
    <div class="inverse">${sizes}<b>${at(svg, 28)}TideWatch</b></div></section>`;
});
writeFileSync(
  join(here, 'compare.html'),
  `<!doctype html><meta charset="utf-8"><title>Logo candidates</title><style>
  @font-face{font-family:Unbounded;src:url(../node_modules/@fontsource/unbounded/files/unbounded-latin-700-normal.woff2)}
  body{margin:24px;background:#02090c;color:#e8f4f5;font:13px system-ui}h2{font-size:13px;font-weight:400}
  div{display:inline-flex;align-items:center;gap:32px;padding:20px 28px}
  .dark{color:#2ee6ff}.inverse{background:#2ee6ff;color:#02090c}
  b{display:flex;align-items:center;gap:10px;font:700 19px Unbounded}.dark b{color:#fff}</style>${rows.join('')}`,
);
