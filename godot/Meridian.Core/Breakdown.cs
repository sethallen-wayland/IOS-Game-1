// Where a realm's income comes from, line by line: the top bar's tooltips and the Reports panel read these, and the rule checks
// hold that the lines always add up to what income(), stockIncome(), stockDraw() and fame() give.
namespace Meridian.Core;

/// One kind of income taken apart: its lines (a label and an amount) that add up to `total`, and the same total by city.
/// A label that starts with "@" is a kind of line the interface names itself (@percent, @unitUpkeep, @buildingUpkeep,
/// @manaUpkeep, @heroGifts); every other label is the rules' own, as on the city panel.
public class IncomeBreakdown
{
    public string key = "";
    public double total;
    public List<Line> lines = new();
    /// Each city's share (its yield after percentages and rounding), largest first.
    public List<Line> byCity = new();
}
/// A strategic stock taken apart: what comes in (by city, and Armouries) and what is drawn (by unit type, and Foundries).
public class StockBreakdown
{
    public string key = "";
    public double income, draw;
    public List<Line> incomeLines = new(), drawLines = new();
}

public static partial class Engine
{
    /// The realm's gold, lore, culture and mana a turn, each taken apart into lines that add up to income().
    /// City lines of the same label are added together across the realm; what percentages and rounding change in each city
    /// is one line (@percent); upkeep and heroes' gifts follow.
    public static JsMap<IncomeBreakdown> incomeBreakdown(State s, int pid)
    {
        var cm = contentment(s, pid);
        var keys = new[] { "gold", "lore", "culture", "mana" };
        var res = new JsMap<IncomeBreakdown>();
        foreach (var k in keys) res[k] = new IncomeBreakdown { key = k };
        var pct = new JsMap<double>();
        foreach (var k in keys) pct[k] = 0;
        bool anyPercent = false;
        foreach (var c in s.cities)
        {
            if (c.owner != pid) continue;
            var y = cityYields(s, c, cm);
            if (y.percent != 0) anyPercent = true;
            foreach (var k in keys)
            {
                var b = res[k];
                double sum = 0;
                foreach (var l in y.lines[k])
                {
                    sum += l.n;
                    var have = b.lines.FirstOrDefault((x) => x.label == l.label);
                    if (have != null) have.n += l.n; else b.lines.Add(new Line(l.label, l.n));
                }
                pct[k] += y.total[k] - sum;
                if (y.total[k] != 0) b.byCity.Add(new Line(c.name, y.total[k]));
            }
        }
        foreach (var k in keys)
        {
            var b = res[k];
            b.lines = b.lines.Where((l) => l.n != 0).OrderByDescending((l) => Math.Abs(l.n)).ToList();
            if (pct[k] != 0) b.lines.Add(new Line(anyPercent ? "@percent" : "@rounding", pct[k]));
            b.byCity = b.byCity.OrderByDescending((l) => l.n).ToList();
        }
        // upkeep, as upkeep() reckons it: units (by corps size) and buildings in gold, units' mana upkeep in mana;
        // a realm that pays its upkeep in mana pays the gold share in mana instead
        double unitGold = 0, unitMana = 0, buildingGold = 0, gifts = 0;
        foreach (var u in s.units)
        {
            if (u.owner != pid) continue;
            var d = unitDef(s, u);
            gifts += d.manaGift ?? 0;
            if (u.bound != null) continue;
            unitGold += d.upkeep * (1 + u.corps); unitMana += (d.manaUpkeep ?? 0) * (1 + u.corps);
        }
        var race = raceOf(s, pid);
        foreach (var c in s.cities) if (c.owner == pid) foreach (var id in c.buildings) buildingGold += buildingDefFor(race, id).upkeep;
        if (gifts != 0) res["mana"].lines.Add(new Line("@heroGifts", gifts));
        if (ruleOf(s, pid) == "manaUpkeep")
        {
            if (unitGold + buildingGold != 0) res["mana"].lines.Add(new Line("@manaUpkeep", -Math.Ceiling((unitGold + buildingGold) * NYXARI_UPKEEP)));
        }
        else
        {
            if (unitGold != 0) res["gold"].lines.Add(new Line("@unitUpkeep", -unitGold));
            if (buildingGold != 0) res["gold"].lines.Add(new Line("@buildingUpkeep", -buildingGold));
        }
        if (unitMana != 0) res["mana"].lines.Add(new Line("@unitUpkeep", -unitMana));
        foreach (var k in keys) res[k].total = res[k].lines.Sum((l) => l.n);
        return res;
    }

