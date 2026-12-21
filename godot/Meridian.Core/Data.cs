// Port of src/engine/data.ts: the definition tables of the rules.
//
// Definition classes (fields and C# types). String unions are `string`. `Yields` = JsMap<double> with the keys
// food, production, gold, lore, culture, mana (a Partial<Yields> holds only the keys written; read with .Get(k, 0)).
//
// TechDef        id string, name string, tier int, requires List<string>, unlocks string
// ImprovementDef id string, name string, tech string, yields JsMap<double>, housing double?
// UnitDef        type string, name string, cls string, tier int, cost double, strength double, ranged double,
//                range int, move int, sight int, tech string?, needs JsMap<double>?, manaCost double?, upkeep double,
//                manaUpkeep double?, upgradesTo string?, attacks int?, flying bool, moveAndFire bool,
//                hidden string? ("always" | "forest"), forestBonus double?, defendBonus double?, killHeal double?,
//                wetHeal double?, freePillage bool, hero bool, aura double?, manaGift double?, cheapSpells bool,
//                delver bool, canPillage bool, note string?
// UnitOverride   (a race's Partial<UnitDef> & { name, note }) name string, note string, and every other UnitDef
//                field except type and tech as a nullable: cls string?, tier int?, cost double?, strength double?,
//                ranged double?, range int?, move int?, sight int?, needs JsMap<double>? (non-null, even empty,
//                replaces), manaCost double?, upkeep double?, manaUpkeep double?, upgradesTo string?, attacks int?,
//                flying bool?, moveAndFire bool?, hidden string?, forestBonus double?, defendBonus double?,
//                killHeal double?, wetHeal double?, freePillage bool?, hero bool?, aura double?, manaGift double?,
//                cheapSpells bool?, delver bool?, canPillage bool?
// PromoDef       id string, name string, desc string, attack double?, defend double?, vsRanged double?,
//                vsCity double?, vsWounded double?, vsUnits double?, move int?, range int?, sight int?, heal double?
//                + double? Num(string key): the numeric field of that name, null if absent or not numeric
// SpellDef       id string, name string, tech string, cost double, target string, desc string
// GovernmentDef  id string, name string, desc string
// PolicyDef      id string, name string, desc string
// WonderDef      id string, name string, cost double, tech string, yields JsMap<double>, desc string,
//                housing double?, coastal bool, mountain bool
// StateKindDef   name string, friend string, ally string
// QuarterDef     id string, name string, cost double, tech string, @base JsMap<double>, yieldKey string?,
//                adjacency string
// BuildingDef    id string, name string, cost double, tech string, quarter string?, after string?,
//                yields JsMap<double>?, housing double?, contentment double?, upkeep double, desc string,
//                needsRiver bool, needsMountain bool
// RaceBuilding   (a race's { replaces, name, desc } & Partial<BuildingDef>) replaces string, name string,
//                desc string, cost double?, tech string?, quarter string?, after string?, yields JsMap<double>?,
//                housing double?, contentment double?, upkeep double?, needsRiver bool?, needsMountain bool?
// RaceDef        id string, name string, adjective string, color string, ink string, free bool, rule string
//                (RaceRule), ruleText string, units JsMap<UnitOverride>, building RaceBuilding, cities List<string>
// MapSizeDef     w int, h int, players int, towns int, turns int, name string
//
// Tables: Record<...> tables are JsMap<T> in the TypeScript's key order; arrays are List<T>.
// TECH_COST is SortedDictionary<int, double> (tier -> cost).
namespace Meridian.Core;

public class TechDef
{
    public string id = "";
    public string name = "";
    public int tier;
    public List<string> requires = new();
    public string unlocks = "";
}

public class ImprovementDef
{
    public string id = "";
    public string name = "";
    public string tech = "";
    public JsMap<double> yields = new();
    public double? housing;
}

public class UnitDef
{
    /// A caster trained once a spell of this tier has been studied (of `spellSchool`, or any school), in place of a tech.
    public int? spellTier;
    public string? spellSchool;
    /// A race's special unit: only `onlyRace` trains it, and a realm may field at most SPECIAL_LIMIT at once.
    public bool special;
    public string? onlyRace;
    /// Strength on snow, tundra and glacier (and healing there); healing every turn wherever it stands.
    public double? coldBonus, regen;
    /// Its ranged blows also strike enemy units beside the target for this much.
    public double? splash;
    /// It sees hidden and veiled units within this many tiles.
    public int? seesHidden;
    /// Its blows stop the target healing next turn (withers); take the target's next moves (webs); set the tile alight (burns).
    public bool withers, webs, burns;
    /// Hills and forest do not slow it; it plants forest where it rests on open land at home; it grows with each kill.
    public bool nimble, plantsForest, killGrowth;
    /// A decoy: it cannot attack.
    public bool decoy;
    /// A flier that may strike a city but never take it.
    public bool noCapture;
    /// Strength added when it attacks a unit (not a city).
    public double? vsUnits;
    /// Heals the units of its owner beside it (and itself) by this much more each turn.
    public double? healsNear;
    /// A siege tower: it does not fight, and melee soldiers of its owner beside it strike a city past its walls.
    public bool siegeTower;
    public string type = "";
    public string name = "";
    public string cls = "";
    public int tier;
    public double cost;
    public double strength;
    public double ranged;
    public int range;
    public int move;
    public int sight;
    public string? tech;
    public JsMap<double>? needs;
    public double? manaCost;
    public double upkeep;
    public double? manaUpkeep;
    public string? upgradesTo;
    public int? attacks;
    // special traits used by unique units
    public bool flying;
    public bool moveAndFire;
    /// "always" or "forest".
    public string? hidden;
    public double? forestBonus;
    public double? defendBonus;
    public double? killHeal;
    public double? wetHeal;
    public bool freePillage;
    /// A hero: limited in number, returns after falling, carries artifacts, +4 strength per level.
    public bool hero;
    /// Hero: adjacent friendly soldiers fight at this much more strength.
    public double? aura;
    /// Hero: mana each turn.
    public double? manaGift;
    /// Hero: spells cost a quarter less.
    public bool cheapSpells;
    /// Hero: draws twice from a ruin.
    public bool delver;
    public bool canPillage;
    /// Defends at this much more on a tile beside water (the Nerethi's Reefguard).
    public double? shoreDefence;
    /// Attacks a city at this much more (the Rimeborn's Stonehurler).
    public double? cityBonus;
    /// When an enemy soldier dies beside it, a Risen rises there, once a turn (the Barrowed's Bonecaller).
    public bool raises;
    /// A ship: how many land units it can carry.
    public int capacity;
    public string? note;

    /// { ...this }
    public UnitDef Copy() => (UnitDef)MemberwiseClone();
}

/// A race's changes to a unit: Partial<UnitDef> & { name, note }. A null field leaves the base value.
public class UnitOverride
{
    public string name = "";
    public string note = "";
    public string? cls;
    public int? tier;
    public double? cost;
    public double? strength;
    public double? ranged;
    public int? range;
    public int? move;
    public int? sight;
    /// Not null (even when empty) replaces the base needs.
    public JsMap<double>? needs;
    public double? manaCost;
    public double? upkeep;
    public double? manaUpkeep;
    public string? upgradesTo;
    public int? attacks;
    public bool? flying;
    public bool? moveAndFire;
    public string? hidden;
    public double? forestBonus;
    public double? defendBonus;
    public double? killHeal;
    public double? wetHeal;
    public bool? freePillage;
    public bool? hero;
    public double? aura;
    public double? manaGift;
    public bool? cheapSpells;
    public bool? delver;
    public bool? canPillage;
    public double? shoreDefence;
    public double? cityBonus;
    public bool? raises;
    /// The tech that opens the unit, in place of the base unit's.
    public string? tech;
}

public class PromoDef
{
    public string id = "";
    /// Its level in the class's tree (1, 2, or 3 for the capstone), the level-1 promotion it follows (null at levels 1 and 3),
    /// and any rule of its own: moveAfter | breach | phalanx.
    public int tier = 1;
    public string? after;
    public string? special;
    public string name = "";
    public string desc = "";
    public double? attack;
    public double? defend;
    public double? vsRanged;
    public double? vsCity;
    public double? vsWounded;
    public double? vsUnits;
    public int? move;
    public int? range;
    public int? sight;
    public double? heal;

    /// def[key] for a numeric key: null if the field is absent or is not a number.
    public double? Num(string key) => key switch
    {
        "attack" => attack,
        "defend" => defend,
        "vsRanged" => vsRanged,
        "vsCity" => vsCity,
        "vsWounded" => vsWounded,
        "vsUnits" => vsUnits,
        "move" => move,
        "range" => range,
        "sight" => sight,
        "heal" => heal,
        _ => null,
    };
}

public class SpellDef
{
    public string id = "";
    public string name = "";
    /// The technology that opens this spell's tier to study.
    public string tech = "";
    /// Mana to cast.
    public double cost;
    /// ownUnit | enemyUnit | roamer | ownCity | rivalCity | rivalSeen | tile | ownTile | enemyTile | realm.
    public string target = "";
    public string desc = "";
    /// life | flame | sight | shadow.
    public string school = "";
    /// 1 to 4. The fifth spell of a school is its mastery, studied and cast as tier 4.
    public int tier;
    public bool mastery;
    /// Crystal to cast: 1 at tier 3, 2 at tier 4 and for a mastery.
    public int crystal;
    /// Dread added to the world, and taint to the caster, by each cast.
    public double dread;
    /// Turns before it may be cast again; 0 for none.
    public int cooldown;
}
public class SchoolDef { public string id = ""; public string name = ""; public string desc = ""; }
/// One of dread's thresholds: what it is called and what it does while in force.
public class DreadStep { public int at; public string name = ""; public string effect = ""; public string rises = ""; public string falls = ""; }

/// A government: its inherent bonus and cost, the policy-card slots it gives (martial, economic, civic, wild), its tier, and the
/// tradition that opens it (none for the Chiefdom every realm starts as).
public class GovernmentDef
{
    public string id = ""; public string name = ""; public string desc = ""; public string cost = "";
    public int tier = 1; public string? tradition;
    public int martial, economic, civic, wild;
}
/// A policy card: the slot it takes (martial, economic, civic, or wild for a government's legacy), what it does, and the tradition
/// that opens it (for a legacy card, the government whose legacy it is).
public class PolicyDef { public string id = ""; public string name = ""; public string desc = ""; public string slot = ""; public string? tradition; public string? legacyOf; }

public class WonderDef
{
    public string id = "";
    public string name = "";
    public double cost;
    public string tech = "";
    public JsMap<double> yields = new();
    public string desc = "";
    public double? housing;
    public bool coastal;
    public bool mountain;
    /// Needs an oasis in the city's borders.
    public bool oasis;
    /// Needs a volcano within 2 tiles.
    public bool volcano;
    /// The quarter it must stand beside, or null for a wonder that stands where its land allows. A city may hold any number of
    /// wonders, each on a tile of its own.
    public string? quarter;
    /// A landmark that must stand beside a river or a farm.
    public bool fields;
}

public class StateKindDef { public string name = ""; public string friend = ""; public string ally = ""; }

public class QuarterDef
{
    public string id = "";
    public string name = "";
    public double cost;
    public string tech = "";
    public JsMap<double> @base = new();
    public string? yieldKey;
    public string adjacency = "";
}

public class BuildingDef
{
    public string id = "";
    public string name = "";
    public double cost;
    public string tech = "";
    public string? quarter;
    public string? after;
    public JsMap<double>? yields;
    public double? housing;
    public double? contentment;
    public double upkeep;
    public string desc = "";
    public bool needsRiver;
    public bool needsMountain;

    /// { ...this }
    public BuildingDef Copy() => (BuildingDef)MemberwiseClone();
}

/// A race's unique building: { replaces, name, desc } & Partial<BuildingDef>. A null field leaves the base value.
public class RaceBuilding
{
    public string replaces = "";
    public string name = "";
    public string desc = "";
    public double? cost;
    public string? tech;
    public string? quarter;
    public string? after;
    public JsMap<double>? yields;
    public double? housing;
    public double? contentment;
    public double? upkeep;
    public bool? needsRiver;
    public bool? needsMountain;
}

public class RaceDef
{
    public string id = "";
    public string name = "";
    public string adjective = "";
    public string color = "";
    public string ink = "";
    public bool free;
    /// RaceRule: quarters | forest | mountains | restless | manaUpkeep | amphibious | hidden | flight | tidal | caravan | giants | undying.
    public string rule = "";
    public string ruleText = "";
    public JsMap<UnitOverride> units = new();
    public RaceBuilding building = new();
    public List<string> cities = new();
}

/// `dreadEvery`: dread rises by 1 on its own every this many turns. `ruinDread`: dread from each ruin plundered (bigger maps hold more ruins).
public class MapSizeDef { public int w; public int h; public int players; public int towns; public int turns; public string name = ""; public int dreadEvery = 4; public double ruinDread = 2; }

public static partial class Engine
{
    // Helpers for writing the tables (not in the TypeScript): an object literal of numbers, and Object.fromEntries.
    static JsMap<double> dataNums(params (string k, double v)[] kv)
    {
        var m = new JsMap<double>();
        foreach (var (k, v) in kv) m[k] = v;
        return m;
    }
    static JsMap<string> dataStrings(params (string k, string v)[] kv)
    {
        var m = new JsMap<string>();
        foreach (var (k, v) in kv) m[k] = v;
        return m;
    }
    static JsMap<T> dataById<T>(IEnumerable<T> items, Func<T, string> id)
    {
        var m = new JsMap<T>();
        foreach (var x in items) m[id(x)] = x;
        return m;
    }

