#!/bin/sh
# Copies the parts of the Fjell engine that Meridian builds on into fjell/engine, from a checkout of Fjell-Engine.
# The engine is worked on in its own repository; this copy is here so that Meridian builds on its own (GitHub's Mac
# machines cannot fetch the engine's private repository). Run it after changing the engine, and commit the result.
#   fjell/engine-sync.sh ../Fjell-Engine
set -e
src=${1:?give the path of a Fjell-Engine checkout}
dst=$(dirname "$0")/engine
rm -rf "$dst"
mkdir -p "$dst/engine/render" "$dst/engine/shaders" "$dst/engine/third_party" "$dst/engine/platform"
cp -r "$src/engine/board" "$dst/engine/"
cp -r "$src/engine/platform/linux" "$dst/engine/platform/"
cp "$src/engine/render/uiframe.h" "$dst/engine/render/"
cp "$src/engine/shaders/shared.h" "$dst/engine/shaders/"
for f in stb_image.h stb_image_write.h stb_truetype.h stb_vorbis.c; do cp "$src/engine/third_party/$f" "$dst/engine/third_party/"; done
[ -f "$src/LICENSE" ] && cp "$src/LICENSE" "$dst/" || true
(cd "$src" && echo "Copied from sethallen-wayland/Fjell-Engine $(git rev-parse --abbrev-ref HEAD) $(git rev-parse HEAD)") > "$dst/FROM"
echo "engine copied: $(cat "$dst/FROM")"
