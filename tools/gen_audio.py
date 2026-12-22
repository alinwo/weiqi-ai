# -*- coding: utf-8 -*-
"""生成围棋程序用的背景音乐与音效（纯合成，无版权问题）。"""
import math, random, wave, os, struct

FS = 22050
random.seed(20261220)

def write_wav(path, samples):
    with wave.open(path, 'wb') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(FS)
        frames = bytearray()
        for s in samples:
            v = int(max(-1.0, min(1.0, s)) * 32000)
            frames += struct.pack('<h', v)
        w.writeframes(bytes(frames))

def pluck(freq, dur, decay=0.9965, bright=1.0, gain=1.0):
    """Karplus-Strong 拨弦，接近古筝/吉他手感。"""
    n = max(2, int(FS / freq))
    buf = [random.uniform(-1, 1) * bright for _ in range(n)]
    out = []
    idx = 0
    total = int(dur * FS)
    for i in range(total):
        v = buf[idx]
        nxt = buf[(idx + 1) % n]
        buf[idx] = decay * 0.5 * (v + nxt)
        # 起音 3ms 淡入，避免爆音
        env = min(1.0, i / (0.003 * FS))
        out.append(v * env * gain)
        idx = (idx + 1) % n
    return out

def bell(freq, dur, gain=1.0, index=2.4):
    out = []
    total = int(dur * FS)
    for i in range(total):
        t = i / FS
        mod = index * math.sin(2 * math.pi * 2.01 * freq * t)
        v = math.sin(2 * math.pi * freq * t + mod)
        env = math.exp(-2.6 * t) * min(1.0, t / 0.004)
        out.append(v * env * gain)
    return out

def pad(freqs, dur, gain=1.0, attack=2.0, release=2.5):
    total = int(dur * FS)
    out = [0.0] * total
    for f in freqs:
        for i in range(total):
            t = i / FS
            a = min(1.0, t / attack)
            r = 1.0 if (dur - t) > release else max(0.0, (dur - t) / release)
            trem = 1.0 + 0.06 * math.sin(2 * math.pi * 0.23 * t + f)
            v = math.sin(2 * math.pi * f * t) + 0.35 * math.sin(2 * math.pi * 2 * f * t + 0.7) \
                + 0.12 * math.sin(2 * math.pi * 3 * f * t + 1.9)
            out[i] += v * a * r * trem * gain
    return [x / max(1.0, len(freqs)) for x in out]

def mix_into(base, src, offset_sec, gain=1.0):
    start = int(offset_sec * FS)
    for i, v in enumerate(src):
        j = start + i
        if 0 <= j < len(base):
            base[j] += v * gain

def reverb(samples, taps=((0.115, 0.30), (0.237, 0.18), (0.389, 0.10))):
    out = list(samples)
    for delay, g in taps:
        d = int(delay * FS)
        for i in range(len(samples)):
            j = i + d
            if j < len(out):
                out[j] += samples[i] * g
    return out

def normalize(samples, peak=0.85):
    m = max(1e-9, max(abs(x) for x in samples))
    k = peak / m
    return [x * k for x in samples]


def soft_limit(samples, drive=1.3):
    """软限幅：把较响的瞬态压成柔和饱和，避免削波发破。"""
    k = math.tanh(drive)
    return [math.tanh(drive * x) / k for x in samples]

# ---------------- 背景音乐：D 宫五声音阶，缓慢、安静 ----------------
def make_bgm():
    bpm = 54.0
    beat = 60.0 / bpm
    bars = 10
    dur = bars * 4 * beat          # 10 小节，约 44 秒
    track = [0.0] * int((dur + 4) * FS)

    D3, E3, Fs3, A3, B3 = 146.83, 164.81, 185.00, 220.00, 246.94
    D4, E4, Fs4, A4, B4 = 293.66, 329.63, 369.99, 440.00, 493.88
    D5, E5, Fs5, A5, B5 = 587.33, 659.25, 739.99, 880.00, 987.77

    # 和声垫：D - Bm - G - A，每两小节换一次
    chords = [
        ([D3, A3, D4, Fs4], 8 * beat),
        ([B3, Fs4, B4, D5], 8 * beat),
        ([185.00 * 1.0, D4, 196.00 * 2, B4], 8 * beat),
        ([A3, E4, A4, 440.0], 8 * beat),
        ([D3, A3, D4, Fs4, A4], 8 * beat),
    ]
    t = 0.0
    for freqs, length in chords:
        p = pad([f / 2 for f in freqs], length + 1.2, gain=0.32, attack=1.6, release=2.0)
        mix_into(track, p, t)
        t += length
        if t > dur:
            break

    # 主旋律：稀疏的五声音阶拨弦
    melody_pool = [D4, E4, Fs4, A4, B4, D5, E5, Fs5, A5]
    weights = [6, 4, 5, 7, 3, 8, 4, 5, 2]
    pos = 1.0
    while pos < dur - 1.0:
        n = random.choices(melody_pool, weights)[0]
        dur_note = random.choice([1.6, 2.2, 2.8])
        gain = random.uniform(0.26, 0.42)
        mix_into(track, pluck(n, dur_note, decay=0.9968, gain=gain), pos)
        # 偶尔叠一个低八度衬托
        if random.random() < 0.35:
            mix_into(track, pluck(n / 2, dur_note * 1.1, decay=0.9972, gain=gain * 0.5), pos + 0.02)
        pos += random.choice([1.0 * beat, 1.5 * beat, 2.0 * beat, 2.5 * beat])

    # 每小节一个很轻的低音
    for b in range(bars):
        root = [D3, B3, D3, A3, D3][b % 5]
        mix_into(track, pluck(root, 3.0, decay=0.9985, gain=0.18), b * 4 * beat)

    track = reverb(track)
    track = normalize(soft_limit(track), 0.46)
    # 结尾淡出，保证循环接缝平顺
    fade = int(1.2 * FS)
    for i in range(fade):
        track[len(track) - fade + i] *= (1.0 - i / fade)
    return track[:int(dur * FS)]

