// The units and cities of the 3D map: one node each, with meshes shared per (type, colour, variant). Units walk to where the
// state now has them, strike, flinch, fall and rise. Nothing here waits: the state has already changed, and this shows it.
// How they move: each figure is one mesh whose corners say which part of the body they are (Mb.cs, Rig); the figures' vertex
// shader (Map3DView.FIGURE) turns the parts from eight numbers per unit (`am`, `st`). Standing figures cost nothing here: their
// breathing and looking about come from the shader's clock. Only a unit that walks, fights or changes its stance is touched, and
// then only its node and those numbers. On the lowest level of quality none of this runs: figures hop and lunge as they always did.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game.Map3D;

public partial class Map3DView
{
    sealed class UnitActor
    {
        public Unit u = null!; public int id; public string key = "";
        public Node3D node = null!; public MeshInstance3D body = null!; public MeshInstance3D? floaty, fort;
        public UnitMesh mesh = null!;
        public int tile = -1; public Vector3 home; public float scale = 1, facing;
        public bool moving; public Vector3 from; public double moveT0, moveDur; public int hops; public float fromFacing;
        public double lungeT0 = -1; public Vector3 lungeDir;
        public double bornT0 = -1;
        // what the shader is told (see FIGURE): the walk's phase and strength, the action and how far through it is; and the unit's
        // own number, how dug in, how asleep, the gesture of being picked
        public Vector4 am, st; public bool live;
        public float gait, gait0, seed, fortK, sleepK; public bool fortOn, sleepOn;
        public int act; public double actT0, actDur; public float actFacing, faceAfter; public bool actTurned;
        public Shot? loose; public double looseAt;
        public double hitAt = -1, dieAt = -1, readyT0 = -1, turnT0 = -1; public Vector3 hitDir; public float turnFrom;
        public double dieT0; public Vector3 fall; public bool puffed;
        public bool spent, shown;
        /// For a ship: how many units it carries (drawn as a tag by the overlay; the carried units have no figures of their own).
        public int cargo;
        public Vector3 pos;   // where it is drawn now (for the flat labels)
    }
    sealed class CityActor { public City c = null!; public string key = ""; public MeshInstance3D node = null!; public int tile; public bool dim; }
    sealed class Puff { public MeshInstance3D node = null!; public double t0; public Vector3 at; public float size = 1; }
    /// Something in flight from a shooter to its target.
    sealed class Shot { public MeshInstance3D? node; public string kind = ""; public Color color; public double t0, dur; public Vector3 from, to; public float arc; }

    readonly Dictionary<int, UnitActor> actors = new();
    readonly Dictionary<int, CityActor> cityActors = new();
    readonly List<Puff> puffs = new();
    readonly List<UnitActor> dying = new();
    readonly List<Shot> shots = new();
    static ArrayMesh? puffMesh, fortMesh;
    static readonly Dictionary<string, ArrayMesh> shotMeshes = new();
    bool actorsMoved; int lastSel = -1; double lastAnimate;
    static readonly StringName AM = "am", ST = "st", CLOCK = "clock";
    /// For measuring: figures as they were before they moved (the plain shader, the hop and the lunge), whatever the level says.
    public static bool NoRig;
    /// Figures move part by part: the level has things move, and nobody is in a hurry.
    static bool Rigs => Gfx.L.Animated && !NoRig;
    /// How far past its still shape a figure's parts may reach (a wing's beat, a beam's swing): it is not culled while that near the view's edge.
    public static float CULL = 0.5f;
    // how long things take, in milliseconds, and when in an action the blow lands or the shot leaves (the shader has the same moments)
    const double MELEE = 460, SHOOT = 620, THROW = 560, CAST = 640, FIRE = 700, FLINCH = 340, SETTLE = 220, DIE = 780, BORN = 340, READY = 420, TURN = 170, STANCE = 320;
    static double ActMs(int act) => act switch { 1 => MELEE, 2 => SHOOT, 3 => THROW, 5 => CAST, 7 => FIRE, 4 => FLINCH, _ => SETTLE };
    static float ActAt(int act) => act switch { 1 => 0.42f, 2 => 0.55f, 3 => 0.52f, 5 => 0.56f, 7 => 0.36f, _ => 0 };
    static double MoveMs(int steps) => Rigs ? Math.Min(1150, 330 * Math.Max(1, steps) + 90) : Math.Min(620, 170 * Math.Max(1, steps) + 60);
    static float Smooth(float a, float b, float x) { float t = Mathf.Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }

    void ClearActors()
    {
        foreach (var a in actors.Values) a.node.QueueFree();
        foreach (var a in cityActors.Values) a.node.QueueFree();
        foreach (var p in puffs) p.node.QueueFree();
        foreach (var a in dying) a.node.QueueFree();
        foreach (var sh in shots) sh.node?.QueueFree();
        actors.Clear(); cityActors.Clear(); puffs.Clear(); dying.Clear(); shots.Clear(); lastSel = -1;
    }

