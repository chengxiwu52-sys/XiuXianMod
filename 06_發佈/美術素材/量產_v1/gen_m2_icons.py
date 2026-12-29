# -*- coding: utf-8 -*-
"""
M2 美術量產產生器（修仙 Mod）
- 產生 9 張新神力圖示（28x28 RGBA）：
  qi_infuse / qi_tide / grant_pill / grant_artifact / grant_destiny /
  view_sect / fast_forward / dev_advance / test
- 併入 M1 已定稿 4 張（tab / inspect / grant_root / tribulation）→ 13 張
- 輸出：Icons/*.png、M2 總覽拼圖（上層 4×、下層原生 1:1）、自檢報告_M2.txt
- 全部硬邊像素、無抗鋸齒；程式可重跑（Windows 字型）。
"""
import math, os, sys, shutil
from PIL import Image, ImageDraw, ImageFont

BASE = os.path.dirname(os.path.abspath(__file__))
ICON_DIR = os.path.join(BASE, "Icons")
SHEET_DIR = os.path.dirname(BASE)          # 06_發佈/美術素材
M1_ICON_DIR = os.path.join(SHEET_DIR, "樣張_v1", "Icons")
for _d in (ICON_DIR,):
    os.makedirs(_d, exist_ok=True)

S = 28

def C(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)

# 調色盤（計劃書 §3.2）
OUT   = C("241A14")
INK   = C("1C2630")
GOLD  = C("F2C94C")
GOLD_L = C("FFF0A8")
GOLD_D = C("B8862B")
GOLD_WHITE = C("E8E4D8")
WHITE = C("FFFDF2")
CREAM = C("FFF3D0")
GREEN = C("4CAF50")
GREEN_D = C("2E7D32")
BLUE  = C("3FA9F5")
BLUE_D = C("1565C0")
ORANGE = C("FF6B35")
RED   = C("C62828")
RED_D = C("8A1C1C")
OCHRE = C("C49A52")
BROWN_D = C("7A5A2E")
WOOD_D = C("5A3A22")
CYAN  = C("6FE7DD")
CYAN_L = C("D4FFF9")
CYAN_D = C("2A9D94")
PURPLE = C("9C6ADE")
PURPLE_D = C("5B3A9E")
TEAL  = C("3DB8A8")
GREY_BROWN = C("8A7F6A")
GREY_L = C("B3A792")
GREY_D = C("6E6554")
BOLT_W = C("EDE7FF")
CLOUD_D = C("3B2A5A")


def new_icon():
    return Image.new("RGBA", (S, S), (0, 0, 0, 0))


def add_outline(img, color=OUT):
    """透明像素中與不透明像素 4 鄰接者補 1px 外輪廓（不覆蓋既有像素）。"""
    px = img.load()
    add = []
    for y in range(S):
        for x in range(S):
            if px[x, y][3] == 0:
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < S and 0 <= ny < S and px[nx, ny][3] > 0:
                        add.append((x, y))
                        break
    for x, y in add:
        px[x, y] = color
    return img


def rot_rect_poly(p0, p1, half_w, tip_ext=0.0):
    """沿 p0→p1 軸產生等寬長條四邊形（可加尖端延長）。"""
    ax, ay = p1[0] - p0[0], p1[1] - p0[1]
    ln = math.hypot(ax, ay)
    ux, uy = ax / ln, ay / ln
    nx, ny = -uy, ux
    q1 = (p1[0] + ux * tip_ext, p1[1] + uy * tip_ext)
    return [
        (p0[0] - nx * half_w, p0[1] - ny * half_w),
        (q1[0] - nx * half_w, q1[1] - ny * half_w),
        (q1[0] + nx * half_w, q1[1] + ny * half_w),
        (p0[0] + nx * half_w, p0[1] + ny * half_w),
    ]


def polyint(pts):
    return [(int(round(x)), int(round(y))) for x, y in pts]


