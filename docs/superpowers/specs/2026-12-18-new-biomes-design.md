# New biomes — design

Date: 2026-12-18 · Status: built (see "As built" at the end) · Goes with `2026-12-18-new-races-and-names-design.md`

## What exists today

| Kind | Values | What it does now |
|---|---|---|
| Terrain | grassland, plains, desert, tundra, mountain, coast, ocean | Base yield (`tileYield` in `economy.ts`), movement (`moveCost` in `rules.ts`) |
| Feature | forest, marsh | Overrides yield, costs 2 moves, +3 defence ("Rough ground"), feeds Academy and Sanctum adjacency |
| Flags | hills, river | +1 production / +1 gold, movement, defence, "Behind a river" |

Desert (0 of everything) and tundra (1 food) are dead land for every race today. Most of the new biomes give
the cold, hot and wet edges of the map a reason to be settled, and each one plugs into a system the game
already has: yields, movement, defence, hiding, quarter adjacency, resources, improvements, spells, dread, race
rules and wonders.

## The seven new biomes

| Biome | Kind | Where it appears | Base yield | Move | Main hook |
|---|---|---|---|---|---|
| **Jungle** | feature | Hot and wet land | 2 food | 2 | Luxuries, Sanctum, hides units |
| **Oasis** | feature | Desert beside a river or lake, rare | 3 food, 1 gold | 1 | Fresh water in the desert, Market |
| **Volcano** | terrain | Lone peaks in mountain ranges, rare | 3 production (impassable) | — | Forge, flame magic, eruptions |
| **Ashfield** | feature | Rings each volcano | 0 food, 2 production | 1 | Rich ground that eruptions renew |
| **Glacier** | terrain | Coldest land and the polar rows | nothing | impassable | Walls off the poles; Academy |
| **Reef** | feature (water) | Coast tiles off warm land | +1 production on coast | stops ships | Harbour, pearls, naval defence |
| **Blightmoor** | feature | Spreads from dread, spells and the Citadel | 0 food, 1 mana | 2 | The visible face of dread |

The numbers are starting values for the balance pass, the same as in the race design.

---

### 1. Jungle

> Canopy so thick the noon is green. Rich, slow, and full of things that bite.

- **Generation:** in `terrain()`, a tile that would be forest becomes jungle when `temp > hot` (the top 14% of
  heat): `moist > wet && temp > hot` → jungle. Desert keeps its own `hot && dry` test.
- **Yield:** 2 food, 0 production (forest is 1/1). With a Plantation or Camp on a resource it is the best
  luxury land in the game.
- **Movement and combat:** 2 moves like forest; "Rough ground" +3 when defending. Scouts pass at normal cost.
- **Hiding:** counts as forest for `hidden: 'forest'` (the Sylvaren Greenbow) and `forestBonus`.
- **Resources:** silk, spice and incense may sit in jungle (today luxuries need bare ground); game as in forest.
- **Improvements:** Lumber camp (Woodcraft). Clearing jungle needs Woodcraft and adds 30 production to the nearest city
  (forest adds 20, `actions.ts:290`), leaving grassland.
- **Quarters:** Sanctum +1 per adjacent jungle (as marsh); Academy +½ (as forest).
- **Spells:** Regrowth on bare ground in a hot band raises jungle, not forest.
- **Races:** the Sylvaren rule (build inside forest, never clear it) covers jungle too. The Sszathi work jungle
  for +1 production. The Ashari Dune strider has no bonus here.
- **Hazard:** a soldier that ends its turn in jungle outside its own borders loses 5 health ("fever"), unless
  it is Sszathi or Sylvaren. This keeps jungle a slow, costly place to fight through.

### 2. Oasis

> One palm-ringed pool, and every caravan for fifty leagues knows its name.

- **Generation:** after rivers are cut, each desert tile on or next to a river has a 1-in-4 chance to become
  an oasis, at most one oasis within 3 tiles of another. Some deserts get one with no river, so every large
  desert has a reason to be visited.
