"""Cuts the gameplay trailer from raw footage recorded in the real game.

Every clip is real gameplay. The sound effects are the game's own, placed on the frames where the game
played them, and each land plays its own boss music. Cuts land on the beat of whichever track is playing.

Run it from the project root, once the footage has been recorded:

    python -I -X utf8 Tools/Itch/make_trailer.py <footage folder> Builds/Itch/LuckyRoll-gameplay.mp4

Add --still to write a few frames as PNG files next to the output instead of the whole video.
"""
import json
import os
import random
import re
import sys
import wave

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "PV"))
sys.path.insert(0, HERE)

WIDTH, HEIGHT, FPS, RATE = 1920, 1080, 60, 44100
AUDIO = "Assets/CodexArt/Audio/"
MUSIC_FOLDER = AUDIO + "SevenLands_v03/"
LIBRARY = MUSIC_FOLDER + "LuckyAudioLibrary_SevenLands_v03.asset"

WHITE = (255, 255, 255)
GOLD = (255, 199, 51)
GREEN = (90, 220, 130)
PURPLE = (190, 130, 255)
RED = (255, 90, 80)

MUSIC_VOLUME = 0.62
EFFECT_VOLUME = 0.8
IMPACT_VOLUME = 0.9

# How much each event makes a moment worth showing.
EXCITEMENT = {
    "blast_lucky": 8.0, "bust": 8.0, "curse": 2.0, "blast_normal": 1.5, "enemy_death": 2.5, "enemy_hit": 1.0,
    "dice_hit": 0.5, "lucky_ready": 1.0, "bell_108": 3.0, "boss_warning": 2.0,
}

# The game plays these too, but over a montage they only clutter the mix.
LEFT_OUT = {"footstep_stone", "footstep_wood", "ui_hover", "ui_click", "ui_deny", "spawn_warning", "player_hurt"}

EFFECT_GAIN = {"throw_dice": 0.35, "dice_miss": 0.25, "dice_hit": 0.6, "enemy_hit": 0.5, "enemy_death": 0.7}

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


