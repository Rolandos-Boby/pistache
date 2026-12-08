// Pistache — board 11: she comes to the middle of the ring around the mouse, in a trance (huge white eyes, mouth open, energy).
// Helpers copied from board 10.
// Usage: node proposals11.js [outDir]   → propositions11.html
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

// ================================================ board 11: she comes to the middle of the ring, in a trance
const A2 = new Function('__P', 'require', '__BOX', CORE + '\nreturn {frame};')(Object.assign({}, ADULT, { noArms: true }), req, BOX);
const INK = '2B2340', SOFT9 = '7E7660', LINE9 = 'C9BC8E', GREEN = '4E9A3C', PAPER = 'FFFDF4';
const ovs = k => EXTRA_OVER[k] ? ov(k) : blank(1, 1);
const centerStamp = (g, im, cx, cy) => stamp(g, im, cx - Math.floor(im[0].length / 2), cy - Math.floor(im.length / 2));
function cursor(g, x, y) { const c = ['o.....', 'oo....', 'owo...', 'owwo..', 'owwwo.', 'owwwwo', 'owwoo.', 'oo.wo.', '...oo.']; stamp(g, c.map(r => [...r].map(v => v === 'o' ? '0E0D15' : v === 'w' ? 'FFFFFF' : '')), x, y); }
function deskBg(W, H) { const g = blank(W, H); for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) g[y][x] = mix('2B5876', '4E4376', (x + y) / (W + H)); return g; }
function nightBg(W, H) { const g = blank(W, H); for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) g[y][x] = mix('1E1B3A', '3A2456', (x + y) / (W + H)); return g; }
function nameTag(g, cx, y, s) { const w = tw(s) + 6; box(g, Math.round(cx - w / 2), y, w, 11, 'FFFFFF', '0E0D15', 1); text(g, s, Math.round(cx - w / 2) + 3, y + 2, INK); }
const SK = { o: '0E0D15', g: '7BC043', h: '95D150', d: '4E9A3C', y: 'CDEB7A' };
const TONGUE = 'EC7C86', TONGUE_D = '7A2440', TONGUE_H = 'F7AAB2';

// ---------- her trance face: huge white eyes (no pupil), mouth wide open (the tongue shows)
function whiteEye(R, line) {
  return function (g, cx, cy) {
    const inE = (x, y) => Math.hypot(x + 0.5 - cx, y + 0.5 - cy) <= R;
    for (let y = Math.floor(cy - R - 1); y <= Math.ceil(cy + R + 1); y++) for (let x = Math.floor(cx - R - 1); x <= Math.ceil(cx + R + 1); x++) {
      if (!g[y] || x < 0 || x >= g[0].length || !inE(x, y)) continue;
      const edge = !inE(x + 1, y) || !inE(x - 1, y) || !inE(x, y + 1) || !inE(x, y - 1);
      g[y][x] = edge ? (line || 'o') : (y + 0.5 > cy + R * 0.5 ? 'E4F3FF' : 'FFFFFF');
    }
  };
}
function tranceFace(eyeLine, mouth) { BOX.eye = whiteEye(7.6, eyeLine); const f = A2.frame({ mouth: mouth || 'gape3', blush: 'K' }); BOX.eye = null; return f; }
const FACE_MOUTH = [20, 27];   // where the tongue leaves the mouth (frog coords)

