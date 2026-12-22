# -*- coding: utf-8 -*-
"""生成全部短音效（22050Hz / 16bit / mono PCM），纯标准库，无依赖。
每个音峰值统一归一化到 0.86，避免忽大忽小。
连击 4 档用同一音色逐级升高音高；每个常用音多做 1~2 个微小变体防耳朵疲劳。
"""
import math, wave, struct, os, random

SR = 22050
OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "sound")


def envelope(n, attack=0.004, decay=6.0):
    a = max(1, int(attack * SR))
    e = [0.0] * n
    for i in range(n):
        if i < a:
            e[i] = i / float(a)
        else:
            t = (i - a) / float(SR)
            e[i] = math.exp(-decay * t)
    return e


def tone(freq, dur, amp=0.5, decay=5.0, harm=(1.0, 0.28, 0.10), vib=0.0, vibhz=5.5):
    n = int(dur * SR)
    buf = [0.0] * n
    e = envelope(n, 0.004, decay)
    for i in range(n):
        t = i / float(SR)
        v = 0.0
        for k, h in enumerate(harm, 1):
            f = freq * k
            if f > SR * 0.45:
                continue
            ph = 2 * math.pi * f * t
            if vib > 0:
                ph += vib * math.sin(2 * math.pi * vibhz * t)
            v += h * math.sin(ph)
        buf[i] = v * e[i] * amp
    return buf


def sweep(f0, f1, dur, amp=0.6, decay=3.0):
    n = int(dur * SR)
    buf = [0.0] * n
    e = envelope(n, 0.006, decay)
    ph = 0.0
    for i in range(n):
        p = i / float(n)
        f = f0 + (f1 - f0) * p
        ph += 2 * math.pi * f / SR
        buf[i] = math.sin(ph) * e[i] * amp
    return buf


def noise_click(dur, amp=0.5, decay=45.0):
    n = int(dur * SR)
    buf = [0.0] * n
    e = envelope(n, 0.001, decay)
    rnd = random.Random(7)
    for i in range(n):
        buf[i] = (rnd.random() * 2 - 1) * e[i] * amp
    return buf


def mix(*parts):
    """parts: (buf, delay_seconds)"""
    total = 0
    for b, d in parts:
        total = max(total, int(d * SR) + len(b))
    out = [0.0] * total
    for b, d in parts:
        off = int(d * SR)
        for i, v in enumerate(b):
            out[off + i] += v
    return out


def norm(buf, peak=0.86):
    m = max(1e-9, max(abs(x) for x in buf))
    k = peak / m
    return [x * k for x in buf]


def fade_edges(buf, ms_in=2.0, ms_out=18.0):
    a = int(SR * ms_in / 1000.0)
    b = int(SR * ms_out / 1000.0)
    n = len(buf)
    for i in range(min(a, n)):
        buf[i] *= i / float(a)
    for i in range(min(b, n)):
        buf[n - 1 - i] *= i / float(b)
    return buf


def save(name, buf, peak=0.86):
    buf = fade_edges(norm(buf, peak))
    path = os.path.join(OUT, name + ".wav")
    w = wave.open(path, "wb")
    w.setnchannels(1)
    w.setsampwidth(2)
    w.setframerate(SR)
    frames = bytearray()
    for v in buf:
        s = int(max(-1.0, min(1.0, v)) * 32767)
        frames += struct.pack("<h", s)
    w.writeframes(bytes(frames))
    w.close()
    return len(buf) / float(SR)


def stone(f1, f2):
    return mix((noise_click(0.05, 0.55, 55.0), 0.0),
               (tone(f1, 0.10, 0.55, 26.0, (1.0, 0.22, 0.06)), 0.0),
               (tone(f2, 0.07, 0.40, 30.0, (1.0, 0.15)), 0.0),
               (tone(f1 * 2.2, 0.035, 0.16, 60.0), 0.0))


def capture(f1):
    return mix((noise_click(0.05, 0.5, 50.0), 0.0),
               (tone(f1, 0.09, 0.45, 24.0), 0.0),
               (noise_click(0.05, 0.4, 50.0), 0.07),
               (tone(f1 * 1.5, 0.10, 0.35, 22.0), 0.07),
               (tone(f1 * 3.0, 0.30, 0.30, 9.0, (1.0, 0.2)), 0.13))


def combo(freq):
    return mix((tone(freq, 0.55, 0.55, 6.5, (1.0, 0.3, 0.14), 0.9, 6.0), 0.0),
               (tone(freq * 2, 0.35, 0.22, 10.0), 0.02),
               (noise_click(0.03, 0.12, 90.0), 0.0))


