// Circles of Power and the shaping of the land: the spine of the wizard realm.
//
// A realm rises through five Circles. Each Circle is paid for in lore and also asks for land the realm has shaped, and it
// opens a whole tier of crafts (troops, buildings, quarters, spells) at once: the techs behind the old tree are still how
// the rules know what is open, but no one picks them any more. Every city slowly shapes the tiles it holds to its realm's
// school of magic, and the ground itself changes: a realm's power and its path can be read from the map.
namespace Meridian.Core;

public static partial class Engine
{
    public const int CIRCLE_MAX = 5;
    /// Lore that raising the realm to each Circle costs (the First is where every realm begins).
    public static readonly SortedDictionary<int, double> CIRCLE_COST = new() { [2] = 100, [3] = 600, [4] = 1000, [5] = 1500 };
    /// Shaped tiles a realm must hold to rise to each Circle.
    public static readonly SortedDictionary<int, int> CIRCLE_LAND = new() { [2] = 3, [3] = 10, [4] = 20, [5] = 30 };
    /// Shaped tiles a realm must hold to begin the Great Working (and Ascendancy).
    public const int ASCEND_LAND = 40;
    public static readonly string[] CIRCLE_NAMES = { "", "First Circle", "Second Circle", "Third Circle", "Fourth Circle", "Fifth Circle" };
    public static string circleName(int k) => CIRCLE_NAMES[Math.Clamp(k, 1, CIRCLE_MAX)];

    /// The realm's first path of magic: the one it chose, or until it chooses, the one its race leans to.
    public static string schoolOf(State s, int pid) => pid == NEUTRAL ? "life" : s.players[pid].school ?? AFFINITY.Get(s.players[pid].race, "life");
    /// True when a school is one of the realm's paths: the first, or the second taken at the Third Circle.
    public static bool onPath(State s, int pid, string school) => pid != NEUTRAL && (schoolOf(s, pid) == school || s.players[pid].school2 == school);
    public const int SECOND_PATH_CIRCLE = 3;
    public const string GONE_RESEARCH = "There is no research to choose: your realm rises through the Circles of Power";
    public const string GONE_CIVICS = "Traditions, governments and policy cards are no longer part of the realm";

    /// Why a realm cannot take this school as a path now, or null. The first path is chosen once, at any time; the second
    /// comes with the Third Circle and must differ from the first.
    public static string? pathBlock(State s, int pid, string? school)
    {
        if (school == null || !SCHOOL_BY_ID.ContainsKey(school)) return "No such school";
        var p = s.players[pid];
        if (p.school == null) return null;
        if (p.school2 != null) return "Your realm already walks two paths";
        if (p.circle < SECOND_PATH_CIRCLE) return $"A second path opens with the {circleName(SECOND_PATH_CIRCLE)}";
        if (p.school == school) return "Already your path";
        return null;
    }
    public static void choosePath(State s, int pid, string school)
    {
        var p = s.players[pid];
        bool first = p.school == null;
        if (first) p.school = school; else p.school2 = school;
        pushLog(s, first ? $"Your realm walks the path of {SCHOOL_BY_ID[school].name}: your cities shape the land to it" : $"Your realm takes a second path, {SCHOOL_BY_ID[school].name}: your cities shape every other tile to it", null, null, pid, false, "magic");
        foreach (var o in s.players) if (o.alive && o.id != pid && hasMet(s, o.id, pid)) pushNamed(s, o.id, "", $" walk the path of {SCHOOL_BY_ID[school].name}", pid, false);
    }
    /// What each path gives every city of a realm that walks it.
    public static readonly JsMap<(string yield, double n)> PATH_BOON = new() { ["life"] = ("food", 1), ["flame"] = ("production", 1), ["sight"] = ("lore", 1), ["shadow"] = ("mana", 1) };
    /// The realm's paths: one, or two from the Third Circle.
    public static List<string> pathsOf(State s, int pid) => pid == NEUTRAL ? new() : new[] { schoolOf(s, pid), s.players[pid].school2 }.Where((x) => x != null).Select((x) => x!).ToList();

