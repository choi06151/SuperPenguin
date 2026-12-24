# 트랙 파츠와 점프대 조각 카드, 레벨 표, 소리·설정 버튼, 동전과 풍선. 펭귄과 같은 펜(pen.py)과 규칙으로 그린다.
# 회색 철판·나사·번개·화살표 같은 흔한 아이콘 대신 물건 하나를 검은 덩어리로 크게 그리고, 방향은 타고 가는 펭귄으로 보여 준다.
# 실행: uv run --with pillow python docs/draw_parts.py  ->  track_* part_* shape_* deco_gap_* badge_* icon_* fx_coin fx_star fx_balloon_* splash star part_slot
from pen import *

# 트랙 파츠: 100x300(터널만 150x300, 게임은 그림 비율대로 붙인다). y=PL이 펭귄이 지나는 선이고, 얼음 길은 PL-62~PL+54다.
# back은 펭귄 뒤, front는 앞. 카드 그림(part_*)은 작게 보이므로 앞뒤를 합치지 않고 굵은 펜으로 따로 그린다.
PL = 150


def at(cx, cy, s=1.0, turn=0.0):
    """(0, 0)을 가운데로 두고 적은 점들을 옮기고 키우고 돌린다."""
    c, n = math.cos(math.radians(turn)), math.sin(math.radians(turn))
    return lambda *q: [(cx + (a[0] * c - a[1] * n) * s, cy + (a[0] * n + a[1] * c) * s) + tuple(a[2:]) for a in q]


def sheet(name, w=100, h=300, pen=5, seed=1):
    return Paper(w, h, pen, seed)


# ---------- 물건. (0, 0)을 기준으로 그려 트랙과 카드가 함께 쓴다 ----------
def coil(p, P, w):
    """눌렸다 펴지는 용수철: 한 줄로 쭉 그은 지그재그."""
    q = P((-22, 30, 1), (26, 20, 1), (-27, 6, 1), (24, -6, 1), (-23, -20, 1), (20, -32, 1))
    p.line(q, w * 2.5); p.line(q, w * .95, WHITE)


def flame(p, P, w, c=YELLOW):
    p.shape(P((-11, 6), (-13, -8), (-5, -14), (-3, -30, 1), (8, -17), (14, -4), (8, 8)), c, w)


def horseshoe(p, P, w):
    """말굽자석. 왼쪽 다리는 검다."""
    body = P((-46, -46, 1), (-20, -48, 1), (-18, -4), (-8, 14), (8, 14), (18, -4), (20, -50, 1), (47, -48, 1), (46, 4), (28, 36), (-2, 44), (-32, 34), (-47, 4))
    p.fill(body, CORAL)
    p.fill(P((-46, -46, 1), (-20, -48, 1), (-18, -4), (-8, 14, 1), (-4, 43, 1), (-32, 34), (-47, 4)), INK)
    p.line(body, w, closed=True)
    for q in (((-47, -46, 1), (-19, -48, 1), (-19, -24, 1), (-47, -22, 1)), ((20, -50, 1), (47, -48, 1), (47, -24, 1), (19, -26, 1))):
        p.shape(P(*q), WHITE, w)


def coin(p, P, w, c=YELLOW):
    p.shape(P((-17, 2), (-12, -13), (2, -17), (15, -9), (17, 5), (8, 16), (-7, 16)), c, w); p.line(P((-1, -6), (1, 7)), w)


def balloon(p, x, y, r, c, w, lean=0.0):
    p.fill([(x - r * .16, y + r * 1.32, 1), (x + r * .02, y + r * 1.02, 1), (x + r * .24, y + r * 1.34, 1)], INK)
    p.shape([(x, y + r * 1.1), (x - r * .74, y + r * .5), (x - r * .96 + lean, y - r * .3), (x - r * .4 + lean, y - r * 1.02), (x + r * .42 + lean, y - r * .98), (x + r * .97 + lean, y - r * .2), (x + r * .68, y + r * .56)], c, w)
    if c == INK:
        p.line([(x - r * .5, y - r * .3), (x - r * .24, y - r * .62)], w * .9, WHITE)


