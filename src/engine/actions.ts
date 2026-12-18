import { IMPROVEMENTS, RESOURCE_IMPROVEMENT, TECHS, unitDefFor, type UnitDef } from './data';
import {
  atWar, cityAtI, cityById, hasTech, hostile, isCivilian, isOpenLand, isWater, isWoods, promoChoices, promoOwed, pushLog, raceOf, resourceVisible, ruleOf,
  tileOwner, unitById, unitDef,
} from './core';
import {
  captureCity, checkEliminated, completeItem, foundBlock, foundCity, itemBlock, itemCost, itemKey, removeUnit, waitBlock,
} from './city';
import { enter, fightCity, fightUnit, fought, gainXp } from './combat';
import { tilePrice } from './economy';
import { castBlock, castSpell, studyBlock } from './magic';
import { unitSlain } from './dread';
import { answerPact, giftGold, giftGoldBlock, offerPact, pactBlock, pactOfferFrom, remember } from './opinion';
import {
  setGovernment, adoptBlock, answerDeal, dealBlock, proposeTrade, tradeBlock, declareBlock, declareWar, gift, giftBlock, governBlock, makePeace, offerFrom, offerPeace, openRoute, peaceBlock, routeBlock, routeFrom,
} from './realm';
import { OPINION_SETTLED, POLICY_BY_ID, RACES, SETTLE_RANGE, policyCost, policyOpposite } from './data';
import { dist, idx, neighbors, within } from './grid';
import {
  attackBlock, cityAttackBlock, embarksOn, markExplored, previewAttack, previewCityAttack, previewStrike, reachable, strikeBlock, unitSight,
} from './rules';
import { endTurn, landTaken, techPath } from './turn';
import { checkVictory } from './victory';
import { NEUTRAL, type Action, type BuilderJob, type City, type Improvement, type State, type Strategic, type Tile, type Unit } from './types';

// ---------- builders ----------
/** Why a builder of this player cannot do this job on the tile, or null. */
export function jobBlock(s: State, pid: number, i: number, job: BuilderJob): string | null {
  const t = s.tiles[i];
  if (tileOwner(s, t) !== pid) return 'Outside your borders';
  if (cityAtI(s, i)) return 'This is the city centre';
  if (t.quarter) return 'A quarter stands here';
  const elf = ruleOf(s, pid) === 'forest';
  if (job === 'repair') return t.improvement && t.pillaged ? null : 'Nothing to repair';
  if (job === 'road') {
    if (!hasTech(s, pid, 'engineering')) return 'Needs Engineering';
    if (!isOpenLand(t)) return 'Roads need open land';
    return t.road ? 'Already a road' : null;
  }
  if (job === 'clear') {
    if (!t.feature) return 'Nothing to clear';
    if (t.feature === 'blightmoor') return 'Only Regrowth heals blightmoor';
    if (t.feature !== 'forest' && t.feature !== 'jungle' && t.feature !== 'marsh') return `${t.feature === 'oasis' ? 'An oasis' : t.feature === 'reef' ? 'A reef' : 'Ash'} cannot be cleared`;
    if (!hasTech(s, pid, 'woodcraft')) return 'Needs Woodcraft';
    if (t.feature === 'forest' && elf) return 'Wood Elves never clear forest';
    return null;
  }
  const d = IMPROVEMENTS[job];
  if (!d) return 'Unknown improvement';
  if (t.feature === 'blightmoor') return 'Blightmoor smothers anything built here';
  if (t.feature === 'oasis') return 'An oasis cannot be built on';
  if (!hasTech(s, pid, d.tech)) return `Needs ${TECHS[d.tech].name}`;
  const res = t.resource && resourceVisible(s, pid, t) ? t.resource : undefined;
  if (t.improvement && !(res && RESOURCE_IMPROVEMENT[res] === job && t.improvement !== job)) return t.improvement === job ? 'Already built' : 'Already improved';
  // ash is ground to build on, not a thing to clear
  const clearGround = !t.feature || t.feature === 'ashfield' || (elf && t.feature === 'forest');
  if (res) {
    if (RESOURCE_IMPROVEMENT[res] === job) return job === 'camp' || clearGround || isWater(t) ? null : 'Clear the ground first';
    if (!(job === 'lumbercamp' && isWoods(t))) return `This tile needs a ${IMPROVEMENTS[RESOURCE_IMPROVEMENT[res]].name.toLowerCase()}`;
  }
  switch (job as Improvement) {
    case 'farm':
      if (t.terrain !== 'grassland' && t.terrain !== 'plains') return 'Farms need grassland or plains';
      if (t.hills) return 'Too steep to farm';
      return clearGround ? null : 'Clear the ground first';
    case 'mine':
      if (t.terrain === 'mountain') return ruleOf(s, pid) === 'mountains' ? null : 'Only Dwarves mine mountains';
      if (!t.hills) return 'Mines need hills';
      return clearGround ? null : 'Clear the ground first';
    case 'lumbercamp': return isWoods(t) ? null : 'Needs forest or jungle';
    default: return `Needs ${Object.entries(RESOURCE_IMPROVEMENT).filter(([, v]) => v === job).map(([k]) => k).join(' or ')}`;
  }
}
export const BUILDER_JOBS: BuilderJob[] = ['farm', 'mine', 'lumbercamp', 'pasture', 'camp', 'quarry', 'plantation', 'boats', 'well', 'road', 'clear', 'repair'];
export const jobsHere = (s: State, u: Unit) => BUILDER_JOBS.filter((j) => !jobBlock(s, u.owner, idx(s, u.x, u.y), j));

