"""Paints the textures of the game (docs/ART_STYLE.md section 8). Run it from any folder:
    gesture/.venv/Scripts/python.exe tools/art/paint_textures.py [name ...]
The same files come out every time. Let Godot import them afterwards (--headless --import)."""
import os
import sys

import cv2
import numpy as np

import effects
import faces
import interface
from painter import Painter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))


def save(path, image):
    """Writes an RGB(A) or grey picture with values from 0 to 1."""
    full = os.path.join(ROOT, "assets", *path.split("/"))
    os.makedirs(os.path.dirname(full), exist_ok=True)
    data = (np.clip(image, 0, 1) * 255 + 0.5).astype(np.uint8)
    if data.ndim == 3 and data.shape[2] == 4:
        data = cv2.cvtColor(data, cv2.COLOR_RGBA2BGRA)
    elif data.ndim == 3 and data.shape[2] == 3:
        data = cv2.cvtColor(data, cv2.COLOR_RGB2BGR)
    ok, code = cv2.imencode(".png", data, [cv2.IMWRITE_PNG_COMPRESSION, 9])
    assert ok
    code.tofile(full)
    print("wrote", os.path.relpath(full, ROOT).replace("\\", "/"), data.shape)


def colour(code):
    return np.array([int(code[i:i + 2], 16) for i in (1, 3, 5)], np.float32) / 255


def strokes(path, seed, sizes):
    """Data for the painted shader, strokes run along x. R tone, G hue, B bristle height, A paint edge."""
    size = 1024
    painter = Painter(size, size, 4, seed)
    painter.image[:] = (0.5, 0.5, 0.5, 1)

    def lay(length, breadth, count, spread):
        def one(x, y):
            tone, hue = painter.rng.random(), painter.rng.random()

            def paint(bristle, edge):
                return np.stack([np.full_like(bristle, tone), np.full_like(bristle, hue), bristle, 0.25 + 0.75 * edge], -1)

            scale = painter.rng.uniform(0.75, 1.25)
            painter.stroke(x, y, painter.rng.normal(0, spread), length * scale, breadth * scale, paint, bend=painter.rng.normal(0, 0.25))

        painter.scatter(count, one)

    for layer in sizes:
        lay(*layer)
    save(path, painter.image)


def strokes_world():
    strokes("fx/strokes_world.png", 11, [(520, 190, 60, 0.12), (430, 150, 60, 0.16), (230, 74, 40, 0.3), (130, 40, 30, 0.45)])


def strokes_fine():
    strokes("fx/strokes_fine.png", 12, [(360, 120, 120, 0.2), (280, 90, 130, 0.3), (150, 46, 90, 0.5)])


def canvas_grain():
    """Weave of a canvas with a little paper grain, grey around 0.5."""
    size = 512
    rng = np.random.default_rng(13)
    y, x = np.mgrid[0:size, 0:size]
    phase = 2 * np.pi / size
    warp = np.sin(x * phase * 128) * (0.6 + 0.4 * np.sin(y * phase * 3))
    weft = np.sin(y * phase * 128) * (0.6 + 0.4 * np.sin(x * phase * 5))
    noise = rng.normal(0, 1, (size, size))
    soft = cv2.GaussianBlur(np.tile(noise, (3, 3)), (0, 0), 1.6)[size:2 * size, size:2 * size]
    save("fx/canvas_grain.png", 0.5 + 0.10 * np.maximum(warp, weft) + 0.06 * noise / 3 + 0.30 * soft)


def ink_noise():
    """Soft cloudy noise that tiles, for ragged edges."""
    size = 256
    rng = np.random.default_rng(14)
    total = np.zeros((size, size))
    for sigma, weight in ((24, 1.0), (10, 0.6), (4, 0.3)):
        noise = cv2.GaussianBlur(np.tile(rng.normal(0, 1, (size, size)), (3, 3)), (0, 0), sigma)[size:2 * size, size:2 * size]
        total += weight * noise / noise.std()
    save("fx/ink_noise.png", 0.5 + 0.2 * total)


def sky_dusk():
    """The sky as a panorama in greys and warm lights: R height of the clouds, G warm glow, B stroke tone, A edge.
    The shader mixes the colours of each beat from it. The horizon is the bottom edge."""
    width, height = 2048, 1024
    painter = Painter(width, height, 4, 15, wrap=(True, False))
    painter.image[:] = (0.3, 0.3, 0.5, 1)
    x = np.arange(width) / width * 2 * np.pi
    waves = [(k, painter.rng.random() * 6.28, painter.rng.uniform(0.5, 1) / k ** 0.6) for k in (2, 3, 5, 7, 11)]

    def cloud(px, py):
        angle = px / width * 2 * np.pi
        up = 1 - py / height
        value = sum(weight * np.sin(k * angle + shift + up * (3 + k)) for k, shift, weight in waves) / 2.2
        return np.clip(0.42 + 0.33 * value + 0.18 * np.sin(up * 17 + 2 * np.sin(angle * 2)), 0, 1)

    def layer(count, length, breadth, spread):
        def one(px, py):
            depth = 0.35 + 0.65 * (1 - py / height)
            here = np.clip(cloud(px, py) + painter.rng.normal(0, 0.05), 0, 1)
            here = np.round(here * 5) / 5
            glow = np.clip((py / height - 0.45) * 1.7, 0, 1) * (0.7 + 0.3 * painter.rng.random())
            tone = painter.rng.random()

            def paint(bristle, edge):
                return np.stack([np.full_like(bristle, here), np.full_like(bristle, glow), 0.7 * tone + 0.3 * bristle, 0.25 + 0.75 * edge], -1)

            tilt = 0.25 * np.sin(px / width * 4 * np.pi) + painter.rng.normal(0, spread)
            scale = painter.rng.uniform(0.7, 1.3) * depth
            painter.stroke(px, py, tilt, length * scale, breadth * scale, paint, bend=painter.rng.normal(0, 0.4))

        painter.scatter(count, one)

    layer(260, 520, 150, 0.1)
    layer(420, 330, 84, 0.15)
    layer(360, 170, 40, 0.25)
    save("environment/sky_dusk.png", painter.image)


def fx_atlas():
    """The drawn effects, 8 by 8 (effects.py)."""
    save("fx/fx_atlas.png", effects.sheet(500))


def face_tansy():
    """Four expressions, 2 by 2: calm, grin, shout, hurt."""
    save("characters/tansy/face_tansy.png", faces.sheet(faces.TANSY, 30) / 255)


def face_oda():
    save("characters/oda/face_oda.png", faces.sheet(faces.ODA, 40) / 255)


def ui():
    """Everything of the interface (interface.py)."""
    for name in ("hands", "tutorial", "icons", "strips", "panel", "swash", "ring", "logo"):
        save(f"ui/{name}.png", getattr(interface, name)())


PICTURES = (strokes_world, strokes_fine, canvas_grain, ink_noise, sky_dusk, face_tansy, face_oda, fx_atlas, ui)

if __name__ == "__main__":
    wanted = sys.argv[1:] or [picture.__name__ for picture in PICTURES]
    for picture in PICTURES:
        if picture.__name__ in wanted:
            picture()
