"""The sound effects of docs/AUDIO.md section 3. Every sound has a loudness of its own: see LEVELS."""
import numpy as np

import kit
from kit import band, bell, fade, glide, mix, noise, room, seconds, struck, thump, tin

# LUFS of the loudest 0.2 s. What the player does leads, what repeats fastest is soft, menus are quiet.
LEVELS = {
    "kettle_shot": -24, "jar_throw": -24, "jar_burst": -17, "bell_swing": -23, "bell_toll": -17, "bell_great": -15,
    "hit_tin": -26, "hit_armour": -25, "armour_break": -17, "kill_small": -19, "kill_big": -15, "carboy_burst": -16,
    "telegraph": -20, "enemy_throw": -22, "player_hurt": -15, "guard_up": -26, "guard_block": -16, "guard_perfect": -16,
    "guard_break": -17, "clapper_half": -20, "clapper_full": -18, "special_tansy": -15, "special_oda": -14,
    "ult_tansy": -14, "ult_oda": -14, "boss_slam": -13, "boss_stun": -17, "boss_door": -15, "boss_death": -13,
    "rail_move": -23, "ui_hover": -30, "ui_hold": -30, "ui_confirm": -23, "ui_letter": -25, "tick": -26, "ding": -22,
}


def kettle_shot(number):
    """Pressure lets go: a soft pop with a kettle's ring behind it."""
    pitch = (410, 445, 385)[number - 1]
    pop = thump(pitch, 130, 0.2, 0.09)
    air = band(noise(0.2, number), 700, 3800) * fade(0.2, 0.001, 0.06)
    return mix(0.2, (0, 1.0, pop), (0, 0.35, air), (0.002, 0.16, tin(1150 + 60 * number, 0.18, number, 0.09)))


def whoosh(length, low, high, seed, peak=0.5):
    """Air round something that is swung: the pitch of the noise rises and falls."""
    time = seconds(length)
    way = np.sin(np.pi * np.minimum(1, time / length) ** (np.log(0.5) / np.log(peak)))
    steps = 12
    total = np.zeros(len(time))
    raw = noise(length, seed)
    for step in range(steps):
        centre = low * (high / low) ** (step / (steps - 1))
        near = np.exp(-((way * (steps - 1) - step) / 1.6) ** 2)
        total += band(raw, centre * 0.75, centre * 1.35) * near
    return total * way ** 1.5


def glass(seed, length=0.5, pieces=9):
    """Shards: small high bells one after another."""
    dice = np.random.default_rng(seed)
    parts = []
    for piece in range(pieces):
        start = dice.uniform(0, length * 0.55) ** 1.3
        parts.append((start, dice.uniform(0.3, 1) * (1 - start / length), struck(dice.uniform(1700, 4200), (1, 1.6, 2.3), (1, 0.4, 0.2), (0.14, 0.09, 0.05), 0.2, seed + piece)))
    return mix(length, *parts)


def burst(length, start, end, decay, seed, bright=2600):
    """Something goes up: a thump and a cloud of noise that gets darker."""
    raw = noise(length, seed)
    cloud = band(raw, 90, bright) * fade(length, 0.002, decay) + 0.8 * band(raw, 60, bright / 4) * fade(length, 0.004, decay * 1.9)
    return mix(length, (0, 1.0, thump(start, end, length, decay)), (0, 0.5, cloud))


def kill_small(number):
    pieces = [(0.02 + 0.055 * step + 0.02 * number, 0.55 - 0.08 * step, tin((760, 980, 620, 1240, 870)[(step + number) % 5], 0.25, 40 + step + 10 * number, 0.16)) for step in range(5)]
    return mix(0.55, (0, 0.9, burst(0.5, 260, 70, 0.22, 30 + number)), *pieces)


def rising_bells(pitches, step, length):
    return mix(length, *[(step * number, 0.8 + 0.1 * number, bell(pitch, length - step * number, 0.7, 60 + number)) for number, pitch in enumerate(pitches)])


