import type { Building, CivId, Improvement, MapSize, Resource, TechId, Terrain, UnitType } from './types';

export interface UnitDef {
  type: UnitType;
  name: string;
  cost: number;
  strength: number;
  ranged: number;
  range: number;
  move: number;
  tech: TechId | null;
  mounted?: boolean;
  naval?: boolean;
  attacks?: number;
  /** Heals this much on a kill. */
  killHeal?: number;
  /** Heals this much every turn, even after acting. */
  alwaysHeal?: number;
  forestBonus?: number;
}

export const UNITS: Record<UnitType, UnitDef> = {
  warrior: { type: 'warrior', name: 'Warrior', cost: 20, strength: 10, ranged: 0, range: 0, move: 2, tech: null },
  settler: { type: 'settler', name: 'Settler', cost: 50, strength: 0, ranged: 0, range: 0, move: 2, tech: null },
  archer: { type: 'archer', name: 'Archer', cost: 30, strength: 6, ranged: 10, range: 2, move: 2, tech: 'archery' },
  spearman: { type: 'spearman', name: 'Spearman', cost: 30, strength: 12, ranged: 0, range: 0, move: 2, tech: 'bronze' },
  horseman: { type: 'horseman', name: 'Horseman', cost: 40, strength: 12, ranged: 0, range: 0, move: 4, tech: 'husbandry', mounted: true },
  swordsman: { type: 'swordsman', name: 'Swordsman', cost: 50, strength: 18, ranged: 0, range: 0, move: 2, tech: 'iron' },
  catapult: { type: 'catapult', name: 'Catapult', cost: 70, strength: 4, ranged: 20, range: 3, move: 2, tech: 'engineering' },
  knight: { type: 'knight', name: 'Knight', cost: 80, strength: 22, ranged: 0, range: 0, move: 4, tech: 'chivalry', mounted: true },
  warship: { type: 'warship', name: 'Warship', cost: 60, strength: 16, ranged: 14, range: 2, move: 4, tech: 'navigation', naval: true },
};

export const EMBARKED_STRENGTH = 6;
export const EMBARKED_MOVE = 3;

export interface TechDef {
  id: TechId;
  name: string;
  tier: 1 | 2 | 3;
  branch: string;
  requires: TechId | null;
  unlocks: string;
}

const branch = (name: string, ids: [TechId, string, string][]): TechDef[] =>
  ids.map(([id, label, unlocks], i) => ({
    id, name: label, tier: (i + 1) as 1 | 2 | 3, branch: name,
    requires: i === 0 ? null : ids[i - 1][0], unlocks,
  }));

export const TECH_LIST: TechDef[] = [
  ...branch('Farming', [['agriculture', 'Agriculture', 'Farms on grain'], ['pottery', 'Pottery', 'Granary'], ['currency', 'Currency', 'Market']]),
  ...branch('Wilds', [['hunting', 'Hunting', 'Camps on game'], ['archery', 'Archery', 'Archer'], ['engineering', 'Engineering', 'Catapult']]),
  ...branch('Metal', [['mining', 'Mining', 'Mines on ore'], ['bronze', 'Bronze Working', 'Spearman'], ['iron', 'Iron Working', 'Swordsman']]),
  ...branch('Riding', [['husbandry', 'Husbandry', 'Horseman'], ['wheel', 'The Wheel', 'Roads'], ['chivalry', 'Chivalry', 'Knight']]),
  ...branch('Sea', [['fishing', 'Fishing', 'Fisheries on fish'], ['sailing', 'Sailing', 'Harbour, embarking'], ['navigation', 'Navigation', 'Ocean travel, Warship']]),
  ...branch('Learning', [['writing', 'Writing', 'Library'], ['masonry', 'Masonry', 'Walls'], ['philosophy', 'Philosophy', '+1 knowledge per city']]),
];
export const TECHS = Object.fromEntries(TECH_LIST.map((t) => [t.id, t])) as Record<TechId, TechDef>;
export const TECH_COST: Record<number, number> = { 1: 12, 2: 30, 3: 55 };