    // ---------- Workings: shaping at will ----------
    /// Mana a Working (shaping a city's next tile at once) costs: more at each Circle.
    public static double shapeCost(State s, int pid) => 20 + 10 * s.players[pid].circle;
    public static string? shapeBlock(State s, int pid, City? c)
    {
        if (c == null || c.owner != pid) return "Not your city";
        var p = s.players[pid];
        if (p.shapedOn == s.turn) return "Your realm has shaped land at will this turn already";
        if (besieged(s, c)) return "A besieged city cannot shape its land";
        if (nextShape(s, c) < 0 && pushTarget(s, c) < 0) return "No land left to shape in its borders";
        double cost = shapeCost(s, pid);
        return p.mana < cost ? $"Needs {Js.Str(cost)} mana" : null;
    }
    /// A Working: the city shapes its next tile now, for mana.
    public static void shapeNow(State s, City c)
    {
        var p = s.players[c.owner];
        p.mana -= shapeCost(s, c.owner);
        p.shapedOn = s.turn;
        int i = nextShape(s, c);
        if (i < 0) { pushInto(s, c, pushTarget(s, c)); return; }
        string school = shapeSchool(s, c);
        shapeTile(s, i, school);
        if (school == "shadow") addDread(s, SHADOW_SHAPE_DREAD, c.owner, i % s.w, i / s.w);
        pushLog(s, $"{c.name} has shaped its land to {SCHOOL_BY_ID[school].name}", i % s.w, i / s.w, c.owner);
    }
    /// The school a city shapes its next tile to: with two paths, every other tile goes to the second.
    public static string shapeSchool(State s, City c)
    {
        var p = s.players[c.owner];
        if (p.school2 == null) return schoolOf(s, c.owner);
        int done = cityTiles(s, c).Count((i) => s.tiles[i].shaped != null);
        return done % 2 == 1 ? p.school2 : schoolOf(s, c.owner);
    }

    /// Every tech of this tier and below: what a realm at this Circle knows.
    public static IEnumerable<string> circleTechs(int k) => TECH_LIST.Where((t) => t.tier <= k).Select((t) => t.id);
    /// What rising to this Circle opens: the unlocks of its tier's techs.
    public static List<TechDef> circleOpens(int k) => TECH_LIST.Where((t) => t.tier == k).ToList();

    /// The Circle that opens a tech, as the rules name it: "the Third Circle".
    public static string circleOf(string tech) => "the " + circleName(TECHS[tech].tier);
    /// Gives a realm everything its Circle holds (techs it knew beyond it stay known).
    public static void grantCircle(State s, int pid, int k)
    {
        var p = s.players[pid];
        p.circle = Math.Max(p.circle, k);
        foreach (var id in circleTechs(k)) if (!p.techs.Contains(id)) p.techs.Add(id);
    }

    /// Tiles in this realm's borders that have been shaped (by anyone).
    public static int shapedCount(State s, int pid)
    {
        int n = 0;
        foreach (var t in s.tiles) if (t.shaped != null && t.city != null && cityById(s, t.city.Value)?.owner == pid) n++;
        return n;
    }

    /// Why a realm cannot rise to its next Circle yet, or null when it can.
    public static string? circleBlock(State s, int pid)
    {
        var p = s.players[pid];
        if (p.circle >= CIRCLE_MAX) return "The Fifth Circle is the last";
        int next = p.circle + 1;
        int land = shapedCount(s, pid);
        if (land < CIRCLE_LAND[next]) return $"Needs {CIRCLE_LAND[next]} shaped tiles ({land} so far)";
        if (p.lore < CIRCLE_COST[next]) return $"Needs {Js.Str(CIRCLE_COST[next])} lore ({Js.Str(Math.Floor(p.lore))} so far)";
        return null;
    }

