import {
  ALLY_AT, ALLY_FAME, FRIEND_AT, POLICY_FAME, WONDER_BY_ID, WONDER_FAME,
  buildingDefFor, IMPROVEMENTS, QUARTERS, CITADEL_TAX, RESOURCE_IMPROVEMENT, RESOURCE_KIND, RESOURCE_NAME, STRATEGICS, unitDefFor, zeroYields,
  DEEP_WOOD_BONUS, RANGE_BONUS, RESTLESS_AT, RESTLESS_PENALTY, SUPPLY_EVERY, TURMOIL_CONTENT,
  type Yields,
} from './data';
import { cityById, hasGov, hasPolicy, hostile, hasTech, isMilitary, isWater, isWoods, pushGroup, pushLog, raceOf, resourceVisible, ruleOf, tileOwner, unitDef } from './core';
import { leastTainted } from './dread';
import { dist, idx, neighbors, within } from './grid';
import { NEUTRAL, type Route, type City, type CityQuarter, type Resource, type State, type Strategic, type Tile, type Unit, type YieldKey } from './types';

/** What a worked tile gives its city. */
export function tileYield(s: State, owner: number, t: Tile): Yields {
  const y = zeroYields();
  const rule = ruleOf(s, owner);
  switch (t.terrain) {
    case 'grassland': y.food = 2; break;
    case 'plains': y.food = 1; y.production = 1; break;
    case 'tundra': y.food = 1; break;
    case 'coast': y.food = 1; y.gold = 1; break;
    case 'ocean': y.food = 1; break;
    case 'mountain':
      if (t.volcano) y.production = rule === 'mountains' ? 4 : 3;
      else if (rule === 'mountains') y.production = 2;
      break;
    default: break; // desert, glacier and pack ice give nothing
  }
  switch (t.feature) {
    case 'forest': y.food = 1; y.production = 1; break;
    case 'marsh': y.food = 1; y.production = 0; if (rule === 'amphibious') { y.food += 1; y.production += 1; } break;
    case 'jungle': y.food = 2; y.production = 0; break;
    case 'oasis': y.food = 3; y.production = 0; y.gold += 1; break;
    case 'ashfield': y.food = 0; y.production = 2; break;
    case 'reef': y.production += 1; break;
    case 'blightmoor': y.food = 0; y.production = 0; y.mana += 1; break;
    default: break;
  }
  if (t.hills) y.production += 1;
  if (t.river) y.gold += 1;
  if ((t.regrown ?? 0) >= s.turn) y.food += 1;
  // blightmoor smothers whatever was built on it
  if (t.improvement && !t.pillaged && t.feature !== 'blightmoor') {
    const imp = IMPROVEMENTS[t.improvement].yields;
    for (const k in imp) y[k as YieldKey] += imp[k as YieldKey]!;
    if (t.improvement === 'farm' && t.resource === 'grain') y.food += 1;
    if (t.improvement === 'mine' && t.resource === 'gems') y.gold += 1;
    if (t.improvement === 'boats' && t.resource === 'pearls') y.gold += 2;
  }
  return y;
}

/** A mountain that touches at least two other mountains is part of a range. */
export const isRange = (s: State, i: number) => s.tiles[i].terrain === 'mountain' && neighbors(s, i).filter((n) => s.tiles[n].terrain === 'mountain').length >= 2;
/** A forest or jungle that touches at least two other such tiles is deep wood. */
export const isDeepWood = (s: State, i: number) => isWoods(s.tiles[i]) && neighbors(s, i).filter((n) => isWoods(s.tiles[n])).length >= 2;

