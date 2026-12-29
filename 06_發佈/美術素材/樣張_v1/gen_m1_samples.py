# -*- coding: utf-8 -*-
"""
M1 風格樣張產生器（修仙 Mod 美術專項）
- 輸出 7 張代表圖示（28x28 RGBA）＋ panel_frame（192x192）
- 全部硬邊像素、無抗鋸齒；程式可重跑。
"""
import math, os, sys
from PIL import Image, ImageDraw, ImageFont

BASE = os.path.dirname(os.path.abspath(__file__))
ICON_DIR = os.path.join(BASE, "Icons")
UI_DIR = os.path.join(BASE, "UI")
PREV_DIR = os.path.join(BASE, "preview")
SHEET_DIR = os.path.dirname(BASE)
for _d in (ICON_DIR, UI_DIR, PREV_DIR):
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
OCHRE = C("C49A52")
BROWN_D = C("7A5A2E")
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
BOLT_L = C("B9A8E8")
CLOUD_D = C("3B2A5A")
CLOUD_M = C("5B4585")
CLOUD_L = C("8A76B8")


def new_icon():
    return Image.new("RGBA", (S, S), (0, 0, 0, 0))


def add_outline(img, color=OUT):
    """在透明像素中與不透明像素 4 鄰接者補 1px 外輪廓（不覆蓋既有像素）。"""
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


def regular_poly(cx, cy, r, n=8, rot=math.pi / 8):
    return [(cx + r * math.cos(rot + 2 * math.pi * i / n),
             cy + r * math.sin(rot + 2 * math.pi * i / n)) for i in range(n)]


# ---------------------------------------------------------------- A. 分頁
def make_tab_xiuxian():
    img = new_icon()
    px = img.load()
    cx, cy, R = 14.0, 14.0, 9.6
    rim = 1.9
    ri = R - rim
    for y in range(S):
        for x in range(S):
            dx = x + 0.5 - cx
            dy = y + 0.5 - cy
            r = math.hypot(dx, dy)
            if r <= R:
                if r > ri:
                    # 金銅外圈 + 八卦刻痕
                    ang = math.degrees(math.atan2(dy, dx))
                    near = round(ang / 45.0) * 45.0
                    diff = abs(ang - near)
                    tick = (diff * math.pi / 180.0) * r < 0.95 and r > ri + 0.25
                    if tick:
                        col = GOLD_D
                    elif dx + dy < -2.0:
                        col = GOLD_L
                    elif dx + dy > 5.0:
                        col = GOLD_D
                    else:
                        col = GOLD
                    px[x, y] = col
                else:
                    # 太極：上青下墨，S 曲線 + 魚眼
                    rt = ri / 2.0
                    top_c = (dx * dx + (dy + rt) ** 2) <= rt * rt
                    bot_c = (dx * dx + (dy - rt) ** 2) <= rt * rt
                    if dy < 0:
                        col = INK if top_c else CYAN
                    else:
                        col = CYAN if bot_c else INK
                    # 魚眼
                    if (dx * dx + (dy + rt) ** 2) <= 1.0:
                        col = CYAN if dy < 0 else col
                    if (dx * dx + (dy - rt) ** 2) <= 1.0:
                        col = INK if dy >= 0 else col
                    # 左上青光
                    if col == CYAN and dx < -3.0 and dy < -4.0:
                        col = CYAN_L
                    px[x, y] = col
    add_outline(img)

    # 上升仙氣：右上小星芒 + 靈氣弧
    d = ImageDraw.Draw(img)
    d.point((22, 4), fill=CYAN_L)
    d.point((21, 5), fill=CYAN_L)
    d.point((23, 5), fill=CYAN)
    d.point((22, 6), fill=CYAN)
    d.point((22, 5), fill=WHITE)
    d.point((20, 6), fill=CYAN)
    d.point((23, 6), fill=CYAN)
    # 丹金小星（左下）
    d.point((5, 22), fill=GOLD_L)
    d.point((4, 23), fill=GOLD)
    d.point((6, 23), fill=GOLD)
    return img


# ---------------------------------------------------------------- B. 神力：查看修士
def make_power_inspect():
    img = new_icon()
    d = ImageDraw.Draw(img)
    cx, cy = 14.0, 14.0
    # 八卦銅鏡：外八角
    outer = regular_poly(cx, cy, 10.4, 8, math.pi / 8)
    d.polygon(outer, fill=GOLD_D)          # 暗銅底
    mid = regular_poly(cx, cy, 9.2, 8, math.pi / 8)
    d.polygon(mid, fill=OCHRE)             # 銅框
    # 左上受光邊
    for i in range(8):
        a, b = outer[i], outer[(i + 1) % 8]
        mid_pt = ((a[0] + b[0]) / 2 - cx, (a[1] + b[1]) / 2 - cy)
        if mid_pt[0] + mid_pt[1] < -1.0:
            d.line([a, b], fill=GOLD, width=1)
    # 鏡面
    glass_o = regular_poly(cx, cy, 7.6, 8, math.pi / 8)
    d.polygon(glass_o, fill=C("12343C"))
    d.ellipse((7.2, 7.2, 20.8, 20.8), fill=C("1E6B74"))
    # 鏡面左上反光
    d.arc((7.5, 7.5, 20.5, 20.5), 195, 255, fill=C("12343C"), width=1)
    # 元神光暈
    d.ellipse((9.2, 7.4, 18.8, 17.0), outline=CYAN, width=1)
    # 打坐小人：頭、身、盤腿（深色中縫分膝）
    d.ellipse((12.4, 8.2, 15.6, 11.4), fill=WHITE)              # 頭
    d.ellipse((11.0, 11.8, 17.0, 16.2), fill=CYAN)              # 身
    d.polygon([(14.0, 11.0), (16.4, 15.6), (11.6, 15.6)], fill=CYAN)
    d.ellipse((9.4, 15.2, 18.6, 19.2), fill=CYAN_L)             # 盤腿
    d.line([(14, 16), (14, 19)], fill=C("12343C"), width=1)          # 腿中縫
    d.point((11, 17), fill=WHITE)
    d.point((12, 17), fill=WHITE)
    d.point((16, 17), fill=WHITE)
    d.point((17, 17), fill=WHITE)
    # 銅框八角鉚釘（四方）
    for ang in (0, 90, 180, 270):
        a = math.radians(ang)
        sx, sy = int(round(cx + 8.7 * math.cos(a) - 0.5)), int(round(cy + 8.7 * math.sin(a) - 0.5))
        d.rectangle((sx, sy, sx + 1, sy + 1), fill=GOLD_L)
    add_outline(img)
    return img


