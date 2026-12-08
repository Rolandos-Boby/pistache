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


// ---- bigger thought bubble (icons up to 15x9 fit nicely in the middle) ----
(function () {
  const W = 21, H = 15, g = Array.from({ length: H }, () => Array(W).fill('.'));
  const inside = (x, y) => {
    const px = x + 0.5, py = y + 0.5;
    if (Math.pow(Math.abs((px - 10.5) / 10.4), 2.6) + Math.pow(Math.abs((py - 8.2) / 6.6), 2.6) <= 1) return true;
    return Math.hypot(px - 7, py - 3.4) <= 3.2 || Math.hypot(px - 13.5, py - 3) <= 3.5;
  };
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    if (!inside(x, y)) continue;
    const edge = !inside(x + 1, y) || !inside(x - 1, y) || !inside(x, y + 1) || !inside(x, y - 1);
    g[y][x] = edge ? 'o' : (y >= H - 3 ? 'G' : 'W');
  }
  P.bubble2 = { pal: { W: 'FFFFFF', G: 'DDE6EC' }, rows: g.map(r => r.join('')) };
})();
// clearer icons: a glass of water with a big drop, a little bed
P.ic_water = { pal: { W: 'E8F4FA', B: '6EC1F0', b: '4FA8D8' }, rows: [
  '..........o..', '.........oBo.', 'ooooooo.oBBBo', 'oW...Wo.oBbBo', 'oBBBBBo..ooo.', 'oBbBBBo......', 'oBBBBBo......', '.oBBBo.......', '.ooooo.......'] };
P.ic_bed = { pal: { K: 'A0703E', W: 'F7F7F2', B: '4F8FD8' }, rows: [
  'ooo.........', 'oKo.........', 'oKo.........', 'oKoWWoooooo.', 'oKoWWoBBBBBo', 'oKooooooooKo', 'oKKKKKKKKKKo', 'oKo......oKo', 'ooo......ooo'] };
// shop: a big gold coin with the euro sign
P.m_shop = { pal: { Y: 'F2C94C', O: 'C9952B', W: 'FFF6C8', K: '8A5A1A' }, rows: [
  '...ooooo...', '..oYYYYYo..', '.oYYKKKYYo.', 'oYYKYYYOYYo', 'oYKKKKYYYYo', 'oYYKYYYYYYo', 'oYKKKKYYYYo', 'oYYKYYYOYYo', '.oYYKKKYYo.', '..oYYYYYo..', '...ooooo...'] };
