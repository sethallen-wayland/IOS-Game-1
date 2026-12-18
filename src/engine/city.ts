import {
  BUILDER_CHARGES, BUILDINGS, DREAD_CAPTURE, OPINION_TOOK, GREAT_WORK, LOYALTY_CAPTURED, LOYALTY_MAX, REPUBLIC_SOLDIER_COST, TECH_LIST, RACES, WONDER_BY_ID, buildingDefFor, FREE_TOWN_NAMES, QUARTERS, raceCanTrain, RESOURCE_NAME, TECHS, unitDefFor,
} from './data';
import {
  cityById, cityMaxHp, cityName, hasGov, hasPolicy, hasTech, wonderCity, isCivilian, isOpenLand, isWater, pushLog, raceOf, resourceVisible, ruleOf,
} from './core';
import { activeQuarter, hasFreshWater, hasOasis, isCoastal, nearVolcano, quarterLimit } from './economy';
import { dist, idx, neighbors, within } from './grid';
import { rand } from './rng';
import { embarksOn, markExplored } from './rules';
import { pruneRoutes, settleAlly } from './realm';
import { arrive, hasHero, heroCount, heroFalls, heroLimit } from './world';
import { addDread, unitSlain } from './dread';
import { remember } from './opinion';
import { NEUTRAL, type City, type QuarterType, type QueueItem, type State, type Strategic, type Unit, type UnitType } from './types';

export const itemKey = (item: QueueItem) => `${item.kind}:${item.id}`;
export function itemName(s: State, c: City, item: QueueItem): string {
  const race = raceOf(s, c.owner);
  if (item.kind === 'unit') return unitDefFor(race, item.id).name;
  if (item.kind === 'building') return buildingDefFor(race, item.id).name;
  if (item.kind === 'quarter') return `${QUARTERS[item.id].name} quarter`;
  if (item.kind === 'wonder') return WONDER_BY_ID[item.id].name;
  return `Repair ${QUARTERS[item.id].name}`;
}
export function itemCost(s: State, c: City, item: QueueItem): number {
  const race = raceOf(s, c.owner);
  const cut = (n: number, pct: number) => Math.max(1, Math.round((n * (100 - pct)) / 100));
  const masons = hasPolicy(s, c.owner, 'masons') ? 15 : 0;
  if (item.kind === 'unit') {
    const d = unitDefFor(race, item.id);
    if (item.id === 'settler') return cut(d.cost, hasPolicy(s, c.owner, 'frontier') ? 30 : 0);
    const soldier = d.cls !== 'civilian' && !d.hero;
    return cut(d.cost, soldier && hasGov(s, c.owner, 'warhost') ? 15 : soldier && hasGov(s, c.owner, 'republic') ? -REPUBLIC_SOLDIER_COST : 0);
  }
  if (item.kind === 'building') return cut(buildingDefFor(race, item.id).cost, masons);
  if (item.kind === 'wonder') return cut(WONDER_BY_ID[item.id].cost, masons);
  if (item.kind === 'quarter') return QUARTERS[item.id].cost;
  return Math.round(QUARTERS[item.id].cost / 4);
}

export function makeUnit(s: State, owner: number, type: UnitType, x: number, y: number): Unit {
  const d = unitDefFor(raceOf(s, owner), type);
  const u: Unit = {
    id: s.nextId++, owner, type, x, y, hp: 100, moves: d.move, attacksLeft: d.attacks ?? 1,
    moved: false, attacked: false, embarked: false, xp: 0, promos: [], fortified: 0,
  };
  if (type === 'builder') u.charges = BUILDER_CHARGES;
  u.embarked = embarksOn(s, u, d, s.tiles[idx(s, x, y)]);
  s.units.push(u);
  if (owner !== NEUTRAL) markExplored(s, owner, x, y, d.sight);
  return u;
}

