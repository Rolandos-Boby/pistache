// Fourth proposals board: thicker scarves, bows in many colours, outfits, a grass carpet, fluffy cushions, new balls.
// Usage: node proposals4.js <outDir>   → propositions4.html + sec_T..Y.png
const fs = require('fs'), path = require('path');
const SRC = fs.readFileSync(path.join(__dirname, 'gen3.js'), 'utf8');
let CORE = SRC.slice(0, SRC.indexOf('// small overlay sprites')).replace(/let P=\{by:[^\n]*\n/, 'let P=__P;\n');
const req = p => require(p.startsWith('./') ? path.join(__dirname, p.slice(2)) : p);
function art(P) { return new Function('__P', 'require', CORE + '\nreturn {frame, png, rgb2hsl, hsl2rgb, mix};')(P, req); }
const OY = 4;
const ADULT = { by: 22 + OY, bw: 32, bh: 22, bn: 3.0, ex: 9, ey: 9 + OY, er: 6.5, eyeR: 4.6, belly: { y: 26 + OY, w: 14, h: 12 }, blush: { x: 11, y: 16 + OY, w: 3 }, mouthY: 17 + OY, mouthW: 16 };
const A = art(ADULT), { png } = A;
const { EXTRA_OVER, grid } = req('./extras.js');
const G = (rows, pal) => rows.map(r => [...r].map(c => c === '.' ? '' : (c === 'o' ? '0E0D15' : (pal[c] || (() => { throw new Error('pal ' + c + ' in ' + r); })()))));
const blank = (w, h) => Array.from({ length: h }, () => Array(w).fill(''));
function stamp(dst, src, x0, y0) { src.forEach((r, y) => r.forEach((v, x) => { if (v && dst[y0 + y] && x0 + x >= 0 && x0 + x < dst[0].length) dst[y0 + y][x0 + x] = v; })); return dst; }
const clone = g => g.map(r => r.slice());
function row(grids, gap = 3) { const h = Math.max(...grids.map(g => g.length)); const w = grids.reduce((s, g) => s + g[0].length + gap, -gap); const out = blank(w, h); let x = 0; for (const g of grids) { stamp(out, g, x, h - g.length); x += g[0].length + gap; } return out; }
const ov = k => grid(EXTRA_OVER[k].rows, EXTRA_OVER[k].pal);
const shade = (c, d = 0.15) => { const [h, s, l] = A.rgb2hsl(c); return A.hsl2rgb(h, s, Math.max(0, Math.min(1, l - d))); };
const base = A.frame({ look: [0, 0], mouth: 'smile' });
const happy = A.frame({ lid: 'happy', mouth: 'grin', blush: 'K' });
const sleepy = A.frame({ lid: 'sleep', mouth: 'flat', blush: 'K' });
const wear = (g, item, x, y) => stamp(clone(g), item, x, y);

// ---------------------------------------------------------------- T. thicker scarves, right under the mouth
function scarf(c, stripe) {
  const d = shade(c), l = shade(c, -0.12);
  const g = blank(34, 14);
  const body = (x, y) => { const k = stripe && Math.floor(x / 3) % 2 === 0 ? stripe : c; return y === 1 ? l : (x % 4 === 2 ? d : k); };
  for (let x = 1; x < 33; x++) { g[0][x] = '0E0D15'; for (let y = 1; y <= 4; y++) g[y][x] = body(x, y); g[5][x] = '0E0D15'; }
  for (const y of [1, 2, 3, 4]) { g[y][0] = '0E0D15'; g[y][33] = '0E0D15'; }
  // knot and the two hanging ends
  for (let y = 4; y < 14; y++) for (let x = 21; x < 28; x++) {
    const edge = x === 21 || x === 27 || y === 13 || (x === 24 && y > 6);
    g[y][x] = edge ? '0E0D15' : body(x, y);
  }
  for (let y = 12; y < 14; y++) for (let x = 22; x < 27; x++) if ((x + y) % 2 === 0 && y === 12) g[y][x] = 'F4F4EE';     // fringe
  return g;
}
// ---------------------------------------------------------------- U. bows in many colours
const BOW = (c, dots) => { const g = G(['.oo...oo.', 'oCCo.oCCo', 'oCcCoCcCo', 'oCCoKoCCo', 'oCcCoCcCo', 'oCCo.oCCo', '.oo...oo.'], { C: c, c: dots || c, K: shade(c, 0.25) }); return g; };
// ---------------------------------------------------------------- V. outfits
const TUX = G([
  '........oooooooo........', '.....oooKKoWWoKKooo.....', '...ooKKKKoRRRRoKKKKoo...', '..oKKKKKKoRoRoRoKKKKKKo..'.slice(0, 24), '.oKKKKKKKoWWWWoKKKKKKKo.', '.oKKKKKKKoWBWWoKKKKKKKo.',
  '.oKKKKKKKoWWWWoKKKKKKKo.', '..oKKKKKKoWBWWoKKKKKKo..', '...ooKKKKoWWWWoKKKKoo...', '.....ooooooooooooo......'], { K: '2A2A33', W: 'F7F7F2', R: 'D8343F', B: '2A2A33' });
const CAPE = (() => { const g = blank(46, 26); for (let y = 0; y < 26; y++) { const half = 15 + y * 0.32; for (let x = 0; x < 46; x++) { const dx = Math.abs(x - 22.5); if (dx > half) continue; const edge = dx > half - 1 || y === 25; g[y][x] = edge ? '0E0D15' : (Math.floor(dx) % 7 === 3 ? 'AE2B32' : 'D8343F'); } } return g; })();
const MASK = G(['.oooooooooooooooooooooooo.', 'oKKKKKKKKKKKKKKKKKKKKKKKKo', 'oKK......KKKKKK......KKKKo','.ooooooooo......ooooooooo.'], { K: '2A2A33' });
function hero() { const s = blank(48, 46); stamp(s, CAPE, 1, 18); stamp(s, clone(base), 2, 2); for (let y = 0; y < 4; y++) for (let x = 0; x < 26; x++) { const v = MASK[y] && MASK[y][x]; if (v) s[2 + 8 + y][2 + 7 + x] = v; } return s; }
const OVERALLS = G([
  '..oo................oo..', '..oBo..............oBo..', '...oBo............oBo...', '....oBooooooooooooBo....', '....oBBBBBBBBBBBBBBo....', '....oBBBYBBBBBBYBBBo....', '....oBBBBBBBBBBBBBBo....',
  '....oBBBBBBoooBBBBBo....', '....oBBBBBBoBoBBBBBo....', '.....ooooooo.ooooooo.....'.slice(0, 24)], { B: '4F78B8', Y: 'F2C94C' });
const LEI = G(['oPPoYYoPPoWWoPPoYYoPPoWWoPPo', 'oPYPoYoPYPoWoPYPoYoPYPoWoPYPo'.slice(0, 28), '.oo..o..oo..o..oo..o..oo..o.'], { P: 'F08CB0', Y: 'F6D55C', W: 'F4F4EE' });
const SWEATER = (() => { const g = blank(34, 10); for (let y = 0; y < 10; y++) for (let x = 0; x < 34; x++) { const edge = y === 0 || y === 9 || x === 0 || x === 33; g[y][x] = edge ? '0E0D15' : (y === 3 || y === 6) ? 'F4F4EE' : ((x + y) % 4 === 0 && (y === 2 || y === 5 || y === 8) ? 'F4F4EE' : 'D8343F'); } return g; })();
const FLOWERCROWN = G(['.oo..oo..oo..oo..oo..oo.', 'oPPooYYooPPooBBooYYooPPo', 'oPYPoYWYoPYPoBWBoYWYoPYPo'.slice(0, 24), '.ooGGooGGooGGooGGooGGoo.'], { P: 'F08CB0', Y: 'F6D55C', W: 'FFFFFF', B: '6EC1F0', G: '5FAE3A' });
const HARDHAT = G(['.......oooooooooo.......', '.....ooYYYYYYYYYYoo.....', '....oYYYWYYYYYYYYYYo....', '...oYYYYYYYYYYYYYYYYo...', '.ooooooooooooooooooooooo', 'oYYYYYYYYYYYYYYYYYYYYYYo', '.oooooooooooooooooooooo.'], { Y: 'F2C94C', W: 'FFF6C8' });
function suit(g, outfit, x, y) { return wear(g, outfit, x, y); }

// ---------------------------------------------------------------- W. grass carpet (thin blades) and mushrooms
function blades(len, seed) {
  const g = blank(len, 9);
  for (let x = 0; x < len; x++) {
    const r = (Math.sin((x + seed) * 12.9898) * 43758.5453) % 1, h = 3 + Math.floor(Math.abs(r) * 6);
    if (Math.abs(r) < 0.18) continue;                      // little gaps between tufts
    const c = Math.abs(r) > 0.6 ? '8ED15A' : (Math.abs(r) > 0.35 ? '5FAE3A' : '4E9A3C');
    for (let y = 9 - h; y < 9; y++) g[y][x] = c;
    if (h > 6 && x + 1 < len) g[9 - h][x + 1] = g[9 - h][x + 1] || c;   // blade bending
  }
  return g;
}
const MUSH_R = G(['..oooooo..', '.oRRWRRRo.', 'oRWRRRRWRo', 'oRRRRWRRRo', '.oooooooo.', '...oWWo...', '...oWWo...', '..oooooo..'], { R: 'D8343F', W: 'F4F4EE' });
const MUSH_Y = G(['..oooooo..', '.oYYWYYYo.', 'oYWYYYYWYo', 'oYYYYWYYYo', '.oooooooo.', '...oWWo...', '...oWWo...', '..oooooo..'], { Y: 'F2C94C', W: 'FFF6C8' });
function grassScene(n) {
  const s = blank(150, 50);
  for (let x = 0; x < 150; x++) { s[48][x] = '3A3F4B'; s[49][x] = '2E3442'; }
  stamp(s, blades(150, n), 0, 39);
  stamp(s, A.frame({ look: [0, 0], mouth: 'smile' }), 60, 9);
  stamp(s, MUSH_R, 18, 40); if (n > 1) stamp(s, MUSH_Y, 120, 40);
  return s;
}

// ---------------------------------------------------------------- X. fluffy cushions: she sinks in (the front puff is drawn over her)
function cushion(c, kind) {
  const W = 52, H = 24, back = blank(W, H), front = blank(W, H);
  const d = shade(c), l = shade(c, -0.12);
  const inside = (x, y) => {
    if (kind === 'heart') { const u = (x - 25) / 23, v = (y - 8) / 9; return (u * u + Math.pow(v - Math.sqrt(Math.abs(u)) * 0.55, 2)) < 1.0 && y >= 1; }
    const u = (x - 25.5) / 25.5, v = (y - 12.5) / 11.5;
    if (Math.pow(Math.abs(u), 3) + Math.pow(Math.abs(v), 3) > 1) return false;   // rounded, puffy shape
    return y >= 1 + (kind === 'pouf' ? 3 : 5) * (1 - u * u);                     // soft dip in the middle where she sits

  };
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    if (!inside(x, y)) continue;
    const edge = !inside(x + 1, y) || !inside(x - 1, y) || !inside(x, y + 1) || !inside(x, y - 1);
    const shadeC = y > H - 6 ? d : (y < 10 ? l : c);
    let v = edge ? '0E0D15' : shadeC;
    if (!edge && kind !== 'heart' && (x === 12 || x === 26 || x === 40) && y === 15) v = d;      // tufted buttons
    back[y][x] = v;
    if (y >= 10) front[y][x] = v;                                                     // the front puff hides her feet
  }
  return { back, front };
}
function cushionScene(c, kind) {
  const s = blank(56, 56), cu = cushion(c, kind);
  stamp(s, cu.back, 2, 32); stamp(s, sleepy, 8, 12); stamp(s, cu.front, 2, 32);
  return s;
}
function cushionAlone(c, kind) { const s = blank(56, 26), cu = cushion(c, kind); stamp(s, cu.back, 2, 1); return s; }

