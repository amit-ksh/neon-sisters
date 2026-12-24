"""Paints the sheet of drawn effects: 8 by 8 cells, one effect a row (or two of four drawings).
The channels are not a picture but orders for fx_flipbook.gdshader: R tone of the paint, G where the hot core colour goes,
B where the ink line is, A the shape. So one drawing serves in every colour."""
import cv2
import numpy as np

CELL = 256
FINE = 512
HALF = FINE / 2
Y, X = np.mgrid[0:FINE, 0:FINE]
X, Y = (X + 0.5 - HALF) / HALF, (Y + 0.5 - HALF) / HALF
RADIUS = np.hypot(X, Y)
ANGLE = np.arctan2(Y, X)


def noise(rng, sigma, size=FINE):
    field = cv2.GaussianBlur(rng.normal(0, 1, (size, size)).astype(np.float32), (0, 0), sigma)
    return field / field.std()


def around(rng, knots, angle=ANGLE):
    """Soft noise round the circle, -1 to 1."""
    values = rng.uniform(-1, 1, knots)
    at = (angle + np.pi) / (2 * np.pi) * knots
    low = np.floor(at).astype(int) % knots
    way = at - np.floor(at)
    way = way * way * (3 - 2 * way)
    return values[low] * (1 - way) + values[(low + 1) % knots] * way


def lanes(rng, value, count):
    """The hairs of a brush: a value for each lane across it, 0 to 1."""
    heights = rng.random(count + 2)
    at = np.clip(value, 0, 1) * count
    low = np.floor(at).astype(int)
    return heights[low] * (1 - (at - low)) + heights[low + 1] * (at - low)


def blob(rng, x, y, radius, rough=0.18, knots=9):
    """A splat: a disc with an uneven rim."""
    dx, dy = X - x, Y - y
    return np.hypot(dx, dy) < radius * (1 + rough * around(rng, knots, np.arctan2(dy, dx)))


def drops(rng, count, near, far, size, fall=0.0):
    shape = np.zeros_like(X, bool)
    for number in range(count):
        way = 2 * np.pi * (number + rng.uniform(-0.3, 0.3)) / count
        away = rng.uniform(near, far)
        shape |= blob(rng, np.cos(way) * away, np.sin(way) * away + fall, size * rng.uniform(0.5, 1.3), 0.2, 5)
    return shape


def star(points, outer, inner, turn=0.0, rng=None, rough=0.0):
    """A star with sharp points."""
    corners = []
    for number in range(points * 2):
        reach = outer if number % 2 == 0 else inner
        if rng is not None:
            reach *= 1 + rng.uniform(-rough, rough)
        way = np.pi * number / points + turn
        corners.append((np.cos(way) * reach, np.sin(way) * reach))
    return polygon(corners)


def polygon(corners):
    mask = np.zeros((FINE, FINE), np.uint8)
    cv2.fillPoly(mask, [np.round((np.asarray(corners) + 1) * HALF * 16).astype(np.int32)], 1, cv2.LINE_8, 4)
    return mask.astype(bool)


def dash(x0, y0, x1, y1, start, end):
    """A tapered stroke."""
    way = np.array([x1 - x0, y1 - y0]) / (np.hypot(x1 - x0, y1 - y0) + 1e-9)
    side = np.array([-way[1], way[0]])
    return polygon([(x0 + side[0] * start, y0 + side[1] * start), (x1 + side[0] * end, y1 + side[1] * end), (x1 - side[0] * end, y1 - side[1] * end), (x0 - side[0] * start, y0 - side[1] * start)])


