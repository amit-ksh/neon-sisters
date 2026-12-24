# Gestures

## 1. Decision
Three shapes. We may use four, but each extra shape adds confusion with the others and one more thing to teach.

| Action | Gesture | Rule | Mouse/keyboard |
|---|---|---|---|
| **Aim** | any shape, landmark 9 | always on while a hand is tracked | mouse |
| **Attack** | closed fist | starts after 50 ms of fist, repeats while held | left button |
| **Guard** | open palm | on after 60 ms, held | right button |
| **Special / ultimate** | victory ✌ | must be shown 250 ms, fires once, then needs another shape first | Space |
| **Menu confirm** | hover + closed fist | hold 0.7 s while a ring fills. The hand must have been open for 150 ms on this screen first | click or hold the left button, or Enter |

Any other shape only aims.

### Why these three
They are far apart in finger count: 0, 5 and 2. In our own test they were **never** mistaken for each other (section 2). Open = safe, closed = attack is one idea, and matches the "shield up means you can't shoot" trade of arcade cover shooters [R12].

### Finger gun: rejected
| | Closed fist | Finger gun (thumb drop) |
|---|---|---|
| Aim stability | landmark 9 barely moves | the finger points at the camera, so its landmarks are foreshortened and jump |
| Trigger | big shape change | a few pixels of thumb travel, and the maker of a finger-gun Duck Hunt names noise, false positives and lighting as the hardest part [R5] |
| Auto-fire | hold | repeated flicks, tiring |

The finger gun is more charming, but a missed trigger at a booth reads as "broken".

