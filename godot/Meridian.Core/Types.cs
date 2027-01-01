// Port of src/engine/types.ts. Field names match the TypeScript so saved matches and test traces line up.
namespace Meridian.Core;

public class Tile
{
    public string terrain = "";
    public bool hills;
    /// A mountain that smoulders: richer, and it erupts now and then.
    public bool volcano;
    /// forest, marsh, jungle, oasis, ashfield or reef.
    public string? feature;
    public bool river;
    public string? resource;
    public string? improvement;
    public bool road;
    public bool pillaged;
    /// Id of the city whose borders hold this tile.
    public int? city;
    public string? quarter;
    /// A wonder standing on this tile (its id), beside the city it belongs to.
    public string? wonder;
    public bool ruin;
    public bool lair;
    /// Regrowth spell: +1 food here through this turn.
    public int? regrown;
    /// The school of magic this tile has been shaped to (life, flame, sight or shadow), or null.
    public string? shaped;
}

public class Unit
{
    public int id;
    public int owner;
    public string type = "";
    public int x;
    public int y;
    public double hp;
    public double moves;
    public int attacksLeft;
    public bool moved;
    public bool attacked;
    public bool embarked;
    /// A Bonecaller: the last turn it raised a Risen.
    public int? raised;
    /// Id of the ship this unit is aboard, or null. Cargo keeps the ship's tile as its own x,y. Added with state version 9.
    public int? carrier;
    public double xp;
    public List<string> promos = new();
    /// 0 for one unit; 1 for a corps (two merged); 2 for an army (three).
    public int corps;
    public int fortified;
    public bool asleep;
    public bool exploring;
    /// A move order that lasts more than one turn: the tile (index) the unit is headed for, or null. Set by goto, cleared on arrival,
    /// when there is no way any more, when an enemy comes beside it, or by any other order. Added within state version 9 (older saves
    /// and version 9 saves made before it have none).
    public int? dest;
    public bool guard;
    public bool resting;
    public double? healed;
    public int? charges;
    public bool drilled;
    /// "raider" or "thrall".
    public string? roams;
    public List<string>? items;
    /// A thrall raised or taken by a spell: it serves its owner through this turn, then crumbles. It costs no upkeep and draws no stock.
    public int? bound;
    /// Veil spell: unseen by others through this turn, except from the next tile.
    public int? veiled;
    /// Bless: +5 strength through this turn. Curse: −7 through this turn. A Warlock's wound: it does not heal through this turn.
    public int? blessedUntil, cursedUntil, witheredUntil;
    /// Caught in a Cave Spider's web: its next turn begins with no moves.
    public bool webbed;
    /// Enemy soldiers it has slain (a Bone Colossus grows with them).
    public int kills;
}

public class FallenHero
{
    public string type = "";
    public double xp;
    public List<string> promos = new();
    public List<string> items = new();
    public int back;
}

/// kind: unit | building | quarter | repair | wonder. x and y only for a quarter.
public class QueueItem
{
    public string kind = "";
    public string id = "";
    public int? x;
    public int? y;
}

public class CityQuarter
{
    public string type = "";
    public int x;
    public int y;
    public bool pillaged;
}

public class CityState
{
    public string kind = "";
    public List<double> influence = new();
    public List<int> met = new();
    public int? ally;
    public SortedDictionary<int, int>? struck;
    /// What it gives its ally (STATE_BONUSES).
    public string bonus = "";
}