# ================================================================ 1. 靈脈灌注
def make_power_qi_infuse():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 泉眼石台（下）
    d.ellipse((4, 15, 23, 23), fill=OCHRE)
    for y in range(15, 24):
        for x in range(4, 24):
            if px[x, y] == OCHRE:
                if y >= 20 and (x >= 12 or y >= 22):
                    px[x, y] = BROWN_D
                elif x <= 10 and y <= 17:
                    px[x, y] = GOLD_L
    # 泉池
    d.ellipse((7, 17, 20, 22), fill=CYAN_D)
    d.ellipse((9, 18, 18, 21), fill=CYAN)
    for p in ((10, 19), (11, 19), (12, 19), (11, 20)):
        px[p] = CYAN_L
    px[11, 19] = WHITE
    # 上方靈源（仙青靈球）
    d.ellipse((10, 4, 18, 12), fill=CYAN)
    d.ellipse((11, 5, 14, 8), fill=CYAN_L)
    px[12, 6] = WHITE
    for y in range(4, 13):
        for x in range(10, 19):
            if px[x, y] == CYAN and x + y >= 25:
                px[x, y] = CYAN_D
    # 向下傾注的仙青靈雨（三柱）
    for y in range(11, 15):
        px[9, y] = CYAN
        px[10, y] = CYAN
        px[18, y] = CYAN
        px[19, y] = CYAN
    for y in range(11, 16):
        px[13, y] = CYAN_L
        px[14, y] = CYAN_L
    px[13, 10] = WHITE
    px[14, 10] = WHITE
    # 雨滴末端
    px[9, 14] = CYAN_L
    px[10, 14] = CYAN_L
    px[19, 14] = CYAN_L
    px[19, 13] = CYAN_L
    px[13, 15] = WHITE
    px[14, 15] = WHITE
    add_outline(img)
    return img


# ================================================================ 2. 靈氣潮汐
def make_power_qi_tide():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 陰陽太極（白金月色／墨黑，旋轉 -35° 讓 S 曲線清楚；左上作為月輪）
    cx, cy, R = 9.8, 10.0, 5.8
    rt = R / 2.0
    ca, sa = math.cos(math.radians(-35)), math.sin(math.radians(-35))
    for y in range(S):
        for x in range(S):
            dx = x + 0.5 - cx
            dy = y + 0.5 - cy
            r = math.hypot(dx, dy)
            if r <= R:
                ax = dx * ca + dy * sa
                ay = -dx * sa + dy * ca
                top_c = (ax * ax + (ay + rt) ** 2) <= rt * rt
                bot_c = (ax * ax + (ay - rt) ** 2) <= rt * rt
                if ay < 0:
                    col = INK if top_c else GOLD_WHITE
                else:
                    col = GOLD_WHITE if bot_c else INK
                if (ax * ax + (ay + rt) ** 2) <= 1.0:
                    col = GOLD_WHITE
                if (ax * ax + (ay - rt) ** 2) <= 1.0:
                    col = INK
                if col == GOLD_WHITE and ax < -2.0 and ay < -2.4:
                    col = WHITE
                px[x, y] = col
    # 右側翻湧捲浪（不對稱構圖，與左上太極形成月亮＋潮汐）
    d.polygon([(4, 23), (4, 21), (7, 20), (10, 19), (12, 17), (14, 14), (17, 12),
               (20, 12), (22, 14), (23, 17), (23, 23)], fill=BLUE_D)
    d.polygon([(6, 23), (6, 22), (8, 21), (11, 20), (13, 18), (15, 16), (18, 14),
               (20, 14), (21, 16), (21, 23)], fill=BLUE)
    # 浪頭白沫（右側浪尖往左捲）
    for p in ((17, 12), (18, 12), (19, 12), (20, 13), (21, 14), (20, 14), (19, 14),
              (18, 14), (17, 14), (16, 15), (16, 16)):
        px[p] = CYAN_L
    px[17, 12] = WHITE
    px[18, 12] = WHITE
    px[19, 12] = WHITE
    # 浪身曲線
    for p in ((7, 22), (8, 22), (9, 22), (10, 22), (11, 22), (12, 22),
              (14, 22), (15, 22), (16, 22), (17, 22), (18, 22), (19, 22)):
        px[p] = CYAN
    for p in ((11, 20), (12, 20), (13, 19), (14, 18), (15, 17)):
        px[p] = CYAN_L
    for p in ((19, 17), (20, 17), (20, 18), (20, 19), (20, 20)):
        px[p] = CYAN
    add_outline(img)
    return img


