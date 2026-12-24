"""Synthetic hands for --fake and for the recordings in tests/fixtures.

poses.json holds 21 points per shape in hand units: wrist at (0, 0, 0), middle knuckle at (0, -1, 0), y down like the
camera picture, z negative toward the camera. The C# unit tests read the same file.
"""
from __future__ import annotations

import json
import math
from pathlib import Path

PICTURE_ASPECT = 4 / 3  # the tracker captures 640x480
TYPICAL_SIZE = 0.08  # wrist to middle knuckle in picture heights, 1.4 m from the camera
SHAPES = json.loads(Path(__file__).with_name("poses.json").read_text(encoding="utf-8"))


def make_hand(shape: str, x: float, y: float, size: float = TYPICAL_SIZE, side: str = "Right",
              gesture: str = "None", score: float = 0.0, turn: float = 0.0, roll: float = 0.0) -> dict:
    """A hand whose middle knuckle (landmark 9, the aim point) is at (x, y).

    gesture and score are the tracker's own opinion, which is "None" for most hands that are not seen from the front.
    turn = degrees around the forearm (90 = seen from the side), roll = degrees in the picture (90 = lying sideways).
    """
    cos_t, sin_t = math.cos(math.radians(turn)), math.sin(math.radians(turn))
    cos_r, sin_r = math.cos(math.radians(roll)), math.sin(math.radians(roll))
    points = []
    for px, py, pz in SHAPES[shape]:
        if side == "Left":
            px = -px
        px, pz = px * cos_t + pz * sin_t, pz * cos_t - px * sin_t
        points.append((px * cos_r - py * sin_r, px * sin_r + py * cos_r, pz))
    knuckle = points[9]
    lm = [[round(x + (px - knuckle[0]) * size / PICTURE_ASPECT, 4),
           round(y + (py - knuckle[1]) * size, 4),
           round(pz * size / PICTURE_ASPECT, 4)] for px, py, pz in points]
    return {"side": side, "gesture": gesture, "score": score, "lm": lm}
