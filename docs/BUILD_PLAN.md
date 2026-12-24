# Build plan

One step per task, in order. Each step must also pass the **standing checks**:
1. `Godot --headless --path . --import`, so new files can be loaded.
2. `dotnet build NeonSisters.sln` with 0 warnings and `dotnet test` green. New pure files are added to the test project.
3. `pwsh tools/inspect.ps1`: 0 findings from Rider's inspections.
4. A 300-frame headless run without real errors.
5. Mouse and keyboard still work, and nothing breaks without a camera.

**If time runs out, cut in this order:** sculpted-model slots, the Kuwahara pass, props of the third street. Never cut: hand input, the booth loop, the score list.

## Phase 1: pick a sister, shoot with your hand, see a score
### Step 1: Solid hand input
`HandPipeline` and everything in it, tracker settings and restarts, new Router members, `LaunchOptions`, `StateLogger`, realistic poses in `--fake`, `gesture/replay.py`, `--record`, fixtures.
- [x] Unit tests cover every number in GESTURES.md sections 2 and 3, including the tracker settings in `hand_server.py`. Changing one of them makes a test fail. (Menu hold belongs to step 3, aim assist to step 2.)
- [x] All fixtures run through `HandPipeline` in unit tests at 15 and 30 fps, with a hand as big as at 1.4 m (0.08).
- [x] Two hands: swapped order in every packet, one packet without the player's hand, and one hand sweeping past the other never move the aim to the wrong hand (test and replay).
- [x] The player changes hands (60 cm apart): the aim is back within 1 s (test).
- [x] `replay.py` plays the fixtures over UDP and the state log shows the expected actions for each.
- [x] Garbage between good packets changes nothing. No packets for 1 s sets `TrackerDown`; the tracker ends when the camera stops.
- [x] `--no-sidecar` starts no Python process.
- Junie prompt: "Do step 1 of docs/BUILD_PLAN.md following docs/GESTURES.md and TECH_DESIGN.md section 2."

### Step 2: Battle core
Pure `Battle` with both sisters' basic attacks, clatterpails, score, combo, vitals, session clock; `BattleView` with simple shapes; crosshair in cream and ink instead of pink and cyan.
- [x] Tests: 8 shots/s, 0.80 s swing, Oda's close and far damage, ring hits several enemies, combo tiers and reset, damage and invulnerability, safety net before 60 s, end at 0 pips after it, aim assist.
- [x] 20 presses give exactly 20 presses in the simulation at 30, 60 and 144 fps (`StepInput`).
- [x] 10 simulated minutes allocate nothing per step after warm-up (test).
- [x] With the mouse and with a replayed hand, clatterpails die and the score on screen rises.
- Junie prompt: "Do step 2 of docs/BUILD_PLAN.md: the pure Battle core and a simple view."

### Step 3: Game flow and sister select
`GameFlow`, `HoldToConfirm`, `PalmRaiseDetector`, first calibration, select screen, intro, results with score, lost-hand and tracker-down handling, staff keys F9, F10, F11.
- [x] Tests: every transition, time limit and missing-hand rule in BOOTH.md section 1 (attract may skip straight to select for now).
- [x] A fist held since the last shot never confirms anything on later screens (test and replay).
- [x] The last player's resting palm does not start a new visit; a newly raised one does (test).
- [x] Select: a hand resting in the middle chooses nobody and does not flicker (test).
- [x] Replay: choose left, then in a second run right; the correct sister plays.
- [x] Hand gone: fight pauses at 1 s, attract at 5 s; on the results screen nothing is lost. F9 resets from every state.
- [x] **Playable:** attract → select → fight → score → attract with only a hand, and with only a mouse.
- Junie prompt: "Do step 3 of docs/BUILD_PLAN.md: game flow, select and results."

