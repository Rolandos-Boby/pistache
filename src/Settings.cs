// The settings window in pixel art, like the shop and Pistache's book: no Windows frame, tabs on the left,
// cards with switches, − / + values and buttons. Every setting of the old window is here.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Pistache
{
    class PixelSettings : PixelBase
    {
        const int W = 290, H = 200, SX = 4, SW = 94, CX = 102, CW = W - CX - 5, TOP = 25, BOTTOM = H - 4;
        Tray tray; int tab, scroll, contentH;
        Rectangle closeRect = new Rectangle(W - 17, 6, 12, 12), minRect = new Rectangle(W - 31, 6, 12, 12);
        static readonly string[][] Tabs = {
            new[] { "GÉNÉRAL", "m_gear" }, new[] { "HUMEUR", "btn_play" }, new[] { "BIEN-ÊTRE", "ic_water" }, new[] { "TAMAGOTCHI", "g_joy" },
            new[] { "CLAUDE", "btn_claude" }, new[] { "MISES À JOUR", "ic_web" }, new[] { "ATELIER", "btn_dev" } };
        // what can be clicked (rebuilt at each paint)
        List<KeyValuePair<Rectangle, Action>> hits = new List<KeyValuePair<Rectangle, Action>>();
        string hookMsg, updateMsg, updateUrl; bool checking, installing;
        Timer t;

        public PixelSettings(FrogForm f, Tray tr) : base(f, W, H)
        {
            tray = tr; Text = "Pistache - Réglages";
            t = new Timer { Interval = 1500 }; t.Tick += delegate { Invalidate(); }; t.Start();   // values changed elsewhere (shop, menu…)
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { t.Stop(); base.OnFormClosed(e); }
        public void ShowTab(int i) { tab = i; scroll = 0; Invalidate(); }

        // ------------------------------------------------------------ the rows of each tab
        class Row
        {
            public string Label, Sub; public int Kind;            // 0 switch, 1 − value +, 2 button(s), 3 text only
            public Func<bool> Get; public Action<bool> SetB;
            public Func<string> Val; public Action Minus, Plus;
            public string Btn, Btn2; public Action Click, Click2; public bool Primary = true;
        }
        class Card { public string Title; public List<Row> Rows = new List<Row>(); }
        Row Toggle(string label, string sub, Func<bool> get, Action<bool> set) { return new Row { Label = label, Sub = sub, Kind = 0, Get = get, SetB = set }; }
        Row Step(string label, string sub, Func<string> val, Action minus, Action plus) { return new Row { Label = label, Sub = sub, Kind = 1, Val = val, Minus = minus, Plus = plus }; }
        Row Button(string label, string sub, string btn, Action click) { return new Row { Label = label, Sub = sub, Kind = 2, Btn = btn, Click = click }; }
        Row Note(string text) { return new Row { Label = text, Kind = 3 }; }
        // − / + among a few steps
        Row Steps(string label, string sub, int[] steps, Func<int> get, Action<int> set, Func<int, string> fmt)
        {
            Func<int> idx = delegate { int i = Array.IndexOf(steps, get()); if (i >= 0) return i; i = 0; while (i < steps.Length - 1 && steps[i] < get()) i++; return i; };
            return Step(label, sub, delegate { return fmt(get()); }, delegate { set(steps[Math.Max(0, idx() - 1)]); }, delegate { set(steps[Math.Min(steps.Length - 1, idx() + 1)]); });
        }
        Card NewCard(List<Card> l, string title) { var c = new Card { Title = title }; l.Add(c); return c; }

        List<Card> Build()
        {
            var l = new List<Card>(); var s = frog.S; var p = frog.PetData;
            switch (tab)
            {
                case 0:
                    {
                        var c = NewCard(l, "DÉMARRAGE");
                        c.Rows.Add(Toggle("AVEC WINDOWS", "ELLE ARRIVE TOUTE SEULE", delegate { return Startup.IsEnabled(); }, delegate (bool v) { Startup.Set(v); }));
                        c.Rows.Add(Toggle("ICÔNE SUR LE BUREAU", "POUR LA RELANCER", delegate { return Shortcuts.Exists(Shortcuts.DesktopPath); }, delegate (bool v) { if (v) Shortcuts.Create(Shortcuts.DesktopPath); else Shortcuts.Remove(Shortcuts.DesktopPath); }));
                        c = NewCard(l, "SUR TON ÉCRAN");
                        c.Rows.Add(Toggle("PISTACHE EST VISIBLE", "LA CACHER SANS QUITTER", delegate { return frog.Active; }, delegate (bool v) { frog.SetActive(v); }));
                        c.Rows.Add(Steps("TAILLE", "PLUS PETITE OU PLUS GRANDE", new[] { 1, 2, 3, 4, 5 }, delegate { return s.Scale; }, delegate (int v) { frog.SetScale(v); }, delegate (int v) { return "X" + v; }));
                        c.Rows.Add(Button("SA PLACE", "AU-DESSUS DE L'HEURE", "REPLACER", delegate { frog.ResetPosition(); }));
                        c = NewCard(l, "APPARENCE");
                        c.Rows.Add(Button("COULEURS ET MOTIF", "PEAU, MOTIF, YEUX, VENTRE", "CHOISIR", delegate { if (tray != null) tray.ShowShop(4); }));
                        c.Rows.Add(Button("CHAPEAU", HatName(), "CHOISIR", delegate { if (tray != null) tray.ShowShop(3); }));
                        break;
                    }
                case 1:
                    {
                        var c = NewCard(l, "AVEC TOI");
                        c.Rows.Add(Toggle("M'ÉCOUTER", "QUAND TU PARLES À CLAUDE", delegate { return s.Listen; }, delegate (bool v) { s.Listen = v; s.Save(); }));
                        c.Rows.Add(Toggle("LANGUE SUR LA SOURIS", "QUAND ON L'EMBÊTE TROP", delegate { return s.Tongue; }, delegate (bool v) { s.Tongue = v; s.Save(); }));
                        c.Rows.Add(Steps("S'ENDORT APRÈS", "SI NI TOI NI CLAUDE NE BOUGEZ", new[] { 15, 30, 45, 60, 120, 300, 600 }, delegate { return s.SleepAfter; }, delegate (int v) { s.SleepAfter = v; s.Save(); },
                            delegate (int v) { return v < 60 ? v + " S" : (v / 60) + " MIN"; }));
                        c = NewCard(l, "PETITS PLAISIRS");
                        c.Rows.Add(Toggle("MOUCHES", "UNE MOUCHE PASSE PARFOIS", delegate { return s.Flies; }, delegate (bool v) { s.Flies = v; s.Save(); }));
                        c.Rows.Add(Toggle("CACHÉE EN PLEIN ÉCRAN", "PENDANT UN JEU OU UNE VIDÉO", delegate { return s.HideFullscreen; }, delegate (bool v) { s.HideFullscreen = v; s.Save(); }));
                        break;
                    }
                case 2:
                    {
                        var c = NewCard(l, "BOIRE DE L'EAU");
                        c.Rows.Add(Toggle("ME RAPPELER DE BOIRE", "UN VERRE D'EAU, CLIQUE-LA", delegate { return s.WaterOn; }, delegate (bool v) { s.WaterOn = v; s.Save(); }));
                        c.Rows.Add(Steps("TOUS LES", "TEMPS DEVANT L'ÉCRAN", new[] { 30, 45, 60, 90, 120 }, delegate { return s.WaterEvery; }, delegate (int v) { s.WaterEvery = v; s.Save(); },
                            delegate (int v) { return v < 60 ? v + " MIN" : (v / 60) + " H" + (v % 60 > 0 ? " " + (v % 60) : ""); }));
                        c = NewCard(l, "ALLER DORMIR");
                        c.Rows.Add(Toggle("ME DIRE D'ALLER ME COUCHER", "TOC TOC AVEC UN LIT", delegate { return s.BedOn; }, delegate (bool v) { s.BedOn = v; s.Save(); }));
                        c.Rows.Add(Steps("À PARTIR DE", "ELLE VA AUSSI AU LIT", new[] { 20, 21, 22, 23, 24, 25, 26 }, delegate { return s.BedHour; }, delegate (int v) { s.BedHour = v; s.Save(); },
                            delegate (int v) { return (v % 24) + " H"; }));
                        break;
                    }
                case 3:
                    {
                        var c = NewCard(l, "MODE TAMAGOTCHI");
                        c.Rows.Add(Toggle("M'OCCUPER D'ELLE", "ELLE NE MEURT JAMAIS", delegate { return s.Tamagotchi; }, delegate (bool v) { s.Tamagotchi = v; s.Save(); frog.Redraw(); }));
                        if (!s.Tamagotchi) break;
                        c = NewCard(l, Trim(p.Name.ToUpperInvariant(), 24));
                        c.Rows.Add(Button("SA FICHE", "SANTÉ, SOUVENIRS, BADGES", "OUVRIR", delegate { if (tray != null) tray.ShowCarnet(); }));
                        c.Rows.Add(Button("BOUTIQUE", p.Coins + " PETITES PIÈCES", "OUVRIR", delegate { if (tray != null) tray.ShowShop(); }));
                        c = NewCard(l, "SA VIE");
                        c.Rows.Add(Steps("DURÉE DE VIE", "DU TÊTARD AU GRAND ÂGE", new[] { 1, 7, 21, 30, 365 }, delegate { return s.Lifespan; },
                            delegate (int v) { p.ChangeLifespan(s.Lifespan, v); s.Lifespan = v; s.Save(); p.Save(); },
                            delegate (int v) { return v == 1 ? "1 JOUR" : v == 7 ? "1 SEM" : v == 21 ? "3 SEM" : v == 30 ? "1 MOIS" : v == 365 ? "1 AN" : v + " J"; }));
                        c.Rows.Add(Steps("SON ÂGE", "POUR LA VOIR À CHAQUE ÂGE", new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 }, delegate { return p.Stage; },
                            delegate (int v) { p.PlaceAge(v, s.Lifespan); p.Save(); }, delegate (int v) { return Trim(Pet.StageNames[v].ToUpperInvariant(), 10); }));
                        int pi = Math.Max(0, Math.Min(4, p.Personality));
                        var pr = Button("PERSONNALITÉ", Pet.PersonalityNames[pi], "CHANGER", delegate { if (tray != null) tray.ShowCustomize(); }); pr.Primary = false; c.Rows.Add(pr);
                        c = NewCard(l, "SAUVEGARDE");
                        var sv = Button("EMPORTER SA GRENOUILLE", "SUR UN AUTRE ORDINATEUR", "EXPORTER", delegate { ExportPet(); }); sv.Btn2 = "IMPORTER"; sv.Click2 = delegate { ImportPet(); }; c.Rows.Add(sv);
                        c = NewCard(l, "GAGNER DES PIÈCES");
                        foreach (var line in Wrap("QUAND CLAUDE TERMINE UNE TÂCHE, QUAND ELLE ATTRAPE UNE BALLE, AVEC LA LIBELLULE DORÉE ET EN LUI OFFRANT SES ENVIES.", 28)) c.Rows.Add(Note(line));
                        break;
                    }
                case 4:
                    {
                        bool on = ClaudeHooks.IsConnected();
                        var c = NewCard(l, "CLAUDE CODE");
                        var r = Button(on ? "CONNECTÉE" : "PAS CONNECTÉE", on ? "ELLE SUIT CE QUE FAIT CLAUDE" : "ELLE NE SAIT RIEN DE CLAUDE", on ? "DÉCONNECTER" : "CONNECTER", delegate { ToggleHooks(); });
                        r.Primary = !on; c.Rows.Add(r);
                        if (hookMsg != null) foreach (var line in Wrap(hookMsg, 28)) c.Rows.Add(Note(line));
                        c = NewCard(l, "CE QU'ELLE FAIT");
                        foreach (var line in Wrap("ELLE RÉFLÉCHIT QUAND CLAUDE TRAVAILLE, FAIT LA FÊTE QUAND IL A FINI, TOQUE À LA VITRE QUAND IL T'ATTEND, ET PLEURE OU APPLAUDIT SELON LES TESTS.", 28)) c.Rows.Add(Note(line));
                        break;
                    }
                case 5:
                    {
                        var c = NewCard(l, "MISES À JOUR");
                        c.Rows.Add(updateUrl != null
                            ? Button("NOUVELLE VERSION", "PRÊTE À INSTALLER", installing ? "..." : "INSTALLER", delegate { Install(); })
                            : Button("VERSION " + Program.Version, "LA TIENNE", checking ? "..." : "VÉRIFIER", delegate { CheckUpdates(); }));
                        if (updateMsg != null) foreach (var line in Wrap(updateMsg.ToUpperInvariant(), 28)) c.Rows.Add(Note(line));
                        c.Rows.Add(Toggle("VÉRIFIER AU DÉMARRAGE", "UNE FOIS PAR JOUR", delegate { return s.AutoUpdate; }, delegate (bool v) { s.AutoUpdate = v; s.Save(); }));
                        break;
                    }
                case 6:
                    {
                        var c = NewCard(l, "OUTILS");
                        c.Rows.Add(Button("L'ATELIER", "TOUTES SES ANIMATIONS", "OUVRIR", delegate { if (tray != null) tray.ShowWorkshop(); }));
                        break;
                    }
            }
            return l;
        }
        string HatName()
        {
            string h = frog.S.Hat, n;
            string r = h == "auto" ? "SELON LA SAISON" : h == "none" ? "AUCUN" : (frog.Spr.HatNames.TryGetValue(h, out n) ? n : h);
            return Trim(r.ToUpperInvariant(), 26);
        }
        static string Trim(string s, int n) { return s.Length > n ? s.Substring(0, n) : s; }
        static List<string> Wrap(string text, int n)
        {
            var l = new List<string>(); string cur = "";
            foreach (var w in text.Split(' ')) { if (cur.Length > 0 && cur.Length + 1 + w.Length > n) { l.Add(cur); cur = w; } else cur = cur.Length > 0 ? cur + " " + w : w; }
            if (cur.Length > 0) l.Add(cur);
            return l;
        }
        static int RowH(Row r) { return r.Kind == 3 ? 9 : r.Sub != null && r.Sub.Length > 0 ? 21 : 15; }

        // ------------------------------------------------------------ drawing
        protected override void OnPaint(PaintEventArgs e)
        {
            px = new int[W * H]; hits.Clear();
            Header("RÉGLAGES");
            HeaderButtons(closeRect, minRect);
            hits.Add(new KeyValuePair<Rectangle, Action>(closeRect, delegate { Close(); }));
            hits.Add(new KeyValuePair<Rectangle, Action>(minRect, delegate { WindowState = FormWindowState.Minimized; }));
            // tabs
            Box(SX, TOP, SW, BOTTOM - TOP, 0xEFE7C8, 0xC9BC8E, 3);
            for (int i = 0; i < Tabs.Length; i++)
            {
                int y = TOP + 3 + i * 20; bool sel = i == tab; int ti = i;
                var r = new Rectangle(SX + 2, y, SW - 4, 18);
                if (sel) Box(r.X, r.Y, r.Width, r.Height, 0xFFFDF4, 0x7BC043, 2);
                PIcon(Tabs[i][1], SX + 10, y + 9, 12, 12, false);
                PText(Tabs[i][0], SX + 19, y + 6, sel ? 0x2F6B3A : 0x6E6650, 0);
                if (!sel) hits.Add(new KeyValuePair<Rectangle, Action>(r, delegate { ShowTab(ti); }));
            }
            PText("V" + Program.Version, SX + (SW - TextW("V" + Program.Version)) / 2, BOTTOM - 11, 0xB0A688, 0);
            // the cards (scroll if too tall)
            var cards = Build();
            contentH = 0; foreach (var c in cards) { contentH += 14 + 4; foreach (var r in c.Rows) contentH += RowH(r); }
            int maxScroll = Math.Max(0, contentH - (BOTTOM - TOP));
            scroll = Math.Max(0, Math.Min(maxScroll, scroll));
            clip = new Rectangle(CX - 1, TOP, CW + 2, BOTTOM - TOP);
            int cy = TOP - scroll;
            foreach (var c in cards)
            {
                int h = 14; foreach (var r in c.Rows) h += RowH(r);
                Box(CX, cy, CW, h, 0xFFFDF4, 0xC9BC8E, 3);
                for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) Set(CX + 5 + a, cy + 5 + b, Rgb(0x7BC043));
                PText(c.Title, CX + 10, cy + 3, 0x2F6B3A, 0);
                int ry = cy + 14;
                foreach (var r in c.Rows) { PaintRow(r, ry); ry += RowH(r); }
                cy += h + 4;
            }
            clip = Rectangle.Empty;
            if (maxScroll > 0)
            {   // a little scroll bar
                int track = BOTTOM - TOP - 4, bar = Math.Max(12, track * (BOTTOM - TOP) / contentH), by = TOP + 2 + (track - bar) * scroll / maxScroll;
                for (int y = TOP + 2; y < TOP + 2 + track; y++) Set(W - 4, y, Rgb(0xE3DAB8));
                for (int y = by; y < by + bar; y++) { Set(W - 4, y, Rgb(0x7BC043)); Set(W - 5, y, Rgb(0x7BC043)); }
            }
            Blit(e);
        }
        void PaintRow(Row r, int y)
        {
            int right = CX + CW - 6;
            if (r.Kind == 3) { PText(r.Label, CX + 6, y, 0x6E6650, 0); return; }
            PText(r.Label, CX + 6, y + 2, 0x34332C, 0);
            if (r.Sub != null && r.Sub.Length > 0) PText(Trim(r.Sub.ToUpperInvariant(), 28), CX + 6, y + 11, 0x9A8F6E, 0);
            Rectangle hit;
            switch (r.Kind)
            {
                case 0:
                    {
                        bool on = r.Get(); int x = right - 18;
                        Box(x, y, 18, 9, on ? 0x7BC043 : 0xD6D0B8, on ? 0x4E9A3C : 0xB9B39C, 4);
                        Box(on ? x + 10 : x + 2, y + 1, 7, 7, 0xFFFFFF, 0xFFFFFF, 3);
                        hit = new Rectangle(x - 2, y - 2, 22, 13); var row = r;
                        AddHit(hit, delegate { row.SetB(!row.Get()); });
                        break;
                    }
                case 1:
                    {
                        string v = r.Val(); int x2 = right - 9, x1 = x2 - 5 - TextW(v) - 5 - 9;
                        Box(x1, y, 9, 9, 0xFFFDF4, 0xC9BC8E, 2); PText("-", x1 + 2, y + 1, 0x2F6B3A, 0);
                        PText(v, x1 + 14, y + 1, 0x2F6B3A, 0);
                        Box(x2, y, 9, 9, 0xFFFDF4, 0xC9BC8E, 2); PText("+", x2 + 2, y + 1, 0x2F6B3A, 0);
                        AddHit(new Rectangle(x1 - 1, y - 1, 11, 11), r.Minus); AddHit(new Rectangle(x2 - 1, y - 1, 11, 11), r.Plus);
                        break;
                    }
                case 2:
                    {
                        int x = right;
                        if (r.Btn2 != null) { x = PaintButton(r.Btn2, x, y, false, r.Click2) - 3; }
                        PaintButton(r.Btn, x, y, r.Primary, r.Click);
                        break;
                    }
            }
        }
        // a pixel button ending at x; returns its left edge
        int PaintButton(string label, int xRight, int y, bool primary, Action click)
        {
            int w = TextW(label) + 8, x = xRight - w;
            Box(x, y - 1, w, 11, primary ? 0x7BC043 : 0xFFFDF4, primary ? 0x4E9A3C : 0xC9BC8E, 2);
            PText(label, x + 4, y + 1, primary ? 0xFFFFFF : 0x2F6B3A, primary ? 0x4E9A3C : 0);
            AddHit(new Rectangle(x, y - 1, w, 11), click);
            return x;
        }
        void AddHit(Rectangle r, Action a)
        {
            if (r.Bottom < TOP || r.Top > BOTTOM) return;                  // scrolled away
            hits.Add(new KeyValuePair<Rectangle, Action>(r, delegate { a(); Invalidate(); }));
        }

        // ------------------------------------------------------------ mouse & keys
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); base.OnKeyDown(e); }
        Action Hit(Point pt) { for (int i = hits.Count - 1; i >= 0; i--) if (hits[i].Key.Contains(pt)) return hits[i].Value; return null; }
        protected override void OnMouseDown(MouseEventArgs e) { var pt = new Point(e.X / S, e.Y / S); if (e.Button == MouseButtons.Left && pt.Y < 22 && Hit(pt) == null) DragWindow(); }
        protected override void OnMouseUp(MouseEventArgs e) { if (e.Button != MouseButtons.Left) return; var a = Hit(new Point(e.X / S, e.Y / S)); if (a != null) a(); }
        protected override void OnMouseMove(MouseEventArgs e) { Cursor = Hit(new Point(e.X / S, e.Y / S)) != null ? Cursors.Hand : Cursors.Default; }
        protected override void OnMouseWheel(MouseEventArgs e) { scroll -= e.Delta / 120 * 18; Invalidate(); base.OnMouseWheel(e); }

        // ------------------------------------------------------------ actions
        void ToggleHooks()
        {
            try
            {
                if (ClaudeHooks.IsConnected()) { ClaudeHooks.Disconnect(); frog.S.AutoConnect = false; }
                else { ClaudeHooks.Connect(); frog.S.AutoConnect = true; }
                frog.S.Save();
                hookMsg = "OUVRE UNE NOUVELLE SESSION CLAUDE CODE.";
            }
            catch (Exception e) { hookMsg = "ERREUR : " + e.Message.ToUpperInvariant(); }
        }
        void CheckUpdates()
        {
            if (checking) return;
            checking = true; updateMsg = "RECHERCHE EN COURS...";
            Updater.CheckAsync(frog.S.Repo, this, delegate (Updater.Result r)
            {
                checking = false; updateMsg = r.Message;
                frog.S.LastUpdateCheck = Program.NowMs(); frog.S.Save();
                if (r.Newer) updateUrl = r.Url;
                Invalidate();
            });
        }
        void Install()
        {
            if (installing || updateUrl == null) return;
            installing = true; updateMsg = "TÉLÉCHARGEMENT...";
            Updater.DownloadAndRestart(updateUrl, this, delegate (string m) { updateMsg = m; Invalidate(); });
        }
        void ExportPet()
        {
            try
            {
                frog.PetData.Save();
                using (var d = new SaveFileDialog { Filter = "Grenouille Pistache (*.pistache)|*.pistache", FileName = frog.PetData.Name + ".pistache", Title = "Exporter ma grenouille" })
                    if (d.ShowDialog(this) == DialogResult.OK) { File.Copy(Pet.FilePath, d.FileName, true); MessageBox.Show(this, frog.PetData.Name + " est bien sauvegardée.", "Pistache"); }
            }
            catch (Exception e) { MessageBox.Show(this, "Impossible d'exporter : " + e.Message, "Pistache"); }
        }
        void ImportPet()
        {
            try
            {
                using (var d = new OpenFileDialog { Filter = "Grenouille Pistache (*.pistache)|*.pistache|Tous les fichiers|*.*", Title = "Importer une grenouille" })
                {
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    string txt = File.ReadAllText(d.FileName);
                    if (!txt.Contains("name=") || !txt.Contains("food=")) { MessageBox.Show(this, "Ce fichier n'est pas une grenouille Pistache.", "Pistache"); return; }
                    if (MessageBox.Show(this, "Remplacer " + frog.PetData.Name + " par la grenouille de ce fichier ?", "Pistache", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    File.Copy(d.FileName, Pet.FilePath, true);
                    frog.ReloadPet(); Invalidate();
                }
            }
            catch (Exception e) { MessageBox.Show(this, "Impossible d'importer : " + e.Message, "Pistache"); }
        }
    }
}