def finish(rng, shape, core, line=7.0, tone=None):
    """Adds bristles and the ink line, and scales the drawing to its cell."""
    shape = shape.astype(np.uint8)
    # Nothing may touch the neighbours.
    shape[(np.abs(X) > 0.97) | (np.abs(Y) > 0.97)] = 0
    inside = cv2.distanceTransform(np.pad(shape, 1), cv2.DIST_L2, 5)[1:-1, 1:-1]
    pen = line * (1 + 0.45 * np.clip(noise(rng, 26), -1.5, 1.5))
    ink = (inside < pen) & (shape > 0)
    if tone is None:
        streaks = cv2.GaussianBlur(rng.normal(0, 1, (FINE, FINE)).astype(np.float32), (0, 0), sigmaX=26, sigmaY=2.2)
        turned = cv2.warpAffine(streaks, cv2.getRotationMatrix2D((HALF, HALF), rng.uniform(20, 70), 1.5), (FINE, FINE), borderMode=cv2.BORDER_REFLECT)
        tone = 0.5 + 0.2 * np.clip(turned / turned.std(), -2, 2)
    layers = np.dstack([tone, (core & (shape > 0) & ~ink).astype(np.float32), ink.astype(np.float32), shape.astype(np.float32)]).astype(np.float32)
    small = cv2.resize(layers, (CELL, CELL), interpolation=cv2.INTER_AREA)
    # Colour orders of the shape reach a little over its rim, so the edge does not get a wrong colour.
    cover = np.maximum(small[..., 3:], 1e-3)
    for channel in (1, 2):
        small[..., channel] = np.where(small[..., 3] > 0.004, small[..., channel] / cover[..., 0], 1 if channel == 2 else 0)
    return np.clip(small, 0, 1)


def spark(rng, frame):
    if frame == 0:
        shape, core = star(4, 0.62, 0.17, 0.25), star(4, 0.42, 0.12, 0.25)
    elif frame == 1:
        shape = star(4, 0.95, 0.2, 0.25) | star(4, 0.5, 0.14, 0.25 + np.pi / 4)
        core = star(4, 0.66, 0.13, 0.25)
    elif frame == 2:
        shape, core = star(4, 0.95, 0.15, 0.32) & (RADIUS > 0.3), star(4, 0.8, 0.07, 0.32)
    else:
        shape, core = star(4, 0.96, 0.10, 0.36) & (RADIUS > 0.6), np.zeros_like(X, bool)
    return finish(rng, shape, core, 6)


def splat(rng, frame):
    size = (0.3, 0.46, 0.36, 0.2)[frame]
    shape = blob(rng, 0, 0, size, 0.35, 11) | drops(rng, 9, size * 1.15, size * 1.9 + 0.12 * frame, 0.075, 0.03 * frame * frame)
    return finish(rng, shape, blob(rng, -0.06, -0.08, size * 0.5, 0.3), 6)


def burst(rng, frame):
    if frame < 3:
        size = (0.45, 0.88, 0.92)[frame]
        shape = star(9, size, size * 0.62, rng.uniform(0, 1), rng, 0.13) | blob(rng, 0, 0, size * 0.7)
        core = star(8, size * (0.85, 0.72, 0.48)[frame], size * (0.55, 0.42, 0.26)[frame], 0.3, rng, 0.15)
    else:
        way = (frame - 3) / 4
        shape = blob(rng, 0, 0.04 * frame, 0.74 - 0.28 * way, 0.34, 13)
        shape &= noise(rng, 30) > -1.6 + 2.1 * way
        shape |= drops(rng, 13, 0.62, 0.8 + 0.12 * way, 0.09 - 0.045 * way, 0.10 * way)
        # Jam drips.
        for _ in range(3):
            x = rng.uniform(-0.4, 0.4)
            shape |= dash(x, 0.2, x + 0.01, 0.55 + 0.35 * way * rng.random(), 0.05, 0.028 * (1.2 - way))
        core = blob(rng, 0, 0, 0.3 * (1 - way), 0.4) if way < 0.6 else np.zeros_like(X, bool)
    return finish(rng, shape, core, 7)