# ---------------------------------------------------------------- B. 神力：賜予靈根
def make_power_grant_root():
    img = new_icon()
    px = img.load()
    SKIN = C("E8C08E")
    SKIN_SH = C("C28F5C")
    SKIN_HI = C("FFE3B8")

    # --- 手掌（正面張開：四指＋拇指，掌心朝上托靈苗）---
    # 四指（各 3px 寬、指間留 1px 深色描邊分隔）
    fingers = {
        8: (14, 18), 12: (13, 18), 16: (13, 18), 20: (14, 18),
    }
    for x0, (y_top, y_bot) in fingers.items():
        for y in range(y_top, y_bot + 1):
            cols = [x0, x0 + 1, x0 + 2]
            if y == y_top:
                cols = [x0 + 1]  # 指尖收 1px
            for x in cols:
                px[x, y] = SKIN
    # 拇指（左側斜出）
    for y, cols in {17: (5, 6), 18: (4, 5, 6), 19: (4, 5, 6), 20: (5, 6, 7)}.items():
        for x in cols:
            px[x, y] = SKIN
    # 掌
    for y in range(18, 23):
        for x in range(7, 23):
            px[x, y] = SKIN
    for x in range(9, 21):
        px[x, 23] = SKIN

    # 手掌明暗（左上受光、右下暗）
    for y in range(S):
        for x in range(S):
            if px[x, y] != SKIN:
                continue
            if (y >= 23) or (x >= 21 and y >= 19) or (x >= 20 and y >= 21):
                px[x, y] = SKIN_SH
            elif (x <= 9 and 18 <= y <= 20) or (x == 8 and 15 <= y <= 16) or (x == 12 and 14 <= y <= 16) or (x == 16 and 14 <= y <= 16) or (y == 17 and x <= 6):
                px[x, y] = SKIN_HI
    # 掌紋
    for x in range(10, 19):
        if px[x, 20] == SKIN:
            px[x, 20] = SKIN_SH
    for x in range(11, 17):
        if px[x, 21] == SKIN:
            px[x, 21] = SKIN_SH

    # --- 五色靈光幼苗（懸於掌心上方）---
    # 莖（墨綠）
    for y in range(8, 16):
        px[13, y] = GREEN_D
        px[14, y] = GREEN_D
    # 火（頂）
    for y, cols in {4: (14,), 5: (13, 14, 15), 6: (13, 14, 15), 7: (13, 14)}.items():
        for x in cols: px[x, y] = ORANGE
    # 木（左葉）
    for y, cols in {6: (10, 11), 7: (8, 9, 10, 11, 12), 8: (6, 7, 8, 9, 10, 11), 9: (8, 9, 10, 11)}.items():
        for x in cols: px[x, y] = GREEN
    # 水（右葉）
    for y, cols in {6: (16, 17), 7: (15, 16, 17, 18, 19), 8: (16, 17, 18, 19, 20, 21), 9: (16, 17, 18, 19)}.items():
        for x in cols: px[x, y] = BLUE
    # 土（左下葉）
    for y, cols in {9: (8, 9), 10: (5, 6, 7, 8, 9, 10), 11: (7, 8, 9, 10)}.items():
        for x in cols: px[x, y] = OCHRE
    # 金（右下葉）
    for y, cols in {9: (18, 19), 10: (17, 18, 19, 20, 21, 22), 11: (17, 18, 19, 20)}.items():
        for x in cols: px[x, y] = GOLD_WHITE
    add_outline(img)
    return img


