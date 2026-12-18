// Magic: the spell tree and its study, and the casting of spells.
import { blight, unblight } from './biomes';
import { checkEliminated, makeUnit, removeUnit } from './city';
import { fought } from './combat';
import { age, atWar, cityAtI, hasGov, hasTech, hasWonder, hostile, isCivilian, isOpenLand, pushLog, tileOwner, unitDef } from './core';
import {
  AFFINITY, AFFINITY_CUT, IMPROVEMENTS, MAGOCRACY_DREAD, OPINION_BLIGHT, OPINION_SWAY, RACES, RESTLESS_AT, SCHOOL_BY_ID, SPELL_BY_ID, SPELL_RANGE, SPELLS, STUDY_COST, TECHS, TIER_TECH, UNITS,
  type SpellDef,
} from './data';
import { addDread, unitSlain } from './dread';
import { activeQuarter, cityTiles, income, upkeep } from './economy';
import { dist, idx, neighbors, within } from './grid';
import { addLoyalty } from './loyalty';
import { remember } from './opinion';
import { hasMet } from './realm';
import { canSeeUnit, markExplored } from './rules';
import { NEUTRAL, type City, type School, type SpellId, type State, type Unit, type UnitType } from './types';

/** The soldier a thrall is, by age. */
export const THRALL_BY_AGE: UnitType[] = ['spearman', 'swordsman', 'swordsman', 'knight', 'champion'];
export const HARVEST_TURNS = 8;
export const REGROWTH_TURNS = 10;
export const SANCTUARY_TURNS = 8;
export const SANCTUARY_HEAL = 20;
export const HALLOW_DREAD = 10;
export const HALLOW_TAINT = 15;
export const FLAMEWALL_TURNS = 5;
export const FLAMEWALL_DAMAGE = 20;
export const METEOR_DAMAGE = 40;
export const METEOR_SPLASH = 15;
export const WARCALL_TURNS = 3;
export const WARCALL_STRENGTH = 5;
export const VEIL_TURNS = 3;
export const SCRY_TURNS = 10;
export const SWAY_LOYALTY = 15;
export const FORESIGHT_TURNS = 10;
export const FORESIGHT_DEFENCE = 3;
export const THRALL_TURNS = 10;
export const BLIGHT_TURNS = 6;
export const DOMINION_TURNS = 5;
export const DOMINION_THRALLS = 3;