/** What an improvement gains from what stands around it: [yield, amount, why], or null. */
export function improvementBonus(s: State, owner: number, i: number): [YieldKey, number, string] | null {
  const t = s.tiles[i];
  if (!t.improvement || t.pillaged) return null;
  const beside = (q: CityQuarter['type']) => neighbors(s, i).some((n) => s.tiles[n].quarter === q && !s.tiles[n].pillaged);
  switch (t.improvement) {
    case 'farm':
      return hasTech(s, owner, 'irrigation') && neighbors(s, i).filter((n) => s.tiles[n].improvement === 'farm' && !s.tiles[n].pillaged).length >= 2 ? ['food', 1, 'Farms side by side'] : null;
    case 'mine': case 'quarry': return beside('forge') ? ['production', 1, 'Beside a Forge'] : null;
    case 'lumbercamp':
      return hasTech(s, owner, 'engineering') && (t.river || neighbors(s, i).some((n) => s.tiles[n].river)) ? ['production', 1, 'Timber by river'] : null;
    case 'pasture': return beside('garrison') ? ['production', 1, 'Beside a Garrison'] : null;
    default: return null;
  }
}
/** What the tile at i gives the city that works it: its own yield and what its improvement gains from its neighbours. */
export function tileYieldAt(s: State, owner: number, i: number): Yields {
  const y = tileYield(s, owner, s.tiles[i]);
  const b = improvementBonus(s, owner, i);
  if (b) y[b[0]] += b[1];
  return y;
}

export function quarterLimit(s: State, c: City): number {
  const per = ruleOf(s, c.owner) === 'quarters' ? 2 : 3;
  return 1 + Math.floor((c.size - 1) / per);
}

/** Adjacency bonus a quarter of this type would earn on tile i for city c (already rounded down). */
export function adjacency(s: State, c: City, type: CityQuarter['type'], i: number): number {
  let n = 0;
  const centre = idx(s, c.x, c.y);
  for (const ni of neighbors(s, i)) {
    const t = s.tiles[ni];
    const q = t.quarter && cityQuarterAt(s, ni) ? t.quarter : undefined;
    switch (type) {
      case 'academy':
        if (t.terrain === 'mountain' || t.terrain === 'glacier') n += 1 + (isRange(s, ni) ? RANGE_BONUS : 0);
        else if (t.feature === 'forest' || t.feature === 'jungle') n += 0.5 + (isDeepWood(s, ni) ? DEEP_WOOD_BONUS : 0);
        break;
      case 'market': if (t.river || t.feature === 'oasis') n += 1; if (q === 'harbour') n += 1; else if (q) n += 0.5; break;
      case 'forge':
        if (t.volcano) n += 2;
        else if (t.improvement === 'mine' || t.improvement === 'quarry' || t.feature === 'ashfield') n += 1;
        else if (t.hills) n += 0.5;
        if (isRange(s, ni)) n += RANGE_BONUS;
        break;
      case 'sanctum':
        if (t.feature === 'marsh' || t.feature === 'jungle' || t.feature === 'blightmoor' || t.resource === 'crystal') n += 1;
        else if (t.feature === 'forest') n += 0.5 + (isDeepWood(s, ni) ? DEEP_WOOD_BONUS : 0);
        break;
      case 'plaza': {
        // wonders stand in the city centre: a Plaza beside it gains from each
        const o = ni === centre ? c : s.cities.find((k) => idx(s, k.x, k.y) === ni);
        if (q || o) n += 1;
        if (o) n += (o.wonders ?? []).length;
        break;
      }
      case 'harbour': if (t.resource === 'fish' || t.resource === 'pearls' || t.feature === 'reef' || ni === centre) n += 1; break;
      default: break;
    }
  }
  return Math.floor(n);
}
/** City strength a Garrison quarter on tile i would add: +2 for each adjacent hills or mountain tile. */
export function garrisonAdjacency(s: State, i: number): number {
  let n = 0;
  for (const ni of neighbors(s, i)) if (s.tiles[ni].hills || s.tiles[ni].terrain === 'mountain') n += 2;
  return n;
}
/** City strength from the city's Garrison quarter and the ground around it. */
export function garrisonStrength(s: State, c: City): number {
  const q = c.quarters.find((x) => x.type === 'garrison' && !x.pillaged);
  return q ? garrisonAdjacency(s, idx(s, q.x, q.y)) : 0;
}
/** What a quarter of this type would give on tile i: its base yield and its surroundings there. */
export function quarterPreview(s: State, c: City, type: CityQuarter['type'], i: number): { key: YieldKey | 'strength'; n: number } {
  if (type === 'garrison') return { key: 'strength', n: garrisonAdjacency(s, i) };
  const d = QUARTERS[type];
  const key = d.yieldKey!;
  return { key, n: (d.base[key] ?? 0) + adjacency(s, c, type, i) };
}
function cityQuarterAt(s: State, i: number): boolean {
  const t = s.tiles[i];
  return t.quarter !== undefined && t.city !== undefined;
}