    /// Brings the nodes in line with the state: who is in sight, where, and in what shape. `changed`: the state itself changed
    /// (so a unit on another tile has moved there), not only the highlights.
    void SyncActors(bool changed)
    {
        var s = State!; var c = ctx!; int me = View.player;
        double now = Clock;
        bool snap = Fast || !changed;

        // cities
        var liveCities = new HashSet<int>();
        foreach (var city in s.cities)
        {
            int i = idx(s, city.x, city.y);
            if (c.CityShown(i) == null) continue;
            liveCities.Add(city.id);
            string key = Cities.Key(s, city);
            if (!cityActors.TryGetValue(city.id, out var ca))
            {
                ca = new CityActor { c = city, node = new MeshInstance3D { Name = $"city{city.id}" } };
                actorRoot.AddChild(ca.node); cityActors[city.id] = ca;
            }
            if (ca.key != key) { ca.key = key; ca.node.Mesh = Cities.Get(s, city); }
            ca.c = city; ca.tile = i;
            bool dim = !c.Seen(i);
            if (ca.dim != dim || ca.node.MaterialOverride == null) { ca.dim = dim; ca.node.MaterialOverride = dim ? DimMat : SolidMat; }
        }
        if (cityActors.Count > liveCities.Count) foreach (int id in cityActors.Keys.Where((id) => !liveCities.Contains(id)).ToList()) { cityActors[id].node.QueueFree(); cityActors.Remove(id); }

        // units: who is in sight
        var shown = new List<Unit>(); var milAt = new HashSet<int>();
        foreach (var u in s.units)
        {
            if (u.carrier != null) continue;
            if (!(View.reveal || canSeeUnit(s, me, u))) continue;
            int i = idx(s, u.x, u.y);
            if (!c.Seen(i)) continue;
            if (c.cityAt.ContainsKey(i) && c.Veiled(i)) continue;
            shown.Add(u);
            if (!isCivilian(u)) milAt.Add(i);
        }
        var live = new HashSet<int>();
        foreach (var u in shown)
        {
            int i = idx(s, u.x, u.y);
            live.Add(u.id);
            bool civ = isCivilian(u), inCity = c.cityAt.ContainsKey(i);
            // where on its tile a unit stands: alone in the middle; a civilian beside a soldier, or anyone in a city, off to the front
            Vector3 slot; float scale;
            if (inCity) { slot = civ ? new Vector3(-0.66f, 0, 0.56f) : new Vector3(0.66f, 0, 0.56f); scale = civ ? 0.58f : 0.68f; }
            else if (civ && milAt.Contains(i)) { slot = new Vector3(-0.56f, 0, 0.42f); scale = 0.6f; }
            else if (!civ && shown.Any((o) => o != u && isCivilian(o) && idx(s, o.x, o.y) == i)) { slot = new Vector3(0.16f, 0, -0.12f); scale = 0.94f; }
            else { slot = Vector3.Zero; scale = 1; }
            var t = s.tiles[i];
            float y = u.embarked || UNITS[u.type].cls == "naval" || Hex3.Wet(t) ? Hex3.WaterY : Hex3.TopY(t);
            if (inCity) y = Hex3.TopY(t);
            var home = Hex3.Centre(u.x, u.y) + slot + new Vector3(0, y + 0.005f, 0);

            string key = Figures.Key(s, u);
            if (!actors.TryGetValue(u.id, out var a))
            {
                a = new UnitActor { id = u.id, node = new Node3D { Name = $"unit{u.id}" } };
                a.body = new MeshInstance3D(); a.node.AddChild(a.body);
                actorRoot.AddChild(a.node); actors[u.id] = a;
                a.facing = Rest(u.id, UNITS[u.type].cls == "naval");
                a.tile = i; a.home = home; a.bornT0 = snap ? -1 : now;
                a.seed = MB.Hash(u.id, 3, 7); a.st = new Vector4(-1, 0, 0, 0);
                a.fortOn = u.fortified > 0; a.sleepOn = u.asleep; a.fortK = a.fortOn ? 1 : 0; a.sleepK = a.sleepOn ? 1 : 0;
            }
            a.u = u;
            a.cargo = UNITS[u.type].capacity > 0 ? cargoCount(s, u) : 0;
            if (a.key != key)
            {
                a.key = key; a.mesh = Figures.Get(s, u);
                a.body.Mesh = a.mesh.body;
                if (a.mesh.floaty != null) { a.floaty ??= NewChild(a.node); a.floaty.Mesh = a.mesh.floaty; a.floaty.ExtraCullMargin = CULL; }
                else if (a.floaty != null) { a.floaty.QueueFree(); a.floaty = null; }
                a.body.ExtraCullMargin = CULL; a.st = new Vector4(-1, 0, 0, 0);
            }
            if (a.tile != i)
            {
                // it moved: slide there, a hop per tile (or jump, when in a hurry or when it went far)
                int steps = dist(s, a.tile % s.w, a.tile / s.w, u.x, u.y);
                if (!snap && steps <= 5)
                {
                    a.from = a.pos == Vector3.Zero ? a.home : new Vector3(a.pos.X, a.home.Y, a.pos.Z);
                    a.moving = true; a.hops = Math.Max(1, steps); a.moveDur = MoveMs(a.hops);
                    a.moveT0 = Math.Max(now, a.lungeT0 >= 0 ? a.lungeT0 + 260 : now);
                    // (a blow under way is finished first; one that waits for this walk comes after it)
                    if (a.act != 0 && a.act != 4 && a.act != 6 && a.actT0 <= now) a.moveT0 = Math.Max(a.moveT0, a.actT0 + a.actDur);
                    a.fromFacing = a.facing; a.gait0 = a.gait;
                    var d = home - a.from; d.X = Wrap(d.X, worldW); d.Z = Wrap(d.Z, worldH);
                    if (d.LengthSquared() > 0.01f) a.facing = Face(Mathf.Atan2(d.X, d.Z) - yaw, a.mesh.ship);
                }
                a.tile = i;
            }
            a.home = home; a.scale = scale * MapScale.Unit(UNITS[u.type].cls);
            bool spent = u.owner == me && u.moves <= 0 && (civ || u.attacksLeft <= 0) && s.current == me;
            if (spent != a.spent || a.body.MaterialOverride == null)
            {
                a.spent = spent;
                a.body.MaterialOverride = Rigs ? (spent ? FigSpentMat : FigMat) : spent ? SpentMat : SolidMat;
                if (a.floaty != null) { a.floaty.MaterialOverride = a.body.MaterialOverride; a.floaty.Position = Vector3.Zero; }
            }
            else if (a.floaty != null && a.floaty.MaterialOverride == null) a.floaty.MaterialOverride = a.body.MaterialOverride;
            // dug in: a ring of stakes round the base
            bool fort = u.fortified > 0 && !civ && !inCity;
            if (fort && a.fort == null) { a.fort = NewChild(a.node); a.fort.Mesh = fortMesh ??= FortMesh(); a.fort.MaterialOverride = SolidMat; }
            if (a.fort != null) a.fort.Visible = fort;
            // its stance: eased into by Animate (at once when in a hurry)
            a.fortOn = u.fortified > 0 && !inCity; a.sleepOn = u.asleep;
            if (snap && Fast) { a.fortK = a.fortOn ? 1 : 0; a.sleepK = a.sleepOn ? 1 : 0; }
        }
        // picked: the unit on the tile makes ready (only when the choice itself changed, not when the unit walked on)
        int sel = View.selected ?? -1;
        if (sel != lastSel)
        {
            lastSel = sel;
            if (sel >= 0 && !changed && !Fast && Rigs) foreach (var a in actors.Values) if (a.tile == sel && a.u.owner == me && !a.moving && a.act == 0) a.readyT0 = now;
        }
        if (actors.Count > live.Count) foreach (int id in actors.Keys.Where((id) => !live.Contains(id)).ToList())
        {
            var a = actors[id];
            // gone: if it died where the viewer can see, it leaves a puff (a settler that became a city does not)
            bool dead = !s.units.Contains(a.u);
            bool seen = dead && changed && !Fast && c.Seen(a.tile) && !c.cityAt.ContainsKey(a.tile);
            actors.Remove(id);
            if (seen && Rigs && !farOn)
            {
                // it falls where it stood, when the blow that killed it lands (if one is on its way), away from where that came from
                a.dieT0 = Math.Max(now, a.hitAt >= 0 ? a.hitAt : a.dieAt >= 0 ? a.dieAt : now);
                a.fall = a.hitAt >= 0 && a.hitDir != Vector3.Zero ? a.hitDir : -new Vector3(Mathf.Sin(a.facing + yaw), 0, Mathf.Cos(a.facing + yaw));
                if (a.fort != null) a.fort.Visible = false;
                dying.Add(a);
                continue;
            }
            if (seen) AddPuff(a.home, now);
            a.node.QueueFree();
        }
        actorsMoved = true;
    }
    static MeshInstance3D NewChild(Node3D parent) { var m = new MeshInstance3D(); parent.AddChild(m); return m; }
    /// How a unit stands when it has nowhere to look: toward the viewer, a little to one side.
    float Rest(int id, bool ship) => ship ? (MB.Hash(id, 5, 1) - 0.5f) * 2.4f + 0.6f : (MB.Hash(id, 5, 1) - 0.5f) * 0.9f;
    /// A heading to face while moving: ships any way, figures never with their backs to the viewer.
    static float Face(float heading, bool ship)
    {
        if (ship) return heading;
        heading = Mathf.Wrap(heading, -Mathf.Pi, Mathf.Pi);
        return Mathf.Clamp(heading, -1.25f, 1.25f);
    }
    static ArrayMesh FortMesh()
    {
        var m = new MB();
        for (int q = 0; q < 14; q++)
        {
            float a = Mathf.Tau * q / 14;
            if (q >= 2 && q <= 4) continue;
            var b = new Vector3(Mathf.Cos(a) * 0.66f, 0, Mathf.Sin(a) * 0.66f);
            var tip = b + new Vector3(Mathf.Cos(a) * 0.1f, 0.24f, Mathf.Sin(a) * 0.1f);
            m.Rod(b, tip, 0.03f, 0, Pal.Wood, 4);
        }
        return m.Build();
    }
    void AddPuff(Vector3 at, double now, float size = 1)
    {
        if (puffMesh == null)
        {
            var m = new MB { Jit = 0.02f };
            for (int q = 0; q < 6; q++) { float a = q * 1.05f; m.Blob(new Vector3(Mathf.Cos(a) * 0.3f, 0.2f + 0.12f * (q % 3), Mathf.Sin(a) * 0.3f), Vector3.One * (0.2f + 0.05f * (q % 2)), new Color("#e8e4dc"), 6, 3, 0.15f, q); }
            m.Blob(new Vector3(0, 0.45f, 0), Vector3.One * 0.26f, new Color("#f4f1ea"), 6, 3, 0.15f, 9);
            puffMesh = m.Build();
        }
        var node = new MeshInstance3D { Mesh = puffMesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        node.MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = Colors.White, Roughness = 1 };
        actorRoot.AddChild(node);
        node.Visible = false;
        puffs.Add(new Puff { node = node, t0 = now, at = at, size = size });
    }
    /// What flies: an arrow, a bolt, a javelin (their points toward +Z), a stone, a rock, a ball, a bolt of light.
    static ArrayMesh ShotMesh(string kind, Color col)
    {
        string key = kind == "spell" ? $"spell{col.ToHtml()}" : kind;
        if (shotMeshes.TryGetValue(key, out var have)) return have;
        var k = new Kit(); var m = k.S; m.Jit = 0.02f;
        Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        switch (kind)
        {
            case "arrow": case "bolt": case "javelin":
            {
                float len = kind == "bolt" ? 0.34f : kind == "javelin" ? 0.8f : 0.56f, r = kind == "javelin" ? 0.02f : 0.016f;
                m.Rod(V(0, 0, -len / 2), V(0, 0, len / 2), r, Pal.LWood, 4); m.Rod(V(0, 0, len / 2), V(0, 0, len / 2 + 0.14f), r * 2.6f, 0, kind == "javelin" ? new Color("#23252e") : Pal.Steel, 4);
                if (kind != "javelin") { m.Tri2(V(0, 0, -len / 2), V(0, 0.07f, -len / 2 - 0.05f), V(0, 0, -len / 2 + 0.13f), Pal.Cream); m.Tri2(V(0, 0, -len / 2), V(0.07f, 0, -len / 2 - 0.05f), V(0, 0, -len / 2 + 0.13f), Pal.Cream); }
                break;
            }
            case "spell":
                k.G.Blob(V(0, 0, 0), Vector3.One * 0.12f, col, 6, 4, 0.1f, 3); k.G.Blob(V(0, 0, -0.2f), Vector3.One * 0.075f, col, 5, 3, 0.2f, 4); k.G.Blob(V(0, 0.02f, -0.36f), Vector3.One * 0.045f, Pal.Lt(col, 0.4f), 4, 3, 0.2f, 5);
                break;
            case "ball": m.Blob(V(0, 0, 0), Vector3.One * 0.1f, new Color("#2c2d36"), 6, 4, 0, 2); break;
            case "rock": m.Blob(V(0, 0, 0), Vector3.One * 0.14f, Pal.Rock, 6, 4, 0.2f, 4, Pal.RockD); break;
            default: m.Blob(V(0, 0, 0), Vector3.One * 0.075f, Pal.Rock, 5, 3, 0.2f, 3); break;
        }
        return shotMeshes[key] = m.Build();
    }
    /// Starts a named action of a unit (what the rules decided is shown by it, never changed).
    void Begin(UnitActor a, int act, double at, float facing, float after)
    {
        a.act = act; a.actT0 = at; a.actDur = ActMs(act); a.actFacing = facing; a.faceAfter = after; a.actTurned = false;
    }
    void Turn(UnitActor a, float to, double now)
    {
        if (Mathf.Abs(Mathf.AngleDifference(a.facing, to)) < 0.02f) { a.facing = to; return; }
        a.turnFrom = Shown(a, now); a.turnT0 = now; a.facing = to;
    }
    /// The way a unit faces at this moment (it turns to a new heading in a moment, not at once).
    float Shown(UnitActor a, double now)
    {
        if (a.turnT0 < 0) return a.facing;
        float k = (float)((now - a.turnT0) / TURN);
        if (k >= 1) { a.turnT0 = -1; return a.facing; }
        return Mathf.LerpAngle(a.turnFrom, a.facing, Smooth(0, 1, k));
    }