// balls with a real style (validated board Y)
P.ball_beach = { pal: { R: 'E0574A', W: 'F4F4EE', B: '4F8FD8', Y: 'F2C94C', G: '8ED15A' }, rows: ['...oooo...', '.ooRRWWoo.', '.oRRRWWWo.', 'oBBRRWWYYo', 'oBBBWWYYYo', 'oBBBGGYYYo', 'oBBGGGGYYo', '.oGGGGGGo.', '.ooGGGGoo.', '...oooo...'] };
P.ball_tennis = { pal: { Y: 'D4E157', W: 'F4F4EE' }, rows: ['...oooo...', '.ooYYYYoo.', '.oWWYYYYo.', 'oYYWWYYYYo', 'oYYYYWYYYo', 'oYYYYWYYYo', 'oYYYWWYYYo', '.oYWWYYYo.', '.ooYYYYoo.', '...oooo...'] };
P.ball_basket = { pal: { O: 'E8873A', k: '6E3A1A' }, rows: ['...oooo...', '.ooOOkOoo.', '.oOOOkOOo.', 'okOOOkOOko', 'oOkkkkkkOo', 'oOOOOkOOOo', 'okOOOkOOko', '.oOOOkOOo.', '.ooOOkOoo.', '...oooo...'] };
P.ball_foot = { pal: { W: 'F4F4EE', K: '2A2A33' }, rows: ['...oooo...', '.ooWWWWoo.', '.oWWKKWWo.', 'oWKWKKWKWo', 'oWWWWWWWWo', 'oKWWKKWWKo', 'oWWKKKKWWo', '.oWWKKWWo.', '.ooWWWWoo.', '...oooo...'] };
P.ball_star = { pal: { P: 'B38CE0', Y: 'F6D55C', W: 'FFFFFF' }, rows: ['...oooo...', '.ooPPPPoo.', '.oPPYPPPo.', 'oPPYYYPPWo', 'oPYYYYYPPo', 'oPPYYYPPPo', 'oPPYPYPPPo', '.oWPPPPPo.', '.ooPPPPoo.', '...oooo...'] };
P.ball_frog = { pal: { G: '7BC043', W: 'FFFFFF', K: '2A2A33' }, rows: ['..oo..oo..', '.oGGooGGo.', 'oGWKGGWKGo', 'oGGGGGGGGo', 'oGGGGGGGGo', 'oGoGGGGoGo', 'oGGooooGGo', '.oGGGGGGo.', '.ooGGGGoo.', '...oooo...'] };
// thick scarves right under the mouth (validated board T), drawn by the app
function scarfRows(c, stripe) {
  const sh = (h, d) => { const n = parseInt(h, 16), r = n >> 16, g = n >> 8 & 255, b = n & 255, f = v => Math.max(0, Math.min(255, Math.round(v * (1 - d)))); return ((f(r) << 16) | (f(g) << 8) | f(b)).toString(16).padStart(6, '0').toUpperCase(); };
  const g = Array.from({ length: 14 }, () => Array(34).fill('.'));
  const body = (x, y) => { const k = stripe && Math.floor(x / 3) % 2 === 0 ? 'S' : 'C'; return y === 1 ? 'L' : (x % 4 === 2 ? 'D' : k); };
  for (let x = 1; x < 33; x++) { g[0][x] = 'o'; for (let y = 1; y <= 4; y++) g[y][x] = body(x, y); g[5][x] = 'o'; }
  for (const y of [1, 2, 3, 4]) { g[y][0] = 'o'; g[y][33] = 'o'; }
  for (let y = 4; y < 14; y++) for (let x = 21; x < 28; x++) { const edge = x === 21 || x === 27 || y === 13 || (x === 24 && y > 6); g[y][x] = edge ? 'o' : body(x, y); }
  for (let x = 22; x < 27; x += 2) g[12][x] = 'F';
  return { pal: { C: c, D: sh(c, 0.18), L: sh(c, -0.15), S: stripe || c, F: 'F4F4EE' }, rows: g.map(r => r.join('')) };
}
P.scarf_red = scarfRows('D8343F'); P.scarf_blue = scarfRows('4F8FD8'); P.scarf_yellow = scarfRows('F2C94C'); P.scarf_green = scarfRows('2F7A4A'); P.scarf_stripe = scarfRows('D8343F', 'F4F4EE');
// bows (validated colours)
const bow = c => ({ pal: { C: c, K: c }, rows: ['.oo...oo.', 'oCCo.oCCo', 'oCCCoCCCo', 'oCCooCCCo', 'oCCCoCCCo', 'oCCo.oCCo', '.oo...oo.'] });
P.bow_pink = bow('F08CB0'); P.bow_red = bow('D8343F'); P.bow_blue = bow('6EC1F0'); P.bow_yellow = bow('F2C94C'); P.bow_violet = bow('B38CE0');
// water jet nozzle
P.jet = { pal: { G: '5FAE3A', g: '3E7F2A', B: '6EC1F0' }, rows: ['oo..........', 'oGo.........', 'oGGooooooo..', 'oGGGGGGGGGoo', 'ogggggggggBo', 'oGGooooooo..', 'oGo.........', 'oo..........'] };


