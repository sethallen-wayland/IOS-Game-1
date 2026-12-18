import type { StateKind, School,
  SpellId,
  BuildingId, Improvement, MapSize, QuarterType, RaceId, Resource, Strategic, TechId, UnitClass, UnitType, YieldKey,
} from './types';

// ---------- techs ----------
export interface TechDef { id: TechId; name: string; tier: number; requires: TechId[]; unlocks: string }
const t = (id: string, name: string, tier: number, requires: string[], unlocks: string): TechDef => ({ id, name, tier, requires, unlocks });
export const TECH_LIST: TechDef[] = [
  t('farming', 'Farming', 1, [], 'Farms'),
  t('herding', 'Herding', 1, [], 'Pastures; reveals horses'),
  t('mining', 'Mining', 1, [], 'Mines and quarries'),
  t('foraging', 'Foraging', 1, [], 'Camps on game'),
  t('sailing', 'Sailing', 1, [], 'Fishing boats; units may embark'),
  t('runes', 'Runes', 1, [], 'Academy quarter'),
  t('woodcraft', 'Woodcraft', 1, [], 'Lumber camps; clearing forest and marsh'),
  t('rites', 'Rites', 1, [], 'Sanctum quarter; reveals crystal; crystal wells; spell study, tiers 1 and 2'),
  t('bronze', 'Bronze', 2, ['mining'], 'Spearman; Forge quarter; reveals iron'),
  t('archery', 'Archery', 2, ['foraging'], 'Archer'),
  t('masonry', 'Masonry', 2, ['mining'], 'Walls'),
  t('trade', 'Trade', 2, ['farming'], 'Market quarter; plantations'),
  t('riding', 'Riding', 2, ['herding'], 'Horseman'),
  t('storytelling', 'Storytelling', 2, ['runes'], 'Plaza quarter; Monument'),
  t('shipbuilding', 'Shipbuilding', 2, ['sailing'], 'Harbour quarter; Galley'),
  t('irrigation', 'Irrigation', 2, ['farming'], 'Granary; Watermill'),
  t('ironworking', 'Iron Working', 3, ['bronze'], 'Swordsman'),
  t('engineering', 'Engineering', 3, ['masonry'], 'Catapult; Aqueduct; roads'),
  t('guilds', 'Guilds', 3, ['trade'], 'Bazaar; Workshop'),
  t('scholarship', 'Scholarship', 3, ['runes'], 'Library'),
  t('enchanting', 'Enchanting', 3, ['rites'], 'Mage; Shrine; tier 3 spells'),
  t('drill', 'Drill', 3, ['bronze'], 'Garrison quarter; Barracks'),
  t('cartography', 'Cartography', 3, ['shipbuilding'], 'Ocean travel; Lighthouse'),
  t('brewing', 'Brewing', 3, ['irrigation'], 'Tavern'),
  t('steel', 'Steel', 4, ['ironworking', 'riding'], 'Knight; Armoury'),
  t('siegecraft', 'Siegecraft', 4, ['engineering'], 'Trebuchet'),
  t('crossbows', 'Crossbows', 4, ['archery', 'engineering'], 'Crossbowman; Ranger'),
  t('banking', 'Banking', 4, ['guilds'], 'Counting house'),
  t('academies', 'Academies', 4, ['scholarship'], 'College'),
  t('starmetal', 'Starmetal', 4, ['ironworking'], 'Reveals starmetal'),
  t('navigation', 'Navigation', 4, ['cartography'], 'Warship'),
  t('theatre', 'Theatre', 4, ['storytelling', 'brewing'], 'Theatre'),
  t('plate', 'Plate', 5, ['steel', 'starmetal'], 'Champion'),
  t('arcana', 'Arcana', 5, ['academies', 'enchanting'], 'Archmage; Spire; tier 4 spells and masteries'),
  t('foundries', 'Foundries', 5, ['steel', 'banking'], 'Foundry'),
  t('greathalls', 'Great Halls', 5, ['theatre'], 'Great hall'),
  t('ballistics', 'Ballistics', 5, ['siegecraft'], 'Stronger city strikes'),
  t('admiralty', 'Admiralty', 5, ['navigation'], 'Shipyard; Man-of-war'),
  t('tactics', 'Tactics', 5, ['drill', 'steel'], 'Pikeman'),
  t('loreofages', 'Lore of Ages', 5, ['academies'], '+10% lore'),
];
export const TECHS: Record<TechId, TechDef> = Object.fromEntries(TECH_LIST.map((x) => [x.id, x]));
export const TECH_COST: Record<number, number> = { 1: 25, 2: 60, 3: 120, 4: 200, 5: 300 };

// ---------- terrain, resources, improvements ----------
export type Yields = Record<YieldKey, number>;
export const zeroYields = (): Yields => ({ food: 0, production: 0, gold: 0, lore: 0, culture: 0, mana: 0 });

export const RESOURCE_KIND: Record<Resource, 'bonus' | 'luxury' | 'strategic'> = {
  grain: 'bonus', game: 'bonus', fish: 'bonus', stone: 'bonus',
  gems: 'luxury', silk: 'luxury', wine: 'luxury', spice: 'luxury', pearls: 'luxury', incense: 'luxury',
  horses: 'strategic', iron: 'strategic', starmetal: 'strategic', crystal: 'strategic',
};
export const RESOURCE_NAME: Record<Resource, string> = {
  grain: 'Grain', game: 'Game', fish: 'Fish', stone: 'Stone', gems: 'Gems', silk: 'Silk', wine: 'Wine', spice: 'Spice',
  pearls: 'Pearls', incense: 'Incense', horses: 'Horses', iron: 'Iron', starmetal: 'Starmetal', crystal: 'Crystal',
};
/** Tech needed before a resource can be seen and used. */
export const RESOURCE_REVEAL: Partial<Record<Resource, TechId>> = { horses: 'herding', iron: 'bronze', starmetal: 'starmetal', crystal: 'rites' };
export const STRATEGICS: Strategic[] = ['horses', 'iron', 'starmetal', 'crystal'];
export const STOCK_CAP = 20;
/** A unit (or Foundry) that needs a resource draws 1 of it every this many turns. */
export const SUPPLY_EVERY = 5;
/** Strength lost, in percent, by a unit whose resource has run out. */
export const ILL_SUPPLIED = 25;

