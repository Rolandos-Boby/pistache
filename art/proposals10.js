// Pistache — board 10: menus put in order, one dressing room, Demander à Claude v2. Helpers copied from board 8.
// the ready-made texts window, the tools ring editor, the wardrobe, more tools.
// Usage: node proposals8.js [outDir]   → propositions8.html
const fs = require('fs'), path = require('path');
const SRC = fs.readFileSync(path.join(__dirname, 'gen3.js'), 'utf8');
let CORE = SRC.slice(0, SRC.indexOf('// small overlay sprites')).replace(/(?:const|let) P=\{by:[^\n]*\n/, 'let P=__P;\n')
  .replace('function eye(g,cx,cy,side,lid,look){', 'function eye(g,cx,cy,side,lid,look){ return __BOX.eye ? __BOX.eye(g,cx,cy,side,lid,look,P,eye0) : eye0(g,cx,cy,side,lid,look); }\nfunction eye0(g,cx,cy,side,lid,look){');
const req = p => require(p.startsWith('./') ? path.join(__dirname, p.slice(2)) : p);
const OY = 4;
const ADULT = { by: 22 + OY, bw: 32, bh: 22, bn: 3.0, ex: 9, ey: 9 + OY, er: 6.5, eyeR: 4.6, belly: { y: 26 + OY, w: 14, h: 12 }, blush: { x: 11, y: 16 + OY, w: 3 }, mouthY: 17 + OY, mouthW: 16 };
const BOX = { eye: null };
const A = new Function('__P', 'require', '__BOX', CORE + '\nreturn {frame, png, PAL, rgb2hsl, hsl2rgb};')(ADULT, req, BOX);
const { EXTRA_OVER, HATS, grid } = req('./extras.js');

// ------------------------------------------------ drawing helpers
const blank = (w, h, c = '') => Array.from({ length: h }, () => Array(w).fill(c));
function set(g, x, y, c) { if (!c) return; x = Math.round(x); y = Math.round(y); if (g[y] && x >= 0 && x < g[0].length) g[y][x] = c; }
function get(g, x, y) { return g[y] && x >= 0 && x < g[0].length ? g[y][x] : ''; }
function stamp(dst, src, x0, y0) { src.forEach((r, y) => r.forEach((v, x) => { if (v) set(dst, x0 + x, y0 + y, v); })); }
function rect(g, x, y, w, h, c) { for (let yy = y; yy < y + h; yy++) for (let xx = x; xx < x + w; xx++) set(g, xx, yy, c); }
function box(g, x, y, w, h, fill, line, r = 2) {   // stepped corners like her windows
  for (let yy = 0; yy < h; yy++) for (let xx = 0; xx < w; xx++) {
    const cut = yy < r ? r - yy : yy > h - 1 - r ? yy - (h - 1 - r) : 0, dx = Math.min(xx, w - 1 - xx);
    if (dx < cut) continue;
    set(g, x + xx, y + yy, dx === cut || yy === 0 || yy === h - 1 ? line : fill);
  }
}
function disc(g, cx, cy, r, fill, line) { for (let y = -r - 1; y <= r + 1; y++) for (let x = -r - 1; x <= r + 1; x++) { const d = Math.hypot(x, y); if (d > r + 0.3) continue; set(g, cx + x, cy + y, line && d > r - 0.8 ? line : fill); } }
function dash(g, x, y, w, h, c) { for (let i = 0; i < w; i++) { if (i % 3 < 2) { set(g, x + i, y, c); set(g, x + i, y + h - 1, c); } } for (let i = 0; i < h; i++) if (i % 3 < 2) { set(g, x, y + i, c); set(g, x + w - 1, y + i, c); } }
function line(g, x0, y0, x1, y1, c, r = 0) { const n = Math.max(1, Math.ceil(Math.hypot(x1 - x0, y1 - y0) * 2)); for (let i = 0; i <= n; i++) { const x = x0 + (x1 - x0) * i / n, y = y0 + (y1 - y0) * i / n; if (r <= 0) set(g, x, y, c); else disc(g, Math.round(x), Math.round(y), r, c); } }
function outline(g, c = '0E0D15') { const o = g.map(r => r.slice()); for (let y = 0; y < g.length; y++) for (let x = 0; x < g[0].length; x++) if (!g[y][x] && [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([a, b]) => get(g, x + a, y + b))) o[y][x] = c; return o; }
const hex = v => [parseInt(v.slice(0, 2), 16), parseInt(v.slice(2, 4), 16), parseInt(v.slice(4, 6), 16)];
const toHex = (r, g, b) => [r, g, b].map(v => Math.max(0, Math.min(255, Math.round(v))).toString(16).padStart(2, '0')).join('').toUpperCase();
const mix = (a, b, t) => { const A1 = hex(a), B1 = hex(b); return toHex(A1[0] + (B1[0] - A1[0]) * t, A1[1] + (B1[1] - A1[1]) * t, A1[2] + (B1[2] - A1[2]) * t); };
const dim = (v, k) => { const [r, g, b] = hex(v); return toHex(r * k, g * k, b * k); };
const hue = (h, s, l) => A.hsl2rgb(h, s, l);
const ov = k => grid(EXTRA_OVER[k].rows, EXTRA_OVER[k].pal);
const crop = (g, x, y, w, h) => g.slice(y, y + h).map(r => r.slice(x, x + w));
const recolor = (g, map) => g.map(r => r.map(v => map[v] || v));
const scaleUp = (g, k) => g.flatMap(r => Array(k).fill(0).map(() => r.flatMap(v => Array(k).fill(v))));

// ------------------------------------------------ her real pixel font (from PixelUi.cs), plus the glyphs it lacks
const CS = fs.readFileSync(path.join(__dirname, '..', 'src', 'PixelUi.cs'), 'utf8');
function readFont(name) { const i = CS.indexOf(name + ' = new'), j = CS.indexOf('};', i), body = CS.slice(i, j), re = /\{\s*'(\\.|[^'])',\s*new\[\]\s*\{([^}]*)\}/g; const f = {}; let m; while ((m = re.exec(body))) f[m[1].replace('\\\\', '\\').replace("\\'", "'")] = m[2].match(/"([^"]*)"/g).map(s => s.slice(1, -1)); return f; }
const PF = readFont('PFont'), LF = readFont('LFont');
const NEW = {   // proposed new glyphs, same 7-row style
  '@': ['.###.', '#...#', '#.###', '#.#.#', '#.###', '#....', '.####'], '#': ['.#.#.', '.#.#.', '#####', '.#.#.', '#####', '.#.#.', '.#.#.'],
  '&': ['.##..', '#..#.', '#.#..', '.#...', '#.#.#', '#..#.', '.##.#'], '*': ['.....', '#.#.#', '.###.', '#####', '.###.', '#.#.#', '.....'],
  '=': ['.....', '.....', '#####', '.....', '#####', '.....', '.....'], '_': ['.....', '.....', '.....', '.....', '.....', '.....', '#####'],
  "'": ['#', '#', '.', '.', '.', '.', '.'], '"': ['#.#', '#.#', '...', '...', '...', '...', '...'], ';': ['..', '..', '.#', '..', '..', '.#', '#.'],
  '[': ['##', '#.', '#.', '#.', '#.', '#.', '##'], ']': ['##', '.#', '.#', '.#', '.#', '.#', '##'], '|': ['#', '#', '#', '#', '#', '#', '#'],
  '\\': ['#....', '#....', '.#...', '..#..', '...#.', '....#', '....#'], '$': ['..#..', '.####', '#.#..', '.###.', '..#.#', '####.', '..#..'],
  '£': ['..##.', '.#..#', '.#...', '###..', '.#...', '.#...', '#####'], '~': ['.....', '.....', '.#..#', '#.##.', '.....', '.....', '.....'],
  '^': ['..#..', '.#.#.', '#...#', '.....', '.....', '.....', '.....'], '{': ['.##', '.#.', '.#.', '#..', '.#.', '.#.', '.##'], '}': ['##.', '.#.', '.#.', '..#', '.#.', '.#.', '##.'],
  '²': ['##.', '..#', '.#.', '###', '...', '...', '...'], '#!': [],
};
const LNEW = {
  'ü': ['.....', '.#.#.', '.....', '#...#', '#...#', '#...#', '.####', '.....', '.....'], 'ö': ['.....', '.#.#.', '.....', '.###.', '#...#', '#...#', '.###.', '.....', '.....'],
  'ä': ['.....', '.#.#.', '.....', '.###.', '..###', '#...#', '.####', '.....', '.....'], 'ñ': ['.##.#', '#..#.', '.....', '####.', '#...#', '#...#', '#...#', '.....', '.....'],
};
let useNew = true;
function glyph(ch) {
  if (ch === '’') ch = "'";
  if (LF[ch]) return LF[ch]; if (useNew && LNEW[ch]) return LNEW[ch];
  const u = ch.toUpperCase(); if (PF[u]) return PF[u]; if (useNew && NEW[ch]) return NEW[ch];
  return null;
}
function text(g, s, x, y, c) { for (const ch of s) { if (ch === ' ') { x += 3; continue; } const gl = glyph(ch); if (!gl) { x += 4; continue; } gl.forEach((r, dy) => [...r].forEach((k, dx) => { if (k === '#') set(g, x + dx, y + dy, c); })); x += gl[0].length + 1; } return x; }
const tw = s => { let w = 0; for (const ch of s) { if (ch === ' ') { w += 3; continue; } const gl = glyph(ch); w += gl ? gl[0].length + 1 : 4; } return w - 1; };

// ------------------------------------------------ 1. EYES
const EYECOL = { orange: ['EFA448', 'B8642E'], rouge: ['E0574A', 'A33A30'], bleu: ['6EC1F0', '2F78B0'], vert: ['8ED15A', '4E9A3C'], violet: ['B38CE0', '6E4FA0'], or: ['F6D55C', 'C9952B'] };
// every variant: where the iris / pupil / glints are; lids (half, angry...) are drawn the same way for all
function lids(g, cx, cy, R, side, lid, inE) {
  for (let y = Math.floor(cy - R - 1); y <= Math.ceil(cy + R + 1); y++) for (let x = Math.floor(cx - R - 1); x <= Math.ceil(cx + R + 1); x++) {
    if (!inE(x, y)) continue; const px = x + 0.5, py = y + 0.5; let lidY = null;
    if (lid === 'half') lidY = cy - 0.1; if (lid === 'tired') lidY = cy - R * 0.1; if (lid === 'squint') lidY = cy + R * 0.1;
    if (lid === 'angry') lidY = cy - R * 0.15 + side * -(px - cx) * 0.6;
    if (lidY === null) continue;
    if (py < lidY - 0.5) g[y][x] = 'h'; else if (py < lidY + 0.5) g[y][x] = 'o';
  }
}
function makeEye(V) {
  return function (g, cx, cy, side, lid, look, P, eye0) {
    if (['laugh', 'happy', 'closed', 'sleep'].includes(lid)) return eye0(g, cx, cy, side, lid, look);
    const R = P.eyeR, inE = (x, y) => Math.hypot(x + 0.5 - cx, y + 0.5 - cy) <= R;
    const [lx, ly] = look || [0, 0], n = Math.hypot(lx, ly), mv = V.move || 1.05;
    const ix = cx + (n ? lx / n * mv : 0), iy = cy + (n ? ly / n * mv : 0);
    const scared = lid === 'scared';
    for (let y = Math.floor(cy - R - 1); y <= Math.ceil(cy + R + 1); y++) for (let x = Math.floor(cx - R - 1); x <= Math.ceil(cx + R + 1); x++) {
      if (!inE(x, y)) continue; const px = x + 0.5, py = y + 0.5;
      const edge = !inE(x + 1, y) || !inE(x - 1, y) || !inE(x, y + 1) || !inE(x, y - 1);
      let c = V.sclera === false && !scared ? null : (py > cy + R * 0.5 ? 'G' : 'W');
      const d = Math.hypot(px - ix, py - iy);
      const v = scared ? (d <= 1.2 ? 'p' : d <= 2.2 && V.ringScared !== false ? 'a' : null) : V.px(px, py, ix, iy, d, R, lid);
      if (v) c = v; if (!c) c = 'a';
      if (edge) c = 'o';
      g[y][x] = c;
    }
    if (!scared && V.glint) V.glint((x, y, c = 'w') => { x = Math.floor(x); y = Math.floor(y); if (g[y] && inE(x, y) && g[y][x] !== 'o') g[y][x] = c; }, ix, iy, lid);
    lids(g, cx, cy, R, side, lid, inE);
  };
}
const EYES = {
  now: null,   // today
  A: { name: 'Iris coloré', desc: 'Blanc de l’œil visible, un vrai iris de couleur, petite pupille noire.', move: 1.2,
    px: (px, py, ix, iy, d) => d <= 1.3 ? 'p' : d <= 3.0 ? (py < iy - 1 ? 'A' : 'a') : null, glint: (s, ix, iy) => { s(ix - 1.4, iy - 1.6); } },
  B: { name: 'Grand iris brillant', desc: 'Style manga : grand iris dégradé (foncé en haut), pupille ovale, gros reflet.', move: 0.8,
    px: (px, py, ix, iy, d, R) => { if (d > R - 0.8) return null; if (((px - ix) / 1.25) ** 2 + ((py - iy) / 2.1) ** 2 <= 1) return 'p'; return py < iy - 2.2 ? 'p' : py < iy + 0.2 ? 'A' : 'a'; },
    glint: (s, ix, iy) => { s(ix - 2, iy - 2); s(ix - 1, iy - 2); s(ix - 2, iy - 1); s(ix - 1, iy - 1); s(ix + 1.5, iy + 1.2); } },
  C: { name: 'Pupille de grenouille', desc: 'Comme une vraie grenouille : l’œil est tout en couleur, pupille en fente couchée.', sclera: false, move: 0.9,
    px: (px, py, ix, iy, d, R) => { const sx = Math.abs(px - ix), sy = Math.abs(py - iy); if (sy <= 0.9 && sx <= 2.6 - (sy > 0.5 ? 0.8 : 0)) return 'p'; return py < iy - 1.6 ? 'A' : 'a'; },
    glint: (s, ix, iy) => { s(ix - 2, iy - 2.5); s(ix - 1, iy - 2.5); s(ix + 2, iy + 2); } },
  D: { name: 'Anneau de couleur', desc: 'On garde les grands yeux noirs, mais entourés d’un anneau de couleur bien visible.', move: 1.1,
    px: (px, py, ix, iy, d) => d <= 2.6 ? 'p' : d <= 3.7 ? (py < iy ? 'A' : 'a') : null, glint: (s, ix, iy) => { s(ix - 1.2, iy - 1.4); s(ix - 0.2, iy - 1.4); s(ix + 1, iy + 0.8); } },
  E: { name: 'Bonbon', desc: 'Iris qui remplit l’œil, dégradé du foncé au clair, ronde pupille, deux reflets.', move: 0.9,
    px: (px, py, ix, iy, d, R) => { if (d > R - 0.7) return null; if (d <= 1.6) return 'p'; return py < iy - 1.4 ? 'A' : 'a'; },
    glint: (s, ix, iy) => { s(ix - 2, iy - 2); s(ix - 1, iy - 2); s(ix - 2, iy - 1); s(ix + 1.6, iy + 1.6); } },
  F: { name: 'Bille de verre', desc: 'Iris de couleur bordé plus foncé, et un reflet en croissant comme une bille.', move: 1.0,
    px: (px, py, ix, iy, d, R) => { if (d > R - 0.8) return null; if (d <= 1.4) return 'p'; if (d > R - 1.8) return 'A'; return 'a'; },
    glint: (s, ix, iy) => { for (const [a, b] of [[-2.4, -0.6], [-2.2, -1.6], [-1.5, -2.4], [-0.5, -2.7]]) s(ix + a, iy + b); } },
  G: { name: 'Fente verticale', desc: 'Œil tout en couleur, fine pupille verticale : plus mystérieuse, comme un chat.', sclera: false, move: 0.9,
    px: (px, py, ix, iy, d, R) => { if (Math.abs(px - ix) <= 0.6 && Math.abs(py - iy) <= 2.9 - Math.abs(px - ix)) return 'p'; return d > R - 1.6 || py < iy - 2 ? 'A' : 'a'; },
    glint: (s, ix, iy) => { s(ix - 2, iy - 1.5); s(ix + 1.6, iy - 2); } },
  H: { name: 'Tout en couleur', desc: 'Pas de blanc : l’œil entier prend ta couleur, avec une grosse pupille ronde.', sclera: false, move: 0.9,
    px: (px, py, ix, iy, d) => d <= 2.1 ? 'p' : py < iy - 1.2 ? 'A' : 'a', glint: (s, ix, iy) => { s(ix - 1, iy - 1); s(ix, iy - 1); s(ix - 1, iy); s(ix + 1.4, iy + 1.2); } },
};
function frogWith(variant, spec) { BOX.eye = variant ? makeEye(EYES[variant]) : null; const f = A.frame(spec); BOX.eye = null; return f; }
const eyeMap = (col) => ({ EFA448: EYECOL[col][0], B8642E: EYECOL[col][1] });
const SKINS = { vert: null, rose: 320, bleu: 205 };
function skin(g, h) { if (h == null) return g; const G = new Set(['2F6B3A', '4E9A3C', '7BC043', '95D150', 'CDEB7A']); return g.map(r => r.map(v => G.has(v) ? (() => { const [, s, l] = A.rgb2hsl(v); return A.hsl2rgb(h, s, l); })() : v)); }
function eyeRow(v) {
  const specs = [{ look: [0, 0], mouth: 'smile' }, { look: [-1, -1], mouth: 'smile' }, { look: [1, 0], mouth: 'smile' }, { lid: 'half', mouth: 'smile' }, { lid: 'angry', look: [0, 0], mouth: 'frown', blush: 'K' }, { lid: 'sparkle', look: [0, -1], mouth: 'o' }, { lid: 'scared', look: [1, 0], mouth: 'wavy' }];
  const big = specs.map(s => crop(frogWith(v, s), 3, 4, 34, 24));
  const W = big.length * 35 + 6 * 34 + 4, g = blank(W, 27);
  big.forEach((f, i) => stamp(g, f, i * 35, 2));
  const others = [['bleu', null], ['violet', null], ['vert', null], ['rouge', null], ['violet', 320], ['or', 205]];
  others.forEach(([c, h], i) => stamp(g, skin(recolor(crop(frogWith(v, { look: [0, 0], mouth: 'smile' }), 3, 4, 34, 24), eyeMap(c)), h), big.length * 35 + 4 + i * 34, 2));
  return g;
}

// ------------------------------------------------ 2. REMINDER BUBBLES (water, bed)
const SK = { o: '0E0D15', g: '7BC043', h: '95D150', d: '4E9A3C' };
// her arm, pointing at you (towards the screen side)
function pointing(spec, dir = 1) {
  const f = A.frame(spec), g = blank(56, 40); stamp(g, f, 8, 0);
  const L = blank(56, 40), sx = 8 + 20 + dir * 12, sy = 27;
  line(L, sx, sy, sx + dir * 7, sy - 5, SK.g, 1); disc(L, sx + dir * 8, sy - 6, 2, SK.g); line(L, sx + dir * 9, sy - 7, sx + dir * 12, sy - 8, SK.g, 0); line(L, sx + dir * 9, sy - 6, sx + dir * 12, sy - 7, SK.g, 0);
  set(L, sx + dir * 7, sy - 7, SK.h); set(L, sx + dir * 8, sy - 7, SK.h);
  const O = outline(L); stamp(g, O, 0, 0); return g;
}
function nightcapOn(f) { const hat = grid(HATS.nightcap.rows, HATS.nightcap.pal); const g = blank(f[0].length, f.length + 10); stamp(g, f, 0, 10); stamp(g, hat, 8 + Math.floor((f[0].length - 40) / 2), 2); return g; }
const IC = {
  glass: { pal: { W: 'E8F4FA', B: '6EC1F0', b: '4FA8D8', r: 'E0574A', w: 'FFFFFF', p: '241624', k: 'F0A08C' }, rows: ['..........oo..', '.........oro..', '........oro...', 'ooooooooroooo.', 'oWWWWWWorWWWo.', 'oWWWWWWorWWWo.', 'oBBBBBBrBBBBo.', 'oBwBBBBrBBBBo.', 'oBBpBBBBpBBBo.', 'oBBBBBBBBBBBo.', 'oBkBBppBBkBBo.', 'oBBBBBBBBBBBo.', '.obBBBBBBBBo..', '.obbBBBBBBbo..', '..obbbbbbbo...', '..ooooooooo...'] },
  drop: { pal: { B: '6EC1F0', b: '4FA8D8', w: 'FFFFFF', p: '241624', k: 'F0A08C' }, rows: ['.....oo.....', '....oBBo....', '....oBBo....', '...oBBBBo...', '..oBwBBBBo..', '..oBwBBBBo..', '.oBBBBBBBBo.', '.oBpBBBBpBo.', 'oBBBBBBBBBBo', 'oBkBBppBBkBo', 'oBBBBBBBBBbo', '.obBBBBBBbo.', '..obbbbbbo..', '...oooooo...'] },
};
const icn = k => grid(IC[k].rows, IC[k].pal);
function moonCap() {   // a sleeping crescent moon in a nightcap
  const g = blank(18, 18);
  for (let y = 0; y < 18; y++) for (let x = 0; x < 18; x++) { const a = Math.hypot(x - 8, y - 10), b = Math.hypot(x - 11.5, y - 7.5); if (a <= 7 && b > 5.6) set(g, x, y, a > 6 || b < 6.6 ? 'D9B84A' : 'F6E27A'); }
  line(g, 4, 11, 6, 12, '241624'); set(g, 5, 14, 'F0A08C');
  for (let y = 0; y < 6; y++) for (let x = 0; x < 9; x++) if (x >= 1 + y * 0 && x <= 2 + y * 1.2 && y >= 1) set(g, x + 1, y, '4F6FB8');
  for (let x = 0; x < 8; x++) set(g, x + 1, 6, 'FFFFFF'); set(g, 1, 0, 'FFFFFF'); set(g, 0, 1, 'FFFFFF'); return outline(g);
}
function clockTired() {   // an exhausted alarm clock
  const g = blank(18, 18); disc(g, 3, 3, 2, 'E0574A'); disc(g, 14, 3, 2, 'E0574A'); disc(g, 9, 9, 7, 'FFFDF4', 'E0574A');
  line(g, 5, 8, 7, 8, '241624'); line(g, 11, 8, 13, 8, '241624'); line(g, 7, 12, 11, 12, '241624'); set(g, 6, 9, '6EC1F0'); set(g, 6, 10, '6EC1F0');
  line(g, 9, 5, 9, 6, 'B8642E'); line(g, 4, 17, 5, 15, 'E0574A'); line(g, 14, 17, 13, 15, 'E0574A'); return outline(g);
}
function bigBubble(W, H, tailX, tailDown = true) {   // the big talk bubble: white, green border, stepped corners, tail down to her
  const g = blank(W, H + 6); box(g, 0, 0, W, H, 'FFFFFF', '2F6B3A', 3);
  for (let i = 0; i < 6; i++) { const w = 5 - i; for (let x = -w; x <= w; x++) set(g, tailX + x + i, H - 1 + i, Math.abs(x) === w ? '2F6B3A' : 'FFFFFF'); }
  for (let x = tailX - 4; x <= tailX + 4; x++) set(g, x, H - 1, 'FFFFFF'); set(g, tailX - 5, H - 1, '2F6B3A'); set(g, tailX + 5, H - 1, '2F6B3A');
  return g;
}
function chip(g, x, y, label, on) { const w = tw(label) + 8; box(g, x, y, w, 11, on ? '7BC043' : 'FFFDF4', on ? '2F6B3A' : 'C9BC8E', 2); text(g, label, x + 4, y + 2, on ? 'FFFFFF' : '7E7660'); return x + w; }
function deskBg(W, H) { const g = blank(W, H); for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) g[y][x] = mix('2B5876', '4E4376', (x + y) / (W + H)); rect(g, 0, H - 8, W, 8, '1C1B24'); return g; }
function reminder(kind, style) {
  const W = 184, H = 120, g = deskBg(W, H), fy = H - 8 - 40;
  let frogImg, icon, l1, l2, btn;
  if (kind === 'water') { l1 = 'Un verre d’eau ?'; l2 = 'Ça fait 30 min'; btn = 'Bu !'; icon = style === 'A' ? icn('glass') : icn('drop'); frogImg = pointing({ lid: 'sparkle', look: [1, 0], mouth: 'grin', blush: 'K' }); }
  else { l1 = 'Au lit !'; l2 = 'Il est 23 h'; btn = 'J’y vais'; icon = style === 'A' ? moonCap() : clockTired(); frogImg = style === 'C' ? nightcapOn(A.frame({ lid: 'closed', mouth: 'yawn' })) : pointing({ lid: 'half', look: [1, 0], mouth: 'smile', blush: 'K' }); }
  const fx = W - 62; stamp(g, frogImg, fx, H - 8 - frogImg.length);
  const head = fx + 8 + 20, bw = 146, bh = 44, bx = Math.max(4, Math.min(W - bw - 4, head - (bw - 22))), by = fy - bh - 12;
  stamp(g, bigBubble(bw, bh, head - bx), bx, by);
  const big = scaleUp(icon, 2); stamp(g, big, bx + 6, by + Math.floor((bh - big.length) / 2));
  const tx = bx + 12 + big[0].length; text(g, l1, tx, by + 7, '2F6B3A'); text(g, l2, tx, by + 18, '8A7E5A');
  chip(g, bx + bw - tw(btn) - 14, by + bh - 14, btn, true);
  return g;
}

