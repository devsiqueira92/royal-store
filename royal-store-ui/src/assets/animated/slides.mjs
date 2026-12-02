// Presentation board + usage guide slides (HTML) and PNG export via headless Chrome.
// Usage: node src/slides.mjs   (run build.mjs first)
import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { pathToFileURL } from 'node:url';
import { C, MAIN, SMALL, symbolPaths } from './geometry.mjs';
import { ROOT, CHROME, SCHEMES, ASSETS } from './build.mjs';

const S = SCHEMES;
const inl = (a, style = '') => `<svg viewBox="${a.vb}" style="${style}" xmlns="http://www.w3.org/2000/svg">${a.body}</svg>`;
const sym = (s, style, g = MAIN) => inl({ vb: '0 0 256 256', body: symbolPaths(g, s) }, style);
const raw = (body, style) => `<svg viewBox="0 0 256 256" style="${style}" xmlns="http://www.w3.org/2000/svg">${body}</svg>`;
const foot = (n) => `<div class="foot"><span>Axius Store · Identidade visual</span><span>${String(n).padStart(2, '0')}</span></div>`;

const CSS = `*{box-sizing:border-box;margin:0;padding:0}
body{font-family:'Segoe UI',Arial,sans-serif;color:${C.ink};background:#ccc}
.s{width:1600px;height:900px;padding:72px 96px;position:relative;background:#F7FDFA;overflow:hidden}
.s.dark{background:${C.ink};color:${C.mint}}
.k{font-size:14px;letter-spacing:.22em;text-transform:uppercase;color:${C.steel};font-weight:600}
.dark .k{color:#8A96A0}
h1{font-size:52px;font-weight:700;letter-spacing:-.01em;margin-top:10px}
.lead{font-size:21px;color:${C.steel};margin-top:12px;max-width:980px;line-height:1.45}
.dark .lead{color:#AEB6BD}
.foot{position:absolute;bottom:36px;left:96px;right:96px;display:flex;justify-content:space-between;font-size:13px;color:${C.steel}}
.row{display:flex;gap:32px}
.cap{font-size:15px;color:${C.steel};margin-top:10px}
.tile{border-radius:14px;display:flex;align-items:center;justify-content:center;position:relative}
.x{position:absolute;top:10px;right:12px;color:#D92D20;font-weight:800;font-size:22px}
.mono{font-family:Consolas,'Cascadia Code',monospace}
.sh{box-shadow:0 20px 50px rgba(16,24,32,.16)}`;

const slides = [];

// 01 Cover
slides.push(`<div class="s dark" style="display:flex;align-items:center;gap:90px">
${sym(S.reversed, 'width:440px;height:440px;flex:none')}
<div><div class="k">Proposta de identidade · 2026</div><h1 style="font-size:84px">Axius Store</h1>
<p class="lead" style="font-size:26px">Conceito A — <b style="color:${C.emerald}">Giro</b>.<br>O Ξ gira 90°: as barras iguais viram paredes, a do meio sobe e vira telhado.</p></div>${foot(1)}</div>`);

// 02 Idea: Xi -> home
const xi = `<path fill="${C.ink}" d="M32 52H224V80H32ZM68 114H188V142H68ZM32 176H224V204H32Z"/>`;
const xiRot = `<path fill="${C.ink}" d="M60 32H88V224H60ZM168 32H196V224H168Z"/><path fill="${C.deep}" d="M114 68H142V188H114Z"/>`;
const step = (body, label) => `<div style="text-align:center">${raw(body, 'width:280px;height:280px')}<div class="cap" style="font-size:18px">${label}</div></div>`;
const arrow = `<div style="font-size:48px;color:${C.steel};padding-bottom:40px">→</div>`;
slides.push(`<div class="s"><div class="k">Ideia</div><h1>Ξ que vira casa</h1>
<p class="lead">Ξ é o rigor da Axius. Na loja, ele gira 90° e vira abrigo: as duas barras iguais ficam de pé como paredes e a barra do meio sobe e dobra em 30° como telhado. A "home" da loja nasce da letra.</p>
<div class="row" style="align-items:center;justify-content:center;margin-top:30px;gap:40px">
${step(xi, 'Ξ')}${arrow}${step(xiRot, 'giro 90°')}${arrow}${step(symbolPaths(MAIN, S.color), '<b>dobra 30° — Axius Store</b>')}</div>${foot(2)}</div>`);