def grump(p, P, w):
    """구름의 검은 배."""
    p.shape(P((-46, 22), (-52, 2), (-36, -14, 1), (-26, -32), (-4, -36), (12, -22, 1), (30, -28), (50, -8), (48, 18), (28, 28), (2, 24), (-20, 30)), WHITE, w)


def rider(p, x, y, s, turn=0.0, w=8):
    """배로 미끄러지는 펭귄. 오른쪽이 머리다. (0, 0)이 배가 닿는 자리."""
    P = at(x, y, s, turn)
    for a, b in (((-28, -10), (-46, -18)), ((-26, -5), (-45, -5))):
        p.line(P(a, b), w * .9)
    for a, b in (((8, -33), (-4, -46)), ((16, -36), (10, -51)), ((25, -36), (26, -51))):
        p.line(P(a, b), w * .8)
    p.fill(P((-34, -8), (-20, -26), (4, -35), (28, -38), (42, -26), (38, -8), (20, 1), (-14, 1)), INK)
    p.fill(P((-20, -3), (0, -14), (24, -10), (32, -5), (14, 0)), WHITE)
    p.shape(P((38, -30, 1), (60, -22, 1), (39, -15, 1)), TAN, w * .6)
    e, = P((26, -24)); p.ring(e[0], e[1], 7 * s, w * .62)


# ---------- 파츠 ----------
def spring():
    p = sheet('spring', seed=101); coil(p, at(50, PL - 24), 5)
    p.shape([(8, PL - 72, 1), (90, PL - 76, 1), (95, PL - 60, 1), (5, PL - 57, 1)], CORAL); p.save('track_spring_back')
    p = sheet('spring', seed=102)  # 받침이 눌릴까 봐 올려다본다
    p.fill([(8, PL + 8, 1), (93, PL + 5, 1), (88, PL + 52, 1), (13, PL + 54, 1)], INK)
    p.ring(42, PL + 27, 8, 4.4); p.ring(60, PL + 26, 7, 4.2); p.save('track_spring_front')
    p = Paper(200, 200, 11, 103)
    p.leg(74, 172, 18, 14, 0, 10); p.leg(122, 172, 18, 14, 0, 10)
    coil(p, at(100, 88, 1.55), 9)
    p.shape([(26, 14, 1), (172, 6, 1), (180, 36, 1), (20, 42, 1)], CORAL)
    p.fill([(36, 128, 1), (166, 122, 1), (160, 180, 1), (42, 182, 1)], INK)
    p.ring(86, 152, 12, 8); p.ring(116, 151, 10, 8); p.save('part_spring')


def hoop():
    """서커스의 불타는 고리. 뜨거우니까 빨리 지나간다."""
    def arc(side, cx, cy, rx, ry):
        return [(cx + side * rx * math.sin(math.radians(a)), cy - ry * math.cos(math.radians(a))) for a in range(0, 181, 20)]
    def ring(p, side, cx, cy, rx, ry, w):
        q = arc(side, cx, cy, rx, ry); p.line(q, w * 3.1); p.line(q, w * 1.25, CORAL)
    p = sheet('hoop', seed=111)
    for x, y, s, t in ((62, PL - 132, .62, 8), (82, PL - 94, .7, 34), (88, PL - 42, .62, 58)):
        flame(p, at(x, y, s, t), 4.6)
    ring(p, 1, 50, PL - 42, 26, 86, 5); p.save('track_ice_ramp_back')
    p = sheet('hoop', seed=112)
    p.line([(46, PL + 40), (26, PL + 62)], 7); p.line([(54, PL + 40), (76, PL + 61)], 7)
    for x, y, s, t in ((36, PL - 130, .7, -12), (16, PL - 88, .66, -38), (14, PL - 34, .74, -56)):
        flame(p, at(x, y, s, t), 4.6)
    ring(p, -1, 50, PL - 42, 26, 86, 5); p.save('track_ice_ramp_front')
    p = Paper(200, 200, 11, 113)
    p.line([(88, 168), (62, 192)], 12); p.line([(112, 168), (140, 191)], 12)
    for x, y, s, t in ((40, 56, 1.25, -48), (76, 30, 1.35, -14), (124, 32, 1.2, 14), (160, 62, 1.3, 46), (26, 112, 1.05, -78), (174, 116, 1.1, 82)):
        flame(p, at(x, y, s, t), 8)
    q = p.blob(100, 104, 58, 62, .2); p.line(q, 30, closed=True); p.line(q, 11, CORAL, closed=True); p.save('part_ice_ramp')


