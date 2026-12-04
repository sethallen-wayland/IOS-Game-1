# Meridian (working title) — design

A compact, turn-based civilization strategy game for phones, played solo
against computer opponents, built as a web app that is later wrapped for
the App Store and Google Play.

## Intent and why

The owner wants a game that can earn well on iOS and Android. They have no
Xcode today, so the game is built and played as a web app first and wrapped
for the stores later. They chose the genre: a small, fast 4X strategy game
in the spirit of mobile titles like Polytopia, but with real historical
civilizations. They chose solo play against computer opponents.

Real civilizations are the earning engine: each one plays differently and
is a natural thing to sell.

## Goals

- A complete match is playable start to finish in a phone browser in
  15–20 minutes, one-handed, portrait.
- Eight historical civilizations that feel different to play.
- Computer opponents that expand, research, defend and attack sensibly at
  three difficulty levels.
- A shop where locked civilizations can be bought, working end to end in
  the web build against a stand-in payment provider that is swapped for
  the real store systems at wrap time.
- Reasons to come back: per-civilization mastery stars and a daily
  challenge.
- Game rules fully separate from drawing and input, so online play can be
  added later without a rewrite.

## Non-goals (this version)

- Online or pass-the-phone multiplayer, accounts, any server.
- Real payments or a real ad network (interfaces and stand-ins only).
- The Capacitor wrap and store submission (the project is laid out to
  allow it; doing it is a later step).
- Music, a campaign or story mode, a map editor, localisation beyond
  English (all text goes through one strings table so it can be added).

## Anti-goals

- Pay-to-win. Nothing sold changes strength in a match.
- Energy timers, wait-to-play mechanics, loot boxes.
- Resembling any existing game's name, art, map look, tribe names, unit
  names or exact rules. This is its own game in a shared genre.
- Caricature. Civilizations are ancient/medieval cultures presented
  respectfully; no modern nations, no real leaders, no religious figures.

## Constraints

- Empty repository; nothing to build on.
- Must run in mobile Safari and Chrome, touch-first, portrait, down to a
  360×640 CSS-pixel screen, and work offline after first load.
- Apple and Google require their own purchase systems inside store apps,
  so purchases sit behind an interface.
- This build is a private preview for the owner, not a public release:
  the stand-in purchases hand out civilizations for free and saves are
  editable on the device. Real purchase checks arrive with the store
  wrap. Where the preview is hosted is settled at build time.

## Approaches considered

1. **Solo against computer opponents, everything on the device.** No
   server. Fastest path to a playable, sellable game; the hard part is
   opponent quality. **Chosen by the owner.**
2. **Online multiplayer from day one.** Best retention, but needs servers,
   accounts and anti-cheat: roughly double the work plus running costs.
3. **Solo plus pass-the-phone.** Cheap add-on, rarely used.

Technical calls below are the designer's, not the owner's; the owner
handed over the how.

## How it is built (designer's calls)

- TypeScript, Vite, no UI framework. Map drawn on a single HTML canvas
  (2D context); menus, HUD and shop are plain DOM/CSS over it.
- No game-engine dependency. Vitest for unit tests, Playwright for one
  end-to-end smoke test.
- `src/engine/` is pure: no DOM, no timers, no `Math.random`. State is a
  plain serialisable object; every change goes through
  `applyAction(state, action) -> state`; randomness comes from a seeded
  generator stored in the state. Same seed and actions give the same game.
- `src/ai/` reads state and returns actions. `src/ui/` draws state and
  turns touches into actions. `src/platform/` holds the purchase, ad and
  storage interfaces with web stand-ins.
- Saves: the current match and the player profile in `localStorage`,
  written after every action. One match in progress at a time.
- Installable as a PWA with a service worker for offline play.
- Art is drawn in code: flat top-down tiles in an old-atlas style
  (parchment land, ink outlines, muted washes) with simple vector unit
  tokens tinted per civilization. No external art assets.
- Sound: short synthesised effects through WebAudio, with a mute toggle.

## The game

The rules below are this game's own. Where a rule is not stated, the
builder designs it fresh rather than borrowing another game's numbers.

### Map and distance

