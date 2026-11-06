"""The traveller and the die, drawn as cel animation: flat colour, one shadow tone, thin warm ink."""
import numpy as np
from scipy import ndimage as ndi

from core import F32, S, Cv, clamp01, hexc, lerp, noise, poly_mask, smooth, spline, stroke_poly

INK = hexc("#4b2c30")
SKIN, SKIN_S = hexc("#f7d5b6"), hexc("#e3a88d")
HAIR, HAIR_S, HAIR_L = hexc("#54213f"), hexc("#3a1730"), hexc("#8a3f5e")
RED, RED_S = hexc("#df5543"), hexc("#a93a3a")
GOLD, GOLD_S = hexc("#efb94f"), hexc("#b97f34")
PLUM, PLUM_S = hexc("#57294a"), hexc("#3d1c38")
SASH, SASH_S = hexc("#a12f52"), hexc("#74223f")
BOOT, BOOT_S = hexc("#5a3331"), hexc("#3c2226")
SCARF, SCARF_S = hexc("#fbeed4"), hexc("#dcc1a2")
BAG, BAG_S = hexc("#a98560"), hexc("#7a5c44")


class Ink:
    """A sprite canvas with cel-shaded shapes and tapered ink lines."""

    def __init__(self, h, w, shade=(-1.0, -0.7), lw=1.5, ss=2):
        self.ss = ss
        self.h, self.w = h * ss, w * ss
        self.cv = Cv(self.h, self.w)
        self.shade = np.array(shade, F32)
        self.lw = lw * ss

    def _xy(self, p):
        return np.asarray(p, np.float64) * self.ss

    def fill(self, pts, col, shadow=None, depth=8.0, line=True, lw=None, alpha=1.0):
        """Closed shape with an optional cel shadow on the side away from the light."""
        p = self._xy(pts)
        x0, y0 = int(max(np.floor(p[:, 0].min()) - 3, 0)), int(max(np.floor(p[:, 1].min()) - 3, 0))
        x1, y1 = int(min(np.ceil(p[:, 0].max()) + 3, self.w)), int(min(np.ceil(p[:, 1].max()) + 3, self.h))
        if x0 >= x1 or y0 >= y1:
            return
        m = poly_mask(y1 - y0, x1 - x0, p - [x0, y0]) * alpha
        self.cv.blend(x0, y0, m, col)
        if shadow is not None:
            d = self.shade * depth * self.ss
            q = p + d
            lit = poly_mask(y1 - y0, x1 - x0, q - [x0, y0])
            self.cv.blend(x0, y0, m * (1 - lit), shadow)
        if line:
            self.stroke(np.vstack([pts, pts[:1]]), lw)

    def stroke(self, pts, lw=None, col=INK, taper=(0.0, 0.0), alpha=1.0):
        self.cv.line(self._xy(pts), (self.lw if lw is None else lw * self.ss), col, alpha=alpha, taper=taper)

    def sprite(self):
        c = self.cv
        rgb = c.rgb * c.a[..., None]
        out = np.concatenate([rgb, c.a[..., None]], -1)
        n = self.ss
        h, w = self.h // n * n, self.w // n * n
        out = out[:h, :w].reshape(h // n, n, w // n, n, 4).mean((1, 3))
        return out.astype(F32)


def capsule(a, b, wa, wb, n=10):
    """Limb outline between two points with a width at each end."""
    a, b = np.asarray(a, np.float64), np.asarray(b, np.float64)
    d = b - a
    ln = np.hypot(*d) + 1e-6
    d = d / ln
    nm = np.array([-d[1], d[0]])
    pts = [a + nm * wa * 0.5, b + nm * wb * 0.5]
    for i in range(1, n):
        th = np.pi * i / n
        pts.append(b + nm * np.cos(th) * wb * 0.5 + d * np.sin(th) * wb * 0.5)
    pts.append(b - nm * wb * 0.5)
    pts.append(a - nm * wa * 0.5)
    for i in range(1, n):
        th = np.pi * i / n
        pts.append(a - nm * np.cos(th) * wa * 0.5 - d * np.sin(th) * wa * 0.5)
    return np.array(pts)


def lock(ink, root, tip, bend, width, col, shadow=None, lw=1.0, depth=0.0):
    """One soft clump of hair: fat near the root, tapering to a point."""
    r, e = np.asarray(root, np.float64), np.asarray(tip, np.float64)
    d = e - r
    nm = np.array([-d[1], d[0]])
    c = spline([r, (r + e) / 2 + nm * bend, e], 10)
    t = np.linspace(0, 1, len(c))
    wd = width * np.minimum(t * 5 + 0.15, 1) * (0.6 + 0.4 * np.sin(np.pi * np.minimum(t * 1.7, 1) * 0.5)) * (1 - t) ** 0.62
    poly = stroke_poly(c, wd)
    ink.fill(poly, col, shadow, depth=depth, line=False)
    n, k = len(c), len(c) // 3
    ink.stroke(poly[k:n], lw=lw, taper=(0.35, 0.0))
    ink.stroke(poly[n:2 * n - k], lw=lw, taper=(0.0, 0.35))


def wind_tail(root, length, width, t, flutter=1.0, droop=0.16, freq=1.25, sign=-1.0, n=34):
    """Scarf tail streaming back from root. Returns centre line and widths."""
    u_ = np.linspace(0, 1, n)
    x = root[0] + sign * length * u_ * (1 - 0.06 * u_)
    y = (root[1] + length * droop * u_ ** 1.6
         + flutter * length * 0.1 * u_ ** 1.1 * np.sin(2 * np.pi * (freq * u_ - t))
         + flutter * length * 0.035 * u_ * np.sin(2 * np.pi * (2.6 * u_ - t * 2 + 0.3)))
    return np.stack([x, y], 1), width * (0.72 + 0.28 * np.sin(np.pi * (u_ * 0.8 + 0.2)))


def draw_tail(ink, c, wd, fill=SCARF, shadow=SCARF_S, fringe=True, lw=None):
    poly = stroke_poly(c, wd)
    ink.fill(poly, fill, shadow, depth=wd.mean() * 0.22, lw=lw)
    if fringe:
        d = c[-1] - c[-3]
        d = d / (np.hypot(*d) + 1e-6)
        nm = np.array([-d[1], d[0]])
        for k in np.linspace(-0.46, 0.46, 7):
            b = c[-1] + nm * wd[-1] * k
            ink.stroke([b, b + d * wd[-1] * 0.34 + nm * k * 2], lw=1.0, col=hexc("#c7a884"), taper=(0, 0.5))


def head(ink, hx, hy, R, t=0.0, blink=0.0, detail=0.0, look=0.0, wind=1.0, lw=None, mouth=0.0):
    """Profile head facing right. R = head radius in sprite pixels. t drives hair motion."""
    P = lambda a: np.array(a, np.float64) * R + [hx, hy]
    lw = (lw if lw is not None else max(1.0, R * 0.024))
    sw = lambda ph, k=0.09: np.sin(2 * np.pi * (t + ph)) * k * wind
    # back of the hair, streaming in the wind behind the skull
    for (rx, ry, tx, ty, ph, wdt, bd) in [(-0.6, -0.84, -1.34, -1.08, 0.0, 0.34, 0.16), (-0.8, -0.56, -1.58, -0.66, 0.2, 0.38, -0.12), (-0.86, -0.26, -1.46, -0.16, 0.4, 0.34, 0.14),
                                          (-0.86, 0.02, -1.62, 0.2, 0.55, 0.36, -0.14), (-0.72, 0.26, -1.26, 0.54, 0.75, 0.34, 0.12), (-0.5, 0.38, -0.98, 0.86, 0.9, 0.32, -0.1)]:
        lock(ink, P((rx, ry)), P((tx, ty + sw(ph, 0.1))), bd, R * wdt, HAIR_S, lw=lw)
    face = P([(0.26, -1.0), (0.82, -0.56), (0.90, -0.14), (1.06, 0.15), (0.92, 0.29), (0.95, 0.42), (0.86, 0.5), (0.87, 0.6),
              (0.72, 0.84), (0.44, 0.95), (0.05, 0.72), (-0.34, 0.28), (-0.72, -0.2), (-0.34, -0.96)])
    fp = spline(face, 8, closed=True)
    # neck
    nk = P([(-0.32, 0.38), (0.38, 0.76), (0.32, 1.42), (-0.5, 1.42)])
    ink.fill(nk, SKIN_S, None, lw=lw)
    ink.fill(fp, SKIN, None, line=False)
    # jaw and cheek shade
    ink.cv.poly(spline(P([(-0.3, 0.3), (0.05, 0.66), (0.42, 0.88), (0.1, 0.92), (-0.34, 0.66)]), 6, closed=True) * ink.ss, SKIN_S, alpha=0.9)
    # profile line only on the face side
    ink.stroke(spline(P([(0.74, -0.62), (0.82, -0.4), (0.90, -0.14), (1.06, 0.15), (0.92, 0.29), (0.95, 0.42), (0.86, 0.5), (0.87, 0.6), (0.72, 0.84), (0.44, 0.95), (0.08, 0.74)]), 8),
               lw=lw, taper=(0.03, 0.05))
    # ear
    ink.fill(spline(P([(-0.14, -0.14), (0.03, -0.2), (0.1, 0.05), (-0.02, 0.26), (-0.14, 0.14)]), 5, closed=True), SKIN, SKIN_S, depth=R * 0.05, lw=lw * 0.8)
    if detail > 0:
        # cheek colour
        cheek = hexc("#f0987e")
        yy, xx = np.mgrid[0:ink.h, 0:ink.w].astype(F32) if R > 60 else (None, None)
        if yy is not None:
            cx, cy = (hx + 0.54 * R) * ink.ss, (hy + 0.3 * R) * ink.ss
            d = ((xx - cx) / (R * 0.34 * ink.ss)) ** 2 + ((yy - cy) / (R * 0.2 * ink.ss)) ** 2
            ink.cv.blend(0, 0, clamp01(1 - d) ** 1.5 * 0.5 * smooth(0.5, 1.0, ink.cv.a), cheek)
    # eye
    ex, ey = 0.6, -0.06
    Pe = lambda q: P((np.array(q, np.float64) - [ex, ey]) * 0.8 + [ex, ey])
    if blink < 0.75:
        o = 1 - blink
        s = R * 0.01 if detail else R
        if detail > 0:
            white = spline(Pe([(ex - 0.2, ey), (ex - 0.06, ey - 0.15 * o), (ex + 0.16, ey - 0.13 * o), (ex + 0.2, ey + 0.04), (ex + 0.02, ey + 0.13 * o)]), 6, closed=True)
            ink.fill(white, hexc("#fff8ee"), None, line=False)
            iris = spline(Pe([(ex - 0.03 + look, ey - 0.13 * o), (ex + 0.12 + look, ey - 0.12 * o), (ex + 0.15 + look, ey + 0.03), (ex + 0.06 + look, ey + 0.13 * o), (ex - 0.05 + look, ey + 0.08 * o)]), 6, closed=True)
            ink.fill(iris, hexc("#c07a22"), hexc("#6a3414"), depth=R * 0.055, line=False)
            ink.fill(spline(Pe([(ex + 0.02 + look, ey - 0.07 * o), (ex + 0.09 + look, ey - 0.06 * o), (ex + 0.1 + look, ey + 0.04 * o), (ex + 0.03 + look, ey + 0.05 * o)]), 5, closed=True), hexc("#2a1420"), None, line=False)
            ink.cv.disc((hx + (ex + 0.04 + look) * R) * ink.ss, (hy + (ey - 0.07) * R) * ink.ss, R * 0.026 * ink.ss, hexc("#ffffff"), soft=1.5)
            ink.stroke(spline(Pe([(ex - 0.26, ey + 0.03), (ex - 0.1, ey - 0.15 * o), (ex + 0.14, ey - 0.16 * o), (ex + 0.25, ey - 0.03)]), 7), lw=R * 0.042, taper=(0.3, 0.15))
            ink.stroke(spline(Pe([(ex - 0.12, ey + 0.13 * o), (ex + 0.03, ey + 0.16 * o), (ex + 0.15, ey + 0.1)]), 5), lw=R * 0.013, col=hexc("#a06a58"), taper=(0.3, 0.3))
        else:
            ink.cv.poly(spline(Pe([(ex - 0.08, ey - 0.15), (ex + 0.1, ey - 0.15), (ex + 0.12, ey + 0.1), (ex - 0.06, ey + 0.1)]), 5, closed=True) * ink.ss, INK)
            ink.cv.disc((hx + (ex + 0.03) * R) * ink.ss, (hy + (ey - 0.06) * R) * ink.ss, R * 0.04 * ink.ss, hexc("#ffffff"), soft=1)
    else:
        ink.stroke(spline(Pe([(ex - 0.22, ey + 0.0), (ex - 0.02, ey + 0.08), (ex + 0.22, ey - 0.0)]), 6), lw=R * 0.04, taper=(0.2, 0.2))
    # brow
    ink.stroke(spline(P([(ex - 0.2, ey - 0.3), (ex + 0.02, ey - 0.38), (ex + 0.25, ey - 0.3)]), 6), lw=R * 0.03, col=HAIR_S, taper=(0.2, 0.4))
    # mouth
    if detail > 0:
        ink.stroke(spline(P([(0.78, 0.46), (0.86, 0.47 + mouth), (0.92, 0.45)]), 4), lw=R * 0.014, taper=(0.3, 0.1))
    # the cap of the hair, then the soft locks laid over it
    cap = spline(P([(0.8, -0.62), (0.68, -0.98), (0.22, -1.2), (-0.36, -1.2), (-0.88, -0.92), (-1.08, -0.42), (-0.98, 0.04), (-0.62, 0.42), (-0.26, 0.52), (-0.14, 0.14), (0.08, -0.1), (0.44, -0.42)]), 7, closed=True)
    ink.fill(cap, HAIR, HAIR_S, depth=R * 0.12, lw=lw)
    for (rx, ry, tx, ty, bend, ph, wdt) in [(-0.3, -1.14, -1.02, -1.24, 0.14, 0.1, 0.32), (-0.64, -0.86, -1.3, -0.84, -0.1, 0.35, 0.34), (-0.86, -0.42, -1.3, -0.3, 0.12, 0.6, 0.3), (-0.8, -0.08, -1.2, 0.1, -0.1, 0.8, 0.28)]:
        lock(ink, P((rx, ry)), P((tx, ty + sw(ph))), bend, R * wdt, HAIR, HAIR_S, lw=lw, depth=R * 0.05)
    if detail > 0:
        ink.fill(spline(P([(-0.72, -0.8), (-0.2, -1.03), (0.34, -0.98), (0.6, -0.78), (0.28, -0.86), (-0.2, -0.88), (-0.58, -0.68)]), 6, closed=True), HAIR_L, None, line=False, alpha=0.7)
        for (a_, b_, c_) in [((-0.9, -0.76), (-0.5, -0.44), (-0.28, 0.16)), ((-0.5, -1.02), (-0.1, -0.64), (0.06, -0.2)), ((-1.0, -0.26), (-0.72, 0.02), (-0.5, 0.3))]:
            ink.stroke(spline(P([a_, b_, c_]), 7), lw=R * 0.012, col=HAIR_S, taper=(0.2, 0.5))
    # side lock before the ear, then the fringe
    lock(ink, P((0.0, -0.5)), P((0.1 + sw(0.2, 0.05), 0.66)), -0.12, R * 0.34, HAIR, HAIR_S, lw=lw, depth=R * 0.05)
    lock(ink, P((-0.16, -1.06)), P((0.22 + sw(0.0, 0.04), 0.02)), -0.1, R * 0.4, HAIR, HAIR_S, lw=lw, depth=R * 0.05)
    lock(ink, P((0.1, -1.1)), P((0.5 + sw(0.4, 0.04), -0.24)), -0.1, R * 0.36, HAIR, HAIR_S, lw=lw, depth=R * 0.05)
    lock(ink, P((0.36, -1.02)), P((0.8 + sw(0.7, 0.04), -0.38)), -0.08, R * 0.3, HAIR, HAIR_S, lw=lw, depth=R * 0.04)
    # the single upright strand
    ah = spline(P([(0.0, -1.16), (0.06, -1.5), (0.3, -1.64), (0.5 + sw(0.1, 0.06), -1.54)]), 7)
    ink.stroke(ah, lw=R * 0.075, col=HAIR, taper=(0.0, 0.85))


def walker(phase, U, wind_t=None, shade=(-1.0, -0.7), amp=1.0):
    """One frame of the side-on walk. U = figure height in sprite pixels. Returns sprite, foot origin."""
    wd, hg = int(U * 1.9), int(U * 1.32)
    ox, oy = wd * 0.66, hg * 0.96
    wt = phase if wind_t is None else wind_t
    ink = Ink(hg, wd, shade=shade, lw=max(0.9, U * 0.0036))
    P = lambda x, y: np.array([ox + x * U, oy - y * U])

    def leg(ph, near):
        a = 2 * np.pi * ph
        thigh = (np.radians(25) * np.sin(a) * amp + np.radians(3)) + (0 if amp else np.radians(5) * (1 if near else -1))
        knee = np.radians(6) + np.radians(50) * clamp01(np.sin(a - 1.45) * 1.15) ** 1.3 * amp
        bob = 0.013 * np.cos(2 * a) * amp
        hip = P(0, 0.495 + bob)
        kn = hip + np.array([np.sin(thigh), np.cos(thigh)]) * U * 0.235
        sh = thigh - knee
        an = kn + np.array([np.sin(sh), np.cos(sh)]) * U * 0.225
        toe_ang = sh * 0.45 + (0.32 * np.sin(a - 0.6)) * amp
        col, shc = (PLUM, PLUM_S) if near else (PLUM_S, hexc("#2e1530"))
        # boot
        f = np.array([np.cos(toe_ang), np.sin(toe_ang)])
        up = np.array([f[1], -f[0]])
        bt = np.array([an - f * U * 0.03 + up * U * 0.05, an + f * U * 0.022 + up * U * 0.05, an + f * U * 0.03 - up * U * 0.0,
                       an + f * U * 0.105 - up * U * 0.015, an + f * U * 0.112 - up * U * 0.045, an - f * U * 0.042 - up * U * 0.045])
        ink.fill(bt, BOOT if near else BOOT_S, BOOT_S if near else None, depth=U * 0.01)
        ink.stroke([bt[5] + up * U * 0.012, bt[4] + up * U * 0.012], col=INK, alpha=0.8)
        # baggy trouser
        n1 = np.array([np.cos(thigh), -np.sin(thigh)])
        n2 = np.array([np.cos(sh), -np.sin(sh)])
        pts = spline([hip + n1 * U * 0.078, kn + n1 * U * 0.078 + np.array([sh * U * 0.02, 0]), (kn + an) / 2 + n2 * U * 0.072, an + n2 * U * 0.04 + up * U * 0.05,
                      an - n2 * U * 0.04 + up * U * 0.05, (kn + an) / 2 - n2 * U * 0.078, kn - n1 * U * 0.08, hip - n1 * U * 0.09], 6, closed=True)
        ink.fill(pts, col, shc, depth=U * 0.022)
        ink.stroke([an + n2 * U * 0.04 + up * U * 0.06, an - n2 * U * 0.04 + up * U * 0.06], lw=2.2, col=GOLD_S if near else PLUM_S)
        ink.stroke(spline([kn + n1 * U * 0.02, (kn + an) / 2 + n2 * U * 0.012, an + n2 * U * 0.01 + up * U * 0.07], 5), lw=1.0, alpha=0.5, taper=(0.3, 0.4))

    def arm(ph, near):
        a = 2 * np.pi * ph
        sw = -np.radians(19) * np.sin(a) * amp + np.radians(2)
        el = np.radians(24) + np.radians(14) * np.sin(a + 0.7) * amp
        sh = P(0.0, 0.757)
        e = sh + np.array([np.sin(sw), np.cos(sw)]) * U * 0.135
        f = sw + el
        h_ = e + np.array([np.sin(f), np.cos(f)]) * U * 0.125
        col, shc = (RED, RED_S) if near else (RED_S, hexc("#7f2c36"))
        wr = lerp(e, h_, 0.82)
        hand = capsule(wr, h_ + (h_ - e) * 0.12, U * 0.034, U * 0.032)
        ink.fill(hand, SKIN if near else SKIN_S, SKIN_S if near else None, depth=U * 0.008)
        up = capsule(sh, e, U * 0.082, U * 0.08)
        ink.fill(up, col, shc, depth=U * 0.016)
        lo = capsule(e, wr, U * 0.08, U * 0.086)
        ink.fill(lo, col, shc, depth=U * 0.016)
        d = (wr - e) / (np.hypot(*(wr - e)) + 1e-6)
        nm = np.array([-d[1], d[0]])
        ink.fill(np.array([wr - d * U * 0.016 + nm * U * 0.047, wr + d * U * 0.012 + nm * U * 0.05, wr + d * U * 0.012 - nm * U * 0.05, wr - d * U * 0.016 - nm * U * 0.047]), GOLD, None)

    bob = 0.013 * np.cos(4 * np.pi * phase) * amp
    # scarf tails stream behind everything
    neck = P(-0.015, 0.815 + bob)
    c, w2 = wind_tail(neck, U * 0.62, U * 0.058, wt * 1.0 + 0.4, flutter=1.0, droop=0.34)
    draw_tail(ink, c, w2)
    arm(phase + 0.5, False)
    leg(phase + 0.5, False)
    # satchel behind the near leg
    strap_a, strap_b = P(0.03, 0.8 + bob), P(-0.095, 0.5 + bob)
    bx, by = P(-0.12, 0.46 + bob)
    sw = np.sin(2 * np.pi * phase * 2) * U * 0.006
    bag = np.array([(bx - U * 0.085 + sw, by - U * 0.075), (bx + U * 0.075 + sw, by - U * 0.075), (bx + U * 0.085 + sw, by + U * 0.065), (bx + U * 0.02 + sw, by + U * 0.085), (bx - U * 0.09 + sw, by + U * 0.07)])
    bag = spline(bag, 5, closed=True)
    ink.fill(bag, BAG, BAG_S, depth=U * 0.016)
    ink.fill(np.array([(bx - U * 0.085 + sw, by - U * 0.075), (bx + U * 0.075 + sw, by - U * 0.075), (bx + U * 0.08 + sw, by - U * 0.015), (bx - U * 0.09 + sw, by - U * 0.01)]), BAG_S, None)
    leg(phase, True)
    # jacket: waist sash and body
    w0 = P(-0.098, 0.49 + bob)
    ink.fill(np.array([P(-0.09, 0.545 + bob), P(0.095, 0.545 + bob), P(0.1, 0.49 + bob), w0]), SASH, SASH_S, depth=U * 0.01)
    tail = spline([P(0.06, 0.5 + bob), P(0.05 - np.sin(phase * 6.28) * 0.01, 0.42 + bob), P(0.02, 0.33 + bob)], 4)
    ink.fill(stroke_poly(tail, U * 0.05), SASH, SASH_S, depth=U * 0.008)
    body = spline([P(-0.095, 0.79 + bob), P(0.07, 0.8 + bob), P(0.11, 0.7 + bob), P(0.105, 0.53 + bob), P(-0.1, 0.525 + bob), P(-0.112, 0.66 + bob)], 6, closed=True)
    ink.fill(body, RED, RED_S, depth=U * 0.026)
    ink.stroke([P(-0.1, 0.535 + bob), P(0.105, 0.54 + bob)], lw=3.0, col=GOLD)
    for yy_ in (0.72, 0.66, 0.6):
        ink.stroke([P(0.052, yy_ + bob), P(0.098, yy_ + bob)], lw=2.0, col=GOLD)
    ink.stroke([strap_a, strap_b], lw=3.0, col=BAG_S)
    # head
    hb = bob + 0.006 * np.sin(4 * np.pi * phase + 1)
    R = U * 0.098
    head(ink, ox + U * 0.03, oy - (0.905 + hb) * U, R, t=wt, wind=1.0, lw=max(0.8, U * 0.0032))
    # scarf wrap in front of the neck and jaw
    wrap = spline([P(-0.095, 0.84 + bob), P(0.015, 0.862 + bob), P(0.102, 0.838 + bob), P(0.092, 0.776 + bob), P(-0.025, 0.762 + bob), P(-0.11, 0.788 + bob)], 6, closed=True)
    ink.fill(wrap, SCARF, SCARF_S, depth=U * 0.02)
    ink.stroke(spline([P(-0.08, 0.81 + bob), P(0.02, 0.825 + bob), P(0.09, 0.805 + bob)], 6), lw=1.0, col=hexc("#c7a884"), taper=(0.2, 0.2))
    arm(phase, True)
    # gold die charm at the hip
    cx_, cy_ = P(0.075, 0.45 + bob)
    ink.stroke([P(0.07, 0.53 + bob), (cx_, cy_)], lw=1.2, col=GOLD_S)
    ink.fill(np.array([(cx_ - U * 0.018, cy_ - U * 0.018), (cx_ + U * 0.018, cy_ - U * 0.018), (cx_ + U * 0.018, cy_ + U * 0.018), (cx_ - U * 0.018, cy_ + U * 0.018)]), GOLD, GOLD_S, depth=U * 0.005)
    return ink.sprite(), (ox, oy)


def bust(t, h, w, cx, cy, R, blink=0.0, look=0.0, wind=1.0, mouth=0.0):
    """Close-up: head and shoulders in profile, hair and scarf moving."""
    ink = Ink(h, w, shade=(-1.0, -0.6), lw=max(1.0, R * 0.011), ss=2)
    P = lambda a: np.array(a, np.float64) * R + [cx, cy]
    # scarf tails behind
    for (rx, ry, ln, ph, wd_) in ((-0.5, 1.42, 3.9, 0.0, 0.56), (-0.3, 1.66, 3.2, 0.4, 0.5)):
        c, wd = wind_tail(P((rx, ry)), ln * R, wd_ * R, t + ph, flutter=0.62 * wind, droop=0.14, freq=0.85)
        draw_tail(ink, c, wd, lw=max(1.2, R * 0.016))
    # shoulder and jacket
    sh = spline(P([(-1.3, 4.4), (-1.28, 2.9), (-0.86, 2.0), (0.3, 1.8), (0.86, 2.2), (1.14, 3.0), (1.24, 4.5)]), 8)
    ink.fill(sh, RED, RED_S, depth=R * 0.3)
    ink.stroke(spline(P([(0.5, 1.72), (0.62, 2.6), (0.6, 4.2)]), 8), lw=R * 0.05, col=GOLD)
    for yy_ in (2.4, 3.0, 3.6):
        ink.stroke(P([(0.46, yy_), (0.92, yy_ + 0.03)]), lw=R * 0.04, col=GOLD)
    ink.stroke(spline(P([(-0.82, 1.8), (-0.3, 2.9), (0.3, 4.3)]), 8), lw=R * 0.09, col=BAG_S)
    head(ink, cx, cy, R, t=t, blink=blink, detail=1.0, look=look, wind=wind, lw=R * 0.012, mouth=mouth)
    # scarf wrapped high around the neck
    mass = spline(P([(-1.0, 1.06), (-0.55, 0.96), (0.0, 0.99), (0.5, 1.07), (0.84, 1.16), (0.97, 1.34), (0.84, 1.54), (0.9, 1.72), (0.62, 1.9), (0.1, 1.96),
                     (-0.5, 1.94), (-0.96, 1.82), (-1.08, 1.62), (-1.0, 1.44), (-1.1, 1.24)]), 6, closed=True)
    ink.fill(mass, SCARF, SCARF_S, depth=R * 0.1)
    for (a_, b_, c_, wd_) in (((-1.02, 1.44), (-0.2, 1.6), (0.84, 1.5), 0.11), ((-0.74, 1.15), (-0.1, 1.24), (0.62, 1.22), 0.05), ((-0.9, 1.74), (-0.2, 1.82), (0.68, 1.74), 0.05)):
        fold = spline(P([a_, b_, c_]), 10)
        ink.fill(stroke_poly(fold, R * wd_, taper=(0.5, 0.5)), SCARF_S, None, line=False)
        ink.stroke(fold - [0, R * wd_ * 0.32], lw=R * 0.009, col=hexc("#b89a7a"), taper=(0.35, 0.35))
    drape = spline(P([(0.2, 1.84), (0.3, 2.3), (0.26, 2.9), (0.62, 2.96), (0.72, 2.3), (0.66, 1.82)]), 7, closed=True)
    ink.fill(drape, SCARF, SCARF_S, depth=R * 0.1)
    return ink.sprite()


# ------------------------------------------------------------------ the die
FACES = [
    (np.array([0, 0, 1.0]), np.array([1.0, 0, 0]), np.array([0, 1.0, 0]), 1),
    (np.array([0, 0, -1.0]), np.array([-1.0, 0, 0]), np.array([0, 1.0, 0]), 6),
    (np.array([1.0, 0, 0]), np.array([0, 0, -1.0]), np.array([0, 1.0, 0]), 3),
    (np.array([-1.0, 0, 0]), np.array([0, 0, 1.0]), np.array([0, 1.0, 0]), 4),
    (np.array([0, -1.0, 0]), np.array([1.0, 0, 0]), np.array([0, 0, 1.0]), 2),
    (np.array([0, 1.0, 0]), np.array([1.0, 0, 0]), np.array([0, 0, -1.0]), 5),
]
PIPS = {1: [(0, 0)], 2: [(-1, -1), (1, 1)], 3: [(-1, -1), (0, 0), (1, 1)], 4: [(-1, -1), (1, -1), (-1, 1), (1, 1)],
        5: [(-1, -1), (1, -1), (0, 0), (-1, 1), (1, 1)], 6: [(-1, -1), (1, -1), (-1, 0), (1, 0), (-1, 1), (1, 1)]}


def rot(ax, ay, az):
    cx, sx, cy, sy, cz, sz = np.cos(ax), np.sin(ax), np.cos(ay), np.sin(ay), np.cos(az), np.sin(az)
    return np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]]) @ np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]) @ np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]])


