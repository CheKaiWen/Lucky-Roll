"""Story beats and the ending: the die in the moss, the raised hand, the fears, the dawn, the title."""
import numpy as np
from scipy import ndimage as ndi

import chars as C
from core import F32, H, S, W, Cv, clamp01, ease, hexc, lerp, noise, noise1, ramp, smooth, spline, stroke_poly, u
from kit import Frame, add_points, glow_disc, has, load, sample, save
from paint import CLOUD_DAY, GREEN_SUN, bake, crown, foliage_target, hill, paint_clouds, ridge, sky
from scenes_a import CLOUD_GOLD, GREEN_GOLD, rgba_of, sway
from scenes_b import FINE, FINEST, bloom, stars


# ------------------------------------------------------------------ S04 the die in the moss
def bake_moss():
    rng = np.random.default_rng(11)
    hl, wl = H + int(60 * S), W + int(120 * S)
    # far greenery melted into bokeh
    base = ramp(u(noise(hl, wl, scale=620 * S, beta=3.0, seed=12)), [(0, "#14403a"), (0.5, "#1f5a44"), (1, "#3f8450")])
    yy, xx = np.mgrid[0:hl, 0:wl].astype(F32)
    bok = np.zeros((hl, wl, 3), F32)
    for i in range(70):
        x, y = rng.uniform(0, wl), rng.uniform(0, hl * 0.62)
        r = rng.uniform(18, 62) * S
        x0, x1, y0, y1 = int(max(x - r - 2, 0)), int(min(x + r + 2, wl)), int(max(y - r - 2, 0)), int(min(y + r + 2, hl))
        d = np.hypot(xx[y0:y1, x0:x1] - x, yy[y0:y1, x0:x1] - y)
        col = hexc(("#fff2b0", "#c8e878", "#ffd67a", "#a8e0a0")[i % 4])
        bok[y0:y1, x0:x1] = np.maximum(bok[y0:y1, x0:x1], (smooth(r, r - 9 * S, d) * rng.uniform(0.06, 0.2))[..., None] * col)
    base = 1 - (1 - base) * (1 - bok)
    save("ms_bg", ndi.gaussian_filter(base, (3 * S, 3 * S, 0)))
    # the moss bank
    cv = Cv(hl, wl)
    top = ridge(wl, 560 * S, 26 * S, 300 * S, 13, big=26 * S)
    moss = [(0, "#0c2c2c"), (0.3, "#184a36"), (0.55, "#3c7a3c"), (0.8, "#7fa844"), (1, "#c4d66a")]
    rgb, a, _ = hill(hl, wl, top, moss, seed=14, depth=300, base=0.5)
    cv.rgb, cv.a = rgb, a
    pf = []
    for i in range(5200):
        x = rng.uniform(0, wl)
        y = rng.uniform(top[int(x)] - 6 * S, hl + 20 * S)
        k = (y - 540 * S) / (500 * S)
        pf.append((x, y, lerp(4, 15, clamp01(k)) * S * rng.uniform(0.6, 1.4)))
    foliage_target(cv, pf, moss, seed=15, fine=0.3, warp_px=1.6)
    # stones
    stone = [(0, "#1c2632"), (0.45, "#3f4e58"), (0.75, "#6e7c7a"), (1, "#b8c0ae")]
    foliage_target(cv, crown(420 * S, 800 * S, 250 * S, 150 * S, rng, n=40, r0=0.55), stone, seed=16, warp_px=6, fine=2.0)
    foliage_target(cv, crown(1540 * S, 860 * S, 300 * S, 170 * S, rng, n=40, r0=0.55), stone, seed=17, warp_px=6, fine=2.0)
    pf = []
    for i in range(900):
        cx_ = (420, 1540)[i % 2]
        px_, py_ = cx_ * S + rng.normal() * 170 * S, (740 + rng.normal() * 40) * S - abs(rng.normal()) * 60 * S
        if py_ > top[int(np.clip(px_, 0, wl - 1))] + 8 * S:
            pf.append((px_, py_, rng.uniform(5, 15) * S))
    foliage_target(cv, pf, moss, seed=18, fine=0.3, warp_px=1.6)
        # rain beads on the moss
    for i in range(170):
        x, y = rng.uniform(0, wl), rng.uniform(600, 1050) * S
        r = rng.uniform(2.5, 8) * S
        cv.disc(x, y, r, hexc("#9fd0c0"), alpha=0.5, soft=1.5)
        cv.disc(x - r * 0.3, y - r * 0.35, r * 0.28, hexc("#ffffff"), soft=1)
    save("ms_bank", bake(cv.rgb, cv.a, passes=FINEST, seed=15, overflow=2.5, detail=0.25))
    # fern fronds in the foreground
    cv = Cv(hl, wl)
    for (x0, y0, ang, ln, seed) in ((-30, 1000, -0.75, 620, 1), (2090, 1060, -2.3, 660, 2), (1820, 1080, -1.9, 420, 3), (180, 1100, -1.2, 420, 4)):
        d = np.array([np.cos(ang), np.sin(ang)])
        nm = np.array([-d[1], d[0]])
        sg = 1 if x0 < 1000 else -1
        c = np.array([np.array((x0 * S, y0 * S)) + d * ln * S * t + nm * sg * t * t * 170 * S for t in np.linspace(0, 1, 34)])
        cv.line(c, np.linspace(7, 1.5, 34) * S, hexc("#1a4a30"), taper=(0, 0.2))
        for i in range(2, 33):
            t = i / 33
            dd = c[i + 1] - c[i - 1]
            dd = dd / (np.hypot(*dd) + 1e-6)
            n2 = np.array([-dd[1], dd[0]])
            ll = 92 * S * (1 - t) ** 0.8 * min(1, t * 5)
            for sd in (-1, 1):
                tip = c[i] + (n2 * sd + dd * 0.55) * ll
                cv.poly(stroke_poly(spline([c[i], (c[i] + tip) / 2 + dd * ll * 0.08, tip], 4), 15 * S * (1 - t * 0.6), taper=(0, 0.7)), ramp(np.array(0.44 + sd * 0.1 + t * 0.14), moss))
    nr = rgba_of(cv.rgb, cv.a)
    for i in range(4):
        nr[..., i] = ndi.gaussian_filter(nr[..., i], 2.6 * S)
    save("ms_fern", nr)
    # the die, baked once so the moss shot stays still and quiet
    save("ms_die", C.die_sprite(int(420 * S), C.rot(-0.5, 0.66, 0.18), glow=0.12))
    d = np.zeros((int(420 * S), int(420 * S)), F32)
    save("ms_glow", glow_disc(460 * S))


