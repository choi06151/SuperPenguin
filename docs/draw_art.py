# 게임용 그림 생성. 실행: uv run --with pillow python docs/draw_art.py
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


OUT = 'SkyCastle/Assets/04_Art'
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
        """덩어리진 얼음 기둥: 들쭉날쭉한 옆면과 흰 하이라이트."""
        pts, yy = [(x-13, y)], y
        while yy < 840:
            yy += rnd.randint(40, 70)
            pts.append((x-13 - rnd.randint(0, 6), min(yy, 880)))
        pts += [(x+13 + rnd.randint(0, 6), pts[-1][1])]
        for k in range(len(pts)-2, 0, -1):
            pts.append((x+13 + rnd.randint(0, 6), pts[k][1]))
        pts.append((x+13, y))
        shape(pts, ICE_POST, 5, smooth=False)
        stroke([(x-4, y+14), (x-4, y+70)], 4, WHITE)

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
    for x, y in top[10::22]:  # 얼음 금. 끝에는 점프대가 이어지므로 걸치지 않게 뺀다
        if x > lip[0] - 40: continue
        stroke([(x, y-38), (x+9, y-28), (x+2, y-18), (x+11, y-6)], 3)
    save(f'slide_back_{level}')
    begin(1200, 900)
    band(26, 68, ICE_FACE)
    for x, y in top[20::46]:  # 얼음 면: 비스듬한 반짝임
        if x > lip[0] - 80: continue
        stroke([(x, y+36), (x+26, y+58)], 6, WHITE)
        stroke([(x+34, y+34), (x+48, y+46)], 4, ICE_LANE)
    for x, y in top[6::15]:  # 고드름
        h = rnd.randint(30, 80)
        shape([(x-11, y+66), (x+11, y+66), (x+rnd.randint(-3, 3), y+66+h)], FLOE, 4, smooth=False)
    save(f'slide_front_{level}')
    paths.append([(round(x), round(y+14)) for x, y in top[::6]] + [(lip[0], lip[1]+14)])
json.dump(paths, open(f'{OUT}/slide_paths.txt', 'w'))

# 북극: 왼쪽은 눈 덮인 땅, 오른쪽은 빙산이 떠 있는 차가운 바다. 경계는 갈라진 얼음 가장자리.
SNOW, DRIFT, SEA, FLOE, FLOE_SHADE = '#f4f8fb', '#d8e9f2', '#8cc7de', '#eef7fb', '#bcdcea'

def iceberg(x, y, s=1.0):
    """수면 위로 솟은 빙산. (x, y)는 물에 닿는 가운데 아래."""
    pts = [(-80, 0), (-62, -34), (-40, -30), (-18, -92), (4, -58), (26, -118), (52, -62), (74, -48), (88, 0)]
    shape([(x+a*s, y+b*s) for a, b in pts], FLOE, 5, smooth=False)
    shade = [(26, -118), (52, -62), (74, -48), (88, 0), (20, 0), (30, -60)]
    fill([(x+a*s, y+b*s) for a, b in shade], FLOE_SHADE)
    stroke([(x+26*s, y-118*s), (x+30*s, y-60*s), (x+20*s, y)], 4)
    stroke([(x-80*s, y), (x+88*s, y)], 5)

def floe(x, y, w=150):
    """수면에 떠 있는 납작한 얼음 조각."""
    shape([(x, y), (x+w*0.15, y-16), (x+w*0.8, y-18), (x+w, y), (x+w*0.7, y+16), (x+w*0.2, y+14)], FLOE, 5, smooth=False)

def snow_marks(points):
    for x, y in points:
        stroke([(x, y), (x+22, y-2)], 4)
        stroke([(x+8, y+14), (x+26, y+13)], 3)

rnd.seed(1)
begin(1400, 900)
edge = [(760, 30), (738, 110), (776, 190), (736, 290), (772, 400), (740, 510), (776, 620), (742, 740), (772, 930)]
shape(edge + [(1430, 930), (1430, 22)], SEA, smooth=False)
shape([(-30, 20), (400, 8)] + edge + [(-30, 930)], SNOW, smooth=False)
fill([(60, 560), (200, 520), (380, 540), (520, 600), (330, 660), (120, 650)], DRIFT)
fill([(420, 120), (560, 100), (650, 150), (520, 190)], DRIFT)
snow_marks([(90, 130), (170, 310), (430, 230), (330, 430), (600, 340), (240, 740), (560, 780)])
for x, y in [(840, 120), (1050, 230), (900, 380), (1210, 470)]:
    stroke(wobble(spline([(x, y), (x+22, y-10), (x+44, y), (x+66, y-10), (x+88, y)])), 5, WHITE)
iceberg(1190, 330, 0.9)
floe(830, 540)
floe(1100, 700, 190)
save('ground')

# 바다 타일: 가로로 이어 붙여도 티가 안 난다. 카메라가 앞으로 가면 땅이 흘러가는 연출에 쓴다.
rnd.seed(2)
begin(1200, 900)
fill([(0, 30), (1200, 30), (1200, 930), (0, 930)], SEA)
stroke([(x, 30 + 5*math.sin(x/1200*2*math.pi*3)) for x in range(-10, 1211, 10)], 6)
for x, y in [(80, 110), (520, 130), (860, 210), (180, 470), (640, 540), (960, 650), (420, 780), (1040, 820)]:
    stroke(wobble(spline([(x, y), (x+22, y-10), (x+44, y), (x+66, y-10), (x+88, y)])), 5, WHITE)
