"""Paints the pictures of the interface: hands, tutorial things, icons, torn paper, brush marks and the logo."""
import os

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

INK = np.array([0x14, 0x10, 0x1a], np.float32) / 255
FONTS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "assets", "fonts")
FINE = 2


def rgb(code):
    return np.array([int(code[i:i + 2], 16) for i in (0, 2, 4)], np.float32) / 255


def field(width, height):
    """Places from -1 to 1 along the shorter side, y down."""
    half = min(width, height) / 2
    y, x = np.mgrid[0:height, 0:width].astype(np.float32)
    return (x + 0.5 - width / 2) / half, (y + 0.5 - height / 2) / half


def noise(rng, width, height, sigma):
    cells = cv2.GaussianBlur(rng.normal(0, 1, (height, width)).astype(np.float32), (0, 0), sigma)
    return cells / cells.std()


class Card:
    """A drawing in layers. Each layer is a shape with an ink line round it and brushed paint in it."""

    def __init__(self, width, height, seed, line=0.034):
        self.width, self.height = width * FINE, height * FINE
        self.rng = np.random.default_rng(seed)
        self.x, self.y = field(self.width, self.height)
        # A hand that draws is never quite straight.
        self.x = self.x + 0.010 * noise(self.rng, self.width, self.height, 40)
        self.y = self.y + 0.010 * noise(self.rng, self.width, self.height, 40)
        self.pen = line * (1 + 0.34 * np.clip(noise(self.rng, self.width, self.height, 34), -1.6, 1.6))
        self.colour = np.zeros((self.height, self.width, 3), np.float32) + INK
        self.cover = np.zeros((self.height, self.width), np.float32)
        self.hair = 0.5 + 0.5 * np.clip(self._brushed(), -1, 1)
        self.soft = 2.0 / min(self.width, self.height)

    def _brushed(self):
        size = int(np.hypot(self.width, self.height)) + 2
        lanes = cv2.GaussianBlur(self.rng.normal(0, 1, (size, size)).astype(np.float32), (0, 0), sigmaX=size / 14, sigmaY=size / 260)
        turn = cv2.getRotationMatrix2D((size / 2, size / 2), 62, 1)
        lanes = cv2.warpAffine(lanes, turn, (size, size), borderMode=cv2.BORDER_REFLECT)[:self.height, :self.width]
        return lanes / lanes.std() * 0.6

    def capsule(self, x0, y0, x1, y1, r0, r1=None):
        r1 = r0 if r1 is None else r1
        way = np.array([x1 - x0, y1 - y0], np.float32)
        along = np.clip(((self.x - x0) * way[0] + (self.y - y0) * way[1]) / max(1e-6, float(way @ way)), 0, 1)
        return np.hypot(self.x - x0 - along * way[0], self.y - y0 - along * way[1]) - (r0 + (r1 - r0) * along)

    def box(self, x, y, half_x, half_y, round_, turn=0.0):
        cosine, sine = np.cos(turn), np.sin(turn)
        dx, dy = self.x - x, self.y - y
        dx, dy = dx * cosine + dy * sine, dy * cosine - dx * sine
        qx, qy = np.abs(dx) - half_x + round_, np.abs(dy) - half_y + round_
        return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - round_

    def blob(self, x, y, radius, rough=0.1, knots=9):
        angle = np.arctan2(self.y - y, self.x - x)
        values = self.rng.uniform(-1, 1, knots)
        at = (angle + np.pi) / (2 * np.pi) * knots
        low = np.floor(at).astype(int) % knots
        way = at - np.floor(at)
        way = way * way * (3 - 2 * way)
        return np.hypot(self.x - x, self.y - y) - radius * (1 + rough * (values[low] * (1 - way) + values[(low + 1) % knots] * way))

    def lay(self, distance, paint, line=True, shade=0.0):
        """distance: below zero inside. shade: how much darker the lower right side is."""
        outer = np.clip(0.5 - (distance - (self.pen if line else 0)) / self.soft, 0, 1)
        inner = np.clip(0.5 - distance / self.soft, 0, 1)
        tone = 0.86 + 0.16 * self.hair
        if shade:
            near = cv2.GaussianBlur(np.clip(-distance, 0, 0.3).astype(np.float32), (0, 0), 6)
            down = cv2.Sobel(near, cv2.CV_32F, 0, 1, ksize=5) + 0.7 * cv2.Sobel(near, cv2.CV_32F, 1, 0, ksize=5)
            tone = tone * np.where(down < -np.abs(down).max() * 0.10, 1 - shade, 1)
        fill = np.asarray(paint, np.float32) * tone[..., None]
        mixed = INK * (1 - inner[..., None]) + fill * inner[..., None]
        self.colour = self.colour * (1 - outer[..., None]) + mixed * outer[..., None]
        self.cover = np.maximum(self.cover, outer)

    def ink(self, distance):
        """A line on what is there already: distance to its middle, minus half its width."""
        there = np.clip(0.5 - distance / self.soft, 0, 1)[..., None] * (self.cover[..., None] > 0.5)
        self.colour = self.colour * (1 - there) + INK * there

    def picture(self):
        size = (self.width // FINE, self.height // FINE)
        colour = cv2.resize(self.colour * self.cover[..., None] + INK * (1 - self.cover[..., None]), size, interpolation=cv2.INTER_AREA)
        return np.dstack([np.clip(colour, 0, 1), np.clip(cv2.resize(self.cover, size, interpolation=cv2.INTER_AREA), 0, 1)])


WHITE = (1, 1, 1)


def open_hand(seed):
    card = Card(512, 512, seed)
    fingers = [(-0.24, 0.10, -0.40, -0.52, 0.098), (-0.08, 0.06, -0.12, -0.74, 0.102), (0.09, 0.06, 0.15, -0.69, 0.100), (0.25, 0.12, 0.40, -0.44, 0.086)]
    palm = np.minimum(card.box(0, 0.30, 0.35, 0.33, 0.17), card.box(0, 0.74, 0.21, 0.19, 0.05))
    shape = palm
    for x0, y0, x1, y1, radius in fingers:
        shape = np.minimum(shape, card.capsule(x0, y0, x1, y1, radius * 1.05, radius * 0.92))
    shape = np.minimum(shape, card.capsule(-0.22, 0.36, -0.68, 0.02, 0.135, 0.095))
    card.lay(shape, WHITE, shade=0.2)
    # Where the thumb folds, and the line of the heart.
    card.ink(np.maximum(np.abs(np.hypot(card.x + 0.42, card.y - 0.50) - 0.34) - 0.011, card.box(-0.08, 0.40, 0.13, 0.20, 0.02)))
    card.ink(np.maximum(np.abs(np.hypot(card.x - 0.10, card.y + 0.24) - 0.45) - 0.010, card.box(0.09, 0.24, 0.19, 0.10, 0.02)))
    return card.picture()


def fist(seed):
    card = Card(512, 512, seed)
    card.lay(card.box(0, 0.66, 0.22, 0.27, 0.05), WHITE, shade=0.2)
    card.lay(card.box(0.01, 0.16, 0.44, 0.38, 0.20), WHITE, shade=0.2)
    for x, y, high in ((0.355, -0.10, 0.21), (0.13, -0.155, 0.24), (-0.105, -0.165, 0.25), (-0.335, -0.12, 0.235)):
        card.lay(card.box(x, y, 0.125, high, 0.115, 0.04 * np.sign(x)), WHITE, shade=0.16)
    card.lay(card.capsule(-0.44, 0.20, 0.10, 0.23, 0.135, 0.118), WHITE, shade=0.18)
    card.ink(np.maximum(np.abs(np.hypot(card.x - 0.17, card.y - 0.23) - 0.12) - 0.009, card.box(0.07, 0.21, 0.05, 0.08, 0.01)))
    return card.picture()


def victory(seed):
    card = Card(512, 512, seed)
    card.lay(np.minimum.reduce([
        card.box(0, 0.32, 0.34, 0.32, 0.17), card.box(0, 0.74, 0.21, 0.19, 0.05),
        card.capsule(-0.20, 0.10, -0.40, -0.74, 0.108, 0.096), card.capsule(0.0, 0.06, 0.20, -0.78, 0.110, 0.098)]), WHITE, shade=0.2)
    for x, y in ((0.31, 0.17), (0.12, 0.12)):
        card.lay(card.box(x, y, 0.108, 0.175, 0.10, 0.08), WHITE, shade=0.16)
    card.lay(card.capsule(-0.28, 0.40, 0.11, 0.25, 0.125, 0.105), WHITE, shade=0.18)
    return card.picture()


def mouse(seed):
    card = Card(512, 512, seed)
    cable = np.abs(card.x - 0.16 * np.sin((card.y + 0.45) * 5.5)) - 0.028
    card.lay(np.maximum(cable, card.box(0, -0.70, 0.4, 0.26, 0.02)), WHITE)
    body = card.box(0, 0.20, 0.44, 0.66, 0.40)
    card.lay(body, WHITE, shade=0.2)
    card.ink(np.maximum(np.abs(card.y - 0.06 - 0.10 * card.x * card.x) - 0.016, body))
    card.ink(np.maximum(np.abs(card.x) - 0.014, np.maximum(body, card.y - 0.06)))
    card.lay(card.box(0, -0.17, 0.065, 0.13, 0.06), WHITE)
    return card.picture()


def hands():
    return np.hstack([open_hand(61), fist(62), victory(63), mouse(64)])


def tin_can(seed, is_burst):
    card = Card(512, 512, seed)
    tin, label = rgb("9aa7a6"), rgb("a4502e")
    if is_burst:
        angle = np.arctan2(card.y, card.x)
        spikes = 0.62 + 0.25 * np.abs(((angle * 9 / (2 * np.pi)) % 1) * 2 - 1)
        card.lay(np.hypot(card.x, card.y) - spikes, rgb("b7f03a"))
        card.lay(np.hypot(card.x, card.y) - spikes * 0.66, rgb("f3e6c8"), line=False)
        for x, y, turn in ((-0.62, -0.42, 0.5), (0.60, -0.50, -0.6), (-0.50, 0.58, -0.4), (0.56, 0.52, 0.8)):
            card.lay(card.box(x, y, 0.17, 0.10, 0.03, turn), tin, shade=0.3)
        card.lay(card.box(0.02, 0.02, 0.24, 0.17, 0.04, 0.35), label, shade=0.3)
        return card.picture()
    body = np.minimum(card.box(0, 0.06, 0.50, 0.66, 0.05), np.hypot(card.x / 0.50, (card.y - 0.70) / 0.15) * 0.3 - 0.3)
    card.lay(body, tin, shade=0.25)
    card.lay(np.maximum(card.box(0, 0.10, 0.50, 0.36, 0.02), body), label, shade=0.25)
    card.lay(np.hypot(card.x / 0.50, (card.y + 0.60) / 0.15) * 0.3 - 0.3, tin * 1.15)
    card.ink(np.abs(np.hypot(card.x / 0.40, (card.y + 0.60) / 0.105) * 0.3 - 0.3) - 0.008)
    # A plain target on the label.
    card.lay(np.hypot(card.x, card.y - 0.10) - 0.25, rgb("f3e6c8"), line=False)
    card.lay(np.hypot(card.x, card.y - 0.10) - 0.155, rgb("a4502e"), line=False)
    card.lay(np.hypot(card.x, card.y - 0.10) - 0.07, rgb("f3e6c8"), line=False)
    return card.picture()


def tomato(seed):
    card = Card(512, 512, seed)
    card.lay(np.minimum.reduce([card.blob(-0.24, 0.10, 0.52, 0.05), card.blob(0.24, 0.10, 0.52, 0.05), card.blob(0, 0.12, 0.62, 0.05)]), rgb("ff4f3e"), shade=0.28)
    card.lay(np.minimum.reduce([card.capsule(0, -0.42, np.cos(a) * 0.36, -0.42 + np.sin(a) * 0.17, 0.075, 0.012) for a in np.linspace(0, 2 * np.pi, 6)[:-1] + 0.3]), rgb("5d8a3a"))
    card.lay(card.capsule(0, -0.44, 0.07, -0.72, 0.05, 0.062), rgb("5d8a3a"))
    card.lay(card.blob(-0.34, -0.08, 0.09, 0.2), rgb("ffd9c0"), line=False)
    return card.picture()


def splat(seed):
    card = Card(512, 512, seed)
    shape = card.blob(0, 0, 0.46, 0.30, 13)
    for number in range(11):
        way = 2 * np.pi * (number + card.rng.uniform(-0.3, 0.3)) / 11
        far = card.rng.uniform(0.62, 0.84)
        shape = np.minimum(shape, card.capsule(np.cos(way) * 0.3, np.sin(way) * 0.3, np.cos(way) * far, np.sin(way) * far, 0.02, card.rng.uniform(0.04, 0.09)))
    card.lay(shape, rgb("ff4f3e"), shade=0.25)
    card.lay(card.blob(-0.05, -0.05, 0.22, 0.3), rgb("ff8a5c"), line=False)
    for x, y in ((0.10, 0.12), (-0.16, 0.10), (0.02, -0.18), (0.20, -0.08)):
        card.lay(card.blob(x, y, 0.03, 0.2), rgb("f3e6c8"), line=False)
    return card.picture()


def tutorial():
    return np.hstack([tin_can(71, False), tin_can(72, True), tomato(73), splat(74)])


def heart(seed, is_full):
    card = Card(192, 192, seed, 0.085)
    # A square on its corner, and half a disc on each of its upper sides.
    x, y = np.abs(card.x), card.y - 0.06
    shape = np.minimum(np.hypot(x - 0.30, y + 0.30) - 0.424, (x + np.abs(y)) * 0.7071 - 0.424)
    card.lay(shape, rgb("f3e6c8") if is_full else rgb("2b2636"), shade=0.2 if is_full else 0)
    return card.picture()


def shield(seed, is_full):
    card = Card(192, 192, seed, 0.085)
    ring = np.abs(np.hypot(card.x, card.y - 0.36) - 0.62) - 0.19
    card.lay(np.maximum(ring, card.y - 0.34), rgb("8fe3c7") if is_full else rgb("2b2636"), shade=0.2 if is_full else 0)
    return card.picture()


def icons():
    return np.hstack([heart(81, True), heart(82, False), shield(83, True), shield(84, False)])


def torn(width, height, seed, edge, margin):
    """A piece of torn paper, nearly white, so that every colour can be laid on it."""
    rng = np.random.default_rng(seed)
    y, x = np.mgrid[0:height, 0:width].astype(np.float32)
    inside = np.minimum(np.minimum(x, width - 1 - x), np.minimum(y, height - 1 - y)) - margin
    rough = edge * (0.75 * noise(rng, width, height, 17) + 0.45 * noise(rng, width, height, 5) + 0.2 * noise(rng, width, height, 1.6))
    body = np.clip(inside + rough + 0.5, 0, 1)
    fibre = np.clip((inside + rough) / 9, 0, 1)
    tone = 0.93 + 0.022 * noise(rng, width, height, 26) + 0.016 * noise(rng, width, height, 1.1)
    tone = np.where(fibre < 1, 1.0 - 0.05 * fibre, tone)
    # An ink line outside the torn edge, heavier below.
    drop = np.roll(np.roll(body, 7, 0), 4, 1)
    line = np.clip(cv2.GaussianBlur(cv2.dilate(np.maximum(body, drop), np.ones((7, 7), np.uint8)), (0, 0), 1.0), 0, 1)
    colour = INK * (1 - body[..., None]) + tone[..., None] * body[..., None]
    return np.dstack([np.clip(colour, 0, 1), line])


def strips():
    """Four strips below each other, each 1024 by 192."""
    return np.vstack([torn(1024, 192, 90 + number, 4.0, 22) for number in range(4)])


def panel():
    return torn(768, 768, 95, 6.0, 30)


def swash():
    """One pull of a broad brush, for meters: R tone, A shape."""
    width, height = 1024, 128
    rng = np.random.default_rng(97)
    y, x = np.mgrid[0:height, 0:width].astype(np.float32)
    across = (y - height / 2 - 3 * np.sin(x / 150)) / (height * 0.40)
    lanes = np.interp(np.clip((across + 1) * 32, 0, 63.99), np.arange(64), rng.random(64))
    start, end = 10 + 26 * lanes, width - 12 - 44 * lanes
    inside = np.minimum(np.minimum(x - start, end - x), (1 - np.abs(across)) * height * 0.40 + 1.6 * noise(rng, width, height, 9))
    streaks = cv2.GaussianBlur(rng.normal(0, 1, (height, width)).astype(np.float32), (0, 0), sigmaX=70, sigmaY=1.8)
    tone = np.clip(0.84 + 0.09 * streaks / streaks.std() + 0.1 * (lanes - 0.5), 0, 1)
    return np.dstack([tone, tone, tone, np.clip(inside + 0.5, 0, 1)])


def ring():
    """A circle in one pull of the brush, beginning at the top: R tone, A shape."""
    size = 512
    rng = np.random.default_rng(98)
    x, y = field(size, size)
    radius = np.hypot(x, y) + 0.008 * noise(rng, size, size, 22)
    across = (radius - 0.82) / 0.115
    lanes = np.interp(np.clip((across + 1) * 12, 0, 23.99), np.arange(24), rng.random(24))
    inside = (1 - np.abs(across)) * 0.115 * size / 2
    tone = np.clip(0.78 + 0.24 * lanes + 0.03 * noise(rng, size, size, 6), 0, 1)
    return np.dstack([tone, tone, tone, np.clip(inside + 0.5, 0, 1)])


def letters(text, font, size, width, height, x, y, spacing=0):
    """A mask of a line of text with its middle at x, y."""
    sheet = Image.new("L", (width, height))
    face = ImageFont.truetype(os.path.join(FONTS, font), size)
    pen = ImageDraw.Draw(sheet)
    wide = sum(face.getlength(letter) + spacing for letter in text) - spacing
    at = x - wide / 2
    for letter in text:
        pen.text((at, y), letter, 255, face, anchor="ls")
        at += face.getlength(letter) + spacing
    return np.asarray(sheet, np.float32) / 255


def grow(mask, pixels):
    size = 2 * pixels + 1
    return cv2.dilate(mask, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (size, size)))