    /// As a realm's turn begins: it rises a Circle once it has the lore and the land for it.
    public static void circleRound(State s, int pid)
    {
        var p = s.players[pid];
        if (circleBlock(s, pid) != null) return;
        int next = p.circle + 1;
        p.lore -= CIRCLE_COST[next];
        var before = p.techs.ToList();
        grantCircle(s, pid, next);
        pushLog(s, $"Your realm has risen to the {circleName(next)}: {string.Join(", ", circleOpens(next).Select((t) => t.name))} are open to you", null, null, pid, false, "research");
        foreach (var (res, tech) in RESOURCE_REVEAL) if (!before.Contains(tech) && p.techs.Contains(tech)) pushLog(s, $"{RESOURCE_NAME[res]} revealed: you can now see it on the map", null, null, pid, false, "discovery");
        // the others hear of it: a realm rising is news across the world
        foreach (var o in s.players) if (o.alive && o.id != pid && hasMet(s, o.id, pid)) pushNamed(s, o.id, "", $" have risen to the {circleName(next)}", pid);
    }

    // ---------- shaping ----------
    /// Shaping a city gathers each turn: 1, +2 with a Sanctum, +1 for every 4 of its people, +1 at the Third Circle and +1 at the Fifth.
    public static double shapePower(State s, City c)
    {
        if (c.owner == NEUTRAL) return 0;
        var p = s.players[c.owner];
        return 1 + (activeQuarter(c, "sanctum") ? 2 : 0) + Math.Floor(c.size / 4.0) + (p.circle >= 3 ? 1 : 0) + (p.circle >= 5 ? 1 : 0);
    }
    /// Shaping a city needs for its next tile: more for each tile it has shaped already.
    public static double shapeNeeded(State s, City c) => 8 + 3 * cityTiles(s, c).Count((i) => s.tiles[i].shaped != null);

