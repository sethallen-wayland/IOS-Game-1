// The living world: ruins, raider lairs, the dark Citadel, heroes and spells.
import { checkEliminated, foundCity, makeUnit, removeUnit } from './city';
import { fightCity, fightUnit, fought, enter } from './combat';
import { age, cityAtI, cityMaxHp, hasGov, hasTech, hasWonder, hostile, isCivilian, isOpenLand, isWater, pushLog, tileOwner, unitDef } from './core';
import {
  ARTIFACTS, CITADEL_FAME, HERO_RETURN_TURNS, HERO_TYPES, MAP_SIZES, MAX_ITEMS, RACES, SPELL_BY_ID, SPELL_RANGE, TECHS, UNITS,
  type SpellDef,
} from './data';
import { activeQuarter } from './economy';
import { dist, idx, neighbors, within } from './grid';
import { rand, randInt } from './rng';
import { lairCleared, meetStates, roamerSlain } from './realm';
import { attackBlock, canSeeUnit, cityAttackBlock, markExplored, previewAttack, previewCityAttack, reachable } from './rules';
import { NEUTRAL, type City, type SpellId, type State, type Unit, type UnitType } from './types';

const RAIDER_BY_AGE: UnitType[] = ['warrior', 'spearman', 'swordsman', 'pikeman', 'champion'];
const THRALL_BY_AGE: UnitType[] = ['spearman', 'swordsman', 'swordsman', 'knight', 'champion'];
export const CITADEL_NAME = 'The Ashen Citadel';
const LAIR_EVERY = 10;
const THRALL_EVERY = 6;
const everyone = (s: State, text: string, x?: number, y?: number) => { for (const p of s.players) if (p.alive) pushLog(s, text, x, y, p.id); };
const xy = (s: State, i: number): [number, number] => [i % s.w, Math.floor(i / s.w)];

// ---------- sites ----------
/** Scatters ruins and raider lairs over land that no one starts on. */
export function scatterSites(s: State, starts: number[], towns: number[]): void {
  const cfg = MAP_SIZES[s.size];
  const far = (i: number, list: number[], d: number) => list.every((o) => dist(s, ...xy(s, i), ...xy(s, o)) >= d);
  const place = (n: number, startGap: number, gap: number, mark: (i: number) => void, taken: number[]) => {
    for (let tries = 0, made = 0; made < n && tries < 4000; tries++) {
      const i = randInt(s, s.tiles.length);
      if (!isOpenLand(s.tiles[i]) || s.tiles[i].city !== undefined) continue;
      if (!far(i, starts, startGap) || !far(i, towns, 3) || !far(i, taken, gap)) continue;
      mark(i); taken.push(i); made++;
    }
  };
  const taken: number[] = [];
  place(cfg.towns * 2, 3, 3, (i) => { s.tiles[i].ruin = true; }, taken);
  place(cfg.towns, 6, 5, (i) => {
    s.tiles[i].lair = true;
    const g = makeUnit(s, NEUTRAL, 'warrior', ...xy(s, i));
    g.fortified = 2;
  }, taken);
}

function giveItem(s: State, u: Unit): boolean {
  const left = ARTIFACTS.filter((a) => !s.found.includes(a.id));
  if (!left.length || (u.items?.length ?? 0) >= MAX_ITEMS) return false;
  const a = left[randInt(s, left.length)];
  (u.items ??= []).push(a.id);
  s.found.push(a.id);
  pushLog(s, `${unitDef(s, u).name} found the ${a.name}: ${a.desc.toLowerCase()}`, u.x, u.y, u.owner);
  return true;
}
function ruinReward(s: State, u: Unit): void {
  const p = s.players[u.owner];
  const d = unitDef(s, u);
  const a = age(s);
  const roll = rand(s);
  if (d.hero && roll < 0.4 && giveItem(s, u)) return;
  if (roll < 0.45 || (roll >= 0.7 && roll < 0.85 && isCivilian(u))) {
    const g = 40 + 20 * a + randInt(s, 21);
    p.gold += g; pushLog(s, `Ruin: ${g} gold in an old vault`, u.x, u.y, u.owner);
  } else if (roll < 0.7) {
    const l = 25 + 20 * a;
    p.lore += l; pushLog(s, `Ruin: writings worth ${l} lore`, u.x, u.y, u.owner);
  } else if (roll < 0.85) {
    u.xp += 20; pushLog(s, `Ruin: ${d.name} learned from the dead (+20 experience)`, u.x, u.y, u.owner);
  } else {
    markExplored(s, u.owner, u.x, u.y, 6); pushLog(s, 'Ruin: an old map of the lands around', u.x, u.y, u.owner);
  }
}
/** What a tile holds for a unit that has just stepped onto it. */
export function arrive(s: State, u: Unit, i: number): void {
  if (u.owner === NEUTRAL) return;
  meetStates(s, u);
  const t = s.tiles[i];
  if (t.ruin) {
    delete t.ruin;
    ruinReward(s, u);
    if (unitDef(s, u).delver) ruinReward(s, u);
  }
  if (t.lair && !isCivilian(u)) {
    delete t.lair;
    const g = 40 + 15 * age(s);
    const p = s.players[u.owner];
    p.gold += g; p.bonusFame += 3; u.xp += 10;
    pushLog(s, `Raider lair destroyed: ${g} gold, +3 Fame`, u.x, u.y, u.owner);
    lairCleared(s, u.owner, u.x, u.y);
    if (unitDef(s, u).hero) giveItem(s, u);
  }
}

