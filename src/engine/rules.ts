import { BLIGHT_THRALL_STRENGTH, EMBARKED_STRENGTH, FURY_STRENGTH, REEF_DEFENCE, HERO_LEVEL_STRENGTH, ILL_SUPPLIED, OMEN_STRENGTH, type UnitDef } from './data';
import { omens, thrallFury } from './dread';
import { FORESIGHT_DEFENCE, WARCALL_STRENGTH } from './magic';
import { garrisonStrength, illSupplied } from './economy';
import { levelEarned } from './core';
import {
  cityAtI, cityMaxHp, hasPolicy, hasTech, hostile, isCivilian, isRough, isWater, isWoods, promoSum, ruleOf, tileOwner, unitDef,
} from './core';
import { dist, distI, idx, neighbors, within } from './grid';
import { NEUTRAL, type City, type State, type Tile, type Unit } from './types';

// ---------- occupancy ----------
export interface Occupancy { mil: Map<number, Unit>; civ: Map<number, Unit>; city: Map<number, City> }
export function occupancy(s: State): Occupancy {
  const mil = new Map<number, Unit>(), civ = new Map<number, Unit>(), city = new Map<number, City>();
  for (const u of s.units) (isCivilian(u) ? civ : mil).set(idx(s, u.x, u.y), u);
  for (const c of s.cities) city.set(idx(s, c.x, c.y), c);
  return { mil, civ, city };
}

// ---------- movement ----------
/** True when a land unit standing on this tile is carried by boats. */
export function embarksOn(s: State, u: Unit, d: UnitDef, t: Tile): boolean {
  if (d.cls === 'naval' || d.flying || !isWater(t)) return false;
  return !(ruleOf(s, u.owner) === 'amphibious' && t.terrain === 'coast');
}
const exertsZoc = (d: UnitDef) => d.cls === 'melee' || d.cls === 'anticav' || d.cls === 'cavalry';
const ignoresZoc = (d: UnitDef) => d.cls === 'cavalry' || d.cls === 'scout' || d.cls === 'naval' || !!d.flying;

/** Cost for a unit to step between two neighbouring tiles, or null if it cannot. `stop` ends the move there. */
export function stepCost(s: State, u: Unit, d: UnitDef, fromI: number, toI: number): { cost: number; stop: boolean } | null {
  const t = s.tiles[toI], f = s.tiles[fromI];
  if (d.flying) return { cost: 1, stop: false };
  if (d.cls === 'naval') {
    if (!isWater(t)) return null;
    if (t.terrain === 'ocean' && !hasTech(s, u.owner, 'cartography')) return null;
    if (t.terrain === 'packice' && !hasTech(s, u.owner, 'admiralty')) return null;
    return { cost: 1, stop: reefStops(s, u, t) };
  }
  const rule = ruleOf(s, u.owner);
  const wasAfloat = embarksOn(s, u, d, f);
  if (isWater(t)) {
    if (!embarksOn(s, u, d, t)) return { cost: 1, stop: wasAfloat };
    if (!hasTech(s, u.owner, 'sailing')) return null;
    if (t.terrain === 'ocean' && !hasTech(s, u.owner, 'cartography')) return null;
    if (t.terrain === 'packice') return null;
    return { cost: 1, stop: !wasAfloat || reefStops(s, u, t) };
  }
  if (t.terrain === 'mountain') return rule === 'mountains' ? { cost: 3, stop: wasAfloat } : null;
  if (t.terrain === 'glacier') return null;
  let cost = 1;
  const scout = d.cls === 'scout';
  if (isWoods(t) && !scout) cost = 2;
  if (t.hills && !scout) cost = 2;
  if (t.feature === 'marsh' && rule !== 'amphibious') cost = 2;
  if (t.feature === 'blightmoor') cost = 2;
  if (t.road && f.road) cost = 0.5;
  const river = !!t.river && !f.river && !t.road;
  return { cost, stop: wasAfloat || river };
}

/** A reef ends the move of a boat that enters it, until its owner knows Navigation. */
const reefStops = (s: State, u: Unit, t: Tile) => t.feature === 'reef' && !hasTech(s, u.owner, 'navigation');

