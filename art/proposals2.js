// Second proposals board: elder stages (new A6 / A7), a simpler round trampoline, the shower and dirt spots.
// Usage: node proposals2.js <outDir>   → propositions2.html + sec_J/K/L.png
const fs = require('fs'), path = require('path');
const SRC = fs.readFileSync(path.join(__dirname, 'gen3.js'), 'utf8');
let CORE = SRC.slice(0, SRC.indexOf('// small overlay sprites')).replace(/(?:const|let) P=\{by:[^\n]*\n/, 'let P=__P;\n');
function art(P) { return new Function('__P', 'require', CORE + '\nreturn {frame, png, PAL, rgb2hsl, hsl2rgb, mix, W, H};')(P, require); }
const OY = 4;
const ADULT = { by: 22 + OY, bw: 32, bh: 22, bn: 3.0, ex: 9, ey: 9 + OY, er: 6.5, eyeR: 4.6, belly: { y: 26 + OY, w: 14, h: 12 }, blush: { x: 11, y: 16 + OY, w: 3 }, mouthY: 17 + OY, mouthW: 16 };
const OLD = Object.assign({}, ADULT, { bw: 33, bh: 23, belly: { y: 26 + OY, w: 16, h: 13 } });
const A = art(ADULT), O = art(OLD), { png } = A;
const G = (rows, pal) => rows.map(r => [...r].map(c => c === '.' ? '' : (c === 'o' ? '0E0D15' : (pal[c] || (() => { throw new Error('pal ' + c + ' in ' + r); })()))));
const blank = (w, h) => Array.from({ length: h }, () => Array(w).fill(''));
function stamp(dst, src, x0, y0) { src.forEach((r, y) => r.forEach((v, x) => { if (v && dst[y0 + y] && x0 + x >= 0 && x0 + x < dst[0].length) dst[y0 + y][x0 + x] = v; })); return dst; }
const flipH = g => g.map(r => r.slice().reverse());
function row(grids, gap = 3) { const h = Math.max(...grids.map(g => g.length)); const w = grids.reduce((s, g) => s + g[0].length + gap, -gap); const out = blank(w, h); let x = 0; for (const g of grids) { stamp(out, g, x, h - g.length); x += g[0].length + gap; } return out; }
const GREENS = ['2F6B3A', '4E9A3C', '7BC043', '95D150', 'CDEB7A'];
const aged = (g, k) => g.map(r => r.map(v => { if (!GREENS.includes(v)) return v; const [h, s, l] = A.rgb2hsl(v); return A.hsl2rgb(h - 6 * k, s * (1 - 0.45 * k), Math.min(1, l * (1 + 0.03 * k))); }));
const WH = { W: 'F6F5EE', G: 'D2D8DE', S: 'A9B2BC' };

// ---- elder pieces: drawn as the left half of a 40x40 overlay, mirrored to the right ----
const HAIR = { W: 'F6F5EE', G: 'D2D8DE', o: '8E98A3' };
function half(layers) {
  const g = blank(40, 40);
  for (const [y0, rows] of layers) rows.forEach((r, dy) => [...r].forEach((c, x) => { if (c !== '.') g[y0 + dy][x] = HAIR[c]; }));
  for (let y = 0; y < 40; y++) for (let x = 0; x < 20; x++) if (g[y][x]) g[y][39 - x] = g[y][x];
  return g;
}
const L_BROWS = [8,["........oooooo......","......ooWWWWWWo.....",".....oWWWGWoo.......","....oWWWoo..........","...oWWo.............","...oWo..............","....o..............."]];
const L_BROWS_S = [9,[".......ooooo........","......oWWWWWo.......",".......ooooo........"]];
const L_MUST = [18,["...............ooooo",".............ooWWWWW","...........ooWWGWWWW","..........oWWo......","..........oWo.......","..........oWo.......","...........oWo......","............o......."]];
const L_GOATEE = [22,["...............oWWWW","...............oWGWW","...............oWWWG","................oWWW","................oWGW","................oWWW",".................oWG",".................oWW","..................oW","..................oW","...................o"]];
const L_MUST_S = [18,["...............ooooo",".............ooWWWWW","............oWWGWWWW",".............ooooooo"]];
const L_LONG = [32,["..................oW","..................oW","...................o"]];
const L_ROUND = [22,["...........oo.......","..........oWWo...ooo",".........oWWWWoooWWW","........oWWGWWWWWWWG","........oWWWWWWGWWWW","........oWGWWWWWWWWW",".........oWWWGWWWGWW","..........oWWWWWWWWW","...........ooWWGWWWW",".............oooWWWW","................oooo"]];
const CANE = G(['.oooo.', 'oNNNNo', 'oNooNo', 'oNo.oo', 'oNo...', 'oNo...', 'oNo...', 'oNo...', 'oNo...', 'oNo...', 'oNo...', 'oNo...', 'oNo...', 'oNo...', 'oNo...', 'oNo...', 'oNo...', 'oKo...', '.o....'], { N: 'A0703E', K: '6E4A26' });
const TUFT = G(['.o.o.', 'oWoWo', '.WWW.'], { W: 'F6F5EE' });
function freckles(g) { for (const [x, y] of [[11, 18], [13, 19], [28, 18], [26, 19], [12, 22]]) if (g[y][x] && GREENS.includes(g[y][x])) g[y][x] = '6B8F4E'; return g; }
function elder(kind, happy) {
  const base = kind === 'mature' ? A : O;
  let g = base.frame(happy ? { lid: 'happy', mouth: 'grin', blush: 'K' } : (kind === 'mature' ? { look: [0, 0], mouth: 'smile' } : { lid: 'half', look: [0, 0], mouth: 'smile' }));
  g = aged(g, kind === 'mature' ? 0.3 : 0.6);
  freckles(g);
  if (kind === 'mature') return stamp(g, half([L_BROWS_S]), 0, 0);
  const dy = happy ? 2 : 0, sh = l => [l[0] + dy, l[1]];
  const layers = [L_BROWS];
  if (kind === 'long' || kind === 'cane') layers.push(L_MUST, sh(L_GOATEE));
  if (kind === 'cane') layers.push(sh(L_LONG));
  if (kind === 'round') layers.push(L_MUST_S, sh(L_ROUND));
  stamp(g, half(layers), 0, 0);
  if (kind === 'cane') { const s = blank(48, 40); stamp(s, g, 0, 0); stamp(s, TUFT, 18, 3); stamp(s, CANE, 38, 20); return s; }
  return g;
}

// ---- trampolines: round, seen slightly from the front ----
function trampoline(style) {
  const w = 34, h = 17, a = 16, b = 5, cx = 17, cy = 6;
  const g = blank(w, h);
  const col = {
    simple: { rim: '5E7FA6', rimL: '8DB0D6', mat: '2E3442', leg: '4A5A70' },
    lily: { rim: '4E9A3C', rimL: '7BC043', mat: '5FAE3A', leg: null },
    wood: { rim: 'B07A45', rimL: 'D9A56A', mat: 'EADBB8', leg: '8A5A30' } }[style];
  if (col.leg) for (const lx of [cx - a + 3, cx, cx + a - 4]) for (let y = cy + b; y < cy + b + 6; y++) { g[y][lx] = '0E0D15'; g[y][lx + 1] = col.leg; g[y][lx + 2] = '0E0D15'; }
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const d = ((x + 0.5 - cx) / a) ** 2 + ((y + 0.5 - cy) / b) ** 2;
    if (d > 1) continue;
    const edge = ((x + 1.5 - cx) / a) ** 2 + ((y + 0.5 - cy) / b) ** 2 > 1 || ((x - 0.5 - cx) / a) ** 2 + ((y + 0.5 - cy) / b) ** 2 > 1 || ((x + 0.5 - cx) / a) ** 2 + ((y + 1.5 - cy) / b) ** 2 > 1 || ((x + 0.5 - cx) / a) ** 2 + ((y - 0.5 - cy) / b) ** 2 > 1;
    if (edge) { g[y][x] = '0E0D15'; continue; }
    if (style === 'lily') {
      const notch = x >= cx - 1 && x <= cx + 1 && y < cy;
      g[y][x] = notch ? '' : (d > 0.7 ? col.rimL : ((x - cx) % 5 === 0 ? '4E9A3C' : col.mat));
    } else g[y][x] = d > 0.55 ? (y < cy ? col.rimL : col.rim) : col.mat;
  }
  if (style === 'lily') stamp(g, G(['.oo.', 'oPPo', 'oPpo', '.oo.'], { P: 'F7B6CF', p: 'E07FA6' }), 27, 2);
  return g;
}
function bounceScene(t) {
  const s = blank(40, 56); stamp(s, A.frame({ lid: 'laugh', mouth: 'grin', blush: 'K', stretch: 2 }), 0, 0);
  stamp(s, trampoline(t), 3, 42); return s;
}