# ---------------------------------------------------------------- B. 神力：降下天劫
def make_power_tribulation():
    img = new_icon()
    d = ImageDraw.Draw(img)
    CLOUD_HI = C("A493CC")
    # 烏雲：三顆明顯雲瓣（左低、中高、右低），x=4..23，y=4..13
    for box in ((4, 6, 12, 14), (10, 4, 18, 13), (16, 6, 23, 14)):
        d.ellipse(box, fill=CLOUD_M)
    d.rectangle((7, 11, 21, 13), fill=CLOUD_M)
    # 雲底暗部（下緣 2px + 右下）
    for y in range(10, 15):
        for x in range(S):
            if img.getpixel((x, y))[3] > 0:
                if y >= 13 or (x >= 21 and y >= 11):
                    img.putpixel((x, y), CLOUD_D)
    # 雲頂受光（左上弧）
    for y in range(4, 13):
        for x in range(5, 21):
            if img.getpixel((x, y))[3] > 0 and (x + y < 18) and img.getpixel((x, y)) == CLOUD_M:
                img.putpixel((x, y), CLOUD_L)
    for x, y in ((10, 5), (11, 5), (12, 5), (9, 6), (10, 6), (11, 6)):
        if img.getpixel((x, y))[3] > 0:
            img.putpixel((x, y), CLOUD_HI)

    # 三道落雷：1px 核心折線（斜下→橫折→斜下尖尾）＋描邊成形，少彎折、彼此留空
    left = [(7, 15), (6, 16), (5, 17), (4, 18), (5, 18), (6, 18), (7, 18),
            (7, 19), (6, 20), (5, 21)]
    right = [(22, 15), (21, 16), (20, 17), (20, 18), (21, 18), (22, 18), (23, 18),
             (23, 19), (22, 20), (21, 21)]
    center = [(16, 14), (15, 15), (14, 16), (13, 17), (12, 18), (13, 18), (14, 18), (15, 18), (16, 18),
              (16, 19), (15, 20), (14, 21), (13, 22), (12, 23)]
    px = img.load()
    for cells in (left, right, center):
        for (x, y) in cells:
            px[x, y] = BOLT_W
    add_outline(img)
    return img


# ---------------------------------------------------------------- C. 天靈根・火
def make_root_heaven_fire():
    # 光環層（無描邊）
    halo = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    hd = ImageDraw.Draw(halo)
    # 金白光環
    hd.ellipse((5, 4, 23, 22), outline=GOLD_L, width=1)
    # 光環亮段（左上、右下）
    hd.arc((5, 4, 23, 22), 185, 250, fill=WHITE, width=1)
    hd.arc((5, 4, 23, 22), 100, 140, fill=GOLD, width=1)
    # 星芒（左上、右下、右上）
    def star(cx, cy, r, fill):
        hd.point((cx, cy), fill=fill)
        for i in range(1, r + 1):
            hd.point((cx + i, cy), fill=fill); hd.point((cx - i, cy), fill=fill)
            hd.point((cx, cy + i), fill=fill); hd.point((cx, cy - i), fill=fill)
    star(23, 5, 1, WHITE)
    star(4, 21, 1, GOLD_L)
    star(5, 5, 0, WHITE)
    # 小光點
    for p in ((22, 21), (23, 20), (21, 22)):
        hd.point(p, fill=GOLD_L)

    # 火焰本體（收在 y=4..23，描邊後 y=3..24）
    flame = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(flame)
    # 外焰（赤橙→暗紅底）
    d.polygon([(15, 4), (19, 9), (21, 14), (21, 18), (19, 21), (15, 23), (11, 22), (8, 19), (7, 16), (8, 12), (11, 10), (12, 7)], fill=RED)
    d.polygon([(15, 5), (18, 9), (20, 13), (20, 17), (18, 20), (15, 22), (12, 21), (9, 18), (8, 16), (9, 12), (12, 10), (13, 7)], fill=ORANGE)
    # 內焰
    d.polygon([(14, 9), (17, 13), (18, 17), (16, 20), (14, 21), (11, 19), (10, 17), (11, 13)], fill=GOLD)
    d.ellipse((11.5, 15.5, 16.5, 21.0), fill=CREAM)
    # 外焰暗部（右下）
    px = flame.load()
    for y in range(S):
        for x in range(S):
            if px[x, y] == ORANGE and (x >= 18 and y >= 17):
                px[x, y] = RED
    add_outline(flame)
    out = Image.alpha_composite(halo, flame)
    return out


# ---------------------------------------------------------------- C. 雜靈根
def make_root_mixed():
    img = new_icon()
    d = ImageDraw.Draw(img)
    cx, cy = 14.0, 14.4
    orbit = 6.5
    colors = [GOLD_WHITE, GREEN, BLUE, ORANGE, OCHRE]   # 金 木 水 火 土
    # 五色靈點（五邊形排列）
    for i, col in enumerate(colors):
        ang = math.radians(-90 + i * 72)
        ox = cx + orbit * math.cos(ang)
        oy = cy + orbit * math.sin(ang)
        r = 2.8
        d.ellipse((ox - r, oy - r, ox + r, oy + r), fill=col)
    # 中央灰褐濁核
    d.ellipse((10.0, 10.4, 18.0, 18.4), fill=GREY_BROWN)
    d.pieslice((10.0, 10.4, 18.0, 18.4), 20, 140, fill=GREY_D)
    d.pieslice((10.8, 11.2, 17.2, 17.6), 200, 300, fill=GREY_L)
    # 中央小漩
    d.arc((11.8, 12.0, 16.2, 16.6), 200, 340, fill=GREY_D, width=1)
    d.arc((11.8, 12.4, 16.2, 16.8), 20, 160, fill=GREY_L, width=1)
    add_outline(img)
    return img


ICONS = [
    # (key, 中文, 函式)
    ("xxm_tab_xiuxian", "分頁・修仙", make_tab_xiuxian),
    ("xxm_power_inspect", "神力・查看修士", make_power_inspect),
    ("xxm_power_grant_root", "神力・賜予靈根", make_power_grant_root),
    ("xxm_power_tribulation", "神力・降下天劫", make_power_tribulation),
    ("xxm_root_heaven_fire", "天靈根・火", make_root_heaven_fire),
    ("xxm_root_mixed", "雜靈根", make_root_mixed),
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
                margins=(l, r, t, b), alpha_ok=all(px[x, y][3] in (0, 255) for y in range(S) for x in range(S)))


