// The realm among others: war and peace, city-states, governments and policies, trade routes.
import { makeUnit } from './city';
import { age, atWar, cityById, hasPolicy, hasTech, hasWonder, pushLog, tileOwner } from './core';
import {
  ALLY_AT, FRIEND_AT, GIFT_INFLUENCE, GOVERNMENT_AGE, GOVERNMENT_BY_ID, GOVERNMENT_COOLDOWN, PEACE_AFTER, POLICIES, POLICY_BY_ID, RACES,
  ROUTE_RANGE, ROUTE_TURNS, STATE_KINDS, TRUCE_TURNS, giftCost, policyCost,
} from './data';
import { activeQuarter, armyStrength, standing } from './economy';
import { dist, idx } from './grid';
import { randInt } from './rng';
import { NEUTRAL, type City, type State, type StateKind, type Unit, type UnitType } from './types';
import { freeTileNear } from './world';

const raceName = (s: State, pid: number) => RACES[s.players[pid].race].name;

// ---------- war and peace ----------
/** Two players have met once either has seen the other's city, or they are at war. */
export function hasMet(s: State, a: number, b: number): boolean {
  if (a === b) return true;
  if (atWar(s, a, b)) return true;
  const seen = (x: number, y: number) => s.cities.some((c) => c.owner === y && s.players[x].explored[idx(s, c.x, c.y)]);
  return seen(a, b) || seen(b, a);
}
export const warOf = (s: State, a: number, b: number) => s.wars.find((w) => (w.a === a && w.b === b) || (w.a === b && w.b === a));
export function truceUntil(s: State, a: number, b: number): number {
  const t = s.truces.find((x) => (x.a === a && x.b === b) || (x.a === b && x.b === a));
  return t && t.until > s.turn ? t.until : 0;
}
const rival = (s: State, a: number, b: number): string | null =>
  !Number.isInteger(b) || !s.players[b] || b === a ? 'No such rival' : !s.players[b].alive ? 'They have fallen' : !hasMet(s, a, b) ? 'You have not met them' : null;
export function declareBlock(s: State, a: number, b: number): string | null {
  const why = rival(s, a, b); if (why) return why;
  if (atWar(s, a, b)) return 'You are already at war';
  const t = truceUntil(s, a, b);
  return t ? `A truce holds until turn ${t}` : null;
}
export function declareWar(s: State, a: number, b: number): void {
  s.wars.push({ a, b, since: s.turn });
  s.offers = s.offers.filter((o) => !((o.from === a && o.to === b) || (o.from === b && o.to === a)));
  pruneRoutes(s);
  pushLog(s, `You declared war on the ${raceName(s, b)}`, undefined, undefined, a);
  pushLog(s, `The ${raceName(s, a)} have declared war on you`, undefined, undefined, b);
}
export function peaceBlock(s: State, a: number, b: number): string | null {
  const why = rival(s, a, b); if (why) return why;
  const w = warOf(s, a, b);
  if (!w) return 'You are not at war';
  if (s.turn - w.since < PEACE_AFTER) return `Too soon: the war must run ${PEACE_AFTER} turns`;
  const mine = s.offers.find((o) => o.from === a && o.to === b);
  if (mine) return mine.refused ? 'They refused: ask again in a few turns' : 'They have your offer already';
  return null;
}
/** Whether a computer player takes peace from this rival: once the war has run a while and it is not clearly winning. */
export function wouldAccept(s: State, from: number, to: number): boolean {
  const w = warOf(s, from, to);
  if (!w) return false;
  const len = s.turn - w.since;
  if (len >= 20) return true;
  return len >= 8 && armyStrength(s, to) < 1.25 * armyStrength(s, from);
}
export function makePeace(s: State, a: number, b: number): void {
  s.wars = s.wars.filter((w) => !((w.a === a && w.b === b) || (w.a === b && w.b === a)));
  s.truces = s.truces.filter((t) => !((t.a === a && t.b === b) || (t.a === b && t.b === a)));
  s.truces.push({ a, b, until: s.turn + TRUCE_TURNS });
  s.offers = s.offers.filter((o) => !((o.from === a && o.to === b) || (o.from === b && o.to === a)));
  pushLog(s, `Peace with the ${raceName(s, b)}: a truce holds for ${TRUCE_TURNS} turns`, undefined, undefined, a);
  pushLog(s, `Peace with the ${raceName(s, a)}: a truce holds for ${TRUCE_TURNS} turns`, undefined, undefined, b);
}
/** Player `a` asks `b` for peace. A computer player answers at once; a human finds the offer waiting. */
export function offerPeace(s: State, a: number, b: number): void {
  if (s.offers.some((o) => o.from === b && o.to === a && !o.refused)) { makePeace(s, a, b); return; }
  if (s.players[b].ai) {
    if (wouldAccept(s, a, b)) makePeace(s, a, b);
    else { s.offers.push({ from: a, to: b, turn: s.turn, refused: true }); pushLog(s, `The ${raceName(s, b)} refuse your offer of peace`, undefined, undefined, a); }
    return;
  }
  s.offers.push({ from: a, to: b, turn: s.turn });
  pushLog(s, `The ${raceName(s, a)} offer peace`, undefined, undefined, b);
}
export const offerFrom = (s: State, from: number, to: number) => s.offers.find((o) => o.from === from && o.to === to && !o.refused);

