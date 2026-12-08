// Right-click menu around the frog (buttons in an arc above her) and the animation workshop (dev tool).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Pistache
{
    class RadialMenu : Form
    {
        class Btn { public string Icon, Label, Badge, Text; public Action Do; public PointF Target; public int Count = -1, Fill = -1; public bool Off, Sub, On, Name, Bare, Two; public ContentLook.Look Look; public bool IsFile; }
        // every tool that can be in the ring: id, icon, name (Settings › Outils › Mon cercle d'outils chooses which and in which order)
        public static readonly string[][] ToolDefs = {
            new[] { "claude", "btn_claude", "Claude" }, new[] { "ask", "tool_ask", "Demander à Claude", "Demander" }, new[] { "shot", "tool_cam", "Capture" }, new[] { "text", "tool_text", "Texte de l'écran", "Texte" },
            new[] { "pick", "tool_pick", "Pipette" }, new[] { "colors", "tool_swatch", "Couleurs" }, new[] { "remind", "tool_sign", "Rappel" },
            new[] { "clip", "tool_clip", "Presse-papiers", "Presse-pap." }, new[] { "folders", "tool_folder", "Dossiers" }, new[] { "files", "tool_files", "Fichiers récents", "Fichiers" },
            new[] { "chars", "tool_chars", "Caractères" }, new[] { "snippets", "tool_snip", "Textes tout prêts", "Textes" }, new[] { "timer", "tool_timer", "Minuteur" },
            new[] { "note", "tool_note", "Pense-bête" }, new[] { "agenda", "tool_agenda", "Mes tâches" }, new[] { "keys", "tool_keys", "Raccourcis" },
            new[] { "case", "tool_case", "Majuscules / minuscules", "Maj / min" }, new[] { "convert", "tool_convert", "Convertir" } };
        public static string[] Def(string id) { foreach (var d in ToolDefs) if (d[0] == id) return d; return ToolDefs[0]; }
        public static string[] RingIds(Settings s)
        {
            var l = new List<string>();
            foreach (var id in (s.RingTools ?? "").Split(',')) { string t = id.Trim(); if (t.Length > 0 && !l.Contains(t)) foreach (var d in ToolDefs) if (d[0] == t) { l.Add(t); break; } }
            if (l.Count == 0) foreach (var d in ToolDefs) l.Add(d[0]);
            else if (!s.AskInRing && !l.Contains("ask"))
            {   // 0.21: "Demander à Claude" joins a ring you already chose, once (after Claude)
                l.Insert(Math.Max(0, l.IndexOf("claude") + 1), "ask");
                s.AskInRing = true; s.RingTools = string.Join(",", l.ToArray()); s.Save();
            }
            return l.ToArray();
        }
        static readonly string[] Chars = { "É", "È", "À", "—", "€", "…", "œ", "°", "→" };
        string HotOf(string id)
        {
            var S0 = frog.S;
            switch (id)
            {
                case "shot": return S0.HotShot; case "text": return S0.HotText; case "pick": return S0.HotPick; case "remind": return S0.HotRemind; case "clip": return S0.HotClip;
                case "folders": return S0.HotFolders; case "files": return S0.HotFiles; case "chars": return S0.HotChars; case "snippets": return S0.HotSnip; case "timer": return S0.HotTimer; case "ask": return S0.HotAsk;
                case "colors": return S0.HotColors == "none" ? null : S0.HotColors;
            }
            return null;
        }
        void AddTool(string id)
        {
            var d = Def(id); var fr = frog; bool around = ring;
            Action a;
            switch (id)
            {
                case "claude": a = delegate { Close(); fr.OpenClaude(); fr.CheerUp(); }; break;
                case "shot": a = delegate { Close(); FrogForm.Later(160, delegate { fr.StartShot(false); }); }; break;
                case "text": a = delegate { Close(); FrogForm.Later(160, delegate { fr.StartShot(true); }); }; break;
                case "pick": a = delegate { Close(); FrogForm.Later(160, delegate { fr.StartPick(); }); }; break;
                case "colors": a = delegate { Close(); fr.ShowSwatches(5000, false); }; break;
                case "remind": a = delegate { Close(); fr.ShowReminder(); }; break;
                case "clip": a = delegate { Close(); FrogForm.Later(80, delegate { ClipForm.Toggle(fr); }); }; break;
                case "folders": a = delegate { if (around) Go("folders"); else { Close(); fr.ShowFolders(Cursor.Position); } }; break;
                case "convert": a = delegate { Close(); var at = Cursor.Position; FrogForm.Later(80, delegate { ConvertForm.Open(fr, at); }); }; break;
                case "files": case "chars": case "snippets": case "timer": case "case":
                    a = delegate { if (around) Go(id); else { Close(); FrogForm.Later(60, delegate { ToggleRing(fr, Cursor.Position, fr.Scale, id); }); } }; break;
                case "note": a = delegate { Close(); NoteForm.Toggle(fr); }; break;
                case "ask": a = delegate { Close(); var at = Cursor.Position; FrogForm.Later(60, delegate { Ask.Start(fr, at); }); }; break;
                case "agenda": a = delegate { Close(); fr.ShowAgenda(); }; break;
                default: a = delegate { Close(); fr.ShowToolSettings(); }; break;
            }
            string hk = HotOf(id);
            Add(d[1], a).Label = d[2] + (hk != null ? "  " + Hotkeys.Show(hk) : id == "colors" ? "  2× " + Hotkeys.Show(frog.S.HotPick) : "");
        }
        static RadialMenu current;
        // right click on her: opens the menu, or closes it when it is already open
        public static void Toggle(FrogForm f, Point head, int scale)
        {
            if (current != null && !current.IsDisposed) { current.Close(); current = null; return; }
            current = new RadialMenu(f, head, scale, "root"); current.Open();
        }
        // left click on her: her work tools
        public static void ToggleWork(FrogForm f, Point head, int scale)
        {
            if (current != null && !current.IsDisposed) { bool was = current.level == "work"; current.Close(); current = null; if (was) return; }
            current = new RadialMenu(f, head, scale, "work"); current.Open();
        }
        // the tools all around the mouse, wherever it is
        public static void ToggleRing(FrogForm f, Point at, int scale) { ToggleRing(f, at, scale, "work"); }
        public static void ToggleRing(FrogForm f, Point at, int scale, string lvl)
        {
            if (current != null && !current.IsDisposed) { bool was = current.ring && current.startLevel == lvl; current.Close(); current = null; if (was) return; }
            current = new RadialMenu(f, at, scale, lvl, true, lvl); current.Open();
        }
        string startLevel;
        bool ring;
        public static void CloseAll() { if (current != null && !current.IsDisposed) current.Close(); current = null; }
        FrogForm frog;
        List<Btn> btns = new List<Btn>();
        int hover = -1, s, lastHover = -2;
        long openAt, born;
        PointF center;                      // frog head (window coordinates): buttons come out from behind her
        float R, r;
        Rectangle panel;                    // needs panel (Tamagotchi)
        bool panelLeft; Rectangle wa;
        Timer timer;
        string level = "root";
        bool dirty = true, settled;
        string centerText;                  // Demander à Claude: what she understood, in the middle of the ring
        bool trance;                        // rings around the mouse: she came to the middle, in her trance (Trance.cs)
        long lastAnim; Point lastCur; float ringR;
        TranceArt.Layer back, front; int gx0, gy0, ncx, ncy;      // sprite-pixel layers, aligned on her pixels (ncx, ncy: her top left)
        public static Point? DevCursor; public static int DevHover = -1;     // smoke tests: a pretend mouse (offset from the middle)

        public RadialMenu(FrogForm f, Point headScreen, int scale, string start) : this(f, headScreen, scale, start, false, start) { }
        public RadialMenu(FrogForm f, Point headScreen, int scale, string start, bool around) : this(f, headScreen, scale, start, around, start) { }
        public RadialMenu(FrogForm f, Point headScreen, int scale, string start, bool around, string first)
        {
            frog = f; s = Math.Max(3, scale); ring = around; startLevel = first;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            R = 48 * s; r = 9 * s;
            int pad = 6 * s, panelW = frog.S.Tamagotchi && start == "root" ? 214 : 0, panelH = 232;     // the panel keeps a readable size whatever her size
            int arcW = (int)(2 * (R + r) + pad * 2), h = (int)Math.Max(R + r * 2.4f + pad * 2, panelH + pad * 2);
            wa = Screen.FromPoint(headScreen).WorkingArea;
            panelLeft = headScreen.X + arcW / 2 + panelW + 10 > wa.Right;
            Size = new Size(arcW + panelW, h);
            int arcX = panelLeft ? panelW : 0;
            center = new PointF(arcX + arcW / 2f, h - r - pad);
            Location = new Point(headScreen.X - (int)center.X, headScreen.Y - (int)center.Y);
            if (ring)
            {   // a full circle centred on the mouse (kept inside the screen)
                arcW += 120;      // room for the folder names under their buttons
                Size = new Size(arcW, arcW); center = new PointF(arcW / 2f, arcW / 2f);
                Location = new Point(Math.Max(wa.Left, Math.Min(wa.Right - arcW, headScreen.X - arcW / 2)), Math.Max(wa.Top, Math.Min(wa.Bottom - arcW, headScreen.Y - arcW / 2)));
            }
            panel = panelW > 0 ? new Rectangle(panelLeft ? 2 : arcW - 2, h - panelH - pad, panelW - 2, panelH) : Rectangle.Empty;
            trance = ring && frog.CanTrance();
            if (trance)
            {
                int fx0 = (int)Math.Round(center.X) - 20 * s, fy0 = (int)Math.Round(center.Y) - 20 * s;
                ncx = fx0 / s + 1; ncy = fy0 / s + 1; gx0 = fx0 - ncx * s; gy0 = fy0 - ncy * s;
                back = new TranceArt.Layer((Width - gx0) / s + 1, (Height - gy0) / s + 1); front = new TranceArt.Layer(back.W, back.H);
                frog.TranceGo();
            }
            Build(start);
            born = Program.NowMs();
            timer = new Timer(); timer.Interval = 15; timer.Tick += delegate { Step(); }; timer.Start();
        }

        Btn Add(string icon, Action a) { var b = new Btn(); b.Icon = icon; b.Do = a; btns.Add(b); return b; }
        void Go(string lvl) { Build(lvl); }
        void Build(string lvl)
        {
            level = lvl; btns.Clear(); centerText = null;
            var p = frog.PetData; bool tama = frog.S.Tamagotchi;
            switch (lvl)
            {
                case "root":
                    if (tama) { Add("m_eat", delegate { Go("eat"); }).Sub = true; Add("m_play", delegate { Go("play"); }).Sub = true; Add("m_care", delegate { Go("care"); }).Sub = true; }
                    else Add("btn_sleep", delegate { frog.ToggleSleep(); Close(); });
                    Add("m_dress", delegate { Close(); frog.ShowWardrobe(); });        // the dressing room: wear, try on, buy
                    if (!tama) Add("tool_agenda", delegate { Close(); frog.ShowAgenda(); });
                    Add("m_gear", delegate { Close(); frog.ShowSettings(); });
                    break;
                case "eat":
                    Add("m_back", delegate { Go("root"); });
                    string[] icons = { "btn_food", "m_hop", "m_drag", "m_gold" };
                    for (int i = 0; i < 4; i++)
                    {
                        int fi = i; var b = Add(icons[i], delegate { Close(); frog.FeedFromMenu(fi); });
                        if (i > 0) { b.Count = p.Count(Pet.FoodKeys[i]); b.Off = b.Count <= 0; }
                    }
                    Add("m_shop", delegate { Close(); frog.ShowShop(0); });            // more food: the shop
                    break;
                case "play":
                    Add("m_back", delegate { Go("root"); });
                    Add("ball", delegate { Close(); frog.PlayBall(); });
                    if (frog.HasFrisbee) Add("frisbee0", delegate { Close(); frog.PlayFrisbee(); });
                    if (frog.HasBubbles) Add("wand", delegate { Close(); frog.StartBubbles(); });
                    Add("m_tramp", delegate { frog.ToggleTrampoline(); Go("play"); }).On = frog.TrampolineOn;
                    Add("m_hoop", delegate { frog.ToggleHoop(); Go("play"); }).On = frog.HoopOn;
                    Add("m_tub", delegate { frog.ToggleTub(); Go("play"); }).On = frog.TubOn;
                    Add("m_shop", delegate { Close(); frog.ShowShop(1); });            // more toys: the shop
                    break;
                case "care":
                    Add("m_back", delegate { Go("root"); });
                    Add("douche", delegate { Close(); frog.StartShower(); });
                    if (frog.HasJet) Add("jet", delegate { Close(); frog.StartJet(); });
                    Add("pouf_plain", delegate { Close(); frog.ToggleBed(); }).On = frog.BedOut;
                    var med = Add("m_pill", delegate { Close(); frog.GiveMedicine(); }); med.Count = p.Count("medicament"); med.Off = !p.Sick && med.Count <= 0;
                    Add("btn_book", delegate { Close(); frog.ShowCarnet(); });
                    Add("m_shop", delegate { Close(); frog.ShowShop(2); });            // care things: the shop
                    break;
                case "work":
                case "work2":
                    {   // a tool runs a moment after the menu is gone (so it is not in the frozen picture)
                        if (lvl == "work2") Add("m_back", delegate { Go("work"); });
                        var ids = RingIds(frog.S);
                        if (ring) { foreach (var id in ids) AddTool(id); break; }
                        if (lvl == "work") { for (int i = 0; i < Math.Min(ids.Length, ids.Length > 7 ? 6 : 7); i++) AddTool(ids[i]); if (ids.Length > 7) Add("tool_more", delegate { Go("work2"); }).Label = "Plus d'outils"; }
                        else for (int i = 6; i < ids.Length; i++) AddTool(ids[i]);
                        break;
                    }
                case "folders":
                    {   // the 3 last folders opened (clock), then the ones opened most (star)
                        if (startLevel != "folders") Add("m_back", delegate { Go("work"); });
                        {   // her captures, always there
                            var fr = frog; var sb = Add("tool_shots", delegate { Close(); try { System.IO.Directory.CreateDirectory(fr.ShotDir()); System.Diagnostics.Process.Start("explorer.exe", "\"" + fr.ShotDir() + "\""); } catch { } });
                            sb.Label = "Captures"; sb.Name = true; sb.Bare = true;
                        }
                        foreach (var kv in Folders.Top())
                        {
                            string path = kv.Key.Path; var b = Add("tool_folder", delegate { Close(); Folders.Opened(path); });
                            b.Label = System.IO.Path.GetFileName(path); if (string.IsNullOrEmpty(b.Label)) b.Label = path;
                            b.Badge = kv.Value ? "tool_recent" : "tool_star"; b.Name = true; b.Bare = true; b.Look = ContentLook.Folder(path, Redraw);
                        }
                        break;
                    }
                case "files":
                    {   // the last downloads (green arrow) and the last files opened (clock): a click shows it in its folder
                        if (startLevel != "files") Add("m_back", delegate { Go("work"); });
                        var l = RecentFiles.Top();
                        foreach (var it in l)
                        {
                            string path = it.Path; var b = Add(RecentFiles.Icon(path), delegate { Close(); RecentFiles.Reveal(path); });
                            b.Label = System.IO.Path.GetFileName(path); b.Name = true; b.Badge = it.Download ? "tool_dl" : "tool_recent"; b.Bare = true; b.IsFile = true; b.Look = ContentLook.File(path, Redraw);
                        }
                        if (l.Count == 0) { var b = Add("tool_file", delegate { Close(); }); b.Off = true; b.Label = "Rien de récent"; b.Name = true; }
                        Folders.ScanAsync();
                        break;
                    }
                case "case":
                    {   // the selected text, changed and pasted back in place
                        if (startLevel != "case") Add("m_back", delegate { Go("work"); });
                        var fr = frog; string[] tx = { "AB", "ab", "Ab", "A." }, lb = { "MAJUSCULES", "minuscules", "Chaque Mot", "Phrase." };
                        for (int i = 0; i < 4; i++) { int m = i; var b = Add(null, delegate { Close(); TextTools.ChangeCase(fr, m); }); b.Text = tx[i]; b.Label = lb[i]; b.Name = true; }
                        break;
                    }
                case "chars":
                    {   // a click types it where you are writing
                        if (startLevel != "chars") Add("m_back", delegate { Go("work"); });
                        foreach (var c0 in Chars) { string c = c0; var b = Add(null, delegate { Close(); Typer.Paste(c); }); b.Text = c; }
                        break;
                    }
                case "snippets":
                    {
                        if (startLevel != "snippets") Add("m_back", delegate { Go("work"); });
                        var fr = frog;
                        foreach (var sn0 in Snippets.Items)
                        {
                            var sn = sn0; var b = Add(sn.Icon, delegate { Close(); Typer.Paste(sn.Text); });
                            b.Label = sn.Title.Length > 0 ? sn.Title : "(sans titre)"; b.Name = true; b.Fill = sn.Color;
                        }
                        var m = Add("tool_more", delegate { Close(); SnippetsForm.Open(fr); }); m.Label = Snippets.Items.Count == 0 ? "Créer un texte" : "Modifier"; m.Name = true;
                        break;
                    }
                case "timer":
                    {
                        if (startLevel != "timer") Add("m_back", delegate { Go("work"); });
                        var fr = frog;
                        foreach (int mn0 in new[] { 5, 10, 15, 25, 45 }) { int mn = mn0; var b = Add(null, delegate { Close(); TimerForm.Start(fr, mn); }); b.Text = mn.ToString(); b.Label = mn + " min"; b.Name = true; }
                        if (TimerForm.Running) { var x = Add("tool_x", delegate { Close(); TimerForm.Stop(); }); x.Label = "Arrêter"; x.Name = true; }
                        break;
                    }
                case "ask":
                    {   // your requests to Claude; in the middle, what it is about
                        var fr = frog; var src = Ask.Pending;
                        foreach (var q0 in Ask.Items) { var q = q0; var b = Add(q.Icon, delegate { Close(); Ask.Choose(fr, q); }); b.Label = q.Name.Length > 0 ? q.Name : "(sans nom)"; b.Name = true; b.Two = true; }
                        var m = Add("tool_more", delegate { Close(); AsksForm.Open(fr); }); m.Label = "Mes demandes"; m.Name = true; m.Two = true;
                        centerText = src != null ? src.Label : "Rien : une zone";
                        break;
                    }
                case "dress":
                    Add("m_back", delegate { Go("root"); });
                    Add("m_dress", delegate { Close(); frog.ShowWardrobe(); });
                    break;
            }
            int n = btns.Count;
            if (ring)
            {
                bool names = false; foreach (var b0 in btns) if (b0.Name) names = true;      // the names (up to ~120 px wide) must not touch each other
                float rr = (float)Math.Max(34 * s, (names ? 124 : 2.3 * r + 3 * s) / (2 * Math.Sin(Math.PI / Math.Max(2, n))));
                if (lvl == "ask") rr = Math.Max(rr, 150);              // room for what she understood, in the middle
                if (trance) rr = Math.Max(rr, 44 * s);                 // room for her, and for the name under her
                rr = Math.Min(rr, names ? center.X - r - 2 * s - 28 : center.X - r * 1.25f);
                ringR = rr;
                for (int i = 0; i < n; i++) { double a = -Math.PI / 2 + 2 * Math.PI * i / n; btns[i].Target = new PointF(center.X + (float)(Math.Cos(a) * rr), center.Y + (float)(Math.Sin(a) * rr)); }
                openAt = Program.NowMs(); hover = -1; dirty = true; settled = false; return;
            }
            double span = n <= 3 ? Math.PI * 0.55 : Math.PI * 0.82, stepA = n > 1 ? span / (n - 1) : 0;
            // radius so that two neighbours (even when hovered) keep a little gap
            float rad = n > 1 ? (float)Math.Min(R, Math.Max(36 * s, (2.3 * r + 3 * s) / (2 * Math.Sin(stepA / 2)))) : 36 * s;
            for (int i = 0; i < n; i++)
            {
                double a = n == 1 ? Math.PI * 1.5 : Math.PI * 1.5 - span / 2 + stepA * i;
                btns[i].Target = new PointF(center.X + (float)(Math.Cos(a) * rad), center.Y + (float)(Math.Sin(a) * rad));
            }
            // near a screen edge: slide the arc so every button stays on the screen
            if (n > 0)
            {
                float minX = float.MaxValue, maxX = float.MinValue;
                foreach (var b in btns) { minX = Math.Min(minX, b.Target.X - r * 1.2f); maxX = Math.Max(maxX, b.Target.X + r * 1.2f); }
                float left = wa.Left - Left + 4, right = wa.Right - Left - 4, dx = 0;
                if (maxX > right) dx = right - maxX;
                if (minX + dx < left) dx = left - minX;
                if (dx != 0) foreach (var b in btns) b.Target = new PointF(b.Target.X + dx, b.Target.Y);
            }
            openAt = Program.NowMs(); hover = -1; dirty = true; settled = false;
        }

        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_TOPMOST | Native.WS_EX_NOACTIVATE; return cp; }
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        public void Open()
        {
            Step(); Show();
            if (ring) Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);          // above everything
            else Native.SetWindowPos(Handle, frog.Handle, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);   // just behind the frog
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { timer.Stop(); timer.Dispose(); if (current == this) current = null; if (trance)
            {   // a puff where she was in the middle (if she had arrived), and she pops back home
                if (Program.NowMs() - born >= 220) PuffForm.Pop(new Point(Left + gx0 + (ncx + 20) * s, Top + gy0 + (ncy + 24) * s), s);
                frog.TranceBack(); DevCursor = null; DevHover = -1;
            } base.OnFormClosed(e); }

        PointF Pos(int i, long now)
        {
            float k = (float)Math.Max(0, Math.Min(1, (now - openAt) / 200.0 - i * 0.05));
            k = 1 - (1 - k) * (1 - k) * (1 - k);
            return new PointF(center.X + (btns[i].Target.X - center.X) * k, center.Y + (btns[i].Target.Y - center.Y) * k);
        }
        int At(Point p)
        {
            long now = Program.NowMs();
            for (int i = 0; i < btns.Count; i++) { var q = Pos(i, now); if (Math.Pow(p.X - q.X, 2) + Math.Pow(p.Y - q.Y, 2) <= r * r * 1.2) return i; }
            return -1;
        }
        protected override void OnMouseMove(MouseEventArgs e) { int h = At(e.Location); if (h != hover) { hover = h; dirty = true; } Cursor = hover >= 0 && !btns[hover].Off ? Cursors.Hand : Cursors.Default; /* pointing finger only on what can be clicked */ }
        protected override void OnMouseLeave(EventArgs e) { hover = -1; dirty = true; }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            int i = At(e.Location);
            if (i < 0 || btns[i].Off) return;
            btns[i].Do();
        }

        void Step()
        {
            long now = Program.NowMs();
            // close when clicking anywhere else, pressing Escape, or when she is grabbed
            if (now - born > 250)
            {
                bool press = (Native.GetAsyncKeyState(0x01) & 0x8000) != 0 || (Native.GetAsyncKeyState(0x02) & 0x8000) != 0;
                if (press && !Bounds.Contains(Cursor.Position)) { Close(); return; }
                if (press && ring && At(PointToClient(Cursor.Position)) < 0) { Close(); return; }   // the ring: anywhere but a button
                if ((Native.GetAsyncKeyState(0x1B) & 0x8000) != 0) { Close(); return; }
            }
            if (now - openAt < 450) dirty = true;
            else if (!settled) { settled = true; dirty = true; }        // always one last frame, fully open (even if a tick was late)
            if (level == "root" && now % 1000 < 20) dirty = true;      // keep the needs panel fresh
            if (trance)
            {   // she floats, the rays turn, her tongue follows the mouse
                if (DevHover >= 0 && DevHover < btns.Count) hover = DevHover;
                Point cp = Cursor.Position;
                if (now - lastAnim >= 66 || (cp != lastCur && now - lastAnim >= 30)) { dirty = true; lastAnim = now; lastCur = cp; }
            }
            if (!dirty && hover == lastHover) return;
            dirty = false; lastHover = hover;
            using (var bmp = new Bitmap(Width, Height, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                if (!panel.IsEmpty) DrawPanel(g, now);
                if (trance) DrawTrance(g, now, false);
                for (int i = 0; i < btns.Count; i++)
                {
                    var p = Pos(i, now);
                    float k = (float)Math.Max(0, Math.Min(1, (now - openAt) / 200.0 - i * 0.05));
                    float rr = r * (0.45f + 0.55f * k) * (i == hover && !btns[i].Off ? 1.12f : 1f);
                    if (btns[i].Bare) { DrawBare(g, btns[i], p, k, i == hover); continue; }
                    using (var b = new SolidBrush(Color.FromArgb(50, 0, 0, 0))) g.FillEllipse(b, p.X - rr + s * 0.5f, p.Y - rr + s, rr * 2, rr * 2);
                    Color fill = btns[i].Off ? Color.FromArgb(235, 232, 220) : (btns[i].On ? Color.FromArgb(206, 236, 176) : (i == hover ? Theme.GreenLight : btns[i].Fill >= 0 ? Color.FromArgb(255, (btns[i].Fill >> 16) & 255, (btns[i].Fill >> 8) & 255, btns[i].Fill & 255) : Color.White));
                    using (var b = new SolidBrush(fill)) g.FillEllipse(b, p.X - rr, p.Y - rr, rr * 2, rr * 2);
                    using (var pen = new Pen(btns[i].On ? Theme.Green : Color.FromArgb(120, 150, 150, 140), btns[i].On ? Math.Max(2f, s * 0.7f) : 1.2f)) g.DrawEllipse(pen, p.X - rr, p.Y - rr, rr * 2, rr * 2);
                    Rectangle ir;
                    if (btns[i].Text != null && k > 0.3f)
                    {   // a character or a number, in her pixel font
                        int z = Math.Max(2, (int)(s * k)); string tx = btns[i].Text;
                        float tw = PixDraw.TextW(tx) * z, th = 7 * z;
                        var sm = g.SmoothingMode; g.SmoothingMode = SmoothingMode.None;
                        PixDraw.Text(g, tx, (int)(p.X - tw / 2), (int)(p.Y - th / 2), Color.FromArgb(47, 107, 58), z);
                        g.SmoothingMode = sm;
                    }
                    else if (btns[i].Icon != null && frog.Spr.Overlays.TryGetValue(btns[i].Icon, out ir))
                    {
                        g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                        float zoom = Math.Min(1.15f, 12f / Math.Max(ir.Width, ir.Height)) * s * k;
                        float iw = ir.Width * zoom, ih = ir.Height * zoom;
                        var ia = new ImageAttributes();
                        if (btns[i].Off) { var cm = new ColorMatrix(); cm.Matrix33 = 0.35f; ia.SetColorMatrix(cm); }
                        g.DrawImage(frog.Spr.Over, Rectangle.Round(new RectangleF(p.X - iw / 2, p.Y - ih / 2, iw, ih)), ir.X, ir.Y, ir.Width, ir.Height, GraphicsUnit.Pixel, ia);
                        ia.Dispose();
                        g.PixelOffsetMode = PixelOffsetMode.Default;
                    }
                    Rectangle bdr;
                    if (btns[i].Badge != null && k > 0.9f && frog.Spr.Overlays.TryGetValue(btns[i].Badge, out bdr))
                    {   // recent / most used
                        g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                        float bz = Math.Max(2, s * 0.8f);
                        g.DrawImage(frog.Spr.Over, Rectangle.Round(new RectangleF(p.X + rr * 0.3f, p.Y - rr * 0.98f, bdr.Width * bz, bdr.Height * bz)), bdr.X, bdr.Y, bdr.Width, bdr.Height, GraphicsUnit.Pixel);
                        g.PixelOffsetMode = PixelOffsetMode.Default;
                    }
                    if (btns[i].Count >= 0 && k > 0.9f)
                    {   // how many of this item she has
                        float cr = 3.6f * s; float cx = p.X + rr * 0.68f, cy = p.Y + rr * 0.68f;
                        using (var b = new SolidBrush(btns[i].Count > 0 ? Theme.GreenDark : Color.FromArgb(170, 165, 150))) g.FillEllipse(b, cx - cr, cy - cr, cr * 2, cr * 2);
                        using (var f = new Font("Segoe UI", Math.Max(7f, 3.2f * s), FontStyle.Bold, GraphicsUnit.Pixel))
                        using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                        { g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.DrawString(btns[i].Count > 99 ? "99" : btns[i].Count.ToString(), f, Brushes.White, new RectangleF(cx - cr, cy - cr, cr * 2, cr * 2), sf); }
                    }
                }
                if (trance) DrawTrance(g, now, true);
                if (now - openAt > 200)
                    for (int i = 0; i < btns.Count; i++) if (btns[i].Name && btns[i].Label != null) DrawName(g, Pos(i, now), btns[i].Label, btns[i].Two);
                if (centerText != null) DrawCenter(g, centerText, now);
                else if (hover >= 0 && btns[hover].Label != null && now - openAt > 150) DrawLabel(g, btns[hover].Label);
                Native.Present(this, bmp, Left, Top);
            }
        }
        // asked from another thread when a folder's look is ready
        void Redraw() { try { if (IsHandleCreated && !IsDisposed) BeginInvoke((Action)delegate { dirty = true; }); } catch { } }
        // folders and files: no white disc, just the icon (bigger), in the colour of what it holds; the name sits under it
        void DrawBare(Graphics g, Btn b, PointF p, float k, bool hot)
        {
            float z = Math.Max(1, s * 0.9f * k) * (hot ? 1.15f : 1f);
            g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            if (hot) using (var hb = new SolidBrush(Color.FromArgb(70, 255, 255, 255))) g.FillEllipse(hb, p.X - r * 1.1f, p.Y - r * 1.1f, r * 2.2f, r * 2.2f);
            var lk = b.Look; Rectangle ir;
            if (b.IsFile && lk != null && lk.Thumb != null)
            {   // a picture: its thumbnail in a white frame
                float w = (lk.Thumb.Width + 2) * z * 1.15f, h = (lk.Thumb.Height + 2) * z * 1.15f, x = p.X - w / 2, y = p.Y - h / 2;
                using (var ob = new SolidBrush(Color.FromArgb(14, 13, 21))) g.FillRectangle(ob, x - z, y - z, w + 2 * z, h + 2 * z);
                using (var wb = new SolidBrush(Color.White)) g.FillRectangle(wb, x, y, w, h);
                g.DrawImage(lk.Thumb, new RectangleF(x + z * 1.15f, y + z * 1.15f, lk.Thumb.Width * z * 1.15f, lk.Thumb.Height * z * 1.15f));
            }
            else if (b.Icon != null && frog.Spr.Overlays.TryGetValue(b.Icon, out ir))
            {
                float w = ir.Width * z * 1.5f, h = ir.Height * z * 1.5f;
                var ia = new ImageAttributes();
                if (lk != null)
                {   // recolour: the folder's yellow, or the file's lines
                    int c = lk.Color; Color main = Color.FromArgb((c >> 16) & 255, (c >> 8) & 255, c & 255), dark = PixDraw.Dark(main, 72);
                    var maps = b.IsFile ? new[] { new ColorMap { OldColor = Color.FromArgb(0x8A, 0x87, 0x98), NewColor = main }, new ColorMap { OldColor = Color.FromArgb(0xC9, 0xC4, 0xD6), NewColor = PixDraw.Light(main, 55) } }
                                        : new[] { new ColorMap { OldColor = Color.FromArgb(0xF7, 0xC9, 0x48), NewColor = main }, new ColorMap { OldColor = Color.FromArgb(0xD9, 0xA4, 0x3A), NewColor = dark } };
                    ia.SetRemapTable(maps);
                }
                float y0 = p.Y - h / 2;
                if (!b.IsFile && lk != null && lk.Thumb != null)
                {   // a folder of photos: the first one sticks out of it
                    float tw = (lk.Thumb.Width + 2) * z, th = (lk.Thumb.Height + 2) * z, tx = p.X - tw / 2, ty = y0 - th * 0.55f;
                    using (var ob = new SolidBrush(Color.FromArgb(14, 13, 21))) g.FillRectangle(ob, tx - z, ty - z, tw + 2 * z, th + 2 * z);
                    using (var wb = new SolidBrush(Color.White)) g.FillRectangle(wb, tx, ty, tw, th);
                    g.DrawImage(lk.Thumb, new RectangleF(tx + z, ty + z, lk.Thumb.Width * z, lk.Thumb.Height * z));
                }
                g.DrawImage(frog.Spr.Over, Rectangle.Round(new RectangleF(p.X - w / 2, y0, w, h)), ir.X, ir.Y, ir.Width, ir.Height, GraphicsUnit.Pixel, ia);
                ia.Dispose();
            }
            Rectangle bdr;
            if (b.Badge != null && k > 0.9f && frog.Spr.Overlays.TryGetValue(b.Badge, out bdr))
            {
                float bz = Math.Max(2, s * 0.8f);
                g.DrawImage(frog.Spr.Over, Rectangle.Round(new RectangleF(p.X + r * 0.55f, p.Y - r * 1.05f, bdr.Width * bz, bdr.Height * bz)), bdr.X, bdr.Y, bdr.Width, bdr.Height, GraphicsUnit.Pixel);
            }
            g.PixelOffsetMode = PixelOffsetMode.Default;
        }
        // a folder's name, always shown under it: 3 words at most, cut if still too long (pixel font)
        void DrawName(Graphics g, PointF p, string name, bool two)
        {
            var words = name.Split(new[] { ' ', '_', '-', '.' }, StringSplitOptions.RemoveEmptyEntries);
            string t = words.Length > 3 ? string.Join(" ", words, 0, 3) + "..." : name;
            int z = 2, maxU = 52;
            if (two && PixDraw.TextW(name) > 74)
            {   // a request's name: on two lines
                var w2 = PixDraw.Wrap(name, 74);
                string l1 = PixDraw.Fit(w2[0], 74), l2 = PixDraw.Fit(string.Join(" ", w2.GetRange(1, w2.Count - 1).ToArray()), 74);
                int wu2 = Math.Max(PixDraw.TextW(l1), PixDraw.TextW(l2)) + 6, ww = wu2 * z, hh = 22 * z;
                float x2 = Math.Max(2, Math.Min(Width - ww - 2, p.X - ww / 2f)), y2 = Math.Min(Height - hh - 2, p.Y + r + 2 * s);
                var old2 = g.SmoothingMode; g.SmoothingMode = SmoothingMode.None;
                using (var b = new SolidBrush(Color.FromArgb(14, 13, 21))) PixDraw.Steps(g, b, (int)x2, (int)y2, wu2, 22, z);
                using (var b = new SolidBrush(Color.FromArgb(255, 253, 244))) PixDraw.Steps(g, b, (int)x2 + z, (int)y2 + z, wu2 - 2, 20, z);
                PixDraw.Text(g, l1, (int)x2 + (ww - PixDraw.TextW(l1) * z) / 2, (int)y2 + 2 * z, Color.FromArgb(43, 35, 64), z);
                PixDraw.Text(g, l2, (int)x2 + (ww - PixDraw.TextW(l2) * z) / 2, (int)y2 + 11 * z, Color.FromArgb(43, 35, 64), z);
                g.SmoothingMode = old2;
                return;
            }
            if (two) t = PixDraw.Fit(name, 74); else t = PixDraw.Fit(t, maxU);
            int wu = PixDraw.TextW(t) + 6, w = wu * z, h = 12 * z;
            float x = p.X - w / 2f, y = p.Y + r + 2 * s;
            x = Math.Max(2, Math.Min(Width - w - 2, x)); y = Math.Min(Height - h - 2, y);
            var old = g.SmoothingMode; g.SmoothingMode = SmoothingMode.None;
            using (var b = new SolidBrush(Color.FromArgb(240, 255, 253, 244))) g.FillRectangle(b, x + z, y, w - 2 * z, h);
            using (var b = new SolidBrush(Color.FromArgb(240, 255, 253, 244))) g.FillRectangle(b, x, y + z, w, h - 2 * z);
            using (var b = new SolidBrush(Color.FromArgb(14, 13, 21)))
            {
                g.FillRectangle(b, x + z, y, w - 2 * z, z); g.FillRectangle(b, x + z, y + h - z, w - 2 * z, z);
                g.FillRectangle(b, x, y + z, z, h - 2 * z); g.FillRectangle(b, x + w - z, y + z, z, h - 2 * z);
            }
            PixDraw.Text(g, t, (int)x + 3 * z, (int)y + 2 * z, Color.FromArgb(43, 35, 64), z);
            g.SmoothingMode = old;
        }
        // Demander à Claude: Claude's mark in the middle, and what she understood under it (a text, a link, a file, nothing: a zone)
        void DrawCenter(Graphics g, string text, long now)
        {
            float k = (float)Math.Max(0, Math.Min(1, (now - openAt) / 180.0)); if (k <= 0) return;
            var old = g.SmoothingMode; g.SmoothingMode = SmoothingMode.AntiAlias;
            float cr = r * 0.95f * k;
            if (!trance)
            {
                using (var b = new SolidBrush(Color.FromArgb(60, 0, 0, 0))) g.FillEllipse(b, center.X - cr + s * 0.5f, center.Y - cr + s, cr * 2, cr * 2);
                using (var b = new SolidBrush(Color.FromArgb(252, 237, 230))) g.FillEllipse(b, center.X - cr, center.Y - cr, cr * 2, cr * 2);
                using (var pen = new Pen(Color.FromArgb(217, 119, 87), Math.Max(2f, s * 0.6f))) g.DrawEllipse(pen, center.X - cr, center.Y - cr, cr * 2, cr * 2);
            }
            g.SmoothingMode = SmoothingMode.None;
            int iz = Math.Max(2, s - 1); var isz = PixDraw.SpriteSize(frog, "btn_claude");
            if (k > 0.6f && !trance) PixDraw.Sprite(g, frog, "btn_claude", (int)(center.X - isz.Width * iz / 2f), (int)(center.Y - isz.Height * iz / 2f), iz);
            if (k >= 1)
            {
                int z = 2; string t = PixDraw.Fit(text, 84); int wu = PixDraw.TextW(t) + 10, w = wu * z, h = 13 * z;
                int x = (int)(center.X - w / 2f), y = trance ? (int)Math.Min(Height - h - 2, center.Y + 22 * s) : (int)(center.Y + r + 3 * s);
                using (var b = new SolidBrush(Color.FromArgb(78, 154, 60))) PixDraw.Steps(g, b, x, y, wu, 13, z);
                using (var b = new SolidBrush(Color.FromArgb(233, 245, 220))) PixDraw.Steps(g, b, x + z, y + z, wu - 2, 11, z);
                PixDraw.Text(g, t, x + 5 * z, y + 2 * z, Color.FromArgb(47, 107, 58), z);
            }
            g.SmoothingMode = old;
        }
        // the trance (Trance.cs): golden rays, little stars and her shadow behind her, then her; over the tools: her tongue, and the flash
        // of her arrival. Everything in sprite pixels, s times bigger, on her own pixel grid.
        void DrawTrance(Graphics g, long now, bool top)
        {
            long el = now - born; int t = (int)(el / 133);
            int dy = (int)Math.Round(1.2 * Math.Sin(2 * Math.PI * (t % 24) / 24.0));     // she floats up and down, very softly
            int bcx = ncx + 20, bcy = ncy + 18;                                           // the middle of her: the rays turn around it
            bool here = el >= 220;                                                        // she appears under the flash
            var L = top ? front : back; L.Clear();
            if (!top)
            {
                if (el >= 200) { double k = Math.Min(1, (el - 200) / 220.0); k = 1 - (1 - k) * (1 - k); TranceArt.Background(L, bcx, bcy, el, Math.Max(6, (int)Math.Round(40 * k))); }
                if (el >= 320) TranceArt.Twinkles(L, bcx, bcy, t);
                if (here) TranceArt.Shadow(L, ncx + 20, ncy + 41, 12 + dy, 2);
            }
            else
            {
                if (here && el >= 380)
                {   // her tongue: stuck on the tool under the mouse, else on the mouse itself
                    double mx = ncx + 20, my = ncy + 25 + dy, tx = 0, ty = 0; bool show = false;
                    if (hover >= 0 && !btns[hover].Off)
                    {
                        var p = Pos(hover, now); double bx = (p.X - gx0) / (double)s, by = (p.Y - gy0) / (double)s;
                        double d = Math.Sqrt((bx - mx) * (bx - mx) + (by - my) * (by - my)), rad = r * 1.12 / s;
                        if (d > rad + 6) { double k = (d - rad) / d; tx = mx + (bx - mx) * k; ty = my + (by - my) * k; show = true; }
                    }
                    else
                    {
                        Point c = DevCursor.HasValue ? new Point((int)center.X + DevCursor.Value.X, (int)center.Y + DevCursor.Value.Y) : PointToClient(Cursor.Position);
                        double cx2 = (c.X - gx0) / (double)s, cy2 = (c.Y - gy0) / (double)s, d = Math.Sqrt((cx2 - mx) * (cx2 - mx) + (cy2 - my) * (cy2 - my)), max = (ringR + r) / s;
                        if (d > 18) { double k = Math.Min(1, max / d); tx = mx + (cx2 - mx) * k; ty = my + (cy2 - my) * k; show = true; }
                    }
                    if (show) TranceArt.Tongue(L, mx, my, tx, ty);
                }
                if (el >= 50 && el < 160) TranceArt.Star(L, bcx, bcy, (int)Math.Min(3, 1 + (el - 50) / 35), 0xFFE27A, 0xFFFFFF);
                if (el >= 140 && el < 330)
                {   // the flash: a white light, a big white star, a ring of light going out
                    double f = (el - 140) / 190.0;
                    if (f < 0.6) TranceArt.Glow(L, bcx, bcy, 16, 0xFFFBE6, 0.5);
                    if (f < 0.75) TranceArt.Star(L, bcx, bcy, Math.Max(2, (int)Math.Round(9 * (1 - f))), 0xFFFFFF, 0xFFFFFF);
                    TranceArt.RingLine(L, bcx, bcy, 10 + 22 * f, 0xFFFFFF, true);
                }
            }
            var im = g.InterpolationMode; var po = g.PixelOffsetMode;
            g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            using (var bmp = L.ToBitmap()) g.DrawImage(bmp, new Rectangle(gx0, gy0, L.W * s, L.H * s));
            if (!top && here) frog.DrawTranceSelf(g, gx0 + ncx * s, gy0 + (ncy + dy) * s, s, (int)(el / 267));
            g.InterpolationMode = im; g.PixelOffsetMode = po;
        }
        // the name of the hovered tool, between her head and the arc
        void DrawLabel(Graphics g, string text)
        {
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (var f = new Font("Segoe UI", 13f, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                var sz = g.MeasureString(text, f);
                float w = sz.Width + 16, h = 24, x = center.X - w / 2, y = ring ? (trance ? Math.Min(Height - h - 2, center.Y + 22 * s) : center.Y - h / 2) : center.Y - R * 0.5f - h / 2;
                x = Math.Max(2, Math.Min(Width - w - 2, x));
                using (var path = Theme.Round(new RectangleF(x, y, w, h), 10))
                {
                    using (var b = new SolidBrush(Color.FromArgb(245, 255, 253, 244))) g.FillPath(b, path);
                    using (var pen = new Pen(Theme.Green, 2f)) g.DrawPath(pen, path);
                }
                using (var b = new SolidBrush(Theme.GreenDark)) g.DrawString(text, f, b, x + 8, y + 3);
            }
        }

        void DrawPanel(Graphics g, long now)
        {
            var p = frog.PetData;
            float k = (float)Math.Max(0, Math.Min(1, (now - born) / 220.0));
            var rc = new RectangleF(panel.X + (panelLeft ? (1 - k) * 20 : -(1 - k) * 20) + 4, panel.Y, panel.Width - 8, panel.Height);
            using (var path = Theme.Round(rc, 14))
            {
                using (var b = new SolidBrush(Color.FromArgb((int)(245 * k), Theme.Card))) g.FillPath(b, path);
                using (var pen = new Pen(Color.FromArgb((int)(255 * k), Theme.Green), 2f)) g.DrawPath(pen, path);
            }
            if (k < 0.6f) return;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (var fName = new Font("Segoe UI", 16f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var fSub = new Font("Segoe UI", 12f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var fLab = new Font("Segoe UI", 13f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var fPct = new Font("Segoe UI", 11.5f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var ink = new SolidBrush(Theme.Ink)) using (var mut = new SolidBrush(Theme.Muted))
            using (var right = new StringFormat { Alignment = StringAlignment.Far })
            {
                float x = rc.X + 12, y = rc.Y + 9;
                g.DrawString(p.Name, fName, ink, x, y);
                g.DrawString(p.StageName + (p.Sick ? " · malade" : ""), fSub, mut, x + 1, y + 21);
                // what each gauge means, in words: happiness, belly, cleanliness, energy
                var rows = new List<object[]> {
                    new object[] { "g_joy", "Bonheur", p.Joy, Color.FromArgb(232, 112, 122) }, new object[] { "m_eat", "Ventre", p.Food, Color.FromArgb(142, 209, 90) },
                    new object[] { "g_soap", "Propreté", p.Clean, Color.FromArgb(110, 193, 240) }, new object[] { "bolt", "Énergie", p.Energy, Color.FromArgb(240, 196, 60) } };
                float ry = y + 46;
                foreach (var row in rows)
                {
                    double v = (double)row[2];
                    DrawIcon(g, (string)row[0], x, ry + 2, 22);
                    g.DrawString((string)row[1], fLab, ink, x + 30, ry - 1);
                    g.DrawString((int)Math.Round(v) + " %", fPct, v < 25 ? new SolidBrush(Color.FromArgb(200, 70, 60)) : mut, new RectangleF(x + 30, ry, rc.Right - 12 - (x + 30), 16), right);
                    var bar = new RectangleF(x + 30, ry + 17, rc.Right - 12 - (x + 30), 9);
                    using (var path = Theme.Round(bar, 4.5f)) using (var b = new SolidBrush(Color.FromArgb(232, 226, 204))) g.FillPath(b, path);
                    if (v > 1) using (var path = Theme.Round(new RectangleF(bar.X, bar.Y, Math.Max(9, bar.Width * (float)(v / 100.0)), bar.Height), 4.5f)) using (var b = new SolidBrush((Color)row[3])) g.FillPath(b, path);
                    ry += 36;
                }
                DrawIcon(g, "coin", x + 2, ry + 3, 18);
                g.DrawString(p.Coins + " petites pièces", fLab, ink, x + 30, ry + 1);
            }
        }
        void DrawIcon(Graphics g, string key, float x, float y, float size)
        {
            Rectangle ir; if (!frog.Spr.Overlays.TryGetValue(key, out ir)) return;
            g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            float z = size / Math.Max(ir.Width, ir.Height);
            g.DrawImage(frog.Spr.Over, new RectangleF(x, y, ir.Width * z, ir.Height * z), ir, GraphicsUnit.Pixel);
            g.PixelOffsetMode = PixelOffsetMode.Default;
        }
    }

    // ------------------------------------------------------------------ dev tool: play any animation / show any frame
    class Workshop : Form
    {
        FrogForm frog;
        ListBox frames;
        PictureBox preview;
        // every test, sorted by theme: { "#Category" } starts a group, then { key, label }
        static readonly string[][] EventList = {
            new[] { "#Pièces (pour tout acheter)" }, new[] { "coins10", "+10 pièces" }, new[] { "coins100", "+100 pièces" }, new[] { "coins1000", "+1000 pièces" }, new[] { "coinsinf", "Pièces illimitées on/off" },
            new[] { "#Avec Claude" }, new[] { "think", "Réfléchit (icônes)" }, new[] { "thinkdots", "Réfléchit (points)" }, new[] { "intense", "Réfléchit très fort" },
            new[] { "done", "Claude a fini" }, new[] { "victory", "Danse de victoire" }, new[] { "knock", "Toc toc (permission)" }, new[] { "fail", "Commande échouée" },
            new[] { "testfail", "Tests ratés : pleure" }, new[] { "testok", "Tests réussis" }, new[] { "listen", "Écoute (frappe)" }, new[] { "voice", "Écoute (micro)" },
            new[] { "#Besoins (Tamagotchi)" }, new[] { "hungry1", "Petit creux (yeux mignons)" }, new[] { "hungry2", "Très faim (triste)" }, new[] { "hungry3", "Affamée (fâchée)" },
            new[] { "wantplay", "Joue avec moi !" }, new[] { "cravefood", "Envie : sauterelle" }, new[] { "cravedrag", "Envie : libellule" }, new[] { "cravecalin", "Envie : câlin" },
            new[] { "sickface", "Malade" }, new[] { "evolve", "Évolution (grandit)" }, new[] { "grumble", "Râle (après colère)" }, new[] { "neglected", "Délaissée (grise)" }, new[] { "dirty", "Sale (vraiment)" }, new[] { "grow", "Fête : nouvel âge" },
            new[] { "#Bien-être" }, new[] { "water", "Boire de l'eau" }, new[] { "bed", "Aller dormir" }, new[] { "bed2", "Aller dormir (+1 h, fâchée)" }, new[] { "bedtime", "Coucher (elle va chercher son lit)" }, new[] { "putbed", "Poser / enlever le lit" }, new[] { "wakebed", "Réveil : repousse le lit" }, new[] { "nightcap", "Bonnet de nuit" },
            new[] { "battery", "Batterie faible" }, new[] { "music", "Danse (musique)" }, new[] { "sleep", "Dodo" },
            new[] { "#Humeurs" }, new[] { "love", "Câlin" }, new[] { "laugh", "Fou rire" }, new[] { "salto", "Salto" }, new[] { "annoyed", "Agacée" },
            new[] { "angry", "En colère" }, new[] { "grumpy", "Vexée (chute)" }, new[] { "panic", "Panique" }, new[] { "seasick", "Mal de mer" },
            new[] { "#Visiteurs" }, new[] { "vis_snail", "Escargot" }, new[] { "vis_lady", "Coccinelle" }, new[] { "vis_butter", "Papillon" }, new[] { "vis_cricket", "Grillon" },
            new[] { "#Manger" }, new[] { "fly", "Mouche" }, new[] { "hop", "Sauterelle" }, new[] { "drag", "Libellule" }, new[] { "gold", "Libellule dorée" }, new[] { "stars", "Yeux en étoiles" }, new[] { "chew", "Mâche en sautillant" }, new[] { "twirl", "Pirouette" },
            new[] { "eat", "Bouche grande ouverte" }, new[] { "gulp", "Gobe un fichier" },
            new[] { "#Jouets et soins" }, new[] { "ball", "Balle en main" }, new[] { "balldrop", "Lâcher la balle" }, new[] { "ballfar", "Balle loin" }, new[] { "tugsim", "Pendule (langue)" },
            new[] { "tramp", "Trampoline on/off" }, new[] { "bounce", "Tomber sur le trampoline" }, new[] { "hoop", "Panier on/off" }, new[] { "dunk", "Panier marqué" },
            new[] { "bonk", "Rebond sur l'arceau" }, new[] { "shower", "Douche" }, new[] { "jet", "Jet d'eau" }, new[] { "bubbles", "Bulles de savon" }, new[] { "frisbee", "Frisbee" }, new[] { "pouf", "Poser un pouf" }, new[] { "tub", "Bassine on/off" }, new[] { "tubdrop", "Plouf dans la bassine" }, new[] { "showerface", "Tête sous la douche" }, new[] { "clean", "Toute propre" },
            new[] { "#Corps" }, new[] { "drop", "Tomber du haut" }, new[] { "hang", "S'accrocher (langue)" }, new[] { "tongue", "Langue sur la souris" }, new[] { "idle", "Revenir à la normale" },
            new[] { "#Petits effets" }, new[] { "hearts", "Cœurs" }, new[] { "sparkles", "Brillances" }, new[] { "confetti", "Confettis" }, new[] { "coin", "Pièce" },
            new[] { "ha", "« Ha ha »" }, new[] { "steam", "Vapeur + sueur" },
            new[] { "#Âges (aperçu)" }, new[] { "age0", "Têtard" }, new[] { "age1", "Têtard à pattes" }, new[] { "age2", "Grenouillette" }, new[] { "age3", "Ado" },
            new[] { "age4", "Adulte" }, new[] { "age5", "Mûre" }, new[] { "age6", "Ancienne" }, new[] { "age7", "Vieille sage" }, new[] { "age8", "Grande ancienne" }, new[] { "agereal", "Son vrai âge" },
        };

        public Workshop(FrogForm f)
        {
            frog = f;
            Text = "Pistache - Atelier d'animations"; Icon = f.AppIcon;
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Cream; Font = Theme.Font(9f, false); AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(860, 600);
            Controls.Add(new Label { Text = "Tout tester", Location = new Point(16, 12), AutoSize = true, Font = Theme.Font(11f, true), ForeColor = Theme.GreenDark });
            var list = new Panel { Location = new Point(10, 40), Size = new Size(500, 550), AutoScroll = true, BackColor = Theme.Cream };
            Controls.Add(list);
            int y = 0, col = 0;
            foreach (var e in EventList)
            {
                if (e.Length == 1)
                {   // category title
                    if (col != 0) { y += 34; col = 0; }
                    y += 6;
                    list.Controls.Add(new Label { Text = e[0].Substring(1), Location = new Point(6, y), AutoSize = true, Font = Theme.Font(10f, true), ForeColor = Theme.GreenDark });
                    y += 24; continue;
                }
                string key = e[0];
                var b = new CuteButton(e[1], false) { Location = new Point(6 + col * 158, y), Width = 152, Height = 30, Font = Theme.Font(8.3f, true) };
                b.Click += delegate
                {
                    frog.DevTrigger(key);
                };
                list.Controls.Add(b);
                col++; if (col == 3) { col = 0; y += 34; }
            }
            list.Controls.Add(new Panel { Location = new Point(0, y + 40), Size = new Size(1, 8) });
            Controls.Add(new Label { Text = "Images (" + f.Spr.Frames.Count + ")", Location = new Point(526, 12), AutoSize = true, Font = Theme.Font(11f, true), ForeColor = Theme.GreenDark });
            frames = new ListBox { Location = new Point(526, 40), Size = new Size(150, 540), Font = Theme.Font(9f, false), BorderStyle = BorderStyle.FixedSingle };
            var names = new List<string>(f.Spr.Frames.Keys); names.Sort();
            foreach (var n in names) frames.Items.Add(n);
            preview = new PictureBox { Location = new Point(688, 40), Size = new Size(160, 160), BackColor = Theme.Card, BorderStyle = BorderStyle.FixedSingle };
            frames.SelectedIndexChanged += delegate { ShowPreview(); };
            var show = new CuteButton("Afficher sur Pistache", true) { Location = new Point(688, 210), Width = 160, Height = 32 };
            show.Click += delegate { if (frames.SelectedItem != null) frog.DevShowFrame((string)frames.SelectedItem); };
            Controls.Add(frames); Controls.Add(preview); Controls.Add(show);
            var reset = new CuteButton("Réinitialiser", true) { Location = new Point(688, 548), Width = 160, Height = 34 };
            reset.Click += delegate { frog.DevReset(); };
            Controls.Add(reset);
            Controls.Add(new Label { Text = "Chaque animation dure quelques secondes, puis Pistache reprend sa vie normale.\n\nÂges : l'aperçu reste jusqu'à « Son vrai âge ».", Location = new Point(688, 254), Size = new Size(165, 160), ForeColor = Theme.Muted });
        }
        void ShowPreview()
        {
            if (frames.SelectedItem == null) return;
            var src = frog.Spr.FrameRect((string)frames.SelectedItem);
            var b = new Bitmap(160, 160);
            using (var g = Graphics.FromImage(b))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(frog.Spr.Sheets[0], new Rectangle(0, 0, 160, 160), src, GraphicsUnit.Pixel);
            }
            var old = preview.Image; preview.Image = b; if (old != null) old.Dispose();
        }
    }
}
