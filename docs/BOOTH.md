# Booth experience

## 1. Flow
```
Attract ──open palm 0.8 s / click / Enter──▶ Tutorial (with calibration, ≤ 15 s)
   ▲                                        │
   │                                        ▼
   │                              Sister select (≤ 20 s, then the game picks)
   │                                        ▼
   │                              Intro 2.5 s ▶ Play 60–95 s ▶ Results 6 s (fist skips after 1.5 s)
   │                                                               ▼
   └── 8 s ◀── Leaderboard ◀── Initials (only if in today's top 10, ≤ 20 s)
```
A whole visit is about 2 min 30 s, so roughly 20 players an hour with changeover. Exhibitors agree on short loops, an idle reset and an attract mode [B1, B2, B3].

| State | Leaves when | Time limit | Hand missing for 5 s |
|---|---|---|---|
| Attract | see "Who starts a visit" | none | nothing |
| Tutorial | all three pictures done | 15 s, each picture moves on after 5 s | back to attract |
| Select | fist held 0.7 s on a sister | 20 s: picks the one chosen last, or if there is none the sister who played less today (Tansy on a tie) | back to attract |
| Intro | timer | 2.5 s | back to attract |
| Play | victory, time up or knocked out | 95 s | back to attract |
| Results | fist held 0.7 s, or timer | 6 s | nothing, the timer runs on |
| Initials | 3 letters chosen | 20 s, saves the current letters | saves the current letters |
| Leaderboard | fist held 0.7 s, or timer | 8 s | nothing, the timer runs on |

**Who starts a visit.** An open palm with the **fingers pointing up** (within 40° of vertical), held steady (within 0.06 of the picture) for 0.8 s, in the upper three quarters of the picture and at least 0.05 big. It must be *raised*: a palm that was already up when attract began counts only after 0.5 s without one. So passers-by with hanging or crossed arms, and the last player's resting hand, start nothing. While attract waits, such a palm comes before every other hand in the picture, also before a bigger one. It is also the first calibration.

**A fist from the last screen never confirms the next one.** Every screen and every confirmed choice waits until the hand has been open (any shape but a fist) for 150 ms.

## 2. Attract mode
The real game plays itself behind the logo with a simulated strong player, alternating sisters, muted voices, 25 s per clip. On top: the logo, a big painted hand that opens and closes, today's best three scores and the sister tally. When no tracker is running, a painted mouse appears beside the hand. It must read from 3 m away.

## 3. Wordless tutorial (three pictures)
| Step | Picture | Player does | Success |
|---|---|---|---|
| 1 | open hand outline | holds a hand still (calibration runs) | outline fills lime |
| 2 | open hand ▶ fist, tin can target | closes the fist on two hanging tin cans | cans burst, "ding" |
| 3 | fist ▶ open palm, red ring closing | opens the palm before a slow tomato lands | mint arc, tomato splats |

✌ is not in the tutorial: it is shown as a pulsing picture beside the Clapper the first time the meter reaches 50, and again in the finale. Enter skips the tutorial. A picture that is not solved in 5 s moves on; nobody can get stuck.

## 4. Sister select
The two sisters stand left and right, full height, in their own light. Aiming at a half leans her forward, lights her and plays a select line. Holding a fist fills a ring (0.7 s). No small buttons.
- The middle 16 % of the screen chooses nobody, because a resting hand points there. Once a sister is chosen she stays chosen until the aim is 8 % past the middle on the other side.
- Each select line plays once per visit.

## 5. Losing the player
GESTURES.md section 6: 1 s without a hand pauses, 5 s returns to attract, but only in Tutorial, Select, Intro and Play. After the fight people lower their arm; their score must survive that. With the mouse, the game pauses after 20 s without input and goes back to attract after 24 s.

## 6. Scores and initials
- **Every finished session is stored** in `user://sessions.json`: score, sister, ending, local date and time, initials if entered. Everything on screen is worked out from this list:
  - the board: today's top 10. With equal scores the earlier session is higher, so a tie with place 10 does not get in,
  - the rank after a fight ("14th today"),
  - today's best three for attract mode,
  - the **sister tally**: today's total score per sister.
- A new day starts with an empty board by itself. Older sessions stay in the file (newest 5000).
- Written to a temporary file and then renamed. A damaged file is set aside as `.bad` and a new one starts.
- Initials: a 7×4 grid of large letters (A–Z, back, done). Aim and hold a fist 0.45 s. Three slots; the third letter finishes on its own after 1 s. Unwanted three-letter words are replaced by "QLL".
- No names, no camera pictures, nothing personal is stored or sent.

## 7. Staff keys
| Key | Does |
|---|---|
| **F9** | reset to attract at once, from any state |
| **F10** | skip to the next state |
| **F8** | empty the board (hold 2 s): the old file is kept as `sessions-<date>-<time>.json` |
| **F1** | debug overlay: fps, packets/s, hands, gesture, low-light warning |
| **M** | mute |
| **F11** | fullscreen on/off |
| Esc | quit (hold 1 s, so a visitor cannot do it by accident) |

Esc quits with exit code 10, which tells the launcher to stop. Any other ending is treated as a crash, and the launcher starts the game again. F8 also stops a game started from the Godot editor; that is harmless and does not affect the booth.

## 8. Spectators
Big score, big multiplier, and the sister's name are at the top edge, above people's heads. The camera picture is never shown. The results end with a brag line (the best fact of the session: longest combo, most machines in one swing, no damage taken) plus rank ("3rd today").

## 9. Two players
Not included (GDD section 12). Taking turns with the sister tally covers it.

## 10. The booth build
The booth runs **the project folder with the Godot program**, not an exported game. Reason: the game starts the Python tracker from `gesture/`, and an export would not contain it. The folder is about 0.5 GB with the Python environment.

Needs: this laptop, or one with a graphics card of at least RTX 2050 speed. The built-in Intel graphics are too slow for the full picture (28 ms for one bare frame, see RESEARCH.md); the game then switches to the low tier, which has not been judged by eye at a booth.

## 11. Setup checklist
1. A screen of 40 inches or more at eye level. The webcam goes **below** it, at chest to chin height. If it has to sit on top, tilt it down about 20°, or raised palms end up at the lower edge of the picture and visits do not start. On the laptop's own panel only the logo, score, multiplier and top three can be read from 3 m; they are at least 84 px high for that reason.
2. Plug in power (on battery the graphics card slows down), then start `run_booth.ps1`. It starts the game full screen and restarts it if it closes; the game starts the hand tracker.
3. F1: at least 15 packets/s, a hand found, and a raised hand near the middle of the picture. F1 again to hide.
4. Floor mark at 1.5 m, light from the front, plain backdrop 1 m behind the player.
5. Play once with the hand and once with the mouse. F8 to clear the test scores.
6. Spare: a copy of the project folder on a USB stick. The second laptop needs Godot 4.3 .NET, the .NET 8 SDK and Python 3.13, and `gesture\setup_gesture.ps1` run once **while it has internet**. Also a spare webcam, and the mouse on the table [B4].