# ---------------- 音效 ----------------
def sfx_stone():
    dur = 0.16
    total = int(dur * FS)
    out = [0.0] * total
    for i in range(total):
        t = i / FS
        noise = random.uniform(-1, 1) * math.exp(-t * 260) * 0.5
        thud = math.sin(2 * math.pi * 118 * t) * math.exp(-t * 45) * 0.55
        tick = math.sin(2 * math.pi * 1750 * t) * math.exp(-t * 420) * 0.35
        out[i] = noise + thud + tick
    return normalize(soft_limit(out), 0.97)

def sfx_capture():
    out = [0.0] * int(0.7 * FS)
    mix_into(out, pluck(587.33, 0.5, gain=0.9), 0.0)
    mix_into(out, pluck(880.0, 0.55, gain=0.7), 0.09)
    mix_into(out, pluck(1174.7, 0.45, gain=0.4), 0.18)
    out = reverb(out, taps=((0.06, 0.25),))
    return normalize(soft_limit(out), 0.95)

def sfx_click():
    total = int(0.11 * FS)
    out = []
    for i in range(total):
        t = i / FS
        v = (math.sin(2 * math.pi * 2300 * t) * math.exp(-t * 330) * 0.9
             + math.sin(2 * math.pi * 640 * t) * math.exp(-t * 520) * 0.45)
        out.append(v)
    return normalize(soft_limit(out), 0.94)

def sfx_undo():
    total = int(0.5 * FS)
    out = []
    for i in range(total):
        t = i / FS
        f = 900 * math.exp(-t * 3.2) + 180
        v = math.sin(2 * math.pi * f * t) * math.exp(-t * 4.0) * 0.4
        out.append(v + random.uniform(-1, 1) * math.exp(-t * 30) * 0.05)
    return normalize(soft_limit(out), 0.92)

def sfx_start():
    out = [0.0] * int(1.5 * FS)
    mix_into(out, bell(587.33, 1.2, gain=0.8), 0.0)
    mix_into(out, bell(880.0, 1.2, gain=0.6), 0.10)
    mix_into(out, bell(1174.66, 1.0, gain=0.35), 0.22)
    out = reverb(out)
    return normalize(soft_limit(out), 0.93)

def sfx_win():
    out = [0.0] * int(2.0 * FS)
    notes = [293.66, 369.99, 440.00, 587.33, 739.99]
    for i, f in enumerate(notes):
        mix_into(out, bell(f, 1.6, gain=0.75), i * 0.13)
    out = reverb(out)
    return normalize(soft_limit(out), 0.95)

def sfx_lose():
    out = [0.0] * int(2.2 * FS)
    notes = [440.00, 369.99, 293.66, 220.00]
    for i, f in enumerate(notes):
        mix_into(out, bell(f, 1.8, gain=0.6, index=1.6), i * 0.22)
    out = reverb(out)
    return normalize(soft_limit(out), 0.9)

def main():
    out_dir = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'sound')
    out_dir = os.path.abspath(out_dir)
    os.makedirs(out_dir, exist_ok=True)
    jobs = [
        ('bgm.wav', make_bgm()),
        ('stone.wav', sfx_stone()),
        ('capture.wav', sfx_capture()),
        ('click.wav', sfx_click()),
        ('undo.wav', sfx_undo()),
        ('start.wav', sfx_start()),
        ('win.wav', sfx_win()),
        ('lose.wav', sfx_lose()),
    ]
    for name, data in jobs:
        p = os.path.join(out_dir, name)
        write_wav(p, data)
        print('%-12s %6.1f KB  %5.1f s' % (name, os.path.getsize(p) / 1024.0, len(data) / FS))

if __name__ == '__main__':
    main()
