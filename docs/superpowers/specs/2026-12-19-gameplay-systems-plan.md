# Gameplay systems: review against Civilization VI, and a plan

Date: 2026-12-19 · Status: proposal, nothing built · Applies to the Godot game (`godot/Meridian.Core`)

## Why

The game has grown a lot of systems (biomes, magic, dread, heroes, twelve races), but the core strategy systems
underneath are still thin. One research tree of single unlocks, eight permanent policies chosen once, four flat
governments, and trade that is a menu of city pairs. Civilization VI is the closest model: our quarters, adjacency,
loyalty, contentment and housing, city-states and combat formula already follow it. This document compares each
core system with Civ VI, says what to take and what to leave, and orders the work.

### Principles

1. **Decisions, not bookkeeping.** This is a phone game first. Add choices a player weighs every few turns. Don't
   add per-turn chores (no trader units to escort, no religion to spread unit by unit).
2. **Every system feeds another.** A tradition unlocks policy cards; cards change what quarters yield; quarters
   decide what trade routes pay; trade routes build roads that armies use.
3. **Keep what is ours.** Combat stays deterministic, with an exact preview. Magic, dread, heroes and biomes stay;
   they fill the role Civ VI gives to religion, great people and natural disasters.
4. **Measure everything.** Each change is judged by the C# rule checks and the balance simulation
   (`Meridian.Parity -- balance`), the same way the race review was.

## Where each system stands

| System | Today | Civ VI | Gap |
|---|---|---|---|
| Combat formula | `30 × 1.04^diff`, deterministic, 100 health, −1 per 10 health lost | `≈30 × e^(diff/25)` with ±20–25% random | None worth closing; ours is exact and previewable |
| Combat modifiers | Flanking +2 per adjacent friend (attacker), fortify +3/level, rough ground +3, behind a river +5, anti-cavalry +10, ranged and siege −17 | Same, plus **support** (+2 per adjacent friend for the defender) | No support; defence is weaker than attack |
| Promotions | 4 flat picks per class, any order | A tree of 7 per class: branches, then a capstone | Shallow; no build-up of veteran identity |
| Cities in war | Walls: +100 health and a ranged strike | Walls are a separate **outer defence** layer: melee does 15% to it, ranged 50%, siege units full | Siege units barely matter; walls are just more health |
| Unit stacking | One unit per tile | **Corps / armies**: merge 2–3 units into one stronger unit | Late-game clutter on small screens |
| Research | One tree: 40 techs in 5 tiers, mostly one unlock each, paid in lore | **Two trees**: technologies (science) and civics (culture), each with **boosts** (Eureka / Inspiration, about 40%) for doing things in play | No reason to play toward a tech; culture has no tree |
| Governments | 4, each a flat bonus and cost; unlocked in age 1 | Tiered governments that are **slot layouts** for policy cards, with an inherent bonus and a legacy | Government choice is one number; no growth through the match |
| Policies | 8 permanent picks in 4 opposed pairs, paid with culture | ~100 **policy cards** in military, economic, diplomatic and wildcard slots, swapped for free on each new civic | Choices are made once and never revisited |
| Trade | Pick a city pair; gold by distance, +foreign bonus; raided by nearby roamers | Trader units; **domestic routes** send food and production, **international** send gold; yields set by the destination's districts; routes **build roads** and **trading posts** extend range | Trade ignores quarters, never feeds growth, and roads come late |
| Diplomacy | Opinion with memories, pacts, gifts, resource deals, league of city-states | Grievances and **casus belli**, alliance types that level up, emergencies, World Congress | Wars have no reasons or costs beyond opinion |
| City-states | Influence; friend and ally bonuses by kind | Envoys; type bonuses at 1/3/6 envoys; a unique **suzerain** bonus per city-state | Every city-state of a kind is the same |
| War cost | Republic only: −1 contentment in a war you declared | **War weariness** for everyone, worse when far from home | Endless war is free for most |
| Eras | 5 ages with awards | Golden and dark ages from era score, with dedications | Ages pass without the player shaping them |

