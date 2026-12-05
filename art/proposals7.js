// Seventh proposals board: the "work tools" (left click menu, screenshot, colour picker with her tongue, text from the screen).
// Usage: node proposals7.js <outDir>   → propositions7.html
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
const MAP = { 'Ô': 'O', 'Û': 'U', 'Â': 'A', '×': 'X', 'Î': 'I' };
const blank = (w, h, c = '') => Array.from({ length: h }, () => Array(w).fill(c));
function set(g, x, y, c) { if (!c) return; x = Math.round(x); y = Math.round(y); if (g[y] && x >= 0 && x < g[0].length) g[y][x] = c; }
function stamp(dst, src, x0, y0, clip) { src.forEach((r, y) => r.forEach((v, x) => { if (!v) return; if (clip && !clip(x0 + x, y0 + y)) return; set(dst, x0 + x, y0 + y, v); })); }
function text(g, s, x, y, c) { for (const ch0 of s.toUpperCase()) { const ch = MAP[ch0] || ch0; const gl = FONT[ch] || FONT[' ']; gl.forEach((r, dy) => [...r].forEach((k, dx) => { if (k === '#') set(g, x + dx, y + dy, c); })); x += 6; } }
const tw = s => s.length * 6 - 1;
function rect(g, x, y, w, h, c) { for (let yy = y; yy < y + h; yy++) for (let xx = x; xx < x + w; xx++) set(g, xx, yy, c); }
function box(g, x, y, w, h, fill, line, r = 2) { for (let yy = y; yy < y + h; yy++) for (let xx = x; xx < x + w; xx++) { const cx = xx < x + r ? x + r : xx >= x + w - r ? x + w - r - 1 : xx, cy = yy < y + r ? y + r : yy >= y + h - r ? y + h - r - 1 : yy; const d = Math.hypot(xx - cx, yy - cy); if (d > r + 0.3) continue; set(g, xx, yy, (xx === x || yy === y || xx === x + w - 1 || yy === y + h - 1 || (r > 0 && d > r - 0.7)) ? line : fill); } }
function disc(g, cx, cy, r, fill, line) { for (let y = -r - 1; y <= r + 1; y++) for (let x = -r - 1; x <= r + 1; x++) { const d = Math.hypot(x + 0.5, y + 0.5); if (d > r) continue; set(g, cx + x, cy + y, line && d > r - 1.2 ? line : fill); } }
const ov = k => grid(EXTRA_OVER[k].rows, EXTRA_OVER[k].pal);
const hex = v => [parseInt(v.slice(0, 2), 16), parseInt(v.slice(2, 4), 16), parseInt(v.slice(4, 6), 16)];
const toHex = (r, g, b) => [r, g, b].map(v => Math.max(0, Math.min(255, Math.round(v))).toString(16).padStart(2, '0')).join('').toUpperCase();
const dim = (v, k) => { const [r, g, b] = hex(v); return toHex(r * k, g * k, b * k); };
const mix = (a, b, t) => { const A1 = hex(a), B1 = hex(b); return toHex(A1[0] + (B1[0] - A1[0]) * t, A1[1] + (B1[1] - A1[1]) * t, A1[2] + (B1[2] - A1[2]) * t); };
const frog = (lid, mouth) => A.frame({ lid, mouth, blush: 'K' });

