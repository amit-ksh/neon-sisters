"""Checks a film of the game against the flash limit in docs/ART_STYLE.md section 6 (after WCAG 2.3.1).

A flash is a change of brightness by 10 % of full white or more, and back (or a change to alarm red and back). At most
three of them in any second may cover 1.5 % of the picture or more. Make the film with fixed 60 steps a second:
  godot --path . --resolution 640x360 --fixed-fps 60 --write-movie film.avi --quit-after 2400 -- --no-sidecar --goto=boss --bot=strong
  gesture\\.venv\\Scripts\\python.exe tools\\flash_check.py film.avi
Without a film it tests itself.

The picture is softened first, by half the radius of the smallest disc that counts. So a body that moves, bright in
front and dark behind, is no flash, while a disc of 1.5 % that lights up still is one.
A ring that grows is one flash and not many: its edge goes on to the places beside it, and none of them lights up
twice. Flashes at places apart from each other, or again at the same place, all count.
"""
import sys

import cv2
import numpy as np

WIDTH, HEIGHT = 160, 90
STEP = 0.1
AREA = 0.015
ALLOWED = 3
SOFT = 0.5 * float(np.sqrt(AREA * WIDTH * HEIGHT / np.pi))
TOGETHER_SECONDS = 0.05
TRAVEL_SECONDS = 0.15
NEAR = np.ones((9, 9), np.uint8)


def luminance(frame):
    colour = (cv2.resize(frame, (WIDTH, HEIGHT), interpolation=cv2.INTER_AREA)[..., ::-1] / 255.0).astype(np.float32)
    linear = np.where(colour <= 0.04045, colour / 12.92, ((colour + 0.055) / 1.055) ** 2.4)
    linear = cv2.GaussianBlur(linear, (0, 0), SOFT)
    return linear @ np.array([0.2126, 0.7152, 0.0722], np.float32), linear


def redness(linear):
    """1 where the picture is alarm red, 0 elsewhere."""
    total = linear.sum(axis=2) + 1e-6
    return ((linear[..., 0] / total > 0.8) & (linear[..., 0] > 0.25)).astype(np.float32)


class Turns:
    """Follows every pixel and says where a change and its way back are complete: one flash."""

    def __init__(self, first, step):
        self.low, self.high, self.step = first.copy(), first.copy(), step
        self.way = np.zeros(first.shape, np.int8)
        self.is_open = np.zeros(first.shape, bool)
        self.since = np.zeros(first.shape, np.int32)

    def feed(self, value, rate=60):
        self.low, self.high = np.minimum(self.low, value), np.maximum(self.high, value)
        up = (value - self.low >= self.step) & (self.way != 1)
        down = (self.high - value >= self.step) & (self.way != -1)
        turned = up | down
        self.since += 1
        # Half a flash more than a second ago is only a slow change.
        self.is_open &= self.since <= rate
        back = turned & self.is_open
        self.is_open = np.where(turned, ~self.is_open, self.is_open)
        self.since[turned] = 0
        # Turned: the search for the next turn starts from here.
        self.low[down], self.high[down], self.way[down] = value[down], value[down], -1
        self.low[up], self.high[up], self.way[up] = value[up], value[up], 1
        self.high = np.where(self.way == -1, np.minimum(self.high, np.maximum(value, self.low)), self.high)
        self.low = np.where(self.way == 1, np.maximum(self.low, np.minimum(value, self.high)), self.low)
        return back


def frames_of(path):
    film = cv2.VideoCapture(path)
    while True:
        there, frame = film.read()
        if not there:
            return
        yield frame


def check(path):
    return judge(path, frames_of(path), cv2.VideoCapture(path).get(cv2.CAP_PROP_FPS))


