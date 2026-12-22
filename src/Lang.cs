using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace GoApp
{
    /// <summary>
    /// 多语言：以中文原文作 key，运行时按当前语言取译文。
    /// 表里没有的条目原样返回中文，保证任何情况下都不崩、不出现空白。
    /// 语言存在 %APPDATA%\GoApp\lang.txt；第一次启动按系统语言自动选，不支持的语言一律英文。
    /// </summary>
    public static class Lang
    {
        public static readonly string[] Codes = { "zh", "en", "ja", "ko" };
        public static readonly string[] Names = { "中文", "English", "日本語", "한국어" };

        /// <summary>当前语言下标：0 中文 / 1 English / 2 日本語 / 3 한국어。</summary>
        public static int Index = 0;

        private static Dictionary<string, string[]> D = new Dictionary<string, string[]>();

        public static string Cur { get { return Codes[Index]; } }

        /// <summary>取译文：zh 是中文原文（也是字典 key）。</summary>
        public static string T(string zh)
        {
            if (zh == null) return "";
            if (Index == 0) return zh;
            string[] v;
            if (D.TryGetValue(zh, out v) && v != null && v.Length > Index && v[Index] != null) return v[Index];
            return zh;
        }

        /// <summary>先翻译格式串再填参：F("黑胜 {0:0.0} 目", d)。</summary>
        public static string F(string zhFormat, params object[] args)
        {
            string f = T(zhFormat);
            try { return string.Format(f, args); }
            catch { return f; }
        }

        /// <summary>把控件树上的文字换成当前语言（原文记在 Tag 里，可反复切换）。</summary>
        public static void Apply(Control root)
        {
            if (root == null) return;
            try
            {
                string zh = root.Tag as string;
                if (zh == null)
                {
                    string cur = root.Text;
                    if (cur != null && D.ContainsKey(cur)) { zh = cur; root.Tag = zh; }
                }
                if (zh != null) root.Text = T(zh);
                foreach (Control c in root.Controls) Apply(c);
            }
            catch { }
        }

        /// <summary>一次启动时的语言判定：中文/日文/韩文认得，其余一律英文。</summary>
        public static int Detect()
        {
            try
            {
                CultureInfo ci = CultureInfo.CurrentUICulture;
                string two = ci.TwoLetterISOLanguageName.ToLowerInvariant();
                if (two == "zh") return 0;
                if (two == "ja") return 2;
                if (two == "ko") return 3;
                if (two == "en") return 1;
                // 更细的写法：zh-Hant / zh-TW 等仍在 zh 里
                string name = (ci.Name ?? "").ToLowerInvariant();
                if (name.StartsWith("zh")) return 0;
                if (name.StartsWith("ja")) return 2;
                if (name.StartsWith("ko")) return 3;
            }
            catch { }
            return 1;
        }

        private static string FilePath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GoApp", "lang.txt");
        }

        /// <summary>读配置；没有配置就按系统语言定一次并写盘。</summary>
        public static void Load()
        {
            try
            {
                string p = FilePath();
                if (File.Exists(p))
                {
                    string s = File.ReadAllText(p).Trim().ToLowerInvariant();
                    int i = Array.IndexOf(Codes, s);
                    if (i >= 0) { Index = i; return; }
                }
            }
            catch { }
            Index = Detect();
            Save();
        }

        public static void Save()
        {
            try
            {
                string p = FilePath();
                string dir = Path.GetDirectoryName(p);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(p, Cur);
            }
            catch { }
        }

        private static void A(string zh, string en, string ja, string ko)
        {
            D[zh] = new string[] { zh, en, ja, ko };
        }

        static Lang()
        {
            // ---------------- 主界面 ----------------
            A("围棋人机对战", "Weiqi vs AI", "囲碁 対AI", "바둑 vs AI");
            A("难度", "Level", "難易度", "난도");
            A("入门", "Novice", "入門", "입문");
            A("初级", "Easy", "初級", "초급");
            A("中级", "Medium", "中級", "중급");
            A("高级", "Hard", "上級", "고급");
            A("很强", "Strong", "強豪", "매우 강함");
            A("最强", "Top", "最強", "최강");
            A("{0} 级档 · {1}", "Lv {0} · {1}", "第{0}級 · {1}", "{0}급 · {1}");
            A("我执黑（先行）", "Black (first)", "黒番（先手）", "흑번(선수)");
            A("我执白（后行）", "White (second)", "白番（後手）", "백번(후수)");
            A("职业模式", "Pro mode", "プロ", "프로");
            A("贴目", "Komi", "コミ", "덤");
            A("让子", "Stones", "置石", "접바둑");
            A("新 局", "New", "新規", "새 판");
            A("请喝咖啡", "Buy coffee", "コーヒー", "커피 한 잔");
            A("停一手", "Pass", "パス", "패스");
            A("悔 棋", "Undo", "待った", "무르기");
            A("数 子", "Score", "地合計", "집계산");
            A("终 局", "Finish", "終局", "종국");
            A("音乐", "Music", "BGM", "음악");
            A("音效", "Sound", "効果音", "효과음");
            A("皮肤", "Skin", "盤色", "테마");
            A("关 于", "About", "情報", "정보");
            A("战 绩", "Stats", "戦績", "전적");
            A("开始新局", "New game ready", "新規対局の準備", "새 대국 준비");
            A("中国规则 · 贴目 {0:0.0} · 点击棋盘落子",
                "Chinese rules · Komi {0:0.0} · click the board to move",
                "中国ルール · コミ {0:0.0} · 盤面をクリックして着手",
                "중국 규칙 · 덤 {0:0.0} · 바둑판을 클릭해 착수");

            // ---------------- 状态栏 ----------------
            A("正在启动 KataGo 引擎（首次约 3 秒）…", "Starting KataGo engine (about 3s the first time)…",
                "KataGo エンジン起動中（初回は約3秒）…", "KataGo 엔진 시작 중(처음엔 약 3초)…");
            A("职业模式已就绪（KataGo，快速应手）", "Pro mode ready (KataGo, quick replies)",
                "プロモード準備完了（KataGo・速い応手）", "프로 모드 준비 완료(KataGo, 빠른 응수)");
            A("职业模式已连接（KataGo）", "Pro mode connected (KataGo)", "プロモード接続済み（KataGo）", "프로 모드 연결됨(KataGo)");
            A("已切回内置引擎", "Switched back to built-in engine", "内蔵エンジンに戻しました", "내장 엔진으로 전환");
            A("当前皮肤：{0}", "Skin: {0}", "盤色：{0}", "테마: {0}");
            A("贴目已设为 {0:0.0} 目（数子与终局都按此计算）", "Komi set to {0:0.0} (used for scoring and finish)",
                "コミを {0:0.0} に設定（地合計と終局に反映）", "덤을 {0:0.0}(으)로 설정(집계산·종국에 적용)");
            A("已选让 {0} 子：点「新 局」开局（黑方预置 {0} 子，白先，贴 0 目）",
                "Handicap {0} selected: press New game (Black pre-placed, White first, komi 0)",
                "置石{0}子を選択：「新規」で開始（黒を{0}子配置・白番・コミ0）",
                "접바둑 {0}점 선택: 새 대국을 누르세요(흑 {0}점 배치, 백 선수, 덤 0)");
            A("已改为不让子：点「新 局」开局（黑先，贴 7.5 目）",
                "Handicap off: press New game (Black first, komi 7.5)",
                "置石なしに変更：「新規」で開始（黒番・コミ7.5）",
                "접바둑 해제: 새 대국을 누르세요(흑 선수, 덤 7.5)");
            A("让 {0} 子开局（黑预置，白先，贴 0）· ", "Handicap {0} (Black pre-placed, White first, komi 0) · ",
                "置石{0}子で開始（黒配置・白番・コミ0）· ", "접바둑 {0}점 시작(흑 배치, 백 선수, 덤 0) · ");
            A("新局开始", "New game started", "対局開始", "대국 시작");
            A("未找到 KataGo（检查 katago.txt），已改用内置引擎",
                "KataGo not found (check katago.txt) — using built-in engine",
                "KataGo が見つかりません（katago.txt を確認）— 内蔵エンジンを使用",
                "KataGo를 찾을 수 없음(katago.txt 확인) — 내장 엔진 사용");
            A("等电脑这一手算完再终局", "Let the AI finish this move first", "AI の着手が終わってから終局してください",
                "AI가 이 수를 마친 뒤 종국하세요");
            A("KataGo 精算中…", "KataGo scoring…", "KataGo 計算中…", "KataGo 계산 중…");
            A("引擎精算失败，改用本地估算", "Engine scoring failed — using local estimate",
                "エンジン計算に失敗 — 簡易計算に切替", "엔진 계산 실패 — 로컬 추정으로 전환");
            A("和棋", "Draw", "引き分け", "무승부");
            A("黑胜 {0:0.0} 目", "Black wins by {0:0.0}", "黒 {0:0.0} 目勝ち", "흑 {0:0.0}집 승");
            A("白胜 {0:0.0} 目", "White wins by {0:0.0}", "白 {0:0.0} 目勝ち", "백 {0:0.0}집 승");
            A("{0}：{1}（精算）", "{0}: {1} (exact)", "{0}：{1}（精算）", "{0}: {1}(정밀)");
            A("终局", "Final", "終局", "종국");
            A("形势", "Position", "形勢", "형세");
            A("■ 黑地　□ 白地　× 死子　（地盘按 KataGo 归属标记，下次落子清除）",
                "■ black territory  □ white territory  × dead stones  (KataGo ownership; cleared on next move)",
                "■ 黒地　□ 白地　× 死石　（KataGo の帰属表示・次の着手で消去）",
                "■ 흑집  □ 백집  × 죽은 돌  (KataGo 귀속 표시, 다음 착수 시 지워짐)");
            A("■ 黑地　□ 白地　× 死子　（本地估算，下次落子清除）",
                "■ black territory  □ white territory  × dead stones  (local estimate; cleared on next move)",
                "■ 黒地　□ 白地　× 死石　（簡易計算・次の着手で消去）",
                "■ 흑집  □ 백집  × 죽은 돌  (로컬 추정, 다음 착수 시 지워짐)");
            A("（已判死黑 {0} 子、白 {1} 子）", " (dead: {0} black, {1} white)", "（死石：黒{0}子・白{1}子）", " (죽은 돌: 흑 {0}, 백 {1})");
            A("（未发现死子）", " (no dead stones)", "（死石なし）", " (죽은 돌 없음)");
            A("本地估算：黑 {0}+{1} / 白 {2}+{3}+贴目 → {4}",
                "Local: Black {0}+{1} / White {2}+{3}+komi → {4}",
                "簡易計算：黒 {0}+{1} / 白 {2}+{3}+コミ → {4}",
                "로컬: 흑 {0}+{1} / 백 {2}+{3}+덤 → {4}");
            A("这局是白先（你被让子），开局的这一手没有可悔的棋",
                "White moves first here (you got handicap) — nothing to undo yet",
                "この局は白番（置石あり）— 序盤の一手は戻せません",
                "이 대국은 백 선수(접바둑) — 서두의 한 수는 무를 수 없습니다");
            A("已悔棋", "Move undone", "待ったしました", "무르기 완료");
            A("AI 思考中…", "AI thinking…", "AI 思考中…", "AI 생각 중…");
            A("AI 出错：", "AI error: ", "AI エラー：", "AI 오류: ");
            A("AI 停一手（{0:0.0}s）", "AI passed ({0:0.0}s)", "AI パス（{0:0.0}s）", "AI 패스({0:0.0}s)");
            A("AI 与盘面不同步，正重摆盘面重新想一手…", "AI out of sync — rebuilding the position and rethinking…",
                "AI と盤面がずれています — 盤面を再構築して考え直し中…", "AI와 판이 어긋남 — 판을 다시 놓고 재계산 중…");
            A("AI 落子异常，已停一手", "AI move error — passed instead", "AI の着手エラー — パスにしました",
                "AI 착수 오류 — 패스 처리");
            A("AI 落子 {0}{1}（{2:0.0}s）", "AI plays {0}{1} ({2:0.0}s)", "AI 着手 {0}{1}（{2:0.0}s）", "AI 착수 {0}{1}({2:0.0}s)");
            A("赢！+{0} ★（总 {1} ★，{2}）· 天梯 {3}→{4} · 本局提 {5} 子{6}",
                "Win! +{0} ★ (total {1} ★, {2}) · ladder {3}→{4} · captured {5}{6}",
                "勝ち！+{0} ★（計 {1} ★、{2}）· 天梯 {3}→{4} · アゲハマ {5} 子{6}",
                "승리! +{0} ★(총 {1} ★, {2}) · 레더 {3}→{4} · 잡은 돌 {5}{6}");
            A("　升到 ", " — promoted to ", "　昇段：", " — 승급: ");
            A("这盘输了，星星一颗不扣（总 {0} ★，{1}）· 天梯 {2}→{3} · 再来一盘？",
                "Lost this one — no stars deducted (total {0} ★, {1}) · ladder {2}→{3} · another game?",
                "負けました。星は減りません（計 {0} ★、{1}）· 天梯 {2}→{3} · もう一局？",
                "이번엔 패배 — 별은 그대로(총 {0} ★, {1}) · 레더 {2}→{3} · 한 판 더?");
            A("已经下了 30 分钟：站起来看看窗外远处，喝口水～",
                "30 minutes played: stand up, look far out of the window, take a sip of water~",
                "30 分経過：立って窓の外の遠くを見て、水分補給を～",
                "30분 경과: 일어나 창밖 먼 곳을 보고 물 한 모금~");
            A("接着上次下（{0} 手）· {1} · {2} 档", "Resumed ({0} moves) · {1} · level {2}",
                "前回の続き（{0}手）· {1} · 第{2}級", "이어서 대국({0}수) · {1} · {2}급");
            A("你执黑", "You play Black", "あなたは黒番", "당신은 흑");
            A("你执白", "You play White", "あなたは白番", "당신은 백");
            A("黑", "Black", "黒", "흑");
            A("白", "White", "白", "백");
            A("第 {0} 手 · 轮到{1} · {2} · 贴目 {3:0.0} · 黑提 {4}，白提 {5}",
                "Move {0} · {1} to play · {2} · komi {3:0.0} · captures B {4} / W {5}",
                "第{0}手 · {1}番 · {2} · コミ {3:0.0} · アゲハマ 黒{4}/白{5}",
                "{0}수 · {1} 차례 · {2} · 덤 {3:0.0} · 잡은 돌 흑 {4}/백 {5}");
            A(" 连胜", "-win streak", " 連勝", " 연승");
            A("（{0} 连胜）", " ({0}-win streak)", "（{0}連勝）", " ({0}연승)");
            A("{0} 连胜！", "{0}-win streak!", "{0} 連勝！", "{0}연승!");

            // ---------------- 棋盘横幅 ----------------
            A("欢迎回来", "Welcome back", "おかえりなさい", "다시 오신 걸 환영합니다");
            A("升段！", "Promoted! ", "昇段！", "승급! ");
            A("总 ★", "Total ★", "計 ★", "총 ★");
            A("· 天梯 ", " · ladder ", "・天梯 ", " · 레더 ");
            A("天梯晋级：", "Ladder up: ", "天梯昇格：", "레더 승급: ");
            A("第 ", "Rank ", "第 ", "");
            A(" 名 · 天梯 ", " · ladder ", " 位 · 天梯 ", "위 · 레더 ");
            A("解锁徽章：", "Badge unlocked: ", "バッジ解除：", "배지 해제: ");
            A("已收进「战绩」里 · 天梯 ", "Saved in Stats · ladder ", "「戦績」に保存 · 天梯 ", "「전적」에 저장 · 레더 ");
            A("现在 ", "Now ", "現在 ", "현재 ");
            A(" 档 · 慢慢来", " · take it easy", " 級 · ゆっくり", "급 · 천천히");
            A("教练帮你调低一档", "Coach lowered the level", "コーチがレベルを下げました", "코치가 난이도를 낮췄습니다");
            A("升到 ", "to ", "へ昇段 ", "(으)로 승급 ");
            A("天梯", "Ladder", "天梯", "레더");

            // ---------------- 棋盘绘制 ----------------
            A("连击 ×", "Combo ×", "連続 ×", "연속 ×");
            A("点击「新 局」再来一盘", "Press \"New game\" for another", "「新規」で次の対局へ", "\"새 대국\"을 눌러 한 판 더");
            A("榉木经典", "Beech", "ブナ", "너도밤나무");
            A("墨玉深色", "Jade", "墨玉", "흑옥");
            A("青瓷浅绿", "Celadon", "青磁", "청자");

            // ---------------- 天梯条 ----------------
            A("天梯分", "Ladder", "天梯ポイント", "레더 점수");
            A("第 {0:N0} 名", "Rank {0:N0}", "{0:N0} 位", "{0:N0}위");
            A("/ 100,000 人 · 前 {0}%", "/ 100,000 players · top {0}%", "/ 10万人中 · 上位{0}%", "/ 10만 명 중 · 상위 {0}%");
            A("已经是最高段位，继续往上冲分", "Top tier already — keep climbing", "最高段位です。さらに上を目指しましょう",
                "이미 최고 단계 — 계속 올려보세요");
            A("距「{0}」还差 {1} 分", "{1} pts to \"{0}\"", "「{0}」まであと {1} 点", "「{0}」까지 {1}점");
            A("最高 {0} 分", "Best {0}", "最高 {0} 点", "최고 {0}점");

            // ---------------- 规则错误（显示在状态栏） ----------------
            A("超出棋盘范围", "Outside the board", "盤外です", "바둑판 밖입니다");
            A("该点已有棋子", "There is already a stone there", "その点には既に石があります", "그 자리에 이미 돌이 있습니다");
            A("打劫：此处需先他处落子", "Ko: play elsewhere first", "コウ：まず他で打ってください", "패: 먼저 다른 곳에 두세요");
            A("自杀手，禁止落子", "Suicide move is not allowed", "自殺手は打てません", "자충수는 둘 수 없습니다");

            // ---------------- 消息框 ----------------
            A("知道了", "OK", "OK", "확인");
            A("好的，接着下", "Yes, continue", "はい、続けます", "예, 계속합니다");
            A("先不用", "Not now", "いいえ", "아니요");
            A("休息一下", "Take a break", "少し休みましょう", "잠깐 쉬세요");
            A("已经连续下了 30 分钟啦。\n\n站起来动一动，看看窗外 6 米以外的地方 20 秒，\n眼睛会舒服很多。回来接着下。",
                "You have been playing for 30 minutes.\n\nStand up, look at something more than 6 m away for 20 seconds —\nyour eyes will thank you. Come back afterwards.",
                "30 分連続で打っています。\n\n立って、6m 以上先を 20 秒見てください。\n目の疲れがやわらぎます。また戻ってきてください。",
                "30분째 두고 있습니다.\n\n일어나 6m 이상 먼 곳을 20초 바라보세요.\n눈이 훨씬 편해집니다. 다시 오세요.");
            A("接着上次下", "Resume last game", "前回の続き", "지난 대국 이어하기");
            A("上次那盘还没下完（已经下了 {0} 手）。\n\n接着下吗？",
                "Last game is unfinished ({0} moves played).\n\nContinue it?",
                "前回の対局が未完了です（{0} 手まで進行）。\n\n続けますか？",
                "지난 대국이 끝나지 않았습니다({0}수까지 진행).\n\n이어서 둘까요?");
            A("形势判断", "Position estimate", "形勢判断", "형세 판단");
            A("职业模式未配置", "Pro mode not configured", "プロモードが未設定です", "프로 모드가 설정되지 않았습니다");
            A("未找到 katago.txt。\n\n请在程序目录新建 katago.txt，三行分别为：\n第1行  katago.exe 的完整路径\n第2行  模型文件（.bin.gz）完整路径\n第3行  gtp 配置文件完整路径\n\nKataGo 可从 github.com/lightvector/KataGo 下载。",
                "katago.txt not found.\n\nCreate katago.txt next to the exe with three lines:\nline 1  full path of katago.exe\nline 2  full path of the model (.bin.gz)\nline 3  full path of the gtp config\n\nKataGo: github.com/lightvector/KataGo",
                "katago.txt が見つかりません。\n\nexe と同じ場所に katago.txt を作り、3 行書いてください：\n1 行目  katago.exe のフルパス\n2 行目  モデル（.bin.gz）のフルパス\n3 行目  gtp 設定ファイルのフルパス\n\nKataGo: github.com/lightvector/KataGo",
                "katago.txt를 찾을 수 없습니다.\n\nexe 옆에 katago.txt를 만들고 3줄을 적으세요:\n1줄  katago.exe 전체 경로\n2줄  모델(.bin.gz) 전체 경로\n3줄  gtp 설정 파일 전체 경로\n\nKataGo: github.com/lightvector/KataGo");
            A("katago.txt 内容不完整，需要三行。", "katago.txt is incomplete — three lines are required.",
                "katago.txt の内容が足りません（3 行必要）。", "katago.txt 내용이 부족합니다(3줄 필요).");
            A("找不到 KataGo 主程序：\n", "katago.exe not found:\n", "katago.exe が見つかりません：\n", "katago.exe를 찾을 수 없습니다:\n");
            A("找不到模型文件：\n", "Model file not found:\n", "モデルファイルが見つかりません：\n", "모델 파일을 찾을 수 없습니다:\n");
            A("找不到配置文件：\n", "Config file not found:\n", "設定ファイルが見つかりません：\n", "설정 파일을 찾을 수 없습니다:\n");
            A("\n\n请检查 katago.txt 第 1 行。", "\n\nCheck line 1 of katago.txt.", "\n\nkatago.txt の 1 行目を確認してください。",
                "\n\nkatago.txt 1번째 줄을 확인하세요.");
            A("\n\n请检查 katago.txt 第 2 行。", "\n\nCheck line 2 of katago.txt.", "\n\nkatago.txt の 2 行目を確認してください。",
                "\n\nkatago.txt 2번째 줄을 확인하세요.");
            A("\n\n请检查 katago.txt 第 3 行。", "\n\nCheck line 3 of katago.txt.", "\n\nkatago.txt の 3 行目を確認してください。",
                "\n\nkatago.txt 3번째 줄을 확인하세요.");
            A("职业模式启动失败", "Pro mode failed to start", "プロモードの起動に失敗", "프로 모드 시작 실패");
            A("KataGo 精算结果：{0}\n（引擎自行判定死子与地，结果与终局一致；贴目 {1}）\n\n棋盘上：黑方块 = 黑地，白方块 = 白地，红叉 = 死子。",
                "KataGo score: {0}\n(dead stones and territory judged by the engine, same as the final result; komi {1})\n\nOn the board: black square = black territory, white square = white territory, red cross = dead stone.",
                "KataGo 計算：{0}\n（死石と地はエンジン判定。終局結果と同じ。コミ {1}）\n\n盤上：黒四角＝黒地、白四角＝白地、赤×＝死石。",
                "KataGo 계산: {0}\n(죽은 돌과 집은 엔진 판정, 종국 결과와 동일. 덤 {1})\n\n판 위: 검은 사각 = 흑집, 흰 사각 = 백집, 빨간 X = 죽은 돌.");
            A("黑：{0} 子 + {1} 目 = {2}\n白：{3} 子 + {4} 目 + 贴目 {5} = {6}\n\n{7}\n{8}\n\n（未连上 KataGo，这是本地估算：未封盘的空地按双方贴身子数估归属，仅供参考）\n棋盘上：黑方块 = 黑地，白方块 = 白地，红叉 = 死子。",
                "Black: {0} stones + {1} pts = {2}\nWhite: {3} stones + {4} pts + komi {5} = {6}\n\n{7}\n{8}\n\n(No KataGo — this is a local estimate: open areas are assigned by nearby stones. For reference only.)\nOn the board: black square = black territory, white square = white territory, red cross = dead stone.",
                "黒：{0} 子 + {1} 目 = {2}\n白：{3} 子 + {4} 目 + コミ {5} = {6}\n\n{7}\n{8}\n\n（KataGo 未接続のため簡易計算：未確定の空地は近い石で推定。参考値）\n盤上：黒四角＝黒地、白四角＝白地、赤×＝死石。",
                "흑: {0}점 + {1}집 = {2}\n백: {3}점 + {4}집 + 덤 {5} = {6}\n\n{7}\n{8}\n\n(KataGo 미연결 — 로컬 추정: 미확정 빈 곳은 가까운 돌로 판정. 참고용)\n판 위: 검은 사각 = 흑집, 흰 사각 = 백집, 빨간 X = 죽은 돌.");

            // ---------------- 关于 ----------------
            A("关于 · 围棋人机对战", "About · Weiqi vs AI", "情報 · 囲碁 対AI", "정보 · 바둑 vs AI");
            A("v2.9　单机围棋 AI 陪练 · Windows", "v2.9　Offline Go AI partner · Windows",
                "v2.9　オフライン囲碁AI · Windows", "v2.9　오프라인 바둑 AI · Windows");
            A("我是这盘棋的陪练，你下的每一手我都认真应。\n赢了攒星星、涨天梯分，输了星星一颗不扣。\n不用联网，随时能下。",
                "I am your practice partner here: every move you make gets a real answer.\nWin to collect stars and climb the ladder — losing never costs you a star.\nNo internet needed, play any time.",
                "この対局の練習相手です。あなたの一手一手に真剣に応えます。\n勝てば星が増え天梯も上がる。負けても星は減りません。\nネット不要、いつでもどうぞ。",
                "이 대국의 연습 상대입니다. 두는 수마다 진지하게 응수합니다.\n이기면 별이 쌓이고 레더가 오르며, 져도 별은 줄지 않습니다.\n인터넷 없이 언제든 가능합니다.");
            A("一款完全离线运行的围棋程序：双击即用，免安装、不写注册表；单文件版首次运行会自动准备组件。\r\n\r\n" +
              "· 内置自研 AI 引擎，10 档难度，从入门到业余高段\r\n" +
              "· 内置 KataGo 引擎（程序自带），最高档为职业棋手水平\r\n" +
              "· 19 路标准棋盘，中国规则数子，贴目 0~50 目可调\r\n" +
              "· 让子 2~9 子（标准星位预置，白先，贴目自动归 0），职业 AI 也能让\r\n" +
              "· 终局精算，并在棋盘上标出地盘归属与被判死的棋子\r\n" +
              "· 悔棋、停一手、形势判断、三套棋盘皮肤、背景音乐与音效\r\n" +
              "· 星星段位、徽章墙、天梯分与全国排名，每盘自动结算\r\n" +
              "· 没下完的棋自动保存，下次打开能接着下\r\n" +
              "· 全部功能免费开放：没有激活码、没有试用限制、不用注册\r\n\r\n" +
              "隐私与开源\r\n" +
              "程序不联网、不采集任何数据、不上传棋谱，也不写注册表。\r\n" +
              "设置与战绩只存在 %APPDATA%\\GoApp 目录，删掉即回到初始状态。\r\n" +
              "源码与最新版都在 github.com/alinwo/weiqi-ai。\r\n\r\n" +
              "第三方组件\r\n" +
              "KataGo 引擎及神经网络权重按 MIT / CC0 许可分发，详见同目录\r\n" +
              "「第三方说明.txt」；背景音乐、音效与卡通形象均为自制，无版权争议。",
                "A fully offline Go program: double-click and play — no install, no registry writes; the single-file build prepares its components on first run.\r\n\r\n" +
                "· Built-in AI engine, 10 levels from beginner to strong amateur\r\n" +
                "· Built-in KataGo engine (bundled) — top level plays like a pro\r\n" +
                "· Standard 19x19 board, Chinese scoring, komi adjustable 0–50\r\n" +
                "· Handicap 2–9 stones (standard star points, White first, komi 0), even against the pro AI\r\n" +
                "· Exact endgame scoring with territory and dead-stone marks on the board\r\n" +
                "· Undo, pass, position estimate, three board skins, music and sound effects\r\n" +
                "· Star ranks, badge wall, ladder points and national ranking, settled every game\r\n" +
                "· Unfinished games are saved and can be resumed next time\r\n" +
                "· Every feature free: no activation code, no trial limits, no sign-up\r\n\r\n" +
                "Privacy and source\r\n" +
                "No network access, no data collection, no game records uploaded, no registry writes.\r\n" +
                "Settings and records live only in %APPDATA%\\GoApp — delete it to reset everything.\r\n" +
                "Source and latest build: github.com/alinwo/weiqi-ai.\r\n\r\n" +
                "Third-party components\r\n" +
                "KataGo engine and weights are distributed under MIT / CC0 (see 第三方说明.txt);\r\n" +
                "music, sound effects and cartoon avatars are all original.",
                "完全オフラインの囲碁プログラム：ダブルクリックですぐ使え、インストール不要・レジストリ書き込みなし。単一ファイル版は初回起動時に自動で準備します。\r\n\r\n" +
                "· 自社開発 AI エンジン内蔵、10 段階（入門〜アマ高段）\r\n" +
                "· KataGo エンジン内蔵（同梱）、最上位はプロ棋士レベル\r\n" +
                "· 19 路盤、中国ルール、コミ 0〜50 調整可\r\n" +
                "· 置石 2〜9 子（星に配置・白番・コミ 0）、プロ AI でも可能\r\n" +
                "· 終局精算、地と死石を盤上に表示\r\n" +
                "· 待った、パス、形勢判断、盤色 3 種、BGM と効果音\r\n" +
                "· 星・段位、バッジ、天梯ポイントと全国ランキング、毎局自動計算\r\n" +
                "· 未完了の対局は自動保存、次回続きから\r\n" +
                "· 全機能無料：認証コードなし、試用制限なし、登録不要\r\n\r\n" +
                "プライバシーとソース\r\n" +
                "通信なし・データ収集なし・棋譜送信なし・レジストリ書き込みなし。\r\n" +
                "設定と戦績は %APPDATA%\\GoApp のみ。削除すれば初期状態に戻ります。\r\n" +
                "ソースと最新版：github.com/alinwo/weiqi-ai\r\n\r\n" +
                "サードパーティ\r\n" +
                "KataGo エンジンと重みは MIT / CC0（同梱の「第三方说明.txt」参照）。\r\n" +
                "BGM・効果音・キャラクターはすべて自作です。",
                "완전 오프라인 바둑 프로그램: 더블클릭으로 실행, 설치·레지스트리 기록 없음. 단일 파일 버전은 첫 실행 시 구성 요소를 자동 준비합니다.\r\n\r\n" +
                "· 자체 개발 AI 엔진 내장, 10단계(입문~아마 고단)\r\n" +
                "· KataGo 엔진 내장(동봉), 최상위는 프로 수준\r\n" +
                "· 19줄 표준 바둑판, 중국 규칙 집계산, 덤 0~50 조절\r\n" +
                "· 접바둑 2~9점(화점 배치, 백 선수, 덤 0), 프로 AI와도 가능\r\n" +
                "· 종국 정밀 계산, 집과 죽은 돌을 판 위에 표시\r\n" +
                "· 무르기, 패스, 형세 판단, 테마 3종, 배경음악과 효과음\r\n" +
                "· 별·단계, 배지 벽, 레더 점수와 전국 순위, 매 대국 자동 정산\r\n" +
                "· 끝나지 않은 대국은 자동 저장, 다음에 이어서\r\n" +
                "· 모든 기능 무료: 인증 코드 없음, 체험 제한 없음, 가입 없음\r\n\r\n" +
                "개인정보와 소스\r\n" +
                "네트워크 접속·데이터 수집·기보 업로드·레지스트리 기록 없음.\r\n" +
                "설정과 전적은 %APPDATA%\\GoApp에만 저장, 삭제하면 초기 상태로 돌아갑니다.\r\n" +
                "소스와 최신 버전: github.com/alinwo/weiqi-ai\r\n\r\n" +
                "서드파티\r\n" +
                "KataGo 엔진과 가중치는 MIT / CC0(동봉 第三方说明.txt 참조).\r\n" +
                "배경음악·효과음·캐릭터는 모두 자체 제작입니다.");
            A("当前状态：全功能免费版 · 10 档全部可用 · 无激活码",
                "Status: full version, free · all 10 levels · no activation code",
                "状態：全機能無料版 · 10 段階すべて利用可 · 認証コードなし",
                "상태: 전체 기능 무료 · 10단계 모두 사용 · 인증 코드 없음");
            A("确 定", "OK", "OK", "확인");

            // ---------------- 战绩窗 ----------------
            A("我的战绩", "My record", "私の戦績", "내 전적");
            A("关 闭", "Close", "閉じる", "닫기");
            A("星星、段位、徽章都存在本机，可随时备份", "Saved on this PC — back up any time",
                "星・段位・バッジは本体内保存。いつでもバックアップ可", "별·단계·배지는 로컬 저장, 언제든 백업 가능");
            A("总 ★{0}　本段 {1}/{2}", "Total ★{0}　rank {1}/{2}", "計 ★{0}　現段位 {1}/{2}", "총 ★{0}　현 단계 {1}/{2}");
            A("已是最高段位，继续赢继续攒星", "Top rank already — keep winning stars", "最高段位です。勝って星を貯めましょう",
                "이미 최고 단계 — 이기면서 별을 모으세요");
            A("再赢 {0} 盘升 {1}", "{0} more wins → {1}", "あと {0} 勝で {1}", "{0}승 더 → {1}");
            A("总盘数", "Games", "対局数", "대국 수");
            A("赢 / 输", "W / L", "勝 / 負", "승 / 패");
            A("胜率", "Win %", "勝率", "승률");
            A("最长连胜", "Best run", "最高連勝", "최다 연승");
            A("当前连胜", "Run", "現在の連勝", "현재 연승");
            A("赢过最高档", "Top level", "最高勝利レベル", "최고 격파 단계");
            A("累计手数", "Moves", "累計手数", "누적 수");
            A("徽章", "Badges", "バッジ", "배지");
            A("最近对局", "Recent games", "最近の対局", "최근 대국");
            A("还没有记录，下完一盘就会出现在这里", "No games yet",
                "まだ記録なし。1 局終えるとここに表示されます", "기록 없음 — 한 판 마치면 여기에 표시됩니다");
            A("日期　　　　档　执　结果　差目　手数", "Date        Lv  C  Result Margin Moves", "日付        級  色  結果  差  手数",
                "날짜        급  색  결과  차  수");
            A("胜", "W", "勝", "승");
            A("负", "L", "負", "패");
            A("徽章墙（{0}/{1}）", "Badges ({0}/{1})", "バッジ（{0}/{1}）", "배지 ({0}/{1})");
            A("未解锁", "Locked", "未解除", "미해제");
            A("初", "1k", "初", "초");

            // ---------------- 段位 / 徽章 / 天梯档位 ----------------
            A("10 级", "10 kyu", "10 級", "10급");
            A("9 级", "9 kyu", "9 級", "9급");
            A("8 级", "8 kyu", "8 級", "8급");
            A("7 级", "7 kyu", "7 級", "7급");
            A("6 级", "6 kyu", "6 級", "6급");
            A("5 级", "5 kyu", "5 級", "5급");
            A("4 级", "4 kyu", "4 級", "4급");
            A("3 级", "3 kyu", "3 級", "3급");
            A("2 级", "2 kyu", "2 級", "2급");
            A("初段", "1 dan", "初段", "초단");
            A("首胜", "First win", "初勝利", "첫 승");
            A("三连胜", "3 in a row", "3 連勝", "3연승");
            A("五连胜", "5 in a row", "5 連勝", "5연승");
            A("赢过 5 档", "Beat Lv5", "5級撃破", "5급 격파");
            A("赢过 8 档", "Beat Lv8", "8級撃破", "8급 격파");
            A("赢过 10 档", "Beat Lv10", "10級撃破", "10급 격파");
            A("下满 10 盘", "10 games", "10 局", "10판");
            A("下满 50 盘", "50 games", "50 局", "50판");
            A("下满 100 盘", "100 games", "100 局", "100판");
            A("提子 50", "50 caps", "アゲハマ50", "잡은돌 50");
            A("零封对手", "Shutout", "完封", "완봉");
            A("升到初段", "1 dan", "初段", "초단");
            A("赢下第一盘", "Win your first game", "初勝利をあげる", "첫 승을 거두기");
            A("连赢 3 盘", "Win 3 in a row", "3 連勝する", "3연승 하기");
            A("连赢 5 盘", "Win 5 in a row", "5 連勝する", "5연승 하기");
            A("在 5 档以上赢一盘", "Win at Lv5+", "5級以上で勝利", "5급 이상 승리");
            A("在 8 档以上赢一盘", "Win at Lv8+", "8級以上で勝利", "8급 이상 승리");
            A("在 10 档赢一盘", "Win at Lv10", "10級で勝利", "10급 승리");
            A("累计下满 10 盘", "Play 10 games", "通算 10 局", "누적 10판");
            A("累计下满 50 盘", "Play 50 games", "通算 50 局", "누적 50판");
            A("累计下满 100 盘", "Play 100 games", "通算 100 局", "누적 100판");
            A("累计提子 50 颗", "50 caps total", "通算50子", "누적 50점");
            A("对手一颗子都没提到", "Rival caps 0", "相手0子", "상대 0점");
            A("段位升到初段", "Promote to 1 dan", "初段に昇段", "초단으로 승급");
            A("木牌", "Wood", "木札", "나무");
            A("青铜", "Bronze", "青銅", "브론즈");
            A("白银", "Silver", "白銀", "실버");
            A("黄金", "Gold", "黄金", "골드");
            A("铂金", "Platinum", "白金", "플래티넘");
            A("钻石", "Diamond", "ダイヤ", "다이아");
            A("大师", "Master", "マスター", "마스터");
            A("王者", "King", "王者", "킹");
            A("首", "1st", "初", "첫");
            A("3连", "3W", "3連", "3연");
            A("5连", "5W", "5連", "5연");
            A("5档", "Lv5", "5級", "5급");
            A("8档", "Lv8", "8級", "8급");
            A("10档", "Lv10", "10級", "10급");
            A("10盘", "10G", "10局", "10판");
            A("50盘", "50G", "50局", "50판");
            A("100盘", "100G", "100局", "100판");
            A("50子", "50C", "50子", "50점");
            A("零封", "0!", "完封", "완봉");

            // ---------------- 打赏窗 ----------------
            A("请我喝一杯咖啡", "Buy me a coffee", "コーヒーをおごってください", "커피 한 잔 사주세요");
            A("这程序只有我一个人在写：AI 引擎、天梯、形象、特效、音效。\r\n全部功能免费开放，没有激活码，也不限档位和皮肤。\r\n下得开心时，转点 USDT / USDC 请我喝咖啡，金额随意。",
                "One person writes all of this: the AI engine, ladder, avatars, effects, sounds.\r\nEvery feature is free — no activation code, no level or skin limits.\r\nIf you enjoy it, send a little USDT / USDC. Any amount.",
                "このアプリは一人で作っています：AI エンジン、天梯、キャラ、演出、効果音。\r\n全機能無料、認証コードなし、段階や盤色の制限もありません。\r\n楽しめたら USDT / USDC でコーヒーをごちそうしてください。",
                "이 프로그램은 혼자 만듭니다: AI 엔진, 레더, 캐릭터, 효과, 사운드.\r\n모든 기능 무료, 인증 코드 없음, 단계·테마 제한 없음.\r\n재미있게 두셨다면 USDT / USDC로 커피 한 잔 부탁드립니다.");
            A("打赏方式：USDT / USDC", "Support: USDT / USDC", "支援：USDT / USDC", "후원: USDT / USDC");
            A("Ethereum、Arbitrum、BNB Chain 三条链通用，地址就下面这一个",
                "One address works on Ethereum, Arbitrum and BNB Chain",
                "Ethereum・Arbitrum・BNB Chain の 3 チェーン共通、住所は下の 1 つ",
                "Ethereum·Arbitrum·BNB Chain 세 체인 공통, 주소는 아래 하나");
            A("复制地址", "Copy", "コピー", "복사");
            A("已复制", "Copied", "コピー済み", "복사됨");
            A("只转 USDT 或 USDC，网络三选一：ERC20 / Arbitrum One / BNB Chain。\r\n币种选错、链选错，钱都找不回来。",
                "Send USDT or USDC only, and pick one of: ERC20 / Arbitrum One / BNB Chain.\r\nA wrong token or a wrong chain cannot be recovered.",
                "USDT か USDC のみ。ネットワークは ERC20 / Arbitrum One / BNB Chain から 1 つ。\r\n通貨やチェーンを間違えると取り戻せません。",
                "USDT 또는 USDC만, 네트워크는 ERC20 / Arbitrum One / BNB Chain 중 하나.\r\n코인이나 체인을 틀리면 되찾을 수 없습니다.");
            A("不捐也照样能下，全部功能一个不少 · 在 GitHub 上点个 Star 也是支持",
                "Free forever, donated or not · a GitHub star helps too",
                "寄付なしでも全機能使えます · GitHub の Star も励みになります",
                "후원 없이도 모든 기능 사용 · GitHub Star도 큰 힘이 됩니다");
            A("先不捐，去下棋", "Not now, let's play", "今はしない", "나중에, 대국하기");
            A("{0} 盘", "{0}", "{0} 局", "{0}판");
            A("{0} 档", "Lv {0}", "第{0}級", "{0}급");
            A("现在是 {0} 档 · 慢慢来", "Now level {0} · take it easy", "現在は第{0}級 · ゆっくり", "현재 {0}급 · 천천히");
        }
    }

    /// <summary>
    /// 会自己翻译的 Label：代码里照旧写中文，显示时自动换成当前语言；
    /// 切换语言后调用 Retranslate() 立即改过来。
    /// </summary>
    public class LangLabel : Label
    {
        private string zh;

        public override string Text
        {
            get { return base.Text; }
            set
            {
                zh = value;
                base.Text = Lang.T(value);
            }
        }

        /// <summary>按记住的中文原文重新翻译（切换语言时用）。</summary>
        public void Retranslate()
        {
            if (zh != null) base.Text = Lang.T(zh);
        }

        /// <summary>写入已经翻译好的文本（不再二次翻译，也不覆盖原文记忆）。</summary>
        public void SetRaw(string text)
        {
            zh = null;
            base.Text = text;
        }
    }
}