    public void Strike(int unitId, int toTile)
    {
        var s = State;
        if (s == null || Fast || !actors.TryGetValue(unitId, out var a)) return;
        var to = Hex3.Centre(toTile % s.w, toTile / s.w);
        // (the state is ahead of the picture: a unit that walked and struck in one go strikes from where it now is, once it has got there)
        int stands = s.units.Contains(a.u) ? idx(s, a.u.x, a.u.y) : a.tile;
        // (one that killed hand to hand has already stepped into the tile it struck: it strikes from where the picture still has it)
        bool walks = Rigs && stands != a.tile && stands != toTile;
        var from = walks ? Hex3.Centre(stands % s.w, stands / s.w) : a.home;
        var d = to - from; d.X = Wrap(d.X, worldW); d.Z = Wrap(d.Z, worldH); d.Y = 0;
        if (d.LengthSquared() < 0.01f) return;
        // (a figure's facing is kept as the viewer sees it: the turn of the view is added when it is drawn)
        float heading = Mathf.Atan2(d.X, d.Z) - yaw;
        if (!Rigs)
        {
            a.lungeDir = d.Normalized(); a.lungeT0 = Clock;
            a.facing = Face(heading, a.mesh.ship);
            return;
        }
        double now = Clock;
        double start = now + (walks ? MoveMs(dist(s, a.tile % s.w, a.tile / s.w, stands % s.w, stands / s.w)) : a.moving ? Math.Max(0, a.moveT0 + a.moveDur - now) : 0);
        bool ranged = isRangedAttacker(unitDef(s, a.u));
        int act = ranged ? (a.mesh.shoots != 0 ? a.mesh.shoots : 3) : 1;
        // a ship fires as it lies; an archer stands side-on to the mark; the rest face what they strike (and afterwards turn their faces to the viewer again)
        float facing = a.mesh.ship && ranged ? a.facing : ranged ? heading + a.mesh.aim : heading;
        Begin(a, act, start, facing, a.mesh.ship ? facing : Face(heading, false));
        a.lungeDir = d.Normalized();
        double lands = start + a.actDur * ActAt(act);
        // where the blow lands: on whoever stands there (its chest), or on the city
        UnitActor? foe = null;
        foreach (var b in actors.Values) if (b.tile == toTile && b != a && (foe == null || isCivilian(foe.u))) foe = b;
        var mark = foe != null ? foe.home + new Vector3(0, foe.mesh.height * foe.scale * 0.45f, 0) : to + new Vector3(0, Hex3.TopY(s.tiles[toTile]) + 0.7f, 0);
        a.loose = null;
        if (ranged)
        {
            float far = d.Length();
            string kind = a.mesh.shoots != 0 ? a.mesh.shot : "stone";
            float arc = kind switch { "rock" => 0.6f + 0.3f * far, "stone" => 0.3f + 0.16f * far, "ball" => 0.15f + 0.07f * far, "spell" => 0.05f * far, _ => 0.2f + 0.1f * far };
            double fly = Mathf.Clamp(far * (kind == "rock" ? 105 : 75), 220, 620);
            a.loose = new Shot { kind = kind, color = a.mesh.shotColor, to = mark, arc = arc, dur = fly };
            a.looseAt = lands; lands += fly;
        }
        a.dieAt = lands;
        if (foe != null) { foe.hitAt = lands; foe.hitDir = d.Normalized(); }
        if (!farOn) AddPuff(mark, lands, 0.3f);
    }
    /// A city fires on a unit near it: a stone is thrown up from its walls and comes down on the mark, which flinches as it lands.
    public void CityStrike(int fromTile, int toTile)
    {
        var s = State;
        if (s == null || Fast || farOn) return;
        Vector3 from = Hex3.Centre(fromTile % s.w, fromTile / s.w) + new Vector3(0, Hex3.TopY(s.tiles[fromTile]) + 1.0f, 0);
        Vector3 to = Hex3.Centre(toTile % s.w, toTile / s.w);
        var d = to - from; d.X = Wrap(d.X, worldW); d.Z = Wrap(d.Z, worldH); d.Y = 0;
        UnitActor? foe = null;
        foreach (var b in actors.Values) if (b.tile == toTile && (foe == null || isCivilian(foe.u))) foe = b;
        var mark = foe != null ? foe.home + new Vector3(0, foe.mesh.height * foe.scale * 0.45f, 0) : to + new Vector3(0, Hex3.TopY(s.tiles[toTile]) + 0.5f, 0);
        float far = d.Length();
        double now = Clock, fly = Mathf.Clamp(far * 110, 300, 700);
        shots.Add(new Shot { kind = "rock", color = Colors.White, from = from, to = mark, arc = 0.45f + 0.14f * far, dur = fly, t0 = now });
        AddPuff(from, now, 0.4f);
        if (foe != null && d.LengthSquared() > 0.01f) { foe.hitAt = now + fly; foe.hitDir = d.Normalized(); }
        AddPuff(mark, now + fly, 0.35f);
    }
    /// Later numbers over a tile wait for the blow that is on its way there (so the loss is read as the arrow lands, not as it leaves).
    double BlowAt(int tile) { double at = 0; foreach (var b in actors.Values) if (b.tile == tile && b.hitAt > at) at = b.hitAt; return at; }

