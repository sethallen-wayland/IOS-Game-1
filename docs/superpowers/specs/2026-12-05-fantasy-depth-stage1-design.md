# Meridian stage 1: fantasy races and a deep city economy — design

Supersedes the rules in `2026-12-04-civ-strategy-game-design.md`. That
document's sections on the shop, ads, profile, storage, purchase stand-ins
and project layout still stand unless changed here.

## Intent and why

The owner wants the game to become **very complex**, taking gameplay
inspiration from large civilization games, and to move to a **classic high
fantasy** setting (in the spirit of Lord of the Rings, with elements of
Elder Scrolls and Eragon) where **fantasy races replace historical
civilizations**. Graphics are explicitly out of scope for now. The owner
is also interested in publishing on Steam later.

The work is split into three stages, each playable on its own:

1. **Deeper cities and economy, with the eight races** (this document).
2. A living world: heroes, spells, a rising dark power, ruins and
   artifacts, city-states, raiders, diplomacy, wonders, governments.
3. Several ways to win, and computer players that pursue them.

## Decisions the owner made

- Gameplay depth first; graphics later. The current code-drawn look
  stays, apart from the tile shape.
- Larger maps, octagonal tiles, and a world that wraps both ways.
- Fantasy races instead of civilizations.
- Each race shares the common rules but **breaks exactly one of them**,
  and also has unique units and a unique building.
- The dragon-rider race is named **Drakkull**.

## Designer's calls (the owner can overrule any of these)

- **PC leads, phone follows.** The owner did not answer this; the
  designer chose it because a game this deep needs screen space. Stage 1
  keeps the portrait touch interface working and adds a landscape layout
  with mouse and keyboard.
- Roster: Humans, Wood Elves, Dwarves free; Orcs, Dark Elves, Lizardfolk,
  Halflings, Drakkull paid. Prices and shop behaviour are unchanged; the
  product ids become `race.<id>`.
- Only shared-tradition fantasy is used: no names, places, creatures or
  terms specific to any book, film or game.
- All numbers below are starting values. The builder tunes them with the
  simulation, keeping the structure.

## Goals

- Matches run 120 to 250 turns depending on map size; a Duel is one
  sitting, larger maps are played across several with save and resume.
- Cities are built up over time through a production queue, worked
  tiles, quarters placed on the map, and limits on growth.
- Six yields, each with a real use in this stage.
- Eight races that play differently because each breaks one rule.
- A deeper military: unit classes, strategic resources, upgrades,
  promotions, zones of control, and cities that defend themselves.
- Computer players that use every system in this stage, for every race.
- The same engine guarantees as before: pure, seeded, plain-JSON state,
  every change through `applyAction`.

## Non-goals (stage 1)

- Any graphics overhaul beyond the octagon tile shape: no animation
  work or new art.
- Heroes, spells, the dark power, ruins, city-states, raiders, diplomacy,
  wonders, governments and policies, trade routes (all stage 2).
- Victory types other than Fame and conquest (stage 3).
- Steam packaging, the Capacitor wrap, real payments, multiplayer.
- Migrating saved matches: a save from the old rules is discarded.

## Anti-goals

- Complexity the player cannot see. Every limit (housing, contentment,
  upkeep, resource shortage) must show its cause where it bites.
- A race that is a reskin. If removing its rule-breaker would not change
  how you play it, it has failed.
- Pay-to-win, and resemblance to any existing game's names or numbers.

## Approaches considered

How different should the races be?

1. **Same rules, strong traits.** Easy to balance; races feel like
   variations.
2. **Each race has its own rules.** Most distinctive; several times the
   balance and computer-player work.
3. **One rule-breaker each.** Shared rules, each race breaks exactly one,
   plus unique units and a building. **Chosen by the owner.**

How to build it: the rules engine is rewritten in place (same files and
boundaries), because production queues, six yields and city combat touch
every part of it. The interface, platform layer and profile are adapted,
not rewritten.

## The game

