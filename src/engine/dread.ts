// Dread: the world's fear, what feeds it, what it brings at each threshold, and each player's taint.
import { isCivilian, pushLog } from './core';
import { DREAD_AT, DREAD_FURY_ENDS, DREAD_LOSSES, DREAD_MAX, DREAD_THRALL } from './data';
import { roamerSlain } from './realm';
import { NEUTRAL, type State, type Unit } from './types';

const everyone = (s: State, text: string, alert: boolean) => { for (const p of s.players) if (p.alive) pushLog(s, text, undefined, undefined, p.id, alert); };

/** What each threshold brings, in the words the players are told. */
export const DREAD_RISES = [
  'Dread has reached 25: omens darken the wild, and raiders fight at +5 strength',
  'Dread has reached 50: the Ashen Citadel will rise in the wild lands as the round turns',
  'Dread has reached 75: thralls march from the Citadel twice as often',
  'Dread has reached 100: every thrall fights at +10 strength until dread falls below 90',
];
export const DREAD_FALLS = [
  'Dread has fallen below 25: the omens fade, and raiders lose their edge',
  'Dread has fallen below 50: the shadow thins, though what has risen stays',
  'Dread has fallen below 75: thralls march at their old pace',
  'Dread has fallen below 90: the thralls lose their fury',
];
/** True while raiders fight under dark omens. */
export const omens = (s: State) => s.dark.band >= 1;
/** True while thralls come twice as often. */
export const thrallTide = (s: State) => s.dark.band >= 3;
/** True while every thrall fights in fury. */
export const thrallFury = (s: State) => s.dark.band >= 4;

/** The living player with the most taint, or NEUTRAL when no one has any. Ties go to the earlier seat. */
export function mostTainted(s: State): number {
  let best = NEUTRAL, bv = 0;
  for (const p of s.players) if (p.alive && p.taint > bv) { bv = p.taint; best = p.id; }
  return best;
}
/** True for the living players with the least taint, so long as someone has more. */
export function leastTainted(s: State, pid: number): boolean {
  if (pid === NEUTRAL || !s.players[pid].alive) return false;
  let min = Infinity, max = -Infinity;
  for (const p of s.players) if (p.alive) { min = Math.min(min, p.taint); max = Math.max(max, p.taint); }
  return max > min && s.players[pid].taint === min;
}

/** Tells a player their taint has grown: one notice a turn, kept up to date. */
function taintNews(s: State, pid: number): void {
  const p = s.players[pid];
  const text = `Your deeds feed the dread: your taint is now ${p.taint}. Thralls seek out the most tainted realm`;
  const e = s.log.find((l) => l.turn === s.turn && l.player === pid && l.text.startsWith('Your deeds feed the dread'));
  if (e) e.text = text; else pushLog(s, text, undefined, undefined, pid);
}

/**
 * Changes the world's dread. `by` is the player whose deed it was: a rise adds as much to their taint, a fall takes as much from it.
 * A threshold reached is announced at once; one that dread has fallen back under is announced as the round turns.
 * Once the Citadel has been thrown down, dread stays at 0.
 */
export function addDread(s: State, n: number, by: number = NEUTRAL): void {
  if (s.dark.fallen || !n) return;
  if (by !== NEUTRAL) {
    const p = s.players[by];
    const before = p.taint;
    p.taint = Math.max(0, p.taint + n);
    if (p.taint > before && p.alive) taintNews(s, by);
  }
  s.dark.dread = Math.max(0, Math.min(DREAD_MAX, s.dark.dread + n));
  while (s.dark.band < DREAD_AT.length && s.dark.dread >= DREAD_AT[s.dark.band]) {
    everyone(s, DREAD_RISES[s.dark.band], true);
    s.dark.band++;
  }
}
/** As the round turns: thresholds that dread has fallen back under lose their hold. The fury of the thralls lasts until dread is under 90. */
export function settleDread(s: State): void {
  while (s.dark.band > 0) {
    const k = s.dark.band - 1;
    if (s.dark.dread >= (k === 3 ? DREAD_FURY_ENDS : DREAD_AT[k])) break;
    everyone(s, DREAD_FALLS[k], false);
    s.dark.band--;
  }
}
/** A soldier lost in a war between players: every third adds a point of dread, laid on whoever struck the blow. */
export function warLoss(s: State, by: number): void {
  if (s.dark.fallen) return;
  s.dark.losses++;
  if (s.dark.losses >= DREAD_LOSSES) { s.dark.losses -= DREAD_LOSSES; addDread(s, 1, by); }
}
/** Called when unit `t` has been destroyed by player `by` (or by NEUTRAL): city-states take note of a slain roamer, a slain thrall lowers dread, and a soldier lost between players feeds it. */
export function unitSlain(s: State, t: Unit, by: number): void {
  if (t.roams) {
    roamerSlain(s, by, t.x, t.y);
    if (t.roams === 'thrall' && by !== NEUTRAL) addDread(s, -DREAD_THRALL, by);
  } else if (t.owner !== NEUTRAL && by !== NEUTRAL && by !== t.owner && !isCivilian(t)) warLoss(s, by);
}
