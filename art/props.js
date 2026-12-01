// Toys and menu icons for the Tamagotchi update: trampoline (K1), basket hoop, round shower head,
// sparkles, new "play" / "care" icons. Returns { name: { pal, rows } } like EXTRA_OVER.
const P = {};

// ---- trampoline K1: round, seen slightly from the front, two legs (left and right) joined to the rim ----
function trampoline(pressed) {
  const w = 70, h = 19, a = 33, b = 6, cx = 35, cy = 7;
  const g = Array.from({ length: h }, () => Array(w).fill('.'));
  const set = (x, y, c) => { if (y >= 0 && y < h && x >= 0 && x < w) g[y][x] = c; };
  // legs first (the rim covers their top): slightly slanted outwards, with a little foot
  for (const s of [-1, 1]) {
    for (let y = cy + 1; y < h - 1; y++) {
      const off = Math.floor((y - cy - 1) / 4);
      const x = s < 0 ? 6 - off : w - 7 + off;
      set(x - 1, y, 'o'); set(x, y, 'L'); set(x + 1, y, 'o');
    }
    const fx = s < 0 ? 6 - Math.floor((h - 2 - cy - 1) / 4) : w - 7 + Math.floor((h - 2 - cy - 1) / 4);
    for (let x = fx - 2; x <= fx + 2; x++) set(x, h - 1, 'o');
  }
  const inE = (x, y, A, B, X, Y) => ((x + 0.5 - X) / A) ** 2 + ((y + 0.5 - Y) / B) ** 2 <= 1;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    if (!inE(x, y, a, b, cx, cy)) continue;
    const edge = !inE(x + 1, y, a, b, cx, cy) || !inE(x - 1, y, a, b, cx, cy) || !inE(x, y + 1, a, b, cx, cy) || !inE(x, y - 1, a, b, cx, cy);
    if (edge) { g[y][x] = 'o'; continue; }
    const d = ((x + 0.5 - cx) / a) ** 2 + ((y + 0.5 - cy) / b) ** 2;
    g[y][x] = d > 0.62 ? (y < cy ? 'H' : 'R') : 'M';
  }
  if (pressed) {   // the mat dips under her feet
    const X = cx, Y = cy + 3, A = 16, B = 4;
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

// ---- big basket hoop on the LEFT wall (mirrored in the app for the right wall), in two layers ----
// hoop_back: board + bracket + whole ring + net (drawn behind her); hoop_front: front of the ring + net (in front of her)
(function () {
  const w = 64, h = 56;
  const mk = () => Array.from({ length: h }, () => Array(w).fill('.'));
  const back = mk(), front = mk();
  const set = (g, x, y, c) => { if (y >= 0 && y < h && x >= 0 && x < w) g[y][x] = c; };
  // backboard: white plank against the wall, red square
  for (let y = 0; y < 38; y++) for (let x = 0; x < 6; x++) {
    const edge = x === 0 || x === 5 || y === 0 || y === 37;
    const red = (x === 2 || x === 3) && y >= 18 && y <= 30 || (y === 18 || y === 30) && x >= 1 && x <= 4;
    set(back, x, y, edge ? 'o' : red ? 'r' : 'W');
  }
  for (let x = 6; x < 10; x++) { set(back, x, 30, 'o'); set(back, x, 31, 'G'); set(back, x, 32, 'G'); set(back, x, 33, 'o'); }
  // net: diamond mesh hanging from the ring, narrower at the bottom
  const top = 33, bot = 52;
  for (let y = top; y <= bot; y++) {
    const k = (y - top) / (bot - top), l = Math.round(13 + 6 * k), r = Math.round(59 - 6 * k);
    for (let x = l; x <= r; x++) {
      let c = null;
      if (x === l || x === r || y === bot) c = 'n';
      else if ((x + y) % 6 === 0 || (x - y + 66) % 6 === 0) c = "N";
      if (c) { set(back, x, y, c); set(front, x, y, c); }
    }
  }
  // ring: orange ellipse
  const X = 36, Y = 31.5, A = 26, B = 3.6;
  for (let y = 25; y <= 38; y++) for (let x = 8; x < w; x++) {
    const d = ((x + 0.5 - X) / A) ** 2 + ((y + 0.5 - Y) / B) ** 2;
    if (d <= 1.3 && d >= 0.62) { const c = y < Y ? 'q' : 'O'; set(back, x, y, c); if (y >= Y) set(front, x, y, c); }
  }
  const pal = { W: 'F7F7F2', r: 'D8343F', G: '8A97AA', N: 'D2D9E1', n: '9AA6B5', O: 'E8873A', q: 'B85E22' };
  P.hoop_back = { pal, rows: back.map(r => r.join('')) };
  P.hoop_front = { pal, rows: front.map(r => r.join('')) };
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
P.g_joy = { pal: { Y: 'F6D55C', K: '2A2A33', P: 'F08CB0' }, rows: ['..ooooo..', '.oYYYYYo.', 'oYYKYKYYo', 'oYYYYYYYo', 'oPKYYYKPo', 'oYYKKKYYo', '.oYYYYYo.', '..ooooo..'] };
P.g_soap = { pal: { B: 'BFE6F7', W: 'FFFFFF' }, rows: ['.....ooo.', '....oWBBo', '....oBBBo', '.ooo.ooo.', 'oWBBo....', 'oBBBo.oo.', 'oBBBooWBo', '.ooo.oBBo', '......oo.'] };
// alternatives shown on the proposals board
P.alt_dice = { pal: { W: 'F7F7F2', G: 'C9D3DA', K: '2A2A33' }, rows: ['.ooooooo.', 'oWWWWWWWo', 'oWKWWWWWo', 'oWWWWWWWo', 'oWWWKWWWo', 'oWWWWWWWo', 'oWWWWWKWo', 'oGWWWWWGo', '.ooooooo.'] };
P.alt_soap = { pal: { W: 'FFFFFF', P: 'F7B6CF', p: 'E07FA6' }, rows: ['.....oo....', '....oWWo.o.', '....oWWooWo', '..o..oo..o.', '.oWo.......', '..o........', '.oooooooo..', 'oPPPPPPPPo.', 'oPWPPPPPPo.', 'oppppppppo.', '.oooooooo..'] };
P.alt_heart = { pal: { R: 'E0574A', W: 'FFFFFF' }, rows: ['.ooo...ooo.', 'oRRRo.oRRRo', 'oRRRRoRRRRo', 'oRRRRWRRRRo', 'oRRRWWWRRRo', '.oRRRWRRRo.', '..oRRRRRo..', '...oRRRo...', '....oRo....', '.....o.....'] };

// thought-bubble icons: a glass of water, a bed; little dots when she thinks without a known tool
P.ic_water = { pal: { W: 'E8F4FA', B: '6EC1F0', b: '4FA8D8' }, rows: ['.........o.', 'o.....o.oBo', 'oW...Wo.oBo', 'oBBBBBo..o.', 'oBbBBBo....', 'oBBBBBo....', '.oBBBo.....', '.ooooo.....'] };
P.ic_bed = { pal: { K: 'A0703E', W: 'F7F7F2', B: '4F8FD8' }, rows: ['oo...........', 'oKo..........', 'oKoooooooooo.', 'oKoWWoBBBBBBo', 'oKoWWoBBBBBBo', 'oKooooooooooo', 'oKo.......oKo', 'ooo.......ooo'] };
P.tdot = { pal: { D: '5A5A6A' }, rows: ['DD', 'DD'] };

P.cane = { pal: { N: 'A0703E', K: '6E4A26' }, rows: ['.oooo.', 'oNNNNo', 'oNooNo', 'oNo.oo', 'oNo...', 'oNo...', 'oNo...', 'oNo...', 'oNo...', 'oNo...', 'oNo...', 'oNo...', 'oNo...', 'oNo...', 'oNo...', 'oKo...', '.o....'] };

P.mush = { pal: { R: 'D8343F', W: 'F4F4EE' }, rows: ['..oooooo..', '.oRRWRRRo.', 'oRWRRRRWRo', 'oRRRRWRRRo', '.oooooooo.', '...oWWo...', '...oWWo...', '..oooooo..'] };
P.douche_gold = { pal: { G: 'C9952B', H: 'F2C94C', B: '6EC1F0' }, rows: P.douche.rows };

module.exports = P;

// ---- mouse cursors: open hand (to take / pet) and closed hand (holding) ----
(function () {
  function hand(closed) {
    const W = 18, H = 18, g = Array.from({ length: H }, () => Array(W).fill('.'));
    const on = (x, y) => { if (x >= 0 && y >= 0 && x < W && y < H) g[y][x] = 'W'; };
    const rect = (x0, y0, x1, y1) => { for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) on(x, y); };
    if (!closed) {
      rect(3, 5, 4, 10); rect(6, 2, 7, 10); rect(9, 2, 10, 10); rect(12, 5, 13, 10);   // four fingers
      rect(1, 9, 2, 11); on(2, 12);                                                     // thumb
      rect(3, 10, 13, 14); rect(4, 15, 12, 15);                                         // palm
    } else {
      rect(4, 6, 13, 14); rect(5, 15, 12, 15);                                          // fist
      rect(4, 5, 5, 5); rect(7, 5, 8, 5); rect(10, 5, 11, 5); rect(13, 6, 13, 6);       // knuckles
      rect(2, 9, 3, 11);                                                                // thumb
    }
    // outline around the white
    const out = g.map(r => r.slice());
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
      if (g[y][x] !== '.') continue;
      if ([[1, 0], [-1, 0], [0, 1], [0, -1]].some(([dx, dy]) => g[y + dy] && g[y + dy][x + dx] === 'W')) out[y][x] = 'o';
    }
    if (closed) for (const x of [6, 9, 12]) out[6][x] = 'o';                            // lines between the folded fingers
    // a bit of shade on the right / bottom
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (out[y][x] === 'W' && (out[y][x + 1] === 'o' || (out[y + 1] && out[y + 1][x] === 'o')) && y > 8) out[y][x] = 'G';
    return { pal: { W: 'FFFFFF', G: 'D9DEE4' }, rows: out.map(r => r.join('')) };
  }
  P.cur_open = hand(false);
  P.cur_grab = hand(true);
})();