// ------------------------------------------------ 3. FOLDERS / FILES RING without white discs
function folderIcon(c) { const [, s, l] = A.rgb2hsl(c); return grid(EXTRA_OVER.tool_folder.rows, { d: A.hsl2rgb(A.rgb2hsl(c)[0], s, Math.max(0.2, l - 0.14)), y: c }); }
function nameTag(g, cx, y, s) { const w = tw(s) + 6; box(g, Math.round(cx - w / 2), y, w, 11, 'FFFFFF', '0E0D15', 1); text(g, s, Math.round(cx - w / 2) + 3, y + 2, '2F2A3A'); }
function photoThumb(c1, c2) { const g = blank(12, 9); grid(EXTRA_OVER.tool_folder.rows, { d: 'D9A43A', y: 'F7C948' }).forEach((r, y) => r.forEach((v, x) => set(g, x, y, v))); rect(g, 2, 3, 8, 5, c1); disc(g, 7, 4, 0, 'FFFFFF'); for (let x = 2; x < 10; x++) for (let y = 6; y < 8; y++) if (y > 6 - (x % 3 === 0 ? 1 : 0)) set(g, x, y, c2); return g; }
// a folder with a photo sticking out of it (the first picture inside)
function photoFolder(sky, ground) {
  const g = blank(24, 24), f = scaleUp(grid(EXTRA_OVER.tool_folder.rows, { d: 'D9A43A', y: 'F7C948' }), 2);
  const p = blank(16, 13); rect(p, 0, 0, 16, 13, 'FFFFFF'); rect(p, 1, 1, 14, 11, sky); disc(p, 11, 4, 1, 'F6E27A'); for (let x = 1; x < 15; x++) for (let y = 7; y < 12; y++) if (y >= 9 - Math.round(2 * Math.sin(x / 2.5))) set(p, x, y, ground);
  stamp(g, outline(p), 3, 0); const fb = f.map((r, y) => y < 6 ? r.map(() => '') : r); stamp(g, outline(fb), 0, 4); return g;
}
function ringPanel(mode) {
  const W = 270, H = 190, g = deskBg(W, H), cx = 135, cy = 88, R = 74;
  const names = ['Photos Noël', 'Factures', 'Musique', 'Projets', 'Captures', 'Téléchargé', 'Pistache', 'Vacances'];
  names.forEach((nm, i) => {
    const a = -Math.PI / 2 + i * 2 * Math.PI / names.length, x = Math.round(cx + Math.cos(a) * R), y = Math.round(cy + Math.sin(a) * R * 0.86);
    let ic;
    if (mode === 'A') ic = folderIcon(hue(i * 360 / names.length, 0.78, 0.6));
    else if (mode === 'B') { const h = [...nm].reduce((s, ch) => s * 31 + ch.charCodeAt(0), 7) % 360; ic = folderIcon(hue(h, 0.72, 0.62)); }
    else { const look = [['B33A3A', 'F4F4EE'], null, ['B38CE0'], null, ['6EC1F0'], ['8ED15A'], ['7BC043'], ['6EC1F0', 'E8C77A']][i]; ic = look && look.length === 2 ? null : folderIcon(look ? look[0] : 'F7C948'); if (!ic) { const pf = photoFolder(look[0], look[1]); stamp(g, pf, x - 12, y - 14); nameTag(g, x, y + 9, nm); return; } }
    const big = scaleUp(ic, 2); stamp(g, outline(big, '0E0D15'), x - 12, y - 10);
    nameTag(g, x, y + 9, nm);
  });
  // cursor
  const cur = ['o.....', 'oo....', 'owo...', 'owwo..', 'owwwo.', 'owwwwo', 'owwoo.', 'oo.wo.', '...oo.']; stamp(g, cur.map(r => [...r].map(c => c === 'o' ? '0E0D15' : c === 'w' ? 'FFFFFF' : '')), cx, cy - 4);
  return g;
}

