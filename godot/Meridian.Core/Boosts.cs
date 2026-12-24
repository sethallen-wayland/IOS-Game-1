// Boosts: each tech and tradition not yet known has a deed that takes 40% off its cost once done. They are looked for as a
// realm's turn begins, from what stands in the world then, so no count of past events needs keeping.
namespace Meridian.Core;

public static partial class Engine
{
    public const double BOOST_SHARE = 0.4;
    /// What a realm holds, counted once a turn for the boost tests.
    public class BoostCtx
    {
        public State s = null!; public int pid; public Player p = null!;
        public List<City> cities = new();
        public Dictionary<string, int> improvements = new(), units = new(), buildings = new(), quarters = new();
        public int soldiers, promoted, wonders, size;
        public bool coastal, river, woods, hills;
        public int imp(string k) => improvements.GetValueOrDefault(k);
        public int unit(string k) => units.GetValueOrDefault(k);
        public int built(string k) => buildings.GetValueOrDefault(k);
        public int quarter(string k) => quarters.GetValueOrDefault(k);
        public bool metRealm => s.players.Any((o) => o.id != pid && o.alive && hasMet(s, pid, o.id));
        public bool metState => cityStates(s).Any((c) => c.state!.met.Contains(pid));
        public bool war => s.wars.Any((w) => w.a == pid || w.b == pid);
    }
    public static BoostCtx boostCtx(State s, int pid)
    {
        var x = new BoostCtx { s = s, pid = pid, p = s.players[pid] };
        x.cities = s.cities.Where((c) => c.owner == pid).ToList();
        foreach (var c in x.cities)
        {
            x.size = Math.Max(x.size, c.size);
            x.wonders += c.wonders?.Count ?? 0;
            foreach (var b in c.buildings) x.buildings[b] = x.buildings.GetValueOrDefault(b) + 1;
            foreach (var q in c.quarters) if (!q.pillaged) x.quarters[q.type] = x.quarters.GetValueOrDefault(q.type) + 1;
            var ct = s.tiles[idx(s, c.x, c.y)];
            if (ct.river) x.river = true;
            foreach (int n in neighbors(s, idx(s, c.x, c.y)))
            {
                var t = s.tiles[n];
                if (isWater(t)) x.coastal = true;
                if (isWoods(t)) x.woods = true;
                if (t.hills || t.terrain == "mountain") x.hills = true;
            }
            foreach (int i in cityTiles(s, c)) { var t = s.tiles[i]; if (t.improvement != null && !t.pillaged) x.improvements[t.improvement] = x.improvements.GetValueOrDefault(t.improvement) + 1; }
        }
        foreach (var u in s.units)
        {
            if (u.owner != pid) continue;
            x.units[u.type] = x.units.GetValueOrDefault(u.type) + 1;
            if (!isCivilian(u)) x.soldiers++;
            if (u.promos.Count > 0) x.promoted++;
        }
        return x;
    }
    static (string id, string text, Func<BoostCtx, bool> test) bst(string id, string text, Func<BoostCtx, bool> test) => (id, text, test);
    /// The deed for each tech and tradition, and how it is told.
    public static readonly List<(string id, string text, Func<BoostCtx, bool> test)> BOOSTS = new()
    {
        // techs
        bst("farming", "Grow a city to size 3", (x) => x.size >= 3),
        bst("herding", "Hold 2 cities", (x) => x.cities.Count >= 2),
        bst("mining", "Found a city beside hills or mountains", (x) => x.hills),
        bst("foraging", "Found a city beside woodland", (x) => x.woods),
        bst("sailing", "Found a city on the coast", (x) => x.coastal),
        bst("runes", "Meet another realm", (x) => x.metRealm),
        bst("woodcraft", "Build 2 camps", (x) => x.imp("camp") >= 2),
        bst("rites", "Meet a city-state", (x) => x.metState),
        bst("wheel", "Hold 3 cities", (x) => x.cities.Count >= 3),
        bst("bronze", "Build a mine", (x) => x.imp("mine") >= 1),
        bst("archery", "Have 4 soldiers", (x) => x.soldiers >= 4),
        bst("masonry", "Build a quarry", (x) => x.imp("quarry") >= 1),
        bst("trade", "Meet a city-state and another realm", (x) => x.metState && x.metRealm),
        bst("riding", "Build a pasture", (x) => x.imp("pasture") >= 1),
        bst("storytelling", "Grow a city to size 5", (x) => x.size >= 5),
        bst("shipbuilding", "Build 2 fishing boats", (x) => x.imp("boats") >= 2),
        bst("irrigation", "Build 3 farms", (x) => x.imp("farm") >= 3),
        bst("ironworking", "Hold iron in your stocks", (x) => x.p.stock.Get("iron", 0) > 0),
        bst("engineering", "Build Walls", (x) => x.built("walls") >= 1),
        bst("guilds", "Build a Market quarter", (x) => x.quarter("market") >= 1),
        bst("scholarship", "Build a Library", (x) => x.built("library") >= 1),
        bst("enchanting", "Learn 3 spells", (x) => x.p.spells.Count >= 3),
        bst("drill", "Have 6 soldiers", (x) => x.soldiers >= 6),
        bst("cartography", "Build a Harbour quarter", (x) => x.quarter("harbour") >= 1),
        bst("brewing", "Build a Granary", (x) => x.built("granary") >= 1),
        bst("steel", "Build a Forge quarter", (x) => x.quarter("forge") >= 1),
        bst("siegecraft", "Have a Catapult while at war", (x) => x.war && x.unit("catapult") >= 1),
        bst("crossbows", "Have 3 Archers", (x) => x.unit("archer") >= 3),
        bst("banking", "Bank 200 gold", (x) => x.p.gold >= 200),
        bst("academies", "Build a College", (x) => x.built("college") >= 1),
        bst("starmetal", "Build 3 mines", (x) => x.imp("mine") >= 3),
        bst("navigation", "Have 2 Galleys", (x) => x.unit("galley") >= 2),
        bst("theatre", "Build a Plaza quarter", (x) => x.quarter("plaza") >= 1),
        bst("plate", "Hold starmetal in your stocks", (x) => x.p.stock.Get("starmetal", 0) > 0),
        bst("arcana", "Learn 6 spells", (x) => x.p.spells.Count >= 6),
        bst("foundries", "Build a Workshop", (x) => x.built("workshop") >= 1),
        bst("greathalls", "Build a Theatre", (x) => x.built("theatre") >= 1),
        bst("ballistics", "Have a Trebuchet", (x) => x.unit("trebuchet") >= 1),
        bst("admiralty", "Build a Lighthouse", (x) => x.built("lighthouse") >= 1),
        bst("tactics", "Have 4 promoted units", (x) => x.promoted >= 4),
        bst("loreofages", "Build 2 Colleges", (x) => x.built("college") >= 2),
        bst("carpentry", "Build 2 lumber camps", (x) => x.imp("lumbercamp") >= 2),
        bst("mathematics", "Build an Academy quarter", (x) => x.quarter("academy") >= 1),
        bst("herbalism", "Grow a city beside woodland to size 4", (x) => x.woods && x.size >= 4),
        bst("coinage", "Bank 100 gold", (x) => x.p.gold >= 100),
        bst("stirrups", "Have 2 Horsemen", (x) => x.unit("horseman") >= 2),
        bst("barding", "Hold horses and iron in your stocks", (x) => x.p.stock.Get("horses", 0) > 0 && x.p.stock.Get("iron", 0) > 0),
        bst("horsearchery", "Have a Horseman and an Archer", (x) => x.unit("horseman") >= 1 && x.unit("archer") >= 1),
        bst("searaiding", "Have a Galley and a Harbour quarter", (x) => x.unit("galley") >= 1 && x.quarter("harbour") >= 1),
        bst("astronomy", "Build 2 Academy quarters", (x) => x.quarter("academy") >= 2),
        bst("bastions", "Build Walls in 3 cities", (x) => x.built("walls") >= 3),
        bst("chivalry", "Have 2 Knights", (x) => x.unit("knight") >= 2),
        bst("thunderpowder", "Have 2 Trebuchets", (x) => x.unit("trebuchet") >= 2),
        bst("deephulls", "Have 2 Longships", (x) => x.unit("longship") >= 2),
        bst("logistics", "Have 12 soldiers", (x) => x.soldiers >= 12),
        bst("aeries", "Build an Observatory", (x) => x.built("observatory") >= 1),
        // traditions
        bst("codeoflaws", "Hold 2 cities", (x) => x.cities.Count >= 2),
        bst("craftsmanship", "Build 3 improvements", (x) => x.improvements.Values.Sum() >= 3),
        bst("oraltradition", "Grow a city to size 3", (x) => x.size >= 3),
        bst("foreigntrade", "Meet a city-state", (x) => x.metState),
        bst("statecraft", "Hold 4 cities", (x) => x.cities.Count >= 4),
        bst("militarytraining", "Have 5 soldiers", (x) => x.soldiers >= 5),
        bst("mysticism", "Learn 2 spells", (x) => x.p.spells.Count >= 2),
        bst("commercecharter", "Run a trade route", (x) => routesOf(x.s, x.pid).Count >= 1),
        bst("recordedhistory", "Learn 8 techs", (x) => x.p.techs.Count >= 8),
        bst("feudalism", "Build Walls in 2 cities", (x) => x.built("walls") >= 2),
        bst("siegedoctrine", "Be at war", (x) => x.war),
        bst("guildlaw", "Build 2 Market quarters", (x) => x.quarter("market") >= 2),
        bst("dramapoetry", "Build a Plaza quarter", (x) => x.quarter("plaza") >= 1),
        bst("diplomaticservice", "Be friends or allies with a city-state", (x) => cityStates(x.s).Any((c) => standing(x.s, c, x.pid) != "none")),
        bst("imperium", "Hold 8 cities", (x) => x.cities.Count >= 8),
        bst("mercantilism", "Run 3 trade routes", (x) => routesOf(x.s, x.pid).Count >= 3),
        bst("higharcana", "Learn 6 spells", (x) => x.p.spells.Count >= 6),
        bst("bureaucracy", "Hold 6 cities", (x) => x.cities.Count >= 6),
        bst("grandstrategy", "Have 6 promoted units", (x) => x.promoted >= 6),
        bst("enlightenment", "Hold 2 wonders", (x) => x.wonders >= 2),
    };
    public static readonly Dictionary<string, (string text, Func<BoostCtx, bool> test)> BOOST_BY_ID = BOOSTS.ToDictionary((b) => b.id, (b) => (b.text, b.test));
    /// The tech each race starts with boosted: its own way in.
    public static readonly Dictionary<string, string> RACE_BOOST = new()
    {
        ["humans"] = "trade", ["elves"] = "archery", ["dwarves"] = "masonry", ["orcs"] = "bronze", ["darkelves"] = "enchanting", ["lizardfolk"] = "irrigation",
        ["halflings"] = "brewing", ["drakkull"] = "riding", ["seaelves"] = "cartography", ["ashari"] = "guilds", ["rimeborn"] = "drill", ["barrowed"] = "rites",
    };
    public static bool boosted(State s, int pid, string id) => pid != NEUTRAL && s.players[pid].boosts.Contains(id);
    /// Lore a tech costs this realm: 40% less once boosted.
    /// What a boost takes off: half with the Hall of Records.
    public static double boostShare(State s, int pid) => hasWonder(s, pid, "records") ? RECORDS_BOOST_SHARE : BOOST_SHARE;
    public static double techCostFor(State s, int pid, string id) => Js.Round(techCost(id) * (boosted(s, pid, id) ? 1 - boostShare(s, pid) : 1));
    public static double traditionCostFor(State s, int pid, string id) => Js.Round(traditionCost(id) * (boosted(s, pid, id) ? 1 - boostShare(s, pid) : 1));
    public const double RECORDS_BOOST_SHARE = 0.5;
    /// As a realm's turn begins: every deed done for a tech or tradition not yet known boosts it.
    public static void boostRound(State s, int pid)
    {
        var p = s.players[pid];
        BoostCtx? x = null;
        var techs = new List<string>(); var trads = new List<string>();
        foreach (var (id, _, test) in BOOSTS)
        {
            bool trad = TRADITIONS.ContainsKey(id);
            // techs come with the Circles now: only traditions are boosted
            if (!trad) continue;
            if (p.boosts.Contains(id) || (trad ? p.traditions.Contains(id) : p.techs.Contains(id))) continue;
            x ??= boostCtx(s, pid);
            if (!test(x)) continue;
            p.boosts.Add(id);
            (trad ? trads : techs).Add(trad ? TRADITIONS[id].name : TECHS[id].name);
        }
        // a research ally of long standing shares what it knows (no longer: techs come with the Circles)
        foreach (var (o, lv) in alliesOf(s, pid, "research").Where((_) => false))
        {
            if (lv < 2) continue;
            foreach (var t in s.players[o].techs)
                if (!p.techs.Contains(t) && !p.boosts.Contains(t) && TECHS.ContainsKey(t)) { p.boosts.Add(t); techs.Add(TECHS[t].name); }
        }
        if (techs.Count > 0) pushLog(s, $"Insight: {string.Join(", ", techs)} {(techs.Count == 1 ? "costs" : "cost")} 40% less lore", null, null, pid);
        if (trads.Count > 0) pushLog(s, $"Inspiration: {string.Join(", ", trads)} {(trads.Count == 1 ? "costs" : "cost")} 40% less culture", null, null, pid);
    }
}
