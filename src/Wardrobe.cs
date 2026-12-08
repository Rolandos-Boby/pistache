// Pistache — the dressing room (board 10): one window for everything she can wear and look like.
// Tabs Couleurs / Yeux / Chapeaux / Tenues, her big on the left; what she owns first, what she can buy below (scroll).
// A click on something she owns: worn. A click on something to buy: she tries it on, "Acheter" appears under her.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Pistache
{
    class Wardrobe : PixelBase
    {
        static Wardrobe current;
        const int W = 314, H = 214, GX = 110, CW = 45, CH = 41, SX = 48, SY = 44;
        static readonly string[] Tabs = { "Couleurs", "Yeux", "Chapeaux", "Tenues" };
        static readonly string[][] TabSlots = { new[] { "skin", "pattern", "patcolor", "belly" }, new[] { "eyes" }, new[] { "hat" }, new[] { "glasses", "scarf", "bow", "outfit", "mask" } };
        static readonly string[][] SubNames = { new[] { "Peau", "Taches", "Teinte", "Ventre" }, null, null, new[] { "Lunettes", "Écharpe", "Noeud", "Tenue", "Masque" } };
        List<ShopItem> items; int tab, sub, scroll, contentH, gridTop;
        Rectangle closeRect = new Rectangle(W - 17, 6, 12, 12), minRect = new Rectangle(W - 31, 6, 12, 12), offRect, buyRect, cancelRect;
        Rectangle[] tabRects = new Rectangle[4], subRects = new Rectangle[5];
        List<KeyValuePair<Rectangle, ShopItem>> cells = new List<KeyValuePair<Rectangle, ShopItem>>();
        Bitmap preview; string previewKey; ShopItem hover, trying; long shakeAt, boughtAt;
        public static void Open(FrogForm f) { Open(f, -1); }
        public static void Open(FrogForm f, int tab)
        {
            if (current == null || current.IsDisposed) current = new Wardrobe(f);
            if (tab >= 0) { current.tab = Math.Min(3, tab); current.sub = 0; current.scroll = 0; current.trying = null; }
            PixelBase.Front(current); current.Invalidate();
        }
        // something to buy, already tried on (from elsewhere: a shortcut, an old link to the shop)
        public static void Offer(FrogForm f, string id)
        {
            Open(f, -1); var w = current; var it = w.items.Find(i => i.Id == id); if (it == null) return;
            for (int t = 0; t < TabSlots.Length; t++) { int s = Array.IndexOf(TabSlots[t], it.Slot); if (s >= 0) { w.tab = t; w.sub = s; } }
            w.scroll = 0; w.trying = w.Owned(it) ? null : it; if (w.Owned(it)) w.Pick(it); w.Invalidate();
        }
        Wardrobe(FrogForm f) : base(f, W, H)
        {
            Text = "Pistache - Dressing"; items = Catalog.All(f.Spr);
            var t = new System.Windows.Forms.Timer { Interval = 60 }; t.Tick += delegate { long now = Program.NowMs(); if (now - shakeAt < 700 || now - boughtAt < 900 || trying != null && now % 600 < 70) Invalidate(); }; t.Start();
            FormClosed += delegate { t.Stop(); t.Dispose(); };
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { if (preview != null) preview.Dispose(); base.OnFormClosed(e); }

        // ------------------------------------------------------------ what she wears
        string Current(string slot)
        {
            var p = frog.PetData;
            switch (slot)
            {
                case "hat": return frog.S.Hat ?? "none"; case "glasses": return p.Glasses ?? ""; case "scarf": return p.Scarf ?? ""; case "bow": return p.Bow ?? "";
                case "outfit": return p.Outfit ?? ""; case "mask": return p.Mask ?? "";
                case "skin": return p.Skin.ToString(); case "pattern": return p.Pattern.ToString(); case "patcolor": return p.PatternColor.ToString(); case "eyes": return p.Eyes.ToString(); case "belly": return p.Belly.ToString();
            }
            return "";
        }
        string Shown(string slot) { return trying != null && trying.Slot == slot ? trying.Value : Current(slot); }
        bool Owned(ShopItem it) { return it.Price == 0 || frog.PetData.Count("own:" + it.Id) > 0 || Current(it.Slot) == it.Value; }
        static string NoneOf(string slot) { return slot == "hat" ? "none" : slot == "glasses" || slot == "scarf" || slot == "bow" || slot == "outfit" || slot == "mask" ? "" : null; }
        void Wear(string slot, string v)
        {
            var p = frog.PetData;
            switch (slot)
            {
                case "hat": frog.S.Hat = v; frog.S.Save(); break;
                case "glasses": p.Glasses = v; break; case "scarf": p.Scarf = v; break; case "bow": p.Bow = v; break;
                case "outfit": p.Outfit = v; break; case "mask": p.Mask = v; break;
                case "skin": p.Skin = int.Parse(v); break; case "pattern": p.Pattern = int.Parse(v); break; case "patcolor": p.PatternColor = int.Parse(v); break;
                case "eyes": p.Eyes = int.Parse(v); break; case "belly": p.Belly = int.Parse(v); break;
            }
            p.Save();
            if (slot == "skin" || slot == "pattern" || slot == "patcolor" || slot == "eyes" || slot == "belly") frog.RefreshLook();
            foreach (var fr in FrogForm.All) fr.Redraw();
        }
        void TakeAllOff() { foreach (var s in TabSlots[3]) Wear(s, ""); Wear("hat", "none"); trying = null; }
        void Pick(ShopItem it)
        {
            if (!Owned(it)) { trying = trying == it ? null : it; return; }      // to buy: she tries it on (a 2nd click: off)
            trying = null;
            string none = NoneOf(it.Slot);
            if (Current(it.Slot) == it.Value && none != null && it.Value != none) Wear(it.Slot, none);   // worn: a click takes it off
            else Wear(it.Slot, it.Value);
        }
        void Buy()
        {
            var it = trying; if (it == null) return;
            var p = frog.PetData;
            if (p.Coins < it.Price) { shakeAt = Program.NowMs(); return; }
            p.Coins -= it.Price; p.Add("own:" + it.Id, 1); p.Save();
            trying = null; Wear(it.Slot, it.Value);
            boughtAt = Program.NowMs(); frog.Celebrate();
        }
        static string Nice(string n) { return n.Length == 0 ? n : n.Substring(0, 1) + n.Substring(1).ToLowerInvariant(); }

        // ------------------------------------------------------------ drawing
        string Slot { get { string[] slots = TabSlots[tab]; return slots[Math.Min(sub, slots.Length - 1)]; } }
        protected override void OnPaint(PaintEventArgs e)
        {
            px = new int[pw * ph]; cells.Clear(); clip = Rectangle.Empty;
            var p = frog.PetData; long now = Program.NowMs();
            Header("DRESSING");
            HeaderButtons(closeRect, minRect);
            string coins = p.Coins.ToString(); bool poor = trying != null && p.Coins < trying.Price, shake = now - shakeAt < 700;
            PIcon("coin", W - 44 - TextWM(coins) - 8, 11, 10, 10, false); PTextM(coins, W - 42 - TextWM(coins), 7, shake ? 0xFFD3CF : 0xFFFFFF, 0x2F6B3A);
            int soft = 0x7E7660, line = 0xC9BC8E, green = 0x4E9A3C, ink = 0x2B2340;
            // her, big, on a little stage
            Box(6, 28, 96, 180, trying != null ? 0xFFF8DC : 0xE9F5DC, trying != null ? 0xE0C878 : 0xC9DDB0, 3);
            for (int x = 10; x < 98; x++) for (int y = 0; y < 3; y++) Set(x, 140 + y, Rgb(trying != null ? 0xE8D9A4 : 0xC9DDB0));
            string key = string.Join(",", new[] { Shown("hat"), Shown("glasses"), Shown("scarf"), Shown("bow"), Shown("outfit"), Shown("mask"), Shown("skin"), Shown("pattern"), Shown("patcolor"), Shown("eyes"), Shown("belly") });
            if (key != previewKey || preview == null)
            {
                if (preview != null) preview.Dispose();
                var look = new Pet { Skin = int.Parse(Shown("skin")), Pattern = int.Parse(Shown("pattern")), PatternColor = int.Parse(Shown("patcolor")), Eyes = int.Parse(Shown("eyes")), Belly = int.Parse(Shown("belly")) };
                preview = frog.TryOn(look, Shown("hat"), Shown("glasses"), Shown("scarf"), Shown("bow"), Shown("outfit"), Shown("mask")); previewKey = key;
            }
            int hop = now - boughtAt < 900 ? (int)(Math.Sin((now - boughtAt) / 900.0 * Math.PI) * 8) : 0;
            for (int y = 0; y < Math.Min(45, preview.Height); y++) for (int x = 0; x < Math.Min(40, preview.Width); x++) { var c = preview.GetPixel(x, y); if (c.A > 128) for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) Set(14 + x * 2 + a, 52 + y * 2 + b - hop, c.ToArgb()); }
            offRect = buyRect = cancelRect = Rectangle.Empty;
            if (trying != null)
            {   // trying something on: its name, its price, "Acheter"
                int bw = TextWM("Essai") + 18; Box(10, 32, bw, 13, 0xFFF3C4, 0xE0B23A, 2); PTextM("Essai", 15, 34, 0x8A5A1A, 0);
                cancelRect = new Rectangle(10 + bw - 11, 32, 11, 13); PTextM("x", 10 + bw - 8, 33, 0x8A5A1A, 0);
                foreach (var sp in new[] { new Point(18, 64), new Point(88, 58), new Point(84, 100) }) if ((now / 300 + sp.X) % 3 != 0) { Set(sp.X, sp.Y, Rgb(0xFFFFFF)); Set(sp.X - 1, sp.Y, Rgb(0xF6D55C)); Set(sp.X + 1, sp.Y, Rgb(0xF6D55C)); Set(sp.X, sp.Y - 1, Rgb(0xF6D55C)); Set(sp.X, sp.Y + 1, Rgb(0xF6D55C)); }
                string nm = PixDraw.Fit(Nice(trying.Name), 88); PTextM(nm, 54 - TextWM(nm) / 2, 150, ink, 0);
                string pr = trying.Price.ToString(); int pw2 = 9 + TextWM(pr); PIcon("coin", 54 - pw2 / 2 + 3, 167, 6, 6, false); PTextM(pr, 54 - pw2 / 2 + 9, 163, poor && shake ? 0xD8343F : ink, 0);
                if (poor) { string miss = "Il te manque " + (trying.Price - p.Coins); PTextM(PixDraw.Fit(miss, 90), 54 - Math.Min(90, TextWM(miss)) / 2, 175, 0xC0392B, 0); }
                buyRect = new Rectangle(12, 188, 84, 15);
                Box(buyRect.X, buyRect.Y, buyRect.Width, buyRect.Height, poor ? 0xD9D2B8 : 0x7BC043, poor ? 0xB5AC92 : 0x2F6B3A, 2); PTextM("Acheter", 54 - TextWM("Acheter") / 2, 191, 0xFFFFFF, 0);
            }
            else
            {   // what she wears (or what the mouse is on), and "Tout enlever"
                ShopItem show = hover ?? items.Find(i => i.Slot == Slot && i.Value == Current(Slot) && (i.Cat == 3 || i.Cat == 4));
                if (show != null)
                {
                    string nm = PixDraw.Fit(Nice(show.Name), 88); PTextM(nm, 54 - TextWM(nm) / 2, 150, ink, 0);
                    bool worn = Current(show.Slot) == show.Value, own = Owned(show);
                    if (worn || own) { string st = worn ? "Porté" : "À toi"; PTextM(st, 54 - TextWM(st) / 2, 162, worn ? 0x2F6B3A : 0x7BA05B, 0); }
                    else { string pr = show.Price.ToString(); int pw2 = 9 + TextWM(pr); PIcon("coin", 54 - pw2 / 2 + 3, 166, 6, 6, false); PTextM(pr, 54 - pw2 / 2 + 9, 162, 0x8A7E5A, 0); }
                }
                offRect = new Rectangle(12, 188, 84, 15);
                Box(offRect.X, offRect.Y, offRect.Width, offRect.Height, 0xFFFDF4, line, 2); PTextM("Tout enlever", 54 - TextWM("Tout enlever") / 2, 191, soft, 0);
            }
            // tabs
            int tx = GX;
            for (int i = 0; i < Tabs.Length; i++)
            {
                int w = TextWM(Tabs[i]) + 10; bool on = i == tab; tabRects[i] = new Rectangle(tx, 28, w, 14);
                Box(tx, 28, w, 14, on ? 0x7BC043 : 0xFFFDF4, on ? 0x2F6B3A : line, 2); PTextM(Tabs[i], tx + 5, 30, on ? 0xFFFFFF : soft, 0);
                tx += w + 3;
            }
            // sub-shelves when a tab holds several things
            string[] slots = TabSlots[tab]; for (int i = 0; i < subRects.Length; i++) subRects[i] = Rectangle.Empty;
            gridTop = 46;
            if (slots.Length > 1)
            {
                int sx = GX;
                for (int i = 0; i < slots.Length; i++)
                {
                    string sn = SubNames[tab][i]; bool on = i == sub; int pad = tab == 3 ? 6 : 10, w = TextWM(sn) + pad; subRects[i] = new Rectangle(sx, 46, w, 15);
                    Box(sx, 46, w, 15, on ? 0xE9F5DC : 0xFFFDF4, on ? green : line, 2);
                    PTextM(sn, sx + pad / 2, 48, on ? 0x2F6B3A : soft, 0);
                    sx += w + (tab == 3 ? 2 : 3);
                }
                gridTop = 65;
            }
            // what she owns, then what she can buy (scroll)
            var l = items.FindAll(i => i.Slot == Slot && (i.Cat == 3 || i.Cat == 4));
            var owned = l.FindAll(i => Owned(i)); var locked = l.FindAll(i => !Owned(i));
            int viewH = H - 6 - gridTop, oRows = (owned.Count + 3) / 4, lRows = (locked.Count + 3) / 4;
            contentH = oRows * SY + (locked.Count > 0 ? 14 + lRows * SY : 0);
            scroll = Math.Max(0, Math.Min(scroll, contentH - viewH));
            clip = new Rectangle(GX - 2, gridTop, W - GX - 2, viewH);
            int y0 = gridTop - scroll;
            for (int k = 0; k < owned.Count; k++) Cell(owned[k], GX + (k % 4) * SX, y0 + (k / 4) * SY, now);
            if (locked.Count > 0)
            {
                int ly = y0 + oRows * SY + 2;
                PTextM("À acheter", GX, ly, soft, 0); int lx = GX + TextWM("À acheter") + 5; for (int x = lx; x < GX + 4 * SX - 3; x++) Set(x, ly + 5, Rgb(0xE0D6B4));
                for (int k = 0; k < locked.Count; k++) Cell(locked[k], GX + (k % 4) * SX, ly + 12 + (k / 4) * SY, now);
            }
            clip = Rectangle.Empty;
            if (contentH > viewH)
            {   // a thin scroll bar
                int bx = W - 6, bh = Math.Max(14, viewH * viewH / contentH), by = gridTop + (viewH - bh) * scroll / Math.Max(1, contentH - viewH);
                for (int y = gridTop; y < gridTop + viewH; y++) Set(bx, y, Rgb(0xE6DEBE));
                for (int y = by; y < by + bh; y++) { Set(bx, y, Rgb(0xA89C74)); Set(bx - 1, y, Rgb(0xA89C74)); }
            }
            Blit(e);
        }
        void Cell(ShopItem it, int bx, int by, long now)
        {
            if (by + CH < gridTop || by > H - 6) return;
            int green = 0x4E9A3C, line = 0xC9BC8E;
            bool owned = Owned(it), worn = Current(it.Slot) == it.Value && trying == null, tried = it == trying;
            Box(bx, by, CW, CH, tried ? 0xFFF3C4 : worn ? 0xE9F5DC : owned ? 0xFFFDF4 : 0xF2EDE0, tried ? 0xE0B23A : worn ? green : it == hover ? 0x8A7E5A : line, 2);
            PIcon(it.Icon, bx + 22, by + 15, 36, 20, false);
            if (worn)
            {
                for (int yy = -4; yy <= 4; yy++) for (int xx = -4; xx <= 4; xx++) { double d = Math.Sqrt(xx * xx + yy * yy); if (d <= 4.4) Set(bx + 38 + xx, by + 6 + yy, Rgb(d > 3.5 ? 0x2F6B3A : 0x7BC043)); }
                int[] ck = { -2, 0, -1, 1, 0, 2, 1, 1, 2, 0, 3, -1 }; for (int q = 0; q < ck.Length; q += 2) Set(bx + 37 + ck[q], by + 6 + ck[q + 1], Rgb(0xFFFFFF));
                PTextM("Porté", bx + 23 - TextWM("Porté") / 2, by + 29, 0x2F6B3A, 0);
            }
            else if (tried) PTextM("Essai", bx + 23 - TextWM("Essai") / 2, by + 29, 0x8A5A1A, 0);
            else if (owned) PTextM("À toi", bx + 23 - TextWM("À toi") / 2, by + 29, 0x7BA05B, 0);
            else if (!owned)
            {
                string pr = it.Price.ToString(); int w = 8 + TextWM(pr);
                PIcon("coin", bx + 23 - w / 2 + 2, by + 33, 6, 6, false); PTextM(pr, bx + 23 - w / 2 + 7, by + 29, 0x8A7E5A, 0);
            }
            var r = new Rectangle(bx, Math.Max(by, gridTop), CW, Math.Min(by + CH, H - 6) - Math.Max(by, gridTop));
            if (r.Height > 0) cells.Add(new KeyValuePair<Rectangle, ShopItem>(r, it));
        }
        ShopItem CellAt(Point pt) { foreach (var c in cells) if (c.Key.Contains(pt)) return c.Value; return null; }
        protected override void OnMouseWheel(MouseEventArgs e) { scroll = Math.Max(0, scroll - Math.Sign(e.Delta) * 22); Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            var pt = new Point(e.X / S, e.Y / S);
            if (e.Button == MouseButtons.Left && pt.Y < 22 && !closeRect.Contains(pt) && !minRect.Contains(pt)) DragWindow();
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            var pt = new Point(e.X / S, e.Y / S);
            if (closeRect.Contains(pt)) { Close(); return; }
            if (minRect.Contains(pt)) { WindowState = FormWindowState.Minimized; return; }
            for (int i = 0; i < tabRects.Length; i++) if (tabRects[i].Contains(pt)) { tab = i; sub = 0; scroll = 0; trying = null; Invalidate(); return; }
            for (int i = 0; i < subRects.Length; i++) if (subRects[i].Contains(pt)) { sub = i; scroll = 0; trying = null; Invalidate(); return; }
            if (offRect.Contains(pt)) { TakeAllOff(); Invalidate(); return; }
            if (buyRect.Contains(pt)) { Buy(); Invalidate(); return; }
            if (cancelRect.Contains(pt)) { trying = null; Invalidate(); return; }
            var it = CellAt(pt); if (it != null) { Pick(it); Invalidate(); }
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            var pt = new Point(e.X / S, e.Y / S); var h = CellAt(pt);
            bool hand = h != null || closeRect.Contains(pt) || minRect.Contains(pt) || offRect.Contains(pt) || buyRect.Contains(pt) || cancelRect.Contains(pt);
            foreach (var r in tabRects) if (r.Contains(pt)) hand = true; foreach (var r in subRects) if (r.Contains(pt)) hand = true;
            Cursor = hand ? Cursors.Hand : Cursors.Default;
            if (h != hover) { hover = h; Invalidate(); }
        }
        protected override void OnMouseLeave(EventArgs e) { if (hover != null) { hover = null; Invalidate(); } base.OnMouseLeave(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Escape) { if (trying != null) { trying = null; Invalidate(); } else Close(); } base.OnKeyDown(e); }
        // tests: try the first thing to buy on a shelf (nothing is bought)
        public static void DevTry(int tab, int sub)
        {
            var w = current; if (w == null || w.IsDisposed) return;
            w.tab = tab; w.sub = sub; w.scroll = 0;
            string slot = w.Slot; var it = w.items.Find(i => i.Slot == slot && (i.Cat == 3 || i.Cat == 4) && !w.Owned(i));
            w.trying = it; w.Invalidate();
        }
    }
}
