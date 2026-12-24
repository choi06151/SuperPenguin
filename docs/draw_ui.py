# 화면(UI) 그림. pen.py의 펜으로 손으로 자른 종이처럼 그린다. 판은 깊은 바다색, 카드는 흰 종이, 빨강은 발사, 노랑은 살 수 있는 값에만 쓴다.
# 늘리지 않고 제 크기로 쓰는 그림과(ui_*), 크기에 맞춰 늘리는 160x160 조각(panel, button, button_go, field, ui_sea. 테두리 45)이 있다.
# draw_stage.py·draw_parts.py가 만든 그림에서 아이콘을 잘라 오므로 그 뒤에 실행한다.
from pen import *

SEA, DEEP = '#2d6c92', '#1c4660'
GREY, PALE = '#d3d2cd', '#e9e8e3'  # 살 수 없는 카드와 그 가격표


def art(name, w, h):
    """이미 있는 그림의 여백을 잘라 w x h 안에 맞춘다."""
    a = Image.open(os.path.join(OUT, name + '.png')).convert('RGBA')
    a = a.crop(a.getbbox())
    r = min(w / a.width, h / a.height)
    return a.resize((round(a.width * r * K), round(a.height * r * K)), Image.LANCZOS)


def stick(p, a, cx, cy, angle=0):
    if angle:
        a = a.rotate(angle, Image.BICUBIC, expand=True)
    p.img.alpha_composite(a, (max(0, round(cx * K - a.width / 2)), max(0, round(cy * K - a.height / 2))))
    return p


def slab(name, w, h, color, seed, pen=7, skew=(0, 0, 0, 0), shadow=0, wild=6):
    """손으로 자른 종이 한 장. w x h 안에 꽉 차고, 모서리마다 어긋남이 다르다. shadow는 아래로 비치는 검은 두께."""
    r = random.Random(seed)
    m = pen / 2 + wild / 2 + 2
    j = lambda a=wild / 2: r.uniform(-a, a)
    b = h - m - shadow
    q = [(m + j(), m + j() + skew[0], 1), (w * .45, m + j(2) + (skew[0] + skew[1]) / 2), (w - m + j(), m + j() + skew[1], 1), (w - m + j(1.5), h * .5),
         (w - m + j(), b + j() + skew[2], 1), (w * .55, b + j(2) + (skew[2] + skew[3]) / 2), (m + j(), b + j() + skew[3], 1), (m + j(1.5), h * .5)]
    p = Paper(w, h, pen, seed)
    if shadow:
        p.shape([(x[0], x[1] + shadow) + x[2:] for x in q], INK)
    p.shape(q, color)
    return p.save(name) if name else p


def sliced(name, color, seed, pen=7, shadow=0, fold=False):
    """늘려 쓰는 종이. 어긋남은 모서리 45px 안에만 두어 가운데가 늘어나도 선이 곧다."""
    r = random.Random(seed)
    t, l, rt, b = pen / 2 + 5, pen / 2 + 4, 160 - pen / 2 - 4, 160 - pen / 2 - 4 - shadow
    j = lambda: r.uniform(-3.5, 3.5)
    q = [(l + j(), t + j(), 1), (46, t), (114, t), (rt + j(), t + j(), 1), (rt, 46), (rt, 112), (rt + j(), b + j(), 1), (114, b), (46, b), (l + j(), b + j(), 1), (l, 112), (l, 46)]
    p = Paper(160, 160, pen, seed)
    if shadow:
        p.shape([(x[0], x[1] + shadow) + x[2:] for x in q], INK)
    p.shape(q, color)
    p.save(name)


def tag(name, color, seed):
    """강화 카드의 가격표. 왼쪽이 뾰족하고 끈을 꿰는 구멍이 있다."""
    p = Paper(196, 72, 6, seed)
    p.shape([(8, 38, 1), (32, 11, 1), (110, 9), (189, 5, 1), (186, 34), (190, 63, 1), (100, 65), (33, 66, 1)], color)
    p.shape(p.blob(34, 38, 6, 6), WHITE, 4)
    p.save(name)


