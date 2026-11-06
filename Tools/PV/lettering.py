"""Text for the PV. Glyphs come from the project's bundled Noto Sans SC (OFL) through Windows GDI,
then the title is re-inked with a tilted pen so it reads as hand lettering."""
import ctypes as C
import os

import numpy as np
from scipy import ndimage as ndi

from core import F32, S, clamp01, hexc, noise, smooth

_gdi = C.WinDLL("gdi32")
_gdi.CreateCompatibleDC.restype = C.c_void_p
_gdi.CreateCompatibleDC.argtypes = [C.c_void_p]
_gdi.CreateDIBSection.restype = C.c_void_p
_gdi.CreateDIBSection.argtypes = [C.c_void_p, C.c_void_p, C.c_uint, C.POINTER(C.c_void_p), C.c_void_p, C.c_uint]
_gdi.CreateFontW.restype = C.c_void_p
_gdi.CreateFontW.argtypes = [C.c_int] * 5 + [C.c_uint] * 8 + [C.c_wchar_p]
_gdi.SelectObject.restype = C.c_void_p
_gdi.SelectObject.argtypes = [C.c_void_p, C.c_void_p]
_gdi.DeleteObject.argtypes = [C.c_void_p]
_gdi.DeleteDC.argtypes = [C.c_void_p]
_gdi.SetBkColor.argtypes = [C.c_void_p, C.c_uint]
_gdi.SetTextColor.argtypes = [C.c_void_p, C.c_uint]
_gdi.SetBkMode.argtypes = [C.c_void_p, C.c_int]
_gdi.SetTextCharacterExtra.argtypes = [C.c_void_p, C.c_int]
_gdi.TextOutW.argtypes = [C.c_void_p, C.c_int, C.c_int, C.c_wchar_p, C.c_int]
_gdi.GetTextExtentPoint32W.argtypes = [C.c_void_p, C.c_wchar_p, C.c_int, C.c_void_p]
_gdi.AddFontResourceExW.argtypes = [C.c_wchar_p, C.c_uint, C.c_void_p]

_root = os.path.dirname(os.path.abspath(__file__))
FONT = os.path.normpath(os.path.join(_root, "..", "..", "Assets", "Resources", "Fonts", "NotoSansSC-Regular.otf"))
_loaded = False


class _BMI(C.Structure):
    _fields_ = [("size", C.c_uint32), ("w", C.c_int32), ("h", C.c_int32), ("planes", C.c_uint16), ("bits", C.c_uint16), ("comp", C.c_uint32),
                ("szimg", C.c_uint32), ("xp", C.c_int32), ("yp", C.c_int32), ("used", C.c_uint32), ("imp", C.c_uint32)]


