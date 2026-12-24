# 게임 그림의 펜. 펭귄 원본(Nine Pines)의 그림 규칙을 그대로 따른다. draw_penguin.py와 draw_world.py가 쓴다.
#  1. 검정 덩어리가 먼저다. 그 위에 흰색과 색 하나만 얹는다. 색은 아래 9가지뿐이다.
#  2. 표정이 없다. 눈은 흰 고리(또는 > <)이고 웃는 입과 볼터치는 그리지 않는다.
#  3. 짝짝이로 그린다. 수식으로 찍어 낸 대칭·반복 대신 점을 하나하나 놓는다. 막대 다리와 막대 머리털이 이 게임의 표식이다.
#  4. 선은 떨지 않는다. 한 번에 쭉 긋고 끝이 둥글다. 화면에서의 굵기는 모두 같다(그림 배율에 맞춰 PEN을 정한다).
#  5. 안쪽 무늬는 검은 면을 흰 선으로 긁어서 넣는다. 반짝임이나 그러데이션은 쓰지 않는다.
import math, os, random
from PIL import Image, ImageDraw

K = 4
INK, WHITE, TAN, AQUA = '#000000', '#fefefe', '#e3b066', '#b5eaf2'
MUSTARD, CORAL, YELLOW, NIGHT, DUSK = '#c88400', '#c4553a', '#f2c14e', '#23203a', '#6b5a86'
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', os.environ.get('ART_OUT', 'SkyCastle/Assets/04_Art'))


