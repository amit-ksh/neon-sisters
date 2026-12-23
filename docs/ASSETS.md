# Assets

"Agent" = made by code in this repo now. "Human" = optional upgrade that needs an account; prompts and exact paths are in ASSET_TODO.md. The game is complete without any human asset.

| Asset | Source | Licence | Who | Path |
|---|---|---|---|---|
| Stroke, canvas, noise textures | `tools/art/paint_textures.py` | ours | agent | `assets/fx/`, `assets/environment/` |
| Painted sky, city backdrop, signs, posters | same | ours | agent | `assets/environment/` |
| FX flipbook atlas | same | ours | agent | `assets/fx/fx_atlas.png` |
| Hand icons, UI paper, brush meters | same | ours | agent | `assets/ui/` |
| Street, props | `StreetBuilder` + `MeshKit` | ours | agent | code |
| Tansy, Oda (built models) | `SisterRig` + `MeshKit` | ours | agent | code |
| Sisters' face sheets | `tools/art/paint_textures.py` | ours | agent | `assets/characters/<id>/face_<id>.png` |
| Tansy, Oda (sculpted) | Meshy or Tripo, rigged with Mixamo | generator plan's terms; Mixamo terms **not checked** (page could not be opened), read them before use | human | `assets/characters/<id>/<id>.glb` |
| Night Shift, Foreman | `EnemyModels` + `MeshKit` | ours | agent | code |
| Caveat Brush, Rubik Wet Paint | Google Fonts | SIL OFL 1.1 [L3], licence text stored beside the font | agent | `assets/fonts/` |
| Placeholder SFX, music, babble voices | `tools/audio/synth_audio.py` | ours | agent | `assets/audio/` |
| Final voices | ElevenLabs Voice Design | plan's terms | human | `assets/audio/voice/<sister>/` |
| Final music | ElevenLabs Music, or a CC0 track | plan's terms / CC0 | human | `assets/audio/music/` |
| Final SFX | ElevenLabs Sound Effects, or Kenney | plan's terms / Kenney is said to be CC0, **not checked** | human | `assets/audio/sfx/` |
| Optional props | Quaternius (CC0 or its own QAL licence, check each kit [L2]), Poly Haven (CC0 [L1]), Kenney (**not checked**) | as noted | human | `assets/environment/props/` |
| Hand model | MediaPipe `gesture_recognizer.task` | Apache 2.0 | done | `gesture/models/` |

Rules: every downloaded file gets a line in this table and its licence text next to it. Nothing from other games. Large binaries go through Git LFS. After adding a file, run Godot once with `--import` and commit the `.import` file beside it.

Used for measuring only, not stored here: Google's rock-paper-scissors photo sample and MediaPipe test photos (RESEARCH.md, M1).
