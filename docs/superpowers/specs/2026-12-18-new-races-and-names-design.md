# New races and new names — design

Date: 2026-12-18 · Status: proposal, not built

Two parts:

1. Proper names for seven of the eight races already in the game, so none of them is called by a stock fantasy label. The Drakkull keep their name.
2. Four new races, one of them the Sea Elves, written in the same shape as every entry in `RACES`
   (`src/engine/data.ts`): one rule, two unique units that replace base units, one unique building, a spell
   school affinity, colours and twelve city names.

The internal ids (`humans`, `elves`, `orcs`…) stay as they are. Only `name`, `adjective` and the player-facing
text change, so saved games, owned-race records and the store's product ids keep working.

---

## Part 1 — New names for the existing races

| id | Today | New name | Adjective | Why the name |
|---|---|---|---|---|
| `humans` | Humans | **The Ardeni** | Ardenic | After their first city, Ardenhold. A people of guilds, towns and crowded quarters. |
| `elves` | Wood Elves | **The Sylvaren** | Sylvaren | From Silvaren; "those who live under the boughs". |
| `dwarves` | Dwarves | **The Durn** | Durnish | From Durnhal. Short and hard, like the stone they cut. |
| `orcs` | Orcs | **The Gorrakh** | Gorrakhi | From Gorrakh, their war-camp. A name barked rather than spoken. |
| `darkelves` | Dark Elves | **The Nyxari** | Nyxari | From Nyxara; night-folk who pay their debts in mana. |
| `lizardfolk` | Lizardfolk | **The Sszathi** | Sszathi | From Sszathra; the hiss is the name. |
| `halflings` | Halflings | **The Hollin** | Hollish | Hill-and-hollow folk you only find when you are already among them. |
| `drakkull` | Drakkull | **Drakkull** (unchanged) | Drakkull | Already a name of its own; kept as it is. |

Unique units and buildings keep their names (Man-at-arms, Moonwell, Deep forge and so on): they already read as
the race's own.

### Where the old names are written out today

Besides `name` / `adjective` in `RACES`, these strings name a race directly and must be changed with it:

- `src/engine/actions.ts:43` — "Wood Elves never clear forest" → "The Sylvaren never clear forest"
- `src/engine/actions.ts:62` — "Only Dwarves mine mountains" → "Only the Durn mine mountains"
- `src/engine/actions.ts:200` — "Only Dark Elves rush with mana" → "Only the Nyxari rush with mana"
- `src/engine/city.ts:333-337` — the hard-coded `raceLabel` map; replace it with `RACES[r].name`
- `src/ui/strings.ts:179` — "Orcs ignore contentment" → "The Gorrakh ignore contentment"
- Comments in `opinion.ts` and `render.ts` (cosmetic)
- `README.md`, store listing copy, and any test that asserts on a race name

---

## Part 2 — Four new races

Spell affinities today: life 2, flame 3, sight 2, shadow 1. The four new races fill that out to three of each.

| New race | Rule | Home ground | Affinity | Playstyle |
|---|---|---|---|---|
| **Sea Elves** | `tidal` | Coast, ocean | Sight | Naval expansion and island-hopping |
| **The Ashari** | `caravan` | Desert | Shadow | Trade, gold and mirage ambushes |
| **The Rimeborn** | `giants` | Tundra | Life | Few, huge, expensive soldiers; fortress cities |
| **The Barrowed** | `undying` | Anywhere | Shadow | Cheap dead that come back as production and mana |

All four are paid races (`free: false`), sold like the other five paid ones.

---

### 1. Sea Elves — `seaelves`

> Elves who left the forests for the tideline generations ago. They build where the land meets the water and
> treat the sea as a road, not a wall.

- **Name / adjective:** Sea Elves / Sea Elven
- **Colour / ink:** `#2a5fa8` (deep sea blue) / `#eef6ff`
- **Affinity:** sight (they steer by stars and read the tides)
- **Rule — `tidal`:**
  *Units embark and disembark without ending their move and have +1 move at sea. Cities work coast and ocean
  for +1 production. Shipbuilding is known from the start. Cities not on the coast make −1 food.*
  - The drawback keeps them on the shore: an inland Sea Elf empire is possible but plainly worse.
- **Unique units:**
  - `galley` → **Wavecutter** — strength 34 (base 30), 5 moves, sight 3. *Galley that is faster, sharper-eyed and a little stronger.*
  - `spearman` → **Reefguard** — +6 when defending on a tile next to coast; heals 10 more on coast. *Spearman that holds the shoreline.*
- **Unique building:** replaces `lighthouse` → **Tidehall** — +2 food, +2 gold, +1 mana.
- **Cities:** Nerethis, Coralhythe, Saltmere, Ithalassa, Pearlwatch, Varennor, Tidesong, Shellhaven, Aelmara,
  Driftholm, Wavecrest, Lirion
