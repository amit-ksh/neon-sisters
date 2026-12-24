"""Building blocks for the placeholder sounds: oscillators, struck metal, noise, filters, loudness, files. Only numpy."""
import os
import wave

import numpy as np

RATE = 44100
CEILING = 10 ** (-1.5 / 20)
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "assets", "audio")


def seconds(length):
    """The time of every sample."""
    return np.arange(int(length * RATE)) / RATE


def noise(length, seed):
    return np.random.default_rng(seed).normal(0, 1, int(length * RATE))


def band(sound, low, high, soft=0.35):
    """Keeps what lies between two frequencies, with soft edges."""
    size = 2 * len(sound)
    spectrum = np.fft.rfft(sound, size)
    pitch = np.maximum(np.fft.rfftfreq(size, 1 / RATE), 1e-3)
    rise = 1 / (1 + (low / pitch) ** (2 / soft)) if low > 0 else 1
    fall = 1 / (1 + (pitch / high) ** (2 / soft)) if high < RATE / 2 else 1
    return np.fft.irfft(spectrum * rise * fall, size)[:len(sound)]


def closing(time, length, share=0.25):
    """Nothing stops dead: the last part goes down to silence."""
    return np.clip((length - time) / (share * length), 0, 1) ** 1.5


def fade(length, attack, decay):
    """Up within the attack, then away. decay = seconds until it has fallen by 60 dB."""
    time = seconds(length)
    return np.minimum(1, time / max(attack, 1e-4)) * np.exp(-6.9 * np.maximum(0, time - attack) / decay) * closing(time, length)


def tilt(sound, corner, gain):
    """Lifts everything above a corner by some decibels."""
    size = 2 * len(sound)
    pitch = np.maximum(np.fft.rfftfreq(size, 1 / RATE), 1e-3)
    rise = 1 + (10 ** (gain / 20) - 1) / (1 + (corner / pitch) ** 2)
    return np.fft.irfft(np.fft.rfft(sound, size) * rise, size)[:len(sound)]


def glide(start, end, length, bend=1.0):
    """A tone whose pitch moves from start to end."""
    time = seconds(length)
    way = np.minimum(1, time / length) ** bend
    return np.sin(2 * np.pi * np.cumsum(start * (end / start) ** way) / RATE)


def struck(base, ratios, weights, decays, length, seed=0, blur=0.0):
    """Metal or glass after a blow: every partial rings on its own. blur detunes pairs, so it beats like cast bronze."""
    time = seconds(length)
    dice = np.random.default_rng(seed)
    total = np.zeros(len(time))
    for ratio, weight, decay in zip(ratios, weights, decays):
        pitch = base * ratio
        if pitch > RATE * 0.45:
            continue
        ring = np.sin(2 * np.pi * pitch * time + dice.uniform(0, 6.28))
        if blur > 0:
            ring = 0.6 * ring + 0.4 * np.sin(2 * np.pi * pitch * (1 + blur) * time + dice.uniform(0, 6.28))
        total += weight * ring * np.exp(-6.9 * time / decay)
    return total * np.minimum(1, time / 0.0015) * closing(time, length)


BELL = ((0.5, 1, 1.19, 1.5, 2, 2.51, 2.66, 3.01, 4.17, 5.43), (0.55, 0.9, 0.55, 0.35, 0.8, 0.25, 0.3, 0.2, 0.16, 0.10))


def bell(base, length, ring, seed=0, crack=0.0):
    """A bronze bell. ring = seconds of its hum."""
    decays = [ring * share for share in (1.0, 0.8, 0.55, 0.45, 0.5, 0.3, 0.28, 0.22, 0.15, 0.1)]
    tone = struck(base, BELL[0], BELL[1], decays, length, seed, 0.003)
    clapper = band(noise(length, seed + 1), 900, 5200) * fade(length, 0.001, 0.05) * 0.35
    if crack > 0:
        # A cracked bell buzzes while it is loud.
        tone = tone * (1 - crack) + crack * np.tanh(3 * tone) * (0.75 + 0.25 * np.sin(2 * np.pi * 47 * seconds(length)))
    return tone + clapper


