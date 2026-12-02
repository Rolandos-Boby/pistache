// The water tub: put it on the floor, throw her in, she splashes and swims happily; waves on the water.
// Its back is behind her, the water and the front wall in front of her (she is half in the water).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace Pistache
{
    partial class FrogForm
    {
        PropForm tubBack; OverlayForm tubFront; bool inTub; double tubWave, tubSwim, tubVy; long tubEnterAt, nextTubSplash, lastTubDraw; int tubScaleDrawn = -1;
        const int TUB_W = 58, TUB_H = 26;
        public bool TubOn { get { return S.Tub; } }
        public void ToggleTub()
        {
            S.Tub = !S.Tub;
            if (S.Tub)
            {
                var wa = WorkArea(); double side = CenterX - wa.Left > wa.Right - CenterX ? -1 : 1;
                S.TubX = (int)Clamp(CenterX + side * 80 * scale - TUB_W * scale / 2, wa.Left, wa.Right - TUB_W * scale);
                S.TubY = wa.Top + 40;                        // it falls down to the floor
                tubVy = 0;
            }
            else if (inTub) LeaveTub();
            S.Save(); tubScaleDrawn = -1;
        }
        Rectangle TubRect { get { return new Rectangle(S.TubX, S.TubY, TUB_W * scale, TUB_H * scale); } }
        // she falls into it
        bool TubCatch(double prevFeet, long now)
        {
            if (!S.Tub || tubBack == null || !tubBack.Visible || dragging || vy <= 0 || inTub) return false;
            double rim = S.TubY + 6 * scale, feet = py + FeetOffset;
            if (prevFeet > rim + 2 || feet < rim) return false;
            if (CenterX < S.TubX + 9 * scale || CenterX > S.TubX + (TUB_W - 9) * scale) return false;
            inTub = true; tubEnterAt = now; tubWave = 1; tubSwim = CenterX - (S.TubX + TUB_W * scale / 2.0);
            vx = 0; vy = 0; thrown = false; grounded = true; rolling = false; flipping = false; angle = 0; omega = 0; platform = IntPtr.Zero;
            for (int i = 0; i < 14; i++) AddParticle("wdrop", FX + 6 + rnd.Next(28), FY + 22, (rnd.NextDouble() - 0.5) * 40, -18 - rnd.Next(14), 700, 90);   // splash!
            happyUntil = now + 1500; lastActivity = now;
            if (S.Tamagotchi) { PetData.Washed(15); PetData.Joy = Math.Min(100, PetData.Joy + 8); }
            return true;
        }
        void LeaveTub() { inTub = false; grounded = false; thrown = true; fallTopY = py; vy = -300; }
        void UpdateTub(long now, double dt)
        {
            bool visible = allowShow && !hiddenFull && S.Tub;
            if (!visible) { if (tubBack != null && tubBack.Visible) tubBack.Hide(); if (tubFront != null && tubFront.Visible) tubFront.Hide(); if (!S.Tub && inTub) LeaveTub(); return; }
            if (tubBack == null)
            {
                tubBack = new PropForm(Spr); tubFront = new OverlayForm();
                tubBack.Dragged += delegate (Point p) { if (inTub) LeaveTub(); S.TubX = p.X; S.TubY = p.Y; tubVy = 0; Native.Move(tubFront, p.X, p.Y); };
                tubBack.Dropped += delegate (Point p) { S.TubX = p.X; S.TubY = p.Y; tubVy = 0; S.Save(); };
                tubBack.Removed += delegate { ToggleTub(); };                                       // right click: put it away
            }
            // it always falls down onto the floor (bottom of the screen)
            var wa = Screen.FromPoint(new Point(S.TubX + TUB_W * scale / 2, Math.Max(0, S.TubY))).WorkingArea;
            double floor = wa.Bottom - TUB_H * scale;
            bool falling = false;
            if (!tubBack.Dragging && S.TubY < floor) { falling = true; tubVy += 2600 * dt; S.TubY = (int)Math.Min(floor, S.TubY + tubVy * dt); if (S.TubY >= floor) { tubVy = 0; S.Save(); tubScaleDrawn = -1; } }
            else if (!tubBack.Dragging && S.TubY > floor) { S.TubY = (int)floor; tubScaleDrawn = -1; }
            // in the water: bobbing, paddling from side to side
            if (inTub)
            {
                tubSwim += Math.Sin((now - tubEnterAt) / 900.0) * 18 * dt * scale;
                double lim = (TUB_W / 2.0 - 21) * scale; tubSwim = Clamp(tubSwim, -lim, lim);   // stays inside the tub
                px = S.TubX + TUB_W * scale / 2.0 + tubSwim - (FX + 20) * scale;
                py = S.TubY + 21 * scale - FeetOffset + Math.Sin(now / 260.0) * 1.2 * scale;
                tubWave = Math.Max(0.25, tubWave - dt * 0.5);
                lastActivity = now;
                if (now > nextTubSplash)
                {   // little splashes now and then (more right after she jumped in), falling on the sides
                    bool fresh = now - tubEnterAt < 2500;
                    nextTubSplash = now + (fresh ? 180 : 450 + rnd.Next(600));
                    for (int i = 0; i < (fresh ? 3 : 2); i++) { bool l = rnd.Next(2) == 0; AddParticle("wdrop", l ? FX + 4 + rnd.Next(6) : FX + 30 + rnd.Next(6), FY + 24, (l ? -1 : 1) * (8 + rnd.Next(10)), -14 - rnd.Next(10), 650, 70); }
                    if (S.Tamagotchi) PetData.Washed(0.5);
                }
            }
            else tubWave = Math.Max(0, tubWave - dt * 0.7);
            // draw (the waves move: redraw often)
            if (tubBack.Dragging) { Native.Move(tubFront, tubBack.Left, tubBack.Top); return; }
            if (falling && tubBack.Visible && tubScaleDrawn == scale) { Native.Move(tubBack, S.TubX, S.TubY); Native.Move(tubFront, S.TubX, S.TubY); return; }
            if (tubScaleDrawn != scale || now - lastTubDraw > 60)
            {
                lastTubDraw = now; tubScaleDrawn = scale;
                using (var b = TubBitmap(false, now)) tubBack.SetImage(b, S.TubX, S.TubY);
                using (var b = TubBitmap(true, now)) Native.Present(tubFront, b, S.TubX, S.TubY);
                if (!tubBack.Visible) tubBack.Show(); if (!tubFront.Visible) tubFront.Show();
                const uint F = 0x0001 | 0x0002 | 0x0010;
                Native.SetWindowPos(tubBack.Handle, Handle, 0, 0, 0, 0, F);                         // back behind her
                Native.SetWindowPos(tubFront.Handle, new IntPtr(-1), 0, 0, 0, 0, F);                // water and front in front of her
            }
        }
        // the tub in pixel art: blue plastic, an oval rim seen a little from above; the water surface waves
        Bitmap TubBitmap(bool front, long now)
        {
            int s = scale, W = TUB_W, H = TUB_H;
            var small = new Bitmap(W, H, PixelFormat.Format32bppArgb);
            {
                Action<int, int, int, int> px1 = delegate (int x, int y, int c, int a) { if (x >= 0 && y >= 0 && x < W && y < H) small.SetPixel(x, y, System.Drawing.Color.FromArgb(a, (c >> 16) & 255, (c >> 8) & 255, c & 255)); };
                double cx = W / 2.0 - 0.5, ry = 5, rx = W / 2.0 - 1.5, rimY = 6;
                Func<int, int, bool> inBody = delegate (int x, int y) { if (y < rimY || y > H - 2) return false; double t = (y - rimY) / (H - 2 - rimY); double half = rx - t * 4; return Math.Abs(x - cx) <= half; };
                Func<int, int, double> ell = delegate (int x, int y) { return Math.Pow((x - cx) / rx, 2) + Math.Pow((y - rimY) / ry, 2); };
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    double e = ell(x, y);
                    bool body = inBody(x, y) && y >= rimY;
                    if (!front)
                    {   // back: inner wall (darker) inside the oval, and the back half of the rim
                        if (e <= 1 && y < rimY + 0.5) { px1(x, y, e > 0.72 ? (e > 0.9 ? 0x0E0D15 : 0x8DB8F0) : 0x2F5FA8, 255); continue; }
                        if (body) px1(x, y, 0x2F5FA8, 255);
                    }
                    else
                    {   // front: the water (a little transparent), the front half of the rim, the front wall
                        double wave = Math.Sin(x * 0.5 + now / 180.0) * (0.6 + tubWave * 1.4) + Math.Sin(x * 0.23 - now / 300.0) * 0.5;
                        double surface = rimY - 1 + wave;
                        if (e <= 1 && y >= rimY - 3 && y >= surface && e <= 0.72) px1(x, y, Math.Abs(y - surface) < 1 ? 0xE8F7FF : 0x7CC8F0, 190);
                        if (e <= 1 && e > 0.72 && y >= rimY) px1(x, y, e > 0.9 ? 0x0E0D15 : 0x8DB8F0, 255);
                        else if (body && e > 1)
                        {
                            bool edge = !inBody(x - 1, y) || !inBody(x + 1, y) || y == H - 2;
                            px1(x, y, edge ? 0x0E0D15 : (y > H - 6 ? 0x2F5FA8 : (x - cx < -rx + 8 ? 0x6EA8E8 : 0x4F8FD8)), 255);
                        }
                    }
                }
                if (front) for (int x = 6; x < W - 6; x++) { double h = Math.Sin(x * 1.3) * 0.5 + 0.5; if (h > 0.85) px1(x, H - 9, 0x8DB8F0, 255); }   // a little shine on the front
            }
            var b = new Bitmap(W * s, H * s, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(small, new Rectangle(0, 0, W * s, H * s)); }
            small.Dispose();
            return b;
        }
    }
}