/** Creates a city and gives it the free tiles around it. */
export function foundCity(s: State, owner: number, x: number, y: number): City {
  const i = idx(s, x, y);
  const t = s.tiles[i];
  const first = owner !== NEUTRAL && !s.cities.some((c) => c.owner === owner);
  const neutralCount = s.cities.filter((c) => c.founder === NEUTRAL).length;
  const c: City = {
    id: s.nextId++, owner, founder: owner,
    name: owner === NEUTRAL ? FREE_TOWN_NAMES[neutralCount % FREE_TOWN_NAMES.length] : cityName(s, owner),
    x: i % s.w, y: Math.floor(i / s.w), size: owner === NEUTRAL ? 3 : 1, food: 0, culture: 0, claimed: 0, focus: 'balanced',
    queue: [], progress: {}, buildings: [], quarters: [], capital: first, hp: 200, hitTurn: -1, struck: false, bestRanged: 0, loyalty: LOYALTY_MAX,
  };
  if (!(t.feature === 'forest' && ruleOf(s, owner) === 'forest')) delete t.feature;
  delete t.improvement; delete t.pillaged; delete t.quarter; delete t.ruin; delete t.lair;
  t.city = c.id;
  for (const n of neighbors(s, i)) if (s.tiles[n].city === undefined) s.tiles[n].city = c.id;
  if (owner !== NEUTRAL && s.players[owner].citiesFounded === 1) c.seat = owner;
  s.cities.push(c);
  if (owner !== NEUTRAL) markExplored(s, owner, c.x, c.y, 3);
  return c;
}

/** Why a settler cannot found a city on this tile, or null. */
export function foundBlock(s: State, owner: number, x: number, y: number): string | null {
  const t = s.tiles[idx(s, x, y)];
  if (!isOpenLand(t)) return 'Cities need open land';
  if (t.city !== undefined && cityById(s, t.city)?.owner !== owner) return 'Inside another realm';
  if (t.quarter) return 'A quarter stands here';
  for (const c of s.cities) if (dist(s, c.x, c.y, x, y) < 4) return `Too close to ${c.name}`;
  return null;
}

// ---------- the build queue ----------
/** True when a mountain stands within 2 tiles of the city. */
export const nearMountain = (s: State, c: City) => within(s, c.x, c.y, 2).some((i) => s.tiles[i].terrain === 'mountain');
export function drakeLimit(s: State, pid: number): number {
  let n = 0;
  for (const c of s.cities) {
    if (c.owner !== pid) continue;
    if (within(s, c.x, c.y, 2).some((i) => s.tiles[i].terrain === 'mountain')) n++;
    if (c.buildings.includes('barracks') && activeQuarter(c, 'garrison')) n++;
  }
  return n;
}
export function drakeCount(s: State, pid: number): number {
  let n = s.units.filter((u) => u.owner === pid && u.type === 'drakerider').length;
  for (const c of s.cities) if (c.owner === pid) n += c.queue.filter((q) => q.kind === 'unit' && q.id === 'drakerider').length;
  return n;
}

export function quarterSpotOk(s: State, c: City, type: QuarterType, i: number): boolean {
  const t = s.tiles[i];
  if (t.city !== c.id || i === idx(s, c.x, c.y) || t.quarter || t.improvement) return false;
  if (dist(s, c.x, c.y, i % s.w, Math.floor(i / s.w)) > 3) return false;
  if (t.resource && resourceVisible(s, c.owner, t)) return false;
  if (c.queue.some((q) => q.kind === 'quarter' && idx(s, q.x, q.y) === i && q.id !== type)) return false;
  return type === 'harbour' ? t.terrain === 'coast' : isOpenLand(t);
}
export const quarterSpots = (s: State, c: City, type: QuarterType) => within(s, c.x, c.y, 3).filter((i) => quarterSpotOk(s, c, type, i));

const needTech = (s: State, c: City, tech: string | null) => (tech && !hasTech(s, c.owner, tech) ? `Needs ${TECHS[tech].name}` : null);

/**
 * Why an item cannot be in this city's queue, or null. `others` is the rest of the queue.
 * With `lasting` only reasons that will not fix themselves are reported (not a short stockpile).
 */