class Paper:
    """점은 (x, y) 또는 모서리를 뜻하는 (x, y, 1). 모서리가 아닌 점은 부드럽게 잇는다."""

    def __init__(self, w, h, pen=5, seed=1):
        self.w, self.h, self.pen = w, h, pen
        self.rnd = random.Random(seed)
        self.img = Image.new('RGBA', (w * K, h * K), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.img)
        self.warp = lambda x, y: (x, y)

    def curve(self, pts, closed=False):
        """모서리에서 끊어 가며 잇는 매끄러운 곡선."""
        p = [tuple(q) + (0,) * (3 - len(q)) for q in pts]
        if closed:
            k = next((i for i, q in enumerate(p) if q[2]), None)
            if k is None:
                return self._spline([q[:2] for q in p], True)
            p = p[k:] + p[:k + 1]
        out, part = [], [p[0][:2]]
        for q in p[1:]:
            part.append(q[:2])
            if q[2]:
                out += self._spline(part, False); part = [q[:2]]
        if len(part) > 1:
            out += self._spline(part, False)
        return out

    @staticmethod
    def _spline(p, closed):
        if len(p) == 2:
            n = max(2, int(math.dist(*p) / 2)); a, b = p
            return [(a[0] + (b[0] - a[0]) * i / n, a[1] + (b[1] - a[1]) * i / n) for i in range(n + 1)]
        q = [p[-1]] + p + [p[0], p[1]] if closed else [p[0]] + p + [p[-1]]
        out = []
        for i in range(1, len(q) - 2):
            a, b, c, e = q[i - 1:i + 3]
            n = max(2, int(math.dist(b, c) / 2))
            for s in range(n):
                t = s / n  # 간격이 들쭉날쭉해도 울퉁불퉁하지 않은 centripetal 방식
                d1, d2, d3 = (max(1e-3, math.dist(*v) ** .5) for v in ((a, b), (b, c), (c, e)))
                m = []
                for j in (0, 1):
                    m1 = (b[j] - a[j]) / d1 - (c[j] - a[j]) / (d1 + d2) + (c[j] - b[j]) / d2
                    m2 = (c[j] - b[j]) / d2 - (e[j] - b[j]) / (d2 + d3) + (e[j] - c[j]) / d3
                    m1 *= d2; m2 *= d2
                    m.append((2 * t ** 3 - 3 * t * t + 1) * b[j] + (t ** 3 - 2 * t * t + t) * m1 + (3 * t * t - 2 * t ** 3) * c[j] + (t ** 3 - t * t) * m2)
                out.append(tuple(m))
        return out + [p[0] if closed else p[-1]]

    def _hand(self, pts, amp):
        """손이 천천히 흔들리는 정도의 어긋남. 떨림이 아니다."""
        a, b, f = self.rnd.uniform(0, 6), self.rnd.uniform(0, 6), self.rnd.uniform(38, 55)
        return [self.warp(x + amp * math.sin(i / f + a), y + amp * math.sin(i / f * 1.3 + b)) for i, (x, y) in enumerate(pts)]

    def line(self, pts, w=None, color=INK, taper=0.0, closed=False, amp=.7):
        """끝이 둥근 선. taper가 1이면 끝으로 갈수록 뾰족하다."""
        w = w or self.pen
        p = self._hand(self.curve(pts, closed), amp)
        ph = self.rnd.uniform(0, 6)
        n = max(1, len(p) - 1)
        for i, (a, b) in enumerate(zip(p, p[1:] or p)):
            r = w / 2 * (1 + .07 * math.sin(i / 24 + ph)) * (1 - taper * i / n)
            m = max(1, int(math.dist(a, b) * 1.6))
            for s in range(m + 1):
                x, y = a[0] + (b[0] - a[0]) * s / m, a[1] + (b[1] - a[1]) * s / m
                self.d.ellipse([(x - r) * K, (y - r) * K, (x + r) * K, (y + r) * K], fill=color)

    def fill(self, pts, color, rough=.0):
        """면. rough를 주면 붓이 덜 먹은 것처럼 가장자리가 까슬하다."""
        p = self._hand(self.curve(pts, True), .7)
        if rough:
            p = [(x + self.rnd.gauss(0, rough), y + self.rnd.gauss(0, rough)) for x, y in p]
        self.d.polygon([(x * K, y * K) for x, y in p], fill=color)

    def shape(self, pts, color, w=None, rough=.0):
        """색을 칠하고 둘레를 긋는다."""
        state = self.rnd.getstate()
        self.fill(pts, color, rough)
        self.rnd.setstate(state)
        self.line(pts, w, closed=True)

    @staticmethod
    def blob(cx, cy, rx, ry, tilt=0.0, squash=0.0):
        """짝짝이 동그라미의 점들."""
        c, s = math.cos(tilt), math.sin(tilt)
        k = (1, 1.03, .98, 1.04, .97, 1.02, 1, .97)
        out = []
        for i in range(8):
            a = i * math.pi / 4
            x, y = rx * k[i] * math.cos(a), ry * k[(i + 3) % 8] * math.sin(a) * (1 + squash * math.cos(a))
            out.append((cx + x * c - y * s, cy + x * s + y * c))
        return out

    def ring(self, x, y, r=15, w=None, pupil=True):
        """펭귄의 눈: 검은 면 위의 흰 고리."""
        w = w or self.pen * 1.35
        self.fill(self.blob(x, y, r + w / 2, (r + w / 2) * 1.02, .3), WHITE)
        if pupil:
            self.fill(self.blob(x + .5, y, r - w / 2, r - w / 2, 1), INK)

    def stare(self, x, y, r=15, look=(0, 0), lid=0.0, w=None):
        """밝은 면 위의 눈: 흰 동그라미에 검은 눈동자. lid(0~1)만큼 눈꺼풀이 덮어 심드렁하다."""
        self.shape(self.blob(x, y, r, r * 1.04, .4), WHITE, w)
        self.fill(self.blob(x + look[0] * r * .45, y + look[1] * r * .45, r * .42, r * .44), INK)
        if lid:
            yy = y - r + 2 * r * lid
            half = r * math.sqrt(max(0, 1 - (2 * lid - 1) ** 2))
            top = [(x - half, yy, 1), (x - r * .8, y - r * .75), (x, y - r * 1.12), (x + r * .8, y - r * .75), (x + half, yy, 1)]
            self.fill(top, INK)

    def squint(self, x, y, s=12, flip=1, color=WHITE, w=None):
        """질끈 감은 눈 >"""
        self.line([(x - s * flip, y - s * .7), (x + s * .7 * flip, y, 1), (x - s * .9 * flip, y + s * .75)], w or self.pen * 1.2, color)

    def leg(self, x, y, length, foot=14, lean=0.0, w=None, kick=0.0):
        """막대 다리: 아래로 쭉, 발은 오른쪽으로 짧게."""
        w = w or self.pen * 1.15
        x2, y2 = x + lean * length, y + length
        self.line([(x, y), (x2, y2, 1), (x2 + foot, y2 - kick)], w)

    def hair(self, x, y, angle, length, w=None):
        """막대 머리털. angle은 위쪽이 0, 오른쪽이 +(도)."""
        a = math.radians(angle)
        self.line([(x, y), (x + length * math.sin(a), y - length * math.cos(a))], w or self.pen * 1.25, amp=.2)

    def save(self, name):
        self.img.resize((self.w, self.h), Image.LANCZOS).save(os.path.join(OUT, name + '.png'))
        return self
