# Technical design

## 1. Shape of the program
**The game is a pure C# simulation with a painted Godot view on top.** All rules live in Godot-free classes that take input and a time step and raise events. Godot nodes read the simulation and draw it. This gives fast xUnit tests, thousands of simulated sessions for balance, a self-playing attract mode, and exact replays.

```
gesture/hand_server.py ─UDP─▶ Gestures ─▶ Router ─▶ BattleView ─▶ Battle (pure)
gesture/replay.py      ─UDP─┘    (autoloads)          ▲   │ events
                                                      │   ▼
                                   nodes: actors, FX, HUD, AudioDirector
BotPlayer (pure) ── replaces Router input in attract mode and in balance tests
```

## 2. Input
### Existing, extended
- `Gestures` (GestureClient): unchanged protocol, up to 4 hands per packet. New: `--no-sidecar` and `--port` switches. Every datagram is checked by itself, so rubbish never hides a good packet; a packet without a `hands` list or a time `t` is rubbish too.
- `Router` (InputRouter): keeps `AimPoint`, `ShootPressed`, `ShieldHeld`, `SpecialPressed`. New members:

| Member | Meaning |
|---|---|
| `bool ShootHeld` | fist or left button held |
| `Vector2 AimNormalized` | 0..1 across the visible area |
| `bool PlayerPresent` | a hand is tracked, or the mouse/keyboard was used within 19 s (so the pause comes after 20 s, attract after 24 s) |
| `double SecondsSincePresence` | for the lost-hand timer; stands still while the tracker is down |
| `bool TrackerDown` | the hand is in charge but no packet has arrived for 1 s |
| `bool ConfirmHeld` | `ShootHeld` or the `confirm` action |
| `HandReading Reading` | position, size and shape of the player's hand; for calibration and the attract trigger only |
| `GestureKind CurrentGesture`, `InputSource Source`, `ActiveZone Zone`, `int SelectedHand` | for the overlay and hints |
| `void ApplyCalibration(ActiveZone zone, float handSize)`, `void ResetCalibration()` | set the aim zone and the size filter |
| `bool LooksForPalm` | set while attract waits for a raised palm |

Gameplay and menus read **only** `Router`. Staff keys are read by `StaffKeys`, which is not gameplay.

### Pure input classes
`scripts/gestures/`: `HandPipeline` (runs all of the following, one packet or frame at a time), `HandTracks`, `PrimaryHandSelector`, `HandGeometry` (size, tilt, finger reading), `GestureStabilizer`, `GestureActionMapper`, `ActiveZone`, `ZoneFollower`, `AimSmoother`, `AimFollower`, `PacketClock`, `CalibrationTracker`, `PalmRaiseDetector`, `RestartPolicy`, `PacketRate`, `SenderLock`. `gesture/poses.json` holds the synthetic hands that both the Python tools and the C# tests use.
`scripts/core/`: `InputArbiter` (hand or mouse, and how long the player has been gone), `MouseActivity`, `LaunchOptions`. Rules and numbers: GESTURES.md.

### Keeping the tracker alive
- `hand_server.py` ends by itself when the camera gives no picture for 2 s (10 s for the first one, because some webcams start slowly; exit code 3) or cannot be opened (exit code 2).
- The game listens to one tracker at a time. Another one is heard after 1 s of silence, because mixing two clocks would tear every timer apart.
- `GestureClient` starts it (unless packets already arrive from one that was started by hand) and starts it again after 1 s, then 3 s, 10 s and from then on every 30 s, without a limit. 30 s of healthy running resets the pauses. It also restarts its own tracker if that runs but sends nothing for 5 s (30 s after a start, because loading takes time).
- One warning in the log when the tracker is lost, not one per try.

## 3. Simulation (`scripts/gameplay/`, pure, `System.Numerics`)
| Class | Job |
|---|---|
| `Tuning` (+ `EnemyStats`, `SisterStats`) | every number from the GDD, in one place |
| `Battle` | owns everything below; `Step(dt, in BattleInput)`; fixed arrays, no allocation per step |
| `Enemy`, `Projectile` | pooled state objects |
| `EnemyBrain` | move → telegraph → attack → recover, per kind |
| `AttackDirector` | limits simultaneous telegraphs and hit spacing, mercy and pride |
| `WaveScript` | the 95 s timeline as data |
| `Foreman` | boss phases |
| `Weapon` | timing of a repeating attack |
| `Vitals`, `Guard`, `Clapper`, `ScoreKeeper` | player state |
| `BattleEventBuffer` | what happened this step: shot, hit, kill, telegraph, hurt, blocked, phase, end |
| `BotPlayer` | plays with aim error, reaction delay and guard rate (profiles in GDD section 11) |

`BattleInput`: aim ray (origin, direction), attack held, guard held, special pressed. The simulation runs at a fixed 60 steps/s (`FixedStepper`, at most 5 steps per frame; longer hitches are dropped, not caught up). World axes match Godot: camera stop at the origin looking along −Z, enemies at negative Z, "distance" = −Z.

**One press, one step.** `SpecialPressed` lasts one drawn frame, but on a 144 Hz screen more than half of the frames run no simulation step. `StepInput` (pure) keeps a press until exactly one step has used it, so a press is never lost and never counted twice.

Hit test: ray against spheres. Tansy: the nearest enemy whose centre is within radius + assist of the ray. Oda: every enemy whose centre is within ring radius + its own radius of the ray.

Hit-stop and slow motion are a time scale chosen by `BattleView`, applied to the step, never to input or UI.