- **Yield:** 3 food, 1 gold. It cannot be improved, cleared or pillaged.
- **Settling:** an oasis next to a city counts as fresh water in `hasFreshWater`: +3 housing, like a river.
- **Quarters:** Market +1 per adjacent oasis (as river).
- **Trade:** a trade route that starts or ends in a city with an oasis in its borders yields +1 gold.
- **Races:** the Ashari get +1 gold more from oases and treat them as a river for their Caravanserai. Their
  Mirage archer is hidden in desert and in oasis.
- **Wonder hook:** new wonder **Mirror of the Sands** (Trade, cost 180, city with an oasis in its borders):
  +4 gold, +2 culture, and the city sees 2 tiles farther.

### 3. Volcano and 4. Ashfield

> The mountain that breathes. The soil it leaves behind is black, bitter and the richest in the world.

- **Generation:** pick one mountain in each range of 5+ mountain tiles (`isRange`), 1–3 per map. It becomes a
  volcano. Every land tile next to it that is not mountain becomes ashfield (hills stay).
- **Volcano yield:** 3 production. Impassable like a mountain; the Durn (whose rule lets them walk mountains)
  can cross it but not end a turn on it.
- **Ashfield yield:** 0 food, 2 production. Moves at normal cost. Mines can be dug in ashfield; starmetal and
  iron may appear in it.
- **Quarters:** Forge +2 per adjacent volcano and +1 per ashfield; Garrison +2 city strength per volcano (as
  mountain).
- **Eruption:** each volcano rolls once a turn, a 1-in-60 chance. On an eruption every unit on an adjacent
  tile takes 30 damage, every improvement next to it is pillaged, and every adjacent tile that is not water
  becomes ashfield. A log entry warns its neighbours. A city can never be founded on a volcano.
- **Flame magic:** flame spells cast on a target within 2 tiles of a volcano cost a quarter less. Wizards of
  every race have a reason to go there, but flame races gain most.
- **Races:** the Vyrn (Drakkull) count a volcano as a mountain for their flight rule and their Eyrie; Drake
  riders take no eruption damage. The Durn work volcanoes for 4 production.
- **Wonder hook:** the existing **Cloud Forge** ("within 2 tiles of a mountain") gets +2 production more if
  the mountain is a volcano. New wonder **Ember Throne** (Ironworking, cost 220, city within 2 tiles of a
  volcano): +4 production, +2 mana; eruptions no longer harm this city's tiles.

### 5. Glacier

> The top and bottom of the world: ice older than every kingdom.

- **Generation:** the two top and two bottom rows of land become glacier, plus any tundra in the coldest 4%
  of `temp`. Ocean in the two polar rows becomes **pack ice**: impassable to ships until Admiralty, and no
  unit may embark on it.
- **Yield:** nothing. Impassable to every race except the Rimeborn (cost 2) and flying units.
- **Quarters:** Academy +1 per adjacent glacier ("cold, clear sky").
- **Resources:** starmetal can appear on glacier and is worked by a Mine like any other, but only by the
  Rimeborn, or by a city that has the Ember Throne or the Durn rule.
- **Races:** the Rimeborn work glacier for 1 food and 2 production, walk it, and their Frostwall gains +50
  city health for each adjacent glacier. The Sea Elves' Wavecutter ignores pack ice.
- **What it changes:** world maps wrap in both directions today. Glacier makes the poles a real wall, so
  north–south wrapping is still there but costly to use, and polar Rimeborn starts are safe from the rear.

### 6. Reef

> Coral just under the waves: a harvest for those who know it, a graveyard for those who don't.

- **Generation:** about 1 in 6 coast tiles that touch grassland, plains or jungle get a reef; none in the
  coldest third of the map.
- **Yield:** +1 production on top of coast (1 food, 1 gold, 1 production). Pearls and fish may sit on reef.
- **Movement:** a naval unit or embarked unit that enters a reef ends its move there (like crossing a river),
  unless its owner has Navigation, or it is Sea Elven.
- **Combat:** a naval unit on a reef defends at +5 ("Behind the reef"), and land units attacking a coastal city
  from an adjacent reef fight at −5.
- **Quarters:** Harbour +1 per adjacent reef (as fish and pearls).
- **Races:** Sea Elves work reef for +1 food more, cross it freely, and their Reefguard gets its +6 defence on
  any tile next to a reef too. The Sszathi cross reef on foot like coast.
