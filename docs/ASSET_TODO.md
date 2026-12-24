# Assets still to make

The game is complete without any of these: every row has a stand-in that this repo makes itself. A file with the right name at the right path replaces the stand-in, without a change in the code.

## How to drop a file in
1. Save it under the path in the table. Sounds may be `.ogg`, `.mp3` or `.wav`; the game takes the first it finds in this order, so the stand-in `.wav` can stay.
2. Run Godot once with `--headless --path . --import`, or open the editor.
3. Commit the file and its new `.import` file (Git LFS takes the big ones), and add the source and licence to [ASSETS.md](ASSETS.md).

Check the commercial terms of your plan before you use anything generated in public. Do not clone or name real people, other games or their characters in a prompt.

Our stand-ins were made by `tools/audio/synth_audio.py` and only **measured** (level, loop joins, harshness). Nobody has listened to them yet, so listen before the booth opens; the voices are wordless babble on purpose, and the words appear on a paper strip.

## 1. Voices (60 files): first choice
Tool: ElevenLabs. Make one voice per sister with **Voice Design**, save it, then speak each line with **Text to Speech**. Take three versions of each line and keep the liveliest. No effects, no music, about 0.05 s of silence at the start. Loudness about −16 LUFS, peaks at most −1 dBFS.

### Tansy
**Voice Design text:** "Native English, Northern English coastal intonation. Female, early 30s. Studio quality. Persona: gleeful tinkerer at a fair. Emotion: delighted, breathless, mischievous. A bright, slightly raspy mid-high voice with a crackle when she laughs; quick, bouncing rhythm, words tumbling over each other, sudden loud bursts, always warm and never cruel."

**Settings:** stability 0.35, similarity 0.75, style 0.55, speaker boost on.

| File | Line |
|---|---|
| `assets/audio/voice/tansy/tansy_select_01` | "Ooh, me! Pick me! I brought jam!" |
| `assets/audio/voice/tansy/tansy_select_02` | "Kettle's on, love." |
| `assets/audio/voice/tansy/tansy_select_03` | "You've got the hands, I've got the noise!" |
| `assets/audio/voice/tansy/tansy_start_01` | "Evening, tin-heads! Shift's over!" |
| `assets/audio/voice/tansy/tansy_start_02` | "Right, who ordered the racket?" |
| `assets/audio/voice/tansy/tansy_start_03` | "Come on then, you rusty lot!" |
| `assets/audio/voice/tansy/tansy_shoot_01` | "Hot rivets! Mind your fingers!" |
| `assets/audio/voice/tansy/tansy_shoot_02` | "That one squeaked!" |
| `assets/audio/voice/tansy/tansy_shoot_03` | "I call that one Gerald!" |
| `assets/audio/voice/tansy/tansy_hit_01` | "Oi! Mind the coat!" |
| `assets/audio/voice/tansy/tansy_hit_02` | "Ow! Rude!" |
| `assets/audio/voice/tansy/tansy_hit_03` | "I felt that in my wellies!" |
| `assets/audio/voice/tansy/tansy_special_01` | "Jam's up!" |
| `assets/audio/voice/tansy/tansy_special_02` | "Catch! And catch! And catch!" |
| `assets/audio/voice/tansy/tansy_special_03` | "Family recipe!" |
| `assets/audio/voice/tansy/tansy_ultimate_01` | "It's the last night of the fair!" |
| `assets/audio/voice/tansy/tansy_ultimate_02` | "Light every single one!" |
| `assets/audio/voice/tansy/tansy_ultimate_03` | "Look up, Cinderwick!" |
| `assets/audio/voice/tansy/tansy_lowhp_01` | "Bit wobbly! Bit wobbly!" |
| `assets/audio/voice/tansy/tansy_lowhp_02` | "Kettle's nearly dry!" |
| `assets/audio/voice/tansy/tansy_lowhp_03` | "This is fine, I've had worse picnics!" |
| `assets/audio/voice/tansy/tansy_win_01` | "Did you hear that? Did everyone hear that?" |
| `assets/audio/voice/tansy/tansy_win_02` | "Bells one, bosses nil!" |
| `assets/audio/voice/tansy/tansy_win_03` | "Again! Can we do it again?" |
| `assets/audio/voice/tansy/tansy_lose_01` | "Right. Bigger kettle." |
| `assets/audio/voice/tansy/tansy_lose_02` | "Don't tell my sister." |
| `assets/audio/voice/tansy/tansy_lose_03` | "I meant to do that! Mostly!" |
| `assets/audio/voice/tansy/tansy_idle_01` | "Hello? Is this thing on? Are you on?" |
| `assets/audio/voice/tansy/tansy_idle_02` | "I'll just rearrange my jars, then." |
| `assets/audio/voice/tansy/tansy_idle_03` | "Poke something! Go on!" |