def main():
    if not os.path.isdir(OUT):
        os.makedirs(OUT)
    made = []

    made.append(("stone", save("stone", stone(1150, 330))))
    made.append(("stone_2", save("stone_2", stone(1280, 355))))
    made.append(("stone_3", save("stone_3", stone(1020, 300))))

    made.append(("capture", save("capture", capture(950))))
    made.append(("capture_2", save("capture_2", capture(1080))))

    # 连击：同一音色四级升高（C5 E5 G5 C6）
    for i, f in enumerate([523.25, 659.25, 783.99, 1046.5], 1):
        made.append(("combo%d" % i, save("combo%d" % i, combo(f), 0.9)))

    # 星星 +N：上滑叮
    star = mix((sweep(620, 1380, 0.34, 0.55, 3.2), 0.0),
               (tone(1568, 0.30, 0.22, 9.0, (1.0, 0.18)), 0.10))
    made.append(("star", save("star", star, 0.82)))

    # 升段：三音上行琶音 + 尾部亮音
    lv = mix((tone(523.25, 0.45, 0.45, 6.0, (1.0, 0.3, 0.12)), 0.00),
             (tone(659.25, 0.45, 0.45, 6.0, (1.0, 0.3, 0.12)), 0.10),
             (tone(783.99, 0.50, 0.45, 6.0, (1.0, 0.3, 0.12)), 0.20),
             (tone(1046.5, 0.90, 0.55, 3.6, (1.0, 0.35, 0.18), 1.1), 0.31),
             (noise_click(0.05, 0.18, 60.0), 0.30))
    made.append(("levelup", save("levelup", lv, 0.9)))

    # 徽章解锁：金属叮 + 短琶音
    bd = mix((tone(1567.98, 0.18, 0.45, 18.0, (1.0, 0.4, 0.2)), 0.0),
             (tone(2093.0, 0.35, 0.35, 10.0, (1.0, 0.3)), 0.06),
             (tone(2637.0, 0.30, 0.20, 12.0), 0.12),
             (tone(3136.0, 0.22, 0.12, 16.0), 0.17))
    made.append(("badge", save("badge", bd, 0.84)))

    # 胜利：四音上行 + 轻快小旋律
    win = mix((tone(523.25, 0.30, 0.45, 7.0, (1.0, 0.3, 0.12)), 0.00),
              (tone(659.25, 0.30, 0.45, 7.0, (1.0, 0.3, 0.12)), 0.10),
              (tone(783.99, 0.30, 0.45, 7.0, (1.0, 0.3, 0.12)), 0.20),
              (tone(1046.5, 0.45, 0.50, 5.0, (1.0, 0.35, 0.16)), 0.30),
              (tone(783.99, 0.22, 0.40, 9.0), 0.52),
              (tone(880.0, 0.22, 0.40, 9.0), 0.64),
              (tone(1046.5, 0.28, 0.45, 8.0), 0.76),
              (tone(1318.5, 0.95, 0.42, 3.4, (1.0, 0.3, 0.14), 1.0), 0.90),
              (tone(659.25, 0.95, 0.25, 3.4), 0.90))
    made.append(("win", save("win", win, 0.9)))

    win2 = mix((tone(587.33, 0.28, 0.45, 7.0), 0.00),
               (tone(698.46, 0.28, 0.45, 7.0), 0.10),
               (tone(880.0, 0.30, 0.48, 6.0), 0.20),
               (tone(1174.66, 0.45, 0.50, 5.0, (1.0, 0.35, 0.16)), 0.30),
               (tone(880.0, 0.22, 0.38, 9.0), 0.54),
               (tone(987.77, 0.22, 0.38, 9.0), 0.66),
               (tone(1174.66, 0.95, 0.42, 3.4, (1.0, 0.3, 0.14), 1.0), 0.78))
    made.append(("win_2", save("win_2", win2, 0.9)))

    # 失败：两音柔和下行（不做哇哇告示音）
    lose = mix((tone(392.0, 0.45, 0.34, 5.0, (1.0, 0.22, 0.06)), 0.00),
               (tone(311.13, 0.85, 0.32, 3.2, (1.0, 0.20, 0.05), 0.5), 0.22))
    made.append(("lose", save("lose", lose, 0.66)))

    lose2 = mix((tone(349.23, 0.45, 0.34, 5.0, (1.0, 0.22, 0.06)), 0.00),
                (tone(277.18, 0.85, 0.32, 3.2, (1.0, 0.20, 0.05), 0.5), 0.22))
    made.append(("lose_2", save("lose_2", lose2, 0.66)))

    # 护眼提醒：叮咚两声
    care = mix((tone(1318.5, 0.30, 0.35, 10.0, (1.0, 0.2)), 0.00),
               (tone(1046.5, 0.55, 0.33, 5.0, (1.0, 0.2)), 0.20))
    made.append(("care", save("care", care, 0.72)))

    # 按钮：极短一声
    made.append(("click", save("click", tone(1750, 0.035, 0.32, 95.0, (1.0, 0.2)), 0.55)))

    # 开局：轻快两音
    made.append(("start", save("start", mix((tone(783.99, 0.22, 0.4, 9.0), 0.0),
                                           (tone(1046.5, 0.40, 0.42, 6.0), 0.09)), 0.8)))

    # 悔棋：下滑
    made.append(("undo", save("undo", sweep(900, 420, 0.22, 0.4, 7.0), 0.7)))

    for n, d in made:
        print("%-10s %5.2fs" % (n, d))


if __name__ == "__main__":
    main()
