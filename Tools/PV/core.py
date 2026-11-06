"""Painting toolkit for the Lucky Roll PV: noise, polygons, gouache strokes, volumetric puffs.

Everything is plain numpy/scipy. Coordinates passed to the drawing helpers are in pixels of
the array they draw on; scene code multiplies design units (1920 x 1080) by S.
"""
import os
import struct
import zlib

import numpy as np
from scipy import ndimage as ndi
from scipy.special import ndtr

S = float(os.environ.get("PV_SCALE", "1"))
W, H = int(round(1920 * S)) & ~1, int(round(1080 * S)) & ~1
F32 = np.float32


# ------------------------------------------------------------------ small maths
def lerp(a, b, t):
    return a + (b - a) * t


def clamp01(x):
    return np.clip(x, 0.0, 1.0)


def smooth(lo, hi, x):
    t = clamp01((x - lo) / (hi - lo))
    return t * t * (3 - 2 * t)


def ease(t):
    t = np.clip(t, 0, 1)
    return t * t * t * (t * (6 * t - 15) + 10)


def hexc(s):
    s = s.lstrip("#")
    return np.array([int(s[i:i + 2], 16) / 255.0 for i in (0, 2, 4)], F32)


def ramp(v, stops):
    """Colour ramp. stops = [(pos, '#hex'), ...]"""
    pos = [p for p, _ in stops]
    cols = np.stack([hexc(c) if isinstance(c, str) else np.asarray(c, F32) for _, c in stops])
    out = np.stack([np.interp(v, pos, cols[:, i]) for i in range(3)], -1)
    return out.astype(F32)


def desat_mix(rgb, target, t):
    """Aerial perspective: pull colours toward the air colour."""
    if np.ndim(t) == 2:
        t = t[..., None]
    return rgb * (1 - t) + np.asarray(target, F32) * t


