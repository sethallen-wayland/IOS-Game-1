// The ways to win before the last turn.
import { pushLog } from './core';
import { GREAT_WORK, RACES, TECH_LIST, WONDER_VICTORY } from './data';
import { standing } from './economy';
import { NEUTRAL, type State, type VictoryKind } from './types';

export interface Progress { have: number; need: number; open: boolean }
export const EARLY_VICTORIES: Exclude<VictoryKind, 'fame' | 'last'>[] = ['conquest', 'wonders', 'league', 'lore'];
/** How far a player is along each victory. `open` is false while that victory cannot be won at all. */
export function victoryProgress(s: State, pid: number): Record<(typeof EARLY_VICTORIES)[number], Progress> {
  const seats = s.cities.filter((c) => c.seat !== undefined);
  const everyoneSeated = s.players.every((p) => !p.alive || seats.some((c) => c.seat === p.id));
  const states = s.cities.filter((c) => c.state && c.owner === NEUTRAL);
  const leagueNeed = Math.max(3, Math.ceil(states.length * 0.6));
  const mine = s.cities.filter((c) => c.owner === pid);
  const done = mine.some((c) => c.wonders?.includes(GREAT_WORK.id));
  return {
    conquest: { have: seats.filter((c) => c.owner === pid).length, need: seats.length, open: everyoneSeated && seats.length >= 2 },
    wonders: { have: mine.reduce((n, c) => n + (c.wonders ?? []).filter((id) => id !== GREAT_WORK.id).length, 0), need: WONDER_VICTORY, open: true },
    league: { have: states.filter((c) => standing(s, c, pid) === 'ally').length, need: leagueNeed, open: states.length >= leagueNeed },
    lore: { have: s.players[pid].techs.length + (done ? 1 : 0), need: TECH_LIST.length + 1, open: true },
  };
}
/** One step from winning. Holding only your own first city does not count towards Conquest. */
export const nearVictory = (kind: (typeof EARLY_VICTORIES)[number], p: Progress) => p.open && p.have >= p.need - 1 && !(kind === 'conquest' && p.have < 2);
/** Ends the match if this player has met a victory, and warns the others when one is a step away. */
export function checkVictory(s: State, pid: number): void {
  if (s.over || pid === NEUTRAL || !s.players[pid].alive) return;
  const pr = victoryProgress(s, pid);
  for (const kind of EARLY_VICTORIES) {
    const p = pr[kind];
    if (!p.open) continue;
    if (p.have >= p.need) { s.over = true; s.winner = pid; s.victory = kind; return; }
    const key = `${pid}:${kind}`;
    if (nearVictory(kind, p) && !s.warned.includes(key)) {
      s.warned.push(key);
      const name = RACES[s.players[pid].race].name;
      for (const o of s.players) if (o.alive && o.id !== pid) pushLog(s, `The ${name} are one step from a ${VICTORY_NAME[kind]} victory: ${NEAR_HINT[kind]}`, undefined, undefined, o.id, true);
    }
  }
}
/** What a rival still has to do when it is one step from each victory. */
const NEAR_HINT: Record<(typeof EARLY_VICTORIES)[number], string> = {
  conquest: 'one more seat of power and they win', wonders: 'one more wonder and they win',
  league: 'one more allied city-state and they win', lore: 'they know every technology and win when their Great Work is built',
};
export const VICTORY_NAME: Record<VictoryKind, string> = { conquest: 'Conquest', wonders: 'Wonder', league: 'League', lore: 'Lore', fame: 'Fame', last: 'Conquest' };
