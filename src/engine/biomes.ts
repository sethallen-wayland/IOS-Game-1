// Biomes that act: volcanoes erupt, jungle fevers, and blightmoor spreads with dread and heals as it falls.
import {
  BLIGHT_HARM, BLIGHT_HEALS_BELOW, BLIGHT_THRALL_HEAL, DREAD_AT, ERUPTION_DAMAGE, ERUPTION_ODDS, JUNGLE_FEVER, TAINT_BLIGHT_EVERY,
} from './data';
import { cityAtI, cityById, isCivilian, isOpenLand, pushLog, ruleOf, tileOwner } from './core';
import { idx, neighbors, within } from './grid';
import { rand, randInt } from './rng';
import { NEUTRAL, type State, type Tile, type Unit } from './types';

/** Ash falls on open land: it keeps its hills and any ore, and loses the rest. */
export function makeAsh(t: Tile): void {
  if (!isOpenLand(t)) return;
  t.feature = 'ashfield';
  if (t.resource && t.resource !== 'iron' && t.resource !== 'starmetal') delete t.resource;
}

/** True for open land that blight can take: not a city centre, not already blighted. */
const blightable = (s: State, i: number) => {
  const t = s.tiles[i];
  return isOpenLand(t) && t.feature !== 'blightmoor' && !cityAtI(s, i);
};
/** Turns tile i to blightmoor, if it can be. */
export function blight(s: State, i: number): boolean {
  if (!blightable(s, i)) return false;
  const t = s.tiles[i];
  t.feature = 'blightmoor';
  return true;
}
/** Heals blightmoor at tile i, leaving bare ground. */
export function unblight(s: State, i: number): boolean {
  if (s.tiles[i].feature !== 'blightmoor') return false;
  delete s.tiles[i].feature;
  return true;
}
export function blightAround(s: State, x: number, y: number, r: number): void {
  for (const i of within(s, x, y, r)) blight(s, i);
}
export function clearBlightAround(s: State, x: number, y: number, r: number): void {
  for (const i of within(s, x, y, r)) unblight(s, i);
}

/** Spreads blightmoor by n tiles, each beside existing blightmoor or a raider lair. */
function spreadBlight(s: State, n: number): number[] {
  const out: number[] = [];
  for (let k = 0; k < n; k++) {
    const edge: number[] = [];
    for (let i = 0; i < s.tiles.length; i++) {
      const t = s.tiles[i];
      if (t.feature !== 'blightmoor' && !t.lair) continue;
      for (const nb of neighbors(s, i)) if (blightable(s, nb) && !edge.includes(nb)) edge.push(nb);
    }
    if (!edge.length) break;
    const i = edge[randInt(s, edge.length)];
    blight(s, i); out.push(i);
  }
  return out;
}

/** What the land itself does to a unit as its owner's turn begins: jungle fever, the touch of blightmoor. Never kills. */
export function groundHarm(s: State, u: Unit): number {
  if (u.owner === NEUTRAL || isCivilian(u)) return 0;
  const t = s.tiles[idx(s, u.x, u.y)];
  let harm = 0;
  if (t.feature === 'jungle' && tileOwner(s, t) !== u.owner) {
    const rule = ruleOf(s, u.owner);
    if (rule !== 'forest' && rule !== 'amphibious') harm += JUNGLE_FEVER;
  }
  if (t.feature === 'blightmoor') harm += BLIGHT_HARM;
  return Math.min(harm, u.hp - 1);
}

/** The biomes' share of the world's round, run after the neutral round. */
export function biomeRound(s: State): void {
  erupt(s);
  // thralls take strength from blightmoor
  for (const u of s.units) if (u.roams === 'thrall' && s.tiles[idx(s, u.x, u.y)].feature === 'blightmoor') u.hp = Math.min(100, u.hp + BLIGHT_THRALL_HEAL);
  // each dread threshold reached sours two more tiles
  const band = s.dark.band;
  const seen = s.dark.blighted ?? 0;
  if (band > seen) {
    for (let b = seen; b < band; b++) {
      const at = spreadBlight(s, 2);
      for (const p of s.players) if (p.alive && at.some((i) => tileOwner(s, s.tiles[i]) === p.id))
        pushLog(s, `Dread has reached ${DREAD_AT[b]}: blightmoor spreads into your land`, at[0] % s.w, Math.floor(at[0] / s.w), p.id, true);
    }
  }
  s.dark.blighted = band;
  // the most tainted realm rots from within
  if (!s.dark.fallen && s.turn % TAINT_BLIGHT_EVERY === 0) {
    let worst = NEUTRAL, most = 0;
    for (const p of s.players) if (p.alive && p.taint > most) { most = p.taint; worst = p.id; }
    if (worst !== NEUTRAL) {
      const own: number[] = [];
      for (let i = 0; i < s.tiles.length; i++) if (tileOwner(s, s.tiles[i]) === worst && blightable(s, i)) own.push(i);
      if (own.length) {
        const i = own[randInt(s, own.length)];
        blight(s, i);
        pushLog(s, 'Your taint has turned your own land to blightmoor', i % s.w, Math.floor(i / s.w), worst, true);
      }
    }
  }
  // as dread ebbs, the land mends
  if (s.dark.fallen || s.dark.dread < BLIGHT_HEALS_BELOW) {
    for (let i = 0; i < s.tiles.length; i++) if (s.tiles[i].feature === 'blightmoor') { unblight(s, i); break; }
  }
}

/** Each volcano may erupt: units beside it are hurt, improvements wrecked, and the land around turns to ash. */
function erupt(s: State): void {
  for (let i = 0; i < s.tiles.length; i++) {
    if (!s.tiles[i].volcano) continue;
    if (rand(s) * ERUPTION_ODDS >= 1) continue;
    const x = i % s.w, y = Math.floor(i / s.w);
    const told = new Set<number>();
    for (const n of neighbors(s, i)) {
      const t = s.tiles[n];
      const owner = tileOwner(s, t);
      const c = t.city === undefined ? undefined : cityById(s, t.city);
      if (c?.wonders?.includes('emberthrone')) continue;
      for (const u of s.units) if (idx(s, u.x, u.y) === n) {
        u.hp = Math.max(1, u.hp - ERUPTION_DAMAGE);
        if (u.owner !== NEUTRAL) told.add(u.owner);
      }
      if (cityAtI(s, n)) continue;
      if (t.improvement) t.pillaged = true;
      makeAsh(t);
      if (owner !== undefined && owner !== NEUTRAL) told.add(owner);
    }
    for (const p of told) pushLog(s, 'A volcano has erupted: ash and fire fall on the land around it', x, y, p, true);
  }
}
