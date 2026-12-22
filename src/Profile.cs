using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace GoApp
{
    /// <summary>赢一盘后的结算结果，供界面做横幅、飘字和音效。</summary>
    public class WinResult
    {
        public int StarGain;
        public bool LevelUp;
        public int OldLevel;
        public int NewLevel;
        public int StarTotal;
        public int Streak;
        public List<string> NewBadges = new List<string>();
        public bool LostStreakReset;
    }

    /// <summary>成长档案：星星、段位、连胜、战绩、徽章。全部存 %APPDATA%\GoApp\ 下的纯文本，可备份可删。</summary>
    public class Profile
    {
        public const int StarsPerLevel = 5;
        public const int MaxLevel = 10;
        public const int BadgeCount = 12;

        private static readonly string[] LevelZh = {
            "入门", "10 级", "9 级", "8 级", "7 级", "6 级",
            "5 级", "4 级", "3 级", "2 级", "初段"
        };

        private static readonly string[] BadgeZh = {
            "首胜", "三连胜", "五连胜", "赢过 5 档", "赢过 8 档", "赢过 10 档",
            "下满 10 盘", "下满 50 盘", "下满 100 盘", "提子 50", "零封对手", "升到初段"
        };

        private static readonly string[] BadgeNoteZh = {
            "赢下第一盘", "连赢 3 盘", "连赢 5 盘",
            "在 5 档以上赢一盘", "在 8 档以上赢一盘", "在 10 档赢一盘",
            "累计下满 10 盘", "累计下满 50 盘", "累计下满 100 盘",
            "累计提子 50 颗", "对手一颗子都没提到", "段位升到初段"
        };

        private static readonly string[] TierZh = {
            "木牌", "青铜", "白银", "黄金", "铂金", "钻石", "大师", "王者"
        };

        /// <summary>按当前语言输出段位名（调用处写法不变，切换语言即时生效）。</summary>
        public static string[] LevelNames { get { return Tr(LevelZh); } }
        public static string[] BadgeNames { get { return Tr(BadgeZh); } }
        public static string[] BadgeNotes { get { return Tr(BadgeNoteZh); } }
        public static string[] TierNames { get { return Tr(TierZh); } }

        private static string[] Tr(string[] zh)
        {
            string[] r = new string[zh.Length];
            for (int i = 0; i < zh.Length; i++) r[i] = Lang.T(zh[i]);
            return r;
        }

        public int Stars;
        public int Games;
        public int Wins;
        public int Losses;
        public int WinStreak;
        public int BestStreak;
        public int LossStreak;
        public int BestLevel;
        public int Moves;         // 累计手数
        public int Captures;      // 累计提子数
        public bool[] Badges = new bool[BadgeCount];
        public int Lp = 1000;     // 天梯分
        public int PeakLp = 1000; // 历史最高天梯分

        // ---------- 天梯（按天梯分划段位、算排名） ----------
        private static readonly int[] TierMin = { 0, 900, 1100, 1300, 1500, 1700, 1900, 2100 };

        public static int TierIndex(int lp)
        {
            int idx = 0;
            for (int i = 0; i < TierMin.Length; i++) if (lp >= TierMin[i]) idx = i;
            return idx;
        }

        public static int TierMinLp(int tier)
        {
            if (tier < 0) tier = 0;
            if (tier >= TierMin.Length) tier = TierMin.Length - 1;
            return TierMin[tier];
        }

        public static int TierNextLp(int tier)
        {
            int next = tier + 1;
            if (next >= TierMin.Length) return TierMin[TierMin.Length - 1] + 320;
            if (next < 0) next = 0;
            return TierMin[next];
        }

        /// <summary>把分数换算成"10 万人天梯"里的名次：分数越高名次越靠前。</summary>
        public static int RankOf(int lp)
        {
            double x = (lp - 1500) / 300.0;
            double phi = 1.0 / (1.0 + Math.Exp(-1.7 * x));
            int r = (int)Math.Round((1 - phi) * 100000) + 1;
            if (r < 1) r = 1;
            if (r > 100000) r = 100000;
            return r;
        }

        /// <summary>一盘之后的天梯分变化：Elo，赢了涨得多、输了跌得少（孩子不能被打跑）。</summary>
        public static int ApplyLp(int lp, int level, bool win)
        {
            int opp = 700 + level * 160;                       // 1 档约 860，10 档约 2300
            double expect = 1.0 / (1.0 + Math.Pow(10, (opp - lp) / 400.0));
            double change = win ? 32.0 * (1.0 - expect) : -32.0 * expect * 0.62;
            int d = (int)Math.Round(change);
            if (win && d < 1) d = 1;
            if (!win && d > -1) d = -1;
            int v = lp + d;
            if (v < 100) v = 100;
            if (v > 3000) v = 3000;
            return v;
        }

        private static string Dir
        {
            get
            {
                string d = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GoApp");
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
                return d;
            }
        }

        public static string ProfilePath { get { return Path.Combine(Dir, "profile.txt"); } }
        public static string HistoryPath { get { return Path.Combine(Dir, "history.txt"); } }
        public static string CurrentPath { get { return Path.Combine(Dir, "current.gog"); } }

        public int LevelIndex
        {
            get
            {
                int v = Stars / StarsPerLevel;
                if (v > MaxLevel) v = MaxLevel;
                return v;
            }
        }

        public string LevelName { get { return LevelNames[LevelIndex]; } }

        /// <summary>当前段位里已经攒了几颗星（0~4）。</summary>
        public int StarInLevel
        {
            get
            {
                if (LevelIndex >= MaxLevel) return StarsPerLevel;
                return Stars % StarsPerLevel;
            }
        }

        /// <summary>再赢几盘（按 1 星/盘算）能升一段。</summary>
        public int NeedForNext
        {
            get
            {
                if (LevelIndex >= MaxLevel) return 0;
                return StarsPerLevel - StarInLevel;
            }
        }

        public double WinRate { get { return Games <= 0 ? 0 : (Wins * 100.0 / Games); } }

        public int BadgeCountGot
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Badges.Length; i++) if (Badges[i]) n++;
                return n;
            }
        }

        // ---------------- 存取 ----------------

        public static Profile Load()
        {
            Profile p = new Profile();
            try
            {
                if (File.Exists(ProfilePath))
                {
                    string[] lines = File.ReadAllLines(ProfilePath, Encoding.UTF8);
                    foreach (string raw in lines)
                    {
                        string line = raw.Trim();
                        if (line.Length == 0 || line[0] == '#') continue;
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string k = line.Substring(0, eq).Trim();
                        string v = line.Substring(eq + 1).Trim();
                        int iv;
                        int.TryParse(v, out iv);
                        if (k == "stars") p.Stars = iv;
                        else if (k == "games") p.Games = iv;
                        else if (k == "wins") p.Wins = iv;
                        else if (k == "losses") p.Losses = iv;
                        else if (k == "winstreak") p.WinStreak = iv;
                        else if (k == "beststreak") p.BestStreak = iv;
                        else if (k == "lossstreak") p.LossStreak = iv;
                        else if (k == "bestlevel") p.BestLevel = iv;
                        else if (k == "moves") p.Moves = iv;
                        else if (k == "captures") p.Captures = iv;
                        else if (k == "lp") p.Lp = iv;
                        else if (k == "peaklp") p.PeakLp = iv;
                        else if (k.StartsWith("badge"))
                        {
                            int bi;
                            if (int.TryParse(k.Substring(5), out bi) && bi >= 0 && bi < BadgeCount)
                                p.Badges[bi] = (iv != 0);
                        }
                    }
                }
            }
            catch { }
            return p;
        }

        public void Save()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# 围棋人机对战 · 成长档案（纯文本，可备份；删掉本文件即从头开始）");
                sb.AppendLine("stars=" + Stars);
                sb.AppendLine("games=" + Games);
                sb.AppendLine("wins=" + Wins);
                sb.AppendLine("losses=" + Losses);
                sb.AppendLine("winstreak=" + WinStreak);
                sb.AppendLine("beststreak=" + BestStreak);
                sb.AppendLine("lossstreak=" + LossStreak);
                sb.AppendLine("bestlevel=" + BestLevel);
                sb.AppendLine("moves=" + Moves);
                sb.AppendLine("captures=" + Captures);
                sb.AppendLine("lp=" + Lp);
                sb.AppendLine("peaklp=" + PeakLp);
                for (int i = 0; i < BadgeCount; i++)
                    sb.AppendLine("badge" + i + "=" + (Badges[i] ? 1 : 0));
                File.WriteAllText(ProfilePath, sb.ToString(), new UTF8Encoding(true));
            }
            catch { }
        }

        // ---------------- 结算 ----------------

        /// <summary>赢一盘。返回加了几个星、是否升段、解锁了哪些徽章。</summary>
        public WinResult AddWin(int level, int moves, double diff, int myCaptures, int oppCaptures)
        {
            WinResult r = new WinResult();
            r.OldLevel = LevelIndex;
            r.LostStreakReset = LossStreak > 0;

            int gain = 1;
            if (level >= 5) gain++;
            if (level >= 8) gain++;
            if (WinStreak + 1 >= 3) gain++;
            r.StarGain = gain;

            Stars += gain;
            Games++;
            Wins++;
            WinStreak++;
            LossStreak = 0;
            Moves += moves;
            Captures += myCaptures;
            if (WinStreak > BestStreak) BestStreak = WinStreak;
            if (level > BestLevel) BestLevel = level;

            r.Streak = WinStreak;
            r.StarTotal = Stars;
            r.NewLevel = LevelIndex;
            r.LevelUp = r.NewLevel > r.OldLevel;

            Unlock(0, Wins >= 1, r);
            Unlock(1, BestStreak >= 3, r);
            Unlock(2, BestStreak >= 5, r);
            Unlock(3, level >= 5, r);
            Unlock(4, level >= 8, r);
            Unlock(5, level >= 10, r);
            Unlock(6, Games >= 10, r);
            Unlock(7, Games >= 50, r);
            Unlock(8, Games >= 100, r);
            Unlock(9, Captures >= 50, r);
            Unlock(10, oppCaptures == 0 && moves >= 20, r);
            Unlock(11, LevelIndex >= MaxLevel, r);

            Save();
            return r;
        }

        /// <summary>输一盘：不扣星、不断连胜以外的任何东西，只累计场次。</summary>
        public void AddLoss(int level, int moves, int myCaptures)
        {
            Games++;
            Losses++;
            LossStreak++;
            WinStreak = 0;
            Moves += moves;
            Captures += myCaptures;
            UnlockSilent(6, Games >= 10);
            UnlockSilent(7, Games >= 50);
            UnlockSilent(8, Games >= 100);
            UnlockSilent(9, Captures >= 50);
            Save();
        }

        private void Unlock(int idx, bool cond, WinResult r)
        {
            if (!cond || Badges[idx]) return;
            Badges[idx] = true;
            r.NewBadges.Add(BadgeNames[idx]);
        }

        private void UnlockSilent(int idx, bool cond)
        {
            if (cond) Badges[idx] = true;
        }

        // ---------------- 对局历史 ----------------

        public void AppendHistory(int level, bool black, bool win, double diff, int moves, int minutes)
        {
            try
            {
                string line = string.Format(CultureInfo.InvariantCulture,
                    "{0:yyyy-MM-dd HH:mm}|{1}|{2}|{3}|{4:0.0}|{5}|{6}",
                    DateTime.Now, level, black ? "黑" : "白", win ? "胜" : "负", diff, moves, minutes);
                List<string> lines = new List<string>();
                if (File.Exists(HistoryPath)) lines.AddRange(File.ReadAllLines(HistoryPath, Encoding.UTF8));
                lines.Add(line);
                while (lines.Count > 50) lines.RemoveAt(0);
                File.WriteAllLines(HistoryPath, lines.ToArray(), new UTF8Encoding(true));
            }
            catch { }
        }

        /// <summary>最近 n 盘，越近越靠后。</summary>
        public static List<string[]> RecentHistory(int n)
        {
            List<string[]> res = new List<string[]>();
            try
            {
                if (!File.Exists(HistoryPath)) return res;
                string[] all = File.ReadAllLines(HistoryPath, Encoding.UTF8);
                int start = Math.Max(0, all.Length - n);
                for (int i = start; i < all.Length; i++)
                {
                    if (all[i].Trim().Length == 0) continue;
                    res.Add(all[i].Split('|'));
                }
            }
            catch { }
            return res;
        }

        // ---------------- 未下完的棋 ----------------

        public static void SaveCurrent(int level, int humanColor, double komi, List<int[]> history)
        {
            SaveCurrent(level, humanColor, komi, history, 0);
        }

        /// <summary>hcp = 本局让子数（0 = 不让）。续盘时要还原，否则让子会丢、手数会对不上。</summary>
        public static void SaveCurrent(int level, int humanColor, double komi, List<int[]> history, int hcp)
        {
            try
            {
                if (history == null || history.Count < 2) { ClearCurrent(); return; }
                StringBuilder sb = new StringBuilder();
                sb.AppendFormat(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}", level, humanColor, komi, hcp);
                for (int i = 0; i < history.Count; i++)
                {
                    int[] h = history[i];
                    sb.AppendFormat(CultureInfo.InvariantCulture, ";{0},{1},{2}", h[0], h[1], h[2]);
                }
                File.WriteAllText(CurrentPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }

        public static void ClearCurrent()
        {
            try { if (File.Exists(CurrentPath)) File.Delete(CurrentPath); }
            catch { }
        }

        /// <summary>读回未下完的棋：level / humanColor / komi / 全部手数。没有则返回 null。</summary>
        public static object[] LoadCurrent()
        {
            try
            {
                if (!File.Exists(CurrentPath)) return null;
                string txt = File.ReadAllText(CurrentPath, Encoding.UTF8).Trim();
                if (txt.Length == 0) return null;
                string[] parts = txt.Split(';');
                if (parts.Length < 3) return null;
                string[] head = parts[0].Split('|');
                if (head.Length < 3) return null;
                int level = int.Parse(head[0], CultureInfo.InvariantCulture);
                int hc = int.Parse(head[1], CultureInfo.InvariantCulture);
                double komi = double.Parse(head[2], CultureInfo.InvariantCulture);
                int hcp = 0;
                if (head.Length >= 4) { int.TryParse(head[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out hcp); }
                List<int[]> hist = new List<int[]>();
                for (int i = 1; i < parts.Length; i++)
                {
                    string s = parts[i].Trim();
                    if (s.Length == 0) continue;
                    string[] xyz = s.Split(',');
                    if (xyz.Length < 3) continue;
                    hist.Add(new int[] {
                        int.Parse(xyz[0], CultureInfo.InvariantCulture),
                        int.Parse(xyz[1], CultureInfo.InvariantCulture),
                        int.Parse(xyz[2], CultureInfo.InvariantCulture) });
                }
                if (hist.Count < 1) return null;
                return new object[] { level, hc, komi, hist, hcp };
            }
            catch { return null; }
        }
    }
}
