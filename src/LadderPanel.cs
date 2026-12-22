using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GoApp
{
    /// <summary>
    /// 天梯条：始终显示在窗口底部（对局信息条上面），一眼看到自己现在的位置。
    /// 左边是卡通形象 + 段位，中间是分数和排名，右边是这一盘涨跌了几分。
    /// </summary>
    public class LadderPanel : Panel
    {
        private int lp = 1000;
        private int peak = 1000;
        private int delta;
        private DateTime flashT = DateTime.MinValue;
        private readonly System.Windows.Forms.Timer timer;

        public LadderPanel()
        {
            Height = 54;
            Dock = DockStyle.None;   // 由 MainForm 的 Resize 手动定位，避免和状态栏抢底部
            DoubleBuffered = true;
            BackColor = Color.FromArgb(248, 245, 238);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 90;
            timer.Tick += new EventHandler(delegate
            {
                if ((DateTime.Now - flashT).TotalSeconds > 4.5) timer.Stop();
                Invalidate();
            });
        }

        public void SetData(int lpNow, int peakLp)
        {
            lp = lpNow;
            peak = peakLp;
            Invalidate();
        }

        /// <summary>这一盘分数变化，闪一下（正数绿色向上，负数红色向下）。</summary>
        public void Flash(int d)
        {
            delta = d;
            flashT = DateTime.Now;
            timer.Start();
            Invalidate();
        }

        private static Color TierColor(int tier)
        {
            switch (tier)
            {
                case 0: return Color.FromArgb(160, 128, 92);
                case 1: return Color.FromArgb(181, 115, 74);
                case 2: return Color.FromArgb(150, 160, 176);
                case 3: return Color.FromArgb(214, 160, 40);
                case 4: return Color.FromArgb(70, 168, 160);
                case 5: return Color.FromArgb(74, 136, 216);
                case 6: return Color.FromArgb(138, 92, 216);
                default: return Color.FromArgb(214, 68, 60);
            }
        }

        private static string TierAvatar(int tier)
        {
            if (tier <= 1) return "cheer";
            if (tier <= 3) return "think";
            if (tier <= 5) return "medal";
            return "win";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            int tier = Profile.TierIndex(lp);
            Color tc = TierColor(tier);

            using (LinearGradientBrush bg = new LinearGradientBrush(ClientRectangle,
                Color.FromArgb(252, 250, 244), Color.FromArgb(240, 235, 224), 90f))
            {
                g.FillRectangle(bg, ClientRectangle);
            }
            using (Pen top = new Pen(Color.FromArgb(224, 214, 196), 1f))
            {
                g.DrawLine(top, 0, 0.5f, Width, 0.5f);
            }

            // 头像
            Avatar.DrawCard(g, new Rectangle(8, 5, 44, 44), TierAvatar(tier), 9);

            // 段位胶囊
            Rectangle pill = new Rectangle(56, 15, 104, 24);
            using (GraphicsPath gp = RoundPath(pill, 12))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(pill,
                    Light(tc), tc, 60f))
                {
                    g.FillPath(lb, gp);
                }
            }
            using (Font f = new Font("Microsoft YaHei", 10.5f, FontStyle.Bold))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 252, 246)))
            {
                string t = Profile.TierNames[tier];
                SizeF sz = g.MeasureString(t, f);
                g.DrawString(t, f, b, pill.X + (pill.Width - sz.Width) / 2f, pill.Y + (pill.Height - sz.Height) / 2f);
            }

            // 天梯分
            using (Font fv = new Font("Microsoft YaHei", 17f, FontStyle.Bold))
            using (Font fl = new Font("Microsoft YaHei", 8f))
            using (Font fr = new Font("Microsoft YaHei", 12f, FontStyle.Bold))
            using (SolidBrush bv = new SolidBrush(Color.FromArgb(44, 38, 30)))
            using (SolidBrush bl = new SolidBrush(Color.FromArgb(140, 130, 114)))
            {
                string s = lp.ToString();
                g.DrawString(s, fv, bv, 168, 2);
                g.DrawString("天梯分", fl, bl, 170, 34);

                int rank = Profile.RankOf(lp);
                string rs = string.Format("第 {0:N0} 名", rank);
                g.DrawString(rs, fr, bv, 250, 8);
                g.DrawString(string.Format("/ 100,000 人 · 前 {0}%", Math.Max(1, (int)Math.Round(rank / 1000.0))),
                    fl, bl, 252, 34);
            }

            // 进度条（当前段位内的进度）
            int lo = Profile.TierMinLp(tier);
            int hi = Profile.TierNextLp(tier);
            if (hi <= lo) hi = lo + 1;
            int cur = lp; if (cur < lo) cur = lo; if (cur > hi) cur = hi;
            float p = (cur - lo) / (float)(hi - lo);

            Rectangle bar = new Rectangle(432, 30, 258, 9);
            using (GraphicsPath bp = RoundPath(bar, 4))
            using (SolidBrush bb = new SolidBrush(Color.FromArgb(226, 219, 205)))
            {
                g.FillPath(bb, bp);
            }
            if (p > 0)
            {
                Rectangle fill = new Rectangle(bar.X, bar.Y, Math.Max(6, (int)(bar.Width * p)), bar.Height);
                using (GraphicsPath fp = RoundPath(fill, 4))
                using (LinearGradientBrush fb = new LinearGradientBrush(fill, Light(tc), tc, 0f))
                {
                    g.FillPath(fb, fp);
                }
            }

            using (Font fl = new Font("Microsoft YaHei", 8.5f))
            using (SolidBrush bl = new SolidBrush(Color.FromArgb(130, 120, 104)))
            {
                string hint;
                if (tier >= Profile.TierNames.Length - 1)
                    hint = "已经是最高段位，继续往上冲分";
                else
                    hint = string.Format("距「{0}」还差 {1} 分", Profile.TierNames[tier + 1], Math.Max(0, hi - lp));
                g.DrawString(hint, fl, bl, 432, 8);
            }

            // 右侧：本盘涨跌（闪一下）/ 历史最高（常显）
            double age = flashT == DateTime.MinValue ? 99 : (DateTime.Now - flashT).TotalSeconds;
            using (Font fs = new Font("Microsoft YaHei", 13f, FontStyle.Bold))
            using (Font fl = new Font("Microsoft YaHei", 8.5f))
            {
                int alpha = 255;
                if (age < 4.5) alpha = 255;
                else if (age < 5.2) alpha = (int)(255 * (5.2 - age) / 0.7);
                else alpha = 0;

                if (delta != 0 && alpha > 0)
                {
                    string ds = (delta > 0 ? "▲ +" : "▼ ") + delta;
                    Color c = delta > 0 ? Color.FromArgb(36, 150, 84) : Color.FromArgb(200, 64, 56);
                    using (SolidBrush bd = new SolidBrush(Color.FromArgb(alpha, c)))
                    {
                        SizeF sz = g.MeasureString(ds, fs);
                        g.DrawString(ds, fs, bd, Width - 24 - sz.Width, 6);
                    }
                }
                using (SolidBrush bl = new SolidBrush(Color.FromArgb(160, 138, 116)))
                {
                    string pk = "最高 " + peak + " 分";
                    SizeF sz = g.MeasureString(pk, fl);
                    g.DrawString(pk, fl, bl, Width - 24 - sz.Width, 34);
                }
            }
        }

        private static Color Light(Color c)
        {
            return Color.FromArgb(
                Math.Min(255, c.R + 46), Math.Min(255, c.G + 46), Math.Min(255, c.B + 46));
        }

        private static GraphicsPath RoundPath(Rectangle r, int rad)
        {
            GraphicsPath gp = new GraphicsPath();
            int d = rad * 2;
            if (d > r.Height) d = r.Height;
            gp.AddArc(r.X, r.Y, d, d, 180, 90);
            gp.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            gp.CloseFigure();
            return gp;
        }
    }
}
