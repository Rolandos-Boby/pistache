// Validated expressions (board G) + Tamagotchi faces, added on top of generated frames.
// Each function receives the frame() helper and returns { name: grid } (grids of hex colors).
const INK = '0E0D15';
const G = (rows, pal) => rows.map(r => [...r].map(c => c === '.' ? '' : (c === 'o' ? INK : (pal[c] || (() => { throw new Error('pal ' + c); })()))));
function stamp(dst, src, x0, y0) { src.forEach((r, y) => r.forEach((v, x) => { if (v && dst[y0 + y] && x0 + x >= 0 && x0 + x < dst[0].length) dst[y0 + y][x0 + x] = v; })); return dst; }
const keepShift = (g, src) => { g.shift = src.shift || 0; return g; };

const HAND = G(['.o.o.o.', 'oKoKoKo', 'oKgKgKo', 'ogggggo', 'oggkggo', '.ogggo.', '..ooo..'], { g: '95D150', K: 'F0A08C', k: 'F7C3B3' });
const SPIRAL_A = G(['.ooooo.', 'oWWWWWo', 'oWoooWo', 'oWoWoWo', 'oWoWWWo', 'oWooooo', '.ooooo.'], { W: 'F4F4EE' });
const SPIRAL_B = SPIRAL_A.map(r => r.slice().reverse());
// thermometer: red bulb in her mouth, glass tube going up to the right with the red line inside and a grey cap
const THERMO = G(['.........ooo', '........oGGo', '.......oWWo.', '......oWRWo.', '.....oWRWo..', '....oWRWo...', '...oWRWo....', '.ooRRWo.....', 'oRRRRo......', 'oRRRo.......', '.ooo........'], { W: 'F4F4EE', R: 'D8343F', G: 'A9B4C2' });

