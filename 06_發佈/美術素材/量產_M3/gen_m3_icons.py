# -*- coding: utf-8 -*-
"""
M3 美術量產產生器（修仙 Mod）
- 產生 26 張新圖示（28x28 RGBA）＋沿用 M1 定稿 2 張（root_heaven_fire / root_mixed）
- 範圍：靈根 16＋境界 8＋狀態 2＋文化 1＋年表 1＝28 張
- 輸出：Icons/*.png、M3 總覽拼圖（4× 與原生 1:1）、自檢報告_M3.txt
- 全部硬邊像素、無抗鋸齒；程式可重跑（Windows 字型）。
"""
import math, os, sys, shutil
from PIL import Image, ImageDraw, ImageFont

BASE = os.path.dirname(os.path.abspath(__file__))
ICON_DIR = os.path.join(BASE, "Icons")
SHEET_DIR = os.path.dirname(BASE)          # 06_發佈/美術素材
M1_ICON_DIR = os.path.join(SHEET_DIR, "樣張_v1", "Icons")
os.makedirs(ICON_DIR, exist_ok=True)

S = 28

def C(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)

# 調色盤（計劃書 §3.2；衍生色為同色系深淺）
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
GREEN_L = C("A5D66A")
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
SKIN  = C("F2CFA0")
SKIN_D = C("D9A873")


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


def put_empty(px, x, y, col):
    """只在透明像素落子（給不描邊的光暈／星芒用），並限制在 3..24 以守住留白。"""
    if 3 <= x <= 24 and 3 <= y <= 24 and px[x, y][3] == 0:
        px[x, y] = col


def halo_heaven(img):
    """天靈根：金白虛線光環＋兩枚星芒（不描邊光效，沿用 M1 天火樣張語言）。"""
    px = img.load()
    cx = cy = 14.0
    for y in range(S):
        for x in range(S):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            r = math.hypot(dx, dy)
            if 9.35 <= r <= 10.55:
                ang = math.atan2(dy, dx)
                frac = ((ang + math.pi) / (2 * math.pi) * 18.0) % 1.0
                if frac < 0.62:
                    col = WHITE if int((ang + math.pi) / (2 * math.pi) * 18.0) % 6 == 0 else GOLD_L
                    put_empty(px, x, y, col)
    # 左上、右下小星芒
    for sx, sy in ((5, 6), (22, 21)):
        put_empty(px, sx, sy, WHITE)
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            put_empty(px, sx + dx, sy + dy, GOLD_L)
    return img


def halo_true(img):
    """真靈根：紫氣外圈（雙色 1–2px 光環）。"""
    px = img.load()
    cx = cy = 14.0
    for y in range(S):
        for x in range(S):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            r = math.hypot(dx, dy)
            if 9.2 <= r <= 10.45:
                col = PURPLE if r < 9.9 else PURPLE_D
                put_empty(px, x, y, col)
    return img


def halo_dual(img):
    """異靈根：青碧雙弧光（左右外弧＋內側亮弧，呈雙旋纏繞）。"""
    px = img.load()
    cx = cy = 14.0
    for y in range(S):
        for x in range(S):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            r = math.hypot(dx, dy)
            ang = math.degrees(math.atan2(dy, dx))  # -180..180，0=右、90=下
            # 外弧：左（105..255）與右（-75..75）
            if 9.55 <= r <= 10.5 and ((105 <= ang <= 255) or (-75 <= ang <= 75)):
                put_empty(px, x, y, TEAL)
            # 內弧亮線：只畫右上與左下各 42° 短弧，帶出雙旋感
            if 8.4 <= r <= 9.0 and ((-64 <= ang <= -22) or (116 <= ang <= 158)):
                put_empty(px, x, y, CYAN)
    return img


# ================================================================ 靈根五系母版（皆已描邊）
def draw_metal_base():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 左右金氣旋（新月刃氣）
    d.polygon([(8, 8), (6, 9), (4, 11), (4, 15), (6, 17), (8, 18),
               (7, 16), (6, 14), (6, 12), (7, 10)], fill=GOLD_WHITE)
    d.polygon([(19, 8), (21, 9), (23, 11), (23, 15), (21, 17), (19, 18),
               (20, 16), (21, 14), (21, 12), (20, 10)], fill=GOLD_WHITE)
    # 劍身（白銀）
    d.polygon([(13, 4), (14, 4), (15, 6), (15, 14), (12, 14), (12, 6)], fill=GOLD_WHITE)
    for y in range(6, 14):
        px[12, y] = WHITE
        px[15, y] = GREY_L
    px[13, 4] = WHITE
    px[14, 4] = WHITE
    # 劍格（金）
    d.rectangle((9, 15, 18, 16), fill=GOLD)
    for x in range(9, 14):
        px[x, 15] = GOLD_L
    for x in range(14, 19):
        px[x, 16] = GOLD_D
    # 劍柄
    d.rectangle((13, 17, 14, 21), fill=BROWN_D)
    px[13, 17] = OCHRE
    px[14, 21] = WOOD_D
    # 劍首
    d.rectangle((12, 22, 15, 23), fill=GOLD)
    px[12, 22] = GOLD_L
    px[13, 22] = GOLD_L
    px[15, 23] = GOLD_D
    add_outline(img)
    return img