export const hasFreshWater = (s: State, c: City) => {
  const i = idx(s, c.x, c.y);
  return !!s.tiles[i].river || neighbors(s, i).some((n) => s.tiles[n].river || s.tiles[n].feature === 'oasis');
};
/** True when a volcano stands within 2 tiles of this city. */
export const nearVolcano = (s: State, c: City) => within(s, c.x, c.y, 2).some((i) => !!s.tiles[i].volcano);
/** True when an oasis lies in this city's borders. */
export const hasOasis = (s: State, c: City) => cityTiles(s, c).some((i) => s.tiles[i].feature === 'oasis');
export const isCoastal = (s: State, c: City) => neighbors(s, idx(s, c.x, c.y)).some((n) => isWater(s.tiles[n]));

/** Tiles this city owns (within 3 of it). */
export function cityTiles(s: State, c: City): number[] {
  return within(s, c.x, c.y, 3).filter((i) => s.tiles[i].city === c.id);
}

export interface Housing { total: number; lines: [string, number][] }
export function housing(s: State, c: City): Housing {
  const lines: [string, number][] = [['Base', 2]];
  const fresh = hasFreshWater(s, c);
  if (fresh) lines.push(['Fresh water', 3]);
  else if (isCoastal(s, c)) lines.push(['Coast', 1]);
  let farms = 0;
  for (const i of cityTiles(s, c)) {
    const t = s.tiles[i];
    if (t.improvement && !t.pillaged && IMPROVEMENTS[t.improvement].housing) farms += IMPROVEMENTS[t.improvement].housing!;
  }
  if (farms) lines.push(['Farms, pastures and boats', farms]);
  const race = raceOf(s, c.owner);
  for (const id of c.buildings) {
    const d = buildingDefFor(race, id);
    let h = d.housing ?? 0;
    if (id === 'aqueduct' && !fresh) h = 4;
    if (d.quarter && !activeQuarter(c, d.quarter)) h = 0;
    if (h) lines.push([d.name, h]);
  }
  for (const id of c.wonders ?? []) if (WONDER_BY_ID[id].housing) lines.push([WONDER_BY_ID[id].name, WONDER_BY_ID[id].housing!]);
  return { total: Math.floor(lines.reduce((n, l) => n + l[1], 0)), lines };
}
/** How a city-state regards a player: an ally has the most influence of anyone, and at least 60. */
export function standing(s: State, c: City, pid: number): 'ally' | 'friend' | 'none' {
  if (!c.state || c.owner !== NEUTRAL || pid === NEUTRAL) return 'none';
  const mine = c.state.influence[pid] ?? 0;
  if (mine < FRIEND_AT) return 'none';
  if (mine >= ALLY_AT && c.state.influence.every((v, k) => k === pid || v < mine || (v === mine && c.state!.ally === pid))) return 'ally';
  return 'friend';
}
const STATE_GIFT: Record<string, [YieldKey, number, number]> = { trade: ['gold', 2, 5], lore: ['lore', 2, 4], arms: ['production', 1, 2], arcane: ['mana', 2, 4] };
/** What a trade route earns its owner each turn. Raiders or thralls near either end stop it. */
export function routeYield(s: State, r: Route): { gold: number; lore: number; raided: boolean } {
  const from = cityById(s, r.from), to = cityById(s, r.to);
  if (!from || !to) return { gold: 0, lore: 0, raided: false };
  if (s.units.some((u) => u.roams && (dist(s, u.x, u.y, from.x, from.y) <= 2 || dist(s, u.x, u.y, to.x, to.y) <= 2))) return { gold: 0, lore: 0, raided: true };
  const foreign = to.owner !== r.owner;
  const oasis = hasOasis(s, from) || hasOasis(s, to) ? 1 : 0;
  const gold = 2 + Math.floor(dist(s, from.x, from.y, to.x, to.y) / 3) + (foreign ? 2 : 0) + (hasPolicy(s, r.owner, 'caravans') ? 1 : 0) + oasis;
  return { gold, lore: foreign && to.owner !== NEUTRAL ? 1 : 0, raided: false };
}
export const activeQuarter = (c: City, type: CityQuarter['type']) => c.quarters.some((q) => q.type === type && !q.pillaged);

