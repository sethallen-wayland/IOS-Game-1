import { policyCost, EMBARKED_MOVE, RESOURCE_NAME, STOCK_CAP, STRATEGICS, SUPPLY_EVERY, TECH_COST, TECHS, TURN_CAP } from './data';
import { ageLength, cityMaxHp, hostile, isCivilian, isWater, promoSum, pushCounted, pushGroup, pushLog, tileOwner, unitDef } from './core';
import { checkEliminated, produce, removeUnit } from './city';
import { neutralRound, returnHeroes } from './world';
import { biomeRound, groundHarm } from './biomes';
import { policiesLeft, realmRound } from './realm';
import { loyaltyRound } from './loyalty';
import { crystalNews, SANCTUARY_HEAL, studyRound } from './magic';
import {
  armyStrength, cityYields, contentment, cultureNeeded, fame, growthNeeded, housing, illSupplied, nextClaim, refreshSupply, stockDraw, stockIncome, stockTurnsLeft, upkeep,
} from './economy';
import { dist, idx, neighbors } from './grid';
import { markExplored, unitSight } from './rules';
import { NEUTRAL, type City, type State, type TechId, type Unit } from './types';

/** Unresearched techs needed to reach `goal`, in a valid order, ending with it. */
export function techPath(s: State, pid: number, goal: TechId): TechId[] {
  const known = s.players[pid].techs;
  const out: TechId[] = [];
  const visit = (id: TechId) => {
    if (known.includes(id) || out.includes(id)) return;
    for (const r of TECHS[id].requires) visit(r);
    out.push(id);
  };
  visit(goal);
  return out;
}
export const techCost = (id: TechId) => TECH_COST[TECHS[id].tier];
export const availableTechs = (s: State, pid: number) =>
  Object.values(TECHS).filter((t) => !s.players[pid].techs.includes(t.id) && t.requires.every((r) => s.players[pid].techs.includes(r))).map((t) => t.id);

function research(s: State, pid: number): void {
  const p = s.players[pid];
  for (let guard = 0; guard < 3; guard++) {
    if (!p.research) { if (p.path.length) p.research = p.path.shift()!; else return; }
    if (p.techs.includes(p.research)) { p.research = null; continue; }
    const cost = techCost(p.research);
    if (p.lore < cost) return;
    p.lore -= cost;
    p.techs.push(p.research);
    pushLog(s, `Researched ${TECHS[p.research].name}`, undefined, undefined, pid);
    p.research = p.path.length ? p.path.shift()! : null;
  }
}

