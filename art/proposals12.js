// Pistache — board 12: her own look in the trance (her frog eyes made "illuminated", big mouths, arms that match her, praying hands),
// on the validated background: golden rays turning and little stars twinkling. Helpers copied from boards 10 and 11.
// Usage: node proposals12.js [outDir]   → propositions12.html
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


// ================================================ board 12: her own look in the trance (keeps her style)
// ---------- eyes: her frog eyes, made "illuminated" in different ways
const SKIN = new Set(['g', 'h', 'y', 'd']);
function eyeStyle(kind) {
  return function (g, cx, cy, side, lid, look, P, eye0) {
    const R = P.eyeR, inE = (x, y) => Math.hypot(x + 0.5 - cx, y + 0.5 - cy) <= R;
    const paint = fn => { for (let y = Math.floor(cy - R - 1); y <= Math.ceil(cy + R + 1); y++) for (let x = Math.floor(cx - R - 1); x <= Math.ceil(cx + R + 1); x++) { if (!g[y] || !inE(x, y)) continue; const edge = !inE(x + 1, y) || !inE(x - 1, y) || !inE(x, y + 1) || !inE(x, y - 1); g[y][x] = edge ? 'o' : fn(x + 0.5 - cx, y + 0.5 - cy, x, y); } };
    const put = (dx, dy, c) => { const x = Math.floor(cx + dx), y = Math.floor(cy + dy); if (g[y] && inE(x, y) && g[y][x] !== 'o') g[y][x] = c; };
    const ringGlow = (c, r0 = 0.6, r1 = 1.8) => { for (let y = Math.floor(cy - R - 3); y <= Math.ceil(cy + R + 3); y++) for (let x = Math.floor(cx - R - 3); x <= Math.ceil(cx + R + 3); x++) { const d = Math.hypot(x + 0.5 - cx, y + 0.5 - cy) - R; if (d > r0 && d < r1 && g[y] && SKIN.has(g[y][x])) g[y][x] = c; } };
    const iris = (dx, dy) => dy < -R * 0.35 ? 'A' : 'a';
    const slit = (dx, dy, w = 2.6) => Math.abs(dy) <= 0.9 && Math.abs(dx) <= w - (Math.abs(dy) > 0.5 ? 0.8 : 0);
    switch (kind) {
      case 'normal': return eye0(g, cx, cy, side, 'none', look);
      case 'sparkle': eye0(g, cx, cy, side, 'none', look); [[-2, -3], [-3, -2], [-2, -2], [-1, -2], [-2, -1]].forEach(([a, b]) => put(a + 0.5, b + 0.5, 'w')); put(2, 1.5, 'w'); put(1, 2.5, 'w'); return;
      case 'star': paint((dx, dy) => { const S = ['..#..', '.###.', '#####', '.###.', '.#.#.'], X = Math.floor(dx + 2.5), Y = Math.floor(dy + 2.5); if (S[Y] && S[Y][X] === '#') return X === 2 && Y === 2 ? 'FFFFFF' : 'FFF3A0'; return iris(dx, dy); }); return;
      case 'gold': paint((dx, dy) => slit(dx, dy, 2.2) ? 'B07A1E' : dy < -R * 0.35 ? 'F2C94C' : 'FFE98A'); put(-1.5, -2.5, 'w'); put(-0.5, -2.5, 'w'); ringGlow('FFF3B0'); return;
      case 'spiral': paint((dx, dy) => { const r = Math.hypot(dx, dy), t = (Math.atan2(dy, dx * side) + Math.PI) / (2 * Math.PI); for (let k = 0; k < 3; k++) if (Math.abs(r - (t + k) * 1.55) < 0.55) return 'p'; return 'FFFFFF'; }); return;
      case 'serene': eye0(g, cx, cy, side, 'closed', look); ringGlow('FFF3B0', -1.2, 0.4); return;
      case 'tiny': paint((dx, dy) => Math.hypot(dx, dy) < 0.8 ? 'p' : iris(dx, dy)); put(-2, -2.5, 'w'); put(1.8, 1.8, 'w'); return;
      case 'galaxy': paint((dx, dy, x, y) => { const h = (x * 73 + y * 151 + side * 29) % 17; if (h === 0) return 'FFFFFF'; if (h === 5) return 'BFD8FF'; return dy < -1 ? '1B1F4B' : dy < 1.5 ? '33307A' : '5A3C9A'; }); put(-2, -2.5, 'w'); return;
      case 'light': paint((dx, dy) => slit(dx, dy) ? (Math.abs(dx) < 1.2 ? 'FFFFFF' : 'FFF3A0') : iris(dx, dy)); ringGlow('FFF6C9', 0.6, 1.4); return;
      case 'teary': paint((dx, dy) => dy > R * 0.45 ? 'BFE6F7' : slit(dx, dy) ? 'p' : iris(dx, dy)); [[-2, -3], [-1, -3], [-2, -2], [1.6, -1]].forEach(([a, b]) => put(a + 0.5, b + 0.5, 'w'));
        { const tx = Math.floor(cx + side * 2.5), ty = Math.floor(cy + R + 1); [[0, 0, 'B'], [-1, 1, 'B'], [0, 1, 'B'], [1, 1, 'b'], [-1, 2, 'B'], [0, 2, 'B'], [1, 2, 'b'], [0, 3, 'b']].forEach(([a, b, c]) => { if (g[ty + b]) g[ty + b][tx + a] = c; }); } return;
    }
  };
}
const EYEDEF = [
  ['normal', 'Aujourd’hui', 'Ses yeux de tous les jours, pour comparer.'],
  ['sparkle', 'Pétillants', 'Ses yeux avec une grosse étincelle en croix : « oh ! ».'],
  ['star', 'Étoiles', 'Une étoile à la place de la pupille, comme dans les mangas.'],
  ['gold', 'Dorés lumineux', 'L’œil devient doré et brille un peu autour.'],
  ['light', 'Pupille de lumière', 'Sa fente reste, mais elle devient une petite lumière.'],
  ['tiny', 'Pupille minuscule', 'Le choc de la révélation : la pupille devient un point.'],
  ['serene', 'Fermés, sereins', 'Les yeux fermés, apaisée, une petite lueur autour.'],
  ['teary', 'Émue aux larmes', 'Les yeux qui brillent et une larme : « c’est trop beau ».'],
  ['galaxy', 'Cosmiques', 'Tout l’univers dans ses yeux : bleu nuit et petites étoiles.'],
  ['spiral', 'Spirales', 'La vraie transe, version rigolote : hypnotisée.'],
];

