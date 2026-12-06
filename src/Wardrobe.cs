// Pistache — the wardrobe (board 8): what she owns, worn in one click. The shop only sells.
// Tabs Chapeaux / Tenues / Couleurs / Yeux, her big on the left, owned things to pick, locked ones greyed with their price
// (a click on one opens the shop with it tried on).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Pistache
{
    class Wardrobe : PixelBase
    {
        static Wardrobe current;
        const int W = 314, H = 196;
        static readonly string[] Tabs = { "Chapeaux", "Tenues", "Couleurs", "Yeux" };
        static readonly string[][] TabSlots = { new[] { "hat" }, new[] { "glasses", "scarf", "bow", "outfit", "mask" }, new[] { "skin", "pattern", "patcolor", "belly" }, new[] { "eyes" } };
        static readonly string[] SubIcons = { "gl:round", "scarf_red", "bow_pink", "fit:tux", "fit:mask" };
        static readonly string[] SubNames = { "Peau", "Motif", "Teinte", "Ventre" };
        List<ShopItem> items; int tab, sub, page;
        Rectangle closeRect = new Rectangle(W - 17, 6, 12, 12), minRect = new Rectangle(W - 31, 6, 12, 12), offRect, prevRect, nextRect;
        Rectangle[] tabRects = new Rectangle[4], subRects = new Rectangle[5];
        List<KeyValuePair<Rectangle, ShopItem>> cells = new List<KeyValuePair<Rectangle, ShopItem>>();
        Bitmap preview; string previewKey; ShopItem hover;
        public static void Open(FrogForm f) { Open(f, -1); }
        public static void Open(FrogForm f, int tab)
        {
            if (current == null || current.IsDisposed) current = new Wardrobe(f);
            if (tab >= 0) { current.tab = tab; current.sub = 0; current.page = 0; }
            PixelBase.Front(current); current.Invalidate();
        }
        Wardrobe(FrogForm f) : base(f, W, H) { Text = "Pistache - Garde-robe"; items = Catalog.All(f.Spr); }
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
        void TakeAllOff() { foreach (var s in TabSlots[1]) Wear(s, ""); Wear("hat", "none"); }
        void Pick(ShopItem it)
        {
            if (!Owned(it)) { frog.ShowShopItem(it.Id); return; }   // locked: the shop, with it tried on
            string none = NoneOf(it.Slot);
            if (Current(it.Slot) == it.Value && none != null && it.Value != none) Wear(it.Slot, none);   // worn: a click takes it off
            else Wear(it.Slot, it.Value);
        }

        // ------------------------------------------------------------ drawing
        List<ShopItem> List()
        {
            string[] slots = TabSlots[tab]; string slot = slots[Math.Min(sub, slots.Length - 1)];
            var l = items.FindAll(i => i.Slot == slot && (i.Cat == 3 || i.Cat == 4));
            // owned first (in shop order), then the locked ones
            var owned = l.FindAll(i => Owned(i)); owned.AddRange(l.FindAll(i => !Owned(i))); return owned;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            px = new int[pw * ph]; cells.Clear();
            Header("GARDE-ROBE");
            HeaderButtons(closeRect, minRect);
            int soft = 0x7E7660, line = 0xC9BC8E, green = 0x4E9A3C, ink = 0x2B2340;
            // her, big, on a little stage
            Box(6, 28, 96, 156, 0xE9F5DC, 0xC9DDB0, 3); for (int x = 10; x < 98; x++) for (int y = 0; y < 3; y++) Set(x, 140 + y, Rgb(0xC9DDB0));
            var p = frog.PetData;
            string key = string.Join(",", new[] { Current("hat"), Current("glasses"), Current("scarf"), Current("bow"), Current("outfit"), Current("mask"), Current("skin"), Current("pattern"), Current("patcolor"), Current("eyes"), Current("belly") });
            if (key != previewKey || preview == null)
            {
                if (preview != null) preview.Dispose();
                var look = new Pet { Skin = p.Skin, Pattern = p.Pattern, PatternColor = p.PatternColor, Eyes = p.Eyes, Belly = p.Belly };
                preview = frog.TryOn(look, Current("hat"), Current("glasses"), Current("scarf"), Current("bow"), Current("outfit"), Current("mask")); previewKey = key;
            }
            for (int y = 0; y < Math.Min(45, preview.Height); y++) for (int x = 0; x < Math.Min(40, preview.Width); x++) { var c = preview.GetPixel(x, y); if (c.A > 128) for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) Set(14 + x * 2 + a, 52 + y * 2 + b, c.ToArgb()); }
            string tl = "Tout enlever"; offRect = new Rectangle(14, 160, 80, 14);
            Box(offRect.X, offRect.Y, offRect.Width, offRect.Height, 0xFFFDF4, line, 2); PTextM(tl, 54 - TextWM(tl) / 2, 163, soft, 0);
            // tabs
            int tx = 110;
            for (int i = 0; i < Tabs.Length; i++)
            {
                int w = TextWM(Tabs[i]) + 10; bool on = i == tab; tabRects[i] = new Rectangle(tx, 28, w, 14);
                Box(tx, 28, w, 14, on ? 0x7BC043 : 0xFFFDF4, on ? 0x2F6B3A : line, 2); PTextM(Tabs[i], tx + 5, 31, on ? 0xFFFFFF : soft, 0);
                tx += w + 3;
            }
            // sub-shelves when a tab holds several things
            string[] slots = TabSlots[tab]; for (int i = 0; i < subRects.Length; i++) subRects[i] = Rectangle.Empty;
            int gy = 46;
            if (slots.Length > 1)
            {
                int sx = 110;
                for (int i = 0; i < slots.Length; i++)
                {
                    bool on = i == sub; int w = tab == 1 ? 34 : TextWM(SubNames[i]) + 10; subRects[i] = new Rectangle(sx, 46, w, 15);
                    Box(sx, 46, w, 15, on ? 0xE9F5DC : 0xFFFDF4, on ? green : line, 2);
                    if (tab == 1) PIcon(SubIcons[i], sx + w / 2, 53, w - 4, 12, !on); else PTextM(SubNames[i], sx + 5, 49, on ? 0x2F6B3A : soft, 0);
                    sx += w + 3;
                }
                gy = 65;
            }
            // owned things, the worn one ticked, locked ones greyed with their price
            var list = List(); int per = slots.Length > 1 ? 8 : 12, pages = Math.Max(1, (list.Count + per - 1) / per); page = Math.Min(page, pages - 1);
            for (int k = 0; k < per && page * per + k < list.Count; k++)
            {
                var it = list[page * per + k]; int bx = 110 + (k % 4) * 46, by = gy + (k / 4) * 42;
                bool owned = Owned(it), worn = Current(it.Slot) == it.Value;
                Box(bx, by, 43, 39, worn ? 0xE9F5DC : owned ? 0xFFFDF4 : 0xEDE8DA, worn ? green : it == hover ? 0x8A7E5A : line, 2);
                PIcon(it.Icon, bx + 21, by + 15, 36, 20, !owned);
                if (worn)
                {
                    for (int yy = -4; yy <= 4; yy++) for (int xx = -4; xx <= 4; xx++) { double d = Math.Sqrt(xx * xx + yy * yy); if (d <= 4.4) Set(bx + 36 + xx, by + 6 + yy, Rgb(d > 3.5 ? 0x2F6B3A : 0x7BC043)); }
                    int[] ck = { -2, 0, -1, 1, 0, 2, 1, 1, 2, 0, 3, -1 }; for (int q = 0; q < ck.Length; q += 2) Set(bx + 35 + ck[q], by + 6 + ck[q + 1], Rgb(0xFFFFFF));
                    PTextM("Porté", bx + 22 - TextWM("Porté") / 2, by + 29, 0x2F6B3A, 0);
                }
                else if (!owned)
                {
                    string pr = it.Price.ToString(); int w = 8 + TextWM(pr);
                    PIcon("coin", bx + 22 - w / 2 + 2, by + 32, 6, 6, false); PTextM(pr, bx + 22 - w / 2 + 7, by + 29, 0x8A7E5A, 0);
                }
                cells.Add(new KeyValuePair<Rectangle, ShopItem>(new Rectangle(bx, by, 43, 39), it));
            }
            prevRect = nextRect = Rectangle.Empty;
            if (pages > 1)
            {
                string pg = (page + 1) + "/" + pages; int py = H - 15; PTextM(pg, 202 - TextWM(pg) / 2, py + 2, soft, 0);
                if (page > 0) { prevRect = new Rectangle(172, py, 14, 12); Box(172, py, 14, 12, 0x7BC043, green, 2); PText("<", 176, py + 3, 0xFFFFFF, 0); }
                if (page < pages - 1) { nextRect = new Rectangle(218, py, 14, 12); Box(218, py, 14, 12, 0x7BC043, green, 2); PText(">", 222, py + 3, 0xFFFFFF, 0); }
            }
            // the name of the thing under the mouse
            if (hover != null)
            {
                string nm = hover.Name.Substring(0, 1) + hover.Name.Substring(1).ToLowerInvariant(); if (!Owned(hover)) nm += " · à la boutique";
                PTextM(PixDraw.Fit(nm, 180), 110, H - 13 - (pages > 1 ? 12 : 0), ink, 0);
            }
            Blit(e);
        }
        ShopItem CellAt(Point pt) { foreach (var c in cells) if (c.Key.Contains(pt)) return c.Value; return null; }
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
            for (int i = 0; i < tabRects.Length; i++) if (tabRects[i].Contains(pt)) { tab = i; sub = 0; page = 0; Invalidate(); return; }
            for (int i = 0; i < subRects.Length; i++) if (subRects[i].Contains(pt)) { sub = i; page = 0; Invalidate(); return; }
            if (prevRect.Contains(pt)) { page--; Invalidate(); return; }
            if (nextRect.Contains(pt)) { page++; Invalidate(); return; }
            if (offRect.Contains(pt)) { TakeAllOff(); Invalidate(); return; }
            var it = CellAt(pt); if (it != null) { Pick(it); Invalidate(); }
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            var pt = new Point(e.X / S, e.Y / S); var h = CellAt(pt);
            bool hand = h != null || closeRect.Contains(pt) || minRect.Contains(pt) || offRect.Contains(pt) || prevRect.Contains(pt) || nextRect.Contains(pt);
            foreach (var r in tabRects) if (r.Contains(pt)) hand = true; foreach (var r in subRects) if (r.Contains(pt)) hand = true;
            Cursor = hand ? Cursors.Hand : Cursors.Default;
            if (h != hover) { hover = h; Invalidate(); }
        }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); base.OnKeyDown(e); }
    }
}
