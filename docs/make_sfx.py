# 효과음 생성. 실행: python docs/make_sfx.py
# coin.wav: 돈이 올라갈 때 음높이를 올려 가며 짧게 반복해 틀 "띠" 한 번 (밝은 두 음 + 빠른 감쇠).
import math, os, random, struct, wave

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


def sweep(path, seconds, pitch, volume, noise=0.0):
    """음높이 pitch(t)와 크기 volume(t)가 변하는 소리. noise는 바람 소리를 섞는 비율."""
    rnd = random.Random(1)
    n = int(RATE * seconds)
    frames, phase, wind = bytearray(), 0.0, 0.0
    for i in range(n):
        t = i / RATE
        phase += 2 * math.pi * pitch(t) / RATE
        wind += (rnd.uniform(-1, 1) - wind) * 0.18
        v = (1 - noise) * (math.sin(phase) + 0.35 * math.sin(2 * phase)) / 1.35 + noise * wind * 2.2
        fade = min(1, t / 0.005, (seconds - t) / 0.03)
        frames += struct.pack('<h', int(max(-1, min(1, v * volume(t) * fade * 0.6)) * 32767))
    with wave.open(path, 'wb') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(bytes(frames))


# 트랙 파츠: 스프링 "띠용", 가속 고리 "슈웅", 회전 문 "휘리릭"
sweep(f'{OUT}/part_spring.wav', 0.7, lambda t: 260 + 260 * min(1, t * 6) + 90 * math.exp(-t * 3) * math.sin(2 * math.pi * 13 * t), lambda t: math.exp(-t * 4))
sweep(f'{OUT}/part_speed.wav', 0.45, lambda t: 300 + 1500 * t, lambda t: math.sin(math.pi * min(1, t / 0.45)), 0.75)
sweep(f'{OUT}/part_spin.wav', 0.7, lambda t: 620 + 260 * math.sin(2 * math.pi * 9 * t), lambda t: 0.8 * math.exp(-t * 2.5), 0.25)
# 날갯짓 "퍼덕", 루프 성공 "휘이익", 실패 "뚜우웅", 기물에 꽂힘 "짜잔", 밥 "냠냠"
sweep(f'{OUT}/flap.wav', 0.16, lambda t: 420 - 1600 * t, lambda t: 0.8 * math.exp(-t * 14), 0.7)
sweep(f'{OUT}/loop.wav', 0.6, lambda t: 380 + 900 * math.sin(math.pi * t / 0.6), lambda t: 0.8 * math.sin(math.pi * t / 0.6), 0.35)
sweep(f'{OUT}/loop_fail.wav', 0.7, lambda t: 420 * math.exp(-t * 2.2), lambda t: 0.9 * math.exp(-t * 2))
sweep(f'{OUT}/landmark.wav', 0.75, lambda t: [523, 659, 784, 1047][min(3, int(t / 0.09))], lambda t: 0.8 * math.exp(-max(0, t - 0.27) * 5))
sweep(f'{OUT}/meal.wav', 0.4, lambda t: 300 + 220 * abs(math.sin(math.pi * t / 0.2)), lambda t: 0.9 * abs(math.sin(math.pi * t / 0.2)))