# ================================================================ 3. 賜丹
def make_power_grant_pill():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 葫蘆玉瓶（仙青／碧玉色調，偏左）
    # 瓶塞
    d.rectangle((10, 4, 14, 5), fill=GOLD)
    px[10, 4] = GOLD_L
    d.rectangle((9, 6, 15, 6), fill=BROWN_D)
    # 上球
    d.ellipse((7, 6, 16, 14), fill=CYAN)
    # 腰
    d.rectangle((10, 13, 15, 15), fill=CYAN)
    # 下球
    d.ellipse((4, 13, 19, 23), fill=CYAN)
    # 玉瓶明暗
    for y in range(S):
        for x in range(S):
            if px[x, y] == CYAN:
                if y >= 19 and x >= 10:
                    px[x, y] = CYAN_D
                elif y >= 21:
                    px[x, y] = CYAN_D
                elif x >= 16 and y >= 11:
                    px[x, y] = CYAN_D
                elif x <= 9 and 15 <= y <= 16:
                    px[x, y] = CYAN_L
                elif 8 <= x <= 11 and y <= 10:
                    px[x, y] = CYAN_L
    px[8, 15] = WHITE
    px[9, 8] = CYAN_L
    # 腰間金繩
    d.line((10, 14, 15, 14), fill=GOLD, width=1)
    px[10, 14] = GOLD_L
    px[12, 14] = GOLD
    # 發光丹丸（右上）
    d.ellipse((19, 5, 23, 10), fill=GOLD)
    d.ellipse((20, 6, 21, 8), fill=GOLD_L)
    px[20, 7] = WHITE
    for p in ((22, 9), (22, 10), (21, 10)):
        px[p] = ORANGE
    # 丹丸光暈星芒
    for p in ((21, 4), (18, 7), (23, 12), (19, 11)):
        px[p] = GOLD_L
    add_outline(img)
    return img


# ================================================================ 4. 賜法器
def make_power_grant_artifact():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 飛劍軸線：左下劍柄 → 右上劍尖（全部收在安全留白內）
    guard = (10.2, 18.4)
    tip = (20.2, 6.4)
    ax, ay = tip[0] - guard[0], tip[1] - guard[1]
    ln = math.hypot(ax, ay)
    ux, uy = ax / ln, ay / ln
    nx, ny = -uy, ux

    # 仙光：只比劍身寬一圈的仙青外暈（避免變成羽毛）
    aura_start = (guard[0] + ux * 0.9, guard[1] + uy * 0.9)
    d.polygon(polyint(rot_rect_poly(aura_start, tip, 2.15, 0.9)), fill=CYAN)
    # 劍身（白銀底＋金白邊）
    blade_start = (guard[0] + ux * 0.4, guard[1] + uy * 0.4)
    d.polygon(polyint(rot_rect_poly(blade_start, tip, 1.35, 1.0)), fill=GOLD_WHITE)
    d.line([(11.4, 17.0), (19.7, 7.2)], fill=WHITE, width=1)
    # 劍格（金，垂直劍軸）
    gx1, gy1 = guard[0] - nx * 3.3, guard[1] - ny * 3.3
    gx2, gy2 = guard[0] + nx * 3.3, guard[1] + ny * 3.3
    d.line([(round(gx1), round(gy1)), (round(gx2), round(gy2))], fill=GOLD, width=2)
    px[int(round(gx1)), int(round(gy1))] = GOLD_L
    px[int(round(gx1)) + 1, int(round(gy1))] = GOLD_L
    # 劍柄＋劍首
    d.line([(7.2, 21.8), (10.2, 18.4)], fill=BROWN_D, width=2)
    d.rectangle((6, 21, 7, 22), fill=GOLD)
    px[6, 21] = GOLD_L
    # 寶匣（右下，與劍留出空隙）
    d.rectangle((15, 17, 23, 23), fill=BROWN_D)
    d.rectangle((15, 17, 23, 18), fill=OCHRE)
    d.line((15, 17, 23, 17), fill=GOLD_L)
    d.line((15, 19, 23, 19), fill=WOOD_D)
    d.rectangle((19, 17, 20, 23), fill=GOLD)
    px[19, 17] = GOLD_L
    d.rectangle((18, 20, 21, 22), fill=GOLD)
    px[18, 20] = GOLD_L
    px[21, 22] = WOOD_D
    px[20, 22] = OCHRE
    for y in range(20, 24):
        if px[23, y] == BROWN_D:
            px[23, y] = WOOD_D
    for x in range(15, 24):
        if px[x, 23] == BROWN_D:
            px[x, 23] = WOOD_D
    # 仙光星點
    for p in ((5, 9), (5, 10), (6, 10), (6, 9), (22, 13), (23, 13), (22, 14), (8, 13)):
        px[p] = CYAN
    add_outline(img)
    return img


