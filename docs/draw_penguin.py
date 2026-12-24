# 펭귄의 새 동작. 원본 그림(Nine Pines)의 비례와 선을 그대로 옮긴 꼭두각시를 자세마다 다시 그린다.
# 실행: uv run --with pillow python docs/draw_penguin.py  ->  04_Art/Penguin/pen_*.png 와 penguin_poses.csv
# penguin_poses.csv: 그림마다 장비가 붙는 자리(머리·목·몸통의 x, y, 각도)와 동작마다 그림 순서. 씬의 PenguinOutfit._poses와 SpriteFrameAnimator._clips에 넣은 값이다.
# 엎드린 그림(dash glide slide)의 머리 각도에는 씬에서 25도를 더했다
# 표정: 무슨 일이 벌어져도 멍하고 태연하다. 땀, 비명, 질끈 감은 눈처럼 괴로워 보이는 것은 쓰지 않는다. > <는 신났을 때(cheer)만 쓴다.
import math, os
from pen import *

SIZE = 512
FOOT = 479  # 서 있을 때 발끝의 y


def rot(x, y, a):
    c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
    return x * c - y * s, x * s + y * c


class Pose:
    """기준은 몸 밑변의 가운데. x는 오른쪽, y는 위쪽이 +. 원본 idle의 치수를 쓴다."""
    at = (252, 444)      # 밑변 가운데의 그림 좌표
    angle = 0            # 몸 전체 기울기(도, 오른쪽으로 숙이면 +)
    sx = sy = 1.0        # 납작/길쭉
    bend = 0.0           # 위로 갈수록 앞(+)이나 뒤(-)로 휘는 정도(유닛 = 머리 높이에서의 px)
    belly = 0.0          # 밑변이 부푸는 정도(px)
    head = 0             # 머리만 더 숙이는 각도
    eye = 'ring'         # ring wide shut squint dizzy half
    look = (0, 0)
    beak = 0             # 부리가 벌어진 정도(px)
    beak_angle = 0
    beak_at = (30, 163)  # 부리가 붙는 자리
    eye_at = (2, 166)
    hair = (-58, -40, -20, 4)
    hair_len = 1.0
    wing = 'fold'        # fold none 또는 (각도, 길이)
    legs = (((-32, 0), 30, 14), ((10, 0), 30, 14))   # ((x, 기울기), 길이, 발 길이)
    leg_curl = (0, 0)    # 발목이 꺾이는 정도(도)
    sweat = 0
    lines = 0