### Oda
**Voice Design text:** "Native English, soft Caribbean-British intonation. Female, mid 20s. Studio quality. Persona: patient young foundry forewoman. Emotion: calm, dry, resolute. A low, warm, chesty voice with a grain of smoke; slow, exact rhythm, short sentences, weight on the last word, humour that hides in the pauses."

**Settings:** stability 0.60, similarity 0.80, style 0.25, speaker boost on.

| File | Line |
|---|---|
| `assets/audio/voice/oda/oda_select_01` | "I'll carry it." |
| `assets/audio/voice/oda/oda_select_02` | "Quiet work. Loud bell." |
| `assets/audio/voice/oda/oda_select_03` | "Stand behind me." |
| `assets/audio/voice/oda/oda_start_01` | "Right on time. Let's begin." |
| `assets/audio/voice/oda/oda_start_02` | "One street at a time." |
| `assets/audio/voice/oda/oda_start_03` | "Clock out. Or be clocked out." |
| `assets/audio/voice/oda/oda_shoot_01` | "Count it. One." |
| `assets/audio/voice/oda/oda_shoot_02` | "Hold still." |
| `assets/audio/voice/oda/oda_shoot_03` | "There's the note." |
| `assets/audio/voice/oda/oda_hit_01` | "Noted." |
| `assets/audio/voice/oda/oda_hit_02` | "That all?" |
| `assets/audio/voice/oda/oda_hit_03` | "I've had worse Mondays." |
| `assets/audio/voice/oda/oda_special_01` | "Mind your ears." |
| `assets/audio/voice/oda/oda_special_02` | "Everybody down." |
| `assets/audio/voice/oda/oda_special_03` | "This one's for the foundry." |
| `assets/audio/voice/oda/oda_ultimate_01` | "Midnight." |
| `assets/audio/voice/oda/oda_ultimate_02` | "Twelve strokes. Keep up." |
| `assets/audio/voice/oda/oda_ultimate_03` | "Listen, Cinderwick." |
| `assets/audio/voice/oda/oda_lowhp_01` | "Still standing." |
| `assets/audio/voice/oda/oda_lowhp_02` | "Breathe. Then swing." |
| `assets/audio/voice/oda/oda_lowhp_03` | "Not tonight." |
| `assets/audio/voice/oda/oda_win_01` | "Shift's done. Go home." |
| `assets/audio/voice/oda/oda_win_02` | "That's one debt paid." |
| `assets/audio/voice/oda/oda_win_03` | "She'd have liked that noise." |
| `assets/audio/voice/oda/oda_lose_01` | "I'll be back at six." |
| `assets/audio/voice/oda/oda_lose_02` | "Don't tell my sister." |
| `assets/audio/voice/oda/oda_lose_03` | "Bent. Not broken." |
| `assets/audio/voice/oda/oda_idle_01` | "I can wait." |
| `assets/audio/voice/oda/oda_idle_02` | "Raise your hand when you're ready." |
| `assets/audio/voice/oda/oda_idle_03` | "The bell isn't getting lighter." |

## 2. Music (4 files)
Tool: ElevenLabs Music, or a CC0 track that fits. The game loops the whole file, so export exactly the length below, in whole bars, without a fade. Loudness about −20 LUFS.

| File | Length | Prompt |
|---|---|---|
| `assets/audio/music/attract` | 32 s loop | "Instrumental. Sleepy industrial waltz, detuned music box, distant foundry bells, low accordion drone, 90 bpm, 3/4, melancholy but playful, seamless loop, no vocals" |
| `assets/audio/music/play` | 64 s loop | "Instrumental. Driving junkyard percussion, tin cans and anvils, upright bass riff, gritty brass stabs, small bells, 120 bpm, 4/4, D minor, energetic, mischievous, seamless loop, no vocals" |
| `assets/audio/music/boss` | 48 s loop | "Instrumental. Heavy foundry stomp, huge bronze bell on every fourth bar, low brass ostinato, steam hiss rhythm, 120 bpm, 4/4, D minor, menacing, seamless loop, no vocals" |
| `assets/audio/music/results` | 16 s loop | "Instrumental. Warm brass and music box, slow bells, 90 bpm, relieved, seamless loop, no vocals" |

## 3. Sound effects (43 files)
Tool: ElevenLabs Sound Effects, prompt influence 0.5, the length below, loop off. Cut the silence at the start: a shot must be heard at once. Peaks at most −1 dBFS; the shots, `guard_perfect` and `telegraph` are the loudest.

