using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace GoApp
{
    /// <summary>
    /// 背景音乐用 MCI 循环播放（独立声道），音效用 winmm PlaySound。
    /// 之前用 SoundPlayer 循环，只要播一次音效就会把音乐顶掉，所以改成两条独立通道。
    /// </summary>
    public static class Audio
    {
        private static string dir;
        private static string bgmPath;
        private static bool bgmOpened;
        private static bool musicOn = true;
        private static bool sfxOn = true;
        private static bool inited;
        private static Timer loopTimer;

        public static void Init()
        {
            if (inited) return;
            inited = true;
            try
            {
                dir = Path.Combine(Application.StartupPath, "sound");
                string f = Path.Combine(dir, "bgm.wav");
                if (File.Exists(f)) bgmPath = f;
            }
            catch { bgmPath = null; }
        }

        public static void StartMusic()
        {
            if (!musicOn || bgmPath == null) return;
            try
            {
                if (!bgmOpened)
                {
                    int r = Mci("open \"" + bgmPath + "\" type waveaudio alias gbm");
                    if (r != 0) { StartFallback(); return; }
                    bgmOpened = true;
                }
                Mci("play gbm from 0");
            }
            catch { StartFallback(); return; }

            if (loopTimer == null)
            {
                loopTimer = new Timer();
                loopTimer.Interval = 900;
                loopTimer.Tick += new EventHandler(delegate
                {
                    try
                    {
                        if (!musicOn || !bgmOpened) return;
                        string mode = MciQuery("status gbm mode");
                        if (mode != "playing") Mci("play gbm from 0");
                    }
                    catch { }
                });
            }
            loopTimer.Start();
        }

        public static void StopMusic()
        {
            try
            {
                if (loopTimer != null) loopTimer.Stop();
                if (bgmOpened) Mci("stop gbm");
                if (fallback != null) fallback.Stop();
            }
            catch { }
        }

        private static System.Media.SoundPlayer fallback;

        /// <summary>MCI 打不开时退回 SoundPlayer（音效会打断音乐，但至少有声）。</summary>
        private static void StartFallback()
        {
            try
            {
                if (fallback == null) fallback = new System.Media.SoundPlayer(bgmPath);
                fallback.PlayLooping();
            }
            catch { }
        }

        public static void SetMusic(bool on)
        {
            musicOn = on;
            if (on) StartMusic(); else StopMusic();
        }

        public static void SetSfx(bool on)
        {
            sfxOn = on;
        }

        private static readonly Random sfxRnd = new Random();

        /// <summary>播放音效。若存在 name_2.wav / name_3.wav 变体，随机挑一个，避免耳朵听腻。</summary>
        public static void Play(string name)
        {
            if (!sfxOn || dir == null) return;
            try
            {
                string p = Path.Combine(dir, name + ".wav");
                string v2 = Path.Combine(dir, name + "_2.wav");
                string v3 = Path.Combine(dir, name + "_3.wav");
                bool h2 = File.Exists(v2), h3 = File.Exists(v3);
                if (h2 || h3)
                {
                    int n = 1 + (h2 ? 1 : 0) + (h3 ? 1 : 0);
                    int pick = sfxRnd.Next(n);
                    if (pick == 1 && h2) p = v2;
                    else if (pick == 2 && h3) p = v3;
                }
                if (!File.Exists(p)) return;
                PlaySound(p, IntPtr.Zero, SND_FILENAME | SND_ASYNC | SND_NODEFAULT);
            }
            catch { }
        }

        private static int Mci(string cmd)
        {
            return mciSendString(cmd, null, 0, IntPtr.Zero);
        }

        private static string MciQuery(string cmd)
        {
            StringBuilder sb = new StringBuilder(64);
            int r = mciSendString(cmd, sb, sb.Capacity, IntPtr.Zero);
            return r == 0 ? sb.ToString().Trim().ToLowerInvariant() : "";
        }

        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        private static extern int mciSendString(string cmd, StringBuilder ret, int retLen, IntPtr hwnd);

        [DllImport("winmm.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool PlaySound(string pszSound, IntPtr hmod, uint fdwSound);

        private const uint SND_ASYNC = 0x0001;
        private const uint SND_NODEFAULT = 0x0002;
        private const uint SND_FILENAME = 0x00020000;
    }
}
