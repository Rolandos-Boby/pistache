// Demander à Claude: one shortcut, a ring of your own requests around the mouse, the answer in a big bubble near her.
// What Claude gets is guessed: the selected text, a link, a file selected in the Explorer, or (nothing selected) a zone of the screen.
// Claude runs through Claude Code (claude -p, the user's own subscription); "Continuer" goes on in the same conversation.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Pistache
{
    partial class FrogForm
    {
        public bool AskBusy;                          // Claude is answering one of her requests: she thinks
        Action<Bitmap> shotFor;                       // a zone asked for Claude (not saved in her captures)
        public void StartShotFor(Action<Bitmap> cb)
        {
            if (IsCompanion) { var m = Main; if (m != null) m.StartShotFor(cb); return; }
            if (ToolBusy) return;
            shotFor = cb; StartShot(false);
            if (!ToolBusy) shotFor = null;
        }
        // the zone is taken: given to whoever asked for it (true), else a normal capture (false)
        bool ShotForSomeone(Rectangle screen, Bitmap crop)
        {
            if (shotFor == null) return false;
            var cb = shotFor; shotFor = null;
            ToolClosed();
            long now = Program.NowMs();
            toolMode = "flash"; toolSince = now; toolUntil = now + 900;
            new FlashForm(screen).Go();
            cb(crop);
            return true;
        }
    }

    static class Ask
    {
        public class Req { public string Icon = "ask_list", Name = "", Text = ""; public bool Replace; }
        public class Source
        {
            public string Kind = "none";            // text, link, file, image, none
            public string Text, Path; public string[] Files; public IntPtr Hwnd; public bool Selected;
            public string Label
            {
                get
                {
                    switch (Kind)
                    {
                        case "text": { int n = Words(Text); return "Texte : " + n + (n > 1 ? " mots" : " mot"); }
                        case "link": return "Lien : " + Host(Text);
                        case "file": return Files.Length > 1 ? Files.Length + " fichiers" : "Fichier : " + System.IO.Path.GetFileName(Files[0]);
                        case "image": return "Image : capture";
                    }
                    return "Rien : une zone";
                }
            }
        }
        public static readonly string[] Icons = { "ask_list", "ask_check", "sn_globe", "ask_bulb", "sn_mail", "sn_chat", "sn_pen", "sn_star", "sn_heart", "sn_case", "sn_user", "sn_pin" };
        static List<Req> items;
        public static List<Req> Items { get { if (items == null) Load(); return items; } }
        static string FilePath { get { return System.IO.Path.Combine(Program.DataDir, "demandes.txt"); } }
        static string Esc(string s) { return (s ?? "").Replace("\\", "\\\\").Replace("\r", "").Replace("\n", "\\n").Replace("|", "\\p"); }
        static string Unesc(string s)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\\' && i + 1 < s.Length) { char c = s[++i]; sb.Append(c == 'n' ? '\n' : c == 'p' ? '|' : c); }
                else sb.Append(s[i]);
            }
            return sb.ToString();
        }
        static void Load()
        {
            items = new List<Req>();
            try
            {
                if (File.Exists(FilePath))
                {
                    foreach (var line in File.ReadAllLines(FilePath, Encoding.UTF8))
                    {
                        var p = line.Split('|'); if (p.Length < 4) continue;
                        items.Add(new Req { Icon = p[0], Replace = p[1] == "r", Name = Unesc(p[2]), Text = Unesc(p[3]) });
                    }
                    return;
                }
            }
            catch { }
            // the first time: five requests to start with
            items.Add(new Req { Icon = "ask_list", Name = "Résumer", Text = "Résume ce contenu en 3 à 5 points courts." });
            items.Add(new Req { Icon = "ask_check", Name = "Corriger l'orthographe", Replace = true, Text = "Corrige l'orthographe, la grammaire et la ponctuation de ce texte. Garde exactement le même sens, le même ton et la même mise en forme." });
            items.Add(new Req { Icon = "sn_globe", Name = "Traduire en anglais", Replace = true, Text = "Traduis ce texte en anglais naturel." });
            items.Add(new Req { Icon = "ask_bulb", Name = "Expliquer simplement", Text = "Explique-moi ça simplement, comme à quelqu'un qui ne connaît pas le sujet, en quelques phrases." });
            items.Add(new Req { Icon = "sn_mail", Name = "Répondre poliment", Text = "Écris une réponse polie et chaleureuse à ce message, prête à envoyer." });
            Save();
        }
        public static void Save()
        {
            try
            {
                var sb = new StringBuilder();
                foreach (var q in Items) sb.Append(q.Icon).Append('|').Append(q.Replace ? 'r' : 'b').Append('|').Append(Esc(q.Name)).Append('|').Append(Esc(q.Text)).Append("\r\n");
                File.WriteAllText(FilePath, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        static int Words(string s) { return (s ?? "").Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length; }
        static string Host(string url)
        {
            try { var h = new Uri(url.StartsWith("www.") ? "http://" + url : url).Host; return h.StartsWith("www.") ? h.Substring(4) : h; }
            catch { return url; }
        }
        static bool IsUrl(string t)
        {
            if (t.IndexOfAny(new[] { ' ', '\n', '\r', '\t' }) >= 0 || t.Length > 2000) return false;
            return t.StartsWith("http://") || t.StartsWith("https://") || (t.StartsWith("www.") && t.IndexOf('.', 4) > 0);
        }
        // a terminal: Ctrl+C there would stop what is running, so nothing is copied
        static bool IsTerminal(IntPtr h)
        {
            var sb = new StringBuilder(128); Native.GetClassName(h, sb, 128); string c = sb.ToString();
            return c == "ConsoleWindowClass" || c == "CASCADIA_HOSTING_WINDOW_CLASS" || c == "mintty" || c == "PuTTY" || c.StartsWith("VirtualConsoleClass");
        }
        public static string SaveImage(Image im, string name)
        {
            try
            {
                string dir = ClaudeCli.WorkDir;
                foreach (var old in Directory.GetFiles(dir, "*.png")) try { if (File.GetLastWriteTime(old) < DateTime.Now.AddDays(-2)) File.Delete(old); } catch { }
                string path = System.IO.Path.Combine(dir, name + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png");
                im.Save(path, ImageFormat.Png);
                return path;
            }
            catch (Exception e) { Program.Log("ask image: " + e.Message); return null; }
        }

        // what you show her: copies the selection (Ctrl+C) and looks at what came; the clipboard then gets back what it had
        public static void Detect(Action<Source> done)
        {
            var src = new Source(); IntPtr fg = Native.GetForegroundWindow();
            uint pid = 0; if (fg != IntPtr.Zero) Native.GetWindowThreadProcessId(fg, out pid);
            bool mine = pid == (uint)Process.GetCurrentProcess().Id;
            src.Hwnd = mine ? IntPtr.Zero : fg;
            if (fg == IntPtr.Zero || mine || IsTerminal(fg)) { done(src); return; }
            string oldText = null; Image oldImg = null; System.Collections.Specialized.StringCollection oldFiles = null;
            try { if (Clipboard.ContainsFileDropList()) oldFiles = Clipboard.GetFileDropList(); else if (Clipboard.ContainsText()) oldText = Clipboard.GetText(); else if (Clipboard.ContainsImage()) oldImg = Clipboard.GetImage(); } catch { }
            ClipStore.Muted = true;
            try { Clipboard.Clear(); } catch { }
            KeyState.SendCtrl(0x43, delegate
            {
                FrogForm.Later(260, delegate
                {
                    try
                    {
                        if (Clipboard.ContainsFileDropList())
                        {
                            var l = Clipboard.GetFileDropList(); var a = new string[l.Count]; l.CopyTo(a, 0);
                            if (a.Length > 0) { src.Kind = "file"; src.Files = a; }
                        }
                        else if (Clipboard.ContainsText())
                        {
                            string t = Clipboard.GetText().Trim();
                            if (IsUrl(t)) { src.Kind = "link"; src.Text = t; }
                            else if (t.Length > 0) { src.Kind = "text"; src.Text = t.Length > 30000 ? t.Substring(0, 30000) : t; src.Selected = true; }
                        }
                        else if (Clipboard.ContainsImage())
                        {
                            using (var im = Clipboard.GetImage()) if (im != null) { src.Path = SaveImage(im, "image"); if (src.Path != null) src.Kind = "image"; }
                        }
                    }
                    catch (Exception e) { Program.Log("ask detect: " + e.Message); }
                    try { if (oldFiles != null) Clipboard.SetFileDropList(oldFiles); else if (oldText != null) Clipboard.SetText(oldText); else if (oldImg != null) Clipboard.SetImage(oldImg); } catch { }
                    if (oldImg != null) oldImg.Dispose();
                    FrogForm.Later(150, delegate { ClipStore.Muted = false; });
                    done(src);
                });
            });
        }

        public static Source Pending;                 // what the ring of requests is about
        public static AskBubble Bubble;
        // the shortcut: she looks at what you show her, then the ring of your requests opens around the mouse
        public static void Start(FrogForm f, Point at)
        {
            var m = FrogForm.Main ?? f;
            if (m.AskBusy) { m.Say("tool_ask", "Claude réfléchit encore…", "Attends sa réponse"); return; }
            RadialMenu.CloseAll();
            Detect(delegate (Source s) { Pending = s; RadialMenu.ToggleRing(m, at, m.Scale, "ask"); });
        }
        // the same, with something already known (a capture, a text read on the screen)
        public static void StartWith(FrogForm f, Point at, Source s)
        {
            var m = FrogForm.Main ?? f;
            if (m.AskBusy) { m.Say("tool_ask", "Claude réfléchit encore…", "Attends sa réponse"); return; }
            Pending = s; RadialMenu.CloseAll(); RadialMenu.ToggleRing(m, at, m.Scale, "ask");
        }
        // a request was chosen in the ring
        public static void Choose(FrogForm f, Req q)
        {
            var s = Pending ?? new Source();
            if (s.Kind == "none")
            {   // nothing selected: she takes a zone of the screen
                var hw = s.Hwnd;
                f.StartShotFor(delegate (Bitmap b)
                {
                    var src = new Source { Kind = "image", Hwnd = hw }; src.Path = SaveImage(b, "zone"); b.Dispose();
                    if (src.Path != null) Run(f, q, src);
                });
                return;
            }
            Run(f, q, s);
        }
        public static void Run(FrogForm f, Req q, Source s)
        {
            var m = FrogForm.Main ?? f;
            if (Bubble != null && !Bubble.IsDisposed) Bubble.Close();
            Bubble = new AskBubble(m, q, s); Bubble.Open(); Bubble.Begin();
        }
        static string Style(bool replace)
        {
            return "(Tu réponds dans une petite bulle sur le bureau. Réponds en français, sauf si la consigne demande une autre langue. Va droit au but. "
                + "Texte simple seulement : pas de Markdown, pas de titres, pas de gras, pas de tableaux ; des tirets pour les listes."
                + (replace ? " Donne uniquement le texte final, sans guillemets, sans introduction ni commentaire : il remplacera directement le texte d'origine." : "") + ")";
        }
        public static string Prompt(Req q, Source s)
        {
            var sb = new StringBuilder();
            sb.Append(q.Text.Trim()).Append("\n\n").Append(Style(q.Replace && s.Kind == "text")).Append("\n\n");
            switch (s.Kind)
            {
                case "text": sb.Append("Voici le texte :\n\n").Append(s.Text); break;
                case "link": sb.Append("Voici le lien (lis la page avec WebFetch) : ").Append(s.Text); break;
                case "file": sb.Append(s.Files.Length > 1 ? "Voici les fichiers (lis-les avec Read) :\n" : "Voici le fichier (lis-le avec Read) :\n"); foreach (var p in s.Files) sb.Append(p).Append("\n"); break;
                case "image": sb.Append("Voici une image, une capture d'écran (regarde-la avec Read) : ").Append(s.Path); break;
            }
            return sb.ToString();
        }
        // the same request, to paste in the Claude app yourself
        public static string ForApp(Req q, Source s)
        {
            var sb = new StringBuilder(q.Text.Trim());
            if (s.Kind == "text") sb.Append("\n\n").Append(s.Text);
            else if (s.Kind == "link") sb.Append("\n\n").Append(s.Text);
            else if (s.Kind == "file") foreach (var p in s.Files) sb.Append("\n").Append(p);
            return sb.ToString();
        }
        public static string AddDir(Source s)
        {
            try { if (s.Kind == "file") return System.IO.Path.GetDirectoryName(s.Files[0]); } catch { }
            return null;
        }
        // back in the window you were in, then pasted over the selection (only if that window really is in front)
        public static void Replace(IntPtr h, string text, Action failed)
        {
            if (h == IntPtr.Zero || !Native.IsWindow(h)) { if (failed != null) failed(); return; }
            try { if (Native.IsIconic(h)) Native.ShowWindow(h, 9); Native.SetForegroundWindow(h); } catch { }
            FrogForm.Later(180, delegate
            {
                if (Native.GetForegroundWindow() != h) { if (failed != null) failed(); return; }
                Typer.Paste(text);
            });
        }
    }

    // ------------------------------------------------------------------ Claude Code, run in the background (claude -p)
    static class ClaudeCli
    {
        public class Result { public bool Ok, NeedLogin, NotFound; public string Text, Session, Error; }
        static string exe;
        public static string WorkDir { get { var d = Path.Combine(Path.GetTempPath(), "pistache-ask"); try { Directory.CreateDirectory(d); } catch { } return d; } }
        public static string Exe() { if (exe == null || !File.Exists(exe)) exe = Find(); return exe; }
        static string Find()
        {
            foreach (var d in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
            {
                if (d.Trim().Length == 0) continue;
                foreach (var n in new[] { "claude.exe", "claude.cmd" }) try { var p = Path.Combine(d.Trim(), n); if (File.Exists(p)) return p; } catch { }
            }
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            foreach (var p in new[] { Path.Combine(home, @".local\bin\claude.exe"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"npm\claude.cmd") })
                if (File.Exists(p)) return p;
            // the one that comes with the Claude app: Claude-Data\<id>\claude-code\<version>\<build>\claude.exe (the newest)
            try
            {
                string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Claude-Data"), best = null; DateTime bt = DateTime.MinValue;
                if (Directory.Exists(root))
                    foreach (var a in Directory.GetDirectories(root))
                    {
                        string cc = Path.Combine(a, "claude-code"); if (!Directory.Exists(cc)) continue;
                        foreach (var v in Directory.GetDirectories(cc)) foreach (var b in Directory.GetDirectories(v))
                        {
                            string f = Path.Combine(b, "claude.exe");
                            if (File.Exists(f)) { var t = File.GetLastWriteTimeUtc(f); if (t > bt) { bt = t; best = f; } }
                        }
                    }
                return best;
            }
            catch { return null; }
        }
        public static bool Found { get { return Exe() != null; } }
        // probably connected (Claude Code keeps its login there)
        public static bool LoggedIn { get { try { return File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".claude\.credentials.json")); } catch { return false; } } }
        // a window with Claude Code: the user logs in there himself (/login), once
        public static void Login()
        {
            string e = Exe(); if (e == null) { try { Process.Start("https://claude.com/claude-code"); } catch { } return; }
            try { Process.Start(new ProcessStartInfo(e) { UseShellExecute = true, WorkingDirectory = WorkDir }); } catch (Exception x) { Program.Log("claude login: " + x.Message); }
        }
        public static void Run(string prompt, string session, string addDir, Action<Result> done)
        {
            var th = new Thread(delegate ()
            {
                Result r;
                try { r = RunNow(prompt, session, addDir); } catch (Exception e) { r = new Result { Error = e.Message }; }
                done(r);
            });
            th.IsBackground = true; th.Start();
        }
        static Result RunNow(string prompt, string session, string addDir)
        {
            string e = Exe(); if (e == null) return new Result { NotFound = true, Error = "Claude Code introuvable" };
            var args = new StringBuilder("-p --output-format json --allowedTools \"Read,WebFetch\"");
            if (!string.IsNullOrEmpty(session)) args.Append(" --resume ").Append(session);
            if (!string.IsNullOrEmpty(addDir)) args.Append(" --add-dir \"").Append(addDir.EndsWith("\\") ? addDir + "\\" : addDir).Append("\"");
            var psi = new ProcessStartInfo(e, args.ToString())
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8, WorkingDirectory = WorkDir
            };
            using (var p = Process.Start(psi))
            {
                var o = p.StandardOutput.ReadToEndAsync(); var er = p.StandardError.ReadToEndAsync();
                var bytes = new UTF8Encoding(false).GetBytes(prompt);
                p.StandardInput.BaseStream.Write(bytes, 0, bytes.Length); p.StandardInput.BaseStream.Flush(); p.StandardInput.Close();
                if (!p.WaitForExit(180000)) { try { p.Kill(); } catch { } return new Result { Error = "Claude met trop de temps à répondre." }; }
                return Parse(o.Result, er.Result);
            }
        }
        static Result Parse(string o, string err)
        {
            var r = new Result();
            Dictionary<string, object> d = null;
            var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            try { d = js.DeserializeObject((o ?? "").Trim()) as Dictionary<string, object>; } catch { }
            if (d == null)
                foreach (var line in (o ?? "").Split('\n'))
                    if (line.TrimStart().StartsWith("{")) try { var x = js.DeserializeObject(line.Trim()) as Dictionary<string, object>; if (x != null && x.ContainsKey("result")) d = x; } catch { }
            if (d == null)
            {
                string all = ((err ?? "") + " " + (o ?? "")).Trim();
                r.Error = all.Length > 200 ? all.Substring(0, 200) : all.Length > 0 ? all : "Pas de réponse";
                r.NeedLogin = all.Contains("/login") || all.Contains("logged in");
                return r;
            }
            object v;
            string result = d.TryGetValue("result", out v) && v != null ? v.ToString() : "";
            bool isErr = d.TryGetValue("is_error", out v) && v is bool && (bool)v;
            string apiErr = d.TryGetValue("api_error", out v) && v != null ? v.ToString() : "";
            r.Session = d.TryGetValue("session_id", out v) && v != null ? v.ToString() : null;
            if (isErr || result.Length == 0)
            {
                r.Error = result.Length > 0 ? result : "Pas de réponse";
                r.NeedLogin = apiErr == "no_credential" || result.Contains("/login") || result.Contains("Not logged in") || result.Contains("OAuth") || result.Contains("Invalid API key");
                return r;
            }
            r.Ok = true; r.Text = Clean(result);
            return r;
        }
        // simple text for her bubble (if Claude still wrote Markdown)
        static string Clean(string s)
        {
            var sb = new StringBuilder();
            foreach (var l0 in s.Replace("\r", "").Split('\n'))
            {
                string l = l0.Replace("**", "").Replace("__", "").Replace("`", "");
                string t = l.TrimStart();
                if (t.StartsWith("#")) l = t.TrimStart('#').TrimStart();
                else if (t.StartsWith("* ") || t.StartsWith("• ")) l = l.Substring(0, l.Length - t.Length) + "- " + t.Substring(2);
                sb.Append(l).Append('\n');
            }
            return sb.ToString().Trim();
        }
    }

    // ------------------------------------------------------------------ the answer, in a big bubble near her
    class AskBubble : NearFrogForm
    {
        const int Z = 2, TAIL = 3 * Z, TXU = 16, TX = TXU * Z, WU = 212, LH = 11, MAXL = 11, HEAD = 19;
        class Turn { public bool Me; public string Text; }
        class Line { public string T; public int C, Ind; public bool Me; }
        readonly Ask.Req req; readonly Ask.Source src;
        string session, prompt, error, input = "", flash; long flashAt, touched;
        bool busy, replying, right = true, tail = true, needLogin, notFound, closed;
        int wu = 168, hu = 34, scroll, vis, contentH;
        List<Turn> turns = new List<Turn>(); List<Line> lines = new List<Line>();
        List<KeyValuePair<Rectangle, Action>> hits = new List<KeyValuePair<Rectangle, Action>>();
        public AskBubble(FrogForm f, Ask.Req q, Ask.Source s) : base(f)
        {
            req = q; src = s; life = 0; touched = Program.NowMs(); KeyPreview = true;
            Relayout();
        }
        // it can take the keyboard (to write the next question), but it does not take it when it appears
        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle &= ~Native.WS_EX_NOACTIVATE; return cp; } }
        bool CanPaste { get { return src.Hwnd != IntPtr.Zero && Native.IsWindow(src.Hwnd); } }
        string PasteLabel { get { return src.Selected ? "Remplacer" : "Coller"; } }
        string Last { get { for (int i = turns.Count - 1; i >= 0; i--) if (!turns[i].Me) return turns[i].Text; return null; } }

        // ------------------------------------------------ talking to Claude
        public void Begin() { prompt = global::Pistache.Ask.Prompt(req, src); Send(prompt); }
        void Send(string text)
        {
            busy = true; error = null; frog.AskBusy = true; Relayout();
            ClaudeCli.Run(text, session, global::Pistache.Ask.AddDir(src), delegate (ClaudeCli.Result r)
            {
                try { frog.BeginInvoke((Action)delegate { frog.AskBusy = false; if (!closed && !IsDisposed) Got(r); }); } catch { }
            });
        }
        // tests: what Claude would have said (nothing is sent)
        public void DevGot(string answer, bool login) { if (login) Got(new ClaudeCli.Result { NeedLogin = true, Error = "Not logged in" }); else Got(new ClaudeCli.Result { Ok = true, Text = answer, Session = "dev" }); frog.AskBusy = false; }
        public void DevReply(string mine, string answer) { replying = true; turns.Add(new Turn { Me = true, Text = mine }); Got(new ClaudeCli.Result { Ok = true, Text = answer, Session = "dev" }); replying = true; input = ""; Relayout(); }
        public void DevBusy() { busy = true; frog.AskBusy = true; Relayout(); }
        void Got(ClaudeCli.Result r)
        {
            busy = false; touched = Program.NowMs();
            if (r.Ok)
            {
                if (r.Session != null) session = r.Session;
                if (turns.Count == 0 && req.Replace && src.Kind == "text")
                {   // "Remplacer le texte": straight back in place, if you are still in that window
                    string t = r.Text; var h = src.Hwnd;
                    if (h != IntPtr.Zero && Native.GetForegroundWindow() == h)
                    {
                        Close(); Typer.Paste(t); frog.Say("ask_check", "C'est remplacé !", req.Name); frog.CheerUp();
                        return;
                    }
                }
                turns.Add(new Turn { Text = r.Text }); error = null;
                Relayout();
                // the start of the new answer (and your question just above it) at the top
                int first = 0; for (int i = 0; i < lines.Count; i++) if (lines[i].Me) first = i;
                if (turns.Count == 1) first = 0;
                scroll = Math.Max(0, Math.Min(first, lines.Count - vis));
                frog.CheerUp();
            }
            else if (turns.Count == 0)
            {
                needLogin = r.NeedLogin; notFound = r.NotFound;
                error = notFound ? "Je ne trouve pas Claude Code sur ce PC. Tu peux copier la demande et la coller dans l'appli Claude."
                      : needLogin ? "Je dois me connecter à Claude Code, une seule fois. Clique sur « Me connecter » : une fenêtre s'ouvre, tape /login puis suis les étapes. Ensuite, redemande-moi."
                      : "Claude n'a pas pu répondre : " + (r.Error ?? "");
                Relayout();
            }
            else { turns.Add(new Turn { Text = "(Claude n'a pas pu répondre : " + (r.Error ?? "") + ")" }); Relayout(); scroll = Math.Max(0, lines.Count - vis); }
            Redraw();
        }
        void SendReply()
        {
            string t = input.Trim(); if (t.Length == 0 || busy) return;
            turns.Add(new Turn { Me = true, Text = t }); input = "";
            Send(session == null ? global::Pistache.Ask.Prompt(req, src) + "\n\n" + t : t);
            scroll = Math.Max(0, lines.Count + 1 - vis);
            Redraw();
        }
        void Copy() { string t = Last; if (t == null) return; try { Clipboard.SetText(t); } catch { } Flash("Copié !"); }
        void PasteBack()
        {
            string t = Last; if (t == null) return;
            global::Pistache.Ask.Replace(src.Hwnd, t, delegate { Flash("Retourne dans ta fenêtre"); });
            Flash(src.Selected ? "Remplacé !" : "Collé !");
        }
        void ToApp()
        {
            if (src.Kind == "image") { try { using (var b = new Bitmap(src.Path)) Clipboard.SetImage(b); } catch { } }
            else try { Clipboard.SetText(global::Pistache.Ask.ForApp(req, src)); } catch { }
            frog.OpenClaude();
            Flash(src.Kind == "image" ? "Image copiée : colle-la dans Claude" : "Copié : colle-le dans Claude (Ctrl+V)");
        }
        void Flash(string s) { flash = s; flashAt = Program.NowMs(); touched = flashAt; Redraw(); }
        void StartReply()
        {
            if (busy) return;
            replying = true; Relayout();
            try { Activate(); Native.SetForegroundWindow(Handle); } catch { }
            Redraw();
        }

        // ------------------------------------------------ layout
        void BuildLines()
        {
            lines.Clear(); int mw = WU - 18;
            Action<string, int, bool> add = delegate (string t, int c, bool me) { lines.Add(new Line { T = t, C = c, Me = me }); };
            if (error != null && turns.Count == 0) { foreach (var l in PixDraw.Wrap(error, mw)) add(l, 0x2B2340, false); return; }
            foreach (var t in turns)
            {
                if (t.Me) { foreach (var l in PixDraw.Wrap("Toi : " + t.Text.Replace("\n", " "), mw - 6)) add(PixDraw.Fit(l, mw - 6), 0x2F6B3A, true); continue; }
                foreach (var para0 in t.Text.Replace("\r", "").Split('\n'))
                {
                    string para = para0.Replace("\t", "  ");
                    if (para.Trim().Length == 0) { if (lines.Count > 0 && lines[lines.Count - 1].T != "") add("", 0, false); continue; }
                    bool dash = para.TrimStart().StartsWith("- ");
                    var w = PixDraw.Wrap(para, dash ? mw - 6 : mw);
                    for (int i = 0; i < w.Count; i++) { add(PixDraw.Fit(w[i], mw), 0x2B2340, false); if (dash && i > 0) lines[lines.Count - 1].Ind = 6; }
                }
            }
        }
        void Relayout()
        {
            BuildLines();
            if (turns.Count == 0 && error == null) { wu = 168; hu = 34; }
            else
            {
                wu = WU;
                int n = lines.Count + (busy ? 1 : 0); vis = Math.Max(1, Math.Min(n, MAXL)); contentH = vis * LH;
                scroll = Math.Max(0, Math.Min(scroll, n - vis));
                int y = HEAD + contentH + 4;
                if (error != null && turns.Count == 0) y += 15 + 4 + 10 + 3;
                else if (replying) y += 16 + 4 + 13 + 5;
                else y += 16 + 4 + 13 + 4 + 10 + 3;
                hu = y;
            }
            int w = wu * Z, h = hu * Z + TAIL;
            if (w != W || h != H) { W = w; H = h; if (IsHandleCreated) { var p = Place(W, H); Bounds = new Rectangle(p.X, p.Y, W, H); } }
        }
        protected override Point Place(int w, int h)
        {
            var wa = WorkArea(); var fr = frog.BodyRect();
            var p = TalkBubble.Above(frog, wa, w, h, TX, out right);
            tail = p.Y + h <= fr.Top + 4 * frog.Scale;
            return tail ? p : base.Place(w, h);
        }
        protected override bool Alive(long now) { return busy || replying || hovering || now - touched < 180000; }
        protected override void OnFormClosed(FormClosedEventArgs e) { closed = true; if (busy) frog.AskBusy = false; base.OnFormClosed(e); }

        // ------------------------------------------------ input
        Action HitAt(Point p) { for (int i = hits.Count - 1; i >= 0; i--) if (hits[i].Key.Contains(p)) return hits[i].Value; return null; }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            touched = Program.NowMs();
            if (e.Button != MouseButtons.Left) return;
            var a = HitAt(new Point(e.X / Z, e.Y / Z)); if (a != null) a();
            if (!IsDisposed) Redraw();
        }
        protected override void OnMouseMove(MouseEventArgs e) { Cursor = HitAt(new Point(e.X / Z, e.Y / Z)) != null ? Cursors.Hand : Cursors.Default; }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            int n = lines.Count + (busy ? 1 : 0);
            scroll = Math.Max(0, Math.Min(n - vis, scroll - Math.Sign(e.Delta) * 2)); touched = Program.NowMs(); Redraw();
        }
        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            if (!replying) return;
            if (e.KeyChar == '\r') SendReply();
            else if (e.KeyChar >= ' ' && input.Length < 400) input += e.KeyChar;
            e.Handled = true; touched = Program.NowMs(); Redraw();
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            touched = Program.NowMs();
            if (e.KeyCode == Keys.Escape) { if (replying && input.Length > 0) input = ""; else if (replying) { replying = false; Relayout(); } else Close(); }
            else if (e.KeyCode == Keys.Back && input.Length > 0) input = e.Control ? "" : input.Substring(0, input.Length - 1);
            else if (e.Control && e.KeyCode == Keys.V && replying) { try { input = (input + Clipboard.GetText().Replace("\r", "").Replace("\n", " ")); if (input.Length > 400) input = input.Substring(0, 400); } catch { } e.SuppressKeyPress = true; }
            else if (e.Control && e.KeyCode == Keys.C) Copy();
            else if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down) { int n = lines.Count + (busy ? 1 : 0); scroll = Math.Max(0, Math.Min(n - vis, scroll + (e.KeyCode == Keys.Up ? -1 : 1))); }
            if (!IsDisposed) Redraw();
        }

        // ------------------------------------------------ drawing (1 unit = 2 screen pixels)
        Graphics g;
        void Fill(int x, int y, int w, int h, int c) { using (var b = new SolidBrush(Color.FromArgb(255, Color.FromArgb(c)))) g.FillRectangle(b, x * Z, y * Z, w * Z, h * Z); }
        void BoxU(int x, int y, int w, int h, int fill, int line)
        {
            using (var bb = new SolidBrush(Color.FromArgb(255, Color.FromArgb(line)))) PixDraw.Steps(g, bb, x * Z, y * Z, w, h, Z);
            using (var bf = new SolidBrush(Color.FromArgb(255, Color.FromArgb(fill)))) PixDraw.Steps(g, bf, (x + 1) * Z, (y + 1) * Z, w - 2, h - 2, Z);
        }
        void Txt(string s, int x, int y, int c) { PixDraw.Text(g, s, x * Z, y * Z, Color.FromArgb(255, Color.FromArgb(c)), Z); }
        void Spr(string k, int x, int y) { PixDraw.Sprite(g, frog, k, x * Z, y * Z, Z); }
        void Hit(int x, int y, int w, int h, Action a) { hits.Add(new KeyValuePair<Rectangle, Action>(new Rectangle(x, y, w, h), a)); }
        int Chip(int x, int y, string label, Action a)
        {
            int w = PixDraw.TextW(label) + 10;
            BoxU(x, y, w, 13, 0xFFFDF4, 0xC9BC8E); Txt(label, x + 5, y + 2, 0x4F4836);
            Hit(x, y, w, 13, a); return x + w;
        }
        void Dots(int x, int y, long now)
        {
            int ph = (int)((now / 260) % 4);
            for (int i = 0; i < 3; i++) Fill(x + i * 5, y - (ph == i ? 1 : 0), 2, 2, ph == i ? 0x4E9A3C : 0xB5AC92);
        }
        protected override void Draw(Graphics gr, long now)
        {
            g = gr; hits.Clear();
            g.SmoothingMode = SmoothingMode.None;
            var skin = frog.SkinOf();
            PixDraw.Bubble(g, 0, 0, wu, hu, Z, skin, Color.White, tail ? (right ? TXU : wu - TXU) : -1, right ? -1 : 1);
            if (turns.Count == 0 && error == null)
            {   // Claude is thinking
                Spr("btn_claude", 7, 8);
                Txt("Je demande à Claude…", 19, 5, 0x2F6B3A);
                Txt(PixDraw.Fit(req.Name + " - " + src.Label, wu - 26), 19, 17, 0x8A7E5A);
                Dots(wu - 26, 9, now);
                Txt("x", wu - 10, 3, 0x8A8798); Hit(wu - 13, 1, 11, 12, delegate { Close(); });
                return;
            }
            // the request and what it was about; a cross to close
            Spr("btn_claude", 7, 6);

            string lab = PixDraw.Fit(src.Label, 82); int lw = PixDraw.TextW(lab);
            Txt(PixDraw.Fit(req.Name, wu - 44 - lw), 19, 4, 0x2F6B3A);
            Txt(lab, wu - 18 - lw, 4, 0xB5AC92);
            Txt("x", wu - 10, 3, 0x8A8798); Hit(wu - 13, 1, 11, 12, delegate { Close(); });
            // the conversation
            int n = lines.Count + (busy ? 1 : 0);
            for (int i = scroll; i < Math.Min(n, scroll + vis); i++)
            {
                int y = HEAD + (i - scroll) * LH;
                if (i >= lines.Count) { Dots(10, y + 5, now); continue; }
                var l = lines[i];
                if (l.Me) { Fill(6, y - 1, wu - 12, LH, 0xE9F5DC); Fill(6, y - 1, 1, LH, 0x7BC043); Txt(l.T, 10, y, l.C); }
                else Txt(l.T, 8 + l.Ind, y, l.C);
            }
            if (scroll > 0) { Fill(wu - 9, HEAD + 1, 3, 1, 0x8A8798); Fill(wu - 10, HEAD + 2, 5, 1, 0x8A8798); }
            if (scroll + vis < n) { int yb = HEAD + contentH - 3; Fill(wu - 10, yb, 5, 1, 0x8A8798); Fill(wu - 9, yb + 1, 3, 1, 0x8A8798); }
            int y0 = HEAD + contentH + 4;
            bool fl = flash != null && now - flashAt < 2500;
            if (error != null && turns.Count == 0)
            {
                int x = 7;
                if (needLogin) { int w = PixDraw.TextW("Me connecter") + 12; BoxU(x, y0, w, 15, 0x7BC043, 0x2F6B3A); Txt("Me connecter", x + 6, y0 + 3, 0xFFFFFF); Hit(x, y0, w, 15, delegate { ClaudeCli.Login(); Flash("Tape /login dans la fenêtre"); }); x += w + 4; }
                else if (!notFound) { int w = PixDraw.TextW("Réessayer") + 12; BoxU(x, y0, w, 15, 0x7BC043, 0x2F6B3A); Txt("Réessayer", x + 6, y0 + 3, 0xFFFFFF); Hit(x, y0, w, 15, delegate { error = null; Send(prompt); }); x += w + 4; }
                int cw = PixDraw.TextW("Copier pour l'appli") + 12; BoxU(x, y0, cw, 15, 0xFFFDF4, 0xC9BC8E); Txt("Copier pour l'appli", x + 6, y0 + 3, 0x4F4836); Hit(x, y0, cw, 15, delegate { ToApp(); });
                if (fl) Txt(PixDraw.Fit(flash, wu - 16), 8, y0 + 19, 0x4E9A3C);
                return;
            }
            if (!replying)
            {   // go on with Claude, here (big); copy or put it back; or in the app (small)
                BoxU(7, y0, wu - 14, 16, busy ? 0xD9D2B8 : 0x7BC043, busy ? 0xB5AC92 : 0x2F6B3A);
                Spr("btn_claude", 13, y0 + 5); Txt("Continuer avec Claude", 26, y0 + 3, 0xFFFFFF);
                Hit(7, y0, wu - 14, 16, delegate { StartReply(); });
                int x = Chip(7, y0 + 20, "Copier", delegate { Copy(); }) + 4;
                if (CanPaste) x = Chip(x, y0 + 20, PasteLabel, delegate { PasteBack(); }) + 4;
                if (fl) Txt(PixDraw.Fit(flash, wu - x - 8), x + 2, y0 + 22, 0x4E9A3C);
                string app = "ou dans l'appli Claude"; Txt(app, 8, y0 + 37, 0xB5AC92); Hit(7, y0 + 36, PixDraw.TextW(app) + 2, 11, delegate { ToApp(); });
            }
            else
            {   // you write the next question in the bubble
                int iw = wu - 14 - 19;
                BoxU(7, y0, iw, 16, 0xFFFDF4, 0x4E9A3C);
                string shown = input; while (shown.Length > 0 && PixDraw.TextW(shown) > iw - 12) shown = shown.Substring(1);
                if (input.Length == 0) Txt(busy ? "Claude réfléchit…" : "Écris ta suite…", 12, y0 + 3, 0xB5AC92); else Txt(shown, 12, y0 + 3, 0x2B2340);
                if (!busy && (now / 500) % 2 == 0) Fill(12 + (input.Length > 0 ? PixDraw.TextW(shown) + 1 : 0), y0 + 3, 1, 10, 0x2B2340);
                BoxU(wu - 7 - 16, y0, 16, 16, busy ? 0xD9D2B8 : 0x7BC043, busy ? 0xB5AC92 : 0x2F6B3A); Txt(">", wu - 7 - 10, y0 + 3, 0xFFFFFF);
                Hit(wu - 7 - 16, y0, 16, 16, delegate { SendReply(); });
                Hit(7, y0, iw, 16, delegate { try { Activate(); } catch { } });
                int x = Chip(7, y0 + 20, "Copier", delegate { Copy(); }) + 4;
                if (CanPaste) x = Chip(x, y0 + 20, PasteLabel, delegate { PasteBack(); }) + 4;
                x = Chip(x, y0 + 20, "Appli", delegate { ToApp(); }) + 4;
                if (fl) Txt(PixDraw.Fit(flash, wu - x - 8), x + 2, y0 + 22, 0x4E9A3C);
            }
        }
    }

    // ------------------------------------------------------------------ the window to make your own requests
    class AsksForm : PixelBase
    {
        static AsksForm current;
        const int W = 312, H = 236, LW = 124;
        Rectangle closeRect = new Rectangle(W - 17, 6, 12, 12), minRect = new Rectangle(W - 31, 6, 12, 12);
        List<KeyValuePair<Rectangle, Action>> hits = new List<KeyValuePair<Rectangle, Action>>();
        int sel = -1, field = 0, top;
        public static void Open(FrogForm f)
        {
            if (current == null || current.IsDisposed) current = new AsksForm(f);
            PixelBase.Front(current);
        }
        AsksForm(FrogForm f) : base(f, W, H)
        {
            Text = "Pistache - Mes demandes à Claude";
            if (Ask.Items.Count > 0) sel = 0;
            var t = new System.Windows.Forms.Timer { Interval = 500 }; t.Tick += delegate { Invalidate(); }; t.Start();
            FormClosed += delegate { t.Stop(); t.Dispose(); Ask.Save(); };
        }
        Ask.Req Cur { get { return sel >= 0 && sel < Ask.Items.Count ? Ask.Items[sel] : null; } }
        void Hit(Rectangle r, Action a) { hits.Add(new KeyValuePair<Rectangle, Action>(r, a)); }
        void New()
        {
            Ask.Items.Add(new Ask.Req { Name = "", Icon = Ask.Icons[Ask.Items.Count % Ask.Icons.Length], Text = "" });
            sel = Ask.Items.Count - 1; field = 0; Ask.Save();
            top = Math.Max(0, Ask.Items.Count - 4);
        }
        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            var q = Cur; if (q == null) return;
            if (field == 0) { if (e.KeyChar >= ' ' && q.Name.Length < 28) q.Name += e.KeyChar; else if (e.KeyChar == '\r') field = 1; }
            else { if (e.KeyChar == '\r') q.Text += "\n"; else if (e.KeyChar >= ' ' && q.Text.Length < 1000) q.Text += e.KeyChar; }
            Invalidate();
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            var q = Cur;
            if (e.KeyCode == Keys.Escape) { Close(); return; }
            if (q == null) return;
            if (e.KeyCode == Keys.Back)
            {
                if (field == 0 && q.Name.Length > 0) q.Name = e.Control ? "" : q.Name.Substring(0, q.Name.Length - 1);
                if (field == 1 && q.Text.Length > 0) q.Text = q.Text.Substring(0, q.Text.Length - 1);
            }
            else if (e.Control && e.KeyCode == Keys.V)
            {
                try { string c = Clipboard.GetText().Replace("\r", ""); if (field == 0) q.Name += c.Split('\n')[0]; else q.Text += c; } catch { }
                if (q.Name.Length > 28) q.Name = q.Name.Substring(0, 28); if (q.Text.Length > 1000) q.Text = q.Text.Substring(0, 1000);
                e.SuppressKeyPress = true;
            }
            Invalidate();
        }
        protected override bool ProcessDialogKey(Keys k) { if (k == Keys.Tab) { field = 1 - field; Invalidate(); return true; } return base.ProcessDialogKey(k); }
        protected override void OnMouseWheel(MouseEventArgs e) { top = Math.Max(0, top - Math.Sign(e.Delta)); Invalidate(); }
        void Disc(int cx, int cy, int r, int fill, int line)
        {
            for (int yy = -r - 1; yy <= r + 1; yy++) for (int xx = -r - 1; xx <= r + 1; xx++) { double d = Math.Sqrt(xx * xx + yy * yy); if (d <= r + 0.4) Set(cx + xx, cy + yy, Rgb(d > r - 0.6 ? line : fill)); }
        }
        void IconAt(string ic, int cx, int cy) { var sz = SpriteSize(ic); Sprite(ic, cx - sz.Width / 2, cy - sz.Height / 2); }
        int ChipP(int x, int y, string s, bool on, Action a)
        {
            int w = TextWM(s) + 10; Box(x, y, w, 13, on ? 0xE9F5DC : 0xFFFDF4, on ? 0x4E9A3C : 0xC9BC8E, 2);
            PTextM(s, x + 5, y + 2, on ? 0x2F6B3A : 0x4F4836, 0); Hit(new Rectangle(x, y, w, 13), a); return x + w;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            px = new int[pw * ph]; hits.Clear();
            Header("MES DEMANDES À CLAUDE");
            HeaderButtons(closeRect, minRect);
            Hit(closeRect, delegate { Close(); }); Hit(minRect, delegate { WindowState = FormWindowState.Minimized; });
            int ink = 0x2B2340, soft = 0x7E7660, line = 0xC9BC8E, paper = 0xFFFDF4, green = 0x4E9A3C;
            PTextM("Une demande = un bouton dans le cercle", 8, 27, soft, 0);
            // the list on the left
            var all = Ask.Items; int n = all.Count, rowH = n * 20 <= 84 ? 20 : 15, fit = 84 / rowH;
            top = Math.Max(0, Math.Min(top, n - fit));
            int y = 40;
            for (int i = top; i < n && i < top + fit; i++)
            {
                int ii = i; var q = all[i]; bool on = i == sel;
                Box(6, y, LW, rowH - 2, on ? 0xE9F5DC : paper, on ? green : line, 2);
                int cy = y + (rowH - 2) / 2;
                if (rowH == 20) Disc(15, cy, 6, 0xFFFFFF, 0x8A8798);
                IconAt(q.Icon, 15, cy);
                PTextM(PixDraw.Fit(q.Name.Length > 0 ? q.Name : "(sans nom)", LW - 28), 25, cy - 4, q.Name.Length > 0 ? ink : 0xA39878, 0);
                Hit(new Rectangle(6, y, LW, rowH - 2), delegate { sel = ii; field = 0; });
                y += rowH;
            }
            if (top > 0) PText("^", LW, 34, soft, 0);
            if (top + fit < n) PText("~", LW, 120, soft, 0);
            if (n == 0) { PTextM("Aucune demande.", 10, 44, soft, 0); PTextM("Ex : résumer,", 10, 56, 0xA39878, 0); PTextM("traduire, corriger…", 10, 66, 0xA39878, 0); }
            Box(6, 126, LW, 15, n == 0 ? 0xE9F5DC : paper, 0x7BC043, 2); PTextM("+ Nouvelle", 6 + LW / 2 - TextWM("+ Nouvelle") / 2, 129, 0x2F6B3A, 0);
            Hit(new Rectangle(6, 126, LW, 15), delegate { New(); });
            // the shortcut and Claude Code
            Box(6, 148, LW, ph - 154, paper, line, 2);
            PTextM("Raccourci", 10, 151, soft, 0); PTextM(PixDraw.Fit(Hotkeys.Show(frog.S.HotAsk), 76), 10, 161, ink, 0);
            PTextM("Claude Code", 10, 176, soft, 0);
            bool found = ClaudeCli.Found, logged = found && ClaudeCli.LoggedIn;
            PTextM(!found ? "Introuvable" : logged ? "Prêt" : "À connecter", 10, 186, !found ? 0xC0392B : logged ? green : 0xD97757, 0);
            if (!logged)
            {
                string bl = found ? "Me connecter" : "L'installer"; int bw = TextWM(bl) + 10;
                Box(10, 200, bw, 14, 0x7BC043, 0x2F6B3A, 2); PTextM(bl, 15, 202, 0xFFFFFF, 0);
                Hit(new Rectangle(10, 200, bw, 14), delegate { ClaudeCli.Login(); });
            }
            for (int yy = 38; yy < ph - 6; yy++) Set(LW + 12, yy, Rgb(0xE6DEBE));
            var cur = Cur;
            int x0 = LW + 18, fw = W - x0 - 6;
            if (cur == null) { PTextM("Crée une demande avec", x0, 44, soft, 0); PTextM("+ Nouvelle", x0, 56, soft, 0); Blit(e); return; }
            bool caret = (Program.NowMs() / 500) % 2 == 0;
            y = 38;
            PTextM("Nom dans le cercle", x0, y, soft, 0); y += 10;
            Box(x0, y, fw, 15, paper, field == 0 ? green : line, 2);
            int ex = PTextM(PixDraw.Fit(cur.Name, fw - 10), x0 + 5, y + 3, ink, 0);
            if (cur.Name.Length == 0 && field != 0) PTextM("Ex : Résumer", x0 + 5, y + 3, 0xB5AC92, 0);
            if (field == 0 && caret) for (int yy = y + 2; yy < y + 12; yy++) Set(ex + 1, yy, Rgb(ink));
            Hit(new Rectangle(x0, y, fw, 15), delegate { field = 0; });
            y += 21;
            PTextM("Ce que Claude doit faire", x0, y, soft, 0); y += 10;
            int th = 44; Box(x0, y, fw, th, paper, field == 1 ? green : line, 2);
            var ls = new List<string>();
            foreach (var para in cur.Text.Split('\n')) { var w = PixDraw.Wrap(para, fw - 10); if (w.Count == 0) w.Add(""); ls.AddRange(w); }
            int first = Math.Max(0, ls.Count - 4), lx = x0 + 5, ly = y + 3;
            for (int i = first; i < ls.Count; i++) { ly = y + 3 + (i - first) * 10; lx = PTextM(ls[i], x0 + 5, ly, ink, 0); }
            if (cur.Text.Length == 0 && field != 0) PTextM("Ex : Résume en 3 points courts.", x0 + 5, y + 3, 0xB5AC92, 0);
            if (field == 1 && caret) for (int yy = ly - 1; yy < ly + 9; yy++) Set(lx + 1, yy, Rgb(ink));
            Hit(new Rectangle(x0, y, fw, th), delegate { field = 1; });
            y += th + 6;
            PTextM("La réponse", x0, y, soft, 0); y += 10;
            int cx = ChipP(x0, y, "Bulle", !cur.Replace, delegate { cur.Replace = false; Ask.Save(); }) + 4;
            ChipP(cx, y, "Remplacer le texte", cur.Replace, delegate { cur.Replace = true; Ask.Save(); });
            y += 19;
            PTextM("Icône", x0, y, soft, 0); y += 10;
            for (int i = 0; i < Ask.Icons.Length; i++)
            {
                string ic = Ask.Icons[i]; bool on = cur.Icon == ic; int bx = x0 + (i % 6) * 19, by = y + (i / 6) * 19;
                Box(bx, by, 17, 17, on ? 0xE9F5DC : paper, on ? green : line, 2); IconAt(ic, bx + 8, by + 8);
                Hit(new Rectangle(bx, by, 17, 17), delegate { cur.Icon = ic; Ask.Save(); });
            }
            int dw = TextWM("Supprimer") + 10; Box(x0, ph - 20, dw, 14, paper, line, 2); PTextM("Supprimer", x0 + 5, ph - 17, soft, 0);
            Hit(new Rectangle(x0, ph - 20, dw, 14), delegate { Ask.Items.RemoveAt(sel); sel = Math.Min(sel, Ask.Items.Count - 1); Ask.Save(); });
            int sw = TextWM("Enregistrer") + 10; Box(W - 6 - sw, ph - 20, sw, 14, 0x7BC043, 0x2F6B3A, 2); PTextM("Enregistrer", W - 1 - sw, ph - 17, 0xFFFFFF, 0);
            Hit(new Rectangle(W - 6 - sw, ph - 20, sw, 14), delegate { Ask.Save(); frog.Say("tool_ask", "C'est noté !", "Dans mon cercle : " + Hotkeys.Show(frog.S.HotAsk)); });
            Blit(e);
        }
        Action HitAt(Point p) { for (int i = hits.Count - 1; i >= 0; i--) if (hits[i].Key.Contains(p)) return hits[i].Value; return null; }
        protected override void OnMouseDown(MouseEventArgs e) { var pt = new Point(e.X / S, e.Y / S); if (e.Button == MouseButtons.Left && pt.Y < 22 && HitAt(pt) == null) DragWindow(); }
        protected override void OnMouseUp(MouseEventArgs e) { if (e.Button != MouseButtons.Left) return; var a = HitAt(new Point(e.X / S, e.Y / S)); if (a != null) { a(); Invalidate(); } }
        protected override void OnMouseMove(MouseEventArgs e) { Cursor = HitAt(new Point(e.X / S, e.Y / S)) != null ? Cursors.Hand : Cursors.Default; }
    }
}
