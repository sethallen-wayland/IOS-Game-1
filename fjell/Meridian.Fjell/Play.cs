// The player's own turn: choosing units and cities on the map, giving orders, the unit card, the city panel, the
// captured-city choice, and ending the turn. Drawn with the engine's sketch layer (immediate mode: each frame draws its
// panels and asks whether a button was pressed).
//
// Scripted runs (for pictures and checks) pass --do="step;step;..." with one step a frame:
//   tile:X,Y      left-click that tile          rtile:X,Y   right-click it (an order for the chosen unit)
//   click:PX,PY   left-click a point on screen  key:K       a key (a letter, or a number such as 13 for return)
//   sel:TYPE      choose the first own unit of that type     city   choose the first own city
//   rel:DX,DY     right-click a tile this far from the chosen unit
//   imp[:KIND]    look at the first tile with an improvement (of that kind)
//   look:X,Y      look at a tile                wait:N      do nothing for N frames
using System.Numerics;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Fjell;

public sealed partial class Game
{
    int? selUnit, selCity;
    readonly HashSet<int> skipped = new();
    int fontSmall, fontHead;
    int ringMesh = -1;
    string toast = ""; double toastUntil;
    string autoNote = ""; double autoUntil;
    float cityScroll;

    // the camera as last posed, for turning the mouse into a tile and a tile into a point on screen
    Vector3 eye; float fovY = 30 * MathF.PI / 180, scrW = 1600, scrH = 900;

    // the mouse this frame
    float mx, my, pressX, pressY; bool leftDown, dragged, pressOnUi, leftClick, rightClick;
    readonly List<(float x, float y, float w, float h)> uiRects = new(), uiPrev = new();
    readonly List<int> keysNow = new();
    bool clickUsed;

    // a script of steps, one a frame
    readonly Queue<string> script = new();
    int scriptWait = 3;

    bool Human => !watch;
    bool MyTurn => Human && !s.over && s.current == sight.player;

    void StartPlay()
    {
        var m = new Mb { Jit = 0, Glow = 1.6f };
        for (int k = 0; k < 6; k++)
        {
            var a = Hex3.Cnr[k]; var b = Hex3.Cnr[(k + 1) % 6];
            Vector3 ai = a * 0.80f, bi = b * 0.80f, ao = a * 0.95f, bo = b * 0.95f;
            m.Quad(ai, ao, bo, bi, Col.White, new Vector3(0, -1, 0));
        }
        ringMesh = m.Upload(Surface.Unlit);
        foreach (var step in Host.Arg("do", "").Split(';', StringSplitOptions.RemoveEmptyEntries)) script.Enqueue(step.Trim());
    }

    /// Hands the turn round to the player: the computer realms play until it comes back.
    void ToMyTurn()
    {
        if (!Human) return;
        foesBefore = s.players.Where(o => o.id != sight.player && atWar(s, sight.player, o.id)).Select(o => o.id).ToHashSet();
        heldBefore = s.cities.Where(c => c.owner == sight.player).Select(c => c.id).ToList();
        // the other realms take their turns one after another, with a moment to watch any that act where you can see
        if ((!scriptedRun || Host.Flag("paced")) && !s.over && s.current != sight.player) { rivalsPlaying = true; rivalWait = 0.35; return; }
        int guard = 0;
        FxBefore();
        while (!s.over && s.current != sight.player && guard++ < 20000) applyAction(s, Ai.aiNextAction(s));
        MyTurnOpens();
    }
    HashSet<int> foesBefore = new(); List<int> heldBefore = new();
    bool rivalsPlaying; double rivalWait; string rivalLabel = "";

    /// One step of the other realms' turns, each frame while they play: a realm that acted in sight is given a moment on screen.
    void RivalStep(double dt)
    {
        if (!rivalsPlaying) return;
        if ((rivalWait -= dt) > 0) return;
        if (s.over || s.current == sight.player) { rivalsPlaying = false; rivalLabel = ""; MyTurnOpens(); return; }
        int r = s.current, guard = 0;
        FxBefore();
        var before = fxUnits; var cBefore = fxCities;
        var blows = new List<(int unit, int x, int y)>();
        while (!s.over && s.current == r && guard++ < 5000)
        {
            var act = Ai.aiNextAction(s);
            applyAction(s, act);
            if (act.type is "attack" or "attackCity") blows.Add((act.unit, act.x, act.y));
        }
        sight.Refresh(); land.Update(); land.Veil();
        foreach (var (bu, bx, by) in blows)   // each blow struck in sight is seen: the attacker lunges at its mark
            if (unitById(s, bu) is Unit au && sight.Seen(idx(s, au.x, au.y))) lunges[bu] = (FxAt(bx, by, 0), time);
        int seenActs = 0;
        foreach (var u in s.units)
            if (u.owner == r && sight.Seen(idx(s, u.x, u.y)) && (!before.TryGetValue(u.id, out var b) || b.x != u.x || b.y != u.y || Math.Abs(b.hp - u.hp) > 0.5)) seenActs++;
        (int x, int y)? struck = null;   // the first of your own units or cities struck this step: the camera turns to it
        foreach (var u in s.units)
            if (u.owner != r && before.TryGetValue(u.id, out var b) && Math.Abs(b.hp - u.hp) > 0.5 && sight.Seen(idx(s, u.x, u.y)))
            {
                seenActs += 2;
                if (u.owner == sight.player && b.hp > u.hp) struck ??= (u.x, u.y);
            }
        foreach (var c in s.cities)
            if (c.owner == sight.player && cBefore.TryGetValue(c.id, out var cb0) && cb0.hp > c.hp + 0.5) struck ??= (c.x, c.y);
        if (struck is (int sx, int sy) && !rivalHurry)
        {
            var to = land.Nearest(Hex3.Centre(sx, sy), look) with { Y = 0 };
            if ((to - look).Length() < 40) glideTo = to;
        }
        foreach (var c in s.cities)
            if (cBefore.TryGetValue(c.id, out var cb) && (cb.owner != c.owner || Math.Abs(cb.hp - c.hp) > 0.5) && sight.Seen(idx(s, c.x, c.y))) seenActs += 2;
        FxAfter();
        rivalLabel = seenActs > 0 ? $"{Cap(knownName(s, sight.player, r))} {(hasMet(s, sight.player, r) ? "are" : "is")} moving" : "";
        rivalWait = seenActs == 0 ? 0.02 : Math.Min(1.1, 0.5 + 0.1 * seenActs);   // a long wait only for a realm busy in sight; Space hurries
    }

    /// Draws whose turn it is while the other realms play.
    void RivalBanner()
    {
        if (!rivalsPlaying) return;
        string t = rivalLabel != "" ? rivalLabel + "   (Space to hurry)" : "The other realms take their turns";
        float tw = Eng.Width(t, fontSmall) + 28;
        Eng.Box((scrW - tw) / 2, 64, tw, 28, 14, new Rgba(0.07f, 0.07f, 0.08f, 0.9f));
        Eng.Text((scrW - tw) / 2 + 14, 83, t, fontSmall, Gold);
    }

    void MyTurnOpens()
    {
        lostCity = heldBefore.Select(id => cityById(s, id)).FirstOrDefault(c => c == null || c.owner != sight.player) is City lc ? (lc.name, lc.owner) : heldBefore.Any(id => cityById(s, id) == null) ? ("A city", -1) : null;
        newFoe = s.players.FirstOrDefault(o => o.id != sight.player && o.alive && !foesBefore.Contains(o.id) && atWar(s, sight.player, o.id))?.id;
        skipped.Clear();
        Advised();
        sight.Refresh(); land.Update(); land.Veil();
        FxAfter();
        if (selUnit is int u && (unitById(s, u) is not Unit uu || uu.owner != sight.player)) selUnit = null;
        if (selCity is int c && (cityById(s, c) is not City cc || cc.owner != sight.player)) selCity = null;
        if (selUnit == null && selCity == null) NextWaiting();
        NoteFame(s);
        int had = notices.Count;
        TakeNotices();
        if (s.over) { if (s.winner == sight.player) Sfx.Win(); else Sfx.Lose(); }
        else { Sfx.TurnStart(); if (notices.Skip(Math.Min(had, notices.Count)).Any(n => n.text.Contains(" completed ") || n.text.Contains(" repaired "))) Sfx.Built(); else if (notices.Count > had) Sfx.Notify(); NewTurnBanner(); WarBanner(); if (!scriptedRun) Save(quiet: true); }
    }