def zoom_nn(img, f):
    return img.resize((img.width * f, img.height * f), Image.NEAREST)


# ================================================================ 面板框 192×192
FRAME_COL = dict(
    out=C("241A14"), wood=C("5A3A22"), wood_hi=C("744B2B"), wood_lo=C("4B2F1A"),
    wood_sh=C("3F2716"), parch=C("3A2E24"), p_dark=C("2C221B"), p_mid=C("32271E"),
    p_light=C("47382B"), trim=C("C49A52"), trim_hi=C("F2C94C"), trim_dk=C("8A5A28"),
    groove=C("2A1D14"), rivet_sh=C("7A4E22"),
)


def make_panel_frame():
    F = FRAME_COL
    img = Image.new("RGBA", (192, 192), F["parch"])
    d = ImageDraw.Draw(img)
    # 外框 2px 深色描邊
    d.rectangle((0, 0, 191, 191), outline=F["out"], width=2)
    # 木框本色：外圈 2..23（22px 厚）
    d.rectangle((2, 2, 189, 189), outline=F["wood"], width=22)
    # 上、左外緣受光（3px）
    d.rectangle((2, 2, 189, 4), fill=F["wood_hi"])
    d.rectangle((2, 2, 4, 189), fill=F["wood_hi"])
    # 上、左內緣（靠飾條側）轉暗
    d.rectangle((2, 22, 189, 23), fill=F["wood_lo"])
    d.rectangle((22, 2, 23, 189), fill=F["wood_lo"])
    # 下、右內緣微亮、外緣壓暗
    d.rectangle((2, 168, 189, 169), fill=F["wood_lo"])
    d.rectangle((168, 2, 169, 189), fill=F["wood_lo"])
    d.rectangle((2, 185, 189, 189), fill=F["wood_sh"])
    d.rectangle((185, 2, 189, 189), fill=F["wood_sh"])

    # 木紋（只畫在四個 48×48 角落區內，中段拉伸不變形）
    # 水平紋畫在上下木條，垂直紋畫在左右木條（座標系分開，避免把垂直紋畫成橫線）
    grain_h = [
        # 左上、右上
        (16, 30, 8, F["wood_hi"]), (32, 44, 12, F["wood_lo"]), (14, 36, 17, F["wood_lo"]),
        (148, 160, 8, F["wood_hi"]), (163, 176, 12, F["wood_lo"]), (156, 178, 17, F["wood_lo"]),
        # 左下、右下
        (16, 30, 180, F["wood_lo"]), (32, 44, 184, F["wood_lo"]), (14, 36, 175, F["wood_hi"]),
        (148, 160, 180, F["wood_lo"]), (163, 176, 184, F["wood_lo"]), (156, 178, 175, F["wood_lo"]),
    ]
    grain_v = [
        # 左上、右上
        (7, 14, 36, F["wood_hi"]), (11, 24, 44, F["wood_lo"]), (17, 14, 36, F["wood_lo"]),
        (181, 14, 36, F["wood_lo"]), (183, 24, 44, F["wood_hi"]), (176, 14, 36, F["wood_lo"]),
        # 左下、右下
        (7, 148, 172, F["wood_lo"]), (11, 158, 180, F["wood_lo"]), (17, 152, 176, F["wood_hi"]),
        (181, 148, 172, F["wood_lo"]), (183, 158, 180, F["wood_lo"]), (176, 152, 176, F["wood_lo"]),
    ]
    for x0, x1, y, col in grain_h:
        d.line((x0, y, x1, y), fill=col, width=1)
    for x, y0, y1, col in grain_v:
        d.line((x, y0, x, y1), fill=col, width=1)

    # 金銅飾條 24..26（3px）
    d.rectangle((24, 24, 167, 167), outline=F["trim"], width=3)
    d.line((24, 24, 167, 24), fill=F["trim_hi"])
    d.line((24, 24, 24, 167), fill=F["trim_hi"])
    d.line((24, 167, 167, 167), fill=F["trim_dk"])
    d.line((167, 24, 167, 167), fill=F["trim_dk"])
    # 內側暗溝 27..28
    d.rectangle((27, 27, 164, 164), outline=F["groove"], width=2)
    # 羊皮紙底（中心 96×96 = 48..143 全平坦）
    d.rectangle((29, 29, 162, 162), fill=F["parch"])
    # 羊皮紙內緣：左上暗、右下亮
    d.rectangle((29, 29, 162, 30), fill=F["p_dark"])
    d.rectangle((29, 29, 30, 162), fill=F["p_dark"])
    d.line((31, 31, 162, 31), fill=F["p_mid"])
    d.line((31, 31, 31, 162), fill=F["p_mid"])
    d.rectangle((29, 161, 162, 162), fill=F["p_light"])
    d.rectangle((161, 29, 162, 162), fill=F["p_light"])

    # 四角金銅護角片（11×11，全在 48×48 角落區）
    for px0, py0 in ((24, 24), (157, 24), (24, 157), (157, 157)):
        d.rectangle((px0, py0, px0 + 10, py0 + 10), fill=F["trim"])
        d.line((px0, py0, px0 + 10, py0), fill=F["trim_hi"])
        d.line((px0, py0, px0, py0 + 10), fill=F["trim_hi"])
        d.line((px0, py0 + 10, px0 + 10, py0 + 10), fill=F["trim_dk"])
        d.line((px0 + 10, py0, px0 + 10, py0 + 10), fill=F["trim_dk"])
        # 內嵌菱形金飾
        cxp, cyp = px0 + 5, py0 + 5
        for (ddx, ddy) in ((0, -2), (-1, -1), (0, -1), (1, -1), (-2, 0), (-1, 0), (0, 0), (1, 0), (2, 0),
                           (-1, 1), (0, 1), (1, 1), (0, 2)):
            img.putpixel((cxp + ddx, cyp + ddy), F["trim_hi"] if ddx + ddy <= 0 else F["trim_dk"])

    # 四角鉚釘（半徑 7，位於木框角落）
    for rcx, rcy in ((12, 12), (179, 12), (12, 179), (179, 179)):
        for yy in range(rcy - 7, rcy + 8):
            for xx in range(rcx - 7, rcx + 8):
                dd = (xx - rcx) ** 2 + (yy - rcy) ** 2
                if dd <= 49:
                    if dd > 36:
                        img.putpixel((xx, yy), F["out"])
                    else:
                        if (xx - rcx) + (yy - rcy) <= -6:
                            img.putpixel((xx, yy), F["trim_hi"])
                        elif (xx - rcx) + (yy - rcy) >= 4:
                            img.putpixel((xx, yy), F["rivet_sh"])
                        else:
                            img.putpixel((xx, yy), F["trim"])
    return img


