# Neon Sisters: game design document

One line: raise a hand, pick a sister, and shoot your way through ninety seconds of a living oil painting.

## 1. Pillars
1. **A stranger understands it in 15 seconds.** Three hand shapes, no text needed.
2. **The hand is the star.** Open is safe, closed is fire. Everything else is decoration on that.
3. **It looks painted from three metres away.** Spectators stop because of the picture and stay for the scoreboard.
4. **Two sisters, two strategies.** One rewards sweeping the screen, the other rewards waiting.

## 2. Genre decision: gallery shooter with a short rail
| Option | For | Against | Verdict |
|---|---|---|---|
| Fixed-camera gallery on a 3-stop rail | Camera never moves while aiming, so hand jitter is the only error source. Rail moves give a sense of journey. Fixed path is what lets a cover/shield mechanic work [R12] | Less freedom | **Chosen** |
| Arena wave shooter | Replayable | Needs camera or movement control, and there is no spare gesture for it | Rejected |
| Lane defence | Very readable | Aiming collapses to picking a lane, which wastes hand tracking | Rejected |

## 3. Setting
**Cinderwick**, a fog-bound port of foundries and canals. Its bells used to end the working day. The **Overtime Company** bought the bells and melted them. The bronze now runs glowing through the canals, and the Company's machines never clock out. The enemies are those machines, **the Night Shift**. No humans are ever shot.

## 4. Core loop
Aim with the hand → close the fist to attack → open the palm to guard when an enemy flashes → kills raise the combo and fill the **Clapper** (power meter) → show ✌ to spend it → higher score.

| Verb | Gesture | Mouse/keyboard |
|---|---|---|
| Aim | hand position (landmark 9) | mouse |
| Attack (auto-repeats while held) | closed fist | left button |
| Guard | open palm | right button |
| Special / Ultimate | victory, held 0.25 s | Space |

## 5. Player numbers
**Health:** 5 pips. A light hit costs 1, a heavy hit 2. After a hit nothing can hurt for 0.9 s. Each rail move restores 1 pip.
**Safety net:** before 60 s the last pip cannot be lost. The hit still flashes and resets the combo to 0. So every visitor gets at least 60 s of play and sees the boss.

**Guard:** 3 charges.
- The guard is up while the palm is open and at least 1 charge is left.
- A blocked light hit costs 1 charge, a heavy hit 2 (or the last one). A blocked hit does no damage.
- One charge returns 2.0 s after the last block, then another every 2.0 s, palm open or not.
- At 0 charges the guard **breaks**: it is down until the first charge returns.
- Holding the guard costs nothing, because an open palm is also how people rest.

**Perfect guard:** the hit lands within 0.40 s of raising the guard. Costs no charge, 150 points, +8 Clapper, and a lobbed shot flies back at its owner for 4 damage.

**Clapper:** 0–100. ✌ at 50–99 fires the **special** (costs 50). ✌ at 100 fires the **ultimate** (costs 100). Below 50 it only wobbles the meter.
Gains: clatterpail 4, lamplugger 6, carboy 6, boilerback 14, shot-down slag 2, perfect guard 8, Foreman 1 per 12 damage.
**Finale:** when the Foreman's third shift starts, or at 80 s at the latest, the Clapper fills to 100 and the ✌ picture pulses. Everybody gets to fire one ultimate.

## 6. The sisters (full detail in CHARACTERS.md)
| | Tansy Quill, gadget gunner | Oda Quill, bruiser |
|---|---|---|
| Attack | Rivet Kettle: 8 shots/s, 1 damage, any range | Bellringer: one swing per 0.80 s, lands 0.10 s after it starts, 5 damage to everything in a ring of 1.3 m radius |
| Range | none | **Close** (≤ 11 m): double damage. Far (> 20 m): half damage |
| Armour | rivets do 25 % while armour is left, jars full damage | half damage while armour is left; each swing then strips 3 |
| Secondary (automatic) | every 10th shot is a jam jar instead: 3 damage in 2.2 m radius, strips 2 armour | every 4th swing in a row is a **great toll**: ring of 2.6 m radius, stuns 1.0 s |
| Special (50) | Jar Party: 6 jars on the 6 nearest targets (more on the same ones if there are fewer), 4 damage and 2 armour each | Big Toll: 3 damage to all (25 to the Foreman), strips all armour, pushes everyone back 6 m, clears shots |
| Ultimate (100) | Last Night of the Fair: 5 s of fireworks, a 2-damage rocket every 0.10 s at random targets (1.5 damage to the Foreman) | Midnight: for 5 s enemies run at 35 % speed and every swing hits every enemy (the Foreman three times) |
| Best plan | sweep, chain carboys, shoot shots out of the air | let them come close, one swing for many, guard late |
| Score hook | keeps the combo alive | **Close bonus:** kills within 11 m score ×1.5 |

