// Outfits, ground decorations (with an editing mode), the pouf and bed time, soap bubbles and the frisbee.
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
        // ---------------------------------------------------------- outfits painted on her lower body (they follow every frame)
        Dictionary<string, Bitmap> outfitCache = new Dictionary<string, Bitmap>();
        static bool IsBody(int rgb) { return Array.IndexOf(Looks.BaseGreens, rgb) >= 0 || Array.IndexOf(Looks.BaseBelly, rgb) >= 0; }
        public Bitmap OutfitLayer(string frame, string outfit, string mask)
        {
            string key = Spr.Stage + "|" + frame + "|" + outfit + "|" + mask;
            Bitmap cached; if (outfitCache.TryGetValue(key, out cached)) return cached;
            if (outfitCache.Count > 400) { foreach (var b in outfitCache.Values) b.Dispose(); outfitCache.Clear(); }
            var sheet = Spr.StageBase(Spr.Stage); var src = Spr.FrameRect(frame);
            int st = Math.Min(Spr.Stage, Spr.StageEyeX.Length - 1);
            int m = Spr.Mouth.Y; double ex = Spr.StageEyeX[st], ey = Spr.StageEyeY[st], er = Spr.StageEyeR[st];
            var bmp = new Bitmap(40, 40, PixelFormat.Format32bppArgb);
            for (int y = 0; y < 40; y++) for (int x = 0; x < 40; x++)
            {
                var c = sheet.GetPixel(src.X + x, src.Y + y); if (c.A == 0) continue;
                int rgb = c.ToArgb() & 0xFFFFFF; bool body = IsBody(rgb); int col = -1;
                if (outfit == "tux" && body && y >= m - 1)
                {
                    if (y == m + 1 && x >= 17 && x <= 23) col = 0xD8343F;
                    else if ((y == m || y == m + 2) && (x == 17 || x == 23)) col = 0xD8343F;
                    else if (x >= 16 && x <= 24 && y >= m) col = x == 20 && (y == m + 5 || y == m + 8 || y == m + 11) ? 0x2A2A33 : 0xF7F7F2;
                    else if ((x == 15 || x == 25) && y >= m && y < m + 10) col = 0x4A4A57;
                    else col = y > m + 12 ? 0x1E1E28 : 0x2A2A33;
                }
                if (outfit == "overalls" && body && y >= m)
                {
                    if (y < m + 4) { if (x == 12 || x == 13 || x == 27 || x == 28) col = 0x4F78B8; }
                    else if ((x == 13 || x == 27) && y == m + 4) col = 0xF2C94C;
                    else if (y >= m + 6 && y <= m + 9 && x >= 17 && x <= 23) col = y == m + 6 ? 0x3A5F9A : 0x4F78B8;
                    else col = (x + y) % 7 == 0 ? 0x6A8FCC : 0x4F78B8;
                }
                if (outfit == "lei" && x >= 3 && x <= 36)
                {   // a rounded flower necklace from one side to the other
                    int ly = m - 1 + (int)Math.Round(-3 * Math.Pow((x - 20) / 17.0, 2) + 3);
                    int[] cols = { 0xF08CB0, 0xF6D55C, 0xFFFFFF, 0x6EC1F0 };
                    if (y >= ly - 1 && y <= ly + 1) col = y == ly && x % 3 == 1 ? 0xF6D55C : cols[(x / 3) % 4];
                    else if (y == ly + 2 && x % 3 == 0) col = 0x5FAE3A;
                }
                if (mask == "hero")
                {   // a little superhero mask around her eyes
                    double dl = Math.Sqrt((x + 0.5 - (20 - ex)) * (x + 0.5 - (20 - ex)) + (y + 0.5 - ey) * (y + 0.5 - ey)), dr = Math.Sqrt((x + 0.5 - (20 + ex)) * (x + 0.5 - (20 + ex)) + (y + 0.5 - ey) * (y + 0.5 - ey));
                    bool inEye = dl < er - 0.4 || dr < er - 0.4;
                    bool band = y >= ey - 3 && y <= ey + 2 && (dl < er + 2 || dr < er + 2 || (y >= ey - 2 && y <= ey && x > 20 - ex + er - 1 && x < 20 + ex - er + 1));
                    if (band && !inEye) col = (dl < er + 1.2 || dr < er + 1.2 || (y == ey - 1 && x > 15 && x < 25)) ? 0x2A2A33 : 0x0E0D15;
                }
                if (col >= 0) bmp.SetPixel(x, y, System.Drawing.Color.FromArgb(255, (col >> 16) & 255, (col >> 8) & 255, col & 255));
            }
            outfitCache[key] = bmp; return bmp;
        }
        // a small picture of her wearing it (for the shop)
        public Bitmap OutfitPreview(string outfit, string mask)
        {
            var b = new Bitmap(40, 40, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b)) { g.DrawImage(Spr.Sheets[0], new Rectangle(0, 0, 40, 40), Spr.FrameRect("idle_0_0_0"), GraphicsUnit.Pixel); g.DrawImage(OutfitLayer("idle_0_0_0", outfit, mask), 0, 0); }
            return b;
        }

        // ---------------------------------------------------------- decorations: little tufts, mushrooms, pebbles, poufs
        class DecoPiece { public string Kind; public int X; public DecoForm Back, Front; public bool Auto, Carry; }
        List<DecoPiece> decos; bool decoEditing; long nextDecoZ;
        public bool DecoEditing { get { return decoEditing; } }
        public static readonly string[] DecoKinds = { "grass", "flowers", "mushred", "mushyellow", "pebbles", "pouf_plain", "pouf_blue", "pouf_pink", "pouf_violet", "pouf_yellow", "pouf_green", "pouf_red" };
        static bool IsPouf(string k) { return k.StartsWith("pouf_"); }
        void LoadDecos()
        {
            if (decos != null) return;
            decos = new List<DecoPiece>();
            foreach (var part in (PetData.Decos ?? "").Split(';'))
            {
                var kv = part.Split('@'); int x; if (kv.Length != 2 || !int.TryParse(kv[1], out x)) continue;
                if (IsPouf(kv[0])) { if (string.IsNullOrEmpty(PetData.Bed)) PetData.Bed = kv[0]; continue; }
                // ground decorations (grass, flowers, mushrooms, pebbles) no longer exist: dropped
            }
        }
        void SaveDecos()
        {
            var parts = new List<string>(); foreach (var d in decos) if (!d.Auto && !d.Carry) parts.Add(d.Kind + "@" + d.X);
            PetData.Decos = string.Join(";", parts.ToArray()); PetData.Save();
        }
        public int DecoPlaced(string kind) { LoadDecos(); int n = 0; foreach (var d in decos) if (d.Kind == kind && !d.Auto) n++; return n; }
        // put a new piece near her and start the decoration mode
        // a new piece sticks to the mouse: a click puts it down at the bottom of the screen (right click / Échap: put it back)
        DecoPiece carried; bool prevLeft, prevRight; long arrangeUntil;
        public void PlaceDeco(string kind)
        {
            LoadDecos();
            if (carried != null) { RemoveDeco(carried); carried = null; }
            var c = Cursor.Position;
            carried = new DecoPiece { Kind = kind, X = c.X - DecoWidth(kind) * scale / 2, Carry = true }; decos.Add(carried);
            prevLeft = true; prevRight = true;
            UpdateDecos(Program.NowMs(), true);
        }
        int DecoWidth(string kind) { Rectangle r; return Spr.Overlays.TryGetValue(DecoSprite(kind, false), out r) ? r.Width : 20; }
        string DecoSprite(string kind, bool front) { return IsPouf(kind) ? (front ? "poufF_" : "pouf_") + kind.Substring(5) : "deco_" + kind; }
        // arrange mode: the pieces light up and can be dragged along the bottom; a click elsewhere (or Échap) ends it
        public void StartDecoEditing()
        {
            LoadDecos(); decoEditing = true; arrangeUntil = Program.NowMs() + 30000; prevLeft = true; prevRight = true;
            UpdateDecos(Program.NowMs(), true);
        }
        public void StopDecoEditing()
        {
            decoEditing = false; SaveDecos(); UpdateDecos(Program.NowMs(), true);
        }
        bool OverDeco(Point c) { foreach (var d in decos) if (d.Back != null && d.Back.Visible && d.Back.Bounds.Contains(c)) return true; return false; }
        void UpdateDecos(long now, bool force)
        {
            LoadDecos();
            bool visible = allowShow && !hiddenFull;
            var cur = Cursor.Position;
            bool left = (Native.GetAsyncKeyState(0x01) & 0x8000) != 0, right = (Native.GetAsyncKeyState(0x02) & 0x8000) != 0, esc = (Native.GetAsyncKeyState(0x1B) & 0x8000) != 0;
            if (carried != null)
            {
                carried.X = cur.X - carried.Back.Width / 2;
                if ((right && !prevRight) || esc) { RemoveDeco(carried); carried = null; }
                else if (left && !prevLeft) { carried.Carry = false; carried = null; SaveDecos(); force = true; }
                else if (carried.Back != null) { Native.Move(carried.Back, carried.X, cur.Y - carried.Back.Height / 2); if (carried.Front != null) Native.Move(carried.Front, carried.X, cur.Y - carried.Front.Height / 2); }
            }
            else if (decoEditing)
            {
                if (esc || now > arrangeUntil || ((left && !prevLeft || right && !prevRight) && !OverDeco(cur))) StopDecoEditing();
                else if (left || right) arrangeUntil = now + 30000;
            }
            prevLeft = left; prevRight = right;
            for (int i = decos.Count - 1; i >= 0; i--)
            {
                var d = decos[i];
                if (d.Back == null)
                {
                    var piece = d;
                    d.Back = new DecoForm(Spr);
                    d.Back.Dragged += delegate (int x) { piece.X = x; if (piece.Front != null) MoveDeco(piece); arrangeUntil = Program.NowMs() + 30000; };
                    d.Back.Dropped += delegate { SaveDecos(); };
                    d.Back.Removed += delegate { RemoveDeco(piece); if (piece == bed) { bed = null; bedState = 0; forceSleep = false; } };
                    if (IsPouf(d.Kind)) d.Front = new DecoForm(Spr);
                    force = true;
                }
                if (!visible) { d.Back.Hide(); if (d.Front != null) d.Front.Hide(); continue; }
                bool lit = decoEditing || d.Carry;
                if (force || !d.Back.Visible || d.Back.Scale != scale || d.Back.Lit != lit)
                {
                    var scr = Screen.FromPoint(new Point(d.X + 10, Math.Max(0, (int)py))).WorkingArea;
                    int y0 = d.Carry ? cur.Y : 0;
                    using (var b0 = Spr.OverlayBitmap(DecoSprite(d.Kind, false), scale, false)) using (var b = lit ? Glow(b0, scale) : (Bitmap)b0.Clone())
                    { d.Back.Scale = scale; d.Back.Lit = lit; d.Back.Place(b, d.X, d.Carry ? y0 - b.Height / 2 : scr.Bottom - b.Height + (lit ? scale : 0)); }
                    if (d.Front != null) using (var b = Spr.OverlayBitmap(DecoSprite(d.Kind, true), scale, false)) { d.Front.Scale = scale; d.Front.Place(b, d.X + (lit ? scale : 0), d.Carry ? y0 - b.Height / 2 : scr.Bottom - b.Height); }
                    d.Back.SetEditing(lit || d.Auto); d.Back.Carried = d.Carry; if (d.Front != null) d.Front.SetEditing(false);
                    if (!d.Back.Visible) d.Back.Show(); if (d.Front != null && !d.Front.Visible) d.Front.Show();
                }
            }
            if (now > nextDecoZ && decos.Count > 0)
            {   // she is behind the decorations, and inside the pouf (its back behind her, its rim in front)
                nextDecoZ = now + 300; const uint F = 0x0001 | 0x0002 | 0x0010;
                foreach (var d in decos)
                {
                    if (d.Back == null || !d.Back.Visible) continue;
                    if (IsPouf(d.Kind) && !d.Carry) { Native.SetWindowPos(d.Back.Handle, Handle, 0, 0, 0, 0, F); if (d.Front != null) Native.SetWindowPos(d.Front.Handle, new IntPtr(-1), 0, 0, 0, 0, F); }
                    else Native.SetWindowPos(d.Back.Handle, new IntPtr(-1), 0, 0, 0, 0, F);
                }
            }
        }
        // a soft light outline while the pieces can be moved
        static Bitmap Glow(Bitmap src, int s)
        {
            var b = new Bitmap(src.Width + 2 * s, src.Height + 2 * s, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b))
            {
                var cm = new ColorMatrix(new float[][] { new float[] { 0, 0, 0, 0, 0 }, new float[] { 0, 0, 0, 0, 0 }, new float[] { 0, 0, 0, 0, 0 }, new float[] { 0, 0, 0, 0.85f, 0 }, new float[] { 1, 0.95f, 0.6f, 0, 1 } });
                using (var ia = new ImageAttributes())
                {
                    ia.SetColorMatrix(cm);
                    foreach (var o in new[] { new Point(0, s), new Point(2 * s, s), new Point(s, 0), new Point(s, 2 * s) })
                        g.DrawImage(src, new Rectangle(o.X, o.Y, src.Width, src.Height), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, ia);
                }
                g.DrawImage(src, s, s);
            }
            return b;
        }
        // ---------------------------------------------------------- a little frog for the shop's fitting room (nothing is applied to her)
        Bitmap tryLookSheet; string tryLookKey;
        public Bitmap TryOn(Pet look, string hat, string glasses, string scarf, string bow, string outfit, string mask)
        {
            string lk = Spr.Stage + "|" + look.Skin + "," + look.Pattern + "," + look.PatternColor + "," + look.Eyes + "," + look.Belly;
            if (lk != tryLookKey)
            {
                if (tryLookSheet != null) tryLookSheet.Dispose();
                tryLookSheet = Looks.Build(Spr.StageBase(Spr.Stage), look, Spr.FW, Spr.FH, Spr.Cols, Spr.ShiftByIndex, 1, Spr.Stage)[0];
                tryLookKey = lk;
            }
            const string fr = "idle_0_0_0"; const int TOP = 7;
            var b = new Bitmap(40, 47, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                var dst = new Rectangle(0, TOP, 40, 40);
                g.DrawImage(tryLookSheet, dst, Spr.FrameRect(fr), GraphicsUnit.Pixel);
                if (!string.IsNullOrEmpty(outfit) || !string.IsNullOrEmpty(mask)) g.DrawImage(OutfitLayer(fr, outfit ?? "", mask ?? ""), dst, new Rectangle(0, 0, 40, 40), GraphicsUnit.Pixel);
                int st = Math.Min(Spr.Stage, Spr.StageEyeX.Length - 1);
                double ex = Spr.StageEyeX[st], ey = Spr.StageEyeY[st] + TOP, r = Spr.StageEyeR[st];
                if (!string.IsNullOrEmpty(glasses))
                {
                    var frameC = glasses == "red" ? System.Drawing.Color.FromArgb(216, 52, 63) : System.Drawing.Color.FromArgb(14, 13, 21);
                    var lensC = glasses == "sun" ? System.Drawing.Color.FromArgb(42, 42, 51) : System.Drawing.Color.White;
                    foreach (double cx in new[] { 20 - ex, 20 + ex })
                        for (int y = (int)(ey - r - 3); y <= (int)(ey + r + 3); y++) for (int x = (int)(cx - r - 3); x <= (int)(cx + r + 3); x++)
                        {
                            if (x < 0 || y < 0 || x >= 40 || y >= 47) continue;
                            double d = Math.Sqrt((x + 0.5 - cx) * (x + 0.5 - cx) + (y + 0.5 - ey) * (y + 0.5 - ey));
                            if (d >= r + 0.7 && d < r + 1.9) b.SetPixel(x, y, frameC); else if (d < r + 0.7 && (glasses == "sun" ? y <= ey + 2 : ((x + y) % 5 == 0 && y < ey - 1))) b.SetPixel(x, y, lensC);
                        }
                    for (int x = (int)(20 - ex + r + 1.5); x <= (int)(20 + ex - r - 2); x++) b.SetPixel(x, (int)(ey - 2), frameC);
                }
                Rectangle rr;
                if (!string.IsNullOrEmpty(scarf) && Spr.Stage >= 2 && Spr.Overlays.TryGetValue("scarf_" + scarf, out rr)) g.DrawImage(Spr.Over, new Rectangle(3, TOP + Spr.Mouth.Y - 1, rr.Width, rr.Height), rr, GraphicsUnit.Pixel);
                if (!string.IsNullOrEmpty(bow) && Spr.Overlays.TryGetValue("bow_" + bow, out rr)) g.DrawImage(Spr.Over, new Rectangle((int)(20 - ex - 6), TOP + (int)(Spr.StageEyeY[st] - r - 4), rr.Width, rr.Height), rr, GraphicsUnit.Pixel);
                string hk = Sprites.ResolveHat(hat);
                if (hk != null && Spr.Hats.TryGetValue(hk, out rr)) g.DrawImage(Spr.HatSheet, new Rectangle(Spr.HatAt.X, TOP + Spr.HatAt.Y - rr.Height, rr.Width, rr.Height), rr, GraphicsUnit.Pixel);
            }
            return b;
        }
        void MoveDeco(DecoPiece d)
        {
            var scr = Screen.FromPoint(new Point(d.X + 10, Math.Max(0, (int)py))).WorkingArea;
            Native.Move(d.Back, d.X, scr.Bottom - d.Back.Height); if (d.Front != null) Native.Move(d.Front, d.X, scr.Bottom - d.Front.Height);
        }
        void RemoveDeco(DecoPiece d) { if (d.Back != null) d.Back.Close(); if (d.Front != null) d.Front.Close(); decos.Remove(d); SaveDecos(); }
        void HideDecos() { if (decos == null) return; foreach (var d in decos) { if (d.Back != null) d.Back.Hide(); if (d.Front != null) d.Front.Hide(); } }

        // ---------------------------------------------------------- her bed (a pouf): she sinks into it and sleeps
        DecoPiece PoufAt(double x)
        {
            if (decos == null) return null;
            foreach (var d in decos) if (IsPouf(d.Kind) && d.Back != null && d.Back.Visible && x > d.X + 9 * scale && x < d.X + 37 * scale) return d;
            return null;
        }
        bool OnPouf { get { return platform == IntPtr.Zero && grounded && !dragging && PoufAt(CenterX) != null; } }
        // nicely settled in it: a bit higher, its rim hides her lower body
        int PoufSink() { return platform == IntPtr.Zero && !dragging && PoufAt(CenterX) != null ? -3 * scale : 0; }

        // the bed routine:
        //  - at night (from the bed hour to 8 am), when she has been left alone for 30 s (nothing asked, Claude not working, no toy),
        //    she goes out of the screen and comes back pushing her bed, with her night cap, and sleeps in it;
        //  - you can also put her bed yourself (Care menu): she goes into it for a nap;
        //  - as soon as something happens (Claude works, you click her to open Claude, you send a message), she gets out,
        //    goes to the left side of the bed and pushes it away; listening or watching you type, she stays in bed;
        //  - Claude working at night (even if it started before): she gets out of bed and works with him; when he is done and
        //    she has finished her little celebration (30 s of calm), she goes and fetches her bed again;
        //  - right click on the bed: it goes away; you can also take her out of it.
        int bedState; long bedT, nextNightHop; DecoPiece bed; double bedTargetX; bool bedForce, bedPrevBusy; int bedLogged; long lastBedPrompt;
        const int BED_W = 46;
        bool IsNight { get { if (!S.Tamagotchi) return false; var t = DateTime.Now; int h = t.Hour < 8 ? t.Hour + 24 : t.Hour; return h >= S.BedHour; } }
        bool NightCap { get { return (IsNight || bedForce) && (bedState >= 2 && bedState <= 5 || OnPouf) || (devUntil > Program.NowMs() && devMode == "nightcap"); } }
        string BedKind { get { string k = PetData.Bed; return string.IsNullOrEmpty(k) ? "pouf_plain" : k; } }
        public bool BedOut { get { return bed != null; } }
        public void DevBedtime() { if (bed != null) { RemoveDeco(bed); bed = null; } bedForce = true; bedState = 1; bedT = Program.NowMs(); forceSleep = false; }
        // Care menu: put her bed down next to her (or take it away)
        public void ToggleBed()
        {
            LoadDecos();
            if (bed != null) { RemoveDeco(bed); bed = null; bedState = 0; return; }
            var wa = WorkArea(); double side = CenterX + 60 * scale + BED_W * scale < wa.Right ? 1 : -1;
            int x = (int)Clamp(CenterX + side * 40 * scale - BED_W * scale / 2, wa.Left, wa.Right - BED_W * scale);
            PlaceBed(x); bedState = 4; bedForce = true; lastActivity = Program.NowMs() - 31000;
        }
        void PlaceBed(int x) { bed = new DecoPiece { Kind = BedKind, X = x, Auto = true }; decos.Add(bed); bedTargetX = x; UpdateDecos(Program.NowMs(), true); }
        void PushBedAway(long now) { if (bed == null) { bedState = 0; return; } bedState = 6; bedT = now; bedJump = false; forceSleep = false; }
        // while she does her bed routine, toys on the way (trampoline, tub) don't catch her
        bool BedWalking { get { return bedState == 1 || bedState == 3 || bedState == 4 || bedState == 6; } }
        bool bedJump; long bedJumpAt;
        // one precise jump that lands at x (center of her body)
        void JumpTo(double x, double v, long now) { double T = 2 * v / 2600.0; vx = (x - CenterX) / T; Hop(v); bedJump = true; bedJumpAt = now; }
        void UpdateNight(long now)
        {
            LoadDecos();
            if (bed != null && !decos.Contains(bed)) { bed = null; if (bedState != 1 && bedState != 2) bedState = 0; }   // removed with a right click
            var vs = SystemInformation.VirtualScreen;
            bool toys = ballOn || showerOn || jetOn || bubblesOn || frisOn || inTub || tugging || hangPhase > 0;
            // only something that STARTS counts (Claude already working when the bed is put down: she still naps)
            bool busyNow = claude.Busy || claude.Attention, newPrompt = claude.LastPromptMs != lastBedPrompt;
            bool asked = (busyNow && !bedPrevBusy) || newPrompt;
            bedPrevBusy = busyNow; lastBedPrompt = claude.LastPromptMs;
            bool night = IsNight || bedForce;
            if (dragging) { if (bedState >= 1 && bedState <= 5) { bedState = 0; forceSleep = false; } }   // taken out of her routine / her bed
            // something happens: out of bed at once, and push it away (listening / watching you type is fine)
            else if (bedState >= 3 && bedState <= 5 && bed != null && (asked || busyNow || toys)) { if (toys) { bedState = 0; forceSleep = false; } else PushBedAway(now); }
            if (bedState != bedLogged) { Program.Log("bed state " + bedLogged + " -> " + bedState + (bed != null ? " bedX=" + bed.X : " nobed") + " cx=" + CenterX); bedLogged = bedState; }
            switch (bedState)
            {
                case 0:
                    if (!night || toys || dragging || !grounded || asked || busyNow || now - lastActivity < 30000 || now - claude.LastStopMs < 30000) return;
                    bedJump = false;
                    if (bed != null) { bedTargetX = bed.X; bedState = 4; return; }                // her bed is already there: into it
                    bedState = 1; bedT = now; return;                                               // go and fetch it
                case 1:   // hop to the right edge and out (and never stuck: after a few seconds she is out anyway)
                    if (busyNow) { bedState = 0; return; }                                           // Claude started: no bed after all
                    vx = Math.Max(vx, 380);
                    if (CenterX > vs.Right + 25 * scale || now - bedT > 7000) { bedState = 2; bedT = now; px = Math.Max(px, vs.Right + 10); vx = 0; return; }
                    if (grounded && now > nextNightHop) { Hop(300); nextNightHop = now + 480; }
                    return;
                case 2:   // half a second away, then the bed comes in from the edge, pushed by her
                    {
                        if (busyNow) { bedState = 0; return; }
                        if (now - bedT < 600) return;
                        var ws = Screen.FromPoint(new Point(vs.Right - 1, Math.Max(vs.Top, Math.Min(vs.Bottom - 1, (int)py)))).WorkingArea;
                        PlaceBed(vs.Right);
                        bedTargetX = ws.Right - BED_W * scale - 40 * scale;
                        bedState = 3; bedT = now; return;
                    }
                case 3:   // the bed slides in, she follows it
                    if (bed.X > bedTargetX) { bed.X = Math.Max((int)bedTargetX, bed.X - (int)(3 * scale)); MoveDeco(bed); }
                    { double behind = bed.X + (BED_W + 10) * scale; px += (behind - CenterX) * 0.3; vx = 0; }   // right behind it, pushing
                    if (grounded && now > nextNightHop) { Hop(160); nextNightHop = now + 420; }
                    if (bed.X <= bedTargetX + 1) { bedState = 4; bedJump = false; nextNightHop = now + 300; }
                    return;
                case 4:   // into it: hops closer, then one jump right into the middle
                    {
                        double target = bed.X + BED_W * scale / 2.0, d = target - CenterX;
                        if (bedJump) { if (grounded && now - bedJumpAt > 150) { bedJump = false; bedState = 5; bedT = now; vx = 0; forceSleep = true; } return; }
                        if (!grounded || now < nextNightHop) return;
                        if (Math.Abs(d) < 70 * scale) JumpTo(target, 620, now);
                        else { vx = Math.Sign(d) * 340; Hop(300); nextNightHop = now + 520; }
                        return;
                    }
                case 5:   // in her bed: settles right in the middle, cosy, and sleeps
                    {
                        double target = bed.X + BED_W * scale / 2.0;
                        if (!grounded) return;
                        if (Math.Abs(target - CenterX) > 30 * scale && now - bedT > 1500) { bedState = 0; forceSleep = false; return; }   // not in it any more
                        px += (target - CenterX) * 0.3; vx = 0; angle = 0;
                        return;
                    }
                case 6:   // out of bed: one jump to the left side of it, then a little push sends it away
                    {
                        double side = bed.X - 12 * scale;
                        if (bedT > 0)
                        {
                            if (!bedJump) { if (grounded) JumpTo(side, 520, now); return; }
                            if (!grounded || now - bedJumpAt < 150) return;
                            bedJump = false; bedT = -now; defX = 0.35; defXv = 0; vx = 0; happyUntil = now + 700;   // push!
                        }
                        double sp = Math.Min(16, 4 + (now + bedT) / 40.0);                                          // it speeds up a little
                        bed.X += (int)(sp * scale); MoveDeco(bed);
                        if (bed.X > vs.Right + 10) { RemoveDeco(bed); bed = null; bedState = 0; bedForce = false; }
                        return;
                    }
            }
        }

        // ---------------------------------------------------------- soap bubbles: you blow them with the wand, she pops them
        class SBub { public double X, Y, VX, VY, Ph; public int Size; public long Born, PopAt; }
        List<SBub> sbubs = new List<SBub>(); OverlayForm sbubForm; ShowerForm wandForm; bool bubblesOn; long bubblesUntil, bubblesStart, nextBub, lastBubT; Point lastBubCur;
        bool tongueForBubble; SBub bubbleTarget; long nextBubbleHop;
        public bool HasBubbles { get { return PetData.Count("own:wand") > 0; } }
        public bool HasFrisbee { get { return PetData.Count("own:frisbee") > 0; } }
        public void StartBubbles()
        {
            if (bubblesOn) { bubblesOn = false; if (wandForm != null) wandForm.Hide(); return; }
            long now = Program.NowMs(); bubblesOn = true; bubblesStart = now; bubblesUntil = now + 20000; Wake();
            if (wandForm == null) wandForm = new ShowerForm(Spr);
        }
        void UpdateBubbles(long now, double dt, Point cur)
        {
            if (bubblesOn)
            {
                bool press = (Native.GetAsyncKeyState(0x01) & 0x8000) != 0 || (Native.GetAsyncKeyState(0x02) & 0x8000) != 0;
                if (now > bubblesUntil || (Native.GetAsyncKeyState(0x1B) & 0x8000) != 0 || (press && now - bubblesStart > 500)) { bubblesOn = false; wandForm.Hide(); }
                else
                {
                    if (!wandForm.Visible) wandForm.Show();
                    wandForm.DrawSprite(Spr, "wand", cur, scale, 3, 8);
                    double moved = Distance(cur, lastBubCur);
                    if (moved > 3 && now > nextBub)
                    {   // moving the wand blows bubbles
                        var b = new SBub(); b.X = cur.X - 0 * scale; b.Y = cur.Y - 6 * scale; b.Size = 1 + rnd.Next(3); b.VX = (cur.X - lastBubCur.X) / Math.Max(0.016, (now - lastBubT) / 1000.0) * 0.15 + (rnd.NextDouble() - 0.5) * 30;
                        b.VY = -(18 + rnd.Next(30)) * scale / 3.0; b.Ph = rnd.NextDouble() * 6; b.Born = now; sbubs.Add(b);
                        nextBub = now + 140; bubblesUntil = Math.Max(bubblesUntil, now + 8000);
                    }
                    lastBubCur = cur; lastBubT = now;
                }
            }
            if (sbubs.Count == 0) { if (sbubForm != null && sbubForm.Visible) sbubForm.Hide(); return; }
            var vs = SystemInformation.VirtualScreen;
            int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
            for (int i = sbubs.Count - 1; i >= 0; i--)
            {
                var b = sbubs[i];
                if (b.PopAt > 0) { if (now - b.PopAt > 160) { sbubs.RemoveAt(i); continue; } }
                else
                {
                    b.VX *= Math.Pow(0.4, dt); b.X += (b.VX + Math.Sin(now / 400.0 + b.Ph) * 14 * scale / 3.0) * dt; b.Y += b.VY * dt;
                    if (b.Y < vs.Top - 20 || now - b.Born > 14000) { sbubs.RemoveAt(i); continue; }
                    if (now - b.Born > 9000 + b.Ph * 600) { b.PopAt = now; continue; }                 // pops by itself after a while
                }
                int r = (b.Size * 3 + 2) * scale;
                x0 = Math.Min(x0, (int)b.X - r); y0 = Math.Min(y0, (int)b.Y - r); x1 = Math.Max(x1, (int)b.X + r); y1 = Math.Max(y1, (int)b.Y + r);
            }
            // she wants them: tongue when close, little hops toward low ones
            if (tonguePhase == 0 && !dragging && hangPhase == 0 && grounded && mode != "sleep" && !showerOn)
            {
                var m = MouthScreen(); SBub best = null; double bd = 62 * scale;
                foreach (var b in sbubs) { if (b.PopAt > 0) continue; double d = Distance(m, new Point((int)b.X, (int)b.Y)); if (d < bd) { bd = d; best = b; } }
                if (best != null) { StartTongue(new Point((int)best.X, (int)best.Y), true, now); tongueForFly = false; tongueForBubble = true; bubbleTarget = best; }
                else if (now > nextBubbleHop)
                {
                    foreach (var b in sbubs) if (b.PopAt == 0 && Math.Abs(b.X - CenterX) < 180 * scale && b.Y > py - 40 * scale) { double dir = Math.Sign(b.X - CenterX); vx = dir * Clamp(Math.Abs(b.X - CenterX) * 1.6, 140, 340); Hop(360); nextBubbleHop = now + 700; lastActivity = now; break; }
                }
            }
            if (sbubs.Count == 0) return;
            if (sbubForm == null) sbubForm = new OverlayForm();
            using (var bmp = new Bitmap(Math.Max(1, x1 - x0), Math.Max(1, y1 - y0), PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                foreach (var b in sbubs)
                {
                    Rectangle r = Spr.Overlays[b.PopAt > 0 ? "spop" : "sbub" + b.Size];
                    g.DrawImage(Spr.Over, new Rectangle((int)b.X - x0 - r.Width * scale / 2, (int)b.Y - y0 - r.Height * scale / 2, r.Width * scale, r.Height * scale), r, GraphicsUnit.Pixel);
                }
                Native.Present(sbubForm, bmp, x0, y0);
            }
            if (!sbubForm.Visible) sbubForm.Show();
        }

        // ---------------------------------------------------------- frisbee: flies left-right at her mouth height, bounces on the screen edges
        BallForm frisForm; bool frisOn, frisHeld, frisHand, frisInMouth, tongueForFris, frisCaught; double fx, fy, fvx; long frisMouthUntil, frisCooldown, frisIdleUntil; int frisSpitDir = 1;
        public void PlayFrisbee()
        {
            if (frisOn) { EndFrisbee(); return; }
            long now = Program.NowMs(); frisOn = true; frisHand = true; frisHeld = true; frisInMouth = false; frisCaught = false;
            var c = Cursor.Position; fx = c.X; fy = c.Y; fvx = 0; frisIdleUntil = now + 60000; Wake();
            if (frisForm == null) { frisForm = new BallForm(this); frisForm.Sprite = "frisbee"; frisForm.Grabbed += delegate { frisHand = false; frisHeld = true; frisIdleUntil = Program.NowMs() + 60000; }; frisForm.Moved += delegate (Point p) { fx = p.X; fy = p.Y; }; frisForm.Released += delegate (double vxp, double vyp) { FrisRelease(vxp); }; frisForm.RightClicked += delegate { EndFrisbee(); }; }
            frisForm.PlaceSprite(fx, fy, scale, Spr, now); frisForm.Show();
        }
        void EndFrisbee() { frisOn = false; frisHeld = false; frisHand = false; if (frisForm != null) frisForm.Hide(); }
        void FrisRelease(double vxp)
        {
            frisHeld = false; frisHand = false;
            double v = Math.Abs(vxp) < 300 ? (fx < CenterX ? -1 : 1) * 520 : Clamp(vxp, -1500, 1500);
            fvx = v; frisIdleUntil = Program.NowMs() + 60000;
        }
        void UpdateFrisbee(long now, double dt)
        {
            if (!frisOn) return;
            if ((Native.GetAsyncKeyState(0x1B) & 0x8000) != 0 || (!frisHeld && now > frisIdleUntil)) { EndFrisbee(); return; }
            if (!frisInMouth && !frisForm.Visible) frisForm.Show();
            if (frisHand) { var c = Cursor.Position; fx = c.X + 2 * scale; fy = c.Y + 2 * scale; }
            if (frisInMouth)
            {
                if (now > frisMouthUntil)
                {   // spits it straight out, alternately on each side
                    frisInMouth = false; var m = MouthScreen(); fx = m.X + frisSpitDir * 14 * scale; fy = m.Y; fvx = frisSpitDir * (850 + rnd.Next(250)); frisSpitDir = -frisSpitDir;
                    frisCooldown = now + 900; spitUntil = now + 220; happyUntil = now + 1000; frisIdleUntil = now + 60000; if (S.Tamagotchi) PetData.Played();
                    frisForm.Show();
                }
                return;
            }
            if (frisCaught) { fx = tipPos.X; fy = tipPos.Y; frisForm.PlaceSprite(fx, fy, scale, Spr, now); return; }
            if (!frisHeld)
            {
                var vs = SystemInformation.VirtualScreen; double r = 6 * scale;
                fx += fvx * dt;
                if (fx < vs.Left + r) { fx = vs.Left + r; fvx = Math.Abs(fvx); }
                if (fx > vs.Right - r) { fx = vs.Right - r; fvx = -Math.Abs(fvx); }
                double target = MouthScreen().Y; fy += (target - fy) * Math.Min(1, 0.7 * dt);      // glides down to her height
                if (Math.Abs(fvx) < 420) fvx = Math.Sign(fvx == 0 ? 1 : fvx) * 420;
                var mo = MouthScreen();
                bool free = tonguePhase == 0 && !dragging && hangPhase == 0 && !showerOn && mode != "sleep" && now > frisCooldown && grounded;
                if (free && Math.Abs(fy - mo.Y) < 30 * scale && Math.Abs(fx - mo.X) < 60 * scale) { StartTongue(new Point((int)fx, (int)fy), true, now); tongueForFly = false; tongueForFris = true; }
            }
            frisForm.PlaceSprite(fx, fy, scale, Spr, now);
        }
    }

    // ------------------------------------------------------------------ one decoration on the screen (click-through unless editing)
    class DecoForm : Form
    {
        public event Action<int> Dragged; public event Action Dropped, Removed;
        public int Scale; public bool Lit, Carried; bool editing, down; Point grab; Cursor open, grabC;
        public DecoForm(Sprites spr) { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; open = spr.OpenHand; grabC = spr.GrabHand; Cursor = open; }
        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOPMOST | Native.WS_EX_TRANSPARENT; return cp; } }
        protected override bool ShowWithoutActivation { get { return true; } }
        public void Place(Bitmap b, int x, int y) { Native.Present(this, b, x, y); if (Width != b.Width || Height != b.Height) Size = b.Size; }
        public void SetEditing(bool on)
        {
            editing = on; if (!IsHandleCreated) return;
            int ex = Native.GetWindowLong(Handle, -20);
            ex = on ? ex & ~Native.WS_EX_TRANSPARENT : ex | Native.WS_EX_TRANSPARENT;
            Native.SetWindowLong(Handle, -20, ex);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (!editing || Carried) return;
            if (e.Button == MouseButtons.Right) { if (Removed != null) Removed(); return; }
            down = true; grab = e.Location; Cursor = grabC;
        }
        protected override void OnMouseMove(MouseEventArgs e) { if (!down) return; int x = Cursor.Position.X - grab.X; Native.Move(this, x, Top); if (Dragged != null) Dragged(x); }
        protected override void OnMouseUp(MouseEventArgs e) { if (!down) return; down = false; Cursor = open; if (Dropped != null) Dropped(); }
    }
}