iceberg(300, 330, 1.0)
iceberg(840, 560, 0.8)
iceberg(560, 800, 0.7)
floe(80, 620)
floe(900, 190, 130)
save('water')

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
for x in (70, 205, 330, 450):  # 얼음 금
    stroke([(x, RC-52), (x+9, RC-42), (x+2, RC-32), (x+11, RC-20)], 3)
save('ramp_back')
begin(RW, RH)
ribbon(RC+12, RC+54, ICE_FACE)
for x in (110, 300, 440):  # 비스듬한 반짝임
    stroke([(x, RC+22), (x+26, RC+44)], 6, WHITE); stroke([(x+34, RC+20), (x+48, RC+32)], 4, ICE_LANE)
for x, h in [(40, 48), (128, 74), (222, 36), (318, 62), (398, 30), (476, 54)]:  # 고드름
    shape([(x-11, RC+52), (x+11, RC+52), (x+rnd.randint(-3, 3), RC+52+h)], FLOE, 4, smooth=False)
save('ramp_front')
begin(12, 256)  # 끝 마감선. 그림 가운데가 펭귄이 지나는 선이다
stroke([(6, 128-62), (6, 128+54)], 6)
save('ramp_cap')

# 목록 카드 그림: 같은 판을 눕힌 모양. 게임에서 카드마다 경사각만큼 돌려서 쓴다. 화살표가 나가는 방향이다.
begin(100, 100)
cx, cy, half = 50, 62, 40
for y0, y1, color in [(-15, -3, ICE_RIM), (-3, 4, ICE_LANE), (4, 14, ICE_FACE)]:
    fill([(cx-half, cy+y0), (cx+half, cy+y0), (cx+half, cy+y1), (cx-half, cy+y1)], color)
    stroke([(cx-half, cy+y0), (cx+half, cy+y0)], 4); stroke([(cx-half, cy+y1), (cx+half, cy+y1)], 4)
stroke([(cx-half, cy-15), (cx-half, cy+14)], 4); stroke([(cx+half, cy-15), (cx+half, cy+14)], 4)
stroke([(cx-22, cy-30), (cx+22, cy-30)], 5, CORAL)
stroke([(cx+22, cy-30), (cx+11, cy-38)], 5, CORAL); stroke([(cx+22, cy-30), (cx+11, cy-22)], 5, CORAL)
save('shape_flat')

begin(240, 120)
shape([(120+a, 70+b) for a, b in [(-95,18),(-70,-14),(-38,-10),(-10,-42),(34,-34),(48,-8),(82,-14),(100,18),(0,24)]], WHITE, 5)
save('cloud')
begin(48, 48)
stroke([(8, 24), (40, 24)], 6, WHITE); stroke([(24, 8), (24, 40)], 6, WHITE)
save('star')
begin(260, 180)
shape([(130,30),(190,55),(200,115),(145,150),(88,120),(80,65)], CORAL)
stroke(wobble(spline([(40,115),(80,135),(150,105),(225,60),(235,35),(200,40)])), 6)
save('planet')
begin(80, 100)
shape([(40,10),(68,62),(40,88),(12,62)], AQUA, 5)
save('splash')

# 펀치 기계(출발대 맨 왼쪽): 몸통과 주먹을 따로 그린다. 주먹은 몸통 오른쪽 구멍에서 나와 펭귄을 친다.
# 펀치 강화 5레벨마다 한 단계(0~8). 앞 단계 장식은 대부분 남고 새 장식이 붙는다. 바늘(punch_needle)은 레벨마다 돌아가므로 따로 그린다.
STEEL, STEEL_DARK, GOLD = '#b9c6cf', '#8797a3', '#ffd84d'

def ring(x, y, r, color, w=5):
    d.ellipse([(x-r)*K, (y-r)*K, (x+r)*K, (y+r)*K], fill=color)
    if w: stroke([(x+math.cos(math.radians(a))*r, y+math.sin(math.radians(a))*r) for a in range(0, 361, 10)], w)

def star_shape(x, y, r, color, w=5):
    shape([(x+math.sin(math.pi*i/5)*(r if i % 2 == 0 else r*0.45), y-math.cos(math.pi*i/5)*(r if i % 2 == 0 else r*0.45)) for i in range(10)], color, w, smooth=False)

def bolt_shape(x, y, s, color, w=5):
    shape([(x+a*s, y+b*s) for a, b in [(4,-20),(-12,4),(-2,4),(-6,20),(12,-5),(2,-5)]], color, w, smooth=False)

