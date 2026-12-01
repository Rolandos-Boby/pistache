// Toys and menu icons for the Tamagotchi update: trampoline (K1), basket hoop, round shower head,
// sparkles, new "play" / "care" icons. Returns { name: { pal, rows } } like EXTRA_OVER.
const P = {};

// ---- trampoline K1: round, seen slightly from the front, two legs (left and right) joined to the rim ----
function trampoline(pressed) {
  const w = 36, h = 17, a = 16, b = 5, cx = 18, cy = 6;
  const g = Array.from({ length: h }, () => Array(w).fill('.'));
  const set = (x, y, c) => { if (y >= 0 && y < h && x >= 0 && x < w) g[y][x] = c; };
  // legs first (the rim covers their top): slightly slanted outwards, with a little foot
  for (const s of [-1, 1]) {
    for (let y = cy + 1; y < h - 1; y++) {
      const off = Math.floor((y - cy - 1) / 4);
      const x = s < 0 ? 3 - off : w - 4 + off;
      set(x - 1, y, 'o'); set(x, y, 'L'); set(x + 1, y, 'o');
    }
    const fx = s < 0 ? 3 - Math.floor((h - 2 - cy - 1) / 4) : w - 4 + Math.floor((h - 2 - cy - 1) / 4);
    for (let x = fx - 2; x <= fx + 2; x++) set(x, h - 1, 'o');
  }
  const inE = (x, y, A, B, X, Y) => ((x + 0.5 - X) / A) ** 2 + ((y + 0.5 - Y) / B) ** 2 <= 1;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    if (!inE(x, y, a, b, cx, cy)) continue;
    const edge = !inE(x + 1, y, a, b, cx, cy) || !inE(x - 1, y, a, b, cx, cy) || !inE(x, y + 1, a, b, cx, cy) || !inE(x, y - 1, a, b, cx, cy);
    if (edge) { g[y][x] = 'o'; continue; }
    const d = ((x + 0.5 - cx) / a) ** 2 + ((y + 0.5 - cy) / b) ** 2;
    g[y][x] = d > 0.5 ? (y < cy ? 'H' : 'R') : 'M';
  }
  if (pressed) {   // the mat dips under her feet
    const X = cx, Y = cy + 2.5, A = 9, B = 3.2;
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
      if (!inE(x, y, A, B, X, Y) || y < cy) continue;
      const edge = !inE(x, y + 1, A, B, X, Y) || !inE(x + 1, y, A, B, X, Y) || !inE(x - 1, y, A, B, X, Y);
      g[y][x] = edge ? 'o' : 'M';
    }
  }
  return { pal: { H: '8DB0D6', R: '5E7FA6', M: '2E3442', L: '4A5A70' }, rows: g.map(r => r.join('')) };
}
P.tramp = trampoline(false);
P.tramp_press = trampoline(true);

// ---- basket hoop fixed on the LEFT wall (mirrored in the app for the right wall) ----
(function () {
  const w = 22, h = 26, g = Array.from({ length: h }, () => Array(w).fill('.'));
  const set = (x, y, c) => { if (y >= 0 && y < h && x >= 0 && x < w) g[y][x] = c; };
  // backboard: white plank against the wall, red frame
  for (let y = 0; y < 18; y++) for (let x = 0; x < 5; x++) {
    const edge = x === 0 || x === 4 || y === 0 || y === 17;
    set(x, y, edge ? 'o' : (x === 2 && y >= 6 && y <= 11 ? 'r' : (y === 6 || y === 11) && x > 0 && x < 4 ? 'r' : 'W'));
  }
  // bracket
  for (let x = 5; x < 7; x++) { set(x, 12, 'o'); set(x, 13, 'G'); set(x, 14, 'o'); }
  // net (drawn before the ring)
  const top = 14, bot = 24;
  for (let y = top; y <= bot; y++) {
    const k = (y - top) / (bot - top), l = Math.round(7 + 3 * k), r = Math.round(20 - 3 * k);
    for (let x = l; x <= r; x++) if (x === l || x === r || y === bot) set(x, y, 'n'); else if ((x + y) % 3 === 0 || (x - y + 30) % 3 === 0) set(x, y, 'N');
  }
  // ring: orange ellipse sticking out of the board
  const X = 13.5, Y = 13, A = 7, B = 1.8;
  for (let y = 10; y <= 16; y++) for (let x = 5; x < w; x++) {
    const d = ((x + 0.5 - X) / A) ** 2 + ((y + 0.5 - Y) / B) ** 2;
    if (d <= 1.25 && d >= 0.45) set(x, y, y < Y ? 'q' : 'O');
  }
  P.hoop = { pal: { W: 'F7F7F2', r: 'D8343F', G: '8A97AA', N: 'E6EBF0', n: '9AA6B5', O: 'E8873A', q: 'B85E22' }, rows: g.map(r => r.join('')) };
})();