def tin(base, length, seed, ring=0.12):
    """A tin can: short, hollow, a little noisy."""
    ratios = (1, 1.47, 2.09, 2.56, 3.39, 4.08, 5.2)
    return struck(base, ratios, (1, 0.7, 0.55, 0.4, 0.3, 0.2, 0.12), [ring * share for share in (1, 0.9, 0.7, 0.6, 0.5, 0.4, 0.3)], length, seed) \
        + band(noise(length, seed + 9), base * 1.5, 7000) * fade(length, 0.0008, 0.03) * 0.5


def thump(start, end, length, decay):
    """The body of a blow. Overtones keep it audible on small speakers."""
    tone = glide(start, end, length, 0.45) * fade(length, 0.002, decay)
    return tone + 0.35 * np.tanh(2.5 * tone) * fade(length, 0.002, decay * 0.6)


def room(sound, size, wet, seed=5, tail=None):
    """A little space behind a sound."""
    length = tail or size
    echo = band(noise(length, seed), 250, 5200) * np.exp(-6.9 * seconds(length) / size)
    echo /= np.sqrt(np.sum(echo ** 2))
    total = len(sound) + len(echo)
    behind = np.fft.irfft(np.fft.rfft(sound, 2 * total) * np.fft.rfft(echo, 2 * total))[:total]
    return np.concatenate([sound, np.zeros(len(echo))]) + wet * behind


def mix(length, *parts):
    """Parts are (start in seconds, loudness, sound)."""
    total = np.zeros(int(length * RATE))
    for start, gain, sound in parts:
        first = int(start * RATE)
        sound = sound[:max(0, len(total) - first)]
        total[first:first + len(sound)] += gain * sound
    return total


def ends(sound, fade_in=0.0005, fade_out=0.02):
    """No click at either end."""
    sound = sound.copy()
    first, last = max(1, int(fade_in * RATE)), max(1, int(fade_out * RATE))
    sound[:first] *= np.linspace(0, 1, first)
    sound[-last:] *= np.linspace(1, 0, last)
    return sound


def weighted(sound):
    """How the ear weighs pitches, close to the K curve of ITU-R BS.1770."""
    size = 2 * len(sound)
    pitch = np.maximum(np.fft.rfftfreq(size, 1 / RATE), 1e-3)
    curve = 1 / (1 + (38 / pitch) ** 4) ** 0.5 * (1 + 0.585 / (1 + (1500 / pitch) ** 4))
    return np.fft.irfft(np.fft.rfft(sound, size) * curve, size)[:len(sound)]


def loudness(sound, window=0.2):
    """Of the loudest window, in LUFS."""
    channels = [sound] if sound.ndim == 1 else list(sound.T)
    power = sum(weighted(channel) ** 2 for channel in channels)
    width = min(len(power), int(window * RATE))
    steps = np.concatenate([[0], np.cumsum(power)])
    # Short sounds count over the whole window: the ear does the same.
    best = np.max(steps[width:] - steps[:-width]) / int(window * RATE)
    return -0.691 + 10 * np.log10(max(best, 1e-12))


def level(sound, target, window=0.2):
    """Brings a sound to a loudness, and its peaks softly under the ceiling."""
    sound = sound * 10 ** ((target - loudness(sound, window)) / 20)
    peak = np.max(np.abs(sound))
    if peak > CEILING:
        knee = CEILING * 0.7
        over = np.abs(sound) > knee
        sound = np.where(over, np.sign(sound) * (knee + (CEILING - knee) * np.tanh((np.abs(sound) - knee) / (CEILING - knee))), sound)
    return sound


def save(name, sound):
    """16 bit, mono or stereo."""
    path = os.path.join(ROOT, name + ".wav")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    if np.max(np.abs(sound)) > CEILING + 1e-6:
        raise ValueError(f"{name} is too loud")
    dither = np.random.default_rng(1).uniform(-0.5, 0.5, sound.shape)
    data = np.round(sound * 32767 + dither).astype("<i2")
    with wave.open(path, "wb") as file:
        file.setnchannels(1 if sound.ndim == 1 else sound.shape[1])
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes(data.tobytes())
