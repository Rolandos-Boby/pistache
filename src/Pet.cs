// Tamagotchi side of Pistache: needs, coins, inventory, growth, look. Saved in %LOCALAPPDATA%\Pistache\pet.ini.
// Needs only change while Pistache runs (nothing happens while the PC is off).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Pistache
{
    class Pet
    {
        // identity / growth
        public string Name = "Pistache";
        public bool Created;                 // creation window done
        public int Stage = 4;                // 0 têtard … 4 adulte, 5 mûre … 8 grande ancienne
        public bool AgeSet;                  // birth date placed on the lifespan scale
        public int Personality;              // 0 équilibrée, 1 joueuse, 2 câline, 3 gourmande, 4 dormeuse
        public double Xp;                    // growth points (runtime + care)
        public long BornAt = Program.NowMs();
        public double RunMinutes;
        // needs, 0..100 (100 = all good)
        public double Food = 80, Joy = 80, Energy = 80, Clean = 90;
        public bool Sick; public double SickMinutes, LowMinutes;
        public int Coins = 20;
        public long SavedAt;                  // last save: she rests while the PC is off
        public Dictionary<string, int> Items = new Dictionary<string, int>();
        public string Craving; public long CravingUntil, NextCraving;
        // look
        public int Skin, Pattern, PatternColor, Eyes, Belly;
        public string Glasses = "", ShowerHead = "", Scarf = "", Bow = "", BallSkin = "";   // things bought in the shop and worn
        public int BallSize = 1;             // 0 small, 1 normal, 2 big
        public string Outfit = "", Mask = "", Decos = "", TrampColor = "", Bed = "";   // outfit (tux, overalls, lei), mask, decorations placed (kind@x;…)
        // counters for badges
        public int Flies, Files, Showers, Balls, Throws, Tasks, Feeds, Hoops, Bounces;
        public HashSet<string> Badges = new HashSet<string>();

        public static readonly string[] StageNames = { "Têtard", "Têtard à pattes", "Grenouillette", "Ado", "Adulte", "Mûre", "Ancienne", "Vieille sage", "Grande ancienne" };
        // where each age starts, as a share of the chosen lifespan (the last age then lasts forever)
        public static readonly double[] StageStart = { 0, 0.04, 0.10, 0.18, 0.30, 0.55, 0.70, 0.85, 1.0 };
        public static readonly string[] PersonalityNames = { "Équilibrée", "Joueuse", "Câline", "Gourmande", "Dormeuse" };
        public static readonly string[] PersonalityTips = { "Un peu de tout", "Veut souvent jouer", "Adore les câlins", "Toujours faim", "Aime faire la sieste" };
        public static int StageAt(double ageDays, int lifespanDays)
        {
            double f = ageDays / Math.Max(1, lifespanDays); int s = 0;
            for (int i = 0; i < StageStart.Length; i++) if (f >= StageStart[i]) s = i;
            return s;
        }
        public void PlaceAge(int stage, int lifespanDays) { BornAt = Program.NowMs() - (long)(Math.Max(1, lifespanDays) * 86400000.0 * StageStart[Math.Max(0, Math.Min(8, stage))]) - 60000; AgeSet = true; Stage = StageAt(AgeDays, lifespanDays); }
        // changing the lifespan keeps how far along she is
        public void ChangeLifespan(int oldDays, int newDays) { double f = AgeDays / Math.Max(1, oldDays); BornAt = Program.NowMs() - (long)(f * Math.Max(1, newDays) * 86400000.0); Stage = StageAt(AgeDays, newDays); }
        public static readonly string[] FoodKeys = { "mouche", "sauterelle", "libellule", "doree" };
        public static readonly string[] FoodNames = { "Mouche", "Sauterelle", "Libellule", "Libellule dorée" };
        public static readonly int[] FoodPrice = { 0, 5, 8, 25 };
        public const int MedicinePrice = 15;

        public static string FilePath { get { return Path.Combine(Program.DataDir, "pet.ini"); } }
        public int Count(string k) { int v; return Items.TryGetValue(k, out v) ? v : 0; }
        public void Add(string k, int n) { Items[k] = Math.Max(0, Count(k) + n); }
        public bool Neglected { get { return Joy < 15 || (Food < 10 && Clean < 25); } }
        public int Dirt { get { return Clean >= 75 ? 0 : (int)Math.Ceiling((75 - Clean) / 9.0); } }     // 0..9 little mud spots
        public string StageName { get { return StageNames[Math.Max(0, Math.Min(StageNames.Length - 1, Stage))]; } }
        public double AgeDays { get { return (Program.NowMs() - BornAt) / 86400000.0; } }

        static double C(double v) { return v < 0 ? 0 : (v > 100 ? 100 : v); }

        // called about once per second while Pistache is visible and alive
        public void Tick(double seconds, bool sleeping, bool claudeBusy, int lifespanDays)
        {
            double m = seconds / 60.0;
            RunMinutes += m;
            Food = C(Food - (Personality == 3 ? 1.3 : 0.9) * m);
            Joy = C(Joy - (claudeBusy ? 0.15 : 0.35) * (Personality == 1 || Personality == 2 ? 1.3 : 1) * m);
            Energy = C(Energy + (sleeping ? 2.5 : -0.15 * (Personality == 4 ? 1.6 : 1)) * m);
            Clean = C(Clean - 0.2 * m);
            // growth: company time, faster when she is well looked after
            double care = (Food + Joy + Energy + Clean) / 400.0;
            Xp += m * (0.5 + care) * (Sick ? 0.3 : 1);
            if (AgeSet) Stage = StageAt(AgeDays, lifespanDays);
            // illness: very hungry or very dirty for a long time
            if (Food < 10 || Clean < 10) LowMinutes += m; else LowMinutes = Math.Max(0, LowMinutes - m * 2);
            if (!Sick && LowMinutes > 30) { Sick = true; SickMinutes = 0; }
            if (Sick) { SickMinutes += m; Energy = C(Energy - 0.4 * m); if (Food > 50 && Clean > 50 && Joy > 50 && SickMinutes > 10) Sick = false; }
        }

        public void Feed(int food)       // food index (FoodKeys)
        {
            Feeds++;
            double[] f = { 10, 22, 18, 35 }, j = { 2, 6, 14, 30 };
            Food = C(Food + f[food]); Joy = C(Joy + j[food]);
            if (food == 0) Flies++;
            if (food == 3) Coins += 10;
            if (Personality == 3) Joy = C(Joy + 5);
            if (Craving == FoodKeys[food] && Program.NowMs() < CravingUntil) { Joy = C(Joy + 20); Coins += 5; Craving = null; }
            CheckBadges();
        }
        public void Rubbed(double seconds) { Joy = C(Joy + seconds * (Personality == 2 ? 8 : 4)); if (Craving == "calin") { Joy = C(Joy + 15); Coins += 3; Craving = null; } }
        public void Played() { if (Craving == "jeu") { Joy = C(Joy + 15); Coins += 3; Craving = null; } if (Personality == 1) { Joy = C(Joy + 5); if (Balls % 2 == 0) Coins += 1; } Balls++; Joy = C(Joy + 6); Energy = C(Energy - 1.5); if (Balls % 3 == 0) Coins += 1; CheckBadges(); }
        public void Scored(bool ball) { Hoops++; Joy = C(Joy + (ball ? 6 : 10)); Coins += ball ? 1 : 2; CheckBadges(); }
        public void Bounced() { Bounces++; Joy = C(Joy + 3); Energy = C(Energy - 1); }
        public void PoppedBubble() { Joy = C(Joy + 1.5); }
        public void Washed(double amount) { Clean = C(Clean + amount); }
        public void ShowerDone() { Showers++; Joy = C(Joy + 8); CheckBadges(); }
        public void Thrown(bool rough) { Throws++; Clean = C(Clean - (rough ? 6 : 2)); Joy = C(Joy - (rough ? 5 : 1)); CheckBadges(); }
        public void ClaudeDone(bool longTask) { Tasks++; Coins += longTask ? 5 : 2; Joy = C(Joy + 3); CheckBadges(); }
        public void FileEaten() { Files++; Food = C(Food + 3); CheckBadges(); }
        public bool Heal() { if (Count("medicament") <= 0) return false; Add("medicament", -1); Sick = false; LowMinutes = 0; Energy = C(Energy + 20); return true; }
        public bool Buy(string key, int price) { if (Coins < price) return false; Coins -= price; Add(key, 1); return true; }

        // a craving now and then (a specific treat), for 10 minutes
        public void UpdateCraving(long now, Random rnd)
        {
            if (NextCraving == 0) NextCraving = now + (20 + rnd.Next(30)) * 60000L;
            if (Craving != null && now > CravingUntil) Craving = null;
            if (Craving == null && now > NextCraving) { Craving = rnd.Next(3) == 0 ? "libellule" : "sauterelle"; if (Personality == 1 && rnd.Next(2) == 0) Craving = "jeu"; if (Personality == 2 && rnd.Next(2) == 0) Craving = "calin"; CravingUntil = now + 10 * 60000L; NextCraving = now + (30 + rnd.Next(40)) * 60000L; }
        }

        public static readonly string[][] BadgeList = {
            new[] { "flies10", "Premières mouches", "10 mouches gobées" }, new[] { "flies100", "Gourmande", "100 mouches gobées" },
            new[] { "files10", "Mange-papier", "10 fichiers avalés" }, new[] { "shower10", "Propre comme un sou neuf", "10 douches" },
            new[] { "balls20", "Joueuse", "20 balles attrapées" }, new[] { "throws20", "Survivante", "lancée 20 fois" },
            new[] { "tasks50", "Copine de Claude", "50 tâches de Claude" }, new[] { "adult", "Grande grenouille", "devenue adulte" },
            new[] { "hoops10", "Basketteuse", "10 paniers marqués" },
        };
        public void CheckBadges()
        {
            if (Flies >= 10) Badges.Add("flies10"); if (Flies >= 100) Badges.Add("flies100");
            if (Files >= 10) Badges.Add("files10"); if (Showers >= 10) Badges.Add("shower10");
            if (Balls >= 20) Badges.Add("balls20"); if (Throws >= 20) Badges.Add("throws20");
            if (Tasks >= 50) Badges.Add("tasks50"); if (Stage >= 4) Badges.Add("adult"); if (Hoops >= 10) Badges.Add("hoops10");
        }

        // ---------------------------------------------------------- save / load
        public void Save()
        {
            try
            {
                var ci = CultureInfo.InvariantCulture; var sb = new StringBuilder();
                Action<string, object> w = delegate (string k, object v) { sb.Append(k).Append('=').Append(Convert.ToString(v, ci)).Append("\r\n"); };
                w("name", Name.Replace("\r", "").Replace("\n", "")); w("created", Created ? 1 : 0); w("ageSet", AgeSet ? 1 : 0); w("personality", Personality); w("stage", Stage); w("xp", Xp); w("bornAt", BornAt); w("runMinutes", RunMinutes);
                w("food", Food); w("joy", Joy); w("energy", Energy); w("clean", Clean); w("sick", Sick ? 1 : 0); w("sickMinutes", SickMinutes); w("lowMinutes", LowMinutes);
                w("savedAt", Program.NowMs()); w("coins", Coins); w("skin", Skin); w("pattern", Pattern); w("patternColor", PatternColor); w("eyes", Eyes); w("belly", Belly); w("glasses", Glasses ?? ""); w("showerHead", ShowerHead ?? ""); w("scarf", Scarf ?? ""); w("bow", Bow ?? ""); w("ballSkin", BallSkin ?? ""); w("ballSize", BallSize); w("outfit", Outfit ?? ""); w("mask", Mask ?? ""); w("decos", Decos ?? ""); w("trampColor", TrampColor ?? ""); w("bed", Bed ?? "");
                w("flies", Flies); w("files", Files); w("showers", Showers); w("balls", Balls); w("throws", Throws); w("tasks", Tasks); w("feeds", Feeds); w("hoops", Hoops); w("bounces", Bounces);
                foreach (var kv in Items) w("item." + kv.Key, kv.Value);
                w("badges", string.Join(",", Badges));
                File.WriteAllText(FilePath, sb.ToString());
            }
            catch { }
        }
        public static Pet Load()
        {
            var p = new Pet();
            try
            {
                if (!File.Exists(FilePath)) return p;
                var ci = CultureInfo.InvariantCulture;
                foreach (string line in File.ReadAllLines(FilePath))
                {
                    int i = line.IndexOf('='); if (i <= 0) continue;
                    string k = line.Substring(0, i), v = line.Substring(i + 1);
                    Func<double> D = delegate { return double.Parse(v, ci); };
                    Func<int> I = delegate { return int.Parse(v, ci); };
                    try
                    {
                        if (k.StartsWith("item.")) { p.Items[k.Substring(5)] = I(); continue; }
                        switch (k)
                        {
                            case "name": p.Name = v; break; case "created": p.Created = v == "1"; break; case "ageSet": p.AgeSet = v == "1"; break; case "personality": p.Personality = I(); break; case "stage": p.Stage = I(); break;
                            case "xp": p.Xp = D(); break; case "bornAt": p.BornAt = long.Parse(v, ci); break; case "runMinutes": p.RunMinutes = D(); break;
                            case "food": p.Food = D(); break; case "joy": p.Joy = D(); break; case "energy": p.Energy = D(); break; case "clean": p.Clean = D(); break;
                            case "sick": p.Sick = v == "1"; break; case "sickMinutes": p.SickMinutes = D(); break; case "lowMinutes": p.LowMinutes = D(); break;
                            case "coins": p.Coins = I(); break; case "savedAt": p.SavedAt = long.Parse(v, ci); break; case "skin": p.Skin = I(); break; case "pattern": p.Pattern = I(); break;
                            case "patternColor": p.PatternColor = I(); break; case "eyes": p.Eyes = I(); break; case "belly": p.Belly = I(); break; case "glasses": p.Glasses = v; break; case "showerHead": p.ShowerHead = v; break; case "scarf": p.Scarf = v; break; case "bow": p.Bow = v; break; case "ballSkin": p.BallSkin = v; break; case "ballSize": p.BallSize = I(); break; case "outfit": p.Outfit = v; break; case "mask": p.Mask = v; break; case "decos": p.Decos = v; break; case "trampColor": p.TrampColor = v; break; case "bed": p.Bed = v; break;
                            case "flies": p.Flies = I(); break; case "files": p.Files = I(); break; case "showers": p.Showers = I(); break;
                            case "balls": p.Balls = I(); break; case "throws": p.Throws = I(); break; case "tasks": p.Tasks = I(); break; case "feeds": p.Feeds = I(); break; case "hoops": p.Hoops = I(); break; case "bounces": p.Bounces = I(); break;
                            case "badges": foreach (var b in v.Split(',')) if (b.Length > 0) p.Badges.Add(b); break;
                        }
                    }
                    catch { }
                }
            }
            catch { }
            // she slept while Pistache was closed: energy comes back (other needs stay as they were)
            if (p.SavedAt > 0) { double hours = (Program.NowMs() - p.SavedAt) / 3600000.0; if (hours > 0.1) p.Energy = C(p.Energy + hours * 25); }
            return p;
        }
    }
}