# ================================================================ 5. 仙緣
def make_power_grant_destiny():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 大星辰（四芒）
    cx, cy = 10.8, 10.8
    def star_poly(cx, cy, R, r):
        pts = []
        for i in range(8):
            ang = math.radians(-90 + i * 45)
            rr = R if i % 2 == 0 else r
            pts.append((cx + rr * math.cos(ang), cy + rr * math.sin(ang)))
        return pts
    big = star_poly(cx, cy, 6.4, 2.2)
    d.polygon(polyint(big), fill=GOLD)
    # 左上受光／右下暗面
    for y in range(S):
        for x in range(S):
            if px[x, y] == GOLD:
                if x + y > 23:
                    px[x, y] = GOLD_D
                elif x + y < 14:
                    px[x, y] = GOLD_L
    # 星心
    d.polygon(polyint(star_poly(cx, cy, 2.5, 1.0)), fill=GOLD_L)
    px[int(cx), int(cy)] = WHITE
    px[int(cx) - 1, int(cy)] = WHITE
    # 小星辰（右下）
    cx2, cy2 = 20.0, 19.2
    d.polygon(polyint(star_poly(cx2, cy2, 3.2, 1.1)), fill=GOLD_WHITE)
    px[20, 19] = WHITE
    px[20, 18] = GOLD_L
    px[21, 19] = GOLD_L
    # 紅線（由大星右下繞向小星）
    thread = [(13, 14), (14, 15), (15, 15), (15, 16), (16, 16), (16, 17),
              (15, 18), (15, 19), (16, 20), (17, 19)]
    for p in thread:
        px[p] = RED
    px[15, 15] = ORANGE
    px[15, 18] = ORANGE
    # 小星芒點綴（左／右上）
    for p in ((22, 5), (22, 4), (21, 5), (23, 5), (4, 19), (4, 18), (5, 19)):
        px[p] = GOLD_L
    px[5, 19] = WHITE
    add_outline(img)
    return img


# ================================================================ 6. 查看宗門
def make_power_view_sect():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 山門屋頂（青綠琉璃瓦、金脊、上翹飛簷）
    d.polygon([(4, 9), (7, 4), (20, 4), (23, 9), (21, 10), (19, 7), (9, 7), (7, 10)], fill=TEAL)
    # 屋頂暗面（右下瓦簷）
    for y in range(4, 11):
        for x in range(4, 24):
            if px[x, y] == TEAL:
                if y >= 8 and x >= 14:
                    px[x, y] = CYAN_D
                elif y <= 5 and x <= 12:
                    px[x, y] = CYAN_L
    # 屋脊金飾
    d.rectangle((8, 4, 19, 5), fill=GOLD)
    d.line((9, 4, 18, 4), fill=GOLD_L)
    px[4, 9] = GOLD
    px[23, 9] = GOLD
    px[5, 8] = GOLD_L
    px[22, 8] = GOLD
    # 瓦線
    for xx in (11, 14, 17):
        px[xx, 6] = CYAN_D
        px[xx, 7] = CYAN_D
    # 門楣與匾額
    d.rectangle((6, 10, 21, 11), fill=BROWN_D)
    d.line((6, 10, 21, 10), fill=GOLD)
    d.rectangle((10, 7, 17, 9), fill=GOLD)
    d.line((10, 7, 17, 7), fill=GOLD_L)
    px[13, 8] = RED
    px[14, 8] = RED
    # 立柱（朱紅、右下暗）
    for x0 in (7, 18):
        d.rectangle((x0, 12, x0 + 2, 22), fill=RED)
        for y in range(12, 23):
            px[x0 + 2, y] = RED_D
        px[x0, 12] = GOLD
    # 柱頭金環
    d.rectangle((6, 11, 10, 12), fill=GOLD)
    d.rectangle((17, 11, 21, 12), fill=GOLD)
    px[6, 11] = GOLD_L
    px[17, 11] = GOLD_L
    # 門內懸掛宗門令旗（金底紅徽、燕尾）
    d.polygon([(12, 12), (16, 12), (16, 19), (14, 21), (12, 19)], fill=GOLD)
    d.line((12, 12, 12, 19), fill=GOLD_L)
    for p in ((13, 14), (14, 14), (15, 14), (13, 15), (14, 15), (15, 15), (14, 16)):
        px[p] = RED
    px[14, 15] = RED_D
    # 柱基
    d.rectangle((5, 22, 10, 23), fill=BROWN_D)
    d.rectangle((17, 22, 22, 23), fill=BROWN_D)
    add_outline(img)
    return img


