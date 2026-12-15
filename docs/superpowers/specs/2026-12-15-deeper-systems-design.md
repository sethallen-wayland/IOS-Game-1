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
