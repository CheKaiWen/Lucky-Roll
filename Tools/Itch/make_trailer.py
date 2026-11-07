"""Cuts the hot-blooded gameplay trailer from raw footage recorded in the real game.

Every shot is real gameplay and the sound effects are the game's own, placed on the frames where the game
played them. Each land plays its own boss music. Shots are lined up so that blasts land on the beat: the
tool knows which frame each blast happened on, and works backwards to where the shot has to start.

The game's boss music keeps one loudness throughout, so the build and the drops are made in the mix
(see trailer_audio.py).

Run it from the project root, once the footage has been recorded:

    python -I -X utf8 Tools/Itch/make_trailer.py <footage folder> Builds/Itch/LuckyRoll-gameplay.mp4

    --still    writes contact sheets next to the output instead of the video
    --audio    writes only the soundtrack, as a WAV next to the output
"""
import json
import os
import random
import re
import sys
import wave

import numpy as np
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "PV"))
sys.path.insert(0, HERE)

import trailer_audio as audio
from make_cover import read_png, write_png

WIDTH, HEIGHT, FPS, RATE = 1920, 1080, 60, audio.RATE
AUDIO = "Assets/CodexArt/Audio/"
MUSIC_FOLDER = AUDIO + "SevenLands_v03/"
LIBRARY = MUSIC_FOLDER + "LuckyAudioLibrary_SevenLands_v03.asset"
COVER = "Builds/Itch/cover_wide.png"

WHITE = (255, 255, 255)
PALE = (255, 246, 190)
GOLD = (255, 199, 51)
ORANGE = (255, 140, 30)
LILAC = (214, 168, 255)
PURPLE = (150, 90, 235)
PINK = (255, 150, 130)
RED = (235, 40, 50)
INK = (20, 10, 26)
CRIMSON = (150, 20, 50)

MUSIC_VOLUME = 0.9
EFFECT_VOLUME = 0.8
BITRATE = 20_000_000

# Slow motion runs at this share of normal speed.
SLOW_RATE = 0.22
# Frames for slow motion to ease back to full speed.
EASE_FRAMES = 16
# The push of the camera on a full-strength hit.
PUNCH_ZOOM = 0.1
PUNCH_DECAY_FRAMES = 9.0
SHAKE_PIXELS = 16.0
SPLIT_PIXELS = 9.0
IMPACT_FRAMES = 4
LINE_FRAMES = 12

# Footage before the first die of a climb lands.
LEAD_IN_FRAMES = 30

# A blast flies this long at most before it lands.
BLAST_FLIGHT_FRAMES = 60

# A flash is a swing of this much of full brightness, starting from below FLASH_DARK.
FLASH_SWING = 0.1
FLASH_DARK = 0.8
MAX_FLASHES = 3

# How hard each moment hits the camera.
PUNCH = {"blast_lucky": 1.0, "bust": 1.0, "signature": 0.5, "blast_normal": 0.28, "enemy_death": 0.16}

# How much each event makes a moment worth showing.
EXCITEMENT = {
    "blast_lucky": 8.0, "bust": 8.0, "curse": 2.0, "blast_normal": 1.0, "enemy_death": 2.5, "enemy_hit": 0.5,
    "dice_hit": 0.5, "lucky_ready": 1.0, "bell_108": 3.0, "signature": 6.0,
}

# The game plays these too, but over a montage they only clutter the mix.
LEFT_OUT = {
    "footstep_stone", "footstep_wood", "ui_hover", "ui_click", "ui_deny", "ui_back", "spawn_warning", "player_hurt",
    "door_open", "room_clear", "music_victory", "music_menu", "music_death", "signature", "boss_warning",
}

EFFECT_GAIN = {
    "throw_dice": 0.3, "dice_miss": 0.2, "dice_hit": 0.55, "enemy_hit": 0.4, "enemy_death": 0.6, "blast_normal": 0.6,
    "loot_coin": 0.25,
}

# So a burst of the same sound stays a rhythm and not a buzz.
EFFECT_GAP_SECONDS = {"blast_normal": 0.11, "enemy_hit": 0.07, "dice_hit": 0.06, "throw_dice": 0.08, "enemy_death": 0.06}

GLYPHS = {
    "A": ".XXX. X...X X...X XXXXX X...X X...X X...X", "B": "XXXX. X...X X...X XXXX. X...X X...X XXXX.",
    "C": ".XXXX X.... X.... X.... X.... X.... .XXXX", "D": "XXXX. X...X X...X X...X X...X X...X XXXX.",
    "E": "XXXXX X.... X.... XXXX. X.... X.... XXXXX", "F": "XXXXX X.... X.... XXXX. X.... X.... X....",
    "G": ".XXXX X.... X.... X.XXX X...X X...X .XXXX", "H": "X...X X...X X...X XXXXX X...X X...X X...X",
    "I": "XXXXX ..X.. ..X.. ..X.. ..X.. ..X.. XXXXX", "J": "..XXX ...X. ...X. ...X. ...X. X..X. .XX..",
    "K": "X...X X..X. X.X.. XX... X.X.. X..X. X...X", "L": "X.... X.... X.... X.... X.... X.... XXXXX",
    "M": "X...X XX.XX X.X.X X.X.X X...X X...X X...X", "N": "X...X XX..X X.X.X X..XX X...X X...X X...X",
    "O": ".XXX. X...X X...X X...X X...X X...X .XXX.", "P": "XXXX. X...X X...X XXXX. X.... X.... X....",
    "Q": ".XXX. X...X X...X X...X X.X.X X..X. .XX.X", "R": "XXXX. X...X X...X XXXX. X.X.. X..X. X...X",
    "S": ".XXXX X.... X.... .XXX. ....X ....X XXXX.", "T": "XXXXX ..X.. ..X.. ..X.. ..X.. ..X.. ..X..",
    "U": "X...X X...X X...X X...X X...X X...X .XXX.", "V": "X...X X...X X...X X...X X...X .X.X. ..X..",
    "W": "X...X X...X X...X X.X.X X.X.X XX.XX X...X", "X": "X...X X...X .X.X. ..X.. .X.X. X...X X...X",
    "Y": "X...X X...X .X.X. ..X.. ..X.. ..X.. ..X..", "Z": "XXXXX ....X ...X. ..X.. .X... X.... XXXXX",
    "0": ".XXX. X...X X..XX X.X.X XX..X X...X .XXX.", "1": "..X.. .XX.. ..X.. ..X.. ..X.. ..X.. .XXX.",
    "2": ".XXX. X...X ....X ...X. ..X.. .X... XXXXX", "3": "XXXX. ....X ....X .XXX. ....X ....X XXXX.",
    "4": "...X. ..XX. .X.X. X..X. XXXXX ...X. ...X.", "5": "XXXXX X.... XXXX. ....X ....X X...X .XXX.",
    "6": ".XXX. X.... X.... XXXX. X...X X...X .XXX.", "7": "XXXXX ....X ...X. ..X.. ..X.. ..X.. ..X..",
    "8": ".XXX. X...X X...X .XXX. X...X X...X .XXX.", "9": ".XXX. X...X X...X .XXXX ....X ....X .XXX.",
    ".": "..... ..... ..... ..... ..... ..... ..X..", "!": "..X.. ..X.. ..X.. ..X.. ..X.. ..... ..X..",
    "?": ".XXX. X...X ....X ...X. ..X.. ..... ..X..", ",": "..... ..... ..... ..... ..... ..X.. .X...",
    "-": "..... ..... ..... XXXXX ..... ..... .....", ":": "..... ..X.. ..... ..... ..... ..X.. .....",
    ">": "X.... .X... ..X.. ...X. ..X.. .X... X....", " ": "..... ..... ..... ..... ..... ..... .....",
}