// ---- decorations (validated boards Z2 / Z3): little tufts she stands behind, round poufs she sinks into ----
function tuftRows(n, flowers) {
  const W = n * 2 + 3, H = 10, g = Array.from({ length: H }, () => Array(W).fill('.'));
  for (let i = 0; i < n; i++) {
    const t = n === 1 ? 0 : i / (n - 1), mid = 1 - Math.abs(t - 0.5) * 2, h = 4 + Math.round(mid * 5);
    const x = 1 + i * 2, lean = t < 0.4 ? -1 : t > 0.6 ? 1 : 0, c = i % 2 ? 'G' : 'L';
    for (let y = H - h; y < H; y++) { const xx = x + (y < H - h + 2 ? lean : 0); g[y][xx] = y === H - h ? 'T' : c; }
  }
  for (let x = 0; x < W; x++) if (g[H - 1][x] !== '.') g[H - 1][x] = 'D';
  if (flowers) for (const fx of [2, Math.floor(W / 2), W - 3]) { const y = 1 + (fx % 3); g[y][fx] = 'P'; g[y + 1][fx] = 'Y'; if (fx > 0) g[y][fx - 1] = 'P'; if (fx < W - 1) g[y][fx + 1] = 'P'; }
  return { pal: { G: '5FAE3A', L: '8ED15A', T: '7BC043', D: '4E9A3C', P: 'F08CB0', Y: 'F6D55C' }, rows: g.map(r => r.join('')) };
}
P.deco_grass = tuftRows(7, false);
P.deco_flowers = tuftRows(6, true);
P.deco_mushred = { pal: { R: 'D8343F', W: 'F4F4EE' }, rows: ['..oooooo..', '.oRRWRRRo.', 'oRWRRRRWRo', 'oRRRRWRRRo', '.oooooooo.', '...oWWo...', '...oWWo...', '..oooooo..'] };
P.deco_mushyellow = { pal: { R: 'F2C94C', W: 'FFF6C8' }, rows: ['..oooooo..', '.oRRWRRRo.', 'oRWRRRRWRo', 'oRRRRWRRRo', '.oooooooo.', '...oWWo...', '...oWWo...', '..oooooo..'] };
P.deco_pebbles = { pal: { S: 'A9B4C2', s: 'D3DAE3' }, rows: ['..ooo.......', '.oSsSo.ooo..', 'oSSSSSoSsSo.', '.ooooo.ooooo'] };
// poufs: back (behind her) and front (the rim passing in front of her, with a dark line)
function poufRows(c, pattern, c2, front) {
  const hx = h => parseInt(h, 16), mk = (n) => n.toString(16).padStart(6, '0').toUpperCase();
  const sh = (h, d) => { const n = hx(h), f = v => Math.max(0, Math.min(255, Math.round(v * (1 - d)))); return mk((f(n >> 16) << 16) | (f(n >> 8 & 255) << 8) | f(n & 255)); };
  const W = 46, H = 22, g = Array.from({ length: H }, () => Array(W).fill('.'));
  const inside = (x, y) => { const u = (x + 0.5 - 23) / 22.5, v = (y + 0.5 - 11.5) / 10.5; return Math.pow(Math.abs(u), 2.4) + Math.pow(Math.abs(v), 2.2) <= 1 && y >= 1 + 4 * (1 - u * u); };
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    if (!inside(x, y) || (front && y < 9)) continue;
    const edge = !inside(x + 1, y) || !inside(x - 1, y) || !inside(x, y + 1) || !inside(x, y - 1);
    let v = edge ? 'o' : (y > H - 5 ? 'D' : y < 8 ? 'L' : 'C');
    if (!edge) {
      if (pattern === 'dots' && (x * 3 + y * 5) % 11 === 0) v = 'X';
      if (pattern === 'stripes' && Math.floor((x + y * 0.5) / 4) % 2 === 0 && y > 6) v = 'X';
      if (pattern === 'stars' && ((x === 12 && y === 13) || (x === 33 && y === 11) || (x === 22 && y === 16))) v = 'X';
      if ((x === 15 || x === 31) && y > 9 && y < H - 3 && (y % 3 !== 0)) v = 'D';
    }
    g[y][x] = v;
  }
  if (front) for (let x = 8; x < W - 8; x++) for (let y = 8; y < 13; y++) if (g[y + 1] && g[y + 1][x] !== '.' && g[y][x] === '.') { g[y][x] = 'o'; break; }
  return { pal: { C: c, D: sh(c, 0.15), L: sh(c, -0.12), X: c2 }, rows: g.map(r => r.join('')) };
}
const POUFS = { plain: ['5FA8E8', 'none', '5FA8E8'], blue: ['6EC1F0', 'dots', 'FFFFFF'], pink: ['F08CB0', 'stripes', 'FBD3E3'], violet: ['8E6FD0', 'stars', 'F6D55C'], yellow: ['F2C94C', 'dots', 'FFFFFF'], green: ['8ED15A', 'stripes', 'D8F5DC'], red: ['E0574A', 'stars', 'F6D55C'] };
for (const [k, [c, pat, c2]] of Object.entries(POUFS)) { P['pouf_' + k] = poufRows(c, pat, c2, false); P['poufF_' + k] = poufRows(c, pat, c2, true); }
// toys: soap bubbles (and the wand), frisbee
P.wand = { pal: { K: 'A0703E', B: 'BFE6F7' }, rows: ['..ooo..', '.oBBBo.', 'oB...Bo', 'oB...Bo', '.oBBBo.', '..oKo..', '..oKo..', '..oKo..', '..oKo..', '..ooo..'] };
P.sbub1 = { pal: { B: 'BFE6F7', W: 'FFFFFF' }, rows: ['.BB.', 'BW.B', 'B..B', '.BB.'] };
P.sbub2 = { pal: { B: 'BFE6F7', W: 'FFFFFF', P: 'F7D6EA' }, rows: ['..BBB..', '.BW..B.', 'BW....B', 'B.....P', 'B....PB', '.B..PB.', '..BBB..'] };
P.sbub3 = { pal: { B: 'BFE6F7', W: 'FFFFFF', P: 'F7D6EA' }, rows: ['...BBBB...', '..BWW..B..', '.BW.....B.', 'BW.......B', 'B........B', 'B.......PB', 'B......P.B', '.B....PP.B', '..B.PP..B.', '...BBBB...'] };
P.spop = { pal: { B: 'BFE6F7' }, rows: ['B.B.B', '.....', 'B...B', '.....', 'B.B.B'] };
P.frisbee0 = { pal: { P: 'B38CE0', W: 'D9C8F2' }, rows: ['...oooooo...', '.ooPPPPPPoo.', 'oPPPWWWWPPPo', '.ooPPPPPPoo.', '...oooooo...'] };
P.frisbee1 = { pal: { P: 'B38CE0', W: 'D9C8F2' }, rows: ['............', '..oooooooo..', 'ooPPWWWWPPoo', '..oooooooo..', '............'] };