// 03 Construction
const grid = Array.from({ length: 17 }, (_, i) => i * 16).map((v) =>
  `<line x1="${v}" y1="0" x2="${v}" y2="256"/><line x1="0" y1="${v}" x2="256" y2="${v}"/>`).join('');
const ann = `<g stroke="${C.deep}" stroke-width=".8" fill="none">
<path d="M128 40 L190 75.8"/><path d="M128 40 H192"/><path d="M176 40 A48 48 0 0 1 169.6 64"/>
<line x1="60" y1="226" x2="88" y2="226"/><line x1="88" y1="232" x2="168" y2="232"/><line x1="32" y1="246" x2="224" y2="246"/>
<line x1="74" y1="103.5" x2="82" y2="117.4"/></g>
<g fill="${C.deep}" font-size="7" font-family="Segoe UI">
<text x="194" y="38">30°</text><text x="64" y="236">t = 28</text><text x="118" y="241">80</text><text x="120" y="254">192</text>
<text x="86" y="112">⟂16</text></g>`;
slides.push(`<div class="s" style="display:flex;gap:80px;align-items:center">
<svg viewBox="-8 -8 272 272" style="width:620px;height:620px;flex:none"><rect x="-8" y="-8" width="272" height="272" fill="#fff"/>
<g stroke="#D5DED9" stroke-width=".5">${grid}</g>${symbolPaths(MAIN, { roof: C.deep, walls: C.ink })}${ann}</svg>
<div><div class="k">Construção</div><h1>Grade 256 · módulo t</h1>
<ul class="lead" style="list-style:none;line-height:2">
<li>• Três barras, espessura única <b>t = 28</b></li>
<li>• Telhado dobrado a <b>30°</b> (2 × os 15° da Axius Tech)</li>
<li>• Respiro telhado → paredes = <b>16 perpendicular</b></li>
<li>• Topo das paredes paralelo ao telhado</li>
<li>• Vão entre paredes = 80 (≈ 3t)</li>
<li>• Corte pequeno (≤ 32 px): grade de pixel, topo reto</li>
<li>• Invertido: bordas afinadas 0,6 u</li></ul></div>${foot(3)}</div>`);

// 04 Colour
const sw = (bg, fg, name, hex, rgb, cmyk, pms, role) => `<div style="flex:1;background:${bg};color:${fg};border-radius:16px;padding:28px;height:380px;display:flex;flex-direction:column;justify-content:flex-end;${bg === C.mint ? 'border:1px solid #CFE9DC' : ''}">
<div style="font-size:13px;letter-spacing:.18em;text-transform:uppercase;opacity:.75">${role}</div><div style="font-size:30px;font-weight:700;margin:6px 0 14px">${name}</div>
<div class="mono" style="font-size:15px;line-height:1.7">HEX ${hex}<br>RGB ${rgb}<br>CMYK ${cmyk}<br>Pantone ≈ ${pms}</div></div>`;
slides.push(`<div class="s"><div class="k">Cor</div><h1>Esmeralda na frente, Obsidiana na base</h1>
<div class="row" style="margin-top:36px;gap:24px">
${sw(C.emerald, C.ink, 'Esmeralda', C.emerald, '52 211 153', '62 0 49 0', '7479 C', 'Primária · fundos escuros e de cor')}
${sw(C.deep, '#fff', 'Esmeralda Profunda', C.deep, '5 150 105', '88 8 72 0', '340 C', 'Primária · fundos claros')}
${sw(C.ink, C.mint, 'Obsidiana', C.ink, '16 24 32', '80 60 40 90', 'Black 6 C', 'Base do grupo Axius')}
${sw(C.mint, C.ink, 'Menta', C.mint, '236 253 245', '6 0 4 0', '—', 'Fundo')}</div>
<div style="display:flex;height:22px;border-radius:6px;overflow:hidden;margin-top:30px"><div style="flex:55;background:${C.mint};border:1px solid #CFE9DC"></div><div style="flex:25;background:${C.ink}"></div><div style="flex:12;background:${C.emerald}"></div><div style="flex:8;background:${C.deep}"></div></div>
<p class="cap">Proporção 55 / 25 / 12 / 8 · Esmeralda sobre Obsidiana 9,3:1 · Profunda sobre branco 3,8:1 (gráficos e texto ≥ 24 px) · Obsidiana sobre Esmeralda 9,3:1 (botões) · <b>Esmeralda sobre branco 1,9:1 — não usar</b>.</p>${foot(4)}</div>`);

