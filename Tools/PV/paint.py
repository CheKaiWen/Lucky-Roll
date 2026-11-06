"""Reusable landscape painters built on core.py: skies, cumulus, hills, trees, fields, grass."""
import numpy as np
from scipy import ndimage as ndi

from core import (F32, S, Cv, brush_atlas, clamp01, crevice, hexc, lerp, noise, noise1, painterly, poly_mask,
                  ramp, render_puffs, shade_puffs, smooth, spline, structure_flow, stroke_poly, u)

GREEN_SUN = [(0.0, "#0e3b3a"), (0.22, "#14504a"), (0.42, "#2a7a4c"), (0.62, "#5aa548"), (0.8, "#a3cc55"), (1.0, "#e4ec84")]
GREEN_DUSK = [(0.0, "#16203f"), (0.25, "#1f3a4a"), (0.45, "#2f5a4a"), (0.65, "#7d8a4a"), (0.85, "#e0a55a"), (1.0, "#ffd98a")]
CLOUD_DAY = [(0.0, "#6f8fc8"), (0.28, "#93b1dd"), (0.5, "#c9d7ea"), (0.68, "#f3efe6"), (0.85, "#fffaf0"), (1.0, "#ffffff")]
CLOUD_DUSK = [(0.0, "#5a4f8e"), (0.3, "#8a6aa8"), (0.5, "#d98c92"), (0.7, "#f8b47c"), (0.88, "#ffdca0"), (1.0, "#fff3d0")]


def sky(h, w, stops, seed=1, wash=0.018, tilt=0.03):
    yy, xx = np.mgrid[0:h, 0:w].astype(F32)
    n = noise(h, w, scale=h * 0.9, beta=2.4, sx=0.5, sy=1.5, seed=seed)
    v = yy / h + n * 0.018 + (xx / w - 0.5) * tilt
    c = ramp(v, stops)
    streak = noise(h, w, scale=320 * S, beta=1.7, sx=0.28, sy=1.8, seed=seed + 1)
    fine = noise(h, w, scale=26 * S, beta=1.4, sx=0.4, sy=1.4, seed=seed + 2)
    sh = (streak * wash + fine * wash * 0.45)[..., None]
    return np.clip(c * (1 + sh) + np.array([0.3, 0.0, -0.3], F32) * sh, 0, 1)


def cumulus_puffs(cx, base, width, height, rng, lump=0.17):
    """Column-built cumulus: a broad body with rounded towers and cauliflower tops."""
    puffs = []
    unit = min(height * lump, 92 * S)
    lump = unit / height
    n = max(5, int(width / (unit * 1.15)))
    env = noise1(256, scale=40, seed=int(rng.integers(1 << 30)))
    for i in range(n):
        t = (i + rng.random()) / n
        x = cx + (t - 0.5) * width
        e = np.sin(np.pi * t) ** 0.65 * (0.62 + 0.3 * np.clip(env[int(t * 255)], -1.2, 1.4))
        top = height * max(0.14, e)
        y = 0.0
        while y < top:
            k = y / max(top, 1)
            r = height * lerp(lump * 1.2, lump * 0.62, k) * rng.uniform(0.75, 1.25)
            puffs.append((x + rng.normal() * r * 0.75, base - y - r * 0.3, r))
            y += r * 0.72
        # cauliflower tops
        for _ in range(rng.integers(3, 7)):
            r = height * lump * rng.uniform(0.22, 0.48)
            a = rng.uniform(-np.pi, 0)
            puffs.append((x + np.cos(a) * height * lump * rng.uniform(0.3, 1.2), base - top + np.sin(a) * height * lump * 0.9, r))
    return puffs


