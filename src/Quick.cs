// Her quick little tools: recent files, special characters, ready-made texts, the hourglass timer, the sticky note,
// and the two settings windows (which tools are in the ring, the ready-made texts).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Media;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Pistache
{
    // ------------------------------------------------------------------ pasting a text where you are typing
    static class Typer
    {
        // through the clipboard (works everywhere), then the clipboard gets back what it had; nothing goes in her history
        public static void Paste(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            string old = null;
            try { if (Clipboard.ContainsText()) old = Clipboard.GetText(); } catch { }
            ClipStore.Muted = true;
            try { Clipboard.SetText(text); } catch { }
            KeyState.SendPaste();
            FrogForm.Later(900, delegate
            {
                try { if (old != null) Clipboard.SetText(old); } catch { }
                FrogForm.Later(120, delegate { ClipStore.Muted = false; });
            });
        }
    }

    // ------------------------------------------------------------------ the last downloads and the last files opened
    static class RecentFiles
    {
        public class Item { public string Path; public DateTime At; public bool Download; }
        static readonly string[] Skip = { ".tmp", ".crdownload", ".part", ".partial", ".ini", ".lnk" };
        public static string Downloads()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Folders"))
                {
                    var v = k == null ? null : k.GetValue("{374DE290-123F-4565-9164-39C4925E467B}") as string;
                    if (!string.IsNullOrEmpty(v) && Directory.Exists(v)) return v;
                }
            }
            catch { }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        }
        // 4 newest downloads, then the newest files opened (8 in all)
        public static List<Item> Top()
        {
            var l = new List<Item>(); var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var d = new DirectoryInfo(Downloads());
                if (d.Exists)
                {
                    var fs = new List<FileInfo>();
                    foreach (var f in d.GetFiles())
                    {
                        if ((f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;
                        if (Array.IndexOf(Skip, f.Extension.ToLowerInvariant()) >= 0) continue;
                        fs.Add(f);
                    }
                    fs.Sort(delegate (FileInfo a, FileInfo b) { return Newest(b).CompareTo(Newest(a)); });
                    for (int i = 0; i < Math.Min(4, fs.Count); i++) { l.Add(new Item { Path = fs[i].FullName, At = Newest(fs[i]), Download = true }); seen.Add(fs[i].FullName); }
                }
            }
            catch { }
            foreach (var kv in Folders.RecentFiles)
            {
                if (l.Count >= 8) break;
                if (seen.Contains(kv.Key)) continue;
                try { if (!File.Exists(kv.Key)) continue; } catch { continue; }
                l.Add(new Item { Path = kv.Key, At = kv.Value }); seen.Add(kv.Key);
            }
            return l;
        }
        static DateTime Newest(FileInfo f) { return f.CreationTime > f.LastWriteTime ? f.CreationTime : f.LastWriteTime; }
        public static string Icon(string path)
        {
            string e = Path.GetExtension(path).ToLowerInvariant();
            if (e == ".png" || e == ".jpg" || e == ".jpeg" || e == ".gif" || e == ".webp" || e == ".bmp" || e == ".svg" || e == ".heic") return "tool_fimg";
            if (e == ".pdf") return "tool_fpdf";
            return "tool_file";
        }
        // the Explorer opens on its folder, with the file selected
        public static void Reveal(string path) { try { Process.Start("explorer.exe", "/select,\"" + path + "\""); } catch { } }
    }

    // ------------------------------------------------------------------ ready-made texts (address, mails, signature…), only on this PC
    static class Snippets
    {
        public class Snip { public string Icon = "sn_mail", Title = "", Text = ""; public int Color = 0xFFFFFF; }
        public static readonly string[] Icons = { "sn_home", "sn_mail", "sn_phone", "sn_pen", "sn_case", "sn_heart", "sn_globe", "sn_id", "sn_pin", "sn_user", "sn_chat", "sn_star" };
        public static readonly int[] Colors = { 0xFFFFFF, 0xFFE8A3, 0xD8F0C0, 0xCFE3F7, 0xF7D3D0, 0xE6DDF7 };
        static List<Snip> items;
        public static List<Snip> Items { get { if (items == null) Load(); return items; } }
        static string FilePath { get { return Path.Combine(Program.DataDir, "textes.txt"); } }
        static string Esc(string s) { return (s ?? "").Replace("\\", "\\\\").Replace("\r", "").Replace("\n", "\\n").Replace("|", "\\p"); }
        static string Unesc(string s)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\\' && i + 1 < s.Length) { char c = s[++i]; sb.Append(c == 'n' ? '\n' : c == 'p' ? '|' : c); }
                else sb.Append(s[i]);
            }
            return sb.ToString();
        }
        static void Load()
        {
            items = new List<Snip>();
            try
            {
                if (!File.Exists(FilePath)) return;
                foreach (var line in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    var p = line.Split('|'); if (p.Length < 4) continue;
                    int col; if (!int.TryParse(p[1], System.Globalization.NumberStyles.HexNumber, null, out col)) col = 0xFFFFFF;
                    items.Add(new Snip { Icon = p[0], Color = col, Title = Unesc(p[2]), Text = Unesc(p[3]) });
                }
            }
            catch { }
        }
        public static void Save()
        {
            try
            {
                var sb = new StringBuilder();
                foreach (var s in Items) sb.Append(s.Icon).Append('|').Append(s.Color.ToString("X6")).Append('|').Append(Esc(s.Title)).Append('|').Append(Esc(s.Text)).Append("\r\n");
                File.WriteAllText(FilePath, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }
    }

    // ------------------------------------------------------------------ the hourglass next to her head
    class TimerForm : NearFrogForm
    {
        static TimerForm current;
        long start, total, pausedAt, endShown; bool paused, done; int minutes;
        const int Z = 3, GW = 11, GH = 15;          // the glass, in pixels of Z screen pixels
        public static bool Running { get { return current != null && !current.IsDisposed && !current.done; } }
        // the post-it moves aside when the hourglass stands on her left
        public static int LeftWidth(Rectangle fr) { var c = current; return c != null && !c.IsDisposed && c.Visible && c.Left < fr.Left ? c.Width + 4 : 0; }
        public static void Start(FrogForm f, int min)
        {
            Stop();
            current = new TimerForm(f, min); current.Open();
            f.Say("tool_timer", "C'est parti !", min + " min");
        }
        public static void Stop() { if (current != null && !current.IsDisposed) current.Close(); current = null; }
        TimerForm(FrogForm f, int min) : base(f)
        {
            minutes = min; total = min * 60000L; start = Program.NowMs(); life = 0;
            W = 64; H = GH * Z + 22;
            Cursor = Cursors.Hand;
        }
        long Left0(long now) { long el = (paused ? pausedAt : now) - start; return Math.Max(0, total - el); }
        protected override Point Place(int w, int h)
        {
            var fr = frog.BodyRect(); var wa = WorkArea();
            int x = fr.Right + 2, y = fr.Top - h / 2;
            if (x + w > wa.Right - 4) x = fr.Left - w - 2;
            return new Point(Math.Max(wa.Left + 2, Math.Min(wa.Right - w - 2, x)), Math.Max(wa.Top + 2, Math.Min(wa.Bottom - h - 2, y)));
        }
        protected override bool Alive(long now)
        {
            if (!done && Left0(now) <= 0) Finish(now);
            return !done || now - endShown < 4500;
        }
        void Finish(long now)
        {
            done = true; endShown = now;
            try { SystemSounds.Asterisk.Play(); } catch { }
            frog.CheerUp(); FrogForm.Later(650, delegate { frog.CheerUp(); }); FrogForm.Later(1300, delegate { frog.CheerUp(); });
            frog.Say("tool_timer", "C'est l'heure !", minutes + " min écoulées");
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (done) { Close(); return; }
            if (e.Button == MouseButtons.Right) { Close(); return; }
            long now = Program.NowMs();
            if (paused) { start += now - pausedAt; paused = false; } else { paused = true; pausedAt = now; }
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { if (current == this) current = null; base.OnFormClosed(e); }
        protected override void Draw(Graphics g, long now)
        {
            g.SmoothingMode = SmoothingMode.None;
            long left = Left0(now); double k = total > 0 ? left / (double)total : 0;     // sand left on top
            bool blink = done && (now / 250) % 2 == 0;
            int ox = (W - GW * Z) / 2;
            Color wood = Color.FromArgb(139, 90, 43), woodD = Color.FromArgb(96, 60, 28), glass = Color.FromArgb(200, 225, 240, 250),
                  edge = Color.FromArgb(60, 70, 90), sand = blink ? Color.FromArgb(255, 240, 160) : Color.FromArgb(233, 185, 73);
            Action<int, int, int, int, Color> R = delegate (int x, int y, int w, int h, Color c) { using (var b = new SolidBrush(c)) g.FillRectangle(b, ox + x * Z, y * Z, w * Z, h * Z); };
            // caps
            R(0, 0, GW, 2, wood); R(0, 1, GW, 1, woodD); R(0, GH - 2, GW, 2, wood); R(0, GH - 1, GW, 1, woodD);
            // the glass: half widths per row (top bulb, neck, bottom bulb)
            int[] half = { 4, 4, 4, 3, 2, 1, 1, 2, 3, 4, 4 };
            int top = 2, mid = half.Length / 2;
            for (int i = 0; i < half.Length; i++)
            {
                int hw = half[i], cx = GW / 2;
                R(cx - hw, top + i, hw * 2 + 1, 1, glass);
                R(cx - hw - 1, top + i, 1, 1, edge); R(cx + hw + 1, top + i, 1, 1, edge);
            }
            // sand on top: the lower rows of the top bulb, as much as is left
            int topRows = mid, filledTop = (int)Math.Ceiling(topRows * k);
            for (int i = mid - filledTop; i < mid; i++) { int hw = half[i] - (i == mid - filledTop && k < 0.99 ? 1 : 0); R(GW / 2 - hw, top + i, hw * 2 + 1, 1, sand); }
            // sand at the bottom: a growing pile
            int botRows = half.Length - mid - 1, filledBot = (int)Math.Round(botRows * (1 - k));
            for (int j = 0; j < filledBot; j++) { int i = half.Length - 1 - j; int hw = half[i] - (j == filledBot - 1 ? 1 : 0); R(GW / 2 - hw, top + i, hw * 2 + 1, 1, sand); }
            // the falling thread
            if (!done && !paused && k > 0) for (int i = mid; i < half.Length - filledBot; i++) if (((now / 120) + i) % 2 == 0) R(GW / 2, top + i, 1, 1, sand);
            // the time left, in a little label
            string ts = done ? "fini !" : (left / 60000) + ":" + (left / 1000 % 60).ToString("00") + (paused ? " ||" : "");
            int tw = PixDraw.TextW(ts) * 2 + 8, tx = (W - tw) / 2, ty = GH * Z + 3;
            var skin = frog.SkinOf();
            using (var b = new SolidBrush(Color.FromArgb(255, 253, 244))) g.FillRectangle(b, tx, ty, tw, 18);
            using (var b = new SolidBrush(skin)) { g.FillRectangle(b, tx, ty, tw, 2); g.FillRectangle(b, tx, ty + 16, tw, 2); g.FillRectangle(b, tx, ty, 2, 18); g.FillRectangle(b, tx + tw - 2, ty, 2, 18); }
            PixDraw.Text(g, ts, tx + 4, ty + 2, Color.FromArgb(43, 35, 64), 2);
        }
    }

    // ------------------------------------------------------------------ the sticky note next to her (always visible, click to write)
    class NoteForm : PixelBase
    {
        static NoteForm current;
        const int NW = 84, NH = 66;
        string text = ""; bool editing; System.Windows.Forms.Timer t;
        static string FilePath { get { return Path.Combine(Program.DataDir, "pense-bete.txt"); } }
        public static string Saved() { try { return File.Exists(FilePath) ? File.ReadAllText(FilePath, Encoding.UTF8) : ""; } catch { return ""; } }
        // from the tools: shows it (and lets you write), or puts the cursor in it when it is already there
        public static void Toggle(FrogForm f)
        {
            if (current != null && !current.IsDisposed) { current.Edit(); return; }
            current = new NoteForm(f); current.Show(); current.Edit();
        }
        public static void Restore(FrogForm f)
        {
            if (Saved().Trim().Length == 0 || (current != null && !current.IsDisposed)) return;
            current = new NoteForm(f); current.Show();
        }
        NoteForm(FrogForm f) : base(f, NW, NH, 2)
        {
            Text = "Pistache - Pense-bête"; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            text = Saved();
            t = new System.Windows.Forms.Timer { Interval = 120 };
            t.Tick += delegate { var p = Place(); if (p != Location) Location = p; if (editing) Invalidate(); };
            t.Start();
            Location = Place();
        }
        void Edit() { editing = true; Location = Place(); Show(); Activate(); Invalidate(); }
        protected override void OnDeactivate(EventArgs e) { editing = false; Invalidate(); base.OnDeactivate(e); }
        protected override void OnFormClosed(FormClosedEventArgs e) { t.Stop(); if (current == this) current = null; base.OnFormClosed(e); }
        Point Place()
        {
            var fr = frog.BodyRect(); var wa = Screen.FromPoint(new Point(fr.X + fr.Width / 2, fr.Y)).WorkingArea;
            int w = Width, h = Height, x = fr.Left - w - 6 - TimerForm.LeftWidth(fr), y = fr.Bottom - h;
            if (x < wa.Left + 4) x = fr.Right + 6;
            return new Point(Math.Max(wa.Left + 2, Math.Min(wa.Right - w - 2, x)), Math.Max(wa.Top + 2, Math.Min(wa.Bottom - h - 2, y)));
        }
        void Save() { try { File.WriteAllText(FilePath, text, Encoding.UTF8); } catch { } }
        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            if (!editing) return;
            if (e.KeyChar == '\r') text += "\n";
            else if (e.KeyChar >= ' ' && text.Length < 300) text += e.KeyChar;
            else return;
            Save(); Invalidate();
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == System.Windows.Forms.Keys.Back && text.Length > 0) { text = text.Substring(0, text.Length - 1); Save(); Invalidate(); }
            else if (e.KeyCode == System.Windows.Forms.Keys.Escape) { editing = false; frog.Focus(); Invalidate(); }
            else if (e.Control && e.KeyCode == System.Windows.Forms.Keys.V) { try { text = (text + Clipboard.GetText().Replace("\r", "")); if (text.Length > 300) text = text.Substring(0, 300); } catch { } Save(); Invalidate(); e.SuppressKeyPress = true; }
        }
        Rectangle xRect = new Rectangle(NW - 11, 3, 8, 8);
        protected override void OnMouseUp(MouseEventArgs e)
        {
            var p = new Point(e.X / S, e.Y / S);
            if (xRect.Contains(p)) { text = ""; Save(); Close(); return; }
            Edit();
        }
        protected override void OnMouseMove(MouseEventArgs e) { Cursor = xRect.Contains(new Point(e.X / S, e.Y / S)) ? Cursors.Hand : Cursors.IBeam; }
        protected override void OnPaint(PaintEventArgs e)
        {
            px = new int[pw * ph];
            int paper = 0xFFE873, dark = 0xE8C83A, line = 0x8A7A3A;
            for (int y = 0; y < ph; y++) for (int x = 0; x < pw; x++)
            {
                bool fold = x + y > pw + ph - 12;                // folded corner, bottom right
                int c = fold ? (x + y == pw + ph - 11 ? line : x + y < pw + ph - 6 ? dark : 0xF7F1DC) : paper;
                Set(x, y, Rgb(c));
            }
            for (int x = 0; x < pw; x++) { Set(x, 0, Rgb(line)); }
            for (int y = 0; y < ph - 11; y++) { Set(0, y, Rgb(line)); Set(pw - 1, y, Rgb(line)); }
            for (int x = 0; x < pw - 11; x++) Set(x, ph - 1, Rgb(line));
            for (int x = 1; x < pw - 1; x++) for (int y = 1; y < 4; y++) Set(x, y, Rgb(dark));     // the sticky band
            PText("X", xRect.X + 2, xRect.Y + 1, 0xB09A3A, 0);
            int ty = 8; string all = text;
            if (all.Length == 0 && !editing) PTextM("Écris ici...", 4, ty, 0xB8A24A, 0);
            int ex = 4, ey = ty;
            foreach (var para in all.Split('\n'))
            {
                var lines = PixDraw.Wrap(para, pw - 8); if (lines.Count == 0) lines.Add("");
                foreach (var l in lines) { if (ty < ph - 10) { ex = PTextM(l, 4, ty, 0x4A3F1A, 0); ey = ty; } ty += 10; }
            }
            if (editing && (Program.NowMs() / 500) % 2 == 0) for (int yy = ey - 1; yy < ey + 8; yy++) Set(Math.Min(pw - 3, ex + 1), yy, Rgb(0x4A3F1A));
            Blit(e);
        }
    }

    // ------------------------------------------------------------------ Settings › which tools are in the ring, in which order
    class ToolsRingForm : PixelBase
    {
        static ToolsRingForm current;
        const int W = 236, H = 236;
        Rectangle closeRect = new Rectangle(W - 17, 6, 12, 12), minRect = new Rectangle(W - 31, 6, 12, 12);
        List<KeyValuePair<Rectangle, Action>> hits = new List<KeyValuePair<Rectangle, Action>>();
        public static void Open(FrogForm f)
        {
            if (current == null || current.IsDisposed) current = new ToolsRingForm(f);
            PixelBase.Front(current);
        }
        ToolsRingForm(FrogForm f) : base(f, W, H) { Text = "Pistache - Mon cercle d'outils"; }
        void Hit(Rectangle r, Action a) { hits.Add(new KeyValuePair<Rectangle, Action>(r, a)); }
        void Store(List<string> on) { frog.S.RingTools = string.Join(",", on.ToArray()); frog.S.Save(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            px = new int[pw * ph]; hits.Clear();
            Header("MON CERCLE D'OUTILS");
            HeaderButtons(closeRect, minRect);
            Hit(closeRect, delegate { Close(); }); Hit(minRect, delegate { WindowState = FormWindowState.Minimized; });
            var on = new List<string>(RadialMenu.RingIds(frog.S));
            var rows = new List<string>(on);
            foreach (var d in RadialMenu.ToolDefs) if (!rows.Contains(d[0])) rows.Add(d[0]);
            PTextM("Coche, puis range avec < >", 6, 25, 0x7E7660, 0);
            int y = 36; var c = frog.SkinOf(); int skin = (c.R << 16) | (c.G << 8) | c.B;
            foreach (var id0 in rows)
            {
                string id = id0; var d = RadialMenu.Def(id); bool en = on.Contains(id);
                Box(6, y, 15, 9, en ? skin : 0xE6DEBE, en ? 0x2F6B3A : 0xC9BC8E, 2);
                for (int yy = y + 2; yy < y + 7; yy++) for (int xx = 0; xx < 5; xx++) Set(en ? 14 + xx : 8 + xx, yy, Rgb(0xFFFFFF));
                Hit(new Rectangle(4, y - 1, 110, 11), delegate { var l = new List<string>(RadialMenu.RingIds(frog.S)); if (l.Contains(id)) { if (l.Count > 1) l.Remove(id); } else l.Add(id); Store(l); });
                PTextM(d[2], 26, y + 1, en ? 0x2B2340 : 0xA39878, 0);
                if (en)
                {
                    int i = on.IndexOf(id);
                    if (i > 0) { PText("<", 125, y + 1, 0x7E7660, 0); Hit(new Rectangle(122, y - 1, 9, 11), delegate { var l = new List<string>(RadialMenu.RingIds(frog.S)); int j = l.IndexOf(id); if (j > 0) { l.RemoveAt(j); l.Insert(j - 1, id); Store(l); } }); }
                    if (i < on.Count - 1) { PText(">", 134, y + 1, 0x7E7660, 0); Hit(new Rectangle(132, y - 1, 9, 11), delegate { var l = new List<string>(RadialMenu.RingIds(frog.S)); int j = l.IndexOf(id); if (j >= 0 && j < l.Count - 1) { l.RemoveAt(j); l.Insert(j + 1, id); Store(l); } }); }
                }
                y += 12;
            }
            // live preview: the ring around the mouse
            int cx = 186, cy = 118, n = on.Count; double rr = n <= 1 ? 0 : Math.Min(40, Math.Max(22, 7.5 / Math.Sin(Math.PI / n)));
            for (int a = 0; a < 360; a += 3) { double t = a * Math.PI / 180; Set(cx + (int)(Math.Cos(t) * rr), cy + (int)(Math.Sin(t) * rr), Rgb(0xE6DEBE)); }
            PTextM("souris", cx - TextWM("souris") / 2, cy - 3, 0xA39878, 0);
            for (int i = 0; i < n; i++)
            {
                double t = -Math.PI / 2 + 2 * Math.PI * i / n; int bx = cx + (int)(Math.Cos(t) * rr), by = cy + (int)(Math.Sin(t) * rr);
                for (int yy = -7; yy <= 7; yy++) for (int xx = -7; xx <= 7; xx++) { double dd = Math.Sqrt(xx * xx + yy * yy); if (dd <= 7.4) Set(bx + xx, by + yy, Rgb(dd > 6.4 ? 0xC9BC8E : 0xFFFFFF)); }
                string ic = RadialMenu.Def(on[i])[1]; var sz = SpriteSize(ic);
                if (sz.Width <= 12 && sz.Height <= 12) Sprite(ic, bx - sz.Width / 2, by - sz.Height / 2);
                else PTextM(RadialMenu.Def(on[i])[2].Substring(0, 1), bx - 2, by - 3, 0x2F6B3A, 0);
            }
            PTextM(n + " outils", cx - TextWM(n + " outils") / 2, 172, 0x7E7660, 0);
            Box(150, ph - 18, 72, 13, 0xEFE7C8, 0xC9BC8E, 2); PTextM("Réinitialiser", 150 + (72 - TextWM("Réinitialiser")) / 2, ph - 15, 0x4F4836, 0);
            Hit(new Rectangle(150, ph - 18, 72, 13), delegate { frog.S.RingTools = ""; frog.S.Save(); });
            Blit(e);
        }
        Action HitAt(Point p) { for (int i = hits.Count - 1; i >= 0; i--) if (hits[i].Key.Contains(p)) return hits[i].Value; return null; }
        protected override void OnMouseDown(MouseEventArgs e) { var pt = new Point(e.X / S, e.Y / S); if (e.Button == MouseButtons.Left && pt.Y < 22 && HitAt(pt) == null) DragWindow(); }
        protected override void OnMouseUp(MouseEventArgs e) { if (e.Button != MouseButtons.Left) return; var a = HitAt(new Point(e.X / S, e.Y / S)); if (a != null) { a(); Invalidate(); } }
        protected override void OnMouseMove(MouseEventArgs e) { Cursor = HitAt(new Point(e.X / S, e.Y / S)) != null ? Cursors.Hand : Cursors.Default; }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == System.Windows.Forms.Keys.Escape) Close(); }
    }

    // ------------------------------------------------------------------ Settings › ready-made texts: title, text, icon, colour
    class SnippetsForm : PixelBase
    {
        static SnippetsForm current;
        const int W = 250, H = 236;
        Rectangle closeRect = new Rectangle(W - 17, 6, 12, 12), minRect = new Rectangle(W - 31, 6, 12, 12);
        List<KeyValuePair<Rectangle, Action>> hits = new List<KeyValuePair<Rectangle, Action>>();
        int sel = -1, field = 0;           // the text being edited; 0 = title, 1 = text
        public static void Open(FrogForm f)
        {
            if (current == null || current.IsDisposed) current = new SnippetsForm(f);
            PixelBase.Front(current);
        }
        SnippetsForm(FrogForm f) : base(f, W, H)
        {
            Text = "Pistache - Textes tout prêts";
            if (Snippets.Items.Count > 0) sel = 0;
            var t = new System.Windows.Forms.Timer { Interval = 500 }; t.Tick += delegate { Invalidate(); }; t.Start();
            FormClosed += delegate { t.Stop(); Snippets.Save(); };
        }
        Snippets.Snip Cur { get { return sel >= 0 && sel < Snippets.Items.Count ? Snippets.Items[sel] : null; } }
        void Hit(Rectangle r, Action a) { hits.Add(new KeyValuePair<Rectangle, Action>(r, a)); }
        void Btn(int x, int y, int w, string s, bool main, Action a)
        {
            var c = frog.SkinOf(); int skin = (c.R << 16) | (c.G << 8) | c.B, dark = ((c.R * 6 / 10) << 16) | ((c.G * 6 / 10) << 8) | (c.B * 6 / 10);
            Box(x, y, w, 13, main ? skin : 0xEFE7C8, main ? dark : 0xC9BC8E, 2);
            PTextM(s, x + (w - TextWM(s)) / 2, y + 3, main ? 0xFFFFFF : 0x4F4836, 0);
            Hit(new Rectangle(x, y, w, 13), a);
        }
        void New()
        {
            Snippets.Items.Add(new Snippets.Snip { Title = "Nouveau", Icon = Snippets.Icons[Snippets.Items.Count % Snippets.Icons.Length] });
            sel = Snippets.Items.Count - 1; field = 0; Cur.Title = ""; Snippets.Save();
        }
        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            var s = Cur; if (s == null) return;
            if (field == 0) { if (e.KeyChar >= ' ' && s.Title.Length < 24) s.Title += e.KeyChar; else if (e.KeyChar == '\r') field = 1; }
            else { if (e.KeyChar == '\r') s.Text += "\n"; else if (e.KeyChar >= ' ' && s.Text.Length < 600) s.Text += e.KeyChar; }
            Invalidate();
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            var s = Cur;
            if (e.KeyCode == System.Windows.Forms.Keys.Escape) { Close(); return; }
            if (s == null) return;
            if (e.KeyCode == System.Windows.Forms.Keys.Back)
            {
                if (field == 0 && s.Title.Length > 0) s.Title = s.Title.Substring(0, s.Title.Length - 1);
                if (field == 1 && s.Text.Length > 0) s.Text = s.Text.Substring(0, s.Text.Length - 1);
            }
            else if (e.KeyCode == System.Windows.Forms.Keys.Tab) { field = 1 - field; e.SuppressKeyPress = true; }
            else if (e.Control && e.KeyCode == System.Windows.Forms.Keys.V)
            {
                try { string c = Clipboard.GetText().Replace("\r", ""); if (field == 0) s.Title = (s.Title + c.Split('\n')[0]); else s.Text += c; } catch { }
                if (s.Title.Length > 24) s.Title = s.Title.Substring(0, 24); if (s.Text.Length > 600) s.Text = s.Text.Substring(0, 600);
                e.SuppressKeyPress = true;
            }
            Invalidate();
        }
        protected override bool ProcessDialogKey(System.Windows.Forms.Keys k) { if (k == System.Windows.Forms.Keys.Tab) { field = 1 - field; Invalidate(); return true; } return base.ProcessDialogKey(k); }
        protected override void OnPaint(PaintEventArgs e)
        {
            px = new int[pw * ph]; hits.Clear();
            Header("TEXTES TOUT PRÊTS");
            HeaderButtons(closeRect, minRect);
            Hit(closeRect, delegate { Close(); }); Hit(minRect, delegate { WindowState = FormWindowState.Minimized; });
            int ink = 0x2B2340, soft = 0x7E7660;
            // the list on the left
            int y = 27;
            for (int i = 0; i < Snippets.Items.Count && y < ph - 34; i++)
            {
                int ii = i; var s = Snippets.Items[i];
                if (i == sel) Box(4, y - 2, 82, 13, 0xE8F5D6, 0x95D150, 2);
                var sz = SpriteSize(s.Icon); Sprite(s.Icon, 7 + (11 - sz.Width) / 2, y + (9 - sz.Height) / 2);
                PTextM(PixDraw.Fit(s.Title.Length > 0 ? s.Title : "(sans titre)", 64), 20, y, s.Title.Length > 0 ? ink : 0xA39878, 0);
                Hit(new Rectangle(4, y - 2, 82, 13), delegate { sel = ii; field = 0; });
                y += 14;
            }
            if (Snippets.Items.Count == 0) { PTextM("Aucun texte.", 8, y, soft, 0); PTextM("Ex : ton adresse,", 8, y + 12, 0xA39878, 0); PTextM("tes mails, signature", 8, y + 22, 0xA39878, 0); }
            Btn(4, ph - 18, 82, "+ Nouveau", Snippets.Items.Count == 0, delegate { New(); });
            for (int yy = 26; yy < ph - 4; yy++) Set(90, yy, Rgb(0xE6DEBE));
            // the editor on the right
            var cur = Cur; int x0 = 96, fw = W - x0 - 6;
            if (cur == null) { PTextM("Crée un texte avec", x0, 40, soft, 0); PTextM("+ Nouveau", x0, 52, soft, 0); Blit(e); return; }
            bool caret = (Program.NowMs() / 500) % 2 == 0;
            PTextM("Titre (sous la pastille)", x0, 27, soft, 0);
            Box(x0, 37, fw, 14, 0xFFFDF4, field == 0 ? 0x2F6B3A : soft, 2);
            int ex = PTextM(PixDraw.Fit(cur.Title, fw - 8), x0 + 4, 40, ink, 0);
            if (field == 0 && caret) for (int yy = 39; yy < 49; yy++) Set(ex + 1, yy, Rgb(ink));
            Hit(new Rectangle(x0, 37, fw, 14), delegate { field = 0; });
            PTextM("Texte collé", x0, 55, soft, 0);
            int th = 62; Box(x0, 65, fw, th, 0xFFFDF4, field == 1 ? 0x2F6B3A : soft, 2);
            int ty = 68, lx = x0 + 4, ly = ty;
            foreach (var para in cur.Text.Split('\n'))
            {
                var lines = PixDraw.Wrap(para, fw - 8); if (lines.Count == 0) lines.Add("");
                foreach (var l in lines) { if (ty < 65 + th - 9) { lx = PTextM(l, x0 + 4, ty, ink, 0); ly = ty; } ty += 10; }
            }
            if (field == 1 && caret) for (int yy = ly - 1; yy < ly + 8; yy++) Set(lx + 1, yy, Rgb(ink));
            Hit(new Rectangle(x0, 65, fw, th), delegate { field = 1; });
            PTextM("Icône", x0, 131, soft, 0);
            int ix = x0, iy = 141;
            foreach (var ic0 in Snippets.Icons)
            {
                string ic = ic0; bool on = cur.Icon == ic;
                Box(ix, iy, 16, 15, on ? 0xE8F5D6 : 0xFFFDF4, on ? 0x2F6B3A : 0xC9BC8E, 2);
                var sz = SpriteSize(ic); Sprite(ic, ix + (16 - sz.Width) / 2, iy + (15 - sz.Height) / 2);
                Hit(new Rectangle(ix, iy, 16, 15), delegate { cur.Icon = ic; Snippets.Save(); });
                ix += 18; if (ix + 16 > W - 4) { ix = x0; iy += 17; }
            }
            iy += 19;
            PTextM("Couleur", x0, iy, soft, 0); iy += 10;
            ix = x0;
            foreach (int col0 in Snippets.Colors)
            {
                int col = col0; bool on = cur.Color == col;
                Box(ix, iy, 14, 12, col, on ? 0x2F6B3A : 0xC9BC8E, 3);
                if (on) for (int k = 0; k < 4; k++) { Set(ix + 4 + k / 2, iy + 6 + k / 2, Rgb(0x2F6B3A)); Set(ix + 6 + k, iy + 8 - k, Rgb(0x2F6B3A)); }
                Hit(new Rectangle(ix, iy, 14, 12), delegate { cur.Color = col; Snippets.Save(); });
                ix += 17;
            }
            Btn(x0, ph - 18, 56, "Supprimer", false, delegate { Snippets.Items.RemoveAt(sel); sel = Math.Min(sel, Snippets.Items.Count - 1); Snippets.Save(); });
            Btn(W - 72, ph - 18, 66, "Enregistrer", true, delegate { Snippets.Save(); frog.Say("tool_snip", "C'est noté !", "Dans mon cercle : " + Hotkeys.Show(frog.S.HotSnip)); });
            Blit(e);
        }
        Action HitAt(Point p) { for (int i = hits.Count - 1; i >= 0; i--) if (hits[i].Key.Contains(p)) return hits[i].Value; return null; }
        protected override void OnMouseDown(MouseEventArgs e) { var pt = new Point(e.X / S, e.Y / S); if (e.Button == MouseButtons.Left && pt.Y < 22 && HitAt(pt) == null) DragWindow(); }
        protected override void OnMouseUp(MouseEventArgs e) { if (e.Button != MouseButtons.Left) return; var a = HitAt(new Point(e.X / S, e.Y / S)); if (a != null) { a(); Invalidate(); } }
        protected override void OnMouseMove(MouseEventArgs e) { Cursor = HitAt(new Point(e.X / S, e.Y / S)) != null ? Cursors.Hand : Cursors.Default; }
    }
}