// ---------- arms and legs (on an 80 x 80 canvas, the frog's 40 x 40 frame in the middle)
const FC = 80, FO = 20;   // canvas size, frog offset
function limb(L, pts, r = 1) { for (let i = 0; i < pts.length - 1; i++) line(L, pts[i][0], pts[i][1], pts[i + 1][0], pts[i + 1][1], SK.g, r); }
function hand(L, x, y, ang, spread = 0.75) {
  disc(L, x, y, 2, SK.g);
  for (const k of [-1, 0, 1]) { const a = ang + k * spread, ex = x + Math.cos(a) * 4.2, ey = y + Math.sin(a) * 4.2; line(L, x, y, ex, ey, SK.g, 0); set(L, Math.round(ex), Math.round(ey), SK.h); }
}
function foot(L, x, y, s) { for (const k of [-1, 0, 1]) line(L, x, y, x + s * 1 + k * 2.2, y + 3, SK.g, 0); }
function shade(L) {   // light on top, a little darker below
  const o = L.map(r => r.slice());
  for (let y = 0; y < L.length; y++) for (let x = 0; x < L[0].length; x++) if (L[y][x] === SK.g) { if (!get(L, x, y - 1)) o[y][x] = SK.h; else if (!get(L, x, y + 1)) o[y][x] = SK.d; }
  return o;
}
function limbsLayer(arms, legs) {
  const L = blank(FC, FC), X = v => v + FO, Y = v => v + FO;
  for (const s of [-1, 1]) {
    const sx = X(20 + s * 12), sy = Y(29);
    if (arms === 'V') { limb(L, [[sx, sy], [X(20 + s * 19), Y(20)], [X(20 + s * 24), Y(11)]]); hand(L, X(20 + s * 24), Y(10), s < 0 ? -2.2 : -0.95); }
    if (arms === 'T') { limb(L, [[sx, sy], [X(20 + s * 21), Y(27)], [X(20 + s * 28), Y(26)]]); hand(L, X(20 + s * 29), Y(26), s < 0 ? Math.PI : 0); }
    if (arms === 'palms') { limb(L, [[sx, sy + 1], [X(20 + s * 21), Y(34)], [X(20 + s * 26), Y(27)]]); hand(L, X(20 + s * 26), Y(26), -Math.PI / 2, 0.8); }
    if (legs === 'dangle') { limb(L, [[X(20 + s * 6), Y(35)], [X(20 + s * 9), Y(42)], [X(20 + s * 8), Y(48)]]); foot(L, X(20 + s * 8), Y(48), s); }
    if (legs === 'kick') { limb(L, [[X(20 + s * 6), Y(35)], [X(20 + s * 12), Y(41)], [X(20 + s * 16), Y(45)]]); foot(L, X(20 + s * 16), Y(45), s); }
  }
  if (legs === 'lotus') {   // sitting cross-legged in the air
    for (const s of [-1, 1]) for (let y = -3; y <= 3; y++) for (let x = -10; x <= 10; x++) if ((x / 10.3) ** 2 + (y / 3.3) ** 2 <= 1) set(L, X(20 + s * 6) + x, Y(40) + y, SK.g);
    for (const s of [-1, 1]) { disc(L, X(20 - s * 15), Y(38), 2, SK.g); foot(L, X(20 - s * 15), Y(38), -s); }
  }
  return outline(shade(L));
}
// the whole figure: limbs behind, then her body with the trance face
function trance(v) {
  const g = blank(FC, FC);
  stamp(g, limbsLayer(v.arms, v.legs), 0, 0);
  stamp(g, tranceFace(v.eyeLine, v.mouth), FO, FO);
  return g;
}
const MOUTH_AT = (cx, cy) => [cx - FC / 2 + FO + FACE_MOUTH[0], cy - FC / 2 + FO + FACE_MOUTH[1]];
const EYES_AT = (cx, cy) => [[cx - FC / 2 + FO + 11, cy - FC / 2 + FO + 13], [cx - FC / 2 + FO + 29, cy - FC / 2 + FO + 13]];

