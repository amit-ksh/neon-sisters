"""The four music loops of docs/AUDIO.md section 2, played by small synthetic instruments. What still rings at the end
of a loop is laid over its beginning, so the loops close without a jump."""
import numpy as np

import kit
from kit import RATE, band, bell, fade, noise, seconds, struck, thump, tin

NAMES = {"C": 0, "C#": 1, "D": 2, "Eb": 3, "E": 4, "F": 5, "F#": 6, "G": 7, "G#": 8, "A": 9, "Bb": 10, "B": 11}


def pitch(note):
    """"D4" -> 293.66"""
    return 440 * 2 ** ((NAMES[note[:-1]] + 12 * (int(note[-1]) + 1) - 69) / 12)


class Tape:
    """A stereo loop."""

    def __init__(self, length):
        self.size = int(length * RATE)
        self.sound = np.zeros((self.size, 2))
        self.behind = np.zeros((self.size, 2))

    def put(self, start, sound, gain=1.0, side=0.0, echo=0.0):
        """side: -1 left, 1 right. echo: how much goes into the room."""
        first = int(round(start * RATE)) % self.size
        place = (first + np.arange(len(sound))) % self.size
        for channel, share in ((0, np.cos((side + 1) * np.pi / 4)), (1, np.sin((side + 1) * np.pi / 4))):
            np.add.at(self.sound[:, channel], place, sound * gain * share)
            if echo > 0:
                np.add.at(self.behind[:, channel], place, sound * gain * share * echo)

    def finish(self, room_size, seed=3):
        """The room goes round the loop as well: a circular convolution."""
        for channel in (0, 1):
            echo = np.zeros(self.size)
            tail = band(noise(room_size, seed + channel), 200, 4200) * np.exp(-6.9 * seconds(room_size) / room_size)
            echo[:len(tail)] = tail / np.sqrt(np.sum(tail ** 2))
            self.sound[:, channel] += np.fft.irfft(np.fft.rfft(self.behind[:, channel]) * np.fft.rfft(echo), self.size)
            # Brighter, for the small speakers of a booth. Twice round, so that the filter does not see the ends.
            self.sound[:, channel] = kit.tilt(np.tile(self.sound[:, channel], 3), 900, 7)[self.size:2 * self.size]
        return self.sound


_cache = {}


def cached(make):
    def get(*key):
        if (make.__name__, key) not in _cache:
            _cache[make.__name__, key] = make(*key)
        return _cache[make.__name__, key]
    return get


@cached
def musicbox(note, length=1.8):
    base = pitch(note)
    return struck(base, (1, 2.0, 3.01, 5.42, 8.2), (1, 0.32, 0.16, 0.10, 0.04), (length, length * 0.6, length * 0.4, 0.2, 0.08), length, int(base), 0.004)


@cached
def bass(note, length=0.42):
    """A plucked upright bass: bright for a moment, then round."""
    base = pitch(note)
    time = seconds(length)
    tone = sum(np.sin(2 * np.pi * base * number * time) / number ** 1.1 * np.exp(-time * (3.5 + 3.2 * number)) for number in range(1, 9))
    knock = band(noise(length, int(base)), 300, 1500) * fade(length, 0.001, 0.03) * 0.25
    return kit.ends(tone * np.minimum(1, time / 0.004) + knock, 0.0005, 0.05)


@cached
def brass(notes, length=0.3, bite=1.0):
    """Gritty horns: the overtones come later than the tone and leave earlier."""
    time = seconds(length + 0.12)
    held = np.minimum(1, time / 0.025) * np.where(time < length, 1, np.exp(-(time - length) * 40))
    total = np.zeros(len(time))
    for note in notes.split():
        for tune in (0.996, 1.0, 1.005):
            base = pitch(note) * tune
            phase = 2 * np.pi * base * time + 0.012 * base / 5 * np.sin(2 * np.pi * 5 * time) * np.minimum(1, time / 0.3)
            for number in range(1, int(min(16, 5200 / base)) + 1):
                open_ = np.exp(-number / (2.2 + 6.5 * bite * held * np.exp(-1.6 * time)))
                total += np.sin(number * phase + number) * open_
    return kit.ends(np.tanh(0.22 * total * held) * held, 0.002, 0.03)


@cached
def reeds(notes, length):
    """An accordion that breathes."""
    time = seconds(length + 0.4)
    held = np.minimum(1, time / 0.35) * np.where(time < length, 1, np.exp(-(time - length) * 9))
    total = np.zeros(len(time))
    for note in notes.split():
        for tune in (0.9965, 1.0035):
            base = pitch(note) * tune
            total += sum(np.sin(2 * np.pi * base * number * time + number * 0.7) / number ** 1.35 for number in range(1, int(min(12, 3000 / base)) + 1))
    return total * held * (0.88 + 0.12 * np.sin(2 * np.pi * 0.75 * time))