    /// Kept for the captured-city choice: nothing is chosen for the player any more (the Magic panel and the unit card do it).
    void Advised() { }
    static string SPELLS_BY_ID(string? id) => id == null ? "" : SPELL_BY_ID.TryGetValue(id, out var d) ? d.name : id;
    string UnitName(Unit? u) => u == null ? "" : unitDefFor(s.players[u.owner].race, u.type).name;

    bool Act(Act a)
    {
        string? why = canDo(s, a);
        if (why != null) { Toast(why); return false; }
        var actor = a.unit != 0 || a.type is "move" or "goto" or "attack" or "attackCity" ? unitById(s, a.unit) : null;
        int unitsBefore = s.units.Count, foes = s.units.Count(u => u.owner != sight.player);
        int citiesBefore = s.cities.Count(c => c.owner == sight.player);
        FxBefore();
        applyAction(s, a);
        SoundOf(a, actor, foes, citiesBefore);
        sight.Refresh(); land.Update(); land.Veil();
        FxAfter(a);
        if (selUnit is int id && unitById(s, id) == null) selUnit = null;
        _ = unitsBefore;
        return true;
    }
    void SoundOf(Act a, Unit? actor, int foesBefore, int citiesBefore)
    {
        var kind = actor != null ? Sfx.KindOf(unitDef(s, actor)) : ("foot", "melee");
        switch (a.type)
        {
            case "goto": case "move": Sfx.Move(kind.Item1); break;
            case "attack": case "attackCity":
                Sfx.Attack(kind.Item2);
                if (s.units.Count(u => u.owner != sight.player) < foesBefore) Sfx.Death();
                if (s.cities.Count(c => c.owner == sight.player) > citiesBefore) Sfx.Captured();
                break;
            case "found": Sfx.Found(); break;
            case "work": case "queue": Sfx.Work(); break;
            case "study": case "path": case "promote": Sfx.Learn(); break;
            case "cast": case "shape": Sfx.Magic(); break;
            case "fate": Sfx.Captured(); break;
            case "strike": Sfx.Attack("ranged"); if (s.units.Count(u => u.owner != sight.player) < foesBefore) Sfx.Death(); break;
        }
    }
    void Toast(string t) { toast = t; toastUntil = time + 3; Sfx.Deny(); }

    IEnumerable<Unit> Waiting() => s.units.Where(u => u.owner == sight.player && u.moves > 0 && !u.asleep && u.fortified == 0 && !u.guard && !u.resting
        && u.dest == null && !u.exploring && u.carrier == null && !skipped.Contains(u.id));
    IEnumerable<City> Idle() => s.cities.Where(c => c.owner == sight.player && c.queue.Count == 0);

    void NextWaiting()
    {
        var list = Waiting().ToList();
        if (list.Count > 0)
        {
            int at = selUnit is int cur ? list.FindIndex(u => u.id == cur) : -1;
            var u = list[(at + 1) % list.Count];
            Choose(u: u.id);
            return;
        }
        var c = Idle().FirstOrDefault();
        if (c != null) { Choose(c: c.id); return; }
        selUnit = null;
    }
    void Choose(int? u = null, int? c = null)
    {
        selUnit = u; selCity = c; cityScroll = 0;
        Vector3? to = null;
        if (u is int id && unitById(s, id) is Unit uu) to = land.Nearest(Hex3.Centre(uu.x, uu.y), look) with { Y = 0 };
        if (c is int ci && cityById(s, ci) is City cc) to = land.Nearest(Hex3.Centre(cc.x, cc.y), look) with { Y = 0 };
        if (to is not Vector3 t) return;
        if (!scriptedRun && (t - look).Length() < 40) { glideTo = t; return; }   // a glide for the player; a script (and a far jump) goes at once
        look = t; glideTo = null;
        look.X = ((look.X % land.WorldW) + land.WorldW) % land.WorldW;
        look.Z = ((look.Z % land.WorldH) + land.WorldH) % land.WorldH;
    }

    void EndTurn()
    {
        if (!MyTurn) return;
        if (s.cities.Any(c => c.fateFor == sight.player)) { Toast("Decide the captured city's fate first"); return; }
        // a city left building nothing is shown once before the turn ends (a second press ends it anyway)
        if (idleWarned != s.turn && Idle().FirstOrDefault() is City idle)
        {
            idleWarned = s.turn; Choose(c: idle.id);
            Toast($"{idle.name} is building nothing. Choose something, or press End turn again");
            return;
        }
        applyAction(s, new Act { type = "endTurn" });
        Sfx.TurnEnd();
        ToMyTurn();   // saves the match as the player's next turn opens
    }
    int idleWarned = -1;

    // ---------------------------------------------------------------- the mouse, the keys, a script

    void ReadInput(in MerInput input)
    {
        scrW = input.width; scrH = input.height;
        mx = input.mouseX; my = input.mouseY;
        if (scriptMouse is (float sx, float sy)) { mx = sx; my = sy; }
        leftClick = rightClick = false; keysNow.Clear();
        for (int k = 0; k < input.keyCount; k++) keysNow.Add(input.Key(k));
        int pressed = input.pressed, released = input.released;
        if (script.Count > 0 || scriptWait > 0) Script(ref pressed, ref released);
        if ((pressed & MerInput.LEFT) != 0) { pressX = mx; pressY = my; leftDown = true; dragged = false; pressOnUi = OverUi(mx, my); }
        if (leftDown && (MathF.Abs(mx - pressX) > 5 || MathF.Abs(my - pressY) > 5)) dragged = true;
        if ((released & MerInput.LEFT) != 0) { if (leftDown && !dragged) leftClick = true; leftDown = false; }
        else if ((input.buttons & MerInput.LEFT) == 0 && (pressed & MerInput.LEFT) == 0) leftDown = false;
        if ((released & MerInput.RIGHT) != 0 && !OverUi(mx, my)) rightClick = true;
        clickUsed = false;
        uiPrev.Clear(); uiPrev.AddRange(uiRects); uiRects.Clear();
    }
    bool OverUi(float x, float y) => uiPrev.Any(r => x >= r.x && y >= r.y && x < r.x + r.w && y < r.y + r.h);
    bool Panning => leftDown && dragged && !pressOnUi;