// ---------- mouths (big ones), extra mouths drawn on top of the frame
function bigO(f) { for (let y = -4; y <= 4; y++) for (let x = -4; x <= 4; x++) { const d = Math.hypot(x + 0.5, y + 0.5); if (d > 3.9) continue; set(f, 20 + x, 25 + y, d > 3 ? '422B40' : y >= 1 ? 'EC7C86' : '5A2438'); } }
function tongueOut(f) { const L = blank(40, 40); for (let y = 0; y < 6; y++) for (let x = -2; x <= 1; x++) { if (y === 5 && (x === -2 || x === 1)) continue; set(L, 20 + x, 27 + y, TONGUE); } const O = outline(L, TONGUE_D); set(O, 19, 28, TONGUE_H); set(O, 19, 29, TONGUE_H); stamp(f, O, 0, 0); }
const MOUTHDEF = [
  ['grin', 'Grand sourire', 'La bouche ouverte en grand sourire, contente.'],
  ['gape2', 'Grande ouverte', '« Ooooh ! » : bouche bien ouverte, on voit sa langue.'],
  ['gape3', 'Très grande', '« AAAH ! » : encore plus grande.'],
  ['bigO', 'Ronde', 'Un grand O d’émerveillement.'],
  ['tongue', 'Langue tirée', 'Grande ouverte, la langue qui dépasse (prête à partir vers ta souris).'],
  ['open', 'Prête à tirer', 'La bouche qu’elle a déjà quand elle lance sa langue.'],
];