Square tiles, top-down, generated from a seed. Sizes: Small 12×12 (you +
1 opponent), Medium 15×15 (you + 2), Large 19×19 (you + 3). Terrain:
plains, forest, hills, mountain, coast, ocean. Some tiles carry a
resource: grain (plains), game (forest), ore (hills), fish (coast). A few
neutral **free towns** (size 2, one warrior garrison) sit on the map.

All distances (movement, range, sight, borders, spacing) count diagonals
as 1. Everything starts under fog; tiles are revealed for good when
seen. Units see 2 tiles (3 from hills); cities see 3. Enemy units are
only visible on tiles currently in sight.

Entering a tile costs move points: plains and coast (embarked) 1, forest
and hills 2, any tile with a road 0.5, mountains and (before Navigation)
ocean cannot be entered. A unit with any move points left may always
enter a passable tile; doing so with too few points ends its move.

Generation guarantees: every capital sits on plains with at least two
resources within 1 tile, capitals are at least 6 tiles apart, and all
capitals are reachable from each other by land.

### Ages and winning

A match is 36 turns in three ages of 12: Ancient, Classical, Medieval.
Tier 2 techs open in the Classical age, tier 3 in the Medieval age.

The score is **Fame**: 2 per population, 10 per city, 5 per tech, 40 per
enemy capital captured. At the end of each age, 15 bonus Fame goes to
the leader in each of three categories: largest population, most techs,
strongest army (sum of unit strength). Ties split nothing.

A player whose capital is captured is eliminated: their units disband
and their other cities become free towns. The match ends at once if one
player remains; otherwise the most Fame after turn 36 wins.

### Cities and economy

Three yields: **food** grows a city, **gold** is pooled and spent,
**knowledge** is pooled toward the tech being researched.

- A city owns tiles within 1 (within 2 from size 4). A tile belongs to
  the first city to claim it.