    (float, float)? scriptMouse;
    void Script(ref int pressed, ref int released)
    {
        if (scriptWait > 0) { scriptWait--; return; }
        string step = script.Dequeue();
        int c = step.IndexOf(':');
        string verb = c < 0 ? step : step[..c], arg = c < 0 ? "" : step[(c + 1)..];
        int[] N() => arg.Split(',').Select(int.Parse).ToArray();
        int btn = 0;
        void Click(float x, float y, int button) { mx = x; my = y; btn |= button; }
        switch (verb)
        {
            case "tile": case "rtile": { var n = N(); var p = OnScreen(n[0], n[1]); Click(p.X, p.Y, verb == "tile" ? MerInput.LEFT : MerInput.RIGHT); break; }
            case "rel": { var n = N(); if (selUnit is int su && unitById(s, su) is Unit uu) { var p = OnScreen((uu.x + n[0] + s.w) % s.w, (uu.y + n[1] + s.h) % s.h); Click(p.X, p.Y, MerInput.RIGHT); } break; }
            case "click": { var n = N(); Click(n[0], n[1], MerInput.LEFT); break; }
            case "key": keysNow.Add(arg.Length == 1 && !char.IsDigit(arg[0]) ? arg[0] : int.Parse(arg)); break;
            case "sel": { var u = s.units.FirstOrDefault(x => x.owner == sight.player && x.type == arg); if (u != null) Choose(u: u.id); break; }
            case "city": { var k = s.cities.FirstOrDefault(x => x.owner == sight.player); if (k != null) Choose(c: k.id); break; }
            case "look": { var n = N(); look = Hex3.Centre(n[0], n[1]); break; }
            case "cstate": { var k = s.cities.FirstOrDefault(c => c.state != null && c.owner == NEUTRAL && c.state.met.Contains(sight.player)); if (k != null) Choose(c: k.id); break; }
            case "imp": { int k = s.tiles.FindIndex(x => arg == "ruin" ? x.ruin : arg == "lair" ? x.lair : x.improvement == arg || (arg == "" && x.improvement != null) || (arg.StartsWith("q=") && x.quarter != null && (arg == "q=" || x.quarter == arg[2..])) || (arg.StartsWith("w=") && x.wonder != null && (arg == "w=" || x.wonder == arg[2..]))); if (k >= 0) look = Hex3.Centre(k % s.w, k / s.w); break; }
            case "hover": { var n = N(); scriptMouse = (n[0], n[1]); mx = n[0]; my = n[1]; break; }   // the pointer rests here from now on
            case "fatetest": { var (qx, qy) = TileAt(scrW / 2, scrH / 2) ?? (0, 0); var fc = s.cities.Where(c => c.owner != sight.player).OrderBy(c => dist(s, c.x, c.y, qx, qy)).FirstOrDefault(); if (fc != null) { fc.takenFrom = fc.owner; fc.owner = sight.player; fc.fateFor = sight.player; } break; }   // a picture of the fate sheet
            case "shapetest": { FxBefore(); var (qx, qy) = TileAt(scrW / 2, scrH / 2) ?? (0, 0); foreach (var i in Enumerable.Range(0, s.tiles.Count).Where(i => dist(s, i % s.w, i / s.w, qx, qy) <= 1).Take(7)) s.tiles[i].shaped = "flame"; FxAfter(); break; }   // a picture of the shaping glow
            case "zoom": zoom = float.Parse(arg, System.Globalization.CultureInfo.InvariantCulture); break;
            case "zoomat": ZoomAt(zoom * float.Parse(arg, System.Globalization.CultureInfo.InvariantCulture)); break;   // as the wheel does, toward the pointer
            case "wait": scriptWait = int.Parse(arg); break;
            case "wartest": { newFoe = s.players.FirstOrDefault(o => o.id != sight.player && o.alive && hasMet(s, sight.player, o.id))?.id; WarBanner(); break; }   // a picture of the war banner
            case "fxtest": { FxBefore(); var (lx, ly) = TileAt(scrW / 2, scrH / 2) ?? (0, 0); var near = s.units.Where(x => sight.Seen(idx(s, x.x, x.y))).OrderBy(x => dist(s, x.x, x.y, lx, ly)).ToList(); foreach (var fu in near.Take(4)) fu.hp -= 23; var gone = near.Skip(1).FirstOrDefault(); if (gone != null) s.units.Remove(gone); FxAfter(); break; }   // a picture of the blow effects
            case "greet": { var pl = s.players[sight.player]; pl.greeted ??= new(); if (!pl.greeted.Contains(sight.player)) pl.greeted.Add(sight.player); foreach (var id in pl.metRealms ?? new()) if (!pl.greeted.Contains(id)) pl.greeted.Add(id); break; }   // skips the first-contact cards
        }
        pressed |= btn; released |= btn;
    }

    /// The tile under a point of the screen (through the camera onto the ground).
    (int x, int y)? TileAt(float px, float py)
    {
        var f = Vector3.Normalize(look - eye);
        var r = Vector3.Normalize(Vector3.Cross(f, Vector3.UnitY));
        var u = Vector3.Cross(r, f);
        float t = MathF.Tan(fovY / 2), nx = (px / scrW) * 2 - 1, ny = 1 - (py / scrH) * 2;
        var d = f + r * (nx * t * scrW / scrH) + u * (ny * t);
        if (d.Y >= -1e-4f) return null;
        float k = (0.05f - eye.Y) / d.Y;
        var g = eye + d * k;
        var (x, y) = Hex3.At(g.X, g.Z);
        return (((x % s.w) + s.w) % s.w, ((y % s.h) + s.h) % s.h);
    }
    /// Where a tile's centre falls on the screen.
    Vector2 OnScreen(int tx, int ty)
    {
        var w = land.Nearest(Hex3.Centre(tx, ty), look); w.Y = 0.05f;
        var f = Vector3.Normalize(look - eye);
        var r = Vector3.Normalize(Vector3.Cross(f, Vector3.UnitY));
        var u = Vector3.Cross(r, f);
        var v = w - eye; float z = Vector3.Dot(v, f), t = MathF.Tan(fovY / 2);
        float nx = Vector3.Dot(v, r) / (z * t * scrW / scrH), ny = Vector3.Dot(v, u) / (z * t);
        return new Vector2((nx + 1) / 2 * scrW, (1 - ny) / 2 * scrH);
    }

    // ---------------------------------------------------------------- orders on the map

    void MapClicks()
    {
        if (!Human) return;
        if (casting != null && rightClick) { casting = null; rightClick = false; }
        if (casting != null && leftClick && !clickUsed && !pressOnUi && TileAt(mx, my) is (int cx, int cy2)) { CastAt(cx, cy2); return; }
        if (leftClick && !clickUsed && !pressOnUi && TileAt(mx, my) is (int x, int y))
        {
            int i = idx(s, x, y);
            var mine = s.units.Where(u => u.x == x && u.y == y && u.owner == sight.player).ToList();
            var city = s.cities.FirstOrDefault(c => c.x == x && c.y == y && c.owner == sight.player);
            if (mine.Count > 0)
            {
                // clicking again on a chosen unit's tile goes on to the next one there, then to the city
                int at = selUnit is int cur ? mine.FindIndex(u => u.id == cur) : -1;
                if (at >= 0 && at + 1 >= mine.Count && city != null) Choose(c: city.id);
                else Choose(u: mine[(at + 1) % mine.Count].id);
            }
            else if (city != null) Choose(c: city.id);
            else if (s.cities.FirstOrDefault(c => c.x == x && c.y == y && c.state != null && c.owner == NEUTRAL && c.state.met.Contains(sight.player)) is City cs && sight.Known(i))
                Choose(c: cs.id);   // a city-state the realm knows: its standing, and a gift
            else { selUnit = null; selCity = null; }
            _ = i;
        }
        if (rightClick && MyTurn && selUnit is int id && unitById(s, id) is Unit su && TileAt(mx, my) is (int tx, int ty)) Order(su, tx, ty);
        // a walled city chosen: a right-click on an enemy in range looses its strike
        else if (rightClick && MyTurn && selUnit == null && selCity is int sc && cityById(s, sc) is City wc && TileAt(mx, my) is (int sx, int sy)
            && s.units.FirstOrDefault(o => o.x == sx && o.y == sy && o.owner != sight.player) is Unit foe)
        {
            var a = new Act { type = "strike", city = wc.id, target = foe.id };
            Act(a);
        }
    }