// ---------- effects
function glow(g, cx, cy, R, c, dither = 0.6) { for (let y = -R; y <= R; y++) for (let x = -R; x <= R; x++) { const d = Math.hypot(x, y); if (d > R) continue; if (d > R * dither && (x + y) % 2) continue; if (d > R * 0.85 && (x % 2 || y % 2)) continue; set(g, cx + x, cy + y, c); } }
function sunburst(g, cx, cy, R, n, c1, c2, rot = 0) {
  for (let y = -R; y <= R; y++) for (let x = -R; x <= R; x++) {
    const d = Math.hypot(x, y); if (d > R || d < 3) continue;
    const a = Math.atan2(y, x) + Math.PI + rot, k = Math.floor(a / (2 * Math.PI / n));
    if (k % 2) continue; const t = d / R;
    if (t > 0.65 && (x + y) % 2) continue; if (t > 0.85 && (x % 2 || y % 2)) continue;
    set(g, cx + x, cy + y, mix(c1, c2, t));
  }
}
function star(g, x, y, s, c, core = 'FFFFFF') { for (let i = -s; i <= s; i++) { set(g, x + i, y, c); set(g, x, y + i, c); } if (s >= 3) { set(g, x - 1, y - 1, c); set(g, x + 1, y - 1, c); set(g, x - 1, y + 1, c); set(g, x + 1, y + 1, c); } set(g, x, y, core); }
function ringLine(g, cx, cy, R, c, w = 1, dashed = false) { for (let a = 0; a < 720; a++) { if (dashed && Math.floor(a / 18) % 2) continue; const t = a / 720 * 2 * Math.PI; for (let k = 0; k < w; k++) set(g, cx + Math.cos(t) * (R - k), cy + Math.sin(t) * (R - k), c); } }
function bolt(g, x0, y0, x1, y1, seed, glowC = 'FFE45C') {
  const n = Math.max(3, Math.round(Math.hypot(x1 - x0, y1 - y0) / 4)), px = -(y1 - y0), py = x1 - x0, pl = Math.hypot(px, py) || 1, pts = [];
  for (let i = 0; i <= n; i++) { const t = i / n, off = i === 0 || i === n ? 0 : (((seed * 7 + i * 13) % 5) - 2) * 1.3; pts.push([x0 + (x1 - x0) * t + px / pl * off, y0 + (y1 - y0) * t + py / pl * off]); }
  for (let i = 0; i < n; i++) line(g, pts[i][0], pts[i][1], pts[i + 1][0], pts[i + 1][1], glowC, 1);
  for (let i = 0; i < n; i++) line(g, pts[i][0], pts[i][1], pts[i + 1][0], pts[i + 1][1], 'FFFFFF', 0);
}
function pebble(g, x, y, k = 0) { const P = ['.ooo.', 'oGGWo', 'oGGGo', '.ooo.']; const pal = { o: '3B3A48', G: k ? '8A8798' : '9C98A8', W: 'D8D5E0' }; stamp(g, P.map(r => [...r].map(c => pal[c] || '')), x, y); }
function maskOf(fg) { return fg.map(r => r.map(v => !!v)); }
// flames all around the figure (rising higher above her), coloured from the inside out
function aura(scene, fg, ox, oy, cols, reach, seed) {
  const H = scene.length, W = scene[0].length, D = Array.from({ length: H }, () => Array(W).fill(99)), SY = Array.from({ length: H }, () => Array(W).fill(0)), q = [];
  fg.forEach((r, y) => r.forEach((v, x) => { if (v) { const X = x + ox, Y = y + oy; if (D[Y] && X >= 0 && X < W) { D[Y][X] = 0; SY[Y][X] = Y; q.push([X, Y]); } } }));
  for (let i = 0; i < q.length; i++) { const [x, y] = q[i]; for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1], [1, 1], [-1, 1], [1, -1], [-1, -1]]) { const X = x + a, Y = y + b; if (D[Y] && X >= 0 && X < W && D[Y][X] > D[y][x] + 1 && D[y][x] < reach + 9) { D[Y][X] = D[y][x] + 1; SY[Y][X] = SY[y][x]; q.push([X, Y]); } } }
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    const d = D[y][x]; if (d === 0 || d > 40) continue;
    const up = Math.max(0, SY[y][x] - y), flick = Math.sin(x * 0.85 + seed) * 1.6 + Math.sin(x * 0.37 + seed * 2) * 1.2;
    const t = reach + Math.min(8, up * 0.9) + (up > 0 ? flick : flick * 0.4); if (d > t) continue;
    const k = d / t; set(scene, x, y, k < 0.3 ? 'FFFFFF' : k < 0.55 ? cols[0] : k < 0.8 ? cols[1] : cols[2]);
  }
}
function ghost(scene, fg, ox, oy, c) { fg.forEach((r, y) => r.forEach((v, x) => { if (v && (x + y) % 2 === 0) set(scene, x + ox, y + oy, c); })); }
function silhouette(scene, fg, ox, oy, c) { fg.forEach((r, y) => r.forEach((v, x) => { if (v) set(scene, x + ox, y + oy, c); })); }
function tongue(g, x0, y0, x1, y1, carry) {
  const L = blank(g[0].length, g.length);
  line(L, x0, y0, x1, y1, TONGUE, 1); disc(L, Math.round(x1), Math.round(y1), 2, TONGUE);
  const O = outline(L, TONGUE_D);
  line(O, x0, y0 - 0, x1, y1 - 1, TONGUE_H, 0);   // a shiny line along it
  set(O, Math.round(x1) - 1, Math.round(y1) - 1, 'FFFFFF');
  stamp(g, O, 0, 0);
  if (carry) centerStamp(g, outline(ovs(carry), '0E0D15'), Math.round(x1), Math.round(y1) - 1);
}

