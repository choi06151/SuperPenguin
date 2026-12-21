"""스카이캐슬 카툰 2D 에셋. 실행: uv run --with resvg-py --with pillow python draw.py <출력폴더>"""
import math, random, sys
from pathlib import Path
import resvg_py

K = "#1d1a1f"
OUT = Path(sys.argv[1] if len(sys.argv) > 1 else "png"); OUT.mkdir(parents=True, exist_ok=True)

def a(fill, w=7):
    return f'fill="{fill}" stroke="{K}" stroke-width="{w}" stroke-linejoin="round" stroke-linecap="round"'
def p(d, fill="none", w=7): return f'<path d="{d}" {a(fill,w)}/>'
def c(x, y, r, fill, w=7): return f'<circle cx="{x}" cy="{y}" r="{r}" {a(fill,w)}/>'
def e(x, y, rx, ry, fill, w=7, rot=0): return f'<ellipse cx="{x}" cy="{y}" rx="{rx}" ry="{ry}" transform="rotate({rot} {x} {y})" {a(fill,w)}/>'
def r(x, y, wd, h, fill, rad=8, w=7, rot=0): return f'<rect x="{x}" y="{y}" width="{wd}" height="{h}" rx="{rad}" transform="rotate({rot} {x+wd/2} {y+h/2})" {a(fill,w)}/>'
def flat(d, fill, op=1): return f'<path d="{d}" fill="{fill}" opacity="{op}"/>'
def dot(x, y, rr, fill=K, op=1): return f'<circle cx="{x}" cy="{y}" r="{rr}" fill="{fill}" opacity="{op}"/>'
def line(d, w=7, col=K): return f'<path d="{d}" fill="none" stroke="{col}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round"/>'

def save(name, w, h, body, scale=1):
    svg = f'<svg xmlns="http://www.w3.org/2000/svg" width="{int(w*scale)}" height="{int(h*scale)}" viewBox="0 0 {w} {h}">{body}</svg>'
    (OUT / f"{name}.png").write_bytes(bytes(resvg_py.svg_to_bytes(svg_string=svg)))

SKIN, BLUSH, HAIR = "#ffd9b3", "#ff8f8f", "#2b2530"

# ---------- 학생: 머리와 몸 분리(머리만 커진다) ----------
def head(face):
    s = e(52, 205, 24, 32, SKIN) + e(348, 205, 24, 32, SKIN)
    s += p("M200 55 C320 55 355 130 348 220 C342 312 280 350 200 350 C120 350 58 312 52 220 C45 130 80 55 200 55Z", SKIN, 8)
    # 바가지 머리
    s += p("M48 200 C28 90 105 28 200 30 C305 26 375 95 352 200 C340 175 330 150 318 135 L290 158 L268 122 L235 152 L205 115 L175 150 L140 120 L118 156 L88 132 C68 150 58 175 48 200Z", HAIR, 8)
    s += line("M196 32 C190 8 215 -2 236 8", 9) + line("M130 62 C150 48 175 44 195 46", 7, "#5b5266")
    s += dot(102, 268, 22, BLUSH, .55) + dot(298, 268, 22, BLUSH, .55)
    glasses = c(135, 220, 46, "#ffffff", 9) + c(265, 220, 46, "#ffffff", 9) + line("M181 215 Q200 203 219 215", 9) + line("M89 212 L60 200", 8) + line("M311 212 L340 200", 8)
    if face == "idle":      # 졸린 눈 + 침
        s += glasses + line("M108 222 Q135 236 162 222", 8) + line("M238 222 Q265 236 292 222", 8)
        s += line("M108 207 L162 210", 6) + line("M238 210 L292 207", 6)
        s += p("M172 295 Q200 310 228 295", "none", 7) + p("M222 298 Q236 330 224 338 Q212 332 217 304Z", "#aee3ff", 5)
    elif face == "hit":     # >< 와 혀
        s += glasses + line("M112 200 L155 220 L112 240", 10) + line("M288 200 L245 220 L288 240", 10)
        s += p("M160 285 Q200 270 240 285 Q232 335 200 335 Q168 335 160 285Z", "#7a2330") + p("M178 318 Q200 298 222 318 Q215 345 200 345 Q185 345 178 318Z", "#ff7b8b", 6)
        s += line("M70 110 L40 80", 8) + line("M62 135 L28 125", 8) + line("M330 110 L360 80", 8) + line("M338 135 L372 125", 8)
    else:                   # smart: 반짝 안경
        s += c(135, 220, 46, "#bfe9ff", 9) + c(265, 220, 46, "#bfe9ff", 9) + line("M181 215 Q200 203 219 215", 9) + line("M89 212 L60 200", 8) + line("M311 212 L340 200", 8)
        s += line("M115 232 L155 195", 9, "#fff") + line("M132 245 L152 226", 6, "#fff") + line("M245 232 L285 195", 9, "#fff")
        s += line("M105 160 L162 172", 9) + line("M295 160 L238 172", 9)
        s += p("M165 292 Q205 318 245 282", "none", 8)
    save(f"head_{face}", 400, 370, s)