public class City
{
    /// Realms that have left a trading post here: their routes may start their reach from this city.
    public List<int> posts = new();
    /// Shaping gathered towards the next tile this city shapes.
    public double shaping;
    public int id;
    public int owner;
    public int founder;
    public string name = "";
    public int x;
    public int y;
    public int size;
    public double food;
    public double culture;
    public int claimed;
    public string focus = "balanced";
    public List<QueueItem> queue = new();
    public JsMap<double> progress = new();
    public List<string> buildings = new();
    public List<CityQuarter> quarters = new();
    public bool capital;
    public double hp;
    /// The health of its walls, which must fall before the city itself can be harmed (0 without walls, or once breached).
    public double walls;
    public int hitTurn;
    public double? repaired;
    public bool struck;
    public double bestRanged;
    public bool dark;
    public int? blessedUntil;
    /// Kindle the Forge: +50% production through this turn.
    public int? kindledUntil;
    /// Sanctuary spell: through this turn the city cannot lose loyalty and heals the units in and beside it.
    public int? sanctuaryUntil;
    /// Blight spell: half its food is lost through this turn.
    public int? blightedUntil;
    public int? seat;
    public List<string>? wonders;
    /// Loyalty, 0 to 100. Below 30 the city is restless; at 0 it breaks away (a capital never does).
    public double loyalty;
    public CityState? state;
    /// The realm that has just taken this city and has yet to decide its fate (keep, sack, burn, return) this turn. Version 24.
    public int? fateFor;
    /// Who held it before it was taken, while its fate is undecided.
    public int? takenFrom;
    /// Turns this city has been under siege, and the realm besieging it. Version 24.
    public int? siege;
    public int? siegeBy;
}

/// A trade route: `path` is the tiles its caravans travel, origin to destination (empty in an older save until it is laid out).
public class Route { public int owner; public int from; public int to; public int toOwner; public int until; public List<int> path = new(); }
public class War { public int a; public int b; public int since; }
public class Truce { public int a; public int b; public int until; }
/// kind: gold | horses | iron | starmetal | crystal.
public class Bundle { public string kind = ""; public double n; }
/// A trade waiting for a person's answer. `terms`, when set (state version 23), is the whole deal from the deal table, and `give`
/// and `get` are only its first item each way, for older readers.
public class Deal { public int from; public int to; public Bundle give = new(); public Bundle get = new(); public int turn; public DealTerms? terms; }
/// What one side puts on the deal table: a lump of gold, gold each turn for `perTurns` turns, lots of strategic resources, and a pact.
public class DealSide { public double gold; public double perTurn; public JsMap<double> goods = new(); public bool pact; }
/// A deal from the deal table: what `from` gives (`give`) and what it gets (`get`), gold each turn running for `turns` turns.
public class DealTerms { public DealSide give = new(); public DealSide get = new(); public int turns = 10; }
/// Gold `from` pays `to` each turn under a deal of the deal table: the first payment when it is struck on turn `since`, then one as
/// each round turns while the turn is before `until` (so `until - since` payments in all). War between them ends it. Version 23.
public class Payment { public int from; public int to; public double gold; public int until; public int since; }
/// `by` has denounced `of` on `turn`: public, it stands while the turn is before `until`, and from DENOUNCE_CAUSE turns on it gives
/// `by` cause for war. Version 23.
public class Denouncement { public int by; public int of; public int turn; public int until; }
/// `from` keeps an envoy at `at`'s court since `turn`: `from` sees more of `at` (accessTier). War sends it home. Version 23.
public class Embassy { public int from; public int at; public int turn; }
/// An offer of peace (in `offers`) or of a pact or alliance (in `pactOffers`; `kind` names the alliance, null for a pact).
public class Offer { public int from; public int to; public int turn; public bool refused; public string? kind; }
/// An alliance: research, trade or military. It grows closer with time (allianceLevel) and ends with war between them.
public class Alliance { public int a; public int b; public string kind = ""; public int since; }
/// An emergency called on `target` for taking `victim`'s capital, until a turn; `cities` is what it held then.
public class Emergency { public int target; public int victim; public int until; public int cities; }
/// A pact of non-aggression between two realms, until a turn. Declaring war while it holds breaks it.
public class Pact { public int a; public int b; public int until; }
/// Something `holder` remembers `of` doing on `turn`: worth `n` to its opinion then, fading by 1 a turn.
/// kind: war | broke | faith | took | settled | trade | gift | ally | sway | blight.
public class Memory { public int holder; public int of; public string kind = ""; public double n; public int turn; }
/// A Flame wall: enemy soldiers of `owner` who step onto one of `tiles` are burned, through turn `until`.
public class Fire { public int owner; public List<int> tiles = new(); public int until; }

