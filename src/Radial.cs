// Right-click menu around the frog (buttons in an arc above her) and the animation workshop (dev tool).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Pistache
{
    class RadialMenu : Form
    {
        class Btn { public string Icon, Label; public Action Do; public PointF Target; }
        FrogForm frog;
        List<Btn> btns = new List<Btn>();
        int hover = -1, s;
        long openAt;
        PointF center;               // frog head, in window coordinates
        float R, r;
        Timer timer;
        int lastHover = -2;

        public RadialMenu(FrogForm f, Point headScreen, int scale)
        {
            frog = f; s = Math.Max(2, scale);
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            Add("btn_claude", "Ouvrir Claude", delegate { frog.OpenClaude(); });
            Add("btn_food", f.S.Flies ? "Appeler une mouche" : "Mouches désactivées", delegate { frog.CallFly(); });
            Add("btn_sleep", f.Sleeping ? "Réveiller" : "Faire dodo", delegate { frog.ToggleSleep(); });
            Add("btn_hat", "Chapeaux", delegate { frog.ShowHats(); });
            Add("btn_gear", "Réglages", delegate { frog.ShowSettings(); });
            R = 34 * s; r = 8.5f * s;
            int pad = 6 * s, labelH = 12 * s;
            int w = (int)(2 * (R + r) + pad * 2), h = (int)(R + r * 2 + pad * 2 + labelH);
            Size = new Size(w, h);
            center = new PointF(w / 2f, h - r - pad);
            Location = new Point(headScreen.X - w / 2, headScreen.Y - (int)center.Y);
            for (int i = 0; i < btns.Count; i++)
            {
                double a = Math.PI * (1.12 + 0.76 * i / Math.Max(1, btns.Count - 1));
                btns[i].Target = new PointF(center.X + (float)(Math.Cos(a) * R), center.Y + (float)(Math.Sin(a) * R * 0.9));
            }
            openAt = Program.NowMs();
            timer = new Timer(); timer.Interval = 15; timer.Tick += delegate { Draw(); }; timer.Start();
        }
        void Add(string icon, string label, Action a) { var b = new Btn(); b.Icon = icon; b.Label = label; b.Do = a; btns.Add(b); }

        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_TOPMOST; return cp; }
        }
        public void Open() { Show(); Activate(); Native.SetForegroundWindow(Handle); Draw(); }
        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); Close(); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); base.OnKeyDown(e); }
        protected override void OnFormClosed(FormClosedEventArgs e) { timer.Stop(); timer.Dispose(); base.OnFormClosed(e); }

        PointF Pos(int i, long now)
        {
            float k = (float)Math.Max(0, Math.Min(1, (now - openAt) / 170.0 - i * 0.05));
            k = 1 - (1 - k) * (1 - k) * (1 - k);              // ease out
            return new PointF(center.X + (btns[i].Target.X - center.X) * k, center.Y + (btns[i].Target.Y - center.Y) * k);
        }
        int At(Point p)
        {
            long now = Program.NowMs();
            for (int i = 0; i < btns.Count; i++) { var q = Pos(i, now); if (Math.Pow(p.X - q.X, 2) + Math.Pow(p.Y - q.Y, 2) <= r * r * 1.2) return i; }
            return -1;
        }
        protected override void OnMouseMove(MouseEventArgs e) { hover = At(e.Location); Cursor = hover >= 0 ? Cursors.Hand : Cursors.Default; }
        protected override void OnMouseLeave(EventArgs e) { hover = -1; }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            int i = At(e.Location);
            if (i < 0) { Close(); return; }
            var a = btns[i].Do; Close(); a();
        }

        void Draw()
        {
            long now = Program.NowMs();
            bool animating = now - openAt < 400;
            if (!animating && hover == lastHover) return;
            lastHover = hover;
            using (var bmp = new Bitmap(Width, Height, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                for (int i = 0; i < btns.Count; i++)
                {
                    var p = Pos(i, now);
                    float k = (float)Math.Max(0, Math.Min(1, (now - openAt) / 170.0 - i * 0.05));
                    float rr = r * (0.55f + 0.45f * k) * (i == hover ? 1.14f : 1f);
                    using (var b = new SolidBrush(Color.FromArgb(60, 0, 0, 0))) g.FillEllipse(b, p.X - rr + s * 0.6f, p.Y - rr + s, rr * 2, rr * 2);
                    using (var b = new SolidBrush(i == hover ? Theme.GreenLight : Theme.Card)) g.FillEllipse(b, p.X - rr, p.Y - rr, rr * 2, rr * 2);
                    using (var pen = new Pen(i == hover ? Theme.GreenDark : Theme.Green, Math.Max(2f, s * 0.8f))) g.DrawEllipse(pen, p.X - rr, p.Y - rr, rr * 2, rr * 2);
                    Rectangle ir;
                    if (frog.Spr.Overlays.TryGetValue(btns[i].Icon, out ir))
                    {
                        g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                        float iw = ir.Width * s * k, ih = ir.Height * s * k;
                        g.DrawImage(frog.Spr.Over, new RectangleF(p.X - iw / 2, p.Y - ih / 2, iw, ih), ir, GraphicsUnit.Pixel);
                        g.PixelOffsetMode = PixelOffsetMode.Default;
                    }
                }
                if (hover >= 0)
                {   // name of the hovered button, in a little pill above the arc
                    using (var f = new Font("Segoe UI", Math.Max(9f, 3.6f * s), FontStyle.Bold, GraphicsUnit.Pixel))
                    {
                        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                        string t = btns[hover].Label;
                        var sz = g.MeasureString(t, f);
                        float w = sz.Width + 14, h = sz.Height + 6, x = Math.Max(2, Math.Min(Width - w - 2, Pos(hover, now).X - w / 2)), y = 2;
                        using (var path = Theme.Round(new RectangleF(x, y, w, h), h / 2))
                        {
                            using (var b = new SolidBrush(Theme.GreenDark)) g.FillPath(b, path);
                        }
                        using (var b = new SolidBrush(Color.White)) g.DrawString(t, f, b, x + 7, y + 3);
                    }
                }
                Native.Present(this, bmp, Left, Top);
            }
        }
    }

    // ------------------------------------------------------------------ dev tool: play any animation / show any frame
    class Workshop : Form
    {
        FrogForm frog;
        ListBox frames;
        PictureBox preview;
        static readonly string[][] EventList = {
            new[] { "think", "Réfléchit (bulle)" }, new[] { "intense", "Réfléchit très fort" }, new[] { "done", "Claude a fini" }, new[] { "victory", "Danse de victoire" },
            new[] { "knock", "Permission : toc toc" }, new[] { "fail", "Commande échouée" }, new[] { "testfail", "Tests ratés : pleure" }, new[] { "testok", "Tests réussis : applaudit" },
            new[] { "listen", "Écoute (frappe)" }, new[] { "voice", "Écoute (micro)" }, new[] { "sleep", "Dodo" }, new[] { "love", "Câlin" },
            new[] { "laugh", "Fou rire" }, new[] { "salto", "Salto" }, new[] { "annoyed", "Agacée" }, new[] { "angry", "En colère" },
            new[] { "grumpy", "Vexée (chute)" }, new[] { "panic", "Panique" }, new[] { "seasick", "Mal de mer" }, new[] { "battery", "Batterie faible" },
            new[] { "music", "Danse (musique)" }, new[] { "eat", "Bouche grande ouverte" }, new[] { "gulp", "Gobe un fichier" }, new[] { "fly", "Mouche" },
            new[] { "drop", "Tomber du haut" }, new[] { "hang", "S'accrocher (langue)" }, new[] { "tongue", "Langue sur la souris" }, new[] { "idle", "Revenir à la normale" },
        };

        public Workshop(FrogForm f)
        {
            frog = f;
            Text = "Pistache - Atelier d'animations"; Icon = f.AppIcon;
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Cream; Font = Theme.Font(9f, false); AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(760, 560);
            Controls.Add(new Label { Text = "Événements", Location = new Point(16, 12), AutoSize = true, Font = Theme.Font(11f, true), ForeColor = Theme.GreenDark });
            for (int i = 0; i < EventList.Length; i++)
            {
                string key = EventList[i][0];
                var b = new CuteButton(EventList[i][1], false) { Location = new Point(16 + (i % 2) * 196, 40 + (i / 2) * 36), Width = 188, Height = 30, Font = Theme.Font(8.5f, true) };
                b.Click += delegate { frog.DevTrigger(key); };
                Controls.Add(b);
            }
            Controls.Add(new Label { Text = "Images (" + f.Spr.Frames.Count + ")", Location = new Point(420, 12), AutoSize = true, Font = Theme.Font(11f, true), ForeColor = Theme.GreenDark });
            frames = new ListBox { Location = new Point(420, 40), Size = new Size(150, 470), Font = Theme.Font(9f, false), BorderStyle = BorderStyle.FixedSingle };
            var names = new List<string>(f.Spr.Frames.Keys); names.Sort();
            foreach (var n in names) frames.Items.Add(n);
            preview = new PictureBox { Location = new Point(582, 40), Size = new Size(160, 160), BackColor = Theme.Card, BorderStyle = BorderStyle.FixedSingle };
            frames.SelectedIndexChanged += delegate { ShowPreview(); };
            var show = new CuteButton("Afficher sur Pistache", true) { Location = new Point(582, 210), Width = 160, Height = 32 };
            show.Click += delegate { if (frames.SelectedItem != null) frog.DevShowFrame((string)frames.SelectedItem); };
            Controls.Add(frames); Controls.Add(preview); Controls.Add(show);
            Controls.Add(new Label { Text = "Chaque animation dure quelques secondes,\npuis Pistache reprend sa vie normale.", Location = new Point(582, 254), Size = new Size(170, 60), ForeColor = Theme.Muted });
        }
        void ShowPreview()
        {
            if (frames.SelectedItem == null) return;
            var src = frog.Spr.FrameRect((string)frames.SelectedItem);
            var b = new Bitmap(160, 160);
            using (var g = Graphics.FromImage(b))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(frog.Spr.Sheets[0], new Rectangle(0, 0, 160, 160), src, GraphicsUnit.Pixel);
            }
            var old = preview.Image; preview.Image = b; if (old != null) old.Dispose();
        }
    }
}