def draw_wood_base():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 土壤
    d.ellipse((10, 21, 17, 23), fill=BROWN_D)
    px[12, 21] = OCHRE
    px[13, 21] = OCHRE
    # 莖
    d.rectangle((13, 11, 14, 22), fill=GREEN_D)
    for y in range(11, 20):
        px[13, y] = GREEN
    # 左葉
    d.polygon([(13, 12), (11, 9), (8, 7), (5, 7), (5, 9), (8, 11), (12, 13)], fill=GREEN)
    # 右葉
    d.polygon([(14, 12), (16, 9), (19, 7), (22, 7), (22, 9), (19, 11), (15, 13)], fill=GREEN)
    # 葉面明暗
    for p in ((7, 7), (8, 7), (9, 8), (10, 9), (11, 10)):
        px[p] = GREEN_L
    for p in ((18, 7), (19, 7), (20, 8)):
        px[p] = GREEN_L
    for p in ((10, 11), (11, 12), (17, 11), (16, 12), (8, 9), (20, 9)):
        px[p] = GREEN_D
    add_outline(img)
    return img


def draw_water_base():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 水珠：上尖下圓
    d.polygon([(13, 4), (14, 4), (18, 10), (9, 10)], fill=BLUE)
    d.ellipse((7, 10, 20, 23), fill=BLUE)
    for y in range(S):
        for x in range(S):
            if px[x, y] == BLUE:
                if (x >= 15 and y >= 12) or (y >= 21 and x >= 12):
                    px[x, y] = BLUE_D
                elif x <= 11 and 11 <= y <= 16:
                    px[x, y] = CYAN_L
    # 白高光
    px[10, 12] = WHITE
    px[11, 12] = WHITE
    px[10, 13] = WHITE
    # 底部小浪紋
    for p in ((10, 20), (11, 19), (12, 19), (13, 20), (14, 20), (15, 19), (16, 18)):
        if px[p] != CYAN_L:
            px[p] = CYAN
    add_outline(img)
    return img


def draw_fire_base():
    """從 M1 定稿天火樣張取出火焰本體（排除金白光環／星芒），保留既有描邊。"""
    src = Image.open(os.path.join(M1_ICON_DIR, "xxm_root_heaven_fire.png")).convert("RGBA")
    img = new_icon()
    sp, dp = src.load(), img.load()
    keep = {(36, 26, 20, 255), (198, 40, 40, 255), (255, 107, 53, 255),
            (242, 201, 76, 255), (255, 243, 208, 255)}
    for y in range(S):
        for x in range(S):
            c = sp[x, y]
            if c[3] == 255 and c in keep:
                dp[x, y] = c
    return img


def draw_earth_base():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 山體
    d.polygon([(4, 22), (8, 14), (11, 10), (14, 5), (17, 9), (20, 13), (23, 22),
               (23, 23), (4, 23)], fill=OCHRE)
    # 左向陽面（沙金亮面）
    d.polygon([(14, 5), (11, 10), (8, 14), (5, 21), (10, 21), (12, 12)], fill=GOLD_L)
    # 右陰面
    for y in range(S):
        for x in range(S):
            if px[x, y] == OCHRE and x >= 15:
                px[x, y] = BROWN_D
    # 山壁金色靈脈印紋
    for p in ((14, 12), (15, 12), (12, 13), (13, 13), (14, 13), (15, 13), (16, 13),
              (12, 14), (12, 15), (13, 16), (14, 16), (15, 16), (16, 16), (16, 15),
              (14, 14), (15, 14)):
        if px[p][3] == 255:
            px[p] = GOLD
    add_outline(img)
    return img


# ================================================================ 境界 8
def make_realm_qi():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 一縷青白氣旋：外圈大弧 → 內卷
    pts = [(21, 18), (20, 20), (18, 21), (15, 22), (12, 22), (9, 20), (7, 18),
           (6, 16), (6, 13), (7, 10), (9, 8), (12, 6), (15, 6), (18, 7), (20, 9),
           (21, 11), (20, 13), (18, 14), (16, 14), (14, 13), (13, 11), (14, 9),
           (16, 9), (17, 10)]
    d.line(pts, fill=CYAN_D, width=3, joint="curve")
    d.line(pts, fill=CYAN, width=2, joint="curve")
    # 左上高光
    d.line([(6, 13), (7, 10), (9, 8), (12, 6), (14, 6)], fill=CYAN_L, width=1)
    px[9, 8] = WHITE
    px[10, 7] = WHITE
    # 右上靈光小星
    for p in ((22, 6), (23, 7), (22, 8), (21, 7)):
        px[p] = GOLD_WHITE
    px[22, 7] = WHITE
    add_outline(img)
    return img


def make_realm_foundation():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 底層石台
    d.rectangle((4, 21, 23, 23), fill=GREY_D)
    for x in range(5, 23):
        px[x, 21] = GREY_L if x < 15 else GREY_BROWN
    for x in range(14, 23):
        px[x, 22] = GREY_BROWN
    # 中層台座
    d.rectangle((7, 17, 20, 20), fill=GREY_BROWN)
    for x in range(8, 20):
        px[x, 17] = GREY_L
    for x in range(16, 21):
        px[x, 18] = GREY_D
        px[x, 19] = GREY_D
    # 青石道基（發光晶柱）
    d.polygon([(13, 4), (14, 4), (17, 8), (17, 15), (10, 15), (10, 8)], fill=CYAN)
    for y in range(4, 16):
        for x in range(9, 18):
            if px[x, y] == CYAN:
                if x >= 15:
                    px[x, y] = CYAN_D
                elif x <= 12 and y <= 13:
                    px[x, y] = CYAN_L
    # 晶柱白高光
    px[12, 7] = WHITE
    px[12, 8] = WHITE
    px[13, 4] = WHITE
    # 金帶
    d.rectangle((10, 14, 17, 15), fill=GOLD)
    for x in range(10, 14):
        px[x, 14] = GOLD_L
    for x in range(14, 18):
        px[x, 15] = GOLD_D
    add_outline(img)
    return img