    // ---------- techs ----------
    static TechDef t(string id, string name, int tier, string[] requires, string unlocks) =>
        new TechDef { id = id, name = name, tier = tier, requires = requires.ToList(), unlocks = unlocks };
    public static readonly List<TechDef> TECH_LIST = new()
    {
        t("farming", "Farming", 1, new string[] { }, "Farms"),
        t("herding", "Herding", 1, new string[] { }, "Pastures; reveals horses"),
        t("mining", "Mining", 1, new string[] { }, "Mines and quarries"),
        t("foraging", "Foraging", 1, new string[] { }, "Camps on game"),
        t("sailing", "Sailing", 1, new string[] { }, "Fishing boats; units may embark on coastal water"),
        t("runes", "Runes", 1, new string[] { }, "Academy quarter; Library"),
        t("woodcraft", "Woodcraft", 1, new string[] { }, "Lumber camps; clearing forest and marsh"),
        t("rites", "Rites", 1, new string[] { }, "Sanctum quarter; reveals crystal; crystal wells; spell study, tiers 1 and 2"),
        t("wheel", "The Wheel", 1, new string[] { }, "Roads"),
        t("bronze", "Bronze", 2, new[] { "mining" }, "Spearman; Forge quarter; reveals iron"),
        t("archery", "Archery", 2, new[] { "foraging" }, "Archer"),
        t("masonry", "Masonry", 2, new[] { "mining" }, "Walls"),
        t("trade", "Trade", 2, new[] { "farming" }, "Market quarter; plantations"),
        t("riding", "Riding", 2, new[] { "herding" }, "Horseman"),
        t("storytelling", "Storytelling", 2, new[] { "runes" }, "Plaza quarter; Monument"),
        t("shipbuilding", "Shipbuilding", 2, new[] { "sailing" }, "Harbour quarter; Galley; Trireme"),
        t("irrigation", "Irrigation", 2, new[] { "farming" }, "Granary; Watermill"),
        t("carpentry", "Carpentry", 2, new[] { "woodcraft" }, "Battering Ram"),
        t("mathematics", "Mathematics", 2, new[] { "runes" }, "Ballista"),
        t("herbalism", "Herbalism", 2, new[] { "foraging" }, "Apothecary"),
        t("coinage", "Coinage", 2, new[] { "mining" }, "Mint"),
        t("ironworking", "Iron Working", 3, new[] { "bronze" }, "Swordsman"),
        t("engineering", "Engineering", 3, new[] { "masonry" }, "Catapult; Siege Tower; Aqueduct; lumber camps by rivers +1 production"),
        t("guilds", "Guilds", 3, new[] { "trade" }, "Bazaar; Workshop"),
        t("scholarship", "Scholarship", 3, new[] { "runes" }, "College; Hall of Records"),
        t("enchanting", "Enchanting", 3, new[] { "rites" }, "Shrine; tier 3 spells"),
        t("drill", "Drill", 3, new[] { "bronze" }, "Garrison quarter; Barracks"),
        t("cartography", "Cartography", 3, new[] { "shipbuilding" }, "Ships cross the ocean; Lighthouse"),
        t("brewing", "Brewing", 3, new[] { "irrigation" }, "Tavern"),
        t("stirrups", "Stirrups", 3, new[] { "riding" }, "Outrider"),
        t("barding", "Barding", 3, new[] { "riding", "bronze" }, "Cataphract"),
        t("horsearchery", "Horse Archery", 3, new[] { "riding", "archery" }, "Horse Archer"),
        t("searaiding", "Sea Raiding", 3, new[] { "shipbuilding" }, "Longship"),
        t("steel", "Steel", 4, new[] { "ironworking", "riding" }, "Knight; Armoury"),
        t("siegecraft", "Siegecraft", 4, new[] { "engineering" }, "Trebuchet"),
        t("crossbows", "Crossbows", 4, new[] { "archery", "engineering" }, "Crossbowman; Ranger; Scorpion"),
        t("banking", "Banking", 4, new[] { "guilds" }, "Counting house"),
        t("academies", "Academies", 4, new[] { "scholarship" }, "+2 lore from every College; Sky Spire"),
        t("starmetal", "Starmetal", 4, new[] { "ironworking" }, "Reveals starmetal; +1 production in every city with a Forge quarter"),
        t("navigation", "Navigation", 4, new[] { "cartography" }, "Warship"),
        t("theatre", "Theatre", 4, new[] { "storytelling", "brewing" }, "Theatre"),
        t("astronomy", "Astronomy", 4, new[] { "scholarship", "cartography" }, "Observatory"),
        t("bastions", "Bastions", 4, new[] { "engineering" }, "Walls +50 health; cities strike 3 tiles away"),
        t("aeries", "Aeries", 4, new[] { "stirrups", "astronomy" }, "Your race's flier"),
        t("plate", "Plate", 5, new[] { "steel", "starmetal" }, "Champion"),
        t("arcana", "Arcana", 5, new[] { "academies", "enchanting" }, "Spire; tier 4 spells and masteries"),
        t("foundries", "Foundries", 5, new[] { "steel", "banking" }, "Foundry"),
        t("greathalls", "Great Halls", 5, new[] { "theatre" }, "Great hall"),
        t("ballistics", "Ballistics", 5, new[] { "siegecraft" }, "Stronger city strikes"),
        t("admiralty", "Admiralty", 5, new[] { "navigation" }, "Shipyard; Man-of-war"),
        t("tactics", "Tactics", 5, new[] { "drill", "steel" }, "Pikeman"),
        t("loreofages", "Lore of Ages", 5, new[] { "academies" }, "+10% lore; the Great Work"),
        t("chivalry", "Chivalry", 5, new[] { "steel", "barding" }, "Paladin"),
        t("thunderpowder", "Thunderpowder", 5, new[] { "siegecraft", "starmetal" }, "Bombard"),
        t("deephulls", "Deep Hulls", 5, new[] { "searaiding", "navigation" }, "Ironprow"),
        t("logistics", "Logistics", 5, new[] { "tactics" }, "+1 move inside your own borders"),
    };
    public static readonly JsMap<TechDef> TECHS = dataById(TECH_LIST, x => x.id);
    public static readonly SortedDictionary<int, double> TECH_COST = new() { [1] = 25, [2] = 60, [3] = 120, [4] = 200, [5] = 300 };

    // ---------- terrain, resources, improvements ----------
    public static JsMap<double> zeroYields() => dataNums(("food", 0), ("production", 0), ("gold", 0), ("lore", 0), ("culture", 0), ("mana", 0));

    public static readonly JsMap<string> RESOURCE_KIND = dataStrings(
        ("grain", "bonus"), ("game", "bonus"), ("fish", "bonus"), ("stone", "bonus"),
        ("gems", "luxury"), ("silk", "luxury"), ("wine", "luxury"), ("spice", "luxury"), ("pearls", "luxury"), ("incense", "luxury"),
        ("horses", "strategic"), ("iron", "strategic"), ("starmetal", "strategic"), ("crystal", "strategic"));
    public static readonly JsMap<string> RESOURCE_NAME = dataStrings(
        ("grain", "Grain"), ("game", "Game"), ("fish", "Fish"), ("stone", "Stone"), ("gems", "Gems"), ("silk", "Silk"), ("wine", "Wine"), ("spice", "Spice"),
        ("pearls", "Pearls"), ("incense", "Incense"), ("horses", "Horses"), ("iron", "Iron"), ("starmetal", "Starmetal"), ("crystal", "Crystal"));
    /// Tech needed before a resource can be seen and used.
    public static readonly JsMap<string> RESOURCE_REVEAL = dataStrings(("horses", "herding"), ("iron", "bronze"), ("starmetal", "starmetal"), ("crystal", "rites"));
    public static readonly List<string> STRATEGICS = new() { "horses", "iron", "starmetal", "crystal" };
    public const double STOCK_CAP = 20;
    /// A unit (or Foundry) that needs a resource draws 1 of it every this many turns.
    public const int SUPPLY_EVERY = 5;
    /// Strength lost, in percent, by a unit whose resource has run out.
    public const double ILL_SUPPLIED = 25;

    public static readonly JsMap<ImprovementDef> IMPROVEMENTS = dataById(new ImprovementDef[]
    {
        new() { id = "farm", name = "Farm", tech = "farming", yields = dataNums(("food", 1)), housing = 0.5 },
        new() { id = "mine", name = "Mine", tech = "mining", yields = dataNums(("production", 1)) },
        new() { id = "lumbercamp", name = "Lumber camp", tech = "woodcraft", yields = dataNums(("production", 1)) },
        new() { id = "pasture", name = "Pasture", tech = "herding", yields = dataNums(("production", 1)), housing = 0.5 },
        new() { id = "camp", name = "Camp", tech = "foraging", yields = dataNums(("food", 1), ("gold", 1)) },
        new() { id = "quarry", name = "Quarry", tech = "mining", yields = dataNums(("production", 1), ("gold", 1)) },
        new() { id = "plantation", name = "Plantation", tech = "trade", yields = dataNums(("gold", 2)) },
        new() { id = "boats", name = "Fishing boats", tech = "sailing", yields = dataNums(("food", 1)), housing = 0.5 },
        new() { id = "well", name = "Crystal well", tech = "rites", yields = dataNums(("mana", 2)) },
    }, x => x.id);
    /// The improvement that works a resource.
    public static readonly JsMap<string> RESOURCE_IMPROVEMENT = dataStrings(
        ("grain", "farm"), ("game", "camp"), ("fish", "boats"), ("stone", "quarry"), ("gems", "mine"), ("silk", "plantation"), ("wine", "plantation"),
        ("spice", "plantation"), ("pearls", "boats"), ("incense", "plantation"), ("horses", "pasture"), ("iron", "mine"), ("starmetal", "mine"), ("crystal", "well"));