- A city of size N works its centre plus its N best owned tiles,
  assigned automatically (food first while small — builder's rule).
- Base yields: centre 2 food, 5 gold, 2 knowledge plus 1 knowledge per
  2 size; plains 2 food; forest
  1 food 1 gold; hills 2 gold; coast 1 food 1 gold; ocean 1 food (with
  Navigation); mountain nothing.
- Improvements on resource tiles, bought with gold (15) by the owning
  city, one per tile, needing the matching tech: farm +2 food, hunting
  camp +1 food +1 gold, mine +2 gold, fishery +2 food. Roads cost 5 gold
  on any owned land tile.
- Growth: each population eats 1 food; a city banks the surplus; reaching 6 + 4 × size raises its
  size by 1 (maximum 10).
- Buildings, one of each per city, bought with gold: granary (+2 food),
  library (+2 knowledge), market (+3 gold), walls (defence), harbour
  (coastal; lets units embark from the city, builds warships).
- **New cities** come from a Settler unit, which founds a city of size 1
  on a plains, forest or hills tile at least 3 tiles from any other
  city, or from capturing a free town or enemy city: a military unit
  that starts its turn on an undefended city tile takes it. A captured
  city loses 1 size (minimum 1) and all buildings except walls.
- **Training:** each city may train one unit per turn, paid in gold. It
  appears on the city tile or, if that is occupied, a free neighbouring
  tile, and can act from the next turn. One unit per tile.
- **Upkeep:** the empire supports 2 units per city for free; each unit
  beyond that costs 2 gold per turn. If gold would go below zero, the
  weakest unit farthest from home disbands.
- **Research:** the player always has one tech selected; pooled
  knowledge completes it and carries over. Costs: tier 1 12, tier 2 30,
  tier 3 55.
- **Start:** each player begins with a size-2 capital, one warrior and
  30 gold.

### Tech tree

Eighteen techs in three tiers along six branches; each needs the one
before it in its branch, and its age.

| Branch | Tier 1 (Ancient) | Tier 2 (Classical) | Tier 3 (Medieval) |
|---|---|---|---|
| Farming | Agriculture (farms) | Pottery (granary) | Currency (market) |
| Wilds | Hunting (camps) | Archery (archer) | Engineering (catapult) |
| Metal | Mining (mines) | Bronze Working (spearman) | Iron Working (swordsman) |
| Riding | Husbandry (horseman) | The Wheel (roads) | Chivalry (knight) |
| Sea | Fishing (fisheries) | Sailing (harbour, embark, coast travel) | Navigation (ocean travel, warship) |
| Learning | Writing (library) | Masonry (walls) | Philosophy (+1 knowledge per city) |

### Units and combat

Every unit has 100 health and a strength. One move and one attack per
turn; attacking ends the unit's turn.

| Unit | Gold | Strength | Ranged (range) | Move | Note |
|---|---|---|---|---|---|
| Warrior | 20 | 10 | — | 2 | available from start |
| Settler | 50 | 0 | — | 2 | founds a city; city must be size 2+ and loses 1 size; dies to any attack |
| Archer | 30 | 6 | 10 (2) | 2 | |
| Spearman | 30 | 12 | — | 2 | +50% against mounted |
| Horseman | 40 | 12 | — | 4 | mounted |
| Swordsman | 50 | 18 | — | 2 | |
| Catapult | 70 | 4 | 20 (3) | 2 | +50% against cities; cannot move and fire in one turn |
| Knight | 80 | 22 | — | 4 | mounted |
| Warship | 60 | 16 | 14 (2) | 4 | sea only; built in a harbour city |

A land unit entering coast from a harbour city (with Sailing) becomes
**embarked**: strength 6, move 3, cannot attack; it lands by moving onto
any land tile, ending its move.

Combat is deterministic, and the outcome is previewed before the player
confirms:

```
effective = strength × (0.5 + 0.5 × health/100) × modifiers
share     = attackerEffective / (attackerEffective + defenderEffective)
damageToDefender = round(60 × share)
damageToAttacker = round(50 × (1 − share))     # melee attacks only
```

Both are computed from health before the fight. Ranged attacks use the
attacker's ranged strength against the defender's strength and take no
damage back. A melee attacker that kills moves into the tile.

Modifiers: defender in forest or hills +25%; defender in a city +50%,
walled city +100% (replaces the +50%); **flanking** — attacker +10% for
each other friendly unit next to the target, up to +30%; spearman +50%
against mounted; catapult +50% against a unit in a city.

Units that neither move nor attack heal 10 (20 inside own borders).

### Civilizations

Each has a colour, a starting tech, one trait, and one unique unit that
replaces a standard one. Free at install: Rome, Egypt, China. The other
five are bought.

| Civ | Starts with | Trait | Unique unit |
|---|---|---|---|
| Rome | Mining | Roads are free inside own borders and need no tech | Legionary (swordsman, strength 21) |
| Egypt | Agriculture | Farms give +1 more food and +1 gold | War Chariot (horseman with ranged 13, range 2) |
| China | Writing | Every city makes +1 knowledge and gets free walls at size 3 | Chu-ko-nu (archer, attacks twice per turn) |
| Vikings | Fishing | Embarked units keep their own strength, may attack, and may embark from any coast | Berserker (warrior, strength 13, heals 20 on a kill) |
| Maya | Hunting | Forest costs 1 move; units in forest are seen only from next to them | Jaguar Warrior (warrior, +25% in forest) |
| Mali | Husbandry | Capital +2 gold; markets +1 gold | Mandekalu Cavalry (knight, 70 gold) |
| Japan | Mining | Units fight at full strength however damaged | Samurai (swordsman, strength 20) |
| Persia | Husbandry | Captured cities keep their size and buildings | Immortal (spearman, heals 20 every turn even after acting) |

Adding a civilization is one data file plus its trait hook; no engine
changes for stat-only uniques.

### Computer opponents

A rule-and-score player, not a search. Each turn it scores candidate
actions (take a reachable undefended city, attack where the preview is
favourable, pull back hurt units, buy the best-return improvement or
building, pick the tech that unlocks the most value now, train a settler
when there is room or the unit its situation needs, explore fog) and
takes the best until gold and moves run out.

- **Easy:** picks from the top three at random, never moves on the
  player's capital before the Medieval age.
- **Normal:** always takes the best action.
- **Hard:** as Normal, +25% gold and knowledge, and gathers attackers on
  one target to use flanking.

Opponents see only what their own fog allows. A full opponent turn must
compute in under 200 ms on a mid-range phone; its moves are then
animated quickly (skippable) where the player can see them.

## Screens

Portrait, thumb-reachable controls at the bottom.

```
+--------------------------+   +--------------------------+
|        MERIDIAN          |   | Classical 15/36 ◉42 ✎7 ☰ |
|                          |   |--------------------------|
|      [ Continue ]        |   |                          |
|      [ New Game ]        |   |      (map: pan, pinch)   |
|      [ Daily Challenge ] |   |                          |
|      [ Civilizations ]   |   |                          |
|      [ Settings ]        |   |--------------------------|
|                          |   | Warrior  100hp  str 10   |
|                          |   | [Move] [Attack] [Heal]   |
|                          |   | [ Tech ]      [End Turn] |
+--------------------------+   +--------------------------+
```

- **Home** as above.
- **New Game:** pick civilization (locked ones show a lock and price and
  open the shop), map size, difficulty.
- **Match:** tap a tile to select a unit or city; legal moves and
  attacks highlight; a bottom sheet shows actions. Tech tree is a
  full-screen overlay. End Turn asks for confirmation only if units have
  unused moves.
- **Result:** Fame breakdown, mastery stars earned, play again.
- **Civilizations / shop:** a card per civilization with trait, unique
  unit, mastery stars, and buy or try buttons.
- **Settings:** sound, animation speed, restore purchases, reset data.
- A five-step first-match tutorial as dismissible hints (move, train a
  settler and found a city, improve a tile, research, end turn).

## Earning

- **Civilizations:** five at 1.99 each, or all current and future ones in
  a bundle at 5.99 (reference prices in USD; set per store later).
- **Try before buying:** watch one rewarded ad to play one match with a
  locked civilization.
- **Between-match ad:** one full-screen ad after every second match for
  players who have bought nothing. Any purchase removes these for good.
- **Later, not now:** cosmetic unit and map skins.

Behind two interfaces in `src/platform/`:

```ts
interface Store {
  products(): Promise<Product[]>;            // id, title, price string
  purchase(id: string): Promise<PurchaseResult>;
  restore(): Promise<string[]>;              // owned product ids
  owned(): string[];
}
interface Ads {
  showRewarded(): Promise<boolean>;          // true if reward earned
  showInterstitial(): Promise<void>;
}
```

The web build ships stand-ins: a purchase sheet clearly labelled "Test
purchase — no money is taken" that succeeds or cancels, and a 5-second
placeholder for ads. Ownership is kept in the profile save. At wrap time
these are replaced by the store purchase and ad plugins; nothing else
changes.

## Coming back

- **Mastery:** each civilization earns up to three stars: win on Easy,
  Normal, Hard. Shown on its card and on the home screen total.
- **Daily challenge:** one fixed seed per calendar day (local date), a
  rotating civilization (playable even if locked — a free sample),
  Medium map, Normal difficulty. Best score for the day is kept; a streak
  counter tracks consecutive days played.

## Testing

- Unit tests for the engine: map guarantees, movement and fog, the
  combat formula against a table of known cases, economy, tech
  prerequisites, capture, each civilization's trait, scoring, save/load
  round-trip, and same-seed determinism.
- A simulation test: computer players on every difficulty play full
  matches on several seeds with no illegal action and no exception, and
  Hard beats Easy in a clear majority.
- One Playwright test at phone size: start a match, move a unit, end a
  turn, reload and continue, complete a test purchase and see the
  civilization unlock.

## Left to the builder

- Exact colours, tile and token drawing, animation timing, sound design.
- Building costs and the automatic tile-working rule, within the
  economy above.
- Score weights for the computer player.
- Balance tuning of all numbers above (yields, costs, strengths, Fame
  weights, civilization traits), using the
  simulation to check that no civilization wins far more than the others.

## Before a store release (not part of this build)

- Clear the name "Meridian" or choose another.
- Capacitor wrap, real purchase and ad plugins, store listings, privacy
  policy and age rating.
