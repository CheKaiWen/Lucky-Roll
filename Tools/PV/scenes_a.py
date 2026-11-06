"""Prologue landscapes: the summer sky, the kampung, the road after rain."""
import numpy as np
from scipy import ndimage as ndi

from core import F32, H, S, W, Cv, clamp01, ease, hexc, lerp, noise, noise1, over_flat, ramp, smooth, spline, stroke_poly, u
from kit import Frame, has, load, sample, save
from paint import (CLOUD_DAY, GREEN_SUN, bake, big_tree, foliage_target, crown, grass_strip, hill, kampung_house,
                   paint_clouds, palm, quilt, ridge, sky, tree_line)

CLOUD_GOLD = [(0.0, "#7f86bd"), (0.28, "#aab0d6"), (0.5, "#e3d4d0"), (0.68, "#fbe6c4"), (0.85, "#fff6e0"), (1.0, "#fffdf4")]
GREEN_GOLD = [(0.0, "#123c3e"), (0.22, "#1d5a4c"), (0.42, "#3f8446"), (0.62, "#86a943"), (0.8, "#cfc856"), (1.0, "#fbeb94")]
SKY_NOON = [(0.0, "#2f7fd2"), (0.34, "#459ce2"), (0.58, "#74bdec"), (0.7, "#aedcef"), (0.78, "#e2f1e4")]


def rgba_of(rgb, a):
    return np.concatenate([rgb * a[..., None], a[..., None]], -1).astype(F32)


def sway(fr, name, ox, oy, t, amp=26.0, k=0.011, speed=2.1, gust=0.0, step=2):
    """Draw a grass strip with tips bending in travelling waves. (ox, oy) places its top-left."""
    L = load(name) if isinstance(name, str) else name
    hs, ws = L.shape[:2]
    ox, oy = int(ox), int(oy)
    y0, y1 = max(oy, 0), min(oy + hs, H)
    if y0 >= y1:
        return
    tt = np.floor(t * 24 / step) * step / 24
    xs = np.arange(W, dtype=F32)
    kk = k / S
    wave = (np.sin(xs * kk - tt * speed) * 0.55 + np.sin(xs * kk * 2.3 - tt * speed * 1.7 + 1.3) * 0.28
            + np.sin(xs * kk * 0.37 - tt * speed * 0.6 + 0.4) * 0.5 + gust)
    rows = np.arange(y0 - oy, y1 - oy, dtype=F32)
    r = clamp01((hs * 0.92 - rows) / (hs * 0.92)) ** 1.7
    dx = (amp * S) * r[:, None] * wave[None, :]
    sx = xs[None, :] - ox - dx
    x0 = np.clip(np.floor(sx).astype(np.int64), 0, ws - 2)
    fx = (sx - x0).astype(F32)[..., None]
    sub = np.asarray(L[y0 - oy:y1 - oy])
    idx = np.arange(sub.shape[0])[:, None]
    px_ = sub[idx, x0] * (1 - fx) + sub[idx, x0 + 1] * fx
    fr.img[y0:y1] = px_[..., :3] + fr.img[y0:y1] * (1 - px_[..., 3:4])


def path_ribbon(cv, pts, w0, w1, col, edge=None, seed=2):
    p = spline(pts, 18)
    widths = np.linspace(w0, w1, len(p)) ** 1.0
    cv.poly(stroke_poly(p, widths), col)
    if edge is not None:
        cv.poly(stroke_poly(p, widths * 0.32), edge, alpha=0.5)