export interface BuildingDef { id: Building; name: string; cost: number; tech: TechId; effect: string }
export const BUILDINGS: Record<Building, BuildingDef> = {
  granary: { id: 'granary', name: 'Granary', cost: 40, tech: 'pottery', effect: '+2 food' },
  library: { id: 'library', name: 'Library', cost: 40, tech: 'writing', effect: '+2 knowledge' },
  market: { id: 'market', name: 'Market', cost: 60, tech: 'currency', effect: '+3 gold' },
  walls: { id: 'walls', name: 'Walls', cost: 40, tech: 'masonry', effect: 'Defenders +100%' },
  harbour: { id: 'harbour', name: 'Harbour', cost: 50, tech: 'sailing', effect: 'Embark, build warships' },
};

export interface ImprovementDef { id: Improvement; name: string; resource: Resource; tech: TechId; food: number; gold: number }
export const IMPROVEMENTS: Record<Resource, ImprovementDef> = {
  grain: { id: 'farm', name: 'Farm', resource: 'grain', tech: 'agriculture', food: 2, gold: 0 },
  game: { id: 'camp', name: 'Hunting camp', resource: 'game', tech: 'hunting', food: 1, gold: 1 },
  ore: { id: 'mine', name: 'Mine', resource: 'ore', tech: 'mining', food: 0, gold: 2 },
  fish: { id: 'fishery', name: 'Fishery', resource: 'fish', tech: 'fishing', food: 2, gold: 0 },
};
export const IMPROVEMENT_COST = 15;
export const ROAD_COST = 5;

export const TERRAIN_YIELD: Record<Terrain, { food: number; gold: number }> = {
  plains: { food: 2, gold: 0 },
  forest: { food: 1, gold: 1 },
  hills: { food: 0, gold: 2 },
  mountain: { food: 0, gold: 0 },
  coast: { food: 1, gold: 1 },
  ocean: { food: 1, gold: 0 },
};
export const RESOURCE_TERRAIN: Record<Resource, Terrain> = { grain: 'plains', game: 'forest', ore: 'hills', fish: 'coast' };

export interface CivDef {
  id: CivId;
  name: string;
  adjective: string;
  color: string;
  ink: string;
  startTech: TechId;
  trait: string;
  free: boolean;
  unique: { replaces: UnitType; name: string; note: string } & Partial<UnitDef>;
  cities: string[];
}

