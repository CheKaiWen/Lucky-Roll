"""The seven lands. Each bake_* paints the layers of one vista; each shot_* moves the camera over them."""
import numpy as np
from scipy import ndimage as ndi

from core import F32, H, S, W, Cv, clamp01, ease, hexc, lerp, noise, noise1, over_flat, ramp, smooth, spline, stroke_poly, u
from kit import Frame, add_points, glow_disc, load, save
from paint import bake, crown, foliage_target, grass_strip, hill, palm, paint_clouds, ridge, sky, tree_line
from scenes_a import bake_kampung, rgba_of, shot_kampung, sway, water_band

FINE = [dict(r=4.5 * S, aspect=2.1, spacing=3 * S, opacity=0.9, jitter=0.03),
        dict(r=2.2 * S, aspect=2.0, spacing=1.6 * S, opacity=0.85, jitter=0.022, err=0.06)]
FINEST = [dict(r=2.6 * S, aspect=2.0, spacing=1.8 * S, opacity=0.9, jitter=0.025),
          dict(r=1.5 * S, aspect=1.9, spacing=1.1 * S, opacity=0.8, jitter=0.018, err=0.09)]


def stars(h, w, n, seed=1, ymax=0.7):
    rng = np.random.default_rng(seed)
    a = np.zeros((h, w), F32)
    ys = (rng.random(n) ** 1.5 * h * ymax).astype(int)
    xs = rng.integers(0, w, n)
    a[ys, xs] = rng.random(n) ** 3 * 2.4 + 0.15
    b = ndi.gaussian_filter(a, 0.9 * S) * 7 * S * S + ndi.gaussian_filter(a, 0.5) * 0.5
    return clamp01(b)


def bloom(em, sigmas=(6, 22, 70), gains=(0.9, 0.7, 0.55)):
    """Light spilling from an emission picture."""
    out = np.zeros_like(em)
    small = em[::2, ::2]
    for s_, g in zip(sigmas, gains):
        bl = ndi.gaussian_filter(small, (s_ * S / 2, s_ * S / 2, 0))
        bl = np.repeat(np.repeat(bl, 2, 0), 2, 1)[:em.shape[0], :em.shape[1]]
        out = out + bl * g
    return np.clip(out, 0, 1)


def lantern(cv, em, x, y, r, col="#e63f2e", core="#ffd27a", glow=1.0):
    """Paper lantern: lit from inside, ribs, gold caps, a tassel."""
    n = int(r * 2.8) + 5
    x0, y0 = int(x) - n // 2, int(y) - n // 2
    yy, xx = np.mgrid[0:n, 0:n].astype(F32)
    dx, dy = (xx - (x - x0)) / r, (yy - (y - y0)) / (r * 0.88)
    d = np.hypot(dx, dy)
    m = smooth(1.02, 0.96, d)
    c = lerp(hexc(core)[None, None], hexc(col)[None, None], smooth(0.05, 0.92, d)[..., None])
    ribs = 0.5 + 0.5 * np.cos(dx * 7.5 / np.maximum(np.sqrt(np.maximum(1 - dy * dy, 0.06)), 0.2))
    c = c * (1 - ribs[..., None] * 0.2)
    cv.blend(x0, y0, m, c)
    if em is not None:
        em.blend(x0, y0, m, c * glow)
    cw = r * 0.42
    gold = hexc("#d9a441")
    cv.poly([(x - cw, y - r * 0.92), (x + cw, y - r * 0.92), (x + cw * 0.8, y - r * 1.08), (x - cw * 0.8, y - r * 1.08)], gold)
    cv.poly([(x - cw, y + r * 0.82), (x + cw, y + r * 0.82), (x + cw * 0.8, y + r * 0.98), (x - cw * 0.8, y + r * 0.98)], gold)
    cv.line([(x, y + r * 0.98), (x, y + r * 1.7)], max(1.2, r * 0.09), hexc("#c23a2e"), taper=(0, 0.4))


class Lane:
    """One-point street perspective. iz = 1/depth: 1 near the camera, small far away."""

    def __init__(self, vx, vy, hw, gk, tk):
        self.vx, self.vy, self.hw, self.gk, self.tk = vx, vy, hw, gk, tk

    def x(self, side, iz, off=0.0):
        return self.vx + side * (self.hw + off) * iz

    def gy(self, iz):
        return self.vy + self.gk * iz

    def ty(self, iz, k=1.0):
        return self.vy - self.tk * iz * k

    def pt(self, side, iz, v, off=0.0):
        g, t = self.gy(iz), self.ty(iz)
        return (self.x(side, iz, off), g + (t - g) * v)

    def quad(self, side, a, b, v0, v1, off=0.0):
        return [self.pt(side, a, v0, off), self.pt(side, b, v0, off), self.pt(side, b, v1, off), self.pt(side, a, v1, off)]


# ------------------------------------------------------------------ 1 China: lantern night market
def _cn_house(cv, em, x, w_, base, h_, rng, wall, mark=True):
    """Two-storey canal shop-house seen from the front."""
    q = h_ / (300 * S)
    cv.poly([(x, base), (x + w_, base), (x + w_, base - h_), (x, base - h_)], hexc(wall))
    # shop front, lit from inside
    y0, y1 = base - h_ * 0.46, base
    yy = np.arange(int(y1 - y0) + 2, dtype=F32)[:, None, None] / (y1 - y0)
    n_w = int(w_ * 0.9)
    col = lerp(hexc("#f49a4a")[None, None], hexc("#ffcf84")[None, None], yy) * np.ones((yy.shape[0], n_w, 3), F32)
    mask = np.ones(col.shape[:2], F32)
    cv.blend(int(x + w_ * 0.05), int(y0), mask, col)
    em.blend(int(x + w_ * 0.05), int(y0), mask, col * 0.55)
    for t in (0.35, 0.65):
        px_ = x + w_ * t
        cv.line([(px_, y0), (px_, y1)], 8 * q * S, hexc("#241a26"), taper=(0, 0))
    # stall goods and a keeper or two
    for i in range(int(w_ / (22 * S * q))):
        gx = x + w_ * 0.08 + i * 22 * S * q + rng.normal() * 4 * S
        gh = rng.uniform(16, 46) * q * S
        c = hexc(("#7a3a34", "#3f3048", "#a85a30", "#5a2a30")[int(rng.integers(0, 4))])
        cv.poly([(gx, y1 - 2 * S), (gx + 14 * q * S, y1 - 2 * S), (gx + 14 * q * S, y1 - gh), (gx, y1 - gh)], c)
    cv.line([(x + w_ * 0.05, y1 - 60 * q * S), (x + w_ * 0.95, y1 - 60 * q * S)], 3.5 * q * S, hexc("#4a2a2a"), alpha=0.9, taper=(0, 0))
    for i in range(int(rng.integers(1, 3))):
        fx = x + rng.uniform(0.15, 0.85) * w_
        fy = y1 - 4 * S
        fh = rng.uniform(70, 96) * q * S
        cv.poly(spline([(fx - fh * 0.15, fy), (fx - fh * 0.18, fy - fh * 0.62), (fx + fh * 0.18, fy - fh * 0.62), (fx + fh * 0.15, fy)], 4, closed=True), hexc("#231a2a"))
        cv.disc(fx, fy - fh * 0.76, fh * 0.13, hexc("#231a2a"))
    # awning
    cv.poly([(x - 6 * S, y0 - 8 * S), (x + w_ + 6 * S, y0 - 8 * S), (x + w_ + 16 * S, y0 + 24 * q * S), (x - 16 * S, y0 + 24 * q * S)], hexc("#8c2c30"))
    cv.line([(x - 16 * S, y0 + 24 * q * S), (x + w_ + 16 * S, y0 + 24 * q * S)], 3 * S, hexc("#3a1a24"), taper=(0, 0))
    # upper paper windows
    uy0, uy1 = base - h_ * 0.9, base - h_ * 0.56
    wins = 2 if w_ < 320 * S else 3
    for i in range(wins):
        wx0 = x + w_ * (0.08 + i * 0.86 / wins)
        wx1 = wx0 + w_ * 0.86 / wins * 0.82
        cv.poly([(wx0, uy0), (wx1, uy0), (wx1, uy1), (wx0, uy1)], hexc("#f3b562"))
        em.poly([(wx0, uy0), (wx1, uy0), (wx1, uy1), (wx0, uy1)], hexc("#b0682c"))
        for t in np.linspace(0, 1, 7)[1:-1]:
            cv.line([(lerp(wx0, wx1, t), uy0), (lerp(wx0, wx1, t), uy1)], 2 * S, hexc("#3a2428"), alpha=0.85, taper=(0, 0))
        for t in (0.33, 0.66):
            cv.line([(wx0, lerp(uy0, uy1, t)), (wx1, lerp(uy0, uy1, t))], 2 * S, hexc("#3a2428"), alpha=0.85, taper=(0, 0))
        cv.line(np.array([(wx0, uy0), (wx1, uy0), (wx1, uy1), (wx0, uy1), (wx0, uy0)]), 4 * S, hexc("#241a26"), taper=(0, 0))
    # balcony rail
    cv.line([(x, base - h_ * 0.52), (x + w_, base - h_ * 0.52)], 6 * S, hexc("#241a26"), taper=(0, 0))
    # roof with lifted corners
    ey = base - h_
    n = 30
    tt = np.linspace(-1, 1, n)
    eave = np.stack([x + w_ / 2 + tt * (w_ / 2 + 34 * S), ey - np.abs(tt) ** 4 * 40 * q * S], 1)
    ridge_ = np.stack([x + w_ / 2 + tt * (w_ / 2 - 26 * S), ey - 118 * q * S - np.abs(tt) ** 5 * 26 * q * S], 1)
    cv.poly(np.vstack([eave, ridge_[::-1]]), hexc("#2c2f4a"))
    for i in range(int(w_ / (9 * S))):
        t = i / int(w_ / (9 * S))
        k = int(t * (n - 1))
        cv.line([eave[k], ridge_[k]], 2.2 * S, hexc("#4b5072"), alpha=0.7, taper=(0, 0))
    cv.line(eave, 8 * S, hexc("#14141f"), taper=(0, 0))
    cv.line(ridge_, 8 * S, hexc("#14141f"), taper=(0, 0))
    cv.line(eave + [0, 6 * S], 4 * S, hexc("#c8703a"), alpha=0.65, taper=(0.04, 0.04))
    # eave lanterns
    for t in (0.14, 0.5, 0.86):
        lx = x + w_ * t
        cv.line([(lx, ey + 2 * S), (lx, ey + 22 * S)], 1.6 * S, hexc("#14141f"), taper=(0, 0))
        lantern(cv, em, lx, ey + 42 * S, 22 * S * q)
    if mark:
        bx = x + w_ * 0.5
        cv.poly([(bx - 26 * S, base - h_ * 0.55), (bx + 26 * S, base - h_ * 0.55), (bx + 26 * S, base - h_ * 0.33), (bx - 26 * S, base - h_ * 0.33)], hexc("#c8322c"))
        cy_ = base - h_ * 0.44
        cv.line(spline([(bx - 3 * S, cy_ - 15 * S), (bx - 8 * S, cy_ + 2 * S), (bx - 17 * S, cy_ + 14 * S)], 5), 4.2 * S, hexc("#ffd65c"), taper=(0.1, 0.5))
        cv.line(spline([(bx + 5 * S, cy_ - 15 * S), (bx + 8 * S, cy_ + 2 * S), (bx + 18 * S, cy_ + 13 * S)], 5), 4.2 * S, hexc("#ffd65c"), taper=(0.1, 0.5))