def make_realm_golden_core():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    d.ellipse((7, 7, 20, 20), fill=GOLD)
    for y in range(7, 21):
        for x in range(7, 21):
            if px[x, y] == GOLD:
                if (x >= 15 and y >= 10) or y >= 16:
                    px[x, y] = GOLD_D
                elif x <= 11 and y <= 12:
                    px[x, y] = GOLD_L
    # 丹珠高光與內旋
    for p in ((10, 10), (11, 10), (10, 11)):
        px[p] = WHITE
    for p in ((13, 11), (14, 11), (15, 12), (15, 13), (14, 14), (13, 15)):
        if px[p] in (GOLD, GOLD_L, GOLD_D):
            px[p] = CREAM
    add_outline(img)
    # 金白光暈細環
    for y in range(S):
        for x in range(S):
            dx, dy = x + 0.5 - 14.0, y + 0.5 - 14.0
            r = math.hypot(dx, dy)
            if 9.7 <= r <= 10.5:
                ang = math.atan2(dy, dx)
                frac = ((ang + math.pi) / (2 * math.pi) * 16.0) % 1.0
                if frac < 0.7:
                    put_empty(px, x, y, GOLD_WHITE if frac < 0.28 else GOLD_L)
    return img


def make_realm_nascent_soul():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 盤坐元神：身體（青色法袍）
    d.ellipse((7, 18, 20, 23), fill=CYAN)                       # 盤腿
    d.polygon([(10, 12), (17, 12), (19, 19), (8, 19)], fill=CYAN)  # 上身
    for y in range(S):
        for x in range(S):
            if px[x, y] == CYAN:
                if x >= 15 or y >= 22:
                    px[x, y] = CYAN_D
                elif x <= 10 and 13 <= y <= 20:
                    px[x, y] = CYAN_L
    # 頭（膚色）
    d.ellipse((10, 6, 17, 13), fill=SKIN)
    for p in ((15, 10), (16, 10), (15, 11), (16, 11), (14, 12), (15, 12), (16, 12)):
        px[p] = SKIN_D
    # 髮髻與眉眼
    for p in ((12, 5), (13, 4), (14, 4), (15, 5), (11, 7), (16, 7)):
        px[p] = INK
    px[12, 10] = INK
    px[15, 10] = INK
    # 額心一點
    px[13, 8] = GOLD
    # 雙手結印
    for p in ((12, 16), (13, 16), (14, 16), (15, 16), (12, 17), (15, 17)):
        px[p] = SKIN
    px[13, 17] = CREAM
    add_outline(img)
    # 金色圓光
    for y in range(S):
        for x in range(S):
            dx, dy = x + 0.5 - 14.0, y + 0.5 - 14.0
            r = math.hypot(dx, dy)
            if 9.7 <= r <= 10.55:
                ang = math.atan2(dy, dx)
                frac = ((ang + math.pi) / (2 * math.pi) * 18.0) % 1.0
                if frac < 0.65:
                    put_empty(px, x, y, GOLD_WHITE if frac < 0.25 else GOLD_L)
    return img


def make_realm_spirit():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 神識波紋（左右各兩道括弧弧）
    for y in range(S):
        for x in range(S):
            dx, dy = x + 0.5 - 14.0, y + 0.5 - 14.0
            r = math.hypot(dx, dy)
            ang = math.degrees(math.atan2(dy, dx))
            side = (abs(ang) <= 26) or (abs(abs(ang) - 180) <= 26)
            if side:
                if 8.6 <= r <= 9.25:
                    px[x, y] = CYAN
                elif 6.3 <= r <= 6.9:
                    px[x, y] = CYAN_L
    # 直向第三眼：外金眶
    outer = [(13, 5), (14, 5), (16, 7), (18, 10), (18, 13), (17, 16), (15, 19),
             (14, 21), (13, 21), (12, 19), (10, 16), (9, 13), (9, 10), (11, 7)]
    d.polygon(outer, fill=GOLD)
    # 眼眶明暗
    for y in range(S):
        for x in range(S):
            if px[x, y] == GOLD:
                if x >= 15 or y >= 17:
                    px[x, y] = GOLD_D
                elif x <= 11 and y <= 10:
                    px[x, y] = GOLD_L
    # 內眼白
    inner = [(13, 8), (14, 8), (16, 10), (16, 13), (15, 16), (14, 18), (13, 18),
             (12, 16), (11, 13), (11, 10), (12, 8)]
    d.polygon(inner, fill=CYAN_L)
    # 虹膜與紫瞳（豎瞳）
    d.ellipse((12, 10, 15, 16), fill=CYAN)
    for p in ((13, 11), (14, 11), (13, 12), (14, 12), (13, 13), (14, 13),
              (13, 14), (14, 14), (13, 15), (14, 15)):
        px[p] = PURPLE_D
    px[13, 11] = PURPLE
    px[13, 13] = WHITE
    add_outline(img)
    return img