| File | Length | Prompt |
|---|---|---|
| `assets/audio/sfx/kettle_shot_1` | 0.20 s | "single short metallic pop from a pressure kettle, dry, close" |
| `assets/audio/sfx/kettle_shot_2` | 0.20 s | "single short metallic pop from a pressure kettle, dry, close" (another take) |
| `assets/audio/sfx/kettle_shot_3` | 0.20 s | "single short metallic pop from a pressure kettle, dry, close" (another take) |
| `assets/audio/sfx/jar_throw` | 0.30 s | "small whoosh with glass clink" |
| `assets/audio/sfx/jar_burst` | 0.70 s | "glass jar bursting with a wet fiery pop" |
| `assets/audio/sfx/bell_swing` | 0.36 s | "heavy iron pole whoosh" |
| `assets/audio/sfx/bell_toll_1` | 0.9 s | "cracked bronze bell struck hard, short ring" |
| `assets/audio/sfx/bell_toll_2` | 0.9 s | "cracked bronze bell struck hard, short ring" (another take) |
| `assets/audio/sfx/bell_toll_3` | 0.9 s | "cracked bronze bell struck hard, short ring" (another take) |
| `assets/audio/sfx/bell_great` | 1.8 s | "huge bronze bell struck once, deep, long ring" |
| `assets/audio/sfx/hit_tin_1` | 0.15 s | "tin can hit by a small rivet" |
| `assets/audio/sfx/hit_tin_2` | 0.15 s | "tin can hit by a small rivet" (another take) |
| `assets/audio/sfx/hit_tin_3` | 0.15 s | "tin can hit by a small rivet" (another take) |
| `assets/audio/sfx/hit_armour` | 0.20 s | "rivet bouncing off thick iron, dull ping" |
| `assets/audio/sfx/armour_break` | 0.70 s | "iron plate cracking and falling on stone" |
| `assets/audio/sfx/kill_small_1` | 0.55 s | "small tin toy bursting apart" |
| `assets/audio/sfx/kill_small_2` | 0.55 s | "small tin toy bursting apart" (another take) |
| `assets/audio/sfx/kill_big` | 1.3 s | "boiler collapsing with steam" |
| `assets/audio/sfx/carboy_burst` | 0.9 s | "big glass bottle of bubbling chemical exploding" |
| `assets/audio/sfx/telegraph` | 0.80 s | "rising squeaky valve, warning" |
| `assets/audio/sfx/enemy_throw` | 0.45 s | "hot slag lobbed, sizzle" |
| `assets/audio/sfx/player_hurt` | 0.45 s | "blunt thud with cloth and metal" |
| `assets/audio/sfx/guard_up` | 0.25 s | "soft brush stroke and hum" |
| `assets/audio/sfx/guard_block` | 0.50 s | "deep padded clang" |
| `assets/audio/sfx/guard_perfect` | 0.80 s | "bright bell ping with sparkle" |
| `assets/audio/sfx/guard_break` | 0.65 s | "ceramic crack" |
| `assets/audio/sfx/clapper_half` | 0.90 s | "small rising bell pair" |
| `assets/audio/sfx/clapper_full` | 1.1 s | "three rising bells" |
| `assets/audio/sfx/special_tansy` | 1.9 s | "many jars thrown and popping" |
| `assets/audio/sfx/special_oda` | 2.2 s | "giant bell shockwave" |
| `assets/audio/sfx/ult_tansy` | 2.9 s | "fireworks barrage starting" |
| `assets/audio/sfx/ult_oda` | 3.2 s | "clock slowing down then midnight bell" |
| `assets/audio/sfx/boss_slam` | 1.0 s | "crane stamp hitting stone" |
| `assets/audio/sfx/boss_stun` | 1.5 s | "gears jamming" |
| `assets/audio/sfx/boss_door` | 1.7 s | "furnace door opening, roar" |
| `assets/audio/sfx/boss_death` | 3.6 s | "huge machine collapsing, last bell" |
| `assets/audio/sfx/rail_move` | 2.5 s | "cart rolling on cobbles, short" |
| `assets/audio/sfx/ui_hover` | 0.12 s | "brush tap" |
| `assets/audio/sfx/ui_hold` | 0.50 s | "brush circle" |
| `assets/audio/sfx/ui_confirm` | 0.50 s | "stamp on paper" |
| `assets/audio/sfx/ui_letter` | 0.16 s | "typewriter key" |
| `assets/audio/sfx/tick` | 0.10 s | "clock tick" |
| `assets/audio/sfx/ding` | 0.70 s | "tin can ding" |

## 4. Sculpted sisters (2 files)
Tool: Meshy or Tripo for the body, Mixamo for skeleton and moves.