    /// True when tile i can be shaped by its city.
    public static bool shapeable(State s, City c, int i)
    {
        var t = s.tiles[i];
        if (t.shaped != null || isWater(t) || t.terrain == "mountain" || t.terrain == "glacier") return false;
        return i != idx(s, c.x, c.y);
    }
    /// The tile a city shapes next: open ground first (where the land itself will change), then the nearest, then by index.
    public static int nextShape(State s, City c)
    {
        int best = -1; double bv = double.NegativeInfinity;
        foreach (int i in cityTiles(s, c))
        {
            if (!shapeable(s, c, i)) continue;
            var t = s.tiles[i];
            double v = -dist(s, c.x, c.y, i % s.w, i / s.w) + (t.improvement == null && t.quarter == null && t.wonder == null && t.resource == null ? 1.5 : 0);
            if (v > bv) { bv = v; best = i; }
        }
        return best;
    }
    /// Shapes tile i to a school: the ground changes where it is open, and the tile is marked either way.
    public static void shapeTile(State s, int i, string school)
    {
        var t = s.tiles[i];
        t.shaped = school;
        bool open = t.improvement == null && t.quarter == null && t.wonder == null && t.resource == null;
        switch (school)
        {
            case "life":
                if (t.terrain == "desert" && t.feature != "oasis") t.terrain = "plains";
                else if (t.terrain == "tundra") t.terrain = "plains";
                else if (t.terrain == "plains" && t.feature == null) t.terrain = "grassland";
                else if (t.terrain == "grassland" && open && (t.feature == null || t.feature == "ashfield" || t.feature == "marsh")) t.feature = "forest";
                if (t.feature == "ashfield") t.feature = null;
                break;
            case "flame":
                if (open && t.feature != "oasis") t.feature = "ashfield";
                break;
            case "shadow":
                if (open && !t.hills && t.feature != "oasis" && (t.feature == null || isWoods(t))) t.feature = "marsh";
                break;
            default: break; // Sight keeps the ground as it is and lights it
        }
    }
    /// As a realm's turn begins: each of its cities gathers shaping, and shapes a tile when it has enough.
    public static void shapeRound(State s, int pid)
    {
        var shaped = new List<City>();
        foreach (var c in s.cities.Where((c) => c.owner == pid).ToList())
        {
            if (besieged(s, c)) continue;
            c.shaping += shapePower(s, c);
            if (c.shaping < shapeNeeded(s, c)) continue;
            int i = nextShape(s, c);
            if (i < 0)
            {
                // its own land is all shaped: the shaping presses on into a weaker neighbour's borders
                int j = pushTarget(s, c);
                if (j < 0) { c.shaping = Math.Min(c.shaping, shapeNeeded(s, c)); continue; }
                c.shaping -= shapeNeeded(s, c);
                pushInto(s, c, j);
                continue;
            }
            c.shaping -= shapeNeeded(s, c);
            string school = shapeSchool(s, c);
            shapeTile(s, i, school);
            shaped.Add(c);
            // shadow on the land feeds the world's dread
            if (school == "shadow") addDread(s, SHADOW_SHAPE_DREAD, pid, i % s.w, i / s.w);
        }
        pushGroup(s, pid, shaped, (n) => $"{n} has shaped its land", (n, list) => $"{n} cities have shaped their land: {list}");
    }
    /// Shaped tiles a city's land must hold over a rival city's before it can press into that city's borders.
    public const int PUSH_LEAD = 2;
    /// Shaped tiles in a city's borders.
    public static int cityShaped(State s, City c) => cityTiles(s, c).Count((i) => s.tiles[i].shaped != null);
    /// The rival tile a city's shaped land presses into once its own is all shaped, or -1:
    /// unshaped open ground in another realm's borders, touching this city's shaped land, within 3 of it,
    /// not beside the rival city, with no quarter or wonder, held by a city with fewer shaped tiles.
    public static int pushTarget(State s, City c)
    {
        int mine = cityShaped(s, c);
        int best = -1; double bv = double.NegativeInfinity;
        foreach (int i in within(s, c.x, c.y, 3))
        {
            var t = s.tiles[i];
            if (t.city == null || t.city == c.id || t.shaped != null || t.quarter != null || t.wonder != null) continue;
            if (isWater(t) || t.terrain == "mountain" || t.terrain == "glacier") continue;
            var o = cityById(s, t.city.Value);
            if (o == null || o.owner == c.owner) continue;
            int x = i % s.w, y = i / s.w;
            if (dist(s, o.x, o.y, x, y) < 2) continue;
            if (!neighbors(s, i).Any((n) => s.tiles[n].city == c.id && s.tiles[n].shaped != null)) continue;
            if (cityShaped(s, o) + PUSH_LEAD > mine) continue;
            double v = -dist(s, c.x, c.y, x, y) * 2 + dist(s, o.x, o.y, x, y);
            if (v > bv) { bv = v; best = i; }
        }
        return best;
    }
    /// The city takes tile i from its rival and shapes it: both realms hear of it.
    public static void pushInto(State s, City c, int i)
    {
        var t = s.tiles[i];
        var o = cityById(s, t.city!.Value)!;
        t.city = c.id;
        string school = shapeSchool(s, c);
        shapeTile(s, i, school);
        if (school == "shadow") addDread(s, SHADOW_SHAPE_DREAD, c.owner, i % s.w, i / s.w);
        pushLog(s, $"The shaped land of {c.name} has pressed into the borders of {o.name}", i % s.w, i / s.w, c.owner);
        if (o.owner != NEUTRAL) pushLog(s, $"The shaped land of {c.name} has taken a tile from {o.name}: shape more of your own to hold it back", i % s.w, i / s.w, o.owner);
    }
    /// Dread each tile shaped to Shadow adds.
    public const double SHADOW_SHAPE_DREAD = 0.5;

    /// What a shaped tile adds to what it gives when worked: its school's own gift. (Its city also draws 1 mana for every 2
    /// shaped tiles in its borders, worked or not: see cityYields.)
    public static void shapedYield(Tile t, JsMap<double> y)
    {
        if (t.shaped == null) return;
        switch (t.shaped)
        {
            case "life": y["food"] += 1; break;
            case "flame": y["production"] += 1; break;
            case "sight": y["lore"] += 1; break;
            case "shadow": y["mana"] += 1; break;
        }
    }

    /// Tells every other realm, the first time a realm queues the Great Working, where it is being raised.
    public static void greatWorkingBegun(State s, City c)
    {
        string key = $"{Js.Str(c.owner)}:greatworking";
        if (s.warned.Contains(key)) return;
        s.warned.Add(key);
        pushLog(s, $"You have begun the Great Working in {c.name}: every realm knows of it", c.x, c.y, c.owner);
        foreach (var o in s.players) if (o.alive && o.id != c.owner) pushNamed(s, o.id, "", $" have begun the Great Working in {c.name}: if it is finished, they ascend and win", c.owner, true);
    }
}