def cloud_target(h, w, clouds, stops, seed=5, light=(-0.55, -0.72, 0.42)):
    """Paint several cumulus clouds, far to near. Returns rgb, alpha, stroke flow."""
    rng = np.random.default_rng(seed)
    cv = Cv(h, w)
    flow = np.zeros((h, w), F32)
    wx = noise(h, w, scale=70 * S, beta=2.0, seed=seed + 1) * 11 * S + noise(h, w, scale=13 * S, beta=1.6, seed=seed + 2) * 3.2 * S
    wy = noise(h, w, scale=70 * S, beta=2.0, seed=seed + 3) * 11 * S + noise(h, w, scale=13 * S, beta=1.6, seed=seed + 4) * 3.2 * S
    tex = noise(h, w, scale=60 * S, beta=1.8, seed=seed + 5)
    edge = noise(h, w, scale=120 * S, beta=1.9, sx=0.4, sy=1.6, seed=seed + 6)
    yy, xx = np.mgrid[0:h, 0:w].astype(F32)
    for c in clouds:
        cx, base, width, height = c[:4]
        fade = c[4] if len(c) > 4 else 0.0
        puffs = cumulus_puffs(cx, base, width, height, rng)
        x0 = int(max(cx - width * 0.72, 0))
        x1 = int(min(cx + width * 0.72, w))
        y0 = int(max(base - height * 1.35, 0))
        y1 = int(min(base + height * 0.25, h))
        if x1 <= x0 or y1 <= y0:
            continue
        hh, ww = y1 - y0, x1 - x0
        m, nx, ny, nz, z = render_puffs(hh, ww, puffs, (wx[y0:y1, x0:x1], wy[y0:y1, x0:x1]), x0, y0)
        lit = shade_puffs(nx, ny, nz, light)
        cre = crevice(z, m, height * 0.05)
        yf = clamp01((yy[y0:y1, x0:x1] - (base - height)) / height)
        tone = lit * 1.02 + 0.08 - cre * 0.5 - (yf ** 2.4) * 0.42 + tex[y0:y1, x0:x1] * 0.035
        # hold tones in a few planes the way poster paint settles
        q = np.round(tone * 7) / 7
        tone = lerp(tone, q, 0.55)
        col = ramp(tone, stops)
        if fade > 0:
            col = lerp(col, ramp(np.full_like(tone, 0.72), stops), fade)
        drop = min(height * 0.05, 14 * S)
        floor = 1 - smooth(base - drop * 2, base + drop, yy[y0:y1, x0:x1] + edge[y0:y1, x0:x1] * drop)
        sm = ndi.gaussian_filter(m, 1.2 * S)
        cv.blend(x0, y0, sm * floor, col)
        ang = np.arctan2(-nx, ny)
        flow[y0:y1, x0:x1][m > 0.5] = ang[m > 0.5]
    return cv.rgb, cv.a, flow


def paint_clouds(h, w, clouds, stops, seed=5, light=(-0.55, -0.72, 0.42)):
    rgb, a, flow = cloud_target(h, w, clouds, stops, seed, light)
    return painterly(rgb, a, [
        dict(r=11 * S, aspect=1.7, spacing=7 * S, opacity=0.85, jitter=0.012),
        dict(r=5 * S, aspect=1.9, spacing=3.2 * S, opacity=0.8, jitter=0.01, err=0.035),
        dict(r=2.4 * S, aspect=2.2, spacing=1.8 * S, opacity=0.75, jitter=0.008, err=0.08),
    ], flow=flow, seed=seed, overflow=3 * S, under_sigma=2.5 * S)


def wisps(h, w, y0, y1, stops_col, amount=0.5, seed=9):
    """Thin high cirrus, returned as premultiplied RGBA."""
    yy = np.arange(h, dtype=F32)[:, None]
    band = smooth(y0, y0 + (y1 - y0) * 0.3, yy) * (1 - smooth(y0 + (y1 - y0) * 0.6, y1, yy))
    n = noise(h, w, scale=420 * S, beta=2.0, sx=0.22, sy=2.6, seed=seed)
    n2 = noise(h, w, scale=60 * S, beta=1.6, sx=0.3, sy=2.2, seed=seed + 1)
    a = smooth(0.7, 2.0, n + n2 * 0.35) * band * amount
    c = np.asarray(hexc(stops_col) if isinstance(stops_col, str) else stops_col, F32)
    return np.concatenate([c[None, None] * a[..., None], a[..., None]], -1).astype(F32)