// ---------- the figure: her body (her own little arms, or new arms that match her) on a 64 x 60 canvas
const FW = 64, FH = 60, FOX = 12, FOY = 10;
const fx = v => v + FOX, fy = v => v + FOY;
const HANDS = ['..oo..', '.ohgo.', '.ohgo.', 'ohhggo', 'ohhggo', 'ohhggo', 'ohhggo', '.ohgo.', '..oo..'];
function armLayer(pts, r = 1.4, handAt, handR = 2.2) { const L = blank(FW, FH); for (let i = 0; i < pts.length - 1; i++) line(L, fx(pts[i][0]), fy(pts[i][1]), fx(pts[i + 1][0]), fy(pts[i + 1][1]), SK.g, r); if (handAt) disc(L, fx(handAt[0]), fy(handAt[1]), handR, SK.g); return L; }
function merge(a, b) { b.forEach((r, y) => r.forEach((v, x) => { if (v) a[y][x] = v; })); return a; }
function arms(kind) {   // returns [behind, in front]
  const back = blank(FW, FH), front = blank(FW, FH);
  for (const s of [-1, 1]) {
    if (kind === 'pray') merge(front, armLayer([[20 + s * 14, 31], [20 + s * 10, 35], [20 + s * 4, 33]], 1.3));
    if (kind === 'prayHigh') merge(front, armLayer([[20 + s * 14, 34], [20 + s * 8, 33], [20 + s * 3, 29]], 1.3));
    if (kind === 'raised') merge(back, armLayer([[20 + s * 12, 25], [20 + s * 18, 15], [20 + s * 21, 7]], 1.8, [20 + s * 21, 6], 2.6));
    if (kind === 'cheeks') merge(front, armLayer([[20 + s * 15, 31], [20 + s * 16, 25], [20 + s * 13, 19]], 1.3, [20 + s * 12, 18], 2.4));
    if (kind === 'open') merge(back, armLayer([[20 + s * 13, 28], [20 + s * 19, 23], [20 + s * 23, 19]], 1.8, [20 + s * 24, 18], 2.6));
  }
  if (kind === 'eureka') {
    merge(back, armLayer([[32, 25], [37, 17], [39, 11]], 1.8, [39, 10], 2.5));
    const L = blank(FW, FH); rect(L, fx(38), fy(2), 2, 7, SK.g); merge(back, L);
    merge(front, armLayer([[20 - 14, 30], [20 - 10, 34], [20 - 5, 33]], 1.3, [20 - 4, 33], 2.2));
  }
  const fin = L => outline(shadeL(L));
  const F = fin(front);
  if (kind === 'pray') stampHands(F, 20, 25);
  if (kind === 'prayHigh') stampHands(F, 20, 23);
  return [fin(back), F];
}
function shadeL(L) { const o = L.map(r => r.slice()); for (let y = 0; y < L.length; y++) for (let x = 0; x < L[0].length; x++) if (L[y][x] === SK.g) { if (!get(L, x, y - 1)) o[y][x] = SK.h; else if (!get(L, x, y + 1)) o[y][x] = SK.d; } return o; }
function stampHands(g, cx, top) { const pal = { o: '0E0D15', h: SK.h, g: SK.g, d: SK.d }; stamp(g, HANDS.map(r => [...r].map(c => pal[c] || '')), fx(cx) - 3, fy(top)); }
const ARMDEF = [
  ['none', 'Ses petits bras', 'On ne touche à rien : ses petites mains sur le ventre.'],
  ['pray', 'Mains jointes', 'Les mains jointes devant son ventre, comme pour prier.'],
  ['prayHigh', 'Mains jointes hautes', 'Les mains jointes plus haut, juste sous la bouche.'],
  ['raised', 'Bras au ciel', 'Les deux bras levés, courts et ronds comme son corps.'],
  ['eureka', 'Eurêka !', 'Un doigt levé au ciel : « j’ai compris ! » (comme quand elle te montre du doigt).'],
  ['cheeks', 'Mains sur les joues', 'Émerveillée, les mains sur les joues.'],
  ['open', 'Bras ouverts', 'Les bras ouverts sur les côtés, pour accueillir la lumière.'],
];

