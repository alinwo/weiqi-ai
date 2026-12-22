using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace GoApp
{
    /// <summary>
    /// 打赏窗口：只收数字货币（USDT / USDC），三条链同一个地址。
    /// 地址读程序目录或 %APPDATA%\GoApp 下的 donate_crypto.txt 第一行，没放就用内置默认值。
    /// 收款码、赞助链接等其它方式暂不显示。全部功能免费，打赏纯自愿。文案随语言。
    /// </summary>
    public class DonateForm : Form
    {
        /// <summary>没放 donate_crypto.txt 时的默认地址：ETH / Arbitrum / BNB Chain 三条链通用。</summary>
        public const string DefaultCryptoAddr = "0x7B2cC9257BD2cEC8D19ED577FAC69BAab56d1B29";

        /// <summary>支持的币种与网络，配同一个收款地址。</summary>
        private static readonly string[] Kinds = new string[]
        {
            "USDT · ETH", "USDC · ETH",
            "USDT · ARB", "USDC · ARB",
            "USDT · BNB", "USDC · BNB"
        };

        public static void Open(IWin32Window owner)
        {
            using (DonateForm f = new DonateForm())
            {
                f.ShowDialog(owner);
            }
        }

        public DonateForm()
        {
            Text = Lang.T("请我喝一杯咖啡");
            ClientSize = new Size(620, 546);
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
            body.SetBounds(186, 90, 412, 118);
            body.ForeColor = Color.FromArgb(58, 52, 44);
            body.Text = Lang.T("这程序只有我一个人在写：AI 引擎、天梯、形象、特效、音效。\r\n" +
                               "全部功能免费开放，没有激活码，也不限档位和皮肤。\r\n" +
                               "下得开心时，转点 USDT / USDC 请我喝咖啡，金额随意。");
            Controls.Add(body);

            string addr = FindCryptoAddr();

            Label cTitle = new Label();
            cTitle.AutoSize = false;
            cTitle.SetBounds(60, 226, 380, 24);
            cTitle.Font = new Font("Microsoft YaHei", 11f, FontStyle.Bold);
            cTitle.ForeColor = Color.FromArgb(70, 62, 50);
            cTitle.Text = Lang.T("打赏方式：USDT / USDC");
            Controls.Add(cTitle);

            Label cKind = new Label();
            cKind.AutoSize = false;
            cKind.SetBounds(60, 254, 500, 20);
            cKind.ForeColor = Color.FromArgb(120, 112, 98);
            cKind.Text = Lang.T("Ethereum、Arbitrum、BNB Chain 三条链通用，地址就下面这一个");
            Controls.Add(cKind);

            TextBox addrBox = new TextBox();
            addrBox.ReadOnly = true;
            addrBox.TabStop = false;
            addrBox.SetBounds(60, 282, 418, 28);
            addrBox.Font = new Font("Consolas", 9.5f);
            addrBox.ForeColor = Color.FromArgb(48, 44, 38);
            addrBox.BackColor = Color.White;
            addrBox.Text = addr;
            Controls.Add(addrBox);

            Button btnCopy = new Button();
            btnCopy.Text = Lang.T("复制地址");
            btnCopy.SetBounds(488, 281, 86, 30);
            btnCopy.Click += delegate
            {
                try { Clipboard.SetText(addr); } catch { }
                Audio.Play("click");
                btnCopy.Text = Lang.T("已复制");
                Timer t = new Timer();
                t.Interval = 1600;
                t.Tick += delegate
                {
                    t.Stop();
                    t.Dispose();
                    if (!btnCopy.IsDisposed) btnCopy.Text = Lang.T("复制地址");
                };
                t.Start();
            };
            Controls.Add(btnCopy);

            for (int i = 0; i < Kinds.Length; i++)
            {
                Label l = new Label();
                l.AutoSize = false;
                l.SetBounds(60 + (i % 3) * 170, 326 + (i / 3) * 32, 160, 26);
                l.TextAlign = ContentAlignment.MiddleCenter;
                l.BackColor = Color.FromArgb(243, 239, 231);
                l.ForeColor = Color.FromArgb(88, 80, 66);
                l.Font = new Font("Microsoft YaHei", 9f);
                l.Text = Kinds[i];
                Controls.Add(l);
            }

            Label cWarn = new Label();
            cWarn.AutoSize = false;
            cWarn.SetBounds(60, 396, 520, 44);
            cWarn.ForeColor = Color.FromArgb(152, 143, 128);
            cWarn.Font = new Font("Microsoft YaHei", 8.5f);
            cWarn.Text = Lang.T("只转 USDT 或 USDC，网络三选一：ERC20 / Arbitrum One / BNB Chain。\r\n" +
                                "币种选错、链选错，钱都找不回来。");
            Controls.Add(cWarn);

            Label tip = new Label();
            tip.AutoSize = false;
            tip.SetBounds(60, 452, 500, 20);
            tip.TextAlign = ContentAlignment.MiddleCenter;
            tip.ForeColor = Color.FromArgb(150, 142, 128);
            tip.Font = new Font("Microsoft YaHei", 8.5f);
            tip.Text = Lang.T("不捐也照样能下，全部功能一个不少 · 在 GitHub 上点个 Star 也是支持");
            Controls.Add(tip);

            Button btnClose = new Button();
            btnClose.Text = Lang.T("先不捐，去下棋");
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
                g.DrawString(Lang.T("请我喝一杯咖啡"), f, b, 186, 34);
            }
            using (Pen p = new Pen(Color.FromArgb(226, 216, 198), 1f))
            {
                g.DrawLine(p, 186, 80, ClientSize.Width - 24, 80);
                g.DrawLine(p, 60, 210, ClientSize.Width - 60, 210);
            }
        }

        private static string[] Dirs()
        {
            return new string[]
            {
                Application.StartupPath,
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GoApp")
            };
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
    }
}