def ridge(w, y, amp, scale, seed, big=0.0, beta=2.2):
    """Height line for a hill: returns y(x) array in pixels."""
    t = noise1(w * 2, scale=scale, seed=seed, beta=beta)[:w]
    out = y + t * amp
    if big:
        out = out + noise1(w * 2, scale=scale * 4, seed=seed + 1, beta=2.6)[:w] * big
    return out.astype(F32)


def hill(h, w, top, stops, seed=3, light=0.5, slope_gain=26.0, depth=260.0, grainy=0.1, base=0.56, form=14.0):
    """Target picture of a grassy hill under the height line `top`."""
    yy, xx = np.mgrid[0:h, 0:w].astype(F32)
    d = (yy - top[None, :]) / (depth * S)
    mask = smooth(-1.0 * S, 1.0 * S, yy - top[None, :] + noise(h, w, scale=10 * S, beta=1.3, seed=seed) * 1.5 * S)
    n1 = noise(h, w, scale=320 * S, beta=2.2, sx=0.34, sy=1.7, seed=seed + 1)
    n2 = noise(h, w, scale=60 * S, beta=1.7, sx=0.45, sy=1.6, seed=seed + 2)
    n3 = noise(h, w, scale=9 * S, beta=1.2, sx=0.6, sy=1.2, seed=seed + 3)
    sl = np.gradient(ndi.gaussian_filter1d(top, form * S))[None, :]
    tone = base + light * 0.18 - sl * slope_gain * S * 0.02 * np.exp(-np.maximum(d, 0) * 1.5)
    tone = tone + n1 * 0.09 + n2 * 0.05 + n3 * grainy * 0.25 - np.maximum(d, 0) * 0.1
    tone = tone + 0.12 * np.exp(-np.maximum(d, 0) * 16)
    return ramp(tone, stops), mask, tone


def foliage_target(cv, puffs, stops, seed=4, light=(-0.55, -0.72, 0.42), fine=1.0, warp_px=9.0, tint=None, tint_amt=0.0):
    """Paint a foliage mass onto cv from sphere puffs."""
    p = np.array(puffs, F32)
    rmax = p[:, 2].max()
    x0, x1 = int(max((p[:, 0] - p[:, 2]).min() - 24 * S, 0)), int(min((p[:, 0] + p[:, 2]).max() + 24 * S, cv.w))
    y0, y1 = int(max((p[:, 1] - p[:, 2]).min() - 24 * S, 0)), int(min((p[:, 1] + p[:, 2]).max() + 24 * S, cv.h))
    if x0 >= x1 or y0 >= y1:
        return
    hh, ww = y1 - y0, x1 - x0
    wx = noise(hh, ww, scale=34 * S, beta=1.7, seed=seed) * warp_px * S + noise(hh, ww, scale=7 * S, beta=1.3, seed=seed + 1) * 2.4 * S
    wy = noise(hh, ww, scale=34 * S, beta=1.7, seed=seed + 2) * warp_px * S + noise(hh, ww, scale=7 * S, beta=1.3, seed=seed + 3) * 2.4 * S
    m, nx, ny, nz, z = render_puffs(hh, ww, puffs, (wx, wy), x0, y0)
    lit = shade_puffs(nx, ny, nz, light)
    cre = crevice(z, m, max(rmax * 0.28, 3.0))
    leaf = noise(hh, ww, scale=11 * S * fine, beta=1.1, seed=seed + 4)
    yy = (np.arange(hh, dtype=F32)[:, None] - hh * 0.5) / (hh * 0.5)
    tone = ndi.gaussian_filter(lit, 1.4 * S) * 0.92 + 0.02 - cre * 0.5 + leaf * 0.06 - yy * 0.16
    col = ramp(tone, stops)
    if tint is not None:
        col = lerp(col, np.asarray(tint, F32), tint_amt)
    cv.blend(x0, y0, ndi.gaussian_filter(m, 0.8 * S), col)