// ------------------------------------------------ 4. THE HOURGLASS AS AN OBJECT
function hourglass(sandTop, sandBot) {
  const g = blank(11, 15), wood = 'A0703E', glass = 'DDF1FA', sand = 'F0C43C';
  rect(g, 0, 0, 11, 2, wood); rect(g, 0, 13, 11, 2, wood);
  for (let y = 2; y < 13; y++) { const t = Math.abs(y - 7.5) / 5.5, hw = Math.round(1 + 3.5 * t); for (let x = 5 - hw; x <= 5 + hw; x++) set(g, x, y, glass); }
  for (let y = 2; y < 7; y++) { const hw = Math.round(1 + 3.5 * Math.abs(y - 7.5) / 5.5); if (y >= 7 - sandTop) for (let x = 5 - hw + 1; x <= 5 + hw - 1; x++) set(g, x, y, sand); }
  for (let y = 12; y > 8; y--) { const hw = Math.round(1 + 3.5 * Math.abs(y - 7.5) / 5.5); if (y > 12 - sandBot) for (let x = 5 - hw + 1; x <= 5 + hw - 1; x++) set(g, x, y, sand); }
  set(g, 5, 8, sand); set(g, 5, 9, sand); return outline(g);
}
function hgPanel(step) {
  const W = 120, H = 70, g = deskBg(W, H), floor = H - 8;
  stamp(g, A.frame(step === 2 ? { lid: 'sparkle', look: [-1, 1], mouth: 'smile' } : { look: [-1, 0], mouth: 'smile' }), W - 44, floor - 38);
  if (step === 0) { const hg = hourglass(4, 1); stamp(g, hg, 40, 10); for (let i = 0; i < 3; i++) line(g, 38 + i * 6, 2, 38 + i * 6, 7, 'FFFFFF'); }
  else {
    const hg = hourglass(step === 1 ? 3 : 2, step === 1 ? 2 : 3); const x = 40, y = floor - hg.length; stamp(g, hg, x, y);
    const lab = step === 1 ? '9:41' : '9:12'; box(g, x + 6 - (tw(lab) + 6) / 2, y - 13, tw(lab) + 6, 11, 'FFFFFF', '0E0D15', 1); text(g, lab, x + 6 - (tw(lab) + 6) / 2 + 3, y - 11, '2F2A3A');
    if (step === 1) { for (const [a, b] of [[x - 3, floor - 2], [x + 15, floor - 2], [x - 5, floor - 4], [x + 17, floor - 4]]) set(g, a, b, 'FFFFFF'); }
    if (step === 2) { disc(g, x + 6, y - 22, 6, 'FFFFFF', 'E0574A'); line(g, x + 4, y - 24, x + 8, y - 20, 'E0574A'); line(g, x + 8, y - 24, x + 4, y - 20, 'E0574A');
      const cur = ['o.....', 'oo....', 'owo...', 'owwo..', 'owwwo.', 'owwwwo', 'owwoo.', 'oo.wo.', '...oo.']; stamp(g, cur.map(r => [...r].map(c => c === 'o' ? '0E0D15' : c === 'w' ? 'FFFFFF' : '')), x + 8, y - 21); }
  }
  return g;
}