def shot_moss(sec, dur):
    p = ease(sec / dur)
    hl, wl = H + 60 * S, W + 120 * S
    z = 1 + 0.09 * p
    c, cy = wl / 2, hl / 2
    fr = Frame()
    fr.layer("ms_bg", c, cy, z * 0.98)
    fr.layer("ms_bank", c, cy, z)
    # contact shadow under the die, then the die, scaled with the push-in
    dd = load("ms_die")
    n = dd.shape[0]
    cx_, cy_ = W / 2 + 10 * S, 636 * S + (p * 16 * S)
    yy, xx = np.mgrid[0:H, 0:W].astype(F32)
    sh = clamp01(1 - np.hypot((xx - cx_) / (210 * S * z), (yy - (cy_ + 128 * S * z)) / (62 * S * z))) ** 0.7
    fr.img *= (1 - sh[..., None] * 0.62 * np.array([0.95, 0.85, 0.7], F32))
    g = 0.5 + 0.5 * np.sin(sec * 2.0 - 1.4)
    wake = smooth(1.0, 2.6, sec)
    d2 = ndi_zoom(np.asarray(dd), z)
    fr.rgba(d2, cx_ - d2.shape[1] / 2, cy_ - d2.shape[0] / 2)
    gl = load("ms_glow")
    add_points(fr.img, [cx_], [cy_], np.asarray(gl), hexc("#ffcf5a"), [(0.18 + 0.42 * g) * wake])
    # motes drifting up from the die
    rng = np.random.default_rng(3)
    n_ = 44
    t0 = rng.uniform(0, 3, n_)
    ang = rng.uniform(0, 6.28, n_)
    life = ((sec - t0) / 2.4) % 1
    xs = cx_ + np.cos(ang) * (70 + life * 240) * S + np.sin(life * 6 + ang) * 18 * S
    ys = cy_ + 20 * S - life * 340 * S
    add_points(fr.img, xs, ys, glow_disc(8 * S), hexc("#ffe08a"), np.sin(life * np.pi) * wake * 0.85)
    fr.layer("ms_fern", c + np.sin(sec * 0.9) * 6 * S, cy + np.sin(sec * 1.3) * 3 * S, 1 + 0.16 * p)
    return fr


