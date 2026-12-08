// Settings, Windows start-up, Claude Code hooks and updates.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Pistache
{
    // ------------------------------------------------------------------ settings (%LOCALAPPDATA%\Pistache\settings.ini)
    class Settings
    {
        public int Scale = 3;
        public int X;
        public bool Enabled = true, Listen = true, Tongue = true, Flies = true, AutoUpdate = true, AutoConnect = true, Seasonal = true, Dance = true, HideFullscreen = true, Tamagotchi = true, Trance = true;
        public int SleepAfter = 30, FliesEaten, FilesEaten;
        public string Hat = "auto";
        public string Repo = "Rolandos-Boby/pistache";
        public long LastUpdateCheck;
        public bool Trampoline, Hoop, HoopRight = true;
        public int TrampX, TrampY, HoopX, HoopY, TrampSize, HoopSize;
        public bool DevInfinite, Tub, AskInRing; public int DevCoinsBackup, TubX, TubY;
        public string HotShot = "Alt+Shift+S", HotPick = "Alt+Shift+C", HotText = "Alt+Shift+T", HotColors = "none", HotMenu = "Alt+Shift+Space", HotClip = "Alt+Shift+V", HotRemind = "Alt+Shift+A", HotFolders = "Alt+Shift+D", HotFiles = "Alt+Shift+F", HotChars = "Alt+Shift+E", HotSnip = "Alt+Shift+X", HotTimer = "Alt+Shift+M", HotAsk = "Alt+Shift+Q", RingTools = "", AgendaMode = "", AgendaRepo = "", ColorFormat = "hex", RecentColors = "", ShotDir = "";
        public bool WaterOn = true, BedOn = true; public int WaterEvery = 45, BedHour = 22, Lifespan = 7;   // minutes, hour (24 = midnight…), days

        static string FilePath { get { return Path.Combine(Program.DataDir, "settings.ini"); } }

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                if (!File.Exists(FilePath)) return s;
                foreach (string line in File.ReadAllLines(FilePath))
                {
                    int i = line.IndexOf('='); if (i <= 0) continue;
                    string k = line.Substring(0, i).Trim(), v = line.Substring(i + 1).Trim();
                    switch (k)
                    {
                        case "scale": s.Scale = Math.Max(1, Math.Min(5, int.Parse(v))); break;
                        case "x": s.X = int.Parse(v); break;
                        case "enabled": s.Enabled = v == "1"; break;
                        case "listen": s.Listen = v == "1"; break;
                        case "tongue": s.Tongue = v == "1"; break;
                        case "trance": s.Trance = v != "0"; break;
                        case "flies": s.Flies = v == "1"; break;
                        case "autoUpdate": s.AutoUpdate = v == "1"; break;
                        case "autoConnect": s.AutoConnect = v == "1"; break;
                        case "seasonal": s.Seasonal = v == "1"; break;
                        case "hat": s.Hat = v; break;
                        case "dance": s.Dance = v == "1"; break;
                        case "tamagotchi": s.Tamagotchi = v == "1"; break;
                        case "hideFullscreen": s.HideFullscreen = v == "1"; break;
                        case "fliesEaten": s.FliesEaten = int.Parse(v); break;
                        case "filesEaten": s.FilesEaten = int.Parse(v); break;
                        case "sleepAfter": s.SleepAfter = Math.Max(10, Math.Min(600, int.Parse(v))); break;
                        case "repo": s.Repo = v; break;
                        case "lastUpdateCheck": s.LastUpdateCheck = long.Parse(v); break;
                        case "trampoline": s.Trampoline = v == "1"; break;
                        case "trampX": s.TrampX = int.Parse(v); break;
                        case "trampY": s.TrampY = int.Parse(v); break;
                        case "hoop": s.Hoop = v == "1"; break;
                        case "hoopRight": s.HoopRight = v == "1"; break;
                        case "hoopX": s.HoopX = int.Parse(v); break;
                        case "hoopY": s.HoopY = int.Parse(v); break;
                        case "trampSize": s.TrampSize = int.Parse(v); break;
                        case "tub": s.Tub = v == "1"; break;
                        case "tubX": s.TubX = int.Parse(v); break;
                        case "tubY": s.TubY = int.Parse(v); break;
                        case "devInfinite": s.DevInfinite = v == "1"; break;
                        case "devCoinsBackup": s.DevCoinsBackup = int.Parse(v); break;
                        case "waterOn": s.WaterOn = v == "1"; break;
                        case "bedOn": s.BedOn = v == "1"; break;
                        case "waterEvery": s.WaterEvery = Math.Max(15, Math.Min(180, int.Parse(v))); break;
                        case "bedHour": s.BedHour = Math.Max(18, Math.Min(26, int.Parse(v))); break;
                        case "lifespan": s.Lifespan = Math.Max(1, Math.Min(365, int.Parse(v))); break;
                        case "hoopSize": s.HoopSize = int.Parse(v); break;
                        case "hotShot": s.HotShot = v; break;
                        case "hotPick": s.HotPick = v; break;
                        case "hotText": s.HotText = v; break;
                        case "hotColors": s.HotColors = v == "Alt+Shift+V" ? "none" : v; break;        // 0.16 default, not handy: now Alt+Shift+C twice
                        case "hotMenu": s.HotMenu = v; break;
                        case "hotClip": s.HotClip = v; break;
                        case "hotRemind": s.HotRemind = v; break;
                        case "hotFolders": s.HotFolders = v; break;
                        case "hotFiles": s.HotFiles = v; break;
                        case "hotChars": s.HotChars = v; break;
                        case "hotSnip": s.HotSnip = v; break;
                        case "hotTimer": s.HotTimer = v; break;
                        case "hotAsk": s.HotAsk = v; break;
                        case "ringTools": s.RingTools = v; break;
                        case "askInRing": s.AskInRing = v == "1"; break;
                        case "agendaMode": s.AgendaMode = v; break;
                        case "agendaRepo": s.AgendaRepo = v; break;
                        case "colorFormat": s.ColorFormat = v == "rgb" || v == "hsl" ? v : "hex"; break;
                        case "recentColors": s.RecentColors = v; break;
                        case "shotDir": s.ShotDir = v; break;
                    }
                }
            }
            catch { }
            return s;
        }
        public void Save()
        {
            try
            {
                var sb = new StringBuilder();
                sb.Append("scale=").Append(Scale).Append("\r\n");
                sb.Append("x=").Append(X).Append("\r\n");
                sb.Append("enabled=").Append(Enabled ? 1 : 0).Append("\r\n");
                sb.Append("listen=").Append(Listen ? 1 : 0).Append("\r\n");
                sb.Append("tongue=").Append(Tongue ? 1 : 0).Append("\r\n");
                sb.Append("trance=").Append(Trance ? 1 : 0).Append("\r\n");
                sb.Append("flies=").Append(Flies ? 1 : 0).Append("\r\n");
                sb.Append("autoUpdate=").Append(AutoUpdate ? 1 : 0).Append("\r\n");
                sb.Append("autoConnect=").Append(AutoConnect ? 1 : 0).Append("\r\n");
                sb.Append("seasonal=").Append(Seasonal ? 1 : 0).Append("\r\n");
                sb.Append("hat=").Append(Hat).Append("\r\n");
                sb.Append("dance=").Append(Dance ? 1 : 0).Append("\r\n");
                sb.Append("tamagotchi=").Append(Tamagotchi ? 1 : 0).Append("\r\n");
                sb.Append("hideFullscreen=").Append(HideFullscreen ? 1 : 0).Append("\r\n");
                sb.Append("fliesEaten=").Append(FliesEaten).Append("\r\n");
                sb.Append("filesEaten=").Append(FilesEaten).Append("\r\n");
                sb.Append("sleepAfter=").Append(SleepAfter).Append("\r\n");
                sb.Append("repo=").Append(Repo).Append("\r\n");
                sb.Append("lastUpdateCheck=").Append(LastUpdateCheck).Append("\r\n");
                sb.Append("trampoline=").Append(Trampoline ? 1 : 0).Append("\r\n").Append("trampX=").Append(TrampX).Append("\r\n").Append("trampY=").Append(TrampY).Append("\r\n");
                sb.Append("hoop=").Append(Hoop ? 1 : 0).Append("\r\n").Append("hoopRight=").Append(HoopRight ? 1 : 0).Append("\r\n").Append("hoopX=").Append(HoopX).Append("\r\n").Append("hoopY=").Append(HoopY).Append("\r\n");
                sb.Append("waterOn=").Append(WaterOn ? 1 : 0).Append("\r\n").Append("bedOn=").Append(BedOn ? 1 : 0).Append("\r\n").Append("waterEvery=").Append(WaterEvery).Append("\r\n").Append("bedHour=").Append(BedHour).Append("\r\n").Append("lifespan=").Append(Lifespan).Append("\r\n");
                sb.Append("tub=").Append(Tub ? 1 : 0).Append("\r\n").Append("tubX=").Append(TubX).Append("\r\n").Append("tubY=").Append(TubY).Append("\r\n").Append("devInfinite=").Append(DevInfinite ? 1 : 0).Append("\r\n").Append("devCoinsBackup=").Append(DevCoinsBackup).Append("\r\n");
                sb.Append("hotShot=").Append(HotShot).Append("\r\n").Append("hotPick=").Append(HotPick).Append("\r\n").Append("hotText=").Append(HotText).Append("\r\n").Append("hotColors=").Append(HotColors).Append("\r\n").Append("hotMenu=").Append(HotMenu).Append("\r\n").Append("hotClip=").Append(HotClip).Append("\r\n").Append("hotRemind=").Append(HotRemind).Append("\r\n").Append("hotFolders=").Append(HotFolders).Append("\r\n").Append("hotFiles=").Append(HotFiles).Append("\r\n").Append("hotChars=").Append(HotChars).Append("\r\n").Append("hotSnip=").Append(HotSnip).Append("\r\n").Append("hotTimer=").Append(HotTimer).Append("\r\n").Append("hotAsk=").Append(HotAsk).Append("\r\n").Append("askInRing=").Append(AskInRing ? 1 : 0).Append("\r\n").Append("ringTools=").Append(RingTools).Append("\r\n").Append("agendaMode=").Append(AgendaMode).Append("\r\n").Append("agendaRepo=").Append(AgendaRepo).Append("\r\n");
                sb.Append("colorFormat=").Append(ColorFormat).Append("\r\n").Append("recentColors=").Append(RecentColors).Append("\r\n").Append("shotDir=").Append(ShotDir).Append("\r\n");
                sb.Append("trampSize=").Append(TrampSize).Append("\r\n").Append("hoopSize=").Append(HoopSize).Append("\r\n");
                File.WriteAllText(FilePath, sb.ToString());
            }
            catch { }
        }
    }

    // ------------------------------------------------------------------ launch with Windows (HKCU Run key)
    static class Startup
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        static string LnkPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Pistache.lnk"); } }
        const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        // turned off in the Task Manager (Startup apps)? the first byte is then odd
        static bool DisabledByWindows()
        {
            try { using (var k = Registry.CurrentUser.OpenSubKey(ApprovedKey)) { var v = k != null ? k.GetValue("Pistache") as byte[] : null; return v != null && v.Length > 0 && (v[0] & 1) == 1; } } catch { return false; }
        }
        public static bool IsEnabled()
        {
            try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) if (k != null && k.GetValue("Pistache") != null) return !DisabledByWindows(); } catch { }
            return File.Exists(LnkPath);
        }
        public static void Set(bool on)
        {
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (on) k.SetValue("Pistache", "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue("Pistache", false);
                }
                if (on) { try { using (var k = Registry.CurrentUser.OpenSubKey(ApprovedKey, true)) if (k != null) k.DeleteValue("Pistache", false); } catch { } }   // allowed again
                if (!on && File.Exists(LnkPath)) File.Delete(LnkPath);
            }
            catch { }
        }
    }

    // ------------------------------------------------------------------ desktop / start menu shortcuts
    static class Shortcuts
    {
        public static string DesktopPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Pistache.lnk"); } }
        public static string StartMenuPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Pistache.lnk"); } }
        public static bool Exists(string lnk) { return File.Exists(lnk); }
        public static void Remove(string lnk) { try { if (File.Exists(lnk)) File.Delete(lnk); } catch { } }
        public static void Create(string lnk)
        {
            try
            {
                string exe = Application.ExecutablePath;
                var t = Type.GetTypeFromProgID("WScript.Shell");
                object shell = Activator.CreateInstance(t);
                object sc = t.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
                var st = sc.GetType();
                st.InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { exe });
                st.InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { Path.GetDirectoryName(exe) });
                st.InvokeMember("Description", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { "Pistache, la grenouille de Claude" });
                st.InvokeMember("IconLocation", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { exe + ",0" });
                st.InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, sc, null);
            }
            catch { }
        }
    }

    // ------------------------------------------------------------------ Claude Code hooks in %USERPROFILE%\.claude\settings.json
    static class ClaudeHooks
    {
        public static readonly string[] Events = { "SessionStart", "UserPromptSubmit", "PreToolUse", "PostToolUse", "PostToolUseFailure", "Notification", "Stop", "StopFailure", "SessionEnd" };
        public static string SettingsPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "settings.json"); } }
        static string Command { get { return "\"" + Application.ExecutablePath.Replace('\\', '/') + "\" --hook"; } }

        public static bool IsConnected()
        {
            try { return File.Exists(SettingsPath) && File.ReadAllText(SettingsPath).IndexOf("Pistache.exe", StringComparison.OrdinalIgnoreCase) >= 0; }
            catch { return false; }
        }

        // connected, and pointing at this very exe (after an install/move the path must be refreshed)
        public static bool IsConnectedHere()
        {
            try { return File.Exists(SettingsPath) && File.ReadAllText(SettingsPath).Replace("\\\\", "/").IndexOf(Application.ExecutablePath.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase) >= 0; }
            catch { return false; }
        }

        static Dictionary<string, object> Read()
        {
            if (!File.Exists(SettingsPath)) return new Dictionary<string, object>();
            string raw = File.ReadAllText(SettingsPath);
            if (raw.Trim().Length == 0) return new Dictionary<string, object>();
            var d = new JavaScriptSerializer().DeserializeObject(raw) as Dictionary<string, object>;
            if (d == null) throw new Exception("settings.json illisible");
            return d;
        }
        static void Write(Dictionary<string, object> d)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
            if (File.Exists(SettingsPath)) File.Copy(SettingsPath, SettingsPath + ".pistache.bak", true);
            File.WriteAllText(SettingsPath, Json.Write(d, 0) + "\n", new UTF8Encoding(false));
        }
        static bool IsOurs(object entry)
        {
            var e = entry as Dictionary<string, object>; if (e == null || !e.ContainsKey("hooks")) return false;
            var hs = e["hooks"] as IEnumerable; if (hs == null) return false;
            foreach (object h in hs)
            {
                var hd = h as Dictionary<string, object>;
                if (hd != null && hd.ContainsKey("command") && Convert.ToString(hd["command"]).IndexOf("Pistache.exe", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }

        public static bool HasAllEvents()
        {
            try
            {
                var d = Read();
                var hooks = d.ContainsKey("hooks") ? d["hooks"] as Dictionary<string, object> : null;
                if (hooks == null) return false;
                foreach (string ev in Events)
                {
                    if (!hooks.ContainsKey(ev) || !(hooks[ev] is IEnumerable)) return false;
                    bool ours = false; foreach (object o in (IEnumerable)hooks[ev]) if (IsOurs(o)) ours = true;
                    if (!ours) return false;
                }
                return true;
            }
            catch { return false; }
        }

        public static void Connect()
        {
            var d = Read();
            var hooks = (d.ContainsKey("hooks") ? d["hooks"] as Dictionary<string, object> : null) ?? new Dictionary<string, object>();
            foreach (string ev in Events)
            {
                var list = new List<object>();
                if (hooks.ContainsKey(ev) && hooks[ev] is IEnumerable) foreach (object o in (IEnumerable)hooks[ev]) if (!IsOurs(o)) list.Add(o);
                var cmd = new Dictionary<string, object>(); cmd["type"] = "command"; cmd["command"] = Command; cmd["timeout"] = 5;
                var entry = new Dictionary<string, object>();
                if (ev == "PreToolUse") entry["matcher"] = "*";
                if (ev == "PostToolUse") entry["matcher"] = "Bash";
                entry["hooks"] = new object[] { cmd };
                list.Add(entry);
                hooks[ev] = list.ToArray();
            }
            d["hooks"] = hooks;
            Write(d);
        }
        public static void Disconnect()
        {
            var d = Read();
            var hooks = d.ContainsKey("hooks") ? d["hooks"] as Dictionary<string, object> : null;
            if (hooks == null) return;
            foreach (string ev in new List<string>(hooks.Keys))
            {
                var list = new List<object>();
                if (hooks[ev] is IEnumerable) foreach (object o in (IEnumerable)hooks[ev]) if (!IsOurs(o)) list.Add(o);
                if (list.Count == 0) hooks.Remove(ev); else hooks[ev] = list.ToArray();
            }
            if (hooks.Count == 0) d.Remove("hooks");
            Write(d);
        }
    }

    // ------------------------------------------------------------------ small pretty JSON writer (keeps settings.json readable)
    static class Json
    {
        public static string Write(object o, int ind)
        {
            var sb = new StringBuilder(); W(sb, o, ind); return sb.ToString();
        }
        static void W(StringBuilder sb, object o, int ind)
        {
            string pad = new string(' ', ind * 2), pad2 = new string(' ', (ind + 1) * 2);
            if (o == null) { sb.Append("null"); return; }
            if (o is string) { Str(sb, (string)o); return; }
            if (o is bool) { sb.Append((bool)o ? "true" : "false"); return; }
            if (o is int || o is long || o is decimal || o is double || o is float) { sb.Append(Convert.ToString(o, CultureInfo.InvariantCulture)); return; }
            var dict = o as IDictionary;
            if (dict != null)
            {
                if (dict.Count == 0) { sb.Append("{}"); return; }
                sb.Append("{\n"); int i = 0;
                foreach (DictionaryEntry kv in dict)
                {
                    sb.Append(pad2); Str(sb, Convert.ToString(kv.Key)); sb.Append(": "); W(sb, kv.Value, ind + 1);
                    if (++i < dict.Count) sb.Append(','); sb.Append('\n');
                }
                sb.Append(pad).Append('}'); return;
            }
            var list = o as IEnumerable;
            if (list != null)
            {
                var items = new List<object>(); foreach (object x in list) items.Add(x);
                if (items.Count == 0) { sb.Append("[]"); return; }
                sb.Append("[\n");
                for (int i = 0; i < items.Count; i++) { sb.Append(pad2); W(sb, items[i], ind + 1); if (i < items.Count - 1) sb.Append(','); sb.Append('\n'); }
                sb.Append(pad).Append(']'); return;
            }
            Str(sb, o.ToString());
        }
        static void Str(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default: if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4")); else sb.Append(c); break;
                }
            }
            sb.Append('"');
        }
    }

    // ------------------------------------------------------------------ updates from GitHub releases (asset "Pistache.exe")
    static class Updater
    {
        public class Result { public bool Ok, Newer; public string Message, Version, Url; }

        public static void CheckAsync(string repo, Control ui, Action<Result> done)
        {
            var t = new Thread(delegate ()
            {
                var r = new Result();
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
                    if (string.IsNullOrWhiteSpace(repo) || repo.IndexOf('/') < 0) throw new Exception("Dépôt GitHub non configuré.");
                    using (var wc = new WebClient())
                    {
                        wc.Headers["User-Agent"] = "Pistache-updater";
                        wc.Encoding = Encoding.UTF8;
                        string json = wc.DownloadString("https://api.github.com/repos/" + repo.Trim() + "/releases/latest");
                        var d = new JavaScriptSerializer().DeserializeObject(json) as Dictionary<string, object>;
                        string tag = Convert.ToString(d["tag_name"]).TrimStart('v', 'V');
                        r.Version = tag; r.Ok = true;
                        r.Newer = Compare(tag, Program.Version) > 0;
                        foreach (object a in (IEnumerable)d["assets"])
                        {
                            var ad = a as Dictionary<string, object>;
                            if (ad != null && string.Equals(Convert.ToString(ad["name"]), "Pistache.exe", StringComparison.OrdinalIgnoreCase)) r.Url = Convert.ToString(ad["browser_download_url"]);
                        }
                        if (r.Newer && r.Url == null) { r.Newer = false; r.Message = "La version " + tag + " existe mais sans fichier Pistache.exe."; }
                        else r.Message = r.Newer ? "Nouvelle version disponible : " + tag : "Pistache est à jour (v" + Program.Version + ").";
                    }
                }
                catch (WebException we)
                {
                    var resp = we.Response as HttpWebResponse;
                    r.Message = resp != null && resp.StatusCode == HttpStatusCode.NotFound ? "Aucune version publiée pour l'instant." : "Impossible de joindre GitHub.";
                }
                catch (Exception e) { r.Message = e.Message; }
                try { ui.BeginInvoke((Action)delegate { done(r); }); } catch { }
            });
            t.IsBackground = true; t.Start();
        }

        public static void DownloadAndRestart(string url, Control ui, Action<string> status)
        {
            var t = new Thread(delegate ()
            {
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                    string tmp = Path.Combine(Path.GetTempPath(), "Pistache-update.exe");
                    using (var wc = new WebClient()) { wc.Headers["User-Agent"] = "Pistache-updater"; wc.DownloadFile(url, tmp); }
                    string exe = Application.ExecutablePath;
                    string cmd = Path.Combine(Path.GetTempPath(), "pistache-update.cmd");
                    int pid = Process.GetCurrentProcess().Id;
                    File.WriteAllText(cmd,
                        "@echo off\r\n" +
                        ":wait\r\n" +
                        "tasklist /FI \"PID eq " + pid + "\" | find \"" + pid + "\" >nul && (timeout /t 1 /nobreak >nul & goto wait)\r\n" +
                        "set n=0\r\n" +
                        ":copy\r\n" +
                        "copy /Y \"" + tmp + "\" \"" + exe + "\" >nul 2>&1 && goto ok\r\n" +
                        "set /a n+=1\r\n" +
                        "if %n% geq 40 goto ok\r\n" +
                        "timeout /t 1 /nobreak >nul\r\n" +
                        "goto copy\r\n" +
                        ":ok\r\n" +
                        "start \"\" \"" + exe + "\"\r\n" +
                        "del \"%~f0\"\r\n");
                    var psi = new ProcessStartInfo("cmd.exe", "/c \"" + cmd + "\"");
                    psi.CreateNoWindow = true; psi.UseShellExecute = false;
                    Process.Start(psi);
                    ui.BeginInvoke((Action)delegate { var m = FrogForm.Main; if (m != null) m.Quit(); else { Program.Quitting = true; Environment.Exit(0); } });
                }
                catch (Exception e) { try { ui.BeginInvoke((Action)delegate { status("Échec du téléchargement : " + e.Message); }); } catch { } }
            });
            t.IsBackground = true; t.Start();
        }

        static int Compare(string a, string b)
        {
            Version va, vb;
            if (!System.Version.TryParse(a, out va) || !System.Version.TryParse(b, out vb)) return string.Compare(a, b, StringComparison.Ordinal);
            return va.CompareTo(vb);
        }
    }
}