function make(frame, P, mix) {
  const out = {};
  const GREENS = ['2F6B3A', '4E9A3C', '7BC043', '95D150', 'CDEB7A'];
  const eyeL = 20 - P.ex, eyeR = 20 + P.ex;
  // G1 knock on the glass: hands pressed against the screen
  for (const b of [0, 1]) { const g = frame({ lid: 'wide', look: [0, 0], mouth: 'o', squash: 1 }); stamp(g, HAND, 3, 13 + b); stamp(g, HAND, 30, 13 + b); out['knock_' + b] = keepShift(g, g); }
  // G2 crying: squeezed eyes, wailing mouth, big tear streams (4 px wide) flowing down
  for (const ph of [0, 1, 2]) {
    const g = frame({ lid: 'laugh', mouth: ph === 1 ? 'open' : 'open2', blush: 'K' });
    for (const [x0, dir] of [[eyeL - 4, -1], [eyeR + 1, 1]]) {
      for (let y = P.ey + 3; y < 35; y++) {
        const wob = Math.round(Math.sin((y + ph * 2) * 0.7) * 0.6);
        for (let i = 0; i < 4; i++) {
          const x = x0 + i + wob; if (!g[y] || x < 0 || x >= 40) continue;
          let c = i === 0 || i === 3 ? '4FA8D8' : '8FD3F4';
          if (i === 1 && (y + ph * 3) % 6 === 0) c = 'FFFFFF';
          g[y][x] = c;
        }
      }
      // splash drops at the bottom
      const by = 35 + (ph % 2), bx = x0 + (dir < 0 ? -1 : 4);
      if (g[by]) { g[by][bx] = '8FD3F4'; if (g[by - 1]) g[by - 1][bx + dir] = '4FA8D8'; }
    }
    out['cry_' + ph] = keepShift(g, g);
  }
  // G3 clapping: hands together / apart
  { const g = frame({ lid: 'happy', mouth: 'grin', blush: 'K' }); stamp(g, HAND, 13, 24); stamp(g, HAND, 20, 24); stamp(g, G(['.o', 'o.', '.o', 'o.'], {}), 10, 24); stamp(g, G(['o.', '.o', 'o.', '.o'], {}), 28, 24); out.clap_0 = keepShift(g, g); }
  { const g = frame({ lid: 'happy', mouth: 'grin', blush: 'K', squash: 1 }); stamp(g, HAND, 9, 24); stamp(g, HAND, 24, 24); out.clap_1 = keepShift(g, g); }
  // G4 puppy eyes ("my fly!")
  for (const b of [0, 1]) {
    const g = frame({ lid: 'sparkle', look: [0, -1], mouth: 'frown', blush: 'K', squash: b });
    for (const cx of [eyeL, eyeR]) for (let dx = -2; dx <= 2; dx++) { const x = Math.floor(cx + dx), y = Math.floor(P.ey + P.eyeR - 1 + b); if (g[y] && g[y][x] && g[y][x] !== INK) g[y][x] = '8FD3F4'; }
    out['puppy_' + b] = keepShift(g, g);
  }
  // G5 seasick: greenish-yellow, spiral eyes (turning), wavy mouth
  for (const b of [0, 1]) {
    const src = frame({ lid: 'none', mouth: b ? 'wavy2' : 'wavy' });
    const g = src.map(r => r.map(v => GREENS.includes(v) ? mix(v, 'C8D45A', 0.45) : v));
    const S = b ? SPIRAL_B : SPIRAL_A; stamp(g, S, eyeL - 3, P.ey - 3); stamp(g, S, eyeR - 3, P.ey - 3);
    out['seasick_' + b] = keepShift(g, src);
  }
  // G6 tired (low battery)
  for (const b of [0, 1]) out['tired_' + b] = frame({ lid: 'tired', look: [0, 1], mouth: 'flat', squash: b });
  // Tamagotchi: happy under the shower, and sick with a thermometer
  for (const b of [0, 1]) out['shower_' + b] = frame({ lid: 'happy', mouth: b ? 'grin' : 'smile', blush: 'K', squash: b });
  for (const b of [0, 1]) out['clean_' + b] = frame({ lid: 'sparkle', look: [0, -1], mouth: b ? 'grin' : 'smile', blush: 'K', squash: b });
  for (const b of [0, 1]) { const g = frame({ lid: 'tired', look: [0, 0], mouth: 'o', blush: 'K', sweat: 1, squash: b }); stamp(g, THERMO, 19, P.mouthY - 8 + b); out['sick_' + b] = keepShift(g, g); }
  // asking: big cute eyes (a bit hungry), and "play with me, please!"
  for (const b of [0, 1]) out['beg_' + b] = frame({ lid: 'sparkle', look: [0, -1], mouth: 'o', blush: 'K', squash: b });
  for (const b of [0, 1]) out['please_' + b] = frame({ lid: 'sparkle', look: [b ? 1 : -1, -1], mouth: 'smile', blush: 'K', squash: b ? 1 : 0 });
  // grumbling a little before calming down (cross face, mouth opening and closing)
  for (const b of [0, 1]) out['grumble_' + b] = frame({ lid: 'angry', look: [0, 0], mouth: b ? 'o' : 'frown', blush: 'K' });
  // golden dragonfly: stars in her eyes
  { const ST = G(['..Y..', '.YYY.', 'YYYYY', '.YYY.', '.Y.Y.'], { Y: 'F6D55C' }); for (const b of [0, 1]) { const g = frame({ lid: 'sparkle', look: [0, -1], mouth: 'grin', blush: 'K', squash: b }); stamp(g, ST, Math.round(eyeL - 2), Math.round(P.ey - 3)); stamp(g, ST, Math.round(eyeR - 2), Math.round(P.ey - 3)); out['stars_' + b] = keepShift(g, g); } }
  // listening to your voice with headphones: a serious, focused face
  for (const b of [0, 1]) out['listenmic_' + b] = frame({ lid: 'half', look: [0, 0], mouth: 'flat', squash: b });
  return out;
}
module.exports = { make };