def paddy(n, wl, stops, seed=15, vp=None, rows=30):
    """Rice shoots standing in flood water, seen in perspective. Water shows between the rows."""
    rng = np.random.default_rng(seed)
    cv = Cv(n, wl)
    vx = wl * 0.5 if vp is None else vp
    # earth bunds running to the vanishing point
    for bx in (-1500, -420, 560, 1980, 3300):
        b = np.array([(lerp(vx, bx * S, t), n * t + 2) for t in np.linspace(0.02, 1.3, 16)])
        wd = np.linspace(2, 44, 16) * S
        b = b + np.stack([noise1(32, 8, seed=int(bx) & 255)[:16] * np.linspace(0, 9, 16) * S, np.zeros(16)], 1)
        cv.poly(stroke_poly(b, wd), ramp(np.array(0.72), stops))
        cv.poly(stroke_poly(b + [0, 3 * S], wd * 0.4), ramp(np.array(0.46), stops), alpha=0.6)
    for row in range(rows):
        k = (row / (rows - 1)) ** 1.9
        y = 4 * S + k * n * 1.02
        dots = int(lerp(120, 26, k ** 0.6))
        for x in np.linspace(-40, wl + 40, dots) + rng.normal(size=dots) * lerp(3, 16, k) * S:
            ln = lerp(5, 60, k) * S
            shade = rng.normal(0.68, 0.1)
            for _ in range(5):
                t = rng.normal() * 0.34
                pts = spline([(x + t * ln * 0.12, y), (x + t * ln * 0.42, y - ln * 0.62), (x + t * ln * 1.05, y - ln)], 4)
                cv.line(pts, lerp(0.9, 3.0, k) * S, ramp(np.array(clamp01(shade + rng.normal() * 0.08)), stops), taper=(0, 0.75))
    return rgba_of(cv.rgb, cv.a)


def water_band(fr, R, top, cx, sec):
    """Copy a reflection into the frame from row `top`, wobbling it row by row."""
    n = H - top
    if n <= 0:
        return
    rows = np.arange(n, dtype=F32)
    q = rows / n
    wob = (np.sin(rows * 0.31 / S + sec * 3.1) * 1.3 + np.sin(rows * 0.09 / S - sec * 2.2) * 2.4) * S * (0.35 + q * 2.0)
    ix = (cx - W / 2 + wob).astype(np.int64)
    srows = np.clip(rows.astype(np.int64), 0, R.shape[0] - 1)
    Rn = np.asarray(R[:int(srows.max()) + 1])
    xs = np.clip(np.arange(W)[None, :] + ix[:, None], 0, R.shape[1] - 1)
    fr.img[top:] = Rn[srows[:, None], xs]