def text_patch(text, cell, color):
    """White-hot pixel lettering with a dark edge, as an RGBA picture."""
    key = (text, cell, color)
    if key in _text_cache:
        return _text_cache[key]

    columns = len(text) * 6 - 1
    margin = 2
    mask = np.zeros((7 + margin * 2, columns + margin * 2), bool)
    for index, letter in enumerate(text):
        rows = GLYPHS[letter].split(" ")
        for y, row in enumerate(rows):
            for x, mark in enumerate(row):
                if mark == "X":
                    mask[y + margin, index * 6 + x + margin] = True

    big = np.repeat(np.repeat(mask, cell, axis=0), cell, axis=1)
    from scipy import ndimage

    edge = ndimage.binary_dilation(big, ndimage.generate_binary_structure(2, 1), iterations=max(3, cell // 2))
    patch = np.zeros((*big.shape, 4), np.float32)
    patch[edge] = (20, 12, 28, 235)
    patch[big, :3] = color
    patch[big, 3] = 255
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


class Take:
    def __init__(self, folder, name):
        self.name = name
        self.frames = np.memmap(os.path.join(folder, name + ".raw"), np.uint8, "r").reshape(-1, HEIGHT, WIDTH, 3)
        self.events = []
        with open(os.path.join(folder, name + ".txt"), encoding="utf8") as file:
            for line in file:
                frame, cue = line.split(" ", 1)
                self.events.append((int(frame), cue.strip()))
        self.count = len(self.frames)
        self.score = np.zeros(self.count + 1)
        for frame, cue in self.events:
            if frame < self.count:
                self.score[frame] += EXCITEMENT.get(cue, 0.0)
        self.free = np.ones(self.count, bool)

    def pick(self, length):
        """The busiest stretch of this length that has not been shown yet."""
        length = min(length, self.count)
        total = np.concatenate(([0.0], np.cumsum(self.score[:self.count])))
        windows = total[length:] - total[:-length]
        used = np.concatenate(([0], np.cumsum(~self.free)))
        clash = used[length:] - used[:-length] > 0
        windows = np.where(clash, -1.0, windows)
        start = int(np.argmax(windows))
        self.free[start:start + length] = False
        return start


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
    with open(MUSIC_FOLDER + "music-manifest.json", encoding="utf8") as file:
        manifest = json.load(file)

    tracks = {}
    for entry in manifest["files"]:
        sound = load_wav(entry["file"])
        tracks[entry["cue"].replace("music_", "")] = {"sound": sound, "bpm": entry["bpm"]}
    return tracks


def loudest_start(track, beats):
    """The bar to start from so this stretch of the track is its most intense."""
    seconds_per_bar = 4 * 60.0 / track["bpm"]
    samples_per_bar = seconds_per_bar * RATE
    bars = int(np.ceil(beats / 4))
    count = int(len(track["sound"]) / samples_per_bar) - bars
    best, best_level = 0, -1.0
    for bar in range(max(count, 1)):
        start = int(bar * samples_per_bar)
        part = track["sound"][start:start + int(bars * samples_per_bar)]
        level = float(np.mean(part ** 2))
        if level > best_level:
            best, best_level = bar, level
    return int(best * samples_per_bar)


def add(mix, sound, start, gain=1.0):
    if start >= len(mix) or start < 0:
        return
    length = min(len(sound), len(mix) - start)
    mix[start:start + length] += sound[:length] * gain


class Clip:
    def __init__(self, take, beats, punch=True):
        self.take = take
        self.beats = beats
        self.punch = punch


class Scene:
    def __init__(self, track, clips, texts=()):
        self.track = track
        self.clips = clips
        self.texts = texts


class Text:
    def __init__(self, words, beat, beats, y, cell, color=WHITE, x=WIDTH // 2, slam=True):
        self.words = words
        self.beat = beat
        self.beats = beats
        self.y = y
        self.cell = cell
        self.color = color
        self.x = x
        self.slam = slam


def land_scene(land, title, lucky, cursed, beats):
    """One land: its fights to its own boss music, with its numbers across the bottom."""
    return Scene(f"boss_{land}", [Clip(f"{land}_fight", beats // 2), Clip(f"{land}_fight", beats - beats // 2)], (
        Text(title, 0, beats, 150, 13, GOLD),
        Text(f"LUCKY {lucky}", 0.5, beats - 0.5, 840, 9, GREEN),
        Text(f"CURSED {cursed}", 1, beats - 1, 925, 9, PURPLE),
    ))


def script():
    return [
        Scene("boss_china", [Clip("china_boss", 4)], (Text("THROW DICE", 0, 4, 540, 20),)),
        Scene("boss_china", [Clip("vegas_fight", 4)], (Text("BUILD YOUR TOTAL", 0, 4, 540, 17),)),
        Scene("boss_china", [Clip("malaysia_boss", 4)], (Text("DETONATE", 0, 4, 540, 24, GOLD),)),
        Scene("boss_china", [Clip("russia_boss", 4)], (Text("ON A LUCKY NUMBER", 0, 4, 540, 16, GREEN),)),
        Scene("combat_china", [Clip("menu", 4, punch=False)], (
            Text("EVERY LAND HAS", 0, 4, 110, 10, GOLD, slam=False),
            Text("ITS OWN NUMBERS", 0, 4, 980, 10, GOLD, slam=False),
        )),
        land_scene("japan", "MOUNTAIN TEMPLE", "7", "4 9", 8),
        land_scene("china", "LANTERN NIGHT MARKET", "8 18", "4 14", 8),
        land_scene("vegas", "NEON CASINO", "7 21", "13", 8),
        land_scene("malaysia", "KAMPUNG SENJA", "4 7", "13", 8),
        land_scene("india", "KOLAM STREET", "11 21", "10 20", 8),
        land_scene("arabia", "BAZAAR OF 1001 NIGHTS", "5 15", "THE EYE DECIDES", 8),
        land_scene("russia", "THRICE-NINE KINGDOM", "3 9 27", "13", 8),
        Scene("boss_vegas", [Clip("vegas_bust", 8)], (
            Text("ONE MORE ROLL?", 0, 8, 150, 15, WHITE),
        )),
        Scene("boss_russia", [
            Clip("china_boss", 4), Clip("vegas_boss", 4), Clip("japan_boss", 4), Clip("malaysia_boss", 4),
            Clip("india_boss", 4), Clip("arabia_boss", 4), Clip("russia_boss", 4), Clip("china_boss", 4),
        ], (
            Text("7 BOSSES", 0, 16, 140, 16, RED),
            Text("8 ATTACK STYLES", 16, 16, 140, 14, GOLD),
        )),
    ]


def finish_frame(picture, lift):
    if lift > 0.0:
        picture += (255.0 - picture) * lift
    return np.clip(picture, 0.0, 255.0).astype(np.uint8)


def clip_picture(take, position, punch, base_zoom):
    """A frame of footage, pushed in a little, and harder for a moment on each big hit."""
    raw = take.frames[position][::-1]
    zoom = base_zoom + 0.09 * punch
    if zoom <= 1.001:
        return raw.astype(np.float32)

    ys = (np.arange(HEIGHT) - HEIGHT / 2) / zoom + HEIGHT / 2
    xs = (np.arange(WIDTH) - WIDTH / 2) / zoom + WIDTH / 2
    return raw[ys.astype(int)][:, xs.astype(int)].astype(np.float32)


def render(takes, scenes, music, effects, path, still):
    from mf_encoder import Mp4Writer

    rng = random.Random(7)
    plans = []
    clock = 0.0
    for scene in scenes:
        track = music[scene.track]
        beat_seconds = 60.0 / track["bpm"]
        scene_beats = sum(clip.beats for clip in scene.clips)
        music_start = loudest_start(track, scene_beats)
        beat_at = clock
        pieces = []
        for clip in scene.clips:
            seconds = clip.beats * beat_seconds
            frames = int(round((beat_at + seconds) * FPS)) - int(round(beat_at * FPS))
            take = takes[clip.take]
            start = take.pick(frames) if clip.take != "menu" else MENU_START
            pieces.append((clip, take, start, int(round(beat_at * FPS)), frames))
            beat_at += seconds
        plans.append((scene, track, beat_seconds, clock, beat_at, music_start, pieces))
        clock = beat_at

    ending = 4.0
    total_seconds = clock + ending
    total_frames = int(round(total_seconds * FPS))
    mix = np.zeros((int(total_seconds * RATE) + RATE, 2), np.float32)

    for scene, track, beat_seconds, start, end, music_start, pieces in plans:
        begin = int(start * RATE)
        length = int((end - start) * RATE)
        part = track["sound"][music_start:music_start + length].copy()
        fade = min(220, len(part))
        part[:fade] *= np.linspace(0.0, 1.0, fade)[:, None]
        part[-fade:] *= np.linspace(1.0, 0.0, fade)[:, None]
        add(mix, part, begin, MUSIC_VOLUME)

        for clip, take, first, at, frames in pieces:
            for frame, cue in take.events:
                if first <= frame < first + frames and cue in effects and cue not in LEFT_OUT:
                    choice = rng.choice(effects[cue])
                    place = int((at + frame - first) / FPS * RATE)
                    add(mix, choice, place, EFFECT_VOLUME * EFFECT_GAIN.get(cue, 1.0))
            add(mix, effects["blast_lucky"][0], int(at / FPS * RATE), IMPACT_VOLUME * 0.55)

    # The ending: the last blast rings out over the title.
    last = plans[-1][4]
    add(mix, effects["blast_lucky"][0], int(last * RATE), IMPACT_VOLUME)
    add(mix, effects["bell_108"][0], int((last + 0.15) * RATE), IMPACT_VOLUME * 0.8)

    mix = np.tanh(mix * 1.15)
    pcm = (mix * 32000.0).astype(np.int16)

    writer = None if still else Mp4Writer(path, WIDTH, HEIGHT, FPS, bitrate=24_000_000, audio_rate=RATE, audio_kbps=192)
    audio_at = 0
    shown = 0

    def emit(frame_number, picture):
        nonlocal audio_at, shown
        if still:
            if frame_number % 240 == 120:
                from make_cover import write_png

                write_png(f"{path}.{frame_number:05d}.png", picture[::2, ::2])
                shown += 1
            return
        writer.write_frame(picture)
        target = int((frame_number + 1) / FPS * RATE)
        writer.write_audio(pcm[audio_at:target])
        audio_at = target

    frame_number = 0
    for scene, track, beat_seconds, start, end, music_start, pieces in plans:
        for clip, take, first, at, frames in pieces:
            flashes = np.zeros(frames + 40)
            for frame, cue in take.events:
                if cue in ("blast_lucky", "bust") and first <= frame < first + frames:
                    flashes[frame - first:frame - first + 24] = np.maximum(
                        flashes[frame - first:frame - first + 24], np.exp(-np.arange(24) / 6.0))

            for offset in range(frames):
                moment = (frame_number / FPS - start) / beat_seconds
                punch = flashes[offset] if clip.punch else 0.0
                base = 1.0 + 0.05 * (offset / frames) if clip.punch else 1.0
                picture = clip_picture(take, first + min(offset, take.count - 1 - first), punch, base)
                lift = 0.16 * punch + 0.45 * max(0.0, 1.0 - offset / 6.0)

                for text in scene.texts:
                    age = moment - text.beat
                    if 0.0 <= age < text.beats:
                        seconds = age * beat_seconds
                        patch = text_patch(text.words, text.cell, text.color)
                        scale = 1.0 + 0.7 * max(0.0, 1.0 - seconds / 0.09) if text.slam else 1.0
                        opacity = min(1.0, seconds / 0.05) if text.slam else min(1.0, seconds / 0.2)
                        overlay(picture, patch, text.x, text.y, opacity, scale)

                emit(frame_number, finish_frame(picture, lift))
                frame_number += 1

    title = text_patch("LUCKY ROLL", 26, GOLD)
    tagline = text_patch("PLAY FREE IN YOUR BROWSER", 9, WHITE)
    credit = text_patch("7 LANDS   7 LANGUAGES", 7, GREEN)
    while frame_number < total_frames:
        age = (frame_number / FPS) - clock
        picture = np.zeros((HEIGHT, WIDTH, 3), np.float32)
        overlay(picture, title, WIDTH / 2, 420, 1.0, 1.0 + 0.5 * max(0.0, 1.0 - age / 0.1))
        if age > 0.5:
            overlay(picture, tagline, WIDTH / 2, 640, min(1.0, (age - 0.5) / 0.2))
        if age > 0.9:
            overlay(picture, credit, WIDTH / 2, 740, min(1.0, (age - 0.9) / 0.2))
        lift = 0.9 * max(0.0, 1.0 - age / 0.25)
        dim = min(1.0, (total_seconds - frame_number / FPS) / 0.6)
        emit(frame_number, finish_frame(picture * dim, lift))
        frame_number += 1

    if writer is not None:
        writer.write_audio(pcm[audio_at:int(total_seconds * RATE)])
        writer.close()
    print(f"{total_seconds:.1f} seconds, {frame_number} frames")


# In the menu footage the level grid has settled by here, and the zoom fills the screen 124 frames later.
MENU_START = 94


def main():
    folder, path = sys.argv[1], sys.argv[2]
    still = "--still" in sys.argv

    names = set()
    scenes = script()
    for scene in scenes:
        names.update(clip.take for clip in scene.clips)
    takes = {name: Take(folder, name) for name in names}
    render(takes, scenes, load_music(), load_effects(), path, still)


if __name__ == "__main__":
    main()