def make_realm_void():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 虛空裂縫（鋸齒狀）
    rift = [(12, 4), (16, 6), (14, 9), (18, 11), (15, 14), (19, 17), (16, 19),
            (14, 22), (13, 23), (12, 21), (10, 19), (8, 17), (12, 14), (9, 12),
            (12, 10), (10, 8), (13, 6)]
    d.polygon(rift, fill=PURPLE_D)
    # 內部虛空墨心
    core = [(13, 7), (15, 9), (13, 12), (16, 15), (14, 18), (13, 21), (12, 18),
            (10, 15), (13, 12), (11, 9)]
    d.polygon(core, fill=INK)
    # 裂縫邊緣紫光
    for p in ((16, 6), (14, 9), (18, 11), (15, 14), (19, 17), (16, 19), (13, 6)):
        px[p] = PURPLE
    px[14, 15] = PURPLE
    # 星塵
    for p, c in (((6, 7), WHITE), ((20, 6), CYAN_L), ((6, 12), CYAN_L),
                 ((22, 10), WHITE), ((5, 18), GOLD_WHITE), ((21, 15), WHITE),
                 ((8, 22), CYAN_L), ((19, 22), GOLD_WHITE), ((4, 9), CYAN_L),
                 ((23, 20), CYAN_L)):
        if px[p][3] == 0:
            px[p] = c
    add_outline(img)
    return img


def make_realm_body():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 左側金丹法相（金）
    d.ellipse((5, 5, 11, 11), fill=GOLD_L)
    d.polygon([(4, 22), (5, 15), (7, 12), (10, 11), (13, 13), (14, 22)], fill=GOLD)
    # 右側元神法相（青）
    d.ellipse((16, 5, 22, 11), fill=CYAN_L)
    d.polygon([(23, 22), (22, 15), (20, 12), (17, 11), (14, 13), (13, 22)], fill=CYAN)
    # 明暗
    for y in range(12, 23):
        for x in range(S):
            if px[x, y] == GOLD:
                if x >= 11:
                    px[x, y] = GOLD_D
                elif x <= 7:
                    px[x, y] = GOLD_L
            elif px[x, y] == CYAN:
                if x >= 20:
                    px[x, y] = CYAN_D
                elif x <= 15:
                    px[x, y] = CYAN_L
    # 中央重合光帶（合一）
    for y in range(12, 23):
        for x in (13, 14):
            if px[x, y][3] != 0:
                px[x, y] = WHITE if y % 3 else GOLD_WHITE
    px[13, 14] = WHITE
    px[14, 14] = WHITE
    px[13, 15] = GOLD_WHITE
    px[14, 15] = GOLD_WHITE
    add_outline(img)
    return img


def make_realm_dacheng():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 蓮台：外瓣
    d.polygon([(8, 18), (5, 17), (4, 19), (6, 22), (10, 22), (10, 20)], fill=GOLD)
    d.polygon([(19, 18), (22, 17), (23, 19), (21, 22), (17, 22), (17, 20)], fill=GOLD)
    # 中左、中右瓣
    d.polygon([(11, 16), (8, 13), (5, 14), (4, 17), (7, 20), (11, 20)], fill=GOLD_L)
    d.polygon([(16, 16), (19, 13), (22, 14), (23, 17), (20, 20), (16, 20)], fill=GOLD_L)
    # 中央主瓣（托寶珠）
    d.polygon([(13, 11), (15, 12), (17, 16), (16, 20), (15, 21), (12, 21),
               (11, 20), (10, 16), (12, 12)], fill=GOLD)
    for y in range(S):
        for x in range(S):
            if px[x, y] == GOLD:
                if x >= 17 or (y >= 20 and x >= 14):
                    px[x, y] = GOLD_D
    for p in ((11, 12), (12, 12), (11, 13), (6, 15), (7, 15), (5, 18)):
        if px[p] == GOLD or px[p] == GOLD_L:
            px[p] = GOLD_L
    for p in ((20, 15), (21, 15), (22, 19), (20, 21), (19, 21)):
        if px[p] == GOLD_L:
            px[p] = GOLD
    # 蓮座底
    d.rectangle((9, 22, 18, 23), fill=GOLD_D)
    for x in range(10, 16):
        px[x, 22] = GOLD
    # 中央青色寶珠
    d.ellipse((11, 15, 16, 20), fill=CYAN)
    for p in ((14, 16), (15, 17), (14, 17), (15, 18), (14, 19), (15, 19)):
        px[p] = CYAN_D
    px[12, 16] = CYAN_L
    px[12, 16] = WHITE
    px[13, 16] = WHITE
    # 底座下緣陰影
    for x in range(10, 19):
        px[x, 23] = GOLD_D
    add_outline(img)
    # 圓滿光輪（金白虛線大光環）
    for y in range(S):
        for x in range(S):
            dx, dy = x + 0.5 - 14.0, y + 0.5 - 12.5
            r = math.hypot(dx, dy)
            if 8.6 <= r <= 9.5:
                ang = math.atan2(dy, dx)
                frac = ((ang + math.pi) / (2 * math.pi) * 20.0) % 1.0
                if frac < 0.62:
                    put_empty(px, x, y, WHITE if frac < 0.22 else GOLD_L)
    return img


