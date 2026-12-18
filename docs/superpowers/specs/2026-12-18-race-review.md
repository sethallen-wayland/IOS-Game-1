# Race review after the biomes

Date: 2026-12-18 · Goes with `2026-12-18-new-biomes-design.md` and `2026-12-18-new-races-and-names-design.md`

## Method

Every number here comes from the Godot rules (`godot/Meridian.Core`) and its balance tool:

```
dotnet run -c Release --project godot/Meridian.Parity -- balance 720 small --jobs 4
```

720 computer-only matches on small maps, with the tool's fixed seeds and seat rotation, so every race sits 360
times and a fair share is 90 wins. By chance alone a race's count moves by about ±8 in one run. Each version
below plays the same 720 seeds.

## 1. How much do the races meet the new biomes?

Tiles of each kind within 4 of a race's starting settler (about 61 tiles in all), averaged over 64 standard maps:

| Race | Forest | Jungle | Marsh | Oasis | Ashfield | Reef | Glacier | Pack ice |
|---|---|---|---|---|---|---|---|---|
| Humans | 7.7 | 1.3 | 2.2 | 0.3 | 0.2 | 0.9 | 1.3 | 0.6 |
| Wood Elves | 14.2 | 0.8 | 2.2 | 0.1 | 0.2 | 0.9 | 1.6 | 0.2 |
| Dwarves | 10.2 | 1.4 | 1.6 | 0.2 | 0.0 | 0.7 | 1.7 | 0.3 |
| Orcs | 11.5 | 3.7 | 2.7 | 0.0 | 0.2 | 0.8 | 2.1 | 0.1 |
| Dark Elves | 11.6 | 2.4 | 1.8 | 0.2 | 0.2 | 0.9 | 0.5 | 0.2 |
| Lizardfolk | 10.7 | 2.3 | 2.0 | 0.2 | 0.2 | 0.8 | 1.1 | 0.2 |
| Halflings | 9.8 | 1.4 | 1.3 | 0.2 | 0.1 | 0.8 | 0.4 | 0.3 |
| Drakkull | 14.3 | 2.3 | 2.3 | 0.1 | 0.3 | 0.9 | 0.5 | 0.1 |

Volcanoes never stand within 3 of a start (by design). The new biomes are rare in the opening: they matter in
expansion and war, not in the first cities. So tie-ins to them shape each race's identity more than its
strength.

## 2. Did the biomes change the balance?

| Race | Before biomes (240) | With biomes (240) | Biomes + new rivers (240) | Today, 720 matches |
|---|---|---|---|---|
| Dark Elves | 49 | 53 | 47 | 140 (39%) |
| Drakkull | 45 | 51 | 38 | 133 (37%) |
| Wood Elves | 20 | 26 | 26 | 90 (25%) |
| Humans | 26 | 20 | 30 | 79 (22%) |
| Dwarves | 33 | 42 | 30 | 74 (21%) |
| Lizardfolk | 21 | 19 | 23 | 74 (21%) |
| Halflings | 23 | 21 | 26 | 71 (20%) |
| Orcs | 23 | 8 | 20 | 59 (16%) |

(The first three columns are 240 matches each: a fair share is 30.)

No: the biomes made no new outlier. The imbalance that stands out was there before them: **Dark Elves and
Drakkull win well above their share, and Orcs below.** Every race is still inside the project's own bar (8 to 30
wins of 60 seats).

## 3. Biome tie-ins for the current races (built)

Each change gives a race a reason to want, or not fear, a biome that fits it:

| Race | Change |
|---|---|
| Wood Elves | Their forest rule covers jungle too: improvements and quarters inside it keep its yield, and it is never cleared. The Moonwell counts adjacent jungle. (They already shrugged off jungle fever.) |
| Lizardfolk | Cities work jungle for +1 production and reefs for +1 food. (They already crossed reefs as coast and shrugged off fever.) |
| Orcs | Orc units never catch jungle fever or take harm from blightmoor. They start beside the most jungle and fight abroad the most. |
| Drakkull | Eruptions never touch a Drake rider. (Volcanoes already counted as mountains for their roosts.) |
| Dwarves | No change: they already work volcanoes for 4 production and cross them. |
| Humans, Halflings, Dark Elves | No change: no biome fits them closely enough to be worth a rule. |

