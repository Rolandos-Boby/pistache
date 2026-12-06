// Shared base of the pixel-art windows (shop, Pistache's book…): everything drawn at 1 pixel = 3 screen pixels,
// with a pixel font, no Windows frame (our own close and minimize buttons), dragged by the header.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Pistache
{
    class PixelBase : Form
    {
        protected readonly int S = 3;               // screen pixels per pixel (the tasks bubble is smaller: 2)
        protected FrogForm frog;
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, int wp, int lp);
        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; } }   // soft shadow
        public PixelBase() { }
        public PixelBase(FrogForm f, int w, int h) : this(f, w, h, 3) { }
        public PixelBase(FrogForm f, int w, int h, int scale)
        {
            S = scale; frog = f; Icon = f.AppIcon; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.CenterScreen; ShowInTaskbar = true; KeyPreview = true;
            ClientSize = new Size(w * S, h * S); DoubleBuffered = true; BackColor = Color.FromArgb(247, 241, 220); pw = w; ph = h;
        }
        protected void DragWindow() { ReleaseCapture(); SendMessage(Handle, 0xA1, 2, 0); }
        protected void HeaderButtons(Rectangle close, Rectangle min)
        {
            Box(min.X, min.Y, min.Width, min.Height, 0x9BD36A, 0x4E9A3C, 2); for (int x = min.X + 3; x < min.Right - 3; x++) { Set(x, min.Y + 8, Rgb(0xFFFFFF)); Set(x, min.Y + 9, Rgb(0xFFFFFF)); }
            Box(close.X, close.Y, close.Width, close.Height, 0xE0574A, 0xAE2B32, 2); PText("X", close.X + 4, close.Y + 3, 0xFFFFFF, 0);
        }
        // green header with her face and a title
        protected void Header(string title)
        {
            Box(0, 0, pw, ph, 0xF7F1DC, 0x2F6B3A, 4);
            Box(2, 2, pw - 4, 20, 0x7BC043, 0x7BC043, 3);
            for (int x = 3; x < pw - 3; x++) Set(x, 21, Rgb(0x4E9A3C));
            var src = frog.Spr.FrameRect("happy_0"); var sheet = frog.Spr.Sheets[0];
            for (int y = 6; y < 24; y++) for (int x = 4; x < 36; x++) { var c = sheet.GetPixel(src.X + x, src.Y + y); if (c.A > 128) Set(x - 1, y - 3, c.ToArgb()); }
            PText(title, 40, 8, 0xFFFFFF, 0x2F6B3A);
        }
        protected void Bar(int x, int y, int w, int h, double v, int color)
        {
            Box(x, y, w, h, 0xE8E2CC, 0xC9BC8E, 2);
            int fw = (int)Math.Round((w - 2) * Math.Max(0, Math.Min(1, v / 100.0)));
            if (fw > 1) Box(x + 1, y + 1, fw, h - 2, color, color, 1);
        }
        protected static readonly Dictionary<char, string[]> PFont = new Dictionary<char, string[]> {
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
            { '—', new[] { ".....", ".....", ".....", "#####", ".....", ".....", "....." } },
            { '€', new[] { "..###", ".#...", "####.", ".#...", "####.", ".#...", "..###" } },
            { '…', new[] { ".....", ".....", ".....", ".....", ".....", ".....", "#.#.#" } },
            { 'Œ', new[] { ".####", "#.#..", "#.#..", "#.###", "#.#..", "#.#..", ".####" } },
            { '°', new[] { ".##..", "#..#.", ".##..", ".....", ".....", ".....", "....." } },
            { '→', new[] { ".....", "...#.", "....#", "#####", "....#", "...#.", "....." } },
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
            { ',', new[] { ".....", ".....", ".....", ".....", "..#..", "..#..", ".#..." } },
            { '(', new[] { "...#.", "..#..", ".#...", ".#...", ".#...", "..#..", "...#." } },
            { ')', new[] { ".#...", "..#..", "...#.", "...#.", "...#.", "..#..", ".#..." } },
            { '!', new[] { "..#..", "..#..", "..#..", "..#..", "..#..", ".....", "..#.." } },
            { '+', new[] { ".....", "..#..", "..#..", "#####", "..#..", "..#..", "....." } },
            { '<', new[] { "...#.", "..#..", ".#...", "#....", ".#...", "..#..", "...#." } },
            { '>', new[] { ".#...", "..#..", "...#.", "....#", "...#.", "..#..", ".#..." } },
            { '%', new[] { "##..#", "##..#", "...#.", "..#..", ".#...", "#..##", "#..##" } },
            { '?', new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#.." } },
            { '/', new[] { "....#", "....#", "...#.", "..#..", ".#...", "#....", "#...." } },
            { 'Ô', new[] { ".#.#.", ".###.", "#...#", "#...#", "#...#", "#...#", ".###." } },
            // special characters (board 8): @ # & * = _ " ; [ ] { } | \ $ £ ~ ^ ² « »
            { '@', new[] { ".###.", "#...#", "#.###", "#.#.#", "#.###", "#....", ".####" } },
            { '#', new[] { ".#.#.", ".#.#.", "#####", ".#.#.", "#####", ".#.#.", ".#.#." } },
            { '&', new[] { ".##..", "#..#.", "#.#..", ".#...", "#.#.#", "#..#.", ".##.#" } },
            { '*', new[] { ".....", "#.#.#", ".###.", "#####", ".###.", "#.#.#", "....." } },
            { '=', new[] { ".....", ".....", "#####", ".....", "#####", ".....", "....." } },
            { '_', new[] { ".....", ".....", ".....", ".....", ".....", ".....", "#####" } },
            { '"', new[] { ".#.#.", ".#.#.", ".....", ".....", ".....", ".....", "....." } },
            { ';', new[] { ".....", "..#..", ".....", ".....", "..#..", "..#..", ".#..." } },
            { '[', new[] { ".##..", ".#...", ".#...", ".#...", ".#...", ".#...", ".##.." } },
            { ']', new[] { "..##.", "...#.", "...#.", "...#.", "...#.", "...#.", "..##." } },
            { '{', new[] { "..##.", "..#..", "..#..", ".#...", "..#..", "..#..", "..##." } },
            { '}', new[] { ".##..", "..#..", "..#..", "...#.", "..#..", "..#..", ".##.." } },
            { '|', new[] { "..#..", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." } },
            { '\\', new[] { "#....", "#....", ".#...", "..#..", "...#.", "....#", "....#" } },
            { '$', new[] { "..#..", ".####", "#.#..", ".###.", "..#.#", "####.", "..#.." } },
            { '£', new[] { "..##.", ".#..#", ".#...", "###..", ".#...", ".#...", "#####" } },
            { '~', new[] { ".....", ".....", ".#..#", "#.##.", ".....", ".....", "....." } },
            { '^', new[] { "..#..", ".#.#.", "#...#", ".....", ".....", ".....", "....." } },
            { '²', new[] { ".##..", "...#.", "..#..", ".###.", ".....", ".....", "....." } },
            { '«', new[] { ".....", "..#.#", ".#.#.", "#.#..", ".#.#.", "..#.#", "....." } },
            { '»', new[] { ".....", "#.#..", ".#.#.", "..#.#", ".#.#.", "#.#..", "....." } },
            { '¥', new[] { "#...#", ".#.#.", "..#..", "#####", "..#..", "#####", "..#.." } },
            { '×', new[] { ".....", ".....", "#...#", ".#.#.", "..#..", ".#.#.", "#...#" } },
            // accented capitals
            { 'Â', new[] { "..#..", ".#.#.", ".###.", "#...#", "#####", "#...#", "#...#" } },
            { 'Ä', new[] { ".#.#.", ".....", ".###.", "#...#", "#####", "#...#", "#...#" } },
            { 'Á', new[] { "...#.", "..#..", ".###.", "#...#", "#####", "#...#", "#...#" } },
            { 'Ë', new[] { ".#.#.", "#####", "#....", "####.", "#....", "#....", "#####" } },
            { 'Î', new[] { "..#..", ".#.#.", ".###.", "..#..", "..#..", "..#..", ".###." } },
            { 'Ï', new[] { ".#.#.", ".....", ".###.", "..#..", "..#..", "..#..", ".###." } },
            { 'Í', new[] { "...#.", "..#..", ".###.", "..#..", "..#..", "..#..", ".###." } },
            { 'Ö', new[] { ".#.#.", ".....", ".###.", "#...#", "#...#", "#...#", ".###." } },
            { 'Ó', new[] { "...#.", "..#..", ".###.", "#...#", "#...#", "#...#", ".###." } },
            { 'Ü', new[] { ".#.#.", ".....", "#...#", "#...#", "#...#", "#...#", ".###." } },
            { 'Û', new[] { "..#..", ".#.#.", "#...#", "#...#", "#...#", "#...#", ".###." } },
            { 'Ù', new[] { ".#...", "..#..", "#...#", "#...#", "#...#", "#...#", ".###." } },
            { 'Ú', new[] { "...#.", "..#..", "#...#", "#...#", "#...#", "#...#", ".###." } },
            { 'Ñ', new[] { ".##.#", "#..#.", "#...#", "##..#", "#.#.#", "#..##", "#...#" } },
        };

        // lowercase letters (9 rows: they go a little above and below the capitals) for easy-to-read text
        protected static readonly Dictionary<char, string[]> LFont = new Dictionary<char, string[]> {
            { ',', new[] { ".....", ".....", ".....", ".....", ".....", "..#..", "..#..", ".#...", "....." } },
            { 'a', new[] { ".....", ".....", ".###.", "....#", ".####", "#...#", ".####", ".....", "....." } },
            { 'b', new[] { "#....", "#....", "####.", "#...#", "#...#", "#...#", "####.", ".....", "....." } },
            { 'c', new[] { ".....", ".....", ".###.", "#....", "#....", "#....", ".###.", ".....", "....." } },
            { 'd', new[] { "....#", "....#", ".####", "#...#", "#...#", "#...#", ".####", ".....", "....." } },
            { 'e', new[] { ".....", ".....", ".###.", "#...#", "#####", "#....", ".###.", ".....", "....." } },
            { 'f', new[] { "..##.", ".#...", "###..", ".#...", ".#...", ".#...", ".#...", ".....", "....." } },
            { 'g', new[] { ".....", ".....", ".####", "#...#", "#...#", "#...#", ".####", "....#", ".###." } },
            { 'h', new[] { "#....", "#....", "####.", "#...#", "#...#", "#...#", "#...#", ".....", "....." } },
            { 'i', new[] { "..#..", ".....", ".##..", "..#..", "..#..", "..#..", ".###.", ".....", "....." } },
            { 'j', new[] { "...#.", ".....", "..##.", "...#.", "...#.", "...#.", "...#.", "#..#.", ".##.." } },
            { 'k', new[] { "#....", "#....", "#..#.", "#.#..", "##...", "#.#..", "#..#.", ".....", "....." } },
            { 'l', new[] { ".##..", "..#..", "..#..", "..#..", "..#..", "..#..", ".###.", ".....", "....." } },
            { 'm', new[] { ".....", ".....", "##.#.", "#.#.#", "#.#.#", "#.#.#", "#...#", ".....", "....." } },
            { 'n', new[] { ".....", ".....", "####.", "#...#", "#...#", "#...#", "#...#", ".....", "....." } },
            { 'o', new[] { ".....", ".....", ".###.", "#...#", "#...#", "#...#", ".###.", ".....", "....." } },
            { 'p', new[] { ".....", ".....", "####.", "#...#", "#...#", "#...#", "####.", "#....", "#...." } },
            { 'q', new[] { ".....", ".....", ".####", "#...#", "#...#", "#...#", ".####", "....#", "....#" } },
            { 'r', new[] { ".....", ".....", "#.##.", "##..#", "#....", "#....", "#....", ".....", "....." } },
            { 's', new[] { ".....", ".....", ".####", "#....", ".###.", "....#", "####.", ".....", "....." } },
            { 't', new[] { ".#...", ".#...", "###..", ".#...", ".#...", ".#..#", "..##.", ".....", "....." } },
            { 'u', new[] { ".....", ".....", "#...#", "#...#", "#...#", "#..##", ".##.#", ".....", "....." } },
            { 'v', new[] { ".....", ".....", "#...#", "#...#", "#...#", ".#.#.", "..#..", ".....", "....." } },
            { 'w', new[] { ".....", ".....", "#...#", "#...#", "#.#.#", "#.#.#", ".#.#.", ".....", "....." } },
            { 'x', new[] { ".....", ".....", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", ".....", "....." } },
            { 'y', new[] { ".....", ".....", "#...#", "#...#", "#...#", "#...#", ".####", "....#", ".###." } },
            { 'z', new[] { ".....", ".....", "#####", "...#.", "..#..", ".#...", "#####", ".....", "....." } },
            { 'œ', new[] { ".....", ".....", ".#.#.", "#.#.#", "#.###", "#.#..", ".#.##", ".....", "....." } },
            { 'é', new[] { "...#.", "..#..", ".###.", "#...#", "#####", "#....", ".###.", ".....", "....." } },
            { 'è', new[] { ".#...", "..#..", ".###.", "#...#", "#####", "#....", ".###.", ".....", "....." } },
            { 'ê', new[] { "..#..", ".#.#.", ".###.", "#...#", "#####", "#....", ".###.", ".....", "....." } },
            { 'ë', new[] { ".....", ".#.#.", ".###.", "#...#", "#####", "#....", ".###.", ".....", "....." } },
            { 'à', new[] { ".#...", "..#..", ".###.", "....#", ".####", "#...#", ".####", ".....", "....." } },
            { 'â', new[] { "..#..", ".#.#.", ".###.", "....#", ".####", "#...#", ".####", ".....", "....." } },
            { 'ô', new[] { "..#..", ".#.#.", ".###.", "#...#", "#...#", "#...#", ".###.", ".....", "....." } },
            { 'û', new[] { "..#..", ".#.#.", "#...#", "#...#", "#...#", "#..##", ".##.#", ".....", "....." } },
            { 'ù', new[] { ".#...", "..#..", "#...#", "#...#", "#...#", "#..##", ".##.#", ".....", "....." } },
            { 'î', new[] { "..#..", ".#.#.", ".##..", "..#..", "..#..", "..#..", ".###.", ".....", "....." } },
            { 'ï', new[] { ".....", ".#.#.", ".##..", "..#..", "..#..", "..#..", ".###.", ".....", "....." } },
            { 'ç', new[] { ".....", ".....", ".###.", "#....", "#....", "#....", ".###.", "..#..", ".#..." } },
            { 'ü', new[] { ".....", ".#.#.", "#...#", "#...#", "#...#", "#..##", ".##.#", ".....", "....." } },
            { 'ú', new[] { "...#.", "..#..", "#...#", "#...#", "#...#", "#..##", ".##.#", ".....", "....." } },
            { 'ö', new[] { ".....", ".#.#.", ".###.", "#...#", "#...#", "#...#", ".###.", ".....", "....." } },
            { 'ó', new[] { "...#.", "..#..", ".###.", "#...#", "#...#", "#...#", ".###.", ".....", "....." } },
            { 'ò', new[] { ".#...", "..#..", ".###.", "#...#", "#...#", "#...#", ".###.", ".....", "....." } },
            { 'ä', new[] { ".....", ".#.#.", ".###.", "....#", ".####", "#...#", ".####", ".....", "....." } },
            { 'á', new[] { "...#.", "..#..", ".###.", "....#", ".####", "#...#", ".####", ".....", "....." } },
            { 'í', new[] { "...#.", "..#..", ".##..", "..#..", "..#..", "..#..", ".###.", ".....", "....." } },
            { 'ñ', new[] { ".##.#", "#..#.", "####.", "#...#", "#...#", "#...#", "#...#", ".....", "....." } },
        };
        // text in normal case (capitals + lowercase), much easier to read than all capitals; returns the end x
        // (proportional: each letter takes only its own width + 1 pixel, like a book font)
        internal static string[] GlyphM(char ch0)
        {
            string[] gl;
            if (LFont.TryGetValue(ch0, out gl)) return gl;
            char ch = char.ToUpperInvariant(ch0);
            ch = ch == '’' || ch == '‘' ? '\'' : ch == '“' || ch == '”' ? '"' : ch == '–' ? '-' : ch;
            if (!PFont.TryGetValue(ch, out gl)) gl = PFont[' '];
            return gl;
        }
        internal static void GlyphSpan(string[] gl, out int left, out int right)
        {
            left = 5; right = -1;
            foreach (var row in gl) for (int dx = 0; dx < 5; dx++) if (row[dx] == '#') { if (dx < left) left = dx; if (dx > right) right = dx; }
        }
        internal static int TextWM(string s)
        {
            int w = 0;
            foreach (char c in s) { int l, r; GlyphSpan(GlyphM(c), out l, out r); w += r < 0 ? 3 : r - l + 2; }
            return Math.Max(0, w - 1);
        }
        protected int PTextM(string s, int x, int y, int color, int shadow)
        {
            foreach (char ch0 in s)
            {
                var gl = GlyphM(ch0); int l, r; GlyphSpan(gl, out l, out r);
                if (r < 0) { x += 3; continue; }                     // space
                for (int dy = 0; dy < gl.Length; dy++) for (int dx = l; dx <= r; dx++) if (gl[dy][dx] == '#')
                {
                    if (shadow != 0) Set(x + dx - l + 1, y + dy + 1, Rgb(shadow));
                    Set(x + dx - l, y + dy, Rgb(color));
                }
                x += r - l + 2;
            }
            return x;
        }

        // ------------------------------------------------------------ drawing (1 pixel = S screen pixels)
        protected int[] px; protected int pw, ph;
        protected Rectangle clip = Rectangle.Empty;   // when set, nothing is drawn outside it (scrolling areas)
        // brings a window in front even when Pistache is not the active app (then lets other windows go above again)
        public static void Front(Form f) { f.TopMost = true; f.Show(); f.WindowState = FormWindowState.Normal; f.Activate(); var t = new Timer { Interval = 400 }; t.Tick += delegate { t.Stop(); t.Dispose(); if (!f.IsDisposed) f.TopMost = false; }; t.Start(); }
        protected int ox;                          // drawing origin (the tasks bubble draws its content beside its tail)
        protected void Set(int x, int y, int c) { if (!clip.IsEmpty && !clip.Contains(x, y)) return; x += ox; if (x >= 0 && y >= 0 && x < pw && y < ph) px[y * pw + x] = c; }
        // one of her pixel icons (from the overlay sheet), 1 icon pixel = 1 window pixel
        protected void Sprite(string key, int x, int y)
        {
            Rectangle r; if (frog == null || !frog.Spr.Overlays.TryGetValue(key, out r)) return;
            var sh = frog.Spr.Over;
            for (int yy = 0; yy < r.Height; yy++) for (int xx = 0; xx < r.Width; xx++) { var c = sh.GetPixel(r.X + xx, r.Y + yy); if (c.A > 128) Set(x + xx, y + yy, c.ToArgb()); }
        }
        protected Size SpriteSize(string key) { Rectangle r; return frog != null && frog.Spr.Overlays.TryGetValue(key, out r) ? r.Size : Size.Empty; }
        protected static int Rgb(int c) { return unchecked((int)0xFF000000) | c; }
        protected void Box(int x, int y, int w, int h, int fill, int line, int r)
        {
            for (int yy = y; yy < y + h; yy++) for (int xx = x; xx < x + w; xx++)
            {
                int cx = xx < x + r ? x + r : xx >= x + w - r ? x + w - r - 1 : xx, cy = yy < y + r ? y + r : yy >= y + h - r ? y + h - r - 1 : yy;
                double d = Math.Sqrt((xx - cx) * (xx - cx) + (yy - cy) * (yy - cy)); if (d > r + 0.3) continue;
                bool edge = xx == x || yy == y || xx == x + w - 1 || yy == y + h - 1 || d > r - 0.7;
                Set(xx, yy, Rgb(edge ? line : fill));
            }
        }
        protected int PText(string s, int x, int y, int color, int shadow)
        {
            foreach (char ch0 in s.ToUpperInvariant())
            {
                char ch = ch0 == '’' || ch0 == '‘' ? '\'' : ch0 == '“' || ch0 == '”' ? '"' : ch0 == '–' ? '-' : ch0;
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
        protected static int TextW(string s) { return s.Length * 6 - 1; }
        // an overlay sprite copied pixel by pixel (optionally twice as big)
        protected void Sprite(Bitmap sheet, Rectangle r, int x, int y, int z, bool dim)
        {
            for (int yy = 0; yy < r.Height; yy++) for (int xx = 0; xx < r.Width; xx++)
            {
                var c = sheet.GetPixel(r.X + xx, r.Y + yy); if (c.A < 128) continue;
                int v = c.ToArgb() & 0xFFFFFF;
                if (dim) { int g = ((v >> 16 & 255) + (v >> 8 & 255) + (v & 255)) / 3; g = 150 + g / 3; v = (g << 16) | (g << 8) | g; }
                for (int a = 0; a < z; a++) for (int b = 0; b < z; b++) Set(x + xx * z + a, y + yy * z + b, Rgb(v));
            }
        }
        protected void PIcon(string key, int cx, int cy, int maxW, int maxH, bool dim)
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
        protected void Swatch(int color, int pattern, int cx, int cy)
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
        protected void Glasses(string kind, int cx, int cy, bool dim)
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
        protected void Blit(PaintEventArgs e)
        {
            using (var bmp = new Bitmap(pw, ph, PixelFormat.Format32bppArgb))
            {
                var bd = bmp.LockBits(new Rectangle(0, 0, pw, ph), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                for (int i = 0; i < px.Length; i++) if (px[i] == 0) px[i] = Rgb(0xF4F1EA);
                Marshal.Copy(px, 0, bd.Scan0, px.Length); bmp.UnlockBits(bd);
                var g = e.Graphics; g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(bmp, new Rectangle(0, 0, pw * S, ph * S));
            }
        }
    }
}