def launch():
    """발사 버튼. 펀치 기계의 주먹이 화면 왼쪽 밖에서 뻗어 나온다. 두근거려도 잘린 끝이 보이지 않게 팔을 60px 더 그린다."""
    p = Paper(1000, 236, 9, 7)
    arm = [(0, 106, 1), (120, 92), (230, 78, 1), (238, 146, 1), (120, 160), (0, 174, 1)]
    p.fill(arm, WHITE)
    p.line(arm[:3])
    p.line(arm[3:])
    for x in (22, 62, 102, 142, 182):
        y = 142 - x * .125
        p.line([(x - 10, y - 30), (x + 12, y - 2, 1), (x - 4, y + 33)], 7)
    q = [(236, 60, 1), (320, 50), (580, 54), (902, 32, 1), (924, 112), (904, 188, 1), (660, 180), (400, 194), (236, 188, 1)]
    p.shape([(x[0] + 4, x[1] + 18) + x[2:] for x in q], INK)
    p.shape(q, CORAL)
    p.line([(848, 66), (876, 59)], 7, WHITE)
    p.line([(836, 88), (890, 78)], 7, WHITE)
    fist = art('punch_fist_0', 400, 170)
    fist = fist.crop((round(fist.width * .455), 0, fist.width, fist.height))  # 팔은 위에서 길게 그렸다
    stick(p, fist, 280, 122, 6).save('ui_launch')


def shop():
    p = Paper(1120, 440, 8, 11)
    e = [(-20, 19, 1), (150, 16), (430, 20), (770, 16), (1140, 19, 1)]
    p.fill(e + [(1140, 460, 1), (-20, 460, 1)], SEA)
    p.line(e)
    p.save('ui_shop')


def tabs():
    for name, w, h, color, top in (('ui_tab_on', 364, 96, SEA, 8), ('ui_tab_off', 340, 84, DEEP, 9)):
        p = Paper(w, h, 8, 50)
        q = [(7, h + 20, 1), (17, top + 4, 1), (w * .5, top), (w - 22, top + 6, 1), (w - 7, h + 20, 1)]
        p.shape(q, color)
        if color == DEEP:
            p.d.rectangle((0, (h - 10) * K, w * K, h * K), fill=(0, 0, 0, 0))  # 고르지 않은 탭은 판의 윗선 위에서 끝난다
        p.save(name)


def arrow(name, flip, seed):
    p = Paper(130, 150, 9, seed)
    q = [(114, 44, 1), (62, 45, 1), (66, 12, 1), (10, 74, 1), (64, 138, 1), (61, 105, 1), (116, 107, 1), (111, 75)]
    p.shape([(130 - x[0], x[1] + 2) + x[2:] for x in q][::-1] if flip else q, WHITE)
    p.save(name)


def ramp():
    """슬라이드 높이기: 슬라이드 한 토막과 위쪽 화살표."""
    p = Paper(130, 124, 6, 4)
    q = [(8, 24), (46, 31), (74, 74), (120, 82)]
    p.line([(24, 52), (25, 116)], 8)
    p.line([(62, 98), (62, 116)], 8)
    p.fill([(8, 24, 1), (46, 31), (74, 74), (120, 82, 1), (120, 108, 1), (64, 100), (34, 58), (8, 52, 1)], '#7fdcf5')
    p.line(q)
    p.line([(8, 52), (34, 58), (64, 100), (120, 108)])
    p.line([(8, 24), (8, 52)])
    p.line([(120, 82), (120, 108)])
    p.shape([(92, 62, 1), (92, 36, 1), (79, 36, 1), (98, 9, 1), (118, 38, 1), (105, 37, 1), (105, 63, 1)], YELLOW, 5)
    p.save('ui_icon_length')


def icons():
    ramp()
    for name, src, angle in (('punch', 'punch_fist_0', 6), ('gold', 'look_pouch_12', -4), ('body', 'meal_fish', 5), ('tailwind', 'look_wind_0', 0),
                             ('wing', 'look_wing_3', -4), ('jet', 'look_jet_3', 5), ('flap', 'wing_penguin', 12)):
        stick(Paper(130, 124, 6, 1), art(src, 122, 114), 65, 62, angle).save('ui_icon_' + name)


def gauge():
    """비행 중 구간 막대의 선. 칸 색은 화면에서 이 뒤에 깐다. 칸을 나누는 선은 저마다 조금씩 기울었다."""
    p = Paper(944, 76, 7, 17)
    p.line([(9, 13, 1), (300, 9), (640, 12), (934, 8, 1), (936, 40), (933, 67, 1), (620, 65), (310, 68), (10, 64, 1), (8, 40)], closed=True)
    r = random.Random(5)
    for i in range(1, 8):
        x = 12 + 115 * i
        p.line([(x + r.uniform(-4, 4), 12), (x + r.uniform(-4, 4), 65)], 5)
    p.save('ui_gauge')