BODY = [YELLOW, YELLOW, YELLOW, '#e88f3c', STEEL, STEEL, '#7fb7d6', DUSK, GOLD]
ROOF = [MUSTARD, MUSTARD, MUSTARD, CORAL, STEEL_DARK, STEEL_DARK, '#4f86ab', NIGHT, '#e0a020']
for n in range(9):
    rnd.seed(21)
    begin(190, 330)  # 바닥(y 326)과 가로 가운데는 모든 단계가 같다. 위로만 자란다
    X, Y = 20, 120
    m = lambda pts: [(x+X, y+Y) for x, y in pts]
    if n >= 2:  # 굴뚝과 연기
        shape(m([(22,-34),(50,-34),(50,26),(22,26)]), STEEL_DARK, 5, smooth=False)
        shape(m([(16,-44),(56,-44),(56,-30),(16,-30)]), CORAL, 5, smooth=False)
        shape(m([(28,-52),(12,-66),(24,-84),(46,-88),(62,-72),(50,-54)]), WHITE, 5)
    if n >= 6:  # 전기 코일
        for k in range(3):
            shape(m([(84,14-k*18),(126,14-k*18),(126,26-k*18),(84,26-k*18)]), '#e88f3c', 4, smooth=False)
        ring(105+X, -38+Y, 17, AQUA)
        bolt_shape(105+X, -78+Y, 1.2, GOLD, 4)
    shape(m([(14,24),(136,22),(140,190),(10,192)]), BODY[n], 6, smooth=False)
    shape(m([(14,24),(136,22),(138,52),(12,54)]), ROOF[n], 5, smooth=False)  # 윗면 그늘
    if n >= 5:  # 경고 줄무늬
        for k in range(4):
            fill(m([(16+k*32,172),(32+k*32,172),(24+k*32,188),(12+k*32,188)]), INK)
    shape(m([(4,190),(146,188),(148,206),(4,206)]), NIGHT, 5, smooth=False)  # 받침
    shape(m([(96,92),(146,92),(146,142),(96,142)]), NIGHT, 5, smooth=False)  # 주먹 나오는 구멍
    if n == 7:  # 불꽃 무늬
        shape(m([(16,170),(20,140),(34,154),(44,126),(58,152),(72,134),(84,170)]), CORAL, 4)
        shape(m([(30,170),(36,158),(46,146),(54,160),(64,170)]), GOLD, 0)
    elif n == 8:
        star_shape(46+X, 148+Y, 20, CORAL, 4)
    else:
        for k in range(3):  # 환기구
            stroke(m([(26, 130+k*14), (74, 130+k*14)]), 5)
    ring(59+X, 87+Y, 25, WHITE)  # 계기판
    for a in range(-120, 121, 40):
        r = math.radians(a)
        stroke([(59+X+math.sin(r)*18, 87+Y-math.cos(r)*18), (59+X+math.sin(r)*21, 87+Y-math.cos(r)*21)], 2)
    shape(m([(110,30),(132,30),(132,46),(110,46)]), GOLD if n in (3, 7) else CORAL, 4, smooth=False)
    if n >= 1:  # 볼트
        for bx, by in [(24,38),(92,38),(24,180) if n < 5 else (24,66),(128,162)]:
            ring(bx+X, by+Y, 5, STEEL if n != 4 and n != 5 else GOLD, 3)
    if n >= 3:  # 옆구리 배관
        stroke(m([(84,62),(84,76),(120,76),(120,90)]), 11); stroke(m([(84,62),(84,76),(120,76),(120,90)]), 5, AQUA)
    if n == 8:  # 왕관
        shape(m([(56,24),(50,-10),(68,6),(78,-18),(88,6),(106,-10),(100,24)]), GOLD, 5, smooth=False)
    save(f'punch_body_{n}')

GLOVE = [CORAL, CORAL, CORAL, '#d83c2f', STEEL, STEEL, '#5fa8d0', '#3a3357', GOLD]
for n in range(9):
    rnd.seed(22)
    begin(270, 140)
    if n >= 5:  # 가시
        for y in (34, 60, 86):
            shape([(214,y-9),(252,y+2),(214,y+13)], WHITE if n < 8 else CORAL, 5, smooth=False)
    shape([(0,58),(120,56),(122,86),(0,88)], STEEL if n < 6 else STEEL_DARK, 5, smooth=False)  # 피스톤 막대
    stroke([(20,66),(110,65)], 3, WHITE)
    shape([(104,28),(190,22),(222,50),(224,94),(196,118),(106,110)], GLOVE[n], 6)  # 글러브
    if n == 7:  # 불꽃
        shape([(130,106),(134,74),(148,88),(160,56),(174,86),(190,70),(200,104)], CORAL, 4)
        shape([(148,104),(156,88),(164,78),(174,96),(180,104)], GOLD, 0)
    shape([(100,44),(126,44),(126,96),(100,96)], [WHITE, WHITE, AQUA, AQUA, CORAL, CORAL, GOLD, GOLD, CORAL][n], 5, smooth=False)  # 소매 띠
    if n >= 2:
        for y in (56, 84): ring(113, y, 4, STEEL, 2)
    stroke([(150,36),(188,42),(204,60)], 4, WHITE)  # 반짝임
    if n in (0, 1, 2, 3): stroke([(160,108),(200,100)], 4)  # 엄지 선
    if n in (1, 2, 3, 8): star_shape(164, 76, 20 if n < 3 else 24, GOLD if n < 8 else CORAL, 4)
    if n in (4, 5): bolt_shape(166, 74, 1.1, GOLD, 4)
    if n == 6: bolt_shape(166, 74, 1.5, GOLD, 5)
    if n in (3, 4):
        for y in (50, 72, 94): ring(214, y, 7, STEEL if n == 3 else GOLD, 4)  # 너클 징
    save(f'punch_fist_{n}')
begin(50, 50)
stroke([(25,30),(25,8)], 5, CORAL); ring(25, 25, 4, INK, 0)
save('punch_needle')

# 펭귄 장비(펭귄 개조). 그림 한가운데가 펭귄의 기준점(머리=눈, 목, 몸통)에 온다. 서 있는 자세로 그리고, 자세별 위치·각도는 PenguinOutfit이 맞춘다.
def gear(half):
    begin(half*2, half*2)
    return lambda pts: [(x+half, y+half) for x, y in pts]