// ---- rare visitors (validated board R), 2 frames each ----
P.vis_snail0 = { pal: { S: 'C28E5C', s: 'E6BD5D', B: 'D9C7A7' }, rows: ['....ooo....', '...oSSSo...', '..oSsSSSo..', '..oSSsSSo..', 'o.oSSSSSo..', 'oo.ooooo...', 'oBBBBBBBBo.', '.oooooooo..'] };
P.vis_snail1 = { pal: { S: 'C28E5C', s: 'E6BD5D', B: 'D9C7A7' }, rows: ['....ooo....', '...oSSSo...', '..oSSsSSo..', '..oSsSSSo..', '.o.oSSSSSo.', '.oo.ooooo..', '.oBBBBBBBBo', '..oooooooo.'] };
P.vis_lady0 = { pal: { R: 'D8343F', K: '2A2A33' }, rows: ['..ooooo..', '.oRRKRRo.', 'oRKRKRKRo', 'oRRRKRRRo', '.ooooooo.', 'o.o...o.o'] };
P.vis_lady1 = { pal: { R: 'D8343F', K: '2A2A33' }, rows: ['..ooooo..', '.oRRKRRo.', 'oRKRKRKRo', 'oRRRKRRRo', '.ooooooo.', '.o.o.o.o.'] };
P.vis_butter0 = { pal: { P: 'B38CE0', Y: 'F6D55C' }, rows: ['oo.....oo', 'oPPo.oPPo', 'oPYPoPYPo', '.oPPoPPo.', '..oPoPo..', '...ooo...'] };
P.vis_butter1 = { pal: { P: 'B38CE0', Y: 'F6D55C' }, rows: ['.........', '..o...o..', '.oPPoPPo.', 'oPYPoPYPo', '.oPPoPPo.', '...ooo...'] };
P.vis_cricket0 = { pal: { g: '6E8F3A', G: '8EAF4A' }, rows: ['.........oo', '..ooooooogo', '.oggggggggo', 'oggGGGGGgo.', '.oooooooooo', 'o.o.....o.o'] };
P.vis_cricket1 = { pal: { g: '6E8F3A', G: '8EAF4A' }, rows: ['..........o', '..oooooooo.', '.oggggggggo', 'oggGGGGGgo.', '.oooooooooo', '.o.o...o.o.'] };