// ---------- heroes ----------
export const heroLimit = (s: State) => Math.min(HERO_TYPES.length, 1 + age(s));
/** Heroes a player has in the field, fallen, or being called. */
export function heroCount(s: State, pid: number): number {
  let n = s.players[pid].fallen.length;
  for (const u of s.units) if (u.owner === pid && UNITS[u.type].hero) n++;
  for (const c of s.cities) if (c.owner === pid) for (const q of c.queue) if (q.kind === 'unit' && UNITS[q.id].hero) n++;
  return n;
}
export function hasHero(s: State, pid: number, type: UnitType, queued = true): boolean {
  return s.players[pid].fallen.some((f) => f.type === type) || s.units.some((u) => u.owner === pid && u.type === type)
    || (queued && s.cities.some((c) => c.owner === pid && c.queue.some((q) => q.kind === 'unit' && q.id === type)));
}
export function freeTileNear(s: State, x: number, y: number): number {
  const pid = cityAtI(s, idx(s, x, y))?.owner;
  const taken = new Set(s.units.filter((u) => !isCivilian(u) || u.owner !== pid).map((u) => idx(s, u.x, u.y)));
  for (let r = 0; r <= 8; r++) for (const i of within(s, x, y, r)) if (!taken.has(i) && isOpenLand(s.tiles[i]) && !s.tiles[i].lair && (r === 0 || !cityAtI(s, i))) return i;
  return idx(s, x, y);
}
/** Fallen heroes whose time has come walk out of the capital again. */
export function returnHeroes(s: State, pid: number): void {
  const p = s.players[pid];
  const home = s.cities.find((c) => c.owner === pid && c.capital) ?? s.cities.find((c) => c.owner === pid);
  if (!home) return;
  for (const f of p.fallen.slice()) {
    if (f.back > s.turn) continue;
    p.fallen.splice(p.fallen.indexOf(f), 1);
    const u = makeUnit(s, pid, f.type, ...xy(s, freeTileNear(s, home.x, home.y)));
    u.xp = f.xp; u.promos = f.promos; u.hp = 60;
    if (f.items.length) u.items = f.items;
    pushLog(s, `${unitDef(s, u).name} has returned to ${home.name}`, u.x, u.y, pid);
    arrive(s, u, idx(s, u.x, u.y));
  }
}
/** Called when a unit is destroyed: a hero is carried home instead of lost. */
export function heroFalls(s: State, u: Unit): void {
  if (u.owner === NEUTRAL || !UNITS[u.type].hero || !s.players[u.owner].alive) return;
  const wait = hasWonder(s, u.owner, 'heroeshall') ? HERO_RETURN_TURNS / 2 : HERO_RETURN_TURNS;
  s.players[u.owner].fallen.push({ type: u.type, xp: u.xp, promos: u.promos.slice(), items: (u.items ?? []).slice(), back: s.turn + wait });
  pushLog(s, `${unitDef(s, u).name} has fallen and will return in ${wait} turns`, u.x, u.y, u.owner);
}

