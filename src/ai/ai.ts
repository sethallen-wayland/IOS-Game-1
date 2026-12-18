import {
  adjacency, age, attackBlock, availableTechs, BUILDING_LIST, canDo, canStrike, cityAttackBlock, cityYields, contentment, dist, foundBlock,
  hasTech, housing, idx, income, isCivilian, isOpenLand, isRestless, isWater, itemBlock, jobBlock, MAP_SIZES, neighbors, NEUTRAL, occupancy,
  pillageBlock, previewAttack, previewCityAttack, previewStrike, promoChoices, promoOwed, QUARTER_LIST, quarterLimit, quarterSpots, reachable,
  RESOURCE_IMPROVEMENT, RESOURCE_KIND, resourceVisible, ruleOf, rushCost, strikeBlock, techCost, TECHS, tileOwner, tileYield, unitDef, unitDefFor,
  unitRange, upgradeBlock, upgradeCost, upkeep, within, claimBlock, tilePrice, castBlock, castsAllowed, knownSpells, spellCost, buildingDefFor, activeQuarter, hasFreshWater, luxuries, waitBlock,
  EARLY_VICTORIES, GREAT_WORK, nearVictory, victoryProgress,
  capitalOf, cityRestless, distanceLoss, garrisonAdjacency, GOVERNMENTS, GOVERNMENT_COOLDOWN, inTurmoil, LOYAL_REACH, loyaltyCache, loyaltyLines, POLICY_PAIRS, SUPPLY_EVERY, stockDraw, aiDealsIn,
  type Loyalty, type LoyaltyCache, type Strategic, type SpellDef,
  AFFINITY, burning, dominionThralls, meteorHits, mostTainted, openStudies, opinion, opinionLines, pactUntil, PACT_AT, SPELL_BY_ID, studyCost, MEMORY_LABEL, OPINION_GIFT_CAP, TRADE_OPINION, thrallTide,
  adoptBlock, armyStrength, atWar, cityStates, declareBlock, giftBlock, governBlock, GOVERNMENT_AGE, hostile, peaceBlock, policiesLeft, routeFrom,
  routesOf, routeCapacity, GOOD_VALUE, raceCanTrain, stockIncome, STRATEGICS, TRADE_LOT, tradeQuote, UNITS, routeTargets, routeYield, standing, warOf, WONDERS, giftCost,
  type Action, type BuilderJob, type City, type Focus, type Occupancy, type QuarterType, type QueueItem, type SpellId, type State, type TechId, type Unit, type UnitType,
} from '../engine';

// ---------- per-turn working memory (never stored in the match) ----------
interface Memo {
  key: string;
  rng: number;
  done: Set<number>;
  moved: Set<number>;
  cityDone: Set<number>;
  focus?: [number, Focus][];
  fields: Map<string, Int16Array>;
  target: City | null | undefined;
  goals: Map<number, number>;
  garrisons?: Map<number, number>;
  guard: number;
  bought?: boolean;
  spelled?: boolean;
  gifted?: boolean;
  ops?: Map<number, number>;
  realmed?: boolean;
  supply?: { inc: Record<Strategic, number>; draw: Record<Strategic, number> };
  loyal?: Map<number, Loyalty>;
  loyalCache?: LoyaltyCache;
}
let memo: Memo | null = null;
const noSite = new Map<string, number>();
export function resetAiMemo(): void { memo = null; noSite.clear(); }

function getMemo(s: State): Memo {
  const key = `${s.seed}:${s.turn}:${s.current}:${s.tag ?? ''}`;
  if (!memo || memo.key !== key) {
    memo = { key, rng: (s.seed ^ (s.turn * 2654435761) ^ (s.current * 97)) >>> 0, done: new Set(), moved: new Set(), cityDone: new Set(),
      fields: new Map(), target: undefined, goals: new Map(), guard: 0 };
  }
  return memo;
}
function aiRand(m: Memo): number {
  m.rng = (m.rng + 0x6d2b79f5) >>> 0;
  let t = m.rng;
  t = Math.imul(t ^ (t >>> 15), t | 1);
  t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
  return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
}
/** Best candidate; Easy players pick loosely among the top three. */
function choose<T>(s: State, m: Memo, list: { v: number; x: T }[]): T | undefined {
  if (!list.length) return undefined;
  list.sort((a, b) => b.v - a.v);
  if (s.players[s.current].difficulty === 'easy') return list[Math.floor(aiRand(m) * Math.min(3, list.length))].x;
  return list[0].x;
}

// ---------- path distance ----------
type Walk = 'land' | 'dwarf' | 'lizard';
const walkOf = (s: State, pid: number): Walk => (ruleOf(s, pid) === 'mountains' ? 'dwarf' : ruleOf(s, pid) === 'amphibious' ? 'lizard' : 'land');
/** Steps from every tile to `target` over ground this race can walk; -1 where it cannot. */
function field(s: State, m: Memo, target: number, walk: Walk, sea = false): Int16Array {
  const key = `${target}:${walk}:${sea ? 1 : 0}`;
  const deep = sea && hasTech(s, s.current, 'cartography');
  let f = m.fields.get(key);
  if (f) return f;
  f = new Int16Array(s.w * s.h).fill(-1);
  f[target] = 0;
  let frontier = [target];
  while (frontier.length) {
    const next: number[] = [];
    for (const c of frontier) for (const n of neighbors(s, c)) {
      if (f[n] >= 0) continue;
      const t = s.tiles[n];
      const ok = isOpenLand(t) || (walk === 'dwarf' && t.terrain === 'mountain') || (walk === 'lizard' && t.terrain === 'coast')
        || (sea && isWater(t) && (deep || t.terrain !== 'ocean'));
      if (!ok) continue;
      f[n] = f[c] + 1; next.push(n);
    }
    frontier = next;
  }
  if (m.fields.size > 60) m.fields.clear();
  m.fields.set(key, f);
  return f;
}
/** The reachable tile that brings a unit nearest a goal, or null if staying is best. */
function stepToward(s: State, m: Memo, u: Unit, goal: number, occ: Occupancy, keep = 0): Action | null {
  const d = unitDef(s, u);
  const here = idx(s, u.x, u.y);
  const gx = goal % s.w, gy = Math.floor(goal / s.w);
  let f = d.flying ? null : field(s, m, goal, walkOf(s, u.owner));
  // no way by land: take to the boats
  const sea = !!f && (f[here] < 0 || u.embarked) && hasTech(s, u.owner, 'sailing');
  if (sea) f = field(s, m, goal, walkOf(s, u.owner), true);
  const score = (i: number) => {
    const raw = f ? f[i] : dist(s, i % s.w, Math.floor(i / s.w), gx, gy);
    if (raw < 0) return 9999;
    return Math.abs(raw - keep);
  };
  let best = here, bv = score(here);
  for (const [i, left] of reachable(s, u, occ)) {
    if (!d.flying && !sea && i !== goal && isWater(s.tiles[i]) && !(walkOf(s, u.owner) === 'lizard' && s.tiles[i].terrain === 'coast')) continue;
    const v = score(i) - left * 0.01;
    if (v < bv - 1e-9) { bv = v; best = i; }
  }
  return best === here ? null : { type: 'move', unit: u.id, x: best % s.w, y: Math.floor(best / s.w) };
}

// ---------- research ----------
const TECH_WEIGHT: Record<string, number> = {
  farming: 3.2, mining: 2.6, runes: 2.6, herding: 1.6, foraging: 1.6, woodcraft: 1.3, sailing: 0.8, rites: 1.5,
  bronze: 3, archery: 3, masonry: 2.2, trade: 2.8, riding: 2.4, storytelling: 2.2, shipbuilding: 0.7, irrigation: 2.8,
  ironworking: 3.4, engineering: 3, guilds: 3.2, scholarship: 3.6, enchanting: 1.8, drill: 1.6, cartography: 0.5, brewing: 2.8,
  steel: 3.4, siegecraft: 2.4, crossbows: 3, banking: 3, academies: 3.6, starmetal: 2, navigation: 0.4, theatre: 2.2,
  plate: 3, arcana: 2.2, foundries: 3, greathalls: 2.4, ballistics: 1.4, admiralty: 0.3, tactics: 2.4, loreofages: 3,
};
function pickResearch(s: State, m: Memo): TechId | undefined {
  const p = s.players[s.current];
  const magic = p.race === 'darkelves' || p.race === 'drakkull';
  const list = availableTechs(s, p.id).map((id) => {
    let w = TECH_WEIGHT[id] ?? 1;
    if (magic && (id === 'rites' || id === 'enchanting' || id === 'arcana')) w += 2;
    if (p.race === 'drakkull' && (id === 'herding' || id === 'riding')) w += 2.5;
    if (p.race === 'orcs' && (id === 'bronze' || id === 'ironworking' || id === 'riding')) w += 1;
    return { v: w / Math.pow(techCost(id), 0.75), x: id };
  });
  return choose(s, m, list);
}