// ---- shower ----
const CURSOR = G(['o.........', 'oo........', 'oWo.......', 'oWWo......', 'oWWWo.....', 'oWWWWo....', 'oWWWWWo...', 'oWWWWWWo..', 'oWWWWoooo.', 'oWWoWo....', 'oWo.oWo...', 'oo..oWo...', '.....oo...'], { W: 'FFFFFF' });
const HEAD_SMALL = G(['........oo..', '.......oGGo.', '......oGHo..', '..ooooGHo...', '.oHHHHHGo...', 'oGGGGGGGo...', 'oooooooo....'], { G: 'A9B4C2', H: 'D3DAE3' });
const HEAD_BIG = G([
  '..............oo', '.............oHo', '............oHGo', '...........oHGo.', '..........oHGo..', '...ooooooooHGo..', '..oHHHHHHHHGo...',
  '.oHHHHHHHHHHGo..', 'oGGGGGGGGGGGGGo.', 'oBoBoBoBoBoBoBo.', '.o.o.o.o.o.o.o..'], { G: '9AA6B5', H: 'D6DDE6', B: '6EC1F0' });
const DROP = G(['B', 'b'], { B: '8FD3F4', b: '4FA8D8' });
const FOAM = G(['.oo..oo.', 'oWWooWWo', 'oWWWWWWo', '.oWWWWo.', '..oooo..'], { W: 'FFFFFF' });
function showerScene(big, foam) {
  const s = blank(48, 66), head = big ? HEAD_BIG : HEAD_SMALL, hx = big ? 12 : 15, hy = 2;
  let f = A.frame({ lid: 'happy', mouth: 'grin', blush: 'K', squash: 1 });
  stamp(s, f, 4, 26);
  const x0 = hx + 1, x1 = hx + (big ? 14 : 7);
  for (let i = 0; i < 26; i++) { const x = x0 + (i * 5) % (x1 - x0), y = hy + head.length + 1 + (i * 7) % 22; stamp(s, DROP, x, y); }
  if (foam) { stamp(s, FOAM, 9, 29); stamp(s, FOAM, 27, 30); }
  stamp(s, head, hx, hy);
  stamp(s, CURSOR, hx + head[0].length - 3, hy - 1 + (big ? 0 : 0));
  return s;
}
// dirt spots: old crosses vs new round blobs
const MUD_OLD = G(['.N.', 'NMN', '.N.'], { N: '8A6136', M: 'A87A48' });
const MUD_NEW = [G(['.NN.', 'NMMN', '.NN.'], { N: '7A5530', M: 'A07448' }), G(['NN', 'NM'], { N: '7A5530', M: 'A07448' }), G(['.N.', 'NNN'], { N: '7A5530' })];
const SPOTS = [[11, 18], [26, 19], [15, 25], [24, 26], [20, 16], [8, 24], [31, 23], [13, 31], [28, 31]];
function dirty(n, style) {
  const g = A.frame({ look: [0, 0], mouth: n > 5 ? 'frown' : 'smile' });
  for (let i = 0; i < n; i++) { const [x, y] = SPOTS[i]; stamp(g, style === 'old' ? MUD_OLD : MUD_NEW[i % 3], x - 1, y - 1); }
  return g;
}
function sparkleScene() {
  const s = blank(48, 44); stamp(s, A.frame({ lid: 'sparkle', mouth: 'grin', blush: 'K' }), 4, 4);
  const ST = G(['..o..', '.oWo.', 'oWYWo', '.oWo.', '..o..'], { W: 'FFFFFF', Y: 'FFE27A' });
  stamp(s, ST, 1, 6); stamp(s, ST, 41, 10); stamp(s, ST, 38, 30); stamp(s, G(['o', ''].slice(0, 1), {}), 0, 0);
  return s;
}