// ------------------------------------------------ a fake desktop to draw on
function desktop(W, H) {
  const g = blank(W, H);
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) g[y][x] = mix('2B5876', '4E4376', (x + y) / (W + H));
  // a window with text and a picture
  box(g, 14, 10, 96, 66, 'F4F1EA', '1E1D26', 1); rect(g, 15, 11, 94, 8, '3B3A48'); [0, 1, 2].forEach(i => disc(g, 19 + i * 6, 14, 1, ['E0574A', 'F0C43C', '7BC043'][i]));
  for (let i = 0; i < 6; i++) rect(g, 20, 24 + i * 6, [60, 52, 66, 40, 58, 30][i], 2, '8A8798');
  rect(g, 72, 24, 32, 24, '6EC1F0'); disc(g, 96, 30, 3, 'F0C43C'); for (let x = 72; x < 104; x++) for (let y = 40; y < 48; y++) if (y > 40 + Math.abs((x - 86) / 2.2)) set(g, x, y, '4E9A3C');
  rect(g, 20, 60, 22, 9, 'E0574A'); rect(g, 46, 60, 22, 9, '9B6BD6');
  // another window behind
  box(g, 118, 24, 60, 40, 'DCD6C6', '1E1D26', 1); rect(g, 119, 25, 58, 7, '5B5A6B');
  for (let i = 0; i < 4; i++) rect(g, 124, 37 + i * 6, [44, 36, 48, 28][i], 2, '9A97A8');
  rect(g, 0, H - 9, W, 9, '1C1B24'); for (let i = 0; i < 6; i++) box(g, W / 2 - 30 + i * 11, H - 8, 8, 7, ['7BC043', '6EC1F0', 'F0C43C', 'E0574A', '9B6BD6', 'F4F1EA'][i], '0E0D15', 1);
  return g;
}

// ------------------------------------------------ small new icons
const ICONS = {
  camera: { pal: { o: '0E0D15', b: '3B3A48', g: '6D6C7E', l: '6EC1F0', w: 'FFFFFF', f: 'F0C43C' }, rows: ['...oooo.....', 'oooffffooooo', 'obbbbbbbbbbo', 'obgggooogggo', 'obggolwlogbo', 'obggollloggo', 'obggolllogbo', 'obgggooogggo', 'obbbbbbbbbbo', 'oooooooooooo'] },
  pipette: { pal: { o: '0E0D15', g: 'BFE6F7', r: 'E8707A', w: 'FFFFFF' }, rows: ['.......ooo', '......orro', '.....orrro', '....ooroo.', '...owgo...', '..owgo....', '.owgo.....', 'owgo......', 'ooo.......'] },
  textT: { pal: { o: '0E0D15', t: '2F6B3A', w: 'FFFFFF' }, rows: ['oooooooooo', 'otttttttto', 'oto.tt.oto', 'o..otto..o', '...otto...', '...otto...', '...otto...', '..otttto..', '..oooooo..'] },
  keys: { pal: { o: '0E0D15', w: 'FFFDF4', g: 'C9BC8E' }, rows: ['ooooo.ooooo', 'owwwo.owwwo', 'owgwo.owgwo', 'owwwo.owwwo', 'ooooo.ooooo', '...........', 'ooooooooooo', 'owwwwwwwwwo', 'ooooooooooo'] },
};
const icon = k => ICONS[k] ? grid(ICONS[k].rows, ICONS[k].pal) : ov(k);

// ------------------------------------------------ 1. the left-click menu
function menuPanel() {
  const W = 170, H = 118, g = desktop(W, H);
  const fx = 65, fy = H - 9 - 38;
  stamp(g, frog('sparkle', 'grin'), fx, fy);
  const btns = [['btn_claude', 'CLAUDE'], ['camera', 'CAPTURE'], ['textT', 'TEXTE'], ['pipette', 'PIPETTE'], ['m_palette', 'COULEURS'], ['keys', 'RACCOURCIS']];
  const cx = fx + 20, cy = fy + 14, R = 54;
  btns.forEach(([ic, name], i) => {
    const a = Math.PI * (1.08 + 0.84 * i / (btns.length - 1));
    const bx = Math.round(cx + Math.cos(a) * R), by = Math.round(cy + Math.sin(a) * R * 0.92);
    disc(g, bx + 1, by + 2, 9, '00000055'.slice(0, 6) === '000000' ? '1C1B24' : '1C1B24');
    disc(g, bx, by, 9, i === 1 ? 'CEECB0' : 'FFFFFF', i === 1 ? '4E9A3C' : '7E7C70');
    const im = icon(ic); stamp(g, im, bx - Math.floor(im[0].length / 2), by - Math.floor(im.length / 2));
    if (i === 1) { box(g, bx - tw(name) / 2 - 3, by - 23, tw(name) + 6, 11, 'FFFDF4', '7BC043', 2); text(g, name, bx - tw(name) / 2, by - 21, '2F6B3A'); }
  });
  return g;
}

