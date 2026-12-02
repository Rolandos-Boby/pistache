// Sixth proposals board: the settings window in pixel art (same style as the shop and Pistache's book).
// Usage: node proposals6.js <outDir>   → propositions6.html + sec_R1.png
const fs = require('fs'), path = require('path');
const SRC = fs.readFileSync(path.join(__dirname, 'gen3.js'), 'utf8');
let CORE = SRC.slice(0, SRC.indexOf('// small overlay sprites')).replace(/(?:const|let) P=\{by:[^\n]*\n/, 'let P=__P;\n');
const req = p => require(p.startsWith('./') ? path.join(__dirname, p.slice(2)) : p);
const OY = 4;
const ADULT = { by: 22 + OY, bw: 32, bh: 22, bn: 3.0, ex: 9, ey: 9 + OY, er: 6.5, eyeR: 4.6, belly: { y: 26 + OY, w: 14, h: 12 }, blush: { x: 11, y: 16 + OY, w: 3 }, mouthY: 17 + OY, mouthW: 16 };
const A = new Function('__P', 'require', CORE + '\nreturn {frame, png};')(ADULT, req);
const { EXTRA_OVER, grid } = req('./extras.js');
const p3 = fs.readFileSync(path.join(__dirname, 'proposals3.js'), 'utf8');
const FONT = eval('(' + p3.slice(p3.indexOf('const FONT = {') + 13, p3.indexOf('};', p3.indexOf('const FONT = {')) + 1) + ')');
const blank = (w, h) => Array.from({ length: h }, () => Array(w).fill(''));
function stamp(dst, src, x0, y0) { src.forEach((r, y) => r.forEach((v, x) => { if (v && dst[y0 + y] && x0 + x >= 0 && x0 + x < dst[0].length) dst[y0 + y][x0 + x] = v; })); }
function text(g, s, x, y, c) { for (const ch0 of s.toUpperCase()) { const ch = ch0 === 'Ô' ? 'O' : ch0; const gl = FONT[ch] || FONT[' ']; gl.forEach((r, dy) => [...r].forEach((k, dx) => { if (k === '#' && g[y + dy]) g[y + dy][x + dx] = c; })); x += 6; } }
const tw = s => s.length * 6 - 1;
function box(g, x, y, w, h, fill, line, r = 2) { for (let yy = y; yy < y + h; yy++) for (let xx = x; xx < x + w; xx++) { const cx = xx < x + r ? x + r : xx >= x + w - r ? x + w - r - 1 : xx, cy = yy < y + r ? y + r : yy >= y + h - r ? y + h - r - 1 : yy; const d = Math.hypot(xx - cx, yy - cy); if (d > r + 0.3) continue; g[yy][xx] = (xx === x || yy === y || xx === x + w - 1 || yy === y + h - 1 || d > r - 0.7) ? line : fill; } }
const ov = k => grid(EXTRA_OVER[k].rows, EXTRA_OVER[k].pal);
function toggle(g, x, y, on) { box(g, x, y, 18, 9, on ? '7BC043' : 'D6D0B8', on ? '4E9A3C' : 'B9B39C', 4); const kx = on ? x + 10 : x + 2; box(g, kx, y + 1, 7, 7, 'FFFFFF', 'FFFFFF', 3); }
function stepper(g, x, y, val) { box(g, x, y, 9, 9, 'FFFDF4', 'C9BC8E', 2); text(g, '-', x + 2, y + 1, '2F6B3A'); text(g, val, x + 12, y + 1, '2F6B3A'); const x2 = x + 14 + tw(val); box(g, x2, y, 9, 9, 'FFFDF4', 'C9BC8E', 2); text(g, '+', x2 + 2, y + 1, '2F6B3A'); }
function page(tab) {
  const W = 236, H = 170, g = blank(W, H);
  box(g, 0, 0, W, H, 'F7F1DC', '2F6B3A', 4); box(g, 2, 2, W - 4, 20, '7BC043', '7BC043', 3); for (let x = 3; x < W - 3; x++) g[21][x] = '4E9A3C';
  stamp(g, A.frame({ lid: 'happy', mouth: 'grin', blush: 'K' }).slice(6, 24).map(r => r.slice(4, 36)), 3, 3);
  text(g, 'RÉGLAGES', 40, 8, 'FFFFFF');
  box(g, W - 31, 6, 12, 12, '9BD36A', '4E9A3C', 2); for (let x = W - 28; x < W - 22; x++) { g[14][x] = 'FFFFFF'; g[15][x] = 'FFFFFF'; }
  box(g, W - 17, 6, 12, 12, 'E0574A', 'AE2B32', 2); text(g, 'X', W - 13, 9, 'FFFFFF');
  const tabs = [['m_gear', 'GÉNÉRAL'], ['btn_play', 'HUMEUR'], ['ic_water', 'BIEN-ÊTRE'], ['g_joy', 'TAMAGOTCHI'], ['btn_claude', 'CLAUDE'], ['ic_web', 'MISES À JOUR'], ['btn_dev', 'ATELIER']];
  box(g, 4, 25, 74, 141, 'EFE7C8', 'C9BC8E', 3);
  tabs.forEach(([ic, n], i) => { const y = 28 + i * 19, sel = i === tab; if (sel) box(g, 6, y, 70, 17, 'FFFDF4', '7BC043', 2); const icon = ov(ic); stamp(g, icon, 9 + Math.floor((10 - icon[0].length) / 2), y + Math.floor((17 - icon.length) / 2)); text(g, n.length > 10 ? n.slice(0, 10) : n, 21, y + 5, sel ? '2F6B3A' : '6E6650'); });
  const card = (y, title, rows) => { const h = 14 + rows.length * 18; box(g, 82, y, 150, h, 'FFFDF4', 'C9BC8E', 3); g[y + 5][87] = '7BC043'; g[y + 5][88] = '7BC043'; g[y + 6][87] = '7BC043'; g[y + 6][88] = '7BC043'; text(g, title, 92, y + 3, '2F6B3A'); rows.forEach(([lab, kind, v], i) => { const ry = y + 14 + i * 18; text(g, lab, 88, ry + 1, '34332C'); if (kind === 't') toggle(g, 208, ry, v); else stepper(g, 232 - 28 - tw(v), ry, v); }); return y + h + 4; };
  if (tab === 0) { let y = 25; y = card(y, 'DÉMARRAGE', [['AVEC WINDOWS', 't', true], ['ICÔNE BUREAU', 't', true]]); y = card(y, 'SUR TON ÉCRAN', [['VISIBLE', 't', true], ['TAILLE', 's', 'X2'], ['SA PLACE', 's', 'HEURE']]); }
  if (tab === 2) { let y = 25; y = card(y, "BOIRE DE L'EAU", [['ME RAPPELER', 't', true], ['TOUS LES', 's', '45 MIN']]); y = card(y, 'ALLER DORMIR', [['ME LE DIRE', 't', true], ['À PARTIR DE', 's', '23 H']]); }
  if (tab === 3) { let y = 25; y = card(y, 'TAMAGOTCHI', [["M'OCCUPER D'ELLE", 't', true]]); y = card(y, 'SA VIE', [['DURÉE DE VIE', 's', '1 SEM'], ['SON ÂGE', 's', 'MÛRE'], ['PERSONNALITÉ', 's', 'CÂLINE']]); }
  return g;
}
const out = process.argv[2] || '.'; fs.mkdirSync(out, { recursive: true });
const imgs = [[0, 'R1 · Général'], [2, 'R2 · Bien-être'], [3, 'R3 · Tamagotchi']].map(([t, l]) => ({ l, src: 'data:image/png;base64,' + A.png(page(t), 3).toString('base64') }));
fs.writeFileSync(path.join(out, 'sec_R1.png'), A.png(page(0), 3, 'F4F1EA'));
const html = `<!doctype html><html lang="fr"><head><meta charset="utf-8"><title>Pistache : réglages en pixel art</title>
<style>body{margin:0;background:#f4f1ea;color:#2b2a33;font:15px/1.5 system-ui,sans-serif;padding:28px;max-width:1150px}h1{font-size:22px;margin:0 0 6px}p{color:#55525e}.grid{display:flex;flex-wrap:wrap;gap:16px}figure{margin:0;text-align:center}img{image-rendering:pixelated;border-radius:10px}figcaption{font-size:13px;color:#55525e;margin-top:4px}</style></head>
<body><h1>Réglages en pixel art (proposition)</h1><p>Même style que la boutique et la fiche : pas de cadre Windows (nos propres boutons réduire / fermer), onglets à gauche avec icônes, cartes avec interrupteurs et réglages − / +. Dis-moi si ça te va et je l'applique à la vraie fenêtre.</p>
<div class="grid">${imgs.map(i => `<figure><img src="${i.src}"><figcaption>${i.l}</figcaption></figure>`).join('')}</div></body></html>`;
fs.writeFileSync(path.join(out, 'propositions6.html'), html);
console.log('ok');
