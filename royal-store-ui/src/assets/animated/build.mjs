// Builds every logo asset: SVG masters, PNGs, favicon.ico, web manifest.
// Usage: node src/build.mjs   (needs Google Chrome for PNG rendering; override path with CHROME env var)
import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { C, MAIN, SMALL, symbolPaths, wordmark } from './geometry.mjs';

export const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
export const CHROME = process.env.CHROME ?? 'C:/Program Files/Google/Chrome/Application/chrome.exe';
const write = (rel, data) => {
  const p = path.join(ROOT, rel);
  fs.mkdirSync(path.dirname(p), { recursive: true });
  fs.writeFileSync(p, data);
  return p;
};

export const SCHEMES = {
  color: { roof: C.deep, walls: C.ink, word: C.ink, word2: C.deep, d: 0 },          // light backgrounds
  reversed: { roof: C.emerald, walls: C.mint, word: C.mint, word2: C.emerald, d: 0.6 }, // Obsidiana background
  mono: { roof: C.ink, walls: C.ink, word: C.ink, word2: C.ink, d: 0 },              // also on Esmeralda
  black: { roof: '#000', walls: '#000', word: '#000', word2: '#000', d: 0 },
  white: { roof: '#fff', walls: '#fff', word: '#fff', word2: '#fff', d: 0.6 },
};

const svg = (vb, body) =>
  `<svg xmlns="http://www.w3.org/2000/svg" viewBox="${vb}"><title>Axius Store</title>${body}</svg>\n`;

const WW = wordmark().width;
const K = 0.72; // wordmark scale in lockups: cap height 72 vs symbol height 176

const words = (w, s) => `<path fill="${s.word}" d="${w.bold}"/><path fill="${s.word2}" d="${w.light}"/>`;

export const ASSETS = {
  symbol: (s) => ({ vb: '0 0 256 256', w: 256, h: 256, body: symbolPaths(MAIN, s) }),
  symbolSmall: (s) => ({ vb: '0 0 256 256', w: 256, h: 256, body: symbolPaths(SMALL, s) }),
  horizontal: (s) => {
    const wx = 280, W = Math.ceil(wx + WW * K + 32);
    return { vb: `0 0 ${W} 256`, w: W, h: 256, body: symbolPaths(MAIN, s) + words(wordmark([wx, 128 - 36, K]), s) };
  },
  stacked: (s) => {
    const W = Math.ceil(WW * K + 64);
    return { vb: `0 8 ${W} 356`, w: W, h: 356, body: symbolPaths(MAIN, s, [W / 2 - 128, 0, 1]) + words(wordmark([32, 260, K]), s) };
  },
  wordmark: (s) => ({ vb: `-24 -28 ${Math.ceil(WW + 48)} 156`, w: Math.ceil(WW + 48), h: 156, body: words(wordmark(), s) }),
  appIcon: () => {
    const k = 0.72, o = 128 - 128 * k;
    return { vb: '0 0 256 256', w: 256, h: 256, body: `<rect width="256" height="256" fill="${C.emerald}"/>` + symbolPaths(MAIN, SCHEMES.mono, [o, o, k]) };
  },
};

export const toSvg = (a) => svg(a.vb, a.body);

