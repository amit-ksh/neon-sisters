# Research

Collected 2026-12-24. **Read** = the page itself was opened. **Search** = only a search-result summary was seen; treat the claim as weaker. Pages we could not open are listed at the end.

## Gestures and tracking
| Ref | Source | How | What we took from it |
|---|---|---|---|
| R1 | [MediaPipe Gesture Recognizer guide](https://developers.google.com/edge/mediapipe/solutions/vision/gesture_recognizer) | Read | 7 trained gestures plus None; default confidences 0.5; whole pipeline about 17 ms CPU on a Pixel 6; tracking skips palm detection, so losing the hand costs a slower frame |
| R2 | [MediaPipe gesture classification model card (PDF)](https://storage.googleapis.com/mediapipe-assets/gesture_recognizer/model_card_hand_gesture_classification_with_faireness_2022.pdf) | Read | Specificity-sensitivity F1 95.5 % by skin tone group (94.3–97.8 %) and 93.9 % by perceived gender. Two-hand and motion gestures are out of scope; low light and motion blur untested. No per-gesture figures |
| R3 | [Consumed Endurance, Hincapié-Ramos et al., CHI 2014](https://hci.cs.umanitoba.ca/publications/details/consumed-endurance-a-metric-to-quantify-arm-fatigue-of-mid-air-interactions) | Search | Bent arm with the interaction plane midway to the target costs the least endurance |
| R4 | [Arm posture in VR pointing, Virtual Reality 2025](https://link.springer.com/article/10.1007/s10055-025-01230-0) | Search | Bent arm: better speed and accuracy, less decline over time |
| R5 | [Duck Hunt, Finger Gun Edition](https://www.producthunt.com/products/duck-hunt-finger-gun-edition/reviews) | Read | Thumb-flick trigger; the maker names noise, false positives and lighting as the biggest challenge |
| R6 | [Microsoft: gaze and dwell](https://learn.microsoft.com/en-us/windows/mixed-reality/design/gaze-and-dwell-eyes) | Read | 150–250 ms onset, then 650–850 ms dwell; novices accept longer dwell |
| R7 | [One Euro filter, Casiez et al.](https://gery.casiez.net/1euro/) | Read | Tuning order: beta 0 and 1 Hz, lower cutoff until still hands are calm, then raise beta until lag is gone |
| R8 | [Smashing Magazine: motion controls in the browser](https://www.smashingmagazine.com/2022/10/motion-controls-browser) | Read | 60 ms debounce on a pinch; aim from a steadier joint than the fingertip |
| R9 | [NN/g: Kinect first impressions](https://www.nngroup.com/articles/kinect-gestural-ui-first-impressions/) | Read | Hold-to-confirm with a filling circle, magnetic targets, poor undo and accidental activation problems |
| R10 | [PathSync, Microsoft Research](https://www.microsoft.com/en-us/research/uploads/prod/2016/09/PathSync.pdf) | Search | Hover-to-select on Xbox 360 adds arm fatigue and slows people down |

## Game design and feel
| Ref | Source | How | What we took from it |
|---|---|---|---|
| R11 | [MediaPipe hand landmarker graph](https://raw.githubusercontent.com/google-ai-edge/mediapipe/master/mediapipe/tasks/cc/vision/hand_landmarker/hand_landmarker_graph.cc) | Read (design review) | No new hands are searched while the maximum number is tracked, so we allow 4 |
| R12 | [Cover system (Wikipedia)](https://en.wikipedia.org/wiki/Cover_system), [Time Crisis at 30 (BFI)](https://www.bfi.org.uk/features/time-crisis-30-how-peekaboo-with-guns-put-cabinet-gaming-back-target) | Search | A fixed path is what makes cover work in a light-gun game; shield up means no attacking; time pressure prevents hiding |
| R13 | [Enemy attacks and telegraphing](https://gamedeveloper.com/design/enemy-attacks-and-telegraphing) | Search | Clear tell, enough time to react, no hit without a tell |
| R14 | [Telegraph shape language](https://gamineai.com/blog/enemy-telegraph-shape-language-top-down-boss-fights-fast-visual-consistency-audit-2026) | Search | Mute test: the cue must work without sound (vital at a booth) |
| R15 | [Vlambeer's action game tips](https://gamedeveloper.com/design/vlambeer-co-founder-shares-advice-on-building-better-action-games), GDC/INDIGO talk "The Art of Screenshake" | Search | Many small additions: sound, lower enemy health, more shots, bigger bursts, lasting debris, slow motion |
| R16 | [Juice It or Lose It, GDC Vault](https://gdcvault.com/play/1016789/Juice-It-or-Lose) | Search | Layered feedback makes a plain game satisfying |

## Art
| Ref | Source | How | What we took from it |
|---|---|---|---|
| A1 | [Maxime Heckel: On crafting painterly shaders](https://blog.maximeheckel.com/posts/on-crafting-painterly-shaders) | Read | Kuwahara variants and costs; the anisotropic one is multi-pass and expensive; paper overlay, stepped tones and saturation finish the look |
| A2 | [Meier 1996, Painterly Rendering for Animation](https://www.cs.princeton.edu/courses/archive/fall00/cs597b/papers/meier96.pdf) | Search | Strokes anchored to surfaces do not swim; plain mapped textures look "gift-wrapped", which is why our strokes also move the light edge |
| A3 | [Generalized Kuwahara for Godot 4](https://godotshaders.com/shader/generalized-kuwahara/) | Read | Works on a full-rect ColorRect; cost grows with the square of the kernel, so we stay at radius 3. We write our own shader |
| A4 | [GDC 2019: 11-11 Memories Retold](https://gdcvault.com/play/1026102/contactUs), [Engadget](https://www.engadget.com/2018-11-15-11-11-memories-retold-paint-art-aardman.html) | Search | Full-screen particle brush strokes; a custom pipeline, too much for 48 h |
| A5 | [Inverted hull outline](https://godotshaders.com/shader/inverted-hull-outline-with-group-merge/) (Read), [hull gaps on hard normals](https://forum.godotengine.org/t/inverse-hull-outlines-on-meshes-with-custom-normals/145554), [Forward+ outline artefacts](https://forum.godotengine.org/t/strange-artifacting-on-outline-shader/131362) | Mixed | Use as `next_pass`, `cull_front`; hard edges need separate smooth normals |
| A6 | [Godot 4.3: optimising 3D](https://docs.godotengine.org/en/4.3/tutorials/performance/optimizing_3d_performance.html) | Read | Few transparent objects; instancing; bake or limit lights |
| A7 | [Godot 4.3: custom post-processing](https://docs.godotengine.org/en/4.3/tutorials/shaders/custom_postprocessing.html), [advanced](https://docs.godotengine.org/en/4.3/tutorials/shaders/advanced_postprocessing.html) | Read | CanvasLayer + ColorRect + `hint_screen_texture`; reversed depth in 4.3 |
| A8 | [Godot 4.3: resolution scaling](https://docs.godotengine.org/en/4.3/tutorials/3d/resolution_scaling.html) | Read | Scale 0.67 is 45 % of the pixels; used for the low tier |
| A9 | [Painterly look in The Signal From Tölva](https://www.gamedeveloper.com/art/achieving-a-painterly-look-in-the-signal-from-t-lva) | Read | Painterly feel can come from textures and a lean palette, without a filter |

| A10 | [Godot 4.3 skeleton shader](https://raw.githubusercontent.com/godotengine/godot/4.3-stable/servers/rendering/renderer_rd/shaders/skeleton.glsl) | Read (design review) | Bones bend position, normal and tangent only; custom vertex data stays in the rest pose |
| A11 | [WCAG 2.3.1, three flashes](https://www.w3.org/WAI/WCAG22/Understanding/three-flashes-or-below-threshold.html) | Search | At most 3 flashes a second. A flash is a change of 10 % of full brightness and back, on areas that add up to a quarter of any 10° of the view, or a change to and from saturated red |

## Booth
| Ref | Source | How | What we took from it |
|---|---|---|---|
| B1 | [5 tips for the PAX East Minibooth](https://gamedeveloper.com/business/5-tips-for-exhibiting-at-the-minibooth-at-pax-east) | Read | The team kept cutting its demo until fewer players dropped out |
| B2 | [How to prepare for a convention booth](https://bugnet.io/blog/how-to-prepare-for-a-convention-booth) | Read | Idle auto-reset is "the single most forgotten feature" |
| B3 | [How to show your game at a trade show](https://gamedeveloper.com/business/how-to-show-your-game-at-a-conference-trade-show) | Search | Attract mode that plays itself |
| B4 | [AIE: how to demo your game](https://aie.edu.au/articles/prepping-for-pax-how-to-demo-your-game/) | Read | Win attention in seconds; bring backup builds |

## Audio and licences
| Ref | Source | How | What we took from it |
|---|---|---|---|
| B6 | [ElevenLabs Voice Design](https://elevenlabs.io/docs/eleven-creative/voices/voice-design.md) | Read | Prompt order; say "intonation"; avoid effect words |
| B7 | [ElevenLabs sound effects](https://elevenlabs.io/docs/overview/capabilities/sound-effects) | Read | 0.1–30 s, prompt influence setting |
| L1 | [Poly Haven licence](https://polyhaven.com/license) | Read | CC0 |
| L2 | [Quaternius FAQ](https://quaternius.com/faq.html) | Read | Each kit is CC0 or QAL; check the kit |
| L3 | [SIL Open Font License](https://openfontlicense.org) | Read | Fonts may be bundled; keep the licence text |

## Originality check
The design review compared our names and ideas with League of Legends and Arcane pages: [Rift Scuttler](https://wiki.leagueoflegends.com/en-us/Rift_Scuttler), [Jinx in Arcane](https://wiki.leagueoflegends.com/en-us/Universe:Jinx/Arcane), [Zaun](https://wiki.leagueoflegends.com/en-us/Universe:Zaun). Changed because of it: the crab "Scuttler" became the Clatterpail, the wind-up "Fizzer" the Carboy, the "Kettle Popper" the Rivet Kettle; the older sister is now the gunner; the long separation and the glowing green canal are gone. A trademark search for the names was not done, because it would send project details to outside services; please do one before a public release.

## Could not be opened
Consumed Endurance PDF at lri.fr (certificate error), Devpost "Killing Time", ModDB "Lessons from the coin-op", Kenney support page, Adobe Mixamo FAQ (all HTTP 403), and the bugnet telegraph article (empty page). The Kenney and Mixamo licence notes in ASSETS.md are therefore from general knowledge and must be checked before those assets are used; the shipped build uses neither. No YouTube transcript was available for the screenshake talk.

## Our own measurements
| What | Result |
|---|---|
| Machine | i5-13420H, RTX 2050 (4 GB) + Intel UHD, 144 Hz laptop panel |
| Title screen at 1080p | 1.4 ms GPU per frame on the RTX 2050; Godot selects it by itself |
| Kuwahara pass, radius 3, 1080p, RTX 2050 | 4.16 ms per frame with it, 3.32 ms without: 0.84 ms |
| The same bare scene on the Intel UHD | 28 ms per frame |
| New files without an import (design review) | `.png`, `.wav`, `.glb`, `.ttf`: "No loader found for resource"; all load after `--headless --import` |

### M1: real hands at booth size
**Data:** Google's [rock-paper-scissors sample](https://storage.googleapis.com/mediapipe-tasks/gesture_recognizer/rps_data_sample.zip) (125 photos each of rock, paper, scissors and other shapes; hands from all sides). No webcam was used. Left out are 7 fists that the tracker does not find even in the full-size photo, so 368 remain. Each hand was shrunk to size 0.08, put on a plain 640×480 picture with sensor noise, and shown for 8 pictures after 5 pictures of an open palm, with the tracker in video mode. The last 5 of the 8 count: 1840 pictures.

| Question | Result at hand size 0.08 (1.4 m) |
|---|---|
| Is the hand tracked? (all confidences 0.3) | fist 95 %, palm 100 %, ✌ 99.5 % of the pictures |
| Does the model name the shape? (score ≥ 0.55, tracked hands) | fist 6 %, palm 13 %, ✌ 19 % |
| Does our finger rule? (tracked hands) | fist 99.8 %, palm 100 %, ✌ 96 %; 2 of 1808 pictures show one of the three as another |
| Finger rule at size 0.065 (1.8 m), confidences 0.5, tracked hands | fist 99.5 %, palm 100 %, ✌ 96.5 % |
| Tip distance ÷ middle joint distance from the wrist, 3D | curled 0.63–0.88, stretched 1.29–1.41 (5th–95th percentile) |
| Other shapes (three fingers, pointing, thumbs) read as ✌ | 5 % |
| Fist still tracked after the palm closes | confidences 0.5: 76 %. Detection 0.5, rest 0.3: 81 %. All 0.3: **95 %** |
| Fist found without an open hand before it (0.5) | 38 % of photos |
| Still hand, noise of landmark 9 | 0.1–0.3 camera pixels |
| Time per picture on this CPU | 29 ms median, 50 ms at the 95th percentile |

**Phantom hands:** 7 public MediaPipe test photos (portraits, a full-body pose, animals, food, a street) at 16 random places and sizes each. Every hand found at confidence 0.3 was a real one; the four photos without hands gave none in 64 pictures.

**Limits:** photos, not video; hard cuts instead of a closing hand; one photo style; no motion blur or poor light. Real players remain the test that counts (GESTURES.md section 9).
