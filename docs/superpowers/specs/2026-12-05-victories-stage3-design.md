# Stage 3: ways to win

Date: 2026-12-05. Built on the user's go-ahead ("make the calls and start stage 3").
Every number here was the builder's call.

## Intent

Until now a match ended only by wiping everyone out or by Fame on the last
turn. Stage 3 lets a realm win early by being the best at one thing, so the
systems from stages 1 and 2 become goals and not only sources of Fame, and
so the late game has something to race for and something to stop.

## Approaches considered

1. **Victories read from what already exists (chosen).** Each is a count
   over the current state: first cities held, wonders held, city-state
   allies, techs plus one final project. No new systems, easy to show as
   progress, and the computer player already works toward most of them.
2. A victory-point track with thresholds. Rejected: it is Fame again.
3. A Shadow victory (throw down the Citadel, then survive a last wave).
   Rejected for now: it needs a new wave system and the Citadel often
   falls at 40% of the match, far too early to end it.

## Rules

The first realm to meet any of these wins at once. They are checked after
every action and at the start of every turn.

- **Conquest:** hold the first city of every realm, your own included.
  Rivals need not be wiped out. Closed until every living realm has founded
  a city. Being the last realm alive still wins as before.
- **Wonders:** hold 5 of the 8 wonders. Captured wonders count.
- **League:** be the ally of 60% of the city-states still standing, and at
  least 3. Closed if too few city-states remain.
- **Lore:** learn all 40 techs, then build the Great Work (450 production)
  in any city. Several realms may race for it.
- **Fame:** if no one has won by the last turn, the most Fame wins.

When a realm is one step from a victory, every other realm is told once.

Computer players build the Great Work as soon as they can, and treat a
rival who is one step from winning as a priority target: they will declare
war on it even while fighting someone else.

## Interface

The Realm panel opens with "Ways to win": each victory, its goal, your
progress, and the leading rival's progress if you have met them. The result
screen says how the match was won.

## Left to later

A Shadow victory; switching victories off when starting a match; a
dedicated score screen during play.

## Look and feel pass (after stage 3)

Asked for a look closer to the big-budget games of the genre. The call: an
original dark framed style rather than a copy of any one game.

- Interface: dark lacquer panels with a thin brass trim, cream text, raised
  buttons, gold for the thing that wants attention, vermilion for the main
  action. Resource readouts in the top bar each have their own colour.
- Map: saturated terrain lit from the upper left, shaded mountains, hills
  and trees, deep blue water, dark mist over unexplored land, glossy unit
  tokens, dark city banners, a gold selection ring.
- No rules changed. Everything is still drawn in code; there are no image
  files.
- 2.5D view: the ground is foreshortened (seen from the south, tilt 0.72)
  while peaks, trees, cities, quarters, units and labels stand upright on
  it. Land has a bank and surf where water lies in front of it.
- The world still wraps both ways, but the zoom now stops before the screen
  could show the same place twice.
- Full 3D map (replaces the 2.5D drawing where the device supports it):
  a real scene with a perspective camera looking north at 52 degrees.
  Tiles are octagonal columns with height (sea lowest, hills and mountains
  raised); peaks, pines, hills, houses, walls and quarters are simple solid
  models; units are standing coin pieces on a base in their realm's colour.
  Borders, labels, badges, health bars and markers are drawn flat on top.
  Adds the three.js library. The 2.5D drawing remains as the fallback when
  3D graphics are unavailable, and can be forced with `?flat` in the address.
- Yield icons (own designs, drawn in code): food is a green apple,
  production a hammer, gold a coin, lore an open book, culture a temple
  front, mana a cut crystal, fame a star. They appear in the top bar, the
  city yield tiles, a city's summary line and the map's Yields lens.
- Map badges are pictures, not letters: one glyph per resource, improvement,
  ruin and lair; a quarter shows the icon of the yield it makes (Garrison a
  shield, Harbour an anchor).