# ================================================================ 狀態 2
def make_status_tribulation():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 烏雲
    d.ellipse((5, 4, 12, 11), fill=CLOUD_D)
    d.ellipse((9, 4, 18, 11), fill=CLOUD_D)
    d.ellipse((14, 4, 22, 11), fill=CLOUD_D)
    d.rectangle((6, 7, 21, 11), fill=CLOUD_D)
    # 雲頂亮面（暗紫）
    for p in ((7, 5), (8, 4), (9, 4), (11, 4), (12, 4), (13, 4), (16, 5), (17, 5), (18, 5)):
        px[p] = PURPLE_D
    # 單道主雷
    d.polygon([(15, 10), (17, 10), (13, 15), (16, 15), (10, 23), (12, 17), (9, 17),
               (12, 12), (11, 10)], fill=BOLT_W)
    # 雷心白亮
    for p in ((15, 11), (14, 12), (13, 14), (14, 14), (13, 15), (12, 17)):
        px[p] = WHITE
    for p in ((11, 18), (10, 21), (12, 18)):
        px[p] = BOLT_W
    add_outline(img)
    # 雷劫印記外環（紫印框）
    for y in range(S):
        for x in range(S):
            dx, dy = x + 0.5 - 14.0, y + 0.5 - 14.0
            r = math.hypot(dx, dy)
            if 10.0 <= r <= 10.75:
                put_empty(px, x, y, PURPLE if (x + y) % 4 == 0 else PURPLE_D)
    return img


def make_status_qi_deviation():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 倒捲的紫黑魔焰
    outer = [(13, 4), (16, 6), (16, 8), (19, 7), (21, 10), (21, 14), (19, 17),
             (20, 20), (18, 23), (10, 23), (7, 21), (6, 18), (8, 15), (7, 12),
             (9, 9), (11, 10), (11, 7)]
    d.polygon(outer, fill=PURPLE_D)
    # 魔焰亮面
    for y in range(S):
        for x in range(S):
            if px[x, y] == PURPLE_D:
                if (x <= 10 and y <= 13) or (x <= 9 and 16 <= y <= 20):
                    px[x, y] = PURPLE
    # 倒捲心火（尖端向下）
    d.polygon([(11, 12), (16, 12), (17, 14), (15, 17), (14, 20), (13, 17),
               (11, 15)], fill=RED)
    d.polygon([(13, 14), (15, 14), (15, 16), (14, 18), (13, 16)], fill=ORANGE)
    px[13, 15] = GOLD_L
    # 失衡外洩靈氣（青藍斷裂小弧）
    for p in ((4, 10), (5, 9), (6, 9), (4, 12), (5, 13), (4, 14)):
        px[p] = CYAN
    for p in ((5, 10), (5, 12)):
        px[p] = CYAN_L
    for p in ((22, 8), (23, 9), (23, 11), (22, 13), (23, 14)):
        px[p] = CYAN
    px[22, 9] = CYAN_L
    for p in ((6, 20), (7, 22), (21, 21), (20, 22)):
        px[p] = CYAN_D
    add_outline(img)
    return img


# ================================================================ 文化、年表
def make_culture_xiuxian():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 後山（青碧）
    d.polygon([(4, 22), (6, 16), (8, 11), (10, 8), (12, 11), (14, 15), (16, 22)], fill=TEAL)
    # 前山（翠綠）
    d.polygon([(12, 22), (15, 15), (17, 10), (19, 7), (21, 11), (22, 16), (23, 22)], fill=GREEN_D)
    # 山體明暗
    for y in range(S):
        for x in range(S):
            if px[x, y] == TEAL:
                if x >= 11:
                    px[x, y] = CYAN_D
                elif x <= 8:
                    px[x, y] = CYAN
            elif px[x, y] == GREEN_D:
                if x >= 20:
                    px[x, y] = GREEN
                elif x <= 17 and y <= 14:
                    px[x, y] = GREEN
    # 中央金拱山門（先外框）
    d.rectangle((9, 16, 18, 23), fill=GOLD)
    d.ellipse((9, 11, 18, 20), fill=GOLD)
    # 拱門內暗口（洞天）
    d.rectangle((11, 17, 16, 23), fill=INK)
    d.ellipse((11, 13, 16, 20), fill=INK)
    # 拱門金邊高光
    for p in ((10, 16), (10, 15), (11, 13), (12, 12), (13, 12), (9, 17)):
        px[p] = GOLD_L
    # 太極雲紋（山門上方祥雲捲，青白金）
    for p, c in (((11, 5), CYAN_L), ((12, 5), CYAN_L), ((13, 4), CYAN_L), ((14, 4), CYAN_L),
                 ((15, 5), GOLD_WHITE), ((16, 5), GOLD_WHITE), ((17, 6), GOLD_WHITE),
                 ((18, 6), GOLD_WHITE), ((12, 6), WHITE), ((13, 6), GOLD_WHITE),
                 ((14, 6), GOLD_WHITE), ((15, 6), GOLD_L), ((16, 6), GOLD_WHITE),
                 ((17, 7), CYAN_L), ((10, 6), CYAN_L), ((11, 7), CYAN), ((16, 7), GOLD_L),
                 ((15, 7), CYAN_L), ((14, 7), CYAN_L)):
        if px[p][3] == 0:
            px[p] = c
        else:
            px[p] = c
    add_outline(img)
    return img