export interface ImprovementDef { id: Improvement; name: string; tech: TechId; yields: Partial<Yields>; housing?: number }
export const IMPROVEMENTS: Record<Improvement, ImprovementDef> = {
  farm: { id: 'farm', name: 'Farm', tech: 'farming', yields: { food: 1 }, housing: 0.5 },
  mine: { id: 'mine', name: 'Mine', tech: 'mining', yields: { production: 1 } },
  lumbercamp: { id: 'lumbercamp', name: 'Lumber camp', tech: 'woodcraft', yields: { production: 1 } },
  pasture: { id: 'pasture', name: 'Pasture', tech: 'herding', yields: { production: 1 }, housing: 0.5 },
  camp: { id: 'camp', name: 'Camp', tech: 'foraging', yields: { food: 1, gold: 1 } },
  quarry: { id: 'quarry', name: 'Quarry', tech: 'mining', yields: { production: 1, gold: 1 } },
  plantation: { id: 'plantation', name: 'Plantation', tech: 'trade', yields: { gold: 2 } },
  boats: { id: 'boats', name: 'Fishing boats', tech: 'sailing', yields: { food: 1 }, housing: 0.5 },
  well: { id: 'well', name: 'Crystal well', tech: 'rites', yields: { mana: 2 } },
};
/** The improvement that works a resource. */
export const RESOURCE_IMPROVEMENT: Record<Resource, Improvement> = {
  grain: 'farm', game: 'camp', fish: 'boats', stone: 'quarry', gems: 'mine', silk: 'plantation', wine: 'plantation',
  spice: 'plantation', pearls: 'boats', incense: 'plantation', horses: 'pasture', iron: 'mine', starmetal: 'mine', crystal: 'well',
};

// ---------- units ----------
export interface UnitDef {
  type: UnitType;
  name: string;
  cls: UnitClass;
  tier: number;
  cost: number;
  strength: number;
  ranged: number;
  range: number;
  move: number;
  sight: number;
  tech: TechId | null;
  needs?: Partial<Record<Strategic, number>>;
  manaCost?: number;
  upkeep: number;
  manaUpkeep?: number;
  upgradesTo?: UnitType;
  attacks?: number;
  // special traits used by unique units
  flying?: boolean;
  moveAndFire?: boolean;
  hidden?: 'always' | 'forest';
  forestBonus?: number;
  defendBonus?: number;
  killHeal?: number;
  wetHeal?: number;
  freePillage?: boolean;
  /** A hero: limited in number, returns after falling, carries artifacts, +4 strength per level. */
  hero?: boolean;
  /** Hero: adjacent friendly soldiers fight at this much more strength. */
  aura?: number;
  /** Hero: mana each turn. */
  manaGift?: number;
  /** Hero: spells cost a quarter less. */
  cheapSpells?: boolean;
  /** Hero: draws twice from a ruin. */
  delver?: boolean;
  canPillage?: boolean;
  note?: string;
}
const u = (type: UnitType, name: string, cls: UnitClass, tier: number, cost: number, strength: number, ranged: number, range: number,
  move: number, tech: TechId | null, extra: Partial<UnitDef> = {}): UnitDef =>
  ({ type, name, cls, tier, cost, strength, ranged, range, move, sight: cls === 'scout' ? 3 : 2, tech, upkeep: cls === 'civilian' ? 0 : tier, ...extra });
export const UNITS: Record<UnitType, UnitDef> = {
  warrior: u('warrior', 'Warrior', 'melee', 1, 40, 20, 0, 0, 2, null, { upgradesTo: 'swordsman' }),
  swordsman: u('swordsman', 'Swordsman', 'melee', 2, 90, 36, 0, 0, 2, 'ironworking', { needs: { iron: 5 }, upgradesTo: 'champion' }),
  champion: u('champion', 'Champion', 'melee', 3, 160, 55, 0, 0, 2, 'plate', { needs: { starmetal: 5 } }),
  spearman: u('spearman', 'Spearman', 'anticav', 1, 45, 25, 0, 0, 2, 'bronze', { upgradesTo: 'pikeman' }),
  pikeman: u('pikeman', 'Pikeman', 'anticav', 2, 100, 45, 0, 0, 2, 'tactics'),
  archer: u('archer', 'Archer', 'ranged', 1, 45, 15, 25, 2, 2, 'archery', { upgradesTo: 'crossbowman' }),
  crossbowman: u('crossbowman', 'Crossbowman', 'ranged', 2, 95, 25, 40, 2, 2, 'crossbows'),
  horseman: u('horseman', 'Horseman', 'cavalry', 1, 60, 34, 0, 0, 4, 'riding', { needs: { horses: 5 }, upgradesTo: 'knight' }),
  knight: u('knight', 'Knight', 'cavalry', 2, 110, 50, 0, 0, 4, 'steel', { needs: { horses: 5, iron: 5 } }),
  catapult: u('catapult', 'Catapult', 'siege', 1, 70, 20, 35, 2, 2, 'engineering', { upgradesTo: 'trebuchet' }),
  trebuchet: u('trebuchet', 'Trebuchet', 'siege', 2, 120, 30, 50, 2, 2, 'siegecraft'),
  scout: u('scout', 'Scout', 'scout', 1, 30, 10, 0, 0, 3, null, { upgradesTo: 'ranger' }),
  ranger: u('ranger', 'Ranger', 'scout', 2, 70, 20, 20, 2, 3, 'crossbows'),
  mage: u('mage', 'Mage', 'arcane', 1, 60, 15, 35, 2, 2, 'enchanting', { manaCost: 30, upkeep: 0, manaUpkeep: 2, upgradesTo: 'archmage' }),
  archmage: u('archmage', 'Archmage', 'arcane', 2, 120, 20, 55, 2, 2, 'arcana', { manaCost: 60, upkeep: 0, manaUpkeep: 3 }),
  galley: u('galley', 'Galley', 'naval', 1, 50, 30, 0, 0, 4, 'shipbuilding', { upgradesTo: 'warship' }),
  warship: u('warship', 'Warship', 'naval', 2, 100, 40, 45, 2, 4, 'navigation', { upgradesTo: 'manofwar' }),
  manofwar: u('manofwar', 'Man-of-war', 'naval', 3, 160, 55, 60, 2, 5, 'admiralty'),
  settler: u('settler', 'Settler', 'civilian', 1, 70, 0, 0, 0, 2, null),
  builder: u('builder', 'Builder', 'civilian', 1, 50, 0, 0, 0, 2, null),
  drakerider: u('drakerider', 'Drake Rider', 'cavalry', 2, 95, 45, 0, 0, 4, 'riding', { manaCost: 30, upkeep: 0, manaUpkeep: 3, flying: true, note: 'Flies over any terrain' }),
  warlord: u('warlord', 'Warlord', 'melee', 2, 90, 30, 0, 0, 2, null, { hero: true, aura: 3, upkeep: 1, note: 'Hero. Soldiers beside the Warlord fight at +3' }),
  pathfinder: u('pathfinder', 'Pathfinder', 'ranged', 2, 90, 20, 26, 2, 3, null, { hero: true, delver: true, sight: 3, upkeep: 1, note: 'Hero. Draws twice from every ruin' }),
  sage: u('sage', 'Sage', 'arcane', 2, 90, 16, 28, 2, 2, null, { hero: true, manaGift: 2, cheapSpells: true, upkeep: 1, note: 'Hero. +2 mana a turn; spells cost a quarter less' }),
};
export const HERO_TYPES: UnitType[] = ['warlord', 'pathfinder', 'sage'];
export const HERO_LEVEL_STRENGTH = 4;
export const HERO_RETURN_TURNS = 8;
export const MAX_ITEMS = 2;