function main() {
  const files = {};
  for (const [name, s] of Object.entries(SCHEMES)) {
    for (const kind of ['symbol', 'symbolSmall', 'horizontal', 'stacked', 'wordmark']) {
      const file = kind === 'symbolSmall' ? `symbol-small-${name}` : `${kind}-${name}`;
      files[`svg/${file}.svg`] = ASSETS[kind](s);
    }
  }
  files['svg/app-icon.svg'] = ASSETS.appIcon();
  for (const [rel, a] of Object.entries(files)) write(rel, toSvg(a));

  // Favicon SVG adapts to dark browser UI
  const g = ASSETS.symbolSmall(SCHEMES.color).body.replace(`fill="${C.deep}"`, 'class="r"').replace(`fill="${C.ink}"`, 'class="w"');
  write('web/favicon.svg', `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 256 256"><style>.r{fill:${C.deep}}.w{fill:${C.ink}}@media (prefers-color-scheme:dark){.r{fill:${C.emerald}}.w{fill:${C.mint}}}</style>${g}</svg>\n`);

  const small = files['svg/symbol-small-color.svg'], app = files['svg/app-icon.svg'];
  const jobs = [
    ['web/favicon-16.png', small, 16], ['web/favicon-32.png', small, 32], ['web/favicon-48.png', small, 48],
    ['web/apple-touch-icon.png', app, 180], ['web/icon-192.png', app, 192], ['web/icon-512.png', app, 512],
    ['web/icon-maskable-512.png', app, 512],
    ['png/symbol-color-1024.png', files['svg/symbol-color.svg'], 1024],
    ['png/symbol-reversed-1024.png', files['svg/symbol-reversed.svg'], 1024],
    ['png/symbol-black-1024.png', files['svg/symbol-black.svg'], 1024],
    ['png/symbol-white-1024.png', files['svg/symbol-white.svg'], 1024],
    ['png/horizontal-color-1600.png', files['svg/horizontal-color.svg'], 1600],
    ['png/horizontal-reversed-1600.png', files['svg/horizontal-reversed.svg'], 1600],
    ['png/stacked-color-1200.png', files['svg/stacked-color.svg'], 1200],
    ['png/stacked-reversed-1200.png', files['svg/stacked-reversed.svg'], 1200],
    ['png/wordmark-color-1600.png', files['svg/wordmark-color.svg'], 1600],
  ].map(([out, a, w]) => {
    const h = Math.round((w * a.h) / a.w);
    return { out, w, h, svg: toSvg(a).replace('<svg ', `<svg width="${w}" height="${h}" `) };
  });
  const pngs = renderPngs(jobs);
  pngs.forEach((buf, i) => write(jobs[i].out, buf));
  write('web/favicon.ico', ico([16, 32, 48].map((sz, i) => ({ sz, buf: pngs[i] }))));

  write('web/site.webmanifest', JSON.stringify({
    name: 'Axius Store', short_name: 'Axius Store', theme_color: C.ink, background_color: C.emerald, display: 'standalone',
    icons: [
      { src: '/icon-192.png', sizes: '192x192', type: 'image/png' },
      { src: '/icon-512.png', sizes: '512x512', type: 'image/png' },
      { src: '/icon-maskable-512.png', sizes: '512x512', type: 'image/png', purpose: 'maskable' },
    ],
  }, null, 2) + '\n');
  write('web/head-snippet.html', [
    '<link rel="icon" href="/favicon.ico" sizes="48x48">',
    '<link rel="icon" href="/favicon.svg" type="image/svg+xml">',
    '<link rel="apple-touch-icon" href="/apple-touch-icon.png">',
    '<link rel="manifest" href="/site.webmanifest">',
    `<meta name="theme-color" content="${C.ink}">`, '',
  ].join('\n'));
  console.log(`ok: ${Object.keys(files).length + 1} svg, ${jobs.length} png, favicon.ico`);
}

function renderPngs(jobs) {
  const page = write('.tmp/render.html', `<!DOCTYPE html><html><body><script>
const jobs=${JSON.stringify(jobs.map(({ w, h, svg }) => ({ w, h, svg })))};
Promise.all(jobs.map(j=>new Promise(res=>{const img=new Image();
img.onload=()=>{const c=document.createElement('canvas');c.width=j.w;c.height=j.h;const x=c.getContext('2d');x.imageSmoothingQuality='high';x.drawImage(img,0,0,j.w,j.h);res(c.toDataURL('image/png'))};
img.onerror=()=>res('ERR');img.src='data:image/svg+xml;base64,'+btoa(unescape(encodeURIComponent(j.svg)));})))
.then(r=>{document.body.innerHTML='<pre id="out">'+JSON.stringify(r)+'</pre>'});
</script></body></html>`);
  const dom = execFileSync(CHROME, ['--headless=new', '--disable-gpu', '--virtual-time-budget=20000', '--dump-dom', pathToFileURL(page).href],
    { maxBuffer: 512 * 1024 * 1024, stdio: ['ignore', 'pipe', 'ignore'] }).toString();
  const m = dom.match(/<pre id="out">([\s\S]*?)<\/pre>/);
  if (!m) throw new Error('render failed: no output from Chrome');
  return JSON.parse(m[1]).map((u, i) => {
    if (!u.startsWith('data:image/png')) throw new Error(`render failed: ${jobs[i].out}`);
    return Buffer.from(u.split(',')[1], 'base64');
  });
}

function ico(entries) {
  const head = Buffer.alloc(6 + 16 * entries.length);
  head.writeUInt16LE(0, 0); head.writeUInt16LE(1, 2); head.writeUInt16LE(entries.length, 4);
  let off = head.length;
  entries.forEach(({ sz, buf }, i) => {
    const o = 6 + 16 * i;
    head.writeUInt8(sz, o); head.writeUInt8(sz, o + 1); head.writeUInt16LE(1, o + 4); head.writeUInt16LE(32, o + 6);
    head.writeUInt32LE(buf.length, o + 8); head.writeUInt32LE(off, o + 12);
    off += buf.length;
  });
  return Buffer.concat([head, ...entries.map((e) => e.buf)]);
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) main();