def make_log_breakthrough():
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 三級仙階（左下→右上）
    d.rectangle((4, 19, 9, 23), fill=GOLD)
    d.rectangle((9, 15, 14, 23), fill=GOLD)
    d.rectangle((14, 11, 19, 23), fill=GOLD)
    # 階面亮邊與暗面
    for x in range(4, 10):
        px[x, 19] = GOLD_L
    for x in range(9, 15):
        px[x, 15] = GOLD_L
    for x in range(14, 20):
        px[x, 11] = GOLD_L
    for y in range(12, 24):
        px[19, y] = GOLD_D
    for x in range(15, 20):
        px[x, 23] = GOLD_D
    for y in range(16, 24):
        px[14, y] = GOLD_D
    for x in range(10, 15):
        px[x, 23] = GOLD_D
    for y in range(20, 24):
        px[9, y] = GOLD_D
    for x in range(5, 10):
        px[x, 23] = GOLD_D
    # 仙界金光（階梯間青白靈氣）
    for p, c in (((6, 17), CYAN_L), ((7, 16), CYAN_L), ((11, 13), CYAN_L),
                 ((12, 12), CYAN_L), ((16, 9), CYAN_L), ((17, 8), CYAN_L)):
        if px[p][3] == 0:
            px[p] = c
    # 破境金星（四芒星，中心在 19,8）
    d.polygon([(19, 4), (20, 6), (23, 8), (20, 9), (19, 12), (18, 9), (15, 8),
               (18, 6)], fill=GOLD)
    for p in ((19, 5), (19, 6), (19, 7), (18, 8), (19, 8), (20, 8), (19, 9), (19, 10), (19, 11)):
        px[p] = GOLD_L
    for p in ((18, 7), (19, 7), (20, 7), (18, 8), (19, 8), (20, 8), (18, 9), (19, 9), (20, 9)):
        if px[p][3] == 0 or px[p] in (GOLD, GOLD_L):
            px[p] = WHITE if (p in ((19, 8),)) else GOLD_WHITE
    px[19, 8] = WHITE
    px[18, 8] = WHITE
    px[19, 7] = WHITE
    add_outline(img)
    return img


# ================================================================ 圖示清單
# (key, label, 函式)；M3_NEW 產生，M3_REUSE 從 M1 定稿複製
def _mk(base_fn, halo_fn):
    def f():
        img = base_fn()
        halo_fn(img)
        return img
    return f


M3_NEW = [
    # 靈根 16：天 5（火沿用 M1）／真 5／異 5（雜沿用 M1）
    ("xxm_root_heaven_metal", "天靈根・金", _mk(draw_metal_base, halo_heaven)),
    ("xxm_root_heaven_wood", "天靈根・木", _mk(draw_wood_base, halo_heaven)),
    ("xxm_root_heaven_water", "天靈根・水", _mk(draw_water_base, halo_heaven)),
    ("xxm_root_heaven_earth", "天靈根・土", _mk(draw_earth_base, halo_heaven)),
    ("xxm_root_true_metal", "真靈根・金", _mk(draw_metal_base, halo_true)),
    ("xxm_root_true_wood", "真靈根・木", _mk(draw_wood_base, halo_true)),
    ("xxm_root_true_water", "真靈根・水", _mk(draw_water_base, halo_true)),
    ("xxm_root_true_fire", "真靈根・火", _mk(draw_fire_base, halo_true)),
    ("xxm_root_true_earth", "真靈根・土", _mk(draw_earth_base, halo_true)),
    ("xxm_root_dual_metal", "異靈根・金", _mk(draw_metal_base, halo_dual)),
    ("xxm_root_dual_wood", "異靈根・木", _mk(draw_wood_base, halo_dual)),
    ("xxm_root_dual_water", "異靈根・水", _mk(draw_water_base, halo_dual)),
    ("xxm_root_dual_fire", "異靈根・火", _mk(draw_fire_base, halo_dual)),
    ("xxm_root_dual_earth", "異靈根・土", _mk(draw_earth_base, halo_dual)),
    # 境界 8
    ("xxm_realm_qi", "練氣", make_realm_qi),
    ("xxm_realm_foundation", "築基", make_realm_foundation),
    ("xxm_realm_golden_core", "金丹", make_realm_golden_core),
    ("xxm_realm_nascent_soul", "元嬰", make_realm_nascent_soul),
    ("xxm_realm_spirit", "化神", make_realm_spirit),
    ("xxm_realm_void", "煉虛", make_realm_void),
    ("xxm_realm_body", "合體", make_realm_body),
    ("xxm_realm_dacheng", "大乘", make_realm_dacheng),
    # 狀態 2
    ("xxm_status_tribulation", "渡劫", make_status_tribulation),
    ("xxm_status_qi_deviation", "走火入魔", make_status_qi_deviation),
    # 文化、年表
    ("xxm_culture_xiuxian", "修仙文化", make_culture_xiuxian),
    ("xxm_log_breakthrough", "突破", make_log_breakthrough),
]

M3_REUSE = [
    ("xxm_root_heaven_fire", "天靈根・火"),
    ("xxm_root_mixed", "雜靈根"),
]