export function itemBlock(s: State, c: City, item: QueueItem, others: QueueItem[] = c.queue, lasting = false): string | null {
  const race = raceOf(s, c.owner);
  if (!race) return 'Free towns build nothing';
  const p = s.players[c.owner];
  if (item.kind === 'unit') {
    const d = unitDefFor(race, item.id);
    if (!raceCanTrain(race, item.id)) return 'Only the Drakkull ride drakes';
    const t = needTech(s, c, d.tech); if (t) return t;
    if (d.cls === 'naval' && !activeQuarter(c, 'harbour')) return 'Needs a Harbour quarter';
    if (d.hero) {
      const here = others === c.queue ? 0 : 1;
      if (!c.capital) return 'Heroes are called at the capital';
      if (hasHero(s, c.owner, item.id, here === 0) || (here && c.queue.filter((q) => q.kind === 'unit' && q.id === item.id).length > 1)) return `You already have a ${d.name}`;
      if (heroCount(s, c.owner) - here >= heroLimit(s)) return heroLimit(s) >= 3 ? 'All three heroes are yours' : 'One more hero may be called each age';
    }
    if (item.id === 'drakerider') {
      const here = others === c.queue ? 0 : 1;
      if (drakeCount(s, c.owner) - here >= drakeLimit(s, c.owner)) return 'Drake rider limit reached: one per city near a mountain';
    }
    if (!lasting && d.needs) for (const k in d.needs) {
      const n = d.needs[k as Strategic]!;
      if (n > 0 && p.stock[k as Strategic] < n) return `Needs ${n} ${RESOURCE_NAME[k as Strategic].toLowerCase()} (have ${p.stock[k as Strategic]})`;
    }
    return null;
  }
  if (item.kind === 'wonder') {
    const d = WONDER_BY_ID[item.id];
    if (!d || !Object.prototype.hasOwnProperty.call(WONDER_BY_ID, item.id)) return 'Unknown wonder';
    const t = needTech(s, c, d.tech); if (t) return t;
    if (item.id === GREAT_WORK.id && p.techs.length < TECH_LIST.length) return `Needs every tech (${p.techs.length} of ${TECH_LIST.length})`;
    const at = wonderCity(s, item.id);
    if (at) return at.owner === c.owner ? `Already stands in ${at.name}` : 'Already built elsewhere in the world';
    if (d.coastal && !isCoastal(s, c)) return 'Needs a coastal city';
    if (d.mountain && !nearMountain(s, c)) return 'Needs a mountain within 2 tiles';
    if (d.oasis && !hasOasis(s, c)) return 'Needs an oasis in the city’s borders';
    if (d.volcano && !nearVolcano(s, c)) return 'Needs a volcano within 2 tiles';
    if (others.some((q) => q.kind === 'wonder' && q.id === item.id)) return 'Already in the queue';
    const other = s.cities.find((o) => o !== c && o.owner === c.owner && o.queue.some((q) => q.kind === 'wonder' && q.id === item.id));
    return other ? `Already being built in ${other.name}` : null;
  }
  if (item.kind === 'building') {
    const d = buildingDefFor(race, item.id);
    if (!BUILDINGS[item.id]) return 'Unknown building';
    if (c.buildings.includes(item.id)) return 'Already built';
    if (others.some((q) => q.kind === 'building' && q.id === item.id)) return 'Already in the queue';
    const t = needTech(s, c, d.tech); if (t) return t;
    if (d.quarter && !c.quarters.some((q) => q.type === d.quarter)) return `Needs a ${QUARTERS[d.quarter].name} quarter`;
    if (d.quarter && !activeQuarter(c, d.quarter)) return `Repair the ${QUARTERS[d.quarter].name} first`;
    if (d.after && !c.buildings.includes(d.after)) return `Needs a ${buildingDefFor(race, d.after).name}`;
    if (d.needsRiver && !hasFreshWater(s, c)) return 'Needs a river';
    if (d.needsMountain && !nearMountain(s, c)) return 'Needs a mountain within 2 tiles';
    return null;
  }
  if (item.kind === 'quarter') {
    const d = QUARTERS[item.id];
    if (!d) return 'Unknown quarter';
    if (c.quarters.some((q) => q.type === item.id)) return 'Already built';
    if (others.some((q) => q.kind === 'quarter' && q.id === item.id)) return 'Already in the queue';
    const t = needTech(s, c, d.tech); if (t) return t;
    const planned = c.quarters.length + others.filter((q) => q.kind === 'quarter').length;
    if (planned >= quarterLimit(s, c)) {
      const per = ruleOf(s, c.owner) === 'quarters' ? 2 : 3;
      return `Needs population ${planned * per + 1} for another quarter`;
    }
    if (!quarterSpotOk(s, c, item.id, idx(s, item.x, item.y))) return item.id === 'harbour' ? 'Needs an owned coast tile' : 'Needs an owned, open, unimproved tile';
    return null;
  }
  const q = c.quarters.find((x) => x.type === item.id);
  if (!q || !q.pillaged) return 'Nothing to repair';
  if (others.some((o) => o.kind === 'repair' && o.id === item.id)) return 'Already in the queue';
  return null;
}