/** Artifacts: one of each in the world, found in ruins by heroes. Effects use the same keys as promotions. */
export const ARTIFACTS: PromoDef[] = [
  { id: 'dawnblade', name: 'Dawnblade', desc: '+6 when attacking', attack: 6 },
  { id: 'thornmail', name: 'Thornmail', desc: '+6 when defending', defend: 6 },
  { id: 'wayboots', name: 'Wayfarer boots', desc: '+1 move', move: 1 },
  { id: 'seerlens', name: 'Seer’s lens', desc: '+2 sight', sight: 2 },
  { id: 'valehorn', name: 'Horn of the Vale', desc: 'Heals 10 more each turn', heal: 10 },
  { id: 'longsigil', name: 'Longarm sigil', desc: '+1 range', range: 1 },
  { id: 'embercrown', name: 'Ember crown', desc: '+8 against cities', vsCity: 8 },
  { id: 'mistcloak', name: 'Mistcloak', desc: '+8 defending against ranged attacks', vsRanged: 8 },
];
export const ARTIFACT_BY_ID: Record<string, PromoDef> = Object.fromEntries(ARTIFACTS.map((a) => [a.id, a]));

export type SpellTarget = 'ownUnit' | 'enemyUnit' | 'roamer' | 'ownCity' | 'rivalCity' | 'rivalSeen' | 'tile' | 'ownTile' | 'enemyTile' | 'realm';
export interface SpellDef {
  id: SpellId; name: string; school: School;
  /** 1 to 4. The fifth spell of a school is its mastery, studied and cast as tier 4. */
  tier: number; mastery?: boolean;
  /** Mana to cast. */
  cost: number;
  /** Crystal to cast: 1 at tier 3, 2 at tier 4 and for a mastery. */
  crystal: number;
  target: SpellTarget; desc: string;
  /** Dread added to the world, and taint to the caster, by each cast. */
  dread?: number;
  /** Turns before it may be cast again. */
  cooldown?: number;
}
const sp = (id: SpellId, name: string, school: School, tier: number, cost: number, target: SpellTarget, desc: string, extra: Partial<SpellDef> = {}): SpellDef =>
  ({ id, name, school, tier, cost, crystal: tier === 3 ? 1 : tier === 4 ? 2 : 0, target, desc, ...extra });
/** Each school's spells in the order they are studied: every spell needs the one before it. */
export const SPELLS: SpellDef[] = [
  sp('mend', 'Mend', 'life', 1, 15, 'ownUnit', 'Heal one of your units by 40'),
  sp('harvest', 'Harvest blessing', 'life', 2, 30, 'ownCity', '+50% food in a city for 8 turns'),
  sp('regrowth', 'Regrowth', 'life', 3, 35, 'ownTile', 'Heal blightmoor or mend a pillaged improvement on your land, or raise a forest on bare ground; +1 food there for 10 turns'),
  sp('sanctuary', 'Sanctuary', 'life', 4, 50, 'ownCity', 'For 8 turns a city cannot lose loyalty and heals your units in and beside it by 20 a turn'),
  sp('hallow', 'Hallow', 'life', 4, 60, 'realm', 'Dread falls by 10 and your taint by 15', { mastery: true, cooldown: 20 }),
  sp('firebolt', 'Firebolt', 'flame', 1, 25, 'enemyUnit', '30 damage to an enemy unit outside a city'),
  sp('haste', 'Haste', 'flame', 2, 20, 'ownUnit', '+2 moves for one of your units this turn'),
  sp('flamewall', 'Flame wall', 'flame', 3, 35, 'tile', 'A line of 3 tiles burns for 5 turns: enemy soldiers who step onto it take 20'),
  sp('meteor', 'Meteor', 'flame', 4, 60, 'tile', '40 damage to enemy units on a tile and 15 to those beside it; an enemy city there loses as much from its defences'),
  sp('warcall', 'Warcall', 'flame', 4, 70, 'realm', 'All your units fight at +5 strength for 3 turns', { mastery: true, cooldown: 10 }),
  sp('farsight', 'Farsight', 'sight', 1, 10, 'tile', 'Map everything within 4 tiles of a spot'),
  sp('veil', 'Veil', 'sight', 2, 20, 'tile', 'Your units within 2 tiles of a spot go unseen for 3 turns, except from the next tile'),
  sp('scry', 'Scry', 'sight', 3, 30, 'rivalSeen', 'Choose a rival city you have found: for 10 turns you see that realm’s stocks, study and opinions'),
  sp('sway', 'Sway', 'sight', 4, 50, 'rivalCity', 'A rival city in reach loses 15 loyalty', { cooldown: 5 }),
  sp('foresight', 'Foresight', 'sight', 4, 60, 'realm', 'For 10 turns you see what every rival is building and studying and every hidden unit, and your units defend at +3', { mastery: true, cooldown: 10 }),
  sp('wither', 'Wither', 'shadow', 1, 15, 'enemyTile', 'Ruin an improvement on an enemy’s land and turn it to blightmoor', { dread: 1 }),
  sp('banish', 'Banish', 'shadow', 2, 35, 'roamer', 'Destroy a raider or thrall outright'),
  sp('raisethrall', 'Raise thrall', 'shadow', 3, 40, 'tile', 'A thrall rises on open ground and fights for you for 10 turns', { dread: 3 }),
  sp('blight', 'Blight', 'shadow', 4, 50, 'rivalCity', 'A rival city in reach loses half its food for 6 turns, and one of its tiles turns to blightmoor', { dread: 5 }),
  sp('dominion', 'Dominion', 'shadow', 4, 80, 'tile', 'Up to 3 thralls within 3 tiles of a spot fight for you for 5 turns, then crumble', { mastery: true, dread: 8, cooldown: 15 }),
];
export const SPELL_BY_ID = Object.fromEntries(SPELLS.map((x) => [x.id, x])) as Record<SpellId, SpellDef>;
export const SCHOOLS: { id: School; name: string; desc: string }[] = [
  { id: 'life', name: 'Life', desc: 'Healing, harvest and the keeping of what is yours' },
  { id: 'flame', name: 'Flame', desc: 'Fire and speed for the field of battle' },
  { id: 'sight', name: 'Sight', desc: 'Seeing far, going unseen, and turning minds' },
  { id: 'shadow', name: 'Shadow', desc: 'Ruin and thralls, paid for in dread' },
];
export const SCHOOL_BY_ID = Object.fromEntries(SCHOOLS.map((x) => [x.id, x])) as Record<School, { id: School; name: string; desc: string }>;
/** Study needed for a spell, by tier. */
export const STUDY_COST: Record<number, number> = { 1: 20, 2: 50, 3: 110, 4: 200 };
/** The technology that opens each tier to study. */
export const TIER_TECH: Record<number, TechId> = { 1: 'rites', 2: 'rites', 3: 'enchanting', 4: 'arcana' };
/** The school each race studies at a quarter less. */
export const AFFINITY: Record<RaceId, School> = {
  elves: 'life', lizardfolk: 'life', drakkull: 'flame', dwarves: 'flame', orcs: 'flame', humans: 'sight', halflings: 'sight', darkelves: 'shadow',
};
export const AFFINITY_CUT = 25;
/** Magocracy: its spells add half again as much dread. */
export const MAGOCRACY_DREAD = 1.5;