- **Computer player:** weight `shipbuilding` → `navigation` → `admiralty` up; prefer coastal city sites heavily;
  policy lean `['commerce', 'learning', 'tradition', 'frontier']`; government lean `monarchy`.
- **Counterplay:** land-locked starts, strong inland rivals, and anyone who brings warships early.

### 2. The Ashari — `ashari`

> Desert caravan-clans who trade in salt, glass and rumour. Their cities are waypoints; their wealth is the road
> between them. Travellers swear the dunes move when the Ashari want them to.

- **Name / adjective:** The Ashari / Ashari
- **Colour / ink:** `#b0447a` (dyed-silk rose) / `#fff0f6`
- **Affinity:** shadow (mirages, veils, things seen and then not)
- **Rule — `caravan`:**
  *Trade routes from your cities yield half again as much and reach 3 tiles farther. Cities work desert for
  +1 food and +1 gold. Walls cost half again as much.*
  - Desert is the worst land in the game for everyone else; for the Ashari it is good land nobody contests.
- **Unique units:**
  - `horseman` → **Dune strider** — needs no horses; desert costs it no extra movement. *Horseman on a desert beast, no horses needed.*
  - `archer` → **Mirage archer** — `hidden: 'desert'` (unseen in desert unless adjacent, like the Greenbow in forest). *Archer that is unseen in desert unless adjacent.*
- **Unique building:** replaces `bazaar` → **Caravanserai** — +3 gold, +1 housing, +1 trade route.
- **Cities:** Qasirah, Sunhollow, Zarim, Tal Sereth, Dunefast, Ombar, Kesh Alun, Glasswell, Saffra, Ishmeru,
  Veyl Qadir, Emberdune
- **Computer player:** weight `riding`, `currency`/trade techs up; value desert tiles as good land when picking
  sites; keep more trade routes running; policy lean `['commerce', 'frontier', 'tradition', 'learning']`;
  government lean `republic` (or whatever the gold-first government is).
- **Counterplay:** cut their trade routes; attack before walls go up (they are dear for them).

### 3. The Rimeborn — `rimeborn`

> Giants of the frozen north. There are never many of them, and they are never in a hurry, and that has always
> been enough.

- **Name / adjective:** The Rimeborn / Rimeborn
- **Colour / ink:** `#9fc4dc` (glacier ice) / `#12324a`
- **Affinity:** life (slow, deep, enduring)
- **Rule — `giants`:**
  *Melee and anti-cavalry units have +6 strength but cost a fifth more. Cities work tundra for +1 food and
  +1 production.*
  - Fewer, bigger soldiers: strong on defence and on a narrow front, weaker when outnumbered or spread out.
- **Unique units:**
  - `warrior` → **Rimehand** — strength 24, which the race rule's +6 makes 30 (base warrior 20, Orc Brute 28); heals 5 more on tundra. *Warrior that hits like a swordsman and mends in the cold.*
  - `catapult` → **Stonehurler** — strength 28, +10 against cities, needs Bronze working instead of Engineering. *Early siege: giants throwing boulders.*
- **Unique building:** replaces `walls` → **Frostwall** — +150 city health (base 100) and a ranged strike;
  enemy units next to the city have 1 less move.
- **Cities:** Hrimvald, Coldhearth, Ysmark, Glacierwatch, Skarrfell, Whitecairn, Brynhald, Eisholm, Tundrin,
  Snowmantle, Grimfrost, Holtvarn
- **Computer player:** value tundra as good land; build fewer, stronger melee units; take early sieges with
  Stonehurlers; policy lean `['discipline', 'tradition', 'frontier', 'learning']`; government lean `monarchy`.
- **Counterplay:** ranged units and cavalry swarms, which the strength bonus does not touch.

### 4. The Barrowed — `barrowed`

> A kingdom that refused to stay buried. The Barrowed raise their soldiers from the cairns of their own dead,
> and every fallen warrior is a debt the grave will repay.

- **Name / adjective:** The Barrowed / Barrowed
- **Colour / ink:** `#3d3d4a` (cairn-stone) / `#b8e0c0` (grave-light green)
- **Affinity:** shadow
- **Rule — `undying`:**
  *When one of your soldiers dies, your nearest city gains production equal to a third of its cost. When an
  enemy soldier dies next to one of yours, you gain mana equal to a tenth of its cost. Your soldiers heal only
  inside your borders or next to a Mage. Cities need a quarter less food to grow, but each has −1 contentment.*
  - Losing units hurts them less than anyone; holding ground far from home hurts them more.
- **Unique units:**
  - `warrior` → **Risen** — costs 25 (base 40), no upkeep, strength 18. *Cheap warrior with no upkeep.*
  - `mage` → **Bonecaller** — when an enemy soldier dies next to it, a Risen rises on that tile (once a turn). *Mage that raises the fallen.*
- **Unique building:** replaces `monument` → **Ossuary** — +2 culture, +2 mana.
- **Cities:** Cairnmoor, Lastlight, Mourne, Ossaline, Hushfold, Graveholt, Sorrowmere, Pallidum, Wanewatch,
  Dirgeham, Stillwater, Cendre
