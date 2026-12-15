# Deeper systems: land, resources, rule, loyalty, memory, dread, and a spell tree

Date: 2026-12-15. Asked for by the owner: "Add 1, 3, 4, 5, 6, 7. Can we add a whole new
skill tree for spell learning" (the numbers refer to the list of options offered that day;
2, army supply, was not chosen). Every number below is the builder's call and is expected
to move during balance runs; the shape of each rule is the decision.

## Intent

Make the systems that exist push against each other so that turns carry trade-offs,
rather than add things to learn. Each part below names what it leans on.

## What already existed (found before designing)

- Quarters already have adjacency yields (Academy by mountains, Forge by mines, and so on).
- Strategic resources are already stockpiles; a unit spends 5 when trained and nothing after.
- Cities already have contentment, and unrest at a balance of -3 stops growth and building.
- Governments and policies are pure bonuses; policies are bought once and kept.
- War and peace is a pairwise flag; computer players hold no opinion of anyone.
- The dark power's Citadel rises on a turn fixed at the start of the match.
- Six spells, each unlocked by an ordinary technology.

## Approaches considered

1. **Deepen in place (chosen).** Each part extends the rule that is already there, keeps
   the state plain JSON, and is something the computer player can score.
2. New subsystems beside the old (a separate loyalty map layer, caravan units, a diplomacy
   screen of deals). More to build and to learn; rejected.
3. Numbers only (bigger adjacency, harsher unrest). Cheap, but adds no decisions; rejected.

## Rules

### 1. The land matters
- **Ranges and deep woods.** A mountain that touches at least two other mountains is part
  of a range; a forest that touches at least two other forests is deep wood. An Academy or
  Forge gains a further +1 for each adjacent range tile; a Sanctum or Academy a further +½
  for each adjacent deep-wood tile. (These are the same joins the 3D map now draws.)
- **Improvements work together.** A farm with two or more adjacent farms yields +1 food
  (needs Irrigation). A mine or quarry beside a Forge quarter yields +1 production. A lumber
  camp on or beside a river yields +1 production (needs Engineering). A pasture beside a
  Garrison quarter yields +1 production.
- **Garrison gets adjacency:** +2 city strength for each adjacent hills or mountain tile.
- **Plaza:** +1 culture for each adjacent wonder.
- The placement view shows, for each tile a quarter could go on, what it would yield there.

### 3. Resources are consumed
- A unit that needed a strategic resource to train now also draws on it: 1 of each needed
  resource every 5 turns per unit (kept as a per-turn fraction of income).
- When a stock is empty and income does not cover the draw, the units that need it are
  **ill-supplied**: -25% strength and they do not heal. Nothing is disbanded.
- Foundry draws 1 iron every 5 turns for its bonus; without it, it gives half.
- Crystal becomes a stock like the others, drawn by the higher spells (see the spell tree).
- Race rules that waive a need (Man-at-arms, Saurian) waive the draw too.
- Stocks can be traded as before; the trade view shows each side's draw and income.

### 4. Rule has a price
- Each government keeps its bonus and gains a cost:
  - Monarchy: -1 loyalty a turn in every city more than 8 tiles from the capital.
  - Republic: soldiers cost 10% more; -1 contentment in every city while in a war you declared.
  - Warhost: -1 lore in every city.
  - Magocracy: -1 production in every city; your spells add half again as much dread.
- Changing government brings 3 turns of **turmoil**: no culture or lore, -2 contentment
  everywhere. The existing cooldown stays.
- Policies come in opposed pairs; adopting one closes the other for the rest of the match:
  Tradition / Frontier, Commerce / Learning, Discipline / Masons, Patronage / Caravans.

### 5. Loyalty
- Every city has loyalty from 0 to 100 (starts at 100; a captured city starts at 40).
- Each turn it moves by the sum of: contentment balance (capped at +3 / -4); +1 for a
  garrisoned soldier; +1 in the capital and in cities with a Plaza; -1 for every 5 tiles
  beyond 8 from the capital; -1 for each rival city within 6 tiles whose culture a turn is
  higher than this city's (-2 if double); -2 during turmoil; +1 for a governor hero.
- Below 30 the city is **restless**: -25% to all yields. At 0 it **breaks away**: it joins
  the rival pressing hardest on it, or becomes a city-state if none is. Units in it are
  moved outside. A capital never breaks away.
- Orcs, whose cities ignore contentment, take loyalty from fighting instead: +2 while an orc
  unit has fought within 15 turns, -2 otherwise.
- The city panel lists the lines; the map marks restless cities.

### 6. Rivals remember
- Each player holds an **opinion** of each other player, -100 to 100, as the sum of dated
  entries that fade by 1 a turn: declared war on me (-40), broke a truce or pact (-60, and
  -20 with everyone who has met you), took my city (-30), razed a city (-15 with everyone),
  settled within 4 tiles of my border (-10), a completed trade (+5, up to +20), a gift of
  gold (+1 per 10 gold, up to +25), at war with my enemy (+15), allied with my city-state's
  rival (-10).
