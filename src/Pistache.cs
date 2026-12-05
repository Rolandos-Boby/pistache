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

[assembly: AssemblyTitle("Pistache")]
[assembly: AssemblyProduct("Pistache")]
[assembly: AssemblyVersion("0.16.0.0")]
[assembly: AssemblyFileVersion("0.16.0.0")]
[assembly: AssemblyInformationalVersion("0.16.0")]

namespace Pistache
{
    static class Program
    {
        public const string Version = "0.16.0";   // keep in sync with the assembly attributes above

        [STAThread]
        static void Main(string[] args)
        {
            // never the "Microsoft .NET Framework" error window: errors are written to crash.log and she carries on
            try
            {
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate (object s, ThreadExceptionEventArgs e) { LogCrash(e.Exception); };
                AppDomain.CurrentDomain.UnhandledException += delegate (object s, UnhandledExceptionEventArgs e) { LogCrash(e.ExceptionObject as Exception); if (e.IsTerminating) { try { Environment.Exit(0); } catch { } } };
            }
            catch { }
            if (args.Length > 0 && args[0] == "--hook") { try { Hook.Run(args); } catch (Exception e) { LogCrash(e); } return; }
            if (args.Length > 1 && args[0] == "--render-ui") { RenderUi(args[1]); return; }
            if (args.Length > 1 && args[0] == "--diag") { Diag(args[1]); return; }
            if (args.Length > 0 && args[0] == "--connect") { try { ClaudeHooks.Connect(); var s = Settings.Load(); s.AutoConnect = true; s.Save(); } catch { } return; }
            if (args.Length > 0 && args[0] == "--no-autoconnect") { var s = Settings.Load(); s.AutoConnect = false; s.Save(); return; }
            if (args.Length > 0 && args[0] == "--uninstall") { Uninstall(); return; }
            if (args.Length > 3 && args[0] == "--wellbeing") { var s = Settings.Load(); s.WaterOn = args[1] == "1"; s.BedOn = args[2] == "1"; int h; if (int.TryParse(args[3], out h)) s.BedHour = Math.Max(18, Math.Min(26, h)); s.Save(); return; }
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

        // full uninstall (from Windows "Installed apps"): hooks, start-up, shortcuts, files
        static void Uninstall()
        {
            Application.EnableVisualStyles();
            if (MessageBox.Show("DÃ©sinstaller Pistache ?", "Pistache", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            bool wipe = MessageBox.Show("Supprimer aussi ses rÃ©glages et ses souvenirs (nom, Ã¢ge, mouchesâ€¦) ?", "Pistache", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
            int me = Process.GetCurrentProcess().Id;
            foreach (var p in Process.GetProcessesByName("Pistache")) if (p.Id != me) { try { p.Kill(); p.WaitForExit(3000); } catch { } }
            try { ClaudeHooks.Disconnect(); } catch { }
            Startup.Set(false);
            Shortcuts.Remove(Shortcuts.DesktopPath); Shortcuts.Remove(Shortcuts.StartMenuPath);
            try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\Pistache", false); } catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Pistache", false); } catch { }
            string dir = Path.GetDirectoryName(Application.ExecutablePath);
            string cmd = "/c ping 127.0.0.1 -n 3 > nul & rmdir /s /q \"" + dir + "\"" + (wipe ? " & rmdir /s /q \"" + DataDir + "\"" : "");
            var psi = new ProcessStartInfo("cmd.exe", cmd); psi.CreateNoWindow = true; psi.UseShellExecute = false; psi.WorkingDirectory = Path.GetTempPath();
            Process.Start(psi);
            MessageBox.Show("Pistache est dÃ©sinstallÃ©e. Ã€ bientÃ´t ! ðŸ¸", "Pistache");
        }

        // dev helper: draws the pop-up menu and the settings window into PNG files (nothing shown on screen)
        static void RenderUi(string dir)
        {
            Application.EnableVisualStyles();
            var frog = new FrogForm();
            try
            {
                using (var p = new PopupMenu(frog, null)) { p.CreateControl(); using (var b = new Bitmap(p.Width, p.Height)) { p.DrawToBitmap(b, new Rectangle(0, 0, p.Width, p.Height)); b.Save(Path.Combine(dir, "ui_popup.png")); } }
                for (int ti = 0; ti < 8; ti++) { var sf = new PixelSettings(frog, null); sf.ShowTab(ti); Snap(sf, Path.Combine(dir, "ui_settings" + ti + ".png")); }
                using (var w = new Workshop(frog)) { w.ShowInTaskbar = false; w.StartPosition = FormStartPosition.Manual; w.Location = new Point(-4000, -4000); w.Show(); Application.DoEvents(); using (var b = new Bitmap(w.Width, w.Height)) { w.DrawToBitmap(b, new Rectangle(0, 0, w.Width, w.Height)); b.Save(Path.Combine(dir, "ui_workshop.png")); } }
                using (var h = new HatPicker(frog)) { h.ShowInTaskbar = false; h.StartPosition = FormStartPosition.Manual; h.Location = new Point(-4000, -4000); h.Show(); Application.DoEvents(); using (var b = new Bitmap(h.Width, h.Height)) { h.DrawToBitmap(b, new Rectangle(0, 0, h.Width, h.Height)); b.Save(Path.Combine(dir, "ui_hats.png")); } }
            }
            finally { frog.DisposeTray(); }
            using (var cb = new Bitmap(96, 48)) { using (var g = Graphics.FromImage(cb)) { g.Clear(Color.FromArgb(60, 120, 80)); frog.Spr.OpenHand.Draw(g, new Rectangle(4, 8, 32, 32)); frog.Spr.GrabHand.Draw(g, new Rectangle(52, 8, 32, 32)); } cb.Save(Path.Combine(dir, "ui_cursors.png")); }
            {   // every age with a few faces
                string[] fr = { "idle_0_0_0", "happy_0", "beg_0", "puppy_0", "annoyed_0_0_0", "please_0", "laugh_0", "sleep_0" };
                using (var ab = new Bitmap(fr.Length * 84, 9 * 84)) { using (var g = Graphics.FromImage(ab)) { g.Clear(Color.FromArgb(244, 241, 234)); g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor; g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                    for (int st = 0; st < 9; st++) { frog.Spr.ApplyLook(frog.PetData, st); for (int i = 0; i < fr.Length; i++) g.DrawImage(frog.Spr.Sheets[0], new Rectangle(i * 84 + 2, st * 84 + 2, 80, 80), frog.Spr.FrameRect(fr[i]), GraphicsUnit.Pixel); } }
                    ab.Save(Path.Combine(dir, "ui_ages.png")); }
                frog.Spr.ApplyLook(frog.PetData, 4);
                using (var ob = new Bitmap(4 * 84, 84)) { using (var g = Graphics.FromImage(ob)) { g.Clear(Color.FromArgb(244, 241, 234)); g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor; g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half; string[][] fits = { new[] { "tux", "" }, new[] { "overalls", "" }, new[] { "lei", "" }, new[] { "", "hero" } }; for (int i = 0; i < 4; i++) using (var pb = frog.OutfitPreview(fits[i][0], fits[i][1])) g.DrawImage(pb, new Rectangle(i * 84 + 2, 2, 80, 80)); } ob.Save(Path.Combine(dir, "ui_outfits.png")); }
            }
            Snap(new CarnetForm(frog), Path.Combine(dir, "ui_carnet.png"));
            Snap(new PixelBook(frog), Path.Combine(dir, "ui_book.png"));
            foreach (int ct in new[] { 1, 3, 5 }) Snap(new PixelShop(frog, ct), Path.Combine(dir, "ui_pshop" + ct + ".png"));
            Snap(new CustomizeForm(frog, true), Path.Combine(dir, "ui_look.png"));
            var pet = frog.PetData; int s0 = pet.Skin, p0 = pet.Pattern, c0 = pet.PatternColor, e0 = pet.Eyes, b0 = pet.Belly;
            pet.Skin = 2; pet.Pattern = 4; pet.PatternColor = 3; pet.Eyes = 2; pet.Belly = 1;
            Snap(new CustomizeForm(frog, false), Path.Combine(dir, "ui_look2.png"));
            pet.Skin = s0; pet.Pattern = p0; pet.PatternColor = c0; pet.Eyes = e0; pet.Belly = b0;
        }
        static void Snap(Form f, string file)
        {
            using (f) { f.ShowInTaskbar = false; f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-4000, -4000); f.Show(); Application.DoEvents(); using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save(file); } }
        }