    void Order(Unit u, int x, int y)
    {
        if (u.x == x && u.y == y) return;
        var foe = s.units.FirstOrDefault(o => o.x == x && o.y == y && o.owner != u.owner && sight.Seen(idx(s, x, y)));
        var fort = s.cities.FirstOrDefault(c => c.x == x && c.y == y && c.owner != u.owner);
        Act? a = null;
        if (fort != null && canDo(s, new Act { type = "attackCity", unit = u.id, city = fort.id }) == null) a = new Act { type = "attackCity", unit = u.id, city = fort.id };
        else if (foe != null && canDo(s, new Act { type = "attack", unit = u.id, target = foe.id }) == null) a = new Act { type = "attack", unit = u.id, target = foe.id };
        a ??= new Act { type = "goto", unit = u.id, x = x, y = y, on = true };
        if (Act(a) && unitById(s, u.id) is Unit after && after.moves <= 0) NextWaiting();
    }

    string? pathKey; RoutePlan? pathPlan; (int tile, string text)? pathTip;
    /// Rings on the ground: the chosen unit's tile, where it can go this turn, what it can strike, and the tile under the mouse.
    void DrawRings()
    {
        if (ringMesh < 0 || !Human) return;
        var rings = new List<Copy>();
        void Ring(int i, Col c, float scale = 1)
        {
            int x = i % s.w, y = i / s.w;
            var p = land.Nearest(Hex3.Centre(x, y), look); p.Y = Hex3.TopY(s.tiles[i]) + 0.03f;
            var k = Shapes.At(p.X, p.Y, p.Z, scale); var (r, g, b) = c.Linear; k.r = r; k.g = g; k.b = b; rings.Add(k);
        }
        if (selUnit is int id && unitById(s, id) is Unit u)
        {
            if (MyTurn && u.moves > 0)
            {
                foreach (var (i, _) in reachable(s, u)) if (i != idx(s, u.x, u.y)) Ring(i, new Col(0.95f, 0.88f, 0.62f), 0.92f);
                foreach (var i in within(s, u.x, u.y, Math.Max(1, unitDef(s, u).range)))
                {
                    int x = i % s.w, y = i / s.w;
                    if (!sight.Seen(i)) continue;
                    var foe = s.units.FirstOrDefault(o => o.x == x && o.y == y && o.owner != u.owner);
                    var fort = s.cities.FirstOrDefault(c => c.x == x && c.y == y && c.owner != u.owner);
                    bool can = (foe != null && canDo(s, new Act { type = "attack", unit = u.id, target = foe.id }) == null)
                        || (fort != null && canDo(s, new Act { type = "attackCity", unit = u.id, city = fort.id }) == null);
                    if (can) Ring(i, new Col(1f, 0.25f, 0.2f));
                }
            }
            // where the mouse points beyond this turn's reach: the way there, dot by dot, and how many turns it takes
            pathTip = null;
            if (MyTurn && u.owner == sight.player && !OverUi(mx, my) && TileAt(mx, my) is (int px_, int py_))
            {
                int hi = idx(s, px_, py_);
                if (hi != idx(s, u.x, u.y) && sight.Known(hi) && !reachable(s, u).ContainsKey(hi))
                {
                    string key = $"{u.id}|{hi}|{s.turn}|{u.moves}|{u.x},{u.y}";
                    if (key != pathKey) { pathKey = key; pathPlan = routeTo(s, u, px_, py_); }
                    if (pathPlan != null && pathPlan.why == null && pathPlan.tiles != null)
                    {
                        foreach (var ti in pathPlan.tiles) if (ti != hi && ti != idx(s, u.x, u.y)) Ring(ti, new Col(0.55f, 0.8f, 1f), 0.32f);
                        Ring(hi, new Col(0.55f, 0.8f, 1f), 0.8f);
                        pathTip = (hi, pathPlan.turns == 1 ? "1 turn" : $"{pathPlan.turns} turns");
                    }
                    else if (pathPlan?.why != null) pathTip = (hi, pathPlan.why);
                }
            }
            if (u.dest is int d) Ring(d, new Col(0.55f, 0.8f, 1f), 0.7f);
            Ring(idx(s, u.x, u.y), new Col(1f, 0.82f, 0.3f), 1.06f);
        }
        if (selCity is int cid && cityById(s, cid) is City c)
        {
            Ring(idx(s, c.x, c.y), new Col(1f, 0.82f, 0.3f), 1.06f);
            if (c.owner == sight.player) foreach (var wi in cityYields(s, c).worked) if (wi != idx(s, c.x, c.y)) Ring(wi, new Col(0.98f, 0.9f, 0.55f), 0.5f);   // the tiles its people work
            if (c.owner == sight.player && MyTurn && selUnit == null)   // enemies its walls can strike
                foreach (var o in s.units) if (o.owner != sight.player && canDo(s, new Act { type = "strike", city = c.id, target = o.id }) == null) Ring(idx(s, o.x, o.y), new Col(1f, 0.3f, 0.2f), 0.9f);
        }
        if (!Panning && !OverUi(mx, my) && TileAt(mx, my) is (int hx, int hy)) Ring(idx(s, hx, hy), new Col(1, 1, 1), 0.98f);
        Eng.Put(ringMesh, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(rings));
    }

    // ---------------------------------------------------------------- panels

    static readonly Rgba Ink = new(0.93f, 0.92f, 0.88f), Ink2 = new(0.66f, 0.65f, 0.62f), Gold = new(0.93f, 0.74f, 0.41f),
        PanelBg = new(0.07f, 0.07f, 0.08f, 0.90f), Edge = new(0.93f, 0.74f, 0.41f, 0.45f), Bad = new(0.95f, 0.45f, 0.38f);

    void Panel(float x, float y, float w, float h)
    {
        uiRects.Add((x, y, w, h));
        Eng.Glow(x, y, w, h, 14, new Rgba(0, 0, 0, 0.35f));
        Eng.Box(x, y, w, h, 10, PanelBg);
        Eng.Ring(x, y, w, h, 10, 1, Edge);
    }

    /// A button: true on the frame it is pressed (by the mouse, or its key).
    bool Button(float x, float y, float w, float h, string label, bool on = true, int key = 0, bool strong = false)
    {
        uiRects.Add((x, y, w, h));
        bool over = mx >= x && my >= y && mx < x + w && my < y + h;
        var bg = !on ? new Rgba(0.16f, 0.16f, 0.17f, 0.9f) : strong ? (over ? new Rgba(0.98f, 0.80f, 0.47f) : Gold) : over ? new Rgba(0.26f, 0.24f, 0.21f, 0.95f) : new Rgba(0.18f, 0.17f, 0.16f, 0.95f);
        Eng.Box(x, y, w, h, 7, bg);
        Eng.Ring(x, y, w, h, 7, 1, on ? Edge : new Rgba(1, 1, 1, 0.08f));
        float tw = Eng.Width(label, fontSmall);
        Eng.Text(x + (w - tw) / 2, y + h / 2 + 5, label, fontSmall, !on ? Ink2 : strong ? new Rgba(0.12f, 0.09f, 0.05f) : Ink);
        bool hit = over && leftClick && !clickUsed && mx >= x && pressX >= x && pressY >= y && pressX < x + w && pressY < y + h;
        if (hit) clickUsed = true;
        if (key != 0 && keysNow.Contains(key)) { keysNow.Remove(key); hit = true; }
        if (hit) { if (on) Sfx.Tap(); else Sfx.Deny(); }
        return hit && on;
    }
    float BtnW(string label) => Eng.Width(label, fontSmall) + 26;