def door():
    """벌컥 열리는 문. 부딪히면 핑그르르 돈다."""
    p = sheet('door', seed=121)
    p.fill([(68, PL - 128, 1), (84, PL - 129, 1), (86, PL - 30, 1), (70, PL - 30, 1)], INK)
    p.shape([(38, PL - 116, 1), (70, PL - 124, 1), (70, PL - 32, 1), (40, PL - 40, 1)], CORAL); p.save('track_spin_gate_back')
    p = sheet('door', seed=122)
    p.fill([(8, PL - 124, 1), (24, PL - 125, 1), (26, PL + 44, 1), (8, PL + 46, 1)], INK)
    p.fill([(2, PL - 138, 1), (94, PL - 146, 1), (95, PL - 126, 1), (3, PL - 118, 1)], INK); p.line([(16, PL - 129), (52, PL - 132)], 4.4, WHITE)
    p.shape([(24, PL - 108, 1), (52, PL - 92, 1), (50, PL + 44, 1), (25, PL + 34, 1)], CORAL)
    p.ring(38, PL - 62, 6.5, 4.2); p.fill(p.blob(44, PL - 14, 4.5, 5), INK); p.line([(32, PL + 2), (43, PL + 6)], 4.4); p.save('track_spin_gate_front')
    p = Paper(200, 200, 11, 123)
    p.fill([(30, 30, 1), (146, 22, 1), (150, 188, 1), (28, 190, 1)], INK)
    p.fill([(52, 52, 1), (128, 47, 1), (130, 190, 1), (50, 190, 1)], WHITE)
    p.shape([(52, 50, 1), (112, 66, 1), (112, 194, 1), (50, 182, 1)], CORAL)
    p.ring(82, 96, 11, 8); p.fill(p.blob(99, 134, 8, 9), INK)
    p.line([(150, 62), (178, 72), (184, 96), (166, 108)], 9); p.line([(182, 124), (190, 142), (178, 154)], 9)
    p.save('part_spin_gate')