## Phase 2: the whole fight
### Step 4: Guard, Clapper, specials, ultimates
- [x] Tests for guard charges, break and return, perfect guard and reflection, Clapper gains, special at 50, ultimate at 100, finale fill, all four powers, jam jars and great toll.
- [x] Each power has a visible effect, and the HUD shows pips, guard charges and Clapper.
- Junie prompt: "Do step 4 of docs/BUILD_PLAN.md: guard, Clapper and powers."

### Step 5: The Night Shift and the 95 s script
Lamplugger with lobbed slag, carboy, boilerback, `AttackDirector`, `WaveScript`, rail moves.
- [x] Tests: never more telegraphs or closer hits than GDD section 7 allows; every attack has its full telegraph; slag can be shot down; carboy chain; armour rules; nothing attacks before 6 s; the spawn table is followed; the combo timer stands still on the rail.
- [x] Mercy and pride change the gaps as written.
- [x] A bot run with `--state-log` shows beats 1, rail, 2, rail, 3 at the right times.
- Junie prompt: "Do step 5 of docs/BUILD_PLAN.md: enemy roster, attack director and wave script."

### Step 6: The Foreman and balance
- [x] Tests for phases, lean-in, knuckle break, door armour, victory, time up.
- [x] 300 simulated sessions per sister and bot profile meet the targets in GDD section 11. No session ends before 60 s.
- [x] **Playable:** complete session with an ending of each kind.
- Junie prompt: "Do step 6 of docs/BUILD_PLAN.md: the boss and the balance simulation."

## Phase 3: the booth loop
### Step 7: Attract, calibration, wordless tutorial
- [x] Attract plays a bot session behind the logo and changes sister every 25 s. Without a tracker the mouse hint shows.
- [x] Tutorial finishes in at most 15 s by hand, by mouse, and when the player does nothing; it contains no sentences.
- [x] Calibration tests: steady hand accepted after 0.8 s, zone limits, last seen hand after 5 s.
- Junie prompt: "Do step 7 of docs/BUILD_PLAN.md: attract, calibration and tutorial."

### Step 8: Initials, score list, session rules
- [x] Tests: today's top 10, ties, rank outside the top 10, new day, tally, best three, atomic save, damaged file, word filter, initials timer, initials saved when the hand is gone.
- [x] Replay enters three letters by hand; the entry is on the board after a restart.
- [x] F8 (2 s) empties the board and keeps the old file, F9 resets, Esc (1 s) quits with code 10.
- [x] Attract shows today's best three and the sister tally.
- [x] Results show rank and brag line.
- [x] **Playable:** the full booth loop, three times in a row.
- Junie prompt: "Do step 8 of docs/BUILD_PLAN.md: initials and score list."

## Phase 4: the painting
### Step 9: Paint pipeline
Texture painter, `painted`, `ink_outline`, `neon`, `paint_sky`, `print_finish`, `MeshKit`, `PaintMaterials`, `QualityTier`.
- [x] A capture of a test corner shows countable strokes, stepped light, coloured shade and an ink line. With a still camera and grain frozen, two frames are identical; with a moving camera, strokes stay on surfaces.
- [x] Both quality tiers render; 1080p GPU time of the high tier is at most 12 ms on the RTX 2050. *(Measured in step 15, after the RTX was switched on again: 280 to 289 fps in the boss fight, so a whole frame takes about 3.5 ms, 99 % within 4.1 ms.)*
- [x] Generator scripts produce the same files twice.
- Junie prompt: "Do step 9 of docs/BUILD_PLAN.md: shaders, painted textures and MeshKit."

### Step 10: Night Road
Three beats, lights, fog, sky, backdrop, camera rail.
- [x] Captures of the three beats match ART_STYLE.md section 5. At thumbnail size (320 px) a fresh reviewer names each beat from its description.
- [x] A clatterpail 20 m away differs from the street behind it by at least 20 CIEDE2000 in every beat (measured on captures).
- [x] Alarm red is used only for danger. Draw calls at most 600.
- Junie prompt: "Do step 10 of docs/BUILD_PLAN.md: the three street sets and the camera rail."

