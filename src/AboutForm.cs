using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GoApp
{
    /// <summary>关于窗口：说明这是什么、有什么能力、隐私与开源声明。窗口每次新建，文案按当前语言取，高度按文字量自适应。</summary>
    public class AboutForm : Form
    {
        public AboutForm()
        {
            Text = Lang.T("关于 · 围棋人机对战");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Microsoft YaHei", 9f);
            BackColor = Color.FromArgb(250, 249, 246);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);

            Label title = new Label();
            title.Text = Lang.T("围棋人机对战");
            title.Font = new Font("Microsoft YaHei", 18f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(48, 38, 24);
            title.SetBounds(24, 16, 340, 38);
            Controls.Add(title);

            Label ver = new Label();
            ver.Text = Lang.T("v2.11　单机围棋 AI 陪练 · Windows");
            ver.ForeColor = Color.FromArgb(120, 112, 100);
            ver.SetBounds(26, 56, 380, 20);
            Controls.Add(ver);

            Label hello = new Label();
            hello.AutoSize = false;
            hello.ForeColor = Color.FromArgb(66, 58, 46);
            hello.Font = new Font("Microsoft YaHei", 10f);
            hello.Text = Lang.T("我是这盘棋的陪练，你下的每一手我都认真应。\n" +
                                "赢了攒星星、涨天梯分，输了星星一颗不扣。\n" +
                                "不用联网，随时能下。");
            int helloH;
            using (Font hf = new Font("Microsoft YaHei", 10f))
            {
                helloH = TextRenderer.MeasureText(hello.Text, hf, new Size(392, 2000), TextFormatFlags.WordBreak).Height + 8;
            }
            if (helloH < 72) helloH = 72;
            hello.SetBounds(26, 84, 392, helloH);
            Controls.Add(hello);

            string bodyText = Lang.T(
                "一款完全离线运行的围棋程序：双击即用，免安装、不写注册表；单文件版首次运行会自动准备组件。\r\n" +
                "\r\n" +
                "· 内置自研 AI 引擎，10 档难度，从入门到业余高段\r\n" +
                "· 内置 KataGo 引擎（程序自带），最高档为职业棋手水平\r\n" +
                "· 19 路标准棋盘，中国规则数子，贴目 0~50 目可调\r\n" +
                "· 让子 2~18 子（2~9 走标准星位，白先，贴目自动归 0），职业 AI 也能让\r\n" +
                "· 终局精算，并在棋盘上标出地盘归属与被判死的棋子\r\n" +
                "· 悔棋、停一手、形势判断、四套棋盘皮肤、背景音乐与音效\r\n" +
                "· 星星段位、徽章墙、天梯分与全国排名，每盘自动结算\r\n" +
                "· 没下完的棋自动保存，下次打开能接着下\r\n" +
                "· 全部功能免费开放：没有激活码、没有试用限制、不用注册\r\n" +
                "\r\n" +
                "隐私与开源\r\n" +
                "程序不联网、不采集任何数据、不上传棋谱，也不写注册表。\r\n" +
                "设置与战绩只存在 %APPDATA%\\GoApp 目录，删掉即回到初始状态。\r\n" +
                "源码与最新版都在 github.com/alinwo/weiqi-ai。\r\n" +
                "\r\n" +
                "第三方组件\r\n" +
                "KataGo 引擎及神经网络权重按 MIT / CC0 许可分发，详见同目录\r\n" +
                "「第三方说明.txt」；背景音乐、音效与卡通形象均为自制，无版权争议。");

            // 高度按实际文字量算：英文/日文普遍比中文长，窗口自己长高，不让内容被裁
            int bodyH;
            using (Font bf = new Font("Microsoft YaHei", 9f))
            {
                bodyH = TextRenderer.MeasureText(bodyText, bf, new Size(552, 4000), TextFormatFlags.WordBreak).Height + 10;
            }
            int top0 = 84 + helloH + 22;
            int h = top0 + bodyH + 92;
            if (h < 682) h = 682;
            int screenH = Screen.PrimaryScreen.WorkingArea.Height;
            if (h > screenH - 40) h = screenH - 40;
            ClientSize = new Size(600, h);

            Label body = new Label();
            body.AutoSize = false;
            body.ForeColor = Color.FromArgb(52, 50, 46);
            body.Text = bodyText;
            body.SetBounds(24, top0, 552, h - top0 - 84);
            Controls.Add(body);

            Label state = new Label();
            state.SetBounds(24, h - 72, 452, 22);
            state.ForeColor = Color.FromArgb(22, 110, 60);
            state.Text = Lang.T("当前状态：全功能免费版 · 10 档全部可用 · 无激活码");
            Controls.Add(state);

            Button btnOk = new Button();
            btnOk.Text = Lang.T("确 定");
            btnOk.SetBounds(488, h - 46, 88, 30);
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