for f in ("idle", "hit", "smart"): head(f)

b = r(40, 300, 320, 40, "#b9793f", 10) + r(62, 335, 26, 105, "#8f5a2b") + r(312, 335, 26, 105, "#8f5a2b")  # 책상
b = p("M105 310 C100 170 140 105 200 105 C260 105 300 170 295 310Z", "#31456b", 8)
b += p("M160 108 L200 165 L240 108 Z", "#ffffff", 6) + p("M190 138 L210 138 L220 230 L200 250 L180 230Z", "#d8434e", 6)
b += line("M150 130 L188 185 L165 195", 6, "#8ba0cc") + line("M250 130 L212 185 L235 195", 6, "#8ba0cc")
b += c(248, 215, 17, "#ffd23f", 5) + line("M248 207 L248 223", 4)
b += r(42, 290, 316, 44, "#c98a4b", 10) + r(65, 332, 28, 112, "#94602f") + r(307, 332, 28, 112, "#94602f") + line("M75 305 L150 305", 4, "#94602f")
b += r(92, 255, 120, 40, "#ffffff", 4, 6) + line("M152 258 L152 292", 4) + line("M105 268 L140 268 M105 280 L135 280 M165 268 L198 268 M165 280 L190 280", 3, "#8a8a95")
b += r(245, 268, 90, 26, "#3fa7d6", 4, 6) + r(250, 243, 80, 26, "#f4a62a", 4, 6)
b += c(108, 288, 25, SKIN) + c(230, 288, 25, SKIN) + r(196, 225, 14, 70, "#ffd23f", 3, 5, 38)
save("student_body", 400, 450, b)

# ---------- 나무 ----------
def cloud(circles, fill, w):
    outline = "".join(f'<circle cx="{x}" cy="{y}" r="{rr+w}" fill="{K}"/>' for x, y, rr in circles)
    return outline + "".join(f'<circle cx="{x}" cy="{y}" r="{rr}" fill="{fill}"/>' for x, y, rr in circles)

trunk = p("M150 700 C200 650 205 560 196 430 C190 340 150 300 90 260 L125 235 C175 270 215 280 232 300 C235 230 215 190 190 150 L240 130 C270 180 285 210 292 260 C320 210 360 170 420 150 L440 190 C370 225 335 290 330 380 C322 520 335 640 410 700 C370 690 340 712 315 695 C295 720 260 700 250 712 C225 690 190 712 150 700Z", "#a5683a", 10)
trunk += line("M245 420 C255 500 240 580 250 650", 8, "#74431f") + line("M295 380 C290 440 305 500 295 560", 8, "#74431f") + line("M220 540 L228 600", 7, "#74431f")
trunk += e(268, 455, 30, 42, "#5d3418", 8) + dot(258, 448, 7, "#fff") + dot(278, 448, 7, "#fff") + line("M250 478 Q268 466 286 478", 6, "#fff")
save("tree_trunk", 480, 730, trunk)

