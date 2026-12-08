// Work tools: left-click menu, global shortcuts, screenshot (Alt+Shift+S), colour picker with her tongue (Alt+Shift+C),
// text from the screen with Windows OCR (Alt+Shift+T), recent colours shown next to her.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Pistache
{
    static class Hotkeys
    {
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] public static extern bool SetWindowDisplayAffinity(IntPtr h, uint aff);

        // "Alt+Shift+S" -> MOD_ALT | MOD_SHIFT, Keys.S
        public static bool Parse(string s, out uint mods, out Keys key)
        {
            mods = 0; key = Keys.None;
            if (string.IsNullOrEmpty(s) || s == "none") return false;
            foreach (var part0 in s.Split('+'))
            {
                string part = part0.Trim();
                switch (part.ToLowerInvariant())
                {
                    case "alt": mods |= 1; break;
                    case "ctrl": case "control": mods |= 2; break;
                    case "shift": case "maj": mods |= 4; break;
                    case "win": mods |= 8; break;
                    default: try { key = (Keys)Enum.Parse(typeof(Keys), part, true); } catch { return false; } break;
                }
            }
            return key != Keys.None && mods != 0;
        }
        // a key press in the settings -> "Ctrl+Alt+S" (null while only modifiers are held)
        public static string FromKeys(Keys data)
        {
            Keys k = data & Keys.KeyCode;
            if (k == Keys.ControlKey || k == Keys.ShiftKey || k == Keys.Menu || k == Keys.LWin || k == Keys.RWin || k == Keys.None) return null;
            bool win = (Native.GetAsyncKeyState(0x5B) & 0x8000) != 0 || (Native.GetAsyncKeyState(0x5C) & 0x8000) != 0;
            var sb = new StringBuilder();
            if ((data & Keys.Control) != 0) sb.Append("Ctrl+");
            if ((data & Keys.Alt) != 0) sb.Append("Alt+");
            if ((data & Keys.Shift) != 0) sb.Append("Shift+");
            if (win) sb.Append("Win+");
            if (sb.Length == 0) return null;                              // a shortcut needs at least one modifier
            return sb.Append(k.ToString()).ToString();
        }
        // for people: "Alt+Maj+S"
        public static string Show(string s)
        {
            if (string.IsNullOrEmpty(s) || s == "none") return "Aucun";
            var parts = s.Split('+');
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i];
                if (p == "Shift") p = "Maj";
                else if (p.Length == 2 && p[0] == 'D' && char.IsDigit(p[1])) p = p.Substring(1);
                else if (p.StartsWith("NumPad")) p = "Pavé " + p.Substring(6);
                parts[i] = p;
            }
            return string.Join("+", parts);
        }
        // keep our own windows out of the frozen screen picture (Windows 10 2004+; ignored elsewhere)
        public static void Hide(Form f, bool hide) { try { if (f != null && !f.IsDisposed && f.IsHandleCreated) SetWindowDisplayAffinity(f.Handle, hide ? 0x11u : 0u); } catch { } }
    }

    static class ColorFmt
    {
        public static string Format(Color c, string fmt)
        {
            if (fmt == "rgb") return "rgb(" + c.R + ", " + c.G + ", " + c.B + ")";
            if (fmt == "hsl")
            {
                double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b)), l = (mx + mn) / 2, h = 0, s = 0, d = mx - mn;
                if (d > 1e-9)
                {
                    s = l > 0.5 ? d / (2 - mx - mn) : d / (mx + mn);
                    if (mx == r) h = (g - b) / d + (g < b ? 6 : 0); else if (mx == g) h = (b - r) / d + 2; else h = (r - g) / d + 4;
                    h *= 60;
                }
                return "hsl(" + (int)Math.Round(h) % 360 + ", " + (int)Math.Round(s * 100) + "%, " + (int)Math.Round(l * 100) + "%)";
            }
            return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
        }
        public static string Hex(Color c) { return c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }
        public static Color FromHex(string h) { try { int v = Convert.ToInt32(h.Trim().TrimStart('#'), 16); return Color.FromArgb(255, (v >> 16) & 255, (v >> 8) & 255, v & 255); } catch { return Color.Empty; } }
    }

    partial class FrogForm
    {
        string toolMode;                          // null, "camera", "flash", "type", "pick", "got"
        bool typing, hotkeysDone;
        long toolSince, toolUntil, tintAt = -1;
        Color tintColor; Bitmap tintSheet, tintFrom; Color tintSheetColor;
        Form toolForm;                            // the selection / picker window while one is open
        public bool[] HotBusy = new bool[13];      // a shortcut another app already owns
        SwatchForm swatchForm;

        public string[] HotCombos { get { return new[] { S.HotShot, S.HotPick, S.HotText, S.HotColors, S.HotMenu, S.HotClip, S.HotRemind, S.HotFolders, S.HotFiles, S.HotChars, S.HotSnip, S.HotTimer, S.HotAsk }; } }
        public bool ToolBusy { get { return toolForm != null && !toolForm.IsDisposed; } }

        // ---------------------------------------------------------- shortcuts (whole Windows)
        public void RegisterHotkeys()
        {
            if (IsCompanion || !IsHandleCreated) return;
            hotkeysDone = true;
            UnregisterHotkeys();
            string[] c = HotCombos;
            for (int i = 0; i < 13; i++)
            {
                uint mods; Keys k; HotBusy[i] = false;
                if (!Hotkeys.Parse(c[i], out mods, out k)) continue;
                if (!Hotkeys.RegisterHotKey(Handle, 0x5101 + i, mods | 0x4000, (uint)k)) { HotBusy[i] = true; Program.Log("hotkey taken: " + c[i]); }
            }
        }
        public void UnregisterHotkeys() { if (!IsHandleCreated) return; for (int i = 0; i < 13; i++) Hotkeys.UnregisterHotKey(Handle, 0x5101 + i); }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312)
            {
                int id = m.WParam.ToInt32();
                if (id == 0x5101) StartShot(false); else if (id == 0x5102) PickKey(); else if (id == 0x5103) StartShot(true); else if (id == 0x5104) ToggleSwatches(); else if (id == 0x5105) RadialMenu.ToggleRing(this, Cursor.Position, scale);
                else if (id == 0x5106) ClipForm.Toggle(this); else if (id == 0x5107) ShowReminder(); else if (id == 0x5108) ShowFolders(Cursor.Position);
                else if (id == 0x5109) RadialMenu.ToggleRing(this, Cursor.Position, scale, "files");
                else if (id == 0x510A) RadialMenu.ToggleRing(this, Cursor.Position, scale, "chars");
                else if (id == 0x510B) RadialMenu.ToggleRing(this, Cursor.Position, scale, "snippets");
                else if (id == 0x510C) RadialMenu.ToggleRing(this, Cursor.Position, scale, "timer");
                else if (id == 0x510D) Ask.Start(this, Cursor.Position);
                return;
            }
            if (m.Msg == 0x031D) ClipStore.Capture();          // something was copied
            base.WndProc(ref m);
        }

        // ---------------------------------------------------------- the left-click menu
        public void ShowWorkMenu() { RadialMenu.ToggleWork(this, new Point(CenterX, (int)py + (FY + 8) * scale), scale); }
        public void ShowToolSettings() { var m = Main; if (m != null && m.tray != null) m.tray.ShowSettingsTab(3); }
        // run a tool a moment after the menu closed, so it is not in the frozen picture
        public static void Later(int ms, Action a)
        {
            var t = new System.Windows.Forms.Timer { Interval = Math.Max(1, ms) };
            t.Tick += delegate { t.Stop(); t.Dispose(); a(); };
            t.Start();
        }

        // ---------------------------------------------------------- tick / frames / drawing hooks (called from Frog.cs)
        void ToolsTick(long now)
        {
            if (!hotkeysDone && !IsCompanion) RegisterHotkeys();
            if (toolMode != null && toolUntil > 0 && now > toolUntil)
            {
                string was = toolMode; toolMode = null; toolUntil = 0;
                if (was == "flash") { happyUntil = now + 1500; Hop(230); }
            }
            if (toolMode != null) lastActivity = now;
            OrgTick(now);
        }
        string ToolFrame(long now, List<KeyValuePair<string, Point>> ov)
        {
            int breath = (now / 900) % 2 == 0 ? 0 : 1;
            switch (toolMode)
            {
                case "camera":
                case "flash":
                    {   // holds her little camera in front of her, eyes over it
                        bool squint = toolMode == "flash" && now - toolSince < 380;
                        string f = toolMode == "flash" ? (squint ? "laugh_0" : "happy_0") : LookFrame("idle", Cursor.Position, breath);
                        ov.Add(new KeyValuePair<string, Point>("tool_cam", new Point(FX + 14, FY + 22)));
                        return f;
                    }
                case "type":
                    {   // her typewriter in front of her, paws tapping while Windows reads the text
                        int ph = typing ? (int)((now / 110) % 2) : 2;
                        ov.Add(new KeyValuePair<string, Point>("tool_type", new Point(FX + 10, FY + 27)));
                        if (typing) { int dots = (int)((now / 300) % 4); for (int i = 0; i < dots; i++) ov.Add(new KeyValuePair<string, Point>("tdot", new Point(FX + 16 + i * 3, FY + 26 - (int)((now / 300) % 2)))); }
                        return LookFrame("idle", new Point(CenterX, (int)py + 80 * scale), breath);
                    }
                case "pick":
                    // cross and red, tongue out (the tongue itself is drawn by the picker, in front of her)
                    return "attack";
                case "remind":
                    {   // excited, holding up her "!" sign
                        int bob = (int)((now / 160) % 2);
                        ov.Add(new KeyValuePair<string, Point>("tool_sign", new Point(FX + 25, FY - 5 - bob)));
                        return now - toolSince < 3200 ? ((now / 160) % 2 == 0 ? "laugh_0" : "happy_0") : "happy_" + ((now / 300) % 2);
                    }
                case "look":
                    // happy, looking up at her colours
                    return now - toolSince < 450 ? "happy_0" : LookFrame("idle", new Point(CenterX, (int)py - 60 * scale), breath);
                case "got":
                    return now - toolSince < 1500 ? "laugh_" + ((now / 130) % 2) : "happy_" + ((now / 300) % 2);
            }
            return "idle_0_0_0";
        }
        string ToolKey(long now)
        {
            if (toolMode == null && tintAt < 0) return "";
            int fl = toolMode == "flash" ? (int)Math.Min(20, (now - toolSince) / 40) : toolMode == "type" && typing ? (int)((now / 110) % 2) : toolMode == "remind" ? (int)((now / 160) % 2 + 2 * ((now / 300) % 2)) : 0;
            return "T" + toolMode + fl + ":" + (int)(TintAlpha(now) * 24) + ":" + tintColor.ToArgb();
        }
        // the camera flash: a white star bursting out of the lens
        void ToolDraw(Graphics g, long now)
        {
            if (toolMode == "camera" || toolMode == "flash") { DrawPaw(g, FX + 11, FY + 26); DrawPaw(g, FX + 25, FY + 26); }
            if (toolMode == "type") { int ph = typing ? (int)((now / 110) % 2) : 2; DrawPaw(g, FX + 13, FY + 32 - (ph == 0 ? 2 : 0)); DrawPaw(g, FX + 22, FY + 32 - (ph == 1 ? 2 : 0)); }
            if (toolMode == "remind") DrawPaw(g, FX + 27, FY + 7 - (int)((now / 160) % 2));
            if (toolMode != "flash") return;
            long t = Math.Max(0, now - toolSince); if (t > 420) return;
            float k = t / 420f, cx = (FX + 20) * scale, cy = (FY + 27) * scale;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int a = (int)(255 * (1 - k));
            using (var b = new SolidBrush(System.Drawing.Color.FromArgb(a, 255, 255, 240))) { float r = (4 + 14 * k) * scale; g.FillEllipse(b, cx - r, cy - r, r * 2, r * 2); }
            using (var p = new Pen(System.Drawing.Color.FromArgb(a, 255, 236, 140), 1.5f * scale))
                for (int i = 0; i < 8; i++)
                {
                    double ang = i * Math.PI / 4 + 0.2; float r0 = (6 + 10 * k) * scale, r1 = (12 + 22 * k) * scale;
                    g.DrawLine(p, cx + (float)Math.Cos(ang) * r0, cy + (float)Math.Sin(ang) * r0, cx + (float)Math.Cos(ang) * r1, cy + (float)Math.Sin(ang) * r1);
                }
            g.SmoothingMode = SmoothingMode.None;
        }

        // a little paw (5 x 4 sprite pixels) in her skin colour
        static readonly string[] Paw = { ".ooo.", "ollmo", "olllo", ".ooo." };
        void DrawPaw(Graphics g, int sx, int sy)
        {
            int heats = Spr.Sheets.Length, hi = Math.Max(0, Math.Min(heats - 1, (int)Math.Round(redness * (heats - 1))));
            var skin = SkinColor(Spr.Sheets[hi]);
            var dark = System.Drawing.Color.FromArgb(skin.R * 7 / 10, skin.G * 7 / 10, skin.B * 7 / 10);
            using (var bo = new SolidBrush(System.Drawing.Color.FromArgb(14, 13, 21))) using (var bl = new SolidBrush(tintAt >= 0 ? tintColor : skin)) using (var bm = new SolidBrush(dark))
                for (int y = 0; y < Paw.Length; y++) for (int x = 0; x < Paw[y].Length; x++)
                {
                    char c = Paw[y][x]; if (c == '.') continue;
                    g.FillRectangle(c == 'o' ? bo : c == 'l' ? bl : bm, (sx + x) * scale, (sy + y) * scale, scale, scale);
                }
        }
        Dictionary<Bitmap, System.Drawing.Color> skinCache = new Dictionary<Bitmap, System.Drawing.Color>();
        // the most common colour of her skin (the pixels that turn red), for things drawn in her colour
        System.Drawing.Color SkinColor(Bitmap b0)
        {
            System.Drawing.Color skinColor;
            if (skinCache.TryGetValue(b0, out skinColor)) return skinColor;
            if (skinCache.Count > 40) skinCache.Clear();
            // the main skin colour of the original green art is its most common colour; her skin is what her look put there
            var gb = Spr.StageBase(Spr.Stage); var src = Spr.FrameRect("idle_0_0_0");
            var count = new Dictionary<int, int>(); int main = 0, mainN = 0;
            for (int y = 0; y < src.Height; y++) for (int x = 0; x < src.Width; x++)
            {
                var c = gb.GetPixel(src.X + x, src.Y + y); if (c.A < 200 || c.G < 120 || c.G <= c.R || c.G <= c.B) continue;     // green, not the outline
                int k = c.ToArgb(), n; count.TryGetValue(k, out n); count[k] = ++n; if (n > mainN) { mainN = n; main = k; }
            }
            var mine = new Dictionary<int, int>(); int best = 0, bestN = 0;
            for (int y = 0; y < src.Height; y++) for (int x = 0; x < src.Width; x++)
            {
                if (gb.GetPixel(src.X + x, src.Y + y).ToArgb() != main) continue;
                int k = b0.GetPixel(src.X + x, src.Y + y).ToArgb(), n; mine.TryGetValue(k, out n); mine[k] = ++n; if (n > bestN) { bestN = n; best = k; }
            }
            skinColor = bestN > 0 ? System.Drawing.Color.FromArgb(255, System.Drawing.Color.FromArgb(best)) : System.Drawing.Color.FromArgb(149, 209, 80);
            skinCache[b0] = skinColor; return skinColor;
        }

        // ---------------------------------------------------------- she takes the colour she just picked
        float TintAlpha(long now)
        {
            if (tintAt < 0) return 0;
            long t = now - tintAt;
            if (t < 4000) return 1;
            if (t < 5200) return 1 - (t - 4000) / 1200f;
            tintAt = -1; return 0;
        }
        void DrawTint(Graphics g, Rectangle dst, Rectangle src, long now)
        {
            float a = TintAlpha(now); if (a <= 0) return;
            var sh = TintSheet(); if (sh != null) DrawAlpha(g, sh, dst, src, a);
        }
        // her skin (the pixels that turn red when she is angry) recoloured with the picked colour, shading kept
        Bitmap TintSheet()
        {
            var b0 = Spr.Sheets[0]; var hot = Spr.Sheets[Spr.Sheets.Length - 1];
            if (tintSheet != null && tintFrom == b0 && tintSheetColor.ToArgb() == tintColor.ToArgb()) return tintSheet;
            if (tintSheet != null) tintSheet.Dispose();
            int w = b0.Width, h = b0.Height;
            var outB = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            var r = new Rectangle(0, 0, w, h);
            var d0 = b0.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var d1 = hot.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var d2 = outB.LockBits(r, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                int n = w * h; var a0 = new int[n]; var a1 = new int[n]; var a2 = new int[n];
                Marshal.Copy(d0.Scan0, a0, 0, n); Marshal.Copy(d1.Scan0, a1, 0, n);
                double sum = 0; int cnt = 0;
                for (int i = 0; i < n; i++) if (((a0[i] >> 24) & 255) > 0 && a0[i] != a1[i]) { sum += Lum(a0[i]); cnt++; }
                double avg = cnt > 0 ? Math.Max(1, sum / cnt) : 128;
                for (int i = 0; i < n; i++)
                {
                    if (((a0[i] >> 24) & 255) == 0 || a0[i] == a1[i]) continue;
                    double f = Lum(a0[i]) / avg;
                    a2[i] = (a0[i] & unchecked((int)0xFF000000)) | (Shade(tintColor.R, f) << 16) | (Shade(tintColor.G, f) << 8) | Shade(tintColor.B, f);
                }
                Marshal.Copy(a2, 0, d2.Scan0, n);
            }
            finally { b0.UnlockBits(d0); hot.UnlockBits(d1); outB.UnlockBits(d2); }
            tintSheet = outB; tintFrom = b0; tintSheetColor = tintColor;
            return tintSheet;
        }
        static double Lum(int c) { return 0.3 * ((c >> 16) & 255) + 0.59 * ((c >> 8) & 255) + 0.11 * (c & 255); }
        static int Shade(int c, double f) { double v = f <= 1 ? c * (0.25 + 0.75 * f) : c + (255 - c) * Math.Min(1, (f - 1) * 1.2); return Math.Max(0, Math.Min(255, (int)v)); }

        // ---------------------------------------------------------- her eyes peeking over the selection frame
        Dictionary<string, Bitmap> eyeCache = new Dictionary<string, Bitmap>();
        public Bitmap PeekEyes(double dx, double dy)
        {
            int lx = 0, ly = 0;
            if (Math.Sqrt(dx * dx + dy * dy) > 30)
            {
                int oct = (int)Math.Round(Math.Atan2(dy, dx) / (Math.PI / 4));
                int[] ox = { 1, 1, 0, -1, -1, -1, 0, 1 }, oy = { 0, 1, 1, 1, 0, -1, -1, -1 };
                int o = ((oct % 8) + 8) % 8; lx = ox[o]; ly = oy[o];
            }
            string frame = "idle_" + lx + "_" + ly + "_0", key = frame + scale + Spr.Stage;
            Bitmap b;
            if (eyeCache.TryGetValue(key, out b)) return b;
            var src = Spr.FrameRect(frame); var sh = Spr.Sheets[0];
            int top = -1, left = 99, right = -1;
            for (int y = 0; y < src.Height && top < 0; y++) for (int x = 0; x < src.Width; x++) if (sh.GetPixel(src.X + x, src.Y + y).A > 0) { top = y; break; }
            if (top < 0) top = 0;
            int rows = 12;
            for (int y = top; y < top + rows; y++) for (int x = 0; x < src.Width; x++) if (sh.GetPixel(src.X + x, src.Y + y).A > 0) { if (x < left) left = x; if (x > right) right = x; }
            if (right < left) { left = 0; right = src.Width - 1; }
            int s = Math.Max(2, scale);
            b = new Bitmap((right - left + 1) * s, rows * s, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(sh, new Rectangle(0, 0, b.Width, b.Height), new Rectangle(src.X + left, src.Y + top, right - left + 1, rows), GraphicsUnit.Pixel);
            }
            eyeCache[key] = b;
            return b;
        }
        public Point MouthPoint() { return MouthScreen(); }
        public void CheerUp() { happyUntil = Program.NowMs() + 1200; Hop(170); }
        public int Scale { get { return scale; } }
        public Rectangle BodyRect() { return FrogScreenRect(); }

        // she goes in front of the frozen screen and lets the clicks through while a tool is open
        void ToolFront(bool on)
        {
            try
            {
                int ex = Native.GetWindowLong(Handle, -20);
                Native.SetWindowLong(Handle, -20, on ? ex | Native.WS_EX_TRANSPARENT : ex & ~Native.WS_EX_TRANSPARENT);
                if (on) Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
            }
            catch { }
        }
        Bitmap GrabScreen(Rectangle vs)
        {
            var hide = new List<Form>(); foreach (Form f in Application.OpenForms) hide.Add(f);
            foreach (var f in hide) Hotkeys.Hide(f, true);
            try
            {
                var b = new Bitmap(vs.Width, vs.Height, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(b)) g.CopyFromScreen(vs.Location, Point.Empty, vs.Size);
                return b;
            }
            finally { foreach (var f in hide) Hotkeys.Hide(f, false); }
        }
        internal void ToolClosed() { toolForm = null; ToolFront(false); }
        internal void ToolCancel() { ToolClosed(); toolMode = null; typing = false; shotFor = null; }

        // ---------------------------------------------------------- screenshot and text from the screen
        public void StartShot(bool ocr)
        {
            if (IsCompanion) { var m = Main; if (m != null) m.StartShot(ocr); return; }
            if (ToolBusy) return;
            RadialMenu.CloseAll();
            Wake(); devUntil = 0;
            var vs = SystemInformation.VirtualScreen;
            Bitmap shot;
            try { shot = GrabScreen(vs); } catch (Exception e) { Program.Log("grab: " + e.Message); return; }
            toolMode = ocr ? "type" : "camera"; typing = ocr; toolSince = Program.NowMs(); toolUntil = 0;
            var f = new SelectForm(this, shot, vs, ocr); toolForm = f;
            f.Show(); f.Activate(); ToolFront(true);
        }
        internal void ShotTaken(Rectangle screen, Bitmap crop)
        {
            if (ShotForSomeone(screen, crop)) return;
            ToolClosed();
            long now = Program.NowMs();
            toolMode = "flash"; toolSince = now; toolUntil = now + 900;
            new FlashForm(screen).Go();
            string path = SaveShot(crop);
            try { Clipboard.SetImage(crop); } catch (Exception e) { Program.Log("clipboard: " + e.Message); }
            var thumb = Thumb(crop, 150, 100);
            crop.Dispose();
            ShowTalk(thumb, null, path);
        }
        string SaveShot(Bitmap b)
        {
            try
            {
                string dir = ShotDir(); Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "Capture " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss") + ".png");
                b.Save(path, ImageFormat.Png);
                return path;
            }
            catch (Exception e)
            {   // Images can be locked by Windows (controlled folder access): fall back on a folder of her own
                Program.Log("save shot: " + e.Message);
                try
                {
                    string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Captures Pistache");
                    Directory.CreateDirectory(dir);
                    string path = Path.Combine(dir, "Capture " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss") + ".png");
                    b.Save(path, ImageFormat.Png);
                    S.ShotDir = dir; S.Save();
                    return path;
                }
                catch (Exception e2) { Program.Log("save shot 2: " + e2.Message); return null; }
            }
        }
        public string ShotDir()
        {
            if (!string.IsNullOrEmpty(S.ShotDir)) return S.ShotDir;
            if (FolderLocked()) return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Captures Pistache");
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Pistache");
        }
        static bool FolderLocked()
        {
            try
            {
                using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows Defender\Windows Defender Exploit Guard\Controlled Folder Access"))
                { var v = k == null ? null : k.GetValue("EnableControlledFolderAccess"); return v is int && (int)v == 1; }
            }
            catch { return false; }
        }
        static Bitmap Thumb(Bitmap src, int mw, int mh)
        {
            double k = Math.Min(1.0, Math.Min(mw / (double)src.Width, mh / (double)src.Height));
            int w = Math.Max(1, (int)(src.Width * k)), h = Math.Max(1, (int)(src.Height * k));
            var b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(src, 0, 0, w, h); }
            return b;
        }
        internal void OcrTaken(Bitmap crop)
        {
            ToolClosed();
            typing = true; toolMode = "type"; toolUntil = 0;
            long started = Program.NowMs();
            var th = new Thread(delegate ()
            {
                string txt = null;
                try { txt = Ocr.Read(crop); } catch (Exception e) { Program.Log("ocr: " + e.Message); }
                try { crop.Dispose(); } catch { }
                try
                {
                    BeginInvoke((Action)delegate
                    {
                        long wait = Math.Max(1, 1300 - (Program.NowMs() - started));      // let her type a little
                        Later((int)wait, delegate { OcrDone(txt); });
                    });
                }
                catch { }
            });
            th.IsBackground = true; th.Start();
        }
        void OcrDone(string txt)
        {
            long now = Program.NowMs();
            typing = false; toolMode = null;
            Program.Log("ocr: " + (txt == null ? "null" : txt.Length + " chars"));
            if (string.IsNullOrEmpty(txt) || txt.Trim().Length == 0)
            {
                ShowNote("tool_x", "Rien à lire ici...", null);       // and she sulks a little
                grumpyUntil = now + 2000;
                return;
            }
            try { Clipboard.SetText(txt); } catch (Exception e) { Program.Log("clipboard: " + e.Message); }
            ShowTalk(null, txt, null);
            happyUntil = now + 1500; Hop(200);
        }

        // ---------------------------------------------------------- colour picker
        public void StartPick()
        {
            if (IsCompanion) { var m = Main; if (m != null) m.StartPick(); return; }
            if (ToolBusy) return;
            RadialMenu.CloseAll();
            Wake(); devUntil = 0;
            var vs = SystemInformation.VirtualScreen;
            Bitmap shot;
            try { shot = GrabScreen(vs); } catch (Exception e) { Program.Log("grab: " + e.Message); return; }
            toolMode = "pick"; toolSince = Program.NowMs(); toolUntil = 0;
            var f = new PickForm(this, shot, vs); toolForm = f;
            f.Show(); f.Activate(); ToolFront(true); f.TongueOnTop();
            ShowSwatches(0, true);
        }
        internal void PickDone(Color c)
        {
            ToolClosed();
            long now = Program.NowMs();
            if (c.IsEmpty) { toolMode = null; return; }
            try { Clipboard.SetText(ColorFmt.Format(c, S.ColorFormat)); } catch (Exception e) { Program.Log("clipboard: " + e.Message); }
            AddRecent(c);
            toolMode = "got"; toolSince = now; toolUntil = now + 4000;
            tintColor = c; tintAt = now; laughUntil = now + 1300; redness = 0; cooling = false;
            ShowSwatches(4500, false);
        }
        void AddRecent(Color c)
        {
            var l = new List<string>(); l.Add(ColorFmt.Hex(c));
            foreach (var h in (S.RecentColors ?? "").Split(',')) if (h.Length == 6 && !l.Contains(h) && l.Count < 6) l.Add(h);
            S.RecentColors = string.Join(",", l.ToArray()); S.Save();
        }
        public List<Color> RecentColors()
        {
            var l = new List<Color>();
            foreach (var h in (S.RecentColors ?? "").Split(',')) { if (h.Length != 6) continue; var c = ColorFmt.FromHex(h); if (!c.IsEmpty) l.Add(c); }
            return l;
        }
        // a little row of colour squares next to her for a few seconds; ms = 0: until the picker closes
        public void ShowSwatches(int ms, bool passive)
        {
            if (IsCompanion) { var m = Main; if (m != null) m.ShowSwatches(ms, passive); return; }
            var cols = RecentColors();
            if (swatchForm != null && !swatchForm.IsDisposed) swatchForm.Close();
            swatchForm = null;
            if (cols.Count == 0)
            {
                if (!passive) ShowNote("tool_pick", "Pas encore de couleur", Hotkeys.Show(S.HotPick) + " pour en prendre");
                return;
            }
            swatchForm = new SwatchForm(this, cols, ms, passive);
            swatchForm.Open();
            if (!passive && toolMode == null && ms > 0) { long now = Program.NowMs(); toolMode = "look"; toolSince = now; toolUntil = now + Math.Min(ms, 3500); }
        }
        internal void CopyRecent(Color c)
        {
            try { Clipboard.SetText(ColorFmt.Format(c, S.ColorFormat)); } catch { }
            AddRecent(c);
            happyUntil = Program.NowMs() + 900;
        }
        internal void CloseSwatches() { if (swatchForm != null && !swatchForm.IsDisposed) swatchForm.Close(); swatchForm = null; }

        // the picker shortcut: opens the picker; pressed again while picking: closes it and shows her colours big
        void PickKey()
        {
            var pf = toolForm as PickForm;
            if (pf != null && !pf.IsDisposed) { pf.Close(); Later(60, delegate { ShowSwatches(5000, false); }); return; }
            StartPick();
        }
        public void ToggleSwatches()
        {
            if (IsCompanion) { var m = Main; if (m != null) m.ToggleSwatches(); return; }
            if (swatchForm != null && !swatchForm.IsDisposed) { CloseSwatches(); if (toolMode == "look") toolMode = null; return; }
            ShowSwatches(5000, false);
        }
        // ---------------------------------------------------------- bubbles: a short note next to her, a speech bubble above her
        NearFrogForm bubble;
        public void ShowNote(string icon, string title, string sub)
        {
            if (bubble != null && !bubble.IsDisposed) bubble.Close();
            bubble = new ToolBubble(this, icon, title, sub); bubble.Open();
        }
        public void ShowWell(string icon, string title, string sub)
        {
            if (bubble != null && !bubble.IsDisposed) bubble.Close();
            bubble = new WellBubble(this, icon, title, sub); bubble.Open();
        }
        public void ShowTalk(Bitmap thumb, string text, string file)
        {
            if (bubble != null && !bubble.IsDisposed) bubble.Close();
            bubble = new TalkBubble(this, thumb, text, file); bubble.Open();
        }
        public System.Drawing.Color SkinOf() { return SkinColor(Spr.Sheets[0]); }
        public double MouthDistance(Point p) { return Distance(p, MouthScreen()); }
        // the speech bubble dragged toward her: the closer to her mouth, the wider it opens
        internal void BubbleNear(Point at)
        {
            if (toolMode != null) { toolMode = null; toolUntil = 0; }
            eating = true; Wake();
            gapeTarget = Clamp(1 - (Distance(at, MouthScreen()) - 10 * scale) / (40 * scale), 0.15, 1);
        }
        internal void BubbleAway() { eating = false; }
        // dropped on her: gulp, then into the last Claude conversation (attached / pasted, never sent)
        internal bool EatBubble(Point at, string file, string text)
        {
            eating = false;
            if (Distance(at, MouthScreen()) > 24 * scale) return false;
            long now = Program.NowMs();
            dropAt = now; dropPt = at; swallowUntil = now + 170; chompUntil = now + 420; gulpUntil = now + 900; happyUntil = now + 2700; lastActivity = now;
            Later(950, delegate { if (file != null) AttachToClaude(new[] { file }); else if (!string.IsNullOrEmpty(text)) AttachText(text); });
            return true;
        }
        void AttachText(string text)
        {
            try { Clipboard.SetText(text); } catch { return; }
            bool running = false;
            foreach (var p in Process.GetProcessesByName("claude")) if (p.MainWindowHandle != IntPtr.Zero) running = true;
            OpenClaude();
            Later(running ? 450 : 4000, delegate
            {
                Native.keybd_event(0x11, 0, 0, UIntPtr.Zero); Native.keybd_event(0x56, 0, 0, UIntPtr.Zero);
                Native.keybd_event(0x56, 0, 2, UIntPtr.Zero); Native.keybd_event(0x11, 0, 2, UIntPtr.Zero);
            });
        }

        // ---------------------------------------------------------- tests (PISTACHE_DEVCMD)
        void ToolDev(string k)
        {
            var vs = SystemInformation.VirtualScreen; var wa = WorkArea();
            switch (k)
            {
                case "t_menu": ShowWorkMenu(); break;
                case "t_shot": case "t_ocr":
                    StartShot(k == "t_ocr");
                    { var f = toolForm as SelectForm; if (f != null) f.Demo(k == "t_ocr" ? new Rectangle(wa.X + 680, wa.Y + 690, 260, 90) : new Rectangle(wa.X + 200, wa.Y + 200, 520, 300)); }
                    break;
                case "t_shotend": { var f = toolForm as SelectForm; if (f != null) f.DemoFinish(); } break;
                case "t_pick":
                    StartPick();
                    { var f = toolForm as PickForm; if (f != null) f.Demo = new Point(CenterX - 260 * scale / 3, (int)py - 160 * scale / 3); }
                    break;
                case "t_pickmove": { var f = toolForm as PickForm; if (f != null) f.Demo = new Point(wa.X + 1000, wa.Y + 820); } break;
                case "t_pickend": { var f = toolForm as PickForm; if (f != null) f.DemoClick(); } break;
                case "t_swatch": ShowSwatches(6000, false); break;
                case "t_esc": if (ToolBusy) toolForm.Close(); break;
                case "t_home": ResetPosition(); break;
                case "t_ring": RadialMenu.ToggleRing(this, new Point(wa.X + 700, wa.Y + 500), scale); break;
                case "t_trancecur": RadialMenu.CloseAll(); RadialMenu.ToggleRing(this, new Point(wa.X + 700, wa.Y + 500), scale); RadialMenu.DevCursor = new Point(115, 70); break;
                case "t_trancehov": RadialMenu.CloseAll(); RadialMenu.ToggleRing(this, new Point(wa.X + 700, wa.Y + 500), scale); RadialMenu.DevHover = 2; break;
                case "t_tranceclose": RadialMenu.CloseAll(); break;
                case "t_pick2": PickKey(); break;
                case "t_giant": StartGiant(); break;
                case "t_remind": StartRemind(new AgItem { Text = "Sortir le linge", HasDue = true, Due = DateTime.Now }); break;
                case "t_clip": ClipForm.Toggle(this); break;
                case "t_folders": ShowFolders(new Point(wa.X + 700, wa.Y + 500)); break;
                case "t_agenda": ShowAgenda(); break;
                case "t_quick": ShowReminder(); break;
                case "t_files": RadialMenu.ToggleRing(this, new Point(wa.X + 700, wa.Y + 500), scale, "files"); break;
                case "t_chars": RadialMenu.ToggleRing(this, new Point(wa.X + 700, wa.Y + 500), scale, "chars"); break;
                case "t_timering": RadialMenu.ToggleRing(this, new Point(wa.X + 700, wa.Y + 500), scale, "timer"); break;
                case "t_snipdemo":
                    Snippets.Items.Clear();
                    Snippets.Items.Add(new Snippets.Snip { Icon = "sn_home", Title = "Adresse", Text = "12 rue des Lilas\n75000 Paris", Color = 0xFFE8A3 });
                    Snippets.Items.Add(new Snippets.Snip { Icon = "sn_mail", Title = "Mail perso", Text = "moi@exemple.fr", Color = 0xCFE3F7 });
                    Snippets.Items.Add(new Snippets.Snip { Icon = "sn_case", Title = "Mail pro", Text = "prenom@travail.fr" });
                    Snippets.Items.Add(new Snippets.Snip { Icon = "sn_pen", Title = "Signature", Text = "Bonne journée,\nPrénom Nom", Color = 0xD8F0C0 });
                    RadialMenu.ToggleRing(this, new Point(wa.X + 700, wa.Y + 500), scale, "snippets"); break;
                case "t_snipset": SnippetsForm.Open(this); break;
                case "t_ringset": ToolsRingForm.Open(this); break;
                case "t_convert": ConvertForm.Open(this, new Point(wa.X + 700, wa.Y + 500)); ConvertForm.DevInput("30 cm"); break;
                case "t_conv2": ConvertForm.DevInput("20 €"); break;
                case "t_conv3": ConvertForm.DevInput("70 °F"); break;
                case "t_case": RadialMenu.ToggleRing(this, new Point(wa.X + 700, wa.Y + 500), scale, "case"); break;
                case "t_ask": case "t_askwait": case "t_asklogin":
                    {   // Demander à Claude, with a made-up text (nothing is copied, nothing is sent)
                        var fake = new Ask.Source { Kind = "text", Selected = true, Text = "La réunion de jeudi est déplacée à 14 h. Merci d'apporter le devis signé. Léa remplace Marc ce mois-ci, pour toutes les questions sur le projet." };
                        if (k == "t_ask") { Ask.StartWith(this, new Point(wa.X + 700, wa.Y + 500), fake); break; }
                        if (Ask.Bubble != null && !Ask.Bubble.IsDisposed) Ask.Bubble.Close();
                        var b = new AskBubble(this, Ask.Items[0], fake); Ask.Bubble = b; b.Open(); b.DevBusy();
                        if (k == "t_asklogin") b.DevGot(null, true);
                        break;
                    }
                case "t_askans": if (Ask.Bubble != null && !Ask.Bubble.IsDisposed) Ask.Bubble.DevGot("- La réunion passe à jeudi, 14 h.\n- Apporter le devis signé.\n- Léa remplace Marc ce mois-ci : c'est elle qu'il faut contacter pour toutes les questions sur le projet.", false); break;
                case "t_askrep": if (Ask.Bubble != null && !Ask.Bubble.IsDisposed) Ask.Bubble.DevReply("Et Marc revient quand ?", "Le message ne le dit pas. Marc est remplacé « ce mois-ci » : il revient sans doute le mois prochain."); break;
                case "t_asks": AsksForm.Open(this); break;
                case "t_askcap":
                    {
                        var bmp = new Bitmap(150, 96);
                        using (var gg = Graphics.FromImage(bmp)) { gg.Clear(System.Drawing.Color.FromArgb(234, 243, 253)); gg.FillRectangle(new SolidBrush(System.Drawing.Color.FromArgb(242, 201, 76)), 12, 12, 50, 34); gg.FillEllipse(new SolidBrush(System.Drawing.Color.FromArgb(127, 178, 232)), 84, 14, 34, 34); for (int x = 12; x < 138; x += 9) gg.FillRectangle(Brushes.Gray, x, 70, 6, 4); }
                        string pth = Path.Combine(ClaudeCli.WorkDir, "demo.png"); try { bmp.Save(pth, ImageFormat.Png); } catch { }
                        ShowTalk(bmp, null, pth); break;
                    }
                case "t_timer": TimerForm.Start(this, 1); break;
                case "t_postit": NoteForm.Toggle(this); break;
                case "t_ringall": RadialMenu.ToggleRing(this, new Point(wa.X + 700, wa.Y + 500), scale, "work"); break;
                case "t_agdemo":
                    {   // sample list, in memory only (nothing saved)
                        var td = DateTime.Today;
                        Agenda.Items = new List<AgItem> {
                            new AgItem { Text = "Payer la facture EDF", HasDue = true, HasTime = false, Due = td.AddDays(-1) },
                            new AgItem { Text = "Appeler maman", HasDue = true, Due = td.AddHours(23) },
                            new AgItem { Text = "Réunion projet", Rdv = true, HasDue = true, Due = td.AddHours(14.5) },
                            new AgItem { Text = "Acheter du pain", HasDue = true, HasTime = false, Due = td.AddDays(2) },
                            new AgItem { Text = "Dentiste", Rdv = true, HasDue = true, Due = td.AddDays(1).AddHours(15) },
                            new AgItem { Text = "Renouveler le passeport", HasDue = true, HasTime = false, Due = td.AddDays(6) },
                            new AgItem { Text = "Trier les photos de vacances" },
                            new AgItem { Text = "Arroser les plantes", Done = true } };
                        ShowAgenda();
                    }
                    break;
                case "t_agtype": ShowAgenda(); if (agendaForm != null) agendaForm.DemoType(Environment.GetEnvironmentVariable("PISTACHE_TESTTEXT") ?? "Dentiste demain 15h"); break;
                case "t_agpick": ShowAgenda(); if (agendaForm != null) agendaForm.DemoPicker(); break;
                case "t_setup": ShowAgendaSetup(false); break;
                case "t_tuto": ShowAgendaSetup(true); break;
                case "t_note": OcrDone(""); break;
                case "t_link":
                    {   // tests: links the agenda to a local test repository, adds a task, sends it
                        string u = Environment.GetEnvironmentVariable("PISTACHE_TESTREPO");
                        var th = new Thread(() =>
                        {
                            string r = GitSync.Link(u, s => Program.Log("link: " + s));
                            Program.Log("link result: " + (r ?? "ok"));
                            BeginInvoke((Action)(() => { Agenda.Load(); GitSync.MergeLocal(); Agenda.Items.Add(new AgItem { Text = "Test synchro", HasDue = true, Due = DateTime.Now.AddHours(2) }); Agenda.Save("Test : synchro"); }));
                        });
                        th.IsBackground = true; th.Start();
                    }
                    break;
                case "t_drag": { var tb = bubble as TalkBubble; if (tb != null) tb.DemoDrag(MouthScreen(), 0.35); } break;
                case "t_drag2": { var tb = bubble as TalkBubble; if (tb != null) tb.DemoDrag(MouthScreen(), 0); } break;
            }
        }
    }

    // ------------------------------------------------------------------ OCR through Windows.Media.Ocr (a tiny PowerShell script, offline)
    static class Ocr
    {
        const string Script = @"param([string]$Img)
[Console]::OutputEncoding = [Text.Encoding]::UTF8
try {
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$null = [Windows.Media.Ocr.OcrEngine, Windows.Foundation, ContentType = WindowsRuntime]
$null = [Windows.Storage.StorageFile, Windows.Storage, ContentType = WindowsRuntime]
$null = [Windows.Graphics.Imaging.BitmapDecoder, Windows.Graphics, ContentType = WindowsRuntime]
$asTask = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
function Await($op, [Type]$t) { $task = $asTask.MakeGenericMethod($t).Invoke($null, @($op)); $task.Wait(); $task.Result }
$file = Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync($Img)) ([Windows.Storage.StorageFile])
$stream = Await ($file.OpenAsync([Windows.Storage.FileAccessMode]::Read)) ([Windows.Storage.Streams.IRandomAccessStream])
$dec = Await ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($stream)) ([Windows.Graphics.Imaging.BitmapDecoder])
$bmp = Await ($dec.GetSoftwareBitmapAsync()) ([Windows.Graphics.Imaging.SoftwareBitmap])
$eng = [Windows.Media.Ocr.OcrEngine]::TryCreateFromUserProfileLanguages()
if ($eng -eq $null) { $eng = [Windows.Media.Ocr.OcrEngine]::TryCreateFromLanguage((New-Object Windows.Globalization.Language 'en-US')) }
$res = Await ($eng.RecognizeAsync($bmp)) ([Windows.Media.Ocr.OcrResult])
$stream.Dispose()
foreach ($l in $res.Lines) { [Console]::Out.WriteLine($l.Text) }
} catch { [Console]::Error.WriteLine($_.Exception.Message) }
";
        public static string Read(Bitmap crop)
        {
            string dir = Program.DataDir, script = Path.Combine(dir, "ocr.ps1"), img = Path.Combine(dir, "ocr.png");
            if (!File.Exists(script) || File.ReadAllText(script) != Script) File.WriteAllText(script, Script, new UTF8Encoding(true));
            // bigger letters read better: double small zones, on white
            int k = crop.Width * 2 <= 4000 && crop.Height * 2 <= 4000 ? 2 : 1;
            using (var b = new Bitmap(crop.Width * k + 20, crop.Height * k + 20, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(b))
                {
                    g.Clear(Color.White); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(crop, 10, 10, crop.Width * k, crop.Height * k);
                }
                b.Save(img, ImageFormat.Png);
            }
            var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + script + "\" \"" + img + "\"")
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
            using (var p = Process.Start(psi))
            {
                string err = null;
                var et = new Thread(delegate () { try { err = p.StandardError.ReadToEnd(); } catch { } }); et.IsBackground = true; et.Start();
                string outp = p.StandardOutput.ReadToEnd();
                if (!p.WaitForExit(30000)) { try { p.Kill(); } catch { } }
                et.Join(500);
                if (!string.IsNullOrEmpty(err) && err.Trim().Length > 0) Program.Log("ocr err: " + err.Trim());
                try { File.Delete(img); } catch { }
                var lines = new List<string>();
                foreach (var l in outp.Replace("\r", "").Split('\n')) if (l.Trim().Length > 0) lines.Add(l.TrimEnd());
                return string.Join(Environment.NewLine, lines.ToArray());
            }
        }
    }

    // ------------------------------------------------------------------ zone selection on the frozen screen (screenshot / text)
    class SelectForm : Form
    {
        FrogForm frog; Bitmap shot, dim; Rectangle vs; bool ocr, down, done; Point a, b;
        System.Windows.Forms.Timer t; Rectangle lastArea;
        public SelectForm(FrogForm f, Bitmap screen, Rectangle virt, bool textMode)
        {
            frog = f; shot = screen; vs = virt; ocr = textMode;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            Bounds = vs; DoubleBuffered = true; KeyPreview = true; Cursor = Cursors.Cross; Text = "Pistache";
            dim = new Bitmap(shot);
            using (var g = Graphics.FromImage(dim)) using (var br = new SolidBrush(Color.FromArgb(140, 8, 10, 18))) g.FillRectangle(br, 0, 0, dim.Width, dim.Height);
            t = new System.Windows.Forms.Timer { Interval = 70 };
            t.Tick += delegate { if (down) Invalidate(Area(Sel)); };
            t.Start();
        }
        Rectangle Sel { get { return Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X) + 1, Math.Max(a.Y, b.Y) + 1); } }
        Rectangle Area(Rectangle r) { var x = Rectangle.Inflate(r, 8, 8); x = Rectangle.Union(x, new Rectangle(r.X + r.Width / 2 - 90, r.Y - 60, 180, 62)); x = Rectangle.Union(x, new Rectangle(r.Right - 200, r.Bottom, 210, 40)); x = Rectangle.Union(x, new Rectangle(r.Right - 200, r.Y - 40, 210, 40)); return x; }
        void Refresh2() { var ar = Area(Sel); Invalidate(Rectangle.Union(ar, lastArea)); lastArea = ar; }
        public void Demo(Rectangle screenRect) { a = new Point(screenRect.X - vs.X, screenRect.Y - vs.Y); b = new Point(screenRect.Right - vs.X, screenRect.Bottom - vs.Y); down = true; Refresh2(); }
        public void DemoFinish() { down = false; Finish(Sel); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { Close(); return; }
            if (e.Button != MouseButtons.Left) return;
            down = true; a = b = e.Location; Refresh2();
        }
        protected override void OnMouseMove(MouseEventArgs e) { if (down) { b = e.Location; Refresh2(); } }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || !down) return;
            down = false; b = e.Location;
            var r = Sel;
            if (r.Width < 6 || r.Height < 6) { Close(); return; }
            Finish(r);
        }
        void Finish(Rectangle r)
        {
            r.Intersect(new Rectangle(0, 0, shot.Width, shot.Height));
            if (r.Width < 2 || r.Height < 2) { Close(); return; }
            var crop = shot.Clone(r, PixelFormat.Format32bppArgb);
            var scr = new Rectangle(r.X + vs.X, r.Y + vs.Y, r.Width, r.Height);
            done = true; Close();
            if (ocr) frog.OcrTaken(crop); else frog.ShotTaken(scr, crop);
        }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); base.OnKeyDown(e); }
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            t.Stop(); t.Dispose();
            if (!done) frog.ToolCancel();
            shot.Dispose(); dim.Dispose();
            base.OnFormClosed(e);
        }
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; var clip = e.ClipRectangle;
            g.CompositingMode = CompositingMode.SourceCopy; g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(dim, clip, clip, GraphicsUnit.Pixel);
            if (!down && Sel.Width <= 1) return;
            var r = Sel; var ir = Rectangle.Intersect(r, clip);
            if (!ir.IsEmpty) g.DrawImage(shot, ir, ir, GraphicsUnit.Pixel);
            g.CompositingMode = CompositingMode.SourceOver; g.PixelOffsetMode = PixelOffsetMode.Default;
            int s = Math.Max(2, frog.Scale);
            // her eyes peeking over the top edge, looking at the corner being dragged
            if (r.Width > 60 && r.Height > 24)
            {
                double ex = r.X + r.Width / 2.0, ey = r.Y;
                var eyes = frog.PeekEyes(b.X - ex, b.Y - ey);
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                g.SetClip(new Rectangle(0, 0, Width, r.Y + 1));               // the bottom of her head stays behind the frame
                g.DrawImage(eyes, (int)(ex - eyes.Width / 2), r.Y - eyes.Height + s * 3, eyes.Width, eyes.Height);
                g.ResetClip();
                g.PixelOffsetMode = PixelOffsetMode.Default;
            }
            // dashed frame (marching ants): white under, green dashes over
            float off = (Program.NowMs() / 70) % 8;
            var skin = frog.SkinOf(); var dark = Color.FromArgb(skin.R * 6 / 10, skin.G * 6 / 10, skin.B * 6 / 10);
            using (var pw = new Pen(Color.White, 2f)) g.DrawRectangle(pw, r.X, r.Y, r.Width - 1, r.Height - 1);
            using (var pg = new Pen(skin, 2f) { DashPattern = new float[] { 3, 3 }, DashOffset = off }) g.DrawRectangle(pg, r.X, r.Y, r.Width - 1, r.Height - 1);
            // size pill (with the text icon for the OCR)
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (var f = new Font("Segoe UI", 12f, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                string txt = r.Width + " × " + r.Height;
                var sz = g.MeasureString(txt, f);
                int iconW = ocr ? 18 : 0;
                float w = sz.Width + 14 + iconW, h = 22, x = r.Right - w, y = r.Bottom + 6;
                if (y + h > Height - 4) y = r.Bottom - h - 6;
                if (x < 4) x = 4;
                using (var path = Theme.Round(new RectangleF(x, y, w, h), 8))
                {
                    using (var br = new SolidBrush(Color.FromArgb(245, 255, 255, 255))) g.FillPath(br, path);
                    using (var pen = new Pen(skin, 2f)) g.DrawPath(pen, path);
                }
                if (ocr)
                {
                    Rectangle tr;
                    if (frog.Spr.Overlays.TryGetValue("tool_text", out tr))
                    {
                        g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                        g.DrawImage(frog.Spr.Over, new Rectangle((int)x + 7, (int)y + 4, tr.Width * 14 / Math.Max(tr.Width, tr.Height), tr.Height * 14 / Math.Max(tr.Width, tr.Height)), tr, GraphicsUnit.Pixel);
                        g.PixelOffsetMode = PixelOffsetMode.Default;
                    }
                }
                using (var br = new SolidBrush(dark)) g.DrawString(txt, f, br, x + 7 + iconW, y + 3);
            }
            g.SmoothingMode = SmoothingMode.None;
        }
    }

    // ------------------------------------------------------------------ the white flash on the zone just captured
    class FlashForm : OverlayForm
    {
        Rectangle r; long start; System.Windows.Forms.Timer t;
        public FlashForm(Rectangle zone) { r = zone; }
        public void Go()
        {
            start = Program.NowMs(); Bounds = r; Show(); Paint2();
            t = new System.Windows.Forms.Timer { Interval = 16 };
            t.Tick += delegate { if (!Paint2()) { t.Stop(); t.Dispose(); Close(); } };
            t.Start();
        }
        bool Paint2()
        {
            float k = (Program.NowMs() - start) / 380f; if (k >= 1) return false;
            int a = (int)(235 * (1 - k) * (1 - k));
            using (var b = new Bitmap(Math.Max(1, r.Width), Math.Max(1, r.Height), PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(b)) g.Clear(Color.FromArgb(a, 255, 255, 255));
                Native.Present(this, b, r.X, r.Y);
            }
            return true;
        }
    }

    // ------------------------------------------------------------------ colour picker: frozen screen, a big lens, her tongue on it
    // The frozen screen is a plain window that never repaints; the tongue AND the lens are drawn together in one layered
    // window above her, in the same frame, so the tongue tip is always stuck to the lens rim.
    class PickForm : Form
    {
        FrogForm frog; Bitmap shot; Rectangle vs; System.Windows.Forms.Timer t; PickLens lens;
        bool done, cursorHidden;
        public Point? Demo;
        public PickForm(FrogForm f, Bitmap screen, Rectangle virt)
        {
            frog = f; shot = screen; vs = virt;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            Bounds = vs; DoubleBuffered = true; KeyPreview = true; Text = "Pistache";
            lens = new PickLens(f, shot, vs);
            t = new System.Windows.Forms.Timer { Interval = 15 };
            t.Tick += delegate { Step(); };
        }
        public void TongueOnTop()
        {
            lens.Show(); lens.Clear();
            Native.SetWindowPos(lens.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
            if (!cursorHidden) { Cursor.Hide(); cursorHidden = true; }
            t.Start(); Step();
        }
        Point Cur() { return Demo.HasValue ? Demo.Value : Cursor.Position; }
        void Step() { lens.Draw(Cur(), frog.MouthPoint()); }
        public void DemoClick() { Pick(Cur()); }
        void Pick(Point p) { var c = lens.At(p); done = true; Close(); frog.PickDone(c); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { Close(); return; }
            if (e.Button == MouseButtons.Left) Pick(Cur());
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) Close();
            else if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) Pick(Cur());
            else if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right || e.KeyCode == Keys.Up || e.KeyCode == Keys.Down)
            {   // arrows: one pixel at a time
                var p = Cursor.Position;
                Cursor.Position = new Point(p.X + (e.KeyCode == Keys.Left ? -1 : e.KeyCode == Keys.Right ? 1 : 0), p.Y + (e.KeyCode == Keys.Up ? -1 : e.KeyCode == Keys.Down ? 1 : 0));
            }
            base.OnKeyDown(e);
        }
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            t.Stop(); t.Dispose();
            if (cursorHidden) { Cursor.Show(); cursorHidden = false; }
            lens.Close();
            if (!done) { frog.ToolCancel(); frog.CloseSwatches(); }
            shot.Dispose();
            base.OnFormClosed(e);
        }
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; var clip = e.ClipRectangle;
            g.CompositingMode = CompositingMode.SourceCopy; g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(shot, clip, clip, GraphicsUnit.Pixel);
        }
    }

    // her tongue (a bit loose, swinging) + the lens + the colour tag, in one picture
    class PickLens : OverlayForm
    {
        FrogForm frog; Bitmap shot; Rectangle vs;
        PointF lag; PointF lagV; bool lagInit;
        int Z, N = 11;
        int LR { get { return N * Z / 2 + 1; } }
        public PickLens(FrogForm f, Bitmap screen, Rectangle virt) { frog = f; shot = screen; vs = virt; Z = Math.Max(8, f.Scale * 3 + 1); }
        public void Clear() { using (var b = new Bitmap(1, 1, PixelFormat.Format32bppArgb)) Native.Present(this, b, Left, Top); }
        public Color At(Point screen) { int x = screen.X - vs.X, y = screen.Y - vs.Y; if (x < 0 || y < 0 || x >= shot.Width || y >= shot.Height) return Color.Black; return shot.GetPixel(x, y); }
        public void Draw(Point cur, Point mouth)
        {
            int scale = frog.Scale, R = LR;
            // the tip: exactly on the rim, on her side
            double dx = mouth.X - cur.X, dy = mouth.Y - cur.Y, d = Math.Max(1, Math.Sqrt(dx * dx + dy * dy));
            var tip = new PointF((float)(cur.X + dx / d * (R - 2)), (float)(cur.Y + dy / d * (R - 2)));
            // a point that follows the lens with a spring: the middle of the tongue swings behind fast moves
            if (!lagInit) { lag = tip; lagInit = true; }
            lagV = new PointF((lagV.X + (tip.X - lag.X) * 0.16f) * 0.78f, (lagV.Y + (tip.Y - lag.Y) * 0.16f) * 0.78f);
            lag = new PointF(lag.X + lagV.X, lag.Y + lagV.Y);
            float dist = (float)Math.Sqrt(Math.Pow(tip.X - mouth.X, 2) + Math.Pow(tip.Y - mouth.Y, 2));
            float sag = Math.Min(90, dist * 0.22f);
            float swX = Math.Max(-160, Math.Min(160, (lag.X - tip.X) * 0.9f)), swY = Math.Max(-160, Math.Min(160, (lag.Y - tip.Y) * 0.9f));
            var ctrl = new PointF((mouth.X + tip.X) / 2 + swX, (mouth.Y + tip.Y) / 2 + sag + swY);
            var pts = new PointF[29];
            for (int i = 0; i <= 28; i++)
            {
                float k = i / 28f, u = 1 - k;
                pts[i] = new PointF(u * u * mouth.X + 2 * u * k * ctrl.X + k * k * tip.X, u * u * mouth.Y + 2 * u * k * ctrl.Y + k * k * tip.Y);
            }
            // the box holding everything
            var c = At(cur); string txt = ColorFmt.Format(c, frog.S.ColorFormat);
            float minX = cur.X - R - 90, minY = cur.Y - R - 40, maxX = cur.X + R + 90, maxY = cur.Y + R + 40;
            foreach (var p in pts) { minX = Math.Min(minX, p.X - 4 * scale); minY = Math.Min(minY, p.Y - 4 * scale); maxX = Math.Max(maxX, p.X + 4 * scale); maxY = Math.Max(maxY, p.Y + 4 * scale); }
            int bx = (int)Math.Floor(minX / scale) * scale, by = (int)Math.Floor(minY / scale) * scale;
            int bw = (int)Math.Ceiling((maxX - bx) / scale) * scale, bh = (int)Math.Ceiling((maxY - by) / scale) * scale;
            using (var big = new Bitmap(Math.Max(1, bw), Math.Max(1, bh), PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(big))
            {
                // tongue at sprite resolution (same pixels as her), scaled up
                int sw = bw / scale, sh = bh / scale;
                using (var small = new Bitmap(Math.Max(1, sw), Math.Max(1, sh), PixelFormat.Format32bppArgb))
                {
                    using (var gs = Graphics.FromImage(small))
                    {
                        gs.SmoothingMode = SmoothingMode.None;
                        var sp = new PointF[pts.Length];
                        for (int i = 0; i < pts.Length; i++) sp[i] = new PointF((float)Math.Round((pts[i].X - bx) / scale), (float)Math.Round((pts[i].Y - by) / scale));
                        using (var outline = new Pen(Color.FromArgb(255, 14, 13, 21), 5f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                        using (var pink = new Pen(Color.FromArgb(255, 255, 146, 178), 3f) { LineJoin = LineJoin.Round })
                        { gs.DrawLines(outline, sp); gs.DrawLines(pink, sp); }
                    }
                    g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(small, new Rectangle(0, 0, sw * scale, sh * scale));
                    g.PixelOffsetMode = PixelOffsetMode.Default;
                }
                // the lens, over the end of the tongue
                int cx = cur.X - bx, cy = cur.Y - by, half = N / 2;
                var lr = new Rectangle(cx - R, cy - R, R * 2, R * 2);
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(lr);
                    g.SetClip(path);
                    int x0 = cx - N * Z / 2, y0 = cy - N * Z / 2;
                    for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
                        using (var br = new SolidBrush(At(new Point(cur.X + i - half, cur.Y + j - half)))) g.FillRectangle(br, x0 + i * Z, y0 + j * Z, Z, Z);
                    using (var grid = new Pen(Color.FromArgb(28, 0, 0, 0)))
                        for (int i = 1; i < N; i++) { g.DrawLine(grid, x0 + i * Z, y0, x0 + i * Z, y0 + N * Z); g.DrawLine(grid, x0, y0 + i * Z, x0 + N * Z, y0 + i * Z); }
                    int px0 = x0 + half * Z, py0 = y0 + half * Z;
                    g.DrawRectangle(Pens.Black, px0 - 1, py0 - 1, Z + 1, Z + 1);
                    g.DrawRectangle(Pens.White, px0, py0, Z - 1, Z - 1);
                    g.ResetClip();
                }
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var ink = new Pen(Color.FromArgb(14, 13, 21), 8f)) g.DrawEllipse(ink, lr);
                using (var pink = new Pen(Color.FromArgb(255, 146, 178), 5f)) g.DrawEllipse(pink, lr);
                using (var hi = new Pen(Color.FromArgb(255, 205, 220), 1.5f)) g.DrawArc(hi, Rectangle.Inflate(lr, -1, -1), 200, 50);
                // the colour under the centre, in the chosen format
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                using (var f = new Font("Segoe UI", 12f, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    var sz = g.MeasureString(txt, f);
                    float w = sz.Width + 30, h = 22, x = cx - w / 2, y = cy + R + 6;
                    if (cur.Y + R + 34 > vs.Bottom) y = cy - R - h - 6;
                    using (var path = Theme.Round(new RectangleF(x, y, w, h), 8))
                    {
                        using (var br = new SolidBrush(Color.FromArgb(245, 255, 253, 244))) g.FillPath(br, path);
                        using (var pen = new Pen(Color.FromArgb(255, 146, 178), 1.5f)) g.DrawPath(pen, path);
                    }
                    using (var br = new SolidBrush(c)) g.FillRectangle(br, x + 7, y + 5, 12, 12);
                    g.DrawRectangle(Pens.DimGray, x + 7, y + 5, 12, 12);
                    using (var br = new SolidBrush(Theme.Ink)) g.DrawString(txt, f, br, x + 23, y + 3);
                }
                Native.Present(this, big, bx, by);
            }
        }
    }

    // ------------------------------------------------------------------ small floating windows around her (messages, speech bubble, colours)
    abstract class NearFrogForm : Form
    {
        protected FrogForm frog; protected long born, life; protected bool hovering, passive, frozen;
        protected System.Windows.Forms.Timer t; protected int W, H; long lastTop;
        protected NearFrogForm(FrogForm f) { frog = f; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; }
        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_TOPMOST | Native.WS_EX_NOACTIVATE | (passive ? Native.WS_EX_TRANSPARENT : 0); return cp; }
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected Rectangle WorkArea() { var fr = frog.BodyRect(); return Screen.FromPoint(new Point(fr.X + fr.Width / 2, fr.Y)).WorkingArea; }
        // beside her (right, or left near the screen edge), else above her; never over her
        protected virtual Point Place(int w, int h)
        {
            var fr = frog.BodyRect(); var wa = WorkArea();
            int gap = 4 * Math.Max(2, frog.Scale) / 3 + 4;
            int x = fr.Right + gap, y = fr.Bottom - h;
            if (x + w > wa.Right - 4) x = fr.Left - gap - w;
            if (x < wa.Left + 4) { x = fr.X + fr.Width / 2 - w / 2; y = fr.Top - h - gap; }
            x = Math.Max(wa.Left + 4, Math.Min(wa.Right - w - 4, x));
            y = Math.Max(wa.Top + 4, Math.Min(wa.Bottom - h - 4, y));
            return new Point(x, y);
        }
        public void Open()
        {
            born = Program.NowMs();
            var p = Place(W, H); Bounds = new Rectangle(p.X, p.Y, W, H);
            Show(); Redraw();
            t = new System.Windows.Forms.Timer { Interval = 30 };
            t.Tick += delegate { Step(); };
            t.Start();
        }
        protected virtual bool Alive(long now) { return life <= 0 || now - born < life || hovering; }
        void Step()
        {
            long now = Program.NowMs();
            hovering = !passive && Bounds.Contains(Cursor.Position);
            if (hovering) born = Math.Max(born, now - Math.Max(0, life - 1200));
            if (!Alive(now)) { Close(); return; }
            if (!frozen) { var p = Place(W, H); if (p != Location) Location = p; }
            if (now / 400 != lastTop) { lastTop = now / 400; Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); }   // above her things
            Redraw();
        }
        protected float Fade(long now) { float a = Math.Min(1, (now - born) / 140f); if (life > 0 && !hovering && !frozen) a = Math.Min(a, Math.Max(0, (born + life - now) / 300f)); return Math.Max(0.05f, a); }
        protected abstract void Draw(Graphics g, long now);
        protected void Redraw()
        {
            using (var b = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(b)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; Draw(g, Program.NowMs()); }
                Native.Present(this, b, Left, Top);
            }
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { if (t != null) { t.Stop(); t.Dispose(); } base.OnFormClosed(e); }
        protected static Color A(Color c, float a) { return Color.FromArgb(Math.Max(0, Math.Min(255, (int)(c.A * a))), c.R, c.G, c.B); }
    }

    // a short message from her, in a pixel speech bubble above her (nothing to read, no colour yet, noted…)
    class ToolBubble : NearFrogForm
    {
        string icon, title, sub; bool right = true; const int Z = 2, TXU = 14; int wu, hu, iw;
        public ToolBubble(FrogForm f, string ic, string ti, string su) : base(f)
        {
            icon = ic; title = ti ?? ""; sub = su; life = 3500;
            var isz = icon != null ? PixDraw.SpriteSize(f, icon) : Size.Empty; iw = isz.Width > 0 ? isz.Width + 4 : 0;
            wu = Math.Max(34, iw + Math.Max(PixDraw.TextW(title), sub != null ? PixDraw.TextW(sub) : 0) + 11);
            hu = Math.Max(sub != null ? 28 : 17, isz.Height + 8);
            W = wu * Z; H = (hu + 3) * Z;
        }
        protected override Point Place(int w, int h) { return TalkBubble.Above(frog, WorkArea(), w, h, TXU * Z, out right); }
        protected override void OnMouseUp(MouseEventArgs e) { Close(); }
        protected override void Draw(Graphics g, long now)
        {
            float a = Fade(now); g.SmoothingMode = SmoothingMode.None;
            var skin = frog.SkinOf();
            PixDraw.Bubble(g, 0, 0, wu, hu, Z, A(skin, a), A(Color.White, a), right ? TXU : wu - TXU, right ? -1 : 1);
            int x = 5;
            if (iw > 0) { var isz = PixDraw.SpriteSize(frog, icon); if (a > 0.5f) PixDraw.Sprite(g, frog, icon, x * Z, (hu - isz.Height) / 2 * Z, Z); x += iw; }
            int ty = sub != null ? (hu - 20) / 2 : (hu - 8) / 2;
            PixDraw.Text(g, title, x * Z, ty * Z, A(Color.FromArgb(43, 35, 64), a), Z);
            if (sub != null) PixDraw.Text(g, sub, x * Z, (ty + 11) * Z, A(PixDraw.Dark(skin, 70), a), Z);
        }
    }

    // the big speech bubble of her reminders (water, bed time): a big icon, two lines; gone by itself after 4 s
    class WellBubble : NearFrogForm
    {
        string icon, title, sub; bool right = true; const int Z = 2, TXU = 14, IZ = 2; int wu, hu, iw;
        public WellBubble(FrogForm f, string ic, string ti, string su) : base(f)
        {
            icon = ic; title = ti ?? ""; sub = su ?? ""; life = 4000;
            var isz = PixDraw.SpriteSize(f, icon); iw = isz.Width * IZ;
            wu = Math.Max(60, 6 + iw + 6 + Math.Max(PixDraw.TextW(title), PixDraw.TextW(sub)) + 7);
            hu = Math.Max(30, isz.Height * IZ + 8);
            W = wu * Z; H = (hu + 3) * Z;
        }
        protected override Point Place(int w, int h) { return TalkBubble.Above(frog, WorkArea(), w, h, TXU * Z, out right); }
        protected override void OnMouseUp(MouseEventArgs e) { Close(); }
        protected override void Draw(Graphics g, long now)
        {
            float a = Fade(now); g.SmoothingMode = SmoothingMode.None;
            var skin = frog.SkinOf();
            PixDraw.Bubble(g, 0, 0, wu, hu, Z, A(skin, a), A(Color.White, a), right ? TXU : wu - TXU, right ? -1 : 1);
            var isz = PixDraw.SpriteSize(frog, icon);
            if (a > 0.5f) PixDraw.Sprite(g, frog, icon, 6 * Z, (hu - isz.Height * IZ) / 2 * Z, Z * IZ);
            int x = 6 + iw + 6, ty = (hu - 20) / 2;
            PixDraw.Text(g, title, x * Z, ty * Z, A(Color.FromArgb(43, 35, 64), a), Z);
            PixDraw.Text(g, sub, x * Z, (ty + 11) * Z, A(PixDraw.Dark(skin, 70), a), Z);
        }
    }

    // comic speech bubble above her head, on the side with room: the capture (or the first lines of the text read), in pixels.
    // Click: open the folder. Hold and drag it into her mouth: it shrinks as it gets close; dropped small in her mouth, she eats it
    // and it goes into the last Claude conversation. Dropped anywhere else, it goes back.
    class TalkBubble : NearFrogForm
    {
        Bitmap thumb; string text, file; string[] lines; bool right = true, down, dragging; Point downAt;
        int BW, BH, wu, hu; float zoom = 1; Rectangle chip; const string ChipText = "Demander à Claude";
        const int Z = 2, TAIL = 3 * Z, TXU = 14, TX = TXU * Z;
        public TalkBubble(FrogForm f, Bitmap th, string txt, string path) : base(f)
        {
            thumb = th; text = txt; file = path; life = 4000;
            if (thumb != null) { wu = (thumb.Width + Z - 1) / Z + 8; hu = (thumb.Height + Z - 1) / Z + 8; }
            else
            {
                var all = (text ?? "").Replace("\r", "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                var l = new List<string>();
                for (int i = 0; i < Math.Min(2, all.Length); i++) l.Add(PixDraw.Fit(i == 1 && all.Length > 2 ? all[i] + " ..." : all[i], 130));
                if (l.Count == 0) l.Add("");
                lines = l.ToArray();
                int mw = 0; foreach (var s in lines) mw = Math.Max(mw, PixDraw.TextW(s));
                wu = Math.Max(40, mw + 11); hu = lines.Length * 11 + 7;
            }
            {   // ask Claude about it
                int cw = PixDraw.TextW(ChipText) + 22;
                wu = Math.Max(wu, cw + 8); chip = new Rectangle(4, hu - 2, cw, 13); hu = chip.Bottom + 4;
            }
            BW = wu * Z; BH = hu * Z + TAIL; W = BW; H = BH;
            Cursor = Cursors.Hand;
        }
        // above her head, the tail toward her, on the side where there is room
        public static Point Above(FrogForm frog, Rectangle wa, int w, int h, int tx, out bool right)
        {
            var fr = frog.BodyRect();
            int headX = fr.X + fr.Width / 2, top = fr.Top - 2 * frog.Scale;
            right = headX + w - tx <= wa.Right - 4;
            int x = right ? headX - tx : headX - w + tx;
            x = Math.Max(wa.Left + 4, Math.Min(wa.Right - w - 4, x));
            return new Point(x, Math.Max(wa.Top + 4, top - h));
        }
        protected override Point Place(int w, int h) { return Above(frog, WorkArea(), w, h, TX, out right); }
        protected override bool Alive(long now) { return down || base.Alive(now); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            down = true; downAt = Cursor.Position;
        }
        void Follow(Point c)
        {
            int s = frog.Scale; double d = frog.MouthDistance(c);
            zoom = (float)Math.Max(0.36, Math.Min(1, (d - 8 * s) / (90.0 * s)));
            W = Math.Max(8, (int)(BW * zoom)); H = Math.Max(8, (int)((BH - TAIL) * zoom));
            Location = new Point(c.X - W / 2, c.Y - H / 2);
            frog.BubbleNear(c);
            Redraw();
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!down) return;
            var c = Cursor.Position;
            if (!dragging && (Math.Abs(c.X - downAt.X) > 6 || Math.Abs(c.Y - downAt.Y) > 6)) { dragging = true; frozen = true; }
            if (dragging) Follow(c);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!down) return;
            down = false;
            if (!dragging && chip.Contains(new Point(e.X / Z, e.Y / Z)))
            {
                var s = file != null ? new Ask.Source { Kind = "image", Path = file } : new Ask.Source { Kind = "text", Text = text };
                uint pid = 0; var fg = Native.GetForegroundWindow(); if (fg != IntPtr.Zero) Native.GetWindowThreadProcessId(fg, out pid);
                if (pid != (uint)Process.GetCurrentProcess().Id) s.Hwnd = fg;
                Close(); Ask.StartWith(frog, Cursor.Position, s); return;
            }
            if (!dragging) { if (file != null) try { Process.Start("explorer.exe", "/select,\"" + file + "\""); } catch { } Close(); return; }
            dragging = false;
            if (zoom <= 0.4f && frog.EatBubble(Cursor.Position, file, text)) { Close(); return; }
            zoom = 1; W = BW; H = BH; frozen = false; born = Program.NowMs() - Math.Max(0, life - 1500); frog.BubbleAway();
            var p = Place(W, H); Location = p; Redraw();
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { if (thumb != null) thumb.Dispose(); base.OnFormClosed(e); }
        // tests: show it dragged at a fraction of the way to her mouth (no drop)
        public void DemoDrag(Point mouth, double k)
        {
            var start = new Point(Left + W / 2, Top + H / 2);
            var c = new Point((int)(mouth.X + (start.X - mouth.X) * k), (int)(mouth.Y + (start.Y - mouth.Y) * k));
            dragging = true; frozen = true; down = true;
            Follow(c);
        }
        protected override void Draw(Graphics g, long now)
        {
            float a = dragging ? 1 : Fade(now);
            g.SmoothingMode = SmoothingMode.None;
            if (dragging) g.ScaleTransform(W / (float)BW, H / (float)(BH - TAIL));
            var skin = frog.SkinOf();
            PixDraw.Bubble(g, 0, 0, wu, hu, Z, A(skin, a), A(Color.White, a), dragging ? -1 : right ? TXU : wu - TXU, right ? -1 : 1);
            if (thumb != null)
            {
                var cm = new ColorMatrix(); cm.Matrix33 = a;
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                int ox = 4 * Z, oy = 4 * Z;
                using (var ia = new ImageAttributes()) { ia.SetColorMatrix(cm); g.DrawImage(thumb, new Rectangle(ox, oy, thumb.Width, thumb.Height), 0, 0, thumb.Width, thumb.Height, GraphicsUnit.Pixel, ia); }
                using (var b = new SolidBrush(A(skin, a)))
                {
                    g.FillRectangle(b, ox - Z, oy - Z, thumb.Width + 2 * Z, Z); g.FillRectangle(b, ox - Z, oy + thumb.Height, thumb.Width + 2 * Z, Z);
                    g.FillRectangle(b, ox - Z, oy, Z, thumb.Height); g.FillRectangle(b, ox + thumb.Width, oy, Z, thumb.Height);
                }
            }
            else for (int i = 0; i < lines.Length; i++) PixDraw.Text(g, lines[i], 5 * Z, (4 + i * 11) * Z, A(Color.FromArgb(43, 35, 64), a), Z);
            int cx = chip.X * Z, cy = chip.Y * Z;
            using (var bb = new SolidBrush(A(Color.FromArgb(0xD9, 0x77, 0x57), a))) PixDraw.Steps(g, bb, cx, cy, chip.Width, chip.Height, Z);
            using (var bf = new SolidBrush(A(Color.FromArgb(0xFC, 0xED, 0xE6), a))) PixDraw.Steps(g, bf, cx + Z, cy + Z, chip.Width - 2, chip.Height - 2, Z);
            PixDraw.Sprite(g, frog, "btn_claude", cx + 5 * Z, cy + 3 * Z, Z);
            PixDraw.Text(g, ChipText, cx + 17 * Z, cy + 2 * Z, A(Color.FromArgb(0xA9, 0x4F, 0x32), a), Z);
        }
    }

    // the last colours, as big squares above her head (no text); click one to copy it again
    class SwatchForm : NearFrogForm
    {
        List<Color> cols; int hover = -1;
        const int SQ = 24, GAPX = 6, PAD = 4;
        public SwatchForm(FrogForm f, List<Color> c, int ms, bool pass) : base(f)
        {
            cols = c; life = ms; passive = pass;
            W = PAD * 2 + cols.Count * SQ + (cols.Count - 1) * GAPX; H = PAD * 2 + SQ + 4;
        }
        protected override Point Place(int w, int h)
        {
            var fr = frog.BodyRect(); var wa = WorkArea();
            int x = fr.X + fr.Width / 2 - w / 2, y = fr.Top - h - 6 * frog.Scale;
            x = Math.Max(wa.Left + 4, Math.Min(wa.Right - w - 4, x));
            return new Point(x, Math.Max(wa.Top + 4, y));
        }
        int At(Point p) { for (int i = 0; i < cols.Count; i++) if (new Rectangle(PAD + i * (SQ + GAPX), PAD, SQ, SQ).Contains(p)) return i; return -1; }
        protected override void OnMouseMove(MouseEventArgs e) { hover = At(e.Location); Cursor = hover >= 0 ? Cursors.Hand : Cursors.Default; }
        protected override void OnMouseLeave(EventArgs e) { hover = -1; }
        protected override void OnMouseUp(MouseEventArgs e) { int i = At(e.Location); if (i >= 0) { frog.CopyRecent(cols[i]); born = Program.NowMs() - Math.Max(0, life - 900); } }
        protected override void Draw(Graphics g, long now)
        {
            float a = Fade(now);
            for (int i = 0; i < cols.Count; i++)
            {
                float k = Math.Max(0, Math.Min(1, (now - born - i * 50) / 180f));       // pop in one after the other, with a little bounce
                float bounce = k < 1 ? (float)Math.Sin(k * Math.PI) * 4 : 0;
                float sz = SQ * (0.4f + 0.6f * k) * (i == hover ? 1.1f : 1f), cx = PAD + i * (SQ + GAPX) + SQ / 2f, cy = PAD + SQ / 2f - bounce;
                var rc = new RectangleF(cx - sz / 2, cy - sz / 2, sz, sz);
                using (var sh = new SolidBrush(A(Color.FromArgb(70, 0, 0, 0), a * k))) using (var p0 = Theme.Round(new RectangleF(rc.X + 1, rc.Y + 3, rc.Width, rc.Height), 5)) g.FillPath(sh, p0);
                using (var path = Theme.Round(rc, 5))
                {
                    using (var br = new SolidBrush(A(cols[i], a * k))) g.FillPath(br, path);
                    using (var pen = new Pen(A(Color.FromArgb(14, 13, 21), a * k), 2f)) g.DrawPath(pen, path);
                }
            }
        }
    }
}