// ------------------------------------------------ 2-4. the screenshot selection
const SEL = { x: 30, y: 20, w: 92, h: 52 };
function dimOutside(g, s) { for (let y = 0; y < g.length; y++) for (let x = 0; x < g[0].length; x++) if (!(x >= s.x && x < s.x + s.w && y >= s.y && y < s.y + s.h) && g[y][x]) g[y][x] = dim(g[y][x], 0.45); }
function eyesOnly() { const f = frog('wide', 'smile'); return f.slice(6, 15).map(r => r.slice(4, 36)); }   // her two eyes (top of her head)
function shotA() {   // A: thick green frame, chunky corners, size tag, her eyes peeking over the top edge
  const g = desktop(170, 100), s = SEL; dimOutside(g, s);
  for (let x = s.x - 2; x < s.x + s.w + 2; x++) { set(g, x, s.y - 1, '7BC043'); set(g, x, s.y - 2, '2F6B3A'); set(g, x, s.y + s.h, '7BC043'); set(g, x, s.y + s.h + 1, '2F6B3A'); }
  for (let y = s.y - 2; y < s.y + s.h + 2; y++) { set(g, s.x - 1, y, '7BC043'); set(g, s.x - 2, y, '2F6B3A'); set(g, s.x + s.w, y, '7BC043'); set(g, s.x + s.w + 1, y, '2F6B3A'); }
  for (const [cx, cy, dx, dy] of [[s.x - 3, s.y - 3, 1, 1], [s.x + s.w + 2, s.y - 3, -1, 1], [s.x - 3, s.y + s.h + 2, 1, -1], [s.x + s.w + 2, s.y + s.h + 2, -1, -1]])
    for (let i = 0; i < 7; i++) for (let t = 0; t < 2; t++) { set(g, cx + dx * i, cy + dy * t, 'FFFFFF'); set(g, cx + dx * t, cy + dy * i, 'FFFFFF'); }
  const e = eyesOnly(); stamp(g, e, s.x + s.w / 2 - 16, s.y - 2 - e.length + 1, (x, y) => y < s.y - 2);
  const lab = '640 X 360'; box(g, s.x + s.w - tw(lab) - 7, s.y + s.h + 4, tw(lab) + 8, 11, '7BC043', '2F6B3A', 2); text(g, lab, s.x + s.w - tw(lab) - 3, s.y + s.h + 6, 'FFFFFF');
  return g;
}
function shotB() {   // B: marching dashes, little square handles, size bubble at the cursor with her eyes on top
  const g = desktop(170, 100), s = SEL; dimOutside(g, s);
  const dash = (x, y, i) => set(g, x, y, Math.floor(i / 3) % 2 ? 'FFFFFF' : '4E9A3C');
  let i = 0; for (let x = s.x - 1; x <= s.x + s.w; x++) { dash(x, s.y - 1, i); dash(x, s.y + s.h, i); i++; }
  i = 0; for (let y = s.y - 1; y <= s.y + s.h; y++) { dash(s.x - 1, y, i); dash(s.x + s.w, y, i); i++; }
  for (const [hx, hy] of [[s.x, s.y], [s.x + s.w, s.y], [s.x, s.y + s.h], [s.x + s.w, s.y + s.h], [s.x + s.w / 2, s.y], [s.x + s.w / 2, s.y + s.h], [s.x, s.y + s.h / 2], [s.x + s.w, s.y + s.h / 2]]) box(g, hx - 2, hy - 2, 5, 5, 'FFFFFF', '2F6B3A', 0);
  const lab = '640 X 360', cx = s.x + s.w - tw(lab) - 14, cy = s.y + s.h + 2;
  const e = eyesOnly(); box(g, cx, cy + 6, tw(lab) + 8, 12, 'FFFDF4', '2F6B3A', 3); stamp(g, e, cx + (tw(lab) + 8) / 2 - 16, cy + 6 - e.length + 3, (x, y) => y < cy + 7);
  text(g, lab, cx + 4, cy + 9, '2F6B3A');
  // the mouse pointer
  const ptr = ['o.....', 'oo....', 'owo...', 'owwo..', 'owwwo.', 'owwwwo', 'owwooo', 'oo.o..'];
  ptr.forEach((r, y) => [...r].forEach((k, x) => { if (k !== '.') set(g, s.x + s.w + x, s.y + s.h + y, k === 'o' ? '0E0D15' : 'FFFFFF'); }));
  return g;
}
function shotC() {   // C: the selection framed like one of her windows: green title strip with her face and the size
  const g = desktop(170, 100), s = SEL; dimOutside(g, s);
  box(g, s.x - 3, s.y - 13, s.w + 6, s.h + 16, '', '2F6B3A', 3);
  for (let y = s.y - 12; y < s.y - 1; y++) for (let x = s.x - 2; x < s.x + s.w + 2; x++) set(g, x, y, '7BC043');
  for (let x = s.x - 2; x < s.x + s.w + 2; x++) { set(g, x, s.y - 1, '4E9A3C'); set(g, x, s.y + s.h, '7BC043'); set(g, x, s.y + s.h + 1, '7BC043'); }
  for (let y = s.y - 1; y < s.y + s.h + 2; y++) { set(g, s.x - 1, y, '7BC043'); set(g, s.x - 2, y, '7BC043'); set(g, s.x + s.w, y, '7BC043'); set(g, s.x + s.w + 1, y, '7BC043'); }
  const f = frog('happy', 'grin').slice(7, 18).map(r => r.slice(4, 36)); const small = f.filter((r, i) => i % 1 === 0);
  stamp(g, small.map(r => r.filter((v, i) => i % 2 === 0)).filter((r, i) => i % 2 === 0), s.x, s.y - 11);
  text(g, '640 X 360', s.x + 20, s.y - 10, 'FFFFFF');
  return g;
}

