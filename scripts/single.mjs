// Packs the production build into one self-contained HTML file (dist/single.html),
// for hosts that serve a single page inside a sandboxed frame.
import { readFileSync, writeFileSync } from 'node:fs';

let html = readFileSync('dist/index.html', 'utf8');
html = html.replace(/<script type="module"[^>]*src="\.\/(assets\/[^"]+)"><\/script>/, (_, f) =>
  `<script type="module">${readFileSync(`dist/${f}`, 'utf8').replace(/<\/script/g, '<\\/script')}</script>`);
html = html.replace(/<link rel="stylesheet"[^>]*href="\.\/(assets\/[^"]+)">/, (_, f) => `<style>${readFileSync(`dist/${f}`, 'utf8')}</style>`);
html = html.replace(/<link rel="(manifest|icon|apple-touch-icon)"[^>]*>\n?/g, '');
if (/src="\.\/assets|href="\.\/assets/.test(html)) throw new Error('an asset was not inlined');
writeFileSync('dist/single.html', html);
console.log('dist/single.html', (html.length / 1024).toFixed(0), 'KB');