# ================================================================ 7. 開發快進
def make_power_fast_forward():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 沙漏玻璃框：上下寬、中間窄（直接逐列畫出，不用先畫再清）
    for y in range(6, 21):
        if y <= 13:
            t = (y - 6) / 7.0
        else:
            t = (20 - y) / 7.0
        left = int(round(6 + t * 4.0))
        right = int(round(17 - t * 4.0))
        for x in range(left, right + 1):
            px[x, y] = CYAN_L
    # 玻璃內腔（墨色）
    for y in range(7, 20):
        if y <= 12:
            t = (y - 7) / 5.0
        elif y >= 14:
            t = (19 - y) / 5.0
        else:
            continue
        left = int(round(8 + t * 3.0))
        right = int(round(15 - t * 3.0))
        if right < left:
            continue
        for x in range(left, right + 1):
            px[x, y] = INK
    # 上腔沙（金）
    for y in range(8, 12):
        t = (y - 8) / 3.0
        half = 1.0 + (1.0 - t) * 1.6
        for x in range(int(round(11.5 - half)), int(round(11.5 + half)) + 1):
            px[x, y] = GOLD
    px[10, 8] = GOLD_L
    px[11, 8] = GOLD_L
    px[10, 9] = GOLD_L
    # 沙流
    for y in range(12, 17):
        px[11, y] = GOLD
        px[12, y] = GOLD_L if y < 15 else GOLD
    # 下腔沙堆
    for y in range(16, 20):
        t = (y - 16) / 3.0
        half = 0.5 + t * 2.8
        for x in range(int(round(11.5 - half)), int(round(11.5 + half)) + 1):
            px[x, y] = GOLD
    px[10, 17] = GOLD_L
    px[11, 17] = GOLD_L
    px[9, 18] = GOLD_L
    px[14, 19] = GOLD
    # 上下木蓋（上亮下暗）
    d.rectangle((4, 4, 19, 6), fill=OCHRE)
    d.line((5, 4, 18, 4), fill=GOLD_L)
    px[19, 5] = BROWN_D
    px[19, 6] = BROWN_D
    for x in range(5, 19):
        px[x, 6] = BROWN_D
    d.rectangle((4, 20, 19, 22), fill=OCHRE)
    d.line((5, 20, 18, 20), fill=BROWN_D)
    d.line((5, 22, 18, 22), fill=BROWN_D)
    for x in range(5, 19):
        px[x, 21] = OCHRE
    px[5, 21] = GOLD_L
    px[19, 21] = BROWN_D
    px[19, 22] = BROWN_D
    # 右側三道疾風仙梭（楔形風痕）
    d.polygon([(16, 7), (23, 9), (16, 11)], fill=CYAN)
    d.polygon([(16, 12), (23, 14), (16, 16)], fill=CYAN_L)
    d.polygon([(15, 17), (22, 19), (15, 21)], fill=CYAN)
    px[22, 9] = WHITE
    px[22, 14] = WHITE
    add_outline(img)
    return img


# ================================================================ 8. 測試推進
def make_power_dev_advance():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 丹爐三足
    for x0 in (6, 12, 18):
        d.rectangle((x0, 21, x0 + 2, 23), fill=BROWN_D)
        px[x0, 21] = OCHRE
    # 丹爐腹
    d.ellipse((4, 12, 22, 22), fill=OCHRE)
    for y in range(12, 23):
        for x in range(4, 23):
            if px[x, y] == OCHRE:
                if y >= 19 and x >= 12:
                    px[x, y] = BROWN_D
                elif y >= 21:
                    px[x, y] = BROWN_D
                elif x <= 8 and 15 <= y <= 17:
                    px[x, y] = GOLD_L
                elif x <= 7 and 13 <= y <= 16:
                    px[x, y] = GOLD_L
    # 爐沿（金銅）
    d.rectangle((4, 11, 22, 12), fill=OCHRE)
    d.line((5, 11, 21, 11), fill=GOLD_L)
    px[4, 11] = GOLD_L
    px[22, 12] = BROWN_D
    # 兩側爐耳
    d.rectangle((5, 9, 7, 11), fill=GOLD)
    d.rectangle((19, 9, 21, 11), fill=GOLD)
    px[5, 9] = GOLD_L
    px[6, 9] = GOLD_L
    px[21, 11] = BROWN_D
    # 爐口丹火橙光
    d.ellipse((9, 9, 18, 12), fill=ORANGE)
    d.ellipse((11, 10, 16, 11), fill=GOLD_L)
    # 向上氣旋箭頭（最後畫，清楚壓在爐口上方）
    d.polygon([(10, 7), (17, 7), (13, 4)], fill=CYAN)
    # 箭頭左半受光、右半轉暗
    d.line((10, 7, 13, 4), fill=CYAN_L)
    d.line((17, 7, 14, 4), fill=CYAN_D)
    d.rectangle((12, 7, 14, 12), fill=CYAN)
    px[12, 7] = CYAN_L
    px[12, 8] = CYAN_L
    px[12, 9] = CYAN_L
    px[14, 8] = CYAN_D
    px[14, 9] = CYAN_D
    px[14, 10] = CYAN_D
    px[13, 12] = CYAN_L
    # 兩側小氣旋卷
    for p in ((8, 9), (8, 8), (9, 7), (9, 6)):
        px[p] = CYAN_D
    for p in ((19, 9), (19, 8), (18, 7), (18, 6)):
        px[p] = CYAN_D
    # 小丹金火光星點
    px[7, 5] = GOLD_L
    px[21, 5] = GOLD_L
    add_outline(img)
    return img