// ---------- the dark power ----------
function raiseCitadel(s: State): void {
  const owned = s.cities.filter((c) => c.owner !== NEUTRAL);
  const towns = s.cities.filter((c) => c.owner === NEUTRAL);
  let best = -1, bv = 0;
  for (let i = 0; i < s.tiles.length; i++) {
    const t = s.tiles[i];
    if (!isOpenLand(t) || t.city !== undefined || t.lair) continue;
    const [x, y] = xy(s, i);
    if (towns.some((c) => dist(s, c.x, c.y, x, y) < 4) || s.units.some((u) => u.x === x && u.y === y)) continue;
    let near = 99;
    for (const c of owned) near = Math.min(near, dist(s, c.x, c.y, x, y));
    const v = Math.min(near, 14) + rand(s) * 0.5;
    if (near >= 5 && v > bv) { bv = v; best = i; }
  }
  if (best < 0) { s.dark.fallen = true; everyone(s, 'The shadow found no ground to stand on and has dispersed.'); return; }
  const [x, y] = xy(s, best);
  delete s.tiles[best].ruin; delete s.tiles[best].feature; delete s.tiles[best].hills;
  const c = foundCity(s, NEUTRAL, x, y);
  c.name = CITADEL_NAME; c.dark = true; c.size = 6; c.buildings = ['walls']; c.hp = cityMaxHp(c);
  s.dark.city = c.id;
  const g = makeUnit(s, NEUTRAL, THRALL_BY_AGE[age(s)], x, y);
  g.fortified = 2;
  for (const p of s.players) if (p.alive) markExplored(s, p.id, x, y, 1);
  everyone(s, `${CITADEL_NAME} has risen. While it stands, all Fame is cut by a tenth.`, x, y);
}
/** A player storms the Citadel: it is thrown down, not held. */
export function citadelFalls(s: State, c: City, by: Unit): void {
  for (const u of s.units.filter((x) => (x.x === c.x && x.y === c.y && x !== by) || x.roams === 'thrall')) removeUnit(s, u);
  for (const t of s.tiles) if (t.city === c.id) { delete t.city; delete t.quarter; }
  s.cities.splice(s.cities.indexOf(c), 1);
  s.dark.fallen = true; delete s.dark.city;
  const p = s.players[by.owner];
  p.bonusFame += CITADEL_FAME; p.gold += 150;
  by.x = c.x; by.y = c.y; by.embarked = false;
  if (unitDef(s, by).hero) giveItem(s, by);
  everyone(s, `${CITADEL_NAME} has been thrown down by the ${RACES[s.players[by.owner].race].name}: +${CITADEL_FAME} Fame`, c.x, c.y);
}