// ------------------------------------------------ 5. pixel windows (texts, tools ring, wardrobe)
const CREAM = 'F7F1DC', INK2 = '4A4535', SOFT = '8A7E5A', LINE = 'D9CFAE';
function win(W, H, title) {
  const g = blank(W, H); box(g, 0, 0, W, H, CREAM, '2F6B3A', 4); box(g, 2, 2, W - 4, 20, '7BC043', '7BC043', 3); for (let x = 3; x < W - 3; x++) set(g, x, 21, '4E9A3C');
  const face = crop(A.frame({ lid: 'happy', mouth: 'grin' }), 4, 6, 32, 18); stamp(g, face, 3, 3);
  text(g, title, 40, 8, 'FFFFFF');
  box(g, W - 17, 6, 12, 12, 'E0574A', 'AE2B32', 2); text(g, 'X', W - 13, 9, 'FFFFFF'); box(g, W - 31, 6, 12, 12, '9BD36A', '4E9A3C', 2); rect(g, W - 28, 14, 6, 2, 'FFFFFF');
  return g;
}
function field(g, x, y, w, h, val, focus) { box(g, x, y, w, h, 'FFFDF4', focus ? '4E9A3C' : 'C9BC8E', 2); return y; }
const SN = [['sn_home', 'Adresse', 'FFE8A3', ['12 rue des Lilas', '75000 Paris']], ['sn_mail', 'Mail perso', 'CFE3F7', ['moi@exemple.fr']], ['sn_case', 'Mail pro', 'FFFFFF', ['prenom.nom@boite.fr']], ['sn_pen', 'Signature', 'D8F0C8', ['Bonne journée,', 'Roland']]];
function snippetsWin() {
  const W = 250, H = 200, g = win(W, H, 'TEXTES TOUT PRÊTS');
  text(g, 'Tes textes, collés en un clic', 8, 27, SOFT);
  // list of cards
  SN.forEach(([ic, t, c], i) => { const y = 40 + i * 20, on = i === 1; box(g, 6, y, 84, 18, on ? 'E9F5DC' : 'FFFDF4', on ? '4E9A3C' : LINE, 2); disc(g, 15, y + 9, 6, c, '8A8798'); const im = ov(ic); stamp(g, im, 15 - Math.floor(im[0].length / 2), y + 9 - Math.floor(im.length / 2)); text(g, t, 25, y + 6, INK2); });
  box(g, 6, 124, 84, 15, 'FFFDF4', '7BC043', 2); text(g, '+ Nouveau', 48 - Math.floor(tw('+ Nouveau') / 2), 128, '2F6B3A');
  for (let y = 38; y < H - 6; y++) set(g, 96, y, LINE);
  // the editor, one thing per line, labels above
  const x0 = 102; let y = 38;
  text(g, 'Nom sous la pastille', x0, y, SOFT); y += 10; field(g, x0, y, 140, 15); text(g, 'Mail perso', x0 + 5, y + 4, INK2); y += 21;
  text(g, 'Texte collé', x0, y, SOFT); y += 10; field(g, x0, y, 140, 30, '', true); text(g, 'moi@exemple.fr', x0 + 5, y + 4, INK2); rect(g, x0 + 5 + tw('moi@exemple.fr') + 1, y + 3, 1, 9, INK2); y += 36;
  text(g, 'Icône', x0, y, SOFT); text(g, 'Couleur', x0 + 84, y, SOFT); y += 10;
  ['sn_home', 'sn_mail', 'sn_phone', 'sn_pen', 'sn_case', 'sn_heart', 'sn_globe', 'sn_id'].forEach((k, i) => { const bx = x0 + (i % 4) * 19, by = y + Math.floor(i / 4) * 19; box(g, bx, by, 17, 17, k === 'sn_mail' ? 'E9F5DC' : 'FFFDF4', k === 'sn_mail' ? '4E9A3C' : LINE, 2); const im = ov(k); stamp(g, im, bx + 8 - Math.floor(im[0].length / 2), by + 8 - Math.floor(im.length / 2)); });
  ['FFFFFF', 'FFE8A3', 'D8F0C8', 'CFE3F7', 'F7D3D8', 'E4D8F5'].forEach((c, i) => { const bx = x0 + 84 + (i % 3) * 19, by = y + Math.floor(i / 3) * 19; box(g, bx, by, 17, 17, c, c === 'CFE3F7' ? '4E9A3C' : 'C9BC8E', 2); if (c === 'CFE3F7') for (const [a, b] of [[4, 8], [5, 9], [6, 10], [7, 9], [8, 8], [9, 7], [10, 6], [11, 5], [12, 4]]) { set(g, bx + a, by + b, '2F6B3A'); set(g, bx + a, by + b + 1, '2F6B3A'); } });
  y += 42;
  // live preview of the ring button
  box(g, 6, 146, 84, 46, 'FFFDF4', LINE, 2); text(g, 'Aperçu', 10, 149, SOFT); disc(g, 48, 168, 9, 'CFE3F7', '8A8798'); const im = ov('sn_mail'); stamp(g, im, 48 - Math.floor(im[0].length / 2), 168 - Math.floor(im.length / 2)); nameTag(g, 48, 179, 'Mail perso');
  box(g, x0, H - 20, tw('Supprimer') + 10, 14, 'FFFDF4', 'C9BC8E', 2); text(g, 'Supprimer', x0 + 5, H - 17, '7E7660');
  const ew = tw('Enregistrer') + 10; box(g, W - 6 - ew, H - 20, ew, 14, '7BC043', '2F6B3A', 2); text(g, 'Enregistrer', W - 1 - ew, H - 17, 'FFFFFF');
  return g;
}
const TOOLS = [['btn_claude', 'Claude'], ['tool_cam', 'Capture'], ['tool_text', 'Texte'], ['tool_pick', 'Pipette'], ['tool_swatch', 'Couleurs'], ['tool_sign', 'Rappel'], ['tool_clip', 'Presse-pap.'], ['tool_folder', 'Dossiers'], ['tool_files', 'Fichiers'], ['tool_chars', 'Caractères'], ['tool_snip', 'Textes'], ['tool_timer', 'Minuteur'], ['tool_note', 'Pense-bête'], ['tool_agenda', 'Tâches'], ['tool_keys', 'Raccourcis']];
function toolsWin() {
  const W = 280, H = 200, g = win(W, H, 'MON CERCLE D’OUTILS');
  text(g, 'Prends un outil et glisse-le où tu veux', 8, 27, SOFT);
  // drawer of tools not in the ring
  box(g, 6, 40, 92, 152, 'FFFDF4', LINE, 2); text(g, 'En réserve', 49 - Math.floor(tw('En réserve') / 2), 44, SOFT);
  const off = [9, 12, 13]; off.forEach((ti, i) => { const [ic, nm] = TOOLS[ti], by = 56 + i * 22; box(g, 10, by, 84, 19, 'FFFFFF', LINE, 2); const im = ov(ic); stamp(g, im, 19 - Math.floor(im[0].length / 2), by + 9 - Math.floor(im.length / 2)); text(g, nm, 30, by + 6, INK2); });
  text(g, 'Pose-le ici', 49 - Math.floor(tw('Pose-le ici') / 2), 166, 'B5AC92'); text(g, 'pour l’enlever', 49 - Math.floor(tw('pour l’enlever') / 2), 176, 'B5AC92');
  // the ring
  const on = TOOLS.map((_, i) => i).filter(i => !off.includes(i) && i !== 11), cx = 194, cy = 118, R = 64;
  const slots = on.length + 1, gap = 10;   // the gap opens where the dragged tool will land
  let k = 0;
  for (let s = 0; s < slots; s++) {
    const a = -Math.PI / 2 + s * 2 * Math.PI / slots, x = Math.round(cx + Math.cos(a) * R), y = Math.round(cy + Math.sin(a) * R * 0.86);
    if (s === gap) { for (let t = 0; t < 360; t += 25) { const r = t * Math.PI / 180; set(g, x + Math.round(Math.cos(r) * 9), y + Math.round(Math.sin(r) * 9), '4E9A3C'); } continue; }
    const [ic] = TOOLS[on[k++]]; disc(g, x, y, 9, 'FFFFFF', '8A8798'); const im = ov(ic); stamp(g, im, x - Math.floor(im[0].length / 2), y - Math.floor(im.length / 2));
  }
  { const t = (on.length + 1) + ' outils'; text(g, t, cx - Math.floor(tw(t) / 2), cy - 3, SOFT); }
  // the tool being dragged, under the cursor, between drawer and ring
  const a = -Math.PI / 2 + gap * 2 * Math.PI / slots; let dx = Math.round(cx + Math.cos(a) * R) - 26; const dy = Math.round(cy + Math.sin(a) * R * 0.86) + 2; dx += 10;
  disc(g, dx + 1, dy + 2, 10, 'C9BC8E'); disc(g, dx, dy, 10, 'E9F5DC', '4E9A3C'); const im = ov('tool_timer'); stamp(g, im, dx - Math.floor(im[0].length / 2), dy - Math.floor(im.length / 2)); nameTag(g, dx, dy - 23, 'Minuteur');
  const cur = ['o.....', 'oo....', 'owo...', 'owwo..', 'owwwo.', 'owwwwo', 'owwoo.', 'oo.wo.', '...oo.']; stamp(g, cur.map(r => [...r].map(c => c === 'o' ? '0E0D15' : c === 'w' ? 'FFFFFF' : '')), dx + 4, dy + 3);
  return g;
}
function wardrobeWin() {
  const W = 300, H = 180, g = win(W, H, 'GARDE-ROBE');
  // her, big, on a little stage
  box(g, 6, 28, 96, 140, 'E9F5DC', 'C9DDB0', 3); rect(g, 10, 140, 88, 3, 'C9DDB0');
  const hat = grid(HATS.crown ? HATS.crown.rows : HATS.santa.rows, HATS.crown ? HATS.crown.pal : HATS.santa.pal), f = A.frame({ lid: 'sparkle', look: [0, 0], mouth: 'grin', blush: 'K' });
  const me = blank(40, 52); stamp(me, hat, 8, 12 + 9 - hat.length); stamp(me, f, 0, 12); stamp(g, scaleUp(me, 2), 14, 36);
  box(g, 14, 150, 80, 13, 'FFFDF4', 'C9BC8E', 2); text(g, 'Tout enlever', 22, 153, '7E7660');
  // tabs
  let tx = 110; ['Chapeaux', 'Tenues', 'Couleurs', 'Yeux'].forEach((t, i) => { const w = tw(t) + 8; box(g, tx, 28, w, 13, i === 0 ? '7BC043' : 'FFFDF4', i === 0 ? '2F6B3A' : 'C9BC8E', 2); text(g, t, tx + 4, 31, i === 0 ? 'FFFFFF' : '7E7660'); tx += w + 3; });
  // owned items grid, the worn one checked, locked ones greyed
  const keys = Object.keys(HATS).slice(0, 12);
  keys.forEach((k, i) => {
    const bx = 110 + (i % 4) * 44, by = 46 + Math.floor(i / 4) * 43, owned = i < 7, worn = k === 'crown' || (!HATS.crown && i === 0);
    box(g, bx, by, 41, 40, worn ? 'E9F5DC' : owned ? 'FFFDF4' : 'EDE8DA', worn ? '4E9A3C' : LINE, 2);
    let hg = grid(HATS[k].rows, HATS[k].pal); if (!owned) hg = hg.map(r => r.map(v => v ? mix(v, 'EDE8DA', 0.6) : v));
    const sm = hg[0].length > 26 ? hg : hg; stamp(g, sm, bx + 20 - Math.floor(sm[0].length / 2), by + 4 + Math.max(0, 16 - sm.length));
    if (worn) { disc(g, bx + 35, by + 5, 4, '7BC043', '2F6B3A'); for (const [a, b] of [[-2, 0], [-1, 1], [0, 2], [1, 1], [2, 0], [3, -1]]) set(g, bx + 35 + a - 0.5, by + 5 + b - 0.5, 'FFFFFF'); }
    if (!owned) { disc(g, bx + 15, by + 31, 3, 'F6D55C', 'C9952B'); text(g, '8', bx + 21, by + 28, '8A7E5A'); }
    else if (worn) text(g, 'Porté', bx + 20 - Math.floor(tw('Porté') / 2), by + 28, '2F6B3A');
  });
  return g;
}