def text_mask(text, px, spacing=0.0, weight=400, ss=4):
    """Anti-aliased coverage for one line of text. px is the em size in final pixels."""
    global _loaded
    if not _loaded:
        if _gdi.AddFontResourceExW(FONT, 0x10, None) == 0:
            raise OSError("could not load " + FONT)
        _loaded = True
    size = int(px * ss)
    dc = _gdi.CreateCompatibleDC(None)
    font = _gdi.CreateFontW(-size, 0, 0, 0, weight, 0, 0, 0, 1, 0, 0, 4, 0, "Noto Sans SC")
    _gdi.SelectObject(dc, font)
    extra = int(spacing * ss)
    _gdi.SetTextCharacterExtra(dc, extra)
    sz = (C.c_long * 2)()
    _gdi.GetTextExtentPoint32W(dc, text, len(text), sz)
    w, h = sz[0] + size, int(sz[1] * 1.2) + size // 2
    w = (w + ss - 1) // ss * ss
    h = (h + ss - 1) // ss * ss
    bmi = _BMI(40, w, -h, 1, 32, 0, 0, 0, 0, 0, 0)
    bits = C.c_void_p()
    bmp = _gdi.CreateDIBSection(dc, C.byref(bmi), 0, C.byref(bits), None, 0)
    _gdi.SelectObject(dc, bmp)
    _gdi.SetBkMode(dc, 2)
    _gdi.SetBkColor(dc, 0)
    _gdi.SetTextColor(dc, 0xFFFFFF)
    _gdi.TextOutW(dc, size // 2, size // 4, text, len(text))
    arr = np.ctypeslib.as_array(C.cast(bits, C.POINTER(C.c_ubyte)), shape=(h, w, 4))[..., 1].astype(F32) / 255.0
    arr = arr.copy()
    _gdi.DeleteObject(bmp)
    _gdi.DeleteObject(font)
    _gdi.DeleteDC(dc)
    m = arr.reshape(h // ss, ss, w // ss, ss).mean((1, 3))
    ys, xs = np.nonzero(m > 0.01)
    if ys.size == 0:
        return m
    pad = int(2 + px * 0.05)
    return m[max(ys.min() - pad, 0):ys.max() + pad, max(xs.min() - pad, 0):xs.max() + pad]


def pad_to(m, pad):
    return np.pad(m, pad)


def halo_sprite(mask, col, shadow="#1a1a30", radius=6.0, strength=0.55):
    """Ivory text on a soft dark halo, readable on any painted background."""
    pad = int(radius * 3) + 2
    m = np.pad(mask, pad)
    h = clamp01(ndi.gaussian_filter(m, radius) * 2.2 + ndi.gaussian_filter(m, radius * 0.4) * 1.0) * strength
    a = m + h * (1 - m)
    rgb = (hexc(col)[None, None] * m[..., None] + hexc(shadow)[None, None] * (h * (1 - m))[..., None])
    return np.concatenate([rgb, a[..., None]], -1).astype(F32)


def line_sprite(zh, en, zh_px=44, en_px=25, col="#fff8e6", shadow="#1a1a30"):
    """Centered subtitle block: Chinese line above, English below. Returns a premultiplied sprite."""
    a = text_mask(zh, zh_px * S, spacing=zh_px * 0.05 * S) if zh else None
    b = text_mask(en, en_px * S, spacing=en_px * 0.03 * S) if en else None
    w = max(x.shape[1] for x in (a, b) if x is not None)
    gap = int(10 * S)
    h = sum(x.shape[0] for x in (a, b) if x is not None) + gap
    m = np.zeros((h, w), F32)
    y = 0
    if a is not None:
        x = (w - a.shape[1]) // 2
        m[y:y + a.shape[0], x:x + a.shape[1]] = a
        y += a.shape[0] + gap
    if b is not None:
        x = (w - b.shape[1]) // 2
        m[y:y + b.shape[0], x:x + b.shape[1]] = np.maximum(m[y:y + b.shape[0], x:x + b.shape[1]], b * 0.92)
    return halo_sprite(m, col, shadow=shadow, radius=7 * S, strength=0.62)


def pen_inked(mask, grow, angle=-0.7, aspect=0.5, seed=5):
    """Fatten glyphs with a tilted oval pen and round every corner: friendly, hand-lettered."""
    pad = int(grow * 3) + 6
    m = np.pad(mask, pad)
    r = int(np.ceil(grow))
    yy, xx = np.mgrid[-r:r + 1, -r:r + 1].astype(F32)
    u_ = xx * np.cos(angle) + yy * np.sin(angle)
    v_ = -xx * np.sin(angle) + yy * np.cos(angle)
    pen = (u_ / grow) ** 2 + (v_ / (grow * aspect)) ** 2 <= 1
    fat = ndi.grey_dilation(m, footprint=pen)
    sm = ndi.gaussian_filter(fat, max(0.8, grow * 0.34))
    h, w = sm.shape
    amp = grow * 0.13
    n1 = noise(h, w, scale=60 * S, beta=2.2, seed=seed) * amp
    n2 = noise(h, w, scale=60 * S, beta=2.2, seed=seed + 1) * amp
    yy2, xx2 = np.mgrid[0:h, 0:w].astype(F32)
    w_ = ndi.map_coordinates(sm, [yy2 + n1, xx2 + n2], order=1)
    return smooth(0.42, 0.58, w_)


def title_sprites():
    """The title in ink: returns ink coverage and a reveal-order field."""
    zh = text_mask("幸运旅骰", 196 * S, spacing=34 * S, weight=400)
    ink = pen_inked(zh, 6.5 * S)
    h, w = ink.shape
    grad = np.linspace(0, 1, w, dtype=F32)[None, :]
    order = grad * 0.82 + (noise(h, w, scale=70 * S, beta=1.9, seed=9) * 0.08 + 0.1)
    return ink, order.astype(F32)