/** Distinct luxuries a player has improved and can see. */
export function luxuries(s: State, pid: number): Resource[] {
  const out = new Set<Resource>();
  for (const c of s.cities) {
    if (c.owner !== pid) continue;
    for (const i of cityTiles(s, c)) {
      const t = s.tiles[i];
      if (t.resource && RESOURCE_KIND[t.resource] === 'luxury' && t.improvement && !t.pillaged) out.add(t.resource);
    }
  }
  return [...out].sort();
}

export interface Content { need: number; supply: number; balance: number; lines: [string, number][] }
/** Contentment for each of a player's cities. Each luxury serves the four neediest cities. */
/** True for the turns after a change of government. */
export const inTurmoil = (s: State, pid: number) => pid !== NEUTRAL && (s.players[pid].turmoilUntil ?? 0) >= s.turn;
/** True while a city's loyalty is low enough to cost it yields. */
export const cityRestless = (c: City) => c.owner !== NEUTRAL && c.loyalty < RESTLESS_AT;
export function contentment(s: State, pid: number): Map<number, Content> {
  const out = new Map<number, Content>();
  const cities = s.cities.filter((c) => c.owner === pid);
  const race = raceOf(s, pid);
  // once the Citadel stands, the least tainted realm is the calmer for it
  const untainted = s.dark.city !== undefined && leastTainted(s, pid);
  for (const c of cities) {
    const need = Math.floor(Math.max(0, c.size - 2) / 2);
    const lines: [string, number][] = [];
    for (const id of c.buildings) {
      const d = buildingDefFor(race, id);
      if (d.contentment && (!d.quarter || activeQuarter(c, d.quarter))) lines.push([d.name, d.contentment]);
    }
    if (hasGov(s, pid, 'republic') && s.wars.some((w) => w.a === pid)) lines.push(['Republic: a war you declared', -1]);
    if (inTurmoil(s, pid)) lines.push(['Turmoil', -TURMOIL_CONTENT]);
    if (untainted) lines.push(['Untainted by dread', 1]);
    const supply = lines.reduce((n, l) => n + l[1], 0);
    out.set(c.id, { need, supply, balance: supply - need, lines });
  }
  for (const lux of luxuries(s, pid)) {
    const order = cities.slice().sort((a, b) => out.get(a.id)!.balance - out.get(b.id)!.balance || a.id - b.id).slice(0, 4);
    for (const c of order) {
      const e = out.get(c.id)!;
      e.supply++; e.balance++;
      const line = e.lines.find((l) => l[0] === 'Luxuries');
      if (line) line[1]++; else e.lines.push(['Luxuries', 1]);
    }
  }
  return out;
}
export const RESTLESS_AFTER = 15;
export const isRestless = (s: State, pid: number) => ruleOf(s, pid) === 'restless' && s.turn - s.players[pid].foughtTurn >= RESTLESS_AFTER;

export interface CityYields {
  total: Yields;
  lines: Record<YieldKey, [string, number][]>;
  worked: number[];
  /** Percentage change applied to every yield (contentment, restlessness, difficulty). */
  percent: number;
  percentLines: [string, number][];
  content: Content;
  unrest: boolean;
  /** Loyalty below 30: a quarter of every yield is lost. */
  restless: boolean;
  /** A changed government: no culture or lore. */
  turmoil: boolean;
}

const WEIGHTS: Record<City['focus'], Yields> = {
  balanced: { food: 1.1, production: 1, gold: 0.6, lore: 1, culture: 0.6, mana: 0.6 },
  food: { food: 3, production: 1, gold: 0.5, lore: 1, culture: 0.5, mana: 0.5 },
  production: { food: 1, production: 3, gold: 0.5, lore: 1, culture: 0.5, mana: 0.5 },
  gold: { food: 1, production: 1, gold: 3, lore: 1, culture: 0.5, mana: 0.5 },
};