// ================================================ BOARD 10: menus put in order, one dressing room, "Demander à Claude" v2
const INK = '2B2340', SOFT9 = '7E7660', LINE9 = 'C9BC8E', GREEN = '4E9A3C', PAPER = 'FFFDF4';
const ovs = k => EXTRA_OVER[k] ? ov(k) : blank(1, 1);
const centerStamp = (g, im, cx, cy) => stamp(g, im, cx - Math.floor(im[0].length / 2), cy - Math.floor(im.length / 2));
function cursor(g, x, y) { const c = ['o.....', 'oo....', 'owo...', 'owwo..', 'owwwo.', 'owwwwo', 'owwoo.', 'oo.wo.', '...oo.']; stamp(g, c.map(r => [...r].map(v => v === 'o' ? '0E0D15' : v === 'w' ? 'FFFFFF' : '')), x, y); }
function bigBtn(g, x, y, w, label, main) { box(g, x, y, w, 15, main ? '7BC043' : PAPER, main ? '2F6B3A' : LINE9, 2); text(g, label, x + Math.floor((w - tw(label)) / 2), y + 4, main ? 'FFFFFF' : SOFT9); }
function claudeChip(g, x, y, label) { const w = tw(label) + 20; box(g, x, y, w, 15, 'FCEDE6', 'D97757', 2); centerStamp(g, ovs('btn_claude'), x + 8, y + 7); text(g, label, x + 16, y + 4, 'A94F32'); return x + w; }

