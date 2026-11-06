"""H.264 + AAC .mp4 writer that talks straight to Windows Media Foundation.

No ffmpeg or Python packages: only ctypes and the encoders that ship with Windows.
"""
import ctypes as C
from ctypes import wintypes as W
import numpy as np


class GUID(C.Structure):
    _fields_ = [("d1", C.c_uint32), ("d2", C.c_uint16), ("d3", C.c_uint16), ("d4", C.c_ubyte * 8)]

    def __init__(self, text):
        super().__init__()
        p = text.strip("{}").split("-")
        self.d1, self.d2, self.d3 = int(p[0], 16), int(p[1], 16), int(p[2], 16)
        raw = bytes.fromhex(p[3] + p[4])
        for i in range(8):
            self.d4[i] = raw[i]


def _fourcc(s):
    return GUID("%08x-0000-0010-8000-00aa00389b71" % int.from_bytes(s.encode(), "little"))


MT_MAJOR = GUID("48eba18e-f8c9-4687-bf11-0a74c9f96a8f")
MT_SUB = GUID("f7e34c9a-42e8-4714-b74b-cb29d72c35e5")
MT_BITRATE = GUID("20332624-fb0d-4d9e-bd0d-cbf6786c102e")
MT_INTERLACE = GUID("e2724bb8-e676-4806-b4b2-a8d6efb44ccd")
MT_FRAME_SIZE = GUID("1652c33d-d6b2-4012-b834-72030849a37d")
MT_FRAME_RATE = GUID("c459a2e8-3d2c-4e44-b132-fee5156c7bb0")
MT_PAR = GUID("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6")
MT_STRIDE = GUID("644b4e48-1e02-4516-b0eb-c01ca9d49ac6")
MT_H264_PROFILE = GUID("3c036de7-3ad0-4c9e-9216-ee6d6ac21cb3")
MT_AUDIO_CH = GUID("37e48bf5-645e-4c5b-89de-ada9e29b696a")
MT_AUDIO_RATE = GUID("5faeeae7-0290-4c31-9e8a-c534f68d9dba")
MT_AUDIO_BPS = GUID("f2deb57f-40fa-4764-aa33-ed4f2d1ff669")
MT_AUDIO_BYTES = GUID("1aab75c8-cfef-451c-ab95-ac034b8e1731")
MT_AUDIO_ALIGN = GUID("322de230-9eeb-43bd-ab7a-ff412251541d")
MT_ALL_SAMPLES = GUID("c9173739-5e56-461c-b713-46fb995cb95f")
MTYPE_VIDEO = GUID("73646976-0000-0010-8000-00aa00389b71")
MTYPE_AUDIO = GUID("73647561-0000-0010-8000-00aa00389b71")
FMT_H264 = _fourcc("H264")
FMT_NV12 = _fourcc("NV12")
FMT_AAC = GUID("00001610-0000-0010-8000-00aa00389b71")
FMT_PCM = GUID("00000001-0000-0010-8000-00aa00389b71")

SET_UINT32, SET_UINT64, SET_GUID = 21, 22, 24
_plat = C.WinDLL("mfplat")
_rw = C.WinDLL("mfreadwrite")
_ole = C.WinDLL("ole32")


def _call(obj, index, *argtypes):
    """Return a callable for a COM vtable slot, checking the HRESULT."""
    vtbl = C.cast(obj, C.POINTER(C.POINTER(C.c_void_p))).contents
    fn = C.WINFUNCTYPE(C.c_long, C.c_void_p, *argtypes)(vtbl[index])

    def go(*a):
        hr = fn(obj, *a)
        if hr < 0:
            raise OSError("COM slot %d failed: 0x%08X" % (index, hr & 0xFFFFFFFF))
        return hr
    return go


def _set32(o, key, v):
    _call(o, SET_UINT32, C.POINTER(GUID), C.c_uint32)(C.byref(key), v)


def _set64(o, key, hi, lo):
    _call(o, SET_UINT64, C.POINTER(GUID), C.c_uint64)(C.byref(key), (hi << 32) | lo)


def _setg(o, key, v):
    _call(o, SET_GUID, C.POINTER(GUID), C.POINTER(GUID))(C.byref(key), C.byref(v))


def _new_type():
    t = C.c_void_p()
    hr = _plat.MFCreateMediaType(C.byref(t))
    if hr < 0:
        raise OSError("MFCreateMediaType 0x%08X" % (hr & 0xFFFFFFFF))
    return t


