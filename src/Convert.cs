// Pistache — two small ring tools (0.20.0): change the case of the selected text, and convert a quantity
// (lengths, weights, volumes, speeds, temperatures, currencies). Currency rates: the ECB's, through frankfurter
// (nothing about you is sent: just "give me today's rates"), kept a day; offline, approximate built-in rates.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace Pistache
{
    static class TextTools
    {
        static readonly CultureInfo Fr = new CultureInfo("fr-FR");
        public static string Apply(string s, int mode)
        {
            switch (mode)
            {
                case 0: return s.ToUpper(Fr);
                case 1: return s.ToLower(Fr);
                case 2: return Fr.TextInfo.ToTitleCase(s.ToLower(Fr));
            }
            // sentence case: a capital at the start and after . ! ? …
            var sb = new StringBuilder(s.Length); bool up = true;
            foreach (char c in s.ToLower(Fr))
            {
                if (up && char.IsLetter(c)) { sb.Append(char.ToUpper(c, Fr)); up = false; }
                else { sb.Append(c); if (c == '.' || c == '!' || c == '?' || c == '…' || c == '\n') up = true; else if (char.IsLetterOrDigit(c)) up = false; }
            }
            return sb.ToString();
        }
        // copies the selection (Ctrl+C), changes it, pastes it back (Ctrl+V); the clipboard then gets back what it had
        public static void ChangeCase(FrogForm f, int mode)
        {
            string old = null;
            try { if (Clipboard.ContainsText()) old = Clipboard.GetText(); } catch { }
            ClipStore.Muted = true;
            try { Clipboard.Clear(); } catch { }
            Action restore = delegate { try { if (old != null) Clipboard.SetText(old); } catch { } FrogForm.Later(120, delegate { ClipStore.Muted = false; }); };
            KeyState.SendCtrl(0x43, delegate
            {
                FrogForm.Later(220, delegate
                {
                    string s = null; try { if (Clipboard.ContainsText()) s = Clipboard.GetText(); } catch { }
                    if (string.IsNullOrEmpty(s)) { restore(); f.Say("tool_case", "Sélectionne d'abord", "le texte à changer"); return; }
                    try { Clipboard.SetText(Apply(s, mode)); } catch { }
                    KeyState.SendCtrl(0x56, delegate { FrogForm.Later(900, restore); });
                });
            });
        }
    }

    // ------------------------------------------------------------------ units
    static class UnitConv
    {
        public class Unit { public string Key, Sym, Name, Cat; public double F; public string[] Alias; public string[] To; }
        static readonly List<Unit> All = new List<Unit>();
        static void U(string cat, string key, string sym, string name, double f, string alias, string to)
        { All.Add(new Unit { Cat = cat, Key = key, Sym = sym, Name = name, F = f, Alias = alias.Split('|'), To = to.Split('|') }); }
        static UnitConv()
        {
            U("len", "mm", "mm", "millimètres", 0.001, "mm|millimetre|millimetres|millimètre|millimètres", "cm|in");
            U("len", "cm", "cm", "centimètres", 0.01, "cm|centimetre|centimetres|centimètre|centimètres", "in|ft|m|mm");
            U("len", "m", "m", "mètres", 1, "m|metre|metres|mètre|mètres", "ft|in|cm|yd");
            U("len", "km", "km", "kilomètres", 1000, "km|kilometre|kilometres|kilomètre|kilomètres", "mi|m");
            U("len", "in", "in", "pouces", 0.0254, "in|inch|inches|pouce|pouces|\"", "cm|mm|ft");
            U("len", "ft", "ft", "pieds", 0.3048, "ft|foot|feet|pied|pieds|'", "m|cm|in");
            U("len", "yd", "yd", "yards", 0.9144, "yd|yard|yards", "m|ft");
            U("len", "mi", "mi", "miles", 1609.344, "mi|mile|miles", "km|m");
            U("w", "mg", "mg", "milligrammes", 1e-6, "mg|milligramme|milligrammes", "g");
            U("w", "g", "g", "grammes", 0.001, "g|gr|gramme|grammes", "oz|kg|lb");
            U("w", "kg", "kg", "kilos", 1, "kg|kilo|kilos|kilogramme|kilogrammes", "lb|g|oz");
            U("w", "t", "t", "tonnes", 1000, "t|tonne|tonnes", "kg|lb");
            U("w", "oz", "oz", "onces", 0.028349523125, "oz|once|onces|ounce|ounces", "g|lb");
            U("w", "lb", "lb", "livres", 0.45359237, "lb|lbs|livre|livres|pound|pounds", "kg|g|oz");
            U("vol", "ml", "ml", "millilitres", 0.001, "ml|millilitre|millilitres", "floz|cl|cup");
            U("vol", "cl", "cl", "centilitres", 0.01, "cl|centilitre|centilitres", "ml|floz");
            U("vol", "dl", "dl", "décilitres", 0.1, "dl|decilitre|décilitre|décilitres", "ml|cup");
            U("vol", "l", "l", "litres", 1, "l|litre|litres|liter|liters", "gal|ml|cup|floz");
            U("vol", "gal", "gal", "gallons US", 3.785411784, "gal|gallon|gallons", "l");
            U("vol", "floz", "fl oz", "onces liquides", 0.0295735295625, "floz|fl oz|fl.oz", "ml|cl");
            U("vol", "cup", "tasse", "tasses US", 0.2365882365, "cup|cups|tasse|tasses", "ml|l");
            U("spd", "kmh", "km/h", "km par heure", 1 / 3.6, "km/h|kmh|kph", "mph|m/s|kn");
            U("spd", "mph", "mph", "miles par heure", 0.44704, "mph", "km/h|m/s");
            U("spd", "ms", "m/s", "mètres par seconde", 1, "m/s", "km/h|mph");
            U("spd", "kn", "nœuds", "nœuds", 0.514444, "kn|noeud|noeuds|nœud|nœuds|knot|knots", "km/h|mph");
            U("temp", "c", "°C", "Celsius", 0, "°c|c|celsius|degres|degrés|°", "°f|k");
            U("temp", "f", "°F", "Fahrenheit", 0, "°f|f|fahrenheit", "°c|k");
            U("temp", "k", "K", "Kelvin", 0, "k|kelvin|kelvins", "°c|°f");
            U("cur", "EUR", "€", "euros", 1, "€|eur|euro|euros", "USD|GBP|CHF|CAD");
            U("cur", "USD", "$", "dollars US", 1, "$|usd|dollar|dollars|us$", "EUR|GBP|CAD|CHF");
            U("cur", "GBP", "£", "livres sterling", 1, "£|gbp|sterling", "EUR|USD|CHF");
            U("cur", "CHF", "CHF", "francs suisses", 1, "chf|franc|francs|francs suisses", "EUR|USD|GBP");
            U("cur", "CAD", "CAD", "dollars canadiens", 1, "cad|ca$", "EUR|USD");
            U("cur", "JPY", "¥", "yens", 1, "¥|jpy|yen|yens", "EUR|USD");
            U("cur", "CNY", "CNY", "yuans", 1, "cny|yuan|yuans|rmb", "EUR|USD");
            U("cur", "AUD", "AUD", "dollars australiens", 1, "aud|a$", "EUR|USD");
        }
        static Unit Find(string s)
        {
            s = s.Trim().ToLowerInvariant().Replace("°c", "°c");
            if (s.Length == 0) return null;
            foreach (var u in All) foreach (var a in u.Alias) if (a == s) return u;
            foreach (var u in All) if (u.Key.ToLowerInvariant() == s || u.Sym.ToLowerInvariant() == s) return u;
            return null;
        }
        static readonly Regex Rx = new Regex(@"^\s*([€$£¥])?\s*([-+]?\d[\d\s  ]*(?:[.,]\d+)?)\s*(.*?)\s*$");
        public class Result { public string Text, Name; }
        // "30 cm" → "11,81 in", "0,98 ft"… ; hint says what is missing when nothing can be computed
        public static List<Result> Convert(string input, out string hint)
        {
            var res = new List<Result>(); hint = null;
            var m = Rx.Match(input ?? "");
            if (!m.Success) { hint = input != null && input.Trim().Length > 0 ? "Écris un nombre et une unité" : "Ex : 30 cm, 20 €, 70 °F, 5 kg"; return res; }
            double v; string num = Regex.Replace(m.Groups[2].Value, @"[\s  ]", "").Replace(',', '.');
            if (!double.TryParse(num, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) { hint = "Écris un nombre et une unité"; return res; }
            string us = m.Groups[1].Value.Length > 0 ? m.Groups[1].Value : m.Groups[3].Value;
            var u = Find(us);
            if (u == null) { hint = us.Trim().Length == 0 ? "Ajoute une unité : cm, kg, °C, €…" : "Je ne connais pas « " + us.Trim() + " »"; return res; }
            foreach (var t0 in u.To)
            {
                var t = Find(t0); if (t == null || t == u) continue;
                double r;
                if (u.Cat == "temp") { double c = u.Key == "c" ? v : u.Key == "f" ? (v - 32) * 5 / 9 : v - 273.15; r = t.Key == "c" ? c : t.Key == "f" ? c * 9 / 5 + 32 : c + 273.15; }
                else if (u.Cat == "cur") { double a = Rates.PerEuro(u.Key), b = Rates.PerEuro(t.Key); if (a <= 0 || b <= 0) continue; r = v / a * b; }
                else r = v * u.F / t.F;
                string sym = t.Sym, txt = u.Cat == "cur" && (sym == "€" || sym == "$" || sym == "£" || sym == "¥") ? Num(r, true) + " " + sym : Num(r, u.Cat == "cur") + " " + sym;
                res.Add(new Result { Text = txt, Name = t.Name });
                if (res.Count >= 4) break;
            }
            if (u.Cat == "cur") hint = Rates.Note();
            return res;
        }
        public static string Num(double v, bool money)
        {
            var nf = (NumberFormatInfo)CultureInfo.GetCultureInfo("fr-FR").NumberFormat.Clone(); nf.NumberGroupSeparator = " ";
            double a = Math.Abs(v);
            string f = money ? "#,##0.00" : a >= 1000 ? "#,##0" : a >= 100 ? "0.#" : a >= 1 ? "0.##" : a >= 0.01 ? "0.###" : "0.#####";
            return v.ToString(f, nf);
        }
    }

    // ------------------------------------------------------------------ currency rates (per euro)
    static class Rates
    {
        static readonly Dictionary<string, double> Fallback = new Dictionary<string, double> { { "EUR", 1 }, { "USD", 1.08 }, { "GBP", 0.85 }, { "CHF", 0.95 }, { "CAD", 1.48 }, { "JPY", 162 }, { "CNY", 7.8 }, { "AUD", 1.65 } };
        static Dictionary<string, double> live; static string liveDate; static bool fetching;
        static string FilePath { get { return Path.Combine(Program.DataDir, "taux.txt"); } }
        public static double PerEuro(string code)
        {
            Load(); double r;
            if (live != null && live.TryGetValue(code, out r)) return r;
            return Fallback.TryGetValue(code, out r) ? r : 0;
        }
        public static string Note() { Load(); return live != null ? "Taux BCE du " + liveDate : "Taux approximatifs (hors ligne)"; }
        static bool loaded;
        static void Load()
        {
            if (loaded) return; loaded = true;
            try
            {
                if (!File.Exists(FilePath)) return;
                var lines = File.ReadAllLines(FilePath, Encoding.UTF8); if (lines.Length < 2) return;
                var d = new Dictionary<string, double> { { "EUR", 1 } };
                foreach (var kv in lines[1].Split(';')) { var p = kv.Split('='); double v; if (p.Length == 2 && double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) d[p[0]] = v; }
                live = d; liveDate = lines[0];
            }
            catch { }
        }
        // once a day at most, in the background; Ready is called on the UI thread when new rates came
        public static void Refresh(Action ready)
        {
            Load();
            try { if (live != null && File.Exists(FilePath) && (DateTime.Now - File.GetLastWriteTime(FilePath)).TotalHours < 12) return; } catch { }
            if (fetching) return; fetching = true;
            var ui = SynchronizationContext.Current;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                    string json = null;
                    foreach (var url in new[] { "https://api.frankfurter.dev/v1/latest?base=EUR", "https://api.frankfurter.app/latest?from=EUR" })
                    {
                        try { using (var wc = new WebClient()) { wc.Headers[HttpRequestHeader.UserAgent] = "Pistache"; json = wc.DownloadString(url); } if (json != null && json.Contains("\"rates\"")) break; } catch { json = null; }
                    }
                    if (json == null) return;
                    var d = new Dictionary<string, double> { { "EUR", 1 } };
                    foreach (Match m in Regex.Matches(json, "\"([A-Z]{3})\"\\s*:\\s*([0-9.]+)")) { double v; if (double.TryParse(m.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) d[m.Groups[1].Value] = v; }
                    var dm = Regex.Match(json, "\"date\"\\s*:\\s*\"(\\d{4})-(\\d{2})-(\\d{2})\"");
                    string date = dm.Success ? dm.Groups[3].Value + "/" + dm.Groups[2].Value + "/" + dm.Groups[1].Value : DateTime.Now.ToString("dd/MM/yyyy");
                    var sb = new StringBuilder(); foreach (var kv in d) { if (sb.Length > 0) sb.Append(';'); sb.Append(kv.Key).Append('=').Append(kv.Value.ToString(CultureInfo.InvariantCulture)); }
                    File.WriteAllText(FilePath, date + "\r\n" + sb + "\r\n", Encoding.UTF8);
                    live = d; liveDate = date;
                    if (ui != null && ready != null) ui.Post(delegate { ready(); }, null);
                }
                catch { }
                finally { fetching = false; }
            });
        }
    }

    // ------------------------------------------------------------------ the little converter window, next to the mouse
    class ConvertForm : PixelBase
    {
        static ConvertForm current;
        const int W = 184, H = 128;
        Rectangle closeRect = new Rectangle(W - 17, 6, 12, 12), minRect = new Rectangle(W - 31, 6, 12, 12);
        string input = ""; List<UnitConv.Result> results = new List<UnitConv.Result>(); string hint; int hover = -1, copied = -1; long copiedAt;
        System.Windows.Forms.Timer blink;
        public static void Open(FrogForm f, Point near)
        {
            if (current == null || current.IsDisposed) current = new ConvertForm(f);
            var wa = Screen.FromPoint(near).WorkingArea;
            current.StartPosition = FormStartPosition.Manual;
            current.Location = new Point(Math.Max(wa.Left + 4, Math.Min(wa.Right - current.Width - 4, near.X - current.Width / 2)), Math.Max(wa.Top + 4, Math.Min(wa.Bottom - current.Height - 4, near.Y - 40)));
            PixelBase.Front(current);
        }
        ConvertForm(FrogForm f) : base(f, W, H)
        {
            Text = "Pistache - Convertir";
            // what you just copied, when it looks like a quantity (nothing is read from the screen)
            try { if (Clipboard.ContainsText()) { string c = Clipboard.GetText().Trim(); if (c.Length > 0 && c.Length < 24) { string h; if (UnitConv.Convert(c, out h).Count > 0) input = c; } } } catch { }
            Compute();
            Rates.Refresh(delegate { if (!IsDisposed) { Compute(); Invalidate(); } });
            blink = new System.Windows.Forms.Timer { Interval = 500 }; blink.Tick += delegate { Invalidate(); }; blink.Start();
            FormClosed += delegate { blink.Stop(); blink.Dispose(); };
            Deactivate += delegate { FrogForm.Later(150, delegate { if (!IsDisposed && !ContainsFocus && Form.ActiveForm != this) Close(); }); };
        }
        void Compute() { results = UnitConv.Convert(input, out hint); }
        public static void DevInput(string s) { if (current != null && !current.IsDisposed) { current.input = s; current.Compute(); current.Invalidate(); } }
        void Copy(int i)
        {
            if (i < 0 || i >= results.Count) return;
            try { Clipboard.SetText(results[i].Text); } catch { }
            copied = i; copiedAt = Program.NowMs(); Invalidate();
            frog.Say("tool_convert", "Copié !", results[i].Text);
        }
        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            if (e.KeyChar == '\r') { Copy(0); e.Handled = true; return; }
            if (e.KeyChar >= ' ' && input.Length < 28) { input += e.KeyChar; Compute(); Invalidate(); }
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { Close(); return; }
            if (e.KeyCode == Keys.Back && input.Length > 0) { input = e.Control ? "" : input.Substring(0, input.Length - 1); Compute(); Invalidate(); }
            else if (e.Control && e.KeyCode == Keys.V) { try { input = (input + Clipboard.GetText().Replace("\r", "").Replace("\n", " ")).Trim(); if (input.Length > 28) input = input.Substring(0, 28); } catch { } Compute(); Invalidate(); e.SuppressKeyPress = true; }
        }
        Rectangle Row(int i) { return new Rectangle(6, 48 + i * 15, W - 12, 14); }
        protected override void OnPaint(PaintEventArgs e)
        {
            px = new int[pw * ph];
            Header("CONVERTIR");
            HeaderButtons(closeRect, minRect);
            int ink = 0x2B2340, soft = 0x7E7660, line = 0xC9BC8E, green = 0x4E9A3C;
            Box(6, 27, W - 12, 16, 0xFFFDF4, green, 2);
            int ex = PTextM(input.Length > 0 ? PixDraw.Fit(input, W - 22) : "", 11, 30, ink, 0);
            if (input.Length == 0) PTextM("30 cm, 20 €, 70 °F…", 11, 30, 0xB5AC92, 0);
            if ((Program.NowMs() / 500) % 2 == 0) for (int yy = 29; yy < 40; yy++) Set((input.Length > 0 ? ex : 10) + 1, yy, Rgb(ink));
            for (int i = 0; i < results.Count; i++)
            {
                var r = Row(i); bool cp = i == copied && Program.NowMs() - copiedAt < 1500;
                Box(r.X, r.Y, r.Width, r.Height, cp ? 0xE9F5DC : i == hover ? 0xFFFDF4 : 0xF7F1DC, cp || i == hover ? green : line, 2);
                PTextM("= " + results[i].Text, r.X + 4, r.Y + 3, ink, 0);
                string nm = cp ? "copié !" : results[i].Name; PTextM(nm, r.Right - 4 - TextWM(nm), r.Y + 3, cp ? green : 0xA39878, 0);
            }
            if (hint != null) PTextM(PixDraw.Fit(hint, W - 12), 7, results.Count > 0 ? H - 14 : 52, soft, 0);
            else if (results.Count > 0) PTextM("Clic : copier", 7, H - 14, 0xB5AC92, 0);
            Blit(e);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            var pt = new Point(e.X / S, e.Y / S);
            if (e.Button == MouseButtons.Left && pt.Y < 22 && !closeRect.Contains(pt) && !minRect.Contains(pt)) DragWindow();
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            var pt = new Point(e.X / S, e.Y / S); if (e.Button != MouseButtons.Left) return;
            if (closeRect.Contains(pt)) { Close(); return; }
            if (minRect.Contains(pt)) { WindowState = FormWindowState.Minimized; return; }
            for (int i = 0; i < results.Count; i++) if (Row(i).Contains(pt)) { Copy(i); return; }
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            var pt = new Point(e.X / S, e.Y / S); int h = -1;
            for (int i = 0; i < results.Count; i++) if (Row(i).Contains(pt)) h = i;
            Cursor = h >= 0 || closeRect.Contains(pt) || minRect.Contains(pt) ? Cursors.Hand : Cursors.Default;
            if (h != hover) { hover = h; Invalidate(); }
        }
    }
}
