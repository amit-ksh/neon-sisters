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
MediaPipe finds the hand and its 21 points very well [R1]. Its ready-made **gesture names** are another matter: its model card tests front views of single hands [R2], and strangers hold their hands sideways, tilted and from behind. We measured this on 368 photos of real hands (Google's rock-paper-scissors sample, [M1]), shrunk to the size a hand has 1.4 m from the camera, after an open palm had been shown first:

| Who names the shape | Fist right | Palm right | ✌ right | One of the three taken for another |
|---|---|---|---|---|
| MediaPipe's gesture model (score ≥ 0.55) | 6 % | 13 % | 19 % | 0 % |
| **Our finger rule** | **99.8 %** | **100 %** | **96 %** | **0.1 %** |

**The finger rule.** A finger is *stretched* when its tip is more than **1.1 ×** as far from the wrist as its middle joint, measured in 3D (x, y and z). Curled fingers measure 0.6–0.9, stretched ones 1.25–1.45, so 1.1 sits in a wide gap.
- **Fist:** index and middle finger curled, and at most one of the other two stretched.
- **Palm:** all four fingers stretched.
- **✌:** index and middle stretched, the other two curled. Strict on purpose: a wrong special is the most expensive mistake.
- The thumb is ignored. A "thumbs up" is a fist with the thumb outside, which is how many people make one.
- Only when the fingers give no answer does the model's own name count, if it is one of the three and scores at least 0.55.

**Tracker settings:** all three MediaPipe confidences are **0.3** (default 0.5). With 0.5 the tracker loses 23 % of hands when they close to a fist, with 0.3 only 4 %. On test photos of faces, animals and objects 0.3 found no phantom hands [M1]. It looks for up to **4** hands: with 2, two other people's hands would lock the player out, because MediaPipe stops searching once it has its number.

**Losing and finding a hand:** with standard settings a fist was *found* in only 38 % of photos, but once a hand is tracked it is easy to *keep*. So every "show your hand" picture shows an **open** hand.

## 3. Signal chain
```
camera 15–30 fps → tracker (MediaPipe) → UDP → Gestures (GestureClient)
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
| Special fires after | 250 ms of ✌, counted from the first packet that shows it | the most expensive misfire, so the longest hold |
| Special re-arms after | another shape for 150 ms | one ✌ fires once, also when the hand is lost in between |
| Hand lost after | 250 ms without a packet that contains it | |
| Menu hold | 0.7 s, starts after 150 ms on the target | gaze-dwell guidance uses 150–250 ms onset plus 650–850 ms [R6]; a filling circle as on Kinect [R9] |

Exact rules, all in packet time, never frame counts:
1. A new shape takes over after its on-time **and** at least 2 packets. The old shape ends at that same moment, so attack and guard are never active together.
2. The off-time counts from the last packet that showed the current shape, whatever came after it. So flickering shapes cannot hold a trigger down.
3. The packet clock never runs backwards: a restarted tracker begins at 0 again.

### Aim
- One Euro filter: min cutoff 1.0 Hz, beta 2.0 on normalised coordinates, tuned with the authors' procedure [R7]. Aim from a steady joint instead of a fingertip [R8]. A still hand shakes by 0.3 camera pixels [M1], about 3 px on screen.
- AimFollower: exponential easing at rate 30/s toward the last filtered point, so the crosshair moves on every frame. Adds about 33 ms. When a hand is picked up, the crosshair starts at the hand.
- **Aim assist** (gameplay side): hit radius is enemy radius + 0.45 m for Tansy; Oda's ring already covers it. The crosshair never moves by itself.
- There is no "freeze the aim while the fist closes": landmark 9 hardly moves then, and the attack repeats anyway.

### Active zone: the part of the picture that maps to the screen
- Its size follows the hand's size, so the arm always travels about 44 × 28 cm: **width 3.5 × and height 3.0 × hand size**, limited to 0.17–0.62 and 0.14–0.53 of the picture. At the 1.5 m floor mark that is 0.28 × 0.24.
- **Hand size** = the larger of wrist to landmark 9 and 1.4 × landmark 5 to 17, in picture heights. The second one keeps the size right when the forearm points at the camera. About 0.08 at 1.5 m.
- Calibration (section 5) centres it on the hand. Before that it sits in the middle.
- **It follows the player.** When the hand goes more than 15 % of the zone's size past an edge, the zone is dragged along, like a mouse mat that slides. Changing hands, shifting feet or a bad calibration all fix themselves.

### Which hand is the player's
- Every hand gets a short track (position, speed, last seen). New packets are matched to the tracks by the smallest total distance, with 0.1 s of motion prediction. So the aim stays on the player when two hands cross, swap order or drop out for a packet.
- Nobody tracked yet: the largest hand wins.
- The player's hand is gone: a new hand may take over at once if no other hand was there and it is at least 80 % as big, otherwise after 0.5 s.
- After calibration, hands smaller than 60 % of the player's, or further than 1.1 zone widths from the zone's centre, are ignored.
- A hand that only filled in gives way to one that is 1.4 × bigger for 0.3 s: the player is back.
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
2. The tutorial shows a hand outline. When a hand is steady for 0.8 s (moving less than 0.03 of the picture), its centre and size replace the first ones.
3. The zone is centred on that point, shifted down by 0.02, and kept inside the picture with 0.04 spare.
4. If nobody is steady within 5 s, the last seen hand is used, or the first calibration stays. Calibration can never block a player.

## 6. Hand lost
| Time without a hand | What happens in Tutorial, Select, Intro and Play |
|---|---|
| 0–0.25 s | nothing changes |
| 0.25–1 s | attack stops, **guard is raised for free**, crosshair fades |
| 1–5 s | everything pauses, "show your open hand" picture with a 5-to-1 ring |
| 5 s | back to the attract screen |

A returning hand resumes after a 0.5 s grace. With the mouse in charge the same happens after 20 s without any mouse or key use. Results, initials and leaderboard are **not** paused: people lower their arm there (BOOTH.md section 5).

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
- Floor mark for the feet **1.5 m** from the camera. Camera at chest to chin height.
- Plain backdrop about 1 m behind the player; it keeps other hands out of the picture.
- Below 12 packets/s for 3 s the F1 overlay shows "LOW LIGHT / LOW FPS" for staff.
- Gloves and long sleeves over the hand reduce tracking; the mouse is on the table as the fallback.

## 9. Test with real players
The photos above are real hands, but nobody has played yet. Ten minutes with three people who do not know the game are worth more than any table here:
1. `gesture\run_gesture.ps1 --record hands.jsonl` while each person plays from the floor mark. It stores hand points only, no pictures. `replay.py` plays the file back.
2. Can each of them pick the sister they want and hit an enemy without help?
3. Film hand and screen at 240 fps with a phone: closing the fist to the first shot should take at most 250 ms.

What to turn if something is off: `HandGeometry.StretchedRatio` (shapes), `GestureStabilizer` times (misfires or lag), `ActiveZone` factors (arm travel), `InputRouter.AimBeta` (jitter or lag).
