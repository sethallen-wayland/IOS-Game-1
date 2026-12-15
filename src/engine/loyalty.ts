// Loyalty: how firmly each city holds to its realm, what moves it each turn, and what happens when it runs out.
import { makeUnit, removeUnit } from './city';
import { cityAtI, hasGov, isCivilian, isOpenLand, pushGroup, pushLog, ruleOf } from './core';
import {
  LOYAL_REACH, LOYAL_STEP, LOYALTY_BRINK, LOYALTY_JOINED, LOYALTY_MAX, ORC_IDLE, ORC_LOYALTY, PRESSURE_RANGE, RACES, RESTLESS_AT, TURMOIL_LOYALTY,
} from './data';
import { activeQuarter, cityYields, contentment, inTurmoil, isRestless, type Content } from './economy';
import { dist, idx, within } from './grid';
import { pruneRoutes } from './realm';
import { markExplored } from './rules';
import { NEUTRAL, type City, type State, type StateKind } from './types';

export interface Loyalty {
  /** What the city's loyalty moves by each turn. */
  total: number;
  lines: [string, number][];
  /** Loyalty lost each turn to each rival player's cities, by player id. */
  pressure: Record<number, number>;
}
/** Work shared between the cities looked at in one pass, so nothing is counted twice. */
export interface LoyaltyCache { content: Map<number, Map<number, Content>>; culture: Map<number, number> }
export const loyaltyCache = (): LoyaltyCache => ({ content: new Map(), culture: new Map() });

function cultureOf(s: State, c: City, cache: LoyaltyCache): number {
  let v = cache.culture.get(c.id);
  if (v === undefined) {
    let cm = cache.content.get(c.owner);
    if (!cm) { cm = contentment(s, c.owner); cache.content.set(c.owner, cm); }
    v = cityYields(s, c, cm).total.culture;
    cache.culture.set(c.id, v);
  }
  return v;
}
/** The city a player rules from. */
export const capitalOf = (s: State, pid: number) => s.cities.find((c) => c.owner === pid && c.capital);
/** Loyalty a city loses each turn for lying far from the capital: 1 for every 5 tiles, or part of 5, beyond 8. */
export const distanceLoss = (d: number) => (d > LOYAL_REACH ? Math.ceil((d - LOYAL_REACH) / LOYAL_STEP) : 0);

/** Everything that moves a city's loyalty this turn. Free towns and the Citadel have none. */
export function loyaltyLines(s: State, c: City, cache: LoyaltyCache = loyaltyCache()): Loyalty {
  const lines: [string, number][] = [];
  const pressure: Record<number, number> = {};
  if (c.owner === NEUTRAL) return { total: 0, lines, pressure };
  const pid = c.owner;
  const add = (label: string, n: number) => { if (n) lines.push([label, n]); };
  if (ruleOf(s, pid) === 'restless') {
    // orc cities ignore contentment: they are kept loyal by war
    if (isRestless(s, pid)) add('No battle in 15 turns', -ORC_IDLE); else add('Fresh from battle', ORC_LOYALTY);
  } else {
    let cm = cache.content.get(pid);
    if (!cm) { cm = contentment(s, pid); cache.content.set(pid, cm); }
    const bal = cm.get(c.id)?.balance ?? 0;
    add(bal < 0 ? 'Discontent' : 'Contentment', Math.max(-4, Math.min(3, bal)));
  }
  if (s.units.some((u) => u.owner === pid && u.x === c.x && u.y === c.y && !isCivilian(u))) add('Garrison', 1);
  if (c.capital) add('Capital', 1);
  if (activeQuarter(c, 'plaza')) add('Plaza', 1);
  const cap = capitalOf(s, pid);
  const far = cap ? dist(s, cap.x, cap.y, c.x, c.y) : 0;
  add('Far from the capital', -distanceLoss(far));
  if (far > LOYAL_REACH && hasGov(s, pid, 'monarchy')) add('Monarchy: far from the throne', -1);
  const mine = cultureOf(s, c, cache);
  for (const o of s.cities) {
    if (o.owner === pid || o.owner === NEUTRAL || dist(s, o.x, o.y, c.x, c.y) > PRESSURE_RANGE) continue;
    const theirs = cultureOf(s, o, cache);
    if (theirs <= mine) continue;
    const n = theirs >= 2 * mine ? 2 : 1;
    add(`Culture of ${o.name}`, -n);
    pressure[o.owner] = (pressure[o.owner] ?? 0) + n;
  }
  if (inTurmoil(s, pid)) add('Turmoil', -TURMOIL_LOYALTY);
  // a Sanctuary lets nothing wear loyalty down
  { const total = lines.reduce((n, l) => n + l[1], 0); if (total < 0 && (c.sanctuaryUntil ?? 0) >= s.turn) add('Sanctuary', -total); }
  return { total: lines.reduce((n, l) => n + l[1], 0), lines, pressure };
}