def crown(cx, cy, rx, ry, rng, n=46, r0=0.28, gaps=0.0):
    """Puffs for a tree crown ellipse: big inner masses, small lumps toward the skin."""
    out = []
    for i in range(n):
        a = rng.uniform(0, 2 * np.pi)
        k = rng.random() ** 0.55
        if gaps and rng.random() < gaps and k > 0.6:
            continue
        r = min(rx, ry) * r0 * lerp(1.15, 0.5, k) * rng.uniform(0.75, 1.2)
        out.append((cx + np.cos(a) * rx * k, cy + np.sin(a) * ry * k, r))
    return out


def big_tree(cv, cx, base, height, spread, rng, stops, bark=("#3d3640", "#6e5a4c", "#b09a78"), seed=8, clusters=9,
             fine=1.0, puffs_each=44, lean=0.0):
    """A broad sheltering tree: trunk, limbs, then lit foliage clusters. Draws onto cv."""
    tw = height * 0.075
    fork = base - height * 0.36
    trunk = [(cx - tw * 0.55, base + tw * 0.2), (cx - tw * 0.32, fork), (cx + tw * 0.32 + lean, fork), (cx + tw * 0.62, base + tw * 0.2)]
    c = np.array(spline([(cx, base + tw * 0.1), (cx + lean * 0.4, (base + fork) / 2), (cx + lean, fork)], 12))
    cv.line(c, np.linspace(tw * 1.25, tw * 0.75, len(c)), hexc(bark[1]), taper=(0, 0))
    # root flare
    for sx_ in (-1, 1):
        cv.line(spline([(cx + sx_ * tw * 1.5, base + tw * 0.28), (cx + sx_ * tw * 0.6, base - tw * 0.1), (cx + sx_ * tw * 0.3, base - height * 0.12)], 8),
                tw * 0.5, hexc(bark[1]), taper=(0.5, 0.2))
    # shadow side and lit side of the trunk
    cv.line(c + [tw * 0.3, 0], np.linspace(tw * 0.55, tw * 0.3, len(c)), hexc(bark[0]), taper=(0, 0.1))
    cv.line(c - [tw * 0.42, 0], np.linspace(tw * 0.2, tw * 0.12, len(c)), hexc(bark[2]), alpha=0.8, taper=(0.1, 0.1))
    allp = []
    for i in range(clusters):
        t = (i + 0.5) / clusters
        a = lerp(-2.75, -0.39, t) + rng.normal() * 0.14
        rr = rng.uniform(0.55, 1.0)
        ex = cx + lean + np.cos(a) * spread * rr
        ey = base - height * 0.60 + np.sin(a) * height * 0.42 * rr
        limb = spline([(cx + lean * 0.8, fork + tw), ((cx + ex) / 2 + rng.normal() * spread * 0.05, (fork + ey) / 2 + height * 0.04), (ex, ey)], 9)
        cv.line(limb, np.linspace(tw * 0.5, tw * 0.1, len(limb)), hexc(bark[0]), taper=(0, 0.2))
        allp.append((ex, ey))
    for i, (ex, ey) in enumerate(allp):
        rx = spread * rng.uniform(0.34, 0.5)
        ry = height * rng.uniform(0.17, 0.25)
        foliage_target(cv, crown(ex, ey, rx, ry, rng, n=puffs_each, gaps=0.25), stops, seed=seed + i * 9, fine=fine)
    foliage_target(cv, crown(cx + lean, base - height * 0.76, spread * 0.62, height * 0.2, rng, n=puffs_each), stops, seed=seed + 201, fine=fine)


