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

    // ------------------------------------------------------------------ what a folder / a file looks like in the rings (board 8, C)
    // A folder takes the colour of what it holds (photos: the first picture sticks out of it; music: violet; videos: red;
    // documents: blue; code: grey; downloads: green; a mix: the usual yellow). Pictures among the recent files show a thumbnail.
    // Worked out in the background, once per folder, then kept.
    static class ContentLook
    {
        public class Look { public int Color = 0xF7C948; public Bitmap Thumb; public bool Ready; }
        static readonly Dictionary<string, Look> cache = new Dictionary<string, Look>(StringComparer.OrdinalIgnoreCase);
        static readonly string[] Img = { ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".heic" }, Mus = { ".mp3", ".wav", ".flac", ".ogg", ".m4a", ".aac", ".wma" },
            Vid = { ".mp4", ".mkv", ".avi", ".mov", ".webm", ".wmv" }, Doc = { ".pdf", ".doc", ".docx", ".odt", ".txt", ".rtf", ".xls", ".xlsx", ".ods", ".ppt", ".pptx", ".csv", ".md" },
            Code = { ".cs", ".js", ".ts", ".py", ".html", ".css", ".json", ".java", ".cpp", ".c", ".h", ".go", ".rs", ".php", ".sh", ".ps1", ".xml", ".yml" };
        static bool In(string[] l, string e) { return Array.IndexOf(l, e) >= 0; }
        public static bool IsImage(string path) { return In(Img, Path.GetExtension(path).ToLowerInvariant()) && !path.EndsWith(".heic", StringComparison.OrdinalIgnoreCase); }
        // a tiny pixelated copy of a picture (w x h), or null
        public static Bitmap Thumb(string file, int w, int h)
        {
            try
            {
                using (var fsr = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var im = Image.FromStream(fsr, false, false))
                {
                    var b = new Bitmap(w, h);
                    using (var g = Graphics.FromImage(b))
                    {   // crop to fill, then shrink: each pixel the average of its square
                        float k = Math.Max((float)w / im.Width, (float)h / im.Height); float sw = w / k, sh = h / k;
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
                        g.DrawImage(im, new Rectangle(0, 0, w, h), new RectangleF((im.Width - sw) / 2, (im.Height - sh) / 2, sw, sh), GraphicsUnit.Pixel);
                    }
                    return b;
                }
            }
            catch { return null; }
        }
        public static Look Folder(string path, Action ready)
        {
            Look l;
            lock (cache) { if (cache.TryGetValue(path, out l)) return l; l = new Look(); cache[path] = l; }
            var look = l;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string name = Path.GetFileName(path.TrimEnd('\\')).ToLowerInvariant();
                    int img = 0, mus = 0, vid = 0, doc = 0, code = 0, n = 0; string firstImg = null;
                    foreach (var f in Directory.EnumerateFiles(path))
                    {
                        string e = Path.GetExtension(f).ToLowerInvariant(); n++;
                        if (In(Img, e)) { img++; if (firstImg == null && IsImage(f)) firstImg = f; } else if (In(Mus, e)) mus++; else if (In(Vid, e)) vid++; else if (In(Doc, e)) doc++; else if (In(Code, e)) code++;
                        if (n >= 80) break;
                    }
                    if (name == "downloads" || name == "téléchargements" || path.TrimEnd('\\').Equals(RecentFiles.Downloads().TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) look.Color = 0x8ED15A;
                    else if (n > 0 && img * 10 >= n * 6) { look.Color = 0xF7C948; if (firstImg != null) look.Thumb = Thumb(firstImg, 14, 10); }
                    else if (n > 0 && mus * 10 >= n * 6) look.Color = 0xB38CE0;
                    else if (n > 0 && vid * 10 >= n * 6) look.Color = 0xE0574A;
                    else if (n > 0 && code * 10 >= n * 5) look.Color = 0x9A97A8;
                    else if (n > 0 && doc * 10 >= n * 6) look.Color = 0x6EC1F0;
                }
                catch { }
                look.Ready = true;
                if (ready != null) ready();
            });
            return l;
        }
        // a file of the recent files: a colour by type (the fold and the lines), or a thumbnail for a picture
        public static int FileColor(string path)
        {
            string e = Path.GetExtension(path).ToLowerInvariant();
            if (e == ".pdf") return 0xE0402E; if (e == ".doc" || e == ".docx" || e == ".odt" || e == ".rtf") return 0x3F7FD8; if (e == ".xls" || e == ".xlsx" || e == ".ods" || e == ".csv") return 0x3FA357;
            if (e == ".ppt" || e == ".pptx" || e == ".odp") return 0xE07A2E; if (In(Mus, e)) return 0xB38CE0; if (In(Vid, e)) return 0xE0574A; if (e == ".zip" || e == ".rar" || e == ".7z") return 0xC9952B;
            if (In(Code, e)) return 0x6D6C7E; return 0x8A8798;
        }
        public static Look File(string path, Action ready)
        {
            Look l;
            lock (cache) { if (cache.TryGetValue("file:" + path, out l)) return l; l = new Look { Color = FileColor(path) }; cache["file:" + path] = l; }
            if (!IsImage(path)) { l.Ready = true; return l; }
            var look = l;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate { look.Thumb = Thumb(path, 14, 11); look.Ready = true; if (ready != null) ready(); });
            return l;
        }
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
        const int Z = 3, GW = 11, GH = 15, TOP = 46;  // the glass, in pixels of Z screen pixels; above it: the cross (when asked) and the time
        // an object (board 8): it falls next to her and bounces, sits on the taskbar; you can take it and throw it.
        // Click: pause. Right click: a cross in a circle for a second above it; click the cross to throw it away.
        double x, y, vx, vy; long lastStep, confirmUntil; bool held, moved; Point grabOff, downAt; Queue<KeyValuePair<long, Point>> trail = new Queue<KeyValuePair<long, Point>>();
        public static bool Running { get { return current != null && !current.IsDisposed && !current.done; } }
        // the post-it moves aside when the hourglass stands on her left
        public static int LeftWidth(Rectangle fr) { return 0; }   // it lies on the floor now, out of the post-it's way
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
            W = 64; H = TOP + GH * Z;
            Cursor = Cursors.Hand;
            // thrown from above her head toward a free spot beside her (not on the post-it)
            var fr = f.BodyRect(); var wa = Screen.FromPoint(new Point(fr.X + fr.Width / 2, fr.Y)).WorkingArea;
            var note = NoteForm.Box();
            double tx = fr.Right + 14;
            if (tx + W > wa.Right - 4) tx = (note.IsEmpty ? fr.Left : Math.Min(fr.Left, note.Left)) - 14 - W;
            x = fr.X + fr.Width / 2 - W / 2; y = fr.Top - H - 10; vy = -500; vx = (tx - x) / 0.75; lastStep = Program.NowMs();
        }
        long Left0(long now) { long el = (paused ? pausedAt : now) - start; return Math.Max(0, total - el); }
        protected override Point Place(int w, int h)
        {
            long now = Program.NowMs(); double dt = Math.Min(0.05, (now - lastStep) / 1000.0); lastStep = now;
            if (held) return new Point((int)x, (int)y);
            var vs = SystemInformation.VirtualScreen;
            var wa = Screen.FromPoint(new Point((int)x + w / 2, Math.Max(vs.Top, Math.Min(vs.Bottom - 1, (int)y + h)))).WorkingArea;
            double floor = wa.Bottom - h;
            vy += 2600 * dt; x += vx * dt; y += vy * dt;
            if (y >= floor) { y = floor; if (vy > 260) { vy = -vy * 0.38; vx *= 0.7; } else { vy = 0; vx *= 0.8; if (Math.Abs(vx) < 8) vx = 0; } }
            if (x < vs.Left) { x = vs.Left; vx = Math.Abs(vx) * 0.5; } if (x > vs.Right - w) { x = vs.Right - w; vx = -Math.Abs(vx) * 0.5; }
            return new Point((int)x, (int)y);
        }
        Rectangle CrossRect { get { return new Rectangle(W / 2 - 12, 0, 24, 24); } }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (confirmUntil > Program.NowMs() && CrossRect.Contains(e.Location)) return;
            held = true; moved = false; downAt = Cursor.Position; grabOff = new Point(Cursor.Position.X - (int)x, Cursor.Position.Y - (int)y); trail.Clear(); Capture = true;
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!held) return;
            var c = Cursor.Position; if (Math.Abs(c.X - downAt.X) + Math.Abs(c.Y - downAt.Y) > 4) moved = true;
            x = c.X - grabOff.X; y = c.Y - grabOff.Y; Location = new Point((int)x, (int)y);
            long now = Program.NowMs(); trail.Enqueue(new KeyValuePair<long, Point>(now, c)); while (trail.Count > 0 && now - trail.Peek().Key > 120) trail.Dequeue();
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
            long now = Program.NowMs();
            if (e.Button == MouseButtons.Right) { confirmUntil = now + 1200; return; }
            if (e.Button != MouseButtons.Left) return;
            if (confirmUntil > now && CrossRect.Contains(e.Location) && !held) { Close(); return; }
            bool wasHeld = held; held = false; Capture = false; lastStep = now;
            if (wasHeld && moved)
            {   // thrown: the speed of the last 0.12 s
                if (trail.Count > 1) { var a = trail.Peek(); var c = Cursor.Position; double t = Math.Max(0.02, (now - a.Key) / 1000.0); vx = (c.X - a.Value.X) / t; vy = (c.Y - a.Value.Y) / t; } else { vx = 0; vy = 0; }
                return;
            }
            vx = 0; vy = 0;
            if (done) { Close(); return; }
            if (paused) { start += now - pausedAt; paused = false; } else { paused = true; pausedAt = now; }
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { if (current == this) current = null; base.OnFormClosed(e); }
        protected override void Draw(Graphics g, long now)
        {
            g.SmoothingMode = SmoothingMode.None;
            long left = Left0(now); double k = total > 0 ? left / (double)total : 0;     // sand left on top
            bool blink = done && (now / 250) % 2 == 0;
            int ox = (W - GW * Z) / 2; g.TranslateTransform(0, TOP);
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
            g.ResetTransform();
            if (confirmUntil > now)
            {   // the cross: click it to throw the hourglass away
                var cr = CrossRect;
                using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, cr.X + 1, cr.Y + 1, cr.Width - 2, cr.Height - 2);
                using (var p = new Pen(Color.FromArgb(224, 87, 74), 3)) { g.DrawEllipse(p, cr.X + 2, cr.Y + 2, cr.Width - 4, cr.Height - 4); g.DrawLine(p, cr.X + 8, cr.Y + 8, cr.Right - 8, cr.Bottom - 8); g.DrawLine(p, cr.Right - 8, cr.Y + 8, cr.X + 8, cr.Bottom - 8); }
            }
            string ts = done ? "fini !" : (left / 60000) + ":" + (left / 1000 % 60).ToString("00") + (paused ? " ||" : "");
            int tw = PixDraw.TextW(ts) * 2 + 8, tx = (W - tw) / 2, ty = 25;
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
        public static Rectangle Box() { var c = current; return c != null && !c.IsDisposed && c.Visible ? c.Bounds : Rectangle.Empty; }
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
    // (board 8) take a tool and drag it where you want: the others move aside; drop it in "En réserve" to take it out.
    // The ring takes any number of tools.
    class ToolsRingForm : PixelBase
    {
        static ToolsRingForm current;
        const int W = 280, H = 200, CX = 194, CY = 116;
        static readonly Rectangle Drawer = new Rectangle(6, 40, 92, 152);
        Rectangle closeRect = new Rectangle(W - 17, 6, 12, 12), minRect = new Rectangle(W - 31, 6, 12, 12), resetRect;
        string drag; Point dragAt, downAt; bool dragMoved; int drawerTop;
        public static void Open(FrogForm f)
        {
            if (current == null || current.IsDisposed) current = new ToolsRingForm(f);
            PixelBase.Front(current);
        }
        ToolsRingForm(FrogForm f) : base(f, W, H) { Text = "Pistache - Mon cercle d'outils"; }
        void Store(List<string> on) { frog.S.RingTools = string.Join(",", on.ToArray()); frog.S.Save(); }
        List<string> On() { return new List<string>(RadialMenu.RingIds(frog.S)); }
        List<string> Off() { var on = On(); var l = new List<string>(); foreach (var d in RadialMenu.ToolDefs) if (!on.Contains(d[0])) l.Add(d[0]); return l; }
        static double Radius(int n) { return n <= 1 ? 0 : Math.Max(30, Math.Min(64, 11.0 / Math.Sin(Math.PI / n))); }
        static Point Slot(int i, int n) { double r = Radius(n), t = -Math.PI / 2 + 2 * Math.PI * i / n; return new Point(CX + (int)Math.Round(Math.Cos(t) * r), CY + (int)Math.Round(Math.Sin(t) * r * 0.86)); }
        // where the dragged tool would land: -2 = in the drawer (out of the ring), -1 = nowhere, else its place in the ring
        int Target(List<string> rest)
        {
            if (Drawer.Contains(dragAt)) return -2;
            int n = rest.Count + 1; double dx = dragAt.X - CX, dy = (dragAt.Y - CY) / 0.86, d = Math.Sqrt(dx * dx + dy * dy);
            if (dragAt.X < Drawer.Right + 4 || d > Radius(n) + 34) return -1;
            double t = Math.Atan2(dy, dx) + Math.PI / 2; if (t < 0) t += 2 * Math.PI;
            return (int)Math.Round(t / (2 * Math.PI) * n) % n;
        }
        void Disc(int cx, int cy, int r, int fill, int line)
        {
            for (int yy = -r - 1; yy <= r + 1; yy++) for (int xx = -r - 1; xx <= r + 1; xx++) { double d = Math.Sqrt(xx * xx + yy * yy); if (d <= r + 0.4) Set(cx + xx, cy + yy, Rgb(d > r - 0.6 ? line : fill)); }
        }
        void IconAt(string ic, int cx, int cy) { var sz = SpriteSize(ic); Sprite(ic, cx - sz.Width / 2, cy - sz.Height / 2); }
        void NameTag(int cx, int y, string s) { int w = TextWM(s) + 6; Box(cx - w / 2, y, w, 13, 0xFFFFFF, 0x0E0D15, 1); PTextM(s, cx - w / 2 + 3, y + 2, 0x2B2340, 0); }
        static string Short(string id) { var d = RadialMenu.Def(id); return d.Length > 3 ? d[3] : d[2]; }
        int HoverRing(Point p, List<string> on) { for (int i = 0; i < on.Count; i++) { var c = Slot(i, on.Count); if ((p.X - c.X) * (p.X - c.X) + (p.Y - c.Y) * (p.Y - c.Y) <= 100) return i; } return -1; }
        int HoverDrawer(Point p, List<string> off) { for (int i = drawerTop; i < off.Count; i++) { int by = 56 + (i - drawerTop) * 22; if (by + 19 > Drawer.Bottom - 26) break; if (new Rectangle(10, by, 84, 19).Contains(p)) return i; } return -1; }
        Point mouse;
        protected override void OnPaint(PaintEventArgs e)
        {
            px = new int[pw * ph];
            Header("MON CERCLE D'OUTILS");
            HeaderButtons(closeRect, minRect);
            int soft = 0x7E7660, line = 0xC9BC8E, green = 0x4E9A3C;
            PTextM("Prends un outil et glisse-le où tu veux", 8, 27, soft, 0);
            var on = On(); var off = Off();
            bool dragging = drag != null && dragMoved;
            if (dragging) { on.Remove(drag); off.Remove(drag); }
            int tgt = dragging ? Target(on) : -1;
            // the drawer: tools not in the ring
            Box(Drawer.X, Drawer.Y, Drawer.Width, Drawer.Height, tgt == -2 ? 0xE9F5DC : 0xFFFDF4, tgt == -2 ? green : line, 2);
            PTextM("En réserve", 52 - TextWM("En réserve") / 2, 44, soft, 0);
            drawerTop = Math.Max(0, Math.Min(drawerTop, off.Count - 4));
            int y = 56;
            for (int i = drawerTop; i < off.Count; i++)
            {
                if (y + 19 > Drawer.Bottom - 26) { PText("~", 86, y - 4, soft, 0); break; }
                Box(10, y, 84, 19, 0xFFFFFF, line, 2); IconAt(RadialMenu.Def(off[i])[1], 19, y + 9);
                PTextM(PixDraw.Fit(Short(off[i]), 62), 30, y + 6, 0x2B2340, 0);
                y += 22;
            }
            if (drawerTop > 0) PText("^", 86, 46, soft, 0);
            if (off.Count == 0) { PTextM("Tous tes outils", 52 - TextWM("Tous tes outils") / 2, 64, 0xB5AC92, 0); PTextM("sont dans le cercle", 52 - TextWM("sont dans le cercle") / 2, 74, 0xB5AC92, 0); }
            PTextM("Pose-le ici", 52 - TextWM("Pose-le ici") / 2, Drawer.Bottom - 24, 0xB5AC92, 0);
            PTextM("pour l'enlever", 52 - TextWM("pour l'enlever") / 2, Drawer.Bottom - 14, 0xB5AC92, 0);
            // the ring (with a gap where the dragged tool will land)
            int n = on.Count + (tgt >= 0 ? 1 : 0), k = 0;
            for (int sl = 0; sl < n; sl++)
            {
                var c = Slot(sl, n);
                if (sl == tgt) { for (int t = 0; t < 360; t += 25) { double r = t * Math.PI / 180; Set(c.X + (int)Math.Round(Math.Cos(r) * 9), c.Y + (int)Math.Round(Math.Sin(r) * 9), Rgb(green)); } continue; }
                Disc(c.X, c.Y, 9, 0xFFFFFF, 0x8A8798); IconAt(RadialMenu.Def(on[k++])[1], c.X, c.Y);
            }
            string cnt = n + (n > 1 ? " outils" : " outil"); PTextM(cnt, CX - TextWM(cnt) / 2, CY - 3, soft, 0);
            // reset
            string rs = "Réinitialiser"; int rw = TextWM(rs) + 10; resetRect = new Rectangle(W - 6 - rw, H - 20, rw, 14);
            Box(resetRect.X, resetRect.Y, rw, 14, 0xFFFDF4, line, 2); PTextM(rs, resetRect.X + 5, resetRect.Y + 3, soft, 0);
            if (dragging)
            {   // the tool under the cursor
                Disc(dragAt.X + 1, dragAt.Y + 2, 10, line, line); Disc(dragAt.X, dragAt.Y, 10, 0xE9F5DC, green); IconAt(RadialMenu.Def(drag)[1], dragAt.X, dragAt.Y);
                NameTag(dragAt.X, dragAt.Y - 26, Short(drag));
            }
            else
            {   // the name of the tool under the mouse
                var on2 = On(); int h = HoverRing(mouse, on2);
                if (h >= 0) { var c = Slot(h, on2.Count); NameTag(c.X, c.Y - 25, Short(on2[h])); }
            }
            Blit(e);
        }
        protected override void OnMouseWheel(MouseEventArgs e) { if (Drawer.Contains(mouse)) { drawerTop = Math.Max(0, drawerTop - Math.Sign(e.Delta)); Invalidate(); } }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            var pt = new Point(e.X / S, e.Y / S); mouse = pt;
            if (e.Button != MouseButtons.Left) return;
            if (closeRect.Contains(pt) || minRect.Contains(pt) || resetRect.Contains(pt)) return;
            var on = On(); int h = HoverRing(pt, on);
            if (h >= 0) drag = on[h];
            else { var off = Off(); int d = HoverDrawer(pt, off); if (d >= 0) drag = off[d]; }
            if (drag != null) { downAt = pt; dragAt = pt; dragMoved = false; Capture = true; return; }
            if (pt.Y < 22) DragWindow();
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            var pt = new Point(e.X / S, e.Y / S); mouse = pt;
            if (drag != null)
            {
                dragAt = pt; if (Math.Abs(pt.X - downAt.X) + Math.Abs(pt.Y - downAt.Y) > 3) dragMoved = true;
                Cursor = Cursors.Hand; Invalidate(); return;
            }
            bool hot = closeRect.Contains(pt) || minRect.Contains(pt) || resetRect.Contains(pt) || HoverRing(pt, On()) >= 0 || HoverDrawer(pt, Off()) >= 0;
            Cursor = hot ? Cursors.Hand : Cursors.Default; Invalidate();
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            var pt = new Point(e.X / S, e.Y / S);
            if (e.Button != MouseButtons.Left) return;
            if (drag != null)
            {
                string id = drag; drag = null; Capture = false;
                var on = On();
                if (dragMoved)
                {
                    dragAt = pt; var rest = new List<string>(on); rest.Remove(id); int tgt = Target(rest);
                    if (tgt == -2) { if (rest.Count >= 1) Store(rest); }
                    else if (tgt >= 0) { rest.Insert(Math.Min(tgt, rest.Count), id); Store(rest); }
                }
                else if (!on.Contains(id)) { on.Add(id); Store(on); }    // a click on a tool in the drawer puts it in the ring
                Invalidate(); return;
            }
            if (closeRect.Contains(pt)) Close();
            else if (minRect.Contains(pt)) WindowState = FormWindowState.Minimized;
            else if (resetRect.Contains(pt)) { frog.S.RingTools = ""; frog.S.Save(); Invalidate(); }
        }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == System.Windows.Forms.Keys.Escape) Close(); }
    }

    // ------------------------------------------------------------------ Settings › ready-made texts: title, text, icon, colour
    class SnippetsForm : PixelBase
    {
        static SnippetsForm current;
        const int W = 250, H = 222;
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
        int top;                            // the list scrolls when there are many texts
        protected override void OnMouseWheel(MouseEventArgs e) { top = Math.Max(0, top - Math.Sign(e.Delta)); Invalidate(); }
        void Disc(int cx, int cy, int r, int fill, int line)
        {
            for (int yy = -r - 1; yy <= r + 1; yy++) for (int xx = -r - 1; xx <= r + 1; xx++) { double d = Math.Sqrt(xx * xx + yy * yy); if (d <= r + 0.4) Set(cx + xx, cy + yy, Rgb(d > r - 0.6 ? line : fill)); }
        }
        void IconAt(string ic, int cx, int cy) { var sz = SpriteSize(ic); Sprite(ic, cx - sz.Width / 2, cy - sz.Height / 2); }
        protected override void OnPaint(PaintEventArgs e)
        {
            px = new int[pw * ph]; hits.Clear();
            Header("TEXTES TOUT PRÊTS");
            HeaderButtons(closeRect, minRect);
            Hit(closeRect, delegate { Close(); }); Hit(minRect, delegate { WindowState = FormWindowState.Minimized; });
            int ink = 0x2B2340, soft = 0x7E7660, line = 0xC9BC8E, paper = 0xFFFDF4, green = 0x4E9A3C;
            PTextM("Tes textes, collés en un clic", 8, 27, soft, 0);
            // the list on the left: one card per text
            int n = Snippets.Items.Count, rowH = n * 20 <= 84 ? 20 : 15, fit = 84 / rowH;
            top = Math.Max(0, Math.Min(top, n - fit));
            int y = 40;
            for (int i = top; i < n && i < top + fit; i++)
            {
                int ii = i; var sn = Snippets.Items[i]; bool on = i == sel;
                Box(6, y, 84, rowH - 2, on ? 0xE9F5DC : paper, on ? green : line, 2);
                int cy = y + (rowH - 2) / 2;
                if (rowH == 20) Disc(15, cy, 6, sn.Color, 0x8A8798);
                IconAt(sn.Icon, 15, cy);
                PTextM(PixDraw.Fit(sn.Title.Length > 0 ? sn.Title : "(sans nom)", 62), 25, cy - 3, sn.Title.Length > 0 ? ink : 0xA39878, 0);
                Hit(new Rectangle(6, y, 84, rowH - 2), delegate { sel = ii; field = 0; });
                y += rowH;
            }
            if (top > 0) PText("^", 84, 34, soft, 0);
            if (top + fit < n) PText("~", 84, 120, soft, 0);
            if (n == 0) { PTextM("Aucun texte.", 10, 44, soft, 0); PTextM("Ex : ton adresse,", 10, 56, 0xA39878, 0); PTextM("ton mail, signature…", 10, 66, 0xA39878, 0); }
            Box(6, 126, 84, 15, n == 0 ? 0xE9F5DC : paper, 0x7BC043, 2); PTextM("+ Nouveau", 48 - TextWM("+ Nouveau") / 2, 130, 0x2F6B3A, 0);
            Hit(new Rectangle(6, 126, 84, 15), delegate { New(); });
            for (int yy = 38; yy < ph - 6; yy++) Set(96, yy, Rgb(0xE6DEBE));
            var cur = Cur;
            // live preview of the ring button
            Box(6, 148, 84, ph - 154, paper, line, 2); PTextM("Aperçu", 10, 151, soft, 0);
            if (cur != null)
            {
                int pcx = 48, pcy = 172; Disc(pcx, pcy, 9, cur.Color, 0x8A8798); IconAt(cur.Icon, pcx, pcy);
                string nm = PixDraw.Fit(cur.Title.Length > 0 ? cur.Title : "(sans nom)", 74); int nw = TextWM(nm) + 6;
                Box(pcx - nw / 2, pcy + 12, nw, 13, 0xFFFFFF, 0x0E0D15, 1); PTextM(nm, pcx - nw / 2 + 3, pcy + 14, ink, 0);
            }
            // the editor on the right: one thing per line, labels above
            int x0 = 102, fw = W - x0 - 6;
            if (cur == null) { PTextM("Crée un texte avec", x0, 44, soft, 0); PTextM("+ Nouveau", x0, 56, soft, 0); Blit(e); return; }
            bool caret = (Program.NowMs() / 500) % 2 == 0;
            y = 38;
            PTextM("Nom sous la pastille", x0, y, soft, 0); y += 10;
            Box(x0, y, fw, 15, paper, field == 0 ? green : line, 2);
            int ex = PTextM(PixDraw.Fit(cur.Title, fw - 10), x0 + 5, y + 3, ink, 0);
            if (field == 0 && caret) for (int yy = y + 2; yy < y + 12; yy++) Set(ex + 1, yy, Rgb(ink));
            Hit(new Rectangle(x0, y, fw, 15), delegate { field = 0; });
            y += 21;
            PTextM("Texte collé", x0, y, soft, 0); y += 10;
            int th = 34; Box(x0, y, fw, th, paper, field == 1 ? green : line, 2);
            var all = new List<string>();
            foreach (var para in cur.Text.Split('\n')) { var ls = PixDraw.Wrap(para, fw - 10); if (ls.Count == 0) ls.Add(""); all.AddRange(ls); }
            int first = Math.Max(0, all.Count - 3), lx = x0 + 5, ly = y + 3;      // the end of the text, where you type
            for (int i = first; i < all.Count; i++) { ly = y + 3 + (i - first) * 10; lx = PTextM(all[i], x0 + 5, ly, ink, 0); }
            if (field == 1 && caret) for (int yy = ly - 1; yy < ly + 9; yy++) Set(lx + 1, yy, Rgb(ink));
            Hit(new Rectangle(x0, y, fw, th), delegate { field = 1; });
            y += th + 6;
            PTextM("Icône", x0, y, soft, 0); PTextM("Couleur", x0 + 84, y, soft, 0); y += 10;
            for (int i = 0; i < Snippets.Icons.Length; i++)
            {
                string ic = Snippets.Icons[i]; bool on = cur.Icon == ic; int bx = x0 + (i % 4) * 19, by = y + (i / 4) * 19;
                Box(bx, by, 17, 17, on ? 0xE9F5DC : paper, on ? green : line, 2); IconAt(ic, bx + 8, by + 8);
                Hit(new Rectangle(bx, by, 17, 17), delegate { cur.Icon = ic; Snippets.Save(); });
            }
            for (int i = 0; i < Snippets.Colors.Length; i++)
            {
                int col = Snippets.Colors[i]; bool on = cur.Color == col; int bx = x0 + 84 + (i % 3) * 19, by = y + (i / 3) * 19;
                Box(bx, by, 17, 17, col, on ? green : line, 2);
                if (on) { int[] ck = { 4, 8, 5, 9, 6, 10, 7, 9, 8, 8, 9, 7, 10, 6, 11, 5, 12, 4 }; for (int k = 0; k < ck.Length; k += 2) { Set(bx + ck[k], by + ck[k + 1], Rgb(0x2F6B3A)); Set(bx + ck[k], by + ck[k + 1] + 1, Rgb(0x2F6B3A)); } }
                Hit(new Rectangle(bx, by, 17, 17), delegate { cur.Color = col; Snippets.Save(); });
            }
            int dw = TextWM("Supprimer") + 10; Box(x0, ph - 20, dw, 14, paper, line, 2); PTextM("Supprimer", x0 + 5, ph - 17, soft, 0);
            Hit(new Rectangle(x0, ph - 20, dw, 14), delegate { Snippets.Items.RemoveAt(sel); sel = Math.Min(sel, Snippets.Items.Count - 1); Snippets.Save(); });
            int sw = TextWM("Enregistrer") + 10; Box(W - 6 - sw, ph - 20, sw, 14, 0x7BC043, 0x2F6B3A, 2); PTextM("Enregistrer", W - 1 - sw, ph - 17, 0xFFFFFF, 0);
            Hit(new Rectangle(W - 6 - sw, ph - 20, sw, 14), delegate { Snippets.Save(); frog.Say("tool_snip", "C'est noté !", "Dans mon cercle : " + Hotkeys.Show(frog.S.HotSnip)); });
            Blit(e);
        }
        Action HitAt(Point p) { for (int i = hits.Count - 1; i >= 0; i--) if (hits[i].Key.Contains(p)) return hits[i].Value; return null; }
        protected override void OnMouseDown(MouseEventArgs e) { var pt = new Point(e.X / S, e.Y / S); if (e.Button == MouseButtons.Left && pt.Y < 22 && HitAt(pt) == null) DragWindow(); }
        protected override void OnMouseUp(MouseEventArgs e) { if (e.Button != MouseButtons.Left) return; var a = HitAt(new Point(e.X / S, e.Y / S)); if (a != null) { a(); Invalidate(); } }
        protected override void OnMouseMove(MouseEventArgs e) { Cursor = HitAt(new Point(e.X / S, e.Y / S)) != null ? Cursors.Hand : Cursors.Default; }
    }
}
