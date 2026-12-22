using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GoApp
{
    /// <summary>战绩与徽章墙：左边成长数据和对局记录，右边 12 枚徽章。</summary>
    public class BadgeForm : Form
    {
        private readonly Profile p;
        private readonly List<string[]> hist;

        public BadgeForm(Profile prof)
        {
            p = prof;
            hist = Profile.RecentHistory(8);

            Text = Lang.T("我的战绩");
            ClientSize = new Size(720, 556);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(250, 248, 243);
            Font = new Font("Microsoft YaHei", 9f);

            StatsPanel canvas = new StatsPanel(p, hist);
            canvas.SetBounds(0, 0, 720, 500);
            Controls.Add(canvas);

            Button ok = new Button();
            ok.Text = Lang.T("关 闭");
            ok.SetBounds(608, 510, 92, 32);
            ok.Click += new EventHandler(delegate { Close(); });
            Controls.Add(ok);

            KeyPreview = true;
            KeyDown += new KeyEventHandler(delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape) Close();
            });
        }

        /// <summary>整块自绘：避免几十个控件在缩放时错位。</summary>
        private class StatsPanel : Panel
        {
            private readonly Profile p;
            private readonly List<string[]> hist;

            public StatsPanel(Profile prof, List<string[]> h)
            {
                p = prof;
                hist = h;
                DoubleBuffered = true;
                ResizeRedraw = true;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                g.Clear(Color.FromArgb(250, 248, 243));

                using (Font ft = new Font("Microsoft YaHei", 17f, FontStyle.Bold))
                using (Font fs = new Font("Microsoft YaHei", 8.5f))
                using (SolidBrush bt = new SolidBrush(Color.FromArgb(38, 34, 28)))
                using (SolidBrush bs = new SolidBrush(Color.FromArgb(130, 120, 106)))
                {
                    g.DrawString(Lang.T("我的战绩"), ft, bt, 24, 12);
                    g.DrawString(Lang.T("星星、段位、徽章都存在本机，可随时备份"), fs, bs, 25, 48);
                }

                // ---- 段位卡 ----
                Rectangle card = new Rectangle(24, 78, 306, 116);
                RoundRect(g, card, 10, Color.FromArgb(255, 253, 248), Color.FromArgb(226, 214, 192));
                DrawLevelBadge(g, new Rectangle(40, 92, 88, 88), p.LevelIndex);

                using (Font fn = new Font("Microsoft YaHei", 15f, FontStyle.Bold))
                using (Font f3 = new Font("Microsoft YaHei", 9f))
                using (SolidBrush b1 = new SolidBrush(Color.FromArgb(40, 36, 30)))
                using (SolidBrush b2 = new SolidBrush(Color.FromArgb(150, 138, 120)))
                {
                    g.DrawString(p.LevelName, fn, b1, 142, 92);
                    string line2 = Lang.F("总 ★{0}　本段 {1}/{2}", p.Stars, p.StarInLevel, Profile.StarsPerLevel);
                    g.DrawString(line2, f3, b2, 144, 124);
                    string line3 = p.LevelIndex >= Profile.MaxLevel
                        ? Lang.T("已是最高段位，继续赢继续攒星")
                        : Lang.F("再赢 {0} 盘升 {1}", p.NeedForNext, Profile.LevelNames[p.LevelIndex + 1]);
                    g.DrawString(line3, f3, b2, 144, 144);
                }
                DrawStarRow(g, new Rectangle(144, 164, 170, 20), p.StarInLevel, Profile.StarsPerLevel);

                // ---- 数据网格 ----
                Rectangle grid = new Rectangle(24, 204, 306, 130);
                RoundRect(g, grid, 10, Color.FromArgb(255, 253, 248), Color.FromArgb(226, 214, 192));
                string[,] cells = new string[4, 2];
                cells[0, 0] = Lang.T("总盘数"); cells[0, 1] = p.Games.ToString();
                cells[1, 0] = Lang.T("赢 / 输"); cells[1, 1] = p.Wins + " / " + p.Losses;
                cells[2, 0] = Lang.T("胜率"); cells[2, 1] = string.Format("{0:0}%", p.WinRate);
                cells[3, 0] = Lang.T("最长连胜"); cells[3, 1] = Lang.F("{0} 盘", p.BestStreak);
                string[,] cells2 = new string[4, 2];
                cells2[0, 0] = Lang.T("当前连胜"); cells2[0, 1] = Lang.F("{0} 盘", p.WinStreak);
                cells2[1, 0] = Lang.T("赢过最高档"); cells2[1, 1] = p.BestLevel <= 0 ? "—" : Lang.F("{0} 档", p.BestLevel);
                cells2[2, 0] = Lang.T("累计手数"); cells2[2, 1] = p.Moves.ToString();
                cells2[3, 0] = Lang.T("徽章"); cells2[3, 1] = p.BadgeCountGot + " / " + Profile.BadgeCount;

                DrawGrid(g, grid, cells, 0);
                DrawGrid(g, grid, cells2, 1);

                // ---- 最近对局 ----
                Rectangle rec = new Rectangle(24, 344, 306, 144);
                RoundRect(g, rec, 10, Color.FromArgb(255, 253, 248), Color.FromArgb(226, 214, 192));
                using (Font fh = new Font("Microsoft YaHei", 10f, FontStyle.Bold))
                using (Font fr = new Font("Microsoft YaHei", 8.5f))
                using (SolidBrush bh = new SolidBrush(Color.FromArgb(60, 52, 40)))
                using (SolidBrush br = new SolidBrush(Color.FromArgb(90, 84, 72)))
                {
                    g.DrawString(Lang.T("最近对局"), fh, bh, 38, 352);
                    if (hist.Count == 0)
                    {
                        g.DrawString(Lang.T("还没有记录，下完一盘就会出现在这里"), fr, br, 38, 380);
                    }
                    else
                    {
                        g.DrawString(Lang.T("日期　　　　档　执　结果　差目　手数"), fr, br, 38, 376);
                        int y = 394;
                        for (int i = hist.Count - 1; i >= 0 && y < 480; i--)
                        {
                            string[] h = hist[i];
                            if (h.Length < 7) continue;
                            string d = h[0].Length >= 16 ? h[0].Substring(5, 11) : h[0];
                            string row = string.Format("{0}　{1,2}　{2}　{3}　{4,5}　{5,3}",
                                d, h[1], Lang.T(h[2]), Lang.T(h[3]), h[4], h[5]);
                            bool win = h[3] == "胜";
                            using (SolidBrush bw = new SolidBrush(win ? Color.FromArgb(178, 132, 40) : Color.FromArgb(120, 116, 110)))
                            {
                                g.DrawString(row, fr, bw, 38, y);
                            }
                            y += 18;
                        }
                    }
                }

                // ---- 徽章墙 ----
                using (Font fh = new Font("Microsoft YaHei", 10f, FontStyle.Bold))
                using (SolidBrush bh = new SolidBrush(Color.FromArgb(60, 52, 40)))
                {
                    g.DrawString(Lang.F("徽章墙（{0}/{1}）", p.BadgeCountGot, Profile.BadgeCount), fh, bh, 350, 40);
                }
                for (int i = 0; i < Profile.BadgeCount; i++)
                {
                    int col = i % 4;
                    int row = i / 4;
                    Rectangle cell = new Rectangle(350 + col * 92, 72 + row * 148, 84, 140);
                    DrawBadge(g, cell, i, p.Badges[i]);
                }
            }

            private void DrawLevelBadge(Graphics g, Rectangle r, int level)
            {
                Color c1, c2;
                if (level >= 10) { c1 = Color.FromArgb(255, 214, 92); c2 = Color.FromArgb(206, 142, 24); }
                else if (level >= 7) { c1 = Color.FromArgb(226, 230, 240); c2 = Color.FromArgb(150, 160, 180); }
                else if (level >= 4) { c1 = Color.FromArgb(240, 206, 160); c2 = Color.FromArgb(186, 138, 82); }
                else { c1 = Color.FromArgb(232, 222, 206); c2 = Color.FromArgb(178, 166, 148); }

                using (LinearGradientBrush lb = new LinearGradientBrush(r, c1, c2, 55f))
                {
                    g.FillEllipse(lb, r);
                }
                using (Pen pe = new Pen(Color.FromArgb(120, 255, 255, 255), 2f))
                {
                    Rectangle rr = new Rectangle(r.X + 4, r.Y + 4, r.Width - 8, r.Height - 8);
                    g.DrawEllipse(pe, rr);
                }
                string txt = level >= 10 ? Lang.T("初") : (10 - level).ToString();
                using (Font f = new Font("Microsoft YaHei", level >= 10 ? 26f : 30f, FontStyle.Bold))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(250, 250, 252)))
                using (SolidBrush sh = new SolidBrush(Color.FromArgb(90, 0, 0, 0)))
                {
                    SizeF s = g.MeasureString(txt, f);
                    g.DrawString(txt, f, sh, r.X + (r.Width - s.Width) / 2 + 1.5f, r.Y + (r.Height - s.Height) / 2 + 2f);
                    g.DrawString(txt, f, b, r.X + (r.Width - s.Width) / 2, r.Y + (r.Height - s.Height) / 2);
                }
            }

            private void DrawStarRow(Graphics g, Rectangle r, int got, int total)
            {
                float step = r.Width / (float)total;
                for (int i = 0; i < total; i++)
                {
                    float cx = r.X + step * i + step / 2f;
                    float cy = r.Y + r.Height / 2f;
                    bool on = i < got;
                    DrawStar(g, cx, cy, r.Height * 0.48f,
                        on ? Color.FromArgb(255, 198, 40) : Color.FromArgb(226, 220, 208),
                        on ? Color.FromArgb(208, 146, 12) : Color.FromArgb(210, 204, 192));
                }
            }

            private static void DrawStar(Graphics g, float cx, float cy, float rad, Color fill, Color edge)
            {
                PointF[] pts = new PointF[10];
                for (int i = 0; i < 10; i++)
                {
                    double ang = -Math.PI / 2 + i * Math.PI / 5;
                    float rr = (i % 2 == 0) ? rad : rad * 0.46f;
                    pts[i] = new PointF(cx + (float)(Math.Cos(ang) * rr), cy + (float)(Math.Sin(ang) * rr));
                }
                using (SolidBrush b = new SolidBrush(fill)) g.FillPolygon(b, pts);
                using (Pen pe = new Pen(edge, 1f)) g.DrawPolygon(pe, pts);
            }

            private void DrawGrid(Graphics g, Rectangle box, string[,] cells, int half)
            {
                using (Font fl = new Font("Microsoft YaHei", 8.5f))
                using (Font fv = new Font("Microsoft YaHei", 11f, FontStyle.Bold))
                using (SolidBrush bl = new SolidBrush(Color.FromArgb(150, 138, 120)))
                using (SolidBrush bv = new SolidBrush(Color.FromArgb(48, 42, 34)))
                {
                    for (int i = 0; i < 4; i++)
                    {
                        int x = box.X + 16 + half * 152;
                        int y = box.Y + 14 + i * 28;
                        g.DrawString(cells[i, 0], fl, bl, x, y + 3);
                        g.DrawString(cells[i, 1], fv, bv, x + 74, y);
                    }
                }
            }

            private void DrawBadge(Graphics g, Rectangle cell, int idx, bool got)
            {
                Rectangle circle = new Rectangle(cell.X + 7, cell.Y, 70, 70);
                Color c1 = got ? Color.FromArgb(255, 226, 150) : Color.FromArgb(232, 228, 220);
                Color c2 = got ? Color.FromArgb(226, 158, 40) : Color.FromArgb(210, 205, 196);
                using (LinearGradientBrush lb = new LinearGradientBrush(circle, c1, c2, 60f))
                {
                    g.FillEllipse(lb, circle);
                }
                using (Pen pe = new Pen(got ? Color.FromArgb(255, 246, 210) : Color.FromArgb(242, 239, 232), 2.5f))
                {
                    Rectangle rr = new Rectangle(circle.X + 3, circle.Y + 3, circle.Width - 6, circle.Height - 6);
                    g.DrawEllipse(pe, rr);
                }

                // 圈内短标记：一眼分得清是哪一枚
                string ch = BadgeGlyph(idx);
                float fsz = ch.Length <= 1 ? 21f : (ch.Length == 2 ? 14f : 11f);
                using (Font f = new Font("Microsoft YaHei", fsz, FontStyle.Bold))
                using (SolidBrush b = new SolidBrush(got ? Color.FromArgb(255, 252, 240) : Color.FromArgb(208, 203, 194)))
                {
                    SizeF s = g.MeasureString(ch, f);
                    g.DrawString(ch, f, b, circle.X + (circle.Width - s.Width) / 2, circle.Y + (circle.Height - s.Height) / 2);
                }

                using (Font fn = new Font("Microsoft YaHei", 9f, FontStyle.Bold))
                using (Font fnote = new Font("Microsoft YaHei", 7.5f))
                {
                    string name = Profile.BadgeNames[idx];
                    using (SolidBrush bn = new SolidBrush(got ? Color.FromArgb(52, 44, 32) : Color.FromArgb(176, 170, 160)))
                    {
                        SizeF s = g.MeasureString(name, fn);
                        g.DrawString(name, fn, bn, cell.X + (cell.Width - s.Width) / 2, cell.Y + 74);
                    }
                    using (SolidBrush bo = new SolidBrush(got ? Color.FromArgb(150, 130, 96) : Color.FromArgb(196, 192, 184)))
                    {
                        string note = got ? Profile.BadgeNotes[idx] : Lang.T("未解锁");
                        StringFormat sf = new StringFormat();
                        sf.Alignment = StringAlignment.Center;
                        RectangleF rf = new RectangleF(cell.X, cell.Y + 96, cell.Width, 34);
                        g.DrawString(note, fnote, bo, rf, sf);
                    }
                }
            }

            private static string BadgeGlyph(int idx)
            {
                string[] g = new string[] {
                    "首", "3连", "5连", "5档", "8档", "10档",
                    "10盘", "50盘", "100盘", "50子", "零封", "初段"
                };
                if (idx < 0 || idx >= g.Length) return "?";
                return Lang.T(g[idx]);
            }

            private static void RoundRect(Graphics g, Rectangle r, int rad, Color fill, Color edge)
            {
                using (GraphicsPath gp = new GraphicsPath())
                {
                    int d = rad * 2;
                    gp.AddArc(r.X, r.Y, d, d, 180, 90);
                    gp.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                    gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                    gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                    gp.CloseFigure();
                    using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, gp);
                    using (Pen p = new Pen(edge, 1f)) g.DrawPath(p, gp);
                }
            }
        }
    }
}
