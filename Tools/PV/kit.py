"""Layer cache, multiplane compositor and frame finishing for the PV."""
import os

import numpy as np

from core import F32, H, S, W, clamp01, lerp, noise, smooth

CACHE = os.environ.get("PV_CACHE") or os.path.join(os.path.dirname(os.path.abspath(__file__)), "_cache_%g" % S)
_loaded = {}


def save(name, arr):
    os.makedirs(CACHE, exist_ok=True)
    np.save(os.path.join(CACHE, name + ".npy"), np.asarray(arr, F32))


def has(name):
    return os.path.exists(os.path.join(CACHE, name + ".npy"))


def load(name):
    if name not in _loaded:
        _loaded[name] = np.load(os.path.join(CACHE, name + ".npy"), mmap_mode="r")
    return _loaded[name]


def _axis(n_out, centre, zoom, size, wrap):
    c = centre + (np.arange(n_out, dtype=np.float64) + 0.5 - n_out * 0.5) / zoom - 0.5
    i0 = np.floor(c).astype(np.int64)
    f = (c - i0).astype(F32)
    if wrap:
        return i0 % size, (i0 + 1) % size, f
    return np.clip(i0, 0, size - 1), np.clip(i0 + 1, 0, size - 1), f


def sample(L, cx, cy, zoom=1.0, wrap=False):
    """Read the W x H window of a layer centred on layer pixel (cx, cy)."""
    h, w = L.shape[:2]
    x0, x1, fx = _axis(W, cx, zoom, w, wrap)
    y0, y1, fy = _axis(H, cy, zoom, h, False)
    ymin, ymax = int(y0.min()), int(y1.max()) + 1
    sub = np.asarray(L[ymin:ymax])
    y0 = y0 - ymin
    y1 = y1 - ymin
    fx = fx[None, :, None]
    fy = fy[:, None, None]
    top = sub[y0]
    bot = sub[y1]
    a = top[:, x0] * (1 - fx) + top[:, x1] * fx
    b = bot[:, x0] * (1 - fx) + bot[:, x1] * fx
    return a * (1 - fy) + b * fy


class Frame:
    def __init__(self, bg=None):
        self.img = np.zeros((H, W, 3), F32) if bg is None else np.array(bg, F32)

    def layer(self, name, cx, cy, zoom=1.0, alpha=1.0, wrap=False, tint=None):
        L = load(name) if isinstance(name, str) else name
        s = sample(L, cx, cy, zoom, wrap)
        if s.shape[2] == 3:
            self.img = s * alpha + self.img * (1 - alpha)
            return
        c, a = s[..., :3], s[..., 3:4]
        if tint is not None:
            c = c * np.asarray(tint, F32)
        self.img = c * alpha + self.img * (1 - a * alpha)

    def rgba(self, rgba, x, y, alpha=1.0):
        """Place a premultiplied sprite with its top-left at integer x, y."""
        h, w = rgba.shape[:2]
        x, y = int(round(x)), int(round(y))
        ax, ay, bx, by = max(x, 0), max(y, 0), min(x + w, W), min(y + h, H)
        if ax >= bx or ay >= by:
            return
        sp = np.asarray(rgba[ay - y:by - y, ax - x:bx - x])
        self.img[ay:by, ax:bx] = sp[..., :3] * alpha + self.img[ay:by, ax:bx] * (1 - sp[..., 3:4] * alpha)

    def add(self, rgb, amount=1.0):
        """Screen-like light."""
        self.img = 1 - (1 - np.clip(self.img, 0, 1)) * (1 - np.clip(rgb * amount, 0, 1))

    def mul(self, c, amount=1.0):
        self.img = self.img * lerp(1.0, np.asarray(c, F32), amount)

    def grade(self, gain=(1, 1, 1), lift=(0, 0, 0), sat=1.0):
        g = self.img.mean(-1, keepdims=True)
        self.img = (g + (self.img - g) * sat) * np.asarray(gain, F32) + np.asarray(lift, F32)

    def fade(self, c, amount):
        self.img = self.img * (1 - amount) + np.asarray(c, F32) * amount


_paper = None
_vig = None


def finish(img, f):
    """Paper tooth, grain and a gentle vignette: the same treatment on every frame."""
    global _paper, _vig
    if _paper is None:
        _paper = (noise(H, W, scale=5.0 * max(S, 0.5), beta=0.9, seed=99) * 0.011
                  + noise(H, W, scale=60 * S, beta=1.6, seed=98) * 0.007)[..., None]
        yy, xx = np.mgrid[0:H, 0:W].astype(F32)
        d = np.hypot((xx - W / 2) / (W / 2), (yy - H / 2) / (H / 2))
        _vig = (1 - 0.13 * smooth(0.55, 1.45, d) ** 1.4)[..., None]
    rng = np.random.default_rng(f + 1234)
    g = rng.normal(0, 0.0052, (H // 2 + 1, W // 2 + 1)).astype(F32)
    g = np.repeat(np.repeat(g, 2, 0), 2, 1)[:H, :W, None]
    out = img * _vig * (1 + _paper) + g
    return np.clip(out, 0, 1)


def soft_sprite(h, w, fn):
    """Evaluate fn(xx, yy) on a pixel grid. Small helper for glow sprites."""
    yy, xx = np.mgrid[0:h, 0:w].astype(F32)
    return fn(xx, yy)


def glow_disc(radius):
    n = int(radius * 2.4) | 1
    c = n // 2
    yy, xx = np.mgrid[0:n, 0:n].astype(F32)
    d = np.hypot(xx - c, yy - c) / radius
    return clamp01(1 - d) ** 2.2


def add_points(img, xs, ys, sprite, col, amounts):
    """Additive stamps at many points. sprite: 2-D falloff. col: rgb."""
    n = sprite.shape[0]
    half = n // 2
    col = np.asarray(col, F32)
    for x, y, a in zip(xs, ys, amounts):
        x0, y0 = int(x) - half, int(y) - half
        ax, ay, bx, by = max(x0, 0), max(y0, 0), min(x0 + n, W), min(y0 + n, H)
        if ax >= bx or ay >= by:
            continue
        m = sprite[ay - y0:by - y0, ax - x0:bx - x0, None] * float(a)
        img[ay:by, ax:bx] = 1 - (1 - img[ay:by, ax:bx]) * (1 - m * col)
    return img