rnd.seed(31)
LEATHER = '#a8673a'
g = gear(80)
shape(g([(-34,4),(-62,-4),(-76,14),(-66,24),(-74,40),(-52,38),(-30,18)]), CORAL, 5)  # 뒤로 날리는 자락
shape(g([(-46,-12),(-6,2),(38,-14),(46,2),(38,16),(-6,24),(-50,10)]), CORAL, 5)
stroke(g([(-22,-4),(-26,17)]), 5, WHITE); stroke(g([(14,-2),(16,18)]), 5, WHITE); stroke(g([(-60,6),(-52,28)]), 5, WHITE)
save('gear_scarf')
g = gear(80)
shape(g([(-52,24),(-54,-16),(-34,-46),(2,-60),(30,-44),(40,-12),(22,-20),(-4,-29),(-25,-17),(-29,6),(-26,30)]), LEATHER, 6)
stroke(g([(2,-58),(-4,-30)]), 4); shape(g([(-52,10),(-28,8),(-26,40),(-40,46),(-52,36)]), TAN, 5)
save('gear_helmet')
g = gear(80)
stroke(g([(-50,-8),(-24,-4)]), 13); stroke(g([(-50,-8),(-24,-4)]), 6, YELLOW)
ring(80, 80, 25, INK, 0); ring(80, 80, 21, YELLOW, 0); ring(80, 80, 16, AQUA, 4)
stroke(g([(-8,4),(5,-9)]), 4, WHITE)
save('gear_goggles')
g = gear(150)
shape(g([(20,-8),(-30,-12),(-78,40),(-128,120),(-104,116),(-88,134),(-66,118),(-44,132),(-20,112),(6,60)]), '#d83c2f', 6)
stroke(g([(-32,14),(-74,96)]), 4); stroke(g([(-12,22),(-38,102)]), 4)
save('gear_cape')
g = gear(80)
shape(g([(4,-46),(46,-50),(66,24),(62,44),(-10,48),(-16,10)]), STEEL, 6)
stroke(g([(8,-32),(42,-36)]), 4, WHITE); star_shape(105, 82, 21, GOLD, 5)
for x, y in [(8,34),(52,30)]: ring(x+80, y+80, 5, GOLD, 3)
save('gear_armor')
g = gear(130)
shape(g([(-30,-52),(-72,-62),(-112,-34),(-88,-26),(-104,0),(-78,2),(-90,30),(-56,40),(-40,60)]), AQUA, 6, smooth=False)
stroke(g([(-46,-30),(-88,-40)]), 4); stroke(g([(-52,6),(-80,-12)]), 4)
save('gear_fin')
g = gear(110)
ring(112, 108, 84, (190,235,245,70), 7)
stroke([(112+math.cos(math.radians(a))*66, 108+math.sin(math.radians(a))*66) for a in range(195, 250, 5)], 8, WHITE)
stroke([(112+math.cos(math.radians(a))*66, 108+math.sin(math.radians(a))*66) for a in range(260, 270, 5)], 8, WHITE)
save('gear_bubble')
g = gear(130)
shape(g([(-34,-84),(-46,-124),(-18,-106),(2,-128),(22,-106),(50,-124),(38,-84)]), GOLD, 6, smooth=False)
for x in (-20, 2, 24): ring(x+130, 38, 5, CORAL, 3)
save('gear_crown')

# 트랙 파츠: 얼음 길에 달라붙는 부품. 100x300 그림의 y=PL이 펭귄이 지나는 선이고, 단면(테두리 PL-60~, 길 PL-14~, 앞면 PL+12~PL+54)은 점프대 띠와 같다.
# 게임에서 PartView가 길을 따라 휘게 입힌다. back은 펭귄 뒤, front는 펭귄 앞. 목록 그림(part_*)은 앞뒤를 합친 모습이다.
PL = 150
RIM, LANE, FACE, FLOOR = PL-60, PL-14, PL+12, PL+54

def bolt(x, y, color=STEEL):
    ring(x, y, 4, color, 3)

def spring_back():
    shape([(8,LANE+10),(92,LANE+10),(92,FACE-1),(8,FACE-1)], NIGHT, 5, smooth=False)  # 길에 박힌 받침
    coil = [(26 if k % 2 else 74, LANE+8-k*7) for k in range(7)]
    stroke(coil, 13); stroke(coil, 6, STEEL)
    shape([(12,LANE-50),(88,LANE-50),(94,LANE-34),(6,LANE-34)], CORAL, 5, smooth=False)  # 밟는 판
    stroke([(24,LANE-44),(76,LANE-44)], 4, WHITE)

def spring_front():
    shape([(10,FACE-3),(90,FACE-3),(84,FACE+30),(16,FACE+30)], STEEL, 5, smooth=False)
    shape([(50,FACE+3),(64,FACE+15),(56,FACE+15),(56,FACE+25),(44,FACE+25),(44,FACE+15),(36,FACE+15)], CORAL, 3, smooth=False)
    bolt(23, FACE+13, GOLD); bolt(77, FACE+13, GOLD)

def hoop(front):
    side = -1 if front else 1
    arc = [(50 + side*math.sin(math.radians(t))*30, PL-42 - math.cos(math.radians(t))*96) for t in range(0, 181, 6)]
    stroke(arc, 19); stroke(arc, 10, YELLOW if front else MUSTARD)
    for k in range(3, len(arc)-3, 6): stroke(arc[k:k+3], 10, CORAL)

def ring_back():
    shape([(30,RIM-6),(72,RIM-6),(74,RIM+22),(28,RIM+22)], STEEL_DARK, 5, smooth=False)
    bolt(38, RIM+10); bolt(65, RIM+10)
    hoop(False)

def ring_front():
    hoop(True)
    shape([(24,FACE+2),(76,FACE+2),(82,FLOOR+8),(18,FLOOR+8)], STEEL, 5, smooth=False)
    bolt(30, FACE+34, GOLD); bolt(70, FACE+34, GOLD); bolt_shape(50, FACE+24, 0.8, YELLOW, 3)