    void DrawPanels()
    {
        if (!Human) return;
        float W = scrW, H = scrH;
        // end turn, and what still waits for orders
        int waiting = MyTurn ? Waiting().Count() : 0, idle = MyTurn ? Idle().Count() : 0;
        string? wants = MyTurn ? MagicWants() : null;
        int offers = MyTurn ? OffersWaiting() : 0;
        if (Button(W - 578, 10, 122, 36, "Reports (O)", true, 'o')) { reportsOpen = !reportsOpen; magicOpen = realmsOpen = false; if (reportsOpen) Sfx.Open(); }
        if (Button(W - 448, 10, 122, 36, offers > 0 ? "Realms (V) !" : "Realms (V)", true, 'v')) { realmsOpen = !realmsOpen; magicOpen = reportsOpen = false; if (realmsOpen) { selCity = null; Sfx.Open(); } }
        if (Button(W - 318, 10, 118, 36, wants != null ? "Magic (M) !" : "Magic (M)", true, 'm')) { magicOpen = !magicOpen; realmsOpen = reportsOpen = false; if (magicOpen) { selCity = null; Sfx.Open(); } }
        bool sheet = s.over || !s.players[sight.player].alive || (MyTurn && (FreshContact() != null || (!Welcomed() && s.turn <= 3)));   // a sheet waits: Return is its own
        if (Button(W - 188, 10, 172, 36, MyTurn ? "End turn" : s.over ? "Match over" : "Other realms...", MyTurn && !sheet, sheet ? 0 : 13, true)) EndTurn();
        // gold that will run out within ten turns at this rate
        bool broke = MyTurn && inc.gold < 0 && s.players[sight.player].gold < -inc.gold * 10;
        if (MyTurn && casting == null && (waiting > 0 || idle > 0 || wants != null || offers > 0 || broke))   // a spell being aimed has the line to itself
        {
            var parts = new List<string>();
            if (broke) parts.Add($"gold runs out in {Math.Max(0, Math.Floor(s.players[sight.player].gold / -inc.gold)):0} turns");
            if (wants != null) parts.Add(wants);
            if (offers > 0) parts.Add($"{offers} offer{(offers == 1 ? "" : "s")} to answer");
            if (waiting > 0) parts.Add($"{waiting} unit{(waiting == 1 ? "" : "s")} waiting");
            if (idle > 0) parts.Add($"{idle} cit{(idle == 1 ? "y" : "ies")} building nothing");
            string t = string.Join("  ·  ", parts) + "   (Tab: next)";
            float tw = Eng.Width(t, fontSmall);
            if (W - 600 - tw > topLineEnd + 24) Eng.Text(W - 590 - tw, 34, t, fontSmall, Ink2);
            else
            {
                // no room in the bar: a tag under the buttons, or left of a panel open down the right side
                bool sidePanel = selCity != null || magicOpen || realmsOpen || reportsOpen;
                float right = sidePanel ? W - 430 : W - 16;
                float ty = sidePanel && lensMode != null ? 96 : 60;   // below the lens's name when both sit mid-screen
                Eng.Box(right - tw - 24, ty, tw + 24, 26, 13, new Rgba(0.07f, 0.07f, 0.08f, 0.88f)); Eng.Text(right - tw - 12, ty + 18, t, fontSmall, Ink2);
            }
        }
        if (keysNow.Contains(9) || keysNow.Contains('n')) { keysNow.Remove(9); keysNow.Remove('n'); NextWaiting(); }

        var fate = MyTurn ? s.cities.FirstOrDefault(c => c.fateFor == sight.player) : null;
        if (ResultPanel() || WelcomePanel() || IntroPanel()) { }
        else if (fate != null) FatePanel(fate);
        else
        {
            if (selUnit is int id && unitById(s, id) is Unit u) UnitCard(u);
            if (pinsOpen) PinsPanel();
            if (reportsOpen) ReportsPanel();
            else if (magicOpen) MagicPanel();
            else if (realmsOpen) RealmsPanel();
            else if (selCity is int cid && cityById(s, cid) is City c) { CityPanel(c); DrawCityTip(); }
        }
        bool rightPanel = fate == null && (magicOpen || realmsOpen || reportsOpen || selCity != null);
        if (!rightPanel && !s.over) DrawMinimap();
        if (!sheet && casting == null && prefs.hoverCard) DrawHoverCard();
        if (fate == null) { DrawTip(sheet); DrawFirstSteps(sheet); }
        DrawNotices();
        CastingBanner();

        if (time < toastUntil) Note(toast, H - 190, Bad);
        else if (time < autoUntil) Note(autoNote, H - 190, Ink2);
    }

    void Note(string t, float y, Rgba c)
    {
        float w = Eng.Width(t, fontSmall) + 32, x = (scrW - w) / 2;
        Eng.Box(x, y, w, 30, 15, new Rgba(0.05f, 0.05f, 0.06f, 0.88f));
        Eng.Text(x + 16, y + 20, t, fontSmall, c);
    }

    void UnitCard(Unit u)
    {
        var d = unitDef(s, u);
        bool mine = u.owner == sight.player;
        bool promo = mine && MyTurn && promoOwed(u) && promoChoices(s, u).Count > 0;
        float x = 16, h = promo ? 162 : 128, w = 470, y;
        var acts = new List<(string label, Act? act, int key, Action? local)>();
        if (mine && MyTurn)
        {
            if (u.type == "settler") acts.Add(("Found city (B)", new Act { type = "found", unit = u.id }, 'b', null));
            if (u.type == "builder")
            {
                foreach (var job in new[] { "farm", "mine", "lumbercamp", "pasture", "camp", "quarry", "plantation", "boats", "well", "road", "clear" })
                {
                    var a = new Act { type = "work", unit = u.id, job = job };
                    if (canDo(s, a) == null) acts.Add((job == "road" ? "Road (R)" : job == "clear" ? "Clear" : IMPROVEMENTS[job].name, a, job == "road" ? 'r' : 0, null));
                }
            }
            if (!isCivilian(u)) acts.Add(("Fortify (F)", new Act { type = "sleep", unit = u.id, guard = true }, 'f', null));
            acts.Add(("Sleep (Z)", new Act { type = "sleep", unit = u.id }, 'z', null));
            if (!isCivilian(u)) acts.Add(("Explore (X)", new Act { type = "explore", unit = u.id, on = true }, 'x', null));
            if (u.hp < 100) acts.Add(("Heal (H)", new Act { type = "rest", unit = u.id }, 'h', null));
            if (u.dest != null) acts.Add(("Stop", new Act { type = "goto", unit = u.id, on = false }, 0, null));
            if (u.asleep) acts.Add(("Wake", new Act { type = "wake", unit = u.id }, 0, null));
            var up = new Act { type = "upgrade", unit = u.id };
            if (canDo(s, up) == null && upgradeCost(s, u) is double uc) acts.Add(($"Upgrade: {unitDefFor(s.players[u.owner].race, d.upgradesTo!).name} ({uc:0}g)", up, 'u', null));
            var pil = new Act { type = "pillage", unit = u.id };
            if (!isCivilian(u) && canDo(s, pil) == null) acts.Add(("Pillage", pil, 0, null));
            var twin = s.units.FirstOrDefault(o => o.id != u.id && o.owner == u.owner && o.x == u.x && o.y == u.y && canDo(s, new Act { type = "merge", unit = u.id, target = o.id }) == null);
            if (twin != null) acts.Add((u.corps == 0 ? "Form corps" : "Form army", new Act { type = "merge", unit = u.id, target = twin.id }, 0, null));
            acts.Add(("Skip (Space)", null, ' ', () => { skipped.Add(u.id); NextWaiting(); }));
            acts.Add((confirmDisband == u.id ? "Click again: disband" : "Disband", null, 0, () => { if (confirmDisband == u.id) { confirmDisband = -1; Act(new Act { type = "disband", unit = u.id }); selUnit = null; NextWaiting(); } else confirmDisband = u.id; }));


        }
        // the card widens (to a point) to keep its orders on one row; past that they wrap
        { float one = 18 + acts.Sum(ac => BtnW(ac.label) + 8) + 4; if (one > w && one <= Math.Min(640, scrW - 440)) w = one; }
        // buttons wrap onto more rows when they do not fit one
        int rows = 1; { float bx0 = 18; foreach (var ac in acts) { float bw0 = BtnW(ac.label); if (bx0 + bw0 > w - 12) { rows++; bx0 = 18; } bx0 += bw0 + 8; } }
        h += (rows - 1) * 42; y = scrH - h - 16; unitCardTop = y;
        Panel(x, y, w, h);
        string realm = mine ? "yours" : u.owner < 0 ? "wild" : "of " + knownName(s, sight.player, u.owner);
        Eng.Text(x + 18, y + 30, UnitName(u).ToUpperInvariant(), fontHead, Gold);
        Eng.Text(x + 24 + Eng.Width(UnitName(u).ToUpperInvariant(), fontHead), y + 29, $"·  {d.cls}, {realm}", fontSmall, Ink2);
        var stats = new List<string>();
        if (d.strength > 0) stats.Add($"Strength {d.strength:0}");
        if (d.ranged > 0) stats.Add($"Ranged {d.ranged:0} (range {d.range})");
        stats.Add($"Moves {Math.Max(0, u.moves):0.#}/{d.move}");
        stats.Add($"Health {u.hp:0}");
        if (u.asleep) stats.Add(u.guard ? "fortified" : "asleep");
        if (u.dest != null) stats.Add("on the way");
        if (u.exploring) stats.Add("exploring");
        if (d.strength > 0 || d.ranged > 0) { int next = u.xp < 15 ? 15 : u.xp < 45 ? 45 : u.xp < 90 ? 90 : 0; stats.Add(next > 0 ? $"XP {u.xp:0}/{next}" : $"XP {u.xp:0}"); }
        Eng.Text(x + 18, y + 56, string.Join("   ·   ", stats), fontSmall, Ink);
        // health at a glance, in the realm's colour when hale
        float hb = 120, hx = x + w - hb - 18, hy = y + 20;
        Eng.Box(hx - 1, hy - 1, hb + 2, 8, 3, new Rgba(0.04f, 0.05f, 0.06f, 0.9f));
        var hcol = u.hp > 60 ? Rgba.Hex(0x5f9e4a) : u.hp > 30 ? Rgba.Hex(0xd6a21f) : Rgba.Hex(0xc2452f);
        Eng.Box(hx, hy, hb * (float)Math.Clamp(u.hp / 100.0, 0, 1), 6, 3, hcol);
        if (!mine || !MyTurn) return;
        Promotions(u, x + 18, y + 68, w - 36);

        float bx = x + 18, by = y + h - 50 - (rows - 1) * 42;
        foreach (var (label, act, key, local) in acts)
        {
            float bw = BtnW(label);
            if (bx + bw > x + w - 12) { bx = x + 18; by += 42; }
            bool on = act == null || canDo(s, act) == null;
            if (Button(bx, by, bw, 34, label, on, key))
            {
                if (local != null) local();
                else if (act != null && Act(act)) { if (act.type == "found") { selUnit = null; var c = s.cities.LastOrDefault(k => k.owner == sight.player); if (c != null) Choose(c: c.id); } else NextWaiting(); }
            }
            bx += bw + 8;
        }
    }