### Match and map

| Map | Size | Tiles | Players | Free towns | Turns | Offered on |
|---|---|---|---|---|---|---|
| Duel | 40×26 | 1,040 | 2 | 4 | 120 | phone, PC |
| Small | 56×36 | 2,016 | 4 | 7 | 160 | phone, PC |
| Standard | 72×46 | 3,312 | 6 | 10 | 200 | PC |
| Large | 88×56 | 4,928 | 8 | 14 | 250 | PC |

The owner asked for larger maps, octagonal tiles and a world with no
edges.

- **Octagons.** Tiles are drawn as regular octagons. Each touches eight
  neighbours: four across shared edges and four diagonally across the
  small squares that octagons leave at their corners. Diagonals count as
  1 everywhere, as before, so the rules are unchanged by the shape. The
  small squares are decoration in this stage (drawn as terrain blended
  from their four neighbours); giving them a gameplay role is a stage 2
  question.
- **Wraps both ways.** Going off the east edge enters from the west, and
  off the north enters from the south, at the same position along the
  other axis. There are no edges or corners: distance, movement, sight,
  borders, map generation and scrolling all work across the seams, and
  the map scrolls endlessly.

A match is divided into five equal ages: Dawn, Kingdoms, Steel, Lore,
Legends. Ages no longer gate techs; they pace Fame awards and are shown
in the interface.

Terrain: grassland (2 food), plains (1 food 1 production), desert (none),
tundra (1 food), forest (1 food 1 production; a feature on grassland,
plains or tundra), marsh (1 food; feature; costs 2 to enter), hills (+1
production on the base; costs 2), mountain (impassable, unworkable),
coast (1 food 1 gold), ocean (1 food). A tile may be marked **river**:
+1 gold, counts as fresh water, and entering a river tile from a
non-river tile costs all remaining move points unless a road is on it.

Resources, each revealed and usable only with its tech:

| Kind | Resources | Effect |
|---|---|---|
| Bonus | grain, game, fish, stone | extra tile yield when improved |
| Luxury | gems, silk, wine, spice, pearls, incense | +1 contentment each (see below) |
| Strategic | horses, iron, starmetal, crystal | needed to train or upgrade certain units |

Map generation keeps the earlier guarantees (capitals on open land,
mutually reachable by land, at least 8 tiles apart) and adds: each capital
has fresh water, two bonus resources and one luxury within 2 tiles, and
horses or iron within 5. Start sites are
fitted to the race, adjusting terrain if needed: Dwarves and Drakkull
have a mountain within 2, Lizardfolk have coast or marsh within 2, Wood
Elves have at least four forest tiles within 2.

### Yields

| Yield | Pooled? | Use |
|---|---|---|
| Food | per city | Growth |
| Production | per city | The city's build queue |
| Gold | empire | Unit and building upkeep, rushing production, upgrading units, buying tiles |
| Lore | empire | Research |
| Culture | per city | Claims new border tiles one at a time |
| Mana | empire | Training and upkeep of arcane units; some race abilities |

### Cities

- A city starts with the 8 tiles around it. **Culture** accumulates in
  each city; at 10 + 6 × (tiles claimed so far) it claims the best
  unowned tile within 3. Tiles within 3 can also be bought for
  30 + 10 × distance gold.
- Each population works one owned tile within 3, assigned automatically
  under a per-city **focus** the player sets: balanced, food, production
  or gold. The centre tile is always worked and yields at least
  2 food, 1 production, 1 gold, and always adds 2 lore and 1 culture.
  A capital's centre adds a further +1 production, +2 gold, +1 lore,
  +1 culture. Mana comes only from Sanctums and crystal wells (but see
  Dark Elves).
- **Growth:** each population eats 2 food. Surplus fills a store;
  reaching 12 + 6 × size adds one population.
- **Housing** caps size. A city has 2 housing, +3 with fresh water or +1
  on the coast, +0.5 per farm, pasture or fishing boats, plus buildings.
  Within 1 of the cap growth is halved; at the cap it stops.
