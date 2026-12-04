import {
  BUILDINGS, CIVS, EMBARKED_MOVE, EMBARKED_STRENGTH, IMPROVEMENTS, TECHS, TECH_COST, TECH_LIST,
  TERRAIN_YIELD, unitDefFor, type UnitDef,
} from './data';
import { AGE_TURNS, NEUTRAL, type City, type CivId, type Player, type State, type TechId, type Terrain, type Tile, type Unit } from './types';

export const idx = (s: State, x: number, y: number) => y * s.w + x;
export const inBounds = (s: State, x: number, y: number) => x >= 0 && y >= 0 && x < s.w && y < s.h;
export const tileAt = (s: State, x: number, y: number): Tile => s.tiles[y * s.w + x];
export const dist = (ax: number, ay: number, bx: number, by: number) => Math.max(Math.abs(ax - bx), Math.abs(ay - by));

const DIRS = [[-1, -1], [0, -1], [1, -1], [-1, 0], [1, 0], [-1, 1], [0, 1], [1, 1]];
export function neighbors(s: State, x: number, y: number): [number, number][] {
  const out: [number, number][] = [];
  for (const [dx, dy] of DIRS) if (inBounds(s, x + dx, y + dy)) out.push([x + dx, y + dy]);
  return out;
}

export const isWater = (t: Terrain) => t === 'coast' || t === 'ocean';
export const isOpenLand = (t: Terrain) => t === 'plains' || t === 'forest' || t === 'hills';

export const civOf = (s: State, owner: number): CivId | null => (owner === NEUTRAL ? null : s.players[owner].civ);
export const unitDef = (s: State, u: Unit): UnitDef => unitDefFor(civOf(s, u.owner), u.type);
export const hasTech = (s: State, owner: number, tech: TechId) => owner !== NEUTRAL && s.players[owner].techs.includes(tech);
export const unitById = (s: State, id: number) => s.units.find((u) => u.id === id);
export const cityById = (s: State, id: number) => s.cities.find((c) => c.id === id);
export const unitAt = (s: State, x: number, y: number) => s.units.find((u) => u.x === x && u.y === y);
export const cityAt = (s: State, x: number, y: number) => s.cities.find((c) => c.x === x && c.y === y);
export const age = (s: State): 0 | 1 | 2 => Math.min(2, Math.floor((s.turn - 1) / AGE_TURNS)) as 0 | 1 | 2;
export const AGE_NAMES = ['Ancient', 'Classical', 'Medieval'];

/** Player who owns the borders a tile lies in, or undefined. */
export function tileOwner(s: State, t: Tile): number | undefined {
  if (t.city === undefined) return undefined;
  return cityById(s, t.city)?.owner;
}

export function isMilitary(s: State, u: Unit): boolean {
  const d = unitDef(s, u);
  return d.strength > 0 || d.ranged > 0;
}

export function maxMoves(s: State, u: Unit): number {
  const d = unitDef(s, u);
  return u.embarked && !d.naval ? EMBARKED_MOVE : d.move;
}

function canEmbarkFrom(s: State, u: Unit, x: number, y: number): boolean {
  if (civOf(s, u.owner) === 'vikings') return true;
  const c = cityAt(s, x, y);
  return !!c && c.owner === u.owner && c.buildings.includes('harbour') && hasTech(s, u.owner, 'sailing');
}

/**
 * Tiles the unit can end its move on this turn, mapped to the move points left on arrival.
 * A unit with any points left may enter a passable tile; rough ground then ends its move.
 */