def ndi_zoom(a, z):
    """Scale a premultiplied sprite by a small factor with bilinear sampling."""
    h, w = a.shape[:2]
    nh, nw = int(h * z), int(w * z)
    ys = (np.arange(nh) + 0.5) / z - 0.5
    xs = (np.arange(nw) + 0.5) / z - 0.5
    y0, x0 = np.clip(np.floor(ys).astype(int), 0, h - 2), np.clip(np.floor(xs).astype(int), 0, w - 2)
    fy, fx = (ys - y0)[:, None, None].astype(F32), (xs - x0)[None, :, None].astype(F32)
    t = a[y0]
    b = a[y0 + 1]
    return ((t[:, x0] * (1 - fx) + t[:, x0 + 1] * fx) * (1 - fy) + (b[:, x0] * (1 - fx) + b[:, x0 + 1] * fx) * fy).astype(F32)


# ------------------------------------------------------------------ S05 the hand raised to the sky
def bake_hand():
    d = C.die_sprite(int(320 * S), C.rot(-0.5, 0.62, 0.1), glow=0.16)
    s, o = C.hand_with_die(190 * S, d, tint=(0.86, 0.73, 0.76))
    save("hd_hand", s)
    save("hd_meta", np.array(o, F32))
    save("hd_glow", glow_disc(560 * S))
    wl, hl = W + int(200 * S), H + int(120 * S)
    save("hd_sky", sky(hl, wl, [(0, "#1e6cc2"), (0.5, "#4aa6e6"), (0.86, "#b8e2ee"), (1, "#f2f6e6")], seed=25, wash=0.016))
    save("hd_cl", paint_clouds(hl, wl, [(1360 * S, 1300 * S, 1200 * S, 860 * S), (340 * S, 1320 * S, 900 * S, 760 * S), (900 * S, 400 * S, 300 * S, 70 * S, 0.1)], CLOUD_DAY, seed=26))


def shot_hand(sec, dur):
    p = ease(sec / dur)
    wl, hl = W + 200 * S, H + 120 * S
    fr = Frame()
    fr.layer("hd_sky", wl / 2, hl / 2 + lerp(40, -40, p) * S)
    fr.layer("hd_cl", wl / 2 - sec * 12 * S, hl / 2 + lerp(70, -30, p) * S)
    h = load("hd_hand")
    o = load("hd_meta")
    rise = (1 - ease(clamp01(sec / 1.8))) * 620 * S
    x = W / 2 + 40 * S - float(o[0])
    y = 400 * S - float(o[1]) + rise + np.sin(sec * 1.5) * 5 * S
    fr.rgba(h, x, y)
    g = smooth(0.8, 3.0, sec)
    pulse = 0.72 + 0.28 * np.sin(sec * 3.1)
    cx_, cy_ = W / 2 + 40 * S, 400 * S + rise
    add_points(fr.img, [cx_], [cy_], np.asarray(load("hd_glow")), hexc("#ffcf6a"), [1.0 * g * pulse])
    # luck drawn in from the air toward the die
    rng = np.random.default_rng(5)
    n = 90
    a0 = rng.uniform(0, 6.28, n)
    r0 = rng.uniform(380, 980, n) * S
    t0 = rng.uniform(0, 2, n)
    q = ((sec - t0) / 2.2) % 1
    r = r0 * (1 - q) ** 1.6
    xs = cx_ + np.cos(a0 + q * 1.4) * r
    ys = cy_ + np.sin(a0 + q * 1.4) * r * 0.8
    add_points(fr.img, xs, ys, glow_disc(9 * S), hexc("#ffe39a"), g * np.sin(q * np.pi) ** 0.7)
    return fr


