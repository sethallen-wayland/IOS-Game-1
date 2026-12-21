#!/bin/bash
# Checks of the panels group's interface work, through the game itself (four runs, one in each mood):
#   the top bar's breakdowns add up to their totals; a rich tooltip opens on a real hover, locks, and opens a word's tip inside it;
#   the Realm panel's victory bars have one row per met realm; the research search dims and finds; a goal sets the plan;
#   the city panel's arrows switch city and its range is lit; Reports lists every city and unit, sorts, filters and opens;
#   the encyclopedia's search finds an entry, a link in a page opens another, and a right-click opens an entry.
# Pictures of each go to $OUT (default /tmp/ui-check-panels).
#   godot/tools/ui-check-panels.sh [OUT]
set -u
HERE=$(cd "$(dirname "$0")/.." && pwd)
GODOT=${GODOT:-/home/user/tools/Godot_v4.5.1-stable_mono_linux_x86_64/Godot_v4.5.1-stable_mono_linux.x86_64}
OUT=${1:-/tmp/ui-check-panels}
mkdir -p "$OUT"
export VK_ICD_FILENAMES=${VK_ICD_FILENAMES:-/opt/lavapipe/lvp_icd.json}
fails=0
INTRO="press:intro-ok;frames:2;press:intro-ok;frames:2;press:intro-ok;frames:2;press:intro-ok;frames:2"

run() { # mood, script -> the run's output in $LOG
    LOG="$OUT/run-$1.log"
    (cd "$HERE/game" && timeout 900 nice xvfb-run -a -s "-screen 0 1920x1080x24" "$GODOT" --path . -- --seed=7 --turns=40 --window=1600x900 --mood="$1" --do="$2" >"$LOG" 2>&1)
    if ! grep -q "^do " "$LOG"; then echo "FAIL the $1 run did not start (see $LOG)"; fails=$((fails+1)); fi
}
# the result of a step: the text after "->" on its line (the n-th time the step ran)
step() { grep -F "do $1 ->" "$LOG" | sed -n "${2:-1}p" | sed 's/^[^>]*-> //'; }
check() { # name, condition (an extended regex the line must match), step, [nth]
    local got; got=$(step "$3" "${4:-1}")
    if echo "$got" | grep -Eq -- "$2"; then echo "ok   $1"; else echo "FAIL $1"; echo "       step $3 gave: ${got:-nothing}"; fails=$((fails+1)); fi
}
nocrash() {
    if grep -Eq "EXCEPTION|Unhandled exception|faults [1-9]" "$LOG"; then echo "FAIL $1: an exception (see $LOG)"; grep -E "EXCEPTION|Unhandled exception" "$LOG" | head -3; fails=$((fails+1)); else echo "ok   $1: no exceptions"; fi
}

# ---- grim: the breakdowns, the rich tips, the victory bars ----
run grim "$INTRO;breakdown;hoverover:stat-gold;frames:45;richstate;richword;frames:3;richhold;shot:$OUT/tip-nested-grim.png;richclose;\
open:realm;frames:3;victory;shot:$OUT/realm-victory-grim.png;scroll:600;frames:2;shot:$OUT/realm-fame-grim.png;close;\
open:reports;frames:3;shot:$OUT/reports-cities-grim.png;close;open:pedia;frames:3;typein:pedia-search=loyalty;submit:pedia-search;frames:3;shot:$OUT/pedia-grim.png;say"
check "breakdown lines add up to the totals shown" "^all add up: gold" breakdown
check "a real hover opens the gold tip and it locks" "tip 0 \(locked\): Gold: .*Unit upkeep" richstate
check "a word in a locked tip opens its own tip" "tip 1 \(locked\): " richword
check "victory bars: one row per met realm for every victory" "met realms shown ([0-9]+) .*conquest: \1 rows.*league: \1 rows.*lore: \1 rows.*fame: \1 rows" victory
check "victory bars: a next step" "next: Your next step" victory
nocrash grim

