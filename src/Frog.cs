// The frog window: physics, behaviour and rendering. One main frog ("Pistache"), plus optional
// companion frogs, each one bound to a Claude Code project.
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace Pistache
{
    class FrogForm : Form
    {
        // sprite canvas (in sprite pixels): frog 40x40, room above for hats / bubbles and around for rotations
        const int CW = 60, CH = 72, FX = 10, FY = 22;
        const double ANNOY_AT = 950, ATTACK_AT = 1800;   // ~2-3 shakes very close, a few more for the tongue
        static readonly string[] CompNames = { "bleue", "rose", "dorée", "violette" };

        public static readonly List<FrogForm> All = new List<FrogForm>();
        public static Sprites SharedSprites;
        public static Settings SharedSettings;

        public Sprites Spr;
        public Settings S;
        public Icon AppIcon;
        public readonly string Project;          // null = main frog (all other sessions)
        public readonly int Color = -1;          // companion colour index
        public bool IsCompanion { get { return Project != null; } }
        public string ProjectName { get { return Project == null ? "Pistache" : ClaudeState.ProjectName(Project); } }

        ClaudeState claude = new ClaudeState();
        Listener listener = new Listener();
        Tray tray;
        System.Windows.Forms.Timer timer;
        TongueForm tongue;
        FlyForm flyForm;
        Random rnd = new Random();
        int scale = 3;
        bool allowShow, firstTick = true, leaving;

        // physics (screen pixels, top-left of window)
        double px, py, vx, vy, fallTopY, throwSpeed, impactVy, dragSpeed;
        double angle, omega, rollTarget;
        double defY, defYv, defX, defXv; int wallSide = 1;
        bool dragging, mouseDown, grounded, thrown = true, startupDrop = true, rolling;
        Point downScreen, dragOffset;
        long downAt;
        Queue<KeyValuePair<long, Point>> dragTrail = new Queue<KeyValuePair<long, Point>>();
        // platform: the top edge of another window she is sitting on
        IntPtr platform; Rectangle platformRect; long nextWinScan;
        List<KeyValuePair<IntPtr, Rectangle>> windows = new List<KeyValuePair<IntPtr, Rectangle>>();

        // behaviour
        string mode = "idle";
        long modeSince, lastTick, lastRefresh;
        long nextBlink, blinkUntil, nextPeek, peekUntil, landUntil, grumpyUntil, angryUntil, panicUntil, joyUntil, happyUntil, gulpUntil, nextHop, danceUntil, doneUntil;
        long lastActivity, lastStopSeen, lastFailSeen, lastPromptSeen, lastKeySeen, nextLetter, nextNote;
        double agitation, redness;
        bool cooling, forceSleep, eating;
        double gape, gapeTarget; long dropAt, swallowUntil, chompUntil; Point dropPt;   // feeding a file
        bool lbDown, lbDragging; Point lbDownPos;                                            // something is being dragged on screen?
        long attackCooldownUntil;
        Point lastCursor;
        // belly rub / laugh / somersault
        double rubTime; long lastRubMove, nextHeart, laughUntil, laughStart, nextHa, nextDrop, nextConfetti;
        bool flipping; long flipStart; int flipDir;
        // tongue
        int tonguePhase; long tongueT; Point tongueTarget, tipPos; bool tongueForFly;
        // fly
        bool flyActive, flyCaught, flyLeaving; double flyX, flyY, flyVX, flyVY; long flySpawn, nextFlyAt;
        List<Particle> parts = new List<Particle>();
        // render cache
        string lastKey = ""; int lastX = int.MinValue, lastY = int.MinValue;
        bool hover;
        // dev tool overrides
        string devMode, devFrame; long devUntil, devFrameUntil;
        List<KeyValuePair<long, string>> devQueue = new List<KeyValuePair<long, string>>();
        // newer behaviours
        long cryUntil, clapUntil, seasickUntil, lastLoudStart, lastLoudEnd, nextBatteryCheck, nextFullCheck, lastTestOkSeen, lastTestFailSeen, dragStartAt;
        bool batteryLow, music, hiddenFull;
        double shake;
        // hanging from the tongue
        int hangPhase; long hangT; Point anchor; double ropeLen, hvx, hvy; IntPtr anchorWin;

        class Particle { public string Kind; public double X, Y, VX, VY, Grav; public long Until; }

        public FrogForm() : this(null, -1) { }
        public FrogForm(string project, int color)
        {
            Project = project; Color = color;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            Text = "Pistache";
            if (SharedSprites == null) SharedSprites = new Sprites();
            if (SharedSettings == null) SharedSettings = Settings.Load();
            Spr = SharedSprites; S = SharedSettings;
            try { AppIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            scale = S.Scale;
            allowShow = IsCompanion || S.Enabled;
            Size = new Size(CW * scale, CH * scale);
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            if (IsCompanion)
            {
                var main = All.Count > 0 ? All[0] : null;
                px = (main != null ? main.px : wa.Right - Width) - (All.Count) * 26 * scale;
                if (px < wa.Left) px = wa.Left + 10;
            }
            else
            {
                px = S.X;
                if (px == 0 || px < wa.Left - Width || px > wa.Right) px = wa.Right - Width - 6;
            }
            py = GroundY(wa) - 400; fallTopY = GroundY(wa);
            long now = Program.NowMs();
            modeSince = now; lastActivity = now; nextBlink = now + 2000; lastTick = now;
            nextFlyAt = now + 25000 + rnd.Next(20000);
            lastCursor = Cursor.Position;
            claude.Refresh(null); lastStopSeen = claude.LastStopMs; lastFailSeen = claude.LastFailMs; lastPromptSeen = claude.LastPromptMs;
            if (!IsCompanion) tray = new Tray(this);
            AllowDrop = true;
            All.Add(this);
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 10;
            timer.Tick += delegate { Tick(); };
            timer.Start();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOPMOST;
                return cp;
            }
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override void SetVisibleCore(bool value) { base.SetVisibleCore(allowShow && value); }

        // ---------------------------------------------------------- public API (tray, menu, settings)
        public static FrogForm Main { get { foreach (var f in All) if (!f.IsCompanion) return f; return null; } }
        public bool Active { get { return allowShow; } }
        public bool Sleeping { get { return mode == "sleep"; } }
        public void SetActive(bool on)
        {
            if (on == allowShow) return;
            allowShow = on; S.Enabled = on; S.Save();
            if (on)
            {
                Rectangle wa = WorkArea();
                platform = IntPtr.Zero;
                py = GroundY(wa) - 300; fallTopY = GroundY(wa); vy = 0; vx = 0; grounded = false; thrown = true; startupDrop = true;
                lastActivity = Program.NowMs(); lastKey = "";
                Show(); timer.Start();
            }
            else
            {
                timer.Stop(); Cursor.Clip = Rectangle.Empty;
                if (tongue != null) tongue.Hide();
                if (flyActive) EndFly(Program.NowMs());
                tonguePhase = 0;
                Hide();
            }
        }
        public void ToggleSleep() { if (forceSleep || mode == "sleep") Wake(); else { forceSleep = true; } }
        public void CallFly() { if (S.Flies) nextFlyAt = 0; }
        public void ResetPosition()
        {
            if (!allowShow) SetActive(true);
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            platform = IntPtr.Zero;
            px = wa.Right - Width - 6; py = GroundY(wa) - 300; fallTopY = GroundY(wa); vy = 0; vx = 0; omega = 0; angle = 0; rolling = false; grounded = false; thrown = true;
        }
        public void Quit() { foreach (var f in All.ToArray()) if (f.IsCompanion) f.Close(); SaveSettings(); Cursor.Clip = Rectangle.Empty; if (tray != null) tray.Dispose(); Application.Exit(); }
        public void DisposeTray() { timer.Stop(); if (tray != null) tray.Dispose(); }
        public void ShowSettings() { var m = Main; if (m != null && m.tray != null) m.tray.ShowSettings(); }
        public void ShowHats() { var m = Main; if (m != null && m.tray != null) m.tray.ShowHats(); }
        public void ShowWorkshop() { var m = Main; if (m != null && m.tray != null) m.tray.ShowWorkshop(); }
        public void DevShowFrame(string f) { devFrame = f; devFrameUntil = Program.NowMs() + 4000; lastKey = ""; }
        // animation workshop: trigger any behaviour for a few seconds
        public void DevTrigger(string k)
        {
            long now = Program.NowMs(); Wake(); devUntil = 0; devFrameUntil = 0;
            Action<string, long> dev = delegate (string m, long ms) { devMode = m; devUntil = now + ms; };
            switch (k)
            {
                case "think": dev("think", 6000); break;
                case "intense": dev("intense", 6000); break;
                case "done": joyUntil = now + 8000; doneUntil = now + 2500; nextHop = 0; break;
                case "victory": danceUntil = now + 4500; doneUntil = now + 4500; break;
                case "knock": dev("knock", 5000); break;
                case "fail": panicUntil = now + 1800; nextHop = 0; break;
                case "testfail": cryUntil = now + 3000; break;
                case "testok": clapUntil = now + 2500; nextHop = 0; break;
                case "listen": dev("listen", 5000); break;
                case "voice": dev("voice", 5000); break;
                case "sleep": forceSleep = true; break;
                case "love": dev("love", 3500); break;
                case "laugh": laughUntil = now + 3000; break;
                case "salto": if (grounded) { flipping = true; flipStart = now; flipDir = rnd.Next(2) == 0 ? -1 : 1; platform = IntPtr.Zero; vy = -760; vx = flipDir * 300; grounded = false; py -= 1; laughUntil = now + 5000; } break;
                case "annoyed": dev("annoyed", 3500); break;
                case "angry": angryUntil = now + 4500; break;
                case "grumpy": grumpyUntil = now + 2000; break;
                case "panic": panicUntil = now + 2500; nextHop = 0; break;
                case "seasick": seasickUntil = now + 4000; break;
                case "battery": dev("battery", 5000); break;
                case "music": dev("music", 6000); break;
                case "eat": dev("eat", 5000); break;
                case "gulp": dropAt = now; dropPt = new Point(CenterX + 20 * scale, (int)py + 20 * scale); swallowUntil = now + 170; chompUntil = now + 420; gulpUntil = now + 900; happyUntil = now + 2700; break;
                case "fly": CallFly(); break;
                case "drop": platform = IntPtr.Zero; py -= 300; fallTopY = py; vy = 0; vx = 0; grounded = false; thrown = true; impactVy = 0; throwSpeed = 0; break;
                case "hang": if (hangPhase == 0) StartHang(now); break;
                case "tongue": if (tonguePhase == 0) StartTongue(Cursor.Position, false, now); break;
                case "idle": cryUntil = clapUntil = seasickUntil = panicUntil = angryUntil = grumpyUntil = laughUntil = joyUntil = doneUntil = danceUntil = happyUntil = 0; forceSleep = false; agitation = 0; redness = 0; cooling = false; break;
            }
        }
        public void SetScale(int s)
        {
            foreach (var f in All) f.ApplyScale(s);
            SaveSettings();
        }
        void ApplyScale(int s)
        {
            double cx = px + Width / 2.0, bottom = py + Height;
            scale = s; Size = new Size(CW * scale, CH * scale);
            px = cx - Width / 2.0; py = bottom - Height; lastKey = "";
        }
        public void Redraw() { lastKey = ""; }

        public string Status
        {
            get { return (IsCompanion ? "Grenouille " + CompNames[Math.Max(0, Color)] + " · " + ProjectName : StatusText); }
        }

        public string PortraitFrame
        {
            get
            {
                switch (mode)
                {
                    case "sleep": return "sleep_0";
                    case "joy": case "love": case "laugh": case "dance": return "happy_0";
                    case "think": case "intense": return "think_0";
                    case "listen": return "listenL_0_0_0";
                    case "annoyed": case "angry": case "cool": case "grumpy": return "annoyed_0_0_0";
                    default: return "idle_0_0_0";
                }
            }
        }
        public string StatusText
        {
            get
            {
                if (!allowShow) return "Cachée";
                switch (mode)
                {
                    case "sleep": return "Fait dodo… zzz";
                    case "think": return "Réfléchit avec Claude…";
                    case "intense": return "Réfléchit très fort !";
                    case "listen": return "T'écoute attentivement";
                    case "alert": case "knock": return "Toc toc ! Claude t'attend";
                    case "cry": return "Les tests ont raté…";
                    case "clap": return "Tests réussis, bravo !";
                    case "seasick": return "A le mal de mer";
                    case "battery": return "Batterie faible… fatiguée";
                    case "music": return "Danse sur ta musique";
                    case "hang": return "Accrochée par la langue";
                    case "joy": return "Claude a fini, youpi !";
                    case "dance": return "Danse de la victoire !";
                    case "love": return "Adore les gratouilles";
                    case "laugh": return "Morte de rire";
                    case "eat": case "gulp": case "swallow": case "chomp": return "Miam !";
                    case "annoyed": case "angry": case "grumpy": case "cool": case "attack": return "Un peu fâchée…";
                    case "panic": return "Panique !";
                    case "drag": case "fall": case "roll": return "Au secours !";
                    default: return platform != IntPtr.Zero ? "Perchée sur une fenêtre" : "Tranquille";
                }
            }
        }

        void SaveSettings() { if (IsCompanion) return; S.Scale = scale; S.X = (int)px; S.Save(); }

        // ---------------------------------------------------------- geometry helpers
        int FeetOffset { get { return (FY + 38) * scale; } }
        int TaskbarGround(Rectangle wa) { return wa.Bottom - FeetOffset; }
        int GroundY(Rectangle wa) { return platform != IntPtr.Zero ? platformRect.Top - FeetOffset : TaskbarGround(wa); }
        Rectangle WorkArea() { return Screen.FromPoint(new Point((int)px + Width / 2, (int)py + (FY + 20) * scale)).WorkingArea; }
        int CenterX { get { return (int)px + (FX + 20) * scale; } }
        Point EyesScreen() { return new Point((int)px + (FX + 20) * scale, (int)py + (FY + 13) * scale); }
        Point MouthScreen() { return new Point((int)px + (FX + Spr.Mouth.X) * scale, (int)py + (FY + Spr.Mouth.Y) * scale); }
        Rectangle FrogScreenRect() { return new Rectangle((int)px + (FX + 4) * scale, (int)py + (FY + 6) * scale, 32 * scale, 32 * scale); }
        Rectangle BellyScreenRect() { return new Rectangle((int)px + (FX + 11) * scale, (int)py + (FY + 22) * scale, 18 * scale, 16 * scale); }
        void Wake() { forceSleep = false; lastActivity = Program.NowMs(); }
        static double Distance(Point a, Point b) { return Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2)); }
        static double Clamp(double v, double a, double b) { return v < a ? a : (v > b ? b : v); }
        static Point Lerp(Point a, Point b, double k) { return new Point((int)(a.X + (b.X - a.X) * k), (int)(a.Y + (b.Y - a.Y) * k)); }
        static double NormAngle(double a) { a %= 360; if (a > 180) a -= 360; if (a < -180) a += 360; return a; }
        void Hop(double v) { if (grounded && !dragging && !rolling) { vy = -v; grounded = false; py -= 1; } }

        public void OpenClaude()
        {
            try
            {
                foreach (var p in Process.GetProcessesByName("claude"))
                {
                    if (p.MainWindowHandle != IntPtr.Zero)
                    {
                        if (Native.IsIconic(p.MainWindowHandle)) Native.ShowWindow(p.MainWindowHandle, 9);
                        Native.SetForegroundWindow(p.MainWindowHandle);
                        return;
                    }
                }
                Process.Start("claude://");
            }
            catch { }
        }

        // ---------------------------------------------------------- feeding: drop a file on her -> attached in Claude
        protected override void OnDragEnter(DragEventArgs e)
        {
            base.OnDragEnter(e);
            if (e.Data.GetDataPresent(DataFormats.FileDrop)) { e.Effect = DragDropEffects.Copy; eating = true; gapeTarget = 0.2; Wake(); }
            else e.Effect = DragDropEffects.None;
        }
        protected override void OnDragOver(DragEventArgs e)
        {
            base.OnDragOver(e);
            if (!eating) return;
            e.Effect = DragDropEffects.Copy;
            // the closer the file gets to her mouth, the wider it opens
            double d = Distance(Cursor.Position, MouthScreen());
            gapeTarget = Clamp(1 - (d - 10 * scale) / (40 * scale), 0.15, 1);
        }
        protected override void OnDragLeave(EventArgs e) { base.OnDragLeave(e); eating = false; }
        protected override void OnDragDrop(DragEventArgs e)
        {
            base.OnDragDrop(e);
            eating = false;
            var files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files == null || files.Length == 0) return;
            long now = Program.NowMs();
            // gulp! the file flies into the mouth, she snaps it shut, cheeks puffed, and swallows
            dropAt = now; dropPt = Cursor.Position; swallowUntil = now + 170; chompUntil = now + 420; gulpUntil = now + 900; happyUntil = now + 900 + 1800; lastActivity = now;
            S.FilesEaten += files.Length; S.Save();
            var t = new System.Windows.Forms.Timer(); t.Interval = 950;
            t.Tick += delegate { t.Stop(); t.Dispose(); AttachToClaude(files); };
            t.Start();
        }
        void AttachToClaude(string[] files)
        {
            // Put the files on the clipboard, bring Claude to the front and paste: they become attachments
            // in the message box. Nothing is sent. The previous text on the clipboard is put back afterwards.
            string oldText = null;
            try { if (Clipboard.ContainsText()) oldText = Clipboard.GetText(); } catch { }
            try { var sc = new StringCollection(); sc.AddRange(files); Clipboard.SetFileDropList(sc); } catch { return; }
            bool running = false;
            foreach (var p in Process.GetProcessesByName("claude")) if (p.MainWindowHandle != IntPtr.Zero) running = true;
            OpenClaude();
            var t = new System.Windows.Forms.Timer(); t.Interval = running ? 450 : 4000;
            t.Tick += delegate
            {
                t.Stop(); t.Dispose();
                Native.keybd_event(0x11, 0, 0, UIntPtr.Zero); Native.keybd_event(0x56, 0, 0, UIntPtr.Zero);
                Native.keybd_event(0x56, 0, 2, UIntPtr.Zero); Native.keybd_event(0x11, 0, 2, UIntPtr.Zero);
                var r = new System.Windows.Forms.Timer(); r.Interval = 1500;
                r.Tick += delegate { r.Stop(); r.Dispose(); try { if (oldText != null) Clipboard.SetText(oldText); } catch { } };
                r.Start();
            };
            t.Start();
        }

        // ---------------------------------------------------------- mouse on the frog
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || tonguePhase > 0 || leaving) return;
            mouseDown = true; downScreen = Cursor.Position; downAt = Program.NowMs();
            dragOffset = new Point(Cursor.Position.X - (int)px, Cursor.Position.Y - (int)py);
            dragTrail.Clear();
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!mouseDown) return;
            Point cur = Cursor.Position;
            if (!dragging && (Math.Abs(cur.X - downScreen.X) > 4 || Math.Abs(cur.Y - downScreen.Y) > 4))
            { dragging = true; platform = IntPtr.Zero; flipping = false; rolling = false; angle = 0; omega = 0; Wake(); joyUntil = 0; danceUntil = 0; dragStartAt = Program.NowMs(); if (hangPhase > 0) EndHang(); }
            if (dragging)
            {
                px = cur.X - dragOffset.X; py = cur.Y - dragOffset.Y; vx = vy = 0;
                if (hangPhase >= 2) ConstrainToRope();
                long now = Program.NowMs();
                dragTrail.Enqueue(new KeyValuePair<long, Point>(now, cur));
                while (dragTrail.Count > 0 && now - dragTrail.Peek().Key > 80) dragTrail.Dequeue();
                lastX = (int)px; lastY = (int)py;
                Native.Move(this, lastX, lastY);
            }
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Right) { new RadialMenu(this, new Point(CenterX, (int)py + (FY + 8) * scale), scale).Open(); return; }
            if (e.Button != MouseButtons.Left || !mouseDown) return;
            mouseDown = false;
            long now = Program.NowMs();
            if (!dragging)
            {
                Wake();
                if (now - downAt < 600) { OpenClaude(); joyUntil = 0; danceUntil = 0; happyUntil = now + 1200; Hop(170); }
                return;
            }
            if (hangPhase > 0) { dragging = false; ReleaseHang(now); return; }
            dragging = false; grounded = false; thrown = true; fallTopY = py; impactVy = 0;
            if (dragTrail.Count >= 2)
            {
                var arr = dragTrail.ToArray();
                var a = arr[0]; var b = arr[arr.Length - 1];
                double dt = Math.Max(1, b.Key - a.Key) / 1000.0;
                vx = Clamp((b.Value.X - a.Value.X) / dt, -2500, 2500);
                vy = Clamp((b.Value.Y - a.Value.Y) / dt, -2500, 2500);
            }
            throwSpeed = Math.Sqrt(vx * vx + vy * vy);
            omega = Clamp(vx * 0.35, -900, 900);
            lastActivity = now; nextWinScan = 0;
        }

        // ---------------------------------------------------------- main loop
        void Tick()
        {
            long now = Program.NowMs();
            double dt = Math.Min(0.05, Math.Max(0.001, (now - lastTick) / 1000.0)); lastTick = now;
            Point cur = Cursor.Position;
            Rectangle wa = WorkArea();

            if (firstTick)
            {
                firstTick = false; if (!IsCompanion) { AutoUpdateCheck(); AutoConnect(); }
                // test mode: PISTACHE_DEVCMD="knock@1500;cry@7000;radial@12000" plays animations at given times
                string dc = Environment.GetEnvironmentVariable("PISTACHE_DEVCMD");
                if (!string.IsNullOrEmpty(dc)) foreach (string part in dc.Split(';')) { var kv = part.Split('@'); long at; if (kv.Length == 2 && long.TryParse(kv[1], out at)) devQueue.Add(new KeyValuePair<long, string>(now + at, kv[0])); }
            }
            for (int qi = devQueue.Count - 1; qi >= 0; qi--) if (now >= devQueue[qi].Key) { string c = devQueue[qi].Value; devQueue.RemoveAt(qi); if (c == "radial") new RadialMenu(this, new Point(CenterX, (int)py + (FY + 8) * scale), scale).Open(); else if (c == "settings") ShowSettings(); else if (c == "workshop") ShowWorkshop(); else DevTrigger(c); }

            // --- claude events
            if (now - lastRefresh > 400) { lastRefresh = now; claude.Refresh(null); }
            if (claude.LastStopMs > lastStopSeen)
            {
                lastStopSeen = claude.LastStopMs;
                if (now - lastStopSeen < 15000)
                {
                    joyUntil = now + 30000; doneUntil = now + 2500; nextHop = 0; lastActivity = now;   // one session finished: a short burst of joy, even if others still run
                    // a long task (over 5 minutes) deserves a victory dance with confetti
                    if (claude.LastStopPromptAt > 0 && lastStopSeen - claude.LastStopPromptAt > 5 * 60 * 1000) danceUntil = now + 4500;
                }
            }
            if (claude.LastPromptMs > lastPromptSeen) { lastPromptSeen = claude.LastPromptMs; joyUntil = 0; danceUntil = 0; }
            if (claude.LastFailMs > lastFailSeen) { lastFailSeen = claude.LastFailMs; if (now - lastFailSeen < 10000) { panicUntil = now + 1800; nextHop = 0; lastActivity = now; } }
            if (claude.LastTestFailMs > lastTestFailSeen) { lastTestFailSeen = claude.LastTestFailMs; if (now - lastTestFailSeen < 10000) { cryUntil = now + 3000; panicUntil = 0; lastActivity = now; } }
            if (claude.LastTestOkMs > lastTestOkSeen) { lastTestOkSeen = claude.LastTestOkMs; if (now - lastTestOkSeen < 10000) { clapUntil = now + 2200; nextHop = 0; lastActivity = now; } }
            if (claude.Busy || claude.Attention) lastActivity = now;

            // --- is the user typing / talking to Claude?
            listener.Update(now, cur);
            if (devUntil > now && devMode == "listen" && (now / 180) % 2 == 0) listener.LastKeyMs = now;
            UpdateEnvironment(now);
            shake *= Math.Pow(0.4, dt);
            bool voice = listener.MicByClaude || (listener.MicActive && listener.ClaudeForeground) || (devUntil > now && devMode == "voice");
            bool listening = S.Listen && (voice || (listener.ClaudeForeground && now - listener.LastKeyMs < 1600));
            if (listening) lastActivity = now;

            if (dragging && dragTrail.Count >= 2)
            {
                var arr = dragTrail.ToArray(); var a = arr[0]; var b = arr[arr.Length - 1];
                dragSpeed = Distance(a.Value, b.Value) / Math.Max(0.016, (b.Key - a.Key) / 1000.0);
                if (now - b.Key > 100) dragSpeed = 0;
            }

            if (dragging && hangPhase == 0 && now - dragStartAt > 2600) StartHang(now);   // held too long: she grabs something with her tongue
            if (hangPhase > 0) UpdateHang(now, dt);
            Physics(now, dt, wa);
            if (leaving && (px < wa.Left - Width || px > wa.Right || py > wa.Bottom + 50)) { Close(); return; }

            // --- cursor: annoyance, belly rubs
            Point eyes = EyesScreen();
            double dist = Distance(cur, eyes);
            double moved = Distance(cur, lastCursor);
            double speed = moved / dt;
            lastCursor = cur;
            bool inBelly = BellyScreenRect().Contains(cur);
            agitation *= Math.Pow(0.5, dt);
            if (!dragging && !mouseDown && tonguePhase == 0 && !flipping && grounded && !rolling && !leaving)
            {
                if (inBelly && moved > 0.5 && speed < 1400) { rubTime += dt; lastRubMove = now; lastActivity = now; }
                else
                {
                    if (now - lastRubMove > 500) rubTime = Math.Max(0, rubTime - dt * 1.5);
                    if (dist < 42 * scale && moved > 0) agitation += Math.Min(moved, 60);
                }
            }
            bool loving = rubTime > 0.2 && now - lastRubMove < 600;
            if (loving && rubTime > 2.0) { if (laughStart == 0) laughStart = now; laughUntil = now + 1200; }
            if (!loving && laughUntil < now) laughStart = 0;
            if (laughStart > 0 && now - laughStart > 3000 && grounded && !flipping && !dragging)
            {
                flipping = true; flipStart = now; flipDir = rnd.Next(2) == 0 ? -1 : 1; platform = IntPtr.Zero;
                vy = -760; vx = flipDir * (260 + rnd.Next(200)); grounded = false; py -= 1;
                rubTime = 0; laughStart = 0; laughUntil = now + 5000;
            }
            if ((loving || mode == "love") && now > nextHeart) { SpawnHeart(); nextHeart = now + 420; }
            if (laughUntil > now && now > nextHa) { SpawnHa(); nextHa = now + 380; }
            if (agitation > ANNOY_AT) { lastActivity = now; forceSleep = false; }

            if (tonguePhase == 0 && !dragging && !flipping && !leaving && now > attackCooldownUntil && agitation > ATTACK_AT)
            {
                agitation = 0; lastActivity = now;
                if (S.Tongue && Distance(MouthScreen(), cur) < 150 * scale) StartTongue(cur, false, now);
                else { angryUntil = now + 3500; attackCooldownUntil = now + 6000; }
            }

            if (!IsCompanion) UpdateFly(now, dt, wa);
            if (tonguePhase > 0) UpdateTongue(cur, now);

            // --- choose what to show
            string next;
            if (dragging) next = hangPhase > 0 ? "hang" : "drag";
            else if (hangPhase >= 1) next = "hang";
            else if (eating) next = "eat";
            else if (swallowUntil > now) next = "swallow";
            else if (chompUntil > now) next = "chomp";
            else if (rolling) next = "roll";
            else if (!grounded && thrown) next = "fall";
            else if (landUntil > now) next = "land";
            else if (tonguePhase > 0) next = tongueForFly ? "snap" : "attack";
            else if (gulpUntil > now) next = "gulp";
            else if (grumpyUntil > now) next = "grumpy";
            else if (angryUntil > now) next = "angry";
            else if (panicUntil > now) next = "panic";
            else if (cryUntil > now) next = "cry";
            else if (clapUntil > now) next = "clap";
            else if (seasickUntil > now) next = "seasick";
            else if (laughUntil > now || flipping) next = "laugh";
            else if (loving) next = "love";
            else if (agitation > ANNOY_AT) next = "annoyed";
            else if (cooling && redness > 0.12) next = "cool";
            else if (forceSleep) next = "sleep";                          // "Faire dodo" wins until she is woken up
            else if (listening) next = "listen";
            else if (doneUntil > now) next = danceUntil > now ? "dance" : "joy";
            else if (claude.Attention) next = "knock";
            else if (claude.Busy) next = (now - claude.BusySinceMs) > 20000 ? "intense" : "think";
            else if (danceUntil > now) next = "dance";
            else if (joyUntil > now || happyUntil > now) next = "joy";
            else if (music) next = "music";
            else if (batteryLow) next = "battery";
            else if (now - lastActivity > S.SleepAfter * 1000L) next = "sleep";
            else next = "idle";
            if (leaving) next = "joy";
            if (devUntil > now && !dragging && hangPhase == 0) next = devMode == "voice" ? "listen" : devMode;
            if (next != mode)
            {
                Program.Log(ProjectName + ": " + mode + " -> " + next);
                if (next == "chomp") { defY = 0.38; defYv = 0; }                 // snap! a big squash
                if (next == "gulp" && mode == "chomp") { defY = -0.22; defYv = 0; }
                mode = next; modeSince = now;
            }
            gape += (gapeTarget - gape) * Math.Min(1, dt * 10);
            // left button held AND moved: probably dragging something (a file?) -> let it be dropped on her
            bool lb = (Native.GetAsyncKeyState(0x01) & 0x8000) != 0;
            if (lb && !lbDown) { lbDown = true; lbDownPos = cur; lbDragging = false; }
            if (!lb) { lbDown = false; lbDragging = false; }
            if (lbDown && !lbDragging && Distance(cur, lbDownPos) > 12) lbDragging = true;
            if (!eating) gapeTarget = 0;
            if (devUntil > now && devMode == "eat") gapeTarget = 0.5 + 0.5 * Math.Sin(now / 400.0);
            if (music || mode == "music") lastActivity = now;

            // --- colour: warms up fast, stays angry a while, cools down over ~2 s
            double target = 0;
            if (devUntil > now && devMode == "intense") target = 1; else if (mode == "annoyed") target = 0.85;
            else if (mode == "angry" || mode == "attack" || mode == "grumpy") target = 1;
            else if (mode == "intense") { int lv = IntenseLevel(now); target = lv == 3 ? 1 : lv == 2 ? 0.75 : lv == 1 ? 0.45 : 0; }
            if (mode == "annoyed" || mode == "angry" || mode == "attack" || mode == "grumpy") cooling = true;
            if (target > redness) redness = Math.Min(target, redness + 4.0 * dt);
            else redness = Math.Max(target, redness - 0.5 * dt);
            if (redness <= 0.12 && target == 0) cooling = false;

            if (grounded && !dragging && !rolling && now > nextHop)
            {
                if (mode == "joy") { Hop(280); nextHop = now + 1000 + rnd.Next(300); }
                else if (mode == "dance") { Hop(200); nextHop = now + 500; }
                else if (mode == "panic") { Hop(240); nextHop = now + 550; }
                else if (mode == "alert") { Hop(300); nextHop = now + 2200; }
                else if (mode == "laugh" && !flipping) { Hop(140); nextHop = now + 450; }
                else if (mode == "clap") { Hop(170); nextHop = now + 650; }
            }

            UpdateParticles(now, dt);
            Render(now, cur);
        }

        // ---------------------------------------------------------- physics: gravity, bounces, spin, roll, squash, platforms
        void ScanWindows(long now)
        {
            if (now < nextWinScan) return;
            nextWinScan = now + 200;
            windows.Clear();
            int myPid = Process.GetCurrentProcess().Id;
            Native.EnumWindows(delegate (IntPtr h, IntPtr l)
            {
                if (!Native.IsWindowVisible(h) || Native.IsIconic(h) || Native.Cloaked(h)) return true;
                uint pid; Native.GetWindowThreadProcessId(h, out pid);
                if (pid == myPid) return true;
                if ((Native.GetWindowLong(h, -20) & Native.WS_EX_TOOLWINDOW) != 0) return true;
                var sb = new System.Text.StringBuilder(64); Native.GetClassName(h, sb, 64);
                string cls = sb.ToString();
                if (cls == "Shell_TrayWnd" || cls == "Progman" || cls == "WorkerW" || cls == "Shell_SecondaryTrayWnd") return true;
                Rectangle r;
                if (!Native.VisibleRect(h, out r) || r.Width < 150 || r.Height < 80) return true;
                windows.Add(new KeyValuePair<IntPtr, Rectangle>(h, r));
                return true;
            }, IntPtr.Zero);
        }
        void PlatformUpdate(long now)
        {
            Rectangle r = Rectangle.Empty;
            bool gone = !Native.IsWindow(platform) || !Native.IsWindowVisible(platform) || Native.IsIconic(platform) || !Native.VisibleRect(platform, out r);
            if (!gone)
            {
                var wa2 = Screen.FromRectangle(r).WorkingArea;
                bool full = r.Width >= wa2.Width - 4 && r.Top <= wa2.Top + 4;          // maximized / full screen: no more room on top
                int dx = r.Left - platformRect.Left, dy = r.Top - platformRect.Top;
                if (dx != 0 || dy != 0) { px += dx; py += dy; shake += Math.Abs(dx) + Math.Abs(dy); }
                platformRect = r;
                bool outside = CenterX < r.Left + 4 * scale || CenterX > r.Right - 4 * scale;
                if (shake > 300 * scale && !full) seasickUntil = now + 1200;
                if (full || outside || shake > 1200 * scale) gone = true;
            }
            if (gone) { platform = IntPtr.Zero; grounded = false; thrown = true; fallTopY = py; impactVy = 0; throwSpeed = 0; vy = 0; shake = 0; }
        }

        // ---------------------------------------------------------- hanging from the tongue (held too long)
        Point MouthOff { get { return new Point((FX + Spr.Mouth.X) * scale, (FY + Spr.Mouth.Y) * scale); } }
        void StartHang(long now)
        {
            nextWinScan = 0; ScanWindows(now);
            var mo = MouthOff; int mx = (int)px + mo.X, my = (int)py + mo.Y;
            var scr = Screen.FromPoint(new Point(mx, Math.Max(my, 0)));
            anchorWin = IntPtr.Zero; int best = scr.Bounds.Top;
            foreach (var w in windows)
            {   // the top edge of a window above her, with enough room on top of it for her to sit
                var r = w.Value;
                if (r.Top >= my - 20 * scale || r.Top <= best) continue;
                if (mx < r.Left + 10 * scale || mx > r.Right - 10 * scale) continue;
                if (r.Top - scr.WorkingArea.Top < (FY + 34) * scale) continue;
                best = r.Top; anchorWin = w.Key;
            }
            anchor = new Point(mx, best);
            hangPhase = 1; hangT = now; mode = "hang";
            if (tongue == null) tongue = new TongueForm();
            tongue.Show();
            Native.SetWindowPos(tongue.Handle, Handle, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);   // behind her
        }
        void ConstrainToRope()
        {
            var mo = MouthOff; double mx = px + mo.X, my = py + mo.Y, dx = mx - anchor.X, dy = my - anchor.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d > ropeLen && d > 0) { px = anchor.X + dx / d * ropeLen - mo.X; py = anchor.Y + dy / d * ropeLen - mo.Y; }
        }
        void ReleaseHang(long now)
        {
            var mo = MouthOff;
            if (hangPhase < 2) ropeLen = Distance(new Point((int)px + mo.X, (int)py + mo.Y), anchor);
            hvx = 0; hvy = 0;
            if (dragTrail.Count >= 2) { var arr = dragTrail.ToArray(); var a = arr[0]; var b = arr[arr.Length - 1]; double t = Math.Max(1, b.Key - a.Key) / 1000.0; hvx = Clamp((b.Value.X - a.Value.X) / t, -1500, 1500); hvy = Clamp((b.Value.Y - a.Value.Y) / t, -1500, 1500); }
            hangPhase = 3; hangT = now; grounded = false; thrown = false; rolling = false; platform = IntPtr.Zero;
        }
        void EndHang() { hangPhase = 0; if (tongue != null && tonguePhase == 0) tongue.Hide(); vx = 0; vy = 0; thrown = false; }
        void UpdateHang(long now, double dt)
        {
            var mo = MouthOff;
            Point mouth = new Point((int)px + mo.X, (int)py + mo.Y);
            if (hangPhase == 1)
            {   // tongue shooting up
                double k = Math.Min(1, (now - hangT) / 180.0);
                tongue.Draw(mouth, Lerp(mouth, anchor, k), scale);
                if (k >= 1) { hangPhase = 2; ropeLen = Math.Max(10, Distance(mouth, anchor)); if (!dragging) ReleaseHang(now); }
                return;
            }
            if (hangPhase == 2) { tongue.Draw(mouth, anchor, scale); return; }     // still held: can't be pulled further
            // 3: swinging, then 4: climbing up onto the window, or 5: lowering herself to the floor
            double t = (now - hangT) / 1000.0;
            if (hangPhase == 3 && t > 1.8) hangPhase = anchorWin != IntPtr.Zero ? 4 : 5;
            if (hangPhase == 4 && !Native.IsWindow(anchorWin)) hangPhase = 5;
            if (hangPhase == 4) ropeLen = Math.Max(4 * scale, ropeLen - 55 * scale * dt);
            if (hangPhase == 5) ropeLen += 60 * scale * dt;
            double mx = px + mo.X, my = py + mo.Y;
            hvy += 2200 * dt; hvx *= Math.Pow(0.6, dt); hvy *= Math.Pow(0.6, dt);
            mx += hvx * dt; my += hvy * dt;
            double ddx = mx - anchor.X, ddy = my - anchor.Y, d = Math.Sqrt(ddx * ddx + ddy * ddy);
            if (d > ropeLen && d > 0)
            {
                double ux = ddx / d, uy = ddy / d;
                mx = anchor.X + ux * ropeLen; my = anchor.Y + uy * ropeLen;
                double radial = hvx * ux + hvy * uy; if (radial > 0) { hvx -= radial * ux; hvy -= radial * uy; }
            }
            px = mx - mo.X; py = my - mo.Y;
            int ground = TaskbarGround(Screen.FromPoint(new Point(CenterX, Math.Max(0, (int)py))).WorkingArea);
            if (hangPhase == 5 && py >= ground) { py = ground; EndHang(); grounded = true; grumpyUntil = now + 2200; defY = 0.3; return; }
            if (hangPhase == 4 && ropeLen <= 4 * scale + 0.5)
            {   // climbed up: sits on top of the window
                Rectangle r;
                EndHang();
                if (Native.VisibleRect(anchorWin, out r)) { platform = anchorWin; platformRect = r; py = r.Top - FeetOffset; px = Clamp(px, r.Left - FX * scale, r.Right - Width + FX * scale); grounded = true; vy = 0; happyUntil = now + 1500; defY = 0.25; }
                return;
            }
            tongue.Draw(new Point((int)px + mo.X, (int)py + mo.Y), anchor, scale);
        }

        // ---------------------------------------------------------- environment: battery, music, full screen apps
        void UpdateEnvironment(long now)
        {
            if (now > nextBatteryCheck)
            {
                nextBatteryCheck = now + 5000;
                var ps = SystemInformation.PowerStatus;
                batteryLow = (ps.BatteryChargeStatus & (BatteryChargeStatus.NoSystemBattery | BatteryChargeStatus.Unknown)) == 0 && ps.BatteryLifePercent <= 0.2f && ps.PowerLineStatus != PowerLineStatus.Online;
            }
            if (devUntil > now && devMode == "battery") batteryLow = true;
            if (S.Dance)
            {   // something has been playing for a little while
                if (listener.OutputPeak > 0.03f) { if (lastLoudStart == 0) lastLoudStart = now; lastLoudEnd = now; }
                else if (now - lastLoudEnd > 2500) lastLoudStart = 0;
                music = lastLoudStart > 0 && now - lastLoudStart > 1500;
            }
            else music = false;
            if (devUntil > now && devMode == "music") music = true;
            if (now > nextFullCheck)
            {
                nextFullCheck = now + 500;
                bool full = S.HideFullscreen && ForegroundFullscreen();
                if (full != hiddenFull)
                {
                    hiddenFull = full;
                    if (full) { Hide(); if (flyForm != null) flyForm.Hide(); }
                    else if (allowShow) { Show(); lastKey = ""; if (flyActive && flyForm != null) flyForm.Show(); }
                }
            }
        }
        bool ForegroundFullscreen()
        {
            IntPtr h = Native.GetForegroundWindow(); if (h == IntPtr.Zero) return false;
            uint pid; Native.GetWindowThreadProcessId(h, out pid); if (pid == Process.GetCurrentProcess().Id) return false;
            var sb = new System.Text.StringBuilder(64); Native.GetClassName(h, sb, 64); string cls = sb.ToString();
            if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd") return false;
            Native.RECT r; if (!Native.GetWindowRect(h, out r)) return false;
            var scr = Screen.FromHandle(h).Bounds;
            if (!scr.Contains(new Point(CenterX, Math.Max(scr.Top, (int)py + FeetOffset - 4)))) return false;   // only when it covers her screen
            return r.Left <= scr.Left && r.Top <= scr.Top && r.Right >= scr.Right && r.Bottom >= scr.Bottom;
        }

        void Physics(long now, double dt, Rectangle wa)
        {
            for (int i = 0; i < 4; i++)
            {
                double h = dt / 4;
                defYv += (-560 * defY - 11 * defYv) * h; defY += defYv * h;
                defXv += (-560 * defX - 11 * defXv) * h; defX += defXv * h;
            }
            if (dragging || hangPhase >= 3) return;

            // sitting on a window: follows it (seasick if shaken a lot), falls if it closes, minimizes or goes full screen
            if (platform != IntPtr.Zero) PlatformUpdate(now);
            int ground = GroundY(wa);
            var vs = SystemInformation.VirtualScreen;          // she can travel across all the screens
            double leftLimit = vs.Left - FX * scale, rightLimit = vs.Right - Width + FX * scale;

            if (py < ground || vy < 0)
            {
                grounded = false;
                double prevFeet = py + FeetOffset;
                vy += 2600 * dt; px += vx * dt; py += vy * dt;
                if (thrown) { angle += omega * dt; omega *= Math.Pow(0.8, dt); }
                if (py < fallTopY) fallTopY = py;
                if (!leaving && (px < leftLimit || px > rightLimit))
                {
                    px = px < leftLimit ? leftLimit : rightLimit;
                    wallSide = px <= leftLimit ? -1 : 1;
                    if (Math.Abs(vx) > 150) { defX = Math.Max(defX, Clamp(Math.Abs(vx) / 2600.0 * 0.55, 0, 0.5)); defXv = 0; }
                    vx = -vx * 0.5; omega = -omega * 0.6;
                }
                // falling onto the top edge of a window?
                if (vy > 0 && platform == IntPtr.Zero && !leaving)
                {
                    ScanWindows(now);
                    double feet = py + FeetOffset;
                    foreach (var w in windows)
                    {
                        var r = w.Value;
                        if (r.Top <= wa.Top + 2 || r.Top >= TaskbarGround(wa) + FeetOffset - 4) continue;
                        if (CenterX < r.Left + 6 * scale || CenterX > r.Right - 6 * scale) continue;
                        if (prevFeet <= r.Top && feet >= r.Top) { platform = w.Key; platformRect = r; ground = GroundY(wa); break; }
                    }
                }
                if (leaving) return;
                if (py >= ground)
                {
                    py = ground;
                    double impact = vy;
                    if (impact > impactVy) impactVy = impact;
                    if (impact > 120) { defY = Math.Max(defY, Clamp(impact / 2600.0 * 0.6, 0, 0.5)); defYv = 0; }
                    if (impact > 520 && !flipping) { vy = -impact * 0.42; vx *= 0.75; }
                    else
                    {
                        vy = 0; grounded = true;
                        if (flipping) { flipping = false; laughUntil = now + 650; rubTime = 0; }
                    }
                    if (thrown && !flipping && Math.Abs(NormAngle(angle)) > 2) StartRoll();
                    else if (!rolling) angle = 0;
                }
            }
            else { py = ground; vy = 0; grounded = true; fallTopY = py; vx *= 0.8; if (Math.Abs(vx) > 5) px += vx * dt; }

            if (rolling && grounded)
            {
                double diff = rollTarget - angle;
                double spd = Math.Max(260, Math.Min(900, Math.Abs(omega)));
                double ease = 0.35 + 0.65 * Math.Min(1, Math.Abs(diff) / 90);
                double step = Math.Sign(diff) * Math.Min(Math.Abs(diff), spd * ease * dt);
                angle += step;
                px += step * Math.PI / 180 * 13 * scale;
                omega = Math.Sign(diff) * spd * 0.97;
                if (px < leftLimit) { px = leftLimit; rollTarget = Math.Round(angle / 360) * 360; }
                if (px > rightLimit) { px = rightLimit; rollTarget = Math.Round(angle / 360) * 360; }
                if (Math.Abs(rollTarget - angle) < 0.5) { angle = 0; omega = 0; rolling = false; defY = Math.Max(defY, 0.16); defYv = 0; }
            }

            if (thrown && grounded && !rolling)
            {
                thrown = false; landUntil = now + 240; SaveSettings();
                double fell = ground - fallTopY;
                bool rough = fell > wa.Height * 0.5 || impactVy > 1750 || throwSpeed > 1600;
                if (rough && !startupDrop) grumpyUntil = now + 240 + 1800;
                startupDrop = false;
            }
        }
        void StartRoll()
        {
            angle = NormAngle(angle);
            if (Math.Abs(omega) > 250 && Math.Abs(angle) > 60) rollTarget = omega > 0 ? (angle > 0 ? 360 : 0) : (angle < 0 ? -360 : 0);
            else rollTarget = 0;
            rolling = true;
        }

        // ---------------------------------------------------------- tongue (cursor or fly)
        void StartTongue(Point target, bool forFly, long now)
        {
            tonguePhase = 1; tongueT = now; tongueTarget = target; tipPos = MouthScreen(); tongueForFly = forFly;
            if (tongue == null) tongue = new TongueForm();
            tongue.Show();
            Native.SetWindowPos(tongue.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);   // on top of everything
        }
        void UpdateTongue(Point cur, long now)
        {
            Point mouth = MouthScreen();
            long t = now - tongueT;
            bool esc = (Native.GetAsyncKeyState(0x1B) & 0x8000) != 0;
            if (tonguePhase == 1)
            {
                Point target = tongueForFly ? new Point((int)flyX, (int)flyY) : cur;
                double k = Math.Min(1, t / 150.0);
                tipPos = Lerp(mouth, target, k); tongueTarget = target;
                if (k >= 1)
                {
                    tongueT = now;
                    if (tongueForFly) { flyCaught = true; tonguePhase = 4; }
                    else tonguePhase = 2;
                }
            }
            else if (tonguePhase == 2)
            {
                int wob = (int)(Math.Sin(t / 60.0) * scale);
                tipPos = new Point(tongueTarget.X, tongueTarget.Y + wob);
                Cursor.Clip = new Rectangle(tongueTarget.X, tongueTarget.Y, 1, 1);
                if (t > 2600 || esc) { tonguePhase = 3; tongueT = now; }
            }
            else if (tonguePhase == 3)
            {
                double k = Math.Min(1, t / 380.0);
                Point p = Lerp(tongueTarget, mouth, k * 0.35);
                tipPos = p;
                if (k < 1 && !esc) Cursor.Clip = new Rectangle(p.X, p.Y, 1, 1);
                else { Cursor.Clip = Rectangle.Empty; tonguePhase = 4; tongueT = now; tongueTarget = p; }
            }
            else if (tonguePhase == 4)
            {
                double k = Math.Min(1, t / (tongueForFly ? 240.0 : 180.0));
                tipPos = Lerp(tongueTarget, mouth, k);
                if (k >= 1)
                {
                    tonguePhase = 0; tongue.Hide();
                    if (tongueForFly) { EndFly(now); gulpUntil = now + 450; happyUntil = now + 450 + 1600; S.FliesEaten++; S.Save(); }
                    else { angryUntil = now + 4500; attackCooldownUntil = now + 12000; }
                    return;
                }
            }
            tongue.Draw(mouth, tipPos, scale);
        }

        // ---------------------------------------------------------- the fly
        void UpdateFly(long now, double dt, Rectangle wa)
        {
            if (!flyActive)
            {
                if (!S.Flies || now < nextFlyAt || dragging || !grounded) return;
                flyActive = true; flyCaught = false; flyLeaving = false; flySpawn = now;
                int side = rnd.Next(2) == 0 ? -1 : 1;
                flyX = Clamp(px + Width / 2 + side * (350 + rnd.Next(250)), wa.Left + 20, wa.Right - 20);
                flyY = py + (FY - 40) * scale - rnd.Next(150);
                flyVX = -side * 80; flyVY = 0;
                if (flyForm == null) flyForm = new FlyForm();
                flyForm.Show();
            }
            if (!S.Flies && !flyCaught) { EndFly(now); return; }
            if (flyCaught) { flyX = tipPos.X; flyY = tipPos.Y; }
            else
            {
                double life = (now - flySpawn) / 1000.0;
                double tx, ty;
                if (flyLeaving || life > 14) { flyLeaving = true; tx = flyX + (flyVX >= 0 ? 600 : -600); ty = wa.Top - 200; }
                else
                {
                    double cx = px + (FX + 20) * scale, cy = py + (FY + 2) * scale;
                    tx = cx + Math.Cos(life * 1.3) * 45 * scale; ty = cy - 18 * scale + Math.Sin(life * 2.1) * 12 * scale;
                }
                flyVX += ((tx - flyX) * 2.2 - flyVX * 1.6) * dt + (rnd.NextDouble() - 0.5) * 900 * dt;
                flyVY += ((ty - flyY) * 2.2 - flyVY * 1.6) * dt + (rnd.NextDouble() - 0.5) * 900 * dt;
                flyX += flyVX * dt; flyY += flyVY * dt;
                if (flyLeaving && (flyY < wa.Top - 50 || flyX < wa.Left - 80 || flyX > wa.Right + 80)) { EndFly(now); return; }
                double d = Distance(MouthScreen(), new Point((int)flyX, (int)flyY));
                if (!flyLeaving && d < 160 * scale && !forceSleep) lastActivity = now;
                bool free = tonguePhase == 0 && !dragging && grounded && !rolling && !flipping && landUntil < now && grumpyUntil < now && angryUntil < now && panicUntil < now;
                if (!flyLeaving && free && life > 3.5 && d < 110 * scale && (mode == "idle" || mode == "joy" || mode == "think" || mode == "intense" || mode == "love" || mode == "annoyed" || mode == "listen"))
                    StartTongue(new Point((int)flyX, (int)flyY), true, now);
            }
            flyForm.Draw(Spr, (now / 45) % 2 == 0 ? "fly0" : "fly1", (int)flyX, (int)flyY, scale);
        }
        void EndFly(long now)
        {
            flyActive = false; flyCaught = false; flyLeaving = false;
            if (flyForm != null) flyForm.Hide();
            nextFlyAt = now + 90000 + rnd.Next(120000);
        }

        // ---------------------------------------------------------- Claude Code hooks: connected automatically
        void AutoConnect()
        {
            if (!S.AutoConnect || Environment.GetEnvironmentVariable("PISTACHE_NO_AUTOCONNECT") == "1") return;
            if (ClaudeHooks.IsConnectedHere() && ClaudeHooks.HasAllEvents()) return;
            try
            {
                ClaudeHooks.Connect();
                tray.Notify("Pistache est connectée à Claude", "Ouvre une nouvelle session Claude Code : elle réagira quand Claude travaille.");
            }
            catch { }
        }
        void AutoUpdateCheck()
        {
            if (!S.AutoUpdate || Program.NowMs() - S.LastUpdateCheck < 24L * 3600 * 1000) return;
            Updater.CheckAsync(S.Repo, this, delegate (Updater.Result r)
            {
                S.LastUpdateCheck = Program.NowMs(); S.Save();
                if (r.Newer) tray.Notify("Nouvelle version de Pistache (v" + r.Version + ")", "Ouvre les réglages pour l'installer.");
            });
        }

        // ---------------------------------------------------------- particles
        void AddParticle(string kind, double x, double y, double vxp, double vyp, long life, double grav)
        {
            var p = new Particle(); p.Kind = kind; p.X = x; p.Y = y; p.VX = vxp; p.VY = vyp; p.Grav = grav; p.Until = Program.NowMs() + life; parts.Add(p);
        }
        void SpawnHeart() { AddParticle("heart", FX + 12 + rnd.Next(14), FY + 6, (rnd.NextDouble() - 0.5) * 4, -7 - rnd.NextDouble() * 3, 1700, 0); }
        void SpawnHa() { bool left = rnd.Next(2) == 0; AddParticle("ha", left ? FX - 2 : FX + 33, FY + 2 + rnd.Next(6), left ? -3 : 3, -6, 700, 0); }
        long nextParticle;
        void UpdateParticles(long now, double dt)
        {
            bool towardLeft = listener.ClaudeCenter.X < CenterX;
            if (mode == "sleep" && now > nextParticle)
            { AddParticle(rnd.Next(2) == 0 ? "z" : "Z", FX + 30, FY + 4, 3 + rnd.NextDouble() * 2, -5, 2600, 0); nextParticle = now + 1400; }
            if (mode == "intense" && IntenseLevel(now) >= 2 && now > nextParticle)
            { bool l = rnd.Next(2) == 0; AddParticle("steam", FX + (l ? 4 : 32), FY + 6, l ? -2 : 2, -8, 900, 0); nextParticle = now + 500; }
            if ((mode == "think" || mode == "intense") && now > nextDrop)
            {
                bool l = rnd.Next(2) == 0;
                AddParticle("drop", l ? FX + 2 : FX + 35, FY + 11 + rnd.Next(3), 0, 4.5, 1700, 0);
                nextDrop = now + (mode == "intense" ? 1100 : 2600) + rnd.Next(600);
            }
            if ((mode == "drag" || mode == "fall") && now > nextDrop)
            {
                bool l = rnd.Next(2) == 0;
                AddParticle("dropf", l ? FX + 1 : FX + 36, FY + 9 + rnd.Next(6), l ? -10 - rnd.Next(8) : 10 + rnd.Next(8), -6, 900, 60);
                nextDrop = now + 220 + rnd.Next(160);
            }
            if (mode == "listen")
            {
                // typing: little letters fly from the Claude side; voice: music notes
                if (listener.LastKeyMs != lastKeySeen && now > nextLetter)
                {
                    lastKeySeen = listener.LastKeyMs; nextLetter = now + 110;
                    string[] l = { "ltrA", "ltrB", "ltrC" };
                    AddParticle(l[rnd.Next(3)], towardLeft ? FX - 1 + rnd.Next(4) : FX + 34 + rnd.Next(4), FY + 2 + rnd.Next(6), towardLeft ? -5 : 5, -9, 650, 0);
                }
                if ((listener.MicByClaude || listener.MicActive) && now > nextNote)
                {
                    nextNote = now + 420;
                    AddParticle("note", towardLeft ? FX - 2 : FX + 36, FY + 4 + rnd.Next(6), towardLeft ? -4 : 4, -7, 1100, 0);
                }
            }
            if (mode == "cry" && now > nextDrop)
            {   bool l = rnd.Next(2) == 0; AddParticle("drop", l ? FX + 8 : FX + 28, FY + 16, l ? -6 : 6, -4, 1100, 40); nextDrop = now + 160; }
            if (mode == "music" && now > nextNote)
            {   nextNote = now + 500; bool l = rnd.Next(2) == 0; AddParticle("note", l ? FX - 2 : FX + 36, FY + 2 + rnd.Next(8), l ? -4 : 4, -8, 1300, 0); }
            if (mode == "dance" && now > nextConfetti)
            {
                nextConfetti = now + 60;
                AddParticle("conf" + (1 + rnd.Next(4)), 2 + rnd.Next(CW - 4), 0, (rnd.NextDouble() - 0.5) * 8, 6 + rnd.Next(6), 1600, 12);
            }
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                var p = parts[i]; p.VY += p.Grav * dt; p.X += p.VX * dt; p.Y += p.VY * dt;
                if (p.Kind == "heart" || p.Kind == "note") p.X += Math.Sin(now / 250.0 + i) * 0.08;
                if (now > p.Until || p.Y < -6 || p.Y > CH) parts.RemoveAt(i);
            }
            if (mode != "sleep") parts.RemoveAll(p => p.Kind == "z" || p.Kind == "Z");
            if (mode != "think" && mode != "intense" && mode != "cry") parts.RemoveAll(p => p.Kind == "drop" || p.Kind == "steam");
        }
        int IntenseLevel(long now)
        {
            long e = now - claude.BusySinceMs;
            if (e > 240000) return 3; if (e > 120000) return 2; if (e > 60000) return 1; return 0;
        }
        static string ToolIcon(string tool)
        {
            switch (tool ?? "")
            {
                case "Bash": case "PowerShell": case "BashOutput": return "ic_term";
                case "Read": return "ic_doc";
                case "Grep": case "Glob": case "LS": return "ic_search";
                case "Edit": case "Write": case "MultiEdit": case "NotebookEdit": return "ic_edit";
                case "WebFetch": case "WebSearch": return "ic_web";
                case "Task": case "Agent": return "ic_task";
                default: return null;
            }
        }

        // ---------------------------------------------------------- rendering
        string LookFrame(string prefix, Point target, int breath)
        {
            Point eyes = EyesScreen();
            double dx = target.X - eyes.X, dy = target.Y - eyes.Y;
            int lx = 0, ly = 0;
            if (Math.Sqrt(dx * dx + dy * dy) > 22 * scale)
            {
                int oct = (int)Math.Round(Math.Atan2(dy, dx) / (Math.PI / 4));
                int[] ox = { 1, 1, 0, -1, -1, -1, 0, 1 }, oy = { 0, 1, 1, 1, 0, -1, -1, -1 };
                int o = ((oct % 8) + 8) % 8; lx = ox[o]; ly = oy[o];
            }
            return prefix + "_" + lx + "_" + ly + "_" + breath;
        }

        void Render(long now, Point cur)
        {
            int breath = (now / 900) % 2 == 0 ? 0 : 1;
            int jitter = (int)((now / 90) % 2);
            Point lookAt = flyActive && !flyCaught ? new Point((int)flyX, (int)flyY) : cur;
            string frame;
            var overlays = new List<KeyValuePair<string, Point>>();
            float knockZoom = 0;
            switch (mode)
            {
                case "drag": frame = (dragSpeed > 900 ? "dscream_" : "drag_") + jitter; break;
                case "fall": frame = (Math.Sqrt(vx * vx + vy * vy) > 700 ? "scream_" : "fall_") + jitter; break;
                case "roll": frame = "roll_" + jitter; break;
                case "eat": frame = "eat_" + (1 + (int)Math.Round(Clamp(gape, 0, 1) * 3)); break;
                case "swallow":
                    {
                        frame = "eat_4";
                        // the file flies into her mouth and shrinks
                        double kk = Math.Min(1, (now - dropAt) / 170.0);
                        double sx = (dropPt.X - px) / scale, sy = (dropPt.Y - py) / scale;
                        double mx = FX + Spr.Mouth.X - 4, my = FY + Spr.Mouth.Y - 2;
                        overlays.Add(new KeyValuePair<string, Point>("ic_doc", new Point((int)(sx + (mx - sx) * kk), (int)(sy + (my - sy) * kk))));
                        break;
                    }
                case "chomp": frame = "chomp"; break;
                case "land": frame = "land"; break;
                case "attack": frame = "attack"; break;
                case "snap": frame = "snap"; break;
                case "gulp": frame = "gulp"; break;
                case "grumpy": frame = "grumpy"; break;
                case "angry": frame = "angry_" + breath; break;
                case "cool": frame = LookFrame("annoyed", lookAt, breath); break;
                case "panic": frame = "panic_" + jitter; break;
                case "laugh": frame = "laugh_" + ((now / 130) % 2); break;
                case "love": frame = "love"; break;
                case "dance": frame = "dance_" + ((now / 260) % 2); break;
                case "annoyed": frame = LookFrame("annoyed", lookAt, breath); break;
                case "listen":
                    {
                        // leans toward the Claude window, nods with each key press
                        string side = listener.ClaudeCenter.X < CenterX ? "listenL" : "listenR";
                        bool nod = now - listener.LastKeyMs < 120 || ((listener.MicByClaude || listener.MicActive) && (now / 450) % 2 == 0);
                        frame = LookFrame(side, listener.ClaudeCenter, nod ? 1 : 0);
                        if ((listener.MicByClaude || listener.MicActive) && (now / 300) % 2 == 0)
                        {
                            overlays.Add(new KeyValuePair<string, Point>("waveL", new Point(FX - 1, FY + 9)));
                            overlays.Add(new KeyValuePair<string, Point>("waveR", new Point(FX + 39, FY + 9)));
                        }
                        break;
                    }
                case "knock":
                    {   // comes close to the glass and knocks: toc toc
                        frame = "alert";
                        long ph = (now - modeSince) % 900;
                        knockZoom = ph < 120 ? 0.12f * ph / 120f : (ph < 260 ? 0.12f : 0f);
                        if (ph < 420) overlays.Add(new KeyValuePair<string, Point>("toc", new Point(FX + 29, FY + 1)));
                        break;
                    }
                case "cry": frame = "panic_" + jitter; break;
                case "clap": frame = "happy_" + ((now / 150) % 2); break;
                case "seasick": frame = "roll_" + jitter; break;
                case "battery":
                    frame = "sleep_peek";
                    overlays.Add(new KeyValuePair<string, Point>("trail2", new Point(FX + 30, FY + 1)));
                    overlays.Add(new KeyValuePair<string, Point>("trail1", new Point(FX + 32, FY - 4)));
                    overlays.Add(new KeyValuePair<string, Point>("bubble", new Point(FX + 35, FY - 14)));
                    overlays.Add(new KeyValuePair<string, Point>("ic_batt", new Point(FX + 38, FY - 12)));
                    break;
                case "music": frame = "dance_" + ((now / 380) % 2); break;
                case "hang": frame = "snap"; break;
                case "alert":
                    frame = "alert";
                    if ((now / 350) % 2 == 0) overlays.Add(new KeyValuePair<string, Point>("bang", new Point(FX + 34, FY - 2)));
                    break;
                case "think":
                case "intense":
                    {
                        frame = mode == "intense" ? "intense_" + breath : ((now / 2600) % 2 == 0 ? "think_" : "thinkL_") + breath;
                        string icon = devUntil > now && devMode == "think" ? new[] { "ic_term", "ic_doc", "ic_search", "ic_edit", "ic_web", "ic_task" }[(int)((now / 1200) % 6)] : ToolIcon(claude.Tool);
                        if (icon != null && (now - claude.LastToolT < 20000 || devUntil > now))
                        {   // thought bubble right next to her head, showing what Claude is doing
                            overlays.Add(new KeyValuePair<string, Point>("trail2", new Point(FX + 30, FY + 1)));
                            overlays.Add(new KeyValuePair<string, Point>("trail1", new Point(FX + 32, FY - 4)));
                            overlays.Add(new KeyValuePair<string, Point>("bubble", new Point(FX + 35, FY - 14)));
                            Rectangle ir; Spr.Overlays.TryGetValue(icon, out ir);
                            overlays.Add(new KeyValuePair<string, Point>(icon, new Point(FX + 35 + (15 - ir.Width) / 2, FY - 14 + (11 - ir.Height) / 2)));
                        }
                        else
                            for (int i = 0; i < (int)((now / (mode == "intense" ? 300 : 450)) % 4); i++) overlays.Add(new KeyValuePair<string, Point>("dot", new Point(FX + 28 + i * 6, FY - 2 - i * 4)));
                        break;
                    }
                case "joy": frame = "happy_" + ((now / 300) % 2); break;
                case "sleep":
                    if (now > nextPeek) { peekUntil = now + 1400; nextPeek = now + 15000 + rnd.Next(25000); }
                    if (!forceSleep && Distance(cur, EyesScreen()) < 70 * scale && peekUntil < now) peekUntil = now + 1200;
                    frame = peekUntil > now ? "sleep_peek" : "sleep_" + ((now / 1500) % 2);
                    break;
                default:
                    if (now > nextBlink) { blinkUntil = now + 180; nextBlink = now + 2500 + rnd.Next(4000); }
                    if (blinkUntil > now) frame = (blinkUntil - now > 60 && blinkUntil - now < 130) ? "blink2_" + breath : "blink1_" + breath;
                    else frame = LookFrame("idle", lookAt, breath);
                    break;
            }
            if (devFrameUntil > now) frame = devFrame;
            if (mode == "sleep" && now - modeSince < 50) nextPeek = now + 8000;

            float rot = flipping ? (float)(flipDir * 360.0 * Math.Min(1.0, (now - flipStart) / 580.0)) : (float)NormAngle(angle);
            float sqY = (float)Clamp(defY, -0.35, 0.5), sqX = (float)Clamp(defX, -0.35, 0.5);
            string hat = Sprites.ResolveHat(S.Hat);
            bool nameTag = IsCompanion && hover && !dragging;
            // while a mouse button is held (maybe dragging a file), the whole window becomes droppable (alpha 1, invisible)
            bool halo = eating || (lbDragging && !mouseDown && !dragging);

            int heats = Spr.Sheets.Length;
            double hpos = redness * (heats - 1);
            int h0 = Math.Min(heats - 1, (int)Math.Floor(hpos));
            float frac = (float)(hpos - h0);
            if (h0 >= heats - 1) { h0 = heats - 1; frac = 0; }
            int fracQ = (int)(frac * 20), redQ = (int)(redness * 20);

            var key = new System.Text.StringBuilder(frame).Append('|').Append(scale).Append('|').Append(h0).Append(':').Append(fracQ).Append(':').Append(redQ)
                .Append('|').Append((int)rot).Append('|').Append((int)(sqY * 60)).Append(',').Append((int)(sqX * 60)).Append(wallSide).Append(hat).Append(nameTag).Append(halo).Append((int)(knockZoom * 100));
            foreach (var o in overlays) key.Append(o.Key).Append(o.Value.X).Append(',').Append(o.Value.Y).Append(';');
            foreach (var p in parts) key.Append(p.Kind).Append((int)p.X).Append(',').Append((int)p.Y).Append(';');
            string k = key.ToString();
            int x = (int)px, y = (int)py;
            if (k == lastKey)
            {
                if (x != lastX || y != lastY) { Native.Move(this, x, y); lastX = x; lastY = y; }
                return;
            }
            using (var bmp = new Bitmap(CW * scale, CH * scale, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                if (halo) g.Clear(System.Drawing.Color.FromArgb(1, 0, 0, 0));
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.CompositingQuality = CompositingQuality.HighSpeed;
                float cx = (FX + 20) * scale, cy = (FY + 20) * scale, feetY = (FY + 38) * scale;
                if (knockZoom > 0) { g.TranslateTransform(cx, feetY); g.ScaleTransform(1 + knockZoom, 1 + knockZoom); g.TranslateTransform(-cx, -feetY); }
                if (rot != 0 && rolling && grounded) g.TranslateTransform(0, -(float)(Math.Abs(Math.Sin(rot * Math.PI / 90)) * 5 * scale));
                if (Math.Abs(sqY) > 0.01) { g.TranslateTransform(cx, feetY); g.ScaleTransform(1 + sqY * 0.7f, 1 - sqY); g.TranslateTransform(-cx, -feetY); }
                if (Math.Abs(sqX) > 0.01) { float ax = (wallSide < 0 ? FX + 2 : FX + 38) * scale; g.TranslateTransform(ax, cy); g.ScaleTransform(1 - sqX, 1 + sqX * 0.5f); g.TranslateTransform(-ax, -cy); }
                if (rot != 0) { g.TranslateTransform(cx, cy); g.RotateTransform(rot); g.TranslateTransform(-cx, -cy); }
                // hat behind the head (the eye bumps hide its brim and it fills the dip between the eyes)
                Rectangle hr;
                if (hat != null && Spr.Hats.TryGetValue(hat, out hr))
                {
                    int sh; Spr.Shifts.TryGetValue(frame, out sh);
                    g.DrawImage(Spr.HatSheet, new Rectangle((FX + Spr.HatAt.X) * scale, (FY + Spr.HatAt.Y + sh) * scale, hr.Width * scale, hr.Height * scale), hr, GraphicsUnit.Pixel);
                }
                var src = Spr.FrameRect(frame);
                var dst = new Rectangle(FX * scale, FY * scale, Spr.FW * scale, Spr.FH * scale);
                if (IsCompanion)
                {
                    g.DrawImage(Spr.Comps[Math.Max(0, Color) % Spr.Comps.Length], dst, src, GraphicsUnit.Pixel);
                    if (redQ > 0) DrawAlpha(g, Spr.Sheets[heats - 1], dst, src, redQ / 20f);
                }
                else
                {
                    g.DrawImage(Spr.Sheets[h0], dst, src, GraphicsUnit.Pixel);
                    if (fracQ > 0) DrawAlpha(g, Spr.Sheets[h0 + 1], dst, src, fracQ / 20f);
                }
                g.ResetTransform();
                foreach (var o in overlays) DrawOverlay(g, o.Key, o.Value.X, o.Value.Y);
                foreach (var p in parts) DrawOverlay(g, p.Kind == "dropf" ? "drop" : p.Kind, (int)p.X, (int)p.Y);
                if (nameTag) DrawNameTag(g);
                Native.Present(this, bmp, x, y);
            }
            lastKey = k; lastX = x; lastY = y;
        }
        static void DrawAlpha(Graphics g, Bitmap sheet, Rectangle dst, Rectangle src, float a)
        {
            var cm = new ColorMatrix(); cm.Matrix33 = a;
            using (var ia = new ImageAttributes()) { ia.SetColorMatrix(cm); g.DrawImage(sheet, dst, src.X, src.Y, src.Width, src.Height, GraphicsUnit.Pixel, ia); }
        }
        void DrawNameTag(Graphics g)
        {
            string t = ProjectName;
            using (var f = new Font("Segoe UI", Math.Max(7f, 3.2f * scale), FontStyle.Bold, GraphicsUnit.Pixel))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.SmoothingMode = SmoothingMode.AntiAlias;
                var sz = g.MeasureString(t, f);
                float w = sz.Width + 8, h = sz.Height + 2, x = (CW * scale - w) / 2, y = 2;
                using (var path = Theme.Round(new RectangleF(x, y, w, h), h / 2))
                {
                    using (var b = new SolidBrush(System.Drawing.Color.FromArgb(235, 255, 253, 244))) g.FillPath(b, path);
                    using (var pen = new Pen(Theme.Green)) g.DrawPath(pen, path);
                }
                using (var b = new SolidBrush(Theme.GreenDark)) g.DrawString(t, f, b, x + 4, y + 1);
            }
        }
        void DrawOverlay(Graphics g, string kind, int x, int y)
        {
            Rectangle r;
            if (!Spr.Overlays.TryGetValue(kind, out r)) return;
            g.DrawImage(Spr.Over, new Rectangle(x * scale, y * scale, r.Width * scale, r.Height * scale), r, GraphicsUnit.Pixel);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            Cursor.Clip = Rectangle.Empty;
            if (tongue != null) tongue.Close();
            if (flyForm != null) flyForm.Close();
            SaveSettings();
            base.OnFormClosing(e);
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { All.Remove(this); base.OnFormClosed(e); }
    }
}
