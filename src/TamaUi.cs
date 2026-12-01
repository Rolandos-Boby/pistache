// Tamagotchi windows and helpers: shower head, ball, health book, shop, look / creation window, recolouring.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Pistache
{
    // ------------------------------------------------------------------ colours of the frog (body, pattern, eyes, belly)
    static class Looks
    {
        public static readonly string[] SkinNames = { "Vert prairie", "Vert menthe", "Bleu lagon", "Rose bonbon", "Jaune citron", "Violet", "Orange", "Gris perle" };
        static readonly double[][] SkinHsl = { null, new[] { 140, 1.0, 0 }, new[] { 200, 1.0, 0 }, new[] { 335, 0.9, 0.05 }, new[] { 58, 1.1, 0.04 }, new[] { 275, 0.8, 0 }, new[] { 28, 1.0, 0.02 }, new[] { 100, 0.15, 0.03 } };
        public static readonly int[] BaseGreens = { 0x2F6B3A, 0x4E9A3C, 0x7BC043, 0x95D150, 0xCDEB7A };
        public static readonly int[] BaseBelly = { 0xFCEEB2, 0xE6BD5D, 0xC28E5C };
        public static readonly int[] BaseEyes = { 0xEFA448, 0xB8642E };
        public static readonly string[] PatternNames = { "Aucun", "Taches", "Rayures", "Petits points", "Poison" };
        public static readonly string[] PatternColorNames = { "Ton foncé", "Noir", "Rouge", "Orange", "Jaune", "Bleu", "Violet", "Blanc" };
        public static readonly int[] PatternColors = { -1, 0x1E1E28, 0xD8343F, 0xE8873A, 0xF2C94C, 0x2F78B0, 0x6E4FA0, 0xF4F4EE };
        public static readonly string[] EyeNames = { "Ambre", "Rouge", "Bleu", "Vert", "Violet", "Doré" };
        public static readonly int[][] EyeColors = { new[] { 0xEFA448, 0xB8642E }, new[] { 0xE0574A, 0xA33A30 }, new[] { 0x6EC1F0, 0x2F78B0 }, new[] { 0x8ED15A, 0x4E9A3C }, new[] { 0xB38CE0, 0x6E4FA0 }, new[] { 0xF6D55C, 0xC9952B } };
        public static readonly string[] BellyNames = { "Crème", "Blanc", "Rose", "Jaune", "Bleu ciel", "Menthe" };
        public static readonly int[][] BellyColors = { new[] { 0xFCEEB2, 0xE6BD5D, 0xC28E5C }, new[] { 0xF7F7F2, 0xD9DDE2, 0xAEB4BC }, new[] { 0xFBD3E3, 0xF0A6C2, 0xC97A98 }, new[] { 0xFFF3A8, 0xF2D35E, 0xC9A43C }, new[] { 0xD6EEFA, 0xA6D4EE, 0x6FA4C4 }, new[] { 0xD8F5DC, 0xA8E0B2, 0x6FB57E } };
        static readonly int[][] Spots = { new[] { 11, 18 }, new[] { 27, 19 }, new[] { 15, 26 }, new[] { 25, 27 }, new[] { 20, 16 }, new[] { 8, 24 }, new[] { 32, 24 } };

        public static int[] Skin(int i)
        {
            if (i <= 0 || i >= SkinHsl.Length) return (int[])BaseGreens.Clone();
            var p = SkinHsl[i]; var o = new int[5];
            for (int k = 0; k < 5; k++) { double h, s, l; ToHsl(BaseGreens[k], out h, out s, out l); o[k] = FromHsl(p[0], Math.Min(1, s * p[1]), Math.Max(0, Math.Min(1, l + p[2]))); }
            return o;
        }
        // young ones are a deeper green, old ones a bit faded
        public static int[] AgeSkin(int[] skin, int stage)
        {
            double dl = stage == 0 ? -0.07 : stage == 1 ? -0.04 : 0, sm = stage == 5 ? 0.8 : stage >= 6 ? 0.6 : 1;
            if (dl == 0 && sm == 1) return skin;
            var o = new int[skin.Length];
            for (int k = 0; k < skin.Length; k++) { double h, s, l; ToHsl(skin[k], out h, out s, out l); o[k] = FromHsl(h - (stage >= 5 ? 4 : 0), s * sm, Math.Max(0, Math.Min(1, l + dl))); }
            return o;
        }
        // warm towards red (the angry / effort colour), always through the short way around the colour wheel
        public static int Heat(int rgb, double t)
        {
            if (t <= 0) return rgb;
            double h, s, l; ToHsl(rgb, out h, out s, out l);
            double target = h > 184 ? 364 : 4;
            return FromHsl((h + (target - h) * t + 360) % 360, Math.Min(1, s * (1 + 0.15 * t) + (s < 0.2 ? 0.5 * t : 0)), Math.Min(1, l + 0.02 * t));
        }
        // pattern drawn on the light green parts, in frame coordinates (before the breathing shift)
        public static bool InPattern(int kind, int x, int y)
        {
            switch (kind)
            {
                case 1: foreach (var sp in Spots) if (Math.Sqrt((x - sp[0]) * (x - sp[0]) + (y - sp[1]) * (y - sp[1])) < 1.9) return true; return false;
                case 2: return y < 26 && ((int)Math.Floor((x + y * 0.4) / 3.0)) % 3 == 0;
                case 3: return (x * 7 + y * 13) % 17 == 0;
                case 4: foreach (var sp in Spots) if (Math.Sqrt((x - sp[0]) * (x - sp[0]) + (y - sp[1]) * (y - sp[1])) < 2.6) return true; return false;
            }
            return false;
        }
        public static int PatternColor(Pet p, int[] skin)
        {
            int c = PatternColors[Math.Max(0, Math.Min(PatternColors.Length - 1, p.PatternColor))];
            if (c >= 0) return c;
            return p.Pattern == 3 ? skin[4] : skin[1];
        }

        public static void ToHsl(int rgb, out double h, out double s, out double l)
        {
            double r = ((rgb >> 16) & 255) / 255.0, g = ((rgb >> 8) & 255) / 255.0, b = (rgb & 255) / 255.0;
            double mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b)); h = 0; s = 0; l = (mx + mn) / 2;
            if (mx != mn)
            {
                double d = mx - mn; s = l > 0.5 ? d / (2 - mx - mn) : d / (mx + mn);
                h = mx == r ? (g - b) / d + (g < b ? 6 : 0) : mx == g ? (b - r) / d + 2 : (r - g) / d + 4; h *= 60;
            }
        }
        public static int FromHsl(double h, double s, double l)
        {
            Func<double, double> f = delegate (double n) { double k = (n + h / 30) % 12, a = s * Math.Min(l, 1 - l); return l - a * Math.Max(-1, Math.Min(Math.Min(k - 3, 9 - k), 1)); };
            int r = (int)Math.Round(f(0) * 255), g = (int)Math.Round(f(8) * 255), b = (int)Math.Round(f(4) * 255);
            return (Math.Max(0, Math.Min(255, r)) << 16) | (Math.Max(0, Math.Min(255, g)) << 8) | Math.Max(0, Math.Min(255, b));
        }

        // build the 5 heat levels of the sprite sheet with this frog's look
        public static Bitmap[] Build(Bitmap source, Pet p, int fw, int fh, int cols, int[] shiftByIndex, int heats, int stage = 4)
        {
            int w = source.Width, h = source.Height;
            var src = source.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var px = new int[w * h]; Marshal.Copy(src.Scan0, px, 0, px.Length); source.UnlockBits(src);
            int[] skin = AgeSkin(Skin(p.Skin), stage), eyes = EyeColors[Math.Max(0, Math.Min(EyeColors.Length - 1, p.Eyes))], belly = BellyColors[Math.Max(0, Math.Min(BellyColors.Length - 1, p.Belly))];
            int pat = PatternColor(p, skin);
            var map = new Dictionary<int, int>();
            for (int k = 0; k < 5; k++) map[BaseGreens[k]] = k;            // value = skin index
            var fixedMap = new Dictionary<int, int>();
            for (int k = 0; k < 3; k++) fixedMap[BaseBelly[k]] = belly[k];
            for (int k = 0; k < 2; k++) fixedMap[BaseEyes[k]] = eyes[k];
            var outs = new Bitmap[heats];
            for (int lv = 0; lv < heats; lv++)
            {
                double t = heats > 1 ? lv / (double)(heats - 1) : 0;
                var heated = new int[5]; for (int k = 0; k < 5; k++) heated[k] = Heat(skin[k], t);
                int heatedPat = Heat(pat, t);
                var o = new int[px.Length];
                for (int i = 0; i < px.Length; i++)
                {
                    int a = px[i] & unchecked((int)0xFF000000), rgb = px[i] & 0xFFFFFF;
                    if (a == 0) { o[i] = 0; continue; }
                    int si, f;
                    if (map.TryGetValue(rgb, out si))
                    {
                        int c = heated[si];
                        if (p.Pattern > 0 && (si == 2 || si == 3))
                        {
                            int x = i % w, y = i / w, fx = x % fw, fy = y % fh, idx = (y / fh) * cols + (x / fw);
                            int sh = idx < shiftByIndex.Length ? shiftByIndex[idx] : 0;
                            if (InPattern(p.Pattern, fx, fy - sh)) c = heatedPat;
                        }
                        o[i] = a | c;
                    }
                    else if (fixedMap.TryGetValue(rgb, out f)) o[i] = a | f;
                    else o[i] = px[i];
                }
                var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                var bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                Marshal.Copy(o, 0, bd.Scan0, o.Length); bmp.UnlockBits(bd);
                outs[lv] = bmp;
            }
            return outs;
        }
    }

    // ------------------------------------------------------------------ shower head following the cursor
    class ShowerForm : Form
    {
        public ShowerForm(Sprites spr) { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; Cursor = spr.GrabHand; }
        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOPMOST; return cp; } }
        protected override bool ShowWithoutActivation { get { return true; } }
        // any tool sprite held in the hand (the cursor at hx,hy of the sprite)
        public void DrawSprite(Sprites spr, string key, Point cur, int s, int hx, int hy)
        {
            Rectangle r = spr.Overlays[key];
            using (var bmp = new Bitmap((r.Width + 16) * s, (r.Height + 16) * s, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(spr.Over, new Rectangle(8 * s, 8 * s, r.Width * s, r.Height * s), r, GraphicsUnit.Pixel);
                using (var b = new SolidBrush(Color.FromArgb(1, 0, 0, 0))) g.FillEllipse(b, (8 + hx - 7) * s, (8 + hy - 7) * s, 14 * s, 14 * s);
                Native.Present(this, bmp, cur.X - (8 + hx) * s, cur.Y - (8 + hy) * s);
            }
        }
        // round shower head held by its handle (the cursor), lots of separate little drops falling in a cone
        public void Draw(Sprites spr, Point cur, int s, long now, bool gold = false)
        {
            const int W = 30, H = 84, HX = 7, HY = 1;
            using (var bmp = new Bitmap(W * s, H * s, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                Rectangle hd = spr.Overlays[gold && spr.Overlays.ContainsKey("douche_gold") ? "douche_gold" : "douche"], d1 = spr.Overlays["wdot"], d2 = spr.Overlays["wdot2"];
                double t = now / 1000.0;
                for (int i = 0; i < (gold ? 52 : 34); i++)
                {
                    double ph = (i * 0.618034) % 1.0, k = (t * 1.25 + ph) % 1.0;
                    int col = (i * 5) % 11 - 5;                       // -5..5 under the holes
                    double y = HY + 12 + k * (H - 14);
                    double x = HX + 8 + col * (1 + (y - HY - 12) / 70.0);
                    var dr = i % 3 == 0 ? d2 : d1;
                    g.DrawImage(spr.Over, new Rectangle((int)x * s, (int)y * s, dr.Width * s, dr.Height * s), dr, GraphicsUnit.Pixel);
                }
                g.DrawImage(spr.Over, new Rectangle(HX * s, HY * s, hd.Width * s, hd.Height * s), hd, GraphicsUnit.Pixel);
                // invisible area around the handle, so the cursor stays the closed hand even when moving fast
                using (var b = new SolidBrush(Color.FromArgb(1, 0, 0, 0))) g.FillEllipse(b, (HX + 14 - 7) * s, 0, 14 * s, 14 * s);
                Native.Present(this, bmp, cur.X - (HX + 14) * s, cur.Y - (HY + 1) * s);
            }
        }
    }

    // ------------------------------------------------------------------ small helpers for the cute windows
    static class Cute
    {
        public static Panel Header(Form f, string title, string sub, Bitmap portrait, int width)
        {
            var head = new Panel { Location = new Point(0, 0), Size = new Size(width, 84), BackColor = Theme.Green };
            head.Paint += delegate (object o, PaintEventArgs e)
            {
                var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(Color.FromArgb(40, 255, 255, 255))) { g.FillEllipse(b, width - 130, -40, 160, 110); g.FillEllipse(b, width - 210, 50, 60, 40); }
                if (portrait != null) { g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(portrait, 14, 84 - portrait.Height); g.PixelOffsetMode = PixelOffsetMode.Default; }
                TextRenderer.DrawText(g, title, Theme.Font(16f, true), new Point(100, 14), Color.White);
                TextRenderer.DrawText(g, sub, Theme.Font(9f, false), new Point(103, 50), Theme.GreenLight);
            };
            f.Controls.Add(head); return head;
        }
        public static void Bar(Graphics g, Rectangle r, double v, Color c)
        {
            using (var path = Theme.Round(r, r.Height / 2f)) using (var b = new SolidBrush(Color.FromArgb(232, 226, 204))) g.FillPath(b, path);
            var fr = new Rectangle(r.X, r.Y, Math.Max(r.Height, (int)(r.Width * Math.Max(0, Math.Min(1, v / 100.0)))), r.Height);
            using (var path = Theme.Round(fr, r.Height / 2f)) using (var b = new SolidBrush(c)) g.FillPath(b, path);
        }
        public static void Icon(Graphics g, Sprites spr, string key, Rectangle dst)
        {
            Rectangle ir; if (!spr.Overlays.TryGetValue(key, out ir)) return;
            g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            float z = Math.Min(dst.Width / (float)ir.Width, dst.Height / (float)ir.Height);
            var d = new RectangleF(dst.X + (dst.Width - ir.Width * z) / 2, dst.Y + (dst.Height - ir.Height * z) / 2, ir.Width * z, ir.Height * z);
            g.DrawImage(spr.Over, d, ir, GraphicsUnit.Pixel);
            g.PixelOffsetMode = PixelOffsetMode.Default;
        }
    }

    // ------------------------------------------------------------------ health book
    class CarnetForm : Form
    {
        FrogForm frog; Timer t;
        public CarnetForm(FrogForm f)
        {
            frog = f; var p = f.PetData;
            Text = "Carnet de santé de " + p.Name; Icon = f.AppIcon;
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Cream; DoubleBuffered = true; AutoScaleMode = AutoScaleMode.None; ClientSize = new Size(480, 616);
            Cute.Header(this, p.Name, p.StageName + " · " + Math.Floor(p.AgeDays) + " jour(s) · " + p.Coins + " petites pièces", Theme.Portrait(f, "happy_0", 2), 480);
            t = new Timer { Interval = 1000 }; t.Tick += delegate { Invalidate(); }; t.Start();
            var close = new CuteButton("Fermer", true) { Location = new Point(480 - 126, 616 - 46), Width = 110 }; close.Click += delegate { Close(); }; Controls.Add(close);
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { t.Stop(); base.OnFormClosed(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            var p = frog.PetData; var spr = frog.Spr; int y = 100;
            TextRenderer.DrawText(g, "Comment elle va", Theme.Font(11f, true), new Point(20, y), Theme.GreenDark); y += 28;
            object[][] rows = { new object[] { "heart", "Bonheur", p.Joy, Color.FromArgb(232, 112, 122) }, new object[] { "btn_food", "Ventre", p.Food, Color.FromArgb(142, 209, 90) },
                                new object[] { "drop", "Propreté", p.Clean, Color.FromArgb(110, 193, 240) }, new object[] { "bolt", "Énergie", p.Energy, Color.FromArgb(246, 213, 92) } };
            foreach (var r in rows)
            {
                Cute.Icon(g, spr, (string)r[0], new Rectangle(22, y, 18, 18));
                TextRenderer.DrawText(g, (string)r[1], Theme.Font(9.5f, false), new Point(46, y), Theme.Ink);
                Cute.Bar(g, new Rectangle(140, y + 3, 260, 12), (double)r[2], (Color)r[3]);
                TextRenderer.DrawText(g, ((int)(double)r[2]) + " %", Theme.Font(8.5f, false), new Point(410, y), Theme.Muted);
                y += 28;
            }
            if (p.Sick) { TextRenderer.DrawText(g, "Elle est malade : donne-lui un médicament (Soins).", Theme.Font(9f, true), new Point(22, y), Color.FromArgb(200, 70, 60)); y += 22; }
            if (p.Craving != null) { TextRenderer.DrawText(g, "Elle a envie d'une " + (p.Craving == "libellule" ? "libellule" : "sauterelle") + " !", Theme.Font(9f, true), new Point(22, y), Theme.GreenDark); y += 22; }
            y += 8;
            TextRenderer.DrawText(g, "Souvenirs", Theme.Font(11f, true), new Point(20, y), Theme.GreenDark); y += 26;
            string[] memo = { p.Flies + " mouches gobées", p.Files + " fichiers avalés", p.Showers + " douches", p.Balls + " balles attrapées", p.Throws + " fois lancée", p.Tasks + " tâches de Claude", Math.Round(p.RunMinutes / 60, 1) + " h passées ensemble", "Croissance : " + (int)p.Xp + " points" };
            for (int i = 0; i < memo.Length; i++) TextRenderer.DrawText(g, "• " + memo[i], Theme.Font(9f, false), new Point(26 + (i % 2) * 220, y + (i / 2) * 22), Theme.Ink);
            y += 4 * 22 + 12;
            TextRenderer.DrawText(g, "Badges", Theme.Font(11f, true), new Point(20, y), Theme.GreenDark); y += 26;
            for (int i = 0; i < Pet.BadgeList.Length; i++)
            {
                bool on = p.Badges.Contains(Pet.BadgeList[i][0]);
                var rc = new Rectangle(22 + (i % 2) * 222, y + (i / 2) * 30, 214, 26);
                using (var path = Theme.Round(rc, 13)) using (var b = new SolidBrush(on ? Theme.GreenLight : Color.FromArgb(238, 234, 220))) g.FillPath(b, path);
                TextRenderer.DrawText(g, (on ? "★ " : "☆ ") + Pet.BadgeList[i][1], Theme.Font(8.5f, on), new Rectangle(rc.X + 8, rc.Y, rc.Width - 8, rc.Height), on ? Theme.GreenDark : Theme.Muted, TextFormatFlags.VerticalCenter);
            }
        }
    }

    // ------------------------------------------------------------------ shop
    class ShopForm : Form
    {
        FrogForm frog; Label coins;
        static readonly string[][] Items = { new[] { "sauterelle", "Sauterelle", "m_hop", "Bien nourrissante, elle saute partout" }, new[] { "libellule", "Libellule", "m_drag", "La rend toute joyeuse" },
                                              new[] { "doree", "Libellule dorée", "m_gold", "Rare : gros bonus + 10 pièces" }, new[] { "medicament", "Médicament", "m_pill", "Soigne quand elle est malade" } };
        static readonly int[] Prices = { Pet.FoodPrice[1], Pet.FoodPrice[2], Pet.FoodPrice[3], Pet.MedicinePrice };
        public ShopForm(FrogForm f)
        {
            frog = f;
            Text = "Boutique"; Icon = f.AppIcon;
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Cream; DoubleBuffered = true; AutoScaleMode = AutoScaleMode.None; ClientSize = new Size(460, 128 + Items.Length * 70 + 54);
            Cute.Header(this, "Boutique", "Dépense tes petites pièces pour " + f.PetData.Name, Theme.Portrait(f, "happy_0", 2), 460);
            coins = new Label { Location = new Point(20, 98), AutoSize = true, Font = Theme.Font(10f, true), ForeColor = Theme.GreenDark, BackColor = Color.Transparent };
            Controls.Add(coins);
            for (int i = 0; i < Items.Length; i++)
            {
                int k = i; int y = 128 + i * 70;
                var row = new Panel { Location = new Point(14, y), Size = new Size(432, 62), BackColor = Theme.Cream };
                row.Paint += delegate (object o, PaintEventArgs e)
                {
                    var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var path = Theme.Round(new RectangleF(0.5f, 0.5f, row.Width - 1.5f, row.Height - 1.5f), 14)) { using (var b = new SolidBrush(Theme.Card)) g.FillPath(b, path); using (var pen = new Pen(Theme.Line)) g.DrawPath(pen, path); }
                    Cute.Icon(g, frog.Spr, Items[k][2], new Rectangle(12, 11, 40, 40));
                    TextRenderer.DrawText(g, Items[k][1] + "  ·  " + Prices[k] + " pièces", Theme.Font(10f, true), new Point(64, 10), Theme.Ink);
                    TextRenderer.DrawText(g, Items[k][3] + " · tu en as " + frog.PetData.Count(Items[k][0]), Theme.Font(8.5f, false), new Rectangle(64, 34, row.Width - 64 - 110, 20), Theme.Muted, TextFormatFlags.EndEllipsis);
                };
                var buy = new CuteButton("Acheter", true) { Location = new Point(row.Width - 104, 15), Width = 90 };
                buy.Click += delegate { if (frog.PetData.Buy(Items[k][0], Prices[k])) { frog.PetData.Save(); Refresh2(); } else { coins.Text = "Pas assez de petites pièces…"; } };
                row.Controls.Add(buy); Controls.Add(row);
            }
            var close = new CuteButton("Fermer", true) { Location = new Point(460 - 126, ClientSize.Height - 46), Width = 110 }; close.Click += delegate { Close(); }; Controls.Add(close);
            Refresh2();
        }
        void Refresh2() { coins.Text = "Tu as " + frog.PetData.Coins + " petites pièces"; foreach (Control c in Controls) c.Invalidate(); }
    }

    // ------------------------------------------------------------------ look (also the creation window on first launch)
    class CustomizeForm : Form
    {
        FrogForm frog; Pet draft; PictureBox preview; TextBox name; bool first;
        public CustomizeForm(FrogForm f, bool firstTime)
        {
            frog = f; first = firstTime;
            var p = f.PetData;
            draft = new Pet { Name = p.Name, Skin = p.Skin, Pattern = p.Pattern, PatternColor = p.PatternColor, Eyes = p.Eyes, Belly = p.Belly, Personality = p.Personality };
            Text = first ? "Bienvenue ! Crée ta grenouille" : "Apparence de " + p.Name; Icon = f.AppIcon;
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Cream; Font = Theme.Font(9.5f, false); AutoScaleMode = AutoScaleMode.None; ClientSize = new Size(720, first ? 570 : 300);
            preview = new PictureBox { Location = new Point(20, 20), Size = new Size(220, 220), BackColor = Theme.Card, BorderStyle = BorderStyle.FixedSingle };
            Controls.Add(preview);
            Controls.Add(new Label { Text = first ? "Bienvenue !\nDonne-lui un nom et choisis son apparence. Tu pourras tout changer plus tard." : "Change son apparence quand tu veux.", Location = new Point(20, 250), Size = new Size(220, 90), ForeColor = Theme.Muted });
            int x = 268, y = 18;
            Controls.Add(new Label { Text = "Son nom", Location = new Point(x, y), AutoSize = true, Font = Theme.Font(10f, true), ForeColor = Theme.GreenDark });
            name = new TextBox { Location = new Point(x, y + 24), Width = 200, Text = draft.Name, MaxLength = 24 }; Controls.Add(name);
            y += 62;
            if (first) {
            y = Swatches("Couleur de peau", x, y, Looks.SkinNames.Length, delegate (int i) { var c = Looks.Skin(i)[2]; return Color.FromArgb((c >> 16) & 255, (c >> 8) & 255, c & 255); }, delegate { return draft.Skin; }, delegate (int i) { draft.Skin = i; }, Looks.SkinNames);
            y = Choices("Motif", x, y, Looks.PatternNames, delegate { return draft.Pattern; }, delegate (int i) { draft.Pattern = i; });
            y = Swatches("Couleur du motif", x, y, Looks.PatternColors.Length, delegate (int i) { int c = i == 0 ? Looks.Skin(draft.Skin)[1] : Looks.PatternColors[i]; return Color.FromArgb((c >> 16) & 255, (c >> 8) & 255, c & 255); }, delegate { return draft.PatternColor; }, delegate (int i) { draft.PatternColor = i; }, Looks.PatternColorNames);
            y = Swatches("Couleur des yeux", x, y, Looks.EyeColors.Length, delegate (int i) { int c = Looks.EyeColors[i][0]; return Color.FromArgb((c >> 16) & 255, (c >> 8) & 255, c & 255); }, delegate { return draft.Eyes; }, delegate (int i) { draft.Eyes = i; }, Looks.EyeNames);
            y = Swatches("Couleur du ventre", x, y, Looks.BellyColors.Length, delegate (int i) { int c = Looks.BellyColors[i][0]; return Color.FromArgb((c >> 16) & 255, (c >> 8) & 255, c & 255); }, delegate { return draft.Belly; }, delegate (int i) { draft.Belly = i; }, Looks.BellyNames);
            }
            y = Choices("Personnalité", x, y, Pet.PersonalityNames, delegate { return draft.Personality; }, delegate (int i) { draft.Personality = i; });
            var ok = new CuteButton(first ? "C'est parti !" : "Enregistrer", true) { Location = new Point(720 - 150, ClientSize.Height - 50), Width = 130 };
            ok.Click += delegate { Save(); };
            Controls.Add(ok);
            if (!first) { var cancel = new CuteButton("Annuler", false) { Location = new Point(720 - 270, ClientSize.Height - 50), Width = 110 }; cancel.Click += delegate { Close(); }; Controls.Add(cancel); }
            UpdatePreview();
        }
        delegate Color ColorOf(int i); delegate int Getter(); delegate void Setter(int i);
        int Swatches(string title, int x, int y, int n, ColorOf color, Getter get, Setter set, string[] names)
        {
            Controls.Add(new Label { Text = title, Location = new Point(x, y), AutoSize = true, Font = Theme.Font(10f, true), ForeColor = Theme.GreenDark });
            var tip = new ToolTip();
            for (int i = 0; i < n; i++)
            {
                int k = i;
                var b = new Panel { Location = new Point(x + i * 44, y + 24), Size = new Size(36, 36), Cursor = Cursors.Hand, BackColor = Theme.Cream };
                b.Paint += delegate (object o, PaintEventArgs e)
                {
                    var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var br = new SolidBrush(color(k))) g.FillEllipse(br, 4, 4, 27, 27);
                    using (var pen = new Pen(get() == k ? Theme.GreenDark : Theme.Line, get() == k ? 3f : 1.2f)) g.DrawEllipse(pen, 3, 3, 29, 29);
                };
                b.Click += delegate { set(k); UpdatePreview(); foreach (Control c in Controls) c.Invalidate(); };
                tip.SetToolTip(b, names[k]);
                Controls.Add(b);
            }
            return y + 70;
        }
        int Choices(string title, int x, int y, string[] names, Getter get, Setter set)
        {
            Controls.Add(new Label { Text = title, Location = new Point(x, y), AutoSize = true, Font = Theme.Font(10f, true), ForeColor = Theme.GreenDark });
            int cx = x;
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                var b = new CuteButton(names[i], get() == i) { Location = new Point(cx, y + 24), Width = TextRenderer.MeasureText(names[i], Theme.Font(9.5f, true)).Width + 18, Height = 30 };
                if (cx + b.Width > ClientSize.Width - 10 && cx > x) { cx = x; y += 36; b.Location = new Point(cx, y + 24); }
                b.Click += delegate { set(k); foreach (Control c in Controls) { var cb = c as CuteButton; if (cb != null && Array.IndexOf(names, cb.Text) >= 0) { cb.Primary = cb.Text == names[k]; cb.Invalidate(); } } UpdatePreview(); };
                Controls.Add(b); cx += b.Width + 5;
            }
            return y + 66;
        }
        void UpdatePreview()
        {
            var spr = frog.Spr;
            var sheets = Looks.Build(spr.StageBase(spr.Stage), draft, spr.FW, spr.FH, spr.Cols, spr.ShiftByIndex, 1, spr.Stage);
            var src = spr.FrameRect("idle_0_0_0");
            var b = new Bitmap(220, 220);
            using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(sheets[0], new Rectangle(0, 0, 220, 220), src, GraphicsUnit.Pixel); }
            sheets[0].Dispose();
            var old = preview.Image; preview.Image = b; if (old != null) old.Dispose();
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { if (first && !frog.PetData.Created) { frog.PetData.Created = true; frog.PetData.Save(); } base.OnFormClosed(e); }
        void Save()
        {
            var p = frog.PetData;
            p.Name = string.IsNullOrWhiteSpace(name.Text) ? "Pistache" : name.Text.Trim();
            p.Skin = draft.Skin; p.Pattern = draft.Pattern; p.PatternColor = draft.PatternColor; p.Eyes = draft.Eyes; p.Belly = draft.Belly; p.Personality = draft.Personality;
            if (first) { p.PlaceAge(0, frog.S.Lifespan); p.Add("own:st_skin_" + p.Skin, 1); p.Add("own:st_pat_" + p.Pattern, 1); p.Add("own:st_pc_" + p.PatternColor, 1); p.Add("own:st_eye_" + p.Eyes, 1); p.Add("own:st_belly_" + p.Belly, 1); }          // everyone starts as a tadpole
            p.Created = true; p.Save();
            frog.Spr.ApplyLook(p);
            foreach (var f in FrogForm.All) f.Redraw();
            Close();
        }
    }
}