def canopy(name, main, light, dark, extra=""):
    blobs = [(180,260,130),(330,180,150),(520,140,140),(700,170,145),(850,260,125),(760,330,125),(580,330,140),(410,320,145),(260,340,105),(520,230,170),(90,330,70),(920,330,65)]
    s = cloud(blobs, main, 10)
    random.seed(4)
    for x, y, rr in blobs:
        s += line(f"M{x-rr*.6} {y-rr*.25} Q{x-rr*.35} {y-rr*.7} {x+rr*.1} {y-rr*.68}", 14, light)
        for _ in range(4):
            lx, ly = x + random.uniform(-.6,.6)*rr, y + random.uniform(-.3,.65)*rr
            s += line(f"M{lx} {ly} q 14 16 30 0", 7, dark)
    save(name, 1000, 500, s + extra)

apple_deco = "".join(c(x, y, 24, "#e8404a", 6) + line(f"M{x} {y-22} q 4 -16 14 -18", 5) + dot(x-8, y-8, 5, "#fff") for x, y in [(190,300),(345,225),(470,380),(640,250),(790,200),(820,350),(550,130)])
canopy("tree_leaves_1", "#62b447", "#93d968", "#3d8a2f", apple_deco)
canopy("tree_leaves_2", "#3fa58a", "#7ed3b5", "#25705f", apple_deco)
canopy("tree_leaves_3", "#f2b532", "#ffe27a", "#b97b12", apple_deco.replace("#e8404a", "#fff1a6"))

# ---------- 낙하물 ----------
def apple(name, fill, extra=""):
    s = p("M100 62 C120 40 182 42 180 105 C178 160 135 192 100 172 C65 192 22 160 20 105 C18 42 80 40 100 62Z", fill, 9)
    s += line("M100 62 C98 40 104 25 118 16", 9) + p("M108 32 Q138 5 162 28 Q136 52 108 32Z", "#62b447", 6)
    s += e(55, 90, 12, 24, "#ffffff", 0, 30)
    s += dot(75, 112, 8) + dot(128, 112, 8) + line("M85 138 Q102 152 118 136", 6)
    save(name, 200, 200, extra + s)

apple("drop_apple", "#e8404a")
rays = "".join(line(f"M{100+80*math.cos(i*math.pi/6)} {108+80*math.sin(i*math.pi/6)} L{100+97*math.cos(i*math.pi/6)} {108+97*math.sin(i*math.pi/6)}", 7, "#ffb400") for i in range(12))
apple("drop_golden_apple", "#ffd23f", rays)

wr = p("M78 70 C45 60 38 25 62 10 L66 42 L92 52 L112 35 L106 6 C140 10 150 55 120 72 L122 132 C150 142 155 185 128 195 L125 165 L100 152 L80 168 L84 196 C48 190 45 145 78 132Z", "#b9c3cf", 9)
wr += line("M92 80 L92 122", 7, "#fff") + dot(100, 100, 5)
save("drop_wrench", 200, 210, wr)

mg = p("M48 80 L150 30 L150 165 L48 118Z", "#ff6b35", 9) + e(152, 97, 22, 68, "#ffffff", 9) + e(154, 97, 9, 34, "#5a2a18", 6)
mg += r(22, 76, 30, 46, "#44414d", 6) + p("M70 126 L82 180 L112 180 L100 140", "#44414d", 8) + line("M180 60 L198 48 M184 97 L200 97 M180 135 L198 148", 8)
save("drop_megaphone", 205, 195, mg)

ch = r(48, 15, 22, 180, "#c98a4b", 5) + r(140, 108, 20, 87, "#c98a4b", 5) + r(52, 25, 70, 24, "#e0a260", 5) + r(58, 62, 60, 20, "#e0a260", 5) + r(45, 102, 125, 28, "#e0a260", 6) + line("M70 165 L140 165", 9)
save("drop_chair", 200, 210, ch)