// ---------- study ----------
/** The school the race leans to first, as far as it is open; then the cheapest open spell, leaning to what the moment calls for. */
function pickStudy(s: State, m: Memo): SpellId | undefined {
  const pid = s.current, p = s.players[pid];
  const open = openStudies(s, pid);
  if (!open.length) return undefined;
  const own = open.find((d) => d.school === AFFINITY[p.race]);
  if (own) return own.id;
  const warring = s.wars.some((w) => w.a === pid || w.b === pid);
  const lean = (d: SpellDef) => (d.school === 'life' && (s.dark.dread >= 50 || p.taint >= 10) ? 15 : 0) + (d.school === 'flame' && warring ? 10 : 0)
    + (d.school === 'shadow' && (s.dark.dread >= 60 || mostTainted(s) === pid) ? -40 : 0);
  return choose(s, m, open.map((d) => ({ v: lean(d) - studyCost(s, pid, d.id), x: d.id })));
}
/** What this player thinks of another, worked out once a turn. */
function regard(s: State, m: Memo, of: number): number {
  m.ops ??= new Map();
  let v = m.ops.get(of);
  if (v === undefined) { v = opinion(s, s.current, of); m.ops.set(of, v); }
  return v;
}

// ---------- cities ----------
const MELEE_LINE: UnitType[] = ['champion', 'swordsman', 'warrior'];
const RANGED_LINE: UnitType[] = ['crossbowman', 'archer'];
const ANTICAV_LINE: UnitType[] = ['pikeman', 'spearman'];
const CAV_LINE: UnitType[] = ['drakerider', 'knight', 'horseman'];
const SIEGE_LINE: UnitType[] = ['trebuchet', 'catapult'];
const ARCANE_LINE: UnitType[] = ['archmage', 'mage'];
const NAVAL_LINE: UnitType[] = ['manofwar', 'warship', 'galley'];

/** Whether this player's stocks could keep one more unit of this type supplied: income covers the draw, or the store would last 20 turns. */
function sustains(s: State, m: Memo, pid: number, type: UnitType): boolean {
  const p = s.players[pid];
  const needs = unitDefFor(p.race, type).needs;
  if (!needs) return true;
  m.supply ??= { inc: stockIncome(s, pid), draw: stockDraw(s, pid) };
  for (const k in needs) {
    const r = k as Strategic, n = needs[r]!;
    if (n <= 0) continue;
    const draw = m.supply.draw[r] + 1;
    if (m.supply.inc[r] * SUPPLY_EVERY >= draw) continue;
    if ((p.stock[r] - n) * SUPPLY_EVERY < 20 * draw) return false;
  }
  return true;
}
function bestOf(s: State, c: City, line: UnitType[], m?: Memo): UnitType | undefined {
  return line.find((t) => !itemBlock(s, c, { kind: 'unit', id: t }) && (!m || sustains(s, m, c.owner, t)));
}
/** What moves a city's loyalty this turn, worked out once a turn. */
function loyaltyOf(s: State, m: Memo, c: City): Loyalty {
  m.loyal ??= new Map(); m.loyalCache ??= loyaltyCache();
  let l = m.loyal.get(c.id);
  if (!l) { l = loyaltyLines(s, c, m.loyalCache); m.loyal.set(c.id, l); }
  return l;
}
/** True when a city's loyalty is falling, or already low: it wants a garrison, a Plaza, a Tavern, more culture. */
function wavering(s: State, m: Memo, c: City): boolean {
  if (c.capital && c.loyalty >= 30) return false;
  return c.loyalty < 60 || loyaltyOf(s, m, c).total < 0;
}
const QUARTER_WEIGHT: Record<QuarterType, number> = { academy: 5, market: 4, forge: 4.5, sanctum: 2, plaza: 3, garrison: 1.5, harbour: 2 };

function armyOf(s: State, pid: number): Unit[] { return s.units.filter((u) => u.owner === pid && !isCivilian(u)); }
function enemiesNear(s: State, pid: number, x: number, y: number, r: number): Unit[] {
  return s.units.filter((u) => hostile(s, u.owner, pid) && !isCivilian(u) && dist(s, u.x, u.y, x, y) <= r && !(u.owner === NEUTRAL && !u.roams));
}
function cityTarget(s: State): number { return ({ duel: 5, small: 6, standard: 7, large: 8 } as const)[s.size]; }