function pillageHere(s: State, u: Unit): boolean {
  const i = idx(s, u.x, u.y);
  const t = s.tiles[i];
  const owner = tileOwner(s, t);
  if (owner === undefined || owner === NEUTRAL || t.pillaged || !(t.improvement || t.quarter) || cityAtI(s, i)) return false;
  t.pillaged = true;
  if (t.quarter) { const q = s.cities.find((c) => c.id === t.city)?.quarters.find((k) => idx(s, k.x, k.y) === i); if (q) q.pillaged = true; }
  u.moves = 0;
  pushLog(s, u.roams === 'thrall' ? 'Thralls laid waste to your land' : 'Raiders pillaged your land', u.x, u.y, owner);
  return true;
}
function strike(s: State, u: Unit): boolean {
  let foe: Unit | undefined, bv = 0;
  for (const e of s.units) {
    if (e.owner === NEUTRAL || dist(s, u.x, u.y, e.x, e.y) > 1 || attackBlock(s, u, e)) continue;
    const pv = previewAttack(s, u, e);
    if (pv.dies) continue;
    const v = pv.toDefender - pv.toAttacker + (pv.kills ? 40 : 0);
    if (v > bv) { bv = v; foe = e; }
  }
  if (foe) { fightUnit(s, u, foe); return true; }
  if (u.roams === 'thrall') for (const c of s.cities) {
    if (c.owner === NEUTRAL || dist(s, u.x, u.y, c.x, c.y) > 1 || cityAttackBlock(s, u, c)) continue;
    if (previewCityAttack(s, u, c).dies) continue;
    fightCity(s, u, c);
    return true;
  }
  return false;
}
function roam(s: State, u: Unit): void {
  const d = unitDef(s, u);
  u.moves = d.move; u.attacksLeft = 1; u.moved = false; u.fortified = 0;
  if (strike(s, u) || pillageHere(s, u)) return;
  // where to: thralls march on cities, raiders look for land to spoil
  let goal = -1, gd = 99;
  if (u.roams === 'thrall') {
    for (const c of s.cities) { if (c.owner === NEUTRAL) continue; const dd = dist(s, u.x, u.y, c.x, c.y); if (dd < gd) { gd = dd; goal = idx(s, c.x, c.y); } }
  } else {
    for (const i of within(s, u.x, u.y, 8)) {
      const t = s.tiles[i];
      const o = tileOwner(s, t);
      if (o === undefined || o === NEUTRAL || t.pillaged || !(t.improvement || t.quarter)) continue;
      const dd = dist(s, u.x, u.y, ...xy(s, i));
      if (dd < gd) { gd = dd; goal = i; }
    }
  }
  if (goal < 0) return;
  const [gx, gy] = xy(s, goal);
  let best = -1, bv = gd, left = 0;
  for (const [i, l] of reachable(s, u)) {
    if (isWater(s.tiles[i]) || cityAtI(s, i)) continue;
    const dd = dist(s, ...xy(s, i), gx, gy) - l * 0.01;
    if (dd < bv) { bv = dd; best = i; left = l; }
  }
  if (best < 0) return;
  u.moves = left; u.moved = true;
  enter(s, u, best);
  if (s.units.includes(u) && !strike(s, u)) pillageHere(s, u);
}
function spawnNear(s: State, x: number, y: number, type: UnitType, roams: 'raider' | 'thrall'): void {
  const taken = new Set(s.units.map((u) => idx(s, u.x, u.y)));
  for (const i of neighbors(s, idx(s, x, y))) {
    if (taken.has(i) || !isOpenLand(s.tiles[i]) || cityAtI(s, i)) continue;
    makeUnit(s, NEUTRAL, type, ...xy(s, i)).roams = roams;
    return;
  }
}
/** Everything the world does on its own at the start of a round. */
export function neutralRound(s: State): void {
  const a = age(s);
  for (let i = 0; i < s.tiles.length; i++) {
    if (!s.tiles[i].lair) continue;
    const [x, y] = xy(s, i);
    const on = s.units.filter((u) => u.x === x && u.y === y);
    if (!on.length) {
      if ((s.turn + i) % 4 === 0) makeUnit(s, NEUTRAL, RAIDER_BY_AGE[a], x, y).fortified = 2;
    } else if (on.some((u) => u.owner === NEUTRAL && !u.roams) && s.turn >= 15 && (s.turn + i) % LAIR_EVERY === 0
      && s.units.filter((u) => u.roams === 'raider' && dist(s, u.x, u.y, x, y) <= 6).length < 1) spawnNear(s, x, y, RAIDER_BY_AGE[a], 'raider');
  }
  if (!s.dark.fallen) {
    if (s.turn === s.dark.arrives - 8) everyone(s, 'A shadow gathers in the wild lands. In 8 turns its Citadel will rise.');
    if (s.turn >= s.dark.arrives && s.dark.city === undefined) raiseCitadel(s);
    const c = s.dark.city === undefined ? undefined : s.cities.find((k) => k.id === s.dark.city);
    if (c) {
      if (!s.units.some((u) => u.x === c.x && u.y === c.y)) makeUnit(s, NEUTRAL, THRALL_BY_AGE[a], c.x, c.y).fortified = 2;
      if ((s.turn - s.dark.arrives) % THRALL_EVERY === 0 && s.units.filter((u) => u.roams === 'thrall').length < Math.min(4, 1 + a))
        spawnNear(s, c.x, c.y, THRALL_BY_AGE[a], 'thrall');
    }
  }
  for (const u of s.units.filter((k) => k.roams).sort((p, q) => p.id - q.id)) if (s.units.includes(u)) roam(s, u);
}