// ---------- 1. what she understands from what you show her
function showPanel(kind) {
  const W = 132, H = 104, g = deskBg(W, H);
  if (kind === 'text') { box(g, 6, 6, 120, 52, 'FFFFFF', '8A8798', 2); [[12, 14, 80], [12, 22, 104], [12, 30, 96], [12, 38, 100], [12, 46, 60]].forEach(([x, y, w], i) => { const on = i >= 1 && i <= 3; if (on) rect(g, x - 1, y - 2, w + 2, 8, 'B9D7F5'); for (let k = 0; k < w; k++) if (k % 8 < 6) rect(g, x + k, y, 1, 4, on ? '2F4F7A' : 'B4B0BE'); }); }
  if (kind === 'link') { box(g, 6, 6, 120, 52, 'FFFFFF', '8A8798', 2); rect(g, 7, 7, 118, 12, 'E6E3EE'); box(g, 10, 9, 112, 9, PAPER, LINE9, 1); rect(g, 13, 10, 82, 7, 'B9D7F5'); text(g, 'lemonde.fr/eco', 14, 10, '2F4F7A'); for (let y = 26; y < 54; y += 8) for (let k = 0; k < 100; k++) if (k % 8 < 6) rect(g, 12 + k, y, 1, 4, 'B4B0BE'); }
  if (kind === 'file') { box(g, 6, 6, 120, 52, 'FFFFFF', '8A8798', 2); [['tool_fpdf', 'devis.pdf', true], ['tool_fimg', 'photo.jpg', false], ['tool_file', 'notes.txt', false]].forEach(([ic, nm, on], i) => { const x = 12 + i * 38; if (on) box(g, x - 3, 14, 36, 36, 'D8E9FA', '6EA3D8', 1); centerStamp(g, scaleUp(ovs(ic), 2), x + 15, 26); text(g, nm.split(".")[0], x - 1, 41, INK); }); }
  if (kind === 'none') { box(g, 6, 6, 120, 52, 'FFFFFF', '8A8798', 2); rect(g, 16, 14, 40, 28, 'F2C94C'); disc(g, 76, 26, 9, '7FB2E8'); for (let y = 46; y < 54; y += 6) for (let k = 0; k < 90; k++) if (k % 8 < 6) rect(g, 12 + k, y, 1, 3, 'B4B0BE'); dash(g, 12, 10, 78, 36, '0E0D15'); cursor(g, 88, 42); }
  // the label in the middle of the ring
  const lab = { text: 'Texte : 42 mots', link: 'Lien : lemonde.fr', file: 'Fichier : devis.pdf', none: 'Rien : une zone' }[kind];
  const w = tw(lab) + 12; disc(g, 66, 76, 10, 'FCEDE6', 'D97757'); centerStamp(g, ovs('btn_claude'), 66, 76);
  box(g, 66 - Math.floor(w / 2), 89, w, 13, 'E9F5DC', GREEN, 2); text(g, lab, 66 - Math.floor(w / 2) + 6, 92, '2F6B3A');
  [-1, 1].forEach(s => { for (let t = 0; t < 7; t++) disc(g, 66 + s * (22 + t * 2), 76 - t * 3, 0, 'C9C4D6'); });
  return g;
}
// after a capture: the bubble she shows gets a Claude button
function captureBubble() {
  const W = 220, H = 120, g = deskBg(W, H); const f = A.frame({ lid: 'sparkle', look: [0, 0], mouth: 'grin', blush: 'K' }); stamp(g, f, 160, H - 8 - 40);
  const bw = 118, bh = 74, bx = 30, by = 6; stamp(g, bigBubble(bw, bh, 112), bx, by);
  rect(g, bx + 8, by + 8, 102, 40, 'EAF3FD'); rect(g, bx + 14, by + 14, 34, 22, 'F2C94C'); disc(g, bx + 70, by + 24, 8, '7FB2E8'); for (let k = 0; k < 90; k++) if (k % 8 < 6) rect(g, bx + 14 + k, by + 41, 1, 3, 'B4B0BE');
  claudeChip(g, bx + 8, by + 53, 'Demander à Claude');
  return g;
}
// the answer, v2: "Continuer avec Claude" first
function answerV2(reply) {
  const W = 250, H = reply ? 206 : 178, g = deskBg(W, H); const f = A.frame({ lid: 'sparkle', look: [0, 0], mouth: 'grin', blush: 'K' }); stamp(g, f, 198, H - 8 - 40);
  const bw = 196, bh = reply ? 156 : 128, bx = 6, by = 6; stamp(g, bigBubble(bw, bh, 186), bx, by);
  centerStamp(g, ovs('btn_claude'), bx + 11, by + 10); text(g, 'Résumé', bx + 20, by + 7, '2F6B3A'); text(g, 'Lien : lemonde.fr', bx + bw - 8 - tw('Lien : lemonde.fr'), by + 7, 'B5AC92');
  ['- Les prix baissent encore', '- La BCE garde ses taux', '- Le chômage reste stable'].forEach((l, i) => text(g, l, bx + 8, by + 22 + i * 12, INK));
  let y = by + 62;
  if (!reply) {
    box(g, bx + 8, y, bw - 16, 18, '7BC043', '2F6B3A', 2); centerStamp(g, ovs('btn_claude'), bx + 19, y + 9); text(g, 'Continuer avec Claude', bx + 30, y + 6, 'FFFFFF');
    y += 24; let x = bx + 8; x = chip(g, x, y, 'Copier', false) + 4; chip(g, x, y, 'Remplacer', false);
    text(g, 'ou dans l’appli Claude', bx + 8, y + 18, 'B5AC92');
  } else {
    box(g, bx + 8, y, bw - 16, 16, 'E9F5DC', GREEN, 2); text(g, 'Toi : et pour l’Espagne ?', bx + 13, y + 4, '2F6B3A'); y += 22;
    ['- Inflation un peu plus haute', '- Croissance plus forte'].forEach((l, i) => text(g, l, bx + 8, y + i * 12, INK)); y += 28;
    box(g, bx + 8, y, bw - 34, 16, PAPER, GREEN, 2); text(g, 'Écris ta question…', bx + 13, y + 4, 'B5AC92'); rect(g, bx + 13, y + 3, 1, 10, INK);
    box(g, bx + bw - 24, y, 16, 16, '7BC043', '2F6B3A', 2); text(g, '>', bx + bw - 18, y + 4, 'FFFFFF');
    y += 22; let x = bx + 8; x = chip(g, x, y, 'Copier', false) + 4; x = chip(g, x, y, 'Remplacer', false) + 4; chip(g, x, y, 'Appli', false);
  }
  return g;
}