@cached
def can(number):
    return tin((740, 980, 1320, 560)[number], 0.22, 200 + number, 0.11)


@cached
def anvil(number):
    return struck((1180, 1420)[number], (1, 1.58, 2.24, 2.92, 4.1), (1, 0.7, 0.5, 0.3, 0.15), (0.5, 0.35, 0.25, 0.18, 0.1), 0.55, 210 + number, 0.002)


@cached
def stomp(depth):
    return thump(150 * depth, 44 * depth, 0.35, 0.2) + 0.25 * band(noise(0.35, 220), 100, 900) * fade(0.35, 0.001, 0.06)


@cached
def clap(seed):
    return band(noise(0.18, 230 + seed), 700, 3600) * fade(0.18, 0.001, 0.09)


@cached
def shaker(seed):
    return band(noise(0.07, 240 + seed), 3500, 9000) * fade(0.07, 0.008, 0.05)


@cached
def hiss(length):
    time = seconds(length)
    return band(noise(length, 250), 1500, 7000) * np.sin(np.pi * np.minimum(1, time / length) ** 0.4) ** 2


@cached
def big_bell(note, length=5.0):
    return bell(pitch(note), length, length * 0.9, 260, 0.05)


def waltz(tape, bars, beat, chords, melody, gains):
    """Bass on one, reeds held, box on top."""
    for bar in range(bars):
        root, upper, held = chords[bar % len(chords)]
        start = bar * 3 * beat
        tape.put(start, bass(root, 0.7), gains[0], -0.1, 0.15)
        for off in (1, 2):
            for number, note in enumerate(upper.split()):
                tape.put(start + off * beat + 0.012 * number, musicbox(note, 0.5), gains[1], 0.35, 0.3)
        tape.put(start, reeds(held, 3 * beat), gains[2], -0.35, 0.4)
    for start, note, gain in melody:
        tape.put(start * beat, musicbox(note), gains[3] * gain, 0.1, 0.5)


def attract():
    """A sleepy waltz, 90 bpm, 16 bars."""
    beat = 60 / 90
    tape = Tape(16 * 3 * beat)
    chords = [("D2", "A3 D4 F4", "D3 A3"), ("D2", "A3 D4 F4", "D3 A3"), ("G2", "Bb3 D4 G4", "D3 G3"), ("G2", "Bb3 D4 G4", "D3 Bb3"),
              ("A2", "C#4 E4 G4", "E3 A3"), ("A2", "C#4 E4 G4", "C#3 A3"), ("D2", "A3 D4 F4", "D3 F3"), ("A2", "C#4 E4 G4", "E3 A3"),
              ("Bb2", "Bb3 D4 F4", "D3 Bb3"), ("F2", "A3 C4 F4", "C3 A3"), ("C3", "G3 C4 E4", "E3 G3"), ("D2", "A3 D4 F4", "D3 A3"),
              ("G2", "Bb3 D4 G4", "D3 G3"), ("D2", "A3 D4 F4", "D3 F3"), ("A2", "C#4 E4 G4", "C#3 G3"), ("D2", "A3 D4 F4", "D3 A3")]
    tune = "A5:2 D6:1 F6:2 E6:1 D6:1.5 Bb5:.5 G5:1 D6:3 C#6:2 E6:1 G6:1 F6:1 E6:1 F6:1.5 E6:.5 D6:1 A5:3 " \
           "Bb5:2 D6:1 C6:2 A5:1 G5:1.5 A5:.5 C6:1 D6:3 Bb5:1 A5:1 G5:1 A5:2 F5:1 E5:1.5 F5:.5 G5:1 D5:3"
    waltz(tape, 16, beat, chords, list(line(tune)), (0.34, 0.13, 0.035, 0.34))
    for bar, note in ((0, "D3"), (6, "A3"), (8, "Bb3"), (14, "A3")):
        tape.put(bar * 3 * beat, band(big_bell(note, 4.5), 60, 1500), 0.10, -0.7, 1.2)
    return tape.finish(1.6)


def line(text, start=0.0):
    """"D5:1.5 -:1" -> (start in beats, note, loudness)"""
    for word in text.split():
        note, length = word.split(":")
        if note != "-":
            yield start, note, 1.0 if start % 1 == 0 else 0.8
        start += float(length)