def tunnel():
    """얼음 굴. 나가는 쪽은 고드름 이빨이 난 입이다."""
    p = sheet('tunnel', 150, seed=131)
    p.fill([(12, PL + 6, 1), (10, PL - 50), (28, PL - 84), (124, PL - 88), (140, PL - 50), (141, PL + 6, 1)], INK); p.save('track_tunnel_back')
    p = sheet('tunnel', 150, seed=132)
    p.shape([(8, PL + 60, 1), (5, PL - 30), (18, PL - 84), (46, PL - 98), (104, PL - 100), (124, PL - 84, 1), (108, PL - 40), (106, PL + 14), (114, PL + 62, 1)], WHITE)
    for q in (((8, PL - 42), (56, PL - 46), (106, PL - 44)), ((7, PL + 10), (60, PL + 7), (105, PL + 9)), ((44, PL - 96), (42, PL - 47)), ((78, PL - 46), (77, PL + 6)), ((32, PL - 44), (30, PL + 8)), ((56, PL + 10), (54, PL + 58))):
        p.line(q, 4.4)
    p.fill([(104, PL - 100), (128, PL - 98), (146, PL - 86, 1), (126, PL - 40), (124, PL + 14), (132, PL + 62, 1), (112, PL + 62, 1), (104, PL + 14), (106, PL - 40), (122, PL - 84, 1)], INK)
    p.shape([(113, PL - 62, 1), (127, PL - 58, 1), (113, PL - 34, 1)], WHITE, 3.6); p.shape([(109, PL - 32, 1), (123, PL - 28, 1), (111, PL - 6, 1)], WHITE, 3.6)
    p.stare(90, PL - 74, 11, (.7, .4), .42, 4.6); p.save('track_tunnel_front')
    p = Paper(200, 200, 11, 133)
    p.shape([(10, 182, 1), (12, 96), (44, 34), (112, 20), (172, 46), (194, 108), (192, 182, 1)], WHITE)
    for q in (((16, 98), (50, 96)), ((14, 142), (50, 140)), ((36, 98), (34, 138)), ((74, 28), (80, 58)), ((140, 30), (132, 58))):
        p.line(q, 8)
    p.fill([(52, 184, 1), (54, 112), (92, 66), (138, 70), (166, 118), (166, 184, 1)], INK)
    for x, y, h in ((78, 82, 38), (106, 68, 30), (136, 74, 44)):
        p.fill([(x - 11, y, 1), (x + 11, y - 3, 1), (x + 1, y + h, 1)], WHITE)
    p.ring(98, 146, 11, 8); p.ring(126, 145, 9, 8); p.save('part_tunnel')


def cannon():
    def barrel(p, P, w):
        for q in (((-40, -20), (-54, -34), (-50, -50)),):
            p.line(P(*q), w)
        flame(p, at(*P((-50, -52))[0], w / 9, 8), w * .8)
        p.fill(P((-46, -14), (-34, -34), (34, -52, 1), (38, 40, 1), (-32, 32), (-48, 12)), INK)
        p.fill(P((2, -42, 1), (16, -46, 1), (18, 37, 1), (4, 35, 1)), CORAL)
        p.shape(P((32, -62, 1), (52, -64, 1), (55, 50, 1), (34, 50, 1)), YELLOW, w)
        a, = P((-34, -4)); b, = P((-9, -4)); k = w / 5  # 쏘기 직전이라 질끈
        p.squint(*a, 6 * k, 1, WHITE, w * .8); p.squint(*b, 6 * k, -1, WHITE, w * .8)
    p = sheet('cannon', seed=141); p.fill(p.blob(92, PL - 42, 8, 50), INK); p.save('track_cannon_back')
    p = sheet('cannon', seed=142); barrel(p, at(50, PL - 36, .8), 5)
    p.shape(p.blob(40, PL + 32, 26, 26, .4), TAN, 6)
    for q in (((40, PL + 10), (41, PL + 54)), ((19, PL + 33), (62, PL + 31))):
        p.line(q, 4.6)
    p.save('track_cannon_front')
    p = Paper(200, 200, 11, 143); barrel(p, at(108, 98, 1.3, -10), 10)
    p.shape(p.blob(82, 150, 38, 38, .4), TAN, 11); p.line([(82, 118), (83, 182)], 8); p.line([(50, 151), (114, 148)], 8); p.save('part_cannon')


