// Port of src/engine/types.ts. Field names match the TypeScript so saved matches and test traces line up.
namespace Meridian.Core;

public class Tile
{
    public string terrain = "";
    public bool hills;
    public string? feature;
    public bool river;
    public string? resource;
    public string? improvement;
    public bool road;
    public bool pillaged;
    /// Id of the city whose borders hold this tile.
    public int? city;
    public string? quarter;
    public bool ruin;
    public bool lair;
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
    public double xp;
    public List<string> promos = new();
    public int fortified;
    public bool asleep;
    public bool exploring;
    public bool guard;
    public bool resting;
    public double? healed;
    public int? charges;
    public bool drilled;
    /// "raider" or "thrall".
    public string? roams;
    public List<string>? items;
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
}

public class City
{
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
    public int hitTurn;
    public double? repaired;
    public bool struck;
    public double bestRanged;
    public bool dark;
    public int? blessedUntil;
    public int? seat;
    public List<string>? wonders;
    /// Loyalty, 0 to 100. Below 30 the city is restless; at 0 it breaks away (a capital never does).
    public double loyalty;
    public CityState? state;
}

public class Route { public int owner; public int from; public int to; public int toOwner; public int until; }
public class War { public int a; public int b; public int since; }
public class Truce { public int a; public int b; public int until; }
/// kind: gold | horses | iron | starmetal | crystal.
public class Bundle { public string kind = ""; public double n; }
public class Deal { public int from; public int to; public Bundle give = new(); public Bundle get = new(); public int turn; }
public class Offer { public int from; public int to; public int turn; public bool refused; }

public class Player
{
    public int id;
    public string race = "";
    public bool ai;
    public string difficulty = "normal";
    public double gold;
    public double lore;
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
    public List<string> policies = new();
    public string? government;
    public int govTurn;
    /// A changed government: turmoil lasts through this turn. Null when calm.
    public int? turmoilUntil;
}

public class LogEntry { public int turn; public string text = ""; public int? x; public int? y; public int? player; public bool alert; }

public class Dark { public int arrives; public int? city; public bool fallen; }

public class State
{
    public int version;
    public long seed;
    /// Generator cursor. Starts as the unsigned seed, then holds a signed 32-bit value, as in the TypeScript.
    public long rng;
    public string size = "";
    public int w;
    public int h;
    public int maxTurns;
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
    public string? victory;
    public List<string> warned = new();
}

public class PlayerConfig { public string race = ""; public bool ai; public string difficulty = "normal"; }
public class GameConfig
{
    public long seed;
    public string size = "";
    public List<PlayerConfig> players = new();
    public string? tag;
    public bool endless;
}

/// The TypeScript `Action` union as one class: `type` says which fields are in use.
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
}

/// Thrown where the TypeScript throws Error: an action that is not allowed.
public class GameError : Exception { public GameError(string message) : base(message) { } }

public static partial class Engine
{
    public const int NEUTRAL = -1;
    public const int STATE_VERSION = 7;
    public static readonly string[] AGES = { "Dawn", "Kingdoms", "Steel", "Lore", "Legends" };
}