def bake_china():
    rng = np.random.default_rng(41)
    hl, wl = H + int(40 * S), W + int(300 * S)
    qy = 690 * S
    s = sky(hl, wl, [(0, "#0b1033"), (0.3, "#16205a"), (0.46, "#3a2f78"), (0.56, "#90406f"), (0.64, "#e07a5a")], seed=40, wash=0.03)
    s = s + stars(hl, wl, 800, seed=40, ymax=0.42)[..., None] * hexc("#fff4d6") * 0.85
    em = Cv(hl, wl)
    cvb = Cv(hl, wl)
    cvb.rgb[:] = s
    cvb.a[:] = 1
    # far hills and a pagoda
    top = ridge(wl, 400 * S, 26 * S, 300 * S, 43, big=26 * S)
    rgb, a, _ = hill(hl, wl, top, [(0, "#1c1f52"), (1, "#3f3470")], seed=43, depth=120, base=0.5)
    cvb.blend(0, 0, a, rgb)
    px_, py_ = 300 * S, 400 * S
    for i in range(6):
        wd = (86 - i * 11) * S
        y = py_ - i * 42 * S
        cvb.poly([(px_ - wd * 0.6, y), (px_ + wd * 0.6, y), (px_ + wd * 0.6, y - 28 * S), (px_ - wd * 0.6, y - 28 * S)], hexc("#20204e"))
        cvb.poly(spline([(px_ - wd, y - 22 * S), (px_, y - 44 * S), (px_ + wd, y - 22 * S)], 6), hexc("#191a44"))
        cvb.disc(px_ - wd * 0.2, y - 12 * S, 2.6 * S, hexc("#ffb45e"))
        em.disc(px_ - wd * 0.2, y - 12 * S, 3.4 * S, hexc("#ff9a4a"))
    # the Nian rising behind the roofs
    cx, cy = 1140 * S, 250 * S
    body = spline(np.array([(-720, 420), (-600, 150), (-430, 60), (-300, -40), (-270, -200), (-340, -330), (-190, -240), (-90, -205), (90, -205), (190, -240), (340, -330),
                            (270, -200), (300, -40), (430, 60), (600, 150), (720, 420)]) * S + [cx, cy], 8)
    cvb.poly(np.vstack([body, [(cx + 720 * S, cy + 700 * S), (cx - 720 * S, cy + 700 * S)]]), hexc("#15143c"), alpha=0.96)
    for sd in (-1, 1):
        ex, ey = cx + sd * 112 * S, cy - 96 * S
        eye = spline([(ex - sd * 48 * S, ey + 8 * S), (ex, ey - 15 * S), (ex + sd * 46 * S, ey - 13 * S), (ex, ey + 12 * S)], 6, closed=True)
        cvb.poly(eye, hexc("#ffc14a"))
        em.poly(eye, hexc("#ff8a2a"))
        cvb.disc(ex, ey - 2 * S, 8.5 * S, hexc("#2a1020"))
    for i in range(7):
        tx = cx + (i - 3) * 38 * S
        cvb.poly([(tx - 12 * S, cy - 18 * S), (tx + 12 * S, cy - 18 * S), (tx, cy + 18 * S + abs(i - 3) * -3 * S)], hexc("#d8cfe0"), alpha=0.75)
    save("cn_far", bake(cvb.rgb, cvb.a, passes=FINE, seed=41, default=0.2)[..., :3])
    # the street along the quay
    cvh = Cv(hl, wl)
    x = -60 * S
    walls = ("#33283a", "#3a2a38", "#2c2638", "#3c2c3c")
    i = 0
    while x < wl:
        w_ = rng.uniform(270, 380) * S
        h_ = rng.uniform(270, 340) * S
        _cn_house(cvh, em, x, w_, qy, h_, rng, walls[i % 4], mark=(i % 2 == 0))
        x += w_ + rng.uniform(2, 18) * S
        i += 1
    # stone quay
    cvh.poly([(-10, qy), (wl + 10, qy), (wl + 10, qy + 26 * S), (-10, qy + 26 * S)], hexc("#54506c"))
    for xx in np.arange(0, wl, 66 * S):
        cvh.line([(xx, qy), (xx + 2 * S, qy + 26 * S)], 2 * S, hexc("#2a2840"), alpha=0.7, taper=(0, 0))
    cvh.line([(-10, qy + 1 * S), (wl + 10, qy + 1 * S)], 3 * S, hexc("#c8905a"), alpha=0.8, taper=(0, 0))
    save("cn_h", bake(cvh.rgb, cvh.a, passes=FINEST, seed=42, overflow=1.4, under=1.2, detail=0.25))
    # lantern strings slung high across the street, near the camera
    cvn = Cv(hl, wl)
    emn = Cv(hl, wl)
    for k, (y0_, sag) in enumerate(((36, 92),)):
        pts = spline([(-60 * S, y0_ * S), (wl * 0.25, (y0_ + sag) * S), (wl * 0.5, y0_ * S), (wl * 0.75, (y0_ + sag) * S), (wl + 60 * S, y0_ * S)], 22)
        cvn.line(pts, 3 * S, hexc("#121122"), taper=(0, 0))
        for t in np.linspace(0.03, 0.97, 15):
            q = pts[int(t * (len(pts) - 1))]
            r_ = 27 * S
            lantern(cvn, emn, q[0], q[1] + r_ * 1.4, r_)
    save("cn_n", rgba_of(cvn.rgb, cvn.a))
    emh = bloom(em.rgb * em.a[..., None])
    save("cn_em", emh)
    save("cn_emn", bloom(emn.rgb * emn.a[..., None]))
    # the canal
    pic = np.clip(over_flat(load("cn_h"), np.asarray(load("cn_far"))) + emh * 0.7, 0, 1)
    wyi = int(qy + 24 * S)
    n = hl - wyi
    rf = np.zeros((n, wl, 3), F32)
    refl = pic[:wyi][::-1]
    rf[:min(n, refl.shape[0])] = refl[:n]
    rf = ndi.gaussian_filter(rf, (4.5 * S, 1.2 * S, 0)) * 0.86 + hexc("#10143a") * 0.1
    save("cn_refl", rf)
    save("cn_meta", np.array([wyi], F32))
    # a sampan with one lamp
    cvb2 = Cv(int(190 * S), int(470 * S))
    hull = spline(np.array([(10, 84), (70, 122), (230, 136), (390, 122), (460, 70), (380, 100), (230, 112), (80, 100)]) * S, 6, closed=True)
    cvb2.poly(hull, hexc("#17162c"))
    cvb2.poly(spline(np.array([(140, 104), (150, 56), (230, 42), (320, 56), (330, 104)]) * S, 6), hexc("#2c2a48"))
    cvb2.line([(70 * S, 40 * S), (74 * S, 112 * S)], 3 * S, hexc("#17162c"), taper=(0, 0))
    lantern(cvb2, Cv(int(190 * S), int(470 * S)), 70 * S, 34 * S, 16 * S)
    save("cn_boat", rgba_of(cvb2.rgb, cvb2.a))


def shot_china(sec, dur):
    p = ease(sec / dur)
    hl, wl = H + 40 * S, W + 300 * S
    fr = Frame()
    fl = 0.93 + 0.07 * np.sin(sec * 7.3) * np.sin(sec * 3.1)
    cam = lerp(-120, 110, p) * S
    c, cy = wl / 2, hl / 2
    y0 = int(cy - H / 2)
    fr.layer("cn_far", c + cam * 0.45, cy)
    x0 = int(c + cam - W / 2)
    fr.layer("cn_h", c + cam, cy)
    fr.add(np.asarray(load("cn_em")[y0:y0 + H, x0:x0 + W]), 0.6 * fl)
    top = int(float(load("cn_meta")[0])) - y0
    water_band(fr, load("cn_refl"), top, c + cam, sec)
    bx = lerp(W * 0.56, W * 0.42, p) - cam * 0.2
    fr.rgba(load("cn_boat"), bx, 820 * S + np.sin(sec * 1.4) * 4 * S)
    x1 = int(c + cam * 1.2 - W / 2)
    fr.layer("cn_n", c + cam * 1.2, cy + np.sin(sec * 1.2) * 3 * S)
    fr.add(np.asarray(load("cn_emn")[y0:y0 + H, x1:x1 + W]), 0.55 * fl)
    return fr


# ------------------------------------------------------------------ 2 Las Vegas: neon in the desert
def seven(cv, x, y, h_, width, col):
    pts = np.array([(x, y), (x + h_ * 0.56, y), (x + h_ * 0.18, y + h_)])
    cv.line(pts, width, col, taper=(0, 0))