// 05 Lockups
const box = (bg, inner, label, h = 250) => `<div style="flex:1"><div class="tile" style="background:${bg};height:${h}px;${bg === '#fff' ? 'border:1px solid #DDE7E2' : ''}">${inner}</div><div class="cap">${label}</div></div>`;
slides.push(`<div class="s"><div class="k">Assinaturas</div><h1>Horizontal, vertical, símbolo, logotipo</h1>
<div class="row" style="margin-top:30px">${box('#fff', inl(ASSETS.horizontal(S.color), 'height:104px'), 'Horizontal — principal')}${box(C.ink, inl(ASSETS.horizontal(S.reversed), 'height:104px'), 'Horizontal — invertida')}</div>
<div class="row" style="margin-top:20px">${box('#fff', inl(ASSETS.stacked(S.color), 'height:190px'), 'Vertical')}${box(C.ink, sym(S.reversed, 'height:180px'), 'Símbolo')}${box('#fff', inl(ASSETS.wordmark(S.color), 'width:270px'), 'Logotipo — letras construídas')}${box(C.emerald, inl(ASSETS.horizontal(S.mono), 'width:270px'), 'Uma cor sobre Esmeralda')}</div>${foot(5)}</div>`);

// 06 Sizes
const ladder = [160, 96, 64, 48, 32].map((z) => `<div style="text-align:center">${sym(S.color, `width:${z}px;height:${z}px`)}<div class="cap">${z}px</div></div>`).join('');
const px = [16, 32].map((z) => `<div style="text-align:center"><img src="../web/favicon-${z}.png" style="width:${z * 6}px;image-rendering:pixelated;background:#fff;border:1px solid #DDE7E2"><div class="cap">${z}px ×6 (pixel real)</div></div>`).join('');
slides.push(`<div class="s"><div class="k">Redução</div><h1>Da fachada ao favicon</h1>
<div class="row" style="align-items:flex-end;margin-top:40px;gap:44px">${ladder}<div style="width:1px;height:180px;background:#C5CFCA"></div>
${sym(S.color, 'width:24px;height:24px', SMALL)}${sym(S.color, 'width:16px;height:16px', SMALL)}<div style="width:24px"></div>${px}</div>
<p class="lead" style="margin-top:44px">Mínimos: símbolo <b>16 px / 5 mm</b> · horizontal <b>130 px / 28 mm</b> · vertical <b>80 px / 20 mm</b>. Abaixo de 32 px usar o <b>corte pequeno</b> (traço mais grosso, topo reto, grade de pixel).</p>${foot(6)}</div>`);