def tree_line(cv, xs, ys, heights, rng, stops, seed=31, fine=0.8):
    """A hedgerow of round trees along a ridge."""
    puffs = []
    for x, y, hh in zip(xs, ys, heights):
        puffs += crown(x, y - hh * 0.55, hh * 0.55, hh * 0.55, rng, n=9, r0=0.5)
    foliage_target(cv, puffs, stops, seed=seed, fine=fine, warp_px=5.0)


def quilt(h, w, n, stretch=4.0, seed=2):
    """Field patchwork: returns cell id map, border strength and per-cell random value."""
    rng = np.random.default_rng(seed)
    seedmap = np.ones((h, w), bool)
    ys, xs = rng.integers(0, h, n), rng.integers(0, w, n)
    seedmap[ys, xs] = False
    idx = ndi.distance_transform_edt(seedmap, sampling=(stretch, 1.0), return_distances=False, return_indices=True)
    cell = idx[0] * w + idx[1]
    uniq, inv = np.unique(cell, return_inverse=True)
    inv = inv.reshape(h, w)
    vals = rng.random(uniq.size).astype(F32)
    e = (np.abs(np.diff(inv, axis=0, prepend=inv[:1])) > 0) | (np.abs(np.diff(inv, axis=1, prepend=inv[:, :1])) > 0)
    return inv, e.astype(F32), vals


def wet_field(h, w, y_top, y_bottom, sky_rgb, stops, seed=6, n=90):
    """Perspective paddy: flooded plots reflecting the sky, bordered by bunds and young rice."""
    yy, xx = np.mgrid[0:h, 0:w].astype(F32)
    depth = clamp01((yy - y_top) / (y_bottom - y_top)) + 0.02
    # warp the plot grid so far plots squash toward the horizon
    wu = (xx - w / 2) / (depth ** 0.9 * 3.0)
    wv = np.log(depth) * 90 * S
    cell_w, cell_h = 120 * S, 26 * S
    jag = noise(h, w, scale=200 * S, beta=2.0, seed=seed) * 26 * S
    gu = (wu + jag * 0.4) / cell_w
    gv = (wv + jag * 0.2) / cell_h
    iu, iv = np.floor(gu), np.floor(gv)
    rnd = (np.sin(iu * 12.9898 + iv * 78.233) * 43758.5453) % 1.0
    fu, fv = gu - iu, gv - iv
    bund = np.minimum(np.minimum(fu, 1 - fu) * cell_w / (depth * 40 * S + 1), np.minimum(fv, 1 - fv) * cell_h / (depth * 18 * S + 1))
    plot = rnd.astype(F32)
    n1 = noise(h, w, scale=60 * S, beta=1.8, sx=0.4, sy=1.6, seed=seed + 1)
    tone = 0.45 + (plot - 0.5) * 0.5 + n1 * 0.08
    col = ramp(tone, stops)
    water = smooth(0.42, 0.5, plot + n1 * 0.05)
    row = 0.5 + 0.5 * np.sin(wv * 0.9 * (1 / S) + n1)
    refl = sky_rgb
    col = lerp(col, refl * 0.96, (water * 0.8)[..., None])
    col = lerp(col, ramp(np.full_like(tone, 0.5), stops), ((1 - water) * row * 0.14)[..., None])
    bcol = ramp(0.68 + n1 * 0.1, stops)
    bm = 1 - smooth(0.05, 0.5, bund)
    col = lerp(col, bcol, bm[..., None])
    return col.astype(F32), depth