public class Player
{
    public int id;
    public string race = "";
    public bool ai;
    public string difficulty = "normal";
    public double gold;
    public double lore;
    /// The Circle of Power the realm has risen to (1 to 5).
    public int circle = 1;
    /// The realm's path of magic, chosen at the start (null: not yet, and its race's school stands in), and the second
    /// path it may take at the Third Circle.
    public string? school;
    public string? school2;
    /// The turn the realm last shaped land at will (a Working): once a turn.
    public int shapedOn;
    public double mana;
    public string? research;
    public List<string> path = new();
    public List<string> techs = new();
    /// Keys: horses, iron, starmetal, crystal.
    public JsMap<double> stock = new();
    /// Supply owed but not yet taken from each stock, in fifths of one (a unit draws 1 every 5 turns).
    public JsMap<double> owed = new();
    /// Stocks that are empty while income does not cover the draw: what needs them is ill-supplied.
    public List<string> @short = new();
    public SortedDictionary<int, int>? dealt;
    public bool alive;
    public double bonusFame;
    public List<int> explored = new();
    public int citiesFounded;
    public int foughtTurn;
    public List<FallenHero> fallen = new();
    public int casts;
    public double culture;
    /// Policy cards in the government's slots.
    public List<string> policies = new();
    /// Traditions completed, the one being followed (null when none), and those queued after it.
    public List<string> traditions = new();
    public string? tradition;
    public List<string> tradPath = new();
    /// Legacy cards earned by governments held long enough.
    public List<string> legacies = new();
    /// Techs and traditions boosted by a deed done (or by the race's own way in): each costs 40% less.
    public List<string> boosts = new();
    /// Realms this one has met (each is told once, when it happens).
    public List<int> metRealms = new();
    /// The turn each realm was first met, by its player id (for the first-contact notice and introduction).
    public JsMap<int> metOn = new();
    /// Realms this one has been introduced to (the first-contact introduction was shown), so each opens once, even when it
    /// could not open on the turn they were met.
    public List<int> greeted = new();
    /// The turn cards may be taken out for nothing: when a tradition was completed or the government changed.
    public int swapTurn = -1;
    public string? government;
    public int govTurn;
    /// A changed government: turmoil lasts through this turn. Null when calm.
    public int? turmoilUntil;
    /// Spells studied, in the order they were learned.
    public List<string> spells = new();
    /// The spell being studied. Null when none.
    public string? study;
    /// Study saved towards the current spell: mana income counts toward it each turn while a spell is being studied.
    public double studyPts;
    /// For spells with a cooldown: the first turn each may be cast again. Keyed by spell id.
    public JsMap<int> cooldown = new();
    /// This player's share of the dread they caused.
    public double taint;
    /// War weariness: grows each turn at war and with each soldier lost to another realm, fades in peace, and costs contentment.
    public double weariness;
    /// How each other player was last said to regard this one: -1 hostile, 0 neither, 1 friendly. Indexed by player id.
    public List<int> mood = new();
    /// Warcall: every unit fights at +5 through this turn.
    public int? warcallUntil;
    /// Foresight: rivals' production, study and hidden units are seen through this turn, and units defend at +3.
    public int? foresightUntil;
    /// Reveal: hidden and veiled units within 3 tiles of this tile are seen, through `revealUntil`.
    public int? revealAt, revealUntil;
    /// Scry: for each rival watched (by player id), the last turn its stocks, study and opinions are seen.
    public SortedDictionary<int, int>? scry;
}

/// A notice: `kind` is its notification type (Notices.cs), which the screen draws and opens by.
public class LogEntry { public int turn; public string text = ""; public int? x; public int? y; public int? player; public bool alert; public string? kind; }

