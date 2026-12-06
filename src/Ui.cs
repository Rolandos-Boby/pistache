// Tray icon, cute pop-up menu, hat picker and settings window.
using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Pistache
{
    static class Theme
    {
        public static readonly Color Cream = Color.FromArgb(251, 247, 231);
        public static readonly Color Card = Color.FromArgb(255, 253, 244);
        public static readonly Color Green = Color.FromArgb(123, 192, 67);
        public static readonly Color GreenLight = Color.FromArgb(232, 245, 214);
        public static readonly Color GreenDark = Color.FromArgb(47, 107, 58);
        public static readonly Color Ink = Color.FromArgb(52, 51, 44);
        public static readonly Color Muted = Color.FromArgb(128, 124, 104);
        public static readonly Color Line = Color.FromArgb(230, 222, 190);
        public static readonly Color Pink = Color.FromArgb(240, 160, 140);
        public static Font Font(float size, bool bold) { return new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point); }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath(); float d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }
        // frog portrait (optionally with its hat), crisp upscaled
        public static Bitmap Portrait(Sprites spr, string frame, int scale, string hat, Bitmap sheet)
        {
            const int TOP = 11;    // room for the hat above the head
            var b = new Bitmap(34 * scale, (33 + TOP) * scale, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                var src = spr.FrameRect(frame);
                g.DrawImage(sheet ?? spr.Sheets[0], new Rectangle(-3 * scale, (TOP - 4) * scale, src.Width * scale, src.Height * scale), src, GraphicsUnit.Pixel);
                Rectangle hr;
                if (hat != null && spr.Hats.TryGetValue(hat, out hr))
                    g.DrawImage(spr.HatSheet, new Rectangle((spr.HatAt.X - 3) * scale, (spr.HatAt.Y - hr.Height - 4 + TOP) * scale, hr.Width * scale, hr.Height * scale), hr, GraphicsUnit.Pixel);
            }
            return b;
        }
        public static Bitmap Portrait(FrogForm f, string frame, int scale)
        {
            return Portrait(f.Spr, frame, scale, Sprites.ResolveHat(f.S.Hat), f.IsCompanion ? f.Spr.Comps[Math.Max(0, f.Color) % f.Spr.Comps.Length] : null);
        }
    }

    // ------------------------------------------------------------------ owner-drawn controls
    class CuteToggle : Control
    {
        bool on; public event EventHandler Changed;
        public bool Checked { get { return on; } set { on = value; Invalidate(); } }
        public CuteToggle() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true); Size = new Size(46, 26); Cursor = Cursors.Hand; BackColor = Color.Transparent; }
        protected override void OnClick(EventArgs e) { on = !on; Invalidate(); if (Changed != null) Changed(this, e); base.OnClick(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(1, 2, Width - 3, Height - 5);
            using (var p = Theme.Round(r, r.Height / 2))
            using (var b = new SolidBrush(on ? Theme.Green : Color.FromArgb(214, 208, 184))) g.FillPath(b, p);
            float d = r.Height - 6, x = on ? r.Right - d - 3 : r.X + 3;
            using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, x, r.Y + 3, d, d);
        }
    }

    class CuteButton : Control
    {
        bool hover; public bool Primary;
        public CuteButton(string text, bool primary) { Text = text; Primary = primary; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true); BackColor = Color.Transparent; Cursor = Cursors.Hand; Font = Theme.Font(9.5f, true); Height = 32; }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color bg = Primary ? (hover ? Theme.GreenDark : Theme.Green) : (hover ? Theme.GreenLight : Theme.Card);
            using (var p = Theme.Round(r, 10))
            {
                using (var b = new SolidBrush(bg)) g.FillPath(b, p);
                if (!Primary) using (var pen = new Pen(Theme.Line)) g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, Text, Font, Rectangle.Round(r), Primary ? Color.White : Theme.GreenDark, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    // ------------------------------------------------------------------ tray icon
    class Tray : IDisposable
    {
        NotifyIcon icon;
        FrogForm frog;
        PopupMenu popup;
        PixelSettings settings;
        HatPicker hats;

        public Tray(FrogForm f)
        {
            frog = f;
            icon = new NotifyIcon();
            icon.Text = "Pistache";
            icon.Icon = MakeIcon(f.Spr);
            var menu = new ContextMenuStrip();
            menu.Renderer = new ToolStripProfessionalRenderer(new CuteColors());
            var toggle = new ToolStripMenuItem("Activer Pistache");
            toggle.Click += delegate { frog.SetActive(!frog.Active); };
            menu.Items.Add(toggle);
            menu.Items.Add("Réglages…", null, delegate { ShowSettings(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Quitter", null, delegate { frog.Quit(); });
            menu.Opening += delegate { toggle.Checked = frog.Active; toggle.Text = frog.Active ? "Pistache est activée" : "Activer Pistache"; };
            icon.ContextMenuStrip = menu;
            icon.MouseClick += delegate (object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) ShowPopup(null); };
            icon.Visible = true;
        }

        static Icon MakeIcon(Sprites spr)
        {
            int size = Math.Max(16, SystemInformation.SmallIconSize.Width);
            var src = spr.FrameRect("idle_0_0_0");
            src = new Rectangle(src.X + 4, src.Y + 5, 32, 32);
            using (var b = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(b))
                {
                    g.InterpolationMode = size % 32 == 0 ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(spr.Sheets[0], new Rectangle(0, 0, size, size), src, GraphicsUnit.Pixel);
                }
                return Icon.FromHandle(b.GetHicon());
            }
        }

        public void ShowPopup(FrogForm target)
        {
            if (popup != null && !popup.IsDisposed) { popup.Close(); popup = null; return; }
            popup = new PopupMenu(target ?? frog, this);
            popup.ShowNearTray();
        }
        public void ShowSettings()
        {
            if (settings == null || settings.IsDisposed) settings = new PixelSettings(frog, this);
            settings.Show(); settings.WindowState = FormWindowState.Normal; settings.Activate();
        }
        public void ShowSettingsTab(int tab) { ShowSettings(); settings.ShowTab(tab); }
        Workshop workshop;
        public void ShowWorkshop()
        {
            if (workshop == null || workshop.IsDisposed) workshop = new Workshop(frog);
            workshop.Show(); workshop.Activate();
        }
        ShopForm shop; CarnetForm carnet; CustomizeForm look;
        PixelShop pshop;
        public void ShowShop() { ShowShop(0); }
        public void ShowShop(int category) { if (pshop == null || pshop.IsDisposed) pshop = new PixelShop(frog, category); else pshop.ShowTab(category); pshop.Show(); pshop.WindowState = FormWindowState.Normal; pshop.Activate(); }
        public void ShowShopItem(string id) { ShowShop(3); pshop.Offer(id); PixelBase.Front(pshop); }
        PixelBook book;
        public void ShowCarnet() { if (book == null || book.IsDisposed) book = new PixelBook(frog); book.Show(); book.WindowState = FormWindowState.Normal; book.Activate(); }
        public void ShowCustomize(bool first = false) { if (look == null || look.IsDisposed) look = new CustomizeForm(frog, first); look.Show(); look.Activate(); }
        public void ShowHats()
        {
            if (hats == null || hats.IsDisposed) hats = new HatPicker(frog);
            hats.Show(); hats.Activate();
        }
        // no Windows notification at all (they popped over her): kept as a no-op for the callers
        public void Notify(string title, string text) { }
        void NotifyOld(string title, string text)
        {
            icon.BalloonTipTitle = title; icon.BalloonTipText = text; icon.BalloonTipIcon = ToolTipIcon.Info;
            icon.BalloonTipClicked -= OnBalloon; icon.BalloonTipClicked += OnBalloon;
            icon.ShowBalloonTip(6000);
        }
        void OnBalloon(object s, EventArgs e) { ShowSettings(); }
        public void Dispose() { icon.Visible = false; icon.Dispose(); }

        class CuteColors : ProfessionalColorTable
        {
            public override Color MenuItemSelected { get { return Theme.GreenLight; } }
            public override Color MenuItemBorder { get { return Theme.Green; } }
            public override Color ToolStripDropDownBackground { get { return Theme.Card; } }
            public override Color ImageMarginGradientBegin { get { return Theme.Card; } }
            public override Color ImageMarginGradientMiddle { get { return Theme.Card; } }
            public override Color ImageMarginGradientEnd { get { return Theme.Card; } }
            public override Color MenuBorder { get { return Theme.Line; } }
            public override Color CheckBackground { get { return Theme.GreenLight; } }
        }
    }

    // ------------------------------------------------------------------ cute pop-up menu
    class PopupMenu : Form
    {
        [DllImport("gdi32.dll")] static extern IntPtr CreateRoundRectRgn(int l, int t, int r, int b, int w, int h);
        class Item { public string Text; public Action Do; public int Kind; public int Y, H; }   // Kind: 0 normal, 1 section title, 2 project, 3 quit
        FrogForm frog; Tray tray;
        Bitmap portrait;
        List<Item> items = new List<Item>();
        int hover = -1;
        const int W = 260, HEAD = 104, ITEM = 36, SECTION = 28, PAD = 10;

        void Add(string text, Action a, int kind) { var it = new Item(); it.Text = text; it.Do = a; it.Kind = kind; items.Add(it); }

        public PopupMenu(FrogForm f, Tray t)
        {
            frog = f; tray = t;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            BackColor = Theme.Cream; DoubleBuffered = true; KeyPreview = true;
            portrait = Theme.Portrait(f, f.PortraitFrame, 2);
            Add("Ouvrir Claude", delegate { frog.OpenClaude(); }, 0);

                Add(f.Active ? "Cacher Pistache" : "Afficher Pistache", delegate { frog.SetActive(!frog.Active); }, 0);
                if (f.Active)
                {
                    Add(f.Sleeping ? "Réveiller Pistache" : "Faire dodo", delegate { frog.ToggleSleep(); }, 0);
                    if (f.S.Flies) Add("Appeler une mouche", delegate { frog.CallFly(); }, 0);
                    Add("Chapeaux", delegate { frog.ShowHats(); }, 0);
                    Add("Remettre au-dessus de l'heure", delegate { frog.ResetPosition(); }, 0);
                }

                Add("Réglages", delegate { if (tray != null) tray.ShowSettings(); }, 0);
                Add("Quitter", delegate { frog.Quit(); }, 3);

            int y = HEAD + PAD;
            foreach (var it in items) { it.Y = y; it.H = it.Kind == 1 ? SECTION : ITEM; y += it.H; }
            Size = new Size(W, y + PAD);
            Region = Region.FromHrgn(CreateRoundRectRgn(0, 0, Width + 1, Height + 1, 22, 22));
        }
        public void ShowNearTray()
        {
            var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(Math.Max(wa.Left + 8, Math.Min(wa.Right - Width - 8, Cursor.Position.X - Width / 2)), wa.Bottom - Height - 8);
            Show(); Activate();
        }
        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); Close(); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); base.OnKeyDown(e); }
        int ItemAt(Point p) { for (int i = 0; i < items.Count; i++) if (items[i].Kind != 1 && p.Y >= items[i].Y && p.Y < items[i].Y + items[i].H) return i; return -1; }
        protected override void OnMouseMove(MouseEventArgs e) { int h = ItemAt(e.Location); if (h != hover) { hover = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); } }
        protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            int i = ItemAt(e.Location); if (i < 0 || items[i].Do == null) return;
            var a = items[i].Do; Close(); a();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (var b = new SolidBrush(Theme.Green)) g.FillRectangle(b, 0, 0, Width, HEAD);
            using (var b = new SolidBrush(Color.FromArgb(40, 255, 255, 255))) { g.FillEllipse(b, Width - 90, -30, 120, 90); g.FillEllipse(b, -20, HEAD - 30, 70, 50); }
            g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(portrait, 10, HEAD - portrait.Height - 2);
            g.PixelOffsetMode = PixelOffsetMode.Default;
            int tx = 14 + portrait.Width;
            using (var f = Theme.Font(14f, true)) TextRenderer.DrawText(g, frog.ProjectName, f, new Point(tx, 18), Color.White);
            using (var f = Theme.Font(8.5f, false))
            {
                TextRenderer.DrawText(g, frog.IsCompanion ? "Ne regarde que ce projet" : frog.StatusText, f, new Point(tx + 2, 48), Theme.GreenLight);
                if (!frog.IsCompanion) TextRenderer.DrawText(g, frog.S.FliesEaten + (frog.S.FliesEaten > 1 ? " mouches gobées" : " mouche gobée"), f, new Point(tx + 2, 66), Color.FromArgb(230, 255, 255, 255));
            }
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it.Kind == 1)
                {
                    using (var pen = new Pen(Theme.Line)) g.DrawLine(pen, PAD + 4, it.Y + 6, Width - PAD - 4, it.Y + 6);
                    using (var f = Theme.Font(8f, true)) TextRenderer.DrawText(g, it.Text.ToUpperInvariant(), f, new Point(PAD + 8, it.Y + 10), Theme.Muted);
                    continue;
                }
                var r = new RectangleF(PAD, it.Y + 2, Width - PAD * 2, it.H - 4);
                bool quit = it.Kind == 3;
                if (i == hover) using (var p = Theme.Round(r, 10)) using (var b = new SolidBrush(quit ? Color.FromArgb(250, 226, 220) : Theme.GreenLight)) g.FillPath(b, p);
                if (it.Kind != 2) using (var b = new SolidBrush(quit ? Theme.Pink : Theme.Green)) g.FillEllipse(b, r.X + 10, r.Y + r.Height / 2 - 4, 8, 8);
                using (var f = Theme.Font(10f, i == hover)) TextRenderer.DrawText(g, it.Text, f, new Point((int)r.X + (it.Kind == 2 ? 12 : 28), (int)(r.Y + r.Height / 2 - 10)), Theme.Ink);
            }
            using (var pen = new Pen(Theme.Line)) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
        protected override void Dispose(bool disposing) { if (disposing && portrait != null) portrait.Dispose(); base.Dispose(disposing); }
    }

    // ------------------------------------------------------------------ hat picker
    class HatPicker : Form
    {
        FrogForm frog;
        List<string> keys = new List<string>();
        List<Bitmap> pics = new List<Bitmap>();
        int hover = -1;
        const int CELL = 114, COLS = 4, TOPBAR = 56;

        public HatPicker(FrogForm f)
        {
            frog = f;
            Text = "Pistache - Chapeaux"; Icon = f.AppIcon;
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Cream; DoubleBuffered = true; AutoScaleMode = AutoScaleMode.None;
            keys.Add("auto"); keys.Add("none"); foreach (var hk in f.Spr.HatOrder) if (hk != "nightcap" && f.PetData.Count("own:hat_" + hk) > 0 || f.S.Hat == hk || !f.S.Tamagotchi) keys.Add(hk);
            foreach (var k in keys)
            {
                string hat = k == "auto" ? Sprites.ResolveHat("auto") : (k == "none" ? null : k);
                pics.Add(Theme.Portrait(f.Spr, "idle_0_0_0", 2, hat, null));
            }
            int rows = (keys.Count + COLS - 1) / COLS;
            ClientSize = new Size(COLS * CELL + 20, TOPBAR + rows * (CELL + 14) + 56);
            var close = new CuteButton("Fermer", true) { Location = new Point(ClientSize.Width - 120, ClientSize.Height - 46), Width = 104 };
            close.Click += delegate { Close(); };
            Controls.Add(close);
        }
        string Label(string k) { if (k == "auto") return "Selon la saison"; if (k == "none") return "Aucun"; string n; return frog.Spr.HatNames.TryGetValue(k, out n) ? n : k; }
        Rectangle CellRect(int i) { return new Rectangle(10 + (i % COLS) * CELL, TOPBAR + (i / COLS) * (CELL + 14), CELL - 8, CELL + 6); }
        int At(Point p) { for (int i = 0; i < keys.Count; i++) if (CellRect(i).Contains(p)) return i; return -1; }
        protected override void OnMouseMove(MouseEventArgs e) { int h = At(e.Location); if (h != hover) { hover = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); } }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            int i = At(e.Location); if (i < 0) return;
            frog.S.Hat = keys[i]; frog.S.Save();
            foreach (var f in FrogForm.All) f.Redraw();
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (var f = Theme.Font(13f, true)) TextRenderer.DrawText(g, "Choisis un chapeau", f, new Point(14, 14), Theme.GreenDark);
            for (int i = 0; i < keys.Count; i++)
            {
                var r = CellRect(i);
                bool sel = frog.S.Hat == keys[i];
                using (var p = Theme.Round(r, 12))
                {
                    using (var b = new SolidBrush(sel ? Theme.GreenLight : (i == hover ? Color.FromArgb(246, 242, 222) : Theme.Card))) g.FillPath(b, p);
                    using (var pen = new Pen(sel ? Theme.Green : Theme.Line, sel ? 2.5f : 1f)) g.DrawPath(pen, p);
                }
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                var pic = pics[i];
                g.DrawImage(pic, r.X + (r.Width - pic.Width) / 2, r.Y + 4);
                g.PixelOffsetMode = PixelOffsetMode.Default;
                using (var f = Theme.Font(7.5f, sel)) TextRenderer.DrawText(g, Label(keys[i]), f, new Rectangle(r.X + 2, r.Bottom - 22, r.Width - 4, 20), Theme.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }
        protected override void Dispose(bool disposing) { if (disposing) foreach (var b in pics) b.Dispose(); base.Dispose(disposing); }
    }
}
