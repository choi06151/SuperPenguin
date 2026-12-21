# 슈퍼 펭귄 아트 시안. 실행: uv run --with pillow python docs/draw_concept.py
# 펭귄은 Nine Pines 에셋 원본, 나머지는 같은 그림체(순검정 손그림 선 + 평면색)로 그린다.
import math, random
from PIL import Image, ImageDraw

K, W, H = 3, 1080, 1920
SPR = 'SkyCastle/Assets/98_DownloadAssets/Nine Pines Animation/2D Character Sprite Animation - Penguin/sprites/penguin_%s.png'
INK, WHITE, TAN, AQUA = '#000000', '#fefefe', '#e3b066', '#b5eaf2'
MUSTARD, CORAL, YELLOW, NIGHT, DUSK = '#c88400', '#c4553a', '#f2c14e', '#23203a', '#6b5a86'
img = Image.new('RGBA', (W*K, H*K), MUSTARD)
d = ImageDraw.Draw(img)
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

def penguin(name, x, y, scale=1.0, angle=0, anchor='feet'):
    s = Image.open(SPR % name).convert('RGBA')
    s = s.crop(s.getbbox())
    s = s.resize((round(s.width*scale*K), round(s.height*scale*K)), Image.LANCZOS)
    if anchor == 'feet':  # 발(바닥) 가운데를 (x, y)에 맞추고 그 점을 축으로 기울인다
        pad = Image.new('RGBA', (s.width, s.height*2))
        pad.alpha_composite(s)
        s = pad
    s = s.rotate(angle, Image.BICUBIC, expand=True)
    img.alpha_composite(s, (round(x*K - s.width/2), round(y*K - s.height/2)))

# 하늘: 그라데이션 없이 층으로. 위로 갈수록 우주
def layer(y, color, amp):
    pts = spline([(x, y + amp*math.sin(x/97 + y)) for x in range(-60, 1201, 180)])
    fill([(-60, -60)] + pts + [(1200, -60)], color)
    stroke(wobble(pts), 5)
layer(640, DUSK, 26)
layer(330, NIGHT, 22)
for x, y in [(110,90),(300,210),(470,70),(610,250),(760,120),(980,270),(200,290),(880,60)]:
    for dx, dy in [(14,0), (0,14)]:
        stroke([(x-dx, y-dy), (x+dx, y+dy)], 5, WHITE)
shape([(880,130),(940,155),(950,215),(895,250),(838,220),(830,165)], CORAL)
stroke(wobble(spline([(790,215),(830,235),(900,205),(975,160),(985,135),(950,140)])), 6)

def cloud(x, y, s):
    shape([(x+a*s, y+b*s) for a, b in [(-95,18),(-70,-14),(-38,-10),(-10,-42),(34,-34),(48,-8),(82,-14),(100,18),(0,24)]], WHITE, 5)
cloud(190, 800, 1.1)
cloud(930, 560, 0.7)

# 지면과 물
shape([(-30,1500),(300,1488),(640,1505),(640,1960),(-30,1960)], '#e9cf9a', smooth=False)
shape([(640,1505),(1110,1500),(1110,1960),(640,1960)], AQUA, smooth=False)
for x, y in [(700,1570),(860,1640),(760,1760),(940,1820),(980,1560)]:
    stroke(wobble(spline([(x,y),(x+22,y-10),(x+44,y),(x+66,y-10),(x+88,y)])), 5, WHITE)
for x, y in [(90,1600),(150,1750),(420,1680),(330,1850),(540,1780)]:
    stroke([(x,y),(x+26,y-2)], 4)

# 지지대와 사다리
for x, top in [(75,1030),(215,1060),(405,1350),(590,1420)]:
    shape([(x-9,top),(x+9,top),(x+9,1500),(x-9,1500)], WHITE, 5, smooth=False)
stroke(wobble(spline([(84,1420),(150,1300),(206,1180)])), 5)

# 워터 슬라이드: 뒤쪽 벽 → 물 → 앞쪽 벽
path = [(-30,1010),(130,1010),(245,1075),(350,1220),(455,1360),(560,1420),(660,1395),(750,1310)]
top = spline(path)
def band(a, b, color):
    u = wobble([(x, y+a) for x, y in top], 1); v = wobble([(x, y+b) for x, y in top], 1)
    fill(u + v[::-1], color); stroke(u); stroke(v); stroke([u[-1], v[-1]])
band(-46, 0, CORAL)
band(0, 26, AQUA)

def at(px):
    i = min(range(len(top)-1), key=lambda i: abs(top[i][0]-px))
    a, b = top[max(0, i-6)], top[min(len(top)-1, i+6)]
    return top[i][1], -math.degrees(math.atan2(b[1]-a[1], b[0]-a[0]))
y, ang = at(372)
penguin('slide_02', 378, y+20, 0.82, ang)
band(26, 68, YELLOW)

# 걷는 펭귄 (출발대 위)
penguin('walk_01', 92, 968, 0.72)

# 날아가는 펭귄, 속도선, 물방울
penguin('jump_02', 850, 930, 1.05, -28, anchor='center')
for a, b in [((700,1190),(752,1112)), ((752,1225),(795,1162)), ((690,1110),(725,1055))]:
    stroke(wobble(spline([a, ((a[0]+b[0])/2+4, (a[1]+b[1])/2+4), b])), 7)
for x, y, r in [(778,1275,14),(815,1225,9),(805,1310,7)]:
    shape([(x,y-r*1.5),(x+r,y),(x,y+r),(x-r,y)], AQUA, 4)

img.convert('RGB').resize((W, H), Image.LANCZOS).save('docs/art_concept/penguin.png')