    /// For tests: one named move of the unit on a tile, begun now ("walk" from the tile toward tx,ty back to its own; "attack" at
    /// tx,ty; "hit" from tx,ty; "ready"), to be looked at picture by picture with the clock held.
    public string TestAnim(string what, int x, int y, int tx, int ty)
    {
        var s = State!; int i = idx(s, x, y), ti = idx(s, tx, ty); double now = Clock;
        UnitActor? a = null;
        foreach (var b in actors.Values) if (b.tile == i && (a == null || isCivilian(a.u))) a = b;
        if (a == null) return $"no unit in sight at {x},{y}";
        var d = Hex3.Centre(tx, ty) - Hex3.Centre(x, y); d.X = Wrap(d.X, worldW); d.Z = Wrap(d.Z, worldH); d.Y = 0;
        switch (what)
        {
            case "walk":
                a.from = a.home + d; a.pos = Vector3.Zero; a.moving = true; a.hops = Math.Max(1, dist(s, x, y, tx, ty)); a.moveDur = MoveMs(a.hops); a.moveT0 = now; a.fromFacing = a.facing; a.gait0 = a.gait;
                a.facing = Face(Mathf.Atan2(-d.X, -d.Z) - yaw, a.mesh.ship);
                break;
            case "attack": Strike(a.id, ti); break;
            case "hit": a.hitAt = now; a.hitDir = -d.Normalized(); AddPuff(a.home + new Vector3(0, a.mesh.height * a.scale * 0.45f, 0), now, 0.3f); break;
            case "ready": a.readyT0 = now; break;
            default: return $"no such move: {what}";
        }
        return $"{what}: {a.u.type} at {x},{y}{(a.mesh.shoots != 0 ? $" (shoots {a.mesh.shot})" : "")}";
    }