// ---------------------------------------------------------------- Y. balls with a real look of their own
const BALLS = {
  'Ballon de plage': G(['...oooo...', '.ooRRWWoo.', '.oRRRWWWo.', 'oBBRRWWYYo', 'oBBBWWYYYo', 'oBBBGGYYYo', 'oBBGGGGYYo', '.oGGGGGGo.', '.ooGGGGoo.', '...oooo...'], { R: 'E0574A', W: 'F4F4EE', B: '4F8FD8', Y: 'F2C94C', G: '8ED15A' }),
  'Tennis': G(['...oooo...', '.ooYYYYoo.', '.oWWYYYYo.', 'oYYWWYYYYo', 'oYYYYWYYYo', 'oYYYYWYYYo', 'oYYYWWYYYo', '.oYWWYYYo.', '.ooYYYYoo.', '...oooo...'], { Y: 'D4E157', W: 'F4F4EE' }),
  'Basket': G(['...oooo...', '.ooOOkOoo.', '.oOOOkOOo.', 'okOOOkOOko', 'oOkkkkkkOo', 'oOOOOkOOOo', 'okOOOkOOko', '.oOOOkOOo.', '.ooOOkOoo.', '...oooo...'], { O: 'E8873A', k: '6E3A1A' }),
  'Foot': G(['...oooo...', '.ooWWWWoo.', '.oWWKKWWo.', 'oWKWKKWKWo', 'oWWWWWWWWo', 'oKWWKKWWKo', 'oWWKKKKWWo', '.oWWKKWWo.', '.ooWWWWoo.', '...oooo...'], { W: 'F4F4EE', K: '2A2A33' }),
  'Étoile pailletée': G(['...oooo...', '.ooPPPPoo.', '.oPPYPPPo.', 'oPPYYYPPWo', 'oPYYYYYPPo', 'oPPYYYPPPo', 'oPPYPYPPPo', '.oWPPPPPo.', '.ooPPPPoo.', '...oooo...'], { P: 'B38CE0', Y: 'F6D55C', W: 'FFFFFF' }),
  'Tête de grenouille': G(['..oo..oo..', '.oGGooGGo.', 'oGWKGGWKGo', 'oGGGGGGGGo', 'oGGGGGGGGo', 'oGoGGGGoGo', 'oGGooooGGo', '.oGGGGGGo.', '.ooGGGGoo.', '...oooo...'], { G: '7BC043', W: 'FFFFFF', K: '2A2A33' }),
};
const big = g => g.flatMap(r => [r.flatMap(v => [v, v]), r.flatMap(v => [v, v])]);
const small = g => g.filter((_, y) => y % 2 === 0 || y === 5).map(r => r.filter((_, x) => x % 2 === 0 || x === 5));

