// The units and cities of the 3D map: one node each, with meshes shared per (type, colour, variant). Units slide and hop to where
// the state now has them, lunge when they strike and leave a puff when they die. Nothing here waits: the state has already changed.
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
        public bool spent, shown;
        public Vector3 pos;   // where it is drawn now (for the flat labels)
    }
    sealed class CityActor { public City c = null!; public string key = ""; public MeshInstance3D node = null!; public int tile; public bool dim; }
    sealed class Puff { public MeshInstance3D node = null!; public double t0; public Vector3 at; }

    readonly Dictionary<int, UnitActor> actors = new();
    readonly Dictionary<int, CityActor> cityActors = new();
    readonly List<Puff> puffs = new();
    static ArrayMesh? puffMesh, fortMesh;
    bool actorsMoved;

    void ClearActors()
    {
        foreach (var a in actors.Values) a.node.QueueFree();
        foreach (var a in cityActors.Values) a.node.QueueFree();
        foreach (var p in puffs) p.node.QueueFree();
        actors.Clear(); cityActors.Clear(); puffs.Clear();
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
            }
            a.u = u;
            if (a.key != key)
            {
                a.key = key; a.mesh = Figures.Get(s, u);
                a.body.Mesh = a.mesh.body;
                if (a.mesh.floaty != null) { a.floaty ??= NewChild(a.node); a.floaty.Mesh = a.mesh.floaty; }
                else if (a.floaty != null) { a.floaty.QueueFree(); a.floaty = null; }
            }
            if (a.tile != i)
            {
                // it moved: slide there, a hop per tile (or jump, when in a hurry or when it went far)
                int steps = dist(s, a.tile % s.w, a.tile / s.w, u.x, u.y);
                if (!snap && steps <= 5)
                {
                    a.from = a.pos == Vector3.Zero ? a.home : new Vector3(a.pos.X, a.home.Y, a.pos.Z);
                    a.moving = true; a.hops = Math.Max(1, steps); a.moveDur = Math.Min(620, 170 * a.hops + 60);
                    a.moveT0 = Math.Max(now, a.lungeT0 >= 0 ? a.lungeT0 + 260 : now);
                    a.fromFacing = a.facing;
                    var d = home - a.from; d.X = Wrap(d.X, worldW); d.Z = Wrap(d.Z, worldH);
                    if (d.LengthSquared() > 0.01f) a.facing = Face(Mathf.Atan2(d.X, d.Z), a.mesh.ship);
                }
                a.tile = i;
            }
            a.home = home; a.scale = scale;
            bool spent = u.owner == me && u.moves <= 0 && (civ || u.attacksLeft <= 0) && s.current == me;
            if (spent != a.spent || a.body.MaterialOverride == null)
            {
                a.spent = spent;
                a.body.MaterialOverride = spent ? SpentMat : SolidMat;
                if (a.floaty != null) a.floaty.MaterialOverride = a.body.MaterialOverride;
            }
            else if (a.floaty != null && a.floaty.MaterialOverride == null) a.floaty.MaterialOverride = a.body.MaterialOverride;
            // dug in: a ring of stakes round the base
            bool fort = u.fortified > 0 && !civ && !inCity;
            if (fort && a.fort == null) { a.fort = NewChild(a.node); a.fort.Mesh = fortMesh ??= FortMesh(); a.fort.MaterialOverride = SolidMat; }
            if (a.fort != null) a.fort.Visible = fort;
        }
        if (actors.Count > live.Count) foreach (int id in actors.Keys.Where((id) => !live.Contains(id)).ToList())
        {
            var a = actors[id];
            // gone: if it died where the viewer can see, it leaves a puff (a settler that became a city does not)
            bool dead = !s.units.Contains(a.u);
            if (dead && changed && !Fast && c.Seen(a.tile) && !c.cityAt.ContainsKey(a.tile)) AddPuff(a.home, now);
            a.node.QueueFree(); actors.Remove(id);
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
    void AddPuff(Vector3 at, double now)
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
        puffs.Add(new Puff { node = node, t0 = now, at = at });
    }

    public void Strike(int unitId, int toTile)
    {
        var s = State;
        if (s == null || Fast || !actors.TryGetValue(unitId, out var a)) return;
        var to = Hex3.Centre(toTile % s.w, toTile / s.w);
        var d = to - a.home; d.X = Wrap(d.X, worldW); d.Z = Wrap(d.Z, worldH); d.Y = 0;
        if (d.LengthSquared() < 0.01f) return;
        a.lungeDir = d.Normalized(); a.lungeT0 = Clock;
        a.facing = Face(Mathf.Atan2(d.X, d.Z), a.mesh.ship);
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
        float t = (float)(now / 1000.0);
        // ships rock and flying things hover, when the level of quality has things move and they are near enough to be seen as themselves
        bool bobbing = Gfx.L.Animated && !farOn;
        foreach (var ca in cityActors.Values)
        {
            if (!camMoved && !actorsMoved) break;
            var s = State!;
            var p = Near(Hex3.Centre(ca.c.x, ca.c.y)); p.Y = Hex3.TopY(s.tiles[ca.tile]);
            ca.node.Position = p;
            ca.node.Scale = new Vector3(1.28f, 1.55f, 1.28f);
        }
        foreach (var a in actors.Values)
        {
            Vector3 p = a.home; float hop = 0, sc = a.scale, face = a.facing; bool active = false;
            if (a.moving)
            {
                float k = (float)((now - a.moveT0) / a.moveDur);
                if (k >= 1) a.moving = false;
                else
                {
                    k = Mathf.Clamp(k, 0, 1); active = true;
                    var d = a.home - a.from; d.X = Wrap(d.X, worldW); d.Z = Wrap(d.Z, worldH);
                    float e = k * k * (3 - 2 * k);
                    p = a.home - d * (1 - e);
                    if (!a.mesh.ship) hop = Mathf.Abs(Mathf.Sin(k * a.hops * Mathf.Pi)) * 0.3f;
                    face = Mathf.LerpAngle(a.fromFacing, a.facing, Mathf.Clamp(k * 4, 0, 1));
                }
            }
            if (a.lungeT0 >= 0)
            {
                float k = (float)((now - a.lungeT0) / 260);
                if (k >= 1) a.lungeT0 = -1;
                else if (k >= 0) { active = true; float e = Mathf.Sin(k * Mathf.Pi); p += a.lungeDir * (0.55f * e); hop += 0.1f * e; }
            }
            if (a.bornT0 >= 0)
            {
                float k = (float)((now - a.bornT0) / 180);
                if (k >= 1) a.bornT0 = -1; else { active = true; sc *= 0.6f + 0.4f * k; }
            }
            bool bob = bobbing && (a.mesh.ship || a.floaty != null);
            if (!active && !camMoved && !actorsMoved && !bob) continue;
            p = Near(p);
            a.pos = p;
            float roll = 0;
            if (a.mesh.ship && bobbing) { roll = Mathf.Sin(t * 1.3f + a.id) * 0.035f; hop += Mathf.Sin(t * 1.7f + a.id * 2) * 0.012f; }
            a.node.Transform = new Transform3D(Basis.FromEuler(new Vector3(roll * 0.6f, face + yaw, roll)).Scaled(Vector3.One * sc), p + new Vector3(0, hop, 0));
            if (a.floaty != null && bobbing) a.floaty.Position = new Vector3(0, 0.1f + Mathf.Sin(t * 2.1f + a.id) * 0.06f, 0);
            busy |= active;
        }
        actorsMoved = false;
        FarUnits(moved || busy);
        for (int q = puffs.Count - 1; q >= 0; q--)
        {
            var pf = puffs[q]; float k = (float)((now - pf.t0) / 520);
            if (k >= 1) { pf.node.QueueFree(); puffs.RemoveAt(q); continue; }
            busy = true;
            pf.node.Position = Near(pf.at) + new Vector3(0, k * 0.5f, 0);
            pf.node.Scale = Vector3.One * (0.5f + 1.1f * k);
            ((StandardMaterial3D)pf.node.MaterialOverride).AlbedoColor = new Color(1, 1, 1, 1 - k * k);
        }
        return busy;
    }
}