- **Computer player:** trade Risen freely; fight near its own borders; build Bonecallers once Enchanting is
  known; policy lean `['tradition', 'discipline', 'learning', 'frontier']`; government lean `magocracy`.
- **Counterplay:** draw them out of their borders, where they cannot heal; use ranged attacks so no enemy
  soldier dies beside a Bonecaller.
- **Note:** city name "Little Barrow" (Hollin) is close to this race's name; rename it to "Little Hollow" if the
  overlap reads badly.

---

## What changes in the code

| Area | Change |
|---|---|
| `src/engine/types.ts` | Add `'seaelves' \| 'ashari' \| 'rimeborn' \| 'barrowed'` to `RaceId`. |
| `src/engine/data.ts` | Four `RACES` entries; `RACE_LIST`; `AFFINITY`; add `tidal`, `caravan`, `giants`, `undying` to `RaceRule`; rename existing `name`/`adjective`. |
| Engine rules | New rule hooks: embark cost and sea move (`tidal`), trade route yield/range and wall cost (`caravan`), unit cost and strength (`giants`), death hooks, healing limit and food/contentment (`undying`). The Mirage archer's `hidden: 'desert'` widens the existing `hidden` field. The Bonecaller's raise needs a new on-kill hook next to `killHeal`. |
| `src/ai/ai.ts` | `POLICY_ORDER`, `GOV_OF`, tech weights, site scoring for coast / desert / tundra, unit choice for Rimeborn and Barrowed. `walkOf` is unchanged except Sea Elves' cheaper embarking. |
| `src/ui/render3d.ts` | City `STYLES` and unit `Folk` for each new race. |
| `src/platform/store.ts` | Four new products; the "all races" bundle already covers future races. |
| `src/ui/strings.ts`, `README.md` | Rule text, "eight races" → "twelve races", renamed race strings. |
| Tests | Rules tests per new rule; run `BALANCE=1 N=200 SIZE=small npx vitest run tests/balance.test.ts` and tune the numbers above until no race wins far more or less than the rest. |

The numbers in this document are starting points for that balance pass, not final values.

---

## As built (Godot game)

Built on 2026-12-18 in `godot/Meridian.Core` (rules), `godot/game` (looks) and `godot/Meridian.Parity/ChecksRaces.cs`
(14 rule checks). The renames in Part 1 are applied too (Drakkull kept): only names and adjectives shown to
players changed; the internal ids (`humans`, `elves` and so on) did not, so saves and purchases are unaffected. Where the build differs from Part 2, this list wins:

- **Sea Elves**, renamed **the Nerethi** (adjective Nerethi) after their capital, Nerethis, to match the other renames; the
  internal id stays `seaelves`. Otherwise as designed. The Tidehall replaces the Lighthouse, so it keeps the Lighthouse's +1 food on coast
  tiles. They start knowing Sailing (not Shipbuilding). All their ships ignore reefs and pack ice, not only the
  Wavecutter. The Harbour reef bonus from the race review is in.
- **Ashari:** routes pay **1.25×** gold (not 1.5×) and reach 3 tiles farther; the Caravanserai gives **no extra
  route**. Both were cut after balance tests: at 1.5× plus an extra route, Ashari routes earned 2.6 times anyone
  else's and they won 42% of their seats. The Dune strider is strength 32 and needs no horses.
- **Rimeborn:** the Frostwall keeps normal wall health and instead takes a move from every hostile unit beside the
  city at the start of its turn. Glacier is walkable for them at 2 moves and worked for 1 food and 2 production.
- **Barrowed:** **no contentment penalty** and the Risen is a normal-strength warrior (20) at 25 cost with no upkeep.
  With −1 contentment per city, their small cities ran at a permanent −15% on every yield, and they won 3% of
  their seats. Their builders can sour land to blightmoor (the race review's suggestion). A Bonecaller raises a
  Risen on a free tile next to where the enemy fell, once a turn.
- **Looks:** each race borrows an older people's buildings, gear shapes and mounts in its own colours (Sea Elves:
  Elves; Ashari: Lizardfolk; Rimeborn: Dwarves; Barrowed: Dark Elves), with its own emblem, interface theme and
  figure proportions.

**Balance**, 720 computer matches on small maps, 240 seats per race, fair share 60 wins:

| Race | Wins | | Race | Wins |
|---|---|---|---|---|
| Dark Elves | 77 | | Barrowed | 56 |
| Ashari | 77 | | Orcs | 55 |
| Sea Elves | 73 | | Rimeborn | 53 |
| Drakkull | 66 | | Humans | 51 |
| Dwarves | 61 | | Lizardfolk | 46 |
| Wood Elves | 60 | | Halflings | 45 |

Every race is inside the project's tolerance. The Ashari and Sea Elves sit at the top with the Dark Elves.
