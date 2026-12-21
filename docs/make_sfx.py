# 효과음 생성. 실행: python docs/make_sfx.py
# coin.wav: 돈이 올라갈 때 음높이를 올려 가며 짧게 반복해 틀 "띠" 한 번 (밝은 두 음 + 빠른 감쇠).
import math, os, struct, wave

OUT = 'SkyCastle/Assets/03_Audio'
os.makedirs(OUT, exist_ok=True)
RATE = 44100


def tone(path, seconds, partials):
    n = int(RATE * seconds)
    with wave.open(path, 'wb') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        frames = bytearray()
        for i in range(n):
            t = i / RATE
            env = min(1, t / 0.004) * math.exp(-t * 28)
            v = sum(a * math.sin(2 * math.pi * f * t) for f, a in partials) * env
            frames += struct.pack('<h', int(max(-1, min(1, v * 0.5)) * 32767))
        w.writeframes(bytes(frames))


tone(f'{OUT}/coin.wav', 0.16, [(1318.5, 0.6), (1975.5, 0.4), (2637, 0.15)])
