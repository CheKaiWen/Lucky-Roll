"""Lucky Roll PV: bake every painting, then render and encode the film.

    python render.py bake            paint all layers (slow, parallel, cached)
    python render.py still 12.5 40   write stills at those seconds
    python render.py film out.mp4    render the film with its score

PV_SCALE sets resolution (1 = 1920 x 1080). No third-party tools beyond numpy and scipy.
"""
import multiprocessing as mp
import os
import sys
import time
import traceback

import numpy as np

import chars as C
import lettering as Lt
import music
import scenes_a as A
import scenes_b as B
import scenes_c as K
from core import F32, H, S, W, clamp01, ease, hexc, lerp, save_png, smooth
from kit import CACHE, Frame, add_points, finish, glow_disc, has, load, save

FPS = 24
BAR = 2.5
TOTAL = 42.2 * BAR

# name, start bar, end bar, dissolve in (seconds)
SHOTS = [
    ("open", 0, 4, 0), ("kampung", 4, 7, 0.7), ("walk", 7, 10, 0.6), ("moss", 10, 12, 0.5), ("hand", 12, 14, 0.4),
    ("fear", 14, 17, 0.5), ("face", 17, 19, 0.6), ("china", 19, 21, 0.25), ("vegas", 21, 23, 0), ("japan", 23, 25, 0),
    ("malaysia", 25, 27, 0), ("india", 27, 29, 0), ("arabia", 29, 31, 0), ("russia", 31, 33, 0), ("dawn", 33, 37, 0.5), ("title", 37, 43, 0.35),
]
RUN = {"open": A.shot_open, "kampung": A.shot_kampung, "moss": K.shot_moss, "hand": K.shot_hand, "fear": K.shot_fear, "face": K.shot_face,
       "china": B.shot_china, "vegas": B.shot_vegas, "japan": B.shot_japan, "malaysia": B.shot_malaysia, "india": B.shot_india, "arabia": B.shot_arabia,
       "russia": B.shot_russia, "dawn": K.shot_dawn, "title": K.shot_title}

LINES = [
    (1.4, 8.8, "每一片土地，都有自己相信的数字。", "Every land has a number it believes in."),
    (10.8, 16.9, "有人为它挂起红灯笼，有人为它跳过一层楼。", "Some hang red lanterns for it. Some skip a whole floor for it."),
    (18.2, 24.3, "雨停的那天，一位旅人走过村口。", "The day the rain stopped, a traveller came through the village."),
    (25.5, 29.6, "路边，躺着一颗不该在那里的骰子。", "By the road lay a die that should not have been there."),
    (30.6, 34.6, "它吸取好运，化作力量。", "It drinks in luck and turns it into strength."),
    (35.9, 42.2, "可是走到哪里，那里的人害怕什么，它就放大什么。", "But wherever you go, it magnifies what the people there fear."),
    (43.0, 47.2, "想要摆脱它，只有一路走下去。", "The only way to be rid of it is to keep walking."),
    (83.6, 87.4, "七片土地，七种信念。", "Seven lands. Seven beliefs."),
    (87.8, 92.4, "这一次，是好运选择了你，还是你抓住了好运？", "This time, did luck choose you, or did you catch it?"),
]
LANDS = [
    (19, "8", "灯笼夜市 · 中国", "LANTERN NIGHT MARKET · CHINA", "八，听着像发。四，听着像死。今夜，年兽醒了。", "Eight sounds like fortune. Four sounds like death. Tonight, the Nian wakes."),
    (21, "7", "霓虹赌场 · 拉斯维加斯", "NEON CASINO · LAS VEGAS", "两颗骰子最常掷出七。可是贪多一点，就爆了。", "Two dice land on seven most often. Push your luck, and you bust."),
    (23, "108", "山中古寺 · 日本", "MOUNTAIN TEMPLE · JAPAN", "一百零八声钟，敲去烦恼。这口钟，却再没人敲得响。", "108 tolls ring out the year's troubles. No one can ring this bell now."),
    (25, "4", "黄昏村庄 · 马来西亚", "KAMPUNG SENJA · MALAYSIA", "有人说，四的读音像 dapat，得到。今夜，巨人下山。", "Some say empat sounds like dapat, to receive. Tonight, the Gergasi comes down."),
    (27, "101", "米画长街 · 印度", "KOLAM STREET · INDIA", "礼金不给一百，给一百零一，让福气接着长。", "Never give a hundred. Give a hundred and one, so luck keeps growing."),
    (29, "5", "千夜集市 · 阿拉伯", "BAZAAR OF A THOUSAND NIGHTS · ARABIA", "五根手指，挡住嫉妒的眼睛。", "Five fingers, held up against the envious eye."),
    (31, "3×9", "三九之国 · 俄罗斯", "THE THRICE-NINE KINGDOM · RUSSIA", "车票前三位与后三位数字之和相等，就是好运。", "Add the first three digits, then the last three. If they match, you are lucky."),
]