- **Wonder hook:** the existing **Sea Beacon** gets +2 gold more for each reef in the city's borders (up to 3).

### 7. Blightmoor

> Where dread pools, the ground goes grey. Nothing grows; something stirs.

This biome is not placed by map generation. It grows out of the dread system, so the world visibly sours as
dread rises and heals as it falls.

- **How it spreads:**
  - The tile under the Ashen Citadel and every tile within 2 of it become blightmoor when the Citadel rises.
  - Each time dread crosses a threshold in `DREAD_AT` (25, 50, 75, 100), 2 random wild tiles next to existing
    blightmoor or a raider lair become blightmoor.
  - **Wither** turns its target tile to blightmoor as well as ruining the improvement.
  - **Blight** turns one worked tile of the target city to blightmoor.
  - When a player's taint is the highest in the world, one tile in their borders turns each 10 turns.
- **How it heals:** **Regrowth** cast on blightmoor removes it (and grows forest or jungle as usual). Throwing
  down the Citadel clears all blightmoor within 3 tiles of it. When dread falls below 25, one blightmoor tile
  in the world heals each turn.
- **Yield:** 0 food, 0 production, 1 mana. Improvements on it stop working. It costs 2 moves.
- **Danger:** a non-thrall unit that ends its turn on blightmoor loses 5 health. Thralls on blightmoor fight at
  +3 and heal 10 a turn. At dread 75+, a thrall may rise from a blightmoor tile instead of from the Citadel.
- **Quarters:** Sanctum +1 per adjacent blightmoor.
- **Races:** the Barrowed work blightmoor for 1 food and 1 production, take no damage on it, and their soldiers
  heal on it as if inside their own borders. The Nyxari can rush production with mana at a quarter less in a
  city with blightmoor in its borders. Every other race wants it gone.
- **Why it's here:** dread today is a number and a set of events. Blightmoor makes it something you can see on
  the map, gives life magic a clear job, and makes shadow magic cost the caster's neighbours land.

---

## Race tie-ins at a glance

| Race | Jungle | Oasis | Volcano / Ashfield | Glacier | Reef | Blightmoor |
|---|---|---|---|---|---|---|
| Ardeni (Humans) | | | | | | |
| Sylvaren (Wood Elves) | Rule covers it; no fever | | | | | |
| Durn (Dwarves) | | | Cross; volcano 4 prod | Can mine starmetal | | |
| Gorrakh (Orcs) | | | | | | |
| Nyxari (Dark Elves) | | | | | | Cheaper mana rush |
| Sszathi (Lizardfolk) | +1 prod; no fever | | | | Cross on foot | |
| Hollin (Halflings) | | | | | | |
| Drakkull | | | Counts as mountain; drakes immune | Fly over | | |
| Sea Elves | | | | Ignore pack ice | +1 food, cross, Reefguard | |
| Ashari | | +1 gold, hidden archers | | | | |
| Rimeborn | | | | Walk, work, Frostwall | | |
| Barrowed | | | | | | Work, heal, no damage |

The Ardeni, Gorrakh and Hollin have no biome tie on purpose. The Ardeni are the plain-land baseline. The
Gorrakh go to any biome where there is a fight, and the Hollin hide anywhere. If playtests show they feel left
out, the easiest additions are: Ardeni farms on ashfield give +1 food; Gorrakh soldiers take no jungle fever
or blightmoor damage; Hollin settlements in jungle are hidden from 1 tile, not 2.

## Start positions

`mapgen.ts` already reshapes the land around some capitals (lines 182–194: mountains for Dwarves and Drakkull,
marsh for Lizardfolk, forest for Elves). Extend it so each new race starts with its ground:

- Sea Elves: on the coast, with at least one reef in reach.
- Ashari: at least 3 desert tiles and one oasis within 2 tiles.
- Rimeborn: at least 3 tundra tiles within 2 tiles; glacier allowed nearby.
- Barrowed: no change (blightmoor comes later through dread).

Starts of every race stay at least 4 tiles from a volcano and are never on glacier or blightmoor.

## What changes in the code