// ------------------------------------------------ 5. the frog with her camera
function withCamera(g, x, y, flash) {
  const cam = icon('camera'); const cx = x + 14, cy = y + 23;
  stamp(g, cam, cx, cy);
  // her little hands on the sides of the camera
  for (const [hx, hy] of [[cx - 2, cy + 4], [cx + 12, cy + 4]]) { box(g, hx, hy, 3, 4, '95D150', '2F6B3A', 1); }
  if (flash) {   // a big flash burst from the flash bulb
    const fx = cx + 6, fy = cy + 1;
    for (let a = 0; a < 16; a++) { const ang = a / 16 * Math.PI * 2, len = a % 2 ? 9 : 15; for (let r = 4; r < len; r++) set(g, fx + Math.cos(ang) * r, fy + Math.sin(ang) * r * 0.8, r < len - 3 ? 'FFFFFF' : 'FFF3A0'); }
    disc(g, fx, fy, 5, 'FFFFFF');
  }
}
function cameraStrip() {
  const W = 3 * 52, H = 54, g = blank(W, H);
  const steps = [['wide', 'smile', false, 'PRETE'], ['squint', 'smile', true, 'FLASH !'], ['happy', 'grin', false, 'CONTENTE']];
  steps.forEach(([lid, mouth, flash, lab], i) => {
    const x = i * 52 + 6, y = 2;
    stamp(g, frog(lid, mouth), x, y); withCamera(g, x, y, flash);
    if (i === 2) [[x + 2, y + 8], [x + 36, y + 6], [x + 38, y + 20]].forEach(([sx, sy]) => { set(g, sx, sy, 'F0C43C'); set(g, sx - 1, sy, 'F0C43C'); set(g, sx + 1, sy, 'F0C43C'); set(g, sx, sy - 1, 'F0C43C'); set(g, sx, sy + 1, 'F0C43C'); });
    text(g, lab, x + 20 - tw(lab) / 2, y + 43, '2F6B3A');
  });
  return g;
}