// ---------- study ----------
export const schoolSpells = (school: School): SpellDef[] => SPELLS.filter((d) => d.school === school);
/** The spell that must be studied before this one: the one before it in its school. */
export function spellBefore(id: SpellId): SpellDef | undefined {
  const list = schoolSpells(SPELL_BY_ID[id].school);
  const k = list.findIndex((d) => d.id === id);
  return k > 0 ? list[k - 1] : undefined;
}
export const knownSpells = (s: State, pid: number): SpellDef[] => SPELLS.filter((d) => s.players[pid].spells.includes(d.id));
export const hasAffinity = (s: State, pid: number, id: SpellId) => AFFINITY[s.players[pid].race] === SPELL_BY_ID[id].school;
/** Study a spell takes: by tier, a quarter less in the school the race leans to. */
export function studyCost(s: State, pid: number, id: SpellId): number {
  const base = STUDY_COST[SPELL_BY_ID[id].tier];
  return hasAffinity(s, pid, id) ? Math.round((base * (100 - AFFINITY_CUT)) / 100) : base;
}
/** Why this player cannot study the spell now, or null. */
export function studyBlock(s: State, pid: number, id: SpellId): string | null {
  const d = SPELL_BY_ID[id];
  if (!d || !Object.prototype.hasOwnProperty.call(SPELL_BY_ID, id)) return 'No such spell';
  const p = s.players[pid];
  if (p.spells.includes(id)) return 'Already studied';
  if (!hasTech(s, pid, 'rites')) return `Needs ${TECHS.rites.name}`;
  const tech = TIER_TECH[d.tier];
  if (!hasTech(s, pid, tech)) return `Tier ${d.tier} needs ${TECHS[tech].name}`;
  const prev = spellBefore(id);
  if (prev && !p.spells.includes(prev.id)) return `Needs ${prev.name} first`;
  return null;
}
/** Spells this player could start studying now. */
export const openStudies = (s: State, pid: number): SpellDef[] => SPELLS.filter((d) => !studyBlock(s, pid, d.id));
/** Mana that comes in each turn before upkeep is paid: what counts toward study. */
export function manaGross(s: State, pid: number): number {
  return income(s, pid).mana + upkeep(s, pid).mana;
}
/** Study gained each turn: the realm's mana income, and never less than 1. */
export const studyRate = (gross: number) => Math.max(1, gross);
/** Turns until the spell being studied (or `id`) is learned at the present rate. */
export function studyTurns(s: State, pid: number, id: SpellId): number {
  const p = s.players[pid];
  return Math.max(1, Math.ceil((studyCost(s, pid, id) - p.studyPts) / studyRate(manaGross(s, pid))));
}
function learn(s: State, pid: number, id: SpellId): void {
  const p = s.players[pid], d = SPELL_BY_ID[id];
  p.spells.push(id);
  const have = p.stock.crystal;
  const ready = d.crystal > have ? `it needs ${d.crystal} crystal to cast and you hold ${have || 'none'}` : 'it can now be cast';
  if (d.mastery) {
    const school = SCHOOL_BY_ID[d.school].name;
    pushLog(s, `You have mastered the school of ${school}: ${d.name} is yours, and ${ready}`, undefined, undefined, pid, true);
    for (const o of s.players) if (o.alive && o.id !== pid && hasMet(s, o.id, pid)) pushLog(s, `The ${RACES[p.race].name} have mastered the school of ${school}`, undefined, undefined, o.id);
  } else pushLog(s, `Studied ${d.name}: ${ready}`, undefined, undefined, pid);
}
/** As a player's turn begins: mana income counts toward the spell being studied. */
export function studyRound(s: State, pid: number, gross: number): void {
  const p = s.players[pid];
  if (!hasTech(s, pid, 'rites')) return;
  if (p.study && p.spells.includes(p.study)) p.study = null;
  if (p.study) {
    p.studyPts += studyRate(gross);
    const cost = studyCost(s, pid, p.study);
    if (p.studyPts >= cost) { p.studyPts -= cost; learn(s, pid, p.study); p.study = null; }
  }
  if (!p.study && openStudies(s, pid).length) pushLog(s, 'Choose a spell to study', undefined, undefined, pid);
}
/** Tells a player which spells a change in their crystal has closed or opened. `before` is the stock before the change. */
export function crystalNews(s: State, pid: number, before: number): void {
  const now = s.players[pid].stock.crystal;
  if (now === before) return;
  const known = knownSpells(s, pid).filter((d) => d.crystal > 0);
  const names = (l: SpellDef[]) => l.map((d) => d.name).join(', ');
  if (now < before) {
    const lost = known.filter((d) => d.crystal <= before && d.crystal > now);
    if (lost.length) pushLog(s, `Too little crystal for ${names(lost)}: ${lost.length === 1 ? 'it' : 'they'} cannot be cast until more comes in`, undefined, undefined, pid);
  } else {
    const back = known.filter((d) => d.crystal > before && d.crystal <= now);
    if (back.length) pushLog(s, `Crystal in store: ${names(back)} can be cast again`, undefined, undefined, pid);
  }
}