// a figure: eyes + mouth + arms (+ extras drawn around it)
function figure(o) {
  const custom = o.arms && o.arms !== 'none';
  const mouth = o.mouth === 'bigO' ? 'o' : o.mouth === 'tongue' ? 'gape2' : (o.mouth || 'gape2');
  BOX.eye = eyeStyle(o.eyes || 'normal'); const f = (custom ? A2 : A).frame({ mouth, blush: o.blush === undefined ? 'K' : o.blush }); BOX.eye = null;
  if (o.mouth === 'bigO') bigO(f); if (o.mouth === 'tongue') tongueOut(f);
  const g = blank(FW, FH);
  if (custom) { const [b, fr] = arms(o.arms); stamp(g, b, 0, 0); stamp(g, f, FOX, FOY); stamp(g, fr, 0, 0); } else stamp(g, f, FOX, FOY);
  return g;
}

// ---------- extras around her
function goldOutline(scene, fg, ox, oy) { const H = scene.length, W = scene[0].length, m = (x, y) => { const X = x - ox, Y = y - oy; return fg[Y] && X >= 0 && X < fg[0].length && !!fg[Y][X]; };
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { if (m(x, y)) continue; let d = 9; for (let b = -3; b <= 3; b++) for (let a = -3; a <= 3; a++) if (m(x + a, y + b)) d = Math.min(d, Math.max(Math.abs(a), Math.abs(b))); if (d <= 1) set(scene, x, y, 'FFFBE6'); else if (d === 2) set(scene, x, y, 'FFE27A'); else if (d === 3 && (x + y) % 2) set(scene, x, y, 'F2B53A'); } }
function halo(g, cx, y) { for (let a = 0; a < 360; a++) { const t = a * Math.PI / 180, x = cx + Math.cos(t) * 9, yy = y + Math.sin(t) * 2.4; set(g, x, yy, Math.sin(t) < 0 ? 'FFE98A' : 'F2C94C'); set(g, x, yy + 1, 'C9952B'); } }
function bulb(g, x, y, t = 0) { const B = ['..ooo..', '.oyyyo.', 'oyywyyo', 'oyyyyyo', 'oyyyyyo', '.oyyyo.', '..oko..', '..oko..', '...o...']; const pal = { o: '0E0D15', y: 'FFE45C', w: 'FFFFFF', k: '8A8798' }; stamp(g, B.map(r => [...r].map(c => pal[c] || '')), x - 3, y); [[-6, 1], [6, 1], [-5, -3], [5, -3], [0, -5]].forEach(([a, b], i) => { if ((i + t) % 3) set(g, x + a, y + 3 + b, 'FFE45C'); }); }
function beam(g, cx, bottom, w) { for (let y = 0; y < bottom; y++) for (let x = -w; x <= w; x++) { const e = Math.abs(x) >= w - 2; if (e && (x + y) % 2) continue; set(g, cx + x, y, mix(get(g, cx + x, y) || '1E1B3A', 'FFF6C9', e ? 0.35 : 0.6)); } }
function shadow(g, cx, cy, rx, ry) { for (let y = -ry; y <= ry; y++) for (let x = -rx; x <= rx; x++) if ((x / rx) ** 2 + (y / ry) ** 2 <= 1) { const v = get(g, cx + x, cy + y); if (v) set(g, cx + x, cy + y, dim(v, 0.72)); } }
function orbitStars(g, cx, cy, t = 0) { for (let i = 0; i < 3; i++) { const a = t * 0.5 + i * 2.1; star(g, Math.round(cx + Math.cos(a) * 14), Math.round(cy + Math.sin(a) * 4), Math.sin(a) > 0 ? 2 : 1, 'FFE27A'); } }

