import { RACES, RESOURCE_REVEAL, unitDefFor, XP_LEVELS, PROMOS, PROMO_BY_ID, ARTIFACT_BY_ID, type PromoDef, type RaceRule, type UnitDef } from './data';
import { idx } from './grid';
import { NEUTRAL, type City, type RaceId, type State, type TechId, type Tile, type Unit } from './types';

export const raceOf = (s: State, owner: number): RaceId | null => (owner === NEUTRAL ? null : s.players[owner].race);
export const ruleOf = (s: State, owner: number): RaceRule | null => (owner === NEUTRAL ? null : RACES[s.players[owner].race].rule);
export const hasTech = (s: State, owner: number, tech: TechId) => owner !== NEUTRAL && s.players[owner].techs.includes(tech);
export const atWar = (s: State, a: number, b: number) => s.wars.some((w) => (w.a === a && w.b === b) || (w.a === b && w.b === a));
/** True when units of these two owners may fight: the wild is hostile to all, players only when at war. */
export const hostile = (s: State, a: number, b: number) => a !== b && (a === NEUTRAL || b === NEUTRAL || atWar(s, a, b));
export const hasPolicy = (s: State, owner: number, id: string) => owner !== NEUTRAL && s.players[owner].policies.includes(id);
export const hasGov = (s: State, owner: number, id: string) => owner !== NEUTRAL && s.players[owner].government === id;
export const wonderCity = (s: State, id: string) => s.cities.find((c) => c.wonders?.includes(id));
export const hasWonder = (s: State, owner: number, id: string) => wonderCity(s, id)?.owner === owner;
export const unitDef = (s: State, u: Unit): UnitDef => unitDefFor(raceOf(s, u.owner), u.type);
export const isMilitary = (d: UnitDef) => d.cls !== 'civilian';
export const unitById = (s: State, id: number) => s.units.find((u) => u.id === id);
export const cityById = (s: State, id: number) => s.cities.find((c) => c.id === id);
export const cityAtI = (s: State, i: number) => s.cities.find((c) => idx(s, c.x, c.y) === i);
export const cityAt = (s: State, x: number, y: number) => cityAtI(s, idx(s, x, y));
export const unitsAtI = (s: State, i: number) => s.units.filter((u) => idx(s, u.x, u.y) === i);
export const militaryAtI = (s: State, i: number) => s.units.find((u) => idx(s, u.x, u.y) === i && u.type !== 'settler' && u.type !== 'builder');
export const civilianAtI = (s: State, i: number) => s.units.find((u) => idx(s, u.x, u.y) === i && (u.type === 'settler' || u.type === 'builder'));
export const isCivilian = (u: Unit) => u.type === 'settler' || u.type === 'builder';

/** Player who owns the borders a tile lies in, or undefined. */
export function tileOwner(s: State, t: Tile): number | undefined {
  return t.city === undefined ? undefined : cityById(s, t.city)?.owner;
}
export const ageLength = (s: State) => Math.max(1, Math.floor(s.maxTurns / 5));
export const age = (s: State) => Math.min(4, Math.floor((s.turn - 1) / ageLength(s)));
export const isWater = (t: Tile) => t.terrain === 'coast' || t.terrain === 'ocean' || t.terrain === 'packice';
export const isLand = (t: Tile) => !isWater(t);
export const isOpenLand = (t: Tile) => !isWater(t) && t.terrain !== 'mountain' && t.terrain !== 'glacier';
/** Forest and jungle: woodland for lumber, hiding and the Elves' rule. */
export const isWoods = (t: Tile) => t.feature === 'forest' || t.feature === 'jungle';
/** Ground that slows a march and shelters a defender. */
export const isRough = (t: Tile) => !!t.hills || t.feature === 'forest' || t.feature === 'jungle' || t.feature === 'marsh' || t.feature === 'blightmoor';

export function resourceVisible(s: State, owner: number, t: Tile): boolean {
  if (!t.resource) return false;
  const tech = RESOURCE_REVEAL[t.resource];
  return !tech || hasTech(s, owner, tech);
}

export function pushLog(s: State, text: string, x?: number, y?: number, player?: number, alert = false): void {
  s.log.push(alert ? { turn: s.turn, text, x, y, player, alert } : { turn: s.turn, text, x, y, player });
  if (s.log.length > 240) s.log.splice(0, s.log.length - 240);
}

/** One notice for one or several places: "X is restless", or "3 cities are restless: X, Y, Z". Points at the first. */
export function pushGroup(s: State, pid: number, places: { name: string; x: number; y: number }[], one: (name: string) => string, many: (n: number, names: string) => string, alert = false): void {
  if (!places.length || pid === NEUTRAL) return;
  const text = places.length === 1 ? one(places[0].name) : many(places.length, places.map((p) => p.name).join(', '));
  pushLog(s, text, places[0].x, places[0].y, pid, alert);
}
/** A notice that counts up when it happens again in the same turn, rather than repeating: `one` the first time, `many(n)` after. */
export function pushCounted(s: State, pid: number, key: RegExp, one: string, many: (n: number) => string, x?: number, y?: number): void {
  if (pid === NEUTRAL) return;
  const e = s.log.find((l) => l.turn === s.turn && l.player === pid && key.test(l.text));
  if (!e) { pushLog(s, one, x, y, pid); return; }
  const n = Number(/^(\d+)/.exec(e.text)?.[1] ?? 1) + 1;
  e.text = many(n);
}

// ---------- promotions ----------
export const levelEarned = (u: Unit) => XP_LEVELS.filter((x) => u.xp >= x).length;
export const promoOwed = (u: Unit) => u.promos.length < levelEarned(u);
/** The promotions a unit may choose from right now. */
export function promoChoices(s: State, u: Unit): PromoDef[] {
  if (!promoOwed(u)) return [];
  const set = PROMOS[unitDef(s, u).cls];
  if (!set) return [];
  const n = u.promos.length;
  if (n === 0) return set.slice(0, 2);
  if (n === 1) return set.slice(2, 4);
  return set.filter((p) => !u.promos.includes(p.id));
}
export function promoSum(u: Unit, key: keyof PromoDef): number {
  let n = 0;
  for (const id of u.promos) n += (PROMO_BY_ID[id]?.[key] as number | undefined) ?? 0;
  if (u.items) for (const id of u.items) n += (ARTIFACT_BY_ID[id]?.[key] as number | undefined) ?? 0;
  return n;
}
export function cityName(s: State, owner: number): string {
  const p = s.players[owner];
  const names = RACES[p.race].cities;
  const n = p.citiesFounded++;
  return n < names.length ? names[n] : `${names[n % names.length]} ${Math.floor(n / names.length) + 1}`;
}
export const cityMaxHp = (c: City) => 200 + (c.buildings.includes('walls') ? 100 : 0);