    // ---------- units ----------
    static UnitDef u(string type, string name, string cls, int tier, double cost, double strength, double ranged, int range,
        int move, string? tech, Action<UnitDef>? extra = null)
    {
        var d = new UnitDef
        {
            type = type, name = name, cls = cls, tier = tier, cost = cost, strength = strength, ranged = ranged, range = range, move = move,
            sight = cls == "scout" ? 3 : 2, tech = tech, upkeep = cls == "civilian" ? 0 : tier,
        };
        extra?.Invoke(d);
        return d;
    }
    public static readonly JsMap<UnitDef> UNITS = dataById(new UnitDef[]
    {
        u("warrior", "Warrior", "melee", 1, 40, 20, 0, 0, 2, null, d => { d.upgradesTo = "swordsman"; }),
        u("swordsman", "Swordsman", "melee", 2, 90, 36, 0, 0, 2, "ironworking", d => { d.needs = dataNums(("iron", 5)); d.upgradesTo = "champion"; }),
        u("champion", "Champion", "melee", 3, 160, 55, 0, 0, 2, "plate", d => { d.needs = dataNums(("starmetal", 5)); }),
        u("spearman", "Spearman", "anticav", 1, 45, 25, 0, 0, 2, "bronze", d => { d.upgradesTo = "pikeman"; }),
        u("pikeman", "Pikeman", "anticav", 2, 100, 45, 0, 0, 2, "tactics"),
        u("archer", "Archer", "ranged", 1, 45, 15, 25, 2, 2, "archery", d => { d.upgradesTo = "crossbowman"; }),
        u("crossbowman", "Crossbowman", "ranged", 2, 95, 25, 40, 2, 2, "crossbows"),
        // light cavalry: quick and cheap, for flanks and raids
        u("horseman", "Horseman", "cavalry", 1, 60, 34, 0, 0, 4, "riding", d => { d.needs = dataNums(("horses", 5)); d.upgradesTo = "outrider"; }),
        u("outrider", "Outrider", "cavalry", 2, 90, 42, 0, 0, 5, "stirrups", d => { d.needs = dataNums(("horses", 5)); d.freePillage = true; d.note = "Light cavalry: 5 moves; pillages without stopping"; }),
        u("horsearcher", "Horse Archer", "cavalry", 2, 95, 25, 36, 1, 4, "horsearchery", d => { d.needs = dataNums(("horses", 5)); d.note = "Ranged cavalry: shoots from the saddle"; }),
        // heavy cavalry: slower, and it hits hard
        u("cataphract", "Cataphract", "cavalry", 2, 100, 46, 0, 0, 3, "barding", d => { d.needs = dataNums(("horses", 5)); d.upgradesTo = "knight"; d.note = "Heavy cavalry: 3 moves, hits hard"; }),
        u("knight", "Knight", "cavalry", 2, 110, 50, 0, 0, 4, "steel", d => { d.needs = dataNums(("horses", 5), ("iron", 5)); d.upgradesTo = "paladin"; }),
        u("paladin", "Paladin", "cavalry", 3, 170, 62, 0, 0, 4, "chivalry", d => { d.needs = dataNums(("horses", 5), ("iron", 5)); d.healsNear = 10; d.note = "Heavy cavalry; your units beside it heal 10 more a turn"; }),
        u("batteringram", "Battering Ram", "siege", 1, 50, 26, 0, 0, 2, "carpentry", d => { d.cityBonus = 15; d.note = "Melee siege: +15 against cities, and walls take its full blow"; }),
        u("siegetower", "Siege Tower", "siege", 1, 80, 20, 0, 0, 2, "engineering", d => { d.siegeTower = true; d.note = "Does not fight: your melee soldiers beside it strike a city past its walls"; }),
        u("catapult", "Catapult", "siege", 1, 70, 20, 35, 2, 2, "engineering", d => { d.upgradesTo = "trebuchet"; }),
        u("trebuchet", "Trebuchet", "siege", 2, 120, 30, 50, 2, 2, "siegecraft", d => { d.upgradesTo = "bombard"; }),
        u("bombard", "Bombard", "siege", 3, 180, 35, 70, 2, 2, "thunderpowder", d => { d.needs = dataNums(("iron", 5)); }),
        u("ballista", "Ballista", "siege", 1, 65, 15, 32, 2, 2, "mathematics", d => { d.vsUnits = 10; d.upgradesTo = "scorpion"; d.note = "Field siege: +10 against units"; }),
        u("scorpion", "Scorpion", "siege", 2, 110, 22, 48, 2, 2, "crossbows", d => { d.vsUnits = 10; d.note = "Field siege: +10 against units"; }),
        u("scout", "Scout", "scout", 1, 30, 10, 0, 0, 3, null, d => { d.upgradesTo = "ranger"; }),
        u("ranger", "Ranger", "scout", 2, 70, 20, 20, 2, 3, "crossbows"),
        // the casters of the four schools, each opened by its school's tier 2 spell (the greater form by tier 4), and the
        // Archmage of any school at tier 3
        u("cleric", "Cleric", "arcane", 1, 60, 18, 20, 1, 2, null, d => { d.spellTier = 2; d.spellSchool = "life"; d.manaCost = 25; d.upkeep = 0; d.manaUpkeep = 2; d.healsNear = 15; d.upgradesTo = "highpriest"; d.note = "Life caster: your units beside it heal 15 more a turn"; }),
        u("highpriest", "High Priest", "arcane", 2, 110, 24, 30, 1, 2, null, d => { d.spellTier = 4; d.spellSchool = "life"; d.manaCost = 50; d.upkeep = 0; d.manaUpkeep = 3; d.healsNear = 25; d.note = "Life caster: your units beside it heal 25 more a turn"; }),
        u("mage", "Battlemage", "arcane", 1, 60, 15, 35, 2, 2, null, d => { d.spellTier = 2; d.spellSchool = "flame"; d.manaCost = 30; d.upkeep = 0; d.manaUpkeep = 2; d.upgradesTo = "pyromancer"; d.note = "Flame caster"; }),
        u("pyromancer", "Pyromancer", "arcane", 2, 120, 20, 58, 2, 2, null, d => { d.spellTier = 4; d.spellSchool = "flame"; d.manaCost = 60; d.upkeep = 0; d.manaUpkeep = 3; d.splash = 10; d.note = "Flame caster: its blasts burn enemies beside the target for 10"; }),
        u("seer", "Seer", "arcane", 1, 55, 14, 24, 2, 2, null, d => { d.spellTier = 2; d.spellSchool = "sight"; d.manaCost = 25; d.upkeep = 0; d.manaUpkeep = 2; d.sight = 4; d.seesHidden = 2; d.upgradesTo = "oracle"; d.note = "Sight caster: sees far, and hidden units within 2 tiles"; }),
        u("oracle", "Oracle", "arcane", 2, 100, 18, 36, 2, 2, null, d => { d.spellTier = 4; d.spellSchool = "sight"; d.manaCost = 50; d.upkeep = 0; d.manaUpkeep = 3; d.sight = 5; d.seesHidden = 3; d.note = "Sight caster: sees far, and hidden units within 3 tiles"; }),
        u("warlock", "Warlock", "arcane", 1, 60, 15, 34, 2, 2, null, d => { d.spellTier = 2; d.spellSchool = "shadow"; d.manaCost = 30; d.upkeep = 0; d.manaUpkeep = 2; d.withers = true; d.upgradesTo = "necromancer"; d.note = "Shadow caster: what it strikes cannot heal next turn"; }),
        u("necromancer", "Necromancer", "arcane", 2, 120, 20, 52, 2, 2, null, d => { d.spellTier = 4; d.spellSchool = "shadow"; d.manaCost = 60; d.upkeep = 0; d.manaUpkeep = 3; d.withers = true; d.raises = true; d.note = "Shadow caster: what it strikes cannot heal; a foe slain beside it rises for you"; }),
        u("archmage", "Archmage", "arcane", 2, 120, 20, 55, 2, 2, null, d => { d.spellTier = 3; d.manaCost = 60; d.upkeep = 0; d.manaUpkeep = 3; d.note = "Caster of any school"; }),
        u("mirage", "Mirage", "melee", 1, 0, 20, 0, 0, 2, null, d => { d.decoy = true; d.upkeep = 0; d.onlyRace = "-"; d.note = "A false soldier conjured by Mirage: it cannot attack, and fades"; }),
        // the races' specials
        u("warbear", "Warbear", "melee", 2, 130, 52, 0, 0, 2, "barding", d => { d.special = true; d.onlyRace = "rimeborn"; d.coldBonus = 5; d.note = "An armoured polar bear: +5 and heals 10 more on snow, tundra and glacier"; }),
        u("bannerguard", "Banner Guard", "melee", 2, 110, 40, 0, 0, 2, "drill", d => { d.special = true; d.onlyRace = "humans"; d.aura = 2; d.note = "Soldiers beside it fight at +2"; }),
        u("treant", "Treant", "melee", 2, 120, 46, 0, 0, 1, "herbalism", d => { d.special = true; d.onlyRace = "elves"; d.defendBonus = 8; d.forestBonus = 5; d.plantsForest = true; d.note = "+8 defending, +5 in forest; plants forest where it rests on open land at home"; }),
        u("runegolem", "Rune Golem", "melee", 2, 130, 46, 0, 0, 2, "engineering", d => { d.special = true; d.onlyRace = "dwarves"; d.upkeep = 0; d.cityBonus = 10; d.note = "No upkeep; +10 against cities"; }),
        u("wartroll", "War Troll", "melee", 2, 120, 46, 0, 0, 2, "ironworking", d => { d.special = true; d.onlyRace = "orcs"; d.regen = 20; d.note = "Heals 20 more a turn, wherever it stands"; }),
        u("cavespider", "Cave Spider", "melee", 2, 100, 36, 0, 0, 3, "drill", d => { d.special = true; d.onlyRace = "darkelves"; d.hidden = "rough"; d.webs = true; d.note = "Hidden in forest and hills; what it bites loses its next moves"; }),
        u("boghydra", "Bog Hydra", "melee", 2, 120, 38, 0, 0, 2, "drill", d => { d.special = true; d.onlyRace = "lizardfolk"; d.attacks = 2; d.wetHeal = 10; d.note = "Attacks twice a turn; heals 10 more in marsh and on the coast"; }),
        u("badgerriders", "Badger Riders", "cavalry", 2, 90, 36, 0, 0, 4, "stirrups", d => { d.special = true; d.onlyRace = "halflings"; d.hidden = "forest"; d.nimble = true; d.note = "Hidden in forest; hills and forest do not slow them"; }),
        u("emberwyrmling", "Ember Wyrmling", "ranged", 2, 110, 22, 40, 2, 3, "engineering", d => { d.special = true; d.onlyRace = "drakkull"; d.burns = true; d.note = "Breathes fire: the tile it strikes burns for 2 turns"; }),
        u("tideserpent", "Tide Serpent", "naval", 2, 120, 60, 0, 0, 5, "searaiding", d => { d.special = true; d.onlyRace = "seaelves"; d.wetHeal = 15; d.note = "The strongest melee at sea; heals 15 more at sea"; }),
        u("djinn", "Djinn", "arcane", 2, 110, 30, 42, 2, 3, "mathematics", d => { d.special = true; d.onlyRace = "ashari"; d.flying = true; d.hidden = "desert"; d.upkeep = 0; d.manaCost = 40; d.manaUpkeep = 3; d.note = "Crosses any land; unseen in the desert; mana upkeep"; }),
        u("bonecolossus", "Bone Colossus", "melee", 2, 120, 44, 0, 0, 2, "engineering", d => { d.special = true; d.onlyRace = "barrowed"; d.killGrowth = true; d.note = "+2 strength for each foe it has slain, up to +10"; }),
        // melee ships board and ram; ranged ships shoot
        u("galley", "Galley", "naval", 1, 50, 30, 0, 0, 4, "shipbuilding", d => { d.upgradesTo = "longship"; d.capacity = 2; d.note = "Melee ship: attacks and takes coastal cities"; }),
        u("longship", "Longship", "naval", 2, 85, 42, 0, 0, 5, "searaiding", d => { d.upgradesTo = "ironprow"; d.capacity = 3; d.canPillage = true; d.note = "Melee ship: carries 3, raids the coast, takes coastal cities"; }),
        u("ironprow", "Ironprow", "naval", 3, 150, 62, 0, 0, 5, "deephulls", d => { d.capacity = 3; d.note = "Melee ship: rams, takes coastal cities"; }),
        u("trireme", "Trireme", "naval", 1, 55, 20, 28, 1, 4, "shipbuilding", d => { d.upgradesTo = "warship"; d.capacity = 1; d.note = "Ranged ship"; }),
        u("warship", "Warship", "naval", 2, 100, 40, 45, 2, 4, "navigation", d => { d.upgradesTo = "manofwar"; d.capacity = 3; }),
        u("manofwar", "Man-of-war", "naval", 3, 160, 55, 60, 2, 5, "admiralty", d => { d.capacity = 4; }),
        u("settler", "Settler", "civilian", 1, 70, 0, 0, 0, 2, null),
        u("builder", "Builder", "civilian", 1, 50, 0, 0, 0, 2, null),
        u("drakerider", "Drake Rider", "cavalry", 2, 95, 45, 0, 0, 4, "riding", d => { d.manaCost = 30; d.upkeep = 0; d.manaUpkeep = 3; d.flying = true; d.note = "Flies over any terrain (on an island world, not the open ocean)"; }),
        // each race's flier (named and shaped by the race): crosses any land, cannot take a city
        u("skyrider", "Skyrider", "cavalry", 3, 130, 48, 0, 0, 5, "aeries", d => { d.flying = true; d.noCapture = true; d.note = "Flier: crosses any land; cannot take cities"; }),
        u("warlord", "Warlord", "melee", 2, 90, 30, 0, 0, 2, null, d => { d.hero = true; d.aura = 3; d.upkeep = 1; d.note = "Hero. Soldiers beside the Warlord fight at +3"; }),
        u("pathfinder", "Pathfinder", "ranged", 2, 90, 20, 26, 2, 3, null, d => { d.hero = true; d.delver = true; d.sight = 3; d.upkeep = 1; d.note = "Hero. Draws twice from every ruin"; }),
        u("sage", "Sage", "arcane", 2, 90, 16, 28, 2, 2, null, d => { d.hero = true; d.manaGift = 2; d.cheapSpells = true; d.upkeep = 1; d.note = "Hero. +2 mana a turn; spells cost a quarter less"; }),
    }, x => x.type);
    public static readonly List<string> HERO_TYPES = new() { "warlord", "pathfinder", "sage" };
    public const double HERO_LEVEL_STRENGTH = 4;
    public const int HERO_RETURN_TURNS = 8;
    public const int MAX_ITEMS = 2;

    /// Artifacts: one of each in the world, found in ruins by heroes. Effects use the same keys as promotions.
    public static readonly List<PromoDef> ARTIFACTS = new()
    {
        new() { id = "dawnblade", name = "Dawnblade", desc = "+6 when attacking", attack = 6 },
        new() { id = "thornmail", name = "Thornmail", desc = "+6 when defending", defend = 6 },
        new() { id = "wayboots", name = "Wayfarer boots", desc = "+1 move", move = 1 },
        new() { id = "seerlens", name = "Seer’s lens", desc = "+2 sight", sight = 2 },
        new() { id = "valehorn", name = "Horn of the Vale", desc = "Heals 10 more each turn", heal = 10 },
        new() { id = "longsigil", name = "Longarm sigil", desc = "+1 range", range = 1 },
        new() { id = "embercrown", name = "Ember crown", desc = "+8 against cities", vsCity = 8 },
        new() { id = "mistcloak", name = "Mistcloak", desc = "+8 defending against ranged attacks", vsRanged = 8 },
    };
    public static readonly JsMap<PromoDef> ARTIFACT_BY_ID = dataById(ARTIFACTS, a => a.id);

