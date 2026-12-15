import { foundCity, makeUnit, STATE_VERSION, type City, type RaceId, type State, type TechId, type Unit, type UnitType } from '../src/engine';

/** A flat grassland world with no map generation, for exact rule tests. */
export function world(races: RaceId[] = ['humans', 'elves'], w = 24, h = 20): State {
  const s: State = {
    version: STATE_VERSION, seed: 1, rng: 1, size: 'duel', w, h, maxTurns: 120, tiles: [], units: [], cities: [], players: [],
    current: 0, turn: 1, nextId: 1, over: false, winner: null, log: [], dark: { dread: 0, band: 0, losses: 0 }, found: [], wars: [], truces: [], offers: [], routes: [], memories: [], pacts: [], pactOffers: [], fires: [], feared: [], warned: [],
  };
  for (let i = 0; i < w * h; i++) s.tiles.push({ terrain: 'grassland' });
  races.forEach((race, id) => s.players.push({
    id, race, ai: false, difficulty: 'normal', gold: 50, lore: 0, mana: 0, research: null, path: [], techs: [],
    stock: { horses: 0, iron: 0, starmetal: 0, crystal: 0 }, owed: { horses: 0, iron: 0, starmetal: 0, crystal: 0 }, short: [], alive: true, bonusFame: 0, explored: new Array(w * h).fill(0), citiesFounded: 0, foughtTurn: 0, fallen: [], casts: 0, culture: 0, policies: [], government: null, govTurn: 0, spells: [], study: null, studyPts: 0, cooldown: {}, taint: 0, mood: races.map(() => 0),
  }));
  // rule tests fight freely: everyone starts at war
  for (let a = 0; a < races.length; a++) for (let b = a + 1; b < races.length; b++) s.wars.push({ a, b, since: -99 });
  return s;
}
export const unit = (s: State, owner: number, type: UnitType, x: number, y: number): Unit => makeUnit(s, owner, type, x, y);
export const city = (s: State, owner: number, x: number, y: number, size = 1): City => { const c = foundCity(s, owner, x, y); c.size = size; return c; };
export const tech = (s: State, pid: number, ...ids: TechId[]) => { for (const t of ids) if (!s.players[pid].techs.includes(t)) s.players[pid].techs.push(t); };
export const tile = (s: State, x: number, y: number) => s.tiles[((y % s.h + s.h) % s.h) * s.w + ((x % s.w + s.w) % s.w)];
export const snap = (s: State) => JSON.stringify(s);