# ------------------------------------------------------------------ noise
def noise(h, w, scale=120.0, beta=2.2, sx=1.0, sy=1.0, seed=0):
    """Tileable fractal noise, zero mean and unit variance.

    scale is the largest feature in pixels. sx < sy gives streaks along x, sx > sy along y.
    """
    rng = np.random.default_rng(seed)
    # A large sy damps x frequencies, so sx < sy stretches features along x.
    fy = np.fft.fftfreq(h)[:, None] * sx
    fx = np.fft.rfftfreq(w)[None, :] * sy
    f2 = fx * fx + fy * fy
    amp = 1.0 / (f2 + (1.0 / scale) ** 2) ** (beta / 2.0)
    amp[0, 0] = 0
    ph = rng.normal(size=(h, w // 2 + 1)) + 1j * rng.normal(size=(h, w // 2 + 1))
    out = np.fft.irfft2(amp * ph, s=(h, w))
    out = (out - out.mean()) / (out.std() + 1e-9)
    return out.astype(F32)


def u(z):
    """Map unit-variance noise to a uniform 0..1 range."""
    return ndtr(z).astype(F32)


def noise1(n, scale=80.0, seed=0, beta=2.0):
    rng = np.random.default_rng(seed)
    f = np.fft.rfftfreq(n)
    amp = 1.0 / (f * f + (1.0 / scale) ** 2) ** (beta / 2.0)
    amp[0] = 0
    ph = rng.normal(size=f.size) + 1j * rng.normal(size=f.size)
    z = np.fft.irfft(amp * ph, n)
    return (z / (z.std() + 1e-9)).astype(F32)


# ------------------------------------------------------------------ paths and polygons
def spline(pts, n=10, closed=False):
    p = np.asarray(pts, np.float64)
    if len(p) < 3:
        return p
    if closed:
        q = np.vstack([p[-1], p, p[0], p[1]])
    else:
        q = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    t = np.linspace(0, 1, n, endpoint=False)[None, :, None]
    a, b, c, d = q[:-3, None], q[1:-2, None], q[2:-1, None], q[3:, None]
    out = 0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3)
    out = out.reshape(-1, 2)
    return out if closed else np.vstack([out, p[-1]])


def poly_mask(h, w, pts, ss=4):
    """Anti-aliased coverage of a polygon on an h x w grid (non-zero fill)."""
    P = np.asarray(pts, np.float64)
    x1, y1 = P[:, 0], P[:, 1] * ss
    x2, y2 = np.roll(x1, -1), np.roll(y1, -1)
    lo = np.clip(np.ceil(np.minimum(y1, y2) - 0.5), 0, h * ss).astype(np.int64)
    hi = np.clip(np.ceil(np.maximum(y1, y2) - 0.5), 0, h * ss).astype(np.int64)
    cnt = hi - lo
    keep = cnt > 0
    if not keep.any():
        return np.zeros((h, w), F32)
    x1, y1, x2, y2, lo, cnt = x1[keep], y1[keep], x2[keep], y2[keep], lo[keep], cnt[keep]
    idx = np.repeat(np.arange(cnt.size), cnt)
    start = np.cumsum(cnt) - cnt
    rows = lo[idx] + (np.arange(cnt.sum()) - start[idx])
    tt = (rows + 0.5 - y1[idx]) / (y2 - y1)[idx]
    xc = np.clip(x1[idx] + tt * (x2 - x1)[idx], 0, w)
    d = np.sign(y2 - y1)[idx]
    xi = xc.astype(np.int64)
    fx = xc - xi
    n = h * ss * (w + 2)
    flat = rows * (w + 2) + xi
    D = np.bincount(flat, d * (1 - fx), n) + np.bincount(flat + 1, d * fx, n)
    C = np.cumsum(D.reshape(h * ss, w + 2), axis=1)[:, :w]
    return np.clip(np.abs(C), 0, 1).reshape(h, ss, w).mean(1).astype(F32)


def stroke_poly(pts, width, taper=(0.0, 0.0)):
    """Polygon around a polyline. width may be scalar or per-point; taper shortens the ends."""
    p = np.asarray(pts, np.float64)
    if len(p) < 7 and (taper[0] > 0 or taper[1] > 0) and np.ndim(width) == 0:
        # a taper needs interior points, or a short line collapses to nothing
        q = np.linspace(0, len(p) - 1, 9)
        p = np.stack([np.interp(q, np.arange(len(p)), p[:, 0]), np.interp(q, np.arange(len(p)), p[:, 1])], 1)
    n = len(p)
    d = np.gradient(p, axis=0)
    d /= np.hypot(d[:, 0], d[:, 1])[:, None] + 1e-9
    nrm = np.stack([-d[:, 1], d[:, 0]], 1)
    t = np.linspace(0, 1, n)
    wd = np.broadcast_to(np.asarray(width, np.float64), (n,)).copy()
    if taper[0] > 0:
        wd *= np.minimum(1, t / taper[0]) ** 0.7
    if taper[1] > 0:
        wd *= np.minimum(1, (1 - t) / taper[1]) ** 0.7
    a = p + nrm * wd[:, None] * 0.5
    b = p - nrm * wd[:, None] * 0.5
    return np.vstack([a, b[::-1]])


class Cv:
    """A straight-alpha painting surface used while building a layer's target picture."""

    def __init__(self, h, w):
        self.h, self.w = h, w
        self.rgb = np.zeros((h, w, 3), F32)
        self.a = np.zeros((h, w), F32)

    def blend(self, x0, y0, mask, col):
        """Composite mask/colour with its top-left at x0,y0."""
        mh, mw = mask.shape
        ax, ay = max(x0, 0), max(y0, 0)
        bx, by = min(x0 + mw, self.w), min(y0 + mh, self.h)
        if ax >= bx or ay >= by:
            return
        m = mask[ay - y0:by - y0, ax - x0:bx - x0]
        c = np.asarray(col, F32)
        if c.ndim == 3:
            c = c[ay - y0:by - y0, ax - x0:bx - x0]
        else:
            c = c[None, None, :]
        sa = self.a[ay:by, ax:bx]
        oa = m + sa * (1 - m)
        k = (m / np.maximum(oa, 1e-5))[..., None]
        self.rgb[ay:by, ax:bx] = self.rgb[ay:by, ax:bx] * (1 - k) + c * k
        self.a[ay:by, ax:bx] = oa

    def poly(self, pts, col, alpha=1.0, grow=2):
        p = np.asarray(pts, np.float64)
        x0 = int(np.floor(p[:, 0].min())) - grow
        y0 = int(np.floor(p[:, 1].min())) - grow
        x1 = int(np.ceil(p[:, 0].max())) + grow
        y1 = int(np.ceil(p[:, 1].max())) + grow
        x0c, y0c, x1c, y1c = max(x0, 0), max(y0, 0), min(x1, self.w), min(y1, self.h)
        if x0c >= x1c or y0c >= y1c:
            return None
        m = poly_mask(y1c - y0c, x1c - x0c, p - [x0c, y0c]) * alpha
        self.blend(x0c, y0c, m, col if np.ndim(col) == 1 else np.asarray(col)[y0c:y1c, x0c:x1c])
        return m

    def line(self, pts, width, col, alpha=1.0, taper=(0.1, 0.1)):
        return self.poly(stroke_poly(pts, width, taper), col, alpha)

    def disc(self, x, y, r, col, alpha=1.0, soft=1.0):
        x0, y0 = int(x - r - soft - 2), int(y - r - soft - 2)
        n = int(2 * (r + soft + 3))
        yy, xx = np.mgrid[y0:y0 + n, x0:x0 + n].astype(F32)
        d = np.hypot(xx - x, yy - y)
        self.blend(x0, y0, smooth(r + soft * 0.5, r - soft * 0.5, d) * alpha, col)


# ------------------------------------------------------------------ gouache strokes
_atlas_cache = {}


def brush_atlas(r, aspect, K=12, V=3, seed=7):
    key = (round(r, 2), round(aspect, 2), K, V)
    if key in _atlas_cache:
        return _atlas_cache[key]
    rng = np.random.default_rng(seed)
    half = int(np.ceil(max(r * aspect, r) * 1.2)) + 2
    P = 2 * half + 1
    yy, xx = np.mgrid[-half:half + 1, -half:half + 1].astype(F32)
    atlas = np.zeros((K, V, P, P), F32)
    for v in range(V):
        wob = noise(P, P, scale=max(3.0, r * 0.9), beta=2.0, seed=int(rng.integers(1 << 30)))
        streak = noise(P, P, scale=P * 2.0, beta=1.4, sx=0.08, sy=1.0, seed=int(rng.integers(1 << 30)))
        for k in range(K):
            th = np.pi * k / K
            c, s = np.cos(th), np.sin(th)
            uu = xx * c + yy * s
            vv = -xx * s + yy * c
            e = 1 - np.abs(uu / (r * aspect)) ** 2.6 - np.abs(vv / r) ** 2.2
            m = smooth(-0.05, 0.32, e + 0.22 * wob)
            # bristle streaks follow the stroke
            br = ndi.rotate(streak, np.degrees(-th), reshape=False, order=1, mode="wrap")
            atlas[k, v] = m * clamp01(0.86 + 0.16 * br)
    _atlas_cache[key] = atlas
    return atlas


def structure_flow(rgb, sigma=5.0, default=0.0, weight=1.0):
    """Stroke angle field that runs along edges and falls back to `default` in flat areas."""
    g = rgb.mean(-1)
    gx = ndi.sobel(g, axis=1, output=F32)
    gy = ndi.sobel(g, axis=0, output=F32)
    jxx = ndi.gaussian_filter(gx * gx, sigma)
    jyy = ndi.gaussian_filter(gy * gy, sigma)
    jxy = ndi.gaussian_filter(gx * gy, sigma)
    # double-angle vector of the edge direction
    a2x, a2y = -(jxx - jyy), -2 * jxy
    mag = np.hypot(a2x, a2y)
    conf = clamp01(mag / (mag.mean() * 2.0 + 1e-6)) * weight
    d = np.asarray(default, F32)
    dx, dy = np.cos(2 * d), np.sin(2 * d)
    vx = a2x / (mag + 1e-6) * conf + dx * (1 - conf)
    vy = a2y / (mag + 1e-6) * conf + dy * (1 - conf)
    return (0.5 * np.arctan2(vy, vx)).astype(F32)


def painterly(rgb, alpha, passes, flow=None, seed=1, overflow=2.5, under_sigma=3.0, detail=0.0):
    """Repaint a target picture with gouache strokes. Returns premultiplied RGBA.

    passes: list of dicts r, aspect, spacing, opacity, jitter, err (error threshold).
    """
    h, w = alpha.shape
    rng = np.random.default_rng(seed)
    big = max(int(np.ceil(max(p["r"] * p.get("aspect", 2.2), p["r"]) * 1.2)) + 3 for p in passes)
    pad = big + 2
    canvas = np.zeros((h + 2 * pad, w + 2 * pad, 4), F32)
    a0 = ndi.gaussian_filter(alpha, under_sigma)
    keep_under = smooth(0.55, 0.98, a0)
    under = np.stack([ndi.gaussian_filter(rgb[..., i], under_sigma) for i in range(3)], -1)
    canvas[pad:pad + h, pad:pad + w, :3] = under * keep_under[..., None]
    canvas[pad:pad + h, pad:pad + w, 3] = keep_under
    if flow is None:
        flow = structure_flow(rgb)
    pig = noise(h, w, scale=90.0, beta=2.0, seed=seed + 11) * 0.5 + noise(h, w, scale=14.0, beta=1.8, seed=seed + 12) * 0.5

    for pi, p in enumerate(passes):
        r = p["r"]
        asp = p.get("aspect", 2.2)
        sp = p["spacing"]
        op = p.get("opacity", 0.9)
        jit = p.get("jitter", 0.03)
        thr = p.get("err", 0.0)
        K, V = 12, 3
        atlas = brush_atlas(r, asp, K, V)
        half = atlas.shape[-1] // 2
        gh, gw = int(h / sp) + 1, int(w / sp) + 1
        jj, ii = np.mgrid[0:gh, 0:gw]
        px_ = np.clip((ii + rng.random(ii.shape)) * sp, 0, w - 1)
        py_ = np.clip((jj + rng.random(jj.shape)) * sp, 0, h - 1)
        xi, yi = px_.astype(np.int64), py_.astype(np.int64)
        sigma = max(r * 0.35, 0.6)
        tgt = np.stack([ndi.gaussian_filter(rgb[..., i], sigma) for i in range(3)], -1)
        ta = alpha if sigma < 1.2 else ndi.gaussian_filter(alpha, sigma * 0.5)
        ok = ta[yi, xi] > 0.42
        if thr > 0:
            cur = canvas[pad:pad + h, pad:pad + w]
            cura = cur[..., 3:4]
            curc = cur[..., :3] / np.maximum(cura, 1e-3)
            err = np.abs(curc - tgt).sum(-1)
            err = ndi.maximum_filter(err, int(max(3, r)))
            ok &= (err[yi, xi] > thr) | (cura[yi, xi, 0] < 0.6)
        m = int(np.ceil(2 * half / sp)) + 1
        group = (jj % m) * m + (ii % m)
        order = rng.permutation(m * m)
        dy, dx = np.mgrid[-half:half + 1, -half:half + 1]
        for g in order:
            sel = ok & (group == g)
            if not sel.any():
                continue
            xs, ys = xi[sel], yi[sel]
            n = xs.size
            ang = flow[ys, xs] + rng.normal(size=n) * p.get("wander", 0.18)
            k = np.round(ang / np.pi * K).astype(np.int64) % K
            v = rng.integers(0, V, n)
            al = atlas[k, v] * (op * rng.uniform(0.75, 1.0, n))[:, None, None].astype(F32)
            cc = tgt[ys, xs]
            shift = (rng.normal(size=n) * jit + pig[ys, xs] * jit * 0.9)[:, None].astype(F32)
            chroma = (rng.normal(size=(n, 3)) * jit * 0.35).astype(F32)
            cc = np.clip(cc * (1 + shift) + chroma, 0, 1)
            src = np.concatenate([cc, np.ones((n, 1), F32)], 1)[:, None, None, :]
            Y = (ys + pad)[:, None, None] + dy[None]
            X = (xs + pad)[:, None, None] + dx[None]
            dst = canvas[Y, X]
            canvas[Y, X] = dst + (src - dst) * al[..., None]
    out = canvas[pad:pad + h, pad:pad + w]
    if overflow > 0:
        lim = smooth(0.02, 0.5, ndi.gaussian_filter(alpha, overflow))
        out = out * lim[..., None]
    if detail > 0:
        a = alpha[..., None] * detail
        src = np.concatenate([rgb * alpha[..., None], alpha[..., None]], -1)
        out = out * (1 - a) + src * a
    return out.astype(F32)


# ------------------------------------------------------------------ volumetric puffs
def render_puffs(h, w, puffs, warp=None, x0=0, y0=0):
    """Sphere-union render. puffs: iterable of (x, y, r). Returns mask, nx, ny, nz, z, depth-cue."""
    z = np.full((h, w), -1e9, F32)
    nx = np.zeros((h, w), F32)
    ny = np.zeros((h, w), F32)
    nz = np.ones((h, w), F32)
    yy, xx = np.mgrid[y0:y0 + h, x0:x0 + w].astype(F32)
    if warp is not None:
        xx = xx + warp[0]
        yy = yy + warp[1]
    for (px, py, r) in puffs:
        ax, bx = int(max(px - r * 1.5 - x0, 0)), int(min(px + r * 1.5 + 1 - x0, w))
        ay, by = int(max(py - r * 1.5 - y0, 0)), int(min(py + r * 1.5 + 1 - y0, h))
        if ax >= bx or ay >= by:
            continue
        dx = (xx[ay:by, ax:bx] - px) / r
        dy = (yy[ay:by, ax:bx] - py) / r
        d2 = dx * dx + dy * dy
        ins = d2 < 1
        zz = np.sqrt(np.maximum(1 - d2, 0)) * r + r * 0.6
        better = ins & (zz > z[ay:by, ax:bx])
        z[ay:by, ax:bx][better] = zz[better]
        nx[ay:by, ax:bx][better] = dx[better]
        ny[ay:by, ax:bx][better] = dy[better]
        nz[ay:by, ax:bx][better] = np.sqrt(np.maximum(1 - d2[better], 0))
    mask = (z > -1e8).astype(F32)
    return mask, nx, ny, nz, np.where(z > -1e8, z, 0)


def shade_puffs(nx, ny, nz, light=(-0.55, -0.72, 0.42)):
    L = np.array(light, F32)
    L = L / np.linalg.norm(L)
    return clamp01((nx * L[0] + ny * L[1] + nz * L[2]) * 0.5 + 0.5)


def crevice(z, mask, sigma):
    """Soft occlusion in the folds between puffs. 0 = open, 1 = deep."""
    zb = ndi.gaussian_filter(z * mask, sigma) / np.maximum(ndi.gaussian_filter(mask, sigma), 1e-3)
    return clamp01((zb - z) / (sigma * 1.2)) * mask


# ------------------------------------------------------------------ IO helpers
def save_png(path, rgb):
    a = np.clip(rgb, 0, 1)
    a = (a * 255 + 0.5).astype(np.uint8)
    h, w = a.shape[:2]
    raw = b"".join(b"\x00" + a[y].tobytes() for y in range(h))

    def chunk(t, d):
        return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xFFFFFFFF)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(raw, 6)) + chunk(b"IEND", b"")
    with open(path, "wb") as f:
        f.write(png)


def over_flat(rgba, bg):
    return rgba[..., :3] + bg * (1 - rgba[..., 3:4])
