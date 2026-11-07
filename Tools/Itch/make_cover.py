"""Draws the itch.io cover from the game's own art, using only numpy.

Run it from the project root:

    python -I -X utf8 Tools/Itch/make_cover.py Builds/Itch/cover.png

It writes a 1260x1000 picture, twice the size itch.io recommends, so it stays sharp on large screens.
"""
import struct
import sys
import zlib

import numpy as np

WIDTH, HEIGHT = 1260, 1000
ART = "Assets/Resources/Art/"
HERO = "Assets/CodexArt/Textures/Hero_China_Idle_v01.png"
LANDS = ("china", "vegas", "japan", "malaysia", "india", "arabia", "russia")

GOLD_TOP = np.array((255, 236, 150))
GOLD_BOTTOM = np.array((245, 150, 30))
INK = np.array((26, 14, 30))
DIE_FACE = (255, 242, 214)
DIE_SIDE = (206, 176, 140)
PIP = (120, 24, 56)
PIPS = {
    3: ((-1, -1), (0, 0), (1, 1)),
    4: ((-1, -1), (-1, 1), (1, -1), (1, 1)),
    5: ((-1, -1), (-1, 1), (0, 0), (1, -1), (1, 1)),
    6: ((-1, -1), (0, -1), (1, -1), (-1, 1), (0, 1), (1, 1)),
}

LETTERS = {
    "L": ("X....", "X....", "X....", "X....", "X....", "X....", "XXXXX"),
    "U": ("X...X", "X...X", "X...X", "X...X", "X...X", "X...X", ".XXX."),
    "C": (".XXXX", "X....", "X....", "X....", "X....", "X....", ".XXXX"),
    "K": ("X...X", "X..X.", "X.X..", "XX...", "X.X..", "X..X.", "X...X"),
    "Y": ("X...X", "X...X", ".X.X.", "..X..", "..X..", "..X..", "..X.."),
    "R": ("XXXX.", "X...X", "X...X", "XXXX.", "X.X..", "X..X.", "X...X"),
    "O": (".XXX.", "X...X", "X...X", "X...X", "X...X", "X...X", ".XXX."),
    " ": (".....",) * 7,
}


def read_png(path):
    """Returns an RGBA array. Handles the 8-bit RGB and RGBA files this project uses."""
    with open(path, "rb") as file:
        data = file.read()

    position = 8
    packed = b""
    while position < len(data):
        length, kind = struct.unpack(">I4s", data[position:position + 8])
        chunk = data[position + 8:position + 8 + length]
        if kind == b"IHDR":
            width, height, depth, color = struct.unpack(">IIBB", chunk[:10])
        elif kind == b"IDAT":
            packed += chunk
        position += 12 + length

    assert depth == 8 and color in (2, 6), (path, depth, color)
    channels = 4 if color == 6 else 3
    stride = width * channels
    raw = zlib.decompress(packed)
    rows = np.zeros((height, stride), np.uint8)
    previous = np.zeros(stride, np.int32)

    for y in range(height):
        start = y * (stride + 1)
        kind = raw[start]
        line = np.frombuffer(raw, np.uint8, stride, start + 1).astype(np.int32)
        if kind == 1:
            for i in range(channels, stride):
                line[i] = (line[i] + line[i - channels]) & 255
        elif kind == 2:
            line = (line + previous) & 255
        elif kind == 3:
            for i in range(stride):
                left = line[i - channels] if i >= channels else 0
                line[i] = (line[i] + (left + previous[i]) // 2) & 255
        elif kind == 4:
            for i in range(stride):
                a = line[i - channels] if i >= channels else 0
                b = previous[i]
                c = previous[i - channels] if i >= channels else 0
                p = a + b - c
                pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
                line[i] = (line[i] + (a if pa <= pb and pa <= pc else b if pb <= pc else c)) & 255
        rows[y] = line
        previous = line

    image = rows.reshape(height, width, channels)
    if channels == 3:
        image = np.dstack((image, np.full((height, width), 255, np.uint8)))
    return image


def write_png(path, rgb):
    height, width, _ = rgb.shape
    raw = b"".join(b"\0" + rgb[y].tobytes() for y in range(height))

    def chunk(kind, body):
        return struct.pack(">I", len(body)) + kind + body + struct.pack(">I", zlib.crc32(kind + body))

    with open(path, "wb") as file:
        file.write(b"\x89PNG\r\n\x1a\n")
        file.write(chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0)))
        file.write(chunk(b"IDAT", zlib.compress(raw, 9)))
        file.write(chunk(b"IEND", b""))


def scaled(image, scale):
    """Nearest-neighbour, which keeps pixel art crisp."""
    height, width = image.shape[:2]
    ys = (np.arange(int(height * scale)) / scale).astype(int)
    xs = (np.arange(int(width * scale)) / scale).astype(int)
    return image[ys][:, xs]


def paste(canvas, image, left, top, opacity=1.0):
    height, width = image.shape[:2]
    x0, y0 = max(0, left), max(0, top)
    x1, y1 = min(WIDTH, left + width), min(HEIGHT, top + height)
    if x1 <= x0 or y1 <= y0:
        return
    part = image[y0 - top:y1 - top, x0 - left:x1 - left].astype(np.float32)
    alpha = part[..., 3:4] / 255.0 * opacity
    canvas[y0:y1, x0:x1] = canvas[y0:y1, x0:x1] * (1.0 - alpha) + part[..., :3] * alpha