def draw(name, seed=1, **kw):
    p = Pose()
    for k, v in kw.items():
        assert hasattr(Pose, k), k
        setattr(p, k, v)
    paper = Paper(SIZE, SIZE, 6.4, seed)

    def W(x, y, head=False):
        """꼭두각시 좌표를 그림 좌표로."""
        h = y / 200
        if head and p.head:
            dx, dy = rot(x - 4, y - 135, -p.head); x, y = 4 + dx, 135 + dy
        x = x * p.sx + p.bend * h * abs(h); y = y * p.sy
        x, y = rot(x, y, -p.angle)
        return p.at[0] + x, p.at[1] - y

    T = lambda pts, head=False: [W(q[0], q[1], head) + tuple(q[2:]) for q in pts]

    def limb(pts, w):
        paper.line(pts, w, amp=.3)

    # 다리(몸 뒤)
    for ((x, lean), length, foot), curl in zip(p.legs, p.leg_curl):
        hip = W(x, -3)
        a = p.angle + lean
        dx, dy = rot(0, length, a)
        knee = (hip[0] + dx, hip[1] + dy)
        fx, fy = rot(foot, 0, a + curl)
        limb([hip, knee + (1,), (knee[0] + fx, knee[1] + fy)], 7.2)

    # 뒤로 뻗은 날개
    if isinstance(p.wing, tuple):
        a, length = p.wing
        r = lambda x, y: tuple(map(sum, zip((-52, 88), rot(x, y, a))))
        paper.fill(T([r(14, 14), r(-length * .5, 17), r(-length, 5), r(-length * .96, -7), r(-length * .45, -13), r(12, -12)]), INK)

    # 머리털
    for (x, y), a, n in zip(((-41, 168), (-31, 184), (-14, 195), (6, 200)), p.hair, (20, 24, 26, 25)):
        s, t = W(x, y, True), W(x + n * p.hair_len * math.sin(math.radians(a)), y + n * p.hair_len * math.cos(math.radians(a)), True)
        limb([s, t], 8.2)

    # 몸
    b = p.belly
    body = [(-88, 8, 1), (-82, 50), (-66, 112)]
    crown = [(-46, 160), (-28, 190), (2, 201), (30, 186), (46, 160)]
    paper.fill(T(body) + T(crown, True) + T([(66, 98), (88, 18, 1), (45, -4 - b), (0, -8 - b), (-46, -2 - b)]), INK)
    # 배(가장자리가 까슬하다)
    paper.fill(T([(43, 150, 1), (16, 132), (-10, 92), (-20, 44), (-20, 1, 1), (10, -1 - b), (45, 2 - b), (80, 20, 1), (62, 92)]), WHITE, .28)
    if p.wing == 'fold':
        paper.line(T([(-52, 92), (-58, 60), (-55, 43), (-46, 42), (-37, 60), (-34, 86)]), 5.4, WHITE)
    elif isinstance(p.wing, tuple):
        paper.line(T([(-58, 97), (-49, 88), (-54, 77)]), 5, WHITE)

    # 부리
    ba, op = p.beak_angle, p.beak
    B = lambda x, y, open_=0: tuple(map(sum, zip(p.beak_at, rot(x - 30, y - 163, ba + open_))))
    if op:
        up, down = op * .5, -op * .8
        paper.fill(T([B(28, 162) + (1,), B(58, 166, up) + (1,), B(50, 157, down) + (1,)], True), CORAL if op >= 24 else INK)
        paper.shape(T([B(27, 162, down) + (1,), B(63, 160, down) + (1,), B(52, 149, down), B(30, 149, down * .6) + (1,)], True), TAN, 6.2)
        paper.shape(T([B(28, 173, up * .5) + (1,), B(75, 181, up) + (1,), B(68, 168, up), B(30, 159, up * .5) + (1,)], True), TAN, 6.2)
    else:
        paper.shape(T([B(29, 171) + (1,), B(74, 180) + (1,), B(70, 166), B(54, 156), B(32, 154) + (1,)], True), TAN, 6.2)

    # 눈
    ex, ey = W(*p.eye_at, True)
    if p.eye in ('ring', 'wide', 'half'):
        r = 15 if p.eye != 'wide' else 19
        paper.ring(ex, ey, r, 7 if p.eye != 'wide' else 6)
        if p.eye == 'wide':
            paper.fill(paper.blob(ex, ey, r - 2, r - 2), WHITE)
            paper.fill(paper.blob(ex + p.look[0] * 6, ey + p.look[1] * 6, 6.5, 7), INK)
        if p.eye == 'half':
            paper.fill([(ex - 24, ey - 24, 1), (ex + 24, ey - 24, 1), (ex + 24, ey - 2, 1), (ex - 24, ey - 2, 1)], INK)
            paper.line([(ex - 17, ey - 1), (ex + 17, ey - 1)], 6, WHITE)
    elif p.eye == 'shut':
        paper.line([(ex - 15, ey + 1), (ex, ey + 5), (ex + 15, ey + 1)], 6.4, WHITE)
    elif p.eye == 'squint':
        a = p.angle - (p.beak_angle if p.beak_at[0] < 20 else 0)  # 엎드리면 얼굴은 앞을 본다
        q = [tuple(map(sum, zip((ex, ey), rot(*v, a)))) for v in ((-15, -12), (13, 0), (-13, 13))]
        paper.line([q[0], q[1] + (1,), q[2]], 7, WHITE)
    elif p.eye == 'dizzy':
        paper.line([(ex + (2 + i * .85) * math.cos(i * .62), ey + (2 + i * .85) * math.sin(i * .62)) for i in range(21)], 4.6, WHITE)

    for i in range(p.sweat):
        x, y = ((-74, 176), (-86, 140), (-56, 214))[i]
        x, y = W(x, y + (i * 7) % 5)
        paper.shape([(x, y - 13, 1), (x + 8, y + 3), (x, y + 10), (x - 8, y + 3)], AQUA, 4.6)

    paper.save('Penguin/pen_' + name)
    u = lambda q: ((q[0] - 256) / 100, (256 - q[1]) / 100)
    head, neck, torso = u(W(*p.eye_at, True)), u(W(-3, 134)), u(W(-6, 73))
    POSES.append((name,) + head + (-p.angle - p.head,) + neck + (-p.angle - p.head * .5,) + torso + (-p.angle,))


POSES = []
CLIPS = {}  # 동작 이름 -> 그림 이름들(재생 순서)


