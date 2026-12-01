// Fifth proposals board: full-body outfits, small decoration tufts (she stands behind them), round poufs with patterns,
// new toy ideas. Usage: node proposals5.js <outDir>   → propositions5.html + sec_Z1..Z4.png
const fs = require('fs'), path = require('path');
const SRC = fs.readFileSync(path.join(__dirname, 'gen3.js'), 'utf8');
let CORE = SRC.slice(0, SRC.indexOf('// small overlay sprites')).replace(/(?:const|let) P=\{by:[^\n]*\n/, 'let P=__P;\n');
const req = p => require(p.startsWith('./') ? path.join(__dirname, p.slice(2)) : p);
function art(P) { return new Function('__P', 'require', CORE + '\nreturn {frame, png, rgb2hsl, hsl2rgb, mix};')(P, req); }
const OY = 4;
const ADULT = { by: 22 + OY, bw: 32, bh: 22, bn: 3.0, ex: 9, ey: 9 + OY, er: 6.5, eyeR: 4.6, belly: { y: 26 + OY, w: 14, h: 12 }, blush: { x: 11, y: 16 + OY, w: 3 }, mouthY: 17 + OY, mouthW: 16 };
const A = art(ADULT), { png } = A;
const INK = '0E0D15';
const blank = (w, h) => Array.from({ length: h }, () => Array(w).fill(''));
function stamp(dst, src, x0, y0) { src.forEach((r, y) => r.forEach((v, x) => { if (v && dst[y0 + y] && x0 + x >= 0 && x0 + x < dst[0].length) dst[y0 + y][x0 + x] = v; })); return dst; }
const clone = g => g.map(r => r.slice());
function row(grids, gap = 3) { const h = Math.max(...grids.map(g => g.length)); const w = grids.reduce((s, g) => s + g[0].length + gap, -gap); const out = blank(w, h); let x = 0; for (const g of grids) { stamp(out, g, x, h - g.length); x += g[0].length + gap; } return out; }
const shade = (c, d = 0.15) => { const [h, s, l] = A.rgb2hsl(c); return A.hsl2rgb(h, s, Math.max(0, Math.min(1, l - d))); };
const base = A.frame({ look: [0, 0], mouth: 'smile' });
const happy = A.frame({ lid: 'happy', mouth: 'grin', blush: 'K' });
const sleepy = A.frame({ lid: 'sleep', mouth: 'flat', blush: 'K' });
const GREENS = ['2F6B3A', '4E9A3C', '7BC043', '95D150', 'CDEB7A', 'FCEEB2', 'E6BD5D', 'C28E5C'];   // body + belly colours

// ---------------------------------------------------------------- Z1. outfits covering all her lower body (under the mouth)
// paint every body pixel below a line with the outfit, keeping her outline (so it really looks worn)
function outfit(g0, paint, fromY) {
  const g = clone(g0);
  for (let y = fromY; y < 40; y++) for (let x = 0; x < 40; x++) { const v = g[y][x]; if (v && v !== INK && GREENS.includes(v)) g[y][x] = paint(x, y) || v; }
  return g;
}
const tux = g => outfit(g, (x, y) => {
  if (y === 25 && x >= 17 && x <= 23) return 'D8343F';                        // bow tie
  if (y === 24 && (x === 17 || x === 23) || y === 26 && (x === 17 || x === 23)) return 'D8343F';
  if (x >= 16 && x <= 24 && y >= 24) { if (x === 20 && (y === 29 || y === 32 || y === 35)) return '2A2A33'; return 'F7F7F2'; }   // shirt + buttons
  if ((x === 15 || x === 25) && y >= 24 && y < 34) return '4A4A57';           // lapels
  return y > 36 ? '1E1E28' : '2A2A33';                                        // jacket
}, 23);
const overalls = g => outfit(g, (x, y) => {
  if (y < 28) { if (x === 12 || x === 13 || x === 27 || x === 28) return '4F78B8'; return null; }   // straps
  if ((x === 13 || x === 27) && y === 28) return 'F2C94C';                     // buttons
  if (y >= 30 && y <= 33 && x >= 17 && x <= 23) return y === 30 ? '3A5F9A' : '4F78B8';   // pocket
  return (x + y) % 7 === 0 ? '6A8FCC' : '4F78B8';
}, 24);
const lei = g => {
  const o = clone(g);
  for (let x = 3; x <= 36; x++) {
    const y = 23 + Math.round(Math.pow((x - 20) / 17, 2) * -3 + 3);           // rounded necklace from side to side
    const k = Math.floor(x / 3) % 4, col = ['F08CB0', 'F6D55C', 'FFFFFF', '6EC1F0'][k];
    for (const dy of [-1, 0, 1]) if (o[y + dy] && o[y + dy][x]) o[y + dy][x] = (dy === 0 && x % 3 === 1) ? 'F6D55C' : col;
    if (o[y + 2] && o[y + 2][x] && x % 3 === 0) o[y + 2][x] = '5FAE3A';
  }
  return o;
};
const mask = g => { const o = clone(g); for (let y = 9; y <= 16; y++) for (let x = 2; x <= 37; x++) { const inEye = Math.hypot(x + 0.5 - 11, y + 0.5 - 13.5) < 4.2 || Math.hypot(x + 0.5 - 29, y + 0.5 - 13.5) < 4.2; const band = y >= 10 && y <= 15 && (Math.hypot(x + 0.5 - 11, y + 0.5 - 13) < 6.6 || Math.hypot(x + 0.5 - 29, y + 0.5 - 13) < 6.6 || (y >= 11 && y <= 13 && x > 14 && x < 26)); if (!band || inEye || !o[y][x]) continue; const edge = !(Math.hypot(x + 0.5 - 11, y + 0.5 - 13) < 5.8 || Math.hypot(x + 0.5 - 29, y + 0.5 - 13) < 5.8 || (y === 12 && x > 15 && x < 25)); o[y][x] = edge ? INK : '2A2A33'; } return o; };
const cape = g => { const s = blank(48, 46); for (let y = 0; y < 22; y++) { const half = 17 + y * 0.35; for (let x = 0; x < 48; x++) { const dx = Math.abs(x - 23.5); if (dx > half || dx < 12) continue; s[y + 22][x] = dx > half - 1 || y === 21 ? INK : 'D8343F'; } } stamp(s, g, 4, 4); return s; };

// ---------------------------------------------------------------- Z2. little decoration tufts (in front of her)
function tuft(n, flowers) {
  // n blades, shorter on the sides, a little lean outward
  const W = n * 2 + 3, H = 10, g = blank(W, H);
  for (let i = 0; i < n; i++) {
    const t = n === 1 ? 0 : i / (n - 1), mid = 1 - Math.abs(t - 0.5) * 2, h = 4 + Math.round(mid * 5);
    const x = 1 + i * 2, lean = t < 0.4 ? -1 : t > 0.6 ? 1 : 0, c = i % 2 ? '5FAE3A' : '8ED15A';
    for (let y = H - h; y < H; y++) { const xx = x + (y < H - h + 2 ? lean : 0); g[y][xx] = c; if (y === H - h) g[y][xx] = shade(c, 0.1); }
  }
  for (let x = 0; x < W; x++) if (g[H - 1][x]) g[H - 1][x] = '4E9A3C';
  if (flowers) for (const fx of [2, Math.floor(W / 2), W - 3]) { const y = 1 + (fx % 3); if (g[y + 1]) { g[y][fx] = 'F08CB0'; g[y + 1][fx] = 'F6D55C'; if (g[y][fx - 1] !== undefined) g[y][fx - 1] = 'F08CB0'; if (g[y][fx + 1] !== undefined) g[y][fx + 1] = 'F08CB0'; } }
  return g;
}
const MUSH_R = (() => { const r = ['..oooooo..', '.oRRWRRRo.', 'oRWRRRRWRo', 'oRRRRWRRRo', '.oooooooo.', '...oWWo...', '...oWWo...', '..oooooo..']; return r.map(s => [...s].map(c => c === '.' ? '' : c === 'o' ? INK : c === 'R' ? 'D8343F' : 'F4F4EE')); })();
const MUSH_Y = MUSH_R.map(r => r.map(v => v === 'D8343F' ? 'F2C94C' : v));
const PEBBLES = (() => { const r = ['..ooo.......', '.oSsSo.ooo..', 'oSSSSSoSsSo.', '.ooooo.ooooo']; return r.map(s => [...s].map(c => c === '.' ? '' : c === 'o' ? INK : c === 'S' ? 'A9B4C2' : 'D3DAE3')); })();
function decoScene() {
  const s = blank(120, 48);
  for (let x = 0; x < 120; x++) { s[46][x] = '3A3F4B'; s[47][x] = '2E3442'; }
  stamp(s, base, 34, 6);                                             // she stands behind the decorations
  stamp(s, tuft(7, false), 30, 36); stamp(s, MUSH_R, 46, 38); stamp(s, tuft(6, true), 58, 36);
  stamp(s, PEBBLES, 75, 42); stamp(s, MUSH_Y, 90, 38); stamp(s, tuft(5, false), 102, 37);
  return s;
}

// ---------------------------------------------------------------- Z3. round poufs with a pattern, one or two folds; she sinks into it
function pouf(c, pattern, c2) {
  const W = 46, H = 22, back = blank(W, H), front = blank(W, H), d = shade(c), l = shade(c, -0.12);
  const inside = (x, y) => { const u = (x + 0.5 - 23) / 22.5, v = (y + 0.5 - 11.5) / 10.5; return Math.pow(Math.abs(u), 2.4) + Math.pow(Math.abs(v), 2.2) <= 1 && y >= 1 + 4 * (1 - u * u); };
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    if (!inside(x, y)) continue;
    const edge = !inside(x + 1, y) || !inside(x - 1, y) || !inside(x, y + 1) || !inside(x, y - 1);
    let v = edge ? INK : (y > H - 5 ? d : y < 8 ? l : c);
    if (!edge) {
      if (pattern === 'dots' && (x * 3 + y * 5) % 11 === 0) v = c2;
      if (pattern === 'stripes' && Math.floor((x + y * 0.5) / 4) % 2 === 0 && y > 6) v = c2;
      if (pattern === 'stars' && ((x === 12 && y === 13) || (x === 33 && y === 11) || (x === 22 && y === 16))) v = c2;
      if ((x === 15 || x === 31) && y > 9 && y < H - 3 && (y % 3 !== 0)) v = d;                      // folds
    }
    back[y][x] = v;
    if (y >= 9) front[y][x] = v;
  }
  // a line where she sinks in: the front rim passes over her
  for (let x = 8; x < W - 8; x++) for (let y = 8; y < 12; y++) if (front[y + 1] && front[y + 1][x] && !front[y][x]) { front[y][x] = INK; break; }
  return { back, front };
}
function poufScene(c, pattern, c2) { const s = blank(50, 54), p = pouf(c, pattern, c2); stamp(s, p.back, 2, 32); stamp(s, sleepy, 5, 10); stamp(s, p.front, 2, 32); return s; }
function poufAlone(c, pattern, c2) { const s = blank(50, 24), p = pouf(c, pattern, c2); stamp(s, p.back, 2, 1); return s; }