// 07 Clear space + misuse
const H = ASSETS.horizontal(S.color), Hw = H.w;
const cs = `<svg viewBox="-70 -40 ${Hw + 140} 336" style="width:660px"><rect x="-70" y="-40" width="${Hw + 140}" height="336" fill="#fff"/>
<rect x="-24" y="-16" width="${Hw + 48}" height="288" fill="none" stroke="${C.deep}" stroke-dasharray="8 6" stroke-width="2"/>
${H.body}
<g fill="${C.deep}" opacity=".2"><rect x="-24" y="40" width="56" height="56"/><rect x="${Hw - 32}" y="40" width="56" height="56"/><rect x="400" y="-16" width="56" height="56"/></g>
<g fill="${C.deep}" font-size="22" font-family="Segoe UI" font-weight="700"><text x="-14" y="76">2t</text><text x="${Hw - 22}" y="76">2t</text><text x="410" y="20">2t</text></g></svg>`;
const bad = (inner, label, bg = '#fff') => `<div style="width:200px"><div class="tile" style="height:150px;background:${bg};border:1px solid #DDE7E2">${inner}<span class="x">✕</span></div><div class="cap" style="font-size:13px">${label}</div></div>`;
const literal = symbolPaths(MAIN, S.color) + `<path fill="${C.ink}" d="M112 160H144V216H112ZM164 44H184V84L164 72Z"/>`;
slides.push(`<div class="s"><div class="k">Área de proteção e usos incorretos</div><h1>Respiro de 2t, sempre</h1>
<div class="row" style="margin-top:26px;gap:48px;align-items:flex-start">${cs}
<p class="lead" style="font-size:18px;max-width:420px">Nada entra na área tracejada. <b>t</b> = espessura da barra; respiro = <b>2t</b> (≈ 32% da altura do símbolo).</p></div>
<div class="row" style="margin-top:26px;gap:22px">
${bad(sym(S.color, 'width:96px;transform:rotate(-14deg)'), 'Não rotacionar')}
${bad(sym(S.color, 'width:96px;transform:scaleX(1.45)'), 'Não distorcer')}
${bad(sym({ roof: C.ink, walls: C.deep }, 'width:96px'), 'Não trocar as cores')}
${bad(raw(literal, 'width:96px'), 'Não adicionar porta, janela ou chaminé')}
${bad(sym({ roof: C.emerald, walls: C.ink }, 'width:96px'), 'Esmeralda clara sobre branco')}
${bad(sym(S.color, 'width:96px;filter:drop-shadow(6px 8px 4px rgba(0,0,0,.45))'), 'Sem sombras ou efeitos')}
</div>${foot(7)}</div>`);