def roller(x, y0, y1):
    """이발소 간판처럼 줄무늬가 감긴 기둥. 도는 물건으로 보이게 한다."""
    shape([(x-11,y0),(x+11,y0),(x+11,y1),(x-11,y1)], WHITE, 5, smooth=False)
    y = y0 + 8
    while y + 14 < y1:
        fill([(x-8,y+12),(x+8,y),(x+8,y+8),(x-8,y+20)], CORAL if int((y-y0)/24) % 2 == 0 else '#5fa8d0')
        y += 24
    shape([(x-15,y0-8),(x+15,y0-8),(x+15,y0+4),(x-15,y0+4)], GOLD, 4, smooth=False)

def gate_back():
    shape([(56,RIM+6),(94,RIM+6),(94,RIM+24),(56,RIM+24)], STEEL_DARK, 5, smooth=False)
    roller(75, PL-118, RIM+16)

def gate_front():
    roller(25, PL-106, FACE+6)
    shape([(14,PL-134),(88,PL-142),(88,PL-120),(14,PL-112)], YELLOW, 5, smooth=False)  # 앞뒤 기둥을 잇는 지붕
    for x in (30, 50, 70): stroke([(x-5,PL-132-(x-30)*0.1),(x+4,PL-126-(x-30)*0.1),(x-5,PL-119-(x-30)*0.1)], 4, CORAL)
    shape([(6,FACE+2),(46,FACE+2),(50,FACE+30),(2,FACE+30)], STEEL, 5, smooth=False)
    bolt(13, FACE+16, GOLD); bolt(39, FACE+16, GOLD)

