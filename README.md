# Neon Sisters

A 95-second booth shooter that you play with your bare hand. Raise a palm to the webcam, pick a sister and fight the
tin machines of a foundry port up to their Foreman. No controller, hardly a word to read, no camera picture on screen.

**[Download for Windows](https://github.com/amit-ksh/neon-sisters/releases/latest/download/NeonSisters-Windows.zip)** · [Web page and video](https://amit-ksh.github.io/neon-sisters/)

![Neon Sisters](submission/screenshots/01-title.png)

| | |
|---|---|
| ![Tansy in the Foundry Yard](submission/screenshots/04-tansy.png) | ![The Foreman](submission/screenshots/06-foreman.png) |

## How to play

| Hand | Does | Mouse and keyboard |
|---|---|---|
| Raise an open palm and hold it | start a visit | click or Enter |
| Move the hand | aim | move the mouse |
| Closed fist | attack, repeats while closed | left button |
| Open palm | guard, also the resting hand | right button |
| Victory sign ✌ | special at half a meter, ultimate when full | Space |
| Point at something, then hold a fist | choose in menus | click or Enter |

Two sisters, two ways to play. **Tansy Quill** sweeps the street with a kettle that spits rivets and jam jars.
**Oda Quill** swings a bronze bell on a pole, breaks armour and scores more when the machines come close.

## Run it

Windows 10 or 11. The mouse works everywhere; the hand needs a webcam. A graphics card of about RTX 2050 speed gives the
full picture; on built-in graphics the game lowers its quality by itself and runs much slower.

**You need**

- [Godot 4.3, .NET version](https://godotengine.org/download/archive/4.3-stable/), in `C:\Godot_v4.3-stable_mono_win64`
  (or set the `GODOT4` environment variable to the program)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Python 3.10 to 3.13](https://www.python.org/downloads/), for hand tracking only
- [Git LFS](https://git-lfs.com): pictures, sounds, fonts and the hand model are stored with it

**Then**

```powershell
git lfs install
git clone https://github.com/amit-ksh/neon-sisters.git
cd neon-sisters
.\gesture\setup_gesture.ps1     # once, with internet: installs MediaPipe for the hand tracker
.\run_booth.cmd                 # builds, then starts the game full screen
```

`.\run_booth.cmd -Windowed` starts it in a window. Hold Esc for one second to quit. The webcam goes below the screen, the
player stands about 1.5 m away, with the light from the front. Booth setup and staff keys: [docs/BOOTH.md](docs/BOOTH.md).

No camera picture is stored or sent. Hand positions go from the tracker to the game over `127.0.0.1` only. A score file
holds the score, sister, ending, time and at most three initials.

## Develop it

The project is developed in **JetBrains Rider**. `NeonSisters.sln` opens without setup, and the Run menu has profiles for
the game, the game without a camera, the editor, a fake hand and two recorded hands.

```powershell
dotnet test                     # unit tests
dotnet tool restore             # once
dotnet build NeonSisters.sln
pwsh tools/inspect.ps1          # Rider's code inspections from the command line (needs PowerShell 7)
```

| Folder | What is in it |
|---|---|
| `scripts/` | the game, in C#; rules and input logic do not use Godot types, so they are unit tested |
| `gesture/` | the Python hand tracker (MediaPipe), a replay tool and the model |
| `tools/` | generators for every texture, icon, sound and music loop |
| `tests/` | unit tests and recorded hand data |
| `docs/` | [design docs](docs/README.md), measurements and the [final report](docs/FINAL_REPORT.md) |

## Status

All planned steps are built and unit tested. Still open: play tests with real people in front of a real camera, and final
voices, music and sound (the current ones are generated stand-ins). Details in [docs/FINAL_REPORT.md](docs/FINAL_REPORT.md).

## Licence

The code and the assets made for this project are under the [MIT licence](LICENSE). Third-party parts keep their own.

## Credits

Third-party software, fonts and the hand model are listed in [CREDITS.md](CREDITS.md).
