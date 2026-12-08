// Writes the HTML each public URL is served with on GitHub Pages, after `ng build`.
//
// GitHub Pages has no rewrites: a path without its own file gets 404.html, with status 404, which search engines
// do not index and link previews refuse. Each public page therefore gets a folder of its own (status 200), with
// its title, description, canonical link and Open Graph tags already in the HTML, for crawlers and previews that
// do not run JavaScript. In the browser, SeoService takes over from there.
//
// Texts come from the Portuguese translations, so the HTML says what the page says.
// Usage: node scripts/seo-pages.mjs [dist/royal-store-ui/browser]

import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';

const SITE_URL = 'https://axius-store.com.br';
const dist = process.argv[2] ?? 'dist/royal-store-ui/browser';

/** Public pages: their path and the translation section that holds `meta.title` and `meta.description`. */
const PAGES = [
  { path: '/homepage', section: 'landing' },
  { path: '/lancamento', section: 'launch' },
];

const texts = JSON.parse(readFileSync('src/assets/i18n/pt.json', 'utf8'));
// A second run reads the index.html the first one wrote: drop what it added.
const shell = readFileSync(join(dist, 'index.html'), 'utf8').replace(/\n\s*<noscript><h1>[\s\S]*?<\/noscript>/, '');

const escape = (value) =>
  value.replaceAll('&', '&amp;').replaceAll('"', '&quot;').replaceAll('<', '&lt;').replaceAll('>', '&gt;');

/** Replaces the value of one tag of the shell, failing loudly if the tag is gone, so no page goes out with another's tags. */
function set(html, pattern, replacement) {
  if (!pattern.test(html)) {
    throw new Error(`seo-pages: ${pattern} not found in index.html`);
  }
  return html.replace(pattern, replacement);
}

function page({ path, section }) {
  const { title, description } = texts[section].meta;
  const url = `${SITE_URL}${path}`;
  const t = escape(title);
  const d = escape(description);

  let html = shell;
  html = set(html, /<title>[^<]*<\/title>/, `<title>${t}</title>`);
  html = set(html, /(<meta\s+name="description"\s+content=")[^"]*"/, `$1${d}"`);
  html = set(html, /(<meta\s+property="og:title"\s+content=")[^"]*"/, `$1${t}"`);
  html = set(html, /(<meta\s+property="og:description"\s+content=")[^"]*"/, `$1${d}"`);
  html = set(html, /(<meta\s+property="og:url"\s+content=")[^"]*"/, `$1${url}"`);
  html = set(html, /(<meta\s+name="twitter:title"\s+content=")[^"]*"/, `$1${t}"`);
  html = set(html, /(<meta\s+name="twitter:description"\s+content=")[^"]*"/, `$1${d}"`);
  html = set(html, /(<link\s+rel="canonical"\s+href=")[^"]*"/, `$1${url}"`);
  // What a crawler without JavaScript reads as the page's content.
  html = set(
    html,
    /<app-root><\/app-root>/,
    `<app-root></app-root>\n    <noscript><h1>${t}</h1><p>${d}</p></noscript>`,
  );
  return html;
}

for (const entry of PAGES) {
  const dir = join(dist, entry.path);
  mkdirSync(dir, { recursive: true });
  writeFileSync(join(dir, 'index.html'), page(entry));
  console.log(`seo-pages: ${entry.path}/index.html`);
}

// The root shows the homepage to visitors, so it carries the homepage's tags.
writeFileSync(join(dist, 'index.html'), page(PAGES[0]));

// Every other path (the app behind the login) falls back to 404.html: never to be indexed, and no canonical link
// pointing at the homepage.
let fallback = set(shell, /(<meta\s+name="robots"\s+content=")[^"]*"/, '$1noindex, nofollow"');
fallback = set(fallback, /\s*<link\s+rel="canonical"[^>]*>/, '');
writeFileSync(join(dist, '404.html'), fallback);
console.log('seo-pages: index.html, 404.html');