# ---------- 돈, 지식, 이펙트 ----------
save("coin", 100, 100, c(50,50,42,"#ffcf33",7) + c(50,50,28,"#ffe37a",4) + line("M35 40 L42 62 L50 46 L58 62 L65 40 M32 50 L68 50", 5, "#8a5a00"))
save("brain", 100, 100, p("M50 18 C68 4 92 20 86 40 C100 55 88 80 68 76 C62 90 40 90 34 78 C12 82 0 55 16 42 C8 22 32 8 50 18Z","#ff9fbd",7) + line("M50 20 Q40 36 52 46 Q62 56 50 76 M26 44 Q36 48 34 62 M76 36 Q66 42 70 56", 5))
pts = lambda R, rr, n: " ".join(f"{100+(R if i%2==0 else rr)*math.cos(i*math.pi/n)},{100+(R if i%2==0 else rr)*math.sin(i*math.pi/n)}" for i in range(n*2))
save("impact", 200, 200, f'<polygon points="{pts(95,45,9)}" {a("#ffe14d",8)}/><polygon points="{pts(55,28,9)}" fill="#fff"/>')

# ---------- 주먹, 글러브, 기계 (왼쪽을 향해 친다) ----------
sleeve = r(175, 62, 110, 86, "#31456b", 14) + r(160, 58, 30, 94, "#ffffff", 8)
fist = sleeve + p("M60 55 C90 35 150 40 168 65 L168 145 C150 170 80 172 55 155 C30 150 30 130 45 122 C28 112 28 92 45 84 C32 70 40 55 60 55Z", SKIN, 9)
fist += line("M45 84 L90 86 M45 122 L90 120 M55 155 L95 150", 7) + p("M90 55 C130 50 140 100 100 105 C80 108 75 90 95 85", SKIN, 7)
save("fist", 300, 210, fist)
gl = sleeve + p("M40 100 C30 40 95 18 135 35 C180 40 185 90 170 140 C155 180 80 188 55 165 C38 150 45 130 40 100Z", "#e23b45", 9)
gl += p("M95 100 C130 75 165 95 150 125 C135 148 100 140 95 100Z", "#c22631", 7) + e(75, 65, 14, 24, "#ff8a91", 0, 40) + r(152, 62, 30, 88, "#ffffff", 8) + line("M157 80 L177 92 M157 100 L177 112 M157 120 L177 132", 5)
save("glove", 300, 210, gl)
mc = r(150, 40, 130, 130, "#8894a6", 18) + c(215, 105, 38, "#5d6778", 8) + c(215, 105, 12, "#ffd23f", 6)
mc += "".join(line(f"M215 105 L{215+52*math.cos(i*math.pi/4)} {105+52*math.sin(i*math.pi/4)}", 8) for i in range(8)) + c(215,105,26,"#8894a6",7) + c(215,105,9,"#ffd23f",5)
mc += r(85, 88, 75, 34, "#b9c3cf", 6) + r(20, 55, 75, 100, "#e23b45", 30) + line("M45 70 L45 140 M70 70 L70 140", 6, "#c22631") + c(260, 35, 14, "#ff4d4d", 6) + line("M260 48 L260 60", 8)
mc += c(175, 180, 22, "#44414d") + c(255, 180, 22, "#44414d")
save("machine", 300, 210, mc)

