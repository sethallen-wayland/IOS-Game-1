export type Terrain = 'grassland' | 'plains' | 'desert' | 'tundra' | 'mountain' | 'coast' | 'ocean' | 'glacier' | 'packice';
export type Feature = 'forest' | 'marsh' | 'jungle' | 'oasis' | 'ashfield' | 'reef' | 'blightmoor';
export type Resource =
  | 'grain' | 'game' | 'fish' | 'stone'
  | 'gems' | 'silk' | 'wine' | 'spice' | 'pearls' | 'incense'
  | 'horses' | 'iron' | 'starmetal' | 'crystal';
export type Strategic = 'horses' | 'iron' | 'starmetal' | 'crystal';
export type Improvement = 'farm' | 'mine' | 'lumbercamp' | 'pasture' | 'camp' | 'quarry' | 'plantation' | 'boats' | 'well';
export type QuarterType = 'academy' | 'market' | 'forge' | 'sanctum' | 'plaza' | 'garrison' | 'harbour';
export type UnitClass = 'melee' | 'anticav' | 'ranged' | 'cavalry' | 'siege' | 'scout' | 'arcane' | 'naval' | 'civilian';
export type UnitType =
  | 'warrior' | 'swordsman' | 'champion' | 'spearman' | 'pikeman' | 'archer' | 'crossbowman'
  | 'horseman' | 'knight' | 'catapult' | 'trebuchet' | 'scout' | 'ranger' | 'mage' | 'archmage'
  | 'galley' | 'warship' | 'manofwar' | 'settler' | 'builder' | 'drakerider'
  | 'warlord' | 'pathfinder' | 'sage';
export type School = 'life' | 'flame' | 'sight' | 'shadow';
export type SpellId =
  | 'mend' | 'harvest' | 'regrowth' | 'sanctuary' | 'hallow'
  | 'firebolt' | 'haste' | 'flamewall' | 'meteor' | 'warcall'
  | 'farsight' | 'veil' | 'scry' | 'sway' | 'foresight'
  | 'wither' | 'banish' | 'raisethrall' | 'blight' | 'dominion';
export type StateKind = 'trade' | 'lore' | 'arms' | 'arcane';
export type VictoryKind = 'conquest' | 'wonders' | 'league' | 'lore' | 'fame' | 'last';
export type RaceId = 'humans' | 'elves' | 'dwarves' | 'orcs' | 'darkelves' | 'lizardfolk' | 'halflings' | 'drakkull';
export type Difficulty = 'easy' | 'normal' | 'hard';
export type MapSize = 'duel' | 'small' | 'standard' | 'large';
export type Focus = 'balanced' | 'food' | 'production' | 'gold';
export type YieldKey = 'food' | 'production' | 'gold' | 'lore' | 'culture' | 'mana';
export type TechId = string;
export type BuildingId = string;

export const NEUTRAL = -1;

export interface Tile {
  terrain: Terrain;
  hills?: boolean;
  /** A mountain that smoulders: richer, and it erupts now and then. */
  volcano?: boolean;
  feature?: Feature;
  river?: boolean;
  resource?: Resource;
  improvement?: Improvement;
  road?: boolean;
  pillaged?: boolean;
  /** Id of the city whose borders hold this tile. */
  city?: number;
  quarter?: QuarterType;
  /** An unexplored ruin: the first player unit to enter claims what it holds. */
  ruin?: boolean;
  /** A raider lair: sends out raiders until a soldier marches in. */
  lair?: boolean;
  /** Regrowth spell: +1 food here through this turn. */
  regrown?: number;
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
  xp: number;
  /** Promotions taken; a unit is owed one while promos.length < level earned by xp. */
  promos: string[];
  /** Turns spent without moving or attacking (0, 1 or 2). */
  fortified: number;
  /** Told to hold: left out of the player's to-do count until it moves or an enemy comes near. */
  asleep?: boolean;
  /** Told to explore on its own: it moves toward unknown land at the start of each of its owner's turns. */
  exploring?: boolean;
  /** Resting until healed: asleep, and woken at full health. */
  /** Fortified on watch: asleep, but wakes when an enemy soldier comes within two tiles. */
  guard?: boolean;
  resting?: boolean;
  /** Health regained at the start of its owner's current turn, for the interface to show. */
  healed?: number;
  /** Builder charges left. */
  charges?: number;
  /** Trained at a Barracks: earns 25% more experience. */
  drilled?: boolean;
  /** A neutral unit that roams and raids: 'raider' from a lair, 'thrall' from the Citadel. */
  roams?: 'raider' | 'thrall';
  /** Artifacts a hero carries. */
  items?: string[];
  /** A thrall raised or taken by a spell: it serves its owner through this turn, then crumbles. It costs no upkeep and draws no stock. */
  bound?: number;
  /** Veil spell: unseen by others through this turn, except from the next tile. */
  veiled?: number;
}

/** A hero struck down: returns at the capital on turn `back`. */
export interface FallenHero { type: UnitType; xp: number; promos: string[]; items: string[]; back: number }

