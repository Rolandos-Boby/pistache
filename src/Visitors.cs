// Rare visitors: a snail, a ladybird, a butterfly or a cricket crosses the bottom of the screen once or twice a day.
// Pistache watches them go by; a click on one gives a little present.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace Pistache
{
    partial class FrogForm
    {
        VisitorForm visForm; bool visOn, visLeaving, visGifted; string visKind; double visX, visY, visVX, visVY, visGround, visPh, visLift; long nextVisitAt, visHopAt, visStart;
        static readonly string[] VisitorKinds = { "snail", "lady", "butter", "cricket" };
        void UpdateVisitor(long now, double dt)
        {
            if (!S.Tamagotchi) { if (visOn) EndVisitor(); return; }
            if (nextVisitAt == 0) nextVisitAt = now + (30 + rnd.Next(60)) * 60000L;       // the first one after 30 to 90 minutes
            if (!visOn)
            {
                if (now > nextVisitAt && !dragging) StartVisitor(VisitorKinds[rnd.Next(VisitorKinds.Length)]);
                return;
            }
            var wa = WorkArea(); var vs = SystemInformation.VirtualScreen;
            double sc = scale / 3.0;
            visGround = wa.Bottom;
            switch (visKind)
            {
                case "snail": visX += visVX * dt; visY = visGround; break;                             // slow and steady
                case "lady": visX += visVX * dt; visY = visGround; break;                              // trots along
                case "cricket":                                                                         // hops
                    if (visY >= visGround && now > visHopAt) { visVY = -(320 + rnd.Next(120)) * sc; visHopAt = now + 900 + rnd.Next(600); }
                    visVY += 1500 * sc * dt; visX += (visY < visGround ? visVX * 2.4 : 0) * dt; visY += visVY * dt;
                    if (visY > visGround) { visY = visGround; visVY = 0; }
                    break;
                case "butter":                                                                          // flutters up and down
                    visX += visVX * dt; visPh += dt;
                    if (visLeaving) visLift += 90 * scale * dt;                                         // flies away up
                    visY = visGround - visLift - (60 + 30 * Math.Sin(visPh * 1.3)) * scale - Math.Abs(Math.Sin(visPh * 7)) * 6 * scale;
                    break;
            }
            if (visX < vs.Left - 60 * scale || visX > vs.Right + 60 * scale || visY < vs.Top - 60) { EndVisitor(); return; }
            // she looks at it; a little curious when it comes close
            if (Math.Abs(visX - CenterX) < 90 * scale && !visGifted && now % 4000 < 30) lastActivity = now;
            string spr = "vis_" + visKind + ((now / (visKind == "snail" ? 500 : visKind == "butter" ? 110 : 200)) % 2);
            bool left = visVX < 0;
            if (!visForm.Visible) visForm.Show();
            visForm.Draw(Spr, spr, (int)visX, (int)visY, scale, visKind == "cricket" ? left : !left, visKind == "butter");
        }
        public void StartVisitor(string kind)
        {
            long now = Program.NowMs();
            var wa = WorkArea(); bool fromLeft = CenterX > wa.Left + wa.Width / 2;
            double sc = scale / 3.0, speed = kind == "snail" ? 14 : kind == "lady" ? 48 : kind == "cricket" ? 40 : 70;
            visKind = kind; visOn = true; visLeaving = false; visGifted = false; visStart = now; visPh = 0; visVY = 0; visLift = 0;
            visX = fromLeft ? wa.Left - 20 * scale : wa.Right + 20 * scale; visVX = (fromLeft ? 1 : -1) * speed * sc * 3;
            visGround = wa.Bottom; visY = visGround;
            nextVisitAt = now + (4 + rnd.Next(7)) * 3600000L;                                          // once or twice a day
            if (visForm == null) { visForm = new VisitorForm(); visForm.Clicked += delegate { GiftFromVisitor(); }; }
        }
        void EndVisitor() { visOn = false; if (visForm != null) visForm.Hide(); }
        // a click on the visitor: a little present, and it leaves happy
        void GiftFromVisitor()
        {
            if (!visOn || visGifted) return;
            long now = Program.NowMs(); visGifted = true; visLeaving = true;
            int coins = 3 + rnd.Next(6);
            if (S.Tamagotchi) { PetData.Coins += coins; if (rnd.Next(3) == 0) PetData.Add(rnd.Next(2) == 0 ? "sauterelle" : "libellule", 1); PetData.Save(); }
            AddParticle("coin", FX + 18, FY - 2, 0, -9, 1300, 0); heartsUntil = now + 2200; happyUntil = now + 2000; lastActivity = now;
            visVX *= visKind == "snail" ? 3 : 1.8;
            if (tray != null) tray.Notify("Un cadeau !", "Le visiteur a laissé " + coins + " petites pièces.");
        }
    }

    // a visitor window (clickable)
    class VisitorForm : Form
    {
        public event Action Clicked;
        public VisitorForm() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; Cursor = Cursors.Hand; }
        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOPMOST; return cp; } }
        protected override bool ShowWithoutActivation { get { return true; } }
        public void Draw(Sprites spr, string key, int cx, int bottom, int s, bool flip, bool centerY)
        {
            Rectangle r; if (!spr.Overlays.TryGetValue(key, out r)) return;
            int pad = 3 * s;
            using (var bmp = new Bitmap(r.Width * s + pad * 2, r.Height * s + pad * 2, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                var dst = new Rectangle(pad, pad, r.Width * s, r.Height * s);
                if (flip) g.DrawImage(spr.Over, new Rectangle(dst.Right, dst.Y, -dst.Width, dst.Height), r, GraphicsUnit.Pixel); else g.DrawImage(spr.Over, dst, r, GraphicsUnit.Pixel);
                using (var b = new SolidBrush(Color.FromArgb(1, 0, 0, 0))) g.FillRectangle(b, 0, 0, bmp.Width, bmp.Height);     // easy to click
                Native.Present(this, bmp, cx - bmp.Width / 2, centerY ? bottom - bmp.Height / 2 : bottom - bmp.Height + pad);
            }
        }
        protected override void OnMouseUp(MouseEventArgs e) { if (e.Button == MouseButtons.Left && Clicked != null) Clicked(); }
    }
}