export function cityYields(s: State, c: City, contentMap?: Map<number, Content>): CityYields {
  const lines = { food: [], production: [], gold: [], lore: [], culture: [], mana: [] } as CityYields['lines'];
  const add = (k: YieldKey, label: string, n: number) => {
    if (!n) return;
    const l = lines[k].find((x) => x[0] === label);
    if (l) l[1] += n; else lines[k].push([label, n]);
  };
  const neutral = c.owner === NEUTRAL;
  const race = raceOf(s, c.owner);
  const rule = ruleOf(s, c.owner);
  const centreI = idx(s, c.x, c.y);
  const cy = tileYield(s, c.owner, s.tiles[centreI]);
  add('food', 'City centre', Math.max(3, cy.food));
  add('production', 'City centre', Math.max(2, cy.production));
  add('gold', 'City centre', Math.max(1, cy.gold));
  add('lore', 'City centre', 2);
  add('lore', 'Population', Math.floor(c.size / 2));
  add('culture', 'City centre', 1);
  if (c.capital) {
    add('production', 'Capital', 1); add('gold', 'Capital', 2); add('lore', 'Capital', 1); add('culture', 'Capital', 1);
    if (rule === 'manaUpkeep') { add('mana', 'Capital', 3); add('culture', 'Dark court', 2); add('production', 'Dark court', 1); }
    if (rule === 'flight') { add('production', 'High eyrie', 2); add('lore', 'High eyrie', 2); }
  }
  if (rule === 'hidden') { add('food', 'Kitchen gardens', 1); add('gold', 'Kitchen gardens', 1); }
  if (rule === 'flight' && within(s, c.x, c.y, 2).some((i) => s.tiles[i].terrain === 'mountain')) add('production', 'Mountain roost', 1);
  // worked tiles
  const w = WEIGHTS[c.focus];
  const cand: { i: number; y: Yields; v: number }[] = [];
  const lighthouse = c.buildings.includes('lighthouse') && activeQuarter(c, 'harbour');
  let mines = 0;
  if (!neutral)
    for (const i of cityTiles(s, c)) {
      const t = s.tiles[i];
      if (t.improvement === 'mine' && !t.pillaged) mines++;
      if (i === centreI || t.quarter) continue;
      const y = tileYieldAt(s, c.owner, i);
      if (lighthouse && t.terrain === 'coast') y.food += 1;
      const v = y.food * w.food + y.production * w.production + y.gold * w.gold + y.mana * w.mana;
      if (v <= 0) continue;
      const enemy = s.units.some((u) => idx(s, u.x, u.y) === i && u.owner !== NEUTRAL && hostile(s, u.owner, c.owner) && isMilitary(unitDef(s, u)));
      if (!enemy) cand.push({ i, y, v });
    }
  cand.sort((a, b) => b.v - a.v || a.i - b.i);
  const worked: number[] = [];
  for (const t of cand.slice(0, c.size)) {
    worked.push(t.i);
    for (const k of ['food', 'production', 'gold', 'mana'] as YieldKey[]) add(k, 'Worked tiles', t.y[k]);
  }
  // quarters and their buildings
  for (const q of c.quarters) {
    if (q.pillaged) continue;
    const d = QUARTERS[q.type];
    const qi = idx(s, q.x, q.y);
    for (const k in d.base) add(k as YieldKey, d.name, d.base[k as YieldKey]!);
    if (d.yieldKey) add(d.yieldKey, `${d.name} surroundings`, adjacency(s, c, q.type, qi));
    if (rule === 'forest' && s.tiles[qi].feature === 'forest') { add('food', 'Forest quarters', 1); add('production', 'Forest quarters', 1); }
  }
  for (const id of c.buildings) {
    const d = buildingDefFor(race, id);
    if (d.quarter && !activeQuarter(c, d.quarter)) continue;
    // a Foundry short of iron gives half
    const half = id === 'foundry' && !neutral && s.players[c.owner].short.includes('iron');
    if (d.yields) for (const k in d.yields) add(k as YieldKey, d.name, half ? Math.floor(d.yields[k as YieldKey]! / 2) : d.yields[k as YieldKey]!);
    if (id === 'shrine' && rule === 'forest') {
      const q = c.quarters.find((x) => x.type === 'sanctum')!;
      add('food', d.name, neighbors(s, idx(s, q.x, q.y)).filter((n) => s.tiles[n].feature === 'forest').length);
    }
    if (id === 'foundry' && rule === 'mountains') add('production', d.name, half ? Math.floor(mines / 2) : mines);
  }
  if (!neutral) {
    // government, policies, wonders
    if (hasGov(s, c.owner, 'monarchy') && c.capital) { for (const k of ['food', 'production', 'gold', 'culture'] as YieldKey[]) add(k, 'Monarchy', 3); }
    if (hasGov(s, c.owner, 'republic')) { add('gold', 'Republic', 1); add('lore', 'Republic', 1); }
    if (hasGov(s, c.owner, 'magocracy')) { add('mana', 'Magocracy', 1); add('lore', 'Magocracy', 1); add('production', 'Magocracy', -1); }
    if (hasGov(s, c.owner, 'warhost')) { add('food', 'Warhost', 1); add('production', 'Warhost', 1); add('lore', 'Warhost', -1); }
    if (c.capital && hasPolicy(s, c.owner, 'tradition')) { add('food', 'Tradition', 2); add('culture', 'Tradition', 2); }
    if (hasPolicy(s, c.owner, 'commerce') && activeQuarter(c, 'market')) add('gold', 'Commerce', 2);
    if (hasPolicy(s, c.owner, 'learning') && activeQuarter(c, 'academy')) add('lore', 'Learning', 2);
    for (const id of c.wonders ?? []) { const wd = WONDER_BY_ID[id]; for (const k in wd.yields) add(k as YieldKey, wd.name, wd.yields[k as YieldKey]!); }
    if (c.wonders?.includes('cloudforge') && nearVolcano(s, c)) add('production', 'Cloud Forge by a volcano', 2);
    if (c.wonders?.includes('beacon')) add('gold', 'Sea Beacon reefs', 2 * Math.min(3, cityTiles(s, c).filter((i) => s.tiles[i].feature === 'reef').length));
    // city-states favour the capital
    if (c.capital) for (const o of s.cities) {
      if (!o.state || o.owner !== NEUTRAL) continue;
      const st = standing(s, o, c.owner);
      if (st === 'none') continue;
      const [k, f, al] = STATE_GIFT[o.state.kind];
      add(k, 'City-states', st === 'ally' ? al : f);
    }
    // trade
    for (const r of s.routes) {
      if (r.from === c.id) { const ry = routeYield(s, r); add('gold', 'Trade route', ry.gold); add('lore', 'Trade route', ry.lore); }
      else if (r.to === c.id && r.owner !== c.owner && !routeYield(s, r).raided) add('gold', 'Foreign traders', 1);
    }
  }
  // percentage changes
  const percentLines: [string, number][] = [];
  const cm = neutral ? undefined : (contentMap ?? contentment(s, c.owner)).get(c.id);
  const content: Content = cm ?? { need: 0, supply: 0, balance: 0, lines: [] };
  let unrest = false;
  if (!neutral) {
    if (rule === 'restless') { if (isRestless(s, c.owner)) percentLines.push(['Idle: no battle in 15 turns', -10]); }
    else if (content.balance < 0) {
      percentLines.push([`Discontent (${content.balance})`, -15 * Math.min(4, -content.balance)]);
      unrest = content.balance <= -3;
    }
    if (cityRestless(c)) percentLines.push([`Restless (loyalty ${Math.floor(c.loyalty)})`, -RESTLESS_PENALTY]);
    const p = s.players[c.owner];
    if (p.ai && p.difficulty === 'hard') percentLines.push(['Hard difficulty', 25]);
  }
  const turmoil = inTurmoil(s, c.owner);
  const percent = percentLines.reduce((n, l) => n + l[1], 0);
  const total = zeroYields();
  for (const k of Object.keys(total) as YieldKey[]) {
    let v = lines[k].reduce((n, l) => n + l[1], 0);
    if (k === 'food' && (c.blessedUntil ?? 0) >= s.turn) { const extra = Math.floor(v * 0.5); add('food', 'Harvest blessing', extra); v += extra; }
    if (k === 'food' && (c.blightedUntil ?? 0) >= s.turn) { const lost = Math.floor(v * 0.5); add('food', 'Blight', -lost); v -= lost; }
    if (k === 'lore' && hasTech(s, c.owner, 'loreofages')) { const extra = Math.floor(v * 0.1); add('lore', 'Lore of Ages', extra); v += extra; }
    if (turmoil && (k === 'lore' || k === 'culture')) { add(k, 'Turmoil', -v); v = 0; }
    total[k] = Math.max(0, Math.floor((v * (100 + percent)) / 100));
  }
  return { total, lines, worked, percent, percentLines, content, unrest, restless: cityRestless(c), turmoil };
}

