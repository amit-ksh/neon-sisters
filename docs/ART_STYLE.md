# Art style: a moving oil painting

## 1. The look in five statements
1. Colour lies in **flat, countable strokes** that stick to surfaces. Nothing swims when the camera moves.
2. Light falls in **steps**, and the edge between light and shade is made of strokes, never a smooth gradient.
3. **Shade is a colour** (deep petrol or plum), never black.
4. A **dark ink line** gathers on characters and enemies and is thin on buildings.
5. Effects are **drawn by hand on top**: smears, scribbles, splats, redrawn 12 times a second.

## 2. Technique decision
| Technique | Verdict | Why |
|---|---|---|
| Painted surface shader: object-space stroke texture shifts tone and light threshold per stroke | **Core** | strokes belong to surfaces (Meier's 1996 idea of surface-anchored strokes [A2]); costs a few texture reads; no flicker |
| Stepped toon light with coloured shade | **Core** | two clear families of plane |
| Inverted-hull ink line with wobbling width, in pixels | **Core** for characters, enemies and big props | cheap, per object, thickness by role. Needs smooth normals, which `MeshKit` writes [A5] |
| Small Kuwahara pass (4 sectors, radius 3) over the 3D frame | **Core, high tier only** | melts the remaining 3D sharpness into dabs. Cost is bounded: 0.84 ms at 1080p on the RTX 2050, measured [A1, A3, A7] |
| Print finish: canvas grain, grading, vignette, in the same pass | **Core** | one pass, one screen read |
| Painted sky and backdrop textures made by our own stroke painter | **Core** | big area, big effect, no runtime cost; a painterly look can live in the textures alone [A9] |
| Flipbook 2D FX on billboards, 12 fps | **Core** | the "hand-drawn over 3D" half of the brief |
| Glow (Environment) | **Core**, low strength | neon |
| Anisotropic Kuwahara | Rejected | multi-pass, expensive [A1] |
| Full-screen stroke particles (11-11 Memories Retold) | Rejected | a custom pipeline built by a studio [A4] |
| Screen-space outlines | Rejected | draw a line on every crease and artefact reports in Forward+ [A5]; also reads as a filter |
| Volumetric fog, SSAO, SSR, TAA | Rejected | cost [A6], and they put noise under the paint |

**Target machine:** RTX 2050 laptop, 1920×1080, 60 fps. The Intel graphics in the same laptop are far too slow for the high tier (28 ms for a bare frame). **Low tier** (chosen automatically on integrated GPUs or when the average falls under 55 fps for 3 s): no Kuwahara, 3D scale 0.6 [A8], one simple shadow map, no glow, 2 fewer lights. The painted materials and line stay, so it still looks painted.

## 3. Shaders to write (all in `assets/shaders/`)
| File | Type | Does |
|---|---|---|
| `painted.gdshader` | spatial | base colour, triplanar strokes in object space, stepped light, coloured shade, rim, optional emission |
| `ink_outline.gdshader` | spatial, `cull_front`, next pass | screen-constant width line with wobble |
| `neon.gdshader` | spatial, unshaded | tubes and glowing liquid: hot core, coloured edge, drawn flicker |
| `paint_sky.gdshader` | sky | painted sky texture, two slow-drifting cloud layers |
| `print_finish.gdshader` | canvas_item | Kuwahara (toggle), grain, grading, vignette, hurt and slow-motion tint |
| `fx_flipbook.gdshader` | spatial, unshaded, billboard | 4×4 atlas frame, tint, per-instance through instance uniforms or `INSTANCE_CUSTOM` |
| `ui_paint.gdshader` | canvas_item | torn, brushed edges for panels, meters and rings |

## 4. Palette
| Role | Hex | Use |
|---|---|---|
| Ink | `#14101A` | lines, UI text on paper |
| Night petrol | `#12202B` | sky top, deep shade of lit walls |
| Soot plum | `#2A1D2E` | shade colour of brick and wood |
| Brick umber | `#6B4234` | buildings |
| Wet slate | `#3B4A52` | cobbles, roofs |
| Fog cream | `#CDBF9A` | horizon, fog, far buildings |
| Paper | `#F3E6C8` | UI panels |
| Sodium | `#FF9A3C` | street lamps, windows, key light |
| **Molten bronze** | core `#FFE0A0`, body `#F0A038` | the canal, the vats, furnace mouths: the big glow of the city |
| **Glow lime** | `#B7F03A` | "act on this": UI prompts, the Clapper, and the chemical in carboys, which rewards a shot. Small neon signs |
| **Alarm red** | `#FF4F3E` | only for danger: telegraphs, lost health. Slag in flight is orange `#FF9A2E`, because lumps of red would flash (section 6) |
| Mint | `#8FE3C7` | guard, neon signs, a little chemical in sight glasses and puddles |
| Enemy body | `#8D8478` and `#4B4550` | pale tin and dark iron, so they stand off the brown street |

**Reading rule:** alarm red appears nowhere except danger, and nothing else may come close to it: every other palette colour is at least 15 CIEDE2000 away (Tansy's brick scarf 18.7, sodium 23.5). Enemies have the thickest line on screen and a pale body against a dark street.

## 5. Light, per beat
| Beat | Key (directional) | Fill/shade | Glow | Fog |
|---|---|---|---|---|
| Canal Row | sodium dusk from the left, `#FFB070` 1.1 | petrol | molten bronze in the canal, lighting the walls from below; mint and lime signs | cream, from 25 m |
| Foundry Yard | low orange from behind the vats, `#FF8A4A` 1.2 | plum | bronze vats, orange furnace mouths far away, mint sight glasses on the pipes | umber, from 20 m |
| Bell Gate | cold moon from the right, `#A8C8D8` 1.0 | petrol | the Foreman's own furnace, one lime sign | dark petrol, from 30 m |

One shadowed directional light. At most 6 small omni lights without shadows per beat.

## 6. FX language
| Event | Drawing |
|---|---|
| Rivet hit | yellow four-point scribble spark + tiny splat |
| Jar burst | plum paint splat `#6A2C4E`, apricot core `#FFC071`, jam drips |
| Carboy burst | lime and cream splash, glass shards, long drips |
| Bell swing | two or three brass brush rings growing from the aim point |
| Kill | the body breaks into 5–7 painted lumps + ink splat + smoke puff |
| Danger | alarm red scribble ring closing on the attacker |
| Guard | mint brush arc in front of the sister; perfect guard flashes cream |
| Score | brush numerals that pop and drift |
| Biggest beats (ultimate, boss death) | two flat drawings: ink on paper for 0.07 s, one flat colour for 0.07 s. Never more often than every 6 s; off with the `--calm` switch |

No effect may cover more than a quarter of the picture for longer than 0.15 s.

**Flash limit** (WCAG 2.3.1 [A11]): at most 3 flashes in any second. A flash is a change of 10 % of full brightness or more and back, or a change to and from alarm red, on areas that add up to **1.5 % of the picture** or more (a disc of 200 px at 1080p). That is a quarter of 10° of the view for someone 1.5 m from a 55-inch screen. So muzzle flashes and sparks stay smaller than that, Tansy's fireworks light the sky softly instead of frame by frame, and danger marks grow or close but never blink. Step 12 measures this on recordings.

Game feel rules: many small answers instead of one big one [R15, R16]; every hit is confirmed on the frame it happens; hit-stop 30–60 ms and at most once per 0.6 s; shake falls off by itself and never moves the aim.

## 7. UI style
Torn paper strips and brush lettering on the painted world. **Fonts:** Caveat Brush for words, Rubik Wet Paint for the logo and big numbers, both from Google Fonts under the SIL Open Font License [L3]. Body size never under 32 px at 1080p; logo, score, multiplier and the top three at least 84 px, so they can be read from 3 m on the laptop panel. Icons (hand shapes) are drawn as ink silhouettes on paper. Lime marks what to do, red marks danger.

## 8. Textures we make ourselves
`tools/art/paint_textures.py` (numpy + OpenCV, fixed seeds) paints with thousands of simulated bristle strokes and writes:
`strokes_world.png` (tileable; R tone per stroke, G hue shift per stroke, B bristle height, A edge), `strokes_fine.png`, `canvas_grain.png`, `sky_dusk.png`, `backdrop_city.png`, `fx_atlas.png` (4×4 cells per effect row set), `ink_noise.png`, `face_tansy.png` and `face_oda.png` (4 expressions each), `logo.png`, `hands.png` (open hand, fist, ✌ and mouse as ink drawings on paper), `tutorial.png` (tin can, tomato, splat), plus poster and sign decals.

## 9. Image prompts (for later concept or key art)
- **Key art:** "Original key art, two sisters back to back on a wet cobbled canal street at night in an industrial port city, one short and round in a mustard raincoat aiming a brass kettle, one tall in a long green coat with a bronze bell on a pole, tin machines closing in, canal of glowing molten bronze, orange street lamps, thick oil paint strokes, dark ink lines, cream fog, no text"
- **Canal Row:** "Narrow canal street in a fictional foundry port at dusk, brick houses leaning in, washing lines, a canal of glowing molten bronze, small mint neon signs, oil painting with visible broad strokes, matte game environment concept, no people, no text"
- **Foundry Yard:** "Open yard of a foundry at night, brick chimneys, round vats of glowing molten bronze, crane, plum shadows, oil painting, broad strokes, no people, no text"
- **Bell Gate:** "Empty stone bell tower gate under a cold moon, missing bells, chains hanging, mist, oil painting, broad strokes, no text"
- **The Foreman:** "Huge machine boss, iron furnace body with a cracked clock face for a head, two crane arms ending in stamps, tin plates, oil painting, dark ink outline, no text"

Reference links only are listed in RESEARCH.md; no copyrighted images are stored in this repo.
