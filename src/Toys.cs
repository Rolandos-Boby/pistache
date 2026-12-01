// Toys: the ball (held in the hand, caught with the tongue, tug of war on a pendulum), the trampoline
// and the basket hoop on a side of the screen.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace Pistache
{
    partial class FrogForm
    {
        // ---------------------------------------------------------- ball
        BallForm ballForm;
        bool ballOn, ballHeld, ballHand, ballCaught, ballInMouth, tongueForBall, tugging, tugDizzy;
        double bx, by, bvx, bvy, bAngle, bOmega;
        long ballIdleUntil, ballMouthUntil, ballCooldownUntil, nextFetchHop, spitUntil, tugSimStart, tugSimUntil; double tugSimX, tugSimY;
        double tugSpin, tugShake, tugLastAng, tvx, tvy, prevAx, prevAy, avxS, avyS;
        double BallR { get { return 5 * scale; } }
        double Reach { get { return 50 * scale; } }

        public void PlayBall()
        {
            if (ballOn) { EndBall(); return; }
            long now = Program.NowMs();
            ballOn = true; ballHand = true; ballHeld = true; ballCaught = false; ballInMouth = false; tugging = false;
            var c = Cursor.Position; bx = c.X + 3 * scale; by = c.Y + 3 * scale; bvx = 0; bvy = 0; bAngle = 0; bOmega = 0;
            ballIdleUntil = now + 60000; ballCooldownUntil = now + 900; Wake();
            if (ballForm == null) ballForm = new BallForm(this);
            ballForm.Place(bx, by, scale, Spr, bAngle); ballForm.Show();
        }
        void EndBall()
        {
            if (tugging) TugLetGo(Program.NowMs());
            ballOn = false; ballHeld = false; ballHand = false; ballInMouth = false; ballCaught = false;
            if (ballForm != null) ballForm.Hide();
        }
        public void BallGrab()
        {
            ballHand = false; ballHeld = true; ballIdleUntil = Program.NowMs() + 60000;
            if (ballCaught) { ballCaught = false; tongueForBall = false; }          // snatched back from her tongue
        }
        public void BallMove(Point p) { bx = p.X; by = p.Y; bvx = 0; bvy = 0; }
        public void BallRelease(double vxp, double vyp)
        {
            ballHeld = false; ballHand = false;
            bvx = Clamp(vxp, -2400, 2400); bvy = Clamp(vyp, -2400, 2400); bOmega = bvx / BallR;
            ballIdleUntil = Program.NowMs() + 60000;
            if (tugging) TugWin(Program.NowMs());
        }
        bool FreeForBall(long now)
        {
            return tonguePhase == 0 && !dragging && hangPhase == 0 && !showerOn && mode != "sleep" && !flipping && !rolling && !leaving && now > ballCooldownUntil;
        }
        void ShootAtBall(long now) { StartTongue(new Point((int)bx, (int)by), true, now); tongueForBall = true; }

        void UpdateBall(long now, double dt)
        {
            if (!ballOn) return;
            if ((Native.GetAsyncKeyState(0x1B) & 0x8000) != 0) { EndBall(); return; }
            if (!ballHeld && now > ballIdleUntil) { EndBall(); return; }
            if (ballHand)
            {   // in the hand: the ball follows the cursor until it is dropped or thrown
                if (now > ballIdleUntil) { ballHand = false; ballHeld = false; }
                else { var c = Cursor.Position; bx = c.X + 3 * scale; by = c.Y + 3 * scale; }
            }
            if (tugSimUntil > now)
            {   // dev test: a fake hand holds the ball above her, then whirls it around
                double t = (now - tugSimStart) / 1000.0, rad = t < 1.5 ? 0 : Math.Min(70, (t - 1.5) * 60) * scale;
                ballHeld = true; ballHand = false; bx = tugSimX + Math.Cos(t * 7) * rad; by = tugSimY + Math.Sin(t * 7) * rad;
                if (now + 20 > tugSimUntil) { ballHeld = false; bvx = 0; bvy = 0; if (tugging) TugWin(now); }
            }
            if (ballInMouth) { if (now > ballMouthUntil) Spit(now); return; }
            if (ballCaught) { bx = tipPos.X; by = tipPos.Y; ballForm.Place(bx, by, scale, Spr, bAngle); return; }
            if (tugging) { UpdateTug(now, dt); ballForm.Place(bx, by, scale, Spr, bAngle); return; }
            if (ballHeld)
            {   // held too close to her: she tries to snatch it
                if (FreeForBall(now) && grounded && Distance(MouthScreen(), new Point((int)bx, (int)by)) < Reach) ShootAtBall(now);
                ballForm.Place(bx, by, scale, Spr, bAngle);
                return;
            }
            // free ball: gravity, bounces, rolling
            double r = BallR, prevY = by;
            var vs = SystemInformation.VirtualScreen;
            var scr = Screen.FromPoint(new Point((int)Clamp(bx, vs.Left, vs.Right - 1), (int)Clamp(by, vs.Top, vs.Bottom - 1)));
            double floor = scr.WorkingArea.Bottom - r;
            bvy += 2400 * dt; bx += bvx * dt; by += bvy * dt;
            if (TrampolineHit(bx, prevY + r, by + r, bvy)) { by = TrampSurface - r; bvy = -Math.Max(Math.Abs(bvy) * 0.95, 650); trampPressUntil = now + 120; }
            if (by >= floor)
            {
                by = floor;
                if (bvy > 160) { bvy = -bvy * 0.6; bvx *= 0.9; } else bvy = 0;
            }
            if (bx < vs.Left + r) { bx = vs.Left + r; bvx = -bvx * 0.7; }
            if (bx > vs.Right - r) { bx = vs.Right - r; bvx = -bvx * 0.7; }
            bool onFloor = by >= floor - 0.5 && bvy == 0;
            if (onFloor) { bvx *= Math.Pow(0.3, dt); if (Math.Abs(bvx) < 4) bvx = 0; bOmega = bvx / r; }
            else bOmega *= Math.Pow(0.85, dt);
            bAngle += bOmega * dt;
            HoopCheck(bx, prevY, by, bvy, true);
            // she wants it: catches it with her tongue, or hops closer when it is not too far
            var m = MouthScreen();
            double d = Distance(m, new Point((int)bx, (int)by)), sp = Math.Sqrt(bvx * bvx + bvy * bvy);
            if (FreeForBall(now) && grounded)
            {
                if (d < Reach && sp < 1100) ShootAtBall(now);
                else if (sp < 380 && Math.Abs(bx - CenterX) < 115 * scale && Math.Abs(by - (py + FeetOffset)) < 60 * scale && now > nextFetchHop)
                {
                    double dir = Math.Sign(bx - CenterX); if (dir == 0) dir = 1;
                    vx = dir * Clamp(Math.Abs(bx - CenterX) * 1.6, 160, 380); Hop(330); nextFetchHop = now + 650; lastActivity = now;
                }
            }
            ballForm.Place(bx, by, scale, Spr, bAngle);
        }
        // swallowed for a moment, then spat hard, far from her
        void Spit(long now)
        {
            ballInMouth = false; var m = MouthScreen(); bx = m.X; by = m.Y - 3 * scale;
            var wa = WorkArea(); double left = CenterX - wa.Left, right = wa.Right - CenterX;
            double dir = right > left ? 1 : -1; if (rnd.Next(4) == 0 && Math.Min(left, right) > 400) dir = -dir;
            bvx = dir * (560 + rnd.Next(320)); bvy = -(420 + rnd.Next(260)); bOmega = bvx / BallR;
            ballCooldownUntil = now + 1400; ballIdleUntil = now + 60000; spitUntil = now + 220; happyUntil = now + 1300;
            defY = -0.25; defYv = 0;
            if (S.Tamagotchi) PetData.Played();
            ballForm.Place(bx, by, scale, Spr, bAngle); ballForm.Show();
        }

        // ---------------------------------------------------------- tug of war: her tongue stuck on the ball you hold
        void StartTug(long now)
        {
            tugging = true; tonguePhase = 5; ballCaught = false;
            var m = MouthScreen();
            ropeLen = Math.Max(16 * scale, Distance(m, new Point((int)bx, (int)by)));    // keeps the same tongue length
            tvx = 0; tvy = 0; tugSpin = 0; tugShake = 0; tugDizzy = false;
            tugLastAng = Math.Atan2(m.Y - by, m.X - bx); prevAx = bx; prevAy = by; avxS = 0; avyS = 0;
            platform = IntPtr.Zero; thrown = false; rolling = false; flipping = false; Wake();
        }
        void UpdateTug(long now, double dt)
        {
            double ax = bx, ay = by;
            // shaking: count sharp direction changes of the hand
            double avx = (ax - prevAx) / dt, avy = (ay - prevAy) / dt; prevAx = ax; prevAy = ay;
            double nvx = avxS + (avx - avxS) * 0.35, nvy = avyS + (avy - avyS) * 0.35;
            if ((Math.Sign(nvx) != Math.Sign(avxS) && Math.Abs(avxS) > 650) || (Math.Sign(nvy) != Math.Sign(avyS) && Math.Abs(avyS) > 650)) tugShake += 1;
            avxS = nvx; avyS = nvy; tugShake *= Math.Pow(0.6, dt);
            // pendulum (position based: moving the hand swings her)
            var mo = MouthOff; double mx = px + mo.X, my = py + mo.Y;
            double nx = mx + tvx * dt, ny = my + tvy * dt + 2400 * dt * dt;
            double dx = nx - ax, dy = ny - ay, d = Math.Sqrt(dx * dx + dy * dy);
            if (d > ropeLen && d > 0) { nx = ax + dx / d * ropeLen; ny = ay + dy / d * ropeLen; }
            var wa = WorkArea(); double ground = TaskbarGround(wa) + mo.Y;
            bool onGround = false;
            if (ny > ground) { ny = ground; onGround = true; }
            var vs = SystemInformation.VirtualScreen;
            nx = Clamp(nx, vs.Left + mo.X - FX * scale, vs.Right - Width + mo.X + FX * scale);
            tvx = (nx - mx) / dt; tvy = (ny - my) / dt;
            if (onGround) { tvy = Math.Min(0, tvy); tvx *= Math.Pow(0.02, dt); }
            tvx *= Math.Pow(0.8, dt); tvy *= Math.Pow(0.9, dt);
            px = nx - mo.X; py = ny - mo.Y;
            grounded = onGround;
            // she turns to face the ball while swinging
            if (!onGround) angle += NormAngle(Math.Atan2(ax - nx, -(ay - ny)) * 180 / Math.PI - angle);
            else angle += NormAngle(-angle) * Math.Min(1, dt * 8);
            // dizzy after a few turns, lets go when spun or shaken too much
            double th = Math.Atan2(ny - ay, nx - ax), dth = th - tugLastAng;
            while (dth > Math.PI) dth -= 2 * Math.PI; while (dth < -Math.PI) dth += 2 * Math.PI;
            tugLastAng = th; if (!onGround) tugSpin += Math.Abs(dth);
            tugSpin *= Math.Pow(0.8, dt);
            if (tugSpin > 3 * Math.PI) tugDizzy = true; else if (tugSpin < Math.PI) tugDizzy = false;
            lastActivity = now;
            if (tugSpin > 6 * Math.PI || tugShake > 5) { TugLetGo(now); return; }
            TongueDraw(new Point((int)nx, (int)ny), new Point((int)ax, (int)ay), scale);
        }
        void TugFly(long now)
        {
            vx = Clamp(tvx, -2500, 2500); vy = Clamp(tvy, -2500, 2500);
            grounded = false; thrown = true; fallTopY = py; impactVy = 0; throwSpeed = Math.Sqrt(vx * vx + vy * vy);
            omega = Clamp(vx * 0.35, -900, 900); nextWinScan = 0;
        }
        void TugLetGo(long now)
        {   // too dizzy / shaken: she lets go and flies away
            tugging = false; tonguePhase = 0; tongueForBall = false; TongueHide();
            TugFly(now);
            if (tugDizzy || tugSpin > 3 * Math.PI) seasickUntil = now + 2600;
            ballCooldownUntil = now + 3000;
        }
        void TugWin(long now)
        {   // you let go of the ball: she keeps it
            tugging = false; ballCaught = true; tongueForBall = true; tonguePhase = 4; tongueT = now; tongueTarget = new Point((int)bx, (int)by);
            if (!grounded) TugFly(now);
        }

        // ---------------------------------------------------------- trampoline (moved where you want)
        PropForm trampForm; int trampScale; long trampPressUntil; bool trampPressed; int bounceCount;
        const int TRAMP_W = 36, TRAMP_H = 17;
        double TrampSurface { get { return S.TrampY + 5 * scale; } }
        public bool TrampolineOn { get { return S.Trampoline; } }
        public bool HoopOn { get { return S.Hoop; } }
        public void ToggleTrampoline()
        {
            S.Trampoline = !S.Trampoline;
            if (S.Trampoline && S.TrampY == 0)
            {
                var wa = WorkArea(); double side = CenterX - wa.Left > wa.Right - CenterX ? -1 : 1;
                S.TrampX = (int)Clamp(CenterX + side * 70 * scale - TRAMP_W * scale / 2, wa.Left, wa.Right - TRAMP_W * scale);
                S.TrampY = wa.Bottom - TRAMP_H * scale;
            }
            S.Save(); UpdateToys(Program.NowMs(), true);
        }
        bool TrampolineHit(double x, double prevBottom, double bottom, double vyNow)
        {
            if (!S.Trampoline || trampForm == null || !trampForm.Visible || vyNow <= 0) return false;
            double surf = TrampSurface;
            return prevBottom <= surf + 1 && bottom >= surf && x > S.TrampX + 4 * scale && x < S.TrampX + (TRAMP_W - 4) * scale;
        }
        // called by Physics while she falls
        bool TrampolineBounce(double prevFeet, long now)
        {
            if (dragging || leaving || !TrampolineHit(CenterX, prevFeet, py + FeetOffset, vy)) return false;
            py = TrampSurface - FeetOffset; trampPressUntil = now + 140;
            defY = Math.Max(defY, 0.35); defYv = 0;
            bounceCount++;
            double v = Math.Abs(vy) * 0.92;
            if (bounceCount > 5 + rnd.Next(3) || v < 380)
            {   // enough: hops off the side
                var wa = WorkArea(); double dir = CenterX - wa.Left > wa.Right - CenterX ? -1 : 1;
                vy = -560; vx = dir * 300; bounceCount = 0;
            }
            else { vy = -Math.Max(v, 700); vx *= 0.9; laughUntil = now + 700; }
            angle = 0; omega *= 0.5; thrown = true; fallTopY = py; impactVy = 0;
            if (S.Tamagotchi && bounceCount == 1) PetData.Bounced();
            return true;
        }

        // ---------------------------------------------------------- basket hoop (stuck on the left or right edge of a screen)
        PropForm hoopForm; int hoopScale; bool hoopRightDrawn, hoopDragging; long scoreUntil, lastScore;
        const int HOOP_W = 22, HOOP_H = 26;
        public void ToggleHoop()
        {
            S.Hoop = !S.Hoop;
            if (S.Hoop && S.HoopY == 0)
            {
                var wa = WorkArea(); S.HoopRight = CenterX < wa.Left + wa.Width / 2;
                S.HoopX = S.HoopRight ? wa.Right - HOOP_W * scale : wa.Left; S.HoopY = wa.Top + wa.Height / 3;
            }
            S.Save(); UpdateToys(Program.NowMs(), true);
        }
        // ring opening, in screen pixels
        void HoopRing(out double x0, out double x1, out double y)
        {
            double l = S.HoopRight ? HOOP_W - 20.5 : 6.5, rr = S.HoopRight ? HOOP_W - 6.5 : 20.5;
            x0 = S.HoopX + l * scale; x1 = S.HoopX + rr * scale; y = S.HoopY + 13 * scale;
        }
        void HoopCheck(double x, double prevY, double y, double vyNow, bool ball)
        {
            if (!S.Hoop || hoopForm == null || !hoopForm.Visible || hoopDragging || vyNow <= 0) return;
            double x0, x1, ry; HoopRing(out x0, out x1, out ry);
            if (prevY <= ry && y > ry && x > x0 && x < x1) Score(ball);
        }
        void Score(bool ball)
        {
            long now = Program.NowMs(); if (now - lastScore < 800) return; lastScore = now;
            scoreUntil = now + 1600; happyUntil = now + 2200; lastActivity = now;
            if (!ball) laughUntil = now + 900;
            if (S.Tamagotchi) PetData.Scored(ball);
            AddParticle("coin", FX + 18, FY - 2, 0, -9, 1300, 0);
        }

        // ---------------------------------------------------------- toy windows
        void UpdateToys(long now, bool force)
        {
            bool visible = allowShow && !hiddenFull;
            // trampoline
            if (S.Trampoline && visible)
            {
                if (trampForm == null)
                {
                    trampForm = new PropForm();
                    trampForm.Dragged += delegate (Point p) { S.TrampX = p.X; S.TrampY = p.Y; };
                    trampForm.Dropped += delegate (Point p) { S.TrampX = p.X; S.TrampY = p.Y; S.Save(); };
                }
                bool pressed = trampPressUntil > now;
                if (force || !trampForm.Visible || pressed != trampPressed || trampScale != scale)
                {
                    trampPressed = pressed; trampScale = scale;
                    using (var b = Spr.OverlayBitmap(pressed ? "tramp_press" : "tramp", scale, false)) trampForm.SetImage(b, S.TrampX, S.TrampY);
                    if (!trampForm.Visible) trampForm.Show();
                }
            }
            else if (trampForm != null && trampForm.Visible) trampForm.Hide();
            // hoop
            if (S.Hoop && visible)
            {
                if (hoopForm == null)
                {
                    hoopForm = new PropForm();
                    hoopForm.Grabbed += delegate { hoopDragging = true; };
                    hoopForm.Dragged += delegate (Point p)
                    {
                        var scr = Screen.FromPoint(new Point(p.X + HOOP_W * scale / 2, p.Y)).Bounds;
                        bool right = p.X + HOOP_W * scale / 2 > scr.Left + scr.Width / 2;
                        S.HoopX = p.X; S.HoopY = p.Y;
                        if (right != S.HoopRight) { S.HoopRight = right; hoopRightDrawn = !right; }
                    };
                    hoopForm.Dropped += delegate (Point p)
                    {   // sticks to the nearest side of that screen, like on a wall
                        hoopDragging = false;
                        var scr = Screen.FromPoint(new Point(p.X + HOOP_W * scale / 2, Math.Max(p.Y, 0)));
                        var b = scr.WorkingArea;
                        S.HoopRight = p.X + HOOP_W * scale / 2 > b.Left + b.Width / 2;
                        S.HoopX = S.HoopRight ? b.Right - HOOP_W * scale : b.Left;
                        S.HoopY = (int)Clamp(p.Y, b.Top, b.Bottom - HOOP_H * scale - 40 * scale);
                        S.Save(); hoopRightDrawn = !S.HoopRight; UpdateToys(Program.NowMs(), true);
                    };
                }
                if (force || !hoopForm.Visible || hoopRightDrawn != S.HoopRight || hoopScale != scale)
                {
                    hoopRightDrawn = S.HoopRight; hoopScale = scale;
                    using (var b = Spr.OverlayBitmap("hoop", scale, S.HoopRight)) hoopForm.SetImage(b, S.HoopX, S.HoopY);
                    if (!hoopForm.Visible) hoopForm.Show();
                }
            }
            else if (hoopForm != null && hoopForm.Visible) hoopForm.Hide();
        }
        void HideToys()
        {
            if (trampForm != null && trampForm.Visible) trampForm.Hide();
            if (hoopForm != null && hoopForm.Visible) hoopForm.Hide();
            if (ballForm != null && ballForm.Visible) ballForm.Hide();
            if (showerForm != null && showerForm.Visible) showerForm.Hide();
        }
    }

    // ------------------------------------------------------------------ a toy you can pick up and move (trampoline, hoop)
    class PropForm : Form
    {
        public event Action<Point> Dragged, Dropped; public event Action Grabbed;
        bool down; Point grab;
        public PropForm() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; Cursor = Cursors.SizeAll; }
        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOPMOST; return cp; } }
        protected override bool ShowWithoutActivation { get { return true; } }
        public void SetImage(Bitmap b, int x, int y) { Native.Present(this, b, x, y); if (Width != b.Width || Height != b.Height) Size = b.Size; }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button != MouseButtons.Left) return; down = true; grab = e.Location; if (Grabbed != null) Grabbed(); }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!down) return;
            var c = Cursor.Position; var p = new Point(c.X - grab.X, c.Y - grab.Y);
            Native.Move(this, p.X, p.Y); if (Dragged != null) Dragged(p);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!down) return; down = false;
            var c = Cursor.Position; if (Dropped != null) Dropped(new Point(c.X - grab.X, c.Y - grab.Y));
        }
    }

    // ------------------------------------------------------------------ the ball: in your hand, thrown, rolling
    class BallForm : Form
    {
        FrogForm frog; bool down; Point grab; Queue<KeyValuePair<long, Point>> trail = new Queue<KeyValuePair<long, Point>>();
        int s = -1, step = -1;
        Dictionary<int, Bitmap> cache = new Dictionary<int, Bitmap>();
        public BallForm(FrogForm f) { frog = f; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; Cursor = Cursors.Hand; }
        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOPMOST; return cp; } }
        protected override bool ShowWithoutActivation { get { return true; } }
        // the ball sprite turned by a 16th of a turn at a time, pixel by pixel (keeps the pixel art look)
        Bitmap Frame(Sprites spr, int scale, int st)
        {
            Bitmap b; if (cache.TryGetValue(st, out b)) return b;
            Rectangle r = spr.Overlays["ball"];
            double a = -st * Math.PI / 8, ca = Math.Cos(a), sa = Math.Sin(a), c0 = (r.Width - 1) / 2.0, c1 = (r.Height - 1) / 2.0;
            var small = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppArgb);
            for (int y = 0; y < r.Height; y++) for (int x = 0; x < r.Width; x++)
            {
                double dx = x - c0, dy = y - c1;
                int sx = (int)Math.Round(c0 + dx * ca - dy * sa), sy = (int)Math.Round(c1 + dx * sa + dy * ca);
                if (sx < 0 || sy < 0 || sx >= r.Width || sy >= r.Height) continue;
                var col = spr.Over.GetPixel(r.X + sx, r.Y + sy);
                if (col.A > 0) small.SetPixel(x, y, col);
            }
            for (int y = 0; y < r.Height; y++) for (int x = 0; x < r.Width; x++)
                if (spr.Over.GetPixel(r.X + x, r.Y + y).A > 0 && small.GetPixel(x, y).A == 0) small.SetPixel(x, y, spr.Over.GetPixel(r.X + x, r.Y + y));   // keep it round
            b = new Bitmap(r.Width * scale, r.Height * scale, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(small, new Rectangle(0, 0, b.Width, b.Height)); }
            small.Dispose(); cache[st] = b; return b;
        }
        public void Place(double cx, double cy, int scale, Sprites spr, double angle)
        {
            if (scale != s) { foreach (var b in cache.Values) b.Dispose(); cache.Clear(); s = scale; step = -1; }
            int st = (int)Math.Round(angle / (Math.PI / 8)) % 16; if (st < 0) st += 16;
            if (st != step || !Visible)
            {
                step = st; var b = Frame(spr, scale, st);
                Native.Present(this, b, (int)cx - b.Width / 2, (int)cy - b.Height / 2);
                if (Width != b.Width) Size = b.Size;
            }
            else if (!down) Native.Move(this, (int)cx - Width / 2, (int)cy - Height / 2);
        }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button != MouseButtons.Left) return; down = true; grab = e.Location; trail.Clear(); frog.BallGrab(); }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!down) return;
            var p = Cursor.Position; var c = new Point(p.X - grab.X + Width / 2, p.Y - grab.Y + Height / 2);
            long now = Program.NowMs(); trail.Enqueue(new KeyValuePair<long, Point>(now, c)); while (trail.Count > 0 && now - trail.Peek().Key > 80) trail.Dequeue();
            frog.BallMove(c); Native.Move(this, c.X - Width / 2, c.Y - Height / 2);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!down) return; down = false;
            double vx = 0, vy = 0;
            if (trail.Count >= 2 && Program.NowMs() - trail.ToArray()[trail.Count - 1].Key < 90)
            { var a = trail.ToArray(); var f = a[0]; var l = a[a.Length - 1]; double dt = Math.Max(1, l.Key - f.Key) / 1000.0; vx = (l.Value.X - f.Value.X) / dt; vy = (l.Value.Y - f.Value.Y) / dt; }
            frog.BallRelease(vx, vy);
        }
    }
}
