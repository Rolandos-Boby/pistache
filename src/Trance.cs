// The trance of the tool ring around the mouse (validated boards 11 to 13). When a ring opens under the mouse she teleports to its
// middle ("!", a puff at her place, a flash in the middle), floats there in her trance (cosmic eyes, very wide open mouth, praying hands)
// in front of golden rays that turn and little stars that twinkle, and her tongue follows the mouse to the tool under it.
// When the ring closes, a puff where she was in the middle and she pops back home just as fast (a puff fading over her).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Pistache
{
    partial class FrogForm
    {
        public long TranceAt, TranceBackAt;          // when she left for the ring / came back home (0: not now)
        double tranceX, tranceY;
        const int TranceSurprise = 120, TranceBackMs = 220;

        public bool CanTrance()
        {
            return !IsCompanion && S.Trance && allowShow && Visible && !dragging && !mouseDown && TranceAt == 0 && Spr.Frames.ContainsKey("trance_0");
        }
        public void TranceGo()
        {
            if (TranceAt > 0) return;
            long now = Program.NowMs();
            // back home a moment ago (one ring right after another): no "!" this time, she is away at once
            TranceAt = TranceBackAt > 0 && now - TranceBackAt < 400 ? now - TranceSurprise - 300 : now;
            TranceBackAt = 0; tranceX = px; tranceY = py; lastKey = null;
            TongueHide();
        }
        public void TranceBack()
        {
            if (TranceAt == 0) return;
            TranceAt = 0; TranceBackAt = Program.NowMs(); lastKey = null;
        }
        // 1: "!" (she saw the ring open), 2: away, 3: just back (the puff fades over her), 0: nothing
        int TrancePhase(long now)
        {
            if (TranceAt > 0) return now - TranceAt < TranceSurprise ? 1 : 2;
            if (TranceBackAt > 0) { if (now - TranceBackAt < TranceBackMs) return 3; TranceBackAt = 0; }
            return 0;
        }
        string TranceKey(long now)
        {
            int ph = TrancePhase(now);
            return ph == 3 ? "B" + (now - TranceBackAt) / 55 : ph == 1 ? "!" : "";
        }
        // while she is away: only the puff where she was (then nothing); true when this frame is drawn here
        bool RenderTranceAway(long now)
        {
            if (TrancePhase(now) != 2) return false;
            px = tranceX; py = tranceY; vx = vy = 0;          // she stays where she was, for when she comes back
            int step = (int)Math.Min(4, (now - TranceAt - TranceSurprise) / 60);
            string k = "trance|" + step + "|" + scale;
            int x = (int)px, y = (int)py;
            if (k == lastKey) { if (x != lastX || y != lastY) { Native.Move(this, x, y); lastX = x; lastY = y; } return true; }
            using (var bmp = new Bitmap(CW * scale, CH * scale, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                if (step < 4) DrawPuff(g, TranceArt.PuffOut[step], step * 0.6);
                Native.Present(this, bmp, x, y);
            }
            lastKey = k; lastX = x; lastY = y;
            return true;
        }
        // just back: the puff fades over her
        void DrawTranceBack(Graphics g, long now)
        {
            if (TrancePhase(now) != 3) return;
            int step = (int)((now - TranceBackAt) / 55);
            if (step < 4) DrawPuff(g, new[] { 1.0, 0.8, 0.5, 0.25 }[step], 0);
        }
        // a white cloud of little balls (her window: sprite pixels times scale)
        void DrawPuff(Graphics g, double k, double rise)
        {
            var L = new TranceArt.Layer(CW, CH);
            TranceArt.Puff(L, FX + 20, FY + 26 - (int)rise, k);
            using (var bmp = L.ToBitmap())
            {
                var im = g.InterpolationMode; var po = g.PixelOffsetMode;
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(bmp, new Rectangle(0, 0, CW * scale, CH * scale));
                g.InterpolationMode = im; g.PixelOffsetMode = po;
            }
        }
        // her trance picture (step i of 16) with her hat, at x, y in pixels, z pixels per sprite pixel
        public void DrawTranceSelf(Graphics g, int x, int y, int z, int i)
        {
            string fr = "trance_" + (i % 16);
            if (!Spr.Frames.ContainsKey(fr)) fr = "happy_0";
            g.DrawImage(Spr.Sheets[0], new Rectangle(x, y, Spr.FW * z, Spr.FH * z), Spr.FrameRect(fr), GraphicsUnit.Pixel);
            string hat = NightCap ? "nightcap" : Sprites.ResolveHat(S.Hat); Rectangle hr;
            if (hat != null && Spr.Hats.TryGetValue(hat, out hr))
            {
                int sh; Spr.Shifts.TryGetValue(fr, out sh);
                g.DrawImage(Spr.HatSheet, new Rectangle(x + Spr.HatAt.X * z, y + (Spr.HatAt.Y - hr.Height + sh) * z, hr.Width * z, hr.Height * z), hr, GraphicsUnit.Pixel);
            }
        }
    }

    // the puff where she was in the middle of the ring, when it closes (the ring is already gone; she pops back home meanwhile).
    // Click-through, never in captures (GrabScreen hides all her windows).
    class PuffForm : Form
    {
        const int N = 40;                   // sprite pixels a side
        int s, step = -1; long born; Timer timer;
        public static void Pop(Point middle, int scale)
        {
            if (Program.Quitting) return;
            try { var f = new PuffForm(middle, scale); f.Step(); f.Show(); Native.SetWindowPos(f.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); } catch { }
        }
        PuffForm(Point c, int scale)
        {
            s = Math.Max(1, scale);
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            Size = new Size(N * s, N * s); Location = new Point(c.X - N * s / 2, c.Y - N * s / 2);
            born = Program.NowMs();
            timer = new Timer(); timer.Interval = 15; timer.Tick += delegate { Step(); }; timer.Start();
        }
        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_TOPMOST | Native.WS_EX_NOACTIVATE | 0x20; return cp; }
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        void Step()
        {
            int st = (int)((Program.NowMs() - born) / 60);
            if (st >= TranceArt.PuffOut.Length) { timer.Stop(); Close(); return; }
            if (st == step) return; step = st;
            var L = new TranceArt.Layer(N, N); TranceArt.Puff(L, N / 2, N / 2 - (int)(st * 0.6), TranceArt.PuffOut[st]);
            using (var small = L.ToBitmap())
            using (var bmp = new Bitmap(N * s, N * s, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(small, new Rectangle(0, 0, N * s, N * s));
                Native.Present(this, bmp, Left, Top);
            }
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { timer.Stop(); timer.Dispose(); base.OnFormClosed(e); }
    }

    // pixel drawing for the trance (same helpers as the boards): one int per sprite pixel, drawn z times bigger
    static class TranceArt
    {
        public class Layer
        {
            public int W, H; public int[] P;
            public Layer(int w, int h) { W = Math.Max(1, w); H = Math.Max(1, h); P = new int[W * H]; }
            public void Set(double x, double y, int rgb)
            {
                int ix = (int)Math.Floor(x + 0.5), iy = (int)Math.Floor(y + 0.5);
                if (ix >= 0 && iy >= 0 && ix < W && iy < H) P[iy * W + ix] = unchecked((int)0xFF000000) | rgb;
            }
            public void SetA(int x, int y, int argb) { if (x >= 0 && y >= 0 && x < W && y < H) P[y * W + x] = argb; }
            public int Get(int x, int y) { return x >= 0 && y >= 0 && x < W && y < H ? P[y * W + x] : 0; }
            public void Clear() { Array.Clear(P, 0, P.Length); }
            public Bitmap ToBitmap()
            {
                var b = new Bitmap(W, H, PixelFormat.Format32bppArgb);
                var d = b.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                Marshal.Copy(P, 0, d.Scan0, P.Length); b.UnlockBits(d);
                return b;
            }
        }
        static int Mix(int a, int b, double t)
        {
            Func<int, int> ch = delegate (int sh) { int x = (a >> sh) & 255, y = (b >> sh) & 255; return Math.Max(0, Math.Min(255, (int)Math.Round(x * (1 - t) + y * t))); };
            return (ch(16) << 16) | (ch(8) << 8) | ch(0);
        }
        static int Dim(int rgb, double k) { return Mix(0, rgb, k); }

        public static void Glow(Layer g, int cx, int cy, int R, int c, double dither)
        {
            for (int y = -R; y <= R; y++) for (int x = -R; x <= R; x++)
                {
                    double d = Math.Sqrt(x * x + y * y); if (d > R) continue;
                    if (d > R * dither && (x + y) % 2 != 0) continue;
                    if (d > R * 0.85 && (x % 2 != 0 || y % 2 != 0)) continue;
                    g.Set(cx + x, cy + y, c);
                }
        }
        public static void Sunburst(Layer g, int cx, int cy, int R, int n, int c1, int c2, double rot)
        {
            double step = 2 * Math.PI / n;
            for (int y = -R; y <= R; y++) for (int x = -R; x <= R; x++)
                {
                    double d = Math.Sqrt(x * x + y * y); if (d > R || d < 3) continue;
                    double a = Math.Atan2(y, x) + Math.PI + rot; int k = (int)Math.Floor(a / step);
                    if (k % 2 != 0) continue; double t = d / R;
                    if (t > 0.65 && (x + y) % 2 != 0) continue; if (t > 0.85 && (x % 2 != 0 || y % 2 != 0)) continue;
                    g.Set(cx + x, cy + y, Mix(c1, c2, t));
                }
        }
        public static void Star(Layer g, int x, int y, int s, int c, int core)
        {
            for (int i = -s; i <= s; i++) { g.Set(x + i, y, c); g.Set(x, y + i, c); }
            if (s >= 3) { g.Set(x - 1, y - 1, c); g.Set(x + 1, y - 1, c); g.Set(x - 1, y + 1, c); g.Set(x + 1, y + 1, c); }
            g.Set(x, y, core);
        }
        public static void Disc(Layer g, int cx, int cy, int r, int fill, int line)
        {
            for (int y = -r - 1; y <= r + 1; y++) for (int x = -r - 1; x <= r + 1; x++)
                {
                    double d = Math.Sqrt(x * x + y * y); if (d > r + 0.3) continue;
                    g.Set(cx + x, cy + y, line >= 0 && d > r - 0.8 ? line : fill);
                }
        }
        // a white cloud of little balls (k: its size, 0 to 1), no word in it
        public static readonly double[] PuffOut = { 0.55, 1.0, 0.85, 0.45 };
        static readonly int[][] PuffBalls = { new[] { 0, 0, 7 }, new[] { -7, 3, 5 }, new[] { 7, 4, 5 }, new[] { -3, -6, 5 }, new[] { 5, -5, 4 } };
        public static void Puff(Layer g, int cx, int cy, double k)
        {
            foreach (var b in PuffBalls) Disc(g, cx + (int)Math.Round(b[0] * 1.3 * (0.6 + 0.4 * k)), cy + (int)Math.Round(b[1] * 1.3 * (0.6 + 0.4 * k)), Math.Max(1, (int)Math.Round(b[2] * 1.3 * k)), 0xFFFFFF, 0xC9C4D6);
        }
        public static void RingLine(Layer g, int cx, int cy, double R, int c, bool dashed)
        {
            for (int a = 0; a < 720; a++) { if (dashed && (a / 18) % 2 != 0) continue; double t = a / 720.0 * 2 * Math.PI; g.Set(cx + Math.Cos(t) * R, cy + Math.Sin(t) * R, c); }
        }
        public static void Line(Layer g, double x0, double y0, double x1, double y1, int c, int r)
        {
            int n = Math.Max(1, (int)Math.Ceiling(Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)) * 2));
            for (int i = 0; i <= n; i++)
            {
                double x = x0 + (x1 - x0) * i / n, y = y0 + (y1 - y0) * i / n;
                if (r <= 0) g.Set(x, y, c); else Disc(g, (int)Math.Floor(x + 0.5), (int)Math.Floor(y + 0.5), r, c, -1);
            }
        }

        // the validated background: golden rays turning (the pattern repeats every two rays), a soft light in the middle
        const int Rays = 18;
        public static void Background(Layer g, int cx, int cy, double ms, int R)
        {
            double period = 2 * (2 * Math.PI / Rays), rot = (ms / 3200.0 * 2 * period) % period;
            Glow(g, cx, cy, (int)Math.Round(R * 0.55), 0xFFF6C9, 0.55);
            Sunburst(g, cx, cy, R, Rays, 0xFFF3B0, 0xE9A93A, rot);
            Glow(g, cx, cy, (int)Math.Round(R * 0.32), 0xFFFBE6, 0.7);
        }
        static readonly int[][] TW = { new[] { -30, -26, 0 }, new[] { 28, -30, 4 }, new[] { -36, 6, 8 }, new[] { 34, 10, 2 }, new[] { -20, 30, 6 }, new[] { 22, 28, 10 }, new[] { 0, -38, 3 }, new[] { -8, 36, 9 } };
        static readonly int[] TWSIZE = { 0, 1, 2, 3, 2, 1, 0, -1, -1, -1, -1, -1 };
        public static void Twinkles(Layer g, int cx, int cy, int t)
        {
            foreach (var w in TW)
            {
                int s = TWSIZE[(t + w[2]) % 12]; if (s < 0) continue;
                if (s == 0) g.Set(cx + w[0], cy + w[1], 0xFFF3B0); else Star(g, cx + w[0], cy + w[1], s, 0xFFE27A, 0xFFFFFF);
            }
        }
        // her little shadow under her (darker on the rays, a soft grey where there is nothing)
        public static void Shadow(Layer g, int cx, int cy, int rx, int ry)
        {
            for (int y = -ry; y <= ry; y++) for (int x = -rx; x <= rx; x++)
                {
                    if ((double)x * x / (rx * rx) + (double)y * y / (ry * ry) > 1) continue;
                    int v = g.Get(cx + x, cy + y);
                    if (((v >> 24) & 255) == 255) g.Set(cx + x, cy + y, Dim(v & 0xFFFFFF, 0.72)); else g.SetA(cx + x, cy + y, 0x3C000000);
                }
        }
        // her tongue, from her mouth to (x1, y1): pink, darker edge, a shiny line along it, a white glint at the tip
        const int TongueC = 0xEC7C86, TongueD = 0x7A2440, TongueH = 0xF7AAB2;
        public static void Tongue(Layer g, double x0, double y0, double x1, double y1)
        {
            int bx0 = (int)Math.Floor(Math.Min(x0, x1)) - 5, by0 = (int)Math.Floor(Math.Min(y0, y1)) - 5;
            var L = new Layer((int)Math.Ceiling(Math.Abs(x1 - x0)) + 11, (int)Math.Ceiling(Math.Abs(y1 - y0)) + 11);
            double ax = x0 - bx0, ay = y0 - by0, ex = x1 - bx0, ey = y1 - by0;
            Line(L, ax, ay, ex, ey, TongueC, 1); Disc(L, (int)Math.Floor(ex + 0.5), (int)Math.Floor(ey + 0.5), 2, TongueC, -1);
            var O = new Layer(L.W, L.H); Array.Copy(L.P, O.P, L.P.Length);
            for (int y = 0; y < L.H; y++) for (int x = 0; x < L.W; x++)
                    if (L.Get(x, y) == 0 && (L.Get(x + 1, y) != 0 || L.Get(x - 1, y) != 0 || L.Get(x, y + 1) != 0 || L.Get(x, y - 1) != 0)) O.Set(x, y, TongueD);
            Line(O, ax, ay, ex, ey - 1, TongueH, 0);
            O.Set(Math.Floor(ex + 0.5) - 1, Math.Floor(ey + 0.5) - 1, 0xFFFFFF);
            for (int y = 0; y < O.H; y++) for (int x = 0; x < O.W; x++) { int v = O.Get(x, y); if (v != 0) g.SetA(bx0 + x, by0 + y, v); }
        }
    }
}
