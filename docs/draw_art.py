# 슬라이드와 점프대 띠, 날갯짓 날개, 흩날리는 조각. 실행: uv run --with pillow python docs/draw_art.py
# 트랙 파츠와 점프대 카드, 동전은 draw_parts.py, 배경·기물·펀치 기계·강화 외관은 draw_world.py와 draw_stage.py, 펭귄은 draw_penguin.py가 그린다.
import json, math, random, os
from PIL import Image, ImageDraw
K = 3
INK, WHITE, TAN, AQUA = '#000000', '#fefefe', '#e3b066', '#b5eaf2'
MUSTARD, CORAL, YELLOW, NIGHT, DUSK = '#c88400', '#c4553a', '#f2c14e', '#23203a', '#6b5a86'
img = d = None
rnd = random.Random(3)

def spline(p, step=6):
    q = [p[0]] + p + [p[-1]]
    out = []
    for i in range(1, len(q)-2):
        a, b, c, e = q[i-1:i+3]
        n = max(2, int(math.dist(b, c)/step))
        for s in range(n):
            t = s/n
            out.append(tuple(0.5*(2*b[j]+(c[j]-a[j])*t+(2*a[j]-5*b[j]+4*c[j]-e[j])*t*t+(3*b[j]-a[j]-3*c[j]+e[j])*t**3) for j in (0, 1)))
    return out + [p[-1]]

def wobble(pts, amp=1.4):  # 손으로 그은 떨림
    f1, f2 = rnd.uniform(6, 9), rnd.uniform(6, 9)
    return [(x + amp*math.sin(i/f1), y + amp*math.sin(i/f2 + 2)) for i, (x, y) in enumerate(pts)]

def stroke(pts, w=6, color=INK):
    for i, (x, y) in enumerate(pts[:-1]):
        nx, ny = pts[i+1]
        r = w/2 * (1 + 0.12*math.sin(i/11))
        n = max(1, int(math.dist((x, y), (nx, ny))/1.5))
        for s in range(n+1):
            px, py = x+(nx-x)*s/n, y+(ny-y)*s/n
            d.ellipse([(px-r)*K, (py-r)*K, (px+r)*K, (py+r)*K], fill=color)

def fill(pts, color):
    d.polygon([(x*K, y*K) for x, y in pts], fill=color)

def shape(pts, color, w=6, smooth=True):
    closed = pts + pts[:1]
    if smooth:
        p = spline(closed)
    else:
        p = []
        for a, b in zip(closed, closed[1:]):
            n = max(2, int(math.dist(a, b)/6))
            p += [(a[0]+(b[0]-a[0])*s/n, a[1]+(b[1]-a[1])*s/n) for s in range(n+1)]
    p = wobble(p)
    fill(p, color)
    if w: stroke(p + p[:1], w)


OUT = os.environ.get('ART_OUT', 'SkyCastle/Assets/04_Art')
os.makedirs(OUT, exist_ok=True)

def begin(w, h, color=(0, 0, 0, 0)):
    global img, d
    img = Image.new('RGBA', (w*K, h*K), color)
    d = ImageDraw.Draw(img)

