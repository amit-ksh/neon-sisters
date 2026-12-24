"""Paints the face sheets of the sisters: calm, grin / shout, hurt. Only the features; the skin is the colour of the head."""
import cv2
import numpy as np

CELL = 512
FINE = 1024
INK = (0x14, 0x10, 0x1A)
CREAM = (0xF6, 0xEC, 0xD6)

# What makes each face her own. Places go from -1 to 1 in a cell: x to the right, y down.
TANSY = {
    "skin_shade": (0x7C, 0x42, 0x2C), "blush": (0xC4, 0x5F, 0x3C), "iris": (0x4E, 0x8A, 0x5C), "lip": (0x8E, 0x38, 0x30),
    "eye": (0.215, 0.215), "apart": 0.36, "brow": 0.052, "brow_paint": (0x7A, 0x35, 0x18), "freckles": True, "gap": True, "lid": 0.0, "mouth": 1.12,
}
ODA = {
    "skin_shade": (0x5E, 0x33, 0x1F), "blush": (0x9A, 0x4B, 0x34), "iris": (0x6A, 0x4A, 0x22), "lip": (0x6E, 0x2A, 0x2A),
    "eye": (0.20, 0.135), "apart": 0.35, "brow": 0.068, "brow_paint": (0x1C, 0x14, 0x16), "freckles": False, "gap": False, "lid": 0.34, "mouth": 0.92,
}


class Cell:
    """One expression, painted at twice its size. Colour and cover are kept apart, so edges stay clean."""

    def __init__(self, rng):
        self.rng = rng
        self.colour = np.zeros((FINE, FINE, 3), np.float32)
        self.cover = np.zeros((FINE, FINE), np.float32)

    def lay(self, mask, paint, strength=1.0):
        mask = np.clip(mask, 0, 1) * strength
        total = mask + self.cover * (1 - mask)
        share = np.where(total > 1e-4, mask / np.maximum(total, 1e-4), 0)[..., None]
        self.colour = self.colour * (1 - share) + np.asarray(paint, np.float32) * share
        self.cover = total

    @staticmethod
    def spots(points):
        return np.round((np.asarray(points, np.float32) + 1) * FINE / 2 * 16).astype(np.int32)

    def shape(self, points, paint, strength=1.0, inside=None):
        mask = np.zeros((FINE, FINE), np.uint8)
        cv2.fillPoly(mask, [self.spots(curve(points, True))], 255, cv2.LINE_AA, 4)
        mask = mask.astype(np.float32) / 255
        self.lay(mask if inside is None else mask * inside, paint, strength)
        return mask

    def line(self, points, breadth, paint=INK, strength=1.0, inside=None):
        """A brush line: thin where it starts, full in the middle, dry at its end."""
        path = curve(points, False, 70)
        mask = np.zeros((FINE, FINE), np.uint8)
        count = len(path)
        for number, point in enumerate(path):
            way = number / max(1, count - 1)
            press = 0.45 + 0.55 * np.sin(np.pi * min(1, way * 1.15 + 0.08)) + 0.06 * np.sin(way * 14)
            centre = self.spots([point])[0]
            cv2.circle(mask, (int(centre[0]), int(centre[1])), max(8, int(breadth * press * FINE / 4 * 16)), 255, -1, cv2.LINE_AA, 4)
        mask = mask.astype(np.float32) / 255
        self.lay(mask if inside is None else mask * inside, paint, strength)

    def dab(self, x, y, breadth, height, paint, strength, turn=0.0):
        """A few dry strokes beside each other: shade and blush."""
        for number in range(5):
            shift = (number - 2) / 2 * height
            along = np.array([[-breadth, shift], [0, shift - 0.012], [breadth, shift + 0.01]]) * (1 - 0.12 * abs(number - 2))
            cosine, sine = np.cos(turn), np.sin(turn)
            along = along @ np.array([[cosine, sine], [-sine, cosine]]) + [x, y]
            self.line(along + self.rng.normal(0, 0.008, (3, 2)), height * 0.62, paint, strength)

    def finish(self):
        both = np.dstack([self.colour, self.cover[..., None] * 255])
        both[..., :3] *= self.cover[..., None]
        small = cv2.resize(both, (CELL, CELL), interpolation=cv2.INTER_AREA)
        cover = small[..., 3:4] / 255
        small[..., :3] = np.where(cover > 1e-3, small[..., :3] / np.maximum(cover, 1e-3), 0)
        return small


def curve(points, closed, steps=14):
    """A soft line through points (Catmull-Rom)."""
    points = np.asarray(points, np.float32)
    count = len(points)
    if count < 3:
        return np.linspace(points[0], points[-1], 90)
    result = []
    for number in range(count if closed else count - 1):
        a, b, c, d = (points[(number + k) % count] if closed else points[np.clip(number + k, 0, count - 1)] for k in (-1, 0, 1, 2))
        t = np.linspace(0, 1, steps, endpoint=False)[:, None]
        result.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    if not closed:
        result.append(points[-1:])
    return np.concatenate(result)


