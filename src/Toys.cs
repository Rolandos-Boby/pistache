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
        double BallR { get { return 5 * scale * (PetData.BallSize == 0 ? 0.6 : PetData.BallSize == 2 ? 2 : 1); } }
        double Reach { get { return 60 * scale; } }
        int ballPlays; long ballFarSince;

        public void PlayBall()
        {
            if (ballOn) { EndBall(); return; }
            long now = Program.NowMs();
            ballOn = true; ballHand = true; ballHeld = true; ballCaught = false; ballInMouth = false; tugging = false;
            var c = Cursor.Position; bx = c.X + 3 * scale; by = c.Y + 3 * scale; bvx = 0; bvy = 0; bAngle = 0; bOmega = 0;
            ballIdleUntil = now + 60000; ballCooldownUntil = now + 900; Wake();
            if (ballForm == null) ballForm = new BallForm(this);
            ballForm.Place(bx, by, scale, Spr, bAngle); ballForm.Show(); ballForm.SetHeld(true);
        }
        public void PutBallAway() { EndBall(); }
        void EndBall()
        {
            if (tugging) TugLetGo(Program.NowMs());
            ballOn = false; ballHeld = false; ballHand = false; ballInMouth = false; ballCaught = false;
            if (ballPlays > 0) { heartsUntil = Program.NowMs() + 2600; ballPlays = 0; }      // happy after playing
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
            ballForm.SetHeld(ballHeld);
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
            if (!ballInMouth && !ballForm.Visible) ballForm.Show();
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
                if (bvy > 160) { bvy = -bvy * (PetData.BallSize == 2 ? 0.72 : 0.6); bvx *= 0.9; } else bvy = 0;
            }
            if (bx < vs.Left + r) { bx = vs.Left + r; bvx = -bvx * 0.7; }
            if (bx > vs.Right - r) { bx = vs.Right - r; bvx = -bvx * 0.7; }
            bool onFloor = by >= floor - 0.5 && bvy == 0;
            if (onFloor) { bvx *= Math.Pow(0.3, dt); if (Math.Abs(bvx) < 4) bvx = 0; bOmega = bvx / r; }
            else bOmega *= Math.Pow(0.85, dt);
            if (HoopCollide(ref bx, ref by, ref bvx, ref bvy, r)) bOmega = bvx / r;
            bAngle += bOmega * dt;
            HoopCheck(bx, prevY, by, bvy, true);
            // she wants it: catches it with her tongue, or hops closer when it is not too far
            var m = MouthScreen();
            double d = Distance(m, new Point((int)bx, (int)by)), sp = Math.Sqrt(bvx * bvx + bvy * bvy);
            if (FreeForBall(now) && grounded)
            {
                if (d < Reach && sp < 2100) ShootAtBall(now);           // even quite fast, as soon as it passes in front of her
                // nearby she goes at once; far away, after 3-4 seconds she hops all the way to it
                bool near = Math.Abs(bx - CenterX) < 210 * scale && Math.Abs(by - (py + FeetOffset)) < 60 * scale;
                if (near || sp >= 380) ballFarSince = 0; else if (ballFarSince == 0) ballFarSince = now + rnd.Next(1000);
                bool wants = near || (ballFarSince > 0 && now - ballFarSince > 3000);
                if (d >= Reach && sp < 380 && wants && now > nextFetchHop)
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
            ballCooldownUntil = now + 1400; ballIdleUntil = now + 60000; spitUntil = now + 220; ballFarSince = 0; happyUntil = now + 1300;
            defY = -0.25; defYv = 0;
            if (S.Tamagotchi) PetData.Played();
            ballPlays++;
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

        // ---------------------------------------------------------- water jet: you hold the nozzle, the stream hits her face
        JetForm jetForm; bool jetOn; long jetUntil, jetStart, jetHitStart, lastJetHit; double jetWashed;
        public bool HasJet { get { return PetData.Count("own:jet") > 0; } }
        public void StartJet()
        {
            if (jetOn) { EndJet(); return; }
            if (showerOn) EndShower();
            long now = Program.NowMs(); jetOn = true; jetStart = now; jetUntil = now + 15000; jetWashed = 0; Wake();
            if (jetForm == null) jetForm = new JetForm(Spr);
            jetForm.Show();
        }
        void EndJet()
        {
            jetOn = false; if (jetForm != null) jetForm.Hide();
            if (jetWashed > 10) { long now = Program.NowMs(); if (S.Tamagotchi) PetData.ShowerDone(); cleanUntil = now + 2400; heartsUntil = now + 2400; laughUntil = now + 1500; }
        }
        void UpdateJet(long now, double dt, Point cur)
        {
            if (!jetOn) return;
            bool press = (Native.GetAsyncKeyState(0x01) & 0x8000) != 0 || (Native.GetAsyncKeyState(0x02) & 0x8000) != 0;
            if (now > jetUntil || (Native.GetAsyncKeyState(0x1B) & 0x8000) != 0 || (press && now - jetStart > 500)) { EndJet(); return; }
            Point face = new Point(CenterX, (int)py + (FY + 16) * scale);
            double d = Distance(cur, face);
            bool hits = d < 230 * scale && Math.Abs(cur.Y - face.Y) < 90 * scale;
            if (hits)
            {
                if (now - lastJetHit > 600) jetHitStart = now;
                lastJetHit = now; lastActivity = now; jetUntil = Math.Max(jetUntil, now + 4000);
                jetWashed += dt * 40; if (S.Tamagotchi) PetData.Washed(dt * 40);
                if (now > nextSplash) { nextSplash = now + 60; bool l = cur.X < CenterX; AddParticle("wdrop", (l ? FX + 8 : FX + 32) + rnd.Next(5), FY + 14 + rnd.Next(6), (l ? 1 : -1) * (10 + rnd.Next(14)), -12 - rnd.Next(8), 500, 90); }
            }
            if (!jetForm.Visible) jetForm.Show();
            jetForm.Draw(Spr, cur, hits ? face : new Point(cur.X + (face.X < cur.X ? -80 : 80) * scale / 3, cur.Y + 60 * scale / 3), face.X < cur.X, scale, now, hits);
        }

        // ---------------------------------------------------------- trampoline (moved where you want)
        double trampVy; PropForm trampForm; int trampScale; long trampPressUntil; bool trampPressed; int bounceCount;
        bool trampFun, upsideDown; double trampRotFrom, trampRotTo; long trampAirStart, trampAirDur; int trickDir = 1;
        const int TRAMP_W = 70, TRAMP_H = 19;
        double TrampSurface { get { return S.TrampY + 5 * scale; } }
        double TrampCenterX { get { return S.TrampX + TRAMP_W * scale / 2.0; } }
        public bool TrampolineOn { get { return S.Trampoline; } }
        public bool HoopOn { get { return S.Hoop; } }
        public void ToggleTrampoline()
        {
            S.Trampoline = !S.Trampoline;
            if (S.Trampoline && (S.TrampY == 0 || S.TrampSize != TRAMP_W))
            {
                var wa = WorkArea(); double side = CenterX - wa.Left > wa.Right - CenterX ? -1 : 1;
                S.TrampX = (int)Clamp(CenterX + side * 70 * scale - TRAMP_W * scale / 2, wa.Left, wa.Right - TRAMP_W * scale);
                S.TrampY = wa.Bottom - TRAMP_H * scale; S.TrampSize = TRAMP_W;
            }
            S.Save(); UpdateToys(Program.NowMs(), true);
        }
        // trampoline colours (bought in the shop): blue (classic), red, green, yellow, pink, violet
        static readonly Dictionary<string, int[]> TrampPal = new Dictionary<string, int[]> {
            { "red", new[] { 0xF29A9A, 0xD8343F, 0x5A1E22, 0x7A2A2E } }, { "green", new[] { 0xA9DB7E, 0x5FAE3A, 0x23402A, 0x3E6B3A } }, { "yellow", new[] { 0xF6DE8A, 0xE0B23A, 0x4A3A1A, 0x6E5A2A } },
            { "pink", new[] { 0xF7B6CF, 0xE07FA6, 0x4A2236, 0x6E3A52 } }, { "violet", new[] { 0xC8B0EC, 0x8E6FD0, 0x2E2442, 0x4A3A6E } } };
        public static int TrampColor(string k) { int[] p; return TrampPal.TryGetValue(k ?? "", out p) ? p[1] : 0x5E7FA6; }
        static void RecolorTramp(Bitmap b, string k)
        {
            int[] p; if (!TrampPal.TryGetValue(k ?? "", out p)) return;
            int[] from = { 0x8DB0D6, 0x5E7FA6, 0x2E3442, 0x4A5A70 };
            for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++) { var c = b.GetPixel(x, y); if (c.A == 0) continue; int i = Array.IndexOf(from, c.ToArgb() & 0xFFFFFF); if (i >= 0) b.SetPixel(x, y, System.Drawing.Color.FromArgb(255, (p[i] >> 16) & 255, (p[i] >> 8) & 255, p[i] & 255)); }
        }
        public void RedrawToys() { UpdateToys(Program.NowMs(), true); }
        bool TrampolineHit(double x, double prevBottom, double bottom, double vyNow)
        {
            if (!S.Trampoline || trampForm == null || !trampForm.Visible || vyNow <= 0) return false;
            double surf = TrampSurface;
            return prevBottom <= surf + 1 && bottom >= surf && x > S.TrampX + 6 * scale && x < S.TrampX + (TRAMP_W - 6) * scale;
        }
        // called by Physics while she falls
        bool TrampolineBounce(double prevFeet, long now)
        {
            if (dragging || leaving || !TrampolineHit(CenterX, prevFeet, py + FeetOffset, vy)) return false;
            py = TrampSurface - FeetOffset; trampPressUntil = now + 140;
            defY = Math.Max(defY, 0.3); defYv = 0;
            bounceCount++;
            // dropped (almost) straight: she stays on it and bounces forever; with an angle she drifts off a side
            bool straight = Math.Abs(vx) < Math.Abs(vy) * 0.3;
            if (straight) { vx = Clamp((TrampCenterX - CenterX) * 1.5, -90, 90); vy = -Clamp(Math.Abs(vy) * 0.97, 1080, 2200); }
            else { vx *= 0.95; vy = -Clamp(Math.Abs(vy) * 0.9, 900, 2200); }
            trampFun = true; laughUntil = now + 1000; omega = 0; thrown = true; fallTopY = py; impactVy = 0; flipping = false;
            // tricks: every third bounce a somersault, or a bounce on her head (back on her feet the next time)
            double a0 = NormAngle(angle);
            trampAirStart = now; trampAirDur = (long)(2 * Math.Abs(vy) / 2600 * 1000);
            trampRotFrom = a0; trampRotTo = a0;
            if (upsideDown) { trampRotTo = a0 + trickDir * 180; upsideDown = false; }
            else if (bounceCount % 3 == 0)
            {
                trickDir = rnd.Next(2) == 0 ? -1 : 1;
                if (rnd.Next(3) == 0) { trampRotTo = a0 + trickDir * 180; upsideDown = true; }
                else trampRotTo = a0 + trickDir * 360;
            }
            else { trampRotFrom = 0; trampRotTo = 0; angle = 0; }
            if (S.Tamagotchi && bounceCount == 1) PetData.Bounced();
            return true;
        }
        void UpdateTrampAir(long now)
        {
            if (!trampFun) return;
            if (dragging || grounded || tugging || hangPhase > 0) { trampFun = false; upsideDown = false; trampAirDur = 0; bounceCount = 0; return; }
            if (trampAirDur > 0)
            {
                double t = Clamp((now - trampAirStart) / (double)trampAirDur, 0, 1), e = t * t * (3 - 2 * t);
                angle = trampRotFrom + (trampRotTo - trampRotFrom) * e;
            }
        }

        // ---------------------------------------------------------- big basket hoop (stuck on the left or right edge of a screen)
        PropForm hoopForm; HoopFront hoopFront; int hoopScale; bool hoopRightDrawn, hoopDragging; long scoreUntil, lastScore, nextToyZ, lastBonk;
        List<Particle> hoopParts = new List<Particle>(); long hoopPartsLast;
        const int HOOP_W = 64, HOOP_H = 56, HOOP_M = 30;      // HOOP_M: room around the front layer for the confetti
        double HX(double x) { return S.HoopX + (S.HoopRight ? HOOP_W - x : x) * scale; }
        double HY(double y) { return S.HoopY + y * scale; }
        public void ToggleHoop()
        {
            S.Hoop = !S.Hoop;
            if (S.Hoop && (S.HoopY == 0 || S.HoopSize != HOOP_W))
            {
                var wa = WorkArea(); S.HoopRight = CenterX < wa.Left + wa.Width / 2;
                S.HoopX = S.HoopRight ? wa.Right - HOOP_W * scale : wa.Left; S.HoopY = wa.Top + wa.Height / 4; S.HoopSize = HOOP_W;
            }
            S.Save(); UpdateToys(Program.NowMs(), true);
        }
        // real hits on the two ends of the ring and on the board; true when something was touched
        bool HoopCollide(ref double cx, ref double cy, ref double vxr, ref double vyr, double rad)
        {
            if (!S.Hoop || hoopForm == null || !hoopForm.Visible || hoopDragging) return false;
            bool hit = false;
            foreach (double sx in new[] { 10.5, 61.5 })
            {
                double rx = HX(sx), ry = HY(31.5), dx = cx - rx, dy = cy - ry, d = Math.Sqrt(dx * dx + dy * dy), min = rad + 2.5 * scale;
                if (d < min && d > 0.01)
                {
                    double nx = dx / d, ny = dy / d; cx = rx + nx * min; cy = ry + ny * min;
                    double vn = vxr * nx + vyr * ny; if (vn < 0) { vxr -= 1.55 * vn * nx; vyr -= 1.55 * vn * ny; }
                    hit = true;
                }
            }
            double face = HX(6), wall = HX(0), top = HY(0), bot = HY(38);
            if (cy > top - rad * 0.5 && cy < bot + rad * 0.5)
            {
                if (!S.HoopRight && cx - rad < face && cx > wall) { cx = face + rad; if (vxr < 0) vxr = -vxr * 0.55; hit = true; }
                if (S.HoopRight && cx + rad > face && cx < wall) { cx = face - rad; if (vxr > 0) vxr = -vxr * 0.55; hit = true; }
            }
            return hit;
        }
        // she bumps into the hoop
        void FrogHoop(long now)
        {
            double cx = px + (FX + 20) * scale, cy = py + (FY + 22) * scale;
            if (!HoopCollide(ref cx, ref cy, ref vx, ref vy, 14 * scale)) return;
            px = cx - (FX + 20) * scale; py = cy - (FY + 22) * scale;
            omega = Clamp(omega + vx * 0.4, -900, 900); thrown = true;
            if (now - lastBonk > 400) { lastBonk = now; Program.Log("hoop bonk"); defX = 0.25; defXv = 0; trampFun = false; }
        }
        void HoopCheck(double x, double prevY, double y, double vyNow, bool ball)
        {
            if (!S.Hoop || hoopForm == null || !hoopForm.Visible || hoopDragging || vyNow <= 0) return;
            double a = HX(13), b = HX(59), ry = HY(31.5);
            if (prevY <= ry && y > ry && x > Math.Min(a, b) && x < Math.Max(a, b)) Score(ball);
        }
        void Score(bool ball)
        {
            long now = Program.NowMs(); if (now - lastScore < 800) return; lastScore = now; Program.Log("hoop score " + ball);
            scoreUntil = now + 1600; happyUntil = now + 2200; heartsUntil = now + 2400; lastActivity = now;
            if (!ball) laughUntil = now + 900;
            if (S.Tamagotchi) PetData.Scored(ball);
            AddParticle("coin", FX + 18, FY - 2, 0, -9, 1300, 0);
            // the hoop throws confetti all around it
            double ox = HOOP_M + (S.HoopRight ? HOOP_W - 36 : 36), oy = HOOP_M + 32;
            for (int i = 0; i < 46; i++)
            {
                double ang = rnd.NextDouble() * Math.PI * 2, sp = 25 + rnd.NextDouble() * 55;
                var p = new Particle(); p.Kind = "conf" + (1 + rnd.Next(4)); p.X = ox + Math.Cos(ang) * 6; p.Y = oy + Math.Sin(ang) * 3;
                p.VX = Math.Cos(ang) * sp; p.VY = Math.Sin(ang) * sp - 35; p.Grav = 70; p.Until = now + 1300 + rnd.Next(600);
                hoopParts.Add(p);
            }
            hoopPartsLast = now;
        }
        void DrawHoopFront(long now)
        {
            int s = scale, W = (HOOP_W + HOOP_M * 2) * s, H = (HOOP_H + HOOP_M * 2) * s;
            double dt = Math.Min(0.05, (now - hoopPartsLast) / 1000.0); hoopPartsLast = now;
            for (int i = hoopParts.Count - 1; i >= 0; i--)
            {
                var p = hoopParts[i]; p.VY += p.Grav * dt; p.X += p.VX * dt; p.Y += p.VY * dt;
                if (now > p.Until) hoopParts.RemoveAt(i);
            }
            using (var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                using (var f = Spr.OverlayBitmap("hoop_front", s, S.HoopRight)) g.DrawImage(f, HOOP_M * s, HOOP_M * s);
                foreach (var p in hoopParts)
                {
                    Rectangle r; if (!Spr.Overlays.TryGetValue(p.Kind, out r)) continue;
                    g.DrawImage(Spr.Over, new Rectangle((int)p.X * s, (int)p.Y * s, r.Width * s, r.Height * s), r, GraphicsUnit.Pixel);
                }
                hoopFront.SetImage(bmp, S.HoopX - HOOP_M * s, S.HoopY - HOOP_M * s);
            }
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
                    trampForm = new PropForm(Spr);
                    trampForm.Dragged += delegate (Point p) { S.TrampX = p.X; S.TrampY = p.Y; };
                    trampForm.Dropped += delegate (Point p) { S.TrampX = p.X; S.TrampY = p.Y; trampVy = 0; S.Save(); };
                    trampForm.Removed += delegate { ToggleTrampoline(); };
                }
                var twa = Screen.FromPoint(new Point(S.TrampX + TRAMP_W * scale / 2, Math.Max(0, S.TrampY))).WorkingArea; int tfloor = twa.Bottom - TRAMP_H * scale;
                if (!trampForm.Dragging && S.TrampY != tfloor)
                {
                    if (S.TrampY < tfloor) { trampVy += 2600 * 0.016; S.TrampY = (int)Math.Min(tfloor, S.TrampY + trampVy * 0.016); if (S.TrampY >= tfloor) { trampVy = 0; trampPressUntil = now + 120; S.Save(); } }
                    else S.TrampY = tfloor;
                    Native.Move(trampForm, S.TrampX, S.TrampY);
                }
                bool pressed = trampPressUntil > now;
                if (force || !trampForm.Visible || pressed != trampPressed || trampScale != scale)
                {
                    trampPressed = pressed; trampScale = scale;
                    using (var b = Spr.OverlayBitmap(pressed ? "tramp_press" : "tramp", scale, false)) { RecolorTramp(b, PetData.TrampColor); trampForm.SetImage(b, S.TrampX, S.TrampY); }
                    if (!trampForm.Visible) trampForm.Show();
                }
            }
            else if (trampForm != null && trampForm.Visible) trampForm.Hide();
            // hoop: the back layer (board, ring, net) behind her, the front of the ring and the net in front of her
            if (S.Hoop && visible)
            {
                if (hoopForm == null)
                {
                    hoopForm = new PropForm(Spr); hoopFront = new HoopFront();
                    hoopForm.Grabbed += delegate { hoopDragging = true; };
                    hoopForm.Removed += delegate { ToggleHoop(); };
                    hoopForm.Dragged += delegate (Point p)
                    {
                        var scr = Screen.FromPoint(new Point(p.X + HOOP_W * scale / 2, p.Y)).Bounds;
                        S.HoopRight = p.X + HOOP_W * scale / 2 > scr.Left + scr.Width / 2;
                        S.HoopX = p.X; S.HoopY = p.Y;
                        Native.Move(hoopFront, p.X - HOOP_M * scale, p.Y - HOOP_M * scale);
                    };
                    hoopForm.Dropped += delegate (Point p)
                    {   // sticks to the nearest side of that screen, like on a wall
                        hoopDragging = false;
                        var b = Screen.FromPoint(new Point(p.X + HOOP_W * scale / 2, Math.Max(p.Y, 0))).WorkingArea;
                        S.HoopRight = p.X + HOOP_W * scale / 2 > b.Left + b.Width / 2;
                        S.HoopX = S.HoopRight ? b.Right - HOOP_W * scale : b.Left;
                        S.HoopY = (int)Clamp(p.Y, b.Top, b.Bottom - HOOP_H * scale - 40 * scale);
                        S.Save(); UpdateToys(Program.NowMs(), true);
                    };
                }
                if (force || !hoopForm.Visible || hoopRightDrawn != S.HoopRight || hoopScale != scale)
                {
                    hoopRightDrawn = S.HoopRight; hoopScale = scale;
                    using (var b = Spr.OverlayBitmap("hoop_back", scale, S.HoopRight)) hoopForm.SetImage(b, S.HoopX, S.HoopY);
                    if (!hoopForm.Visible) hoopForm.Show();
                    DrawHoopFront(now);
                    if (!hoopFront.Visible) hoopFront.Show();
                    nextToyZ = 0;
                }
                else if (hoopParts.Count > 0) DrawHoopFront(now);
            }
            else
            {
                if (hoopForm != null && hoopForm.Visible) hoopForm.Hide();
                if (hoopFront != null && hoopFront.Visible) hoopFront.Hide();
            }
            // keep the layers in order: trampoline and back of the hoop behind her, front of the hoop in front
            if (now > nextToyZ)
            {
                nextToyZ = now + 300;
                const uint F = 0x0001 | 0x0002 | 0x0010;
                if (trampForm != null && trampForm.Visible) Native.SetWindowPos(trampForm.Handle, Handle, 0, 0, 0, 0, F);
                if (hoopForm != null && hoopForm.Visible) Native.SetWindowPos(hoopForm.Handle, Handle, 0, 0, 0, 0, F);
                if (hoopFront != null && hoopFront.Visible) Native.SetWindowPos(hoopFront.Handle, new IntPtr(-1), 0, 0, 0, 0, F);
            }
        }
        void HideToys()
        {
            if (trampForm != null && trampForm.Visible) trampForm.Hide();
            if (hoopForm != null && hoopForm.Visible) hoopForm.Hide();
            if (hoopFront != null && hoopFront.Visible) hoopFront.Hide();
            if (ballForm != null && ballForm.Visible) ballForm.Hide();
            if (showerForm != null && showerForm.Visible) showerForm.Hide();
            if (jetForm != null && jetForm.Visible) jetForm.Hide();
            if (confForm != null && confForm.Visible) confForm.Hide();
            HideDecos();
            if (sbubForm != null && sbubForm.Visible) sbubForm.Hide();
            if (wandForm != null && wandForm.Visible) wandForm.Hide();
            if (frisForm != null && frisForm.Visible) frisForm.Hide();
            if (visForm != null && visForm.Visible) visForm.Hide();
            if (tubBack != null && tubBack.Visible) tubBack.Hide();
            if (tubFront != null && tubFront.Visible) tubFront.Hide();
        }
    }

    // the nozzle in your hand and the water stream (a window just big enough for both)
    class JetForm : Form
    {
        public JetForm(Sprites spr) { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; Cursor = spr.GrabHand; }
        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOPMOST; return cp; } }
        protected override bool ShowWithoutActivation { get { return true; } }
        public void Draw(Sprites spr, Point cur, Point target, bool left, int s, long now, bool hits)
        {
            Rectangle nz = spr.Overlays["jet"], dr = spr.Overlays["wdot"], dr2 = spr.Overlays["wdot2"];
            // nozzle: its back end under the cursor, pointing toward the target
            int nw = nz.Width * s, nh = nz.Height * s;
            int noseX = left ? cur.X - nw + 2 * s : cur.X + nw - 2 * s, noseY = cur.Y;
            int x0 = Math.Min(Math.Min(cur.X - nw, target.X), noseX) - 10 * s, y0 = Math.Min(Math.Min(cur.Y - nh, target.Y), noseY) - 10 * s;
            int x1 = Math.Max(Math.Max(cur.X + nw, target.X), noseX) + 10 * s, y1 = Math.Max(Math.Max(cur.Y + nh, target.Y), noseY) + 10 * s;
            using (var bmp = new Bitmap(x1 - x0, y1 - y0, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                // the stream: lots of drops along a slight arc, moving forward
                double dx = target.X - noseX, dy = target.Y - noseY, len = Math.Max(1, Math.Sqrt(dx * dx + dy * dy));
                int n = (int)(len / (2.2 * s));
                for (int i = 0; i < n; i++)
                {
                    double t = ((i + (now / 16.0) % 1.0) / n), wob = Math.Sin(i * 1.7 + now / 60.0) * 1.3 * s, sag = Math.Sin(t * Math.PI) * (hits ? 6 : 14) * s;
                    double x = noseX + dx * t - dy / len * wob, y = noseY + dy * t + dx / len * wob + sag;
                    var d = i % 3 == 0 ? dr2 : dr;
                    g.DrawImage(spr.Over, new Rectangle((int)x - x0, (int)y - y0, d.Width * s, d.Height * s), d, GraphicsUnit.Pixel);
                    if (i % 2 == 0) g.DrawImage(spr.Over, new Rectangle((int)x - x0 + s, (int)y - y0 + s, d.Width * s, d.Height * s), d, GraphicsUnit.Pixel);
                }
                var dst = new Rectangle(left ? cur.X - nw + 2 * s - x0 : cur.X - 2 * s - x0, cur.Y - nh / 2 - y0, nw, nh);
                if (left) g.DrawImage(spr.Over, new Rectangle(dst.Right, dst.Y, -dst.Width, dst.Height), nz, GraphicsUnit.Pixel);
                else g.DrawImage(spr.Over, dst, nz, GraphicsUnit.Pixel);
                using (var b = new SolidBrush(Color.FromArgb(1, 0, 0, 0))) g.FillEllipse(b, cur.X - x0 - 8 * s, cur.Y - y0 - 8 * s, 16 * s, 16 * s);   // keeps the hand cursor
                Native.Present(this, bmp, x0, y0);
            }
        }
    }

    // front layer of the hoop (click-through): front of the ring, the net, confetti
    class HoopFront : OverlayForm
    {
        public void SetImage(Bitmap b, int x, int y) { Native.Present(this, b, x, y); }
    }

    // ------------------------------------------------------------------ a toy you can pick up and move (trampoline, hoop)
    class PropForm : Form
    {
        public event Action<Point> Dragged, Dropped; public event Action Grabbed, Removed;
        bool down; Point grabAt;
        public bool Dragging { get { return down; } }
        Cursor open, grab;
        public PropForm(Sprites spr) { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; open = spr.OpenHand; grab = spr.GrabHand; Cursor = open; }
        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOPMOST; return cp; } }
        protected override bool ShowWithoutActivation { get { return true; } }
        public void SetImage(Bitmap b, int x, int y) { Native.Present(this, b, x, y); if (Width != b.Width || Height != b.Height) Size = b.Size; }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Right) { if (Removed != null) Removed(); return; } if (e.Button != MouseButtons.Left) return; down = true; grabAt = e.Location; Cursor = grab; if (Grabbed != null) Grabbed(); }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!down) return;
            var c = Cursor.Position; var p = new Point(c.X - grabAt.X, c.Y - grabAt.Y);
            Native.Move(this, p.X, p.Y); if (Dragged != null) Dragged(p);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!down) return; down = false; Cursor = open;
            var c = Cursor.Position; if (Dropped != null) Dropped(new Point(c.X - grabAt.X, c.Y - grabAt.Y));
        }
    }

    // ------------------------------------------------------------------ the ball: in your hand, thrown, rolling
    class BallForm : Form
    {
        FrogForm frog; bool down; Point grab; Queue<KeyValuePair<long, Point>> trail = new Queue<KeyValuePair<long, Point>>();
        int s = -1, step = -1; string skinKey = "";
        Dictionary<int, Bitmap> cache = new Dictionary<int, Bitmap>();
        bool inHand;
        public string Sprite;                                       // "frisbee": a flat spinning frisbee instead of the ball
        public event Action Grabbed; public event Action<Point> Moved; public event Action<double, double> Released;
        int fstep = -1;
        public void PlaceSprite(double cx, double cy, int scale, Sprites spr, long now)
        {
            int f = (int)((now / 90) % 2);
            if (f != fstep || !Visible || scale != s)
            {
                fstep = f; s = scale; Rectangle r = spr.Overlays[Sprite + f];
                using (var b = new Bitmap(r.Width * scale, r.Height * scale, PixelFormat.Format32bppArgb))
                using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(spr.Over, new Rectangle(0, 0, b.Width, b.Height), r, GraphicsUnit.Pixel); Native.Present(this, b, (int)cx - b.Width / 2, (int)cy - b.Height / 2); if (Width != b.Width) Size = b.Size; }
            }
            else if (!down) Native.Move(this, (int)cx - Width / 2, (int)cy - Height / 2);
        }
        public BallForm(FrogForm f) { frog = f; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; Cursor = f.Spr.OpenHand; }
        // closed hand while the ball is held (in your hand, or being dragged), open hand otherwise
        public void SetHeld(bool held) { if (held == inHand) return; inHand = held; Cursor = held ? frog.Spr.GrabHand : frog.Spr.OpenHand; }
        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOPMOST; return cp; } }
        protected override bool ShowWithoutActivation { get { return true; } }
        // the ball sprite turned by a 16th of a turn at a time, pixel by pixel (keeps the pixel art look)
        Bitmap Frame(Sprites spr, int scale, int st)
        {
            Bitmap b; if (cache.TryGetValue(st, out b)) return b;
            var src = BallSource(spr);
            int rw = src.Width, rh = src.Height;
            double a = -st * Math.PI / 8, ca = Math.Cos(a), sa = Math.Sin(a), c0 = (rw - 1) / 2.0, c1 = (rh - 1) / 2.0;
            var small = new Bitmap(rw, rh, PixelFormat.Format32bppArgb);
            for (int y = 0; y < rh; y++) for (int x = 0; x < rw; x++)
            {
                double dx = x - c0, dy = y - c1;
                int sx = (int)Math.Round(c0 + dx * ca - dy * sa), sy = (int)Math.Round(c1 + dx * sa + dy * ca);
                if (sx < 0 || sy < 0 || sx >= rw || sy >= rh) continue;
                var col = src.GetPixel(sx, sy);
                if (col.A > 0) small.SetPixel(x, y, col);
            }
            for (int y = 0; y < rh; y++) for (int x = 0; x < rw; x++)
                if (src.GetPixel(x, y).A > 0 && small.GetPixel(x, y).A == 0) small.SetPixel(x, y, src.GetPixel(x, y));   // keep it round
            src.Dispose(); var r = new Rectangle(0, 0, rw, rh);
            b = new Bitmap(r.Width * scale, r.Height * scale, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(small, new Rectangle(0, 0, b.Width, b.Height)); }
            small.Dispose(); cache[st] = b; return b;
        }
        // the ball picture for the chosen style and size (small: every other pixel, big: doubled)
        Bitmap BallSource(Sprites spr)
        {
            var p = frog.PetData; Rectangle r;
            if (!spr.Overlays.TryGetValue(string.IsNullOrEmpty(p.BallSkin) ? "ball" : "ball_" + p.BallSkin, out r)) r = spr.Overlays["ball"];
            int z = p.BallSize == 2 ? 2 : 1;
            if (p.BallSize == 0)
            {
                var keep = new List<int>(); for (int i = 0; i < r.Width; i++) if (i % 2 == 0 || i == r.Width / 2) keep.Add(i);
                var b0 = new Bitmap(keep.Count, keep.Count, PixelFormat.Format32bppArgb);
                for (int y = 0; y < keep.Count; y++) for (int x = 0; x < keep.Count; x++) b0.SetPixel(x, y, spr.Over.GetPixel(r.X + keep[x], r.Y + Math.Min(r.Height - 1, keep[y])));
                return b0;
            }
            var b = new Bitmap(r.Width * z, r.Height * z, PixelFormat.Format32bppArgb);
            for (int y = 0; y < r.Height * z; y++) for (int x = 0; x < r.Width * z; x++) b.SetPixel(x, y, spr.Over.GetPixel(r.X + x / z, r.Y + y / z));
            return b;
        }
        public void Place(double cx, double cy, int scale, Sprites spr, double angle)
        {
            string key = frog.PetData.BallSkin + "|" + frog.PetData.BallSize;
            if (key != skinKey) { skinKey = key; s = -1; }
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
        public event Action RightClicked;
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Right) { if (RightClicked != null) RightClicked(); else frog.PutBallAway(); return; } if (e.Button != MouseButtons.Left) return; down = true; grab = e.Location; trail.Clear(); if (Grabbed != null) Grabbed(); else frog.BallGrab(); }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!down) return;
            var p = Cursor.Position; var c = new Point(p.X - grab.X + Width / 2, p.Y - grab.Y + Height / 2);
            long now = Program.NowMs(); trail.Enqueue(new KeyValuePair<long, Point>(now, c)); while (trail.Count > 0 && now - trail.Peek().Key > 80) trail.Dequeue();
            if (Moved != null) Moved(c); else frog.BallMove(c); Native.Move(this, c.X - Width / 2, c.Y - Height / 2);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!down) return; down = false;
            double vx = 0, vy = 0;
            if (trail.Count >= 2 && Program.NowMs() - trail.ToArray()[trail.Count - 1].Key < 90)
            { var a = trail.ToArray(); var f = a[0]; var l = a[a.Length - 1]; double dt = Math.Max(1, l.Key - f.Key) / 1000.0; vx = (l.Value.X - f.Value.X) / dt; vy = (l.Value.Y - f.Value.Y) / dt; }
            if (Released != null) Released(vx, vy); else frog.BallRelease(vx, vy);
        }
    }
}