// ------------------------------------------------ 6. the preview bubble (bottom right)
function previewPanel() {
  const W = 170, H = 92, g = desktop(W, H);
  const bw = 112, bh = 56, bx = W - bw - 4, by = H - 9 - bh - 4;
  box(g, bx, by, bw, bh, 'FFFDF4', '2F6B3A', 4); rect(g, bx + 2, by + 2, bw - 4, 9, '7BC043');
  const cam = icon('camera'); stamp(g, cam, bx + 4, by + 1);
  text(g, 'CAPTURE !', bx + 19, by + 3, 'FFFFFF');
  // thumbnail of the shot
  const src = desktop(170, 100); const tx = bx + 5, ty = by + 14;
  for (let y = 0; y < 26; y++) for (let x = 0; x < 46; x++) set(g, tx + x, ty + y, src[SEL.y + Math.floor(y * SEL.h / 26)][SEL.x + Math.floor(x * SEL.w / 46)]);
  box(g, tx - 1, ty - 1, 48, 28, '', '2F6B3A', 0);
  text(g, '640X360', bx + 54, by + 15, '34332C'); text(g, 'COPIEE', bx + 54, by + 25, '4E9A3C'); text(g, 'CTRL+V', bx + 54, by + 34, '8A7E5A');
  text(g, 'CLIC : DOSSIER', bx + 6, by + 44, '8A7E5A');
  for (let i = 0; i < 4; i++) set(g, bx + bw - 10 + i, by + bh + i, '2F6B3A');   // little tail towards her
  return g;
}

// ------------------------------------------------ 7. the colour picker with her tongue
function pickerPanel(variant) {
  const W = 170, H = 110, g = desktop(W, H);
  const fx = 4, fy = H - 9 - 38; stamp(g, frog(variant === 'A' ? 'squint' : 'wide', 'smile'), fx, fy);
  const mx = fx + 20, my = fy + 22;                           // mouth
  const lx = 108, ly = 40, R = 21;                            // the lens, at the mouse
  // the tongue: a soft sagging curve, in front of everything
  const pts = []; for (let t = 0; t <= 1.0001; t += 0.004) { const sag = Math.sin(t * Math.PI) * 10; pts.push([mx + (lx - R * 0.7 - mx) * t, my + (ly + R * 0.5 - my) * t + sag]); }
  pts.forEach(([x, y]) => { set(g, x, y - 1, 'AE2B32'); set(g, x, y + 2, 'AE2B32'); }); pts.forEach(([x, y]) => { set(g, x, y, 'E8707A'); set(g, x, y + 1, 'D85A66'); });
  rect(g, mx - 2, my - 1, 5, 3, 'E8707A');
  // what is under the lens, zoomed: 9 x 9 real pixels, 4 screen dots each
  const src = desktop(W, H); const sx = 96, sy = 28; const picked = src[sy][sx];
  const ring = variant === 'A' ? 'E8707A' : picked;
  for (let y = -R; y <= R; y++) for (let x = -R; x <= R; x++) {
    const d = Math.hypot(x, y); if (d > R + 3) continue;
    if (d > R) { set(g, lx + x, ly + y, d > R + 2 ? '0E0D15' : ring); continue; }
    const px = sx + Math.floor((x + R) / 4) - 5, py = sy + Math.floor((y + R) / 4) - 5;
    const c = (src[py] && src[py][px]) || '000000'; const gridLine = (x + R) % 4 === 0 || (y + R) % 4 === 0;
    set(g, lx + x, ly + y, gridLine ? dim(c, 0.8) : c);
  }
  if (variant === 'B') for (let a = 0; a < 360; a += 2) { const r = R + 1; set(g, lx + Math.cos(a / 57.3) * r, ly + Math.sin(a / 57.3) * r, 'E8707A'); }
  box(g, lx - 2, ly - 2, 5, 5, '', 'FFFFFF', 0); box(g, lx - 3, ly - 3, 7, 7, '', '0E0D15', 0);   // the chosen pixel
  const lab = picked; box(g, lx - 25, ly + R + 6, 51, 12, 'FFFDF4', '2F6B3A', 2); box(g, lx - 22, ly + R + 8, 8, 8, picked, '0E0D15', 1); text(g, lab, lx - 11, ly + R + 9, '2F6B3A');
  return g;
}