What we already do well, and keep: quarters and adjacency, loyalty, contentment and housing, strategic stocks,
heroes and artifacts, magic schools, dread and the Citadel, biomes, deterministic combat previews, and race
identity.

## The proposals

Ordered by how much they add for the work. The sizes are rough: S is days, M a week or two, L several weeks
(the computer player is the larger part of every one).

### 1. Two research trees with boosts (L) — the biggest win

- **Lore tree** (technologies): keep about 40 nodes in the 5 ages, but give each 2–3 unlocks instead of one, and
  fix the order:
  - Roads come with **The Wheel** in age 1, not Engineering in age 3.
  - The Library moves next to the Academy quarter (both early); Scholarship opens the College instead.
  - Techs that only reveal something (Starmetal) or give a flat +10% (Lore of Ages) gain real unlocks.
- **Traditions tree** (new, paid in culture): about 24 nodes. It opens governments, policy cards, the Plaza and its
  buildings, pacts and alliances, extra trade routes and city-state levers. Culture today only buys policies; this
  gives it a full tree of its own.
- **Boosts**: each node of both trees has an *insight* (lore) or *inspiration* (culture), worth **40%** of its cost,
  for doing something in play. Examples that tie into what exists:
  - Sailing: found a city on the coast. Cartography: meet a realm across the ocean.
  - Navigation: chart 20 ocean tiles (the explore fix makes ships do this).
  - Masonry: build a quarry. Bronze: work an iron tile. Archery: kill a unit with an archer.
  - Enchanting: cast 5 spells. Siegecraft: take a city with walls.
  - Each race gets one boost of its own (the Nerethi on Shipbuilding, the Durn on Masonry).
- The interface shows each boost's condition on the node, so players plan toward it.

### 2. Governments as slot layouts, policies as cards (M)

- **Slots**: Martial, Economic, Civic and Wild (a Wild slot takes any card).
- **Governments in three tiers**, opened by traditions:
  - Tier 1: **Chiefdom** (1 Martial, 1 Economic). Everyone starts here, so the choice starts small.
  - Tier 2: **Monarchy** (2 Martial, 1 Economic, 1 Civic), **Republic** (2 Economic, 1 Civic, 1 Wild),
    **Warhost** (3 Martial, 1 Economic), **Magocracy** (1 Martial, 1 Economic, 1 Civic, 1 Wild).
  - Tier 3 (age 4): three more, each with 6 slots and a strong inherent bonus.
- Each government keeps one inherent bonus (today's bonuses, trimmed) and leaves a **legacy card** once you have
  held it for 20 turns, so changing government is a gain as well as a loss.
- **Cards** (about 30): today's 8 policies become cards, with no opposed pairs and none permanent. Add new ones
  that bend the other systems: +1 trade route; settlers cost less; +2 support for units in your land; quarters'
  adjacency +1; spells cost less; units heal more in enemy land; city-state influence decays slower.
- Cards change for free whenever a tradition completes, otherwise for gold. Players revisit their choices through
  the whole match.
- Turmoil on a government change stays, but shorter (2 turns).

### 3. Trade that builds the empire (M)

- Keep routes as an order, not a unit to escort (phones). But show the caravan travelling its path on the map.
- **Domestic routes** send food and production to the destination (a new city grows faster), by the destination's
  quarters (+1 food per Harbour, +1 production per Forge, and so on).
- **Foreign routes** send gold to the origin by the destination's quarters (Market, Harbour), plus 1 lore when the
  destination knows more techs. The destination gets a little gold too, so routes are welcome.
- **Routes build roads** along their path. Roads stop being a late, builder-only job.
- **Trading posts**: a completed route leaves a post in the destination, which extends route range from there.
- **Raiding**: a hostile unit or raider standing on the path stops the route's yield, not only one near the ends.
  Protecting trade gives armies something to do in peace.
- Capacity: one per Market quarter and one per Harbour quarter, plus cards and the Grand Bazaar.

### 4. Combat depth without clutter (M)

- **Support**: +2 when defending for each adjacent friendly soldier (the mirror of flanking). Lines become worth
  holding.
- **City walls as a layer**: walls have their own health that must fall before the city's. Melee does 15% to walls,
  ranged 50%, siege units full. Siege engines and the Stonehurler finally have a job. Today's +100 health becomes
  the wall layer.
- **Promotion trees**: per class, 2 first-level choices, each leading to 2 second-level, then a capstone (7 in all,
  like Civ VI). Today's 4 promotions per class become the first two levels. Capstones give identity (for example a
  cavalry capstone: move after attacking).