- **Contentment:** a city needs 1 contentment per 2 population above 2.
  Each distinct luxury the empire has improved supplies +1 to up to four
  cities (the neediest first); buildings supply more. Balance below zero:
  −15% to all that city's yields per missing point; at −3 or worse the
  city is in **unrest**: no growth and nothing is built.
- **Production queue:** up to five items; production flows into the
  first. Overflow carries to the next. An item can be rushed for 3 gold
  per remaining production (4 for quarters, never for settlers).
  Removing an item keeps its progress if it is queued again.
- **Founding:** a Settler founds a city at least 4 tiles from any other.
  Training a settler costs the city one population (size 2+).

### Quarters

A quarter is built through the queue and placed on an owned, unimproved,
open tile within 3 of its city. A city may hold one quarter per 3
population (1 at size 1–3, 2 at 4–6, and so on), one of each kind. The tile
can no longer be worked; instead the quarter always produces its base,
adjacency and building yields for the city with no population needed.
A quarter can be **pillaged**: it and its buildings produce nothing
until repaired through the queue for a quarter of its cost.

| Quarter | Cost | Base | +1 for each adjacent | Buildings (in order) |
|---|---|---|---|---|
| Academy | 60 | 1 lore | mountain; +0.5 per forest | Library (+2 lore), College (+4 lore) |
| Market | 60 | 1 gold | river tile, Harbour; +0.5 per quarter | Bazaar (+3 gold), Counting house (+5 gold) |
| Forge | 60 | 1 production | mine, quarry; +0.5 per hills | Workshop (+2 production), Foundry (+4 production) |
| Sanctum | 60 | 1 mana | marsh, crystal; +0.5 per forest | Shrine (+2 mana), Spire (+4 mana) |
| Plaza | 60 | 1 culture | quarter, city centre | Theatre (+2 culture), Great hall (+4 culture, +1 contentment) |
| Garrison | 60 | — | — | Barracks (+25% experience for land units trained here), Armoury (+1 of each strategic resource per turn) |
| Harbour | 60 | 1 gold, 1 food | fish, pearls, city centre | Lighthouse (+1 food on coast tiles, +1 housing), Shipyard (+25% production for ships) |

The Harbour is placed on coast and lets the city build ships and units
embark. Adjacency is rounded down per quarter and shown before placing.

City-centre buildings: Granary (+1 food, +2 housing), Monument (+2
culture), Walls (see city combat), Watermill (river city; +1 food +1
production), Tavern (+1 contentment), Aqueduct (+2 housing; +4 instead
if the city has no fresh water). Each building costs 1 gold upkeep per
turn; Walls cost none.

### Builders and improvements

A **Builder** (50 production) has 3 charges. Each charge instantly places
one improvement on an owned tile, given the tech:

| Improvement | On | Yield |
|---|---|---|
| Farm | grassland, plains, grain | +1 food (+1 more on grain) |
| Mine | hills, iron, starmetal, gems | +1 production (+1 gold on gems) |
| Lumber camp | forest | +1 production |
| Pasture | horses | +1 production |
| Camp | game | +1 food +1 gold |
| Quarry | stone | +1 production; +1 gold |
| Plantation | silk, wine, spice, incense | +2 gold |
| Fishing boats | fish, pearls (built by an embarked builder) | +1 food (+2 gold on pearls) |
| Crystal well | crystal | +2 mana |
| Road | any open land | half move cost; cancels river crossing |

A builder can also clear a forest or marsh (one charge; the forest gives
the nearest city 20 production once). Improvements can be pillaged by an
enemy military unit ending its move there (it heals 25).

### Research

About 40 techs in five tiers; a tech needs one or two named
prerequisites. Costs by tier: 25, 60, 120, 200, 300 lore. The player
always has a research target; the interface offers a queue by choosing a
distant tech and filling in the path. The builder authors the full tree
from this skeleton, placing every unit, building, quarter, improvement
and resource in this document exactly once:

