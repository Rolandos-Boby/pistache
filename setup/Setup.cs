// PistacheSetup.exe : graphical installer (per-user, no admin rights needed for the default folder).
// Pistache.exe is embedded as a resource; everything else (hooks, uninstall) is done by Pistache.exe itself.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PistacheSetup
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate (object s, ThreadExceptionEventArgs e) { MessageBox.Show("Petit souci pendant l'installation : " + e.Exception.Message, "Pistache"); };
            Application.EnableVisualStyles();
            if (args.Length > 1 && args[0] == "--render")
            {   // dev helper: draw the window into a PNG
                var f = new SetupForm(); f.ShowInTaskbar = false; f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-4000, -4000); f.Show(); Application.DoEvents();
                using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save(args[1]); }
                return;
            }
            if (args.Length > 1 && args[0] == "--copy-to") { Environment.Exit(CopyTo(args[1]) ? 0 : 1); return; }   // elevated helper
            Application.Run(new SetupForm());
        }
        // false only when the folder is protected (needs admin); a file still in use (Claude hooks) is retried
        public static bool CopyTo(string target)
        {
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    Directory.CreateDirectory(target);
                    using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Pistache.exe"))
                    using (var f = File.Create(Path.Combine(target, "Pistache.exe"))) s.CopyTo(f);
                    return true;
                }
                catch (UnauthorizedAccessException) { if (attempt >= 3) return false; }
                catch (System.Security.SecurityException) { return false; }
                catch (IOException) { if (attempt >= 40) throw; }
                foreach (var p in Process.GetProcessesByName("Pistache")) { try { p.Kill(); p.WaitForExit(2000); } catch { } }
                Thread.Sleep(400);
            }
        }
    }

    class SetupForm : Form
    {
        static readonly Color Cream = Color.FromArgb(251, 247, 231), Card = Color.FromArgb(255, 253, 244), Green = Color.FromArgb(123, 192, 67),
            GreenDark = Color.FromArgb(47, 107, 58), GreenLight = Color.FromArgb(232, 245, 214), Ink = Color.FromArgb(52, 51, 44), Muted = Color.FromArgb(128, 124, 104), Line = Color.FromArgb(230, 222, 190);
        TextBox dir;
        CheckBox desktop, startMenu, autostart, claude, launch, water, bed; NumericUpDown bedHour;
        Button install, browse;
        Label status;
        Bitmap frog;
        int progress = -1; bool done;
        Panel bar;

        static Font F(float s, bool b) { return new Font("Segoe UI", s, b ? FontStyle.Bold : FontStyle.Regular); }

        public SetupForm()
        {
            Text = "Installer Pistache";
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            BackColor = Cream; Font = F(9.5f, false); ForeColor = Ink; AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(480, 540);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            try { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("frog.png")) frog = new Bitmap(s); } catch { }

            var head = new Panel { Location = new Point(0, 0), Size = new Size(480, 96), BackColor = Green };
            head.Paint += delegate (object o, PaintEventArgs e)
            {
                var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(Color.FromArgb(40, 255, 255, 255))) { g.FillEllipse(b, 350, -40, 170, 120); g.FillEllipse(b, 270, 60, 60, 40); }
                if (frog != null) { g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(frog, 18, 96 - frog.Height * 2, frog.Width * 2, frog.Height * 2); g.PixelOffsetMode = PixelOffsetMode.Default; }
                TextRenderer.DrawText(g, "Installer Pistache", F(17f, true), new Point(110, 18), Color.White);
                TextRenderer.DrawText(g, "Ta grenouille de bureau qui suit Claude", F(9.5f, false), new Point(113, 56), GreenLight);
            };
            Controls.Add(head);

            int y = 112;
            Controls.Add(new Label { Text = "Dossier d'installation", Location = new Point(22, y), AutoSize = true, Font = F(10f, true) });
            dir = new TextBox { Location = new Point(24, y + 26), Width = 330, Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Pistache") };
            browse = new Button { Text = "Parcourir…", Location = new Point(362, y + 24), Width = 96, Height = 27, FlatStyle = FlatStyle.Flat, BackColor = Card };
            browse.FlatAppearance.BorderColor = Line;
            browse.Click += delegate
            {
                using (var d = new FolderBrowserDialog { Description = "Où installer Pistache ? (un dossier « Pistache » sera utilisé)", SelectedPath = dir.Text })
                    if (d.ShowDialog(this) == DialogResult.OK) dir.Text = d.SelectedPath.EndsWith("Pistache", StringComparison.OrdinalIgnoreCase) ? d.SelectedPath : Path.Combine(d.SelectedPath, "Pistache");
            };
            Controls.Add(dir); Controls.Add(browse);
            Controls.Add(new Label { Text = "Le dossier par défaut ne demande pas de droits administrateur.", Location = new Point(22, y + 56), AutoSize = true, ForeColor = Muted, Font = F(8.5f, false) });

            y = 200;
            desktop = Check("Icône sur le bureau", y, true);
            startMenu = Check("Raccourci dans le menu Démarrer", y + 30, true);
            autostart = Check("Lancer Pistache au démarrage de Windows", y + 60, true);
            claude = Check("Connecter Pistache à Claude Code (elle réagit quand Claude travaille)", y + 90, true);
            water = Check("Me rappeler de boire de l'eau (toutes les 45 min)", y + 120, true);
            bed = Check("Me dire d'aller dormir à partir de", y + 150, true);
            bedHour = new NumericUpDown { Minimum = 20, Maximum = 26, Value = 23, Width = 52, Location = new Point(262, y + 148) };
            Controls.Add(bedHour); Controls.Add(new Label { Text = "h  (24 = minuit, 25 = 1 h…)", Location = new Point(318, y + 151), AutoSize = true, ForeColor = Muted });
            launch = Check("Lancer Pistache à la fin", y + 180, true);

            status = new Label { Location = new Point(22, 424), Size = new Size(436, 22), ForeColor = Muted };
            Controls.Add(status);
            // small pixel-ish progress bar (hidden until the install starts)
            bar = new Panel { Location = new Point(24, 450), Size = new Size(434, 14), BackColor = Cream, Visible = false };
            bar.Paint += delegate (object o, PaintEventArgs e)
            {
                var g = e.Graphics;
                using (var b = new SolidBrush(Line)) g.FillRectangle(b, 0, 0, bar.Width, bar.Height);
                using (var b = new SolidBrush(Card)) g.FillRectangle(b, 2, 2, bar.Width - 4, bar.Height - 4);
                int w = (bar.Width - 8) * Math.Max(0, progress) / 100;
                using (var b = new SolidBrush(Green)) for (int x = 0; x + 6 <= w; x += 8) g.FillRectangle(b, 4 + x, 4, 6, bar.Height - 8);
            };
            Controls.Add(bar);
            install = new Button { Text = "Installer", Location = new Point(338, 484), Size = new Size(120, 36), FlatStyle = FlatStyle.Flat, BackColor = Green, ForeColor = Color.White, Font = F(10f, true) };
            install.FlatAppearance.BorderSize = 0;
            install.Click += delegate { if (!done) DoInstall(); };
            var cancel = new Button { Text = "Annuler", Location = new Point(222, 484), Size = new Size(106, 36), FlatStyle = FlatStyle.Flat, BackColor = Card, ForeColor = GreenDark };
            cancel.FlatAppearance.BorderColor = Line;
            cancel.Click += delegate { Close(); };
            Controls.Add(install); Controls.Add(cancel);
            AcceptButton = install;
        }
        CheckBox Check(string text, int y, bool on)
        {
            var c = new CheckBox { Text = text, Checked = on, Location = new Point(24, y), AutoSize = true, BackColor = Color.Transparent };
            Controls.Add(c); return c;
        }

        void Step(int pct, string text)
        {
            progress = pct; status.Text = text; bar.Visible = true;
            bar.Refresh(); status.Refresh(); Application.DoEvents();
        }
        void DoInstall()
        {
            install.Enabled = false; browse.Enabled = false; status.ForeColor = Muted;
            try
            {
                string target = dir.Text.Trim();
                string exe = Path.Combine(target, "Pistache.exe");
                Step(5, "Arrêt de Pistache si elle tourne…");
                foreach (var p in Process.GetProcessesByName("Pistache")) { try { p.Kill(); p.WaitForExit(3000); } catch { } }
                Thread.Sleep(300);
                Step(20, "Copie des fichiers…");
                if (!Program.CopyTo(target))
                {   // protected folder (e.g. Program Files): ask Windows for admin rights just for the copy
                    if (MessageBox.Show(this, "Ce dossier est protégé : Windows va demander l'autorisation administrateur pour y copier Pistache. Continuer ?", "Pistache", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) throw new OperationCanceledException();
                    var psi = new ProcessStartInfo(Application.ExecutablePath, "--copy-to \"" + target + "\"") { UseShellExecute = true, Verb = "runas" };
                    Process p;
                    try { p = Process.Start(psi); } catch { throw new OperationCanceledException(); }
                    p.WaitForExit();
                    if (p.ExitCode != 0 || !File.Exists(exe)) throw new UnauthorizedAccessException();
                }

                Step(55, "Raccourcis et démarrage…");
                if (desktop.Checked) Shortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Pistache.lnk"), exe);
                if (startMenu.Checked) Shortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Pistache.lnk"), exe);
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                { if (autostart.Checked) k.SetValue("Pistache", "\"" + exe + "\""); else k.DeleteValue("Pistache", false); }
                // listed in Windows "Installed apps" with a proper uninstaller
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\Pistache"))
                {
                    k.SetValue("DisplayName", "Pistache");
                    k.SetValue("DisplayIcon", exe);
                    k.SetValue("Publisher", "Pistache");
                    k.SetValue("DisplayVersion", FileVersionInfo.GetVersionInfo(exe).ProductVersion ?? "");
                    k.SetValue("InstallLocation", target);
                    k.SetValue("UninstallString", "\"" + exe + "\" --uninstall");
                    k.SetValue("NoModify", 1, RegistryValueKind.DWord); k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                }
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Pistache")) k.SetValue("InstallDir", target);
                Step(75, claude.Checked ? "Connexion à Claude Code…" : "Réglages…");
                if (claude.Checked) RunAndWait(exe, "--connect"); else RunAndWait(exe, "--no-autoconnect");
                RunAndWait(exe, "--wellbeing " + (water.Checked ? 1 : 0) + " " + (bed.Checked ? 1 : 0) + " " + (int)bedHour.Value);
                Step(100, "C'est installé ! 🐸"); status.ForeColor = GreenDark;
                done = true; install.Text = "Installée";
                // the window closes by itself, then she starts (never killed again by a second click)
                var t = new System.Windows.Forms.Timer { Interval = 1200 };
                t.Tick += delegate
                {
                    t.Stop(); Hide();
                    if (launch.Checked) try { Process.Start(exe); } catch { }
                    Close();
                };
                t.Start();
            }
            catch (OperationCanceledException)
            {
                status.Text = "Installation annulée."; bar.Visible = false; install.Enabled = true; browse.Enabled = true;
            }
            catch (UnauthorizedAccessException)
            {
                status.Text = "Impossible d'écrire dans ce dossier (droits administrateur nécessaires). Choisis un autre dossier, par exemple celui proposé par défaut.";
                status.ForeColor = Color.FromArgb(190, 60, 50); install.Enabled = true; browse.Enabled = true;
            }
            catch (Exception e)
            {
                status.Text = "Erreur : " + e.Message; status.ForeColor = Color.FromArgb(190, 60, 50); install.Enabled = true; browse.Enabled = true;
            }
        }
        static void RunAndWait(string exe, string args)
        {
            try { var p = Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false }); p.WaitForExit(10000); } catch { }
        }
        static void Shortcut(string lnk, string exe)
        {
            var t = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(t);
            object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
            var st = sc.GetType();
            st.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { exe });
            st.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { Path.GetDirectoryName(exe) });
            st.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { "Pistache, la grenouille de Claude" });
            st.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { exe + ",0" });
            st.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
        }
    }
}
