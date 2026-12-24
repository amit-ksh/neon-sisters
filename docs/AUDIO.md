# Audio

## 1. Plan
Booths are loud, so every important sound must also be visible, and the mix favours short, mid-heavy sounds. Everything ships with **synthesised placeholders** made by `tools/audio/synth_audio.py` (ours, no licence issues). Real files replace them by name: the game looks for `.ogg`, then `.mp3`, then `.wav` at each path below.

Buses: Master → Music, SFX, Voice, UI. A limiter sits on Master. Music ducks 6 dB under voice. At most 16 SFX voices, and at most 3 of the same sound at once.

## 2. Music
| File | Use | Length | Generation prompt (ElevenLabs Music, or any CC0 track that fits) |
|---|---|---|---|
| `assets/audio/music/attract` | attract, leaderboard | 32 s loop | "Instrumental. Sleepy industrial waltz, detuned music box, distant foundry bells, low accordion drone, 90 bpm, 3/4, melancholy but playful, seamless loop, no vocals" |
| `assets/audio/music/play` | beats 1 and 2 | 64 s loop | "Instrumental. Driving junkyard percussion, tin cans and anvils, upright bass riff, gritty brass stabs, small bells, 120 bpm, 4/4, D minor, energetic, mischievous, seamless loop, no vocals" |
| `assets/audio/music/boss` | beat 3 | 48 s loop | "Instrumental. Heavy foundry stomp, huge bronze bell on every fourth bar, low brass ostinato, steam hiss rhythm, 120 bpm, 4/4, D minor, menacing, seamless loop, no vocals" |
| `assets/audio/music/results` | results, initials | 16 s loop | "Instrumental. Warm brass and music box, slow bells, 90 bpm, relieved, seamless loop, no vocals" |

Lengths are whole bars (play 32, boss 24), so loops close cleanly. Licence: generated tracks follow the ElevenLabs plan of the account that makes them, so check its commercial terms first. CC0 alternatives need no credit.

## 3. SFX (`assets/audio/sfx/`)
Limits of the generator: 0.1–30 s, prompt influence setting [B7]. Use prompt influence 0.5 and cut silence at the start.

| File | Prompt for ElevenLabs Sound Effects | Length |
|---|---|---|
| `kettle_shot_1..3` | "single short metallic pop from a pressure kettle, dry, close" | 0.2 s |
| `jar_throw` | "small whoosh with glass clink" | 0.3 s |
| `jar_burst` | "glass jar bursting with a wet fiery pop" | 0.7 s |
| `bell_swing` | "heavy iron pole whoosh" | 0.4 s |
| `bell_toll_1..3` | "cracked bronze bell struck hard, short ring" | 0.9 s |
| `bell_great` | "huge bronze bell struck once, deep, long ring" | 1.8 s |
| `hit_tin_1..3` | "tin can hit by a small rivet" | 0.15 s |
| `hit_armour` | "rivet bouncing off thick iron, dull ping" | 0.2 s |
| `armour_break` | "iron plate cracking and falling on stone" | 0.6 s |
| `kill_small_1..2` | "small tin toy bursting apart" | 0.5 s |
| `kill_big` | "boiler collapsing with steam" | 1.2 s |
| `carboy_burst` | "big glass bottle of bubbling chemical exploding" | 0.9 s |
| `telegraph` | "rising squeaky valve, warning" | 0.8 s |
| `enemy_throw` | "hot slag lobbed, sizzle" | 0.4 s |
| `player_hurt` | "blunt thud with cloth and metal" | 0.4 s |
| `guard_up` | "soft brush stroke and hum" | 0.25 s |
| `guard_block` | "deep padded clang" | 0.4 s |
| `guard_perfect` | "bright bell ping with sparkle" | 0.6 s |
| `guard_break` | "ceramic crack" | 0.6 s |
| `clapper_half`, `clapper_full` | "small rising bell pair", "three rising bells" | 0.6 s |
| `special_tansy`, `special_oda` | "many jars thrown and popping", "giant bell shockwave" | 1.5 s |
| `ult_tansy`, `ult_oda` | "fireworks barrage starting", "clock slowing down then midnight bell" | 2.5 s |
| `boss_slam`, `boss_stun`, `boss_door`, `boss_death` | "crane stamp hitting stone", "gears jamming", "furnace door opening, roar", "huge machine collapsing, last bell" | 0.8–3 s |
| `rail_move` | "cart rolling on cobbles, short" | 2.5 s |
| `ui_hover`, `ui_hold`, `ui_confirm`, `ui_letter`, `tick`, `ding` | "brush tap", "brush circle", "stamp on paper", "typewriter key", "clock tick", "tin can ding" | 0.1–0.7 s |

