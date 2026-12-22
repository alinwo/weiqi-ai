using System;
using System.Collections.Generic;

namespace GoApp
{
    /// <summary>19路围棋棋盘：提子、打劫、禁自杀、中国规则数子。</summary>
    public class GoBoard
    {
        public const int N = 19;
        public int[] Cells;
        public int KoPoint;
        public int MoveNumber;
        public int CapturedByBlack;
        public int CapturedByWhite;
        public int LastMoveX = -1;
        public int LastMoveY = -1;
        public int ConsecutivePasses;

        private int[] stack = new int[N * N];
        private int[] mark = new int[N * N];
        private int[] libMark = new int[N * N];
        private int markGen;
        private int libGen;

        public GoBoard()
        {
            Cells = new int[N * N];
            KoPoint = -1;
        }

        public GoBoard Clone()
        {
            GoBoard b = new GoBoard();
            Array.Copy(Cells, b.Cells, Cells.Length);
            b.KoPoint = KoPoint;
            b.MoveNumber = MoveNumber;
            b.CapturedByBlack = CapturedByBlack;
            b.CapturedByWhite = CapturedByWhite;
            b.LastMoveX = LastMoveX;
            b.LastMoveY = LastMoveY;
            b.ConsecutivePasses = ConsecutivePasses;
            return b;
        }

        public static int Idx(int x, int y) { return y * N + x; }
        public static int Opp(int c) { return c == 1 ? 2 : 1; }
        public bool OnBoard(int x, int y) { return x >= 0 && x < N && y >= 0 && y < N; }
        public int Get(int x, int y) { return Cells[y * N + x]; }

        // 返回棋子数，libs 为气数
        public int CollectGroup(int x, int y, out int libs)
        {
            int color = Cells[y * N + x];
            libs = 0;
            if (color == 0) return 0;
            markGen++;
            if (markGen == int.MaxValue) { markGen = 1; Array.Clear(mark, 0, mark.Length); }
            libGen++;
            if (libGen == int.MaxValue) { libGen = 1; Array.Clear(libMark, 0, libMark.Length); }

            int top = 0;
            int count = 0;
            int start = y * N + x;
            stack[top++] = start;
            mark[start] = markGen;

            while (top > 0)
            {
                int p = stack[--top];
                count++;
                int px = p % N;
                int py = p / N;
                for (int d = 0; d < 4; d++)
                {
                    int nx = px, ny = py;
                    if (d == 0) nx--; else if (d == 1) nx++; else if (d == 2) ny--; else ny++;
                    if (nx < 0 || nx >= N || ny < 0 || ny >= N) continue;
                    int q = ny * N + nx;
                    int v = Cells[q];
                    if (v == 0)
                    {
                        if (libMark[q] != libGen) { libMark[q] = libGen; libs++; }
                    }
                    else if (v == color && mark[q] != markGen)
                    {
                        mark[q] = markGen;
                        stack[top++] = q;
                    }
                }
            }
            return count;
        }

        public bool HasLiberty(int x, int y)
        {
            int libs;
            CollectGroup(x, y, out libs);
            return libs > 0;
        }

        private int RemoveGroup(int x, int y)
        {
            int color = Cells[y * N + x];
            if (color == 0) return 0;
            markGen++;
            if (markGen == int.MaxValue) { markGen = 1; Array.Clear(mark, 0, mark.Length); }
            int top = 0;
            int removed = 0;
            int start = y * N + x;
            stack[top++] = start;
            mark[start] = markGen;
            Cells[start] = 0;
            removed++;
            while (top > 0)
            {
                int p = stack[--top];
                int px = p % N;
                int py = p / N;
                for (int d = 0; d < 4; d++)
                {
                    int nx = px, ny = py;
                    if (d == 0) nx--; else if (d == 1) nx++; else if (d == 2) ny--; else ny++;
                    if (nx < 0 || nx >= N || ny < 0 || ny >= N) continue;
                    int q = ny * N + nx;
                    if (Cells[q] == color && mark[q] != markGen)
                    {
                        mark[q] = markGen;
                        Cells[q] = 0;
                        removed++;
                        stack[top++] = q;
                    }
                }
            }
            return removed;
        }