# ------------------------------------------------------------------ S01 summer sky
def bake_open():
    rng = np.random.default_rng(3)
    wl, ht = W + int(260 * S), int(2200 * S)
    hz = 1560 * S
    s = sky(ht, wl, SKY_NOON, seed=4, wash=0.016)
    save("open_sky", s)
    far = paint_clouds(ht, wl, [
        (1720 * S, hz - 8 * S, 560 * S, 230 * S, 0.14), (640 * S, hz - 4 * S, 700 * S, 250 * S, 0.14),
        (200 * S, hz - 10 * S, 380 * S, 170 * S, 0.18), (1200 * S, hz - 12 * S, 380 * S, 130 * S, 0.22),
        (220 * S, 560 * S, 300 * S, 62 * S, 0.1), (760 * S, 390 * S, 240 * S, 50 * S, 0.1)], CLOUD_DAY, seed=5)
    save("open_cl_far", far)
    near = paint_clouds(ht, wl, [(1500 * S, hz + 36 * S, 1100 * S, 1040 * S), (360 * S, 1020 * S, 460 * S, 150 * S, 0.04)], CLOUD_DAY, seed=8)
    save("open_cl_near", near)

    band0 = int(hz - 150 * S)
    bh = ht - band0
    z = hz - band0

    top = ridge(wl, z + 50 * S, 22 * S, 240 * S, 11, big=26 * S)
    rgb, a, _ = hill(bh, wl, top, [(0, "#5f96c8"), (0.5, "#7fb0d4"), (1, "#b2d5e2")], seed=7, depth=120, base=0.62)
    save("open_mtn", bake(rgb, a, seed=7))

    top = ridge(wl, z + 112 * S, 18 * S, 210 * S, 21, big=22 * S)
    rgb, a, _ = hill(bh, wl, top, [(0, "#2d7a74"), (0.45, "#4c9a7c"), (0.75, "#88bd82"), (1, "#cfe29a")], seed=8, depth=170, base=0.6)
    cv = Cv(bh, wl)
    cv.rgb, cv.a = rgb, a
    n = int(wl / (20 * S))
    xs = np.linspace(0, wl - 1, n) + rng.normal(size=n) * 7 * S
    xs = np.clip(xs, 0, wl - 1)
    keep = u(noise1(n * 4, 9, seed=5)[:n]) > 0.45
    aerial = [(0, "#1d6063"), (0.5, "#3b8a6e"), (0.8, "#7fb678"), (1, "#c0dc92")]
    tree_line(cv, xs[keep], top[xs[keep].astype(int)] + 6 * S, rng.uniform(22, 46, keep.sum()) * S, rng, aerial, seed=31)
    save("open_hill1", bake(cv.rgb, cv.a, seed=8))

    # the patchwork valley
    top = ridge(wl, z + 190 * S, 12 * S, 320 * S, 31, big=22 * S)
    rgb, a, _ = hill(bh, wl, top, GREEN_SUN, seed=9, depth=420, base=0.62, grainy=0.08)
    cid, edge, vals = quilt(bh, wl, 80, stretch=4.5, seed=4)
    pat = ndi.gaussian_filter(vals[cid], 1.2 * S)
    rgb = lerp(rgb, ramp(0.38 + pat * 0.62, GREEN_SUN), 0.5)
    cv = Cv(bh, wl)
    cv.rgb, cv.a = rgb, a
    ys, xs = np.nonzero((edge > 0) & (a > 0.5))
    pick = rng.permutation(ys.size)[:int(1500)]
    puffs = []
    for yy, xx in zip(ys[pick], xs[pick]):
        k = clamp01((yy - z) / (500 * S))
        r = lerp(3.0, 9.5, k) * S * rng.uniform(0.7, 1.3)
        puffs.append((float(xx), float(yy) - r * 0.4, r))
    foliage_target(cv, puffs, GREEN_SUN, seed=44, fine=0.5, warp_px=1.5)
    for i in range(16):
        hx = rng.uniform(0.1, 0.95) * wl
        hy = top[int(hx)] + rng.uniform(26, 180) * S
        sz = lerp(7, 16, clamp01((hy - z) / (420 * S))) * S
        cv.poly([(hx - sz, hy), (hx + sz, hy), (hx + sz, hy + sz * 0.8), (hx - sz, hy + sz * 0.8)], hexc("#efe6d2"))
        cv.poly([(hx - sz * 1.3, hy + 1 * S), (hx, hy - sz * 0.8), (hx + sz * 1.3, hy + 1 * S)], hexc(("#c0603c", "#8f4a42", "#3f6f8f")[i % 3]))
    save("open_valley", bake(cv.rgb, cv.a, seed=9))

    # the knoll, its road and the sheltering tree
    top = ridge(wl, z + 372 * S, 8 * S, 340 * S, 41, big=34 * S)
    rgb, a, _ = hill(bh, wl, top, GREEN_SUN, seed=10, depth=240, base=0.68)
    cv = Cv(bh, wl)
    cv.rgb, cv.a = rgb, a
    path_ribbon(cv, [(1640 * S, top[int(1640 * S)] + 2 * S), (1500 * S, z + 448 * S), (1180 * S, z + 500 * S), (1010 * S, z + 590 * S), (1150 * S, bh + 40 * S)],
                10 * S, 130 * S, hexc("#e6d3a0"), hexc("#b89a6c"))
    big_tree(cv, 500 * S, z + 480 * S, 500 * S, 310 * S, rng, GREEN_SUN, seed=70, puffs_each=80)
    save("open_knoll", bake(cv.rgb, cv.a, seed=10))
    save("open_cshade", noise(bh, wl * 2, scale=420 * S, beta=2.6, sx=0.6, sy=1.3, seed=77))

    gr = grass_strip(int(300 * S), wl, 170 * S, 420, 190 * S, GREEN_SUN, seed=3, flowers=60)
    save("open_grass", gr)
    save("open_meta", np.array([band0], F32))