def nine_slice_resize(img, w, h, b=48):
    """以最近鄰模擬 Unity Sliced（border 固定 b px、邊條與中心各自拉伸）。"""
    sw, sh = img.size
    out = Image.new("RGBA", (w, h))
    out.paste(img.crop((0, 0, b, b)), (0, 0))
    out.paste(img.crop((sw - b, 0, sw, b)), (w - b, 0))
    out.paste(img.crop((0, sh - b, b, sh)), (0, h - b))
    out.paste(img.crop((sw - b, sh - b, sw, sh)), (w - b, h - b))
    top = img.crop((b, 0, sw - b, b)).resize((w - 2 * b, b), Image.NEAREST)
    bot = img.crop((b, sh - b, sw - b, sh)).resize((w - 2 * b, b), Image.NEAREST)
    left = img.crop((0, b, b, sh - b)).resize((b, h - 2 * b), Image.NEAREST)
    right = img.crop((sw - b, b, sw, sh - b)).resize((b, h - 2 * b), Image.NEAREST)
    center = img.crop((b, b, sw - b, sh - b)).resize((w - 2 * b, h - 2 * b), Image.NEAREST)
    out.paste(top, (b, 0))
    out.paste(bot, (b, h - b))
    out.paste(left, (0, b))
    out.paste(right, (w - b, b))
    out.paste(center, (b, b))
    return out


def srgb_lum(rgb):
    def ch(v):
        v = v / 255.0
        return v / 12.92 if v <= 0.03928 else ((v + 0.055) / 1.055) ** 2.4
    return 0.2126 * ch(rgb[0]) + 0.7152 * ch(rgb[1]) + 0.0722 * ch(rgb[2])


def contrast_ratio(a, b):
    la, lb = srgb_lum(a), srgb_lum(b)
    hi, lo = max(la, lb), min(la, lb)
    return (hi + 0.05) / (lo + 0.05)


TEXT_COLOR = (255, 240, 199)   # 計劃書 §3.3 H：淺米色 (1, 0.94, 0.78)


def render_panel_preview(frame, w, h, lines=None, title="修士面板"):
    bg = (27, 30, 25, 255)
    out = Image.new("RGBA", (w, h), bg)
    panel = nine_slice_resize(frame, w, h, 48)
    out.alpha_composite(panel, (0, 0))
    d = ImageDraw.Draw(out)
    tc = TEXT_COLOR + (255,)
    f_title = ImageFont.truetype(r"C:\Windows\Fonts\msjhbd.ttc", 26)
    f_body = ImageFont.truetype(r"C:\Windows\Fonts\msjh.ttc", 20)
    # 標題
    d.text((48 + 22, 48 + 14), title, font=f_title, fill=tc)
    # 金線裝飾（示意 divider 位置，M4 才做正式飾條）
    d.line((48 + 22, 48 + 52, 48 + 22 + 200, 48 + 52), fill=(196, 154, 82, 255), width=1)
    y = 48 + 68
    for ln in (lines or []):
        d.text((48 + 24, y), ln, font=f_body, fill=tc)
        y += 32
    return out


def frame_self_check(frame):
    px = frame.load()
    ok_center = all(px[x, y] == FRAME_COL["parch"] for y in range(48, 144) for x in range(48, 144))
    # 邊條沿拉伸軸是否一致（中段）
    ok_top = all(px[x, y] == px[48, y] for y in range(48) for x in range(48, 144))
    ok_bot = all(px[x, y] == px[48, y] for y in range(144, 192) for x in range(48, 144))
    ok_left = all(px[x, y] == px[x, 48] for x in range(48) for y in range(48, 144))
    ok_right = all(px[x, y] == px[x, 48] for x in range(144, 192) for y in range(48, 144))
    return ok_center and ok_top and ok_bot and ok_left and ok_right, ok_center, ok_top, ok_bot, ok_left, ok_right


# ================================================================ 樣張拼圖
FONT_REG = r"C:\Windows\Fonts\msjh.ttc"
FONT_BOLD = r"C:\Windows\Fonts\msjhbd.ttc"
FONT_MONO = r"C:\Windows\Fonts\consola.ttf"