// ---------- the four trances
const TR = {
  A: { name: 'A · La révélation', arms: 'V', legs: 'dangle', desc: 'Bras levés au ciel, jambes qui pendent, elle flotte. Derrière elle, des rayons dorés comme une apparition, et des étoiles qui scintillent.',
    back(g, cx, cy, t = 0) { glow(g, cx, cy - 4, 30, 'FFF6C9', 0.55); sunburst(g, cx, cy - 4, 56, 18, 'FFF3B0', 'E9A93A', t * Math.PI / 18); glow(g, cx, cy - 4, 18, 'FFFBE6', 0.7); },
    front(g, cx, cy, t = 0) { [[-36, -30, 2], [34, -26, 3], [-30, 22, 2], [38, 18, 2], [0, -44, 2]].forEach(([x, y, s], i) => star(g, cx + x + (i + t) % 2, cy + y - ((t + i) % 3), s, 'FFE27A')); } },
  B: { name: 'B · Surpuissante', arms: 'T', legs: 'kick', desc: 'Style manga « je dépasse mes limites » : une aura de flammes bleues qui monte, des traînées de lumière qui sortent de ses yeux, des cailloux qui flottent autour.',
    back(g, cx, cy, t = 0, fg) { aura(g, fg, cx - FC / 2, cy - FC / 2, ['BFF4FF', '5FD4F5', '2E7FD8'], 4, 1.3 + t); },
    front(g, cx, cy, t = 0) {
      EYES_AT(cx, cy).forEach(([ex, ey], i) => { const s = i ? 1 : -1; line(g, ex + s * 6, ey - 1, ex + s * 22, ey - 12 - t, '7FE8FF', 1); line(g, ex + s * 6, ey - 1, ex + s * 21, ey - 12 - t, 'FFFFFF', 0); star(g, ex + s * 23, ey - 13 - t, 2, 'BFF4FF'); });
      [[-40, 20, 0], [36, 26, 1], [-30, 34, 1], [42, -8, 0], [-44, -6, 1]].forEach(([x, y, k], i) => pebble(g, cx + x, cy + y - ((t + i) % 2), k));
    } },
  C: { name: 'C · La divinité', arms: 'palms', legs: 'lotus', eyeLine: 'C9952B', desc: 'Assise en l’air, jambes croisées, mains ouvertes avec une boule d’énergie dans chaque main. Un grand cercle doré derrière elle, comme une divinité.',
    back(g, cx, cy, t = 0) { glow(g, cx, cy - 6, 34, '3B2D6E', 0.7); ringLine(g, cx, cy - 8, 28, 'F6D55C', 2); ringLine(g, cx, cy - 8, 30, 'C9952B', 1);
      for (let i = 0; i < 12; i++) { const a = i / 12 * 2 * Math.PI + t * 0.26; disc(g, Math.round(cx + Math.cos(a) * 34), Math.round(cy - 8 + Math.sin(a) * 34), i % 3 ? 0 : 1, 'FFE27A'); } },
    front(g, cx, cy, t = 0) { for (const s of [-1, 1]) { const hx = cx - FC / 2 + FO + 20 + s * 26, hy = cy - FC / 2 + FO + 21 - (t % 2); glow(g, hx, hy, 5, 'C9F7FF', 0.5); disc(g, hx, hy, 2, 'FFFFFF'); }
      [[-34, 26], [36, 30], [0, 38]].forEach(([x, y], i) => star(g, cx + x, cy + y, 1, 'E9D7FF')); } },
  D: { name: 'D · Survoltée', arms: 'T', legs: 'dangle', mouth: 'gape4', desc: 'La version rigolote : elle grésille comme une ampoule, des éclairs partent de partout, et elle tremble (des copies roses et bleues décalées, comme un écran qui bug).',
    back(g, cx, cy, t = 0, fg) { glow(g, cx, cy, 30, '3D3170', 0.6); ghost(g, fg, cx - FC / 2 - 3, cy - FC / 2, 'FF5FA2'); ghost(g, fg, cx - FC / 2 + 3, cy - FC / 2 + 1, '5FE3FF'); },
    front(g, cx, cy, t = 0) { [[-0.4, 30], [0.6, 34], [2.5, 32], [3.4, 30], [4.4, 34], [5.5, 28]].forEach(([a, r], i) => { const ang = a + t * 0.3; bolt(g, cx + Math.cos(ang) * 16, cy + Math.sin(ang) * 14, cx + Math.cos(ang) * r * 1.3, cy + Math.sin(ang) * r * 1.2, i + t); });
      [[-30, -30], [30, -34], [-38, 10], [40, 6]].forEach(([x, y]) => star(g, cx + x, cy + y, 2, 'FFE45C')); } },
};
// a figure with its effects on a scene, centred at cx, cy
function drawTrance(g, key, cx, cy, t = 0, bob = 0) {
  const v = TR[key], fg = trance(v);
  v.back(g, cx, cy + bob, t, fg);
  stamp(g, fg, cx - FC / 2, cy - FC / 2 + bob);
  v.front(g, cx, cy + bob, t);
  return fg;
}
function trancePortrait(key, t = 0) { const W = 124, H = 112, g = nightBg(W, H); drawTrance(g, key, 62, 54, t); return g; }

