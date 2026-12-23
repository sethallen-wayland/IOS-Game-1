#!/usr/bin/env bash
# Checks the diplomacy screens (group "diplo") in the running game: the rivals dropdown lists every met realm and opens their sheet,
# the war sheet opens with its cause line and its Declare button declares, denouncing shows the countdown to cause, the deal
# table's meter moves as gold is added and "What would you want for this?" balances it, the ledger lists a pact, and at
# 1280x720 the ribbon keeps clear of the top bar and the lens tray, and a rival's city opens their sheet. Three runs of the game. Prints ok/FAIL per check; exits 1 on any FAIL.
#   godot/tools/ui-check-diplo.sh            (from the repository root; GODOT may name the Godot .NET executable)
set -u
cd "$(dirname "$0")/../game" || exit 2
GODOT=${GODOT:-/home/user/tools/Godot_v4.5.1-stable_mono_linux_x86_64/Godot_v4.5.1-stable_mono_linux.x86_64}
export VK_ICD_FILENAMES=${VK_ICD_FILENAMES:-/opt/lavapipe/lvp_icd.json}
OUT=$(mktemp -d)
fail=0
ok() { echo "ok   $1"; }
bad() { echo "FAIL $1"; fail=1; }
check() { if grep -qE -- "$2" "$3"; then ok "$1"; else bad "$1  (wanted /$2/ in $3)"; fi; }

INTRO="press:intro-ok;frames:2;press:intro-ok;frames:2;press:intro-ok;frames:2"
# run 1: the rules through the screens, at 1600x900
timeout 900 nice xvfb-run -a -s "-screen 0 1920x1080x24" "$GODOT" --path . -- --seed=7 --turns=40 --window=1600x900 --mood=grim \
  --do="$INTRO;meet;calm;gold:900;learn:trade;frames:3;diplo;press:ribbon-toggle;frames:3;list:ribbon-;press:ribbon-3;frames:4;say;list:access-;\
press:dealtable-3;frames:4;text:deal-meter;press:deal-give-gold-more;press:deal-give-gold-more;press:deal-get-perturn-more;frames:3;text:deal-meter;\
press:deal-give-gold-more;press:deal-give-gold-more;press:deal-give-gold-more;frames:3;text:deal-meter;press:deal-ask;frames:3;text:deal-meter;press:deal-propose;frames:3;diplo;\
opinion:40;press:ribbon-toggle;frames:3;press:ribbon-3;frames:4;press:rival-sheet-full;frames:4;press:pact-3;frames:4;text:ledger;\
press:denounce-2;frames:1;press:denounce-2;frames:3;text:denounce-countdown-2;\
press:war-1;frames:4;list:war-sheet;text:war-sheet-cause;text:war-sheet-opinion;press:war-sheet-ok;frames:4;diplo;say" > "$OUT/run1.txt" 2>&1
R1="$OUT/run1.txt"
grep -E "^do |^  " "$R1" > "$OUT/steps1.txt"
met=$(grep -cE "^  [0-9]+ [a-z]+: met True" "$OUT/steps1.txt" | head -1)
shown=$(grep -m1 "^do list:ribbon- ->" "$OUT/steps1.txt" | grep -oE "ribbon-[0-9]+" | sort -u | wc -l)
# (the first diplo lists every rival once; count from it only)
met=$(awk '/^do diplo ->/{n++} n==1 && /^  [0-9]+ [a-z]+: met True/{c++} END{print c+0}' "$OUT/steps1.txt")
if [ "$met" -gt 0 ] && [ "$met" = "$shown" ]; then ok "rivals dropdown: a row for each of the $met realms met"; else bad "ribbon: $shown emblems for $met realms met"; fi
check "rivals dropdown: a row opens that realm's sheet" "^do say -> .*panel rival" "$OUT/steps1.txt"
check "the rival sheet shows its access tier and temperament" "^do list:access- -> .*access-3" "$OUT/steps1.txt"
m=$(grep "^do text:deal-meter ->" "$OUT/steps1.txt" | sed 's/^do text:deal-meter -> //')
m1=$(echo "$m" | sed -n 1p); m2=$(echo "$m" | sed -n 2p); m3=$(echo "$m" | sed -n 3p); m4=$(echo "$m" | sed -n 4p)
[ "$m1" = "Put something on the table" ] && ok "deal table: empty, it asks for something on the table" || bad "deal table: empty meter says '$m1'"
[ -n "$m2" ] && [ "$m2" != "$m3" ] && ok "deal table: the meter changes as gold is added ('$m2' -> '$m3')" || bad "deal table: meter did not change ('$m2' / '$m3')"
echo "$m4" | grep -q "They would accept" && ok "deal table: asking what they want makes a deal they accept ('$m4')" || bad "deal table: after asking, '$m4'"
check "deal table: Propose strikes the deal (gold a turn in the ledger)" "ledger: .*paid:3:10" "$OUT/steps1.txt"
check "ledger: a signed pact is listed with its turns left" "^do text:ledger -> .*Pact with the Gorrakh \| 30 turns left" "$OUT/steps1.txt"
check "denounce: after two presses the countdown to cause shows" "^do text:denounce-countdown-2 -> You denounced them: cause for war in 5 turns" "$OUT/steps1.txt"
check "war sheet: opens with its parts and buttons" "^do list:war-sheet -> war-sheet .*war-sheet-cause.*war-sheet-opinion.*war-sheet-ok war-sheet-cancel" "$OUT/steps1.txt"
check "war sheet: the cause line (here, a surprise war)" "^do text:war-sheet-cause -> No cause: a surprise war" "$OUT/steps1.txt"
check "war sheet: what each realm met will think" "^do text:war-sheet-opinion -> .*Sylvaren: -40" "$OUT/steps1.txt"
check "war sheet: Declare war declares it" "^  1 elves: met True, tier 1, war True" "$OUT/steps1.txt"
check "run 1 ends without faults" "^done; faults 0" "$R1"

