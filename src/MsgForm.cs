using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GoApp
{
    /// <summary>
    /// 带卡通形象的对话框，替代系统 MessageBox。
    /// 左边是这个软件的"本人形象"，右边是标题和正文，底部按钮。
    /// </summary>
    public class MsgForm : Form
    {
        private readonly string avatarName;
        private readonly string head;

        /// <summary>弹出提示。yesNo=true 时返回 Yes/No，否则返回 OK。</summary>
        public static DialogResult Ask(IWin32Window owner, string avatar, string title, string text, bool yesNo)
        {
            return Ask(owner, avatar, title, text, yesNo, null, null);
        }

        /// <summary>可以自定义两个按钮文案的版本。</summary>
        public static DialogResult Ask(IWin32Window owner, string avatar, string title, string text,
                                       bool yesNo, string okText, string cancelText)
        {
            using (MsgForm f = new MsgForm(avatar, title, text, yesNo, okText, cancelText))
            {
                return f.ShowDialog(owner);
            }
        }

        public MsgForm(string avatar, string title, string text, bool yesNo)
            : this(avatar, title, text, yesNo, null, null)
        {
        }

        public MsgForm(string avatar, string title, string text, bool yesNo, string okText, string cancelText)
        {
            avatarName = avatar;
            // 全套文案走多语言：调用处照旧传中文原文即可
            title = Lang.T(title);
            text = Lang.T(text);
            head = title;

            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(250, 248, 243);
            Font = new Font("Microsoft YaHei", 9f);

            int bodyH;
            using (Font f = new Font("Microsoft YaHei", 10.5f))
            {
                Size ts = TextRenderer.MeasureText(text, f, new Size(392, 4000), TextFormatFlags.WordBreak);
                bodyH = ts.Height + 16;
            }
            int h = Math.Max(272, bodyH + 150);
            if (h > 620) h = 620;
            ClientSize = new Size(624, h);

            Label lbl = new Label();
            lbl.Text = text;
            lbl.AutoSize = false;
            lbl.Font = new Font("Microsoft YaHei", 10.5f);
            lbl.ForeColor = Color.FromArgb(58, 52, 44);
            lbl.SetBounds(198, 76, 400, h - 156);
            lbl.UseMnemonic = false;
            Controls.Add(lbl);

            Button b1 = new Button();
            b1.Text = okText != null ? Lang.T(okText) : (yesNo ? Lang.T("好的，接着下") : Lang.T("知道了"));
            b1.SetBounds(ClientSize.Width - 116, h - 54, 100, 34);
            b1.DialogResult = yesNo ? DialogResult.Yes : DialogResult.OK;
            Controls.Add(b1);

            if (yesNo)
            {
                Button b2 = new Button();
                b2.Text = cancelText != null ? Lang.T(cancelText) : Lang.T("先不用");
                b2.SetBounds(ClientSize.Width - 224, h - 54, 100, 34);
                b2.DialogResult = DialogResult.No;
                Controls.Add(b2);
                CancelButton = b2;
            }

            AcceptButton = b1;

            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // 头像放在左边，垂直居中偏上
            int boxH = Math.Min(170, ClientSize.Height - 110);
            Rectangle ab = new Rectangle(16, (ClientSize.Height - 92 - boxH) / 2 + 8, 172, boxH);
            Avatar.DrawCard(g, ab, avatarName, 14);

            using (Font f = new Font("Microsoft YaHei", 15f, FontStyle.Bold))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(38, 34, 28)))
            {
                g.DrawString(head, f, b, 198, 26);
            }
            using (Pen p = new Pen(Color.FromArgb(226, 216, 198), 1f))
            {
                g.DrawLine(p, 198, 64, ClientSize.Width - 24, 64);
            }
        }
    }
}