/** Tiles a unit can end its move on this turn, with the move points it would have left. */
export function reachable(s: State, u: Unit, occ: Occupancy = occupancy(s)): Map<number, number> {
  const d = unitDef(s, u);
  const out = new Map<number, number>();
  if (u.moves <= 0) return out;
  const civ = isCivilian(u);
  const start = idx(s, u.x, u.y);
  const best = new Map<number, number>([[start, u.moves]]);
  const open: number[] = [start];
  while (open.length) {
    let bi = 0;
    for (let k = 1; k < open.length; k++) if (best.get(open[k])! > best.get(open[bi])!) bi = k;
    const cur = open.splice(bi, 1)[0];
    const left = best.get(cur)!;
    if (left <= 0) continue;
    for (const n of neighbors(s, cur)) {
      const step = stepCost(s, u, d, cur, n);
      if (!step) continue;
      const em = occ.mil.get(n), ec = occ.civ.get(n), city = occ.city.get(n);
      if (city && city.owner !== u.owner) continue;
      if (em && em.owner !== u.owner) continue;
      let stop = step.stop;
      let canStop = civ ? !ec : !em;
      if (ec && ec.owner !== u.owner) {
        if (civ || embarksOn(s, u, d, s.tiles[n]) || !hostile(s, u.owner, ec.owner)) continue;
        stop = true; // capturing a civilian ends the move
      }
      if (!stop && !ignoresZoc(d)) {
        for (const z of neighbors(s, n)) {
          const o = occ.mil.get(z);
          if (o && hostile(s, o.owner, u.owner) && !o.embarked && exertsZoc(unitDef(s, o))) { stop = true; break; }
        }
      }
      const after = stop ? 0 : Math.max(0, left - step.cost);
      if (after > (best.get(n) ?? -1)) {
        const fresh = !best.has(n);
        best.set(n, after);
        if (canStop) out.set(n, after);
        if (after > 0 && (fresh || !open.includes(n))) open.push(n);
      }
    }
  }
  out.delete(start);
  return out;
}

// ---------- sight ----------
export function unitSight(s: State, u: Unit): number {
  return unitDef(s, u).sight + promoSum(u, 'sight');
}
/** 1 for every tile the player can see right now. */
export function visibleTiles(s: State, pid: number): Uint8Array {
  const v = new Uint8Array(s.w * s.h);
  for (const u of s.units) if (u.owner === pid) for (const i of within(s, u.x, u.y, unitSight(s, u))) v[i] = 1;
  for (const c of s.cities) if (c.owner === pid) for (const i of within(s, c.x, c.y, citySight(c))) v[i] = 1;
  for (let i = 0; i < s.tiles.length; i++) {
    const t = s.tiles[i];
    if (t.city !== undefined && !v[i] && tileOwner(s, t) === pid) v[i] = 1;
  }
  return v;
}
export function tileVisibleTo(s: State, pid: number, i: number): boolean {
  if (tileOwner(s, s.tiles[i]) === pid) return true;
  const x = i % s.w, y = Math.floor(i / s.w);
  for (const u of s.units) if (u.owner === pid && dist(s, u.x, u.y, x, y) <= unitSight(s, u)) return true;
  for (const c of s.cities) if (c.owner === pid && dist(s, c.x, c.y, x, y) <= citySight(c)) return true;
  return false;
}
/** How far a city sees: 3 tiles, 5 with the Mirror of the Sands. */
export const citySight = (c: City) => (c.wonders?.includes('mirror') ? 5 : 3);
/** True if any of the player's units or cities is within r of the tile. */
export function presenceNear(s: State, pid: number, i: number, r: number): boolean {
  const x = i % s.w, y = Math.floor(i / s.w);
  for (const u of s.units) if (u.owner === pid && dist(s, u.x, u.y, x, y) <= r) return true;
  for (const c of s.cities) if (c.owner === pid && dist(s, c.x, c.y, x, y) <= r) return true;
  return false;
}
export function canSeeUnit(s: State, pid: number, u: Unit): boolean {
  if (u.owner === pid) return true;
  const i = idx(s, u.x, u.y);
  if (!tileVisibleTo(s, pid, i)) return false;
  // Foresight sees through every veil and hiding place
  if (pid !== NEUTRAL && (s.players[pid].foresightUntil ?? 0) >= s.turn) return true;
  const d = unitDef(s, u);
  if ((u.veiled ?? 0) >= s.turn || d.hidden === 'always' || (d.hidden === 'forest' && isWoods(s.tiles[i]))) return presenceNear(s, pid, i, 1);
  return true;
}
/** Halfling cities, quarters and improvements are seen only from within 2 tiles. */
export function detailHidden(s: State, pid: number, i: number): boolean {
  const o = tileOwner(s, s.tiles[i]);
  if (o === undefined || o === pid || o === NEUTRAL) return false;
  return ruleOf(s, o) === 'hidden' && !presenceNear(s, pid, i, 2);
}
export function markExplored(s: State, pid: number, x: number, y: number, r: number): void {
  const e = s.players[pid].explored;
  for (const i of within(s, x, y, r)) e[i] = 1;
}

