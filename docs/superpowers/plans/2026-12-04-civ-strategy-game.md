# Meridian Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A playable, installable web build of a solo turn-based civilization game with a stand-in shop, ready to be wrapped for iOS and Android later.

**Architecture:** A pure, seeded rules engine (`src/engine`) changes a plain serialisable state through `applyAction`. A rule-and-score computer player (`src/ai`) and a canvas + DOM interface (`src/ui`) both speak only in engine actions. Purchases, ads and storage sit behind interfaces in `src/platform`.

**Tech Stack:** TypeScript, Vite, HTML canvas 2D, plain DOM/CSS, Vitest, Playwright. No runtime dependencies.

**Spec:** `docs/superpowers/specs/2026-12-04-civ-strategy-game-design.md`

## Global Constraints

- `src/engine` and `src/ai` import nothing from the DOM, use no timers and never call `Math.random`; randomness comes from `state.rng`.
- State is plain JSON: no classes, Maps, Sets or typed arrays inside it.
- Portrait, touch-first, usable at 360×640 CSS pixels; works offline after first load.
- All player-facing text comes from `src/ui/strings.ts`.
- Nothing sold changes strength in a match.
- The purchase stand-in is labelled exactly "Test purchase — no money is taken".
- No art, names or numbers taken from another game.
- A full computer turn computes in under 200 ms.

## Review Focus

- Storage unavailable or full (private browsing, embedded frame): the game still runs from memory and does not crash. Test in Task 6.
- A saved match from an older or corrupted format: it is discarded and the home screen opens normally. Test in Task 6.
- An action that is not legal (stale tap, wrong player, dead unit): `applyAction` throws and leaves state unchanged. Test in Task 3.
- A player with no legal use for gold or moves, or eliminated mid-round: the turn order skips them and the match still ends. Test in Task 4.
- A city tile occupied when a unit is trained, with every neighbour also blocked: training is refused, gold is not spent. Test in Task 3.

---

## File structure

| File | Responsibility |
|---|---|
| `src/engine/types.ts` | `State`, `Tile`, `Unit`, `City`, `Player`, `Action`, `GameConfig` |
| `src/engine/data.ts` | Terrain, unit, building, tech and civilization tables |
| `src/engine/rng.ts` | `rand(state): number`, `randInt(state, n)`, `hashSeed(text)` |
| `src/engine/mapgen.ts` | `generateMap(state, config)` with the spec's guarantees |
| `src/engine/rules.ts` | Distance, movement range, visibility, yields, unit stats, combat preview, legality queries |
| `src/engine/actions.ts` | `applyAction(state, action): State` (validates, then mutates and returns the same object) |
| `src/engine/turn.ts` | Start/end of turn: income, growth, research, upkeep, healing, capture, ages, Fame, elimination, match end |
| `src/engine/index.ts` | `createGame(config): State`, re-exports |
| `src/ai/ai.ts` | `aiNextAction(state): Action` for the current player |
| `src/platform/storage.ts` | `KeyValue` with a memory fallback |
| `src/platform/store.ts`, `ads.ts` | `Store`, `Ads` interfaces and web stand-ins |
| `src/profile.ts` | Owned civilizations, mastery, daily challenge, streak, settings |
| `src/ui/*` | `main.ts` (screen router), `match.ts` (match controller), `render.ts` (canvas), `camera.ts`, `screens.ts` (home, new game, shop, settings, result), `strings.ts`, `sound.ts`, `style.css` |
| `public/` | `manifest.webmanifest`, `sw.js`, icons |
| `tests/` | Engine unit tests, AI simulation, storage/profile tests |
| `e2e/smoke.spec.ts` | Phone-sized Playwright smoke test |

Tuning made while planning (recorded in the spec): the city centre yields 2 food, 5 gold and 2 knowledge plus 1 knowledge per 2 size; each population eats 1 food; tech costs are 12 / 30 / 55; players start with a size-2 capital, one warrior and 30 gold; a trained unit appears on the city tile or, if that is occupied, a free neighbouring tile.

### Task 1: Project scaffold and data tables

**Files:** `package.json`, `tsconfig.json`, `vite.config.ts`, `index.html`, `src/engine/types.ts`, `data.ts`, `rng.ts`; test `tests/data.test.ts`

**Produces:** `UNITS: Record<UnitType, UnitDef>`, `TECHS: Record<TechId, TechDef>`, `BUILDINGS`, `CIVS: Record<CivId, CivDef>`, `unitDefFor(civ, type): UnitDef` (applies the unique unit), `rand(state)`.

- [ ] Test: every tech's prerequisite exists and is one tier lower in the same branch; 18 techs; 8 civilizations, exactly 3 free (rome, egypt, china); each unique unit replaces an existing type; `rand` gives the same sequence for the same seed.
- [ ] Implement the tables with the spec's values; run `npx vitest run`; commit.

### Task 2: Map generation, movement and visibility

**Files:** `src/engine/mapgen.ts`, `rules.ts`, `index.ts`; test `tests/map.test.ts`, `tests/move.test.ts`