    // From high up every unit is a playing piece in its owner's colour, all of them drawn as one thing.
    MultiMeshInstance3D? farUnits; bool farOn;
    void FarUnits(bool moved)
    {
        bool far = View.cam.zoom < FarZoom;
        if (!far && !farOn) return;
        // while far and nothing moved, the pieces are where they were put
        if (far == farOn && !moved) return;
        if (farUnits == null)
        {
            var m = new MB { NoGrade = true }; var grey = new Color(0.5f, 0.5f, 0.52f);
            m.Frustum(new Vector3(0, 0, 0), 0.5f, 0.46f, 0.1f, 8, Colors.White, 0, grey);
            m.Frustum(new Vector3(0, 0.1f, 0), 0.26f, 0.1f, 0.62f, 6, new Color(0.93f, 0.93f, 0.93f), 0, null, 1, 0);
            m.Blob(new Vector3(0, 0.84f, 0), new Vector3(0.19f, 0.19f, 0.19f), Colors.White, 5, 3, 0, 1);
            farUnits = new MultiMeshInstance3D { Name = "FarUnits", MaterialOverride = SolidMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = m.Build() } };
            farUnits.CustomAabb = new Aabb(new Vector3(-10000, -10, -10000), new Vector3(20000, 30, 20000));
            actorRoot.AddChild(farUnits);
        }
        farOn = far; farUnits.Visible = far;
        foreach (var a in actors.Values) a.node.Visible = !far;
        foreach (var ca in cityActors.Values) ca.node.CastShadow = far ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On;
        if (!far) return;
        var mm = farUnits.Multimesh;
        if (mm.InstanceCount != actors.Count) mm.InstanceCount = actors.Count;
        int n = 0;
        foreach (var a in actors.Values)
        {
            mm.SetInstanceTransform(n, new Transform3D(Basis.Identity.Scaled(Vector3.One * 1.25f), a.pos));
            mm.SetInstanceColor(n, MB.Store(Mood.Cur.TeamShown(ctx!.ColorOf(a.u.owner)))); n++;
        }
    }

    /// Puts every node where it belongs this frame. Returns whether anything is still in motion.
    bool Animate(double now, bool camMoved)
    {
        bool busy = false, moved = camMoved || actorsMoved;
        bool rigs = Rigs;
        float dt = (float)Math.Clamp(now - lastAnimate, 0, 100); lastAnimate = now;
        // the clock the standing figures breathe and look about by (one number for all of them; nothing else is done for a unit at rest)
        if (rigs && !farOn && actors.Count + dying.Count > 0)
        {
            float t = (float)(now / 1000.0 % 4096.0);
            FigMat.SetShaderParameter(CLOCK, t); FigSpentMat.SetShaderParameter(CLOCK, t);
        }
        foreach (var ca in cityActors.Values)
        {
            if (!camMoved && !actorsMoved) break;
            var s = State!;
            var p = Near(Hex3.Centre(ca.c.x, ca.c.y)); p.Y = Hex3.TopY(s.tiles[ca.tile]);
            ca.node.Position = p;
            ca.node.Scale = MapScale.City(Cities.Tier(ca.c.size), ca.c.capital);
        }
        foreach (var a in actors.Values)
        {
            Vector3 p = a.home; float hop = 0, sc = a.scale, bank = 0, amt = 0, ak = 0, rdy = 0; int act = 0; bool active = false;
            if (a.moving)
            {
                float k = (float)((now - a.moveT0) / a.moveDur);
                if (k >= 1)
                {
                    a.moving = false;
                    if (rigs) { a.gait = Mathf.PosMod(a.gait, Mathf.Tau); if (a.act == 0) Begin(a, 6, now, a.facing, a.facing); }
                }
                else
                {
                    k = Mathf.Clamp(k, 0, 1); active = true;
                    var d = a.home - a.from; d.X = Wrap(d.X, worldW); d.Z = Wrap(d.Z, worldH);
                    float e = k * k * (3 - 2 * k);
                    p = a.home - d * (1 - e);
                    if (rigs)
                    {
                        // the legs (wheels, oars, wings) keep step with the ground covered, up to a pace that can still be read
                        float turns = Math.Min(d.Length() / a.mesh.stride, (float)(a.moveDur * 0.0042));
                        a.gait = a.gait0 + Mathf.Tau * turns * e;
                        amt = Smooth(0, 0.14f, k) * (1 - Smooth(0.8f, 1, k));
                        if (a.turnT0 < 0 && k < 0.01f && a.fromFacing != a.facing) { a.turnFrom = a.fromFacing; a.turnT0 = Math.Max(now, a.moveT0); }
                        if (a.mesh.kind == 3) bank = Mathf.Clamp(Mathf.AngleDifference(a.fromFacing, a.facing), -1, 1) * -0.4f * Mathf.Sin(k * Mathf.Pi);
                    }
                    else if (!a.mesh.ship) hop = Mathf.Abs(Mathf.Sin(k * a.hops * Mathf.Pi)) * 0.3f;
                }
            }
            float face = a.facing;
            if (!rigs && a.moving) face = Mathf.LerpAngle(a.fromFacing, a.facing, Mathf.Clamp((float)((now - a.moveT0) / a.moveDur) * 4, 0, 1));
            if (a.lungeT0 >= 0)
            {
                float k = (float)((now - a.lungeT0) / 260);
                if (k >= 1) a.lungeT0 = -1;
                else if (k >= 0) { active = true; float e = Mathf.Sin(k * Mathf.Pi); p += a.lungeDir * (0.55f * e); hop += 0.1f * e; }
            }
            if (a.hitAt >= 0)
            {
                active = true;
                if (now >= a.hitAt) { a.hitAt = -1; if (rigs && (a.act == 0 || a.act == 6 || a.act == 4)) Begin(a, 4, now, a.facing, a.facing); }
            }
            if (a.act != 0)
            {
                active = true;
                ak = (float)((now - a.actT0) / a.actDur);
                if (ak >= 1 || !rigs)
                {
                    if (a.loose != null) Loose(a, now);
                    bool turn = a.act != 4 && a.act != 6;
                    a.act = 0; ak = 0; a.dieAt = -1;
                    if (turn) Turn(a, a.faceAfter, now);
                }
                else if (ak >= 0)
                {
                    act = a.act;
                    if (!a.actTurned) { a.actTurned = true; if (act != 4 && act != 6) Turn(a, a.actFacing, now); }
                    if (act == 1)
                    {
                        // the lunge: back a little as the weapon goes up, then at the foe, then home
                        float w = Smooth(0, 0.3f, ak) * (1 - Smooth(0.32f, 0.5f, ak)), h = Smooth(0.32f, 0.5f, ak) * (1 - Smooth(0.6f, 1, ak));
                        p += a.lungeDir * ((a.mesh.kind == 3 ? 0.75f : a.mesh.kind == 1 ? 0.6f : 0.5f) * h - 0.1f * w);
                    }
                    else if (act == 4) p += a.hitDir * (0.09f * Mathf.Sin(Math.Min(ak * 5, 1) * Mathf.Pi / 2) * (1 - ak));
                    if (a.loose != null && now >= a.looseAt) Loose(a, now);
                }
                else ak = 0;
            }
            if (a.bornT0 >= 0)
            {
                float k = (float)((now - a.bornT0) / (rigs ? BORN : 180));
                if (k >= 1) a.bornT0 = -1;
                else if (!rigs) { active = true; sc *= 0.6f + 0.4f * k; }
                else
                {
                    // it rises out of the ground and pops a little past its size
                    active = true; float e = 1 - (1 - k) * (1 - k);
                    sc *= 0.55f + 0.45f * e + 0.12f * Mathf.Sin(k * Mathf.Pi) * k; hop -= 0.45f * a.scale * (1 - e);
                }
            }
            if (rigs)
            {
                if (a.readyT0 >= 0) { float k = (float)((now - a.readyT0) / READY); if (k >= 1) a.readyT0 = -1; else { active = true; rdy = Mathf.Sin(k * Mathf.Pi); } }
                float fortTo = a.fortOn ? 1 : 0, sleepTo = a.sleepOn ? 1 : 0;
                if (a.fortK != fortTo || a.sleepK != sleepTo)
                {
                    active = true;
                    a.fortK = Mathf.MoveToward(a.fortK, fortTo, dt / (float)STANCE); a.sleepK = Mathf.MoveToward(a.sleepK, sleepTo, dt / (float)STANCE);
                }
                if (a.turnT0 >= 0) { active = true; face = Shown(a, now); }
            }
            if (!active && !camMoved && !actorsMoved && !a.live) continue;
            p = Near(p);
            a.pos = p;
            a.node.Transform = new Transform3D(Basis.FromEuler(new Vector3(0, face + yaw, 0)).Scaled(Vector3.One * sc), p + new Vector3(0, hop, 0));
            // (a flyer banks about itself, above its base, which stays level)
            if (a.floaty != null && rigs) { var up = new Vector3(0, 1.05f, 0); var roll = Basis.FromEuler(new Vector3(0, 0, bank)); a.floaty.Transform = new Transform3D(roll, up - roll * up); }
            a.live = active;
            busy |= active;
            if (!rigs || farOn) { a.live |= rigs && active; continue; }
            // the shader's numbers, when they changed and the unit is where it can be seen
            float e2 = Smooth(0, 1, a.fortK), e3 = Smooth(0, 1, a.sleepK);
            var am = new Vector4(a.gait, amt, act == 1 && a.mesh.thrusts ? 8 : act, ak); var st = new Vector4(a.seed, e2, e3, rdy);
            if (am == a.am && st == a.st) continue;
            if (p.X < viewMin.X - 3 || p.X > viewMax.X + 3 || p.Z < viewMin.Z - 3 || p.Z > viewMax.Z + 3) { a.live = true; if (!active) { a.am = new Vector4(-1, 0, 0, 0); a.live = false; } continue; }
            if (am != a.am) { a.am = am; a.body.SetInstanceShaderParameter(AM, am); a.floaty?.SetInstanceShaderParameter(AM, am); }
            if (st != a.st) { a.st = st; a.body.SetInstanceShaderParameter(ST, st); a.floaty?.SetInstanceShaderParameter(ST, st); }
        }
        actorsMoved = false;
        // the fallen: over they go, away from the blow, then into the ground
        for (int q = dying.Count - 1; q >= 0; q--)
        {
            var a = dying[q];
            float k = (float)((now - a.dieT0) / DIE);
            if (k >= 1 || farOn || !rigs) { a.node.QueueFree(); dying.RemoveAt(q); continue; }
            busy = true;
            if (k < 0) continue;
            float over = Math.Min(1, k / 0.48f), sink = Math.Max(0, (k - 0.48f) / 0.52f);
            float ang = 1.42f * over * over + 0.1f * Mathf.Sin(Math.Min(1, over * 1.0f) * Mathf.Pi) * (1 - over);
            var axis = Vector3.Up.Cross(a.fall).Normalized();
            if (axis == Vector3.Zero) axis = Vector3.Right;
            var basis = new Basis(axis, ang) * Basis.FromEuler(new Vector3(0, a.facing + yaw, 0));
            var p = Near(a.home);
            if (sink > 0 && !a.puffed) { a.puffed = true; AddPuff(a.home, now, 0.7f); }
            a.node.Transform = new Transform3D(basis.Scaled(Vector3.One * a.scale * (1 - 0.55f * sink)), p + a.fall * (0.25f * over) + new Vector3(0, -1.0f * sink * sink * a.scale, 0));
            var am = new Vector4(a.gait, 0, 4, 0.12f + 0.2f * over);
            if (am != a.am) { a.am = am; a.body.SetInstanceShaderParameter(AM, am); a.floaty?.SetInstanceShaderParameter(AM, am); }
        }
        for (int q = shots.Count - 1; q >= 0; q--)
        {
            var sh = shots[q]; float k = (float)((now - sh.t0) / sh.dur);
            if (k >= 1 || farOn) { sh.node?.QueueFree(); shots.RemoveAt(q); continue; }
            busy = true;
            if (sh.node == null)
            {
                sh.node = new MeshInstance3D { Mesh = ShotMesh(sh.kind, sh.color), MaterialOverride = SolidMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                actorRoot.AddChild(sh.node);
            }
            Vector3 from = Near(sh.from), to = from + WrapV(sh.to - sh.from);
            var at = from.Lerp(to, k) + new Vector3(0, sh.arc * 4 * k * (1 - k), 0);
            var vel = (to - from) + new Vector3(0, sh.arc * 4 * (1 - 2 * k), 0);
            var z = vel.Normalized(); var x = Vector3.Up.Cross(z); x = x.LengthSquared() < 1e-6f ? Vector3.Right : x.Normalized();
            var b = new Basis(x, z.Cross(x), z);
            if (sh.kind is "rock" or "stone") b = b * Basis.FromEuler(new Vector3(k * 9, 0, 0));
            sh.node.Transform = new Transform3D(b, at);
        }
        FarUnits(moved || busy);
        for (int q = puffs.Count - 1; q >= 0; q--)
        {
            var pf = puffs[q]; float k = (float)((now - pf.t0) / (520 * (0.5f + 0.5f * pf.size)));
            if (k >= 1) { pf.node.QueueFree(); puffs.RemoveAt(q); continue; }
            busy = true;
            if (k < 0) continue;
            pf.node.Visible = true;
            pf.node.Position = Near(pf.at) + new Vector3(0, k * 0.5f * pf.size, 0);
            pf.node.Scale = Vector3.One * ((0.5f + 1.1f * k) * pf.size);
            ((StandardMaterial3D)pf.node.MaterialOverride).AlbedoColor = new Color(1, 1, 1, 1 - k * k);
        }
        return busy;
    }
    Vector3 WrapV(Vector3 d) { d.X = Wrap(d.X, worldW); d.Z = Wrap(d.Z, worldH); return d; }
    /// The shot leaves the weapon (from where the figure's builder says its weapon ends, as the figure now stands).
    void Loose(UnitActor a, double now)
    {
        var sh = a.loose!; a.loose = null;
        if (farOn) return;
        var basis = Basis.FromEuler(new Vector3(0, Shown(a, now) + yaw, 0)).Scaled(Vector3.One * a.scale);
        sh.from = a.home + basis * (a.mesh.shoots != 0 ? a.mesh.muzzle : new Vector3(0, a.mesh.height * 0.6f, 0.2f));
        sh.t0 = now;
        shots.Add(sh);
    }
}
