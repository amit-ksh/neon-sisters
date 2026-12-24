"""Makes the placeholder sounds of the game (docs/AUDIO.md). Run it from any folder:
    gesture/.venv/Scripts/python.exe tools/audio/synth_audio.py [effects] [music] [voices]
The same files come out every time. A real recording with the same name as .ogg or .mp3 goes first in the game, so
running this again never destroys one. Let Godot import the files afterwards (--headless --import)."""
import sys

import effects
import music
import voices

if __name__ == "__main__":
    makers = {"effects": effects.make, "music": music.make, "voices": voices.make}
    for name in sys.argv[1:] or makers:
        print(name, makers[name](), "files")