export function reachable(s: State, u: Unit): Map<number, number> {
  const result = new Map<number, number>();
  if (u.moves <= 0) return result;
  const def = unitDef(s, u);
  const civ = civOf(s, u.owner);
  const nav = hasTech(s, u.owner, 'navigation');
  const occupied = new Map<number, Unit>();
  for (const o of s.units) occupied.set(idx(s, o.x, o.y), o);
  // best[i] = [remaining, embarkedOnArrival]
  const best = new Map<number, { rem: number; emb: boolean }>();
  const start = idx(s, u.x, u.y);
  best.set(start, { rem: u.moves, emb: u.embarked });
  const queue: number[] = [start];
  while (queue.length) {
    // small maps: a linear scan for the best open node is plenty
    let qi = 0;
    for (let i = 1; i < queue.length; i++) if (best.get(queue[i])!.rem > best.get(queue[qi])!.rem) qi = i;
    const cur = queue.splice(qi, 1)[0];
    const here = best.get(cur)!;
    if (here.rem <= 0) continue;
    const cx = cur % s.w, cy = Math.floor(cur / s.w);
    for (const [nx, ny] of neighbors(s, cx, cy)) {
      const ni = idx(s, nx, ny);
      const t = s.tiles[ni];
      const occ = occupied.get(ni);
      if (occ && occ.owner !== u.owner) continue;
      let rem: number;
      let emb = false;
      if (def.naval) {
        if (isWater(t.terrain)) {
          if (t.terrain === 'ocean' && !nav) continue;
          rem = here.rem - 1;
        } else {
          const c = cityAt(s, nx, ny);
          if (!c || c.owner !== u.owner || !c.buildings.includes('harbour')) continue;
          rem = here.rem - 1;
        }
      } else if (isWater(t.terrain)) {
        if (t.terrain === 'ocean' && !nav) continue;
        if (here.emb) { rem = here.rem - 1; emb = true; }
        else if (canEmbarkFrom(s, u, cx, cy)) { rem = 0; emb = true; }
        else continue;
      } else {
        if (!isOpenLand(t.terrain)) continue;
        const c = cityAt(s, nx, ny);
        if (c && c.owner !== u.owner && !isMilitary(s, u)) continue;
        if (here.emb) rem = 0;
        else {
          let cost = t.terrain === 'plains' ? 1 : 2;
          if (t.terrain === 'forest' && civ === 'maya') cost = 1;
          if (t.road) cost = 0.5;
          rem = here.rem - cost;
        }
      }
      rem = Math.max(0, rem);
      const prev = best.get(ni);
      if (prev && prev.rem >= rem) continue;
      best.set(ni, { rem, emb });
      queue.push(ni);
    }
  }
  for (const [i, v] of best) if (i !== start && !occupied.has(i)) result.set(i, v.rem);
  return result;
}

export function visibleTiles(s: State, player: number): Uint8Array {
  const vis = new Uint8Array(s.w * s.h);
  const mark = (x: number, y: number, r: number) => {
    for (let yy = Math.max(0, y - r); yy <= Math.min(s.h - 1, y + r); yy++)
      for (let xx = Math.max(0, x - r); xx <= Math.min(s.w - 1, x + r); xx++) vis[yy * s.w + xx] = 1;
  };
  for (const u of s.units) if (u.owner === player) mark(u.x, u.y, tileAt(s, u.x, u.y).terrain === 'hills' ? 3 : 2);
  for (const c of s.cities) if (c.owner === player) mark(c.x, c.y, 3);
  return vis;
}

export function canSeeUnit(s: State, player: number, u: Unit, vis?: Uint8Array): boolean {
  if (u.owner === player) return true;
  const v = vis ?? visibleTiles(s, player);
  if (!v[idx(s, u.x, u.y)]) return false;
  if (civOf(s, u.owner) === 'maya' && tileAt(s, u.x, u.y).terrain === 'forest') {
    return s.units.some((o) => o.owner === player && dist(o.x, o.y, u.x, u.y) <= 1)
      || s.cities.some((c) => c.owner === player && dist(c.x, c.y, u.x, u.y) <= 1);
  }
  return true;
}

export function markExplored(s: State, player: number): void {
  const p = s.players[player];
  const vis = visibleTiles(s, player);
  for (let i = 0; i < vis.length; i++) if (vis[i]) p.explored[i] = 1;
}

// ---------- economy ----------

export function tileYield(s: State, owner: number, t: Tile): { food: number; gold: number } {
  const base = TERRAIN_YIELD[t.terrain];
  let food = base.food, gold = base.gold;
  if (t.terrain === 'ocean' && !hasTech(s, owner, 'navigation')) food = 0;
  if (t.improvement && t.resource) {
    const imp = IMPROVEMENTS[t.resource];
    food += imp.food; gold += imp.gold;
    if (imp.id === 'farm' && civOf(s, owner) === 'egypt') { food += 1; gold += 1; }
  }
  return { food, gold };
}

