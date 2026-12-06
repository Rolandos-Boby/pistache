// Her organiser: tasks and appointments (kept in a private GitHub repository if wanted), reminders with her "!" sign,
// the clipboard history, the folders opened most, the giant dirty frog (mouse wheel forced past her biggest size),
// and the pixel drawing helpers shared by her speech bubbles.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace Pistache
{
    // ------------------------------------------------------------------ pixel drawing on a Graphics (z screen pixels per pixel)
    static class PixDraw
    {
        public static int TextW(string s) { return PixelBase.TextWM(s ?? ""); }
        public static void Text(Graphics g, string s, int x, int y, Color c, int z)
        {
            if (string.IsNullOrEmpty(s)) return;
            using (var b = new SolidBrush(c))
                foreach (char ch in s)
                {
                    var gl = PixelBase.GlyphM(ch); int l, r; PixelBase.GlyphSpan(gl, out l, out r);
                    if (r < 0) { x += 3 * z; continue; }
                    for (int dy = 0; dy < gl.Length; dy++) for (int dx = l; dx <= r; dx++) if (gl[dy][dx] == '#') g.FillRectangle(b, x + (dx - l) * z, y + dy * z, z, z);
                    x += (r - l + 2) * z;
                }
        }
        // cut to a width (in pixels of the font), with "..."
        public static string Fit(string s, int maxW)
        {
            s = (s ?? "").Replace("\t", " ").Replace("\r", " ").Replace("\n", " ").Trim();
            if (TextW(s) <= maxW) return s;
            while (s.Length > 1 && TextW(s + "...") > maxW) s = s.Substring(0, s.Length - 1);
            return s.TrimEnd() + "...";
        }
        // a box with stepped corners (w x h pixels at x, y), and a tail under it at tx, leaning to dir (-1 / +1), drawn as one shape
        public static void Bubble(Graphics g, int x, int y, int w, int h, int z, Color border, Color fill, int tx, int dir)
        {
            using (var bb = new SolidBrush(border)) using (var bf = new SolidBrush(fill))
            {
                Steps(g, bb, x, y, w, h, z); Steps(g, bf, x + z, y + z, w - 2, h - 2, z);
                if (tx < 0) return;
                for (int k = 0; k < 4; k++)
                {
                    int cx = tx + dir * k, half = 3 - k;
                    g.FillRectangle(bb, x + (cx - half - 1) * z, y + (h - 1 + k) * z, (2 * half + 3) * z, z);
                    g.FillRectangle(bf, x + (cx - half) * z, y + (h - 2 + k) * z, (2 * half + 1) * z, z);
                }
            }
        }
        public static void Steps(Graphics g, Brush b, int x, int y, int w, int h, int z)
        {
            for (int i = 0; i < h; i++) { int k = i == 0 || i == h - 1 ? 2 : i == 1 || i == h - 2 ? 1 : 0; g.FillRectangle(b, x + k * z, y + i * z, (w - 2 * k) * z, z); }
        }
        public static void Sprite(Graphics g, FrogForm f, string key, int x, int y, int z)
        {
            Rectangle r; if (!f.Spr.Overlays.TryGetValue(key, out r)) return;
            var im = g.InterpolationMode; var po = g.PixelOffsetMode;
            g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(f.Spr.Over, new Rectangle(x, y, r.Width * z, r.Height * z), r.X, r.Y, r.Width, r.Height, GraphicsUnit.Pixel);
            g.InterpolationMode = im; g.PixelOffsetMode = po;
        }
        public static Size SpriteSize(FrogForm f, string key) { Rectangle r; return f.Spr.Overlays.TryGetValue(key, out r) ? r.Size : Size.Empty; }
        public static Color Dark(Color c, int pct) { return Color.FromArgb(c.A, c.R * pct / 100, c.G * pct / 100, c.B * pct / 100); }
        public static Color Light(Color c, int pct) { return Color.FromArgb(c.A, c.R + (255 - c.R) * pct / 100, c.G + (255 - c.G) * pct / 100, c.B + (255 - c.B) * pct / 100); }
        public static Color Mix(Color a, Color b, double k) { return Color.FromArgb((int)(a.R + (b.R - a.R) * k), (int)(a.G + (b.G - a.G) * k), (int)(a.B + (b.B - a.B) * k)); }
        public static List<string> Wrap(string text, int maxW)
        {
            var l = new List<string>(); string cur = "";
            foreach (var w in (text ?? "").Split(' '))
            {
                string t = cur.Length == 0 ? w : cur + " " + w;
                if (TextW(t) > maxW && cur.Length > 0) { l.Add(cur); cur = w; } else cur = t;
            }
            if (cur.Length > 0) l.Add(cur);
            return l;
        }
        static readonly string[] Days = { "dim.", "lun.", "mar.", "mer.", "jeu.", "ven.", "sam." };
        static readonly string[] Months = { "janv.", "févr.", "mars", "avr.", "mai", "juin", "juil.", "août", "sept.", "oct.", "nov.", "déc." };
        public static string Day(DateTime d)
        {
            var today = DateTime.Today;
            if (d.Date == today) return "aujourd'hui";
            if (d.Date == today.AddDays(1)) return "demain";
            return Days[(int)d.DayOfWeek] + " " + d.Day + " " + Months[d.Month - 1];
        }
        public static string When(AgItem it)
        {
            if (!it.HasDue) return "";
            string day = Day(it.Due);
            if (!it.HasTime) return day;
            return (it.Due.Date == DateTime.Today ? "" : day + " ") + it.Due.ToString("HH:mm");
        }
        public static string MonthTitle(DateTime d) { string[] m = { "janvier", "février", "mars", "avril", "mai", "juin", "juillet", "août", "septembre", "octobre", "novembre", "décembre" }; return m[d.Month - 1] + " " + d.Year; }
    }

    // ------------------------------------------------------------------ the giant dirty frog
    partial class FrogForm
    {
        long forceAt; int forceN; GiantForm giant; bool giantBack;
        // more wheel notches while already at her biggest size: she bursts
        void WheelForce(int step)
        {
            long now = Program.NowMs();
            // it takes a long, steady scroll (about 15 notches without a pause) so it never happens by accident
            if (now - forceAt > 600) forceN = 0;
            forceAt = now; forceN += step;
            if (forceN >= 15) StartGiant();
        }
        public void StartGiant()
        {
            if (giant != null || IsCompanion) return;
            forceN = 0;
            var fr = BodyRect(); var wa = Screen.FromPoint(new Point(fr.X + fr.Width / 2, fr.Y)).WorkingArea;
            giant = new GiantForm(this, new Point(fr.X + fr.Width / 2, fr.Bottom), wa, SkinOf(), scale);
            RadialMenu.CloseAll(); TongueHide(); Hide();
            giant.Begin();
        }
        // she rolled out on the left: back on the right at size 2, rolling into place, then a little laugh
        internal void GiantDone(Rectangle wa)
        {
            giant = null;
            SetScale(2);
            platform = IntPtr.Zero; inTub = false;
            px = wa.Right - Width + FX * scale; py = GroundY(wa); vy = 0; vx = 0; grounded = true; thrown = false; fallTopY = py;
            angle = 0; omega = -600; rollTarget = -720; rolling = true; giantBack = true;
            if (allowShow) { Show(); lastKey = ""; }
        }
    }

    class GiantForm : OverlayForm
    {
        FrogForm frog; Rectangle wa; Bitmap art; Color skin; int z, startScale; Point foot;
        long t0; double lastT, angle, cx; System.Windows.Forms.Timer timer; bool done;
        const int AW = 64, AH = 60, CY = 37;
        public GiantForm(FrogForm f, Point footAt, Rectangle area, Color sk, int sc)
        {
            frog = f; wa = area; skin = sk; startScale = sc; foot = footAt;
            z = Math.Max(4, wa.Height / 2 / 50);
            art = PaintArt();
            Bounds = wa;
            cx = Math.Max(wa.Left + 33 * z, Math.Min(wa.Right - 33 * z, footAt.X));
        }
        public void Begin()
        {
            t0 = Program.NowMs(); Show(); Frame();
            timer = new System.Windows.Forms.Timer { Interval = 30 }; timer.Tick += delegate { Frame(); }; timer.Start();
        }
        void Frame()
        {
            if (done) return;
            double t = Program.NowMs() - t0, dt = Math.Min(0.05, (t - lastT) / 1000.0); lastT = t;
            float f = 1, sy = 1; int shakeX = 0;
            if (t < 320)
            {   // pop: from her size to half the screen
                double k = t / 320, s0 = startScale / (double)z;
                f = (float)(s0 + (1 - s0) * (1 - Math.Pow(1 - k, 3)) + 0.12 * Math.Sin(k * Math.PI));
                shakeX = (int)(Math.Sin(t / 18) * 6);
            }
            else if (t < 2300)
            {   // there she is, breathing heavily, drooling
                sy = 1 + 0.03f * (float)Math.Sin(t / 240.0);
                if (t < 750) shakeX = (int)(Math.Sin(t / 25) * 5 * (750 - t) / 430);
            }
            else
            {   // she rolls away to the left
                double w = Math.Min(400, 120 + (t - 2300) * 0.4);
                double da = w * dt; angle -= da; cx -= da * Math.PI / 180 * 25 * z;
                if (cx + 45 * z < wa.Left) { Finish(); return; }
            }
            using (var frame = new Bitmap(AW, AH, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(frame)) { g.DrawImage(art, 0, 0); Animate(g, t); }
                using (var b = new Bitmap(wa.Width, wa.Height, PixelFormat.Format32bppArgb))
                {
                    using (var g = Graphics.FromImage(b))
                    {
                        g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                        float s = z * f;
                        g.TranslateTransform((float)cx - wa.Left + shakeX, foot.Y - wa.Top - (AH - 2 - CY) * s * sy);
                        g.RotateTransform((float)angle);
                        g.ScaleTransform(s, s * sy);
                        g.DrawImage(frame, new RectangleF(-AW / 2f, -CY, AW, AH));
                    }
                    Native.Present(this, b, wa.Left, wa.Top);
                }
            }
        }
        void Finish()
        {
            done = true; timer.Stop(); timer.Dispose();
            Close();
            frog.GiantDone(wa);
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { if (art != null) art.Dispose(); base.OnFormClosed(e); }
        static double E(double x, double y, double cx, double cy, double rx, double ry) { double a = (x - cx) / rx, b = (y - cy) / ry; return Math.Sqrt(a * a + b * b); }
        // huge, round and dirty: two tiny mean eyes, a big mouth full of drool, a big belly
        Bitmap PaintArt()
        {
            var b = new Bitmap(AW, AH, PixelFormat.Format32bppArgb);
            Color ink = Color.FromArgb(24, 16, 26), dark = PixDraw.Mix(skin, Color.Black, 0.55), shade = PixDraw.Mix(skin, Color.Black, 0.22), light = PixDraw.Mix(skin, Color.White, 0.18);
            Color belly = PixDraw.Mix(skin, Color.FromArgb(236, 222, 180), 0.55), bellyDark = PixDraw.Mix(belly, Color.Black, 0.15), dirt = Color.FromArgb(104, 80, 50), dirt2 = Color.FromArgb(76, 60, 38);
            Color mouthIn = Color.FromArgb(74, 14, 28), tongue = Color.FromArgb(212, 91, 122), tooth = Color.FromArgb(250, 246, 226);
            bool[,] inside = new bool[AW, AH];
            for (int y = 0; y < AH; y++) for (int x = 0; x < AW; x++)
            {
                double px = x + 0.5, py = y + 0.5;
                inside[x, y] = E(px, py, 32, 37, 30.5, 21.5) <= 1 || E(px, py, 19, 16, 7.5, 7) <= 1 || E(px, py, 45, 16, 7.5, 7) <= 1;
            }
            var rnd = new Random(11);
            for (int y = 0; y < AH; y++) for (int x = 0; x < AW; x++)
            {
                if (!inside[x, y]) continue;
                bool edge = x == 0 || y == 0 || x == AW - 1 || y == AH - 1 || !inside[x - 1, y] || !inside[x + 1, y] || !inside[x, y - 1] || !inside[x, y + 1];
                double px = x + 0.5, py = y + 0.5;
                Color c = skin;
                double body = E(px, py, 32, 37, 30.5, 21.5);
                if (body > 0.78 && py > 40) c = shade;
                if (body < 0.6 && px < 26 && py < 34) c = light;
                double bel = E(px, py, 32, 45, 19, 12);
                if (bel <= 1) c = bel > 0.9 ? bellyDark : belly;
                double mo = E(px, py, 32, 28.5, 18.5, 6.5);
                if (mo <= 1)
                {
                    c = mo > 0.84 ? dark : mouthIn;
                    if (mo <= 0.84 && E(px, py, 32, 32, 10, 3) <= 1) c = tongue;
                }
                if (edge) c = ink;
                b.SetPixel(x, y, c);
            }
            // teeth, crooked
            foreach (var tx in new[] { 18, 22, 26, 38, 42, 46 }) for (int dy = 0; dy < 2 + (tx % 3 == 0 ? 1 : 0); dy++) { int ty = 23 + dy; if (E(tx + 0.5, ty + 0.5, 32, 28.5, 18.5, 6.5) < 0.95) b.SetPixel(tx, ty, tooth); }
            foreach (var tx in new[] { 24, 40 }) { b.SetPixel(tx, 33, tooth); b.SetPixel(tx, 32, tooth); }
            // tiny mean eyes, red veins, dark bags, frowning brows
            foreach (var ex in new[] { 19, 45 })
            {
                for (int y = 14; y <= 16; y++) for (int x = ex - 1; x <= ex + 1; x++) b.SetPixel(x, y, Color.FromArgb(246, 240, 214));
                b.SetPixel(ex, 15, ink); b.SetPixel(ex - 2, 15, Color.FromArgb(214, 60, 60)); b.SetPixel(ex + 2, 14, Color.FromArgb(214, 60, 60));
                for (int x = ex - 3; x <= ex + 3; x++) b.SetPixel(x, 18, shade);
                int dir = ex < 32 ? 1 : -1;
                for (int i = 0; i < 7; i++) { int x = ex - 3 * dir + i * dir, y = 9 + i / 2; b.SetPixel(x, y, ink); b.SetPixel(x, y + 1, ink); }
            }
            // little arms on the belly, belly button, dirt everywhere
            foreach (var ax in new[] { 13, 51 })
                for (int y = 41; y <= 49; y++) for (int x = ax - 5; x <= ax + 5; x++)
                {
                    double d = E(x + 0.5, y + 0.5, ax, 45, 5, 3.6); if (d > 1) continue;
                    b.SetPixel(x, y, d > 0.74 ? ink : skin);
                }
            b.SetPixel(32, 48, bellyDark); b.SetPixel(32, 49, bellyDark);
            for (int i = 0; i < 26; i++)
            {
                int x = rnd.Next(4, AW - 4), y = rnd.Next(10, AH - 4);
                if (!inside[x, y] || E(x + 0.5, y + 0.5, 32, 28.5, 19, 7) <= 1) continue;
                var c = b.GetPixel(x, y); if (c.ToArgb() == ink.ToArgb()) continue;
                b.SetPixel(x, y, i % 3 == 0 ? dirt2 : dirt);
                if (i % 2 == 0 && x + 1 < AW && inside[x + 1, y] && b.GetPixel(x + 1, y).ToArgb() != ink.ToArgb()) b.SetPixel(x + 1, y, dirt);
                if (i % 4 == 0 && y + 1 < AH && inside[x, y + 1] && b.GetPixel(x, y + 1).ToArgb() != ink.ToArgb()) b.SetPixel(x, y + 1, dirt2);
            }
            return b;
        }
        void Animate(Graphics g, double t)
        {
            Drool(g, 16, 30, 10 + (int)(9 * (0.5 + 0.5 * Math.Sin(t / 380.0))), t);
            Drool(g, 47, 31, 5 + (int)(3 * (0.5 + 0.5 * Math.Sin(t / 300.0 + 1))), t + 500);
            using (var p = new SolidBrush(Color.FromArgb(200, 130, 168, 58)))
                for (int i = 0; i < 3; i++) for (int y = 0; y < 6; y++) { int x = 10 + i * 22 + (int)Math.Round(Math.Sin(y * 0.9 + t / 160.0 + i) * 1.5); g.FillRectangle(p, x, y, 1, 1); }
            using (var b = new SolidBrush(Color.FromArgb(20, 20, 26)))
                for (int i = 0; i < 2; i++) { double a = t / 170.0 * (i == 0 ? 1 : -1.3) + i * 2; g.FillRectangle(b, 32 + (int)(Math.Cos(a) * (22 + i * 6)), 5 + (int)(Math.Sin(a) * 4), 1, 1); }
        }
        static void Drool(Graphics g, int x, int y, int len, double t)
        {
            int sway = (int)Math.Round(Math.Sin(t / 300.0) * 1.4);
            using (var o = new SolidBrush(Color.FromArgb(111, 183, 211))) using (var m = new SolidBrush(Color.FromArgb(207, 239, 250))) using (var w = new SolidBrush(Color.White))
            {
                for (int i = 0; i < len; i++)
                {
                    int xx = x + i * sway / Math.Max(1, len), wd = i < len / 3 ? 3 : 2;
                    g.FillRectangle(o, xx - 1, y + i, wd + 2, 1); g.FillRectangle(m, xx, y + i, wd, 1); if (i % 3 == 0) g.FillRectangle(w, xx, y + i, 1, 1);
                }
                int dx = x + sway, dy = y + len;
                g.FillRectangle(o, dx - 2, dy, 6, 3); g.FillRectangle(o, dx - 1, dy - 1, 4, 5); g.FillRectangle(m, dx - 1, dy, 4, 3); g.FillRectangle(w, dx, dy, 1, 1);
            }
        }
    }

    // ------------------------------------------------------------------ tasks and appointments
    class AgItem
    {
        public string Text = ""; public DateTime Due; public bool HasDue, HasTime = true, Done, Rdv;
        public string Key { get { return (Rdv ? "r|" : "t|") + Text + "|" + (HasDue ? Due.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : ""); } }
        // when she shows it: the time of a task, 10 min before an appointment, 9:00 for a day without time
        public DateTime RemindAt { get { return !HasTime ? Due.Date.AddHours(9) : Rdv ? Due.AddMinutes(-10) : Due; } }
    }

    static class Agenda
    {
        public static List<AgItem> Items = new List<AgItem>();
        public static string Dir { get { return Path.Combine(Program.DataDir, "agenda"); } }
        public static string Status = "";
        public static volatile bool Reload;          // the files changed (came from another PC)
        public static Action Changed;
        static HashSet<string> fired = new HashSet<string>();
        static string FiredPath { get { return Path.Combine(Program.DataDir, "rappels-vus.txt"); } }
        const string TaskFile = "taches.md", AgendaFile = "agenda.md";

        public static void Load()
        {
            var l = new List<AgItem>();
            try
            {
                string tf = Path.Combine(Dir, TaskFile), af = Path.Combine(Dir, AgendaFile);
                if (File.Exists(tf))
                    foreach (var line in File.ReadAllLines(tf, Encoding.UTF8))
                    {
                        var m = Regex.Match(line.Trim(), @"^[-*] \[( |x|X)\] (.*?)(?:\s+⏰ (\d{4}-\d{2}-\d{2})(?: (\d{1,2}:\d{2}))?)?$");
                        if (!m.Success) continue;
                        var it = new AgItem { Text = m.Groups[2].Value.Trim(), Done = m.Groups[1].Value != " " };
                        if (m.Groups[3].Success) { it.HasDue = true; it.HasTime = m.Groups[4].Success; it.Due = Parse(m.Groups[3].Value, it.HasTime ? m.Groups[4].Value : "00:00"); }
                        l.Add(it);
                    }
                if (File.Exists(af))
                    foreach (var line in File.ReadAllLines(af, Encoding.UTF8))
                    {
                        var m = Regex.Match(line.Trim(), @"^[-*] (~~)?(\d{4}-\d{2}-\d{2})(?: (\d{1,2}:\d{2}))? · (.*?)(~~)?$");
                        if (!m.Success) continue;
                        var it = new AgItem { Rdv = true, HasDue = true, HasTime = m.Groups[3].Success, Text = m.Groups[4].Value.Trim(), Done = m.Groups[1].Success };
                        it.Due = Parse(m.Groups[2].Value, it.HasTime ? m.Groups[3].Value : "00:00");
                        l.Add(it);
                    }
            }
            catch (Exception e) { Program.Log("agenda load: " + e.Message); }
            Items = l;
            try { fired = new HashSet<string>(File.Exists(FiredPath) ? File.ReadAllLines(FiredPath, Encoding.UTF8) : new string[0]); } catch { }
        }
        static DateTime Parse(string d, string t)
        {
            DateTime r;
            if (DateTime.TryParseExact(d + " " + (t.Length == 4 ? "0" + t : t), "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out r)) return r;
            return DateTime.Today;
        }
        static string Clean(string s) { return (s ?? "").Replace("\r", " ").Replace("\n", " ").Replace("⏰", "").Replace("~~", "").Trim(); }
        public static List<AgItem> Tasks()
        {
            var l = Items.FindAll(delegate (AgItem i) { return !i.Rdv; });
            l.Sort(delegate (AgItem a, AgItem b)
            {
                if (a.Done != b.Done) return a.Done ? 1 : -1;
                if (a.HasDue != b.HasDue) return a.HasDue ? -1 : 1;
                return a.HasDue ? a.Due.CompareTo(b.Due) : 0;
            });
            return l;
        }
        public static List<AgItem> Rdvs()
        {
            var l = Items.FindAll(delegate (AgItem i) { return i.Rdv; });
            l.Sort(delegate (AgItem a, AgItem b) { return a.Due.CompareTo(b.Due); });
            return l;
        }
        // writes the files (nice Markdown, easy to read and edit on GitHub) and sends them if the repository is linked
        public static void Save(string msg)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                var sb = new StringBuilder("# Tâches\n\n");
                foreach (var it in Tasks())
                    sb.Append("- [").Append(it.Done ? "x" : " ").Append("] ").Append(Clean(it.Text))
                      .Append(it.HasDue ? " ⏰ " + it.Due.ToString(it.HasTime ? "yyyy-MM-dd HH:mm" : "yyyy-MM-dd", CultureInfo.InvariantCulture) : "").Append("\n");
                File.WriteAllText(Path.Combine(Dir, TaskFile), sb.ToString(), new UTF8Encoding(false));
                sb = new StringBuilder("# Agenda\n");
                string month = "";
                foreach (var it in Rdvs())
                {
                    string m = PixDraw.MonthTitle(it.Due);
                    if (m != month) { month = m; sb.Append("\n## ").Append(char.ToUpper(m[0])).Append(m.Substring(1)).Append("\n\n"); }
                    string line = it.Due.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + (it.HasTime ? " " + it.Due.ToString("HH:mm") : "") + " · " + Clean(it.Text);
                    sb.Append("- ").Append(it.Done ? "~~" + line + "~~" : line).Append("\n");
                }
                File.WriteAllText(Path.Combine(Dir, AgendaFile), sb.ToString(), new UTF8Encoding(false));
                string readme = Path.Combine(Dir, "README.md");
                if (!File.Exists(readme)) File.WriteAllText(readme, Readme, new UTF8Encoding(false));
            }
            catch (Exception e) { Program.Log("agenda save: " + e.Message); }
            if (Changed != null) Changed();
            GitSync.SyncAsync(msg);
        }
        const string Readme = "# Tâches et agenda de Pistache 🐸\n\n" +
            "Ce dépôt est tenu par Pistache, la grenouille de bureau. Elle y range :\n\n" +
            "- **taches.md** : la liste de tâches (`- [ ]` à faire, `- [x]` fait, ⏰ = l'heure du rappel)\n" +
            "- **agenda.md** : les rendez-vous, rangés par mois (`AAAA-MM-JJ HH:MM · quoi`)\n\n" +
            "Chaque PC où elle est installée et liée à ce dépôt récupère les changements tout seul.\n" +
            "Tu peux aussi modifier ces fichiers ici, sur GitHub : elle les relira.\n\n" +
            "Garde ce dépôt **privé** : ce sont tes affaires.\n";

        // the next reminder that has come (each one once; missed ones of the last 12 hours too)
        public static AgItem Due(DateTime now)
        {
            foreach (var it in Items)
            {
                if (it.Done || !it.HasDue) continue;
                DateTime at = it.RemindAt;
                if (at > now || now - at > TimeSpan.FromHours(12) || fired.Contains(it.Key)) continue;
                fired.Add(it.Key);
                try { File.WriteAllLines(FiredPath, new List<string>(fired).ToArray(), Encoding.UTF8); } catch { }
                return it;
            }
            return null;
        }
        public static int Todo() { int n = 0; foreach (var i in Items) if (!i.Done && !i.Rdv) n++; return n; }
    }

    // ------------------------------------------------------------------ the private GitHub repository (git + GitHub CLI or Git Credential Manager)
    static class GitSync
    {
        public const string RepoName = "pistache-agenda";
        static readonly object gate = new object(); static bool running, again; static string nextMsg;
        static string git;
        public static bool On { get { return Directory.Exists(Path.Combine(Agenda.Dir, ".git")); } }
        public static string Run(string exe, string args, string dir, string input, int timeoutMs, out int code)
        {
            code = -1;
            try
            {
                var psi = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = input != null, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
                if (dir != null) psi.WorkingDirectory = dir;
                using (var p = Process.Start(psi))
                {
                    var o = p.StandardOutput.ReadToEndAsync(); var e = p.StandardError.ReadToEndAsync();
                    if (input != null) { p.StandardInput.Write(input); p.StandardInput.Close(); }
                    if (!p.WaitForExit(timeoutMs)) { try { p.Kill(); } catch { } return "timeout"; }
                    code = p.ExitCode; return o.Result + e.Result;
                }
            }
            catch (Exception e) { return e.Message; }
        }
        static string Find(string name, string[] places, string args, string expect)
        {
            foreach (var p in places)
            {
                int c; string o = Run(p, args, null, null, 10000, out c);
                if (c == 0 && o.Contains(expect)) return p;
            }
            return null;
        }
        public static string GitExe()
        {
            if (git != null) return git;
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), la = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            git = Find("git", new[] { "git", Path.Combine(pf, @"Git\cmd\git.exe"), @"C:\Program Files\Git\cmd\git.exe", Path.Combine(la, @"Programs\Git\cmd\git.exe") }, "--version", "git version");
            return git;
        }
        public static string GhExe()
        {
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            return Find("gh", new[] { "gh", Path.Combine(pf, @"GitHub CLI\gh.exe"), @"C:\Program Files\GitHub CLI\gh.exe" }, "--version", "gh version");
        }
        static string G(string args, out int code) { return Run(GitExe(), args, Agenda.Dir, null, 120000, out code); }
        static string First(string s) { s = (s ?? "").Trim(); int i = s.IndexOf('\n'); return i > 0 ? s.Substring(0, i).Trim() : s; }

        // commit what changed here, take what changed elsewhere, send (one at a time, in the background)
        public static void SyncAsync(string msg)
        {
            if (!On) return;
            lock (gate) { if (msg != null) nextMsg = msg; if (running) { again = true; return; } running = true; }
            var th = new Thread(delegate ()
            {
                while (true)
                {
                    string m; lock (gate) { m = nextMsg; nextMsg = null; again = false; }
                    try { Sync(m); } catch (Exception e) { Program.Log("git sync: " + e.Message); }
                    lock (gate) { if (!again) { running = false; break; } }
                }
            });
            th.IsBackground = true; th.Start();
        }
        static void Sync(string msg)
        {
            if (GitExe() == null) { Agenda.Status = "Git introuvable"; return; }
            int c;
            G("add -A", out c);
            if (msg != null || G("status --porcelain", out c).Trim().Length > 0) G("commit -m \"" + (msg ?? "Pistache : mise à jour").Replace("\"", "'") + "\"", out c);
            string before = G("rev-parse HEAD", out c).Trim();
            string o = G("pull --rebase --autostash", out c);
            if (c != 0 && !o.Contains("couldn't find remote ref") && !o.Contains("no such ref"))
            {
                G("rebase --abort", out c);
                Agenda.Status = "en pause (conflit)"; Program.Log("git pull: " + First(o)); return;
            }
            if (G("rev-parse HEAD", out c).Trim() != before) Agenda.Reload = true;
            o = G("push -u origin HEAD", out c);
            Agenda.Status = c == 0 ? "à jour · " + DateTime.Now.ToString("HH:mm") : "pas de connexion";
            if (c != 0) Program.Log("git push: " + First(o));
        }

        // creates the private repository by herself when she can, then links it. Returns null when ready, "nogit", or a message
        public static string Setup(Action<string> say)
        {
            if (GitExe() == null) return "nogit";
            string url = null; int c;
            string gh = GhExe();
            if (gh != null)
            {
                Run(gh, "auth status", null, null, 20000, out c);
                if (c == 0)
                {
                    say("35|Je crée ton dépôt privé...");
                    string login = Run(gh, "api user -q .login", null, null, 20000, out c).Trim();
                    if (c == 0 && login.Length > 0 && !login.Contains(" "))
                    {
                        Run(gh, "repo view " + login + "/" + RepoName, null, null, 20000, out c);
                        if (c != 0) Run(gh, "repo create " + RepoName + " --private --description \"Tâches et agenda de Pistache\"", null, null, 60000, out c);
                        if (c == 0) url = "https://github.com/" + login + "/" + RepoName + ".git";
                    }
                }
            }
            if (url == null)
            {   // Git Credential Manager: opens the GitHub sign-in page if needed, then gives a token for the GitHub API
                say("20|Connecte-toi à GitHub dans la page qui s'ouvre...");
                string o = Run(GitExe(), "credential fill", null, "protocol=https\nhost=github.com\n\n", 300000, out c);
                string user = Field(o, "username"), token = Field(o, "password");
                if (c != 0 || string.IsNullOrEmpty(token)) return "Pas de connexion à GitHub. Réessaie, ou crée le dépôt toi-même (tuto).";
                say("45|Je crée ton dépôt privé...");
                string err, me = Api("GET", "https://api.github.com/user", token, null, out err);
                string login = JsonField(me, "login");
                if (login == null) return "GitHub refuse la connexion (" + err + ").";
                if (Api("GET", "https://api.github.com/repos/" + login + "/" + RepoName, token, null, out err) == null &&
                    Api("POST", "https://api.github.com/user/repos", token, "{\"name\":\"" + RepoName + "\",\"private\":true,\"description\":\"Tâches et agenda de Pistache\"}", out err) == null)
                    return "Impossible de créer le dépôt (" + err + ").";
                Run(GitExe(), "credential approve", null, "protocol=https\nhost=github.com\nusername=" + user + "\npassword=" + token + "\n\n", 20000, out c);
                url = "https://github.com/" + login + "/" + RepoName + ".git";
            }
            return Link(url, say);
        }
        // clones the repository into her agenda folder (what was already on this PC comes along)
        public static string Link(string url, Action<string> say)
        {
            if (GitExe() == null) return "nogit";
            url = url.Trim();
            if (!Regex.IsMatch(url, @"^(https://|git@|ssh://|file://|[A-Za-z]:[\\/])")) return "Ce n'est pas une adresse de dépôt (https://github.com/...).";
            say("70|Je range tes tâches dans le dépôt...");
            string dir = Agenda.Dir, tmp = dir + "-clone"; int c;
            try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { }
            string o = Run(GitExe(), "clone \"" + url + "\" \"" + tmp + "\"", null, null, 300000, out c);
            if (c != 0) return "Je n'arrive pas à récupérer le dépôt : " + First(o);
            try
            {
                if (Directory.Exists(dir))
                {
                    foreach (var f in Directory.GetFiles(dir)) { string to = Path.Combine(tmp, "pc-" + Path.GetFileName(f)); File.Copy(f, to, true); }
                    Directory.Delete(dir, true);
                }
                Directory.Move(tmp, dir);
            }
            catch (Exception e) { return "Dossier occupé : " + e.Message; }
            if (G("config user.email", out c).Trim().Length == 0) { G("config user.name Pistache", out c); G("config user.email pistache@localhost", out c); }
            return null;
        }
        // the tasks that were on this PC before linking, merged into the repository's
        public static void MergeLocal()
        {
            var have = new HashSet<string>(); foreach (var i in Agenda.Items) have.Add(i.Key);
            string keep = Agenda.Dir;
            var tf = Path.Combine(keep, "pc-taches.md"); var af = Path.Combine(keep, "pc-agenda.md");
            if (!File.Exists(tf) && !File.Exists(af)) return;
            var mine = Agenda.Items;
            try
            {
                string tmp = Path.Combine(Path.GetTempPath(), "pistache-merge"); Directory.CreateDirectory(tmp);
                if (File.Exists(tf)) File.Copy(tf, Path.Combine(tmp, "taches.md"), true); else File.Delete(Path.Combine(tmp, "taches.md"));
                if (File.Exists(af)) File.Copy(af, Path.Combine(tmp, "agenda.md"), true); else File.Delete(Path.Combine(tmp, "agenda.md"));
                foreach (var f in Directory.GetFiles(keep, "pc-*")) File.Delete(f);
                var old = new List<AgItem>(mine);
                Agenda.Items = new List<AgItem>();
                LoadFrom(tmp);
                foreach (var it in Agenda.Items) if (!have.Contains(it.Key)) old.Add(it);
                Agenda.Items = old;
            }
            catch (Exception e) { Program.Log("merge: " + e.Message); Agenda.Items = mine; }
        }
        static void LoadFrom(string dir)
        {
            // same parser, other folder
            string a = Path.Combine(dir, "taches.md"), b = Path.Combine(dir, "agenda.md");
            var l = new List<AgItem>();
            foreach (var path in new[] { a, b })
            {
                if (!File.Exists(path)) continue;
                foreach (var line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    var m = Regex.Match(line.Trim(), @"^[-*] \[( |x|X)\] (.*?)(?:\s+⏰ (\d{4}-\d{2}-\d{2})(?: (\d{1,2}:\d{2}))?)?$");
                    if (m.Success)
                    {
                        var it = new AgItem { Text = m.Groups[2].Value.Trim(), Done = m.Groups[1].Value != " " };
                        if (m.Groups[3].Success) { it.HasDue = true; it.HasTime = m.Groups[4].Success; DateTime.TryParse(m.Groups[3].Value + " " + (it.HasTime ? m.Groups[4].Value : "00:00"), CultureInfo.InvariantCulture, DateTimeStyles.None, out it.Due); }
                        l.Add(it); continue;
                    }
                    m = Regex.Match(line.Trim(), @"^[-*] (~~)?(\d{4}-\d{2}-\d{2})(?: (\d{1,2}:\d{2}))? · (.*?)(~~)?$");
                    if (m.Success)
                    {
                        var it = new AgItem { Rdv = true, HasDue = true, HasTime = m.Groups[3].Success, Text = m.Groups[4].Value.Trim(), Done = m.Groups[1].Success };
                        DateTime.TryParse(m.Groups[2].Value + " " + (it.HasTime ? m.Groups[3].Value : "00:00"), CultureInfo.InvariantCulture, DateTimeStyles.None, out it.Due);
                        l.Add(it);
                    }
                }
            }
            Agenda.Items = l;
        }
        static string Api(string method, string url, string token, string body, out string err)
        {
            err = null;
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                var rq = (HttpWebRequest)WebRequest.Create(url);
                rq.Method = method; rq.UserAgent = "Pistache"; rq.Accept = "application/vnd.github+json"; rq.Headers["Authorization"] = "token " + token; rq.Timeout = 30000;
                if (body != null) { var bytes = Encoding.UTF8.GetBytes(body); rq.ContentType = "application/json"; rq.ContentLength = bytes.Length; using (var s = rq.GetRequestStream()) s.Write(bytes, 0, bytes.Length); }
                using (var rs = (HttpWebResponse)rq.GetResponse()) using (var r = new StreamReader(rs.GetResponseStream())) return r.ReadToEnd();
            }
            catch (WebException e) { var h = e.Response as HttpWebResponse; err = h != null ? ((int)h.StatusCode).ToString() : e.Message; return null; }
            catch (Exception e) { err = e.Message; return null; }
        }
        static string JsonField(string json, string k) { if (json == null) return null; var m = Regex.Match(json, "\"" + k + "\"\\s*:\\s*\"([^\"]*)\""); return m.Success ? m.Groups[1].Value : null; }
        static string Field(string o, string k) { foreach (var l in (o ?? "").Split('\n')) if (l.StartsWith(k + "=")) return l.Substring(k.Length + 1).Trim(); return null; }
        public static string WebUrl(string repo) { return (repo ?? "").Replace(".git", ""); }
    }

    // ------------------------------------------------------------------ clipboard history
    class Clip { public string Text, Img; public bool Pin; public DateTime At; }
    static class ClipStore
    {
        public static List<Clip> Items = new List<Clip>();
        public static bool Muted;
        static string Dir { get { return Path.Combine(Program.DataDir, "presse-papiers"); } }
        static string ListPath { get { return Path.Combine(Dir, "liste.txt"); } }
        [DllImport("user32.dll")] public static extern bool AddClipboardFormatListener(IntPtr h);
        public static void Load()
        {
            Items.Clear();
            try
            {
                if (!File.Exists(ListPath)) return;
                foreach (var line in File.ReadAllLines(ListPath))
                {
                    var p = line.Split('|'); if (p.Length < 4) continue;
                    var c = new Clip { Pin = p[0] == "P", At = new DateTime(long.Parse(p[1])) };
                    if (p[2] == "T") c.Text = Encoding.UTF8.GetString(Convert.FromBase64String(p[3])); else { c.Img = p[3]; if (!File.Exists(Path.Combine(Dir, c.Img))) continue; }
                    Items.Add(c);
                }
                Prune();
            }
            catch (Exception e) { Program.Log("clips load: " + e.Message); }
        }
        static void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                var sb = new StringBuilder();
                foreach (var c in Items) sb.Append(c.Pin ? "P" : "-").Append('|').Append(c.At.Ticks).Append('|').Append(c.Text != null ? "T|" + Convert.ToBase64String(Encoding.UTF8.GetBytes(c.Text)) : "I|" + c.Img).Append("\r\n");
                File.WriteAllText(ListPath, sb.ToString());
            }
            catch { }
        }
        // what was not pinned stays 2 days, 25 at most
        static void Prune()
        {
            int kept = 0;
            for (int i = 0; i < Items.Count; i++)
            {
                var c = Items[i]; if (c.Pin) continue;
                if (DateTime.Now - c.At > TimeSpan.FromDays(2) || ++kept > 25)
                {
                    if (c.Img != null) try { File.Delete(Path.Combine(Dir, c.Img)); } catch { }
                    Items.RemoveAt(i); i--;
                }
            }
        }
        static bool Zero(object o) { var ms = o as MemoryStream; if (ms == null || ms.Length < 4) return false; return BitConverter.ToInt32(ms.ToArray(), 0) == 0; }
        // something was copied somewhere (password managers mark theirs: never kept)
        public static void Capture()
        {
            if (Muted) return;
            try
            {
                var d = Clipboard.GetDataObject(); if (d == null) return;
                if (d.GetDataPresent("ExcludeClipboardContentFromMonitorProcessing") || d.GetDataPresent("Clipboard Viewer Ignore")) return;
                if (d.GetDataPresent("CanIncludeInClipboardHistory") && Zero(d.GetData("CanIncludeInClipboardHistory"))) return;
                if (Clipboard.ContainsText())
                {
                    string t = Clipboard.GetText(); if (t.Trim().Length == 0 || t.Length > 50000) return;
                    Add(new Clip { Text = t });
                }
                else if (Clipboard.ContainsImage())
                {
                    using (var im = Clipboard.GetImage())
                    {
                        if (im == null || im.Width > 8000 || im.Height > 8000) return;
                        Directory.CreateDirectory(Dir);
                        string name = DateTime.Now.Ticks + ".png"; im.Save(Path.Combine(Dir, name), ImageFormat.Png);
                        Add(new Clip { Img = name });
                    }
                }
            }
            catch (Exception e) { Program.Log("clip: " + e.Message); }
        }
        static void Add(Clip c)
        {
            c.At = DateTime.Now;
            if (c.Text != null) { var old = Items.Find(delegate (Clip o) { return o.Text == c.Text; }); if (old != null) { c.Pin = old.Pin; Items.Remove(old); } }
            Items.Insert(0, c); Prune(); Save();
        }
        public static Bitmap Image(Clip c) { try { using (var b = new Bitmap(Path.Combine(Dir, c.Img))) return new Bitmap(b); } catch { return null; } }
        public static void TogglePin(Clip c) { c.Pin = !c.Pin; Save(); }
        // back on the clipboard, then pasted where you were
        public static void Paste(Clip c)
        {
            Muted = true;
            try { if (c.Text != null) Clipboard.SetText(c.Text); else { var b = Image(c); if (b != null) { Clipboard.SetImage(b); b.Dispose(); } } } catch { }
            Items.Remove(c); c.At = DateTime.Now; Items.Insert(0, c); Save();
            FrogForm.Later(60, delegate { Muted = false; });
            KeyState.SendPaste();
        }
    }
    static class KeyState
    {
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
        // Ctrl+V once Alt / Shift / Win are released (else it would be Ctrl+Alt+V…)
        public static void SendPaste() { SendCtrl(0x56, null); }
        // Ctrl+<key> once Alt / Shift / Win are released, then (optionally) something to do
        public static void SendCtrl(byte vk, Action after)
        {
            int tries = 0;
            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 30 };
            t.Tick += delegate
            {
                bool held = (GetAsyncKeyState(0x12) & 0x8000) != 0 || (GetAsyncKeyState(0x10) & 0x8000) != 0 || (GetAsyncKeyState(0x5B) & 0x8000) != 0 || (GetAsyncKeyState(0x5C) & 0x8000) != 0;
                if (held && ++tries < 60) return;
                t.Stop(); t.Dispose();
                Native.keybd_event(0x11, 0, 0, UIntPtr.Zero); Native.keybd_event(vk, 0, 0, UIntPtr.Zero);
                Native.keybd_event(vk, 0, 2, UIntPtr.Zero); Native.keybd_event(0x11, 0, 2, UIntPtr.Zero);
                if (after != null) after();
            };
            t.Start();
        }
        public static bool Down(int vk) { return (GetAsyncKeyState(vk) & 0x8000) != 0; }
    }

    // the history next to the mouse: 1-9 or a click = pasted where you were, right click = pinned. Never takes the focus.
    class ClipForm : Form
    {
        static ClipForm current;
        FrogForm frog; List<Clip> items; int hover = -1, wu, hu; const int Z = 2, ROW = 12, TOP = 14;
        System.Windows.Forms.Timer t; bool wasDown = true; long born;
        public static void Toggle(FrogForm f)
        {
            if (current != null && !current.IsDisposed) { current.Close(); current = null; return; }
            current = new ClipForm(f); current.Open();
        }
        ClipForm(FrogForm f)
        {
            frog = f; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            items = ClipStore.Items.GetRange(0, Math.Min(9, ClipStore.Items.Count));
            wu = 196; hu = TOP + Math.Max(1, items.Count) * ROW + 14;
        }
        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_TOPMOST | Native.WS_EX_NOACTIVATE; return cp; } }
        protected override bool ShowWithoutActivation { get { return true; } }
        void Open()
        {
            var c = Cursor.Position; var wa = Screen.FromPoint(c).WorkingArea; int w = wu * Z, h = hu * Z;
            int x = c.X + 12, y = c.Y + 12;
            if (x + w > wa.Right - 4) x = c.X - w - 12; if (y + h > wa.Bottom - 4) y = wa.Bottom - h - 4;
            Bounds = new Rectangle(Math.Max(wa.Left + 4, x), Math.Max(wa.Top + 4, y), w, h);
            Show(); Draw(); born = Program.NowMs();
            for (int i = 0; i < 9; i++) { Hotkeys.RegisterHotKey(Handle, 0x5201 + i, 0x4000, (uint)(0x31 + i)); Hotkeys.RegisterHotKey(Handle, 0x5211 + i, 0x4000 | 0x0001 | 0x0004, (uint)(0x31 + i)); }
            Hotkeys.RegisterHotKey(Handle, 0x5220, 0x4000, 0x1B);
            t = new System.Windows.Forms.Timer { Interval = 30 }; t.Tick += delegate { Step(); }; t.Start();
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312)
            {
                int id = m.WParam.ToInt32();
                if (id == 0x5220) { Close(); return; }
                int i = id >= 0x5211 ? id - 0x5211 : id - 0x5201;
                if (i >= 0 && i < items.Count) Pick(items[i]);
                return;
            }
            base.WndProc(ref m);
        }
        void Pick(Clip c) { Close(); ClipStore.Paste(c); frog.CheerUp(); }
        void Step()
        {
            var p = PointToClient(Cursor.Position);
            int h = Bounds.Contains(Cursor.Position) ? (p.Y / Z - TOP) / ROW : -1;
            if (h >= items.Count || p.Y / Z < TOP) h = -1;
            if (h != hover) { hover = h; Draw(); }
            bool down = KeyState.Down(0x01) || KeyState.Down(0x02);
            if (down && !wasDown && !Bounds.Contains(Cursor.Position)) { Close(); return; }
            wasDown = down;
            if (Program.NowMs() - born > 30000 && !Bounds.Contains(Cursor.Position)) Close();
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (hover < 0) return;
            if (e.Button == MouseButtons.Right) { ClipStore.TogglePin(items[hover]); Draw(); return; }
            Pick(items[hover]);
        }
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (t != null) { t.Stop(); t.Dispose(); }
            for (int i = 0; i < 9; i++) { Hotkeys.UnregisterHotKey(Handle, 0x5201 + i); Hotkeys.UnregisterHotKey(Handle, 0x5211 + i); }
            Hotkeys.UnregisterHotKey(Handle, 0x5220);
            if (current == this) current = null;
            base.OnFormClosed(e);
        }
        void Draw()
        {
            using (var b = new Bitmap(wu * Z, hu * Z, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(b))
                {
                    var skin = frog.SkinOf(); var ink = Color.FromArgb(43, 35, 64);
                    using (var bo = new SolidBrush(Color.FromArgb(36, 26, 51))) PixDraw.Steps(g, bo, 0, 0, wu, hu, Z);
                    using (var bc = new SolidBrush(Color.FromArgb(247, 241, 220))) PixDraw.Steps(g, bc, Z, Z, wu - 2, hu - 2, Z);
                    using (var bh = new SolidBrush(Color.FromArgb(47, 107, 58))) g.FillRectangle(bh, 2 * Z, 2 * Z, (wu - 4) * Z, 9 * Z);
                    PixDraw.Text(g, "PRESSE-PAPIERS", 6 * Z, 3 * Z, Color.White, Z);
                    if (items.Count == 0) PixDraw.Text(g, "Rien de copié pour l'instant", 6 * Z, (TOP + 2) * Z, PixDraw.Dark(skin, 70), Z);
                    for (int i = 0; i < items.Count; i++)
                    {
                        var c = items[i]; int y = TOP + i * ROW;
                        if (i == hover) using (var hb = new SolidBrush(PixDraw.Mix(skin, Color.White, 0.75))) PixDraw.Steps(g, hb, 3 * Z, (y - 1) * Z, wu - 6, ROW, Z);
                        using (var nb = new SolidBrush(skin)) PixDraw.Steps(g, nb, 5 * Z, y * Z, 9, 10, Z);
                        PixDraw.Text(g, (i + 1).ToString(), 8 * Z, (y + 1) * Z, Color.White, Z);
                        int tx = 18;
                        if (c.Img != null)
                        {
                            var im = ClipStore.Image(c);
                            if (im != null) { g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.DrawImage(im, new Rectangle(tx * Z, (y + 1) * Z, 14 * Z, 8 * Z)); im.Dispose(); }
                            PixDraw.Text(g, "Image " + c.At.ToString("HH:mm"), (tx + 17) * Z, (y + 1) * Z, ink, Z);
                        }
                        else
                        {
                            string s = c.Text.Trim();
                            if (Regex.IsMatch(s, "^#[0-9a-fA-F]{6}$")) { using (var sb = new SolidBrush(ColorTranslator.FromHtml(s))) g.FillRectangle(sb, tx * Z, (y + 1) * Z, 8 * Z, 8 * Z); tx += 11; }
                            PixDraw.Text(g, PixDraw.Fit(s, wu - tx - 14), tx * Z, (y + 1) * Z, ink, Z);
                        }
                        if (c.Pin) PixDraw.Sprite(g, frog, "tool_star", (wu - 11) * Z, (y + 2) * Z, Z);
                    }
                    PixDraw.Text(g, "1-9 : coller   Clic droit : épingler", 6 * Z, (hu - 12) * Z, Color.FromArgb(150, 140, 120), Z);
                }
                Native.Present(this, b, Left, Top);
            }
        }
    }

    // ------------------------------------------------------------------ folders: the last ones opened and the ones opened most
    static class Folders
    {
        public class F { public string Path; public int Count, Files; public DateTime Seen; }
        public static List<KeyValuePair<string, DateTime>> RecentFiles = new List<KeyValuePair<string, DateTime>>();   // the last files opened (newest first)
        static Dictionary<string, F> all;
        static readonly object gate = new object();
        static string FilePath { get { return Path.Combine(Program.DataDir, "dossiers.txt"); } }
        static void LoadOnce()
        {
            if (all != null) return;
            all = new Dictionary<string, F>();
            try
            {
                if (File.Exists(FilePath))
                    foreach (var line in File.ReadAllLines(FilePath, Encoding.UTF8))
                    {
                        var p = line.Split(new[] { '|' }, 3); if (p.Length < 3) continue;
                        all[p[2].ToLowerInvariant()] = new F { Count = int.Parse(p[0]), Seen = new DateTime(long.Parse(p[1])), Path = p[2] };
                    }
            }
            catch { }
        }
        static void Save()
        {
            try { var sb = new StringBuilder(); foreach (var f in all.Values) sb.Append(f.Count).Append('|').Append(f.Seen.Ticks).Append('|').Append(f.Path).Append("\r\n"); File.WriteAllText(FilePath, sb.ToString(), Encoding.UTF8); } catch { }
        }
        // reads Windows' list of recent items (folders opened in the Explorer, and the folders of recent files)
        public static void ScanAsync()
        {
            var th = new Thread(delegate () { try { Scan(); } catch (Exception e) { Program.Log("folders: " + e.Message); } });
            th.IsBackground = true; th.SetApartmentState(ApartmentState.STA); th.Start();
        }
        static void Scan()
        {
            string rec = Environment.GetFolderPath(Environment.SpecialFolder.Recent);
            if (!Directory.Exists(rec)) return;
            var files = new DirectoryInfo(rec).GetFiles("*.lnk");
            Array.Sort(files, delegate (FileInfo a, FileInfo b) { return b.LastWriteTime.CompareTo(a.LastWriteTime); });
            var shellType = Type.GetTypeFromProgID("WScript.Shell"); if (shellType == null) return;
            object shell = Activator.CreateInstance(shellType);
            var found = new List<KeyValuePair<FileInfo, string>>();
            for (int i = 0; i < Math.Min(160, files.Length); i++)
            {
                string t = Resolve(shell, files[i].FullName);
                if (t != null) found.Add(new KeyValuePair<FileInfo, string>(files[i], t));
            }
            Marshal.ReleaseComObject(shell);
            lock (gate)
            {
                LoadOnce();
                foreach (var f in all.Values) f.Files = 0;
                var rf = new List<KeyValuePair<string, DateTime>>();
                foreach (var kv in found)
                {
                    string t = kv.Value; bool folder;
                    try { folder = Directory.Exists(t); if (!folder) { if (!File.Exists(t)) continue; if (rf.Count < 12) rf.Add(new KeyValuePair<string, DateTime>(t, kv.Key.LastWriteTime)); t = System.IO.Path.GetDirectoryName(t); } } catch { continue; }
                    if (string.IsNullOrEmpty(t) || t.Length <= 3) continue;
                    t = t.TrimEnd('\\'); string key = t.ToLowerInvariant();
                    F f; if (!all.TryGetValue(key, out f)) { f = new F { Path = t }; all[key] = f; }
                    if (folder) { if (kv.Key.LastWriteTime > f.Seen) { f.Count++; f.Seen = kv.Key.LastWriteTime; } }
                    else f.Files++;
                }
                RecentFiles = rf;
                Save();
            }
        }
        static string Resolve(object shell, string lnk)
        {
            try
            {
                object sc = shell.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
                string t = (string)sc.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, sc, null);
                Marshal.ReleaseComObject(sc);
                return string.IsNullOrEmpty(t) ? null : t;
            }
            catch { return null; }
        }
        public static void Opened(string path)
        {
            lock (gate) { LoadOnce(); F f; if (all.TryGetValue(path.ToLowerInvariant(), out f)) { f.Count++; f.Seen = DateTime.Now; Save(); } }
            try { Process.Start("explorer.exe", "\"" + path + "\""); } catch { }
        }
        // the 3 last opened, then the ones used most (8 in all)
        public static List<KeyValuePair<F, bool>> Top()
        {
            var r = new List<KeyValuePair<F, bool>>();
            lock (gate)
            {
                LoadOnce();
                var l = new List<F>();
                foreach (var f in all.Values) if (Directory.Exists(f.Path)) l.Add(f);
                var rec = l.FindAll(delegate (F f) { return f.Seen > DateTime.MinValue; });
                rec.Sort(delegate (F a, F b) { return b.Seen.CompareTo(a.Seen); });
                for (int i = 0; i < Math.Min(3, rec.Count); i++) r.Add(new KeyValuePair<F, bool>(rec[i], true));
                l.Sort(delegate (F a, F b) { return (b.Count * 3 + b.Files).CompareTo(a.Count * 3 + a.Files); });
                foreach (var f in l) { if (r.Count >= 8) break; if (!r.Exists(delegate (KeyValuePair<F, bool> k) { return k.Key == f; })) r.Add(new KeyValuePair<F, bool>(f, false)); }
            }
            return r;
        }
    }

    // ------------------------------------------------------------------ her side: reminders, startup, shortcuts
    partial class FrogForm
    {
        bool orgReady, askedAgenda; long nextRemindCheck, nextSync, orgStart, remindHop; RemindBubble remindBubble;
        AgendaForm agendaForm; AgendaSetupForm setupForm;
        void OrgTick(long now)
        {
            if (IsCompanion) return;
            if (!orgReady)
            {
                orgReady = true; orgStart = now;
                Agenda.Load(); ClipStore.Load(); Folders.ScanAsync(); NoteForm.Restore(this);
                try { ClipStore.AddClipboardFormatListener(Handle); } catch { }
                nextSync = now + 3000;
                // already linked to a repository (settings lost or older): keep it, never ask again
                if (S.AgendaMode != "git" && GitSync.On) { S.AgendaMode = "git"; S.AgendaRepo = AgendaSetupForm.Remote(); S.Save(); }
            }
            if (Agenda.Reload) { Agenda.Reload = false; Agenda.Load(); if (Agenda.Changed != null) Agenda.Changed(); }
            if (now > nextSync) { nextSync = now + 5 * 60000; GitSync.SyncAsync(null); if (now - orgStart > 60000) Folders.ScanAsync(); }
            // the question at first start (once she has her name and look)
            if (!askedAgenda && S.AgendaMode == "" && PetData.Created && now - orgStart > 4000) { askedAgenda = true; Later(1200, delegate { ShowAgendaSetup(false); }); }
            if (now > nextRemindCheck)
            {
                nextRemindCheck = now + 1000;
                var it = Agenda.Due(DateTime.Now);
                if (it != null) StartRemind(it);
                if (toolMode == null && remindBubble != null && !remindBubble.IsDisposed && now - toolSince > 30000) { toolMode = "remind"; toolSince = now; toolUntil = now + 2500; }
            }
            if (toolMode == "remind" && grounded && now - toolSince < 3200 && now - remindHop > 620) { remindHop = now; Hop(250); }
        }
        public void StartRemind(AgItem it)
        {
            long now = Program.NowMs();
            if (ToolBusy) toolForm.Close();
            toolMode = "remind"; toolSince = now; toolUntil = now + 5000; Wake(); lastActivity = now;
            if (bubble != null && !bubble.IsDisposed) bubble.Close();
            if (remindBubble != null && !remindBubble.IsDisposed) remindBubble.Close();
            remindBubble = new RemindBubble(this, it); remindBubble.Open();
        }
        // a new reminder from the keyboard (Alt+Shift+R)
        public void ShowReminder() { var m = Main; if (IsCompanion && m != null) { m.ShowReminder(); return; } Front(new AgendaForm(this, true)); }
        // in front of everything when it opens (she is in the background), then a normal window
        static void Front(Form f) { f.TopMost = true; f.Show(); f.WindowState = FormWindowState.Normal; f.Activate(); if (!(f is AgendaForm)) Later(400, delegate { if (!f.IsDisposed) f.TopMost = false; }); }
        public void ShowAgenda()
        {
            var m = Main; if (IsCompanion && m != null) { m.ShowAgenda(); return; }
            if (agendaForm == null || agendaForm.IsDisposed) agendaForm = new AgendaForm(this, false);
            Front(agendaForm);
        }
        public void ShowAgendaSetup(bool tuto)
        {
            var m = Main; if (IsCompanion && m != null) { m.ShowAgendaSetup(tuto); return; }
            if (setupForm == null || setupForm.IsDisposed) setupForm = new AgendaSetupForm(this, tuto);
            Front(setupForm);
        }
        public void ShowFolders(Point at)
        {
            RadialMenu.ToggleRing(this, at, scale, "folders");
            Folders.ScanAsync();
        }
        public void Say(string icon, string title, string sub) { ShowNote(icon, title, sub); }
    }

    // the reminder above her: what it is, when, and OK / +10 min
    class RemindBubble : NearFrogForm
    {
        AgItem it; bool right = true; const int Z = 2, TXU = 14; int wu, hu; string l1, l2; Rectangle okR, laterR;
        public RemindBubble(FrogForm f, AgItem item) : base(f)
        {
            it = item; life = 0;
            l1 = PixDraw.Fit(it.Text, 150);
            l2 = it.Rdv ? (it.HasTime ? "Rendez-vous à " + it.Due.ToString("HH:mm") : "Aujourd'hui") : "C'est l'heure !";
            wu = Math.Max(96, Math.Max(PixDraw.TextW(l1), PixDraw.TextW(l2)) + 26); hu = 40;
            W = wu * Z; H = (hu + 3) * Z;
            wu = Math.Max(wu, 100); W = wu * Z;
            okR = new Rectangle((wu - 74) * Z, 27 * Z, 24 * Z, 11 * Z); laterR = new Rectangle((wu - 47) * Z, 27 * Z, 42 * Z, 11 * Z);
            Cursor = Cursors.Hand;
        }
        // a little higher: her sign is up above her head
        protected override Point Place(int w, int h) { var p = TalkBubble.Above(frog, WorkArea(), w, h, TXU * Z, out right); return new Point(p.X, Math.Max(WorkArea().Top + 4, p.Y - 9 * frog.Scale)); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (okR.Contains(e.Location))
            {
                if (!it.Rdv && Agenda.Items.Contains(it)) { it.Done = true; Agenda.Save("Fait : " + it.Text); }
                frog.CheerUp(); Close();
            }
            else if (laterR.Contains(e.Location)) { var item = it; var f = frog; FrogForm.Later(10 * 60000, delegate { f.StartRemind(item); }); Close(); }
        }
        protected override void Draw(Graphics g, long now)
        {
            float a = Fade(now); g.SmoothingMode = SmoothingMode.None;
            var skin = frog.SkinOf(); var ink = Color.FromArgb(43, 35, 64);
            PixDraw.Bubble(g, 0, 0, wu, hu, Z, A(skin, a), A(Color.White, a), right ? TXU : wu - TXU, right ? -1 : 1);
            if (a > 0.5f) PixDraw.Sprite(g, frog, "tool_sign", 5 * Z, 5 * Z, Z);
            PixDraw.Text(g, l1, 20 * Z, 5 * Z, A(ink, a), Z);
            PixDraw.Text(g, l2, 20 * Z, 15 * Z, A(PixDraw.Dark(skin, 70), a), Z);
            var p = PointToClient(Cursor.Position);
            Pill(g, okR, "OK", true, okR.Contains(p), a);
            Pill(g, laterR, "+10 min", false, laterR.Contains(p), a);
        }
        void Pill(Graphics g, Rectangle r, string s, bool main, bool hot, float a)
        {
            var skin = frog.SkinOf();
            using (var b = new SolidBrush(A(main ? (hot ? PixDraw.Dark(skin, 85) : skin) : (hot ? Color.FromArgb(225, 216, 190) : Color.FromArgb(239, 231, 200)), a))) PixDraw.Steps(g, b, r.X, r.Y, r.Width / Z, r.Height / Z, Z);
            int tw = PixDraw.TextW(s) * Z;
            PixDraw.Text(g, s, r.X + (r.Width - tw) / 2, r.Y + Z, A(main ? Color.White : Color.FromArgb(79, 72, 54), a), Z);
        }
    }

    // ------------------------------------------------------------------ the pixel windows: my tasks (or the small "remind me")
    // reads a day and a time in what you type, in French: "Dentiste demain 15h", "dans 20 min", "lundi 9h", "le 14 à 10h30", "ce soir"
    static class NlDate
    {
        public class R
        {
            public string Title = ""; public bool HasDay, HasTime, Relative; public DateTime Day; public int Minutes;
            public List<int[]> Spans = new List<int[]>();       // the words she understood (start, length), to highlight them
            public bool Any { get { return HasDay || HasTime; } }
        }
        static readonly string[] Wd = { "dimanche", "lundi", "mardi", "mercredi", "jeudi", "vendredi", "samedi" };
        static readonly string[] Mo = { "janvier", "fevrier", "mars", "avril", "mai", "juin", "juillet", "aout", "septembre", "octobre", "novembre", "decembre" };
        // lower case, no accents, same length (so positions match the typed text)
        static string Plain(string s)
        {
            var c = s.ToLowerInvariant().ToCharArray();
            for (int i = 0; i < c.Length; i++)
            {
                switch (c[i])
                {
                    case 'à': case 'â': case 'ä': c[i] = 'a'; break;
                    case 'é': case 'è': case 'ê': case 'ë': c[i] = 'e'; break;
                    case 'î': case 'ï': c[i] = 'i'; break;
                    case 'ô': case 'ö': c[i] = 'o'; break;
                    case 'ù': case 'û': case 'ü': c[i] = 'u'; break;
                    case 'ç': c[i] = 'c'; break;
                    case '’': c[i] = '\''; break;
                }
            }
            return new string(c);
        }
        static Match Take(string s, bool[] used, string pattern, R r)
        {
            foreach (Match m in Regex.Matches(s, pattern))
            {
                bool free = true;
                for (int i = m.Index; i < m.Index + m.Length; i++) if (used[i]) { free = false; break; }
                if (!free) continue;
                for (int i = m.Index; i < m.Index + m.Length; i++) used[i] = true;
                r.Spans.Add(new[] { m.Index, m.Length });
                return m;
            }
            return null;
        }
        static int Num(string s) { return s == "1er" ? 1 : int.Parse(s); }
        static DateTime? SafeDate(int y, int m, int d) { if (m < 1 || m > 12 || d < 1 || d > DateTime.DaysInMonth(y, m)) return null; return new DateTime(y, m, d); }
        public static R Parse(string text, DateTime now)
        {
            var r = new R(); text = text ?? "";
            string s = Plain(text); bool[] used = new bool[s.Length];
            DateTime today = now.Date; DateTime? day = null; int time = -1, part = -1; Match m;
            m = Take(s, used, @"\bdans\s+(\d{1,3})\s*(h|heures?|min|minutes?|mn)(?:\s*(\d{1,2}))?\b", r);
            if (m != null)
            {
                int n = int.Parse(m.Groups[1].Value), extra = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0;
                var at = now.AddMinutes(m.Groups[2].Value.StartsWith("h") ? n * 60 + extra : n);
                r.Relative = true; r.HasDay = r.HasTime = true; r.Day = at.Date; r.Minutes = at.Hour * 60 + at.Minute;
            }
            else
            {
                m = Take(s, used, @"\b(?:pour\s+)?(apres[- ]demain|demain|aujourd'hui|auj)\b", r);
                if (m != null) { string w = m.Groups[1].Value; day = today.AddDays(w.StartsWith("apres") ? 2 : w == "demain" ? 1 : 0); }
                m = Take(s, used, @"\b(?:le\s+|ce\s+)?(lundi|mardi|mercredi|jeudi|vendredi|samedi|dimanche)(?:\s+prochain)?\b", r);
                if (m != null && day == null)
                {
                    int target = Array.IndexOf(Wd, m.Groups[1].Value), diff = (target - (int)today.DayOfWeek + 7) % 7;
                    day = today.AddDays(diff == 0 ? 7 : diff);
                }
                m = Take(s, used, @"\b(?:le\s+)?(\d{1,2}|1er)\s+(janvier|fevrier|mars|avril|mai|juin|juillet|aout|septembre|octobre|novembre|decembre)(?:\s+(\d{4}))?\b", r);
                if (m != null && day == null)
                {
                    int mo = Array.IndexOf(Mo, m.Groups[2].Value) + 1, y = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : today.Year;
                    var d = SafeDate(y, mo, Num(m.Groups[1].Value));
                    if (d != null && d.Value < today && !m.Groups[3].Success) d = SafeDate(y + 1, mo, Num(m.Groups[1].Value));
                    day = d;
                }
                m = Take(s, used, @"\b(?:le\s+)?(\d{1,2})/(\d{1,2})(?:/(\d{2,4}))?\b", r);
                if (m != null && day == null)
                {
                    int y = today.Year; if (m.Groups[3].Success) { y = int.Parse(m.Groups[3].Value); if (y < 100) y += 2000; }
                    var d = SafeDate(y, int.Parse(m.Groups[2].Value), int.Parse(m.Groups[1].Value));
                    if (d != null && d.Value < today && !m.Groups[3].Success) d = SafeDate(y + 1, d.Value.Month, d.Value.Day);
                    day = d;
                }
                m = Take(s, used, @"\ble\s+(\d{1,2}|1er)\b(?!\s*(?:h|:|/))", r);
                if (m != null && day == null)
                {
                    int dd = Num(m.Groups[1].Value);
                    var d = SafeDate(today.Year, today.Month, dd);
                    if (d == null || d.Value < today) { var nm = today.AddMonths(1); d = SafeDate(nm.Year, nm.Month, dd); }
                    day = d;
                }
                m = Take(s, used, @"\b(?:a\s+|vers\s+)?(\d{1,2})\s*(?:h|:)\s*(\d{2})?(?![\d:])", r);
                if (m != null)
                {
                    int h = int.Parse(m.Groups[1].Value), mi = m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : 0;
                    if (h < 24 && mi < 60) time = h * 60 + mi;
                }
                m = Take(s, used, @"\b(?:a\s+)?(midi|minuit)\b", r);
                if (m != null && time < 0) time = m.Groups[1].Value == "midi" ? 720 : 0;
                m = Take(s, used, @"\b(ce\s+|cet\s+|le\s+|du\s+|en\s+)?(soir|matin|apres[- ]midi|aprem)\b", r);
                if (m != null)
                {
                    string w = m.Groups[2].Value; part = w == "soir" ? 19 * 60 : w == "matin" ? 9 * 60 : 14 * 60;
                    if (day == null && m.Groups[1].Value.Trim().StartsWith("ce")) day = today;
                }
                if (time < 0 && part >= 0) time = part;
                if (time >= 0)
                {
                    r.HasTime = true; r.Minutes = time;
                    if (day == null) { day = today; if (today.AddMinutes(time) <= now) day = today.AddDays(1); }
                }
                if (day != null) { r.HasDay = true; r.Day = day.Value; }
            }
            var sb = new StringBuilder(); for (int i = 0; i < text.Length; i++) sb.Append(used[i] ? ' ' : text[i]);
            string t = Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
            t = Regex.Replace(t, @"(\s+(à|a|le|pour|de|du|vers|ce|cet|en|,))+$", "", RegexOptions.IgnoreCase);
            t = Regex.Replace(t, @"^((à|le|pour|ce|,)\s+)+", "", RegexOptions.IgnoreCase).Trim(' ', ',');
            r.Title = t;
            return r;
        }
    }

    // your tasks and appointments: one line where you type ("Dentiste demain 15h": she understands the day and the time),
    // the list sorted by day (late, today, tomorrow, later, no date), and a calendar only when you ask for it.
    // Small version (quick reminder): what + a few durations.
    class AgendaForm : PixelBase
    {
        const int W = 200, T = 9, HF = 120, HQ = 80;     // content width, tail width (bubble pixels, 1 = 3 screen pixels)
        bool quick; int H; bool tailLeft; int tailY = 20;
        Rectangle closeRect = new Rectangle(W - 14, 5, 9, 9);
        List<KeyValuePair<Rectangle, Action>> hits = new List<KeyValuePair<Rectangle, Action>>();
        string text = "", msg; int scroll, listH; long msgUntil; Point mouse = new Point(-1, -1);
        // what you chose by hand (it wins over what she read in the text)
        bool manDay, manTimeSet, rdvSet, rdvMan, showDone; DateTime mDay; int manTime = -1, chip = -1;
        // the calendar
        bool picker; DateTime pMonth, pDay; int pTime = -1;
        static readonly string[] QuickChips = { "15 min", "30 min", "1 h", "Ce soir", "Demain 9h" };
        System.Windows.Forms.Timer t; Action onChange;
        static readonly Color Key = Color.FromArgb(255, 0, 255);
        public AgendaForm(FrogForm f, bool small) : base(f, W + T, small ? HQ : HF, 2)
        {
            quick = small; H = small ? HQ : HF; Text = small ? "Pistache - Rappelle-moi" : "Pistache - Mes tâches";
            if (quick) chip = 0;
            // a speech bubble coming out of her: no frame, no taskbar button, the outside is see-through
            ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; BackColor = Key; TransparencyKey = Key;
            Location = PlaceAt();
            long lastBlink = 0;
            t = new System.Windows.Forms.Timer { Interval = 60 };
            t.Tick += delegate
            {
                var p = PlaceAt(); if (p != Location) { Location = p; Invalidate(); }
                if (Program.NowMs() / 500 != lastBlink) { lastBlink = Program.NowMs() / 500; Invalidate(); }
            };
            t.Start();
            onChange = delegate { if (!IsDisposed) BeginInvoke((Action)Invalidate); };
            Agenda.Changed += onChange;
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { t.Stop(); Agenda.Changed -= onChange; base.OnFormClosed(e); }
        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ClassStyle &= ~0x20000; cp.ExStyle |= 0x80; return cp; } }   // no square shadow, tool window
        // a click anywhere else closes it
        long shownAt = Program.NowMs();
        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); if (!IsDisposed && Program.NowMs() - shownAt > 600) BeginInvoke((Action)delegate { if (!IsDisposed && Form.ActiveForm != this) Close(); }); }
        // beside her, its tail at her mouth: on her left when there is room, else on her right
        Point PlaceAt()
        {
            var fr = frog.BodyRect(); var wa = Screen.FromPoint(new Point(fr.X + fr.Width / 2, fr.Y)).WorkingArea;
            int w = pw * S, h = ph * S, mouth = fr.Top + fr.Height * 55 / 100;
            tailLeft = fr.Left - w + 4 * S < wa.Left;
            int x = tailLeft ? fr.Right - 4 * S : fr.Left - w + 4 * S;
            int y = mouth - h + 14 * S;
            y = Math.Max(wa.Top + 4, Math.Min(wa.Bottom - h - 4, y));
            tailY = Math.Max(8, Math.Min(ph - 8, (mouth - y) / S));
            return new Point(Math.Max(wa.Left, Math.Min(wa.Right - w, x)), y);
        }
        void FitHeight(int need)
        {
            need = Math.Max(40, need);
            if (need == ph) return;
            ph = need; ClientSize = new Size(pw * S, ph * S); Location = PlaceAt(); Invalidate();
        }
        // the bubble: white, border in her colour, stepped corners, a tail toward her mouth
        void DrawBubble()
        {
            ox = 0; clip = Rectangle.Empty;
            int key = Rgb(0xFF00FF), skin = Rgb(SkinHex()), white = Rgb(0xFFFFFF);
            for (int i = 0; i < px.Length; i++) px[i] = key;
            int bx = tailLeft ? T : 0, bw = W;
            for (int y = 0; y < ph; y++) for (int x = 0; x < bw; x++)
            {
                int cut = y < 2 ? 2 - y : y > ph - 3 ? y - (ph - 3) : 0;          // stepped corners
                int dx = Math.Min(x, bw - 1 - x);
                if (dx < cut) continue;
                bool edge = dx == cut || y == 0 || y == ph - 1 || (cut > 0 && dx == cut);
                Set(bx + x, y, edge ? skin : white);
            }
            // the tail
            for (int i = 0; i < T; i++)
            {
                int half = (T - i) * 4 / T, xx = tailLeft ? T - 1 - i : bx + bw - 1 + i + 1;
                for (int yy = tailY - half; yy <= tailY + half; yy++) Set(xx, yy, yy == tailY - half || yy == tailY + half ? skin : white);
                if (half == 0) Set(xx, tailY, skin);
            }
            int ex = tailLeft ? T : bx + bw - 1;                                    // open the border where the tail starts
            for (int yy = tailY - 3; yy <= tailY + 3; yy++) Set(ex, yy, white);
            ox = bx;
        }
        // ------------------------------------------------------------ what will be added
        NlDate.R parsed;
        void Effective(out bool hasDay, out DateTime day, out bool hasTime, out int minutes, out bool rdv)
        {
            var now = DateTime.Now; parsed = NlDate.Parse(text, now);
            hasDay = parsed.HasDay; day = parsed.Day; hasTime = parsed.HasTime; minutes = parsed.Minutes;
            if (quick && !parsed.Any && chip >= 0)
            {
                var at = ChipAt(chip, now); hasDay = hasTime = true; day = at.Date; minutes = at.Hour * 60 + at.Minute;
            }
            if (manDay) { hasDay = true; day = mDay; }
            if (manTimeSet)
            {
                hasTime = manTime >= 0; minutes = Math.Max(0, manTime);
                if (hasTime && !hasDay) { hasDay = true; day = DateTime.Today; if (DateTime.Today.AddMinutes(minutes) <= now) day = day.AddDays(1); }
            }
            if (!hasDay) hasTime = false;
            rdv = !quick && (rdvSet ? rdvMan : hasTime && !parsed.Relative);
        }
        static DateTime ChipAt(int i, DateTime now)
        {
            now = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0);
            switch (i)
            {
                case 0: return now.AddMinutes(15);
                case 1: return now.AddMinutes(30);
                case 2: return now.AddHours(1);
                case 3: { var d = DateTime.Today.AddHours(18); return d <= now ? d.AddDays(1) : d; }
                default: return DateTime.Today.AddDays(1).AddHours(9);
            }
        }
        void Reset() { text = ""; manDay = manTimeSet = rdvSet = false; manTime = -1; chip = quick ? 0 : -1; picker = false; }
        void Add()
        {
            bool hasDay, hasTime, rdv; DateTime day; int minutes;
            Effective(out hasDay, out day, out hasTime, out minutes, out rdv);
            string s = parsed.Title.Length > 0 ? parsed.Title : text.Trim();
            if (s.Length == 0) { msg = "Écris d'abord quoi"; msgUntil = Program.NowMs() + 2000; return; }
            var it = new AgItem { Text = s, Rdv = rdv, HasDue = hasDay, HasTime = hasTime, Due = hasTime ? day.Date.AddMinutes(minutes) : day.Date };
            Agenda.Items.Add(it);
            Agenda.Save((it.Rdv ? "Rendez-vous : " : hasDay ? "Rappel : " : "Tâche : ") + s);
            frog.Say("tool_sign", "C'est noté !", hasDay ? "Je te le rappelle " + RemindText(it) : null);
            Reset();
            if (quick) Close();
        }
        static string RemindText(AgItem it)
        {
            var r = it.RemindAt;
            return (r.Date == DateTime.Today ? "à " : PixDraw.Day(r) + " à ") + r.ToString("H:mm");
        }
        // tests
        public void DemoType(string s) { text = s; Invalidate(); }
        public void DemoPicker() { if (text.Length == 0) text = "Dentiste demain 15h"; OpenPicker(); Invalidate(); }
        // ------------------------------------------------------------ keyboard
        protected override void OnKeyPress(KeyPressEventArgs e) { if (e.KeyChar >= ' ' && text.Length < 90) { text += e.KeyChar; Invalidate(); } }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == System.Windows.Forms.Keys.Back && text.Length > 0) { text = e.Control ? "" : text.Substring(0, text.Length - 1); if (text.Length == 0 && !quick) Reset(); Invalidate(); }
            else if (e.KeyCode == System.Windows.Forms.Keys.Enter) { if (picker) ClosePicker(true); else Add(); Invalidate(); }
            else if (e.KeyCode == System.Windows.Forms.Keys.Escape) { if (picker) { picker = false; Invalidate(); } else if (text.Length > 0 && !quick) { Reset(); Invalidate(); } else Close(); }
            else if (e.Control && e.KeyCode == System.Windows.Forms.Keys.V) { try { string c = Clipboard.GetText().Replace("\r", "").Split('\n')[0]; text = (text + c).Substring(0, Math.Min(90, (text + c).Length)); } catch { } Invalidate(); e.SuppressKeyPress = true; }
        }
        // ------------------------------------------------------------ drawing helpers
        const int INK = 0x2B2340, SOFT = 0x7E7660, PALE = 0xA39878, LINE = 0xC9BC8E, CREAM = 0xFFFDF4, CHIP = 0xEFE7C8, RED = 0xC0392B;
        void Hit(Rectangle r, Action a) { hits.Add(new KeyValuePair<Rectangle, Action>(r, a)); }
        int Btn(int x, int y, int w, string s, bool on, Action a)
        {
            int c = SkinHex(); if (w <= 0) w = TextWM(s) + 10;
            Box(x, y, w, 12, on ? c : CHIP, on ? Darker(c) : LINE, 2);
            PTextM(s, x + (w - TextWM(s)) / 2, y + 2, on ? 0xFFFFFF : 0x4F4836, 0);
            Hit(new Rectangle(x, y, w, 12), a);
            return x + w;
        }
        int SkinHex() { var c = frog.SkinOf(); return (c.R << 16) | (c.G << 8) | c.B; }
        int SkinLight() { int c = SkinHex(); return (((c >> 16 & 255) + 255 * 3) / 4 << 16) | (((c >> 8 & 255) + 255 * 3) / 4 << 8) | ((c & 255) + 255 * 3) / 4; }
        static int Darker(int c) { return ((c >> 16 & 255) * 6 / 10 << 16) | ((c >> 8 & 255) * 6 / 10 << 8) | ((c & 255) * 6 / 10); }
        void HLine(int y, int c) { for (int x = 6; x < W - 6; x++) Set(x, y, Rgb(c)); }
        void Dashed(int x, int y, int w, int h, int c)
        {
            for (int i = 0; i < w; i++) if (i / 3 % 2 == 0) { Set(x + i, y, Rgb(c)); Set(x + i, y + h - 1, Rgb(c)); }
            for (int i = 0; i < h; i++) if (i / 3 % 2 == 0) { Set(x, y + i, Rgb(c)); Set(x + w - 1, y + i, Rgb(c)); }
            for (int yy = y + 1; yy < y + h - 1; yy++) for (int xx = x + 1; xx < x + w - 1; xx++) Set(xx, yy, Rgb(CREAM));
        }
        static string Cap(string s) { return s.Length == 0 ? s : char.ToUpper(s[0]) + s.Substring(1); }
        static string DayLabel(DateTime d)
        {
            var today = DateTime.Today; string[] dn = { "dim.", "lun.", "mar.", "mer.", "jeu.", "ven.", "sam." };
            if (d.Date == today) return "Aujourd'hui";
            if (d.Date == today.AddDays(1)) return "Demain, " + dn[(int)d.DayOfWeek] + " " + d.Day;
            return Cap(PixDraw.Day(d));
        }
        static string HM(int m) { return (m / 60) + ":" + (m % 60).ToString("00"); }
        // the text field, with the words she understood highlighted
        void Field(int y)
        {
            Box(6, y, W - 24, 15, CREAM, text.Length > 0 ? Darker(SkinHex()) : SOFT, 2);
            int maxW = W - 38;
            string vis = text; while (vis.Length > 0 && TextWM(vis) > maxW) vis = vis.Substring(1);
            int off = text.Length - vis.Length;
            if (parsed != null)
                foreach (var sp in parsed.Spans)
                {
                    int a = Math.Max(sp[0], off) - off, b = Math.Min(sp[0] + sp[1], text.Length) - off;
                    if (b <= a) continue;
                    int x0 = 10 + TextWM(vis.Substring(0, a)) - 1, x1 = 10 + TextWM(vis.Substring(0, b));
                    for (int yy = y + 2; yy < y + 13; yy++) for (int xx = x0; xx < x1; xx++) Set(xx, yy, Rgb(SkinLight()));
                }
            if (text.Length == 0) PTextM(quick ? "Sortir le linge... dans 20 min" : "Ex : Dentiste demain 15h", 12, y + 3, 0xB5AC92, 0);
            int ex = PTextM(vis, 10, y + 3, INK, 0);
            if ((Program.NowMs() / 500) % 2 == 0) for (int yy = y + 2; yy < y + 12; yy++) Set(text.Length == 0 ? 9 : ex + 1, yy, Rgb(INK));
        }
        // ------------------------------------------------------------ paint
        protected override void OnPaint(PaintEventArgs e)
        {
            px = new int[pw * ph]; hits.Clear(); clip = Rectangle.Empty;
            bool hasDay, hasTime, rdv; DateTime day; int minutes;
            Effective(out hasDay, out day, out hasTime, out minutes, out rdv);
            DrawBubble();
            PText("X", closeRect.X + 2, closeRect.Y + 1, 0xB5AC92, 0);
            Hit(closeRect, delegate { if (picker) { picker = false; Invalidate(); } else Close(); });
            if (picker) { int need = PaintPicker(); Blit(e); FitHeight(need); return; }
            int y = 5;
            if (quick) { PText("RAPPELLE-MOI", 8, y + 1, 0x2F6B3A, 0); y += 12; }
            Field(y); y += 19;
            if (quick)
            {
                int cx = 8;
                for (int i = 0; i < QuickChips.Length; i++)
                {
                    int ci = i, w = TextWM(QuickChips[i]) + 10;
                    if (cx + w > W - 6) { cx = 8; y += 15; }
                    cx = Btn(cx, y, w, QuickChips[i], chip == i && !parsed.Any, delegate { chip = ci; text = parsed.Any ? parsed.Title : text; Invalidate(); }) + 3;
                }
                y += 17;
                string when = hasDay ? "Je te le rappelle " + (day.Date == DateTime.Today ? "à " : PixDraw.Day(day) + " à ") + HM(minutes) : "";
                PTextM(when, 8, y, SOFT, 0); y += 12;
                if (msg != null && Program.NowMs() < msgUntil) PTextM(msg, 8, y + 2, RED, 0);
                Btn(W - 50, y, 44, "OK", true, delegate { Add(); Invalidate(); });
                Blit(e); FitHeight(y + 17); return;
            }
            bool composing = text.Length > 0 || manDay || manTimeSet;
            if (composing)
            {   // what she understood
                Dashed(6, y, W - 12, 31, LINE);
                PTextM(parsed.Any || manDay || manTimeSet ? "Elle a compris :" : "Pas de date : va dans Sans date", 10, y + 3, SOFT, 0);
                int cx = 10, cy = y + 14;
                if (hasDay) cx = Btn(cx, cy, 0, DayLabel(day), true, delegate { OpenPicker(); }) + 3;
                if (hasTime) cx = Btn(cx, cy, 0, HM(minutes), true, delegate { OpenPicker(); }) + 3;
                bool r0 = rdv;
                y += 34;
                if (hasDay)
                {
                    var it = new AgItem { Rdv = rdv, HasDue = true, HasTime = hasTime, Due = hasTime ? day.Date.AddMinutes(minutes) : day.Date };
                    PTextM("Rappel : " + RemindText(it), 8, y, SOFT, 0); y += 11;
                }
                int bx = 6; var today = DateTime.Today;
                bx = Btn(bx, y, 0, "Aujourd'hui", hasDay && day.Date == today, delegate { manDay = true; mDay = DateTime.Today; Invalidate(); }) + 3;
                bx = Btn(bx, y, 0, "Demain", hasDay && day.Date == today.AddDays(1), delegate { manDay = true; mDay = DateTime.Today.AddDays(1); Invalidate(); }) + 3;
                Btn(bx, y, 0, "Autre...", false, delegate { OpenPicker(); });
                y += 15;
                Btn(6, y, 34, "Tâche", !r0, delegate { rdvSet = true; rdvMan = false; Invalidate(); });
                Btn(43, y, 28, "RDV", r0, delegate { rdvSet = true; rdvMan = true; Invalidate(); });
                if (msg != null && Program.NowMs() < msgUntil) { y += 15; PTextM(msg, 8, y + 2, RED, 0); }
                Btn(W - 66, y, 60, "Ajouter", true, delegate { Add(); Invalidate(); });
                PTextM("Entrée", W - 70 - TextWM("Entrée"), y + 2, PALE, 0);
                y += 15;
            }
            HLine(y, LINE);
            // the list, by day (scrolls)
            int top = y + 2, bottom = top + Math.Min(Math.Max(listH, 16), 150);
            clip = new Rectangle(4, top, W - 8, bottom - top);
            int ly = top + 2 - scroll;
            var now = DateTime.Now; var tdy = DateTime.Today;
            var open = Agenda.Items.FindAll(delegate (AgItem i) { return !i.Done && !(i.Rdv && i.HasDue && i.Due.Date < tdy); });
            open.Sort(delegate (AgItem a, AgItem b)
            {
                if (a.HasDue != b.HasDue) return a.HasDue ? -1 : 1;
                int c = a.Due.CompareTo(b.Due); return c != 0 ? c : string.Compare(a.Text, b.Text, StringComparison.CurrentCulture);
            });
            var late = open.FindAll(delegate (AgItem i) { return i.HasDue && !i.Rdv && (i.HasTime ? i.Due < now : i.Due.Date < tdy); });
            var rest = open.FindAll(delegate (AgItem i) { return !late.Contains(i); });
            if (open.Count == 0) { PTextM("Rien à faire, profite !", 10, ly + 4, PALE, 0); ly += 16; }
            ly = Section(ly, "EN RETARD", late, RED);
            ly = Section(ly, "AUJOURD'HUI", rest.FindAll(delegate (AgItem i) { return i.HasDue && i.Due.Date == tdy; }), 0x2F6B3A);
            ly = Section(ly, "DEMAIN", rest.FindAll(delegate (AgItem i) { return i.HasDue && i.Due.Date == tdy.AddDays(1); }), 0x2F6B3A);
            ly = Section(ly, "PLUS TARD", rest.FindAll(delegate (AgItem i) { return i.HasDue && i.Due.Date > tdy.AddDays(1); }), 0x2F6B3A);
            ly = Section(ly, "SANS DATE", rest.FindAll(delegate (AgItem i) { return !i.HasDue; }), 0x2F6B3A);
            var done = Agenda.Items.FindAll(delegate (AgItem i) { return i.Done; });
            if (done.Count > 0)
            {
                string ft = "FAIT (" + done.Count + ") " + (showDone ? "v" : ">");
                PText(ft, 8, ly + 2, PALE, 0);
                if (clip.Contains(8, ly + 4)) Hit(new Rectangle(6, ly, TextWM(ft) + 8, 11), delegate { showDone = !showDone; });
                ly += 13;
                if (showDone) { if (done.Count > 8) done = done.GetRange(done.Count - 8, 8); ly = Rows(ly, done); }
            }
            listH = ly + scroll - top; scroll = Math.Max(0, Math.Min(scroll, Math.Max(0, listH - (bottom - top))));
            clip = Rectangle.Empty;
            HLine(bottom + 1, LINE);
            string st = GitSync.On ? "GitHub : " + (Agenda.Status == "" ? "lié" : Agenda.Status) : "Sur ce PC seulement";
            PTextM(st, 8, bottom + 5, PALE, 0);
            string sy = "Synchro"; int sx = W - 8 - TextWM(sy); PTextM(sy, sx, bottom + 5, 0x7E7660, 0);
            Hit(new Rectangle(sx - 2, bottom + 3, TextWM(sy) + 4, 11), delegate { if (GitSync.On) GitSync.SyncAsync(null); else frog.ShowAgendaSetup(false); });
            Blit(e); FitHeight(bottom + 17);
        }
        int Section(int y, string title, List<AgItem> l, int color)
        {
            if (l.Count == 0) return y;
            PText(title, 8, y + 2, color, 0); y += 13;
            return Rows(y, l) + 2;
        }
        // the little label on the right of a line: its time, "RDV 14:30", "ven. 12", "hier"
        static string Pill(AgItem it, out bool red)
        {
            red = false; if (!it.HasDue) return "";
            var tdy = DateTime.Today; string hm = it.HasTime ? it.Due.ToString("H:mm") : "";
            string d;
            if (!it.Done && !it.Rdv && (it.HasTime ? it.Due < DateTime.Now : it.Due.Date < tdy))
            {
                red = true;
                d = it.Due.Date == tdy ? hm : it.Due.Date == tdy.AddDays(-1) ? "hier" : it.Due.Day + "/" + it.Due.Month;
            }
            else if (it.Due.Date == tdy || it.Due.Date == tdy.AddDays(1)) d = hm;
            else { string[] dn = { "dim.", "lun.", "mar.", "mer.", "jeu.", "ven.", "sam." }; d = dn[(int)it.Due.DayOfWeek] + " " + it.Due.Day + (it.Due.Month != tdy.Month ? "/" + it.Due.Month : ""); }
            if (it.Rdv) d = "RDV" + (d.Length > 0 ? " " + d : "");
            return d;
        }
        int Rows(int y, List<AgItem> l)
        {
            foreach (var it0 in l)
            {
                var it = it0;
                bool hover = mouse.Y >= y - 2 && mouse.Y < y + 11 && clip.Contains(mouse);
                Box(10, y, 9, 9, CREAM, SOFT, 1);
                if (it.Done) { for (int i = 0; i < 4; i++) { Set(12 + i / 2, y + 4 + i / 2, Rgb(0x4E9A3C)); Set(14 + i, y + 6 - i, Rgb(0x4E9A3C)); } }
                if (clip.Contains(10, y + 4)) Hit(new Rectangle(8, y - 1, 13, 11), delegate { it.Done = !it.Done; Agenda.Save((it.Done ? "Fait : " : "À refaire : ") + it.Text); if (it.Done) frog.CheerUp(); });
                bool red; string p = Pill(it, out red);
                int pw2 = p.Length > 0 ? TextWM(p) + 6 : 0, right = hover ? W - 20 : W - 9;
                PTextM(PixDraw.Fit(it.Text, right - 26 - pw2 - 4), 23, y, it.Done ? PALE : INK, 0);
                if (p.Length > 0)
                {
                    Box(right - pw2, y - 1, pw2, 11, it.Rdv && !it.Done ? SkinLight() : CREAM, red ? 0xE5A39A : LINE, 1);
                    PTextM(p, right - pw2 + 3, y, red ? RED : 0x4F4836, 0);
                }
                if (hover)
                {
                    PText("X", W - 15, y + 1, 0xB5AC92, 0);
                    if (clip.Contains(W - 15, y + 4)) Hit(new Rectangle(W - 17, y - 1, 10, 11), delegate { Agenda.Items.Remove(it); Agenda.Save("Supprimé : " + it.Text); });
                }
                y += 13;
            }
            return y;
        }
        // ------------------------------------------------------------ the calendar (Date... / Heure...)
        void OpenPicker()
        {
            bool hasDay, hasTime, rdv; DateTime day; int minutes;
            Effective(out hasDay, out day, out hasTime, out minutes, out rdv);
            pDay = hasDay ? day.Date : DateTime.Today; pMonth = new DateTime(pDay.Year, pDay.Month, 1);
            pTime = hasTime ? minutes : -1; picker = true;
        }
        void ClosePicker(bool ok)
        {
            if (ok) { manDay = true; mDay = pDay; manTimeSet = true; manTime = pTime; }
            picker = false;
        }
        int PaintPicker()
        {
            PText("QUAND ?", 8, 6, 0x2F6B3A, 0);
            int y = 17, c = SkinHex();
            Btn(8, y, 14, "<", false, delegate { pMonth = pMonth.AddMonths(-1); });
            string mt = PixDraw.MonthTitle(pMonth).ToUpperInvariant(); PText(mt, (W - TextWM(mt)) / 2, y + 3, INK, 0);
            Btn(W - 22, y, 14, ">", false, delegate { pMonth = pMonth.AddMonths(1); });
            y += 18;
            string[] heads = { "L", "M", "M", "J", "V", "S", "D" };
            int cw = (W - 20) / 7, x0 = 10;
            for (int i = 0; i < 7; i++) PTextM(heads[i], x0 + i * cw + (cw - TextWM(heads[i])) / 2, y, SOFT, 0);
            y += 12;
            int first = ((int)pMonth.DayOfWeek + 6) % 7, days = DateTime.DaysInMonth(pMonth.Year, pMonth.Month);
            var tdy = DateTime.Today;
            for (int d = 1; d <= days; d++)
            {
                int cell = first + d - 1, cx = x0 + cell % 7 * cw, cy = y + cell / 7 * 13;
                var date = new DateTime(pMonth.Year, pMonth.Month, d); bool sel = date == pDay, past = date < tdy;
                if (sel) Box(cx + 1, cy - 2, cw - 2, 12, c, Darker(c), 2);
                else if (date == tdy) Box(cx + 1, cy - 2, cw - 2, 12, CREAM, c, 2);
                string s = d.ToString();
                PTextM(s, cx + (cw - TextWM(s)) / 2, cy, sel ? 0xFFFFFF : past ? 0xC9BC8E : INK, 0);
                if (!past) { var dd = date; Hit(new Rectangle(cx, cy - 2, cw, 12), delegate { pDay = dd; }); }
            }
            y += 6 * 13 + 2;
            PText("HEURE", 8, y, SOFT, 0); y += 12;
            int[] times = { -1, 540, 720, 900, 1080, 1200 };
            int bx = 8;
            foreach (int tm0 in times)
            {
                int tm = tm0; string s = tm < 0 ? "Sans heure" : HM(tm);
                if (bx + TextWM(s) + 10 > W - 6) { bx = 8; y += 15; }
                bx = Btn(bx, y, 0, s, pTime == tm, delegate { pTime = tm; }) + 3;
            }
            y += 17;
            Btn(8, y, 14, "-", false, delegate { pTime = pTime < 0 ? 9 * 60 : (pTime + 1440 - 15) % 1440; });
            string ht = pTime < 0 ? "--:--" : HM(pTime); PText(ht, 28 + (34 - TextWM(ht)) / 2, y + 3, INK, 0);
            Btn(64, y, 14, "+", false, delegate { pTime = pTime < 0 ? 9 * 60 : (pTime + 15) % 1440; });
            PTextM("par 15 min", 84, y + 2, PALE, 0);
            y += 17;
            Btn(W - 92, y, 44, "Annuler", false, delegate { picker = false; });
            Btn(W - 44, y, 38, "OK", true, delegate { ClosePicker(true); });
            return y + 17;
        }
        Action HitAt(Point p) { for (int i = hits.Count - 1; i >= 0; i--) if (hits[i].Key.Contains(p)) return hits[i].Value; return null; }
        Point At(MouseEventArgs e) { return new Point(e.X / S - (tailLeft ? T : 0), e.Y / S); }
        protected override void OnMouseUp(MouseEventArgs e) { if (e.Button != MouseButtons.Left) return; var a = HitAt(At(e)); if (a != null) { a(); Invalidate(); } }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            var p = At(e);
            Cursor = HitAt(p) != null ? Cursors.Hand : Cursors.Default;
            if (p != mouse) { mouse = p; Invalidate(); }
        }
        protected override void OnMouseLeave(EventArgs e) { mouse = new Point(-1, -1); Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseWheel(MouseEventArgs e) { if (!picker) { scroll -= e.Delta / 120 * 13; Invalidate(); } base.OnMouseWheel(e); }
    }

    // ------------------------------------------------------------------ the first-start question, and the little GitHub tutorial
    class AgendaSetupForm : PixelBase
    {
        const int W = 236, H = 206;
        Rectangle closeRect = new Rectangle(W - 17, 6, 12, 12), minRect = new Rectangle(W - 31, 6, 12, 12);
        List<KeyValuePair<Rectangle, Action>> hits = new List<KeyValuePair<Rectangle, Action>>();
        string page = "ask", status = "", error = "", url = ""; bool busy;
        float shown; volatile int target;        // progress bar while she works (0..100)
        System.Windows.Forms.Timer t;
        public AgendaSetupForm(FrogForm f, bool tuto) : base(f, W, H)
        {
            Text = "Pistache - Tâches et agenda";
            if (GitSync.On) page = "linked"; else if (tuto) page = "tuto";
            t = new System.Windows.Forms.Timer { Interval = 120 };
            t.Tick += delegate
            {
                if (page != "work") { if (Program.NowMs() / 400 % 2 == 0) Invalidate(); return; }
                // eases toward the last milestone, then keeps creeping a little so it never looks frozen
                float goal = Math.Min(target >= 100 ? 100 : target + 12, 99);
                if (shown < target) shown += Math.Max(0.6f, (target - shown) * 0.25f); else if (shown < goal) shown += 0.08f;
                shown = Math.Min(shown, target >= 100 ? 100 : goal); Invalidate();
            };
            t.Start();
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { t.Stop(); if (frog.S.AgendaMode == "") { frog.S.AgendaMode = "off"; frog.S.Save(); } base.OnFormClosed(e); }
        void Hit(Rectangle r, Action a) { hits.Add(new KeyValuePair<Rectangle, Action>(r, a)); }
        void Btn(int x, int y, int w, string s, bool main, Action a)
        {
            var c = frog.SkinOf(); int skin = (c.R << 16) | (c.G << 8) | c.B, dark = ((c.R * 6 / 10) << 16) | ((c.G * 6 / 10) << 8) | (c.B * 6 / 10);
            Box(x, y, w, 14, main ? skin : 0xEFE7C8, main ? dark : 0xC9BC8E, 2);
            PTextM(s, x + (w - TextWM(s)) / 2, y + 3, main ? 0xFFFFFF : 0x4F4836, 0);
            Hit(new Rectangle(x, y, w, 14), a);
        }
        int Para(string s, int y, int color) { foreach (var l in PixDraw.Wrap(s, W - 20)) { PTextM(l, 10, y, color, 0); y += 11; } return y; }
        static void Open(string u) { try { Process.Start(u); } catch { } }
        void Run(Func<Action<string>, string> work)
        {
            if (busy) return;
            busy = true; error = ""; page = "work"; status = "Je regarde ce qu'il y a sur ton PC..."; shown = 0; target = 8;
            Action<string> say = delegate (string s)
            {
                int bar = s.IndexOf('|'), p;
                if (bar > 0 && int.TryParse(s.Substring(0, bar), out p)) { target = Math.Max(target, p); s = s.Substring(bar + 1); }
                status = s;
            };
            var th = new Thread(delegate ()
            {
                string r; try { r = work(say); } catch (Exception e) { r = e.Message; }
                if (r == null) { target = 100; status = "C'est fait !"; Thread.Sleep(700); }    // let the bar fill up
                try { BeginInvoke((Action)delegate { Done(r); }); } catch { }
            });
            th.IsBackground = true; th.Start();
        }
        void Done(string r)
        {
            busy = false;
            if (r == null)
            {
                Agenda.Load(); GitSync.MergeLocal(); Agenda.Save("Pistache : premier rangement");
                var s = frog.S; s.AgendaMode = "git"; s.AgendaRepo = Remote(); s.Save();
                page = "linked"; frog.CheerUp();
            }
            else if (r == "nogit") { page = "tuto"; error = "Git n'est pas encore installé sur ce PC."; }
            else { page = "fail"; error = r; }
            Invalidate();
        }
        string Repo() { if (frog.S.AgendaRepo == "" && GitSync.On) { frog.S.AgendaRepo = Remote(); frog.S.Save(); } return frog.S.AgendaRepo; }
        public static string Remote() { int c; string o = GitSync.Run(GitSync.GitExe() ?? "git", "remote get-url origin", Agenda.Dir, null, 10000, out c); return c == 0 ? o.Trim() : ""; }
        protected override void OnKeyPress(KeyPressEventArgs e) { if (page == "tuto" && e.KeyChar > ' ' && url.Length < 200) { url += e.KeyChar; Invalidate(); } }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (page != "tuto") { if (e.KeyCode == System.Windows.Forms.Keys.Escape) Close(); return; }
            if (e.KeyCode == System.Windows.Forms.Keys.Back && url.Length > 0) url = url.Substring(0, url.Length - 1);
            else if (e.Control && e.KeyCode == System.Windows.Forms.Keys.V) { try { url = Clipboard.GetText().Trim(); } catch { } e.SuppressKeyPress = true; }
            else if (e.KeyCode == System.Windows.Forms.Keys.Enter && url.Length > 0) LinkUrl();
            else if (e.KeyCode == System.Windows.Forms.Keys.Escape) Close();
            Invalidate();
        }
        void LinkUrl() { string u = url; Run(delegate (Action<string> say) { return GitSync.Link(u, say); }); }
        void Local() { var s = frog.S; s.AgendaMode = "local"; s.Save(); Agenda.Save(null); page = "local"; Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            px = new int[pw * ph]; hits.Clear();
            Header("TÂCHES ET AGENDA");
            HeaderButtons(closeRect, minRect);
            Hit(closeRect, delegate { Close(); }); Hit(minRect, delegate { WindowState = FormWindowState.Minimized; });
            int y = 30, ink = 0x2B2340, soft = 0x7E7660;
            switch (page)
            {
                case "ask":
                    y = Para("Je peux garder ta liste de tâches et ton agenda, et te rappeler les choses à l'heure avec mon panneau.", y, ink) + 5;
                    y = Para("Avec GitHub, tout est rangé dans un dépôt privé à toi, et je le retrouve sur tous tes PC. Je le crée moi-même si je peux.", y, soft) + 8;
                    Btn(20, y, W - 40, "Oui, avec GitHub (conseillé)", true, delegate { Run(GitSync.Setup); }); y += 18;
                    Btn(20, y, W - 40, "Oui, juste sur ce PC", false, delegate { Local(); }); y += 18;
                    Btn(20, y, W - 40, "Comment ça marche ?", false, delegate { page = "tuto"; Invalidate(); }); y += 18;
                    Btn(20, y, W - 40, "Pas maintenant", false, delegate { frog.S.AgendaMode = "off"; frog.S.Save(); Close(); });
                    break;
                case "work":
                    y = Para(status, y + 10, ink) + 8;
                    {   // pixel progress bar
                        var c = frog.SkinOf(); int skin = (c.R << 16) | (c.G << 8) | c.B;
                        Box(10, y, W - 20, 10, 0xFFFDF4, 0x7E7660, 2);
                        int fw = (int)((W - 26) * Math.Max(0, Math.Min(100, shown)) / 100);
                        for (int bx = 0; bx + 3 <= fw; bx += 4) Box(13 + bx, y + 3, 3, 4, skin, skin, 0);
                        string pc = (int)shown + " %"; PTextM(pc, W - 10 - TextWM(pc), y + 13, soft, 0);
                    }
                    y += 28;
                    Para("Si une page GitHub s'ouvre dans ton navigateur, connecte-toi et autorise Git : je continue tout seul après.", y, soft);
                    break;
                case "linked":
                    y = Para("C'est prêt ! Tes tâches et ton agenda sont rangés dans ton dépôt privé :", y, ink) + 4;
                    { string r = GitSync.WebUrl(Repo()).Replace("https://", ""); PTextM(PixDraw.Fit(r, W - 20), 10, y, 0x2F6B3A, 0); }
                    y += 16;
                    y = Para("Installe-moi sur un autre PC et choisis \"Avec GitHub\" avec le même compte : je retrouve tout.", y, soft) + 8;
                    Btn(20, y, W - 40, "Super !", true, delegate { Close(); }); y += 18;
                    Btn(20, y, (W - 46) / 2, "Voir sur GitHub", false, delegate { Open(GitSync.WebUrl(Repo())); });
                    Btn(26 + (W - 46) / 2, y, (W - 46) / 2, "Synchroniser", false, delegate { GitSync.SyncAsync(null); }); y += 18;
                    PTextM("Synchro : " + (Agenda.Status == "" ? "..." : Agenda.Status), 20, y + 4, soft, 0);
                    break;
                case "local":
                    y = Para("C'est noté : tes tâches restent sur ce PC.", y, ink) + 4;
                    y = Para("Tu pourras les mettre sur GitHub plus tard dans Réglages, onglet Outils.", y, soft) + 10;
                    Btn(20, y, W - 40, "Super !", true, delegate { Close(); });
                    break;
                case "fail":
                    y = Para("Oups, ça n'a pas marché :", y, ink) + 2;
                    y = Para(error, y, 0xC0392B) + 8;
                    Btn(20, y, W - 40, "Réessayer", true, delegate { Run(GitSync.Setup); }); y += 18;
                    Btn(20, y, W - 40, "Le faire moi-même (tuto)", false, delegate { page = "tuto"; Invalidate(); }); y += 18;
                    Btn(20, y, W - 40, "Juste sur ce PC", false, delegate { Local(); });
                    break;
                case "tuto":
                    if (error.Length > 0) { y = Para(error, y - 2, 0xC0392B) + 2; }
                    PText("1", 10, y, 0x2F6B3A, 0); y = ParaAt("Crée un compte gratuit sur GitHub.", 20, y, ink);
                    Btn(W - 76, y - 12, 66, "github.com", false, delegate { Open("https://github.com/signup"); }); y += 6;
                    PText("2", 10, y, 0x2F6B3A, 0); y = ParaAt("Installe Git pour Windows (garde les choix proposés).", 20, y, ink);
                    Btn(W - 76, y - 1, 66, "Télécharger", false, delegate { Open("https://git-scm.com/download/win"); }); y += 17;
                    PText("3", 10, y, 0x2F6B3A, 0); y = ParaAt("Clique \"Créer mon dépôt\" : GitHub te demande de te connecter, puis je crée un dépôt privé et j'y range tout.", 20, y, ink) + 4;
                    Btn(20, y, W - 40, "Créer mon dépôt", true, delegate { Run(GitSync.Setup); }); y += 20;
                    y = Para("Ou crée-le toi-même (privé conseillé), puis colle son adresse ici :", y, soft) + 1;
                    Btn(10, y, 70, "Nouveau dépôt", false, delegate { Open("https://github.com/new?name=" + GitSync.RepoName + "&visibility=private&description=T%C3%A2ches%20et%20agenda%20de%20Pistache"); });
                    Box(84, y, W - 136, 14, 0xFFFDF4, 0x7E7660, 2);
                    PTextM(url.Length == 0 ? "https://github.com/..." : TailFit(url, W - 144), 88, y + 3, url.Length == 0 ? 0xB5AC92 : ink, 0);
                    Btn(W - 48, y, 38, "Lier", url.Length > 0, delegate { if (url.Length > 0) LinkUrl(); }); y += 20;
                    Btn(20, ph - 20, (W - 46) / 2, "Retour", false, delegate { page = GitSync.On ? "linked" : "ask"; error = ""; Invalidate(); });
                    Btn(26 + (W - 46) / 2, ph - 20, (W - 46) / 2, "Juste sur ce PC", false, delegate { Local(); });
                    break;
            }
            Blit(e);
        }
        int ParaAt(string s, int x, int y, int color) { foreach (var l in PixDraw.Wrap(s, W - x - 82)) { PTextM(l, x, y, color, 0); y += 11; } return y; }
        static string TailFit(string s, int w) { while (s.Length > 0 && TextWM(s) > w) s = s.Substring(1); return s; }
        Action HitAt(Point p) { for (int i = hits.Count - 1; i >= 0; i--) if (hits[i].Key.Contains(p)) return hits[i].Value; return null; }
        protected override void OnMouseDown(MouseEventArgs e) { var pt = new Point(e.X / S, e.Y / S); if (e.Button == MouseButtons.Left && pt.Y < 22 && HitAt(pt) == null) DragWindow(); }
        protected override void OnMouseUp(MouseEventArgs e) { if (e.Button != MouseButtons.Left) return; var a = HitAt(new Point(e.X / S, e.Y / S)); if (a != null) { a(); Invalidate(); } }
        protected override void OnMouseMove(MouseEventArgs e) { Cursor = HitAt(new Point(e.X / S, e.Y / S)) != null ? Cursors.Hand : Cursors.Default; }
    }
}