// ---------- other queries ----------
export function upgradeCost(s: State, u: Unit): number | null {
  const to = unitDef(s, u).upgradesTo;
  return to ? Math.ceil(unitDefFor(raceOf(s, u.owner), to).cost / 2) : null;
}
export function upgradeBlock(s: State, u: Unit): string | null {
  const d = unitDef(s, u);
  if (!d.upgradesTo) return 'No upgrade for this unit';
  const p = s.players[u.owner];
  const nd = unitDefFor(p.race, d.upgradesTo);
  if (nd.tech && !p.techs.includes(nd.tech)) return `Needs ${TECHS[nd.tech].name}`;
  if (tileOwner(s, s.tiles[idx(s, u.x, u.y)]) !== u.owner) return 'Only inside your borders';
  if (u.moves <= 0) return 'No moves left';
  if (u.embarked) return 'Not while embarked';
  if (p.gold < upgradeCost(s, u)!) return `Needs ${upgradeCost(s, u)} gold`;
  if (nd.needs) for (const k in nd.needs) if (p.stock[k as Strategic] < nd.needs[k as Strategic]!) return `Needs ${nd.needs[k as Strategic]} ${k}`;
  return null;
}
export function pillageBlock(s: State, u: Unit): string | null {
  const d = unitDef(s, u);
  if (isCivilian(u)) return 'Civilians cannot pillage';
  if (d.cls === 'scout' && !d.canPillage) return 'Scouts cannot pillage';
  if (u.moves <= 0) return 'No moves left';
  const i = idx(s, u.x, u.y);
  const t = s.tiles[i];
  const o = tileOwner(s, t);
  if (o === undefined || o === u.owner) return 'Nothing of an enemy here';
  if (!hostile(s, u.owner, o)) return 'You are at peace: declare war first';
  if (cityAtI(s, i)) return 'Nothing to pillage';
  if ((!t.improvement && !t.quarter) || t.pillaged) return 'Nothing to pillage';
  return null;
}
/** Why this city cannot claim the tile for gold, leaving the price aside; or null. */
export function claimBlock(s: State, c: City, x: number, y: number): string | null {
  if (!Number.isInteger(x) || !Number.isInteger(y)) return 'No such tile';
  const i = idx(s, x, y);
  if (s.tiles[i].city !== undefined) return 'Already owned';
  if (dist(s, c.x, c.y, x, y) > 3) return 'Too far from the city';
  return neighbors(s, i).some((n) => s.tiles[n].city === c.id) ? null : 'Must touch the city’s land';
}
export function rushCost(s: State, c: City): number | null {
  const item = c.queue[0];
  if (!item || (item.kind === 'unit' && item.id === 'settler') || (item.kind === 'wonder' && item.id === 'greatwork')) return null;
  const left = itemCost(s, c, item) - (c.progress[itemKey(item)] ?? 0);
  return Math.max(1, left) * (item.kind === 'quarter' || item.kind === 'wonder' ? 4 : 3);
}

