import { MAP_SIZES } from './data';
import { foundCity, makeUnit } from './city';
import { generateMap } from './mapgen';
import { scatterSites } from './world';
import { initStates } from './realm';
import { NEUTRAL, STATE_VERSION, type GameConfig, type State } from './types';

export function createGame(config: GameConfig): State {
  const cfg = MAP_SIZES[config.size];
  if (!cfg) throw new Error('Unknown map size');
  if (config.players.length < 2 || config.players.length > cfg.players) throw new Error(`This map takes 2 to ${cfg.players} players`);
  if (cfg.h % 2 !== 0) throw new Error('Map height must be even: the hex rows must keep their parity across the seam');
  const s: State = {
    version: STATE_VERSION, seed: config.seed >>> 0, rng: config.seed >>> 0, size: config.size, w: cfg.w, h: cfg.h, maxTurns: cfg.turns,
    tiles: [], units: [], cities: [], players: [], current: 0, turn: 1, nextId: 1, over: false, winner: null, log: [],
    dark: { dread: 0, band: 0, losses: 0 }, found: [], wars: [], truces: [], offers: [], routes: [], memories: [], pacts: [], pactOffers: [], fires: [], feared: [], warned: [],
  };
  if (config.tag !== undefined) s.tag = config.tag;
  if (config.endless) s.endless = true;
  const { starts, towns } = generateMap(s, config.players.map((p) => p.race));
  const blank = () => new Array(cfg.w * cfg.h).fill(0);
  config.players.forEach((p, id) => {
    s.players.push({
      id, race: p.race, ai: p.ai, difficulty: p.difficulty, gold: 50, lore: 0, mana: 0, research: null, path: [], techs: [],
      stock: { horses: 0, iron: 0, starmetal: 0, crystal: 0 }, owed: { horses: 0, iron: 0, starmetal: 0, crystal: 0 }, short: [], alive: true, bonusFame: 0, explored: blank(), citiesFounded: 0, foughtTurn: 0, fallen: [], casts: 0, culture: 0, policies: [], government: null, govTurn: 0,
      spells: [], study: null, studyPts: 0, cooldown: {}, taint: 0, mood: config.players.map(() => 0),
    });
  });
  starts.forEach((i, id) => {
    makeUnit(s, id, 'settler', i % s.w, Math.floor(i / s.w));
    makeUnit(s, id, 'warrior', i % s.w, Math.floor(i / s.w));
  });
  for (const i of towns) {
    const c = foundCity(s, NEUTRAL, i % s.w, Math.floor(i / s.w));
    const g = makeUnit(s, NEUTRAL, 'warrior', c.x, c.y);
    g.fortified = 2;
  }
  initStates(s);
  scatterSites(s, starts, towns);
  return s;
}

export * from './types';
export * from './data';
export * from './grid';
export * from './core';
export * from './economy';
export * from './rules';
export * from './city';
export * from './turn';
export * from './actions';
export * from './world';
export * from './combat';
export * from './realm';
export * from './loyalty';
export * from './opinion';
export * from './dread';
export * from './magic';
export * from './biomes';
export * from './victory';
export { rand, randInt, hashSeed } from './rng';