/** Where a new unit would appear, or -1 if every owned tile is taken. */
export function spawnTile(s: State, c: City, type: UnitType): number {
  const d = unitDefFor(raceOf(s, c.owner), type);
  const civ = type === 'settler' || type === 'builder';
  const taken = new Set<number>();
  for (const u of s.units) if (isCivilian(u) === civ || u.owner !== c.owner) taken.add(idx(s, u.x, u.y));
  const centre = idx(s, c.x, c.y);
  const naval = d.cls === 'naval';
  if (!naval && !taken.has(centre)) return centre;
  let best = -1, bd = Infinity;
  for (const i of within(s, c.x, c.y, 3)) {
    const t = s.tiles[i];
    if (t.city !== c.id || taken.has(i) || i === centre) continue;
    if (naval ? !isWater(t) : !(isOpenLand(t) || d.flying)) continue;
    let dd = dist(s, c.x, c.y, i % s.w, Math.floor(i / s.w));
    if (naval && t.quarter === 'harbour') dd = 0;
    if (dd < bd) { bd = dd; best = i; }
  }
  return best;
}

/** Why the first item cannot finish right now even with the production paid (it waits), or null. */
export function waitBlock(s: State, c: City, item: QueueItem): string | null {
  if (item.kind !== 'unit') return null;
  const p = s.players[c.owner];
  const d = unitDefFor(p.race, item.id);
  if (item.id === 'settler' && c.size < 2) return 'Needs population 2';
  if (d.needs) for (const k in d.needs) {
    const n = d.needs[k as Strategic]!;
    if (n > 0 && p.stock[k as Strategic] < n) return `Waiting for ${n} ${RESOURCE_NAME[k as Strategic].toLowerCase()}`;
  }
  if (d.manaCost && p.mana < d.manaCost) return `Waiting for ${d.manaCost} mana`;
  if (spawnTile(s, c, item.id) < 0) return 'No free tile for the unit';
  return null;
}

