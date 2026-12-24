"""Plays a hand recording to the game over UDP, so gestures can be tested without a camera.

A recording is a text file with one packet per line, exactly as the tracker sends them
({"t": ms, "hands": [...]}); hand_server.py --record writes such files. Every other line is sent as it is,
right after the line before it, to test how the game copes with rubbish.

Usage: python replay.py FILE.jsonl [--port 4242] [--speed 1.0] [--every 1] [--loop] [--delay 0]
"""
from __future__ import annotations

import argparse
import json
import socket
import sys
import time
from pathlib import Path


def time_of(line: bytes) -> float:
    """Milliseconds of a good packet. Raises an exception for rubbish."""
    packet = json.loads(line)
    for hand in packet["hands"]:
        if not all(isinstance(point, list) for point in hand.get("lm", [])):
            raise TypeError("points must be lists")
    return float(packet["t"])


def load(path: Path, every: int) -> list[tuple[float, bytes]]:
    """Returns (seconds since the first packet, line). every=2 turns 30 packets per second into 15."""
    packets: list[tuple[float, bytes]] = []
    first, now, count = None, 0.0, 0
    for line in path.read_bytes().splitlines():
        if not line.strip():
            continue
        try:
            milliseconds = time_of(line)
        except (ValueError, KeyError, TypeError, AttributeError):
            packets.append((now, line))
            continue
        first = milliseconds if first is None else first
        now = max(now, (milliseconds - first) / 1000)
        if count % every == 0:
            packets.append((now, line))
        count += 1
    return packets


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("file", type=Path)
    parser.add_argument("--host", default="127.0.0.1")
    parser.add_argument("--port", type=int, default=4242)
    parser.add_argument("--speed", type=float, default=1.0)
    parser.add_argument("--every", type=int, default=1, help="play only every Nth packet, like a slower camera")
    parser.add_argument("--delay", type=float, default=0.0, help="seconds to wait before the first packet")
    parser.add_argument("--loop", action="store_true")
    args = parser.parse_args()
    if args.speed <= 0 or args.every < 1:
        parser.error("--speed must be positive and --every at least 1")

    packets = load(args.file, args.every)
    if not packets:
        print("nothing to play", file=sys.stderr)
        return 1

    time.sleep(args.delay)
    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as sock:
        while True:
            start = time.monotonic()
            for seconds, line in packets:
                wait = seconds / args.speed - (time.monotonic() - start)
                if wait > 0:
                    time.sleep(wait)
                sock.sendto(line, (args.host, args.port))
            if not args.loop:
                break
    print(f"played {len(packets)} packets from {args.file.name}", flush=True)
    return 0


if __name__ == "__main__":
    sys.exit(main())