/** Everything that happens to a player's realm as their turn begins. */
/** What a unit regains each turn it neither moves nor attacks, and why. */
export function unitHealing(s: State, u: Unit): { amount: number; where: 'garrison' | 'city' | 'home' | 'field' } {
  const d = unitDef(s, u), t = s.tiles[idx(s, u.x, u.y)];
  const c = s.cities.find((x) => x.owner === u.owner && x.x === u.x && x.y === u.y);
  const drilled = !!c && c.quarters.some((q) => q.type === 'garrison' && !q.pillaged);
  const where = drilled ? 'garrison' : c ? 'city' : tileOwner(s, t) === u.owner ? 'home' : 'field';
  let amount = where === 'garrison' ? 30 : where === 'city' ? 20 : where === 'home' ? 15 : 10;
  amount += promoSum(u, 'heal');
  if (d.wetHeal && (t.feature === 'marsh' || t.terrain === 'coast')) amount += d.wetHeal;
  // an ill-supplied unit does not heal
  if (illSupplied(s, u)) amount = 0;
  return { amount, where };
}
/** What a city repairs each turn it is not under attack: more behind Walls and with soldiers inside. */
export function cityRepair(s: State, c: City): number {
  const manned = c.owner !== NEUTRAL && s.units.some((u) => u.owner === c.owner && u.x === c.x && u.y === c.y && !isCivilian(u));
  return 20 + (c.buildings.includes('walls') ? 10 : 0) + (manned ? 10 : 0);
}
/** True while a city was attacked too recently to repair. */
export const underAttack = (s: State, c: City) => c.hitTurn >= s.turn - 1;
/** A stock with fewer turns than this left before it runs dry is worth a warning. */
export const LOW_STOCK_TURNS = 5;
/** Tells each rival whose city could have claimed tile i that city c has taken it. One notice a rival. */
export function landTaken(s: State, c: City, tiles: number[]): void {
  const told = new Set<number>();
  for (const i of tiles) for (const o of s.cities) {
    if (o.owner === c.owner || o.owner === NEUTRAL || told.has(o.owner)) continue;
    const x = i % s.w, y = Math.floor(i / s.w);
    if (dist(s, o.x, o.y, x, y) > 3 || !neighbors(s, i).some((n) => s.tiles[n].city === o.id)) continue;
    told.add(o.owner);
    pushLog(s, `The borders of ${c.name} have taken land beside ${o.name}`, x, y, o.owner);
  }
}
export function startTurn(s: State, pid: number): void {
  const p = s.players[pid];
  if (p.turmoilUntil !== undefined && s.turn > p.turmoilUntil) { delete p.turmoilUntil; pushLog(s, 'The turmoil has passed: your government stands', undefined, undefined, pid); }
  // thralls bound by a spell crumble when their time is up
  for (const u of s.units.filter((k) => k.owner === pid && k.bound !== undefined && s.turn > k.bound)) {
    removeUnit(s, u, true);
    pushCounted(s, pid, /^A thrall bound to you has crumbled$|thralls bound to you have crumbled$/, 'A thrall bound to you has crumbled', (k) => `${k} thralls bound to you have crumbled`, u.x, u.y);
  }
  const havens = s.cities.filter((c) => c.owner === pid && (c.sanctuaryUntil ?? 0) >= s.turn);
  // units rest, then get their moves back
  for (const u of s.units) {
    if (u.owner !== pid) continue;
    if (u.veiled !== undefined && u.veiled < s.turn) delete u.veiled;
    const d = unitDef(s, u);
    const t = s.tiles[idx(s, u.x, u.y)];
    if (!u.moved && !u.attacked) {
      const before = u.hp;
      u.hp = Math.min(100, u.hp + unitHealing(s, u).amount);
      if (u.hp > before) u.healed = u.hp - before; else delete u.healed;
      if (!isCivilian(u)) u.fortified = Math.min(2, u.fortified + 1);
    } else { u.fortified = 0; delete u.healed; }
    // a Sanctuary heals the units in and beside it, whatever they did
    if (u.hp < 100 && havens.some((c) => dist(s, c.x, c.y, u.x, u.y) <= 1)) { const before = u.hp; u.hp = Math.min(100, u.hp + SANCTUARY_HEAL); u.healed = (u.healed ?? 0) + u.hp - before; }
    // jungle fever and blightmoor
    const harm = groundHarm(s, u);
    if (harm > 0) { u.hp -= harm; delete u.healed; }
    if (u.resting && u.hp >= 100) { delete u.resting; delete u.asleep; delete u.guard; }
    u.moved = false; u.attacked = false;
    if (u.asleep && u.guard && s.units.some((e) => hostile(s, e.owner, pid) && !isCivilian(e) && dist(s, u.x, u.y, e.x, e.y) <= 2)) { delete u.asleep; delete u.guard; delete u.resting; }
    u.attacksLeft = d.attacks ?? 1;
    u.moves = u.embarked ? EMBARKED_MOVE : d.move + promoSum(u, 'move');
    markExplored(s, pid, u.x, u.y, unitSight(s, u));
  }
  // cities: loyalty first, since a city that breaks away takes no further part in this turn
  loyaltyRound(s, pid);
  const cm = contentment(s, pid);
  let gold = 0, lore = 0, mana = 0, culture = 0;
  const starving: City[] = [], full: City[] = [];
  for (const c of s.cities.slice()) {
    if (c.owner !== pid) continue;
    const y = cityYields(s, c, cm);
    gold += y.total.gold; lore += y.total.lore; mana += y.total.mana;
    { const before = c.hp; if (!underAttack(s, c)) c.hp = Math.min(cityMaxHp(c), c.hp + cityRepair(s, c)); if (c.hp > before) c.repaired = c.hp - before; else delete c.repaired; }
    c.struck = false;
    if (!y.unrest) {
      const cap = housing(s, c).total;
      let surplus = y.total.food - 2 * c.size;
      if (surplus > 0) {
        if (c.size >= cap) surplus = 0;
        else if (c.size >= cap - 1) surplus = Math.floor(surplus / 2);
      }
      if (surplus < 0 && c.food > 0 && c.food + surplus <= 0) starving.push(c);
      c.food = Math.max(0, c.food + surplus);
      if (c.size < cap && c.food >= growthNeeded(c)) {
        c.food -= growthNeeded(c); c.size++;
        if (c.size >= cap) full.push(c);
      }
      produce(s, c, y.total.production);
    } else pushLog(s, `${c.name} is in unrest: nothing grows or is built`, c.x, c.y, pid);
    c.culture += y.total.culture; culture += y.total.culture;
    const claimed: number[] = [];
    for (let guard = 0; guard < 3 && c.culture >= cultureNeeded(c); guard++) {
      const i = nextClaim(s, c);
      if (i < 0) break;
      c.culture -= cultureNeeded(c);
      s.tiles[i].city = c.id; c.claimed++; claimed.push(i);
    }
    if (claimed.length) landTaken(s, c, claimed);
    if (!c.queue.length) pushLog(s, `${c.name} needs a build order`, c.x, c.y, pid);
  }
  pushGroup(s, pid, starving, (n) => `${n} has eaten its stores: it works too little food to feed itself`, (n, list) => `${n} cities have eaten their stores and cannot feed themselves: ${list}`);
  pushGroup(s, pid, full, (n) => `${n} has no room left to grow: it needs more housing`, (n, list) => `${n} cities have no room left to grow: ${list}`);
  const up = upkeep(s, pid);
  for (const u of s.units) if (u.owner === pid) mana += unitDef(s, u).manaGift ?? 0;
  p.gold += gold - up.gold; p.lore += lore; p.mana += mana - up.mana;
  p.casts = 0;
  p.culture += culture;
  if (policiesLeft(s, pid).length && p.culture >= policyCost(p.policies.length)) pushLog(s, 'Your people are ready for a new policy', undefined, undefined, pid);
  returnHeroes(s, pid);
  // stocks: income comes in, and everything that needs a resource draws 1 of it every 5 turns
  const inc = stockIncome(s, pid), draw = stockDraw(s, pid);
  const crystal = p.stock.crystal;
  for (const k of STRATEGICS) {
    const low = (n: number) => n > 0 && stockTurnsLeft(n, inc[k], draw[k]) < LOW_STOCK_TURNS;
    const before = p.stock[k];
    p.owed[k] += draw[k];
    const take = Math.floor(p.owed[k] / SUPPLY_EVERY);
    p.owed[k] -= take * SUPPLY_EVERY;
    p.stock[k] = Math.max(0, Math.min(STOCK_CAP, p.stock[k] + inc[k] - take));
    if (low(p.stock[k]) && !low(before)) pushLog(s, `${RESOURCE_NAME[k]} is running out: ${p.stock[k]} left, and more is drawn than comes in`, undefined, undefined, pid);
  }
  refreshSupply(s, pid);
  crystalNews(s, pid, crystal);
  // unpaid upkeep: units desert until the books balance
  for (const key of ['gold', 'mana'] as const) {
    if (p[key] >= 0) continue;
    p[key] = 0;
    let net = (key === 'gold' ? gold : mana) - up[key];
    const share = (u: (typeof s.units)[number]) => {
      const d = unitDef(s, u);
      if (u.bound !== undefined) return 0;
      if (key === 'gold') return p.race === 'darkelves' ? 0 : d.upkeep;
      return (d.manaUpkeep ?? 0) + (p.race === 'darkelves' ? d.upkeep / 2 : 0);
    };
    const mine = s.cities.filter((c) => c.owner === pid);
    const far = (u: (typeof s.units)[number]) => (mine.length ? Math.min(...mine.map((c) => dist(s, c.x, c.y, u.x, u.y))) : 0);
    const pool = s.units.filter((u) => u.owner === pid && share(u) > 0 && !unitDef(s, u).hero).sort((a, b) => share(b) - share(a) || far(b) - far(a) || a.id - b.id);
    while (net < 0 && pool.length) {
      const u = pool.shift()!;
      net += share(u);
      removeUnit(s, u, true);
      pushLog(s, `${unitDef(s, u).name} disbanded: no ${key} left to pay its upkeep`, u.x, u.y, pid, true);
    }
  }
  research(s, pid);
  if (!p.research && p.techs.length < Object.keys(TECHS).length) pushLog(s, 'Choose what to research', undefined, undefined, pid);
  // study: the mana that came in this turn, before upkeep, also counts toward the spell being studied
  studyRound(s, pid, mana);
}