# ---------- 조력자 ----------
sq = p("M190 200 C300 210 300 40 205 55 C150 60 165 130 205 118 C232 110 225 85 208 90 C260 90 250 170 180 165Z", "#c9742f", 9)
sq += e(130, 180, 62, 68, "#e08a3c", 9) + e(120, 192, 34, 46, "#ffe3b8", 6)
sq += p("M62 62 L58 10 L100 45Z", "#e08a3c", 8) + p("M140 45 L175 12 L172 68Z", "#e08a3c", 8) + e(115, 90, 68, 58, "#e08a3c", 9) + e(112, 112, 40, 28, "#ffe3b8", 6)
sq += c(88, 82, 19, "#fff", 6) + c(140, 82, 19, "#fff", 6) + dot(92, 85, 9) + dot(136, 85, 9) + e(113, 102, 9, 7, "#3a2010", 4) + r(103, 118, 11, 17, "#fff", 2, 4) + r(114, 118, 11, 17, "#fff", 2, 4)
sq += e(72, 178, 18, 14, "#e08a3c") + e(165, 180, 18, 14, "#e08a3c") + e(92, 248, 30, 14, "#e08a3c") + e(170, 248, 30, 14, "#e08a3c")
save("squirrel", 280, 270, sq)

mk = p("M60 330 C55 210 90 165 150 165 C210 165 245 210 240 330Z", "#9aa0a8", 9) + p("M95 175 L205 330 L150 330 L75 215Z", "#c9582f", 7)
mk += e(72, 105, 15, 22, SKIN) + e(228, 105, 15, 22, SKIN) + e(150, 100, 76, 84, SKIN, 9) + e(122, 42, 20, 9, "#fff", 0, -25)
mk += line("M108 92 Q122 82 136 92 M164 92 Q178 82 192 92", 8) + p("M122 135 Q150 165 178 135 Z", "#7a2330", 7) + dot(105, 122, 13, BLUSH, .6) + dot(195, 122, 13, BLUSH, .6) + dot(150, 55, 4) + dot(136, 62, 4) + dot(164, 62, 4)
mk += "".join(c(150+62*math.cos(t), 196+55*math.sin(t), 11, "#6b4226", 4) for t in [i*math.pi/8 for i in range(1,8)])
mk += c(70, 240, 24, SKIN) + c(232, 240, 24, SKIN)
save("monk", 300, 335, mk)
save("jukbi", 60, 260, r(18, 10, 24, 190, "#d9b56a", 8, 6) + line("M18 60 L42 60 M18 120 L42 120", 5) + r(15, 190, 30, 60, "#7a4a22", 8, 6))

def mom(face):
    s = p("M55 520 C60 360 95 290 170 290 C245 290 280 360 285 520Z", "#8e3f97", 9)
    s += p("M130 295 L170 350 L210 295Z", SKIN, 6) + "".join(c(x, y, 11, "#fff8e8", 4) for x, y in [(128,312),(140,335),(156,350),(172,356),(188,349),(202,334),(214,312)])
    perm = [(95,110,45),(130,70,50),(185,62,52),(235,90,48),(262,140,42),(80,160,42),(258,195,36),(85,212,34),(170,110,80)]
    s += cloud(perm, "#4a3040", 8) + "".join(line(f"M{x-rr*.4} {y} a{rr*.35} {rr*.35} 0 1 1 {rr*.45} {rr*.25}", 6, "#7b5668") for x, y, rr in perm[:7])
    s += p("M95 165 C95 115 130 110 170 120 C215 105 248 125 245 175 C245 255 215 292 170 292 C125 292 95 250 95 165Z", SKIN, 8)
    s += c(92, 232, 12, "#ffd23f", 5) + c(248, 232, 12, "#ffd23f", 5)
    if face == "normal":
        s += line("M115 170 L150 178 M225 170 L190 178", 8) + dot(135, 195, 9) + dot(205, 195, 9) + line("M145 250 Q170 244 195 250", 8)
    elif face == "angry":
        s += line("M110 158 L155 182 M230 158 L185 182", 11) + c(135, 198, 17, "#fff", 6) + c(205, 198, 17, "#fff", 6) + dot(135, 200, 6) + dot(205, 200, 6)
        s += p("M135 235 Q170 225 205 235 Q200 275 170 275 Q140 275 135 235Z", "#7a2330", 7) + line("M145 240 L195 240", 9, "#fff")
        s += line("M265 55 q20 20 0 34 M300 62 q-22 18 2 34 M262 80 q20 -18 40 0", 8, "#e23b45")
    else:
        s += line("M115 195 Q135 175 155 195 M185 195 Q205 175 225 195", 9) + p("M135 232 Q170 285 205 232Z", "#7a2330", 7) + dot(120, 228, 16, BLUSH, .7) + dot(220, 228, 16, BLUSH, .7)
    s += p("M152 234 Q161 226 170 233 Q179 226 188 234", "none", 7)
    arm = p("M75 360 C40 400 80 440 175 420", "none", 34) + line("M75 360 C40 400 80 440 175 420", 22, "#8e3f97") + c(185, 418, 22, SKIN)
    arm += p("M265 360 C300 400 260 440 165 440", "none", 34) + line("M265 360 C300 400 260 440 165 440", 22, "#7c3486") + c(155, 440, 22, SKIN)
    save(f"mom_{face}", 340, 520, s + arm)