_text_cache = {}


def lettering(text, cell, top, bottom, block=True):
    """Slanted pixel lettering in the style of the logo, as an RGBA picture."""
    key = (text, cell, top, bottom, block)
    if key in _text_cache:
        return _text_cache[key]

    columns = len(text) * 6 - 1
    mask = np.zeros((7, columns), bool)
    for index, letter in enumerate(text):
        for y, row in enumerate(GLYPHS[letter].split(" ")):
            for x, mark in enumerate(row):
                mask[y, index * 6 + x] = mark == "X"

    big = np.repeat(np.repeat(mask, cell, axis=0), cell, axis=1)
    height, width = big.shape
    slant = int(height * 0.16)
    depth = max(3, cell // 2) if block else 0
    edge = max(3, cell // 3)
    pad = edge + depth + 2
    field = np.zeros((height + pad * 2, width + slant + pad * 2), bool)
    for y in range(height):
        shift = (height - y) * slant // height
        field[y + pad, pad + shift:pad + shift + width] = big[y]

    extruded = np.zeros_like(field)
    for step in range(1, depth + 1):
        extruded |= np.roll(np.roll(field, step, axis=0), -step // 2, axis=1)

    outline = ndimage.binary_dilation(field | extruded, ndimage.generate_binary_structure(2, 2), iterations=edge)
    patch = np.zeros((*field.shape, 4), np.float32)
    patch[outline] = (*INK, 245)
    patch[extruded, :3] = CRIMSON
    patch[extruded, 3] = 255

    share = np.clip((np.arange(field.shape[0]) - pad) / height, 0.0, 1.0)[:, None, None]
    fill = np.array(top, np.float32) * (1.0 - share) + np.array(bottom, np.float32) * share
    fill = np.broadcast_to(fill, (*field.shape, 3))
    patch[field, :3] = fill[field]
    patch[field, 3] = 255

    _text_cache[key] = patch
    return patch


def overlay(frame, patch, center_x, center_y, opacity=1.0, scale=1.0):
    if scale != 1.0:
        height, width = patch.shape[:2]
        ys = np.clip((np.arange(int(height * scale)) / scale).astype(int), 0, height - 1)
        xs = np.clip((np.arange(int(width * scale)) / scale).astype(int), 0, width - 1)
        patch = patch[ys][:, xs]

    height, width = patch.shape[:2]
    left = int(center_x - width / 2)
    top = int(center_y - height / 2)
    x0, y0 = max(left, 0), max(top, 0)
    x1, y1 = min(left + width, WIDTH), min(top + height, HEIGHT)
    if x1 <= x0 or y1 <= y0:
        return

    part = patch[y0 - top:y1 - top, x0 - left:x1 - left]
    alpha = part[..., 3:4] / 255.0 * opacity
    frame[y0:y1, x0:x1] = frame[y0:y1, x0:x1] * (1.0 - alpha) + part[..., :3] * alpha


def speed_lines(seed):
    """Comic-book focus lines closing on the centre, on a coarse pixel grid like the cover."""
    rng = np.random.default_rng(seed)
    grid = 6
    height, width = HEIGHT // grid, WIDTH // grid
    ys, xs = np.mgrid[0:height, 0:width]
    dx, dy = xs - width / 2.0, (ys - height / 2.0) * 1.25
    radius = np.hypot(dx, dy)
    slices = 180
    reach = np.full(slices, 1e9)
    chosen = rng.choice(slices, 62, replace=False)
    reach[chosen] = rng.uniform(0.52, 0.86, len(chosen)) * (width / 2.0)
    index = ((np.arctan2(dy, dx) / (2.0 * np.pi) + 0.5) * slices).astype(int) % slices
    return np.repeat(np.repeat(radius > reach[index], grid, axis=0), grid, axis=1)


class Take:
    """One recording: its frames, what happened on each frame, and where the hero was."""

    def __init__(self, folder, name):
        self.name = name
        self.frames = np.memmap(os.path.join(folder, name + ".raw"), np.uint8, "r").reshape(-1, HEIGHT, WIDTH, 3)
        self.count = len(self.frames)
        self.usable = self.count
        self.events = []
        changes = []
        with open(os.path.join(folder, name + ".txt"), encoding="utf8") as file:
            for line in file:
                frame, cue = line.strip().split(" ", 1)
                if cue.startswith("total "):
                    changes.append((int(frame), int(cue[6:])))
                else:
                    self.events.append((int(frame), cue))

        # The room ending clears the charge, which is not a signature move.
        cues = dict((cue, frame) for frame, cue in self.events)
        if "room_clear" in cues:
            self.events = [(at, cue) for at, cue in self.events if cue != "signature" or at < cues["room_clear"] - 2]

        # When a boss falls the fight is over: a banner, then the results page.
        if "music_victory" in cues:
            self.usable = cues.get("room_clear", cues["music_victory"])

        self.total = np.zeros(self.count + 1, int)
        self.changed = np.zeros(self.count + 1, int)
        for index, (frame, total) in enumerate(changes):
            until = changes[index + 1][0] if index + 1 < len(changes) else self.count + 1
            self.total[frame:until] = total
            self.changed[frame:until] = frame

        self.hero = np.full((self.count, 2), 0.5, np.float32)
        self.crowd = np.zeros(self.count, int)
        track = os.path.join(folder, name + ".pos")
        if os.path.exists(track) and os.path.getsize(track):
            data = np.loadtxt(track, ndmin=2)
            frames = data[:, 0].astype(int)
            self.hero[frames, 0] = data[:, 1]
            self.hero[frames, 1] = 1.0 - data[:, 2]
            self.crowd[frames] = data[:, 3].astype(int)
            self.hero = ndimage.gaussian_filter1d(self.hero, 24.0, axis=0)

        self.score = np.zeros(self.count + 1)
        for frame, cue in self.events:
            if frame < self.count:
                self.score[frame] += EXCITEMENT.get(cue, 0.0)
        self.free = np.ones(self.count, bool)
        self.free[self.usable:] = False
        self.last_moment = None
        self.held = None

    def claim(self, first, last):
        self.free[max(0, first):max(0, last)] = False

    def is_free(self, first, last):
        return bool(self.free[max(0, first):min(self.usable, last)].all())

    def peak_before(self, frame):
        """The total that was spent on this moment. A blast lands a little after the total is zeroed."""
        return int(self.total[max(frame - BLAST_FLIGHT_FRAMES, 0):frame + 1].max())

    def payoff(self, frame):
        """What follows a moment: the kills and the hits it sets off."""
        window = [cue for at, cue in self.events if frame <= at < frame + 45]
        return sum(EXCITEMENT.get(cue, 0.0) for cue in window) + self.peak_before(frame) * 0.6 + self.crowd[min(frame, self.count - 1)]

    def find(self, cue, before, after, least=0):
        """The best unused moment with this cue that has room for the shot around it."""
        best, best_score = None, -1.0
        for frame, name in self.events:
            first, last = int(frame - before), int(frame + after)
            if name != cue or first < 0 or last > self.usable:
                continue
            if self.peak_before(frame) < least or not self.is_free(first, min(last, self.usable)):
                continue
            score = self.payoff(frame)
            if score > best_score:
                best, best_score = frame, score
        return best

    def busiest(self, length):
        """The liveliest stretch of this length that has not been shown yet."""
        length = int(min(length, self.usable))
        running = np.concatenate(([0.0], np.cumsum(self.score[:self.usable])))
        windows = running[length:] - running[:-length]
        used = np.concatenate(([0], np.cumsum(~self.free[:self.usable])))
        clash = used[length:] - used[:-length] > 0
        windows = np.where(clash, -1.0, windows)
        return int(np.argmax(windows))

    def best_climb(self, cue, least, count):
        """The biggest climb of exactly this many steps, in the busiest room."""
        best, best_score = None, -1e9
        for frame, name in self.events:
            if name != cue or frame + 30 > self.usable or self.peak_before(frame) < least:
                continue
            first = self.climb_start(frame)
            if len(self.steps(first, frame)) != count:
                continue
            score = self.peak_before(frame) + float(self.crowd[first:frame].mean())
            if score > best_score:
                best, best_score = frame, score
        return best

    def steps(self, first, frame):
        """The frames where the total rose on the way to this moment."""
        rises = np.where(np.diff(self.total[first:frame + 1]) > 0)[0] + first + 1
        return [int(at) for at in rises]

    def climb_start(self, frame):
        """The last frame before the total began climbing to this moment."""
        peak = self.peak_before(frame)
        earliest = max(frame - BLAST_FLIGHT_FRAMES, 0)
        reached = earliest + int(np.argmax(self.total[earliest:frame + 1] == peak))
        zeros = np.where(self.total[:reached] == 0)[0]
        return int(zeros[-1]) if len(zeros) else 0


def load_wav(path):
    with wave.open(path, "rb") as file:
        assert file.getsampwidth() == 2, path
        channels = file.getnchannels()
        rate = file.getframerate()
        data = np.frombuffer(file.readframes(file.getnframes()), "<i2").astype(np.float32) / 32768.0
    assert rate == RATE, (path, rate)
    data = data.reshape(-1, channels)
    return np.repeat(data, 2, axis=1) if channels == 1 else data


def load_effects():
    """Maps each cue in the game's audio library to its sound files."""
    guid_to_path = {}
    for folder, _, names in os.walk(AUDIO):
        for name in names:
            if name.endswith(".wav.meta"):
                path = os.path.join(folder, name)
                with open(path, encoding="utf8") as file:
                    guid = re.search(r"guid: (\w+)", file.read()).group(1)
                guid_to_path[guid] = path[:-5]

    with open(LIBRARY, encoding="utf8") as file:
        text = file.read()

    effects = {}
    for block in re.split(r"\n  - id: ", text)[1:]:
        cue = block.split("\n", 1)[0].strip()
        if "music: 1" in block:
            continue
        paths = [guid_to_path[guid] for guid in re.findall(r"guid: (\w+), type: 3", block) if guid in guid_to_path]
        if paths:
            effects[cue] = [load_wav(path) for path in paths]
    return effects


def load_music():
    """Bar lengths come from the manifest, so odd metres like 7/8 still cut on the bar."""
    with open(MUSIC_FOLDER + "music-manifest.json", encoding="utf8") as file:
        manifest = json.load(file)

    tracks = {}
    for entry in manifest["files"]:
        sound = load_wav(entry["file"])
        tracks[entry["cue"].replace("music_", "")] = {"sound": sound, "bar": entry["seconds"] / entry["bars"], "bars": entry["bars"]}
    return tracks


def music_bars(track, first_bar, bars):
    """Part of a looping track, wrapping round its end, starting exactly on a bar."""
    start = int(round(first_bar * track["bar"] * RATE)) % len(track["sound"])
    count = int(round(bars * track["bar"] * RATE))
    indices = (start + np.arange(count)) % len(track["sound"])
    return track["sound"][indices]


class Text:
    """Words over a shot. `at` and `bars` count bars from the start of the shot."""

    def __init__(self, words, at=0.0, bars=None, y=540, cell=14, top=WHITE, bottom=None, x=WIDTH // 2, slam=True, band=False):
        self.words = words
        self.at = at
        self.bars = bars
        self.y = y
        self.cell = cell
        self.top = top
        self.bottom = bottom or top
        self.x = x
        self.slam = slam
        self.band = band


class Shot:
    def __init__(self, take, bars, hit=None, hit_at=0.0, least=0, slow=0.0, impact=False, rush=1.15, zoom=(1.04, 1.12),
                 texts=(), start=None, rate=None, climb=None, counter=None, plain=False, follow=False):
        self.take = take
        self.bars = bars
        self.hit = hit
        self.hit_at = hit_at
        self.least = least
        self.slow = slow
        self.impact = impact
        self.rush = rush
        self.zoom = zoom
        self.texts = texts
        self.start = start
        self.rate = rate
        self.climb = climb
        self.counter = counter
        self.plain = plain
        self.follow = follow


class Section:
    def __init__(self, track, first_bar, shots, low_pass=None, gain=1.0, enter=None, tail=0.0):
        self.track = track
        self.first_bar = first_bar
        self.shots = shots
        self.low_pass = low_pass
        self.gain = gain
        self.enter = enter
        self.tail = tail


def land(track, first_bar, bars, take_a, take_b, title, lucky, cursed):
    """One land: its fight and its boss to its own music, with its numbers."""
    half = bars / 2.0
    texts = (
        Text(title, 0.0, bars, 176, 8, PALE, GOLD),
        Text(lucky, 0.15, bars - 0.15, 770, 9, PALE, GOLD),
        Text(cursed, 0.3, bars - 0.3, 862, 7, LILAC, PURPLE),
    )
    return Section(track, first_bar, [
        Shot(take_a, half, "blast_lucky", half * 0.5, texts=texts, zoom=(1.0, 1.05)),
        Shot(take_b, half, "blast_lucky", half * 0.25, texts=tuple(Text(t.words, t.at - half, t.bars, t.y, t.cell, t.top, t.bottom, slam=False) for t in texts),
             zoom=(1.03, 1.08)),
    ], enter="land")


def boss(take, name, bars=0.5):
    return Shot(take, bars, "blast_lucky", 0.0, texts=(Text(name, 0.0, bars, 880, 9, WHITE, GOLD),), zoom=(1.08, 1.14), rush=1.2)


def style(take, name):
    return Shot(take, 0.5, "signature", 0.0, texts=(Text(name, 0.0, 0.5, 880, 10, PALE, GOLD),), zoom=(1.02, 1.08), rush=1.2)


def script():
    return [
        # Blackjack: anyone can read this. Twenty, one more roll, and the music is held down until it lands.
        Section("boss_vegas", 0, [
            Shot("vegas_climb", 4, "blast_lucky", 4.0, least=21, climb=(0.25, 0.75, 1.25, 1.75, 2.25, 2.5, 3.6), counter=(0.0, 4.0), zoom=(1.0, 1.24), texts=(
                Text("LUCKY 21", 0.2, 3.8, 124, 11, PALE, GOLD),
                Text("OVER 21 YOU BUST", 1.0, 3.0, 212, 7, WHITE, PINK),
                Text("ONE MORE ROLL?", 2.6, 1.4, 790, 14, WHITE, WHITE),
            )),
        ], low_pass=(190.0, 3200.0), gain=0.9, enter="riser"),
        Section("boss_vegas", 4, [
            Shot("vegas_climb", 2, "blast_lucky", 0.0, slow=2.6, impact=True, zoom=(1.16, 1.3), follow=True, texts=(
                Text("LUCKY!", 0.0, 1.4, 270, 34, PALE, ORANGE),
            ), rush=1.0),
            Shot("china_fight", 1, "blast_lucky", 0.5, texts=(Text("THROW", 0.0, 1.0, 250, 22),)),
            Shot("india_fight", 1, "blast_lucky", 0.5, texts=(Text("STACK", 0.0, 1.0, 250, 22),)),
            Shot("malaysia_fight", 1, "blast_lucky", 0.0, impact=True, texts=(Text("DETONATE", 0.0, 1.0, 250, 22, PALE, GOLD),)),
        ], gain=1.15, enter="drop"),

        # Every land believes in different numbers.
        Section("boss_vegas", 9, [
            Shot("menu", 2, start=92, rate=0.54, plain=True, texts=(
                Text("EVERY LAND HAS", 0.0, 2.0, 84, 12, PALE, GOLD, band=True),
                Text("ITS OWN NUMBERS", 0.5, 1.5, 1000, 12, PALE, GOLD, band=True),
            )),
        ], low_pass=(9000.0, 700.0), gain=0.8),
        land("boss_china", 12, 2, "china_fight", "china_boss", "LANTERN NIGHT MARKET", "LUCKY 8 18", "CURSED 4 14"),
        land("boss_vegas", 12, 2, "vegas_fight", "vegas_boss", "NEON CASINO", "LUCKY 7 21", "CURSED 13"),
        land("boss_japan", 8, 2, "japan_fight", "japan_boss", "MOUNTAIN TEMPLE", "LUCKY 7", "CURSED 4 9"),
        land("boss_malaysia", 8, 2, "malaysia_fight", "malaysia_boss", "KAMPUNG SENJA", "LUCKY 4 7", "CURSED 13"),
        land("boss_india", 8, 2, "india_fight", "india_boss", "KOLAM STREET", "LUCKY 11 21", "CURSED 10 20"),
        land("boss_arabia", 8, 2, "arabia_fight", "arabia_boss", "BAZAAR OF A THOUSAND NIGHTS", "LUCKY 5 15", "CURSED: THE EYE DECIDES"),
        land("boss_russia", 8, 3, "russia_fight", "russia_boss", "THE THRICE-NINE KINGDOM", "LUCKY 3 9 27", "CURSED 13"),

        # Greed. The music drains away, then the tape stops on the bust.
        Section("boss_vegas", 17, [
            Shot("vegas_bust", 3, "bust", 3.0, climb=(0.2, 0.6, 1.0, 1.4, 1.8), counter=(0.0, 3.0), zoom=(1.0, 1.2), texts=(
                Text("STOP NOW?", 1.8, 0.6, 150, 16, WHITE, WHITE),
                Text("OR ONE MORE ROLL?", 2.4, 0.6, 150, 12, PALE, GOLD),
            )),
        ], low_pass=(1600.0, 160.0), gain=0.85, enter="heartbeat"),
        Section("boss_vegas", 20, [
            Shot("vegas_bust", 1.5, "bust", 0.0, slow=2.5, impact=True, zoom=(1.18, 1.26), rush=1.0, follow=True, texts=(
                Text("BUST!", 0.0, 1.5, 270, 34, WHITE, RED),
            )),
        ], enter="silence"),

        # The finale: seven bosses, eight styles, no breath between them.
        Section("boss_china", 0, [
            boss("china_boss", "THE NIAN"),
            boss("vegas_boss", "THE ONE-ARMED KING"),
            boss("japan_boss", "THE CURSED BELL"),
            boss("malaysia_boss", "THE GERGASI"),
            boss("india_boss", "THE VETALA"),
            boss("arabia_boss", "THE IFRIT OF THE LAMP"),
            boss("russia_boss", "KOSCHEI THE DEATHLESS"),
            Shot("china_boss", 0.5, "blast_lucky", 0.0, impact=True, texts=(Text("7 BOSSES", 0.0, 0.5, 250, 26, PALE, GOLD),), zoom=(1.12, 1.2)),
            style("china_boss", "FIRECRACKER"),
            style("vegas_boss", "HIGH ROLLER"),
            style("japan_boss", "IAIDO"),
            style("malaysia_boss", "GULI"),
            style("india_boss", "CHAKRAM"),
            style("arabia_boss", "KHAMSA"),
            style("russia_boss", "MATRYOSHKA"),
            style("china_climb", "TRAVELLER"),
            Shot("china_climb", 1, "blast_lucky", 0.0, impact=True, texts=(Text("8 ATTACK STYLES", 0.0, 1.0, 250, 17, PALE, GOLD),), zoom=(1.12, 1.2)),
            Shot("arabia_fight", 1, "blast_lucky", 0.0, texts=(Text("ENDLESS MODE", 0.0, 1.0, 250, 19, WHITE, WHITE),), zoom=(1.0, 1.12)),
            Shot("china_boss", 2, "blast_lucky", 1.5, slow=1.0, impact=True, zoom=(1.1, 1.34), texts=(
                Text("HOW LUCKY ARE YOU?", 0.1, 1.9, 150, 12, WHITE, WHITE),
            )),
        ], enter="drop"),
    ]


def timing(frames, hit_at, shot):
    """How far the footage moves on each output frame."""
    rate = np.full(frames, shot.rate if shot.rate else shot.rush, np.float32)
    if shot.slow > 0.0:
        rate[:hit_at] = 1.0
        end = min(frames, hit_at + int(shot.slow * FPS))
        rate[hit_at:end] = SLOW_RATE
        ease = min(EASE_FRAMES, frames - end)
        if ease > 0:
            rate[end:end + ease] = np.linspace(SLOW_RATE, 1.0, ease)
            rate[end + ease:] = 1.0
    return rate


def place(take, shot, frames, hit_at, bar):
    """Decides which footage plays on each output frame of a shot."""
    if shot.climb:
        moment = take.best_climb(shot.hit, shot.least, len(shot.climb))
        assert moment is not None, (take.name, shot.hit)
        take.last_moment = moment
        first = take.climb_start(moment)
        steps = take.steps(first, moment)
        take.held = (steps[-1], moment + 1, take.peak_before(moment))
        assert len(steps) == len(shot.climb), (take.name, steps, shot.climb)
        print(f"  climb in {take.name}: {[int(take.total[s]) for s in steps]} to frame {moment}")
        out = [0.0] + [at * bar * FPS for at in shot.climb] + [float(hit_at)]
        source = [float(steps[0] - LEAD_IN_FRAMES)] + [float(s) for s in steps] + [float(moment)]
        return np.interp(np.arange(frames), out, source)

    rate = timing(frames, hit_at, shot)
    moved = np.concatenate(([0.0], np.cumsum(rate[:-1])))
    moved -= moved[min(hit_at, frames - 1)]
    before, after = -moved[0], moved[-1]

    if shot.start is not None:
        return shot.start + moved - moved[0]

    if shot.follow:
        take.claim(int(take.last_moment - 90), int(take.last_moment + after))
        return take.last_moment + moved

    if shot.hit:
        moment = take.find(shot.hit, before, after, shot.least)
        if moment is None:
            print(f"  no free {shot.hit} in {take.name}, using its busiest free stretch")
        else:
            take.claim(int(moment - before), int(moment + after))
            return moment + moved

    first = take.busiest(int(before + after) + 1)
    take.claim(first, int(first + before + after))
    return first + before + moved


class Plan:
    """A shot placed on the timeline, with everything needed to draw and hear it."""

    def __init__(self, take, shot, at, frames, positions, hit_at, bar):
        self.take = take
        self.shot = shot
        self.at = at
        self.frames = frames
        self.positions = positions
        self.hit_at = hit_at
        self.bar = bar
        self.punch = np.zeros(frames + 1, np.float32)
        self.impacts = []
        self.sounds = []

        limit = min(take.count, take.usable) - 1
        positions = np.clip(positions, 0, limit)
        self.positions = positions
        for frame, cue in take.events:
            if positions[0] <= frame <= positions[-1]:
                out = int(np.searchsorted(positions, frame))
                if out >= frames:
                    continue
                strength = 0.0 if shot.plain else PUNCH.get(cue, 0.0)
                if strength:
                    decay = np.exp(-np.arange(frames - out + 1) / PUNCH_DECAY_FRAMES) * strength
                    self.punch[out:] = np.maximum(self.punch[out:], decay)
                self.sounds.append((out, cue))

        if shot.impact:
            self.impacts.append(hit_at)


def lay_out(scenes, takes, tracks):
    """Puts every shot on the timeline and works out where each section's audio goes."""
    clock = 0.0
    plans = []
    sections = []
    for scene in scenes:
        track = tracks[scene.track]
        bar = track["bar"]
        begin = clock
        bars = 0.0
        pieces = []
        for shot in scene.shots:
            first_frame = int(round(clock * FPS))
            seconds = shot.bars * bar
            frames = int(round((clock + seconds) * FPS)) - first_frame
            hit_at = int(round(shot.hit_at * bar * FPS))
            take = takes[shot.take]
            positions = place(take, shot, frames, min(hit_at, frames - 1) if not shot.climb else hit_at, bar)
            plan = Plan(take, shot, first_frame, frames, positions, hit_at, bar)
            pieces.append(plan)
            plans.append(plan)
            clock += seconds
            bars += shot.bars
        sections.append((scene, begin, bars, pieces))
    return plans, sections, clock


def mix_sound(plans, sections, tracks, effects, total_seconds):
    length = int(total_seconds * RATE) + RATE
    music = np.zeros((length, 2), np.float32)
    effect_bus = np.zeros((length, 2), np.float32)
    rng = random.Random(7)
    hits = []
    last_played = {}

    big_boom = audio.boom(2.2, 1.5)
    small_boom = audio.boom(1.2, 0.7)
    swish = audio.whoosh(0.42)
    beat = audio.heartbeat()

    for index, (scene, begin, bars, pieces) in enumerate(sections):
        track = tracks[scene.track]
        start = int(begin * RATE)
        part = audio.fade(music_bars(track, scene.first_bar, bars), 0.002, 0.004)
        if scene.low_pass:
            part = audio.sweep_filter(part, scene.low_pass[0], scene.low_pass[1], 2.2 if scene.low_pass[1] > scene.low_pass[0] else 0.8)

        # Greed ends in silence: the tape stops, and nothing plays until the next section.
        if scene.enter == "silence":
            tail = audio.tape_stop(music_bars(track, scene.first_bar, 2), 0.75)
            part = np.zeros_like(part)
            part[:len(tail)] = tail

        audio.add(music, part, start, MUSIC_VOLUME * scene.gain)

        if scene.enter == "riser":
            rise = audio.riser(bars * track["bar"])
            audio.add(effect_bus, rise, start, 0.75)
            for bar in range(int(bars)):
                audio.add(effect_bus, beat, start + int(bar * track["bar"] * RATE), 0.55)
        elif scene.enter == "drop":
            audio.add(effect_bus, big_boom, start, 0.55)
            audio.add(effect_bus, effects["blast_lucky"][0], start, 0.7)
            audio.add(effect_bus, swish, start - len(swish), 0.8)
            hits.append(start)
        elif scene.enter == "land":
            audio.add(effect_bus, small_boom, start, 0.35)
            audio.add(effect_bus, swish, start - len(swish), 0.55)
            hits.append(start)
        elif scene.enter == "heartbeat":
            for bar in range(int(bars)):
                audio.add(effect_bus, beat, start + int(bar * track["bar"] * RATE), 0.8 + 0.15 * bar)
            audio.add(effect_bus, audio.riser(bars * track["bar"], 5), start, 0.5)
        elif scene.enter == "silence":
            audio.add(effect_bus, small_boom, start, 0.5)
            audio.add(effect_bus, effects["bust"][0], start, 1.0)
            hits.append(start)

    for plan in plans:
        for out, cue in plan.sounds:
            if cue in LEFT_OUT or cue not in effects:
                continue
            at = plan.at + out
            gap = EFFECT_GAP_SECONDS.get(cue, 0.0)
            if at / FPS - last_played.get(cue, -9.0) < gap:
                continue
            last_played[cue] = at / FPS
            place_at = int(at / FPS * RATE)
            audio.add(effect_bus, rng.choice(effects[cue]), place_at, EFFECT_VOLUME * EFFECT_GAIN.get(cue, 1.0))
            if cue in ("blast_lucky", "bust"):
                hits.append(place_at)

        if plan.shot.impact:
            at = int((plan.at + plan.hit_at) / FPS * RATE)
            if plan.hit_at:
                audio.add(effect_bus, small_boom, at, 0.4)
            hits.append(at)

    # The ending: the last blast rings out over the title.
    end = int((total_seconds - END_SECONDS) * RATE)
    audio.add(effect_bus, big_boom, end, 0.7)
    audio.add(effect_bus, effects["blast_lucky"][0], end, 0.9)
    audio.add(effect_bus, effects["bell_108"][0], end + int(0.15 * RATE), 0.7)
    hits.append(end)

    scene, _, bars, _ = sections[-1]
    track = tracks[scene.track]
    tail = music_bars(track, scene.first_bar + bars, END_SECONDS / track["bar"])
    tail = audio.sweep_filter(tail, 1100.0, 160.0, 1.0)
    tail = tail * np.linspace(1.0, 0.0, len(tail))[:, None] ** 1.5
    audio.add(music, tail, end, MUSIC_VOLUME * 0.7)

    # One last die, as if the game were asking again.
    audio.add(effect_bus, effects["throw_dice"][0], end + int(3.3 * RATE), 0.7)
    audio.add(effect_bus, effects["dice_hit"][0], end + int(3.75 * RATE), 0.8)
    audio.add(effect_bus, effects["lucky_ready"][0], end + int(3.85 * RATE), 0.7)

    music = audio.duck(music, hits, 0.4)
    mix = audio.master(music + effect_bus)
    print("soundtrack", audio.report(mix))
    return mix[:int(total_seconds * RATE)]


def framing(take, position, zoom):
    """The crop for a zoom: follows the hero without leaving the picture."""
    if zoom <= 1.001:
        return WIDTH / 2.0, HEIGHT / 2.0
    index = min(int(position), take.count - 1)
    half_w, half_h = WIDTH / 2.0 / zoom, HEIGHT / 2.0 / zoom
    x = np.clip(take.hero[index, 0] * WIDTH, half_w, WIDTH - half_w)
    y = np.clip(take.hero[index, 1] * HEIGHT, half_h, HEIGHT - half_h)
    return float(x), float(y)


def grab(take, position, zoom, center, shake):
    """A frame of footage. The recording is stored bottom row first."""
    ys = (np.arange(HEIGHT) - HEIGHT / 2.0) / zoom + center[1] + shake[1]
    xs = (np.arange(WIDTH) - WIDTH / 2.0) / zoom + center[0] + shake[0]
    ys = HEIGHT - 1 - np.clip(ys.astype(int), 0, HEIGHT - 1)
    xs = np.clip(xs.astype(int), 0, WIDTH - 1)
    return np.array(take.frames[int(position)][ys][:, xs])


def impact_frame(picture, phase):
    """The anime trick of one or two frames in stark two-tone at the instant of a hit."""
    light = picture.astype(np.float32).mean(axis=2) > 120.0
    first, second = (WHITE, INK) if phase < 2 else (INK, GOLD)
    result = np.empty_like(picture)
    result[light] = first
    result[~light] = second
    return result


class FlashGuard:
    """Holds whole-screen flashes to the safe limit by dimming any that would go over it."""

    def __init__(self):
        self.low = 1.0
        self.high = 0.0
        self.rising = False
        self.flashes = []

    def limit(self, picture, number):
        level = (float(picture[::6, ::6].mean()) / 255.0) ** 2.2
        self.low = min(self.low, level)

        if level - self.low >= FLASH_SWING and self.low < FLASH_DARK and not self.rising:
            self.flashes = [at for at in self.flashes if number - at < FPS]
            if len(self.flashes) >= MAX_FLASHES:
                target = self.low + FLASH_SWING * 0.9
                dimmed = picture.astype(np.float32) * (target / level) ** (1.0 / 2.2)
                return np.clip(dimmed, 0.0, 255.0).astype(np.uint8)
            self.flashes.append(number)
            self.rising = True
            self.high = level

        if self.rising:
            self.high = max(self.high, level)
            if self.high - level >= FLASH_SWING:
                self.rising = False
                self.low = level
        return picture


def flash_report(levels):
    """Counts whole-screen flashes per second, the measure used for photosensitivity (no more than 3)."""
    light = (np.array(levels, np.float32) / 255.0) ** 2.2
    change = np.diff(light)
    swings = []
    direction, start = 0, 0
    for index, step in enumerate(change):
        now = 1 if step > 0 else -1
        if now != direction:
            swings.append((start, index, abs(light[index] - light[start]), min(light[index], light[start])))
            direction, start = now, index
    big = [s[1] for s in swings if s[2] >= FLASH_SWING and s[3] < FLASH_DARK]
    worst = 0
    worst_at = 0.0
    for index, frame in enumerate(big):
        inside = sum(1 for other in big[index:] if other < frame + FPS)
        if inside // 2 > worst:
            worst, worst_at = inside // 2, frame / FPS
    print(f"flashes: {len(big) // 2} in total, worst {worst} per second at {worst_at:.1f}s")


def render(plans, total_seconds, mix, path, still):
    from mf_encoder import Mp4Writer

    lines = [speed_lines(seed) for seed in range(3)]
    pcm = (mix * 32000.0).astype(np.int16)
    # A stopped render must not cost the finished film, so the old file stays until this one is done.
    unfinished = os.path.splitext(path)[0] + ".rendering.mp4"
    writer = None if still else Mp4Writer(unfinished, WIDTH, HEIGHT, FPS, bitrate=BITRATE, audio_rate=RATE, audio_kbps=192)
    audio_at = 0
    sheet = []
    levels = []
    guard = FlashGuard()

    def emit(number, picture):
        nonlocal audio_at
        picture = guard.limit(picture, number)
        levels.append(float(picture[::6, ::6].mean()))
        if still:
            if number % still == 0:
                sheet.append((number, np.array(picture[::4, ::4])))
            return
        writer.write_frame(picture)
        target = int((number + 1) / FPS * RATE)
        writer.write_audio(pcm[audio_at:target])
        audio_at = target

    rng = np.random.default_rng(5)
    number = 0
    for plan in plans:
        shot = plan.shot
        take = plan.take
        for offset in range(plan.frames):
            if still and number % still:
                number += 1
                continue

            share = offset / max(plan.frames - 1, 1)
            punch = float(plan.punch[offset])
            position = plan.positions[offset]
            if shot.plain:
                raw = grab(take, position, 1.0, (WIDTH / 2.0, HEIGHT / 2.0), (0.0, 0.0))
            else:
                zoom = shot.zoom[0] + (shot.zoom[1] - shot.zoom[0]) * share + PUNCH_ZOOM * punch
                shake = rng.uniform(-1.0, 1.0, 2) * SHAKE_PIXELS * punch
                raw = grab(take, position, zoom, framing(take, position, zoom), shake)

            age = [offset - at for at in plan.impacts if 0 <= offset - at < LINE_FRAMES]
            if age and age[0] < IMPACT_FRAMES:
                raw = impact_frame(raw, age[0])

            split = int(SPLIT_PIXELS * punch)
            if split:
                raw[..., 0] = np.roll(raw[..., 0], split, axis=1)
                raw[..., 2] = np.roll(raw[..., 2], -split, axis=1)

            if age and age[0] >= IMPACT_FRAMES:
                raw[lines[(age[0] // 3) % len(lines)]] = (255, 250, 230)

            picture = raw.astype(np.float32)
            lift = 0.12 * punch
            if lift > 0.01:
                picture += (255.0 - picture) * lift

            moment = offset / FPS / plan.bar
            for text in shot.texts:
                age_bars = moment - text.at
                if age_bars >= 0.0 and (text.bars is None or age_bars < text.bars):
                    seconds = age_bars * plan.bar
                    patch = lettering(text.words, text.cell, text.top, text.bottom)
                    scale = 1.0 + 0.8 * max(0.0, 1.0 - seconds / 0.1) if text.slam else 1.0
                    opacity = min(1.0, seconds / 0.04) if text.slam else 1.0
                    jitter = 6.0 * max(0.0, 1.0 - seconds / 0.2) if text.slam else 0.0
                    if text.band:
                        reach = text.cell * 6
                        strip = picture[max(0, text.y - reach):min(HEIGHT, text.y + reach)]
                        strip[:] = strip * 0.1 + np.array(INK, np.float32) * 0.9
                    overlay(picture, patch, text.x + rng.uniform(-jitter, jitter), text.y + rng.uniform(-jitter, jitter), opacity, scale)

            if shot.counter and shot.counter[0] <= moment < shot.counter[1]:
                source = min(int(position), take.count)
                total = int(take.total[source])
                if take.held and take.held[0] <= source < take.held[1]:
                    total = max(total, take.held[2])
                pop = 1.0 + 0.5 * max(0.0, 1.0 - (source - take.changed[source]) / 10.0)
                patch = lettering(str(total), 20, WHITE, GOLD)
                overlay(picture, patch, WIDTH / 2, 356, 1.0, pop)

            emit(number, np.clip(picture, 0.0, 255.0).astype(np.uint8))
            number += 1

    end_card(number, emit, total_seconds, still)

    if writer is not None:
        writer.write_audio(pcm[audio_at:])
        writer.close()
        os.replace(unfinished, path)
    if still:
        columns = 5
        height, width = sheet[0][1].shape[:2]
        rows = (len(sheet) + columns - 1) // columns
        for page in range(0, rows, 6):
            part = sheet[page * columns:(page + 6) * columns]
            canvas = np.zeros((((len(part) + columns - 1) // columns) * height, columns * width, 3), np.uint8)
            for index, (_, picture) in enumerate(part):
                y, x = index // columns * height, index % columns * width
                canvas[y:y + height, x:x + width] = picture
            write_png(f"{path}.sheet{page // 6:02d}.png", canvas)
        print("sheets", (rows + 5) // 6, "with one frame every", still)
    if not still:
        flash_report(levels)
    print(f"{total_seconds:.1f} seconds, {int(round(total_seconds * FPS))} frames")


END_SECONDS = 5.5


def end_card(number, emit, total_seconds, still):
    """The cover slams in, and the call to play sits under it."""
    cover = read_png(COVER)[..., :3].astype(np.float32)
    ribbon = lettering("PLAY FREE IN YOUR BROWSER ON ITCH.IO", 7, WHITE, PALE, block=False)
    start = number
    frames = int(round(total_seconds * FPS))
    while number < frames:
        age = (number - start) / FPS
        if still and number % still:
            number += 1
            continue

        zoom = 1.0 + 0.3 * max(0.0, 1.0 - age / 0.12) + 0.03 * min(age / END_SECONDS, 1.0)
        ys = np.clip(((np.arange(HEIGHT) - HEIGHT / 2.0) / zoom + HEIGHT / 2.0).astype(int), 0, HEIGHT - 1)
        xs = np.clip(((np.arange(WIDTH) - WIDTH / 2.0) / zoom + WIDTH / 2.0).astype(int), 0, WIDTH - 1)
        picture = cover[ys][:, xs]
        if age > 0.7:
            picture[962:1050] = picture[962:1050] * 0.25 + np.array(INK, np.float32) * 0.75
            overlay(picture, ribbon, WIDTH / 2, 1004, min(1.0, (age - 0.7) / 0.1))

        flash = 0.85 * max(0.0, 1.0 - age / 0.22)
        picture += (255.0 - picture) * flash
        picture *= min(1.0, (total_seconds - number / FPS) / 0.5)
        emit(number, np.clip(picture, 0.0, 255.0).astype(np.uint8))
        number += 1


def main():
    folder, path = sys.argv[1], sys.argv[2]
    still = 20 if "--still" in sys.argv else 0

    scenes = script()
    names = {shot.take for scene in scenes for shot in scene.shots}
    takes = {name: Take(folder, name) for name in sorted(names)}
    tracks = load_music()
    effects = load_effects()

    plans, sections, clock = lay_out(scenes, takes, tracks)
    total_seconds = clock + END_SECONDS
    print(f"{len(plans)} shots, {clock:.1f} seconds of footage")
    mix = mix_sound(plans, sections, tracks, effects, total_seconds)

    if "--audio" in sys.argv:
        with wave.open(path + ".wav", "wb") as file:
            file.setnchannels(2)
            file.setsampwidth(2)
            file.setframerate(RATE)
            file.writeframes((mix * 32000.0).astype(np.int16).tobytes())
        return

    render(plans, total_seconds, mix, path, still)


if __name__ == "__main__":
    main()