// ---------- biomes ----------
/** A naval unit on a reef defends at this much more. */
export const REEF_DEFENCE = 5;
/** Health a soldier loses for ending its turn in jungle outside its own borders. */
export const JUNGLE_FEVER = 5;
/** Health a living unit loses for ending its turn on blightmoor; thralls there heal this much more instead. */
export const BLIGHT_HARM = 5;
export const BLIGHT_THRALL_HEAL = 10;
/** Thralls on blightmoor fight at this much more. */
export const BLIGHT_THRALL_STRENGTH = 3;
/** Each volcano erupts with a chance of 1 in this many each round. */
export const ERUPTION_ODDS = 60;
export const ERUPTION_DAMAGE = 30;
/** Each this many turns, one tile in the borders of the most tainted player turns to blightmoor. */
export const TAINT_BLIGHT_EVERY = 10;
/** Below this dread, one blightmoor tile heals each round. */
export const BLIGHT_HEALS_BELOW = 25;

// ---------- dread ----------
export const DREAD_MAX = 100;
export const DREAD_CAPTURE = 3;
/** Soldiers lost in wars between players for each point of dread. */
export const DREAD_LOSSES = 3;
export const DREAD_THRALL = 1;
export const DREAD_LAIR = 4;
/** Omens, the Citadel, thralls twice as often, thralls in fury. */
export const DREAD_AT = [25, 50, 75, 100];
/** The fury of the thralls lasts until dread falls below this. */
export const DREAD_FURY_ENDS = 90;
export const OMEN_STRENGTH = 5;
export const FURY_STRENGTH = 10;
/** Thralls count the cities of the most tainted player as this many tiles nearer. */
export const TAINT_PULL = 6;

// ---------- opinion ----------
export const OPINION_WAR = -40;
export const OPINION_BROKE = -60;
export const OPINION_FAITH = -20;
export const OPINION_TOOK = -30;
export const OPINION_SETTLED = -10;
export const SETTLE_RANGE = 4;
export const OPINION_TRADE = 5;
export const OPINION_TRADE_CAP = 20;
/** Gold for each point of opinion a gift buys. */
export const GIFT_GOLD_PER = 10;
export const OPINION_GIFT_CAP = 25;
export const OPINION_ENEMY = 15;
export const OPINION_ALLY = -10;
export const OPINION_SWAY = -10;
export const OPINION_BLIGHT = -15;
export const OPINION_FEAR = -25;
/** A realm is feared when its Fame is this many times the next highest (and at least FEAR_FAME). */
export const FEAR_LEAD = 1.5;
export const FEAR_FAME = 80;
export const PACT_AT = 30;
export const PACT_TURNS = 30;
/** Opinion at or above this is friendly; at or below the negative of it, hostile. */
export const MOOD_AT = 30;
export const SPELL_RANGE = 4;
export const CITADEL_FAME = 60;
export const CITADEL_TAX = 0.1;

// ---------- the realm: governments, policies, wonders, city-states, trade ----------
export interface GovernmentDef { id: string; name: string; desc: string; cost: string }
export const GOVERNMENTS: GovernmentDef[] = [
  { id: 'monarchy', name: 'Monarchy', desc: '+3 food, production, gold and culture in the capital', cost: '−1 loyalty a turn in every city more than 8 tiles from the capital' },
  { id: 'republic', name: 'Republic', desc: '+1 gold and +1 lore in every city', cost: 'Soldiers cost 10% more to train; −1 contentment in every city while in a war you declared' },
  { id: 'warhost', name: 'Warhost', desc: 'Soldiers cost 15% less to train; +1 food and +1 production in every city', cost: '−1 lore in every city' },
  { id: 'magocracy', name: 'Magocracy', desc: '+1 mana and +1 lore in every city, +1 spell cast a turn', cost: '−1 production in every city; your spells add half again as much dread' },
];
/** A changed government brings this many turns of turmoil: no culture or lore, less contentment and loyalty. */
export const TURMOIL_TURNS = 3;
export const TURMOIL_CONTENT = 2;
export const TURMOIL_LOYALTY = 2;
export const REPUBLIC_SOLDIER_COST = 10;
export const GOVERNMENT_BY_ID: Record<string, GovernmentDef> = Object.fromEntries(GOVERNMENTS.map((g) => [g.id, g]));
export const GOVERNMENT_AGE = 1;
export const GOVERNMENT_COOLDOWN = 20;
export interface PolicyDef { id: string; name: string; desc: string }
export const POLICIES: PolicyDef[] = [
  { id: 'tradition', name: 'Tradition', desc: '+2 food and +2 culture in the capital' },
  { id: 'frontier', name: 'Frontier', desc: 'Settlers cost 30% less' },
  { id: 'commerce', name: 'Commerce', desc: '+2 gold in every city with a Market' },
  { id: 'learning', name: 'Learning', desc: '+2 lore in every city with an Academy' },
  { id: 'discipline', name: 'Discipline', desc: '+3 strength for your units inside your borders' },
  { id: 'masons', name: 'Masons', desc: 'Buildings and wonders cost 15% less' },
  { id: 'patronage', name: 'Patronage', desc: 'Influence with city-states never fades; gifts count half again' },
  { id: 'caravans', name: 'Caravans', desc: '+1 trade route, and every route earns +1 gold' },
];
export const POLICY_BY_ID: Record<string, PolicyDef> = Object.fromEntries(POLICIES.map((x) => [x.id, x]));
/** Opposed policies: adopting one closes the other for the rest of the match. */
export const POLICY_PAIRS: [string, string][] = [['tradition', 'frontier'], ['commerce', 'learning'], ['discipline', 'masons'], ['patronage', 'caravans']];
export const policyOpposite = (id: string): string | undefined => { const p = POLICY_PAIRS.find((x) => x.includes(id)); return p ? (p[0] === id ? p[1] : p[0]) : undefined; };

