using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace GoApp
{
    static class Program
    {
        /// <summary>--donate 启动参数：开窗后直接弹出打赏窗（截图与自检用）。</summary>
        public static bool AutoDonate = false;
        /// <summary>--about 启动参数：开窗后直接弹关于窗（截图与自检用）。</summary>
        public static bool AutoAbout = false;
        /// <summary>--stats 启动参数：开窗后直接弹战绩窗（截图与自检用）。</summary>
        public static bool AutoStats = false;
        /// <summary>--skin N 启动参数：开局用第 N 套皮肤（0~3，截图与自检用）。</summary>
        public static int StartSkin = -1;

        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--selftest") return SelfTest();
            if (args.Length > 0 && args[0] == "--play") return DemoPlay();
            if (args.Length > 0 && args[0] == "--gtp") return GtpTest();
            if (args.Length > 0 && args[0] == "--demo") return DemoUi();

            int hc = 0;
            bool pro = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--handicap" && i + 1 < args.Length) int.TryParse(args[i + 1], out hc);
                else if (args[i] == "--pro") pro = true;
                else if (args[i] == "--donate") AutoDonate = true;
                else if (args[i] == "--about") AutoAbout = true;
                else if (args[i] == "--stats") AutoStats = true;
                else if (args[i] == "--skin" && i + 1 < args.Length) int.TryParse(args[i + 1], out StartSkin);
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Lang.Load();      // 界面语言：读 %APPDATA%\GoApp\lang.txt；没有就按系统语言定，不认识的系统语言一律英文
            Application.Run(new MainForm(hc, pro));
            return 0;
        }

        private static System.Windows.Forms.Timer demoTimer;

        private static string Abs(string p)
        {
            if (p.Length == 0 || System.IO.Path.IsPathRooted(p)) return p;
            return System.IO.Path.GetFullPath(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, p));
        }

        /// <summary>界面自检：开局后自动摆几手并播放胜负动画。</summary>
        private static int DemoUi()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Lang.Load();
            MainForm f = new MainForm();
            demoTimer = new System.Windows.Forms.Timer();
            demoTimer.Interval = 800;
            demoTimer.Tick += new EventHandler(delegate
            {
                demoTimer.Stop();
                f.DemoResult();
            });
            f.Shown += new EventHandler(delegate { demoTimer.Start(); });
            Application.Run(f);
            return 0;
        }

        private static int DemoPlay()
        {
            Console.WriteLine("=== 8 档 AI 自战前 12 手（检查棋形是否合理）===");
            GoBoard g = new GoBoard();
            int side = 1;
            for (int i = 0; i < 12; i++)
            {
                AiEngine ai = new AiEngine(8, 7 + i);
                int[] mv = ai.Think(g, side);
                if (mv == null) { Console.WriteLine(string.Format("{0} pass", side == 1 ? "B" : "W")); g.Pass(side); }
                else
                {
                    string e; int c;
                    g.Play(mv[0], mv[1], side, out e, out c);
                    Console.WriteLine(string.Format("{0} {1}{2}", side == 1 ? "B" : "W", "ABCDEFGHJKLMNOPQRST"[mv[0]], 19 - mv[1]));
                }
                side = GoBoard.Opp(side);
            }
            Console.WriteLine("=== 结束 ===");
            return 0;
        }

        private static int GtpTest()
        {
            Console.WriteLine("=== KataGo 职业模式连接测试 ===");
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            string cfg = System.IO.Path.Combine(dir, "katago.txt");
            if (!System.IO.File.Exists(cfg))
            {
                Console.WriteLine("未找到 katago.txt：" + cfg);
                return 1;
            }
            string[] arr = System.IO.File.ReadAllLines(cfg);
            if (arr.Length < 3) { Console.WriteLine("katago.txt 需要三行"); return 1; }
            string exe = Abs(arr[0].Trim()), model = Abs(arr[1].Trim()), conf = Abs(arr[2].Trim());
            GtpEngine eng = new GtpEngine();
            string msg;
            Stopwatch sw = Stopwatch.StartNew();
            if (!eng.Start(exe, string.Format("gtp -model \"{0}\" -config \"{1}\"", model, conf), out msg))
            {
                Console.WriteLine("启动失败：" + msg);
                return 1;
            }
            Console.WriteLine(string.Format("启动耗时 {0:0.0}s，{1}", sw.Elapsed.TotalSeconds, msg));
            eng.Command("boardsize 19", 20000);
            eng.Command("komi 7.5", 5000);

            string[] blackMoves = new string[] { "D4", "Q16", "D16", "Q4", "F3" };
            for (int i = 0; i < blackMoves.Length; i++)
            {
                eng.Command("play B " + blackMoves[i], 20000);
                sw = Stopwatch.StartNew();
                string r = eng.GenMove(2, 120000);
                double sec = sw.Elapsed.TotalSeconds;
                int gx, gy;
                bool ok = GtpEngine.FromGtp(r, out gx, out gy);
                Console.WriteLine(string.Format("黑 {0} -> 白应 {1}（{2:0.0}s，合法={3}）", blackMoves[i], r, sec, ok));
                if (ok) eng.Command(string.Format("play W {0}{1}", "ABCDEFGHJKLMNOPQRST"[gx], 19 - gy), 20000);
            }
            eng.Dispose();
            Console.WriteLine("=== 职业模式连接正常 ===");
            return 0;
        }

        private static int SelfTest()
        {
            int fails = 0;
            Console.WriteLine("=== 围棋引擎自检 ===");

            // 1. 提子
            GoBoard b = new GoBoard();
            string e; int c;
            b.Play(0, 1, 1, out e, out c);
            b.Play(1, 0, 1, out e, out c);
            b.Play(2, 1, 1, out e, out c);
            b.Play(5, 5, 2, out e, out c);
            b.Play(1, 1, 2, out e, out c);
            bool ok = b.Play(1, 2, 1, out e, out c);
            Console.WriteLine(string.Format("提子测试: 落子={0} 提子数={1} 期望1 -> {2}", ok, c, (ok && c == 1) ? "PASS" : "FAIL"));
            if (!(ok && c == 1)) fails++;

            // 2. 打劫
            GoBoard k = new GoBoard();
            k.Play(0, 1, 1, out e, out c);
            k.Play(1, 0, 1, out e, out c);
            k.Play(2, 1, 1, out e, out c);
            k.Play(0, 2, 2, out e, out c);
            k.Play(2, 2, 2, out e, out c);
            k.Play(1, 3, 2, out e, out c);
            k.Play(1, 1, 2, out e, out c);
            k.Play(5, 5, 2, out e, out c);
            bool cap2 = k.Play(1, 2, 1, out e, out c);
            bool koSet = k.KoPoint == GoBoard.Idx(1, 1);
            string e2;
            int c2;
            bool koRejected = !k.Play(1, 1, 2, out e2, out c2);
            Console.WriteLine(string.Format("打劫测试: 提子={0} 劫点{1} 立即回提被拒={2} -> {3}",
                cap2, koSet, koRejected, (cap2 && koSet && koRejected) ? "PASS" : "FAIL"));
            if (!(cap2 && koSet && koRejected)) fails++;

            // 3. 自杀
            GoBoard s = new GoBoard();
            s.Play(0, 1, 2, out e, out c);
            s.Play(1, 0, 2, out e, out c);
            s.Play(2, 1, 2, out e, out c);
            s.Play(1, 2, 2, out e, out c);
            bool suicide = !s.Play(1, 1, 1, out e, out c);
            Console.WriteLine("自杀测试: " + (suicide ? "PASS" : "FAIL"));
            if (!suicide) fails++;

            // 4. 随机合法性压力
            GoBoard r = new GoBoard();
            Random rnd = new Random(1234);
            int legal = 0, illegal = 0, capTotal = 0;
            for (int i = 0; i < 800; i++)
            {
                int x = rnd.Next(19), y = rnd.Next(19);
                int col = (i % 2 == 0) ? 1 : 2;
                int cc;
                if (r.Play(x, y, col, out e, out cc)) { legal++; capTotal += cc; }
                else illegal++;
            }
            Console.WriteLine(string.Format("随机落子: 成功={0} 失败={1} 累计提子={2} -> {3}", legal, illegal, capTotal, illegal > 0 ? "PASS" : "WARN"));
            int bt, wt, bs, ws;
            double sc = r.Score(7.5, out bt, out wt, out bs, out ws);
            Console.WriteLine(string.Format("数子: 黑{0}子+{1}目 白{2}子+{3}目 差={4:0.0}", bs, bt, ws, wt, sc));

            // 5. AI 自战速度
            GoBoard g = new GoBoard();
            int side = 1;
            long totalMs = 0;
            Stopwatch sw = Stopwatch.StartNew();
            for (int i = 0; i < 20; i++)
            {
                AiEngine ai = new AiEngine(5, 100 + i);
                long t0 = sw.ElapsedMilliseconds;
                int[] mv = ai.Think(g, side);
                totalMs += sw.ElapsedMilliseconds - t0;
                if (mv == null) { g.Pass(side); }
                else
                {
                    if (!g.Play(mv[0], mv[1], side, out e, out c))
                    {
                        Console.WriteLine("AI 返回非法着法 FAIL");
                        fails++;
                        break;
                    }
                }
                side = GoBoard.Opp(side);
            }
            Console.WriteLine(string.Format("AI 自战 20 手: 总耗时 {0} ms，平均 {1} ms/手", totalMs, totalMs / 20));

            Console.WriteLine(fails == 0 ? "=== 全部通过 ===" : string.Format("=== 失败 {0} 项 ===", fails));
            return fails == 0 ? 0 : 1;
        }
    }
}
