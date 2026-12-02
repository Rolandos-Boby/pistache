// Pistache's book, in pixel art like the shop: her health (gauges), her memories, her badges.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Pistache
{
    class PixelBook : PixelBase
    {
        const int W = 236, H = 170;
        int tab; Timer t;
        Rectangle[] tabRects = new Rectangle[3]; Rectangle closeRect = new Rectangle(W - 17, 6, 12, 12), minRect = new Rectangle(W - 31, 6, 12, 12);
        static readonly string[] Tabs = { "SANTÉ", "SOUVENIRS", "BADGES" };
        public PixelBook(FrogForm f) : base(f, W, H)
        {
            Text = "Fiche de " + f.PetData.Name;
            t = new Timer { Interval = 1000 }; t.Tick += delegate { Invalidate(); }; t.Start();
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { t.Stop(); base.OnFormClosed(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); base.OnKeyDown(e); }
        protected override void OnMouseDown(MouseEventArgs e) { var pt = new Point(e.X / S, e.Y / S); if (e.Button == MouseButtons.Left && pt.Y < 22 && !closeRect.Contains(pt) && !minRect.Contains(pt)) DragWindow(); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            var pt = new Point(e.X / S, e.Y / S);
            if (closeRect.Contains(pt)) { Close(); return; }
            if (minRect.Contains(pt)) { WindowState = FormWindowState.Minimized; return; }
            for (int i = 0; i < 3; i++) if (tabRects[i].Contains(pt)) { tab = i; Invalidate(); return; }
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            var pt = new Point(e.X / S, e.Y / S); bool hand = closeRect.Contains(pt) || minRect.Contains(pt);
            foreach (var r in tabRects) if (r.Contains(pt)) hand = true;
            Cursor = hand ? Cursors.Hand : Cursors.Default;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            px = new int[W * H];
            var p = frog.PetData;
            Header(p.Name.ToUpperInvariant().Length > 14 ? p.Name.ToUpperInvariant().Substring(0, 14) : p.Name.ToUpperInvariant());
            string coins = p.Coins.ToString();
            PIcon("coin", W - 44 - TextW(coins) - 8, 11, 10, 10, false); PText(coins, W - 42 - TextW(coins), 8, 0xFFFFFF, 0x2F6B3A);
            HeaderButtons(closeRect, minRect);
            for (int i = 0; i < 3; i++)
            {
                int x = 6 + i * 76; bool sel = i == tab; tabRects[i] = new Rectangle(x, 25, 74, 14);
                Box(x, 25, 74, 14, sel ? 0xFFFDF4 : 0xE9E0BE, sel ? 0x7BC043 : 0xC9BC8E, 2);
                PText(Tabs[i], x + (74 - TextW(Tabs[i])) / 2, 29, sel ? 0x2F6B3A : 0x8A7E5A, 0);
            }
            if (tab == 0) PaintHealth(p); else if (tab == 1) PaintMemories(p); else PaintBadges(p);
            Blit(e);
        }
        void PaintHealth(Pet p)
        {
            // her portrait (as she is now) and who she is
            Box(6, 44, 70, 120, 0xFFFDF4, 0xC9BC8E, 3);
            var sheet = frog.Spr.Sheets[0]; var src = frog.Spr.FrameRect("happy_0");
            for (int y = 2; y < 40; y++) for (int x = 2; x < 38; x++) { var c = sheet.GetPixel(src.X + x, src.Y + y); if (c.A > 128) { Set(5 + x * 3 / 2, 44 + y * 3 / 2, c.ToArgb()); Set(6 + x * 3 / 2, 44 + y * 3 / 2, c.ToArgb()); Set(5 + x * 3 / 2, 45 + y * 3 / 2, c.ToArgb()); Set(6 + x * 3 / 2, 45 + y * 3 / 2, c.ToArgb()); } }
            string stage = Pet.StageNames[Math.Max(0, Math.Min(8, p.Stage))].ToUpperInvariant();
            if (stage.Length > 11) stage = stage.Substring(0, 11);
            PText(stage, 41 - TextW(stage) / 2, 108, 0x2F6B3A, 0);
            string age = (int)Math.Floor(p.AgeDays) + " JOUR" + (p.AgeDays >= 2 ? "S" : "");
            PText(age, 41 - TextW(age) / 2, 120, 0x8A7E5A, 0);
            string pers = Pet.PersonalityNames[Math.Max(0, Math.Min(4, p.Personality))].ToUpperInvariant();
            PText(pers, 41 - TextW(pers) / 2, 132, 0x8A7E5A, 0);
            if (p.Sick) PText("MALADE", 41 - TextW("MALADE") / 2, 148, 0xD8343F, 0);
            // the four gauges, with words
            object[][] rows = { new object[] { "g_joy", "BONHEUR", p.Joy, 0xE8707A }, new object[] { "m_eat", "VENTRE", p.Food, 0x8ED15A }, new object[] { "g_soap", "PROPRETÉ", p.Clean, 0x6EC1F0 }, new object[] { "bolt", "ÉNERGIE", p.Energy, 0xF0C43C } };
            int y0 = 46;
            foreach (var r in rows)
            {
                double v = (double)r[2];
                PIcon((string)r[0], 90, y0 + 6, 12, 12, false);
                PText((string)r[1], 100, y0, 0x34332C, 0);
                string pc = (int)Math.Round(v) + "%"; PText(pc, 228 - TextW(pc), y0, v < 25 ? 0xD8343F : 0x8A7E5A, 0);
                Bar(100, y0 + 10, 128, 7, v, (int)r[3]);
                y0 += 24;
            }
            string wish = p.Craving == "jeu" ? "ENVIE DE JOUER" : p.Craving == "calin" ? "ENVIE DE CÂLIN" : p.Craving != null ? "ENVIE : " + p.Craving.ToUpperInvariant() : null;
            if (wish != null) PText(wish, 100, y0 + 2, 0x2F6B3A, 0);
        }
        void PaintMemories(Pet p)
        {
            string[][] memo = {
                new[] { "m_hop", p.Flies + "", "MOUCHES" }, new[] { "ic_doc", p.Files + "", "FICHIERS" }, new[] { "douche", p.Showers + "", "DOUCHES" },
                new[] { "ball", p.Balls + "", "BALLES" }, new[] { "m_hoop", p.Hoops + "", "PANIERS" }, new[] { "m_tramp", p.Bounces + "", "TRAMPOLINE" },
                new[] { "btn_claude", p.Tasks + "", "TÂCHES CLAUDE" }, new[] { "heart", Math.Round(p.RunMinutes / 60, 1) + " H", "ENSEMBLE" }, new[] { "coin", p.Coins + "", "PIÈCES" } };
            for (int i = 0; i < memo.Length; i++)
            {
                int cx = 6 + (i % 3) * 76, cy = 44 + (i / 3) * 40;
                Box(cx, cy, 72, 37, 0xFFFDF4, 0xC9BC8E, 3);
                PIcon(memo[i][0], cx + 14, cy + 12, 16, 14, false);
                PText(memo[i][1], cx + 26, cy + 8, 0x2F6B3A, 0);
                string lab = memo[i][2].Length > 11 ? memo[i][2].Substring(0, 11) : memo[i][2];
                PText(lab, cx + (72 - TextW(lab)) / 2, cy + 24, 0x8A7E5A, 0);
            }
        }
        void PaintBadges(Pet p)
        {
            for (int i = 0; i < Pet.BadgeList.Length && i < 9; i++)
            {
                bool on = p.Badges.Contains(Pet.BadgeList[i][0]);
                int cx = 6 + (i % 3) * 76, cy = 44 + (i / 3) * 40;
                Box(cx, cy, 72, 37, on ? 0xEAF6DA : 0xEFEADA, on ? 0x7BC043 : 0xC9BC8E, 3);
                // a little star medal
                int sx = cx + 36, sy = cy + 10, col = on ? 0xF6D55C : 0xC9C3B0;
                for (int y = -5; y <= 5; y++) for (int x = -5; x <= 5; x++) { double a = Math.Atan2(y, x), r = Math.Sqrt(x * x + y * y), lim = 3 + 2.4 * Math.Pow(Math.Abs(Math.Cos(2.5 * a)), 2); if (r <= lim) Set(sx + x, sy + y, Rgb(r > lim - 1 ? (on ? 0xC9952B : 0xA8A08A) : col)); }
                string n = Pet.BadgeList[i][1].ToUpperInvariant(); if (n.Length > 11) n = n.Substring(0, 11);
                PText(n, cx + (72 - TextW(n)) / 2, cy + 18, on ? 0x2F6B3A : 0xA8A08A, 0);
                string d = Pet.BadgeList[i][2].ToUpperInvariant(); if (d.Length > 11) d = d.Substring(0, 11);
                PText(d, cx + (72 - TextW(d)) / 2, cy + 27, on ? 0x8A7E5A : 0xC0B9A0, 0);
            }
        }
    }
}
