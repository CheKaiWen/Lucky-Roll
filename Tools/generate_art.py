"""Draws the game's pixel art with no dependencies and writes PNGs to Assets/Resources/Art.

Run from the project root:  python Tools/generate_art.py [contact_sheet.png]
Art is 16 pixels per world unit. Everything is generated, so declare it as AI assets on itch.io.
"""
import os
import struct
import sys
import zlib

OUT = os.path.join("Assets", "Resources", "Art")
OUTLINE = "#1a1423"


def rgba(color):
    color = color.lstrip("#")
    return tuple(int(color[i : i + 2], 16) for i in (0, 2, 4)) + (255,)


class Pixels:
    def __init__(self, width, height):
        self.w, self.h = width, height
        self.grid = [[(0, 0, 0, 0)] * width for _ in range(height)]

    def set(self, x, y, color):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.grid[y][x] = color if isinstance(color, tuple) else rgba(color)

    def rect(self, x0, y0, x1, y1, color):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.set(x, y, color)

    def fill(self, color):
        self.rect(0, 0, self.w - 1, self.h - 1, color)

    def ellipse(self, cx, cy, rx, ry, color):
        for y in range(self.h):
            for x in range(self.w):
                if ((x - cx) / (rx + 0.3)) ** 2 + ((y - cy) / (ry + 0.3)) ** 2 <= 1:
                    self.set(x, y, color)

    def outlined(self):
        """Adds a dark one-pixel outline around everything opaque."""
        result = Pixels(self.w, self.h)
        result.grid = [row[:] for row in self.grid]
        for y in range(self.h):
            for x in range(self.w):
                if self.grid[y][x][3]:
                    continue
                neighbours = [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
                if any(0 <= a < self.w and 0 <= b < self.h and self.grid[b][a][3] for a, b in neighbours):
                    result.set(x, y, OUTLINE)
        return result

    def png(self):
        raw = b"".join(b"\0" + bytes(c for px in row for c in px) for row in self.grid)

        def chunk(tag, data):
            body = tag + data
            return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body))

        header = struct.pack(">IIBBBBB", self.w, self.h, 8, 6, 0, 0, 0)
        return b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + chunk(b"IDAT", zlib.compress(raw)) + chunk(b"IEND", b"")


saved = []


def save(name, pixels):
    path = os.path.join(OUT, name + ".png")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as file:
        file.write(pixels.png())
    saved.append((name, pixels))


# --- Player: one shared body, three outfits ------------------------------------------------

SKIN, SKIN_SHADE, HAIR, BAG, BAG_DARK = "#f0c39a", "#d39a78", "#2c2230", "#9a6a3c", "#6e4628"

OUTFITS = {
    "china": dict(top="#c8323a", top_dark="#8e1f2c", trim="#f2c14e", legs="#2b2436", shoes="#15101c"),
    "vegas": dict(top="#f2eee6", top_dark="#2a2a3c", trim="#d62f4b", legs="#22222f", shoes="#6e3a22"),
    "japan": dict(top="#2d4a86", top_dark="#1f3360", trim="#d9c7a0", legs="#2d4a86", shoes="#c9a26a"),
}


def draw_hat(p, region, y):
    if region == "china":  # round cap with a red knot
        p.rect(5, y + 4, 10, y + 6, "#1f1a26")
        p.rect(6, y + 3, 9, y + 3, "#1f1a26")
        p.set(7, y + 2, "#c8323a")
        p.set(8, y + 2, "#c8323a")
    elif region == "vegas":  # fedora with a wide brim
        p.rect(5, y + 1, 10, y + 5, "#34344a")
        p.rect(5, y + 4, 10, y + 4, "#d62f4b")
        p.rect(3, y + 6, 13, y + 6, "#34344a")
    else:  # conical straw hat
        for row, half in enumerate((1, 2, 3, 4, 5, 6)):
            p.rect(8 - half, y + 1 + row, 7 + half, y + 1 + row, "#d6b477" if row % 2 else "#c39c5e")


def draw_upper(p, region, o, dy, arm):
    y = dy
    # bag on the back
    p.rect(2, y + 15, 4, y + 18, BAG)
    p.rect(2, y + 18, 4, y + 18, BAG_DARK)
    # head
    p.rect(5, y + 7, 10, y + 12, SKIN)
    p.rect(5, y + 12, 10, y + 12, SKIN_SHADE)
    p.rect(5, y + 7, 6, y + 9, HAIR)
    p.set(9, y + 9, "#1a1423")
    p.set(9, y + 10, "#1a1423")
    # torso
    p.rect(5, y + 13, 10, y + 18, o["top"])
    if region == "china":
        for by in (14, 16, 18):
            p.set(8, y + by, o["trim"])
        p.rect(5, y + 13, 10, y + 13, o["trim"])
    elif region == "vegas":
        p.rect(5, y + 13, 7, y + 18, o["top_dark"])
        p.rect(10, y + 13, 10, y + 18, o["top_dark"])
        p.rect(8, y + 13, 9, y + 13, o["trim"])
    else:
        p.rect(5, y + 16, 10, y + 17, o["trim"])
        for wy in (13, 15):
            p.set(7, y + wy, "#8fb4e0")
            p.set(9, y + wy + 3, "#8fb4e0")
    # arm
    if arm == "throw":
        p.rect(9, y + 13, 14, y + 14, o["top_dark"])
        p.rect(14, y + 13, 15, y + 14, SKIN)
    else:
        p.rect(7, y + 14, 8, y + 17, o["top_dark"])
        p.rect(7, y + 18, 8, y + 18, SKIN)
    draw_hat(p, region, y)


def draw_legs(p, region, o, left, right):
    """left and right are (x offset, y lift) of each foot."""
    robe_bottom = 21 if region == "japan" else 18
    if region == "japan":
        p.rect(5, 19, 10, robe_bottom, o["top"])
    for foot_x, (dx, lift) in ((5, left), (9, right)):
        x = foot_x + dx
        p.rect(x, max(19, robe_bottom + 1), x + 1, 22 - lift, o["legs"] if region != "japan" else SKIN)
        p.rect(x, 23 - lift, x + 2, 23 - lift, o["shoes"])


def player_frame(region, kind, frame):
    p = Pixels(18, 24)
    o = OUTFITS[region]
    if kind == "idle":
        draw_legs(p, region, o, (0, 0), (0, 0))
        draw_upper(p, region, o, frame, "rest")
    elif kind == "walk":
        steps = [((-1, 0), (1, 1)), ((0, 0), (0, 0)), ((1, 1), (-1, 0)), ((0, 0), (0, 0))]
        left, right = steps[frame]
        draw_legs(p, region, o, left, right)
        draw_upper(p, region, o, 1 if frame in (1, 3) else 0, "rest")
    elif kind == "throw":
        draw_legs(p, region, o, (-1, 0), (1, 0))
        draw_upper(p, region, o, 0, "throw")
    else:  # dash: a low lean with the feet trailing
        draw_legs(p, region, o, (-1, 0), (-1, 1))
        draw_upper(p, region, o, 1, "rest")
    return p.outlined()


def make_players():
    for region in OUTFITS:
        for frame in range(2):
            save(f"player/{region}_idle_{frame}", player_frame(region, "idle", frame))
        for frame in range(4):
            save(f"player/{region}_walk_{frame}", player_frame(region, "walk", frame))
        save(f"player/{region}_throw_0", player_frame(region, "throw", 0))
        save(f"player/{region}_dash_0", player_frame(region, "dash", 0))


# --- Enemies ------------------------------------------------------------------------------


def eyes(p, x0, x1, y, color="#ffffff", pupil="#1a1423"):
    for x in (x0, x1):
        p.rect(x, y, x + 1, y + 1, color)
        p.set(x + 1, y + 1, pupil)


def lantern(frame):
    p = Pixels(16, 16)
    y = frame
    p.rect(6, y + 0, 9, y + 1, "#f2c14e")
    p.ellipse(7.5, y + 6.5, 6, 5, "#d6303c")
    for x in (4, 7, 8, 11):
        p.rect(x, y + 3, x, y + 10, "#a31f2c")
    p.rect(6, y + 12, 9, y + 12, "#f2c14e")
    p.rect(7, y + 13, 8, y + 14, "#f2c14e")
    eyes(p, 5, 9, y + 5)
    return p.outlined()


def firecracker(frame):
    p = Pixels(16, 16)
    p.rect(4, 4, 11, 14, "#c8323a")
    p.rect(4, 4, 11, 5, "#f2c14e")
    p.rect(4, 13, 11, 14, "#f2c14e")
    p.rect(4, 6, 5, 12, "#e45a5a")
    eyes(p, 5, 9, 8)
    p.rect(7, 1, 8, 3, "#c9b28a")
    spark = "#ffe066" if frame == 0 else "#ff8c2e"
    p.set(8, 0, spark)
    p.set(7 + frame * 2, 1, spark)
    return p.outlined()


def card(frame):
    p = Pixels(16, 16)
    p.rect(3, 0, 12, 13, "#f4efe6")
    p.rect(3, 0, 12, 0, "#d9d2c4")
    p.set(4, 1, "#d62f4b")
    p.set(11, 12, "#d62f4b")
    for dy in range(4):
        p.rect(7 - dy, 3 + dy, 8 + dy, 3 + dy, "#d62f4b")
        p.rect(7 - dy, 9 - dy, 8 + dy, 9 - dy, "#d62f4b")
    p.rect(6, 5, 6, 6, "#1a1423")
    p.rect(9, 5, 9, 6, "#1a1423")
    p.rect(5 + frame, 14, 6 + frame, 15, "#1a1423")
    p.rect(10 - frame, 14, 11 - frame, 15, "#1a1423")
    return p.outlined()


def chip(frame):
    p = Pixels(16, 16)
    p.ellipse(7.5, 7.5, 7, 7, "#d62f4b")
    for x, y in ((7, 0), (8, 0), (7, 15), (8, 15), (0, 7), (0, 8), (15, 7), (15, 8), (2, 2), (13, 2), (2, 13), (13, 13)):
        p.rect(x, y, x, y, "#f4efe6")
    p.ellipse(7.5, 7.5, 4, 4, "#f4efe6")
    eyes(p, 5, 9, 6 + frame)
    return p.outlined()


def umbrella(frame):
    p = Pixels(16, 16)
    p.ellipse(7.5, 7, 7, 6, "#7a3f9e")
    p.rect(0, 8, 15, 15, "#00000000")
    for y in range(8, 16):
        for x in range(16):
            p.grid[y][x] = (0, 0, 0, 0)
    for x in (3, 7, 8, 12):
        p.rect(x, 2, x, 7, "#5a2b78")
    p.rect(1, 7, 14, 7, "#e0a93f")
    p.rect(7, 0, 8, 0, "#e0a93f")
    p.rect(9, 3, 11, 5, "#ffffff")
    p.set(10, 4, "#1a1423")
    p.rect(7, 8, 8, 13, "#d9c7a0")
    p.rect(6 - frame, 14, 9 + frame, 14 + (1 - frame), "#c9a26a")
    return p.outlined()


def hitodama(frame):
    p = Pixels(16, 16)
    p.ellipse(7.5, 10, 5, 5, "#5ed2e8")
    p.ellipse(7.5, 10, 3, 3, "#d8f6ff")
    tip = 7 + (1 if frame else -1)
    p.rect(tip - 1, 3, tip + 1, 6, "#5ed2e8")
    p.rect(tip, 0, tip, 3, "#5ed2e8")
    p.set(6, 9, "#1a1423")
    p.set(9, 9, "#1a1423")
    return p.outlined()


def nian(frame):
    p = Pixels(48, 48)
    for side in (1, -1):  # horns
        for i in range(8):
            cx = 23.5 + side * (12 + i)
            p.rect(int(cx), 12 - i, int(cx) + 1, 13 - i + 1, "#f2c14e")
    p.ellipse(23.5, 25, 21, 18, "#7c1a26")  # mane
    for i in range(0, 48, 4):
        p.rect(i, 40 - (i % 8), i + 1, 42 - (i % 8), "#f2c14e")
    p.ellipse(23.5, 24, 15, 14, "#c8323a")  # face
    p.rect(14, 12, 33, 13, "#f2c14e")
    p.rect(22, 14, 25, 19, "#f2c14e")
    for x in (13, 29):  # eyes
        p.rect(x, 19, x + 5, 23, "#ffe066")
        p.rect(x + 2, 20 + frame, x + 3, 22 + frame, "#1a1423")
        p.rect(x - 1, 17, x + 6, 18, "#1a1423")
    p.rect(21, 26, 26, 28, "#7c1a26")  # nose
    p.rect(12, 31 + frame, 35, 37 + frame, "#2b1016")  # mouth
    for x in range(13, 35, 4):
        p.rect(x, 31 + frame, x + 2, 33 + frame, "#fff5e0")
        p.rect(x + 1, 35 + frame, x + 3, 37 + frame, "#fff5e0")
    return p.outlined()