- Explore order: any soldier or scout can be told to explore on its own.
  At the start of each turn it moves toward land the realm has not seen.
  It stops by itself when an enemy comes within 2 tiles or when no unknown
  land is left, and says so. Exploring units are left out of "Next unit".
- Units are modelled figures, not coin tokens: axemen, swordsmen with
  shields, spearmen, hooded archers and scouts, robed mages with staffs,
  riders and armoured knights on horses, catapults, covered wagons for
  settlers, builders with hammers, sailing ships and winged drakes. Each
  wears its realm's colour and stands on a disc of that colour; heroes are
  larger with a gold disc, crown and cape. Each people has its own skin tone
  and build (stocky dwarves, tall elves, small halflings, green orcs).
- Cities are built in each people's style: pitched red roofs (Humans), wooden
  spires (Elves), flat stone blocks (Dwarves), dark huts (Orcs), dark spires
  (Dark Elves), stepped pyramids (Lizardfolk), turf burrows (Halflings), pale
  towers (Drakkull). A city grows more buildings with size, has a keep flying
  the owner's flag, and shows walls with corner towers when built.

## Balance after stage 3

The peaceful world left the warlike and magic realms behind (first run:
Orcs 4, Dark Elves 7, Drakkull 0 wins of 60 seats; Lizardfolk 31). Retuned:

- Warhost: also +1 food and +1 production in every city.
- Magocracy: also +1 lore in every city.
- Drakkull: Eyrie +1 mana and +3 production; capital +2 production, +2 lore.
- Dark Elves: Black library +3 lore; capital also +2 culture, +1 production.
- Lizardfolk: Spawning pool housing +2 (was +3).
- Computer Orcs and Drakkull take economic policies first.

Final 120 Small matches: Humans 15, Elves 17, Dwarves 20, Orcs 14,
Dark Elves 14, Lizardfolk 17, Halflings 12, Drakkull 11 wins of 60 seats
each (all within 12.5% to 50%). Victories: fame 79, wonders 22, lore 13,
league 6, conquest 0.

## Healing

Units and cities already healed quietly; this makes it a visible system and
adds to it.

- A unit that neither moves nor attacks in a turn heals at the start of its
  next: +10 in the field, +15 in its own lands, +20 in its own city, +30 in a
  city with a Garrison quarter. Promotions, the Horn of the Vale and the
  Saurian's wet ground add on top, as before.
- Heal order: the unit rests (is skipped) until it is at full health, then
  wakes and asks for orders. An enemy within 2 tiles also wakes it.
- A city repairs +20 a turn, +10 behind Walls, +10 with a soldier inside.
  It repairs nothing in a turn after it was attacked.
- The unit and city views say how much will be regained and why; green
  numbers rise over healed units and repaired cities at the start of a turn.

## iOS set-up

The game ships to iPhone and iPad as a native wrapper around the web build
(Capacitor 7, Xcode project in `ios/`, iOS 14 and later). Chosen over a
rewrite because the whole game already runs in a web view, 3D included.
The installed app draws under the status bar, locks page scrolling, and
gives haptic taps on moves, attacks, building and end of turn. The bundle
identifier is a placeholder (`com.example.meridian`) until the owner picks
one. The project was generated on Linux and has not been built in Xcode.

## No turn limit (my call, on the request "remove the turn timer")

There was never a clock on a turn; the only timer was the turn limit shown in the top bar ("Dawn · 12/160"), which ended the match by Fame.

- Matches a person plays are `endless`: they run until someone wins by Conquest, Wonder, League or Lore, or is the last realm standing. Saved matches in progress are switched over when resumed.
- The top bar and the scores panel show the age and the turn number only. The new game screen says "no turn limit".
- `maxTurns` stays in the state because it paces the five ages and the dark power's arrival. After the fifth age the match stays in it.
- Fame stays as the running score in the top bar and the standings, but no longer decides a played match.
- Computer-only matches (the simulation and balance tests) keep the limit and the Fame ending, so the balance figures above still describe them. Balance without the limit has not been measured.