- **Corps**: from the Tactics tradition, merge two units of a type into a corps at +8 strength; armies (three) at
  +14 later. Fewer units on the map, which matters on a phone.
- **War weariness** for every realm: each turn at war and each soldier lost costs contentment, more for wars far
  from home and for wars you declared. Replaces the Republic's special rule. Peace treaties clear it over time.
- Pillaging gives gold and heals the pillager (today it only harms).

### 5. Reasons for war, and alliances (M)

- **Casus belli**: declaring war is a **surprise war** (big opinion and weariness penalty) unless the target gave
  you a reason: it broke a pact, took your city, blighted your land, or holds a city-state you were allied to.
  The opinion memories already record these events.
- **Alliances** in three kinds (research, trade, military), each levelling up over 30 turns. A research alliance
  shares part of the lore of boosts; a military one gives +3 support beside an ally's units.
- **Emergencies**: when one realm takes another's capital or nears a victory, others may join a temporary
  coalition with a reward. The "feared leader" logic already does part of this.

### 6. City-states with character (S)

- Each city-state gets a **suzerain bonus** of its own (not just by kind): a unique unit, a tile improvement, or a
  rule, given to whoever is its ally.
- Keep influence, but show the thresholds (friend 30, ally 60) and the suzerain bonus on the city-state's panel.

### 7. Ages the player shapes (S–M, later)

- Each age, **momentum** from milestones (first to a quarter, a wonder, a city taken, a spell school mastered)
  decides whether the next age is a **golden age** (a choice of one of three bonuses) or a **lean age** (loyalty
  falls, but momentum earns more next time). Builds on the existing age awards.

## What not to take from Civ VI

- **Random combat rolls.** Exact previews are part of this game's feel, and they help the computer player.
- **Religion.** Magic, dread and the spell schools already fill this role.
- **Great people as a separate economy.** Heroes cover it; a later step could let quarters earn hero points.
- **Espionage, climate change, tourism and World Congress.** Too much for a phone match of 120–250 turns.
- **Trader units.** Escort chores; routes stay orders.

## Order of work

| Phase | What | Why first |
|---|---|---|
| 1 | Support bonus, wall layer, war weariness, pillage gold (parts of §4) | Small, fixes how war feels, and gives the trees below something to unlock |
| 2 | Traditions tree, governments as slots, policy cards (§1 civics half, §2) | Culture gets a purpose; choices become repeatable |
| 3 | Boosts on both trees, lore tree clean-up (§1) | Turns research from waiting into goals |
| 4 | Trade rework (§3) | Ties quarters, growth and roads together |
| 5 | Promotion trees and corps (§4) | Late-game depth and less clutter |
| 6 | Casus belli, alliances, emergencies, city-state suzerains (§5, §6) | Diplomacy with stakes |
| 7 | Ages with momentum (§7) | Once the rest is stable |

Each phase:

- bumps the state version, with a `migrate` step for saves;
- teaches the computer player the new system (the bulk of the work every time);
- adds rule checks;
- runs 720-match balance simulations before and after, as in the race review, and notes the results in that
  phase's design document.

## Open questions

1. **Match length.** Two trees and cards add choices. Should the turn limits (120–250 by map size) grow, or should
   costs fall so a match plays in the same time?
2. **Trader units after all?** Routes as orders are kinder on a phone. Some players like moving caravans; we
   could offer both.
3. **Corps.** They cut clutter but change how combat looks. Worth it, or keep one unit per tile?
4. **Where to start.** Phase 1 is the smallest, and Phase 2 the biggest change in feel.

---

## Phase 1, as built (2026-12-19)

In `godot/Meridian.Core`, with 8 rule checks in `godot/Meridian.Parity/ChecksCombat.cs`. State version 11.