// 08 Mockups — digital
const product = (name, price, tint) => `<div style="background:#fff;border:1px solid #E3ECE7;border-radius:10px;overflow:hidden">
<div style="height:118px;background:${tint}"></div><div style="padding:12px"><div style="font-size:13px;font-weight:600">${name}</div>
<div style="font-size:15px;font-weight:700;margin-top:4px">${price}</div>
<div style="margin-top:10px;background:${C.emerald};color:${C.ink};font-weight:700;font-size:12px;text-align:center;padding:8px;border-radius:6px">Adicionar</div></div></div>`;
const browser = `<div class="sh" style="flex:1.45;border-radius:12px;overflow:hidden;background:#fff">
<div style="background:#E1E6E4;height:40px;display:flex;align-items:flex-end;padding-left:14px"><div style="background:#fff;border-radius:8px 8px 0 0;height:32px;padding:0 16px;display:flex;align-items:center;gap:8px;font-size:13px"><img src="../web/favicon-32.png" width="16"> Axius Store</div></div>
<div style="display:flex;align-items:center;gap:22px;padding:18px 26px;border-bottom:1px solid #E6ECE9">${inl(ASSETS.horizontal(S.color), 'height:32px')}
<div style="flex:1;height:36px;border-radius:18px;background:#F1F5F3;color:#8A96A0;font-size:13px;display:flex;align-items:center;padding-left:16px">Buscar produtos…</div>
<div style="position:relative;font-size:13px;font-weight:600">Carrinho<span style="position:absolute;top:-10px;right:-16px;background:${C.emerald};color:${C.ink};border-radius:9px;font-size:11px;padding:1px 6px">3</span></div></div>
<div style="padding:22px 26px 26px"><div style="font-size:24px;font-weight:700">Novidades da semana</div>
<div style="display:grid;grid-template-columns:repeat(3,1fr);gap:16px;margin-top:16px">
${product('Fone sem fio', 'R$ 249,90', '#DFF7EC')}${product('Luminária de mesa', 'R$ 189,00', '#E8EEF2')}${product('Garrafa térmica', 'R$ 99,90', '#D2F3E4')}</div></div></div>`;
const phone = `<div class="sh" style="width:290px;height:580px;border-radius:44px;background:#0A0E12;padding:12px;flex:none">
<div style="height:100%;border-radius:34px;background:${C.emerald};display:flex;flex-direction:column;align-items:center;justify-content:center;gap:18px">
${sym(S.mono, 'width:130px;height:130px')}<div style="width:44px;height:4px;border-radius:2px;background:rgba(16,24,32,.35)"></div></div></div>`;
const email = `<div class="sh" style="width:360px;border-radius:12px;overflow:hidden;background:#fff;flex:none">
<div style="background:${C.ink};padding:22px;text-align:center">${inl(ASSETS.horizontal(S.reversed), 'height:30px')}</div>
<div style="padding:24px"><div style="font-size:13px;color:${C.deep};font-weight:700;letter-spacing:.1em">PEDIDO CONFIRMADO</div>
<div style="font-size:22px;font-weight:700;margin-top:6px">Chega em casa até quinta.</div>
${[['Fone sem fio', '249,90'], ['Garrafa térmica', '99,90']].map(([n, p]) => `<div style="display:flex;justify-content:space-between;font-size:14px;padding:10px 0;border-bottom:1px solid #EEF2F0"><span>${n}</span><span>R$ ${p}</span></div>`).join('')}
<div style="margin-top:18px;background:${C.emerald};color:${C.ink};font-weight:700;text-align:center;padding:12px;border-radius:8px">Acompanhar pedido</div></div></div>`;
slides.push(`<div class="s"><div class="k">Aplicações · digital</div><h1>Loja, app, pós-compra</h1>
<div class="row" style="margin-top:30px;align-items:flex-start;gap:28px">${browser}${phone}${email}</div>${foot(8)}</div>`);