# ------------------------------------------------------------------ S06 the fears rise behind the hills
def fear_shapes(cv, em, cx, base, rng):
    """Seven vast silhouettes, one for each land. All are original shapes built from the game's bosses."""
    ink = hexc("#1a1038")
    eye = hexc("#ffd65c")

    def eyes(x, y, gap, r):
        for sd in (-1, 1):
            cv.disc(x + sd * gap, y, r, eye, soft=2 * S)
            em.disc(x + sd * gap, y, r * 1.1, hexc("#ffb040"), soft=3 * S)

    def body(pts, off):
        pp = np.array(pts, np.float64) * S + [off, base]
        cv.poly(spline(pp, 7), ink)
        return pp
    # Nian
    x = cx - 800 * S
    body([(-250, 40), (-230, -210), (-150, -300), (-200, -420), (-110, -340), (0, -330), (110, -340), (200, -420), (150, -300), (230, -210), (250, 40)], x)
    eyes(x, base - 240 * S, 62 * S, 10 * S)
    # the one-armed machine with its crown
    x = cx - 450 * S
    body([(-170, 40), (-170, -340), (-120, -390), (120, -390), (170, -340), (170, 40)], x)
    cv.line(spline([(x + 170 * S, base - 240 * S), (x + 250 * S, base - 270 * S), (x + 262 * S, base - 400 * S)], 8), 26 * S, ink, taper=(0, 0))
    cv.disc(x + 262 * S, base - 420 * S, 28 * S, ink)
    for i in range(3):
        cv.disc(x + (i - 1) * 86 * S, base - 280 * S, 26 * S, hexc("#3a2060"))
        em.disc(x + (i - 1) * 86 * S, base - 280 * S, 16 * S, hexc("#ff5a7a"))
        cv.disc(x + (i - 1) * 86 * S, base - 280 * S, 13 * S, hexc("#ff7a8a"))
    # the bell
    x = cx - 110 * S
    body([(-200, 40), (-190, -60), (-130, -220), (-120, -390), (-40, -470), (40, -470), (120, -390), (130, -220), (190, -60), (200, 40)], x)
    cv.line([(x, base - 470 * S), (x, base - 660 * S)], 18 * S, ink, taper=(0, 0))
    # the Gergasi: a hill with shoulders
    x = cx + 240 * S
    body([(-280, 40), (-260, -260), (-160, -390), (-70, -420), (-50, -520), (50, -530), (70, -420), (160, -390), (260, -260), (280, 40)], x)
    eyes(x, base - 470 * S, 22 * S, 7 * S)
    # Koschei: tall, crowned, thin as a coat stand
    x = cx + 560 * S
    body([(-90, 40), (-110, -300), (-50, -440), (-40, -560), (40, -560), (50, -440), (110, -300), (90, 40)], x)
    for k in (-34, -12, 12, 34):
        cv.poly([(x + (k - 9) * S, base - 556 * S), (x + (k + 9) * S, base - 556 * S), (x + k * S, base - 620 * S)], ink)
    eyes(x, base - 516 * S, 16 * S, 5 * S)
    # the Vetala hanging from a dead limb
    x = cx + 830 * S
    limb = spline([(x - 200 * S, base - 560 * S), (x, base - 610 * S), (x + 230 * S, base - 540 * S)], 8)
    cv.line(limb, 20 * S, ink, taper=(0.1, 0.1))
    cv.line(spline([(x + 230 * S, base - 540 * S), (x + 200 * S, base - 280 * S), (x + 250 * S, base + 30 * S)], 8), 50 * S, ink, taper=(0.1, 0))
    body([(-44, -610), (44, -610), (64, -420), (40, -280), (-40, -280), (-64, -420)], x)
    cv.disc(x, base - 262 * S, 44 * S, ink)
    eyes(x, base - 252 * S, 16 * S, 5.5 * S)
    # the Eye opens in the cloud above them all
    ex, ey = cx + 60 * S, 170 * S
    lid = spline([(ex - 260 * S, ey), (ex, ey - 104 * S), (ex + 260 * S, ey), (ex, ey + 96 * S)], 10, closed=True)
    cv.poly(lid, hexc("#2a1a58"))
    cv.disc(ex, ey, 92 * S, hexc("#4a2a90"))
    cv.disc(ex, ey, 62 * S, hexc("#b17be8"))
    em.disc(ex, ey, 66 * S, hexc("#b17be8"))
    cv.disc(ex, ey, 26 * S, hexc("#0e0820"))