Result on the same 720 seeds: Dark Elves 146, Drakkull 135, Wood Elves 92, Dwarves 81, Lizardfolk 74, Humans 69,
Halflings 67, Orcs 56. Within chance of the baseline, as section 1 predicts.

## 4. The two strong races (applied)

Both lean on a capital bonus that pays from turn 1. A light trim:

| Race | Today | Trimmed |
|---|---|---|
| Dark Elves | Capital: +3 mana, +2 culture, +1 production | Capital: +3 mana, +2 culture |
| Drakkull | Capital: +2 production, +2 lore | Capital: +1 production, +2 lore |

With the tie-ins and the trim, on the same 720 seeds:

| Race | Wins | Share |
|---|---|---|
| Dark Elves | 111 | 31% |
| Drakkull | 105 | 29% |
| Wood Elves | 96 | 27% |
| Halflings | 93 | 26% |
| Dwarves | 84 | 23% |
| Humans | 82 | 23% |
| Lizardfolk | 80 | 22% |
| Orcs | 69 | 19% |

The spread from best to worst falls from 90 wins to 42. Dark Elves and Drakkull stay the strongest, and still
above a fair share by more than chance explains (about 20 wins over, against ±8). Orcs stay the weakest; their 10% penalty for 15 turns without a fight
is the likely next thing to look at.

## 5. The four planned races, in light of the biomes

These races are designed but not built. The biomes as built change what their bonuses should be:

- **Sea Elves.** Lizardfolk now take +1 food from reefs, so the Sea Elves need another reef hook: a Harbour gains
  +1 more per adjacent reef, and their boats are never stopped by reefs. Their Wavecutter ignores pack ice.
- **Ashari.** An oasis appears near only 0.2 starts on average, so a desert race needs its start fitter to
  promise one oasis and three desert tiles. Their Mirage archer hides in oasis as well as desert. The Mirror of
  the Sands is their natural wonder.
- **Rimeborn.** Glacier forms small cold patches (about 1 tile near a start), not polar bands. Their rule should
  lean on tundra (2 to 4 near a start) and treat glacier as a bonus: Frostwall gains +50 health per adjacent
  tundra or glacier, not glacier alone.
- **Barrowed.** Blightmoor arrives late (it first spreads at dread 25) and thin (about 8 tiles by turn 111), and
  Orcs now also ignore its harm. To own it, the Barrowed need to make it: their builders may sour a tile in their
  own borders to blightmoor, which they work for 1 food, 1 production and 1 mana.

## 6. The Orcs (applied)

**Why they were weak.** Over 96 matches, Orc realms spent **41% of all their turns idle**: 15 turns without a
fight, so every city lost 10% of its yields and its loyalty drained each turn. Yet they were at war no more
often than any other race (23% of turns). The rule asked for more fighting than the game gives; in half of
those idle turns no raider, thrall or lair was even within 10 tiles of an Orc soldier.

**What was tried, on the same 720 seeds** (with the Dark Elf and Drakkull trim in place; fair share 90):

| Change | Orc wins | Note |
|---|---|---|
| None | 69 | |
| Computer Orcs hunt raiders, thralls and lairs when idle | 73 | Idle time falls only from 41% to 35% |
| Hunting + idle Orcs keep their yields (loyalty drain only) | 161 | Far too strong: the 10% is most of the cost |
| **Hunting + the penalty starts after 25 turns, not 15** | **91** | Applied |

**Applied:**

- The idle penalty starts after **25** turns without a fight (it was 15). The rule text and both breakdown
  lines read the number from `RESTLESS_AFTER`.
- Computer Orcs go looking for a fight: after 9 turns without one, with no war target, a healthy soldier heads
  for the nearest raider, thrall or raider lair within 10 tiles (4 if it is on guard, so it comes back to its
  post), and the usual attack logic strikes when it gets there.

Every race on the same 720 seeds with everything in this review applied:

| Race | Wins | Share |
|---|---|---|
| Dark Elves | 109 | 30% |
| Drakkull | 105 | 29% |
| Orcs | 91 | 25% |
| Halflings | 91 | 25% |
| Wood Elves | 89 | 25% |
| Dwarves | 88 | 24% |
| Humans | 79 | 22% |
| Lizardfolk | 68 | 19% |

Spread from best to worst: 41 wins (it was 90 before this review). Lizardfolk are now the weakest, by a margin
that chance alone could nearly explain; worth watching, not yet worth a change.
