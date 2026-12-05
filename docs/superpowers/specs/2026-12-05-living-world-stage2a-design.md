# Stage 2, first half: the world fights back

**Date:** 2026-12-05 · **Status:** built. The owner approved the order
(this half first, then city-states, diplomacy, governments, wonders and
trade routes) and asked the builder to make the design calls. Every rule
below is therefore the builder's call and can be overruled.

## Intent

Stage 1 made cities deep. This half makes the map itself dangerous and
worth exploring, so that a match has things happening that no rival
planned: ruins to race for, raiders to drive off, heroes to raise, spells
to cast, and a late threat that every player shares.

## Goals

- Reasons to explore after the first few turns, and to keep soldiers
  near home.
- A use for mana for every race, not only Dark Elves and Drakkull.
- A shared late-game threat that rewards whoever deals with it.
- Everything visible: every effect is named in a preview, a note or the
  log.
- Computer players use all of it.

## Non-goals

City-states, diplomacy, governments and policies, wonders, trade routes
(second half). New victory types (stage 3). New art.

## Approaches considered

1. **All ten stage-2 systems at once.** Rejected: nothing playable for a
   long time, and too many new numbers to balance together.
2. **Two halves, conflict first (chosen).** Each half is playable and
   testable on its own, and the second half builds on things the first
   creates (heroes for quests, raiders and the Citadel as shared enemies).
3. **Negotiation first.** Workable, but diplomacy is more interesting
   once there are outside threats to ally against.

## Rules

### Ruins
Each map has two ruins per free town, on open land at least 3 tiles from
any start. The first player unit to enter takes one draw: gold (40 +
20 per age, plus up to 20), lore (25 + 20 per age), 20 experience, or a
map of everything within 6 tiles. A hero has a 40% chance of an artifact
instead. Raiders and thralls ignore ruins.

### Raider lairs and raiders
Each map has one lair per free town, at least 6 tiles from any start,
each with a guard. From turn 15 a lair with its guard sends out a raider
every 10 turns while none of its raiders is within 6 tiles. Raiders
attack units they can hurt more than they are hurt, pillage the nearest
improvement or quarter within 8 tiles, and kill civilians they catch.
Their unit type rises with the age. A soldier who enters a lair destroys
it: 40 gold + 15 per age, 3 Fame, 10 experience, and an artifact if the
soldier is a hero. A lost guard is replaced after a few turns.

### Heroes
Three heroes, called at the capital for 90 production, no tech needed,
1 gold upkeep, one of each per player, and one more allowed each age
(one in the first age, three from the third).

| Hero | Fights as | Gift |
|---|---|---|
| Warlord | melee, strength 30 | soldiers beside the Warlord fight at +3 |
| Pathfinder | ranged 26, range 2, 3 moves, sight 3 | draws twice from every ruin |
| Sage | arcane, ranged 28, range 2 | +2 mana a turn; spells cost a quarter less |

Heroes earn experience and promotions like other units and gain +4
strength per level. A hero who is struck down is not lost: it returns at
the capital 8 turns later at 60 health with its experience and
artifacts. A disbanded hero is gone, and its artifacts can be found again.
Heroes never desert over unpaid upkeep.

### Artifacts
Eight, one of each in the world, two per hero at most: Dawnblade (+6
attacking), Thornmail (+6 defending), Wayfarer boots (+1 move), Seer's
lens (+2 sight), Horn of the Vale (heals 10 more), Longarm sigil (+1
range), Ember crown (+8 against cities), Mistcloak (+8 defending against
ranged). Found by heroes in ruins, lairs and the Citadel.

### Spells
A player casts once a turn, plus once for each city with a working
Sanctum, to a most of three. The target must be within 4 tiles of one of
the player's cities, Sanctums or heroes.

| Spell | Tech | Mana | Effect |
|---|---|---|---|
| Mend | Rites | 15 | heal one of your units by 40 |
| Farsight | Rites | 10 | map everything within 4 tiles of a spot |
| Firebolt | Enchanting | 25 | 30 damage to a visible enemy unit outside a city |
| Harvest blessing | Enchanting | 30 | +50% food in a city for 8 turns |
| Haste | Arcana | 20 | +2 moves for one of your units this turn |
| Banish | Arcana | 35 | destroy a raider or thrall |

### The dark power
At 40% of the match length the Ashen Citadel rises on open land as far
from every player's cities as the map allows, announced 8 turns ahead.
It is a walled neutral stronghold of strength +15. While it stands every
player's Fame is cut by a tenth (shown as its own line), and every 6
turns it sends a thrall, up to 1 + the age (4 at most). Thralls march on
the nearest player city, fight what they can beat, pillage, and attack
cities; a thrall that breaks a city sacks it (−1 population) and is
spent. Storming the Citadel throws it down: the city is removed, all
thralls vanish, and the captor gains 60 Fame, 150 gold and, if a hero
led the assault, an artifact.

### Computer players
They call heroes, detour to ruins, clear lairs within 7 tiles of their
cities, repair pillaged land first, cast Banish, Firebolt, Mend and
Harvest, and weigh the Citadel as a target. They do not cast Haste or
Farsight.

## Interface

Ruins and lairs are badges on the map (Ru, La); raiders are brown,
thralls and the Citadel dark violet; heroes wear a gold ring. A violet
Spells button appears with the first spell; choosing a spell highlights
every legal target. A hero's sheet lists what it carries. Fallen heroes
appear in the notifications with their return time.

## Measured effect

Computer-only Small matches now average about 5.9 cities, 23 population
and 25 techs (before: 6.3, 28, 28). The pacing test's tech threshold was
lowered from 25 to 23 to match the harsher world.

## Known limits

- Computer players rarely take the Citadel.
- Saves from before this stage are discarded (state version 3).

## After review

- The Citadel's +15 dark stone applies with or without its garrison.
- A unit that appears on a ruin (a returning hero, a newly trained unit) claims it.
- A lair sends raiders only while its own guard stands; a visitor does not count.
- Mend heals the most wounded of your units on the tile.
- Computer players defend home before chasing sites, and skip sites they
  cannot reach or guards they would lose to.