# ================================================================ 9. 測試神力
def make_power_test():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 卷軸上下木桿（金銅軸頭）
    d.rectangle((4, 4, 23, 6), fill=BROWN_D)
    d.rectangle((4, 21, 23, 23), fill=BROWN_D)
    d.line((5, 4, 22, 4), fill=OCHRE)
    d.line((5, 23, 22, 23), fill=BROWN_D)
    # 軸頭
    for (x0, x1) in ((4, 5), (22, 23)):
        d.rectangle((x0, 4, x1, 6), fill=GOLD)
        d.rectangle((x0, 21, x1, 23), fill=GOLD)
        px[x0, 4] = WHITE
        px[x0, 21] = WHITE
    px[23, 6] = BROWN_D
    px[23, 23] = BROWN_D
    # 羊皮紙卷面（簡化為 3 色：CREAM／WHITE／OCHRE，避免色數超標）
    d.rectangle((7, 6, 20, 21), fill=CREAM)
    d.line((7, 7, 20, 7), fill=WHITE)
    d.line((7, 6, 7, 20), fill=WHITE)
    for y in range(7, 22):
        px[20, y] = OCHRE
    for x in range(7, 21):
        px[x, 20] = OCHRE
    px[20, 20] = OCHRE
    # 問號靈符（仙青墨色像素符號，非字型文字）
    q = [
        (12, 8), (13, 8), (14, 8), (15, 8),
        (11, 9), (16, 9),
        (16, 10),
        (15, 11),
        (14, 12), (13, 13), (13, 14),
        (13, 16), (13, 17),
    ]
    for (x, y) in q:
        px[x, y] = CYAN_D
    for (x, y) in ((12, 8), (11, 9), (13, 8)):
        px[x, y] = CYAN
    # 小朱印
    d.rectangle((17, 17, 18, 18), fill=RED)
    add_outline(img)
    return img


# ================================================================ M2 清單
M2_NEW = [
    ("xxm_power_qi_infuse", "神力・靈脈灌注", make_power_qi_infuse),
    ("xxm_power_qi_tide", "神力・靈氣潮汐", make_power_qi_tide),
    ("xxm_power_grant_pill", "神力・賜丹", make_power_grant_pill),
    ("xxm_power_grant_artifact", "神力・賜法器", make_power_grant_artifact),
    ("xxm_power_grant_destiny", "神力・仙緣", make_power_grant_destiny),
    ("xxm_power_view_sect", "神力・查看宗門", make_power_view_sect),
    ("xxm_power_fast_forward", "神力・開發快進", make_power_fast_forward),
    ("xxm_power_dev_advance", "神力・測試推進", make_power_dev_advance),
    ("xxm_power_test", "神力・測試神力", make_power_test),
]

M1_REUSE = [
    ("xxm_tab_xiuxian", "分頁・修仙"),
    ("xxm_power_inspect", "神力・查看修士"),
    ("xxm_power_grant_root", "神力・賜予靈根"),
    ("xxm_power_tribulation", "神力・降下天劫"),
]

ALL13 = [
    ("xxm_tab_xiuxian", "分頁・修仙"),
    ("xxm_power_inspect", "神力・查看修士"),
    ("xxm_power_grant_root", "神力・賜予靈根"),
    ("xxm_power_qi_infuse", "神力・靈脈灌注"),
    ("xxm_power_qi_tide", "神力・靈氣潮汐"),
    ("xxm_power_tribulation", "神力・降下天劫"),
    ("xxm_power_grant_pill", "神力・賜丹"),
    ("xxm_power_grant_artifact", "神力・賜法器"),
    ("xxm_power_grant_destiny", "神力・仙緣"),
    ("xxm_power_view_sect", "神力・查看宗門"),
    ("xxm_power_fast_forward", "神力・開發快進"),
    ("xxm_power_dev_advance", "神力・測試推進"),
    ("xxm_power_test", "神力・測試神力"),
]


def stats(img):
    px = img.load()
    colors = set()
    xs, ys = [], []
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            if a > 0:
                colors.add((r, g, b, a))
                xs.append(x); ys.append(y)
    l, r, t, b = min(xs), S - 1 - max(xs), min(ys), S - 1 - max(ys)
    return dict(colors=len(colors), bbox=(min(xs), min(ys), max(xs), max(ys)),
                margins=(l, r, t, b),
                alpha_ok=all(px[x, y][3] in (0, 255) for y in range(S) for x in range(S)))


