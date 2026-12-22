using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GoApp
{
    /// <summary>
    /// 卡通形象（表情包）。图片放在 exe 同目录的 avatar\ 下：happy / think / cheer / win /
    /// comfort / rest / medal / wow / sorry。加载时把纯白背景 flood fill 成透明，
    /// 这样同一张图在任何皮肤底色上都能直接贴。
    /// </summary>
    public static class Avatar
    {
        private static readonly Dictionary<string, Bitmap> cache = new Dictionary<string, Bitmap>();
        private static string dir;

        public static string Dir
        {
            get
            {
                if (dir == null) dir = Path.Combine(Application.StartupPath, "avatar");
                return dir;
            }
        }

        public static Bitmap Get(string name)
        {
            if (name == null || name.Length == 0) return null;
            if (cache.ContainsKey(name)) return cache[name];
            Bitmap result = null;
            try
            {
                string p = Path.Combine(Dir, name + ".png");
                if (File.Exists(p)) result = CutWhite(new Bitmap(p));
            }
            catch { result = null; }
            cache[name] = result;
            return result;
        }

        /// <summary>按比例居中画进 box；找不到图就什么也不画（绝不报错）。</summary>
        public static void Draw(Graphics g, Rectangle box, string name)
        {
            Bitmap bmp = Get(name);
            if (bmp == null) return;
            float sc = Math.Min(box.Width / (float)bmp.Width, box.Height / (float)bmp.Height);
            int w = Math.Max(1, (int)(bmp.Width * sc));
            int h = Math.Max(1, (int)(bmp.Height * sc));
            InterpolationMode old = g.InterpolationMode;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(bmp, box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h);
            g.InterpolationMode = old;
        }

        /// <summary>带白色圆角卡片的头像：深色底也能贴得干净，像一枚小徽章。</summary>
        public static void DrawCard(Graphics g, Rectangle box, string name, int radius)
        {
            GraphicsPath gp = new GraphicsPath();
            int d = radius * 2;
            if (d > box.Height) d = box.Height;
            if (d > box.Width) d = box.Width;
            gp.AddArc(box.X, box.Y, d, d, 180, 90);
            gp.AddArc(box.Right - d, box.Y, d, d, 270, 90);
            gp.AddArc(box.Right - d, box.Bottom - d, d, d, 0, 90);
            gp.AddArc(box.X, box.Bottom - d, d, d, 90, 90);
            gp.CloseFigure();

            using (SolidBrush cb = new SolidBrush(Color.FromArgb(252, 255, 255, 255)))
            {
                g.FillPath(cb, gp);
            }
            Region old = g.Clip;
            g.SetClip(gp, CombineMode.Intersect);
            Draw(g, new Rectangle(box.X, box.Y + 1, box.Width, box.Height), name);
            g.Clip = old;
            using (Pen pe = new Pen(Color.FromArgb(60, 90, 80, 66), 1f))
            {
                g.DrawPath(pe, gp);
            }
            gp.Dispose();
        }

        /// <summary>从四条边向内 flood fill，把接近纯白的背景抠掉；人物内部的白色（牙齿、高光）保留。</summary>
        private static Bitmap CutWhite(Bitmap src)
        {
            int w = src.Width, h = src.Height;
            Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.DrawImage(src, 0, 0, w, h);
            }
            src.Dispose();

            BitmapData bd = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int stride = bd.Stride;
            byte[] buf = new byte[stride * h];
            Marshal.Copy(bd.Scan0, buf, 0, buf.Length);

            bool[] seen = new bool[w * h];
            Stack<int> st = new Stack<int>();
            for (int x = 0; x < w; x++) { st.Push(x); st.Push((h - 1) * w + x); }
            for (int y = 0; y < h; y++) { st.Push(y * w); st.Push(y * w + w - 1); }

            while (st.Count > 0)
            {
                int idx = st.Pop();
                if (idx < 0 || idx >= w * h) continue;
                if (seen[idx]) continue;
                seen[idx] = true;
                int px = idx % w, py = idx / w;
                int o = py * stride + px * 4;
                int mn = Math.Min(buf[o + 2], Math.Min(buf[o + 1], buf[o]));
                if (mn < 226) continue;          // 不是白底，停止扩散
                buf[o + 3] = 0;
                if (px > 0) st.Push(idx - 1);
                if (px < w - 1) st.Push(idx + 1);
                if (py > 0) st.Push(idx - w);
                if (py < h - 1) st.Push(idx + w);
            }

            // 边缘柔化：把紧贴人物的近白像素压半透明，去掉锯齿白边
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int o = y * stride + x * 4;
                    if (buf[o + 3] == 0) continue;
                    int mn = Math.Min(buf[o + 2], Math.Min(buf[o + 1], buf[o]));
                    if (mn > 242) buf[o + 3] = (byte)(buf[o + 3] * 32 / 100);
                    else if (mn > 226) buf[o + 3] = (byte)(buf[o + 3] * 72 / 100);
                }
            }

            Marshal.Copy(buf, 0, bd.Scan0, buf.Length);
            b.UnlockBits(bd);
            return b;
        }
    }
}