## 2. We read the fingers ourselves
MediaPipe finds the hand and its 21 points very well [R1]. Its ready-made **gesture names** are another matter: its model card tests front views of single hands [R2], and strangers hold their hands sideways, tilted and from behind. We measured this on 368 photos of real hands (Google's rock-paper-scissors sample, [M1]), shrunk to the size a hand has 1.4 m from the camera, after an open palm had been shown first. Counted are the pictures in which the hand was tracked:

| Who names the shape | Fist right | Palm right | ✌ right | One of the three taken for another |
|---|---|---|---|---|
| MediaPipe's gesture model (score ≥ 0.55) | 6 % | 13 % | 19 % | 0 % |
| **Our finger rule** | **99.8 %** | **100 %** | **96 %** | **0.1 %** |

The tracker still loses a closing hand in 5 % of the pictures, so 95 % of all fist pictures are read as a fist. The debounce below bridges such gaps.

**The finger rule.** A finger is *stretched* when its tip is more than **1.1 ×** as far from the wrist as its middle joint, measured in 3D (x, y and z). Curled fingers measure 0.6–0.9, stretched ones 1.25–1.45, so 1.1 sits in a wide gap.
- **Fist:** index and middle finger curled, and at most one of the other two stretched.
- **Palm:** all four fingers stretched.
- **✌:** index and middle stretched, the other two curled. Strict on purpose: a wrong special is the most expensive mistake.
- The thumb is ignored. A "thumbs up" is a fist with the thumb outside, which is how many people make one.
- Only when the fingers give no answer does the model's own name count, if it is one of the three and scores at least 0.55.

**Tracker settings:** all three MediaPipe confidences are **0.3** (default 0.5). With 0.5 the tracker loses 24 % of hands when they close to a fist, with 0.3 only 5 %. On test photos of faces, animals and objects 0.3 found no phantom hands [M1]. It looks for up to **4** hands: with 2, two other people's hands would lock the player out, because MediaPipe stops searching once it has its number.

**Losing and finding a hand:** with standard settings a fist was *found* in only 38 % of photos, but once a hand is tracked it is easy to *keep*. So every "show your hand" picture shows an **open** hand.

## 3. Signal chain
```
camera 15–30 fps → tracker (MediaPipe) → UDP → Gestures (GestureClient)
  → HandTracks           follows every hand from packet to packet
  → PrimaryHandSelector  which hand is the player's
  → HandGeometry         reads the fingers
  → GestureStabilizer    debounce
  → GestureActionMapper  press and hold
  → ActiveZone, AimSmoother, AimFollower   aim
  → Router               the only thing gameplay sees
```
Everything between Gestures and Router lives in one Godot-free class, `HandPipeline`, so recordings can be played through it in unit tests.

### Debounce
| Setting | Value | Reason |
|---|---|---|
| Attack on / off | 50 ms / 120 ms | off is slower so one bad frame does not stop auto-fire |
| Guard on / off | 60 ms / 150 ms | guard must feel instant; a flicker must not drop it |
| ✌ on / off | 60 ms / 120 ms | |
| Special fires after | 250 ms of ✌, from the first to the last packet that really shows it | the most expensive misfire, so the longest hold |
| Special re-arms after | another shape for 150 ms (0.27 s for a shape the game does not use, because the off-time of ✌ comes first) | one ✌ fires once, also when the hand is lost in between |
| Hand lost after | 250 ms without a packet that contains it | |
| Menu hold | 0.7 s, starts after 150 ms on the target | gaze-dwell guidance uses 150–250 ms onset plus 650–850 ms [R6]; a filling circle as on Kinect [R9] |

Exact rules, all in packet time, never frame counts:
1. A new shape takes over after its on-time **and** at least 2 packets. The old shape ends at that same moment, so attack and guard are never active together.
2. The off-time counts from the last packet that showed the current shape, whatever came after it, and also needs 2 packets. So flickering shapes cannot hold a trigger down, and one bad packet cannot drop it.
3. The packet clock never runs backwards: a restarted tracker begins at 0 again.
4. When the hand is lost, all of these timers start again.

### Aim
- One Euro filter: min cutoff 1.0 Hz, beta 2.0 on normalised coordinates, tuned with the authors' procedure [R7]; the speed itself is smoothed at the authors' 1.0 Hz. Aim from a steady joint instead of a fingertip [R8]. A still hand shakes by 0.3 camera pixels [M1], about 3 px on screen.
- AimFollower: exponential easing at rate 30/s toward the last filtered point, so the crosshair moves on every frame. Adds about 33 ms. When a hand is picked up, the crosshair starts at the hand.
- **Aim assist** (gameplay side): hit radius is enemy radius + 0.45 m for Tansy; Oda's ring already covers it. The crosshair never moves by itself.
- There is no "freeze the aim while the fist closes": landmark 9 hardly moves then, and the attack repeats anyway.

### Active zone: the part of the picture that maps to the screen
- Its size follows the hand's size, so the arm always travels about 44 × 28 cm: **width 3.5 × and height 3.0 × hand size**, limited to 0.17–0.62 and 0.14–0.53 of the picture. For a hand of 0.08 that is 0.28 × 0.24.
- **Hand size** = the larger of wrist to landmark 9 and 1.4 × landmark 5 to 17, in picture heights. The second one keeps the size right when the forearm points at the camera. A hand 1.4 m from the camera measures 0.08. With the feet on the 1.5 m mark the hand is a little nearer, so players measure 0.08–0.10 and our tests with 0.08 are on the safe side.
- Calibration (section 5) centres it on the hand. Before that it sits in the middle.
- **It follows the player.** When the hand goes more than 15 % of the zone's size past an edge, the zone is dragged along, like a mouse mat that slides. Shifting feet or a bad calibration fix themselves.
- **A hand gets 0.5 s to settle after it came up** or was missing for more than 0.15 s, because it usually comes from below. The zone does not move in that time. If the hand then is somewhere the zone does not reach (the player changed hands, or moved), the zone is centred on it, but only in the direction in which it did not reach: a player holds the other hand at the same height.
- **An arm that sinks leaves the zone where it was.** When a hand is lowered, leaves the picture or is replaced by another one, its last drag is undone, back to the last pause of 0.5 s. And while somebody else has the aim, the player's own zone is remembered. So the aim fits at once after a rest. If the hand is found again about where it was lost (at most 15 % of the zone's size away), the tracker had only missed it, and nothing is undone.