- **Breaking away (added at the user's request):** a land unit stepping out of a tile beside an enemy fighter (melee,
  spear or cavalry) pays 1 extra move, cavalry included. Fliers, ships and units afloat are free of it. The zone of
  control stays: entering such a tile ends the move. Move orders plan around it, so they swing wide of enemies when
  they can.
- **Support:** +2 when defending for each friendly soldier beside the defender, not inside a city.
- **Walls as a layer:** 100 wall health that must fall before the city is harmed. Siege engines do full damage to it,
  ranged units half, melee 15%. Walls mend 15 a turn when not attacked; a captured city loses them as before. City
  health is now 200 with or without walls. Version 10 saves turn any city health over 200 into wall health. The
  attack preview says when the walls take the blow, and both city sheets show a walls bar. The computer player
  counts damage to walls when choosing attacks.
- **War weariness:** +1 a turn per war (+1.5 in a war you declared), +2 per soldier lost to another realm, −3 a turn
  at peace. Each 15 points cost **5% of every yield** in every city, up to −20%. A Republic tires half again as fast
  and a Warhost half as fast; this replaces the Republic's old contentment rule. Computer players weary of war seek
  peace sooner. A first version took the weariness from contentment instead; the Gorrakh ignore contentment, so
  they won 92 of 240 seats, and the weariness was moved to yields so it falls on every race.