def rgb_to_nv12(rgb):
    """rgb: H x W x 3 uint8. Returns NV12 bytes (BT.709 limited range)."""
    h, w, _ = rgb.shape
    r, g, b = [rgb[..., i].astype(np.float32) for i in range(3)]
    y = 16 + 0.1826 * r + 0.6142 * g + 0.0620 * b
    u = 128 - 0.1006 * r - 0.3386 * g + 0.4392 * b
    v = 128 + 0.4392 * r - 0.3989 * g - 0.0403 * b
    u2 = 0.25 * (u[0::2, 0::2] + u[0::2, 1::2] + u[1::2, 0::2] + u[1::2, 1::2])
    v2 = 0.25 * (v[0::2, 0::2] + v[0::2, 1::2] + v[1::2, 0::2] + v[1::2, 1::2])
    out = np.empty(h * w * 3 // 2, np.uint8)
    out[:h * w] = np.clip(y + 0.5, 0, 255).astype(np.uint8).ravel()
    uv = np.empty((h // 2, w), np.uint8)
    uv[:, 0::2] = np.clip(u2 + 0.5, 0, 255).astype(np.uint8)
    uv[:, 1::2] = np.clip(v2 + 0.5, 0, 255).astype(np.uint8)
    out[h * w:] = uv.ravel()
    return out


class Mp4Writer:
    def __init__(self, path, w, h, fps, bitrate=16_000_000, audio_rate=48000, audio_kbps=192):
        self.w, self.h, self.fps = w, h, fps
        self.frame = 0
        self.audio_samples = 0
        self.audio_rate = audio_rate
        _ole.CoInitializeEx(None, 0)
        hr = _plat.MFStartup(0x00020070, 0)
        if hr < 0:
            raise OSError("MFStartup 0x%08X" % (hr & 0xFFFFFFFF))
        self.sink = C.c_void_p()
        _rw.MFCreateSinkWriterFromURL.argtypes = [W.LPCWSTR, C.c_void_p, C.c_void_p, C.POINTER(C.c_void_p)]
        hr = _rw.MFCreateSinkWriterFromURL(path, None, None, C.byref(self.sink))
        if hr < 0:
            raise OSError("MFCreateSinkWriterFromURL 0x%08X" % (hr & 0xFFFFFFFF))
        add = _call(self.sink, 3, C.c_void_p, C.POINTER(C.c_uint32))
        set_in = _call(self.sink, 4, C.c_uint32, C.c_void_p, C.c_void_p)

        v = _new_type()
        _setg(v, MT_MAJOR, MTYPE_VIDEO)
        _setg(v, MT_SUB, FMT_H264)
        _set32(v, MT_BITRATE, bitrate)
        _set32(v, MT_INTERLACE, 2)
        _set32(v, MT_H264_PROFILE, 100)
        _set64(v, MT_FRAME_SIZE, w, h)
        _set64(v, MT_FRAME_RATE, fps, 1)
        _set64(v, MT_PAR, 1, 1)
        s = C.c_uint32()
        add(v, C.byref(s))
        self.vs = s.value
        vi = _new_type()
        _setg(vi, MT_MAJOR, MTYPE_VIDEO)
        _setg(vi, MT_SUB, FMT_NV12)
        _set32(vi, MT_INTERLACE, 2)
        _set32(vi, MT_STRIDE, w)
        _set64(vi, MT_FRAME_SIZE, w, h)
        _set64(vi, MT_FRAME_RATE, fps, 1)
        _set64(vi, MT_PAR, 1, 1)
        set_in(self.vs, vi, None)

        a = _new_type()
        _setg(a, MT_MAJOR, MTYPE_AUDIO)
        _setg(a, MT_SUB, FMT_AAC)
        _set32(a, MT_AUDIO_CH, 2)
        _set32(a, MT_AUDIO_RATE, audio_rate)
        _set32(a, MT_AUDIO_BPS, 16)
        _set32(a, MT_AUDIO_BYTES, audio_kbps * 125)
        add(a, C.byref(s))
        self.ast = s.value
        ai = _new_type()
        _setg(ai, MT_MAJOR, MTYPE_AUDIO)
        _setg(ai, MT_SUB, FMT_PCM)
        _set32(ai, MT_AUDIO_CH, 2)
        _set32(ai, MT_AUDIO_RATE, audio_rate)
        _set32(ai, MT_AUDIO_BPS, 16)
        _set32(ai, MT_AUDIO_ALIGN, 4)
        _set32(ai, MT_AUDIO_BYTES, audio_rate * 4)
        _set32(ai, MT_ALL_SAMPLES, 1)
        set_in(self.ast, ai, None)
        _call(self.sink, 5)()

    def _write(self, stream, ptr, n, t100ns, d100ns):
        buf, smp = C.c_void_p(), C.c_void_p()
        hr = _plat.MFCreateMemoryBuffer(C.c_uint32(n), C.byref(buf))
        if hr < 0:
            raise OSError("MFCreateMemoryBuffer 0x%08X" % (hr & 0xFFFFFFFF))
        p = C.POINTER(C.c_ubyte)()
        _call(buf, 3, C.c_void_p, C.c_void_p, C.c_void_p)(C.byref(p), None, None)
        C.memmove(p, ptr, n)
        _call(buf, 4)()
        _call(buf, 6, C.c_uint32)(n)
        hr = _plat.MFCreateSample(C.byref(smp))
        if hr < 0:
            raise OSError("MFCreateSample 0x%08X" % (hr & 0xFFFFFFFF))
        _call(smp, 42, C.c_void_p)(buf)
        _call(smp, 36, C.c_longlong)(t100ns)
        _call(smp, 38, C.c_longlong)(d100ns)
        _call(self.sink, 6, C.c_uint32, C.c_void_p)(stream, smp)
        _call(smp, 2)()
        _call(buf, 2)()

    def write_frame(self, rgb_u8):
        data = rgb_to_nv12(rgb_u8)
        d = 10_000_000 // self.fps
        self._write(self.vs, data.ctypes.data, data.size, self.frame * 10_000_000 // self.fps, d)
        self.frame += 1

    def write_audio(self, pcm):
        """pcm: N x 2 int16."""
        n = pcm.shape[0]
        arr = pcm.astype("<i2")
        t = self.audio_samples * 10_000_000 // self.audio_rate
        self._write(self.ast, arr.ctypes.data, arr.nbytes, t, n * 10_000_000 // self.audio_rate)
        self.audio_samples += n

    def close(self):
        _call(self.sink, 11)()
        _call(self.sink, 2)()
        _plat.MFShutdown()