- **Fear of the leader.** A player whose fame is half again the next highest, or who is
  within a fifth of any victory, is feared: -25 with everyone, and feared players can be
  targeted by a league of the others (each computer player with opinion under 0 may join a
  war on them without the usual army check).
- Computer players use opinion: they declare war sooner on those they dislike, refuse trades
  below -20, accept peace sooner above +20, and will not start a war above +40.
- New actions: **gift gold**, and a **pact** (non-aggression, 30 turns) available at +30.
- The Realm panel shows each rival's opinion of you and the lines that make it up.

### 7. Dread
- The dark power no longer comes on a fixed turn. A world **dread** meter runs 0 to 100:
  +1 every 4 turns; +3 when a city is captured, +6 when one is razed; +1 for every 3 units
  lost in wars between players; +2 when a ruin is plundered; the dread cost of Shadow spells.
  It falls by 1 for each thrall slain, by 4 for each lair cleared, and by the Hallow spell.
- At 25: omens (raiders +5 strength). At 50: the Citadel rises. At 75: thralls come twice as
  often. At 100: every thrall gains +10 strength until dread falls below 90.
- Each player carries **taint**: their own share of the dread they caused. Thralls prefer
  the lands of the most tainted player; the least tainted gains +1 contentment in every city
  once the Citadel stands.
- Throwing down the Citadel still ends the dark power, and sets dread to 0.

### The spell tree
- Spells leave the technology tree. Rites still opens magic; Enchanting and Arcana raise
  the tier you may study (1–2, 3, 4).
- **Study.** Choose a spell to study, as with research. Each turn, mana income (not the
  stock) also counts toward it. Costs by tier: 20, 50, 110, 200.
- Four schools of five spells, each spell needing the one before it in its school; the
  fifth is the school's mastery.
  - **Life:** Mend → Harvest blessing → Regrowth (a forest or farm tile restored, +1 food
    there for 10 turns) → Sanctuary (a city cannot lose loyalty and heals units for 8 turns)
    → Hallow (-10 dread, -15 of your taint; long cooldown).
  - **Flame:** Firebolt → Haste → Flame wall (enemies entering a line of 3 tiles take 20)
    → Meteor (40 damage to a tile and 15 to those beside it, may hit a city's walls)
    → Warcall (all your units +5 strength for 3 turns).
  - **Sight:** Farsight → Veil (your units in a 2-tile area unseen for 3 turns) → Scry (see
    a rival's stocks, study and opinion lines for 10 turns) → Sway (a rival city within
    range loses 15 loyalty) → Foresight (see every rival's next production and target).
  - **Shadow:** Wither (an enemy tile's improvement is ruined) → Banish → Raise thrall (a
    thrall fights for you for 10 turns; +3 dread) → Blight (a rival city -50% food for 6
    turns; +5 dread) → Dominion (take control of the nearest thralls for 5 turns; +8 dread).
- Tier 3 spells cost 1 crystal to cast and tier 4 and masteries cost 2, besides mana.
- Affinities: Elves study Life at 25% less, Dark Elves Shadow, Humans Sight, Drakkull Flame;
  Lizardfolk Life, Dwarves Flame, Halflings Sight, Orcs Flame.
- A computer player picks the school its race leans to, then the cheapest open spell.

## Constraints

- The web rules are the reference: each part lands in TypeScript first with tests; traces
  are re-recorded; the C# port must replay them exactly and pick the same computer moves.
- State stays plain JSON; `STATE_VERSION` goes to 7 and older saves are discarded.
- `applyAction` validates through `canDo` and never partly changes the state.
- Balance bar unchanged: every race between 12.5% and 50% of seats over 120 small matches.
- Matches must still end: the share reaching turn 1000 must not rise.

## Order of work

1. Web rules, computer player and tests for parts 1, 3, 4, 5; balance run.
2. Web rules, computer player and tests for parts 6, 7 and the spell tree; balance run.
3. Web interface for all of it.
4. C# port and replay check; Godot interface (a spell tree screen in the style of the new
   tech tree, loyalty and opinion lines, dread meter, placement preview).

## Left to the builder

Exact numbers; which existing helper each line hooks into; the wording of log lines;
how the computer player weighs each new thing, so long as it uses all of them.

## Results: parts 1, 3, 4, 5

Built in the web rules, the computer player, the tests and the web interface. `STATE_VERSION`
is 7. Parts 6 and 7 and the spell tree are not built.

### Numbers that differ from the design
- **Range bonus is +½, not +1**, for each adjacent range tile (Academy, Forge). At +1 dwarves
  ran away with the balance run. Deep wood stays +½.
- **Idle orcs lose 1 loyalty a turn, not 2** (still +2 while fresh from battle). At -2 orcs
  fell under the balance bar.
- **Distance** loses 1 loyalty for each started 5 tiles beyond 8 (9..13 tiles: -1, 14..18: -2).
- A city that **joins a rival** by breaking away arrives with loyalty 50 (the design gave no
  number); a city that becomes a city-state gets one warrior as garrison.
- Republic's "soldiers cost more" is 10%. Turmoil is 3 turns, -2 contentment, -2 loyalty.

### Rule shapes changed, and why
- **Plaza: +1 culture for each wonder in an adjacent city centre.** Wonders are held by the
  city, not placed on tiles, so "adjacent wonder" has no tile to touch.
- **Crystal is a stock, but nothing draws it yet** and computer players neither offer nor ask
  for it in trade until the spells that draw it exist.
- **Ill-supply is worked out at the start of a player's turn and after a trade**, and kept
  in the state (`Player.short`), rather than recomputed on every look.
- **The draw is kept as fifths owed** (`Player.owed`): each unit adds 1 a turn, and every 5
  owed takes 1 from the stock, so the stock itself stays a whole number.
- **Breaking away happens at the start of the owner's turn** in which loyalty reaches 0.
  The "rival pressing hardest" is the one whose cities within 6 tiles out-culture the city
  by most; with none, it becomes a city-state.
- Orc cities take no contentment line at all (they never had contentment); the old orc
  penalty line is now labelled "Idle: no battle in 15 turns" so "restless" means only loyalty.
- Republic's contentment cost applies while the realm is in any war it declared (-1 in
  every city), not per war.