def cushion():
    """받아 주려고 두 팔을 들고 있는 구름."""
    p = sheet('cushion', seed=151)
    for q in (((22, PL + 14), (10, PL - 34), (18, PL - 66)), ((78, PL + 14), (92, PL - 36), (86, PL - 70))):
        p.line(q, 7)
    p.shape(p.blob(18, PL - 72, 11, 10, .3), WHITE); p.shape(p.blob(86, PL - 77, 10, 11, .9), WHITE); p.save('track_cloud_back')
    p = sheet('cushion', seed=152); grump(p, at(50, PL + 30, .92), 5)
    p.squint(38, PL + 28, 7, 1, INK, 4.8); p.squint(62, PL + 27, 7, -1, INK, 4.8); p.line([(44, PL + 44), (50, PL + 41), (57, PL + 45)], 4.4); p.save('track_cloud_front')
    p = Paper(200, 200, 11, 153)
    p.leg(78, 158, 28, 15, 0, 10); p.leg(118, 158, 28, 15, 0, 10)
    p.line([(40, 104), (18, 66), (28, 34)], 12); p.line([(164, 104), (186, 64), (176, 30)], 12)
    p.shape(p.blob(28, 28, 17, 16, .3), WHITE); p.shape(p.blob(174, 25, 16, 17, .9), WHITE)
    grump(p, at(100, 122, 1.62), 11)
    p.squint(80, 116, 14, 1, INK, 10); p.squint(122, 114, 13, -1, INK, 10); p.line([(90, 146), (101, 140), (112, 147)], 9); p.save('part_cloud')


def magnet():
    p = sheet('magnet', seed=161); p.line([(50, PL - 10), (50, PL - 52)], 9)
    horseshoe(p, at(50, PL - 84, .92, 6), 5); coin(p, at(24, PL - 138, .62), 4.4); p.save('track_magnet_back')
    p = sheet('magnet', seed=162)
    p.fill([(18, PL + 22, 1), (82, PL + 18, 1), (90, PL + 56, 1), (10, PL + 58, 1)], INK); p.line([(26, PL + 36), (48, PL + 35)], 4.6, WHITE); p.line([(26, PL + 46), (40, PL + 45)], 4.6, WHITE); p.save('track_magnet_front')
    p = Paper(200, 200, 11, 163); horseshoe(p, at(98, 118, 1.62, 8), 11); coin(p, at(66, 24, 1.15), 8.5); coin(p, at(150, 34, 1.0, 20), 8.5); p.save('part_magnet')


def balloons():
    """돌멩이가 풍선 세 개에 끌려 올라간다."""
    p = sheet('balloons', seed=171)
    for q in (((22, PL - 70), (36, PL - 30), (50, PL + 22)), ((52, PL - 94), (52, PL - 30), (50, PL + 22)), ((80, PL - 66), (66, PL - 24), (50, PL + 22))):
        p.line(q, 4)
    balloon(p, 23, PL - 92, 19, YELLOW, 5, -2); balloon(p, 78, PL - 88, 18, INK, 5, 2); balloon(p, 51, PL - 118, 22, CORAL, 5); p.save('track_balloon_back')
    p = sheet('balloons', seed=172)
    p.shape([(16, PL + 50), (20, PL + 28), (42, PL + 14), (68, PL + 18), (86, PL + 38), (82, PL + 56), (50, PL + 61)], WHITE)
    p.stare(44, PL + 34, 7.5, (0, -.8), 0, 4.2); p.stare(62, PL + 35, 6.8, (0, -.8), 0, 4.2); p.save('track_balloon_front')
    p = Paper(200, 200, 11, 173)
    for q in (((44, 90), (70, 124), (98, 152)), ((104, 78), (102, 112), (98, 152)), ((160, 96), (132, 126), (98, 152))):
        p.line(q, 7)
    balloon(p, 42, 66, 33, YELLOW, 10, -4); balloon(p, 160, 70, 31, INK, 10, 4); balloon(p, 102, 46, 39, CORAL, 10)
    p.shape([(58, 182), (64, 156), (92, 142), (126, 148), (142, 172), (128, 192), (88, 194)], WHITE); p.stare(90, 168, 11, (0, -.8), 0, 7); p.stare(115, 168, 10, (0, -.8), 0, 7); p.save('part_balloon')


