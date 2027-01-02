// The game on the Fjell engine: the real ground (Land.cs), Blender models for cities and units, the camera under the
// player's hand, and the player's own turn (Play.cs). --watch leaves every realm to the computer.
using System.Numerics;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Fjell;

public sealed partial class Game
{
    /// A run set by its arguments (pictures, checks): it never writes the player's saved match.
    bool scriptedRun;
    State s = null!;
    Sight sight = null!;
    Land land = null!;
    Props props = null!;
    Models models = null!;
    int unitMesh = -1, cityMesh = -1;
    int fontTitle, fontBody, fontBig;
    double time;
    /// The point looked at, and how near (1 as the Godot map's first view; higher is nearer).
    Vector3 look; float zoom = 1;
    bool watch;

    public void Start()
    {
        string fonts = Path.Combine(Host.Resources, "art", "fonts");
        fontTitle = Eng.Face(Path.Combine(fonts, "Cinzel-700.ttf"), 22);
        fontBody = Eng.Face(Path.Combine(fonts, "AlegreyaSans-500.ttf"), 17);
        fontSmall = Eng.Face(Path.Combine(fonts, "AlegreyaSans-500.ttf"), 15);
        fontHead = Eng.Face(Path.Combine(fonts, "Cinzel-700.ttf"), 17);
        fontBig = Eng.Face(Path.Combine(fonts, "Cinzel-700.ttf"), 64);
        Eng.Build();
        props = new Props();
        models = new Models();
        var unit = Shapes.Box(0.35f, 0.5f, 0.35f, 0xffffffff); unitMesh = Eng.AddMesh(unit.v, unit.i);
        var city = Shapes.Box(0.9f, 0.6f, 0.9f, 0xffffffff); cityMesh = Eng.AddMesh(city.v, city.i, rough: 0.6f);
        Eng.Quality(4, 60);
        Eng.Title("Meridian");
        StartPlay();
        Sfx.Load();
        LoadPrefs();

        // a scripted run (pictures, checks) goes straight into a match set by its arguments; otherwise the main menu
        scriptedRun = new[] { "seed", "turns", "do", "map", "player", "zoom" }.Any(k => Host.Arg(k) != "") || Host.Flag("watch") || Host.Flag("reveal");
        bool scripted = scriptedRun;
        if (!scripted || Host.Flag("menu")) { scriptedRun = false; OpenMenu(); return; }
        long seed = long.Parse(Host.Arg("seed", "9000"));
        string size = Host.Arg("map", "duel");
        var races = size == "duel" ? new[] { "humans", "orcs" } : new[] { "humans", "orcs", "elves", "dwarves" };
        if (Host.Arg("races") != "") races = Host.Arg("races").Split(',');   // --races=elves,orcs,... picks who plays
        int me = int.Parse(Host.Arg("player", "0"));
        bool w = Host.Flag("watch");
        var st = createGame(new GameConfig { seed = seed, size = size, players = races.Select((r, k) => new PlayerConfig { race = r, ai = w || k != me }).ToList() });
        int turns = int.Parse(Host.Arg("turns", "0"));
        Ai.resetAiMemo();
        for (int lt = -1; !st.over && st.turn < turns; ) { if (st.turn != lt) { lt = st.turn; NoteFame(st); } applyAction(st, Ai.aiNextAction(st)); }
        Eng.Log($"Meridian.Fjell: {st.w}x{st.h} map, turn {st.turn}, {st.cities.Count} cities, {st.units.Count} units, {st.tiles.Count(x => x.improvement != null)} improvements, {st.tiles.Count(x => x.quarter != null)} quarters, {st.tiles.Count(x => x.wonder != null)} wonders");
        if (Host.Flag("printlog"))   // every kind of line the rules wrote to a realm's log, numbers folded (a check for stale text)
            foreach (var t in st.log.Select(l => System.Text.RegularExpressions.Regex.Replace(l.text, "[0-9]+", "#")).Distinct().OrderBy(t => t)) Eng.Log("LOG " + t);
        Begin(st, me, Host.Flag("reveal"), w);
        string z = Host.Arg("zoom", "");
        if (z != "") zoom = float.Parse(z, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// Puts a match on the board: the player's sight of it, its ground, and the camera on their first city or unit.
    void Begin(State st, int me, bool reveal, bool watchOnly)
    {
        land?.Dispose();
        s = st; watch = watchOnly;
        sight = new Sight(s, me, reveal);
        land = new Land(sight);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int built = land.Update();
        land.Veil();
        Eng.Log($"Meridian.Fjell: built {built} chunks of ground in {sw.ElapsedMilliseconds} ms");
        var home = s.cities.FirstOrDefault(c => c.owner == sight.player);
        var hu = s.units.FirstOrDefault(u => u.owner == sight.player);
        look = home != null ? Hex3.Centre(home.x, home.y) : hu != null ? Hex3.Centre(hu.x, hu.y) : Hex3.Centre(s.w / 2, s.h / 2);
        zoom = 1;
        selUnit = selCity = null; casting = null; magicOpen = realmsOpen = false;
        notices.Clear(); seenLog = s.log.Count; skipped.Clear(); walkAt.Clear(); rivalsPlaying = false; rivalHurry = false;
        ToMyTurn();
    }

    /// Where the camera stands: the Godot map's pose (tilt easing from 57 degrees far out to 43 close in, a 30 degree lens,
    /// 50 pixels to a metre at zoom 1).
    void Pose(float height)
    {
        const float fov = 30 * MathF.PI / 180;
        float pitch = Pitch();
        float d = MathF.Max(100f, height) / 2 / MathF.Tan(fov / 2) / (50 * zoom);
        eye = look + new Vector3(0, MathF.Sin(pitch), MathF.Cos(pitch)) * d;
        Eng.Camera(eye.X, eye.Y, eye.Z, look.X, look.Y, look.Z, fov, 1f, 400f);
    }

    /// Nearer than where a metre spans this many points, models use their detailed version (NAME.glb); beyond, the plain
    /// one (NAME_far.glb) where there is one. At zoom 1 a metre spans 50.
    const float DetailPixels = 64;

    /// The box of ground the screen shows: each corner's ray from the eye, met with the ground (or cut at the far plane).
    View Sight(float width, float height)
    {
        const float fov = 30 * MathF.PI / 180;
        var fwd = Vector3.Normalize(look - eye); var right = Vector3.Normalize(Vector3.Cross(fwd, Vector3.UnitY)); var up = Vector3.Cross(right, fwd);
        float ty = MathF.Tan(fov / 2), tx = ty * MathF.Max(1, width) / MathF.Max(1, height);
        float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
        foreach (var (sx, sy) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
        {
            var d = fwd + right * (sx * tx) + up * (sy * ty);
            float k = d.Y < -1e-3f ? MathF.Min((eye.Y + 0.3f) / -d.Y, 400f) : 400f;
            var g = eye + d * k;
            x0 = MathF.Min(x0, g.X); x1 = MathF.Max(x1, g.X); z0 = MathF.Min(z0, g.Z); z1 = MathF.Max(z1, g.Z);
        }
        return new View(x0 - 1.5f, x1 + 1.5f, z0 - 5f, z1 + 1.5f, eye, MathF.Max(100f, height) / 2 / ty / DetailPixels);
    }

    float lastX, lastY; bool dragging;
    Vector3? glideTo;

    /// The player's hand on the map: drag with the left button or the keys to move, the wheel to come nearer.
    /// Return or space lets every realm play a turn (all are computer players for now).
    /// Zooms toward (or away from) the ground under the pointer, so what the player points at stays under it.
    void ZoomAt(float z)
    {
        if (z == zoom) return;
        var g = Human && !menuOpen && glideTo == null ? GroundAt(mx, my) : null;
        zoom = z;
        if (g is not Vector3 g0 || (g0 - look).Length() > 30) return;
        // move the camera until that ground is back under the pointer (the tilt changes with the zoom, so twice over)
        var keepEye = eye;
        for (int k = 0; k < 2; k++)
        {
            float pitch = Pitch(), dist = MathF.Max(100f, scrH) / 2 / MathF.Tan(fovY / 2) / (50 * zoom);
            eye = look + new Vector3(0, MathF.Sin(pitch), MathF.Cos(pitch)) * dist;
            if (GroundAt(mx, my) is not Vector3 g1) break;
            var d = g0 - g1; d.Y = 0; look += d;
        }
        eye = keepEye;
    }
    /// The point on the ground under a point of the screen, or null above the horizon.
    Vector3? GroundAt(float px, float py)
    {
        var f = Vector3.Normalize(look - eye);
        var r = Vector3.Normalize(Vector3.Cross(f, Vector3.UnitY));
        var u = Vector3.Cross(r, f);
        float t = MathF.Tan(fovY / 2), nx = (px / scrW) * 2 - 1, ny = 1 - (py / scrH) * 2;
        var d = f + r * (nx * t * scrW / scrH) + u * (ny * t);
        if (d.Y >= -1e-4f) return null;
        return eye + d * ((look.Y - eye.Y) / d.Y);
    }
    void Control(double dt, in MerInput input)
    {
        float pitch = Pitch(), ppm = 50 * zoom;
        // the camera glides to what was chosen (a quarter of a second), unless the player takes it in hand
        if (glideTo is Vector3 gt)
        {
            bool hand = dragging || (input.held & (MerInput.KEY_LEFT | MerInput.KEY_RIGHT | MerInput.KEY_UP | MerInput.KEY_DOWN)) != 0;
            var gap = gt - look;
            if (hand || gap.Length() < 0.02f) { if (!hand) look = gt; glideTo = null; }
            else look += gap * MathF.Min(1, (float)dt * 12);
            if (glideTo == null) { look.X = ((look.X % land.WorldW) + land.WorldW) % land.WorldW; look.Z = ((look.Z % land.WorldH) + land.WorldH) % land.WorldH; }
        }
        if ((input.buttons & MerInput.LEFT) != 0 && (!Human || Panning))
        {
            if (dragging) { look.X -= (input.mouseX - lastX) / ppm; look.Z -= (input.mouseY - lastY) / (ppm * MathF.Sin(pitch)); }
            dragging = true;
        }
        else dragging = false;
        lastX = input.mouseX; lastY = input.mouseY;
        float step = (float)dt * 14 / zoom * ((input.mods & 1) != 0 ? 2.5f : 1);
        if ((input.held & MerInput.KEY_LEFT) != 0) look.X -= step;
        if ((input.held & MerInput.KEY_RIGHT) != 0) look.X += step;
        if ((input.held & MerInput.KEY_UP) != 0) look.Z -= step;
        if ((input.held & MerInput.KEY_DOWN) != 0) look.Z += step;
        wheelNow = input.wheel;
        if (input.wheel != 0 && !OverUi(mx, my)) ZoomAt(Math.Clamp(zoom * MathF.Pow(1.15f, input.wheel), 0.3f, 3f));
        // a trackpad pinch: spread the fingers to come nearer, pinch them to pull away
        if (input.pinch != 0 && !OverUi(mx, my)) ZoomAt(Math.Clamp(zoom * MathF.Exp(input.pinch * 1.5f), 0.3f, 3f));
        // keep the point looked at inside one copy of the world
        look.X = ((look.X % land.WorldW) + land.WorldW) % land.WorldW;
        look.Z = ((look.Z % land.WorldH) + land.WorldH) % land.WorldH;
        if (settingsOpen || keysOpen) { }
        else if (keysNow.Contains(27) && casting == null && selCity != null && !pauseOpen && !magicOpen && !realmsOpen && !reportsOpen && !pinsOpen && !pediaOpen) { selCity = null; keysNow.Remove(27); }   // Esc closes the city first
        else if (keysNow.Contains(27) && casting == null && !magicOpen && !realmsOpen && !reportsOpen && !pinsOpen && !pediaOpen) { pauseOpen = !pauseOpen; keysNow.Remove(27); }
        else if (keysNow.Contains(27) && casting == null) { magicOpen = realmsOpen = reportsOpen = pinsOpen = pediaOpen = false; keysNow.Remove(27); }
        if (!Human && (keysNow.Contains(13) || keysNow.Contains(32))) PlayRound();
    }
    /// Every realm's Fame as each turn of this match opened (from when it was started or loaded here): the result's chart.
    readonly SortedDictionary<int, double[]> fameByTurn = new(); State? fameOf;
    void NoteFame(State st)
    {
        if (!ReferenceEquals(fameOf, st)) { fameByTurn.Clear(); fameOf = st; }
        try { fameByTurn[st.turn] = st.players.Select((p, i) => fame(st, i)).ToArray(); } catch { }
    }
    bool rivalHurry;
    void PlayRound()
    {
        int t = s.turn;
        while (!s.over && s.turn == t) applyAction(s, Ai.aiNextAction(s));
        NoteFame(s);
        sight.Refresh();
        land.Update();
        land.Veil();
    }
    float Pitch() { float t = Math.Clamp((zoom - 0.55f) / 1.6f, 0, 1); t = t * t * (3 - 2 * t); return (57 + (43 - 57) * t) * MathF.PI / 180; }

    public bool Frame(double dt, in MerInput input)
    {
        time += dt;
        ReadInput(input);
        typedNow = Typed(input);
        PinTyping(input);
        PediaTyping();
        PinKeys();
        if (menuOpen) MenuDrift(dt); else Control(dt, input);
        if (!menuOpen && Human)
        {
            if (rivalsPlaying && (keysNow.Contains(32) || keysNow.Contains(13))) { rivalHurry = true; keysNow.Remove(32); keysNow.Remove(13); }
            RivalStep(rivalHurry ? 10 : dt);
            if (!rivalsPlaying) rivalHurry = false;
        }
        if (menuOpen || !Human && !watch) Sfx.Ambience(new Dictionary<string, float>(), (float)dt); else AmbienceFrame(dt);
        Pose(input.height);
        var view = Sight(input.width, input.height);
        land.Draw(view, props); models.View = view;
        props.Flush();

        var units = new List<Copy>(); var cities = new List<Copy>();
        // tile improvements (farms, mines and the rest), each a Blender model filling its tile; ruins, lairs, and resources
        var centres = new HashSet<int>(s.cities.Select(c => idx(s, c.x, c.y)));
        for (int i = 0; i < s.tiles.Count; i++)
        {
            var t = s.tiles[i];
            bool res = t.resource != null && resourceVisible(s, sight.player, t);
            if ((t.improvement == null && !t.ruin && !t.lair && !res && t.quarter == null && t.wonder == null) || centres.Contains(i) || !sight.Known(i)) continue;
            var p = land.Nearest(Hex3.Centre(i % s.w, i / s.w), look);
            if (!view.Holds(p.X, p.Z, 1.2f)) continue;
            p.Y = Hex3.TopY(t);
            int? owner = sight.OwnerAt(i);
            // a quarter or wonder fills its tile (a pillaged one sunk to half height); a wonder without a model yet shows nothing
            if (t.quarter != null && !sight.Veiled(i))
            {
                var col = owner is int qo ? Pal.Realm(s, qo) : Pal.Realm(s, -1);
                string? qrace = owner is int qo2 && qo2 >= 0 && qo2 < s.players.Count ? s.players[qo2].race : null;
                if (!(qrace != null && models.Put("quarter_" + t.quarter + "." + qrace, p, 0, 1f, col, t.pillaged ? 0.5f : 1f))) models.Put("quarter_" + t.quarter, p, 0, 1f, col, t.pillaged ? 0.5f : 1f);
                continue;
            }
            if (t.wonder != null && !sight.Veiled(i)) { models.Put("wonder_" + t.wonder, p, 0, 1f, owner is int wo ? Pal.Realm(s, wo) : Pal.Realm(s, -1)); continue; }
            if (t.improvement != null && !sight.Veiled(i))
            {   // worked in its owner's race's way (NAME.race.glb), else the base one
                var icol = owner is int o ? Pal.Realm(s, o) : Pal.Realm(s, -1);
                string? irace = owner is int io && io >= 0 && io < s.players.Count ? s.players[io].race : null;
                if (!(irace != null && models.Put(t.improvement + "." + irace, p, 0, 1f, icol))) models.Put(t.improvement, p, 0, 1f, icol);
            }
            if (t.ruin) models.Put("ruin", p, 0, 1f, Pal.Realm(s, -1));
            else if (t.lair) models.Put("lair", p, 0, 1f, Pal.Realm(s, -1));
            if (res) models.Put("res_" + t.resource, p + Hex3.ResourceAt, 0, 1f, Pal.Realm(s, -1));
        }
        shownCities.Clear(); shownUnits.Clear();
        foreach (var c0 in s.cities)
        {
            int i = idx(s, c0.x, c0.y);
            if (sight.CityShown(i) is not City c) continue;
            var p = land.Nearest(Hex3.Centre(c.x, c.y), look); p.Y = Hex3.TopY(s.tiles[i]);
            if (!view.Holds(p.X, p.Z, 2.5f)) continue;
            int tier = c.size <= 3 ? 0 : c.size <= 7 ? 1 : c.size <= 12 ? 2 : 3;
            string model = tier switch { 0 => "city_hamlet", 1 => "city_town", 2 => "city_city", _ => "city_great" };
            shownCities.Add((c, p));
            // each race builds its own town (city_TIER.race.glb), else the base one
            string? crace = c.owner >= 0 && c.owner < s.players.Count ? s.players[c.owner].race : null;
            float cs = (c.capital ? 1.06f : 1f) * 1.5f;
            if (!(crace != null && models.Put(model + "." + crace, p, 0, cs, Pal.Realm(s, c.owner))) && !models.Put(model, p, 0, cs, Pal.Realm(s, c.owner))) { var k = Shapes.At(p.X, p.Y, p.Z); Tint(ref k, Pal.Realm(s, c.owner)); cities.Add(k); }
        }
        foreach (var u in s.units)
        {
            int i = idx(s, u.x, u.y);
            if (!sight.Seen(i)) continue;
            var p = land.Nearest(Hex3.Centre(u.x, u.y), look); p.Y = Hex3.TopY(s.tiles[i]);
            if (!view.Holds(p.X, p.Z, 1.5f)) continue;
            bool inCity = sight.CityShown(i) != null;
            var at = Lunge(u.id, Walk(u.id, new Vector3(p.X + (inCity ? 0.6f : 0), p.Y, p.Z + (inCity ? 0.5f : 0)), (float)dt));
            shownUnits.Add((u, at));
            // each race's own look (unit.race.glb from the Blender scripts), else the base figure
            string? race = u.owner >= 0 && u.owner < s.players.Count ? s.players[u.owner].race : null;
            string um = UnitModel(u.type);
            // alive on the board: fliers hover up and down, everyone else breathes a little
            float ph = (float)time * 1.7f + u.id * 1.37f;
            bool flies = unitDef(s, u).flying;
            if (flies) at.Y += 0.12f + MathF.Sin(ph) * 0.06f;
            float usz = 1.3f * (flies ? 1f : 1f + MathF.Sin(ph * 1.3f) * 0.012f);
            float yaw = Facing(u.id, (float)dt), squash = 1;
            // on the march: a sway from side to side with each stride, and a dip as each foot lands
            if (!flies && walkFace.TryGetValue(u.id, out var wf) && time - wf.t < 0.08)
            {
                float st = (float)time * 14;
                yaw += MathF.Sin(st) * 0.13f; squash = 1 - 0.06f * MathF.Abs(MathF.Cos(st));
            }
            // a lunge or a stagger tips the figure; at rest, a ground unit shifts its weight from foot to foot now and then
            Vector3 lax = default; float lean = 0;
            if (leanNow.Remove(u.id, out var ln)) { lax = ln.axis; lean = ln.angle; }
            else if (!flies) { lax = new Vector3(MathF.Cos(yaw), 0, -MathF.Sin(yaw)); lean = MathF.Sin(ph * 0.55f) * 0.035f; }
            if (!(race != null && models.Put(um + "." + race, at, yaw, usz, Pal.Realm(s, u.owner), squash, lax, lean)) && !models.Put(um, at, yaw, usz, Pal.Realm(s, u.owner), squash, lax, lean)) { var k = Shapes.At(at.X, at.Y, at.Z); Tint(ref k, Pal.Realm(s, u.owner)); units.Add(k); }
        }
        // the fallen sink away over a second (no one stands on their tile for the draw above any more)
        fallen.RemoveAll(f => time - f.t0 > 1.1);
        foreach (var f in fallen)
        {
            float k = (float)Math.Clamp((time - f.t0 - 0.15) / 0.95, 0, 1);
            var at = FxAt(f.x, f.y, -0.55f * k * k);
            if (sight.CityShown(idx(s, f.x, f.y)) != null) { at.X += 0.6f; at.Z += 0.5f; }   // where it stood beside the town
            if (!view.Holds(at.X, at.Z, 1.5f)) continue;
            string? race = f.owner >= 0 && f.owner < s.players.Count ? s.players[f.owner].race : null;
            string um = UnitModel(f.type); float sz = 1.3f * (1 - 0.45f * k);
            // it topples as it goes down
            float kt = (float)Math.Clamp((time - f.t0) / 0.5, 0, 1), fall = 1.25f * kt * kt;
            var fax = new Vector3(1, 0, 0.35f);
            if (!(race != null && models.Put(um + "." + race, at, 0, sz, Pal.Realm(s, f.owner), 1, fax, fall))) models.Put(um, at, 0, sz, Pal.Realm(s, f.owner), 1, fax, fall);
        }
        Eng.Put(cityMesh, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(cities));
        Eng.Put(unitMesh, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(units));
        models.Flush();

        DrawRings();
        if (!menuOpen) DrawLens();
        Eng.Light(Sky.Day((float)time));

        // A line of words
        float W = input.width;
        if (keysNow.Contains(1073741882) && !menuOpen && Human) { keysNow.Remove(1073741882); if (pediaOpen) pediaOpen = false; else OpenPedia(); Sfx.Tap(); }
        if (keysNow.Contains(1073741882) || keysNow.Contains('/')) { keysOpen = !keysOpen; settingsOpen = false; keysNow.Remove(1073741882); keysNow.Remove('/'); }
        if (menuOpen) { if (!SettingsPanel() && !KeysPanel()) Menu(); return !quitAsked; }
        if (Human || watch) { DrawOverlay(); DrawFx(); }
        DrawPinsOnMap();
        if (rivalsPlaying) RivalBanner(); else LensLabels();
        uiRects.Add((0, 0, W, 56));
        Eng.Fall(0, 0, W, 56, new Rgba(0.05f, 0.05f, 0.06f, 0.92f), new Rgba(0.05f, 0.05f, 0.06f, 0.70f));
        Eng.Line(0, 56, W, 56, 1, new Rgba(0.93f, 0.74f, 0.41f, 0.6f));
        Eng.Text(24, 36, "MERIDIAN", fontTitle, new Rgba(0.93f, 0.74f, 0.41f));
        var pl = s.players[sight.player];
        if (time >= incomeAt) { incomeAt = time + 0.5; try { inc = income(s, sight.player); } catch { } }   // what the realm makes a turn, refreshed twice a second
        static string Signed(double v) => v >= 0 ? $"+{v:0}" : $"{v:0}";
        string cityCount = Plural(s.cities.Count(c => c.owner == sight.player), "city", "cities");
        // the fullest line that fits left of the buttons in this window
        string dread = s.dark.fallen || s.dark.dread < 1 ? "" : $"   ·   Dread {s.dark.dread:0}";
        var lines = new[]
        {
            $"Turn {s.turn}   ·   {cityCount}   ·   {pl.gold:0} gold ({Signed(inc.gold)})   ·   {pl.mana:0} mana ({Signed(inc.mana)})   ·   Circle {pl.circle}{dread}",
            $"Turn {s.turn}   ·   {cityCount}   ·   {pl.gold:0} gold ({Signed(inc.gold)})   ·   {pl.mana:0} mana ({Signed(inc.mana)})   ·   Circle {pl.circle}",
            $"Turn {s.turn}  ·  {cityCount}  ·  {pl.gold:0} gold ({Signed(inc.gold)})  ·  {pl.mana:0} mana  ·  Circle {pl.circle}",
            $"Turn {s.turn}  ·  {pl.gold:0} gold ({Signed(inc.gold)})  ·  {pl.mana:0} mana",
            $"Turn {s.turn}  ·  {pl.gold:0} gold",
        };
        float room = W - 600 - 200;
        string line = lines.FirstOrDefault(l => Eng.Width(l, fontBody) <= room) ?? lines[^1];
        Eng.Text(200, 35, line, fontBody, new Rgba(0.93f, 0.92f, 0.88f));
        topLineEnd = 200 + Eng.Width(line, fontBody);
        if (!PediaPanel()) { DrawPanels(); MapClicks(); TopBarTip(); }
        if (SettingsPanel() || KeysPanel()) { }
        else if (pauseOpen) Pause();
        return !quitAsked;
    }

    float topLineEnd = 480;
    double breakAt; JsMap<IncomeBreakdown>? brk;
    /// Pointing at the top line: where the realm's gold and mana come from and go, line by line.
    void TopBarTip()
    {
        if (!Human || my >= 56 || mx < 200 || mx > topLineEnd || pediaOpen) return;
        if (brk == null || time >= breakAt) { breakAt = time + 0.5; try { brk = incomeBreakdown(s, sight.player); } catch { return; } }
        static string Label(string l) => l switch
        {
            "@percent" => "Bonuses and penalties in cities", "@rounding" => "Rounding", "@heroGifts" => "Gifts of heroes", "@manaUpkeep" => "Upkeep, paid in mana",
            "@unitUpkeep" => "Unit upkeep", "@buildingUpkeep" => "Building upkeep", _ => l,
        };
        var rows = new List<(string text, double n, bool head)>();
        foreach (var (k, title) in new[] { ("gold", "GOLD"), ("mana", "MANA") })
        {
            var b = brk[k];
            rows.Add(($"{title} A TURN", b.total, true));
            // the largest sources, then what is paid out, every line of it
            var gain = b.lines.Where(l => l.n >= 0.5).OrderByDescending(l => l.n).ToList();
            foreach (var l in gain.Take(6)) rows.Add((Label(l.label), l.n, false));
            if (gain.Count > 6) rows.Add(("Other sources", gain.Skip(6).Sum(l => l.n), false));
            foreach (var l in b.lines.Where(l => l.n <= -0.5).OrderBy(l => l.n)) rows.Add((Label(l.label), l.n, false));
        }
        float tw = rows.Max(r => Eng.Width(r.text, r.head ? fontSmall : fontSmall)) + 90, th = 14 + rows.Count * 21 + 8;
        float tx = Math.Clamp(mx - tw / 2, 8, scrW - tw - 8), ty = 62;
        Eng.Box(tx, ty, tw, th, 8, new Rgba(0.05f, 0.05f, 0.06f, 0.96f));
        float ly = ty + 24;
        foreach (var (text, n, head) in rows)
        {
            if (head && ly > ty + 30) ly += 6;
            Eng.Text(tx + 12, ly, text, fontSmall, head ? new Rgba(0.93f, 0.74f, 0.41f) : new Rgba(0.93f, 0.92f, 0.88f));
            string v = n >= 0 ? $"+{n:0}" : $"{n:0}";
            Eng.Text(tx + tw - 12 - Eng.Width(v, fontSmall), ly, v, fontSmall, n >= 0 ? new Rgba(0.93f, 0.92f, 0.88f) : new Rgba(0.85f, 0.35f, 0.3f));
            ly += 21;
        }
    }
    double incomeAt; Income inc = new();
    static string Plural(int n, string one, string many) => $"{n} {(n == 1 ? one : many)}";

    /// Which model stands for a unit: its own where there is one, else its kind's.
    static string UnitModel(string type) => type switch
    {
        "warrior" or "spearman" or "archer" or "horseman" or "scout" or "settler" or "builder" or "catapult" or "galley" or "swordsman" => type,
        "warbear" or "bannerguard" or "treant" or "runegolem" or "wartroll" or "cavespider" or "boghydra" or "badgerriders" or "emberwyrmling" or "tideserpent" or "djinn" or "bonecolossus" or "drakerider" or "skyrider" => type,
        "champion" or "pikeman" or "crossbowman" or "ranger" or "warlord" or "pathfinder" or "outrider" or "horsearcher" or "cataphract" or "knight" or "paladin" => type,
        "batteringram" or "siegetower" or "trebuchet" or "bombard" or "ballista" or "scorpion" => type,
        "cleric" or "highpriest" or "mage" or "pyromancer" or "seer" or "oracle" or "warlock" or "necromancer" or "archmage" or "sage" => type,
        "longship" or "ironprow" or "trireme" or "warship" or "manofwar" => type,
        "mirage" => "warrior",   // a false soldier: it looks like a Warrior on purpose
        _ => UNITS.TryGetValue(type, out var d) ? d.cls switch
        {
            "melee" => "swordsman", "anticav" => "spearman", "ranged" => "archer", "cavalry" => "horseman", "siege" => "catapult",
            "naval" => "galley", "arcane" => "mage", "scout" => "scout", "civilian" => "builder", _ => "warrior",
        } : "warrior",
    };

    /// Where each unit is drawn: it walks to its tile (about three tiles a second, with a light step) instead of jumping there;
    /// a unit far from where it was (a long move off screen, or the camera going round the world) is put there at once.
    readonly Dictionary<int, Vector3> walkAt = new();
    /// Which way each walking unit faces and when it last took a step: it turns to its road, then back to face the viewer.
    readonly Dictionary<int, (float yaw, double t)> walkFace = new();
    readonly Dictionary<int, float> faceNow = new();
    float Facing(int id, float dt)
    {
        float want = walkFace.TryGetValue(id, out var f) && time - f.t < 0.7 ? f.yaw : 0;
        float cur = faceNow.TryGetValue(id, out var c) ? c : 0;
        float diff = MathF.IEEERemainder(want - cur, MathF.Tau);
        cur += diff * Math.Min(1, dt * 9); faceNow[id] = cur;
        return cur;
    }
    Vector3 Walk(int id, Vector3 target, float dt)
    {
        if (!walkAt.TryGetValue(id, out var at) || Vector3.Distance(at, target) > 9f || watch && !Human && dt > 0.2f) { walkAt[id] = target; return target; }
        var d = target - at; float len = d.Length(), step = 6.5f * dt;
        if (len <= step) { walkAt[id] = target; return target; }
        at += d / len * step; walkAt[id] = at;
        walkFace[id] = (MathF.Atan2(d.X, d.Z), time);
        return at + new Vector3(0, MathF.Abs(MathF.Sin((float)time * 14)) * 0.08f, 0);
    }

    static void Tint(ref Copy k, Col c) { var (r, g, b) = c.Linear; k.r = r; k.g = g; k.b = b; }
}

public static class Sky
{
    /// A clear day: 31 numbers in the order MerApi.light reads them.
    public static float[] Day(float time) => new float[]
    {
        0.42f, 0.78f, 0.46f,    1.2f, 1.14f, 1.02f,    0.30f, 0.34f, 0.42f,    0.14f, 0.12f, 0.10f,
        0.62f, 0.70f, 0.80f,    80, 420,    0.72f, 0.80f, 0.90f,    0.30f, 0.48f, 0.78f,
        0.92f, time, 1.08f, 1.06f,    1, 1, 1,    0,
    };
}

public static class Shapes
{
    public static uint Rgb(uint rgb, float a = 1) => ((rgb >> 16) & 255) | (((rgb >> 8) & 255) << 8) | ((rgb & 255) << 16) | ((uint)MathF.Round(a * 255) << 24);
    public static unsafe Copy At(float x, float y, float z, float scale = 1)
    {
        var c = new Copy(); c.m[0] = scale; c.m[5] = scale; c.m[10] = scale; c.m[12] = x; c.m[13] = y; c.m[14] = z; c.m[15] = 1; c.r = c.g = c.b = c.a = 1; return c;
    }
    public static void Tint(ref Copy c, uint rgb) { c.r = ((rgb >> 16) & 255) / 255f; c.g = ((rgb >> 8) & 255) / 255f; c.b = (rgb & 255) / 255f; }
    static Vertex V(float x, float y, float z, float nx, float ny, float nz, uint col) => new() { x = x, y = y, z = z, nx = nx, ny = ny, nz = nz, u = x * 0.5f, v = z * 0.5f, rgba = col };
    /// A hexagonal column: its top at y, sides down to `depth` below.
    public static void Hex(List<Vertex> v, List<uint> ix, float cx, float y, float cz, float r, uint col, float depth)
    {
        uint b = (uint)v.Count;
        v.Add(V(cx, y, cz, 0, 1, 0, col));
        for (int k = 0; k < 6; k++) { float a = MathF.PI / 180 * (60 * k - 30); v.Add(V(cx + r * MathF.Cos(a), y, cz + r * MathF.Sin(a), 0, 1, 0, col)); }
        for (uint k = 0; k < 6; k++) { ix.Add(b); ix.Add(b + 1 + (k + 1) % 6); ix.Add(b + 1 + k); }
        if (depth <= 0) return;
        uint dark = (col & 0xff000000) | (uint)(((col & 0xff) * 0.7f)) | ((uint)(((col >> 8) & 0xff) * 0.7f) << 8) | ((uint)(((col >> 16) & 0xff) * 0.7f) << 16);
        for (int k = 0; k < 6; k++)
        {
            float a0 = MathF.PI / 180 * (60 * k - 30), a1 = MathF.PI / 180 * (60 * (k + 1) - 30), am = (a0 + a1) / 2;
            float nx = MathF.Cos(am), nz = MathF.Sin(am); uint s0 = (uint)v.Count;
            v.Add(V(cx + r * MathF.Cos(a0), y, cz + r * MathF.Sin(a0), nx, 0, nz, dark)); v.Add(V(cx + r * MathF.Cos(a1), y, cz + r * MathF.Sin(a1), nx, 0, nz, dark));
            v.Add(V(cx + r * MathF.Cos(a1), y - depth, cz + r * MathF.Sin(a1), nx, 0, nz, dark)); v.Add(V(cx + r * MathF.Cos(a0), y - depth, cz + r * MathF.Sin(a0), nx, 0, nz, dark));
            ix.Add(s0); ix.Add(s0 + 1); ix.Add(s0 + 2); ix.Add(s0); ix.Add(s0 + 2); ix.Add(s0 + 3);
        }
    }
    public static (Vertex[] v, uint[] i) Box(float w, float h, float d, uint col)
    {
        var v = new List<Vertex>(); var ix = new List<uint>();
        void Q(float ax, float ay, float az, float bx, float by, float bz, float cx, float cy, float cz, float dx, float dy, float dz, float nx, float ny, float nz)
        { uint k = (uint)v.Count; v.Add(V(ax, ay, az, nx, ny, nz, col)); v.Add(V(bx, by, bz, nx, ny, nz, col)); v.Add(V(cx, cy, cz, nx, ny, nz, col)); v.Add(V(dx, dy, dz, nx, ny, nz, col)); ix.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }); }
        float x = w / 2, z = d / 2;
        Q(-x, 0, z, x, 0, z, x, h, z, -x, h, z, 0, 0, 1); Q(x, 0, -z, -x, 0, -z, -x, h, -z, x, h, -z, 0, 0, -1);
        Q(x, 0, z, x, 0, -z, x, h, -z, x, h, z, 1, 0, 0); Q(-x, 0, -z, -x, 0, z, -x, h, z, -x, h, -z, -1, 0, 0);
        Q(-x, h, z, x, h, z, x, h, -z, -x, h, -z, 0, 1, 0);
        return (v.ToArray(), ix.ToArray());
    }
}