### Camera and stage
- Camera at each stop: 2.2 m high, pitched 4° down, vertical field of view 50°, looking along −Z.
- The sister stands at (−1.6, 0, −2.9), seen from behind, from the thighs up. She fills roughly 10–24 % of the width and the lower 35 % of the height. Lane 1 ends just right of her, so she never hides an enemy at the front line.
- An enemy's feet at the front line are at 81 % of the screen height; the HUD keeps below 90 % and above 20 %.

## 4. Flow (`scripts/core/`)
`GameFlow` (pure state machine: Attract, Tutorial, Select, Intro, Play, Results, Initials, Leaderboard; input is time plus `FlowInput`) driven by `GameRoot` (node), which shows and hides screens. `HoldToConfirm` (pure) is used by every menu. `SessionLog` (pure: today's board, rank, tally, best three), `SessionStore` (file, path injected), `InitialsEntry` (pure).

## 5. Scene tree
```
Main (GameRoot)                      scenes/game/Main.tscn
├─ World (Node3D)
│  ├─ StreetSet   (3 beats, built by StreetBuilder)
│  ├─ BattleView  (enemies, shots, sister, FX pools)
│  ├─ SelectStage (two sisters on plinths)
│  └─ CameraRig → Camera3D
├─ PrintLayer (CanvasLayer 1) → PrintFinish (ColorRect)
├─ UiLayer    (CanvasLayer 5) → Attract, Tutorial, Select, Hud, Results, Initials, Leaderboard, LostHand
├─ TopLayer   (CanvasLayer 10) → Crosshair, DebugOverlay, Fade
├─ AudioDirector
└─ StaffKeys
```
`Main.tscn` holds the skeleton with unique names; repeated content is built in C#.

## 6. Visual building blocks (`scripts/fx/`)
`MeshKit` (lathe, tapered tube, soft box, ribbon; writes smooth normals to `CUSTOM0` for the ink line and rest position from local space), `PaintMaterials` (creates and caches materials by palette role), `FlipbookPool`, `ScreenShake`, `QualityTier`.

### Files that can be swapped later
`AssetSlots.TryLoadScene("characters/tansy/tansy")` returns a dropped-in `.glb` or null, and the built model is used when it is null. The contract for models is in CHARACTERS.md. Audio works the same way through `AudioDirector`.

**Godot must import a new file before the game can load it.** Without that, every new `.png`, `.wav`, `.ogg`, `.glb` or `.ttf` gives "No loader found for resource". So:
- `--headless --path . --import` runs after every generator, first in the standing checks, and at the start of `run_booth.ps1`;
- the `.import` files are committed, the `.godot/` folder is not.

## 7. Command line (after `--`)
| Switch | Use |
|---|---|
| `--no-sidecar` | do not start the hand tracker or open the camera (tests, captures) |
| `--port N` | other UDP port |
| `--goto=select|play|boss|results|leaderboard` | start in a state |
| `--sister=tansy|oda` | with `--goto=play` |
| `--bot=weak|average|strong` | the bot plays (GDD section 11) |
| `--seed=N` | fixed randomness |
| `--state-log=PATH` | one JSON line per 0.1 s and per event, for test probes |
| `--bench=SECONDS` | print frame-time percentiles and quit |
| `--calm` | no flashes or shake |
| `--quality=high|low` | force a tier |
| `--data-dir=PATH` | other folder for the score file (tests) |

The tracker has its own: `--camera N`, `--preview`, `--fake`, `--seconds N`, `--port N`, `--record FILE`.

## 8. Folders
```
scripts/core      GameRoot, GameFlow, InputRouter, StaffKeys, LaunchOptions, StateLogger, Session*
scripts/gestures  tracking input (pure + GestureClient)
scripts/gameplay  pure simulation + BattleView and actor views
scripts/fx        MeshKit, materials, flipbooks, shake, quality
scripts/ui        screens and widgets
scripts/audio     AudioDirector, BarkTable, BarkPicker
assets/…          see ASSETS.md
tools/art, tools/audio   Python generators (.gdignore), run by hand, output is committed
tools/inspect.ps1        Rider's code inspections from the command line
gesture/replay.py        plays tests/fixtures/*.jsonl over UDP
tests/fixtures           hand recordings
```
Namespaces: `NeonSisters.Core`, `.Gestures`, `.Gameplay`, `.Fx`, `.UI`, `.Audio`.

## 9. Working in JetBrains Rider
The project is developed in Rider. `NeonSisters.sln` opens without setup; `Properties/launchSettings.json` puts these into its Run menu: Game, Game without camera, Editor, fake hand, and two hand replays. `.editorconfig` holds the shared style, and `tools/inspect.ps1` runs the same inspections as the IDE, so "clean in Rider" can be checked by a script.

## 10. Performance budget (1080p, RTX 2050)
CPU: simulation ≤ 1 ms, total ≤ 6 ms. GPU ≤ 12 ms: scene 6, print finish 3, glow 1, UI 1. Draw calls ≤ 600. No allocation in steady play. Materials are shared; static street pieces are merged per material [A6].
The graphics card is required: a bare frame takes 28 ms on the laptop's Intel graphics. Godot picks the RTX 2050 by itself.

## 11. Failure behaviour
| Failure | Result |
|---|---|
| no camera / no Python / port busy | mouse works, attract shows the mouse hint, one warning in the log |
| tracker dies or the camera is unplugged | fight pauses up to 20 s, tracker restarts (section 2); mouse works at once |
| garbage packets | ignored |
| score file unreadable | set aside, start empty |
| missing sound or model | silent or built model, one log line |