// ---------- casting ----------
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
/** Dread a cast of this spell adds: half again as much under a Magocracy. */
export function spellDread(s: State, pid: number, spell: SpellId): number {
  const n = SPELL_BY_ID[spell].dread ?? 0;
  return hasGov(s, pid, 'magocracy') ? Math.ceil(n * MAGOCRACY_DREAD) : n;
}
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
/** The tiles a player may choose for a spell: those in reach, or for Scry every rival city found. Spells cast on the realm have none. */
export function spellTiles(s: State, pid: number, spell: SpellId): number[] {
  const d = SPELL_BY_ID[spell];
  if (d.target === 'realm') return [];
  const from = d.target === 'rivalSeen' ? s.cities.filter((c) => c.owner !== pid && c.owner !== NEUTRAL).map((c) => idx(s, c.x, c.y)) : [...reachTiles(s, pid)];
  return from.filter((i) => !castBlock(s, pid, spell, i % s.w, Math.floor(i / s.w)));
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
/** A city this player's Meteor or Blight may fall on: the Citadel, or a city of a realm it is at war with (Meteor); any rival's city (Blight, Sway, Scry). */
const rivalCity = (s: State, pid: number, i: number): City | undefined => { const c = cityAtI(s, i); return c && c.owner !== pid && c.owner !== NEUTRAL ? c : undefined; };
/** What a Meteor on this tile would hit: enemy soldiers outside cities, and enemy cities, on the tile (40) and beside it (15). */
export function meteorHits(s: State, pid: number, x: number, y: number): { units: [Unit, number][]; cities: [City, number][] } {
  const out = { units: [] as [Unit, number][], cities: [] as [City, number][] };
  const centre = idx(s, x, y);
  for (const i of [centre, ...neighbors(s, centre)]) {
    const dmg = i === centre ? METEOR_DAMAGE : METEOR_SPLASH;
    const c = cityAtI(s, i);
    if (c) { if (c.owner !== pid && c.hp > 0 && (c.dark || (c.owner !== NEUTRAL && atWar(s, pid, c.owner)))) out.cities.push([c, dmg]); continue; }
    for (const u of s.units) if (idx(s, u.x, u.y) === i && hostile(s, u.owner, pid) && !isCivilian(u)) out.units.push([u, dmg]);
  }
  return out;
}
/** The roaming thralls a Dominion cast on this tile would take: the nearest three within 3 tiles. */
export function dominionThralls(s: State, x: number, y: number): Unit[] {
  return s.units.filter((u) => u.roams === 'thrall' && dist(s, u.x, u.y, x, y) <= 3)
    .sort((a, b) => dist(s, a.x, a.y, x, y) - dist(s, b.x, b.y, x, y) || a.id - b.id).slice(0, DOMINION_THRALLS);
}
/** The three tiles of a Flame wall centred on a tile: it and its neighbours east and west, where the ground is open. */
export function flameTiles(s: State, x: number, y: number): number[] {
  return [idx(s, x, y), idx(s, x + 1, y), idx(s, x - 1, y)].filter((i) => isOpenLand(s.tiles[i]) && !cityAtI(s, i));
}
/** True while a Flame wall of this player burns on the tile. */
export const burning = (s: State, i: number, pid?: number) => s.fires.some((f) => f.until >= s.turn && (pid === undefined || f.owner === pid) && f.tiles.includes(i));

/** Why this player cannot cast the spell on this tile now, or null. Spells cast on the realm ignore the tile. */
export function castBlock(s: State, pid: number, spell: SpellId, x: number, y: number): string | null {
  const d = SPELL_BY_ID[spell];
  if (!d || !Object.prototype.hasOwnProperty.call(SPELL_BY_ID, spell)) return 'No such spell';
  if (!Number.isInteger(x) || !Number.isInteger(y)) return 'No such tile';
  const p = s.players[pid];
  if (!p.spells.includes(spell)) return 'Not studied yet';
  if (p.casts >= castsAllowed(s, pid)) return 'No casts left this turn';
  if ((p.cooldown[spell] ?? 0) > s.turn) return `Ready again on turn ${p.cooldown[spell]}`;
  const cost = spellCost(s, pid, spell);
  if (p.mana < cost) return `Needs ${cost} mana`;
  if (p.stock.crystal < d.crystal) return `Needs ${d.crystal} crystal`;
  if (d.target === 'realm') {
    if (spell === 'hallow') return s.dark.fallen ? 'The dark power is gone' : s.dark.dread <= 0 && p.taint <= 0 ? 'There is no dread to lift' : null;
    if (spell === 'warcall') return (p.warcallUntil ?? 0) >= s.turn ? 'Your units already answer the call' : null;
    return (p.foresightUntil ?? 0) >= s.turn ? 'Already in force' : null;
  }
  const i = idx(s, x, y);
  const t = s.tiles[i];
  if (d.target === 'rivalSeen') {
    const c = rivalCity(s, pid, i);
    if (!c || !p.explored[i]) return 'Choose a rival city you have found';
    return (p.scry?.[c.owner] ?? 0) >= s.turn ? 'Already watched' : null;
  }
  if (!inReach(s, pid, x, y)) return `Out of reach: within ${SPELL_RANGE} tiles of your city, Sanctum or hero`;
  switch (d.target) {
    case 'tile':
      if (spell === 'flamewall') return !isOpenLand(t) || cityAtI(s, i) ? 'Flame walls need open ground' : burning(s, i, pid) ? 'Already burning' : null;
      if (spell === 'meteor') { const hit = meteorHits(s, pid, x, y); return hit.units.length || hit.cities.length ? null : 'Nothing of an enemy there'; }
      if (spell === 'veil') return s.units.some((u) => u.owner === pid && dist(s, u.x, u.y, x, y) <= 2 && (u.veiled ?? 0) < s.turn + VEIL_TURNS - 1) ? null : 'None of your units there to veil';
      if (spell === 'raisethrall') return isOpenLand(t) && !cityAtI(s, i) && !t.lair && !t.ruin && !s.units.some((u) => idx(s, u.x, u.y) === i) ? null : 'Needs open ground with no one on it';
      if (spell === 'dominion') return dominionThralls(s, x, y).length ? null : 'No thralls near that spot';
      return null;
    case 'ownCity': {
      const c = cityAtI(s, i);
      if (!c || c.owner !== pid) return 'Choose one of your cities';
      if (spell === 'sanctuary') return (c.sanctuaryUntil ?? 0) >= s.turn ? 'Already a sanctuary' : null;
      return (c.blessedUntil ?? 0) >= s.turn ? 'Already blessed' : null;
    }
    case 'rivalCity': {
      const c = rivalCity(s, pid, i);
      if (!c) return 'Choose a rival’s city';
      if (spell === 'sway') return (c.sanctuaryUntil ?? 0) >= s.turn ? 'A sanctuary shields that city' : c.loyalty <= 0 ? 'It has no loyalty left to lose' : null;
      return (c.blightedUntil ?? 0) >= s.turn ? 'Already blighted' : null;
    }
    case 'ownTile': {
      if (tileOwner(s, t) !== pid || cityAtI(s, i) || t.quarter || !isOpenLand(t)) return 'Choose open land inside your borders';
      if ((t.regrown ?? 0) >= s.turn) return 'Already regrown';
      return t.feature === 'blightmoor' || (t.improvement && t.pillaged) || (!t.improvement && !t.feature) ? null : 'Nothing to mend, heal or regrow here';
    }
    case 'enemyTile': {
      const o = tileOwner(s, t);
      if (o === undefined || o === NEUTRAL || o === pid || !atWar(s, pid, o)) return 'Choose land of a realm you are at war with';
      return t.improvement && !t.pillaged ? null : 'No improvement to ruin there';
    }
    default: {
      const u = spellUnit(s, pid, spell, x, y);
      if (!u) return d.target === 'ownUnit' ? 'Choose one of your units' : d.target === 'roamer' ? 'Choose a raider or thrall you can see' : 'Choose an enemy unit you can see, outside a city';
      if (spell === 'mend' && u.hp >= 100) return 'Already at full health';
      return null;
    }
  }
}
/** Casts a spell. The caller has checked castBlock. */
export function castSpell(s: State, pid: number, spell: SpellId, x: number, y: number): void {
  const p = s.players[pid], d = SPELL_BY_ID[spell];
  const crystal = p.stock.crystal;
  p.mana -= spellCost(s, pid, spell); p.casts++;
  p.stock.crystal -= d.crystal;
  if (d.cooldown) p.cooldown[spell] = s.turn + d.cooldown;
  const i = idx(s, x, y);
  const u = spellUnit(s, pid, spell, x, y);
  const me = RACES[p.race].name;
  const kill = (t: Unit) => { removeUnit(s, t); unitSlain(s, t, pid); checkEliminated(s, t.owner); };
  switch (spell) {
    case 'mend': u!.hp = Math.min(100, u!.hp + 40); break;
    case 'haste': u!.moves += 2; break;
    case 'farsight': markExplored(s, pid, x, y, 4); break;
    case 'harvest': cityAtI(s, i)!.blessedUntil = s.turn + HARVEST_TURNS; break;
    case 'firebolt': {
      const t = u!;
      fought(s, pid, t.owner);
      t.hp -= 30;
      if (t.hp <= 0) kill(t);
      break;
    }
    case 'banish': kill(u!); break;
    case 'regrowth': {
      const t = s.tiles[i];
      if (t.feature === 'blightmoor') { unblight(s, i); if (t.improvement) delete t.pillaged; else t.feature = 'forest'; }
      else if (t.improvement && t.pillaged) delete t.pillaged; else t.feature = 'forest';
      t.regrown = s.turn + REGROWTH_TURNS;
      break;
    }
    case 'sanctuary': cityAtI(s, i)!.sanctuaryUntil = s.turn + SANCTUARY_TURNS; break;
    case 'hallow': {
      addDread(s, -HALLOW_DREAD);
      p.taint = Math.max(0, p.taint - HALLOW_TAINT);
      for (const o of s.players) if (o.alive && o.id !== pid && hasMet(s, o.id, pid)) pushLog(s, `The ${me} have hallowed the land: dread falls by ${HALLOW_DREAD}`, undefined, undefined, o.id);
      break;
    }
    case 'flamewall': s.fires.push({ owner: pid, tiles: flameTiles(s, x, y), until: s.turn + FLAMEWALL_TURNS - 1 }); break;
    case 'meteor': {
      const hit = meteorHits(s, pid, x, y);
      for (const [c, dmg] of hit.cities) {
        fought(s, pid, c.owner);
        c.hp = Math.max(0, c.hp - dmg); c.hitTurn = s.turn;
        if (c.owner !== NEUTRAL) pushLog(s, `A meteor called by the ${me} has struck ${c.name}`, c.x, c.y, c.owner);
      }
      for (const [t, dmg] of hit.units) {
        fought(s, pid, t.owner);
        t.hp -= dmg;
        if (t.hp <= 0) kill(t);
      }
      break;
    }
    case 'warcall': p.warcallUntil = s.turn + WARCALL_TURNS - 1; break;
    case 'veil': for (const o of s.units) if (o.owner === pid && dist(s, o.x, o.y, x, y) <= 2) o.veiled = s.turn + VEIL_TURNS - 1; break;
    case 'scry': (p.scry ??= {})[cityAtI(s, i)!.owner] = s.turn + SCRY_TURNS - 1; break;
    case 'sway': {
      const c = cityAtI(s, i)!;
      const before = c.loyalty;
      addLoyalty(s, c, -SWAY_LOYALTY);
      remember(s, c.owner, pid, 'sway', OPINION_SWAY);
      const restless = before >= RESTLESS_AT && c.loyalty < RESTLESS_AT;
      pushLog(s, `The ${me} have swayed ${c.name}: its loyalty falls by ${before - c.loyalty}${restless ? ', and it is now restless' : ''}`, c.x, c.y, c.owner, restless);
      break;
    }
    case 'foresight': {
      p.foresightUntil = s.turn + FORESIGHT_TURNS - 1;
      for (const c of s.cities) if (c.owner !== pid && c.owner !== NEUTRAL) markExplored(s, pid, c.x, c.y, 2);
      break;
    }
    case 'wither': {
      const t = s.tiles[i], o = tileOwner(s, t)!;
      t.pillaged = true;
      blight(s, i);
      fought(s, pid, o);
      pushLog(s, `A spell of the ${me} has withered your ${IMPROVEMENTS[t.improvement!].name.toLowerCase()}`, x, y, o);
      break;
    }
    case 'raisethrall': {
      const t = makeUnit(s, pid, THRALL_BY_AGE[age(s)], i % s.w, Math.floor(i / s.w));
      t.bound = s.turn + THRALL_TURNS - 1;
      break;
    }
    case 'blight': {
      const c = cityAtI(s, i)!;
      c.blightedUntil = s.turn + BLIGHT_TURNS;
      {
        // the curse takes root in one of the city's best tiles
        const land = cityTiles(s, c).filter((k) => k !== i && isOpenLand(s.tiles[k]) && s.tiles[k].feature !== 'blightmoor' && !s.tiles[k].quarter);
        land.sort((a, b) => Number(!!s.tiles[b].improvement) - Number(!!s.tiles[a].improvement) || a - b);
        if (land.length) blight(s, land[0]);
      }
      remember(s, c.owner, pid, 'blight', OPINION_BLIGHT);
      pushLog(s, `${c.name} is blighted by the ${me}: half its food is lost for ${BLIGHT_TURNS} turns`, c.x, c.y, c.owner);
      break;
    }
    case 'dominion':
      for (const t of dominionThralls(s, x, y)) {
        t.owner = pid; delete t.roams;
        t.bound = s.turn + DOMINION_TURNS - 1;
        t.moves = unitDef(s, t).move; t.attacksLeft = 1; t.moved = false; t.attacked = false; t.fortified = 0;
        markExplored(s, pid, t.x, t.y, unitDef(s, t).sight);
      }
      break;
  }
  const dread = spellDread(s, pid, spell);
  if (dread) addDread(s, dread, pid);
  crystalNews(s, pid, crystal);
}
