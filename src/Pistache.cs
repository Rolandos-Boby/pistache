// Pistache - a little desktop frog that sits on the Windows taskbar and shows what Claude is doing.
// C# 5 / .NET Framework 4 (compiled with the csc.exe shipped with Windows).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Pistache
{
    static class Program
    {
        public const string Version = "0.5.0";

        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--hook") { Hook.Run(args); return; }
            if (args.Length > 1 && args[0] == "--render-ui") { RenderUi(args[1]); return; }
            bool created;
            using (var mutex = new Mutex(true, "Local\\PistacheFrogDesktopPet", out created))
            {
                if (!created) return;
                try { Native.SetProcessDPIAware(); } catch { }
                try { Native.timeBeginPeriod(1); } catch { }
                Application.EnableVisualStyles();
                Application.Run(new FrogForm());
            }
        }

        // dev helper: draws the pop-up menu and the settings window into PNG files (nothing shown on screen)
        static void RenderUi(string dir)
        {
            Application.EnableVisualStyles();
            var frog = new FrogForm();
            try
            {
                using (var p = new PopupMenu(frog, null)) { p.CreateControl(); using (var b = new Bitmap(p.Width, p.Height)) { p.DrawToBitmap(b, new Rectangle(0, 0, p.Width, p.Height)); b.Save(Path.Combine(dir, "ui_popup.png")); } }
                using (var s = new SettingsForm(frog)) { s.ShowInTaskbar = false; s.StartPosition = FormStartPosition.Manual; s.Location = new Point(-4000, -4000); s.Show(); Application.DoEvents(); using (var b = new Bitmap(s.Width, s.Height)) { s.DrawToBitmap(b, new Rectangle(0, 0, s.Width, s.Height)); b.Save(Path.Combine(dir, "ui_settings.png")); } }
            }
            finally { frog.DisposeTray(); }
        }

        public static string DataDir
        {
            get
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Pistache");
                Directory.CreateDirectory(d);
                return d;
            }
        }
        public static string SessionsDir
        {
            get { string d = Path.Combine(DataDir, "sessions"); Directory.CreateDirectory(d); return d; }
        }
        // epoch milliseconds with sub-millisecond precision (DateTime.UtcNow alone ticks every ~15 ms)
        static readonly long baseMs = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds;
        static readonly Stopwatch clock = Stopwatch.StartNew();
        public static long NowMs() { return baseMs + clock.ElapsedMilliseconds; }
        public static readonly bool Debug = Environment.GetEnvironmentVariable("PISTACHE_DEBUG") == "1";
        public static void Log(string s) { if (Debug) try { File.AppendAllText(Path.Combine(DataDir, "debug.log"), DateTime.Now.ToString("HH:mm:ss.fff") + " " + s + "\r\n"); } catch { } }
    }

    // ------------------------------------------------------------------ hook mode
    // Called by Claude Code hooks: "Pistache.exe --hook". Reads the hook JSON on stdin and
    // records the session state in %LOCALAPPDATA%\Pistache\sessions\<id>.json. Prints nothing.
    static class Hook
    {
        public static void Run(string[] args)
        {
            try
            {
                string input;
                using (var sr = new StreamReader(Console.OpenStandardInput())) input = sr.ReadToEnd();
                var js = new JavaScriptSerializer();
                var d = js.DeserializeObject(input) as Dictionary<string, object>;
                if (d == null) return;
                string ev = Str(d, "hook_event_name");
                string sid = Str(d, "session_id");
                if (string.IsNullOrEmpty(ev) || string.IsNullOrEmpty(sid)) return;
                foreach (char c in Path.GetInvalidFileNameChars()) sid = sid.Replace(c, '_');
                long now = Program.NowMs();
                if (ev == "Notification")
                {
                    // "Claude is waiting for your input" (idle reminder) is not worth an alert
                    string nt = Str(d, "notification_type"), msg = Str(d, "message").ToLowerInvariant();
                    if (nt == "idle_prompt" || msg.Contains("waiting for your input")) return;
                }
                string file = Path.Combine(Program.SessionsDir, sid + ".json");
                var st = new Dictionary<string, object>();
                try { if (File.Exists(file)) st = js.DeserializeObject(File.ReadAllText(file)) as Dictionary<string, object> ?? st; } catch { }
                st["event"] = ev;
                st["t"] = now;
                if (ev == "UserPromptSubmit") { st["promptAt"] = now; st["tools"] = 0; }
                if (ev == "PreToolUse") { st["tools"] = ToLong(st, "tools") + 1; st["tool"] = Str(d, "tool_name"); }
                if (ev == "PostToolUseFailure" || ev == "StopFailure") st["failAt"] = now;
                st["cwd"] = Str(d, "cwd");
                string tmp = file + "." + Process.GetCurrentProcess().Id + ".tmp";
                File.WriteAllText(tmp, js.Serialize(st));
                if (File.Exists(file)) File.Delete(file);
                File.Move(tmp, file);
            }
            catch { }
        }
        static string Str(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && v != null ? v.ToString() : ""; }
        public static long ToLong(Dictionary<string, object> d, string k)
        {
            object v; if (!d.TryGetValue(k, out v) || v == null) return 0;
            try { return Convert.ToInt64(v); } catch { return 0; }
        }
    }

    // ------------------------------------------------------------------ native
    static class Native
    {
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("winmm.dll")] public static extern uint timeBeginPeriod(uint p);
        [DllImport("user32.dll")] public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pprSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr hDC);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr hObject);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT r);
        [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; public POINT(int x, int y) { this.x = x; this.y = y; } }
        [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int cx, cy; public SIZE(int cx, int cy) { this.cx = cx; this.cy = cy; } }
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] public struct LASTINPUTINFO { public uint cbSize; public uint dwTime; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        public const int WS_EX_LAYERED = 0x80000, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOPMOST = 0x8, WS_EX_TRANSPARENT = 0x20;

        public static void Present(Form f, Bitmap bmp, int x, int y)
        {
            IntPtr screenDc = GetDC(IntPtr.Zero);
            IntPtr memDc = CreateCompatibleDC(screenDc);
            IntPtr hBitmap = IntPtr.Zero, old = IntPtr.Zero;
            try
            {
                hBitmap = bmp.GetHbitmap(Color.FromArgb(0));
                old = SelectObject(memDc, hBitmap);
                SIZE size = new SIZE(bmp.Width, bmp.Height);
                POINT src = new POINT(0, 0), dst = new POINT(x, y);
                BLENDFUNCTION blend = new BLENDFUNCTION();
                blend.BlendOp = 0; blend.BlendFlags = 0; blend.SourceConstantAlpha = 255; blend.AlphaFormat = 1;
                UpdateLayeredWindow(f.Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref blend, 2);
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, screenDc);
                if (hBitmap != IntPtr.Zero) { SelectObject(memDc, old); DeleteObject(hBitmap); }
                DeleteDC(memDc);
            }
        }
        public static void Move(Form f, int x, int y) { SetWindowPos(f.Handle, IntPtr.Zero, x, y, 0, 0, 0x0001 | 0x0004 | 0x0010); }
    }

    // ------------------------------------------------------------------ sprites
    class Sprites
    {
        public Bitmap[] Sheets;
        public Bitmap Over;
        public int FW, FH, Cols;
        public Dictionary<string, int> Frames = new Dictionary<string, int>();
        public Dictionary<string, Rectangle> Overlays = new Dictionary<string, Rectangle>();
        public Point Mouth, Hat;
        public Dictionary<string, int> Shifts = new Dictionary<string, int>();

        public Sprites()
        {
            var asm = Assembly.GetExecutingAssembly();
            string json;
            using (var sr = new StreamReader(asm.GetManifestResourceStream("manifest.json"))) json = sr.ReadToEnd();
            var m = (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(json);
            int heats = Convert.ToInt32(m["heats"]);
            Sheets = new Bitmap[heats];
            for (int i = 0; i < heats; i++) Sheets[i] = new Bitmap(asm.GetManifestResourceStream("sheet" + i + ".png"));
            Over = new Bitmap(asm.GetManifestResourceStream("overlays.png"));
            FW = Convert.ToInt32(m["frameW"]); FH = Convert.ToInt32(m["frameH"]); Cols = Convert.ToInt32(m["cols"]);
            foreach (var kv in (Dictionary<string, object>)m["frames"]) Frames[kv.Key] = Convert.ToInt32(kv.Value);
            foreach (var kv in (Dictionary<string, object>)m["overlays"])
            {
                var a = (object[])kv.Value;
                Overlays[kv.Key] = new Rectangle(Convert.ToInt32(a[0]), Convert.ToInt32(a[1]), Convert.ToInt32(a[2]), Convert.ToInt32(a[3]));
            }
            foreach (var kv in (Dictionary<string, object>)m["shifts"]) Shifts[kv.Key] = Convert.ToInt32(kv.Value);
            var ho = (object[])m["hat"]; Hat = new Point(Convert.ToInt32(ho[0]), Convert.ToInt32(ho[1]));
            var mo = (object[])m["mouth"];
            Mouth = new Point(Convert.ToInt32(mo[0]), Convert.ToInt32(mo[1]));
        }
        public Rectangle FrameRect(string name)
        {
            int i;
            if (!Frames.TryGetValue(name, out i)) i = Frames["idle_0_0_0"];
            return new Rectangle((i % Cols) * FW, (i / Cols) * FH, FW, FH);
        }
    }

    // ------------------------------------------------------------------ claude state (from hook files)
    class ClaudeState
    {
        public bool Busy, Attention;
        public long BusySinceMs, LastStopMs, LastFailMs, LastPromptMs;

        public void Refresh()
        {
            Busy = false; Attention = false; BusySinceMs = 0; LastStopMs = 0; LastFailMs = 0; LastPromptMs = 0;
            long now = Program.NowMs();
            var js = new JavaScriptSerializer();
            string[] files;
            try { files = Directory.GetFiles(Program.SessionsDir, "*.json"); } catch { return; }
            foreach (string f in files)
            {
                try
                {
                    if ((DateTime.UtcNow - File.GetLastWriteTimeUtc(f)).TotalHours > 24) { File.Delete(f); continue; }
                    var d = js.DeserializeObject(File.ReadAllText(f)) as Dictionary<string, object>;
                    if (d == null) continue;
                    string ev = d.ContainsKey("event") ? Convert.ToString(d["event"]) : "";
                    long t = Hook.ToLong(d, "t"), promptAt = Hook.ToLong(d, "promptAt"), failAt = Hook.ToLong(d, "failAt");
                    bool fresh = now - t < 10 * 60 * 1000;
                    if (fresh && (ev == "UserPromptSubmit" || ev == "PreToolUse" || ev == "PostToolUse" || ev == "PostToolUseFailure" || ev == "SubagentStop" || ev == "PreCompact"))
                    {
                        Busy = true;
                        long since = promptAt > 0 ? promptAt : t;
                        if (BusySinceMs == 0 || since < BusySinceMs) BusySinceMs = since;
                    }
                    if (fresh && ev == "Notification") Attention = true;
                    if (ev == "Stop" && t > LastStopMs) LastStopMs = t;
                    if (failAt > LastFailMs) LastFailMs = failAt;
                    if (promptAt > LastPromptMs) LastPromptMs = promptAt;
                }
                catch { }
            }
        }
    }

    // ------------------------------------------------------------------ "is the user talking to Claude?"
    // Typing: the last-input time changes while the cursor did not move and no mouse button is down,
    // and the foreground window belongs to Claude. Voice: Windows marks the microphone as in use.
    // Nothing is recorded: only timestamps are looked at.
    class Listener
    {
        uint lastInputTick; Point lastCur; IntPtr lastFg; bool fgIsClaude;
        long nextFgCheck, nextMicCheck;
        public long LastKeyMs;
        public bool MicActive;
        public Point ClaudeCenter;
        public bool ClaudeForeground { get { return fgIsClaude; } }

        public void Update(long now, Point cur)
        {
            var li = new Native.LASTINPUTINFO(); li.cbSize = (uint)Marshal.SizeOf(typeof(Native.LASTINPUTINFO));
            if (Native.GetLastInputInfo(ref li) && li.dwTime != lastInputTick)
            {
                bool buttons = (Native.GetAsyncKeyState(0x01) & 0x8000) != 0 || (Native.GetAsyncKeyState(0x02) & 0x8000) != 0 || (Native.GetAsyncKeyState(0x04) & 0x8000) != 0;
                if (lastInputTick != 0 && cur == lastCur && !buttons) LastKeyMs = now;
                lastInputTick = li.dwTime;
            }
            lastCur = cur;
            if (now > nextFgCheck)
            {
                nextFgCheck = now + 250;
                IntPtr fg = Native.GetForegroundWindow();
                if (fg != lastFg)
                {
                    lastFg = fg; fgIsClaude = false;
                    uint pid;
                    Native.GetWindowThreadProcessId(fg, out pid);
                    try { fgIsClaude = string.Equals(Process.GetProcessById((int)pid).ProcessName, "claude", StringComparison.OrdinalIgnoreCase); } catch { }
                }
                Native.RECT r;
                if (fgIsClaude && Native.GetWindowRect(fg, out r)) ClaudeCenter = new Point((r.Left + r.Right) / 2, (r.Top + r.Bottom) / 2);
            }
            if (now > nextMicCheck) { nextMicCheck = now + 700; MicActive = CheckMic(); }
        }
        static bool CheckMic()
        {
            try
            {
                using (var root = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone"))
                {
                    if (root == null) return false;
                    foreach (string name in root.GetSubKeyNames())
                        using (var k = root.OpenSubKey(name))
                        {
                            if (k == null) continue;
                            if (name == "NonPackaged") { foreach (string n2 in k.GetSubKeyNames()) using (var k2 = k.OpenSubKey(n2)) if (InUse(k2)) return true; }
                            else if (InUse(k)) return true;
                        }
                }
            }
            catch { }
            return false;
        }
        static bool InUse(RegistryKey k)
        {
            if (k == null) return false;
            object s = k.GetValue("LastUsedTimeStart"), e = k.GetValue("LastUsedTimeStop");
            if (s == null || e == null) return false;
            long ls = Convert.ToInt64(s), le = Convert.ToInt64(e);
            return ls > 0 && le == 0;
        }
    }

    // ------------------------------------------------------------------ click-through layered helper windows
    class OverlayForm : Form
    {
        public OverlayForm() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; }
        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOPMOST | Native.WS_EX_TRANSPARENT;
                return cp;
            }
        }
        protected override bool ShowWithoutActivation { get { return true; } }
    }

    class TongueForm : OverlayForm
    {
        // drawn at sprite resolution, then scaled up with nearest neighbour -> same pixel look as the frog
        public void Draw(Point mouth, Point tip, int scale)
        {
            int pad = 8;
            int sx0 = Math.Min(mouth.X, tip.X) / scale - pad, sy0 = Math.Min(mouth.Y, tip.Y) / scale - pad;
            int sw = Math.Abs(mouth.X - tip.X) / scale + pad * 2, sh = Math.Abs(mouth.Y - tip.Y) / scale + pad * 2;
            Point a = new Point(mouth.X / scale - sx0, mouth.Y / scale - sy0), b = new Point(tip.X / scale - sx0, tip.Y / scale - sy0);
            using (var small = new Bitmap(Math.Max(1, sw), Math.Max(1, sh), PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(small))
                {
                    g.SmoothingMode = SmoothingMode.None;
                    var ink = Color.FromArgb(255, 14, 13, 21);
                    using (var outline = new Pen(ink, 4f))
                    using (var pink = new Pen(Color.FromArgb(255, 236, 124, 134), 2f))
                    {
                        g.DrawLine(outline, a, b);
                        g.DrawLine(pink, a, b);
                    }
                    using (var bi = new SolidBrush(ink)) g.FillEllipse(bi, b.X - 4, b.Y - 4, 8, 8);
                    using (var bp = new SolidBrush(Color.FromArgb(255, 236, 124, 134))) g.FillEllipse(bp, b.X - 3, b.Y - 3, 6, 6);
                    using (var bh = new SolidBrush(Color.FromArgb(255, 250, 190, 196))) g.FillRectangle(bh, b.X - 2, b.Y - 2, 2, 2);
                }
                using (var big = new Bitmap(sw * scale, sh * scale, PixelFormat.Format32bppArgb))
                using (var g2 = Graphics.FromImage(big))
                {
                    g2.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g2.PixelOffsetMode = PixelOffsetMode.Half;
                    g2.DrawImage(small, new Rectangle(0, 0, sw * scale, sh * scale));
                    Native.Present(this, big, sx0 * scale, sy0 * scale);
                }
            }
        }
    }

    class FlyForm : OverlayForm
    {
        public void Draw(Sprites spr, string kind, int cx, int cy, int scale)
        {
            Rectangle r = spr.Overlays[kind];
            using (var bmp = new Bitmap(r.Width * scale, r.Height * scale, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(spr.Over, new Rectangle(0, 0, bmp.Width, bmp.Height), r, GraphicsUnit.Pixel);
                Native.Present(this, bmp, cx - bmp.Width / 2, cy - bmp.Height / 2);
            }
        }
    }

}
