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
paths = []
for stage in range(6):
    deck = 880 - (300 + 90*stage)
    lip = (980, 730)
    x0 = lip[0] - (640 + 60*stage)
    span = lip[0] - x0
    path = [(60, deck), (max(x0+60, 160), deck), (x0+span*0.3, deck+(820-deck)*0.25), (x0+span*0.55, deck+(820-deck)*0.8),
            (x0+span*0.72, 825), (x0+span*0.87, 800), lip]
    rnd.seed(stage)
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
    n = 3 + stage//2
    for i in range(n):
        x = 110 + i*(x0 + span*0.8 - 110)/(n - 1)
        y = min(top, key=lambda p: abs(p[0]-x))[1]
        block_post(x, y + 40)
    band(-46, 0, ICE_RIM)
    band(0, 26, ICE_LANE)
    pts = top[::3]  # 테두리 위에 소복이 쌓인 눈: 위는 몽글몽글, 아래는 군데군데 흘러내린다
    upper = [(x, y - 48 - 9*abs(math.sin(i*0.8))) for i, (x, y) in enumerate(pts)]
    lower = [(x, y - 42 + 7*abs(math.sin(i*0.55 + 1))) for i, (x, y) in enumerate(pts)]
    fill(upper + lower[::-1], WHITE)
    stroke(upper, 5)
    stroke(lower, 3)
    for x, y in top[10::22]:  # 얼음 금
        stroke([(x, y-38), (x+9, y-28), (x+2, y-18), (x+11, y-6)], 3)
    save(f'slide_back_{stage}')
    begin(1200, 900)
    band(26, 68, ICE_FACE)
    for x, y in top[20::46]:  # 얼음 면: 비스듬한 반짝임
        stroke([(x, y+36), (x+26, y+58)], 6, WHITE)
        stroke([(x+34, y+34), (x+48, y+46)], 4, ICE_LANE)
    for x, y in top[6::15]:  # 고드름
        h = rnd.randint(30, 80)
        shape([(x-11, y+66), (x+11, y+66), (x+rnd.randint(-3, 3), y+66+h)], FLOE, 4, smooth=False)
    save(f'slide_front_{stage}')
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

# 슬라이드 파츠: 한 칸(100x100)짜리 부품. 목록 그림과 슬라이드 위에 놓이는 그림이 같다.
rnd.seed(5)
begin(100, 100)  # 배치 격자 한 칸. 가로세로로 이어 붙인다.
for a in range(8, 92, 16):
    stroke([(a, 4), (a+8, 4)], 2, '#ffffff'); stroke([(a, 96), (a+8, 96)], 2, '#ffffff')
    stroke([(4, a), (4, a+8)], 2, '#ffffff'); stroke([(96, a), (96, a+8)], 2, '#ffffff')
save('grid_cell')

begin(100, 100)  # 부스터 패드: 앞으로 쏘는 화살표 판
shape([(10, 62), (90, 62), (92, 84), (8, 84)], '#c4553a', 4, smooth=False)
for x in (28, 52, 76):
    shape([(x-12, 36), (x+6, 36), (x+16, 50), (x+6, 64), (x-12, 64), (x-2, 50)], YELLOW, 3, smooth=False)
save('part_boost_pad')

begin(100, 100)  # 얼음 점프대
shape([(8, 86), (92, 86), (92, 40), (8, 86)], '#cfe6f1', 4, smooth=False)
stroke([(26, 74), (70, 52)], 4, WHITE)
stroke([(58, 80), (80, 66)], 3, '#7fdcf5')
save('part_ice_ramp')

begin(100, 100)  # 황금 코인 문
stroke([(18, 90), (18, 36), (30, 18), (70, 18), (82, 36), (82, 90)], 7)
stroke([(18, 90), (18, 36), (30, 18), (70, 18), (82, 36), (82, 90)], 3, '#e3b066')
shape([(50+22*math.cos(t/10*2*math.pi), 56+22*math.sin(t/10*2*math.pi)) for t in range(10)], YELLOW, 4)
stroke([(38, 52), (46, 42)], 4, WHITE)
save('part_coin_gate')

begin(100, 100)  # 응원 깃발
stroke([(26, 92), (26, 12)], 6)
shape([(28, 14), (84, 26), (60, 38), (84, 52), (28, 56)], '#c4553a', 4, smooth=False)
shape([(14, 90), (38, 90), (38, 96), (14, 96)], '#cfe6f1', 3, smooth=False)
save('part_cheer_flag')

# 점프대 조각: 슬라이드 본체와 같은 모양(눈 덮인 테두리 + 얼음 길 + 갈라진 앞면 + 고드름)의 곧은 한 토막.
# 가로로 누운 한 장이고 게임에서 경사각만큼 돌려 이어 붙인다. 길이가 지나가는 선(중앙)이 펭귄 길이다.
rnd.seed(11)
PW, PH, PC = 96, 190, 95  # 폭(=조각 길이 0.9유닛), 높이, 길 중심선 y
begin(PW, PH)
def hline(y0, y1=None, x0=-2, x1=PW+2):
    return [(x0, y0), (x1, y1 if y1 is not None else y0)]
snow_up = [(x, PC-62-5*abs(math.sin(x/9+0.6))) for x in range(-2, PW+3, 4)]
snow_lo = [(x, PC-56+4*abs(math.sin(x/7+1))) for x in range(-2, PW+3, 4)]
fill(snow_up + snow_lo[::-1], WHITE)
stroke(snow_up, 5); stroke(snow_lo, 3)
for y0, y1, color in [(PC-60, PC-14, ICE_RIM), (PC-14, PC+12, ICE_LANE), (PC+12, PC+54, ICE_FACE)]:
    fill([(-2, y0), (PW+2, y0), (PW+2, y1), (-2, y1)], color)
    stroke(hline(y0), 5); stroke(hline(y1), 5)
stroke([(20, PC-52), (29, PC-42), (22, PC-32), (31, PC-20)], 3)
stroke([(22, PC+30), (46, PC+50)], 6, WHITE); stroke([(54, PC+28), (68, PC+40)], 4, ICE_LANE)
for x, h in [(26, 46), (66, 28)]:
    shape([(x-10, PC+53), (x+10, PC+53), (x+rnd.randint(-3, 3), PC+53+h)], FLOE, 4, smooth=False)
save('ramp_piece')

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

# 9-slice UI
for name, color in [('panel', '#f7e7c1'), ('button', YELLOW), ('button_go', CORAL), ('field', WHITE)]:
    begin(160, 160)
    rnd.seed(len(name))
    shape([(34,8),(126,9),(148,15),(152,36),(151,124),(146,146),(124,152),(36,151),(13,146),(8,124),(9,34),(15,13)], color, 7, smooth=False)
    save(name)