function chooseBuild(s: State, m: Memo, c: City): QueueItem | undefined {
  const pid = c.owner, p = s.players[pid];
  const mine = s.cities.filter((x) => x.owner === pid);
  const army = armyOf(s, pid);
  const queued = (f: (q: QueueItem) => boolean) => mine.reduce((n, x) => n + x.queue.filter(f).length, 0);
  const count = (t: UnitType) => s.units.filter((u) => u.owner === pid && u.type === t).length + queued((q) => q.kind === 'unit' && q.id === t);
  const threatened = enemiesNear(s, pid, c.x, c.y, 3).length > 0;
  const ok = (item: QueueItem) => !itemBlock(s, c, item);
  const unit = (t?: UnitType): QueueItem | undefined => (t && ok({ kind: 'unit', id: t }) ? { kind: 'unit', id: t } : undefined);
  const inc = income(s, pid);
  const a = age(s);
  const soldiers = army.length + queued((q) => q.kind === 'unit' && unitDefFor(p.race, q.id).cls !== 'civilian');
  const shaky = wavering(s, m, c);

  // 1. someone to hold the walls
  if (soldiers < mine.length || (threatened && soldiers < mine.length + 2)) return unit(bestOf(s, c, RANGED_LINE, m)) ?? unit(bestOf(s, c, MELEE_LINE, m)) ?? unit(bestOf(s, c, ANTICAV_LINE, m));
  if (threatened && ok({ kind: 'building', id: 'walls' })) return { kind: 'building', id: 'walls' };
  if (a === 0 && s.turn < 45 && count('scout') < 1 && mine.length <= 2) return unit('scout');
  // 2. spread
  const key = `${s.seed}:${pid}`;
  if (mine.length < cityTarget(s) && c.size >= 2 && count('settler') < (p.difficulty === 'hard' ? 2 : 1) && (noSite.get(key) ?? 0) < s.turn && soldiers >= mine.length)
    return unit('settler');
  // 3. work the land
  if (count('builder') < Math.ceil(mine.length / 2) && builderGoal(s, pid, c) >= 0) return unit('builder');
  // 4. a quarter when the city is big enough
  if (c.quarters.length + c.queue.filter((q) => q.kind === 'quarter').length < quarterLimit(s, c)) {
    const list: { v: number; x: QueueItem }[] = [];
    for (const type of QUARTER_LIST) {
      const probe: QueueItem = { kind: 'quarter', id: type, x: 0, y: 0 };
      const spots = quarterSpots(s, c, type);
      if (!spots.length) continue;
      let w = QUARTER_WEIGHT[type];
      if (type === 'sanctum') w += p.race === 'darkelves' ? 4 : p.race === 'drakkull' ? 2 : 0;
      if (type === 'market' && inc.gold < 5) w += 5;
      if (type === 'garrison' && p.race === 'orcs') w += 2;
      // a Plaza steadies a city whose loyalty is slipping
      if (type === 'plaza' && shaky) w += 6;
      let bi = spots[0], bv = -1;
      for (const i of spots) {
        const t = s.tiles[i];
        const y = tileYield(s, pid, t);
        let v = adjacency(s, c, type, i) * 2 - (y.food + y.production) * 0.3 + (ruleOf(s, pid) === 'forest' && t.feature === 'forest' ? 1.5 : 0);
        // what the quarter does for the land around it, and the land for it
        if (type === 'garrison') v += garrisonAdjacency(s, i) * 0.4;
        if (type === 'forge' || type === 'garrison') for (const n of neighbors(s, i)) {
          const k = s.tiles[n].improvement;
          if (tileOwner(s, s.tiles[n]) === pid && (type === 'forge' ? k === 'mine' || k === 'quarry' : k === 'pasture')) v += 1;
        }
        if (v > bv) { bv = v; bi = i; }
      }
      probe.x = bi % s.w; probe.y = Math.floor(bi / s.w);
      if (ok(probe)) list.push({ v: w + bv, x: probe });
    }
    const q = choose(s, m, list);
    if (q) return q;
  }
  const repair = c.quarters.find((q) => q.pillaged);
  if (repair && ok({ kind: 'repair', id: repair.type })) return { kind: 'repair', id: repair.type };
  // 5. buildings by value for cost
  const y = cityYields(s, c);
  const pressed = shaky && Object.keys(loyaltyOf(s, m, c).pressure).length > 0;
  const crowded = c.size >= housing(s, c).total - 1;
  const list: { v: number; x: QueueItem }[] = [];
  for (const b of BUILDING_LIST) {
    const item: QueueItem = { kind: 'building', id: b.id };
    if (!ok(item)) continue;
    const d = buildingDefFor(p.race, b.id);
    let v = 0;
    const yl = d.yields ?? {};
    v += (yl.food ?? 0) * 3 + (yl.production ?? 0) * 3.5 + (yl.gold ?? 0) * 2.5 + (yl.lore ?? 0) * 3.5 + (yl.culture ?? 0) * 1.5 + (yl.mana ?? 0) * (p.race === 'darkelves' ? 3 : 1.2);
    if (d.housing) v += crowded ? d.housing * 4 : d.housing * 0.5;
    if (d.contentment) v += ruleOf(s, pid) === 'restless' ? d.contentment : y.content.balance < 0 ? d.contentment * 8 : shaky ? d.contentment * 6 : d.contentment;
    // culture answers a rival's culture pressing on the city
    if (pressed && (yl.culture ?? 0)) v += yl.culture! * 3;
    if (b.id === 'walls') v += threatened ? 20 : a >= 1 ? 3 : 0.5;
    if (b.id === 'barracks') v += p.race === 'drakkull' ? 5 : 2;
    if (b.id === 'armoury') v += 3;
    if (b.id === 'lighthouse' || b.id === 'shipyard') v += 1;
    if (inc.gold < 1 && d.upkeep > 0 && !(yl.gold ?? 0)) continue;
    if (inc.gold < 4 && d.upkeep > 0 && !(yl.gold ?? 0)) v *= 0.5;
    if (inc.gold < 4 && (yl.gold ?? 0)) v *= 2;
    if (v > 0) list.push({ v: (v / d.cost) * 100, x: item });
  }
  // a wonder for the city best placed to raise it
  if (y.total.production >= 8 && !mine.some((x) => x !== c && cityYields(s, x).total.production > y.total.production)) {
    for (const w of WONDERS) {
      const item: QueueItem = { kind: 'wonder', id: w.id };
      if (!ok(item)) continue;
      const yl = w.yields;
      const v = (yl.food ?? 0) * 3 + (yl.production ?? 0) * 3.5 + (yl.gold ?? 0) * 2.5 + (yl.lore ?? 0) * 3.5 + (yl.culture ?? 0) * 1.5 + (yl.mana ?? 0) * 1.5 + 10;
      list.push({ v: (v / w.cost) * 100, x: item });
    }
  }
  // 6. the army
  // dread near its height, or the Citadel standing, calls for one soldier more
  const dark = !s.dark.fallen && (s.dark.city !== undefined || s.dark.dread >= 40) ? 1 : 0;
  const want = Math.round(2 + mine.length * 1.4 + a * 1.5 + (p.difficulty === 'hard' ? 2 : p.difficulty === 'easy' ? -1 : 0)) + dark;
  if (soldiers < want && inc.gold >= 1) {
    const cls = (k: string) => army.filter((u) => unitDef(s, u).cls === k).length;
    const n = Math.max(1, army.length);
    const picks: [number, UnitType | undefined][] = [
      [0.4 - cls('melee') / n, bestOf(s, c, MELEE_LINE, m)],
      [0.3 - cls('ranged') / n, bestOf(s, c, RANGED_LINE, m)],
      [0.12 - cls('anticav') / n, bestOf(s, c, ANTICAV_LINE, m)],
      [0.15 - cls('cavalry') / n + (p.race === 'drakkull' ? 0.2 : 0), bestOf(s, c, CAV_LINE, m)],
      [(a >= 1 ? 0.12 : 0) - cls('siege') / n, bestOf(s, c, SIEGE_LINE, m)],
      [(p.mana > 40 && inc.mana >= 3 ? 0.12 : -1) - cls('arcane') / n, bestOf(s, c, ARCANE_LINE, m)],
    ];
    for (const [gap, t] of picks) if (t && gap > -0.5) list.push({ v: 9 + gap * 10 + (soldiers < want / 2 ? 6 : 0), x: { kind: 'unit', id: t } });
  }
  // heroes, as soon as the age allows another
  if (c.capital && (mine.length >= 2 || s.turn > 20)) {
    const order: UnitType[] = inc.mana >= 2 || p.race === 'darkelves' ? ['sage', 'warlord', 'pathfinder'] : ['warlord', 'pathfinder', 'sage'];
    const hero = order.find((t) => ok({ kind: 'unit', id: t }));
    if (hero) list.push({ v: 13, x: { kind: 'unit', id: hero } });
  }
  // 7. a few ships for a city with a harbour
  if (a >= 1 && inc.gold >= 2 && activeQuarter(c, 'harbour')) {
    const navy = s.units.filter((u) => u.owner === pid && unitDef(s, u).cls === 'naval').length + queued((q) => q.kind === 'unit' && unitDefFor(p.race, q.id).cls === 'naval');
    const ship = bestOf(s, c, NAVAL_LINE, m);
    if (ship && navy < Math.min(3, mine.filter((x) => activeQuarter(x, 'harbour')).length + (threatened ? 1 : 0))) list.push({ v: navy === 0 ? 14 : 9, x: { kind: 'unit', id: ship } });
  }
  return choose(s, m, list);
}

/** The owned tile near a city most worth a builder's charge, or -1. */
function builderGoal(s: State, pid: number, c: City): number {
  let best = -1, bv = 0;
  for (const i of within(s, c.x, c.y, 3)) {
    const v = jobValue(s, pid, i).v;
    if (v > bv) { bv = v; best = i; }
  }
  return best;
}
function jobValue(s: State, pid: number, i: number): { v: number; job: BuilderJob | null } {
  const t = s.tiles[i];
  if (t.city === undefined || tileOwner(s, t) !== pid || t.quarter) return { v: 0, job: null };
  if (t.improvement) return t.pillaged ? { v: 7, job: 'repair' } : { v: 0, job: null };
  if (isWater(t)) return t.resource && RESOURCE_IMPROVEMENT[t.resource] === 'boats' && !jobBlock(s, pid, i, 'boats') ? { v: 5, job: 'boats' } : { v: 0, job: null };
  const res = t.resource && resourceVisible(s, pid, t) ? t.resource : undefined;
  if (res) {
    const job = RESOURCE_IMPROVEMENT[res];
    if (!jobBlock(s, pid, i, job)) return { v: RESOURCE_KIND[res] === 'bonus' ? 5 : RESOURCE_KIND[res] === 'luxury' ? (luxuries(s, pid).includes(res) ? 4 : 8) : 7, job };
    if (t.feature && !jobBlock(s, pid, i, 'clear') && hasTech(s, pid, TECHS[IMPROVEMENT_TECH(job)].id)) return { v: 3, job: 'clear' };
    return { v: 0, job: null };
  }
  for (const [job, v] of [['farm', 3], ['mine', 3], ['lumbercamp', 2]] as [BuilderJob, number][]) if (!jobBlock(s, pid, i, job)) return { v: v + synergy(s, pid, i, job), job };
  return { v: 0, job: null };
}
/** What an improvement here would gain from, or give to, the improvements and quarters around it. */
function synergy(s: State, pid: number, i: number, job: BuilderJob): number {
  const t = s.tiles[i];
  const near = neighbors(s, i);
  if (job === 'farm') {
    // farms side by side: each farm with two farm neighbours yields more
    const farms = near.filter((n) => s.tiles[n].improvement === 'farm').length;
    return farms >= 2 ? 1.5 : farms === 1 ? 0.6 : 0;
  }
  if (job === 'mine' || job === 'quarry') return near.some((n) => s.tiles[n].quarter === 'forge') ? 1.5 : 0;
  if (job === 'lumbercamp') return hasTech(s, pid, 'engineering') && (t.river || near.some((n) => s.tiles[n].river)) ? 1.5 : 0;
  if (job === 'pasture') return near.some((n) => s.tiles[n].quarter === 'garrison') ? 1.5 : 0;
  return 0;
}
const IMPROVEMENT_TECH = (job: BuilderJob): string => ({ farm: 'farming', mine: 'mining', lumbercamp: 'woodcraft', pasture: 'herding', camp: 'foraging', quarry: 'mining', plantation: 'trade', boats: 'sailing', well: 'rites' } as Record<string, string>)[job] ?? 'farming';