def grass_strip(h, w, y_base, tufts, length, stops, seed=12, wide=1.0, flowers=0, flower_cols=("#fff6e0", "#ffd65c")):
    """Foreground tufts as premultiplied RGBA: dark roots, sunlit tips, a few wildflowers."""
    rng = np.random.default_rng(seed)
    cv = Cv(h, w)
    gy = np.arange(h, dtype=F32)[:, None]
    gn = noise(h, w, scale=70 * S, beta=1.6, seed=seed + 3)
    cv.blend(0, 0, smooth(y_base + length * 0.12, y_base + length * 0.3, gy + gn * 14 * S), ramp(0.42 + gn * 0.08, stops))
    for _ in range(tufts):
        cx = rng.uniform(-60, w + 60)
        base = y_base + rng.uniform(-0.1, 1.0) * length * 0.42
        size = rng.uniform(0.45, 1.1) * length * lerp(0.75, 1.1, clamp01((base - y_base) / (length * 0.42)))
        lean = rng.normal(0.34, 0.2)
        for _b in range(int(rng.integers(5, 12))):
            x = cx + rng.normal() * size * 0.13
            ln = size * rng.uniform(0.45, 1.0)
            bend = (lean + rng.normal() * 0.28) * ln * 0.62
            pts = spline([(x, base), (x + bend * 0.18, base - ln * 0.52), (x + bend * 0.62, base - ln * 0.86), (x + bend, base - ln * 0.98)], 5)
            c = ramp(np.array(clamp01(rng.normal(0.62, 0.15))), stops)
            cv.line(pts, rng.uniform(1.8, 4.2) * S * wide, c, taper=(0.0, 0.8))
    for _ in range(flowers):
        x, y = rng.uniform(0, w), y_base - rng.uniform(0.25, 0.8) * length
        cv.line(spline([(x + rng.normal() * 6 * S, y_base + length * 0.2), (x, y)], 4), 1.6 * S, hexc("#3f7f46"), taper=(0, 0.3))
        col = hexc(flower_cols[int(rng.integers(0, len(flower_cols)))])
        for k in range(5):
            a = k * 1.256 + rng.normal() * 0.2
            cv.disc(x + np.cos(a) * 3.6 * S, y + np.sin(a) * 2.6 * S, 2.5 * S, col, soft=1.2)
        cv.disc(x, y, 1.6 * S, hexc("#e0a12f"), soft=1.0)
    yy = np.arange(h, dtype=F32)[:, None, None]
    grad = lerp(0.46, 1.1, smooth(y_base + length * 0.5, y_base - length * 0.7, yy))
    rgb = np.clip(cv.rgb * grad, 0, 1)
    return np.concatenate([rgb * cv.a[..., None], cv.a[..., None]], -1).astype(F32)


def palm(cv, x, base, height, lean, rng, stops, trunk=("#3a2c34", "#7a5c4a"), fronds=17):
    """Coconut palm: curved ringed trunk, fronds arching out and drooping, leaflets hanging free."""
    top = np.array([x + lean, base - height])
    c = spline([(x, base), (x + lean * 0.12, base - height * 0.42), (x + lean * 0.62, base - height * 0.8), top], 9)
    wd = np.linspace(height * 0.042, height * 0.019, len(c))
    cv.line(c, wd, hexc(trunk[0]), taper=(0, 0))
    cv.line(c - [height * 0.005, 0], wd * 0.5, hexc(trunk[1]), alpha=0.9, taper=(0, 0))
    for i in range(1, len(c) - 1, 2):
        d = c[i + 1] - c[i - 1]
        d = d / (np.hypot(*d) + 1e-6)
        nrm = np.array([-d[1], d[0]])
        cv.line([c[i] - nrm * wd[i] * 0.5, c[i] + nrm * wd[i] * 0.5], 1.2 * S, hexc(trunk[0]), alpha=0.5, taper=(0, 0))
    span = height * 0.36
    lw = max(1.0, 2.1 * S * (height / (500 * S)) ** 0.7)
    az = (np.arange(fronds) + rng.random(fronds) * 0.8) / fronds * 2 * np.pi
    # draw the back of the crown first
    for a0 in az[np.argsort(np.sin(az))]:
        out, toward = np.cos(a0), np.sin(a0)
        ln = span * rng.uniform(0.84, 1.14) * (0.72 + 0.28 * abs(out))
        rise = rng.uniform(0.08, 0.34) * ln
        sp = spline([top, top + [out * ln * 0.55, -rise], top + [out * ln * 0.98, -rise * 0.1 + ln * 0.44]], 8)
        lit = 0.62 - 0.17 * out + 0.13 * toward + rng.normal() * 0.05
        col0 = ramp(np.array(clamp01(lit)), stops)
        col1 = ramp(np.array(clamp01(lit - 0.2)), stops)
        n = len(sp)
        for j in range(1, n):
            t = j / n
            d = sp[min(j + 1, n - 1)] - sp[j - 1]
            d = d / (np.hypot(*d) + 1e-6)
            nrm = np.array([-d[1], d[0]])
            ll = ln * 0.27 * np.sin(np.pi * (t * 0.88 + 0.1)) ** 0.6
            for side, col in ((1, col1), (-1, col0)):
                for q in (0.0, 0.33, 0.66):
                    bx = sp[j - 1] + (sp[j] - sp[j - 1]) * q
                    v = d * 0.5 + nrm * side * 0.62 + np.array([0, 0.62])
                    v = v / (np.hypot(*v) + 1e-6)
                    e = bx + v * ll * rng.uniform(0.82, 1.12)
                    cv.line(spline([bx, (bx + e) / 2 + [0, -ll * 0.05], e], 3), lw, col, taper=(0.0, 0.75))
        cv.line(sp, 1.5 * S, ramp(np.array(clamp01(lit + 0.2)), stops), alpha=0.7, taper=(0, 0.7))