# ------------------------------------------------------------------ baking
def bake_sprites():
    frames = [C.walker(i / 15.0, 280 * S)[0] for i in range(15)]
    save("sp_walk", np.stack(frames))
    save("sp_walko", np.array(C.walker(0, 280 * S)[1], F32))
    tiny = [C.walker(i / 15.0, 58 * S)[0] for i in range(15)]
    save("sp_tiny", np.stack(tiny))
    save("sp_tinyo", np.array(C.walker(0, 58 * S)[1], F32))


def bake_text():
    for i, (t0, t1, zh, en) in enumerate(LINES):
        save("tx_line%d" % i, Lt.line_sprite(zh, en))
    for i, (bar, num, name, en_name, zh, en) in enumerate(LANDS):
        save("tx_land%d" % i, Lt.line_sprite(zh, en, 38, 23))
        n = Lt.text_mask(num, 150 * S, spacing=2 * S)
        save("tx_num%d" % i, Lt.halo_sprite(Lt.pen_inked(n, 5.5 * S, seed=20 + i), "#ffe9a8", radius=9 * S, strength=0.62))
        save("tx_name%d" % i, Lt.line_sprite(name, en_name, 36, 19))
    ink, order = Lt.title_sprites()
    save("tx_ink", ink)
    save("tx_order", order)
    save("tx_en", Lt.text_mask("LUCKY   ROLL", 60 * S, spacing=24 * S))
    save("tx_sub", Lt.line_sprite("", "UNITY GAME JAM 2026", 20, 21, col="#31203f", shadow="#ffffff"))
    save("tx_code", Lt.line_sprite("全片的画面与音乐，都由代码写成", "Every frame and every note in this film was made with code", 26, 19, col="#31203f", shadow="#ffffff"))


JOBS = {"open": A.bake_open, "kampung": A.bake_kampung, "walk": A.bake_walk, "moss": K.bake_moss, "hand": K.bake_hand, "fear": K.bake_fear, "face": K.bake_face,
        "china": B.bake_china, "vegas": B.bake_vegas, "japan": B.bake_japan, "malaysia": B.bake_malaysia, "india": B.bake_india, "arabia": B.bake_arabia, "russia": B.bake_russia,
        "dawn": K.bake_dawn, "title": K.bake_title, "sprites": bake_sprites, "text": bake_text}


def bake_job(name):
    t0 = time.time()
    try:
        JOBS[name]()
        return name, round(time.time() - t0, 1), None
    except Exception:
        return name, 0, traceback.format_exc()


# ------------------------------------------------------------------ one frame
def walker_in_shot(sec):
    def draw(fr):
        f = load("sp_walk")
        o = load("sp_walko")
        k = int(sec * 12) % 15
        x, y = 860 * S, 902 * S
        yy, xx = np.mgrid[int(y - 22 * S):int(y + 22 * S), int(x - 140 * S):int(x + 140 * S)].astype(F32)
        sh = clamp01(1 - np.hypot((xx - x + 26 * S) / (120 * S), (yy - y) / (15 * S))) ** 0.8
        y0, x0 = int(y - 22 * S), int(x - 140 * S)
        fr.img[y0:y0 + sh.shape[0], x0:x0 + sh.shape[1]] *= (1 - sh[..., None] * 0.34 * np.array([0.9, 0.85, 0.7], F32))
        fr.rgba(f[k], x - float(o[0]), y - float(o[1]))
    return draw