for name, back, front in [('ice_ramp', ring_back, ring_front), ('spring', spring_back, spring_front), ('spin_gate', gate_back, gate_front)]:
    rnd.seed(5); begin(100, 300); back(); save(f'track_{name}_back'); layer_back = img
    rnd.seed(5); begin(100, 300); front(); save(f'track_{name}_front'); layer_front = img
    icon = Image.alpha_composite(layer_back, layer_front)
    icon = icon.crop(icon.getbbox())
    side = max(icon.size) + 8*K
    square = Image.new('RGBA', (side, side))
    square.paste(icon, ((side-icon.width)//2, (side-icon.height)//2))
    square.resize((200, 200), Image.LANCZOS).save(f'{OUT}/part_{name}.png')
begin(60, 60)  # 빈 장착 자리 표시
for a in range(0, 360, 60):
    stroke([(30+math.cos(math.radians(a+t))*20, 30+math.sin(math.radians(a+t))*20) for t in range(0, 36, 6)], 8)
    stroke([(30+math.cos(math.radians(a+t))*20, 30+math.sin(math.radians(a+t))*20) for t in range(0, 36, 6)], 4, YELLOW)
stroke([(30,22),(30,38)], 9); stroke([(22,30),(38,30)], 9); stroke([(30,22),(30,38)], 4, YELLOW); stroke([(22,30),(38,30)], 4, YELLOW)
save('part_slot')

# 9-slice UI
for name, color in [('panel', '#f7e7c1'), ('button', YELLOW), ('button_go', CORAL), ('field', WHITE)]:
    begin(160, 160)
    rnd.seed(len(name))
    shape([(34,8),(126,9),(148,15),(152,36),(151,124),(146,146),(124,152),(36,151),(13,146),(8,124),(9,34),(15,13)], color, 7, smooth=False)
    save(name)

# 지역별 땅(거리 구간 1~7. 0번은 water). water와 크기·윗선이 같고 가로로 이어진다. 무늬는 양 끝에 걸치지 않게 놓는다.
GRASS, LEAF, PINE, SAND, SAND_DARK, BARK = '#a9c46c', '#5f9e4a', '#3f7d5a', '#efcf8a', '#d9ab5c', '#8a5a34'

def land(name, color, patch, details):
    rnd.seed(len(name)*7)
    begin(1200, 900)
    fill([(0, 30), (1200, 30), (1200, 930), (0, 930)], color)
    for x, y, w in [(210, 190, 260), (700, 130, 220), (930, 380, 280), (330, 480, 300), (760, 640, 260), (180, 760, 220)]:
        fill(spline([(x-w/2, y), (x-w/4, y-26), (x+w/4, y-22), (x+w/2, y+4), (x+w/5, y+28), (x-w/4, y+24), (x-w/2, y)]), patch)
    for x, y in [(110, 130), (430, 110), (880, 160), (1080, 260), (240, 330), (620, 320), (520, 620), (960, 560), (120, 600), (820, 800), (400, 820), (1080, 760)]:
        details(x, y)
    stroke([(x, 30 + 5*math.sin(x/1200*2*math.pi*3)) for x in range(-10, 1211, 10)], 6)
    save(name)

def crack(x, y):
    stroke([(x, y), (x+30, y+12), (x+44, y+4), (x+76, y+22)], 4); stroke([(x+44, y+4), (x+52, y-16)], 4)

def tuft(color):
    def draw(x, y):
        shape([(x-20, y), (x-24, y-22), (x-8, y-10), (x, y-34), (x+8, y-10), (x+24, y-24), (x+20, y)], color, 4, smooth=False)
    return draw

def pebble(x, y):
    shape([(x-18, y), (x-10, y-15), (x+10, y-16), (x+20, y-2), (x+4, y+6)], STEEL, 4)

def dune(x, y):
    stroke(wobble(spline([(x-46, y), (x-16, y-14), (x+16, y-2), (x+46, y-14)])), 4, SAND_DARK)

def blossom(x, y):
    for a in range(0, 360, 72): ring(x+math.cos(math.radians(a))*10, y+math.sin(math.radians(a))*10, 7, CORAL, 3)
    ring(x, y, 6, YELLOW, 3)

land('region_1', '#dff1f8', '#c3e2f0', crack)
land('region_2', '#cdbd97', '#b7a67c', lambda x, y: (pebble if (x+y) % 3 else tuft('#9a9a5a'))(x, y))
land('region_3', '#93b980', '#7da56b', tuft(PINE))
land('region_4', '#e4cf6a', '#d3bb50', tuft('#c49a34'))
land('region_5', SAND, '#e5bf72', dune)
land('region_6', '#6fae5c', '#5a994a', tuft('#2f7a45'))
land('region_7', '#c9a3d6', '#b88bc8', blossom)

# 지역별 기물. 그림 아래 끝이 땅에 닿는다. 펭귄이 꽂히면 추가 돈을 준다.
def prop(index, w, h, draw):
    rnd.seed(40 + index); begin(w, h); draw(); save(f'prop_{index}')

def buoy():  # 북극 해안: 부표
    shape([(18, 262), (30, 214), (190, 214), (202, 262)], CORAL, 6, smooth=False)
    fill([(24, 246), (28, 230), (192, 230), (196, 246)], WHITE)
    for a, b in [((52, 214), (88, 92)), ((168, 214), (132, 92)), ((64, 172), (156, 172)), ((76, 132), (144, 132))]: stroke([a, b], 9)
    shape([(78, 92), (142, 92), (136, 48), (84, 48)], YELLOW, 6, smooth=False)
    ring(110, 32, 13, CORAL)

def igloo():  # 빙하 평원: 이글루
    shape([(16, 236)] + [(150 - math.cos(math.radians(a))*134, 236 - math.sin(math.radians(a))*190) for a in range(10, 171, 10)] + [(284, 236)], WHITE, 7, smooth=False)
    for y, x0, x1 in [(178, 30, 270), (120, 58, 242), (76, 98, 202)]: stroke([(x0, y), (x1, y)], 4, '#8cc4e0')
    for x, y0, y1 in [(90, 120, 178), (210, 120, 178), (150, 76, 120), (56, 178, 234), (244, 178, 234)]: stroke([(x, y0), (x, y1)], 4, '#8cc4e0')
    shape([(98, 238), (98, 190), (118, 158), (150, 146), (182, 158), (202, 190), (202, 238)], '#c4e3f1', 6)
    shape([(118, 238), (118, 196), (150, 172), (182, 196), (182, 238)], NIGHT, 5)

def snowman():  # 툰드라: 눈사람
    ring(110, 224, 62, WHITE, 6); ring(110, 128, 46, WHITE, 6); ring(110, 60, 34, WHITE, 6)
    shape([(74, 34), (146, 34), (146, 24), (74, 24)], NIGHT, 5, smooth=False); shape([(86, 26), (134, 26), (130, 4), (90, 4)], NIGHT, 5, smooth=False)
    ring(98, 56, 4, INK, 0); ring(122, 56, 4, INK, 0)
    shape([(110, 62), (150, 70), (110, 76)], '#e88f3c', 4, smooth=False)
    for y in (112, 132, 152): ring(110, y, 5, INK, 0)
    stroke([(66, 124), (22, 96), (8, 104)], 7); stroke([(22, 96), (18, 78)], 6); stroke([(154, 124), (198, 100), (212, 108)], 7)
    shape([(78, 88), (142, 88), (144, 104), (76, 104)], CORAL, 5, smooth=False); shape([(120, 100), (140, 100), (144, 142), (124, 144)], CORAL, 5, smooth=False)

def pine():  # 타이가 숲: 전나무
    shape([(98, 336), (98, 270), (132, 270), (132, 336)], BARK, 6, smooth=False)
    for y, w in [(280, 104), (206, 84), (134, 62)]:
        shape([(115-w, y), (115, y-116), (115+w, y), (115+w*0.5, y-10), (115, y+4), (115-w*0.5, y-10)], PINE, 6, smooth=False)
        fill([(115-w*0.24, y-88), (115, y-108), (115+w*0.24, y-88), (115+4, y-78)], WHITE)

def hay():  # 대초원: 건초 더미
    shape([(14, 206), (20, 120), (58, 52), (120, 24), (184, 54), (222, 122), (228, 206)], YELLOW, 7)
    for pts in [[(60, 180), (78, 100)], [(100, 188), (108, 70)], [(142, 188), (136, 60)], [(184, 178), (168, 104)], [(84, 74), (120, 48)], [(156, 74), (128, 44)]]: stroke(pts, 4, MUSTARD)
    stroke([(22, 142), (120, 154), (222, 142)], 7, BARK)
    for x in (40, 200): stroke([(x, 206), (x-12, 190)], 4); stroke([(x, 206), (x+12, 188)], 4)

def cactus():  # 사막: 선인장
    shape([(88, 306), (84, 60), (98, 20), (120, 10), (142, 20), (156, 60), (152, 306)], LEAF, 7)
    shape([(86, 206), (40, 204), (18, 178), (16, 110), (34, 94), (52, 110), (54, 164), (86, 168)], LEAF, 6)
    shape([(154, 172), (196, 170), (222, 144), (224, 76), (206, 62), (188, 76), (186, 130), (154, 136)], LEAF, 6)
    for x in (108, 132):
        stroke([(x, 44), (x, 290)], 4, PINE)
    for x, y in [(120, 70), (120, 130), (120, 190), (120, 250), (34, 130), (206, 100)]: stroke([(x-7, y-6), (x+7, y+6)], 3); stroke([(x+7, y-6), (x-7, y+6)], 3)
    blossom(120, 14)

def palm():  # 열대 정글: 야자수
    shape([(100, 356), (112, 250), (124, 130), (146, 132), (138, 250), (136, 356)], BARK, 6)
    for y in (170, 210, 250, 290, 326): stroke([(114, y), (138, y+6)], 4)
    for pts in [[(134,126),(70,70),(10,112),(6,146),(60,112)], [(134,126),(198,66),(256,106),(262,142),(204,108)], [(134,126),(92,34),(30,26),(12,44),(80,66)], [(134,126),(172,32),(232,22),(250,42),(186,64)], [(134,126),(118,50),(134,6),(150,50)]]:
        shape(pts, LEAF, 6)
    for x, y in [(118, 134), (150, 136), (134, 148)]: ring(x, y, 14, BARK, 5)

def statue():  # 지구 반대편: 거꾸로 선 황금 펭귄상
    shape([(26, 306), (32, 262), (188, 262), (194, 306)], STEEL, 6, smooth=False)
    shape([(110, 262), (76, 236), (62, 170), (54, 84), (110, 66), (166, 84), (158, 170), (144, 236)], GOLD, 7)
    shape([(110, 232), (86, 196), (80, 104), (110, 94), (140, 104), (134, 196)], WHITE, 4)
    ring(98, 218, 9, WHITE, 4); ring(124, 218, 9, WHITE, 4)
    shape([(104, 232), (120, 232), (134, 250), (112, 248)], '#e88f3c', 4, smooth=False)
    for x in (88, 132): stroke([(x, 74), (x, 36), (x+24, 28)], 8)
    shape([(56, 130), (22, 172), (30, 184), (60, 162)], GOLD, 5); shape([(164, 130), (198, 172), (190, 184), (160, 162)], GOLD, 5)

for index, (w, h, draw) in enumerate([(220, 270, buoy), (300, 244, igloo), (220, 292, snowman), (230, 342, pine), (242, 216, hay), (240, 314, cactus), (270, 362, palm), (220, 312, statue)]):
    prop(index, w, h, draw)

# 날갯짓: 그림 한가운데가 어깨. 왼쪽(등 쪽)으로 뻗는다.
rnd.seed(51)
g = gear(130)
shape(g([(6,-16),(-34,-34),(-82,-30),(-122,-4),(-104,4),(-116,20),(-88,20),(-92,38),(-62,30),(-28,30),(6,16)]), INK, 6)
stroke(g([(-10,-12),(-48,-20),(-84,-14)]), 4, WHITE); stroke(g([(-12,12),(-44,16)]), 4, WHITE)
save('wing_penguin')

# 밥 먹이기: 입으로 날아드는 물고기
rnd.seed(52)
begin(130, 80)
shape([(36,40),(8,16),(14,40),(8,64)], '#5fa8d0', 5, smooth=False)
shape([(30,40),(56,16),(92,14),(120,38),(92,64),(56,64)], '#7fb7d6', 6)
fill([(50,50),(90,54),(108,44),(90,60),(58,60)], WHITE)
ring(98, 34, 6, WHITE, 3); ring(99, 34, 2, INK, 0); stroke([(76,22),(70,38),(76,54)], 4)
save('meal_fish')

# 점프대 카드 그림: 360도 루프
begin(100, 100)
for w, color in [(18, INK), (10, ICE_LANE)]:
    stroke([(6, 84), (50, 84)], w, color)
    stroke([(50 + math.sin(math.radians(a))*31 + a/360*6, 53 + math.cos(math.radians(a))*31) for a in range(0, 361, 8)], w, color)
    stroke([(56, 84), (94, 84)], w, color)
stroke([(38, 46), (50, 36), (62, 46)], 5, CORAL); stroke([(50, 38), (50, 66)], 5, CORAL)
save('shape_loop')

# 하늘에서 만나는 것. 왼쪽으로(펭귄 쪽으로) 다가오므로 왼쪽을 본다. 피해야 하는 것(먹구름·운석·블랙홀)은 어두운 색으로 그린다.
def sky(name, w, h, draw):
    rnd.seed(len(name)*5); begin(w, h); draw(); save(f'sky_{name}')

def gull():
    shape([(150,74),(196,60),(190,78),(204,92),(152,98)], WHITE, 5)
    shape([(38,78),(62,52),(100,56),(150,72),(156,96),(110,116),(66,108)], WHITE, 6)
    shape([(84,72),(108,18),(150,8),(140,44),(124,84)], STEEL, 6)
    shape([(40,78),(8,86),(42,94)], '#e88f3c', 5, smooth=False)
    ring(62, 74, 6, INK, 0)

def storm():
    shape([(20,92),(28,60),(60,56),(78,22),(124,20),(146,48),(186,52),(196,88),(150,104),(60,106)], DUSK, 6)
    stroke([(70,66),(86,72)], 6); stroke([(128,72),(144,66)], 6); ring(82, 80, 4, INK, 0); ring(132, 80, 4, INK, 0)
    bolt_shape(86, 128, 1.1, GOLD, 5); bolt_shape(134, 132, 1.1, GOLD, 5)

def gift():
    shape([(12,82),(24,36),(72,10),(120,36),(132,82),(108,72),(88,84),(72,72),(54,84),(36,72)], CORAL, 6)
    for x in (14, 54, 90, 130): stroke([(x, 82), (72 + (x-72)*0.2, 134)], 3)
    shape([(42,134),(102,134),(102,186),(42,186)], GOLD, 6, smooth=False)
    stroke([(72,134),(72,186)], 9, CORAL); stroke([(42,158),(102,158)], 9, CORAL)

def plane():
    shape([(212,60),(236,16),(256,18),(250,82)], CORAL, 6, smooth=False)
    shape([(14,84),(40,58),(120,52),(240,66),(256,82),(230,106),(60,114),(24,104)], WHITE, 6)
    shape([(110,92),(190,152),(214,150),(166,92)], '#5fa8d0', 6, smooth=False)
    for x in (92, 122, 152, 182): ring(x, 76, 7, AQUA, 3)
    shape([(32,76),(52,62),(66,62),(62,80)], AQUA, 4, smooth=False)

def satellite():
    for x0 in (8, 146):
        shape([(x0,40),(x0+66,40),(x0+66,92),(x0,92)], '#5fa8d0', 5, smooth=False)
        for k in (22, 44): stroke([(x0+k,40),(x0+k,92)], 3)
        stroke([(x0,66),(x0+66,66)], 3)
    stroke([(74,66),(146,66)], 7)
    shape([(86,32),(134,32),(134,102),(86,102)], GOLD, 6, smooth=False)
    shape([(92,114),(128,114),(120,132),(100,132)], STEEL, 5, smooth=False); stroke([(110,102),(110,114)], 5)

def meteor():
    shape([(86,46),(190,8),(150,50),(204,54),(150,82),(180,108),(96,112)], CORAL, 5)
    shape([(92,58),(150,34),(124,66),(156,72),(98,98)], GOLD, 0)
    shape([(18,82),(32,44),(74,34),(106,60),(104,104),(70,130),(32,118)], '#7a5a4a', 6)
    ring(50, 74, 10, '#5b4036', 4); ring(78, 100, 8, '#5b4036', 4); ring(78, 62, 5, '#5b4036', 3)

def ufo():
    shape([(66,58),(76,22),(112,10),(148,22),(158,58)], AQUA, 6)
    shape([(98,52),(96,34),(112,26),(128,34),(126,52)], LEAF, 4); ring(106, 40, 4, INK, 0); ring(119, 40, 4, INK, 0)
    shape([(10,78),(60,52),(164,52),(214,78),(160,104),(64,104)], STEEL, 6)
    for x in (54, 92, 132, 170): ring(x, 80, 8, GOLD, 4)

def comet():
    shape([(76,40),(232,14),(176,52),(240,70),(170,84),(210,114),(80,112)], AQUA, 5)
    shape([(84,54),(180,42),(134,66),(170,74),(88,96)], WHITE, 0)
    ring(62, 76, 42, '#7fdcf5', 6); stroke([(40,62),(54,48)], 6, WHITE)

def star_coin():
    star_shape(80, 84, 68, GOLD, 7); ring(66, 80, 5, INK, 0); ring(94, 80, 5, INK, 0)
    stroke(spline([(66,98),(80,106),(94,98)]), 4)

def hole():
    for r, c in [(78, DUSK), (60, '#4a3b70'), (42, NIGHT), (26, INK)]: ring(90, 90, r, c, 5)
    for a in (20, 140, 260):
        stroke(spline([(90+math.cos(math.radians(a+t))*(70-t*0.35), 90+math.sin(math.radians(a+t))*(70-t*0.35)) for t in range(0, 101, 20)]), 5, '#c9a3d6')

for name, w, h, draw in [('bird', 214, 124, gull), ('storm', 214, 160, storm), ('gift', 144, 196, gift), ('plane', 268, 160, plane), ('satellite', 220, 140, satellite),
                         ('meteor', 214, 140, meteor), ('ufo', 224, 114, ufo), ('comet', 250, 126, comet), ('star', 160, 164, star_coin), ('hole', 180, 180, hole)]:
    sky(name, w, h, draw)


# 움직임 연출용(fx_*). 색은 게임에서 입히므로 흰 바탕 + 검은 선으로 그린다. 동전만 색을 가진다.
def fx(name, w, h, draw):
    begin(w, h); rnd.seed(5); draw(); save(f'fx_{name}')

def fx_line():
    shape([(6,14),(120,7),(250,12),(250,16),(120,21)], WHITE, 3, smooth=False)

def fx_dust():
    shape([(12,52),(16,28),(38,24),(52,10),(74,20),(92,30),(90,54),(70,66),(44,64),(26,68)], WHITE, 5)
    stroke(spline([(40,48),(52,42),(62,50)]), 4)

def fx_feather():
    shape([(8,36),(30,12),(66,6),(92,10),(70,32),(38,42)], WHITE, 4)
    stroke(spline([(4,40),(34,28),(78,14)]), 3); stroke([(48,24),(52,34)], 3); stroke([(62,18),(68,28)], 3)

def fx_drop():
    shape([(28,6),(44,34),(40,52),(28,58),(16,52),(12,34)], WHITE, 4)

def fx_paper():
    shape([(8,10),(40,6),(46,28),(12,34)], WHITE, 4, smooth=False)

def fx_coin():
    ring(48, 48, 40, GOLD, 6); ring(48, 48, 27, '#ffe08a', 3)
    stroke([(34,38),(41,60),(48,42),(55,60),(62,38)], 5); stroke([(32,48),(64,48)], 4)

for name, w, h, draw in [('line', 256, 28, fx_line), ('star', 80, 82, lambda: star_shape(40, 42, 33, WHITE, 5)), ('dust', 104, 78, fx_dust),
                         ('feather', 100, 48, fx_feather), ('drop', 56, 64, fx_drop), ('paper', 54, 42, fx_paper), ('coin', 96, 96, fx_coin)]:
    fx(name, w, h, draw)