for f in ("normal", "angry", "happy"): mom(f)

# ---------- 부적 ----------
t = r(25, 10, 130, 230, "#ffe066", 6, 8) + r(40, 26, 100, 198, "none", 3, 5).replace(K, "#c22631")
t += line("M60 55 L120 55 M90 40 L90 80 M65 80 Q90 68 115 80", 9, "#c22631") + line("M55 108 L125 108 M62 130 Q90 112 118 130 M90 108 L90 160 M60 160 L120 160", 9, "#c22631") + c(90, 192, 20, "none", 7).replace(K, "#c22631")
save("talisman", 180, 250, t)

# ---------- 배경: 담장 너머로 성 같은 대학 ----------
bg = '<defs><linearGradient id="s" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#8fd3ff"/><stop offset="1" stop-color="#fff0cf"/></linearGradient></defs><rect width="1920" height="1080" fill="url(#s)"/>'
def puff(x, y, k): return "".join(f'<circle cx="{x+dx*k}" cy="{y+dy*k}" r="{rr*k}" fill="#ffffff" opacity="0.9"/>' for dx, dy, rr in [(0,0,45),(50,-20,60),(110,0,45),(55,15,55)])
bg += puff(150,160,1) + puff(820,100,.8) + puff(1500,210,1.1)
def tower(x, y, wd, h):
    return r(x, y, wd, h, "#d9cbe8", 4, 6) + p(f"M{x-12} {y} L{x+wd/2} {y-wd*1.1} L{x+wd+12} {y}Z", "#7d6bb3", 6) + r(x+wd/2-12, y+25, 24, 40, "#5a4a80", 12, 4) + line(f"M{x+wd/2} {y-wd*1.1} l0 -40", 5) + p(f"M{x+wd/2} {y-wd*1.1-40} l40 12 l-40 14Z", "#e23b45", 4)
bg += tower(610,430,80,300) + tower(900,430,80,300) + r(670,500,250,230,"#e6daf2",4,6) + tower(745,360,100,200) + r(765,640,60,90,"#5a4a80",30,5)
bg += p("M0 700 Q300 610 640 690 T1300 670 T1920 660 L1920 1080 L0 1080Z", "#a9d86e", 7)
bg += p("M0 820 Q500 770 960 815 T1920 800 L1920 1080 L0 1080Z", "#e7c48a", 8)
random.seed(9)
for _ in range(60):
    x, y = random.randint(20,1900), random.randint(850,1060); bg += line(f"M{x} {y} l{random.randint(8,22)} 0", 6, "#c9a168")
for _ in range(34):
    x, y = random.randint(20,1900), random.randint(720,775); bg += line(f"M{x} {y} l8 -16 l6 16 l10 -12", 4, "#6f9f3d")
save("background", 1920, 1080, bg)
save("panel", 96, 96, r(5,5,86,86,"#fff6e0",22,8))
save("button", 96, 96, r(5,5,86,86,"#ffffff",22,8))