| Area | Change |
|---|---|
| `types.ts` | `Terrain` gets `'volcano' \| 'glacier' \| 'packice'`; `Feature` gets `'jungle' \| 'oasis' \| 'ashfield' \| 'reef' \| 'blightmoor'`. |
| `mapgen.ts` | Jungle, oasis, volcano and ashfield, glacier and pack ice, reef in `terrain()` and after rivers; resource rules in `resourceFits`; start-position fixes. |
| `economy.ts` | Yields in `tileYield`; adjacency in `adjacency` and `garrisonAdjacency`; oasis housing; trade route bonus. |
| `rules.ts` | Movement in `moveCost` (impassable glacier and pack ice, reef stop, jungle and blightmoor cost); defence lines; jungle hiding. |
| `turn.ts` | Jungle fever, blightmoor damage and thrall healing; volcano eruptions. |
| `dread.ts`, `magic.ts`, `world.ts` | Blightmoor spread and healing; Wither, Blight and Regrowth effects; volcano spell discount. |
| `data.ts` | Two new wonders (Mirror of the Sands, Ember Throne); Cloud Forge and Sea Beacon tweaks; text for the quarter adjacency strings. |
| `ai/ai.ts` | Site scoring for the new biomes per race; avoid jungle and blightmoor with soldiers outside borders; cast Regrowth on blightmoor in its own land. |
| `ui/render.ts`, `ui/render3d.ts` | Colours, heights and decorations for each biome; eruption and spread effects; tile tooltip text. |
| `ui/strings.ts` | Biome names and help text. |
| Tests | One rules test per biome mechanic; map-generation test that every biome appears on a standard map and no start sits on a forbidden biome; rerun the balance test. |

## Suggested order

1. Jungle, oasis and reef: new features with yields, movement and adjacency only; no new systems.
2. Glacier and pack ice: map edges and movement.
3. Volcano and ashfield: needs the eruption event.
4. Blightmoor: needs hooks into dread, spells and the Citadel; build last.

---

## As built

Built on 2026-12-18. Where the build differs from the proposal above, this list wins:

- **Glacier and pack ice are placed by cold, not along the top and bottom rows.** The map wraps north–south on
  purpose (a test guards "no visible seam"), and a full polar band would have walled that seam off. Glacier is
  now the coldest 4% of land and pack ice the coldest 5% of open sea, so ice forms cold patches that the wrap
  still crosses.
- **Volcano** is a mountain tile with a `volcano` flag, so every mountain rule (impassable, the Dwarves'
  crossing, Drakkull roosts, Garrison strength) applies without new code. The Dwarves cross it like any
  mountain. Ash falls within 2 tiles of the peak, not just 1, so each volcano leaves a usable ashfield.
- **Eruptions never kill:** a unit is left with at least 1 health. Units in a city beside the volcano are hurt;
  the city centre itself is not turned to ash.
- **Jungle fever and blightmoor damage never kill** either (they stop at 1 health).
- **Mirror of the Sands** lets its city see 5 tiles instead of 3.
- **Not built yet:** flame spells costing less near a volcano (spell cost has no target today); the −5 for land
  units attacking a coastal city from a reef; thralls rising from blightmoor at dread 75+; Regrowth raising
  jungle in hot lands (tiles do not store heat). The race tie-ins in the table above are part of the race
  work, not this build, except that Elves and Lizardfolk already shrug off jungle fever.

### In the Godot game

The biomes were first built in the web version (`src/`), which turned out to be a state version behind the Godot
game. They were then ported to `godot/Meridian.Core`, which is where the rules live, and drawn in the Godot map
(`godot/game/map3d/Terrain3D.cs` for 3D, `godot/game/MapRender.cs` for 2D). From here on, game code is written
for Godot only; the web version is not updated.

- **State version 10.** Version 8 and 9 saves load and play on; their maps simply have no biomes.
- **Checks:** `dotnet run -c Release --project godot/Meridian.Parity -- check` runs 14 biome checks
  (`ChecksBiomes.cs`) beside the 82 that were there before; all 96 pass.
- The notice when blightmoor spreads reads "Blightmoor spreads into your land as dread deepens", so it is not
  mistaken for the dread-threshold notice.
