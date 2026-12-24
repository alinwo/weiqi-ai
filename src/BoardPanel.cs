using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace GoApp
{
    public class BoardPanel : Panel
    {
        /// <summary>一套皮肤的配色：棋盘底色、木纹、网格、坐标，以及黑白棋子自身的色。</summary>
        public class SkinDef
        {
            public string NameZh;
            /// <summary>按当前语言输出皮肤名。</summary>
            public string Name { get { return Lang.T(NameZh); } }
            public Color Back, Bg1, Bg2, Grain, Grain2, Grid, Border, Star, Label;
            public Color EdgeOuter, EdgeInner, Vignette;
            public Color BlackA, BlackB, BlackRim, WhiteA, WhiteB, WhiteRim, StoneGlow;
        }

        /// <summary>四套皮肤：0 榉木经典、1 墨玉深色、2 青瓷浅绿、3 深海夜色。</summary>
        public static readonly SkinDef[] Skins = new SkinDef[]
        {
            new SkinDef {
                NameZh = "榉木经典",
                Back = Color.FromArgb(150, 108, 60),
                Bg1 = Color.FromArgb(219, 174, 112), Bg2 = Color.FromArgb(156, 108, 58),
                Grain = Color.FromArgb(96, 60, 24), Grain2 = Color.FromArgb(74, 44, 16),
                Grid = Color.FromArgb(66, 44, 22), Border = Color.FromArgb(90, 58, 30),
                Star = Color.FromArgb(70, 46, 22), Label = Color.FromArgb(96, 66, 34),
                EdgeOuter = Color.FromArgb(120, 60, 34, 10), EdgeInner = Color.FromArgb(60, 255, 240, 210),
                Vignette = Color.FromArgb(82, 46, 24, 6),
                BlackA = Color.FromArgb(96, 98, 104), BlackB = Color.FromArgb(6, 6, 8), BlackRim = Color.FromArgb(150, 0, 0, 0),
                WhiteA = Color.FromArgb(255, 255, 253), WhiteB = Color.FromArgb(210, 201, 183), WhiteRim = Color.FromArgb(172, 112, 100, 82), StoneGlow = Color.FromArgb(0, 255, 255, 255)
            },
            new SkinDef {
                NameZh = "墨玉深色",
                Back = Color.FromArgb(34, 36, 42),
                Bg1 = Color.FromArgb(58, 62, 72), Bg2 = Color.FromArgb(24, 25, 31),
                Grain = Color.FromArgb(132, 140, 156), Grain2 = Color.FromArgb(6, 6, 10),
                Grid = Color.FromArgb(158, 166, 182), Border = Color.FromArgb(196, 204, 220),
                Star = Color.FromArgb(206, 214, 230), Label = Color.FromArgb(168, 176, 192),
                EdgeOuter = Color.FromArgb(200, 0, 0, 0), EdgeInner = Color.FromArgb(46, 255, 255, 255),
                Vignette = Color.FromArgb(120, 0, 0, 0),
                BlackA = Color.FromArgb(92, 98, 112), BlackB = Color.FromArgb(8, 9, 12), BlackRim = Color.FromArgb(180, 0, 0, 0),
                WhiteA = Color.FromArgb(252, 254, 255), WhiteB = Color.FromArgb(198, 208, 224), WhiteRim = Color.FromArgb(190, 104, 112, 132), StoneGlow = Color.FromArgb(120, 232, 240, 255)
            },
            new SkinDef {
                NameZh = "青瓷浅绿",
                Back = Color.FromArgb(176, 196, 182),
                Bg1 = Color.FromArgb(222, 235, 222), Bg2 = Color.FromArgb(158, 184, 166),
                Grain = Color.FromArgb(86, 116, 94), Grain2 = Color.FromArgb(58, 86, 64),
                Grid = Color.FromArgb(46, 78, 58), Border = Color.FromArgb(56, 92, 70),
                Star = Color.FromArgb(44, 76, 56), Label = Color.FromArgb(54, 86, 66),
                EdgeOuter = Color.FromArgb(110, 28, 58, 38), EdgeInner = Color.FromArgb(58, 255, 255, 255),
                Vignette = Color.FromArgb(58, 24, 52, 32),
                BlackA = Color.FromArgb(74, 88, 86), BlackB = Color.FromArgb(6, 12, 10), BlackRim = Color.FromArgb(150, 0, 0, 0),
                WhiteA = Color.FromArgb(254, 254, 248), WhiteB = Color.FromArgb(214, 222, 208), WhiteRim = Color.FromArgb(172, 100, 116, 98), StoneGlow = Color.FromArgb(0, 255, 255, 255)
            },
            new SkinDef {
                NameZh = "深海夜色",
                Back = Color.FromArgb(16, 24, 36),
                Bg1 = Color.FromArgb(36, 56, 80), Bg2 = Color.FromArgb(10, 16, 26),
                Grain = Color.FromArgb(104, 140, 182), Grain2 = Color.FromArgb(4, 8, 16),
                Grid = Color.FromArgb(104, 134, 174), Border = Color.FromArgb(162, 192, 230),
                Star = Color.FromArgb(198, 220, 250), Label = Color.FromArgb(136, 166, 204),
                EdgeOuter = Color.FromArgb(215, 0, 0, 0), EdgeInner = Color.FromArgb(56, 206, 232, 255),
                Vignette = Color.FromArgb(132, 0, 0, 0),
                BlackA = Color.FromArgb(84, 92, 110), BlackB = Color.FromArgb(6, 8, 12), BlackRim = Color.FromArgb(190, 0, 0, 0),
                WhiteA = Color.FromArgb(250, 252, 255), WhiteB = Color.FromArgb(188, 202, 224), WhiteRim = Color.FromArgb(190, 96, 108, 136), StoneGlow = Color.FromArgb(130, 208, 234, 255)
            }
        };

        private int skin;
        /// <summary>当前皮肤序号（0~3）。切换时重建底纹缓存与棋子缓存。</summary>
        public int Skin
        {
            get { return skin; }
            set
            {
                int v = value;
                if (v < 0) v = 0;
                if (v >= Skins.Length) v = Skins.Length - 1;
                if (v == skin && bg != null) return;
                skin = v;
                if (bg != null) { bg.Dispose(); bg = null; }
                DropStoneCache();
                BackColor = Skins[skin].Back;
                Invalidate(true);
            }
        }

        public GoBoard Board;
        private int cell;
        private int originX;
        private int originY;

        private Bitmap bg;
        private int bgW = -1;
        private int bgH = -1;

        // ---------- 棋子模板缓存（立体化绘制一次，之后整盘贴图，避免每颗子重复建画刷） ----------
        private Bitmap stoneBmpB, stoneBmpW;
        private int stoneBmpR = -1;
        private int stoneBmpPad;

        /// <summary>鼠标悬停的交叉点（-1 = 没有），画半透明预落子。</summary>
        public int HoverX = -1, HoverY = -1;
        /// <summary>下一手该谁落：0 不预览 / 1 黑 / 2 白。由主界面在轮到自己时设置。</summary>
        public int NextColor = 0;

        private string resultText;
        private bool resultWin;
        private DateTime animStart = DateTime.MinValue;
        private System.Windows.Forms.Timer animTimer;

        /// <summary>地盘标记：按 y*19+x，0 无主 / 1 黑地 / 2 白地。</summary>
        public int[] OwnerMap;
        /// <summary>被判死的棋子位置。</summary>
        public bool[] DeadMap;

        // ---------- 特效层：落子弹跳、提子消散、星屑、连击飘字、彩带、横幅 ----------
        private class Spark
        {
            public float X, Y, VX, VY, Age, Life, Size, Rot, Spin;
            public Color C;
            public int Kind;      // 0 星屑点 1 飘字 2 扩散环 3 彩带 4 安慰星
            public string Text;
        }
        private class Ghost
        {
            public int I;         // 盘面下标
            public int C;         // 原棋子颜色
            public DateTime T;
        }
        private static readonly Random fxRnd = new Random();
        private readonly List<Spark> sparks = new List<Spark>();
        private readonly List<Ghost> ghosts = new List<Ghost>();
        private int dropX = -1, dropY = -1, dropC;
        private DateTime dropT = DateTime.MinValue;
        private string bannerText, bannerSub;
        private DateTime bannerT = DateTime.MinValue;
        private Color bannerC = Color.FromArgb(255, 214, 92);
        private float bannerHold = 3.2f;
        private string bannerAvatar = "happy";
        private DateTime fxWinT = DateTime.MinValue;
        private int[] moveSnap;

        public void SetMarks(int[] owner, bool[] dead)
        {
            OwnerMap = owner;
            DeadMap = dead;
            Invalidate();
        }

        public void ClearMarks()
        {
            OwnerMap = null;
            DeadMap = null;
            Invalidate();
        }

        public BoardPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Skins[0].Back;
            animTimer = new System.Windows.Forms.Timer();
            animTimer.Interval = 30;
            animTimer.Tick += new EventHandler(delegate
            {
                Invalidate();
                // 没有结果横幅也没有特效时停表，别让程序空转
                if (resultText == null && !FxBusy()) animTimer.Stop();
            });
        }

        /// <summary>对局结束后播放胜负动画，动画结束后保留结果横幅，直到新局。</summary>
        public void ShowResult(string text, bool win)
        {
            resultText = text;
            resultWin = win;
            animStart = DateTime.Now;
            animTimer.Start();
            Invalidate();
        }

        public void HideResult()
        {
            resultText = null;
            animTimer.Stop();
            Invalidate();
        }

        private void Layout2()
        {
            // 留出左侧行号、底部列标的宽度，再按剩余空间取格距，避免小窗时坐标被裁掉
            float byW = Width / (18f + 0.72f + 0.18f + 0.6f);
            float byH = Height / (18f + 0.2f + 1.05f + 0.6f);
            cell = (int)Math.Max(8f, Math.Min(byW, byH));
            float gridW = cell * 18f;
            float gridH = cell * 18f;
            float leftPad = cell * 0.72f;
            float topPad = cell * 0.2f;
            originX = (int)((Width - (leftPad + gridW + cell * 0.18f)) / 2f + leftPad);
            originY = (int)((Height - (topPad + gridH + cell * 1.05f)) / 2f + topPad);
        }

        public int[] HitTest(int mx, int my)
        {
            Layout2();
            int x = (int)Math.Round((mx - originX) / (double)cell);
            int y = (int)Math.Round((my - originY) / (double)cell);
            if (x < 0 || x > 18 || y < 0 || y > 18) return null;
            double dx = mx - (originX + x * cell);
            double dy = my - (originY + y * cell);
            if (Math.Sqrt(dx * dx + dy * dy) > cell * 0.55) return null;
            return new int[] { x, y };
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            DropStoneCache();
            Invalidate(true);
        }

        private void DropStoneCache()
        {
            if (stoneBmpB != null) { stoneBmpB.Dispose(); stoneBmpB = null; }
            if (stoneBmpW != null) { stoneBmpW.Dispose(); stoneBmpW = null; }
            stoneBmpR = -1;
        }

        // ---------- 棋盘底纹：木纹 + 年轮 + 斑驳 + 暗角 + 立体板面，缓存成位图 ----------
        private void BuildBackground()
        {
            if (bg != null) { bg.Dispose(); bg = null; }
            int w = Math.Max(1, Width), h = Math.Max(1, Height);
            bg = new Bitmap(w, h);
            Layout2();
            using (Graphics g = Graphics.FromImage(bg))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                SkinDef sk = Skins[skin];
                bool dark = sk.Bg1.GetBrightness() < 0.45f;
                Rectangle r = new Rectangle(0, 0, w, h);
                using (LinearGradientBrush lb = new LinearGradientBrush(r, sk.Bg1, sk.Bg2, 38f))
                {
                    g.FillRectangle(lb, r);
                }

                Random rnd = new Random(20261221);
                // 细木纹
                int lines = Math.Max(40, h / 4);
                for (int i = 0; i < lines; i++)
                {
                    float baseY = rnd.Next(-20, h + 20);
                    float amp = 1.5f + (float)rnd.NextDouble() * 6f;
                    float freq = 0.004f + (float)rnd.NextDouble() * 0.012f;
                    int alpha = 6 + rnd.Next(16);
                    if (dark) alpha += 8;
                    using (Pen p = new Pen(Color.FromArgb(alpha, sk.Grain), 1f))
                    {
                        PointF prev = new PointF(0, baseY);
                        for (int x = 0; x <= w; x += 14)
                        {
                            PointF cur = new PointF(x, baseY + (float)Math.Sin(x * freq + i) * amp);
                            g.DrawLine(p, prev, cur);
                            prev = cur;
                        }
                    }
                }

                // 更粗的深色纹路，做出年轮感
                for (int i = 0; i < 14; i++)
                {
                    float baseY = rnd.Next(0, h);
                    using (Pen p = new Pen(Color.FromArgb(14, sk.Grain2), 2.2f))
                    {
                        PointF prev = new PointF(0, baseY);
                        for (int x = 0; x <= w; x += 18)
                        {
                            PointF cur = new PointF(x, baseY + (float)Math.Sin(x * 0.008 + i * 2.1) * 9f);
                            g.DrawLine(p, prev, cur);
                            prev = cur;
                        }
                    }
                }

                // 年轮弧：几道极淡的同心弧，木料感更足
                for (int i = 0; i < 5; i++)
                {
                    float rw = w * (0.32f + i * 0.16f);
                    float rh = h * (0.26f + i * 0.15f);
                    float cx = w * (0.18f + 0.09f * i);
                    float cy = h * (0.16f + 0.11f * i);
                    using (Pen ap = new Pen(Color.FromArgb(dark ? 12 : 16, sk.Grain2), 3.5f))
                    {
                        g.DrawArc(ap, cx - rw, cy - rh, rw * 2, rh * 2, 200f + i * 9f, 118f);
                    }
                }

                // 斑驳（细小的深浅点，仿木料棕眼）
                int spots = Math.Max(180, (w * h) / 2600);
                for (int i = 0; i < spots; i++)
                {
                    int px = rnd.Next(0, w), py = rnd.Next(0, h);
                    int al = 4 + rnd.Next(9);
                    float rx = 0.8f + (float)rnd.NextDouble() * 2.2f;
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(al, rnd.Next(2) == 0 ? sk.Grain : sk.Grain2)))
                    {
                        g.FillEllipse(sb, px, py, rx, rx * 0.8f);
                    }
                }

                // 左上高光带（模拟一盏斜射的灯）
                PointF p0 = new PointF(0, 0), p1 = new PointF(w, h);
                using (LinearGradientBrush gloss = new LinearGradientBrush(p0, p1,
                    Color.FromArgb(dark ? 16 : 26, 255, 250, 235), Color.FromArgb(0, 255, 255, 255)))
                {
                    g.FillRectangle(gloss, r);
                }

                // 棋盘板面立体感：网格区外扩的柔和投影
                Rectangle grid = new Rectangle(originX, originY, cell * 18, cell * 18);
                for (int i = 1; i <= 9; i++)
                {
                    Rectangle sh = Rectangle.Inflate(grid, i * 2, i * 2);
                    int a = (int)(26 * (1f - i / 10f));
                    using (Pen sp2 = new Pen(Color.FromArgb(dark ? a + 6 : a, 0, 0, 0), 2f))
                    {
                        g.DrawRectangle(sp2, sh);
                    }
                }
                // 网格区内侧的暗角，让盘面像微微凹进去
                for (int i = 0; i < 7; i++)
                {
                    Rectangle inr = Rectangle.Inflate(grid, -i, -i);
                    if (inr.Width <= 0 || inr.Height <= 0) break;
                    int a = (int)(20 * (1f - i / 7f));
                    using (Pen ip = new Pen(Color.FromArgb(a, 0, 0, 0), 2f))
                    {
                        g.DrawRectangle(ip, inr);
                    }
                }
                // 板面内缘亮线
                using (Pen gl = new Pen(Color.FromArgb(dark ? 40 : 70, 255, 252, 240), 1.4f))
                {
                    g.DrawRectangle(gl, grid.X - 1, grid.Y - 1, grid.Width + 2, grid.Height + 2);
                }

                // 四周压暗（暗角）
                using (GraphicsPath vp = new GraphicsPath())
                {
                    vp.AddEllipse(-w * 0.22f, -h * 0.28f, w * 1.44f, h * 1.56f);
                    using (PathGradientBrush pb = new PathGradientBrush(vp))
                    {
                        pb.CenterColor = Color.FromArgb(0, 0, 0, 0);
                        pb.SurroundColors = new Color[] { sk.Vignette };
                        g.FillRectangle(pb, r);
                    }
                }

                // 棋盘外框
                using (Pen edge = new Pen(sk.EdgeOuter, 3f))
                {
                    g.DrawRectangle(edge, 1, 1, w - 3, h - 3);
                }
                using (Pen inner = new Pen(sk.EdgeInner, 1f))
                {
                    g.DrawRectangle(inner, 4, 4, w - 9, h - 9);
                }
            }
            bgW = w;
            bgH = h;
        }

        // ---------- 棋子：一次性烘焙成立体模板，棋盘上整颗贴图 ----------
        private void EnsureStoneCache(float r)
        {
            int rr = (int)Math.Round(r);
            if (stoneBmpR == rr && stoneBmpB != null && stoneBmpW != null) return;
            DropStoneCache();
            stoneBmpR = rr;
            stoneBmpPad = rr / 3 + 4;
            stoneBmpB = MakeStone(rr, stoneBmpPad, true);
            stoneBmpW = MakeStone(rr, stoneBmpPad, false);
        }

        /// <summary>画一颗立体棋子：接触阴影 + 球面渐变 + 主高光 + 下缘反光 + 边缘环 + 细棕眼。</summary>
        private Bitmap MakeStone(int r, int pad, bool black)
        {
            // 白子在浅木底上看着会比黑子小一圈，按 4.5% 补回来（真实棋具也常做这种视觉补偿）
            if (!black) r = (int)Math.Round(r * 1.045f);
            int size = (r + pad) * 2;
            Bitmap bmp = new Bitmap(size, size);
            SkinDef sk = Skins[skin];
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                float cx = size / 2f, cy = size / 2f;

                // 接触阴影：三圈偏移递减，落在盘面上
                float[] offs = new float[] { 0.13f, 0.10f, 0.07f };
                int[] als = new int[] { 14, 24, 34 };
                for (int i = 0; i < 3; i++)
                {
                    float rr2 = r * (0.98f - i * 0.02f);
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(black ? als[i] + 6 : als[i] + 12, 0, 0, 0)))
                    {
                        g.FillEllipse(sb, cx - rr2, cy - rr2 + r * offs[i], rr2 * 2, rr2 * 2);
                    }
                }

                RectangleF body = new RectangleF(cx - r, cy - r, r * 2, r * 2);
                // 球面主体：中心点偏左上，做出受光面
                using (GraphicsPath bp = new GraphicsPath())
                {
                    bp.AddEllipse(body);
                    using (PathGradientBrush pb = new PathGradientBrush(bp))
                    {
                        pb.CenterPoint = new PointF(cx - r * 0.30f, cy - r * 0.34f);
                        pb.CenterColor = black ? sk.BlackA : sk.WhiteA;
                        pb.SurroundColors = new Color[] { black ? sk.BlackB : sk.WhiteB };
                        pb.FocusScales = new PointF(black ? 0.30f : 0.26f, black ? 0.28f : 0.24f);
                        g.FillPath(pb, bp);
                    }
                }

                // 主高光（上方椭圆，柔和）
                using (GraphicsPath hp = new GraphicsPath())
                {
                    hp.AddEllipse(cx - r * 0.74f, cy - r * 0.80f, r * 0.88f, r * 0.64f);
                    using (PathGradientBrush pb = new PathGradientBrush(hp))
                    {
                        pb.CenterColor = black ? Color.FromArgb(82, 255, 255, 255) : Color.FromArgb(196, 255, 255, 255);
                        pb.SurroundColors = new Color[] { Color.FromArgb(0, 255, 255, 255) };
                        g.FillPath(pb, hp);
                    }
                }

                // 下缘反光（环境光，让球体不显死板）
                using (GraphicsPath hp2 = new GraphicsPath())
                {
                    hp2.AddEllipse(cx - r * 0.44f, cy + r * 0.30f, r * 1.10f, r * 0.58f);
                    using (PathGradientBrush pb2 = new PathGradientBrush(hp2))
                    {
                        pb2.CenterColor = black
                            ? Color.FromArgb(32, 190, 214, 255)
                            : Color.FromArgb(72, 255, 250, 236);
                        pb2.SurroundColors = new Color[] { Color.FromArgb(0, 255, 255, 255) };
                        g.FillPath(pb2, hp2);
                    }
                }

                // 细棕眼：仿蛤石 / 那智黑的微纹理
                Random nr = new Random(r * 31 + (black ? 7 : 13));
                int dots = Math.Max(24, r * 3);
                for (int i = 0; i < dots; i++)
                {
                    double ang = nr.NextDouble() * Math.PI * 2;
                    double rad = Math.Sqrt(nr.NextDouble()) * (r - 1.5f);
                    float px = cx + (float)(Math.Cos(ang) * rad);
                    float py = cy + (float)(Math.Sin(ang) * rad);
                    int a = black ? (8 + nr.Next(10)) : (5 + nr.Next(8));
                    using (SolidBrush sb = new SolidBrush(black
                        ? Color.FromArgb(a, 255, 255, 255)
                        : Color.FromArgb(a, 120, 108, 88)))
                    {
                        g.FillEllipse(sb, px - 1f, py - 1f, 1.8f, 1.8f);
                    }
                }

                // 边缘环
                using (Pen rim = new Pen(black ? sk.BlackRim : sk.WhiteRim, Math.Max(1f, r * 0.048f)))
                {
                    g.DrawEllipse(rim, cx - r + 0.6f, cy - r + 0.6f, r * 2 - 1.2f, r * 2 - 1.2f);
                }
                // 白子整圈薄亮边，浅底上轮廓不被吃掉
                if (!black)
                {
                    using (Pen wr = new Pen(Color.FromArgb(120, 255, 255, 255), Math.Max(1f, r * 0.04f)))
                    {
                        g.DrawEllipse(wr, cx - r + 0.5f, cy - r + 0.5f, r * 2 - 1f, r * 2 - 1f);
                    }
                }
                // 顶部亮边（模拟薄薄的抛光亮边）
                using (Pen tl = new Pen(Color.FromArgb(black ? 90 : 150, 255, 255, 255), Math.Max(1f, r * 0.035f)))
                {
                    g.DrawArc(tl, cx - r + r * 0.06f, cy - r + r * 0.06f, r * 2 - r * 0.12f, r * 2 - r * 0.12f, 196f, 92f);
                }
                // 深色皮肤上给黑子补一圈细反光环（只在边缘露一线，不能糊成一圈灰）
                if (black && sk.StoneGlow.A > 0)
                {
                    Color g0 = sk.StoneGlow;
                    using (Pen gOut = new Pen(Color.FromArgb(Math.Max(0, g0.A / 3), g0), Math.Max(1.8f, r * 0.11f)))
                    {
                        g.DrawEllipse(gOut, cx - r - 1.2f, cy - r - 1.2f, r * 2 + 2.4f, r * 2 + 2.4f);
                    }
                    using (Pen gIn = new Pen(Color.FromArgb(Math.Min(255, g0.A + 60), g0), Math.Max(1f, r * 0.05f)))
                    {
                        g.DrawEllipse(gIn, cx - r - 0.4f, cy - r - 0.4f, r * 2 + 0.8f, r * 2 + 0.8f);
                    }
                }
            }
            return bmp;
        }

        /// <summary>贴一颗棋子；scale 用于落子弹跳与提子消散。</summary>
        private void DrawStoneCached(Graphics g, float cx, float cy, float scale, int color)
        {
            EnsureStoneCache(cell * 0.475f);
            Bitmap bmp = color == 1 ? stoneBmpB : stoneBmpW;
            if (bmp == null) return;
            float half = bmp.Width / 2f;
            if (Math.Abs(scale - 1f) < 0.015f)
            {
                g.DrawImageUnscaled(bmp, (int)Math.Round(cx - half), (int)Math.Round(cy - half));
            }
            else
            {
                InterpolationMode old = g.InterpolationMode;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(bmp, cx - half * scale, cy - half * scale, bmp.Width * scale, bmp.Height * scale);
                g.InterpolationMode = old;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Layout2();
            Graphics g = e.Graphics;
            SkinDef sk = Skins[skin];
            if (bg == null || bgW != Width || bgH != Height) BuildBackground();
            g.DrawImageUnscaled(bg, 0, 0);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            float penW = Math.Max(1f, cell * 0.045f);
            Color lineColor = sk.Grid;
            int gridEnd = 18 * cell;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen pen = new Pen(lineColor, penW))
            {
                for (int i = 0; i < 19; i++)
                {
                    float y = originY + i * cell;
                    float x = originX + i * cell;
                    g.DrawLine(pen, originX, y, originX + gridEnd, y);
                    g.DrawLine(pen, x, originY, x, originY + gridEnd);
                }
            }
            // 外框加粗 + 内侧一道细亮线
            using (Pen border = new Pen(sk.Border, Math.Max(1.6f, cell * 0.08f)))
            {
                g.DrawRectangle(border, originX, originY, gridEnd, gridEnd);
            }
            using (Pen bl = new Pen(Color.FromArgb(40, 255, 255, 255), 1f))
            {
                g.DrawRectangle(bl, originX + penW, originY + penW, gridEnd - penW * 2, gridEnd - penW * 2);
            }

            // 星位：小圆点 + 一圈极淡的光
            int[] sp = new int[] { 3, 9, 15 };
            float sr = Math.Max(2.2f, cell * 0.10f);
            foreach (int a in sp)
            {
                foreach (int b in sp)
                {
                    float px = originX + a * cell, py = originY + b * cell;
                    using (SolidBrush halo = new SolidBrush(Color.FromArgb(26, sk.Star)))
                    {
                        g.FillEllipse(halo, px - sr * 2.1f, py - sr * 2.1f, sr * 4.2f, sr * 4.2f);
                    }
                    using (SolidBrush sb = new SolidBrush(sk.Star))
                    {
                        g.FillEllipse(sb, px - sr, py - sr, sr * 2, sr * 2);
                    }
                }
            }

            if (Board != null)
            {
                // 棋子（含落子弹跳的那一颗）
                for (int y = 0; y < 19; y++)
                {
                    for (int x = 0; x < 19; x++)
                    {
                        int v = Board.Cells[y * 19 + x];
                        if (v == 0) continue;
                        float sc = 1f;
                        if (x == dropX && y == dropY && v == dropC) sc = DropScale();
                        DrawStoneCached(g, originX + x * cell, originY + y * cell, sc, v);
                    }
                }

                // 最后一手：落子后 3 秒呼吸放大，之后留一个静态细环
                if (Board.LastMoveX >= 0 && Board.Get(Board.LastMoveX, Board.LastMoveY) != 0)
                {
                    float cx = originX + Board.LastMoveX * cell;
                    float cy = originY + Board.LastMoveY * cell;
                    double lt = dropT == DateTime.MinValue ? 99 : (DateTime.Now - dropT).TotalSeconds;
                    float breathe = 1f;
                    int la = 210;
                    if (lt < 3.2)
                    {
                        float ph = (float)Math.Sin(lt * 6.4);
                        breathe = 1f + 0.18f * ph;
                        la = (int)(160 + 70 * (0.5f + 0.5f * ph));
                    }
                    float rad = cell * 0.19f * breathe;
                    using (Pen mp = new Pen(Color.FromArgb(Math.Max(0, Math.Min(255, la)), 226, 74, 46), Math.Max(1.6f, cell * 0.085f)))
                    {
                        g.DrawEllipse(mp, cx - rad, cy - rad, rad * 2, rad * 2);
                    }
                    if (lt < 3.2)
                    {
                        using (Pen mp2 = new Pen(Color.FromArgb(60, 255, 235, 200), Math.Max(1f, cell * 0.04f)))
                        {
                            g.DrawEllipse(mp2, cx - rad * 1.5f, cy - rad * 1.5f, rad * 3f, rad * 3f);
                        }
                    }
                }

                // 打劫禁着点
                if (Board.KoPoint >= 0)
                {
                    int kx = Board.KoPoint % 19, ky = Board.KoPoint / 19;
                    using (Pen kp = new Pen(Color.FromArgb(46, 110, 210), Math.Max(1.2f, cell * 0.07f)))
                    {
                        g.DrawRectangle(kp, originX + kx * cell - cell * 0.16f, originY + ky * cell - cell * 0.16f, cell * 0.32f, cell * 0.32f);
                    }
                }

                // 悬停预览：空点画半透明棋子 + 四向引导短线
                if (HoverX >= 0 && HoverY >= 0 && HoverX < 19 && HoverY < 19 && Board.Cells[HoverY * 19 + HoverX] == 0)
                {
                    float hx = originX + HoverX * cell, hy = originY + HoverY * cell;
                    float ln = cell * 0.26f, gap = cell * 0.34f;
                    using (Pen guide = new Pen(Color.FromArgb(120, sk.Border), Math.Max(1f, cell * 0.035f)))
                    {
                        g.DrawLine(guide, hx - gap - ln, hy, hx - gap, hy);
                        g.DrawLine(guide, hx + gap, hy, hx + gap + ln, hy);
                        g.DrawLine(guide, hx, hy - gap - ln, hx, hy - gap);
                        g.DrawLine(guide, hx, hy + gap, hx, hy + gap + ln);
                    }
                    EnsureStoneCache(cell * 0.475f);
                    Bitmap gbmp = NextColor == 1 ? stoneBmpB : (NextColor == 2 ? stoneBmpW : null);
                    if (gbmp != null)
                    {
                        ImageAttributes ia = new ImageAttributes();
                        ColorMatrix cm = new ColorMatrix();
                        cm.Matrix33 = 0.34f;
                        ia.SetColorMatrix(cm);
                        g.DrawImage(gbmp,
                            new Rectangle((int)(hx - gbmp.Width / 2f), (int)(hy - gbmp.Height / 2f), gbmp.Width, gbmp.Height),
                            0, 0, gbmp.Width, gbmp.Height, GraphicsUnit.Pixel, ia);
                        ia.Dispose();
                    }
                }
            }

            // 坐标
            float fs = Math.Max(7.5f, cell * 0.32f);
            using (Font f = new Font("Microsoft YaHei", fs, FontStyle.Regular, GraphicsUnit.Pixel))
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(200, sk.Label)))
            {
                colsBuffer = "ABCDEFGHJKLMNOPQRST";
                for (int i = 0; i < 19; i++)
                {
                    string s = colsBuffer[i].ToString();
                    SizeF sz = g.MeasureString(s, f);
                    g.DrawString(s, f, tb, originX + i * cell - sz.Width / 2, originY + gridEnd + cell * 0.20f);
                    string n = (19 - i).ToString();
                    SizeF sn = g.MeasureString(n, f);
                    g.DrawString(n, f, tb, originX - sn.Width - cell * 0.14f, originY + i * cell - sn.Height / 2);
                }
            }

            if (resultText != null)
            {
                DrawResultVeil(g);
                DrawMarks(g);
                DrawFx(g);
                DrawResultText(g);
            }
            else
            {
                DrawMarks(g);
                DrawFx(g);
            }
        }

        private static string colsBuffer = "ABCDEFGHJKLMNOPQRST";

        // ================= 特效接口 =================

        /// <summary>落子前先存一份盘面，落子后才能算出哪几颗子被提掉。</summary>
        public void BeginMove()
        {
            if (Board != null) moveSnap = (int[])Board.Cells.Clone();
        }

        /// <summary>落子之后调用：落子弹跳 + 涟漪 + 被提子消散 + 星屑 + 连击飘字。</summary>
        public void OnStonePlaced(int x, int y, int color, int captured)
        {
            Layout2();
            dropX = x; dropY = y; dropC = color; dropT = DateTime.Now;

            float cx = originX + x * cell;
            float cy = originY + y * cell;

            Spark ring = new Spark();
            ring.Kind = 2; ring.X = cx; ring.Y = cy; ring.Life = 0.55f;
            ring.C = color == 1 ? Color.FromArgb(230, 244, 236) : Color.FromArgb(70, 58, 44);
            sparks.Add(ring);

            int capCount = 0;
            if (moveSnap != null && Board != null)
            {
                for (int i = 0; i < 361; i++)
                {
                    if (moveSnap[i] != 0 && Board.Cells[i] == 0)
                    {
                        Ghost gh = new Ghost();
                        gh.I = i; gh.C = moveSnap[i]; gh.T = DateTime.Now;
                        ghosts.Add(gh);
                        capCount++;
                        Burst(originX + (i % 19) * cell, originY + (i / 19) * cell, 7, gh.C);
                    }
                }
            }
            moveSnap = null;

            if (capCount >= 3) FloatText(Lang.T("连击 ×") + capCount, Color.FromArgb(255, 214, 80), cell * 0.78f);
            else if (capCount > 0) Burst(cx, cy, 6, 0);

            animTimer.Start();
            Invalidate();
        }

        /// <summary>中央飘字（加星、连击、提示都走这里）。</summary>
        public void FloatText(string text, Color c, float sizePx)
        {
            Layout2();
            Spark s = new Spark();
            s.Kind = 1; s.Text = text; s.C = c; s.Life = 1.5f;
            s.X = Width / 2f; s.Y = Height * 0.36f; s.Size = sizePx;
            sparks.Add(s);
            animTimer.Start();
            Invalidate();
        }

        /// <summary>底部滑入的横幅：升段、徽章、周报都用它。</summary>
        public void ShowBanner(string text, string sub, Color c)
        {
            ShowBanner(text, sub, c, 3.2f, "happy");
        }

        public void ShowBanner(string text, string sub, Color c, float holdSec)
        {
            ShowBanner(text, sub, c, holdSec, "happy");
        }

        /// <summary>avatarName 决定横幅左边配哪个卡通形象。</summary>
        public void ShowBanner(string text, string sub, Color c, float holdSec, string avatarName)
        {
            bannerText = text;
            bannerSub = sub;
            bannerC = c;
            bannerHold = holdSec;
            bannerAvatar = avatarName == null ? "happy" : avatarName;
            bannerT = DateTime.Now;
            animTimer.Start();
            Invalidate();
        }

        /// <summary>胜利：满屏彩带；失败：几颗安慰星慢慢落下（不吓小孩）。</summary>
        public void Celebrate(bool win)
        {
            fxWinT = DateTime.Now;
            if (win)
            {
                Color[] pal = new Color[] {
                    Color.FromArgb(255, 92, 92), Color.FromArgb(255, 196, 60), Color.FromArgb(96, 208, 120),
                    Color.FromArgb(84, 168, 255), Color.FromArgb(200, 130, 255), Color.FromArgb(255, 140, 200),
                    Color.FromArgb(255, 240, 140) };
                for (int i = 0; i < 130; i++)
                {
                    Spark s = new Spark();
                    s.Kind = 3;
                    s.X = (float)(fxRnd.NextDouble() * Width);
                    s.Y = -20f - (float)(fxRnd.NextDouble() * Height * 0.55);
                    s.VY = (float)(cell * (1.8 + fxRnd.NextDouble() * 3.0));
                    s.VX = (float)((fxRnd.NextDouble() - 0.5) * cell * 1.6);
                    s.Life = 6.4f;
                    s.Size = Math.Max(3.5f, cell * (0.12f + (float)fxRnd.NextDouble() * 0.13f));
                    s.C = pal[fxRnd.Next(pal.Length)];
                    s.Rot = (float)(fxRnd.NextDouble() * 360);
                    s.Spin = (float)((fxRnd.NextDouble() - 0.5) * 760);
                    sparks.Add(s);
                }
            }
            else
            {
                for (int i = 0; i < 4; i++)
                {
                    Spark s = new Spark();
                    s.Kind = 4;
                    s.X = (float)(Width * (0.18 + fxRnd.NextDouble() * 0.64));
                    s.Y = -30f - i * cell * 1.4f;
                    s.VY = cell * 0.65f;
                    s.Life = 5.5f;
                    s.Size = cell * 0.30f;
                    s.C = Color.FromArgb(255, 232, 150);
                    s.Spin = (float)((fxRnd.NextDouble() - 0.5) * 60);
                    sparks.Add(s);
                }
            }
            animTimer.Start();
            Invalidate();
        }

        /// <summary>新局/悔棋时把正在播的特效全部收掉。</summary>
        public void ClearFx()
        {
            sparks.Clear();
            ghosts.Clear();
            dropX = -1; dropY = -1; dropT = DateTime.MinValue;
            bannerText = null; bannerT = DateTime.MinValue;
            fxWinT = DateTime.MinValue;
            moveSnap = null;
            Invalidate();
        }

        public bool FxBusy()
        {
            if (sparks.Count > 0 || ghosts.Count > 0) return true;
            if (bannerText != null && (DateTime.Now - bannerT).TotalSeconds < bannerHold + 0.7) return true;
            // 落子后的呼吸环要播满 3.2 秒
            if (dropT != DateTime.MinValue && (DateTime.Now - dropT).TotalSeconds < 3.4) return true;
            if (fxWinT != DateTime.MinValue && (DateTime.Now - fxWinT).TotalSeconds < 5.0) return true;
            return false;
        }

        private float DropScale()
        {
            if (dropT == DateTime.MinValue) return 1f;
            double t = (DateTime.Now - dropT).TotalSeconds;
            if (t >= 0.24) return 1f;
            double p = t / 0.24;
            if (p < 0) p = 0;
            double c1 = 1.70158, c3 = c1 + 1;
            double e = 1 + c3 * Math.Pow(p - 1, 3) + c1 * Math.Pow(p - 1, 2);
            if (e < 0) e = 0;
            return (float)(0.55 + 0.45 * e);
        }

        private void Burst(float x, float y, int n, int stoneColor)
        {
            for (int i = 0; i < n; i++)
            {
                double ang = fxRnd.NextDouble() * Math.PI * 2;
                double sp = cell * (1.5 + fxRnd.NextDouble() * 2.4);
                Spark s = new Spark();
                s.Kind = 0; s.X = x; s.Y = y;
                s.VX = (float)(Math.Cos(ang) * sp);
                s.VY = (float)(Math.Sin(ang) * sp);
                s.Life = (float)(0.34 + fxRnd.NextDouble() * 0.3);
                s.Size = Math.Max(1.6f, cell * (0.045f + (float)fxRnd.NextDouble() * 0.05f));
                s.C = stoneColor == 0
                    ? Color.FromArgb(255, 214, 96)
                    : (stoneColor == 1 ? Color.FromArgb(244, 240, 230) : Color.FromArgb(96, 96, 102));
                sparks.Add(s);
            }
        }

        private static void StarPath(Graphics g, float cx, float cy, float rad, Color fill, int alpha)
        {
            PointF[] pts = new PointF[10];
            for (int i = 0; i < 10; i++)
            {
                double ang = -Math.PI / 2 + i * Math.PI / 5;
                float rr = (i % 2 == 0) ? rad : rad * 0.45f;
                pts[i] = new PointF(cx + (float)(Math.Cos(ang) * rr), cy + (float)(Math.Sin(ang) * rr));
            }
            using (SolidBrush b = new SolidBrush(Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), fill)))
            {
                g.FillPolygon(b, pts);
            }
        }

        private void DrawFx(Graphics g)
        {
            const float dt = 0.033f;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // 被提子：向外散开 + 淡出
            for (int i = ghosts.Count - 1; i >= 0; i--)
            {
                Ghost gh = ghosts[i];
                double t = (DateTime.Now - gh.T).TotalSeconds;
                if (t > 0.36) { ghosts.RemoveAt(i); continue; }
                float p = (float)(t / 0.36);
                int gx = gh.I % 19, gy = gh.I / 19;
                float ox = gx - 9, oy = gy - 9;
                float len = (float)Math.Sqrt(ox * ox + oy * oy);
                if (len < 0.01f) { ox = 0; oy = -1; len = 1; }
                float cx = originX + gx * cell + ox / len * p * cell * 0.55f;
                float cy = originY + gy * cell + oy / len * p * cell * 0.55f;
                float rad = cell * 0.475f * (1f - p * 0.85f);
                Color cc = gh.C == 1 ? Color.FromArgb(28, 28, 32) : Color.FromArgb(252, 252, 246);
                int alpha = (int)(215 * (1 - p));
                using (SolidBrush b = new SolidBrush(Color.FromArgb(Math.Max(0, alpha), cc)))
                {
                    g.FillEllipse(b, cx - rad, cy - rad, rad * 2, rad * 2);
                }
            }

            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                Spark s = sparks[i];
                s.Age += dt;
                float p = s.Age / s.Life;
                if (p >= 1 || p < 0) { sparks.RemoveAt(i); continue; }

                if (s.Kind == 0)
                {
                    s.X += s.VX * dt; s.Y += s.VY * dt; s.VY += 240f * dt;
                    int a = (int)(255 * (1 - p));
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(Math.Max(0, a), s.C)))
                    {
                        g.FillEllipse(b, s.X - s.Size, s.Y - s.Size, s.Size * 2, s.Size * 2);
                    }
                }
                else if (s.Kind == 1)
                {
                    float rise = p * cell * 1.5f;
                    float sc = p < 0.18f ? 0.55f + p / 0.18f * 0.6f : 1.15f - (p - 0.18f) * 0.12f;
                    float alpha = p < 0.72f ? 1f : (1f - (p - 0.72f) / 0.28f);
                    using (Font f = new Font("Microsoft YaHei", Math.Max(12f, s.Size * sc), FontStyle.Bold, GraphicsUnit.Pixel))
                    {
                        SizeF sz = g.MeasureString(s.Text, f);
                        float x = s.X - sz.Width / 2f;
                        float y = s.Y - rise - sz.Height / 2f;
                        using (SolidBrush sh = new SolidBrush(Color.FromArgb((int)(120 * alpha), 0, 0, 0)))
                        {
                            g.DrawString(s.Text, f, sh, x + 2f, y + 2.5f);
                        }
                        using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(255 * alpha), s.C)))
                        {
                            g.DrawString(s.Text, f, b, x, y);
                        }
                    }
                }
                else if (s.Kind == 2)
                {
                    float rad = cell * (0.28f + p * 1.6f);
                    int a = (int)(150 * (1 - p));
                    using (Pen pe = new Pen(Color.FromArgb(Math.Max(0, a), s.C), Math.Max(1.2f, cell * 0.05f)))
                    {
                        g.DrawEllipse(pe, s.X - rad, s.Y - rad, rad * 2, rad * 2);
                    }
                }
                else if (s.Kind == 3)
                {
                    s.X += s.VX * dt; s.Y += s.VY * dt; s.VY += 130f * dt;
                    s.Rot += s.Spin * dt;
                    int a = p > 0.78f ? (int)(255 * (1 - (p - 0.78f) / 0.22f)) : 255;
                    GraphicsState st = g.Save();
                    g.TranslateTransform(s.X, s.Y);
                    g.RotateTransform(s.Rot);
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(Math.Max(0, a), s.C)))
                    {
                        g.FillRectangle(b, -s.Size / 2f, -s.Size / 4f, s.Size, s.Size / 2f);
                    }
                    g.Restore(st);
                }
                else if (s.Kind == 4)
                {
                    s.Y += s.VY * dt;
                    s.Rot += s.Spin * dt;
                    float pulse = 0.82f + 0.18f * (float)Math.Sin(p * 14);
                    StarPath(g, s.X, s.Y, s.Size * pulse, s.C, (int)(220 * (1 - p * 0.75f)));
                }
            }

            // 横幅
            if (bannerText != null)
            {
                double holdSec = bannerHold;
                double t = (DateTime.Now - bannerT).TotalSeconds;
                if (t < holdSec + 0.55)
                {
                    float inP = 1f;
                    if (t < 0.36) inP = (float)(t / 0.36);
                    else if (t > holdSec) inP = 1f - (float)((t - holdSec) / 0.5);
                    if (inP < 0) inP = 0;

                    float h = Math.Max(46f, cell * 1.5f);
                    float y = Height * 0.30f - h / 2f + (1 - inP) * h * 1.8f;
                    int pad = (int)Math.Max(16f, cell * 0.9f);
                    Rectangle box = new Rectangle(pad, (int)y, Width - pad * 2, (int)h);

                    using (LinearGradientBrush lg = new LinearGradientBrush(box,
                        Color.FromArgb(238, 24, 20, 16), Color.FromArgb(238, 56, 44, 26), 30f))
                    {
                        g.FillRectangle(lg, box);
                    }
                    using (Pen pe = new Pen(Color.FromArgb((int)(225 * inP), bannerC), 2f))
                    {
                        g.DrawRectangle(pe, box);
                    }
                    // 扫光
                    double sweep = (t / 1.5) % 1.0;
                    float sx = box.X + (float)(sweep * box.Width * 1.4) - box.Width * 0.2f;
                    using (LinearGradientBrush sb = new LinearGradientBrush(
                        new Rectangle((int)sx - 60, box.Y, 120, box.Height),
                        Color.FromArgb(0, 255, 255, 255), Color.FromArgb(120, 255, 252, 230), 0f))
                    {
                        g.FillRectangle(sb, new Rectangle((int)sx - 60, box.Y + 1, 120, box.Height - 2));
                    }

                    string txt = bannerSub == null ? bannerText : bannerText + "　" + bannerSub;

                    // 横幅左边贴上卡通形象（白色圆角小卡片，深色条上也干净）
                    int av = (int)(box.Height - 8);
                    Avatar.DrawCard(g, new Rectangle(box.X + 5, box.Y + 4, av, av), bannerAvatar,
                        Math.Max(6, av / 5));
                    av += 2;

                    using (Font f = new Font("Microsoft YaHei", Math.Max(15f, cell * 0.62f), FontStyle.Bold, GraphicsUnit.Pixel))
                    {
                        SizeF sz = g.MeasureString(txt, f);
                        float tx = box.X + av + 6 + (box.Width - av - 10 - sz.Width) / 2f;
                        if (tx < box.X + av + 6) tx = box.X + av + 6;
                        float ty = box.Y + (box.Height - sz.Height) / 2f;
                        using (SolidBrush sh = new SolidBrush(Color.FromArgb(150, 0, 0, 0)))
                        {
                            g.DrawString(txt, f, sh, tx + 2f, ty + 2.5f);
                        }
                        using (SolidBrush b = new SolidBrush(bannerC))
                        {
                            g.DrawString(txt, f, b, tx, ty);
                        }
                    }
                }
            }
        }

        /// <summary>地盘与死子标记：空点画小块（黑=实心黑方块，白=白方块），死子盖灰罩并打红叉。</summary>
        private void DrawMarks(Graphics g)
        {
            if (OwnerMap == null && DeadMap == null) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float sq = Math.Max(4f, cell * 0.26f);
            if (OwnerMap != null && Board != null)
            {
                for (int y = 0; y < 19; y++)
                {
                    for (int x = 0; x < 19; x++)
                    {
                        int i = y * 19 + x;
                        int owner = OwnerMap[i];
                        if (owner == 0 || Board.Cells[i] != 0) continue;
                        float cx = originX + x * cell, cy = originY + y * cell;
                        RectangleF rc = new RectangleF(cx - sq / 2f, cy - sq / 2f, sq, sq);
                        if (owner == 1)
                        {
                            using (SolidBrush b = new SolidBrush(Color.FromArgb(200, 16, 16, 18)))
                                g.FillRectangle(b, rc);
                            using (Pen p = new Pen(Color.FromArgb(90, 255, 255, 255), 1f))
                                g.DrawRectangle(p, rc.X, rc.Y, rc.Width, rc.Height);
                        }
                        else
                        {
                            using (SolidBrush b = new SolidBrush(Color.FromArgb(235, 251, 250, 246)))
                                g.FillRectangle(b, rc);
                            using (Pen p = new Pen(Color.FromArgb(150, 118, 112, 100), Math.Max(1f, cell * 0.028f)))
                                g.DrawRectangle(p, rc.X, rc.Y, rc.Width, rc.Height);
                        }
                    }
                }
            }

            if (DeadMap != null && Board != null)
            {
                float r = cell * 0.47f;
                float d = cell * 0.24f;
                for (int y = 0; y < 19; y++)
                {
                    for (int x = 0; x < 19; x++)
                    {
                        int i = y * 19 + x;
                        if (!DeadMap[i] || Board.Cells[i] == 0) continue;
                        float cx = originX + x * cell, cy = originY + y * cell;
                        using (SolidBrush gb = new SolidBrush(Color.FromArgb(105, 216, 216, 220)))
                            g.FillEllipse(gb, cx - r, cy - r, r * 2, r * 2);
                        using (Pen xp = new Pen(Color.FromArgb(240, 198, 40, 32), Math.Max(1.8f, cell * 0.10f)))
                        {
                            g.DrawLine(xp, cx - d, cy - d, cx + d, cy + d);
                            g.DrawLine(xp, cx - d, cy + d, cx + d, cy - d);
                        }
                    }
                }
            }
        }

        private void DrawResultVeil(Graphics g)
        {
            if (resultText == null) return;
            double t = animStart == DateTime.MinValue ? 9 : (DateTime.Now - animStart).TotalSeconds;
            float fade = t < 0.35 ? (float)(t / 0.35) : 1f;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            int veil = (int)(68 * fade);
            using (SolidBrush vb = new SolidBrush(Color.FromArgb(veil, 20, 12, 4)))
            {
                g.FillRectangle(vb, 0, 0, Width, Height);
            }

            // 扩散光环
            if (t < 1.6)
            {
                for (int k = 0; k < 3; k++)
                {
                    double tt = t - k * 0.22;
                    if (tt <= 0 || tt > 1.2) continue;
                    float p = (float)(tt / 1.2);
                    float rad = cell * (1.2f + p * 7.5f);
                    int a = (int)(90 * (1 - p));
                    using (Pen rp = new Pen(Color.FromArgb(a, resultWin ? 255 : 210, resultWin ? 226 : 120, resultWin ? 150 : 110), Math.Max(1.5f, cell * 0.06f)))
                    {
                        g.DrawEllipse(rp, Width / 2f - rad, Height / 2f - rad, rad * 2, rad * 2);
                    }
                }
            }
        }

        private void DrawResultText(Graphics g)
        {
            if (resultText == null) return;
            double t = animStart == DateTime.MinValue ? 9 : (DateTime.Now - animStart).TotalSeconds;

            float fade = t < 0.35 ? (float)(t / 0.35) : 1f;
            float scale = t < 0.5 ? 1.18f - 0.18f * (float)(t / 0.5) : 1f;

            g.SmoothingMode = SmoothingMode.AntiAlias;

            string main = resultText;
            float big = Math.Max(20f, cell * 1.55f) * scale;
            float small = Math.Max(10f, cell * 0.5f);
            using (Font f1 = new Font("Microsoft YaHei", big, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font f2 = new Font("Microsoft YaHei", small, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                SizeF s1 = g.MeasureString(main, f1);
                float tx = Width / 2f - s1.Width / 2f;
                float ty = Height / 2f - s1.Height / 2f - cell * 0.4f;

                // 描边 + 主色
                using (SolidBrush shadow = new SolidBrush(Color.FromArgb((int)(160 * fade), 0, 0, 0)))
                {
                    g.DrawString(main, f1, shadow, tx + 2.5f, ty + 3f);
                }
                Color c1 = resultWin ? Color.FromArgb(255, 236, 168) : Color.FromArgb(226, 226, 232);
                using (SolidBrush mb = new SolidBrush(Color.FromArgb((int)(255 * fade), c1)))
                {
                    g.DrawString(main, f1, mb, tx, ty);
                }

                string hint = Lang.T("点击「新 局」再来一盘");
                SizeF s2 = g.MeasureString(hint, f2);
                if (t > 0.7)
                {
                    float ha = (float)Math.Min(1.0, (t - 0.7) / 0.6);
                    using (SolidBrush hb = new SolidBrush(Color.FromArgb((int)(210 * ha), 250, 244, 232)))
                    {
                        g.DrawString(hint, f2, hb, Width / 2f - s2.Width / 2f, ty + s1.Height + cell * 0.45f);
                    }
                }
            }
        }
    }
}