function cityPhase(s: State, m: Memo): Action | null {
  const pid = s.current, p = s.players[pid];
  const mine = s.cities.filter((c) => c.owner === pid);
  if (!m.focus) {
    // decide every city's focus once, before any change moves the income it is judged by
    const inc = income(s, pid);
    m.focus = mine.map((c) => [c.id, inc.gold < 0 && p.gold < 40 ? 'gold' : c.size < 4 ? 'food' : c.size >= housing(s, c).total ? 'production' : 'balanced'] as [number, Focus]);
  }
  while (m.focus.length) {
    const [id, want] = m.focus.shift()!;
    const c = mine.find((x) => x.id === id);
    if (c && c.focus !== want) return { type: 'focus', city: id, focus: want };
  }
  for (const c of mine) {
    if (m.cityDone.has(c.id)) continue;
    if (canStrike(c)) {
      const list = s.units.filter((u) => !strikeBlock(s, c, u)).map((u) => { const pv = previewStrike(s, c, u); return { v: pv.toDefender + (pv.kills ? 100 : 0), x: u }; });
      if (list.length) return { type: 'strike', city: c.id, target: list.sort((a, b) => b.v - a.v)[0].x.id };
    }
    // the Great Work wins the match: it goes to the front of the best city's queue
    const gw: Action = { type: 'queue', city: c.id, item: { kind: 'wonder', id: GREAT_WORK.id }, front: true };
    if (!canDo(s, gw) && !mine.some((x) => x !== c && cityYields(s, x).total.production > cityYields(s, c).total.production)) return gw;
    if (c.queue.length < 2) {
      const item = chooseBuild(s, m, c);
      if (item && !canDo(s, { type: 'queue', city: c.id, item })) return { type: 'queue', city: c.id, item };
    }
    if (c.queue.length) {
      const cost = rushCost(s, c);
      const item = c.queue[0];
      const urgent = enemiesNear(s, pid, c.x, c.y, 3).length > 0;
      const useMana = p.race === 'darkelves' && cost !== null && p.mana - cost >= 60;
      const spare = p.gold - (urgent ? 20 : p.difficulty === 'hard' ? 120 : 180);
      if (cost !== null && (useMana || cost <= spare) && !waitBlock(s, c, item) && !(item.kind === 'unit' && upkeep(s, pid).gold > 0 && income(s, pid).gold < 2 && !urgent)) {
        const act: Action = { type: 'rush', city: c.id, mana: useMana || undefined };
        if (!canDo(s, act)) return act;
      }
    }
    m.cityDone.add(c.id);
  }
  if (!m.bought && p.gold >= (p.difficulty === 'hard' ? 160 : 220)) {
    // spare gold claims a resource the borders have not reached
    m.bought = true;
    let best: Action | null = null, bp = p.gold - 120;
    for (const c of mine) for (const i of within(s, c.x, c.y, 3)) {
      const t = s.tiles[i];
      if (t.city !== undefined || !t.resource || !resourceVisible(s, pid, t)) continue;
      const x = i % s.w, y = Math.floor(i / s.w);
      if (claimBlock(s, c, x, y)) continue;
      const price = tilePrice(s, c, i);
      if (price <= bp) { bp = price; best = { type: 'buyTile', city: c.id, x, y }; }
    }
    if (best && !canDo(s, best)) return best;
  }
  return null;
}

// ---------- units ----------
function siteScore(s: State, pid: number, i: number): number {
  const x = i % s.w, y = Math.floor(i / s.w);
  if (foundBlock(s, pid, x, y)) return -Infinity;
  let v = 0;
  for (const k of within(s, x, y, 2)) {
    const t = s.tiles[k];
    if (t.city !== undefined) { v -= 1; continue; }
    const ty = tileYield(s, pid, t);
    v += ty.food + ty.production + ty.gold * 0.5;
    if (t.resource && resourceVisible(s, pid, t)) v += RESOURCE_KIND[t.resource] === 'luxury' ? 3 : 2;
    // blightmoor is dead land that hurts; a volcano next door may bury the fields
    if (t.feature === 'blightmoor') v -= 2;
    if (t.volcano && dist(s, x, y, k % s.w, Math.floor(k / s.w)) <= 1) v -= 4;
  }
  const t = s.tiles[i];
  if (t.river || neighbors(s, i).some((n) => s.tiles[n].river || s.tiles[n].feature === 'oasis')) v += 5;
  else if (neighbors(s, i).some((n) => isWater(s.tiles[n]))) v += 1.5;
  if (ruleOf(s, pid) === 'flight' && within(s, x, y, 2).some((k) => s.tiles[k].terrain === 'mountain')) v += 6;
  // a city far from the capital is hard to keep loyal, harder still under a king
  const cap = capitalOf(s, pid);
  if (cap) {
    const far = dist(s, cap.x, cap.y, x, y);
    v -= distanceLoss(far) * 3 + (far > LOYAL_REACH && s.players[pid].government === 'monarchy' ? 3 : 0);
  }
  return v;
}
function settlerAction(s: State, m: Memo, u: Unit, occ: Occupancy): Action | null {
  const pid = u.owner;
  const here = idx(s, u.x, u.y);
  const first = !s.cities.some((c) => c.owner === pid);
  if (first && !foundBlock(s, pid, u.x, u.y)) return { type: 'found', unit: u.id };
  let goal = m.goals.get(u.id);
  if (goal === undefined) {
    const f = field(s, m, here, walkOf(s, pid));
    let bv = -Infinity; goal = -1;
    for (const i of within(s, u.x, u.y, first ? 4 : 9)) {
      if (f[i] < 0 || f[i] > 14) continue;
      if (enemiesNear(s, pid, i % s.w, Math.floor(i / s.w), 2).length) continue;
      const v = siteScore(s, pid, i) - f[i] * 0.6;
      if (v > bv) { bv = v; goal = i; }
    }
    if (goal < 0 && !first && hasTech(s, pid, 'sailing')) {
      const fs = field(s, m, here, walkOf(s, pid), true);
      for (const i of within(s, u.x, u.y, 12)) {
        if (fs[i] < 0 || fs[i] > 20 || isWater(s.tiles[i])) continue;
        if (enemiesNear(s, pid, i % s.w, Math.floor(i / s.w), 2).length) continue;
        const v = siteScore(s, pid, i) - fs[i] * 0.8;
        if (v > bv) { bv = v; goal = i; }
      }
    }
    m.goals.set(u.id, goal);
    if (goal < 0) noSite.set(`${s.seed}:${pid}`, s.turn + 15);
  }
  if (goal < 0) return null;
  if (goal === here) return u.moves > 0 ? { type: 'found', unit: u.id } : null;
  return m.moved.has(u.id) ? null : stepToward(s, m, u, goal, occ);
}
function builderAction(s: State, m: Memo, u: Unit, occ: Occupancy): Action | null {
  const pid = u.owner;
  const here = idx(s, u.x, u.y);
  if (u.moves <= 0) return null;
  let goal = m.goals.get(u.id);
  if (goal === undefined) {
    const f = field(s, m, here, walkOf(s, pid));
    let bv = 0; goal = -1;
    const taken = new Set([...m.goals.values()]);
    for (const c of s.cities) {
      if (c.owner !== pid || dist(s, c.x, c.y, u.x, u.y) > 12) continue;
      for (const i of within(s, c.x, c.y, 3)) {
        let far = f[i];
        if (far < 0 && isWater(s.tiles[i])) for (const n of neighbors(s, i)) if (f[n] >= 0 && (far < 0 || f[n] + 2 < far)) far = f[n] + 2;
        if (far < 0 || taken.has(i)) continue;
        if (occ.civ.has(i) && i !== here) continue;
        const v = jobValue(s, pid, i).v - far * 0.4;
        if (v > bv) { bv = v; goal = i; }
      }
    }
    m.goals.set(u.id, goal);
  }
  if (goal < 0) return null;
  if (goal === here) {
    const job = jobValue(s, pid, here).job;
    return job && !jobBlock(s, pid, here, job) ? { type: 'work', unit: u.id, job } : null;
  }
  return m.moved.has(u.id) ? null : stepToward(s, m, u, goal, occ);
}