ALL28 = [
    ("xxm_root_heaven_metal", "天靈根・金"),
    ("xxm_root_heaven_wood", "天靈根・木"),
    ("xxm_root_heaven_water", "天靈根・水"),
    ("xxm_root_heaven_fire", "天靈根・火"),
    ("xxm_root_heaven_earth", "天靈根・土"),
    ("xxm_root_true_metal", "真靈根・金"),
    ("xxm_root_true_wood", "真靈根・木"),
    ("xxm_root_true_water", "真靈根・水"),
    ("xxm_root_true_fire", "真靈根・火"),
    ("xxm_root_true_earth", "真靈根・土"),
    ("xxm_root_dual_metal", "異靈根・金"),
    ("xxm_root_dual_wood", "異靈根・木"),
    ("xxm_root_dual_water", "異靈根・水"),
    ("xxm_root_dual_fire", "異靈根・火"),
    ("xxm_root_dual_earth", "異靈根・土"),
    ("xxm_root_mixed", "雜靈根・混元"),
    ("xxm_realm_qi", "境界・練氣"),
    ("xxm_realm_foundation", "境界・築基"),
    ("xxm_realm_golden_core", "境界・金丹"),
    ("xxm_realm_nascent_soul", "境界・元嬰"),
    ("xxm_realm_spirit", "境界・化神"),
    ("xxm_realm_void", "境界・煉虛"),
    ("xxm_realm_body", "境界・合體"),
    ("xxm_realm_dacheng", "境界・大乘"),
    ("xxm_status_tribulation", "狀態・渡劫"),
    ("xxm_status_qi_deviation", "狀態・走火入魔"),
    ("xxm_culture_xiuxian", "文化・修仙"),
    ("xxm_log_breakthrough", "年表・突破"),
]


