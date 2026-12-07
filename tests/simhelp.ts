import { aiNextAction, resetAiMemo } from '../src/ai/ai';
import { applyAction, createGame, fame, standing, MAP_SIZES, RACE_LIST, type Difficulty, type MapSize, type RaceId, type State } from '../src/engine';

export interface Run { s: State; actions: number; maxTurnMs: number; totalMs: number; tally: Record<string, number> }
/** Plays a computer-only match to the end (or to `untilTurn`). Throws if the computer picks an illegal action. */
export function play(seed: number, size: MapSize, races: RaceId[], diff: Difficulty | Difficulty[] = 'normal', untilTurn = Infinity): Run {
  resetAiMemo();
  const s = createGame({ endless: !!(globalThis as any).process?.env?.LONG, seed, size, players: races.map((race, k) => ({ race, ai: true, difficulty: Array.isArray(diff) ? diff[k] : diff })) });
  let actions = 0, maxTurnMs = 0, t0 = performance.now();
  const start = t0;
  const tally: Record<string, number> = {};
  while (!s.over && s.turn <= untilTurn) {
    const a = aiNextAction(s);
    applyAction(s, a);
    actions++; tally[a.type] = (tally[a.type] ?? 0) + 1;
    if (a.type === 'endTurn') { const now = performance.now(); maxTurnMs = Math.max(maxTurnMs, now - t0); t0 = now; }
    if (actions > 3_000_000) throw new Error('runaway match');
  }
  return { s, actions, maxTurnMs, totalMs: performance.now() - start, tally };
}
export const racesFor = (size: MapSize, shift = 0): RaceId[] => Array.from({ length: MAP_SIZES[size].players }, (_, k) => RACE_LIST[(k + shift) % RACE_LIST.length]);
export function summary(s: State) {
  return s.players.map((p) => {
    const cs = s.cities.filter((c) => c.owner === p.id);
    return { race: p.race, alive: p.alive, cities: cs.length, pop: cs.reduce((n, c) => n + c.size, 0), techs: p.techs.length,
      quarters: cs.reduce((n, c) => n + c.quarters.length, 0), buildings: cs.reduce((n, c) => n + c.buildings.length, 0),
      units: s.units.filter((u) => u.owner === p.id).length, gold: p.gold, fame: fame(s, p.id), taken: cs.filter((c) => c.founder !== p.id).length,
      realm: `${p.government ?? '-'} pol ${p.policies.length} won ${cs.reduce((n, c) => n + (c.wonders?.length ?? 0), 0)} ally ${s.cities.filter((c) => standing(s, c, p.id) === 'ally').length} routes ${s.routes.filter((r) => r.owner === p.id).length}` };
  });
}