def megaphone():
    def horn(p, P, w):
        p.fill(P((-46, -14, 1), (-28, -17, 1), (-26, 15, 1), (-45, 13, 1)), INK)
        p.shape(P((-28, -17, 1), (18, -40, 1), (24, 38, 1), (-26, 15, 1)), YELLOW, w)
        p.shape(P((18, -48, 1), (32, -50, 1), (38, 46, 1), (24, 47, 1)), INK, w)
        for q in (((44, -26), (62, -38)), ((48, -2), (70, -3)), ((46, 22), (64, 33))):
            p.line(P(*q), w * 1.2)
    p = sheet('megaphone', seed=181); p.line([(44, PL + 6), (42, PL - 74)], 9); horn(p, at(42, PL - 92, .78, -8), 5); p.save('track_booster_back')
    p = sheet('megaphone', seed=182)
    p.shape([(20, PL + 20, 1), (76, PL + 15, 1), (80, PL + 46, 1), (24, PL + 51, 1)], CORAL); p.line([(34, PL + 30), (64, PL + 27)], 4.4); p.line([(35, PL + 40), (54, PL + 38)], 4.4); p.save('track_booster_front')
    p = Paper(200, 200, 11, 183); p.line([(76, 120), (66, 160), (82, 186)], 14); horn(p, at(82, 92, 1.56, -10), 11); p.save('part_booster')


# ---------- 점프대 조각 카드. 화살표 대신 펭귄이 탄다 ----------
def road(p, pts, w=30):
    p.line(pts, w); p.line(pts, w - 17, AQUA)


def pieces():
    p = Paper(200, 200, 10, 201)  # 곧은 길. 카드마다 경사각만큼 돌려서 쓴다
    road(p, [(16, 146), (184, 143)]); rider(p, 104, 126, 1.45); p.save('shape_flat')
    p = Paper(200, 200, 10, 202)  # 끊어진 다리
    for q in (((6, 122, 1), (58, 120, 1), (48, 140, 1), (62, 152, 1), (46, 176, 1), (6, 178, 1)), ((194, 120, 1), (142, 122, 1), (152, 138, 1), (138, 152, 1), (150, 178, 1), (194, 176, 1))):
        p.shape(q, AQUA)
    p.shape([(92, 168, 1), (108, 162, 1), (106, 180, 1)], WHITE, 7); rider(p, 58, 100, 1.2, -16); p.save('shape_gap')
    p = Paper(200, 200, 10, 203)  # 골짜기
    road(p, [(16, 40), (30, 104), (62, 156), (104, 168), (146, 148), (172, 98), (182, 44)]); rider(p, 128, 138, 1.15, -38); p.save('shape_bowl')
    p = Paper(200, 200, 10, 204)  # 낙타등
    road(p, [(10, 172), (34, 134), (58, 112), (82, 134), (102, 164), (122, 134), (146, 110), (170, 136), (190, 170)]); rider(p, 54, 92, 1.1, -10); p.save('shape_hump')
    p = Paper(200, 200, 10, 205)  # 수직 낙하
    road(p, [(10, 44), (50, 44), (70, 56), (76, 84), (80, 142), (96, 168), (128, 176), (190, 176)]); rider(p, 100, 100, 1.3, 86); p.save('shape_cliff')
    p = Paper(200, 200, 10, 206)  # 루프
    road(p, [(8, 176), (192, 174)]); p.line(p.blob(100, 104, 60, 60, .2), 28, closed=True); p.line(p.blob(100, 104, 60, 60, .2), 12, AQUA, closed=True); p.line([(20, 176), (180, 174)], 13, AQUA)
    rider(p, 104, 146, .95, -8); p.save('shape_loop')
    p = Paper(200, 200, 10, 207)  # 큰 루프. 오른쪽 위는 가격표가 가리므로 펭귄은 왼쪽 벽에서 내려온다
    road(p, [(4, 186), (196, 184)], 24); q = p.blob(100, 98, 84, 80, .2); p.line(q, 24, closed=True); p.line(q, 9, AQUA, closed=True); p.line([(16, 186), (184, 184)], 9, AQUA)
    rider(p, 34, 100, 1.05, 88); p.save('shape_bigloop')
    p = Paper(200, 200, 10, 208)  # 회오리
    q = [(8, 74), (52, 92), (92, 80), (98, 44), (68, 28), (46, 56), (62, 108), (112, 138), (154, 118), (150, 84), (122, 82), (108, 118), (134, 164), (190, 184)]
    p.line(q, 24); p.line(q, 9, AQUA); rider(p, 158, 164, 1.0, 26); p.save('shape_twist')