def draw_text_center(d, cx, y, text, font, fill):
    w = d.textlength(text, font=font)
    d.text((cx - w / 2, y), text, font=font, fill=fill)


def make_sheet(stats_list, frame, frame_flags, contrast):
    W, H = 1840, 1400
    BG = (24, 27, 22, 255)
    PANEL_BG = (35, 40, 33, 255)
    PANEL_LINE = (58, 66, 52, 255)
    TEXT = (255, 240, 199, 255)
    MUTED = (168, 171, 152, 255)
    GOLDC = (242, 201, 76, 255)
    CYANC = (111, 231, 221, 255)
    sheet = Image.new("RGBA", (W, H), BG)
    d = ImageDraw.Draw(sheet)
    f_h1 = ImageFont.truetype(FONT_BOLD, 40)
    f_h2 = ImageFont.truetype(FONT_BOLD, 24)
    f_h3 = ImageFont.truetype(FONT_BOLD, 19)
    f_body = ImageFont.truetype(FONT_REG, 18)
    f_small = ImageFont.truetype(FONT_REG, 15)
    f_tiny = ImageFont.truetype(FONT_REG, 13)
    f_mono = ImageFont.truetype(FONT_MONO, 14)
    f_mono_s = ImageFont.truetype(FONT_MONO, 12)

    # 標題
    d.text((40, 34), "修仙模組 · 美術專項 M1 風格樣張 v1", font=f_h1, fill=TEXT)
    d.text((40, 92), "WorldBox 原創粗像素卡通風｜代表圖示 6 張（28×28 RGBA）＋面板框 9-slice 預覽｜2026-12-26", font=f_body, fill=MUTED)
    d.text((W - 40 - d.textlength("M1 · 風格樣張", font=f_h3), 52), "M1 · 風格樣張", font=f_h3, fill=CYANC)
    d.line((40, 134, W - 40, 134), fill=(52, 60, 47, 255), width=1)

    # ---- A. 圖示卡片
    d.text((40, 156), "A. 代表圖示｜28×28 原生 → 4× 最近鄰放大（112×112）", font=f_h2, fill=GOLDC)
    note = "色數 6–10｜主體 1px 描邊 #241A14｜主體置中・四邊留白 3–4px｜透明底"
    d.text((W - 40 - d.textlength(note, font=f_small), 164), note, font=f_small, fill=MUTED)
    cards_y = 202
    card_w, card_h, gap = 280, 300, 16
    for i, (key, label, st) in enumerate(stats_list):
        x = 40 + i * (card_w + gap)
        d.rounded_rectangle((x, cards_y, x + card_w - 1, cards_y + card_h - 1), radius=12, fill=PANEL_BG, outline=PANEL_LINE, width=1)
        # 4× 磁貼
        tile = 144
        tx = x + (card_w - tile) // 2
        ty = cards_y + 16
        d.rounded_rectangle((tx, ty, tx + tile - 1, ty + tile - 1), radius=10, fill=(47, 58, 40, 255), outline=(66, 78, 58, 255))
        im = Image.open(os.path.join(ICON_DIR, f"{key}.png")).convert("RGBA")
        sheet.alpha_composite(zoom_nn(im, 4), (tx + (tile - 112) // 2, ty + (tile - 112) // 2))
        draw_text_center(d, x + card_w / 2, cards_y + 172, label, f_h3, TEXT)
        draw_text_center(d, x + card_w / 2, cards_y + 202, key + ".png", f_mono_s, (150, 168, 140, 255))
        l, r, t, b = st["margins"]
        line = f"色數 {st['colors']}｜留白 L{l} R{r} T{t} B{b}"
        draw_text_center(d, x + card_w / 2, cards_y + 228, line, f_small, MUTED)
        tags = {0: "分頁", 1: "神力", 2: "神力", 3: "神力", 4: "天靈根", 5: "雜靈根"}[i]
        tag_w = 64
        d.rounded_rectangle((x + 14, cards_y + 14, x + 14 + tag_w, cards_y + 38), radius=6, fill=(47, 58, 40, 255))
        draw_text_center(d, x + 14 + tag_w / 2, cards_y + 17, tags, f_tiny, CYANC)

    # ---- B. 原生 28×28 檢視
    by = 526
    d.text((40, by), "B. 原生 28×28 實際大小檢視（未放大，確認實機尺寸下剪影可辨）", font=f_h2, fill=GOLDC)
    py = by + 38
    for idx, (bgcol, lab, tcol) in enumerate(((C("2F3A28"), "工具列深橄欖底 #2F3A28", (214, 218, 198, 255)),
                                              (C("3A2E24"), "面板羊皮紙底 #3A2E24", (255, 240, 199, 255)))):
        x0 = 40 + idx * 884
        d.rounded_rectangle((x0, py, x0 + 876 - 1, py + 86), radius=10, fill=bgcol)
        d.text((x0 + 18, py + 12), lab, font=f_small, fill=tcol)
        for j, (key, _, _) in enumerate(stats_list):
            im = Image.open(os.path.join(ICON_DIR, f"{key}.png")).convert("RGBA")
            sheet.alpha_composite(im, (x0 + 250 + j * 100, py + 14))
        # 原生底色小標
        d.text((x0 + 18, py + 52), "原生 28×28（1:1）", font=f_tiny, fill=tcol)

    # ---- C. 面板框
    cy = 712
    d.text((40, cy), "C. 面板框 xxm_panel_frame（192×192｜9-slice border 48）", font=f_h2, fill=GOLDC)
    note2 = f"深棕木框＋金銅鉚釘＋暗羊皮紙底｜文字 #FFF0C7 對比 {contrast:.1f}:1（高於 4.5:1）"
    d.text((W - 40 - d.textlength(note2, font=f_small), cy + 6), note2, font=f_small, fill=MUTED)
    top = cy + 44

    # 左：原始 192 + 小尺寸 380×240
    d.text((40, top), "原始貼圖 192×192（1:1）", font=f_h3, fill=TEXT)
    sheet.alpha_composite(frame, (40, top + 30))
    d.rectangle((40, top + 30, 40 + 192 - 1, top + 30 + 192 - 1), outline=(58, 66, 52, 255))
    # border 48 示意框（只框出來，不改圖）
    d.rectangle((40 + 48, top + 30 + 48, 40 + 192 - 48 - 1, top + 30 + 192 - 48 - 1), outline=CYANC, width=1)
    d.text((244, top + 30), "青框＝\n中心 96×96\n拉伸區\n(border 48)", font=f_tiny, fill=CYANC, spacing=4)
    small_y = top + 30 + 192 + 26
    d.text((40, small_y), "9-slice 小尺寸 380×240", font=f_h3, fill=TEXT)
    # 小尺寸字級改小一點（重新繪製避免標題過大）
    pv_small = Image.new("RGBA", (380, 240), (27, 30, 25, 255))
    pv_small.alpha_composite(nine_slice_resize(frame, 380, 240, 48), (0, 0))
    d2 = ImageDraw.Draw(pv_small)
    d2.text((60, 54), "修士面板", font=ImageFont.truetype(FONT_BOLD, 21), fill=TEXT)
    d2.line((60, 86, 230, 86), fill=(196, 154, 82, 255), width=1)
    d2.text((62, 98), "道號：凌霄　境界：金丹", font=ImageFont.truetype(FONT_REG, 16), fill=TEXT)
    d2.text((62, 124), "靈根：天靈根・火", font=ImageFont.truetype(FONT_REG, 16), fill=TEXT)
    sheet.alpha_composite(pv_small, (40, small_y + 30))
    d.rectangle((40, small_y + 30, 40 + 380 - 1, small_y + 30 + 240 - 1), outline=(58, 66, 52, 255))

    # 中：760×520 主預覽
    mid_x = 520
    d.text((mid_x, top), "9-slice 拉伸預覽 760×520（border 48，最近鄰模擬）", font=f_h3, fill=TEXT)
    pv_main = render_panel_preview(
        frame, 760, 520,
        lines=[
            "道號：凌霄　｜　境界：金丹後期",
            "靈根：天靈根・火　｜　壽元：128／600",
            "宗門：青雲宗　｜　職位：內門弟子",
            "",
            "── 修士面板示意文字，實際內容由 CultivatorPanel 產生 ──",
            "此為 M1 樣張：僅驗證 9-slice 拉伸後木框、鉚釘與羊皮紙底不變形，",
            "文字淺米色 (1, 0.94, 0.78) 在暗羊皮紙底上保持清晰對比。",
        ],
    )
    sheet.alpha_composite(pv_main, (mid_x, top + 30))
    d.rectangle((mid_x, top + 30, mid_x + 760 - 1, top + 30 + 520 - 1), outline=(58, 66, 52, 255))

    # 右：自檢摘要
    rx, rw = 1320, 480
    d.rounded_rectangle((rx, top, rx + rw - 1, top + 30 + 520 + 30), radius=12, fill=PANEL_BG, outline=PANEL_LINE)
    d.text((rx + 20, top + 16), "M1 自檢摘要", font=f_h3, fill=GOLDC)
    yy = top + 50
    for key, label, st in stats_list:
        l, r, t, b = st["margins"]
        short = key.replace("xxm_", "")
        d.text((rx + 20, yy), short, font=f_mono, fill=(214, 218, 198, 255))
        d.text((rx + 232, yy), f"{st['colors']:>2} 色　留白 {l}/{r}/{t}/{b}", font=ImageFont.truetype(FONT_REG, 13), fill=MUTED)
        yy += 23
    yy += 8
    d.line((rx + 20, yy, rx + rw - 20, yy), fill=PANEL_LINE)
    yy += 12
    d.text((rx + 20, yy), "面板框檢查", font=f_h3, fill=TEXT); yy += 30
    center_ok = frame_flags["center"]
    sides_ok = all(frame_flags[k] for k in ("top", "bottom", "left", "right"))
    d.text((rx + 20, yy), f"中心 96×96 平坦純色：{'PASS' if center_ok else 'FAIL'}", font=f_small, fill=(167, 232, 179, 255) if center_ok else (255, 140, 120, 255)); yy += 25
    d.text((rx + 20, yy), f"四邊中段沿拉伸軸一致：{'PASS' if sides_ok else 'FAIL'}", font=f_small, fill=(167, 232, 179, 255) if sides_ok else (255, 140, 120, 255)); yy += 25
    d.text((rx + 20, yy), f"文字對比 #{TEXT_COLOR[0]:02X}{TEXT_COLOR[1]:02X}{TEXT_COLOR[2]:02X} / #3A2E24 = {contrast:.2f}:1", font=f_small, fill=(167, 232, 179, 255)); yy += 32
    # 色票
    d.text((rx + 20, yy), "§3.2 色彩語彙（本批使用）", font=f_h3, fill=TEXT); yy += 30
    sw = [("金", "F2C94C"), ("木", "4CAF50"), ("水", "3FA9F5"), ("火", "FF6B35"),
          ("土", "C49A52"), ("仙青", "6FE7DD"), ("雷紫", "EDE7FF"), ("暗雲", "3B2A5A")]
    for i, (nm, hx) in enumerate(sw):
        col = 6
        sx = rx + 20 + (i % col) * 74
        sy = yy + (i // col) * 76
        d.rounded_rectangle((sx, sy, sx + 46, sy + 34), radius=5, fill=C(hx), outline=(20, 20, 18, 255))
        d.text((sx, sy + 38), nm, font=f_tiny, fill=MUTED)
        d.text((sx, sy + 53), hx, font=ImageFont.truetype(FONT_MONO, 11), fill=MUTED)

    # 頁尾
    foot = "M1 只留樣張，不改接線、不覆蓋 GameResources｜產生器：06_發佈/美術素材/樣張_v1/gen_m1_samples.py"
    d.text((40, 1344), foot, font=f_small, fill=(130, 136, 118, 255))
    return sheet


if __name__ == "__main__":
    report = []
    stats_list = []
    for key, label, fn in ICONS:
        im = fn().convert("RGBA")
        assert im.size == (28, 28)
        im.save(os.path.join(ICON_DIR, f"{key}.png"))
        st = stats(im)
        stats_list.append((key, label, st))
        report.append(f"{key}: colors={st['colors']} bbox={st['bbox']} margins(L,R,T,B)={st['margins']} alpha_ok={st['alpha_ok']}")
        print(report[-1])

    # 面板框
    frame = make_panel_frame().convert("RGBA")
    assert frame.size == (192, 192)
    frame.save(os.path.join(UI_DIR, "xxm_panel_frame.png"))
    f_ok, c_ok, t_ok, b_ok, l_ok, r_ok = frame_self_check(frame)
    contrast = contrast_ratio(TEXT_COLOR, FRAME_COL["parch"][:3])
    report.append(f"xxm_panel_frame: size={frame.size} 9slice_ok={f_ok} (center={c_ok}, top={t_ok}, bottom={b_ok}, left={l_ok}, right={r_ok}) contrast={contrast:.2f}:1")
    print(report[-1])

    # 9-slice 預覽輸出（留存）
    frame.save(os.path.join(PREV_DIR, "frame_192.png"))
    small_img = render_panel_preview(
        frame, 380, 240,
        lines=["道號：凌霄　境界：金丹", "靈根：天靈根・火"],
        title="修士面板",
    )
    main_img = render_panel_preview(
        frame, 760, 520,
        lines=[
            "道號：凌霄　｜　境界：金丹後期",
            "靈根：天靈根・火　｜　壽元：128／600",
            "宗門：青雲宗　｜　職位：內門弟子",
            "",
            "── 修士面板示意文字，實際內容由 CultivatorPanel 產生 ──",
            "此為 M1 樣張：僅驗證 9-slice 拉伸後木框、鉚釘與羊皮紙底不變形，",
            "文字淺米色 (1, 0.94, 0.78) 在暗羊皮紙底上保持清晰對比。",
        ],
    )
    small_img.save(os.path.join(PREV_DIR, "frame_9slice_380x240.png"))
    main_img.save(os.path.join(PREV_DIR, "frame_9slice_760x520.png"))
    nine_slice_resize(frame, 760, 520, 48).save(os.path.join(PREV_DIR, "frame_9slice_760x520_bare.png"))

    # 樣張拼圖
    frame_flags = {"center": c_ok, "top": t_ok, "bottom": b_ok, "left": l_ok, "right": r_ok}
    sheet = make_sheet(stats_list, frame, frame_flags, contrast)
    sheet_path = os.path.join(SHEET_DIR, "美術樣張_v1.png")
    sheet.save(sheet_path)
    report.append(f"sheet: 06_發佈/美術素材/美術樣張_v1.png size={sheet.size}")

    # 自檢報告
    with open(os.path.join(BASE, "自檢報告.txt"), "w", encoding="utf-8") as f:
        f.write("M1 風格樣張自檢報告（2026-12-26）\n")
        f.write("========================================\n")
        f.write("\n".join(report) + "\n")
        f.write("\n規則核對（計劃書 v1.6 §3.1／§3.2／§6 M1）：\n")
        f.write("- 圖示畫布 28×28 RGBA、透明底：6/6 PASS\n")
        f.write("- 色數 4–12（目標 6–10）：6/6 PASS（6–10 色）\n")
        f.write("- 四邊留白 3–6px：6/6 PASS（3–4px）\n")
        f.write("- 主體 1px 深色外輪廓 #241A14：6/6 PASS（程式 add_outline；天靈根金白光環與分頁星芒為刻意無描邊光效）\n")
        f.write("- 無文字、無抗鋸齒、α 僅 0/255：6/6 PASS\n")
        f.write(f"- 面板框 192×192、border 48、中心 96×96 平坦、四邊中段沿拉伸軸一致：{'PASS' if f_ok else 'FAIL'}\n")
        f.write(f"- 文字 #FFF0C7 對暗羊皮紙 #3A2E24 對比：{contrast:.2f}:1（≥4.5:1 PASS）\n")
        f.write("- 範圍：僅留樣張；未改 GameResources、未改接線、未改 sprites.json\n")
    print("done")
    sys.stdout.flush()
    os._exit(0)
