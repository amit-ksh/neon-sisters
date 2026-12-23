# Characters

Everything here is original. The brief (two sisters, a chaotic gunner and a disciplined bruiser, a neon industrial city) sits close to *Arcane*, so we move away from it wherever we can:

| In Arcane / League of Legends | Here |
|---|---|
| the gunner is the younger sister, the bruiser the older one | **the gunner is the older one**, 32, the bruiser is 24 |
| the younger one grows up feeling abandoned | a loud row last week about a sold workshop |
| a talking, named minigun; toy bombs; crystals | a kettle that spits rivets, jam jars; nobody talks to a weapon, no toys carry charges |
| green chemical glow and violet drug over an undercity | a canal of **molten bronze**, from melted bells |
| blue braids, pink undercut, metal gauntlets | puff of copper curls under a colander; headscarf, bell on a pole |

**Never:** blue braids, a pink undercut, giant metal gauntlets, a rotary cannon, shark or monkey motifs, clockwork toys with bombs, cloud or bullet tattoos, an accident that killed the family, pink + cyan as our colours, magic crystals.

The Quill family cast the bells of Cinderwick for five generations.

## Tansy Quill, the gadget gunner
- **Age:** 32, the older sister. **Silhouette:** a bell. Small, round, a huge oilskin raincoat flaring to the knee, a puff of curls, one upside-down colander as a helmet, big rubber boots.
- **Palette:** mustard `#E0A526` (coat), brick `#A8432F` (scarf, boots), cream `#F3E6C8` (trim), spruce `#2E6E62` (satchel), copper `#B5562B` (hair and kettle), skin `#9A5F3C`.
- **Outfit:** oilskin coat with odd buttons, brick-red scarf, satchel full of jam jars, colander helmet with a sprig of yellow flowers.
- **Personality:** delighted by everything, especially noise. Narrates her own mistakes. Generous, scattered, never cruel. Laughs when things go wrong.
- **Primary:** the **Rivet Kettle**, a brass kettle on an umbrella handle that spits hot rivets. 8 shots/s.
- **Secondary (automatic):** every 10th shot is a **jam jar** that bursts.
- **Special:** **Jar Party**, six jars at the six nearest targets.
- **Ultimate:** **Last Night of the Fair**, five seconds of home-made fireworks. Trigger: ✌ held 0.25 s with a full Clapper.
- **Strengths:** reaches anything anywhere; shoots shots out of the air. **Weaknesses:** bounces off armour; one enemy at a time.
- **Feel:** a hose of warm sparks. Tiny kicks, constant rattle, the crosshair never rests.
- **Backstory:** Tansy could cast a bell before she could spell, and everyone expected her to take over the foundry. She went up the coast to sell fairground whistles instead and left the books to her little sister. Last week she came home and found a new sign over the door. The row that followed is still the loudest thing Cinderwick has heard since the bells. Tonight she has filled her satchel, and she is going to be louder.

## Oda Quill, the bruiser
- **Age:** 24, the younger sister. **Silhouette:** a door. Tall, square shoulders, long straight coat, close-cropped hair under a headscarf, a bell on a pole over one shoulder.
- **Palette:** bottle green `#1F4A3D` (coat), bone `#D9CDB4` (shirt, bandages), oxblood `#7A2230` (headscarf, sash), brass `#C2913F` (bell), iron `#2C2F36` (boots, pole), skin `#8A5232`.
- **Outfit:** foundry greatcoat with the sleeves rolled, leather apron, oxblood headscarf, wrapped hands.
- **Personality:** dry, exact, patient, older than her years. Counts under her breath. Says sorry with work, not words.
- **Primary:** the **Bellringer**, a cracked bronze bell on an iron pole. Each swing sends a ring of sound where she aims.
- **Secondary (automatic):** every 4th swing in a row is a **great toll**, wider and stunning.
- **Special:** **Big Toll**, one stroke that cracks every plate and throws everyone back.
- **Ultimate:** **Midnight**, the clock slows and every stroke reaches everything. Trigger: ✌ held 0.25 s with a full Clapper.
- **Strengths:** breaks armour; one swing, many enemies. **Weaknesses:** slow; weak beyond 20 m.
- **Feel:** a drum. Wait, wait, *now*. Short freeze on contact, heavy camera push, long ring-out.
- **Backstory:** Oda is the one who stayed. She kept the foundry's books and knew before anyone that it was finished. She sold it, paid every worker what they were owed, and kept one cracked bell nobody wanted. She wrote to Tansy three times; the letters chased the fair from town to town and never caught it. When the buyers melted the city's bells and set their machines working through the night, she picked up the cracked one and walked back in.

