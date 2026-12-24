# 배경음악 생성. 실행: uv run --with numpy python docs/make_bgm.py
# 16마디(32초)를 끝없이 이어 튼다. 끝에서 넘친 울림을 앞에 더해 이음매가 들리지 않는다.
import os, wave
import numpy as np

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', os.environ.get('SFX_OUT', 'SkyCastle/Assets/03_Audio'))
RATE, BPM = 32000, 120
STEP = 60 / BPM / 2  # 8분음표
BARS = 16
N = int(RATE * STEP * 8 * BARS)
mix = np.zeros(N + RATE * 3)
rng = np.random.default_rng(7)
NOTE = {n: i for i, n in enumerate('C C# D D# E F F# G G# A A# B'.split())}


def hz(name):
    return 440 * 2 ** ((NOTE[name[:-1]] + 12 * (int(name[-1]) + 1) - 69) / 12)


def add(step, sound, volume):
    at = int(step * STEP * RATE)
    mix[at:at + len(sound)] += sound * volume


def pluck(f, seconds=1.2, soft=0.5):
    """우쿨렐레 줄 튕기는 소리(카플러스-스트롱)."""
    n = int(RATE / f)
    line = rng.uniform(-1, 1, n)
    for _ in range(3):
        line = (line + np.roll(line, 1)) / 2
    out = np.empty(int(RATE * seconds))
    for start in range(0, len(out), n):
        chunk = line[:len(out) - start]
        out[start:start + len(chunk)] = chunk
        line = 0.996 * ((1 - soft) * line + soft * np.roll(line, 1))
    return out * np.linspace(1, 0, len(out)) ** 0.5


def bell(f, seconds=0.9):
    """멜로디: 장난감 실로폰."""
    t = np.arange(int(RATE * seconds)) / RATE
    return (np.sin(2 * np.pi * f * t) * np.exp(-t * 5) + 0.35 * np.sin(2 * np.pi * f * 3.98 * t) * np.exp(-t * 14)) * np.minimum(1, t / 0.003)


def whistle(f, seconds):
    t = np.arange(int(RATE * seconds)) / RATE
    vibrato = 0.006 * np.sin(2 * np.pi * 5.5 * t) * np.minimum(1, t * 4)
    env = np.minimum(1, t / 0.04) * np.minimum(1, (seconds - t) / 0.06)
    return np.sin(2 * np.pi * f * np.cumsum(1 + vibrato) / RATE) * env


def bass(f, seconds=0.42):
    t = np.arange(int(RATE * seconds)) / RATE
    return (np.sin(2 * np.pi * f * t) + 0.3 * np.sin(4 * np.pi * f * t)) * np.exp(-t * 5) * np.minimum(1, t / 0.005)


def kick():
    t = np.arange(int(RATE * 0.2)) / RATE
    return np.sin(2 * np.pi * (50 * t + 5 * (1 - np.exp(-t * 30)))) * np.exp(-t * 18)


def shaker(length):
    t = np.arange(int(RATE * length)) / RATE
    noise = np.diff(rng.uniform(-1, 1, len(t) + 1))
    return noise * np.exp(-t * 38) * np.minimum(1, t / 0.008)


CHORDS = {'C': ('C2', 'G2', 'C4 E4 G4 C5'), 'G': ('G1', 'D2', 'B3 D4 G4 B4'), 'Am': ('A1', 'E2', 'C4 E4 A4 C5'),
          'F': ('F1', 'C2', 'C4 F4 A4 C5'), 'Em': ('E1', 'B1', 'B3 E4 G4 B4')}
SONG = 'C G Am F C G F G F G Em Am F G C C'.split()
# 한 칸이 8분음표. '-'는 앞 음을 잇고 '.'은 쉰다.
TUNE = ('E5 . G5 E5 . C5 D5 .|D5 . B4 D5 . G5 . .|E5 . A5 G5 . E5 C5 .|A4 C5 F5 E5 D5 C5 . .|'
        'E5 . G5 E5 . C5 D5 .|D5 . B4 D5 . G5 A5 B5|C6 . A5 F5 . A5 G5 .|G5 F5 E5 D5 B4 . . .').split('|')
LEAD = ('A5 - - G5 F5 - E5 -|D5 - - E5 G5 - - .|B4 - - D5 G5 - E5 -|C5 - - B4 A4 - - .|'
        'A5 - - G5 F5 - A5 -|B5 - - A5 G5 - D5 -|C6 - - - G5 - E5 -|C5 - - . . . . .').split('|')

for bar, name in enumerate(SONG):
    at = bar * 8
    low, fifth, tones = CHORDS[name]
    for step, f in ((0, low), (3, low), (4, fifth), (6, fifth)):
        add(at + step, bass(hz(f) * 2), 0.34)
    for step, accent in ((0, 1), (2, 0.7), (3, 0.6), (5, 0.8), (6, 0.7), (7, 0.55)):  # 우쿨렐레 스트로크
        for k, f in enumerate(tones.split()[::1 if step % 2 == 0 else -1]):
            add(at + step + k * 0.05, pluck(hz(f)), 0.13 * accent)
    for step in (0, 4):
        add(at + step, kick(), 0.4)
    for step in range(8):
        add(at + step, shaker(0.12), 0.1 if step % 2 else 0.05)

for bar, line in enumerate(TUNE):
    for step, f in enumerate(line.split()):
        if f != '.':
            add(bar * 8 + step, bell(hz(f)), 0.24)
for bar, line in enumerate(LEAD):
    cells = line.split()
    for step, f in enumerate(cells):
        if f in '.-':
            continue
        hold = 1
        while step + hold < 8 and cells[step + hold] == '-':
            hold += 1
        add((bar + 8) * 8 + step, whistle(hz(f), hold * STEP * 0.95), 0.13)
        add((bar + 8) * 8 + step, bell(hz(f)), 0.1)

mix[:RATE * 3] += mix[N:]  # 넘친 울림을 앞으로
loop = np.tanh(mix[:N] * 1.1)
loop = (loop / np.abs(loop).max() * 0.8 * 32767).astype('<i2')
with wave.open(os.path.join(OUT, 'bgm.wav'), 'wb') as w:
    w.setnchannels(1)
    w.setsampwidth(2)
    w.setframerate(RATE)
    w.writeframes(loop.tobytes())
