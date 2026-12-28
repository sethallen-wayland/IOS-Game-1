// The hex layout of the 3D map: the 2D map's layout (MapRender) scaled so a tile is 2 units wide, on the ground plane (x east, z south).
using System;
using System.Collections.Generic;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game.Map3D;

public static class Hex3
{
    /// World units per pixel of the 2D map.
    public const float S = 2f / MapRender.TILE;
    /// Corner radius of a tile, and the distance between rows.
    public const float R = 1.1547005f, DZ = 1.7320508f;
    public const float WaterY = -0.13f, CloudY = 0.05f;
    /// Corner offsets from a tile's centre, clockwise from the north (as MapRender.HEX).
    public static readonly Vector3[] Cnr = new Vector3[6];
    /// From a tile's centre to the middle of the side facing each neighbour, in the rules' order NW, NE, W, E, SW, SE (length 1).
    public static readonly Vector3[] Mid = new Vector3[6];
    /// The neighbour faced by the side between corner k and corner k + 1.
    public static readonly int[] SideOf = { 1, 3, 5, 4, 2, 0 };
    static Hex3()
    {
        for (int k = 0; k < 6; k++) Cnr[k] = new Vector3((float)MapRender.HEX[k][0] * S, 0, (float)MapRender.HEX[k][1] * S);
        for (int e = 0; e < 6; e++) Mid[e] = (Cnr[MapRender.EDGE[e][0]] + Cnr[MapRender.EDGE[e][1]]) / 2;
    }
    /// The middle of a tile (coordinates need not be wrapped).
    public static Vector3 Centre(int x, int y) => new Vector3(x * 2f + ((y & 1) != 0 ? 2f : 1f), 0, y * DZ + R);
    public static bool Wet(Tile t) => t.terrain == "coast" || t.terrain == "ocean" || t.terrain == "packice";
    /// How high the ground of a tile stands.
    public static float TopY(Tile t) => Wet(t) ? WaterY : t.terrain == "mountain" ? 0.2f : t.terrain == "glacier" ? 0.12f : t.hills ? 0.14f : t.terrain == "tundra" ? 0.04f : 0f;
}

/// What the viewer knows of the map, worked out once per change.
public sealed class MapCtx
{
    public readonly State s; public readonly View v; public readonly Player p;
    public readonly Dictionary<int, City> cityAt = new();
    readonly Dictionary<int, int> owners = new();
    public MapCtx(State s, View v)
    {
        this.s = s; this.v = v; p = s.players[v.player];
        foreach (var c in s.cities)
        {
            cityAt[idx(s, c.x, c.y)] = c; owners[c.id] = c.owner; byId[c.id] = c;
            foreach (var q in c.queue) if ((q.kind == "quarter" || q.kind == "wonder") && q.x != null && q.y != null) queued[idx(s, q.x.Value, q.y.Value)] = (q.kind == "wonder" ? $"wonder:{q.id}" : q.id, c.owner);
        }
    }
    readonly Dictionary<int, City> byId = new();
    readonly Dictionary<int, (string type, int owner)> queued = new();
    /// A quarter being raised on this tile, if the viewer may know of it.
    public (string type, int owner)? QueuedAt(int i) => queued.TryGetValue(i, out var q) && Known(i) && !Veiled(i) && (q.owner == v.player || Seen(i)) ? q : null;
    /// Which of a quarter's two buildings stand (bit 0 the first, bit 1 the second).
    public int QuarterBits(int i)
    {
        var t = s.tiles[i];
        if (t.quarter == null || t.city == null || !byId.TryGetValue(t.city.Value, out var c)) return 0;
        int bits = 0, n = 0;
        foreach (var b in BUILDING_LIST) if (b.quarter == t.quarter) { if (c.buildings.Contains(b.id)) bits |= 1 << n; n++; }
        return bits;
    }
    public bool Known(int i) => v.reveal || p.explored[i] == 1;
    public bool Seen(int i) => v.reveal || (i < v.vis.Length && v.vis[i] != 0);
    public bool Veiled(int i) => v.hidden != null && v.hidden[i] != 0;
    /// Whose land a tile is, as far as the viewer can tell (null: nobody's, or not known).
    public int? OwnerAt(int i)
    {
        var t = s.tiles[i];
        if (t.city == null || !Known(i) || Veiled(i)) return null;
        return owners.TryGetValue(t.city.Value, out int o) ? o : null;
    }
    public City? CityShown(int i) => cityAt.TryGetValue(i, out var c) && Known(i) && !Veiled(i) ? c : null;
    public string ColorOf(int o) => o == NEUTRAL ? MapRender.NEUTRAL_COLOR : Palette.Player(s.players[o].race);
    /// The pattern of a realm's border (access: only with the colour-blind-safe colours; 0 is unbroken).
    public int PatternOf(int o) => o == NEUTRAL ? 0 : Palette.Pattern(s.players[o].race);
    public float Top(int i) => Known(i) ? Hex3.TopY(s.tiles[i]) : Hex3.CloudY;

    /// A number that changes when anything drawn on the tile changes.
    public int Signature(int i)
    {
        if (!Known(i)) return 1;
        var t = s.tiles[i];
        bool veiled = Veiled(i);
        var h = new HashCode();
        h.Add(t.terrain); h.Add(t.shaped); h.Add(t.hills); h.Add(t.feature); h.Add(t.river); h.Add(t.road); h.Add(t.ruin); h.Add(t.lair); h.Add(t.pillaged);
        h.Add(Seen(i));
        h.Add(v.lens.resources && resourceVisible(s, v.player, t) ? t.resource : null);
        h.Add(veiled ? null : t.improvement); h.Add(veiled ? null : t.quarter); h.Add(t.wonder);
        if (t.wonder != null) h.Add(OwnerAt(i) ?? -2);
        h.Add(v.lens.borders ? OwnerAt(i) ?? -2 : -3);
        h.Add(!veiled && cityAt.ContainsKey(i));
        if (!veiled && t.quarter != null) { h.Add(OwnerAt(i) ?? -2); h.Add(QuarterBits(i)); }
        if (queued.Count > 0 && QueuedAt(i) is { } qd) { h.Add(qd.type); h.Add(77); }
        return h.ToHashCode() | 2;
    }
}