def bake_fear():
    rng = np.random.default_rng(31)
    wl, hl = W + int(240 * S), H + int(40 * S)
    cl_st = [(0.0, "#4a3f80"), (0.3, "#7a4f90"), (0.5, "#c9617e"), (0.7, "#f6915c"), (0.88, "#ffc678"), (1.0, "#ffe9b0")]
    s = sky(hl, wl, [(0.0, "#2a2a6e"), (0.3, "#5a3f8e"), (0.5, "#c0567e"), (0.62, "#f08a55"), (0.72, "#ffc56e")], seed=33, wash=0.02)
    save("fr_sky", s)
    save("fr_cl", paint_clouds(hl, wl, [(1500 * S, 640 * S, 1000 * S, 520 * S), (520 * S, 660 * S, 900 * S, 460 * S)], cl_st, seed=34, light=(0.5, 0.6, 0.45)))
    cv = Cv(hl, wl)
    em = Cv(hl, wl)
    fear_shapes(cv, em, wl / 2, 720 * S, rng)
    f = bake(cv.rgb, cv.a, passes=FINE, seed=35, overflow=2.2, under=1.2)
    save("fr_shapes", f)
    save("fr_em", bloom(em.rgb * em.a[..., None], sigmas=(5, 20, 70), gains=(1.0, 0.8, 0.7)))
    # ridges in front, nearly black against the sunset
    top = ridge(wl, 730 * S, 16 * S, 260 * S, 36, big=22 * S)
    rgb, a, _ = hill(hl, wl, top, [(0, "#1a1436"), (0.7, "#2c1f4a"), (1, "#a0506a")], seed=36, depth=120, base=0.42)
    save("fr_ridge1", bake(rgb, a, passes=FINE, seed=36))
    top = ridge(wl, 842 * S, 7 * S, 420 * S, 37, big=20 * S)
    rgb, a, _ = hill(hl, wl, top, [(0, "#0f0c24"), (0.7, "#1a1436"), (1, "#7a3f5a")], seed=37, depth=120, base=0.4)
    cv = Cv(hl, wl)
    cv.rgb, cv.a = rgb, a
    save("fr_ridge2", bake(cv.rgb, cv.a, passes=FINE, seed=37))
    save("fr_top2", top)
    stand, o = C.walker(0.0, 250 * S, amp=0.0)
    save("fr_me", _silhouette(stand, "#120c26", "#e0805a"))
    save("fr_meo", np.array(o, F32))


def _silhouette(sp, ink, rim):
    """Backlit figure: dark body with a warm line along one edge."""
    a = sp[..., 3]
    shifted = np.roll(a, int(2 * S) + 1, axis=1)
    edge = clamp01(a - shifted)
    rgb = hexc(ink)[None, None] * (1 - edge[..., None]) + hexc(rim)[None, None] * edge[..., None]
    return np.concatenate([rgb * a[..., None], a[..., None]], -1).astype(F32)


def shot_fear(sec, dur):
    p = ease(sec / dur)
    wl, hl = W + 240 * S, H + 40 * S
    c, cy = wl / 2, hl / 2
    cam = lerp(-40, 40, p) * S
    fr = Frame()
    fr.layer("fr_sky", c + cam * 0.1, cy)
    fr.layer("fr_cl", c + cam * 0.2 - sec * 8 * S, cy)
    rise = (1 - ease(clamp01((sec - 0.6) / (dur - 2.0)))) * 640 * S
    tr = smooth(0.4, 2.2, sec)
    fr.layer("fr_shapes", c + cam * 0.3, cy - rise, alpha=tr)
    fr.add(sample(load("fr_em"), c + cam * 0.3, cy - rise), 0.9 * tr)
    mist = smooth(250 * S, 760 * S, np.arange(H, dtype=F32))[:, None, None] * 0.62
    fr.img = fr.img * (1 - mist) + hexc("#b0507e") * mist
    fr.layer("fr_ridge1", c + cam * 0.5, cy)
    # the light drains toward the curse's violet
    k = smooth(0.8, dur - 0.6, sec)
    fr.grade(gain=lerp(np.array([1, 1, 1], F32), np.array([0.62, 0.5, 0.9], F32), k * 0.62), sat=lerp(1.0, 0.78, k))
    fr.layer("fr_ridge2", c + cam, cy)
    me = load("fr_me")
    o = load("fr_meo")
    top = load("fr_top2")
    x = int(1000 * S + cam * 0.0)
    fr.rgba(me, W / 2 + 200 * S - float(o[0]), float(top[x]) + 6 * S - float(o[1]) + 0)
    return fr