/** The city this player's army marches on, if any. */
function pickTarget(s: State, m: Memo): City | null {
  if (m.target !== undefined) return m.target;
  const pid = s.current, p = s.players[pid];
  const mine = s.cities.filter((c) => c.owner === pid);
  m.target = null;
  if (!mine.length) return null;
  const walk = walkOf(s, pid);
  const a = age(s);
  const fighters = armyOf(s, pid).length - mine.length;
  const restless = ruleOf(s, pid) === 'restless' && s.turn - p.foughtTurn >= 10;
  const busy = s.wars.some((w) => w.a === pid || w.b === pid);
  const cap = capitalOf(s, pid);
  // a rival one step from winning is everyone's business
  const threat = new Set<number>();
  for (const o of s.players) {
    if (o.id === pid || !o.alive) continue;
    const pr = victoryProgress(s, o.id);
    if (EARLY_VICTORIES.some((k) => nearVictory(k, pr[k]))) threat.add(o.id);
  }
  // a feared leader this player dislikes: a war on it may be joined without the usual army check
  const leagued = (o: number) => o !== NEUTRAL && s.feared.includes(o) && regard(s, m, o) < 0;
  const tainted = mostTainted(s) === pid;
  let bv = 0;
  for (const c of s.cities) {
    if (c.owner === pid || !p.explored[idx(s, c.x, c.y)]) continue;
    if (c.owner !== NEUTRAL) {
      const o = s.players[c.owner];
      if (p.difficulty === 'easy' && !o.ai && c.capital && a < 2) continue;
      if (a < 1) continue;
      if (!atWar(s, pid, c.owner)) {
        // a pact is kept, and no war is started on a realm well thought of, unless it is about to win
        if (!threat.has(c.owner) && (pactUntil(s, pid, c.owner) || regard(s, m, c.owner) > 40)) continue;
        // one war at a time: a rival at peace is a target only when no war is on and none is barred; a feared leader may be leagued against all the same
        if ((busy && !threat.has(c.owner) && !leagued(c.owner)) || declareBlock(s, pid, c.owner)) continue;
      }
    } else if (c.state && standing(s, c, pid) !== 'none') continue;
    const f = field(s, m, idx(s, c.x, c.y), walk);
    let near = Infinity;
    for (const o of mine) { const d = f[idx(s, o.x, o.y)]; if (d >= 0 && d < near) near = d; }
    if (near === Infinity && a >= 1 && hasTech(s, pid, 'sailing')) {
      const fs = field(s, m, idx(s, c.x, c.y), walk, true);
      for (const o of mine) { const d = fs[idx(s, o.x, o.y)]; if (d >= 0 && d * 1.5 + 4 < near) near = d * 1.5 + 4; }
    }
    if (near === Infinity) continue;
    const walls = c.buildings.includes('walls');
    const disliked = c.owner !== NEUTRAL && regard(s, m, c.owner) < TRADE_OPINION;
    // war comes sooner on a realm disliked
    const need = (c.state ? 5 + a : c.owner === NEUTRAL ? 3 : 4 + a) + (walls ? 2 : 0) - (restless ? 1 : 0) - (p.difficulty === 'hard' ? 1 : 0) - (disliked && !atWar(s, pid, c.owner) ? 1 : 0);
    if (fighters < need && !(leagued(c.owner) && fighters >= 2)) continue;
    // a restless city is a weak one; a city far from our capital will be hard to hold
    const hold = c.dark || !cap ? 1 : 1 - 0.1 * Math.min(3, distanceLoss(dist(s, cap.x, cap.y, c.x, c.y)));
    // the Citadel is worth more while thralls pour from it, and most to the realm they are drawn to
    const v = (20 + c.size * 2 + (c.capital ? 6 : 0)) / Math.pow(near + 4, 1.4) / (walls ? 1.5 : 1) * (c.dark ? 1.8 * (thrallTide(s) ? 1.3 : 1) * (tainted ? 1.2 : 1) : c.state ? 0.5 : 1) * (threat.has(c.owner) ? 2 : 1)
      * (cityRestless(c) ? 1.3 : 1) * hold * (disliked ? 1.1 : 1);
    if (v > bv) { bv = v; m.target = c; }
  }
  return m.target;
}
function assignGarrisons(s: State, m: Memo): Map<number, number> {
  if (m.garrisons) return m.garrisons;
  const pid = s.current;
  const g = new Map<number, number>();
  const free = armyOf(s, pid).filter((u) => { const d = unitDef(s, u); return d.cls !== 'scout' && d.cls !== 'naval' && d.cls !== 'siege' && !d.flying; });
  // cities whose loyalty is slipping are manned first
  const order = s.cities.filter((c) => c.owner === pid);
  const shaky = order.filter((c) => wavering(s, m, c));
  for (const c of [...shaky, ...order.filter((c) => !shaky.includes(c))]) {
    let best: Unit | undefined, bd = 99;
    for (const u of free) {
      if (g.has(u.id)) continue;
      const d = dist(s, u.x, u.y, c.x, c.y) - (unitDef(s, u).cls === 'ranged' ? 0.5 : 0);
      if (d < bd) { bd = d; best = u; }
    }
    if (best && bd <= 8) g.set(best.id, idx(s, c.x, c.y));
  }
  m.garrisons = g;
  return g;
}

function bestAttack(s: State, u: Unit, target: City | null, hold: boolean): Action | null {
  const d = unitDef(s, u);
  if (u.attacksLeft <= 0 || u.embarked) return null;
  const range = unitRange(s, u);
  let best: Action | null = null, bv = 0;
  for (const e of s.units) {
    if (!hostile(s, e.owner, u.owner) || isCivilian(e) || dist(s, u.x, u.y, e.x, e.y) > range) continue;
    if (attackBlock(s, u, e)) continue;
    const pv = previewAttack(s, u, e);
    if (pv.dies) continue;
    if (hold && !pv.ranged && !pv.kills) continue; // a garrison does not leave its post for a trade of blows
    if (hold && !pv.ranged) continue;
    const v = pv.toDefender * (pv.kills ? 2.5 : 1) - pv.toAttacker * (u.hp < 50 ? 1.6 : 1) + (pv.ranged ? 10 : 0);
    if (v > bv) { bv = v; best = { type: 'attack', unit: u.id, target: e.id }; }
  }
  for (const c of s.cities) {
    if (c.owner === u.owner || dist(s, u.x, u.y, c.x, c.y) > range) continue;
    if (target !== c && !(c.hp <= 0 && d.ranged === 0)) continue;
    if (cityAttackBlock(s, u, c) || hold) continue;
    const pv = previewCityAttack(s, u, c);
    if (pv.dies) continue;
    if (!pv.ranged && !pv.kills && (u.hp - pv.toAttacker < 30 || pv.toAttacker > pv.toDefender * 2.5)) continue;
    const v = pv.kills ? 500 : 12 + pv.toDefender - pv.toAttacker * 0.5;
    if (v > bv) { bv = v; best = { type: 'attackCity', unit: u.id, city: c.id }; }
  }
  return best;
}