- **Pillage:** 25 gold for an improvement, 50 for a quarter (the Gorrakh Raider's 50 still comes on top).

Balance, 720 computer matches, the same seeds, fair share 60 of 240:

| | Before | Phase 1 |
|---|---|---|
| Wins, lowest to highest | 45 (Hollin) to 77 (Nyxari) | 43 (Rimeborn) to 74 (Nerethi) |
| Gorrakh | 54 | 63 |
| Rimeborn | 52 | 43 (to watch: their melee sieges now meet walls) |
| Wars declared / peace made | 4,960 / 7,053 | 5,994 / 8,230 |
| Victories: fame, league, wonders | 317, 94, 306 | 358, 77, 285 |

No match in either run ended in a conquest victory; walls make that rarer still. Taking cities is a question for
the later phases (siege support units, the tradition that opens them).

## Phase 2, as built (2026-12-19)

State version 12.

- **Traditions**: a second tree of 20 nodes in five tiers, studied with culture as research is with lore (costs 25 / 45 / 75 / 110 / 150).
  Completing one opens its cards or government, gives 2 Fame, and makes card changes free for the rest of that turn. Diplomatic
  Service, Bureaucracy, Grand Strategy and Enlightenment each add a slot to every government (Enlightenment also +15 Fame).
- **Governments are slot layouts.** Every realm starts as a Chiefdom (1 Martial, 1 Economic). Monarchy, Republic (Statecraft),
  Warhost (Military Training) and Magocracy (Mysticism) are tier 2; Empire (Imperium), Commonwealth (Mercantilism) and Arcanum
  (High Arcana) are tier 3. Leaving the Chiefdom is free; any later change brings 2 turns of turmoil and must wait 20 turns.
  A government held 20 turns leaves a legacy card for a Wild slot. Magocracy's cost is now −1 gold a city (it was −1 production).
- **Policy cards** (22 plus 7 legacies) fill slots of their kind, or Wild. Filling an empty slot is free; taking a card out costs
  20 gold + 15 an age, except on a free turn. Cards that no longer fit a new government are put away, the latest first.
- Opposed policy pairs and the age gate on governments are gone. Old saves keep their government and cards, with the traditions
  behind them granted.
- Computer players choose traditions by what they open (with a lead toward the race's habitual government), governments by bonus
  plus slot value, and cards by a per-card score, swapping only on free turns.
- UI: Traditions tree (the research tree's renderer, now shared), a Traditions button beside Research in the bottom bar (key T),
  government slots shown as coloured cards in the Realm panel, open cards below, governments with their slot layouts.

Balance (720 matches, small): humans 70, elves 56, dwarves 53, orcs 59, darkelves 62, lizardfolk 57, halflings 56, drakkull 65,
seaelves 85, ashari 62, rimeborn 54, barrowed 41 (of 240; fair 60). Victories fame 305, league 77, wonders 338. Barrowed (lost the
most from eight permanent policies becoming four slots) and Sea Elves are the ones to watch in the final pass.

## Phase 3, as built (2026-12-19)

State version 13.

- **Boosts**: every tech (insight) and tradition (inspiration) has a deed that takes 40% off its cost once done. Deeds are read from
  the world as a realm's turn begins (cities held, improvements, quarters, buildings, soldiers, spells known, routes, wonders), so no
  event counters are kept. Each race starts with one tech boosted (Ardeni Trade, Sylvaren Archery, Durn Masonry, Gorrakh Bronze,
  Nyxari Enchanting, Sszathi Irrigation, Hollin Brewing, Drakkull Riding, Nerethi Shipbuilding, Ashari Guilds, Rimeborn Drill,
  Barrowed Rites). Boosts are told as one Insight or Inspiration notice a turn.
- **Lore tree order**: The Wheel (tier 1) opens roads (Engineering gives river lumber camps instead); the Library comes with Runes
  beside the Academy quarter; Scholarship opens the College; Academies adds +2 lore to every College; Starmetal adds +1 production
  in Forge cities; Lore of Ages names the Great Work it already opened.
- Old saves gain their race's boost, and The Wheel if they had Engineering.
- UI: each node of both trees shows its deed (bolt) or "Boosted: 40% off" (check); a race's own unit or building takes the place of
  the unlocks line, which stays in the tooltip. The research tree fits a 1280×800 window again.

Balance (720 matches, small): humans 60, elves 64, dwarves 61, orcs 67, darkelves 58, lizardfolk 52, halflings 58, drakkull 61,
seaelves 75, ashari 59, rimeborn 56, barrowed 49. Victories fame 309, league 98, lore 23 (the first lore victories), wonders 290.

## Phase 4, as built (2026-12-19)

State version 14.

- **Routes at home** feed the city they reach: +2 food and +1 production (+1 food with a Harbour there, +1 production with a
  Forge), and +1 gold to the origin. **Routes abroad** earn the origin 2 + distance/4 gold, +2 per Market quarter and +1 for a
  Harbour at the destination, and +1 lore from a realm that knows more techs (or a lore city-state). The destination still gets +1.
- Each route has a **path** (cheapest way over land and coast, roads cheaper, mountains and ocean dearer). **Caravans lay road**:
  each route paves the next unpaved land tile on its way each turn, except in the land of a realm at war with it.
- **Raiding**: a raider, thrall or soldier of a realm at war on the path or beside it (or within 2 of either end) stops the route.
- **Trading posts**: a route that runs its 30 turns leaves a post in its destination; reach (12) may be measured from any post
  within reach of the origin.
- **Capacity**: 1, plus one per Market and per Harbour quarter (up to 4), plus cards, Commonwealth and the Grand Bazaar.
- Computer players value food and production for young cities over gold when choosing routes.
- UI: route lines say what they give ("+2 food, +1 production there · +1 gold"); the 3D map draws the viewer's routes as amber
  dashed threads with the caravan, a ringed dot, moving one tile a turn.

Balance (720 matches, small): humans 67, elves 66, dwarves 56, orcs 73, darkelves 58, lizardfolk 46, halflings 52, drakkull 56,
seaelves 88, ashari 59, rimeborn 48, barrowed 51. Victories fame 311, league 97, lore 25, wonders 287. Nerethi (Harbours now add
routes) to watch.

## Phase 5, as built (2026-12-19)

State version 15.

- **Promotion trees**: seven a class. Two at level 1; two after each of those at level 2 (the old third and fourth promotions
  each follow one first-level choice, beside a new one); a capstone at level 3 in place of the old passed-over pick. Capstones:
  Juggernaut (melee, +7 attacking and defending), Phalanx (anti-cavalry, support counts double, +5 defending), Marksman (ranged,
  +7 attacking), Hit and run (cavalry, can move on after attacking, +5), Breacher (siege, walls take double, +5 against cities),
  Shadow (scout, +10 defending, +1 move), Archon (arcane, +7 attacking, +1 range), Admiral (naval, +7 both). Old promotions keep
  their ids.
- **Corps and armies**: two soldiers of one type side by side join as a corps (Drill, +8 strength); a third makes an army
  (Tactics, +14). Health is averaged, the better experience and promotions kept, upkeep paid for each unit inside. Not for ships,
  heroes or civilians. Computer players join hale soldiers when they have three or more of a type (about 8 joins a match).
- UI: the unit sheet names corps and armies, counts their strength, offers "Form corps" / "Form army" when a partner stands beside,
  and labels promotion choices by level (a star for the capstone).

Balance (720 matches, small): humans 60, elves 62, dwarves 62, orcs 78, darkelves 48, lizardfolk 53, halflings 55, drakkull 57,
seaelves 86, ashari 50, rimeborn 59, barrowed 50. Victories fame 337, league 80, lore 19, wonders 284.

## Phase 6, as built (2026-12-19)

State version 16.

- **Casus belli**: war is a **surprise war** unless the target gave cause, read from remembered wrongs (broke a pact, took a city
  of yours or of a city-state you were allied to, blighted or swayed your land, made war on you) or an emergency called on it. A
  surprise war costs −15 regard with every realm that knows the declarer and adds 15 weariness at once. The Realm panel says, for
  each rival, whether you have cause.
- **Alliances** (research, trade, military) grow from a pact when the other thinks +35 of you; they level up every 15 turns (to 3)
  and keep the pact while they stand. Research: +2 lore a level in the capital, and from level 2 boosts for whatever the ally
  knows. Trade: +2 gold a level in the capital, and +2 on routes to the ally. Military: +3 for each allied soldier beside a
  defender, +1 a level against a common enemy. War between allies ends it (and breaks the pact).
- **Emergencies**: taking a capital calls one on the taker for 30 turns. Everyone has cause for war on it; those at war with it
  fight its units at +3 ("Coalition") and share 12 Fame if it ends holding fewer cities. Computer players join when they dislike
  the target and have an army to send.
- **City-states** each have a bonus of their own for their ally: Harbourmasters (+1 route), Smiths (soldiers 10% cheaper), Sages
  (+1 lore with an Academy), Seers (+1 cast), Stonecutters (wonders 10% cheaper), Herders (+2 food in the capital), Pilgrims
  (+2 culture in the capital), Mercenaries (+3 strength in your borders). Shown on each city-state's row.
- Trade capacity trimmed: one route per Market (up to three) and one for the first Harbour. Nerethi trimmed: the Tidehall loses
  its mana and a gold, and their own boost moves from Shipbuilding (they start with Sailing) to Cartography.

Balance (720 matches, small): humans 63, elves 76, dwarves 66, orcs 52, darkelves 62, lizardfolk 51, halflings 53, drakkull 57,
seaelves 82, ashari 53, rimeborn 54, barrowed 51. Victories fame 345, league 86, lore 14, wonders 275. Computer realms rarely
reach pacts (about one alliance in 720 matches); alliances are mostly for the player for now.

## Phase 7, as built (2026-12-19)

State version 17.

- **Momentum** is gathered in each age from milestones: a quarter (3 for the first of its kind in the world, else 1), a wonder (4),
  a city founded (1) or taken (3), a tech (½), a tradition (1), a mastered school (3).
- As each new age begins, momentum decides it: **golden** at or above the age's mark (9, 17, 18, 21 for ages 1–4; about the top
  quarter of what computer realms gather), **lean** below its floor (6, 11, 10, 11), otherwise normal. Momentum then starts again.
- **Golden age**: +2 loyalty a turn and +1 contentment in every city, and a **dedication** of the realm's choosing: Free Inquiry
  (+15% lore), Prosperity (+15% gold), Exodus (settlers 30% cheaper, +1 food a city), Glory (+3 strength), Monumentality
  (buildings and wonders 15% cheaper). **Lean age**: −2 loyalty a turn in every city, but momentum counts half again.
- Computer players dedicate by circumstance (war → Glory, room to settle → Exodus, lore races → Free Inquiry, wonders in hand →
  Monumentality, else Prosperity).
- UI: a Golden/Lean age pill in the top bar (opens Realm); a "This age" section in Realm with the momentum bar and its marks, and
  the dedications to choose; a notice while a golden age has none.

Balance (720 matches, small): humans 69, elves 65, dwarves 65, orcs 48, darkelves 76, lizardfolk 48, halflings 44, drakkull 64,
seaelves 86, ashari 55, rimeborn 53, barrowed 47. Victories fame 316, league 98, lore 21, wonders 285.

## Interface polish (2026-12-19)

- The Realm panel, grown long with the new systems, is split into four tabs (Overview: ways to win, this age, stockpiles;
  Government: slots, cards, governments; Diplomacy: rivals, emergencies, city-states; Trade & wonders). A gold dot marks a tab
  with something waiting (an empty slot, an undedicated golden age, an offer). The panel keeps one height across tabs, and
  notices open the tab they concern.
- Policy cards not in a slot carry their kind in its own colour (Martial red, Economic gold, Civic blue, Wild violet) instead of
  a warning red.
- Research and Traditions share one tree renderer; nodes show their boost deed; the research tree fits 1280×800 again.
- On phones and tablets (and with `--handheld`), the interface is laid out on 960×540 and stretched, so that it reads at a
  comfortable size on a dense screen.

## Wonders on their own tiles (2026-12-19)

State version 18.

- A wonder is raised on a tile of its own: the city's open land within 3 tiles, not its centre, a quarter or another wonder, and
  not a tile with a visible resource (a coastal wonder beside the water). An improvement there is cleared. The tile is no longer
  worked. The player picks the tile (as for a quarter); one queued without a tile takes the city's least useful.
- A city may hold only one wonder, built or queued. The Great Work, which ends the match, is exempt (it still takes a tile).
- Old saves give each raised wonder a tile where one is free (a city holding several keeps them).
- The 3D map draws each wonder on its tile, in a paved court, in scaffolding while it is built.
- Balance (720 matches, small): humans 71, elves 68, dwarves 50, orcs 46, darkelves 84, lizardfolk 45, halflings 53, drakkull 57,
  seaelves 89, ashari 62, rimeborn 45, barrowed 50. Victories fame 514, league 113, lore 38, wonders 55 (was about 285: holding
  five wonders now takes five cities).

## Wonders anchored to quarters; roads (2026-12-19)

- The one-wonder-a-city rule is replaced: each wonder stands beside the quarter that anchors it, one wonder to each quarter
  (Academy: Hall of Records; Plaza: Sky Spire; Forge: Anvil of Ages; Sanctum: Moonwell; Market: Grand Bazaar; Harbour: Sea
  Beacon; Garrison: Hall of Heroes). The landmark wonders (Terraced Gardens beside a river or farm, Cloud Forge, Mirror of the
  Sands, Ember Throne) keep their land rules, one landmark to a city. The Great Work is held to neither. A Plaza gains +1 for each
  wonder beside it (wonders no longer stand in city centres).
- Caravans now pave inside borders too (they skipped every owned tile, leaving roads that stopped short of cities), so roads grow
  unbroken from city to city. The separate trade-route line is gone: the road shows the route, with the caravan's dot on it.
- Balance (720 matches, small): humans 69, elves 69, dwarves 57, orcs 43, darkelves 78, lizardfolk 50, halflings 52, drakkull 44,
  seaelves 85, ashari 65, rimeborn 47, barrowed 61. Victories fame 463, league 124, lore 30, wonders 103.

## Alliances, casters, buying outright (2026-12-20)

- Regard now grows with a long peace (+1 for every 6 turns of the match, up to +15, while no war, broken pact or surprise war
  between the two is remembered), and computer realms offer pacts to anyone they regard at +5 and alliances at +10. Over 720
  matches: 884 pacts (was 37) and 208 alliances (was 1).
- The Mage opens with a tier 2 spell and the Archmage with a tier 3 spell, of any school, instead of with Enchanting and Arcana.
- Units and buildings can be bought outright from the city panel (a gold-coin price on each), at three times their production,
  without the queue; work already done on the same building counts toward its price. Settlers, quarters and wonders are not for
  sale.
- Balance (720 matches, small): humans 65, elves 69, dwarves 53, orcs 39, darkelves 76, lizardfolk 56, halflings 52, drakkull 53,
  seaelves 88, ashari 62, rimeborn 51, barrowed 56. Victories fame 468, league 113, lore 34, wonders 105. The Gorrakh, who live
  by war, lose most from the extra peace.

## Roster step 1, as built (2026-12-20)

- 15 new techs: Carpentry, Mathematics, Herbalism, Coinage (tier 2); Stirrups, Barding, Horse Archery, Sea Raiding (3); Astronomy,
  Bastions (4); Chivalry, Thunderpowder, Deep Hulls, Logistics (5). Each has a boost. The lore tree has 57 techs.
- Light cavalry: Horseman → Outrider (5 moves, pillages without stopping); Horse Archer (ranged on horseback). Heavy cavalry:
  Cataphract (3 moves) → Knight → Paladin (units beside it heal 10 more).
- Siege: Battering Ram (melee, +15 against cities, full blows to walls); Siege Tower (does not fight; melee soldiers beside it strike
  a city past its walls); Catapult → Trebuchet → Bombard; Ballista → Scorpion (+10 against units).
- Ships: melee Galley → Longship (carries 3, raids the coast) → Ironprow; ranged Trireme → Warship → Man-of-war.
- Apothecary (units in or beside the city heal 10 more), Mint (+2 gold, +2 with a Market), Observatory (Academy: +3 lore, +1 per
  mountain beside the Academy). Bastions: walls +50 and city strikes reach 3 tiles. Logistics: +1 move for land units that begin
  their turn in your own land.
- The Lore victory needs all but 8 of the techs (49 of 57), Lore of Ages among them, so the larger tree does not lengthen it.
- New 3D figures for the riders, the ram, tower, ballista and scorpion, and the three ships (the Bombard uses the bronze cannon).
- Balance (720 matches, small): humans 77, elves 61, dwarves 59, orcs 41, darkelves 87, lizardfolk 57, halflings 48, drakkull 49,
  seaelves 86, ashari 63, rimeborn 39, barrowed 53. Victories fame 453, league 140, lore 32, wonders 95.

## Roster steps 2 and 3, as built (2026-12-20)

State version 19.

- Casters by school, opened in the magic tree: Cleric → High Priest (Life; units beside it heal 15/25 more), Battlemage →
  Pyromancer (Flame; the Pyromancer's blasts hit enemies beside the target for 10), Seer → Oracle (Sight; sight 4/5, sees hidden
  and veiled units within 2/3), Warlock → Necromancer (Shadow; what it strikes cannot heal next turn; the Necromancer raises the
  slain). Each opens with its school's tier 2 spell (the greater form with tier 4); the Archmage with any tier 3 spell. The Nyxari
  Blood mage and the Barrowed Bonecaller are now those races' Warlocks.
- Eight spells: Bless, Purify (Life); Kindle the Forge, Fireball (Flame); Reveal, Mirage (Sight); Curse, Drain (Shadow). Each
  school is a chain of seven. The computer casts Bless, Curse, Drain, Fireball, Kindle and Purify.
- Race specials (at most 2 at a time): Warbear, Banner Guard, Treant, Rune Golem, War Troll, Cave Spider, Bog Hydra, Badger
  Riders, Ember Wyrmling, Tide Serpent, Djinn, Bone Colossus, each with its rule.
- Fliers (Aeries, tier 4): one per race, named and shaped by the race (Griffon Knight, Eagle Rider, Steam Gyrocopter, Wyvern Rider,
  Nightwing, Skyfang, War Balloon, Elder Drake, Storm Albatross, Roc Rider, Frost Owl, Bone Vulture). They cross any land and
  cannot take a city; archers, crossbows and ballistae fight them at +7.
- Models for all of them (two helper agents built Creatures.cs and Fliers.cs, and the school robes).
- Balance (720 matches, small): humans 67, elves 60, dwarves 54, orcs 40, darkelves 91, lizardfolk 60, halflings 42, drakkull 54,
  seaelves 88, ashari 59, rimeborn 41, barrowed 64. Victories fame 441, league 140, lore 39, wonders 100.