| File | Prompt | Settings |
|---|---|---|
| `assets/characters/tansy/tansy.glb` | "stylized low-poly game character, short round woman, oversized flared raincoat to the knee, colander helmet, curly puff hair, rubber boots, satchel, T-pose, clean topology, hand-painted texture, flat colours mustard brick cream, no weapon" | 15k tris, symmetric off, T-pose |
| `assets/characters/oda/oda.glb` | "stylized low-poly game character, tall broad woman, long straight greatcoat, leather apron, headscarf, rolled sleeves, heavy boots, T-pose, clean topology, hand-painted texture, flat colours bottle green bone oxblood, no weapon" | 15k tris, symmetric off, T-pose |

What the game expects:

- 1 unit = 1 m, feet at the origin, facing +Z (the glTF default), Tansy about 1.55 m and Oda about 1.85 m tall.
- Animation clips named `idle`, `attack`, `guard`, `hurt`, `special`, `cheer`, `defeat`, `run`. Missing clips fall back to `idle`.
- A node or bone called `weapon`, or Mixamo's `RightHand`. The built kettle or bell is hung there.
- Smooth-shaded, with UVs. The paint strokes then follow the UVs, and the ink line uses the model's own normals, because Godot bends only position, normal and tangent with the bones [A10].
- A skeleton in centimetres is fine: the weapon keeps its size.

**Moves from Mixamo** (download "without skin", 30 fps, in place; join them into the one `.glb` in Blender and name the clips as in the first column):

| Clip | Search for (Tansy / Oda) |
|---|---|
| `idle` | "Rifle Idle" / "Great Sword Idle" |
| `attack` | "Firing Rifle" / "Great Sword Slash" |
| `guard` | "Standing Block Idle" |
| `hurt` | "Standing React Small From Front" |
| `special` | "Throw Object" / "Great Sword Jump Attack" |
| `cheer` | "Victory Idle" |
| `defeat` | "Defeated" |
| `run` | "Rifle Run" / "Great Sword Run" |

The weapons stay the built ones and are hung on the hand. The game has no slot for a sculpted weapon.

## 5. Pictures for the stall and the store page (no slot in the game)
Tool: any image generator whose terms fit. Save them under `docs/art/`, they are not loaded by the game.

- **Tansy, concept** (`docs/art/tansy_concept.png`, 3:4): "Full-body character concept, original design, a short round woman aged 32 with warm brown skin and a big puff of copper curls, wearing an oversized mustard-yellow oilskin raincoat with mismatched buttons, brick-red scarf and rubber boots, an upturned metal colander as a helmet with a sprig of yellow flowers, holding a brass kettle mounted on an umbrella handle, satchel of jam jars, gleeful grin, thick visible oil paint strokes, dark ink contour, cream paper background, front three-quarter view, no text"
- **Oda, concept** (`docs/art/oda_concept.png`, 3:4): "Full-body character concept, original design, a tall square-shouldered woman aged 24 with deep brown skin and close-cropped black hair under an oxblood headscarf, long bottle-green foundry greatcoat with rolled sleeves, leather apron, wrapped hands, resting a cracked bronze bell on an iron pole over her shoulder, calm level stare, thick visible oil paint strokes, dark ink contour, cream paper background, front three-quarter view, no text"
- **Key art** (`docs/art/key_art.png`, 16:9): "Original key art, two sisters back to back on a wet cobbled canal street at night in an industrial port city, one short and round in a mustard raincoat aiming a brass kettle, one tall in a long green coat with a bronze bell on a pole, tin machines closing in, canal of glowing molten bronze, orange street lamps, thick oil paint strokes, dark ink lines, cream fog, no text"
- **Canal Row** (`docs/art/canal_row.png`, 16:9): "Narrow canal street in a fictional foundry port at dusk, brick houses leaning in, washing lines, a canal of glowing molten bronze, small mint neon signs, oil painting with visible broad strokes, matte game environment concept, no people, no text"
- **Foundry Yard** (`docs/art/foundry_yard.png`, 16:9): "Open yard of a foundry at night, brick chimneys, round vats of glowing molten bronze, crane, plum shadows, oil painting, broad strokes, no people, no text"
- **Bell Gate** (`docs/art/bell_gate.png`, 16:9): "Empty stone bell tower gate under a cold moon, missing bells, chains hanging, mist, oil painting, broad strokes, no text"
- **The Foreman** (`docs/art/the_foreman.png`, 16:9): "Huge machine boss, iron furnace body with a cracked clock face for a head, two crane arms ending in stamps, tin plates, oil painting, dark ink outline, no text"
