# Meridian audio: where it comes from

Every sound in this folder (effects in `sfx/`, ambience loops in `ambient/`, music in `music/`) was made for Meridian
from code, by the scripts in `godot/tools/audio/` (numpy and scipy synthesis: oscillators, filtered noise and a
generated reverb). No recordings, samples, sound packs or third-party music are used, so there is nothing to credit
and no licence to follow: the audio is the game's own work, like its code, and may be sold with it.

To make them again (the same files come out each time; each script takes names to remake only some):

    pip install numpy scipy        # and ffmpeg with libvorbis on the PATH
    cd godot/tools/audio
    python3 sfx.py                 # sfx/*.wav       (24 effects, 43 takes)
    python3 ambient.py             # ambient/*.ogg   (10 seamless 60 s loops)
    python3 music.py               # music/*.ogg     (menu theme + 2 pieces per world mood)

Then open the project once (or `godot --headless --path godot/game --import`) so Godot imports the new files.
