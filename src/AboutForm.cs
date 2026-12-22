using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GoApp
{
    /// <summary>关于窗口：说明这是什么、有什么能力、隐私与第三方声明，让买家敢下单。</summary>
    public class AboutForm : Form
    {
        public AboutForm(bool licensed)
        {
            Text = "关于 · 围棋人机对战";
            ClientSize = new Size(600, 664);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Microsoft YaHei", 9f);
            BackColor = Color.FromArgb(250, 249, 246);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);

            Label title = new Label();
            title.Text = "围棋人机对战";
            title.Font = new Font("Microsoft YaHei", 18f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(48, 38, 24);
            title.SetBounds(24, 16, 340, 38);
            Controls.Add(title);

            Label ver = new Label();
            ver.Text = "v2.4　单机围棋 AI 陪练 · Windows";
            ver.ForeColor = Color.FromArgb(120, 112, 100);
            ver.SetBounds(26, 56, 380, 20);
            Controls.Add(ver);

            Label hello = new Label();
            hello.AutoSize = false;
            hello.SetBounds(26, 84, 392, 72);
            hello.ForeColor = Color.FromArgb(66, 58, 46);
            hello.Font = new Font("Microsoft YaHei", 10f);
            hello.Text = "我是这盘棋的陪练，你下的每一手我都认真应。\n" +
                         "赢了攒星星、涨天梯分，输了星星一颗不扣。\n" +
                         "不用联网，随时能下。";
            Controls.Add(hello);

            Label body = new Label();
            body.AutoSize = false;
            body.SetBounds(24, 178, 552, 400);
            body.ForeColor = Color.FromArgb(52, 50, 46);
            body.Text =
                "一款完全离线运行的围棋程序：双击即用，免安装、不写注册表，Win7 以上系统自带运行库。\r\n" +
                "\r\n" +
                "· 内置自研 AI 引擎，10 档难度，从入门到业余高段\r\n" +
                "· 可选 KataGo 引擎（安装包内自带），最高档为职业棋手水平\r\n" +
                "· 19 路标准棋盘，中国规则数子，贴目 0~50 目可调\r\n" +
                "· 让子 2~9 子（标准星位预置，白先，贴目自动归 0），职业 AI 也能让\r\n" +
                "· 终局精算，并在棋盘上标出地盘归属与被判死的棋子\r\n" +
                "· 悔棋、停一手、形势判断、三套棋盘皮肤、背景音乐与音效\r\n" +
                "· 星星段位、徽章墙、天梯分与全国排名，每盘自动结算\r\n" +
                "· 没下完的棋自动保存，下次打开能接着下\r\n" +
                "· 主界面右上「请喝咖啡」自愿打赏，不捐也不影响任何功能\r\n" +
                "\r\n" +
                "隐私说明\r\n" +
                "程序不联网、不采集任何数据、不上传棋谱。激活信息只保存在本机\r\n" +
                "%APPDATA%\\GoApp\\license.txt，删掉就回到免费版。\r\n" +
                "\r\n" +
                "第三方组件\r\n" +
                "KataGo 引擎及神经网络权重按 MIT / CC0 许可分发，详见同目录\r\n" +
                "「第三方说明.txt」；背景音乐、音效与卡通形象均为自制，无版权争议。";
            Controls.Add(body);

            Label state = new Label();
            state.SetBounds(24, 586, 440, 22);
            state.ForeColor = licensed ? Color.FromArgb(22, 110, 60) : Color.FromArgb(150, 96, 30);
            state.Text = licensed ? "当前状态：已激活 · 全部功能已解锁" : "当前状态：免费版 · 1 档 · 手数不限";
            Controls.Add(state);

            Button btnOk = new Button();
            btnOk.Text = "确 定";
            btnOk.SetBounds(488, 616, 88, 30);
            btnOk.Click += delegate { Close(); };
            Controls.Add(btnOk);
            AcceptButton = btnOk;
            CancelButton = btnOk;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Avatar.Draw(e.Graphics, new Rectangle(424, 12, 156, 156), "cheer");
        }
    }
}