| Tier | Techs (unlocks) |
|---|---|
| 1 | Farming, Herding (pasture, horses), Mining (mine, quarry), Foraging (camp), Sailing (fishing boats, embarking), Runes (Academy), Woodcraft (lumber camp, scouts' forest bonus), Rites (Sanctum, crystal) |
| 2 | Bronze (spearman, iron revealed), Archery, Masonry (walls), Trade (Market, plantation), Riding (horseman), Storytelling (Plaza, monument), Shipbuilding (Harbour, galley), Irrigation (watermill, granary) |
| 3 | Iron working (swordsman), Engineering (catapult, aqueduct, roads), Guilds (Forge, bazaar), Scholarship (library), Enchanting (mage, shrine), Drill (Garrison), Cartography (ocean travel), Brewing (tavern) |
| 4 | Steel (knight needs iron), Siegecraft (trebuchet), Crossbows, Banking (counting house), Academies (college), Starmetal (starmetal revealed), Navigation (warship), Theatre |
| 5 | Plate (champion needs starmetal), Arcana (archmage, spire), Foundries, Great halls, Ballistics (stronger city strike), Admiralty (shipyard, man-of-war), Tactics (pikeman), Lore of ages (+10% lore) |

### Start, stacking and upkeep

- Each player starts with a Settler and a Warrior on their start site,
  50 gold and no techs. Their first city is their capital. Units belong
  to the empire, not to a city.
- A tile holds at most one military unit and one civilian. A new unit
  appears on the city centre or, if its slot is taken, the nearest free
  owned tile; if there is none the item waits in the queue.
- **Free towns** are neutral size-3 cities with no walls and a Warrior
  garrison (a Spearman from the Steel age). They do not grow or build.
- **Unpaid upkeep:** if gold is 0 and income is negative at the start of
  a turn, the unit with the highest upkeep farthest from a city disbands,
  repeating until income is not negative. Mana works the same way for
  whatever is paid in mana.
- **Embarking:** with Sailing, a land unit may step from land onto
  coast, ending its move. Embarked units have strength 10, move 3 and
  cannot attack; ocean needs Cartography. A Harbour is needed only to
  build ships.

### Units

Every unit has 100 health, strength, move points, a class, gold upkeep
per turn, and experience.

| Class | Tier 1 | Tier 2 | Tier 3 | Notes |
|---|---|---|---|---|
| Melee | Warrior 20 | Swordsman 36 (iron) | Champion 55 (starmetal) | |
| Anti-cavalry | Spearman 25 | Pikeman 45 | — | +50% against cavalry |
| Ranged | Archer 15 / ranged 25, range 2 | Crossbowman 25 / 40 | — | no counter-damage when shooting |
| Cavalry | Horseman 34, move 4 (horses) | Knight 50, move 4 (horses, iron) | — | ignores zones of control |
| Siege | Catapult 20 / ranged 35, range 2 | Trebuchet 30 / ranged 50, range 2 | — | +100% against cities, −50% against units; cannot move and fire |
| Scout | Scout 10, move 3 | Ranger 20 / ranged 20, move 3 | — | sees 3; no move penalty in forest or hills |
| Arcane | Mage 15 / ranged 35, range 2 (30 mana to train, 2 mana upkeep) | Archmage 20 / ranged 55 | — | ignores terrain defence bonuses |
| Naval | Galley 30 | Warship 40 / ranged 45, range 2 | Man-of-war 55 / ranged 60 | sea only |
| Civilian | Settler, Builder | | | captured if an enemy enters the tile |

Production costs rise from 40 (tier 1) through 90 to 160; upkeep is 1, 2,
3 gold. **Strategic resources** are a stockpile: each improved source
gives +1 per turn (cap 20); the unit in brackets costs 5 of it to train.
**Upgrading** a unit to the next tier in its class costs gold equal to
half the new unit's production cost, inside own borders, with the tech
and resources.

**Zones of control:** a unit that enters a tile next to an enemy melee,
anti-cavalry or cavalry unit must stop. Cavalry and scouts ignore this.

**Combat** uses the difference in strength, so numbers stay meaningful
as units grow:

```
difference = attackerStrength − defenderStrength   (after modifiers)
damageToDefender = round(30 × 1.04^difference)
damageToAttacker = round(30 × 1.04^(−difference))   # melee only
```

Modifiers add to strength: wounded −1 per 10 health lost; defender in
forest, marsh or hills +3; defender on a river tile struck by a melee
attacker standing on a non-river tile +5; fortified (did not move last turn) +3, or +6 after two
turns; each other friendly unit next to the target +2 to the attacker
(flanking); class bonuses as percentages above. The outcome is previewed
before confirming. A melee attacker that kills moves in.

**Experience and promotions:** fighting gives experience (more for
kills). At 15, 45, 90 a unit gains a level, heals 50 and picks one of two
promotions for its class from a four-promotion set (at the third level the unit takes either promotion it passed over;
for example, melee:
*Shield wall* +7 defending against ranged, or *Battle cry* +7 attacking
unfortified units; then *Tortoise* +10 defending against ranged, or
*Zeal* +7 when next to no friendly unit). The builder authors a set per
class in this pattern.

**Cities in combat:** a city has 200 health and a strength equal to its
strongest garrisoned unit, or 10 + 2 × size, whichever is higher. With
Walls it has +100 health and a ranged strike each turn (range 2, strength
of its best ranged unit ever trained, at least 15) that the owner aims.
A city heals 20 per turn when not attacked that turn. An attack on a
city centre always strikes the city, never the unit garrisoned there;
a melee attack on a city takes counter-damage from the city's strength.
A melee unit that attacks a city at 0 health captures it and moves in;
any garrison and civilian there are lost: the city loses 25% of its
population, its Walls and half its buildings; quarters remain pillaged.
A player whose capital is captured is not eliminated while they hold
another city; the largest becomes the capital. A player with no cities
is eliminated.

**Healing:** a unit that does nothing heals 10 (15 in own borders, 20 in
a city).

### Races

Each race has a **rule-breaker**, two unique units that
replace standard ones, and one unique building.

| Race | Rule it breaks | Unique units | Unique building |
|---|---|---|---|
| Humans (free) | The quarter limit: one quarter per 2 population, not 3. | Man-at-arms (swordsman, no iron needed); Yeoman (archer, range 3) | Guildhall (replaces workshop: also +2 gold) |
| Wood Elves (free) | Clearing: improvements and quarters can be built inside forest, keep the forest's yield, and the forest is never removed. Elves cannot clear forest. | Warden (scout that can attack twice); Greenbow (crossbowman, +5 in forest, unseen in forest unless adjacent) | Moonwell (replaces shrine: also +1 food per adjacent forest) |
| Dwarves (free) | Mountains: dwarven units may enter mountains (cost 3), cities work mountain tiles (2 production), and mines may be built on them. | Ironbreaker (spearman, +7 defending); Thunder-ram (catapult that may move and fire) | Deep forge (replaces foundry: +1 production per mine in the city) |
| Orcs | Contentment: orc cities ignore it entirely. Instead, if no orc unit has attacked or been attacked for 10 turns, every orc city suffers −10% yields ("restless") until one does. | Raider (horseman that pillages without ending its move, +50 gold per pillage); Brute (warrior 26, no upkeep) | War pit (replaces barracks: units start with 15 experience) |
| Dark Elves | Gold: units and buildings cost no gold upkeep; they cost mana instead (half the empire's total gold upkeep, rounded up), production may be rushed with mana at the gold rate, and the capital makes +3 mana. | Shade (scout, invisible except from adjacent, may pillage); Blood mage (mage that heals 15 when it kills) | Black library (replaces library: +1 mana as well) |
| Lizardfolk | Water: land units cross coast and marsh without embarking or penalty, and cities work marsh for +1 food +1 production. | Skink skirmisher (archer, move 3); Saurian (swordsman 40, no iron, heals 10 extra in marsh or coast) | Spawning pool (replaces granary: +1 extra food, +1 housing) |
| Halflings | Sight: enemies see a halfling city, its quarters and improvements only from within 2 tiles, never through the fog of what they explored before. Halfling military units have −3 strength. | Slinger (archer, cost 30, attacks twice at range 1); Bounder (spearman, +1 move, sees 3) | Burrow (replaces tavern: +2 contentment, +2 housing) |
| Drakkull | Terrain: Drake riders fly: they ignore terrain cost, cross mountains and water, and ignore zones of control. The empire may field one Drake rider per city that is within 2 of a mountain; riders above the limit after a city is lost stay but cannot be replaced. | Drake rider (unique flying cavalry, strength 45, move 4, 40 mana to train, 3 mana upkeep, no horses); Skywatcher (scout, sees 4) | Eyrie (replaces barracks: raises the Drake rider limit by one) |

Adding a race is a data entry plus the hook for its one rule.

### Fame and winning

Fame: 2 per population, 5 per tech, 4 per quarter, 2 per building, 30
per city captured from a player still holding it at the end. At the end
of each age, +20 to the sole leader in each of: population, lore per
turn, culture per turn, army strength, gold. The match ends when one
player remains or after the map's last turn, when the most Fame wins.

### Computer players

Still rule-and-score, now planning per city: choose a focus, keep a
build queue filled from a priority list that reacts to need (settler when
room, builder when unimproved tiles are worked, defender when
threatened, a quarter when population allows — chosen by best adjacency —
then buildings, then army), place quarters, spend builder charges on the
best tile, upgrade units when gold allows, pick promotions, and research
by weighted value with prerequisites filled in. Military play adds
sieges: gather, reduce a city's health with ranged and siege units, then take it with melee. Each race's rule-breaker has an explicit behaviour
(for example: Dwarves path through mountains; Dark Elves bank mana before
gold; Orcs keep at least one unit fighting; Drakkull scout and raid with
riders). Difficulty works as before: Easy picks among the top three and
leaves human capitals alone until the Steel age; Hard gets +25% to all
yields and coordinates one target. A full computer turn on the Large map
must compute in under 500 ms on the test machine.

## Interface

No new art. New or changed screens, using the existing style:

- **City screen** (full panel): yields with a breakdown of each number,
  housing and contentment with their causes, focus selector, the build
  queue (add, reorder, remove, rush), and the list of what can be built
  with turns-to-complete and the reason anything is unavailable.
- **Quarter placement:** valid tiles highlight, each showing the
  adjacency yield it would get.
- **Research tree:** scrollable, with prerequisite lines and a path
  queue.
- **Unit sheet:** class, strength breakdown in the attack preview,
  experience, promotion choice, upgrade, fortify, builder actions with
  charges left, pillage.
- **Top bar:** gold, lore, mana with per-turn change; strategic
  stockpiles; age and turn; a notifications list (city needs a build
  order, unit promotion ready, city in unrest, city under attack) that
  must be cleared or dismissed before End Turn is offered without a
  warning.
- **Map lenses:** toggles for yields, borders and resources.
- **Landscape layout** at 900 px wide or more: map fills the screen,
  panels dock right; mouse wheel zoom, right-click to move or attack,
  keys for end turn (Enter), next unit (N), fortify (F), research (R),
  and Escape to deselect. Portrait touch remains fully usable.
- New-game screen: race instead of civilization; map size; difficulty.
  Shop and profile show races. Mastery stars are per race.

## Testing

- Unit tests for every rule in this document: yields and their
  breakdowns, growth, housing, contentment and unrest, culture claims,
  the queue, rushing, quarters and adjacency, each improvement, the tech
  tree's integrity, combat formula table, zones of control, promotions,
  upgrades, strategic stockpiles, city combat and capture, each race's
  rule-breaker and unique units, Fame, save/load round trip, determinism.
- Simulation: computer-only matches on every size and difficulty finish
  without an illegal action; Hard beats Easy in a clear majority; every
  race finishes matches; over at least 200 Small matches no race wins
  more than twice or less than half its fair share; the turn-time limit
  holds.
- A sanity check on pacing from the simulation: by the end of a Small
  match a Normal computer player averages at least 5 cities, 25 techs
  and 6 quarters.
- The browser smoke test is updated for the new flow (found a city, set
  a queue, place a quarter, research, end turns, save and reload, test
  purchase of a race) at phone and desktop sizes.

## Left to the builder

- The full tech tree, promotion sets and building costs, within the
  skeletons above.
- All balance values, tuned by simulation.
- Tile-scoring weights for automatic work assignment and for the
  computer player.
- Exact layout of the new panels.

## Before a store or Steam release (not part of this stage)

As before, plus: a desktop package (Tauri or Electron) with Steamworks,
races sold as add-on packs there, and no ads on Steam.

## Builder's adjustments (recorded during planning)

- Class bonuses written as percentages are applied as strength, to fit
  the difference-based formula: anti-cavalry +10 against cavalry; siege
  and other ranged units −17 against the wrong target type (about half
  damage).
- The Forge quarter unlocks with Bronze; Guilds unlocks its Workshop.
- A quarter placed on forest or marsh removes the feature, except for
  Wood Elves.
- Food stores never go below zero; cities do not starve.

## Builder's adjustments (recorded during the build)

Numbers tuned after computer-only simulations, because the first values
left cities at about 10 population by turn 120:

- A city centre yields at least 3 food and 2 production (was 2 and 1).
- Growth needs 8 + 4 × size food (was 12 + 6 × size).
- The Academy quarter gives 2 lore (was 1), and each city gives
  +1 lore per 2 population.
- Quarter limit is 1 + (size − 1) ÷ 3, rounded down (÷ 2 for Humans).
- Unit upkeep equals the unit's tier.
- Orcs: Brutes have strength 28 (was 26), cities turn restless after
  15 turns without battle (was 10), and the War pit also gives
  +2 production. The Drakkull Eyrie also gives +1 mana. These followed
  balance runs in which Orcs won only 8–11% of seats; after the changes
  a 120-match run put every race between 18% and 32% (fair share 25%).
- A strategic resource counts only when it is revealed and carries its
  own improvement; that improvement may replace an earlier one.
- Dark Elves rushing a unit with mana must also hold the unit's own
  mana cost.

Rules settled where the design was silent:

- Rushing completes the first item in the queue at once, for 3 gold
  per missing production (4 for a quarter). Settlers cannot be rushed.
- Production in a city with an empty queue is lost.
- A Builder's repair of a pillaged tile costs no charge.
- A captured city is set to half its full defences.
- A military unit moving onto an enemy civilian captures it.
- Free-town warriors become spearmen from the Steel age.
- A captured city becomes the capital if its new owner has none.

Computer players and the sea (added after the first preview):

- With Sailing they embark when a goal cannot be reached by land:
  settlers look for sites across water once none is left at home, and
  armies may march on a city overseas from the Steel age.
- Builders raise fishing boats on owned fish and pearls.
- A city with a Harbour keeps up to three ships between all harbour
  cities; ships hunt enemies near the coast, chart unknown water, and
  otherwise stay near home.
- With 220 spare gold (160 on Hard) they buy one resource tile a turn
  that their borders have not reached.

Fortify is a stored order ("hold this post"): the soldier stays out of
the "needs you" count until it moves, attacks, or an enemy soldier comes
within 2 tiles.

Interface notes:

- Saving a match is delayed about a second after each action, and done
  at once on end of turn, on leaving, and when the app is hidden.
- The research tree scrolls sideways on a phone.
- The daily challenge is played on a Small world.
