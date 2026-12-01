// The shop: a page drawn entirely in pixel art (pixel font too). Five shelves; buying something puts it on at once,
// clicking something already bought puts it on again.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Pistache
{
    class ShopItem
    {
        public string Id, Name, Icon, Slot, Value, Group; public int Cat, Price; public bool Consumable, Soon;
        public ShopItem(int cat, string id, string name, string icon, int price) { Cat = cat; Id = id; Name = name; Icon = icon; Price = price; }
    }

    static class Catalog
    {
        public static readonly string[] Cats = { "MANGER", "JOUER", "SOINS", "HABITS", "STYLE", "DÉCO" };
        public static readonly string[] CatIcons = { "m_eat", "m_play", "m_care", "m_dress", "m_palette", "mush" };
        static readonly Dictionary<string, string> ShortNames = new Dictionary<string, string> { { "santa", "NOËL" }, { "witch", "SORCIÈRE" }, { "crown", "COURONNE" }, { "tophat", "HAUT-FORME" }, { "cowboy", "COWBOY" }, { "beanie", "BONNET" }, { "party", "FÊTE" }, { "lilypad", "NÉNUPHAR" }, { "straw", "PAILLE" }, { "propeller", "HÉLICE" }, { "chef", "TOQUE" }, { "flowers", "FLEURS" } };
        static readonly Dictionary<string, int> HatPrice = new Dictionary<string, int> { { "santa", 12 }, { "witch", 20 }, { "crown", 30 }, { "tophat", 22 }, { "cowboy", 18 }, { "beanie", 12 }, { "party", 10 }, { "lilypad", 14 }, { "straw", 12 }, { "propeller", 16 }, { "chef", 15 }, { "flowers", 15 } };
        public static List<ShopItem> All(Sprites spr)
        {
            var l = new List<ShopItem>();
            ShopItem it;
            // shelf 0: food (bought by the piece)
            it = new ShopItem(0, "sauterelle", "SAUTERELLE", "m_hop", Pet.FoodPrice[1]); it.Consumable = true; l.Add(it);
            it = new ShopItem(0, "libellule", "LIBELLULE", "m_drag", Pet.FoodPrice[2]); it.Consumable = true; l.Add(it);
            it = new ShopItem(0, "doree", "DORÉE", "m_gold", Pet.FoodPrice[3]); it.Consumable = true; l.Add(it);
            // shelf 1: toys (the first ones are offered)
            it = new ShopItem(1, "toy_ball", "BALLE", "ball", 0); it.Slot = "toy"; it.Value = "ball"; l.Add(it);
            it = new ShopItem(1, "toy_tramp", "TRAMPOLINE", "m_tramp", 0); it.Slot = "toy"; it.Value = "tramp"; l.Add(it);
            it = new ShopItem(1, "toy_hoop", "PANIER", "m_hoop", 0); it.Slot = "toy"; it.Value = "hoop"; l.Add(it);
            string[][] balls = { new[] { "", "CLASSIQUE", "0" }, new[] { "beach", "PLAGE", "10" }, new[] { "tennis", "TENNIS", "8" }, new[] { "basket", "BASKET", "10" }, new[] { "foot", "FOOT", "10" }, new[] { "star", "ÉTOILE", "15" }, new[] { "frog", "GRENOUILLE", "18" } };
            it = new ShopItem(1, "grp_balls", "BALLES", "ball_beach", 0); it.Slot = "group"; it.Value = "balls"; l.Add(it);
            it = new ShopItem(1, "grp_tramp", "TRAMPOLINES", "m_tramp", 0); it.Slot = "group"; it.Value = "tramp"; l.Add(it);
            foreach (var b in balls) { it = new ShopItem(1, "ballskin_" + (b[0] == "" ? "classic" : b[0]), b[1], b[0] == "" ? "ball" : "ball_" + b[0], int.Parse(b[2])); it.Slot = "ballskin"; it.Value = b[0]; it.Group = "balls"; l.Add(it); }
            string[][] tramps = { new[] { "", "BLEU", "0" }, new[] { "red", "ROUGE", "10" }, new[] { "green", "VERT", "10" }, new[] { "yellow", "JAUNE", "10" }, new[] { "pink", "ROSE", "10" }, new[] { "violet", "VIOLET", "10" } };
            foreach (var t in tramps) { it = new ShopItem(1, "tramp_" + (t[0] == "" ? "blue" : t[0]), "TRAMPO " + t[1], "sw:" + FrogForm.TrampColor(t[0]), int.Parse(t[2])); it.Slot = "trampcolor"; it.Value = t[0]; it.Group = "tramp"; l.Add(it); }
            it = new ShopItem(1, "wand", "BULLES", "wand", 20); it.Slot = "tool"; it.Value = "wand"; l.Add(it);
            it = new ShopItem(1, "frisbee", "FRISBEE", "frisbee0", 25); it.Slot = "tool"; it.Value = "frisbee"; l.Add(it);
            string[] sizes = { "PETITE", "NORMALE", "GROSSE" };
            for (int i = 0; i < 3; i++) { it = new ShopItem(1, "ballsize_" + i, sizes[i], "size:" + i, i == 1 ? 0 : 10); it.Slot = "ballsize"; it.Value = i.ToString(); it.Group = "balls"; l.Add(it); }
            // shelf 2: care
            it = new ShopItem(2, "medicament", "MÉDICAMENT", "m_pill", Pet.MedicinePrice); it.Consumable = true; l.Add(it);
            it = new ShopItem(2, "shower_classic", "POMMEAU", "douche", 0); it.Slot = "shower"; it.Value = ""; l.Add(it);
            it = new ShopItem(2, "shower_gold", "POMMEAU DORÉ", "douche_gold", 40); it.Slot = "shower"; it.Value = "gold"; l.Add(it);
            it = new ShopItem(2, "jet", "JET D'EAU", "jet", 30); it.Slot = "tool"; it.Value = "jet"; l.Add(it);
            // shelf 3: clothes
            it = new ShopItem(3, "hat_none", "AUCUN", "gl:none", 0); it.Slot = "hat"; it.Value = "none"; l.Add(it);
            it = new ShopItem(3, "hat_auto", "DE SAISON", Sprites.ResolveHat("auto") != null ? "hat:" + Sprites.ResolveHat("auto") : "m_dress", 0); it.Slot = "hat"; it.Value = "auto"; l.Add(it);
            foreach (var k in spr.HatOrder)
            {
                if (k == "nightcap") continue;
                int p; if (!HatPrice.TryGetValue(k, out p)) p = 15;
                string n; spr.HatNames.TryGetValue(k, out n);
                string sn; if (!ShortNames.TryGetValue(k, out sn)) sn = Short(n ?? k);
                it = new ShopItem(3, "hat_" + k, sn, "hat:" + k, p); it.Slot = "hat"; it.Value = k; l.Add(it);
            }
            it = new ShopItem(3, "fit_none", "SANS TENUE", "gl:none", 0); it.Slot = "outfit"; it.Value = ""; l.Add(it);
            it = new ShopItem(3, "fit_tux", "SMOKING", "fit:tux", 30); it.Slot = "outfit"; it.Value = "tux"; l.Add(it);
            it = new ShopItem(3, "fit_overalls", "SALOPETTE", "fit:overalls", 22); it.Slot = "outfit"; it.Value = "overalls"; l.Add(it);
            it = new ShopItem(3, "fit_lei", "COLLIER FLEURS", "fit:lei", 15); it.Slot = "outfit"; it.Value = "lei"; l.Add(it);
            it = new ShopItem(3, "mask_none", "SANS MASQUE", "gl:none", 0); it.Slot = "mask"; it.Value = ""; l.Add(it);
            it = new ShopItem(3, "mask_hero", "MASQUE", "fit:mask", 15); it.Slot = "mask"; it.Value = "hero"; l.Add(it);
            string[][] scarves = { new[] { "red", "ROUGE" }, new[] { "blue", "BLEUE" }, new[] { "yellow", "JAUNE" }, new[] { "green", "VERTE" }, new[] { "stripe", "RAYÉE" } };
            it = new ShopItem(3, "sc_none", "SANS ÉCHARPE", "gl:none", 0); it.Slot = "scarf"; it.Value = ""; l.Add(it);
            foreach (var sc in scarves) { it = new ShopItem(3, "sc_" + sc[0], "ÉCHARPE " + sc[1], "scarf_" + sc[0], 15); it.Slot = "scarf"; it.Value = sc[0]; l.Add(it); }
            string[][] bows = { new[] { "pink", "ROSE" }, new[] { "red", "ROUGE" }, new[] { "blue", "BLEU" }, new[] { "yellow", "JAUNE" }, new[] { "violet", "VIOLET" } };
            it = new ShopItem(3, "bow_none", "SANS NOEUD", "gl:none", 0); it.Slot = "bow"; it.Value = ""; l.Add(it);
            foreach (var bw in bows) { it = new ShopItem(3, "bow_" + bw[0], "NOEUD " + bw[1], "bow_" + bw[0], 10); it.Slot = "bow"; it.Value = bw[0]; l.Add(it); }
            it = new ShopItem(3, "gl_none", "AUCUNE", "gl:none", 0); it.Slot = "glasses"; it.Value = ""; l.Add(it);
            it = new ShopItem(3, "gl_round", "RONDES", "gl:round", 12); it.Slot = "glasses"; it.Value = "round"; l.Add(it);
            it = new ShopItem(3, "gl_red", "ROUGES", "gl:red", 14); it.Slot = "glasses"; it.Value = "red"; l.Add(it);
            it = new ShopItem(3, "gl_sun", "SOLAIRES", "gl:sun", 18); it.Slot = "glasses"; it.Value = "sun"; l.Add(it);
            // shelf 4: her look (the first choice of each is free)
            for (int i = 0; i < Looks.SkinNames.Length; i++) { int c = Looks.Skin(i)[2]; it = new ShopItem(4, "st_skin_" + i, "PEAU " + Up(Looks.SkinNames[i]), "sw:" + c, i == 0 ? 0 : 15); it.Slot = "skin"; it.Value = i.ToString(); l.Add(it); }
            for (int i = 0; i < Looks.PatternNames.Length; i++) { it = new ShopItem(4, "st_pat_" + i, Up(Looks.PatternNames[i]), "pat:" + i, i == 0 ? 0 : 12); it.Slot = "pattern"; it.Value = i.ToString(); l.Add(it); }
            for (int i = 0; i < Looks.PatternColors.Length; i++) { int c = Looks.PatternColors[i] < 0 ? Looks.Skin(0)[1] : Looks.PatternColors[i]; it = new ShopItem(4, "st_pc_" + i, "MOTIF " + Up(Looks.PatternColorNames[i]), "sw:" + c, i == 0 ? 0 : 6); it.Slot = "patcolor"; it.Value = i.ToString(); l.Add(it); }
            for (int i = 0; i < Looks.EyeColors.Length; i++) { it = new ShopItem(4, "st_eye_" + i, "YEUX " + Up(Looks.EyeNames[i]), "sw:" + Looks.EyeColors[i][0], i == 0 ? 0 : 8); it.Slot = "eyes"; it.Value = i.ToString(); l.Add(it); }
            for (int i = 0; i < Looks.BellyColors.Length; i++) { it = new ShopItem(4, "st_belly_" + i, "VENTRE " + Up(Looks.BellyNames[i]), "sw:" + Looks.BellyColors[i][0], i == 0 ? 0 : 8); it.Slot = "belly"; it.Value = i.ToString(); l.Add(it); }
            // shelf 5: decorations (placed along the bottom of the screen; she stands behind them)
            it = new ShopItem(5, "deco_edit", "MODE DÉCO", "m_palette", 0); it.Slot = "decoedit"; l.Add(it);
            string[][] decos = { new[] { "grass", "HERBE", "6" }, new[] { "flowers", "FLEURS", "8" }, new[] { "mushred", "CHAMPIGNON", "6" }, new[] { "mushyellow", "PETIT CÈPE", "6" }, new[] { "pebbles", "CAILLOUX", "4" },
                                 new[] { "pouf_blue", "POUF BLEU", "30" }, new[] { "pouf_pink", "POUF ROSE", "30" }, new[] { "pouf_violet", "POUF VIOLET", "30" }, new[] { "pouf_yellow", "POUF JAUNE", "30" }, new[] { "pouf_green", "POUF VERT", "30" }, new[] { "pouf_red", "POUF ROUGE", "30" } };
            foreach (var d in decos) { it = new ShopItem(5, "deco_" + d[0], d[1], d[0].StartsWith("pouf") ? "pouf_" + d[0].Substring(5) : "deco_" + d[0], int.Parse(d[2])); it.Slot = "deco"; it.Value = d[0]; l.Add(it); }
            return l;
        }
        static string Up(string s) { return s.ToUpperInvariant().Replace("VERT ", "").Replace("TON ", ""); }
        static string Short(string n)
        {
            n = n.ToUpperInvariant().Replace("CHAPEAU DE ", "").Replace("CHAPEAU ", "").Replace("BONNET DE ", "BONNET ").Replace("CASQUETTE À ", "");
            return n.Length > 12 ? n.Substring(0, 12) : n;
        }
    }

    class PixelShop : Form
    {
        const int W = 236, H = 170, S = 3;
        FrogForm frog; List<ShopItem> items; int tab, page;
        long flashAt, shakeAt; string flashId, shakeId; Timer anim;
        Rectangle[] tabRects = new Rectangle[6]; List<KeyValuePair<Rectangle, ShopItem>> cards = new List<KeyValuePair<Rectangle, ShopItem>>();
        string openGroup;
        Rectangle prevRect, nextRect, closeRect = new Rectangle(W - 17, 6, 12, 12);
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, int wp, int lp);
        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; } }   // soft shadow
        static readonly Dictionary<char, string[]> PFont = new Dictionary<char, string[]> {
            { '0', new[] { ".###.", "#..##", "#.#.#", "#.#.#", "#.#.#", "##..#", ".###." } },
            { '1', new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." } },
            { '2', new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####" } },
            { '3', new[] { "####.", "....#", "....#", ".###.", "....#", "....#", "####." } },
            { '4', new[] { "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#." } },
            { '5', new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." } },
            { '6', new[] { ".###.", "#....", "#....", "####.", "#...#", "#...#", ".###." } },
            { '7', new[] { "#####", "....#", "...#.", "..#..", "..#..", "..#..", "..#.." } },
            { '8', new[] { ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###." } },
            { '9', new[] { ".###.", "#...#", "#...#", ".####", "....#", "....#", ".###." } },
            { 'A', new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" } },
            { 'B', new[] { "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####." } },
            { 'C', new[] { ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###." } },
            { 'D', new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." } },
            { 'E', new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" } },
            { 'F', new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#...." } },
            { 'G', new[] { ".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".####" } },
            { 'H', new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" } },
            { 'I', new[] { ".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###." } },
            { 'J', new[] { "..###", "...#.", "...#.", "...#.", "#..#.", "#..#.", ".##.." } },
            { 'K', new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" } },
            { 'L', new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" } },
            { 'M', new[] { "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#" } },
            { 'N', new[] { "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#" } },
            { 'O', new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." } },
            { 'P', new[] { "####.", "#...#", "#...#", "####.", "#....", "#....", "#...." } },
            { 'Q', new[] { ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#" } },
            { 'R', new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" } },
            { 'S', new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." } },
            { 'T', new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." } },
            { 'U', new[] { "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." } },
            { 'V', new[] { "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.." } },
            { 'W', new[] { "#...#", "#...#", "#...#", "#.#.#", "#.#.#", "##.##", "#...#" } },
            { 'X', new[] { "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#" } },
            { 'Y', new[] { "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.." } },
            { 'Z', new[] { "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####" } },
            { 'É', new[] { "..#..", "#####", "#....", "####.", "#....", "#....", "#####" } },
            { 'È', new[] { ".#...", "#####", "#....", "####.", "#....", "#....", "#####" } },
            { 'À', new[] { ".#...", "..#..", ".###.", "#...#", "#####", "#...#", "#...#" } },
            { 'Ê', new[] { ".#.#.", "#####", "#....", "####.", "#....", "#....", "#####" } },
            { 'Ç', new[] { ".###.", "#...#", "#....", "#....", "#...#", ".###.", "..#.." } },
            { ' ', new[] { ".....", ".....", ".....", ".....", ".....", ".....", "....." } },
            { '\'', new[] { "..#..", "..#..", ".....", ".....", ".....", ".....", "....." } },
            { ':', new[] { ".....", "..#..", ".....", ".....", ".....", "..#..", "....." } },
            { '.', new[] { ".....", ".....", ".....", ".....", ".....", ".....", "..#.." } },
            { '-', new[] { ".....", ".....", ".....", ".###.", ".....", ".....", "....." } },
            { '!', new[] { "..#..", "..#..", "..#..", "..#..", "..#..", ".....", "..#.." } },
            { '+', new[] { ".....", "..#..", "..#..", "#####", "..#..", "..#..", "....." } },
            { '<', new[] { "...#.", "..#..", ".#...", "#....", ".#...", "..#..", "...#." } },
            { '>', new[] { ".#...", "..#..", "...#.", "....#", "...#.", "..#..", ".#..." } },
            { '/', new[] { "....#", "....#", "...#.", "..#..", ".#...", "#....", "#...." } },
            { 'Ô', new[] { ".#.#.", ".###.", "#...#", "#...#", "#...#", "#...#", ".###." } },
        };

        public PixelShop(FrogForm f, int category)
        {
            frog = f; tab = Math.Max(0, Math.Min(5, category));
            items = Catalog.All(f.Spr);
            Text = "Boutique"; Icon = f.AppIcon;
            FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.CenterScreen; ShowInTaskbar = true; KeyPreview = true;
            ClientSize = new Size(W * S, H * S); DoubleBuffered = true; BackColor = Color.FromArgb(247, 241, 220);
            // the hat she already wears counts as bought
            if (Catalog.All(f.Spr).Exists(i => i.Slot == "hat" && i.Value == f.S.Hat && i.Price > 0)) f.PetData.Add("own:hat_" + f.S.Hat, f.PetData.Count("own:hat_" + f.S.Hat) > 0 ? 0 : 1);
            anim = new Timer { Interval = 40 }; anim.Tick += delegate { if (Program.NowMs() - Math.Max(flashAt, shakeAt) < 500) Invalidate(); };
            anim.Start();
        }
        public void ShowTab(int category) { tab = Math.Max(0, Math.Min(5, category)); page = 0; openGroup = null; ResetDraft(); Invalidate(); }
        protected override void OnFormClosed(FormClosedEventArgs e) { anim.Stop(); base.OnFormClosed(e); }

        // ------------------------------------------------------------ state of an item
        bool Owned(ShopItem it) { return !it.Consumable && (it.Price == 0 || frog.PetData.Count("own:" + it.Id) > 0 || (it.Slot != "tool" && Worn(it))); }
        bool Worn(ShopItem it)
        {
            var p = frog.PetData;
            switch (it.Slot)
            {
                case "hat": return frog.S.Hat == it.Value;
                case "glasses": return (p.Glasses ?? "") == it.Value;
                case "shower": return (p.ShowerHead ?? "") == it.Value;
                case "scarf": return (p.Scarf ?? "") == it.Value;
                case "bow": return (p.Bow ?? "") == it.Value;
                case "ballskin": return (p.BallSkin ?? "") == it.Value;
                case "ballsize": return p.BallSize.ToString() == it.Value;
                case "skin": return p.Skin.ToString() == it.Value;
                case "pattern": return p.Pattern.ToString() == it.Value;
                case "patcolor": return p.PatternColor.ToString() == it.Value;
                case "eyes": return p.Eyes.ToString() == it.Value;
                case "belly": return p.Belly.ToString() == it.Value;
                case "tool": return false;
                case "deco": case "decoedit": return false;
                case "outfit": return (p.Outfit ?? "") == it.Value;
                case "trampcolor": return (p.TrampColor ?? "") == it.Value;
                case "group": case "back": return false;
                case "mask": return (p.Mask ?? "") == it.Value;
            }
            return false;
        }
        void Pick(ShopItem it)
        {
            var p = frog.PetData; long now = Program.NowMs();
            if (it.Soon) { shakeId = it.Id; shakeAt = now; return; }
            if (it.Slot == "group") { openGroup = it.Value; page = 0; return; }
            if (it.Slot == "back") { openGroup = null; page = 0; return; }
            if (it.Consumable)
            {
                if (p.Buy(it.Id, it.Price)) { flashId = it.Id; flashAt = now; p.Save(); } else { shakeId = it.Id; shakeAt = now; }
                return;
            }
            if (it.Slot == "tool" && !Owned(it)) { if (p.Coins < it.Price) { shakeId = it.Id; shakeAt = now; return; } p.Coins -= it.Price; p.Add("own:" + it.Id, 1); p.Save(); flashId = it.Id; flashAt = now; return; }
            if (it.Slot == "toy")
            {   // the toys are offered: a click takes them out
                Close();
                if (it.Value == "ball") frog.PlayBall(); else if (it.Value == "tramp" && !frog.TrampolineOn) frog.ToggleTrampoline(); else if (it.Value == "hoop" && !frog.HoopOn) frog.ToggleHoop();
                return;
            }
            if (it.Slot == "tool" && Owned(it)) { Close(); if (it.Value == "jet") frog.StartJet(); else if (it.Value == "wand") frog.StartBubbles(); else if (it.Value == "frisbee") frog.PlayFrisbee(); return; }
            if (it.Slot == "decoedit") { Close(); frog.StartDecoEditing(); return; }
            if (it.Slot == "deco")
            {   // a spare one is placed, otherwise buy one more
                if (p.Count("own:" + it.Id) <= frog.DecoPlaced(it.Value)) { if (p.Coins < it.Price) { shakeId = it.Id; shakeAt = now; return; } p.Coins -= it.Price; p.Add("own:" + it.Id, 1); p.Save(); }
                Close(); frog.PlaceDeco(it.Value); return;
            }
            if (!Owned(it))
            {
                if (p.Coins < it.Price) { shakeId = it.Id; shakeAt = now; return; }
                p.Coins -= it.Price; p.Add("own:" + it.Id, 1);
            }
            // put it on at once
            switch (it.Slot)
            {
                case "hat": frog.S.Hat = it.Value; frog.S.Save(); break;
                case "glasses": p.Glasses = it.Value; break;
                case "shower": p.ShowerHead = it.Value; break;
                case "scarf": p.Scarf = it.Value; break;
                case "bow": p.Bow = it.Value; break;
                case "ballskin": p.BallSkin = it.Value; break;
                case "ballsize": p.BallSize = int.Parse(it.Value); break;
                case "skin": p.Skin = int.Parse(it.Value); break;
                case "pattern": p.Pattern = int.Parse(it.Value); break;
                case "patcolor": p.PatternColor = int.Parse(it.Value); break;
                case "eyes": p.Eyes = int.Parse(it.Value); break;
                case "belly": p.Belly = int.Parse(it.Value); break;
                case "outfit": p.Outfit = it.Value; break;
                case "mask": p.Mask = it.Value; break;
                case "trampcolor": p.TrampColor = it.Value; frog.Redraw(); frog.RedrawToys(); break;
            }
            p.Save(); flashId = it.Id; flashAt = now;
            if (it.Slot == "skin" || it.Slot == "pattern" || it.Slot == "patcolor" || it.Slot == "eyes" || it.Slot == "belly") frog.RefreshLook();
            if (it.Slot == "hat" || it.Slot == "glasses" || it.Slot == "scarf" || it.Slot == "bow" || it.Slot == "skin" || it.Slot == "pattern" || it.Slot == "patcolor" || it.Slot == "eyes" || it.Slot == "belly" || it.Slot == "outfit" || it.Slot == "mask") frog.Celebrate();
            foreach (var fr in FrogForm.All) fr.Redraw();
        }

        // ------------------------------------------------------------ fitting room (clothes and style): try first, then buy
        static readonly string[] FitHabits = { "hat", "glasses", "scarf", "bow", "outfit", "mask" };
        static readonly string[] FitHabitIcons = { "hat:straw", "gl:round", "scarf_red", "bow_pink", "fit:tux", "fit:mask" };
        static readonly string[] FitStyle = { "skin", "pattern", "patcolor", "eyes", "belly" };
        static readonly string[] FitStyleNames = { "PEAU", "MOTIF", "COULEUR", "YEUX", "VENTRE" };
        int fitSub, fitPage; Dictionary<string, string> draft = new Dictionary<string, string>();
        Rectangle[] subRects = new Rectangle[6]; Rectangle validRect, cancelRect, fPrevRect, fNextRect; List<KeyValuePair<Rectangle, ShopItem>> cells = new List<KeyValuePair<Rectangle, ShopItem>>();
        Bitmap preview; string previewKey;
        string Current(string slot)
        {
            var p = frog.PetData;
            switch (slot)
            {
                case "hat": return frog.S.Hat; case "glasses": return p.Glasses ?? ""; case "scarf": return p.Scarf ?? ""; case "bow": return p.Bow ?? "";
                case "outfit": return p.Outfit ?? ""; case "mask": return p.Mask ?? "";
                case "skin": return p.Skin.ToString(); case "pattern": return p.Pattern.ToString(); case "patcolor": return p.PatternColor.ToString(); case "eyes": return p.Eyes.ToString(); case "belly": return p.Belly.ToString();
            }
            return "";
        }
        void ResetDraft() { draft.Clear(); foreach (var s in FitHabits) draft[s] = Current(s); foreach (var s in FitStyle) draft[s] = Current(s); previewKey = null; }
        ShopItem ItemFor(string slot, string value) { return items.Find(i => i.Slot == slot && i.Value == value); }
        int DraftTotal() { int t = 0; foreach (var kv in draft) { var it = ItemFor(kv.Key, kv.Value); if (it != null && !Owned(it)) t += it.Price; } return t; }
        bool DraftChanged() { foreach (var kv in draft) if (kv.Value != Current(kv.Key)) return true; return false; }
        void Validate()
        {
            var p = frog.PetData; long now = Program.NowMs(); int total = DraftTotal();
            if (p.Coins < total) { shakeId = "total"; shakeAt = now; return; }
            p.Coins -= total;
            foreach (var kv in draft) { var it = ItemFor(kv.Key, kv.Value); if (it != null && !Owned(it)) p.Add("own:" + it.Id, 1); }
            frog.S.Hat = draft["hat"]; frog.S.Save();
            p.Glasses = draft["glasses"]; p.Scarf = draft["scarf"]; p.Bow = draft["bow"]; p.Outfit = draft["outfit"]; p.Mask = draft["mask"];
            p.Skin = int.Parse(draft["skin"]); p.Pattern = int.Parse(draft["pattern"]); p.PatternColor = int.Parse(draft["patcolor"]); p.Eyes = int.Parse(draft["eyes"]); p.Belly = int.Parse(draft["belly"]);
            p.Save(); frog.RefreshLook(); frog.Celebrate(); flashId = "total"; flashAt = now;
            foreach (var fr in FrogForm.All) fr.Redraw();
        }
        void PaintFitting(Pet p, long now)
        {
            if (draft.Count == 0) ResetDraft();
            bool style = tab == 4;
            // the little frog trying things on
            Box(6, 50, 84, 94, 0xFFFDF4, 0xC9BC8E, 3);
            var look = new Pet { Skin = int.Parse(draft["skin"]), Pattern = int.Parse(draft["pattern"]), PatternColor = int.Parse(draft["patcolor"]), Eyes = int.Parse(draft["eyes"]), Belly = int.Parse(draft["belly"]) };
            string key = string.Join(",", new List<string>(draft.Values).ToArray());
            if (key != previewKey) { if (preview != null) preview.Dispose(); preview = frog.TryOn(look, draft["hat"], draft["glasses"], draft["scarf"], draft["bow"], draft["outfit"], draft["mask"]); previewKey = key; }
            for (int y = 0; y < 45; y++) for (int x = 0; x < 40; x++) { var c = preview.GetPixel(x, y); if (c.A > 128) for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) Set(8 + x * 2 + a, 52 + y * 2 + b, c.ToArgb()); }
            // total and the two buttons
            int total = DraftTotal(); bool red = shakeId == "total" && now - shakeAt < 600;
            string tt = total.ToString();
            PText("TOTAL", 8, 147, 0x34332C, 0); PIcon("coin", 46, 150, 6, 6, false); PText(tt, 51, 147, red ? 0xD8343F : 0x34332C, 0);
            bool changed = DraftChanged();
            cancelRect = new Rectangle(4, 156, 44, 12); validRect = new Rectangle(49, 156, 44, 12);
            Box(cancelRect.X, cancelRect.Y, cancelRect.Width, cancelRect.Height, 0xE9E0BE, 0xC9BC8E, 2); PText("ANNULER", cancelRect.X + 1, cancelRect.Y + 3, 0x8A7E5A, 0);
            bool flash = flashId == "total" && now - flashAt < 400;
            Box(validRect.X, validRect.Y, validRect.Width, validRect.Height, changed ? (flash ? 0x4E9A3C : 0x7BC043) : 0xB9B39C, changed ? 0x4E9A3C : 0xA8A08A, 2);
            PText(total > 0 ? "ACHETER" : "VALIDER", validRect.X + (total > 0 ? 0 : 0) + 1, validRect.Y + 3, 0xFFFFFF, 0);
            // sub-shelves
            string[] slots = style ? FitStyle : FitHabits;
            for (int i = 0; i < 6; i++) subRects[i] = Rectangle.Empty;
            int sw = style ? 27 : 22;
            for (int i = 0; i < slots.Length; i++)
            {
                int x = 94 + i * sw; bool sel = i == fitSub; subRects[i] = new Rectangle(x, 50, sw - 1, 14);
                Box(x, 50, sw - 1, 14, sel ? 0xFFFDF4 : 0xE9E0BE, sel ? 0x7BC043 : 0xC9BC8E, 2);
                if (style) { string n = FitStyleNames[i].Substring(0, Math.Min(4, FitStyleNames[i].Length)); PText(n, x + (sw - 1 - TextW(n)) / 2, 54, sel ? 0x2F6B3A : 0x8A7E5A, 0); }
                else MiniIcon(FitHabitIcons[i], x + (sw - 1) / 2, 57, sw - 4, 11);
            }
            if (style) PText(FitStyleNames[Math.Min(fitSub, 4)], 94, 67, 0x2F6B3A, 0);
            // cells: 3 x 3
            string slot = slots[Math.Min(fitSub, slots.Length - 1)];
            var list = items.FindAll(i => i.Slot == slot && i.Cat == tab);
            int perPage = style ? 6 : 9, pages = Math.Max(1, (list.Count + perPage - 1) / perPage); fitPage = Math.Min(fitPage, pages - 1);
            cells.Clear();
            int top = style ? 76 : 66;
            for (int k = 0; k < perPage && fitPage * perPage + k < list.Count; k++)
            {
                var it = list[fitPage * perPage + k];
                int cx = 94 + (k % 3) * 46, cy = top + (k / 3) * 28;
                bool on = draft[slot] == it.Value, owned = Owned(it);
                cells.Add(new KeyValuePair<Rectangle, ShopItem>(new Rectangle(cx, cy, 44, 27), it));
                Box(cx, cy, 44, 27, on ? 0xEAF6DA : 0xFFFDF4, on ? 0x7BC043 : 0xC9BC8E, 3);
                MiniIcon(it.Icon, cx + 22, cy + 10, 40, 16);
                if (owned) { string ow = it.Price == 0 ? "OFFERT" : "À TOI"; PText(ow, cx + (44 - TextW(ow)) / 2, cy + 19, 0x4E9A3C, 0); }
                else { string pr = it.Price.ToString(); int w = 8 + TextW(pr); PIcon("coin", cx + 22 - w / 2 + 2, cy + 22, 6, 6, false); PText(pr, cx + 22 - w / 2 + 7, cy + 19, 0x34332C, 0); }
            }
            fPrevRect = Rectangle.Empty; fNextRect = Rectangle.Empty;
            if (pages > 1)
            {
                string pg = (fitPage + 1) + "/" + pages; PText(pg, 162 - TextW(pg) / 2, 157, 0x8A7E5A, 0);
                if (fitPage > 0) { fPrevRect = new Rectangle(130, 154, 14, 11); Box(130, 154, 14, 11, 0x7BC043, 0x4E9A3C, 2); PText("<", 134, 156, 0xFFFFFF, 0); }
                if (fitPage < pages - 1) { fNextRect = new Rectangle(180, 154, 14, 11); Box(180, 154, 14, 11, 0x7BC043, 0x4E9A3C, 2); PText(">", 184, 156, 0xFFFFFF, 0); }
            }
        }
        // an icon squeezed into a small cell
        void MiniIcon(string key, int cx, int cy, int maxW, int maxH)
        {
            if (key.StartsWith("sw:") || key.StartsWith("pat:")) { PIcon(key, cx, cy, maxW, maxH, false); return; }
            if (key.StartsWith("fit:"))
            {
                string k = key.Substring(4);
                using (var b = frog.OutfitPreview(k == "mask" ? "" : k, k == "mask" ? "hero" : ""))
                {   // half size, the interesting part
                    int y0 = k == "mask" ? 6 : 14;
                    for (int y = 0; y < maxH && y * 2 + y0 < 40; y++) for (int x = 0; x < Math.Min(maxW, 20); x++) { var c = b.GetPixel(x * 2, y0 + y * 2); if (c.A > 128) Set(cx - 10 + x, cy - maxH / 2 + y, c.ToArgb()); }
                }
                return;
            }
            Rectangle r = Rectangle.Empty; Bitmap sheet = frog.Spr.Over;
            if (key.StartsWith("hat:")) { if (!frog.Spr.Hats.TryGetValue(key.Substring(4), out r)) return; sheet = frog.Spr.HatSheet; }
            else if (key.StartsWith("gl:")) { PIcon(key, cx, cy, maxW, maxH, false); return; }
            else if (!frog.Spr.Overlays.TryGetValue(key, out r)) return;
            int step = r.Width > maxW || r.Height > maxH ? 2 : 1;
            for (int y = 0; y < r.Height; y += step) for (int x = 0; x < r.Width; x += step)
            {
                var c = sheet.GetPixel(r.X + x, r.Y + y); if (c.A < 128) continue;
                Set(cx - r.Width / step / 2 + x / step, cy - r.Height / step / 2 + y / step, c.ToArgb());
            }
        }
        bool ClickFitting(Point pt)
        {
            string[] slots = tab == 4 ? FitStyle : FitHabits;
            for (int i = 0; i < slots.Length; i++) if (subRects[i].Contains(pt)) { fitSub = i; fitPage = 0; return true; }
            if (fPrevRect.Contains(pt) && fitPage > 0) { fitPage--; return true; }
            if (fNextRect.Contains(pt)) { fitPage++; return true; }
            if (cancelRect.Contains(pt)) { ResetDraft(); return true; }
            if (validRect.Contains(pt)) { if (DraftChanged()) Validate(); return true; }
            foreach (var c in cells) if (c.Key.Contains(pt)) { draft[c.Value.Slot] = c.Value.Value; return true; }
            return false;
        }
        // ------------------------------------------------------------ mouse
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); base.OnKeyDown(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {   // drag the window by its green header
            var pt = new Point(e.X / S, e.Y / S);
            if (e.Button == MouseButtons.Left && pt.Y < 22 && !closeRect.Contains(pt)) { ReleaseCapture(); SendMessage(Handle, 0xA1, 2, 0); }
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            var pt = new Point(e.X / S, e.Y / S);
            if (closeRect.Contains(pt)) { Close(); return; }
            for (int i = 0; i < 6; i++) if (tabRects[i].Contains(pt)) { tab = i; page = 0; openGroup = null; fitSub = 0; fitPage = 0; Invalidate(); return; }
            if ((tab == 3 || tab == 4) && ClickFitting(pt)) { Invalidate(); return; }
            if (prevRect.Contains(pt) && page > 0) { page--; Invalidate(); return; }
            if (nextRect.Contains(pt)) { page++; Invalidate(); return; }
            foreach (var c in cards) if (c.Key.Contains(pt)) { Pick(c.Value); Invalidate(); return; }
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            var pt = new Point(e.X / S, e.Y / S); bool hand = prevRect.Contains(pt) || nextRect.Contains(pt) || closeRect.Contains(pt);
            foreach (var r in tabRects) if (r.Contains(pt)) hand = true;
            foreach (var c in cards) if (c.Key.Contains(pt)) hand = true;
            Cursor = hand ? Cursors.Hand : Cursors.Default;
        }

        // ------------------------------------------------------------ drawing (1 pixel = S screen pixels)
        int[] px; int pw, ph;
        void Set(int x, int y, int c) { if (x >= 0 && y >= 0 && x < pw && y < ph) px[y * pw + x] = c; }
        static int Rgb(int c) { return unchecked((int)0xFF000000) | c; }
        void Box(int x, int y, int w, int h, int fill, int line, int r)
        {
            for (int yy = y; yy < y + h; yy++) for (int xx = x; xx < x + w; xx++)
            {
                int cx = xx < x + r ? x + r : xx >= x + w - r ? x + w - r - 1 : xx, cy = yy < y + r ? y + r : yy >= y + h - r ? y + h - r - 1 : yy;
                double d = Math.Sqrt((xx - cx) * (xx - cx) + (yy - cy) * (yy - cy)); if (d > r + 0.3) continue;
                bool edge = xx == x || yy == y || xx == x + w - 1 || yy == y + h - 1 || d > r - 0.7;
                Set(xx, yy, Rgb(edge ? line : fill));
            }
        }
        int PText(string s, int x, int y, int color, int shadow)
        {
            foreach (char ch0 in s.ToUpperInvariant())
            {
                char ch = ch0 == 'Ë' ? 'E' : ch0 == 'Î' ? 'I' : ch0 == 'Û' || ch0 == 'Ù' ? 'U' : ch0 == 'Â' ? 'A' : ch0;
                string[] gl; if (!PFont.TryGetValue(ch, out gl)) gl = PFont[' '];
                for (int dy = 0; dy < 7; dy++) for (int dx = 0; dx < 5; dx++) if (gl[dy][dx] == '#')
                {
                    if (shadow != 0) Set(x + dx + 1, y + dy + 1, Rgb(shadow));
                    Set(x + dx, y + dy, Rgb(color));
                }
                x += 6;
            }
            return x;
        }
        static int TextW(string s) { return s.Length * 6 - 1; }
        // an overlay sprite copied pixel by pixel (optionally twice as big)
        void Sprite(Bitmap sheet, Rectangle r, int x, int y, int z, bool dim)
        {
            for (int yy = 0; yy < r.Height; yy++) for (int xx = 0; xx < r.Width; xx++)
            {
                var c = sheet.GetPixel(r.X + xx, r.Y + yy); if (c.A < 128) continue;
                int v = c.ToArgb() & 0xFFFFFF;
                if (dim) { int g = ((v >> 16 & 255) + (v >> 8 & 255) + (v & 255)) / 3; g = 150 + g / 3; v = (g << 16) | (g << 8) | g; }
                for (int a = 0; a < z; a++) for (int b = 0; b < z; b++) Set(x + xx * z + a, y + yy * z + b, Rgb(v));
            }
        }
        void PIcon(string key, int cx, int cy, int maxW, int maxH, bool dim)
        {
            var spr = frog.Spr; Rectangle r;
            if (key.StartsWith("hat:")) { if (spr.Hats.TryGetValue(key.Substring(4), out r)) Sprite(spr.HatSheet, r, cx - r.Width / 2, cy - r.Height / 2, 1, dim); return; }
            if (key.StartsWith("gl:")) { Glasses(key.Substring(3), cx, cy, dim); return; }
            if (key.StartsWith("fit:"))
            {   // a small picture of her wearing it
                string k = key.Substring(4);
                using (var b = frog.OutfitPreview(k == "mask" ? "" : k, k == "mask" ? "hero" : "")) { int y0 = k == "mask" ? 5 : 14; for (int y = 0; y < 22; y++) for (int x = 4; x < 36; x++) { var c = b.GetPixel(x, y0 + y); if (c.A > 128) Set(cx - 16 + x - 4, cy - 11 + y, c.ToArgb()); } }
                return;
            }
            if (key.StartsWith("sw:")) { Swatch(int.Parse(key.Substring(3)), -1, cx, cy); return; }
            if (key.StartsWith("pat:")) { Swatch(Looks.Skin(0)[2], int.Parse(key.Substring(4)), cx, cy); return; }
            if (key.StartsWith("size:")) { int k = int.Parse(key.Substring(5)); Rectangle br = frog.Spr.Overlays["ball"]; Sprite(frog.Spr.Over, br, cx - br.Width * (k == 2 ? 2 : 1) / 2, cy - br.Height * (k == 2 ? 2 : 1) / 2 + (k == 0 ? 2 : 0), k == 2 ? 2 : 1, false); return; }
            if (!spr.Overlays.TryGetValue(key, out r)) return;
            int z = r.Width * 2 <= maxW && r.Height * 2 <= maxH ? 2 : 1;
            Sprite(spr.Over, r, cx - r.Width * z / 2, cy - r.Height * z / 2, z, dim);
        }
        // a round colour sample (and the pattern on it)
        void Swatch(int color, int pattern, int cx, int cy)
        {
            for (int y = -9; y <= 9; y++) for (int x = -9; x <= 9; x++)
            {
                double d = Math.Sqrt((x + 0.5) * (x + 0.5) + (y + 0.5) * (y + 0.5)); if (d > 9) continue;
                int c = d > 8 ? 0x0E0D15 : color;
                if (d <= 8 && pattern > 0 && Looks.InPattern(pattern, x + 20, y + 22)) c = 0x2F6B3A;
                if (d <= 8 && x < -2 && y < -2 && d > 5 && d < 6.5) c = 0xFFFFFF;
                Set(cx + x, cy + y, Rgb(c));
            }
        }
        void Glasses(string kind, int cx, int cy, bool dim)
        {
            if (kind == "none") { PText("X", cx - 2, cy - 3, 0xB0A890, 0); return; }
            int frame = kind == "red" ? 0xD8343F : 0x0E0D15, lens = kind == "sun" ? 0x2A2A33 : 0xBFE6F7;
            if (dim) { frame = 0xA8A08A; lens = 0xD9D4C4; }
            foreach (int ex in new[] { cx - 7, cx + 7 })
                for (int y = -6; y <= 6; y++) for (int x = -6; x <= 6; x++)
                {
                    double d = Math.Sqrt((x + 0.5) * (x + 0.5) + (y + 0.5) * (y + 0.5));
                    if (d >= 4.3 && d < 5.5) Set(ex + x, cy + y, Rgb(frame)); else if (d < 4.3 && (kind == "sun" || (x + y) % 4 == 0 && y < 0)) Set(ex + x, cy + y, Rgb(lens));
                }
            for (int x = cx - 2; x <= cx + 1; x++) Set(x, cy - 1, Rgb(frame));
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            pw = W; ph = H; px = new int[W * H];
            var p = frog.PetData; long now = Program.NowMs();
            Box(0, 0, W, H, 0xF7F1DC, 0x2F6B3A, 4);
            Box(2, 2, W - 4, 20, 0x7BC043, 0x7BC043, 3);
            for (int x = 3; x < W - 3; x++) Set(x, 21, Rgb(0x4E9A3C));
            // her face, the title, her coins
            { var src = frog.Spr.FrameRect("happy_0"); var sheet = frog.Spr.Sheets[0]; for (int y = 6; y < 24; y++) for (int x = 4; x < 36; x++) { var c = sheet.GetPixel(src.X + x, src.Y + y); if (c.A > 128) Set(x - 1, y - 3, c.ToArgb()); } }
            PText("BOUTIQUE", 40, 8, 0xFFFFFF, 0x2F6B3A);
            string coins = p.Coins.ToString();
            PIcon("coin", W - 30 - TextW(coins) - 8, 11, 10, 10, false); PText(coins, W - 28 - TextW(coins), 8, 0xFFFFFF, 0x2F6B3A);
            Box(closeRect.X, closeRect.Y, closeRect.Width, closeRect.Height, 0xE0574A, 0xAE2B32, 2); PText("X", closeRect.X + 4, closeRect.Y + 3, 0xFFFFFF, 0);
            // shelves
            for (int i = 0; i < 6; i++)
            {
                int x = 6 + i * 38; bool sel = i == tab; tabRects[i] = new Rectangle(x, 25, 37, 22);
                Box(x, 25, 37, 22, sel ? 0xFFFDF4 : 0xE9E0BE, sel ? 0x7BC043 : 0xC9BC8E, 2);
                PIcon(Catalog.CatIcons[i], x + 18, 31, 20, 10, false);
                PText(Catalog.Cats[i], x + (37 - TextW(Catalog.Cats[i])) / 2, 38, sel ? 0x2F6B3A : 0x8A7E5A, 0);
            }
            if (tab == 3 || tab == 4) PaintFitting(p, now); else PaintCards(p, now);
            Blit(e);
        }
        void PaintCards(Pet p, long now)
        {
            // cards (6 per page); a group (balls, trampolines) opens its own list
            var list = openGroup == null ? items.FindAll(i => i.Cat == tab && i.Group == null) : items.FindAll(i => i.Group == openGroup);
            if (openGroup != null) { var back = new ShopItem(tab, "back", "RETOUR", "m_back", 0); back.Slot = "back"; list.Insert(0, back); }
            int pages = Math.Max(1, (list.Count + 5) / 6); page = Math.Min(page, pages - 1);
            cards.Clear();
            for (int k = 0; k < 6 && page * 6 + k < list.Count; k++)
            {
                var it = list[page * 6 + k];
                int cx = 6 + (k % 3) * 76, cy = 52 + (k / 3) * 50;
                if (it.Id == shakeId && now - shakeAt < 400) cx += (int)(Math.Sin((now - shakeAt) / 25.0) * 2);
                bool worn = Worn(it), owned = Owned(it), flash = it.Id == flashId && now - flashAt < 350;
                cards.Add(new KeyValuePair<Rectangle, ShopItem>(new Rectangle(cx, cy, 72, 46), it));
                Box(cx, cy, 72, 46, flash ? 0xDDF3C4 : worn ? 0xEAF6DA : 0xFFFDF4, worn ? 0x7BC043 : 0xC9BC8E, 3);
                PIcon(it.Icon, cx + 36, cy + 13, 40, 22, it.Soon);
                string name = it.Name.Length > 11 ? it.Name.Substring(0, 11) : it.Name;
                PText(name, cx + (72 - TextW(name)) / 2, cy + 26, it.Soon ? 0xA8A08A : 0x34332C, 0);
                if (it.Soon) { Box(cx + 14, cy + 35, 44, 9, 0xE9E0BE, 0xE9E0BE, 2); PText("BIENTÔT", cx + 15, cy + 36, 0x8A7E5A, 0); }
                else if (it.Slot == "group") { Box(cx + 14, cy + 35, 44, 9, 0x6EC1F0, 0x6EC1F0, 2); PText("CHOISIR", cx + 15, cy + 36, 0xFFFFFF, 0); }
                else if (it.Slot == "back") { }
                else if (worn) { Box(cx + 17, cy + 35, 38, 9, 0x7BC043, 0x7BC043, 2); PText("PORTÉ", cx + 21, cy + 36, 0xFFFFFF, 0); }
                else if (it.Slot == "decoedit") { Box(cx + 10, cy + 35, 52, 9, 0x6EC1F0, 0x6EC1F0, 2); PText("ARRANGER", cx + 13, cy + 36, 0xFFFFFF, 0); }
                else if (it.Slot == "deco" && p.Count("own:" + it.Id) > frog.DecoPlaced(it.Value)) { Box(cx + 14, cy + 35, 44, 9, 0x6EC1F0, 0x6EC1F0, 2); PText("PLACER", cx + 18, cy + 36, 0xFFFFFF, 0); }
                else if (it.Slot == "tool" && owned) { Box(cx + 10, cy + 35, 52, 9, 0x6EC1F0, 0x6EC1F0, 2); PText("UTILISER", cx + 13, cy + 36, 0xFFFFFF, 0); }
                else if (it.Slot == "toy") { Box(cx + 14, cy + 35, 44, 9, 0x6EC1F0, 0x6EC1F0, 2); PText("SORTIR", cx + 18, cy + 36, 0xFFFFFF, 0); }
                else if (owned) { Box(cx + 14, cy + 35, 44, 9, 0xC9BC8E, 0xC9BC8E, 2); PText("PORTER", cx + 18, cy + 36, 0xFFFFFF, 0); }
                else
                {
                    bool poor = p.Coins < it.Price, red = poor && it.Id == shakeId && now - shakeAt < 600;
                    string pr = it.Price.ToString(); int bw = 14 + TextW(pr);
                    Box(cx + 36 - bw / 2 - 2, cy + 35, bw + 4, 9, red ? 0xD8343F : poor ? 0xB9B39C : 0x7BC043, red ? 0xAE2B32 : poor ? 0xA8A08A : 0x4E9A3C, 2);
                    PIcon("coin", cx + 36 - bw / 2 + 4, cy + 39, 6, 6, false); PText(pr, cx + 36 - bw / 2 + 9, cy + 36, 0xFFFFFF, 0);
                    if (it.Consumable) { string n = "X" + p.Count(it.Id); PText(n, cx + 70 - TextW(n), cy + 3, 0x8A7E5A, 0); }
                }
            }
            // pages
            prevRect = Rectangle.Empty; nextRect = Rectangle.Empty;
            if (pages > 1)
            {
                string pg = (page + 1) + " / " + pages;
                PText(pg, W / 2 - TextW(pg) / 2, 156, 0x8A7E5A, 0);
                if (page > 0) { prevRect = new Rectangle(W / 2 - 40, 154, 14, 11); Box(prevRect.X, prevRect.Y, 14, 11, 0x7BC043, 0x4E9A3C, 2); PText("<", prevRect.X + 4, prevRect.Y + 2, 0xFFFFFF, 0); }
                if (page < pages - 1) { nextRect = new Rectangle(W / 2 + 26, 154, 14, 11); Box(nextRect.X, nextRect.Y, 14, 11, 0x7BC043, 0x4E9A3C, 2); PText(">", nextRect.X + 4, nextRect.Y + 2, 0xFFFFFF, 0); }
            }
        }
        void Blit(PaintEventArgs e)
        {
            using (var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            {
                var bd = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                for (int i = 0; i < px.Length; i++) if (px[i] == 0) px[i] = Rgb(0xF4F1EA);
                Marshal.Copy(px, 0, bd.Scan0, px.Length); bmp.UnlockBits(bd);
                var g = e.Graphics; g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(bmp, new Rectangle(0, 0, W * S, H * S));
            }
        }
    }
}