def make_all():
    """Every file name with its sound."""
    sounds = {}
    for number in (1, 2, 3):
        sounds[f"kettle_shot_{number}"] = kettle_shot(number)
        sounds[f"bell_toll_{number}"] = room(mix(0.75, (0, 1, bell((196, 208, 185)[number - 1], 0.75, 0.95, number, 0.18)), (0, 0.8, thump(150, 62, 0.3, 0.2))), 0.2, 0.25)
        sounds[f"hit_tin_{number}"] = tin((930, 1060, 820)[number - 1], 0.15, 20 + number, 0.08)
    sounds["jar_throw"] = mix(0.3, (0, 1, whoosh(0.28, 500, 2200, 3)), (0.05, 0.25, glass(4, 0.2, 2)))
    sounds["jar_burst"] = mix(0.7, (0, 1, burst(0.7, 210, 55, 0.35, 5)), (0.01, 0.30, glass(6, 0.5)))
    sounds["bell_swing"] = whoosh(0.36, 220, 900, 7, 0.6)
    sounds["bell_great"] = room(mix(1.5, (0, 1, bell(98, 1.5, 2.3, 8, 0.15)), (0, 0.5, bell(196, 1.5, 1.2, 9)), (0, 0.9, thump(130, 45, 0.5, 0.35))), 0.35, 0.3)
    sounds["hit_armour"] = mix(0.2, (0, 1, struck(520, (1, 1.8, 2.7, 3.9), (1, 0.6, 0.3, 0.15), (0.12, 0.09, 0.06, 0.04), 0.2, 11)), (0, 0.6, thump(220, 120, 0.1, 0.06)))
    sounds["armour_break"] = mix(0.7, (0, 1, burst(0.5, 200, 60, 0.18, 12, 3000)), (0.0, 0.7, struck(340, (1, 1.51, 2.3, 3.1, 4.4), (1, 0.8, 0.5, 0.3, 0.2), (0.3, 0.25, 0.2, 0.12, 0.08), 0.6, 13)),
                                (0.24, 0.45, tin(420, 0.4, 14, 0.22)), (0.38, 0.3, tin(500, 0.3, 15, 0.18)))
    sounds["kill_small_1"], sounds["kill_small_2"] = kill_small(1), kill_small(2)
    steam = band(noise(1.2, 16), 1100, 5200) * fade(1.2, 0.12, 0.9)
    sounds["kill_big"] = mix(1.3, (0, 1, burst(1.1, 170, 38, 0.6, 17, 2000)), (0.05, 0.22, steam), (0.10, 0.5, struck(150, (1, 1.7, 2.4, 3.3), (1, 0.7, 0.5, 0.3), (0.7, 0.5, 0.4, 0.25), 1.0, 18)),
                             (0.32, 0.35, tin(300, 0.5, 19, 0.3)), (0.5, 0.28, tin(380, 0.5, 20, 0.25)))
    time = seconds(0.5)
    bubbles = sum(np.sin(2 * np.pi * np.cumsum(pitch * (1 + 1.4 * np.clip(time - start, 0, 0.09) / 0.09)) / kit.RATE) * (time > start) * np.exp(-55 * np.maximum(0, time - start)) for pitch, start in ((330, 0.10), (420, 0.17), (290, 0.23), (510, 0.29), (380, 0.36)))
    sounds["carboy_burst"] = mix(0.95, (0, 1, burst(0.9, 240, 48, 0.5, 21, 2400)), (0.01, 0.35, glass(22, 0.6, 14)), (0.12, 0.35, bubbles))
    time = seconds(0.8)
    squeak = np.sin(2 * np.pi * np.cumsum(560 + 620 * (time / 0.8) ** 1.6 + 26 * np.sin(2 * np.pi * 17 * time)) / kit.RATE)
    sounds["telegraph"] = (squeak + 0.3 * np.tanh(2 * squeak)) * np.minimum(1, time / 0.05) * (0.35 + 0.65 * time / 0.8) + 0.18 * band(noise(0.8, 23), 1200, 4200) * (time / 0.8)
    sounds["enemy_throw"] = mix(0.45, (0, 1, whoosh(0.3, 300, 1200, 24, 0.35)), (0.08, 0.35, band(noise(0.36, 25), 2200, 6000) * fade(0.36, 0.02, 0.3)))
    sounds["player_hurt"] = mix(0.45, (0, 1, thump(190, 52, 0.4, 0.22)), (0, 0.45, band(noise(0.3, 26), 180, 1500) * fade(0.3, 0.001, 0.09)), (0.01, 0.25, tin(360, 0.3, 27, 0.16)))
    time = seconds(0.25)
    sounds["guard_up"] = band(noise(0.25, 28), 900, 3200) * np.sin(np.pi * time / 0.25) ** 2 * 0.6 + glide(300, 450, 0.25) * np.sin(np.pi * time / 0.25) * 0.5
    sounds["guard_block"] = mix(0.5, (0, 1, thump(230, 90, 0.3, 0.16)), (0, 0.6, struck(330, (1, 1.5, 2.2, 3.1), (1, 0.6, 0.35, 0.2), (0.3, 0.22, 0.15, 0.1), 0.5, 29)))
    sparkle = mix(0.6, *[(0.035 * step, 0.5 - 0.05 * step, struck(pitch, (1, 2.0, 3.0), (1, 0.3, 0.1), (0.35, 0.2, 0.1), 0.35, 30 + step)) for step, pitch in enumerate((1175, 1480, 1760, 2349, 2960))])
    sounds["guard_perfect"] = mix(0.8, (0, 0.9, bell(587, 0.8, 0.8, 31)), (0.03, 0.5, sparkle), (0, 0.5, thump(260, 110, 0.2, 0.1)))
    sounds["guard_break"] = mix(0.65, (0, 1, burst(0.4, 300, 90, 0.14, 32, 3400)), (0.01, 0.5, struck(760, (1, 1.33, 1.92, 2.7), (1, 0.8, 0.6, 0.3), (0.12, 0.1, 0.08, 0.06), 0.3, 33)), (0.06, 0.4, glass(34, 0.5, 8)))
    sounds["clapper_half"] = rising_bells((440, 587), 0.13, 0.9)
    sounds["clapper_full"] = rising_bells((440, 587, 880), 0.12, 1.1)
    jars = [(0.10 + 0.19 * step + 0.03 * (step % 2), 0.75, sounds["jar_burst"]) for step in range(6)]
    sounds["special_tansy"] = mix(1.9, (0, 0.6, whoosh(0.45, 400, 2200, 35)), *jars)
    sounds["special_oda"] = room(mix(1.7, (0, 1, bell(110, 1.7, 2.4, 36, 0.12)), (0, 1.0, thump(120, 36, 0.9, 0.6)), (0.03, 0.35, whoosh(0.9, 180, 900, 37, 0.25))), 0.5, 0.35)
    rockets = []
    for step in range(7):
        start = 0.05 + 0.27 * step
        time = seconds(0.32)
        whistle = np.sin(2 * np.pi * np.cumsum(700 + (900 + 90 * step) * (time / 0.32)) / kit.RATE) * np.sin(np.pi * time / 0.32) * 0.4
        rockets += [(start, 0.45, whistle), (start + 0.3, 0.85, burst(0.7, 260 - 12 * step, 60, 0.3, 70 + step, 3200)), (start + 0.36, 0.25, glass(80 + step, 0.4, 8))]
    sounds["ult_tansy"] = mix(2.9, *rockets)
    clock = [(0.0, 0.5, tin(1500, 0.1, 38, 0.05)), (0.30, 0.55, tin(1300, 0.1, 39, 0.05)), (0.68, 0.6, tin(1120, 0.1, 40, 0.06)), (1.14, 0.65, tin(950, 0.12, 41, 0.07))]
    sounds["ult_oda"] = room(mix(2.7, *clock, (1.55, 1.2, bell(82, 1.15, 3.0, 42, 0.12)), (1.55, 0.9, thump(110, 34, 0.8, 0.6))), 0.5, 0.35)
    sounds["boss_slam"] = mix(1.0, (0, 1, thump(130, 30, 0.9, 0.55)), (0, 0.55, burst(0.8, 150, 40, 0.4, 43, 1500)), (0.02, 0.4, struck(120, (1, 1.6, 2.7, 3.8), (1, 0.7, 0.5, 0.3), (0.6, 0.5, 0.3, 0.2), 0.9, 44)))
    gears = [(0.07 * step + 0.012 * step * step, 0.8 - 0.06 * step, struck(270 + 23 * (step % 3), (1, 1.9, 2.8, 4.3), (1, 0.7, 0.4, 0.2), (0.08, 0.06, 0.05, 0.04), 0.15, 45 + step)) for step in range(8)]
    sounds["boss_stun"] = mix(1.5, *gears, (0.02, 0.4, bell(311, 0.9, 0.8, 53, 0.35)))
    time = seconds(1.6)
    roar = band(noise(1.6, 54), 70, 900) * np.minimum(1, time / 0.35) * np.exp(-2.2 * np.maximum(0, time - 0.6)) * (1 + 0.3 * np.sin(2 * np.pi * 13 * time))
    creak = np.sin(2 * np.pi * np.cumsum(150 + 70 * np.sin(2 * np.pi * 2.1 * time[:int(0.6 * kit.RATE)]) + 40 * time[:int(0.6 * kit.RATE)]) / kit.RATE)
    sounds["boss_door"] = mix(1.7, (0, 0.35, np.tanh(3 * creak) * np.sin(np.pi * seconds(0.6) / 0.6)), (0.35, 1.0, roar), (0.5, 0.7, struck(140, (1, 1.7, 2.5), (1, 0.6, 0.3), (0.6, 0.4, 0.3), 1.0, 55)))
    falls = [(0.26 * step + 0.05 * (step % 3), 0.75 - 0.05 * step, burst(0.8, 170 - 9 * step, 38, 0.42, 90 + step, 1800)) for step in range(7)]
    scraps = [(0.3 + 0.21 * step, 0.3, tin(280 + 67 * (step * 5 % 7), 0.4, 100 + step, 0.25)) for step in range(8)]
    sounds["boss_death"] = room(mix(3.0, *falls, *scraps, (2.0, 0.9, bell(98, 1.0, 3.0, 56, 0.1))), 0.6, 0.35)
    wheels = np.zeros(int(2.5 * kit.RATE))
    dice = np.random.default_rng(57)
    start = 0.0
    while start < 2.3:
        speed = np.sin(np.pi * start / 2.5)
        wheels += mix(2.5, (start, 0.35 + 0.65 * speed, mix(0.15, (0, 1, thump(150 + 40 * dice.random(), 70, 0.12, 0.06)), (0, 0.2, tin(500 + 200 * dice.random(), 0.1, int(dice.integers(999)), 0.04)))))
        start += 0.16 - 0.09 * speed + 0.02 * dice.random()
    sounds["rail_move"] = wheels
    sounds["ui_hover"] = mix(0.12, (0, 1, band(noise(0.12, 58), 900, 3600) * fade(0.12, 0.012, 0.09)), (0, 0.4, glide(620, 700, 0.1) * fade(0.1, 0.01, 0.08)))
    time = seconds(0.5)
    sounds["ui_hold"] = band(noise(0.5, 59), 700, 2600) * (0.4 + 0.6 * time / 0.5) * np.minimum(1, time / 0.05) + 0.5 * glide(330, 660, 0.5) * (time / 0.5)
    sounds["ui_confirm"] = mix(0.5, (0, 1, thump(200, 85, 0.2, 0.1)), (0, 0.4, band(noise(0.1, 60), 400, 2600) * fade(0.1, 0.001, 0.05)), (0.06, 0.45, bell(659, 0.44, 0.5, 61)))
    sounds["ui_letter"] = mix(0.16, (0, 1, tin(1250, 0.1, 62, 0.05)), (0.01, 0.8, thump(240, 130, 0.1, 0.05)), (0.055, 0.35, tin(1900, 0.1, 63, 0.03)))
    sounds["tick"] = mix(0.1, (0, 1, tin(1350, 0.1, 64, 0.05)), (0, 0.4, thump(420, 260, 0.05, 0.03)))
    sounds["ding"] = mix(0.7, (0, 1, struck(988, (1, 2.03, 2.97, 4.2), (1, 0.45, 0.2, 0.1), (0.6, 0.35, 0.2, 0.1), 0.7, 65)), (0, 0.5, tin(820, 0.1, 66, 0.05)))
    return sounds


def family(name):
    """bell_toll_2 is a bell_toll."""
    head, _, tail = name.rpartition("_")
    return head if tail.isdigit() else name


def make():
    sounds = make_all()
    if {family(name) for name in sounds} != set(LEVELS):
        raise ValueError("levels and sounds do not match")
    for name, sound in sounds.items():
        kit.save("sfx/" + name, kit.ends(kit.level(sound - np.mean(sound), LEVELS[family(name)])))
    return len(sounds)