    /// The technology that opens each tier to study.
    public static readonly SortedDictionary<int, string> TIER_TECH = new() { [1] = "rites", [2] = "rites", [3] = "enchanting", [4] = "arcana" };
    /// Study needed for a spell, by tier.
    public static readonly SortedDictionary<int, double> STUDY_COST = new() { [1] = 20, [2] = 50, [3] = 110, [4] = 200 };
    static SpellDef sp(string id, string name, string school, int tier, double cost, string target, string desc, Action<SpellDef>? extra = null)
    {
        var d = new SpellDef { id = id, name = name, school = school, tier = tier, cost = cost, crystal = tier == 3 ? 1 : tier == 4 ? 2 : 0, target = target, desc = desc, tech = TIER_TECH[tier] };
        extra?.Invoke(d);
        return d;
    }
    /// Each school's spells in the order they are studied: every spell needs the one before it.
    public static readonly List<SpellDef> SPELLS = new()
    {
        sp("mend", "Mend", "life", 1, 15, "ownUnit", "Heal one of your units by 40"),
        sp("harvest", "Harvest blessing", "life", 2, 30, "ownCity", "+50% food in a city for 8 turns"),
        sp("bless", "Bless", "life", 2, 25, "ownUnit", "One of your units fights at +5 and heals 15, for 3 turns"),
        sp("purify", "Purify", "life", 3, 35, "ownCity", "Lifts a blight from one of your cities"),
        sp("regrowth", "Regrowth", "life", 3, 35, "ownTile", "Mend a pillaged improvement on your land, or raise a forest on bare ground; +1 food there for 10 turns"),
        sp("sanctuary", "Sanctuary", "life", 4, 50, "ownCity", "For 8 turns a city cannot lose loyalty and heals your units in and beside it by 20 a turn"),
        sp("hallow", "Hallow", "life", 4, 60, "realm", "Dread falls by 10 and your taint by 15", d => { d.mastery = true; d.cooldown = 20; }),
        sp("firebolt", "Firebolt", "flame", 1, 25, "enemyUnit", "30 damage to an enemy unit outside a city"),
        sp("haste", "Haste", "flame", 2, 20, "ownUnit", "+2 moves for one of your units this turn"),
        sp("kindle", "Kindle the Forge", "flame", 2, 30, "ownCity", "+50% production in a city for 5 turns"),
        sp("fireball", "Fireball", "flame", 3, 40, "tile", "25 damage to enemy units on a tile and 10 to those beside it"),
        sp("flamewall", "Flame wall", "flame", 3, 35, "tile", "A line of 3 tiles burns for 5 turns: enemy soldiers who step onto it take 20"),
        sp("meteor", "Meteor", "flame", 4, 60, "tile", "40 damage to enemy units on a tile and 15 to those beside it; an enemy city there loses as much from its defences"),
        sp("warcall", "Warcall", "flame", 4, 70, "realm", "All your units fight at +5 strength for 3 turns", d => { d.mastery = true; d.cooldown = 10; }),
        sp("farsight", "Farsight", "sight", 1, 10, "tile", "Map everything within 4 tiles of a spot"),
        sp("veil", "Veil", "sight", 2, 20, "tile", "Your units within 2 tiles of a spot go unseen for 3 turns, except from the next tile"),
        sp("reveal", "Reveal", "sight", 2, 15, "tile", "Hidden and veiled units within 3 tiles of a spot are seen for 2 turns"),
        sp("mirage", "Mirage", "sight", 3, 30, "ownTile", "A false soldier appears on your land and draws the enemy’s blows, for 3 turns"),
        sp("scry", "Scry", "sight", 3, 30, "rivalSeen", "Choose a rival city you have found: for 10 turns you see that realm’s stocks, study and opinions"),
        sp("sway", "Sway", "sight", 4, 50, "rivalCity", "A rival city in reach loses 15 loyalty", d => { d.cooldown = 5; }),
        sp("foresight", "Foresight", "sight", 4, 60, "realm", "For 10 turns you see what every rival is building and studying and every hidden unit, and your units defend at +3", d => { d.mastery = true; d.cooldown = 10; }),
        sp("wither", "Wither", "shadow", 1, 15, "enemyTile", "Ruin an improvement on an enemy’s land; +1 dread", d => { d.dread = 1; }),
        sp("banish", "Banish", "shadow", 2, 35, "roamer", "Destroy a raider or thrall outright"),
        sp("curse", "Curse", "shadow", 2, 25, "enemyUnit", "An enemy unit fights at −7 for 3 turns"),
        sp("drain", "Drain", "shadow", 3, 35, "enemyUnit", "20 damage to an enemy unit; your unit beside it heals as much"),
        sp("raisethrall", "Raise thrall", "shadow", 3, 40, "tile", "A thrall rises on open ground and fights for you for 10 turns; +3 dread", d => { d.dread = 3; }),
        sp("blight", "Blight", "shadow", 4, 50, "rivalCity", "A rival city in reach loses half its food for 6 turns (the Barrowed are never blighted); +5 dread", d => { d.dread = 5; }),
        sp("dominion", "Dominion", "shadow", 4, 80, "tile", "Up to 3 thralls within 3 tiles of a spot fight for you for 5 turns, then crumble; +8 dread", d => { d.mastery = true; d.dread = 8; d.cooldown = 15; }),
    };
    public static readonly JsMap<SpellDef> SPELL_BY_ID = dataById(SPELLS, x => x.id);
    public static readonly List<SchoolDef> SCHOOLS = new()
    {
        new() { id = "life", name = "Life", desc = "Healing, harvest and the keeping of what is yours" },
        new() { id = "flame", name = "Flame", desc = "Fire and speed for the field of battle" },
        new() { id = "sight", name = "Sight", desc = "Seeing far, going unseen, and turning minds" },
        new() { id = "shadow", name = "Shadow", desc = "Ruin and thralls, paid for in dread" },
    };
    public static readonly JsMap<SchoolDef> SCHOOL_BY_ID = dataById(SCHOOLS, x => x.id);
    /// The school each race studies at a quarter less.
    public static readonly JsMap<string> AFFINITY = dataStrings(("elves", "life"), ("lizardfolk", "life"), ("drakkull", "flame"), ("dwarves", "flame"), ("orcs", "flame"), ("humans", "sight"), ("halflings", "sight"), ("darkelves", "shadow"), ("seaelves", "sight"), ("ashari", "shadow"), ("rimeborn", "life"), ("barrowed", "shadow"));
    public const double AFFINITY_CUT = 25;
    /// Magocracy: its spells add half again as much dread.
    public const double MAGOCRACY_DREAD = 1.5;

    // ---------- biomes ----------
    /// A naval unit on a reef defends at this much more.
    public const double REEF_DEFENCE = 5;
    /// Health a soldier loses for ending its turn in jungle outside its own borders.
    public const double JUNGLE_FEVER = 5;
    /// Each volcano erupts with a chance of 1 in this many each round.
    public const double ERUPTION_ODDS = 60;
    public const double ERUPTION_DAMAGE = 30;
    /// Each this many turns, a city of the most tainted player (with at least TAINT_BLIGHT_MIN taint) is blighted.
    public const int TAINT_BLIGHT_EVERY = 15;
    /// Cities this close to the Citadel are blighted as it rises.
    public const int CITADEL_BLIGHT_REACH = 5;
    /// The Ardeni: housing each quarter gives, and the food surplus a city needs before the computer raises another quarter.
    public const double ARDENI_QUARTER_HOUSING = 1, ARDENI_QUARTER_FOOD = 2;
    /// The Gorrakh's spoils of battle (lore and culture for each foe slain) and the Drakkull's dragon hoard (gold in each city near a mountain).
    /// The Nyxari pay their upkeep in mana, at this share of the gold it would have cost.
    public const double NYXARI_UPKEEP = 0.85;
    /// The Rimeborn capital's fur trade, in gold.
    public const double RIME_FUR_GOLD = 3;
    public const double SYLVAN_CAMP_GOLD = 1;
    public const double SPOILS_SHARE = 0.35, SPOILS_MIN = 5, DRAGON_HOARD_GOLD = 1;
    public const double TAINT_BLIGHT_MIN = 10;
    /// What marsh and tundra give the Barrowed, on top of their yield.
    public const double BARROW_MOOR_PRODUCTION = 1;

    // ---------- dread ----------
    public const double DREAD_MAX = 100;
    public const double DREAD_CAPTURE = 3;
    /// Soldiers lost in wars between players for each point of dread.
    public const int DREAD_LOSSES = 3;
    public const double DREAD_THRALL = 1;
    public const double DREAD_LAIR = 4;
    /// Omens, the Citadel, thralls twice as often, thralls in fury.
    public static readonly int[] DREAD_AT = { 25, 50, 75, 100 };
    /// The fury of the thralls lasts until dread falls below this.
    public const double DREAD_FURY_ENDS = 90;
    public const double OMEN_STRENGTH = 5;
    public const double FURY_STRENGTH = 10;
    /// Thralls count the cities of the most tainted player as this many tiles nearer.
    public const int TAINT_PULL = 6;
    /// What each threshold is called, what it does while in force, and how its coming and going are told.
    public static readonly List<DreadStep> DREAD_STEPS = new()
    {
        new() { at = 25, name = "Omens", effect = "Raiders fight at +5 strength",
            rises = "Dread has reached 25: omens darken the wild, and raiders fight at +5 strength", falls = "Dread has fallen below 25: the omens fade, and raiders lose their edge" },
        new() { at = 50, name = "The Citadel", effect = "The Ashen Citadel rises and sends out thralls; while it stands all Fame is cut by a tenth, and the least tainted realm gains +1 contentment in every city",
            rises = "Dread has reached 50: the Ashen Citadel will rise in the wild lands as the round turns", falls = "Dread has fallen below 50: the shadow thins, though what has risen stays" },
        new() { at = 75, name = "The tide", effect = "Thralls march from the Citadel twice as often, and two more may roam",
            rises = "Dread has reached 75: thralls march from the Citadel twice as often", falls = "Dread has fallen below 75: thralls march at their old pace" },
        new() { at = 100, name = "Fury", effect = "Every thrall fights at +10 strength until dread falls below 90",
            rises = "Dread has reached 100: every thrall fights at +10 strength until dread falls below 90", falls = "Dread has fallen below 90: the thralls lose their fury" },
    };

    // ---------- opinion ----------
    public const double OPINION_WAR = -40;
    public const double OPINION_BROKE = -60;
    public const double OPINION_FAITH = -20;
    public const double OPINION_TOOK = -30;
    public const double OPINION_SETTLED = -10;
    public const int SETTLE_RANGE = 4;
    public const double OPINION_TRADE = 5;
    public const double OPINION_TRADE_CAP = 20;
    /// Gold for each point of opinion a gift buys.
    public const int GIFT_GOLD_PER = 10;
    public const int GIFT_GOLD_MAX = 500;
    public const double OPINION_GIFT_CAP = 25;
    public const double OPINION_ENEMY = 15;
    public const double OPINION_ALLY = -10;
    public const double OPINION_SWAY = -10;
    public const double OPINION_BLIGHT = -15;
    public const double OPINION_FEAR = -25;
    /// A war declared without cause: what every realm that knows the one who declares it thinks of it, and the weariness it brings.
    public const double OPINION_SURPRISE = -15;
    public const double WEARY_SURPRISE = 15;
    public const double OPINION_EMERGENCY = -15;
    public const int EMERGENCY_TURNS = 30;
    public const double EMERGENCY_STRENGTH = 3;
    public const double EMERGENCY_FAME = 12;
    public const double ALLIANCE_AT = 35;
    // ---------- ages: momentum, golden and lean ----------
    /// Momentum needed in each age (0 to 4) for the next to be golden, and below which it is lean: about the top tenth and the
    /// bottom fifth of what computer realms gather. A golden age straight after another needs GOLDEN_AGAIN times as much.
    public static readonly double[] GOLDEN_AT = { 10, 20, 26, 31, 34 };
    public static readonly double[] LEAN_BELOW = { 6, 11, 10, 11, 12 };
    public const double LEAN_MOMENTUM = 1.5;
    public const double GOLDEN_AGAIN = 1.3;
    /// What a golden age gives every city: loyalty a turn, contentment, and a share more of every yield.
    public const double GOLDEN_LOYALTY = 4, GOLDEN_CONTENT = 2, GOLDEN_YIELD = 10;
    /// What each dedication gives (see DEDICATION_LIST).
    public const double DEDICATE_SHARE = 25, DEDICATE_SETTLER = 50, DEDICATE_FOOD = 2, DEDICATE_GLORY = 5, DEDICATE_BUILD = 25;
    public const double LEAN_LOYALTY = 2;
    /// Momentum for each milestone.
    public const double MOMENTUM_QUARTER = 1, MOMENTUM_FIRST_QUARTER = 3, MOMENTUM_WONDER = 4, MOMENTUM_CITY = 1, MOMENTUM_CAPTURE = 3,
        MOMENTUM_TECH = 0.5, MOMENTUM_TRADITION = 1, MOMENTUM_MASTERY = 3;
    public class DedicationDef { public string id = ""; public string name = ""; public string desc = ""; }
    public static readonly List<DedicationDef> DEDICATION_LIST = new()
    {
        new() { id = "inquiry", name = "Free Inquiry", desc = "+25% lore" },
        new() { id = "prosperity", name = "Prosperity", desc = "+25% gold" },
        new() { id = "exodus", name = "Exodus", desc = "Settlers cost 50% less; +2 food in every city" },
        new() { id = "glory", name = "Glory", desc = "+5 strength for your units" },
        new() { id = "monumentality", name = "Monumentality", desc = "Buildings and wonders cost 25% less" },
    };
    public static readonly JsMap<DedicationDef> DEDICATIONS = dataById(DEDICATION_LIST, x => x.id);
    public const int ALLIANCE_STEP = 15;
    /// Strength a defender gains for each soldier of a military ally beside it.
    public const double ALLY_SUPPORT = 3;
    public class AllianceDef { public string name = ""; public string desc = ""; }
    public static readonly JsMap<AllianceDef> ALLIANCE_KINDS = new()
    {
        ["research"] = new() { name = "Research alliance", desc = "+2 lore in the capital for each level; from level 2, boosts for whatever the ally knows" },
        ["trade"] = new() { name = "Trade alliance", desc = "+2 gold in the capital for each level; routes to the ally earn +2 gold" },
        ["military"] = new() { name = "Military alliance", desc = "+3 for each allied soldier beside yours when defending; +1 strength for each level against a common enemy" },
    };
    public class StateBonusDef { public string id = ""; public string name = ""; public string desc = ""; }
    public static readonly List<StateBonusDef> STATE_BONUS_LIST = new()
    {
        new() { id = "harbourmasters", name = "Harbourmasters", desc = "+1 trade route" },
        new() { id = "smiths", name = "Smiths", desc = "Soldiers cost 10% less to train" },
        new() { id = "sages", name = "Sages", desc = "+1 lore in every city with an Academy" },
        new() { id = "seers", name = "Seers", desc = "+1 spell cast a turn" },
        new() { id = "stonecutters", name = "Stonecutters", desc = "Wonders cost 10% less" },
        new() { id = "herders", name = "Herders", desc = "+2 food in the capital" },
        new() { id = "pilgrims", name = "Pilgrims", desc = "+2 culture in the capital" },
        new() { id = "mercenaries", name = "Mercenaries", desc = "+3 strength for your units inside your borders" },
    };
    public static readonly JsMap<StateBonusDef> STATE_BONUSES = dataById(STATE_BONUS_LIST, x => x.id);
    /// A realm is feared when its Fame is this many times the next highest (and at least FEAR_FAME).
    public const double FEAR_LEAD = 1.5;
    public const double FEAR_FAME = 80;
    public const double PACT_AT = 30;
    public const int PACT_TURNS = 30;
    /// Opinion at or above this is friendly; at or below the negative of it, hostile.
    public const double MOOD_AT = 30;
    /// Below this opinion a computer player will not trade.
    public const double TRADE_OPINION = -20;
    /// How each kind of memory reads in the list of what makes up an opinion, in the order the lines are shown.
    public static readonly JsMap<string> MEMORY_LABEL = dataStrings(("war", "Declared war"), ("broke", "Broke a pact"), ("faith", "Known to break pacts"), ("took", "Took a city"), ("settled", "Settled by the border"),
        ("ally", "Won over a city-state"), ("sway", "Swayed a city"), ("blight", "Blighted a city"), ("trade", "Trade"), ("gift", "Gifts of gold"), ("surprise", "Made war without cause"), ("emergency", "Took a capital"),
        ("denounced", "Denounced them"), ("formal", "Made war after denouncing"), ("envoy", "Sent an envoy"));
    public const string OPINION_ENEMY_LABEL = "At war with a common enemy";
    /// A long peace: +1 for every this many turns of the match, up to the cap, while no war between them is remembered.
    public const double OPINION_PEACE_TURNS = 6, OPINION_PEACE_CAP = 15;
    public const string OPINION_PEACE_LABEL = "A long peace";
    public const string OPINION_FEAR_LABEL = "Feared as the leader";
    public const int SPELL_RANGE = 4;
    public const double CITADEL_FAME = 60;
    public const double CITADEL_TAX = 0.1;