## Orders, tips and the End Turn button (my calls, on the playtest list)

- **Status tips.** The sheet for a selected unit of yours says what it needs in one line: needs orders (with a settler and a builder version), no moves left, skipped, asleep, exploring. A city's sheet says what it is producing and how long is left, or that nothing is in production. Buttons carry hover text on desktop.
- **End Turn guides you.** While anything still needs you, the End Turn button names the next thing ("Unit needs orders", "Choose research", "Choose production", "City can strike", "Promotion ready", "Choose a policy", "Choose government") and takes you to it: units first, then the rest. It reads "End Turn" only when nothing is left. An "End anyway" button sits beside it while something is waiting (Shift+Enter on a keyboard). This replaces the old "N need you · End?" second tap and the Next unit button (N still steps through units).
- **Sleep.** Every unit, builders and settlers included, has Sleep: it stays put and stops asking for orders until you wake it, move it, or an enemy soldier comes within two tiles. A sleeping soldier digs in as before, so Sleep replaces the Fortify button. Wake is a new `wake` action. "Skip turn" passes for this turn only.
- **Swap.** When a unit or city of yours shares its tile with others of yours, a Swap button steps through them (soldiers, then civilians, then the city).
- **Production on the map.** Each of your cities shows what it is producing and the turns left under its name; a gold "Choose production" tag when idle.
- **Rest.** The Heal button from the healing pass is now "Rest · +N", N being what the unit regains each turn where it stands. It rests until back to full health, then wakes. Healing already costs the turn: a unit that moves or attacks does not heal.

**Fortify kept (asked for after the first pass).** Soldiers have both orders. Fortify digs in and keeps watch: the unit wakes when an enemy soldier comes within two tiles. Sleep stays asleep even then, until woken or moved. Civilians have Sleep only. Resting units keep watch like fortified ones. Both orders build the same defence bonus, since that comes from standing still.

**Drake riders made visible (playtest report: "Drakkull don't get their drake rider").** The rule was working but hidden: a Drake rider has to be trained, needs Riding, and did not appear in the build list until then. Drakkull cities now always list the Drake rider (greyed with the reason) and show a line with riders held, the limit, and whether this city is near a mountain. The race text now says "Once Riding is known, train one…". No free rider is handed out on founding: a strength-45 flyer on turn one would swamp the early game.

**Race unlocks on the research tree (my call on "make the tech tree say the race specific unlocks").** Each research box now carries a gold-starred line for anything only your race gets from it: the race's own units (with what makes them different) and its own building (with what it replaces and gives). Units a race has from the start are listed above the tree. It shows your own race only; rivals' unlocks are not shown.

## Trade between realms (my calls, on "let races trade gold and resources, maybe with trader units/routes")

- **What changes hands:** gold and the stockpiled resources (horses, iron, starmetal), resources in lots of 5. Luxuries, mana and anything paid per turn are not tradable yet.
- **Who can trade:** two realms that have met and are at peace; the one proposing needs the Trade research. One deal a turn with each realm.
- **Routes instead of trader units:** the existing trade routes carry the trade. If either realm runs a route to a city of the other, computer players deal at fair value; with no route between you they want a quarter more. No new trader unit: it would be one more piece to move every turn for the same effect.
- **Prices:** base worth is 8 gold per horse or iron and 14 per starmetal. A computer player values a resource half again more when it holds under 5, half when it holds 15 or more, and asks double for a lot that would leave it under 5. The Realm panel quotes its price on Buy and Sell buttons under each rival.
- **Computer players:** buy a lot when their army needs a resource they have none coming in of, and sell from a store of 15 or more. With each other they settle at once; to a person they send an offer that waits one round in the Realm panel (Accept trade / Decline) and shows as a notice. They ask a person again no sooner than ten turns later.
- **Engine:** actions `trade` (propose) and `deal` (answer); waiting deals live in `state.deals`; war between two realms drops their deals.

