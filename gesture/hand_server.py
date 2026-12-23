"""Webcam hand tracking sidecar for Neon Sisters.

Runs the MediaPipe Tasks GestureRecognizer and sends one JSON packet per camera frame over UDP:
{"t":ms,"hands":[{"side":"Left|Right","gesture":"Open_Palm|...|None","score":0.0-1.0,"lm":[[x,y,z] x21]}]}
Coordinates are normalised and in selfie (mirrored) space: x=0 is the left of the screen the player sees.

Usage: run_gesture.ps1 [--camera N] [--preview] [--seconds N] [--fake] [--port 4242]
"""
from __future__ import annotations

import argparse
import json
import math
import os
import socket
import sys
import time
import urllib.request
from pathlib import Path

HERE = Path(__file__).resolve().parent
MODEL_PATH = HERE / "models" / "gesture_recognizer.task"
MODEL_URL = ("https://storage.googleapis.com/mediapipe-models/gesture_recognizer/"
             "gesture_recognizer/float16/latest/gesture_recognizer.task")
HAND_CONNECTIONS = [(0, 1), (1, 2), (2, 3), (3, 4), (0, 5), (5, 6), (6, 7), (7, 8), (5, 9), (9, 10),
                    (10, 11), (11, 12), (9, 13), (13, 14), (14, 15), (15, 16), (13, 17), (17, 18),
                    (18, 19), (19, 20), (0, 17)]


def parse_args() -> argparse.Namespace:
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--camera", type=int, default=0)
    p.add_argument("--host", default="127.0.0.1")
    p.add_argument("--port", type=int, default=4242)
    p.add_argument("--preview", action="store_true", help="show the camera with the hand skeleton")
    p.add_argument("--seconds", type=float, default=0, help="exit after N seconds (0 = run forever)")
    p.add_argument("--fake", action="store_true", help="no camera: send a synthetic hand moving in a circle")
    p.add_argument("--parent-pid", type=int, default=0, help="exit when this process exits (set by Godot)")
    return p.parse_args()


def parent_alive(pid: int) -> bool:
    if pid <= 0:
        return True
    if os.name == "nt":
        import ctypes
        synchronize, wait_timeout = 0x00100000, 0x102
        handle = ctypes.windll.kernel32.OpenProcess(synchronize, False, pid)
        if not handle:
            return False
        try:
            return ctypes.windll.kernel32.WaitForSingleObject(handle, 0) == wait_timeout
        finally:
            ctypes.windll.kernel32.CloseHandle(handle)
    try:
        os.kill(pid, 0)
        return True
    except OSError:
        return False


def ensure_model() -> None:
    if not MODEL_PATH.exists():
        MODEL_PATH.parent.mkdir(parents=True, exist_ok=True)
        print(f"Downloading {MODEL_URL}", flush=True)
        urllib.request.urlretrieve(MODEL_URL, MODEL_PATH)


def fake_hands(t: float) -> list[dict]:
    cx, cy = 0.5 + 0.25 * math.cos(t), 0.5 + 0.2 * math.sin(t)
    lm = [[round(cx + 0.03 * math.cos(i), 4), round(cy + 0.03 * math.sin(i), 4), 0.0] for i in range(21)]
    gesture = "Closed_Fist" if int(t) % 3 == 0 else "Open_Palm"
    return [{"side": "Right", "gesture": gesture, "score": 0.95, "lm": lm}]


