# Meridian Stage 1 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the compact historical game with the stage 1 fantasy game: eight races, six yields, production queues, quarters, builders, a 40-tech tree, deeper combat, large wrapping octagon maps.

**Architecture:** Same boundaries as before. `src/engine` is rewritten in place (pure, seeded, plain-JSON state, `applyAction`); `src/ai` is rewritten against it; `src/ui` is adapted (new city, research and unit panels, octagon wrap rendering, landscape layout); `src/platform` and `src/profile.ts` change only where races replace civilizations.

**Tech Stack:** TypeScript, Vite, canvas 2D, plain DOM/CSS, Vitest, Playwright script. No runtime dependencies.

**Spec:** `docs/superpowers/specs/2026-12-05-fantasy-depth-stage1-design.md`

## Global Constraints

- `src/engine` and `src/ai` use no DOM, timers or `Math.random`.
- State is plain JSON. `STATE_VERSION` becomes 2; older saves load as null.
- Every coordinate is wrapped: `wrapX`, `wrapY`; `dist` is the wrapped Chebyshev distance; every tile has exactly 8 neighbours.
- Every limit the player hits returns a readable reason from `canDo`.
- All player-facing text comes from `src/ui/strings.ts` or the data tables' `name`/`desc` fields.
- A full computer turn on Large computes in under 500 ms on the test machine.
- Storage keys change to `meridian2.*`; product ids are `race.<id>` and `bundle.all`.
- No names or numbers taken from another game.

## Review Focus

- A queue item that became invalid (tile lost, tech gone, resource short, no free tile): it is skipped or waits with a visible reason, never crashes, never eats production. Test in Task 3.
- Distance, sight, movement and border growth across both seams. Test in Task 2.
- A player with no cities but a settler is alive; with neither, eliminated; capital moves when lost. Test in Task 4.
- Upkeep that cannot be paid in gold, and in mana for Dark Elves from turn 1. Test in Task 4.
- A unit or city selected in the interface that disappears during a computer turn. Covered by the smoke test in Task 7.

---

## File structure

| File | Responsibility |
|---|---|
| `src/engine/types.ts` | State, tiles, units, cities, players, actions |
| `src/engine/data.ts` | Terrain, resources, improvements, units, promotions, buildings, quarters, techs, races, map sizes |
| `src/engine/grid.ts` | Wrapping, distance, neighbours, ring iteration |
| `src/engine/mapgen.ts` | Seamless terrain, rivers, resources, race-fitted start sites, free towns |
| `src/engine/economy.ts` | Tile and city yields with breakdowns, housing, contentment, upkeep, Fame |
| `src/engine/rules.ts` | Movement, sight, combat preview, legality queries |
| `src/engine/actions.ts` | `canDo`, `applyAction` |
| `src/engine/turn.ts` | Start and end of turn |
| `src/ai/ai.ts` | `aiNextAction` |
| `src/ui/render.ts`, `camera.ts` | Octagon map with wrap, lenses |
| `src/ui/match.ts`, `panels.ts` | Match controller; city, research, unit panels |
| `tests/*.test.ts`, `e2e/smoke.mjs` | Rules, simulation, profile, browser flow |

### Task 1: Types, data and grid

- [ ] Tests: tech tree has 40 techs, 8 per tier, prerequisites exist and are lower tier; every unit, building, quarter and improvement in the spec exists and names a real tech; each race has exactly one rule id, two unique units replacing real ones (Drake rider excepted) and a unique building replacing a real one; three races free; `dist` wraps both ways; `neighbors` returns 8 distinct tiles on every size.
- [ ] Implement; `npx vitest run`; commit.

### Task 2: Map, movement, sight

- [ ] Tests over 20 seeds × 4 sizes: start sites ≥ 8 apart (wrapped), fresh water, 2 bonus and 1 luxury within 2, horses or iron within 5, race fits (mountain / coast-or-marsh / 4 forest), all starts mutually reachable by land, terrain identical across seams; same seed → identical state.
- [ ] Tests: move costs (hills, forest, marsh 2; road 0.5; river entry ends the move unless road), zones of control stop non-cavalry, one military plus one civilian per tile, embarking with Sailing, Dwarves in mountains (3), Lizardfolk on coast and marsh, Drake riders fly, sight 2 (+1 hills, scouts 3), hidden Greenbow and Shade, halfling cities unseen beyond 2.
- [ ] Implement; commit.

### Task 3: Cities

- [ ] Tests: centre and capital yields; worked tiles follow focus; growth at 12 + 6 × size with 2 food per head; housing sources and the halving and stop; contentment distribution to four neediest, −15% per point, unrest at −3; culture claim threshold and tile choice; tile purchase price; queue add/reorder/remove keeps progress; overflow; rush prices and bans; quarter limit (Humans 2), placement rules, adjacency for each quarter, pillage and repair; every building's effect and upkeep; settler costs a population; Review Focus queue cases.
- [ ] Implement `economy.ts`, city actions; commit.

### Task 4: Units and war

- [ ] Tests: combat table (difference 0 → 30/30; +10 → 44/20), every modifier, ranged no counter, siege and ranged penalties, promotions at 15/45/90 with the passed-over pick at level 3, upgrades (cost, borders, resources), strategic stockpile and cap, builder charges and each improvement, pillage heals 25, city health/strength/strike/heal, capture losses, capital transfer, elimination, unpaid upkeep in gold and mana, healing, each race rule and unique unit, Fame and age awards, save round trip.
- [ ] Implement; commit.

### Task 5: Computer player

- [ ] Tests: AI-only matches on Duel and Small for every race finish with no illegal action; one Standard and one Large match finish; slowest Large turn < 500 ms; Hard beats Easy ≥ 7 of 10; pacing (≥ 5 cities, 25 techs, 6 quarters on Small, Normal); balance report under `BALANCE=1`.
- [ ] Implement; tune; commit.

### Task 6: Interface

- [ ] Octagon rendering with wrap, endless scroll, yield lens.
- [ ] City panel (yield breakdowns, housing, contentment, focus, queue, build list with reasons), quarter placement with adjacency preview, research panel with path queue, unit sheet (promotion, upgrade, builder actions, pillage, fortify shown), city strike, notifications, strategic stockpiles in the top bar.
- [ ] Landscape layout ≥ 900 px, right-click, keys Enter / N / R / Escape.
- [ ] Races in new game, shop, profile; storage keys; strings.
- [ ] Screenshots at 390×844 and 1280×800; commit.

### Task 7: Smoke test, review, publish

- [ ] `e2e/smoke.mjs`: found a city, queue an item, research, end turns, place a quarter (state-assisted), save and reload, buy a race, at phone and desktop sizes; no console errors.
- [ ] Fresh whole-branch review; fix findings; single-file build; republish the preview.