// ---- headphones (when she listens to you talking to Claude): band over the head, big cups on her "ears", a little mic ----
(function () {
  const W = 40, H = 26, g = Array.from({ length: H }, () => Array(W).fill('.'));
  const set = (x, y, c) => { if (x >= 0 && y >= 0 && x < W && y < H) g[y][x] = c; };
  for (let x = 5; x <= 34; x++) { const y = Math.round(3 + Math.pow((x - 19.5) / 15, 2) * 7); set(x, y - 1, 'o'); set(x, y, 'K'); set(x, y + 1, x % 5 === 0 ? 'H' : 'K'); set(x, y + 2, 'o'); }
  for (const cx of [3, 36]) for (let y = 8; y <= 19; y++) for (let x = cx - 3; x <= cx + 3; x++) {
    const edge = x === cx - 3 || x === cx + 3 || y === 8 || y === 19;
    const inner = cx < 20 ? x === cx + 2 : x === cx - 2;
    set(x, y, edge ? 'o' : inner ? 'C' : (y === 10 || y === 17 ? 'R' : (x === cx && y > 11 && y < 16 ? 'H' : 'K')));
  }
  // mic boom from the left cup toward her mouth
  const boom = [[3, 20], [4, 21], [5, 22], [6, 22], [7, 23], [8, 23], [9, 23], [10, 23]];
  for (const [x, y] of boom) { set(x, y, 'K'); set(x, y + 1, 'o'); }
  for (let y = 21; y <= 24; y++) for (let x = 11; x <= 13; x++) set(x, y, (x === 11 || x === 13 || y === 21 || y === 24) ? 'o' : 'M');
  P.headset = { pal: { K: '2A2A33', H: '5A6070', C: '8A93A3', R: 'E0574A', M: '4A5160' }, rows: g.map(r => r.join('')) };
})();

P.m_tub = { pal: { B: '4F8FD8', b: '2F5FA8', W: '7CC8F0', w: 'E8F7FF' }, rows: ['.ooooooooooo.', 'oWwWWwWWwWWWo', 'obWWWWWWWWWbo', '.oBBBBBBBBBo.', '.oBBBBBBBBBo.', '..oBBBBBBBo..', '...ooooooo...'] };

// ---- work tools: camera (screenshot), typewriter (text from the screen), menu icons
P.tool_cam = { pal: { b: '3B3A48', g: '6D6C7E', l: '6EC1F0', w: 'FFFFFF', f: 'F0C43C' }, rows: ['...oooo.....', 'oooffffooooo', 'obbbbbbbbbbo', 'obgggooogggo', 'obggolwlogbo', 'obggollloggo', 'obggolllogbo', 'obgggooogggo', 'obbbbbbbbbbo', 'oooooooooooo'] };
P.tool_type = { pal: { b: '3B6E8F', d: '2A5470', w: 'FFFDF4', k: '8A8798' }, rows: [
  '.....oooooooooo.....',
  '.....owwwwwwwwo.....',
  '.....owkkwkkkwo.....',
  '.....owwwwwwwwo.....',
  '..oooooooooooooooo..',
  '.obbbbbbbbbbbbbbbbo.',
  'obbbbbbbbbbbbbbbbbbo',
  'obwkwkwkwkwkwkwkwkbo',
  'obbwkwkwkwkwkwkwkbbo',
  'odddddwwwwwwwwdddddo',
  'oooooooooooooooooooo'] };
P.tool_text = { pal: { t: '2F6B3A' }, rows: ['oooooooooo', 'otttttttto', 'oto.tt.oto', 'o..otto..o', '...otto...', '...otto...', '...otto...', '..otttto..', '..oooooo..'] };
P.tool_pick = { pal: { g: 'BFE6F7', r: 'E8707A', w: 'FFFFFF' }, rows: ['.......ooo', '......orro', '.....orrro', '....ooroo.', '...owgo...', '..owgo....', '.owgo.....', 'owgo......', 'ooo.......'] };
P.tool_keys = { pal: { w: 'FFFDF4', g: 'C9BC8E' }, rows: ['ooooo.ooooo', 'owwwo.owwwo', 'owgwo.owgwo', 'owwwo.owwwo', 'ooooo.ooooo', '...........', 'ooooooooooo', 'owwwwwwwwwo', 'ooooooooooo'] };
P.tool_swatch = { pal: { a: 'E0574A', b: 'F0C43C', c: '6EC1F0', d: '9B6BD6' }, rows: ['ooooooooo', 'oaaaobbbo', 'oaaaobbbo', 'oaaaobbbo', 'ooooooooo', 'occcodddo', 'occcodddo', 'occcodddo', 'ooooooooo'] };
P.tool_anger = { pal: { r: 'E0402E' }, rows: ['.rr.rr.', 'r.r.r.r', 'rr...rr', '.......', 'rr...rr', 'r.r.r.r', '.rr.rr.'] };
P.tool_paw = { pal: { g: '95D150', d: '4E9A3C' }, rows: ['.ooo.', 'oggdo', 'ogggo', '.ooo.'] };