// ---- round shower head (handle up right, dome, little holes) ----
P.douche = { pal: { G: '9AA6B5', H: 'D6DDE6', B: '6EC1F0' }, rows: [
  '..............oo',
  '.............oHo',
  '............oHGo',
  '...........oHGo.',
  '..........oHGo..',
  '......oooHGo....',
  '....ooHHHHGoo...',
  '...oHHHHHHHHGo..',
  '..oHHHHHHHHHHGo.',
  '..oGGGGGGGGGGGo.',
  '...oBoBoBoBoBo..',
  '....o.o.o.o.o...'] };
P.wdot = { pal: { B: '8FD3F4' }, rows: ['B'] };
P.wdot2 = { pal: { B: '6EC1F0' }, rows: ['B', 'B'] };
// sparkles when she is all clean
P.spark = { pal: { W: 'FFFFFF', Y: 'FFE27A' }, rows: ['..o..', '.oWo.', 'oWYWo', '.oWo.', '..o..'] };
P.spark2 = { pal: { W: 'FFFFFF' }, rows: ['.o.', 'oWo', '.o.'] };

// ---- menu icons ----
// Jouer: a game pad
P.m_play = { pal: { G: 'C7CED8', K: '4A5160', R: 'E0574A', B: '4F8FD8' }, rows: [
  '..ooooooooo..', '.oGGGGGGGGGo.', 'oGGKGGGGGRGGo', 'oGKKKGGGGGBGo', 'oGGKGGGGGGGGo', 'oGGGGoooGGGGo', '.oGGo...oGGo.', '..oo.....oo..'] };
// Soins / nettoyer: a little rubber duck
P.m_care = { pal: { Y: 'F6D55C', y: 'E0B23A', O: 'E8873A', K: '2A2A33' }, rows: [
  '....oooo....', '...oYYYYo...', '...oYYKYooo.', '...oYYYYoOOo', '....oYYYoooo', '.oo..oYYYo..', 'oYYoooYYYYo.', 'oYYYYYYYYYYo', '.oyYYYYYYyyo', '..oooooooo..'] };
P.m_tramp = { pal: { H: '8DB0D6', M: '2E3442', L: '4A5A70' }, rows: [
  '..ooooooo..', '.oHMMMMMHo.', 'oHMMMMMMMHo', '.ooooooooo.', '.oLo...oLo.', 'oLo.....oLo', 'oo.......oo'] };
P.m_hoop = { pal: { O: 'E8873A', N: 'E6EBF0' }, rows: ['.ooooooooo.', 'oOOOOOOOOOo', '.oNoNoNoNo.', '..NoNoNoN..', '..oNoNoNo..', '...NoNoN...', '...ooooo...'] };
// alternatives shown on the proposals board
P.alt_dice = { pal: { W: 'F7F7F2', G: 'C9D3DA', K: '2A2A33' }, rows: ['.ooooooo.', 'oWWWWWWWo', 'oWKWWWWWo', 'oWWWWWWWo', 'oWWWKWWWo', 'oWWWWWWWo', 'oWWWWWKWo', 'oGWWWWWGo', '.ooooooo.'] };
P.alt_soap = { pal: { W: 'FFFFFF', P: 'F7B6CF', p: 'E07FA6' }, rows: ['.....oo....', '....oWWo.o.', '....oWWooWo', '..o..oo..o.', '.oWo.......', '..o........', '.oooooooo..', 'oPPPPPPPPo.', 'oPWPPPPPPo.', 'oppppppppo.', '.oooooooo..'] };
P.alt_heart = { pal: { R: 'E0574A', W: 'FFFFFF' }, rows: ['.ooo...ooo.', 'oRRRo.oRRRo', 'oRRRRoRRRRo', 'oRRRRWRRRRo', 'oRRRWWWRRRo', '.oRRRWRRRo.', '..oRRRRRo..', '...oRRRo...', '....oRo....', '.....o.....'] };

module.exports = P;