// ---------- spells ----------
export function castsAllowed(s: State, pid: number): number {
  let n = 1;
  for (const c of s.cities) if (c.owner === pid && activeQuarter(c, 'sanctum')) n++;
  if (hasGov(s, pid, 'magocracy')) n++;
  if (hasWonder(s, pid, 'moonwell')) n++;
  return Math.min(4, n);
}
export function spellCost(s: State, pid: number, spell: SpellId): number {
  const cheap = s.units.some((u) => u.owner === pid && UNITS[u.type].cheapSpells);
  return cheap ? Math.ceil(SPELL_BY_ID[spell].cost * 0.75) : SPELL_BY_ID[spell].cost;
}
export const knownSpells = (s: State, pid: number): SpellDef[] => Object.values(SPELL_BY_ID).filter((d) => hasTech(s, pid, d.tech));
function inReach(s: State, pid: number, x: number, y: number): boolean {
  for (const c of s.cities) {
    if (c.owner !== pid) continue;
    if (dist(s, c.x, c.y, x, y) <= SPELL_RANGE) return true;
    for (const q of c.quarters) if (q.type === 'sanctum' && !q.pillaged && dist(s, q.x, q.y, x, y) <= SPELL_RANGE) return true;
  }
  return s.units.some((u) => u.owner === pid && UNITS[u.type].hero && dist(s, u.x, u.y, x, y) <= SPELL_RANGE);
}
/** Every tile this player's spells can reach. */
export function reachTiles(s: State, pid: number): Set<number> {
  const out = new Set<number>();
  const add = (x: number, y: number) => { for (const i of within(s, x, y, SPELL_RANGE)) out.add(i); };
  for (const c of s.cities) {
    if (c.owner !== pid) continue;
    add(c.x, c.y);
    for (const q of c.quarters) if (q.type === 'sanctum' && !q.pillaged) add(q.x, q.y);
  }
  for (const u of s.units) if (u.owner === pid && UNITS[u.type].hero) add(u.x, u.y);
  return out;
}
/** The unit a spell would fall on at this tile, if any. */
export function spellUnit(s: State, pid: number, spell: SpellId, x: number, y: number): Unit | undefined {
  const d = SPELL_BY_ID[spell];
  const here = s.units.filter((u) => u.x === x && u.y === y);
  if (d.target === 'ownUnit') {
    const mine = here.filter((u) => u.owner === pid);
    if (spell === 'mend') return mine.filter((u) => u.hp < 100).sort((a, b) => a.hp - b.hp)[0] ?? mine[0];
    return mine.find((u) => !isCivilian(u)) ?? mine[0];
  }
  if (d.target === 'enemyUnit') return cityAtI(s, idx(s, x, y)) ? undefined : here.find((u) => hostile(s, u.owner, pid) && !isCivilian(u) && canSeeUnit(s, pid, u));
  if (d.target === 'roamer') return here.find((u) => !!u.roams && canSeeUnit(s, pid, u));
  return undefined;
}
/** Why this player cannot cast the spell on this tile now, or null. */
export function castBlock(s: State, pid: number, spell: SpellId, x: number, y: number): string | null {
  const d = SPELL_BY_ID[spell];
  if (!d) return 'No such spell';
  if (!Number.isInteger(x) || !Number.isInteger(y)) return 'No such tile';
  const p = s.players[pid];
  if (!hasTech(s, pid, d.tech)) return `Needs ${TECHS[d.tech].name}`;
  if (p.casts >= castsAllowed(s, pid)) return 'No casts left this turn';
  const cost = spellCost(s, pid, spell);
  if (p.mana < cost) return `Needs ${cost} mana`;
  if (!inReach(s, pid, x, y)) return `Out of reach: within ${SPELL_RANGE} tiles of your city, Sanctum or hero`;
  const i = idx(s, x, y);
  if (d.target === 'tile') return null;
  if (d.target === 'ownCity') {
    const c = cityAtI(s, i);
    if (!c || c.owner !== pid) return 'Choose one of your cities';
    return (c.blessedUntil ?? 0) >= s.turn ? 'Already blessed' : null;
  }
  const u = spellUnit(s, pid, spell, x, y);
  if (!u) return d.target === 'ownUnit' ? 'Choose one of your units' : d.target === 'roamer' ? 'Choose a raider or thrall you can see' : 'Choose an enemy unit you can see, outside a city';
  if (spell === 'mend' && u.hp >= 100) return 'Already at full health';
  return null;
}
/** Casts a spell. The caller has checked castBlock. */
export function castSpell(s: State, pid: number, spell: SpellId, x: number, y: number): void {
  const p = s.players[pid];
  p.mana -= spellCost(s, pid, spell); p.casts++;
  const u = spellUnit(s, pid, spell, x, y);
  switch (spell) {
    case 'mend': u!.hp = Math.min(100, u!.hp + 40); break;
    case 'haste': u!.moves += 2; break;
    case 'farsight': markExplored(s, pid, x, y, 4); break;
    case 'harvest': cityAtI(s, idx(s, x, y))!.blessedUntil = s.turn + 8; break;
    case 'firebolt': {
      const t = u!;
      fought(s, pid, t.owner);
      t.hp -= 30;
      if (t.hp <= 0) { removeUnit(s, t); if (t.roams) roamerSlain(s, pid, t.x, t.y); checkEliminated(s, t.owner); }
      break;
    }
    case 'banish': removeUnit(s, u!); roamerSlain(s, pid, u!.x, u!.y); break;
  }
}
