# Final report: Neon Sisters

A 95-second shooter for a public booth. A stranger raises an open hand, chooses one of two sisters and fights tin machines through a foundry port, up to its Foreman. No controller, hardly a word to read, no camera picture on the screen. All 15 steps of [BUILD_PLAN.md](BUILD_PLAN.md) are built, reviewed, verified and committed. Nothing has been pushed.

![Attract screen](media/attract.png)

## What is in it
- **Two original sisters.** Tansy Quill, the gadget gunner: a kettle that spits rivets, jam jars that burst, Jar Party and Fireworks. Oda Quill, the bruiser: a bronze bell on a pole that breaks armour, Big Toll and Midnight.
- **One night road with three beats:** Canal Row, Foundry Yard, Bell Gate. Four machines and a boss with three shifts. The whole fight is a timed script of 95 s, balanced with 300 simulated fights per sister and skill level.
- **A moving oil painting:** stroke textures made by our own painter, ink outlines, drawn effects at twelve drawings a second, a painted sky and a finishing coat. All models are built in code; a sculpted `.glb` can replace a sister without a code change.
- **Booth loop:** attract with a simulated player, a wordless tutorial that also calibrates the hand, select, intro, fight, results, initials by hand, today's score list, back to attract. It is a high-score game: today's best three are always on the attract screen, and the sisters' points are added up against each other.
- **Sound:** 4 music loops, 43 effects and 60 voice lines, all made by a script as stand-ins, with subtitles.
- **Safety for the public:** at most 3 flashes a second (measured on films), no camera pictures, nothing personal stored or sent, unwanted three-letter words are replaced.

## Start it at the booth
1. Once per computer, with internet: `gesture\setup_gesture.ps1`.
2. Plug in the power. The webcam goes below the screen, the floor mark 1.5 m away, light from the front.
3. Double-click `run_booth.cmd`. It builds the game, starts it full screen and starts it again if it ever crashes. The game starts the hand tracker by itself. What happened is in `data\booth.log`.
4. Press F1: at least 15 packets a second and a hand found. F1 again hides it.
5. Play once by hand and once with the mouse, then hold F8 to clear the test scores.

Options go behind the name: `run_booth.cmd --calm` (no shake, no full-picture flashes), `--quality=low`. The full checklist is in [BOOTH.md](BOOTH.md) section 11.

| Key | Does |
|---|---|
| F9 | back to attract, from everywhere |
| F10 | skip to the next screen |
| F8 (hold 2 s) | empty the score list; the old file is kept |
| F1 | speed, packets, hands, light warning |
| M / F11 | mute / full screen |
| Esc (hold 1 s) | quit; the launcher stops too |

## Gestures
| Hand | Does | Mouse and keyboard |
|---|---|---|
| Move the hand | aim | mouse |
| Closed fist | attack, repeats while closed | left button |
| Open palm | guard; also the resting hand | right button |
| Victory sign ✌, 0.25 s | special at half a Clapper, ultimate when it is full | Space |
| Point at something, then hold a fist 0.7 s | choose in menus | click, or Enter |

A lost hand raises the guard at once, pauses the fight after 1 s and ends the visit after 5 s. The mouse takes over the moment it is moved, also when there is no camera at all.

## Tests and results
| Check | Result |
|---|---|
| Unit tests | **1381 passed**, 0 failed, 0 skipped; build with 0 warnings; 0 findings of Rider's inspections |
| Final test by a fresh tester, from a fresh clone | **passed**, no blocker and no major finding |
| Whole booth loop by (robot) hand, 3 times in a row | 0 errors; Tansy 87,800, Oda 78,150, Tansy 86,400, all stored with initials |
| Whole booth loop with the mouse only, 3 times in a row, twice | 0 errors, also with no hand tracker installed |
| Staff keys, launcher | reset, skip, empty the list, mute, full screen and quit work; the game comes back after it was killed |
| Tracker stops for 3 s or 7 s, dies, comes back, sends rubbish | the fight waits and goes on about 0.5 s after the hand is back; the mouse works at once |
| Two hands, crossing hands | the player keeps the aim |
| Recordings of aim, fist, palm, victory sign and lost hand | every one does what it should |
| Speed in the boss fight, 1080p, RTX 2050 | **280 to 289 fps** on average, 99 % of the frames within 4.1 ms (needed: 60 fps and 20 ms) |
| Long run | 20 minutes and 10 visits in real time, before that 31 simulated minutes: no errors, memory grows by about 2 MB after the start, no growing node count |
| Flashes | at most 3 a second on every film measured |