// ---------- loyalty ----------
export const LOYALTY_MAX = 100;
/** A city taken by force starts here. */
export const LOYALTY_CAPTURED = 40;
/** A city that has just broken away to a new owner starts here. */
export const LOYALTY_JOINED = 50;
/** Below this a city is restless and loses RESTLESS_PENALTY percent of every yield. */
export const RESTLESS_AT = 30;
export const RESTLESS_PENALTY = 25;
/** Below this a city that is not the capital is about to break away, and its owner is warned. */
export const LOYALTY_BRINK = 10;
/** Distance from the capital that costs nothing, and the tiles beyond it that each cost 1 loyalty a turn. */
export const LOYAL_REACH = 8;
export const LOYAL_STEP = 5;
/** Rival cities this near press on a city when their culture is higher. */
export const PRESSURE_RANGE = 6;
/** Orcs: loyalty gained while a unit has fought lately, and lost otherwise. */
export const ORC_LOYALTY = 2;
export const ORC_IDLE = 1;
export const policyCost = (n: number) => 5 * n * n + 25 * n + 30;
export const POLICY_FAME = 4;

export interface WonderDef { id: string; name: string; cost: number; tech: TechId; yields: Partial<Yields>; desc: string; housing?: number; coastal?: boolean; mountain?: boolean; oasis?: boolean; volcano?: boolean }
export const WONDERS: WonderDef[] = [
  { id: 'gardens', name: 'Terraced Gardens', cost: 160, tech: 'irrigation', yields: { food: 4 }, housing: 2, desc: '+4 food, +2 housing' },
  { id: 'records', name: 'Hall of Records', cost: 180, tech: 'scholarship', yields: { lore: 5 }, desc: '+5 lore' },
  { id: 'beacon', name: 'Sea Beacon', cost: 180, tech: 'cartography', yields: { gold: 6 }, coastal: true, desc: '+6 gold, +2 per reef in its borders up to 3 (coastal city)' },
  { id: 'anvil', name: 'Anvil of Ages', cost: 200, tech: 'guilds', yields: { production: 5 }, desc: '+5 production' },
  { id: 'moonwell', name: 'Moonwell', cost: 200, tech: 'enchanting', yields: { mana: 5 }, desc: '+5 mana, +1 spell cast a turn' },
  { id: 'heroeshall', name: 'Hall of Heroes', cost: 220, tech: 'drill', yields: { culture: 3 }, desc: '+3 culture; fallen heroes return in half the time' },
  { id: 'cloudforge', name: 'Cloud Forge', cost: 240, tech: 'ironworking', yields: { production: 4, culture: 2 }, mountain: true, desc: '+4 production, +2 culture, +2 production more by a volcano (city within 2 tiles of a mountain)' },
  { id: 'mirror', name: 'Mirror of the Sands', cost: 180, tech: 'trade', yields: { gold: 4, culture: 2 }, oasis: true, desc: '+4 gold, +2 culture; the city sees 2 tiles farther (city with an oasis in its borders)' },
  { id: 'emberthrone', name: 'Ember Throne', cost: 220, tech: 'ironworking', yields: { production: 4, mana: 2 }, volcano: true, desc: '+4 production, +2 mana; eruptions spare this city (city within 2 tiles of a volcano)' },
  { id: 'grandbazaar', name: 'Grand Bazaar', cost: 260, tech: 'banking', yields: { gold: 4 }, desc: '+4 gold, +1 trade route' },
  { id: 'skyspire', name: 'Sky Spire', cost: 320, tech: 'academies', yields: { lore: 4, culture: 4 }, desc: '+4 lore, +4 culture' },
];
/** The last project of a realm that knows everything: finishing it wins the match. Any number of realms may race for it. */
export const GREAT_WORK: WonderDef = { id: 'greatwork', name: 'The Great Work', cost: 900, tech: 'loreofages', yields: {}, desc: 'Needs every tech. Finishing it wins the match.' };
export const WONDER_BY_ID: Record<string, WonderDef> = Object.fromEntries([...WONDERS, GREAT_WORK].map((x) => [x.id, x]));
export const WONDER_VICTORY = 5;
export const WONDER_FAME = 12;

export const STATE_KINDS: Record<StateKind, { name: string; friend: string; ally: string }> = {
  trade: { name: 'Merchant', friend: '+2 gold', ally: '+5 gold' },
  lore: { name: 'Scholarly', friend: '+2 lore', ally: '+4 lore' },
  arms: { name: 'Martial', friend: '+1 production', ally: '+2 production and a free soldier every 15 turns' },
  arcane: { name: 'Mystic', friend: '+2 mana', ally: '+4 mana' },
};
export const FRIEND_AT = 30;
export const ALLY_AT = 60;
export const ALLY_FAME = 8;
export const GIFT_INFLUENCE = 15;
export const giftCost = (age: number) => 40 + 20 * age;
/** The last turn of a match with no age-based limit: the most Fame wins after it. */
export const TURN_CAP = 1000;
export const ROUTE_TURNS = 30;
export const ROUTE_RANGE = 12;
export const TRUCE_TURNS = 10;
export const PEACE_AFTER = 5;

export const EMBARKED_STRENGTH = 10;
export const EMBARKED_MOVE = 3;
export const BUILDER_CHARGES = 3;
export const XP_LEVELS = [15, 45, 90];