function leader(s: State, score: (pid: number) => number): number | null {
  let best = -Infinity, who: number | null = null;
  for (const p of s.players) {
    if (!p.alive) continue;
    const v = score(p.id);
    if (v > best) { best = v; who = p.id; } else if (v === best) who = null;
  }
  return best > 0 ? who : null;
}
export const AGE_AWARD = 20;
function ageAwards(s: State): void {
  const perTurn = (key: 'lore' | 'culture') => (pid: number) => {
    const cm = contentment(s, pid);
    return s.cities.filter((c) => c.owner === pid).reduce((n, c) => n + cityYields(s, c, cm).total[key], 0);
  };
  const cats: [string, (pid: number) => number][] = [
    ['population', (pid) => s.cities.filter((c) => c.owner === pid).reduce((n, c) => n + c.size, 0)],
    ['lore', perTurn('lore')], ['culture', perTurn('culture')],
    ['army', (pid) => armyStrength(s, pid)], ['gold', (pid) => s.players[pid].gold],
  ];
  for (const [name, f] of cats) {
    const w = leader(s, f);
    if (w !== null) { s.players[w].bonusFame += AGE_AWARD; pushLog(s, `Age award for ${name}: +${AGE_AWARD} Fame`, undefined, undefined, w); }
  }
}