def open_eye(cell, look, side, wide, gaze=(0, 0), lid=None):
    width, height = look["eye"][0], look["eye"][1] * wide
    x, y = side * look["apart"], -0.06
    lid = look["lid"] if lid is None else lid
    outline = [(x - width, y + 0.02), (x - width * 0.6, y - height * 0.8), (x, y - height), (x + width * 0.6, y - height * 0.8),
               (x + width, y + 0.02), (x + width * 0.55, y + height * 0.72), (x, y + height * 0.88), (x - width * 0.55, y + height * 0.72)]
    white = cell.shape(outline, CREAM)
    iris = min(width, look["eye"][1]) * 0.72
    ix, iy = x + gaze[0] * width, y + gaze[1] * height
    disc = [(ix + iris * np.cos(t), iy + iris * 1.05 * np.sin(t)) for t in np.linspace(0, 2 * np.pi, 10, endpoint=False)]
    cell.shape(disc, look["iris"], inside=white)
    pupil = [(ix + iris * 0.55 * np.cos(t), iy + iris * 0.6 * np.sin(t)) for t in np.linspace(0, 2 * np.pi, 10, endpoint=False)]
    cell.shape(pupil, INK, inside=white)
    cell.shape([(ix - iris * 0.5, iy - iris * 0.6), (ix - iris * 0.1, iy - iris * 0.75), (ix - iris * 0.05, iy - iris * 0.3), (ix - iris * 0.45, iy - iris * 0.2)], (255, 250, 240), inside=white)
    if lid > 0:
        edge = y - height + 2 * height * lid
        cell.shape([(x - width * 1.1, y - height * 1.2), (x + width * 1.1, y - height * 1.2), (x + width * 1.1, edge), (x, edge - 0.02), (x - width * 1.1, edge)], look["skin_shade"], inside=white)
        cell.line([(x - width, edge + 0.01), (x, edge - 0.015), (x + width, edge + 0.01)], 0.034, inside=np.clip(white * 2, 0, 1))
    outer = 1.12
    cell.line([(x - side * width, y + 0.03), (x - side * width * 0.5, y - height * 0.88), (x + side * width * 0.1, y - height * 1.04), (x + side * width * 0.7, y - height * 0.8), (x + side * width * outer, y - 0.02)], 0.052)
    cell.line([(x - side * width * 0.5, y + height * 0.8), (x + side * width * 0.1, y + height * 0.92), (x + side * width * 0.75, y + height * 0.6)], 0.022)


def shut_eye(cell, look, side, squeezed):
    width = look["eye"][0]
    x, y = side * look["apart"], -0.03
    if squeezed:
        # Pressed together: > and <.
        cell.line([(x + side * width, y - 0.14), (x - side * width * 0.75, y + 0.01), (x + side * width, y + 0.13)], 0.056)
        cell.line([(x + side * width * 1.25, y - 0.05), (x + side * width * 1.5, y - 0.08)], 0.024)
        cell.line([(x + side * width * 1.25, y + 0.05), (x + side * width * 1.5, y + 0.08)], 0.024)
    else:
        # Laughing: an arch.
        cell.line([(x - width, y + 0.06), (x - width * 0.55, y - 0.085), (x, y - 0.13), (x + width * 0.55, y - 0.085), (x + width, y + 0.06)], 0.056)
        cell.line([(x - width * 0.6, y + 0.13), (x, y + 0.10), (x + width * 0.6, y + 0.13)], 0.02, look["skin_shade"])


def brow(cell, look, side, inner, middle, outer):
    x = side * look["apart"]
    cell.line([(x - side * 0.23, inner), (x - side * 0.02, middle), (x + side * 0.27, outer)], look["brow"] * 1.7, look["brow_paint"])


def nose(cell, look):
    cell.dab(0.03, 0.20, 0.075, 0.05, look["skin_shade"], 0.75)
    cell.line([(-0.075, 0.215), (-0.02, 0.25), (0.055, 0.235), (0.095, 0.195)], 0.03)


def cheeks(cell, look, strength=0.55):
    for side in (-1, 1):
        cell.dab(side * 0.56, 0.21, 0.13, 0.085, look["blush"], strength, side * -0.15)
        if look["freckles"]:
            for x, y in ((0.40, 0.17), (0.48, 0.215), (0.56, 0.165), (0.63, 0.225), (0.50, 0.275)):
                cell.dab(side * x, y, 0.009, 0.011, look["skin_shade"], 0.9)


def mouth_open(cell, look, shape, teeth_below, tongue, gap):
    """An open mouth: dark inside, teeth hanging from its upper edge, and a tongue."""
    inside = cell.shape(shape, (0x3A, 0x12, 0x1C))
    points = np.asarray(shape, np.float32)
    left, right, top = points[:, 0].min(), points[:, 0].max(), points[:, 1].min()
    if tongue:
        middle, low = (left + right) / 2, points[:, 1].max()
        cell.shape([(middle - 0.16, low + 0.02), (middle - 0.13, low - 0.09), (middle, low - 0.12), (middle + 0.14, low - 0.08), (middle + 0.17, low + 0.02)], (0xC0, 0x50, 0x48), inside=inside)
    cell.shape([(left - 0.02, top - 0.05), (right + 0.02, top - 0.05), (right + 0.02, teeth_below - 0.02), ((left + right) / 2, teeth_below + 0.02), (left - 0.02, teeth_below - 0.02)], CREAM, inside=inside)
    if gap:
        cell.line([(-0.005, top - 0.02), (0.0, teeth_below)], 0.03, (0x3A, 0x12, 0x1C), inside=inside)
    cell.line(list(shape) + [shape[0], shape[1]], 0.040)


