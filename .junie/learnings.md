# Learnings (read before every task; add a rule whenever review or verification catches a bug)

Each rule: the rule, why, and where it was learned.

- **InputMap events use `"device": -1` and `physical_keycode`; double-check key codes against Godot's `Key` enum** (Tab = 4194306, Backspace = 4194308, Enter = 4194309, F1 = 4194332). Why: device 0 only matches the first controller, and a wrong code silently binds the wrong key. (Pulse Ronin step 1)
- **A top-down `Camera3D` pitch is negative** (`rotation_degrees.x < 0`). Verify `camera.GlobalPosition.Y > 0`. Why: +55 put the camera under the floor. (Pulse Ronin step 1)
- **A state machine must never overwrite a stronger result with a weaker one within the same frame** (e.g. Completed > Failed > PhaseCompleted > Progress > None). Why: events got lost when two inputs arrived in one frame. (Pulse Ronin step 2)
- **Filter key echo events (`InputEventKey.Echo`)**. Why: OS key repeat sends extra presses while a key is held.
- **Never name a namespace like a Godot class or one of our types** (`NeonSisters.Input` would hide `Godot.Input` from every script). Why: CS0234/CS0118 compile errors far from the cause. (Pulse Ronin step 2)
- **In headless runs, `ERROR: Parameter "m" is null ... mesh_get_surface_count` comes from the dummy renderer and is harmless.** Every other ERROR is real.
- **Python sidecar: install only `mediapipe`** (it brings `opencv-contrib-python`). Installing `opencv-python` as well breaks `cv2`, because both share one folder. (project setup)
- **Hand coordinates are already in selfie (mirrored) space** because the sidecar flips the camera frame. Don't mirror again in Godot (`InputRouter.MirrorX` stays false). (project setup)
- **Aim from landmark 9 (middle-finger knuckle), not the index fingertip.** Why: the fingertip jumps when the hand closes into a fist to shoot. (project setup)