export const growthNeeded = (c: City) => 8 + 4 * c.size;
export const cultureNeeded = (c: City) => 10 + 6 * c.claimed;
export const tilePrice = (s: State, c: City, i: number) => 30 + 10 * dist(s, c.x, c.y, i % s.w, Math.floor(i / s.w));

/** The unowned tile a city's culture would claim next, or -1. */
export function nextClaim(s: State, c: City): number {
  let best = -1, bv = -1;
  for (const i of within(s, c.x, c.y, 3)) {
    const t = s.tiles[i];
    if (t.city !== undefined) continue;
    if (!neighbors(s, i).some((n) => s.tiles[n].city === c.id)) continue;
    const y = tileYield(s, c.owner, t);
    const v = y.food + y.production + y.gold + (t.resource && resourceVisible(s, c.owner, t) ? 3 : 0) + (t.river ? 0.5 : 0)
      - 0.3 * dist(s, c.x, c.y, i % s.w, Math.floor(i / s.w));
    if (v > bv) { bv = v; best = i; }
  }
  return best;
}

export interface Upkeep { gold: number; mana: number }
export function upkeep(s: State, pid: number): Upkeep {
  let gold = 0, mana = 0;
  for (const u of s.units) if (u.owner === pid && u.bound === undefined) { const d = unitDef(s, u); gold += d.upkeep; mana += d.manaUpkeep ?? 0; }
  const race = raceOf(s, pid);
  for (const c of s.cities) if (c.owner === pid) for (const id of c.buildings) gold += buildingDefFor(race, id).upkeep;
  if (ruleOf(s, pid) === 'manaUpkeep') { mana += Math.ceil(gold / 2); gold = 0; }
  return { gold, mana };
}

