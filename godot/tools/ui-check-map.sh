#!/usr/bin/env bash
# Checks the map extras (ui-map): the tile hover card, the minimap, the context lenses (and their switch with a settler or builder)
# and map pins, on the 3D map at 1600x900 and the flat map at 1280x720. Two Godot runs. Prints ok/FAIL per check; exits 1 on any FAIL.
#   godot/tools/ui-check-map.sh            (GODOT=/path/to/godot to use another binary; OUT=/dir keeps the logs there)
set -u
HERE="$(cd "$(dirname "$0")/.." && pwd)"
GODOT="${GODOT:-/home/user/tools/Godot_v4.5.1-stable_mono_linux_x86_64/Godot_v4.5.1-stable_mono_linux.x86_64}"
OUT="${OUT:-$(mktemp -d)}"; mkdir -p "$OUT"
export VK_ICD_FILENAMES="${VK_ICD_FILENAMES:-/opt/lavapipe/lvp_icd.json}"
fails=0
check() { # check <name> <log> <grep -E pattern>
  if grep -Eq -- "$3" "$2"; then echo "ok   $1"; else echo "FAIL $1  (no match for: $3)"; fails=$((fails + 1)); fi
}
run() { # run <log> <args...>
  local log="$1"; shift
  (cd "$HERE/game" && timeout 420 nice xvfb-run -a -s "-screen 0 1920x1080x24" "$GODOT" --path . -- "$@") > "$log" 2>&1
  grep -q '^do ' "$log" || { echo "FAIL the game did not run (see $log)"; fails=$((fails + 1)); }
}
INTRO="press:intro-ok;frames:2;press:intro-ok;frames:2;press:intro-ok;frames:2"

echo "== run 1: 3D map, 1600x900, grim"
L1="$OUT/map-3d.log"
run "$L1" --seed=7 --turns=40 --window=1600x900 --mood=grim --do="$INTRO;select:city;frames:3;\
hovertile;hoverthere;frames:45;hovercard;text:hovercard;\
minimap;minimapclick:0.25,0.3;frames:3;minimapcheck;select:city;frames:2;\
lens:settler;lensinfo;lens:builder;lensinfo;unit:swordsman,neutral;lens:threat;lensinfo;lens:dread;lensinfo;lens:dread;lensinfo;\
unit:settler;frames:2;lensinfo;select:none;lensinfo;lens:threat;unit:builder;lensinfo;select:none;lensinfo;lens:threat;\
pin:3,6,Iron hills;pin:0,8,Watch the pass;pins;press:lens-menu;frames:1;press:lens-pins;frames:2;text:pins;pinrename:1,The pass;press:pin-del-0;pins;\
press:minimap-toggle;frames:2;minimap;press:minimap-toggle;frames:2;minimap;say"
check "3D: the hover card shows after a real pointer rest"   "$L1" '^do hovercard -> shown for '
check "3D: the hover card says terrain, owner, move cost"     "$L1" '^do text:hovercard -> [A-Z][a-z]+.*(Held by|Unclaimed).*(Move cost|Impassable)'
check "3D: the minimap is there, clear of the bottom panel"   "$L1" '^do minimap -> minimap at .*picture [0-9]+x[0-9]+.*overlaps the bottom panel: False'
check "3D: a click on the minimap moves the camera there"     "$L1" '^do minimapcheck -> MOVED'
check "3D: the settler lens marks city sites"                 "$L1" '^do lensinfo -> lens settler, [1-9][0-9]* tiles marked, auto True, selected city'
check "3D: the builder lens turns on"                         "$L1" '^do lensinfo -> lens builder, [0-9]+ tiles marked, auto True, selected city'
check "3D: the threat lens marks a raider's reach"            "$L1" '^do lensinfo -> lens threat, [1-9][0-9]* tiles marked'
check "3D: the dread lens turns on"                           "$L1" '^do lensinfo -> lens dread, [0-9]+ tiles marked'
check "3D: pressing a lens again turns it off"                "$L1" '^do lensinfo -> lens none, 0 tiles marked, auto True, selected city'
check "3D: selecting a settler turns the settler lens on"     "$L1" '^do lensinfo -> lens settler, [0-9]+ tiles marked, auto True, selected unit'
check "3D: deselecting returns to the lens before (none)"     "$L1" '^do lensinfo -> lens none, 0 tiles marked, auto True, nothing selected'
check "3D: a builder turns the builder lens on"               "$L1" '^do lensinfo -> lens builder, [0-9]+ tiles marked, auto True, selected unit'
check "3D: deselecting the builder returns to the threat lens" "$L1" '^do lensinfo -> lens threat, [0-9]+ tiles marked, auto True, nothing selected'
check "3D: two pins are added and listed"                     "$L1" '^do pins -> 2 pins \[0: star Iron hills \(3,6\); 1: star Watch the pass \(0,8\)\]'
check "3D: the pins panel lists them"                         "$L1" '^do text:pins -> Map pins .*Iron hills \(3,6\).*Watch the pass \(0,8\)'
check "3D: a pin is renamed and one deleted"                  "$L1" '^do pins -> 1 pins \[0: star The pass \(0,8\)\]'
check "3D: the minimap folds"                                 "$L1" '^do minimap -> .*picture folded'
check "3D: the minimap opens again"                           "$L1" '^do minimap -> .*picture [0-9]+x[0-9]+.*overlaps the bottom panel: False'
check "3D: no faults"                                         "$L1" '^do say -> .*faults 0'
if grep -q "Exception" "$L1"; then echo "FAIL 3D: an exception was logged"; grep -m3 "Exception" "$L1"; fails=$((fails + 1)); else echo "ok   3D: no exceptions"; fi

echo "== run 2: flat map, 1280x720, bright"
L2="$OUT/map-2d.log"
run "$L2" --seed=7 --turns=40 --window=1280x720 --mood=bright --map=2d --do="$INTRO;select:city;frames:3;\
hovercard:1,5;text:hovercard;minimap;minimapclick:0.75,0.7;frames:3;minimapcheck;select:city;frames:2;\
unit:settler;frames:2;lensinfo;hovercard:4,8;text:hovercard;select:none;unit:archer,neutral;lens:threat;lensinfo;\
pin:2,6,Camp;pins;pindel:0;pins;say"
check "2D: the hover card for the capital's tile"            "$L2" '^do text:hovercard -> [A-Z][a-z]+.*Move cost'
check "2D: the minimap is clear of the bottom panel at 1280x720" "$L2" '^do minimap -> minimap at .*overlaps the bottom panel: False'
check "2D: a click on the minimap moves the camera there"     "$L2" '^do minimapcheck -> MOVED'
check "2D: a settler turns the settler lens on"               "$L2" '^do lensinfo -> lens settler, [1-9][0-9]* tiles marked, auto True, selected unit'
check "2D: the hover card gives the settler lens's word"      "$L2" '^do text:hovercard -> .*(city site · score|No city here)'
check "2D: the threat lens marks a raider's reach"            "$L2" '^do lensinfo -> lens threat, [1-9][0-9]* tiles marked'
check "2D: a pin is added and deleted"                        "$L2" '^do pins -> 0 pins'
check "2D: no faults"                                         "$L2" '^do say -> .*faults 0'
if grep -q "Exception" "$L2"; then echo "FAIL 2D: an exception was logged"; grep -m3 "Exception" "$L2"; fails=$((fails + 1)); else echo "ok   2D: no exceptions"; fi

echo "logs in $OUT"
if [ "$fails" -gt 0 ]; then echo "$fails check(s) FAILED"; exit 1; fi
echo "all map checks passed"
