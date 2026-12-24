"""A small brush engine: lays bristle strokes on numpy images. Fixed seeds, so the same picture comes out every time."""
import numpy as np


def _smooth_noise(rng, count, knots):
    """`count` values from 0 to 1 along a line, wavy at `knots` places."""
    return np.interp(np.linspace(0, knots - 1, count), np.arange(knots), rng.random(knots))


class Painter:
    """Paints on an image of any number of channels (floats from 0 to 1). `wrap` makes the picture tile (x, y)."""

    def __init__(self, width, height, channels, seed, wrap=(True, True)):
        self.width, self.height, self.wrap = width, height, wrap
        self.rng = np.random.default_rng(seed)
        self.image = np.zeros((height, width, channels), np.float32)

    def stroke(self, x, y, angle, length, breadth, paint, dryness=0.35, bend=0.0):
        """One stroke with its middle at x, y (pixels). `paint(bristle, edge)` returns the colour: an array of
        (rows, columns, channels) or a plain tuple. `bristle` is the height of the hairs, `edge` is 0 at the rim."""
        rng = self.rng
        half_length, half_breadth = length / 2, breadth / 2
        reach = int(np.hypot(half_length, half_breadth * (1 + abs(bend)))) + 2
        rows = np.arange(int(y) - reach, int(y) + reach + 1)
        columns = np.arange(int(x) - reach, int(x) + reach + 1)
        if not self.wrap[1]:
            rows = rows[(rows >= 0) & (rows < self.height)]
        if not self.wrap[0]:
            columns = columns[(columns >= 0) & (columns < self.width)]
        if rows.size == 0 or columns.size == 0:
            return
        dy, dx = np.meshgrid(rows - y, columns - x, indexing="ij")
        cosine, sine = np.cos(angle), np.sin(angle)
        along = (dx * cosine + dy * sine) / half_length
        across = (dy * cosine - dx * sine) / half_breadth + bend * (along * along - 0.4)

        hairs = max(6, int(breadth * 0.8))
        coarse, fine = _smooth_noise(rng, 256, max(4, hairs // 3)), _smooth_noise(rng, 256, hairs)
        lane = np.clip((across + 1) * 127.5, 0, 255).astype(np.int32)
        bristle = 0.45 * coarse[lane] + 0.55 * fine[lane]
        wave = _smooth_noise(rng, 256, 7)[np.clip((along + 1) * 127.5, 0, 255).astype(np.int32)]
        start = -1 + 0.22 * coarse[lane]
        end = 1 - dryness * fine[lane] - 0.12 * coarse[lane]
        side = 1 - 0.12 * wave
        inside = np.minimum(np.minimum(along - start, end - along) * half_length, (side - np.abs(across)) * half_breadth)
        # Hairs that run dry leave gaps before the end of the stroke.
        gaps = np.clip((along - (1 - 1.6 * dryness)) / max(1.6 * dryness, 1e-3), 0, 1) * 1.1
        inside = np.where(bristle < gaps * 0.75, -1, inside)
        cover = np.clip(inside + 0.5, 0, 1)[..., None]
        edge = np.clip(inside / max(1.5, breadth * 0.07), 0, 1)
        colour = np.asarray(paint(bristle, edge) if callable(paint) else paint, np.float32)
        index = np.ix_(rows % self.height, columns % self.width)
        self.image[index] = self.image[index] * (1 - cover) + colour * cover

    def scatter(self, count, make):
        """Calls make(x, y) at evenly spread places, in a random order."""
        columns = max(1, int(round(np.sqrt(count * self.width / self.height))))
        lines = max(1, int(np.ceil(count / columns)))
        for place in self.rng.permutation(columns * lines):
            x = (place % columns + self.rng.random()) * self.width / columns
            y = (place // columns + self.rng.random()) * self.height / lines
            make(x, y)