def bake_vegas():
    rng = np.random.default_rng(52)
    hl, wl = H + int(40 * S), W + int(200 * S)
    hz = 640 * S
    s = sky(hl, wl, [(0, "#2a1f66"), (0.22, "#58308e"), (0.42, "#c0468e"), (0.53, "#f6805a"), (0.6, "#ffd080")], seed=50, wash=0.022)
    s = s + stars(hl, wl, 260, seed=50, ymax=0.26)[..., None] * 0.8
    save("lv_sky", s)
    cloud_st = [(0.0, "#5a3088"), (0.3, "#8a3f9a"), (0.5, "#c8508e"), (0.72, "#f08a72"), (0.9, "#ffc08a"), (1.0, "#ffe2b0")]
    save("lv_cl", paint_clouds(hl, wl, [(1500 * S, hz - 40 * S, 900 * S, 340 * S), (420 * S, hz - 70 * S, 720 * S, 220 * S), (980 * S, hz - 30 * S, 420 * S, 120 * S, 0.2)],
                               cloud_st, seed=51, light=(0.75, 0.42, 0.4)))
    # mesas far away
    top = ridge(wl, hz - 26 * S, 16 * S, 170 * S, 53, big=20 * S, beta=1.6)
    top = np.round(top / (30 * S)) * 30 * S
    top = ndi.gaussian_filter1d(top, 4 * S)
    rgb, a, _ = hill(hl, wl, top, [(0, "#35215f"), (0.6, "#5a2f78"), (1, "#c0547e")], seed=54, depth=70, base=0.5)
    save("lv_mesa", bake(rgb, a, passes=FINE, seed=54))
    # the city glittering on the horizon, painted as light
    cv = Cv(hl, wl)
    em = Cv(hl, wl)
    bx = 620 * S
    for i in range(46):
        x = bx + rng.normal() * 150 * S
        hh = rng.uniform(26, 150) * S * np.exp(-((x - bx) / (230 * S)) ** 2)
        wd = rng.uniform(10, 26) * S
        y1 = hz + 3 * S
        cv.poly([(x, y1), (x + wd, y1), (x + wd, y1 - hh), (x, y1 - hh)], hexc("#1f1645"))
        col = hexc(("#ff5aa8", "#3fe0e0", "#ffd65c", "#ff8a4a", "#b880ff")[int(rng.integers(0, 5))])
        for _ in range(int(hh / (5 * S))):
            lx, ly = x + rng.uniform(1, wd - 1), y1 - rng.uniform(2, hh)
            cv.disc(lx, ly, 1.3 * S, col, soft=0.6)
            em.disc(lx, ly, 2 * S, col, soft=1.2)
        if i % 5 == 0:
            cv.line([(x + wd / 2, y1 - hh), (x + wd / 2, y1 - hh - 22 * S)], 1.5 * S, hexc("#ff5aa8"))
            em.line([(x + wd / 2, y1 - hh), (x + wd / 2, y1 - hh - 22 * S)], 2.5 * S, hexc("#ff5aa8"))
    save("lv_city", rgba_of(cv.rgb, cv.a))
    save("lv_cityem", bloom(em.rgb * em.a[..., None], sigmas=(3, 12, 42), gains=(1.0, 0.9, 0.9)))
    # desert floor, road to the vanishing point
    cv = Cv(hl, wl)
    yy = np.arange(hl, dtype=F32)[:, None]
    n1 = noise(hl, wl, scale=280 * S, sx=0.25, sy=1.7, seed=55)
    n2 = noise(hl, wl, scale=46 * S, sx=0.3, sy=1.6, seed=56)
    v = clamp01((yy - hz) / (hl - hz)) + n1 * 0.05 + n2 * 0.03
    col = ramp(v, [(0, "#ffb074"), (0.1, "#e0708a"), (0.32, "#9a4a8a"), (0.7, "#4a2d6e"), (1, "#2a1c4e")])
    cv.blend(0, 0, smooth(hz - 1 * S, hz + 1 * S, yy) * np.ones((hl, wl), F32), col)
    vx = 880 * S
    road = np.array([(vx - 3 * S, hz), (vx + 3 * S, hz), (1500 * S, hl + 20 * S), (340 * S, hl + 20 * S)])
    cv.poly(road, hexc("#2c2348"))
    for sd in (-1, 1):
        cv.line([(vx + sd * 2.6 * S, hz), (lerp(340, 1500, (sd + 1) / 2) * S, hl + 20 * S)], 7 * S, hexc("#8a5a9a"), alpha=0.6, taper=(1, 0))
    for i in range(14):
        t0 = (i / 13) ** 2.2
        t1 = t0 + 0.04 + t0 * 0.09
        xa, ya = lerp(vx, 920 * S, t0), lerp(hz, hl, t0)
        xb, yb = lerp(vx, 920 * S, t1), lerp(hz, hl, t1)
        cv.poly(stroke_poly(np.array([(xa, ya), (xb, yb)]), [lerp(1, 14, t0) * S, lerp(1, 14, t1) * S]), hexc("#ffd080"))
    # Joshua trees and scrub
    def joshua(x, y, h_):
        trunk = spline([(x, y), (x + h_ * 0.02, y - h_ * 0.5), (x - h_ * 0.02, y - h_ * 0.62)], 6)
        cv.line(trunk, h_ * 0.08, hexc("#231a3f"), taper=(0, 0.2))
        for ang, ln in ((-2.3, 0.42), (-1.9, 0.36), (-1.2, 0.4), (-0.7, 0.34), (-1.55, 0.4)):
            e = trunk[-1] + np.array([np.cos(ang), np.sin(ang)]) * h_ * ln
            b = spline([trunk[-1], (trunk[-1] + e) / 2 + [np.cos(ang) * h_ * 0.08, h_ * 0.05], e], 6)
            cv.line(b, h_ * 0.05, hexc("#231a3f"), taper=(0, 0.2))
            for _ in range(16):
                a2 = rng.uniform(0, 6.28)
                cv.line([e, e + np.array([np.cos(a2), np.sin(a2)]) * h_ * rng.uniform(0.06, 0.13)], h_ * 0.012 + 1, hexc("#3a2a5e"), taper=(0, 0.8))
    for x, y, h_ in ((180, 770, 240), (1590, 700, 110), (1250, 676, 60), (420, 678, 54), (1760, 730, 170), (70, 690, 80)):
        joshua(x * S, y * S, h_ * S)
    for i in range(70):
        x, y = rng.uniform(0, wl), rng.uniform(hz + 10 * S, hl)
        if abs(x - lerp(vx, 920 * S, (y - hz) / (hl - hz))) < (y - hz) * 0.55 + 12 * S:
            continue
        k = (y - hz) / (hl - hz)
        foliage_target(cv, crown(x, y, lerp(8, 60, k) * S, lerp(4, 24, k) * S, rng, n=7, r0=0.5),
                       [(0, "#1e1740"), (0.6, "#3a2a5e"), (1, "#a0507e")], seed=int(i * 5 + 3), light=(0.7, 0.4, 0.4), warp_px=2)
    save("lv_floor", bake(cv.rgb, cv.a, passes=FINE, seed=55, default=0.0))
    # roadside sign, the only thing awake for miles
    cv = Cv(hl, wl)
    em0, em1, em2 = Cv(hl, wl), Cv(hl, wl), Cv(hl, wl)
    x0, y0 = 1290 * S, 120 * S
    cv.line([(x0 + 200 * S, 860 * S), (x0 + 196 * S, y0 + 300 * S)], 26 * S, hexc("#231a3f"), taper=(0, 0))
    cv.line([(x0 + 188 * S, 860 * S), (x0 + 186 * S, y0 + 300 * S)], 6 * S, hexc("#7a4a8a"), alpha=0.8, taper=(0, 0))
    board = [(x0, y0 + 40 * S), (x0 + 420 * S, y0), (x0 + 450 * S, y0 + 290 * S), (x0 + 16 * S, y0 + 310 * S)]
    cv.poly(board, hexc("#2c1d55"))
    cv.line(np.vstack([board, board[:1]]), 9 * S, hexc("#5a2f88"), taper=(0, 0))
    bulbs = np.array(board + board[:1])
    for i in range(4):
        a_, b_ = bulbs[i], bulbs[i + 1]
        n = int(np.hypot(*(b_ - a_)) / (28 * S))
        for j in range(n):
            p = a_ + (b_ - a_) * (j + 0.5) / n
            cv.disc(p[0], p[1], 5.5 * S, hexc("#fff0c0"))
            [em0, em1, em2][(i * n + j) % 3].disc(p[0], p[1], 6.5 * S, hexc("#ffd080"))
    for i in range(3):
        wx, wy = x0 + (58 + i * 122) * S, y0 + (72 - i * 8) * S
        win = [(wx, wy + 8 * S), (wx + 104 * S, wy), (wx + 110 * S, wy + 170 * S), (wx + 6 * S, wy + 176 * S)]
        cv.poly(win, hexc("#fff0d6"))
        cv.line(np.vstack([win, win[:1]]), 4 * S, hexc("#d9a441"), taper=(0, 0))
        seven(cv, wx + 22 * S, wy + 32 * S, 118 * S, 19 * S, hexc("#e0362e"))
        seven(em1 if i == 1 else em0, wx + 22 * S, wy + 32 * S, 118 * S, 22 * S, hexc("#ff4a3a"))
    # a neon arrow
    arr = spline([(x0 - 30 * S, y0 + 40 * S), (x0 - 92 * S, y0 + 170 * S), (x0 - 40 * S, y0 + 320 * S), (x0 + 150 * S, y0 + 392 * S)], 8)
    head_ = [(x0 + 104 * S, y0 + 344 * S), (x0 + 196 * S, y0 + 408 * S), (x0 + 96 * S, y0 + 432 * S)]
    for e in (cv, em0, em1, em2):
        col_, w_ = (hexc("#fff6d8"), 11 * S) if e is cv else (hexc("#36e0e0"), 17 * S)
        e.line(arr, w_, col_, taper=(0, 0))
        e.line(np.array(head_), w_, col_, taper=(0, 0))
    save("lv_sign", bake(cv.rgb, cv.a, passes=FINEST, seed=57, overflow=1.5, under=1.2, detail=0.5))
    for i, e in enumerate((em0, em1, em2)):
        save("lv_em%d" % i, bloom(e.rgb * e.a[..., None], sigmas=(4, 16, 60), gains=(1.0, 0.8, 0.7)))


def shot_vegas(sec, dur):
    p = ease(sec / dur)
    hl, wl = H + 40 * S, W + 200 * S
    cam = lerp(-60, 60, p) * S
    cy = hl / 2
    c = wl / 2
    fr = Frame()
    fr.layer("lv_sky", c + cam * 0.1, cy)
    fr.layer("lv_cl", c + cam * 0.2 + sec * 3 * S, cy)
    fr.layer("lv_mesa", c + cam * 0.3, cy)
    fr.layer("lv_city", c + cam * 0.34, cy)
    x0 = int(c + cam * 0.34 - W / 2)
    y0 = int(cy - H / 2)
    tw = 0.82 + 0.18 * np.sin(sec * 9) * np.sin(sec * 5.3)
    fr.add(np.asarray(load("lv_cityem")[y0:y0 + H, x0:x0 + W]), 0.9 * tw)
    fr.layer("lv_floor", c + cam * 0.6, cy)
    fr.layer("lv_sign", c + cam, cy)
    x1 = int(c + cam - W / 2)
    step = int(sec * 6) % 3
    flick = 1.0 if (sec * 24) % 37 > 2 else 0.5
    fr.add(np.asarray(load("lv_em%d" % step)[y0:y0 + H, x1:x1 + W]), 0.95 * flick)
    return fr


# ------------------------------------------------------------------ 3 Japan: mountain temple
def cedar(cv, x, base, top, wd, rng, col="#3a2a2c", lit="#8a5a44"):
    for off, w_, c_ in ((0, 1.0, col), (-wd * 0.26, 0.28, lit), (wd * 0.22, 0.14, "#1f1a26")):
        cv.poly(stroke_poly(np.array([(x + off, base), (x + off * 0.8, (base + top) / 2), (x + off * 0.5, top)]), [wd * w_, wd * w_ * 0.85, wd * w_ * 0.55]), hexc(c_))
    for _ in range(int((base - top) / (10 * S))):
        y = rng.uniform(top, base)
        xo = rng.uniform(-0.42, 0.42) * wd
        ln = rng.uniform(30, 120) * S
        cv.line([(x + xo, y), (x + xo + rng.normal() * 2 * S, y + ln)], rng.uniform(1, 2.4) * S, hexc("#1f1a26"), alpha=0.45, taper=(0.3, 0.3))


