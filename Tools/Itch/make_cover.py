"""Paints the itch.io cover from the game's own art, using only numpy and scipy.

Run it from the project root:

    python -I -X utf8 Tools/Itch/make_cover.py Builds/Itch/cover.png
    python -I -X utf8 Tools/Itch/make_cover.py Builds/Itch/cover_wide.png --wide

The first writes 1260x1000, twice the size itch.io recommends. The second writes 1920x1080 for the
trailer's last shot and the video thumbnail. Everything sits on one 6-pixel grid, so nothing looks
blurred. The rays behind the blast are a roulette wheel and a rising sun at once.
"""
import struct
import sys
import zlib

import numpy as np
from scipy import ndimage
from scipy.cluster.vq import kmeans2

ART = "Assets/Resources/Art/"
ATLAS = "Assets/CodexArt/Animations/Hero_China_v01/Atlases/Hero_China_%s_v01.png"
GRID = 6

INK = (20, 10, 26)
WHITE = (255, 252, 236)
BAYER = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16.0 - 0.47

HOT = [(255, 214, 92), (255, 158, 48), (240, 84, 40), (205, 34, 46), (138, 18, 52), (74, 14, 52), (36, 12, 44), (20, 10, 32)]
DARK = [(255, 130, 44), (214, 50, 42), (150, 22, 50), (96, 14, 52), (56, 12, 48), (32, 11, 40), (20, 10, 32), (14, 8, 26)]