// ---------- city-states ----------
const KINDS: StateKind[] = ['trade', 'lore', 'arms', 'arcane'];
/** Turns every free town into a city-state with something to offer. */
export function initStates(s: State): void {
  const start = randInt(s, KINDS.length);
  let n = 0;
  for (const c of s.cities) if (c.owner === NEUTRAL && !c.dark) c.state = { kind: KINDS[(start + n++) % KINDS.length], influence: s.players.map(() => 0), met: [] };
}
export const cityStates = (s: State) => s.cities.filter((c) => c.state && c.owner === NEUTRAL);
/** Keeps the incumbent ally through a tie; with no incumbent among those tied, the first seat takes it. */
export function settleAlly(c: City): void {
  const st = c.state;
  if (!st) return;
  const top = Math.max(0, ...st.influence);
  if (top < ALLY_AT) { delete st.ally; return; }
  const tied = st.influence.map((v, k) => (v === top ? k : -1)).filter((k) => k >= 0);
  if (st.ally === undefined || !tied.includes(st.ally)) st.ally = tied[0];
}
export function addInfluence(s: State, c: City, pid: number, n: number): void {
  if (!c.state || pid === NEUTRAL) return;
  const before = standing(s, c, pid);
  const was = c.state.ally;
  c.state.influence[pid] = Math.max(0, Math.min(120, (c.state.influence[pid] ?? 0) + n));
  settleAlly(c);
  if (was !== undefined && was !== pid && c.state.ally !== was && s.players[was].alive) pushLog(s, `${c.name} no longer counts you as its ally`, c.x, c.y, was);
  const after = standing(s, c, pid);
  if (after !== before && after !== 'none') pushLog(s, `${c.name} now counts you as ${after === 'ally' ? 'its ally' : 'a friend'}: ${STATE_KINDS[c.state.kind][after]}`, c.x, c.y, pid);
}
/** A unit that comes within 2 tiles of a city-state meets it. The first to do so is remembered well. */
export function meetStates(s: State, u: Unit): void {
  for (const c of s.cities) {
    if (!c.state || c.owner !== NEUTRAL || c.state.met.includes(u.owner) || dist(s, c.x, c.y, u.x, u.y) > 2) continue;
    const first = !c.state.met.length;
    c.state.met.push(u.owner);
    pushLog(s, `You have met ${c.name}, a ${STATE_KINDS[c.state.kind].name.toLowerCase()} city-state`, c.x, c.y, u.owner);
    addInfluence(s, c, u.owner, first ? 20 : 10);
  }
}
export function lairCleared(s: State, pid: number, x: number, y: number): void {
  for (const c of cityStates(s)) if (dist(s, c.x, c.y, x, y) <= 6) addInfluence(s, c, pid, 20);
}
export function roamerSlain(s: State, pid: number, x: number, y: number): void {
  if (pid === NEUTRAL) return;
  for (const c of cityStates(s)) if (dist(s, c.x, c.y, x, y) <= 4) addInfluence(s, c, pid, 8);
}
/** An attack on a city-state throws away the attacker's standing there and sours the others. */
export function cityAttacked(s: State, c: City, by: number): void {
  if (!c.state || by === NEUTRAL || c.owner !== NEUTRAL) return;
  c.state.influence[by] = 0;
  // the others take offence once per assault, not once per blow
  if (c.state.struck?.[by] !== undefined && s.turn - c.state.struck[by] < 10) { c.state.struck[by] = s.turn; settleAlly(c); return; }
  (c.state.struck ??= {})[by] = s.turn;
  for (const o of cityStates(s)) if (o !== c) { o.state!.influence[by] = Math.max(0, o.state!.influence[by] - 10); settleAlly(o); }
  settleAlly(c);
}
export function giftBlock(s: State, pid: number, c: City | undefined): string | null {
  if (!c || !c.state || c.owner !== NEUTRAL) return 'Not a city-state';
  if (!c.state.met.includes(pid)) return 'You have not met them';
  const cost = giftCost(age(s));
  return s.players[pid].gold < cost ? `Needs ${cost} gold` : null;
}
export const giftInfluence = (s: State, pid: number) => Math.round(GIFT_INFLUENCE * (hasPolicy(s, pid, 'patronage') ? 1.5 : 1));
export function gift(s: State, pid: number, c: City): void {
  s.players[pid].gold -= giftCost(age(s));
  addInfluence(s, c, pid, giftInfluence(s, pid));
}