def plank_wall(cv, x0, y0, x1, y1, base, dark, plank=15.0, seed=1):
    """Weathered timber wall with hand-ruled planks."""
    rng = np.random.default_rng(seed)
    if y1 <= y0 or x1 <= x0:
        return
    cv.poly([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], hexc(base))
    x = x0
    while x < x1:
        pw = plank * S * rng.uniform(0.8, 1.2)
        c = np.clip(hexc(base) * (1 + rng.normal() * 0.05), 0, 1)
        cv.poly([(x + rng.normal() * 0.5, y0), (min(x + pw, x1), y0), (min(x + pw, x1), y1), (x + rng.normal() * 0.5, y1)], c)
        cv.line([(x, y0), (x + rng.normal() * 1.2 * S, y1)], 1.5 * S, hexc(dark), alpha=0.7, taper=(0.02, 0.02))
        x += pw


def kampung_house(cv, x, base, w, h, wood="#a56f47", trim="#3f8f86", roof="#b65a35", dark="#3b2730", lit=None, seed=3):
    """Malay stilt house seen from the side, drawn with slightly uneven hand-ruled lines."""
    rng = np.random.default_rng(seed)
    dk = hexc(dark)
    yf = base - h * 0.30
    yw = yf - h * 0.28
    yr = yw - h * 0.36
    ov = w * 0.1
    for i in range(7):
        px_ = x + w * i / 6
        cv.line([(px_, yf), (px_ + rng.normal() * 2 * S, base + 4 * S)], 9 * S, hexc("#4a3530"), taper=(0, 0))
    cv.line([(x, yf + h * 0.1), (x + w, yf + h * 0.13)], 3 * S, hexc("#4a3530"), alpha=0.8, taper=(0, 0))
    plank_wall(cv, x, yw, x + w, yf, wood, dark, seed=seed)
    cv.line([(x - 8 * S, yf), (x + w + 8 * S, yf)], 8 * S, hexc(trim), taper=(0, 0))
    cv.line([(x - 8 * S, yf + 5 * S), (x + w + 8 * S, yf + 5 * S)], 3 * S, dk, alpha=0.7, taper=(0, 0))
    for i in range(3):
        cx = x + w * (0.2 + 0.3 * i)
        ww, wh = w * 0.078, h * 0.17
        wy = yw + h * 0.05
        col = hexc(lit) if lit else hexc("#2a2a3a")
        cv.poly([(cx - ww, wy), (cx + ww, wy), (cx + ww, wy + wh), (cx - ww, wy + wh)], col)
        if lit:
            cv.line([(cx, wy), (cx, wy + wh)], 2 * S, hexc("#b86a2a"), taper=(0, 0))
        for sd in (-1, 1):
            cv.poly([(cx + sd * ww, wy), (cx + sd * ww * 1.8, wy - 2 * S), (cx + sd * ww * 1.8, wy + wh + 2 * S), (cx + sd * ww, wy + wh)], hexc(trim))
            cv.line([(cx + sd * ww * 1.8, wy - 2 * S), (cx + sd * ww * 1.8, wy + wh + 2 * S)], 1.6 * S, dk, alpha=0.6, taper=(0, 0))
        cv.poly([(cx - ww * 1.2, wy + wh), (cx + ww * 1.2, wy + wh), (cx + ww * 1.2, wy + wh + 3.5 * S), (cx - ww * 1.2, wy + wh + 3.5 * S)], dk)
    ey = yw + h * 0.035
    n = int(w / (15 * S))
    cv.poly([(x - ov, ey), (x + w * 0.2, yr), (x + w * 0.8, yr), (x + w + ov, ey)], hexc(roof))
    for i in range(n):
        tx = lerp(x + w * 0.2, x + w * 0.8, i / n)
        bx = lerp(x - ov, x + w + ov, i / n)
        nx = lerp(x + w * 0.2, x + w * 0.8, (i + 1) / n)
        nb = lerp(x - ov, x + w + ov, (i + 1) / n)
        col = np.clip(hexc(roof) * (1 + rng.normal() * 0.08), 0, 1)
        cv.poly([(tx, yr), (nx, yr), (nb, ey), (bx, ey)], col)
        cv.line([(tx, yr), (bx, ey)], 1.2 * S, dk, alpha=0.3, taper=(0, 0))
    cv.line([(x - ov, ey), (x + w + ov, ey)], 6 * S, dk, alpha=0.75, taper=(0, 0))
    cv.line([(x + w * 0.2 - 4 * S, yr), (x + w * 0.8 + 4 * S, yr)], 5 * S, hexc("#6b3a2c"), taper=(0, 0))
    cv.poly([(x, yw), (x + w, yw), (x + w, yw + h * 0.04), (x, yw + h * 0.04)], dk, alpha=0.3)
    sx_ = x + w
    for i in range(6):
        t = (i + 1) / 6
        px_, py_ = sx_ + w * 0.2 * t, yf + (base - yf) * t
        cv.line([(px_ - w * 0.03, py_), (px_ + w * 0.05, py_)], 4 * S, hexc("#7a5a44"), taper=(0, 0))
    cv.line([(sx_ + 2 * S, yf), (sx_ + w * 0.17, base)], 5 * S, hexc("#4a3530"), taper=(0, 0))
    cv.line([(sx_ + w * 0.1, yf), (sx_ + w * 0.28, base)], 5 * S, hexc("#4a3530"), taper=(0, 0))


def bake(rgb, a, passes=None, flow=None, seed=1, overflow=2.2, under=2.0, default=0.0, sigma=4.0, detail=0.0):
    """Default gouache treatment for a landscape target."""
    if passes is None:
        passes = [
            dict(r=9 * S, aspect=2.4, spacing=6 * S, opacity=0.9, jitter=0.03),
            dict(r=4.5 * S, aspect=2.2, spacing=3 * S, opacity=0.85, jitter=0.025, err=0.05),
            dict(r=2.2 * S, aspect=2.0, spacing=1.6 * S, opacity=0.8, jitter=0.02, err=0.11),
        ]
    if flow is None:
        flow = structure_flow(rgb, sigma=sigma * S, default=default)
    return painterly(rgb, a, passes, flow=flow, seed=seed, overflow=overflow * S, under_sigma=under * S, detail=detail)