    int confirmDisband = -1;
    (string head, List<Line> lines)? cityTip;
    /// The reasons behind a city's loyalty or contentment, beside the panel (drawn after it, so on top).
    void DrawCityTip()
    {
        if (cityTip is not var (head, ls)) return;
        cityTip = null;
        if (ls.Count == 0) ls = new() { new Line("Nothing moves it now", 0) };
        float tw = Math.Max(Eng.Width(head, fontSmall), ls.Max(l => Eng.Width(l.label, fontSmall))) + 80, th = 40 + ls.Count * 20;
        float tx = scrW - 376 - tw - 10, ty = Math.Clamp(my - 20, 70, scrH - th - 16);
        Eng.Box(tx, ty, tw, th, 8, new Rgba(0.05f, 0.05f, 0.06f, 0.96f));
        Eng.Text(tx + 12, ty + 22, head, fontSmall, Gold);
        for (int k = 0; k < ls.Count; k++)
        {
            var l = ls[k]; float ly = ty + 44 + k * 20;
            Eng.Text(tx + 12, ly, l.label, fontSmall, Ink);
            if (l.n != 0) { string n = l.n > 0 ? $"+{l.n:0}" : $"{l.n:0}"; Eng.Text(tx + tw - 12 - Eng.Width(n, fontSmall), ly, n, fontSmall, l.n > 0 ? Ink : Bad); }
        }
    }
    /// A city-state: what it gives its ally, who stands best with it (realms the player has met; the rest stay unknown),
    /// and a gift of gold for influence.
    void CityStateView(City c, float x, float y, float w)
    {
        var st = c.state!;
        var bonus = STATE_BONUSES.TryGetValue(st.bonus, out var bd) && bd != null ? bd : null;
        Eng.Text(x + 18, y + 58, $"City-state   ·   size {c.size}", fontSmall, Ink);
        float cy = y + 74;
        if (bonus != null) foreach (var l in Wrap($"Its ally gains {bonus.name}: {bonus.desc}", fontSmall, w - 36)) { Eng.Text(x + 18, cy + 14, l, fontSmall, Ink2); cy += 19; }
        cy += 8;
        string allyName = st.ally is int a ? (a == sight.player ? "you" : hasMet(s, sight.player, a) ? Cap(knownName(s, sight.player, a)) : "Unknown realm") : "no one";
        Eng.Text(x + 18, cy + 14, $"Allied with {allyName}", fontSmall, st.ally == sight.player ? Gold : Ink); cy += 20;
        Eng.Text(x + 18, cy + 14, $"Its ally is the realm with the most influence, at least {ALLY_AT:0}", fontSmall, Ink2); cy += 28;
        Eng.Text(x + 18, cy + 14, "INFLUENCE", fontSmall, Gold); cy += 22;
        var rows = s.players.Where(o => o.alive && (o.id == sight.player || hasMet(s, sight.player, o.id)) && o.id < st.influence.Count)
            .OrderByDescending(o => st.influence[o.id]).ToList();
        double topInf = Math.Max(ALLY_AT, rows.Select(o => st.influence[o.id]).DefaultIfEmpty(0).Max());
        foreach (var o in rows)
        {
            string nm = o.id == sight.player ? "You" : Cap(knownName(s, sight.player, o.id));
            double v = st.influence[o.id];
            Eng.Text(x + 18, cy + 14, nm, fontSmall, o.id == sight.player ? Gold : Ink);
            Eng.Text(x + w - 18 - Eng.Width($"{v:0}", fontSmall), cy + 14, $"{v:0}", fontSmall, Ink2);
            Eng.Box(x + 140, cy + 7, w - 200, 5, 2, new Rgba(1, 1, 1, 0.08f));
            Eng.Box(x + 140, cy + 7, (w - 200) * (float)Math.Clamp(v / topInf, 0, 1), 5, 2, Rg(Pal.Realm(s, o.id)));
            cy += 22;
        }
        cy += 10;
        if (MyTurn)
        {
            var ga = new Act { type = "gift", city = c.id };
            string? why = canDo(s, ga);
            if (Button(x + 14, cy, w - 28, 30, $"Send a gift: {giftCost(age(s)):0} gold for +{giftInfluence(s, sight.player):0} influence", why == null)) { Act(ga); Sfx.Work(); }
            cy += 36;
            if (why != null) { Eng.Text(x + 18, cy + 12, why, fontSmall, Ink2); cy += 22; }
        }
        cy += 6;
        foreach (var l in Wrap("Influence also grows with a trade route to it, and when you clear a lair or slay raiders near it; attacking it throws yours away.", fontSmall, w - 36)) { Eng.Text(x + 18, cy + 14, l, fontSmall, Ink2); cy += 19; }
    }
    void CityPanel(City c)
    {
        bool mine = c.owner == sight.player;
        float w = 360, x = scrW - w - 16, y = 70, h = scrH - y - 16;
        Panel(x, y, w, h);
        Eng.Text(x + 18, y + 32, c.name.ToUpperInvariant(), fontHead, Gold);
        if (c.capital) Eng.Text(x + 24 + Eng.Width(c.name.ToUpperInvariant(), fontHead), y + 31, "·  capital", fontSmall, Ink2);
        if (!mine && c.state != null) { CityStateView(c, x, y, w); return; }
        if (!mine) { Eng.Text(x + 18, y + 58, $"Size {c.size}", fontSmall, Ink); return; }
        var yl = cityYields(s, c);
        double prod = Math.Max(1, besieged(s, c) ? Math.Floor(yl.total.Get("production", 0) / 2) : yl.total.Get("production", 0));
        Eng.Text(x + 18, y + 58, $"Size {c.size}   ·   {yl.total.Get("food", 0):0} food   ·   {yl.total.Get("production", 0):0} production   ·   {yl.total.Get("gold", 0):0} gold", fontSmall, Ink);
        double Turns(QueueItem it) => Math.Max(1, Math.Ceiling((itemCost(s, c, it) - c.progress.Get(itemKey(it), 0)) / prod));

        // growth: how long until the next size, or what stops it
        {
            double surplus = yl.total.Get("food", 0) - 2 * c.size;
            int cap = (int)housing(s, c).total, need = growthNeeded(s, c);
            if (besieged(s, c)) surplus = Math.Min(0, surplus);
            if (surplus > 0 && c.size >= cap - 1 && c.size < cap) surplus = Math.Floor(surplus / 2);
            string grow = surplus < 0 ? $"Starving: {surplus:0} food a turn" : c.size >= cap ? $"No room to grow: housing {cap}" : surplus == 0 ? "Not growing: no spare food"
                : $"Grows in {Math.Max(1, Math.Ceiling((need - c.food) / surplus)):0} turn{(Math.Ceiling((need - c.food) / surplus) <= 1 ? "" : "s")}   ·   housing {c.size}/{cap}";
            Eng.Text(x + 18, y + 78, grow, fontSmall, surplus < 0 || c.size >= cap ? Bad : Ink2);
        }
        // loyalty and contentment: what keeps the city whole and working, with the reasons on pointing
        {
            var lo = loyaltyLines(s, c);
            var cm = contentment(s, sight.player).GetValueOrDefault(c.id);
            string ls = $"Loyalty {c.loyalty:0}/{LOYALTY_MAX:0} ({(lo.total >= 0 ? "+" : "")}{lo.total:0} a turn)";
            bool restless = cityRestless(c), brink = c.loyalty < LOYALTY_BRINK && !c.capital;
            if (brink) ls += ": about to break away"; else if (restless) ls += ": restless";
            Eng.Text(x + 18, y + 98, ls, fontSmall, restless ? Bad : Ink2);
            float lw = Eng.Width(ls, fontSmall);
            string cs = cm == null ? "" : cm.balance >= 0 ? $"Content +{cm.balance:0}" : $"Discontent {cm.balance:0}";
            if (cs != "") Eng.Text(x + w - 18 - Eng.Width(cs, fontSmall), y + 98, cs, fontSmall, cm!.balance < 0 ? Bad : Ink2);
            bool overL = mx >= x + 18 && mx < x + 18 + lw && my >= y + 84 && my < y + 104;
            bool overC = cm != null && mx >= x + w - 18 - Eng.Width(cs, fontSmall) && mx < x + w - 18 && my >= y + 84 && my < y + 104;
            if (overL) cityTip = ("LOYALTY A TURN", lo.lines.Where(l => Math.Abs(l.n) >= 0.5).ToList());
            else if (overC) cityTip = ($"CONTENTMENT: {cm!.supply:0} FOR {cm.need} NEEDED", cm.lines.Where(l => Math.Abs(l.n) >= 0.5).ToList());
        }
        float cy = y + 112;
        // what its people favour when they choose tiles to work
        if (MyTurn)
        {
            Eng.Text(x + 18, cy + 17, "Focus", fontSmall, Ink2);
            float fx = x + 70;
            foreach (var (k, label) in new[] { ("balanced", "Balanced"), ("food", "Food"), ("production", "Production"), ("gold", "Gold") })
            {
                float fw = BtnW(label) - 6;
                if (Button(fx, cy, fw, 26, label, true, 0, c.focus == k) && c.focus != k) Act(new Act { type = "focus", city = c.id, focus = k });
                fx += fw + 6;
            }
            cy += 34;
        }
        {
            var a = new Act { type = "shape", city = c.id };
            string? why = canDo(s, a);
            string label = $"Shape the land around {c.name}  ({shapeCost(s, sight.player):0} mana)";
            if (MyTurn && Button(x + 14, cy, w - 28, 30, label, why == null)) Act(a);
            cy += 40;
            if (why != null && MyTurn)   // why it cannot, under the button
            {
                foreach (var l in Wrap(why, fontSmall, w - 40)) { Eng.Text(x + 20, cy + 6, l, fontSmall, Ink2); cy += 19; }
                cy += 8;
            }
        }
        // the city's trade route: where it runs and what it brings, or where it could run
        {
            static string Yields(RouteYield y) => string.Join(", ", new[] { y.gold > 0 ? $"+{y.gold:0} gold" : "", y.food > 0 ? $"+{y.food:0} food" : "", y.production > 0 ? $"+{y.production:0} production" : "", y.lore > 0 ? $"+{y.lore:0} lore" : "" }.Where(t => t != ""));
            if (routeFrom(s, c.id) is Route rt && cityById(s, rt.to) is City dest)
            {
                var rty = routeYield(s, rt);
                Eng.Text(x + 18, cy + 14, rty.raided ? $"Trade route to {dest.name}: raided, it brings nothing" : $"Trade route to {dest.name}: {(Yields(rty) is var yt && yt != "" ? yt : "nothing yet")}", fontSmall, rty.raided ? Bad : Ink);
                if (MyTurn && Button(x + w - 70, cy - 2, 56, 24, "End", true)) { Act(new Act { type = "unroute", from = c.id }); return; }
                cy += 28;
            }
            else if (MyTurn)
            {
                var opts = routeTargets(s, sight.player, c).Select(t => (t, ty: routeYield(s, new Route { owner = sight.player, from = c.id, to = t.id, toOwner = t.owner })))
                    .Where(o => !o.ty.raided && Yields(o.ty) != "").OrderByDescending(o => o.ty.gold + o.ty.food + o.ty.production + 2 * o.ty.lore).Take(3).ToList();
                if (opts.Count > 0)
                {
                    Eng.Text(x + 18, cy + 14, "OPEN A TRADE ROUTE", fontSmall, Gold); cy += 22;
                    foreach (var (t, ty) in opts)
                    {
                        string tl = $"To {t.name}: {Yields(ty)}";
                        if (Button(x + 14, cy, w - 28, 28, tl, true)) { Act(new Act { type = "route", from = c.id, to = t.id }); return; }
                        cy += 32;
                    }
                    cy += 4;
                }
            }
        }
        // the next tile its borders would take, bought now
        if (MyTurn && nextClaim(s, c) is int nc && nc >= 0)
        {
            var ba = new Act { type = "buyTile", city = c.id, x = nc % s.w, y = nc / s.w };
            if (canDo(s, ba) == null || s.players[sight.player].gold < tilePrice(s, c, nc))
            {
                string bl = $"Buy the next tile of land ({tilePrice(s, c, nc):0} gold)";
                if (Button(x + 14, cy, w - 28, 26, bl, canDo(s, ba) == null)) { Act(ba); Sfx.Work(); }
                cy += 32;
            }
        }
        var targets = MyTurn ? s.units.Where(o => o.owner != sight.player && canDo(s, new Act { type = "strike", city = c.id, target = o.id }) == null).ToList() : new();
        if (targets.Count > 0) { Eng.Text(x + 18, cy + 12, $"The walls can strike: right-click an enemy in range ({targets.Count})", fontSmall, Gold); cy += 24; }
        Eng.Text(x + 18, cy + 14, "BUILDING", fontSmall, Gold); cy += 24;
        if (c.queue.Count == 0) { Eng.Text(x + 18, cy + 16, "Nothing yet: choose below", fontSmall, Bad); cy += 28; }
        for (int k = 0; k < c.queue.Count; k++)
        {
            var it = c.queue[k];
            double have = c.progress.Get(itemKey(it), 0), cost = itemCost(s, c, it);
            Eng.Box(x + 14, cy, w - 28, 34, 6, new Rgba(1, 1, 1, 0.05f));
            if (k == 0) Eng.Box(x + 14, cy + 30, (w - 28) * (float)Math.Clamp(have / Math.Max(1, cost), 0, 1), 4, 2, Gold);
            Eng.Text(x + 24, cy + 22, itemName(s, c, it), fontSmall, Ink);
            double tn = Math.Ceiling(Turns(it)); string tl = tn == 1 ? "1 turn" : $"{tn:0} turns";
            float tr = x + w - 64;
            // the first in line can be bought outright with gold (not wonders or settlers)
            if (k == 0 && MyTurn && rushCost(s, c) is double rc)
            {
                var ra = new Act { type = "rush", city = c.id };
                string bl = $"Buy {rc:0}g"; float bw = Eng.Width(bl, fontSmall) + 18;
                if (Button(tr - bw + 8, cy + 5, bw, 24, bl, canDo(s, ra) == null)) { Act(ra); Sfx.Built(); return; }
                tr -= bw + 4;
                if (s.players[sight.player].race == "darkelves")   // the Nyxari may pay in mana instead
                {
                    var rm = new Act { type = "rush", city = c.id, mana = true };
                    double extra = it.kind == "unit" ? unitDefFor("darkelves", it.id).manaCost ?? 0 : 0;
                    string ml = $"{rc + extra:0} mana"; float mw = Eng.Width(ml, fontSmall) + 18;
                    if (Button(tr - mw + 8, cy + 5, mw, 24, ml, canDo(s, rm) == null)) { Act(rm); Sfx.Built(); return; }
                    tr -= mw + 4;
                }
            }
            // any later item can be moved up the line
            if (k > 0 && MyTurn)
            {
                if (Button(tr - 30, cy + 5, 34, 24, "Up")) { Act(new Act { type = "reorder", city = c.id, from = k, to = k - 1 }); return; }
                tr -= 40;
            }
            Eng.Text(tr - Eng.Width(tl, fontSmall), cy + 22, tl, fontSmall, Ink2);
            if (MyTurn && Button(x + w - 50, cy + 5, 26, 24, "×")) { Act(new Act { type = "unqueue", city = c.id, index = k }); return; }
            cy += 38;
        }
        cy += 8;
        Eng.Text(x + 18, cy + 14, "CHOOSE", fontSmall, Gold); cy += 24;

        var p = s.players[sight.player];
        var items = new List<QueueItem>();
        foreach (var t in UNITS.Keys)
        {
            if (!raceCanTrain(p.race, t) || (UNITS[t].hero && !c.capital)) continue;
            var it = new QueueItem { kind = "unit", id = t };
            if (itemBlock(s, c, it) == null) items.Add(it);
        }
        foreach (var b in BUILDINGS.Keys)
        {
            var it = new QueueItem { kind = "building", id = b };
            if (itemBlock(s, c, it) == null) items.Add(it);
        }
        // buildings first, as in the Godot panel
        items = items.OrderBy(i => i.kind == "unit" ? 1 : 0).ToList();
        float top = cy, bottom = y + h - 12, rowH = 36;
        bool over = mx >= x && mx < x + w && my >= top && my < bottom;
        float maxScroll = MathF.Max(0, items.Count * rowH - (bottom - top));
        if (over && wheelNow != 0) { cityScroll = Math.Clamp(cityScroll - wheelNow * 40, 0, maxScroll); }
        cityScroll = Math.Clamp(cityScroll, 0, maxScroll);
        Eng.Clip(x, top, w, bottom - top);
        float ry = top - cityScroll;
        foreach (var it in items)
        {
            if (ry + rowH >= top && ry <= bottom)
            {
                string sub = it.kind == "unit" ? UnitLine(p.race, it.id) : "building";
                string label = itemName(s, c, it);
                bool full = c.queue.Count >= 5;
                bool visible = ry >= top - 1 && ry + rowH - 4 <= bottom + 1;
                if (visible && MyTurn && Button(x + 14, ry, w - 28, rowH - 4, "", !full)) { Act(new Act { type = "queue", city = c.id, item = it }); }
                Eng.Text(x + 26, ry + 21, label, fontSmall, full ? Ink2 : Ink);
                Eng.Text(x + 30 + Eng.Width(label, fontSmall), ry + 21, "· " + sub, fontSmall, Ink2);
                string tl = $"{Turns(it):0} t";
                Eng.Text(x + w - 28 - Eng.Width(tl, fontSmall), ry + 21, tl, fontSmall, Ink2);
            }
            ry += rowH;
        }
        Eng.Unclip();
    }
    float wheelNow;

