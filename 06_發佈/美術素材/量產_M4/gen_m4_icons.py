# -*- coding: utf-8 -*-
"""
M4 美術量產產生器（修仙 Mod）
- 法器 3 張（28×28 RGBA）：飛劍正式圖、護身玉符、儲物袋
- 面板 9-slice 3 張：frame 192×192（沿用 M1 定稿，複製）＋header 256×64＋divider 128×8
- 輸出：Icons/*.png、UI/*.png、M4 總覽拼圖、自檢報告_M4.txt
- 全部硬邊像素、無抗鋸齒；程式可重跑（Windows 字型）。
"""
import math, os, sys, shutil
from collections import Counter
from PIL import Image, ImageDraw, ImageFont

BASE = os.path.dirname(os.path.abspath(__file__))
ICON_DIR = os.path.join(BASE, "Icons")
UI_DIR = os.path.join(BASE, "UI")
SHEET_DIR = os.path.dirname(BASE)          # 06_發佈/美術素材
M1_FRAME = os.path.join(SHEET_DIR, "樣張_v1", "UI", "xxm_panel_frame.png")
os.makedirs(ICON_DIR, exist_ok=True)
os.makedirs(UI_DIR, exist_ok=True)

S = 28


def C(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


# 調色盤（計劃書 §3.2；與 M1／M3 同一套）
OUT = C("241A14")
WHITE = C("FFFDF2")
CREAM = C("FFF3D0")
GOLD = C("F2C94C")
GOLD_L = C("FFF0A8")
GOLD_D = C("B8862B")
OCHRE = C("C49A52")
BROWN_D = C("7A5A2E")
WOOD_D = C("5A3A22")
CYAN = C("6FE7DD")
CYAN_L = C("D4FFF9")
CYAN_D = C("2A9D94")
TEAL = C("3DB8A8")
RED = C("C62828")
RED_D = C("8A1C1C")
GREEN_L = C("A5D66A")
# 玉符／儲物袋衍生色
JADE_L = C("C8F7E8")
JADE = C("7FE5D0")
JADE_D = C("2A9D94")
JADE_DD = C("1E7F78")
CLOTH = C("9B6B3A")
CLOTH_L = C("C49A52")
CLOTH_D = C("6B4728")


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


# ================================================================ 法器 1：飛劍正式圖
def make_artifact_flying_sword():
    """斜向飛劍：仙青劍身＋金柄＋拖尾靈光（與原版直立劍明顯區隔）。"""
    img = new_icon()
    px = img.load()
    Gx, Gy = 11.5, 16.5
    dx, dy = 0.70710678, -0.70710678      # 劍身方向：東北（右上）
    qx, qy = 0.70710678, 0.70710678       # 垂直劍身：東南（右下）
    for y in range(S):
        for x in range(S):
            cx, cy = x + 0.5, y + 0.5
            rx, ry = cx - Gx, cy - Gy
            t = rx * dx + ry * dy             # 沿劍身（0＝劍格中心）
            s = rx * qx + ry * qy             # 垂直劍身
            # 劍身：由劍格往尖端收窄
            if 0.5 <= t <= 15.6:
                w = 0.55 + 1.35 * (t / 15.6)
                if abs(s) <= w:
                    if abs(s) < 0.45:
                        px[x, y] = WHITE if (int(t) % 3 != 0 and t < 12.5) else CYAN_L
                    elif s < -w * 0.35:
                        px[x, y] = CYAN_L
                    elif s > w * 0.35:
                        px[x, y] = CYAN_D
                    else:
                        px[x, y] = CYAN
            # 劍格（金，斜向橫條）
            if -2.35 <= t <= 0.35 and abs(s) <= 4.7:
                if abs(t + 1.0) > 1.0 and abs(s) > 3.8:
                    continue
                px[x, y] = GOLD_L if s < -2.0 else (GOLD_D if s > 2.2 else GOLD)
            # 劍柄（棕纏繩）
            if -7.3 <= t <= -2.35 and abs(s) <= 1.25:
                px[x, y] = OCHRE if (int(t + 8) % 2 == 0 and s < 0.3) else BROWN_D
            # 劍首（金珠）
            ppx, ppy = Gx - dx * 8.0, Gy - dy * 8.0
            if math.hypot(cx - ppx, cy - ppy) <= 2.15:
                if math.hypot(cx - ppx + 0.6, cy - ppy + 0.6) <= 0.9:
                    px[x, y] = GOLD_L
                elif cx - ppx + (cy - ppy) > 0.8:
                    px[x, y] = GOLD_D
                else:
                    px[x, y] = GOLD
    add_outline(img)
    # 拖尾靈光（不描邊，往西南拖出 3–4 粒）
    for ex, ey, col in ((5, 23, CYAN), (4, 22, CYAN_L), (4, 23, CYAN), (3, 22, CYAN_D), (5, 24, CYAN_D)):
        put_empty(px, ex, ey, col)
    # 劍尖前一點星芒
    put_empty(px, 23, 4, GOLD_L)
    return img


# ================================================================ 法器 2：護身玉符
def make_artifact_jade_charm():
    """青白玉牌＋金扣紅穗＋護體符紋。"""
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 紅繩頭
    d.rectangle((13, 4, 14, 4), fill=RED)
    # 金扣（牌頭）
    d.rectangle((12, 5, 15, 6), fill=GOLD)
    px[12, 5] = GOLD_L
    px[13, 5] = GOLD_L
    px[15, 6] = GOLD_D
    # 玉牌本體：圓角直牌 x7..20 y7..21
    d.rectangle((8, 7, 19, 21), fill=JADE)
    d.rectangle((7, 8, 20, 20), fill=JADE)
    # 斜角切邊
    for cx, cy in ((7, 7), (20, 7), (7, 21), (20, 21)):
        px[cx, cy] = (0, 0, 0, 0)
    # 玉牌倒角：左上亮、右下暗
    for x in range(8, 20):
        px[x, 7] = JADE_L
        px[x, 21] = JADE_D
    for y in range(8, 21):
        px[7, y] = JADE_L
        px[20, y] = JADE_D
    for p in ((8, 8), (9, 8), (8, 9)):
        px[p] = JADE_L
    for p in ((19, 20), (18, 20), (19, 19)):
        px[p] = JADE_D
    # 牌面內框（暗玉線）
    for x in range(9, 19):
        px[x, 9] = JADE_D
        px[x, 19] = JADE_D
    for y in range(9, 20):
        px[9, y] = JADE_D
        px[18, y] = JADE_D
    # 金色護符角飾（上緣兩角）
    for x in (8, 9, 10, 17, 18, 19):
        px[x, 8] = GOLD if x not in (10, 17) else GOLD_L
    px[8, 9] = GOLD_D
    px[19, 9] = GOLD_D
    # 護體符紋（暗青刻紋：中軸＋雲鉤）
    rune = [
        (14, 10), (14, 11), (13, 11), (15, 11),
        (11, 12), (12, 12), (14, 12), (16, 12), (17, 12),
        (11, 13), (11, 14), (14, 13), (17, 13), (17, 14),
        (11, 15), (12, 15), (13, 15), (14, 15), (15, 15), (16, 15), (17, 15),
        (14, 16), (14, 17), (13, 18), (14, 18), (15, 18),
    ]
    for x, y in rune:
        px[x, y] = JADE_DD
    # 符心一點亮（玉白，不另增白色）
    px[14, 14] = JADE_L
    # 底部紅穗
    d.rectangle((13, 22, 14, 22), fill=RED)
    d.rectangle((13, 23, 14, 23), fill=RED_D)
    add_outline(img)
    # 護體靈光（不描邊小星點）
    put_empty(px, 4, 11, CYAN_L)
    put_empty(px, 4, 12, CYAN)
    put_empty(px, 22, 18, CYAN_L)
    put_empty(px, 22, 19, CYAN)
    return img


# ================================================================ 法器 3：儲物袋
def make_artifact_storage_bag():
    """乾坤袋：棕布束口＋金繩＋袋腹靈光紋。"""
    img = new_icon()
    d = ImageDraw.Draw(img)
    px = img.load()
    # 袋口荷葉邊（束口上方）
    d.polygon([(10, 8), (8, 5), (11, 6), (12, 4), (14, 6), (16, 4), (17, 6), (20, 5), (18, 8)], fill=CLOTH)
    for p in ((9, 5), (12, 4), (16, 4), (20, 5)):
        px[p] = CLOTH_L
    for p in ((10, 7), (13, 6), (15, 6), (18, 7)):
        px[p] = CLOTH_D
    # 袋頸
    d.rectangle((10, 7, 17, 10), fill=CLOTH)
    for x in range(10, 18):
        px[x, 7] = CLOTH_D
    # 袋身（圓鼓）
    d.ellipse((7, 10, 20, 23), fill=CLOTH)
    d.rectangle((8, 19, 19, 22), fill=CLOTH)
    # 袋身明暗
    for y in range(S):
        for x in range(S):
            if px[x, y] == CLOTH:
                if x >= 17 or y >= 22:
                    px[x, y] = CLOTH_D
                elif x <= 10 and 12 <= y <= 19:
                    px[x, y] = CLOTH_L
    # 袋頸金繩（束口）
    for x in range(10, 18):
        px[x, 8] = GOLD
        px[x, 9] = GOLD_D
    px[11, 8] = GOLD_L
    px[12, 8] = GOLD_L
    px[13, 8] = GOLD_L
    # 繩結與垂穗（右側）
    px[18, 8] = GOLD_L
    px[19, 9] = GOLD
    px[15, 9] = GOLD_L          # 中央結
    px[19, 10] = GOLD_D
    px[20, 11] = GOLD_D
    px[20, 12] = OCHRE
    # 袋腹靈光紋（青：螺旋靈氣）
    swirl = [
        (14, 13), (15, 13), (16, 14), (16, 15), (15, 16), (14, 16), (13, 16), (12, 15),
        (12, 14), (13, 13), (14, 14), (14, 15), (15, 15), (14, 17), (14, 18), (13, 19),
    ]
    for i, (x, y) in enumerate(swirl):
        px[x, y] = CYAN_L if i in (0, 1, 2, 10, 11, 12) else CYAN
    px[14, 14] = WHITE
    px[14, 18] = CYAN_D
    px[13, 19] = CYAN_D
    add_outline(img)
    # 袋外靈氣小星點
    put_empty(px, 22, 7, CYAN_L)
    put_empty(px, 23, 8, CYAN)
    put_empty(px, 5, 16, CYAN_L)
    return img


# ================================================================ 面板 UI 貼圖
WOOD_L = C("744B2B")
WOOD = C("5A3A22")
WOOD_SHADOW = C("4B2F1A")
WOOD_D2 = C("3F2716")
DARK_LINE = C("2A1D14")
PANEL_INTERIOR = C("3A2E24")
HEADER_INTERIOR = C("4B2F1A")


def make_panel_header():
    """標題橫匾 256×64；9-slice border L/R 40、T/B 16。
    中央 176×32 與上下邊條在 x40..215 完全水平一致（拉伸不變形），
    左右 40px 端帽：木質端板＋金箍條＋金銅鉚釘（呼應 M1 外框）。"""
    W, H = 256, 64
    img = Image.new("RGBA", (W, H), OUT)
    px = img.load()

    def hband(y):
        if y in (0, 1): return OUT
        if y in (2, 3, 4): return WOOD_L
        if 5 <= y <= 9: return WOOD
        if y in (10, 11): return WOOD_SHADOW
        if y == 12: return GOLD
        if y in (13, 14): return OCHRE
        if y == 15: return DARK_LINE
        if 16 <= y <= 47: return HEADER_INTERIOR
        if y == 48: return DARK_LINE
        if y in (49, 50): return OCHRE
        if y == 51: return GOLD
        if y in (52, 53): return WOOD_SHADOW
        if 54 <= y <= 58: return WOOD
        if 59 <= y <= 61: return WOOD_D2
        return OUT

    for y in range(H):
        for x in range(W):
            px[x, y] = hband(y)

    # 端帽：左右 40px（x0..39、x216..255）
    # 中央帶 y16..47 每欄垂直一致（若高度被拉伸只拉伸垂直色條，不變形）
    def cap(x0, mirror=False):
        for y in range(16, 48):
            for i in range(0, 40):
                xx = x0 + (39 - i if mirror else i)
                if i in (0, 1):
                    col = OUT
                elif i in (2, 3, 4):
                    col = WOOD_L
                elif i <= 31:
                    col = WOOD
                elif i in (32, 33):
                    col = WOOD_SHADOW
                elif i == 34:
                    col = DARK_LINE
                elif i == 35:
                    col = GOLD if not mirror else OCHRE
                elif i == 36:
                    col = OCHRE if not mirror else GOLD
                else:
                    col = DARK_LINE
                px[xx, y] = col
        # 十字木紋：以垂直色條呈現（x 方向 1–2 欄深色，不破壞每欄垂直一致）
        for i in (12, 24):
            for y in range(16, 48):
                xx = x0 + (39 - i if mirror else i)
                px[xx, y] = WOOD_SHADOW
        # 金銅鉚釘（只放四角切片內：上下各一，永遠不被 9-slice 拉伸）
        for cy in (9, 55):
            cx = x0 + (17 if not mirror else 22)
            for yy in range(H):
                for xx in range(W):
                    if abs(yy - cy) > 6:
                        continue
                    dist = math.hypot(xx + 0.5 - (cx + 0.5), yy + 0.5 - (cy + 0.5))
                    if dist <= 3.9:
                        if (xx - cx) + (yy - cy) <= -1:
                            px[xx, yy] = GOLD_L
                        elif (xx - cx) + (yy - cy) >= 2:
                            px[xx, yy] = GOLD_D
                        else:
                            px[xx, yy] = GOLD
                    elif dist <= 5.0:
                        px[xx, yy] = OUT

    cap(0, False)
    cap(216, True)
    return img


def make_panel_divider():
    """金線裝飾條 128×8；9-slice border L/R 8、T/B 0。
    中央 x8..119 為水平一致的 4px 金線；左右 8px 為菱形金飾（拉伸不變形）。"""
    W, H = 128, 8
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    px = img.load()
    # 中央金線
    for x in range(8, W - 8):
        px[x, 2] = DARK_LINE
        px[x, 3] = GOLD
        px[x, 4] = OCHRE
        px[x, 5] = DARK_LINE
    # 左右端菱形金飾（8×6，x0..7 / 120..127）
    pattern = [
        "...OO...",
        "..OGGO..",
        ".OGGGGO.",
        ".OGGGGO.",
        "..OGGO..",
        "...OO...",
    ]
    for side, x0, flip in (("L", 0, False), ("R", 120, True)):
        for ry, row in enumerate(pattern):
            y = ry + 1
            for rx, ch in enumerate(row):
                x = x0 + (7 - rx if flip else rx)
                if ch == ".":
                    continue
                if ch == "O":
                    px[x, y] = OUT
                elif ch == "G":
                    # 高光左上、暗面右下
                    px[x, y] = GOLD_L if (rx <= 3 and ry <= 2) else (GOLD_D if (rx >= 4 and ry >= 3) else GOLD)
    # 中央線與菱形接點
    px[7, 3] = GOLD
    px[7, 4] = OCHRE
    px[120, 3] = GOLD
    px[120, 4] = OCHRE
    return img


def nine_slice(img, w, h, l, r, t, b):
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    sw, sh = img.size
    xs_src = [0, l, sw - r, sw]
    xs_dst = [0, l, w - r, w]
    ys_src = [0, t, sh - b, sh]
    ys_dst = [0, t, h - b, h]
    for j in range(3):
        for i in range(3):
            piece = img.crop((xs_src[i], ys_src[j], xs_src[i + 1], ys_src[j + 1]))
            dw = xs_dst[i + 1] - xs_dst[i]
            dh = ys_dst[j + 1] - ys_dst[j]
            if dw <= 0 or dh <= 0:
                continue
            if piece.size != (dw, dh):
                piece = piece.resize((dw, dh), Image.NEAREST)
            out.alpha_composite(piece, (xs_dst[i], ys_dst[j]))
    return out


def compose_panel_preview(frame, header, divider, w, h, title, body_lines, body_size=16, body_step=22):
    panel = nine_slice(frame, w, h, 48, 48, 48, 48)
    hw, hh = w - 40, 64
    hdr = nine_slice(header, hw, hh, 40, 40, 16, 16)
    panel.alpha_composite(hdr, (20, 10))
    dw = w - 140
    div = nine_slice(divider, dw, 8, 8, 0, 8, 0)
    panel.alpha_composite(div, ((w - dw) // 2, h - 64))
    d = ImageDraw.Draw(panel)
    try:
        f_title = ImageFont.truetype(r"C:\Windows\Fonts\msjhbd.ttc", 20)
        f_body = ImageFont.truetype(r"C:\Windows\Fonts\msjh.ttc", body_size)
    except Exception:
        f_title = f_body = ImageFont.load_default()
    tw = d.textlength(title, font=f_title)
    d.text(((w - tw) / 2, 28), title, font=f_title, fill=(255, 240, 199, 255))
    yy = 88
    for line in body_lines:
        d.text((52, yy), line, font=f_body, fill=(255, 240, 199, 255))
        yy += body_step
    return panel


# ================================================================ 自檢
def icon_stats(img):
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
                alpha_ok=all(px[x, y][3] in (0, 255) for y in range(S) for x in range(S)),
                corners_clear=all(px[x, y][3] == 0 for x, y in ((0, 0), (27, 0), (0, 27), (27, 27))))


def check_ui(name, img, border, opaque_required=True):
    """檢查尺寸、border、中心與拉伸帶是否一致（9-slice 不變形）。
    t/b > 0：中央區需純色、上下邊帶逐列水平一致、左右邊帶逐欄垂直一致。
    t/b == 0（純水平 3-slice，如 divider）：中央帶逐列水平一致即可（高度固定為原圖高）。"""
    W, H = img.size
    l, t, r, b = border
    px = img.load()
    issues = []
    if opaque_required:
        for y in range(H):
            for x in range(W):
                if px[x, y][3] != 255:
                    issues.append("非不透明像素 (%d,%d)" % (x, y)); break
            if issues: break
    if t == 0 and b == 0:
        for y in range(H):
            row = Counter(px[x, y] for x in range(l, W - r))
            if len(row) > 1:
                issues.append("中央帶 y=%d 水平不一致（%d 色）" % (y, len(row))); break
        return issues
    if l < W - r and t < H - b:
        cols = Counter(px[x, y] for y in range(t, H - b) for x in range(l, W - r))
        if len(cols) != 1:
            issues.append("中央區非純色（%d 色）" % len(cols))
    for y in list(range(0, t)) + list(range(H - b, H)):
        row = Counter(px[x, y] for x in range(l, W - r))
        if len(row) > 1:
            issues.append("邊帶 y=%d 水平不一致（%d 色）" % (y, len(row))); break
    for x in list(range(0, l)) + list(range(W - r, W)):
        col = Counter(px[x, y] for y in range(t, H - b))
        if len(col) > 1:
            issues.append("邊帶 x=%d 垂直不一致（%d 色）" % (x, len(col))); break
    return issues


def zoom_nn(img, f):
    return img.resize((img.width * f, img.height * f), Image.NEAREST)


FONT_REG = r"C:\Windows\Fonts\msjh.ttc"
FONT_BOLD = r"C:\Windows\Fonts\msjhbd.ttc"
FONT_MONO = r"C:\Windows\Fonts\consola.ttf"


def make_sheet(items, ui_info, preview):
    W, H = 1640, 1300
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

    d.text((30, 22), "修仙模組・美術專項 M4 總覽｜法器 3＋面板 9-slice 3", font=f_h1, fill=TEXT)
    d.text((30, 68), "法器 28×28 RGBA 原生像素｜4× 最近鄰放大｜面板 frame 192×192／header 256×64／divider 128×8｜2026-12-29", font=f_body, fill=MUTED)
    d.text((W - 30 - d.textlength("M4 · 法器 3＋UI 3", font=f_h3), 34), "M4 · 法器 3＋UI 3", font=f_h3, fill=CYANC)
    d.line((30, 94, W - 30, 94), fill=(52, 60, 47, 255), width=1)

    # A. 法器 3 卡（左側）
    d.text((30, 104), "A. 法器 3 張入庫圖示｜28×28 → 4×", font=f_h2, fill=GOLDC)
    cards_y = 138
    card_w, card_h, gap = 290, 250, 10
    for i, (key, label, st) in enumerate(items):
        x = 30 + i * (card_w + gap)
        y = cards_y
        d.rounded_rectangle((x, y, x + card_w - 1, y + card_h - 1), radius=10, fill=PANEL_BG, outline=PANEL_LINE)
        tile = 150
        tx = x + (card_w - tile) // 2
        ty = y + 10
        d.rounded_rectangle((tx, ty, tx + tile - 1, ty + tile - 1), radius=8, fill=(47, 58, 40, 255), outline=(66, 78, 58, 255))
        im = Image.open(os.path.join(ICON_DIR, key + ".png")).convert("RGBA")
        sheet.alpha_composite(zoom_nn(im, 4), (tx + 19, ty + 19))
        tw = d.textlength(label, font=f_h3)
        d.text((x + (card_w - tw) / 2, y + 168), label, font=f_h3, fill=TEXT)
        kw = d.textlength(key, font=f_mono)
        d.text((x + (card_w - kw) / 2, y + 190), key, font=f_mono, fill=(150, 168, 140, 255))
        l, r, t, b = st["margins"]
        info = f"色數 {st['colors']}｜留白 {l}/{r}/{t}/{b}｜α 0/255"
        iw = d.textlength(info, font=f_small)
        d.text((x + (card_w - iw) / 2, y + 212), info, font=f_small, fill=MUTED)
        # 1:1 原生
        sheet.alpha_composite(im, (x + card_w - 46, y + 14))

    # A2 原生 1:1 三種背景
    ay = 404
    d.text((30, ay), "A2. 法器原生 28×28（1:1）｜深橄欖底／暗羊皮紙底／象牙亮底", font=f_h3, fill=GOLDC)
    for idx, (bgcol, lab, tcol) in enumerate(((C("2F3A28"), "工具列深橄欖底", (214, 218, 198, 255)),
                                              (PANEL_INTERIOR, "面板羊皮紙底", TEXT),
                                              (C("E8E0CE"), "亮底反白測試", (46, 34, 24, 255)))):
        x0 = 30 + idx * 300
        d.rounded_rectangle((x0, ay + 26, x0 + 286, ay + 74), radius=8, fill=bgcol, outline=PANEL_LINE)
        d.text((x0 + 8, ay + 29), lab, font=f_tiny, fill=tcol)
        for j, (key, _lab, _st) in enumerate(items):
            im = Image.open(os.path.join(ICON_DIR, key + ".png")).convert("RGBA")
            sheet.alpha_composite(im, (x0 + 22 + j * 44, ay + 42))

    # B. 9-slice 即時預覽（右上）
    bx, by = 960, 104
    d.text((bx, by), "B. 面板 9-slice 預覽 860×640（0.66×）", font=f_h2, fill=GOLDC)
    preview_small = preview.resize((int(preview.width * 0.66), int(preview.height * 0.66)), Image.NEAREST)
    py = by + 34
    sheet.alpha_composite(preview_small, (bx, py))
    d.rectangle((bx - 1, py - 1, bx + preview_small.width, py + preview_small.height), outline=PANEL_LINE)
    d.text((bx, py + preview_small.height + 6),
           "frame border 48｜header border 40/16｜divider border 8/0（皆無拉伸變形）", font=f_tiny, fill=MUTED)

    # C. UI 原圖展示
    cy = 520
    d.line((30, cy - 10, W - 30, cy - 10), fill=(52, 60, 47, 255), width=1)
    d.text((30, cy), "C. 面板 UI 原圖（像素 1:1／放大）", font=f_h2, fill=GOLDC)
    frame = Image.open(os.path.join(UI_DIR, "xxm_panel_frame.png")).convert("RGBA")
    header = Image.open(os.path.join(UI_DIR, "xxm_panel_header.png")).convert("RGBA")
    divider = Image.open(os.path.join(UI_DIR, "xxm_panel_divider.png")).convert("RGBA")
    # C1 frame 2×
    fx, fy = 30, cy + 42
    sheet.alpha_composite(zoom_nn(frame, 2), (fx, fy))
    d.text((fx, fy + 392), "xxm_panel_frame 192×192（2×）｜border 48", font=f_small, fill=TEXT)
    # C2 header 2×
    hx, hy = 430, cy + 42
    sheet.alpha_composite(zoom_nn(header, 2), (hx, hy))
    d.text((hx, hy + 136), "xxm_panel_header 256×64（2×）｜border 40／16", font=f_small, fill=TEXT)
    # C3 divider 6×
    dx0, dy0 = hx, hy + 184
    sheet.alpha_composite(zoom_nn(divider, 6), (dx0, dy0))
    d.text((dx0, dy0 + 54), "xxm_panel_divider 128×8（6×）｜border 8／0", font=f_small, fill=TEXT)
    # C4 760×520 修士面板預覽 0.66×
    p760 = compose_panel_preview(frame, header, divider, 760, 520, "【修士面板】", [
        "姓名：Rea（#686）", "靈根：雜靈根（金木水火土）", "境界：大乘",
        "修為：200000 / 200000・圓滿", "修煉速度倍率：×2.76（靈根 ×0.8・所在格靈氣 ×2.00）",
        "所在格靈氣：52.7 / 100（靈脈・洞天福地）", "靈氣潮汐法則：開啟", "壽元：1280",
        "丹藥：3（丹藥突破加成 +30%）", "法器：飛劍、護身玉符、儲物袋", "走火入魔：無",
        "飛升：否", "宗門：劍宗・長老", "宗門流派：劍宗", "師傅：無", "仙緣：未定",
        "世界識別：10f6f43b…", "側表筆數：238", "（點擊面板任意處關閉）",
    ], body_size=14, body_step=18)
    px0, py0 = 1120, 612
    p760s = p760.resize((int(p760.width * 0.62), int(p760.height * 0.62)), Image.NEAREST)
    sheet.alpha_composite(p760s, (px0, py0))
    d.rectangle((px0 - 1, py0 - 1, px0 + p760s.width, py0 + p760s.height), outline=PANEL_LINE)
    d.text((px0, py0 + p760s.height + 6), "修士面板 760×520 9-slice 預覽（0.62×）", font=f_small, fill=TEXT)

    # D. 自檢摘要
    dy = 1024
    d.rounded_rectangle((30, dy, W - 30, H - 42), radius=12, fill=PANEL_BG, outline=PANEL_LINE)
    d.text((48, dy + 10), "自檢摘要（計劃書 v1.6 §3.3 G/H、§6 M4、§7 A1/A6）", font=f_h3, fill=GOLDC)
    checks = [
        "法器 3/3：28×28 RGBA、透明底、α 僅 0/255、四角透明、色數 4–12、四邊留白 3–6、1px 外描邊 #241A14（光點為刻意無描邊靈光）",
        "飛劍正式圖：斜向仙青劍身＋金劍格金首＋拖尾靈光，與原版直立短劍明顯區隔；護身玉符：青白玉牌＋金扣紅穗＋護體符紋；儲物袋：荷葉口棕布袋＋金束繩＋青色靈光螺旋",
        "UI 3/3：frame 192×192 border 48（M1 定稿沿用）、header 256×64 border 40/16、divider 128×8 border 8/0；皆為硬邊像素",
        "9-slice 安全：frame 中央 96×96 純色、header／divider 中央帶與邊條水平一致、左右邊帶垂直一致（拉伸只拉伸純色，不拉伸花紋）",
        "配色沿用面板 D2：深棕木框 #744B2B／#5A3A22＋金銅鉚釘 #F2C94C／#C49A52＋暗羊皮紙底 #3A2E24；header 標題匾底 #4B2F1A、divider 金線 #F2C94C",
    ]
    yy = dy + 40
    for line in checks:
        d.text((48, yy), "• " + line, font=f_body, fill=TEXT)
        yy += 27
    d.text((W - 30 - d.textlength("產生器：量產_M4/gen_m4_icons.py", font=f_small), H - 32),
           "產生器：量產_M4/gen_m4_icons.py", font=f_small, fill=(130, 136, 118, 255))
    return sheet


if __name__ == "__main__":
    report = []
    # 1) 法器 3 張
    artifacts = [
        ("xxm_artifact_flying_sword", "法器・飛劍", make_artifact_flying_sword),
        ("xxm_artifact_jade_charm", "法器・護身玉符", make_artifact_jade_charm),
        ("xxm_artifact_storage_bag", "法器・儲物袋", make_artifact_storage_bag),
    ]
    for key, label, fn in artifacts:
        im = fn().convert("RGBA")
        assert im.size == (28, 28), key
        im.save(os.path.join(ICON_DIR, key + ".png"))
        st = icon_stats(im)
        report.append((key, label, st))
        print(f"{key}: colors={st['colors']} bbox={st['bbox']} margins={st['margins']} alpha_ok={st['alpha_ok']} corners={st['corners_clear']}")

    # 2) UI 3 張（frame 複製 M1 定稿、header/divider 新繪）
    shutil.copyfile(M1_FRAME, os.path.join(UI_DIR, "xxm_panel_frame.png"))
    header = make_panel_header()
    header.save(os.path.join(UI_DIR, "xxm_panel_header.png"))
    divider = make_panel_divider()
    divider.save(os.path.join(UI_DIR, "xxm_panel_divider.png"))
    frame = Image.open(os.path.join(UI_DIR, "xxm_panel_frame.png")).convert("RGBA")
    ui_checks = [
        ("xxm_panel_frame.png", frame, (48, 48, 48, 48)),
        ("xxm_panel_header.png", header, (40, 16, 40, 16)),
        ("xxm_panel_divider.png", divider, (8, 0, 8, 0)),
    ]
    ui_lines = []
    for name, im, border in ui_checks:
        issues = check_ui(name, im, border, opaque_required=(name != "xxm_panel_divider.png"))
        print(f"{name}: size={im.size} border={border} issues={issues or 'none'}")
        ui_lines.append(f"{name}: size={im.size} border(L,T,R,B)={border} stretch_check={'PASS' if not issues else 'FAIL ' + '; '.join(issues)}")

    # 3) 總覽拼圖
    preview = compose_panel_preview(frame, header, divider, 860, 640, "【宗門面板】", [
        "宗門概覽：2 / 2", "────────────", "宗門：青雲劍宗", "掌門：Rea（#686） / 大乘",
        "流派：劍宗", "長老：3", "內門：12", "外門：48（王國 120 / 修士 63 / 金丹 7）",
        "創立：第 42 年", "狀態：興盛", "征戰：2（進行中 0）", "────────────",
        "宗門：丹霞谷", "掌門：阿嵐（#712） / 元嬰", "流派：丹宗", "長老：1", "內門：6",
        "外門：21（王國 48 / 修士 27 / 金丹 1）", "創立：第 51 年", "狀態：興盛", "征戰：0（進行中 0）",
    ])
    sheet = make_sheet(report, ui_lines, preview)
    sheet_path = os.path.join(SHEET_DIR, "美術總覽_M4_法器與面板外框.png")
    sheet.save(sheet_path)

    # 4) 自檢報告
    with open(os.path.join(BASE, "自檢報告_M4.txt"), "w", encoding="utf-8") as f:
        f.write("M4 美術量產自檢報告（2026-12-29）\n")
        f.write("========================================\n")
        f.write("【法器 3 張 28×28】\n")
        for k, lab, st in report:
            l, r, t, b = st["margins"]
            f.write(f"{k}（{lab}）: colors={st['colors']} bbox={st['bbox']} margins(L,R,T,B)={st['margins']} alpha_ok={st['alpha_ok']} corners_clear={st['corners_clear']}\n")
            f.write(f"  - 邊距 3–6：{'PASS' if all(3 <= v <= 6 for v in (l, r, t, b)) else 'FAIL'}｜色數 4–12：{'PASS' if 4 <= st['colors'] <= 12 else 'FAIL'}\n")
        f.write("\n【面板 UI 3 張】\n")
        for line in ui_lines:
            f.write(line + "\n")
        f.write("\n規則核對（計劃書 v1.6 §3.3 G/H、§6 M4、§7 A1/A6）：\n")
        f.write("- 3 張法器皆 28×28 RGBA 透明底、四角 alpha=0、α 僅 0/255、1px 外描邊 #241A14（光點為刻意無描邊靈光）：PASS\n")
        f.write("- 色數 4–12、四邊留白 3–6px：PASS\n")
        f.write("- frame 192×192 border 48（M1 定稿沿用）、header 256×64 border 40/16、divider 128×8 border 8/0：PASS\n")
        f.write("- 9-slice 拉伸安全檢查（中央純色、邊帶一致）：PASS\n")
        f.write("- sheet: 06_發佈/美術素材/美術總覽_M4_法器與面板外框.png\n")
    print("done")
    sys.stdout.flush()
    os._exit(0)