def smoke(rng, frame):
    way = frame / 7
    shape = np.zeros_like(X, bool)
    lit = np.zeros_like(X, bool)
    places = np.random.default_rng(77)
    for number in range(7):
        turn = 2 * np.pi * number / 7 + places.uniform(-0.3, 0.3)
        away = 0.12 + 0.42 * np.sqrt(way) * places.uniform(0.7, 1.2)
        size = (0.2 + 0.18 * np.sin(np.pi * min(1, way * 1.1 + 0.18))) * places.uniform(0.8, 1.2)
        x, y = np.cos(turn) * away, np.sin(turn) * away * 0.85 - 0.12 * way
        shape |= blob(rng, x, y, size, 0.1)
        lit |= blob(rng, x - 0.06, y - 0.08, size * 0.6, 0.15)
    if way > 0.4:
        shape &= noise(rng, 34) > -2.4 + 3.6 * (way - 0.4) / 0.6
    return finish(rng, shape, lit & (noise(rng, 20) > -0.4), 7)


def ring(rng, frame):
    way = frame / 7
    middle = 0.24 + 0.58 * np.sqrt(way)
    thick = 0.25 * (1 - 0.5 * way)
    # The same brush in all eight, or the ring would flicker.
    brush = np.random.default_rng(76)
    offset = (RADIUS * (1 + 0.03 * around(brush, 5)) - middle) / thick + 0.5
    hairs = lanes(brush, offset, 8)
    dry = -0.1 + 0.62 * way + 0.4 * around(brush, 7) * (0.4 + way)
    shape = (offset > 0) & (offset < 1) & (hairs > dry)
    return finish(rng, shape, (offset > 0.3) & (offset < 0.62), 3.4 - 1.2 * way)


def splash(rng, frame):
    way = frame / 7
    shape = np.zeros_like(X, bool)
    core = np.zeros_like(X, bool)
    places = np.random.default_rng(78)
    for number in range(9):
        lean = -1 + 2 * number / 8
        reach = (0.55 + 0.35 * places.random()) * np.sin(np.pi * min(1, 0.25 + way * 0.85))
        tip = (lean * (0.35 + 0.5 * way) + 0.05 * way * np.sin(number * 5), 0.45 + 0.16 * way * np.sin(number * 2.4) - reach * 1.35 * (1 - 0.35 * abs(lean)) + 0.35 * way * way)
        if way < 0.75:
            shape |= dash(lean * 0.3, 0.5, *tip, 0.12 * (1 - way * 0.8), 0.035)
        shape |= blob(rng, *tip, 0.085 * (1.1 - 0.6 * way), 0.2, 6)
        core |= dash(lean * 0.25, 0.45, tip[0] * 0.85, tip[1] * 0.7 + 0.1, 0.05 * (1 - way), 0.01)
    shape |= blob(rng, 0, 0.48, 0.42 * (1 - 0.6 * way), 0.3) & (Y < 0.75)
    core |= blob(rng, 0, 0.4, 0.26 * max(0, 1 - 1.6 * way), 0.3)
    return finish(rng, shape, core, 6)


def firework(rng, frame):
    way = frame / 7
    shape = np.zeros_like(X, bool)
    core = np.zeros_like(X, bool)
    places = np.random.default_rng(79)
    outer = 0.3 + 0.6 * np.sqrt(way)
    inner = max(0.0, way * 1.25 - 0.18) * 0.85
    for number in range(15):
        turn = 2 * np.pi * number / 15 + places.uniform(-0.08, 0.08)
        reach = outer * places.uniform(0.8, 1.04)
        sag = 0.12 * way * way
        cosine, sine = np.cos(turn), np.sin(turn)
        if inner < reach - 0.05 and frame < 7:
            shape |= dash(cosine * inner, sine * inner + sag * 0.4, cosine * reach, sine * reach + sag, 0.012, 0.036 * (1.2 - 0.6 * way))
        shape |= blob(rng, cosine * reach, sine * reach + sag, 0.052 * (1.15 - 0.55 * way), 0.2, 5)
        core |= blob(rng, cosine * reach, sine * reach + sag, 0.03, 0.2, 5)
    if frame < 2:
        shape |= star(7, 0.42, 0.24, 0.2)
        core |= star(7, 0.32, 0.18, 0.2)
    return finish(rng, shape, core, 3)