// ---------- the validated background: golden rays turning, little stars twinkling
const RAYS = 18, PERIOD = 2 * (2 * Math.PI / RAYS);   // the pattern repeats every two rays
const TW = [[-30, -26, 0], [28, -30, 4], [-36, 6, 8], [34, 10, 2], [-20, 30, 6], [22, 28, 10], [0, -38, 3], [-8, 36, 9]];
const TWSIZE = [0, 1, 2, 3, 2, 1, 0, -1, -1, -1, -1, -1];
function background(g, cx, cy, t = 0, R = 40) {
  glow(g, cx, cy, Math.round(R * 0.55), 'FFF6C9', 0.55);
  sunburst(g, cx, cy, R, RAYS, 'FFF3B0', 'E9A93A', t / 12 * PERIOD);
  glow(g, cx, cy, Math.round(R * 0.32), 'FFFBE6', 0.7);
}
function twinkles(g, cx, cy, t = 0, k = 1) { TW.forEach(([x, y, ph]) => { const s = TWSIZE[(t + ph) % 12]; if (s < 0) return; const X = cx + Math.round(x * k), Y = cy + Math.round(y * k); if (s === 0) set(g, X, Y, 'FFF3B0'); else star(g, X, Y, s, 'FFE27A'); }); }
// one picture: background + figure + extras
function scene(o, t = 0) {
  const W = 84, H = 80, g = nightBg(W, H), cx = 42, cy = 42, ox = cx - FW / 2, oy = cy - FH / 2 - 2, bob = o.float ? (t % 4 < 2 ? 0 : -1) : 0;
  if (o.beam) beam(g, cx, cy + 6, 12);
  if (o.circle) { glow(g, cx, cy - 8, 26, '3B2D6E', 0.7); }
  background(g, cx, cy - 2, t, o.circle ? 34 : 40);
  if (o.circle) { ringLine(g, cx, cy - 8, 24, 'F6D55C', 2); ringLine(g, cx, cy - 8, 26, 'C9952B', 1); for (let i = 0; i < 12; i++) { const a = i / 12 * 2 * Math.PI + t * 0.13; disc(g, Math.round(cx + Math.cos(a) * 30), Math.round(cy - 8 + Math.sin(a) * 30), i % 3 ? 0 : 1, 'FFE27A'); } }
  twinkles(g, cx, cy - 2, t);
  const fg = figure(o);
  if (o.float) shadow(g, cx, oy + FOY + 40, 13, 2);
  if (o.outline) goldOutline(g, fg, ox, oy + bob);
  stamp(g, fg, ox, oy + bob);
  if (o.halo) halo(g, cx, oy + bob + FOY + 2);
  if (o.bulb) bulb(g, cx - 16, oy + bob + FOY - 6, t);
  if (o.orbit) orbitStars(g, cx, oy + bob + FOY + 3, t);
  return g;
}
const frames = (o, n = 12) => Array.from({ length: n }, (_, t) => scene(o, t));

// ------------------------------------------------ the page
const out = process.argv[2] || path.join(__dirname, '..', 'proposals'); fs.mkdirSync(out, { recursive: true });
let IMGN = 0; const img = (g, s = 3) => { const b = A.png(g, s); if (process.env.DUMP) fs.writeFileSync(path.join(process.env.DUMP, 'h' + String(IMGN++).padStart(2, '0') + '.png'), b); return 'data:image/png;base64,' + b.toString('base64'); };
const fig = (g, l, s = 3) => `<figure><img src="${img(g, s)}"><figcaption>${l}</figcaption></figure>`;
let ANIMN = 0, KEYS = '';
const anim = (fr, l, s = 3, dur = 1.6) => { const W = fr[0][0].length, H = fr[0].length, g = blank(W * fr.length, H); fr.forEach((f, i) => stamp(g, f, i * W, 0)); const w = W * s, h = H * s, id = 'a' + (ANIMN++);
  KEYS += `@keyframes ${id}{from{background-position:0 0}to{background-position:-${w * fr.length}px 0}}`;
  return `<figure><div class="anim" style="width:${w}px;height:${h}px;background-image:url(${img(g, s)});background-size:${w * fr.length}px ${h}px;animation:${id} ${dur}s steps(${fr.length}) infinite"></div><figcaption>${l}</figcaption></figure>`; };