def maple(cv, cx, cy, rx, ry, rng, seed):
    st = [(0, "#4a1626"), (0.35, "#8f2630"), (0.62, "#c8402e"), (0.82, "#e87a36"), (1, "#ffbc5e")]
    foliage_target(cv, crown(cx, cy, rx, ry, rng, n=120, r0=0.24), st, seed=seed, fine=0.55, warp_px=3)


def shrine_roof(cv, cx, y, w_, h_, col="#3b3f4f"):
    """A broad temple roof with deep, gently lifted eaves."""
    n = 26
    xs = np.linspace(-1, 1, n)
    ev = np.stack([cx + xs * w_ / 2, y - np.abs(xs) ** 3.2 * h_ * 0.34], 1)
    rd = np.stack([cx + xs * w_ * 0.25, y - h_ + np.abs(xs) ** 2 * h_ * 0.02], 1)
    cv.poly(np.vstack([ev, rd[::-1]]), hexc(col))
    for t in np.linspace(0.02, 0.98, 46):
        i = int(t * (n - 1))
        cv.line([ev[i], rd[i]], 1.8 * S, hexc("#5f6478"), alpha=0.7, taper=(0, 0))
    cv.line(ev, 7 * S, hexc("#23252f"), taper=(0, 0))
    cv.line(rd, 8 * S, hexc("#2a2c38"), taper=(0, 0))
    cv.line(ev + [0, -3 * S], 2 * S, hexc("#c8c2b0"), alpha=0.4, taper=(0.1, 0.1))


def bake_japan():
    rng = np.random.default_rng(61)
    ht, wl = int(1700 * S), W + int(160 * S)
    s = sky(ht, wl, [(0, "#8fb8cf"), (0.3, "#bcd2d4"), (0.55, "#ebe2c8"), (0.8, "#f6d2a4")], seed=60, wash=0.012)
    save("jp_sky", s)
    for i, (y, c0, c1, seed) in enumerate(((560, "#8ea6b8", "#b6c4c6", 62), (690, "#6f8ea0", "#9db4b4", 63), (830, "#4f7a80", "#86a69a", 64))):
        top = ridge(wl, y * S, 34 * S, 260 * S, seed, big=48 * S)
        rgb, a, _ = hill(ht, wl, top, [(0, c0), (1, c1)], seed=seed, depth=150, base=0.5)
        mist = u(noise(ht, wl, scale=340 * S, sx=0.3, sy=1.7, seed=seed + 10))
        fall = smooth(top.mean(), top.mean() + 240 * S, np.arange(ht, dtype=F32)[:, None])
        rgb = lerp(rgb, hexc("#f2e8d6")[None, None], (clamp01(fall * (0.7 + mist * 0.6)))[..., None])
        save("jp_mt%d" % i, bake(rgb, a, passes=FINE, seed=seed, default=0.0))
    # bell pavilion at the head of the steps
    cv = Cv(ht, wl)
    cx = wl * 0.5
    py = 760 * S
    pw, ph = 330 * S, 260 * S
    cv.poly([(cx - pw * 0.62, py + 16 * S), (cx + pw * 0.62, py + 16 * S), (cx + pw * 0.72, py + 44 * S), (cx - pw * 0.72, py + 44 * S)], hexc("#8d8a84"))
    for sd in (-1, -0.34, 0.34, 1):
        x = cx + sd * pw * 0.5
        cv.poly(stroke_poly(np.array([(x - sd * 14 * S, py + 20 * S), (x, py - ph)]), [17 * S, 13 * S]), hexc("#4a3030"))
    cv.line([(cx - pw * 0.55, py - ph + 26 * S), (cx + pw * 0.55, py - ph + 26 * S)], 11 * S, hexc("#3a2428"), taper=(0, 0))
    cv.line([(cx - pw * 0.5, py - ph * 0.42), (cx + pw * 0.5, py - ph * 0.42)], 7 * S, hexc("#3a2428"), alpha=0.8, taper=(0, 0))
    bell = spline([(cx - 46 * S, py - ph + 56 * S), (cx - 52 * S, py - ph + 110 * S), (cx - 66 * S, py - 30 * S), (cx + 66 * S, py - 30 * S), (cx + 52 * S, py - ph + 110 * S), (cx + 46 * S, py - ph + 56 * S)], 6, closed=True)
    cv.poly(bell, hexc("#4f6a60"))
    cv.poly(spline([(cx + 6 * S, py - ph + 58 * S), (cx + 14 * S, py - ph + 110 * S), (cx + 32 * S, py - 34 * S), (cx + 64 * S, py - 34 * S), (cx + 50 * S, py - ph + 110 * S), (cx + 44 * S, py - ph + 58 * S)], 6, closed=True), hexc("#2f4a48"), alpha=0.9)
    for yy_ in (py - ph + 92 * S, py - ph + 132 * S):
        cv.line([(cx - 54 * S, yy_), (cx + 54 * S, yy_)], 2.2 * S, hexc("#25383a"), alpha=0.9, taper=(0, 0))
    cv.line([(cx, py - ph + 34 * S), (cx, py - ph + 58 * S)], 11 * S, hexc("#2a2830"), taper=(0, 0))
    shrine_roof(cv, cx, py - ph + 6 * S, pw * 1.5, 170 * S)
    # steps, wide near the camera and vanishing into the pavilion
    n = 34
    top_y, bot_y = py + 44 * S, ht + 10 * S
    for i in range(n):
        a0 = (i / n) ** 1.6
        a1 = ((i + 1) / n) ** 1.6
        y0, y1 = lerp(top_y, bot_y, a0), lerp(top_y, bot_y, a1)
        w0, w1 = lerp(150, 760, a0) * S, lerp(150, 760, a1) * S
        ym = lerp(y0, y1, 0.42)
        tread = np.clip(hexc("#c6b8a0") * (1 + rng.normal() * 0.05), 0, 1)
        riser = np.clip(hexc("#6a6470") * (1 + rng.normal() * 0.06), 0, 1)
        cv.poly([(cx - w0, y0), (cx + w0, y0), (cx + lerp(w0, w1, 0.42), ym), (cx - lerp(w0, w1, 0.42), ym)], tread)
        cv.poly([(cx - lerp(w0, w1, 0.42), ym), (cx + lerp(w0, w1, 0.42), ym), (cx + w1, y1), (cx - w1, y1)], riser)
        cv.line([(cx - w0, y0 + 1), (cx + w0, y0 + 1)], 1.6 * S, hexc("#3a3a3e"), alpha=0.5, taper=(0, 0))
    moss = [(0, "#2a4a34"), (0.5, "#4f7a3a"), (1, "#9ab65a")]
    puffs = []
    for i in range(420):
        t = rng.random()
        y = lerp(top_y, bot_y, t)
        sd = rng.choice([-1, 1])
        x = cx + sd * lerp(150, 760, t) * S * rng.uniform(0.82, 1.08)
        puffs.append((x, y, lerp(6, 24, t) * S * rng.uniform(0.7, 1.3)))
    foliage_target(cv, puffs, moss, seed=65, warp_px=3)
    # stone lanterns flanking the steps
    for sd in (-1, 1):
        lx, ly, k = cx + sd * 370 * S, 1300 * S, 1.0
        stone = "#8c8880"
        cv.poly([(lx - 14 * S, ly), (lx + 14 * S, ly), (lx + 11 * S, ly - 120 * S), (lx - 11 * S, ly - 120 * S)], hexc(stone))
        cv.poly([(lx - 30 * S, ly - 120 * S), (lx + 30 * S, ly - 120 * S), (lx + 26 * S, ly - 130 * S), (lx - 26 * S, ly - 130 * S)], hexc("#77736c"))
        cv.poly([(lx - 22 * S, ly - 130 * S), (lx + 22 * S, ly - 130 * S), (lx + 22 * S, ly - 178 * S), (lx - 22 * S, ly - 178 * S)], hexc(stone))
        cv.poly([(lx - 11 * S, ly - 136 * S), (lx + 11 * S, ly - 136 * S), (lx + 11 * S, ly - 170 * S), (lx - 11 * S, ly - 170 * S)], hexc("#ffcf80"))
        shrine_roof(cv, lx, ly - 174 * S, 100 * S, 40 * S, col="#77736c")
    # forest crowding both sides
    for sd in (-1, 1):
        for x, wd in ((560, 74), (720, 112), (900, 92), (1040, 160)):
            cedar(cv, cx + sd * x * S, ht + 40 * S, -40 * S, wd * S, rng)
        for x, y, rx, ry, q in ((480, 860, 220, 170, 1), (640, 640, 300, 220, 2), (860, 500, 380, 280, 3), (1000, 880, 300, 300, 4)):
            foliage_target(cv, crown(cx + sd * x * S, y * S, rx * S, ry * S, rng, n=170, r0=0.22), [(0, "#102a2c"), (0.4, "#1a4238"), (0.7, "#2f6a48"), (1, "#8fb46a")],
                           seed=70 + q + int(sd), fine=0.7)
    maple(cv, cx - 400 * S, 1040 * S, 200 * S, 130 * S, rng, 81)
    maple(cv, cx + 450 * S, 1120 * S, 240 * S, 140 * S, rng, 82)
    maple(cv, cx - 760 * S, 1320 * S, 300 * S, 170 * S, rng, 83)
    save("jp_mid", bake(cv.rgb, cv.a, passes=FINE, seed=66, overflow=1.5, under=1.6, detail=0.12))
    # near branches
    cv = Cv(ht, wl)
    for (x0_, y0_, x1_, y1_) in ((-40, 960, 560, 1110), (wl / S + 40, 1260, 1380, 1390)):
        b = spline([(x0_ * S, y0_ * S), ((x0_ + x1_) / 2 * S, (y0_ + y1_) / 2 * S + 40 * S), (x1_ * S, y1_ * S)], 12)
        cv.line(b, np.linspace(24, 4, len(b)) * S, hexc("#3a2428"), taper=(0, 0.1))
        for t in np.linspace(0.25, 1, 9):
            p = b[int(t * (len(b) - 1))]
            maple(cv, p[0], p[1] - 10 * S, 120 * S, 74 * S, rng, int(p[0]) % 500 + 90)
    near = rgba_of(cv.rgb, cv.a)
    save("jp_near", near)
    mist = u(noise(ht, wl * 2, scale=460 * S, sx=0.3, sy=1.5, seed=88))
    save("jp_mist", mist)


