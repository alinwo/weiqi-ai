using System;

namespace GoApp
{
    /// <summary>围棋让子：标准星位摆放（19 路，x = 列 0..18 左→右，y = 行 0..18 上→下）。</summary>
    public static class Handicap
    {
        /// <summary>
        /// n = 2~18 返回 n 个让子点；0/1 或超范围返回空数组。
        /// 2~9 用标准星位（中国棋院惯例）；10~18 为非标准超让子，在九子之上按固定顺序补点。
        /// </summary>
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
            }
            if (n < 10 || n > 18) return new int[0][];

            // 超让子（10~18）：九子之外按「边内点 → 中央接应点」固定顺序补摆，保证点位不重复、不贴边
            int[][] nine = new int[][] { tr, bl, br, tl, lf, rt, up, dn, md };
            int[][] extra = new int[][]
            {
                new int[] { 3, 6 }, new int[] { 15, 6 }, new int[] { 3, 12 }, new int[] { 15, 12 },
                new int[] { 6, 3 }, new int[] { 12, 3 }, new int[] { 6, 15 }, new int[] { 12, 15 },
                new int[] { 9, 6 }
            };
            int[][] pts = new int[n][];
            for (int i = 0; i < 9; i++) pts[i] = nine[i];
            for (int i = 9; i < n; i++) pts[i] = extra[i - 9];
            return pts;
        }

        /// <summary>让 n 子时按中国规则常见的等效贴目：让子局为 0。</summary>
        public static double KomiFor(int n)
        {
            return n >= 2 ? 0.0 : 7.5;
        }
    }
}
