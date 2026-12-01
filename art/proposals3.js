// Third proposals board: pixel-art shop page, accessories (glasses, scarves, bow, nightcap), ground decorations,
// the bed-time routine, shop extras (balls, shower heads), rare visitors, happy reactions.
// Usage: node proposals3.js <outDir>   → propositions3.html + sec_M..S.png
const fs = require('fs'), path = require('path');
const SRC = fs.readFileSync(path.join(__dirname, 'gen3.js'), 'utf8');
let CORE = SRC.slice(0, SRC.indexOf('// small overlay sprites')).replace(/(?:const|let) P=\{by:[^\n]*\n/, 'let P=__P;\n');
const req = p => require(p.startsWith('./') ? path.join(__dirname, p.slice(2)) : p);
function art(P) { return new Function('__P', 'require', CORE + '\nreturn {frame, png, rgb2hsl, hsl2rgb, mix, W, H};')(P, req); }
const OY = 4;
const ADULT = { by: 22 + OY, bw: 32, bh: 22, bn: 3.0, ex: 9, ey: 9 + OY, er: 6.5, eyeR: 4.6, belly: { y: 26 + OY, w: 14, h: 12 }, blush: { x: 11, y: 16 + OY, w: 3 }, mouthY: 17 + OY, mouthW: 16 };
const A = art(ADULT), { png } = A;
const { EXTRA_OVER, HATS, grid } = req('./extras.js');
const G = (rows, pal) => rows.map(r => [...r].map(c => c === '.' ? '' : (c === 'o' ? '0E0D15' : (pal[c] || (() => { throw new Error('pal ' + c + ' in ' + r); })()))));
const blank = (w, h, c = '') => Array.from({ length: h }, () => Array(w).fill(c));
function stamp(dst, src, x0, y0) { src.forEach((r, y) => r.forEach((v, x) => { if (v && dst[y0 + y] && x0 + x >= 0 && x0 + x < dst[0].length) dst[y0 + y][x0 + x] = v; })); return dst; }
const flipH = g => g.map(r => r.slice().reverse());
const clone = g => g.map(r => r.slice());
function row(grids, gap = 3) { const h = Math.max(...grids.map(g => g.length)); const w = grids.reduce((s, g) => s + g[0].length + gap, -gap); const out = blank(w, h); let x = 0; for (const g of grids) { stamp(out, g, x, h - g.length); x += g[0].length + gap; } return out; }
const ov = k => grid(EXTRA_OVER[k].rows, EXTRA_OVER[k].pal);
const scale2 = g => { const o = blank(g[0].length * 2, g.length * 2); g.forEach((r, y) => r.forEach((v, x) => { if (v) { o[y * 2][x * 2] = o[y * 2][x * 2 + 1] = o[y * 2 + 1][x * 2] = o[y * 2 + 1][x * 2 + 1] = v; } })); return o; };
const recolor = (g, map) => g.map(r => r.map(v => map[v] || v));

// ---------------------------------------------------------------- tiny pixel font (5x7), capitals + digits + accents
const FONT = {
  A: ['.###.', '#...#', '#...#', '#####', '#...#', '#...#', '#...#'], B: ['####.', '#...#', '#...#', '####.', '#...#', '#...#', '####.'], C: ['.###.', '#...#', '#....', '#....', '#....', '#...#', '.###.'],
  D: ['####.', '#...#', '#...#', '#...#', '#...#', '#...#', '####.'], E: ['#####', '#....', '#....', '####.', '#....', '#....', '#####'], F: ['#####', '#....', '#....', '####.', '#....', '#....', '#....'],
  G: ['.###.', '#...#', '#....', '#.###', '#...#', '#...#', '.####'], H: ['#...#', '#...#', '#...#', '#####', '#...#', '#...#', '#...#'], I: ['.###.', '..#..', '..#..', '..#..', '..#..', '..#..', '.###.'],
  J: ['..###', '...#.', '...#.', '...#.', '#..#.', '#..#.', '.##..'], K: ['#...#', '#..#.', '#.#..', '##...', '#.#..', '#..#.', '#...#'], L: ['#....', '#....', '#....', '#....', '#....', '#....', '#####'],
  M: ['#...#', '##.##', '#.#.#', '#.#.#', '#...#', '#...#', '#...#'], N: ['#...#', '##..#', '#.#.#', '#..##', '#...#', '#...#', '#...#'], O: ['.###.', '#...#', '#...#', '#...#', '#...#', '#...#', '.###.'],
  P: ['####.', '#...#', '#...#', '####.', '#....', '#....', '#....'], Q: ['.###.', '#...#', '#...#', '#...#', '#.#.#', '#..#.', '.##.#'], R: ['####.', '#...#', '#...#', '####.', '#.#..', '#..#.', '#...#'],
  S: ['.####', '#....', '#....', '.###.', '....#', '....#', '####.'], T: ['#####', '..#..', '..#..', '..#..', '..#..', '..#..', '..#..'], U: ['#...#', '#...#', '#...#', '#...#', '#...#', '#...#', '.###.'],
  V: ['#...#', '#...#', '#...#', '#...#', '#...#', '.#.#.', '..#..'], W: ['#...#', '#...#', '#...#', '#.#.#', '#.#.#', '##.##', '#...#'], X: ['#...#', '#...#', '.#.#.', '..#..', '.#.#.', '#...#', '#...#'],
  Y: ['#...#', '#...#', '.#.#.', '..#..', '..#..', '..#..', '..#..'], Z: ['#####', '....#', '...#.', '..#..', '.#...', '#....', '#####'],
  'É': ['..#..', '#####', '#....', '####.', '#....', '#....', '#####'], 'È': ['.#...', '#####', '#....', '####.', '#....', '#....', '#####'], 'À': ['.#...', '..#..', '.###.', '#...#', '#####', '#...#', '#...#'],
  'Ê': ['.#.#.', '#####', '#....', '####.', '#....', '#....', '#####'], 'Ç': ['.###.', '#...#', '#....', '#....', '#...#', '.###.', '..#..'],
  0: ['.###.', '#..##', '#.#.#', '#.#.#', '#.#.#', '##..#', '.###.'], 1: ['..#..', '.##..', '..#..', '..#..', '..#..', '..#..', '.###.'], 2: ['.###.', '#...#', '....#', '...#.', '..#..', '.#...', '#####'],
  3: ['####.', '....#', '....#', '.###.', '....#', '....#', '####.'], 4: ['...#.', '..##.', '.#.#.', '#..#.', '#####', '...#.', '...#.'], 5: ['#####', '#....', '####.', '....#', '....#', '#...#', '.###.'],
  6: ['.###.', '#....', '#....', '####.', '#...#', '#...#', '.###.'], 7: ['#####', '....#', '...#.', '..#..', '..#..', '..#..', '..#..'], 8: ['.###.', '#...#', '#...#', '.###.', '#...#', '#...#', '.###.'],
  9: ['.###.', '#...#', '#...#', '.####', '....#', '....#', '.###.'], ' ': ['.....', '.....', '.....', '.....', '.....', '.....', '.....'], "'": ['..#..', '..#..', '.....', '.....', '.....', '.....', '.....'],
  ':': ['.....', '..#..', '.....', '.....', '.....', '..#..', '.....'], '.': ['.....', '.....', '.....', '.....', '.....', '.....', '..#..'], '-': ['.....', '.....', '.....', '.###.', '.....', '.....', '.....'],
  '!': ['..#..', '..#..', '..#..', '..#..', '..#..', '.....', '..#..'], '+': ['.....', '..#..', '..#..', '#####', '..#..', '..#..', '.....'],
};
function text(g, s, x, y, color, sh) {
  for (const ch of s.toUpperCase()) {
    const gl = FONT[ch] || FONT[' '];
    gl.forEach((r, dy) => [...r].forEach((c, dx) => { if (c === '#' && g[y + dy] && x + dx < g[0].length) { if (sh && g[y + dy + 1]) g[y + dy + 1][x + dx + 1] = g[y + dy + 1][x + dx + 1] || sh; g[y + dy][x + dx] = color; } }));
    x += 6;
  }
  return x;
}
const textW = s => s.length * 6 - 1;
function box(g, x, y, w, h, fill, line, r = 2) {
  for (let yy = y; yy < y + h; yy++) for (let xx = x; xx < x + w; xx++) {
    const cx = xx < x + r ? x + r : xx >= x + w - r ? x + w - r - 1 : xx, cy = yy < y + r ? y + r : yy >= y + h - r ? y + h - r - 1 : yy;
    const d = Math.hypot(xx - cx, yy - cy); if (d > r + 0.3) continue;
    const edge = xx === x || yy === y || xx === x + w - 1 || yy === y + h - 1 || d > r - 0.7;
    g[yy][xx] = edge ? line : fill;
  }
}

// ---------------------------------------------------------------- M. the shop page
function shopPage(tab) {
  const W = 236, H = 156, g = blank(W, H);
  box(g, 0, 0, W, H, 'F7F1DC', '2F6B3A', 4);
  box(g, 2, 2, W - 4, 20, '7BC043', '7BC043', 3);
  for (let x = 3; x < W - 3; x++) g[21][x] = '4E9A3C';
  stamp(g, A.frame({ lid: 'happy', mouth: 'grin', blush: 'K' }).slice(6, 24).map(r => r.slice(4, 36)), 3, 3);
  text(g, 'BOUTIQUE', 40, 8, 'FFFFFF', '2F6B3A');
  stamp(g, ov('coin'), W - 44, 9); text(g, '129', W - 36, 8, 'FFFFFF', '2F6B3A');
  const tabs = [['m_eat', 'MANGER'], ['m_play', 'JOUER'], ['m_care', 'SOINS'], ['m_dress', 'HABITS'], ['deco', 'DÉCO']];
  const tw = 44;
  tabs.forEach(([ic, name], i) => {
    const x = 6 + i * (tw + 1), sel = i === tab;
    box(g, x, 25, tw, 22, sel ? 'FFFDF4' : 'E9E0BE', sel ? '7BC043' : 'C9BC8E', 2);
    const icon = ic === 'deco' ? MUSH : ov(ic);
    stamp(g, icon, x + Math.floor((tw - icon[0].length) / 2), 27 + Math.floor((10 - icon.length) / 2));
    text(g, name, x + Math.floor((tw - textW(name)) / 2), 38, sel ? '2F6B3A' : '8A7E5A');
  });
  const items = tab === 3 ? [
    [ovHat('crown'), 'COURONNE', '30', 'own'], [GL(blank(40,40))[0].slice(6,20).map(r=>r.slice(4,37)), 'LUNETTES', '12', ''], [SCARF('D8343F').map(r=>r.slice(8)), 'ÉCHARPE', '15', 'worn'],
    [ovHat('witch'), 'SORCIÈRE', '20', ''], [GL(blank(40,40))[2].slice(6,20).map(r=>r.slice(4,37)), 'SOLAIRES', '18', ''], [BOW('F08CB0'), 'NOEUD', '10', '']] : [
    [ov('m_hop'), 'SAUTERELLE', '5', ''], [ov('m_drag'), 'LIBELLULE', '8', ''], [ov('m_gold'), 'DORÉE', '25', ''],
    [ov('m_pill'), 'MÉDICAMENT', '15', ''], [ov('btn_food'), 'MOUCHES X5', '6', ''], [ov('m_eat'), 'FESTIN', '20', '']];
  items.forEach(([ic, name, price, st], i) => {
    const cx = 6 + (i % 3) * 76, cy = 52 + Math.floor(i / 3) * 50;
    box(g, cx, cy, 72, 46, st === 'worn' ? 'EAF6DA' : 'FFFDF4', st === 'worn' ? '7BC043' : 'C9BC8E', 3);
    const icon = ic[0].length <= 13 ? scale2(ic) : ic;
    stamp(g, icon, cx + Math.floor((72 - icon[0].length) / 2), cy + 3 + Math.max(0, Math.floor((22 - icon.length) / 2)));
    text(g, name, cx + Math.floor((72 - textW(name)) / 2), cy + 26, '34332C');
    if (st === 'own') { box(g, cx + 14, cy + 35, 44, 9, 'C9BC8E', 'C9BC8E', 2); text(g, 'ACHETÉ', cx + 18, cy + 36, 'FFFFFF'); }
    else if (st === 'worn') { box(g, cx + 17, cy + 35, 38, 9, '7BC043', '7BC043', 2); text(g, 'PORTÉ', cx + 21, cy + 36, 'FFFFFF'); }
    else { box(g, cx + 18, cy + 35, 36, 9, '7BC043', '4E9A3C', 2); stamp(g, ov('coin'), cx + 21, cy + 37); text(g, price, cx + 28, cy + 36, 'FFFFFF'); }
  });
  return g;
}
function ovHat(k) { const h = HATS[k]; return grid(h.rows, h.pal); }

// ---------------------------------------------------------------- N. accessories
// glasses drawn around her eyes (eye centres 11,13 and 29,13): rings, coloured frames, dark sun lenses
function glassesOn(g0, frame, lens, sun) {
  const g = clone(g0);
  for (const cx of [11, 29]) for (let y = 6; y <= 20; y++) for (let x = cx - 8; x <= cx + 8; x++) {
    const d = Math.hypot(x + 0.5 - (cx + 0.5), y + 0.5 - 13.5);
    if (d >= 5.3 && d < 6.5) g[y][x] = frame;
    else if (sun && d < 5.3 && y <= 16) g[y][x] = lens;
    else if (lens && !sun && d < 5.3 && (x + y) % 5 === 0 && y < 12) g[y][x] = lens;
  }
  for (let x = 17; x <= 23; x++) g[11][x] = frame;
  return g;
}
const GL = (g) => [glassesOn(g, '0E0D15', 'FFFFFF', false), glassesOn(g, 'D8343F', 'FFFFFF', false), glassesOn(g, '2A2A33', '2A2A33', true)];
const SCARF = c => G(['oooooooooooooooooooooooooooooooo', 'oCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCo', 'oCcCCcCCcCCcCCcCCcCCcCCcCCcCCcCo', 'oooooooooooooooooooooCCCCooooooo', '....................oCcCCo......', '....................oCCcCo......', '....................oCcCCo......', '.....................oooo.......'], { C: c, c: shade(c) });
const BOW = c => G(['.oo...oo.', 'oCCo.oCCo', 'oCCCoCCCo', 'oCCooCCCo'.replace('oo', 'Ko'), 'oCCCoCCCo', 'oCCo.oCCo', '.oo...oo.'], { C: c, K: shade(c) });
function shade(c) { const [h, s, l] = A.rgb2hsl(c); return A.hsl2rgb(h, s, Math.max(0, l - 0.15)); }
const NIGHTCAP = (() => { const h = HATS.santa; const g = grid(h.rows, Object.assign({}, h.pal, { X: '4F6FB8', T: '3A5596' })); for (const [x, y] of [[12, 6], [9, 9], [15, 10], [17, 4]]) if (g[y] && g[y][x] === '4F6FB8') g[y][x] = 'F6D55C'; return g; })();
function wear(g, item, x, y) { return stamp(clone(g), item, x, y); }
const base = A.frame({ look: [0, 0], mouth: 'smile' });
const happy = A.frame({ lid: 'happy', mouth: 'grin', blush: 'K' });

// ---------------------------------------------------------------- O. ground decorations (small: about a third of her height)
const MUSH = G(['..oooooo..', '.oRRWRRRo.', 'oRWRRRRWRo', 'oRRRRWRRRo', '.oooooooo.', '...oWWo...', '...oWWo...', '..oooooo..'], { R: 'D8343F', W: 'F4F4EE' });
const GRASS = G(['.o...o..o.', 'oGo.oGooGo', 'oGooGoGoGo', '.oGGoGGGo.', '.oGGGGGGo.'], { G: '5FAE3A' });
const FLOWER = G(['.ooo.....', 'oYPYo....', 'oPYPo.ooo', '.oGo.oPYPo'.slice(0, 9), '..oGooYPYo'.slice(0, 9), '..oGo.ooo.'.slice(0, 9), '.ooGoo...'], { Y: 'F6D55C', P: 'F08CB0', G: '5FAE3A' });
const POND = G(['....oooooooooo....', '..ooBBBBBBBBBBoo..', '.oBBbBBBBBBBGGGBo.', 'oBBBBBBBbBBGGgGGBo', '.oBBBBBBBBBBGGGBo.', '..ooBBBBBBBBBBoo..', '....oooooooooo....'], { B: '6EC1F0', b: 'B8E0F5', G: '5FAE3A', g: 'F08CB0' });
const CUSHION = c => G(['..oooooooooooooooo..', '.oCCCCCCCCCCCCCCCCo.', 'oCCcCCCCCCCCCCCCcCCo', 'oCCCCCCCCCCCCCCCCCCo', 'oCcCCCCCCCCCCCCCCcCo', '.oCCCCCCCCCCCCCCCCo.', '..oooooooooooooooo..'], { C: c, c: shade(c) });
const LAMP = G(['..ooooo..', '.oYYYYYo.', 'oYYWYYYYo', 'oYYYYYYYo', '.ooooooo.', '...oKo...', '...oKo...', '..ooooo..'], { Y: 'F6D55C', W: 'FFFFFF', K: '6E4A26' });
const STONES = G(['..ooo........', '.oSSSo..ooo..', 'oSSsSSooSSSo.', 'oSSSSSoSSsSSo', '.ooooo.ooooo.'], { S: 'A9B4C2', s: 'D3DAE3' });
function decoScene() {
  const s = blank(170, 46);
  for (let x = 0; x < 170; x++) { s[44][x] = '3A3F4B'; s[45][x] = '2E3442'; }
  stamp(s, GRASS, 2, 39); stamp(s, MUSH, 14, 36); stamp(s, FLOWER, 27, 37); stamp(s, STONES, 38, 39);
  stamp(s, A.frame({ look: [0, 0], mouth: 'smile' }), 52, 4); stamp(s, POND, 94, 37); stamp(s, LAMP, 115, 36); stamp(s, CUSHION('6EC1F0'), 126, 37); stamp(s, GRASS, 150, 39);
  return s;
}

// ---------------------------------------------------------------- P. bed time routine (Tamagotchi): story in 4 pictures
function bedStory(step) {
  const s = blank(70, 48);
  for (let x = 0; x < 70; x++) { s[46][x] = '3A3F4B'; s[47][x] = '2E3442'; }
  for (let y = 0; y < 46; y++) { s[y][66] = '8A97AA'; s[y][67] = '8A97AA'; }       // screen edge
  if (step === 0) stamp(s, A.frame({ lid: 'tired', look: [1, 0], mouth: 'yawn' }), 18, 6);
  if (step === 1) { stamp(s, CUSHION('8E6FD0'), 40, 39); stamp(s, flipH(A.frame({ look: [-1, 0], mouth: 'grin', squash: 1 })).map(r => r.slice(0, 40)), 50, 7); }
  if (step === 2) { const f = wear(A.frame({ lid: 'happy', mouth: 'smile', blush: 'K' }), NIGHTCAP, 8, 8 - NIGHTCAP.length); stamp(s, CUSHION('8E6FD0'), 40, 39); stamp(s, f, 6, 6); }
  if (step === 3) { const f = wear(A.frame({ lid: 'sleep', mouth: 'flat', blush: 'K' }), NIGHTCAP, 8, 8 - NIGHTCAP.length); stamp(s, CUSHION('8E6FD0'), 22, 39); stamp(s, f, 12, 3); text(s, 'Z', 50, 6, '5A4A6A'); text(s, 'Z', 57, 1, '5A4A6A'); }
  return s;
}

// ---------------------------------------------------------------- Q. shop extras: balls, shower heads, trampoline colours
const BALL = c => recolor(ov('ball'), { E0574A: c });
const BALL_BIG = scale2(ov('ball'));
const BALL_SMALL = G(['.oooo.', 'oRRWWo', 'oWWRRo', 'oBBWWo', '.oooo.'], { R: 'E0574A', W: 'F4F4EE', B: '4F8FD8' });
const RAIN = G(['.................oo', '................oHo', '...............oHGo', '..............oHGo.', '.............oHGo..', '.....oooooooooHGo..', '...ooHHHHHHHHHGoo..', '..oHHHHHHHHHHHHHGo.', '.oHHHHHHHHHHHHHHHGo', '.oGGGGGGGGGGGGGGGGo', '..oBoBoBoBoBoBoBo..', '...o.o.o.o.o.o.o...'], { G: 'C9952B', H: 'F2C94C', B: '6EC1F0' });
const JET = G(['oo..........', 'oGo.........', 'oGGooooooo..', 'oGGGGGGGGGoo', 'oGGGGGGGGGBBo', 'oGGooooooo..', 'oGo.........', 'oo..........'], { G: '5FAE3A', B: '6EC1F0' });
function jetScene() { const s = blank(60, 40); stamp(s, JET, 0, 8); for (let x = 12; x < 34; x++) for (let k = -1; k <= 1; k++) if ((x + k) % 3) s[12 + k + Math.floor((x - 12) / 8)][x] = '8FD3F4'; stamp(s, A.frame({ lid: 'squint', mouth: 'o', blush: 'K' }), 24, 0); return s; }

// ---------------------------------------------------------------- R. rare visitors (2 animation frames each)
const SNAIL = [G(['....ooo....', '...oSSSo...', '..oSsSSSo..', '..oSSsSSo..', 'o.oSSSSSo..', 'oo.ooooo...', 'oBBBBBBBBo.', '.oooooooo..'], { S: 'C28E5C', s: 'E6BD5D', B: 'D9C7A7' }),
               G(['....ooo....', '...oSSSo...', '..oSSsSSo..', '..oSsSSSo..', '.o.oSSSSSo.', '.oo.ooooo..', '.oBBBBBBBBo', '..oooooooo.'], { S: 'C28E5C', s: 'E6BD5D', B: 'D9C7A7' })];
const LADY = [G(['..ooooo..', '.oRRKRRo.', 'oRKRKRKRo', 'oRRRKRRRo', '.ooooooo.', 'o.o...o.o'], { R: 'D8343F', K: '2A2A33' }), G(['..ooooo..', '.oRRKRRo.', 'oRKRKRKRo', 'oRRRKRRRo', '.ooooooo.', '.o.o.o.o.'], { R: 'D8343F', K: '2A2A33' })];
const BUTTER = [G(['oo.....oo', 'oPPo.oPPo', 'oPYPoPYPo', '.oPPoPPo.', '..oPoPo..', '...ooo...'], { P: 'B38CE0', Y: 'F6D55C' }), G(['.........', '..o...o..', '.oPPoPPo.', 'oPYPoPYPo', '.oPPoPPo.', '...ooo...'], { P: 'B38CE0', Y: 'F6D55C' })];
const CRICKET = [G(['.........oo', '..ooooooogo', '.oggggggggo', 'oggGGGGGgo.', '.oooooooooo', 'o.o.....o.o'], { g: '6E8F3A', G: '8EAF4A' }), G(['..........o', '..oooooooo.', '.oggggggggo', 'oggGGGGGgo.', '.oooooooooo', '.o.o...o.o.'], { g: '6E8F3A', G: '8EAF4A' })];

// ---------------------------------------------------------------- S. happy reactions
function sparkleAround(g) { const s = blank(48, 44); stamp(s, g, 4, 4); const ST = G(['..o..', '.oWo.', 'oWYWo', '.oWo.', '..o..'], { W: 'FFFFFF', Y: 'FFE27A' }); stamp(s, ST, 0, 8); stamp(s, ST, 42, 12); stamp(s, ST, 40, 34); return s; }
const starEyes = (() => { const g = A.frame({ lid: 'sparkle', look: [0, -1], mouth: 'grin', blush: 'K' }); const ST = G(['..Y..', '.YYY.', 'YYYYY', '.YYY.', '.Y.Y.'], { Y: 'F6D55C' }); stamp(g, ST, 9, 10); stamp(g, ST, 26, 10); return g; })();

// ---------------------------------------------------------------- board
const out = process.argv[2] || '.'; fs.mkdirSync(out, { recursive: true });
const img = (g, sc) => 'data:image/png;base64,' + png(g, sc).toString('base64');
const sections = [];
const add = (title, intro, items, sc = 4) => { sections.push({ title, intro, items: items.map(([label, g, s]) => ({ label, src: img(g, s || sc) })) }); fs.writeFileSync(path.join(out, 'sec_' + title[0] + '.png'), png(row(items.map(it => it[1]), 4), 3, 'F4F1EA')); };

add('M. La boutique (page à elle, tout en pixel art)', 'Une vraie page boutique avec une écriture en pixels, 5 rayons (Manger, Jouer, Soins, Habits, Déco), des prix en petites pièces, « Acheté » et « Porté ». Elle s\'ouvre depuis chaque sous-menu du clic droit (bouton panier) directement sur le bon rayon : pas de nouvelle catégorie dans le menu.', [
  ['M1 · Rayon Habits', shopPage(3), 3], ['M2 · Rayon Manger', shopPage(0), 3]], 3);
add('N. Habits et accessoires (plusieurs couleurs)', 'Lunettes rondes, lunettes de star, lunettes de soleil ; écharpes de couleurs ; petit noeud ; bonnet de nuit (pour le coucher).', [
  ['N1 · Lunettes rondes', GL(base)[0]], ['N2 · Lunettes rouges', GL(base)[1]], ['N3 · Lunettes de soleil', GL(base)[2]],
  ['N4 · Écharpe rouge', wear(base, SCARF('D8343F'), 4, 26)], ['N5 · Écharpe bleue', wear(base, SCARF('4F8FD8'), 4, 26)], ['N6 · Écharpe jaune', wear(base, SCARF('F2C94C'), 4, 26)],
  ['N7 · Noeud rose', wear(base, BOW('F08CB0'), 5, 4)], ['N8 · Bonnet de nuit', wear(A.frame({ lid: 'tired', mouth: 'smile' }), NIGHTCAP, 8, 8 - NIGHTCAP.length)]], 4);
add('O. Décoration au sol (petite, posée sur la barre des tâches)', 'Chaque objet fait au plus un tiers de sa taille. On les pose en les glissant le long de la barre des tâches (aimantés sur une grille), un clic droit les range. Le coussin : si on la pose dessus, elle s\'endort.', [
  ['O1 · Exemple : herbe, champignon, fleur, cailloux, mare, lampe, coussin', decoScene(), 4],
  ['O2 · Coussins', row([CUSHION('6EC1F0'), CUSHION('F08CB0'), CUSHION('8E6FD0'), CUSHION('F2C94C')], 3), 5]], 4);
add('P. Le coucher (mode Tamagotchi, à partir de 23 h)', '1) elle bâille et part vers le bord de l\'écran ; 2) elle disparaît une demi-seconde et revient en poussant son coussin ; 3) elle revient avec son bonnet de nuit ; 4) elle dort sur son coussin (elle se réveille si tu joues avec elle, puis y retourne).', [
  ['P1 · Elle bâille', bedStory(0)], ['P2 · Elle pousse son coussin', bedStory(1)], ['P3 · Bonnet de nuit', bedStory(2)], ['P4 · Dodo sur le coussin', bedStory(3)]], 3);
add('Q. Autres choses à acheter', 'Balles de couleurs, petite et grosse balle ; pommeau « pluie dorée » (plus d\'eau, lave plus vite) ; arrosoir à jet (un gros jet dans la figure : elle fait la grimace puis rigole).', [
  ['Q1 · Balles de couleurs', row([BALL('E0574A'), BALL('F2C94C'), BALL('8ED15A'), BALL('B38CE0')], 3), 5], ['Q2 · Petite / grosse balle', row([BALL_SMALL, BALL_BIG], 4), 4],
  ['Q3 · Pommeau pluie dorée', RAIN, 5], ['Q4 · Jet d\'eau', jetScene(), 4]], 4);
add('R. Visiteurs rares', 'Ils traversent la barre des tâches tranquillement (escargot lent, coccinelle qui trottine, papillon qui volette, grillon qui saute), une à deux fois par jour. Pistache les regarde passer ; un clic dessus = un petit cadeau (pièces ou objet).', [
  ['R1 · Escargot', row(SNAIL, 3), 5], ['R2 · Coccinelle', row(LADY, 3), 5], ['R3 · Papillon', row(BUTTER, 3), 5], ['R4 · Grillon', row(CRICKET, 3), 5]], 5);
add('S. Réactions contentes', 'Nouveau chapeau ou accessoire : elle se regarde, brillances et petits cœurs. Libellule dorée : yeux en étoiles. Sauterelle : elle mâche en sautillant. Libellule : elle tourne sur elle-même.', [
  ['S1 · Nouveau chapeau', sparkleAround(wear(happy, ovHat('crown'), 8, 8 - ovHat('crown').length))], ['S2 · Libellule dorée', starEyes]], 4);

const html = `<!doctype html><html lang="fr"><head><meta charset="utf-8"><title>Pistache : propositions (3)</title>
<style>body{margin:0;background:#f4f1ea;color:#2b2a33;font:15px/1.5 system-ui,sans-serif;padding:28px;max-width:1150px}
h1{font-size:22px;margin:0 0 6px}p.sub{color:#6b6873;margin:0 0 22px}section{background:#fff;border-radius:14px;padding:16px 18px;margin-bottom:16px;box-shadow:0 1px 3px #0001}
h2{font-size:16px;margin:0 0 4px}section p{margin:0 0 12px;color:#55525e;font-size:14px}.grid{display:flex;flex-wrap:wrap;gap:14px;align-items:flex-end}
figure{margin:0;text-align:center}figure img{image-rendering:pixelated;background:#f7f5ef;border-radius:10px;padding:6px}figcaption{font-size:12.5px;color:#55525e;margin-top:4px;max-width:330px}</style></head>
<body><h1>Pistache : boutique, habits, déco, coucher, visiteurs</h1><p class="sub">Dis-moi ce que tu valides ou ce que tu veux changer en citant les repères (ex. « M1 OK, N3 non, O2 »).</p>
${sections.map(s => `<section><h2>${s.title}</h2><p>${s.intro}</p><div class="grid">${s.items.map(it => `<figure><img src="${it.src}"><figcaption>${it.label}</figcaption></figure>`).join('')}</div></section>`).join('\n')}
</body></html>`;
fs.writeFileSync(path.join(out, 'propositions3.html'), html);
console.log('ok');
