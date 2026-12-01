// The 9 ages of Pistache (validated boards A and J): proportions + decorations drawn on every frame.
// 0 têtard, 1 têtard à pattes, 2 grenouillette, 3 ado, 4 adulte, 5 mûre, 6 ancienne (longue barbe),
// 7 vieille sage (barbe ronde + moustache), 8 grande ancienne (longue barbe, mèche ; la canne est dessinée par l'appli).
const OY = 4;
const INK = '0E0D15';
const ADULT = { by: 22 + OY, bw: 32, bh: 22, bn: 3.0, ex: 9, ey: 9 + OY, er: 6.5, eyeR: 4.6, belly: { y: 26 + OY, w: 14, h: 12 }, blush: { x: 11, y: 16 + OY, w: 3 }, mouthY: 17 + OY, mouthW: 16 };
const OLD = Object.assign({}, ADULT, { bw: 33, bh: 23, belly: { y: 26 + OY, w: 16, h: 13 } });
// tadpole tail: thick at the body, thin at the tip, curling up on the right (stays inside the 40 px frame)
const tail = (cx, cy) => (px, py) => { for (let i = 0; i < 12; i++) { const t = i / 11, x = cx + t * 8, y = cy - t * 8 + Math.sin(t * Math.PI) * 2, r = 4.2 - t * 3.2; if (Math.hypot(px - x, py - y) <= r) return true; } return false; };

const G = (rows, pal) => rows.map(r => [...r].map(c => c === '.' ? '' : (c === 'o' ? INK : pal[c])));
function stamp(dst, src, x0, y0) { src.forEach((r, y) => r.forEach((v, x) => { if (v && dst[y0 + y] && x0 + x >= 0 && x0 + x < dst[0].length) dst[y0 + y][x0 + x] = v; })); }
// left half drawn, right half mirrored (white hair)
const HAIR = { W: 'F6F5EE', G: 'D2D8DE', o: '8E98A3' };
function half(g, layers, dy) {
  const layer = Array.from({ length: 40 }, () => Array(40).fill(''));
  for (const [y0, rows, shift] of layers) rows.forEach((r, i) => [...r].forEach((c, x) => { const y = y0 + i + (shift ? dy : 0); if (c !== '.' && layer[y]) layer[y][x] = HAIR[c]; }));
  for (let y = 0; y < 40; y++) for (let x = 0; x < 20; x++) if (layer[y][x]) layer[y][39 - x] = layer[y][x];
  stamp(g, layer, 0, 0);
}
const L_BROWS = [8, ['........oooooo......', '......ooWWWWWWo.....', '.....oWWWGWoo.......', '....oWWWoo..........', '...oWWo.............', '...oWo..............', '....o...............']];
const L_BROWS_S = [9, ['.......ooooo........', '......oWWWWWo.......', '.......ooooo........']];
const L_MUST = [18, ['...............ooooo', '.............ooWWWWW', '...........ooWWGWWWW', '..........oWWo......', '..........oWo.......', '..........oWo.......', '...........oWo......', '............o.......']];
const L_MUST_S = [18, ['...............ooooo', '.............ooWWWWW', '............oWWGWWWW', '.............ooooooo']];
const L_GOATEE = [22, ['...............oWWWW', '...............oWGWW', '...............oWWWG', '................oWWW', '................oWGW', '................oWWW', '.................oWG', '.................oWW', '..................oW', '..................oW', '...................o'], true];
const L_LONG = [32, ['..................oW', '..................oW', '...................o'], true];
const L_ROUND = [22, ['...........oo.......', '..........oWWo...ooo', '.........oWWWWoooWWW', '........oWWGWWWWWWWG', '........oWWWWWWGWWWW', '........oWGWWWWWWWWW', '.........oWWWGWWWGWW', '..........oWWWWWWWWW', '...........ooWWGWWWW', '.............oooWWWW', '................oooo'], true];
const TUFT = G(['.o.o.', 'oWoWo', '.WWW.'], { W: 'F6F5EE' });
const FRECKLE = '6B8F4E';
function freckles(g) { for (const [x, y] of [[11, 18], [13, 19], [28, 18], [26, 19], [12, 22]]) { const v = g[y] && g[y][x]; if (v && v !== INK && v.length === 1 && 'gh'.includes(v)) g[y][x] = FRECKLE; } }
// little legs for the tadpole with legs
const LEGS = G(['..ooo..', '.oddgo.', 'oddddgo', 'ottTttoo', '.ooooooo'], { g: '7BC043', d: '4E9A3C', t: 'DE553C', T: 'AE2B32' });
function legs(g) { stamp(g, LEGS, 1, 34); stamp(g, LEGS.map(r => r.slice().reverse()), 31, 34); }

// mouth open (grin, gape…) → the beard goes a bit lower so the mouth stays visible
const openMouth = spec => /grin|open|gape|yawn|o$|wavy/.test(spec.mouth || '');
const STAGES = [
  { name: 'Têtard', P: { by: 24 + OY, bw: 27, bh: 24, bn: 2.0, ex: 7, ey: 12 + OY, er: 5.6, eyeR: 4.3, belly: { y: 27 + OY, w: 13, h: 11 }, blush: { x: 8, y: 18 + OY, w: 2 }, mouthY: 19 + OY, mouthW: 10, noArms: true, shape: tail(27, 33) } },
  { name: 'Têtard à pattes', P: { by: 24 + OY, bw: 28, bh: 23, bn: 2.2, ex: 7, ey: 12 + OY, er: 5.8, eyeR: 4.4, belly: { y: 27 + OY, w: 13, h: 11 }, blush: { x: 9, y: 18 + OY, w: 2 }, mouthY: 19 + OY, mouthW: 11, noArms: true, shape: tail(27, 33) }, decor: g => legs(g) },
  { name: 'Grenouillette', P: { by: 24 + OY, bw: 28, bh: 20, bn: 2.6, ex: 8, ey: 11 + OY, er: 6.4, eyeR: 5.0, belly: { y: 28 + OY, w: 12, h: 10 }, blush: { x: 9, y: 18 + OY, w: 2 }, mouthY: 19 + OY, mouthW: 11 } },
  { name: 'Ado', P: { by: 23 + OY, bw: 30, bh: 21, bn: 2.8, ex: 9, ey: 10 + OY, er: 6.5, eyeR: 4.7, belly: { y: 27 + OY, w: 13, h: 11 }, blush: { x: 10, y: 17 + OY, w: 3 }, mouthY: 18 + OY, mouthW: 14 } },
  { name: 'Adulte', P: ADULT },
  { name: 'Mûre', P: ADULT, decor: g => { freckles(g); half(g, [L_BROWS_S], 0); } },
  { name: 'Ancienne', P: OLD, decor: (g, spec) => { freckles(g); half(g, [L_BROWS, L_MUST, L_GOATEE], openMouth(spec) ? 2 : 0); } },
  { name: 'Vieille sage', P: OLD, decor: (g, spec) => { freckles(g); half(g, [L_BROWS, L_MUST_S, L_ROUND], openMouth(spec) ? 2 : 0); } },
  { name: 'Grande ancienne', P: OLD, decor: (g, spec) => { freckles(g); half(g, [L_BROWS, L_MUST, L_GOATEE, L_LONG], openMouth(spec) ? 2 : 0); stamp(g, TUFT, 18, 3); } },
];
module.exports = { STAGES, ADULT };