    static string UnitLine(string race, string t)
    {
        var d = unitDefFor(race, t);
        return d.cls == "civilian" ? (t == "settler" ? "founds a city" : "improves land") : $"{d.cls} {d.strength:0}{(d.ranged > 0 ? $"/{d.ranged:0}" : "")}";
    }

    void FatePanel(City c)
    {
        float w = 560, h = 330, x = (scrW - w) / 2, y = (scrH - h) / 2;
        uiRects.Add((x, y, w, h));
        Panel(x, y, w, h);
        Eng.Text(x + 22, y + 36, $"{c.name.ToUpperInvariant()} HAS FALLEN", fontHead, Gold);
        Eng.Text(x + 22, y + 62, $"Size {c.size}, {c.buildings.Count} building{(c.buildings.Count == 1 ? "" : "s")}. Decide its fate now.", fontSmall, Ink);
        // each fate with what it brings, on its own row
        int? back = returnTo(s, c, sight.player);
        float ry = y + 84;
        foreach (var f in FATES)
        {
            var a = new Act { type = "fate", city = c.id, fate = f };
            string label = f switch { "keep" => "Keep it", "sack" => "Sack it", "burn" => "Burn it", _ => "Return it" };
            string? why = canDo(s, a);
            string what = f switch
            {
                "keep" => "It joins your realm as it stands.",
                "sack" => $"+{sackGold(s, c):0} gold; it shrinks to size {Math.Max(1, c.size / 2)} and stays restless.",
                "burn" => $"+{burnGold(s, c):0} gold; the city is gone, and every realm that knows you remembers.",
                _ => back is int b ? $"Give it back to {knownName(s, sight.player, b)}, who founded it: they think well of you, and Fame." : "",
            };
            if (why != null) what = why;
            if (Button(x + 22, ry, 116, 44, label, why == null, 0, f == "keep")) { Act(a); Advised(); }
            foreach (var (l, k) in Wrap(what, fontSmall, w - 190).Select((l, k) => (l, k)).Take(2)) Eng.Text(x + 152, ry + (Wrap(what, fontSmall, w - 190).Count > 1 ? 17 : 27) + k * 19, l, fontSmall, why == null ? Ink : Ink2);
            ry += 56;
        }
    }
}