    // ---------- the realm: governments, policies, wonders, city-states, trade ----------
    public static readonly List<GovernmentDef> GOVERNMENTS = new()
    {
        new() { id = "chiefdom", name = "Chiefdom", tier = 1, martial = 1, economic = 1, desc = "Where every realm begins: one Martial and one Economic card", cost = "No bonus of its own" },
        new() { id = "monarchy", name = "Monarchy", tier = 2, tradition = "statecraft", martial = 2, economic = 1, civic = 1, desc = "+3 food, production, gold and culture in the capital", cost = "−1 loyalty a turn in every city more than 8 tiles from the capital" },
        new() { id = "republic", name = "Republic", tier = 2, tradition = "statecraft", economic = 2, civic = 1, wild = 1, desc = "+1 gold and +1 lore in every city", cost = "Soldiers cost 10% more to train; war weariness grows half again as fast" },
        new() { id = "warhost", name = "Warhost", tier = 2, tradition = "militarytraining", martial = 3, economic = 1, desc = "Soldiers cost 15% less to train; +1 food and +1 production in every city; war weariness grows half as fast", cost = "−1 lore in every city" },
        new() { id = "magocracy", name = "Magocracy", tier = 2, tradition = "mysticism", martial = 1, economic = 1, civic = 1, wild = 1, desc = "+1 mana and +1 lore in every city, +1 spell cast a turn", cost = "−1 gold in every city; your spells add half again as much dread" },
        new() { id = "empire", name = "Empire", tier = 3, tradition = "imperium", martial = 3, economic = 2, civic = 1, desc = "Cities lose no loyalty for distance from the capital; soldiers cost 10% less to train", cost = "−1 gold in every city" },
        new() { id = "commonwealth", name = "Commonwealth", tier = 3, tradition = "mercantilism", martial = 1, economic = 3, civic = 1, wild = 1, desc = "+2 trade routes, and every route earns +2 gold", cost = "Soldiers cost 10% more to train" },
        new() { id = "arcanum", name = "Arcanum", tier = 3, tradition = "higharcana", martial = 1, economic = 2, civic = 1, wild = 2, desc = "+2 mana and +1 lore in every city, +1 spell cast a turn", cost = "−1 production in every city; your spells add half again as much dread" },
    };
    /// A changed government brings this many turns of turmoil: no culture or lore, less contentment and loyalty.
    public const int TURMOIL_TURNS = 2;
    public const double TURMOIL_CONTENT = 2;
    public const double TURMOIL_LOYALTY = 2;
    public const double REPUBLIC_SOLDIER_COST = 10;
    public static readonly JsMap<GovernmentDef> GOVERNMENT_BY_ID = dataById(GOVERNMENTS, g => g.id);
    public const int GOVERNMENT_COOLDOWN = 20;
    /// Turns a government must be held for it to leave its legacy card when the realm moves on.
    public const int LEGACY_TURNS = 20;
    /// Gold to take a card out of its slot, outside the turn a tradition is completed or the government changes: this plus
    /// CARD_CHANGE_AGE for each age passed.
    public const double CARD_CHANGE_GOLD = 20;
    public const double CARD_CHANGE_AGE = 15;
    public static readonly List<PolicyDef> POLICIES = new()
    {
        // martial
        new() { id = "discipline", name = "Discipline", slot = "martial", tradition = "codeoflaws", desc = "+3 strength for your units inside your borders" },
        new() { id = "levy", name = "Levy", slot = "martial", tradition = "militarytraining", desc = "Soldiers cost 20% less to train" },
        new() { id = "veterans", name = "Veterans", slot = "martial", tradition = "militarytraining", desc = "Your units earn half again as much experience" },
        new() { id = "garrison", name = "Garrison duty", slot = "martial", tradition = "feudalism", desc = "+6 strength for every city" },
        new() { id = "ironwill", name = "Iron will", slot = "martial", tradition = "feudalism", desc = "War weariness grows half as fast" },
        new() { id = "sappers", name = "Sappers", slot = "martial", tradition = "siegedoctrine", desc = "Your units do half again as much damage to walls" },
        new() { id = "raiders", name = "Raiders", slot = "martial", tradition = "siegedoctrine", desc = "Pillaging pays twice the gold" },
        // economic
        new() { id = "frontier", name = "Frontier", slot = "economic", tradition = "codeoflaws", desc = "Settlers cost 30% less" },
        new() { id = "masons", name = "Masons", slot = "economic", tradition = "craftsmanship", desc = "Buildings and wonders cost 15% less" },
        new() { id = "granaries", name = "Granaries", slot = "economic", tradition = "craftsmanship", desc = "+1 food in every city of size 4 or less" },
        new() { id = "caravans", name = "Caravans", slot = "economic", tradition = "foreigntrade", desc = "+1 trade route, and every route earns +1 gold" },
        new() { id = "commerce", name = "Commerce", slot = "economic", tradition = "commercecharter", desc = "+2 gold in every city with a Market" },
        new() { id = "harbourdues", name = "Harbour dues", slot = "economic", tradition = "commercecharter", desc = "+1 food and +2 gold in every city with a Harbour" },
        new() { id = "guilds", name = "Guild charters", slot = "economic", tradition = "guildlaw", desc = "+2 production in every city with a Forge" },
        new() { id = "manasprings", name = "Mana springs", slot = "economic", tradition = "mysticism", desc = "+2 mana in every city with a Sanctum" },
        // civic
        new() { id = "tradition", name = "Tradition", slot = "civic", tradition = "oraltradition", desc = "+2 food and +2 culture in the capital" },
        new() { id = "festivals", name = "Festivals", slot = "civic", tradition = "oraltradition", desc = "+1 contentment in every city" },
        new() { id = "patronage", name = "Patronage", slot = "civic", tradition = "foreigntrade", desc = "Influence with city-states never fades; gifts count half again" },
        new() { id = "commonlaw", name = "Common law", slot = "civic", tradition = "statecraft", desc = "+2 loyalty a turn in every city" },
        new() { id = "learning", name = "Learning", slot = "civic", tradition = "recordedhistory", desc = "+2 lore in every city with an Academy" },
        new() { id = "scholars", name = "Scholars", slot = "civic", tradition = "recordedhistory", desc = "+1 lore in every city" },
        new() { id = "pageantry", name = "Pageantry", slot = "civic", tradition = "dramapoetry", desc = "+2 culture in every city with a Plaza" },
        // legacies: each government held long enough leaves one, for a wild slot
        new() { id = "legacy-monarchy", name = "Monarchic legacy", slot = "wild", legacyOf = "monarchy", desc = "+2 food and +2 production in the capital" },
        new() { id = "legacy-republic", name = "Republican legacy", slot = "wild", legacyOf = "republic", desc = "+1 gold in every city" },
        new() { id = "legacy-warhost", name = "Warhost legacy", slot = "wild", legacyOf = "warhost", desc = "Soldiers cost 10% less to train" },
        new() { id = "legacy-magocracy", name = "Magocratic legacy", slot = "wild", legacyOf = "magocracy", desc = "+1 mana in every city" },
        new() { id = "legacy-empire", name = "Imperial legacy", slot = "wild", legacyOf = "empire", desc = "+1 loyalty a turn in every city; +2 strength for your units inside your borders" },
        new() { id = "legacy-commonwealth", name = "Commonwealth legacy", slot = "wild", legacyOf = "commonwealth", desc = "+1 trade route" },
        new() { id = "legacy-arcanum", name = "Arcane legacy", slot = "wild", legacyOf = "arcanum", desc = "+1 mana and +1 lore in every city" },
    };
    public static readonly JsMap<PolicyDef> POLICY_BY_ID = dataById(POLICIES, x => x.id);
    public static readonly string[] SLOT_KINDS = { "martial", "economic", "civic", "wild" };

    // ---------- traditions: the second tree, studied with culture ----------
    public static readonly List<TechDef> TRADITION_LIST = new()
    {
        t("codeoflaws", "Code of Laws", 1, new string[] { }, "Discipline and Frontier cards"),
        t("craftsmanship", "Craftsmanship", 1, new[] { "codeoflaws" }, "Masons and Granaries cards"),
        t("oraltradition", "Oral Tradition", 1, new[] { "codeoflaws" }, "Tradition and Festivals cards"),
        t("foreigntrade", "Foreign Trade", 1, new[] { "codeoflaws" }, "Caravans and Patronage cards"),
        t("statecraft", "Statecraft", 2, new[] { "craftsmanship", "oraltradition" }, "Monarchy and Republic; Common law card"),
        t("militarytraining", "Military Training", 2, new[] { "codeoflaws" }, "Warhost; Levy and Veterans cards"),
        t("mysticism", "Mysticism", 2, new[] { "oraltradition" }, "Magocracy; Mana springs card"),
        t("commercecharter", "Commerce Charter", 2, new[] { "foreigntrade" }, "Commerce and Harbour dues cards"),
        t("recordedhistory", "Recorded History", 2, new[] { "oraltradition" }, "Learning and Scholars cards"),
        t("feudalism", "Feudalism", 3, new[] { "militarytraining" }, "Garrison duty and Iron will cards"),
        t("siegedoctrine", "Siege Doctrine", 3, new[] { "militarytraining" }, "Sappers and Raiders cards"),
        t("guildlaw", "Guild Law", 3, new[] { "craftsmanship", "commercecharter" }, "Guild charters card"),
        t("dramapoetry", "Drama and Poetry", 3, new[] { "recordedhistory" }, "Pageantry card"),
        t("diplomaticservice", "Diplomatic Service", 3, new[] { "statecraft", "foreigntrade" }, "+1 Civic slot in every government"),
        t("imperium", "Imperium", 4, new[] { "statecraft", "feudalism" }, "Empire"),
        t("mercantilism", "Mercantilism", 4, new[] { "guildlaw" }, "Commonwealth"),
        t("higharcana", "High Arcana", 4, new[] { "mysticism", "dramapoetry" }, "Arcanum"),
        t("bureaucracy", "Bureaucracy", 4, new[] { "diplomaticservice" }, "+1 Wild slot in every government"),
        t("grandstrategy", "Grand Strategy", 5, new[] { "imperium" }, "+1 Martial slot in every government"),
        t("enlightenment", "Enlightenment", 5, new[] { "mercantilism", "higharcana" }, "+1 Economic slot in every government; +15 Fame"),
    };
    public static readonly JsMap<TechDef> TRADITIONS = dataById(TRADITION_LIST, x => x.id);
    public static readonly SortedDictionary<int, double> TRADITION_COST = new() { [1] = 25, [2] = 45, [3] = 75, [4] = 110, [5] = 150 };
    /// Extra slots in every government that traditions give, by slot kind.
    public static readonly List<(string tradition, string slot)> TRADITION_SLOTS = new() { ("diplomaticservice", "civic"), ("bureaucracy", "wild"), ("grandstrategy", "martial"), ("enlightenment", "economic") };
    public const double ENLIGHTENMENT_FAME = 15;

    // ---------- loyalty ----------
    public const double LOYALTY_MAX = 100;
    /// A city taken by force starts here.
    public const double LOYALTY_CAPTURED = 40;
    /// A city that has just broken away to a new owner starts here.
    public const double LOYALTY_JOINED = 50;
    /// Below this a city is restless and loses RESTLESS_PENALTY percent of every yield.
    public const double RESTLESS_AT = 30;
    public const double RESTLESS_PENALTY = 25;
    /// Below this a city that is not the capital is about to break away, and its owner is warned.
    public const double LOYALTY_BRINK = 10;
    /// Distance from the capital that costs nothing, and the tiles beyond it that each cost 1 loyalty a turn.
    public const int LOYAL_REACH = 8;
    public const int LOYAL_STEP = 5;
    /// Rival cities this near press on a city when their culture is higher.
    public const int PRESSURE_RANGE = 6;
    /// Orcs: loyalty gained while a unit has fought lately, and lost otherwise.
    public const double ORC_LOYALTY = 2;
    public const double ORC_IDLE = 1;
    /// Fame for each tradition completed.
    public const double TRADITION_FAME = 2;