The final test found two minor points and two nits. Three are fixed: a line of text lay on Tansy's name in the intro, the staff overlay was hard to read, and without a camera the pictures still showed hands. The fourth stays: when the Foreman leans in, his health bar covers the top of his hat.

![The Foreman](media/boss.png)

## Known issues
- **A laptop without a graphics card of its own is too slow.** The built-in Intel graphics alone reach 31 to 37 fps, although the game lowers its quality by itself. This laptop uses its RTX 2050 without being asked.
- **Rare:** a player who steps half a metre aside with the arm up, rests, and holds a glass in the other hand can lose the aim to the glass until it is lowered.
- **Harmless:** when a visitor walks away and a bystander next to the mark holds something still in the picture, the visit goes on for a while without anybody playing. It ends by itself.
- **Not tried:** the game starting the real webcam tracker during the final test (the tests used a robot hand on purpose, so no camera picture was taken), and an ending by time in the final test, because every fight ended earlier.

## What only people can check or make
- **Listen to the sounds.** Nobody has heard them yet; levels were only measured. Then mute, swap or keep them.
- **Real voices, music and models:** [ASSET_TODO.md](ASSET_TODO.md) has every file name, prompt and setting. The stand-in voices are babble on purpose.
- **Names:** Neon Sisters, Tansy and Oda Quill, Cinderwick and the machines have not been checked for trademarks.
- **Real people in front of the real camera** ([GESTURES.md](GESTURES.md) section 9): three strangers at the floor mark, and a film at 240 fps to measure the delay. The hand rules were measured on photos, and everything after that was played by a robot hand that sends the same packets as the tracker.
- **The booth screen** and, if there is one, the spare laptop.

## Assumptions
Every decision made without asking is in [PROGRESS.md](PROGRESS.md) under "Assumptions". The ones you may want to look at first:
- A session is 95 s of fighting; a whole visit takes about 2.5 minutes.
- Tansy is the older sister.
- The score list shows today only; older sessions stay in the file.
- The booth runs the project folder with the Godot program, not an exported game, because the game starts the Python tracker from that folder.
- Scores of simulated fights and of fights that staff skipped are not stored.
- Slag flies in orange instead of alarm red, because red lumps would break the flash limit.

## Learnings
127 rules are in [.junie/learnings.md](../.junie/learnings.md), each with its reason and its step. The ones that saved the most time:
- Check a rule about what the player sees with a measurement: flashes, contrast, colour distance, the size of a blow against its hit area.
- A test that runs long must count what it did, or it proves nothing.
- What the player sees must be where it can be hit, in every pose.
- Try every layout with the longest text it can get.
- Prove a finding before fixing it, and prove the fix with the same probe.

## How it was built
Developed for JetBrains Rider: the run menu starts the game, the game without a camera, the editor and the robot tracker, and Rider's own inspections (`tools/inspect.ps1`) had to report 0 findings before every commit. Rider's MCP server was off, so the inspections ran from the command line. Each step went through a fresh reviewer who had to prove every finding, fixes with tests, and a check against the acceptance criteria.

Drafts, films and probes are in `D:\personal\apps\neon-sisters-drafts`, outside the repo; the folder is no longer needed. Two older files of yours are unused and were left in place: `scenes/boot/Boot.tscn` and `assets/shaders/painterly_bg.gdshader`.
