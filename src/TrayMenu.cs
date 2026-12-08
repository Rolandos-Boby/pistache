// The little menu of the icon next to the clock (left or right click): Visible, Mes tâches, Réglages, Pause 1 h, Quitter.
// Pixel art like her other windows. "Pause 1 h": she goes away for an hour and comes back by herself.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Pistache
{
    partial class FrogForm
    {
        public long PausedUntil;                       // 0 = no pause
        System.Windows.Forms.Timer pauseTimer;
        public bool Paused { get { return PausedUntil > 0; } }
        public void PauseHour() { PauseFor(3600000); }
        public void PauseFor(long ms)
        {
            if (!allowShow) return;
            SetActive(false); S.Enabled = true; S.Save();        // hidden for now, but she is back after a restart
            PausedUntil = Program.NowMs() + ms;
            if (pauseTimer == null)
            {
                pauseTimer = new System.Windows.Forms.Timer { Interval = 10000 };
                pauseTimer.Tick += delegate { if (PausedUntil == 0) pauseTimer.Stop(); else if (Program.NowMs() >= PausedUntil) EndPause(); };
            }
            pauseTimer.Start();
            if (tray != null) tray.Tip("Pistache - en pause jusqu'à " + DateTime.Now.AddMilliseconds(ms).ToString("HH:mm"));
        }
        public void EndPause()
        {
            if (pauseTimer != null) pauseTimer.Stop();
            if (PausedUntil == 0) return;
            SetActive(true);
        }
        void PauseCleared() { if (PausedUntil > 0 && tray != null) tray.Tip("Pistache"); PausedUntil = 0; }
    }

    class TrayMenu : PixelBase
    {
        const int W = 124, ROW = 15, TOP = 25;
        class Item { public string Icon, Text, Right; public Action Do; public bool Toggle, On, Quit; public int Y; }
        readonly List<Item> items = new List<Item>();
        Tray tray; int hover = -1;

        public TrayMenu(FrogForm f, Tray t) : base(f, W, 40)
        {
            tray = t; Text = "Pistache"; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            Build();
            ph = TOP + items.Count * ROW + 4 + 4; ClientSize = new Size(pw * S, ph * S);
        }
        void Build()
        {
            items.Clear();
            var f = frog;
            items.Add(new Item { Icon = "ic_eye", Text = "Visible", Toggle = true, On = f.Active,
                Do = delegate { if (frog.Paused) frog.EndPause(); else frog.SetActive(!frog.Active); } });
            items.Add(new Item { Icon = "tool_agenda", Text = "Mes tâches", Do = delegate { frog.ShowAgenda(); } });
            items.Add(new Item { Icon = "m_gear", Text = "Réglages", Do = delegate { if (tray != null) tray.ShowSettings(); } });
            if (f.Paused)
                items.Add(new Item { Icon = "ic_pause", Text = "Reprendre", Right = DateTime.Now.AddMilliseconds(Math.Max(0, f.PausedUntil - Program.NowMs())).ToString("HH:mm"), Do = delegate { frog.EndPause(); } });
            else
                items.Add(new Item { Icon = "ic_pause", Text = "Pause 1 h", Right = f.Active ? null : "cachée", Do = f.Active ? (Action)delegate { frog.PauseHour(); } : null });
            items.Add(new Item { Icon = "tool_x", Text = "Quitter", Quit = true, Do = delegate { frog.Quit(); } });
        }
        public void ShowNearTray()
        {
            var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(Math.Max(wa.Left + 8, Math.Min(wa.Right - Width - 8, Cursor.Position.X - Width / 2)), wa.Bottom - Height - 8);
            Show(); Activate();
        }
        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); Close(); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); base.OnKeyDown(e); }
        int At(Point p)
        {
            int x = p.X / S, y = p.Y / S;
            if (x < 3 || x >= pw - 3) return -1;
            for (int i = 0; i < items.Count; i++) if (items[i].Do != null && y >= items[i].Y && y < items[i].Y + ROW) return i;
            return -1;
        }
        protected override void OnMouseMove(MouseEventArgs e) { int h = At(e.Location); if (h != hover) { hover = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); } }
        protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            int i = At(e.Location); if (i < 0) return;
            var it = items[i];
            if (it.Toggle) { it.Do(); Build(); Invalidate(); return; }   // a switch: the menu stays open
            Close(); it.Do();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            px = new int[pw * ph];
            Header("PISTACHE");
            int y = TOP;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it.Quit) { for (int x = 8; x < pw - 8; x++) Set(x, y + 1, Rgb(0xE2D9BC)); y += 4; }
                it.Y = y;
                bool off = it.Do == null;
                if (i == hover && !off) Box(4, y, pw - 8, ROW - 1, it.Quit ? 0xFBE3DE : 0xE9F5DC, it.Quit ? 0xE8B4AA : 0xB9DC9A, 3);
                PIcon(it.Icon, 13, y + 7, 12, 12, off);
                PTextM(it.Text, 24, y + 3, off ? 0xB0A890 : it.Quit ? 0xAE2B32 : 0x2B2340, 0);
                if (it.Toggle)
                {
                    int x = pw - 26;
                    Box(x, y + 3, 18, 9, it.On ? 0x7BC043 : 0xD6D0B8, it.On ? 0x4E9A3C : 0xB9B39C, 4);
                    Box(it.On ? x + 10 : x + 2, y + 4, 7, 7, 0xFFFFFF, 0xFFFFFF, 3);
                }
                if (it.Right != null) PTextM(it.Right, pw - 9 - TextWM(it.Right), y + 3, 0x9A9278, 0);
                y += ROW;
            }
            Blit(e);
        }
    }
}