    /// The wonders, as in Civilization: each unique in the world, each with an ability of its own besides its yields, in every age.
    /// Costs rise with the age of the tech that brings them.
    public static readonly List<WonderDef> WONDERS = new()
    {
        // Dawn
        new() { id = "standingstones", name = "Standing Stones", cost = 120, tech = "rites", yields = dataNums(("culture", 1), ("mana", 2)), desc = "+1 culture, +2 mana; +1 culture in every city of yours" },
        new() { id = "sunpyramid", name = "Sun Pyramid", cost = 120, tech = "mining", yields = dataNums(("production", 2)), desc = "+2 production; your Builders have 1 more use" },
        // Kingdoms
        new() { id = "gardens", name = "Terraced Gardens", cost = 170, tech = "irrigation", yields = dataNums(("food", 3)), housing = 2, fields = true, desc = "+3 food, +2 housing; your cities need 15% less food to grow" },
        new() { id = "mirror", name = "Mirror of the Sands", cost = 170, tech = "trade", yields = dataNums(("gold", 3), ("culture", 2)), oasis = true, desc = "+3 gold, +2 culture; the city sees 2 tiles farther; desert your cities work gives +1 gold (city with an oasis in its borders)" },
        // Steel
        new() { id = "records", name = "Hall of Records", cost = 220, tech = "scholarship", yields = dataNums(("lore", 3)), quarter = "academy", desc = "+3 lore; boosts take half off a tech or tradition, not 40%" },
        new() { id = "beacon", name = "Sea Beacon", cost = 220, tech = "cartography", yields = dataNums(("gold", 4)), coastal = true, quarter = "harbour", desc = "+4 gold, +2 per reef in its borders up to 3; your ships have +1 move (coastal city)" },
        new() { id = "anvil", name = "Anvil of Ages", cost = 220, tech = "guilds", yields = dataNums(("production", 4)), quarter = "forge", desc = "+4 production; every Forge quarter of yours gives +2 production" },
        new() { id = "moonwell", name = "Moonwell", cost = 220, tech = "enchanting", yields = dataNums(("mana", 3)), quarter = "sanctum", desc = "+3 mana; +1 spell cast a turn; spells cost 15% less" },
        new() { id = "heroeshall", name = "Hall of Heroes", cost = 220, tech = "drill", yields = dataNums(("culture", 2)), quarter = "garrison", desc = "+2 culture; fallen heroes return in half the time; soldiers trained in this city start with a promotion's experience" },
        new() { id = "cloudforge", name = "Cloud Forge", cost = 240, tech = "ironworking", yields = dataNums(("production", 4), ("culture", 2)), mountain = true, desc = "+4 production, +2 culture, +2 production more by a volcano; every city of yours within 2 tiles of a mountain gives +1 production (city within 2 tiles of a mountain)" },
        new() { id = "emberthrone", name = "Ember Throne", cost = 220, tech = "ironworking", yields = dataNums(("production", 4), ("mana", 2)), volcano = true, desc = "+4 production, +2 mana; eruptions spare this city; ash fields your cities work give +1 production (city within 2 tiles of a volcano)" },
        // Lore
        new() { id = "grandbazaar", name = "Grand Bazaar", cost = 290, tech = "banking", yields = dataNums(("gold", 4)), quarter = "market", desc = "+4 gold, +1 trade route; every Market quarter of yours gives +2 gold" },
        new() { id = "skyspire", name = "Sky Spire", cost = 300, tech = "academies", yields = dataNums(("lore", 4), ("culture", 4)), quarter = "plaza", desc = "+4 lore, +4 culture; +1 wild card slot" },
        new() { id = "starfall", name = "Starfall Observatory", cost = 290, tech = "astronomy", yields = dataNums(("lore", 5)), quarter = "academy", desc = "+5 lore; when finished, the whole map is revealed to you" },
        new() { id = "ironbastion", name = "Iron Bastion", cost = 290, tech = "bastions", yields = dataNums(("culture", 2), ("production", 2)), quarter = "garrison", desc = "+2 culture, +2 production; the walls of all your cities have +50 health" },
        // Legends
        new() { id = "arcanenexus", name = "Arcane Nexus", cost = 370, tech = "arcana", yields = dataNums(("mana", 6)), quarter = "sanctum", desc = "+6 mana; +1 spell cast a turn; spells cost 25% less" },
        new() { id = "eternalforum", name = "Eternal Forum", cost = 370, tech = "greathalls", yields = dataNums(("culture", 6)), quarter = "plaza", desc = "+6 culture; +15% Fame from everything" },
        new() { id = "admiralty", name = "Grand Admiralty", cost = 370, tech = "admiralty", yields = dataNums(("production", 4), ("gold", 4)), coastal = true, quarter = "harbour", desc = "+4 production, +4 gold; your ships have +1 move and +5 strength (coastal city)" },
    };
    /// The last project of a realm that knows everything: finishing it wins the match. Any number of realms may race for it.
    /// The Lore victory: the Great Work needs every tech but this many (any the realm chose to pass over).
    public const int LORE_SPARE = 8;
    public static int LORE_TECHS => TECH_LIST.Count - LORE_SPARE;
    public static readonly WonderDef GREAT_WORK = new() { id = "greatwork", name = "The Great Work", cost = 900, tech = "loreofages", yields = dataNums(), desc = $"Needs {TECH_LIST.Count - LORE_SPARE} techs, Lore of Ages among them. Finishing it wins the match." };
    public static readonly JsMap<WonderDef> WONDER_BY_ID = dataById(WONDERS.Append(GREAT_WORK), x => x.id);
    public const double WONDER_FAME = 12;
    /// Wonder abilities.
    public const double GARDENS_GROWTH = 0.15, MOONWELL_CHEAPER = 0.15, NEXUS_CHEAPER = 0.25, FORUM_FAME = 0.15, IRON_BASTION_WALLS = 50, ADMIRALTY_STRENGTH = 5;
    public const int HEROES_HALL_XP = 15;

    public static readonly JsMap<StateKindDef> STATE_KINDS = new()
    {
        ["trade"] = new() { name = "Merchant", friend = "+2 gold", ally = "+5 gold" },
        ["lore"] = new() { name = "Scholarly", friend = "+2 lore", ally = "+4 lore" },
        ["arms"] = new() { name = "Martial", friend = "+1 production", ally = "+2 production and a free soldier every 15 turns" },
        ["arcane"] = new() { name = "Mystic", friend = "+2 mana", ally = "+4 mana" },
    };
    public const double FRIEND_AT = 30;
    public const double ALLY_AT = 60;
    public const double ALLY_FAME = 8;
    public const double GIFT_INFLUENCE = 15;
    public static double giftCost(double age) => 40 + 20 * age;
    /// The last turn of a match with no age-based limit: the most Fame wins after it.
    public const int TURN_CAP = 1000;
    public const int ROUTE_TURNS = 30;
    /// A route at home gives its destination this much food and production (one more of each with a Harbour, or a Forge, there).
    public const double ROUTE_HOME_FOOD = 2;
    public const double ROUTE_HOME_PRODUCTION = 1;
    /// Extra routes from quarters: one for each Market quarter, up to this many, and one for the realm's first Harbour.
    public const int ROUTE_QUARTERS = 3;
    public const int ROUTE_RANGE = 12;
    public const int TRUCE_TURNS = 10;
    public const int PEACE_AFTER = 5;

    public const double EMBARKED_STRENGTH = 10;
    public const int EMBARKED_MOVE = 3;
    /// War weariness: added each turn at war (more in a war you declared) and for each soldier lost to another realm; taken away
    /// each turn at peace. Each WEARY_STEP of it costs WEARY_PERCENT of every yield in every city, for at most WEARY_MAX steps.
    public const double WEARY_WAR = 1;
    public const double WEARY_DECLARED = 1.5;
    public const double WEARY_LOSS = 2;
    public const double WEARY_PEACE = 3;
    public const double WEARY_STEP = 15;
    public const double WEARY_MAX = 4;
    public const double WEARY_PERCENT = 5;
    /// Gold a unit takes by pillaging an improvement, and a quarter.
    public const double PILLAGE_GOLD = 25;
    public const double PILLAGE_QUARTER_GOLD = 50;
    /// City walls: their health, what they mend each turn they are not attacked, and the share of an attack's damage they take
    /// from ranged and melee attackers (siege engines do full damage to them).
    public const double WALL_HP = 100;
    public const double WALL_REPAIR = 15;
    public const double WALL_SHARE_RANGED = 0.5;
    public const double WALL_SHARE_MELEE = 0.15;
    /// Strength a defender gains for each friendly soldier beside it (the mirror of flanking).
    public const double SUPPORT_BONUS = 2;
    /// Bastions: walls this much stronger.
    public const double BASTION_WALLS = 50;
    public const double APOTHECARY_HEAL = 10;
    /// Moves it costs a land unit to step out of a tile beside enemy fighters.
    public const double DISENGAGE_COST = 1;
    public const int BUILDER_CHARGES = 3;
    public static readonly List<double> XP_LEVELS = new() { 15, 45, 90 };

    static PromoDef P(string id, string name, string desc, int tier, string? after, Action<PromoDef> e)
    {
        var d = new PromoDef { id = id, name = name, desc = desc, tier = tier, after = after };
        e(d);
        return d;
    }
    /// Seven promotions per class, as a tree: two at level 1; two after each of those at level 2; a capstone at level 3.
    public static readonly JsMap<List<PromoDef>> PROMOS = new()
    {
        ["melee"] = new() { P("shieldwall", "Shield wall", "+7 defending against ranged attacks", 1, null, d => d.vsRanged = 7), P("battlecry", "Battle cry", "+5 when attacking", 1, null, d => d.attack = 5),
            P("tortoise", "Tortoise", "+5 when defending", 2, "shieldwall", d => d.defend = 5), P("veteran", "Veteran", "Heals 10 more each turn", 2, "shieldwall", d => d.heal = 10),
            P("stormer", "Stormer", "+7 against cities", 2, "battlecry", d => d.vsCity = 7), P("cleave", "Cleave", "+7 against wounded units", 2, "battlecry", d => d.vsWounded = 7),
            P("juggernaut", "Juggernaut", "+7 when attacking and when defending", 3, null, d => { d.attack = 7; d.defend = 7; }) },
        ["anticav"] = new() { P("thrust", "Thrust", "+5 when attacking", 1, null, d => d.attack = 5), P("holdfast", "Hold fast", "+7 when defending", 1, null, d => d.defend = 7),
            P("quickstep", "Quick step", "+1 move", 2, "thrust", d => d.move = 1), P("lancebreaker", "Lancebreaker", "+7 against wounded units", 2, "thrust", d => d.vsWounded = 7),
            P("square", "Square", "+7 defending against ranged attacks", 2, "holdfast", d => d.vsRanged = 7), P("brace", "Brace", "+5 when defending", 2, "holdfast", d => d.defend = 5),
            P("phalanx", "Phalanx", "Each friend beside it gives twice the support; +5 when defending", 3, null, d => { d.defend = 5; d.special = "phalanx"; }) },
        ["ranged"] = new() { P("volley", "Volley", "+5 against units", 1, null, d => d.vsUnits = 5), P("bulwark", "Bulwark", "+7 when defending", 1, null, d => d.defend = 7),
            P("deadeye", "Dead eye", "+7 against wounded units", 2, "volley", d => d.vsWounded = 7), P("arrowstorm", "Arrow storm", "+5 when attacking", 2, "volley", d => d.attack = 5),
            P("longshot", "Long shot", "+1 range", 2, "bulwark", d => d.range = 1), P("entrench", "Entrench", "+7 defending against ranged attacks", 2, "bulwark", d => d.vsRanged = 7),
            P("marksman", "Marksman", "+7 when attacking", 3, null, d => d.attack = 7) },
        ["cavalry"] = new() { P("charge", "Charge", "+5 when attacking", 1, null, d => d.attack = 5), P("barding", "Barding", "+7 defending against ranged attacks", 1, null, d => d.vsRanged = 7),
            P("rout", "Rout", "+7 against wounded units", 2, "charge", d => d.vsWounded = 7), P("lances", "Lances", "+7 against units", 2, "charge", d => d.vsUnits = 7),
            P("pursuit", "Pursuit", "+1 move", 2, "barding", d => d.move = 1), P("outrider", "Outrider", "+1 sight", 2, "barding", d => d.sight = 1),
            P("hitandrun", "Hit and run", "Can move on after attacking; +5 when attacking", 3, null, d => { d.attack = 5; d.special = "moveAfter"; }) },
        ["siege"] = new() { P("grapeshot", "Grapeshot", "+7 against units", 1, null, d => d.vsUnits = 7), P("crew", "Crew shields", "+7 when defending", 1, null, d => d.defend = 7),
            P("shatter", "Shatter", "+7 against cities", 2, "grapeshot", d => d.vsCity = 7), P("rangefinder", "Rangefinder", "+5 when attacking", 2, "grapeshot", d => d.attack = 5),
            P("spotter", "Spotter", "+1 range", 2, "crew", d => d.range = 1), P("mantlets", "Mantlets", "+7 defending against ranged attacks", 2, "crew", d => d.vsRanged = 7),
            P("breacher", "Breacher", "Walls take twice the damage from it; +5 against cities", 3, null, d => { d.vsCity = 5; d.special = "breach"; }) },
        ["scout"] = new() { P("pathfinder", "Pathfinder", "+1 move", 1, null, d => d.move = 1), P("farsight", "Far sight", "+1 sight", 1, null, d => d.sight = 1),
            P("ambush", "Ambush", "+10 when attacking", 2, "pathfinder", d => d.attack = 10), P("swiftfoot", "Swift foot", "+1 move", 2, "pathfinder", d => d.move = 1),
            P("sentry", "Sentry", "+7 when defending", 2, "farsight", d => d.defend = 7), P("spyglass", "Spyglass", "+1 sight", 2, "farsight", d => d.sight = 1),
            P("shadow", "Shadow", "+10 when defending, +1 move", 3, null, d => { d.defend = 10; d.move = 1; }) },
        ["arcane"] = new() { P("focus", "Focus", "+5 when attacking", 1, null, d => d.attack = 5), P("ward", "Ward", "+7 when defending", 1, null, d => d.defend = 7),
            P("surge", "Surge", "+1 range", 2, "focus", d => d.range = 1), P("channel", "Channel", "+7 against units", 2, "focus", d => d.vsUnits = 7),
            P("mend", "Mend", "Heals 10 more each turn", 2, "ward", d => d.heal = 10), P("aegis", "Aegis", "+7 defending against ranged attacks", 2, "ward", d => d.vsRanged = 7),
            P("archon", "Archon", "+7 when attacking, +1 range", 3, null, d => { d.attack = 7; d.range = 1; }) },
        ["naval"] = new() { P("helmsman", "Helmsman", "+1 move", 1, null, d => d.move = 1), P("ram", "Ram", "+5 when attacking", 1, null, d => d.attack = 5),
            P("hull", "Reinforced hull", "+7 when defending", 2, "helmsman", d => d.defend = 7), P("tradewinds", "Trade winds", "+1 move", 2, "helmsman", d => d.move = 1),
            P("boarding", "Boarding", "+7 against wounded units", 2, "ram", d => d.vsWounded = 7), P("broadside", "Broadside", "+7 against cities", 2, "ram", d => d.vsCity = 7),
            P("admiral", "Admiral", "+7 when attacking and when defending", 3, null, d => { d.attack = 7; d.defend = 7; }) },
    };
    /// Corps (two units of a type) and armies (three) fight as one, this much stronger.
    public const double CORPS_STRENGTH = 8;
    public const double ARMY_STRENGTH = 14;
    public static readonly JsMap<PromoDef> PROMO_BY_ID = dataById(PROMOS.Values.SelectMany(l => l), p => p.id);