export type QueueItem =
  | { kind: 'unit'; id: UnitType }
  | { kind: 'building'; id: BuildingId }
  | { kind: 'quarter'; id: QuarterType; x: number; y: number }
  | { kind: 'repair'; id: QuarterType }
  | { kind: 'wonder'; id: string };

export interface CityQuarter { type: QuarterType; x: number; y: number; pillaged: boolean }

export interface City {
  id: number;
  owner: number;
  /** Player who founded it, or NEUTRAL for a free town. */
  founder: number;
  name: string;
  x: number;
  y: number;
  size: number;
  food: number;
  culture: number;
  claimed: number;
  focus: Focus;
  queue: QueueItem[];
  /** Production already put into items, by key (kind:id). */
  progress: Record<string, number>;
  buildings: BuildingId[];
  quarters: CityQuarter[];
  capital: boolean;
  hp: number;
  /** Turn on which the city was last attacked. */
  hitTurn: number;
  /** Health repaired at the start of its owner's current turn, for the interface to show. */
  repaired?: number;
  struck: boolean;
  bestRanged: number;
  /** The dark power's stronghold. */
  dark?: boolean;
  /** Harvest spell: +50% food through this turn. */
  blessedUntil?: number;
  /** Sanctuary spell: through this turn the city cannot lose loyalty and heals the units in and beside it. */
  sanctuaryUntil?: number;
  /** Blight spell: half its food is lost through this turn. */
  blightedUntil?: number;
  /** The first city this player founded: the seat a conqueror must hold. */
  seat?: number;
  /** Wonders standing here. */
  wonders?: string[];
  /** Loyalty, 0 to 100. Below 30 the city is restless; at 0 it breaks away (a capital never does). */
  loyalty: number;
  /** A city-state: what it offers, each player's influence, and who has met it. */
  state?: { kind: StateKind; influence: number[]; met: number[]; ally?: number; struck?: Record<number, number> };
}

/** A trade route from one of the owner's cities to another city, until a turn. */
export interface Route { owner: number; from: number; to: number; toOwner: number; until: number }
export interface War { a: number; b: number; since: number }
export interface Truce { a: number; b: number; until: number }
/** A peace offer waiting for a human player's answer. `refused` marks one turned down or left unanswered; it is remembered for 8 turns. */
/** Something realms can hand each other: gold or a stockpiled resource. */
export type Good = 'gold' | Strategic;
export interface Bundle { kind: Good; n: number }
/** A trade one realm has put to another: `from` gives `give` and receives `get`. */
export interface Deal { from: number; to: number; give: Bundle; get: Bundle; turn: number }
export interface Offer { from: number; to: number; turn: number; refused?: boolean }
/** A pact of non-aggression between two realms, until a turn. Declaring war while it holds breaks it. */
export interface Pact { a: number; b: number; until: number }
export type MemoryKind = 'war' | 'broke' | 'faith' | 'took' | 'settled' | 'trade' | 'gift' | 'ally' | 'sway' | 'blight';
/** Something `holder` remembers `of` doing on `turn`: worth `n` to its opinion then, fading by 1 a turn. */
export interface Memory { holder: number; of: number; kind: MemoryKind; n: number; turn: number }
/** A Flame wall: enemy soldiers of `owner` who step onto one of `tiles` are burned, through turn `until`. */
export interface Fire { owner: number; tiles: number[]; until: number }

export interface Player {
  id: number;
  race: RaceId;
  ai: boolean;
  difficulty: Difficulty;
  gold: number;
  lore: number;
  mana: number;
  research: TechId | null;
  /** Techs still to research on the way to a chosen goal, in order. */
  path: TechId[];
  techs: TechId[];
  stock: Record<Strategic, number>;
  /** Supply owed but not yet taken from each stock, in fifths of one (a unit draws 1 every 5 turns). */
  owed: Record<Strategic, number>;
  /** Stocks that are empty while income does not cover the draw: what needs them is ill-supplied. */
  short: Strategic[];
  /** Turn of the last trade struck or proposed with each other player. */
  dealt?: Record<number, number>;
  alive: boolean;
  bonusFame: number;
  explored: number[];
  citiesFounded: number;
  /** Last turn any of this player's units fought (for Orcs). */
  foughtTurn: number;
  fallen: FallenHero[];
  /** Spells cast this turn. */
  casts: number;
  /** Culture saved towards the next policy. */
  culture: number;
  policies: string[];
  government: string | null;
  /** Turn the government was last chosen. */
  govTurn: number;
  /** A changed government: turmoil lasts through this turn. */
  turmoilUntil?: number;
  /** Spells studied, in the order they were learned. */
  spells: SpellId[];
  /** The spell being studied. */
  study: SpellId | null;
  /** Study saved towards the current spell: mana income counts toward it each turn while a spell is being studied. */
  studyPts: number;
  /** For spells with a cooldown: the first turn each may be cast again. */
  cooldown: Record<string, number>;
  /** This player's share of the dread they caused. */
  taint: number;
  /** How each other player was last said to regard this one: -1 hostile, 0 neither, 1 friendly. Indexed by player id. */
  mood: number[];
  /** Warcall: every unit fights at +5 through this turn. */
  warcallUntil?: number;
  /** Foresight: rivals' production, study and hidden units are seen through this turn, and units defend at +3. */
  foresightUntil?: number;
  /** Scry: for each rival watched (by player id), the last turn its stocks, study and opinions are seen. */
  scry?: Record<number, number>;
}