// ---------- 2. one dressing room: what she owns and what she can buy, in the same place
function dressing(trying) {
  const W = 314, H = 214, g = win(W, H, 'DRESSING');
  // coins in the header
  disc(g, W - 62, 11, 4, 'F6D55C', 'C9952B'); text(g, '170', W - 55, 8, 'FFFFFF');
  box(g, 6, 28, 96, 176, 'E9F5DC', 'C9DDB0', 3); rect(g, 10, 150, 88, 3, 'C9DDB0');
  const hatK = trying ? 'crown' : 'straw'; const hat = grid((HATS[hatK] || HATS.santa).rows, (HATS[hatK] || HATS.santa).pal);
  const f = A.frame({ lid: 'sparkle', look: [0, 0], mouth: 'grin', blush: 'K' }); const me = blank(40, 52); stamp(me, hat, 8 + Math.floor((24 - hat[0].length) / 2), 12 + 9 - hat.length); stamp(me, f, 0, 12); stamp(g, scaleUp(me, 2), 14, 44);
  if (trying) { box(g, 10, 32, 50, 12, 'FFF3C4', 'E0B23A', 2); text(g, 'Essai', 22, 34, '8A5A1A'); [[16, 60], [86, 52], [80, 92]].forEach(([x, y]) => { set(g, x, y, 'FFFFFF'); set(g, x - 1, y, 'F6D55C'); set(g, x + 1, y, 'F6D55C'); set(g, x, y - 1, 'F6D55C'); set(g, x, y + 1, 'F6D55C'); }); }
  if (trying) { text(g, 'Couronne', 54 - Math.floor(tw('Couronne') / 2), 158, INK); disc(g, 42, 173, 3, 'F6D55C', 'C9952B'); text(g, '30', 48, 170, INK); bigBtn(g, 12, 184, 84, 'Acheter', true); }
  else { text(g, 'Chapeau de paille', 54 - Math.floor(tw('Chapeau de paille') / 2), 158, INK); text(g, 'Porté', 54 - Math.floor(tw('Porté') / 2), 170, '2F6B3A'); bigBtn(g, 12, 184, 84, 'Tout enlever', false); }
  let tx = 110; ['Chapeaux', 'Tenues', 'Couleurs', 'Yeux'].forEach((t, i) => { const w = tw(t) + 10; box(g, tx, 28, w, 14, i === 0 ? '7BC043' : PAPER, i === 0 ? '2F6B3A' : LINE9, 2); text(g, t, tx + 5, 31, i === 0 ? 'FFFFFF' : SOFT9); tx += w + 3; });
  let fx = 110; ['Tout', 'À moi', 'À acheter'].forEach((t, i) => { const w = tw(t) + 8; box(g, fx, 46, w, 12, i === 0 ? 'E9F5DC' : PAPER, i === 0 ? GREEN : LINE9, 2); text(g, t, fx + 4, 48, i === 0 ? '2F6B3A' : SOFT9); fx += w + 3; });
  const keys = Object.keys(HATS).filter(k => k !== 'nightcap').slice(0, 12);
  keys.forEach((k, i) => {
    const bx = 110 + (i % 4) * 49, by = 62 + Math.floor(i / 4) * 47, owned = (i < 5 && k !== 'crown') || k === 'straw', worn = !trying && k === 'straw', sel = trying && k === 'crown';
    box(g, bx, by, 46, 44, sel ? 'FFF3C4' : worn ? 'E9F5DC' : PAPER, sel ? 'E0B23A' : worn ? GREEN : LINE9, 2);
    const hg = grid(HATS[k].rows, HATS[k].pal); centerStamp(g, hg, bx + 23, by + 17);
    if (worn) text(g, 'Porté', bx + 23 - Math.floor(tw('Porté') / 2), by + 32, '2F6B3A');
    else if (owned) text(g, 'À toi', bx + 23 - Math.floor(tw('À toi') / 2), by + 32, '7BA05B');
    else { const p = k === 'crown' ? '30' : String(10 + (i * 7) % 25); disc(g, bx + 18 - Math.floor(tw(p) / 2), by + 35, 3, 'F6D55C', 'C9952B'); text(g, p, bx + 24 - Math.floor(tw(p) / 2), by + 32, '8A7E5A'); }
    if (i === 6 || i === 10) { const bw = tw('-20%') + 4; box(g, bx + 44 - bw, by + 2, bw, 10, 'E0574A', 'AE2B32', 1); text(g, '-20%', bx + 46 - bw, by + 3, 'FFFFFF'); }
  });
  return g;
}

// ---------- 3. settings: fewer tabs, sections that fold
function toggleSw(g, x, y, on) { box(g, x, y, 20, 10, on ? '7BC043' : 'D9D2B8', on ? '2F6B3A' : 'B5AC92', 4); disc(g, on ? x + 14 : x + 5, y + 4, 3, 'FFFFFF', on ? '2F6B3A' : 'B5AC92'); }
function stepper(g, x, y, v) { box(g, x, y, 10, 10, PAPER, LINE9, 2); text(g, '-', x + 3, y + 1, SOFT9); text(g, v, x + 14, y + 2, INK); const e = x + 16 + tw(v); box(g, e, y, 10, 10, PAPER, LINE9, 2); text(g, '+', e + 2, y + 1, SOFT9); }
function setRow(g, x, y, w, label, sub, ctl) {
  text(g, label, x + 6, y + 2, INK); if (sub) text(g, sub, x + 6, y + 12, 'A39878');
  if (ctl && ctl[0] === 'sw') toggleSw(g, x + w - 26, y + 5, ctl[1]);
  if (ctl && ctl[0] === 'st') stepper(g, x + w - 34 - tw(ctl[1]), y + 5, ctl[1]);
  if (ctl && ctl[0] === 'bt') { const bw = tw(ctl[1]) + 10; box(g, x + w - bw - 6, y + 4, bw, 13, ctl[2] ? '7BC043' : PAPER, ctl[2] ? '2F6B3A' : LINE9, 2); text(g, ctl[1], x + w - bw - 1, y + 7, ctl[2] ? 'FFFFFF' : SOFT9); }
  return y + (sub ? 24 : 16);
}
function section(g, x, y, w, title, open, summary, rows) {
  box(g, x, y, w, 15, open ? 'E9F5DC' : PAPER, open ? 'B9DDA0' : LINE9, 2);
  // chevron
  if (open) { for (let i = 0; i < 4; i++) for (let k = i; k < 7 - i; k++) set(g, x + 5 + k, y + 6 + i, '2F6B3A'); } else { for (let i = 0; i < 4; i++) for (let k = i; k < 7 - i; k++) set(g, x + 6 + i, y + 4 + k, SOFT9); }
  text(g, title, x + 15, y + 4, open ? '2F6B3A' : INK); if (summary) text(g, summary, x + w - 6 - tw(summary), y + 4, 'A39878');
  y += 17; if (open) for (const r of rows) y = setRow(g, x, y, w, r[0], r[1], r[2]);
  return y + 3;
}
const STABS = [['Pistache', 'm_gear'], ['Prendre soin', 'm_care'], ['Pour toi', 'ic_water'], ['Outils', 'tool_pick'], ['Claude', 'btn_claude'], ['Système', 'ic_web']];
function settingsWin(tab) {
  const W = 300, H = 232, g = win(W, H, 'RÉGLAGES');
  STABS.forEach(([nm, ic], i) => { const y = 27 + i * 22, on = i === tab; box(g, 4, y, 96, 20, on ? 'E9F5DC' : CREAM, on ? '7BC043' : CREAM, 2); centerStamp(g, ovs(ic), 15, y + 10); text(g, nm, 26, y + 6, on ? '2F6B3A' : '4F4836'); });
  for (let y = 26; y < H - 6; y++) set(g, 103, y, 'E6DEBE');
  const x = 108, w = W - x - 6; let y = 27;
  if (tab === 0) {
    y = section(g, x, y, w, 'Sur ton écran', true, '', [['Visible', 'La cacher sans quitter', ['sw', true]], ['Taille', '', ['st', 'x3']], ['Sa place', 'Au-dessus de l’heure', ['bt', 'Replacer']]]);
    y = section(g, x, y, w, 'Son caractère', false, '5 réglages');
    y = section(g, x, y, w, 'Son look', false, 'Dressing');
    y = section(g, x, y, w, 'Petits plaisirs', false, 'mouches…');
  }
  if (tab === 3) {
    y = section(g, x, y, w, 'Mon cercle d’outils', false, '14 outils');
    y = section(g, x, y, w, 'Raccourcis', true, '', []);
    const grp = [['Écran', 'Capture   Alt+Maj+S'], ['', 'Texte de l’écran   Alt+Maj+T'], ['Écrire', 'Textes tout prêts   Alt+Maj+X'], ['', 'Demander à Claude   Alt+Maj+A'], ['Retrouver', 'Dossiers   Alt+Maj+D']];
    grp.forEach(([gname, line]) => { if (gname) { text(g, gname, x + 6, y, '7BA05B'); y += 10; } const [nm, k] = line.split('   '); text(g, nm, x + 10, y, INK); const kw = tw(k) + 8; box(g, x + w - kw - 6, y - 2, kw, 12, PAPER, LINE9, 2); text(g, k, x + w - kw - 2, y, SOFT9); y += 13; });
    text(g, '+ 8 autres…', x + 10, y, 'A39878'); y += 13;
    y = section(g, x, y, w, 'Demander à Claude', false, '5 demandes');
    y = section(g, x, y, w, 'Textes tout prêts', false, '4 textes');
    y = section(g, x, y, w, 'Captures, couleurs…', false, '');
  }
  if (tab === 5) {
    y = section(g, x, y, w, 'Démarrage', true, '', [['Lancer avec Windows', 'Elle arrive toute seule', ['sw', true]], ['Icône sur le bureau', '', ['sw', false]]]);
    y = section(g, x, y, w, 'Mises à jour', true, '', [['Version 0.20.0', 'À jour', ['bt', 'Vérifier']]]);
    y = section(g, x, y, w, 'Avancé', false, 'atelier');
  }
  return g;
}

// ---------- 4. her menus
function rootMenu(tama) {
  const W = 290, H = 160, g = deskBg(W, H); const f = A.frame({ lid: 'sparkle', look: [0, 0], mouth: 'grin', blush: 'K' }); stamp(g, f, 125, H - 8 - 40);
  const items = tama ? [['m_eat', 'Manger'], ['m_play', 'Jouer'], ['m_care', 'Soins'], ['m_shop', 'Boutique'], ['m_dress', 'Dressing'], ['m_gear', 'Réglages']] : [['btn_sleep', 'Dormir'], ['m_dress', 'Dressing'], ['tool_agenda', 'Tâches'], ['m_gear', 'Réglages']];
  const cx = 145, cy = H - 34, R = 108;
  items.forEach(([ic, nm], i) => { const a = Math.PI + (i + 0.5) * Math.PI / items.length, x = Math.round(cx + Math.cos(a) * R), y = Math.round(cy + Math.sin(a) * R * 0.8); disc(g, x, y, 11, 'FFFFFF', '8A8798'); centerStamp(g, ovs(ic), x, y); nameTag(g, x, y + 13, nm); });
  return g;
}
function trayMenu() {
  const W = 150, H = 104, g = deskBg(W, H); rect(g, 0, H - 12, W, 12, '1C1B24'); centerStamp(g, ovs('btn_claude'), W - 20, H - 6);
  const mx = 8, my = 6, mw = 132; box(g, mx, my, mw, 82, PAPER, '8A8798', 2);
  const rows = [['Visible', 'sw'], ['Mes tâches', ''], ['Réglages…', ''], ['-', ''], ['Pause 1 h', ''], ['Quitter', '']];
  let y = my + 4; rows.forEach(([t, k]) => { if (t === '-') { rect(g, mx + 4, y + 2, mw - 8, 1, 'E6DEBE'); y += 6; return; } text(g, t, mx + 8, y + 2, INK); if (k === 'sw') toggleSw(g, mx + mw - 28, y + 1, true); y += 13; });
  return g;
}