/** A wonder now stands in `at`: anyone else's work on it comes back as gold. */
export function refundWonder(s: State, id: string, at: City): void {
  const key = `wonder:${id}`;
  for (const o of s.cities) {
    if (o === at) continue;
    const k = o.queue.findIndex((q) => q.kind === 'wonder' && q.id === id);
    const done = o.progress[key] ?? 0;
    if (k >= 0) o.queue.splice(k, 1);
    delete o.progress[key];
    if (done > 0 && o.owner !== NEUTRAL) { s.players[o.owner].gold += done; pushLog(s, `${WONDER_BY_ID[id].name} stands elsewhere: ${o.name} recovers ${done} gold`, o.x, o.y, o.owner); }
  }
}
/** Finishes the first queue item. The caller has checked itemBlock and waitBlock. */
export function completeItem(s: State, c: City): void {
  const item = c.queue.shift()!;
  delete c.progress[itemKey(item)];
  const p = s.players[c.owner];
  const name = itemName(s, c, item);
  if (item.kind === 'unit') {
    const d = unitDefFor(p.race, item.id);
    const i = spawnTile(s, c, item.id);
    if (d.needs) for (const k in d.needs) p.stock[k as Strategic] -= d.needs[k as Strategic]!;
    if (d.manaCost) p.mana -= d.manaCost;
    if (item.id === 'settler') c.size -= 1;
    const u = makeUnit(s, c.owner, item.id, i % s.w, Math.floor(i / s.w));
    arrive(s, u, i);
    if (d.cls !== 'civilian' && d.cls !== 'naval' && c.buildings.includes('barracks') && activeQuarter(c, 'garrison')) {
      if (p.race === 'orcs') u.xp = 15;
      else if (p.race !== 'drakkull') u.drilled = true;
    }
    if (d.ranged > c.bestRanged) c.bestRanged = d.ranged;
  } else if (item.kind === 'building') {
    c.buildings.push(item.id);
    if (item.id === 'walls') c.hp += 100;
  } else if (item.kind === 'wonder') {
    (c.wonders ??= []).push(item.id);
    // rivals racing for it get their work back as gold
    refundWonder(s, item.id, c);
    for (const q of s.players) if (q.alive && q.id !== c.owner) pushLog(s, `The ${RACES[p.race].name} have raised ${name.startsWith('The ') ? name : `the ${name}`}`, undefined, undefined, q.id);
  } else if (item.kind === 'quarter') {
    const i = idx(s, item.x, item.y);
    const t = s.tiles[i];
    if (!(t.feature === 'forest' && ruleOf(s, c.owner) === 'forest')) delete t.feature;
    t.quarter = item.id;
    c.quarters.push({ type: item.id, x: i % s.w, y: Math.floor(i / s.w), pillaged: false });
  } else {
    const q = c.quarters.find((x) => x.type === item.id)!;
    q.pillaged = false;
    delete s.tiles[idx(s, q.x, q.y)].pillaged;
  }
  pushLog(s, `${c.name} completed ${name}`, c.x, c.y, c.owner);
}

/** Puts a turn's production into the queue, finishing at most one item. */
export function produce(s: State, c: City, amount: number): void {
  let carry = amount;
  let finished = false;
  for (let guard = 0; guard < 6 && c.queue.length; guard++) {
    const item = c.queue[0];
    if (itemBlock(s, c, item, c.queue.slice(1), true)) {
      c.queue.shift();
      pushLog(s, `${c.name} can no longer build ${itemName(s, c, item)}`, c.x, c.y, c.owner);
      continue;
    }
    const key = itemKey(item), cost = itemCost(s, c, item);
    let add = carry;
    if (item.kind === 'unit' && unitDefFor(raceOf(s, c.owner), item.id).cls === 'naval' && c.buildings.includes('shipyard')) add = Math.floor(add * 1.25);
    const have = (c.progress[key] ?? 0) + add;
    carry = 0;
    if (have < cost || finished) { c.progress[key] = Math.min(have, cost); return; }
    if (waitBlock(s, c, item)) { c.progress[key] = cost; return; }
    completeItem(s, c);
    finished = true;
    carry = have - cost;
    if (carry <= 0) return;
  }
}