function newRound(s: State): void {
  s.turn++;
  // free towns mend and stand guard
  neutralRound(s);
  biomeRound(s);
  realmRound(s);
  for (const c of s.cities) if (c.owner === NEUTRAL) { if (c.hitTurn < s.turn - 1) c.hp = Math.min(cityMaxHp(c), c.hp + 20); }
  const steel = s.turn > 2 * ageLength(s);
  for (const u of s.units) if (u.owner === NEUTRAL && !u.roams) {
    u.hp = Math.min(100, u.hp + 10); u.fortified = 2; u.attacksLeft = 1;
    if (steel && u.type === 'warrior') u.type = 'spearman';
  }
  if ((s.turn - 1) % ageLength(s) === 0 && s.turn > 1 && s.turn - 1 <= 5 * ageLength(s)) ageAwards(s);
  if (s.turn > (s.endless ? TURN_CAP : s.maxTurns)) {
    s.over = true; s.victory = 'fame';
    let best = -1; s.winner = null;
    for (const p of s.players) if (p.alive) { const f = fame(s, p.id); if (f > best) { best = f; s.winner = p.id; } }
  }
}

export function endTurn(s: State): void {
  const n = s.players.length, from = s.current;
  let rounded = false;
  for (let k = 1; k <= n; k++) {
    const next = (from + k) % n;
    if (!s.players[next].alive) continue;
    s.current = next;
    if (next <= from && !rounded) { rounded = true; newRound(s); }
    if (s.over) return;
    // the world's own round may have finished this player off
    if (!s.players[next].alive) continue;
    startTurn(s, next);
    for (const p of s.players) checkEliminated(s, p.id);
    return;
  }
}

