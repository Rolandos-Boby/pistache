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
    partial class FrogForm : Form
    {
        // sprite canvas (in sprite pixels): frog 40x40, room above for hats / bubbles and around for rotations
        const int CW = 60, CH = 72, FX = 10, FY = 22;
        const double ANNOY_AT = 950, ATTACK_AT = 1800;   // ~2-3 shakes very close, a few more for the tongue
        static readonly string[] CompNames = { "bleue", "rose", "dorée", "violette" };

        public static readonly List<FrogForm> All = new List<FrogForm>();
        public static Sprites SharedSprites;
        public static Settings SharedSettings;
        public static Pet SharedPet;
        public Pet PetData { get { return SharedPet; } }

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
        bool dragging, mouseDown, grounded, thrown = true, startupDrop = true, rolling, slipping;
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
        // Tamagotchi
        double petAcc; long nextPetSave;
        int preyType; bool preyFacingLeft; double preyGroundY, preyTx, preyTy; long preyHopAt;
        bool showerOn; long showerUntil, showerStart, lastWashHit, nextSplash; double washed;
        ShowerForm showerForm;
        long cleanUntil, nextSpark, heartsUntil, nextHeart2; bool preyByUser;
        public int DevStage = -1; int shownStage = -1;     // age shown (dev tool can force one)
        // well-being: drink some water, go to bed
        bool waterAsk; long nextWater, bedUntil, bedNextAt, waterAt, bedShownAt; int bedLevel;
        // dev tool overrides
        string devMode, devFrame; long devUntil, devFrameUntil;
        List<KeyValuePair<long, string>> devQueue = new List<KeyValuePair<long, string>>();
        // newer behaviours
        long cryUntil, clapUntil, seasickUntil, lastLoudStart, lastLoudEnd, nextBatteryCheck, nextFullCheck, lastTestOkSeen, lastTestFailSeen, dragStartAt;
        bool batteryLow, music, hiddenFull;
        long grumbleUntil, chewUntil, starsUntil; bool headphones;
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
            Cursor = Spr.OpenHand;                     // open hand on her: you can take her or pet her
            if (SharedPet == null) { SharedPet = Pet.Load(); if (SharedPet.Count("own:deco_pouf_plain") == 0) SharedPet.Add("own:deco_pouf_plain", 1); SharedSprites.ApplyLook(SharedPet); if (!SharedPet.AgeSet && SharedPet.Created) { SharedPet.PlaceAge(4, SharedSettings.Lifespan); SharedPet.Save(); } if (SharedPet.AgeSet) SharedPet.Stage = Pet.StageAt(SharedPet.AgeDays, SharedSettings.Lifespan); }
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
            if (!IsCompanion && S.Tamagotchi && !PetData.Created && S.Enabled)
            {   // first meeting: name and look
                var hello = new System.Windows.Forms.Timer { Interval = 3500 };
                hello.Tick += delegate { hello.Stop(); hello.Dispose(); if (tray != null && !PetData.Created) tray.ShowCustomize(true); };
                hello.Start();
            }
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
            PauseCleared();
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
                TongueHide(); hangPhase = 0;
                if (flyActive) EndFly(Program.NowMs(), false);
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
        // quit cleanly: save, then end the process at once (no window or timer left to fail while closing)
        public void Quit()
        {
            Program.Quitting = true;
            try { if (timer != null) timer.Stop(); } catch { }
            try { PetData.Save(); } catch { }
            try { SaveSettings(); } catch { }
            try { Cursor.Clip = Rectangle.Empty; } catch { }
            try { if (tray != null) tray.Dispose(); } catch { }
            Environment.Exit(0);
        }
        public void DisposeTray() { timer.Stop(); if (tray != null) tray.Dispose(); }
        public void ShowSettings() { var m = Main; if (m != null && m.tray != null) m.tray.ShowSettings(); }
        public void ShowHats() { var m = Main; if (m != null && m.tray != null) m.tray.ShowHats(); }
        public void ShowWorkshop() { var m = Main; if (m != null && m.tray != null) m.tray.ShowWorkshop(); }
        public void DevShowFrame(string f) { devFrame = f; devFrameUntil = Program.NowMs() + 4000; lastKey = ""; }
        // animation workshop: trigger any behaviour for a few seconds
        // back to a calm, default state (so any test can be played again cleanly)
        public void DevReset()
        {
            long now = Program.NowMs();
            devUntil = 0; devFrameUntil = 0; devCrave = null; DevStage = -1;
            cryUntil = clapUntil = seasickUntil = panicUntil = angryUntil = grumpyUntil = laughUntil = joyUntil = doneUntil = danceUntil = happyUntil = 0;
            heartsUntil = cleanUntil = scoreUntil = grumbleUntil = spitUntil = landUntil = gulpUntil = chompUntil = swallowUntil = 0;
            waterAsk = false; bedUntil = 0; nextWater = now + S.WaterEvery * 60000L; bedNextAt = now + 3600000L;
            forceSleep = false; agitation = 0; redness = 0; cooling = false; flipping = false; laughStart = 0; rubTime = 0;
            if (hangPhase > 0) EndHang();
            if (tugging) TugLetGo(now);
            if (tonguePhase > 0) { tonguePhase = 0; TongueHide(); Cursor.Clip = Rectangle.Empty; }
            if (ballOn) EndBall();
            if (showerOn) EndShower();
            if (jetOn) EndJet();
            starsUntil = chewUntil = 0; if (visOn) EndVisitor();
            bubblesOn = false; sbubs.Clear(); if (wandForm != null) wandForm.Hide(); if (frisOn) EndFrisbee(); bedForce = false; bedState = 0;
            evolveFrom = -1; trampFun = false; upsideDown = false; bounceCount = 0; angle = 0; omega = 0; rolling = false;
            bits.Clear(); parts.Clear(); lastActivity = now; lastKey = "";
        }
        public void DevTrigger(string k)
        {
            long now = Program.NowMs(); Wake(); devUntil = 0; devFrameUntil = 0; devCrave = null;
            if (k.StartsWith("age")) { DevStage = k == "agereal" ? -1 : k[3] - (char)48; return; }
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
                case "hop": PetData.Add("sauterelle", 1); FeedFromMenu(1); break;
                case "drag": PetData.Add("libellule", 1); FeedFromMenu(2); break;
                case "gold": PetData.Add("doree", 1); FeedFromMenu(3); break;
                case "shower": StartShower(); break;
                case "ball": PlayBall(); break;
                case "balldrop": if (ballOn) { ballHand = false; ballHeld = false; bx = CenterX + 90 * scale; by = py; bvx = -200; bvy = 0; } break;
                case "tramp": ToggleTrampoline(); break;
                case "ballfar": if (ballOn) { ballHand = false; ballHeld = false; var vsb = SystemInformation.VirtualScreen; bx = Math.Max(vsb.Left + 40, CenterX - 450 * scale); by = py; bvx = 0; bvy = 0; } break;
                case "tugsim": if (!ballOn) PlayBall(); tugSimStart = now; tugSimUntil = now + 9000; tugSimX = CenterX; tugSimY = MouthScreen().Y - 30 * scale; ballCooldownUntil = 0; break;
                case "hoop": ToggleHoop(); break;
                case "bounce": if (S.Trampoline) { platform = IntPtr.Zero; px = TrampCenterX - (FX + 20) * scale; py = S.TrampY - 260; vy = 0; vx = 0; grounded = false; thrown = true; fallTopY = py; } break;
                case "clean": cleanUntil = now + 2400; break;
                case "water": waterAsk = true; break;
                case "bed": bedLevel = 0; bedUntil = now + 4000; break;
                case "bed2": bedLevel = 1; bedUntil = now + 4000; break;
                case "dunk": if (S.Hoop) { platform = IntPtr.Zero; px = HX(36) - (FX + 20) * scale; py = HY(31.5) - (FY + 22) * scale - 60 * scale; trampFun = false; angle = 0; vy = 0; vx = 0; grounded = false; thrown = true; fallTopY = py; } break;
                case "bonk": if (S.Hoop) { platform = IntPtr.Zero; px = HX(61.5) - (FX + 20) * scale + 4 * scale; py = HY(31.5) - (FY + 22) * scale - 60 * scale; trampFun = false; angle = 0; vy = 0; vx = 0; grounded = false; thrown = true; fallTopY = py; } break;
                case "dirty": PetData.Clean = 20; lastKey = ""; break;
                case "sick": PetData.Sick = true; break;
                case "hungry": PetData.Food = 10; break;
                case "thinkdots": dev("thinkdots", 6000); break;
                case "hungry1": dev("hungry1", 5000); break;
                case "hungry2": dev("hungry2", 5000); break;
                case "hungry3": dev("hungry3", 5000); break;
                case "wantplay": dev("wantplay", 5000); break;
                case "cravefood": devCrave = "sauterelle"; dev("crave", 5000); break;
                case "cravedrag": devCrave = "libellule"; dev("crave", 5000); break;
                case "cravecalin": devCrave = "calin"; dev("crave", 5000); break;
                case "sickface": dev("sick", 5000); break;
                case "neglected": dev("neglected", 5000); break;
                case "showerface": dev("shower", 4000); break;
                case "hearts": heartsUntil = now + 3000; break;
                case "coins10": PetData.Coins += 10; PetData.Save(); break;
                case "coins100": PetData.Coins += 100; PetData.Save(); break;
                case "coins1000": PetData.Coins += 1000; PetData.Save(); break;
                case "coinsinf": if (!S.DevInfinite) { S.DevInfinite = true; S.DevCoinsBackup = PetData.Coins; PetData.Coins = 99999; } else { S.DevInfinite = false; PetData.Coins = S.DevCoinsBackup; } PetData.Save(); break;
                case "sparkles": cleanUntil = now + 2400; break;
                case "confetti": BurstConfetti(45); break;
                case "evolve": { int to = Math.Min(8, Spr.Stage + 1), from = Spr.Stage; if (to == from) from = to - 1; StartEvolve(from, to, now); } break;
                case "grumble": grumbleUntil = now + 900; redness = 0.8; break;
                case "jet": StartJet(); break;
                case "bubbles": StartBubbles(); break;
                case "tub": ToggleTub(); break;
                case "putbed": ToggleBed(); break;
                case "wakebed": if (bedState >= 3 && bedState <= 5) PushBedAway(now); break;
                case "tubdrop": if (!S.Tub) ToggleTub(); S.TubY = WorkArea().Bottom - TUB_H * scale; platform = IntPtr.Zero; px = S.TubX + TUB_W * scale / 2 - (FX + 20) * scale; py = S.TubY - 220; vy = 0; vx = 0; grounded = false; thrown = true; fallTopY = py; inTub = false; break;
                case "vis_snail": StartVisitor("snail"); break;
                case "vis_lady": StartVisitor("lady"); break;
                case "vis_butter": StartVisitor("butter"); break;
                case "vis_cricket": StartVisitor("cricket"); break;
                case "stars": starsUntil = now + 2600; cleanUntil = now + 2400; break;
                case "chew": chewUntil = now + 1600; break;
                case "twirl": flipping = true; flipStart = now; flipDir = 1; vy = -520; grounded = false; py -= 1; platform = IntPtr.Zero; break;
                case "frisbee": PlayFrisbee(); break;
                case "bedtime": DevBedtime(); break;
                case "nightcap": dev("nightcap", 5000); break;
                case "pouf": PlaceDeco("pouf_blue"); break;
                case "steam": dev("intense", 5000); break;
                case "coin": AddParticle("coin", FX + 18, FY - 2, 0, -9, 1300, 0); break;
                case "ha": laughUntil = now + 2500; break;
                case "grow": BurstConfetti(45); heartsUntil = now + 3000; happyUntil = now + 3000; Hop(300); break;
                case "drop": platform = IntPtr.Zero; py -= 300; fallTopY = py; vy = 0; vx = 0; grounded = false; thrown = true; impactVy = 0; throwSpeed = 0; break;
                case "hang": if (hangPhase == 0) StartHang(now); break;
                case "tongue": if (tonguePhase == 0) StartTongue(Cursor.Position, false, now); break;
                case "t_menu": case "t_shot": case "t_ocr": case "t_shotend": case "t_pick": case "t_pickmove": case "t_pickend": case "t_swatch": case "t_esc": case "t_home": case "t_ring": case "t_pick2": case "t_drag": case "t_drag2": case "t_giant": case "t_remind": case "t_clip": case "t_folders": case "t_agenda": case "t_quick": case "t_files": case "t_chars": case "t_timering": case "t_snipdemo": case "t_snipset": case "t_ringset": case "t_timer": case "t_postit": case "t_ringall": case "t_agdemo": case "t_agtype": case "t_agpick": case "t_setup": case "t_tuto": case "t_note": case "t_link": case "t_convert": case "t_conv2": case "t_conv3": case "t_case": case "t_ask": case "t_askwait": case "t_askans": case "t_askrep": case "t_asklogin": case "t_asks": case "t_askcap": case "t_trancecur": case "t_trancehov": case "t_tranceclose": ToolDev(k); break;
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
                    case "shower": return "Sous la douche !";
                    case "sick": return "Malade… un médicament ?";
                    case "hungry1": return "A un petit creux…";
                    case "hungry2": return "A très faim !";
                    case "hungry3": return "Affamée !";
                    case "wantplay": return "Veut jouer avec toi !";
                    case "water": return "Pense à boire de l'eau";
                    case "bedtime": return "Il est l'heure d'aller dormir";
                    case "clean": return "Toute propre !";
                    case "crave": return "A une petite envie…";
                    case "neglected": return "Se sent un peu délaissée";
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
        int GroundY(Rectangle wa) { return platform != IntPtr.Zero ? platformRect.Top - FeetOffset : TaskbarGround(wa) + PoufSink(); }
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
                long w = claude.Attention && claude.AttentionWin != 0 ? claude.AttentionWin : claude.LastWin;
                if (w != 0)
                {
                    var h = new IntPtr(w);
                    if (Native.IsWindow(h)) { if (Native.IsIconic(h)) Native.ShowWindow(h, 9); Native.SetForegroundWindow(h); return; }
                }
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
            if (S.Tamagotchi) PetData.FileEaten();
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
        // the mouse wheel on her: bigger / smaller (one notch = one size)
        int wheelAcc;
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (IsCompanion || dragging || giant != null) return;
            wheelAcc += e.Delta;
            int step = wheelAcc / 120; if (step == 0) return; wheelAcc -= step * 120;
            int ns = Math.Max(1, Math.Min(5, scale + step));
            if (ns != scale) SetScale(ns);
            else if (step > 0 && scale == 5) WheelForce(step);       // forced past her biggest size: she bursts
        }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || tonguePhase > 0 || leaving) return;
            mouseDown = true; downScreen = Cursor.Position; downAt = Program.NowMs();
            Cursor = Spr.GrabHand;
            dragOffset = new Point(Cursor.Position.X - (int)px, Cursor.Position.Y - (int)py);
            dragTrail.Clear();
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!mouseDown) return;
            Point cur = Cursor.Position;
            if (!dragging && (Math.Abs(cur.X - downScreen.X) > 4 || Math.Abs(cur.Y - downScreen.Y) > 4))
            { dragging = true; inTub = false; platform = IntPtr.Zero; flipping = false; rolling = false; angle = 0; omega = 0; Wake(); joyUntil = 0; danceUntil = 0; dragStartAt = Program.NowMs(); if (hangPhase > 0) EndHang(); }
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
            if (e.Button == MouseButtons.Right) { RadialMenu.Toggle(this, new Point(CenterX, (int)py + (FY + 8) * scale), scale); return; }
            if (e.Button != MouseButtons.Left || !mouseDown) return;
            mouseDown = false; Cursor = Spr.OpenHand;
            long now = Program.NowMs();
            if (!dragging)
            {
                Wake();
                if (now - downAt < 600 && (waterAsk || bedUntil > now)) { if (waterAsk) { waterAsk = false; waterAt = 0; nextWater = now + S.WaterEvery * 60000L; heartsUntil = now + 2000; } bedUntil = 0; happyUntil = now + 1500; Hop(200); return; }
                if (now - downAt < 600 && bedState >= 3 && bedState <= 5) PushBedAway(now);
                if (now - downAt < 600) { ShowWorkMenu(); joyUntil = 0; danceUntil = 0; }          // her tools: Claude, capture, text, picker…
                return;
            }
            if (hangPhase > 0) { dragging = false; ReleaseHang(now); return; }
            slipping = py > TaskbarGround(WorkArea()) + 6 * scale;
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
            if (Program.Quitting || IsDisposed) return;
            long now = Program.NowMs();
            double dt = Math.Min(0.05, Math.Max(0.001, (now - lastTick) / 1000.0)); lastTick = now;
            if (!allowShow) { if (flyForm != null && flyForm.Visible) flyForm.Hide(); TongueHide(); HideToys(); return; }
            Point cur = Cursor.Position;
            Rectangle wa = WorkArea();

            if (firstTick)
            {
                firstTick = false; if (!IsCompanion) { AutoUpdateCheck(); AutoConnect(); FixStartupPath(); }
                // test mode: PISTACHE_DEVCMD="knock@1500;cry@7000;radial@12000" plays animations at given times
                string dc = Environment.GetEnvironmentVariable("PISTACHE_DEVCMD");
                if (!string.IsNullOrEmpty(dc)) foreach (string part in dc.Split(';')) { var kv = part.Split('@'); long at; if (kv.Length == 2 && long.TryParse(kv[1], out at)) devQueue.Add(new KeyValuePair<long, string>(now + at, kv[0])); }
            }
            for (int qi = devQueue.Count - 1; qi >= 0; qi--) if (now >= devQueue[qi].Key) { string c = devQueue[qi].Value; devQueue.RemoveAt(qi); if (c == "radial") RadialMenu.Toggle(this, new Point(CenterX, (int)py + (FY + 8) * scale), scale); else if (c == "settings") ShowSettings(); else if (c.StartsWith("settings") && c.Length == 9) { if (tray != null) tray.ShowSettingsTab(c[8] - '0'); } else if (c == "setopen") { if (tray != null) tray.DevSettingsOpenAll(); } else if (c == "setscroll") { if (tray != null) tray.DevSettingsScroll(170); } else if (c == "traymenu") { if (tray != null) tray.ShowPopup(null); } else if (c == "pausetest") { PauseFor(8000); if (tray != null) tray.ShowPopup(null); } else if (c == "workshop") ShowWorkshop(); else if (c == "shop") ShowShop(); else if (c == "shop3") ShowShop(3); else if (c == "carnet") ShowCarnet(); else if (c == "look") ShowCustomize(); else if (c == "wardrobe") ShowWardrobe(); else if (c == "wardrobe1") Wardrobe.Open(this, 1); else if (c == "dresstry") { Wardrobe.Open(this, 2); Wardrobe.DevTry(2, 0); } else if (c == "dresstry3") { Wardrobe.Open(this, 3); Wardrobe.DevTry(3, 1); } else DevTrigger(c); }

            // --- claude events
            if (now - lastRefresh > 400) { lastRefresh = now; claude.Refresh(null); }
            if (claude.LastStopMs > lastStopSeen)
            {
                lastStopSeen = claude.LastStopMs;
                if (now - lastStopSeen < 15000)
                {
                    joyUntil = now + 30000; doneUntil = now + 2500; nextHop = 0; lastActivity = now;   // one session finished: a short burst of joy, even if others still run
                    if (S.Tamagotchi) PetData.ClaudeDone(claude.LastStopPromptAt > 0 && lastStopSeen - claude.LastStopPromptAt > 5 * 60 * 1000);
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
            if (hiddenFull) { if (flyForm != null && flyForm.Visible) flyForm.Hide(); TongueHide(); HideToys(); return; }
            shake *= Math.Pow(0.8, dt);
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
            UpdateTrampAir(now);
            if (S.Tamagotchi)
            {   // needs evolve only while she is here
                petAcc += dt;
                if (S.DevInfinite && PetData.Coins < 99999) PetData.Coins = 99999;      // dev: unlimited coins
                if (petAcc >= 1) { PetData.Tick(petAcc, mode == "sleep", claude.Busy, S.Lifespan); PetData.UpdateCraving(now, rnd); petAcc = 0; }
                if (now > nextPetSave) { PetData.Save(); nextPetSave = now + 30000; }
            }
            UpdateShower(now, dt, cur);
            UpdateBall(now, dt);
            UpdateToys(now, false);
            if (!IsCompanion) { UpdateWellbeing(now); UpdateAge(now); UpdateConfetti(now); UpdateJet(now, dt, cur); UpdateDecos(now, false); UpdateNight(now); UpdateBubbles(now, dt, cur); UpdateFrisbee(now, dt); UpdateVisitor(now, dt); UpdateTub(now, dt); }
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
                if (inBelly && moved > 0.5 && speed < 1400) { rubTime += dt; lastRubMove = now; lastActivity = now; if (S.Tamagotchi && rubTime > 0.9) PetData.Rubbed(dt); }
                else
                {
                    if (now - lastRubMove > 500) rubTime = Math.Max(0, rubTime - dt * 1.5);
                    if (dist < 42 * scale && moved > 0 && !ballOn) agitation += Math.Min(moved, 60);
                }
            }
            bool loving = rubTime > 0.9 && now - lastRubMove < 600;
            if (loving && rubTime > 2.6) { if (laughStart == 0) laughStart = now; laughUntil = now + 1200; }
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

            ToolsTick(now);
            // --- choose what to show
            string next;
            if (dragging) next = hangPhase > 0 ? "hang" : "drag";
            else if (tugging) next = tugDizzy ? "seasick" : "tug";
            else if (inTub) next = "swim";
            else if (hangPhase >= 1) next = "hang";
            else if (eating) next = "eat";
            else if (swallowUntil > now) next = "swallow";
            else if (chompUntil > now) next = "chomp";
            else if (rolling) next = "roll";
            else if (trampFun && !grounded) next = "laugh";
            else if (!grounded && thrown) next = "fall";
            else if (landUntil > now) next = "land";
            else if (tonguePhase > 0) next = tongueForFly ? "snap" : "attack";
            else if (gulpUntil > now) next = "gulp";
            else if (starsUntil > now) next = "stars";
            else if (chewUntil > now) next = "chewhop";
            else if (grumpyUntil > now) next = "grumpy";
            else if (angryUntil > now) next = "angry";
            else if (panicUntil > now) next = "panic";
            else if (cryUntil > now) next = "cry";
            else if (clapUntil > now) next = "clap";
            else if (seasickUntil > now) next = "seasick";
            else if (laughUntil > now || flipping) next = "laugh";
            else if (showerOn && now - lastWashHit < 400) next = "shower";
            else if (jetOn && now - lastJetHit < 300) next = "jetface";
            else if (cleanUntil > now) next = "clean";
            else if (ballInMouth) next = "chomp";
            else if (spitUntil > now) next = "snap";
            else if (frisInMouth) next = "chomp";
            else if (loving) next = "love";
            else if (agitation > ANNOY_AT) next = "annoyed";
            else if (cooling && redness > 0.12) next = "cool";
            else if (forceSleep) next = "sleep";                          // "Faire dodo" wins until she is woken up
            else if (listening) next = "listen";
            else if (doneUntil > now) next = danceUntil > now ? "dance" : "joy";
            else if (claude.Attention) next = "knock";
            else if (bedUntil > now) next = "bedtime";
            else if (waterAsk) next = "water";
            else if (claude.Busy) next = (now - claude.BusySinceMs) > 20000 ? "intense" : "think";
            else if (AskBusy) next = "askthink";
            else if (danceUntil > now) next = "dance";
            else if (joyUntil > now || happyUntil > now) next = "joy";
            else if (S.Tamagotchi && PetData.Sick && (now / 1000) % 25 < 8) next = "sick";
            else if (S.Tamagotchi && HungerLevel > 0 && (now / 1000) % HungerPeriod < HungerShow) next = "hungry" + HungerLevel;
            else if (S.Tamagotchi && WantsPlay && (now / 1000) % 22 < 5) next = "wantplay";
            else if (S.Tamagotchi && PetData.Craving != null && PetData.Craving != "jeu" && (now / 1000) % 15 < 4) next = "crave";
            else if (music) next = "music";
            else if (batteryLow) next = "battery";
            else if (S.Tamagotchi && OnPouf && now - lastActivity > 2500) next = "sleep";              // in her pouf: she dozes off
            else if (now - lastActivity > (S.Tamagotchi && PetData.Energy < 15 ? 8000L : (long)(S.SleepAfter * 1000L * (S.Tamagotchi && PetData.Personality == 4 ? 0.6 : 1)))) next = "sleep";
            else if (S.Tamagotchi && PetData.Neglected) next = "neglected";
            else next = "idle";
            if (leaving) next = "joy";
            if (toolMode != null && !dragging && hangPhase == 0) next = "tool";
            if (devUntil > now && !dragging && hangPhase == 0) next = devMode == "voice" ? "listen" : devMode;
            if ((mode == "angry" || mode == "grumpy") && next != mode && next != "angry" && next != "grumpy" && next != "attack" && !dragging && !thrown) grumbleUntil = now + 750;
            if (grumbleUntil > now && (next == "cool" || next == "idle" || next == "annoyed" || next == "sleep" || next == "think" || next == "intense" || next == "neglected")) next = "grumble";
            if (evolveFrom >= 0 && !dragging) next = "evolve";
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
            if ((devUntil > now && devMode == "intense") || mode == "hang") target = 1; else if (mode == "annoyed") target = 0.85;
            else if (mode == "bedtime") target = bedLevel > 0 ? 0.75 : 0.35;
            else if (mode == "hungry3") target = 0.4;
            else if (mode == "grumble") target = 0.8;
            else if (mode == "angry" || mode == "attack" || mode == "grumpy") target = 1;
            else if (mode == "intense") { int lv = IntenseLevel(now); target = lv == 3 ? 1 : lv == 2 ? 0.75 : lv == 1 ? 0.45 : 0; }
            if (mode == "tool" && toolMode == "pick") target = 1;          // really red, like when she is thrown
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
                else if (mode == "water") { Hop(220); nextHop = now + 2600; }
                else if (mode == "wantplay") { Hop(170); nextHop = now + 1300; }
                else if (mode == "chewhop") { Hop(150); nextHop = now + 420; }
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
                if (shake > 700 && !full) seasickUntil = now + 1500;
                if (full || outside || shake > 2600) gone = true;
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
        void EndHang() { hangPhase = 0; if (tonguePhase == 0) TongueHide(); vx = 0; vy = 0; thrown = false; }
        void TongueDraw(Point a, Point b, int s)
        {
            if (tongue == null) tongue = new TongueForm();
            tongue.Draw(a, b, s);
            if (!tongue.Visible) { tongue.Show(); Native.SetWindowPos(tongue.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); }
        }
        void TongueHide() { if (tongue != null && tongue.Visible) { tongue.Clear(); tongue.Hide(); } }
        void UpdateHang(long now, double dt)
        {
            var mo = MouthOff;
            Point mouth = new Point((int)px + mo.X, (int)py + mo.Y);
            if (hangPhase == 1)
            {   // tongue shooting up
                double k = Math.Min(1, (now - hangT) / 180.0);
                TongueDraw(mouth, Lerp(mouth, anchor, k), scale);
                if (k >= 1) { hangPhase = 2; ropeLen = Math.Max(10, Distance(mouth, anchor)); if (!dragging) ReleaseHang(now); }
                return;
            }
            if (hangPhase == 2) { TongueDraw(mouth, anchor, scale); return; }     // still held: can't be pulled further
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
                if (Native.VisibleRect(anchorWin, out r)) { platform = anchorWin; platformRect = r; py = r.Top - FeetOffset; px = Clamp(px, r.Left - FX * scale, r.Right - Width + FX * scale); grounded = true; vy = 0; grumpyUntil = now + 2000; defY = 0.25; }
                return;
            }
            TongueDraw(new Point((int)px + mo.X, (int)py + mo.Y), anchor, scale);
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
            if (false && S.Dance)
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
                    else if (allowShow && giant == null) { Show(); lastKey = ""; if (flyActive && flyForm != null) flyForm.Show(); }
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
            // covers the whole screen AND Windows says it is a full-screen app: a maximized window is not enough
            return r.Left <= scr.Left && r.Top <= scr.Top && r.Right >= scr.Right && r.Bottom >= scr.Bottom && Native.FullScreenApp();
        }

        void Physics(long now, double dt, Rectangle wa)
        {
            for (int i = 0; i < 4; i++)
            {
                double h = dt / 4;
                defYv += (-560 * defY - 11 * defYv) * h; defY += defYv * h;
                defXv += (-560 * defX - 11 * defXv) * h; defX += defXv * h;
            }
            if (dragging || hangPhase >= 3 || tugging || inTub) return;

            // sitting on a window: follows it (seasick if shaken a lot), falls if it closes, minimizes or goes full screen
            if (platform != IntPtr.Zero) PlatformUpdate(now);
            int ground = GroundY(wa);
            var vs = SystemInformation.VirtualScreen;          // she can travel across all the screens
            double leftLimit = vs.Left - FX * scale, rightLimit = vs.Right - Width + FX * scale;

            if (py < ground || vy < 0 || slipping)
            {
                grounded = false;
                double prevFeet = py + FeetOffset;
                if (slipping)
                {   // fell through the bottom of the screen: comes back from the top
                    vy += 2600 * dt; py += vy * dt; px += vx * dt * 0.3;
                    var sb = Screen.FromPoint(new Point(CenterX, Math.Min((int)py, SystemInformation.VirtualScreen.Bottom - 1))).Bounds;
                    if (py > sb.Bottom) { py = sb.Top - Height; vy = 200; vx *= 0.3; slipping = false; thrown = true; fallTopY = py; impactVy = 0; }
                    return;
                }
                vy += 2600 * dt; px += vx * dt; py += vy * dt;
                if (thrown) { angle += omega * dt; omega *= Math.Pow(0.8, dt); }
                if (py < fallTopY) fallTopY = py;
                FrogHoop(now);
                HoopCheck(CenterX, prevFeet - FeetOffset + (FY + 20) * scale, py + (FY + 20) * scale, vy, false);
                if (!BedWalking && TubCatch(prevFeet, now)) return;
                if (!BedWalking && TrampolineBounce(prevFeet, now)) return;
                if (!leaving && bedState != 1 && bedState != 2 && (px < leftLimit || px > rightLimit))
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
                    py = ground; bounceCount = 0;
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
                if (Math.Abs(rollTarget - angle) < 0.5) { angle = 0; omega = 0; rolling = false; defY = Math.Max(defY, 0.16); defYv = 0; if (giantBack) { giantBack = false; laughUntil = now + 1800; happyUntil = now + 2800; } }
            }

            if (thrown && grounded && !rolling)
            {
                thrown = false; landUntil = now + 240; SaveSettings();
                double fell = ground - fallTopY;
                bool rough = fell > wa.Height * 0.5 || impactVy > 1750 || throwSpeed > 1600;
                if (rough && !startupDrop) grumpyUntil = now + 240 + 1800;
                if (S.Tamagotchi && !startupDrop) PetData.Thrown(rough);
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
            tonguePhase = 1; tongueT = now; tongueTarget = target; tipPos = MouthScreen(); tongueForFly = forFly; tongueForBall = false; tongueForBubble = false; tongueForFris = false;

        }
        void UpdateTongue(Point cur, long now)
        {
            if (tonguePhase == 5) return;           // tug of war: drawn by UpdateTug
            Point mouth = MouthScreen();
            long t = now - tongueT;
            bool esc = (Native.GetAsyncKeyState(0x1B) & 0x8000) != 0;
            if (tonguePhase == 1)
            {
                Point target = tongueForFris ? new Point((int)fx, (int)fy) : tongueForBubble && bubbleTarget != null ? new Point((int)bubbleTarget.X, (int)bubbleTarget.Y) : tongueForBall ? new Point((int)bx, (int)by) : (tongueForFly ? new Point((int)flyX, (int)flyY) : cur);
                double k = Math.Min(1, t / 150.0);
                tipPos = Lerp(mouth, target, k); tongueTarget = target;
                if (k >= 1)
                {
                    tongueT = now;
                    if (tongueForFris) { frisCaught = true; tonguePhase = 4; }
                    else if (tongueForBubble) { if (bubbleTarget != null && bubbleTarget.PopAt == 0) { bubbleTarget.PopAt = now; if (S.Tamagotchi) PetData.PoppedBubble(); } tonguePhase = 4; }
                    else if (tongueForBall) { if (ballHeld) { StartTug(now); return; } ballCaught = true; tonguePhase = 4; }
                    else if (tongueForFly) { flyCaught = true; tonguePhase = 4; }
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
                    tonguePhase = 0; TongueHide();
                    if (tongueForFris) { tongueForFris = false; frisCaught = false; frisInMouth = true; frisMouthUntil = now + 500; if (frisForm != null) frisForm.Hide(); }
                    else if (tongueForBubble) { tongueForBubble = false; happyUntil = now + 700; }
                    else if (tongueForBall) { ballCaught = false; ballInMouth = true; ballMouthUntil = now + 750; if (ballForm != null) ballForm.Hide(); }
                    else if (tongueForFly && !tongueForBall) { EndFly(now, true); gulpUntil = now + 450; happyUntil = now + 450 + 1600; S.FliesEaten++; S.Save(); }
                    else { angryUntil = now + 4500; attackCooldownUntil = now + 12000; }
                    return;
                }
            }
            TongueDraw(mouth, tipPos, scale);
        }

        // ---------------------------------------------------------- prey: fly (buzzes), grasshopper (hops), dragonfly (darts), golden dragonfly
        void SpawnPrey(int type, Rectangle wa)
        {
            long now = Program.NowMs();
            flyActive = true; flyCaught = false; flyLeaving = false; flySpawn = now; preyType = type; preyHopAt = now + 300;
            int side = rnd.Next(2) == 0 ? -1 : 1;
            var vs = SystemInformation.VirtualScreen;
            flyX = Clamp(CenterX + side * (280 + rnd.Next(240)), vs.Left + 20, vs.Right - 20);
            preyGroundY = py + FeetOffset - 4 * scale;
            flyY = type == 1 ? preyGroundY : py + (FY - 40) * scale - rnd.Next(150);
            flyVX = -side * 80; flyVY = 0;
            if (flyForm == null) flyForm = new FlyForm();
            flyForm.Show();
        }
        public void FeedFromMenu(int type)
        {
            if (type > 0) { if (PetData.Count(Pet.FoodKeys[type]) <= 0) { ShowShop(); return; } PetData.Add(Pet.FoodKeys[type], -1); }
            if (flyActive && !flyCaught) EndFly(Program.NowMs(), false);
            Wake();
            SpawnPrey(type, WorkArea());
            preyByUser = true;
        }
        void UpdateFly(long now, double dt, Rectangle wa)
        {
            if (!flyActive)
            {
                if (!S.Flies || now < nextFlyAt || dragging || !grounded) return;
                SpawnPrey(0, wa); preyByUser = false;   // a fly comes by on its own now and then
            }
            if (!S.Flies && preyType == 0 && !flyCaught) { EndFly(now, false); return; }
            if (flyCaught) { flyX = tipPos.X; flyY = tipPos.Y; }
            else
            {
                double life = (now - flySpawn) / 1000.0;
                double cx = CenterX, cy = py + (FY + 2) * scale;
                if (preyType == 1)
                {   // grasshopper: hops along her floor toward her
                    preyGroundY = py + FeetOffset - 4 * scale;
                    bool onGround = flyY >= preyGroundY - 0.5 && flyVY >= 0;
                    if (onGround)
                    {
                        flyY = preyGroundY; flyVY = 0; flyVX = 0;
                        if (now > preyHopAt)
                        {
                            double dir = Math.Sign(cx - flyX); if (Math.Abs(cx - flyX) < 30 * scale || flyLeaving) dir = flyLeaving ? Math.Sign(flyX - cx) : (rnd.Next(2) == 0 ? -1 : 1);
                            if (dir == 0) dir = 1;
                            flyVX = dir * (160 + rnd.Next(140)); flyVY = -(420 + rnd.Next(220)); preyHopAt = now + 500 + rnd.Next(700);
                        }
                    }
                    else flyVY += 1800 * dt;
                    flyX += flyVX * dt; flyY += flyVY * dt; if (flyY > preyGroundY) flyY = preyGroundY;
                    if (flyVX != 0) preyFacingLeft = flyVX < 0;
                    if (life > 25) flyLeaving = true;
                    if (flyLeaving && (flyX < wa.Left - 60 || flyX > wa.Right + 60)) { EndFly(now, false); return; }
                }
                else
                {
                    double tx, ty;
                    double maxLife = preyType == 0 ? 14 : (preyType == 3 ? 12 : 22);
                    if (flyLeaving || life > maxLife) { flyLeaving = true; tx = flyX + (flyVX >= 0 ? 600 : -600); ty = wa.Top - 200; }
                    else if (preyType == 0) { tx = cx + Math.Cos(life * 1.3) * 45 * scale; ty = cy - 18 * scale + Math.Sin(life * 2.1) * 12 * scale; }
                    else
                    {   // dragonflies dart from spot to spot, then hover
                        if (now > preyHopAt)
                        {
                            double ang = rnd.NextDouble() * Math.PI, rr = (35 + rnd.Next(50)) * scale;
                            preyTx = cx + Math.Cos(ang) * rr; preyTy = cy - 20 * scale - Math.Sin(ang) * rr * 0.6;
                            preyHopAt = now + (preyType == 3 ? 700 : 1100) + rnd.Next(900);
                        }
                        tx = preyTx; ty = preyTy;
                    }
                    double kk = preyType == 0 ? 2.2 : 10, damp = preyType == 0 ? 1.6 : 6.5, jit = preyType == 0 ? 900 : 160;
                    flyVX += ((tx - flyX) * kk - flyVX * damp) * dt + (rnd.NextDouble() - 0.5) * jit * dt;
                    flyVY += ((ty - flyY) * kk - flyVY * damp) * dt + (rnd.NextDouble() - 0.5) * jit * dt;
                    flyX += flyVX * dt; flyY += flyVY * dt;
                    if (Math.Abs(flyVX) > 25) preyFacingLeft = flyVX < 0;
                    if (flyLeaving && (flyY < wa.Top - 50 || flyX < wa.Left - 80 || flyX > wa.Right + 80)) { EndFly(now, false); return; }
                }
                double d = Distance(MouthScreen(), new Point((int)flyX, (int)flyY));
                if (!flyLeaving && d < 160 * scale && !forceSleep) lastActivity = now;
                bool slow = preyType < 2 || Math.Sqrt(flyVX * flyVX + flyVY * flyVY) < 160;
                bool free = tonguePhase == 0 && !dragging && grounded && !rolling && !flipping && hangPhase == 0 && landUntil < now && grumpyUntil < now && angryUntil < now && panicUntil < now && !showerOn;
                if (!flyLeaving && free && slow && life > (preyType == 0 ? 3.5 : 1.2) && d < 110 * scale && mode != "sleep")
                    StartTongue(new Point((int)flyX, (int)flyY), true, now);
            }
            string sprite = preyType == 1 ? (flyY < preyGroundY - 1 ? "hop1" : "hop0") : (preyType == 0 ? "fly" : preyType == 2 ? "drag" : "gold") + ((now / (preyType == 0 ? 45 : 70)) % 2);
            bool flip = preyType == 1 ? preyFacingLeft : (preyType >= 2 && !preyFacingLeft);
            flyForm.Draw(Spr, sprite, (int)flyX, (int)flyY, scale, flip);
        }
        void EndFly(long now, bool eaten)
        {
            flyActive = false; flyCaught = false; flyLeaving = false;
            if (flyForm != null) flyForm.Hide();
            if (eaten && S.Tamagotchi) PetData.Feed(preyType);
            if (eaten && preyByUser) heartsUntil = now + 450 + 2600;      // you fed her yourself: thank you!
            if (eaten && preyType == 1) chewUntil = now + 450 + 1600;                     // grasshopper: chews while hopping
            if (eaten && preyType == 2) { flipping = true; flipStart = now; flipDir = rnd.Next(2) == 0 ? -1 : 1; vy = -520; grounded = false; py -= 1; platform = IntPtr.Zero; }   // dragonfly: a twirl
            if (eaten && preyType == 3) { starsUntil = now + 450 + 2600; cleanUntil = now + 450 + 2400; }   // golden dragonfly: stars in her eyes
            preyByUser = false;
            nextFlyAt = now + (S.Tamagotchi ? 360000 + rnd.Next(360000) : 90000 + rnd.Next(120000));
        }

        // ---------------------------------------------------------- care: shower, ball, medicine
        public void StartShower()
        {
            if (showerOn) { EndShower(); return; }
            long now = Program.NowMs();
            showerOn = true; showerStart = now; showerUntil = now + 30000; washed = 0; Wake();
            if (showerForm == null) showerForm = new ShowerForm(Spr);
            showerForm.Show();
        }
        void EndShower()
        {
            showerOn = false; if (showerForm != null) showerForm.Hide();
            if (washed > 10) { if (S.Tamagotchi) PetData.ShowerDone(); cleanUntil = Program.NowMs() + 2400; heartsUntil = Program.NowMs() + 2400; }
        }
        void UpdateShower(long now, double dt, Point cur)
        {
            if (!showerOn) return;
            bool press = (Native.GetAsyncKeyState(0x01) & 0x8000) != 0 || (Native.GetAsyncKeyState(0x02) & 0x8000) != 0;
            if (now > showerUntil || (Native.GetAsyncKeyState(0x1B) & 0x8000) != 0 || (press && now - showerStart > 500)) { EndShower(); return; }
            if (!showerForm.Visible) showerForm.Show();
            showerForm.Draw(Spr, cur, scale, now, PetData.ShowerHead == "gold");
            var fr = FrogScreenRect(); int wx = cur.X - 6 * scale;      // middle of the water, under the shower head
            if (wx > fr.Left - 4 * scale && wx < fr.Right + 4 * scale && cur.Y < fr.Top + 4 * scale && cur.Y > fr.Top - 90 * scale)
            {   // the water falls on her
                double wash = PetData.ShowerHead == "gold" ? 2 : 1;
                lastWashHit = now; washed += dt * 14 * wash; showerUntil = Math.Max(showerUntil, now + 5000); lastActivity = now;
                if (S.Tamagotchi) PetData.Washed(dt * 14 * wash);
                if (now > nextSplash) { nextSplash = now + 70; double sx = (wx - px) / scale; AddParticle("wdrop", sx + rnd.Next(7) - 3, FY + 4, (rnd.NextDouble() - 0.5) * 30, -10 - rnd.Next(10), 500, 90); }
            }
        }
        public void GiveMedicine()
        {
            if (PetData.Heal()) { happyUntil = Program.NowMs() + 1800; PetData.Save(); }
            else ShowShop();
        }
        public void ShowShop() { ShowShop(0); }
        public void ShowShop(int category) { var m = Main; if (m != null && m.tray != null) m.tray.ShowShop(category); }
        public void ShowShopItem(string id) { var m = Main; if (m != null && m.tray != null) m.tray.ShowShopItem(id); }
        public void ShowWardrobe() { Wardrobe.Open(this); }
        public void ShowCarnet() { var m = Main; if (m != null && m.tray != null) m.tray.ShowCarnet(); }
        public void ReloadPet() { SharedPet = Pet.Load(); Spr.ApplyLook(SharedPet); foreach (var f in All) f.Redraw(); }
        public void ShowCustomize() { var m = Main; if (m != null && m.tray != null) m.tray.ShowCustomize(); }
        // hungry: 1 a bit (big cute eyes), 2 really (sad), 3 starving (cross)
        int HungerLevel { get { double f = PetData.Food; return f < 8 ? 3 : f < 22 ? 2 : f < 45 ? 1 : 0; } }
        int HungerPeriod { get { int l = HungerLevel; return l == 3 ? 12 : l == 2 ? 20 : 40; } }
        int HungerShow { get { int l = HungerLevel; return l == 3 ? 7 : l == 2 ? 6 : 4; } }
        bool WantsPlay { get { return !ballOn && (PetData.Craving == "jeu" || PetData.Joy < (PetData.Personality == 1 ? 55 : 40)); } }
        string devCrave;
        int WantedStage { get { return DevStage >= 0 ? DevStage : (S.Tamagotchi ? PetData.Stage : 4); } }
        void UpdateAge(long now)
        {
            int want = WantedStage;
            if (want == shownStage) return;
            bool grew = shownStage >= 0 && DevStage < 0 && S.Tamagotchi && want > shownStage;
            if (grew) { StartEvolve(shownStage, want, now); shownStage = want; return; }
            shownStage = want; Spr.ApplyLook(PetData, want); lastKey = "";
        }
        // glasses around her eyes, at the right place for her age
        void DrawGlasses(Graphics g, string kind, int shift)
        {
            int st = Math.Min(Spr.Stage, Spr.StageEyeX.Length - 1); if (st < 0) return;
            double ex = Spr.StageEyeX[st], ey = Spr.StageEyeY[st] + shift, r = Spr.StageEyeR[st];
            Color frame = kind == "red" ? System.Drawing.Color.FromArgb(216, 52, 63) : System.Drawing.Color.FromArgb(14, 13, 21), lens = kind == "sun" ? System.Drawing.Color.FromArgb(42, 42, 51) : System.Drawing.Color.FromArgb(255, 255, 255);
            using (var bf = new SolidBrush(frame)) using (var bl = new SolidBrush(lens))
            {
                foreach (double cx in new[] { 20 - ex, 20 + ex })
                    for (int y = (int)(ey - r - 3); y <= (int)(ey + r + 3); y++) for (int x = (int)(cx - r - 3); x <= (int)(cx + r + 3); x++)
                    {
                        double d = Math.Sqrt((x + 0.5 - cx) * (x + 0.5 - cx) + (y + 0.5 - ey) * (y + 0.5 - ey));
                        Brush b = null;
                        if (d >= r + 0.7 && d < r + 1.9) b = bf; else if (d < r + 0.7 && (kind == "sun" ? y <= ey + 2 : ((x + y) % 5 == 0 && y < ey - 1))) b = bl;
                        if (b != null) g.FillRectangle(b, (FX + x) * scale, (FY + y) * scale, scale, scale);
                    }
                for (int x = (int)(20 - ex + r + 1.5); x <= (int)(20 + ex - r - 2); x++) g.FillRectangle(bf, (FX + x) * scale, (FY + (int)(ey - 2)) * scale, scale, scale);
            }
        }
        // something new to wear: she is delighted
        public void RefreshLook() { Spr.ApplyLook(PetData, Spr.Stage); foreach (var f in All) f.Redraw(); }
        public void Celebrate() { long now = Program.NowMs(); cleanUntil = now + 2000; heartsUntil = now + 2600; happyUntil = now + 2200; Wake(); lastKey = ""; }
        // evolution: white silhouette blinking between the old and the new shape, faster and faster, then pop!
        int evolveFrom = -1, evolveTo; long evolveStart;
        void StartEvolve(int from, int to, long now)
        {
            evolveFrom = Math.Max(0, from); evolveTo = to; evolveStart = now; lastActivity = now; forceSleep = false;
            Spr.ApplyLook(PetData, evolveTo); Spr.ApplyLook(PetData, evolveFrom);           // both ready
        }
        bool EvolveWhite(long now)
        {
            if (evolveFrom < 0) return false;
            long t = now - evolveStart;
            if (t > 2600)
            {
                Spr.ApplyLook(PetData, evolveTo); evolveFrom = -1; lastKey = "";
                BurstConfetti(50); heartsUntil = now + 3000; happyUntil = now + 3000; defY = -0.35; defYv = 0; Hop(320);
                if (tray != null && DevStage < 0) tray.Notify(PetData.Name + " a grandi !", "Elle est maintenant : " + Pet.StageNames[evolveTo] + ".");
                return false;
            }
            double period = Math.Max(55, 340 - t * 0.12);
            bool newShape = ((long)(t / period)) % 2 == 1;
            Spr.ApplyLook(PetData, newShape ? evolveTo : evolveFrom);
            return true;
        }
        // confetti exploding from behind her (their own window, so nothing gets cut)
        class Bit { public double X, Y, VX, VY; public int C; public long Until; }
        List<Bit> bits = new List<Bit>(); OverlayForm confForm; long confLast;
        static readonly int[] ConfColors = { 0xF08CB0, 0xF6D55C, 0x6EC1F0, 0x8ED15A, 0xB38CE0, 0xE0574A };
        public void BurstConfetti(int n)
        {
            long now = Program.NowMs(); double cx = px + (FX + 20) * scale, cy = py + (FY + 18) * scale;
            for (int i = 0; i < n; i++)
            {
                double ang = -Math.PI * (0.08 + 0.84 * rnd.NextDouble()), sp = (140 + rnd.Next(260)) * scale / 3.0;
                var b = new Bit(); b.X = cx + (rnd.NextDouble() - 0.5) * 10 * scale; b.Y = cy; b.VX = Math.Cos(ang) * sp * 1.3; b.VY = Math.Sin(ang) * sp * 1.6; b.C = ConfColors[rnd.Next(ConfColors.Length)]; b.Until = now + 1400 + rnd.Next(700);
                bits.Add(b);
            }
            confLast = now;
        }
        void UpdateConfetti(long now)
        {
            if (bits.Count == 0) { if (confForm != null && confForm.Visible) confForm.Hide(); return; }
            double dt = Math.Min(0.05, (now - confLast) / 1000.0); confLast = now;
            double grav = 700 * scale / 3.0;
            int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i]; b.VY += grav * dt; b.VX *= Math.Pow(0.6, dt); b.X += b.VX * dt; b.Y += b.VY * dt;
                if (now > b.Until) { bits.RemoveAt(i); continue; }
                x0 = Math.Min(x0, (int)b.X); y0 = Math.Min(y0, (int)b.Y); x1 = Math.Max(x1, (int)b.X); y1 = Math.Max(y1, (int)b.Y);
            }
            if (bits.Count == 0) { if (confForm != null) confForm.Hide(); return; }
            int pad = 3 * scale; x0 -= pad; y0 -= pad; x1 += pad; y1 += pad;
            if (confForm == null) confForm = new OverlayForm();
            using (var bmp = new Bitmap(Math.Max(1, x1 - x0), Math.Max(1, y1 - y0), PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                foreach (var b in bits)
                {
                    bool flat = ((now / 120) + (int)(b.X * 7)) % 2 == 0;
                    using (var br = new SolidBrush(System.Drawing.Color.FromArgb(255, (b.C >> 16) & 255, (b.C >> 8) & 255, b.C & 255)))
                        g.FillRectangle(br, (int)b.X - x0, (int)b.Y - y0, flat ? 2 * scale : scale, flat ? scale : 2 * scale);
                }
                Native.Present(confForm, bmp, x0, y0);
            }
            if (!confForm.Visible) { confForm.Show(); }
            Native.SetWindowPos(confForm.Handle, Handle, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);   // behind her
        }
        // things she wears: scarf under the mouth, bow on the side of the head
        void DrawWearables(Graphics g, int shift)
        {
            if (!S.Tamagotchi || IsCompanion) return;
            int st = Math.Min(Spr.Stage, Spr.StageEyeX.Length - 1); if (st < 0) return;
            Rectangle r;
            if (!string.IsNullOrEmpty(PetData.Scarf) && Spr.Stage >= 2 && Spr.Overlays.TryGetValue("scarf_" + PetData.Scarf, out r))
                g.DrawImage(Spr.Over, new Rectangle((FX + 3) * scale, (FY + Spr.Mouth.Y - 1 + shift) * scale, r.Width * scale, r.Height * scale), r, GraphicsUnit.Pixel);
            if (!string.IsNullOrEmpty(PetData.Bow) && Spr.Overlays.TryGetValue("bow_" + PetData.Bow, out r))
            {
                int bx = (int)(20 - Spr.StageEyeX[st] - 6), by = (int)(Spr.StageEyeY[st] - Spr.StageEyeR[st] - 4) + shift;
                g.DrawImage(Spr.Over, new Rectangle((FX + bx) * scale, (FY + by) * scale, r.Width * scale, r.Height * scale), r, GraphicsUnit.Pixel);
            }
        }
        void AddBubble(List<KeyValuePair<string, Point>> overlays, string icon)
        {
            overlays.Add(new KeyValuePair<string, Point>("trail2", new Point(FX + 29, FY + 2)));
            overlays.Add(new KeyValuePair<string, Point>("trail1", new Point(FX + 30, FY - 3)));
            overlays.Add(new KeyValuePair<string, Point>("bubble2", new Point(FX + 29, FY - 19)));
            Rectangle ir;   // the icon right in the middle of the bubble (inside: 19 x 11)
            if (icon != null && Spr.Overlays.TryGetValue(icon, out ir)) overlays.Add(new KeyValuePair<string, Point>(icon, new Point(FX + 29 + (21 - ir.Width) / 2, FY - 19 + 1 + (13 - ir.Height) / 2)));
        }
        // drink some water every N minutes of work; go to bed: a short reminder each hour after bed time
        void UpdateWellbeing(long now)
        {
            long idle = Native.IdleMs();
            if (!S.WaterOn) { waterAsk = false; nextWater = 0; }
            else
            {
                if (nextWater == 0 || idle > 10 * 60000) nextWater = now + S.WaterEvery * 60000L;     // away from the PC: count again from the return
                if (!waterAsk && now > nextWater && idle < 60000) { waterAsk = true; lastActivity = now; forceSleep = false; }
            }
            // the reminder: a big speech bubble, she points at you, and after 4 s it is over (no click needed)
            if (waterAsk && waterAt == 0) { waterAt = now; ShowWell("ic_glass", "Un verre d'eau ?", "Ça fait " + S.WaterEvery + " min"); }
            if (waterAsk && now - waterAt > 4000) { waterAsk = false; waterAt = 0; nextWater = now + S.WaterEvery * 60000L; }
            if (bedUntil > now && bedShownAt < bedUntil - 4500) { bedShownAt = now; ShowWell("ic_duvet", bedLevel > 0 ? "Au lit, vraiment !" : "Au lit !", "Il est " + DateTime.Now.Hour + " h"); }
            if (S.BedOn)
            {
                var t = DateTime.Now; int h = t.Hour < 6 ? t.Hour + 24 : t.Hour;
                bool late = h >= S.BedHour;
                if (!late) bedNextAt = 0;
                else if (now > bedNextAt && idle < 120000)
                {
                    bedLevel = h - S.BedHour; bedUntil = now + 4000; bedNextAt = now + 60 * 60000L; lastActivity = now; forceSleep = false;
                }
            }
            else bedUntil = 0;
        }
        void FixStartupPath()
        {
            try
            {
                string inst = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Pistache", "InstallDir", null) as string;
                if (inst != null && Startup.IsEnabled() && string.Equals(inst.TrimEnd('\\'), Path.GetDirectoryName(Application.ExecutablePath).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                    Startup.Set(true);
            }
            catch { }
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
            if (mode == "dance" && now > nextConfetti) { nextConfetti = now + 700; BurstConfetti(18); }
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                var p = parts[i]; p.VY += p.Grav * dt; p.X += p.VX * dt; p.Y += p.VY * dt;
                if (p.Kind == "heart" || p.Kind == "note") p.X += Math.Sin(now / 250.0 + i) * 0.08;
                if (now > p.Until || p.Y < -6 || p.Y > CH) parts.RemoveAt(i);
            }
            if (mode != "sleep") parts.RemoveAll(p => p.Kind == "z" || p.Kind == "Z");
            if (mode != "think" && mode != "intense" && mode != "cry") parts.RemoveAll(p => p.Kind == "drop" || p.Kind == "steam");
            if (mode == "shower" && now > nextConfetti) { nextConfetti = now + 600; SpawnHeart(); }
            if (heartsUntil > now && now > nextHeart2) { SpawnHeart(); nextHeart2 = now + 330; }
            if (cleanUntil > now && now > nextSpark)
            {   // all clean: little sparkles around her
                nextSpark = now + 120;
                AddParticle(rnd.Next(3) == 0 ? "spark" : "spark2", FX + 1 + rnd.Next(36), FY + 4 + rnd.Next(30), 0, -3, 420, 0);
            }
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
            if (RenderTranceAway(now)) return;      // in the middle of the tool ring (Trance.cs)
            int breath = (now / 900) % 2 == 0 ? 0 : 1;
            headphones = false;
            int jitter = (int)((now / 90) % 2);
            Point lookAt = flyActive && !flyCaught ? new Point((int)flyX, (int)flyY) : visOn ? new Point((int)visX, (int)visY) : cur;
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
                case "tool": frame = ToolFrame(now, overlays); break;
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
                        bool micOn = listener.MicByClaude || listener.MicActive || (devUntil > now && devMode == "voice");
                        frame = micOn ? "listenmic_" + (nod ? 1 : 0) : LookFrame(side, listener.ClaudeCenter, nod ? 1 : 0);
                        headphones = micOn;
                        break;
                    }
                case "knock":
                    {   // comes close to the glass and knocks: toc toc
                        long ph = (now - modeSince) % 900;
                        frame = "knock_" + (ph < 260 ? 1 : 0);
                        knockZoom = ph < 120 ? 0.12f * ph / 120f : (ph < 260 ? 0.12f : 0f);
                        if (ph < 420) overlays.Add(new KeyValuePair<string, Point>("toc", new Point(FX + 29, FY + 1)));
                        break;
                    }
                case "cry": frame = "cry_" + ((now / 140) % 3); break;
                case "clap": frame = "clap_" + ((now / 160) % 2); break;
                case "seasick": frame = "seasick_" + ((now / 420) % 2); break;
                case "battery":
                    frame = "tired_" + breath;
                    AddBubble(overlays, "ic_batt");
                    break;
                case "music": frame = "dance_" + ((now / 380) % 2); break;
                case "hang": frame = "attack"; break;
                case "grumble": frame = "grumble_" + ((now / 120) % 2); break;
                case "swim": frame = new[] { "happy_0", "happy_1", "laugh_0", "happy_1" }[(int)((now / 380) % 4)]; break;
                case "stars": frame = "stars_" + ((now / 300) % 2); break;
                case "chewhop": frame = (now / 180) % 2 == 0 ? "chomp" : "happy_0"; break;
                case "evolve": frame = "idle_0_0_0"; break;
                case "jetface": frame = now - jetHitStart < 700 ? "grumble_1" : "laugh_" + ((now / 130) % 2); break;
                case "tug": frame = "attack"; break;
                case "clean": frame = "clean_" + ((now / 300) % 2); break;
                case "alert":
                    frame = "alert";
                    if ((now / 350) % 2 == 0) overlays.Add(new KeyValuePair<string, Point>("bang", new Point(FX + 34, FY - 2)));
                    break;
                case "askthink": frame = ((now / 2600) % 2 == 0 ? "think_" : "thinkL_") + breath; break;     // Claude answers her request (the bubble says so)
                case "think":
                case "thinkdots":
                case "intense":
                    {
                        frame = mode == "intense" ? "intense_" + breath : ((now / 2600) % 2 == 0 ? "think_" : "thinkL_") + breath;
                        string icon = mode == "thinkdots" ? null : devUntil > now && devMode == "think" ? new[] { "ic_term", "ic_doc", "ic_search", "ic_edit", "ic_web", "ic_task" }[(int)((now / 1200) % 6)] : ToolIcon(claude.Tool);
                        if (icon != null && (now - claude.LastToolT < 20000 || (devUntil > now && devMode == "think")))
                        {   // thought bubble right next to her head, showing what Claude is doing
                            AddBubble(overlays, icon);
                        }
                        else
                        {   // no known tool: the big bubble anyway, with little dots bouncing (she is thinking)
                            AddBubble(overlays, null);
                            int ph = (int)((now / (mode == "intense" ? 200 : 300)) % 4);
                            for (int i = 0; i < 3; i++) overlays.Add(new KeyValuePair<string, Point>("tdot", new Point(FX + 29 + 5 + i * 4, FY - 19 + 7 - (ph == i ? 1 : 0))));
                        }
                        break;
                    }
                case "joy": frame = "happy_" + ((now / 300) % 2); break;
                case "water": frame = "point_" + ((now / 350) % 2); break;                       // she points at you (the bubble says why)
                case "bedtime": frame = "pointsleepy_" + ((now / 350) % 2); break;          // redder when it is really late
                case "shower": frame = "shower_" + ((now / 300) % 2); break;
                case "sick": frame = "sick_" + breath; break;
                case "neglected": frame = "tired_" + breath; break;
                case "hungry1": frame = "beg_" + breath; AddBubble(overlays, "m_eat"); break;            // a bit hungry: big cute eyes
                case "hungry2": frame = "puppy_" + breath; AddBubble(overlays, "m_eat"); break;          // really hungry: sad
                case "hungry3": frame = LookFrame("annoyed", new Point(CenterX, (int)py - 50 * scale), breath); AddBubble(overlays, "m_eat"); break;   // starving: cross
                case "wantplay": frame = "please_" + ((now / 350) % 2); AddBubble(overlays, "ball"); break;   // play with me, please!
                case "crave":
                    {
                        frame = "beg_" + breath;
                        string cr = devCrave ?? PetData.Craving;
                        AddBubble(overlays, cr == "libellule" ? "m_drag" : cr == "calin" ? "heart" : cr == "jeu" ? "ball" : "m_hop");
                        break;
                    }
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
            if (TrancePhase(now) == 1) { frame = "alert"; overlays.Add(new KeyValuePair<string, Point>("bang", new Point(FX + 34, FY - 2))); }     // the ring opens: "!"
            if (mode == "sleep" && now - modeSince < 50) nextPeek = now + 8000;

            bool whiteOut = !IsCompanion && EvolveWhite(now);
            float rot = flipping ? (float)(flipDir * 360.0 * Math.Min(1.0, (now - flipStart) / 580.0)) : (float)NormAngle(angle);
            float sqY = (float)Clamp(defY, -0.35, 0.5), sqX = (float)Clamp(defX, -0.35, 0.5);
            string hat = NightCap ? "nightcap" : Sprites.ResolveHat(S.Hat);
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
                .Append('|').Append((int)rot).Append('|').Append((int)(sqY * 60)).Append(',').Append((int)(sqX * 60)).Append(wallSide).Append(hat).Append(nameTag).Append(halo).Append(S.Tamagotchi ? PetData.Dirt * 2 + (PetData.Neglected ? 1 : 0) : 0).Append((int)(knockZoom * 100)).Append(whiteOut ? "W" + Spr.Stage : "").Append(PetData.Scarf).Append(PetData.Bow).Append(PetData.Outfit).Append(PetData.Mask).Append(NightCap ? "N" : "").Append(headphones ? "H" : "").Append(ToolKey(now));
            key.Append(TranceKey(now));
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
                var src = Spr.FrameRect(frame);
                var dst = new Rectangle(FX * scale, FY * scale, Spr.FW * scale, Spr.FH * scale);
                if (IsCompanion)
                {
                    g.DrawImage(Spr.Comps[Math.Max(0, Color) % Spr.Comps.Length], dst, src, GraphicsUnit.Pixel);
                    if (redQ > 0) DrawAlpha(g, Spr.Sheets[heats - 1], dst, src, redQ / 20f);
                }
                else
                {
                    bool grey = (S.Tamagotchi && PetData.Neglected) || (devUntil > now && devMode == "neglected");
                    if (whiteOut) DrawWhite(g, Spr.Sheets[0], dst, src);
                    else if (grey) DrawGrey(g, Spr.Sheets[h0], dst, src, 0.7f); else g.DrawImage(Spr.Sheets[h0], dst, src, GraphicsUnit.Pixel);
                    if (fracQ > 0 && !whiteOut) DrawAlpha(g, Spr.Sheets[h0 + 1], dst, src, fracQ / 20f);
                    if (!whiteOut) DrawTint(g, dst, src, now);
                }
                if (S.Tamagotchi && !IsCompanion && !whiteOut && (!string.IsNullOrEmpty(PetData.Outfit) || !string.IsNullOrEmpty(PetData.Mask))) g.DrawImage(OutfitLayer(frame, PetData.Outfit ?? "", PetData.Mask ?? ""), dst, new Rectangle(0, 0, 40, 40), GraphicsUnit.Pixel);
                if (S.Tamagotchi && PetData.Dirt > 0) DrawMud(g, src, PetData.Dirt);
                if (Spr.Stage == 8 && !IsCompanion) { Rectangle cr; if (Spr.Overlays.TryGetValue("cane", out cr)) g.DrawImage(Spr.Over, new Rectangle((FX + 38) * scale, (FY + 22) * scale, cr.Width * scale, cr.Height * scale), cr, GraphicsUnit.Pixel); }
                if (S.Tamagotchi && !IsCompanion && !string.IsNullOrEmpty(PetData.Glasses)) { int sh2; Spr.Shifts.TryGetValue(frame, out sh2); DrawGlasses(g, PetData.Glasses, sh2); }
                { int sh3; Spr.Shifts.TryGetValue(frame, out sh3); if (!whiteOut) DrawWearables(g, sh3); }
                if (headphones && !whiteOut) { Rectangle hp; int shh; Spr.Shifts.TryGetValue(frame, out shh); if (Spr.Overlays.TryGetValue("headset", out hp)) g.DrawImage(Spr.Over, new Rectangle(FX * scale, (FY + shh) * scale, hp.Width * scale, hp.Height * scale), hp, GraphicsUnit.Pixel); }
                // hat simply resting on top of her two eyes
                Rectangle hr;
                if (hat != null && Spr.Hats.TryGetValue(hat, out hr))
                {
                    int sh; Spr.Shifts.TryGetValue(frame, out sh);
                    g.DrawImage(Spr.HatSheet, new Rectangle((FX + Spr.HatAt.X) * scale, (FY + Spr.HatAt.Y - hr.Height + sh) * scale, hr.Width * scale, hr.Height * scale), hr, GraphicsUnit.Pixel);
                }
                g.ResetTransform();
                foreach (var o in overlays) DrawOverlay(g, o.Key, o.Value.X, o.Value.Y);
                foreach (var p in parts) DrawOverlay(g, p.Kind == "dropf" ? "drop" : p.Kind, (int)p.X, (int)p.Y);
                ToolDraw(g, now);
                DrawTranceBack(g, now);
                if (nameTag) DrawNameTag(g);
                Native.Present(this, bmp, x, y);
            }
            lastKey = k; lastX = x; lastY = y;
        }
        static readonly int[][] MudSpots = { new[] { 13, 21 }, new[] { 27, 23 }, new[] { 17, 31 }, new[] { 24, 32 }, new[] { 9, 27 }, new[] { 31, 28 }, new[] { 20, 17 }, new[] { 14, 35 }, new[] { 26, 35 } };
        void DrawMud(Graphics g, Rectangle src, int n)
        {
            for (int i = 0; i < Math.Min(n, MudSpots.Length); i++)
            {
                int x = MudSpots[i][0], y = MudSpots[i][1];
                if (Spr.Sheets[0].GetPixel(src.X + x, src.Y + y).A == 0) continue;          // only on her body
                string k = i % 2 == 0 ? "mud" : "mud2"; Rectangle r;
                if (!Spr.Overlays.TryGetValue(k, out r)) continue;
                g.DrawImage(Spr.Over, new Rectangle((FX + x - 1) * scale, (FY + y - 1) * scale, r.Width * scale, r.Height * scale), r, GraphicsUnit.Pixel);
            }
        }
        static void DrawWhite(Graphics g, Bitmap sheet, Rectangle dst, Rectangle src)
        {
            var cm = new ColorMatrix(new float[][] { new float[] { 0, 0, 0, 0, 0 }, new float[] { 0, 0, 0, 0, 0 }, new float[] { 0, 0, 0, 0, 0 }, new float[] { 0, 0, 0, 1, 0 }, new float[] { 1, 1, 1, 0, 1 } });
            using (var ia = new ImageAttributes()) { ia.SetColorMatrix(cm); g.DrawImage(sheet, dst, src.X, src.Y, src.Width, src.Height, GraphicsUnit.Pixel, ia); }
        }
        static void DrawGrey(Graphics g, Bitmap sheet, Rectangle dst, Rectangle src, float amount)
        {   // partly desaturated
            float a = amount, lr = 0.3f * a, lg = 0.59f * a, lb = 0.11f * a, k = 1 - a;
            var cm = new ColorMatrix(new float[][] {
                new float[] { lr + k, lr, lr, 0, 0 }, new float[] { lg, lg + k, lg, 0, 0 }, new float[] { lb, lb, lb + k, 0, 0 },
                new float[] { 0, 0, 0, 1, 0 }, new float[] { 0, 0, 0, 0, 1 } });
            using (var ia = new ImageAttributes()) { ia.SetColorMatrix(cm); g.DrawImage(sheet, dst, src.X, src.Y, src.Width, src.Height, GraphicsUnit.Pixel, ia); }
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
