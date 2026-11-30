// Tray icon, cute pop-up menu and settings window.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Collections.Generic;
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
        // a frog portrait taken from the sprite sheet, upscaled crisp
        public static Bitmap Portrait(Sprites spr, string frame, int scale, int crop)
        {
            var src = spr.FrameRect(frame);
            src = new Rectangle(src.X + crop, src.Y + crop + 1, src.Width - crop * 2, src.Height - crop * 2);
            var b = new Bitmap(src.Width * scale, src.Height * scale, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(spr.Sheets[0], new Rectangle(0, 0, b.Width, b.Height), src, GraphicsUnit.Pixel);
            }
            return b;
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
            icon.MouseClick += delegate (object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) ShowPopup(); };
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

        public void ShowPopup()
        {
            if (popup != null && !popup.IsDisposed) { popup.Close(); popup = null; return; }
            popup = new PopupMenu(frog, this);
            popup.ShowNearTray();
        }
        public void ShowSettings()
        {
            if (settings == null || settings.IsDisposed) settings = new SettingsForm(frog);
            settings.Show(); settings.WindowState = FormWindowState.Normal; settings.Activate();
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

    // ------------------------------------------------------------------ cute pop-up menu (left click on the tray icon)
    class PopupMenu : Form
    {
        [DllImport("gdi32.dll")] static extern IntPtr CreateRoundRectRgn(int l, int t, int r, int b, int w, int h);
        FrogForm frog; Tray tray;
        Bitmap portrait;
        List<KeyValuePair<string, Action>> items = new List<KeyValuePair<string, Action>>();
        int hover = -1;
        const int W = 250, HEAD = 92, ITEM = 38, PAD = 10;

        public PopupMenu(FrogForm f, Tray t)
        {
            frog = f; tray = t;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            BackColor = Theme.Cream; DoubleBuffered = true; KeyPreview = true;
            portrait = Theme.Portrait(f.Spr, f.PortraitFrame, 2, 4);
            items.Add(new KeyValuePair<string, Action>("Ouvrir Claude", delegate { frog.OpenClaude(); }));
            items.Add(new KeyValuePair<string, Action>(frog.Active ? "Cacher Pistache" : "Afficher Pistache", delegate { frog.SetActive(!frog.Active); }));
            if (frog.Active)
            {
                items.Add(new KeyValuePair<string, Action>(frog.Sleeping ? "Réveiller Pistache" : "Faire dodo", delegate { frog.ToggleSleep(); }));
                if (frog.S.Flies) items.Add(new KeyValuePair<string, Action>("Appeler une mouche", delegate { frog.CallFly(); }));
                items.Add(new KeyValuePair<string, Action>("Remettre au-dessus de l'heure", delegate { frog.ResetPosition(); }));
            }
            items.Add(new KeyValuePair<string, Action>("Réglages", delegate { tray.ShowSettings(); }));
            items.Add(new KeyValuePair<string, Action>("Quitter", delegate { frog.Quit(); }));
            Size = new Size(W, HEAD + PAD + items.Count * ITEM + PAD);
            Region = Region.FromHrgn(CreateRoundRectRgn(0, 0, Width + 1, Height + 1, 22, 22));
        }
        public void ShowNearTray()
        {
            var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(Math.Min(wa.Right - Width - 8, Cursor.Position.X - Width / 2), wa.Bottom - Height - 8);
            Show(); Activate();
        }
        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); Close(); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); base.OnKeyDown(e); }
        int ItemAt(Point p) { if (p.Y < HEAD + PAD) return -1; int i = (p.Y - HEAD - PAD) / ITEM; return i >= 0 && i < items.Count ? i : -1; }
        protected override void OnMouseMove(MouseEventArgs e) { int h = ItemAt(e.Location); if (h != hover) { hover = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); } }
        protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            int i = ItemAt(e.Location); if (i < 0) return;
            var a = items[i].Value; Close(); a();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            // green header with the frog
            using (var b = new SolidBrush(Theme.Green)) g.FillRectangle(b, 0, 0, Width, HEAD);
            using (var b = new SolidBrush(Color.FromArgb(40, 255, 255, 255))) { g.FillEllipse(b, Width - 90, -30, 120, 90); g.FillEllipse(b, -20, HEAD - 30, 70, 50); }
            g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(portrait, 12, HEAD - portrait.Height - 4);
            g.PixelOffsetMode = PixelOffsetMode.Default;
            using (var f = Theme.Font(15f, true)) TextRenderer.DrawText(g, "Pistache", f, new Point(12 + portrait.Width + 8, 22), Color.White);
            using (var f = Theme.Font(9f, false)) TextRenderer.DrawText(g, frog.StatusText, f, new Point(14 + portrait.Width + 8, 52), Theme.GreenLight);
            // items
            for (int i = 0; i < items.Count; i++)
            {
                var r = new RectangleF(PAD, HEAD + PAD + i * ITEM + 2, Width - PAD * 2, ITEM - 4);
                bool quit = items[i].Key == "Quitter";
                if (i == hover) using (var p = Theme.Round(r, 10)) using (var b = new SolidBrush(quit ? Color.FromArgb(250, 226, 220) : Theme.GreenLight)) g.FillPath(b, p);
                using (var b = new SolidBrush(quit ? Theme.Pink : Theme.Green)) g.FillEllipse(b, r.X + 10, r.Y + r.Height / 2 - 4, 8, 8);
                using (var f = Theme.Font(10f, i == hover)) TextRenderer.DrawText(g, items[i].Key, f, new Point((int)r.X + 28, (int)(r.Y + r.Height / 2 - 10)), Theme.Ink);
            }
            using (var pen = new Pen(Theme.Line)) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
        protected override void Dispose(bool disposing) { if (disposing && portrait != null) portrait.Dispose(); base.Dispose(disposing); }
    }

    // ------------------------------------------------------------------ settings window
    class SettingsForm : Form
    {
        FrogForm frog;
        Label hookStatus, updateStatus, sleepValue;
        CuteButton hookBtn, updateBtn, installBtn;
        string updateUrl;
        int y;

        public SettingsForm(FrogForm f)
        {
            frog = f;
            Text = "Pistache - Réglages";
            Icon = f.AppIcon;
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Cream; Font = Theme.Font(9.5f, false); ForeColor = Theme.Ink;
            ClientSize = new Size(460, 700);
            AutoScaleMode = AutoScaleMode.None;

            // header
            var head = new Panel { Location = new Point(0, 0), Size = new Size(460, 84), BackColor = Theme.Green };
            var portrait = Theme.Portrait(f.Spr, "happy_0", 2, 4);
            head.Paint += delegate (object s, PaintEventArgs e)
            {
                var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(Color.FromArgb(40, 255, 255, 255))) { g.FillEllipse(b, 330, -40, 160, 110); g.FillEllipse(b, 250, 50, 60, 40); }
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(portrait, 18, 84 - portrait.Height - 2);
                g.PixelOffsetMode = PixelOffsetMode.Default;
                using (var ft = Theme.Font(17f, true)) TextRenderer.DrawText(g, "Réglages", ft, new Point(100, 16), Color.White);
                using (var ft = Theme.Font(9f, false)) TextRenderer.DrawText(g, "Pistache v" + Program.Version + " · ta grenouille de bureau", ft, new Point(103, 50), Theme.GreenLight);
            };
            Controls.Add(head);
            y = 98;

            // --- general
            var c1 = Card("Général", 3);
            AddToggle(c1, 0, "Lancer avec Windows", "Pistache arrive toute seule au démarrage", Startup.IsEnabled(), delegate (bool v) { Startup.Set(v); });
            AddSize(c1, 1);
            AddToggle(c1, 2, "Pistache est visible", "Désactive-la sans quitter l'appli", frog.Active, delegate (bool v) { frog.SetActive(v); });

            // --- behaviour
            var c2 = Card("Comportement", 5);
            AddToggle(c2, 0, "M'écouter quand je parle à Claude", "Réagit quand tu tapes ou dictes dans Claude", frog.S.Listen, delegate (bool v) { frog.S.Listen = v; frog.S.Save(); });
            AddToggle(c2, 1, "Attraper la souris avec sa langue", "Quand on l'embête trop", frog.S.Tongue, delegate (bool v) { frog.S.Tongue = v; frog.S.Save(); });
            AddToggle(c2, 2, "Mouches", "Une mouche passe de temps en temps", frog.S.Flies, delegate (bool v) { frog.S.Flies = v; frog.S.Save(); });
            AddSleep(c2, 3);
            AddToggle(c2, 4, "Accessoires de saison", "Bonnet de Noël en décembre…", frog.S.Seasonal, delegate (bool v) { frog.S.Seasonal = v; frog.S.Save(); });

            // --- claude
            var c3 = Card("Claude", 1);
            hookStatus = new Label { AutoSize = false, Location = new Point(16, 40), Size = new Size(260, 40), ForeColor = Theme.Muted, BackColor = Color.Transparent };
            hookBtn = new CuteButton("", true) { Location = new Point(c3.Width - 136, 42), Width = 120 };
            hookBtn.Click += delegate { ToggleHooks(); };
            c3.Controls.Add(hookStatus); c3.Controls.Add(hookBtn);
            RefreshHooks();

            // --- updates
            var c4 = Card("Mises à jour", 2);
            updateStatus = new Label { AutoSize = false, Location = new Point(16, 40), Size = new Size(270, 40), ForeColor = Theme.Muted, BackColor = Color.Transparent, Text = "Version actuelle : v" + Program.Version };
            updateBtn = new CuteButton("Vérifier", true) { Location = new Point(c4.Width - 136, 42), Width = 120 };
            updateBtn.Click += delegate { CheckUpdates(); };
            installBtn = new CuteButton("Installer", true) { Location = new Point(c4.Width - 136, 42), Width = 120, Visible = false };
            installBtn.Click += delegate { installBtn.Enabled = false; updateStatus.Text = "Téléchargement…"; Updater.DownloadAndRestart(updateUrl, this, delegate (string m) { updateStatus.Text = m; }); };
            c4.Controls.Add(updateStatus); c4.Controls.Add(updateBtn); c4.Controls.Add(installBtn);
            AddToggle(c4, 1, "Vérifier au démarrage", "Une fois par jour, sur GitHub (" + frog.S.Repo + ")", frog.S.AutoUpdate, delegate (bool v) { frog.S.AutoUpdate = v; frog.S.Save(); });

            // footer
            var reset = new CuteButton("Remettre au-dessus de l'heure", false) { Location = new Point(18, y + 4), Width = 230 };
            reset.Click += delegate { frog.ResetPosition(); };
            var close = new CuteButton("Fermer", true) { Location = new Point(460 - 18 - 110, y + 4), Width = 110 };
            close.Click += delegate { Close(); };
            Controls.Add(reset); Controls.Add(close);
            ClientSize = new Size(460, y + 52);
        }

        Panel Card(string title, int rows)
        {
            int h = 36 + rows * 54 + 6;
            var p = new Panel { Location = new Point(14, y), Size = new Size(432, h), BackColor = Theme.Cream };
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
            Controls.Add(p);
            y += h + 10;
            return p;
        }
        void AddRowText(Panel card, int row, string title, string sub, int width = 320)
        {
            int top = 36 + row * 54;
            var a = new Label { Text = title, AutoSize = false, Location = new Point(16, top + 4), Size = new Size(width, 22), Font = Theme.Font(10f, true), ForeColor = Theme.Ink, BackColor = Color.Transparent };
            var b = new Label { Text = sub, AutoSize = false, Location = new Point(16, top + 25), Size = new Size(width, 20), Font = Theme.Font(8.5f, false), ForeColor = Theme.Muted, BackColor = Color.Transparent };
            card.Controls.Add(a); card.Controls.Add(b); a.SendToBack(); b.SendToBack();
        }
        void AddToggle(Panel card, int row, string title, string sub, bool value, Action<bool> changed)
        {
            AddRowText(card, row, title, sub);
            var t = new CuteToggle { Checked = value, Location = new Point(card.Width - 64, 36 + row * 54 + 10) };
            t.Changed += delegate { changed(t.Checked); };
            card.Controls.Add(t);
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
            AddRowText(card, row, "S'endort après", "Sans activité de ta part ni de Claude");
            sleepValue = new Label { AutoSize = false, Location = new Point(card.Width - 64 - 70, 36 + row * 54 + 14), Size = new Size(64, 20), TextAlign = ContentAlignment.MiddleRight, Font = Theme.Font(10f, true), ForeColor = Theme.GreenDark, BackColor = Color.Transparent };
            var minus = new CuteButton("−", false) { Location = new Point(card.Width - 64, 36 + row * 54 + 10), Width = 22, Height = 26 };
            var plus = new CuteButton("+", false) { Location = new Point(card.Width - 38, 36 + row * 54 + 10), Width = 22, Height = 26 };
            Action show = delegate { int v = frog.S.SleepAfter; sleepValue.Text = v < 60 ? v + " s" : (v / 60) + " min" + (v % 60 > 0 ? " " + (v % 60) : ""); };
            int[] steps = { 15, 30, 45, 60, 120, 300, 600 };
            minus.Click += delegate { int i = Array.IndexOf(steps, frog.S.SleepAfter); frog.S.SleepAfter = steps[Math.Max(0, (i < 0 ? 1 : i) - 1)]; frog.S.Save(); show(); };
            plus.Click += delegate { int i = Array.IndexOf(steps, frog.S.SleepAfter); frog.S.SleepAfter = steps[Math.Min(steps.Length - 1, (i < 0 ? 1 : i) + 1)]; frog.S.Save(); show(); };
            show();
            card.Controls.Add(sleepValue); card.Controls.Add(minus); card.Controls.Add(plus);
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
                hookStatus.Text += "\r\nOuvre une nouvelle session Claude Code pour que ce soit pris en compte.";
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