def shot_open(sec, dur):
    p = ease(clamp01((sec - 0.8) / (dur - 1.8)))
    ht = int(2200 * S)
    cy = lerp(H / 2 + 60 * S, ht - H / 2, p)
    cx0 = (W + 260 * S) / 2
    fr = Frame()
    band0 = float(load("open_meta")[0])
    drift = sec * 6 * S
    fr.layer("open_sky", cx0, cy)
    fr.layer("open_cl_far", cx0 - 60 * S + drift * 0.5, cy + (1 - p) * 60 * S)
    fr.layer("open_cl_near", cx0 + 80 * S - drift, cy + (1 - p) * 140 * S)
    base = (cy - band0)
    if cy + H / 2 > band0:
        for name, par in (("open_mtn", 0.3), ("open_hill1", 0.5), ("open_valley", 0.75), ("open_knoll", 1.0)):
            fr.layer(name, cx0 + (par - 0.5) * 50 * S * (p - 0.5), base + (band0 > 0) * (1 - par) * (1 - p) * 80 * S)
        # cloud shadows sliding over the valley
        sh = load("open_cshade")
        wl = sh.shape[1]
        off = int(sec * 40 * S) % (wl // 2)
        x0 = int(cx0 - W / 2) + off
        yt = int(base - H / 2)
        y0, y1 = max(yt, 0), min(yt + H, sh.shape[0])
        if y1 > y0:
            m = smooth(0.25, 0.65, np.asarray(sh[y0:y1, x0:x0 + W]))
            land = sample(load("open_valley"), cx0, base)[..., 3][y0 - yt:y1 - yt]
            fr.img[y0 - yt:y1 - yt] *= (1 - (m * land)[..., None] * 0.22 * np.array([1.0, 0.82, 0.62], F32))
        y = H + (ht - 250 * S) - (cy + H / 2)
        sway(fr, "open_grass", -130 * S, y, sec, amp=30, gust=np.sin(sec * 0.9) * 0.5 + 0.4)
    return fr


# ------------------------------------------------------------------ S02 the kampung
def bake_kampung(prefix="kamp", dusk=False):
    rng = np.random.default_rng(14)
    wl, hl = W + int(240 * S), H + int(40 * S)
    wy = 700 * S
    if dusk:
        stops = [(0.0, "#2a2a6e"), (0.3, "#5a3f8e"), (0.5, "#c0567e"), (0.62, "#f08a55"), (0.72, "#ffc56e")]
        cl_st = [(0.0, "#4a3f80"), (0.3, "#7a4f90"), (0.5, "#c9617e"), (0.7, "#f6915c"), (0.88, "#ffc678"), (1.0, "#ffe9b0")]
        green = [(0.0, "#141a3a"), (0.3, "#232a4a"), (0.55, "#3f3a52"), (0.8, "#8a5a4a"), (1.0, "#e29a4e")]
        wood, trim, roof, lit = "#6b4148", "#3f4a6a", "#5f3448", "#ffc56a"
        dark = "#1f1730"
        light = (0.7, -0.5, 0.35)
    else:
        stops = [(0.0, "#2c7fd0"), (0.34, "#4fa4e6"), (0.54, "#9fd2ec"), (0.66, "#f4ecd2")]
        cl_st, green, lit = CLOUD_GOLD, GREEN_GOLD, None
        wood, trim, roof = "#b07a4e", "#3f8f86", "#bb5e38"
        dark = "#3b2730"
        light = (-0.55, -0.72, 0.42)
    s = sky(hl, wl, stops, seed=20, wash=0.016)
    save(prefix + "_sky", s)
    cl = paint_clouds(hl, wl, [(560 * S, wy - 60 * S, 900 * S, 470 * S), (1520 * S, wy - 150 * S, 560 * S, 220 * S, 0.1),
                               (2000 * S, wy - 80 * S, 520 * S, 320 * S, 0.06)], cl_st, seed=21, light=light)
    save(prefix + "_cl", cl)

    # far treeline with palms
    cv = Cv(hl, wl)
    top = ridge(wl, wy - 56 * S, 8 * S, 120 * S, 51, big=10 * S)
    far_st = [(0, "#2e6a78"), (0.5, "#4d8f82"), (1, "#a8c88c")] if not dusk else [(0, "#2a2850"), (0.5, "#3f3560"), (1, "#a0607a")]
    rgb, a, _ = hill(hl, wl, top, far_st, seed=23, depth=90, base=0.6)
    cv.rgb, cv.a = rgb, a
    xs = np.arange(0, wl, 19 * S) + rng.normal(size=int(np.ceil(wl / (19 * S)))) * 6 * S
    xs = np.clip(xs, 0, wl - 1)
    tree_line(cv, xs, top[xs.astype(int)] + 8 * S, rng.uniform(40, 80, xs.size) * S, rng, far_st, seed=24)
    for i in range(14):
        x = rng.uniform(0, wl)
        palm(cv, x, wy - 44 * S, rng.uniform(150, 230) * S, rng.normal() * 20 * S, rng, far_st, trunk=(far_st[0][1], far_st[1][1]), fronds=9)
    save(prefix + "_far", bake(cv.rgb, cv.a, seed=23))

    # house, palms and bushes on the bank
    cv = Cv(hl, wl)
    top = ridge(wl, wy - 10 * S, 3 * S, 240 * S, 61)
    rgb, a, _ = hill(hl, wl, top, green, seed=25, depth=46, base=0.62)
    cv.rgb, cv.a = rgb, a * (1 - smooth(wy + 6 * S, wy + 13 * S, np.arange(hl, dtype=F32)[:, None]))
    palm(cv, 650 * S, wy - 4 * S, 560 * S, 70 * S, rng, green, fronds=15)
    palm(cv, 1720 * S, wy - 2 * S, 620 * S, -90 * S, rng, green, fronds=15)
    palm(cv, 1850 * S, wy - 2 * S, 500 * S, 40 * S, rng, green, fronds=13)
    kampung_house(cv, 980 * S, wy + 2 * S, 500 * S, 340 * S, wood=wood, trim=trim, roof=roof, dark=dark, lit=lit)
    bush = []
    for x in np.arange(0, wl, 34 * S):
        if 960 * S < x < 1600 * S:
            continue
        bush += crown(x, wy - 34 * S, 50 * S, 40 * S, rng, n=6, r0=0.55)
    foliage_target(cv, bush, green, seed=27, fine=0.7, light=light)
    bank = bake(cv.rgb, cv.a, seed=25, passes=[
        dict(r=5 * S, aspect=2.2, spacing=3.2 * S, opacity=0.9, jitter=0.025),
        dict(r=2.4 * S, aspect=2.1, spacing=1.8 * S, opacity=0.85, jitter=0.02, err=0.07)], detail=0.2)
    save(prefix + "_bank", bank)

    # reflection of everything above the waterline
    full = over_flat(bank, over_flat(load(prefix + "_far"), over_flat(cl, s)))
    wyi = int(wy)
    refl = full[:wyi][::-1]
    n = hl - wyi
    rf = np.zeros((n, wl, 3), F32)
    rf[:min(n, refl.shape[0])] = refl[:n]
    rf = ndi.gaussian_filter(rf, (2.6 * S, 1.2 * S, 0))
    tint = hexc("#a8c8c0") if not dusk else hexc("#c08a80")
    rf = rf * 0.82 + tint * 0.13
    save(prefix + "_refl", rf)

    save(prefix + "_rice", paddy(n, wl, green, seed=15))
    save(prefix + "_meta", np.array([wyi], F32))

    # framing leaves near the camera
    if not dusk:
        cv = Cv(hl, wl)
        for (cx, cy, ang, ln) in ((-40, 120, 0.42, 430), (-70, 300, 0.05, 360)):
            base = np.array([cx * S, cy * S])
            d = np.array([np.cos(ang), np.sin(ang)])
            nrm = np.array([-d[1], d[0]])
            sp = np.array([base + d * ln * S * t + nrm * (t * t) * 150 * S for t in np.linspace(0, 1, 26)])
            wd = np.sin(np.linspace(0.05, np.pi * 0.97, 26)) ** 0.75 * 130 * S
            cv.poly(stroke_poly(sp, wd), hexc("#17564a"))
            cv.poly(stroke_poly(sp + nrm * wd.max() * 0.14, wd * 0.46), hexc("#2c7a4e"), alpha=0.7)
            cv.line(sp, 4 * S, hexc("#7fb060"), alpha=0.8, taper=(0, 0.3))
            for i in range(1, 25):
                for sd in (-1, 1):
                    cv.line([sp[i], sp[i] + nrm * sd * wd[i] * 0.46 + d * 22 * S], 1.3 * S, hexc("#0f4440"), alpha=0.45, taper=(0, 0.2))
        leaf = rgba_of(cv.rgb, cv.a)
        for i in range(4):
            leaf[..., i] = ndi.gaussian_filter(leaf[..., i], 3.5 * S)
        save(prefix + "_leaf", leaf)


def shot_kampung(sec, dur, prefix="kamp", leaf=True):
    p = ease(sec / dur)
    wl = W + 240 * S
    hl = H + 40 * S
    cam = lerp(-1, 1, p) * 80 * S
    cx = wl / 2 + cam
    cy = hl / 2 - 6 * S
    fr = Frame()
    fr.layer(prefix + "_sky", wl / 2 + cam * 0.2, cy)
    fr.layer(prefix + "_cl", wl / 2 + cam * 0.3 - sec * 5 * S, cy)
    fr.layer(prefix + "_far", wl / 2 + cam * 0.62, cy)
    wy = float(load(prefix + "_meta")[0])
    top = int(wy - (cy - H / 2))
    n = H - top
    water_band(fr, load(prefix + "_refl"), top, cx, sec)
    fr.layer(prefix + "_bank", cx, cy)
    if n > 0:
        sway(fr, prefix + "_rice", -int(cx - W / 2), top, sec, amp=7, k=0.03, speed=2.6)
    if leaf and has(prefix + "_leaf"):
        fr.layer(prefix + "_leaf", wl / 2 + cam * 1.7 + np.sin(sec * 1.1) * 8 * S, cy + np.sin(sec * 1.6) * 5 * S)
    return fr


# ------------------------------------------------------------------ S03 the road after rain
def bake_walk():
    rng = np.random.default_rng(23)
    wl, hl = W + int(2200 * S), H
    stops = [(0.0, "#3a7fc4"), (0.3, "#6aa8dc"), (0.52, "#bcd8e2"), (0.66, "#fbe6b6"), (0.74, "#ffd28e")]
    s = sky(hl, W + int(400 * S), stops, seed=30, wash=0.018)
    save("walk_sky", s)
    cl = paint_clouds(hl, W + int(400 * S), [(1300 * S, 560 * S, 1100 * S, 430 * S), (300 * S, 500 * S, 720 * S, 300 * S),
                                             (2000 * S, 480 * S, 480 * S, 190 * S, 0.05)], CLOUD_GOLD, seed=31)
    save("walk_cl", cl)
    gy = 640 * S
    cv = Cv(hl, wl)
    top = ridge(wl, gy - 28 * S, 7 * S, 130 * S, 71, big=9 * S)
    st = [(0, "#2d6a70"), (0.5, "#4f8f7c"), (0.8, "#94b57e"), (1, "#e0d39a")]
    rgb, a, _ = hill(hl, wl, top, st, seed=33, depth=70, base=0.58)
    cv.rgb, cv.a = rgb, a
    xs = np.clip(np.arange(0, wl, 22 * S) + rng.normal(size=int(np.ceil(wl / (22 * S)))) * 7 * S, 0, wl - 1)
    tree_line(cv, xs, top[xs.astype(int)] + 6 * S, rng.uniform(26, 62, xs.size) * S, rng, st, seed=34)
    for i in range(26):
        palm(cv, rng.uniform(0, wl), gy - 16 * S, rng.uniform(120, 220) * S, rng.normal() * 18 * S, rng, st, trunk=("#2d5f68", "#6f947c"), fronds=9)
    far = bake(cv.rgb, cv.a, seed=33)
    save("walk_far", far)

    # flooded paddy: reflection band plus rice rows
    sk = np.pad(s, ((0, 0), (0, wl - s.shape[1]), (0, 0)), mode="wrap")
    clw = np.pad(cl, ((0, 0), (0, wl - cl.shape[1]), (0, 0)), mode="wrap")
    full = over_flat(far, over_flat(clw, sk))
    wyi = int(gy)
    n = hl - wyi
    rf = np.zeros((n, wl, 3), F32)
    refl = full[:wyi][::-1]
    rf[:min(n, refl.shape[0])] = refl[:n]
    rf = ndi.gaussian_filter(rf, (3 * S, 1.5 * S, 0)) * 0.86 + hexc("#d8c8a0") * 0.11
    save("walk_refl", rf)
    save("walk_rice", paddy(n, wl, GREEN_GOLD, seed=35, vp=wl * 0.42, rows=26))
    save("walk_meta", np.array([wyi], F32))

    cv = Cv(hl, wl)
    road_top = ridge(wl, 800 * S, 4 * S, 300 * S, 81)
    rgb, a, tone = hill(hl, wl, road_top, GREEN_GOLD, seed=37, depth=120, base=0.72)
    cv.rgb, cv.a = rgb, a
    yy2 = np.arange(hl, dtype=F32)[:, None]
    dirt = ramp(0.56 + noise(hl, wl, scale=200 * S, sx=0.25, sy=1.8, seed=38) * 0.12, [(0, "#a58a66"), (0.5, "#d4bb8a"), (1, "#f3e2b4")])
    rm = smooth(822 * S, 832 * S, yy2 + noise(hl, wl, scale=40 * S, seed=39) * 7 * S) * (1 - smooth(962 * S, 974 * S, yy2 + noise(hl, wl, scale=40 * S, seed=40) * 8 * S))
    cv.blend(0, 0, rm, dirt)
    for ry_ in (868, 930):
        cv.poly(stroke_poly(np.array([(-10, ry_ * S), (wl * 0.5, (ry_ + 3) * S), (wl + 10, ry_ * S)]), 15 * S), hexc("#b89c72"), alpha=0.38)
    for i in range(30):
        cx = rng.uniform(0, wl)
        cy = rng.uniform(846, 950) * S
        rx, ry = rng.uniform(50, 190) * S, rng.uniform(7, 17) * S
        pts = spline([(cx + np.cos(a_) * rx * rng.uniform(0.8, 1.2), cy + np.sin(a_) * ry * rng.uniform(0.8, 1.2)) for a_ in np.linspace(0, 6.28, 9)[:-1]], 8, closed=True)
        cv.poly(pts + [0, 2.5 * S], hexc("#8a6e52"), alpha=0.75)
        cv.poly(pts, ramp(np.array(rng.uniform(0.25, 0.85)), [(0, "#7fb4e0"), (0.5, "#cfe0e0"), (1, "#ffe6b0")]))
        cv.line(spline([(cx - rx * 0.55, cy - ry * 0.3), (cx, cy - ry * 0.5), (cx + rx * 0.55, cy - ry * 0.25)], 6), 2.2 * S, hexc("#fffbea"), alpha=0.8)
    save("walk_road", bake(cv.rgb, cv.a, seed=37, default=0.0, sigma=6))

    # roadside poles and wire
    cv = Cv(hl, wl)
    px_ = np.arange(200, 4200, 620) * S
    for x in px_:
        lean = rng.normal() * 6 * S
        cv.line([(x, 836 * S), (x + lean, 170 * S)], 21 * S, hexc("#4f3c3a"), taper=(0, 0.02))
        cv.line([(x - 6 * S, 836 * S), (x - 4 * S + lean, 170 * S)], 7 * S, hexc("#a8886a"), alpha=0.85, taper=(0, 0))
        cv.line([(x - 62 * S + lean, 236 * S), (x + 62 * S + lean, 232 * S)], 9 * S, hexc("#4f3c3a"), taper=(0, 0))
        for sd in (-54, 0, 54):
            cv.disc(x + lean + sd * S, 226 * S, 5 * S, hexc("#e6e0d0"))
    for i in range(len(px_) - 1):
        for sd in (-54, 54):
            a_ = np.array((px_[i] + sd * S, 228 * S))
            b_ = np.array((px_[i + 1] + sd * S, 228 * S))
            cv.line(spline([a_, (a_ + b_) / 2 + [0, 34 * S], b_], 12), 1.9 * S, hexc("#3c3036"), alpha=0.8, taper=(0, 0))
    save("walk_poles", rgba_of(cv.rgb, cv.a))

    save("walk_grass", grass_strip(int(240 * S), wl, 140 * S, 620, 150 * S, GREEN_GOLD, seed=8, flowers=70))


WALK_SPEED = 232.0  # design px per second on the road layer, matching the stride


def shot_walk(sec, dur, sprite=None):
    fr = Frame()
    d = sec * WALK_SPEED * S
    c = W / 2
    fr.layer("walk_sky", (W + 400 * S) / 2, H / 2)
    fr.layer("walk_cl", (W + 400 * S) / 2 + sec * 6 * S, H / 2)
    fr.layer("walk_far", c + d * 0.3, H / 2)
    top = int(float(load("walk_meta")[0]))
    water_band(fr, load("walk_refl"), top, c + d * 0.42, sec)
    sway(fr, "walk_rice", -(d * 0.55), top, sec, amp=6, k=0.03, speed=2.4)
    fr.layer("walk_road", c + d, H / 2)
    if sprite is not None:
        sprite(fr)
    fr.layer("walk_poles", c + d * 1.45, H / 2)
    sway(fr, "walk_grass", -(d * 1.25), H - 215 * S, sec, amp=22)
    return fr