**Together:** if a player finishes with one sister, the other's line on the results screen answers her. They never meet on screen; the bells do the talking.

## How they are built (no outside models needed)
Rigid parts on a node skeleton (hips, torso, head, upper arm, forearm, hand, thigh, shin, foot, coat panels), each a lathe, tapered tube or soft box made in C# (`MeshKit`). Rest-space paint coordinates per part, so strokes ride on the limbs. Poses are keyed in code and stepped at 12 poses/s while the root moves at full rate, like animation drawn "on twos".

**Faces:** the texture painter makes one face sheet per sister with four painted expressions: calm, grin, shout, hurt. The head is a lathe with the face on a curved patch in front. A face change is a frame change, like a drawn film. In play the sister is seen from behind at the lower left; her face matters on the select and results screens, where a head is about 150 px high.

### Swapping in a sculpted model later
A file at `assets/characters/<id>/<id>.glb` replaces the built model without code changes, if it keeps this contract:
- 1 unit = 1 m, feet at the origin, facing +Z (the glTF default), Tansy about 1.55 m and Oda about 1.85 m tall.
- Animation clips named `idle`, `attack`, `guard`, `hurt`, `special`, `cheer`, `defeat`, `run`. Missing clips fall back to `idle`.
- A node or bone called `weapon`, or Mixamo's `RightHand`. The built kettle or bell is hung there.
- Smooth-shaded, with UVs. The paint strokes then follow the UVs, and the ink line uses the model's own normals, because Godot bends only position, normal and tangent with the bones [A10].

### Animations (Mixamo names for a later swap)
| Need | Mixamo search | Used for |
|---|---|---|
| idle | "Rifle Idle" / "Great Sword Idle" | play, select |
| attack | "Firing Rifle" / "Great Sword Slash" | attack |
| guard | "Standing Block Idle" | guard |
| hurt | "Standing React Small From Front" | damage |
| special | "Throw Object" / "Great Sword Jump Attack" | special |
| cheer | "Victory Idle" | results, select chosen |
| defeat | "Defeated" | knocked out |
| run | "Rifle Run" / "Great Sword Run" | rail moves |

### Concept image prompts
- **Tansy:** "Full-body character concept, original design, a short round woman aged 32 with warm brown skin and a big puff of copper curls, wearing an oversized mustard-yellow oilskin raincoat with mismatched buttons, brick-red scarf and rubber boots, an upturned metal colander as a helmet with a sprig of yellow flowers, holding a brass kettle mounted on an umbrella handle, satchel of jam jars, gleeful grin, thick visible oil paint strokes, dark ink contour, cream paper background, front three-quarter view, no text"
- **Oda:** "Full-body character concept, original design, a tall square-shouldered woman aged 24 with deep brown skin and close-cropped black hair under an oxblood headscarf, long bottle-green foundry greatcoat with rolled sleeves, leather apron, wrapped hands, resting a cracked bronze bell on an iron pole over her shoulder, calm level stare, thick visible oil paint strokes, dark ink contour, cream paper background, front three-quarter view, no text"

### Meshy / Tripo prompts
- **Tansy:** "stylized low-poly game character, short round woman, oversized flared raincoat to the knee, colander helmet, curly puff hair, rubber boots, satchel, T-pose, clean topology, hand-painted texture, flat colours mustard brick cream, no weapon" (15k tris, symmetric off, T-pose)
- **Oda:** "stylized low-poly game character, tall broad woman, long straight greatcoat, leather apron, headscarf, rolled sleeves, heavy boots, T-pose, clean topology, hand-painted texture, flat colours bottle green bone oxblood, no weapon" (15k tris, symmetric off, T-pose)
- **Rivet Kettle:** "stylized brass kettle mounted on a wooden umbrella handle, trigger ring, dented, hand-painted texture, game prop" (3k tris)
- **Bellringer:** "stylized cracked bronze church bell fixed on a long iron pole, hammer proportions, hand-painted texture, game prop" (3k tris)

Voice direction and lines are in AUDIO.md.