// ---- board ----
const out = process.argv[2] || '.'; fs.mkdirSync(out, { recursive: true });
const img = (g, sc) => 'data:image/png;base64,' + png(g, sc).toString('base64');
const sections = [];
const add = (title, intro, items, sc = 4) => { sections.push({ title, intro, items: items.map(([label, g, s]) => ({ label, src: img(g, s || sc) })) }); fs.writeFileSync(path.join(out, 'sec_' + title[0] + '.png'), png(row(items.map(it => it[1]), 4), 3, 'F4F1EA')); };
const pair = k => row([elder(k, false), elder(k, true)], 2);
if (process.env.J_BIG) fs.writeFileSync(process.env.J_BIG, png(row(['mature', 'long', 'round', 'cane'].map(k => pair(k)), 4), 5, 'F4F1EA'));
add('J. Les derniers âges (à la place de A6 et A7)', 'Plus de lunettes seules : J0 pour la grenouille « mûre » (petits sourcils, taches de l\'âge, couleurs un peu passées), puis trois idées d\'ancienne au choix pour le dernier âge.', [
  ['J0 · Mûre (nouveau A6)', pair('mature')], ['J1 · Ancienne, longue barbe', pair('long')], ['J2 · Ancienne, barbe ronde + moustache', pair('round')], ['J3 · Ancienne à canne et mèche', pair('cane')]], 4);