**Balance with trading (120 small matches, computer players only, turn limit on).** Wins per 60 seats: Humans 14, Elves 17, Dwarves 13, Orcs 19, Dark Elves 16, Lizardfolk 19, Halflings 12, Drakkull 10. Every race is inside the 12.5%–50% band. Endings: Fame 80, Wonder 26, Lore 10, League 4, Conquest 0.

## Drakkull buff and the 1,000-turn cap (asked for after the trading pass)

- **Buff:** Drake riders cost 95 production and 30 mana (were 110 and 40); every Drakkull city within 2 tiles of a mountain makes +1 production.
- **Cap:** a played match (`endless`) ends by Fame after turn 1,000 (`TURN_CAP`). Ages keep their old pace.
- **Long matches, 40 small computer-only games:** none passed turn 193 (shortest 96, most 155–185). Endings: Lore 28, Wonder 11, League 1; no Fame, no Conquest. The cap is a safety net; Lore is what ends a long match. Wins per 20 seats: Drakkull 8, Elves 6, Orcs 6, Dark Elves 6, Humans 5, Dwarves 4, Lizardfolk 3, Halflings 2.
- **Standard check with the buff, 120 small games under the old limit:** wins per 60 seats: Orcs 19, Lizardfolk 18, Drakkull 16, Dark Elves 15, Humans 14, Elves 14, Dwarves 14, Halflings 10. All inside the 12.5%–50% band. Endings: Fame 73, Wonder 29, Lore 14, League 4.

## Playtest feedback pass (my calls)

Feedback: every loss read "finished the Great Work" with no reason; Dark Elf units disbanding with a one-second notice; no notice of a war that cost a city; unknown map icons ("the pepper"); mountains have nothing to do; Drake riders are fine as they are.

- **News that must be dismissed.** Log entries can be marked `alert`. War declared on you, a city of yours falling, a city sacked, units disbanded for unpaid upkeep, a rival one step from victory, and peace or trade offers now open a News panel at the start of your turn that stays until dismissed. A city falling is now told to the loser (it was only told to the captor).
- **Bug fixed.** The turn-start message only looked at entries stamped with the new turn number, so anything rivals did after your move (declaring war included) was never shown. News is now everything since the last entry you saw.
- **History.** The bell panel lists the last 120 entries for you with their turn, alerts in gold, tap to go to the place, and a Clear button. The log keeps 240 entries (was 60). Ordinary messages stay on screen about four seconds (was two and a half).
- **Upkeep warning.** When gold or mana will run out next turn, the bell carries a warning before units disband. The disband message now says which of the two ran out.
- **Why a match ended.** The result screen names the victory and the turn, and explains in a sentence how that victory is won and how to stop it.
- **Lore victory slowed.** The Great Work costs 900 production (was 450), and the one-step warning says what the rival still has to do.
- **Map key.** Menu → Map key shows every resource, improvement and place picture with its name and use. Tapping a tile with a resource says what kind it is and how to improve it. (The "pepper" is Spice, a luxury.)
- **Mountains.** A city within 2 tiles of a mountain can build the Deep mine (+2 production, needs Bronze) and the Cloud Forge wonder (+4 production, +2 culture, needs Iron Working).
- **Drake riders:** left as they are.

**Balance after the feedback pass.**
- First run (Great Work 900, Deep mine, Cloud Forge), 120 small games under the old limit: Halflings fell to 7 of 60, under the 12.5% floor; Drakkull rose to 21. Endings: Fame 73, Wonder 43, League 3, Lore 1.
- Fix: Halfling cities make +1 food and +1 gold ("Kitchen gardens").
- Re-run: wins per 60 seats: Drakkull 19, Lizardfolk 17, Dwarves 16, Dark Elves 16, Elves 15, Orcs 15, Halflings 12, Humans 10. All inside the band. Endings: Fame 72, Wonder 41, League 6, Lore 1.
- Long matches (40 games, 1,000-turn cap, before the Halfling fix): Lore 25, Wonder 14, League 1; median end turn 177, longest 206. Doubling the Great Work delays the end only slightly.