# ---- bright: research search and goal; the city panel ----
run bright "$INTRO;open:tech;frames:3;typein:tech-search=boats;frames:3;treesearch:tech;shot:$OUT/tech-search-bright.png;typein:tech-search=;frames:2;\
richtip:tech-navigation;press:goal-navigation;frames:4;treesearch:tech;text:tech-goal;pediaof:tech-bronze;pedia;close;\
open:tech;frames:3;richtip:tech-bronze;richhold;frames:2;shot:$OUT/tech-card-bright.png;richclose;key:Esc;\
open:city;frames:3;citypanel;shot:$OUT/city-bright.png;press:city-next;frames:3;citypanel;press:city-prev;frames:2;citypanel;key:Esc;\
open:reports;frames:3;shot:$OUT/reports-cities-bright.png;close;open:pedia;frames:3;shot:$OUT/pedia-bright.png;close;\
open:realm;frames:3;shot:$OUT/realm-victory-bright.png;close;richtip:stat-gold;richword;richhold;frames:2;shot:$OUT/tip-nested-bright.png;say"
check "research search lights only the matching card" "query \"boats\": 1 of [0-9]+ cards lit \(sailing\)" treesearch:tech 1
check "a goal sets the research plan to a far tech" "goal navigation" treesearch:tech 2
check "the goal is named in the research head" "Goal: Navigation" text:tech-goal
check "right-click on a research card opens its page" "page tech:bronze" pediaof:tech-bronze
check "city panel: the range and worked tiles are lit" "range lit ([0-9]+) of \1; worked lit [1-9]" citypanel 1
first=$(step citypanel 1 | sed 's/^city \([^(]*\) (.*/\1/'); second=$(step citypanel 2 | sed 's/^city \([^(]*\) (.*/\1/'); third=$(step citypanel 3 | sed 's/^city \([^(]*\) (.*/\1/')
if [ -n "$first" ] && [ "$first" != "$second" ] && [ "$first" = "$third" ]; then echo "ok   city next/previous switch city ($first -> $second -> $third)"; else echo "FAIL city next/previous switch city ($first -> $second -> $third)"; fails=$((fails+1)); fi
check "city panel: last built" "Last built: " citypanel 1
nocrash bright

# ---- dusk: Reports ----
run dusk "$INTRO;open:reports;frames:3;reports;shot:$OUT/reports-cities-dusk.png;press:rep-sort-size;frames:2;reports;\
press:tab-units;frames:2;reports;shot:$OUT/reports-units-dusk.png;press:rep-needs-orders;frames:2;reports;press:rep-needs-orders;frames:2;\
press:tab-resources;frames:2;reports;shot:$OUT/reports-resources-dusk.png;press:tab-cities;frames:2;reportsclick:city;key:Esc;\
open:reports;press:tab-units;frames:2;reportsclick:unit;\
open:pedia;frames:3;shot:$OUT/pedia-dusk.png;close;open:realm;frames:3;shot:$OUT/realm-victory-dusk.png;close;richtip:stat-lore;richword;richhold;frames:2;shot:$OUT/tip-nested-dusk.png;say"
check "Reports lists every city" "city rows ([0-9]+) of \1" reports 1
check "Reports sorts by size" "sort size desc" reports 2
check "Reports lists every unit" "unit rows ([0-9]+) of \1 " reports 3
check "Reports' needs-orders filter shows only those units" "unit rows ([0-9]+) of [0-9]+ \(\1 need orders, filter on\)" reports 4
check "Reports lists every stock" "resource rows 4" reports 5
check "a city row opens that city" "panel city, selected city" reportsclick:city
check "a unit row selects that unit" "panel none, selected unit" reportsclick:unit
nocrash dusk

# ---- blighted: the encyclopedia ----
run blighted "$INTRO;open:pedia;frames:3;typein:pedia-search=crossbow;frames:2;pedia;submit:pedia-search;frames:2;pedia;shot:$OUT/pedia-search-blighted.png;\
pedialink;frames:2;pedia;press:pedia-back;frames:2;pedia;press:pl-tech-crossbows;frames:2;pedia;close;\
open:city;frames:3;pediaof:build-warrior;frames:2;shot:$OUT/pedia-blighted.png;close;\
open:reports;frames:3;shot:$OUT/reports-cities-blighted.png;close;open:realm;frames:3;shot:$OUT/realm-victory-blighted.png;close;\
open:city;frames:3;shot:$OUT/city-blighted.png;key:Esc;richtip:stat-fame;richword;richhold;frames:2;shot:$OUT/tip-nested-blighted.png;say"
check "encyclopedia search finds an entry" "listed [1-9][0-9]*; query \"crossbow\"" pedia 1
check "the search's first entry opens on Enter" "page unit:crossbowman" pedia 2
check "a link in a page opens another entry" "followed unit:crossbowman -> " pedialink
check "Back returns to the entry before" "page unit:crossbowman" pedia 4
check "a See also chip opens its entry" "page tech:crossbows" pedia 5
check "right-click on a city panel option opens its entry" "page unit:warrior" pediaof:build-warrior
nocrash blighted

echo "pictures in $OUT"
if [ $fails -eq 0 ]; then echo "ui-check-panels: all checks pass"; else echo "ui-check-panels: $fails FAIL"; exit 1; fi