// ------------------------------------------------ the page
const out = process.argv[2] || path.join(__dirname, '..', 'proposals'); fs.mkdirSync(out, { recursive: true });
let IMGN = 0; const img = (g, s = 3) => { const b = A.png(g, s); if (process.env.DUMP) fs.writeFileSync(path.join(process.env.DUMP, 'h' + String(IMGN++).padStart(2, '0') + '.png'), b); return 'data:image/png;base64,' + b.toString('base64'); };
const fig = (g, l, s = 3) => `<figure><img src="${img(g, s)}"><figcaption>${l}</figcaption></figure>`;
const sec = (title, desc, body) => `<section><h2>${title}</h2>${desc ? `<p>${desc}</p>` : ''}<div class="grid">${body}</div></section>`;
const html = `<!doctype html><html lang="fr"><head><meta charset="utf-8"><title>Pistache : menus rangés, dressing, Demander à Claude</title>
<style>body{margin:0;background:#f4f1ea;color:#2b2a33;font:15px/1.5 system-ui,sans-serif;padding:28px;max-width:1240px}h1{font-size:22px;margin:0 0 6px}h2{font-size:18px;margin:34px 0 4px}p{color:#55525e;margin:4px 0 12px}.grid{display:flex;flex-wrap:wrap;gap:18px;align-items:flex-end}figure{margin:0;text-align:center}img{image-rendering:pixelated;border-radius:10px}figcaption{font-size:13px;color:#55525e;margin-top:6px;max-width:460px}.note{background:#fffdf4;border:1px solid #e3dcc4;border-radius:10px;padding:10px 14px;color:#4f4836;max-width:1100px}.note b{color:#2f6b3a}table{border-collapse:collapse;font-size:14px;margin:6px 0}td,th{border:1px solid #e3dcc4;padding:5px 10px;text-align:left;vertical-align:top}th{background:#eef6e4;color:#2f6b3a}ol,ul{margin:6px 0 6px 20px;padding:0}li{margin:3px 0}</style></head><body>
<h1>Planche 10 : des menus rangés, un seul dressing, « Demander à Claude » version 2</h1>
<p>Rien n’est encore construit. L’icône du lit reste la A (lit et couette), déjà en place.</p>
${sec('1 · Demander à Claude : une seule touche, elle devine ce que tu lui montres', 'Tu sélectionnes quelque chose puis Alt+Maj+A (ou l’outil du cercle). L’étiquette verte au milieu du cercle dit ce qu’elle a compris. Pas d’étape en plus : tu choisis juste ta demande.', [
  fig(showPanel('text'), 'Texte sélectionné : il part tel quel.', 2),
  fig(showPanel('link'), 'Un lien (sélectionné ou copié) : Claude va lire la page.', 2),
  fig(showPanel('file'), 'Un fichier sélectionné dans l’explorateur (PDF, image, texte) : Claude le lit.', 2),
  fig(showPanel('none'), 'Rien de sélectionné : après ton choix, elle sort son cadre et tu entoures une zone (image).', 2),
  fig(captureBubble(), 'Et la capture que tu fais déjà en cliquant-glissant : sa bulle gagne un bouton « Demander à Claude ». Image ou texte, Claude comprend les deux.')].join(''))}
${sec('2 · La réponse : « Continuer avec Claude » en avant', 'Le gros bouton vert te laisse poser une autre question directement dans la bulle, sans ouvrir Claude. L’appli Claude reste possible, en petit.', [
  fig(answerV2(false), 'La réponse arrive : Continuer (en grand), Copier, Remplacer. « ou dans l’appli Claude » en petit dessous.'),
  fig(answerV2(true), 'Après « Continuer » : tu écris dans la bulle, la discussion continue (même conversation Claude).')].join('') + `<div class="note">La fenêtre « Mes demandes à Claude » de la planche 9 ne change pas. Par défaut, je prends l’option A (<code>claude -p</code>, ton abonnement) ; « Continuer » reprend la même conversation.</div>`)}
${sec('3 · Un seul Dressing (fini la fenêtre en plus)', 'Comme dans les jeux de mascotte : tout est au même endroit. Tes affaires et celles à acheter sont dans la même grille. Un clic sur une chose pas encore à toi la fait essayer sur elle ; le bouton Acheter apparaît sous elle. La boutique ne garde que Manger, Jouer et Soins.', [
  fig(dressing(false), 'Le Dressing : filtres Tout / À moi / À acheter. « Porté », « À toi » ou le prix. Une petite promo de temps en temps (-20 %).'),
  fig(dressing(true), 'Clic sur la couronne (pas à toi) : elle l’essaie, « Essai » en haut, et « Acheter » sous elle. Tu changes d’onglet : l’essai s’enlève.')].join('') + `<div class="note"><b>Avec ça :</b> plus de rayons Habits et Style dans la boutique ; les pièces sont visibles en haut du Dressing ; quand tu achètes, elle le porte tout de suite et fait la fête. Si tu fermes sans acheter, l’essai s’enlève tout seul.</div>`)}
${sec('4 · Les réglages : 6 onglets, des parties qui se déplient', 'Aujourd’hui : 8 onglets, le mode Tamagotchi en double, un onglet Outils très long, des onglets presque vides (Mises à jour, Atelier). Nouvelle idée : chaque onglet a quelques parties ; un clic sur le titre les ouvre ou les ferme, et une partie fermée dit en gris ce qu’elle contient.', [
  fig(settingsWin(0), 'Pistache : Sur ton écran (ouvert), Son caractère, Son look, Petits plaisirs (fermés).'),
  fig(settingsWin(3), 'Outils : les raccourcis rangés par famille (Écran, Écrire, Retrouver, Temps), le reste replié.'),
  fig(settingsWin(5), 'Système : démarrage, mises à jour et, replié, l’atelier pour les curieux.')].join('') + `<div class="note"><table>
<tr><th>Onglet</th><th>Parties</th></tr>
<tr><td><b>Pistache</b></td><td>Sur ton écran (visible, taille, place) · Son caractère (m’écouter, langue, s’endort après, cachée en plein écran) · Son look (→ Dressing, personnalité) · Petits plaisirs (mouches)</td></tr>
<tr><td><b>Prendre soin</b></td><td>Mode « Je m’occupe d’elle » (une seule fois, ici) · Sa fiche et ses pièces · Sa vie (durée, âge) · Sauvegarde (exporter, importer) · Gagner des pièces (aide)</td></tr>
<tr><td><b>Pour toi</b></td><td>Boire de l’eau · Aller dormir</td></tr>
<tr><td><b>Outils</b></td><td>Mon cercle d’outils · Raccourcis (par famille) · Demander à Claude · Textes tout prêts · Mes tâches et agenda · Captures · Pipette · Convertir (taux du jour)</td></tr>
<tr><td><b>Claude</b></td><td>Connexion · Ce qu’elle fait (aide repliée)</td></tr>
<tr><td><b>Système</b></td><td>Démarrage · Mises à jour · Avancé (atelier)</td></tr></table></div>`)}
${sec('5 · Ses menus', 'Les bulles du clic droit ont enfin leur nom. Le menu de l’icône près de l’heure gagne Mes tâches et une pause.', [
  fig(rootMenu(true), 'Clic droit, mode Tamagotchi : Manger, Jouer, Soins, Boutique, Dressing, Réglages.'),
  fig(rootMenu(false), 'Clic droit sans Tamagotchi : Dormir, Dressing, Tâches, Réglages (pas de boutique, il n’y a rien à acheter).'),
  fig(trayMenu(), 'Icône près de l’heure : Visible, Mes tâches, Réglages, Pause 1 h (elle se fait discrète), Quitter.')].join('') + `<div class="note"><b>Où trouver quoi :</b>
<ul><li><b>Clic gauche sur elle</b> ou <b>Alt+Maj+Espace</b> : tes outils de travail (ton cercle).</li>
<li><b>Clic droit sur elle</b> : s’occuper d’elle, Dressing, Réglages.</li>
<li><b>Raccourcis</b> : un cercle précis tout de suite (dossiers, fichiers, caractères, textes, minuteur, Demander à Claude).</li>
<li><b>Icône près de l’heure</b> : la cacher, la mettre en pause, quitter.</li></ul>
<b>Questions pour toi :</b> ① Les 6 onglets et leurs parties te vont ? ② Sans Tamagotchi, je mets bien Mes tâches dans le clic droit ? ③ La petite promo dans le Dressing, oui ou non ? ④ La pause 1 h dans le menu de l’icône, ça te sert ?</div>`)}
</body></html>`;
fs.writeFileSync(path.join(out, 'propositions10.html'), html);
console.log('ok', (html.length / 1024).toFixed(0) + ' KB');