def draw_shot(name, sec, dur):
    if name == "walk":
        return A.shot_walk(sec, dur, walker_in_shot(sec))
    fr = RUN[name](sec, dur)
    if name == "open" and sec > dur - 3.4:
        f = load("sp_tiny")
        o = load("sp_tinyo")
        k = int(sec * 12) % 15
        q = (sec - (dur - 3.4)) / 3.4
        fr.rgba(f[k], lerp(1330, 1420, q) * S - float(o[0]), lerp(944, 926, q) * S - float(o[1]))
    return fr


def overlay(img, sprite, x, y, alpha):
    h, w = sprite.shape[:2]
    x, y = int(x), int(y)
    ax, ay, bx, by = max(x, 0), max(y, 0), min(x + w, W), min(y + h, H)
    if ax < bx and ay < by and alpha > 0:
        s = np.asarray(sprite[ay - y:by - y, ax - x:bx - x])
        img[ay:by, ax:bx] = s[..., :3] * alpha + img[ay:by, ax:bx] * (1 - s[..., 3:4] * alpha)


def fade_env(t, t0, t1, f=0.45):
    return smooth(t0, t0 + f, t) * (1 - smooth(t1 - f, t1, t))


def type_over(img, t):
    for i, (t0, t1, zh, en) in enumerate(LINES):
        if t0 <= t <= t1:
            s = load("tx_line%d" % i)
            overlay(img, s, (W - s.shape[1]) / 2, 916 * S - s.shape[0] * 0.5 + 40 * S, fade_env(t, t0, t1))
    for i, (bar, num, name, en_name, zh, en) in enumerate(LANDS):
        t0, t1 = bar * BAR, (bar + 2) * BAR
        if t0 <= t <= t1:
            a = fade_env(t, t0 + 0.15, t1 - 0.05, 0.3)
            n = load("tx_num%d" % i)
            nm = load("tx_name%d" % i)
            drop = (1 - ease(clamp01((t - t0) / 0.5))) * -16 * S
            overlay(img, n, 70 * S, 50 * S + drop, a)
            overlay(img, nm, 70 * S + n.shape[1] + 6 * S, 50 * S + n.shape[0] * 0.5 - nm.shape[0] * 0.5, a)
            s = load("tx_land%d" % i)
            overlay(img, s, (W - s.shape[1]) / 2, 926 * S, fade_env(t, t0 + 0.5, t1 - 0.05, 0.3))
    return img


def title_over(img, t):
    t0 = 37 * BAR
    if t < t0:
        return img
    sec = t - t0
    ink = np.asarray(load("tx_ink"))
    order = np.asarray(load("tx_order"))
    h, w = ink.shape
    x, y = int((W - w) / 2), int(300 * S)
    q = clamp01(sec / 1.3) * 1.35 - 0.15
    rev = smooth(0.0, 0.05, q - order)
    a = (ink * rev)[..., None]
    col = hexc("#31203f")
    bleed = (1 - smooth(0.0, 0.25, q - order))[..., None] * 0.5
    img[y:y + h, x:x + w] = img[y:y + h, x:x + w] * (1 - a) + (col * (1 - bleed) + hexc("#c0407a") * bleed) * a
    # English under the title
    if sec > 1.2:
        m = np.asarray(load("tx_en"))
        hh, ww = m.shape
        a2 = (m * smooth(1.2, 2.0, sec))[..., None]
        xx, yy = int((W - ww) / 2), y + h + int(6 * S)
        img[yy:yy + hh, xx:xx + ww] = img[yy:yy + hh, xx:xx + ww] * (1 - a2) + hexc("#31203f") * a2
        d = load("tt_die")
        overlay(img, d, W / 2 - d.shape[1] / 2 + 18 * S, yy + hh / 2 - d.shape[0] / 2, smooth(1.2, 2.0, sec))
    if sec > 2.2:
        s = load("tx_sub")
        overlay(img, s, (W - s.shape[1]) / 2, 700 * S, smooth(2.2, 3.0, sec))
    if sec > 4.2:
        s = load("tx_code")
        overlay(img, s, (W - s.shape[1]) / 2, 950 * S, smooth(4.2, 5.0, sec))
    return img