def calm(cell, look):
    cheeks(cell, look, 0.45)
    for side in (-1, 1):
        open_eye(cell, look, side, 1.0, (0.0, 0.04))
    if look is TANSY:
        brow(cell, look, -1, -0.37, -0.45, -0.36)
        brow(cell, look, 1, -0.40, -0.50, -0.42)
        cell.line([(-0.20, 0.47), (-0.06, 0.535), (0.10, 0.52), (0.24, 0.43)], 0.045)
        cell.line([(0.235, 0.395), (0.265, 0.425), (0.26, 0.465)], 0.024)
    else:
        for side in (-1, 1):
            brow(cell, look, side, -0.27, -0.315, -0.29)
        cell.line([(-0.19, 0.485), (0.0, 0.475), (0.19, 0.48)], 0.045)
    cell.line([(-0.07, 0.61), (0.0, 0.625), (0.08, 0.605)], 0.026, look["lip"])
    nose(cell, look)


def grin(cell, look):
    cheeks(cell, look, 0.8)
    wide = look["mouth"]
    if look is TANSY:
        open_eye(cell, look, -1, 1.12, (0.05, -0.05))
        shut_eye(cell, look, 1, False)
        brow(cell, look, -1, -0.44, -0.54, -0.45)
        brow(cell, look, 1, -0.33, -0.40, -0.31)
    else:
        for side in (-1, 1):
            shut_eye(cell, look, side, False)
            brow(cell, look, side, -0.34, -0.42, -0.35)
    mouth_open(cell, look, [(-0.36 * wide, 0.36), (-0.18 * wide, 0.425), (0.02, 0.44), (0.2 * wide, 0.42), (0.38 * wide, 0.34), (0.30 * wide, 0.54), (0.10 * wide, 0.665), (-0.10 * wide, 0.665), (-0.28 * wide, 0.55)], 0.545, True, look["gap"])
    for side in (-1, 1):
        cell.line([(side * 0.42 * wide, 0.29), (side * 0.465 * wide, 0.355), (side * 0.44 * wide, 0.42)], 0.026)
    nose(cell, look)


def shout(cell, look):
    cheeks(cell, look, 0.6)
    for side in (-1, 1):
        open_eye(cell, look, side, 1.1, (-side * 0.08, 0.02), 0)
        brow(cell, look, side, -0.20, -0.36, -0.50)
    cell.line([(-0.045, -0.30), (-0.03, -0.20)], 0.028)
    cell.line([(0.045, -0.31), (0.035, -0.21)], 0.028)
    wide = look["mouth"]
    mouth_open(cell, look, [(-0.25 * wide, 0.40), (-0.12, 0.345), (0.0, 0.335), (0.12, 0.345), (0.25 * wide, 0.40), (0.27 * wide, 0.62), (0.15, 0.80), (0.0, 0.83), (-0.15, 0.80), (-0.27 * wide, 0.62)], 0.445, True, look["gap"])
    nose(cell, look)


def hurt(cell, look):
    cheeks(cell, look, 0.7)
    for side in (-1, 1):
        shut_eye(cell, look, side, True)
        brow(cell, look, side, -0.46, -0.38, -0.25)
    wide = look["mouth"]
    # Clenched teeth in a mouth like a wave.
    shape = [(-0.30 * wide, 0.50), (-0.15, 0.44), (0.0, 0.47), (0.15, 0.43), (0.30 * wide, 0.46), (0.31 * wide, 0.60), (0.15, 0.585), (0.0, 0.63), (-0.15, 0.60), (-0.30 * wide, 0.65)]
    inside = cell.shape(shape, CREAM)
    for x in (-0.2, -0.1, 0.0, 0.1, 0.2):
        cell.line([(x * wide, 0.40), (x * wide + 0.01, 0.68)], 0.016, inside=inside)
    cell.line([(-0.31 * wide, 0.57), (-0.15, 0.52), (0.0, 0.55), (0.15, 0.51), (0.31 * wide, 0.53)], 0.022, inside=inside)
    cell.line(shape + shape[:2], 0.040)
    # A tear.
    cell.shape([(0.63, 0.02), (0.68, 0.12), (0.63, 0.16), (0.58, 0.12)], (0xBF, 0xDD, 0xE0))
    nose(cell, look)


def sheet(look, seed):
    """All four in one picture, 2 by 2."""
    cells = []
    for number, expression in enumerate((calm, grin, shout, hurt)):
        cell = Cell(np.random.default_rng(seed + number))
        expression(cell, look)
        cells.append(cell.finish())
    return np.vstack([np.hstack(cells[:2]), np.hstack(cells[2:])])