export interface PromoDef { id: string; name: string; desc: string; attack?: number; defend?: number; vsRanged?: number; vsCity?: number; vsWounded?: number; vsUnits?: number; move?: number; range?: number; sight?: number; heal?: number }
const P = (id: string, name: string, desc: string, e: Partial<PromoDef>): PromoDef => ({ id, name, desc, ...e });
/** Four promotions per class: the first pair is offered at level 1, the second at level 2, and a passed-over one at level 3. */
export const PROMOS: Partial<Record<UnitClass, PromoDef[]>> = {
  melee: [P('shieldwall', 'Shield wall', '+7 defending against ranged attacks', { vsRanged: 7 }), P('battlecry', 'Battle cry', '+5 when attacking', { attack: 5 }),
    P('tortoise', 'Tortoise', '+5 when defending', { defend: 5 }), P('stormer', 'Stormer', '+7 against cities', { vsCity: 7 })],
  anticav: [P('thrust', 'Thrust', '+5 when attacking', { attack: 5 }), P('holdfast', 'Hold fast', '+7 when defending', { defend: 7 }),
    P('square', 'Square', '+7 defending against ranged attacks', { vsRanged: 7 }), P('quickstep', 'Quick step', '+1 move', { move: 1 })],
  ranged: [P('volley', 'Volley', '+5 against units', { vsUnits: 5 }), P('bulwark', 'Bulwark', '+7 when defending', { defend: 7 }),
    P('deadeye', 'Dead eye', '+7 against wounded units', { vsWounded: 7 }), P('longshot', 'Long shot', '+1 range', { range: 1 })],
  cavalry: [P('charge', 'Charge', '+5 when attacking', { attack: 5 }), P('barding', 'Barding', '+7 defending against ranged attacks', { vsRanged: 7 }),
    P('pursuit', 'Pursuit', '+1 move', { move: 1 }), P('rout', 'Rout', '+7 against wounded units', { vsWounded: 7 })],
  siege: [P('grapeshot', 'Grapeshot', '+7 against units', { vsUnits: 7 }), P('crew', 'Crew shields', '+7 when defending', { defend: 7 }),
    P('shatter', 'Shatter', '+7 against cities', { vsCity: 7 }), P('spotter', 'Spotter', '+1 range', { range: 1 })],
  scout: [P('pathfinder', 'Pathfinder', '+1 move', { move: 1 }), P('farsight', 'Far sight', '+1 sight', { sight: 1 }),
    P('sentry', 'Sentry', '+7 when defending', { defend: 7 }), P('ambush', 'Ambush', '+10 when attacking', { attack: 10 })],
  arcane: [P('focus', 'Focus', '+5 when attacking', { attack: 5 }), P('ward', 'Ward', '+7 when defending', { defend: 7 }),
    P('surge', 'Surge', '+1 range', { range: 1 }), P('mend', 'Mend', 'Heals 10 more each turn', { heal: 10 })],
  naval: [P('helmsman', 'Helmsman', '+1 move', { move: 1 }), P('ram', 'Ram', '+5 when attacking', { attack: 5 }),
    P('hull', 'Reinforced hull', '+7 when defending', { defend: 7 }), P('boarding', 'Boarding', '+7 against wounded units', { vsWounded: 7 })],
};
export const PROMO_BY_ID: Record<string, PromoDef> = Object.fromEntries(Object.values(PROMOS).flat().map((p) => [p!.id, p!]));

// ---------- quarters and buildings ----------
export interface QuarterDef { id: QuarterType; name: string; cost: number; tech: TechId; base: Partial<Yields>; yieldKey: YieldKey | null; adjacency: string }
export const QUARTERS: Record<QuarterType, QuarterDef> = {
  academy: { id: 'academy', name: 'Academy', cost: 60, tech: 'runes', base: { lore: 2 }, yieldKey: 'lore', adjacency: '+1 per mountain and glacier (+1½ in a range), +½ per forest and jungle (+1 in deep wood)' },
  market: { id: 'market', name: 'Market', cost: 60, tech: 'trade', base: { gold: 1 }, yieldKey: 'gold', adjacency: '+1 per river tile, oasis and Harbour, +½ per other quarter' },
  forge: { id: 'forge', name: 'Forge', cost: 60, tech: 'bronze', base: { production: 1 }, yieldKey: 'production', adjacency: '+2 per volcano, +1 per mine, quarry and ashfield, +½ per hills and range mountain' },
  sanctum: { id: 'sanctum', name: 'Sanctum', cost: 60, tech: 'rites', base: { mana: 1 }, yieldKey: 'mana', adjacency: '+1 per marsh, jungle, blightmoor and crystal, +½ per forest (+1 in deep wood)' },
  plaza: { id: 'plaza', name: 'Plaza', cost: 60, tech: 'storytelling', base: { culture: 1 }, yieldKey: 'culture', adjacency: '+1 per quarter and the city centre, +1 per wonder in a city centre beside it' },
  garrison: { id: 'garrison', name: 'Garrison', cost: 60, tech: 'drill', base: {}, yieldKey: null, adjacency: '+2 city strength per hills or mountain' },
  harbour: { id: 'harbour', name: 'Harbour', cost: 60, tech: 'shipbuilding', base: { gold: 1, food: 1 }, yieldKey: 'gold', adjacency: '+1 per fish, pearls, reef and the city centre' },
};
/** What an Academy or Forge gains for each adjacent mountain that is part of a range, and an Academy or Sanctum for each adjacent deep-wood tile, on top of the plain bonus. */
export const RANGE_BONUS = 0.5;
export const DEEP_WOOD_BONUS = 0.5;
export const QUARTER_LIST: QuarterType[] = ['academy', 'market', 'forge', 'sanctum', 'plaza', 'garrison', 'harbour'];

