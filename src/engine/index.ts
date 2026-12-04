import { CIVS, MAP_SIZES } from './data';
import { generateMap } from './mapgen';
import { startTurn } from './turn';
import { STATE_VERSION, type GameConfig, type State } from './types';

export function createGame(config: GameConfig): State {
  const w = MAP_SIZES[config.size].w;
  const s: State = {
    version: STATE_VERSION, seed: config.seed >>> 0, rng: config.seed | 0, size: config.size, w, h: w,
    tiles: [], units: [], cities: [], current: 0, turn: 1, nextId: 1, over: false, winner: null, log: [],
    ...(config.tag ? { tag: config.tag } : {}),
    players: config.players.map((p, id) => ({
      id, civ: p.civ, ai: p.ai, difficulty: p.difficulty, gold: 30, knowledge: 0, research: null,
      techs: [CIVS[p.civ].startTech], alive: true, bonusFame: 0, explored: new Array(w * w).fill(0), citiesFounded: 0,
    })),
  };
  generateMap(s);
  startTurn(s);
  return s;
}

export * from './types';
export * from './data';
export * from './rules';
export { applyAction, canDo } from './actions';
export { rand, randInt, hashSeed } from './rng';