def shot_japan(sec, dur):
    p = ease(sec / dur)
    ht, wl = int(1700 * S), W + 160 * S
    cy = lerp(ht - H / 2, H / 2 + 300 * S, p)
    c = wl / 2
    fr = Frame()
    fr.layer("jp_sky", c, cy)
    for i, par in enumerate((0.94, 0.9, 0.86)):
        fr.layer("jp_mt%d" % i, c + sec * (i + 1) * 0.6 * S, cy + (ht / 2 - cy) * (1 - par))
    fr.layer("jp_mid", c, cy)
    # drifting mist in front of the temple
    m = load("jp_mist")
    off = int(sec * 26 * S)
    y0 = int(cy - H / 2)
    y1 = min(y0 + H, m.shape[0])
    mm = np.asarray(m[y0:y1, off:off + W])
    band = smooth(1000 * S, 760 * S, np.arange(y0, y1, dtype=F32))[:, None] * smooth(420 * S, 720 * S, np.arange(y0, y1, dtype=F32))[:, None]
    a = (clamp01(mm * 1.4 - 0.25) * band * 0.75)[..., None]
    fr.img[:y1 - y0] = fr.img[:y1 - y0] * (1 - a) + hexc("#f4ebdc") * a
    fr.layer("jp_near", c + np.sin(sec * 0.8) * 5 * S, cy * 1.0 + (cy - (ht - H / 2)) * 0.24)
    # falling leaves
    rng = np.random.default_rng(6)
    n = 60
    x0 = rng.uniform(0, W, n)
    sp = rng.uniform(60, 130, n) * S
    ph = rng.uniform(0, 1, n)
    sz = rng.uniform(3, 9, n) * S
    cols = [hexc("#e0502e"), hexc("#f6983e"), hexc("#ffd56a"), hexc("#a82c2e")]
    for i in range(n):
        y = ((ph[i] * (H + 80 * S) + sp[i] * sec) % (H + 80 * S)) - 40 * S
        x = (x0[i] + np.sin(sec * 1.3 + i) * 30 * S + sec * 26 * S) % W
        fl = abs(np.sin(sec * 3 + i))
        xi, yi = int(x), int(y)
        w_, h_ = max(int(sz[i]), 1), max(int(sz[i] * (0.3 + fl * 0.7)), 1)
        if 0 <= yi < H - h_ and 0 <= xi < W - w_:
            fr.img[yi:yi + h_, xi:xi + w_] = cols[i % 4]
    return fr


# ------------------------------------------------------------------ 4 Malaysia: dusk over the kampung
def bake_malaysia():
    bake_kampung("kdsk", dusk=True)


def shot_malaysia(sec, dur):
    fr = shot_kampung(sec, dur, "kdsk", leaf=False)
    rng = np.random.default_rng(9)
    n = 70
    xs = rng.uniform(0, W, n) + np.sin(sec * 0.9 + rng.uniform(0, 6, n)) * 26 * S
    ys = rng.uniform(560, 1020, n) * S + np.sin(sec * 0.7 + rng.uniform(0, 6, n)) * 16 * S
    amt = clamp01(np.sin(sec * 2.4 + rng.uniform(0, 6, n))) ** 2
    add_points(fr.img, xs, ys, glow_disc(max(9 * S, 3)), hexc("#e8ff8a"), amt)
    return fr


# ------------------------------------------------------------------ 5 India: kolam street
def mirror_curves(m, n, rng, mirrors=0.16):
    """Trace mirror curves on an m x n dot grid: the rule behind kolam and knotwork."""
    W_, H_ = 2 * m, 2 * n
    mir = {}
    for i in range(1, W_):
        for j in range(1, H_):
            if (i + j) % 2 == 1 and rng.random() < mirrors:
                mir[(i, j)] = "h" if i % 2 == 0 else "v"
    seen, curves = set(), []
    for sx_ in range(1, W_, 2):
        for sy_ in (0,):
            for dx0 in (1, -1):
                x, y, dx, dy = sx_, sy_, dx0, 1
                if (x, y, dx, dy) in seen:
                    continue
                pts = []
                for _ in range(40000):
                    if (x, y, dx, dy) in seen:
                        break
                    seen.add((x, y, dx, dy))
                    pts.append((x, y))
                    x += dx
                    y += dy
                    if x <= 0 or x >= W_:
                        dx = -dx
                    if y <= 0 or y >= H_:
                        dy = -dy
                    t = mir.get((x, y))
                    if t == "h":
                        dy = -dy
                    elif t == "v":
                        dx = -dx
                if len(pts) > 3:
                    curves.append(np.array(pts, np.float64))
    return curves


def house_front(cv, x0, x1, base, top, col, trim, rng, roof="#b0603e"):
    """A low Tamil street house: painted wall, veranda pillars, tiled roof, carved door."""
    cv.poly([(x0, base), (x1, base), (x1, top), (x0, top)], hexc(col))
    w_ = x1 - x0
    h_ = base - top
    cv.poly([(x0 - 8 * S, base), (x1 + 8 * S, base), (x1 + 16 * S, base + h_ * 0.09), (x0 - 16 * S, base + h_ * 0.09)], hexc("#cdb99c"))
    cv.poly([(x0 - 4 * S, base - 2), (x1 + 4 * S, base - 2), (x1 + 4 * S, base + 6 * S), (x0 - 4 * S, base + 6 * S)], hexc(trim))
    door = (x0 + w_ * 0.42, x0 + w_ * 0.58)
    cv.poly([(door[0], base), (door[1], base), (door[1], top + h_ * 0.34), (door[0], top + h_ * 0.34)], hexc("#5a3428"))
    cv.line([((door[0] + door[1]) / 2, base), ((door[0] + door[1]) / 2, top + h_ * 0.34)], 2 * S, hexc("#2a1a20"), alpha=0.8, taper=(0, 0))
    for wx in (0.14, 0.72):
        a_, b_ = x0 + w_ * wx, x0 + w_ * (wx + 0.14)
        cv.poly([(a_, base - h_ * 0.34), (b_, base - h_ * 0.34), (b_, base - h_ * 0.68), (a_, base - h_ * 0.68)], hexc("#37425a"))
        for k in range(1, 4):
            cv.line([(lerp(a_, b_, k / 4), base - h_ * 0.34), (lerp(a_, b_, k / 4), base - h_ * 0.68)], 2.4 * S, hexc(trim), taper=(0, 0))
    ey = top + h_ * 0.14
    cv.poly([(x0 - 30 * S, ey), (x1 + 30 * S, ey), (x1 + 8 * S, top - h_ * 0.22), (x0 - 8 * S, top - h_ * 0.22)], hexc(roof))
    for i in range(int(w_ / (11 * S))):
        t = i / int(w_ / (11 * S))
        cv.line([(lerp(x0 - 30 * S, x1 + 30 * S, t), ey), (lerp(x0 - 8 * S, x1 + 8 * S, t), top - h_ * 0.22)], 2 * S, hexc("#6a3428"), alpha=0.55, taper=(0, 0))
    cv.line([(x0 - 30 * S, ey), (x1 + 30 * S, ey)], 5 * S, hexc("#4a2a2a"), taper=(0, 0))
    for px_ in np.linspace(x0 + 6 * S, x1 - 6 * S, 5):
        cv.line([(px_, base), (px_, ey)], 11 * S, hexc("#efe2c8"), taper=(0, 0))
        cv.line([(px_ + 3.5 * S, base), (px_ + 3.5 * S, ey)], 3.4 * S, hexc("#b8a48a"), alpha=0.8, taper=(0, 0))
    # marigold garland across the eaves
    g = spline([(x0 - 8 * S, ey + 8 * S), ((x0 + x1) / 2, ey + 36 * S), (x1 + 8 * S, ey + 8 * S)], 16)
    for p in g[::2]:
        cv.disc(p[0], p[1], 6.5 * S, hexc(("#f6a01e", "#ffc23a", "#f0781e")[int(rng.integers(0, 3))]), soft=2.4 * S)


