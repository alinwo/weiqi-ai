using System;

namespace GoApp
{
    /// <summary>围棋让子：标准星位摆放（19 路，x = 列 0..18 左→右，y = 行 0..18 上→下）。</summary>
    public static class Handicap
    {
        /// <summary>n = 2~9 返回 n 个让子点；0/1 或超范围返回空数组。</summary>
        public static int[][] PointsFor(int n)
        {
            int[] tl = new int[] { 3, 3 }, tr = new int[] { 15, 3 }, bl = new int[] { 3, 15 }, br = new int[] { 15, 15 };
            int[] up = new int[] { 9, 3 }, dn = new int[] { 9, 15 }, lf = new int[] { 3, 9 }, rt = new int[] { 15, 9 };
            int[] md = new int[] { 9, 9 };
            switch (n)
            {
                case 2: return new int[][] { tr, bl };
                case 3: return new int[][] { tr, bl, br };
                case 4: return new int[][] { tr, bl, br, tl };
                case 5: return new int[][] { tr, bl, br, tl, md };
                case 6: return new int[][] { tr, bl, br, tl, lf, rt };
                case 7: return new int[][] { tr, bl, br, tl, lf, rt, md };
                case 8: return new int[][] { tr, bl, br, tl, lf, rt, up, dn };
                case 9: return new int[][] { tr, bl, br, tl, lf, rt, up, dn, md };
                default: return new int[0][];
            }
        }

        /// <summary>让 n 子时按中国规则常见的等效贴目：让子局为 0。</summary>
        public static double KomiFor(int n)
        {
            return n >= 2 ? 0.0 : 7.5;
        }
    }
}