// ---------- combat ----------
export type Lines = [string, number][];
export interface Preview {
  toDefender: number; toAttacker: number; attStr: number; defStr: number;
  attLines: Lines; defLines: Lines; ranged: boolean; kills: boolean; dies: boolean;
}
export const damage = (diff: number) => Math.max(1, Math.round(30 * Math.pow(1.04, diff)));
const sum = (l: Lines) => l.reduce((n, x) => n + x[1], 0);
const wounded = (hp: number) => -Math.floor((100 - hp) / 10);

export const unitRange = (s: State, u: Unit) => { const d = unitDef(s, u); return d.ranged > 0 ? d.range + promoSum(u, 'range') : 1; };
export const isRangedAttacker = (d: UnitDef) => d.ranged > 0;

/** A hero's own level, and a Warlord standing beside a soldier. */
function heroLines(s: State, u: Unit, d: UnitDef, push: (label: string, n: number) => void): void {
  // dread: raiders under dark omens, thralls in fury; and a realm's Warcall
  if (u.roams === 'raider' && omens(s)) push('Dark omens', OMEN_STRENGTH);
  if (u.roams === 'thrall' && thrallFury(s)) push('Fury of dread', FURY_STRENGTH);
  if (u.roams === 'thrall' && s.tiles[idx(s, u.x, u.y)].feature === 'blightmoor') push('On blightmoor', BLIGHT_THRALL_STRENGTH);
  if (u.owner !== NEUTRAL && (s.players[u.owner].warcallUntil ?? 0) >= s.turn) push('Warcall', WARCALL_STRENGTH);
  if (d.hero) push('Hero level', HERO_LEVEL_STRENGTH * levelEarned(u));
  let aura = 0;
  for (const o of s.units) if (o !== u && o.owner === u.owner && dist(s, o.x, o.y, u.x, u.y) <= 1) aura = Math.max(aura, unitDef(s, o).aura ?? 0);
  push('Warlord nearby', aura);
}
function attackLines(s: State, a: Unit, ad: UnitDef, target: { unit?: Unit; def?: UnitDef; i: number; city?: City }): Lines {
  const l: Lines = [[ad.name, ad.ranged > 0 ? ad.ranged : ad.strength]];
  const push = (label: string, n: number) => { if (n) l.push([label, n]); };
  push('Wounded', wounded(a.hp));
  if (illSupplied(s, a)) push('Ill-supplied', -Math.round((l[0][1] * ILL_SUPPLIED) / 100));
  heroLines(s, a, ad, push);
  if (hasPolicy(s, a.owner, 'discipline') && tileOwner(s, s.tiles[idx(s, a.x, a.y)]) === a.owner) push('Discipline', 3);
  if (ruleOf(s, a.owner) === 'hidden') push('Halfling', -3);
  push('Promotions', promoSum(a, 'attack') + (target.city ? promoSum(a, 'vsCity') : promoSum(a, 'vsUnits'))
    + (target.unit && target.unit.hp < 100 ? promoSum(a, 'vsWounded') : 0));
  if (ad.forestBonus && isWoods(s.tiles[idx(s, a.x, a.y)])) push('In forest', ad.forestBonus);
  if (target.def && ad.cls === 'anticav' && target.def.cls === 'cavalry') push('Against cavalry', 10);
  if (target.unit && ad.cls === 'siege') push('Siege engine against a unit', -17);
  if (target.city && ad.ranged > 0 && ad.cls !== 'siege') push('Ranged against a city', -17);
  let flank = 0;
  for (const n of neighbors(s, target.i))
    for (const o of s.units) if (o !== a && o.owner === a.owner && !isCivilian(o) && idx(s, o.x, o.y) === n) flank += 2;
  push('Flanking', flank);
  return l;
}
function defenceLines(s: State, d: Unit, dd: UnitDef, a: { def?: UnitDef; fromI?: number; ranged: boolean }): Lines {
  const i = idx(s, d.x, d.y);
  const t = s.tiles[i];
  if (d.embarked) return [['Embarked', EMBARKED_STRENGTH]];
  const l: Lines = [[dd.name, dd.strength]];
  const push = (label: string, n: number) => { if (n) l.push([label, n]); };
  push('Wounded', wounded(d.hp));
  if (illSupplied(s, d)) push('Ill-supplied', -Math.round((dd.strength * ILL_SUPPLIED) / 100));
  heroLines(s, d, dd, push);
  if (hasPolicy(s, d.owner, 'discipline') && tileOwner(s, t) === d.owner) push('Discipline', 3);
  if (ruleOf(s, d.owner) === 'hidden') push('Halfling', -3);
  if (a.def?.cls !== 'arcane' && isRough(t)) push('Rough ground', 3);
  if (!a.ranged && a.fromI !== undefined && t.river && !s.tiles[a.fromI].river) push('Behind a river', 5);
  push('Fortified', d.fortified * 3);
  if (d.owner !== NEUTRAL && (s.players[d.owner].foresightUntil ?? 0) >= s.turn) push('Foresight', FORESIGHT_DEFENCE);
  push('Promotions', promoSum(d, 'defend') + (a.ranged ? promoSum(d, 'vsRanged') : 0));
  if (dd.defendBonus) push(dd.name, dd.defendBonus);
  if (dd.forestBonus && isWoods(t)) push('In forest', dd.forestBonus);
  if (dd.cls === 'naval' && t.feature === 'reef') push('Behind the reef', REEF_DEFENCE);
  if (dd.cls === 'anticav' && a.def?.cls === 'cavalry') push('Against cavalry', 10);
  return l;
}