// ---------- the ring around the mouse, with her in the middle
const TOOLS = [['btn_claude', 'Claude'], ['tool_cam', 'Capture'], ['tool_text', 'Texte de l’écran'], ['tool_pick', 'Pipette'], ['tool_swatch', 'Couleurs'], ['tool_clip', 'Presse-papiers'], ['tool_folder', 'Dossiers'], ['tool_timer', 'Minuteur']];
function ringScene(key, opts = {}) {
  const W = 236, H = 210, g = deskBg(W, H), cx = 118, cy = 102, R = 82;
  const pos = i => { const a = -Math.PI / 2 + i * 2 * Math.PI / TOOLS.length; return [Math.round(cx + Math.cos(a) * R), Math.round(cy + Math.sin(a) * R * 0.9)]; };
  drawTrance(g, key, cx, cy, opts.t || 0);
  TOOLS.forEach(([ic, nm], i) => {
    if (opts.eaten === i) return;
    const [x, y] = pos(i), on = opts.hover === i;
    disc(g, x, y, on ? 14 : 11, on ? 'E9F5DC' : 'FFFFFF', on ? GREEN : '8A8798'); if (on) ringLine(g, x, y, 17, 'FFF3B0', 1, true);
    centerStamp(g, ovs(ic), x, y);
  });
  const [mx, my] = MOUTH_AT(cx, cy);
  if (opts.hover != null && opts.eaten == null) {
    const [x, y] = pos(opts.hover), d = Math.hypot(x - mx, y - my), k = (d - 15) / d;
    tongue(g, mx, my, mx + (x - mx) * k, my + (y - my) * k);
    nameTag(g, x, y < cy ? y - 30 : y + 19, TOOLS[opts.hover][1]);
    cursor(g, x + 6, y + 4);
  } else if (opts.point) {   // the cursor between two tools: the tongue follows it
    const [px, py] = opts.point; tongue(g, mx, my, px - 2, py - 2); cursor(g, px, py);
  } else if (opts.eaten != null) {
    const [x, y] = pos(opts.eaten), k = 0.45; tongue(g, mx, my, mx + (x - mx) * k, my + (y - my) * k, TOOLS[opts.eaten][0]);
    { const w = tw('GLOUPS !') + 8; box(g, mx + 14, my + 12, w, 13, 'FFFFFF', '0E0D15', 2); text(g, 'GLOUPS !', mx + 18, my + 15, 'D8343F'); star(g, mx + 12, my + 10, 2, 'FFE27A'); }
  } else cursor(g, cx + 30, cy + 30);
  return g;
}

