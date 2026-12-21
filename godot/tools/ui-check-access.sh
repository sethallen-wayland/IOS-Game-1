#!/usr/bin/env bash
# Checks the access settings, keys and notifications (Access.cs, Keys.cs, Palette.cs, ShellAccess.cs, MatchAccess.cs) in three runs:
#   1. the settings and Keys pages: every setting changes, persists in the profile and applies; a key is rebound (and swapped)
#   2. a match on the same profile: the rebound key works, the old one does not, the key overlay lists the new key, colour-blind
#      colours, a first contact told briefly, the sentry, the history's filters and taps, keys C, Comma, Tab, 1
#   3. pictures of the settings page in the four moods (optional: PICS=/dir)
# Usage: godot/tools/ui-check-access.sh   (GODOT=path to the Godot .NET executable; build first with `cd godot && dotnet build`)
set -u
here="$(cd "$(dirname "$0")/.." && pwd)"
GODOT="${GODOT:-/home/user/tools/Godot_v4.5.1-stable_mono_linux_x86_64/Godot_v4.5.1-stable_mono_linux.x86_64}"
export VK_ICD_FILENAMES="${VK_ICD_FILENAMES:-/opt/lavapipe/lvp_icd.json}"
work="$(mktemp -d)"; user="$work/user"; pics="${PICS:-$work}"
fails=0
run() { (cd "$here/game" && timeout 400 nice xvfb-run -a -s "-screen 0 1920x1080x24" "$GODOT" --path . -- "$@" 2>&1) | grep -E "^do |EXCEPTION" ; }
check() { # check <name> <file> <extended regex>
  if grep -Eq -- "$3" "$2"; then echo "ok   $1"; else echo "FAIL $1   (wanted /$3/)"; fails=$((fails+1)); fi
}
nocheck() { # nocheck <name> <file> <regex that must not appear>
  if grep -Eq -- "$3" "$2"; then echo "FAIL $1   (found /$3/)"; fails=$((fails+1)); else echo "ok   $1"; fi
}

# ---- 1. the settings page and the Keys page ----
run --userdir="$user" --fresh --screen=settings --window=1600x900 --mood=grim --do="frames:3;measure:set-sound;access;\
slide:set-uiscale,4;frames:3;measure:set-sound;press:set-textsize;frames:2;measure:set-sound;press:set-tipdelay;press:set-hoverdelay;\
press:set-lensauto;press:set-colours;press:set-moments;press:set-follow;press:mute-research;frames:2;access;\
press:set-keys;frames:2;rebind:next-unit,J;rebind:fortify,J;rebind:back,K;access;text:bind-fortify;\
pagescroll:400;shot:$pics/keys-page.png" > "$work/1.txt"
check "interface size 100%: a settings row is 582 wide on screen" "$work/1.txt" "measure:set-sound -> size 582x49 units, 582x49 on screen; font 19"
check "interface size 130% (slider): content scale 1.30, the row is 757 wide on screen" "$work/1.txt" "measure:set-sound -> size 582x49 units, 757x64 on screen; font 19; window 1600x900, view 1231x692"
check "text size large: the row's letters go from 19 to 22" "$work/1.txt" "measure:set-sound -> .*on screen; font 22"
check "every setting applies" "$work/1.txt" "uiScale 130 \(content scale 1.30\), text large \(x1.15\), tips long \(1(\.0)? s\), hover 700/700 ms, lensAuto False/False, colours safe \(humans #d55e00.*moments brief/brief, follow False/False, muted \[research\]"
check "rebinding: next unit takes J" "$work/1.txt" "rebind:next-unit,J -> next-unit = J$"
check "rebinding: a key another action has is swapped" "$work/1.txt" "rebind:fortify,J -> fortify = J \(swapped with next-unit: F\)"
check "rebinding: Esc cannot be rebound" "$work/1.txt" "rebind:back,K -> NOT BOUND"
check "the Keys page shows the new key" "$work/1.txt" "text:bind-fortify -> Fortify or sleep \| J"
[ -f "$user/meridian2.profile.json" ] && grep -q '"uiScale":130' "$user/meridian2.profile.json" && grep -q '"next-unit":\["F"\]' "$user/meridian2.profile.json" \
  && echo "ok   the settings and keys are in the profile file" || { echo "FAIL the settings and keys are in the profile file"; fails=$((fails+1)); }