// ---------------------------------------------------------------- board
const out = process.argv[2] || '.'; fs.mkdirSync(out, { recursive: true });
const img = (g, sc) => 'data:image/png;base64,' + png(g, sc).toString('base64');
const sections = [];
const add = (title, intro, items, sc = 4) => { sections.push({ title, intro, items: items.map(([label, g, s]) => ({ label, src: img(g, s || sc) })) }); fs.writeFileSync(path.join(out, 'sec_' + title[0] + '.png'), png(row(items.map(it => it[1]), 4), 3, 'F4F1EA')); };
add('T. Écharpes plus épaisses, juste sous la bouche', 'Bande plus large, un noeud et deux pans qui tombent avec des franges.', [
  ['T1 · Rouge', wear(base, scarf('D8343F'), 3, 23)], ['T2 · Bleue', wear(base, scarf('4F8FD8'), 3, 23)], ['T3 · Jaune', wear(base, scarf('F2C94C'), 3, 23)],
  ['T4 · Verte sapin', wear(base, scarf('2F7A4A'), 3, 23)], ['T5 · Rayée rouge et blanc', wear(base, scarf('D8343F', 'F4F4EE'), 3, 23)]]);
add('U. Noeuds de toutes les couleurs', 'Sur le côté de la tête.', [
  ['U1 · Rose', wear(base, BOW('F08CB0'), 5, 4)], ['U2 · Rouge', wear(base, BOW('D8343F'), 5, 4)], ['U3 · Bleu ciel', wear(base, BOW('6EC1F0'), 5, 4)], ['U4 · Jaune', wear(base, BOW('F2C94C'), 5, 4)],
  ['U5 · Violet', wear(base, BOW('B38CE0'), 5, 4)], ['U6 · Blanc', wear(base, BOW('F4F4EE'), 5, 4)], ['U7 · Rose à pois', wear(base, BOW('F08CB0', 'FFFFFF'), 5, 4)]]);
