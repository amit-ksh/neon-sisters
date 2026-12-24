"""Stand-ins for the voices: wordless babble that follows the syllables and the mood of each line. The lines come from
docs/AUDIO.md. Tansy is quick, high and bouncing, Oda slow, low and exact. Nobody's voice was copied: these are vowels
made of sine waves."""
import os
import re

import numpy as np

import kit
from kit import RATE, band, fade, noise

DOC = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "docs", "AUDIO.md")
VOWELS = {"a": (760, 1350, 2600), "e": (530, 1850, 2600), "i": (330, 2250, 3000), "o": (480, 880, 2500), "u": (350, 950, 2400)}
TANSY = {"pitch": 290, "span": 0.34, "syllable": 0.125, "gap": 0.17, "size": 1.12, "rasp": 0.10, "lift": 1.25, "level": -17}
ODA = {"pitch": 165, "span": 0.13, "syllable": 0.205, "gap": 0.36, "size": 0.97, "rasp": 0.03, "lift": 1.08, "level": -17}


def lines():
    """(name, Tansy's words, Oda's words) of every row in the table."""
    with open(DOC, encoding="utf8") as file:
        for row in re.findall(r"^\| ([a-z]+_\d\d) \| (.+?) \| (.+?) \|$", file.read(), re.M):
            yield row


def syllables(word):
    """The vowels of a word, one for each syllable."""
    groups = re.findall(r"[aeiouy]+", re.sub(r"e$", "", word.lower()) or word.lower()) or ["e"]
    return ["i" if group[0] == "y" else group[0] for group in groups]


def sing(vowel, start, end, length, voice, seed):
    """One syllable: overtones of a gliding tone, shaped by the mouth."""
    time = kit.seconds(length)
    way = time / length
    tone = start + (end - start) * way
    phase = 2 * np.pi * np.cumsum(tone * (1 + 0.006 * np.sin(2 * np.pi * 5.5 * time + seed))) / RATE
    total = np.zeros(len(time))
    for number in range(1, int(4600 / max(start, end)) + 1):
        height = number * tone
        mouth = sum(weight / (1 + ((height - peak * voice["size"]) / width) ** 2) for peak, width, weight in zip(VOWELS[vowel], (95, 130, 210), (1.0, 0.55, 0.22)))
        total += np.sin(number * phase) * mouth / number ** 0.35
    breath = band(noise(length, seed), 900, 3600) * voice["rasp"]
    return (total + breath * np.max(np.abs(total))) * np.sin(np.pi * np.clip(way, 0, 1) ** 0.75) ** 0.7


def speak(text, voice, seed):
    dice = np.random.default_rng(seed)
    parts, at, last = [], 0.03, None
    for sentence in re.findall(r"[^.!?,]+[.!?,]?", text):
        words = re.findall(r"[A-Za-z']+", sentence)
        sounds = [(vowel, number == 0) for word in words for number, vowel in enumerate(syllables(word))]
        mood = sentence.strip()[-1] if sentence.strip() else "."
        height = voice["pitch"] * (voice["lift"] if mood == "!" else 1)
        for number, (vowel, begins) in enumerate(sounds):
            way = number / max(1, len(sounds) - 1)
            bend = {"?": 0.25 * way ** 3, "!": 0.10 - 0.22 * way, ",": 0.05 * way}.get(mood, 0.04 - 0.24 * way)
            pitch = height * (1 + bend + voice["span"] * dice.uniform(-0.5, 0.5))
            is_last = number == len(sounds) - 1
            length = voice["syllable"] * dice.uniform(0.85, 1.2) * (1.6 if is_last else 1)
            fall = 1.06 if mood == "?" and is_last else 0.90 if is_last else dice.uniform(0.95, 1.05)
            if begins:
                parts.append((at - 0.012, 0.20, band(noise(0.03, seed + number), 1400, 5200) * fade(0.03, 0.003, 0.03)))
            parts.append((at, 1.0 if begins else 0.8, sing(vowel, (last or pitch) * 0.35 + pitch * 0.65, pitch * fall, length, voice, seed + number)))
            last = pitch * fall
            at += length * (0.92 if begins else 0.86)
        at += voice["gap"] * (0.5 if mood == "," else 1)
        last = None
    return kit.mix(at + 0.05, *parts)


def make():
    count = 0
    for name, *words in lines():
        for sister, voice, text in (("tansy", TANSY, words[0]), ("oda", ODA, words[1])):
            sound = speak(text, voice, 1000 + 7 * count)
            kit.save(f"voice/{sister}/{sister}_{name}", kit.ends(kit.level(sound - np.mean(sound), voice["level"]), 0.002, 0.03))
            count += 1
    if count != 60:
        raise ValueError(f"{count} lines instead of 60")
    return count