def main() -> int:
    args = parse_args()
    sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    target = (args.host, args.port)
    frames = 0

    cap = recognizer = None
    cv2 = mp = None
    if not args.fake:
        import cv2  # noqa: F811
        import mediapipe as mp  # noqa: F811
        from mediapipe.tasks import python as mp_python
        from mediapipe.tasks.python import vision

        ensure_model()
        backend = cv2.CAP_DSHOW if os.name == "nt" else cv2.CAP_ANY
        cap = cv2.VideoCapture(args.camera, backend)
        if not cap.isOpened():
            cap = cv2.VideoCapture(args.camera)
        if not cap.isOpened():
            print(f"ERROR: cannot open camera {args.camera}. Try --camera 1 or --fake.", file=sys.stderr, flush=True)
            return 2
        cap.set(cv2.CAP_PROP_FRAME_WIDTH, 640)
        cap.set(cv2.CAP_PROP_FRAME_HEIGHT, 480)
        options = vision.GestureRecognizerOptions(
            base_options=mp_python.BaseOptions(model_asset_path=str(MODEL_PATH)),
            running_mode=vision.RunningMode.VIDEO,
            num_hands=2,
            min_hand_detection_confidence=0.5,
            min_hand_presence_confidence=0.5,
            min_tracking_confidence=0.5)
        recognizer = vision.GestureRecognizer.create_from_options(options)

    # Start the clock after camera/model setup (loading takes a few seconds).
    start = time.monotonic()
    last_parent_check = last_status = start
    print(f"Sending hand packets to udp://{args.host}:{args.port} ({'fake' if args.fake else f'camera {args.camera}'})",
          flush=True)
    try:
        while True:
            now = time.monotonic()
            if args.seconds and now - start >= args.seconds:
                break
            if now - last_parent_check >= 1.0:
                last_parent_check = now
                if not parent_alive(args.parent_pid):
                    break

            t_ms = int((now - start) * 1000)
            if args.fake:
                hands = fake_hands(now - start)
                time.sleep(1 / 30)
            else:
                ok, frame = cap.read()
                if not ok:
                    time.sleep(0.01)
                    continue
                frame = cv2.flip(frame, 1)  # selfie view: handedness and x match what the player sees
                rgb = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
                result = recognizer.recognize_for_video(mp.Image(image_format=mp.ImageFormat.SRGB, data=rgb), t_ms)
                hands = []
                for i, landmarks in enumerate(result.hand_landmarks):
                    gesture = result.gestures[i][0] if i < len(result.gestures) and result.gestures[i] else None
                    side = result.handedness[i][0].category_name if i < len(result.handedness) else "Unknown"
                    hands.append({
                        "side": side,
                        "gesture": gesture.category_name if gesture and gesture.category_name else "None",
                        "score": round(gesture.score, 3) if gesture else 0.0,
                        "lm": [[round(p.x, 4), round(p.y, 4), round(p.z, 4)] for p in landmarks],
                    })
                if args.preview:
                    h, w = frame.shape[:2]
                    for hand in hands:
                        pts = [(int(x * w), int(y * h)) for x, y, _ in hand["lm"]]
                        for a, b in HAND_CONNECTIONS:
                            cv2.line(frame, pts[a], pts[b], (240, 230, 46), 2)
                        for pt in pts:
                            cv2.circle(frame, pt, 4, (216, 79, 255), -1)
                        cv2.putText(frame, f'{hand["side"]} {hand["gesture"]} {hand["score"]:.2f}', (pts[0][0], pts[0][1] + 24),
                                    cv2.FONT_HERSHEY_SIMPLEX, 0.6, (255, 255, 255), 2)
                    cv2.imshow("Neon Sisters - hand tracking (Esc to close)", frame)
                    if cv2.waitKey(1) == 27:
                        break

            sock.sendto(json.dumps({"t": t_ms, "hands": hands}, separators=(",", ":")).encode(), target)
            frames += 1
            if now - last_status >= 2.0:
                summary = ", ".join(f'{h["side"]}:{h["gesture"]}' for h in hands) or "no hands"
                print(f"{frames / (now - last_status):.0f} fps | {summary}", flush=True)
                frames, last_status = 0, now
    except KeyboardInterrupt:
        pass
    finally:
        if recognizer is not None:
            recognizer.close()
        if cap is not None:
            cap.release()
        if args.preview and cv2 is not None:
            cv2.destroyAllWindows()
        sock.close()
    return 0


if __name__ == "__main__":
    sys.exit(main())