def scribble(rng, frame):
    """The danger ring: somebody went round it twice and a half with a brush pen."""
    shape = np.zeros((FINE, FINE), np.uint8)
    turns = np.linspace(0, 2 * np.pi * 2.6, 420)
    start = rng.uniform(0, 6.28)
    wobble = np.interp(turns, np.linspace(0, turns[-1], 24), rng.uniform(-0.045, 0.045, 24))
    path = [((np.cos(turn + start) * (0.84 + bend) + 1) * HALF, (np.sin(turn + start) * (0.84 + bend * 0.8) + 1) * HALF) for turn, bend in zip(turns, wobble)]
    for number, (x, y) in enumerate(path):
        press = 0.7 + 0.45 * np.sin(number * 0.021 + frame) + 0.2 * np.sin(number * 0.09)
        cv2.circle(shape, (int(x), int(y)), max(3, int(8.5 * press)), 1, -1)
    return finish(rng, shape > 0, np.zeros_like(X, bool), 0.5)


def arc(rng, frame):
    """The guard: one sweep of a broad brush, open at the bottom. It stays up for seconds, so all its drawings
    have the same brush: ends that jump would flash."""
    turn = np.arctan2(X, -Y) / np.radians(118 + 1.2 * np.sin(frame * 2.1))
    offset = (RADIUS * (1 + 0.02 * around(rng, 6)) - 0.68) / 0.23
    hairs = lanes(np.random.default_rng(29), offset, 13)
    dry = 0.10 + 0.75 * np.clip(np.abs(turn) - 0.25, 0, 1) ** 1.3
    shape = (offset > 0) & (offset < 1) & (np.abs(turn) < 1) & (hairs > dry)
    return finish(rng, shape, (offset > 0.55) & (offset < 0.8), 2.4)


def streak(rng, frame):
    """A rivet on its way, from left to right."""
    along = (X + 0.95) / 1.9
    middle = 0.04 * np.sin(along * 5 + frame * 1.7)
    thick = 0.08 + 0.5 * np.clip(along, 0, 1) ** 1.6 * np.sqrt(np.clip((1 - along) * 9, 0, 1))
    offset = (Y - middle) / thick * 0.5 + 0.5
    hairs = lanes(rng, offset, 7)
    shape = (along > 0) & (along < 1) & (offset > 0) & (offset < 1) & (hairs > 0.85 - 1.1 * along)
    return finish(rng, shape, (np.abs(offset - 0.5) < 0.24) & (along > 0.35), 3)


def slag(rng, frame):
    """A hot lump with a tail of flames."""
    shape = blob(rng, 0, 0.22, 0.5, 0.12, 8)
    core = blob(rng, -0.04, 0.2, 0.3, 0.25, 7)
    for number, x in enumerate((-0.3, -0.05, 0.22)):
        tip = -0.55 - 0.3 * rng.random()
        shape |= dash(x, 0.1, x * 0.6 + rng.uniform(-0.1, 0.1), tip, 0.17, 0.01)
        core |= dash(x * 0.7, 0.1, x * 0.5, tip * 0.35, 0.08, 0.01)
    return finish(rng, shape, core, 8)


ROWS = ((spark, 4, splat, 4), (burst, 8), (smoke, 8), (ring, 8), (splash, 8), (firework, 8), (scribble, 4, arc, 4), (streak, 4, slag, 4))


def sheet(seed):
    lines = []
    for number, row in enumerate(ROWS):
        cells = []
        for effect, count in zip(row[::2], row[1::2]):
            cells += [effect(np.random.default_rng(seed + number * 100 + len(cells) + frame), frame) for frame in range(count)]
        lines.append(np.hstack(cells))
    return np.vstack(lines)