# ------------------------------------------------------------------ S07 close on the traveller
def bake_face():
    wl, hl = W + int(160 * S), H + int(60 * S)
    s = sky(hl, wl, [(0, "#3a6fb8"), (0.36, "#7cb0dc"), (0.6, "#f4dcae"), (0.72, "#ffc98a")], seed=41, wash=0.016)
    cl = paint_clouds(hl, wl, [(1480 * S, 660 * S, 1100 * S, 520 * S), (380 * S, 700 * S, 900 * S, 360 * S)], CLOUD_GOLD, seed=42)
    top = ridge(wl, 800 * S, 18 * S, 260 * S, 43, big=22 * S)
    rgb, a, _ = hill(hl, wl, top, [(0, "#2d6a70"), (0.6, "#6f9f7c"), (1, "#e0d39a")], seed=43, depth=200)
    from core import over_flat
    pic = over_flat(cl, s)
    pic = pic * (1 - a[..., None]) + rgb * a[..., None]
    save("fc_bg", ndi.gaussian_filter(pic, (3.2 * S, 3.2 * S, 0)))


def shot_face(sec, dur):
    p = ease(sec / dur)
    wl, hl = W + 160 * S, H + 60 * S
    fr = Frame()
    fr.layer("fc_bg", wl / 2 + lerp(-50, 50, p) * S, hl / 2)
    # animate on twos, like cels
    tt = np.floor(sec * 12) / 12
    bl = 0.0
    for bt in (1.3, 3.5):
        d = abs(tt - bt)
        if d < 0.13:
            bl = 1.0 - d / 0.13 * 0.4
    look = lerp(-0.015, 0.02, smooth(2.2, 3.2, sec))
    sp = C.bust(tt * 0.62, int(1080 * S), int(1340 * S), 760 * S, 330 * S, 214 * S, blink=bl, look=look)
    fr.rgba(sp, lerp(16, -16, p) * S, 40 * S)
    return fr


# ------------------------------------------------------------------ S15 dawn above the clouds
def bake_dawn():
    rng = np.random.default_rng(51)
    wl, ht = W + int(200 * S), int(1500 * S)
    hz = 880 * S
    s = sky(ht, wl, [(0, "#2a4a9a"), (0.26, "#5a7ec8"), (0.44, "#c8a8c8"), (0.54, "#ffcc9a"), (0.6, "#ffe9b0")], seed=52, wash=0.014)
    yy, xx = np.mgrid[0:ht, 0:wl].astype(F32)
    sx_, sy_ = 1320 * S, hz - 40 * S
    d = np.hypot(xx - sx_, yy - sy_)
    glow = np.exp(-d / (340 * S))[..., None]
    s = 1 - (1 - s) * (1 - glow * hexc("#ffd690") * 0.85)
    disc = smooth(70 * S, 66 * S, d)[..., None]
    s = s * (1 - disc) + hexc("#fffbe6") * disc
    rays = (np.sin(np.arctan2(yy - sy_, xx - sx_) * 22 + noise(ht, wl, scale=200 * S, seed=53)) * 0.5 + 0.5) ** 3 * np.exp(-d / (620 * S))
    s = 1 - (1 - s) * (1 - rays[..., None] * hexc("#ffe2a8") * 0.16)
    save("dn_sky", s)
    top_st = [(0.0, "#9a90cc"), (0.3, "#b8a4d0"), (0.5, "#e6bcb8"), (0.7, "#fad6ae"), (0.88, "#fff0d8"), (1.0, "#fffdf4")]
    save("dn_peaks", _peaks(ht, wl, hz))
    sea = [(x * S, hz + 300 * S + rng.normal() * 30 * S, rng.uniform(700, 1100) * S, rng.uniform(330, 470) * S) for x in np.linspace(-200, 2300, 7)]
    save("dn_sea1", paint_clouds(ht, wl, sea, top_st, seed=54, light=(0.62, -0.62, 0.42)))
    sea = [(x * S, hz + 560 * S + rng.normal() * 24 * S, rng.uniform(800, 1200) * S, rng.uniform(400, 520) * S) for x in np.linspace(-300, 2400, 6)]
    save("dn_sea2", paint_clouds(ht, wl, sea, top_st, seed=55, light=(0.62, -0.62, 0.42)))
    # the last rock
    cv = Cv(ht, wl)
    top = np.full(wl, 1e4, F32)
    xs = np.arange(wl, dtype=F32)
    top = 1040 * S + ((xs - 560 * S) / (520 * S)) ** 2 * 280 * S + noise1(wl * 2, 90 * S, seed=56)[:wl] * 12 * S
    rock = [(0, "#2a2448"), (0.5, "#544070"), (0.8, "#a86a70"), (1, "#ffc890")]
    rgb, a, _ = hill(ht, wl, top, rock, seed=57, depth=210, base=0.5, slope_gain=-50, form=80)
    save("dn_rock", bake(rgb, a, passes=FINE, seed=57))
    save("dn_top", top)
    st, o = C.walker(0.02, 300 * S, wind_t=0.0, shade=(1.0, -0.6), amp=0.0)
    save("dn_meo", np.array(o, F32))
    frames = [C.walker(0.02, 300 * S, wind_t=i / 16.0, shade=(1.0, -0.6), amp=0.0)[0] for i in range(16)]
    save("dn_me", np.stack(frames))