/** `alert` marks news the player must be shown and dismiss: war, a lost city, disbanded units. */
export interface LogEntry { turn: number; text: string; x?: number; y?: number; player?: number; alert?: boolean }

export interface State {
  version: number;
  seed: number;
  rng: number;
  size: MapSize;
  w: number;
  h: number;
  maxTurns: number;
  /** Long match: it ends by Fame only after TURN_CAP turns. maxTurns still paces the ages. */
  endless?: boolean;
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
  tag?: string;
  /** The dark power: when its Citadel rises, the Citadel's city id while it stands, and whether it has been thrown down. */
  /**
   * The dark power. `dread` runs 0 to 100; `band` is how many of its thresholds (25, 50, 75, 100) are in force;
   * `losses` counts soldiers lost in wars between players toward the next point of dread (0 to 2);
   * `rose` is the turn the Citadel rose, `city` its id while it stands, `fallen` whether it has been thrown down.
   */
  dark: { dread: number; band: number; losses: number; rose?: number; city?: number; fallen?: boolean; /** The dread band whose blightmoor has already spread. */ blighted?: number };
  /** Artifacts already found. */
  found: string[];
  wars: War[];
  truces: Truce[];
  offers: Offer[];
  /** Trades waiting for a person's answer. */
  deals?: Deal[];
  routes: Route[];
  /** What players remember of each other: the dated entries that make up opinion. */
  memories: Memory[];
  pacts: Pact[];
  /** Pacts offered to a person and not yet answered (or refused, and remembered for 8 turns). */
  pactOffers: Offer[];
  /** Flame walls burning on the map. */
  fires: Fire[];
  /** Players feared as the leader, updated as each round begins. */
  feared: number[];
  /** How the match was won. */
  victory?: VictoryKind;
  /** Near-victory warnings already given, as `player:kind`. */
  warned: string[];
}

export interface GameConfig {
  seed: number;
  size: MapSize;
  players: { race: RaceId; ai: boolean; difficulty: Difficulty }[];
  tag?: string;
  /** Play without a turn limit. */
  endless?: boolean;
}

export type BuilderJob = Improvement | 'road' | 'clear' | 'repair';

export type Action =
  | { type: 'move'; unit: number; x: number; y: number }
  | { type: 'attack'; unit: number; target: number }
  | { type: 'attackCity'; unit: number; city: number }
  | { type: 'sleep'; unit: number; guard?: boolean }
  | { type: 'wake'; unit: number }
  | { type: 'rest'; unit: number }
  | { type: 'explore'; unit: number; on: boolean }
  | { type: 'cast'; spell: SpellId; x: number; y: number }
  | { type: 'strike'; city: number; target: number }
  | { type: 'found'; unit: number }
  | { type: 'work'; unit: number; job: BuilderJob }
  | { type: 'pillage'; unit: number }
  | { type: 'upgrade'; unit: number }
  | { type: 'promote'; unit: number; promo: string }
  | { type: 'disband'; unit: number }
  | { type: 'queue'; city: number; item: QueueItem; front?: boolean }
  | { type: 'unqueue'; city: number; index: number }
  | { type: 'reorder'; city: number; from: number; to: number }
  | { type: 'rush'; city: number; mana?: boolean }
  | { type: 'focus'; city: number; focus: Focus }
  | { type: 'buyTile'; city: number; x: number; y: number }
  | { type: 'research'; tech: TechId }
  | { type: 'declareWar'; player: number }
  | { type: 'peace'; player: number }
  | { type: 'answer'; player: number; accept: boolean }
  | { type: 'trade'; player: number; give: Bundle; get: Bundle }
  | { type: 'deal'; player: number; accept: boolean }
  | { type: 'gift'; city: number }
  | { type: 'study'; spell: SpellId }
  | { type: 'giftGold'; player: number; gold: number }
  | { type: 'pact'; player: number }
  | { type: 'pactAnswer'; player: number; accept: boolean }
  | { type: 'adopt'; policy: string }
  | { type: 'govern'; government: string }
  | { type: 'route'; from: number; to: number }
  | { type: 'unroute'; from: number }
  | { type: 'endTurn' };

/**
 * 6: the map became a hex grid (odd-r offset rows); older saves hold square-grid maps and are discarded.
 * 7: deeper systems (city loyalty, stocks that are drawn on, crystal as a stock, turmoil); older saves are discarded.
 * 8: opinion, pacts, dread and taint in place of a fixed arrival turn, and spells studied in a tree; older saves are discarded.
 */
export const STATE_VERSION = 8;
export const AGES = ['Dawn', 'Kingdoms', 'Steel', 'Lore', 'Legends'];