    // ---------- quarters and buildings ----------
    public static readonly JsMap<QuarterDef> QUARTERS = dataById(new QuarterDef[]
    {
        new() { id = "academy", name = "Academy", cost = 60, tech = "runes", @base = dataNums(("lore", 2)), yieldKey = "lore", adjacency = "+1 per mountain and glacier (+1½ in a range), +½ per forest and jungle (+1 in deep wood)" },
        new() { id = "market", name = "Market", cost = 60, tech = "trade", @base = dataNums(("gold", 1)), yieldKey = "gold", adjacency = "+1 per river tile, oasis and Harbour, +½ per other quarter" },
        new() { id = "forge", name = "Forge", cost = 60, tech = "bronze", @base = dataNums(("production", 1)), yieldKey = "production", adjacency = "+2 per volcano, +1 per mine, quarry and ashfield, +½ per hills and range mountain" },
        new() { id = "sanctum", name = "Sanctum", cost = 60, tech = "rites", @base = dataNums(("mana", 1)), yieldKey = "mana", adjacency = "+1 per marsh, jungle and crystal, +½ per forest (+1 in deep wood)" },
        new() { id = "plaza", name = "Plaza", cost = 60, tech = "storytelling", @base = dataNums(("culture", 1)), yieldKey = "culture", adjacency = "+1 per quarter, the city centre and wonder beside it" },
        new() { id = "garrison", name = "Garrison", cost = 60, tech = "drill", @base = dataNums(), yieldKey = null, adjacency = "+2 city strength per hills or mountain" },
        new() { id = "harbour", name = "Harbour", cost = 60, tech = "shipbuilding", @base = dataNums(("gold", 1), ("food", 1)), yieldKey = "gold", adjacency = "+1 per fish, pearls, reef and the city centre" },
    }, x => x.id);
    /// What an Academy or Forge gains for each adjacent mountain that is part of a range, and an Academy or Sanctum for each adjacent deep-wood tile, on top of the plain bonus.
    public const double RANGE_BONUS = 0.5;
    public const double DEEP_WOOD_BONUS = 0.5;
    public static readonly List<string> QUARTER_LIST = new() { "academy", "market", "forge", "sanctum", "plaza", "garrison", "harbour" };

    static BuildingDef b(string id, string name, double cost, string tech, string desc, Action<BuildingDef>? e = null)
    {
        var d = new BuildingDef { id = id, name = name, cost = cost, tech = tech, desc = desc, upkeep = 1 };
        e?.Invoke(d);
        return d;
    }
    public static readonly List<BuildingDef> BUILDING_LIST = new()
    {
        b("granary", "Granary", 60, "irrigation", "+1 food, +2 housing", d => { d.yields = dataNums(("food", 1)); d.housing = 2; }),
        b("apothecary", "Apothecary", 70, "herbalism", "Your units in or beside the city heal 10 more a turn", d => { }),
        b("mint", "Mint", 80, "coinage", "+2 gold, +2 more with a Market quarter", d => { d.yields = dataNums(("gold", 2)); }),
        b("observatory", "Observatory", 120, "astronomy", "+3 lore, +1 for each mountain beside the Academy", d => { d.quarter = "academy"; d.yields = dataNums(("lore", 3)); }),
        b("monument", "Monument", 50, "storytelling", "+2 culture", d => { d.yields = dataNums(("culture", 2)); }),
        b("walls", "Walls", 80, "masonry", "Walls of 100 health that must fall before the city can be harmed (siege engines break them fastest), and a ranged strike", d => { d.upkeep = 0; }),
        b("watermill", "Watermill", 70, "irrigation", "+1 food, +1 production (river city)", d => { d.yields = dataNums(("food", 1), ("production", 1)); d.needsRiver = true; }),
        b("deepmine", "Deep mine", 80, "bronze", "+2 production (city within 2 tiles of a mountain)", d => { d.yields = dataNums(("production", 2)); d.needsMountain = true; }),
        b("tavern", "Tavern", 80, "brewing", "+1 contentment", d => { d.contentment = 1; }),
        b("aqueduct", "Aqueduct", 100, "engineering", "+2 housing, or +4 without fresh water", d => { d.housing = 2; }),
        b("library", "Library", 80, "runes", "+2 lore", d => { d.quarter = "academy"; d.yields = dataNums(("lore", 2)); }),
        b("college", "College", 160, "scholarship", "+4 lore", d => { d.quarter = "academy"; d.after = "library"; d.yields = dataNums(("lore", 4)); }),
        b("bazaar", "Bazaar", 80, "guilds", "+3 gold", d => { d.quarter = "market"; d.yields = dataNums(("gold", 3)); }),
        b("countinghouse", "Counting house", 160, "banking", "+5 gold", d => { d.quarter = "market"; d.after = "bazaar"; d.yields = dataNums(("gold", 5)); }),
        b("workshop", "Workshop", 80, "guilds", "+2 production", d => { d.quarter = "forge"; d.yields = dataNums(("production", 2)); }),
        b("foundry", "Foundry", 160, "foundries", "+4 production", d => { d.quarter = "forge"; d.after = "workshop"; d.yields = dataNums(("production", 4)); }),
        b("shrine", "Shrine", 80, "enchanting", "+2 mana", d => { d.quarter = "sanctum"; d.yields = dataNums(("mana", 2)); }),
        b("spire", "Spire", 160, "arcana", "+4 mana", d => { d.quarter = "sanctum"; d.after = "shrine"; d.yields = dataNums(("mana", 4)); }),
        b("theatre", "Theatre", 80, "theatre", "+2 culture", d => { d.quarter = "plaza"; d.yields = dataNums(("culture", 2)); }),
        b("greathall", "Great hall", 160, "greathalls", "+4 culture, +1 contentment", d => { d.quarter = "plaza"; d.after = "theatre"; d.yields = dataNums(("culture", 4)); d.contentment = 1; }),
        b("barracks", "Barracks", 80, "drill", "+25% experience for land units trained here", d => { d.quarter = "garrison"; }),
        b("armoury", "Armoury", 140, "steel", "+1 of each strategic resource a turn", d => { d.quarter = "garrison"; d.after = "barracks"; }),
        b("lighthouse", "Lighthouse", 80, "cartography", "+1 food on coast tiles, +1 housing", d => { d.quarter = "harbour"; d.housing = 1; }),
        b("shipyard", "Shipyard", 140, "admiralty", "+25% production for ships", d => { d.quarter = "harbour"; d.after = "lighthouse"; }),
    };
    public static readonly JsMap<BuildingDef> BUILDINGS = dataById(BUILDING_LIST, x => x.id);

    // ---------- races ----------
    public static readonly JsMap<RaceDef> RACES = dataById(new RaceDef[]
    {
        new()
        {
            id = "humans", name = "Ardeni", adjective = "Ardenic", color = "#b23a3a", ink = "#fff4e0", free = true, rule = "quarters",
            ruleText = "Cities hold one quarter per 2 population instead of 3, and each quarter gives +1 housing.",
            units = new()
            {
                ["skyrider"] = new() { name = "Griffon Knight", note = "Flier: crosses any land; cannot take cities" },
                ["swordsman"] = new() { name = "Man-at-arms", needs = dataNums(), note = "Swordsman that needs no iron" },
                ["archer"] = new() { name = "Yeoman", range = 3, note = "Archer with range 3" },
            },
            building = new() { replaces = "workshop", name = "Guildhall", desc = "+2 production, +2 gold", yields = dataNums(("production", 2), ("gold", 2)) },
            cities = new() { "Ardenhold", "Westmarch", "Calder", "Thornwick", "Greywater", "Highmere", "Stonebridge", "Larkfield", "Eastwatch", "Brannoch", "Oldhaven", "Wynford" },
        },
        new()
        {
            id = "elves", name = "Sylvaren", adjective = "Sylvaren", color = "#2f7d5b", ink = "#f6f1e1", free = true, rule = "forest",
            ruleText = "Improvements and quarters are built inside forest and jungle, keep their yield, and the woods are never cleared; lumber camps make +1 gold. Units never catch jungle fever.",
            units = new()
            {
                ["skyrider"] = new() { name = "Eagle Rider", move = 6, strength = 44, note = "Flier with 6 moves" },
                ["scout"] = new() { name = "Warden", strength = 18, attacks = 2, note = "Scout with strength 18 that attacks twice" },
                ["crossbowman"] = new() { name = "Greenbow", forestBonus = 5, hidden = "forest", note = "Crossbowman: +5 in forest and unseen there unless adjacent" },
            },
            building = new() { replaces = "shrine", name = "Moonwell", desc = "+2 mana, +1 food per adjacent forest or jungle", yields = dataNums(("mana", 2)) },
            cities = new() { "Silvaren", "Lethiel", "Amberglade", "Thalanor", "Mistbough", "Eryndal", "Faelwood", "Nimrae", "Oakenspire", "Vaelis", "Starfall", "Lorewyn" },
        },
        new()
        {
            id = "dwarves", name = "Durn", adjective = "Durnish", color = "#c9a227", ink = "#2b2110", free = true, rule = "mountains",
            ruleText = "Units cross mountains, cities work them for 2 production, and mines can be dug in them.",
            units = new()
            {
                ["skyrider"] = new() { name = "Steam Gyrocopter", strength = 30, ranged = 40, range = 1, note = "Flier that shoots from the air" },
                ["spearman"] = new() { name = "Ironbreaker", defendBonus = 7, note = "Spearman with +7 when defending" },
                ["catapult"] = new() { name = "Thunder-ram", moveAndFire = true, note = "Catapult that may move and fire" },
            },
            building = new() { replaces = "foundry", name = "Deep forge", desc = "+4 production, +1 more per mine", yields = dataNums(("production", 4)) },
            cities = new() { "Karag Dûm", "Hammerdeep", "Grimhold", "Stonehelm", "Ironvault", "Durnhal", "Kazrak", "Anvilmar", "Brundir", "Emberhall", "Goldvein", "Thrumgar" },
        },
        new()
        {
            id = "orcs", name = "Gorrakh", adjective = "Gorrakhi", color = "#5d7d2a", ink = "#f3f7e4", free = false, rule = "restless",
            ruleText = "Cities ignore contentment, but lose 10% of yields if no Gorrakhi unit has fought for 25 turns. Every foe a Gorrakhi unit slays, raiders included, gives about a third of its cost in lore and as much in culture. Gorrakhi units never catch jungle fever.",
            units = new()
            {
                ["skyrider"] = new() { name = "Wyvern Rider", strength = 54, note = "Flier: hits hardest of the fliers" },
                ["horseman"] = new() { name = "Raider", freePillage = true, note = "Horseman that pillages without ending its move, for 50 gold" },
                ["warrior"] = new() { name = "Brute", strength = 28, upkeep = 0, note = "Warrior with strength 28 and no upkeep" },
            },
            building = new() { replaces = "barracks", name = "War pit", desc = "+2 production; units trained here start with 15 experience", yields = dataNums(("production", 2)) },
            cities = new() { "Gorrak", "Uzgul", "Skarn", "Mugdush", "Bloodtusk", "Drazh", "Krull", "Ashgor", "Vorgath", "Nazruk", "Thokk", "Grashna" },
        },
        new()
        {
            id = "darkelves", name = "Nyxari", adjective = "Nyxari", color = "#6b3fa0", ink = "#f6effb", free = false, rule = "manaUpkeep",
            ruleText = "Upkeep is paid in mana (85% of the gold cost), mana can rush production, and the capital makes +3 mana and +2 culture.",
            units = new()
            {
                ["skyrider"] = new() { name = "Nightwing", strength = 44, killHeal = 15, note = "Giant bat: heals 15 on a kill" },
                ["scout"] = new() { name = "Shade", hidden = "always", canPillage = true, note = "Scout seen only from an adjacent tile; may pillage" },
                ["warlock"] = new() { name = "Blood mage", killHeal = 15, note = "Warlock that heals 15 on a kill" },
            },
            building = new() { replaces = "library", name = "Black library", desc = "+3 lore, +1 mana", yields = dataNums(("lore", 3), ("mana", 1)) },
            cities = new() { "Vel Sharoth", "Nyxara", "Duskmere", "Ilythar", "Shadowfen", "Morvael", "Umbrath", "Zhaelin", "Nightspire", "Kaer Voss", "Sablehold", "Xyrene" },
        },
        new()
        {
            id = "lizardfolk", name = "Sszathi", adjective = "Sszathi", color = "#1f8a8a", ink = "#f1fbfb", free = false, rule = "amphibious",
            ruleText = "Land units cross coast and marsh freely without embarking. Cities work marsh for +1 food and +1 production, jungle for +1 production and reefs for +1 food. Units never catch jungle fever.",
            units = new()
            {
                ["skyrider"] = new() { name = "Skyfang", move = 6, strength = 46, note = "Pterosaur with 6 moves" },
                ["archer"] = new() { name = "Skink skirmisher", move = 3, note = "Archer with 3 moves" },
                ["swordsman"] = new() { name = "Saurian", strength = 40, needs = dataNums(), wetHeal = 10, note = "Swordsman with strength 40, no iron, heals 10 more in marsh or coast" },
            },
            building = new() { replaces = "granary", name = "Spawning pool", desc = "+2 food, +2 housing", yields = dataNums(("food", 2)), housing = 2 },
            cities = new() { "Sszathra", "Xlotl", "Tzunak", "Mirefang", "Quetzara", "Oxyl", "Itzapan", "Hssk", "Chotec", "Zlatan", "Teptoq", "Yaxil" },
        },
        new()
        {
            id = "halflings", name = "Hollin", adjective = "Hollish", color = "#d27a2c", ink = "#2a1808", free = false, rule = "hidden",
            ruleText = "Enemies see your cities, quarters and improvements only from within 2 tiles. Your soldiers have −3 strength. Every city makes +1 food and +1 gold.",
            units = new()
            {
                ["skyrider"] = new() { name = "War Balloon", strength = 24, ranged = 44, range = 2, move = 3, note = "Drifts over any land and drops stones from range 2" },
                ["archer"] = new() { name = "Slinger", cost = 30, range = 1, attacks = 2, note = "Archer costing 30 that attacks twice at range 1" },
                ["spearman"] = new() { name = "Bounder", move = 3, sight = 3, note = "Spearman with 3 moves that sees 3 tiles" },
            },
            building = new() { replaces = "tavern", name = "Burrow", desc = "+2 contentment, +2 housing", contentment = 2, housing = 2 },
            cities = new() { "Appledown", "Bramblewick", "Tuckhollow", "Puddleby", "Nettlecombe", "Mossford", "Little Barrow", "Hazelbank", "Cloverlea", "Underbough", "Willowmere", "Thistledown" },
        },
        new()
        {
            id = "drakkull", name = "Drakkull", adjective = "Drakkull", color = "#8e2b1a", ink = "#f0d29a", free = false, rule = "flight",
            ruleText = "Once Riding is known, train one flying Drake rider for each city within 2 tiles of a mountain, every city near a mountain makes +1 production and every city beside one +1 gold, and the capital makes +1 production and +2 lore. A volcano counts as a mountain, and its eruptions never touch a Drake rider.",
            units = new()
            {
                ["skyrider"] = new() { name = "Elder Drake", strength = 58, move = 4, cost = 150, note = "The greatest of the drakes" },
                ["drakerider"] = new() { name = "Drake rider", note = "Flying cavalry, strength 45: ignores terrain and zones of control. Costs mana." },
                ["scout"] = new() { name = "Skywatcher", sight = 4, note = "Scout that sees 4 tiles" },
            },
            building = new() { replaces = "barracks", name = "Eyrie", desc = "+1 mana, +3 production; raises the Drake rider limit by one", yields = dataNums(("mana", 1), ("production", 3)) },
            cities = new() { "Drakkmar", "Skyreach", "Vyrnhold", "Ashwing", "Talonspire", "Cindergard", "Wyrmrest", "Karthuun", "Emberclaw", "Stormeyrie", "Scalehaven", "Fyrnok" },
        },
        new()
        {
            id = "seaelves", name = "Nerethi", adjective = "Nerethi", color = "#2a5fa8", ink = "#eef6ff", free = false, rule = "tidal",
            ruleText = "Land units board and leave boats without ending their move and have +1 move at sea, and their ships are never stopped by reefs or pack ice. Cities work coast and ocean for +1 production. Sailing is known from the start. Cities not on the coast make 1 less food.",
            units = new()
            {
                ["skyrider"] = new() { name = "Storm Albatross", move = 6, strength = 42, sight = 4, note = "Flier with 6 moves and sight 4" },
                ["galley"] = new() { name = "Wavecutter", strength = 34, move = 5, sight = 3, note = "Galley with strength 34, 5 moves and sight 3" },
                ["spearman"] = new() { name = "Reefguard", shoreDefence = 6, wetHeal = 10, note = "Spearman: +6 defending beside water, heals 10 more on the coast" },
            },
            building = new() { replaces = "lighthouse", name = "Tidehall", desc = "+1 food on coast tiles, +1 food, +1 housing", yields = dataNums(("food", 1)) },
            cities = new() { "Nerethis", "Coralhythe", "Saltmere", "Ithalassa", "Pearlwatch", "Varennor", "Tidesong", "Shellhaven", "Aelmara", "Driftholm", "Wavecrest", "Lirion" },
        },
        new()
        {
            id = "ashari", name = "Ashari", adjective = "Ashari", color = "#b0447a", ink = "#fff0f6", free = false, rule = "caravan",
            ruleText = "Trade routes pay a quarter more gold and reach 3 tiles farther. Cities work desert for +1 food and +1 gold, and an oasis for +1 more gold. Walls cost half again as much.",
            units = new()
            {
                ["skyrider"] = new() { name = "Roc Rider", strength = 52, note = "A desert roc: strong in the air" },
                ["horseman"] = new() { name = "Dune strider", strength = 32, needs = dataNums(), note = "Horseman with strength 32 that needs no horses" },
                ["archer"] = new() { name = "Mirage archer", hidden = "desert", note = "Archer unseen in desert and oasis unless adjacent" },
            },
            building = new() { replaces = "bazaar", name = "Caravanserai", desc = "+3 gold, +1 housing", yields = dataNums(("gold", 3)), housing = 1 },
            cities = new() { "Qasirah", "Sunhollow", "Zarim", "Tal Sereth", "Dunefast", "Ombar", "Kesh Alun", "Glasswell", "Saffra", "Ishmeru", "Veyl Qadir", "Emberdune" },
        },
        new()
        {
            id = "rimeborn", name = "Rimeborn", adjective = "Rimeborn", color = "#9fc4dc", ink = "#12324a", free = false, rule = "giants",
            ruleText = "Melee and spear soldiers have +6 strength but cost a tenth more, and the capital makes +3 gold from the fur trade. Cities work tundra for +1 food and +1 production, and glacier for 1 food and 2 production. Units walk on glacier, and settlers can found cities on it.",
            units = new()
            {
                ["skyrider"] = new() { name = "Frost Owl", strength = 46, sight = 4, note = "Flier with sight 4" },
                ["warrior"] = new() { name = "Rimehand", strength = 24, note = "Warrior with strength 24 (30 with the giants' +6)" },
                ["catapult"] = new() { name = "Stonehurler", strength = 28, tech = "bronze", cityBonus = 10, note = "Catapult from Bronze working, strength 28, +10 against cities" },
            },
            building = new() { replaces = "walls", name = "Frostwall", desc = "Walls of 100 health that must fall before the city can be harmed, and a ranged strike; enemy units beside the city have 1 less move" },
            cities = new() { "Hrimvald", "Coldhearth", "Ysmark", "Glacierwatch", "Skarrfell", "Whitecairn", "Brynhald", "Eisholm", "Tundrin", "Snowmantle", "Grimfrost", "Holtvarn" },
        },
        new()
        {
            id = "barrowed", name = "Barrowed", adjective = "Barrowed", color = "#3d3d4a", ink = "#b8e0c0", free = false, rule = "undying",
            ruleText = "A fallen soldier gives its nearest city a third of its cost in production, and an enemy soldier dying beside one of theirs gives a tenth of its cost in mana. Soldiers heal only in their own land, on marsh or tundra, or beside a Mage. Cities grow on a quarter less food. Marsh and tundra, their misty moorland, give them +1 production, and their cities are never blighted.",
            units = new()
            {
                ["skyrider"] = new() { name = "Bone Vulture", strength = 44, killHeal = 15, note = "Heals 15 on a kill" },
                ["warrior"] = new() { name = "Risen", cost = 25, upkeep = 0, note = "Warrior costing 25 with no upkeep" },
                ["warlock"] = new() { name = "Bonecaller", raises = true, note = "Warlock: when an enemy soldier dies beside it, a Risen rises there (once a turn)" },
            },
            building = new() { replaces = "monument", name = "Ossuary", desc = "+2 culture, +2 mana", yields = dataNums(("culture", 2), ("mana", 2)) },
            cities = new() { "Cairnmoor", "Lastlight", "Mourne", "Ossaline", "Hushfold", "Graveholt", "Sorrowmere", "Pallidum", "Wanewatch", "Dirgeham", "Stillwater", "Cendre" },
        },
    }, x => x.id);
    public static readonly List<string> RACE_LIST = new() { "humans", "elves", "dwarves", "orcs", "darkelves", "lizardfolk", "halflings", "drakkull", "seaelves", "ashari", "rimeborn", "barrowed" };