// ------------------------------------------------ 8. she takes the colour for a few seconds
function tint(f, color, t) { const [r, gg, b] = hex(color); return f.map(row => row.map(v => { if (!v) return v; const [R, G, B] = hex(v); const greenish = G > R + 20 && G > B; if (!greenish) return v; const l = (R + G + B) / 3 / 170; return mix(v, toHex(r * l, gg * l, b * l), t); })); }
function tintStrip() {
  const W = 4 * 46, H = 50, g = blank(W, H); const c = '6EC1F0';
  [[0, 'AVANT'], [1, 'HOP !'], [1, '4 S'], [0.45, 'FONDU']].forEach(([t, lab], i) => { const x = i * 46 + 3; stamp(g, tint(frog(i === 1 ? 'sparkle' : 'happy', 'grin'), c, t), x, 2); text(g, lab, x + 20 - tw(lab) / 2, 42, '2F6B3A'); });
  return g;
}

// ------------------------------------------------ 9. her recent colours
function colorsWindow() {
  const W = 156, H = 84, g = blank(W, H);
  box(g, 0, 0, W, H, 'F7F1DC', '2F6B3A', 4); box(g, 2, 2, W - 4, 16, '7BC043', '7BC043', 3);
  stamp(g, frog('happy', 'grin').slice(7, 21).map(r => r.slice(4, 36)), 2, 3);
  text(g, 'COULEURS', 38, 7, 'FFFFFF');
  const cols = ['6EC1F0', 'E0574A', 'F0C43C', '9B6BD6', '4E9A3C', '2B5876', 'F4F1EA', '1C1B24'];
  cols.forEach((c, i) => { const x = 6 + (i % 2) * 76, y = 22 + Math.floor(i / 2) * 15; box(g, x, y, 12, 12, c, '0E0D15', 2); text(g, c, x + 16, y + 3, i === 0 ? '2F6B3A' : '6E6650'); });
  return g;
}

// ------------------------------------------------ 10. text from the screen (OCR)
function ocrPanel() {
  const W = 170, H = 100, g = desktop(W, H), s = { x: 18, y: 22, w: 66, h: 40 }; dimOutside(g, s);
  for (let x = s.x - 1; x <= s.x + s.w; x++) { set(g, x, s.y - 1, '7BC043'); set(g, x, s.y + s.h, '7BC043'); }
  for (let y = s.y - 1; y <= s.y + s.h; y++) { set(g, s.x - 1, y, '7BC043'); set(g, s.x + s.w, y, '7BC043'); }
  const t = icon('textT'); box(g, s.x + s.w - 6, s.y - 8, 14, 13, 'FFFDF4', '2F6B3A', 2); stamp(g, t, s.x + s.w - 4, s.y - 6);
  const bw = 92, bh = 30, bx = W - bw - 4, by = H - 9 - bh - 4;
  box(g, bx, by, bw, bh, 'FFFDF4', '2F6B3A', 4); stamp(g, t, bx + 4, by + 4);
  text(g, 'TEXTE COPIE', bx + 17, by + 5, '2F6B3A'); text(g, '6 LIGNES', bx + 6, by + 17, '8A7E5A');
  return g;
}