        public bool Play(int x, int y, int color, out string err, out int captured)
        {
            err = null;
            captured = 0;
            if (!OnBoard(x, y)) { err = "超出棋盘范围"; return false; }
            int idx = y * N + x;
            if (Cells[idx] != 0) { err = "该点已有棋子"; return false; }
            if (KoPoint == idx)
            {
                // 劫点只在“单子提劫”时禁着；若这里能一次提两子以上（倒扑/回提多子），照样合法
                GoBoard probe = Clone();
                probe.KoPoint = -1;
                string pe; int pc;
                if (!probe.Play(x, y, color, out pe, out pc) || pc <= 1)
                {
                    err = "打劫：此处需先他处落子";
                    return false;
                }
            }

            int[] backup = (int[])Cells.Clone();
            int oldKo = KoPoint;
            int oldCb = CapturedByBlack;
            int oldCw = CapturedByWhite;
            int oldPass = ConsecutivePasses;

            Cells[idx] = color;
            int opp = Opp(color);
            int capPos = -1;
            int capSize = 0;
            int capCount = 0;

            for (int d = 0; d < 4; d++)
            {
                int nx = x, ny = y;
                if (d == 0) nx--; else if (d == 1) nx++; else if (d == 2) ny--; else ny++;
                if (nx < 0 || nx >= N || ny < 0 || ny >= N) continue;
                if (Cells[ny * N + nx] != opp) continue;
                int libs;
                int size = CollectGroup(nx, ny, out libs);
                if (libs == 0)
                {
                    if (capSize == 0) { capSize = size; capPos = ny * N + nx; }
                    capCount += RemoveGroup(nx, ny);
                }
            }

            int ownLibs;
            int ownSize = CollectGroup(x, y, out ownLibs);
            if (ownLibs == 0)
            {
                Array.Copy(backup, Cells, Cells.Length);
                KoPoint = oldKo;
                CapturedByBlack = oldCb;
                CapturedByWhite = oldCw;
                ConsecutivePasses = oldPass;
                err = "自杀手，禁止落子";
                return false;
            }

            if (color == 1) CapturedByBlack += capCount;
            else CapturedByWhite += capCount;
            captured = capCount;

            if (capCount == 1 && capSize == 1 && ownSize == 1 && ownLibs == 1) KoPoint = capPos;
            else KoPoint = -1;

            MoveNumber++;
            LastMoveX = x;
            LastMoveY = y;
            ConsecutivePasses = 0;
            return true;
        }

        public void Pass(int color)
        {
            KoPoint = -1;
            ConsecutivePasses++;
            MoveNumber++;
            LastMoveX = -1;
            LastMoveY = -1;
        }

        public int DeadBlack;
        public int DeadWhite;

        /// <summary>最近一次 Score 的地盘归属：0 无主 / 1 黑地 / 2 白地（按 y*19+x 索引）。</summary>
        public int[] OwnerMap;
        /// <summary>最近一次 Score 判死的棋子位置（按 y*19+x 索引）。</summary>
        public bool[] DeadMap;

        private List<int> regionPts = new List<int>();

        /// <summary>中国规则：先扣掉死子，再数子 + 单色包围的空点。返回黑方减去白方（含贴目）。</summary>
        public double Score(double komi, out int blackTerritory, out int whiteTerritory, out int blackStones, out int whiteStones)
        {
            return Score(komi, out blackTerritory, out whiteTerritory, out blackStones, out whiteStones, false);
        }

