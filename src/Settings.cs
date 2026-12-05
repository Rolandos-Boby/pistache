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
        const int W = 300, H = 232, SX = 4, SW = 98, CX = 106, CW = W - CX - 6, TOP = 25, BOTTOM = H - 4, TITLE = 18, GAP = 6;
        Tray tray; int tab, scroll, contentH;
        Rectangle closeRect = new Rectangle(W - 17, 6, 12, 12), minRect = new Rectangle(W - 31, 6, 12, 12);
        static readonly string[][] Tabs = {
            new[] { "Général", "m_gear" }, new[] { "Humeur", "btn_play" }, new[] { "Bien-être", "ic_water" }, new[] { "Tamagotchi", "g_joy" },
            new[] { "Claude", "btn_claude" }, new[] { "Outils", "tool_pick" }, new[] { "Mises à jour", "ic_web" }, new[] { "Atelier", "btn_dev" } };
        // what can be clicked (rebuilt at each paint)
        List<KeyValuePair<Rectangle, Action>> hits = new List<KeyValuePair<Rectangle, Action>>();
        string hookMsg, updateMsg, updateUrl; bool checking, installing;
        int listenHot = -1;                       // which shortcut is waiting for a key press
        Timer t;

        public PixelSettings(FrogForm f, Tray tr) : base(f, W, H)
        {
            tray = tr; Text = "Pistache - Réglages";
            t = new Timer { Interval = 1500 }; t.Tick += delegate { Invalidate(); }; t.Start();   // values changed elsewhere (shop, menu…)
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { t.Stop(); if (listenHot >= 0) ListenHot(-1); base.OnFormClosed(e); }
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
                        // the big choice first: look after her (Tamagotchi) or just a desk companion
                        var c = NewCard(l, "MODE");
                        c.Rows.Add(Toggle("Je m'occupe d'elle", s.Tamagotchi ? "Faim, bain, jeux, âges et pièces" : "Adulte, sans besoins à gérer", delegate { return s.Tamagotchi; }, delegate (bool v) { SetTamagotchi(v); }));
                        c = NewCard(l, "DÉMARRAGE");
                        c.Rows.Add(Toggle("Lancer avec Windows", "Elle arrive toute seule", delegate { return Startup.IsEnabled(); }, delegate (bool v) { Startup.Set(v); }));
                        c.Rows.Add(Toggle("Icône sur le bureau", "Pour la relancer", delegate { return Shortcuts.Exists(Shortcuts.DesktopPath); }, delegate (bool v) { if (v) Shortcuts.Create(Shortcuts.DesktopPath); else Shortcuts.Remove(Shortcuts.DesktopPath); }));
                        c = NewCard(l, "SUR TON ÉCRAN");
                        c.Rows.Add(Toggle("Pistache est visible", "La cacher sans quitter", delegate { return frog.Active; }, delegate (bool v) { frog.SetActive(v); }));
                        c.Rows.Add(Steps("Taille", "Plus petite ou plus grande", new[] { 1, 2, 3, 4, 5 }, delegate { return s.Scale; }, delegate (int v) { frog.SetScale(v); }, delegate (int v) { return "x" + v; }));
                        c.Rows.Add(Button("Sa place", "Au-dessus de l'heure", "Replacer", delegate { frog.ResetPosition(); }));
                        c = NewCard(l, "APPARENCE");
                        c.Rows.Add(Button("Couleurs et motif", "Peau, motif, yeux, ventre", "Choisir", delegate { if (tray != null) tray.ShowShop(4); }));
                        c.Rows.Add(Button("Chapeau", HatName(), "Choisir", delegate { if (tray != null) tray.ShowShop(3); }));
                        break;
                    }
                case 1:
                    {
                        var c = NewCard(l, "AVEC TOI");
                        c.Rows.Add(Toggle("M'écouter", "Quand tu parles à Claude", delegate { return s.Listen; }, delegate (bool v) { s.Listen = v; s.Save(); }));
                        c.Rows.Add(Toggle("Langue sur la souris", "Quand on l'embête trop", delegate { return s.Tongue; }, delegate (bool v) { s.Tongue = v; s.Save(); }));
                        c.Rows.Add(Steps("S'endort après", "Si personne ne bouge", new[] { 15, 30, 45, 60, 120, 300, 600 }, delegate { return s.SleepAfter; }, delegate (int v) { s.SleepAfter = v; s.Save(); },
                            delegate (int v) { return v < 60 ? v + " s" : (v / 60) + " min"; }));
                        c = NewCard(l, "PETITS PLAISIRS");
                        c.Rows.Add(Toggle("Mouches", "Une mouche passe parfois", delegate { return s.Flies; }, delegate (bool v) { s.Flies = v; s.Save(); }));
                        c.Rows.Add(Toggle("Cachée en plein écran", "Pendant un jeu ou une vidéo", delegate { return s.HideFullscreen; }, delegate (bool v) { s.HideFullscreen = v; s.Save(); }));
                        break;
                    }
                case 2:
                    {
                        var c = NewCard(l, "BOIRE DE L'EAU");
                        c.Rows.Add(Toggle("Me rappeler de boire", "Un verre d'eau : clique-la", delegate { return s.WaterOn; }, delegate (bool v) { s.WaterOn = v; s.Save(); }));
                        c.Rows.Add(Steps("Tous les", "Temps devant l'écran", new[] { 30, 45, 60, 90, 120 }, delegate { return s.WaterEvery; }, delegate (int v) { s.WaterEvery = v; s.Save(); },
                            delegate (int v) { return v < 60 ? v + " min" : (v / 60) + " h" + (v % 60 > 0 ? " " + (v % 60) : ""); }));
                        c = NewCard(l, "ALLER DORMIR");
                        c.Rows.Add(Toggle("Me dire d'aller dormir", "Toc toc avec un lit", delegate { return s.BedOn; }, delegate (bool v) { s.BedOn = v; s.Save(); }));
                        c.Rows.Add(Steps("À partir de", "Elle va aussi au lit", new[] { 20, 21, 22, 23, 24, 25, 26 }, delegate { return s.BedHour; }, delegate (int v) { s.BedHour = v; s.Save(); },
                            delegate (int v) { return (v % 24) + " h"; }));
                        break;
                    }
                case 3:
                    {
                        var c = NewCard(l, "MODE TAMAGOTCHI");
                        c.Rows.Add(Toggle("Je m'occupe d'elle", s.Tamagotchi ? "Elle ne meurt jamais" : "Elle reste adulte, sans besoins", delegate { return s.Tamagotchi; }, delegate (bool v) { SetTamagotchi(v); }));
                        if (!s.Tamagotchi) break;
                        c = NewCard(l, Trim(p.Name.ToUpperInvariant(), 26));
                        c.Rows.Add(Button("Sa fiche", "Santé, souvenirs, badges", "Ouvrir", delegate { if (tray != null) tray.ShowCarnet(); }));
                        c.Rows.Add(Button("Boutique", p.Coins + " petites pièces", "Ouvrir", delegate { if (tray != null) tray.ShowShop(); }));
                        c = NewCard(l, "SA VIE");
                        c.Rows.Add(Steps("Durée de vie", "Du têtard au grand âge", new[] { 1, 7, 21, 30, 365 }, delegate { return s.Lifespan; },
                            delegate (int v) { p.ChangeLifespan(s.Lifespan, v); s.Lifespan = v; s.Save(); p.Save(); },
                            delegate (int v) { return v == 1 ? "1 jour" : v == 7 ? "1 sem." : v == 21 ? "3 sem." : v == 30 ? "1 mois" : v == 365 ? "1 an" : v + " j"; }));
                        c.Rows.Add(Steps("Son âge", "Pour la voir à chaque âge", new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 }, delegate { return p.Stage; },
                            delegate (int v) { p.PlaceAge(v, s.Lifespan); p.Save(); }, delegate (int v) { return Pet.StageNames[v]; }));
                        int pi = Math.Max(0, Math.Min(4, p.Personality));
                        var pr = Button("Personnalité", Pet.PersonalityNames[pi], "Changer", delegate { if (tray != null) tray.ShowCustomize(); }); pr.Primary = false; c.Rows.Add(pr);
                        c = NewCard(l, "SAUVEGARDE");
                        c.Rows.Add(new Row { Label = "Emporter sa grenouille", Sub = "Sur un autre ordinateur", Kind = 3 });
                        var sv = Button("", null, "Exporter", delegate { ExportPet(); }); sv.Btn2 = "Importer"; sv.Click2 = delegate { ImportPet(); }; c.Rows.Add(sv);
                        c = NewCard(l, "GAGNER DES PIÈCES");
                        foreach (var line in Wrap("Quand Claude termine une tâche, quand elle attrape une balle, avec la libellule dorée et en lui offrant ses envies.", 34)) c.Rows.Add(Note(line));
                        break;
                    }
                case 4:
                    {
                        bool on = ClaudeHooks.IsConnected();
                        var c = NewCard(l, "CLAUDE CODE");
                        var r = Button(on ? "Connectée" : "Pas connectée", on ? "Elle suit ce que fait Claude" : "Elle ne sait rien de Claude", on ? "Déconnecter" : "Connecter", delegate { ToggleHooks(); });
                        r.Primary = !on; c.Rows.Add(r);
                        if (hookMsg != null) foreach (var line in Wrap(hookMsg, 29)) c.Rows.Add(Note(line));
                        c = NewCard(l, "CE QU'ELLE FAIT");
                        foreach (var line in Wrap("Elle réfléchit quand Claude travaille, fait la fête quand il a fini, toque à la vitre quand il t'attend, et pleure ou applaudit selon les tests.", 34)) c.Rows.Add(Note(line));
                        break;
                    }
                case 5:
                    {
                        var c = NewCard(l, "RACCOURCIS");
                        string[] names = { "Capture d'écran", "Pipette", "Texte de l'écran", "Mes couleurs", "Menu sous la souris", "Presse-papiers", "Rappel rapide", "Mes dossiers", "Fichiers récents", "Caractères", "Textes tout prêts", "Minuteur" };
                        for (int i = 0; i < 12; i++)
                        {
                            int hi = i; string combo = frog.HotCombos[i];
                            string sub = listenHot == i ? "Appuie sur les touches…" : i == 3 && combo == "none" ? "2 fois " + Hotkeys.Show(frog.S.HotPick) : Hotkeys.Show(combo) + (frog.HotBusy[i] ? " (déjà pris)" : "");
                            var r = Button(names[i], sub, listenHot == i ? "Annuler" : "Changer", delegate { ListenHot(listenHot == hi ? -1 : hi); });
                            r.Primary = listenHot == i; c.Rows.Add(r);
                        }
                        var rs = Button("Tout remettre", "Les raccourcis de départ", "Réinitialiser", delegate { ResetHotkeys(); }); rs.Primary = false; c.Rows.Add(rs);
                        c.Rows.Add(Note("Clic gauche : tous ses outils."));
                        c = NewCard(l, "MON CERCLE D'OUTILS");
                        c.Rows.Add(Button("Outils affichés", RadialMenu.RingIds(s).Length + " outils, dans ton ordre", "Choisir", delegate { ToolsRingForm.Open(frog); }));
                        c.Rows.Add(Button("Textes tout prêts", Snippets.Items.Count + " texte" + (Snippets.Items.Count > 1 ? "s" : ""), "Modifier", delegate { SnippetsForm.Open(frog); }));
                        c = NewCard(l, "TÂCHES ET AGENDA");
                        c.Rows.Add(Button("Mes tâches", Agenda.Todo() + " à faire", "Ouvrir", delegate { frog.ShowAgenda(); }));
                        var gr = Button("GitHub", GitSync.On ? (Agenda.Status == "" ? "Lié" : Agenda.Status) : "Pas encore lié", GitSync.On ? "Voir" : "Lier", delegate { frog.ShowAgendaSetup(false); });
                        gr.Btn2 = "Tuto"; gr.Click2 = delegate { frog.ShowAgendaSetup(true); }; gr.Primary = !GitSync.On; c.Rows.Add(gr);
                        c.Rows.Add(Note("Dépôt privé conseillé."));
                        c = NewCard(l, "PIPETTE");
                        string[] fmts = { "hex", "rgb", "hsl" };
                        c.Rows.Add(Steps("Couleur copiée", "Hex, rgb() ou hsl()", new[] { 0, 1, 2 }, delegate { return Math.Max(0, Array.IndexOf(fmts, s.ColorFormat)); },
                            delegate (int v) { s.ColorFormat = fmts[v]; s.Save(); }, delegate (int v) { return fmts[v].ToUpperInvariant(); }));
                        c = NewCard(l, "CAPTURES");
                        string dir = frog.ShotDir();
                        var d = Button("Dossier", Path.GetFileName(dir.TrimEnd('\\')), "Ouvrir", delegate { try { Directory.CreateDirectory(frog.ShotDir()); System.Diagnostics.Process.Start("explorer.exe", "\"" + frog.ShotDir() + "\""); } catch { } });
                        d.Btn2 = "Changer"; d.Click2 = delegate { ChooseShotDir(); }; c.Rows.Add(d);
                        c.Rows.Add(Note("Chaque capture est copiée et rangée ici."));
                        break;
                    }
                case 6:
                    {
                        var c = NewCard(l, "MISES À JOUR");
                        c.Rows.Add(updateUrl != null
                            ? Button("Nouvelle version", "Prête à installer", installing ? "..." : "Installer", delegate { Install(); })
                            : Button("Version " + Program.Version, "Celle que tu as", checking ? "..." : "Vérifier", delegate { CheckUpdates(); }));
                        if (updateMsg != null) foreach (var line in Wrap(updateMsg, 29)) c.Rows.Add(Note(line));
                        c.Rows.Add(Toggle("Vérifier au démarrage", "Une fois par jour", delegate { return s.AutoUpdate; }, delegate (bool v) { s.AutoUpdate = v; s.Save(); }));
                        break;
                    }
                case 7:
                    {
                        var c = NewCard(l, "ANIMATIONS");
                        c.Rows.Add(Button("L'atelier", "Toutes ses animations", "Ouvrir", delegate { if (tray != null) tray.ShowWorkshop(); }));
                        break;
                    }
            }
            return l;
        }
        // look after her or not: off = an adult desk frog with no needs (no hunger, no mud…)
        void SetTamagotchi(bool v) { frog.S.Tamagotchi = v; frog.S.Save(); frog.Redraw(); }
        string HatName()
        {
            string h = frog.S.Hat, n;
            string r = h == "auto" ? "Selon la saison" : h == "none" ? "Aucun" : (frog.Spr.HatNames.TryGetValue(h, out n) ? n : h);
            return Trim(r, 29);
        }
        static string Trim(string s, int n) { return s.Length > n ? s.Substring(0, n) : s; }
        static List<string> Wrap(string text, int n)
        {
            var l = new List<string>(); string cur = "";
            foreach (var w in text.Split(' ')) { if (cur.Length > 0 && cur.Length + 1 + w.Length > n) { l.Add(cur); cur = w; } else cur = cur.Length > 0 ? cur + " " + w : w; }
            if (cur.Length > 0) l.Add(cur);
            return l;
        }
        static int RowH(Row r) { bool sub = r.Sub != null && r.Sub.Length > 0; return r.Kind == 3 && !sub ? 11 : sub ? 26 : 18; }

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
                int y = TOP + 4 + i * 22; bool sel = i == tab; int ti = i;
                var r = new Rectangle(SX + 2, y, SW - 4, 20);
                if (sel) Box(r.X, r.Y, r.Width, r.Height, 0xFFFDF4, 0x7BC043, 2);
                PIcon(Tabs[i][1], SX + 11, y + 10, 12, 12, false);
                PTextM(Tabs[i][0], SX + 21, y + 6, sel ? 0x2F6B3A : 0x4F4836, 0);
                if (!sel) hits.Add(new KeyValuePair<Rectangle, Action>(r, delegate { ShowTab(ti); }));
            }
            PTextM("v" + Program.Version, SX + (SW - TextWM("v" + Program.Version)) / 2, BOTTOM - 13, 0xA39878, 0);
            // the cards (scroll if too tall)
            var cards = Build();
            contentH = 0; foreach (var c in cards) { contentH += TITLE + 4 + GAP; foreach (var r in c.Rows) contentH += RowH(r); }
            int maxScroll = Math.Max(0, contentH - (BOTTOM - TOP));
            scroll = Math.Max(0, Math.Min(maxScroll, scroll));
            clip = new Rectangle(CX - 1, TOP, CW + 2, BOTTOM - TOP);
            int cy = TOP - scroll;
            foreach (var c in cards)
            {
                int h = TITLE + 4; foreach (var r in c.Rows) h += RowH(r);
                Box(CX, cy, CW, h, 0xFFFDF4, 0xC9BC8E, 3);
                for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) Set(CX + 6 + a, cy + 8 + b, Rgb(0x7BC043));
                PText(c.Title, CX + 11, cy + 5, 0x2F6B3A, 0);
                for (int x = CX + 6; x < CX + CW - 6; x++) Set(x, cy + TITLE - 2, Rgb(0xEFE7C8));   // a thin line under the title
                int ry = cy + TITLE;
                foreach (var r in c.Rows) { PaintRow(r, ry); ry += RowH(r); }
                cy += h + GAP;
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
            bool sub = r.Sub != null && r.Sub.Length > 0;
            if (r.Kind == 3 && !sub) { PTextM(r.Label, CX + 6, y + 1, 0x4F4836, 0); return; }
            PTextM(r.Label, CX + 6, y + 3, 0x2A2922, 0);
            if (sub) PTextM(r.Sub, CX + 6, y + 14, 0x7E7458, 0);
            if (r.Kind == 3) return;
            y += 3;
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
                        string v = r.Val(); int x2 = right - 10, x1 = x2 - 5 - TextWM(v) - 5 - 10;
                        Box(x1, y - 1, 10, 10, 0xFFFDF4, 0xC9BC8E, 2); PText("-", x1 + 2, y + 1, 0x2F6B3A, 0);
                        PTextM(v, x1 + 14, y, 0x2F6B3A, 0);
                        Box(x2, y - 1, 10, 10, 0xFFFDF4, 0xC9BC8E, 2); PText("+", x2 + 2, y + 1, 0x2F6B3A, 0);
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
            int w = TextWM(label) + 10, x = xRight - w;
            Box(x, y - 3, w, 14, primary ? 0x7BC043 : 0xFFFDF4, primary ? 0x4E9A3C : 0xC9BC8E, 2);
            PTextM(label, x + 5, y - 1, primary ? 0xFFFFFF : 0x2F6B3A, primary ? 0x4E9A3C : 0);
            AddHit(new Rectangle(x, y - 3, w, 14), click);
            return x;
        }
        void AddHit(Rectangle r, Action a)
        {
            if (r.Bottom < TOP || r.Top > BOTTOM) return;                  // scrolled away
            hits.Add(new KeyValuePair<Rectangle, Action>(r, delegate { a(); Invalidate(); }));
        }

        // ------------------------------------------------------------ mouse & keys
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (listenHot >= 0)
            {   // waiting for a new shortcut: Escape cancels, Delete/Backspace turns it off
                e.Handled = true; e.SuppressKeyPress = true;
                if (e.KeyCode == Keys.Escape) { ListenHot(-1); return; }
                string combo = e.KeyCode == Keys.Delete || e.KeyCode == Keys.Back ? "none" : Hotkeys.FromKeys(e.KeyData);
                if (combo == null) return;
                var s = frog.S;
                if (listenHot == 0) s.HotShot = combo; else if (listenHot == 1) s.HotPick = combo; else if (listenHot == 2) s.HotText = combo; else if (listenHot == 3) s.HotColors = combo; else if (listenHot == 4) s.HotMenu = combo; else if (listenHot == 5) s.HotClip = combo; else if (listenHot == 6) s.HotRemind = combo; else if (listenHot == 7) s.HotFolders = combo; else if (listenHot == 8) s.HotFiles = combo; else if (listenHot == 9) s.HotChars = combo; else if (listenHot == 10) s.HotSnip = combo; else s.HotTimer = combo;
                s.Save(); ListenHot(-1);
                return;
            }
            if (e.KeyCode == Keys.Escape) Close();
            base.OnKeyDown(e);
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {   // Alt+letter and F10 would otherwise never reach OnKeyDown
            if (listenHot >= 0) { OnKeyDown(new KeyEventArgs(keyData)); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
        void ListenHot(int i)
        {
            listenHot = i;
            var m = FrogForm.Main ?? frog;
            if (i >= 0) m.UnregisterHotkeys(); else m.RegisterHotkeys();     // our own shortcuts must not swallow the keys
            Invalidate();
        }
        void ResetHotkeys()
        {
            var s = frog.S; var d = new Settings();
            s.HotShot = d.HotShot; s.HotPick = d.HotPick; s.HotText = d.HotText; s.HotColors = d.HotColors; s.HotMenu = d.HotMenu; s.HotClip = d.HotClip; s.HotRemind = d.HotRemind; s.HotFolders = d.HotFolders; s.HotFiles = d.HotFiles; s.HotChars = d.HotChars; s.HotSnip = d.HotSnip; s.HotTimer = d.HotTimer; s.Save();
            listenHot = -1; var m = FrogForm.Main ?? frog; m.RegisterHotkeys();
        }
        void ChooseShotDir()
        {
            using (var d = new FolderBrowserDialog { Description = "Où ranger les captures ?", SelectedPath = frog.ShotDir() })
                if (d.ShowDialog(this) == DialogResult.OK) { frog.S.ShotDir = d.SelectedPath; frog.S.Save(); }
        }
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
                hookMsg = "Ouvre une nouvelle session Claude Code.";
            }
            catch (Exception e) { hookMsg = "Erreur : " + e.Message; }
        }
        void CheckUpdates()
        {
            if (checking) return;
            checking = true; updateMsg = "Recherche en cours...";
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
            installing = true; updateMsg = "Téléchargement...";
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
