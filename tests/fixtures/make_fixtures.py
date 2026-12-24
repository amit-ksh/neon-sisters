"""Writes the hand recordings in this folder: 30 packets per second in the format of hand_server.py --record.

The hands are as big as at the floor mark, and the tracker names none of the shapes, because that is what it does with
most real hands (docs/GESTURES.md section 2). The unit tests and replay.py play the same files.

Usage: gesture\\.venv\\Scripts\\python.exe tests\\fixtures\\make_fixtures.py
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parents[1] / "gesture"))

from poses import make_hand  # noqa: E402

FPS = 30


class Recording:
    """Collects packets. Times are in seconds."""

    def __init__(self) -> None:
        self.lines: list[str] = []
        self._packet = 0

    def play(self, until: float, *hands: dict, swap: bool = False, drop: tuple[int, int] | None = None) -> "Recording":
        """Adds packets up to a time. A value given as (from, to) moves evenly. swap turns the order of the hands
        around in every other packet. drop = (hand, every) leaves that hand out of every Nth packet."""
        first, stop = self._packet, round(until * FPS)
        while self._packet < stop:
            share = (self._packet - first) / max(1, stop - first)
            shown = [make_hand(**{k: v[0] + (v[1] - v[0]) * share if isinstance(v, tuple) else v for k, v in hand.items()})
                     for index, hand in enumerate(hands)
                     if drop is None or index != drop[0] or self._packet % drop[1] != 0]
            if swap and self._packet % 2:
                shown.reverse()
            self._add(shown)
        return self

    def rubbish(self, *lines: str) -> "Recording":
        self.lines += lines
        return self

    def save(self, name: str) -> None:
        (HERE / f"{name}.jsonl").write_text("\n".join(self.lines) + "\n", encoding="utf-8", newline="\n")
        print(f"{name}: {self._packet / FPS:.1f} s, {len(self.lines)} lines")

    def _add(self, hands: list[dict]) -> None:
        packet = {"t": round(self._packet * 1000 / FPS), "hands": hands}
        self.lines.append(json.dumps(packet, separators=(",", ":")))
        self._packet += 1


def hand(shape: str, x: float | tuple[float, float] = 0.5, y: float | tuple[float, float] = 0.5, **more) -> dict:
    return {"shape": shape, "x": x, "y": y, **more}


def main() -> None:
    # Aim from left to right, hold a fist with one unclear packet in it, let go.
    (Recording()
     .play(0.5, hand("Pointing_Up", (0.42, 0.58)))
     .play(1.0, hand("Pointing_Up", 0.58))
     .play(1.8, hand("Closed_Fist", 0.58))
     .play(1.8 + 1 / FPS, hand("Three", 0.58))
     .play(2.5, hand("Closed_Fist", 0.58))
     .play(3.5, hand("Pointing_Up", 0.58))
     .save("aim_fist"))

    # Guard, with a short flicker that must not drop it; the hand is turned to the side.
    (Recording()
     .play(0.8, hand("Pointing_Up"))
     .play(1.5, hand("Open_Palm", turn=70))
     .play(1.5 + 2 / FPS, hand("Three", turn=70))
     .play(2.4, hand("Open_Palm", turn=70))
     .play(3.2, hand("Pointing_Up"))
     .save("palm"))

    # A short victory sign does nothing, a long one fires once, also when the hand is lost in the middle.
    (Recording()
     .play(0.6, hand("Pointing_Up"))
     .play(0.6 + 4 / FPS, hand("Victory"))
     .play(1.4, hand("Pointing_Up"))
     .play(2.4, hand("Victory"))
     .play(3.0)
     .play(4.0, hand("Victory"))
     .play(4.5, hand("Open_Palm"))
     .play(5.5, hand("Victory"))
     .save("victory"))

    # The hand goes away for two and a half seconds while firing, and comes back open somewhere else.
    (Recording()
     .play(1.0, hand("Closed_Fist", 0.55, 0.45))
     .play(3.5)
     .play(4.5, hand("Open_Palm", 0.45, 0.55))
     .save("hand_lost"))

    # The player fires while a spectator's hand is visible too; the tracker lists them in changing order
    # and loses the player's hand in every tenth packet.
    (Recording()
     .play(0.3, hand("Open_Palm", 0.42, size=0.08))
     .play(3.0, hand("Closed_Fist", 0.42, size=0.08), hand("Open_Palm", 0.75, 0.4, size=0.06, side="Left"),
           swap=True, drop=(0, 10))
     .save("two_hands"))

    # Somebody else's hand, just as big, sweeps past the player's fist. While they overlap the tracker sees only one.
    (Recording()
     .play(0.5, hand("Closed_Fist", 0.5))
     .play(1.0, hand("Closed_Fist", 0.5), hand("Open_Palm", (0.95, 0.56), 0.5, side="Left"), swap=True)
     .play(1.0 + 4 / FPS, hand("Open_Palm", (0.56, 0.44), 0.5, side="Left"))
     .play(1.7, hand("Closed_Fist", 0.5), hand("Open_Palm", (0.44, 0.05), 0.5, side="Left"), swap=True)
     .play(2.5, hand("Closed_Fist", 0.5))
     .save("crossing"))

    # The same, but this time the tracker sees only the player's fist while they overlap.
    (Recording()
     .play(0.5, hand("Closed_Fist", 0.5))
     .play(1.0, hand("Open_Palm", (0.95, 0.56), 0.5, side="Left"), hand("Closed_Fist", 0.5))
     .play(1.0 + 5 / FPS, hand("Closed_Fist", 0.5))
     .play(1.75, hand("Open_Palm", (0.43, 0.05), 0.5, side="Left"), hand("Closed_Fist", 0.5))
     .play(2.5, hand("Closed_Fist", 0.5))
     .save("passing"))

    # Rubbish on the port between good packets.
    recording = Recording().play(0.5, hand("Pointing_Up", 0.45))
    for packet in range(15, 45):
        recording.rubbish("not json", "{", '{"t":' + str(packet * 33), '{"t":1,"hands":[{"lm":[1,2]}]}', '{"foo":1}')
        recording.play((packet + 1) / FPS, hand("Closed_Fist", 0.45))
    recording.play(2.0, hand("Pointing_Up", 0.45)).save("rubbish")


if __name__ == "__main__":
    main()