// ---------------------------------------------------------------- Z4. new toys (ideas)
const g = (rows, pal) => rows.map(r => [...r].map(ch => ch === '.' ? '' : ch === 'o' ? INK : pal[ch]));
const BUBBLES = g(['..ooo.....', '.oWBBo....', 'oWBBBBo...', 'oBBBBBo.oo', '.oBBBo.oWBo', '..ooo..oBBo', '........oo.'].map(r => r.padEnd(11, '.').slice(0, 11)), { W: 'FFFFFF', B: 'BFE6F7' });
const BALLOON = g(['..oooo..', '.oRRRRo.', 'oRWRRRRo', 'oRRRRRRo', 'oRRRRRRo', '.oRRRRo.', '..oooo..', '...oo...', '....o...', '...o....', '....o...', '...o....'], { R: 'E0574A', W: 'FFFFFF' });
const FEATHER = g(['.......oo', '......oWo', '.....oWWo', '....oWWo.', '...oWWo..', '..oWWo...', '.oWo.....', 'oo.......'], { W: 'F4F4EE' });
const CAR = g(['...oooooo....', '..oRRWWRRo...', '.oRRRRRRRRoo.', 'oRRRRRRRRRRRo', 'oooKoooooKooo', '..oKo...oKo..', '...o.....o...'], { R: '4F8FD8', W: 'BFE6F7', K: '2A2A33' });
const KITE = g(['....o....', '...oYo...', '..oYRYo..', '.oYRRRYo.', 'oYRRRRRYo', '.oYRRRYo.', '..oYRYo..', '...oYo...', '....o....', '....o.o..', '.....o...'], { Y: 'F2C94C', R: 'D8343F' });
const FRISBEE = g(['...oooooo...', '.ooPPPPPPoo.', 'oPPPWWWWPPPo', '.ooPPPPPPoo.', '...oooooo...'], { P: 'B38CE0', W: 'D9C8F2' });
const TOP = g(['....o....', '...oKo...', '.ooRRRoo.', 'oRYRYRYRo', '.ooRRRoo.', '...oRo...', '....o....'], { K: '2A2A33', R: 'E0574A', Y: 'F2C94C' });
const YOYO = g(['....o..', '....o..', '....o..', '.ooooo.', 'oGGWGGo', 'oGGWGGo', '.ooooo.'], { G: '8ED15A', W: 'F4F4EE' });