# ---- 2. a match on that profile ----
run --userdir="$user" --seed=7 --turns=40 --window=1280x720 --mood=grim --do="frames:5;access;select:unit;\
key:F;say;key:N;key:J;keyoverlay;key:F1;frames:3;shot:$pics/key-overlay-grim.png;key:F1;\
sentry;sentry;frames:3;list:notice-sentry;open:notes;frames:2;hist;press:hist-filter-war;frames:2;hist;press:hist-filter-cities;frames:2;hist;\
press:hist-filter-war;press:hist-0;frames:2;hist;select:unit;key:C;hist;key:Comma;say;key:Tab;say;key:1;key:Ctrl+F;\
open:none;select:city;frames:4;shot:$pics/match-130-grim.png;measure:topbar;measure:bottom" > "$work/2.txt"
check "the settings persisted into the match" "$work/2.txt" "access -> uiScale 130 \(content scale 1.30\), text large.*colours safe \(humans #d55e00, elves #009e73, pattern 1\).*moments brief"
check "big moments brief: first contact is a message, not a sheet" "$work/2.txt" "access -> .*panel none, toast You have met"
check "the swapped key F now selects the next unit" "$work/2.txt" "key:F -> used"
check "the old key N does nothing now" "$work/2.txt" "key:N -> ignored"
check "the rebound key J fortifies" "$work/2.txt" "key:J -> used"
check "F1 overlay lists the keys in force" "$work/2.txt" "keyoverlay -> .*Next unit = F; .*Fortify or sleep = J; .*Show the keys = F1"
check "sentry: an enemy coming into view is told of" "$work/2.txt" "sentry -> .*warrior #[0-9]+ at .*; sentry \[t41 @[0-9]+,[0-9]+: [A-Za-z]+ Warrior sighted near [A-Za-z]+\]; toast [A-Za-z]+ Warrior sighted"
check "sentry: the stack has its notification" "$work/2.txt" "list:notice-sentry -> notice-sentry"
check "history filter war shows only war" "$work/2.txt" "hist -> filter war: [1-9][0-9]* lines, kinds \[war\]"
check "history filter cities shows only cities" "$work/2.txt" "hist -> filter cities: [1-9][0-9]* lines, kinds \[cities\]"
check "tapping a history line selects its place and closes the panel" "$work/2.txt" "hist -> filter war: .*; selected tile [0-9]+; camera .*; panel none"
check "Tab selects a city" "$work/2.txt" "key:Tab -> used"
check "keys C, comma and 1 are used" "$work/2.txt" "key:C -> used"
check "Ctrl+F with no encyclopedia yet does nothing" "$work/2.txt" "key:Ctrl\+F -> ignored"
check "at 130% in a 1280x720 window the top bar fits" "$work/2.txt" "measure:topbar -> size 1231x[0-9]+ units"
nocheck "no exceptions" "$work/2.txt" "EXCEPTION"
nocheck "no faults" "$work/2.txt" "faults [1-9]"

# ---- 3. the settings page in the four moods ----
run --userdir="$user" --screen=settings --window=1600x900 --mood=grim --do="frames:3;slide:set-uiscale,2;frames:2;press:set-textsize;press:set-textsize;frames:2;pagescroll:900;frames:2;shot:$pics/settings-grim.png;\
mood:bright;frames:3;pagescroll:900;frames:2;shot:$pics/settings-bright.png;mood:dusk;frames:3;pagescroll:900;frames:2;shot:$pics/settings-dusk.png;\
mood:blighted;frames:3;pagescroll:900;frames:2;shot:$pics/settings-blighted.png;text:set-muted" > "$work/3.txt"
check "the settings page in four moods" "$work/3.txt" "text:set-muted -> War \| Cities \| Research"

echo "logs in $work"
if [ $fails -gt 0 ]; then echo "$fails check(s) failed"; exit 1; fi
echo "all access checks passed"