## 4. Voice
Created with ElevenLabs **Voice Design**, following its recommended prompt order (language, gender, age, quality, persona, emotion, delivery) and avoiding effect words such as "reverb" [B6]. New voices, never "like" a named actor or character. Placeholders are wordless babble in two different timbres plus subtitles.

**Rules:** at most one voice at a time; at least 4 s between barks (special, ultimate, win and lose interrupt; the start line only waits until nobody speaks, or a player who chooses fast would never hear it); never the same line twice in a row; shoot quips at 25 % chance after a ×2 or higher tier-up.

**End of a run:** victory plays a win line; time up and knocked out play a lose line (after time up with the `cheer` pose, she is proud all the same). 0.3 s after it, the other sister answers with a line of the same kind, spoken from off-screen. Skipping the screen cuts both.

### Tansy: Voice Design text
"Native English, Northern English coastal intonation. Female, early 30s. Studio quality. Persona: gleeful tinkerer at a fair. Emotion: delighted, breathless, mischievous. A bright, slightly raspy mid-high voice with a crackle when she laughs; quick, bouncing rhythm, words tumbling over each other, sudden loud bursts, always warm and never cruel."
Settings: stability 0.35, similarity 0.75, style 0.55, speaker boost on.

### Oda: Voice Design text
"Native English, soft Caribbean-British intonation. Female, mid 20s. Studio quality. Persona: patient young foundry forewoman. Emotion: calm, dry, resolute. A low, warm, chesty voice with a grain of smoke; slow, exact rhythm, short sentences, weight on the last word, humour that hides in the pauses."
Settings: stability 0.60, similarity 0.80, style 0.25, speaker boost on.

### Lines
File: `assets/audio/voice/<sister>/<sister>_<category>_<nn>`. 30 per sister.

| File | Tansy | Oda |
|---|---|---|
| select_01 | Ooh, me! Pick me! I brought jam! | I'll carry it. |
| select_02 | Kettle's on, love. | Quiet work. Loud bell. |
| select_03 | You've got the hands, I've got the noise! | Stand behind me. |
| start_01 | Evening, tin-heads! Shift's over! | Right on time. Let's begin. |
| start_02 | Right, who ordered the racket? | One street at a time. |
| start_03 | Come on then, you rusty lot! | Clock out. Or be clocked out. |
| shoot_01 | Hot rivets! Mind your fingers! | Count it. One. |
| shoot_02 | That one squeaked! | Hold still. |
| shoot_03 | I call that one Gerald! | There's the note. |
| hit_01 | Oi! Mind the coat! | Noted. |
| hit_02 | Ow! Rude! | That all? |
| hit_03 | I felt that in my wellies! | I've had worse Mondays. |
| special_01 | Jam's up! | Mind your ears. |
| special_02 | Catch! And catch! And catch! | Everybody down. |
| special_03 | Family recipe! | This one's for the foundry. |
| ultimate_01 | It's the last night of the fair! | Midnight. |
| ultimate_02 | Light every single one! | Twelve strokes. Keep up. |
| ultimate_03 | Look up, Cinderwick! | Listen, Cinderwick. |
| lowhp_01 | Bit wobbly! Bit wobbly! | Still standing. |
| lowhp_02 | Kettle's nearly dry! | Breathe. Then swing. |
| lowhp_03 | This is fine, I've had worse picnics! | Not tonight. |
| win_01 | Did you hear that? Did everyone hear that? | Shift's done. Go home. |
| win_02 | Bells one, bosses nil! | That's one debt paid. |
| win_03 | Again! Can we do it again? | She'd have liked that noise. |
| lose_01 | Right. Bigger kettle. | I'll be back at six. |
| lose_02 | Don't tell my sister. | Don't tell my sister. |
| lose_03 | I meant to do that! Mostly! | Bent. Not broken. |
| idle_01 | Hello? Is this thing on? Are you on? | I can wait. |
| idle_02 | I'll just rearrange my jars, then. | Raise your hand when you're ready. |
| idle_03 | Poke something! Go on! | The bell isn't getting lighter. |

"Don't tell my sister." is shared on purpose: it is the one line they have in common.