// ---------- how she gets there (4 small pictures each)
function arrival(kind, step) {
  const W = 132, H = 96, g = deskBg(W, H), home = [92, 54], cur = [44, 46];   // her place (bottom right), the mouse
  const normal = (spec, x, y) => stamp(g, A.frame(spec), x, y);
  const ringDots = (r) => TOOLS.forEach(([ic], i) => { const a = -Math.PI / 2 + i * 2 * Math.PI / TOOLS.length; disc(g, Math.round(cur[0] + Math.cos(a) * r), Math.round(cur[1] + Math.sin(a) * r * 0.9), r > 30 ? 4 : 2, 'FFFFFF', '8A8798'); });
  if (step === 3) { drawTrance(g, 'A', cur[0], cur[1]); ringDots(40); return g; }
  if (kind === 'tp') {
    if (step === 0) { normal({ lid: 'wide', look: [-1, -1], mouth: 'o' }, home[0], home[1]); box(g, home[0] + 2, home[1] - 9, 9, 13, 'FFFFFF', '0E0D15', 2); text(g, '!', home[0] + 4, home[1] - 6, 'D8343F'); cursor(g, cur[0], cur[1]); }
    if (step === 1) { for (const [x, y, r] of [[0, 0, 7], [-7, 3, 5], [7, 4, 5], [-3, -6, 5], [5, -5, 4]]) disc(g, home[0] + 20 + x, home[1] + 26 + y, r, 'FFFFFF', 'C9C4D6'); text(g, 'POUF', home[0] + 6, home[1] + 4, 'FFFFFF'); star(g, cur[0], cur[1], 3, 'FFE27A'); cursor(g, cur[0] + 4, cur[1] + 4); }
    if (step === 2) { glow(g, cur[0], cur[1], 16, 'FFFBE6', 0.5); star(g, cur[0], cur[1], 9, 'FFFFFF', 'FFFFFF'); ringLine(g, cur[0], cur[1], 26, 'FFFFFF', 1, true); }
  }
  if (kind === 'dash') {
    if (step === 0) { normal({ lid: 'angry', look: [-1, -1], mouth: 'flat', squash: 3 }, home[0], home[1]); for (let i = 0; i < 4; i++) line(g, home[0] + 4 + i * 9, home[1] + 40, home[0] + 1 + i * 9, home[1] + 37, 'C9C4D6', 0); cursor(g, cur[0], cur[1]); }
    if (step === 1) {
      const f = A.frame({ lid: 'angry', look: [-1, -1], mouth: 'flat', stretch: 2 });
      for (let i = 0; i < 3; i++) { const t = (i + 1) / 4; ghost(g, f, Math.round(home[0] + (cur[0] - 20 - home[0]) * t), Math.round(home[1] + (cur[1] - 20 - home[1]) * t), ['4E9A3C', '7BC043', '95D150'][i]); }
      for (let i = 0; i < 6; i++) line(g, home[0] + 30 - i * 3, home[1] + 10 + i * 4, home[0] + 44 - i * 3, home[1] + 18 + i * 4, 'FFFFFF', 0);
      stamp(g, f, cur[0] - 16, cur[1] - 16);
    }
    if (step === 2) { ringLine(g, cur[0], cur[1], 14, 'FFFFFF', 1); ringLine(g, cur[0], cur[1], 22, 'D8E8FF', 1, true); for (let i = 0; i < 8; i++) { const a = i / 8 * 2 * Math.PI; line(g, cur[0] + Math.cos(a) * 26, cur[1] + Math.sin(a) * 24, cur[0] + Math.cos(a) * 34, cur[1] + Math.sin(a) * 31, 'FFFFFF', 0); } star(g, cur[0], cur[1], 5, 'FFE27A'); }
  }
  if (kind === 'sky') {
    const beam = (w, c) => { for (let y = 0; y < cur[1] + 12; y++) for (let x = -w; x <= w; x++) if (Math.abs(x) < w - 1 || (x + y) % 2) set(g, cur[0] + x, y, c); };
    if (step === 0) { beam(3, 'FFF6C9'); normal({ lid: 'wide', look: [-1, -1], mouth: 'o' }, home[0], home[1]); cursor(g, cur[0] + 6, cur[1]); }
    if (step === 1) { beam(13, 'FFF3B0'); beam(6, 'FFFBE6'); stamp(g, A.frame({ lid: 'happy', mouth: 'grin', blush: 'K' }), cur[0] - 20, 4); for (const [x, y, r] of [[0, 0, 5], [-5, 2, 3], [5, 3, 3]]) disc(g, home[0] + 20 + x, home[1] + 30 + y, r, 'FFFFFF', 'C9C4D6'); }
    if (step === 2) { beam(9, 'FFF6C9'); stamp(g, A.frame({ lid: 'happy', mouth: 'grin', blush: 'K' }), cur[0] - 20, cur[1] - 22); ringDots(24); }
  }
  return g;
}
function strip(kind) {
  const frames = [0, 1, 2, 3].map(s => arrival(kind, s)), W = frames.length * 136 - 4, g = blank(W, 96);
  frames.forEach((f, i) => stamp(g, f, i * 136, 0));
  return g;
}