export interface Yields { food: number; gold: number; knowledge: number; worked: number[] }

export function cityYields(s: State, c: City): Yields {
  const out: Yields = { food: 2, gold: 5, knowledge: 2 + Math.floor(c.size / 2), worked: [] };
  if (c.owner === NEUTRAL) return out;
  const centre = idx(s, c.x, c.y);
  const foodWeight = c.size < 4 ? 2 : 1.2;
  const cand: { i: number; food: number; gold: number; v: number }[] = [];
  for (let i = 0; i < s.tiles.length; i++) {
    if (s.tiles[i].city !== c.id || i === centre) continue;
    const y = tileYield(s, c.owner, s.tiles[i]);
    if (y.food + y.gold > 0) cand.push({ i, ...y, v: y.food * foodWeight + y.gold });
  }
  cand.sort((a, b) => b.v - a.v || a.i - b.i);
  for (const t of cand.slice(0, c.size)) { out.food += t.food; out.gold += t.gold; out.worked.push(t.i); }
  if (c.buildings.includes('granary')) out.food += 2;
  if (c.buildings.includes('library')) out.knowledge += 2;
  if (c.buildings.includes('market')) out.gold += civOf(s, c.owner) === 'mali' ? 4 : 3;
  if (hasTech(s, c.owner, 'philosophy')) out.knowledge += 1;
  if (civOf(s, c.owner) === 'mali' && c.capitalOf === c.owner) out.gold += 2;
  if (civOf(s, c.owner) === 'china') out.knowledge += 1;
  const p = s.players[c.owner];
  if (p.ai && p.difficulty === 'hard') {
    out.gold = Math.floor(out.gold * 1.25);
    out.knowledge = Math.floor(out.knowledge * 1.25);
  }
  return out;
}

export const growthNeeded = (c: City) => 6 + 4 * c.size;
export const MAX_CITY_SIZE = 10;
export const techCost = (tech: TechId) => TECH_COST[TECHS[tech].tier];

export function availableTechs(s: State, player: number): TechId[] {
  const p = s.players[player];
  const a = age(s);
  return TECH_LIST.filter((t) => !p.techs.includes(t.id) && t.tier <= a + 1 && (!t.requires || p.techs.includes(t.requires))).map((t) => t.id);
}

export function upkeep(s: State, player: number): number {
  const units = s.units.filter((u) => u.owner === player).length;
  const cities = s.cities.filter((c) => c.owner === player).length;
  return Math.max(0, units - 2 * cities) * 2;
}

export function income(s: State, player: number): { gold: number; knowledge: number } {
  let gold = 0, knowledge = 0;
  for (const c of s.cities) if (c.owner === player) { const y = cityYields(s, c); gold += y.gold; knowledge += y.knowledge; }
  return { gold: gold - upkeep(s, player), knowledge };
}

export function fame(s: State, player: number): number {
  const p = s.players[player];
  const cities = s.cities.filter((c) => c.owner === player);
  return 2 * cities.reduce((n, c) => n + c.size, 0) + 10 * cities.length + 5 * p.techs.length + p.bonusFame;
}

export function fameBreakdown(s: State, player: number) {
  const p = s.players[player];
  const cities = s.cities.filter((c) => c.owner === player);
  return {
    population: 2 * cities.reduce((n, c) => n + c.size, 0),
    cities: 10 * cities.length,
    techs: 5 * p.techs.length,
    bonus: p.bonusFame,
  };
}

export function armyStrength(s: State, player: number): number {
  let n = 0;
  for (const u of s.units) if (u.owner === player) { const d = unitDef(s, u); n += Math.max(d.strength, d.ranged); }
  return n;
}

// ---------- combat ----------

export interface AttackPreview { toDefender: number; toAttacker: number; kills: boolean; dies: boolean; ranged: boolean }

function healthFactor(s: State, u: Unit): number {
  return civOf(s, u.owner) === 'japan' ? 1 : 0.5 + (0.5 * u.hp) / 100;
}