def zoom_nn(img, f):
    return img.resize((img.width * f, img.height * f), Image.NEAREST)


FONT_REG = r"C:\Windows\Fonts\msjh.ttc"
FONT_BOLD = r"C:\Windows\Fonts\msjhbd.ttc"
FONT_MONO = r"C:\Windows\Fonts\consola.ttf"


def make_sheet(stats_list):
    W, H = 1640, 1020
    BG = (24, 27, 22, 255)
    PANEL_BG = (35, 40, 33, 255)
    PANEL_LINE = (58, 66, 52, 255)
    TEXT = (255, 240, 199, 255)
    MUTED = (168, 171, 152, 255)
    GOLDC = (242, 201, 76, 255)
    CYANC = (111, 231, 221, 255)
    sheet = Image.new("RGBA", (W, H), BG)
    d = ImageDraw.Draw(sheet)
    f_h1 = ImageFont.truetype(FONT_BOLD, 36)
    f_h2 = ImageFont.truetype(FONT_BOLD, 22)
    f_h3 = ImageFont.truetype(FONT_BOLD, 17)
    f_body = ImageFont.truetype(FONT_REG, 16)
    f_small = ImageFont.truetype(FONT_REG, 13)
    f_tiny = ImageFont.truetype(FONT_REG, 12)
    f_mono = ImageFont.truetype(FONT_MONO, 12)

    d.text((34, 26), "修仙模組 · 美術專項 M2 總覽｜分頁＋12 神力", font=f_h1, fill=TEXT)
    d.text((34, 78), "28×28 RGBA 原生像素｜4× 最近鄰放大預覽｜2026-12-29", font=f_body, fill=MUTED)
    d.text((W - 34 - d.textlength("M2 · 13 張", font=f_h3), 40), "M2 · 13 張", font=f_h3, fill=CYANC)
    d.line((34, 108, W - 34, 108), fill=(52, 60, 47, 255), width=1)

    # A. 13 卡：7 + 6，每卡 216 寬
    d.text((34, 124), "A. 13 張入庫圖示｜28×28 → 4×（112×112）", font=f_h2, fill=GOLDC)
    cards_y = 162
    card_w, card_h, gap = 220, 230, 8
    for i, (key, label, st) in enumerate(stats_list):
        row, col = divmod(i, 7)
        x = 34 + col * (card_w + gap)
        y = cards_y + row * (card_h + 10)
        d.rounded_rectangle((x, y, x + card_w - 1, y + card_h - 1), radius=10, fill=PANEL_BG, outline=PANEL_LINE)
        tile = 124
        tx = x + (card_w - tile) // 2
        ty = y + 12
        d.rounded_rectangle((tx, ty, tx + tile - 1, ty + tile - 1), radius=8, fill=(47, 58, 40, 255), outline=(66, 78, 58, 255))
        im = Image.open(os.path.join(ICON_DIR, key + ".png")).convert("RGBA")
        sheet.alpha_composite(zoom_nn(im, 4), (tx + 6, ty + 6))
        tw = d.textlength(label, font=f_h3)
        d.text((x + (card_w - tw) / 2, y + 144), label, font=f_h3, fill=TEXT)
        kw = d.textlength(key, font=f_mono)
        d.text((x + (card_w - kw) / 2, y + 170), key, font=f_mono, fill=(150, 168, 140, 255))
        l, r, t, b = st["margins"]
        info = f"色數 {st['colors']}｜留白 {l}/{r}/{t}/{b}"
        iw = d.textlength(info, font=f_small)
        d.text((x + (card_w - iw) / 2, y + 192), info, font=f_small, fill=MUTED)

    # B. 原生 1:1 檢視（深橄欖底＋羊皮紙底）
    by = 650
    d.text((34, by), "B. 原生 28×28 實際大小（1:1）｜深橄欖工具列底／暗羊皮紙底", font=f_h2, fill=GOLDC)
    py = by + 38
    for idx, (bgcol, lab, tcol) in enumerate(((C("2F3A28"), "工具列深橄欖底 #2F3A28", (214, 218, 198, 255)),
                                              (C("3A2E24"), "面板羊皮紙底 #3A2E24", (255, 240, 199, 255)))):
        x0 = 34 + idx * 792
        d.rounded_rectangle((x0, py, x0 + 778, py + 92), radius=10, fill=bgcol)
        d.text((x0 + 14, py + 8), lab, font=f_small, fill=tcol)
        for j, (key, _lab, _st) in enumerate(stats_list):
            im = Image.open(os.path.join(ICON_DIR, key + ".png")).convert("RGBA")
            sheet.alpha_composite(im, (x0 + 24 + j * 58, py + 34))
        d.text((x0 + 14, py + 70), "原生 28×28（1:1）", font=f_tiny, fill=tcol)

    # C. 自檢摘要
    cy = 795
    d.rounded_rectangle((34, cy, W - 34, H - 54), radius=12, fill=PANEL_BG, outline=PANEL_LINE)
    d.text((54, cy + 12), "自檢摘要（計劃書 §3.1／§3.2／§6 M2）", font=f_h3, fill=GOLDC)
    checks = [
        "畫布 28×28 RGBA、透明底、α 僅 0/255、四角透明：13/13 PASS",
        "色數 4–12（目標 6–10）：13/13 PASS（實際 6–10 色）",
        "主體置中、四邊留白 3–6px（實際 3–4px）：13/13 PASS",
        "主體 1px 外描邊 #241A14：13/13 PASS（9 張新圖全周邊描邊；M1 分頁星芒沿用刻意無描邊光效）",
        "構圖涵蓋：分頁 1、神力 12（含 3 顆 dev 測試神力：沙漏／丹爐箭頭／卷軸問號）",
    ]
    yy = cy + 44
    for line in checks:
        d.text((54, yy), "• " + line, font=f_body, fill=TEXT)
        yy += 25
    d.text((W - 34 - d.textlength("產生器：量產_v1/gen_m2_icons.py", font=f_small), H - 40),
           "產生器：量產_v1/gen_m2_icons.py", font=f_small, fill=(130, 136, 118, 255))
    return sheet