FONT = {
    "L": "X... X... X... X... X... X... XXXX", "U": "X...X X...X X...X X...X X...X X...X .XXX.",
    "C": ".XXXX X.... X.... X.... X.... X.... .XXXX", "K": "X...X X..X. X.X.. XX... X.X.. X..X. X...X",
    "Y": "X...X X...X .X.X. ..X.. ..X.. ..X.. ..X..", "R": "XXXX. X...X X...X XXXX. X.X.. X..X. X...X",
    "7": "XXXXX ....X ...X. ..X.. ..X.. ..X.. ..X..",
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



def glyph(letter):
    return np.array([[c == "X" for c in row] for row in FONT[letter].split(" ")])


def hero(pose, row, column, cell):
    """Resamples one atlas frame onto a clean pixel grid with a small palette."""
    atlas = read_png(ATLAS % pose)
    size = atlas.shape[1] // 4
    frame = atlas[row * size:(row + 1) * size, column * size:(column + 1) * size].astype(np.float32)
    opaque = frame[..., 3] > 170
    ys, xs = np.where(opaque)
    frame = frame[ys.min():ys.max() + 1, xs.min():xs.max() + 1]

    height = int(round(frame.shape[0] / cell))
    width = int(round(frame.shape[1] / cell))
    out = np.zeros((height, width, 4), np.float32)
    for y in range(height):
        y0, y1 = int(y * cell), max(int(y * cell) + 1, int((y + 1) * cell))
        for x in range(width):
            x0, x1 = int(x * cell), max(int(x * cell) + 1, int((x + 1) * cell))
            part = frame[y0:y1, x0:x1].reshape(-1, 4)
            solid = part[part[:, 3] > 170]
            if len(part) and len(solid) >= 0.5 * len(part):
                out[y, x, :3] = np.median(solid[:, :3], axis=0)
                out[y, x, 3] = 255

    mask = out[..., 3] > 0
    mask = ndimage.binary_opening(mask, np.ones((2, 2))) | (ndimage.binary_erosion(mask) & mask)
    labels, count = ndimage.label(mask)
    if count > 1:
        sizes = ndimage.sum(mask, labels, range(1, count + 1))
        mask = labels == 1 + int(np.argmax(sizes))
    out[~mask] = 0

    colors = out[mask][:, :3]
    centers, labels = kmeans2(colors, 22, seed=3, minit="++")
    out[..., :3][mask] = centers[labels]
    return out


def paste(canvas, sprite, x, y):
    height, width = sprite.shape[:2]
    canvas_height, canvas_width = canvas.shape[:2]
    x0, y0, x1, y1 = max(x, 0), max(y, 0), min(x + width, canvas_width), min(y + height, canvas_height)
    if x1 <= x0 or y1 <= y0:
        return
    part = sprite[y0 - y:y1 - y, x0 - x:x1 - x]
    solid = part[..., 3] > 127
    canvas[y0:y1, x0:x1][solid] = part[..., :3][solid]


def outlined(sprite, color=INK, thickness=1, second=None):
    """Pads a sprite and rings it with an outline, and optionally a second, outer one."""
    pad = thickness + (1 if second else 0) + 1
    grown = np.zeros((sprite.shape[0] + pad * 2, sprite.shape[1] + pad * 2, 4), np.float32)
    grown[pad:-pad, pad:-pad] = sprite
    mask = grown[..., 3] > 127
    ring = ndimage.binary_dilation(mask, ndimage.generate_binary_structure(2, 1), iterations=thickness)
    if second:
        outer = ndimage.binary_dilation(ring, ndimage.generate_binary_structure(2, 2))
        grown[outer & ~ring] = (*second, 255)
    grown[ring & ~mask] = (*color, 255)
    return grown


def rim_lit(sprite, side, color=(255, 226, 130), share=0.75):
    """Lights the edges that face the blast and shades the edges that do not."""
    lit = sprite.copy()
    mask = lit[..., 3] > 127
    height, width = mask.shape
    _, xs = np.mgrid[0:height, 0:width]
    far = np.clip((xs / width) if side > 0 else (1 - xs / width), 0, 1)
    lit[..., :3] *= (0.9 + 0.1 * far)[..., None]
    for depth, strength in ((1, share), (2, share * 0.45)):
        edge = mask & ~np.roll(mask, -side * depth, axis=1)
        lit[..., :3][edge] = lit[..., :3][edge] * (1 - strength) + np.array(color) * strength
    top = mask & ~np.roll(mask, 1, axis=0)
    lit[..., :3][top] = lit[..., :3][top] * (1 - share * 0.55) + np.array(color) * share * 0.55
    return lit


def enemy(name, angle, scale=2, flip=False):
    sprite = read_png(f"{ART}enemy/{name}.png").astype(np.float32)
    if flip:
        sprite = sprite[:, ::-1]
    if scale != 1:
        sprite = np.repeat(np.repeat(sprite, scale, 0), scale, 1)
    if angle:
        sprite = ndimage.rotate(sprite, angle, reshape=True, order=0, mode="constant")
    return sprite


def ramp(palette, share, bayer):
    index = np.clip(share * (len(palette) - 1) + bayer * 0.9, 0, len(palette) - 1)
    return np.array(palette, np.float32)[np.round(index).astype(int)]


def background(width, height, center, wedges=32):
    ys, xs = np.mgrid[0:height, 0:width]
    dx, dy = xs - center[0], ys - center[1]
    radius = np.hypot(dx, dy)
    angle = np.arctan2(dy, dx) / (2 * np.pi) + 0.5 + 0.03
    wedge = (angle * wedges).astype(int) % wedges
    bayer = BAYER[ys % 4, xs % 4]

    share = np.clip((radius - 30) / (0.62 * max(width, height)), 0, 1) ** 0.78
    share = np.clip(share + 0.75 * np.clip(1.0 - ys / (height * 0.3), 0, 1) ** 1.5, 0, 1)
    light = ramp(HOT, share, bayer)
    dark = ramp(DARK, share, bayer)
    canvas = np.where((wedge % 2 == 0)[..., None], light, dark)

    # Every seventh pair is a gold spoke: a roulette wheel seen as a burst of light.
    gold = (wedge % 8 == 0) & (radius > 20) & (ys > height * 0.26)
    gold_ramp = ramp([(255, 232, 130), (255, 196, 70), (240, 130, 40), (170, 70, 40), (90, 34, 44), (40, 16, 40)], share, bayer)
    canvas[gold] = gold_ramp[gold]
    return canvas


def star(width, height, center, radius, teeth, depth, seed, squash=0.92):
    """A jagged comic-book blast outline."""
    rng = np.random.default_rng(seed)
    ys, xs = np.mgrid[0:height, 0:width]
    dx, dy = xs - center[0], (ys - center[1]) / squash
    distance = np.hypot(dx, dy)
    angle = (np.arctan2(dy, dx) / (2 * np.pi) + 0.5) * teeth
    index = angle.astype(int) % teeth
    phase = angle - np.floor(angle)
    reach = 1.0 + rng.uniform(0.25, 1.0, teeth) * depth
    next_reach = np.roll(reach, -1)
    # Rises to a sharp point at the middle of each tooth.
    shape = 1.0 - np.abs(phase - 0.5) * 2.0
    outline = radius * (1.0 + (shape ** 1.6) * (reach[index] * 0.9 + next_reach[index] * 0.1 - 1.0 + depth * 0.25))
    return distance < outline


def blast(canvas, center):
    height, width = canvas.shape[:2]
    layers = (
        (54, 15, 0.55, 2, (120, 16, 48)),
        (50, 15, 0.5, 3, (224, 40, 40)),
        (43, 13, 0.46, 5, (255, 112, 34)),
        (35, 13, 0.42, 6, (255, 190, 60)),
        (27, 11, 0.36, 8, (255, 238, 150)),
        (18, 9, 0.3, 9, WHITE),
    )
    for radius, teeth, depth, seed, color in layers:
        canvas[star(width, height, center, radius, teeth, depth, seed)] = color


def sparks(canvas, center, count, inner, outer, seed):
    height, width = canvas.shape[:2]
    rng = np.random.default_rng(seed)
    colors = np.array([WHITE, (255, 226, 120), (255, 170, 60), (255, 110, 50)], np.float32)
    for _ in range(count):
        angle = rng.uniform(0, 2 * np.pi)
        start = rng.uniform(inner, outer)
        length = rng.uniform(2, 3 + start * 0.14)
        color = colors[rng.integers(0, 4)]
        for step in np.arange(0, length, 0.5):
            x = int(center[0] + np.cos(angle) * (start + step))
            y = int(center[1] + np.sin(angle) * (start + step))
            if 0 <= x < width and 0 <= y < height:
                canvas[y, x] = color


def block_text(letters, scale, gap):
    """Lines up big pixel letters. A letter of None leaves a hole for a die."""
    cell_w, cell_h = 5 * scale, 7 * scale
    mask = np.zeros((cell_h, (cell_w + gap) * len(letters) - gap), bool)
    for index, letter in enumerate(letters):
        if letter is not None:
            big = np.repeat(np.repeat(glyph(letter), scale, 0), scale, 1)
            mask[:, index * (cell_w + gap):index * (cell_w + gap) + cell_w] = big
    return mask


def shear(mask, slant, rise):
    """Italic slant plus an upward tilt, kept on the pixel grid."""
    height, width = mask.shape
    extra_x = int(abs(slant) * height) + 1
    extra_y = int(abs(rise) * width) + 1
    out = np.zeros((height + extra_y, width + extra_x), bool)
    ys, xs = np.where(mask)
    new_x = (xs + (height - 1 - ys) * slant).round().astype(int)
    new_y = (ys + (width - 1 - xs) * rise).round().astype(int)
    out[new_y, new_x] = True
    return ndimage.binary_closing(out, np.ones((2, 2))) | out


def logo_layer(canvas, mask, x, y, top, bottom, depth=3):
    """Stamps gold letters with a heavy 3D block behind them."""
    height, width = mask.shape
    canvas_height, canvas_width = canvas.shape[:2]
    pad = depth + 4
    field = np.zeros((height + pad * 2, width + pad * 2), bool)
    field[pad:pad + height, pad:pad + width] = mask

    block = np.zeros_like(field)
    for step in range(1, depth + 1):
        block |= np.roll(np.roll(field, step, axis=0), -step // 2, axis=1)

    outline = ndimage.binary_dilation(field | block, ndimage.generate_binary_structure(2, 2), iterations=2)

    def stamp(area, values):
        ys, xs = np.where(area)
        keep = (ys + y - pad >= 0) & (ys + y - pad < canvas_height) & (xs + x - pad >= 0) & (xs + x - pad < canvas_width)
        ys, xs = ys[keep], xs[keep]
        if np.ndim(values) == 1:
            canvas[ys + y - pad, xs + x - pad] = values
        else:
            canvas[ys + y - pad, xs + x - pad] = values[ys, xs]

    stamp(outline, np.array(INK, np.float32))

    rows = np.arange(field.shape[0])[..., None]
    share = np.clip((rows - pad) / height, 0, 1)
    side = np.array((176, 34, 40), np.float32) * (1 - share) + np.array((88, 14, 52), np.float32) * share
    stamp(block, np.broadcast_to(side[:, None, :], (*field.shape, 3)))

    gold = np.array(top, np.float32) * (1 - share) + np.array(bottom, np.float32) * share
    stamp(field, np.broadcast_to(gold[:, None, :], (*field.shape, 3)))

    # A hard shine along the top edge of every stroke and a band through the middle.
    shine = field & ~np.roll(field, 2, axis=0)
    stamp(shine, np.array((255, 252, 226), np.float32))
    edge = field & ~np.roll(field, -2, axis=0)
    stamp(edge, np.array((206, 84, 24), np.float32))


def die_sprite(size, face):
    """An ivory die with crimson pips, in the colours of the game's own dice."""
    die = np.zeros((size, size, 4), np.float32)
    die[:, :] = (255, 240, 208, 255)
    die[-max(2, size // 8):, :] = (206, 168, 128, 255)
    die[:, -max(1, size // 12):] = (206, 168, 128, 255)
    die[0, :2] = die[0, -2:] = die[1, 0] = die[1, -1] = 0
    die[-1, :2] = die[-1, -2:] = die[-2, 0] = die[-2, -1] = 0
    pip = max(2, size // 5)
    low, mid, high = size // 5, (size - pip) // 2, size - size // 5 - pip
    spots = {
        1: [(mid, mid)], 2: [(low, low), (high, high)], 3: [(low, low), (mid, mid), (high, high)],
        4: [(low, low), (low, high), (high, low), (high, high)],
        5: [(low, low), (low, high), (mid, mid), (high, low), (high, high)],
        6: [(low, low), (low, high), (mid, low), (mid, high), (high, low), (high, high)],
    }[face]
    for y, x in spots:
        die[y:y + pip, x:x + pip] = (150, 20, 50, 255)
        die[y, x] = die[y, x + pip - 1] = die[y + pip - 1, x] = die[y + pip - 1, x + pip - 1] = (196, 90, 90, 255)
    return die


def spun(sprite, angle):
    return ndimage.rotate(sprite, angle, reshape=True, order=0, mode="constant")


def streak(canvas, start, end, thickness, color):
    length = int(np.hypot(end[0] - start[0], end[1] - start[1]))
    height, width = canvas.shape[:2]
    for step in range(length):
        share = step / max(1, length)
        half = max(0, int(round(thickness * share)))
        x = int(start[0] + (end[0] - start[0]) * share)
        y = int(start[1] + (end[1] - start[1]) * share)
        canvas[max(0, y - half):min(height, y + half + 1), max(0, x):min(width, x + 1)] = color


def cover(width, height, grid, layout):
    center = layout["blast"]
    canvas = background(width, height, center)
    blast(canvas, center)
    sparks(canvas, center, 150, 40, 130, 11)

    for name, x, y, angle, flip in layout["enemies"]:
        sprite = outlined(enemy(name, angle, flip=flip), INK, 1, (255, 232, 170))
        paste(canvas, sprite, x, y)

    # The giant lucky number at the heart of the blast.
    number = shear(np.repeat(np.repeat(glyph("7"), 8, 0), 8, 1), 0.2, 0.0)
    logo_layer(canvas, number, center[0] - number.shape[1] // 2, center[1] - number.shape[0] // 2,
               (255, 255, 255), (255, 214, 70), 5)

    body = hero(*layout["pose"], layout["cell"])
    body[..., :3] = np.clip(body[..., :3] * layout.get("gain", 1.12) + 6, 0, 255)
    body = outlined(rim_lit(body, 1), INK, 1)
    bx, by = layout["hero"]
    silhouette = np.zeros((height, width), bool)
    y0, y1 = max(by, 0), min(by + body.shape[0], height)
    x0, x1 = max(bx, 0), min(bx + body.shape[1], width)
    silhouette[y0:y1, x0:x1] = body[y0 - by:y1 - by, x0 - bx:x1 - bx, 3] > 127
    halo = ndimage.binary_dilation(silhouette, ndimage.generate_binary_structure(2, 2), iterations=1) & ~silhouette
    ys, xs = np.mgrid[0:height, 0:width]
    near = np.clip(1.0 - np.hypot(xs - center[0], ys - center[1]) / (width * 0.62), 0, 1)[..., None] ** 0.8
    tone = np.array((150, 30, 56), np.float32) * (1 - near) + np.array((255, 196, 90), np.float32) * near
    canvas[halo] = tone[halo]
    paste(canvas, body, bx, by)

    hand = layout["hand"]
    for x, y, face, size, angle in layout["shrapnel"]:
        sprite = outlined(spun(die_sprite(size, face), angle), INK, 1)
        paste(canvas, sprite, x, y)

    for index, (share, face, size, angle) in enumerate(layout["dice"]):
        x = int(hand[0] + (center[0] - hand[0]) * share)
        y = int(hand[1] + (center[1] - hand[1]) * share)
        tail = (x - 26 * (center[0] - hand[0]) / np.hypot(center[0] - hand[0], center[1] - hand[1]),
                y - 26 * (center[1] - hand[1]) / np.hypot(center[0] - hand[0], center[1] - hand[1]))
        streak(canvas, tail, (x, y), size // 3, (255, 214, 100))
        sprite = outlined(spun(die_sprite(size, face), angle), INK, 1)
        paste(canvas, sprite, x - sprite.shape[1] // 2, y - sprite.shape[0] // 2)

    scale, gap, space, slant = layout["title"]
    tx, ty = layout["title_at"]
    letters = list("LUCKY") + [" "] + ["R", None, "L", "L"]
    die_size, die_angle = layout["title_die"]
    die = outlined(spun(die_sprite(die_size, 5), die_angle), INK, 2)
    widths = [space if l == " " else die.shape[1] - 5 if l is None else glyph(l).shape[1] * scale for l in letters]
    mask = np.zeros((7 * scale, sum(widths) + gap * len(letters)), bool)
    x = 0
    die_x = 0
    for letter, letter_width in zip(letters, widths):
        if letter is None:
            die_x = x
        elif letter != " ":
            mask[:, x:x + letter_width] = np.repeat(np.repeat(glyph(letter), scale, 0), scale, 1)
        x += letter_width + gap
    sheared = shear(mask, slant, 0.0)
    logo_layer(canvas, sheared, tx, ty, (255, 246, 170), (255, 150, 28))
    paste(canvas, die, tx + die_x - 3 + int(slant * 7 * scale / 2),
          ty + (7 * scale - die.shape[0]) // 2 + 1)

    picture = np.repeat(np.repeat(np.clip(canvas, 0, 255).astype(np.uint8), grid, 0), grid, 1)
    return picture


LAYOUTS = {
    "cover": dict(
        size=(1260, 1000), blast=(152, 108), pose=("sprint", 0, 3), hero=(-3, 62), cell=3.45, hand=(84, 82),
        title=(4, 2, 5, 0.14), title_at=(1, 5), title_die=(26, -12),
        dice=[(0.42, 6, 16, 24)],
        shrapnel=[(92, 42, 3, 13, -30), (192, 150, 2, 12, 40)],
        enemies=[("china_chaser_0", 170, 42, 28, False), ("vegas_special_0", 158, 122, -18, False),
                 ("japan_chaser_0", 102, 130, 170, False), ("malaysia_chaser_0", 120, 37, -38, True)],
    ),
    "wide": dict(
        size=(1920, 1080), blast=(226, 112), pose=("sprint", 0, 3), hero=(28, 62), cell=3.45, hand=(115, 82),
        title=(4, 2, 5, 0.14), title_at=(56, 6), title_die=(26, -12),
        dice=[(0.45, 6, 16, 24)],
        shrapnel=[(150, 56, 3, 13, -30), (284, 150, 2, 12, 40)],
        enemies=[("china_chaser_0", 268, 44, 28, False), ("vegas_special_0", 236, 134, -18, False),
                 ("japan_chaser_0", 140, 134, 170, False), ("malaysia_chaser_0", 186, 46, -38, True),
                 ("india_chaser_0", 20, 30, 16, False)],
    ),
}


def main():
    layout = LAYOUTS["wide" if "--wide" in sys.argv else "cover"]
    width, height = layout["size"]
    cells_wide, cells_high = int(np.ceil(width / GRID)), int(np.ceil(height / GRID))
    write_png(sys.argv[1], cover(cells_wide, cells_high, GRID, layout)[:height, :width])


if __name__ == "__main__":
    main()