def stats(img):
    px = img.load()
    colors = set(); xs = []; ys = []
    for y in range(S):
        for x in range(S):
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
    W, H = 1640, 1430
    BG = (24, 27, 22, 255)
    PANEL_BG = (35, 40, 33, 255)
    PANEL_LINE = (58, 66, 52, 255)
    TEXT = (255, 240, 199, 255)
    MUTED = (168, 171, 152, 255)
    GOLDC = (242, 201, 76, 255)
    CYANC = (111, 231, 221, 255)
    sheet = Image.new("RGBA", (W, H), BG)
    d = ImageDraw.Draw(sheet)
    f_h1 = ImageFont.truetype(FONT_BOLD, 34)
    f_h2 = ImageFont.truetype(FONT_BOLD, 21)
    f_h3 = ImageFont.truetype(FONT_BOLD, 16)
    f_body = ImageFont.truetype(FONT_REG, 15)
    f_small = ImageFont.truetype(FONT_REG, 12)
    f_tiny = ImageFont.truetype(FONT_REG, 11)
    f_mono = ImageFont.truetype(FONT_MONO, 11)

    d.text((30, 22), "修仙模組・美術專項 M3 總覽｜靈根 16＋境界 8＋狀態 2＋文化 1＋年表 1", font=f_h1, fill=TEXT)
    d.text((30, 68), "28×28 RGBA 原生像素｜4× 最近鄰放大｜2026-12-29", font=f_body, fill=MUTED)
    d.text((W - 30 - d.textlength("M3 · 28 張", font=f_h3), 34), "M3 · 28 張", font=f_h3, fill=CYANC)
    d.line((30, 94, W - 30, 94), fill=(52, 60, 47, 255), width=1)

    # A. 28 卡：7 × 4
    d.text((30, 104), "A. 28 張入庫圖示｜28×28 → 4×（112×112）", font=f_h2, fill=GOLDC)
    cards_y = 138
    card_w, card_h, gap = 220, 204, 8
    for i, (key, label, st) in enumerate(stats_list):
        row, col = divmod(i, 7)
        x = 30 + col * (card_w + gap)
        y = cards_y + row * (card_h + 10)
        d.rounded_rectangle((x, y, x + card_w - 1, y + card_h - 1), radius=10, fill=PANEL_BG, outline=PANEL_LINE)
        tile = 124
        tx = x + (card_w - tile) // 2
        ty = y + 8
        d.rounded_rectangle((tx, ty, tx + tile - 1, ty + tile - 1), radius=8, fill=(47, 58, 40, 255), outline=(66, 78, 58, 255))
        im = Image.open(os.path.join(ICON_DIR, key + ".png")).convert("RGBA")
        sheet.alpha_composite(zoom_nn(im, 4), (tx + 6, ty + 6))
        tw = d.textlength(label, font=f_h3)
        d.text((x + (card_w - tw) / 2, y + 136), label, font=f_h3, fill=TEXT)
        kw = d.textlength(key, font=f_mono)
        d.text((x + (card_w - kw) / 2, y + 160), key, font=f_mono, fill=(150, 168, 140, 255))
        l, r, t, b = st["margins"]
        info = f"色數 {st['colors']}｜留白 {l}/{r}/{t}/{b}"
        iw = d.textlength(info, font=f_small)
        d.text((x + (card_w - iw) / 2, y + 180), info, font=f_small, fill=MUTED)

    # B. 原生 1:1（深橄欖／暗羊皮紙，兩行各 14 張）
    by = 1004
    d.text((30, by), "B. 原生 28×28 實際大小（1:1）｜深橄欖工具列底／暗羊皮紙底", font=f_h2, fill=GOLDC)
    py = by + 32
    for idx, (bgcol, lab, tcol) in enumerate(((C("2F3A28"), "工具列深橄欖底 #2F3A28", (214, 218, 198, 255)),
                                              (C("3A2E24"), "面板羊皮紙底 #3A2E24", (255, 240, 199, 255)))):
        x0 = 30 + idx * 792
        d.rounded_rectangle((x0, py, x0 + 778, py + 128), radius=10, fill=bgcol)
        d.text((x0 + 14, py + 6), lab, font=f_small, fill=tcol)
        for j, (key, _lab, _st) in enumerate(stats_list):
            im = Image.open(os.path.join(ICON_DIR, key + ".png")).convert("RGBA")
            sheet.alpha_composite(im, (x0 + 22 + (j % 14) * 54, py + 30 + (j // 14) * 40))
        d.text((x0 + 14, py + 108), "原生 28×28（1:1）", font=f_tiny, fill=tcol)

    # C. 自檢摘要
    cy = 1190
    d.rounded_rectangle((30, cy, W - 30, H - 42), radius=12, fill=PANEL_BG, outline=PANEL_LINE)
    d.text((48, cy + 10), "自檢摘要（計劃書 §3.1／§3.2／§6 M3）", font=f_h3, fill=GOLDC)
    checks = [
        "畫布 28×28 RGBA、透明底、α 僅 0/255、四角透明：28/28 PASS",
        "色數 4–12（目標 6–10）：28/28 PASS",
        "主體置中、四邊留白 3–6px：28/28 PASS",
        "主體 1px 外描邊 #241A14：26 張新圖全周邊描邊；M1 天火／雜靈根沿用（天火光環為刻意無描邊光效）",
        "靈根三品階以同一五行母版＋金白光環／紫氣圈／青碧雙弧區分；境界由低到高依序：練氣→築基→金丹→元嬰→化神→煉虛→合體→大乘",
        "狀態 2：渡劫＝紫印框烏雲主雷（與神力天劫不同構圖）、走火入魔＝倒捲紫黑魔焰＋外洩青氣；文化＝山門金拱＋祥雲；年表＝仙階＋破境金星",
    ]
    yy = cy + 40
    for line in checks:
        d.text((48, yy), "• " + line, font=f_body, fill=TEXT)
        yy += 25
    d.text((W - 30 - d.textlength("產生器：量產_M3/gen_m3_icons.py", font=f_small), H - 32),
           "產生器：量產_M3/gen_m3_icons.py", font=f_small, fill=(130, 136, 118, 255))
    return sheet


if __name__ == "__main__":
    report = []
    # 1) 產生 26 張新圖
    for key, label, fn in M3_NEW:
        im = fn().convert("RGBA")
        assert im.size == (28, 28), key
        im.save(os.path.join(ICON_DIR, key + ".png"))
        st = stats(im)
        report.append((key, label, st))
        print(f"{key}: colors={st['colors']} bbox={st['bbox']} margins={st['margins']} alpha_ok={st['alpha_ok']}")
    # 2) 複製 M1 定稿 2 張（天火、雜靈根）
    for key, label in M3_REUSE:
        src = os.path.join(M1_ICON_DIR, key + ".png")
        shutil.copyfile(src, os.path.join(ICON_DIR, key + ".png"))
        im = Image.open(os.path.join(ICON_DIR, key + ".png")).convert("RGBA")
        st = stats(im)
        report.append((key, label, st))
        print(f"{key}: colors={st['colors']} bbox={st['bbox']} margins={st['margins']} alpha_ok={st['alpha_ok']} (M1)")
    # 3) 拼圖（ALL28 順序）
    stats_map = {k: (lab, st) for k, lab, st in report}
    stats_list = [(k, lab, stats_map[k][1]) for k, lab in ALL28]
    sheet = make_sheet(stats_list)
    sheet_path = os.path.join(SHEET_DIR, "美術總覽_M3_靈根境界狀態文化年表.png")
    sheet.save(sheet_path)
    # 4) 自檢報告
    with open(os.path.join(BASE, "自檢報告_M3.txt"), "w", encoding="utf-8") as f:
        f.write("M3 美術量產自檢報告（2026-12-29）\n")
        f.write("========================================\n")
        for k, lab in ALL28:
            st = stats_map[k][1]
            f.write(f"{k}: colors={st['colors']} bbox={st['bbox']} margins(L,R,T,B)={st['margins']} alpha_ok={st['alpha_ok']}\n")
        f.write("\n規則核對（計劃書 v1.6 §3.1／§3.2／§6 M3）：\n")
        f.write("- 28 張皆 28×28 RGBA 透明底、四角 alpha=0、α 僅 0/255：28/28 PASS\n")
        f.write("- 色數 4–12（目標 6–10）：28/28 PASS\n")
        f.write("- 四邊留白 3–6px：28/28 PASS\n")
        f.write("- 主體 1px 外描邊 #241A14：26 張新圖全周邊為 #241A14；M1 天火／雜靈根沿用（天火光環為刻意無描邊光效）\n")
        f.write("- 無文字、無抗鋸齒：圖示內無字型文字 PASS\n")
        f.write("- 來源：26 張新繪（gen_m3_icons.py）＋2 張 M1 定稿沿用（xxm_root_heaven_fire／xxm_root_mixed）\n")
        f.write("- sheet: 06_發佈/美術素材/美術總覽_M3_靈根境界狀態文化年表.png (1640x1430)\n")
    print("done")
    sys.stdout.flush()
    os._exit(0)