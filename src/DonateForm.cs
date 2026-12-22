using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace GoApp
{
    /// <summary>
    /// 打赏窗口：左边卡通形象，中间收款码，下面是以太坊主网 USDC / USDT 地址，底部可点链接。
    /// 收款码读程序目录或 %APPDATA%\GoApp 下的 donate.png / .jpg / .jpeg / .bmp；
    /// 赞助链接读同目录 donate.txt 的第一行（以 http 开头即变成可点链接），
    /// 数字货币地址读同目录 donate_crypto.txt 的第一行，都没有时用内置默认值。
    /// 全部功能免费，打赏纯自愿。
    /// </summary>
    public class DonateForm : Form
    {
        private static readonly Rectangle PicBox = new Rectangle(202, 200, 216, 216);
        private static readonly string[] PicNames = new string[] { "donate.png", "donate.jpg", "donate.jpeg", "donate.bmp" };

        /// <summary>没放 donate.txt 时的默认链接：项目主页（上面写着打赏方式）。</summary>
        public const string DefaultLink = "https://github.com/alinwo/weiqi-ai";

        /// <summary>没放 donate_crypto.txt 时的默认收款地址：以太坊主网 USDC / USDT。</summary>
        public const string DefaultCryptoAddr = "0x7B2cC9257BD2cEC8D19ED577FAC69BAab56d1B29";

        private PictureBox pic;
        private bool hasPic;

        public static void Open(IWin32Window owner)
        {
            using (DonateForm f = new DonateForm())
            {
                f.ShowDialog(owner);
            }
        }

        public DonateForm()
        {
            Text = "请我喝一杯咖啡";
            ClientSize = new Size(620, 700);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Microsoft YaHei", 9f);
            BackColor = Color.FromArgb(250, 248, 243);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);

            Label body = new Label();
            body.AutoSize = false;
            body.SetBounds(186, 92, 412, 96);
            body.ForeColor = Color.FromArgb(58, 52, 44);
            body.Text = "这程序只有我一个人在写：AI 引擎、天梯、形象、特效、音效。\r\n" +
                        "全部功能免费开放，没有激活码，也不限档位和皮肤。\r\n" +
                        "下得开心时，扫码或转点数字货币请我喝咖啡，金额随意。";
            Controls.Add(body);

            string img = FindPic();
            if (img != null)
            {
                try
                {
                    PictureBox pb = new PictureBox();
                    pb.SizeMode = PictureBoxSizeMode.Zoom;
                    pb.BackColor = Color.White;
                    pb.SetBounds(PicBox.X, PicBox.Y, PicBox.Width, PicBox.Height);
                    pb.Image = LoadNoLock(img);
                    pic = pb;
                    hasPic = true;
                    Controls.Add(pb);
                }
                catch
                {
                    hasPic = false;
                    if (pic != null) { pic.Dispose(); pic = null; }
                }
            }

            if (!hasPic)
            {
                Label no = new Label();
                no.AutoSize = false;
                no.SetBounds(PicBox.X, PicBox.Y + 70, PicBox.Width, 60);
                no.TextAlign = ContentAlignment.MiddleCenter;
                no.ForeColor = Color.FromArgb(158, 148, 132);
                no.Font = new Font("Microsoft YaHei", 9.5f);
                no.Text = "收款码放在项目主页\r\n点下面的链接就能看到";
                Controls.Add(no);
            }

            string url = FindLink();
            if (url == null) url = DefaultLink;
            {
                LinkLabel lnk = new LinkLabel();
                lnk.AutoSize = false;
                lnk.SetBounds(60, 528, 500, 22);
                lnk.TextAlign = ContentAlignment.MiddleCenter;
                lnk.Text = ShortUrl(url);
                string target = url;
                lnk.LinkClicked += delegate
                {
                    try { Process.Start(target); }
                    catch { }
                };
                Controls.Add(lnk);
            }

            string addr = FindCryptoAddr();

            Label cTitle = new Label();
            cTitle.AutoSize = false;
            cTitle.SetBounds(60, 424, 320, 22);
            cTitle.Font = new Font("Microsoft YaHei", 10.5f, FontStyle.Bold);
            cTitle.ForeColor = Color.FromArgb(70, 62, 50);
            cTitle.Text = "也可以转数字货币";
            Controls.Add(cTitle);

            Label cKind = new Label();
            cKind.AutoSize = false;
            cKind.SetBounds(60, 449, 500, 20);
            cKind.ForeColor = Color.FromArgb(120, 112, 98);
            cKind.Text = "USDC / USDT · 以太坊主网（ERC20）";
            Controls.Add(cKind);

            TextBox addrBox = new TextBox();
            addrBox.ReadOnly = true;
            addrBox.SetBounds(60, 472, 418, 26);
            addrBox.Font = new Font("Consolas", 9.5f);
            addrBox.ForeColor = Color.FromArgb(48, 44, 38);
            addrBox.BackColor = Color.White;
            addrBox.Text = addr;
            Controls.Add(addrBox);

            Button btnCopy = new Button();
            btnCopy.Text = "复制地址";
            btnCopy.SetBounds(488, 471, 86, 28);
            btnCopy.Click += delegate
            {
                try { Clipboard.SetText(addr); } catch { }
                Audio.Play("click");
                btnCopy.Text = "已复制";
                Timer t = new Timer();
                t.Interval = 1600;
                t.Tick += delegate
                {
                    t.Stop();
                    t.Dispose();
                    if (!btnCopy.IsDisposed) btnCopy.Text = "复制地址";
                };
                t.Start();
            };
            Controls.Add(btnCopy);

            Label cWarn = new Label();
            cWarn.AutoSize = false;
            cWarn.SetBounds(60, 502, 520, 18);
            cWarn.ForeColor = Color.FromArgb(152, 143, 128);
            cWarn.Font = new Font("Microsoft YaHei", 8.5f);
            cWarn.Text = "只接受以太坊主网；别用 BSC / Tron 等其它链转，转错链无法找回";
            Controls.Add(cWarn);

            Label tip = new Label();
            tip.AutoSize = false;
            tip.SetBounds(60, 552, 500, 20);
            tip.TextAlign = ContentAlignment.MiddleCenter;
            tip.ForeColor = Color.FromArgb(150, 142, 128);
            tip.Font = new Font("Microsoft YaHei", 8.5f);
            tip.Text = "不捐也照样能下，全部功能一个不少 · 在 GitHub 上点个 Star 也是支持";
            Controls.Add(tip);

            Button btnClose = new Button();
            btnClose.Text = "先不捐，去下棋";
            btnClose.SetBounds(ClientSize.Width - 156, ClientSize.Height - 54, 140, 34);
            btnClose.Click += delegate
            {
                Audio.Play("click");
                Close();
            };
            Controls.Add(btnClose);
            AcceptButton = btnClose;
            CancelButton = btnClose;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Avatar.DrawCard(g, new Rectangle(20, 44, 144, 144), "cheer", 14);

            using (Font f = new Font("Microsoft YaHei", 17f, FontStyle.Bold))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(38, 34, 28)))
            {
                g.DrawString("请我喝一杯咖啡", f, b, 186, 34);
            }
            using (Pen p = new Pen(Color.FromArgb(226, 216, 198), 1f))
            {
                g.DrawLine(p, 186, 80, ClientSize.Width - 24, 80);
                g.DrawLine(p, 60, 414, ClientSize.Width - 60, 414);
            }
            if (hasPic)
            {
                using (Pen p = new Pen(Color.FromArgb(212, 202, 186), 1f))
                {
                    g.DrawRectangle(p, PicBox);
                }
            }
        }

        /// <summary>链接显示去掉协议头，短一点不挤。</summary>
        private static string ShortUrl(string url)
        {
            if (url == null) return "";
            if (url.StartsWith("https://")) return url.Substring(8);
            if (url.StartsWith("http://")) return url.Substring(7);
            return url;
        }

        private static string[] Dirs()
        {
            return new string[]
            {
                Application.StartupPath,
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GoApp")
            };
        }

        private static string FindPic()
        {
            string[] dirs = Dirs();
            for (int i = 0; i < dirs.Length; i++)
            {
                for (int j = 0; j < PicNames.Length; j++)
                {
                    try
                    {
                        string p = Path.Combine(dirs[i], PicNames[j]);
                        if (File.Exists(p)) return p;
                    }
                    catch { }
                }
            }
            return null;
        }

        private static string FindLink()
        {
            string[] dirs = Dirs();
            for (int i = 0; i < dirs.Length; i++)
            {
                try
                {
                    string p = Path.Combine(dirs[i], "donate.txt");
                    if (!File.Exists(p)) continue;
                    string[] lines = File.ReadAllLines(p);
                    for (int j = 0; j < lines.Length; j++)
                    {
                        string s = lines[j].Trim();
                        if (s.Length == 0 || s[0] == '#') continue;
                        if (s.StartsWith("http://") || s.StartsWith("https://")) return s;
                    }
                }
                catch { }
            }
            return null;
        }

        /// <summary>数字货币收款地址：donate_crypto.txt 第一行非空、非 # 开头的内容，否则用默认地址。</summary>
        private static string FindCryptoAddr()
        {
            string[] dirs = Dirs();
            for (int i = 0; i < dirs.Length; i++)
            {
                try
                {
                    string p = Path.Combine(dirs[i], "donate_crypto.txt");
                    if (!File.Exists(p)) continue;
                    string[] lines = File.ReadAllLines(p);
                    for (int j = 0; j < lines.Length; j++)
                    {
                        string s = lines[j].Trim();
                        if (s.Length == 0 || s[0] == '#') continue;
                        return s;
                    }
                }
                catch { }
            }
            return DefaultCryptoAddr;
        }

        /// <summary>用 MemoryStream 读，读完立刻关文件，用户随时能替换图片。</summary>
        private static Image LoadNoLock(string path)
        {
            byte[] data;
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                data = new byte[fs.Length];
                int off = 0;
                while (off < data.Length)
                {
                    int n = fs.Read(data, off, data.Length - off);
                    if (n <= 0) break;
                    off += n;
                }
            }
            using (MemoryStream ms = new MemoryStream(data))
            using (Image tmp = Image.FromStream(ms))
            {
                return new Bitmap(tmp);
            }
        }
    }
}