def blur(mask, radius):
    for _ in range(3):
        for axis in (0, 1):
            total = np.cumsum(mask, axis=axis)
            shifted = np.roll(total, 2 * radius + 1, axis=axis)
            shifted[(slice(None),) * axis + (slice(0, 2 * radius + 1),)] = 0
            mask = np.roll(total - shifted, -radius, axis=axis) / (2 * radius + 1)
    return mask


def seven_lands(center):
    """A wheel of seven wedges, one land in each, turning on the hero like a roulette wheel."""
    ys, xs = np.mgrid[0:HEIGHT, 0:WIDTH]
    angle = np.arctan2(ys - center[1], xs - center[0]) + np.pi / 2.0 + np.pi / 7.0
    share = (angle / (2.0 * np.pi)) % 1.0
    wedge = (share * len(LANDS)).astype(int)

    canvas = np.zeros((HEIGHT, WIDTH, 3), np.float32)
    for index, land in enumerate(LANDS):
        picture = read_png(f"{ART}scene/{land}.png")
        scale = max(WIDTH / picture.shape[1], HEIGHT / picture.shape[0])
        big = scaled(picture, scale)[:HEIGHT, :WIDTH, :3]
        canvas[wedge == index] = big[wedge == index]

    distance = np.hypot(xs - center[0], ys - center[1])
    canvas *= (0.78 - 0.5 * np.clip(distance / 900.0, 0.0, 1.0))[..., None]

    edge = np.abs(((share * len(LANDS)) + 0.5) % 1.0 - 0.5) * (2.0 * np.pi / len(LANDS)) * distance
    line = np.clip(5.0 - edge, 0.0, 1.0)[..., None]
    canvas = canvas * (1.0 - line) + GOLD_BOTTOM * line
    return canvas


def glow(canvas, mask, radius, color, strength):
    light = blur(mask.astype(np.float32), radius)[..., None]
    canvas += light * np.array(color, np.float32) * strength
    np.clip(canvas, 0.0, 255.0, canvas)


def title(canvas, text, top):
    cell = 19
    gap = 1
    columns = len(text) * (5 + gap) - gap
    rows = len(LETTERS["L"])
    left = (WIDTH - columns * cell) // 2

    mask = np.zeros((HEIGHT, WIDTH), bool)
    for index, letter in enumerate(text):
        for row, line in enumerate(LETTERS[letter]):
            for column, mark in enumerate(line):
                if mark == "X":
                    x = left + (index * (5 + gap) + column) * cell
                    y = top + row * cell
                    mask[y:y + cell, x:x + cell] = True

    from scipy import ndimage

    outline = ndimage.binary_dilation(mask, ndimage.generate_binary_structure(2, 1), iterations=11)
    shadow = np.roll(outline, 16, axis=0)
    glow(canvas, outline, 26, GOLD_BOTTOM, 0.55)
    canvas[shadow] = INK * 0.5
    canvas[outline] = INK

    share = np.clip((np.arange(HEIGHT) - top) / (rows * cell), 0.0, 1.0)[..., None]
    gold = GOLD_TOP * (1.0 - share) + GOLD_BOTTOM * share
    canvas[mask] = np.broadcast_to(gold[:, None, :], (HEIGHT, WIDTH, 3))[mask]

    # A hard highlight across the middle of the letters, as on a stamped gold coin.
    band = np.zeros((HEIGHT, WIDTH), bool)
    band[top + cell * 3:top + cell * 3 + cell // 3] = True
    canvas[mask & band] = (255, 250, 214)


def die_picture(face):
    """The game's dice are too small to enlarge, so this one is drawn for the cover in the same style."""
    size = 26
    die = np.zeros((size, size, 4), np.uint8)
    die[1:size - 1, 0:size] = (*INK, 255)
    die[0:size, 1:size - 1] = (*INK, 255)
    die[1:size - 1, 1:size - 1] = (*DIE_SIDE, 255)
    die[1:size - 3, 1:size - 2] = (*DIE_FACE, 255)

    middle = (size - 3) // 2
    step = 7
    for row, column in PIPS[face]:
        y = middle + row * step - 1
        x = middle + column * step - 1
        die[y:y + 4, x:x + 4] = (*PIP, 255)
        die[y, x] = die[y, x + 3] = die[y + 3, x] = die[y + 3, x + 3] = (*DIE_FACE, 255)
    return die


def flying_die(canvas, face, left, top, scale):
    die = scaled(die_picture(face), scale)
    mask = np.zeros((HEIGHT, WIDTH), bool)
    height, width = die.shape[:2]
    mask[top:top + height, left:left + width] = die[:, :, 3] > 128
    glow(canvas, mask, 22, GOLD_TOP, 0.9)
    paste(canvas, die, left, top)


def main():
    center = (WIDTH // 2, 640)
    canvas = seven_lands(center)

    hero = scaled(read_png(HERO), 0.62)
    left = center[0] - hero.shape[1] // 2 - 10
    top = HEIGHT - hero.shape[0] + 12
    silhouette = np.zeros((HEIGHT, WIDTH), bool)
    silhouette[top:HEIGHT, left:left + hero.shape[1]] = hero[:HEIGHT - top, :, 3] > 128
    glow(canvas, silhouette, 40, (255, 190, 80), 1.1)
    paste(canvas, hero, left, top)

    flying_die(canvas, 6, 92, 320, 5)
    flying_die(canvas, 5, 1000, 280, 4)
    flying_die(canvas, 4, 150, 690, 4)
    flying_die(canvas, 3, 1030, 640, 5)

    title(canvas, "LUCKY ROLL", 48)
    write_png(sys.argv[1], np.clip(canvas, 0.0, 255.0).astype(np.uint8))


if __name__ == "__main__":
    main()
