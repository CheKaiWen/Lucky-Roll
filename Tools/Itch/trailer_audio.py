"""Sound design for the gameplay trailer: the effects that give flat loop music a build and a drop.

The game's boss tracks stay at one loudness from start to end, which suits a loop and does nothing for a
trailer. The tension here comes from filtering the music, taking it away, and bringing it back on the beat.
Everything is stereo float at RATE samples per second.
"""
import numpy as np
from scipy import signal

RATE = 44100
STFT_SIZE = 2048


def seconds_of(sound):
    return len(sound) / RATE


def stereo(mono):
    return np.column_stack((mono, mono)).astype(np.float32)


def fade(sound, start=0.01, end=0.01):
    """Short fades, so a cut never clicks."""
    result = sound.copy()
    first = min(int(start * RATE), len(result))
    last = min(int(end * RATE), len(result))
    if first:
        result[:first] *= np.linspace(0.0, 1.0, first)[:, None]
    if last:
        result[-last:] *= np.linspace(1.0, 0.0, last)[:, None]
    return result


def sweep_filter(sound, start_hz, end_hz, power=2.0, high_pass=False):
    """A low-pass, or a high-pass, whose cutoff slides from start_hz to end_hz."""
    result = np.zeros_like(sound)
    for channel in range(sound.shape[1]):
        freqs, times, spectrum = signal.stft(sound[:, channel], RATE, nperseg=STFT_SIZE)
        share = np.clip(times / max(times[-1], 1e-6), 0.0, 1.0) ** power
        cutoff = np.exp(np.log(start_hz) * (1.0 - share) + np.log(end_hz) * share)
        ratio = (np.maximum(freqs, 1.0)[:, None] / cutoff[None, :]) ** 4
        mask = ratio / (1.0 + ratio) if high_pass else 1.0 / (1.0 + ratio)
        _, back = signal.istft(spectrum * mask, RATE, nperseg=STFT_SIZE)
        length = min(len(back), len(sound))
        result[:length, channel] = back[:length]
    return result


def tape_stop(sound, seconds):
    """The music winds down like a tape losing power. Returns the wound-down tail."""
    count = int(seconds * RATE)
    rate = np.linspace(1.0, 0.0, count) ** 1.6
    position = np.cumsum(rate)
    position = position[position < len(sound) - 1]
    source = np.arange(len(sound))
    left = np.interp(position, source, sound[:, 0])
    right = np.interp(position, source, sound[:, 1])
    level = np.linspace(1.0, 0.0, len(position)) ** 0.6
    return np.column_stack((left * level, right * level)).astype(np.float32)


def riser(seconds, seed=1):
    """Noise and a gliding tone that climb together into the next hit."""
    rng = np.random.default_rng(seed)
    count = int(seconds * RATE)
    share = np.linspace(0.0, 1.0, count)
    noise = rng.normal(0.0, 1.0, (count, 2)).astype(np.float32)
    noise = sweep_filter(noise, 300.0, 9000.0, 1.5) * 0.09

    pitch = 90.0 * (2.0 ** (share * 4.2))
    phase = np.cumsum(pitch) / RATE * 2.0 * np.pi
    tone = (np.sin(phase) + 0.5 * np.sin(phase * 2.01) + 0.3 * np.sin(phase * 3.02)) * 0.1
    wobble = 0.65 + 0.35 * np.sin(np.cumsum(4.0 + 18.0 * share) / RATE * 2.0 * np.pi)
    sound = noise + stereo(tone * wobble)
    return fade(sound * (share ** 2.2)[:, None], 0.0, 0.004)


def boom(seconds=1.6, size=1.0):
    """The sub hit under every big moment."""
    count = int(seconds * RATE)
    time = np.arange(count) / RATE
    pitch = 34.0 + 150.0 * np.exp(-time / 0.07)
    body = np.sin(np.cumsum(pitch) / RATE * 2.0 * np.pi) * np.exp(-time / (0.42 * size))
    rng = np.random.default_rng(2)
    crack = rng.normal(0.0, 1.0, count) * np.exp(-time / 0.022) * 0.5
    crack = signal.lfilter(*signal.butter(2, 3200.0 / (RATE / 2.0)), crack)
    return stereo(np.tanh((body + crack) * 2.2) * 0.8)


def whoosh(seconds=0.4, seed=3):
    """Air rushing into a cut. It ends sharply so that the cut itself is the hit."""
    rng = np.random.default_rng(seed)
    count = int(seconds * RATE)
    noise = rng.normal(0.0, 1.0, (count, 2)).astype(np.float32)
    swept = sweep_filter(noise, 500.0, 7000.0, 1.0)
    share = np.linspace(0.0, 1.0, count)
    return fade(swept * (share ** 3)[:, None] * 0.26, 0.0, 0.006)


def heartbeat():
    """Two thumps, for the moment of deciding."""
    count = int(0.42 * RATE)
    time = np.arange(count) / RATE
    thump = np.sin(2.0 * np.pi * (46.0 + 30.0 * np.exp(-time / 0.03)) * time) * np.exp(-time / 0.09)
    gap = int(0.17 * RATE)
    sound = np.zeros(count + gap)
    sound[:count] += thump
    sound[gap:gap + count] += thump * 0.7
    return stereo(sound * 0.9)


def add(mix, sound, start, gain=1.0):
    """Mixes a sound in at a sample position. Anything past either end is cut off."""
    if start < 0:
        sound = sound[-start:]
        start = 0
    if start >= len(mix) or len(sound) == 0:
        return
    length = min(len(sound), len(mix) - start)
    mix[start:start + length] += sound[:length] * gain


def duck(mix, hits, depth=0.5, recover=0.28):
    """Pulls the music down under each hit, so the hits punch through without getting louder."""
    level = np.ones(len(mix), np.float32)
    tail = int(recover * RATE)
    shape = 1.0 - depth * np.linspace(1.0, 0.0, tail) ** 2
    for hit in hits:
        start = max(0, hit)
        end = min(len(mix), start + tail)
        if end > start:
            level[start:end] = np.minimum(level[start:end], shape[:end - start])
    return mix * level[:, None]


def master(mix, peak=0.89):
    """A soft limiter and a final level, leaving headroom for video-site encoders."""
    limited = np.tanh(mix * 1.25)
    return limited * (peak / max(float(np.abs(limited).max()), 1e-6))


def report(mix):
    rms = 20.0 * np.log10(max(float(np.sqrt(np.mean(mix ** 2))), 1e-9))
    return {"seconds": round(seconds_of(mix), 2), "peak": round(float(np.abs(mix).max()), 3), "rms_db": round(rms, 1)}
