// The tile hover card (ui-map): after the pointer rests on an explored tile of the map for a moment, a small card beside it says
// what the tile is, what it yields, whose it is and which city works it, what stands and walks on it, what it costs to enter, and
// what the lens on makes of it. It goes when the pointer leaves the tile or the map, or a button is pressed.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

/// The hover card's settings.
public static class HoverCard
{
    /// How long the pointer must rest on a tile before the card shows, in milliseconds (a profile setting another worker wires).
    public static int DelayMs = 400;
}

public partial class MatchScreen
{
    PanelContainer? hoverCard; VBoxContainer hoverBody = null!;
    /// Where the pointer is on the map (in the map's own units), since when it rests there, and whether it is over the map at all.
    Vector2 hoverAt; double hoverSince; bool hoverInside, hoverDown;
    int hoverTile = -1;
    /// The card was put up by a test step (hovercard:x,y): it stays until the pointer moves.
    bool hoverHeld;
    /// The tile the card is about, or -1 while it is hidden: for tests.
    public int HoverTile => hoverCard?.Visible == true ? hoverTile : -1;

    void BuildHoverCard()
    {
        hoverCard = new PanelContainer { Name = "hovercard", Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        hoverCard.AddThemeStyleboxOverride("panel", Ui.Grim ? Ui.Frame("plate", new Color(Ui.Card, 0.97f), Ui.Trim, 8, 1, 11, 8, 6) : Shadowed(Ui.Box(new Color(Ui.Card, 0.97f), Ui.Trim, 8, 1, 11, 8), 6));
        hoverBody = Ui.Col(3); hoverBody.CustomMinimumSize = new Vector2(Ui.Px(240), 0); hoverBody.MouseFilter = MouseFilterEnum.Ignore;
        hoverCard.AddChild(hoverBody);
        AddChild(hoverCard);
    }
    /// Listens to the map for the pointer (called each time a map is made).
    void HookHover()
    {
        var node = Map.Node;
        Map.TileHovered += (x, y) => { if (idx(s, x, y) != hoverTile) HideHover(); hoverSince = Now; };
        node.GuiInput += (e) =>
        {
            if (e is InputEventMouseMotion mm)
            {
                hoverAt = mm.Position; hoverInside = true; hoverSince = Now;
                hoverDown = mm.ButtonMask != 0;
                if (hoverDown) HideHover();
                else if (hoverCard?.Visible == true) { var (x, y) = Map.TileAt(mm.Position); if (idx(s, x, y) != hoverTile) HideHover(); }
            }
            else if (e is InputEventMouseButton mb && mb.ButtonIndex is MouseButton.Left or MouseButton.Right or MouseButton.Middle)
            {
                hoverDown = mb.Pressed; hoverSince = Now; HideHover();
            }
        };
        node.MouseEntered += () => { hoverInside = true; hoverSince = Now; };
        node.MouseExited += () => { hoverInside = false; HideHover(); };
    }
    void HideHover() { hoverHeld = false; if (hoverCard != null && hoverCard.Visible) hoverCard.Visible = false; }

    /// Every frame: shows the card once the pointer has rested long enough on the map.
    void ProcessHover()
    {
        if (hoverCard == null || hoverHeld) return;
        bool can = hoverInside && !hoverDown && !overlay.Visible && alive && pinPlacing == null;
        if (!can) { HideHover(); return; }
        if (hoverCard.Visible || Now - hoverSince < HoverCard.DelayMs) return;
        var (x, y) = Map.TileAt(hoverAt);
        ShowHoverAt(idx(s, x, y), hoverAt);
    }

    /// Shows the card for a tile at a tile's place on the map (for tests: `hovercard:x,y`). False on an unexplored tile.
    public bool ShowHoverCard(int x, int y)
    {
        hoverAt = Map.TileToScreen(x, y);
        bool ok = ShowHoverAt(idx(s, x, y), hoverAt);
        hoverHeld = ok;
        return ok;
    }

    bool ShowHoverAt(int i, Vector2 at)
    {
        if (hoverCard == null) return false;
        var p = s.players[ME];
        if (!Map.Reveal && (i >= p.explored.Count || p.explored[i] == 0)) { HideHover(); hoverTile = -1; return false; }
        hoverTile = i;
        Ui.Fill(hoverBody, HoverLines(i));
        hoverCard.Visible = true;
        hoverCard.Size = Vector2.Zero;
        var size = hoverCard.GetCombinedMinimumSize();
        var pos = Map.Node.Position + at + new Vector2(Ui.Px(18), Ui.Px(20));
        if (pos.X + size.X > Size.X - Ui.Px(8)) pos.X = Map.Node.Position.X + at.X - size.X - Ui.Px(14);
        if (pos.Y + size.Y > Size.Y - Ui.Px(8)) pos.Y = Size.Y - size.Y - Ui.Px(8);
        hoverCard.Position = new Vector2(Math.Max(Ui.Px(4), pos.X), Math.Max(Ui.Px(4), pos.Y));
        hoverCard.Size = size;
        return true;
    }

    /// What the card says about a tile, as the person's realm knows it.
    IEnumerable<Control?> HoverLines(int i)
    {
        var t = s.tiles[i];
        bool concealed = hidden != null && hidden[i] != 0;
        bool inSight = Map.Reveal || (i < vis.Length && vis[i] != 0);
        var shown = concealed ? new Tile { terrain = t.terrain, hills = t.hills, feature = t.feature, river = t.river, resource = t.resource, road = t.road, pillaged = t.pillaged, city = t.city, ruin = t.ruin, lair = t.lair } : t;
        string? res = t.resource != null && resourceVisible(s, ME, t) ? RESOURCE_NAME[t.resource] : null;
        string name = string.Join(" · ", new[] { t.volcano ? T.match.volcano : T.match.terrain.GetValueOrDefault(t.terrain, t.terrain), t.hills ? T.match.hills : null, t.feature != null ? T.match.feature.GetValueOrDefault(t.feature, t.feature) : null, res }.Where((x) => Y(x)));
        var head = Ui.Text(name, 14.5, Ui.Ink, 700, true, false); head.MouseFilter = MouseFilterEnum.Ignore;
        yield return head;
        if (!inSight) yield return Ui.Text(T.mapx.fogged, 11.5, Ui.Ink2, 400, false, false);

        // the yields, as on the yields lens
        var y = concealed ? tileYield(s, ME, shown) : tileYieldAt(s, ME, i);
        var row = Ui.Row(10); row.Name = "hover-yields";
        foreach (string k in YIELDS) if (y.Get(k, 0) != 0) row.AddChild(Ui.Chip(k, N(y[k]), T.match.yieldName[k], null, 13, 15));
        if (row.GetChildCount() == 0) row.AddChild(Ui.Text(T.mapx.noYield, 12.5, Ui.Ink2, 400, false, false));
        yield return row;

        // whose it is, and which city works it
        var city = cityAtI(s, i);
        int? o = concealed ? null : tileOwner(s, t);
        var owner = new List<string> { o == null ? T.match.unowned : T.match.owner(raceName(o.Value)) };
        if (!concealed && t.city != null && cityById(s, t.city.Value) is City lands && lands.id != city?.id)
        {
            owner.Add(T.mapx.inBorders(lands.name));
            if (lands.owner == ME) owner.Add(cityYields(s, lands).worked.Contains(i) ? T.mapx.workedBy(lands.name) : T.mapx.notWorked);
        }
        if (city != null && !concealed) owner.Add(city.name);
        yield return Ui.Text(string.Join(" · ", owner), 12.5, Ui.Ink2, 400, false, false);

        // what is built here, and the river and road
        var built = new[]
        {
            !concealed && t.improvement != null ? $"{IMPROVEMENTS[t.improvement].name}{(t.pillaged ? $" ({T.match.pillaged})" : "")}" : null,
            !concealed && t.quarter != null ? $"{QUARTERS[t.quarter].name}{(t.pillaged ? $" ({T.match.pillaged})" : "")}" : null,
            !concealed && t.wonder != null && WONDER_BY_ID.TryGetValue(t.wonder, out var wd) && wd != null ? wd.name : null,
            t.river ? T.match.river : null, t.road ? T.match.road : null, t.lair ? T.match.key.lair : null,
        }.Where((x) => Y(x)).ToList();
        if (built.Count > 0) yield return Ui.Text(string.Join(" · ", built), 12.5, Ui.Ink, 400, false, false);

        // who stands here
        if (inSight)
            foreach (var u in s.units.Where((u) => idx(s, u.x, u.y) == i && u.carrier == null && (Map.Reveal || canSeeUnit(s, ME, u))))
            {
                var (bg, _) = teamColours(u.owner);
                var dot = new ColorRect { Color = bg, CustomMinimumSize = new Vector2(Ui.Px(8), Ui.Px(8)), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
                yield return Ui.Row(6, dot, Ui.Text(T.mapx.unitLine(unitSide(u), unitDef(s, u).name, u.hp), 12.5, u.owner == ME ? Ui.Ink : hostile(s, u.owner, ME) ? Ui.Warn : Ui.Ink, 600, false, false));
            }

        // what it costs to enter: for the selected unit of the person's, else for a soldier on foot
        double? cost = MoveCost(i);
        yield return Ui.Text(cost == null ? T.mapx.impassable : T.mapx.moveCost(cost.Value) + (t.road ? $" · {T.mapx.roadMove}" : ""), 12, Ui.Ink2, 400, false, false);

        // the lens's word on it
        if (lens.mode != null)
        {
            var lines = LensLines(i);
            if (lines.Count > 0)
            {
                yield return Ui.Rule();
                foreach (var l in lines) yield return Ui.Text(l, 12.5, Ui.Lit, 600, false, false);
            }
        }
    }
    double? MoveCost(int i)
    {
        try
        {
            Unit u = sel?.kind == "unit" && unitById(s, sel.id) is Unit su && su.owner == ME && su.carrier == null ? su : new Unit { owner = ME, type = "warrior", x = i % s.w, y = i / s.w };
            var d = unitDef(s, u);
            var c = stepCost(s, u, d, i, i);
            return c?.cost;
        }
        catch (Exception) { return null; }
    }
}
