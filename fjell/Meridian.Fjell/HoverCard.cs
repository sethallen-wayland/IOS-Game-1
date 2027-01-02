// The tile hover card (after the Godot game's HoverCard.cs): when the pointer rests on an explored tile for a moment, a small
// card beside it says what the tile is, what it yields, whose it is and which city works it, what stands and walks on it,
// and what it costs to enter. It goes when the pointer moves to another tile, a button is pressed or the pointer is over
// the interface. A realm the player has not met is never named.
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Fjell;

public sealed partial class Game
{
    int hoverTile = -1; double hoverSince;
    static readonly Dictionary<string, string> TerrainName = new()
    {
        ["grassland"] = "Grassland", ["plains"] = "Plains", ["desert"] = "Desert", ["tundra"] = "Tundra", ["mountain"] = "Mountain", ["coast"] = "Coast",
        ["ocean"] = "Ocean", ["glacier"] = "Glacier", ["packice"] = "Pack ice",
    };
    static readonly Dictionary<string, string> FeatureName = new()
    {
        ["forest"] = "Forest", ["marsh"] = "Marsh", ["jungle"] = "Jungle", ["oasis"] = "Oasis", ["ashfield"] = "Ashfield", ["reef"] = "Reef", ["blightmoor"] = "Blightmoor",
    };
    static readonly string[] YieldKeys = { "food", "production", "gold", "lore", "culture", "mana" };

    void DrawHoverCard()
    {
        int? at = !leftDown && !OverUi(mx, my) && TileAt(mx, my) is (int x, int y) ? idx(s, x, y) : null;
        if (at != hoverTile) { hoverTile = at ?? -1; hoverSince = time; }
        if (hoverTile < 0 || time - hoverSince < 0.45 || !sight.Known(hoverTile) || attackPreviewShown) return;
        int i = hoverTile; var t = s.tiles[i];
        bool inSight = sight.Seen(i), veiled = sight.Veiled(i);
        var lines = new List<(string text, int face, Rgba col)>();
        string? res = t.resource != null && resourceVisible(s, sight.player, t) ? RESOURCE_NAME[t.resource] : null;
        lines.Add((string.Join(" · ", new[] { t.volcano ? "Volcano" : TerrainName.GetValueOrDefault(t.terrain, t.terrain), t.hills ? "Hills" : null,
            t.feature != null ? FeatureName.GetValueOrDefault(t.feature, t.feature) : null, res }.Where(v => v != null)), fontBody, Ink));
        if (!inSight) lines.Add(("Not in sight: as last seen", fontSmall, Ink2));
        if (t.shaped != null) lines.Add(($"Shaped by {t.shaped} magic", fontSmall, Ink2));
        var yl = tileYieldAt(s, sight.player, i);
        var ys = YieldKeys.Where(k => yl.Get(k, 0) != 0).Select(k => $"{yl.Get(k, 0):0} {k}").ToList();
        lines.Add((ys.Count > 0 ? string.Join("  ·  ", ys) : "No yield", fontSmall, Gold));
        var city = sight.CityShown(i);
        int? o = veiled ? null : tileOwner(s, t);
        var owner = new List<string> { o is int ow ? (ow == sight.player ? "Your land" : Cap(knownName(s, sight.player, ow)) + "'s land") : "Unclaimed" };
        if (!veiled && t.city is int lc && cityById(s, lc) is City lands && lands.id != city?.id)
        {
            owner.Add($"in {lands.name}'s borders");
            if (lands.owner == sight.player) owner.Add(cityYields(s, lands).worked.Contains(i) ? $"worked by {lands.name}" : "not worked");
        }
        if (city != null) owner.Add(city.name);
        lines.Add((string.Join(" · ", owner), fontSmall, Ink2));
        var built = new[]
        {
            !veiled && t.improvement != null && IMPROVEMENTS.TryGetValue(t.improvement, out var im) ? im.name + (t.pillaged ? " (pillaged)" : "") : null,
            !veiled && t.quarter != null && QUARTERS.TryGetValue(t.quarter, out var qd) ? qd.name + (t.pillaged ? " (pillaged)" : "") : null,
            !veiled && t.wonder != null && WONDER_BY_ID.TryGetValue(t.wonder, out var wd) && wd != null ? wd.name : null,
            t.river ? "River" : null, t.road ? "Road" : null, t.ruin ? "Ruin" : null, t.lair ? "Lair" : null,
        }.Where(v => v != null).ToList();
        if (built.Count > 0) lines.Add((string.Join(" · ", built), fontSmall, Ink));
        if (inSight)
            foreach (var u in s.units.Where(u => idx(s, u.x, u.y) == i && u.carrier == null && (sight.reveal || canSeeUnit(s, sight.player, u))))
            {
                string side = u.owner == sight.player ? "Yours" : u.owner < 0 ? "Wild" : Cap(knownName(s, sight.player, u.owner));
                { var ud = unitDef(s, u); string str = ud.strength > 0 ? $", strength {ud.strength:0}" + (ud.ranged > 0 ? $"/{ud.ranged:0}" : "") : ""; lines.Add(($"{side}: {ud.name}{str}, health {u.hp:0}", fontSmall, u.owner == sight.player ? Ink : Bad)); }
            }
        double? cost = null;
        try
        {
            Unit mover = selUnit is int su && unitById(s, su) is Unit sel && sel.owner == sight.player && sel.carrier == null ? sel : new Unit { owner = sight.player, type = "warrior", x = i % s.w, y = i / s.w };
            cost = stepCost(s, mover, unitDef(s, mover), i, i)?.cost;
        }
        catch (Exception) { }
        lines.Add((cost == null ? "Cannot be entered" : $"Costs {cost:0.#} move{(cost == 1 ? "" : "s")} to enter" + (t.road ? " (less on the road)" : ""), fontSmall, Ink2));

        float w = Math.Max(240, lines.Max(l => Eng.Width(l.text, l.face)) + 28), h = 14 + lines.Sum(l => Eng.LineHeight(l.face) + 2) + 6;
        float x0 = mx + 20, y0 = my + 22;
        float right = selCity != null || magicOpen || realmsOpen ? scrW - 416 - 8 : scrW - 8;   // clear of a panel down the right side
        if (x0 + w > right) x0 = mx - w - 14;
        if (y0 + h > scrH - 8) y0 = scrH - h - 8;
        Eng.Glow(x0, y0, w, h, 10, new Rgba(0, 0, 0, 0.35f));
        Eng.Box(x0, y0, w, h, 8, new Rgba(0.08f, 0.08f, 0.09f, 0.96f));
        Eng.Ring(x0, y0, w, h, 8, 1, Edge);
        float cy = y0 + 10;
        foreach (var (text, face, col) in lines) { cy += Eng.LineHeight(face); Eng.Text(x0 + 14, cy - 4, text, face, col); cy += 2; }
    }
}