    /// Each strategic stock taken apart: income by city (its worked deposits) and Armouries; draw by unit type and Foundries.
    /// The lines add up to stockIncome() and stockDraw().
    public static JsMap<StockBreakdown> stockBreakdown(State s, int pid)
    {
        var res = new JsMap<StockBreakdown>();
        foreach (var k in STRATEGICS) res[k] = new StockBreakdown { key = k };
        void add(List<Line> lines, string label, double n) { var l = lines.FirstOrDefault((x) => x.label == label); if (l != null) l.n += n; else lines.Add(new Line(label, n)); }
        foreach (var c in s.cities)
        {
            if (c.owner != pid) continue;
            foreach (int i in cityTiles(s, c))
            {
                var t = s.tiles[i];
                if (!string.IsNullOrEmpty(t.resource) && !t.pillaged && STRATEGICS.Contains(t.resource) && t.improvement == RESOURCE_IMPROVEMENT[t.resource] && resourceVisible(s, pid, t)) add(res[t.resource].incomeLines, c.name, 1);
            }
            if (c.buildings.Contains("armoury") && activeQuarter(c, "garrison"))
                foreach (var r in STRATEGICS) if (resourceVisible(s, pid, new Tile { terrain = "plains", resource = r })) add(res[r].incomeLines, $"{buildingDefFor(raceOf(s, pid), "armoury").name} ({c.name})", 1);
        }
        if (pid != NEUTRAL)
        {
            foreach (var u in s.units)
            {
                if (u.owner != pid || u.bound != null) continue;
                var d = unitDef(s, u);
                if (d.needs != null) foreach (var kv in d.needs) if (kv.Value > 0) add(res[kv.Key].drawLines, d.name, 1);
            }
            foreach (var c in s.cities) if (c.owner == pid && c.buildings.Contains("foundry") && activeQuarter(c, "forge")) add(res["iron"].drawLines, $"{buildingDefFor(raceOf(s, pid), "foundry").name} ({c.name})", 1);
        }
        foreach (var k in STRATEGICS)
        {
            var b = res[k];
            b.incomeLines = b.incomeLines.OrderByDescending((l) => l.n).ToList();
            b.drawLines = b.drawLines.OrderByDescending((l) => l.n).ToList();
            b.income = b.incomeLines.Sum((l) => l.n); b.draw = b.drawLines.Sum((l) => l.n);
        }
        return res;
    }

    /// Fame taken apart, as fameBreakdown() gives it, with the Eternal Forum's share as a last line; the lines add up to fame().
    /// Labels are keys: population, techs, quarters, buildings, conquest, awards, wonders, allies, policies, shadow, forum.
    public static List<Line> fameLines(State s, int pid)
    {
        var b = fameBreakdown(s, pid);
        var lines = new List<Line>
        {
            new("population", b.population), new("techs", b.techs), new("quarters", b.quarters), new("buildings", b.buildings), new("conquest", b.conquest),
            new("awards", b.awards), new("wonders", b.wonders), new("allies", b.allies), new("policies", b.policies), new("shadow", b.shadow),
        };
        double sum = lines.Sum((l) => l.n), all = fame(s, pid);
        if (all != sum) lines.Add(new Line("forum", all - sum));
        return lines;
    }
}