def receipt():
    """결과 영수증: 뜯긴 아래 끝(panel의 아랫변을 덮는다), 점선, 번 돈을 적는 종이."""
    p = Paper(760, 56, 7, 23)
    teeth = [(8, 30, 1)] + [(8 + 744 * i / 31, 44 + (-1) ** i * 9 + p.rnd.uniform(-2, 2), 1) for i in range(1, 31)] + [(752, 30, 1)]
    p.fill([(8, -4, 1)] + teeth + [(752, -4, 1)], WHITE)
    p.line([(8, -6, 1)] + teeth + [(752, -6, 1)])
    p.save('ui_receipt_edge')
    p = Paper(640, 12, 5, 29)
    for i in range(16):
        p.line([(10 + i * 40, 6 + p.rnd.uniform(-1, 1)), (32 + i * 40, 6 + p.rnd.uniform(-1, 1))], 5)
    p.save('ui_dash')
    slab('ui_cash', 300, 76, YELLOW, 104, 6, (2, -3, 2, -2))


def award():
    """새 칭호의 상장: 위 가운데를 압정으로 꽂은 종이, 안쪽 노란 테두리, 오른쪽 아래의 리본 메달."""
    p = slab(None, 700, 372, WHITE, 111, 7, (3, -4, 3, -3))
    p.line([(30, 34, 1), (350, 30), (668, 33, 1), (671, 186), (667, 338, 1), (350, 342), (32, 339, 1), (28, 186)], 6, YELLOW, closed=True)
    p.shape([(566, 270, 1), (552, 350, 1), (578, 334, 1), (597, 354, 1), (602, 276, 1)], CORAL, 6)
    p.shape([(608, 276, 1), (614, 354, 1), (632, 334, 1), (656, 348, 1), (640, 268, 1)], CORAL, 6)
    p.shape(p.blob(604, 254, 47, 46, .07), YELLOW, 7)
    p.shape(p.blob(604, 254, 29, 28, .05), WHITE, 5)
    p.shape(p.blob(350, 20, 12, 11, .05), CORAL, 5)
    p.save('ui_award')


if __name__ == '__main__':
    for n, c, s in (('panel', WHITE, 61), ('field', WHITE, 62), ('ui_sea', SEA, 63)):
        sliced(n, c, s, 6 if n == 'field' else 8 if n == 'ui_sea' else 7)
    sliced('button', YELLOW, 64, 7, 9)
    sliced('button_go', CORAL, 65, 7, 9)
    for k, s in (('a', 60), ('b', 71)):
        slab('ui_card_' + k, 512, 178, WHITE, s, 7, (2, -2, 2, -1) if k == 'a' else (-2, 3, -2, 2), 9)
        slab('ui_card_off_' + k, 512, 178, GREY, s, 7, (2, -2, 2, -1) if k == 'a' else (-2, 3, -2, 2), 9)
    for n, w in (('ui_slot', 202), ('ui_slot_s', 168)):
        slab(n, w, 176, WHITE, 81, 6, (1, -1, 1, -1), 7, 5)
        slab(n + '_off', w, 176, GREY, 81, 6, (1, -1, 1, -1), 7, 5)
    tag('ui_tag', YELLOW, 63)
    tag('ui_tag_off', PALE, 63)
    slab('ui_sticker', 112, 50, YELLOW, 91, 5, (2, -2, 1, -1), 0, 4)
    slab('ui_sticker_off', 112, 50, PALE, 91, 5, (2, -2, 1, -1), 0, 4)
    p = Paper(88, 50, 5, 9)
    p.fill(p.blob(44, 25, 40, 22, .06), WHITE)
    p.save('ui_badge')  # 색은 화면에서 입힌다
    launch(), shop(), tabs(), icons()
    arrow('ui_arrow_left', False, 3), arrow('ui_arrow_right', True, 5)
    slab('ui_money', 440, 120, WHITE, 21, 7, (4, -4, 4, -3))
    slab('ui_best', 300, 82, INK, 33, 5, (0, 4, -3, 2))
    slab('ui_rank', 384, 88, WHITE, 41, 6, (3, -3, 2, -3))
    slab('ui_plate', 560, 128, WHITE, 101, 7, (3, -4, 3, -3))
    slab('ui_strip', 340, 62, SEA, 102, 5, (0, 3, -2, 2), 0, 5)
    slab('ui_stamp', 210, 74, CORAL, 103, 5, (2, -2, 3, -1), 0, 5)
    gauge()
    stick(Paper(110, 124, 6, 1), art(os.path.join('Penguin', 'pen_fly_0'), 104, 118), 55, 62, -14).save('ui_icon_penguin')
    receipt()
    award()
    slab('ui_new', 96, 50, CORAL, 112, 5, (2, -3, 2, -1), 0, 4)
    slab('ui_label', 600, 60, INK, 105, 5, (0, 2, -2, 2), 0, 5)
