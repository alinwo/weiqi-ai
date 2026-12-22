using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace GoApp
{
    /// <summary>通过 GTP 协议外挂 KataGo 等职业级引擎。</summary>
    public class GtpEngine : IDisposable
    {
        private Process proc;
        private BlockingCollection<string> lines = new BlockingCollection<string>();
        private Thread reader;
        private const string Cols = "ABCDEFGHJKLMNOPQRST";

        public bool IsRunning
        {
            get { try { return proc != null && !proc.HasExited; } catch { return false; } }
        }

        public bool Start(string exe, string arguments, out string msg)
        {
            msg = "";
            try
            {
                if (!File.Exists(exe)) { msg = "找不到引擎文件：" + exe; return false; }
                ProcessStartInfo psi = new ProcessStartInfo(exe, arguments);
                psi.UseShellExecute = false;
                psi.RedirectStandardInput = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.CreateNoWindow = true;
                string dir = Path.GetDirectoryName(exe);
                if (!string.IsNullOrEmpty(dir)) psi.WorkingDirectory = dir;
                proc = Process.Start(psi);
                reader = new Thread(new ThreadStart(ReadLoop));
                reader.IsBackground = true;
                reader.Start();
                Thread err = new Thread(new ThreadStart(ErrLoop));
                err.IsBackground = true;
                err.Start();

                string r = Command("name", 240000);   // 首次运行要自调优，可能几分钟
                if (r == null) { msg = "引擎启动超时（模型加载较慢，可稍后再试）"; return false; }
                msg = "已连接引擎：" + r;
                return true;
            }
            catch (Exception ex)
            {
                msg = "启动失败：" + ex.Message;
                return false;
            }
        }

        private void ReadLoop()
        {
            try
            {
                string l;
                while ((l = proc.StandardOutput.ReadLine()) != null) lines.Add(l);
            }
            catch { }
        }

        private void ErrLoop()
        {
            try
            {
                while (proc.StandardError.ReadLine() != null) { }
            }
            catch { }
        }

        public string Command(string cmd, int timeoutMs)
        {
            if (proc == null) return null;
            try
            {
                proc.StandardInput.WriteLine(cmd);
                proc.StandardInput.Flush();
            }
            catch { return null; }

            Stopwatch sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                string line;
                if (lines.TryTake(out line, 200))
                {
                    if (line.StartsWith("=")) return line.Substring(1).Trim();
                    if (line.StartsWith("?")) return "ERR:" + line.Substring(1).Trim();
                    // 其它输出（日志）忽略
                }
                else
                {
                    // 引擎已经退出（如没有可用的 OpenCL 显卡、缺 DLL）就别干等到超时
                    try { if (proc.HasExited && lines.Count == 0) return null; }
                    catch { return null; }
                }
            }
            return null;
        }

        /// <summary>设置每手搜索次数（KataGo GTP 扩展命令 kata-set-param）。</summary>
        public void SetMaxVisits(int visits)
        {
            if (visits < 1) visits = 1;
            Command("kata-set-param maxVisits " + visits, 8000);
        }

        /// <summary>设置搜索线程数，线程越多单步算得越快。</summary>
        public void SetThreads(int n)
        {
            if (n < 1) n = 1;
            Command("kata-set-param numSearchThreads " + n, 8000);
        }

        /// <summary>
        /// 让 KataGo 做终局精算（会自己判死子），返回 "B+12.5" / "W+3.5" / "0" / null。
        /// </summary>
        public string FinalScore(int timeoutMs)
        {
            string r = Command("final_score", timeoutMs);
            if (r == null || r.StartsWith("ERR:")) return null;
            return r.Trim();
        }

        /// <summary>
        /// 让 KataGo 输出每点归属（ownership，正=黑，负=白），用于在棋盘上标地盘/死子。
        /// 解析 kata-analyze 的 info 行，返回长度 361 的数组；失败返回 null。
        /// </summary>
        public double[] AnalysisOwnership(int color, int waitMs)
        {
            if (proc == null) return null;
            string junk;
            while (lines.TryTake(out junk, 5)) { }
            try
            {
                proc.StandardInput.WriteLine("kata-analyze " + (color == 1 ? "B" : "W") + " 30 ownership true");
                proc.StandardInput.Flush();
            }
            catch { return null; }

            double[] best = null;
            int bestVisits = -1;
            Stopwatch sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < waitMs)
            {
                string line;
                if (!lines.TryTake(out line, 150)) continue;
                if (!line.StartsWith("info move")) continue;
                int idx = line.IndexOf(" ownership ");
                if (idx < 0) continue;
                double[] arr = ParseFloats(line.Substring(idx + 11), N * N);
                if (arr == null) continue;
                int visits = ParseVisits(line);
                if (visits > bestVisits) { bestVisits = visits; best = arr; }
                if (bestVisits >= 150) break;   // 够了，别浪费时间
            }

            // 打断分析，把后续输出排空，避免后面的命令被这些行干扰
            try { proc.StandardInput.WriteLine("protocol_version"); proc.StandardInput.Flush(); } catch { }
            Stopwatch drain = Stopwatch.StartNew();
            while (drain.ElapsedMilliseconds < 2000)
            {
                string l;
                if (!lines.TryTake(out l, 120)) continue;
                if (l.StartsWith("=") || l.StartsWith("?")) break;
            }
            return best;
        }

        private const int N = 19;

        private static int ParseVisits(string line)
        {
            int i = line.IndexOf(" visits ");
            if (i < 0) return 0;
            i += 8;
            int j = line.IndexOf(' ', i);
            string s = j < 0 ? line.Substring(i) : line.Substring(i, j - i);
            int v;
            return int.TryParse(s, out v) ? v : 0;
        }

        private static double[] ParseFloats(string s, int count)
        {
            double[] arr = new double[count];
            int k = 0, i = 0, n = s.Length;
            while (i < n && k < count)
            {
                while (i < n && s[i] == ' ') i++;
                int start = i;
                while (i < n && s[i] != ' ') i++;
                if (i == start) break;
                double v;
                if (!double.TryParse(s.Substring(start, i - start), System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out v)) return null;
                arr[k++] = v;
            }
            return k == count ? arr : null;
        }

        public string GenMove(int color, int timeoutMs)
        {
            string r = Command("genmove " + (color == 1 ? "B" : "W"), timeoutMs);
            if (r == null) return null;
            if (r.StartsWith("ERR:")) return null;
            return r.Trim();
        }

        public static string ToGtp(int x, int y)
        {
            return Cols[x].ToString() + (GoBoard.N - y).ToString();
        }

        public static bool FromGtp(string s, out int x, out int y)
        {
            x = -1; y = -1;
            if (string.IsNullOrEmpty(s)) return false;
            s = s.Trim().ToUpperInvariant();
            if (s == "PASS" || s == "RESIGN") return false;
            if (s.Length < 2) return false;
            int ci = Cols.IndexOf(s[0]);
            if (ci < 0) return false;
            int row;
            if (!int.TryParse(s.Substring(1), out row)) return false;
            x = ci;
            y = GoBoard.N - row;
            return x >= 0 && x < GoBoard.N && y >= 0 && y < GoBoard.N;
        }

        public void Dispose()
        {
            try
            {
                if (proc != null)
                {
                    try { proc.StandardInput.WriteLine("quit"); proc.StandardInput.Flush(); } catch { }
                    if (!proc.WaitForExit(1500)) proc.Kill();
                    proc.Dispose();
                }
            }
            catch { }
            proc = null;
        }
    }
}
