using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace GoApp
{
    /// <summary>内置围棋AI：低段位用启发式评估，高段位用蒙特卡洛树搜索（MCTS）。</summary>
    public class AiEngine
    {
        public int Level;                 // 1..10
        public double Komi = 7.5;         // 贴目：内部终局评估用，由界面传入
        private Random rng;

        public AiEngine(int level, int seed)
        {
            Level = level;
            rng = new Random(seed);
        }

        public static int TimeForLevel(int level)
        {
            switch (level)
            {
                case 1: return 10;
                case 2: return 30;
                case 3: return 120;
                case 4: return 250;
                case 5: return 450;
                case 6: return 800;
                case 7: return 1400;
                case 8: return 2400;
                case 9: return 3800;
                default: return 6000;
            }
        }

        /// <summary>返回落子坐标；null 表示停一手（弃权）。</summary>
        public int[] Think(GoBoard board, int color)
        {
            if (Level <= 2) return WeakMove(board, color);
            return MctsMove(board, color, TimeForLevel(Level));
        }

        private int[] WeakMove(GoBoard board, int color)
        {
            List<int[]> cands = new List<int[]>();
            for (int y = 0; y < GoBoard.N; y++)
            {
                for (int x = 0; x < GoBoard.N; x++)
                {
                    if (board.Cells[y * GoBoard.N + x] != 0) continue;
                    if (!board.IsLegal(x, y, color)) continue;
                    if (board.IsSelfEye(x, y, color)) continue;
                    double s = Heuristic(board, x, y, color) + rng.NextDouble() * 40.0;
                    cands.Add(new int[] { x, y, (int)(s * 10) });
                }
            }
            if (cands.Count == 0) return null;
            cands.Sort(delegate(int[] a, int[] b) { return b[2].CompareTo(a[2]); });
            int keep = Level == 1 ? Math.Max(1, cands.Count / 2) : Math.Max(1, cands.Count / 6);
            int pick = rng.Next(keep);
            return new int[] { cands[pick][0], cands[pick][1] };
        }

        // ---------- 启发式评估 ----------
        private double Heuristic(GoBoard board, int x, int y, int color)
        {
            double score = 0;
            GoBoard t = board.Clone();
            string err;
            int captured;
            if (!t.Play(x, y, color, out err, out captured)) return -1000;
            score += captured * 9.0;

            int libs;
            int size = t.CollectGroup(x, y, out libs);
            if (libs == 1) score -= 14.0 + size * 1.5;          // 自己进入打吃
            if (libs == 2 && size > 2) score += 1.5;

            // 邻近棋子
            int own = 0, opp = 0;
            for (int d = 0; d < 4; d++)
            {
                int nx = x, ny = y;
                if (d == 0) nx--; else if (d == 1) nx++; else if (d == 2) ny--; else ny++;
                if (nx < 0 || nx >= GoBoard.N || ny < 0 || ny >= GoBoard.N) continue;
                int v = board.Cells[ny * GoBoard.N + nx];
                if (v == color) own++;
                else if (v == GoBoard.Opp(color)) opp++;
            }
            score += own * 1.6;
            score += (own + opp == 0) ? -1.0 : 0;

            // 边线惩罚（开局）
            int edge = Math.Min(Math.Min(x, GoBoard.N - 1 - x), Math.Min(y, GoBoard.N - 1 - y));
            if (board.MoveNumber < 60)
            {
                if (edge == 0) score -= 5.0;
                else if (edge == 1) score -= 2.0;
                else if (edge == 2) score += 1.5;
                else if (edge == 3) score += 1.8;
            }
            else
            {
                if (edge == 0) score -= 1.0;
            }

            // 远离已有棋子（前40手）
            if (board.MoveNumber < 40 && own + opp == 0)
            {
                int best = 99;
                for (int i = 0; i < board.Cells.Length; i++)
                {
                    if (board.Cells[i] == 0) continue;
                    int dx = (i % GoBoard.N) - x;
                    int dy = (i / GoBoard.N) - y;
                    int d2 = dx * dx + dy * dy;
                    if (d2 < best * best) best = (int)Math.Sqrt(d2);
                }
                if (best > 6) score -= 3.5;
            }

            // 开局星位偏好
            if (board.MoveNumber < 8 && IsStar(x, y)) score += 3.0;
            if (board.MoveNumber < 8 && (x == 9 || y == 9) && edge >= 4) score += 1.0;

            return score;
        }

        private static bool IsStar(int x, int y)
        {
            int[] sp = new int[] { 3, 9, 15 };
            foreach (int a in sp)
                foreach (int b in sp)
                    if ((x == a && y == b) || (x == b && y == a)) return true;
            return x == 9 && y == 9;
        }

        // ---------- MCTS ----------
        private class Node
        {
            public int Move = -1;      // 棋盘索引，-1 表示弃权
            public Node Parent;
            public List<Node> Children = new List<Node>();
            public List<int> Untried = new List<int>();
            public int Visits;
            public double Wins;
            public double Prior;
        }

        private int[] MctsMove(GoBoard board, int color, int timeMs)
        {
            // 候选：启发式排序取前若干
            List<int[]> scored = new List<int[]>();
            for (int y = 0; y < GoBoard.N; y++)
            {
                for (int x = 0; x < GoBoard.N; x++)
                {
                    if (board.Cells[y * GoBoard.N + x] != 0) continue;
                    if (!board.IsLegal(x, y, color)) continue;
                    if (board.IsSelfEye(x, y, color)) continue;
                    double s = Heuristic(board, x, y, color);
                    scored.Add(new int[] { x, y, (int)(s * 100) });
                }
            }
            if (scored.Count == 0) return null;
            scored.Sort(delegate(int[] a, int[] b) { return b[2].CompareTo(a[2]); });

            int emptyCount = 0;
            for (int i = 0; i < board.Cells.Length; i++) if (board.Cells[i] == 0) emptyCount++;

            int limit = 36;
            Node root = new Node();
            for (int i = 0; i < scored.Count && i < limit; i++)
            {
                int idx = scored[i][1] * GoBoard.N + scored[i][0];
                root.Untried.Add(idx);
                root.Prior += Math.Max(0.5, scored[i][2] / 100.0 + 20);
            }
            if (emptyCount < 50) root.Untried.Add(-1);   // 只在接近终局时考虑弃权
            root.Prior += 6;

            if (root.Untried.Count == 0) return null;

            Stopwatch sw = Stopwatch.StartNew();
            int iter = 0;
            GoBoard sim = board.Clone();
            int maxIter = Level >= 9 ? 60000 : 30000;

            while (sw.ElapsedMilliseconds < timeMs && iter < maxIter)
            {
                iter++;
                GoBoard b = board.Clone();
                Node node = root;

                // 选择
                while (node.Untried.Count == 0 && node.Children.Count > 0)
                {
                    node = BestChild(node);
                    Apply(b, node.Move, color);
                }

                // 扩展
                if (node.Untried.Count > 0)
                {
                    int pick = PickUntried(node);
                    int mv = node.Untried[pick];
                    node.Untried.RemoveAt(pick);
                    if (!Apply(b, mv, color)) continue;
                    Node child = new Node();
                    child.Move = mv;
                    child.Parent = node;
                    child.Prior = 1.0;
                    node.Children.Add(child);
                    node = child;
                }

                // 模拟
                int winner = Playout(b, color);
                // 回传
                while (node != null)
                {
                    node.Visits++;
                    node.Wins += winner;
                    node = node.Parent;
                }
            }

            if (root.Children.Count == 0) return null;
            Node best = root.Children[0];
            foreach (Node c in root.Children)
                if (c.Visits > best.Visits) best = c;

            if (best.Move < 0) return null;
            // 接近终局且已大幅领先时，弃权收工
            if (emptyCount < 40)
            {
                int bt, wt, bs, ws;
                double d = board.Score(Komi, out bt, out wt, out bs, out ws);
                if (color == 1 && d > 25) return null;
                if (color == 2 && d < -25) return null;
            }
            return new int[] { best.Move % GoBoard.N, best.Move / GoBoard.N };
        }

        private int PickUntried(Node node)
        {
            if (node.Untried.Count <= 2) return rng.Next(node.Untried.Count);
            int k = rng.Next(Math.Min(3, node.Untried.Count));
            return k;
        }

        private Node BestChild(Node node)
        {
            double c = 1.2;
            Node best = null;
            double bestVal = double.MinValue;
            foreach (Node ch in node.Children)
            {
                double exploit = ch.Visits == 0 ? 0.5 : ch.Wins / ch.Visits;
                double explore = c * Math.Sqrt(Math.Log(node.Visits + 1) / (ch.Visits + 1));
                double val = exploit + explore + ch.Prior * 0.001;
                if (val > bestVal) { bestVal = val; best = ch; }
            }
            return best;
        }

        private bool Apply(GoBoard b, int move, int color)
        {
            if (move < 0) { b.Pass(color); return true; }
            string err;
            int cap;
            return b.Play(move % GoBoard.N, move / GoBoard.N, color, out err, out cap);
        }

        /// <summary>轻量随机模拟，返回 1 表示黑胜（按中国规则数子）。</summary>
        private int Playout(GoBoard b, int rootColor)
        {
            int side = rootColor;
            int moves = 0;
            int passes = 0;
            int limit = Level >= 7 ? 90 : 60;

            while (moves < limit)
            {
                int mv = RandomMove(b, side);
                if (mv < 0)
                {
                    b.Pass(side);
                    passes++;
                    if (passes >= 2) break;
                }
                else
                {
                    string err;
                    int cap;
                    if (!b.Play(mv % GoBoard.N, mv / GoBoard.N, side, out err, out cap))
                    {
                        b.Pass(side);
                        passes++;
                        if (passes >= 2) break;
                    }
                    else passes = 0;
                }
                side = GoBoard.Opp(side);
                moves++;
            }

            int bt, wt, bs, ws;
            double s = b.Score(Komi, out bt, out wt, out bs, out ws);
            bool blackWin = s > 0;
            if (rootColor == 1) return blackWin ? 1 : 0;
            return blackWin ? 0 : 1;
        }

        private int RandomMove(GoBoard b, int side)
        {
            for (int attempt = 0; attempt < 40; attempt++)
            {
                int idx = rng.Next(GoBoard.N * GoBoard.N);
                int x = idx % GoBoard.N;
                int y = idx / GoBoard.N;
                if (b.Cells[idx] != 0) continue;
                if (b.IsSelfEye(x, y, side)) continue;
                if (x == 0 || y == 0 || x == GoBoard.N - 1 || y == GoBoard.N - 1)
                    if (rng.NextDouble() < 0.6) continue;   // 少下边线
                if (!b.IsLegal(x, y, side)) continue;
                return idx;
            }
            return -1;
        }
    }
}