def _peaks(ht, wl, hz):
    cv = Cv(ht, wl)
    from core import over_flat
    for (cx, wd, h_) in ((240, 640, 300), (980, 520, 210), (1800, 760, 340), (1420, 360, 150)):
        x = np.arange(wl, dtype=F32)
        prof = hz + 120 * S - h_ * S * np.exp(-np.abs((x - cx * S) / (wd * S * 0.42)) ** 1.2)
        prof = prof + noise1(wl * 2, 50 * S, seed=int(cx))[:wl] * 12 * S
        rgb, a, _ = hill(ht, wl, prof, [(0, "#5a5a9a"), (0.5, "#8a78b0"), (1, "#f4b890")], seed=int(cx) + 3, depth=140, base=0.5, slope_gain=-70, form=60)
        cv.blend(0, 0, a, rgb)
    return bake(cv.rgb, cv.a, passes=FINE, seed=58)


def shot_dawn(sec, dur):
    p = ease(sec / dur)
    wl, ht = W + 200 * S, int(1500 * S)
    cy = lerp(ht - H / 2 - 40 * S, H / 2 + 200 * S, ease(clamp01(sec / (dur * 0.9))))
    c = wl / 2
    fr = Frame()
    fr.layer("dn_sky", c, cy)
    fr.layer("dn_peaks", c + (0.5 - p) * 30 * S, cy + (cy - ht / 2) * -0.02)
    fr.layer("dn_sea1", c + sec * 9 * S, cy)
    fr.layer("dn_sea2", c - sec * 14 * S, cy + (cy - ht / 2) * 0.1)
    fr.layer("dn_rock", c, cy + (cy - ht / 2) * 0.14)
    mf = load("dn_me")
    o = load("dn_meo")
    top = load("dn_top")
    x = int(620 * S)
    k = int(sec * 12) % 16
    y = float(top[x]) + 8 * S - float(o[1]) - (cy - H / 2) - (cy - ht / 2) * 0.14
    fr.rgba(mf[k], x - float(o[0]) - 0 * S, y)
    # the die goes up, glints, and falls out of the shot
    if sec > 5.2:
        q = (sec - 5.2) / 2.0
        hx = x + 150 * S + q * 90 * S
        hy = y + 90 * S - 760 * S * (q - 0.5 * q * q * 1.0) * 1.2
        g = C.die_sprite(int(90 * S), C.rot(sec * 7, sec * 5, sec * 3), glow=0.3)
        fr.rgba(g, hx - 45 * S, hy - 45 * S)
        add_points(fr.img, [hx], [hy], glow_disc(120 * S), hexc("#ffd070"), [0.6])
    return fr


# ------------------------------------------------------------------ S16 title
def bake_title():
    wl, hl = W + int(120 * S), H + int(40 * S)
    s = sky(hl, wl, [(0, "#3a86d0"), (0.4, "#7cc0ea"), (0.7, "#c8e6ee"), (0.9, "#f6f2e0")], seed=61, wash=0.014)
    save("tt_sky", s)
    save("tt_cl", paint_clouds(hl, wl, [(1620 * S, 1300 * S, 1200 * S, 640 * S), (240 * S, 1320 * S, 900 * S, 620 * S), (960 * S, 1340 * S, 1000 * S, 400 * S, 0.05)], CLOUD_DAY, seed=62))
    save("tt_die", C.die_sprite(int(92 * S), C.rot(-0.56, 0.66, 0.12), glow=0.1))


def shot_title(sec, dur):
    wl, hl = W + 120 * S, H + 40 * S
    fr = Frame()
    fr.layer("tt_sky", wl / 2, hl / 2)
    fr.layer("tt_cl", wl / 2 - sec * 7 * S, hl / 2 + 10 * S)
    return fr