// ------------------------------------------------ the page
const out = process.argv[2] || path.join(__dirname, '..', 'proposals'); fs.mkdirSync(out, { recursive: true });
const img = (g, s = 3) => 'data:image/png;base64,' + A.png(g, s).toString('base64');
const sec = (title, desc, figs) => `<section><h2>${title}</h2><p>${desc}</p><div class="grid">${figs.map(([g, l, s]) => `<figure><img src="${img(g, s)}"><figcaption>${l}</figcaption></figure>`).join('')}</div></section>`;
const html = `<!doctype html><html lang="fr"><head><meta charset="utf-8"><title>Pistache : outils de travail</title>
<style>body{margin:0;background:#f4f1ea;color:#2b2a33;font:15px/1.5 system-ui,sans-serif;padding:28px;max-width:1180px}h1{font-size:22px;margin:0 0 6px}h2{font-size:17px;margin:30px 0 4px}p{color:#55525e;margin:4px 0 12px}.grid{display:flex;flex-wrap:wrap;gap:16px;align-items:flex-end}figure{margin:0;text-align:center}img{image-rendering:pixelated;border-radius:10px}figcaption{font-size:13px;color:#55525e;margin-top:4px}</style></head>
<body><h1>Outils de travail (propositions)</h1><p>Clic gauche sur elle = un menu d'outils (comme le clic droit), et des raccourcis clavier qui marchent partout. Dis-moi ce que tu gardes (A, B ou C pour la capture, A ou B pour la pipette).</p>
${sec('1 · Menu du clic gauche', 'Claude, Capture, Texte, Pipette, Couleurs (les dernières), Raccourcis (pour les changer). Même menu en arc que le clic droit.', [[menuPanel(), 'Menu outils']])}
${sec('2 · Capture d’une zone (Alt + Maj + S)', 'L’écran s’assombrit, tu traces la zone. Ses yeux apparaissent quand la zone est assez grande.', [[shotA(), 'A · Cadre vert, coins blancs, ses yeux qui dépassent'], [shotB(), 'B · Pointillés animés, poignées, bulle avec ses yeux'], [shotC(), 'C · Comme une de ses fenêtres (bandeau vert)']])}
${sec('3 · Pendant la capture', 'Elle sort son appareil photo, flash au moment où tu relâches, puis elle est contente.', [[cameraStrip(), 'Appareil photo → flash → contente', 4]])}
${sec('4 · La bulle d’aperçu (en bas à droite)', 'Aperçu, taille, « copiée » : Ctrl+V la colle n’importe où. Un clic ouvre le dossier (Images › Pistache).', [[previewPanel(), 'Bulle d’aperçu']])}
${sec('5 · Pipette (Alt + Maj + C)', 'Sa langue part jusqu’à la souris (un peu souple), au bout une grosse loupe au pixel près. Clic = la couleur est copiée (#HEX, ou RGB / HSL dans les réglages).', [[pickerPanel('A'), 'A · Bord de loupe rose (le bout de sa langue)'], [pickerPanel('B'), 'B · Bord de la couleur visée, liseré rose']])}
${sec('6 · Elle prend la couleur', 'Pendant 4 secondes elle devient de la couleur choisie, puis revient en fondu.', [[tintStrip(), 'Avant → la couleur → fondu', 4]])}
${sec('7 · Dernières couleurs', 'Dans le menu du clic gauche : les couleurs choisies, un clic pour recopier.', [[colorsWindow(), 'Fenêtre Couleurs', 4]])}
${sec('8 · Texte d’une zone (Alt + Maj + T)', 'Même sélection, mais on récupère le texte (lecture de texte intégrée à Windows, sans internet ni IA), copié pour Ctrl+V.', [[ocrPanel(), 'Texte copié']])}
</body></html>`;
fs.writeFileSync(path.join(out, 'propositions7.html'), html);
console.log('ok');
