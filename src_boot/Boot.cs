using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace WeiqiAI.Boot
{
    /// <summary>
    /// 单文件版引导器：exe 内嵌 payload.zip（主程序 + KataGo 引擎 + 模型 + 音效 + 头像）。
    /// 首次运行解压到 %LOCALAPPDATA%\WeiqiAI\app-版本号\，之后直接启动内部主程序。
    /// 战绩、天梯、设置存在 %APPDATA%\GoApp，不随解压目录变化。
    /// </summary>
    static class Boot
    {
        private const string AppVersion = "2.10.0";
        private const string PayloadRes = "payload.zip";

        private static volatile string err;
        private static Splash splash;

        [STAThread]
        static int Main(string[] args)
        {
            string root = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WeiqiAI");
            string appDir = Path.Combine(root, "app-" + AppVersion);
            string exePath = Path.Combine(appDir, "WeiqiAI.exe");
            string okFlag = Path.Combine(appDir, ".ok");

            bool ready = File.Exists(exePath) && File.Exists(okFlag);
            if (!ready)
            {
                using (Mutex mu = new Mutex(false, "Local\\WeiqiAI_Bootstrap"))
                {
                    bool locked = false;
                    try { locked = mu.WaitOne(TimeSpan.FromMinutes(5)); }
                    catch (AbandonedMutexException) { locked = true; }
                    try
                    {
                        // 等锁期间别的实例可能已经解压好了
                        ready = File.Exists(exePath) && File.Exists(okFlag);
                        if (!ready)
                        {
                            if (!locked) err = "另一个程序实例正在准备组件，请稍后再试。";
                            else
                            {
                                Application.EnableVisualStyles();
                                Application.SetCompatibleTextRenderingDefault(false);
                                splash = new Splash();
                                Thread t = new Thread(delegate() { DoExtract(root, appDir); });
                                t.IsBackground = true;
                                t.Start();
                                Application.Run(splash);
                                ready = err == null && File.Exists(exePath) && File.Exists(okFlag);
                            }
                        }
                    }
                    finally { if (locked) { try { mu.ReleaseMutex(); } catch { } } }
                }
            }

            if (!ready)
            {
                MessageBox.Show(
                    "无法准备运行所需的组件。\n\n" + (err == null ? "未知错误" : err) +
                    "\n\n可稍后再试；若反复失败，请确认磁盘空间充足（需约 200 MB）。",
                    "围棋人机对战", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 2;
            }

            return Launch(exePath, appDir, args);
        }

        /// <summary>把内嵌 payload.zip 解到临时目录，成功后整体换名。</summary>
        private static void DoExtract(string root, string appDir)
        {
            string tmp = appDir + ".tmp";
            try
            {
                Directory.CreateDirectory(root);
                if (Directory.Exists(tmp)) TryDeleteTree(tmp);
                Directory.CreateDirectory(tmp);

                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(PayloadRes))
                {
                    if (s == null) throw new Exception("程序包不完整，找不到内嵌的资源数据。");
                    using (ZipArchive z = new ZipArchive(s, ZipArchiveMode.Read))
                    {
                        long total = 0;
                        foreach (ZipArchiveEntry e in z.Entries) total += e.Length;
                        long done = 0;
                        int n = 0;
                        foreach (ZipArchiveEntry e in z.Entries)
                        {
                            string rel = e.FullName.Replace('/', '\\');
                            string dest = Path.Combine(tmp, rel);
                            if (e.Name.Length == 0) { Directory.CreateDirectory(dest); continue; }
                            string d = Path.GetDirectoryName(dest);
                            if (!string.IsNullOrEmpty(d)) Directory.CreateDirectory(d);
                            e.ExtractToFile(dest, true);
                            done += e.Length;
                            n++;
                            if (splash != null && (n % 8 == 0 || done >= total)) splash.Report(done, total, e.Name);
                        }
                    }
                }

                File.WriteAllText(Path.Combine(tmp, ".ok"), AppVersion, new UTF8Encoding(false));

                // 主程序此时尚未启动，正常不会占用；仍失败则退回带时间戳的新目录
                if (Directory.Exists(appDir))
                {
                    try { TryDeleteTree(appDir); }
                    catch
                    {
                        appDir = appDir + "-" + DateTime.Now.ToString("HHmmss");
                        if (Directory.Exists(appDir)) TryDeleteTree(appDir);
                    }
                }
                Directory.Move(tmp, appDir);
                CleanOldVersions(root, appDir);
                if (splash != null) splash.Finish(null);
            }
            catch (Exception ex)
            {
                err = ex.Message;
                try { if (Directory.Exists(tmp)) TryDeleteTree(tmp); } catch { }
                if (splash != null) splash.Finish(ex.Message);
            }
        }

        /// <summary>清掉旧版本解压目录，失败（被占用）就跳过。</summary>
        private static void CleanOldVersions(string root, string keep)
        {
            try
            {
                foreach (string d in Directory.GetDirectories(root, "app-*"))
                {
                    if (string.Equals(d.TrimEnd('\\'), keep.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) continue;
                    try { TryDeleteTree(d); } catch { }
                }
            }
            catch { }
        }

        private static void TryDeleteTree(string path)
        {
            if (!Directory.Exists(path)) return;
            // 清掉只读属性再删，避免 KataGo 解压出来的文件删不掉
            foreach (string f in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
            {
                try { File.SetAttributes(f, FileAttributes.Normal); } catch { }
            }
            Directory.Delete(path, true);
        }

        /// <summary>启动真正的程序，参数原样透传。</summary>
        private static int Launch(string exe, string dir, string[] args)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exe);
                psi.WorkingDirectory = dir;
                psi.UseShellExecute = false;
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < args.Length; i++)
                {
                    if (sb.Length > 0) sb.Append(' ');
                    if (args[i].IndexOf(' ') >= 0) sb.Append('"').Append(args[i]).Append('"');
                    else sb.Append(args[i]);
                }
                psi.Arguments = sb.ToString();
                Process.Start(psi);
                return 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("启动失败：" + ex.Message, "围棋人机对战", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 3;
            }
        }
    }

    /// <summary>首次解压时的进度窗。</summary>
    sealed class Splash : Form
    {
        private readonly Label title;
        private readonly Label info;
        private readonly ProgressBar bar;
        private string lastText = "";

        public Splash()
        {
            Text = "围棋人机对战 · 单文件版";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(420, 138);
            BackColor = Color.FromArgb(250, 247, 240);
            Font = new Font("Microsoft YaHei UI", 9f);
            ShowInTaskbar = true;

            title = new Label();
            title.Text = "首次运行，正在准备围棋引擎与语音素材";
            title.Font = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(90, 62, 32);
            title.AutoSize = false;
            title.SetBounds(22, 20, 380, 24);

            info = new Label();
            info.Text = "解压只需一次，请稍候…";
            info.ForeColor = Color.FromArgb(130, 118, 100);
            info.AutoSize = false;
            info.SetBounds(22, 52, 380, 20);

            bar = new ProgressBar();
            bar.SetBounds(22, 80, 376, 18);
            bar.Minimum = 0;
            bar.Maximum = 1000;
            bar.Style = ProgressBarStyle.Continuous;

            Controls.Add(title);
            Controls.Add(info);
            Controls.Add(bar);
        }

        public void Report(long done, long total, string name)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    int p = total <= 0 ? 0 : (int)(done * 1000 / total);
                    if (p < bar.Minimum) p = bar.Minimum;
                    if (p > bar.Maximum) p = bar.Maximum;
                    bar.Value = p;
                    string t = "正在解压 " + (done / 1048576) + " / " + (total / 1048576) + " MB";
                    if (t != lastText) { info.Text = t; lastText = t; }
                });
            }
            catch { }
        }

        public void Finish(string error)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    if (error == null)
                    {
                        bar.Value = bar.Maximum;
                        info.Text = "准备完成，正在启动…";
                    }
                    else
                    {
                        info.Text = "解压失败：" + error;
                    }
                    Close();
                });
            }
            catch { }
        }
    }
}