def bake_india():
    rng = np.random.default_rng(71)
    hl, wl = H + int(40 * S), W + int(200 * S)
    s = sky(hl, wl, [(0, "#6aa8dc"), (0.24, "#b4cfe2"), (0.4, "#f8dcc2"), (0.52, "#ffc998")], seed=70, wash=0.014)
    save("in_sky", s)
    save("in_cl", paint_clouds(hl, wl, [(1400 * S, 470 * S, 760 * S, 220 * S, 0.05), (360 * S, 430 * S, 640 * S, 170 * S, 0.08)],
                               [(0, "#a08ac8"), (0.3, "#d0a8c8"), (0.55, "#fbcdb8"), (0.8, "#ffe6c8"), (1, "#fffbf0")], seed=71, light=(0.6, -0.5, 0.45)))
    gy = 690 * S
    cv = Cv(hl, wl)
    far_st = [(0, "#3f7a70"), (0.6, "#74a884"), (1, "#f0d8a8")]
    top = ridge(wl, 440 * S, 10 * S, 140 * S, 73)
    rgb, a, _ = hill(hl, wl, top, far_st, seed=73, depth=90)
    cv.rgb, cv.a = rgb, a * (1 - smooth(gy + 20 * S, gy + 30 * S, np.arange(hl, dtype=F32)[:, None]))
    xs = np.arange(0, wl, 30 * S)
    tree_line(cv, xs, top[xs.astype(int)] + 6 * S, rng.uniform(50, 110, xs.size) * S, rng, far_st, seed=74)
    cols = [("#3fb2b0", "#c2485a"), ("#f3b6b0", "#3a7f7e"), ("#f4cf62", "#b04a3a"), ("#8fc3e0", "#d0783a"), ("#e8a0b8", "#3a7f7e")]
    x = -90
    for i in range(5):
        wd = rng.uniform(400, 470)
        house_front(cv, x * S, (x + wd) * S, gy, gy - 262 * S, cols[i][0], cols[i][1], rng)
        x += wd + 34
    save("in_street", bake(cv.rgb, cv.a, passes=FINE, seed=75, overflow=1.4, under=1.2, detail=0.3))
    cv = Cv(hl, wl)
    yy = np.arange(hl, dtype=F32)[:, None]
    n1 = noise(hl, wl, scale=160 * S, sx=0.25, sy=1.7, seed=76)
    v = clamp01((yy - gy) / (hl - gy))
    cv.blend(0, 0, smooth(gy + 22 * S, gy + 26 * S, yy) * np.ones((hl, wl), F32), ramp(v * 0.75 + n1 * 0.06 + 0.15, [(0, "#f6d8b0"), (0.5, "#e6b890"), (1, "#c08f74")]))
    # long soft morning shadows of the pillars
    for i in range(16):
        x0 = (i * 150 - 60) * S
        cv.poly([(x0, gy + 24 * S), (x0 + 26 * S, gy + 24 * S), (x0 - 150 * S, hl), (x0 - 240 * S, hl)], hexc("#b08a84"), alpha=0.18)

    def ground(gu, gv):
        z = lerp(1.0, 3.3, gv)
        return np.stack([wl * 0.44 + gu * 1500 * S / z, gy + 32 * S + (hl - gy + 80 * S) / z - (hl - gy + 80 * S) / 3.3 * gv], -1)

    m, n = 9, 6
    curves = mirror_curves(m, n, rng, mirrors=0.36)
    span = 0.8
    for c in curves:
        sm = spline(c, 7, closed=True)
        gu = (sm[:, 0] / (2 * m) - 0.5) * span
        gv = 0.06 + sm[:, 1] / (2 * n) * 0.88
        sc = ground(gu, gv)
        z = lerp(1.0, 3.3, gv)
        wd = 11 * S / z ** 0.8
        cv.poly(stroke_poly(sc, wd * 1.3) + [0, 2 * S], hexc("#8a6050"), alpha=0.3)
        cv.poly(stroke_poly(sc, wd), hexc("#fffaf0"))
    for i in range(m):
        for j in range(n):
            vv = 0.06 + (2 * j + 1) / (2 * n) * 0.88
            q = ground(np.array([((2 * i + 1) / (2 * m) - 0.5) * span]), np.array([vv]))[0]
            cv.disc(q[0], q[1], 11 * S / lerp(1.0, 3.3, vv) ** 0.8, hexc("#fffaf0"))
    for _ in range(170):
        a_ = rng.uniform(0, 6.28)
        q = ground(np.array([np.cos(a_) * 0.47]), np.array([0.5 + np.sin(a_) * 0.52]))[0]
        cv.disc(q[0], q[1], rng.uniform(3.5, 8) * S, hexc(("#f6a01e", "#ffc23a", "#e2522e")[int(rng.integers(0, 3))]), soft=1.8 * S)
    save("in_ground", bake(cv.rgb, cv.a, passes=FINEST, seed=77, overflow=1.2, under=1.0, detail=0.5))
    # banyan at the edge of the frame, something patient in its roots
    cv = Cv(hl, wl)
    st = [(0, "#143a3a"), (0.32, "#245a44"), (0.55, "#5a8a4a"), (0.8, "#b8b45a"), (1, "#ffdf9a")]
    tx = 1880 * S
    gr = 800 * S
    trunk = [("#6a564a", 0), ("#4a3e40", 34), ("#8a7460", -46)]
    for col_, off in trunk:
        cv.poly(stroke_poly(np.array([(tx + off * S, gr + 30 * S), (tx + off * 0.7 * S, 520 * S), (tx - 70 * S + off * 0.4 * S, 180 * S)]), [(250 - abs(off) * 2.4) * S, (190 - abs(off) * 2) * S, (130 - abs(off) * 1.6) * S]), hexc(col_))
    for i in range(150):
        x_ = tx + rng.uniform(-130, 130) * S
        y_ = rng.uniform(200, 800) * S
        cv.line(spline([(x_, y_), (x_ + rng.normal() * 8 * S, y_ + 60 * S), (x_ + rng.normal() * 12 * S, y_ + rng.uniform(90, 200) * S)], 5), rng.uniform(2, 9) * S,
                hexc(("#3a3038", "#8a7460", "#54443e", "#a89078")[i % 4]), alpha=0.55, taper=(0.3, 0.4))
    for sd in (-1, 1):
        for k in range(3):
            cv.line(spline([(tx + sd * 90 * S, 700 * S), (tx + sd * (140 + k * 44) * S, 800 * S), (tx + sd * (200 + k * 70) * S, (838 + k * 10) * S)], 7), (46 - k * 10) * S, hexc("#5a4a42"), taper=(0, 0.6))
    limb = spline([(tx - 40 * S, 210 * S), (tx - 300 * S, 150 * S), (tx - 620 * S, 170 * S), (tx - 900 * S, 130 * S)], 8)
    cv.line(limb, np.linspace(70, 16, len(limb)) * S, hexc("#5a4a44"), taper=(0, 0.1))
    for i in range(26):
        t = rng.uniform(0.08, 0.86)
        p_ = limb[int(t * (len(limb) - 1))]
        ln = rng.uniform(150, 620) * S * (1 - t * 0.5)
        r = spline([p_, p_ + [rng.normal() * 14 * S, ln * 0.5], p_ + [rng.normal() * 22 * S, ln]], 8)
        cv.line(r, rng.uniform(2.5, 8) * S, hexc(("#5a4a44", "#6e5a4e", "#4a3e3e")[i % 3]), taper=(0.0, 0.5))
    hx, hy = tx - 470 * S, 210 * S
    cv.line([(hx, 160 * S), (hx, hy + 8 * S)], 4 * S, hexc("#3a3038"), taper=(0, 0))
    cv.poly(spline([(hx - 13 * S, hy), (hx + 13 * S, hy), (hx + 18 * S, hy + 56 * S), (hx + 8 * S, hy + 100 * S), (hx - 8 * S, hy + 100 * S), (hx - 18 * S, hy + 56 * S)], 6, closed=True), hexc("#6a7e96"))
    cv.disc(hx, hy + 114 * S, 14 * S, hexc("#7f94aa"))
    for sd in (-1, 1):
        cv.disc(hx + sd * 5.5 * S, hy + 118 * S, 2.6 * S, hexc("#ffd65c"))
    puffs = []
    for i in range(22):
        puffs += crown(tx + rng.uniform(-1020, 260) * S, rng.uniform(-30, 150) * S, 200 * S, 110 * S, rng, n=30, r0=0.3)
    foliage_target(cv, puffs, st, seed=78, fine=0.8, light=(0.6, -0.6, 0.5))
    save("in_tree", bake(cv.rgb, cv.a, passes=FINE, seed=78, overflow=2))
    save("in_haze", u(noise(hl, wl * 2, scale=420 * S, sx=0.3, sy=1.5, seed=79)))


def shot_india(sec, dur):
    p = ease(sec / dur)
    hl, wl = H + 40 * S, W + 200 * S
    cam = lerp(50, -50, p) * S
    c = wl / 2
    cy = hl / 2
    z = 1 + 0.035 * p
    fr = Frame()
    fr.layer("in_sky", c + cam * 0.1, cy)
    fr.layer("in_cl", c + cam * 0.2 + sec * 4 * S, cy)
    fr.layer("in_street", c + cam * 0.55, cy, z)
    fr.layer("in_ground", c + cam * 0.55, cy, z)
    m = load("in_haze")
    off = int(sec * 22 * S)
    mm = np.asarray(m[20:20 + H, off:off + W])
    yb = smooth(380 * S, 620 * S, np.arange(H, dtype=F32))[:, None] * smooth(800 * S, 640 * S, np.arange(H, dtype=F32))[:, None]
    a = (clamp01(mm * 1.1 - 0.2) * yb * 0.34)[..., None]
    fr.img = fr.img * (1 - a) + hexc("#ffe6c8") * a
    fr.layer("in_tree", c + cam * 1.3, cy, 1 + 0.05 * p)
    return fr


# ------------------------------------------------------------------ 6 Arabia: bazaar of a thousand nights
def lamp(cv, em, x, y, r, rng):
    """Pierced brass lamp with coloured glass."""
    body = spline([(x, y - r * 1.3), (x + r * 0.8, y - r * 0.5), (x + r, y + r * 0.2), (x + r * 0.5, y + r), (x - r * 0.5, y + r), (x - r, y + r * 0.2), (x - r * 0.8, y - r * 0.5)], 5, closed=True)
    cv.poly(body, hexc("#6a4a2c"))
    em.poly(body, hexc("#a8602a"))
    col = hexc(("#ffb040", "#ff6a4a", "#50c8c0", "#ffd65c")[int(rng.integers(0, 4))])
    for i in range(9):
        a_ = i / 9 * 6.28
        px_, py_ = x + np.cos(a_) * r * 0.62, y + np.sin(a_) * r * 0.5 + r * 0.1
        cv.disc(px_, py_, r * 0.13, col, soft=1)
        em.disc(px_, py_, r * 0.16, col, soft=1.6)
    cv.disc(x, y + r * 0.12, r * 0.28, hexc("#fff0c0"))
    em.disc(x, y + r * 0.12, r * 0.34, hexc("#ffd080"))
    cv.line([(x, y - r * 1.3), (x, y - r * 1.8)], max(1.2, r * 0.07), hexc("#3a2a24"), taper=(0, 0))


def evil_eye(cv, em, x, y, r):
    for rr, c in ((1.0, "#1f4fb0"), (0.68, "#f4f2e6"), (0.46, "#5fb6e6"), (0.24, "#10122a")):
        cv.disc(x, y, r * rr, hexc(c), soft=1.5)
    cv.disc(x - r * 0.08, y - r * 0.09, r * 0.06, hexc("#ffffff"), soft=1)
    em.disc(x, y, r * 0.46, hexc("#2a5a90"), soft=2)