export interface Income { gold: number; lore: number; mana: number; culture: number }
export function income(s: State, pid: number): Income {
  const cm = contentment(s, pid);
  const out = { gold: 0, lore: 0, mana: 0, culture: 0 };
  for (const c of s.cities) {
    if (c.owner !== pid) continue;
    const y = cityYields(s, c, cm).total;
    out.gold += y.gold; out.lore += y.lore; out.mana += y.mana; out.culture += y.culture;
  }
  for (const u of s.units) if (u.owner === pid) out.mana += unitDef(s, u).manaGift ?? 0;
  const up = upkeep(s, pid);
  out.gold -= up.gold; out.mana -= up.mana;
  return out;
}

/** Strategic resources gained each turn. */
export function stockIncome(s: State, pid: number): Record<Strategic, number> {
  const out: Record<Strategic, number> = { horses: 0, iron: 0, starmetal: 0, crystal: 0 };
  for (const c of s.cities) {
    if (c.owner !== pid) continue;
    for (const i of cityTiles(s, c)) {
      const t = s.tiles[i];
      if (t.resource && !t.pillaged && (STRATEGICS as string[]).includes(t.resource) && t.improvement === RESOURCE_IMPROVEMENT[t.resource] && resourceVisible(s, pid, t)) out[t.resource as Strategic]++;
    }
    if (c.buildings.includes('armoury') && activeQuarter(c, 'garrison'))
      for (const r of STRATEGICS) if (resourceVisible(s, pid, { terrain: 'plains', resource: r })) out[r]++;
  }
  return out;
}