export interface BuildingDef {
  id: BuildingId; name: string; cost: number; tech: TechId; quarter?: QuarterType; after?: BuildingId;
  yields?: Partial<Yields>; housing?: number; contentment?: number; upkeep: number; desc: string; needsRiver?: boolean; needsMountain?: boolean;
}
const b = (id: string, name: string, cost: number, tech: string, desc: string, e: Partial<BuildingDef> = {}): BuildingDef => ({ id, name, cost, tech, desc, upkeep: 1, ...e });
export const BUILDING_LIST: BuildingDef[] = [
  b('granary', 'Granary', 60, 'irrigation', '+1 food, +2 housing', { yields: { food: 1 }, housing: 2 }),
  b('monument', 'Monument', 50, 'storytelling', '+2 culture', { yields: { culture: 2 } }),
  b('walls', 'Walls', 80, 'masonry', '+100 city health and a ranged strike', { upkeep: 0 }),
  b('watermill', 'Watermill', 70, 'irrigation', '+1 food, +1 production (river city)', { yields: { food: 1, production: 1 }, needsRiver: true }),
  b('deepmine', 'Deep mine', 80, 'bronze', '+2 production (city within 2 tiles of a mountain)', { yields: { production: 2 }, needsMountain: true }),
  b('tavern', 'Tavern', 80, 'brewing', '+1 contentment', { contentment: 1 }),
  b('aqueduct', 'Aqueduct', 100, 'engineering', '+2 housing, or +4 without fresh water', { housing: 2 }),
  b('library', 'Library', 80, 'scholarship', '+2 lore', { quarter: 'academy', yields: { lore: 2 } }),
  b('college', 'College', 160, 'academies', '+4 lore', { quarter: 'academy', after: 'library', yields: { lore: 4 } }),
  b('bazaar', 'Bazaar', 80, 'guilds', '+3 gold', { quarter: 'market', yields: { gold: 3 } }),
  b('countinghouse', 'Counting house', 160, 'banking', '+5 gold', { quarter: 'market', after: 'bazaar', yields: { gold: 5 } }),
  b('workshop', 'Workshop', 80, 'guilds', '+2 production', { quarter: 'forge', yields: { production: 2 } }),
  b('foundry', 'Foundry', 160, 'foundries', '+4 production', { quarter: 'forge', after: 'workshop', yields: { production: 4 } }),
  b('shrine', 'Shrine', 80, 'enchanting', '+2 mana', { quarter: 'sanctum', yields: { mana: 2 } }),
  b('spire', 'Spire', 160, 'arcana', '+4 mana', { quarter: 'sanctum', after: 'shrine', yields: { mana: 4 } }),
  b('theatre', 'Theatre', 80, 'theatre', '+2 culture', { quarter: 'plaza', yields: { culture: 2 } }),
  b('greathall', 'Great hall', 160, 'greathalls', '+4 culture, +1 contentment', { quarter: 'plaza', after: 'theatre', yields: { culture: 4 }, contentment: 1 }),
  b('barracks', 'Barracks', 80, 'drill', '+25% experience for land units trained here', { quarter: 'garrison' }),
  b('armoury', 'Armoury', 140, 'steel', '+1 of each strategic resource a turn', { quarter: 'garrison', after: 'barracks' }),
  b('lighthouse', 'Lighthouse', 80, 'cartography', '+1 food on coast tiles, +1 housing', { quarter: 'harbour', housing: 1 }),
  b('shipyard', 'Shipyard', 140, 'admiralty', '+25% production for ships', { quarter: 'harbour', after: 'lighthouse' }),
];
export const BUILDINGS: Record<BuildingId, BuildingDef> = Object.fromEntries(BUILDING_LIST.map((x) => [x.id, x]));