def bake_arabia():
    rng = np.random.default_rng(81)
    hl, wl = H + int(60 * S), W + int(120 * S)
    s = sky(hl, wl, [(0, "#070a26"), (0.3, "#10164a"), (0.5, "#2a2470"), (0.62, "#6a3a7a")], seed=80, wash=0.03)
    s = s + stars(hl, wl, 1500, seed=80, ymax=0.62)[..., None] * hexc("#fff4d6")
    mx, my, mr = wl * 0.5, 230 * S, 150 * S
    yy, xx = np.mgrid[0:hl, 0:wl].astype(F32)
    d = np.hypot(xx - mx, yy - my)
    tex = noise(hl, wl, scale=70 * S, beta=2.0, seed=82)
    mm = smooth(mr + 1.5 * S, mr - 1.5 * S, d)
    moon = ramp(0.7 + tex * 0.17 + (xx - mx) / mr * -0.09 + (yy - my) / mr * -0.09, [(0, "#d8b888"), (0.7, "#fff0c8"), (1, "#fffbe8")])
    s = s * (1 - mm[..., None]) + moon * mm[..., None]
    halo = np.exp(-np.maximum(d - mr, 0) / (190 * S))[..., None]
    s = 1 - (1 - np.clip(s, 0, 1)) * (1 - halo * hexc("#4a4aa0") * 0.65)
    save("ar_sky", s)
    cl = paint_clouds(hl, wl, [(320 * S, 400 * S, 620 * S, 130 * S, 0.1), (1760 * S, 360 * S, 700 * S, 170 * S, 0.1)],
                      [(0, "#10143e"), (0.4, "#27296a"), (0.7, "#5a5aa0"), (1, "#c8c4e0")], seed=83, light=(0.1, -0.8, 0.4))
    save("ar_cl", cl)
    L = Lane(wl / 2, 640 * S, 480 * S, 300 * S, 470 * S)
    cv = Cv(hl, wl)
    em = Cv(hl, wl)
    # dunes and a walled town at the end of the street
    top = ridge(wl, 590 * S, 16 * S, 400 * S, 84, big=20 * S)
    rgb, a, _ = hill(hl, wl, top, [(0, "#20184e"), (0.6, "#4a3268"), (1, "#a06a70")], seed=84, depth=90, base=0.6)
    cv.rgb, cv.a = rgb, a
    for i in range(30):
        x = rng.uniform(wl * 0.3, wl * 0.7)
        w_ = rng.uniform(24, 60) * S
        h_ = rng.uniform(30, 96) * S
        y = 610 * S
        cv.poly([(x, y), (x + w_, y), (x + w_, y - h_), (x, y - h_)], hexc(("#2a1f50", "#30245a", "#251c4a")[i % 3]))
        for _ in range(int(w_ * h_ / (260 * S * S))):
            wx_, wy_ = x + rng.uniform(3, w_ - 3), y - rng.uniform(5, h_ - 3)
            cv.disc(wx_, wy_, 1.8 * S, hexc("#ffc56a"), soft=1)
            em.disc(wx_, wy_, 2.2 * S, hexc("#ff9a4a"), soft=1.4)
    # sandstone arcades receding both ways
    zs = [0.16, 0.2, 0.25, 0.31, 0.39, 0.49, 0.62, 0.8, 1.05, 1.42, 2.0, 2.9]
    for side in (-1, 1):
        for i in range(len(zs) - 1):
            a_, b_ = zs[i], zs[i + 1]
            q = lerp(0.12, 1, (b_ - 0.16) / 1.26)
            wall = lerp(hexc("#3f2c58"), hexc("#7a4f50"), q)
            cv.poly(L.quad(side, a_, b_, 0, 1), wall)
            # pointed arch opening, lit from inside
            pts = []
            for t in np.linspace(0, 1, 18):
                ang = np.pi * t
                uu = 0.5 - 0.36 * np.cos(ang)
                vv = 0.52 + 0.3 * np.sin(ang) ** 0.72
                pts.append(L.pt(side, lerp(a_, b_, uu), vv))
            pts = [L.pt(side, lerp(a_, b_, 0.14), 0.0)] + pts + [L.pt(side, lerp(a_, b_, 0.86), 0.0)]
            cv.poly(pts, hexc("#3a2030"))
            glow = hexc(("#ffa24e", "#f58a44", "#ffb868")[i % 3])
            for k in range(8):
                vv0, vv1 = k * 0.075, (k + 1) * 0.075 + 0.004
                low = [L.pt(side, lerp(a_, b_, 0.14), vv0), L.pt(side, lerp(a_, b_, 0.86), vv0), L.pt(side, lerp(a_, b_, 0.86), vv1), L.pt(side, lerp(a_, b_, 0.14), vv1)]
                cv.poly(low, glow, alpha=1 - k / 8.0)
                em.poly(low, glow * 0.5, alpha=1 - k / 8.0)
            cv.line(np.array(pts), 3.4 * b_ * 3 * S, hexc("#2c1c3a"), alpha=0.85, taper=(0, 0))
            # goods stacked inside, a hanging carpet at the back
            cv.poly(L.quad(side, lerp(a_, b_, 0.32), lerp(a_, b_, 0.68), 0.12, 0.62), hexc(("#8a2a3a", "#2a5a7a", "#a8602a")[i % 3]))
            for k in range(5):
                vv = 0.16 + k * 0.1
                cv.line([L.pt(side, lerp(a_, b_, 0.32), vv), L.pt(side, lerp(a_, b_, 0.68), vv)], 1.6 * b_ * 3 * S, hexc("#e0b860"), alpha=0.7, taper=(0, 0))
            for k in range(5):
                t = 0.2 + k * 0.15
                gh = rng.uniform(0.06, 0.2)
                cv.poly(L.quad(side, lerp(a_, b_, t), lerp(a_, b_, t + 0.12), 0.0, gh), hexc(("#5a2a30", "#2c2438", "#8a4a2a")[k % 3]))
            # cornice and battlements
            cv.line([L.pt(side, a_, 1), L.pt(side, b_, 1)], 7 * b_ * 3 * S, hexc("#2c1c3a"), taper=(0, 0))
            cv.line([L.pt(side, a_, 0.97), L.pt(side, b_, 0.97)], 2.6 * b_ * 3 * S, hexc("#c08a60"), alpha=0.6, taper=(0, 0))
            for k in range(6):
                t = k / 6
                cv.poly(L.quad(side, lerp(a_, b_, t), lerp(a_, b_, t + 0.09), 1.0, 1.08), wall)
    # paved floor
    gv = clamp01((yy - L.gy(0.16)) / (hl - L.gy(0.16)))
    fl = ramp(0.25 + gv * 0.55 + noise(hl, wl, scale=70 * S, sx=0.3, sy=1.6, seed=85) * 0.06, [(0, "#3f3060"), (0.5, "#7a4f50"), (1, "#c08a60")])
    floor_mask = np.zeros((hl, wl), F32)
    fpts = [(L.x(-1, 1.5), L.gy(1.5)), (L.x(-1, 0.16), L.gy(0.16)), (L.x(1, 0.16), L.gy(0.16)), (L.x(1, 1.5), L.gy(1.5))]
    cv.poly(fpts, fl)
    for k in range(10):
        iz = 0.18 * 1.33 ** k
        cv.line([(L.x(-1, iz), L.gy(iz)), (L.x(1, iz), L.gy(iz))], 2 * S, hexc("#3a2848"), alpha=0.5, taper=(0, 0))
    save("ar_st", bake(cv.rgb, cv.a, passes=FINE, seed=86, overflow=1.4, under=1.3, detail=0.28))
    # lamps strung over the lane and the eye charm
    cvn = Cv(hl, wl)
    emn = Cv(hl, wl)
    # people walking the lane
    for i in range(16):
        iz = rng.uniform(0.2, 0.9)
        x = wl / 2 + rng.uniform(-0.8, 0.8) * L.hw * iz
        y = L.gy(iz)
        fh = 330 * S * iz
        col_ = hexc(("#1f1732", "#2a1c3a", "#351f38")[i % 3])
        cvn.poly(spline([(x - fh * 0.15, y), (x - fh * 0.13, y - fh * 0.6), (x, y - fh * 0.88), (x + fh * 0.13, y - fh * 0.6), (x + fh * 0.15, y)], 5), col_)
        cvn.disc(x, y - fh * 0.92, fh * 0.075, col_)
        cvn.line([(x - fh * 0.14, y - fh * 0.55), (x - fh * 0.15, y - 1 * S)], 1.6 * S, hexc("#e09a5a"), alpha=0.5, taper=(0, 0))
    for iz in (0.24, 0.34, 0.5, 0.75):
        a_ = np.array([L.x(-1, iz, 0), L.ty(iz) + 4 * S])
        b_ = np.array([L.x(1, iz, 0), L.ty(iz)])
        c = spline([a_, (a_ + b_) / 2 + [0, 130 * iz * S], b_], 20)
        cvn.line(c, 2.2 * iz * 3 * S, hexc("#141228"), taper=(0, 0))
        n = 5 + int(5 * (1 - iz))
        for t in np.linspace(0.08, 0.92, n):
            p = c[int(t * (len(c) - 1))]
            lamp(cvn, emn, p[0], p[1] + 64 * iz * S, 30 * iz * S, rng)
    ex, ey = 1640 * S, 300 * S
    cvn.line([(ex, 0), (ex, ey - 76 * S)], 3 * S, hexc("#1a1830"), taper=(0, 0))
    evil_eye(cvn, emn, ex, ey, 72 * S)
    save("ar_n", rgba_of(cvn.rgb, cvn.a))
    save("ar_em", bloom(em.rgb * em.a[..., None]))
    save("ar_emn", bloom(emn.rgb * emn.a[..., None]))


def shot_arabia(sec, dur):
    p = ease(sec / dur)
    hl, wl = H + 60 * S, W + 120 * S
    c, cy = wl / 2, hl / 2
    fl = 0.9 + 0.1 * np.sin(sec * 6.1) * np.sin(sec * 2.7)
    fr = Frame()
    fr.layer("ar_sky", c, cy, 1 + 0.015 * p)
    fr.layer("ar_cl", c + sec * 5 * S, cy, 1 + 0.015 * p)
    fr.layer("ar_st", c, cy, 1 + 0.06 * p)
    y0, x0 = int(cy - H / 2), int(c - W / 2)
    fr.add(np.asarray(load("ar_em")[y0:y0 + H, x0:x0 + W]), 0.55 * fl)
    fr.layer("ar_n", c, cy + np.sin(sec * 1.1) * 3 * S, 1 + 0.1 * p)
    fr.add(np.asarray(load("ar_emn")[y0:y0 + H, x0:x0 + W]), 0.55 * fl)
    return fr


# ------------------------------------------------------------------ 7 Russia: the thrice-nine kingdom
def fir(cv, x, base, h_, rng, dark="#12283e", lit="#2c4c64", snow="#dfeaf6"):
    tiers = 9
    for i in range(tiers):
        t = i / tiers
        y = base - h_ * t
        wd = h_ * 0.27 * (1 - t) ** 0.85 + 4 * S
        tip = y - h_ * 0.2
        pts = [(x - wd, y), (x - wd * 0.3, y - h_ * 0.03), (x, tip), (x + wd * 0.3, y - h_ * 0.03), (x + wd, y)]
        cv.poly(pts, hexc(dark))
        cv.poly([(x - wd * 0.92, y - 3 * S), (x, tip + h_ * 0.015), (x - wd * 0.15, y - h_ * 0.05)], hexc(lit), alpha=0.8)
        for sd in (-1, 1):
            cv.poly(spline([(x + sd * wd, y), (x + sd * wd * 0.55, y - h_ * 0.075), (x + sd * wd * 0.1, tip + h_ * 0.05), (x + sd * wd * 0.34, y - h_ * 0.03)], 4), hexc(snow), alpha=0.9)


def birch(cv, x, base, top, wd, rng):
    p = spline([(x, base), (x + rng.normal() * 12 * S, (base + top) / 2), (x + rng.normal() * 30 * S, top)], 12)
    wds = np.linspace(wd, wd * 0.5, len(p))
    cv.line(p, wds, hexc("#dfe6ee"), taper=(0, 0))
    cv.line(p + [wd * 0.24, 0], wds * 0.4, hexc("#9aaec6"), alpha=0.8, taper=(0, 0))
    for _ in range(int(abs(base - top) / (14 * S))):
        i = int(rng.integers(0, len(p)))
        t = rng.uniform(-0.5, 0.5)
        ln = rng.uniform(0.25, 0.8) * wds[i]
        sd = rng.choice([-1, 1])
        a_ = p[i] + [t * wds[i], rng.uniform(-40, 40) * S]
        cv.line([a_, a_ + [sd * ln, rng.normal() * 3 * S]], rng.uniform(2.5, 7) * S, hexc("#27303e"), taper=(0.1, 0.5))