P.tool_sign = { pal: { y: "F0C43C", r: "E0402E", b: "8A5A2B" }, rows: ["ooooooooooo", "oyyyyrryyyo", "oyyyyrryyyo", "oyyyyrryyyo", "oyyyyrryyyo", "oyyyyyyyyyo", "oyyyyrryyyo", "ooooooooooo", "....obbo...", "....obbo...", "....obbo...", "....oooo..."] };
P.tool_clip = { pal: { g: "BFC3CC", b: "B07A44", w: "FFFDF4", k: "8A8798" }, rows: ["...oooo...", ".ooggggoo.", "obbbbbbbbo", "obwwwwwwbo", "obwkkkkwbo", "obwwwwwwbo", "obwkkkwwbo", "obwwwwwwbo", "obwkkkkwbo", "obwwwwwwbo", "obbbbbbbbo", "oooooooooo"] };
P.tool_folder = { pal: { d: "D9A43A", y: "F7C948" }, rows: [".oooo.......", "oddddoooooo.", "oddddddddddo", "oyyyyyyyyyyo", "oyyyyyyyyyyo", "oyyyyyyyyyyo", "oyyyyyyyyyyo", "oyyyyyyyyyyo", "oooooooooooo"] };
P.tool_agenda = { pal: { r: "E0574A", w: "FFFDF4", k: "8A8798", g: "95D150" }, rows: ["..o....o..", "oooooooooo", "orrrrrrrro", "orrrrrrrro", "oooooooooo", "owkwkwkwko", "owwwwwwwwo", "owkwgwkwko", "owwwwwwwwo", "oooooooooo"] };
P.tool_more = { pal: { g: "95D150" }, rows: ["...ooo...", "...ogo...", "...ogo...", "oooogoooo", "ogggggggo", "oooogoooo", "...ogo...", "...ogo...", "...ooo..."] };
P.tool_x = { pal: { r: "E0402E" }, rows: ["oo...oo", "oroooro", ".orrro.", "..oro..", ".orrro.", "oroooro", "oo...oo"] };
P.tool_recent = { pal: { w: "FFFFFF", k: "3B3A48" }, rows: [".ooo.", "owkwo", "owkko", "owwwo", ".ooo."] };
P.tool_star = { pal: { y: "F7A33A" }, rows: ["..o..", "ooyoo", "oyyyo", ".oyo.", "oo.oo"] };

