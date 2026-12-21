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

# 슬라이드: 캔버스 1200x900, 바닥선 y=880. 연장 단계마다 출발대가 높고 길어진다.
paths = []
for stage in range(6):
    deck = 880 - (300 + 90*stage)
    lip = (980, 730)
    x0 = lip[0] - (640 + 60*stage)
    span = lip[0] - x0
    path = [(x0-90, deck), (x0+60, deck), (x0+span*0.3, deck+(820-deck)*0.25), (x0+span*0.55, deck+(820-deck)*0.8),
            (x0+span*0.72, 825), (x0+span*0.87, 800), lip]
    rnd.seed(stage)
    top = spline(path)

    def band(a, b, color):
        u = wobble([(x, y+a) for x, y in top], 1); v = wobble([(x, y+b) for x, y in top], 1)
        fill(u + v[::-1], color); stroke(u); stroke(v); stroke([u[-1], v[-1]]); stroke([u[0], v[0]])

    begin(1200, 900)
    for i in range(3 + stage//2):
        x = x0 + i*span*0.8/(2 + stage//2)
        y = min(top, key=lambda p: abs(p[0]-x))[1]
        shape([(x-9, y+40), (x+9, y+40), (x+9, 880), (x-9, 880)], WHITE, 5, smooth=False)
    stroke(wobble(spline([(x0+10, 870), (x0+70, (deck+880)/2), (x0+span*0.2, deck+90)])), 5)
    band(-46, 0, CORAL)
    band(0, 26, AQUA)
    save(f'slide_back_{stage}')
    begin(1200, 900)
    band(26, 68, YELLOW)
    save(f'slide_front_{stage}')
    paths.append([(round(x), round(y+14)) for x, y in top[::6]] + [(lip[0], lip[1]+14)])
json.dump(paths, open(f'{OUT}/slide_paths.txt', 'w'))

rnd.seed(1)
begin(1400, 900)
shape([(-30, 20), (400, 8), (760, 30), (760, 930), (-30, 930)], '#e9cf9a', smooth=False)
shape([(760, 30), (1430, 22), (1430, 930), (760, 930)], AQUA, smooth=False)
for x, y in [(830, 100), (1040, 190), (900, 330), (1200, 420), (1150, 90)]:
    stroke(wobble(spline([(x, y), (x+22, y-10), (x+44, y), (x+66, y-10), (x+88, y)])), 5, WHITE)
for x, y in [(90, 120), (150, 300), (420, 220), (330, 420), (600, 330)]:
    stroke([(x, y), (x+26, y-2)], 4)
save('ground')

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