add('V. Tenues complètes', 'Smoking avec noeud papillon, super-héroïne (cape et masque), salopette, collier de fleurs, pull de Noël, couronne de fleurs, casque de chantier.', [
  ['V1 · Smoking', wear(happy, TUX, 8, 22)], ['V2 · Super-héroïne', hero()], ['V3 · Salopette', wear(base, OVERALLS, 8, 26)], ['V4 · Collier de fleurs', wear(happy, LEI, 6, 24)],
  ['V5 · Pull de Noël', wear(base, SWEATER, 3, 24)], ['V6 · Couronne de fleurs', wear(happy, FLOWERCROWN, 8, 3)], ['V7 · Casque de chantier', wear(base, HARDHAT, 8, 1)]], 4);
add('W. Tapis d\'herbe (brins fins) et champignons', 'Une rangée de petits brins d\'herbe fins (pas un bloc), avec un ou deux champignons. Posés en bas à droite ou en bas à gauche de l\'écran, depuis un « mode décoration » : en dehors de ce mode, la déco ne se clique pas (la souris passe au travers).', [
  ['W1 · Herbe + champignon rouge', grassScene(1)], ['W2 · Herbe + champignons rouge et jaune', grassScene(2)]], 4);
add('X. Coussins moelleux (elle s\'enfonce dedans)', 'Plus gros, bombés, avec des capitons ; le bord avant passe devant elle, elle est un peu cachée dedans.', [
  ['X1 · Coussin bleu', cushionScene('6EC1F0', 'rect')], ['X2 · Pouf rose', cushionScene('F08CB0', 'pouf')], ['X3 · Coussin violet', cushionScene('B38CE0', 'rect')],
  ['X4 · Les couleurs', row([cushionAlone('6EC1F0', 'rect'), cushionAlone('F2C94C', 'rect'), cushionAlone('8ED15A', 'pouf'), cushionAlone('E0574A', 'rect')], 2), 3]], 4);