"In a row" = no more than 1.2 s between two swings.

## 7. Enemies: the Night Shift
Every attack is announced for at least 1.0 s: clear tell, time to react, readable without sound [R13, R14]. That covers about 0.2 s of camera and gesture delay plus a slow human reaction.

| Enemy | HP | Armour | Move | Attack (telegraph) | Points |
|---|---|---|---|---|---|
| **Clatterpail**: a lunch pail hopping on three spring legs | 2 | 0 | hops in at 5 m/s, weaving | light kick at the front line (1.0 s) | 100 |
| **Lamplugger**: a floating street lamp | 3 | 0 | floats to a spot 14–20 m away, 2.6–4.2 m high | lobs light slag, 1.4 s flight, can be shot down (1.0 s) | 150 |
| **Carboy**: a big bottle of glowing chemical on a runaway porter's trolley | 1 | 0 | rolls in at 4 m/s | light burst at the front line, then gone (1.0 s). Killed: 6 damage in 3.5 m to other enemies | 200 |
| **Boilerback**: a walking boiler with a riveted door | 10 | 6 | walks in at 1.8 m/s | **heavy** slam (1.4 s) | 400 |
| **Boss: the Foreman**: a furnace with a clock face and two crane arms | 280 | 0 (door 12) | stands at 17 m, leans in to 10 m | see below | 2000 |

### Sizes for hitting (start values, metres)
| Target | Radius | Height of its centre |
|---|---|---|
| Clatterpail | 0.35 | 0.45 |
| Lamplugger | 0.40 | 2.6–4.2, where it floats |
| Carboy | 0.45 | 0.70 |
| Boilerback | 0.90 | 1.10 |
| Slag in the air | 0.25 | on its arc |
| Foreman: clock face | 0.8 | 5.0 (4.2 while leaning in) |
| Foreman: knuckle of the slamming arm | 0.6 | 2.6, 3.0 m left or right of his middle |
| Foreman: furnace door | 0.9 | 2.0 |
| Foreman: body | 1.4 | 3.0 |

### Exact meanings
- **Distance** is measured along the street from the camera. The **front line** is 6 m away; runners stop there.
- **Five lanes**, left to right: 1–5. At the front line they are at x = −2.4, −0.9, 0.6, 2.1, 3.6 m, at 26 m at −6.4, −3.0, 0.6, 4.2, 7.6 m, straight in between. The sister stands left of lane 1.
- **Telegraph:** from the first sign until the attack lands or the slag leaves.
- **Attack gap:** the shortest time between the starts of two telegraphs, from any enemies except the Foreman.
- At most 2 enemies telegraph at the same time (3 during the boss). Two hits never land within 0.6 s of each other.

### The Foreman
He arrives at 60 s in the middle of the street (lane 3) and can be hurt from 61 s. All damage goes to the same 280 HP: clock face and knuckle take 100 %, the open door 150 %, the body 50 %. One swing hits him once, on the first of these under the ring: knuckle, door, face, body. Powers that reach everything (Big Toll, Midnight, fireworks) count as the face.
Between his attacks he rests **1.75 s**, give or take up to 0.25 s, from the hit to the next telegraph; after a volley from its last hit. No two rests are alike, because a fixed one locks onto the rhythm of Oda's swings. After a cancelled slam the rest starts when the stun ends.
- **Shift 1 (100–66 %):** left and right **arm slams** in turn (heavy, 1.6 s). For a slam he **leans in to 10 m**, so he is in Oda's close range. 7 damage by Tansy or 11 by Oda to the glowing knuckle cancel the slam and stuns him for 2 s, still leaning in.
- **Shift 2 (66–33 %):** the furnace door opens and stays open. It has 12 armour, then takes 150 %. **Volleys**: one telegraph of 1.0 s, then 3 slag lobs 0.6 s apart, on three different arcs. Plus 2 clatterpails every 5 s, from 24 m in lanes 1 and 5.
- **Shift 3 (33–0 %):** overtime. Slams and volleys in turn, rests of 1.4 s (± 0.25 s). A carboy every 3 s, from 22 m in lanes 2 and 4 in turn; its burst hurts him too.
- On death: the clock face shatters, the last bell rings, slow motion for 1.2 s.

## 8. The level: Night Road, three beats
| Beat | Time | Place | Teaches | Enemies |
|---|---|---|---|---|
| 1 | 0–27 s | **Canal Row**: narrow street, wet cobbles, a canal of molten bronze | shoot, then guard | clatterpails, first lamplugger at 9 s |
| rail | 27–30 s | past the crane bridge | breath, +1 pip | none |
| 2 | 30–57 s | **Foundry Yard**: chimneys, bronze vats | chains and armour | first carboy at 31 s, boilerbacks at 36 s and 47 s, mixed |
| rail | 57–60 s | up the ramp | breath, +1 pip | none |
| 3 | 60–95 s | **Bell Gate**: the empty bell tower | everything | the Foreman |