        /// <summary>
        /// estimateNeutral=true 时，对「两边都贴着的空地」（未封盘的双活口、大场）按双方接触子数估算归属，
        /// 棋没下完也能给出接近实际的形势。中国规则严格数子请传 false。
        /// </summary>
        public double Score(double komi, out int blackTerritory, out int whiteTerritory, out int blackStones, out int whiteStones, bool estimateNeutral)
        {
            int[] grid = (int[])Cells.Clone();
            int deadB = 0, deadW = 0;
            DeadMap = new bool[N * N];
            for (int k = 0; k < 3; k++)
            {
                int rb, rw;
                if (!RemoveDeadOnce(grid, out rb, out rw) || rb + rw == 0) break;
                deadB += rb; deadW += rw;
            }
            DeadBlack = deadB;
            DeadWhite = deadW;

            blackStones = 0; whiteStones = 0;
            for (int i = 0; i < grid.Length; i++)
            {
                if (grid[i] == 1) blackStones++;
                else if (grid[i] == 2) whiteStones++;
            }

            blackTerritory = 0; whiteTerritory = 0;
            OwnerMap = new int[N * N];
            markGen++;
            if (markGen == int.MaxValue) { markGen = 1; Array.Clear(mark, 0, mark.Length); }
            for (int i = 0; i < grid.Length; i++)
            {
                if (grid[i] != 0 || mark[i] == markGen) continue;
                int top = 0, count = 0;
                bool touchBlack = false, touchWhite = false;
                int nBlack = 0, nWhite = 0;
                regionPts.Clear();
                stack[top++] = i;
                mark[i] = markGen;
                while (top > 0)
                {
                    int p = stack[--top];
                    count++;
                    regionPts.Add(p);
                    int px = p % N, py = p / N;
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = px, ny = py;
                        if (d == 0) nx--; else if (d == 1) nx++; else if (d == 2) ny--; else ny++;
                        if (nx < 0 || nx >= N || ny < 0 || ny >= N) continue;
                        int q = ny * N + nx;
                        if (grid[q] == 0)
                        {
                            if (mark[q] != markGen) { mark[q] = markGen; stack[top++] = q; }
                        }
                        else if (grid[q] == 1) { touchBlack = true; nBlack++; }
                        else { touchWhite = true; nWhite++; }
                    }
                }
                int owner = 0;
                if (touchBlack && !touchWhite) { blackTerritory += count; owner = 1; }
                else if (touchWhite && !touchBlack) { whiteTerritory += count; owner = 2; }
                else if (estimateNeutral && touchBlack && touchWhite && nBlack != nWhite)
                {
                    // 未封盘的空地：谁贴的子多就估给谁
                    if (nBlack > nWhite) { blackTerritory += count; owner = 1; }
                    else { whiteTerritory += count; owner = 2; }
                }
                if (owner != 0)
                {
                    for (int k = 0; k < regionPts.Count; k++) OwnerMap[regionPts[k]] = owner;
                }
            }

            return (blackStones + blackTerritory) - (whiteStones + whiteTerritory + komi);
        }

        /// <summary>
        /// 找出“明显做不活”的棋块并清空：被对方包住、没有两个以上的眼。
        /// 保守处理：眼位空间较大（还能做活）的不算死，避免误杀活棋。
        /// </summary>
        private bool RemoveDeadOnce(int[] grid, out int removedB, out int removedW)
        {
            removedB = 0; removedW = 0;
            int n = N * N;
            int[] region = new int[n];
            for (int i = 0; i < n; i++) region[i] = -1;

            int[] rsize = new int[n + 2];
            int[] rborder = new int[n + 2]; // 1=黑 2=白 3=双方
            int[] rminx = new int[n + 2];
            int[] rmaxx = new int[n + 2];
            int[] rminy = new int[n + 2];
            int[] rmaxy = new int[n + 2];
            int rid = 0;
            for (int i = 0; i < n; i++)
            {
                if (grid[i] != 0 || region[i] != -1) continue;
                int top = 0, cnt = 0, border = 0;
                int mnx = N, mxx = -1, mny = N, mxy = -1;
                stack[top++] = i; region[i] = rid;
                while (top > 0)
                {
                    int p = stack[--top]; cnt++;
                    int px = p % N, py = p / N;
                    if (px < mnx) mnx = px;
                    if (px > mxx) mxx = px;
                    if (py < mny) mny = py;
                    if (py > mxy) mxy = py;
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = px, ny = py;
                        if (d == 0) nx--; else if (d == 1) nx++; else if (d == 2) ny--; else ny++;
                        if (nx < 0 || nx >= N || ny < 0 || ny >= N) continue;
                        int q = ny * N + nx;
                        if (grid[q] == 0)
                        {
                            if (region[q] == -1) { region[q] = rid; stack[top++] = q; }
                        }
                        else border |= (grid[q] == 1 ? 1 : 2);
                    }
                }
                rsize[rid] = cnt; rborder[rid] = border;
                rminx[rid] = mnx; rmaxx[rid] = mxx; rminy[rid] = mny; rmaxy[rid] = mxy;
                rid++;
            }

            int[] gid = new int[n];
            int gcount = 0;
            List<int> kill = new List<int>();

            for (int i = 0; i < n; i++)
            {
                if (grid[i] == 0 || gid[i] != 0) continue;
                gcount++;
                int color = grid[i];
                List<int> pts = new List<int>();
                int top = 0;
                stack[top++] = i; gid[i] = gcount;
                while (top > 0)
                {
                    int p = stack[--top];
                    pts.Add(p);
                    int px = p % N, py = p / N;
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = px, ny = py;
                        if (d == 0) nx--; else if (d == 1) nx++; else if (d == 2) ny--; else ny++;
                        if (nx < 0 || nx >= N || ny < 0 || ny >= N) continue;
                        int q = ny * N + nx;
                        if (grid[q] == color && gid[q] == 0) { gid[q] = gcount; stack[top++] = q; }
                    }
                }

