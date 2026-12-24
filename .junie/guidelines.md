# Project guidelines for AI agents

## Context
- Game: **Neon Sisters** (working title), a gesture-controlled shooter for a hackathon booth. Painterly stylised 3D look.
- Characters, setting, names and dialogue are ORIGINAL. Never copy or imitate existing IP (no Arcane / League of Legends names, designs, signature weapons or catchphrases). Voices are newly designed, not imitations of real actors.
- Engine: **Godot 4.3 .NET, C# only**. Never use GDScript or Godot 3 APIs (`KinematicBody`, `yield`, `onready var`, string-based `connect`).
- IDE: **JetBrains Rider** (part of the hackathon). Keep `NeonSisters.sln` clean in Rider: its inspections are part of "done", and everything a person may want to start has a profile in `Properties/launchSettings.json`, which Rider shows in its Run menu.
- Input: gameplay reads aim/shoot/shield/special ONLY from the `Router` autoload (`scripts/core/InputRouter.cs`). Mouse/keyboard must keep working in every build.
- Hand tracking: `gesture/hand_server.py` (Python, MediaPipe) sends UDP packets to `Gestures` (`scripts/gestures/GestureClient.cs`). See the protocol in that file's docstring.

## Code rules
- One public type per file, file name = type name.
- `namespace NeonSisters.<Folder>` (Core, Gestures, Gameplay, UI, Fx, Audio). A namespace must NEVER share a name with a type in this project or in Godot (Input, Node, Time, OS, Engine, Camera...). Autoload node names (Gestures, Router) are not types, so they are fine.
- Godot node classes are `public partial class X : Node...`.
- Pure logic (math, parsing, scoring, state machines) must not reference Godot types, and must be unit tested in `tests/NeonSisters.Tests` (add each pure file to its csproj explicitly).
- No per-frame allocations in `_Process`/`_PhysicsProcess` hot paths (no LINQ, no `new List`). Debug-only UI is exempt.
- No magic numbers: `[Export]` properties for designer tuning, or named `const`s.
- `GetNode<T>("%UniqueName")` (scene unique names), no long `../../` paths.
- Use C# events or `[Signal]`s; don't poll other nodes for changes.
- Nullable reference types are on; keep the build at 0 warnings.

## Scenes and assets
- Edit `.tscn` files carefully and keep node names consistent with the docs. If a step needs manual editor work, list it in your summary.
- Placeholder art until real assets arrive: primitive meshes/ColorRects with the palette from `docs/ART_STYLE.md`.
- Large binaries (models, audio, images, fonts, .task models) go through Git LFS (see `.gitattributes`).

## Tests that catch real bugs
- Rules about who is in charge (hands, mouse, tracker): test the way there **and** back, with single packets missing, in both orders, and with movements instead of jumps. Four review rounds found their worst bugs here.
- Test a number from both sides, close to it (for a limit of 0.3 s: 0.25 and 0.35), with time steps fine enough to see the difference.
- Test a chain of classes as a whole as well (`HandRun` plays packets through the complete hand input).

## Before finishing any task
- `dotnet build NeonSisters.sln` → 0 warnings, 0 errors. `dotnet test` → all green.
- `pwsh tools/inspect.ps1` → 0 findings (Rider's inspections from the command line; run `dotnet tool restore` once per machine). Shared style lives in `.editorconfig`. Silence a rule there only with a reason, never to hide a real problem.
- Headless smoke run: `& "C:\Godot_v4.3-stable_mono_win64\Godot_v4.3-stable_mono_win64_console.exe" --headless --path . --quit-after 120` → no real errors (see learnings.md for the one harmless error).
- Gesture features without a webcam: start the game **without its own tracker first** (`-- --no-sidecar`, or the profile "Game (mouse only, no camera)"), then run `gesture\run_gesture.ps1 --fake` (synthetic hand circling, fist every 3 s) or `gesture\replay.py` with a recording. The game listens to one sender at a time.
- Summarise changed files, how to verify in-game (gestures and keys), and manual steps. Add new lessons to `.junie/learnings.md`.
- Don't edit design docs in `docs/` unless asked; put design gaps in `docs/PROGRESS.md` under "Open questions".
