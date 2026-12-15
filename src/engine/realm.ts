// The realm among others: war and peace, city-states, governments and policies, trade routes.
import { makeUnit } from './city';
import { age, atWar, cityById, hasPolicy, hasTech, hasWonder, pushLog, tileOwner } from './core';
import {
  ALLY_AT, FRIEND_AT, GIFT_INFLUENCE, OPINION_ALLY, OPINION_BROKE, OPINION_FAITH, OPINION_TRADE, OPINION_WAR, GOVERNMENT_AGE, GOVERNMENT_BY_ID, GOVERNMENT_COOLDOWN, PEACE_AFTER, POLICIES, POLICY_BY_ID, RACES,
  ROUTE_RANGE, ROUTE_TURNS, RESOURCE_NAME, STOCK_CAP, STRATEGICS, STATE_KINDS, TRUCE_TURNS, TURMOIL_TURNS, giftCost, policyCost, policyOpposite,
} from './data';
import { activeQuarter, armyStrength, refreshSupply, standing } from './economy';
import { dist, idx } from './grid';
import { randInt } from './rng';
import { NEUTRAL, type Bundle, type City, type Deal, type Good, type State, type StateKind, type Unit, type UnitType } from './types';
import { freeTileNear } from './world';
import { opinion, opinionRound, pactOf, remember } from './opinion';
import { crystalNews } from './magic';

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
  // war on a realm you have a pact with breaks it: they will not forget, and everyone who knows you thinks less of you
  const pact = pactOf(s, a, b);
  const broke = !!pact && pact.until > s.turn;
  if (pact) s.pacts = s.pacts.filter((x) => x !== pact);
  s.pactOffers = s.pactOffers.filter((o) => !((o.from === a && o.to === b) || (o.from === b && o.to === a)));
  if (broke) for (const o of s.players) if (o.id !== a && o.id !== b && hasMet(s, o.id, a)) remember(s, o.id, a, 'faith', OPINION_FAITH);
  remember(s, b, a, 'war', OPINION_WAR);
  if (broke) remember(s, b, a, 'broke', OPINION_BROKE);
  s.wars.push({ a, b, since: s.turn });
  s.offers = s.offers.filter((o) => !((o.from === a && o.to === b) || (o.from === b && o.to === a)));
  if (s.deals) s.deals = s.deals.filter((d) => !((d.from === a && d.to === b) || (d.from === b && d.to === a)));
  pruneRoutes(s);
  pushLog(s, broke ? `You broke your pact with the ${raceName(s, b)} and declared war: every realm that knows you thinks less of you` : `You declared war on the ${raceName(s, b)}`, undefined, undefined, a);
  pushLog(s, broke ? `The ${raceName(s, a)} have broken their pact with you and declared war` : `The ${raceName(s, a)} have declared war on you`, undefined, undefined, b, true);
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
  // a realm that thinks well of the one who asks comes to terms sooner
  if (opinion(s, to, from) > 20) return len >= 12 || armyStrength(s, to) < 1.5 * armyStrength(s, from);
  return len >= 8 && armyStrength(s, to) < 1.25 * armyStrength(s, from);
}
export function makePeace(s: State, a: number, b: number): void {
  s.wars = s.wars.filter((w) => !((w.a === a && w.b === b) || (w.a === b && w.b === a)));
  s.truces = s.truces.filter((t) => !((t.a === a && t.b === b) || (t.a === b && t.b === a)));
  s.truces.push({ a, b, until: s.turn + TRUCE_TURNS });
  s.offers = s.offers.filter((o) => !((o.from === a && o.to === b) || (o.from === b && o.to === a)));
  pushLog(s, `Peace with the ${raceName(s, b)}: a truce holds for ${TRUCE_TURNS} turns`, undefined, undefined, a);
  pushLog(s, `Peace with the ${raceName(s, a)}: a truce holds for ${TRUCE_TURNS} turns`, undefined, undefined, b, true);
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
  pushLog(s, `The ${raceName(s, a)} offer peace: answer in Realm`, undefined, undefined, b, true);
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
  if (was !== undefined && was !== pid && c.state.ally !== was && s.players[was].alive) {
    pushLog(s, `${c.name} no longer counts you as its ally`, c.x, c.y, was);
    // the realm that was its ally resents whoever won it away
    if (c.state.ally === pid) remember(s, was, pid, 'ally', OPINION_ALLY);
  }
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
  const opp = policyOpposite(id);
  if (opp && p.policies.includes(opp)) return `Closed: your realm chose ${POLICY_BY_ID[opp].name}`;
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
/** Policies still open to a player: not adopted, and not closed by the one opposed to them. */
export const policiesLeft = (s: State, pid: number) => POLICIES.filter((x) => !s.players[pid].policies.includes(x.id) && !s.players[pid].policies.includes(policyOpposite(x.id) ?? ''));
/** True when taking this government now would be a change, and so bring turmoil. */
export const bringsTurmoil = (s: State, pid: number, id: string) => !!s.players[pid].government && s.players[pid].government !== id;
/** Sets a player's government. A change from an earlier one brings turmoil. */
export function setGovernment(s: State, pid: number, id: string): void {
  const p = s.players[pid];
  const changed = bringsTurmoil(s, pid, id);
  p.government = id; p.govTurn = s.turn;
  pushLog(s, `Your realm is now a ${GOVERNMENT_BY_ID[id].name}`, undefined, undefined, pid);
  if (changed) { p.turmoilUntil = s.turn + TURMOIL_TURNS; pushLog(s, `The old order falls: ${TURMOIL_TURNS} turns of turmoil`, undefined, undefined, pid); }
}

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

// ---------- trading gold and resources between realms ----------
/** Resources change hands in lots of this many. */
export const TRADE_LOT = 5;
/** What one of each good is worth in gold before need is weighed. */
export const GOOD_VALUE: Record<Good, number> = { gold: 1, horses: 8, iron: 8, starmetal: 14, crystal: 10 };
/** The goods computer players buy and sell: all of them, now that the higher spells draw on crystal. */
export const aiDealsIn = (_k: Good) => true;
/** Below this opinion a computer player will not trade. */
export const TRADE_OPINION = -20;
/** Without a trade route between two realms, a computer player wants this much more for the trouble. */
export const NO_ROUTE_MARKUP = 1.25;
const goodName = (b: Bundle) => (b.kind === 'gold' ? `${b.n} gold` : `${b.n} ${RESOURCE_NAME[b.kind].toLowerCase()}`);
const holding = (s: State, pid: number, k: Good) => (k === 'gold' ? s.players[pid].gold : s.players[pid].stock[k]);
/** True while either realm runs a trade route to a city of the other. */
export const tradeLinked = (s: State, a: number, b: number) =>
  s.routes.some((r) => (r.owner === a && r.toOwner === b) || (r.owner === b && r.toOwner === a));
/** What a bundle is worth to a player: scarce resources are dear, a full store is cheap. */
export function goodWorth(s: State, pid: number, b: Bundle, receiving: boolean): number {
  if (b.kind === 'gold') return b.n;
  const have = s.players[pid].stock[b.kind];
  const f = receiving ? (have < TRADE_LOT ? 1.5 : have >= 15 ? 0.5 : 1) : have - b.n < TRADE_LOT ? 2 : have >= 15 ? 0.7 : 1;
  return b.n * GOOD_VALUE[b.kind] * f;
}
/** Whether the goods can change hands at all, whatever the other side thinks of the price. */
export function goodsBlock(s: State, a: number, b: number, give: Bundle, get: Bundle, answering = false): string | null {
  const o = s.players[b];
  if (!o || a === b || !o.alive) return 'No such realm';
  if (!hasMet(s, a, b)) return 'You have not met them';
  if (atWar(s, a, b)) return 'You are at war with them';
  if (!answering && !hasTech(s, a, 'trade')) return 'Needs Trade';
  const fine = (x: Bundle) => !!x && (x.kind === 'gold' || STRATEGICS.includes(x.kind)) && Number.isInteger(x.n) && x.n > 0 && x.n <= 2000;
  if (!fine(give) || !fine(get) || give.kind === get.kind) return 'Not a trade';
  if (!answering && s.players[a].dealt?.[b] === s.turn) return 'One deal a turn with each realm';
  if (holding(s, a, give.kind) < give.n) return `Not enough ${give.kind === 'gold' ? 'gold' : RESOURCE_NAME[give.kind].toLowerCase()}`;
  if (holding(s, b, get.kind) < get.n) return `They have too little ${get.kind === 'gold' ? 'gold' : RESOURCE_NAME[get.kind].toLowerCase()}`;
  if (get.kind !== 'gold' && s.players[a].stock[get.kind] + get.n > STOCK_CAP) return `No room for more ${RESOURCE_NAME[get.kind].toLowerCase()}`;
  if (give.kind !== 'gold' && o.stock[give.kind] + give.n > STOCK_CAP) return `They have no room for more ${RESOURCE_NAME[give.kind].toLowerCase()}`;
  return null;
}
/** Whether computer player `b` would take what `a` proposes. */
export function wouldTrade(s: State, a: number, b: number, give: Bundle, get: Bundle): boolean {
  if (!aiDealsIn(give.kind) || !aiDealsIn(get.kind)) return false;
  if (opinion(s, b, a) < TRADE_OPINION) return false;
  return goodWorth(s, b, give, true) >= goodWorth(s, b, get, false) * (tradeLinked(s, a, b) ? 1 : NO_ROUTE_MARKUP);
}
export function tradeBlock(s: State, a: number, b: number, give: Bundle, get: Bundle): string | null {
  const why = goodsBlock(s, a, b, give, get);
  if (why) return why;
  if (!s.players[b].ai) return (s.deals ?? []).some((d) => d.from === a && d.to === b) ? 'They have your offer already' : null;
  if (opinion(s, b, a) < TRADE_OPINION) return 'They will not trade: they think too little of you';
  return wouldTrade(s, a, b, give, get) ? null : 'They decline those terms';
}
function strike(s: State, a: number, b: number, give: Bundle, get: Bundle): void {
  const move = (from: number, to: number, x: Bundle) => {
    if (x.kind === 'gold') { s.players[from].gold -= x.n; s.players[to].gold += x.n; }
    else { s.players[from].stock[x.kind] -= x.n; s.players[to].stock[x.kind] += x.n; }
  };
  const ca = s.players[a].stock.crystal, cb = s.players[b].stock.crystal;
  move(a, b, give); move(b, a, get);
  refreshSupply(s, a); refreshSupply(s, b);
  crystalNews(s, a, ca); crystalNews(s, b, cb);
  remember(s, a, b, 'trade', OPINION_TRADE); remember(s, b, a, 'trade', OPINION_TRADE);
  pushLog(s, `Trade with the ${raceName(s, b)}: gave ${goodName(give)}, received ${goodName(get)}`, undefined, undefined, a);
  pushLog(s, `Trade with the ${raceName(s, a)}: gave ${goodName(get)}, received ${goodName(give)}`, undefined, undefined, b);
}
const markDealt = (s: State, a: number, b: number) => { (s.players[a].dealt ??= {})[b] = s.turn; (s.players[b].dealt ??= {})[a] = s.turn; };
/** Player `a` puts a trade to `b`. A computer player answers at once; a person finds the deal waiting. */
export function proposeTrade(s: State, a: number, b: number, give: Bundle, get: Bundle): void {
  markDealt(s, a, b);
  if (s.players[b].ai) { strike(s, a, b, give, get); return; }
  (s.deals ??= []).push({ from: a, to: b, give: { ...give }, get: { ...get }, turn: s.turn });
  pushLog(s, `The ${raceName(s, a)} offer ${goodName(give)} for ${goodName(get)}: answer in Realm`, undefined, undefined, b, true);
}
export const dealFrom = (s: State, from: number, to: number): Deal | undefined => (s.deals ?? []).find((d) => d.from === from && d.to === to);
/** Why the waiting deal from `from` cannot be answered that way by `to`. */
export function dealBlock(s: State, from: number, to: number, accept: boolean): string | null {
  const d = dealFrom(s, from, to);
  if (!d) return 'No deal from them';
  if (!accept) return null;
  const why = goodsBlock(s, from, to, d.give, d.get, true);
  return why === null ? null : why.startsWith('They') ? why.replace(/^They have (too little|no room for more)/, (_m, x) => (x === 'too little' ? 'You have too little' : 'You have no room for more')) : 'They can no longer keep their side';
}
export function answerDeal(s: State, from: number, to: number, accept: boolean): void {
  const d = dealFrom(s, from, to)!;
  s.deals = (s.deals ?? []).filter((x) => x !== d);
  if (accept) strike(s, from, to, d.give, d.get);
}
/** The gold a computer player would pay for, or want for, one lot of a resource. Null if it will not deal in it. */
export function tradeQuote(s: State, me: number, them: number, dir: 'buy' | 'sell', res: Good): number | null {
  if (res === 'gold' || !aiDealsIn(res)) return null;
  const lot = { kind: res, n: TRADE_LOT };
  const mark = tradeLinked(s, me, them) ? 1 : NO_ROUTE_MARKUP;
  return dir === 'buy' ? Math.ceil(goodWorth(s, them, lot, false) * mark) : Math.floor(goodWorth(s, them, lot, true) / mark);
}

// ---------- each round ----------
const FREE_SOLDIER: UnitType[] = ['champion', 'swordsman', 'spearman', 'warrior'];
export function realmRound(s: State): void {
  s.wars = s.wars.filter((w) => s.players[w.a].alive && s.players[w.b].alive);
  // an unanswered offer counts as refused; a refusal is remembered for 8 turns
  for (const o of s.offers) if (o.turn < s.turn - 1) o.refused = true;
  s.offers = s.offers.filter((o) => o.turn >= s.turn - 8 && s.players[o.from].alive && s.players[o.to].alive);
  if (s.deals) s.deals = s.deals.filter((d) => d.turn >= s.turn - 1 && s.players[d.from].alive && s.players[d.to].alive && !atWar(s, d.from, d.to));
  pruneRoutes(s, true);
  opinionRound(s);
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