def judge(name, frames, rate):
    last = None
    events, areas, pixel_marks, worst_pixels = [], [], [], 0.0
    number = 0
    for frame in frames:
        light, linear = luminance(frame)
        red = redness(linear)
        if last is None:
            last = np.full((HEIGHT, WIDTH), -10 ** 6)
            turns, reds = Turns(light, STEP), Turns(red, 0.5)
            marks = np.zeros((HEIGHT, WIDTH), np.int32)
        back = turns.feed(light, rate) | reds.feed(red, rate)
        areas.append(back)
        pixel_marks.append(back)
        marks += back
        if len(pixel_marks) > rate:
            marks -= pixel_marks.pop(0)
        worst_pixels = max(worst_pixels, float((marks > ALLOWED).mean()))
        window = max(1, round(TOGETHER_SECONDS * rate))
        place = np.logical_or.reduce(areas[-window:])
        together = place.mean()
        areas = areas[-window:]
        if together >= AREA and (not events or number - events[-1][0] > window):
            events.append((number, together, place))
        elif events and together >= AREA:
            events[-1] = (number, max(together, events[-1][1]), place | events[-1][2]) if number - events[-1][0] <= 1 else events[-1]
        number += 1
    events = one_for_each(events, rate)
    worst, at = 0, 0
    for index, (frame, _) in enumerate(events):
        count = sum(1 for other, _ in events[index:] if other - frame < rate)
        if count > worst:
            worst, at = count, frame
    passed = worst <= ALLOWED and worst_pixels < AREA
    print(f"{name}: {number} frames at {rate:.0f}. Most flashes in one second: {worst} (at frames {' '.join(str(f) for f, _ in events if at <= f < at + rate)}). "
          f"Largest area that flashes more than {ALLOWED} times a second: {100 * worst_pixels:.2f} %. {'PASS' if passed else 'FAIL'}")
    return passed


def one_for_each(events, rate):
    """Leaves out the events in which an edge only travels on."""
    counted, travel, last = [], None, None
    for number, share, place in events:
        if travel is not None and number - last <= TRAVEL_SECONDS * rate:
            beside = cv2.dilate(travel.astype(np.uint8), NEAR) > 0
            again = (place & travel).sum() / place.sum()
            apart = (place & ~beside & ~widened(place, beside)).mean()
            if again < 0.25 and apart < AREA / 3:
                travel, last = travel | place, number
                continue
        counted.append((number, share))
        travel, last = place.copy(), number
    return counted


def widened(place, beside):
    """The connected pieces of a place that touch what is beside the last one."""
    _, pieces = cv2.connectedComponents(place.astype(np.uint8))
    return np.isin(pieces, np.setdiff1d(np.unique(pieces[beside & place]), [0]))


def self_test():
    """Films of which we know what they are."""
    def film(draw):
        for number in range(180):
            picture = np.full((360, 640, 3), 40, np.uint8)
            draw(picture, number / 60)
            yield picture

    def disc(share, per_second, colour=(225, 225, 225)):
        radius = int(np.sqrt(share * 640 * 360 / np.pi))

        def draw(picture, time):
            if (time * per_second) % 1 < 0.5:
                cv2.circle(picture, (320, 180), radius, colour, -1)
        return draw

    def walker(picture, time):
        x = 320 + int(120 * np.sin(time * 5))
        for stripe in range(8):
            cv2.rectangle(picture, (x + stripe * 9, 120), (x + stripe * 9 + 4, 260), (200, 200, 200), -1)

    def shaker(picture, time):
        x = 320 + 4 * (int(time * 12) % 2)
        cv2.circle(picture, (x, 200), 70, (190, 200, 210), -1)

    def rings(per_second):
        def draw(picture, time):
            age = (time * per_second) % 1 / per_second
            if age < 0.3:
                cv2.circle(picture, (320, 180), 20 + int(500 * age), (225, 225, 225), 22)
        return draw

    def places(picture, time):
        number = int(time * 5)
        if time * 5 % 1 < 0.5:
            cv2.circle(picture, (90 + 115 * (number % 5), 100 + 150 * (number % 2)), 40, (225, 225, 225), -1)

    return all([
        judge("two growing rings a second", film(rings(2)), 60),
        judge("four growing rings a second", film(rings(4)), 60) is False,
        judge("five flashes a second, each at another place", film(places), 60) is False,
        judge("four white flashes a second, 2 %", film(disc(0.02, 4)), 60) is False,
        judge("four red flashes a second, 2 %", film(disc(0.02, 4, (40, 45, 255))), 60) is False,
        judge("two flashes a second, 20 %", film(disc(0.2, 2)), 60),
        judge("eight sparks a second, 0.3 %", film(disc(0.003, 8)), 60),
        judge("a striped body that walks", film(walker), 60),
        judge("a body that shakes a little", film(shaker), 60)])


if __name__ == "__main__":
    if len(sys.argv) == 1:
        good = self_test()
        print("SELF-TEST", "PASS" if good else "FAIL")
        sys.exit(0 if good else 1)
    sys.exit(0 if all([check(path) for path in sys.argv[1:]]) else 1)