### Which hand is the player's
**Following hands.** Every hand gets a short track (place, speed, size, last seen), kept for 0.5 s after the hand is gone. New packets are matched to the tracks so that the sum of the *square roots* of the distances is smallest, with 0.1 s of motion prediction. (With plain distances, a hand that sweeps past could change places with the player's.) A hand more than 0.25 of the picture height away, or less than 60 % as big or more than 1/0.6 × as big as a packet ago, is another hand. After a gap of more than 0.1 s the limit is 80 %, because somebody else's hand may be there instead. So the aim stays on the player when two hands cross, swap order or drop out.
A hand that was held still when it got lost, and is seen there again within 5 s, gets its track back: the tracker had only missed it, so it did not come up in between. The player's own hand is the exception. Once it was gone for 0.5 s, it comes up when it is seen again.

**A lowered arm** has its fingers more than 100° from straight up, and is up again below 90°, so a hand that is held level does not change back and forth. If wrist to middle knuckle looks shorter than 70 % of the hand's size, the forearm points at the camera; then the tilt says nothing and the hand counts as up. An arm must look lowered, or raised, for 0.15 s before that changes; a hand that is new in the picture counts as what it looks like at once. Of a gap between two packets only 0.1 s counts, so one odd packet after a gap changes nothing.
A lowered arm reads as an open palm whatever its fingers do: **resting guards**, exactly as if the hand was gone. It never attacks, confirms a menu, fires the special or calibrates. The player still counts as present, but not forever: once the hand with the aim has not been up for 5 s, a hanging arm counts as no hand at all. An arm that the tracker does not see for 0.5 s is no hand either until it comes up again, because lowered arms never become the player's. So the visit ends when somebody stops playing and stays there, or leaves a bystander's arm in the picture.

**Before calibration**
- While attract waits for a player, a raised open palm (BOOTH.md section 1) comes before all other hands. Otherwise hands that are up come before lowered ones, then the largest wins.
- A hand with the better claim, or one that is 1.4 × bigger, takes over after 0.3 s.

**After calibration**
- Hands smaller than 60 % of the player's are ignored: they belong to people further back. The player's size is remembered as it is now, not as it was at calibration. Lowered arms never become the player's.
- **Calibration makes the hand that has the aim the player's**, every time. So when a parent raises the first palm and the child plays the tutorial, the child is the player. (If the child's hand is smaller than 60 % of the parent's, it is ignored at first. Then the visit ends after 5 s, and the child starts an own one.) One hand is never calibrated: one that only fills in and was up before the player's went down, like a drink in the other hand. The calibration from before stays then.
- **"Where the player plays"** below means: at most one zone width (44 cm) to the side of the middle of the player's zone. The height does not matter, because a hand that comes up is seen at the lower edge of the picture first.
- **"Came up since"** below means: after the player's hand was up last, or at most 0.8 s before, because people raise the new hand before they lower the old one. Where the hand came up does not matter, only where it is now.
- The player's hand is gone: for 0.1 s nothing happens, because the tracker misses single pictures and may see something else in them. Then a hand of at least 80 % of the size takes over if it came up since and is where the player plays, or if no other hand was there. All others wait for 0.5 s, because they may be anybody's. For the first 1.5 s only hands count that are at most 1.5 zone widths (65 cm) to the side of the middle of the player's zone, which is wide enough for the player's own other hand. After that a hand anywhere counts. Of several hands, one that came up since and is where the player plays comes first, then the largest.
- **The player's own hand gets the aim back** 0.3 s after it came up again, whoever has it now. If the tracker had only missed it, it has been up for longer than that and has the aim at once.
- **Some hands only fill in** until the player's is back, and then give way after 0.3 s: a hand that was already up while the player's was (a drink in the other hand, a neighbour), or that is up somewhere else, gives way to one that came up since and is where the player plays, whatever their sizes. Otherwise a hand smaller than 80 % of the player's gives way to one of the player's size.
- **A new hand becomes the player's** as soon as the old one has been out of the picture for 0.5 s, if it has the player's size, came up since and is where the player plays: it is the same hand after a rest, or the other one. In all other cases that takes 5 s: when the player's hand has not been up for that long, whoever has the aim is the player. (So a neighbour who plays on for more than 5 s while the player rests keeps the aim until that hand goes down.)
- **Changing hands with the old one still in the picture:** once the followed arm is lowered, a hand that is up takes over after 0.3 s.
- The 0.3 s count for every hand on its own, and packets in which a hand is missed do not break them.
- A hand with its fingers up keeps the aim wherever it is. Children hold their hand low, and the parent next to them points at the screen.
- Left and right hands are treated the same, so left-handed players need no setting.

### Mouse
The mouse takes over after 12 px of travel or a click, for 2 s; small bumps of the table do not count. Staff keys never take over.

## 4. Fatigue
Research on mid-air pointing finds a bent arm between shoulder and waist height is the least tiring [R3, R4]; hover-to-select adds fatigue [R10].
- Calibration centres the active zone on where the hand is comfortable, not on the picture.
- The arm travels 44 × 28 cm at most, so the elbow stays bent.
- Holding a fist auto-fires; nobody has to pump their hand.
- Two rail moves (3 s each) allow a rest. Total play is at most 95 s.
- Menus need one hold each.

## 5. Calibration
1. **The raised palm that starts a visit** (BOOTH.md section 1) is the first calibration: centre and size are taken from it.
2. The tutorial shows a hand outline. When a hand is steady for 0.8 s (moving less than 0.03 of the picture), its centre and size replace the first ones. Not if it only fills in for the player's (section 3): then the first ones stay.
3. The zone is centred on that point, shifted down by 0.02, and kept inside the picture with 0.04 spare.
4. If nobody is steady within 5 s, the last seen hand is used, or the first calibration stays. Calibration can never block a player.

## 6. Hand lost
| Time without a hand | What happens in Tutorial, Select, Intro and Play |
|---|---|
| 0–0.25 s | nothing changes |
| 0.25–1 s | attack stops, **guard is raised for free**, crosshair fades |
| 1–5 s | everything pauses, "show your open hand" picture with a 5-to-1 ring |
| 5 s | back to the attract screen |

A returning hand resumes after a 0.5 s grace. For somebody who plays with the mouse, the first 19 s without any mouse or key use do not count as gone: the game pauses after 20 s and goes back to attract after 24 s. A hand that passes by in these 19 s changes nothing about that. One that passes by later counts like any other hand: it ends the pause and starts the 5 s again. Results, initials and leaderboard are **not** paused: people lower their arm there (BOOTH.md section 5).

**Tracker trouble is not a missing player.** When no packets arrive at all for 1 s, the fight pauses and the 5 s countdown stands still for up to 20 s while the tracker restarts. The mouse works at once.

## 7. Delay
| Part | Time |
|---|---|
| camera frame | 17–33 ms |
| MediaPipe on this laptop's CPU | 29 ms (95 % under 50 ms) [M1] |
| debounce | 67 ms (2–3 packets) |
| aim follower | 33 ms |
| picture on the screen | 10–20 ms |
| **Together** | **about 160–180 ms**, goal ≤ 250 ms |

## 8. Lighting and background: booth checklist
- Light from the front or above, never a window or bright screen behind the player.
- Floor mark for the feet **1.5 m** from the camera.
- Webcam at chest to chin height, so **below** the screen. If it has to sit on top, tilt it down about 20°. Check with F1: a raised hand is near the middle of the picture.
- Plain backdrop about 1 m behind the player; it keeps other hands out of the picture.
- Below 12 packets/s for 3 s the F1 overlay shows "LOW LIGHT / LOW FPS" for staff.
- Gloves and long sleeves over the hand reduce tracking; the mouse is on the table as the fallback.

## 9. Test with real players
The photos above are real hands, but nobody has played yet. Ten minutes with three people who do not know the game are worth more than any table here:
1. Start the game with `-- --no-sidecar`, then `gesture\run_gesture.ps1 --record hands.jsonl`, so only one tracker uses the webcam, and let each person play from the floor mark. It stores hand points only, no pictures. `replay.py` plays the file back.
2. Can each of them pick the sister they want and hit an enemy without help?
3. Film hand and screen at 240 fps with a phone: closing the fist to the first shot should take at most 250 ms.

What to turn if something is off: `HandGeometry.StretchedRatio` (shapes), `GestureStabilizer` times (misfires or lag), `ActiveZone` factors (arm travel), `HandPipeline.AimBeta` (jitter or lag).
