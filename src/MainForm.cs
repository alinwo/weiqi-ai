using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace GoApp
{

    public class MainForm : Form
    {
        private BoardPanel boardPanel;
        private ComboBox cboLevel;
        private ComboBox cboColor;
        private ComboBox cboSkin;
        private Button btnAbout;
        private CheckBox chkPro;
        private Button btnNew;
        private Button btnPass;
        private Button btnUndo;
        private Button btnScore;
        private Button btnEnd;
        private Label lblStatus;
        private CheckBox chkMusic;
        private CheckBox chkSfx;
        private Button btnDonate;
        private StatusStrip statusStrip;
        private ToolStripStatusLabel lblInfo;
        private Panel panelTop;
        private ComboBox cboLang;      // 界面语言：中文 / English / 日本語 / 한국어

        private GoBoard board = new GoBoard();
        private List<int[]> history = new List<int[]>();
        private int turn = 1;
        private int humanColor = 1;
        private bool thinking;
        private DateTime lastHumanClick = DateTime.MinValue;   // 上次人类落子时间，用于防连点
        private bool gameOver;
        private bool scoring;
        // v2.5 起全功能免费开源，不再有激活码与档位/皮肤限制
        private AiEngine ai;
        private GtpEngine gtp;
        private readonly object gtpLock = new object();
        private int gtpSynced;          // 引擎里已经摆了多少手（增量同步用，省掉每次重摆全盘）
        private volatile bool gtpDirty; // 引擎盘面必须整体重摆（悔棋、AI 异常、pass 之后）
        private bool aiRetried;         // 本回合是否已因为「引擎与盘面不同步」重想过一次
        private NumericUpDown numKomi;  // 贴目设置
        private double komi = 7.5;      // 当前贴目（中国规则默认 7.5）
        private NumericUpDown numHandicap;                  // 让子设置（0 = 不让）
        private int handicap;                               // 当前让子数
        private bool suppressHc;                            // 程序改让子控件时，抑制事件里的自动开局
        private int startHandicap;                          // 命令行 --handicap
        private bool startPro;                              // 命令行 --pro
        private readonly List<int[]> handicapPts = new List<int[]>();   // 让子点（x,y），黑方预置
        private LadderPanel ladder;     // 底部天梯条

        // ---------- 成长档案（星星 / 段位 / 连胜 / 徽章 / 历史） ----------
        private Profile prof;
        private Button btnStats;
        private DateTime gameStart = DateTime.Now;
        private int myCapBase;          // 本局开始时已提子数
        private int oppCapBase;
        private bool settled;           // 本局是否已结算（防重复加星）
        private System.Windows.Forms.Timer careTimer;
        private int careStage;

        public MainForm() : this(0, false)
        {
        }

        /// <summary>startHandicap &gt;= 2 时启动即以该让子数开局（命令行 --handicap N 用）。</summary>
        public MainForm(int startHandicap) : this(startHandicap, false)
        {
        }

        /// <summary>startPro = 启动就勾上职业模式（命令行 --pro 用）。</summary>
        public MainForm(int startHandicap, bool startPro)
        {
            this.startHandicap = startHandicap;
            this.startPro = startPro;
            Text = "围棋人机对战";
            ClientSize = new Size(900, 884);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(884, 804);
            Font = new Font("Microsoft YaHei", 9f);
            prof = Profile.Load();
            ai = new AiEngine(5, Environment.TickCount);

            panelTop = new Panel();
            Panel top = panelTop;
            top.Dock = DockStyle.Top;
            top.Height = 120;
            Controls.Add(top);

            Label l1 = new Label();
            l1.Text = "难度";
            l1.SetBounds(10, 14, 50, 22);
            top.Controls.Add(l1);

            cboLevel = new ComboBox();
            cboLevel.DropDownStyle = ComboBoxStyle.DropDownList;
            cboLevel.SetBounds(62, 10, 130, 26);
            for (int i = 1; i <= 10; i++)
            {
                string tag;
                if (i <= 2) tag = "入门";
                else if (i <= 4) tag = "初级";
                else if (i <= 6) tag = "中级";
                else if (i <= 8) tag = "高级";
                else if (i == 9) tag = "很强";
                else tag = "最强";
                cboLevel.Items.Add(string.Format("{0} 级档 · {1}", i, tag));
            }
            cboLevel.SelectedIndex = 4;
            top.Controls.Add(cboLevel);

            cboColor = new ComboBox();
            cboColor.DropDownStyle = ComboBoxStyle.DropDownList;
            cboColor.SetBounds(196, 10, 120, 26);
            cboColor.Items.Add("我执黑（先行）");
            cboColor.Items.Add("我执白（后行）");
            cboColor.SelectedIndex = 0;
            top.Controls.Add(cboColor);

            chkPro = new CheckBox();
            chkPro.Text = "职业模式";
            chkPro.AutoSize = false;
            chkPro.SetBounds(320, 12, 100, 24);
            chkPro.Checked = true;           // 默认就走职业模式（KataGo）
            top.Controls.Add(chkPro);

            // 贴目：0 ~ 50 目，0.5 目一档（0 = 让子局口径，7.5 = 中国规则常规）
            Label lk = new Label();
            lk.Text = "贴目";
            lk.SetBounds(424, 14, 50, 22);
            top.Controls.Add(lk);

            numKomi = new NumericUpDown();
            numKomi.DecimalPlaces = 1;
            numKomi.Increment = 0.5m;
            numKomi.Minimum = 0m;
            numKomi.Maximum = 50m;
            numKomi.Value = 7.5m;
            numKomi.SetBounds(476, 10, 58, 26);
            numKomi.TextAlign = HorizontalAlignment.Center;
            numKomi.ValueChanged += new EventHandler(OnKomiChanged);
            top.Controls.Add(numKomi);

            // 让子：0 = 不让子（黑先，贴 7.5）；2~18 = 黑方预置让子，白先、贴目默认 0（2~9 星位，10~18 非标准超让子）
            Label lhLab = new Label();
            lhLab.Text = "让子";
            lhLab.SetBounds(538, 14, 72, 22);
            top.Controls.Add(lhLab);

            numHandicap = new NumericUpDown();
            numHandicap.Minimum = 0m;
            numHandicap.Maximum = 18m;
            numHandicap.Increment = 1m;
            numHandicap.Value = 0m;
            numHandicap.SetBounds(612, 10, 52, 26);
            numHandicap.TextAlign = HorizontalAlignment.Center;
            numHandicap.ValueChanged += new EventHandler(OnHandicapChanged);
            top.Controls.Add(numHandicap);

            btnNew = new Button();
            btnNew.Text = "新 局";
            btnNew.SetBounds(670, 9, 92, 28);
            btnNew.Click += new EventHandler(OnNewGame);
            top.Controls.Add(btnNew);

            // 打赏：主界面第一行最右，暖色常驻，不限版本
            btnDonate = new Button();
            btnDonate.Text = "请喝咖啡";
            btnDonate.SetBounds(768, 9, 122, 28);
            btnDonate.FlatStyle = FlatStyle.Flat;
            btnDonate.FlatAppearance.BorderSize = 1;
            btnDonate.FlatAppearance.BorderColor = Color.FromArgb(216, 124, 32);
            btnDonate.BackColor = Color.FromArgb(244, 146, 26);
            btnDonate.ForeColor = Color.White;
            btnDonate.Font = new Font("Microsoft YaHei", 9f, FontStyle.Bold);
            btnDonate.Click += new EventHandler(OnDonate);
            top.Controls.Add(btnDonate);

            btnPass = new Button();
            btnPass.Text = "停一手";
            btnPass.SetBounds(10, 52, 84, 30);
            btnPass.Click += new EventHandler(OnPass);
            top.Controls.Add(btnPass);

            btnUndo = new Button();
            btnUndo.Text = "悔 棋";
            btnUndo.SetBounds(100, 52, 84, 30);
            btnUndo.Click += new EventHandler(OnUndo);
            top.Controls.Add(btnUndo);

            btnScore = new Button();
            btnScore.Text = "数 子";
            btnScore.SetBounds(190, 52, 84, 30);
            btnScore.Click += new EventHandler(OnScore);
            top.Controls.Add(btnScore);

            btnEnd = new Button();
            btnEnd.Text = "终 局";
            btnEnd.SetBounds(280, 52, 84, 30);
            btnEnd.Click += new EventHandler(OnEndGame);
            top.Controls.Add(btnEnd);

            chkMusic = new CheckBox();
            chkMusic.Text = "音乐";
            chkMusic.AutoSize = false;
            chkMusic.SetBounds(372, 55, 84, 24);
            chkMusic.Checked = true;
            chkMusic.CheckedChanged += new EventHandler(delegate
            {
                Audio.SetMusic(chkMusic.Checked);
            });
            top.Controls.Add(chkMusic);

            chkSfx = new CheckBox();
            chkSfx.Text = "音效";
            chkSfx.AutoSize = false;
            chkSfx.SetBounds(462, 55, 84, 24);
            chkSfx.Checked = true;
            chkSfx.CheckedChanged += new EventHandler(delegate
            {
                Audio.SetSfx(chkSfx.Checked);
            });
            top.Controls.Add(chkSfx);

            // 皮肤：三套都可直接切
            Label ls = new Label();
            ls.Text = "皮肤";
            ls.SetBounds(554, 57, 44, 22);
            ls.AutoSize = false;
            top.Controls.Add(ls);

            cboSkin = new ComboBox();
            cboSkin.DropDownStyle = ComboBoxStyle.DropDownList;
            cboSkin.SetBounds(600, 52, 120, 26);
            foreach (BoardPanel.SkinDef sd in BoardPanel.Skins) cboSkin.Items.Add(sd.Name);
            cboSkin.SelectedIndex = 0;
            cboSkin.SelectedIndexChanged += new EventHandler(OnSkinChanged);
            top.Controls.Add(cboSkin);

            btnAbout = new Button();
            btnAbout.Text = "关 于";
            btnAbout.SetBounds(726, 52, 78, 30);
            btnAbout.Click += new EventHandler(OnAbout);
            top.Controls.Add(btnAbout);

            // 战绩与徽章墙
            btnStats = new Button();
            btnStats.Text = "战 绩";
            btnStats.SetBounds(810, 52, 80, 30);
            btnStats.Click += new EventHandler(OnStats);
            top.Controls.Add(btnStats);

            // 状态条独立占一整行，长文字（如「终局：黑胜 48.5 目（精算）」）不再被右侧控件压住
            lblStatus = new LangLabel();
            lblStatus.SetBounds(14, 88, ClientSize.Width - 28 - 124, 26);
            lblStatus.Text = "开始新局";
            lblStatus.AutoSize = false;
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            lblStatus.ForeColor = Color.FromArgb(40, 40, 40);
            top.Controls.Add(lblStatus);

            // 语言：放在状态行最右，切换后整个界面立即变
            cboLang = new ComboBox();
            cboLang.DropDownStyle = ComboBoxStyle.DropDownList;
            cboLang.SetBounds(ClientSize.Width - 124, 88, 110, 26);
            cboLang.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            foreach (string n in Lang.Names) cboLang.Items.Add(n);
            cboLang.SelectedIndex = Lang.Index;
            cboLang.SelectedIndexChanged += new EventHandler(OnLangChanged);
            top.Controls.Add(cboLang);

            boardPanel = new BoardPanel();
            boardPanel.Board = board;
            boardPanel.MouseDown += new MouseEventHandler(OnBoardClick);
            boardPanel.MouseMove += new MouseEventHandler(OnBoardHover);
            boardPanel.MouseLeave += new EventHandler(OnBoardLeave);
            boardPanel.SetBounds(0, 120, ClientSize.Width, ClientSize.Height - 120 - 26 - 54);
            Controls.Add(boardPanel);

            ladder = new LadderPanel();

            statusStrip = new StatusStrip();
            statusStrip.BackColor = Color.FromArgb(246, 247, 250);
            statusStrip.ForeColor = Color.FromArgb(70, 78, 92);
            statusStrip.SizingGrip = false;
            lblInfo = new ToolStripStatusLabel();
            lblInfo.Text = Lang.F("中国规则 · 贴目 {0:0.0} · 点击棋盘落子", komi);
            statusStrip.Items.Add(lblInfo);
            Controls.Add(statusStrip);

            // 状态条贴最底，天梯条叠在它上面（都手动定位，避免 Dock 抢位）
            Controls.Add(ladder);
            ladder.SetBounds(0, ClientSize.Height - statusStrip.Height - ladder.Height,
                ClientSize.Width, ladder.Height);
            ladder.SetData(prof.Lp, prof.PeakLp);

            Resize += new EventHandler(delegate
            {
                if (boardPanel != null && panelTop != null && statusStrip != null)
                {
                    int lh = ladder == null ? 0 : ladder.Height;
                    if (ladder != null)
                        ladder.SetBounds(0, ClientSize.Height - statusStrip.Height - lh, ClientSize.Width, lh);
                    int h = ClientSize.Height - panelTop.Height - statusStrip.Height - lh;
                    if (h < 100) h = 100;
                    boardPanel.SetBounds(0, panelTop.Height, ClientSize.Width, h);

                    // 控件坐标固定（窗口最小宽 884，全部放得下），只有状态条和棋盘跟着窗口走
                    if (lblStatus != null) lblStatus.SetBounds(14, 88, panelTop.Width - 28 - 124, 26);
                    if (cboLang != null) cboLang.SetBounds(panelTop.Width - 124, 88, 110, 26);
                }
            });

            top.BringToFront();

            // 顶栏自绘：浅色渐变 + 一条细分割线，替掉系统默认灰底
            top.Paint += new PaintEventHandler(OnTopPaint);
            // 按钮统一成现代扁平样式（打赏按钮保持自己的暖色）
            foreach (Button b in new Button[] { btnNew, btnPass, btnUndo, btnScore, btnEnd, btnAbout, btnStats })
            {
                if (b != null) StyleBtn(b);
            }

            cboLevel.SelectedIndexChanged += new EventHandler(OnLevelChanged);
            cboColor.SelectedIndexChanged += new EventHandler(OnColorChanged);
            chkPro.CheckedChanged += new EventHandler(OnProChanged);
            FormClosing += new FormClosingEventHandler(OnClosing);

            Shown += new EventHandler(delegate
            {
                Audio.Init();
                Audio.StartMusic();
                object[] saved = Profile.LoadCurrent();
                if (chkPro.Checked && lblStatus != null)
                {
                    lblStatus.Text = "正在启动 KataGo 引擎（首次约 3 秒）…";
                    lblStatus.Refresh();
                    Application.DoEvents();
                }
                if (startPro && !chkPro.Checked) chkPro.Checked = true;   // 命令行 --pro：先把引擎叫起来
                if (Program.StartSkin >= 0 && cboSkin != null)
                    cboSkin.SelectedIndex = Math.Min(Program.StartSkin, BoardPanel.Skins.Length - 1);
                if (startHandicap >= 2)
                {
                    suppressHc = true;                       // 只改显示值，开局统一交给下面的 NewGame
                    numHandicap.Value = Math.Min(18, startHandicap);
                    numKomi.Value = 0m;
                    suppressHc = false;
                }
                NewGame();
                if (chkPro.Checked && gtp != null && gtp.IsRunning)
                    lblStatus.Text = "职业模式已就绪（KataGo，快速应手）";
                UpdateTitle();
                WelcomeBack();
                StartCareTimer();
                if (!Program.AutoDonate) TryResume(saved);
                if (Program.AutoDonate)
                    BeginInvoke(new Action(delegate { DonateForm.Open(this); }));
                if (Program.AutoAbout)
                    BeginInvoke(new Action(delegate { using (AboutForm f = new AboutForm()) f.ShowDialog(this); }));
                if (Program.AutoStats)
                    BeginInvoke(new Action(delegate { using (BadgeForm f = new BadgeForm(Profile.Load())) f.ShowDialog(this); }));
                Relang();      // 首次显示前按当前语言统一刷一遍（系统语言决定，可在右上角改）
            });
        }

        // ================= 多语言 =================

        /// <summary>状态行：写中文原文，按当前语言显示。</summary>
        private void Say(string zh)
        {
            if (lblStatus != null) lblStatus.Text = zh;
        }

        /// <summary>状态行：带格式参数（{0}…）的句子。</summary>
        private void SayF(string zhFormat, params object[] args)
        {
            if (lblStatus == null) return;
            ((LangLabel)lblStatus).SetRaw(Lang.F(zhFormat, args));
        }

        /// <summary>重填三个下拉框的项（切换语言后要保持原来选中的那一项）。</summary>
        private void FillCombos()
        {
            if (cboLevel != null)
            {
                int lv = cboLevel.SelectedIndex < 0 ? 4 : cboLevel.SelectedIndex;
                cboLevel.BeginUpdate();
                cboLevel.Items.Clear();
                string[] tags = new string[] { "入门", "入门", "初级", "初级", "中级", "中级", "高级", "高级", "很强", "最强" };
                for (int i = 1; i <= 10; i++) cboLevel.Items.Add(Lang.F("{0} 级档 · {1}", i, Lang.T(tags[i - 1])));
                cboLevel.EndUpdate();
                cboLevel.SelectedIndex = lv;
            }
            if (cboColor != null)
            {
                int cc = cboColor.SelectedIndex < 0 ? 0 : cboColor.SelectedIndex;
                cboColor.Items.Clear();
                cboColor.Items.Add(Lang.T("我执黑（先行）"));
                cboColor.Items.Add(Lang.T("我执白（后行）"));
                cboColor.SelectedIndex = cc;
            }
            if (cboSkin != null)
            {
                int sk = cboSkin.SelectedIndex < 0 ? 0 : cboSkin.SelectedIndex;
                cboSkin.Items.Clear();
                foreach (BoardPanel.SkinDef sd in BoardPanel.Skins) cboSkin.Items.Add(sd.Name);
                cboSkin.SelectedIndex = sk;
            }
        }

        /// <summary>把整个界面刷成当前语言（不重开程序、不清棋盘）。</summary>
        private void Relang()
        {
            if (cboColor != null) cboColor.SelectedIndexChanged -= new EventHandler(OnColorChanged);
            if (cboLevel != null) cboLevel.SelectedIndexChanged -= new EventHandler(OnLevelChanged);
            if (cboSkin != null) cboSkin.SelectedIndexChanged -= new EventHandler(OnSkinChanged);
            try
            {
                Lang.Apply(this);
                FillCombos();
                if (lblStatus != null) ((LangLabel)lblStatus).Retranslate();
                if (ladder != null) ladder.Invalidate();
                if (boardPanel != null) boardPanel.Invalidate();
                if (cboLang != null && cboLang.SelectedIndex != Lang.Index) cboLang.SelectedIndex = Lang.Index;
                if (lblInfo != null && board != null) UpdateInfo();
                UpdateTitle();
            }
            finally
            {
                if (cboColor != null) cboColor.SelectedIndexChanged += new EventHandler(OnColorChanged);
                if (cboLevel != null) cboLevel.SelectedIndexChanged += new EventHandler(OnLevelChanged);
                if (cboSkin != null) cboSkin.SelectedIndexChanged += new EventHandler(OnSkinChanged);
            }
        }

        private void OnLangChanged(object sender, EventArgs e)
        {
            int i = cboLang.SelectedIndex;
            if (i < 0 || i == Lang.Index) return;
            Lang.Index = i;
            Lang.Save();
            Audio.Play("click");
            Relang();
        }

        private bool inProSwitch;

        private void OnProChanged(object sender, EventArgs e)
        {
            if (inProSwitch) return;
            if (thinking) return;
            inProSwitch = true;
            try
            {
                if (chkPro.Checked)
                {
                    if (!EnsureGtp()) { chkPro.Checked = false; return; }
                    SyncGtp();
                    lblStatus.Text = "职业模式已连接（KataGo）";
                }
                else
                {
                    if (gtp != null) { gtp.Dispose(); gtp = null; }
                    lblStatus.Text = "已切回内置引擎";
                }
            }
            finally { inProSwitch = false; }
        }

        private bool inLevelFix;

        private void OnLevelChanged(object sender, EventArgs e)
        {
            if (inLevelFix) return;   // 程序自己回退时不要再走一遍逻辑
            ai.Level = cboLevel.SelectedIndex + 1;
        }

        /// <summary>换皮肤：三套都可直接切。</summary>
        private void OnSkinChanged(object sender, EventArgs e)
        {
            int idx = cboSkin.SelectedIndex;
            if (idx < 0) return;
            boardPanel.Skin = idx;
            SayF("当前皮肤：{0}", BoardPanel.Skins[idx].Name);
        }

        private void OnAbout(object sender, EventArgs e)
        {
            Audio.Play("click");
            using (AboutForm f = new AboutForm())
            {
                f.ShowDialog(this);
            }
        }

        private void OnDonate(object sender, EventArgs e)
        {
            Audio.Play("click");
            DonateForm.Open(this);
        }

        private void OnColorChanged(object sender, EventArgs e)
        {
            NewGame();
        }

        /// <summary>改贴目：立即同步给引擎，数子/终局按新值算。</summary>
        private void OnKomiChanged(object sender, EventArgs e)
        {
            komi = (double)numKomi.Value;
            SetGtpKomi();
            UpdateInfo();
            SayF("贴目已设为 {0:0.0} 目（数子与终局都按此计算）", komi);
        }

        /// <summary>把当前贴目写给 KataGo（数值用 invariant 格式，避免小数点变逗号）。</summary>
        private void SetGtpKomi()
        {
            if (gtp != null && gtp.IsRunning)
                gtp.Command("komi " + komi.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), 5000);
        }

        /// <summary>标准让子点（19 路星位，x=列 y=行）。n=2~9；其它返回空。</summary>
        public static int[][] HandicapPointsFor(int n)
        {
            return Handicap.PointsFor(n);
        }

        /// <summary>按 handicapPts 把让子黑子直接写进棋盘（不走 Play，不计手数、不触发提子）。</summary>
        private void PlaceHandicapOn(GoBoard b)
        {
            if (b == null) return;
            for (int i = 0; i < handicapPts.Count; i++)
                b.Cells[handicapPts[i][1] * GoBoard.N + handicapPts[i][0]] = 1;
        }

        /// <summary>把让子同步给 KataGo（它当作黑方预置子）。</summary>
        private void PlaceGtpHandicap()
        {
            if (gtp == null || !gtp.IsRunning) return;
            for (int i = 0; i < handicapPts.Count; i++)
                gtp.Command("play B " + GtpEngine.ToGtp(handicapPts[i][0], handicapPts[i][1]), 5000);
        }

        /// <summary>改让子：不在对局中就直接开新局，否则提示点「新 局」生效。</summary>
        private void OnHandicapChanged(object sender, EventArgs e)
        {
            if (suppressHc) return;
            int n = (int)numHandicap.Value;
            if (n == 1) { numHandicap.Value = 0; return; }   // 让 1 子等于黑先，不摆子
            // 让子局按中国规则不贴目；回到不让子则恢复 7.5
            numKomi.Value = n >= 2 ? 0m : 7.5m;
            if (thinking) return;
            if (board == null || board.MoveNumber == 0)
            {
                NewGame();
                return;
            }
            if (n >= 2) SayF("已选让 {0} 子：点「新 局」开局（黑方预置 {0} 子，白先，贴 0 目）", n);
            else Say("已改为不让子：点「新 局」开局（黑先，贴 7.5 目）");
        }

        private void OnNewGame(object sender, EventArgs e)
        {
            Audio.Play("start");
            NewGame();
        }

        private void NewGame()
        {
            if (thinking) return;
            ai.Level = cboLevel.SelectedIndex + 1;
            humanColor = cboColor.SelectedIndex == 0 ? 1 : 2;
            // 让子：2~9 子在星位预置黑子，白先；0 为常规黑先
            handicap = numHandicap == null ? 0 : (int)numHandicap.Value;
            if (handicap == 1) handicap = 0;
            handicapPts.Clear();
            if (handicap >= 2)
            {
                int[][] hp = HandicapPointsFor(handicap);
                for (int i = 0; i < hp.Length; i++) handicapPts.Add(new int[] { hp[i][0], hp[i][1] });
            }
            board = new GoBoard();
            PlaceHandicapOn(board);
            boardPanel.Board = board;
            history.Clear();
            turn = handicapPts.Count >= 2 ? 2 : 1;
            gameOver = false;
            lastHumanClick = DateTime.MinValue;   // 新局允许马上落子
            btnEnd.Enabled = true;
            Say((handicap >= 2 ? Lang.F("让 {0} 子开局（黑预置，白先，贴 0）· ", handicap) : "")
                + Lang.T("新局开始"));            boardPanel.HideResult();
            boardPanel.ClearFx();
            HideMarks();
            settled = false;
            gameStart = DateTime.Now;
            myCapBase = 0;
            oppCapBase = 0;
            Profile.ClearCurrent();
            boardPanel.Invalidate();
            UpdateInfo();

            if (chkPro.Checked)
            {
                if (!EnsureGtp(true))
                {
                    chkPro.Checked = false;
                    lblStatus.Text = "未找到 KataGo（检查 katago.txt），已改用内置引擎";
                }
            }
            if (chkPro.Checked && gtp != null && gtp.IsRunning)
            {
                gtp.Command("clear_board", 10000);
                SetGtpKomi();
                PlaceGtpHandicap();
                gtpSynced = 0;
            }
            gtpDirty = false;
            aiRetried = false;

            if (turn != humanColor) StartAi();
        }

        /// <summary>仅供 --demo 参数做界面/动画自检。</summary>
        public void DemoResult()
        {
            int[][] seq = new int[][] {
                new int[]{3,15,1}, new int[]{15,3,2}, new int[]{3,3,1}, new int[]{15,15,2},
                new int[]{5,17,1}, new int[]{13,2,2}, new int[]{9,9,1}, new int[]{2,13,2},
                new int[]{16,9,1}, new int[]{9,16,2} };
            foreach (int[] m in seq)
            {
                string err; int cap;
                board.Play(m[0], m[1], m[2], out err, out cap);
            }
            boardPanel.Invalidate();
            boardPanel.ShowResult("黑胜 3.5 目", true);
        }

        private bool EnsureGtp()
        {
            return EnsureGtp(false);
        }

        private bool EnsureGtp(bool silent)
        {
            lock (gtpLock)
            {
                if (gtp != null && gtp.IsRunning) return true;
                string cfg = Path.Combine(Application.StartupPath, "katago.txt");
                if (!File.Exists(cfg))
                {
                    if (!silent) MsgForm.Ask(this, "sorry", "职业模式未配置",
                        "未找到 katago.txt。\n\n请在程序目录新建 katago.txt，三行分别为：\n第1行  katago.exe 的完整路径\n第2行  模型文件（.bin.gz）完整路径\n第3行  gtp 配置文件完整路径\n\nKataGo 可从 github.com/lightvector/KataGo 下载。",
                        false);
                    return false;
                }
                string[] arr = File.ReadAllLines(cfg);
                if (arr.Length < 3) { if (!silent) MsgForm.Ask(this, "sorry", "职业模式未配置", "katago.txt 内容不完整，需要三行。", false); return false; }
                string exe = Resolve(arr[0].Trim());
                string model = Resolve(arr[1].Trim());
                string conf = Resolve(arr[2].Trim());

                if (!File.Exists(exe))
                {
                    if (!silent) MsgForm.Ask(this, "sorry", "职业模式未配置", Lang.T("找不到 KataGo 主程序：\n") + exe + Lang.T("\n\n请检查 katago.txt 第 1 行。"), false);
                    return false;
                }
                if (!File.Exists(model))
                {
                    if (!silent) MsgForm.Ask(this, "sorry", "职业模式未配置", Lang.T("找不到模型文件：\n") + model + Lang.T("\n\n请检查 katago.txt 第 2 行。"), false);
                    return false;
                }
                if (!File.Exists(conf))
                {
                    if (!silent) MsgForm.Ask(this, "sorry", "职业模式未配置", Lang.T("找不到配置文件：\n") + conf + Lang.T("\n\n请检查 katago.txt 第 3 行。"), false);
                    return false;
                }

                string args = string.Format("gtp -model \"{0}\" -config \"{1}\"", model, conf);
                string msg;
                gtp = new GtpEngine();
                if (!gtp.Start(exe, args, out msg))
                {
                    if (!silent) MsgForm.Ask(this, "sorry", "职业模式启动失败", msg, false);
                    gtp.Dispose();
                    gtp = null;
                    return false;
                }
                gtp.Command("boardsize 19", 10000);
                SetGtpKomi();
                // 多开搜索线程，让每手算得更快（不超过 CPU 物理核数的一半，留出界面线程）
                int threads = Environment.ProcessorCount / 2;
                if (threads < 2) threads = 2;
                if (threads > 8) threads = 8;
                gtp.SetThreads(threads);
                gtpSynced = 0;
                return true;
            }
        }

        /// <summary>
        /// 允许 katago.txt 里写相对路径（相对程序所在目录），
        /// 这样整个文件夹拷到别的电脑也能直接用。
        /// </summary>
        private static string Resolve(string p)
        {
            if (p.Length == 0) return p;
            if (Path.IsPathRooted(p)) return p;
            return Path.GetFullPath(Path.Combine(Application.StartupPath, p));
        }

        /// <summary>顶栏背景：上浅下略深的光照渐变 + 底边分割线。</summary>
        private void OnTopPaint(object sender, PaintEventArgs e)
        {
            Rectangle r = panelTop.ClientRectangle;
            if (r.Width <= 0 || r.Height <= 0) return;
            using (LinearGradientBrush b = new LinearGradientBrush(r,
                Color.FromArgb(253, 253, 254), Color.FromArgb(237, 240, 246), 90f))
            {
                e.Graphics.FillRectangle(b, r);
            }
            using (Pen p = new Pen(Color.FromArgb(212, 217, 226)))
            {
                e.Graphics.DrawLine(p, 0, r.Height - 1, r.Width, r.Height - 1);
            }
        }

        /// <summary>统一的扁平按钮：浅底细边，鼠标经过变蓝灰。</summary>
        private void StyleBtn(Button b)
        {
            Color bg = Color.FromArgb(250, 251, 253);
            Color bd = Color.FromArgb(206, 212, 222);
            Color bgHot = Color.FromArgb(231, 238, 249);
            Color bdHot = Color.FromArgb(148, 176, 216);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = bd;
            b.BackColor = bg;
            b.ForeColor = Color.FromArgb(38, 44, 56);
            b.UseVisualStyleBackColor = false;
            b.Cursor = Cursors.Hand;
            b.MouseEnter += new EventHandler(delegate
            {
                b.BackColor = bgHot;
                b.FlatAppearance.BorderColor = bdHot;
            });
            b.MouseLeave += new EventHandler(delegate
            {
                b.BackColor = bg;
                b.FlatAppearance.BorderColor = bd;
            });
        }

        /// <summary>悬停：空交叉点显示半透明预落子，让落点一目了然。</summary>
        private void OnBoardHover(object sender, MouseEventArgs e)
        {
            bool can = !thinking && !gameOver && turn == humanColor;
            int[] p = can ? boardPanel.HitTest(e.X, e.Y) : null;
            int nx = p == null ? -1 : p[0];
            int ny = p == null ? -1 : p[1];
            if (nx == boardPanel.HoverX && ny == boardPanel.HoverY && boardPanel.NextColor == (can ? humanColor : 0)) return;
            boardPanel.HoverX = nx;
            boardPanel.HoverY = ny;
            boardPanel.NextColor = can ? humanColor : 0;
            boardPanel.Invalidate();
        }

        private void OnBoardLeave(object sender, EventArgs e)
        {
            if (boardPanel.HoverX < 0 && boardPanel.HoverY < 0) return;
            boardPanel.HoverX = -1;
            boardPanel.HoverY = -1;
            boardPanel.Invalidate();
        }

        private void OnBoardClick(object sender, MouseEventArgs e)
        {
            if (thinking || gameOver) return;
            if (turn != humanColor) return;
            // 一次只下一颗子：手抖、触摸板连发、双击都只算一手
            if ((DateTime.Now - lastHumanClick).TotalMilliseconds < 400) return;
            int[] p = boardPanel.HitTest(e.X, e.Y);
            if (p == null) return;

            string err;
            int cap;
            boardPanel.BeginMove();
            if (!board.Play(p[0], p[1], humanColor, out err, out cap))
            {
                lblStatus.Text = err;
                return;
            }
            lastHumanClick = DateTime.Now;
            history.Add(new int[] { p[0], p[1], humanColor });
            turn = GoBoard.Opp(humanColor);
            HideMarks();
            Audio.Play(cap >= 3 ? ("combo" + Math.Min(cap, 4)) : (cap > 0 ? "capture" : "stone"));
            boardPanel.OnStonePlaced(p[0], p[1], humanColor, cap);
            boardPanel.Invalidate();
            UpdateInfo();
            if (CheckEnd()) return;
            StartAi();
        }

        private void OnPass(object sender, EventArgs e)
        {
            if (thinking || gameOver) return;
            if (turn != humanColor) return;
            if ((DateTime.Now - lastHumanClick).TotalMilliseconds < 400) return;
            lastHumanClick = DateTime.Now;
            board.Pass(humanColor);
            history.Add(new int[] { -1, -1, humanColor });
            turn = GoBoard.Opp(humanColor);
            HideMarks();
            Audio.Play("click");
            boardPanel.Invalidate();
            UpdateInfo();
            if (CheckEnd()) return;
            StartAi();
        }

        private bool CheckEnd()
        {
            if (board.ConsecutivePasses >= 2)
            {
                gameOver = true;
                ShowScore(true);
                return true;
            }
            return false;
        }

        private void OnScore(object sender, EventArgs e)
        {
            ShowScore(gameOver);
        }

        /// <summary>菜单「终局」：结束对局、精算胜负并触发动效。</summary>
        private void OnEndGame(object sender, EventArgs e)
        {
            if (gameOver)
            {
                ShowScore(true);   // 已终局：重放一次动效
                return;
            }
            if (thinking || scoring) { lblStatus.Text = "等电脑这一手算完再终局"; return; }
            gameOver = true;
            btnEnd.Enabled = false;
            ShowScore(true);
        }

        private void ShowScore(bool endGame)
        {
            if (scoring) return;
            // 有 KataGo（职业模式，或包内带引擎）就让引擎精算，它自己会判死子清盘
            if (gtp != null)
            {
                StartKataScore(endGame);
                return;
            }
            if (EnsureGtp(true))
            {
                StartKataScore(endGame);
                return;
            }
            ShowLocalScore(endGame);
        }

        private void StartKataScore(bool endGame)
        {
            scoring = true;
            lblStatus.Text = "KataGo 精算中…";
            Thread t = new Thread(new ThreadStart(delegate
            {
                string r = null;
                double[] own = null;
                try
                {
                    SyncGtp();
                    r = gtp.FinalScore(180000);
                    own = gtp.AnalysisOwnership(turn, 2000);
                }
                catch { r = null; }
                try
                {
                    this.BeginInvoke(new Action(delegate
                    {
                        scoring = false;
                        if (r == null)
                        {
                            lblStatus.Text = "引擎精算失败，改用本地估算";
                            ShowLocalScore(endGame);
                        }
                        else ApplyKataScore(r, own, endGame);
                    }));
                }
                catch { }
            }));
            t.IsBackground = true;
            t.Start();
        }

        /// <summary>把引擎的每点归属（正=黑）换算成「地盘 + 死子」标记。</summary>
        private static void BuildMaps(GoBoard b, double[] own, out int[] ownerMap, out bool[] deadMap)
        {
            ownerMap = new int[GoBoard.N * GoBoard.N];
            deadMap = new bool[GoBoard.N * GoBoard.N];
            if (own == null) return;
            for (int i = 0; i < ownerMap.Length; i++)
            {
                double o = own[i];
                int v = b.Cells[i];
                if (v == 0)
                {
                    if (o >= 0.35) ownerMap[i] = 1;
                    else if (o <= -0.35) ownerMap[i] = 2;
                }
                else if (v == 1 && o <= -0.5) deadMap[i] = true;
                else if (v == 2 && o >= 0.5) deadMap[i] = true;
            }
        }

        private void ApplyKataScore(string r, double[] own, bool endGame)
        {
            double d;
            if (!ParseGtpScore(r, out d))
            {
                ShowLocalScore(endGame);
                return;
            }
            string result;
            if (Math.Abs(d) < 0.01) result = Lang.T("和棋");
            else if (d > 0) result = Lang.F("黑胜 {0:0.0} 目", d);
            else result = Lang.F("白胜 {0:0.0} 目", -d);

            int[] om; bool[] dm;
            BuildMaps(board, own, out om, out dm);
            ShowMarks(om, dm, true);

            SayF("{0}：{1}（精算）", (endGame || gameOver) ? Lang.T("终局") : Lang.T("形势"), result);
            bool iWin = (humanColor == 1 && d > 0) || (humanColor == 2 && d < 0);

            if (endGame || gameOver)
            {
                boardPanel.ShowResult(result, iWin);
                boardPanel.Celebrate(iWin);
                SettleGame(d, iWin);
            }
            else
            {
                Audio.Play("click");
                MsgForm.Ask(this, "think", "形势判断",
                    Lang.F("KataGo 精算结果：{0}\n（引擎自行判定死子与地，结果与终局一致；贴目 {1}）\n\n棋盘上：黑方块 = 黑地，白方块 = 白地，红叉 = 死子。",
                        result, komi),
                    false);
            }
        }

        private void ShowMarks(int[] ownerMap, bool[] deadMap, bool byEngine)
        {
            boardPanel.SetMarks(ownerMap, deadMap);
            if (lblInfo != null)
                lblInfo.Text = byEngine
                    ? Lang.T("■ 黑地　□ 白地　× 死子　（地盘按 KataGo 归属标记，下次落子清除）")
                    : Lang.T("■ 黑地　□ 白地　× 死子　（本地估算，下次落子清除）");
        }

        private void HideMarks()
        {
            boardPanel.ClearMarks();
            UpdateInfo();
        }

        /// <summary>把 "B+12.5" / "W+3.5" / "0" 解析成黑减白的目数差。</summary>
        private static bool ParseGtpScore(string r, out double d)
        {
            d = 0;
            if (r == null) return false;
            r = r.Trim();
            if (r.Length == 0) return false;
            if (r == "0" || r.StartsWith("0+") || r.StartsWith("0.0")) return true;
            if ((r[0] != 'B' && r[0] != 'W') || r.Length < 3) return false;
            string num = r.Substring(2).Trim();
            double v;
            if (!double.TryParse(num, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out v)) return false;
            d = (r[0] == 'B') ? v : -v;
            return true;
        }

        /// <summary>没有引擎时的本地估算：未封盘空地按贴身多少估归属。</summary>
        private void ShowLocalScore(bool endGame)
        {
            int bt, wt, bs, ws;
            double d = board.Score(komi, out bt, out wt, out bs, out ws, true);
            string result;
            if (Math.Abs(d) < 0.01) result = Lang.T("和棋");
            else if (d > 0) result = Lang.F("黑胜 {0:0.0} 目", d);
            else result = Lang.F("白胜 {0:0.0} 目", -d);

            string deadInfo = (board.DeadBlack + board.DeadWhite) > 0
                ? Lang.F("（已判死黑 {0} 子、白 {1} 子）", board.DeadBlack, board.DeadWhite)
                : Lang.T("（未发现死子）");

            ShowMarks(board.OwnerMap, board.DeadMap, false);

            SayF("本地估算：黑 {0}+{1} / 白 {2}+{3}+贴目 → {4}", bs, bt, ws, wt, result);

            if (endGame || gameOver)
            {
                bool iWin = (humanColor == 1 && d > 0) || (humanColor == 2 && d < 0);
                boardPanel.ShowResult(result, iWin);
                boardPanel.Celebrate(iWin);
                SettleGame(d, iWin);
            }
            else
            {
                Audio.Play("click");
                MsgForm.Ask(this, "think", "形势判断",
                    Lang.F("黑：{0} 子 + {1} 目 = {2}\n白：{3} 子 + {4} 目 + 贴目 {5} = {6}\n\n{7}\n{8}\n\n（未连上 KataGo，这是本地估算：未封盘的空地按双方贴身子数估归属，仅供参考）\n棋盘上：黑方块 = 黑地，白方块 = 白地，红叉 = 死子。",
                        bs, bt, bs + bt, ws, wt, komi, ws + wt + komi, result, deadInfo),
                    false);
            }
        }

        private void OnUndo(object sender, EventArgs e)
        {
            if (thinking) return;
            if (history.Count == 0) return;
            // 让子局白先、玩家执黑时，AI 的开局那一手撤掉也轮不到人，别让棋局卡住
            if (handicapPts.Count >= 2 && humanColor == 1 && history.Count <= 1)
            {
                lblStatus.Text = "这局是白先（你被让子），开局的这一手没有可悔的棋";
                return;
            }
            // 回退到轮到人下为止
            while (history.Count > 0)
            {
                history.RemoveAt(history.Count - 1);
                Rebuild();
                if (turn == humanColor) break;
            }
            gameOver = false;
            btnEnd.Enabled = true;
            boardPanel.HideResult();
            HideMarks();
            boardPanel.Invalidate();
            UpdateInfo();
            gtpDirty = true;          // 悔棋后引擎盘面一定落后，下一手整盘重摆
            lblStatus.Text = "已悔棋";
            Audio.Play("undo");
        }

        private void Rebuild()
        {
            board = new GoBoard();
            PlaceHandicapOn(board);                       // 让子子要一起重建，否则悔棋会把让子弄丢
            turn = handicapPts.Count >= 2 ? 2 : 1;
            foreach (int[] h in history)
            {
                if (h[0] < 0) board.Pass(h[2]);
                else
                {
                    string err; int cap;
                    board.Play(h[0], h[1], h[2], out err, out cap);
                }
                turn = GoBoard.Opp(h[2]);
            }
            boardPanel.Board = board;
        }

        private void StartAi()
        {
            if (gameOver) return;
            thinking = true;
            lblStatus.Text = "AI 思考中…";
            int aiColor = GoBoard.Opp(humanColor);
            GoBoard snapshot = board.Clone();
            bool pro = chkPro.Checked;
            int level = ai.Level;

            Thread t = new Thread(new ThreadStart(delegate
            {
                int[] mv = null;
                string info = null;
                DateTime st = DateTime.Now;
                try
                {
                    if (pro && gtp != null && gtp.IsRunning)
                    {
                        SyncGtp();
                        int visits = ProVisits(level);
                        gtp.SetMaxVisits(visits);
                        int budget = visits / 80 * 1000 + 20000;
                        string r = gtp.GenMove(aiColor, budget);
                        int gx, gy;
                        if (r != null && GtpEngine.FromGtp(r, out gx, out gy)) mv = new int[] { gx, gy };
                    }
                    else
                    {
                        AiEngine engine = new AiEngine(level, Environment.TickCount + snapshot.MoveNumber);
                        engine.Komi = komi;
                        mv = engine.Think(snapshot, aiColor);
                    }
                }
                catch (Exception ex) { info = "AI 出错：" + ex.Message; }
                double ms = (DateTime.Now - st).TotalMilliseconds;

                try
                {
                    this.BeginInvoke(new Action(delegate
                    {
                        ApplyAiMove(mv, ms, info);
                    }));
                }
                catch { }
            }));
            t.IsBackground = true;
            t.Start();
        }

        // 每档搜索量（visits）。实测约 120 visits/秒：默认 5 档 ≈ 0.6~0.8 秒应手，
        // 最高档 700 visits ≈ 4~6 秒，棋力仍远超职业棋手；低档也比内置引擎强得多。
        private static int[] ProVisitTable = new int[] { 18, 30, 45, 60, 80, 110, 160, 240, 400, 700 };

        private static int ProVisits(int level)
        {
            int i = level - 1;
            if (i < 0) i = 0;
            if (i > 9) i = 9;
            return ProVisitTable[i];
        }

        private void SyncGtp()
        {
            // gtpDirty：悔棋 / AI 异常 / 引擎 pass 之后，引擎盘面已不可信，必须整盘重摆
            if (gtpDirty || gtpSynced > history.Count)
            {
                gtp.Command("clear_board", 15000);
                SetGtpKomi();
                PlaceGtpHandicap();
                gtpSynced = 0;
                gtpDirty = false;
            }
            // 只补摆引擎里还没有的那几手，避免每步都重摆全盘
            for (int i = gtpSynced; i < history.Count; i++)
            {
                int[] h = history[i];
                if (h[0] < 0) gtp.Command("play " + (h[2] == 1 ? "B" : "W") + " pass", 5000);
                else gtp.Command("play " + (h[2] == 1 ? "B" : "W") + " " + GtpEngine.ToGtp(h[0], h[1]), 5000);
            }
            gtpSynced = history.Count;
        }

        private void ApplyAiMove(int[] mv, double ms, string info)
        {
            thinking = false;
            int aiColor = GoBoard.Opp(humanColor);
            // 该白方走的时候才允许 AI 落子，防止同一手被回放两次
            if (turn != aiColor) { boardPanel.Invalidate(); return; }
            if (info != null)
            {
                gtpDirty = true;              // 引擎状态不明，下次整盘重摆
                lblStatus.Text = info;
                return;
            }
            if (mv == null)
            {
                board.Pass(aiColor);
                history.Add(new int[] { -1, -1, aiColor });
                gtpDirty = true;              // 无法确认引擎是否也 pass 了，重摆最稳
                aiRetried = false;
                SayF("AI 停一手（{0:0.0}s）", ms / 1000.0);
                Audio.Play("click");
            }
            else
            {
                string err; int cap;
                boardPanel.BeginMove();
                if (!board.Play(mv[0], mv[1], aiColor, out err, out cap))
                {
                    // 引擎给的点在界面盘面上不合法 = 两边盘面不同步。
                    // 先整盘重摆、让它重新想一手；实在还错才停一手兜底。
                    gtpDirty = true;
                    if (!aiRetried)
                    {
                        aiRetried = true;
                        lblStatus.Text = "AI 与盘面不同步，正重摆盘面重新想一手…";
                        boardPanel.Invalidate();
                        StartAi();
                        return;
                    }
                    board.Pass(aiColor);
                    history.Add(new int[] { -1, -1, aiColor });
                    lblStatus.Text = "AI 落子异常，已停一手";
                }
                else
                {
                    history.Add(new int[] { mv[0], mv[1], aiColor });
                    lock (gtpLock) gtpSynced = history.Count;   // genmove 已经把这手落在引擎里了
                    aiRetried = false;
                    SayF("AI 落子 {0}{1}（{2:0.0}s）", "ABCDEFGHJKLMNOPQRST"[mv[0]], 19 - mv[1], ms / 1000.0);
                    Audio.Play(cap >= 3 ? ("combo" + Math.Min(cap, 4)) : (cap > 0 ? "capture" : "stone"));
                    boardPanel.OnStonePlaced(mv[0], mv[1], aiColor, cap);
                }
            }
            turn = humanColor;
            boardPanel.Board = board;
            boardPanel.Invalidate();
            UpdateInfo();
            CheckEnd();
        }

        // ================= 成长档案：结算 / 问候 / 战绩 / 护眼 / 续盘 =================

        private void UpdateTitle()
        {
            if (prof == null) return;
            string t = Lang.T("围棋人机对战") + " · " + prof.LevelName + " · ★" + prof.Stars;
            if (prof.WinStreak >= 2) t += " · " + prof.WinStreak + Lang.T(" 连胜");
            Text = t;
        }

        /// <summary>一局结束时的结算：加星、升段、徽章、写历史。黑减白为正值表示黑多。</summary>
        private void SettleGame(double blackMinusWhite, bool iWin)
        {
            if (settled) return;
            settled = true;
            Profile.ClearCurrent();

            int level = cboLevel.SelectedIndex + 1;
            int effLevel = Math.Max(1, level - handicap);   // 让子局按等效棋力算分：让 3 子 ≈ 对手降 3 档
            int myCap = (humanColor == 1 ? board.CapturedByBlack : board.CapturedByWhite) - myCapBase;
            int oppCap = (humanColor == 1 ? board.CapturedByWhite : board.CapturedByBlack) - oppCapBase;
            if (myCap < 0) myCap = 0;
            if (oppCap < 0) oppCap = 0;

            double diffForMe = humanColor == 1 ? blackMinusWhite : -blackMinusWhite;
            int moves = board.MoveNumber;
            int minutes = Math.Max(1, (int)(DateTime.Now - gameStart).TotalMinutes);
            string sound = "win";

            // 天梯：每盘都按 Elo 重算位置
            int oldLp = prof.Lp;
            int oldTier = Profile.TierIndex(oldLp);
            int newLp = Profile.ApplyLp(oldLp, effLevel, iWin);
            prof.Lp = newLp;
            if (newLp > prof.PeakLp) prof.PeakLp = newLp;
            int lpDelta = newLp - oldLp;
            int newTier = Profile.TierIndex(newLp);
            string lpText = (lpDelta >= 0 ? "▲ +" + lpDelta : "▼ -" + (-lpDelta));

            if (iWin)
            {
                WinResult wr = prof.AddWin(effLevel, moves, diffForMe, myCap, oppCap);
                prof.AppendHistory(level, humanColor == 1, true, diffForMe, moves, minutes);
                boardPanel.FloatText("+" + wr.StarGain + " ★", Color.FromArgb(255, 216, 64), 46f);

                if (wr.LevelUp)
                {
                    sound = "levelup";
                    boardPanel.ShowBanner(Lang.T("升段！") + prof.LevelName,
                        Lang.T("总 ★") + prof.Stars + Lang.T("· 天梯 ") + lpText, Color.FromArgb(255, 226, 120), 3.2f, "win");
                }
                else if (newTier > oldTier)
                {
                    sound = "levelup";
                    boardPanel.ShowBanner(Lang.T("天梯晋级：") + Profile.TierNames[newTier],
                        Lang.T("第 ") + Profile.RankOf(newLp).ToString("N0") + Lang.T(" 名 · 天梯 ") + lpText,
                        Color.FromArgb(210, 190, 255), 3.4f, "medal");
                }
                else if (wr.NewBadges.Count > 0)
                {
                    sound = "badge";
                    boardPanel.ShowBanner(Lang.T("解锁徽章：") + wr.NewBadges[0],
                        Lang.T("已收进「战绩」里 · 天梯 ") + lpText, Color.FromArgb(170, 230, 255), 3.2f, "medal");
                }
                else if (wr.Streak >= 3)
                {
                    sound = "levelup";
                    boardPanel.ShowBanner(Lang.F("{0} 连胜！", wr.Streak),
                        Lang.T("现在 ") + prof.LevelName + " · ★" + prof.Stars + Lang.T("· 天梯 ") + lpText,
                        Color.FromArgb(255, 214, 96), 3.2f, "cheer");
                }

                SayF("赢！+{0} ★（总 {1} ★，{2}）· 天梯 {3}→{4} · 本局提 {5} 子{6}",
                    wr.StarGain, prof.Stars, prof.LevelName, oldLp, newLp, myCap,
                    wr.LevelUp ? Lang.T("　升到 ") + prof.LevelName : "");
            }
            else
            {
                prof.AddLoss(level, moves, myCap);
                prof.AppendHistory(level, humanColor == 1, false, diffForMe, moves, minutes);
                sound = "lose";
                SayF("这盘输了，星星一颗不扣（总 {0} ★，{1}）· 天梯 {2}→{3} · 再来一盘？",
                    prof.Stars, prof.LevelName, oldLp, newLp);

                // 连输 3 盘：自动帮孩子把对手调低一档，别把人打跑
                if (prof.LossStreak >= 3 && cboLevel != null && cboLevel.SelectedIndex > 0)
                {
                    inLevelFix = true;
                    try { cboLevel.SelectedIndex = cboLevel.SelectedIndex - 1; }
                    finally { inLevelFix = false; }
                    ai.Level = cboLevel.SelectedIndex + 1;
                    sound = "care";
                    boardPanel.ShowBanner(Lang.T("教练帮你调低一档"),
                        Lang.F("现在是 {0} 档 · 慢慢来", cboLevel.SelectedIndex + 1),
                        Color.FromArgb(176, 224, 255), 3.4f, "comfort");
                }
            }

            prof.Save();
            if (ladder != null)            {
                ladder.SetData(prof.Lp, prof.PeakLp);
                ladder.Flash(lpDelta);
            }

            Audio.Play(sound);
            UpdateTitle();
        }

        /// <summary>打开软件时的一句问候，顺带告诉他还差几盘升级。</summary>
        private void WelcomeBack()
        {
            string sub = "★" + prof.Stars + " · " + prof.LevelName + " · " + Lang.T("天梯") + " " + prof.Lp;
            if (prof.WinStreak >= 2) sub += " · " + prof.WinStreak + Lang.T(" 连胜");
            if (prof.NeedForNext > 0 && prof.LevelIndex < Profile.MaxLevel)
                sub += " · " + Lang.F("再赢 {0} 盘升 {1}", prof.NeedForNext, Profile.LevelNames[prof.LevelIndex + 1]);
            boardPanel.ShowBanner(Lang.T("欢迎回来"), sub, Color.FromArgb(255, 226, 130), 4.2f, "happy");
        }

        private void OnStats(object sender, EventArgs e)
        {
            Audio.Play("click");
            using (BadgeForm f = new BadgeForm(Profile.Load()))
            {
                f.ShowDialog(this);
            }
            prof = Profile.Load();
            UpdateTitle();
        }

        /// <summary>每 30 分钟提醒一次护眼，最多 4 次（2 小时）。</summary>
        private void StartCareTimer()
        {
            careTimer = new System.Windows.Forms.Timer();
            careTimer.Interval = 30 * 60 * 1000;
            careTimer.Tick += new EventHandler(delegate
            {
                careTimer.Stop();
                careStage++;
                Audio.Play("care");
                lblStatus.Text = "已经下了 30 分钟：站起来看看窗外远处，喝口水～";
                MsgForm.Ask(this, "rest", "休息一下",
                    "已经连续下了 30 分钟啦。\n\n站起来动一动，看看窗外 6 米以外的地方 20 秒，\n眼睛会舒服很多。回来接着下。",
                    false);                if (careStage < 4) careTimer.Start();
            });
            careTimer.Start();
        }

        /// <summary>上次没下完的棋：问一句要不要接着下。</summary>
        private void TryResume(object[] saved)
        {
            if (saved == null) return;
            List<int[]> hist = saved[3] as List<int[]>;
            if (hist == null || hist.Count < 2) return;
            int level = (int)saved[0];
            int hc = (int)saved[1];
            double km = (double)saved[2];

            DialogResult r = MsgForm.Ask(this, "cheer", "接着上次下",
                Lang.F("上次那盘还没下完（已经下了 {0} 手）。\n\n接着下吗？", hist.Count),
                true);
            if (r != DialogResult.Yes)
            {
                Profile.ClearCurrent();
                return;
            }

            // 临时解绑，避免设置下拉框时又触发一次新局
            cboColor.SelectedIndexChanged -= new EventHandler(OnColorChanged);
            cboLevel.SelectedIndexChanged -= new EventHandler(OnLevelChanged);
            try
            {
                cboColor.SelectedIndex = hc == 1 ? 0 : 1;
                int lv = level;
                if (lv < 1) lv = 1;
                if (lv > 10) lv = 10;
                cboLevel.SelectedIndex = lv - 1;
            }
            finally
            {
                cboColor.SelectedIndexChanged += new EventHandler(OnColorChanged);
                cboLevel.SelectedIndexChanged += new EventHandler(OnLevelChanged);
            }

            humanColor = hc;
            komi = km;
            // 让子也一起还原：先设让子框（抑制它自己的自动开局/改贴目），再设贴目
            int hcp = saved.Length > 4 ? (int)saved[4] : 0;
            suppressHc = true;
            try { numHandicap.Value = Math.Min(18, Math.Max(0, hcp)); }
            finally { suppressHc = false; }
            handicap = hcp == 1 ? 0 : hcp;
            handicapPts.Clear();
            if (handicap >= 2)
            {
                int[][] hp = HandicapPointsFor(handicap);
                for (int i = 0; i < hp.Length; i++) handicapPts.Add(new int[] { hp[i][0], hp[i][1] });
            }
            numKomi.Value = (decimal)km;
            komi = km;
            ai.Level = cboLevel.SelectedIndex + 1;
            history = hist;
            turn = 1;
            gameOver = false;
            settled = false;
            gameStart = DateTime.Now;
            myCapBase = 0;
            oppCapBase = 0;
            btnEnd.Enabled = true;
            boardPanel.HideResult();
            boardPanel.ClearFx();
            Rebuild();
            HideMarks();
            UpdateInfo();
            SayF("接着上次下（{0} 手）· {1} · {2} 档",
                hist.Count, Lang.T(humanColor == 1 ? "你执黑" : "你执白"), cboLevel.SelectedIndex + 1);
            Audio.Play("start");

            if (chkPro.Checked && gtp != null && gtp.IsRunning)
            {
                gtp.Command("clear_board", 10000);
                gtpSynced = 0;
                SetGtpKomi();
                PlaceGtpHandicap();
                SyncGtp();
            }
            if (turn != humanColor) StartAi();
        }

        private void UpdateInfo()
        {
            string who = turn == 1 ? "黑" : "白";
            string mine = humanColor == 1 ? "你执黑" : "你执白";
            lblInfo.Text = Lang.F("第 {0} 手 · 轮到{1} · {2} · 贴目 {3:0.0} · 黑提 {4}，白提 {5}",
                board.MoveNumber, Lang.T(who), Lang.T(mine), komi, board.CapturedByBlack, board.CapturedByWhite);
        }

        private void OnClosing(object sender, FormClosingEventArgs e)
        {
            // 没下完的棋自动存盘，下次打开可以接着下
            try
            {
                if (!settled && history != null && history.Count >= 2)
                    Profile.SaveCurrent(cboLevel.SelectedIndex + 1, humanColor, komi, history, handicap);
            }
            catch { }
            Audio.StopMusic();
            if (gtp != null) gtp.Dispose();
        }
    }
}