### Step 11: Sisters and machines
`SisterRig`, faces, `EnemyModels`, Foreman model, stepped poses, asset slots.
- [x] Both silhouettes can be told apart as black shapes at 200 px height. A fresh reviewer names each of the four expressions from a 150 px crop of the head.
- [x] Every animation in CHARACTERS.md except run exists in code; every enemy has walk, telegraph, attack, hurt and break-apart states.
- [x] A test `.glb` with the contract in CHARACTERS.md replaces a sister without code changes.
- [x] Nothing resembles the "never" list in CHARACTERS.md.
- [x] The contrast check of step 10 is repeated with the painted clatterpail.
- Junie prompt: "Do step 11 of docs/BUILD_PLAN.md: built characters, enemies and the boss."

### Step 12: Drawn FX and game feel
Flipbook pool, all rows of ART_STYLE.md section 6, hit-stop, shake, slow motion, `--calm`.
- [x] Each event in the table has its drawing, on the frame of the event.
- [x] No effect covers more than a quarter of the picture for over 0.15 s; full-frame drawings are at least 6 s apart and absent with `--calm`. The flash limit of ART_STYLE.md section 6 holds on recordings of both ultimates and of the boss fight (measured by a script).
- [x] **Playable:** a full session that looks painted from start to end.
- Junie prompt: "Do step 12 of docs/BUILD_PLAN.md: drawn FX and game feel."

### Step 13: Painted UI
HUD, attract with the painted logo and hand, tutorial pictures, select, results, initials, board, crosshair, lost-hand screen, low-light warning, fonts, `ui_paint`.
- [x] No text under 32 px at 1080p; logo, score, multiplier and top three at least 84 px; no text cut off at 1280×720, 1920×1080 and 1920×1200.
- [x] ✌ picture the first time the Clapper reaches 50 and in the finale.
- Junie prompt: "Do step 13 of docs/BUILD_PLAN.md: painted UI."

## Phase 5: finish
### Step 14: Sound
Synth script, `AudioDirector`, `BarkTable`, `BarkPicker`, music changes, ducking, subtitles, `ASSET_TODO.md`.
- [x] Every file in AUDIO.md exists as a placeholder and is played by its event; a test checks that the bark table has 30 lines per sister and matches the files.
- [x] No sound peaks above −1 dBFS; music loops close without a jump; dropping in an `.ogg` or `.mp3` with the same name replaces the placeholder after an import (tested).
- [x] M mutes. The other sister's answer follows on the results screen.
- [x] ASSET_TODO.md lists every human asset with prompt, settings and path.
- Junie prompt: "Do step 14 of docs/BUILD_PLAN.md: audio and ASSET_TODO."

### Step 15: Booth hardening
Performance pass, automatic quality tier, `run_booth.ps1`, long-run test.
- [x] `--bench=60` at 1080p in the boss fight: average at least 60 fps and 99th percentile frame at most 20 ms.
- [x] 30 simulated minutes of back-to-back sessions: no errors, memory growth under 50 MB, no growing node count.
- [x] Killing the tracker during play: mouse works at once, the fight waits, and the hand is back within 15 s.
- [x] `run_booth.ps1` restarts the game after a crash and stops after Esc. A copy of the folder in another place runs the same way.
- [x] **Playable:** the booth build.
- Junie prompt: "Do step 15 of docs/BUILD_PLAN.md: performance, restart logic and booth launcher."

## Human checkpoints
The order for the autonomous run is "review when everything is done". What only people can check is collected in GESTURES.md section 9 and in FINAL_REPORT.md: three strangers at the floor mark, the 240 fps delay film, the look on the real booth screen, the spare laptop. Human assets (voices, music, sculpted models) can be dropped in at any time after step 14.