# ---------- 점프대에 덧그리는 끊어진 자리와 기둥. 색은 점프대 띠(draw_art.py)와 같다 ----------
def gap():
    p = Paper(90, 300, 5, 211)  # 삐딱한 나무 표지: 떨어지는 펭귄
    p.line([(26, PL - 56), (22, PL - 100)], 8)
    p.shape([(4, PL - 140, 1), (50, PL - 146, 1), (53, PL - 100, 1), (7, PL - 96, 1)], TAN)
    p.fill([(20, PL - 124), (32, PL - 132), (40, PL - 120), (34, PL - 107), (24, PL - 108)], INK); p.ring(32, PL - 119, 3.4, 2.4); p.line([(21, PL - 128), (14, PL - 133)], 3.4); p.line([(26, PL - 131), (23, PL - 138)], 3.4)
    p.save('deco_gap_back')
    p = Paper(90, 300, 5, 212); x = 45  # 부서진 단면. 오른쪽이 허공이다
    for y0, y1, c, a, b in ((PL - 62, PL - 14, '#8cc4e0', 6, 16), (PL - 14, PL + 12, '#7fdcf5', 16, 4), (PL + 12, PL + 54, '#e3f4fb', 4, 18)):
        q = [(x - 8, y0, 1), (x + a, y0, 1), (x + a + 9, y0 + (y1 - y0) * .35, 1), (x + min(a, b) - 4, y0 + (y1 - y0) * .7, 1), (x + b, y1, 1), (x - 8, y1, 1)]
        p.fill(q, c); p.line(q[1:5], 6)
    for px, py in ((72, PL + 30), (80, PL - 22)):
        p.shape([(px, py, 1), (px + 9, py + 5, 1), (px + 3, py + 13, 1)], WHITE, 4)
    p.save('deco_gap_front')
    p = Paper(60, 128, 6, 213)  # 받침 기둥. 세로로 이어 붙이므로 위아래 끝이 맞아야 한다
    p.fill([(8, -4, 1), (52, -4, 1), (52, 132, 1), (8, 132, 1)], '#c4e3f1')
    for x, a in ((8, 0), (52, 2)):
        p.line([(x + 2.2 * math.sin(a + 2 * math.pi * y / 128), y) for y in range(-16, 145, 8)], 7, amp=0)
    p.line([(16, 44), (30, 52), (26, 64)], 4.6); p.line([(46, 104), (34, 110)], 4.6); p.save('ramp_pillar')