def bake_russia():
    rng = np.random.default_rng(91)
    hl, wl = H + int(40 * S), W + int(240 * S)
    s = sky(hl, wl, [(0, "#101c44"), (0.3, "#223a70"), (0.5, "#4a6a9a"), (0.62, "#9ab0c8"), (0.7, "#e8c8b0")], seed=90, wash=0.02)
    s = s + stars(hl, wl, 700, seed=90, ymax=0.42)[..., None]
    yy, xx = np.mgrid[0:hl, 0:wl].astype(F32)
    mx, my, mr = 1440 * S, 230 * S, 78 * S
    d = np.hypot(xx - mx, yy - my)
    mm = smooth(mr + 1.5 * S, mr - 1.5 * S, d)
    s = s * (1 - mm[..., None]) + hexc("#f4f0e0") * mm[..., None]
    s = 1 - (1 - np.clip(s, 0, 1)) * (1 - np.exp(-np.maximum(d - mr, 0) / (120 * S))[..., None] * hexc("#7a90c8") * 0.5)
    save("ru_sky", s)
    # dark firs along the far ridge
    gy = 640 * S
    cv = Cv(hl, wl)
    top = ridge(wl, gy - 34 * S, 16 * S, 190 * S, 92, big=24 * S)
    rgb, a, _ = hill(hl, wl, top, [(0, "#3a5a8a"), (1, "#a8bcd6")], seed=92, depth=90)
    cv.rgb, cv.a = rgb, a
    xs = np.sort(rng.uniform(0, wl, 110))
    for x in xs:
        fir(cv, x, top[int(x)] + 12 * S, rng.uniform(70, 170) * S, rng, dark="#1a3050", lit="#34547a", snow="#b8cae0")
    save("ru_far", bake(cv.rgb, cv.a, passes=FINE, seed=93))
    # snowfield with the lonely tram
    cv = Cv(hl, wl)
    y_ = np.arange(hl, dtype=F32)[:, None]
    n1 = noise(hl, wl, scale=340 * S, sx=0.25, sy=1.7, seed=94)
    top2 = ridge(wl, gy + 34 * S, 8 * S, 330 * S, 95, big=16 * S)
    v = clamp01((y_ - gy) / (hl - gy))
    col = ramp(0.56 + n1 * 0.06 + v * 0.26, [(0, "#6a8ab8"), (0.45, "#a8bedc"), (0.75, "#dce6f2"), (1, "#fbf4e6")])
    cv.blend(0, 0, smooth(-1 * S, 1 * S, y_ - top2[None, :]), col)
    # rails
    for ry in (782, 800):
        xr = np.arange(-20, wl / S + 20, 40) * S
        p = np.stack([xr, (ry + noise1(xr.size * 2, 30, seed=ry)[:xr.size] * 2.0) * S], 1)
        cv.line(p, 2.6 * S, hexc("#4a5a78"), alpha=0.75, taper=(0, 0))
    for x in np.arange(0, wl, 44 * S):
        cv.line([(x, 776 * S), (x - 10 * S, 806 * S)], 5 * S, hexc("#5a6a88"), alpha=0.45, taper=(0, 0))
    em = Cv(hl, wl)
    tx, ty, tw, th = 650 * S, 590 * S, 560 * S, 196 * S
    cv.poly(spline([(tx, ty + th), (tx - 6 * S, ty + 40 * S), (tx + 30 * S, ty + 8 * S), (tx + tw - 30 * S, ty + 8 * S), (tx + tw + 6 * S, ty + 40 * S), (tx + tw, ty + th)], 4), hexc("#b83a30"))
    cv.poly([(tx, ty + th * 0.62), (tx + tw, ty + th * 0.62), (tx + tw, ty + th), (tx, ty + th)], hexc("#8f2a2e"))
    cv.poly([(tx, ty + th * 0.56), (tx + tw, ty + th * 0.56), (tx + tw, ty + th * 0.63), (tx, ty + th * 0.63)], hexc("#ecdcb8"))
    cv.poly(spline([(tx + 16 * S, ty + 12 * S), (tx + 60 * S, ty - 8 * S), (tx + tw - 60 * S, ty - 8 * S), (tx + tw - 16 * S, ty + 12 * S)], 4), hexc("#eaf0f8"))
    for i in range(6):
        wx = tx + 30 * S + i * 86 * S
        win = [(wx, ty + 34 * S), (wx + 70 * S, ty + 34 * S), (wx + 70 * S, ty + 100 * S), (wx, ty + 100 * S)]
        cv.poly(win, hexc("#ffcf80"))
        em.poly(win, hexc("#ff9a4a"))
        cv.line([(wx + 35 * S, ty + 34 * S), (wx + 35 * S, ty + 100 * S)], 2.4 * S, hexc("#6a2a2a"), taper=(0, 0))
        cv.line(np.array(win + win[:1]), 3 * S, hexc("#6a2a2a"), taper=(0, 0))
    cv.disc(tx + tw - 8 * S, ty + 84 * S, 8 * S, hexc("#ffe6a0"))
    em.disc(tx + tw - 8 * S, ty + 84 * S, 11 * S, hexc("#ffd080"))
    for wx in (tx + 90 * S, tx + 170 * S, tx + 400 * S, tx + 480 * S):
        cv.disc(wx, ty + th + 6 * S, 22 * S, hexc("#26202e"))
    cv.line([(tx + tw * 0.5, ty - 6 * S), (tx + tw * 0.5 - 60 * S, ty - 80 * S), (tx + tw * 0.5 + 30 * S, ty - 100 * S)], 3 * S, hexc("#26202e"), taper=(0, 0))
    # izba
    bx, by, bw, bh = 1560 * S, 700 * S, 330 * S, 150 * S
    for i in range(9):
        y = by - bh + i * bh / 9
        cv.line([(bx - 10 * S, y + bh / 18), (bx + bw + 10 * S, y + bh / 18)], bh / 9, hexc(("#5a3e38", "#4a3232")[i % 2]), taper=(0, 0))
    cv.poly([(bx - 34 * S, by - bh + 4 * S), (bx + bw * 0.5, by - bh - 120 * S), (bx + bw + 34 * S, by - bh + 4 * S)], hexc("#e8eef6"))
    cv.poly([(bx + bw * 0.5, by - bh - 120 * S), (bx + bw + 34 * S, by - bh + 4 * S), (bx + bw * 0.62, by - bh + 4 * S)], hexc("#a8bcd8"), alpha=0.8)
    win = [(bx + 120 * S, by - 110 * S), (bx + 212 * S, by - 110 * S), (bx + 212 * S, by - 34 * S), (bx + 120 * S, by - 34 * S)]
    cv.poly(win, hexc("#ffcf80"))
    em.poly(win, hexc("#ff9a4a"))
    cv.line(np.array(win + win[:1]), 7 * S, hexc("#e8e0c8"), taper=(0, 0))
    cv.line([(bx + 166 * S, by - 110 * S), (bx + 166 * S, by - 34 * S)], 3 * S, hexc("#6a2a2a"), taper=(0, 0))
    cv.line([(bx + 120 * S, by - 72 * S), (bx + 212 * S, by - 72 * S)], 3 * S, hexc("#6a2a2a"), taper=(0, 0))
    cv.poly([(bx + 60 * S, by - bh + 8 * S), (bx + 92 * S, by - bh + 8 * S), (bx + 92 * S, by - bh - 90 * S), (bx + 60 * S, by - bh - 90 * S)], hexc("#3a3038"))
    cv.poly(spline([(bx - 60 * S, by + 10 * S), (bx + 80 * S, by - 26 * S), (bx + bw * 0.6, by - 6 * S), (bx + bw + 70 * S, by + 16 * S)], 6) , hexc("#eef2f8"))
    # wolves on the rise
    for wx, wy, k in ((270, 690, 1.0), (360, 700, 0.9), (150, 712, 1.1)):
        wx, wy = wx * S, wy * S
        wolf = np.array([(-46, -6), (-30, -20), (10, -22), (28, -36), (34, -48), (40, -38), (52, -32), (44, -22), (34, -8), (36, 22), (28, 22), (22, 0), (-20, 2), (-24, 22), (-32, 22), (-34, 0), (-58, 8)], np.float64) * k * S + [wx, wy]
        cv.poly(spline(wolf, 3, closed=True), hexc("#1c2238"))
        cv.disc(wx + 40 * k * S, wy - 38 * k * S, 1.8 * S, hexc("#ffd65c"))
    save("ru_mid", bake(cv.rgb, cv.a, passes=FINE, seed=96, overflow=1.3, under=1.2, detail=0.3))
    save("ru_em", bloom(em.rgb * em.a[..., None], sigmas=(5, 24, 90), gains=(0.9, 0.8, 0.8)))
    # near birches
    cv = Cv(hl, wl)
    for x, wd in ((70, 74), (240, 46), (1920, 90), (2080, 56), (1780, 38)):
        birch(cv, x * S, hl + 20 * S, -30 * S, wd * S, rng)
    ptop = ridge(wl, 1000 * S, 16 * S, 300 * S, 99, big=26 * S)
    prgb, pa, _ = hill(hl, wl, ptop, [(0, "#8aa4c8"), (0.5, "#c0d0e4"), (1, "#fbf6ec")], seed=99, depth=120, base=0.72)
    cv.blend(0, 0, pa, prgb)
    save("ru_near", bake(cv.rgb, cv.a, passes=FINEST, seed=97, overflow=1.2, under=0.8, detail=0.55))
    # chimney smoke as a soft ribbon
    save("ru_smoke", u(noise(int(420 * S), int(260 * S), scale=70 * S, sx=1.0, sy=0.8, seed=98)))


def shot_russia(sec, dur):
    p = ease(sec / dur)
    hl, wl = H + 40 * S, W + 240 * S
    cam = lerp(-70, 70, p) * S
    c, cy = wl / 2, hl / 2
    fr = Frame()
    fr.layer("ru_sky", c + cam * 0.08, cy)
    fr.layer("ru_far", c + cam * 0.34, cy)
    fr.layer("ru_mid", c + cam * 0.6, cy)
    x0, y0 = int(c + cam * 0.6 - W / 2), int(cy - H / 2)
    fr.add(np.asarray(load("ru_em")[y0:y0 + H, x0:x0 + W]), 0.75 + 0.05 * np.sin(sec * 5))
    fr.layer("ru_near", c + cam * 1.2, cy)
    # snow in three depths
    rng = np.random.default_rng(4)
    for depth, n, sp, sz, op in ((0, 220, 46, 1.5, 0.6), (1, 130, 90, 2.5, 0.75), (2, 50, 170, 5, 0.85)):
        xs0, ys0 = rng.uniform(0, W, n), rng.uniform(0, H + 20 * S, n)
        ph = rng.uniform(0, 6.28, n)
        ys = (ys0 + sec * sp * S) % (H + 20 * S)
        xs = (xs0 + np.sin(sec * 0.9 + ph) * 26 * S - sec * 32 * S * (depth + 1) * 0.5 - cam * depth * 0.5) % W
        add_points(fr.img, xs, ys, glow_disc(max(sz * S * 1.6, 1.2)), hexc("#ffffff"), np.full(n, op))
    return fr