const NOT_YOURS = 'Not yours to command';
function ownUnit(s: State, id: number): Unit | string {
  const u = unitById(s, id);
  return !u ? 'No such unit' : u.owner !== s.current ? NOT_YOURS : u;
}
function ownCity(s: State, id: number): City | string {
  const c = cityById(s, id);
  return !c ? 'No such city' : c.owner !== s.current ? NOT_YOURS : c;
}

/** The reason an action is not legal right now, or null if it is. */
export function canDo(s: State, a: Action): string | null {
  if (s.over) return 'The match is over';
  const p = s.players[s.current];
  switch (a.type) {
    case 'endTurn': return null;
    case 'move': {
      const u = ownUnit(s, a.unit); if (typeof u === 'string') return u;
      if (!Number.isInteger(a.x) || !Number.isInteger(a.y)) return 'No such tile';
      return reachable(s, u).has(idx(s, a.x, a.y)) ? null : 'Cannot move there';
    }
    case 'attack': {
      const u = ownUnit(s, a.unit); if (typeof u === 'string') return u;
      const d = unitById(s, a.target); if (!d) return 'No such unit';
      return attackBlock(s, u, d);
    }
    case 'attackCity': {
      const u = ownUnit(s, a.unit); if (typeof u === 'string') return u;
      const c = cityById(s, a.city); if (!c) return 'No such city';
      return cityAttackBlock(s, u, c);
    }
    case 'strike': {
      const c = ownCity(s, a.city); if (typeof c === 'string') return c;
      const d = unitById(s, a.target); if (!d) return 'No such unit';
      return strikeBlock(s, c, d);
    }
    case 'found': {
      const u = ownUnit(s, a.unit); if (typeof u === 'string') return u;
      if (u.type !== 'settler') return 'Only settlers found cities';
      if (u.moves <= 0) return 'No moves left';
      return foundBlock(s, u.owner, u.x, u.y);
    }
    case 'work': {
      const u = ownUnit(s, a.unit); if (typeof u === 'string') return u;
      if (u.type !== 'builder') return 'Only builders can do that';
      if (u.moves <= 0) return 'No moves left';
      return jobBlock(s, u.owner, idx(s, u.x, u.y), a.job);
    }
    case 'pillage': { const u = ownUnit(s, a.unit); return typeof u === 'string' ? u : pillageBlock(s, u); }
    case 'upgrade': { const u = ownUnit(s, a.unit); return typeof u === 'string' ? u : upgradeBlock(s, u); }
    case 'promote': {
      const u = ownUnit(s, a.unit); if (typeof u === 'string') return u;
      if (!promoOwed(u)) return 'No promotion earned';
      return promoChoices(s, u).some((x) => x.id === a.promo) ? null : 'Not offered';
    }
    case 'disband': { const u = ownUnit(s, a.unit); return typeof u === 'string' ? u : null; }
    case 'explore': { const u = ownUnit(s, a.unit); return typeof u === 'string' ? u : isCivilian(u) ? 'Settlers and builders do not explore' : null; }
    case 'rest': { const u = ownUnit(s, a.unit); return typeof u === 'string' ? u : u.hp >= 100 ? 'Already at full health' : null; }
    case 'sleep': { const u = ownUnit(s, a.unit); return typeof u === 'string' ? u : a.guard && isCivilian(u) ? 'Only soldiers fortify' : null; }
    case 'wake': { const u = ownUnit(s, a.unit); return typeof u === 'string' ? u : u.asleep ? null : 'Already awake'; }
    case 'queue': {
      const c = ownCity(s, a.city); if (typeof c === 'string') return c;
      if (c.queue.length >= 5) return 'The queue is full';
      if (!a.item || !['unit', 'building', 'quarter', 'repair', 'wonder'].includes(a.item.kind)) return 'Unknown item';
      if (a.item.kind === 'unit' && !unitDefFor(null, a.item.id)) return 'Unknown unit';
      return itemBlock(s, c, a.item);
    }
    case 'unqueue': {
      const c = ownCity(s, a.city); if (typeof c === 'string') return c;
      return Number.isInteger(a.index) && a.index >= 0 && a.index < c.queue.length ? null : 'No such item';
    }
    case 'reorder': {
      const c = ownCity(s, a.city); if (typeof c === 'string') return c;
      const ok = (n: number) => Number.isInteger(n) && n >= 0 && n < c.queue.length;
      return ok(a.from) && ok(a.to) ? null : 'No such item';
    }
    case 'rush': {
      const c = ownCity(s, a.city); if (typeof c === 'string') return c;
      const cost = rushCost(s, c);
      if (!c.queue.length) return 'Nothing to rush';
      if (cost === null) return c.queue[0].kind === 'wonder' ? 'The Great Work cannot be rushed' : 'Settlers cannot be rushed';
      if (a.mana && p.race !== 'darkelves') return 'Only Dark Elves rush with mana';
      const item = c.queue[0];
      const extra = a.mana && item.kind === 'unit' ? unitDefFor(p.race, item.id).manaCost ?? 0 : 0;
      if ((a.mana ? p.mana : p.gold) < cost + extra) return `Needs ${cost + extra} ${a.mana ? 'mana' : 'gold'}`;
      return itemBlock(s, c, item, c.queue.slice(1)) ?? waitBlock(s, c, item);
    }
    case 'focus': {
      const c = ownCity(s, a.city); if (typeof c === 'string') return c;
      return ['balanced', 'food', 'production', 'gold'].includes(a.focus) ? null : 'Unknown focus';
    }
    case 'buyTile': {
      const c = ownCity(s, a.city); if (typeof c === 'string') return c;
      const why = claimBlock(s, c, a.x, a.y); if (why) return why;
      const i = idx(s, a.x, a.y);
      return p.gold < tilePrice(s, c, i) ? `Needs ${tilePrice(s, c, i)} gold` : null;
    }
    case 'cast': return castBlock(s, s.current, a.spell, a.x, a.y);
    case 'research':
      if (!TECHS[a.tech]) return 'No such tech';
      return p.techs.includes(a.tech) ? 'Already known' : null;
    case 'trade': return tradeBlock(s, s.current, a.player, a.give, a.get);
    case 'deal': return dealBlock(s, a.player, s.current, a.accept);
    case 'declareWar': return declareBlock(s, s.current, a.player);
    case 'peace': return peaceBlock(s, s.current, a.player);
    case 'answer': return offerFrom(s, a.player, s.current) && s.players[a.player]?.alive && atWar(s, a.player, s.current) ? null : 'No offer from them';
    case 'gift': return giftBlock(s, s.current, cityById(s, a.city));
    case 'study': {
      const why = studyBlock(s, s.current, a.spell);
      return why ?? (p.study === a.spell ? 'Already being studied' : null);
    }
    case 'giftGold': return giftGoldBlock(s, s.current, a.player, a.gold);
    case 'pact': return pactBlock(s, s.current, a.player);
    case 'pactAnswer': return Number.isInteger(a.player) && s.players[a.player]?.alive && pactOfferFrom(s, a.player, s.current) && !atWar(s, a.player, s.current) ? null : 'No offer from them';
    case 'adopt': return adoptBlock(s, s.current, a.policy);
    case 'govern': return governBlock(s, s.current, a.government);
    case 'route': return routeBlock(s, s.current, cityById(s, a.from), cityById(s, a.to));
    case 'unroute': { const c = ownCity(s, a.from); if (typeof c === 'string') return c; return routeFrom(s, c.id) ? null : 'No route to end'; }
    default: return 'Unknown action';
  }
}