P.tool_shots = { pal: { d: "4A7FC0", b: "7FB2E8", k: "3B3A48", w: "FFFFFF" }, rows: [".oooo.......", "oddddoooooo.", "oddddddddddo", "obbbbbkkbbbo", "obbkkkkkkkbo", "obbkkwwwkkbo", "obbkkwkwkkbo", "obbkkwwwkkbo", "obbkkkkkkkbo", "oooooooooooo"] };
P.tool_file = { pal: { w: "FFFDF4", g: "C9C4D6", k: "8A8798" }, rows: ["ooooooo...", "owwwwwgo..", "owwwwwggo.", "owwwwwoooo", "owkkkkkwwo", "owwwwwwwwo", "owkkkkkkwo", "owwwwwwwwo", "owkkkkwwwo", "owwwwwwwwo", "oooooooooo"] };
P.tool_fimg = { pal: { w: "FFFDF4", g: "C9C4D6", b: "7FB2E8", v: "6BBF59", y: "F7C948" }, rows: ["ooooooo...", "owwwwwgo..", "owwwwwggo.", "owwwwwoooo", "obbbbbbbbo", "obbbbbbbyo", "obbvbbbbbo", "obvvvbbvbo", "ovvvvvvvvo", "owwwwwwwwo", "oooooooooo"] };
P.tool_fpdf = { pal: { w: "FFFDF4", g: "C9C4D6", r: "E0402E", k: "8A8798" }, rows: ["ooooooo...", "owwwwwgo..", "owwwwwggo.", "owwwwwoooo", "owwwwwwwwo", "orrrrrrrro", "orrrrrrrro", "owkkkkkkwo", "owwwwwwwwo", "owkkkkwwwo", "oooooooooo"] };
P.tool_files = { pal: { w: "FFFDF4", g: "C9C4D6", v: "4E9A3C" }, rows: ["ooooooo...", "owwwwwgo..", "owwwwwggo.", "owwwwwoooo", "owwwvvwwwo", "owwwvvwwwo", "owwwvvwwwo", "owvvvvvvwo", "owwvvvvwwo", "owwwvvwwwo", "oooooooooo"] };
P.tool_dl = { pal: { v: "4E9A3C", w: "FFFFFF" }, rows: [".ooo.", ".ovo.", "oovoo", ".ovo.", "..o.."] };
P.tool_chars = { pal: { w: "FFFDF4", k: "2B2340" }, rows: ["oooooooooo", "owwwwkwwwo", "owwwkwwwwo", "owkkkkkkwo", "owkwwwwwwo", "owkkkkkwwo", "owkwwwwwwo", "owkkkkkkwo", "owwwwwwwwo", "oooooooooo"] };
P.tool_snip = { pal: { w: "FFFDF4", k: "8A8798" }, rows: ["oooooooooooo", "owwwwwwwwwwo", "owkkkkkkkwwo", "owwwwwwwwwwo", "owkkkkkwwwwo", "owwwwwwwwwwo", "oooooooooooo", "..owo.......", "..oo........"] };
P.tool_timer = { pal: { b: "8B5A2B", g: "CFE8F5", y: "E9B949" }, rows: ["ooooooooo", "obbbbbbbo", ".ogyyygo.", ".ogyyygo.", "..ogygo..", "...oyo...", "..ogygo..", ".oggyggo.", ".ogyyygo.", "obbbbbbbo", "ooooooooo"] };
P.tool_note = { pal: { y: "FFE873", d: "E8C83A", k: "8A7A3A" }, rows: ["oooooooooo", "oyyyyyyyyo", "oykkkkkkyo", "oyyyyyyyyo", "oykkkkkyyo", "oyyyyyyyyo", "oykkkyyddo", "oyyyyyddo.", "oyyyyydo..", "ooooooo..."] };
P.sn_home = { pal: { r: "E0574A", w: "FFFDF4", b: "B07A44" }, rows: ["....o....", "...ooo...", "..orrro..", ".orrrrro.", "ooooooooo", ".owwwwwo.", ".owwbwwo.", ".owwbwwo.", ".ooooooo."] };
P.sn_mail = { pal: { w: "FFFDF4" }, rows: ["ooooooooo", "oowwwwwoo", "owowwwowo", "owwowowwo", "owwwowwwo", "owwwwwwwo", "ooooooooo"] };
P.sn_phone = { pal: { b: "7FB2E8" }, rows: ["ooooooo", "obbbbbo", "obbbbbo", "obbbbbo", "obbbbbo", "obbbbbo", "ooooooo", "ooooooo"] };
P.sn_pen = { pal: { y: "F7C948", k: "3B3A48" }, rows: ["......oo.", ".....oyo.", "....oyo..", "...oyo...", "..oyo....", ".oko.....", "oo......."] };
P.sn_case = { pal: { b: "B07A44", d: "7A5230" }, rows: ["...ooo...", "..o...o..", "ooooooooo", "obbbbbbbo", "obbbdbbbo", "obbbbbbbo", "ooooooooo"] };
P.sn_heart = { pal: { r: "E0574A" }, rows: [".oo.oo.", "orrorro", "orrrrro", ".orrro.", "..oro..", "...o..."] };
P.sn_globe = { pal: { b: "7FB2E8", g: "6BBF59" }, rows: ["..ooooo..", ".obbgbbo.", "obggbbbbo", "obbggbbbo", "obbbgggbo", "obbbbgbbo", ".obbbbbo.", "..ooooo.."] };
P.sn_id = { pal: { w: "FFFDF4", b: "7FB2E8", k: "8A8798" }, rows: ["ooooooooooo", "obbbwwwwwwo", "obbbwkkkkwo", "obbbwwwwwwo", "obbbwkkkwwo", "owwwwwwwwwo", "ooooooooooo"] };
P.sn_pin = { pal: { r: "E0574A", w: "FFFDF4" }, rows: ["..ooo..", ".orrro.", "orrwrro", "orrrrro", ".orrro.", "..oro..", "...o..."] };
P.sn_user = { pal: { s: "F2C9A0", b: "7FB2E8" }, rows: ["..ooo..", ".ossso.", ".ossso.", "..ooo..", ".obbbo.", "obbbbbo", "ooooooo"] };
P.sn_chat = { pal: { w: "FFFDF4", k: "8A8798" }, rows: ["ooooooooo", "owwwwwwwo", "owkwkwkwo", "owwwwwwwo", "ooooooooo", "..oo....."] };
P.sn_star = { pal: { y: "F7C948" }, rows: ["...o...", "..oyo..", "ooyyyoo", ".oyyyo.", ".oyoyo.", "oo...oo"] };
// ---- Demander à Claude: the tool (a speech bubble with Claude's mark) and icons for the requests
P.tool_ask = { pal: { w: "FFFDF4", X: "D97757" }, rows: ["ooooooooooo", "owwwwXwwwwo", "owwXwXwXwwo", "owwwXXXwwwo", "owXXXXXXXwo", "owwwXXXwwwo", "owwXwXwXwwo", "owwwwXwwwwo", "ooooooooooo", "..owo......", "..oo.......", "..o........"] };
P.ask_list = { pal: { w: "FFFDF4", k: "8A8798" }, rows: ["ooooooooo", "owwwwwwwo", "owkkkkkwo", "owwwwwwwo", "owkkkkwwo", "owwwwwwwo", "owkkkwwwo", "owwwwwwwo", "ooooooooo"] };
P.ask_check = { pal: { g: "6BBF59" }, rows: ["........oo", ".......ogo", "oo....ogo.", "ogo..ogo..", ".ogoogo...", "..oggo....", "...oo....."] };
// ---- the menu of the icon next to the clock: Visible (an eye), Pause 1 h
P.ic_eye = { pal: { w: "FFFDF4", g: "6BBF59", k: "2B2340" }, rows: ["...ooooo...", ".oowwwwwoo.", "owwwgggwwwo", "owwggkggwwo", "owwwgggwwwo", ".oowwwwwoo.", "...ooooo..."] };
P.ic_pause = { pal: { b: "7FB2E8", w: "FFFDF4" }, rows: ["..ooooo..", ".obbbbbo.", "obbwbwbbo", "obbwbwbbo", "obbwbwbbo", "obbwbwbbo", "obbwbwbbo", ".obbbbbo.", "..ooooo.."] };
P.ask_bulb = { pal: { y: "F7C948", w: "FFFDF4", k: "8A8798" }, rows: ["..ooooo..", ".oyyyyyo.", "oywyyyyyo", "oywyyyyyo", ".oyyyyyo.", "..oyyyo..", "..okkko..", "..okkko..", "...ooo..."] };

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