// ------------------------------------------------ the page
const out = process.argv[2] || path.join(__dirname, '..', 'proposals'); fs.mkdirSync(out, { recursive: true });
let IMGN = 0; const img = (g, s = 3) => { const b = A.png(g, s); if (process.env.DUMP) fs.writeFileSync(path.join(process.env.DUMP, 'h' + String(IMGN++).padStart(2, '0') + '.png'), b); return 'data:image/png;base64,' + b.toString('base64'); };
const fig = (g, l, s = 3) => `<figure><img src="${img(g, s)}"><figcaption>${l}</figcaption></figure>`;
const sec = (title, desc, body) => `<section><h2>${title}</h2>${desc ? `<p>${desc}</p>` : ''}<div class="grid">${body}</div></section>`;
const loop = key => { const g = blank(3 * 128 - 4, 112); [0, 1, 2].forEach(t => { const p = nightBg(124, 112); drawTrance(p, key, 62, 54 - (t === 1 ? 1 : 0), t); stamp(g, p, t * 128, 0); }); return g; };
const html = `<!doctype html><html lang="fr"><head><meta charset="utf-8"><title>Pistache : la transe au milieu du cercle</title>
<style>body{margin:0;background:#f4f1ea;color:#2b2a33;font:15px/1.5 system-ui,sans-serif;padding:28px;max-width:1240px}h1{font-size:22px;margin:0 0 6px}h2{font-size:18px;margin:34px 0 4px}p{color:#55525e;margin:4px 0 12px}.grid{display:flex;flex-wrap:wrap;gap:18px;align-items:flex-end}figure{margin:0;text-align:center;max-width:100%}img{image-rendering:pixelated;border-radius:10px;max-width:100%}figcaption{font-size:13px;color:#55525e;max-width:380px;margin:6px auto 0}.note{background:#fff;border:1px solid #e3dccb;border-radius:12px;padding:12px 16px;margin-top:14px;max-width:1100px}</style></head><body>
<h1>Planche 11 : Pistache arrive au milieu du cercle, en transe</h1>
<p>Tu fais le raccourci, le cercle s’ouvre autour de ta souris, et elle débarque presque tout de suite au centre : grands yeux tout blancs, bouche grande ouverte, bras écartés, jambes qui pendent, pleine d’énergie. Sa langue suit ta souris jusqu’à l’outil que tu vas choisir. Rien n’est encore construit.</p>
${sec('1 · Quatre transes au choix', 'Même base pour les quatre : les yeux deviennent énormes et tout blancs (plus de pupille), la bouche s’ouvre en grand et on voit sa langue. Ce qui change : la pose et l’énergie autour d’elle.', ['A', 'B', 'C', 'D'].map(k => fig(trancePortrait(k), `<b>${TR[k].name}</b><br>${TR[k].desc}`, 3)).join(''))}
${sec('2 · Dans le cercle : sa langue suit ta souris', 'Elle reste au centre. Quand tu bouges la souris, le bout de sa langue la suit ; sur un outil, la langue s’y colle et l’outil grossit avec son nom.', [
  fig(ringScene('A', { point: [176, 128] }), 'Entre deux outils : la langue suit le curseur.', 2),
  fig(ringScene('A', { hover: 1 }), 'Sur « Capture » : la langue se colle dessus.', 2),
  fig(ringScene('A', { eaten: 1 }), 'Idée en plus : au clic, elle ravale l’outil (« GLOUPS ! ») et il se lance.', 2)].join(''))}
${sec('3 · Les quatre transes dans le cercle', 'Pour voir ce que ça donne en vrai, avec les outils autour.', ['A', 'B', 'C', 'D'].map((k, i) => fig(ringScene(k, { hover: [1, 3, 6, 4][i] }), TR[k].name, 2)).join(''))}
${sec('4 · Comment elle arrive (en 0,2 seconde environ)', 'Elle part de sa place en bas de l’écran et se retrouve au centre presque instantanément. Trois façons :', [
  fig(strip('tp'), '<b>Téléportation</b> : « ! », POUF à sa place, flash au centre, et la voilà en transe.', 2),
  fig(strip('dash'), '<b>Bond éclair</b> : elle se ramasse, fonce en ligne droite (images fantômes), onde de choc à l’arrivée.', 2),
  fig(strip('sky'), '<b>Rayon du ciel</b> : un rayon de lumière tombe sur ta souris et elle descend dedans, comme une apparition.', 2)].join(''))}
${sec('5 · Elle ne reste pas figée', 'En boucle pendant que le cercle est ouvert : elle flotte un peu de haut en bas, les rayons tournent, les étoiles scintillent.', [fig(loop('A'), 'La révélation (A), 3 images qui tournent en boucle.', 2), fig(loop('B'), 'Surpuissante (B) : les flammes dansent.', 2)].join('') + `<div class="note"><b>Comment je l’imagine :</b>
<ul><li>Ça marche pour tous les cercles qui s’ouvrent <b>autour de la souris</b> (Alt+Maj+Espace, Demander à Claude, Dossiers, Fichiers, Textes…). Le cercle du clic gauche sur elle ne change pas : elle est déjà au milieu.</li>
<li>Quand tu choisis un outil ou que tu fermes le cercle, elle repart à sa place aussi vite qu’elle est venue.</li>
<li>Pour Demander à Claude, l’étiquette verte (« Texte : 26 mots ») passe juste sous ses pieds.</li></ul>
<b>Questions pour toi :</b> ① Quelle transe (A, B, C, D, ou un mélange, par exemple les rayons de A avec les cailloux de B) ? ② Quelle arrivée (téléportation, bond éclair, rayon du ciel) ? ③ Au clic, elle ravale l’outil (« GLOUPS ! ») ou juste la langue qui se rétracte ? ④ Tous les cercles autour de la souris, ou seulement certains ?</div>`)}
</body></html>`;
fs.writeFileSync(path.join(out, 'propositions11.html'), html);
console.log('ok', (html.length / 1024).toFixed(0) + ' KB');