def die_sprite(size, R, glow=0.0, pip_col="#4a1f3a", face="#fff3d6", light=(-0.5, -0.75, 0.55), ss=3):
    """A rounded die. size = sprite side, R = rotation matrix. Returns premultiplied RGBA."""
    n = int(size) * ss
    cv = Cv(n, n)
    c = n / 2
    sc = n * 0.26
    L = np.array(light, np.float64)
    L /= np.linalg.norm(L)
    persp = 5.5
    base = hexc(face)
    warm = hexc("#ffd65c")
    sh_col = hexc("#b5977e")

    def proj(p):
        q = R @ p.T
        k = persp / (persp - q[2])
        return np.stack([c + q[0] * k * sc, c + q[1] * k * sc], 1)

    # silhouette first so the rounded corners read as a solid body
    th = np.linspace(0, 2 * np.pi, 72, endpoint=False)
    su, sv = np.sign(np.cos(th)) * np.abs(np.cos(th)) ** 0.13, np.sign(np.sin(th)) * np.abs(np.sin(th)) ** 0.13
    order = sorted(FACES, key=lambda f: (R @ f[0])[2])
    for nrm, a, b, val in order:
        wn = R @ nrm
        if wn[2] <= -0.05:
            continue
        pts3 = nrm + np.outer(su * 0.98, a) + np.outer(sv * 0.98, b)
        p2 = proj(pts3)
        lit = clamp01(0.5 + 0.62 * float(wn @ L))
        col = lerp(sh_col, base, lit)
        col = lerp(col, warm, glow * 0.45)
        cv.poly(p2, col)
        # rim light on the edge of each face
        inner = nrm + np.outer(su * 0.86, a) + np.outer(sv * 0.86, b)
        cv.line(np.vstack([proj(inner), proj(inner)[:1]]), 2.6 * ss, lerp(col, hexc("#ffffff"), 0.4), alpha=0.5, taper=(0, 0))
        cv.line(np.vstack([p2, p2[:1]]), 1.7 * ss * max(size / 200, 0.6), INK, alpha=0.8, taper=(0, 0))
        # pips
        for (pu, pv) in PIPS[val]:
            rr = 0.19 if val == 1 else 0.145
            ring = np.linspace(0, 2 * np.pi, 22, endpoint=False)
            p3 = nrm * 1.002 + np.outer(pu * 0.5 + np.cos(ring) * rr, a) + np.outer(pv * 0.5 + np.sin(ring) * rr, b)
            cv.poly(proj(p3), hexc("#c23a3a") if val == 1 else hexc(pip_col))
    rgb = cv.rgb * cv.a[..., None]
    out = np.concatenate([rgb, cv.a[..., None]], -1)
    h = n // ss * ss
    return out[:h, :h].reshape(h // ss, ss, h // ss, ss, 4).mean((1, 3)).astype(F32)


def hand_with_die(U, die, glow=0.0, tint=(1.0, 1.0, 1.0)):
    """A raised hand, palm to camera, with the die sitting at its fingertips. U = palm width in pixels."""
    h, w = int(U * 5.4), int(U * 3.6)
    ink = Ink(h, w, shade=(-0.9, -0.7), lw=max(1.3, U * 0.012))
    ox, oy = w * 0.5, h * 0.53
    P = lambda x, y: np.array([ox + x * U, oy + y * U])
    # sleeve and forearm from the bottom edge
    sl = spline([P(-0.82, 3.2), P(-0.62, 1.6), P(-0.5, 1.02), P(0.5, 1.0), P(0.72, 1.6), P(1.0, 3.2)], 7)
    arm = spline([P(-0.42, 1.8), P(-0.36, 0.7), P(0.36, 0.7), P(0.44, 1.8)], 6)
    ink.fill(arm, SKIN, SKIN_S, depth=U * 0.08)
    ink.fill(sl, RED, RED_S, depth=U * 0.2)
    ink.fill(stroke_poly(np.array([P(-0.56, 1.14), P(0.6, 1.12)]), U * 0.2), GOLD, GOLD_S, depth=U * 0.03)
    # fingers behind the die
    tips = [(-0.5, -1.18, -0.42, 0.0), (-0.17, -1.42, -0.15, -0.1), (0.17, -1.36, 0.14, -0.08), (0.48, -1.04, 0.42, 0.0)]
    for (tx, ty, bx, by) in tips:
        ink.fill(capsule(P(bx, by), P(tx, ty), U * 0.3, U * 0.235), SKIN, SKIN_S, depth=U * 0.05)
        ink.stroke(spline([P(lerp(bx, tx, 0.5) - 0.1, lerp(by, ty, 0.5)), P(lerp(bx, tx, 0.5) + 0.1, lerp(by, ty, 0.5) + 0.02)], 3), lw=U * 0.008, col=hexc("#c07f66"), taper=(0.2, 0.2))
    palm = spline([P(-0.6, -0.05), P(-0.52, 0.5), P(-0.34, 0.86), P(0.36, 0.86), P(0.56, 0.42), P(0.6, -0.08), P(0.1, -0.22)], 7, closed=True)
    ink.fill(palm, SKIN, SKIN_S, depth=U * 0.09)
    ink.stroke(spline([P(-0.52, 0.34), P(-0.1, 0.42), P(0.3, 0.18)], 6), lw=U * 0.01, col=hexc("#c07f66"), taper=(0.3, 0.3))
    ink.stroke(spline([P(-0.1, 0.8), P(-0.12, 0.45), P(0.1, 0.1)], 6), lw=U * 0.01, col=hexc("#c07f66"), taper=(0.3, 0.3))
    s = ink.sprite()
    tt = np.array(tint, F32)
    s[..., :3] *= tt
    d = np.asarray(die)
    dh = d.shape[0]
    x0, y0 = int(ox - dh / 2), int(oy - U * 0.72 - dh / 2)
    s[y0:y0 + dh, x0:x0 + dh] = d + s[y0:y0 + dh, x0:x0 + dh] * (1 - d[..., 3:4])
    # the thumb curls in front of the die
    ink2 = Ink(h, w, shade=(-0.9, -0.7), lw=max(1.3, U * 0.012))
    th = spline([P(0.5, 0.56), P(0.82, 0.2), P(0.8, -0.26), P(0.6, -0.52)], 7)
    wd = np.linspace(U * 0.46, U * 0.26, len(th))
    ink2.fill(stroke_poly(th, wd, taper=(0, 0.08)), SKIN, SKIN_S, depth=U * 0.06)
    t = ink2.sprite()
    t[..., :3] *= tt
    s = t + s * (1 - t[..., 3:4])
    return s, (ox, oy - U * 0.72)