// ---------- losing units and cities ----------
/** Takes a unit off the map. A hero is carried home to return later, unless it is dismissed `forGood`. */
export function removeUnit(s: State, u: Unit, forGood = false): void {
  const k = s.units.indexOf(u);
  if (k < 0) return;
  s.units.splice(k, 1);
  if (!forGood) heroFalls(s, u);
  else if (u.items) s.found = s.found.filter((id) => !u.items!.includes(id));
}
export function ensureCapital(s: State, pid: number): void {
  const mine = s.cities.filter((c) => c.owner === pid);
  if (!mine.length || mine.some((c) => c.capital)) return;
  mine.sort((a, b) => b.size - a.size || a.id - b.id)[0].capital = true;
}
/** A player with no city and no settler is out of the match. */
export function checkEliminated(s: State, pid: number): void {
  if (pid === NEUTRAL) return;
  const p = s.players[pid];
  if (!p.alive) return;
  if (s.cities.some((c) => c.owner === pid) || s.units.some((u) => u.owner === pid && u.type === 'settler')) return;
  p.alive = false;
  for (const o of s.cities) if (o.state) { o.state.influence[pid] = 0; settleAlly(o); }
  s.offers = s.offers.filter((o) => o.from !== pid && o.to !== pid);
  const lost = [...s.units.filter((u) => u.owner === pid).flatMap((u) => u.items ?? []), ...p.fallen.flatMap((f) => f.items)];
  s.found = s.found.filter((id) => !lost.includes(id));
  p.fallen = [];
  s.units = s.units.filter((u) => u.owner !== pid);
  pushLog(s, `The ${p.race === 'humans' ? 'Humans' : raceLabel(p.race)} have fallen`, undefined, undefined, pid);
  const alive = s.players.filter((x) => x.alive);
  if (alive.length <= 1) { s.over = true; s.winner = alive.length ? alive[0].id : null; s.victory = 'last'; }
}
const raceLabel = (r: string) => ({ elves: 'Wood Elves', dwarves: 'Dwarves', orcs: 'Orcs', darkelves: 'Dark Elves', lizardfolk: 'Lizardfolk', halflings: 'Halflings', drakkull: 'Drakkull' } as Record<string, string>)[r] ?? r;

export function captureCity(s: State, c: City, by: Unit): void {
  const old = c.owner;
  for (const u of s.units.filter((x) => x.x === c.x && x.y === c.y)) { removeUnit(s, u); unitSlain(s, u, by.owner); }
  if (c.state) { delete c.state; for (const o of s.cities) if (o.state) { o.state.influence[by.owner] = Math.max(0, o.state.influence[by.owner] - 15); settleAlly(o); } }
  c.owner = by.owner;
  c.capital = false;
  c.loyalty = LOYALTY_CAPTURED;
  c.size = Math.max(1, Math.floor(c.size * 0.75));
  const kept: string[] = [];
  for (const b of c.buildings) if (b !== 'walls' && rand(s) < 0.5) kept.push(b);
  // a building cannot stand without the one before it
  c.buildings = kept.filter((b) => !BUILDINGS[b].after || kept.includes(BUILDINGS[b].after!));
  for (const q of c.quarters) { q.pillaged = true; s.tiles[idx(s, q.x, q.y)].pillaged = true; }
  c.queue = []; c.progress = {}; c.food = 0; c.struck = true; c.hitTurn = s.turn;
  for (const id of c.wonders ?? []) refundWonder(s, id, c);
  c.hp = Math.round(cityMaxHp(c) / 2);
  by.x = c.x; by.y = c.y; by.embarked = false;
  markExplored(s, by.owner, c.x, c.y, 3);
  ensureCapital(s, by.owner);
  pushLog(s, `${c.name} was captured`, c.x, c.y, by.owner);
  if (old !== NEUTRAL && by.owner !== old) pushLog(s, `${c.name} has fallen to ${by.owner === NEUTRAL ? 'raiders' : `the ${RACES[s.players[by.owner].race].name}`}`, c.x, c.y, old, true);
  pruneRoutes(s);
  // a city taken by force feeds the dread, and its old owner will not forget
  addDread(s, DREAD_CAPTURE, by.owner);
  if (old !== NEUTRAL && by.owner !== old) remember(s, old, by.owner, 'took', OPINION_TOOK);
  delete c.sanctuaryUntil;
  if (old !== NEUTRAL) { ensureCapital(s, old); checkEliminated(s, old); }
}