/** Changes a city's loyalty, keeping it between 0 and 100. Spells that sway a city call this. */
export function addLoyalty(s: State, c: City, n: number): void {
  if (n < 0 && (c.sanctuaryUntil ?? 0) >= s.turn) return;
  c.loyalty = Math.max(0, Math.min(LOYALTY_MAX, c.loyalty + n));
}

/** The rival pressing hardest on a city, or NEUTRAL when none is. Ties go to the earlier seat. */
export function hardestPresser(s: State, pressure: Record<number, number>): number {
  let best = NEUTRAL, bv = 0;
  for (const p of s.players) if (p.alive && (pressure[p.id] ?? 0) > bv) { bv = pressure[p.id]; best = p.id; }
  return best;
}

const KINDS: StateKind[] = ['trade', 'lore', 'arms', 'arcane'];
/** A city leaves its realm: it joins `to`, or stands alone as a city-state when `to` is NEUTRAL. Its units are put outside. */
export function breakAway(s: State, c: City, to: number): void {
  const old = c.owner;
  const here = idx(s, c.x, c.y);
  for (const u of s.units.filter((x) => x.x === c.x && x.y === c.y)) {
    const civ = isCivilian(u);
    let spot = -1;
    for (let r = 1; r <= 4 && spot < 0; r++) for (const i of within(s, c.x, c.y, r)) {
      const t = s.tiles[i];
      if (i === here || !isOpenLand(t) || t.ruin || t.lair || cityAtI(s, i)) continue;
      if (s.units.some((o) => idx(s, o.x, o.y) === i && (o.owner !== u.owner || isCivilian(o) === civ))) continue;
      spot = i; break;
    }
    if (spot < 0) { removeUnit(s, u); continue; }
    u.x = spot % s.w; u.y = Math.floor(spot / s.w); u.embarked = false; u.fortified = 0;
  }
  c.capital = false; c.queue = []; c.progress = {}; c.food = 0;
  if (to === NEUTRAL) {
    c.owner = NEUTRAL; c.loyalty = LOYALTY_MAX;
    c.state = { kind: KINDS[c.id % KINDS.length], influence: s.players.map(() => 0), met: s.players.filter((p) => p.alive && p.explored[here]).map((p) => p.id) };
    makeUnit(s, NEUTRAL, 'warrior', c.x, c.y).fortified = 2;
    pushLog(s, `${c.name} has broken away and stands alone as a city-state`, c.x, c.y, old, true);
  } else {
    c.owner = to; c.loyalty = LOYALTY_JOINED;
    markExplored(s, to, c.x, c.y, 3);
    pushLog(s, `${c.name} has broken away and joined the ${RACES[s.players[to].race].name}`, c.x, c.y, old, true);
    pushLog(s, `${c.name} has left the ${RACES[s.players[old].race].name} and joined your realm`, c.x, c.y, to, true);
  }
  pruneRoutes(s);
}

/** As a player's turn begins: every city's loyalty moves, and a city with none left breaks away. */
export function loyaltyRound(s: State, pid: number): void {
  const cache = loyaltyCache();
  const due: [City, number][] = [];
  const restless: City[] = [], calm: City[] = [], brink: City[] = [];
  for (const c of s.cities) {
    if (c.owner !== pid) continue;
    const l = loyaltyLines(s, c, cache);
    const before = c.loyalty;
    addLoyalty(s, c, l.total);
    if (c.loyalty <= 0 && !c.capital) { due.push([c, hardestPresser(s, l.pressure)]); continue; }
    if (!c.capital && before >= LOYALTY_BRINK && c.loyalty < LOYALTY_BRINK) brink.push(c);
    else if (before >= RESTLESS_AT && c.loyalty < RESTLESS_AT) restless.push(c);
    else if (before < RESTLESS_AT && c.loyalty >= RESTLESS_AT) calm.push(c);
  }
  pushGroup(s, pid, brink, (n) => `${n} is about to break away: its loyalty is almost gone`, (n, list) => `${n} cities are about to break away: ${list}`, true);
  pushGroup(s, pid, restless, (n) => `${n} is restless: a quarter of its yields are lost`, (n, list) => `${n} cities are restless and lose a quarter of their yields: ${list}`, true);
  pushGroup(s, pid, calm, (n) => `${n} is loyal again`, (n, list) => `${n} cities are loyal again: ${list}`);
  for (const [c, to] of due) breakAway(s, c, to);
}