def render_at(t, f=0):
    """Compose the frame at time t (seconds)."""
    active = []
    for i, (name, a, b, dis) in enumerate(SHOTS):
        t0, t1 = a * BAR, b * BAR
        nextdis = SHOTS[i + 1][3] if i + 1 < len(SHOTS) else 0
        if t0 - dis <= t < t1 + (nextdis if nextdis else 0) * 0:
            active.append((name, t0, t1, dis))
    img = None
    for name, t0, t1, dis in active:
        fr = draw_shot(name, t - t0 + dis, t1 - t0 + dis)
        if img is None or dis == 0:
            img = fr.img
        else:
            k = ease(clamp01((t - (t0 - dis)) / dis))
            img = img * (1 - k) + fr.img * k
    if img is None:
        img = np.zeros((H, W, 3), F32)
    # light events
    wh = hexc("#fff4dc")
    def flash(tc, up, down, amount):
        nonlocal img
        k = smooth(tc - up, tc, t) * (1 - smooth(tc, tc + down, t)) * amount
        if k > 0:
            img = img * (1 - k) + wh * k
    flash(14 * BAR, 0.5, 0.5, 0.82)
    flash(33 * BAR, 0.32, 0.9, 1.0)
    flash(37 * BAR, 0.12, 0.8, 0.9)
    img = type_over(img, t)
    img = title_over(img, t)
    img = finish(img, f)
    k = smooth(0.0, 1.6, t) * (1 - smooth(TOTAL - 2.0, TOTAL - 0.2, t))
    return img * k


def render_frame(f):
    img = render_at(f / FPS, f)
    return (np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8)


def film(path):
    from mf_encoder import Mp4Writer
    pcm = np.load(os.path.join(CACHE, "score.npy"))
    if os.path.exists(path):
        os.remove(path)
    n = int(TOTAL * FPS)
    w = Mp4Writer(path, W, H, FPS, bitrate=int(14_000_000 * max(S, 0.5) ** 2))
    block = music.SR // FPS
    t0 = time.time()
    with mp.Pool(int(os.environ.get("PV_JOBS", max(os.cpu_count() - 1, 2)))) as pool:
        for f, rgb in enumerate(pool.imap(render_frame, range(n), chunksize=3)):
            w.write_frame(rgb)
            a = pcm[f * block:(f + 1) * block]
            if a.shape[0]:
                w.write_audio(a)
            if f % 48 == 0:
                print("frame", f, "of", n, round(time.time() - t0), "s", flush=True)
    w.close()
    print("wrote", path, os.path.getsize(path) / 1e6, "MB in", round(time.time() - t0), "s")


if __name__ == "__main__":
    cmd = sys.argv[1]
    if cmd == "bake":
        names = sys.argv[2:] or list(JOBS)
        with mp.Pool(min(len(names), int(os.environ.get("PV_JOBS", max(os.cpu_count() - 1, 2))))) as pool:
            for name, sec, err in pool.imap_unordered(bake_job, names):
                print("baked", name, sec, err or "", flush=True)
    elif cmd == "still":
        out = os.environ.get("PV_OUT", CACHE)
        for a in sys.argv[2:]:
            t = float(a)
            save_png(os.path.join(out, "still_%05.1f.png" % t), render_at(t, int(t * FPS)))
    elif cmd == "score":
        music.render(os.path.join(CACHE, "score.npy"))
    elif cmd == "film":
        film(sys.argv[2])