        // diagnostics: what Pistache can see right now (mic, foreground window, projects)
        static void Diag(string file)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("version " + Version);
            sb.AppendLine("mic state (0 idle, 1 other app, 2 claude): " + Mic.State());
            uint pid; Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out pid);
            try { sb.AppendLine("foreground: " + Process.GetProcessById((int)pid).ProcessName); } catch { }
            foreach (var p in ClaudeState.RecentProjects(6)) sb.AppendLine("project: " + ClaudeState.ProjectName(p.Key) + "  (" + p.Key + ")");
            sb.AppendLine("hooks connected here: " + ClaudeHooks.IsConnectedHere());
            File.WriteAllText(file, sb.ToString());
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
        public static bool Quitting;
        public static void LogCrash(Exception e)
        {
            if (e == null || Quitting) return;
            try { File.AppendAllText(Path.Combine(DataDir, "crash.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " v" + Version + Environment.NewLine + e + Environment.NewLine + Environment.NewLine); } catch { }
        }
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
                if ((ev == "PostToolUse" || ev == "PostToolUseFailure") && Str(d, "tool_name") == "Bash")
                {
                    var ti = d.ContainsKey("tool_input") ? d["tool_input"] as Dictionary<string, object> : null;
                    string cmd = ti != null && ti.ContainsKey("command") ? Convert.ToString(ti["command"]) : "";
                    if (System.Text.RegularExpressions.Regex.IsMatch(cmd, @"\b(test|tests|pytest|jest|vitest|mocha|rspec|phpunit|ctest|build|compile|tsc|msbuild|csc|gradle|mvn|cargo|dotnet|make|build\.ps1)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                        st[ev == "PostToolUse" ? "testOkAt" : "testFailAt"] = now;
                }
                st["cwd"] = Str(d, "cwd");
                // the project = the folder the session started in (cwd changes when Claude cds around)
                if (!st.ContainsKey("root") || ev == "SessionStart") st["root"] = Str(d, "cwd");
                // the window that hosts this session (terminal, editor or Claude app): a click on her brings it back
                if (!st.ContainsKey("win") || ev == "SessionStart" || ev == "UserPromptSubmit" || ev == "Notification") st["win"] = HostWindow();
                string tmp = file + "." + Process.GetCurrentProcess().Id + ".tmp";
                File.WriteAllText(tmp, js.Serialize(st));
                if (File.Exists(file)) File.Delete(file);
                File.Move(tmp, file);
            }
            catch { }
        }
        static string Str(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && v != null ? v.ToString() : ""; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct PROCESSENTRY32 { public uint dwSize, cntUsage, th32ProcessID; public IntPtr th32DefaultHeapID; public uint th32ModuleID, cntThreads, th32ParentProcessID; public int pcPriClassBase; public uint dwFlags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szExeFile; }
        [DllImport("kernel32.dll")] static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "Process32FirstW")] static extern bool Process32First(IntPtr snap, ref PROCESSENTRY32 e);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "Process32NextW")] static extern bool Process32Next(IntPtr snap, ref PROCESSENTRY32 e);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        // walk up the parent processes until one owns a window
        static long HostWindow()
        {
            try
            {
                var parent = new Dictionary<int, int>();
                IntPtr snap = CreateToolhelp32Snapshot(2, 0); if (snap == new IntPtr(-1)) return 0;
                try { var e = new PROCESSENTRY32(); e.dwSize = (uint)Marshal.SizeOf(typeof(PROCESSENTRY32)); if (Process32First(snap, ref e)) do { parent[(int)e.th32ProcessID] = (int)e.th32ParentProcessID; } while (Process32Next(snap, ref e)); }
                finally { CloseHandle(snap); }
                int pid = Process.GetCurrentProcess().Id;
                for (int i = 0; i < 14; i++)
                {
                    int pp; if (!parent.TryGetValue(pid, out pp) || pp == 0 || pp == pid) break; pid = pp;
                    try { var h = Process.GetProcessById(pid).MainWindowHandle; if (h != IntPtr.Zero) return h.ToInt64(); } catch { }
                }
            }
            catch { }
            return 0;
        }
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
        [StructLayout(LayoutKind.Sequential)] public struct ICONINFO { public bool fIcon; public int xHotspot, yHotspot; public IntPtr hbmMask, hbmColor; }
        [DllImport("user32.dll")] public static extern IntPtr CreateIconIndirect(ref ICONINFO info);
        [DllImport("user32.dll")] public static extern bool GetIconInfo(IntPtr hIcon, ref ICONINFO info);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr hIcon);
        // a real mouse cursor (with its hot spot) from a picture with transparency
        [DllImport("shell32.dll")] public static extern int SHQueryUserNotificationState(out int state);
        // Windows says a full-screen app (game, video, presentation) is in front
        public static bool FullScreenApp() { int st; try { if (SHQueryUserNotificationState(out st) != 0) return false; } catch { return false; } return st == 2 || st == 3 || st == 4 || st == 7; }
        public static long IdleMs() { var li = new LASTINPUTINFO(); li.cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO)); return GetLastInputInfo(ref li) ? (uint)Environment.TickCount - li.dwTime : 0; }
        public static Cursor MakeCursor(Bitmap bmp, int hx, int hy)
        {
            IntPtr icon = bmp.GetHicon(); var ii = new ICONINFO(); GetIconInfo(icon, ref ii);
            ii.fIcon = false; ii.xHotspot = hx; ii.yHotspot = hy;
            IntPtr cur = CreateIconIndirect(ref ii);
            DeleteObject(ii.hbmMask); DeleteObject(ii.hbmColor); DestroyIcon(icon);
            return new Cursor(cur);
        }
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT r);
        [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr hWnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder sb, int max);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr hWnd, int index);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr hWnd, int index, int value);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out RECT r, int size);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out int v, int size);
        [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
        // visible bounds of a top-level window (without the invisible resize borders)
        public static bool VisibleRect(IntPtr h, out Rectangle rc)
        {
            RECT r;
            if (DwmGetWindowAttribute(h, 9, out r, Marshal.SizeOf(typeof(RECT))) != 0 && !GetWindowRect(h, out r)) { rc = Rectangle.Empty; return false; }
            rc = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom); return true;
        }
        public static bool Cloaked(IntPtr h) { int v; return DwmGetWindowAttribute(h, 14, out v, 4) == 0 && v != 0; }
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
        public Bitmap[] Sheets, Comps;
        public Bitmap Over, HatSheet;
        public int FW, FH, Cols;
        public Dictionary<string, int> Frames = new Dictionary<string, int>();
        public Dictionary<string, Rectangle> Overlays = new Dictionary<string, Rectangle>();
        public Dictionary<string, Rectangle> Hats = new Dictionary<string, Rectangle>();
        public Dictionary<string, string> HatNames = new Dictionary<string, string>();
        public List<string> HatOrder = new List<string>();
        public Point Mouth, HatAt;
        public Dictionary<string, int> Shifts = new Dictionary<string, int>();
        public Bitmap Base; Bitmap[] original; public int[] ShiftByIndex = new int[0];
        // mouse cursors: open hand (something you can take or pet), closed hand (holding it)
        Cursor openHand, grabHand;
        public Cursor OpenHand { get { if (openHand == null) openHand = HandCursor("cur_open"); return openHand; } }
        public Cursor GrabHand { get { if (grabHand == null) grabHand = HandCursor("cur_grab"); return grabHand; } }
        Cursor HandCursor(string key)
        {
            try { using (var b = OverlayBitmap(key, 2, false)) using (var c = new Bitmap(32, 32, System.Drawing.Imaging.PixelFormat.Format32bppArgb)) { using (var g = Graphics.FromImage(c)) g.DrawImage(b, -2, -2); return Native.MakeCursor(c, 14, 15); } }
            catch { return Cursors.Hand; }
        }

        public Sprites()
        {
            var asm = Assembly.GetExecutingAssembly();
            string json;
            using (var sr = new StreamReader(asm.GetManifestResourceStream("manifest.json"))) json = sr.ReadToEnd();
            var m = (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(json);
            int heats = Convert.ToInt32(m["heats"]);
            Sheets = new Bitmap[heats];
            for (int i = 0; i < heats; i++) Sheets[i] = new Bitmap(asm.GetManifestResourceStream("sheet" + i + ".png"));
            int comps = Convert.ToInt32(m["companions"]);
            Comps = new Bitmap[comps];
            for (int i = 0; i < comps; i++) Comps[i] = new Bitmap(asm.GetManifestResourceStream("comp" + i + ".png"));
            Over = new Bitmap(asm.GetManifestResourceStream("overlays.png"));
            HatSheet = new Bitmap(asm.GetManifestResourceStream("hats.png"));
            FW = Convert.ToInt32(m["frameW"]); FH = Convert.ToInt32(m["frameH"]); Cols = Convert.ToInt32(m["cols"]);
            foreach (var kv in (Dictionary<string, object>)m["frames"]) Frames[kv.Key] = Convert.ToInt32(kv.Value);
            foreach (var kv in (Dictionary<string, object>)m["overlays"])
            {
                var a = (object[])kv.Value;
                Overlays[kv.Key] = new Rectangle(Convert.ToInt32(a[0]), Convert.ToInt32(a[1]), Convert.ToInt32(a[2]), Convert.ToInt32(a[3]));
            }
            foreach (var kv in (Dictionary<string, object>)m["hats"])
            {
                var a = (object[])kv.Value;
                Hats[kv.Key] = new Rectangle(Convert.ToInt32(a[0]), Convert.ToInt32(a[1]), Convert.ToInt32(a[2]), Convert.ToInt32(a[3]));
                HatNames[kv.Key] = Convert.ToString(a[4]);
                HatOrder.Add(kv.Key);
            }
            foreach (var kv in (Dictionary<string, object>)m["shifts"]) Shifts[kv.Key] = Convert.ToInt32(kv.Value);
            var ho = (object[])m["hatAt"]; HatAt = new Point(Convert.ToInt32(ho[0]), Convert.ToInt32(ho[1]));
            original = Sheets; Base = Sheets[0];
            ShiftByIndex = new int[Frames.Count + 1];
            foreach (var kv in Frames) { int sh; if (Shifts.TryGetValue(kv.Key, out sh) && kv.Value < ShiftByIndex.Length) ShiftByIndex[kv.Value] = sh; }
            if (m.ContainsKey("stages"))
            {   // the 9 ages: mouth and hat position of each
                var st = (Dictionary<string, object>)m["stages"];
                var mouths = (object[])st["mouth"]; var hats = (object[])st["hatY"];
                if (st.ContainsKey("ex")) { var a1 = (object[])st["ex"]; var a2 = (object[])st["eyesY"]; var a3 = (object[])st["eyeR"]; StageEyeX = new double[a1.Length]; StageEyeY = new double[a1.Length]; StageEyeR = new double[a1.Length]; for (int i = 0; i < a1.Length; i++) { StageEyeX[i] = Convert.ToDouble(a1[i]); StageEyeY[i] = Convert.ToDouble(a2[i]); StageEyeR[i] = Convert.ToDouble(a3[i]); } }
                StageMouth = new Point[mouths.Length]; StageHatY = new int[hats.Length];
                for (int i = 0; i < mouths.Length; i++) { var a = (object[])mouths[i]; StageMouth[i] = new Point(Convert.ToInt32(a[0]), Convert.ToInt32(a[1])); StageHatY[i] = Convert.ToInt32(hats[i]); }
            }
            var mo = (object[])m["mouth"];
            Mouth = new Point(Convert.ToInt32(mo[0]), Convert.ToInt32(mo[1]));
        }
        // recolour the frog with the chosen look (skin, pattern, eyes, belly); the default look keeps the original sheets
        public Point[] StageMouth = new Point[0]; public int[] StageHatY = new int[0];
        public double[] StageEyeX = { 9 }, StageEyeY = { 13 }, StageEyeR = { 4.6 };
        public int Stage = 4;                       // age shown (4 = adult)
        Dictionary<string, Bitmap[]> lookCache = new Dictionary<string, Bitmap[]>();
        Dictionary<int, Bitmap> stageBase = new Dictionary<int, Bitmap>();
        // green sheet of an age (the adult one is sheet0)
        public Bitmap StageBase(int s)
        {
            if (s == 4 || s < 0 || s > 8) return Base;
            Bitmap b; if (stageBase.TryGetValue(s, out b)) return b;
            try { b = new Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("stage" + s + ".png")); } catch { b = Base; }
            stageBase[s] = b; return b;
        }
        public void ApplyLook(Pet p) { ApplyLook(p, Stage); }
        public void ApplyLook(Pet p, int stage)
        {
            Stage = Math.Max(0, Math.Min(8, stage));
            bool def = Stage == 4 && (p == null || (p.Skin == 0 && p.Pattern == 0 && p.Eyes == 0 && p.Belly == 0));
            var old = Sheets;
            if (def) Sheets = original;
            else
            {   // built once per age and look (switching back and forth stays instant, e.g. while she evolves)
                string key = Stage + "|" + (p == null ? "" : p.Skin + "," + p.Pattern + "," + p.PatternColor + "," + p.Eyes + "," + p.Belly);
                string look = key.Substring(key.IndexOf('|'));
                foreach (var k in new List<string>(lookCache.Keys)) if (!k.EndsWith(look)) { foreach (var b in lookCache[k]) b.Dispose(); lookCache.Remove(k); }
                Bitmap[] built; if (!lookCache.TryGetValue(key, out built)) { built = Looks.Build(StageBase(Stage), p ?? new Pet(), FW, FH, Cols, ShiftByIndex, original.Length, Stage); lookCache[key] = built; }
                Sheets = built;
            }
            if (Stage < StageMouth.Length) { Mouth = StageMouth[Stage]; HatAt = new Point(HatAt.X, StageHatY[Stage]); }
        }
        // one overlay sprite scaled up (and mirrored), for the toy windows
        public Bitmap OverlayBitmap(string key, int scale, bool flip)
        {
            Rectangle r = Overlays[key];
            var b = new Bitmap(r.Width * scale, r.Height * scale, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor; g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                g.DrawImage(Over, new Rectangle(0, 0, b.Width, b.Height), r, GraphicsUnit.Pixel);
            }
            if (flip) b.RotateFlip(RotateFlipType.RotateNoneFlipX);
            return b;
        }
        public Rectangle FrameRect(string name)
        {
            int i;
            if (!Frames.TryGetValue(name, out i)) i = Frames["idle_0_0_0"];
            return new Rectangle((i % Cols) * FW, (i / Cols) * FH, FW, FH);
        }
        // hat chosen by the user, or the seasonal one ("auto"), or none
        public static string ResolveHat(string choice)
        {
            if (string.IsNullOrEmpty(choice) || choice == "none") return null;
            if (choice != "auto") return choice;
            var d = DateTime.Now;
            if (d.Month == 12) return "santa";
            if (d.Month == 10) return "witch";
            if (d.Month == 1 && d.Day <= 7) return "party";
            if (d.Month == 7 || d.Month == 8) return "straw";
            return null;
        }
    }

    // ------------------------------------------------------------------ claude state (from hook files)
    class SessionInfo { public string Id, Cwd, Event, Tool; public long T, PromptAt, FailAt, TestOkAt, TestFailAt, Win; }

    class ClaudeState
    {
        public bool Busy, Attention;
        public long BusySinceMs, LastStopMs, LastStopPromptAt, LastFailMs, LastPromptMs, LastToolT, LastTestOkMs, LastTestFailMs;
        public string Tool;
        public long AttentionWin, LastWin; long attT, lastWinT;

        public static string ProjectKey(string cwd) { return (cwd ?? "").Replace('\\', '/').TrimEnd('/').ToLowerInvariant(); }
        public static string ProjectName(string key) { int i = key.LastIndexOf('/'); string n = i >= 0 ? key.Substring(i + 1) : key; return n.Length == 0 ? "Projet" : n; }

        public static List<SessionInfo> ReadAll()
        {
            var list = new List<SessionInfo>();
            var js = new JavaScriptSerializer();
            string[] files;
            try { files = Directory.GetFiles(Program.SessionsDir, "*.json"); } catch { return list; }
            foreach (string f in files)
            {
                try
                {
                    if ((DateTime.UtcNow - File.GetLastWriteTimeUtc(f)).TotalHours > 24) { File.Delete(f); continue; }
                    var d = js.DeserializeObject(File.ReadAllText(f)) as Dictionary<string, object>;
                    if (d == null) continue;
                    var s = new SessionInfo();
                    s.Id = Path.GetFileNameWithoutExtension(f);
                    s.Event = d.ContainsKey("event") ? Convert.ToString(d["event"]) : "";
                    s.Tool = d.ContainsKey("tool") ? Convert.ToString(d["tool"]) : "";
                    s.Cwd = ProjectKey(d.ContainsKey("root") ? Convert.ToString(d["root"]) : (d.ContainsKey("cwd") ? Convert.ToString(d["cwd"]) : ""));
                    s.T = Hook.ToLong(d, "t"); s.PromptAt = Hook.ToLong(d, "promptAt"); s.FailAt = Hook.ToLong(d, "failAt");
                    s.TestOkAt = Hook.ToLong(d, "testOkAt"); s.TestFailAt = Hook.ToLong(d, "testFailAt"); s.Win = Hook.ToLong(d, "win");
                    list.Add(s);
                }
                catch { }
            }
            return list;
        }

        // projects seen in the last hours, most recent first
        public static List<KeyValuePair<string, long>> RecentProjects(int max)
        {
            var best = new Dictionary<string, long>();
            long now = Program.NowMs();
            foreach (var s in ReadAll())
            {
                if (s.Cwd.Length == 0 || now - s.T > 6L * 3600 * 1000) continue;
                long v; if (!best.TryGetValue(s.Cwd, out v) || s.T > v) best[s.Cwd] = s.T;
            }
            var l = new List<KeyValuePair<string, long>>(best);
            l.Sort((a, b) => b.Value.CompareTo(a.Value));
            if (l.Count > max) l.RemoveRange(max, l.Count - max);
            return l;
        }

        public void Refresh(Func<string, bool> include)
        {
            Busy = false; Attention = false; BusySinceMs = 0; LastStopMs = 0; LastStopPromptAt = 0; LastFailMs = 0; LastPromptMs = 0; LastToolT = 0; Tool = null; LastTestOkMs = 0; LastTestFailMs = 0;
            AttentionWin = 0; LastWin = 0; attT = 0; lastWinT = 0;
            long now = Program.NowMs();
            foreach (var s in ReadAll())
            {
                if (include != null && !include(s.Cwd)) continue;
                bool fresh = now - s.T < 10 * 60 * 1000;
                string ev = s.Event;
                if (fresh && (ev == "UserPromptSubmit" || ev == "PreToolUse" || ev == "PostToolUse" || ev == "PostToolUseFailure" || ev == "SubagentStop" || ev == "PreCompact"))
                {
                    Busy = true;
                    long since = s.PromptAt > 0 ? s.PromptAt : s.T;
                    if (BusySinceMs == 0 || since < BusySinceMs) BusySinceMs = since;
                    if (ev == "PreToolUse" && s.T > LastToolT) { LastToolT = s.T; Tool = s.Tool; }
                }
                if (fresh && ev == "Notification") { Attention = true; if (s.Win != 0 && s.T >= attT) { attT = s.T; AttentionWin = s.Win; } }
                if (s.Win != 0 && s.T > lastWinT) { lastWinT = s.T; LastWin = s.Win; }
                if (ev == "Stop" && s.T > LastStopMs) { LastStopMs = s.T; LastStopPromptAt = s.PromptAt; }
                if (s.FailAt > LastFailMs) LastFailMs = s.FailAt;
                if (s.TestOkAt > LastTestOkMs) LastTestOkMs = s.TestOkAt;
                if (s.TestFailAt > LastTestFailMs) LastTestFailMs = s.TestFailAt;
                if (s.PromptAt > LastPromptMs) LastPromptMs = s.PromptAt;
            }
        }
    }

    // ------------------------------------------------------------------ microphone in use? (Windows Core Audio sessions)
    static class Mic
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator { }
        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IMMDeviceCollection devices);
            [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
        }
        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceCollection
        {
            [PreserveSig] int GetCount(out int count);
            [PreserveSig] int Item(int index, out IMMDevice device);
        }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        }
        [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioSessionManager2
        {
            [PreserveSig] int GetAudioSessionControl(IntPtr a, int b, out IntPtr c);
            [PreserveSig] int GetSimpleAudioVolume(IntPtr a, int b, out IntPtr c);
            [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator e);
        }
        [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioSessionEnumerator
        {
            [PreserveSig] int GetCount(out int count);
            [PreserveSig] int GetSession(int index, out IAudioSessionControl2 session);
        }
        [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioSessionControl2
        {
            [PreserveSig] int GetState(out int state);
            [PreserveSig] int GetDisplayName(out IntPtr name);
            [PreserveSig] int SetDisplayName(IntPtr a, IntPtr b);
            [PreserveSig] int GetIconPath(out IntPtr p);
            [PreserveSig] int SetIconPath(IntPtr a, IntPtr b);
            [PreserveSig] int GetGroupingParam(out Guid g);
            [PreserveSig] int SetGroupingParam(IntPtr a, IntPtr b);
            [PreserveSig] int RegisterAudioSessionNotification(IntPtr a);
            [PreserveSig] int UnregisterAudioSessionNotification(IntPtr a);
            [PreserveSig] int GetSessionIdentifier(out IntPtr s);
            [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr s);
            [PreserveSig] int GetProcessId(out uint pid);
        }

        [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioMeterInformation { [PreserveSig] int GetPeakValue(out float peak); }
        static IAudioMeterInformation meter;
        // current peak level (0..1) of what the speakers play
        public static float OutputPeak()
        {
            try
            {
                if (meter == null)
                {
                    var en = (IMMDeviceEnumerator)new MMDeviceEnumerator();
                    IMMDevice dev; if (en.GetDefaultAudioEndpoint(0 /*render*/, 1 /*multimedia*/, out dev) != 0 || dev == null) return 0;
                    Guid iid = typeof(IAudioMeterInformation).GUID; object o;
                    if (dev.Activate(ref iid, 23, IntPtr.Zero, out o) != 0 || o == null) return 0;
                    meter = (IAudioMeterInformation)o;
                }
                float p; if (meter.GetPeakValue(out p) != 0) { meter = null; return 0; }
                return p;
            }
            catch { meter = null; return 0; }
        }

        // returns 0 = mic idle, 1 = in use by some app, 2 = in use by Claude
        public static int State()
        {
            int result = 0;
            IMMDeviceEnumerator en = null; IMMDeviceCollection col = null;
            try
            {
                en = (IMMDeviceEnumerator)new MMDeviceEnumerator();
                if (en.EnumAudioEndpoints(1 /*capture*/, 1 /*active*/, out col) != 0 || col == null) return 0;
                int n; col.GetCount(out n);
                Guid iid = typeof(IAudioSessionManager2).GUID;
                for (int i = 0; i < n; i++)
                {
                    IMMDevice dev = null; object o = null; IAudioSessionEnumerator se = null;
                    try
                    {
                        if (col.Item(i, out dev) != 0 || dev == null) continue;
                        if (dev.Activate(ref iid, 23 /*CLSCTX_ALL*/, IntPtr.Zero, out o) != 0 || o == null) continue;
                        var mgr = (IAudioSessionManager2)o;
                        if (mgr.GetSessionEnumerator(out se) != 0 || se == null) continue;
                        int sc; se.GetCount(out sc);
                        for (int k = 0; k < sc; k++)
                        {
                            IAudioSessionControl2 s = null;
                            try
                            {
                                if (se.GetSession(k, out s) != 0 || s == null) continue;
                                int st; s.GetState(out st);
                                if (st != 1) continue;                      // AudioSessionStateActive
                                result = Math.Max(result, 1);
                                uint pid; s.GetProcessId(out pid);
                                try { if (string.Equals(Process.GetProcessById((int)pid).ProcessName, "claude", StringComparison.OrdinalIgnoreCase)) result = 2; } catch { }
                            }
                            finally { if (s != null) Marshal.ReleaseComObject(s); }
                        }
                    }
                    catch { }
                    finally
                    {
                        if (se != null) Marshal.ReleaseComObject(se);
                        if (o != null) Marshal.ReleaseComObject(o);
                        if (dev != null) Marshal.ReleaseComObject(dev);
                    }
                }
            }
            catch { }
            finally
            {
                if (col != null) Marshal.ReleaseComObject(col);
                if (en != null) Marshal.ReleaseComObject(en);
            }
            return result;
        }
    }

    // ------------------------------------------------------------------ "is the user talking to Claude?"
    // Typing: the last-input time changes while the cursor did not move and no mouse button is down,
    // and the foreground window belongs to Claude. Voice: an active microphone capture session.
    // Nothing is recorded: only timestamps / "is the mic open" are looked at.
    class Listener
    {
        uint lastInputTick; Point lastCur; IntPtr lastFg; bool fgIsClaude;
        long nextFgCheck, nextMicCheck;
        public long LastKeyMs;
        public bool MicActive, MicByClaude;
        public float OutputPeak; long nextPeak;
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
            if (now > nextPeak) { nextPeak = now + 100; OutputPeak = Mic.OutputPeak(); }
            if (now > nextMicCheck)
            {
                nextMicCheck = now + 500;
                int st = Mic.State();
                MicActive = st > 0; MicByClaude = st == 2;
            }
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
        // wipe the last picture so the next Show() never flashes an old tongue
        public void Clear() { using (var b = new Bitmap(1, 1, PixelFormat.Format32bppArgb)) Native.Present(this, b, Left, Top); }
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
        public void Draw(Sprites spr, string kind, int cx, int cy, int scale, bool flip = false)
        {
            Rectangle r = spr.Overlays[kind];
            using (var bmp = new Bitmap(r.Width * scale, r.Height * scale, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(spr.Over, new Rectangle(0, 0, bmp.Width, bmp.Height), r, GraphicsUnit.Pixel);
                if (flip) bmp.RotateFlip(RotateFlipType.RotateNoneFlipX);
                Native.Present(this, bmp, cx - bmp.Width / 2, cy - bmp.Height / 2);
            }
        }
    }

}