                int colorBit = (color == 1) ? 1 : 2;
                bool[] seenRegion = new bool[rid];
                int eyes = 0, libArea = 0, smallEyeArea = 0;
                bool pressedByOpponent = false;
                bool hasLongEye = false;   // 直四这类能做出两眼的眼形，判活

                foreach (int p in pts)
                {
                    int px = p % N, py = p / N;
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = px, ny = py;
                        if (d == 0) nx--; else if (d == 1) nx++; else if (d == 2) ny--; else ny++;
                        if (nx < 0 || nx >= N || ny < 0 || ny >= N) continue;
                        int q = ny * N + nx;
                        if (grid[q] != 0) continue;
                        int r = region[q];
                        if (r < 0 || seenRegion[r]) continue;
                        seenRegion[r] = true;
                        libArea += rsize[r];
                        bool boundedByMe = (rborder[r] & colorBit) != 0 && (rborder[r] & (3 - colorBit)) == 0;
                        bool touchesOpp = (rborder[r] & (3 - colorBit)) != 0;
                        if (boundedByMe)
                        {
                            // 单点眼位要排除「假眼」：斜对角被对方占住的不算眼
                            bool realEye = true;
                            if (rsize[r] == 1) realEye = !IsFalseEye(grid, rminx[r], rminy[r], color);
                            if (realEye)
                            {
                                eyes++;
                                if (rsize[r] <= 4) smallEyeArea += rsize[r];
                                if (rsize[r] >= 4) hasLongEye = true;
                            }
                            else
                            {
                                // 假眼当空点处理：对方也能进来，算被压住
                                pressedByOpponent = true;
                            }
                        }
                        if (touchesOpp) pressedByOpponent = true;
                    }
                }

                if (!pressedByOpponent && libArea > 0) continue;   // 自己围出的大空，不是被吃对象
                bool dead;
                if (eyes >= 2) dead = false;                        // 两眼活棋
                else if (eyes == 1 && hasLongEye) dead = false;      // 眼位够大，能做出两眼
                else if (eyes == 1) dead = (libArea <= 4);           // 只有一只小眼：直三/方四这类死形
                else dead = (libArea <= 8);                          // 一只眼都没有，气很少又被压住

                if (dead)
                {
                    foreach (int p in pts)
                    {
                        grid[p] = 0;
                        if (DeadMap != null) DeadMap[p] = true;
                    }
                    if (color == 1) removedB += pts.Count; else removedW += pts.Count;
                }
            }
            return true;
        }

        /// <summary>单点眼位是不是假眼：四个斜角只要被对方占住，就算假眼。</summary>
        private bool IsFalseEye(int[] grid, int x, int y, int color)
        {
            for (int d = 0; d < 4; d++)
            {
                int nx = x + ((d == 0 || d == 2) ? -1 : 1);
                int ny = y + ((d < 2) ? -1 : 1);
                if (nx < 0 || nx >= N || ny < 0 || ny >= N) continue;
                if (grid[ny * N + nx] == Opp(color)) return true;
            }
            return false;
        }

        /// <summary>自己落子在己方真眼里（会填掉自己的眼），用于AI避免。</summary>
        public bool IsSelfEye(int x, int y, int color)
        {
            if (Cells[y * N + x] != 0) return false;
            // 四个正方向：己方或棋盘外
            for (int d = 0; d < 4; d++)
            {
                int nx = x, ny = y;
                if (d == 0) nx--; else if (d == 1) nx++; else if (d == 2) ny--; else ny++;
                if (nx < 0 || nx >= N || ny < 0 || ny >= N) continue;
                if (Cells[ny * N + nx] != color) return false;
            }
            // 斜方向：己方或棋盘外，至少三个
            int own = 0;
            for (int d = 0; d < 4; d++)
            {
                int nx = x + ((d == 0 || d == 2) ? -1 : 1);
                int ny = y + ((d < 2) ? -1 : 1);
                if (nx < 0 || nx >= N || ny < 0 || ny >= N) { own++; continue; }
                if (Cells[ny * N + nx] == color) own++;
            }
            return own >= 3;
        }

        public bool IsLegal(int x, int y, int color)
        {
            if (!OnBoard(x, y)) return false;
            if (Cells[y * N + x] != 0) return false;
            if (KoPoint == y * N + x) return false;
            GoBoard t = Clone();
            string e; int c;
            return t.Play(x, y, color, out e, out c);
        }
    }
}