function soldierAction(s: State, m: Memo, u: Unit, occ: Occupancy): Action | null {
  const pid = u.owner, p = s.players[pid];
  const d = unitDef(s, u);
  const here = idx(s, u.x, u.y);
  if (!upgradeBlock(s, u) && p.gold - upgradeCost(s, u)! >= 60 && sustains(s, m, pid, d.upgradesTo!)) return { type: 'upgrade', unit: u.id };
  const post = assignGarrisons(s, m).get(u.id);
  const target = pickTarget(s, m);
  const atk = bestAttack(s, u, target, post === here);
  if (atk) return atk;
  if (u.moves <= 0 || m.moved.has(u.id)) {
    if (u.moves > 0 && !pillageBlock(s, u)) return { type: 'pillage', unit: u.id };
    return null;
  }
  if (post !== undefined) return post === here ? null : stepToward(s, m, u, post, occ);
  if (!pillageBlock(s, u) && (d.freePillage || u.hp < 80)) return { type: 'pillage', unit: u.id };
  const mine = s.cities.filter((c) => c.owner === pid);
  const home = mine.slice().sort((a, b) => dist(s, a.x, a.y, u.x, u.y) - dist(s, b.x, b.y, u.x, u.y))[0];
  // the wounded fall back
  if (u.hp < 40 && home) return dist(s, home.x, home.y, u.x, u.y) <= 1 ? null : stepToward(s, m, u, idx(s, home.x, home.y), occ, 1);
  // defend the realm
  let foe: Unit | undefined, fd = 99;
  if (d.cls !== 'scout') for (const c of mine) for (const e of enemiesNear(s, pid, c.x, c.y, 4)) {
    const dd = dist(s, e.x, e.y, u.x, u.y);
    if (dd < fd && dd <= 10) { fd = dd; foe = e; }
  }
  // ruins are worth a detour, and a lair near home is worth clearing
  const site = foe ? -1 : nearSite(s, m, u, d.cls !== 'scout' && u.hp >= 60 ? mine : []);
  if (site >= 0 && !enemiesNear(s, pid, site % s.w, Math.floor(site / s.w), 1).some((e) => e.roams)) {
    const step = stepToward(s, m, u, site, occ);
    if (step) return step;
  }
  if (d.cls === 'scout' || (!mine.length && !target)) return explore(s, m, u, occ);
  if (foe) return stepToward(s, m, u, idx(s, foe.x, foe.y), occ, d.ranged > 0 ? 2 : 1);
  if (target) {
    const ti = idx(s, target.x, target.y);
    const army = armyOf(s, pid).filter((x) => assignGarrisons(s, m).get(x.id) === undefined && unitDef(s, x).cls !== 'scout');
    const close = army.filter((x) => dist(s, x.x, x.y, target.x, target.y) <= 5).length;
    const ready = close >= Math.max(2, Math.ceil(army.length * 0.6)) || target.hp < 100;
    const dd = dist(s, u.x, u.y, target.x, target.y);
    const keep = d.ranged > 0 ? Math.min(2, unitRange(s, u)) : 1;
    if (dd > 4 || ready) return stepToward(s, m, u, ti, occ, dd > 4 && !ready ? 4 : keep);
    return null;
  }
  if (age(s) === 0 && u.type !== 'catapult') {
    // early on, spare soldiers look around near home
    const far = home ? dist(s, home.x, home.y, u.x, u.y) : 0;
    if (far <= 6) return explore(s, m, u, occ, home);
  }
  if (home && dist(s, home.x, home.y, u.x, u.y) > 2) return stepToward(s, m, u, idx(s, home.x, home.y), occ, 2);
  return null;
}
function navalAction(s: State, m: Memo, u: Unit, occ: Occupancy): Action | null {
  const pid = u.owner, p = s.players[pid];
  if (!upgradeBlock(s, u) && p.gold - upgradeCost(s, u)! >= 60) return { type: 'upgrade', unit: u.id };
  const atk = bestAttack(s, u, null, false);
  if (atk) return atk;
  if (u.moves <= 0 || m.moved.has(u.id)) return null;
  const mine = s.cities.filter((c) => c.owner === pid);
  const home = mine.slice().sort((a, b) => dist(s, a.x, a.y, u.x, u.y) - dist(s, b.x, b.y, u.x, u.y))[0];
  const e = p.explored;
  const range = unitRange(s, u);
  // hunt what threatens the coast, else chart unknown water, else stay near home
  let foe: Unit | undefined, fd = 99;
  for (const c of mine) for (const x of enemiesNear(s, pid, c.x, c.y, 5)) {
    const dd = dist(s, x.x, x.y, u.x, u.y);
    if (dd < fd && dd <= 12 && (isWater(s.tiles[idx(s, x.x, x.y)]) || range > 1)) { fd = dd; foe = x; }
  }
  let best = -1, bv = foe ? -Math.abs(fd - range) : 0;
  for (const [i] of reachable(s, u, occ)) {
    const x = i % s.w, y = Math.floor(i / s.w);
    let v: number;
    if (foe) v = -Math.abs(dist(s, x, y, foe.x, foe.y) - range);
    else {
      v = aiRand(m) * 0.5;
      for (const k of within(s, x, y, 2)) if (!e[k]) v += 1;
      if (v < 1) v = home && dist(s, home.x, home.y, u.x, u.y) > 4 ? 0.9 - dist(s, home.x, home.y, x, y) * 0.01 : 0;
    }
    if (v > bv + 1e-9) { bv = v; best = i; }
  }
  return best < 0 ? null : { type: 'move', unit: u.id, x: best % s.w, y: Math.floor(best / s.w) };
}
/** The nearest known ruin within 6 tiles, or a known lair within 6 tiles that lies within 7 of one of `cities`; else -1. */
function nearSite(s: State, m: Memo, u: Unit, cities: City[]): number {
  const e = s.players[u.owner].explored;
  const here = idx(s, u.x, u.y);
  const flying = !!unitDef(s, u).flying;
  let best = -1, bd = 99;
  for (const i of within(s, u.x, u.y, 6)) {
    const t = s.tiles[i];
    if (i === here || !e[i] || !(t.ruin || t.lair)) continue;
    const x = i % s.w, y = Math.floor(i / s.w);
    if (!t.ruin && !cities.some((c) => dist(s, c.x, c.y, x, y) <= 7)) continue;
    if (!flying && field(s, m, i, walkOf(s, u.owner))[here] < 0) continue;
    // a guard this soldier would lose to is left for someone stronger
    const guard = s.units.find((g) => g.x === x && g.y === y && g.owner !== u.owner && !isCivilian(g));
    if (guard && !hostile(s, guard.owner, u.owner)) continue;
    if (guard) {
      const pv = previewAttack(s, u, guard);
      if (pv.dies || pv.toDefender < pv.toAttacker) continue;
    }
    const dd = dist(s, u.x, u.y, x, y) + (t.ruin ? 0 : 2);
    if (dd < bd) { bd = dd; best = i; }
  }
  return best;
}
const POLICY_ORDER: Record<string, string[]> = {
  orcs: ['tradition', 'frontier', 'discipline', 'commerce'], drakkull: ['tradition', 'frontier', 'learning', 'discipline'],
  darkelves: ['tradition', 'learning', 'masons', 'commerce'], halflings: ['commerce', 'caravans', 'tradition', 'patronage'],
};
const GOV_OF: Record<string, string> = { orcs: 'warhost', drakkull: 'warhost', darkelves: 'magocracy', dwarves: 'monarchy', elves: 'monarchy' };
/** What a government is worth to this player: its bonus less its cost, with a lean to the race's old habit. */
function govScore(s: State, pid: number, g: string): number {
  const p = s.players[pid];
  const mine = s.cities.filter((c) => c.owner === pid);
  const n = mine.length;
  const cap = capitalOf(s, pid);
  const warlike = s.wars.some((w) => w.a === pid) || p.race === 'orcs' || p.race === 'drakkull';
  let v = GOV_OF[p.race] === g ? 6 : 0;
  switch (g) {
    case 'monarchy': {
      // the capital's gain, less the loyalty lost in every far city
      const far = cap ? mine.filter((c) => dist(s, cap.x, cap.y, c.x, c.y) > LOYAL_REACH) : [];
      v += 24 - far.reduce((k, c) => k + (c.loyalty < 60 ? 9 : 5), 0);
      break;
    }
    case 'republic':
      // gold and lore everywhere; dearer soldiers, and discontent in a war of its own making (orcs do not care)
      v += 6 * n - 1.5 * n * (warlike ? 1 : 0.4) - (warlike && p.race !== 'orcs' ? 3 * n : 0);
      break;
    case 'warhost':
      // food and production everywhere and cheaper soldiers; a lore lost in every city
      v += 6.5 * n - 3.5 * n + (warlike ? 2 * n : 0.8 * n) + 2;
      break;
    default:
      // mana, lore and a cast; a production lost in every city
      v += n * (p.race === 'darkelves' ? 3 : 1.2) + (p.race === 'darkelves' ? 7 : 3);
  }
  return v;
}
/** What a policy is worth to this player now. */
function policyScore(s: State, pid: number, id: string): number {
  const p = s.players[pid];
  const mine = s.cities.filter((c) => c.owner === pid);
  const n = mine.length;
  const lean = (POLICY_ORDER[p.race] ?? []).indexOf(id);
  let v = lean >= 0 ? 3 - lean * 0.5 : 0;
  switch (id) {
    case 'tradition': v += 9; break;
    case 'frontier': v += age(s) < 2 ? 1 * Math.max(0, cityTarget(s) - n) : 0; break;
    case 'commerce': v += 2 + 5 * mine.filter((c) => activeQuarter(c, 'market')).length + (income(s, pid).gold < 3 ? 8 : 0); break;
    case 'learning': v += 2 + 7 * mine.filter((c) => activeQuarter(c, 'academy')).length; break;
    case 'discipline': v += 6 + (s.wars.some((w) => w.a === pid || w.b === pid) ? 4 : 0); break;
    case 'masons': v += 8 + 2 * mine.reduce((k, c) => k + (c.wonders?.length ?? 0), 0); break;
    case 'patronage': v += 3 + 3 * cityStates(s).filter((c) => standing(s, c, pid) !== 'none').length; break;
    case 'caravans': v += 4 + 2.5 * (routesOf(s, pid).length + 1); break;
    default: break;
  }
  return v;
}
/** Government, policies, war and peace, gifts and trade routes. */
function realmPhase(s: State, m: Memo): Action | null {
  if (m.realmed) return null;
  const pid = s.current, p = s.players[pid];
  const ok = (a: Action) => (canDo(s, a) ? null : a);
  if (age(s) >= GOVERNMENT_AGE && !inTurmoil(s, pid) && (!p.government || s.turn - p.govTurn >= GOVERNMENT_COOLDOWN)) {
    const list = GOVERNMENTS.map((g) => ({ v: govScore(s, pid, g.id), x: g.id })).sort((a, b) => b.v - a.v);
    const now = list.find((g) => g.x === p.government);
    // a change brings turmoil: only for a clear gain, in peace, with every city steady
    const calm = !s.wars.some((w) => w.a === pid || w.b === pid) && s.cities.every((c) => c.owner !== pid || c.loyalty >= 70);
    if ((!now || (calm && list[0].v >= now.v + 14)) && list[0].x !== p.government && !governBlock(s, pid, list[0].x)) return { type: 'govern', government: list[0].x };
  }
  {
    // of each opposed pair still open, the better half; then the best of those
    const open = new Set(policiesLeft(s, pid).map((x) => x.id));
    const list: { v: number; x: string }[] = [];
    for (const [a, b] of POLICY_PAIRS) {
      if (!open.has(a) || !open.has(b)) continue;
      const va = policyScore(s, pid, a), vb = policyScore(s, pid, b);
      list.push(va >= vb ? { v: va, x: a } : { v: vb, x: b });
    }
    list.sort((a, b) => b.v - a.v);
    if (list.length && !adoptBlock(s, pid, list[0].x)) return { type: 'adopt', policy: list[0].x };
  }
  // war: declared when the army has picked a rival's city
  const target = pickTarget(s, m);
  if (target && target.owner !== NEUTRAL && !atWar(s, pid, target.owner)) {
    const a = ok({ type: 'declareWar', player: target.owner });
    if (a) return a;
  }
  // peace: a long war going nowhere, or one being lost
  for (const w of s.wars) {
    const o = w.a === pid ? w.b : w.b === pid ? w.a : -1;
    if (o < 0 || peaceBlock(s, pid, o)) continue;
    const len = s.turn - w.since;
    const losing = armyStrength(s, pid) < 0.7 * armyStrength(s, o);
    const stalled = len >= 15 && (!target || target.owner !== o);
    // a war on a realm this one thinks well of is ended sooner
    const fond = len >= 8 && regard(s, m, o) > 20 && (!target || target.owner !== o);
    if ((len >= 8 && losing) || stalled || fond || len >= 30) return { type: 'peace', player: o };
  }
  const inc = income(s, pid);
  // trade routes: the richest destination for each city that has none
  if (hasTech(s, pid, 'trade') && routesOf(s, pid).length < routeCapacity(s, pid)) {
    let best: Action | null = null, bv = 0;
    for (const c of s.cities) {
      if (c.owner !== pid || routeFrom(s, c.id)) continue;
      for (const t of routeTargets(s, pid, c)) {
        const y = routeYield(s, { owner: pid, from: c.id, to: t.id, toOwner: t.owner, until: 0 });
        const v = y.gold + y.lore + (t.state ? 1.5 : 0);
        if (v > bv) { bv = v; best = { type: 'route', from: c.id, to: t.id }; }
      }
    }
    if (best && !canDo(s, best)) return best;
  }
  // trade: buy a resource the army needs and lacks, sell from a full store
  if (hasTech(s, pid, 'trade')) {
    const si = stockIncome(s, pid);
    const others = s.players.filter((o) => o.id !== pid && o.alive);
    const rested = (o: number) => s.players[o].ai || s.turn - (p.dealt?.[o] ?? -99) >= 10;
    for (const r of STRATEGICS) {
      if (!aiDealsIn(r)) continue;
      const lot = { kind: r, n: TRADE_LOT };
      // crystal is wanted by a realm that knows, or is studying, a spell that draws on it
      const wanted = r === 'crystal' ? [...p.spells, ...(p.study ? [p.study] : [])].some((id) => SPELL_BY_ID[id].crystal > 0)
        : (Object.keys(UNITS) as UnitType[]).some((t) => { const d = unitDefFor(p.race, t); return (d.needs?.[r] ?? 0) > 0 && (!d.tech || p.techs.includes(d.tech)) && raceCanTrain(p.race, t); });
      // buy what the army lacks, and above all what it has run out of
      if ((wanted && p.stock[r] < TRADE_LOT && si[r] === 0) || p.short.includes(r)) {
        for (const o of others) {
          if (!rested(o.id) || o.stock[r] < 2 * TRADE_LOT || regard(s, m, o.id) < TRADE_OPINION) continue;
          const price = o.ai ? tradeQuote(s, pid, o.id, 'buy', r)! : Math.round(GOOD_VALUE[r] * TRADE_LOT * 1.25);
          if (price > p.gold - 60) continue;
          const a: Action = { type: 'trade', player: o.id, give: { kind: 'gold', n: price }, get: lot };
          if (!canDo(s, a)) return a;
        }
      }
      if (p.stock[r] >= 15 && si[r] > 0 && !(r === 'crystal' && wanted && p.stock[r] < 18)) {
        for (const o of others) {
          if (!rested(o.id) || o.stock[r] >= 2 * TRADE_LOT || regard(s, m, o.id) < TRADE_OPINION) continue;
          const price = o.ai ? tradeQuote(s, pid, o.id, 'sell', r)! : GOOD_VALUE[r] * TRADE_LOT;
          if (price < GOOD_VALUE[r] * TRADE_LOT * 0.75) continue;
          const a: Action = { type: 'trade', player: o.id, give: lot, get: { kind: 'gold', n: price } };
          if (!canDo(s, a)) return a;
        }
      }
    }
  }
  // gifts: spare gold wins a city-state over
  if (inc.gold >= 3 && p.gold >= giftCost(age(s)) + 90) {
    let best: City | undefined, bv = -1;
    for (const c of cityStates(s)) {
      if (giftBlock(s, pid, c) || standing(s, c, pid) === 'ally') continue;
      const v = c.state!.influence[pid] - Math.max(0, ...c.state!.influence.filter((_, k) => k !== pid)) * 0.5;
      if (v > bv) { bv = v; best = c; }
    }
    if (best) return { type: 'gift', city: best.id };
  }
  // goodwill: gold to a stronger neighbour who is no friend, or to a realm a little short of a pact; and a pact where one can be had
  {
    const mineArmy = armyStrength(s, pid);
    const warring = s.wars.some((w) => w.a === pid || w.b === pid);
    const peers = s.players.filter((o) => o.id !== pid && o.alive && !atWar(s, pid, o.id) && !canDo(s, { type: 'giftGold', player: o.id, gold: 10 }));
    for (const o of peers) {
      if (pactUntil(s, pid, o.id) || (target && target.owner === o.id) || regard(s, m, o.id) < 0) continue;
      // a pact serves when they are no weaker than us, or when we are busy elsewhere; never with a leader we fear
      if (s.feared.includes(o.id) || !(warring || armyStrength(s, o.id) >= 0.8 * mineArmy)) continue;
      const a: Action = { type: 'pact', player: o.id };
      if (!canDo(s, a)) return a;
    }
    if (!m.gifted && inc.gold >= 3 && p.gold >= 220) {
      let best = -1, bv = 0;
      for (const o of peers) {
        if (pactUntil(s, pid, o.id) || (target && target.owner === o.id) || s.feared.includes(o.id)) continue;
        const their = opinion(s, o.id, pid);
        if (their >= PACT_AT) continue;
        const given = opinionLines(s, o.id, pid).find((l) => l[0] === MEMORY_LABEL.gift)?.[1] ?? 0;
        if (given >= OPINION_GIFT_CAP) continue;
        const theirArmy = armyStrength(s, o.id);
        const strong = theirArmy > 1.2 * mineArmy;
        if (their < -30 || (!strong && their < PACT_AT - 15)) continue;
        const v = theirArmy / Math.max(1, mineArmy) + (their >= PACT_AT - 15 ? 1 : 0);
        if (v > bv) { bv = v; best = o.id; }
      }
      m.gifted = true;
      if (best >= 0) return { type: 'giftGold', player: best, gold: 100 };
    }
  }
  m.realmed = true;
  return null;
}
function spellPhase(s: State, m: Memo): Action | null {
  const pid = s.current, p = s.players[pid];
  if (m.spelled || p.casts >= castsAllowed(s, pid)) return null;
  const known = new Set(knownSpells(s, pid).map((d) => d.id));
  if (!known.size) { m.spelled = true; return null; }
  const reserve = p.race === 'darkelves' ? 40 : 0;
  const can = (spell: SpellId, x: number, y: number, spare = 0): Action | null => {
    const a: Action = { type: 'cast', spell, x, y };
    return known.has(spell) && p.mana - spellCost(s, pid, spell) >= reserve + spare && !canDo(s, a) ? a : null;
  };
  const xy = (i: number): [number, number] => [i % s.w, Math.floor(i / s.w)];
  const mine = s.cities.filter((c) => c.owner === pid);
  // dread: lift it when it is high or our own share of it is; add to it only while it is low and thralls are not drawn to us
  if (s.dark.dread >= 40 || p.taint >= 10) { const a = can('hallow', 0, 0); if (a) return a; }
  const shadow = s.dark.dread < 70 && !(s.dark.city !== undefined && mostTainted(s) === pid);
  for (const c of mine) {
    const foes = enemiesNear(s, pid, c.x, c.y, 5);
    for (const e of foes) {
      const hit = known.has('meteor') ? meteorHits(s, pid, e.x, e.y) : null;
      const a = (e.roams ? can('banish', e.x, e.y) : null)
        ?? (hit && hit.units.reduce((n, h) => n + Math.min(h[1], h[0].hp), 0) >= 55 ? can('meteor', e.x, e.y) : null)
        ?? (e.hp <= 30 || e.roams ? can('firebolt', e.x, e.y) : null);
      if (a) return a;
    }
    if (!foes.length) continue;
    // thralls at the gates may be turned; a wall of flame goes where the nearest enemy would step next
    if (shadow && known.has('dominion') && dominionThralls(s, c.x, c.y).length >= 2) { const a = can('dominion', c.x, c.y); if (a) return a; }
    const ci = idx(s, c.x, c.y);
    if (known.has('flamewall') && !neighbors(s, ci).some((n) => burning(s, n, pid))) {
      const e = foes.slice().sort((a, b) => dist(s, a.x, a.y, c.x, c.y) - dist(s, b.x, b.y, c.x, c.y) || a.id - b.id)[0];
      const step = neighbors(s, ci).filter((n) => isOpenLand(s.tiles[n]) && !s.units.some((u) => idx(s, u.x, u.y) === n))
        .sort((a, b) => dist(s, ...xy(a), e.x, e.y) - dist(s, ...xy(b), e.x, e.y) || a - b)[0];
      if (step !== undefined && dist(s, e.x, e.y, c.x, c.y) >= 2) { const a = can('flamewall', ...xy(step)); if (a) return a; }
    }
    if (shadow && foes.length >= 2 && known.has('raisethrall')) {
      const spot = neighbors(s, ci).find((n) => !castBlock(s, pid, 'raisethrall', ...xy(n)));
      if (spot !== undefined) { const a = can('raisethrall', ...xy(spot)); if (a) return a; }
    }
  }
  for (const u of s.units) if (u.owner === pid && !isCivilian(u) && u.hp <= 50) { const a = can('mend', u.x, u.y); if (a) return a; }
  // a city whose loyalty is draining is given sanctuary
  if (known.has('sanctuary')) for (const c of mine) if (!c.capital && c.loyalty < 50 && loyaltyOf(s, m, c).total < 0) { const a = can('sanctuary', c.x, c.y); if (a) return a; }
  // the war: a call to arms as the army closes, and fire, blight and doubt on the city it marches on
  const target = pickTarget(s, m);
  if (target && target.owner !== NEUTRAL && atWar(s, pid, target.owner)) {
    const close = armyOf(s, pid).filter((u) => dist(s, u.x, u.y, target.x, target.y) <= 4).length;
    if (close >= 3) { const a = can('warcall', 0, 0) ?? can('foresight', 0, 0, 40); if (a) return a; }
    const a = (target.hp > 60 && close >= 2 ? can('meteor', target.x, target.y) : null) ?? (target.loyalty < 60 && !target.capital ? can('sway', target.x, target.y) : null)
      ?? (shadow ? can('blight', target.x, target.y, 30) : null);
    if (a) return a;
    if (close >= 3 && known.has('veil')) {
      const lead = armyOf(s, pid).filter((u) => dist(s, u.x, u.y, target.x, target.y) <= 4 && (u.veiled ?? 0) < s.turn).sort((x, y) => x.id - y.id)[0];
      const v = lead ? can('veil', lead.x, lead.y, 30) : null;
      if (v) return v;
    }
  }
  if (target?.dark && known.has('warcall') && armyOf(s, pid).filter((u) => dist(s, u.x, u.y, target.x, target.y) <= 4).length >= 3) { const a = can('warcall', 0, 0); if (a) return a; }
  // spare mana: spoil an enemy's land, mend our own, bless a harvest
  if (p.mana >= reserve + 60) {
    if (shadow && known.has('wither') && s.wars.some((w) => w.a === pid || w.b === pid)) for (const c of mine) for (const i of within(s, c.x, c.y, 4)) {
      if (!s.tiles[i].improvement || s.tiles[i].pillaged) continue;
      const a = can('wither', ...xy(i), 40);
      if (a) return a;
    }
    if (known.has('regrowth')) for (const blightFirst of [true, false]) for (const c of mine) for (const i of within(s, c.x, c.y, 3)) {
      const t = s.tiles[i];
      if (tileOwner(s, t) !== pid) continue;
      if (blightFirst ? t.feature !== 'blightmoor' : !(t.improvement && t.pillaged)) continue;
      const a = can('regrowth', ...xy(i), 20);
      if (a) return a;
    }
    const c = mine.filter((x) => x.size < housing(s, x).total - 1).sort((a, b) => b.size - a.size)[0];
    const a = c ? can('harvest', c.x, c.y) : null;
    if (a) return a;
  }
  m.spelled = true;
  return null;
}
function explore(s: State, m: Memo, u: Unit, occ: Occupancy, leash?: City): Action | null {
  const e = s.players[u.owner].explored;
  const sight = unitDef(s, u).sight;
  let best = -1, bv = 0;
  for (const [i] of reachable(s, u, occ)) {
    if (isWater(s.tiles[i]) && !unitDef(s, u).flying) continue;
    const x = i % s.w, y = Math.floor(i / s.w);
    if (leash && dist(s, leash.x, leash.y, x, y) > 7) continue;
    let v = aiRand(m) * 0.5;
    for (const k of within(s, x, y, sight)) if (!e[k]) v += 1;
    if (enemiesNear(s, u.owner, x, y, 1).length) v -= 4;
    if (v > bv) { bv = v; best = i; }
  }
  if (best < 0 && !leash) {
    // nothing new in reach: head for the nearest unknown ground
    let goal = -1, gd = 99;
    for (let k = 0; k < 40; k++) {
      const i = Math.floor(aiRand(m) * s.tiles.length);
      if (e[i] || !isOpenLand(s.tiles[i])) continue;
      const dd = dist(s, u.x, u.y, i % s.w, Math.floor(i / s.w));
      if (dd < gd) { gd = dd; goal = i; }
    }
    return goal >= 0 ? stepToward(s, m, u, goal, occ) : null;
  }
  return best < 0 ? null : { type: 'move', unit: u.id, x: best % s.w, y: Math.floor(best / s.w) };
}