/** How many draws each stock answers to: one for every unit that needed it to train, and one for every Foundry (iron). Each takes 1 every 5 turns. */
export function stockDraw(s: State, pid: number): Record<Strategic, number> {
  const out: Record<Strategic, number> = { horses: 0, iron: 0, starmetal: 0, crystal: 0 };
  if (pid === NEUTRAL) return out;
  for (const u of s.units) {
    if (u.owner !== pid || u.bound !== undefined) continue;
    const needs = unitDef(s, u).needs;
    if (needs) for (const k in needs) if (needs[k as Strategic]! > 0) out[k as Strategic]++;
  }
  for (const c of s.cities) if (c.owner === pid && c.buildings.includes('foundry') && activeQuarter(c, 'forge')) out.iron++;
  return out;
}
/** Marks the stocks that are empty while income does not cover the draw. Called as a turn begins and when stocks change hands. */
export function refreshSupply(s: State, pid: number): void {
  const p = s.players[pid];
  const inc = stockIncome(s, pid), draw = stockDraw(s, pid);
  const was = p.short;
  p.short = STRATEGICS.filter((k) => draw[k] > 0 && p.stock[k] <= 0 && inc[k] * SUPPLY_EVERY < draw[k]);
  // news, once for each resource as it runs out or comes back
  for (const k of STRATEGICS) {
    const now = p.short.includes(k);
    if (now === was.includes(k)) continue;
    const name = RESOURCE_NAME[k];
    const units = s.units.filter((u) => u.owner === pid && u.bound === undefined && (unitDef(s, u).needs?.[k] ?? 0) > 0);
    const works = k === 'iron' ? s.cities.filter((c) => c.owner === pid && c.buildings.includes('foundry') && activeQuarter(c, 'forge')) : [];
    const fname = buildingDefFor(p.race, 'foundry').name;
    if (now) {
      if (units.length) pushLog(s, `No ${name.toLowerCase()} left: ${units.length === 1 ? `your ${unitDef(s, units[0]).name} is` : `${units.length} units are`} ill-supplied, a quarter weaker and unable to heal`, units[0].x, units[0].y, pid, true);
      pushGroup(s, pid, works, (c) => `The ${fname} in ${c} works at half for lack of iron`, (n, list) => `${n} cities' ${fname} works at half for lack of iron: ${list}`);
    } else {
      if (units.length) pushLog(s, `${name} is flowing again: ${units.length === 1 ? `your ${unitDef(s, units[0]).name} is` : `${units.length} units are`} supplied`, units[0].x, units[0].y, pid);
      pushGroup(s, pid, works, (c) => `The ${fname} in ${c} is back at full work`, (n, list) => `${n} cities' ${fname} is back at full work: ${list}`);
    }
  }
}
/** Turns until a stock runs dry at the present income and draw, or Infinity when it is holding or growing. */
export function stockTurnsLeft(stock: number, inc: number, draw: number): number {
  const loss = draw - inc * SUPPLY_EVERY;
  return loss > 0 ? (stock * SUPPLY_EVERY) / loss : Infinity;
}
/** The resources a unit needs that its realm has run out of. Such a unit fights at three quarters strength and does not heal. */
export function unitShort(s: State, u: { owner: number; type: Unit['type']; bound?: number }): Strategic[] {
  if (u.owner === NEUTRAL || u.bound !== undefined) return [];
  const short = s.players[u.owner].short;
  if (!short.length) return [];
  const needs = unitDefFor(s.players[u.owner].race, u.type).needs;
  return needs ? short.filter((k) => (needs[k] ?? 0) > 0) : [];
}
export const illSupplied = (s: State, u: Unit) => unitShort(s, u).length > 0;

export function armyStrength(s: State, pid: number): number {
  let n = 0;
  for (const u of s.units) if (u.owner === pid) { const d = unitDef(s, u); n += Math.max(d.strength, d.ranged); }
  return n;
}

export function fameBreakdown(s: State, pid: number) {
  const p = s.players[pid];
  const cities = s.cities.filter((c) => c.owner === pid);
  const b = {
    population: 2 * cities.reduce((n, c) => n + c.size, 0),
    techs: 5 * p.techs.length,
    quarters: 4 * cities.reduce((n, c) => n + c.quarters.length, 0),
    buildings: 2 * cities.reduce((n, c) => n + c.buildings.length, 0),
    conquest: 30 * cities.filter((c) => c.founder !== pid && c.founder !== NEUTRAL).length,
    awards: p.bonusFame,
    wonders: WONDER_FAME * cities.reduce((n, c) => n + (c.wonders ?? []).filter((id) => id !== 'greatwork').length, 0),
    allies: ALLY_FAME * s.cities.filter((c) => standing(s, c, pid) === 'ally').length,
    policies: POLICY_FAME * p.policies.length,
    shadow: 0,
  };
  const sum = b.population + b.techs + b.quarters + b.buildings + b.conquest + b.awards + b.wonders + b.allies + b.policies;
  if (s.dark.city !== undefined) b.shadow = -Math.ceil(sum * CITADEL_TAX);
  return b;
}
export function fame(s: State, pid: number): number {
  const b = fameBreakdown(s, pid);
  return b.population + b.techs + b.quarters + b.buildings + b.conquest + b.awards + b.wonders + b.allies + b.policies + b.shadow;
}