export function previewAttack(s: State, a: Unit, d: Unit): Preview {
  const ad = unitDef(s, a), dd = unitDef(s, d);
  const ranged = isRangedAttacker(ad);
  const attLines = attackLines(s, a, ad, { unit: d, def: dd, i: idx(s, d.x, d.y) });
  const defLines = defenceLines(s, d, dd, { def: ad, fromI: idx(s, a.x, a.y), ranged });
  const attStr = sum(attLines), defStr = sum(defLines);
  const toDefender = damage(attStr - defStr);
  const toAttacker = ranged ? 0 : damage(defStr - attStr);
  const kills = toDefender >= d.hp;
  return { toDefender, toAttacker, attStr, defStr, attLines, defLines, ranged, kills, dies: !kills && toAttacker >= a.hp };
}

export function cityStrength(s: State, c: City): Lines {
  const l: Lines = [];
  const g = s.units.find((u) => u.x === c.x && u.y === c.y && !isCivilian(u) && u.owner === c.owner);
  const own = 10 + 2 * c.size;
  const quarter = garrisonStrength(s, c);
  const more = () => { if (quarter) l.push(['Garrison quarter on high ground', quarter]); if (c.dark) l.push(['Dark stone', 15]); return l; };
  if (g) {
    const base = unitDef(s, g).strength;
    const gs = base + wounded(g.hp) - (illSupplied(s, g) ? Math.round((base * ILL_SUPPLIED) / 100) : 0);
    if (gs > own) { l.push([`Garrison: ${unitDef(s, g).name}`, gs]); return more(); }
  }
  l.push([`${c.name} (size ${c.size})`, own]);
  return more();
}
export function previewCityAttack(s: State, a: Unit, c: City): Preview {
  const ad = unitDef(s, a);
  const ranged = isRangedAttacker(ad);
  const attLines = attackLines(s, a, ad, { i: idx(s, c.x, c.y), city: c });
  const defLines = cityStrength(s, c);
  const attStr = sum(attLines), defStr = sum(defLines);
  const toDefender = Math.min(c.hp, damage(attStr - defStr));
  const toAttacker = ranged ? 0 : damage(defStr - attStr);
  const dies = toAttacker >= a.hp;
  return { toDefender, toAttacker, attStr, defStr, attLines, defLines, ranged, kills: !ranged && !dies && toDefender >= c.hp, dies };
}
export const strikeStrength = (s: State, c: City) => Math.max(15, c.bestRanged) + (hasTech(s, c.owner, 'ballistics') ? 10 : 0);
export const canStrike = (c: City) => c.buildings.includes('walls') && !c.struck;
export function previewStrike(s: State, c: City, d: Unit): Preview {
  const dd = unitDef(s, d);
  const attLines: Lines = [[`${c.name} walls`, strikeStrength(s, c)]];
  const defLines = defenceLines(s, d, dd, { ranged: true });
  const attStr = sum(attLines), defStr = sum(defLines);
  const toDefender = damage(attStr - defStr);
  return { toDefender, toAttacker: 0, attStr, defStr, attLines, defLines, ranged: true, kills: toDefender >= d.hp, dies: false };
}