/// The dark power. `dread` runs 0 to 100; `band` is how many of its thresholds (25, 50, 75, 100) are in force;
/// `losses` counts soldiers lost in wars between players toward the next point of dread;
/// `rose` is the turn the Citadel rose, `city` its id while it stands, `fallen` whether it has been thrown down.
public class Dark
{
    public double dread;
    public int band;
    public int losses;
    public int? rose;
    public int? city;
    public bool fallen;
    /// The dread band whose blight has already fallen.
    public int? blighted;
    /// No longer a rule: the Citadel rises when dread reaches 50, not on a fixed turn. Kept so older callers compile; never saved or read.
    [System.Text.Json.Serialization.JsonIgnore] public int arrives;
}

public class State
{
    public int version;
    public long seed;
    /// Generator cursor. Starts as the unsigned seed, then holds a signed 32-bit value, as in the TypeScript.
    public long rng;
    public string size = "";
    /// The kind of world: "continent" (one main landmass), "islands" (a large island for each player, open ocean between) or
    /// "truestart" (the one fixed known world, each people starting in its homeland).
    public string map = "continent";
    public int w;
    public int h;
    public int maxTurns;
    /// The age of the world as last announced (age(s) moves with the Circles).
    public int worldAge;
    public bool endless;
    public List<Tile> tiles = new();
    public List<Unit> units = new();
    public List<City> cities = new();
    public List<Player> players = new();
    public int current;
    public int turn;
    public int nextId;
    public bool over;
    public int? winner;
    public List<LogEntry> log = new();
    public string? tag;
    public Dark dark = new();
    public List<string> found = new();
    public List<War> wars = new();
    public List<Truce> truces = new();
    public List<Offer> offers = new();
    public List<Deal>? deals;
    public List<Route> routes = new();
    /// What players remember of each other: the dated entries that make up opinion.
    public List<Memory> memories = new();
    public List<Pact> pacts = new();
    public List<Alliance> alliances = new();
    public List<Emergency> emergencies = new();
    /// Pacts offered to a person and not yet answered (or refused, and remembered for 8 turns).
    public List<Offer> pactOffers = new();
    /// Flame walls burning on the map.
    public List<Fire> fires = new();
    /// Players feared as the leader, updated as each round begins.
    public List<int> feared = new();
    public string? victory;
    public List<string> warned = new();
    /// Denouncements in force, envoys kept at other courts and gold paid each turn under deals (all added with state version 23).
    public List<Denouncement> denounces = new();
    public List<Embassy> embassies = new();
    public List<Payment> payments = new();
}

public class PlayerConfig { public string race = ""; public bool ai; public string difficulty = "normal"; }
public class GameConfig
{
    public long seed;
    public string size = "";
    /// The kind of world: "continent" (one main landmass), "islands" (a large island for each player, open ocean between) or
    /// "truestart" (the one fixed known world, each people starting in its homeland).
    public string map = "continent";
    public List<PlayerConfig> players = new();
    public string? tag;
    public bool endless;
}

/// Every action as one class: `type` says which fields are in use.
/// Added with state version 8: study { spell }, giftGold { player, gold }, pact { player }, pactAnswer { player, accept }.
public class Act
{
    public string type = "";
    public int unit;
    public int x;
    public int y;
    public int target;
    public int city;
    public bool guard;
    public bool on;
    public string? spell;
    public string? job;
    public string? promo;
    public QueueItem? item;
    public bool front;
    public int index;
    public int from;
    public int to;
    public bool mana;
    public string? focus;
    public string? tech;
    public int player;
    public bool accept;
    public Bundle? give;
    public Bundle? get;
    public string? policy;
    public string? government;
    public string? tradition;
    /// giftGold: how much gold is sent.
    public int gold;
    /// propose: the deal from the deal table (state version 23; denounce and envoy need only `player`).
    public DealTerms? terms;
    /// fate: what becomes of a captured city (keep, sack, burn, return). Version 24.
    public string? fate;
}

/// Thrown where the TypeScript throws Error: an action that is not allowed.
public class GameError : Exception { public GameError(string message) : base(message) { } }

public static partial class Engine
{
    public const int NEUTRAL = -1;
    public const int STATE_VERSION = 26;
    public static readonly string[] AGES = { "Quiet Age", "Waking Age", "Kindled Age", "High Age", "Age of Ascension" };
}