// ---------- races ----------
export type RaceRule = 'quarters' | 'forest' | 'mountains' | 'restless' | 'manaUpkeep' | 'amphibious' | 'hidden' | 'flight';
export interface RaceDef {
  id: RaceId;
  name: string;
  adjective: string;
  color: string;
  ink: string;
  free: boolean;
  rule: RaceRule;
  ruleText: string;
  units: Partial<Record<UnitType, Partial<UnitDef> & { name: string; note: string }>>;
  building: { replaces: BuildingId; name: string; desc: string } & Partial<BuildingDef>;
  cities: string[];
}
export const RACES: Record<RaceId, RaceDef> = {
  humans: {
    id: 'humans', name: 'Humans', adjective: 'Human', color: '#b23a3a', ink: '#fff4e0', free: true, rule: 'quarters',
    ruleText: 'Cities hold one quarter per 2 population instead of 3.',
    units: {
      swordsman: { name: 'Man-at-arms', needs: {}, note: 'Swordsman that needs no iron' },
      archer: { name: 'Yeoman', range: 3, note: 'Archer with range 3' },
    },
    building: { replaces: 'workshop', name: 'Guildhall', desc: '+2 production, +2 gold', yields: { production: 2, gold: 2 } },
    cities: ['Ardenhold', 'Westmarch', 'Calder', 'Thornwick', 'Greywater', 'Highmere', 'Stonebridge', 'Larkfield', 'Eastwatch', 'Brannoch', 'Oldhaven', 'Wynford'],
  },
  elves: {
    id: 'elves', name: 'Wood Elves', adjective: 'Elven', color: '#2f7d5b', ink: '#f6f1e1', free: true, rule: 'forest',
    ruleText: 'Improvements and quarters are built inside forest, keep its yield, and the forest is never cleared.',
    units: {
      scout: { name: 'Warden', strength: 18, attacks: 2, note: 'Scout with strength 18 that attacks twice' },
      crossbowman: { name: 'Greenbow', forestBonus: 5, hidden: 'forest', note: 'Crossbowman: +5 in forest and unseen there unless adjacent' },
    },
    building: { replaces: 'shrine', name: 'Moonwell', desc: '+2 mana, +1 food per adjacent forest', yields: { mana: 2 } },
    cities: ['Silvaren', 'Lethiel', 'Amberglade', 'Thalanor', 'Mistbough', 'Eryndal', 'Faelwood', 'Nimrae', 'Oakenspire', 'Vaelis', 'Starfall', 'Lorewyn'],
  },
  dwarves: {
    id: 'dwarves', name: 'Dwarves', adjective: 'Dwarven', color: '#c9a227', ink: '#2b2110', free: true, rule: 'mountains',
    ruleText: 'Units cross mountains, cities work them for 2 production, and mines can be dug in them.',
    units: {
      spearman: { name: 'Ironbreaker', defendBonus: 7, note: 'Spearman with +7 when defending' },
      catapult: { name: 'Thunder-ram', moveAndFire: true, note: 'Catapult that may move and fire' },
    },
    building: { replaces: 'foundry', name: 'Deep forge', desc: '+4 production, +1 more per mine', yields: { production: 4 } },
    cities: ['Karag Dûm', 'Hammerdeep', 'Grimhold', 'Stonehelm', 'Ironvault', 'Durnhal', 'Kazrak', 'Anvilmar', 'Brundir', 'Emberhall', 'Goldvein', 'Thrumgar'],
  },
  orcs: {
    id: 'orcs', name: 'Orcs', adjective: 'Orcish', color: '#5d7d2a', ink: '#f3f7e4', free: false, rule: 'restless',
    ruleText: 'Cities ignore contentment, but lose 10% of yields if no orc unit has fought for 15 turns.',
    units: {
      horseman: { name: 'Raider', freePillage: true, note: 'Horseman that pillages without ending its move, for 50 gold' },
      warrior: { name: 'Brute', strength: 28, upkeep: 0, note: 'Warrior with strength 28 and no upkeep' },
    },
    building: { replaces: 'barracks', name: 'War pit', desc: '+2 production; units trained here start with 15 experience', yields: { production: 2 } },
    cities: ['Gorrak', 'Uzgul', 'Skarn', 'Mugdush', 'Bloodtusk', 'Drazh', 'Krull', 'Ashgor', 'Vorgath', 'Nazruk', 'Thokk', 'Grashna'],
  },
  darkelves: {
    id: 'darkelves', name: 'Dark Elves', adjective: 'Dark Elven', color: '#6b3fa0', ink: '#f6effb', free: false, rule: 'manaUpkeep',
    ruleText: 'Upkeep is paid in mana (half the gold cost), mana can rush production, and the capital makes +3 mana, +2 culture and +1 production.',
    units: {
      scout: { name: 'Shade', hidden: 'always', canPillage: true, note: 'Scout seen only from an adjacent tile; may pillage' },
      mage: { name: 'Blood mage', killHeal: 15, note: 'Mage that heals 15 on a kill' },
    },
    building: { replaces: 'library', name: 'Black library', desc: '+3 lore, +1 mana', yields: { lore: 3, mana: 1 } },
    cities: ['Vel Sharoth', 'Nyxara', 'Duskmere', 'Ilythar', 'Shadowfen', 'Morvael', 'Umbrath', 'Zhaelin', 'Nightspire', 'Kaer Voss', 'Sablehold', 'Xyrene'],
  },
  lizardfolk: {
    id: 'lizardfolk', name: 'Lizardfolk', adjective: 'Lizardfolk', color: '#1f8a8a', ink: '#f1fbfb', free: false, rule: 'amphibious',
    ruleText: 'Land units cross coast and marsh freely without embarking, and cities work marsh for +1 food and +1 production.',
    units: {
      archer: { name: 'Skink skirmisher', move: 3, note: 'Archer with 3 moves' },
      swordsman: { name: 'Saurian', strength: 40, needs: {}, wetHeal: 10, note: 'Swordsman with strength 40, no iron, heals 10 more in marsh or coast' },
    },
    building: { replaces: 'granary', name: 'Spawning pool', desc: '+2 food, +2 housing', yields: { food: 2 }, housing: 2 },
    cities: ['Sszathra', 'Xlotl', 'Tzunak', 'Mirefang', 'Quetzara', 'Oxyl', 'Itzapan', 'Hssk', 'Chotec', 'Zlatan', 'Teptoq', 'Yaxil'],
  },
  halflings: {
    id: 'halflings', name: 'Halflings', adjective: 'Halfling', color: '#d27a2c', ink: '#2a1808', free: false, rule: 'hidden',
    ruleText: 'Enemies see your cities, quarters and improvements only from within 2 tiles. Your soldiers have −3 strength. Every city makes +1 food and +1 gold.',
    units: {
      archer: { name: 'Slinger', cost: 30, range: 1, attacks: 2, note: 'Archer costing 30 that attacks twice at range 1' },
      spearman: { name: 'Bounder', move: 3, sight: 3, note: 'Spearman with 3 moves that sees 3 tiles' },
    },
    building: { replaces: 'tavern', name: 'Burrow', desc: '+2 contentment, +2 housing', contentment: 2, housing: 2 },
    cities: ['Appledown', 'Bramblewick', 'Tuckhollow', 'Puddleby', 'Nettlecombe', 'Mossford', 'Little Barrow', 'Hazelbank', 'Cloverlea', 'Underbough', 'Willowmere', 'Thistledown'],
  },
  drakkull: {
    id: 'drakkull', name: 'Drakkull', adjective: 'Drakkull', color: '#c9c3b8', ink: '#8c1c1c', free: false, rule: 'flight',
    ruleText: 'Once Riding is known, train one flying Drake rider for each city within 2 tiles of a mountain, every city near a mountain makes +1 production, and the capital makes +2 production and +2 lore.',
    units: {
      drakerider: { name: 'Drake rider', note: 'Flying cavalry, strength 45: ignores terrain and zones of control. Costs mana.' },
      scout: { name: 'Skywatcher', sight: 4, note: 'Scout that sees 4 tiles' },
    },
    building: { replaces: 'barracks', name: 'Eyrie', desc: '+1 mana, +3 production; raises the Drake rider limit by one', yields: { mana: 1, production: 3 } },
    cities: ['Drakkmar', 'Skyreach', 'Vyrnhold', 'Ashwing', 'Talonspire', 'Cindergard', 'Wyrmrest', 'Karthuun', 'Emberclaw', 'Stormeyrie', 'Scalehaven', 'Fyrnok'],
  },
};
export const RACE_LIST: RaceId[] = ['humans', 'elves', 'dwarves', 'orcs', 'darkelves', 'lizardfolk', 'halflings', 'drakkull'];
export const FREE_TOWN_NAMES = ['Ashford', 'Tolmar', 'Brindle', 'Kessa', 'Oru', 'Vantis', 'Duneholt', 'Marrow', 'Sel', 'Ibra', 'Quay', 'Thorne', 'Pell', 'Harrow', 'Dunmoor', 'Wend'];

/** A unit's stats for a given race (null for free towns). */
export function unitDefFor(race: RaceId | null, type: UnitType): UnitDef {
  const base = UNITS[type];
  const over = race ? RACES[race].units[type] : undefined;
  if (!over) return base;
  const { note, ...rest } = over;
  return { ...base, ...rest, type, note };
}
/** Whether a race may ever train this unit type. */
export const raceCanTrain = (race: RaceId, type: UnitType) => type !== 'drakerider' || race === 'drakkull';

/** A building's definition for a race, with the race's unique replacement applied. */
export function buildingDefFor(race: RaceId | null, id: BuildingId): BuildingDef {
  const base = BUILDINGS[id];
  if (!race || RACES[race].building.replaces !== id) return base;
  const { replaces, ...rest } = RACES[race].building;
  return { ...base, ...rest, id };
}

/** `dreadEvery`: dread rises by 1 on its own every this many turns. `ruinDread`: dread from each ruin plundered (bigger maps hold more ruins). */
export const MAP_SIZES: Record<MapSize, { w: number; h: number; players: number; towns: number; turns: number; dreadEvery: number; ruinDread: number; name: string }> = {
  duel: { w: 40, h: 26, players: 2, towns: 4, turns: 120, dreadEvery: 2, ruinDread: 2, name: 'Duel' },
  small: { w: 56, h: 36, players: 4, towns: 7, turns: 160, dreadEvery: 3, ruinDread: 2, name: 'Small' },
  standard: { w: 72, h: 46, players: 6, towns: 10, turns: 200, dreadEvery: 3, ruinDread: 1, name: 'Standard' },
  large: { w: 88, h: 56, players: 8, towns: 14, turns: 250, dreadEvery: 4, ruinDread: 1, name: 'Large' },
};