/** Why this unit cannot attack that unit, or null. */
export function attackBlock(s: State, a: Unit, d: Unit): string | null {
  const ad = unitDef(s, a);
  if (a.owner === d.owner) return 'That is your own unit';
  if (!hostile(s, a.owner, d.owner)) return 'You are at peace: declare war first';
  if (isCivilian(a)) return 'Civilians cannot attack';
  if (isCivilian(d)) return 'Move onto a civilian to capture it';
  if (a.embarked) return 'Embarked units cannot attack';
  if (a.attacksLeft <= 0) return 'Already attacked this turn';
  const ai = idx(s, a.x, a.y), di = idx(s, d.x, d.y);
  if (cityAtI(s, di)) return 'Attack the city instead';
  if (!canSeeUnit(s, a.owner, d)) return 'Target is not visible';
  const range = distI(s, ai, di);
  if (isRangedAttacker(ad)) {
    if (range > unitRange(s, a)) return 'Out of range';
    if (ad.cls === 'siege' && !ad.moveAndFire && a.moved) return 'Siege engines cannot move and fire';
    return null;
  }
  if (a.moves <= 0) return 'No moves left';
  if (range !== 1) return 'Not adjacent';
  if (!stepCost(s, a, ad, ai, di)) return 'Cannot reach that ground';
  if (embarksOn(s, a, ad, s.tiles[di])) return 'Cannot attack onto water';
  return null;
}
export function cityAttackBlock(s: State, a: Unit, c: City): string | null {
  const ad = unitDef(s, a);
  if (a.owner === c.owner) return 'That is your own city';
  if (!hostile(s, a.owner, c.owner)) return 'You are at peace: declare war first';
  if (isCivilian(a)) return 'Civilians cannot attack';
  if (a.embarked) return 'Embarked units cannot attack';
  if (a.attacksLeft <= 0) return 'Already attacked this turn';
  const range = dist(s, a.x, a.y, c.x, c.y);
  if (isRangedAttacker(ad)) {
    if (range > unitRange(s, a)) return 'Out of range';
    if (ad.cls === 'siege' && !ad.moveAndFire && a.moved) return 'Siege engines cannot move and fire';
    if (c.hp <= 0) return 'The city has no defences left: take it with a melee unit';
    return null;
  }
  if (a.moves <= 0) return 'No moves left';
  if (range !== 1) return 'Not adjacent';
  if (ad.cls === 'naval') return 'Ships cannot storm a city';
  return null;
}
export function strikeBlock(s: State, c: City, d: Unit): string | null {
  if (!c.buildings.includes('walls')) return 'The city has no walls';
  if (c.struck) return 'The city has already struck this turn';
  if (d.owner === c.owner) return 'That is your own unit';
  if (!hostile(s, c.owner, d.owner)) return 'You are at peace: declare war first';
  if (isCivilian(d)) return 'Not a military unit';
  if (dist(s, c.x, c.y, d.x, d.y) > 2) return 'Out of range';
  if (cityAtI(s, idx(s, d.x, d.y))) return 'Cannot strike a unit inside a city';
  if (!canSeeUnit(s, c.owner, d)) return 'Target is not visible';
  return null;
}