**Produces:** `createGame(config: GameConfig): State`; `dist(ax, ay, bx, by)`; `reachable(state, unit): Map<number, number>` (tile index → remaining moves); `visibleTiles(state, player): Uint8Array`; `canSeeUnit(state, player, unit)`.

- [ ] Test over 30 seeds and all three sizes: capitals on plains with ≥2 resources within 1, ≥6 apart, mutually reachable by land; same seed gives an identical state.
- [ ] Test movement: forest costs 2, a 1-point remainder still enters forest and ends there; mountains and enemy units block; roads cost 0.5; Maya forest costs 1; embark needs a harbour city and Sailing (not for Vikings).
- [ ] Test visibility: sight 2, 3 from hills, city 3; a Maya unit in forest is hidden unless adjacent.
- [ ] Implement; run tests; commit.

### Task 3: Actions

**Files:** `src/engine/actions.ts`, `rules.ts`; test `tests/combat.test.ts`, `tests/actions.test.ts`

**Produces:** `applyAction(state, action)`; `previewAttack(state, attacker, defender): {toDefender, toAttacker, kills}`; `canDo(state, action): string | null` (reason it is illegal, or null). Actions: `move`, `attack`, `found`, `train`, `build`, `improve`, `road`, `research`, `disband`, `endTurn`.

- [ ] Test the combat table: warrior v warrior at full health → 30 / 25; defender in forest (+25%) → 27 / 28; three flankers → +30%; spearman v horseman +50%; archer takes nothing back; Japan ignores damage; a strength-0 target dies with no damage back; a melee kill moves in.
- [ ] Test each action's rule and cost, each illegal case from Review Focus (throws, state deep-equal to before), and training when the city tile and all neighbours are blocked.
- [ ] Implement; run tests; commit.

### Task 4: Turn cycle, ages, Fame and match end

**Files:** `src/engine/turn.ts`; test `tests/turn.test.ts`, `tests/civs.test.ts`

**Produces:** `fame(state, player): number`; `age(state): 0|1|2`; `cityYields(state, city): {food, gold, knowledge}`; `availableTechs(state, player): TechId[]`.

- [ ] Test: income and growth at 6 + 4 × size; knowledge completes the selected tech and carries over; upkeep beyond 2 per city, disband at negative gold; healing 10 / 20; capture at start of turn loses 1 size and non-wall buildings; capital capture eliminates, frees other cities, awards 40; age awards at turns 12, 24, 36; match ends at 36 or last player standing; eliminated players are skipped.
- [ ] Test each civilization trait once.
- [ ] Test save round-trip: `JSON.parse(JSON.stringify(state))` then the same actions gives the same result.
- [ ] Implement; run tests; commit.

### Task 5: Computer player

**Files:** `src/ai/ai.ts`; test `tests/sim.test.ts`

**Produces:** `aiNextAction(state): Action` (always legal; returns `endTurn` when nothing better).

- [ ] Test: full AI-only matches on 6 seeds × 3 sizes finish with `state.over` and no thrown action; a Hard player beats an Easy player in at least 7 of 10 two-player matches; a Large-map AI turn in the Medieval age takes under 200 ms; every civilization finishes a match.
- [ ] Implement per the spec's scoring list and difficulty rules; run tests; commit.

### Task 6: Platform stand-ins and profile

**Files:** `src/platform/*.ts`, `src/profile.ts`; test `tests/profile.test.ts`

**Produces:** `createStorage(): KeyValue`; `Store`, `Ads` as in the spec; `loadProfile()`, `saveProfile()`, `isUnlocked(civ)`, `recordResult(...)`, `dailyChallenge(date): {seed, civ}`, `saveMatch(state)`, `loadMatch(): State | null`.

- [ ] Test: storage that throws falls back to memory; a corrupt or wrong-version match loads as null; bundle unlocks every paid civilization; mastery stars per difficulty; streak counts consecutive local dates and resets after a gap; the daily seed and civilization are fixed for a date.
- [ ] Implement; run tests; commit.

### Task 7: Interface

**Files:** `src/ui/*`, `public/*`, `index.html`

- [ ] Canvas map in the atlas style with fog, borders, improvements, roads, units and cities; pan, pinch and tap.
- [ ] Match screen: top bar (age, turn, gold, knowledge, menu), bottom sheet for the selected unit, city or tile, attack preview with confirm, tech overlay, end turn, computer turns animated and skippable, tutorial hints.
- [ ] Home, new game, civilizations/shop (buy, try with a rewarded ad), settings, result (Fame breakdown, stars), between-match ad for non-buyers, daily challenge.
- [ ] PWA manifest, service worker, icons, synthesised sounds with mute.
- [ ] Check by hand at 360×640 and 390×844 with screenshots; commit.

### Task 8: End-to-end smoke test and build

**Files:** `e2e/smoke.spec.ts`, `playwright.config.ts`, `README.md`

- [ ] Test at 390×844: start a match, move a unit, end a turn, reload and continue, complete a test purchase and see the civilization unlock.
- [ ] `npm run build` succeeds; `npm test` and `npm run e2e -- --trace off` pass; commit and push.