// 09 Mockups — physical
// Kraft box: front face (HTML, holds the artwork) + top/side faces and tape as one SVG
const boxMk = `<div style="position:relative;width:540px;height:500px;flex:none">
<svg viewBox="0 0 540 500" style="position:absolute;inset:0" xmlns="http://www.w3.org/2000/svg">
<path fill="#D9B48A" stroke="#C49A6C" d="M40 170H440L517 60H117Z"/>
<path fill="#B88E62" stroke="#A67B4F" d="M440 170L517 60V360L440 470Z"/>
<path fill="${C.emerald}" d="M213 170H267L344 60H290Z"/></svg>
<div style="position:absolute;left:40px;top:170px;width:400px;height:300px;background:#CFA678;border:1px solid #B88B5C;display:flex;align-items:center;justify-content:center;flex-direction:column;gap:10px">
${sym(S.mono, 'width:120px')}<div style="opacity:.85">${inl(ASSETS.wordmark(S.mono), 'width:200px')}</div></div>
<div style="position:absolute;left:213px;top:170px;width:54px;height:70px;background:${C.emerald}"></div></div>`;
const tote = `<div style="position:relative;width:330px;height:500px;flex:none">
<div style="position:absolute;left:85px;top:0;width:160px;height:150px;border:14px solid ${C.ink};border-bottom:none;border-radius:80px 80px 0 0"></div>
<div style="position:absolute;left:0;top:120px;width:330px;height:380px;background:${C.emerald};border-radius:6px 6px 14px 14px;display:flex;align-items:center;justify-content:center;flex-direction:column;gap:18px" class="sh">
${sym(S.mono, 'width:150px')}${inl(ASSETS.wordmark(S.mono), 'width:200px')}</div></div>`;
const stickers = `<div style="display:flex;flex-direction:column;gap:34px;align-items:center;flex:none">
<div class="sh" style="width:190px;height:190px;border-radius:50%;background:${C.ink};display:flex;align-items:center;justify-content:center">${sym(S.reversed, 'width:110px')}</div>
<div class="sh" style="width:240px;height:150px;border-radius:10px;background:${C.mint};padding:16px;display:flex;flex-direction:column;justify-content:space-between;border:1px solid #CFE9DC">
${inl(ASSETS.horizontal(S.color), 'height:26px;align-self:flex-start')}<div class="mono" style="font-size:11px;color:${C.steel};line-height:1.6">PEDIDO #000000<br>DESTINATÁRIO · CEP 00000-000</div>
<div style="height:22px;background:repeating-linear-gradient(90deg,${C.ink} 0 2px,transparent 2px 4px,${C.ink} 4px 7px,transparent 7px 9px)"></div></div></div>`;
slides.push(`<div class="s" style="padding-top:60px"><div class="k">Aplicações · físico</div>
<div class="row" style="margin-top:40px;align-items:flex-end;gap:70px;justify-content:center">${boxMk}${tote}${stickers}</div>${foot(9)}</div>`);

// 10 Family (only if the Axius Tech kit sits next to this one)
const techFile = path.resolve(ROOT, '..', 'axius-tech-brand', 'svg', 'horizontal-color.svg');
if (fs.existsSync(techFile)) {
  const tech = fs.readFileSync(techFile, 'utf8').replace('<svg ', '<svg style="height:110px" ');
  slides.push(`<div class="s"><div class="k">Sistema</div><h1>Uma família, um Ξ</h1>
<p class="lead">Mesma grade, mesma espessura t = 28, mesmo alfabeto e a mesma Obsidiana. Muda o gesto: na Tech o Ξ dobra 15°, na Store ele gira e dobra 30°. Muda o acento: laranja Vértice e verde Esmeralda.</p>
<div style="display:flex;flex-direction:column;gap:28px;margin-top:40px">
<div class="tile sh" style="background:#fff;height:210px">${tech}</div>
<div class="tile sh" style="background:#fff;height:210px">${inl(ASSETS.horizontal(S.color), 'height:110px')}</div></div>${foot(10)}</div>`);
}

// ---- write & export ----
const dir = path.join(ROOT, 'presentation');
fs.mkdirSync(path.join(dir, 'slides'), { recursive: true });
fs.mkdirSync(path.join(ROOT, '.tmp'), { recursive: true });
const doc = (body) => `<!DOCTYPE html><html lang="pt-BR"><head><meta charset="utf-8"><title>Axius Store — Identidade visual</title><style>${CSS}</style></head><body>${body}</body></html>`;
fs.writeFileSync(path.join(dir, 'index.html'),
  doc(`<div style="display:flex;flex-direction:column;gap:24px;align-items:center;padding:24px">${slides.join('\n')}</div>`));
slides.forEach((s, i) => {
  const n = String(i + 1).padStart(2, '0');
  const html = path.join(ROOT, '.tmp', `slide-${n}.html`);
  fs.writeFileSync(html, doc(s).replace('<body>', '<body style="margin:0;width:1600px;height:900px">'));
  execFileSync(CHROME, ['--headless=new', '--disable-gpu', '--allow-file-access-from-files', '--hide-scrollbars',
    '--window-size=1600,900', `--screenshot=${path.join(dir, 'slides', `${n}.png`)}`, pathToFileURL(html).href],
  { stdio: 'ignore' });
});
console.log(`ok: ${slides.length} slides`);