### Deferred
- **+1 loyalty for a governor hero**: heroes cannot be stationed in a city yet.
- **Magocracy: spells add half again as much dread**: dread does not exist yet.
- **Crystal drawn by the higher spells**: with the spell tree.
- **Sway**: the hook is `addLoyalty(s, city, n)` in `src/engine/loyalty.ts`.

### Notifications
Each is one notice per event per turn (several cities or units are batched into one), with
map coordinates where there is a place. "Alert" marks the must-see ones.

Added with the new rules:
- A city turns restless (alert); several are batched: "3 cities are restless ...".
- A city is loyal again.
- A city is about to break away, loyalty under 10 (alert).
- A city has broken away to a city-state or to a rival (alert to the old owner), and a city
  has joined you (alert to the new owner).
- Units are ill-supplied (alert; once per resource, naming how many units), and supplied again.
- A stock is running out: more drawn than comes in and under 5 turns left.
- A Foundry runs at half for lack of iron, and at full again.
- Government chosen; turmoil begins; turmoil has passed.
- A policy closes its opposite.

Added for events that had none:
- A rival's border (by culture or by purchase) takes land beside one of your cities.
- A city has eaten its stores and cannot feed itself (batched).
- A city has no room left to grow: housing full (batched; once when it fills).
- A unit has earned a promotion (counted into one notice a turn).

Already there, left as they were: a trade route ending (lost or cut by war); a wonder
finished elsewhere while you were building it (with the gold returned); a city with nothing
to build; research finished and "Choose what to research"; a policy ready to adopt; war,
peace, city captured, age awards, the Citadel.

### How the computer player uses it
- Places quarters by the same preview the player sees (ranges, deep wood, Garrison on high
  ground, Forge beside mines, Garrison beside pastures) and sends builders to tiles whose
  improvement gains from its neighbours.
- Trains or upgrades a unit that needs a resource only if income covers the draw or the
  stock lasts 20 turns; buys a resource it is short of.
- Scores each government by bonus less cost for its own realm (far cities under Monarchy,
  wars under Republic, lore under Warhost, production under Magocracy) and changes only in
  peace, with every city steady, for a clear gain.
- Scores each policy against its opposite before closing one.
- Garrisons wavering cities first, weighs a Plaza and culture buildings higher where loyalty
  is slipping, settles nearer the capital, prefers restless rival cities as targets and
  holds back from far ones it could not keep.

### Balance
`BALANCE=1 N=120 SIZE=small npx vitest run tests/balance.test.ts`, wins out of 60 seats:

| Race | Before | After |
| --- | --- | --- |
| Humans | 10 | 10 |
| Elves | 14 | 13 |
| Dwarves | 13 | 15 |
| Orcs | 14 | 11 |
| Dark Elves | 20 | 23 |
| Lizardfolk | 13 | 10 |
| Halflings | 22 | 15 |
| Drakkull | 14 | 23 |

All eight are between 8 and 30. Matches reaching the turn cap (won on Fame): 69 of 120
before, 56 after. Victories after: Fame 56, Wonders 53, League 11.

The run is sensitive: one small change to how the computer player weighs a policy moved a
race by as much as 9 wins. Three earlier full runs each put one race under the bar (orcs 2,
orcs 7, lizardfolk 7). The opposed policy pairs are the largest single cause of change:
they halve what culture buys, and the races that used to adopt everything feel it most.
Loyalty rarely bites between computer players (under 1% of city-turns restless); it is felt
mostly by captured and far-flung cities.