// ---------- governments and policies ----------
export function adoptBlock(s: State, pid: number, id: string): string | null {
  const p = s.players[pid];
  if (!Object.prototype.hasOwnProperty.call(POLICY_BY_ID, id)) return 'No such policy';
  if (p.policies.includes(id)) return 'Already adopted';
  const cost = policyCost(p.policies.length);
  return p.culture < cost ? `Needs ${cost} culture (have ${Math.floor(p.culture)})` : null;
}
export function governBlock(s: State, pid: number, id: string): string | null {
  const p = s.players[pid];
  if (!Object.prototype.hasOwnProperty.call(GOVERNMENT_BY_ID, id)) return 'No such government';
  if (p.government === id) return 'Already your government';
  if (age(s) < GOVERNMENT_AGE) return 'Governments come with the age of Kingdoms';
  if (p.government && s.turn - p.govTurn < GOVERNMENT_COOLDOWN) return `Your government can change again on turn ${p.govTurn + GOVERNMENT_COOLDOWN}`;
  return null;
}
export const policiesLeft = (s: State, pid: number) => POLICIES.filter((x) => !s.players[pid].policies.includes(x.id));

// ---------- trade routes ----------
export function routeCapacity(s: State, pid: number): number {
  let n = 1 + Math.min(3, s.cities.filter((c) => c.owner === pid && activeQuarter(c, 'market')).length);
  if (hasPolicy(s, pid, 'caravans')) n++;
  if (hasWonder(s, pid, 'grandbazaar')) n++;
  return n;
}
export const routesOf = (s: State, pid: number) => s.routes.filter((r) => r.owner === pid);
export const routeFrom = (s: State, cityId: number) => s.routes.find((r) => r.from === cityId);
export function routeBlock(s: State, pid: number, from: City | undefined, to: City | undefined): string | null {
  if (!from || from.owner !== pid) return 'Not your city';
  if (!to || to === from || to.dark) return 'No such destination';
  if (!hasTech(s, pid, 'trade')) return 'Needs Trade';
  if (routeFrom(s, from.id)) return `${from.name} already runs a route`;
  if (routesOf(s, pid).length >= routeCapacity(s, pid)) return 'No free trade route: build Markets for more';
  if (!s.players[pid].explored[idx(s, to.x, to.y)]) return 'You have not found that city';
  if (to.owner !== pid && to.owner !== NEUTRAL && atWar(s, pid, to.owner)) return 'You are at war with them';
  if (dist(s, from.x, from.y, to.x, to.y) > ROUTE_RANGE) return `Too far: routes reach ${ROUTE_RANGE} tiles`;
  return null;
}
export const routeTargets = (s: State, pid: number, from: City) => s.cities.filter((c) => !routeBlock(s, pid, from, c));
export function openRoute(s: State, pid: number, from: City, to: City): void {
  s.routes.push({ owner: pid, from: from.id, to: to.id, toOwner: to.owner, until: s.turn + ROUTE_TURNS });
}
/** Drops routes whose ends are gone, changed hands, or now lie across a war. */
export function pruneRoutes(s: State, expire = false): void {
  s.routes = s.routes.filter((r) => {
    const from = cityById(s, r.from), to = cityById(s, r.to);
    let why = '';
    if (!from || !to || from.owner !== r.owner || to.owner !== r.toOwner) why = 'lost';
    else if (to.owner !== NEUTRAL && to.owner !== r.owner && atWar(s, r.owner, to.owner)) why = 'cut by war';
    else if (expire && r.until <= s.turn) why = 'run its course';
    if (!why) return true;
    if (s.players[r.owner].alive && from && to) pushLog(s, `The trade route from ${from.name} to ${to.name} has ${why === 'lost' ? 'been lost' : why === 'cut by war' ? 'been cut by war' : why}`, from.x, from.y, r.owner);
    return false;
  });
}