/** The next move of a unit exploring on its own, or null when it finds nothing new to head for. */
export function exploreStep(s: State, u: Unit): Action | null {
  const e = s.players[u.owner].explored;
  if (!s.tiles.some((t, i) => !e[i] && isOpenLand(t))) return null;
  return explore(s, getMemo(s), u, occupancy(s));
}

/** One legal action for the player whose turn it is; `endTurn` when there is nothing better to do. */
export function aiNextAction(s: State): Action {
  const m = getMemo(s);
  const pid = s.current, p = s.players[pid];
  if (++m.guard > 4000) return { type: 'endTurn' };
  if (!p.research) {
    const t = pickResearch(s, m);
    if (t) return { type: 'research', tech: t };
  }
  if (!p.study) {
    const sp = pickStudy(s, m);
    if (sp && !canDo(s, { type: 'study', spell: sp })) return { type: 'study', spell: sp };
  }
  for (const u of s.units) {
    if (u.owner !== pid || !promoOwed(u)) continue;
    const c = promoChoices(s, u);
    if (c.length) return { type: 'promote', unit: u.id, promo: c[p.difficulty === 'easy' ? Math.floor(aiRand(m) * c.length) : 0].id };
  }
  const ca = cityPhase(s, m);
  if (ca) return ca;
  const ra = realmPhase(s, m);
  if (ra) return ra;
  const sa = spellPhase(s, m);
  if (sa) return sa;
  const occ = occupancy(s);
  for (const u of s.units) {
    if (u.owner !== pid || m.done.has(u.id)) continue;
    let a: Action | null = null;
    if (u.type === 'settler') a = settlerAction(s, m, u, occ);
    else if (u.type === 'builder') a = builderAction(s, m, u, occ);
    else if (unitDef(s, u).cls === 'naval') a = navalAction(s, m, u, occ);
    else a = soldierAction(s, m, u, occ);
    if (a && !canDo(s, a)) {
      if (a.type === 'move') m.moved.add(u.id);
      return a;
    }
    m.done.add(u.id);
  }
  return { type: 'endTurn' };
}