export const CIVS: Record<CivId, CivDef> = {
  rome: {
    id: 'rome', name: 'Rome', adjective: 'Roman', color: '#b23a3a', ink: '#fff4e0', startTech: 'mining', free: true,
    trait: 'Roads are free inside your borders and need no tech.',
    unique: { replaces: 'swordsman', name: 'Legionary', strength: 21, note: 'Swordsman with strength 21' },
    cities: ['Roma', 'Ostia', 'Capua', 'Ravenna', 'Mediolanum', 'Neapolis', 'Tarentum', 'Aquileia', 'Brundisium', 'Pisae'],
  },
  egypt: {
    id: 'egypt', name: 'Egypt', adjective: 'Egyptian', color: '#c9a227', ink: '#2b2110', startTech: 'agriculture', free: true,
    trait: 'Farms give +1 more food and +1 gold.',
    unique: { replaces: 'horseman', name: 'War Chariot', ranged: 13, range: 2, note: 'Horseman that shoots 2 tiles at strength 13' },
    cities: ['Memphis', 'Thebes', 'Heliopolis', 'Abydos', 'Elephantine', 'Giza', 'Edfu', 'Faiyum', 'Dendera', 'Buto'],
  },
  china: {
    id: 'china', name: 'China', adjective: 'Chinese', color: '#2f7d5b', ink: '#f6f1e1', startTech: 'writing', free: true,
    trait: 'Every city makes +1 knowledge and gets free walls at size 3.',
    unique: { replaces: 'archer', name: 'Chu-ko-nu', attacks: 2, note: 'Archer that attacks twice a turn' },
    cities: ["Chang'an", 'Luoyang', 'Kaifeng', 'Linzi', 'Handan', 'Jiankang', 'Chengdu', 'Xianyang', 'Suzhou', 'Yangzhou'],
  },
  vikings: {
    id: 'vikings', name: 'Vikings', adjective: 'Viking', color: '#3b6ea5', ink: '#f2f6fa', startTech: 'fishing', free: false,
    trait: 'Units embark from any coast, keep their strength at sea and may attack from boats.',
    unique: { replaces: 'warrior', name: 'Berserker', strength: 13, killHeal: 20, note: 'Warrior with strength 13 that heals 20 on a kill' },
    cities: ['Hedeby', 'Birka', 'Kaupang', 'Ribe', 'Uppsala', 'Trondheim', 'Jorvik', 'Roskilde', 'Lund', 'Aarhus'],
  },
  maya: {
    id: 'maya', name: 'Maya', adjective: 'Maya', color: '#7a4ea3', ink: '#f6effb', startTech: 'hunting', free: false,
    trait: 'Forest costs 1 move, and your units in forest are seen only from next to them.',
    unique: { replaces: 'warrior', name: 'Jaguar Warrior', forestBonus: 0.25, note: 'Warrior with +25% strength in forest' },
    cities: ['Tikal', 'Calakmul', 'Palenque', 'Copán', 'Uxmal', 'Chichén Itzá', 'Caracol', 'Yaxchilán', 'Cobá', 'Mayapán'],
  },
  mali: {
    id: 'mali', name: 'Mali', adjective: 'Malian', color: '#d27a2c', ink: '#2a1808', startTech: 'husbandry', free: false,
    trait: 'Your capital makes +2 gold and markets make +1 more.',
    unique: { replaces: 'knight', name: 'Mandekalu Cavalry', cost: 70, note: 'Knight that costs 70 gold' },
    cities: ['Niani', 'Timbuktu', 'Djenné', 'Gao', 'Walata', 'Kangaba', 'Koumbi', 'Tadmekka', 'Dia', 'Kirina'],
  },
  japan: {
    id: 'japan', name: 'Japan', adjective: 'Japanese', color: '#c9c3b8', ink: '#8c1c1c', startTech: 'mining', free: false,
    trait: 'Your units fight at full strength however damaged.',
    unique: { replaces: 'swordsman', name: 'Samurai', strength: 20, note: 'Swordsman with strength 20' },
    cities: ['Heian', 'Nara', 'Kamakura', 'Naniwa', 'Dazaifu', 'Hiraizumi', 'Asuka', 'Sakai', 'Hakata', 'Otsu'],
  },
  persia: {
    id: 'persia', name: 'Persia', adjective: 'Persian', color: '#1f8a8a', ink: '#f1fbfb', startTech: 'husbandry', free: false,
    trait: 'Cities you capture keep their size and buildings.',
    unique: { replaces: 'spearman', name: 'Immortal', alwaysHeal: 20, note: 'Spearman that heals 20 every turn' },
    cities: ['Persepolis', 'Pasargadae', 'Susa', 'Ecbatana', 'Ctesiphon', 'Istakhr', 'Gundeshapur', 'Rhagae', 'Bishapur', 'Merv'],
  },
};
export const CIV_LIST: CivId[] = ['rome', 'egypt', 'china', 'vikings', 'maya', 'mali', 'japan', 'persia'];
export const FREE_TOWN_NAMES = ['Ashford', 'Tolmar', 'Brindle', 'Kessa', 'Oru', 'Vantis', 'Duneholt', 'Marrow', 'Sel', 'Ibra', 'Quay', 'Thorne'];

export function unitDefFor(civ: CivId | null, type: UnitType): UnitDef {
  const base = UNITS[type];
  if (!civ) return base;
  const u = CIVS[civ].unique;
  if (u.replaces !== type) return base;
  const { replaces, note, ...over } = u;
  return { ...base, ...over, type };
}

export const MAP_SIZES: Record<MapSize, { w: number; players: number; towns: number }> = {
  small: { w: 12, players: 2, towns: 2 },
  medium: { w: 15, players: 3, towns: 3 },
  large: { w: 19, players: 4, towns: 5 },
};
