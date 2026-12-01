// The shop: a page drawn entirely in pixel art (pixel font too). Five shelves; buying something puts it on at once,
// clicking something already bought puts it on again.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Pistache
{
    class ShopItem
    {
        public string Id, Name, Icon, Slot, Value; public int Cat, Price; public bool Consumable, Soon;
        public ShopItem(int cat, string id, string name, string icon, int price) { Cat = cat; Id = id; Name = name; Icon = icon; Price = price; }
    }

    static class Catalog
    {
        public static readonly string[] Cats = { "MANGER", "JOUER", "SOINS", "HABITS", "DÉCO" };
        public static readonly string[] CatIcons = { "m_eat", "m_play", "m_care", "m_dress", "mush" };
        static readonly Dictionary<string, string> ShortNames = new Dictionary<string, string> { { "santa", "NOËL" }, { "witch", "SORCIÈRE" }, { "crown", "COURONNE" }, { "tophat", "HAUT-FORME" }, { "cowboy", "COWBOY" }, { "beanie", "BONNET" }, { "party", "FÊTE" }, { "lilypad", "NÉNUPHAR" }, { "straw", "PAILLE" }, { "propeller", "HÉLICE" }, { "chef", "TOQUE" } };
        static readonly Dictionary<string, int> HatPrice = new Dictionary<string, int> { { "santa", 12 }, { "witch", 20 }, { "crown", 30 }, { "tophat", 22 }, { "cowboy", 18 }, { "beanie", 12 }, { "party", 10 }, { "lilypad", 14 }, { "straw", 12 }, { "propeller", 16 }, { "chef", 15 } };
        public static List<ShopItem> All(Sprites spr)
        {
            var l = new List<ShopItem>();
            ShopItem it;
            // shelf 0: food (bought by the piece)
            it = new ShopItem(0, "sauterelle", "SAUTERELLE", "m_hop", Pet.FoodPrice[1]); it.Consumable = true; l.Add(it);
            it = new ShopItem(0, "libellule", "LIBELLULE", "m_drag", Pet.FoodPrice[2]); it.Consumable = true; l.Add(it);
            it = new ShopItem(0, "doree", "DORÉE", "m_gold", Pet.FoodPrice[3]); it.Consumable = true; l.Add(it);
            // shelf 1: toys (the first ones are offered)
            it = new ShopItem(1, "toy_ball", "BALLE", "ball", 0); it.Slot = "toy"; it.Value = "ball"; l.Add(it);
            it = new ShopItem(1, "toy_tramp", "TRAMPOLINE", "m_tramp", 0); it.Slot = "toy"; it.Value = "tramp"; l.Add(it);
            it = new ShopItem(1, "toy_hoop", "PANIER", "m_hoop", 0); it.Slot = "toy"; it.Value = "hoop"; l.Add(it);
            it = new ShopItem(1, "soon_balls", "BALLES", "ball", 0); it.Soon = true; l.Add(it);
            // shelf 2: care
            it = new ShopItem(2, "medicament", "MÉDICAMENT", "m_pill", Pet.MedicinePrice); it.Consumable = true; l.Add(it);
            it = new ShopItem(2, "shower_classic", "POMMEAU", "douche", 0); it.Slot = "shower"; it.Value = ""; l.Add(it);
            it = new ShopItem(2, "shower_gold", "POMMEAU DORÉ", "douche_gold", 40); it.Slot = "shower"; it.Value = "gold"; l.Add(it);
            it = new ShopItem(2, "soon_jet", "JET D'EAU", "douche", 0); it.Soon = true; l.Add(it);
            // shelf 3: clothes
            it = new ShopItem(3, "hat_none", "AUCUN", "gl:none", 0); it.Slot = "hat"; it.Value = "none"; l.Add(it);
            it = new ShopItem(3, "hat_auto", "DE SAISON", Sprites.ResolveHat("auto") != null ? "hat:" + Sprites.ResolveHat("auto") : "m_dress", 0); it.Slot = "hat"; it.Value = "auto"; l.Add(it);
            foreach (var k in spr.HatOrder)
            {
                int p; if (!HatPrice.TryGetValue(k, out p)) p = 15;
                string n; spr.HatNames.TryGetValue(k, out n);
                string sn; if (!ShortNames.TryGetValue(k, out sn)) sn = Short(n ?? k);
                it = new ShopItem(3, "hat_" + k, sn, "hat:" + k, p); it.Slot = "hat"; it.Value = k; l.Add(it);
            }
            it = new ShopItem(3, "gl_none", "AUCUNE", "gl:none", 0); it.Slot = "glasses"; it.Value = ""; l.Add(it);
            it = new ShopItem(3, "gl_round", "RONDES", "gl:round", 12); it.Slot = "glasses"; it.Value = "round"; l.Add(it);
            it = new ShopItem(3, "gl_red", "ROUGES", "gl:red", 14); it.Slot = "glasses"; it.Value = "red"; l.Add(it);
            it = new ShopItem(3, "gl_sun", "SOLAIRES", "gl:sun", 18); it.Slot = "glasses"; it.Value = "sun"; l.Add(it);
            // shelf 4: decorations (soon)
            it = new ShopItem(4, "soon_deco", "BIENTÔT", "mush", 0); it.Soon = true; l.Add(it);
            return l;
        }
        static string Short(string n)
        {
            n = n.ToUpperInvariant().Replace("CHAPEAU DE ", "").Replace("CHAPEAU ", "").Replace("BONNET DE ", "BONNET ").Replace("CASQUETTE À ", "");
            return n.Length > 12 ? n.Substring(0, 12) : n;
        }
    }

    class PixelShop : Form
    {
        const int W = 236, H = 170, S = 3;
        FrogForm frog; List<ShopItem> items; int tab, page;
        long flashAt, shakeAt; string flashId, shakeId; Timer anim;
        Rectangle[] tabRects = new Rectangle[5]; List<KeyValuePair<Rectangle, ShopItem>> cards = new List<KeyValuePair<Rectangle, ShopItem>>();
        Rectangle prevRect, nextRect, closeRect;
        static readonly Dictionary<char, string[]> PFont = new Dictionary<char, string[]> {
            { '0', new[] { ".###.", "#..##", "#.#.#", "#.#.#", "#.#.#", "##..#", ".###." } },
            { '1', new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." } },
            { '2', new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####" } },
            { '3', new[] { "####.", "....#", "....#", ".###.", "....#", "....#", "####." } },
            { '4', new[] { "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#." } },
            { '5', new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." } },
            { '6', new[] { ".###.", "#....", "#....", "####.", "#...#", "#...#", ".###." } },
            { '7', new[] { "#####", "....#", "...#.", "..#..", "..#..", "..#..", "..#.." } },
            { '8', new[] { ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###." } },
            { '9', new[] { ".###.", "#...#", "#...#", ".####", "....#", "....#", ".###." } },
            { 'A', new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" } },
            { 'B', new[] { "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####." } },
            { 'C', new[] { ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###." } },
            { 'D', new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." } },
            { 'E', new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" } },
            { 'F', new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#...." } },
            { 'G', new[] { ".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".####" } },
            { 'H', new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" } },
            { 'I', new[] { ".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###." } },
            { 'J', new[] { "..###", "...#.", "...#.", "...#.", "#..#.", "#..#.", ".##.." } },
            { 'K', new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" } },
            { 'L', new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" } },
            { 'M', new[] { "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#" } },
            { 'N', new[] { "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#" } },
            { 'O', new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." } },
            { 'P', new[] { "####.", "#...#", "#...#", "####.", "#....", "#....", "#...." } },
            { 'Q', new[] { ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#" } },
            { 'R', new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" } },
            { 'S', new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." } },
            { 'T', new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." } },
            { 'U', new[] { "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." } },
            { 'V', new[] { "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.." } },
            { 'W', new[] { "#...#", "#...#", "#...#", "#.#.#", "#.#.#", "##.##", "#...#" } },
            { 'X', new[] { "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#" } },
            { 'Y', new[] { "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.." } },
            { 'Z', new[] { "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####" } },
            { 'É', new[] { "..#..", "#####", "#....", "####.", "#....", "#....", "#####" } },
            { 'È', new[] { ".#...", "#####", "#....", "####.", "#....", "#....", "#####" } },
            { 'À', new[] { ".#...", "..#..", ".###.", "#...#", "#####", "#...#", "#...#" } },
            { 'Ê', new[] { ".#.#.", "#####", "#....", "####.", "#....", "#....", "#####" } },
            { 'Ç', new[] { ".###.", "#...#", "#....", "#....", "#...#", ".###.", "..#.." } },
            { ' ', new[] { ".....", ".....", ".....", ".....", ".....", ".....", "....." } },
            { '\'', new[] { "..#..", "..#..", ".....", ".....", ".....", ".....", "....." } },
            { ':', new[] { ".....", "..#..", ".....", ".....", ".....", "..#..", "....." } },
            { '.', new[] { ".....", ".....", ".....", ".....", ".....", ".....", "..#.." } },
            { '-', new[] { ".....", ".....", ".....", ".###.", ".....", ".....", "....." } },
            { '!', new[] { "..#..", "..#..", "..#..", "..#..", "..#..", ".....", "..#.." } },
            { '+', new[] { ".....", "..#..", "..#..", "#####", "..#..", "..#..", "....." } },
            { '<', new[] { "...#.", "..#..", ".#...", "#....", ".#...", "..#..", "...#." } },
            { '>', new[] { ".#...", "..#..", "...#.", "....#", "...#.", "..#..", ".#..." } },
            { '/', new[] { "....#", "....#", "...#.", "..#..", ".#...", "#....", "#...." } },
            { 'Ô', new[] { ".#.#.", ".###.", "#...#", "#...#", "#...#", "#...#", ".###." } },
        };

        public PixelShop(FrogForm f, int category)
        {
            frog = f; tab = Math.Max(0, Math.Min(4, category));
            items = Catalog.All(f.Spr);
            Text = "Boutique"; Icon = f.AppIcon;
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(W * S, H * S); DoubleBuffered = true; BackColor = Color.FromArgb(247, 241, 220);
            // the hat she already wears counts as bought
            if (Catalog.All(f.Spr).Exists(i => i.Slot == "hat" && i.Value == f.S.Hat && i.Price > 0)) f.PetData.Add("own:hat_" + f.S.Hat, f.PetData.Count("own:hat_" + f.S.Hat) > 0 ? 0 : 1);
            anim = new Timer { Interval = 40 }; anim.Tick += delegate { if (Program.NowMs() - Math.Max(flashAt, shakeAt) < 500) Invalidate(); };
            anim.Start();
        }
        public void ShowTab(int category) { tab = Math.Max(0, Math.Min(4, category)); page = 0; Invalidate(); }
        protected override void OnFormClosed(FormClosedEventArgs e) { anim.Stop(); base.OnFormClosed(e); }

        // ------------------------------------------------------------ state of an item
        bool Owned(ShopItem it) { return !it.Consumable && (it.Price == 0 || frog.PetData.Count("own:" + it.Id) > 0); }
        bool Worn(ShopItem it)
        {
            var p = frog.PetData;
            switch (it.Slot)
            {
                case "hat": return frog.S.Hat == it.Value;
                case "glasses": return (p.Glasses ?? "") == it.Value;
                case "shower": return (p.ShowerHead ?? "") == it.Value;
            }
            return false;
        }
        void Pick(ShopItem it)
        {
            var p = frog.PetData; long now = Program.NowMs();
            if (it.Soon) { shakeId = it.Id; shakeAt = now; return; }
            if (it.Consumable)
            {
                if (p.Buy(it.Id, it.Price)) { flashId = it.Id; flashAt = now; p.Save(); } else { shakeId = it.Id; shakeAt = now; }
                return;
            }
            if (it.Slot == "toy")
            {   // the toys are offered: a click takes them out
                Close();
                if (it.Value == "ball") frog.PlayBall(); else if (it.Value == "tramp" && !frog.TrampolineOn) frog.ToggleTrampoline(); else if (it.Value == "hoop" && !frog.HoopOn) frog.ToggleHoop();
                return;
            }
            if (!Owned(it))
            {
                if (p.Coins < it.Price) { shakeId = it.Id; shakeAt = now; return; }
                p.Coins -= it.Price; p.Add("own:" + it.Id, 1);
            }
            // put it on at once
            switch (it.Slot)
            {
                case "hat": frog.S.Hat = it.Value; frog.S.Save(); break;
                case "glasses": p.Glasses = it.Value; break;
                case "shower": p.ShowerHead = it.Value; break;
            }
            p.Save(); flashId = it.Id; flashAt = now;
            if (it.Slot == "hat" || it.Slot == "glasses") frog.Celebrate();
            foreach (var fr in FrogForm.All) fr.Redraw();
        }

        // ------------------------------------------------------------ mouse
        protected override void OnMouseUp(MouseEventArgs e)
        {
            var pt = new Point(e.X / S, e.Y / S);
            for (int i = 0; i < 5; i++) if (tabRects[i].Contains(pt)) { tab = i; page = 0; Invalidate(); return; }
            if (prevRect.Contains(pt) && page > 0) { page--; Invalidate(); return; }
            if (nextRect.Contains(pt)) { page++; Invalidate(); return; }
            foreach (var c in cards) if (c.Key.Contains(pt)) { Pick(c.Value); Invalidate(); return; }
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            var pt = new Point(e.X / S, e.Y / S); bool hand = prevRect.Contains(pt) || nextRect.Contains(pt);
            foreach (var r in tabRects) if (r.Contains(pt)) hand = true;
            foreach (var c in cards) if (c.Key.Contains(pt)) hand = true;
            Cursor = hand ? Cursors.Hand : Cursors.Default;
        }

        // ------------------------------------------------------------ drawing (1 pixel = S screen pixels)
        int[] px; int pw, ph;
        void Set(int x, int y, int c) { if (x >= 0 && y >= 0 && x < pw && y < ph) px[y * pw + x] = c; }
        static int Rgb(int c) { return unchecked((int)0xFF000000) | c; }
        void Box(int x, int y, int w, int h, int fill, int line, int r)
        {
            for (int yy = y; yy < y + h; yy++) for (int xx = x; xx < x + w; xx++)
            {
                int cx = xx < x + r ? x + r : xx >= x + w - r ? x + w - r - 1 : xx, cy = yy < y + r ? y + r : yy >= y + h - r ? y + h - r - 1 : yy;
                double d = Math.Sqrt((xx - cx) * (xx - cx) + (yy - cy) * (yy - cy)); if (d > r + 0.3) continue;
                bool edge = xx == x || yy == y || xx == x + w - 1 || yy == y + h - 1 || d > r - 0.7;
                Set(xx, yy, Rgb(edge ? line : fill));
            }
        }
        int PText(string s, int x, int y, int color, int shadow)
        {
            foreach (char ch0 in s.ToUpperInvariant())
            {
                char ch = ch0 == 'Ë' ? 'E' : ch0 == 'Î' ? 'I' : ch0 == 'Û' || ch0 == 'Ù' ? 'U' : ch0 == 'Â' ? 'A' : ch0;
                string[] gl; if (!PFont.TryGetValue(ch, out gl)) gl = PFont[' '];
                for (int dy = 0; dy < 7; dy++) for (int dx = 0; dx < 5; dx++) if (gl[dy][dx] == '#')
                {
                    if (shadow != 0) Set(x + dx + 1, y + dy + 1, Rgb(shadow));
                    Set(x + dx, y + dy, Rgb(color));
                }
                x += 6;
            }
            return x;
        }
        static int TextW(string s) { return s.Length * 6 - 1; }
        // an overlay sprite copied pixel by pixel (optionally twice as big)
        void Sprite(Bitmap sheet, Rectangle r, int x, int y, int z, bool dim)
        {
            for (int yy = 0; yy < r.Height; yy++) for (int xx = 0; xx < r.Width; xx++)
            {
                var c = sheet.GetPixel(r.X + xx, r.Y + yy); if (c.A < 128) continue;
                int v = c.ToArgb() & 0xFFFFFF;
                if (dim) { int g = ((v >> 16 & 255) + (v >> 8 & 255) + (v & 255)) / 3; g = 150 + g / 3; v = (g << 16) | (g << 8) | g; }
                for (int a = 0; a < z; a++) for (int b = 0; b < z; b++) Set(x + xx * z + a, y + yy * z + b, Rgb(v));
            }
        }
        void PIcon(string key, int cx, int cy, int maxW, int maxH, bool dim)
        {
            var spr = frog.Spr; Rectangle r;
            if (key.StartsWith("hat:")) { if (spr.Hats.TryGetValue(key.Substring(4), out r)) Sprite(spr.HatSheet, r, cx - r.Width / 2, cy - r.Height / 2, 1, dim); return; }
            if (key.StartsWith("gl:")) { Glasses(key.Substring(3), cx, cy, dim); return; }
            if (!spr.Overlays.TryGetValue(key, out r)) return;
            int z = r.Width * 2 <= maxW && r.Height * 2 <= maxH ? 2 : 1;
            Sprite(spr.Over, r, cx - r.Width * z / 2, cy - r.Height * z / 2, z, dim);
        }
        void Glasses(string kind, int cx, int cy, bool dim)
        {
            if (kind == "none") { PText("X", cx - 2, cy - 3, 0xB0A890, 0); return; }
            int frame = kind == "red" ? 0xD8343F : 0x0E0D15, lens = kind == "sun" ? 0x2A2A33 : 0xBFE6F7;
            if (dim) { frame = 0xA8A08A; lens = 0xD9D4C4; }
            foreach (int ex in new[] { cx - 7, cx + 7 })
                for (int y = -6; y <= 6; y++) for (int x = -6; x <= 6; x++)
                {
                    double d = Math.Sqrt((x + 0.5) * (x + 0.5) + (y + 0.5) * (y + 0.5));
                    if (d >= 4.3 && d < 5.5) Set(ex + x, cy + y, Rgb(frame)); else if (d < 4.3 && (kind == "sun" || (x + y) % 4 == 0 && y < 0)) Set(ex + x, cy + y, Rgb(lens));
                }
            for (int x = cx - 2; x <= cx + 1; x++) Set(x, cy - 1, Rgb(frame));
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            pw = W; ph = H; px = new int[W * H];
            var p = frog.PetData; long now = Program.NowMs();
            Box(0, 0, W, H, 0xF7F1DC, 0x2F6B3A, 4);
            Box(2, 2, W - 4, 20, 0x7BC043, 0x7BC043, 3);
            for (int x = 3; x < W - 3; x++) Set(x, 21, Rgb(0x4E9A3C));
            // her face, the title, her coins
            { var src = frog.Spr.FrameRect("happy_0"); var sheet = frog.Spr.Sheets[0]; for (int y = 6; y < 24; y++) for (int x = 4; x < 36; x++) { var c = sheet.GetPixel(src.X + x, src.Y + y); if (c.A > 128) Set(x - 1, y - 3, c.ToArgb()); } }
            PText("BOUTIQUE", 40, 8, 0xFFFFFF, 0x2F6B3A);
            string coins = p.Coins.ToString();
            PIcon("coin", W - 12 - TextW(coins) - 8, 11, 10, 10, false); PText(coins, W - 10 - TextW(coins), 8, 0xFFFFFF, 0x2F6B3A);
            // shelves
            for (int i = 0; i < 5; i++)
            {
                int x = 6 + i * 45; bool sel = i == tab; tabRects[i] = new Rectangle(x, 25, 44, 22);
                Box(x, 25, 44, 22, sel ? 0xFFFDF4 : 0xE9E0BE, sel ? 0x7BC043 : 0xC9BC8E, 2);
                PIcon(Catalog.CatIcons[i], x + 22, 32, 20, 10, false);
                PText(Catalog.Cats[i], x + (44 - TextW(Catalog.Cats[i])) / 2, 38, sel ? 0x2F6B3A : 0x8A7E5A, 0);
            }
            // cards (6 per page)
            var list = items.FindAll(i => i.Cat == tab);
            int pages = Math.Max(1, (list.Count + 5) / 6); page = Math.Min(page, pages - 1);
            cards.Clear();
            for (int k = 0; k < 6 && page * 6 + k < list.Count; k++)
            {
                var it = list[page * 6 + k];
                int cx = 6 + (k % 3) * 76, cy = 52 + (k / 3) * 50;
                if (it.Id == shakeId && now - shakeAt < 400) cx += (int)(Math.Sin((now - shakeAt) / 25.0) * 2);
                bool worn = Worn(it), owned = Owned(it), flash = it.Id == flashId && now - flashAt < 350;
                cards.Add(new KeyValuePair<Rectangle, ShopItem>(new Rectangle(cx, cy, 72, 46), it));
                Box(cx, cy, 72, 46, flash ? 0xDDF3C4 : worn ? 0xEAF6DA : 0xFFFDF4, worn ? 0x7BC043 : 0xC9BC8E, 3);
                PIcon(it.Icon, cx + 36, cy + 13, 40, 22, it.Soon);
                string name = it.Name.Length > 11 ? it.Name.Substring(0, 11) : it.Name;
                PText(name, cx + (72 - TextW(name)) / 2, cy + 26, it.Soon ? 0xA8A08A : 0x34332C, 0);
                if (it.Soon) { Box(cx + 14, cy + 35, 44, 9, 0xE9E0BE, 0xE9E0BE, 2); PText("BIENTÔT", cx + 15, cy + 36, 0x8A7E5A, 0); }
                else if (worn) { Box(cx + 17, cy + 35, 38, 9, 0x7BC043, 0x7BC043, 2); PText("PORTÉ", cx + 21, cy + 36, 0xFFFFFF, 0); }
                else if (it.Slot == "toy") { Box(cx + 14, cy + 35, 44, 9, 0x6EC1F0, 0x6EC1F0, 2); PText("SORTIR", cx + 18, cy + 36, 0xFFFFFF, 0); }
                else if (owned) { Box(cx + 14, cy + 35, 44, 9, 0xC9BC8E, 0xC9BC8E, 2); PText("PORTER", cx + 18, cy + 36, 0xFFFFFF, 0); }
                else
                {
                    bool poor = p.Coins < it.Price, red = poor && it.Id == shakeId && now - shakeAt < 600;
                    string pr = it.Price.ToString(); int bw = 14 + TextW(pr);
                    Box(cx + 36 - bw / 2 - 2, cy + 35, bw + 4, 9, red ? 0xD8343F : poor ? 0xB9B39C : 0x7BC043, red ? 0xAE2B32 : poor ? 0xA8A08A : 0x4E9A3C, 2);
                    PIcon("coin", cx + 36 - bw / 2 + 4, cy + 39, 6, 6, false); PText(pr, cx + 36 - bw / 2 + 9, cy + 36, 0xFFFFFF, 0);
                    if (it.Consumable) { string n = "X" + p.Count(it.Id); PText(n, cx + 70 - TextW(n), cy + 3, 0x8A7E5A, 0); }
                }
            }
            // pages
            prevRect = Rectangle.Empty; nextRect = Rectangle.Empty;
            if (pages > 1)
            {
                string pg = (page + 1) + " / " + pages;
                PText(pg, W / 2 - TextW(pg) / 2, 156, 0x8A7E5A, 0);
                if (page > 0) { prevRect = new Rectangle(W / 2 - 40, 154, 14, 11); Box(prevRect.X, prevRect.Y, 14, 11, 0x7BC043, 0x4E9A3C, 2); PText("<", prevRect.X + 4, prevRect.Y + 2, 0xFFFFFF, 0); }
                if (page < pages - 1) { nextRect = new Rectangle(W / 2 + 26, 154, 14, 11); Box(nextRect.X, nextRect.Y, 14, 11, 0x7BC043, 0x4E9A3C, 2); PText(">", nextRect.X + 4, nextRect.Y + 2, 0xFFFFFF, 0); }
            }
            using (var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            {
                var bd = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                for (int i = 0; i < px.Length; i++) if (px[i] == 0) px[i] = Rgb(0xF4F1EA);
                Marshal.Copy(px, 0, bd.Scan0, px.Length); bmp.UnlockBits(bd);
                var g = e.Graphics; g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(bmp, new Rectangle(0, 0, W * S, H * S));
            }
        }
    }
}