const sec = (title, desc, body) => `<section><h2>${title}</h2>${desc ? `<p>${desc}</p>` : ''}<div class="grid">${body}</div></section>`;
const COMBOS = [
  ['Eurêka', { eyes: 'star', mouth: 'grin', arms: 'eureka', bulb: true }, 'Yeux étoiles, grand sourire, un doigt levé et une ampoule qui s’allume : « j’ai trouvé ! »'],
  ['Illuminée', { eyes: 'gold', mouth: 'gape2', outline: true, halo: true }, 'Yeux dorés, bouche grande ouverte, contour de lumière et auréole.'],
  ['Zen', { eyes: 'serene', mouth: 'grin', arms: 'pray', circle: true, float: true }, 'Yeux fermés, sourire, mains jointes, cercle doré derrière elle (la divinité, sans les jambes).'],
  ['Extase', { eyes: 'sparkle', mouth: 'gape3', arms: 'raised', orbit: true }, 'Yeux pétillants, très grande bouche, bras au ciel, étoiles qui tournent autour de sa tête.'],
  ['Cosmique', { eyes: 'galaxy', mouth: 'bigO', arms: 'prayHigh', beam: true }, 'Yeux pleins d’étoiles, bouche en O, mains jointes hautes, dans un rayon de lumière.'],
  ['Émue', { eyes: 'teary', mouth: 'tongue', arms: 'cheeks', float: true }, 'Émue aux larmes, mains sur les joues, la langue qui dépasse.'],
  ['Hypnose', { eyes: 'spiral', mouth: 'gape2', arms: 'open' }, 'Yeux en spirale, bouche ouverte, bras ouverts : la transe rigolote.'],
];
const html = `<!doctype html><html lang="fr"><head><meta charset="utf-8"><title>Pistache : son look en transe</title>
<style>body{margin:0;background:#f4f1ea;color:#2b2a33;font:15px/1.5 system-ui,sans-serif;padding:28px;max-width:1240px}h1{font-size:22px;margin:0 0 6px}h2{font-size:18px;margin:34px 0 4px}p{color:#55525e;margin:4px 0 12px}.grid{display:flex;flex-wrap:wrap;gap:18px;align-items:flex-end}figure{margin:0;text-align:center;max-width:100%}img,.anim{image-rendering:pixelated;border-radius:10px;max-width:100%;display:inline-block}figcaption{font-size:13px;color:#55525e;max-width:260px;margin:6px auto 0}.note{background:#fff;border:1px solid #e3dccb;border-radius:12px;padding:12px 16px;margin-top:14px;max-width:1100px}%KEYS%</style></head><body>
<h1>Planche 12 : son look quand elle arrive en transe</h1>
<p>Validé (planche 11) : elle se téléporte au centre dans un flash, sa langue suit ta souris, et derrière elle les rayons dorés en étoile. Ici, les rayons <b>tournent</b> et des petites étoiles <b>scintillent</b>. Fini les grands yeux blancs : on garde son style, et je te propose plein de façons de la rendre « illuminée ». Rien n’est encore construit.</p>
${sec('1 · Le fond, en mouvement', 'Les rayons tournent doucement, les étoiles s’allument et s’éteignent chacune à son tour. Ici avec son visage d’aujourd’hui et une grande bouche.', [anim(frames({ eyes: 'normal', mouth: 'gape2' }), 'Les rayons qui tournent et les étoiles qui brillent.', 4), anim(frames({ eyes: 'sparkle', mouth: 'grin', float: true }), 'Pareil, elle flotte un peu (une petite ombre sous elle).', 4)].join(''))}
${sec('2 · Ses yeux', 'Toujours ses yeux de grenouille, juste « allumés » autrement. Même bouche partout (grande ouverte) pour bien comparer.', EYEDEF.map(([k, n, d]) => fig(scene({ eyes: k, mouth: 'gape2' }), `<b>${n}</b><br>${d}`, 3)).join(''))}
${sec('3 · Sa grande bouche', 'Avec les yeux « pétillants » pour l’exemple.', MOUTHDEF.map(([k, n, d]) => fig(scene({ eyes: 'sparkle', mouth: k }), `<b>${n}</b><br>${d}`, 3)).join(''))}
${sec('4 · Ses bras, dans son style', 'Des bras courts et ronds, de la même couleur et avec le même contour que son corps, qui partent de ses côtés. Pas de jambes : elle garde sa forme de toujours.', ARMDEF.map(([k, n, d]) => fig(scene({ eyes: 'sparkle', mouth: k === 'pray' || k === 'prayHigh' ? 'grin' : 'gape2', arms: k }), `<b>${n}</b><br>${d}`, 3)).join(''))}
${sec('5 · En prière, comme une divinité', 'Les mains jointes, avec différents yeux et petits plus. Pas de jambes pliées.', [
  fig(scene({ eyes: 'serene', mouth: 'grin', arms: 'pray', circle: true }), '<b>Sereine</b><br>Yeux fermés, cercle doré derrière elle.', 3),
  fig(scene({ eyes: 'star', mouth: 'gape2', arms: 'pray', halo: true }), '<b>Étoilée</b><br>Yeux étoiles, bouche ouverte, auréole.', 3),
  fig(scene({ eyes: 'gold', mouth: 'grin', arms: 'pray', outline: true }), '<b>Dorée</b><br>Yeux dorés, contour de lumière.', 3),
  fig(scene({ eyes: 'light', mouth: 'bigO', arms: 'prayHigh', circle: true }), '<b>Recueillie</b><br>Pupilles de lumière, bouche en O, mains hautes.', 3),
  fig(scene({ eyes: 'galaxy', mouth: 'grin', arms: 'prayHigh', halo: true, float: true }), '<b>Cosmique</b><br>Yeux pleins d’étoiles, auréole, elle flotte.', 3)].join(''))}
${sec('6 · Des petits plus', 'À ajouter (ou pas) autour d’elle.', [
  fig(scene({ eyes: 'gold', mouth: 'gape2', outline: true }), '<b>Contour de lumière</b>', 3),
  fig(scene({ eyes: 'serene', mouth: 'grin', halo: true }), '<b>Auréole</b>', 3),
  fig(scene({ eyes: 'serene', mouth: 'grin', circle: true }), '<b>Cercle doré</b>', 3),
  fig(scene({ eyes: 'light', mouth: 'gape2', beam: true }), '<b>Rayon du ciel</b>', 3),
  fig(scene({ eyes: 'star', mouth: 'grin', bulb: true }), '<b>Ampoule allumée</b>', 3),
  fig(scene({ eyes: 'sparkle', mouth: 'gape2', orbit: true }), '<b>Étoiles qui tournent</b>', 3),
  fig(scene({ eyes: 'sparkle', mouth: 'grin', float: true }), '<b>Elle flotte</b> (petite ombre)', 3)].join(''))}
${sec('7 · Des propositions complètes, en mouvement', 'Un mélange de tout ça, avec les rayons qui tournent.', COMBOS.map(([n, o, d]) => anim(frames(o), `<b>${n}</b><br>${d}`, 3)).join('') + `<div class="note"><b>Questions pour toi :</b> ① Quels yeux (tu peux en garder plusieurs, elle pourrait changer à chaque fois) ? ② Quelle bouche ? ③ Bras ou pas, et lesquels ? ④ Un des mélanges du 7 te plaît tel quel, ou on en compose un ensemble ?</div>`)}
</body></html>`;
fs.writeFileSync(path.join(out, 'propositions12.html'), html.replace('%KEYS%', KEYS));
console.log('ok', (html.length / 1024).toFixed(0) + ' KB');