// ---------------------------------------------------------------- board
const out = process.argv[2] || '.'; fs.mkdirSync(out, { recursive: true });
const img = (gr, sc) => 'data:image/png;base64,' + png(gr, sc).toString('base64');
const sections = [];
const add = (id, title, intro, items, sc = 4) => { sections.push({ title, intro, items: items.map(([label, gr, s]) => ({ label, src: img(gr, s || sc) })) }); fs.writeFileSync(path.join(out, 'sec_' + id + '.png'), png(row(items.map(it => it[1]), 4), 3, 'F4F1EA')); };
add('Z1', 'Z1. Tenues sur tout le bas du corps', 'Elles remplissent tout le dessous de la bouche (le corps garde son contour). Le collier de fleurs est arrondi et va d\'un côté à l\'autre. La couronne de fleurs passe dans les chapeaux.', [
  ['Z1a · Smoking + noeud papillon', tux(happy)], ['Z1b · Salopette', overalls(base)], ['Z1c · Collier de fleurs arrondi', lei(happy)], ['Z1d · Masque de super-héroïne', mask(base)], ['Z1e · Masque + cape', cape(mask(happy))]]);
add('Z2', 'Z2. Petites touffes de déco (elle passe derrière)', 'De petits blocs à poser soi-même en bas à gauche ou à droite : 6-7 brins (plus petits sur les bords), une touffe avec des fleurs, deux champignons, deux cailloux. La grenouille est derrière la déco.', [
  ['Z2a · Exemple posé', decoScene()], ['Z2b · Les blocs', row([tuft(7, false), tuft(6, true), MUSH_R, MUSH_Y, PEBBLES], 4), 6]], 4);