# run 2: the ribbon at 1280x720 keeps clear of the top bar and the lens tray, in the bright dress
timeout 900 nice xvfb-run -a -s "-screen 0 1920x1080x24" "$GODOT" --path . -- --seed=7 --turns=40 --window=1280x720 --mood=bright \
  --do="$INTRO;meet;calm;frames:4;rect:topbar,lenstray,ribbon,hint;list:ribbon-;press:ribbon-toggle;frames:3;press:ribbon-2;frames:4;say" > "$OUT/run2.txt" 2>&1
R2="$OUT/run2.txt"
rects=$(grep -m1 "^do rect:" "$R2" | sed 's/^do rect:[^>]*-> //')
python3 - "$rects" <<'EOF'
import sys
r = {}
for part in sys.argv[1].split():
    k, v = part.split("=")
    r[k] = None if v in ("hidden", "none") else [float(x) for x in v.split(",")]
def hit(a, b): return a and b and a[0] < b[0] + b[2] and b[0] < a[0] + a[2] and a[1] < b[1] + b[3] and b[1] < a[1] + a[3]
rb = r.get("ribbon")
if not rb: print("FAIL 1280x720: the ribbon is not shown"); sys.exit(1)
bad = [k for k in ("topbar", "lenstray", "hint") if hit(rb, r.get(k))]
# the screen lays out in its own units (the top bar spans the whole width), 16:9 like the window
W = r["topbar"][2]; H = W * 720 / 1280
inside = rb[0] >= 0 and rb[1] >= 0 and rb[0] + rb[2] <= W and rb[1] + rb[3] <= H
if bad or not inside: print(f"FAIL 1280x720: the ribbon {rb} overlaps {bad or 'the window edge'}"); sys.exit(1)
print(f"ok   1280x720: the ribbon {rb} keeps clear of the top bar and the lens tray")
EOF
[ $? -eq 0 ] || fail=1
check "1280x720: the dropdown opens and a row opens that realm's sheet" "^do say -> .*panel rival" "$R2"
check "run 2 ends without faults" "^done; faults 0" "$R2"

# run 3: a rival's city opens their realm's sheet, by its button and by a second click on the selected city
timeout 600 nice xvfb-run -a -s "-screen 0 1920x1080x24" "$GODOT" --path . -- --seed=7 --turns=40 --window=1600x900 --mood=dusk \
  --do="$INTRO;meet;$INTRO;calm;frames:3;select:rival-1;frames:3;list:rival-sheet-1;press:rival-sheet-1;frames:4;say;list:rival-sheet;\
text:rival-sheet-state;press:rival-sheet-close;frames:2;select:rival-1;frames:2;tapsel;frames:4;say;press:war-1;frames:4;say" > "$OUT/run3.txt" 2>&1
R3="$OUT/run3.txt"
check "rival city: the sheet below the map has a Their realm button" "^do list:rival-sheet-1 -> rival-sheet-1" "$R3"
check "rival city: the button opens the rival sheet" "^do say -> .*panel rival" "$R3"
check "rival sheet: state, cause, orders and the way to Diplomacy" "^do list:rival-sheet -> .*rival-sheet-state.*rival-sheet-cause.*rival-sheet-orders.*rival-sheet-full" "$R3"
[ "$(grep -c '^do say -> .*panel rival' "$R3")" -ge 2 ] && ok "rival city: a second click on the selected city opens the sheet" || bad "rival city: a second click did not open the sheet"
check "rival sheet: Declare war opens the war sheet" "^do say -> .*panel war" "$R3"
check "run 3 ends without faults" "^done; faults 0" "$R3"

if [ $fail -ne 0 ]; then echo "ui-check-diplo: FAIL (logs in $OUT)"; exit 1; fi
echo "ui-check-diplo: all checks pass"