def logo():
    """NEON as a bent glass tube, SISTERS in wet paint on a broad brush mark."""
    width, height = 1600, 680
    rng = np.random.default_rng(99)
    colour = np.zeros((height, width, 3), np.float32) + INK
    cover = np.zeros((height, width), np.float32)

    def over(mask, paint):
        nonlocal colour, cover
        colour = colour * (1 - mask[..., None]) + np.asarray(paint, np.float32) * mask[..., None]
        cover = np.maximum(cover, mask)

    # Brush marks behind: petrol, then hot orange across.
    y, x = np.mgrid[0:height, 0:width].astype(np.float32)
    for middle, thick, left, right, paint, tilt in ((225, 150, 150, 1420, "1f3a46", -0.02), (440, 150, 70, 1545, "c8701c", -0.025)):
        across = (y - middle - (x - width / 2) * tilt - 12 * np.sin(x / 260)) / thick
        lanes = np.interp(np.clip((across + 1) * 24, 0, 47.99), np.arange(48), rng.random(48))
        inside = np.minimum(np.minimum(x - left - 110 * lanes, right - 210 * lanes - x), (1 - np.abs(across)) * thick + 5 * noise(rng, width, height, 12))
        gaps = (lanes > 0.80) & (x > right - 620 * lanes)
        mask = np.where(gaps, 0, np.clip(inside + 0.5, 0, 1)).astype(np.float32)
        hair = 0.80 + 0.40 * lanes
        over(grow(mask, 5), INK)
        colour = colour * (1 - mask[..., None]) + (rgb(paint) * hair[..., None]) * mask[..., None]

    word = letters("NEON", "CaveatBrush-Regular.ttf", 330, width, height, 800, 300, 34)
    # The tube is the middle of the letters.
    depth = cv2.distanceTransform((word > 0.5).astype(np.uint8), cv2.DIST_L2, 5)
    halo = cv2.GaussianBlur(grow(word, 14), (0, 0), 16)
    over(np.clip(halo * 0.75, 0, 1) * (cover > 0.5), rgb("4f7a1e"))
    over(grow(word, 9), INK)
    over(word, rgb("b7f03a"))
    over(np.clip((depth - 9) / 3, 0, 1), rgb("faffe0"))

    word = letters("SISTERS", "RubikWetPaint-Regular.ttf", 262, width, height, 800, 530, 6)
    over(grow(np.roll(np.roll(word, 9, 0), 6, 1), 9), INK)
    over(grow(word, 11), INK)
    tone = 1 - 0.10 * np.clip((y - 400) / 130, 0, 1) + 0.03 * noise(rng, width, height, 7)
    colour = colour * (1 - word[..., None]) + np.clip(rgb("f3e6c8") * tone[..., None], 0, 1) * word[..., None]
    return np.dstack([np.clip(colour, 0, 1), np.clip(cover, 0, 1)])