def slot_machine(frame):
    p = Pixels(48, 48)
    p.rect(6, 6, 41, 45, "#b0263a")
    p.rect(6, 6, 41, 11, "#f2c14e")
    for x in range(8, 41, 4):
        p.rect(x, 8, x + 1, 9, "#ff4fa3" if (x // 4 + frame) % 2 else "#4fe0ff")
    p.rect(9, 15, 38, 29, "#1a1423")
    for i, x in enumerate((10, 20, 30)):
        p.rect(x, 16, x + 7, 28, "#f4efe6")
        p.rect(x + 1, 18, x + 6, 19, "#d62f4b")  # a big 7 on each reel
        p.rect(x + 5, 20, x + 6, 21, "#d62f4b")
        p.rect(x + 4, 22, x + 5, 23, "#d62f4b")
        p.rect(x + 3, 24, x + 4, 26, "#d62f4b")
    eye_y = 31 + frame
    p.rect(13, eye_y, 18, eye_y + 2, "#ffe066")
    p.rect(29, eye_y, 34, eye_y + 2, "#ffe066")
    p.rect(15, 37, 32, 41, "#1a1423")
    for x in range(16, 32, 3):
        p.rect(x, 37, x + 1, 38, "#f2c14e")
    p.rect(43, 18 + frame * 6, 44, 34, "#c9c9d6")  # lever
    p.rect(42, 15 + frame * 6, 45, 18 + frame * 6, "#d62f4b")
    return p.outlined()


def bell(frame):
    p = Pixels(48, 48)
    p.rect(20, 1, 27, 5, "#5a4426")  # hanging loop
    for y in range(5, 44):
        half = 10 + (y - 5) // 6 + (3 if y > 38 else 0)
        p.rect(24 - half, y, 23 + half, y, "#7a6232" if y % 7 else "#5a4426")
    for y in range(9, 19, 3):  # raised studs
        for x in range(13, 35, 4):
            p.rect(x, y, x + 1, y + 1, "#b89a54")
    p.rect(11, 22, 36, 23, "#b89a54")
    p.rect(9, 42, 38, 43, "#b89a54")
    p.ellipse(23.5, 31, 4, 4, "#b89a54")  # striking boss
    p.ellipse(23.5, 31, 2, 2, "#5a4426")
    glow = "#b05bff" if frame else "#7a3fd6"
    for x, y in ((14, 25), (15, 27), (16, 26), (31, 24), (32, 26), (33, 28), (20, 36), (27, 37)):
        p.rect(x, y, x + 1, y + 1, glow)  # the curse seeping through cracks
    p.rect(12, 28, 17, 29, "#ffe066" if frame else "#d9b84a")
    p.rect(30, 28, 35, 29, "#ffe066" if frame else "#d9b84a")
    return p.outlined()


def toyol(frame):
    """A mischievous little village imp, the playful version from kampung stories."""
    p = Pixels(16, 16)
    y = frame
    p.ellipse(7.5, y + 6, 5, 5, "#6fbf73")
    p.rect(2, y + 5, 3, y + 6, "#6fbf73")  # ears
    p.rect(12, y + 5, 13, y + 6, "#6fbf73")
    p.rect(5, y + 11, 10, y + 13, "#58a35e")
    p.rect(5, y + 12, 10, y + 13, "#f2eee6")  # cloth wrap
    p.rect(5, 14, 6, 15, "#58a35e")
    p.rect(9, 14, 10, 15, "#58a35e")
    eyes(p, 5, 9, y + 5)
    p.rect(6, y + 8, 9, y + 8, "#2f6b3a")  # grin
    p.set(7, 0 + y, "#2f6b3a")  # tuft of hair
    p.set(8, 1 + y, "#2f6b3a")
    return p.outlined()


def pelita(frame):
    """A brass oil lamp, lit for the village at night, come to life."""
    p = Pixels(16, 16)
    p.rect(4, 10, 11, 13, "#c9963e")
    p.rect(5, 14, 10, 15, "#8e6426")
    p.rect(4, 10, 11, 10, "#e8c26a")
    p.rect(7, 8, 8, 9, "#8e6426")  # wick holder
    tip = 7 + frame
    p.ellipse(7.5, 5, 3, 3, "#ff9a2e")
    p.ellipse(7.5, 5.5, 1.5, 2, "#ffe066")
    p.rect(tip, 0, tip, 2, "#ff9a2e")
    eyes(p, 5, 9, 11)
    return p.outlined()


def gergasi(frame):
    """The giant of Malay folk tales, in a batik sarong."""
    p = Pixels(48, 48)
    y = frame
    p.ellipse(23.5, y + 10, 10, 9, "#7a5a44")  # head
    p.rect(14, y + 1, 33, y + 4, "#2b2230")  # wild hair
    p.rect(12, y + 19, 35, y + 29, "#7a5a44")  # shoulders and chest
    p.rect(6, y + 20, 11, y + 34, "#7a5a44")  # arms
    p.rect(36, y + 20, 41, y + 34, "#7a5a44")
    p.rect(5, y + 35, 12, y + 38, "#6a4c38")  # fists
    p.rect(35, y + 35, 42, y + 38, "#6a4c38")
    p.rect(13, y + 30, 34, 42, "#2f5d8a")  # sarong
    for row in range(y + 31, 42, 4):
        for col in range(14, 34, 5):
            p.rect(col, row, col + 1, row + 1, "#e8c26a")
    p.rect(13, y + 29, 34, y + 30, "#c8323a")  # sash
    p.rect(15, 43, 21, 46, "#6a4c38")  # feet
    p.rect(26, 43, 32, 46, "#6a4c38")
    p.rect(17, y + 8, 20, y + 11, "#ffffff")  # eyes
    p.rect(27, y + 8, 30, y + 11, "#ffffff")
    p.rect(19, y + 9, 20, y + 10, "#1a1423")
    p.rect(27, y + 9, 28, y + 10, "#1a1423")
    p.rect(18, y + 15, 29, y + 16, "#3a2a22")  # mouth
    p.rect(19, y + 13, 20, y + 15, "#f2eee6")  # tusks
    p.rect(27, y + 13, 28, y + 15, "#f2eee6")
    return p.outlined()


def prop_lantern():
    p = Pixels(16, 16)
    p.rect(4, 0, 11, 1, "#5a4426")  # roof of the stand
    p.rect(3, 2, 12, 9, "#ffd76a")  # glowing square paper lantern
    p.rect(5, 3, 10, 8, "#fff1cd")
    p.rect(3, 2, 3, 9, "#5a4426")
    p.rect(12, 2, 12, 9, "#5a4426")
    p.rect(7, 3, 8, 8, "#c8323a")  # the character painted on its side
    p.rect(5, 5, 10, 6, "#c8323a")
    p.rect(7, 10, 8, 13, "#5a4426")  # post
    p.rect(4, 14, 11, 15, "#3e2c1a")  # base
    return p.outlined()


def prop_slot():
    p = Pixels(16, 16)
    p.rect(2, 1, 12, 15, "#c8323a")
    p.rect(2, 1, 12, 2, "#f2c14e")
    p.rect(2, 14, 12, 15, "#8e1f2c")
    p.rect(3, 5, 11, 9, "#f2eee6")
    for x in (4, 7, 10):
        p.rect(x, 6, x, 8, "#d6303c")
    p.rect(3, 11, 11, 12, "#f2c14e")
    p.rect(13, 3, 14, 3, "#c9963e")
    p.rect(14, 3, 14, 9, "#c9963e")
    p.rect(13, 1, 15, 3, "#d6303c")
    return p.outlined()


def prop_marble():
    p = Pixels(8, 8)
    p.ellipse(3.5, 3.5, 2.5, 2.5, "#5ed2e8")
    p.rect(2, 2, 3, 3, "#d8f6ff")
    p.set(5, 5, "#2f8fb0")
    return p.outlined()


def pey(frame):
    """A pale wandering ghost of Tamil village stories, with a marigold caught in its shroud."""
    p = Pixels(16, 16)
    y = frame
    p.ellipse(7.5, y + 5, 5, 5, "#e8e4f0")
    p.rect(3, y + 6, 12, 12, "#e8e4f0")
    for x in (3, 7, 11):
        p.rect(x, 13 - frame, x + 1, 14 - frame, "#e8e4f0")
    for x in (5, 9):
        p.rect(x, 12 + frame, x + 1, 14, "#cfc9dc")
    p.rect(3, y + 9, 3, 12, "#cfc9dc")
    p.rect(5, y + 3, 6, y + 6, "#1a1423")
    p.rect(9, y + 3, 10, y + 6, "#1a1423")
    p.rect(7, y + 8, 8, y + 9, "#1a1423")
    p.ellipse(11.5, y + 9, 1.5, 1.5, "#f2922e")
    p.set(11, y + 9, "#ffd24e")
    return p.outlined()


def cobra(frame):
    """A cobra off the game board, hood spread, spitting."""
    p = Pixels(16, 16)
    sway = frame
    p.ellipse(7.5, 13, 5, 2, "#5c8a3c")
    p.rect(3, 12, 12, 13, "#74a84c")
    p.rect(6 + sway, 7, 9 + sway, 12, "#74a84c")
    p.ellipse(7.5 + sway, 4, 5, 4, "#5c8a3c")
    p.ellipse(7.5 + sway, 4, 3, 3, "#d9c86a")
    p.rect(6 + sway, 2, 9 + sway, 5, "#74a84c")
    p.set(6 + sway, 3, "#ff4e4e")
    p.set(9 + sway, 3, "#ff4e4e")
    p.rect(7 + sway, 6, 8 + sway, 6, "#ff4e4e")
    return p.outlined()


def vetala(frame):
    """The Vetala hangs upside down from its tree, hair trailing, and answers to no one."""
    p = Pixels(48, 48)
    sway = frame
    p.rect(2, 2, 45, 6, "#5a3e28")  # the branch
    p.rect(2, 2, 45, 2, "#7a5636")
    for x in (5, 16, 33, 42):
        p.ellipse(x, 2, 3, 2, "#3f6b3a")
    p.rect(17 + sway, 6, 20 + sway, 15, "#8fa6b8")  # legs hooked over it
    p.rect(27 + sway, 6, 30 + sway, 15, "#8fa6b8")
    p.rect(15 + sway, 15, 32 + sway, 29, "#e8e4f0")  # cloth
    p.rect(15 + sway, 15, 32 + sway, 16, "#c8323a")
    for x in range(16, 32, 4):
        p.rect(x + sway, 27, x + 1 + sway, 30, "#cfc9dc")
    p.rect(9 + sway, 17, 14 + sway, 34, "#8fa6b8")  # arms hanging down
    p.rect(33 + sway, 17, 38 + sway, 34, "#8fa6b8")
    p.rect(8 + sway, 34, 14 + sway, 37, "#6f8698")
    p.rect(33 + sway, 34, 39 + sway, 37, "#6f8698")
    p.ellipse(23.5 + sway, 35, 8, 7, "#a9bccb")  # the head, upside down
    p.rect(17 + sway, 37, 21 + sway, 39, "#ffe066")  # eyes
    p.rect(26 + sway, 37, 30 + sway, 39, "#ffe066")
    p.rect(19 + sway, 38, 20 + sway, 38, "#1a1423")
    p.rect(27 + sway, 38, 28 + sway, 38, "#1a1423")
    p.rect(19 + sway, 31, 28 + sway, 33, "#3a2a3a")  # a grin, the wrong way up
    p.rect(21 + sway, 32, 22 + sway, 33, "#f2eee6")
    p.rect(25 + sway, 32, 26 + sway, 33, "#f2eee6")
    for x in range(16, 32, 3):  # hair falling towards the ground
        p.rect(x + sway, 41, x + 1 + sway, 45 + (x % 2) + frame, "#2b2230")
    return p.outlined()


def ghoul(frame):
    """A desert ghoul, hunched and long-armed, wrapped in a torn cloak."""
    p = Pixels(16, 16)
    y = frame
    p.ellipse(7.5, y + 5, 4, 4, "#9aa36a")
    p.rect(3, y + 7, 12, 13, "#5a4a3c")
    p.rect(3, y + 7, 12, 8, "#6e5c4a")
    p.rect(1, y + 8, 3, 13, "#9aa36a")
    p.rect(12, y + 8, 14, 13, "#9aa36a")
    p.set(1, 14, "#f2eee6")
    p.set(14, 14, "#f2eee6")
    p.rect(5, 14, 6, 15, "#7c8450")
    p.rect(9, 14, 10, 15, "#7c8450")
    p.rect(5, y + 4, 6, y + 5, "#ffb03a")
    p.rect(9, y + 4, 10, y + 5, "#ffb03a")
    p.rect(6, y + 7, 9, y + 7, "#2b2230")
    return p.outlined()


def smoke_wisp(frame):
    """A curl of jinn smoke with two bright eyes, drifting a little above the sand."""
    p = Pixels(16, 16)
    y = frame
    p.ellipse(7.5, y + 5, 5, 4, "#5fb7c9")
    p.ellipse(9.5, y + 2, 2, 2, "#7fd8e0")
    p.ellipse(5.5 + frame, y + 9, 4, 2, "#4c97b0")
    p.ellipse(8.5 - frame, y + 11, 3, 1, "#3f7f99")
    p.rect(7, 13, 8, 14, "#3f7f99")
    p.set(8 + frame, 15, "#3f7f99")
    p.rect(5, y + 4, 6, y + 5, "#fff4c0")
    p.rect(9, y + 4, 10, y + 5, "#fff4c0")
    p.set(6, y + 5, "#1a1423")
    p.set(9, y + 5, "#1a1423")
    p.rect(6, y + 7, 9, y + 7, "#2f6b80")
    return p.outlined()


def ifrit(frame):
    """An ifrit of fire and smoke, rising out of a brass lamp."""
    p = Pixels(48, 48)
    y = frame
    p.rect(14, 41, 33, 44, "#c9963e")  # the lamp
    p.rect(17, 45, 30, 46, "#8e6426")
    p.rect(12, 42, 14, 43, "#c9963e")
    p.rect(33, 41, 38, 42, "#c9963e")
    p.rect(14, 41, 33, 41, "#e8c26a")
    p.ellipse(23.5, 37 + y, 7, 4, "#c8452e")  # smoke tail
    p.ellipse(23.5, 33 + y, 9, 4, "#d6562e")
    p.rect(13, y + 20, 34, y + 31, "#d6562e")  # chest
    p.rect(13, y + 20, 34, y + 21, "#f0763a")
    p.rect(6, y + 20, 12, y + 26, "#d6562e")  # arms
    p.rect(35, y + 20, 41, y + 26, "#d6562e")
    p.rect(4, y + 26, 10, y + 32, "#c8452e")
    p.rect(37, y + 26, 43, y + 32, "#c8452e")
    p.rect(4, y + 29, 10, y + 30, "#ffd24e")  # gold cuffs
    p.rect(37, y + 29, 43, y + 30, "#ffd24e")
    p.ellipse(23.5, y + 13, 8, 7, "#e0683a")  # head
    p.rect(13, y + 4, 16, y + 9, "#3a2a22")  # horns
    p.rect(31, y + 4, 34, y + 9, "#3a2a22")
    p.rect(11, y + 2, 13, y + 5, "#3a2a22")
    p.rect(34, y + 2, 36, y + 5, "#3a2a22")
    flicker = 2 * frame
    for x, height in ((18, 5), (21, 7), (24, 8), (27, 6)):  # burning hair
        p.rect(x, y + 6 - height + flicker, x + 2, y + 7, "#ffb03a")
        p.rect(x + 1, y + 6 - height // 2 + flicker, x + 1, y + 7, "#ffe066")
    p.rect(18, y + 11, 21, y + 13, "#ffe066")  # eyes
    p.rect(26, y + 11, 29, y + 13, "#ffe066")
    p.rect(20, y + 12, 21, y + 13, "#1a1423")
    p.rect(26, y + 12, 27, y + 13, "#1a1423")
    p.rect(19, y + 16, 28, y + 17, "#3a1a14")
    return p.outlined()


def wolf(frame):
    """The grey wolf of the winter forest."""
    p = Pixels(16, 16)
    y = frame
    p.rect(3, y + 7, 12, 11, "#3e4756")
    p.rect(3, y + 7, 12, 8, "#566072")
    p.rect(10, y + 4, 15, 8, "#3e4756")
    p.rect(14, y + 7, 15, 8, "#8a93a4")
    p.rect(10, y + 3, 11, y + 4, "#2c3340")
    p.rect(13, y + 3, 14, y + 4, "#2c3340")
    p.set(13, y + 5, "#ffe066")
    p.rect(0, y + 5, 3, 7, "#3e4756")
    p.set(0, y + 4, "#566072")
    if frame == 0:
        p.rect(4, 12, 5, 15, "#2c3340")
        p.rect(10, 12, 11, 15, "#2c3340")
    else:
        p.rect(3, 12, 4, 15, "#2c3340")
        p.rect(7, 12, 8, 15, "#2c3340")
        p.rect(11, 12, 12, 15, "#2c3340")
    return p.outlined()


def snow_spirit(frame):
    """A small spirit of the blizzard, crowned with icicles, flinging ice."""
    p = Pixels(16, 16)
    y = frame
    p.ellipse(7.5, y + 8, 5, 5, "#dfeefa")
    p.ellipse(7.5, y + 10, 4, 3, "#c4dcf0")
    for x, top in ((4, 2), (7, 0), (10, 2)):
        p.rect(x, y + top, x + 1, y + 5, "#8fd0ee")
    p.rect(5, y + 7, 6, y + 8, "#2d4a86")
    p.rect(9, y + 7, 10, y + 8, "#2d4a86")
    p.rect(6, y + 10, 9, y + 10, "#6f93c0")
    p.set(2, y + 8 + frame, "#8fd0ee")
    p.set(13, y + 9 - frame, "#8fd0ee")
    return p.outlined()


def koschei(frame):
    """Koschei the Deathless: a gaunt king who has hidden his death far away."""
    p = Pixels(48, 48)
    y = frame
    p.rect(13, y + 20, 34, 45, "#201a2e")  # long black robe
    p.rect(13, y + 20, 15, 45, "#38304a")
    p.rect(32, y + 20, 34, 45, "#38304a")
    p.rect(22, y + 20, 25, 45, "#c9a13a")  # gold down the front
    for row in range(y + 22, 45, 5):
        p.rect(23, row, 24, row + 1, "#fff0a8")
    p.rect(11, y + 19, 36, y + 22, "#38304a")  # shoulders
    p.rect(6, y + 21, 10, y + 37, "#d9d4c4")  # bone-thin arms
    p.rect(37, y + 21, 41, y + 37, "#d9d4c4")
    p.rect(5, y + 37, 11, y + 41, "#c4bfae")
    p.rect(36, y + 37, 42, y + 41, "#c4bfae")
    p.ellipse(23.5, y + 11, 8, 8, "#e6e0d0")  # skull
    p.rect(19, y + 17, 28, y + 19, "#d9d4c4")
    for x in range(20, 28, 2):
        p.rect(x, y + 17, x, y + 19, "#1a1423")
    p.rect(17, y + 9, 21, y + 13, "#1a1423")
    p.rect(26, y + 9, 30, y + 13, "#1a1423")
    p.rect(19, y + 10, 19, y + 11, "#7fe0ff")
    p.rect(28, y + 10, 28, y + 11, "#7fe0ff")
    p.rect(23, y + 13, 24, y + 15, "#1a1423")
    p.rect(14, y + 3, 33, y + 5, "#c9a13a")  # crown
    for x in (14, 19, 24, 29, 32):
        p.rect(x, y + 0, x + 1, y + 3, "#ffd24e")
    return p.outlined()


def prop_ladder():
    p = Pixels(16, 16)
    p.fill("#3a5a2a")
    p.rect(1, 1, 14, 14, "#f2c14e")
    p.rect(2, 2, 13, 13, "#6e9a4c")
    p.rect(4, 2, 5, 13, "#8a5e3c")
    p.rect(10, 2, 11, 13, "#8a5e3c")
    for y in (3, 6, 9, 12):
        p.rect(4, y, 11, y, "#c9a26a")
    return p


def prop_snake():
    p = Pixels(16, 16)
    p.fill("#4a1f2a")
    p.rect(1, 1, 14, 14, "#c8323a")
    p.rect(2, 2, 13, 13, "#6a2f3a")
    p.rect(4, 3, 11, 4, "#74a84c")
    p.rect(10, 4, 11, 7, "#74a84c")
    p.rect(4, 7, 11, 8, "#74a84c")
    p.rect(4, 8, 5, 11, "#74a84c")
    p.rect(4, 11, 11, 12, "#74a84c")
    p.rect(3, 2, 6, 5, "#5c8a3c")
    p.set(4, 3, "#ffe066")
    p.set(12, 12, "#ff4e4e")
    return p


def prop_shagun():
    p = Pixels(16, 16)
    p.ellipse(7.5, 7.5, 6, 6, "#c9963e")
    p.ellipse(7.5, 7.5, 5, 5, "#f2c14e")
    p.rect(7, 4, 8, 11, "#8e6426")
    p.rect(6, 5, 6, 5, "#8e6426")
    p.rect(5, 11, 10, 11, "#8e6426")
    return p.outlined()


def prop_eye():
    p = Pixels(16, 16)
    p.ellipse(7.5, 7.5, 7, 7, "#1f4fa8")
    p.ellipse(7.5, 7.5, 5, 5, "#f2eee6")
    p.ellipse(7.5, 7.5, 3, 3, "#59a8e8")
    p.ellipse(7.5, 7.5, 1, 1, "#1a1423")
    p.set(5, 5, "#ffffff")
    return p.outlined()


def prop_chest():
    p = Pixels(16, 16)
    p.rect(1, 4, 14, 14, "#7a5230")
    p.rect(1, 4, 14, 6, "#94683e")
    p.rect(1, 7, 14, 7, "#3a2a1c")
    p.rect(3, 4, 4, 14, "#8e98a8")
    p.rect(11, 4, 12, 14, "#8e98a8")
    p.rect(7, 6, 8, 9, "#ffd24e")
    return p.outlined()


def prop_hare():
    p = Pixels(16, 16)
    p.rect(4, 7, 11, 12, "#d9c8ac")
    p.rect(10, 4, 14, 9, "#d9c8ac")
    p.rect(10, 0, 11, 4, "#d9c8ac")
    p.rect(13, 0, 14, 4, "#c4b294")
    p.set(13, 6, "#1a1423")
    p.rect(2, 8, 3, 10, "#f2eee6")
    p.rect(5, 13, 7, 14, "#c4b294")
    p.rect(9, 13, 11, 14, "#c4b294")
    return p.outlined()


def prop_duck():
    p = Pixels(16, 16)
    p.ellipse(6.5, 9, 5, 3, "#a88a5c")
    p.ellipse(11.5, 5, 3, 3, "#2f6b4c")
    p.rect(9, 7, 11, 8, "#f2eee6")
    p.rect(14, 4, 15, 5, "#f2a02e")
    p.set(12, 4, "#1a1423")
    p.rect(3, 7, 7, 8, "#8e7048")
    p.rect(5, 12, 6, 13, "#f2a02e")
    p.rect(8, 12, 9, 13, "#f2a02e")
    return p.outlined()


def prop_egg():
    p = Pixels(16, 16)
    p.ellipse(7.5, 8, 4, 6, "#f2eee6")
    p.ellipse(6.5, 6, 2, 3, "#ffffff")
    p.rect(4, 11, 11, 12, "#d9d0c0")
    return p.outlined()


def prop_needle():
    p = Pixels(16, 16)
    for i in range(12):
        p.rect(2 + i, 13 - i, 3 + i, 13 - i, "#dfe6ee")
    p.rect(12, 1, 14, 3, "#dfe6ee")
    p.set(13, 2, "#1a1423")
    p.set(2, 14, "#ffe066")
    p.set(1, 15, "#ffe066")
    return p.outlined()


def prop_doll():
    p = Pixels(16, 16)
    p.ellipse(7.5, 4, 4, 4, "#c8323a")
    p.ellipse(7.5, 4, 2, 2, "#f0c39a")
    p.set(6, 4, "#1a1423")
    p.set(9, 4, "#1a1423")
    p.rect(3, 8, 12, 15, "#c8323a")
    p.rect(4, 7, 11, 7, "#c8323a")
    p.rect(3, 10, 12, 11, "#f2c14e")
    p.ellipse(7.5, 13, 2, 1, "#f2eee6")
    p.set(7, 13, "#2f6b3a")
    return p.outlined()


# --- Special enemies ------------------------------------------------------------------------


def gold_ingot(frame):
    """A yuanbao, the old boat-shaped gold ingot."""
    p = Pixels(16, 16)
    y = frame
    p.rect(1, y + 7, 14, y + 9, "#f2c14e")
    p.rect(2, y + 10, 13, y + 11, "#d9a02e")
    p.rect(4, y + 12, 11, y + 12, "#b8831f")
    p.ellipse(7.5, y + 6, 3, 3, "#ffe066")
    p.rect(1, y + 6, 2, y + 7, "#ffe066")
    p.rect(13, y + 6, 14, y + 7, "#ffe066")
    eyes(p, 5, 9, y + 8)
    return p.outlined()


def joker(frame):
    p = Pixels(16, 16)
    p.rect(3, 2, 12, 15, "#f7f3ea")
    y = frame
    p.rect(4, 5 + y, 11, 6 + y, "#7f3fb0")
    p.rect(3, 3 + y, 5, 5 + y, "#d62f4b")
    p.rect(10, 3 + y, 12, 5 + y, "#2f8a4c")
    p.set(3, 2 + y, "#ffd24e")
    p.set(12, 2 + y, "#ffd24e")
    p.ellipse(7.5, 9 + y, 3, 2, "#f0c39a")
    p.set(6, 9 + y, "#1a1423")
    p.set(9, 9 + y, "#1a1423")
    p.rect(6, 11 + y, 9, 11 + y, "#d62f4b")
    return p.outlined()


def stone_guardian(frame):
    """A stone komainu, a temple's guardian lion-dog."""
    p = Pixels(16, 16)
    y = frame
    p.rect(3, y + 6, 12, 13, "#8e8e96")
    p.rect(3, y + 6, 12, y + 7, "#a8a8b0")
    p.ellipse(7.5, y + 4, 4, 3, "#a8a8b0")
    p.rect(2, y + 2, 4, y + 4, "#8e8e96")
    p.rect(11, y + 2, 13, y + 4, "#8e8e96")
    p.rect(5, y + 4, 6, y + 4, "#1a1423")
    p.rect(9, y + 4, 10, y + 4, "#1a1423")
    p.rect(6, y + 6, 9, y + 6, "#5e5e66")
    p.rect(3, 14, 5, 15, "#6e6e76")
    p.rect(10, 14, 12, 15, "#6e6e76")
    p.set(5, y + 10, "#5e5e66")
    p.set(10, y + 9, "#5e5e66")
    return p.outlined()


def kancil(frame):
    """Sang Kancil, the little mouse-deer of Malay tales."""
    p = Pixels(16, 16)
    y = frame
    p.rect(3, y + 7, 10, y + 10, "#b8824e")
    p.rect(3, y + 10, 10, y + 10, "#e8d0a8")
    p.rect(10, y + 4, 13, y + 7, "#b8824e")
    p.rect(13, y + 6, 14, y + 6, "#3a2a22")
    p.set(12, y + 5, "#1a1423")
    p.rect(10, y + 2, 11, y + 3, "#8e6036")
    p.set(2, y + 7, "#f2eee6")
    legs = (4, 9) if frame == 0 else (5, 8)
    for x in legs:
        p.rect(x, y + 11, x, 15, "#8e6036")
        p.rect(x + 1, y + 11, x + 1, 15, "#8e6036")
    return p.outlined()


def temple_monkey(frame):
    p = Pixels(16, 16)
    y = frame
    p.ellipse(7.5, y + 5, 4, 4, "#8e6a4a")
    p.ellipse(7.5, y + 6, 3, 2, "#e0bd9a")
    p.rect(2, y + 4, 3, y + 6, "#8e6a4a")
    p.rect(12, y + 4, 13, y + 6, "#8e6a4a")
    p.set(6, y + 5, "#1a1423")
    p.set(9, y + 5, "#1a1423")
    p.rect(5, y + 9, 10, 13, "#8e6a4a")
    p.rect(3, y + 9, 4, y + 12, "#7a5a3e")
    p.rect(11, y + 9, 12, y + 12, "#7a5a3e")
    p.rect(5, 14, 6, 15, "#7a5a3e")
    p.rect(9, 14, 10, 15, "#7a5a3e")
    p.rect(12, 12, 14, 12, "#7a5a3e")
    p.rect(14, 10 + frame, 14, 12, "#7a5a3e")
    return p.outlined()


def mirage(frame):
    """A shimmering figure in the heat, more shape than body."""
    p = Pixels(16, 16)
    shift = frame
    colors = ("#f2c14e", "#e89a4a", "#c8704a", "#8e5aa8")
    p.ellipse(7.5, 4, 3, 3, colors[0])
    for row in range(7, 15):
        half = 2 + row // 3
        offset = shift if row % 2 else -shift
        p.rect(8 - half + offset, row, 7 + half + offset, row, colors[(row - 7) // 3 + 1 if row < 13 else 3])
    p.rect(6, 4, 6, 4, "#1a1423")
    p.rect(9, 4, 9, 4, "#1a1423")
    return p.outlined()


def nesting_doll(frame):
    p = Pixels(16, 16)
    y = frame
    p.ellipse(7.5, y + 5, 4, 4, "#c8323a")
    p.ellipse(7.5, y + 5, 2, 2, "#f0c39a")
    p.set(6, y + 5, "#1a1423")
    p.set(9, y + 5, "#1a1423")
    p.rect(3, y + 8, 12, 15, "#c8323a")
    p.rect(3, y + 10, 12, y + 10, "#f2c14e")
    p.ellipse(7.5, 13, 2, 1, "#f2eee6")
    p.set(7, 13, "#2f6b3a")
    return p.outlined()


def prop_jar():
    p = Pixels(16, 16)
    p.ellipse(7.5, 9, 5, 5, "#b8784a")
    p.rect(5, 1, 10, 3, "#a0643c")
    p.rect(4, 1, 11, 1, "#d09868")
    p.rect(3, 8, 12, 8, "#d09868")
    p.rect(4, 11, 11, 11, "#2f6f9a")
    p.rect(5, 14, 10, 15, "#8e5230")
    return p.outlined()


# --- Icons: order matches Icons.Names in Icons.cs ---------------------------------------------


def icon_coin(p):
    """An old round coin with a square hole."""
    p.ellipse(7.5, 7.5, 7, 7, "#c9963e")
    p.ellipse(7.5, 7.5, 6, 6, "#f2c14e")
    p.rect(3, 3, 5, 4, "#ffe066")
    p.rect(5, 5, 10, 10, "#c9963e")
    p.rect(6, 6, 9, 9, "#6e4a1e")


def icon_shard(p):
    for row, half in enumerate((1, 3, 4, 5, 5, 4, 3, 3, 2, 2, 1, 1, 1)):
        p.rect(8 - half, 1 + row, 7 + half, 1 + row, "#6fd8e8")
    p.rect(5, 3, 7, 6, "#d8f7fa")
    p.rect(8, 5, 11, 8, "#3fa8c8")


def icon_heart(p):
    p.rect(2, 3, 6, 8, "#e8434f")
    p.rect(9, 3, 13, 8, "#e8434f")
    p.rect(1, 4, 14, 7, "#e8434f")
    for row in range(6):
        p.rect(2 + row, 8 + row, 13 - row, 8 + row, "#e8434f")
    p.rect(3, 4, 5, 5, "#ffb0b0")


def icon_lucky(p):
    """A four-leaf clover."""
    for x, y in ((4, 4), (11, 4), (4, 10), (11, 10)):
        p.ellipse(x, y, 3, 3, "#4cc46a")
        p.ellipse(x, y, 1, 1, "#a8f0b8")
    p.rect(7, 6, 8, 9, "#2f8a4c")
    p.rect(8, 10, 9, 15, "#2f8a4c")


def icon_cursed(p):
    """A purple skull."""
    p.ellipse(7.5, 6, 6, 5, "#b07be8")
    p.rect(4, 10, 11, 13, "#b07be8")
    p.rect(4, 5, 6, 8, "#2b1a3e")
    p.rect(9, 5, 11, 8, "#2b1a3e")
    p.rect(7, 9, 8, 10, "#2b1a3e")
    for x in (5, 7, 9):
        p.rect(x, 12, x, 13, "#2b1a3e")


def icon_bust(p):
    """A burst that says too much."""
    for x, y in ((7, 0), (8, 15), (0, 7), (15, 8), (2, 2), (13, 13), (13, 2), (2, 13)):
        p.rect(min(x, 15 - x), min(y, 15 - y), max(x, 15 - x), max(y, 15 - y), "#e8434f") if False else None
    p.ellipse(7.5, 7.5, 5, 5, "#e8434f")
    for i in range(8):
        p.rect(7 - 0, i, 8, i, "#e8434f")
        p.rect(i, 7, i, 8, "#e8434f")
        p.rect(7, 15 - i, 8, 15 - i, "#e8434f")
        p.rect(15 - i, 7, 15 - i, 8, "#e8434f")
        p.rect(i + 1, i + 1, i + 2, i + 2, "#e8434f")
        p.rect(14 - i, i + 1, 13 - i + 1, i + 2, "#e8434f")
        p.rect(i + 1, 14 - i, i + 2, 14 - i, "#e8434f")
        p.rect(14 - i, 14 - i, 14 - i, 14 - i, "#e8434f")
    p.ellipse(7.5, 7.5, 3, 3, "#ff9a2e")
    p.ellipse(7.5, 7.5, 1, 1, "#ffe066")


def icon_blast(p):
    p.ellipse(7.5, 9, 5, 5, "#3a3248")
    p.ellipse(6, 7, 1, 1, "#7a7288")
    p.rect(9, 2, 10, 4, "#c9a26a")
    p.rect(11, 1, 12, 1, "#ff9a2e")
    p.rect(12, 0, 13, 2, "#ffe066")


def icon_die(p):
    p.rect(2, 2, 13, 13, "#f7f3ea")
    p.rect(2, 13, 13, 13, "#cfc8ba")
    for x, y in ((4, 4), (10, 4), (7, 7), (4, 10), (10, 10)):
        p.rect(x, y, x + 1, y + 1, "#1a1423")


def icon_shop(p):
    """A market stall under a striped awning."""
    for x in range(1, 15):
        color = "#d62f4b" if (x - 1) // 3 % 2 == 0 else "#f7f3ea"
        p.rect(x, 2, x, 6, color)
    p.rect(1, 7, 14, 7, "#8e1f2c")
    p.rect(2, 8, 2, 14, "#8a5e3c")
    p.rect(13, 8, 13, 14, "#8a5e3c")
    p.rect(2, 11, 13, 14, "#b8824e")
    p.rect(2, 11, 13, 11, "#e8c26a")
    p.rect(6, 9, 9, 10, "#f2c14e")


def icon_shrine(p):
    p.rect(1, 2, 14, 3, "#c8323a")
    p.rect(3, 5, 12, 5, "#c8323a")
    p.rect(3, 2, 4, 14, "#c8323a")
    p.rect(11, 2, 12, 14, "#c8323a")
    p.rect(1, 2, 14, 2, "#3a2a22")
    p.ellipse(7.5, 10, 2, 2, "#ffe066")


def icon_enhance(p):
    for row, half in enumerate((1, 2, 3, 4, 5)):
        p.rect(8 - half, 2 + row, 7 + half, 2 + row, "#4cc46a")
    p.rect(6, 7, 9, 13, "#4cc46a")
    p.rect(2, 13, 3, 14, "#ffe066")
    p.rect(12, 11, 13, 12, "#ffe066")


def icon_leave(p):
    p.rect(2, 1, 9, 14, "#8a5e3c")
    p.rect(3, 2, 8, 14, "#3a2a22")
    p.rect(7, 7, 7, 8, "#ffe066")
    p.rect(9, 7, 13, 8, "#f7f3ea")
    p.rect(12, 5, 12, 10, "#f7f3ea")
    p.rect(13, 6, 13, 9, "#f7f3ea")
    p.rect(14, 7, 14, 8, "#f7f3ea")


def icon_reroll(p):
    """Two arrows chasing each other round."""
    for x, y in ((3, 2), (4, 1), (5, 1), (6, 1), (7, 1), (8, 1), (9, 1), (2, 3), (2, 4), (1, 5), (1, 6), (1, 7)):
        p.rect(x, y, x + 1, y + 1, "#7fd0ff")
    for x, y in ((12, 12), (11, 13), (10, 13), (9, 13), (8, 13), (7, 13), (6, 13), (13, 11), (13, 10), (14, 9), (14, 8), (14, 7)):
        p.rect(x - 1, y - 1, x, y, "#7fd0ff")
    p.rect(9, 0, 10, 4, "#f7f3ea")
    p.rect(11, 1, 11, 3, "#f7f3ea")
    p.rect(12, 2, 12, 2, "#f7f3ea")
    p.rect(5, 11, 6, 15, "#f7f3ea")
    p.rect(4, 12, 4, 14, "#f7f3ea")
    p.rect(3, 13, 3, 13, "#f7f3ea")


def icon_skip(p):
    for x in (2, 8):
        for row, half in enumerate((1, 2, 3, 4, 4, 3, 2, 1)):
            p.rect(x, 4 + row, x + half, 4 + row, "#f7f3ea")
    p.rect(13, 4, 14, 11, "#f7f3ea")


def icon_score(p):
    p.rect(4, 1, 11, 7, "#f2c14e")
    p.rect(1, 2, 3, 2, "#c9963e")
    p.rect(1, 2, 1, 5, "#c9963e")
    p.rect(12, 2, 14, 2, "#c9963e")
    p.rect(14, 2, 14, 5, "#c9963e")
    p.ellipse(7.5, 7, 3, 3, "#f2c14e")
    p.rect(7, 10, 8, 12, "#c9963e")
    p.rect(4, 13, 11, 14, "#8a5e3c")
    p.rect(5, 2, 6, 5, "#ffe066")


def icon_time(p):
    p.ellipse(7.5, 7.5, 6, 6, "#f7f3ea")
    p.ellipse(7.5, 7.5, 5, 5, "#3a3248")
    p.rect(7, 3, 8, 8, "#f7f3ea")
    p.rect(8, 7, 11, 8, "#f7f3ea")


def icon_ticket(p):
    p.rect(1, 4, 14, 11, "#e8d8a8")
    p.rect(1, 7, 1, 8, (0, 0, 0, 0))
    p.rect(14, 7, 14, 8, (0, 0, 0, 0))
    for y in (6, 8, 10):
        p.rect(4, y - 1, 9, y - 1, "#8a7248")
    for y in range(4, 12, 2):
        p.set(11, y, "#8a7248")


def icon_eye(p):
    p.ellipse(7.5, 7.5, 7, 7, "#1f4fa8")
    p.ellipse(7.5, 7.5, 5, 5, "#f2eee6")
    p.ellipse(7.5, 7.5, 3, 3, "#59a8e8")
    p.ellipse(7.5, 7.5, 1, 1, "#1a1423")


def icon_boss(p):
    icon_cursed(p)
    p.rect(3, 0, 12, 2, "#f2c14e")
    for x in (3, 7, 12):
        p.set(x, 0, "#ffe066")
    for y in range(3, 3):
        pass
    p.rect(4, 5, 6, 8, "#7a1a2a")
    p.rect(9, 5, 11, 8, "#7a1a2a")


def icon_check(p):
    for i in range(4):
        p.rect(2 + i, 8 + i, 3 + i, 9 + i, "#4cc46a")
    for i in range(8):
        p.rect(6 + i, 11 - i, 7 + i, 12 - i, "#4cc46a")


def icon_sig_traveller(p):
    """A compass."""
    p.ellipse(7.5, 7.5, 7, 7, "#c9963e")
    p.ellipse(7.5, 7.5, 5, 5, "#f7f3ea")
    for i in range(5):
        p.rect(7, 3 + i, 8, 3 + i, "#d62f4b")
        p.rect(7, 8 + i, 8, 8 + i, "#3a3248")
    p.rect(5, 7, 10, 8, "#3a3248")
    p.rect(7, 7, 8, 8, "#ffe066")


def icon_sig_firecracker(p):
    for y, x in ((3, 3), (7, 7), (11, 3)):
        p.rect(x, y, x + 7, y + 2, "#d62f4b")
        p.rect(x, y, x + 1, y + 2, "#f2c14e")
        p.rect(x + 6, y, x + 7, y + 2, "#f2c14e")
    p.rect(1, 1, 2, 2, "#ffe066")
    p.rect(13, 13, 14, 14, "#ff9a2e")


def icon_sig_highroller(p):
    for y, color in ((11, "#d62f4b"), (8, "#f7f3ea"), (5, "#2f6fb0"), (2, "#2f8a4c")):
        p.rect(3, y, 12, y + 2, color)
        p.rect(3, y + 2, 12, y + 2, "#1a1423")
        p.rect(6, y, 9, y + 1, "#f2c14e")


def icon_sig_iaido(p):
    for i in range(11):
        p.rect(3 + i, 12 - i, 4 + i, 13 - i, "#dfe6ee")
    p.rect(2, 12, 5, 13, "#3a2a22")
    p.rect(1, 14, 3, 14, "#c8323a")
    p.rect(4, 10, 7, 11, "#c9a26a")


def icon_sig_marble(p):
    p.ellipse(7.5, 7.5, 6, 6, "#2f8ac8")
    p.ellipse(9, 9, 3, 3, "#6fd8e8")
    p.ellipse(5, 5, 1, 1, "#ffffff")


def icon_sig_chakram(p):
    p.ellipse(7.5, 7.5, 7, 7, "#f2c14e")
    p.ellipse(7.5, 7.5, 4, 4, (0, 0, 0, 0))
    p.ellipse(7.5, 7.5, 6, 6, "#c9963e")
    p.ellipse(7.5, 7.5, 4, 4, (0, 0, 0, 0))
    for x, y in ((7, 0), (7, 14), (0, 7), (14, 7)):
        p.rect(x, y, x + 1, y + 1, "#ffe066")


def icon_sig_khamsa(p):
    """A raised open hand with an eye in the palm."""
    for x, top in ((4, 2), (7, 1), (10, 2)):
        p.rect(x, top, x + 1, 8, "#59a8e8")
    p.rect(1, 7, 2, 10, "#59a8e8")
    p.rect(13, 7, 14, 10, "#59a8e8")
    p.rect(3, 8, 12, 12, "#59a8e8")
    p.rect(5, 13, 10, 14, "#59a8e8")
    p.ellipse(7.5, 10, 2, 2, "#f2eee6")
    p.ellipse(7.5, 10, 1, 1, "#1f4fa8")


def icon_sig_matryoshka(p):
    p.ellipse(7.5, 4, 4, 4, "#c8323a")
    p.ellipse(7.5, 4, 2, 2, "#f0c39a")
    p.rect(3, 7, 12, 14, "#c8323a")
    p.rect(3, 9, 12, 10, "#f2c14e")
    p.ellipse(7.5, 12, 1, 1, "#f2eee6")


ICONS = (
    icon_coin, icon_shard, icon_heart, icon_lucky, icon_cursed, icon_bust, icon_blast, icon_die,
    icon_shop, icon_shrine, icon_enhance, icon_leave, icon_reroll, icon_skip, icon_score, icon_time,
    icon_ticket, icon_eye, icon_boss, icon_check, icon_sig_traveller, icon_sig_firecracker, icon_sig_highroller, icon_sig_iaido,
    icon_sig_marble, icon_sig_chakram, icon_sig_khamsa, icon_sig_matryoshka,
)


def make_icons():
    columns, cell = 8, 18
    rows = (len(ICONS) + columns - 1) // columns
    sheet = Pixels(columns * cell, rows * cell)
    for index, draw in enumerate(ICONS):
        icon = Pixels(16, 16)
        draw(icon)
        icon = icon.outlined()
        ox = index % columns * cell + 1
        oy = (index // columns) * cell + 1
        for y in range(16):
            for x in range(16):
                sheet.grid[oy + y][ox + x] = icon.grid[y][x]
    save("ui/icons", sheet)


# --- Scenes behind the level cards ------------------------------------------------------------

SCENE_W, SCENE_H = 148, 119


def sky(p, colors):
    band = SCENE_H / len(colors)
    for y in range(SCENE_H):
        position = y / band
        low = min(int(position), len(colors) - 1)
        high = min(low + 1, len(colors) - 1)
        fraction = position - int(position)
        for x in range(SCENE_W):
            dither = ((x * 3 + y * 5) % 7) / 7
            p.grid[y][x] = rgba(colors[high] if fraction > 0.5 + (dither - 0.5) * 0.6 else colors[low])


def stars(p, count, seed, color="#f7f3ea", bottom=60):
    value = seed
    for _ in range(count):
        value = (value * 1103515245 + 12345) & 0x7FFFFFFF
        x = value % SCENE_W
        value = (value * 1103515245 + 12345) & 0x7FFFFFFF
        p.set(x, value % bottom, color)


def scene_china():
    p = Pixels(SCENE_W, SCENE_H)
    sky(p, ("#120a24", "#2a1238", "#54183c", "#7c2230"))
    stars(p, 30, 3, bottom=40)
    for x, width, top in ((0, 40, 70), (38, 34, 78), (70, 42, 66), (110, 38, 74)):  # stall roofs
        p.rect(x, top, x + width, SCENE_H - 1, "#2a1626")
        p.rect(x - 3, top, x + width + 3, top + 3, "#8e1f2c")
        p.rect(x, top + 8, x + width, top + 26, "#f2a24e")
        p.rect(x + 2, top + 10, x + width - 2, top + 24, "#ffd27a")
        for sx in range(x + 6, x + width - 2, 11):
            p.rect(sx, top + 10, sx + 1, top + 24, "#54301e")
    p.rect(0, SCENE_H - 16, SCENE_W, SCENE_H - 1, "#1c1020")
    for string_y, offset in ((26, 0), (44, 9)):
        for x in range(SCENE_W):
            sag = abs(((x + offset) % 50) - 25) // 5
            p.set(x, string_y + 5 - sag, "#54301e")
        for x in range(8 + offset, SCENE_W, 25):
            p.ellipse(x, string_y + 13, 5, 6, "#d6303c")
            p.ellipse(x, string_y + 13, 2, 3, "#ff9a4e")
            p.rect(x - 1, string_y + 5, x + 1, string_y + 7, "#f2c14e")
            p.rect(x, string_y + 19, x, string_y + 22, "#f2c14e")
    return p


def scene_vegas():
    p = Pixels(SCENE_W, SCENE_H)
    sky(p, ("#0a0a24", "#1a1040", "#3a1458", "#7a1e6a"))
    stars(p, 26, 7, bottom=50)
    for x, width, top, lit in ((4, 26, 44, "#ffd27a"), (34, 20, 58, "#7fd0ff"), (112, 32, 40, "#ff7ac8"), (96, 16, 62, "#ffd27a")):
        p.rect(x, top, x + width, SCENE_H - 1, "#141028")
        for wy in range(top + 4, SCENE_H - 6, 6):
            for wx in range(x + 3, x + width - 2, 5):
                if (wx * 7 + wy * 3) % 5:
                    p.rect(wx, wy, wx + 1, wy + 2, lit)
    p.rect(60, 30, 96, 86, "#d62f4b")  # a big neon seven
    p.rect(62, 32, 94, 84, "#1a0a24")
    p.rect(68, 40, 88, 46, "#ff4fa3")
    for i in range(30):
        p.rect(84 - i // 2, 46 + i, 88 - i // 2, 46 + i, "#ff4fa3")
    for x in range(62, 96, 4):
        p.set(x, 32, "#ffe066")
        p.set(x, 84, "#ffe066")
    p.rect(0, SCENE_H - 14, SCENE_W, SCENE_H - 1, "#0e0a1c")
    for x in range(0, SCENE_W, 12):
        p.rect(x, SCENE_H - 8, x + 5, SCENE_H - 7, "#f2c14e")
    return p


def mountain(p, peak_x, peak_y, slope, color, base=SCENE_H):
    for y in range(peak_y, base):
        half = (y - peak_y) * slope
        p.rect(int(peak_x - half), y, int(peak_x + half), y, color)


def scene_japan():
    p = Pixels(SCENE_W, SCENE_H)
    sky(p, ("#1c2448", "#34305e", "#6a4470", "#c8706a"))
    p.ellipse(112, 28, 13, 13, "#f7ead0")
    mountain(p, 34, 34, 1.3, "#2a3058")
    mountain(p, 118, 46, 1.2, "#232850")
    mountain(p, 74, 56, 1.5, "#1a1e40")
    p.rect(0, 100, SCENE_W, SCENE_H - 1, "#141830")
    p.rect(44, 62, 104, 66, "#c8323a")  # torii
    p.rect(40, 60, 108, 62, "#3a1a22")
    p.rect(50, 72, 98, 74, "#c8323a")
    p.rect(54, 62, 59, 112, "#c8323a")
    p.rect(89, 62, 94, 112, "#c8323a")
    p.rect(52, 110, 61, 113, "#3a1a22")
    p.rect(87, 110, 96, 113, "#3a1a22")
    p.rect(71, 76, 77, 90, "#c9963e")  # the bell under the gate
    p.rect(69, 88, 79, 92, "#8e6426")
    value = 11
    for _ in range(36):
        value = (value * 1103515245 + 12345) & 0x7FFFFFFF
        x = value % SCENE_W
        value = (value * 1103515245 + 12345) & 0x7FFFFFFF
        p.rect(x, value % SCENE_H, x + 1, value % SCENE_H, "#ffc0d0")
    return p


def palm(p, x, base, height, color):
    for i in range(height):
        p.rect(x + i // 8, base - i, x + 2 + i // 8, base - i, color)
    tip_x, tip_y = x + height // 8, base - height
    for dx, dy in ((-14, 5), (14, 5), (-10, -3), (11, -3), (-5, 8), (6, 8)):
        steps = max(abs(dx), abs(dy))
        for i in range(steps):
            droop = (i * i) // 22
            p.rect(tip_x + dx * i // steps, tip_y + dy * i // steps + droop, tip_x + dx * i // steps + 1, tip_y + dy * i // steps + droop, color)


def scene_malaysia():
    p = Pixels(SCENE_W, SCENE_H)
    sky(p, ("#3a2a6a", "#a8485e", "#f0844a", "#ffc65e"))
    p.ellipse(100, 74, 19, 19, "#ffe9a8")
    p.rect(0, 92, SCENE_W, SCENE_H - 1, "#3a2a1c")
    p.rect(0, 92, SCENE_W, 96, "#5a3a22")
    p.rect(28, 64, 96, 90, "#6a3e24")  # a house on stilts
    p.rect(30, 66, 94, 88, "#8a5e3c")
    for x in range(30, 96, 5):
        p.rect(x, 66, x, 88, "#6a3e24")
    for row in range(22):
        p.rect(62 - row * 2 - 6, 42 + row, 62 + row * 2 + 6, 42 + row, "#2a1a14")
    for x in (34, 58, 86):
        p.rect(x, 90, x + 2, 110, "#2a1a14")
    p.rect(52, 70, 64, 84, "#ffc65e")
    p.rect(57, 70, 58, 84, "#6a3e24")
    p.rect(72, 70, 84, 80, "#ffc65e")
    palm(p, 118, 100, 62, "#1c1420")
    palm(p, 12, 104, 54, "#1c1420")
    return p


def scene_india():
    p = Pixels(SCENE_W, SCENE_H)
    sky(p, ("#f0844a", "#f6a85a", "#ffd27a", "#ffe9b8"))
    tiers = ("#d6303c", "#2f8a8a", "#e8b24e", "#c8506a", "#2f8a8a", "#d6303c", "#e8b24e")
    for i, color in enumerate(tiers):  # a gopuram, tier on tier
        top = 8 + i * 13
        half = 11 + i * 6
        p.rect(74 - half, top, 74 + half, top + 11, color)
        p.rect(74 - half - 2, top + 10, 74 + half + 2, top + 12, "#f7f3ea")
        for x in range(74 - half + 2, 74 + half, 5):
            p.rect(x, top + 3, x + 2, top + 8, "#54301e" if i % 2 else "#f7f3ea")
    for x in range(69, 80, 5):
        p.rect(x, 2, x + 1, 8, "#f2c14e")
    p.rect(64, 76, 84, 100, "#3a2a1c")
    p.ellipse(74, 76, 10, 8, "#3a2a1c")
    p.rect(0, 100, SCENE_W, SCENE_H - 1, "#c98a52")
    for cx, cy in ((26, 109), (122, 109)):  # kolam on the ground
        for dot_x in range(-12, 13, 6):
            for dot_y in (-6, 0, 6):
                p.set(cx + dot_x, cy + dot_y, "#f7f3ea")
        p.ellipse(cx, cy, 12, 7, "#f7f3ea")
        p.ellipse(cx, cy, 11, 6, "#c98a52")
    for x in range(0, SCENE_W):  # a marigold garland across the top
        y = 4 + abs(((x + 14) % 74) - 37) // 4
        if x % 2 == 0:
            p.rect(x, y, x + 1, y + 1, "#f2922e" if x % 4 else "#ffd24e")
    return p


def scene_arabia():
    p = Pixels(SCENE_W, SCENE_H)
    sky(p, ("#0a0a2e", "#16164a", "#2a2064", "#54307a"))
    stars(p, 60, 19, bottom=70)
    p.ellipse(34, 24, 11, 11, "#f7ead0")
    p.ellipse(39, 21, 10, 10, "#0e0e36")
    for x, top, half in ((118, 72, 44), (28, 80, 52)):  # dunes
        for y in range(top, SCENE_H):
            p.rect(x - half - (y - top) * 2, y, x + half + (y - top) * 2, y, "#3a2a5a")
    for x, width in ((22, 28), (56, 36), (98, 28)):  # a row of market arches
        p.rect(x, 62, x + width, 106, "#a8784a")
        p.rect(x, 62, x + width, 65, "#d8a868")
        p.rect(x + 5, 80, x + width - 5, 106, "#2a1a3a")
        p.ellipse(x + width / 2, 80, width / 2 - 5, 9, "#2a1a3a")
        p.rect(x + width // 2 - 1, 66, x + width // 2, 72, "#54301e")
        p.ellipse(x + width / 2, 78, 3, 4, "#ffc65e")
    p.rect(0, 106, SCENE_W, SCENE_H - 1, "#6a4a3a")
    for x in range(0, SCENE_W, 3):
        p.set(x, 106, "#a8784a")
    for x, color in ((30, "#a8323a"), (66, "#2f6f9a"), (106, "#a8323a")):  # rolled rugs
        p.rect(x, 108, x + 18, 112, color)
        p.rect(x, 110, x + 18, 110, "#f2c14e")
    return p


def scene_russia():
    p = Pixels(SCENE_W, SCENE_H)
    sky(p, ("#141c3a", "#22305a", "#34487a", "#566a9a"))
    stars(p, 34, 23, bottom=50)
    p.ellipse(120, 22, 9, 9, "#f7ead0")
    p.rect(0, 90, SCENE_W, SCENE_H - 1, "#6f86a8")
    p.rect(0, 90, SCENE_W, 92, "#a8bcd4")
    for x in (8, 138):  # birches
        p.rect(x, 28, x + 3, 92, "#f2eee6")
        for y in range(32, 92, 9):
            p.rect(x, y, x + 1, y, "#2b2230")
            p.rect(x + 2, y + 4, x + 3, y + 4, "#2b2230")
    for x, base, half in ((26, 92, 12), (120, 94, 14)):  # firs
        for row in range(28):
            p.rect(x - row * half // 28, base - 30 + row, x + row * half // 28, base - 30 + row, "#1f3a3a" if row % 5 else "#a8bcd4")
    p.rect(44, 58, 106, 86, "#b8323a")  # a tram at its stop
    p.rect(44, 58, 106, 61, "#e8d8a8")
    p.rect(44, 74, 106, 76, "#e8d8a8")
    for x in range(48, 104, 13):
        p.rect(x, 63, x + 9, 72, "#ffe9a8")
        p.rect(x + 4, 63, x + 4, 72, "#b8823a")
    p.rect(40, 86, 110, 88, "#2b2230")
    for x in (54, 90):
        p.ellipse(x, 88, 4, 3, "#1a1423")
    p.rect(74, 50, 75, 58, "#2b2230")
    p.rect(66, 50, 84, 50, "#2b2230")
    p.rect(0, 96, SCENE_W, 96, "#2b2230")
    p.rect(0, 102, SCENE_W, 102, "#2b2230")
    value = 5
    for _ in range(50):
        value = (value * 1103515245 + 12345) & 0x7FFFFFFF
        x = value % SCENE_W
        value = (value * 1103515245 + 12345) & 0x7FFFFFFF
        p.set(x, value % SCENE_H, "#f7f3ea")
    return p


def make_scenes():
    for name, draw in (("china", scene_china), ("vegas", scene_vegas), ("japan", scene_japan), ("malaysia", scene_malaysia),
                       ("india", scene_india), ("arabia", scene_arabia), ("russia", scene_russia)):
        save("scene/" + name, draw())


def make_enemies():
    save("prop/jar", prop_jar())
    for name, draw in {
        "ladder": prop_ladder, "snake": prop_snake, "shagun": prop_shagun, "eye": prop_eye, "chest": prop_chest,
        "hare": prop_hare, "duck": prop_duck, "egg": prop_egg, "needle": prop_needle, "doll": prop_doll,
    }.items():
        save("prop/" + name, draw())
    save("prop/lantern", prop_lantern())
    save("prop/slot", prop_slot())
    save("prop/marble", prop_marble())
    enemies = {
        "china_chaser": lantern,
        "china_shooter": firecracker,
        "vegas_chaser": card,
        "vegas_shooter": chip,
        "japan_chaser": umbrella,
        "japan_shooter": hitodama,
        "china_boss": nian,
        "vegas_boss": slot_machine,
        "japan_boss": bell,
        "malaysia_chaser": toyol,
        "malaysia_shooter": pelita,
        "malaysia_boss": gergasi,
        "india_chaser": pey,
        "india_shooter": cobra,
        "india_boss": vetala,
        "arabia_chaser": ghoul,
        "arabia_shooter": smoke_wisp,
        "arabia_boss": ifrit,
        "russia_chaser": wolf,
        "russia_shooter": snow_spirit,
        "russia_boss": koschei,
        "china_special": gold_ingot,
        "vegas_special": joker,
        "japan_special": stone_guardian,
        "malaysia_special": kancil,
        "india_special": temple_monkey,
        "arabia_special": mirage,
        "russia_special": nesting_doll,
    }
    for name, draw in enemies.items():
        for frame in range(2):
            save(f"enemy/{name}_{frame}", draw(frame))


# --- Rooms --------------------------------------------------------------------------------


def speckle(p, colors, seed):
    value = seed
    for y in range(p.h):
        for x in range(p.w):
            value = (value * 1103515245 + 12345) & 0x7FFFFFFF
            if value % 11 == 0:
                p.set(x, y, colors[value % len(colors)])


def china_tiles():
    a = Pixels(16, 16)
    a.fill("#3b2a3f")
    a.rect(0, 15, 15, 15, "#2c1f30")
    a.rect(15, 0, 15, 15, "#2c1f30")
    speckle(a, ["#44324a", "#352538"], 3)
    b = Pixels(16, 16)
    b.fill("#413048")
    b.rect(0, 7, 15, 7, "#2c1f30")
    b.rect(0, 15, 15, 15, "#2c1f30")
    b.rect(7, 0, 7, 7, "#2c1f30")
    b.rect(15, 8, 15, 15, "#2c1f30")
    speckle(b, ["#4a3852"], 8)

    wall = Pixels(16, 16)
    wall.fill("#7c2230")
    for y in (4, 9, 14):
        wall.rect(0, y, 15, y, "#5a1824")
    wall.rect(7, 0, 7, 3, "#5a1824")
    wall.rect(3, 5, 3, 8, "#5a1824")
    wall.rect(11, 10, 11, 13, "#5a1824")
    wall.rect(0, 0, 15, 1, "#f2c14e")

    block = Pixels(16, 16)
    block.rect(1, 1, 14, 14, "#8e5a30")
    block.rect(1, 1, 14, 2, "#b47a44")
    for x in (5, 10):
        block.rect(x, 3, x, 14, "#6a4222")
    block.rect(1, 8, 14, 8, "#6a4222")
    block = block.outlined()

    decor = Pixels(16, 16)
    decor.rect(0, 1, 15, 1, "#1a1423")
    decor.ellipse(7.5, 8, 5, 5, "#e8434f")
    decor.ellipse(7.5, 8, 2, 3, "#ffb45a")
    decor.rect(6, 2, 9, 3, "#f2c14e")
    decor.rect(6, 13, 9, 13, "#f2c14e")
    decor.rect(7, 14, 8, 15, "#e8434f")
    return a, b, wall, block, decor


def vegas_tiles():
    a = Pixels(16, 16)
    a.fill("#3a1f5c")
    for i in range(8):
        a.set(7 - i, i, "#57307f")
        a.set(8 + i, i, "#57307f")
        a.set(i, 8 + i, "#57307f")
        a.set(15 - i, 8 + i, "#57307f")
    a.rect(7, 7, 8, 8, "#e0a93f")
    b = Pixels(16, 16)
    b.fill("#341b54")
    for i in range(8):
        b.set(7 - i, i, "#4c2a70")
        b.set(8 + i, i, "#4c2a70")
        b.set(i, 8 + i, "#4c2a70")
        b.set(15 - i, 8 + i, "#4c2a70")
    b.rect(0, 0, 0, 0, "#e0a93f")
    b.rect(15, 15, 15, 15, "#e0a93f")

    wall = Pixels(16, 16)
    wall.fill("#1c1830")
    wall.rect(0, 3, 15, 3, "#ff4fa3")
    wall.rect(0, 4, 15, 4, "#ff9fd0")
    wall.rect(0, 11, 15, 11, "#4fe0ff")
    wall.rect(0, 12, 15, 12, "#b0f2ff")

    block = Pixels(16, 16)
    block.rect(1, 2, 14, 13, "#1f7a4c")
    block.rect(1, 2, 14, 3, "#8e5a30")
    block.rect(1, 12, 14, 13, "#8e5a30")
    block.rect(5, 6, 10, 9, "#f4efe6")
    block.rect(7, 7, 8, 8, "#d62f4b")
    block = block.outlined()

    decor = Pixels(16, 16)
    decor.rect(2, 3, 13, 12, "#1a1423")
    decor.rect(3, 4, 12, 11, "#ff4fa3")
    decor.rect(5, 6, 10, 7, "#ffe066")
    decor.rect(9, 8, 10, 9, "#ffe066")
    decor.rect(7, 8, 8, 10, "#ffe066")
    return a, b, wall, block, decor


def japan_tiles():
    a = Pixels(16, 16)
    a.fill("#556b5c")
    a.rect(0, 15, 15, 15, "#435548")
    a.rect(15, 0, 15, 15, "#435548")
    speckle(a, ["#647d6b", "#4c6152", "#7c9a6e"], 5)
    b = Pixels(16, 16)
    b.fill("#6c6f74")
    b.rect(0, 15, 15, 15, "#54575c")
    b.rect(15, 0, 15, 15, "#54575c")
    b.rect(0, 7, 15, 7, "#54575c")
    speckle(b, ["#7a7d82", "#5e6166"], 12)

    wall = Pixels(16, 16)
    wall.fill("#e6dfd0")
    wall.rect(0, 0, 15, 3, "#3a3238")
    wall.rect(0, 12, 15, 15, "#4a3226")
    wall.rect(0, 12, 15, 12, "#35231a")
    for x in (3, 11):
        wall.rect(x, 4, x + 1, 11, "#4a3226")

    block = Pixels(16, 16)  # a vermilion shrine post, bright against the grey paving
    block.rect(2, 0, 13, 15, "#d9412b")
    block.rect(2, 0, 4, 15, "#f26a4a")
    block.rect(11, 0, 13, 15, "#9e2a1c")
    block.rect(2, 0, 13, 2, "#2b2230")
    block.rect(2, 13, 13, 15, "#2b2230")
    block.rect(2, 7, 13, 7, "#ffd76a")
    block = block.outlined()

    decor = Pixels(16, 16)  # fallen maple leaves
    for x, y, color in ((3, 4, "#d6503c"), (10, 3, "#e0a93f"), (6, 10, "#d6503c"), (12, 11, "#c23a3a")):
        decor.rect(x, y, x + 1, y + 1, color)
        decor.set(x + 2, y, color)
        decor.set(x, y + 2, color)
    return a, b, wall, block, decor


def malaysia_tiles():
    a = Pixels(16, 16)  # a pale woven mengkuang mat
    a.fill("#e2c98f")
    for y in range(16):
        for x in range(16):
            if (x // 2 + y // 2) % 2 == 0 and (x + y) % 2 == 0:
                a.set(x, y, "#d4b878")
    a.rect(0, 15, 15, 15, "#c8a96a")
    b = Pixels(16, 16)  # the same mat with a dyed stripe
    b.fill("#ddc488")
    for y in range(16):
        for x in range(16):
            if (x // 2 + y // 2) % 2 == 1 and (x + y) % 2 == 0:
                b.set(x, y, "#cfb272")
    b.rect(0, 7, 15, 7, "#d08a6a")
    b.rect(0, 9, 15, 9, "#a8b070")

    wall = Pixels(16, 16)  # woven panel under a thatch eave
    wall.fill("#c9a26a")
    for y in range(4, 12):
        for x in range(16):
            if (x + y) % 4 == 0:
                wall.set(x, y, "#a57f4c")
            elif (x - y) % 4 == 0:
                wall.set(x, y, "#e0bd84")
    wall.rect(0, 0, 15, 3, "#5a4426")
    wall.rect(0, 2, 15, 2, "#6e5430")
    wall.rect(0, 12, 15, 15, "#6c4630")
    wall.rect(0, 12, 15, 12, "#4e3220")

    block = Pixels(16, 16)  # a banana clump, green leaves over a stout trunk
    block.rect(6, 9, 9, 15, "#7a5a2e")
    block.rect(6, 9, 6, 15, "#9a7440")
    block.ellipse(7.5, 6, 7, 5, "#3f9e3a")
    block.ellipse(4, 5, 3, 3, "#5cc24a")
    block.ellipse(11, 4, 3, 3, "#5cc24a")
    block.rect(7, 1, 8, 9, "#2f7a2a")
    block = block.outlined()

    decor = Pixels(16, 16)  # a woven ketupat hanging from the eave
    decor.rect(6, 3, 9, 3, "#8fbf5e")
    decor.rect(5, 4, 10, 4, "#74a84c")
    decor.rect(4, 5, 11, 6, "#8fbf5e")
    decor.rect(5, 7, 10, 7, "#74a84c")
    decor.rect(6, 8, 9, 8, "#8fbf5e")
    decor.rect(7, 0, 8, 2, "#5a4426")
    return a, b, wall, block, decor


def india_tiles():
    a = Pixels(16, 16)  # deep terracotta paving
    a.fill("#9a4a32")
    a.rect(0, 7, 15, 7, "#7a3424")
    a.rect(0, 15, 15, 15, "#7a3424")
    a.rect(7, 0, 7, 7, "#7a3424")
    a.rect(15, 8, 15, 15, "#7a3424")
    speckle(a, ["#a8553a", "#8c412c"], 41)
    b = Pixels(16, 16)
    b.fill("#944630")
    b.rect(0, 7, 15, 7, "#7a3424")
    b.rect(0, 15, 15, 15, "#7a3424")
    b.rect(3, 0, 3, 7, "#7a3424")
    b.rect(11, 8, 11, 15, "#7a3424")
    speckle(b, ["#a45038", "#86402a"], 53)

    wall = Pixels(16, 16)  # painted temple wall under a carved band
    wall.fill("#e8b24e")
    wall.rect(0, 0, 15, 2, "#c8323a")
    wall.rect(0, 3, 15, 3, "#f2eee6")
    for x in range(0, 16, 4):
        wall.rect(x, 4, x + 2, 6, "#2f8a8a")
        wall.set(x + 1, 5, "#f2eee6")
    wall.rect(0, 12, 15, 15, "#a86f3e")
    wall.rect(0, 12, 15, 12, "#7a4e2c")

    block = Pixels(16, 16)  # a white marble pillar with a teal band and a marigold garland
    block.rect(3, 0, 12, 15, "#f2eee6")
    block.rect(3, 0, 12, 1, "#ffffff")
    block.rect(10, 2, 12, 13, "#cfc8ba")
    block.rect(3, 12, 12, 15, "#2f8a8a")
    block.rect(3, 12, 12, 12, "#4fb0b0")
    for x in range(3, 13):
        drop = 4 + (2 if 5 <= x <= 10 else 1 if 4 <= x <= 11 else 0)
        block.rect(x, drop, x, drop + 1, "#f2922e" if x % 2 else "#ffd24e")
    block = block.outlined()

    decor = Pixels(16, 16)  # a kolam, dots and a single line in rice flour
    for y in (3, 8, 12):
        for x in (3, 8, 12):
            decor.set(x, y, "#e6cfa6")
    for start, end in ((4, 11),):
        decor.rect(start, 1, end, 1, "#e6cfa6")
        decor.rect(start, 14, end, 14, "#e6cfa6")
        decor.rect(1, start, 1, end, "#e6cfa6")
        decor.rect(14, start, 14, end, "#e6cfa6")
    for x, y in ((3, 2), (2, 3), (12, 2), (13, 3), (2, 12), (3, 13), (13, 12), (12, 13), (5, 5), (10, 5), (5, 10), (10, 10), (6, 6), (9, 6), (6, 9), (9, 9)):
        decor.set(x, y, "#e6cfa6")
    return a, b, wall, block, decor


def arabia_tiles():
    a = Pixels(16, 16)  # sandstone flags
    a.fill("#d9b87c")
    a.rect(0, 15, 15, 15, "#b8945a")
    a.rect(15, 0, 15, 15, "#b8945a")
    speckle(a, ["#e4c68e", "#cdaa6e"], 61)
    b = Pixels(16, 16)  # the same flags, a little more worn
    b.fill("#d4b276")
    b.rect(0, 15, 15, 15, "#b8945a")
    b.rect(15, 0, 15, 15, "#b8945a")
    speckle(b, ["#dec088", "#c8a66a"], 67)

    wall = Pixels(16, 16)  # mud brick with a band of blue tile
    wall.fill("#c49a62")
    wall.rect(0, 0, 15, 1, "#e0c08a")
    for x in range(0, 16, 4):
        wall.rect(x, 2, x + 2, 5, "#2f6f9a")
        wall.set(x + 1, 3, "#f2c14e")
    wall.rect(0, 6, 15, 6, "#8e6a3e")
    for y in (9, 13):
        wall.rect(0, y, 15, y, "#a8824e")
    wall.rect(5, 7, 5, 9, "#a8824e")
    wall.rect(11, 10, 11, 13, "#a8824e")

    block = Pixels(16, 16)  # rolled carpets, stacked
    block.rect(1, 2, 14, 6, "#a8323a")
    block.rect(1, 4, 14, 4, "#f2c14e")
    block.ellipse(1.5, 4, 1, 2, "#7c2230")
    block.rect(1, 8, 14, 13, "#2f5d8a")
    block.rect(1, 10, 14, 11, "#d9c86a")
    block.ellipse(1.5, 10.5, 1, 2, "#1f3f60")
    block.rect(2, 14, 13, 15, "#6e5430")
    block = block.outlined()

    decor = Pixels(16, 16)  # an eight-point star let into the stone
    decor.rect(5, 3, 10, 12, "#2f6f9a")
    decor.rect(3, 5, 12, 10, "#2f6f9a")
    decor.rect(6, 6, 9, 9, "#f2eee6")
    return a, b, wall, block, decor


def russia_tiles():
    # Snow at dusk, deep blue so that white and gold text stays readable on it.
    a = Pixels(16, 16)
    a.fill("#6f86a8")
    speckle(a, ["#8199ba", "#62799b"], 71)
    b = Pixels(16, 16)
    b.fill("#6a81a3")
    speckle(b, ["#7b93b4", "#5d7496"], 83)

    wall = Pixels(16, 16)  # a log wall with snow along the top
    wall.fill("#7a5230")
    for y in (5, 10, 15):
        wall.rect(0, y, 15, y, "#4e3220")
    for y in (2, 7, 12):
        wall.rect(0, y, 15, y, "#94683e")
    wall.rect(0, 0, 15, 2, "#f2f7fc")
    for x in range(0, 16, 3):
        wall.set(x, 3, "#f2f7fc")

    block = Pixels(16, 16)  # a young fir under snow
    block.rect(7, 13, 8, 15, "#5a3e28")
    for row, half in enumerate((1, 2, 3, 3, 4, 5, 5, 6, 6, 6, 7, 7, 7)):
        block.rect(8 - half, row + 1, 7 + half, row + 1, "#2f5d4a" if row % 3 else "#3f7a60")
    block.rect(6, 1, 9, 2, "#f2f7fc")
    block.rect(4, 5, 7, 5, "#f2f7fc")
    block.rect(9, 8, 12, 8, "#f2f7fc")
    block.rect(3, 11, 6, 11, "#f2f7fc")
    block = block.outlined()

    decor = Pixels(16, 16)  # a drift of blue shadow and a fallen birch twig
    decor.rect(3, 11, 11, 11, "#f2eee6")
    decor.rect(5, 11, 5, 11, "#2b2230")
    decor.rect(9, 11, 9, 11, "#2b2230")
    decor.rect(11, 9, 11, 10, "#f2eee6")
    decor.set(12, 8, "#c8323a")
    decor.set(13, 7, "#c8323a")
    decor.rect(2, 12, 12, 12, "#8199ba")
    return a, b, wall, block, decor


def door(open_door, frame_color, inner):
    p = Pixels(32, 16)
    p.rect(0, 0, 31, 15, frame_color)
    p.rect(2, 2, 29, 15, "#0e0b14" if open_door else inner)
    if open_door:
        for row, half in enumerate((2, 4, 6)):  # bright arrow: this is the way out
            p.rect(15 - half // 2 - 1 + 1 - half // 2, 5 + row * 2, 16 + half, 6 + row * 2, "#ffe066")
    else:
        p.rect(15, 2, 16, 15, frame_color)
    return p


def make_rooms():
    tiles = {
        "china": (china_tiles(), "#f2c14e", "#7c2230"),
        "vegas": (vegas_tiles(), "#ff4fa3", "#1f7a4c"),
        "japan": (japan_tiles(), "#4a3226", "#8e5a30"),
        "malaysia": (malaysia_tiles(), "#5a4426", "#a8583a"),
        "india": (india_tiles(), "#c8323a", "#2f8a8a"),
        "arabia": (arabia_tiles(), "#2f6f9a", "#a8624a"),
        "russia": (russia_tiles(), "#4e3220", "#3f5f8a"),
    }
    for region, ((a, b, wall, block, decor), frame_color, inner) in tiles.items():
        save(f"room/{region}_floor_0", a)
        save(f"room/{region}_floor_1", b)
        save(f"room/{region}_wall", wall)
        save(f"room/{region}_block", block)
        save(f"room/{region}_decor", decor)
        save(f"room/{region}_door_closed", door(False, frame_color, inner))
        save(f"room/{region}_door_open", door(True, frame_color, inner))


# --- Obstacles: a low barrier, a feature that reacts to dice, and slow ground ------------------

def low_fence(rail, post, cap=None):
    """A low barrier: it stops feet, and dice fly over it."""
    p = Pixels(16, 16)
    p.rect(0, 8, 15, 9, rail)
    p.rect(0, 12, 15, 12, rail)
    for x in (1, 7, 13):
        p.rect(x, 6, x + 1, 14, post)
        if cap:
            p.rect(x, 5, x + 1, 5, cap)
    return p.outlined()


def china_obstacles():
    low = Pixels(16, 16)  # a red lacquer bench
    low.rect(0, 7, 15, 9, "#c8323a")
    low.rect(0, 7, 15, 7, "#ea5a5a")
    low.rect(1, 10, 2, 14, "#f2c14e")
    low.rect(13, 10, 14, 14, "#f2c14e")
    feature = Pixels(16, 16)  # a firecracker barrel, which goes off
    feature.rect(3, 3, 12, 15, "#d62f4b")
    feature.rect(3, 3, 5, 15, "#f05a6a")
    for y in (5, 13):
        feature.rect(3, y, 12, y, "#f2c14e")
    feature.rect(6, 7, 9, 10, "#f2c14e")
    feature.rect(7, 8, 8, 9, "#d62f4b")
    feature.rect(8, 0, 8, 2, "#3a2a20")
    feature.set(9, 0, "#ffe066")
    mire = Pixels(16, 16)  # a rain puddle holding the lanterns' light
    mire.fill("#2a3a6a")
    mire.rect(0, 0, 15, 0, "#1f2c52")
    for x, y, color in ((3, 4, "#ff6a5a"), (11, 9, "#ffd76a"), (6, 12, "#ff6a5a"), (12, 3, "#9fb6ff")):
        mire.rect(x, y, x + 1, y, color)
    return low.outlined(), feature.outlined(), mire


def vegas_obstacles():
    low = low_fence("#d62f4b", "#f2c14e", "#fff0a8")  # a velvet rope between brass posts
    feature = Pixels(16, 16)  # a tower of chips: dice bounce off it
    for index, (y, color) in enumerate(((12, "#d62f4b"), (9, "#2f6fd6"), (6, "#f4efe6"), (3, "#2a9d5a"))):
        feature.rect(2, y, 13, y + 2, color)
        feature.rect(2, y + 2, 13, y + 2, "#1a1423")
        for x in (4, 8, 12):
            feature.set(x, y + 1, "#f4efe6" if color != "#f4efe6" else "#d62f4b")
    return low, feature.outlined(), None


def japan_obstacles():
    low = low_fence("#3f7a2a", "#7cc24a", "#a8e070")  # a low bamboo fence
    feature = Pixels(16, 16)  # a sake barrel, which breaks
    feature.rect(2, 3, 13, 15, "#f2e6c8")
    feature.rect(2, 3, 13, 4, "#d9c7a0")
    feature.rect(2, 6, 13, 7, "#c23a3a")
    feature.rect(2, 12, 13, 13, "#2b2230")
    feature.rect(6, 8, 9, 10, "#2b2230")
    feature.rect(2, 3, 3, 15, "#fff8e6")
    mire = Pixels(16, 16)  # a koi pond
    mire.fill("#2f7fc2")
    mire.rect(0, 0, 15, 0, "#2566a0")
    for x, y in ((2, 5), (9, 11), (12, 3)):
        mire.rect(x, y, x + 2, y, "#7cc4f2")
    mire.rect(5, 8, 7, 9, "#ff8a3a")
    mire.set(4, 8, "#ffffff")
    return low, feature.outlined(), mire


def malaysia_obstacles():
    low = low_fence("#6c4630", "#8e5a30", "#f2e6c8")  # a wooden pagar
    feature = Pixels(16, 16)  # a tempayan, the big clay water jar, which breaks
    feature.ellipse(7.5, 8, 6, 6, "#a8583a")
    feature.rect(5, 1, 10, 3, "#8e4630")
    feature.rect(4, 1, 11, 1, "#c67350")
    feature.rect(3, 7, 12, 7, "#f2e6c8")
    feature.rect(5, 13, 10, 14, "#7c3c28")
    mire = Pixels(16, 16)  # paddy mud
    mire.fill("#5a3a22")
    mire.rect(0, 0, 15, 0, "#4a2e1a")
    for x, y in ((3, 4), (10, 10), (12, 4)):
        mire.rect(x, y, x + 1, y, "#8a6a42")
    mire.rect(6, 7, 6, 9, "#5cc24a")
    mire.rect(8, 6, 8, 9, "#5cc24a")
    return low, feature.outlined(), mire


def india_obstacles():
    low = Pixels(16, 16)  # a whitewashed tulsi planter
    low.rect(2, 8, 13, 14, "#f2eee6")
    low.rect(2, 8, 13, 8, "#ffffff")
    low.rect(2, 11, 13, 11, "#c8323a")
    low.ellipse(7.5, 5, 4, 3, "#3f9e3a")
    low.rect(7, 2, 8, 7, "#2f7a2a")
    feature = Pixels(16, 16)  # a brass kalash pot, which breaks
    feature.ellipse(7.5, 9, 6, 5, "#e8b24e")
    feature.ellipse(5.5, 8, 2, 2, "#ffe08a")
    feature.rect(5, 2, 10, 4, "#c8902e")
    feature.rect(4, 2, 11, 2, "#ffe08a")
    feature.rect(3, 10, 12, 10, "#c8323a")
    mire = Pixels(16, 16)  # a shallow water channel
    mire.fill("#3a7ab8")
    mire.rect(0, 0, 15, 0, "#2c6298")
    for x, y in ((3, 5), (10, 10)):
        mire.rect(x, y, x + 2, y, "#8cc4f0")
    mire.ellipse(11, 4, 2, 1, "#ff9ab8")
    return low.outlined(), feature.outlined(), mire


def arabia_obstacles():
    low = Pixels(16, 16)  # a low divan cushion
    low.rect(0, 7, 15, 13, "#6a3a8e")
    low.rect(0, 7, 15, 8, "#8e5ab8")
    low.rect(0, 13, 15, 13, "#e8b24e")
    for x in (3, 8, 13):
        low.set(x, 10, "#e8b24e")
    feature = Pixels(16, 16)  # a jar of lamp oil, which goes up in flames
    feature.ellipse(7.5, 9, 6, 5, "#2a5aa8")
    feature.ellipse(5.5, 8, 2, 2, "#5a8ad8")
    feature.rect(6, 2, 9, 4, "#1f4280")
    feature.rect(3, 10, 12, 10, "#e8b24e")
    feature.rect(7, 0, 8, 1, "#ff9a2a")
    feature.set(7, 0, "#ffe066")
    return low.outlined(), feature.outlined(), None


def russia_obstacles():
    low = low_fence("#6e4628", "#8e5a30", "#f4f8ff")  # a log fence with snow on the posts
    feature = Pixels(16, 16)  # a block of river ice, which breaks
    feature.rect(2, 2, 13, 14, "#9fe3ff")
    feature.rect(2, 2, 13, 3, "#e6f8ff")
    feature.rect(11, 4, 13, 14, "#6cc0e8")
    feature.rect(4, 5, 5, 9, "#ffffff")
    feature.rect(7, 10, 9, 10, "#e6f8ff")
    mire = Pixels(16, 16)  # a snowdrift
    mire.fill("#eef4ff")
    mire.rect(0, 12, 15, 15, "#c9d8ee")
    mire.rect(0, 0, 15, 1, "#ffffff")
    for x, y in ((3, 6), (11, 8)):
        mire.rect(x, y, x + 2, y, "#d6e2f4")
    return low, feature.outlined(), mire


def make_obstacles():
    makers = {
        "china": china_obstacles, "vegas": vegas_obstacles, "japan": japan_obstacles, "malaysia": malaysia_obstacles,
        "india": india_obstacles, "arabia": arabia_obstacles, "russia": russia_obstacles,
    }
    for region, maker in makers.items():
        low, feature, mire = maker()
        save(f"room/{region}_low", low)
        save(f"room/{region}_feature", feature)
        if mire is not None:
            save(f"room/{region}_mire", mire)


# --- Dice and interface ----------------------------------------------------------------------

PIPS = {
    1: [(5, 5)],
    2: [(3, 3), (7, 7)],
    3: [(3, 3), (5, 5), (7, 7)],
    4: [(3, 3), (7, 3), (3, 7), (7, 7)],
    5: [(3, 3), (7, 3), (5, 5), (3, 7), (7, 7)],
    6: [(3, 2), (7, 2), (3, 5), (7, 5), (3, 8), (7, 8)],  # gaps between rows, so it never reads as a pause sign
}


def make_dice():
    for face, pips in PIPS.items():
        p = Pixels(12, 12)
        p.rect(1, 1, 10, 10, "#f7f3ea")
        p.rect(1, 10, 10, 10, "#cfc8ba")
        p.rect(10, 1, 10, 10, "#cfc8ba")
        for x, y in pips:
            p.rect(x, y, x + 1, y + 1, "#d62f4b" if face == 1 else "#1a1423")
        save(f"ui/die_{face}", p.outlined())

    blank = Pixels(12, 12)
    blank.rect(1, 1, 10, 10, "#f7f3ea")
    blank.rect(1, 10, 10, 10, "#cfc8ba")
    blank.rect(10, 1, 10, 10, "#cfc8ba")
    save("ui/die_blank", blank.outlined())

    for name, core, edge in (("blast_die", "#f7f3ea", "#7fd0ff"), ("blast_die_lucky", "#fff0a8", "#f2c14e")):
        p = Pixels(20, 20)
        p.ellipse(9.5, 9.5, 9, 9, edge)
        p.rect(5, 5, 14, 14, core)
        p.rect(8, 8, 11, 11, edge)
        save(f"ui/{name}", p.outlined())

    bullet = Pixels(8, 8)
    bullet.ellipse(3.5, 3.5, 3, 3, "#ff5fa8")
    bullet.ellipse(3.5, 3.5, 1, 1, "#ffe0f0")
    save("ui/bullet", bullet.outlined())

    for name, color, shine in (("heart_full", "#e8434f", "#ffb0b0"), ("heart_empty", "#3a3248", "#4a4258")):
        p = Pixels(11, 10)
        p.rect(1, 1, 4, 5, color)
        p.rect(6, 1, 9, 5, color)
        p.rect(0, 2, 10, 4, color)
        for row in range(4):
            p.rect(2 + row, 5 + row, 8 - row, 5 + row, color)
        p.rect(2, 2, 3, 2, shine)
        save(f"ui/{name}", p.outlined())


def contact_sheet(path, scale=3, columns=14):
    cell = 52
    saved[:] = [item for item in saved if item[1].w <= cell and item[1].h <= cell]
    rows = len(saved) // columns + 1
    sheet = Pixels(columns * cell * scale, rows * cell * scale)
    sheet.fill("#50506a")
    for index, (_, pixels) in enumerate(saved):
        ox, oy = (index % columns) * cell * scale, (index // columns) * cell * scale
        for y in range(pixels.h):
            for x in range(pixels.w):
                if pixels.grid[y][x][3]:
                    for sy in range(scale):
                        for sx in range(scale):
                            sheet.grid[oy + y * scale + sy][ox + x * scale + sx] = pixels.grid[y][x]
    with open(path, "wb") as file:
        file.write(sheet.png())


if __name__ == "__main__":
    make_players()
    make_enemies()
    make_rooms()
    make_obstacles()
    make_dice()
    make_icons()
    make_scenes()
    print(len(saved), "sprites written to", OUT)
    if len(sys.argv) > 1:
        contact_sheet(sys.argv[1])