// reminder bubbles (board 8): a funny glass with its straw, a bed with its duvet
P.ic_glass = { pal: { W: 'E8F4FA', B: '6EC1F0', b: '4FA8D8', r: 'E0574A', w: 'FFFFFF', p: '241624', k: 'F0A08C' }, rows: ['..........oo..', '.........oro..', '........oro...', 'ooooooooroooo.', 'oWWWWWWorWWWo.', 'oWWWWWWorWWWo.', 'oBBBBBBrBBBBo.', 'oBwBBBBrBBBBo.', 'oBBpBBBBpBBBo.', 'oBBBBBBBBBBBo.', 'oBkBBppBBkBBo.', 'oBBBBBBBBBBBo.', '.obBBBBBBBBo..', '.obbBBBBBBbo..', '..obbbbbbbo...', '..ooooooooo...'] };
P.ic_duvet = { pal: { K: 'A0703E', W: 'F7F7F2', B: '6E8FE0', b: '4F6FB8' }, rows: ['..............oooo', '................o.', '...............o..', '..............oooo', 'oo................', 'oKo...............', 'oKooooo...........', 'oKoWWWWoooooooooo.', 'oKoWWWWoBBBBBBBBBo', 'oKoWWWoBBbBBBbBBBo', 'oKoooooBBBBBBBBBBo', 'oKobbbbbbbbbbbbbbo', 'oKoooooooooooooooo', 'oKo............oKo', 'ooo............ooo'] };
// 0.20.0: new ring tools
P.tool_case = { pal: { w: "FFFDF4", k: "2B2340", g: "4E9A3C" }, rows: ["oooooooooooo", "owwwwwwwwwwo", "owwkkwwwwwwo", "owkwwkwwwwwo", "owkwwkwgggwo", "owkkkkwwwgwo", "owkwwkwgggwo", "owkwwkwgwgwo", "owwwwwwgggwo", "oooooooooooo"] };
P.tool_convert = { pal: { g: "4E9A3C", b: "4A7FC0" }, rows: ["......o....", "oooooogo...", "ogggggggo..", "oooooogo...", "....o.o....", "...oboooooo", "..obbbbbbbo", "...oboooooo", "....o......"] };
