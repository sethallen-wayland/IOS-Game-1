export type Terrain = 'plains' | 'forest' | 'hills' | 'mountain' | 'coast' | 'ocean';
export type Resource = 'grain' | 'game' | 'ore' | 'fish';
export type Improvement = 'farm' | 'camp' | 'mine' | 'fishery';
export type UnitType =
  | 'warrior' | 'settler' | 'archer' | 'spearman' | 'horseman'
  | 'swordsman' | 'catapult' | 'knight' | 'warship';
export type Building = 'granary' | 'library' | 'market' | 'walls' | 'harbour';
export type TechId =
  | 'agriculture' | 'pottery' | 'currency'
  | 'hunting' | 'archery' | 'engineering'
  | 'mining' | 'bronze' | 'iron'
  | 'husbandry' | 'wheel' | 'chivalry'
  | 'fishing' | 'sailing' | 'navigation'
  | 'writing' | 'masonry' | 'philosophy';
export type CivId = 'rome' | 'egypt' | 'china' | 'vikings' | 'maya' | 'mali' | 'japan' | 'persia';
export type Difficulty = 'easy' | 'normal' | 'hard';
export type MapSize = 'small' | 'medium' | 'large';

/** Owner id of free towns and their garrisons. */
export const NEUTRAL = -1;

export interface Tile {
  terrain: Terrain;
  resource?: Resource;
  improvement?: Improvement;
  road?: boolean;
  /** Id of the city whose borders hold this tile. */
  city?: number;
}

export interface Unit {
  id: number;
  owner: number;
  type: UnitType;
  x: number;
  y: number;
  hp: number;
  moves: number;
  attacksLeft: number;
  moved: boolean;
  attacked: boolean;
  embarked: boolean;
}

export interface City {
  id: number;
  owner: number;
  name: string;
  x: number;
  y: number;
  size: number;
  food: number;
  buildings: Building[];
  /** Player id whose capital this was founded as. */
  capitalOf?: number;
  trained: boolean;
}

export interface Player {
  id: number;
  civ: CivId;
  ai: boolean;
  difficulty: Difficulty;
  gold: number;
  knowledge: number;
  research: TechId | null;
  techs: TechId[];
  alive: boolean;
  bonusFame: number;
  /** 1 for each tile ever seen, row-major. */
  explored: number[];
  citiesFounded: number;
}

export interface LogEntry {
  turn: number;
  text: string;
  x?: number;
  y?: number;
}

export interface State {
  version: number;
  seed: number;
  rng: number;
  size: MapSize;
  w: number;
  h: number;
  tiles: Tile[];
  units: Unit[];
  cities: City[];
  players: Player[];
  current: number;
  turn: number;
  nextId: number;
  over: boolean;
  winner: number | null;
  log: LogEntry[];
  /** Free label for the match, e.g. 'daily:2026-12-04'. */
  tag?: string;
}

export interface GameConfig {
  seed: number;
  size: MapSize;
  players: { civ: CivId; ai: boolean; difficulty: Difficulty }[];
  tag?: string;
}

export type Action =
  | { type: 'move'; unit: number; x: number; y: number }
  | { type: 'attack'; unit: number; target: number }
  | { type: 'found'; unit: number }
  | { type: 'train'; city: number; unit: UnitType }
  | { type: 'build'; city: number; building: Building }
  | { type: 'improve'; x: number; y: number }
  | { type: 'road'; x: number; y: number }
  | { type: 'research'; tech: TechId }
  | { type: 'disband'; unit: number }
  | { type: 'endTurn' };

export const STATE_VERSION = 1;
export const TURNS = 36;
export const AGE_TURNS = 12;