add('Y. Balles avec un vrai style', 'Chacune a son look ; existe en petite (plus rapide) et en grosse (plus lente, rebondit plus).', [
  ...Object.entries(BALLS).map(([n, g], i) => ['Y' + (i + 1) + ' · ' + n, g, 6]), ['Y7 · Petite / grosse (plage)', row([small(BALLS['Ballon de plage']), BALLS['Ballon de plage'], big(BALLS['Ballon de plage'])], 3), 4]], 6);

const html = `<!doctype html><html lang="fr"><head><meta charset="utf-8"><title>Pistache : propositions (4)</title>
<style>body{margin:0;background:#f4f1ea;color:#2b2a33;font:15px/1.5 system-ui,sans-serif;padding:28px;max-width:1150px}
h1{font-size:22px;margin:0 0 6px}p.sub{color:#6b6873;margin:0 0 22px}section{background:#fff;border-radius:14px;padding:16px 18px;margin-bottom:16px;box-shadow:0 1px 3px #0001}
h2{font-size:16px;margin:0 0 4px}section p{margin:0 0 12px;color:#55525e;font-size:14px}.grid{display:flex;flex-wrap:wrap;gap:14px;align-items:flex-end}
figure{margin:0;text-align:center}figure img{image-rendering:pixelated;background:#f7f5ef;border-radius:10px;padding:6px}figcaption{font-size:12.5px;color:#55525e;margin-top:4px;max-width:330px}</style></head>
<body><h1>Pistache : écharpes, noeuds, tenues, herbe, coussins, balles</h1><p class="sub">Dis-moi ce que tu valides en citant les repères (ex. « T5 OK, V1 et V2, X2 »).</p>
${sections.map(s => `<section><h2>${s.title}</h2><p>${s.intro}</p><div class="grid">${s.items.map(it => `<figure><img src="${it.src}"><figcaption>${it.label}</figcaption></figure>`).join('')}</div></section>`).join('\n')}
</body></html>`;
fs.writeFileSync(path.join(out, 'propositions4.html'), html);
console.log('ok');