// ---------- each round ----------
const FREE_SOLDIER: UnitType[] = ['champion', 'swordsman', 'spearman', 'warrior'];
export function realmRound(s: State): void {
  s.wars = s.wars.filter((w) => s.players[w.a].alive && s.players[w.b].alive);
  // an unanswered offer counts as refused; a refusal is remembered for 8 turns
  for (const o of s.offers) if (o.turn < s.turn - 1) o.refused = true;
  s.offers = s.offers.filter((o) => o.turn >= s.turn - 8 && s.players[o.from].alive && s.players[o.to].alive);
  pruneRoutes(s, true);
  for (const c of cityStates(s)) {
    const st = c.state!;
    for (const p of s.players) {
      if (!p.alive) { st.influence[p.id] = 0; continue; }
      // routes carry goodwill; without them it fades
      const trading = s.routes.some((r) => r.owner === p.id && r.to === c.id);
      if (trading) addInfluence(s, c, p.id, 1);
      else if (st.influence[p.id] > 0 && !hasPolicy(s, p.id, 'patronage') && s.turn % 2 === 0) st.influence[p.id]--;
    }
    settleAlly(c);
    if (st.kind === 'arms' && (s.turn + c.id) % 15 === 0) {
      const ally = s.players.find((p) => p.alive && standing(s, c, p.id) === 'ally');
      const home = ally && (s.cities.find((k) => k.owner === ally.id && k.capital) ?? s.cities.find((k) => k.owner === ally.id));
      if (ally && home) {
        const type = FREE_SOLDIER.find((t) => t === 'warrior' || (t === 'champion' ? hasTech(s, ally.id, 'plate') : t === 'swordsman' ? hasTech(s, ally.id, 'ironworking') : hasTech(s, ally.id, 'bronze')))!;
        const i = freeTileNear(s, home.x, home.y);
        if (tileOwner(s, s.tiles[i]) === ally.id || i === idx(s, home.x, home.y)) {
          const u = makeUnit(s, ally.id, type, i % s.w, Math.floor(i / s.w));
          pushLog(s, `${c.name} sends you soldiers`, u.x, u.y, ally.id);
        }
      }
    }
  }
}