add('K. Trampoline rond et sobre', 'Vu légèrement de face, sans rayures. Elle rebondit dessus en rigolant.', [
  ['K1 · Simple bleu-gris', bounceScene('simple')], ['K2 · Nénuphar (sans pieds)', bounceScene('lily')], ['K3 · Bois clair', bounceScene('wood')]], 4);
add('L. Douche et saleté', 'Tu tiens le pommeau avec la souris et tu arroses sa tête. Elle se salit doucement avec le temps ; la douche enlève les taches.', [
  ['L1 · Petit pommeau (actuel)', showerScene(false, false)], ['L2 · Grand pommeau + mousse', showerScene(true, true)],
  ['L3 · Taches actuelles (croix)', dirty(6, 'old')], ['L4 · Nouvelles taches : un peu sale', dirty(3, 'new')], ['L5 · Nouvelles taches : très sale', dirty(8, 'new')], ['L6 · Toute propre après', sparkleScene()]], 4);

const html = `<!doctype html><html lang="fr"><head><meta charset="utf-8"><title>Pistache : propositions (2)</title>
<style>body{margin:0;background:#f4f1ea;color:#2b2a33;font:15px/1.5 system-ui,sans-serif;padding:28px;max-width:1100px}
h1{font-size:22px;margin:0 0 6px}p.sub{color:#6b6873;margin:0 0 22px}section{background:#fff;border-radius:14px;padding:16px 18px;margin-bottom:16px;box-shadow:0 1px 3px #0001}
h2{font-size:16px;margin:0 0 4px}section p{margin:0 0 12px;color:#55525e;font-size:14px}.grid{display:flex;flex-wrap:wrap;gap:14px;align-items:flex-end}
figure{margin:0;text-align:center}figure img{image-rendering:pixelated;background:#f7f5ef;border-radius:10px;padding:6px}figcaption{font-size:12.5px;color:#55525e;margin-top:4px;max-width:260px}</style></head>
<body><h1>Pistache : nouvelles propositions</h1><p class="sub">Dis-moi ce que tu valides en citant les repères (ex. « J0 OK, J2, K2, L2 + L5 »).</p>
${sections.map(s => `<section><h2>${s.title}</h2><p>${s.intro}</p><div class="grid">${s.items.map(it => `<figure><img src="${it.src}"><figcaption>${it.label}</figcaption></figure>`).join('')}</div></section>`).join('\n')}
</body></html>`;
fs.writeFileSync(path.join(out, 'propositions2.html'), html);
console.log('ok');