/** Applies a legal action to the state and returns it. Throws, changing nothing, if the action is not legal. */
export function applyAction(s: State, a: Action): State {
  const why = canDo(s, a);
  if (why) throw new Error(why);
  const p = s.players[s.current];
  const me = s.current;
  switch (a.type) {
    case 'endTurn': endTurn(s); break;
    case 'move': {
      const u = unitById(s, a.unit)!;
      const i = idx(s, a.x, a.y);
      const left = reachable(s, u).get(i)!;
      u.moves = left; u.moved = true; u.fortified = 0; delete u.asleep; delete u.resting; delete u.guard;
      enter(s, u, i);
      break;
    }
    case 'attack': fightUnit(s, unitById(s, a.unit)!, unitById(s, a.target)!); break;
    case 'attackCity': fightCity(s, unitById(s, a.unit)!, cityById(s, a.city)!); break;
    case 'strike': {
      const c = cityById(s, a.city)!, t = unitById(s, a.target)!;
      const pv = previewStrike(s, c, t);
      c.struck = true;
      fought(s, c.owner, t.owner);
      t.hp -= pv.toDefender;
      if (t.hp <= 0) { removeUnit(s, t); unitSlain(s, t, c.owner); checkEliminated(s, t.owner); } else gainXp(s, t, 2);
      break;
    }
    case 'found': {
      const u = unitById(s, a.unit)!;
      removeUnit(s, u);
      const c = foundCity(s, u.owner, u.x, u.y);
      pushLog(s, `${c.name} founded`, c.x, c.y, u.owner);
      // a city raised within 4 tiles of another realm's land is not forgotten
      const near = new Set<number>();
      for (const i of within(s, c.x, c.y, SETTLE_RANGE)) { const o = tileOwner(s, s.tiles[i]); if (o !== undefined && o !== NEUTRAL && o !== u.owner) near.add(o); }
      for (const o of [...near].sort((x, y) => x - y)) {
        remember(s, o, u.owner, 'settled', OPINION_SETTLED);
        pushLog(s, `The ${RACES[s.players[u.owner].race].name} have founded ${c.name} close to your border`, c.x, c.y, o);
      }
      break;
    }
    case 'work': {
      const u = unitById(s, a.unit)!;
      const i = idx(s, u.x, u.y);
      const t: Tile = s.tiles[i];
      u.moves = 0; u.moved = true;
      if (a.job === 'repair') { delete t.pillaged; break; }
      if (a.job === 'road') t.road = true;
      else if (a.job === 'clear') {
        if (isWoods(t)) {
          const near = s.cities.filter((c) => c.owner === u.owner).sort((x, y) => dist(s, x.x, x.y, u.x, u.y) - dist(s, y.x, y.y, u.x, u.y) || x.id - y.id)[0];
          if (near && near.queue.length) {
            const key = itemKey(near.queue[0]);
            near.progress[key] = Math.min(itemCost(s, near, near.queue[0]), (near.progress[key] ?? 0) + (t.feature === 'jungle' ? 30 : 20));
          }
        }
        delete t.feature;
        if (t.improvement === 'lumbercamp') { delete t.improvement; delete t.pillaged; }
      } else t.improvement = a.job;
      u.charges = (u.charges ?? 1) - 1;
      if (u.charges <= 0) removeUnit(s, u);
      break;
    }
    case 'pillage': {
      const u = unitById(s, a.unit)!;
      const d = unitDef(s, u);
      const i = idx(s, u.x, u.y);
      const t = s.tiles[i];
      t.pillaged = true;
      if (t.quarter) {
        const c = cityById(s, t.city!)!;
        const q = c.quarters.find((x) => idx(s, x.x, x.y) === i);
        if (q) q.pillaged = true;
      }
      u.hp = Math.min(100, u.hp + 25);
      fought(s, u.owner, tileOwner(s, t)!);
      if (d.freePillage) p.gold += 50; else { u.moves = 0; u.moved = true; }
      break;
    }
    case 'upgrade': {
      const u = unitById(s, a.unit)!;
      const nd = unitDefFor(p.race, unitDef(s, u).upgradesTo!);
      p.gold -= upgradeCost(s, u)!;
      if (nd.needs) for (const k in nd.needs) p.stock[k as Strategic] -= nd.needs[k as Strategic]!;
      u.type = nd.type; u.moves = 0; u.moved = true;
      break;
    }
    case 'promote': {
      const u = unitById(s, a.unit)!;
      u.promos.push(a.promo);
      u.hp = Math.min(100, u.hp + 50);
      break;
    }
    case 'disband': { removeUnit(s, unitById(s, a.unit)!, true); checkEliminated(s, s.current); break; }
    case 'sleep': { const u = unitById(s, a.unit)!; u.asleep = true; delete u.exploring; delete u.resting; if (a.guard) u.guard = true; else delete u.guard; break; }
    case 'wake': { const u = unitById(s, a.unit)!; delete u.asleep; delete u.resting; delete u.guard; break; }
    case 'rest': { const u = unitById(s, a.unit)!; u.asleep = true; u.resting = true; u.guard = true; delete u.exploring; break; }
    case 'explore': { const u = unitById(s, a.unit)!; if (a.on) { u.exploring = true; delete u.asleep; delete u.resting; delete u.guard; } else delete u.exploring; break; }
    case 'cast': castSpell(s, s.current, a.spell, a.x, a.y); for (const pl of s.players) checkEliminated(s, pl.id); break;
    case 'queue': {
      const c = cityById(s, a.city)!;
      const item = a.item.kind === 'quarter' ? { ...a.item, x: idx(s, a.item.x, a.item.y) % s.w, y: Math.floor(idx(s, a.item.x, a.item.y) / s.w) } : { ...a.item };
      if (a.front) c.queue.unshift(item); else c.queue.push(item);
      break;
    }
    case 'unqueue': cityById(s, a.city)!.queue.splice(a.index, 1); break;
    case 'reorder': {
      const c = cityById(s, a.city)!;
      const [item] = c.queue.splice(a.from, 1);
      c.queue.splice(a.to, 0, item);
      break;
    }
    case 'rush': {
      const c = cityById(s, a.city)!;
      const cost = rushCost(s, c)!;
      if (a.mana) p.mana -= cost; else p.gold -= cost;
      completeItem(s, c);
      break;
    }
    case 'focus': cityById(s, a.city)!.focus = a.focus; break;
    case 'buyTile': {
      const c = cityById(s, a.city)!;
      const i = idx(s, a.x, a.y);
      p.gold -= tilePrice(s, c, i);
      s.tiles[i].city = c.id;
      landTaken(s, c, [i]);
      break;
    }
    case 'trade': proposeTrade(s, s.current, a.player, a.give, a.get); break;
    case 'deal': answerDeal(s, a.player, s.current, a.accept); break;
    case 'declareWar': declareWar(s, s.current, a.player); break;
    case 'peace': offerPeace(s, s.current, a.player); break;
    case 'answer':
      if (a.accept) makePeace(s, s.current, a.player);
      else {
        for (const o of s.offers) if (o.from === a.player && o.to === s.current) o.refused = true;
        pushLog(s, 'Your offer of peace was refused', undefined, undefined, a.player);
      }
      break;
    case 'gift': gift(s, s.current, cityById(s, a.city)!); break;
    case 'study': p.study = a.spell; break;
    case 'giftGold': giftGold(s, s.current, a.player, a.gold); break;
    case 'pact': offerPact(s, s.current, a.player); break;
    case 'pactAnswer': answerPact(s, a.player, s.current, a.accept); break;
    case 'adopt':
      p.culture -= policyCost(p.policies.length);
      p.policies.push(a.policy);
      pushLog(s, `Policy adopted: ${POLICY_BY_ID[a.policy].name}`, undefined, undefined, s.current);
      { const opp = policyOpposite(a.policy); if (opp) pushLog(s, `${POLICY_BY_ID[opp].name} is now closed to your realm`, undefined, undefined, s.current); }
      break;
    case 'govern': setGovernment(s, s.current, a.government); break;
    case 'route': openRoute(s, s.current, cityById(s, a.from)!, cityById(s, a.to)!); break;
    case 'unroute': s.routes = s.routes.filter((r) => r.from !== a.from); break;
    case 'research': {
      const path = techPath(s, s.current, a.tech);
      p.research = path[0]; p.path = path.slice(1);
      break;
    }
  }
  // anyone may have been handed a victory by this action; the actor is checked first, then the rest in turn order
  for (let k = 0; k < s.players.length && !s.over; k++) checkVictory(s, (me + k) % s.players.length);
  return s;
}
