// Visual proposals board for the Tamagotchi update (growth stages, skins, patterns, food, visitors,
// toys, bath, new expressions, radial menu, thought bubble). Usage: node proposals.js <outDir>
const fs = require('fs'), path = require('path');

// ---- load the generator core (palette, body, eyes, mouths, frame) with custom proportions ----
const SRC = fs.readFileSync(path.join(__dirname, 'gen3.js'), 'utf8');
let CORE = SRC.slice(0, SRC.indexOf('// small overlay sprites'));
CORE = CORE.replace(/(?:const|let) P=\{by:[^\n]*\n/, 'let P=__P;\n')
  .replace("    return null;};\n  const ins=", "    if(P.shape && P.shape(px,py)) return 'body';\n    return null;};\n  const ins=")
  .replace("  for(let y=0;y<H;y++)for(let x=0;x<W;x++){ // arms", "  if(!P.noArms) for(let y=0;y<H;y++)for(let x=0;x<W;x++){ // arms")
  .replace("  for(const s of [-1,1]){ const hx=", "  if(!P.noArms) for(const s of [-1,1]){ const hx=");
function art(P) { return new Function('__P', 'require', CORE + '\nreturn {frame, png, PAL, heat, rgb2hsl, hsl2rgb, mix, W, H, CX, OY};')(P, require); }

const OY = 4;
const ADULT = { by: 22 + OY, bw: 32, bh: 22, bn: 3.0, ex: 9, ey: 9 + OY, er: 6.5, eyeR: 4.6, belly: { y: 26 + OY, w: 14, h: 12 }, blush: { x: 11, y: 16 + OY, w: 3 }, mouthY: 17 + OY, mouthW: 16 };
const tail = (cx, cy, dir) => (px, py) => { for (let i = 0; i < 14; i++) { const t = i / 13, x = cx + dir * (t * 10), y = cy - t * 10 + Math.sin(t * Math.PI) * 2.5, r = 4.4 - t * 3.4; if (Math.hypot(px - x, py - y) <= r) return true; } return false; };
const STAGES = [
  { key: 'tetard', name: 'Têtard', P: { by: 24 + OY, bw: 27, bh: 24, bn: 2.0, ex: 7, ey: 12 + OY, er: 5.6, eyeR: 4.3, belly: { y: 27 + OY, w: 13, h: 11 }, blush: { x: 8, y: 18 + OY, w: 2 }, mouthY: 19 + OY, mouthW: 10, noArms: true, shape: tail(28, 33, 1) } },
  { key: 'pattes', name: 'Têtard à pattes', P: { by: 24 + OY, bw: 28, bh: 23, bn: 2.2, ex: 7, ey: 12 + OY, er: 5.8, eyeR: 4.4, belly: { y: 27 + OY, w: 13, h: 11 }, blush: { x: 9, y: 18 + OY, w: 2 }, mouthY: 19 + OY, mouthW: 11, noArms: true, legs: true, shape: tail(28, 33, 1) } },
  { key: 'bebe', name: 'Grenouillette', P: { by: 24 + OY, bw: 28, bh: 20, bn: 2.6, ex: 8, ey: 11 + OY, er: 6.4, eyeR: 5.0, belly: { y: 28 + OY, w: 12, h: 10 }, blush: { x: 9, y: 18 + OY, w: 2 }, mouthY: 19 + OY, mouthW: 11 } },
  { key: 'ado', name: 'Ado', P: { by: 23 + OY, bw: 30, bh: 21, bn: 2.8, ex: 9, ey: 10 + OY, er: 6.5, eyeR: 4.7, belly: { y: 27 + OY, w: 13, h: 11 }, blush: { x: 10, y: 17 + OY, w: 3 }, mouthY: 18 + OY, mouthW: 14 } },
  { key: 'adulte', name: 'Adulte', P: ADULT },
  { key: 'mure', name: 'Grenouille mûre', P: Object.assign({}, ADULT, { bw: 33, bh: 23, by: 22 + OY, belly: { y: 26 + OY, w: 16, h: 13 } }), glasses: true },
  { key: 'sage', name: 'Vieille sage', P: Object.assign({}, ADULT, { bw: 33, bh: 23, belly: { y: 26 + OY, w: 16, h: 13 } }), glasses: true, beard: true, brows: true },
];

// ---- helpers ----
const A0 = art(ADULT);
const { png } = A0;
const G = (rows, pal) => rows.map(r => [...r].map(c => c === '.' ? '' : (c === 'o' ? '0E0D15' : (pal[c] || (() => { throw new Error('pal ' + c + ' in ' + r); })()))));
const blank = (w, h) => Array.from({ length: h }, () => Array(w).fill(''));
function stamp(dst, src, x0, y0) { src.forEach((r, y) => r.forEach((v, x) => { if (v && dst[y0 + y] && x0 + x >= 0 && x0 + x < dst[0].length) dst[y0 + y][x0 + x] = v; })); return dst; }
const clone = g => g.map(r => r.slice());
function row(grids, gap = 3) { const h = Math.max(...grids.map(g => g.length)); const w = grids.reduce((s, g) => s + g[0].length + gap, -gap); const out = blank(w, h); let x = 0; for (const g of grids) { stamp(out, g, x, h - g.length); x += g[0].length + gap; } return out; }
const GREENS_ADULT = ['2F6B3A', '4E9A3C', '7BC043', '95D150', 'CDEB7A'];   // D d g h y
function recolor(g, toPal) { const m = {}; GREENS_ADULT.forEach((c, i) => m[c] = toPal[i]); return g.map(r => r.map(v => m[v] || v)); }
function hueSkin(hue, satMul = 1, lightAdd = 0) { return GREENS_ADULT.map(c => { const [h, s, l] = A0.rgb2hsl(c); return A0.hsl2rgb(hue, Math.min(1, s * satMul), Math.max(0, Math.min(1, l + lightAdd))); }); }

// stage extras (drawn on top of the generated frame)
function legs(g) { const L = G(['..ooo..', '.oddgo.', 'oddddgo', 'ottTttoo', '.ooooooo'], { g: '7BC043', d: '4E9A3C', t: 'DE553C', T: 'AE2B32' }); stamp(g, L, 1, 34); stamp(g, L.map(r => r.slice().reverse()), 31, 34); return g; }
function glasses(g, P) { const ring = (cx, cy) => { for (let a = 0; a < 360; a += 6) { const x = Math.round(cx + Math.cos(a * Math.PI / 180) * (P.eyeR + 1.2) - 0.5), y = Math.round(cy + Math.sin(a * Math.PI / 180) * (P.eyeR + 1.2) - 0.5); if (g[y] && g[y][x] !== undefined) g[y][x] = 'C9952B'; } }; ring(20 - P.ex, P.ey); ring(20 + P.ex, P.ey); for (let x = 20 - P.ex + Math.ceil(P.eyeR + 1); x <= 20 + P.ex - Math.ceil(P.eyeR + 2); x++) g[P.ey - 1][x] = 'C9952B'; return g; }
function beard(g, P) {
  const B = G([
    '..oooo......oooo..', '.oWWWWoo..ooWWWWo.', 'oWWWWWWWooWWWWWWWo', 'oWWGWWWWWWWWWWGWWo', '.oWWWWWGWWWGWWWWo.', '.oWWGWWWWWWWWWGWo.',
    '..oWWWWWGWWGWWWWo.', '..oWWGWWWWWWWGWo..', '...oWWWWGWWGWWo...', '...oWWoWWWWoWWo...', '....oo.oWWo.oo....', '.......oWWo.......', '........oo........'], { W: 'F4F4EE', G: 'C9D3DA' });
  stamp(g, B, 11, P.mouthY - 1); return g;
}function brows(g, P) { const L = G(['.ooooo.', 'oWWWWWo', 'oWoooWo', '.o...o.'], { W: 'F4F4EE' }); stamp(g, L, 20 - P.ex - 3, Math.round(P.ey - P.eyeR - 2)); stamp(g, L, 20 + P.ex - 3, Math.round(P.ey - P.eyeR - 2)); return g; }

function stageFrame(st, spec) {
  const A = art(st.P); let g = A.frame(spec);
  if (st.P.legs) legs(g);
  if (st.glasses) glasses(g, st.P);
  if (st.beard) { g = g.map(r => r.map(v => { if (!GREENS_ADULT.includes(v)) return v; const [h, s, l] = A0.rgb2hsl(v); return A0.hsl2rgb(h, s * 0.6, Math.min(1, l * 1.03)); })); beard(g, st.P); }
  if (st.brows) brows(g, st.P);
  return g;
}

// ---- patterns (on the adult): spots / stripes / freckles / poison ----
function pattern(g, kind, skin) {
  const dark = skin[0], mid = skin[1], light = skin[4];
  const spots = [[11, 18], [27, 19], [15, 26], [25, 27], [20, 16], [8, 24], [32, 24]];
  return g.map((r, y) => r.map((v, x) => {
    if (v !== skin[2] && v !== skin[3]) return v;
    if (kind === 'taches' && spots.some(([sx, sy]) => Math.hypot(x - sx, y - sy) < 1.9)) return mid;
    if (kind === 'rayures' && y < 26 && (Math.floor((x + y * 0.4) / 3) % 3 === 0)) return mid;
    if (kind === 'points' && ((x * 7 + y * 13) % 17 === 0)) return light;
    if (kind === 'poison' && spots.some(([sx, sy]) => Math.hypot(x - sx, y - sy) < 2.6)) return '1E1E28';
    return v;
  }));
}

// ---- food, visitors, toys, bath ----
const FOOD = {
  'Mouche': G(['.WW..WW.', 'WBBW.WBBW', '.WWooWW.', '..oppo..', '.oXppXo.', '..oppo..', '...oo...'], { W: 'E8F4FA', B: 'B8DDF0', p: '3E3B47', X: 'D8343F' }),
  'Sauterelle': G(['.........oo.', '..ooooooogXo', '.oggggggggoo', 'oggGGGGGgo..', '.ooggoooggo.', '..o.o..oo.o.', '.o..o.o...o.'], { g: '7BC043', G: '95D150', X: '241624' }),
  'Libellule': G(['..WWW.WWW...', '.WBBWWBBW...', 'ooo.oo.oo...', 'oEEBBBBBBBBo', 'ooo.oo.oo...', '.WBBWWBBW...', '..WWW.WWW...'], { W: 'E8F4FA', B: '6EC1F0', E: '2F5FA8' }),
  'Libellule dorée': G(['..WWW.WWW...', '.WYYWWYYW...', 'ooo.oo.oo...', 'oEEYYYYYYYYo', 'ooo.oo.oo...', '.WYYWWYYW...', '..WWW.WWW...'], { W: 'FFF6C8', Y: 'F2C94C', E: 'C9952B' }),
};
const VISITORS = {
  'Coccinelle': G(['...ooooo..', '..oXXoXXo.', '.oXoXXXoXo', 'okoXXoXXXo', 'okXXXoXXXo', '.ooooooooo', '..o.o.o.o.'], { X: 'D8343F', k: '2A2A33' }),
  'Escargot': G(['o.o.........', 'oo...oooo...', '.o..oSSSSo..', '.o.oSTTTSo..', '.ooSToTTSo..', 'oBBoSTTSoo..', 'oBBBoooooBBo', '.oooooooooo.'], { S: 'E0A26A', T: 'B87A43', B: 'E9D6A8' }),
  'Grillon': G(['..........o.', '.........o..', '..oooooooo..', '.oNNNNNNNNo.', 'oNMMMMMMNNEo', '.oooNooNooo.', '..o.o..o.o..'], { N: '8A6136', M: 'A87A48', E: '241624' }),
  'Papillon': G(['oo.....oo', 'oPPo.oPPo', 'oPYPoPYPo', '.oPPoPPo.', '..ooooo..', '.oPPoPPo.', '.oPo.oPo.', '..o...o..'], { P: 'F08CB0', Y: 'F6D55C' }),
  'Libellule dorée': FOOD['Libellule dorée'],
};
const TRAMPOLINE = G([
  '...oooooooooooooooooooooooooo...', '..oBBBBBBBBBBBBBBBBBBBBBBBBBBo..', '.oRWRWRWRWRWRWRWRWRWRWRWRWRWRWo.', '..oooooooooooooooooooooooooooo..',
  '...o........................o...', '...o........................o...', '..ooo......................ooo..'], { B: '4F8FD8', R: 'E0574A', W: 'F4F4EE' });
const BALL = G(['...oooo...', '.ooRRWWoo.', '.oRRRWWWo.', 'oRRRRWWWWo', 'oWWWWRRRRo', 'oWWWBBRRRo', 'oWBBBBWWWo', '.oBBBBWWo.', '.ooBBWWoo.', '...oooo...'], { R: 'E0574A', W: 'F4F4EE', B: '4F8FD8' });
function puddleScene(frog) {
  const s = blank(52, 44); stamp(s, frog, 6, 0);
  const water = (x, y) => ((x - 26) / 25) ** 2 + ((y - 37) / 6) ** 2 <= 1;
  for (let y = 30; y < 44; y++) for (let x = 0; x < 52; x++) if (water(x, y)) { const edge = !water(x, y - 1) || !water(x - 1, y) || !water(x + 1, y) || !water(x, y + 1); s[y][x] = edge ? '2F5FA8' : ((x + y) % 7 === 0 ? 'B8E0F5' : (y < 35 ? '8FD3F4' : '6EC1F0')); }
  stamp(s, G(['..oooo..', '.oGGGGo.', 'oGGHGGGo', 'oGGGG..o', '.oooo...'], { G: '5FAE3A', H: '8ED15A' }), 40, 32);
  stamp(s, G(['.o.', 'oWo', '.o.'], { W: 'FFFFFF' }), 14, 26); stamp(s, G(['.oo.', 'oWWo', 'oWWo', '.oo.'], { W: 'FFFFFF' }), 34, 22); stamp(s, G(['.o.', 'oWo', '.o.'], { W: 'FFFFFF' }), 9, 19);
  return s;
}

// ---- new expressions on the adult ----
const A = A0;
function hands(g, clap) {
  const H = G(['.o.o.o.', 'oKoKoKo', 'oKgKgKo', 'ogggggo', 'oggkggo', '.ogggo.', '..ooo..'], { g: '95D150', K: 'F0A08C', k: 'F7C3B3' });
  if (clap) { stamp(g, H, 13, 23); stamp(g, H, 20, 23); stamp(g, G(['.o', 'o.', '.o', 'o.'], {}), 10, 23); stamp(g, G(['o.', '.o', 'o.', '.o'], {}), 28, 23); }
  else { stamp(g, H, 3, 13); stamp(g, H, 30, 13); }
  return g;
}
function tears(g, P) { for (const s of [-1, 1]) for (let i = 0; i < 9; i++) { const x = 20 + s * (P.ex - 2) - (s < 0 ? 1 : 0), y = P.ey + 3 + i; if (g[y]) { g[y][x] = i % 3 === 2 ? '4FA8D8' : '8FD3F4'; } } return g; }
function spiralEyes(g, P) { const S = G(['.ooooo.', 'oWWWWWo', 'oWoooWo', 'oWoWoWo', 'oWoWWWo', 'oWooooo', '.ooooo.'], { W: 'F4F4EE' }); stamp(g, S, 20 - P.ex - 3, P.ey - 3); stamp(g, S, 20 + P.ex - 3, P.ey - 3); return g; }
function tint(g, toHex, k) { return g.map(r => r.map(v => GREENS_ADULT.includes(v) ? A.mix(v, toHex, k) : v)); }
function grey(g) { return g.map(r => r.map(v => { if (!GREENS_ADULT.includes(v)) return v; const [h, s, l] = A.rgb2hsl(v); return A.hsl2rgb(h, s * 0.25, l * 0.92); })); }
function puppy(g, P) { for (const s of [-1, 1]) for (let dx = -2; dx <= 2; dx++) { const x = Math.floor(20 + s * P.ex + dx), y = Math.floor(P.ey + P.eyeR - 1); if (g[y][x] && g[y][x] !== '0E0D15') g[y][x] = '8FD3F4'; } return g; }
const P0 = ADULT;
const EXPR = {
  'Toc toc sur la vitre': hands(A.frame({ lid: 'wide', look: [0, 0], mouth: 'o', squash: 1 }), false),
  'Pleure (test raté)': tears(A.frame({ lid: 'laugh', mouth: 'open2', blush: 'K' }), P0),
  'Applaudit (tests OK)': hands(A.frame({ lid: 'happy', mouth: 'grin', blush: 'K' }), true),
  'Yeux de chiot (« ma mouche ! »)': puppy(A.frame({ lid: 'sparkle', look: [0, -1], mouth: 'frown', blush: 'K' }), P0),
  'Mal de mer': spiralEyes(tint(A.frame({ lid: 'none', mouth: 'wavy' }), 'C8D45A', 0.45), P0),
  'Fatiguée (batterie faible)': A.frame({ lid: 'tired', look: [0, 1], mouth: 'flat', squash: 1 }),
  'Négligée : grognonne et grise': grey(A.frame({ lid: 'tired', mouth: 'frown' })),
};

// ---- thought bubble (new: small, close to the head, icon centered) + icons ----
const ICONS = {
  'Terminal': G(['ooooooooo', 'oKKKKKKKo', 'oKGKKKKKo', 'oKKGKKKKo', 'oKGKKGGKo', 'oKKKKKKKo', 'ooooooooo'], { K: '2A2A33', G: '7BC043' }),
  'Lecture': G(['.oo...oo.', 'oWWo.oWWo', 'oWmWoWmWo', 'oWWWoWWWo', 'oWmWoWmWo', 'oWWWoWWWo', '.ooooooo.'], { W: 'F4F4EE', m: '7C8BD6' }),
  'Recherche': G(['.ooo.....', 'oBBBo....', 'oBWBo....', 'oBBBo....', '.ooooo...', '.....oo..', '......oo.'], { B: '8FD3F4', W: 'FFFFFF' }),
  'Écriture': G(['......oo.', '.....oKKo', '....oYYo.', '...oYYo..', '..oYYo...', '.oNYo....', '.oo......'], { Y: 'F6D55C', K: 'F08CB0', N: 'C9952B' }),
  'Web': G(['..ooooo..', '.oBGBGBo.', 'oBGGGGGBo', 'oGGBGBGGo', 'oBGGGGGBo', '.oBGBGBo.', '..ooooo..'], { B: '6EC1F0', G: '7BC043' }),
  'Batterie faible': G(['.........', 'oooooooo.', 'oXWWWWWoo', 'oXWWWWWoo', 'oXWWWWWoo', 'oooooooo.', '.........'], { X: 'D8343F', W: 'F4F4EE' }),
};
const BUBBLE = G(['...ooooooooo...', '..oWWWWWWWWWo..', '.oWWWWWWWWWWWo.', 'oWWWWWWWWWWWWWo', 'oWWWWWWWWWWWWWo', 'oWWWWWWWWWWWWWo', 'oWWWWWWWWWWWWWo', 'oWWWWWWWWWWWWGo', '.oGWWWWWWWWWGo.', '..oGGWWWWWGGo..', '...ooooooooo...'], { W: 'FFFFFF', G: 'DDE6EC' });function bubbleWith(icon) { const b = clone(BUBBLE); stamp(b, icon, Math.floor((15 - icon[0].length) / 2), Math.floor((11 - icon.length) / 2)); return b; }
function bubbleScene(icon) {
  const s = blank(58, 46); stamp(s, A.frame({ look: [1, -1], mouth: 'pout' }), 0, 6);
  stamp(s, G(['oo', 'oo'], {}), 32, 12); stamp(s, G(['.oo.', 'oWWo', 'oWWo', '.oo.'], { W: 'FFFFFF' }), 34, 8); stamp(s, bubbleWith(icon), 38, 0);
  return s;
}

// ---- radial menu mockup (around the frog, on right click) ----
const PICTO = {
  heart: G(['.o.o.', 'oKoKo', 'oKKKo', '.oKo.', '..o..'], { K: 'E8707A' }),
  bolt: G(['..oo.', '.oYo.', 'oYYYo', '.oYo.', '.oo..'], { Y: 'F6D55C' }),
  food: G(['.o.o.', 'oWoWo', '.ooo.', '.opo.', '..o..'], { W: 'E8F4FA', p: '3E3B47' }),
  drop: G(['..o..', '.oBo.', 'oBBBo', 'oBWBo', '.ooo.'], { B: '6EC1F0', W: 'FFFFFF' }),
};
const BTN = {
  'Claude': G(['....o....', '..o.o.o..', '...oXo...', 'ooXXXXXoo', '...oXo...', '..o.o.o..', '....o....'], { X: 'D97757' }),
  'Manger': FOOD['Mouche'],
  'Bain': G(['...o...', '..oBo..', '.oBBBo.', 'oBBBBBo', 'oBWBBBo', 'oBWBBBo', '.oBBBo.', '..ooo..'], { B: '6EC1F0', W: 'FFFFFF' }),
  'Jouer': G(['..oooo..', '.oRRWWo.', 'oRRRWWWo', 'oWWWRRRo', 'oWBBRRRo', 'oBBBBWWo', '.oBBWWo.', '..oooo..'], { R: 'E0574A', W: 'F4F4EE', B: '4F8FD8' }),
  'Dodo': G(['...ooo..', '..oYYo..', '.oYYo...', 'oYYo...o', 'oYYo..oY', 'oYYYoooY', '.oYYYYYo', '..ooooo.'], { Y: 'F6D55C' }),
  'Chapeaux': G(['..oooo..', '..oKKo..', '..oKKo..', '..oRRo..', 'oooooooo', 'oKKKKKKo', 'oooooooo'], { K: '2A2A33', R: 'D8343F' }),
  'Carnet': G(['oooooo.', 'oRWWWo.', 'oRWmmo.', 'oRWWWo.', 'oRWmmo.', 'oRWWWo.', 'oooooo.'], { W: 'F4F4EE', m: '7C8BD6', R: 'E0574A' }),
  'Boutique': G(['..oooo..', '.o....o.', 'oooooooo', 'oYYYYYYo', 'oYYooYYo', 'oYYYYYYo', 'oooooooo'], { Y: 'F2C94C' }),
  'Réglages': G(['..o.o.o..', '.oGoGoGo.', 'oGGGGGGGo', '.oGGoGGo.', 'oGGoWoGGo', '.oGGoGGo.', 'oGGGGGGGo', '.oGoGoGo.', '..o.o.o..'], { G: '8A97AA', W: 'FFFFFF' }),
};function radialScene(withBars) {
  const s = blank(132, 100);
  const frog = A.frame({ lid: 'sparkle', look: [0, -1], mouth: 'smile' }); stamp(s, frog, 46, 52);
  const keys = Object.keys(BTN), cx = 66, cy = 72, R = 50;
  keys.forEach((k, i) => {
    const a = Math.PI * (1.08 + 0.84 * i / (keys.length - 1)); const x = Math.round(cx + Math.cos(a) * R), y = Math.round(cy + Math.sin(a) * R * 0.85);
    const disc = blank(15, 15); for (let yy = 0; yy < 15; yy++) for (let xx = 0; xx < 15; xx++) { const d = Math.hypot(xx - 7, yy - 7); if (d <= 7.2) disc[yy][xx] = d > 6.2 ? '7BC043' : 'FFFDF4'; }
    stamp(disc, BTN[k], Math.floor((15 - BTN[k][0].length) / 2), Math.floor((15 - BTN[k].length) / 2)); stamp(s, disc, x - 7, y - 7);
  });
  if (withBars) {   // 4 small gauges stacked right of the frog
    const vals = [0.8, 0.45, 0.6, 0.3]; ['heart', 'bolt', 'food', 'drop'].forEach((k, i) => {
      const y = 70 + i * 7; stamp(s, PICTO[k], 92, y);
      for (let x = 0; x < 26; x++) { s[y + 1][99 + x] = '0E0D15'; s[y + 3][99 + x] = '0E0D15'; s[y + 2][99 + x] = x < vals[i] * 26 ? ['E8707A', 'F6D55C', '8ED15A', '6EC1F0'][i] : 'E6E0C8'; }
      s[y + 2][98] = '0E0D15'; s[y + 2][125] = '0E0D15';
    });
  } else {          // 4 little round gauges in a row under the arc
    const vals = [0.8, 0.45, 0.6, 0.3]; ['heart', 'bolt', 'food', 'drop'].forEach((k, i) => {
      const cxx = 42 + i * 16, cyy = 8; for (let a = 0; a < 360; a += 4) { const on = a / 360 < vals[i]; const x = Math.round(cxx + Math.cos((a - 90) * Math.PI / 180) * 6.5), y = Math.round(cyy + Math.sin((a - 90) * Math.PI / 180) * 6.5); s[y][x] = on ? ['E8707A', 'F6D55C', '8ED15A', '6EC1F0'][i] : 'D6D0B8'; }
      stamp(s, PICTO[k], cxx - 2, cyy - 2);
    });
  }
  return s;
}

// ---- assemble the HTML board ----
const out = process.argv[2] || '.'; fs.mkdirSync(out, { recursive: true });
const img = (g, sc) => 'data:image/png;base64,' + png(g, sc).toString('base64');
const sections = [];
const add = (title, intro, items, sc = 4) => { sections.push({ title, intro, items: items.map(([label, g, s]) => ({ label, src: img(g, s || sc) })) }); fs.writeFileSync(path.join(out, 'sec_' + title[0] + '.png'), png(row(items.map(it => it[1]), 4), 3, 'F4F1EA')); };

add('A. Croissance : 7 âges', 'Elle commence en têtard déjà bien dodu (pas minuscule), puis grandit jusqu\'à la vieille sage barbue. Dessus : neutre, dessous : contente.',
  STAGES.map((st, i) => [String.fromCharCode(65) + (i + 1) + ' · ' + st.name, row([stageFrame(st, { look: [0, 0], mouth: 'smile' }), stageFrame(st, { lid: 'happy', mouth: 'grin' })], 2)]), 4);
const SKINS = [['Vert prairie', GREENS_ADULT], ['Vert menthe', hueSkin(140)], ['Bleu lagon', hueSkin(200)], ['Rose bonbon', hueSkin(335, 0.9, 0.05)], ['Jaune citron', hueSkin(58, 1.1, 0.04)],
  ['Violet', hueSkin(275, 0.8)], ['Orange', hueSkin(28, 1.0, 0.02)], ['Gris perle', hueSkin(100, 0.15, 0.03)]];
const base = A.frame({ look: [0, 0], mouth: 'smile' });
add('B. Couleurs de peau', 'Choisie à la création, modifiable ensuite.', SKINS.map(([n, p], i) => ['B' + (i + 1) + ' · ' + n, recolor(base, p)]), 3);
const blueSkin = hueSkin(200);
add('C. Motifs', 'Taches, rayures, petits points, ou façon « grenouille poison » (sur peau bleue).', [
  ['C1 · Aucun', base], ['C2 · Taches', pattern(base, 'taches', GREENS_ADULT)], ['C3 · Rayures', pattern(base, 'rayures', GREENS_ADULT)], ['C4 · Petits points', pattern(base, 'points', GREENS_ADULT)], ['C5 · Poison', pattern(recolor(base, blueSkin), 'poison', blueSkin)]], 3);
add('D. Nourriture', 'Mouche (de base), sauterelle (rassasie plus), libellule (rend joyeuse), libellule dorée (rare : gros bonus).', Object.entries(FOOD).map(([n, g], i) => ['D' + (i + 1) + ' · ' + n, g]), 6);
add('E. Visiteurs rares', 'Ils traversent tranquillement la barre des tâches quelques secondes. Un clic dessus donne un petit cadeau.', Object.entries(VISITORS).map(([n, g], i) => ['E' + (i + 1) + ' · ' + n, g]), 6);
const tramp = blank(40, 52); stamp(tramp, A.frame({ lid: 'laugh', mouth: 'grin', blush: 'K', stretch: 2 }), 0, 0); stamp(tramp, TRAMPOLINE, 4, 44);
add('F. Jeux et bain', 'Trampoline (elle rebondit et rigole), balle (elle l\'attrape avec la langue et la recrache), bain dans une flaque à nénuphar.', [
  ['F1 · Trampoline', tramp], ['F2 · Balle', BALL, 6], ['F3 · Bain', puddleScene(A.frame({ lid: 'happy', mouth: 'smile', blush: 'K' }))]], 4);
add('G. Nouvelles expressions', 'Pour la vitre, les tests, la mouche volée, le mal de mer, la batterie et quand on la néglige.', Object.entries(EXPR).map(([n, g], i) => ['G' + (i + 1) + ' · ' + n, g]), 4);
add('H. Menu en arc (clic droit)', 'Des boutons en arc au-dessus d\'elle ; les jauges (bonheur, énergie, faim, propreté) n\'apparaissent qu\'à ce moment-là. Deux façons de montrer les jauges :', [
  ['H1 · Jauges en barres à côté', radialScene(true)], ['H2 · Jauges rondes sous l\'arc', radialScene(false)]], 4);
add('I. Nouvelle bulle de pensée', 'Plus petite, collée à sa tête, avec l\'icône bien centrée.', Object.entries(ICONS).map(([n, ic], i) => ['I' + (i + 1) + ' · ' + n, bubbleScene(ic)]), 3);

const html = `<!doctype html><html lang="fr"><head><meta charset="utf-8"><title>Pistache : propositions Tamagotchi</title>
<style>body{margin:0;background:#f4f1ea;color:#2b2a33;font:15px/1.5 system-ui,sans-serif;padding:28px;max-width:1100px}
h1{font-size:22px;margin:0 0 6px}p.sub{color:#6b6873;margin:0 0 22px}section{background:#fff;border-radius:14px;padding:16px 18px;margin-bottom:16px;box-shadow:0 1px 3px #0001}
h2{font-size:16px;margin:0 0 4px}section p{margin:0 0 12px;color:#55525e;font-size:14px}.grid{display:flex;flex-wrap:wrap;gap:14px;align-items:flex-end}
figure{margin:0;text-align:center}figure img{image-rendering:pixelated;background:#f7f5ef;border-radius:10px;padding:6px}figcaption{font-size:12.5px;color:#55525e;margin-top:4px;max-width:260px}</style></head>
<body><h1>Pistache : propositions visuelles (Tamagotchi)</h1><p class="sub">Dis-moi ce que tu valides ou ce que tu veux changer en citant les repères (ex. « A7 OK, B3 non, H1 »).</p>
${sections.map(s => `<section><h2>${s.title}</h2><p>${s.intro}</p><div class="grid">${s.items.map(it => `<figure><img src="${it.src}"><figcaption>${it.label}</figcaption></figure>`).join('')}</div></section>`).join('\n')}
</body></html>`;
fs.writeFileSync(path.join(out, 'propositions.html'), html);
console.log('ok');