When a rail move starts, every enemy still alive retreats and gives no points.

### Spawn table
| Second | Enemies (distance, lanes) | Second | Enemies (distance, lanes) |
|---|---|---|---|
| 1.0 | pail (22 m, 3) | 30.5 | pails (24 m, 2 and 5) |
| 2.5 | pail (22 m, 2) | 31.0 | carboy (24 m, 3), pail (26 m, 4) |
| 4.5 | pail (24 m, 4) | 34.0 | lamplugger (17 m, 2) |
| 6.0 | pail (24 m, 2) | 36.0 | boilerback (18 m, 3) |
| 7.5 | pails (26 m, 1 and 4) | 38.0 | pails (26 m, 1 and 4) |
| 9.0 | lamplugger (18 m, 3) | 40.0 | carboy (24 m, 4), pail (24 m, 3) |
| 11.0 | pails (26 m, 2 and 3) | 42.0 | lamplugger (15 m, 5) |
| 14.0 | pails (26 m, 1 and 5) | 44.0 | pails (26 m, 1, 3 and 5) |
| 16.0 | lamplugger (16 m, 4) | 47.0 | boilerback (18 m, 2), lamplugger (18 m, 4) |
| 18.0 | pails (26 m, 2, 3 and 4) | 49.0 | carboy (24 m, 3), pails (26 m, 2 and 4) |
| 21.0 | pails (26 m, 1 and 4) | 51.0 | pails (26 m, 1, 3 and 5) |
| 22.5 | lamplugger (18 m, 2) | 53.0 | carboy (22 m, 4), pail (22 m, 5) |

A spawn waits while the limit in section 11 is reached, and is dropped when the beat ends. **Filler:** when fewer enemies than the minimum in section 11 are alive for 0.5 s and more than 1.5 s are left in a beat, one extra clatterpail comes in on a random lane at 22 m, so there is always something to shoot.

## 9. Session end
- **Victory:** the Foreman falls. **Time up:** the clock reaches 95 s; still a proud ending, "shift over". **Knocked out:** 0 pips (only possible from 60 s on).
- Every ending goes to the results. A session lasts 60–95 s of play.

## 10. Score and combo
- Points = base × combo multiplier (× 1.5 close bonus for Oda). Shot-down slag 100, perfect guard 150, knuckle break 300.
- **Combo** counts kills, shot-down slag and knuckle breaks. Multiplier: ×1 from 0, ×2 from 5, ×3 from 12, ×4 from 22, ×5 from 35.
- The combo resets 4.0 s after the last hit that did damage. The timer **stands still** from the start of a rail move until 2 s after it.
- Taking damage drops the combo to the start of the tier below.
- End bonuses: 500 per remaining pip, and on victory 100 per second left.
- Target scores: first-timer 35–50k, good player 60–80k.

## 11. Difficulty curve
| Time | Enemies alive (minimum–limit) | Attack gap | Intent |
|---|---|---|---|
| 0–8 s | 2–2 | none attack before 6 s | learn to shoot |
| 8–27 s | 3–4 | 2.6 s | first guard |
| 30–45 s | 4–5 | 2.2 s | armour, chains |
| 45–57 s | 6–8 | 1.8 s | peak crowd |
| 60–95 s | boss + 0–5 | 1.0 → 0.8 s | climax |

**Mercy:** at 2 pips or fewer, attack gaps grow by 35 %. **Pride:** with no damage for 20 s, gaps shrink by 12 %.

### Targets, checked with simulated players
| Bot | Shots that hit | Reaction | Guards | Must |
|---|---|---|---|---|
| Weak | 35 % | 600 ms | 30 % of attacks | reach 60 s always (safety net), win at most 25 % |
| Average | 55 % | 420 ms | 60 % | win 35–75 % |
| Strong | 80 % | 280 ms | 90 % | win at least 90 % |

The same targets hold for both sisters, and their average scores for the same bot are within 25 % of each other. "Shots that hit" is measured for Tansy on a clatterpail at 12 m; the aim error is normally distributed, and Oda's bot uses the same one. Attract mode uses the strong bot.

**Build step 6 may tune:** Foreman HP and rests, the sizes for hitting by up to 30 %, damage of powers against him, attack gaps, spawn times and limits, points and target scores. **It may not touch:** telegraph times, health, guard and safety-net rules, session length, gestures.

## 12. Out of scope
Two-player split screen, movement, upgrades, saves other than the score list, languages. Two people share the booth by taking turns; the **sister tally** (total score per sister today) gives the crowd a team to cheer for. This costs one number per sister, unlike true two-player, which halves the tracking quality and the screen.