def drums(tape, beat, bar, pattern, gain):
    """One bar of sixteen steps: S stomp, k can, K other can, a anvil, c clap, s shaker, h hiss."""
    players = {"S": (lambda step: stomp(1.0), 0.60, 0.0), "k": (lambda step: can(step % 2), 0.42, -0.45), "K": (lambda step: can(2 + step % 2), 0.36, 0.5),
               "a": (lambda step: anvil(step // 4 % 2), 0.22, 0.6), "c": (lambda step: clap(step % 3), 0.55, 0.1), "s": (lambda step: shaker(step % 4), 0.34, 0.3)}
    for track in pattern:
        for step, letter in enumerate(track):
            if letter != ".":
                make, loud, side = players[letter]
                swing = 0.018 if step % 2 else 0
                tape.put((bar * 4 + step / 4) * beat + swing, make(step), gain * loud * (1 if step % 4 == 0 else 0.8), side, 0.12)


def play():
    """The junkyard drives on: 120 bpm, 32 bars."""
    beat = 0.5
    tape = Tape(32 * 4 * beat)
    riffs = {"Dm": "D2:.75 D2:.25 -:.5 F2:.5 D2:.5 A2:.5 G2:.5 F2:.5", "Bb": "Bb1:.75 Bb1:.25 -:.5 D2:.5 Bb1:.5 F2:.5 D2:.5 C2:.5",
             "F": "F2:.75 F2:.25 -:.5 A2:.5 F2:.5 C2:.5 F2:.5 E2:.5", "Gm": "G2:.75 G2:.25 -:.5 Bb2:.5 G2:.5 D2:.5 G2:.5 A2:.5", "A": "A2:.75 A2:.25 -:.5 C#3:.5 A2:.5 E2:.5 G2:.5 C#2:.5"}
    stabs = {"Dm": "D4 F4 A4", "Bb": "D4 F4 Bb4", "F": "C4 F4 A4", "Gm": "D4 G4 Bb4", "A": "C#4 E4 A4"}
    song = ["Dm", "Dm", "Bb", "A"] * 2 + ["Dm", "F", "Gm", "A"] * 2 + ["Bb", "F", "Gm", "Dm", "Bb", "F", "Gm", "A"] + ["Dm", "Dm", "Bb", "A", "Dm", "F", "Gm", "A"]
    for bar, chord in enumerate(song):
        part, fill = bar // 8, bar % 8 == 7
        beats = ["S.....S.S.......", "....c.......c..."]
        beats.append("k..k..k...k.k.k." if not fill else "k.kkk.kkK.KKkKkK")
        if part in (1, 3):
            beats += ["s.s.s.s.s.s.s.s.", "..K...K...K..KK."]
        if part != 2:
            beats.append("a.......a......." if bar % 2 else "a...............")
        drums(tape, beat, bar, beats, 0.62)
        for start, note, loud in line(riffs[chord], bar * 4):
            tape.put(start * beat, bass(note), 0.44 * loud, -0.05, 0.05)
        if part == 1:
            for step in (1.5, 3.0) if bar % 2 == 0 else (0.0, 1.5, 2.5):
                tape.put((bar * 4 + step) * beat, brass(stabs[chord], 0.16), 0.17, 0.3, 0.2)
        if part == 3:
            for step in (0.0, 1.5, 3.0):
                tape.put((bar * 4 + step) * beat, brass(stabs[chord], 0.2), 0.15, 0.3, 0.2)
        if part == 2:
            tape.put(bar * 4 * beat, reeds(stabs[chord], 4 * beat), 0.03, -0.4, 0.3)
    tune = "D5:.5 F5:.5 A5:1 G5:.5 F5:.5 E5:1 D5:.5 F5:.5 A5:.5 C6:.5 A5:2 Bb5:.5 A5:.5 G5:.5 F5:.5 D5:1 F5:1 E5:.75 F5:.25 E5:.5 C#5:.5 A4:2 "
    for start, note, loud in list(line(tune, 0)) + list(line(tune, 16)):
        tape.put(start * beat, musicbox(note, 0.9), 0.20 * loud, 0.35, 0.35)
    horns = "D4:1.5 D4:.5 F4:1 D4:1 C4:1.5 A3:.5 C4:2 Bb3:1.5 D4:.5 G4:1 F4:1 D4:3 -:1 D4:1.5 D4:.5 F4:1 A4:1 C5:1.5 A4:.5 F4:2 G4:1 F4:1 E4:1 D4:1 E4:2 C#4:2"
    for start, note, loud in line(horns, 64):
        tape.put(start * beat, brass(note, 0.42, 0.7), 0.30 * loud, 0.0, 0.35)
    for start, note, loud in line(tune, 96):
        tape.put(start * beat, musicbox(note, 0.9), 0.20 * loud, 0.35, 0.35)
        tape.put(start * beat, brass(note[:-1] + "4", 0.2, 0.6), 0.16 * loud, -0.2, 0.25)
    return tape.finish(0.9)


def boss():
    """The Foreman's shift: 120 bpm, 24 bars, a great bell on every fourth."""
    beat = 0.5
    tape = Tape(24 * 4 * beat)
    song = ["Dm", "Dm", "Eb", "Dm"] * 2 + ["Dm", "Bb", "Eb", "A"] * 2 + ["Gm", "Gm", "Dm", "Dm", "Eb", "Eb", "A", "A"]
    low = {"Dm": "D2", "Eb": "Eb2", "Bb": "Bb1", "A": "A1", "Gm": "G1"}
    high = {"Dm": "D3 A3 D4", "Eb": "Eb3 Bb3 Eb4", "Bb": "Bb2 F3 D4", "A": "A2 E3 C#4", "Gm": "G2 D3 Bb3"}
    top = {"Dm": "A4 F4", "Eb": "Bb4 G4", "Bb": "Bb4 F4", "A": "A4 E4", "Gm": "Bb4 G4"}
    for bar, chord in enumerate(song):
        start = bar * 4
        for step in (0, 1, 2, 3):
            tape.put((start + step) * beat, stomp(0.8), 0.50 if step % 2 == 0 else 0.32, 0, 0.12)
        drums(tape, beat, bar, ["....c.......c...", "a.....a...a.....", "..k...k...k.k.kk" if bar % 4 == 3 else "..k...k...k...k."], 0.6)
        tape.put((start + 2.5) * beat, hiss(0.7), 0.10, 0.5 if bar % 2 else -0.5, 0.2)
        for step in range(8):
            note = low[chord] if step not in (3, 6) else low[chord][:-1] + str(int(low[chord][-1]) + 1)
            tape.put((start + step / 2) * beat, brass(note, 0.17, 0.55), 0.30 if step % 2 == 0 else 0.23, -0.1, 0.1)
        if bar % 4 == 0:
            tape.put(start * beat, big_bell("D3", 6.5), 0.50, 0.0, 0.6)
        if bar >= 8:
            tape.put(start * beat, brass(high[chord], 1.5, 0.6), 0.15, 0.25, 0.3)
        if 8 <= bar < 16 or bar >= 20:
            tape.put((start + 3) * beat, brass(top[chord], 0.35, 0.8), 0.16, -0.3, 0.3)
    return tape.finish(1.2)


def results():
    """The shift is over: 90 bpm, 8 bars of three."""
    beat = 60 / 90
    tape = Tape(8 * 3 * beat)
    chords = [("F2", "A3 C4 F4", "F3 A3"), ("Bb2", "Bb3 D4 F4", "F3 Bb3"), ("F2", "A3 C4 F4", "F3 C4"), ("C3", "G3 C4 E4", "E3 G3"),
              ("D2", "A3 D4 F4", "D3 A3"), ("Bb2", "Bb3 D4 F4", "D3 Bb3"), ("C3", "G3 C4 E4", "E3 C4"), ("F2", "A3 C4 F4", "F3 A3")]
    tune = "C5:1 F5:1 A5:1 Bb5:2 A5:1 G5:1 A5:1 F5:1 E5:3 D5:1 F5:1 A5:1 D6:2 C6:1 Bb5:1 G5:1 E5:1 F5:3"
    waltz(tape, 8, beat, chords, list(line(tune)), (0.36, 0.13, 0.03, 0.32))
    for bar, notes in ((0, "F3 A3"), (2, "F3 C4"), (4, "D3 A3"), (6, "E3 C4")):
        tape.put(bar * 3 * beat, brass(notes, 3.2, 0.25), 0.16, -0.25, 0.5)
    for bar, note in ((0, "F3"), (4, "D3")):
        tape.put(bar * 3 * beat, big_bell(note, 4.5), 0.14, 0.4, 0.9)
    return tape.finish(1.4)


# LUFS of the loudest three seconds. Music lies under everything the player does.
LEVELS = {"attract": -24, "play": -22, "boss": -21, "results": -23}


def make():
    for name, song in (("attract", attract), ("play", play), ("boss", boss), ("results", results)):
        sound = song()
        kit.save("music/" + name, kit.level(sound - np.mean(sound, axis=0), LEVELS[name], 3.0))
    return len(LEVELS)