add('Z3', 'Z3. Poufs ronds, avec motif et plis', 'Un gros pouf arrondi avec un ou deux plis ; elle s\'enfonce dedans et un trait noir marque l\'endroit où le bord du pouf passe devant elle.', [
  ['Z3a · Pouf bleu à pois', poufScene('6EC1F0', 'dots', 'FFFFFF')], ['Z3b · Pouf rose rayé', poufScene('F08CB0', 'stripes', 'FBD3E3')], ['Z3c · Pouf violet étoilé', poufScene('8E6FD0', 'stars', 'F6D55C')],
  ['Z3d · Autres couleurs', row([poufAlone('F2C94C', 'dots', 'FFFFFF'), poufAlone('8ED15A', 'stripes', 'D8F5DC'), poufAlone('E0574A', 'stars', 'F6D55C')], 3), 3]], 4);
add('Z4', 'Z4. Idées de nouveaux jouets', 'Bulles de savon (elle les éclate avec la langue), ballon gonflable (elle le tient et s\'envole un peu), plume (chatouilles : fou rire), petite voiture (roule sur la barre des tâches, elle la poursuit), cerf-volant (on le fait voler, elle saute pour l\'attraper), frisbee (plane, elle le rattrape au vol), toupie (tourne, elle a le tournis à la regarder), yo-yo.', [
  ['Bulles de savon', BUBBLES, 6], ['Ballon', BALLOON, 6], ['Plume', FEATHER, 6], ['Petite voiture', CAR, 6], ['Cerf-volant', KITE, 6], ['Frisbee', FRISBEE, 6], ['Toupie', TOP, 6], ['Yo-yo', YOYO, 6]], 6);

const html = `<!doctype html><html lang="fr"><head><meta charset="utf-8"><title>Pistache : propositions (5)</title>
<style>body{margin:0;background:#f4f1ea;color:#2b2a33;font:15px/1.5 system-ui,sans-serif;padding:28px;max-width:1150px}
h1{font-size:22px;margin:0 0 6px}p.sub{color:#6b6873;margin:0 0 22px}section{background:#fff;border-radius:14px;padding:16px 18px;margin-bottom:16px;box-shadow:0 1px 3px #0001}
h2{font-size:16px;margin:0 0 4px}section p{margin:0 0 12px;color:#55525e;font-size:14px}.grid{display:flex;flex-wrap:wrap;gap:14px;align-items:flex-end}
figure{margin:0;text-align:center}figure img{image-rendering:pixelated;background:#f7f5ef;border-radius:10px;padding:6px}figcaption{font-size:12.5px;color:#55525e;margin-top:4px;max-width:330px}</style></head>
<body><h1>Pistache : tenues, déco, poufs, jouets</h1><p class="sub">Dis-moi ce que tu valides en citant les repères (ex. « Z1a OK, Z3b »).</p>
${sections.map(s => `<section><h2>${s.title}</h2><p>${s.intro}</p><div class="grid">${s.items.map(it => `<figure><img src="${it.src}"><figcaption>${it.label}</figcaption></figure>`).join('')}</div></section>`).join('\n')}
</body></html>`;
fs.writeFileSync(path.join(out, 'propositions5.html'), html);
console.log('ok');