def center(angle, dx=0, dy=0):
    """몸 가운데가 그림 한가운데에 오는 밑변 자리. 공중 동작은 모두 이 자리에 그려야 매끄럽게 구른다."""
    x, y = rot(0, 95, -angle)
    return 256 - x + dx, 256 + y + dy


def clip(name, frames, order=None):
    names = []
    for i, f in enumerate(frames):
        draw(f'{name}_{i}', seed=len(POSES) + 3, **f)
        names.append(f'pen_{name}_{i}')
    CLIPS[name] = [names[i] for i in (order or range(len(names)))]


def stand(l=30, r=30, a=0, b=0, foot=14):
    return ((-32, a), l, foot), ((10, b), r, foot)


# 엎드린 자세: 부리는 정수리에서 앞으로, 머리털은 뒤로 눕는다.
LIE = dict(beak_at=(14, 190), eye_at=(6, 160), wing='fold')

if __name__ == '__main__':
    # 기다리기: 숨을 쉬면 머리털이 한 박자 늦게 따라온다. 가끔 눈을 끔뻑인다.
    breath = [dict(sy=1.0, sx=1.0, hair=(-58, -40, -20, 4)), dict(sy=1.025, sx=.99, hair=(-64, -45, -24, 0)),
              dict(sy=1.035, sx=.985, hair=(-60, -42, -22, 2)), dict(sy=1.01, sx=1.0, hair=(-52, -34, -15, 9)),
              dict(sy=.98, sx=1.015, belly=2, hair=(-50, -31, -11, 13)), dict(sy=.985, sx=1.01, belly=1, hair=(-54, -36, -16, 8)),
              dict(sy=1.035, sx=.985, eye='shut', hair=(-60, -42, -22, 2)), dict(sy=1.0, sx=1.0, eye='half', hair=(-58, -40, -20, 4))]
    clip('idle', breath, [0, 1, 2, 3, 4, 5, 0, 1, 6, 3, 4, 5, 0, 1, 2, 3, 4, 5, 7, 6, 2, 3, 4, 5])
    # 딴짓: 하품, 발 구르기
    clip('yawn', [dict(sy=.97, sx=1.02, eye='half', beak_angle=-8), dict(sy=1.05, sx=.97, bend=-8, eye='shut', beak=14, beak_angle=8, hair=(-70, -52, -32, -8)),
                  dict(sy=1.12, sx=.93, bend=-16, eye='shut', beak=34, beak_angle=16, hair=(-82, -64, -44, -20)),
                  dict(sy=1.13, sx=.925, bend=-17, eye='shut', beak=38, beak_angle=17, hair=(-85, -66, -47, -24), sweat=0),
                  dict(sy=.94, sx=1.05, belly=4, eye='half', beak_angle=-12, hair=(-42, -22, 0, 24))],
         [0, 0, 1, 2, 3, 2, 3, 2, 3, 1, 4, 4, 0])
    clip('tap', [dict(eye='half', angle=-3, legs=stand()), dict(eye='half', angle=-3, sy=1.01, legs=stand(), leg_curl=(0, -38)),
                 dict(eye='half', angle=-3, look=(1, 0), sy=.99, legs=stand(), leg_curl=(0, -16))], [0, 1, 2, 0, 1, 2, 0, 0, 0, 1, 2, 0, 1, 2, 0, 0])
    # 펀치를 기다리며 움찔: 납작 웅크리고 뒤를 빤히
    clip('brace', [dict(sy=.93, sx=1.04, eye='wide', look=(-.6, 0), legs=stand(24, 24)),
                   dict(sy=.8, sx=1.12, belly=5, bend=10, eye='wide', look=(-.8, 0), legs=stand(17, 17, -8, 8), hair=(-80, -55, -28, 12)),
                   dict(sy=.79, sx=1.13, belly=6, bend=12, eye='wide', look=(-.8, .1), legs=stand(16, 16, -10, 10), hair=(-76, -50, -22, 18))], [0, 0, 1] + [2, 1] * 8)
    # 맞았다: 주먹 쪽(뒤)이 우그러지고 머리는 뒤에 남는다
    clip('hit', [dict(angle=-14, bend=-46, sy=.92, sx=1.08, belly=8, eye='wide', beak=14, beak_angle=10, legs=stand(30, 34, -50, -58), hair=(-100, -82, -64, -46), wing=(-30, 60)),
                 dict(angle=-6, bend=-60, sy=1.0, sx=1.05, belly=10, eye='wide', beak=18, beak_angle=12, legs=stand(34, 36, -62, -70), hair=(-112, -96, -78, -60), wing=(-50, 66))], [0, 1])
    # 날아오르기: 뒤로 휘날리는 머리털과 다리, 얼굴은 멍하다
    clip('fly', [dict(angle=12, at=center(12), sy=1.08, sx=.95, bend=-9, eye='wide', look=(.5, .3), beak=8, beak_angle=4, wing='none', legs=stand(34, 34, 34, 22), leg_curl=(20, 12), hair=(-92, -76, -58, -40)),
                 dict(angle=12, at=center(12), sy=1.1, sx=.94, bend=-12, eye='wide', look=(.5, .3), beak=12, beak_angle=6, wing='none', legs=stand(35, 34, 26, 34), leg_curl=(10, 26), hair=(-100, -84, -66, -48)),
                 dict(angle=12, at=center(12), sy=1.08, sx=.95, bend=-10, eye='wide', look=(.5, .3), beak=10, beak_angle=5, wing='none', legs=stand(34, 35, 20, 38), leg_curl=(4, 30), hair=(-94, -80, -62, -42)),
                 dict(angle=12, at=center(12), sy=1.06, sx=.96, bend=-7, eye='wide', look=(.5, .3), beak=7, beak_angle=3, wing='none', legs=stand(33, 34, 30, 28), leg_curl=(16, 18), hair=(-86, -70, -52, -34))])
    # 떨어지기: 머리털이 위로 서고 허공에서 발을 구른다
    fall = lambda i, la, lb, ca, cb, h: dict(angle=6, at=center(6), sy=.97, sx=1.03, bend=5, belly=3, eye='wide', look=(.3, -.0 + .8), wing='none', legs=stand(30, 30, la, lb), leg_curl=(ca, cb), hair=h, hair_len=1.25)
    clip('fall', [fall(0, 30, -28, 24, -8, (-30, -16, -4, 10)), fall(1, 8, 2, 0, 14, (-24, -10, 2, 16)),
                  fall(0, -24, 30, -8, 24, (-32, -18, -6, 6)), fall(1, 4, 6, 14, 0, (-38, -22, -10, 4))])
    # 땅이 코앞: 얼굴은 멍한데 다리만 바쁘다
    flail = lambda a, e, la, lb, bk, h: dict(angle=a, at=center(a), sy=1.02, sx=1.0, bend=a * .8, eye=e, look=(.2, .9), beak=bk, beak_angle=4, wing='none', legs=stand(34, 34, la, lb), leg_curl=(la * .6, lb * .6), hair=h, hair_len=1.35)
    clip('flail', [flail(-8, 'wide', 48, -44, 12, (-40, -22, -4, 14)), flail(4, 'wide', -20, 40, 16, (-24, -8, 8, 26)),
                   flail(10, 'wide', -46, 50, 12, (-14, 2, 18, 34)), flail(-2, 'wide', 36, -14, 16, (-34, -16, 2, 20))])
    # 엎드려 쏘아 날기: 눈은 앞만 본다. 다리는 물결친다
    dash = lambda la, lb, ca, cb, h, b: dict(LIE, angle=90, at=center(90), sy=1.1, sx=.9, bend=b, eye='wide', look=(.8, 0), beak_angle=84, legs=stand(40, 40, la, lb, 13), leg_curl=(ca, cb), hair=h, hair_len=1.2)
    clip('dash', [dash(10, -4, 0, 20, (-128, -120, -112, -104), -12), dash(2, 4, 18, 4, (-136, -126, -116, -106), -14),
                  dash(-6, 10, 26, -6, (-130, -124, -118, -110), -13), dash(4, 2, 6, 12, (-122, -114, -108, -100), -11)])
    # 날개를 펴고 활공: 심드렁하게 앞만 본다
    glide = lambda la, h, y: dict(LIE, angle=86, at=center(86, 0, y), sy=1.05, sx=.95, bend=-10, eye='half' if y else 'ring', beak_angle=82, legs=stand(36, 36, la, la, 13), hair=h)
    clip('glide', [glide(0, (-104, -92, -80, -66), 0), glide(5, (-110, -98, -86, -72), 0), glide(8, (-114, -102, -88, -76), 0), glide(3, (-108, -95, -83, -70), 0)])
    # 구르기: 공처럼 웅크린다
    ball = dict(sy=.72, sx=1.02, belly=14, bend=16, eye='ring', beak_angle=-28, legs=stand(12, 12, 20, -20, 12))
    clip('roll', [dict(ball, at=(252, 316), hair=(-86, -66, -44, -18)), dict(ball, at=(252, 316), hair=(-98, -80, -58, -34))])
    # 날갯짓: 움츠렸다가 솟구친다
    clip('flap', [dict(angle=12, at=center(12, 0, 8), sy=.86, sx=1.09, belly=6, eye='shut', beak_angle=-4, wing='none', legs=stand(22, 22, 8, -4), hair=(-44, -26, -6, 18)),
                  dict(angle=12, at=center(12, 0, -4), sy=1.18, sx=.9, bend=-6, eye='ring', beak=12, wing='none', legs=stand(38, 38, 12, 6), hair=(-104, -90, -72, -56)),
                  dict(angle=12, at=center(12), sy=1.12, sx=.93, bend=-9, eye='ring', beak=12, wing='none', legs=stand(36, 36, 24, 16), leg_curl=(14, 10), hair=(-96, -80, -62, -44))], [0, 1, 1, 2])
    # 부딪혀서 어질어질
    clip('hurt', [dict(angle=-10, at=center(-10), sy=.94, sx=1.05, bend=-22, eye='dizzy', beak=10, beak_angle=12, wing='none', legs=stand(30, 30, -40, -20), leg_curl=(-20, -10), hair=(-20, 6, 30, 56)),
                  dict(angle=6, at=center(6), sy=.98, sx=1.02, bend=-12, eye='dizzy', beak=8, beak_angle=8, wing='none', legs=stand(30, 30, -10, 16), hair=(-70, -30, 10, 34))], [0, 1] * 3)
    # 미끄러지기: 배를 깔고 멍하니
    slide = lambda la, lb, h, bk, sy: dict(LIE, angle=100, at=(150, 392), sy=sy, sx=.86, bend=-6, belly=-4, eye='ring', beak_angle=96, beak=bk, legs=stand(30, 30, la, lb, 13), leg_curl=(la, lb), hair=h, hair_len=1.15)
    clip('slide', [slide(14, -10, (-126, -112, -98, -82), 0, 1.06), slide(-8, 14, (-136, -122, -108, -92), 0, 1.09), slide(-16, 2, (-130, -118, -102, -88), 10, 1.1), slide(6, -14, (-120, -106, -92, -78), 10, 1.07)])
    # 거꾸로 꽂혔다: 뻣뻣 -> 버둥버둥 -> 축 -> 움찔
    stuck = lambda la, lb, ca, cb, b, sy=1.0: dict(angle=0, sy=sy, sx=2 - sy, bend=b, eye='ring', wing=(-58 + b, 60), legs=stand(36, 36, la, lb), leg_curl=(ca, cb), at=center(0))
    clip('stuck', [stuck(0, 0, 0, 0, 0, .86), stuck(0, 0, 0, 0, 0, 1.08), stuck(38, -34, 20, -20, 5), stuck(-30, 40, -20, 20, -5),
                   stuck(44, 40, 60, 60, 2, .97), stuck(46, 42, 66, 66, 2, .96), stuck(8, 38, 10, 60, 1)],
         [0, 1, 1, 2, 3, 2, 3, 2, 3, 2, 3, 4, 5, 5, 4, 5, 5, 6, 5, 5, 6, 5, 2, 3, 2, 3])
    # 신기록: 날개를 번쩍. 웃지는 않는다
    clip('cheer', [dict(sy=.86, sx=1.08, belly=5, eye='squint', legs=stand(18, 18, -10, 10), wing=(40, 60), hair=(-80, -56, -28, 10)),
                   dict(sy=1.12, sx=.94, eye='squint', beak=22, beak_angle=10, at=(252, 440), legs=stand(34, 34, 26, -26), leg_curl=(20, -20), wing=(-52, 72), hair=(-46, -28, -10, 10), hair_len=1.3),
                   dict(sy=1.08, sx=.96, eye='squint', beak=18, beak_angle=8, at=(252, 440), legs=stand(34, 34, -6, 6), wing=(-30, 72), hair=(-40, -20, 0, 20), hair_len=1.3)], [0, 1, 2, 1])

    with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'penguin_poses.csv'), 'w', encoding='utf-8') as f:
        for name, *v in POSES:
            f.write(f'pose,pen_{name},' + ','.join(f'{x:.3f}' for x in v) + '\n')
        for name, frames in CLIPS.items():
            f.write(f'clip,{name},' + ','.join(frames) + '\n')