# ---------- 자잘한 것 ----------
def bits():
    digits = {2: [(21, 25), (31, 18), (40, 26), (32, 36), (20, 46, 1), (42, 45)], 3: [(20, 20), (32, 17), (39, 24), (28, 31, 1), (40, 38), (31, 47), (19, 43)],
              4: [(36, 48), (34, 17, 1), (18, 37, 1), (43, 36)], 5: [(40, 18), (24, 18, 1), (21, 31, 1), (35, 29), (40, 39), (31, 47), (19, 43)]}
    for n, q in digits.items():
        p = Paper(60, 64, 5.6, 220 + n); p.shape(p.blob(30, 32, 25, 26, n), {2: WHITE, 3: AQUA, 4: YELLOW, 5: CORAL}[n]); p.line(q, 6.4); p.save(f'badge_{n}')
    for name, on in (('icon_sound_on', True), ('icon_sound_off', False)):
        p = Paper(100, 100, 6, 230)
        p.shape([(28, 38, 1), (56, 16, 1), (60, 84, 1), (28, 62, 1)], YELLOW if on else WHITE); p.fill([(8, 36, 1), (31, 34, 1), (32, 66, 1), (10, 65, 1)], INK)
        if on:
            p.line([(70, 38), (76, 49), (70, 62)], 7); p.line([(80, 24), (92, 48), (81, 76)], 7)
        else:  # 입에 붙인 반창고처럼 짝짝이 가위표
            p.line([(69, 38), (93, 63)], 7.4); p.line([(92, 36), (70, 65)], 7.4)
        p.save(name)
    p = Paper(100, 100, 6, 231)  # 톱니: 이가 하나씩 다르게 생겼다
    q = []
    for a, r, w in ((-92, 45, 11), (-44, 42, 13), (-2, 46, 10), (42, 43, 12), (88, 45, 13), (134, 41, 11), (180, 46, 12), (226, 43, 11)):
        for t, d in ((-w - 6, 31), (-w, r), (w, r - 1), (w + 5, 30)):
            q.append((50 + d * math.cos(math.radians(a + t)), 50 + d * math.sin(math.radians(a + t)), 1))
    p.fill(q, INK); p.shape(p.blob(50, 50, 16, 15, .5), YELLOW, 1); p.line([(27, 42), (33, 32)], 4.6, WHITE); p.save('icon_settings')
    p = Paper(96, 96, 5.6, 232)  # 동전: 복주머니에 든 것과 같은 돈
    p.shape([(8, 50), (16, 22), (44, 8), (74, 18), (89, 46), (78, 76), (50, 89), (20, 78)], YELLOW)
    p.fill([(8, 50), (16, 22), (34, 11, 1), (24, 34), (24, 62), (38, 87, 1), (20, 78)], INK)
    p.line([(36, 34, 1), (43, 62, 1), (53, 40, 1), (62, 61, 1), (71, 33, 1)], 5.6); p.line([(34, 47), (75, 45)], 4.8); p.save('fx_coin')
    p = Paper(80, 82, 5, 233)
    p.shape([(42, 6, 1), (51, 30, 1), (76, 31, 1), (56, 47, 1), (62, 74, 1), (40, 57, 1), (17, 72, 1), (25, 46, 1), (5, 29, 1), (32, 29, 1)], WHITE); p.save('fx_star')
    p = Paper(48, 48, 5, 236)  # 우주의 별: 팔 길이가 다른 십자
    p.line([(9, 26), (39, 22)], 4.6, WHITE); p.line([(23, 6), (25, 42)], 4.6, WHITE); p.save('star')
    p = Paper(80, 100, 5, 234); p.shape([(44, 8, 1), (56, 38), (70, 62), (58, 86), (32, 89), (13, 70), (22, 42)], AQUA); p.save('splash')
    p = Paper(60, 60, 5, 235); p.shape(p.blob(30, 30, 20, 19, .5), YELLOW, 5); p.line([(30, 21), (30.5, 39)], 5); p.line([(21, 30.5), (39, 29.5)], 5); p.save('part_slot')
    for i, (c, lean) in enumerate(((CORAL, 0), (INK, -16), (YELLOW, 16))):  # 나는 동안 매달리는 풍선. 그림 아래 끝이 끈을 묶은 곳이다
        p = Paper(100, 180, 5, 240 + i); p.line([(50 + lean, 66), (50 + lean * .1, 120), (50, 177)], 4); balloon(p, 50 + lean, 38, 26, c, 5, lean * .15); p.save(f'fx_balloon_{i}')


if __name__ == '__main__':
    for draw in (spring, hoop, door, tunnel, cannon, cushion, magnet, balloons, megaphone, pieces, gap, bits):
        draw()