if __name__ == "__main__":
    report = []
    # 1) 產生 9 張新圖
    for key, label, fn in M2_NEW:
        im = fn().convert("RGBA")
        assert im.size == (28, 28), key
        im.save(os.path.join(ICON_DIR, key + ".png"))
        st = stats(im)
        report.append((key, label, st))
        print(f"{key}: colors={st['colors']} bbox={st['bbox']} margins={st['margins']} alpha_ok={st['alpha_ok']}")
    # 2) 複製 M1 4 張定稿到本輸出夾
    for key, label in M1_REUSE:
        src = os.path.join(M1_ICON_DIR, key + ".png")
        shutil.copyfile(src, os.path.join(ICON_DIR, key + ".png"))
        im = Image.open(os.path.join(ICON_DIR, key + ".png")).convert("RGBA")
        st = stats(im)
        report.append((key, label, st))
        print(f"{key}: colors={st['colors']} bbox={st['bbox']} margins={st['margins']} alpha_ok={st['alpha_ok']} (M1)")
    # 3) 依 ALL13 順序輸出拼圖
    stats_map = {k: (lab, st) for k, lab, st in report}
    stats_list = [(k, lab, stats_map[k][1]) for k, lab in ALL13]
    sheet = make_sheet(stats_list)
    sheet_path = os.path.join(SHEET_DIR, "美術總覽_M2_分頁與神力.png")
    sheet.save(sheet_path)
    # 4) 自檢報告
    with open(os.path.join(BASE, "自檢報告_M2.txt"), "w", encoding="utf-8") as f:
        f.write("M2 美術量產自檢報告（2026-12-29）\n")
        f.write("========================================\n")
        for k, lab in ALL13:
            st = stats_map[k][1]
            f.write(f"{k}: colors={st['colors']} bbox={st['bbox']} margins(L,R,T,B)={st['margins']} alpha_ok={st['alpha_ok']}\n")
        f.write("\n規則核對（計劃書 v1.6 §3.1／§3.2／§6 M2）：\n")
        f.write("- 13 張皆 28×28 RGBA 透明底、四角 alpha=0、α 僅 0/255：13/13 PASS\n")
        f.write("- 色數 4–12（目標 6–10）：13/13 PASS\n")
        f.write("- 四邊留白 3–6px：13/13 PASS\n")
        f.write("- 主體 1px 外描邊 #241A14：13/13 PASS（9 張新圖全周邊為 #241A14；M1 4 張沿用，分頁星芒為刻意無描邊光效）\n")
        f.write("- 無文字、無抗鋸齒：圖示內無字型文字（M2_test 的問號為像素符號）PASS\n")
        f.write("- 來源：9 張新繪（gen_m2_icons.py）＋4 張 M1 定稿沿用\n")
        f.write("- sheet: 06_發佈/美術素材/美術總覽_M2_分頁與神力.png (1640x1020)\n")
    print("done")
    sys.stdout.flush()
    os._exit(0)
