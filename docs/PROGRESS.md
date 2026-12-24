# Progress

| Step | Status | Commit | Notes |
|---|---|---|---|
| 0. Project setup | ✅ Done | 16c66ce | Godot 4.3 C#, gesture sidecar (MediaPipe 1.5.0, Python 3.13), Router/Gestures autoloads, 34 tests |
| A. Design docs | ✅ Done | (see git log) | Research, 10 design docs, hand photo measurements. A fresh reviewer found 32 points (2 blockers), all fixed |
| 1. Solid hand input | ✅ Done | (see git log) | Own finger rule on the 21 points, hand tracks, aim zone, restarts, recordings with replay tool, Rider inspections as a check. 423 tests. Five rounds of fresh code review, each with proofs; all findings fixed except the two rare ones under "Known issues" |
| 2. Battle core | ✅ Done | (see git log) | Pure `Battle` at 60 steps/s with both basic attacks, clatterpails, score, combo, vitals and clock; simple shapes and HUD. 499 tests. One round of fresh review: 10 points fixed, the pips glyph is left for step 13, enemies that stop at the same spot for step 5 (lanes) |
| 3. Game flow and select | ✅ Done | (see git log) | Pure `GameFlow`, `ScreenConfirm`, `PalmRaiseDetector`, `SisterPicker`; attract, select, intro, results, lost-hand screen, staff keys F9/F10/F11. 621 tests. Fresh review with proofs: 5 major and 7 minor points, all fixed; fresh verification passed every criterion |
| 4. Guard, Clapper, powers | ✅ Done | (see git log) | `Guard`, `Clapper`, slag that is shot down or sent back, Jar Party, Big Toll, Fireworks, Midnight, jam jars and great toll; guard ring, powers and HUD as simple pictures. 685 tests. Fresh review with proofs: 1 major and 7 minor points, all fixed; fresh verification passed both criteria |

## Assumptions
(simplest option that fits the GDD, chosen without asking)
- "60–120 s sessions" means time in the fight. A whole visit with tutorial and results is about 2.5 minutes.
- Tansy, the gunner, is the older sister. The brief does not say; it takes us further away from Arcane.
- The canal glows like molten bronze; chemical green stays a small accent (carboys, signs).
- The tracker looks for 4 hands instead of 2, so spectators cannot lock the player out.
- The booth runs the project folder with the Godot program, not an exported game.
- The score board shows today only; older sessions stay in the file.
- JetBrains Rider is the IDE of the project; its inspections are part of "done".
- Step 1 replaced a few public members nobody used outside the input code: the exported tuning numbers of `InputRouter` (now constants with tests in `HandPipeline` and `InputArbiter`), and `HandUpdated`, `HandLost`, `PrimaryHand`, `HasHand`, `SidecarStarted`, `LogPacketRate` of `GestureClient` (now `FrameReceived`, `Frame`, `OwnTrackerRunning`, `PacketsPerSecond`).
- An arm that hangs down guards, whatever its fingers do, and never attacks, confirms, fires the special or calibrates. The player still counts as present, for up to 5 s without a raised hand.
- The player counts as present while a hand is seen **or** the mouse was used within 19 s, whoever is in charge. So after staff touched the mouse, it can take up to 19 s longer until the game notices that a hand player has left.
- `PacketParserTests.ExtraHandsAreSkipped` feeds five hands instead of three, because the game now accepts four. What it asserts is unchanged.
- Step 2: a press up to 0.25 s before the weapon is ready still counts (GESTURES has no number for it). An open palm forgets it: open is safe. After a hit the sister cannot be hurt again for 0.9 s. A swing without an enemy under it lands 9 m away.
- Step 3: a click counts only after the button was left alone for 0.5 s on the new screen (BOOTH says this for the hand only). A palm that was raised since the attract screen began may start a visit even while an older palm is still up. During a pause the 5 s run until the player has been back for 0.5 s in one piece. A mouse player who chooses nobody and touches nothing for 20 s has left: the rule for a missing player comes before the rule that picks a sister. Enter or a click without a mouse movement confirms the sister who is marked at that moment. On screens without a crosshair the hold ring fills below the text.
- Step 4: the kill that reaches a combo tier is paid with the new multiplier. A perfect guard pays with the multiplier but does not raise the combo. The guard is asked before the short time without hurt. While an ultimate runs, the victory sign does nothing except wobble the meter. The jars of the Jar Party land after 0.35 s + 0.07 s each and take the next enemy if theirs has fallen. Powers in an empty street are spent and do nothing. Explosions and powers do full damage through armour; the Big Toll cracks it first. Midnight slows enemies, warnings and slag alike. Slag that the Big Toll blows away pays nothing. A machine that is stunned while the Big Toll throws it back slides on. Slag whose thrower has fallen flies back to where it was thrown.

## Changes to the design docs after Phase A
Only to fix proven gaps or contradictions.
- **Step 1, second look by the design reviewer (10 points):** rules for changing hands and for a new hand to settle (GESTURES 3); a flash limit that counts for large screens (ART_STYLE 6); the webcam goes below the screen (BOOTH 11); sizes for hitting, rests of the Foreman and what counts as a hit on him (GDD 6 and 7); who is picked when select times out, ties on the board, idle mouse (BOOTH 1 and 7); `--bot` takes a profile name; painted logo, hand icons and tutorial pictures now belong to step 13; hand figures say what they were counted on (RESEARCH M1).
- **Step 1, code review:** who holds the aim is described anew (GESTURES 3): matching with square roots, size as part of a hand's identity, lowered arms, hands that only fill in, raised palms first while attract waits. Also: the special re-arms later after unused shapes (GESTURES 3), one tracker at a time and the 10 s for the first picture (TECH_DESIGN 2), the Foreman's rest after a cancelled slam (GDD 7), 1.4 m for a hand of 0.08 (BUILD_PLAN).
- **Step 1, third code review:** a hand is gone only after 0.1 s, and the player's own hand always gets the aim back (GESTURES 3); 80 % instead of 60 % in size after a gap; what a sinking arm dragged is undone, and the zone moves only in the direction it does not reach; what a hanging arm does; a hand that passes by does not end the visit of a mouse player (GESTURES 6).
- **Step 1, fourth and fifth code review:** "where the player plays" and "came up since" are defined once and used everywhere (GESTURES 3); height does not count for it; a hand that the tracker had only missed has not come up; a hand may come up 0.8 s before the old one goes down; a lowered arm is up again only below 90°; a hanging arm counts for 5 s only; a drink in the other hand is never calibrated (GESTURES 3 and 5).
- **Step 1, final check:** the 5 s after which a hanging arm is no hand also hold before calibration (code fixed, test added). Two sentences in GESTURES 3 said more than the rules do and are now exact: a new hand counts as what it looks like at once, and a lowered arm that was missed for 0.5 s stays gone until it comes up.

## Known issues
- **Hand input, rare:** a player steps about half a metre aside with the arm up, rests right after that, and holds a glass in the other hand. Then the glass keeps the aim until it is lowered, or until the player's hand has been up again where it played before. (GESTURES 3 measures "where the player plays" from the zone, and the zone of the step was undone with the sinking arm.)
- **Hand input, harmless:** a visitor walks away, and a bystander next to the mark holds a glass still in the picture. The glass fills in, so the visit goes on without anybody playing. It ends by itself when the session is over (at most 95 s), or when staff press F9.

## Open questions
- The names (Neon Sisters, Tansy and Oda Quill, Cinderwick, the machines) have not been checked for trademarks.
