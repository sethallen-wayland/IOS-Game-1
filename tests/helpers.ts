import { CIVS, STATE_VERSION, type CivId, type City, type State, type Terrain, type Unit, type UnitType } from '../src/engine';

/** A blank all-plains board for rule tests. */
export function board(civs: CivId[] = ['rome', 'egypt'], w = 9): State {
  return {
    version: STATE_VERSION, seed: 1, rng: 1, size: 'small', w, h: w,
    tiles: Array.from({ length: w * w }, () => ({ terrain: 'plains' as Terrain })),
    units: [], cities: [], current: 0, turn: 1, nextId: 1, over: false, winner: null, log: [],
    players: civs.map((civ, id) => ({
      id, civ, ai: false, difficulty: 'normal', gold: 100, knowledge: 0, research: null,
      techs: [CIVS[civ].startTech], alive: true, bonusFame: 0, explored: new Array(w * w).fill(0), citiesFounded: 0,
    })),
  };
}
export function addUnit(s: State, owner: number, type: UnitType, x: number, y: number, over: Partial<Unit> = {}): Unit {
  const u: Unit = { id: s.nextId++, owner, type, x, y, hp: 100, moves: 2, attacksLeft: 1, moved: false, attacked: false, embarked: false, ...over };
  if (over.moves === undefined) u.moves = type === 'horseman' || type === 'knight' || type === 'warship' ? 4 : 2;
  s.units.push(u);
  return u;
}
export function addCity(s: State, owner: number, x: number, y: number, over: Partial<City> = {}): City {
  const c: City = { id: s.nextId++, owner, name: 'Test', x, y, size: 2, food: 0, buildings: [], trained: false, ...over };
  s.cities.push(c);
  for (let yy = y - 1; yy <= y + 1; yy++) for (let xx = x - 1; xx <= x + 1; xx++) {
    const t = s.tiles[yy * s.w + xx];
    if (t && t.city === undefined) t.city = c.id;
  }
  return c;
}
export const setTerrain = (s: State, x: number, y: number, terrain: Terrain) => { s.tiles[y * s.w + x].terrain = terrain; };
export const snap = (s: State) => JSON.parse(JSON.stringify(s));