    // ---------- the four later races ----------
    /// Nerethi: extra moves for their units at sea.
    public const int TIDAL_SEA_MOVE = 1;
    /// Ashari: trade routes pay this many times the gold and reach this much farther, and walls cost this many times as much.
    public const double CARAVAN_ROUTE_GOLD = 1.25;
    public const int CARAVAN_ROUTE_REACH = 3;
    public const double CARAVAN_WALL_COST = 1.5;
    /// Rimeborn: melee and spear soldiers' extra strength and cost.
    public const double GIANT_STRENGTH = 6;
    public const double GIANT_COST = 1.1;
    /// Barrowed: a fallen soldier gives its nearest city this share of its cost in production; an enemy dying beside one
    /// of theirs gives this share of its cost in mana; their cities need this share of the usual food to grow.
    public const double UNDYING_REFUND = 1.0 / 3;
    public const double UNDYING_MANA = 0.1;
    public const double UNDYING_GROWTH = 0.75;
    public static readonly List<string> FREE_TOWN_NAMES = new() { "Ashford", "Tolmar", "Brindle", "Kessa", "Oru", "Vantis", "Duneholt", "Marrow", "Sel", "Ibra", "Quay", "Thorne", "Pell", "Harrow", "Dunmoor", "Wend" };

    /// A unit's stats for a given race (null for free towns).
    public static UnitDef unitDefFor(string? race, string type)
    {
        var @base = UNITS[type];
        UnitOverride? over = null;
        if (!string.IsNullOrEmpty(race)) RACES[race].units.TryGetValue(type, out over);
        if (over == null) return giantsOf(race, @base);
        // { ...base, ...rest, type, note }
        var d = @base.Copy();
        d.name = over.name;
        if (over.cls != null) d.cls = over.cls;
        if (over.tier != null) d.tier = over.tier.Value;
        if (over.cost != null) d.cost = over.cost.Value;
        if (over.strength != null) d.strength = over.strength.Value;
        if (over.ranged != null) d.ranged = over.ranged.Value;
        if (over.range != null) d.range = over.range.Value;
        if (over.move != null) d.move = over.move.Value;
        if (over.sight != null) d.sight = over.sight.Value;
        if (over.needs != null) d.needs = over.needs;
        if (over.manaCost != null) d.manaCost = over.manaCost;
        if (over.upkeep != null) d.upkeep = over.upkeep.Value;
        if (over.manaUpkeep != null) d.manaUpkeep = over.manaUpkeep;
        if (over.upgradesTo != null) d.upgradesTo = over.upgradesTo;
        if (over.attacks != null) d.attacks = over.attacks;
        if (over.flying != null) d.flying = over.flying.Value;
        if (over.moveAndFire != null) d.moveAndFire = over.moveAndFire.Value;
        if (over.hidden != null) d.hidden = over.hidden;
        if (over.forestBonus != null) d.forestBonus = over.forestBonus;
        if (over.defendBonus != null) d.defendBonus = over.defendBonus;
        if (over.killHeal != null) d.killHeal = over.killHeal;
        if (over.wetHeal != null) d.wetHeal = over.wetHeal;
        if (over.freePillage != null) d.freePillage = over.freePillage.Value;
        if (over.hero != null) d.hero = over.hero.Value;
        if (over.aura != null) d.aura = over.aura;
        if (over.manaGift != null) d.manaGift = over.manaGift;
        if (over.cheapSpells != null) d.cheapSpells = over.cheapSpells.Value;
        if (over.delver != null) d.delver = over.delver.Value;
        if (over.canPillage != null) d.canPillage = over.canPillage.Value;
        if (over.shoreDefence != null) d.shoreDefence = over.shoreDefence;
        if (over.cityBonus != null) d.cityBonus = over.cityBonus;
        if (over.raises != null) d.raises = over.raises.Value;
        if (over.tech != null) d.tech = over.tech;
        d.type = type;
        d.note = over.note;
        return giantsOf(race, d);
    }
    /// The Rimeborn are giants: their melee and spear soldiers are stronger and dearer (heroes excepted).
    static UnitDef giantsOf(string? race, UnitDef d)
    {
        if (string.IsNullOrEmpty(race) || RACES[race].rule != "giants" || d.hero || (d.cls != "melee" && d.cls != "anticav")) return d;
        var g = d.Copy();
        g.strength += GIANT_STRENGTH;
        g.cost = Js.Round(g.cost * GIANT_COST);
        return g;
    }
    /// Whether a race may ever train this unit type.
    public static bool raceCanTrain(string race, string type) => (type != "drakerider" || race == "drakkull") && (!UNITS.TryGetValue(type, out var d) || d.onlyRace == null || d.onlyRace == race);
    /// A realm may field at most this many of its race's special unit at once (counting those in production).
    public const int SPECIAL_LIMIT = 2;
    public const double BLESS_STRENGTH = 5, CURSE_STRENGTH = 7, KINDLE_SHARE = 0.5;
    /// Archers, crossbows and ballistae shoot down fliers at this much more.
    public const double VS_FLIERS = 7;
    public const int BLESS_TURNS = 3, CURSE_TURNS = 3, KINDLE_TURNS = 5, REVEAL_TURNS = 2, REVEAL_RADIUS = 3, MIRAGE_TURNS = 3;

    /// A building's definition for a race, with the race's unique replacement applied.
    public static BuildingDef buildingDefFor(string? race, string id)
    {
        var @base = BUILDINGS[id];
        if (!string.IsNullOrEmpty(race) && RACES[race].rule == "caravan" && id == "walls")
        {
            // the Ashari trust in the open road, not in stone
            var w = @base.Copy(); w.cost = Js.Round(w.cost * CARAVAN_WALL_COST); return w;
        }
        if (string.IsNullOrEmpty(race) || RACES[race].building.replaces != id) return @base;
        // { ...base, ...rest, id }
        var rest = RACES[race].building;
        var d = @base.Copy();
        d.name = rest.name;
        d.desc = rest.desc;
        if (rest.cost != null) d.cost = rest.cost.Value;
        if (rest.tech != null) d.tech = rest.tech;
        if (rest.quarter != null) d.quarter = rest.quarter;
        if (rest.after != null) d.after = rest.after;
        if (rest.yields != null) d.yields = rest.yields;
        if (rest.housing != null) d.housing = rest.housing;
        if (rest.contentment != null) d.contentment = rest.contentment;
        if (rest.upkeep != null) d.upkeep = rest.upkeep.Value;
        if (rest.needsRiver != null) d.needsRiver = rest.needsRiver.Value;
        if (rest.needsMountain != null) d.needsMountain = rest.needsMountain.Value;
        d.id = id;
        return d;
    }

    public static readonly JsMap<MapSizeDef> MAP_SIZES = new()
    {
        ["duel"] = new() { w = 40, h = 26, players = 2, towns = 4, turns = 120, name = "Duel", dreadEvery = 2, ruinDread = 2 },
        ["small"] = new() { w = 56, h = 36, players = 4, towns = 7, turns = 160, name = "Small", dreadEvery = 3, ruinDread = 2 },
        ["standard"] = new() { w = 72, h = 46, players = 6, towns = 10, turns = 200, name = "Standard", dreadEvery = 3, ruinDread = 1 },
        ["large"] = new() { w = 88, h = 56, players = 8, towns = 14, turns = 250, name = "Large", dreadEvery = 4, ruinDread = 1 },
    };
}