export function previewAttack(s: State, a: Unit, d: Unit): AttackPreview {
  const A = unitDef(s, a), D = unitDef(s, d);
  const ranged = A.ranged > 0 && !a.embarked;
  const aViking = civOf(s, a.owner) === 'vikings', dViking = civOf(s, d.owner) === 'vikings';
  const aBase = ranged ? A.ranged : a.embarked && !aViking ? EMBARKED_STRENGTH : A.strength;
  const dBase = d.embarked && !dViking && !D.naval ? EMBARKED_STRENGTH : D.strength;
  if (D.strength === 0 && D.ranged === 0) return { toDefender: d.hp, toAttacker: 0, kills: true, dies: false, ranged };
  let am = 1, dm = 1;
  let flank = 0;
  for (const o of s.units) if (o.owner === a.owner && o.id !== a.id && dist(o.x, o.y, d.x, d.y) === 1) flank++;
  am += 0.1 * Math.min(3, flank);
  if (a.type === 'spearman' && D.mounted) am += 0.5;
  const dTile = tileAt(s, d.x, d.y), aTile = tileAt(s, a.x, a.y);
  const dCity = cityAt(s, d.x, d.y);
  const inCity = !!dCity && dCity.owner === d.owner;
  if (a.type === 'catapult' && inCity) am += 0.5;
  if (A.forestBonus && aTile.terrain === 'forest') am += A.forestBonus;
  if (inCity) dm += dCity!.buildings.includes('walls') ? 1 : 0.5;
  else if (!d.embarked && (dTile.terrain === 'forest' || dTile.terrain === 'hills')) dm += 0.25;
  if (d.type === 'spearman' && A.mounted) dm += 0.5;
  if (D.forestBonus && dTile.terrain === 'forest') dm += D.forestBonus;
  const ea = aBase * healthFactor(s, a) * am;
  const ed = dBase * healthFactor(s, d) * dm;
  const share = ea / (ea + ed);
  const toDefender = Math.round(60 * share);
  const toAttacker = ranged ? 0 : Math.round(50 * (1 - share));
  return { toDefender, toAttacker, kills: toDefender >= d.hp, dies: toAttacker >= a.hp, ranged };
}

/** Why the attack is not allowed, or null if it is. */
export function attackProblem(s: State, a: Unit, d: Unit, vis?: Uint8Array): string | null {
  const A = unitDef(s, a);
  if (a.owner === d.owner) return 'That is your own unit';
  if (a.attacksLeft <= 0) return 'This unit cannot attack again this turn';
  if (A.strength === 0 && A.ranged === 0) return 'This unit cannot fight';
  const viking = civOf(s, a.owner) === 'vikings';
  if (a.embarked && !viking) return 'Units cannot attack from boats';
  const ranged = A.ranged > 0 && !a.embarked;
  const dd = dist(a.x, a.y, d.x, d.y);
  if (ranged ? dd > A.range : dd !== 1) return 'Out of range';
  if (a.type === 'catapult' && a.moved) return 'Catapults cannot move and fire in one turn';
  if (!ranged) {
    const onWater = isWater(tileAt(s, d.x, d.y).terrain);
    if (onWater && !a.embarked) return 'Cannot reach a unit at sea';
  }
  if (!canSeeUnit(s, a.owner, d, vis)) return 'Target is not visible';
  return null;
}

export function attackTargets(s: State, a: Unit): Unit[] {
  if (a.attacksLeft <= 0) return [];
  const vis = visibleTiles(s, a.owner);
  return s.units.filter((d) => d.owner !== a.owner && dist(a.x, a.y, d.x, d.y) <= 3 && attackProblem(s, a, d, vis) === null);
}

export function foundProblem(s: State, u: Unit): string | null {
  if (u.type !== 'settler') return 'Only settlers found cities';
  if (u.embarked) return 'Land first';
  const t = tileAt(s, u.x, u.y);
  if (!isOpenLand(t.terrain)) return 'Cannot build a city here';
  if (s.cities.some((c) => dist(c.x, c.y, u.x, u.y) < 3)) return 'Too close to another city';
  const owner = tileOwner(s, t);
  if (owner !== undefined && owner !== u.owner) return 'Inside another border';
  return null;
}