def save(name):
    img.resize((img.width//K, img.height//K), Image.LANCZOS).save(f'{OUT}/{name}.png')

# 슬라이드(얼음): 캔버스 1200x900(화면 x -6~6), 바닥선 y=880. 출발대 왼쪽 끝은 화면 왼쪽 벽(x=60)에 붙인다. 높이 단계마다 출발대가 높고 길어진다.
# 짙은 푸른 얼음 테두리 + 눈 덮개, 맑은 얼음 길, 면이 갈라진 흰 얼음 앞면, 고드름, 덩어리진 얼음 기둥.
FLOE = '#eef7fb'
ICE_RIM, ICE_LANE, ICE_FACE, ICE_POST = '#8cc4e0', '#7fdcf5', '#e3f4fb', '#c4e3f1'
MAX_LEVEL = 40  # 슬라이드 높이기 최대 레벨. 레벨마다 그림이 한 장씩 있어 올릴 때마다 바로 달라진다
paths = []
ICICLES = (((13, 84, 5), (8, 30, 24)), ((9, 40, 4), (14, 66, 5), (7, 22, 38)), ((11, 54, 20),), ((8, 28, 4), (12, 92, 33)))  # 무리마다 (반 너비, 길이, 다음 것까지의 거리)
for level in range(MAX_LEVEL + 1):
    stage = level * 5 / MAX_LEVEL  # 맨 위 단계는 예전 5단계와 같다
    deck = 880 - (300 + 90*stage)
    lip = (980, 730)
    x0 = lip[0] - (640 + 60*stage)
    span = lip[0] - x0
    path = [(60, deck), (max(x0+60, 160), deck), (x0+span*0.3, deck+(820-deck)*0.25), (x0+span*0.55, deck+(820-deck)*0.8),
            (x0+span*0.72, 825), (x0+span*0.87, 800), lip]
    rnd.seed(int(stage))
    top = spline(path)

    def band(a, b, color):
        u = wobble([(x, y+a) for x, y in top], 1); v = wobble([(x, y+b) for x, y in top], 1)
        fill(u + v[::-1], color); stroke(u); stroke(v); stroke([u[-1], v[-1]]); stroke([u[0], v[0]])

    def block_post(x, y):
        """덩어리진 얼음 기둥: 들쭉날쭉한 옆면과 금 하나."""
        pts, yy = [(x-13, y)], y
        while yy < 840:
            yy += rnd.randint(40, 70)
            pts.append((x-13 - rnd.randint(0, 6), min(yy, 880)))
        pts += [(x+13 + rnd.randint(0, 6), pts[-1][1])]
        for k in range(len(pts)-2, 0, -1):
            pts.append((x+13 + rnd.randint(0, 6), pts[k][1]))
        pts.append((x+13, y))
        shape(pts, ICE_POST, 5, smooth=False)
        stroke([(x-6, y+40), (x+4, y+48), (x+1, y+60)], 3)

    begin(1200, 900)
    n = 3 + int(stage)//2
    for i in range(n):
        x = 110 + i*(x0 + span*0.8 - 110)/(n - 1)
        y = min(top, key=lambda p: abs(p[0]-x))[1]
        block_post(x, y + 40)
    band(-46, 0, ICE_RIM)
    band(0, 26, ICE_LANE)
    pts = top[::-3]  # 테두리 위에 소복이 쌓인 눈: 위는 몽글몽글, 아래는 군데군데 흘러내린다. 끝에서부터 세어 점프대의 눈과 높이가 맞는다
    upper = [(x, y - 48 - 9*abs(math.sin(i*0.8))) for i, (x, y) in enumerate(pts)]
    lower = [(x, y - 42 + 7*abs(math.sin(1 - i*0.55))) for i, (x, y) in enumerate(pts)]
    fill(upper + lower[::-1], WHITE)
    stroke(upper, 5)
    stroke(lower, 3)
    for k, (x, y) in enumerate(top[10::22]):  # 얼음 금. 끝에는 점프대가 이어지므로 걸치지 않게 뺀다. 군데군데만 넣는다
        if x > lip[0] - 40 or k % 5 in (1, 2, 4): continue
        stroke([(x, y-38), (x+9, y-28), (x+2, y-18), (x+11, y-6)], 3)
    save(f'slide_back_{level}')
    begin(1200, 900)
    end = next(i for i, q in enumerate(top) if q[0] > lip[0] - 60)
    slope = lambda i: abs(top[i+1][1] - top[i-1][1]) / max(1, abs(top[i+1][0] - top[i-1][0]))
    i, k = 5, int(stage)
    while i < end:  # 고드름: 둘셋씩 몰려 달리고 큰 것 옆에 작은 것이 붙는다. 가파른 곳에는 얼지 않는다. 앞면이 뿌리를 덮는다
        for w, h, step in ICICLES[k % len(ICICLES)]:
            if i < end and slope(i) < .75:
                x, y = top[i]
                shape([(x-w, y+58), (x+w, y+58), (x+rnd.randint(-3, 3), y+66+h)], FLOE, 4.6, smooth=False)
            i += step
        k += 1
    band(26, 68, ICE_FACE)
    for i in range(16, end, 47):  # 얼음 면: 짧게 그은 자국
        x, y = top[i]
        if slope(i) < .4: stroke([(x, y+46), (x+24, y+46+24*(top[i+1][1]-top[i-1][1])/(top[i+1][0]-top[i-1][0]))], 3.6)
    save(f'slide_front_{level}')
    paths.append([(round(x), round(y+14)) for x, y in top[::6]] + [(lip[0], lip[1]+14)])
json.dump(paths, open(f'{OUT}/slide_paths.txt', 'w'))

FLOE = '#eef7fb'

# 점프대 띠: 슬라이드 본체와 같은 단면(눈 덮인 테두리 + 얼음 길 / 앞면 + 고드름)이 가로로 끝없이 이어지는 그림.
# 게임에서 RampRibbon이 점프대 곡선을 따라 휘어지게 입힌다. y=RC가 펭귄이 지나는 선이고, 높이는 슬라이드 band()와 맞춘다.
# 비탈에서는 세로로 눌려 선이 가늘어지므로 선을 조금 굵게 그린다.
rnd.seed(11)
RW, RH, RC = 512, 256, 90
def wave(y, amp=1.2, k=5):  # 양 끝이 이어지는 떨림
    return [(x, y + amp*math.sin(x/RW*2*math.pi*k) + amp*0.6*math.sin(x/RW*2*math.pi*(k*2+1)+1)) for x in range(-8, RW+9, 4)]
def ribbon(y0, y1, color):
    u, v = wave(y0), wave(y1)
    fill(u + v[::-1], color); stroke(u, 7); stroke(v, 7)
begin(RW, RH)
ribbon(RC-60, RC-14, ICE_RIM)
ribbon(RC-14, RC+12, ICE_LANE)
upper = [(x, RC-62-9*abs(math.sin(x/RW*math.pi*7))) for x in range(-8, RW+9, 4)]
lower = [(x, RC-56+7*abs(math.sin(x/RW*math.pi*9+1))) for x in range(-8, RW+9, 4)]
fill(upper + lower[::-1], WHITE); stroke(upper, 6); stroke(lower, 3)
for x in (96, 372):  # 얼음 금
    stroke([(x, RC-52), (x+9, RC-42), (x+2, RC-32), (x+11, RC-20)], 3)
save('ramp_back')
begin(RW, RH)
for x, w, h in [(34, 12, 78), (58, 7, 28), (150, 9, 46), (172, 6, 20), (300, 13, 90), (326, 8, 36), (344, 6, 20), (462, 10, 54)]:  # 고드름: 둘셋씩 몰려 달린다
    shape([(x-w, RC+44), (x+w, RC+44), (x+rnd.randint(-3, 3), RC+52+h)], FLOE, 5, smooth=False)
ribbon(RC+12, RC+54, ICE_FACE)  # 앞면이 고드름의 뿌리를 덮는다
for x, y in ((62, 32), (250, 38), (430, 30)):  # 짧게 그은 자국
    stroke([(x, RC+y), (x+24, RC+y+1)], 3.4)
save('ramp_front')
begin(12, 256)  # 끝 마감선. 그림 가운데가 펭귄이 지나는 선이다
stroke([(6, 128-62), (6, 128+54)], 6)
save('ramp_cap')

# 그림 한가운데를 (0, 0)으로 두고 그린다.
def gear(half):
    begin(half*2, half*2)
    return lambda pts: [(x+half, y+half) for x, y in pts]

# 날갯짓: 그림 한가운데가 어깨. 왼쪽(등 쪽)으로 뻗는다.
rnd.seed(51)
g = gear(130)
shape(g([(6,-16),(-34,-34),(-82,-30),(-122,-4),(-104,4),(-116,20),(-88,20),(-92,38),(-62,30),(-28,30),(6,16)]), INK, 6)
stroke(g([(-10,-12),(-48,-20),(-84,-14)]), 4, WHITE); stroke(g([(-12,12),(-44,16)]), 4, WHITE)
save('wing_penguin')

# 움직임 연출용(fx_*). 색은 게임에서 입히므로 흰 바탕 + 검은 선으로 그린다.
def fx(name, w, h, draw):
    begin(w, h); rnd.seed(5); draw(); save(f'fx_{name}')

def fx_line():
    shape([(6,14),(120,7),(250,12),(250,16),(120,21)], WHITE, 3, smooth=False)

def fx_feather():
    shape([(8,36),(30,12),(66,6),(92,10),(70,32),(38,42)], WHITE, 4)
    stroke(spline([(4,40),(34,28),(78,14)]), 3); stroke([(48,24),(52,34)], 3); stroke([(62,18),(68,28)], 3)

def fx_drop():
    shape([(28,6),(44,34),(40,52),(28,58),(16,52),(12,34)], WHITE, 4)

def fx_paper():
    shape([(8,10),(40,6),(46,28),(12,34)], WHITE, 4, smooth=False)

for name, w, h, draw in [('line', 256, 28, fx_line),
                         ('feather', 100, 48, fx_feather), ('drop', 56, 64, fx_drop), ('paper', 54, 42, fx_paper)]:
    fx(name, w, h, draw)
