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
        SettingsForm settings;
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
            if (settings == null || settings.IsDisposed) settings = new SettingsForm(frog, this);
            settings.Show(); settings.WindowState = FormWindowState.Normal; settings.Activate();
        }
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
        PixelBook book;
        public void ShowCarnet() { if (book == null || book.IsDisposed) book = new PixelBook(frog); book.Show(); book.WindowState = FormWindowState.Normal; book.Activate(); }
        public void ShowCustomize(bool first = false) { if (look == null || look.IsDisposed) look = new CustomizeForm(frog, first); look.Show(); look.Activate(); }
        public void ShowHats()
        {
            if (hats == null || hats.IsDisposed) hats = new HatPicker(frog);
            hats.Show(); hats.Activate();
        }
        public void Notify(string title, string text)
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

    // ------------------------------------------------------------------ settings window
    class SettingsForm : Form
    {
        FrogForm frog; Tray tray;
        Label hookStatus, updateStatus, sleepValue, hatValue;
        CuteButton hookBtn, updateBtn, installBtn;
        string updateUrl;
        int y; Panel page, side; int tab;
        const int W = 700, H = 540, HEAD = 70, SIDE = 178, CARD_W = 470;
        static readonly string[][] Tabs = {
            new[] { "Général", "m_gear" }, new[] { "Comportement", "btn_play" }, new[] { "Bien-être", "ic_water" }, new[] { "Apparence", "m_dress" },
            new[] { "Tamagotchi", "heart" }, new[] { "Claude", "btn_claude" }, new[] { "Mises à jour", "ic_web" }, new[] { "Atelier", "btn_dev" } };

        public SettingsForm(FrogForm f, Tray t)
        {
            frog = f; tray = t;
            Text = "Pistache - Réglages";
            Icon = f.AppIcon;
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Cream; Font = Theme.Font(9.5f, false); ForeColor = Theme.Ink;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(W, H);

            var head = new Panel { Location = new Point(0, 0), Size = new Size(W, HEAD), BackColor = Theme.Green };
            var portrait = Theme.Portrait(f.Spr, "happy_0", 2, Sprites.ResolveHat(f.S.Hat), null);
            head.Paint += delegate (object s, PaintEventArgs e)
            {
                var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(Color.FromArgb(40, 255, 255, 255))) { g.FillEllipse(b, W - 140, -40, 170, 110); g.FillEllipse(b, W - 230, 40, 60, 40); }
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(portrait, 18, HEAD - portrait.Height);
                g.PixelOffsetMode = PixelOffsetMode.Default;
                using (var ft = Theme.Font(16f, true)) TextRenderer.DrawText(g, "Réglages", ft, new Point(100, 10), Color.White);
                using (var ft = Theme.Font(9f, false)) TextRenderer.DrawText(g, "Pistache v" + Program.Version + " · ta grenouille de bureau", ft, new Point(103, 42), Theme.GreenLight);
            };
            Controls.Add(head);

            side = new Panel { Location = new Point(0, HEAD), Size = new Size(SIDE, H - HEAD), BackColor = Color.FromArgb(244, 238, 214) };
            side.Paint += delegate (object s, PaintEventArgs e)
            {
                var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
                for (int i = 0; i < Tabs.Length; i++)
                {
                    var r = new Rectangle(10, 12 + i * 44, SIDE - 20, 38);
                    if (i == tab) using (var p = Theme.Round(r, 12)) using (var b = new SolidBrush(Theme.Card)) { g.FillPath(b, p); using (var pen = new Pen(Theme.Line)) g.DrawPath(pen, p); }
                    Cute.Icon(g, frog.Spr, Tabs[i][1], new Rectangle(r.X + 10, r.Y + 9, 20, 20));
                    TextRenderer.DrawText(g, Tabs[i][0], Theme.Font(9.5f, i == tab), new Point(r.X + 40, r.Y + 9), i == tab ? Theme.GreenDark : Theme.Ink);
                }
            };
            side.MouseClick += delegate (object s, MouseEventArgs e) { int i = (e.Y - 12) / 44; if (e.Y >= 12 && i >= 0 && i < Tabs.Length && i != tab) ShowTab(i); };
            side.MouseMove += delegate (object s, MouseEventArgs e) { int i = (e.Y - 12) / 44; side.Cursor = e.Y >= 12 && i >= 0 && i < Tabs.Length ? Cursors.Hand : Cursors.Default; };
            var close = new CuteButton("Fermer", true) { Location = new Point(14, H - HEAD - 46), Width = SIDE - 28 };
            close.Click += delegate { Close(); };
            side.Controls.Add(close);
            Controls.Add(side);

            page = new Panel { Location = new Point(SIDE, HEAD), Size = new Size(W - SIDE, H - HEAD), AutoScroll = true, BackColor = Theme.Cream };
            Controls.Add(page);
            Activated += delegate { if (hatValue != null && !hatValue.IsDisposed) ShowHat(); };
            ShowTab(0);
        }
        public void ShowTab(int i)
        {
            tab = i; side.Invalidate();
            page.SuspendLayout();
            page.AutoScrollPosition = new Point(0, 0);
            while (page.Controls.Count > 0) { var c = page.Controls[0]; page.Controls.RemoveAt(0); c.Dispose(); }
            hookStatus = updateStatus = sleepValue = hatValue = null;
            y = 14;
            switch (i)
            {
                case 0: PageGeneral(); break;
                case 1: PageBehaviour(); break;
                case 2: PageWellbeing(); break;
                case 3: PageLook(); break;
                case 4: PageTama(); break;
                case 5: PageClaude(); break;
                case 6: PageUpdates(); break;
                case 7: PageTools(); break;
            }
            page.Controls.Add(new Panel { Location = new Point(0, y), Size = new Size(1, 4) });     // bottom margin when scrolling
            page.ResumeLayout();
        }

        void PageGeneral()
        {
            var c1 = Card("Démarrage", 2);
            AddToggle(c1, 0, "Lancer avec Windows", "Pistache arrive toute seule au démarrage", Startup.IsEnabled(), delegate (bool v) { Startup.Set(v); });
            AddToggle(c1, 1, "Icône sur le bureau", "Pour la relancer facilement", Shortcuts.Exists(Shortcuts.DesktopPath), delegate (bool v) { if (v) Shortcuts.Create(Shortcuts.DesktopPath); else Shortcuts.Remove(Shortcuts.DesktopPath); });
            var c2 = Card("Sur ton écran", 3);
            AddToggle(c2, 0, "Pistache est visible", "Cache-la sans quitter l'appli (tout disparaît)", frog.Active, delegate (bool v) { frog.SetActive(v); });
            AddSize(c2, 1);
            AddRowText(c2, 2, "Sa place", "Elle revient au-dessus de l'heure", 220);
            var reset = new CuteButton("Replacer", false) { Location = new Point(c2.Width - 136, 36 + 2 * 54 + 9), Width = 120, Height = 30 };
            reset.Click += delegate { frog.ResetPosition(); };
            c2.Controls.Add(reset); reset.BringToFront();
        }
        void PageBehaviour()
        {
            var c1 = Card("Avec toi", 3);
            AddToggle(c1, 0, "M'écouter quand je parle à Claude", "Réagit quand tu tapes ou dictes dans Claude", frog.S.Listen, delegate (bool v) { frog.S.Listen = v; frog.S.Save(); });
            AddToggle(c1, 1, "Attraper la souris avec sa langue", "Quand on l'embête trop", frog.S.Tongue, delegate (bool v) { frog.S.Tongue = v; frog.S.Save(); });
            AddSleep(c1, 2);
            var c2 = Card("Petits plaisirs", 3);
            AddToggle(c2, 0, "Mouches", "Une mouche passe de temps en temps", frog.S.Flies, delegate (bool v) { frog.S.Flies = v; frog.S.Save(); });
            AddToggle(c2, 1, "Danser sur la musique", "Quand ton ordinateur joue du son", frog.S.Dance, delegate (bool v) { frog.S.Dance = v; frog.S.Save(); });
            AddToggle(c2, 2, "Se cacher en plein écran", "Pendant un jeu ou une vidéo en plein écran", frog.S.HideFullscreen, delegate (bool v) { frog.S.HideFullscreen = v; frog.S.Save(); });
        }
        void PageLook()
        {
            var c1 = Card("Son apparence", 2);
            AddRowText(c1, 0, "Couleurs et motif", "Peau, motif, yeux, ventre", 220);
            var look = new CuteButton("Personnaliser…", true) { Location = new Point(c1.Width - 136, 36 + 9), Width = 120, Height = 30 };
            look.Click += delegate { if (tray != null) tray.ShowShop(4); };    // her look is chosen in the shop (Style)
            c1.Controls.Add(look); look.BringToFront();
            AddHat(c1, 1);
        }
        void PageTama()
        {
            var p = frog.PetData;
            var c1 = Card("Mode Tamagotchi", 1);
            AddToggle(c1, 0, "S'occuper d'elle", "Faim, propreté, jeux, petites pièces… elle ne meurt jamais", frog.S.Tamagotchi, delegate (bool v) { frog.S.Tamagotchi = v; frog.S.Save(); frog.Redraw(); ShowTab(4); });
            if (!frog.S.Tamagotchi) return;
            var c2 = Card(p.Name + " · " + p.StageName, 2);
            AddRowText(c2, 0, "Carnet de santé", "Jauges, souvenirs et badges", 220);
            var carnet = new CuteButton("Ouvrir", true) { Location = new Point(c2.Width - 136, 36 + 9), Width = 120, Height = 30 };
            carnet.Click += delegate { if (tray != null) tray.ShowCarnet(); };
            AddRowText(c2, 1, "Boutique", "Tu as " + p.Coins + " petites pièces", 220);
            var shop = new CuteButton("Ouvrir", true) { Location = new Point(c2.Width - 136, 36 + 54 + 9), Width = 120, Height = 30 };
            shop.Click += delegate { if (tray != null) tray.ShowShop(); };
            c2.Controls.Add(carnet); c2.Controls.Add(shop); carnet.BringToFront(); shop.BringToFront();
            var c4 = Card("Sa vie", 3);
            int[] spans = { 1, 7, 21, 30, 365 };
            AddStepper(c4, 0, "Durée de vie", "Temps pour aller du têtard au grand âge", spans, delegate { return frog.S.Lifespan; },
                delegate (int v) { frog.PetData.ChangeLifespan(frog.S.Lifespan, v); frog.S.Lifespan = v; frog.S.Save(); frog.PetData.Save(); },
                delegate (int v) { return v == 1 ? "1 jour" : v == 7 ? "1 semaine" : v == 21 ? "3 semaines" : v == 30 ? "1 mois" : v == 365 ? "1 an" : v + " jours"; });
            AddRowText(c4, 1, "Personnalité : " + Pet.PersonalityNames[Math.Max(0, Math.Min(4, p.Personality))], Pet.PersonalityTips[Math.Max(0, Math.Min(4, p.Personality))], 240);
            var pers = new CuteButton("Changer…", false) { Location = new Point(c4.Width - 136, 36 + 54 + 9), Width = 120, Height = 30 };
            pers.Click += delegate { if (tray != null) tray.ShowCustomize(); };
            c4.Controls.Add(pers); pers.BringToFront();
            int[] ages = { 0, 1, 2, 3, 4, 5, 6, 7, 8 };
            AddStepper(c4, 2, "Son âge", "Change-le pour la voir à chaque âge", ages, delegate { return frog.PetData.Stage; },
                delegate (int v) { frog.PetData.PlaceAge(v, frog.S.Lifespan); frog.PetData.Save(); }, delegate (int v) { return Pet.StageNames[v]; });
            var c5 = Card("Sauvegarde", 1);
            AddRowText(c5, 0, "Emporter sa grenouille", "Pour la retrouver sur un autre ordinateur", 200);
            var exp = new CuteButton("Exporter", true) { Location = new Point(c5.Width - 236, 36 + 9), Width = 104, Height = 30 };
            var imp = new CuteButton("Importer", false) { Location = new Point(c5.Width - 124, 36 + 9), Width = 104, Height = 30 };
            exp.Click += delegate { ExportPet(); }; imp.Click += delegate { ImportPet(); };
            c5.Controls.Add(exp); c5.Controls.Add(imp); exp.BringToFront(); imp.BringToFront();
            var c3 = Card("Comment gagner des pièces", 1);
            c3.Controls.Add(new Label { Text = "Quand Claude termine une tâche, quand elle attrape une balle, avec la libellule dorée et en lui offrant ses envies.", AutoSize = false, Location = new Point(16, 40), Size = new Size(c3.Width - 32, 44), ForeColor = Theme.Muted, BackColor = Color.Transparent });
        }
        void PageWellbeing()
        {
            var c1 = Card("Boire de l'eau", 2);
            AddToggle(c1, 0, "Me rappeler de boire", "Elle montre un verre d'eau jusqu'à ce que tu cliques sur elle", frog.S.WaterOn, delegate (bool v) { frog.S.WaterOn = v; frog.S.Save(); });
            int[] every = { 30, 45, 60, 90, 120 };
            AddStepper(c1, 1, "Tous les", "Temps passé devant l'ordinateur", every, delegate { return frog.S.WaterEvery; }, delegate (int v) { frog.S.WaterEvery = v; frog.S.Save(); },
                delegate (int v) { return v < 60 ? v + " min" : (v / 60) + " h" + (v % 60 > 0 ? " " + (v % 60) : ""); });
            var c2 = Card("Aller dormir", 2);
            AddToggle(c2, 0, "Me dire d'aller me coucher", "Toc toc avec un lit, un peu fâchée, puis chaque heure en plus", frog.S.BedOn, delegate (bool v) { frog.S.BedOn = v; frog.S.Save(); });
            int[] hours = { 20, 21, 22, 23, 24, 25, 26 };
            AddStepper(c2, 1, "À partir de", "L'heure où elle commence à te le dire", hours, delegate { return frog.S.BedHour; }, delegate (int v) { frog.S.BedHour = v; frog.S.Save(); },
                delegate (int v) { return (v % 24) + " h"; });
        }
        // a value chosen with − / + among a few steps
        void AddStepper(Panel card, int row, string title, string sub, int[] steps, Func<int> get, Action<int> set, Func<int, string> fmt)
        {
            AddRowText(card, row, title, sub, 230);
            var val = new Label { AutoSize = false, Location = new Point(card.Width - 64 - 96, 36 + row * 54 + 14), Size = new Size(90, 20), TextAlign = ContentAlignment.MiddleRight, Font = Theme.Font(10f, true), ForeColor = Theme.GreenDark, BackColor = Color.Transparent };
            var minus = new CuteButton("−", false) { Location = new Point(card.Width - 64, 36 + row * 54 + 10), Width = 22, Height = 26 };
            var plus = new CuteButton("+", false) { Location = new Point(card.Width - 38, 36 + row * 54 + 10), Width = 22, Height = 26 };
            Action show = delegate { val.Text = fmt(get()); };
            Func<int> idx = delegate { int i = Array.IndexOf(steps, get()); if (i >= 0) return i; i = 0; while (i < steps.Length - 1 && steps[i] < get()) i++; return i; };
            minus.Click += delegate { set(steps[Math.Max(0, idx() - 1)]); show(); };
            plus.Click += delegate { set(steps[Math.Min(steps.Length - 1, idx() + 1)]); show(); };
            show();
            card.Controls.Add(val); card.Controls.Add(minus); card.Controls.Add(plus);
            val.BringToFront(); minus.BringToFront(); plus.BringToFront();
        }
        void ExportPet()
        {
            try
            {
                frog.PetData.Save();
                using (var d = new SaveFileDialog { Filter = "Grenouille Pistache (*.pistache)|*.pistache", FileName = frog.PetData.Name + ".pistache", Title = "Exporter ma grenouille" })
                    if (d.ShowDialog(this) == DialogResult.OK) { File.Copy(Pet.FilePath, d.FileName, true); MessageBox.Show(this, frog.PetData.Name + " est bien sauvegardée.", "Pistache"); }
            }
            catch (Exception e) { MessageBox.Show(this, "Impossible d'exporter : " + e.Message, "Pistache"); }
        }
        void ImportPet()
        {
            try
            {
                using (var d = new OpenFileDialog { Filter = "Grenouille Pistache (*.pistache)|*.pistache|Tous les fichiers|*.*", Title = "Importer une grenouille" })
                {
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    string txt = File.ReadAllText(d.FileName);
                    if (!txt.Contains("name=") || !txt.Contains("food=")) { MessageBox.Show(this, "Ce fichier n'est pas une grenouille Pistache.", "Pistache"); return; }
                    if (MessageBox.Show(this, "Remplacer " + frog.PetData.Name + " par la grenouille de ce fichier ?", "Pistache", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    File.Copy(d.FileName, Pet.FilePath, true);
                    frog.ReloadPet(); ShowTab(4);
                }
            }
            catch (Exception e) { MessageBox.Show(this, "Impossible d'importer : " + e.Message, "Pistache"); }
        }
        void PageClaude()
        {
            var c3 = Card("Claude Code", 1);
            hookStatus = new Label { AutoSize = false, Location = new Point(16, 40), Size = new Size(300, 44), ForeColor = Theme.Muted, BackColor = Color.Transparent };
            hookBtn = new CuteButton("", true) { Location = new Point(c3.Width - 136, 42), Width = 120 };
            hookBtn.Click += delegate { ToggleHooks(); };
            c3.Controls.Add(hookStatus); c3.Controls.Add(hookBtn);
            RefreshHooks();
            var c4 = Card("Ce qu'elle fait", 1);
            c4.Controls.Add(new Label { Text = "Elle réfléchit quand Claude travaille, fait la fête quand il a fini, toque à la vitre quand il t'attend, et pleure ou applaudit selon les tests.", AutoSize = false, Location = new Point(16, 40), Size = new Size(c4.Width - 32, 44), ForeColor = Theme.Muted, BackColor = Color.Transparent });
        }
        void PageUpdates()
        {
            var c4 = Card("Mises à jour", 2);
            updateStatus = new Label { AutoSize = false, Location = new Point(16, 40), Size = new Size(300, 40), ForeColor = Theme.Muted, BackColor = Color.Transparent, Text = "Version actuelle : v" + Program.Version };
            updateBtn = new CuteButton("Vérifier", true) { Location = new Point(c4.Width - 136, 42), Width = 120 };
            updateBtn.Click += delegate { CheckUpdates(); };
            installBtn = new CuteButton("Installer", true) { Location = new Point(c4.Width - 136, 42), Width = 120, Visible = false };
            installBtn.Click += delegate { installBtn.Enabled = false; updateStatus.Text = "Téléchargement…"; Updater.DownloadAndRestart(updateUrl, this, delegate (string m) { updateStatus.Text = m; }); };
            c4.Controls.Add(updateStatus); c4.Controls.Add(updateBtn); c4.Controls.Add(installBtn);
            AddToggle(c4, 1, "Vérifier au démarrage", "Une fois par jour, sur GitHub (" + frog.S.Repo + ")", frog.S.AutoUpdate, delegate (bool v) { frog.S.AutoUpdate = v; frog.S.Save(); });
        }
        void PageTools()
        {
            var c5 = Card("Outils de développement", 1);
            c5.Controls.Add(new Label { Text = "Teste toutes les animations et images de Pistache.", AutoSize = false, Location = new Point(16, 44), Size = new Size(280, 36), ForeColor = Theme.Muted, BackColor = Color.Transparent });
            var ws = new CuteButton("Atelier", true) { Location = new Point(c5.Width - 136, 42), Width = 120 };
            ws.Click += delegate { if (tray != null) tray.ShowWorkshop(); };
            c5.Controls.Add(ws); ws.BringToFront();
        }

        Panel Card(string title, int rows)
        {
            int h = 36 + rows * 54 + 6;
            var p = new Panel { Location = new Point(16, y), Size = new Size(CARD_W, h), BackColor = Theme.Cream };
            p.Paint += delegate (object s, PaintEventArgs e)
            {
                var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = Theme.Round(new RectangleF(0.5f, 0.5f, p.Width - 1.5f, p.Height - 1.5f), 14))
                {
                    using (var b = new SolidBrush(Theme.Card)) g.FillPath(b, path);
                    using (var pen = new Pen(Theme.Line)) g.DrawPath(pen, path);
                }
                using (var b = new SolidBrush(Theme.Green)) g.FillEllipse(b, 16, 15, 9, 9);
                using (var f = Theme.Font(10.5f, true)) TextRenderer.DrawText(g, title, f, new Point(30, 9), Theme.GreenDark);
            };
            page.Controls.Add(p);
            y += h + 12;
            return p;
        }
        void AddRowText(Panel card, int row, string title, string sub, int width = 320)
        {
            int top = 36 + row * 54;
            var a = new Label { Text = title, AutoSize = false, Location = new Point(16, top + 4), Size = new Size(width, 22), Font = Theme.Font(10f, true), ForeColor = Theme.Ink, BackColor = Color.Transparent };
            var b = new Label { Text = sub, AutoSize = false, Location = new Point(16, top + 25), Size = new Size(width, 20), Font = Theme.Font(8.5f, false), ForeColor = Theme.Muted, BackColor = Color.Transparent };
            card.Controls.Add(a); a.SendToBack();
            if (sub.Length > 0) { card.Controls.Add(b); b.SendToBack(); }
        }
        void AddToggle(Panel card, int row, string title, string sub, bool value, Action<bool> changed)
        {
            AddRowText(card, row, title, sub);
            var t = new CuteToggle { Checked = value, Location = new Point(card.Width - 64, 36 + row * 54 + 10) };
            t.Changed += delegate { changed(t.Checked); };
            card.Controls.Add(t); t.BringToFront();
        }
        void AddSize(Panel card, int row)
        {
            AddRowText(card, row, "Taille", "Plus petite ou plus grande", 190);
            for (int s = 1; s <= 5; s++)
            {
                int sv = s;
                var b = new CuteButton("x" + s, frog.S.Scale == s) { Location = new Point(card.Width - 16 - (6 - s) * 42, 36 + row * 54 + 9), Width = 38, Height = 28 };
                b.Click += delegate
                {
                    frog.SetScale(sv);
                    foreach (Control c in card.Controls) { var cb = c as CuteButton; if (cb != null && cb.Text.StartsWith("x")) { cb.Primary = cb.Text == "x" + sv; cb.Invalidate(); } }
                };
                card.Controls.Add(b); b.BringToFront();
            }
        }
        void AddSleep(Panel card, int row)
        {
            AddRowText(card, row, "S'endort après", "Sans activité de ta part ni de Claude", 230);
            sleepValue = new Label { AutoSize = false, Location = new Point(card.Width - 64 - 70, 36 + row * 54 + 14), Size = new Size(64, 20), TextAlign = ContentAlignment.MiddleRight, Font = Theme.Font(10f, true), ForeColor = Theme.GreenDark, BackColor = Color.Transparent };
            var minus = new CuteButton("−", false) { Location = new Point(card.Width - 64, 36 + row * 54 + 10), Width = 22, Height = 26 };
            var plus = new CuteButton("+", false) { Location = new Point(card.Width - 38, 36 + row * 54 + 10), Width = 22, Height = 26 };
            Action show = delegate { int v = frog.S.SleepAfter; sleepValue.Text = v < 60 ? v + " s" : (v / 60) + " min" + (v % 60 > 0 ? " " + (v % 60) : ""); };
            int[] steps = { 15, 30, 45, 60, 120, 300, 600 };
            minus.Click += delegate { int i = Array.IndexOf(steps, frog.S.SleepAfter); frog.S.SleepAfter = steps[Math.Max(0, (i < 0 ? 1 : i) - 1)]; frog.S.Save(); show(); };
            plus.Click += delegate { int i = Array.IndexOf(steps, frog.S.SleepAfter); frog.S.SleepAfter = steps[Math.Min(steps.Length - 1, (i < 0 ? 1 : i) + 1)]; frog.S.Save(); show(); };
            show();
            card.Controls.Add(sleepValue); card.Controls.Add(minus); card.Controls.Add(plus);
            sleepValue.BringToFront(); minus.BringToFront(); plus.BringToFront();
        }
        void AddHat(Panel card, int row)
        {
            AddRowText(card, row, "Chapeau", "", 200);
            hatValue = new Label { AutoSize = false, Location = new Point(16, 36 + row * 54 + 25), Size = new Size(220, 20), Font = Theme.Font(8.5f, false), ForeColor = Theme.Muted, BackColor = Color.Transparent };
            ShowHat();
            var b = new CuteButton("Choisir…", true) { Location = new Point(card.Width - 136, 36 + row * 54 + 9), Width = 120, Height = 30 };
            b.Click += delegate { if (tray != null) tray.ShowShop(3); };
            card.Controls.Add(hatValue); card.Controls.Add(b); hatValue.BringToFront(); b.BringToFront();
        }

        void ShowHat()
        {
            string h = frog.S.Hat, n;
            hatValue.Text = h == "auto" ? "Selon la saison" : h == "none" ? "Aucun" : (frog.Spr.HatNames.TryGetValue(h, out n) ? n : h);
        }
        void RefreshHooks()
        {
            bool on = ClaudeHooks.IsConnected();
            hookStatus.Text = on ? "Connectée à Claude Code : elle réagit quand Claude travaille (se connecte toute seule)." : "Pas connectée : elle ne sait pas ce que fait Claude.";
            hookBtn.Text = on ? "Déconnecter" : "Connecter";
            hookBtn.Primary = !on; hookBtn.Invalidate();
        }
        void ToggleHooks()
        {
            try
            {
                if (ClaudeHooks.IsConnected()) { ClaudeHooks.Disconnect(); frog.S.AutoConnect = false; }
                else { ClaudeHooks.Connect(); frog.S.AutoConnect = true; }
                frog.S.Save();
                RefreshHooks();
                hookStatus.Text += "\r\nOuvre une nouvelle session Claude Code.";
            }
            catch (Exception e) { hookStatus.Text = "Erreur : " + e.Message; }
        }
        void CheckUpdates()
        {
            updateBtn.Enabled = false; updateStatus.Text = "Recherche en cours…";
            Updater.CheckAsync(frog.S.Repo, this, delegate (Updater.Result r)
            {
                updateBtn.Enabled = true; updateStatus.Text = r.Message;
                frog.S.LastUpdateCheck = Program.NowMs(); frog.S.Save();
                if (r.Newer) { updateUrl = r.Url; updateBtn.Visible = false; installBtn.Visible = true; }
            });
        }
    }
}