/** Where a unit trained in this city would appear, or -1 if every spot is blocked. */
export function spawnTile(s: State, c: City, naval: boolean): number {
  if (!unitAt(s, c.x, c.y)) return idx(s, c.x, c.y);
  for (const [nx, ny] of neighbors(s, c.x, c.y)) {
    const t = tileAt(s, nx, ny);
    if (unitAt(s, nx, ny)) continue;
    if (naval ? !isWater(t.terrain) : !isOpenLand(t.terrain)) continue;
    const oc = cityAt(s, nx, ny);
    if (oc && oc.owner !== c.owner) continue;
    return idx(s, nx, ny);
  }
  return -1;
}

export function trainCost(s: State, c: City, type: Unit['type']): number {
  return unitDefFor(civOf(s, c.owner), type).cost;
}

export function trainProblem(s: State, c: City, type: Unit['type']): string | null {
  const p = s.players[c.owner] as Player | undefined;
  if (!p) return 'Not your city';
  const d = unitDefFor(p.civ, type);
  if (c.trained) return 'This city already trained a unit this turn';
  if (d.tech && !p.techs.includes(d.tech)) return `Needs ${TECHS[d.tech].name}`;
  if (type === 'settler' && c.size < 2) return 'City must be size 2 or more';
  if (type === 'warship' && !c.buildings.includes('harbour')) return 'Needs a harbour';
  if (p.gold < d.cost) return 'Not enough gold';
  if (spawnTile(s, c, !!d.naval) < 0) return 'No free tile next to the city';
  return null;
}

export function buildProblem(s: State, c: City, b: keyof typeof BUILDINGS): string | null {
  const p = s.players[c.owner] as Player | undefined;
  if (!p) return 'Not your city';
  const d = BUILDINGS[b];
  if (c.buildings.includes(b)) return 'Already built';
  if (!p.techs.includes(d.tech)) return `Needs ${TECHS[d.tech].name}`;
  if (b === 'harbour' && !neighbors(s, c.x, c.y).some(([x, y]) => isWater(tileAt(s, x, y).terrain))) return 'City is not on the coast';
  if (p.gold < d.cost) return 'Not enough gold';
  return null;
}

export function improveProblem(s: State, player: number, x: number, y: number): string | null {
  const t = tileAt(s, x, y);
  if (tileOwner(s, t) !== player) return 'Outside your borders';
  if (!t.resource) return 'Nothing to improve here';
  if (t.improvement) return 'Already improved';
  if (cityAt(s, x, y)) return 'A city stands here';
  const imp = IMPROVEMENTS[t.resource];
  if (!hasTech(s, player, imp.tech)) return `Needs ${TECHS[imp.tech].name}`;
  if (s.players[player].gold < 15) return 'Not enough gold';
  return null;
}

export function roadCost(s: State, player: number): number {
  return civOf(s, player) === 'rome' ? 0 : 5;
}

export function roadProblem(s: State, player: number, x: number, y: number): string | null {
  const t = tileAt(s, x, y);
  if (tileOwner(s, t) !== player) return 'Outside your borders';
  if (!isOpenLand(t.terrain)) return 'Cannot build a road here';
  if (t.road) return 'Already has a road';
  if (civOf(s, player) !== 'rome' && !hasTech(s, player, 'wheel')) return 'Needs The Wheel';
  if (s.players[player].gold < roadCost(s, player)) return 'Not enough gold';
  return null;
}

export function claimTiles(s: State, c: City, radius: number): void {
  for (let y = Math.max(0, c.y - radius); y <= Math.min(s.h - 1, c.y + radius); y++)
    for (let x = Math.max(0, c.x - radius); x <= Math.min(s.w - 1, c.x + radius); x++) {
      const t = tileAt(s, x, y);
      if (t.city === undefined) t.city = c.id;
    }
}

export function pushLog(s: State, text: string, x?: number, y?: number): void {
  s.log.push({ turn: s.turn, text, x, y });
  if (s.log.length > 40) s.log.splice(0, s.log.length - 40);
}

export function cityName(s: State, owner: number): string {
  const p = s.players[owner];
  const names = CIVS[p.civ].cities;
  const n = p.citiesFounded++;
  return n < names.length ? names[n] : `${names[n % names.length]} ${Math.floor(n / names.length) + 1}`;
}
