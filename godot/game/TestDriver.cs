using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using Engine = Meridian.Core.Engine;

namespace Meridian.Game;

/// A scripted player for checking the match screen without a person (`--do=step;step;...`). Each step goes through what a person
/// would use: taps on map tiles, presses of the buttons by their names (the ids of the web page), and keys. One step a frame.
///   select:unit|city|rival-N|none   tapsel   open:<panel>   close   press:<id>   tap:x,y   quick:x,y   key:Enter|ShiftEnter|Esc|N|R|F
///   found (the settler founds a city)   move (the first unit that can, to a tile in reach)   attack (the first unit with a target: tap, then confirm)
///   aim (as attack, but stops at the preview)   spot (tap the first highlighted spot: quarter placement, spell target)
///   click:x,y   rclick:x,y   hover:x,y (real pointer events, in window units)
///   list:<prefix> (names of the controls that start with it; faded or disabled ones are marked)   scroll:N (the open panel, to N units down)
///   tips (every picture button on screen, and any without a tooltip or a name)
///   end   endany   wait (for the person's turn)   frames:N   shot:/abs/path.png   say (prints where the match stands)
///   turns:N (end N turns, giving any orders the turn needs through `endany`)
///   unitrow:0|1 (select a unit on an even or odd row)   nbr:k[,corner,fraction] (real click on the selected unit's k-th neighbour)
///   the figures' moves on the 3D map: stage:<type>[,<rival's type>[,<tiles apart>]] (a unit and a rival's on cleared ground)   hold:MS (the map's clock stands at MS)   zoomcap:F (how close the view may come)
///   anim:walk|attack|hit|ready|die|fort|sleep|wake|spawn,x,y[,tx,ty[,type]] (one move of the unit at x,y, begun at the clock's time)   rig:off|on
///   pick (every tile is picked at its centre and corners)   blob (the lit tiles are the rules' reach)   centre:x,y   zoom:F
///   test-only states of the deeper rules: walls:N|full[,hp[,hit]] (the first city of mine walled, with N health)   besiege:<type>[,walls[,hp]] (my unit beside a rival city, at war) loyal:N[,capital]   gov:<id>   turmoil:N   stock:iron=3,horses=0   short:<resource>
///   adopt:<policy>[,..]   culture:N   learn:<tech>[,..]   log:N (the last lines of the log)   notes (what the bell lists)
///   the spell tree, opinions and dread: open:spelltree   open:dread   deep:none|closed|early|mid|late (a made-up state, for pictures)
///   dread:N   taint:N   mana:N   gold:N   crystal:N   spells:id,id   opinion:N   meet   dark (dread 50: the Citadel rises as the round turns)
///   clickspot (a real click on the last highlighted spot)   lay:x,y (rivers and roads around a tile, to look at)   dump:/abs/state.json
/// Steps that also work on the menu pages (`--do` without the straight-to-a-match arguments starts at the menu):
///   press:<id> (new-game, continue, daily, civs, settings, quit, back, pick-<race>, opt-<size|difficulty>, start, buy-<race>, buy-bundle,
///   purchase-confirm, purchase-cancel, play-<race>, set-sound|fast|map3d|fullscreen|window|vsync|fpscap|gfx|showfps, restore, reset, again, home)
///   mood:bright|grim|dusk|blighted (as the setting; a match's screen is built again)   moodonly:<mood> (the 3D map alone, in place)
///   gfx:low|medium|high|auto   scale:F   f3   f4   perf   stepped   resting   bench:N   pan:N (frame times, still and while dragging)
///   key:Esc|Enter|F11   page (which page is up)   text:<id> (what a control says)   hash (the match on screen and the saved one)
///   profile   sfx (every sound once)   music (what plays now)   waitover (until the match has ended)   endnow (end the turn without waiting)
///   diplomacy (group "diplo"): calm (peace with every rival, no grudges)   tier:<player>,<1|2|3> (an envoy; a pact and an alliance)   diplo (each rival and the ledger)
///   rstock:<player>,<resource>=N (a rival's stock)   rect:<name>[,<name>..] (where controls are on screen)
///   midquit (close the window in the middle of a computer player's turn)   focusout   wmclose   quit
/// Move orders over several turns: seeall (every tile explored)   selunit:<type>   far:N (tap, once, the nearest open land N+ turns away)
///   oceanfar (tap land reached only across the ocean; gives Sailing if needed to find one)   goinfo   pickgo (select a unit under way)
///   raider (a raider beside the selected unit)   rungo (move units under way again)   holdtoast (keep the last message up)
/// Access (keys, settings, notifications): key:<chord> (any key through the key table: key:C, key:Ctrl+F, key:Comma, key:1)   rebind:<action>,<key>
///   slide:<id>,<step>   access   measure:<id>   keyoverlay   sentry (a rival at war in view near the capital)   hist (the history as shown)
/// The map extras (ui-map): hovercard:x,y (the tile hover card for a tile; hovercard alone: what shows)   hovertile[:x,y] then hoverthere
///   (a real pointer rest on a tile: the middle of the view, or x,y)   lens:yields|borders|resources|settler|builder|threat|dread   lensinfo
///   minimap (where it is, its size, and whether it overlaps the bottom panel)   minimapclick:fx,fy (a real click on it) then minimapcheck
///   unit:type[,neutral|N] (a unit near the capital: the person's is selected)   pin:x,y,label   pins   pindel:k   pinrename:k,label   (and text:hovercard, press:minimap-toggle, press:lens-pins, press:pin-del-0 ...)
public partial class TestDriver : Node
{
    readonly Main main; readonly Queue<string> steps;
    /// The match on screen. Steps that need one fail with a plain message while a menu page is up.
    MatchScreen screen => main.Match ?? throw new InvalidOperationException("no match on screen");
    Shell shell => main.Shell;
    int idle; bool waitTurn, waitOver;
    public bool Done => steps.Count == 0 && idle <= 0 && !waitTurn && !waitOver && benchLeft <= 0;
    State s => screen.State;

    Unit SelUnit() => screen.Selected is { kind: "unit" } sl ? Engine.unitById(s, sl.id) ?? throw new InvalidOperationException("no unit selected") : throw new InvalidOperationException("no unit selected");
    string GoInfo()
    {
        if (screen.Selected is not { kind: "unit" } sl || Engine.unitById(s, sl.id) is not Unit u) return "no unit selected";
        var r = screen.RouteShown;
        return $"{u.type} #{u.id} at {u.x},{u.y} moves {u.moves} dest {(u.dest is int d ? $"{d % s.w},{d / s.w}" : "none")}; preview {(screen.RouteTile is int p ? $"{p % s.w},{p / s.w}" : "none")}; shown {(r == null ? "none" : $"{r.tiles.Count} tiles, {r.turns} turns")}";
    }

    public TestDriver(Main main, string script)
    {
        this.main = main;
        steps = new Queue<string>(script.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }
#pragma warning disable CS8618
    public TestDriver() { steps = new(); }
#pragma warning restore CS8618

    int seqLeft, seqAt; string seqPrefix = "";
    // ui-map
    Vector2 hoverPoint; (int x, int y) minimapWant, minimapBefore;
    (int x, int y) stageAt, stageFoe;
    public override void _Process(double delta)
    {
        if (seqLeft > 0) { main.Snap($"{seqPrefix}{seqAt++:00}.png"); seqLeft--; return; }
        if (benchLeft > 0) { Bench(); return; }
        if (idle > 0) { idle--; return; }
        if (waitOver) { if (!main.MatchFinished) return; waitOver = false; idle = 3; return; }
        if (waitTurn) { if (main.Match is { Alive: true, MyTurn: false }) return; waitTurn = false; idle = 2; return; }
        if (steps.Count == 0) return;
        string step = steps.Dequeue();
        int colon = step.IndexOf(':');
        string cmd = colon < 0 ? step : step[..colon], arg = colon < 0 ? "" : step[(colon + 1)..];
        string result = "";
        int me = main.Match?.Map.Player ?? 0;
        try
        {
            switch (cmd)
            {
                // ---- steps that also work on the menu pages ----
                case "press":
                    result = (main.Match != null ? main.Match.PressId(arg) : Ui.Press(shell.FindChild(arg, true, false))) ? "pressed" : "NOT FOUND";
                    break;
                case "key" when main.Match == null:
                    result = arg == "F11" ? Full() : shell.PressKey(arg switch { "Enter" => Key.Enter, "Esc" => Key.Escape, _ => Key.None }) ? "used" : "ignored";
                    break;
                case "key" when arg == "F11": result = Full(); break;
                case "page": result = main.Match != null ? "match" : $"{shell.Screen}{(shell.FindChild("modal", false, false) != null ? " + purchase sheet" : "")}, flash {shell.LastFlash ?? "none"}"; break;
                case "text":
                {
                    // what a control says (its own text and that of everything in it)
                    var n = (main.Match != null ? main.Match.FindChild(arg, true, false) : null) ?? shell.FindChild(arg, true, false);
                    result = n == null ? "NOT FOUND" : string.Join(" | ", new[] { n }.Concat(n.FindChildren("*", "", true, false)).Select((c) => c is Label l ? l.Text : c is Button b ? b.Text : "").Where((t) => t != ""));
                    break;
                }
                case "hash":
                {
                    // the match on screen, and the one in the save file
                    var saved = Profiles.loadMatch(main.Storage);
                    string h(State st) => $"{Meridian.Core.Json.Hash(Meridian.Core.Json.Canon(st))} (turn {st.turn}, current {st.current})";
                    result = $"live {(main.Match != null ? h(main.Match.State) : "none")}; saved {(saved != null ? h(saved) : "none")}";
                    break;
                }
                case "profile":
                {
                    var p = shell.profile;
                    result = $"owned [{string.Join(",", p.owned)}], matches {p.matches}, tutorial {p.tutorial}, stars {Profiles.totalStars(p)}, sound {p.settings.sound}, fast {p.settings.fast}, map3d {p.settings.map3d}, fullscreen {p.settings.fullscreen}, vsync {p.settings.vsync}, window {p.settings.window}, gfx {p.settings.gfx}/{p.settings.gfxAuto}, cap {p.settings.fpsCap}, showFps {p.settings.showFps}; saves {main.Saves}, slowest {main.SlowestSaveMs:F1} ms, mean {(main.TimedSaves > 0 ? main.TotalSaveMs / main.TimedSaves : 0):F1} ms; window mode {GetWindow().Mode}";
                    break;
                }
                case "sfx":
                    Sfx.tap(); Sfx.deny(); Sfx.open();
                    foreach (var k in new[] { "foot", "horse", "ship", "wheels", "wings" }) Sfx.move(k);
                    foreach (var k in new[] { "melee", "ranged", "siege", "magic" }) Sfx.attack(k);
                    Sfx.death(); Sfx.found(); Sfx.captured(); Sfx.built(); Sfx.build(); Sfx.turn(); Sfx.turnStart(); Sfx.learn(); Sfx.magic(); Sfx.notify(); Sfx.win(); Sfx.lose();
                    result = $"{Sfx.Describe}; played {Sfx.Played.Count} kinds; {SoundScape.Describe}";
                    break;
                case "music": result = SoundScape.Describe; break;
                case "waitover": waitOver = true; break;
                case "endnow": screen.endTurn(true); result = $"my turn {screen.MyTurn}, current {s.current}"; break;
                case "midquit":
                {
                    // ends the turn, lets the first computer player make a few moves, and closes the window in the middle of its turn
                    screen.endTurn(true);
                    int moved = 0;
                    for (; moved < 3 && s.current != me && !s.over; moved++)
                    {
                        var a = Ai.aiNextAction(s);
                        if (a.type == "endTurn") break;
                        Engine.applyAction(s, a);
                    }
                    GD.Print($"do midquit -> {moved} moves into seat {s.current}'s turn");
                    main.SaveAndQuit();
                    break;
                }
                // the window's own notices, as the desktop sends them
                case "focusout": { int before = main.Saves; GetTree().Root.PropagateNotification((int)NotificationApplicationFocusOut); main.Storage.Flush(); result = $"saves {before} -> {main.Saves}"; break; }
                case "wmclose": GetTree().Root.PropagateNotification((int)NotificationWMCloseRequest); break;
                case "quit": main.SaveAndQuit(); break;
                case "frames": idle = int.Parse(arg); break;
                // graphics: a level (or auto), a render scale (0: the level's own), the diagnostics overlay and its text, copying it
                case "gfx": main.Perf.Forced = Gfx.Parse(arg); main.Perf.ApplyQuality(); result = $"{main.Perf.Describe()}, 3D at {GetViewport().Scaling3DScale:F2}, MSAA {GetViewport().Msaa3D}"; break;
                case "scale": Gfx.ScaleOverride = float.Parse(arg, System.Globalization.CultureInfo.InvariantCulture); main.Perf.ApplyQuality(); result = $"3D at {GetViewport().Scaling3DScale:F2}"; break;
                case "f3": main.Perf.Toggle(); result = $"overlay {(main.Perf.OverlayShown ? "shown" : "hidden")}"; break;
                case "f4": main.Perf.Copy(); result = $"clipboard holds {DisplayServer.ClipboardGet().Length} characters"; break;
                case "perf": result = "\n" + main.Perf.Text(); break;
                case "try": { var q = arg.Split('='); (screen.Map as Map3D.Map3DView)?.Try(q[0], float.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture)); break; }
                case "stepped": result = $"quality {main.Perf.Describe()}, stepped down to {main.Perf.LastStep ?? "nothing"}, toast {main.Match?.LastToast ?? "none"}, profile gfx {shell.profile.settings.gfx}/{shell.profile.settings.gfxAuto}"; break;
                case "resting": result = $"resting {main.Perf.Resting}, cap {Godot.Engine.MaxFps}, low processor mode {OS.LowProcessorUsageMode}"; break;
                // frame times over N frames of a still view (bench:N) or while the map is dragged a little every frame (pan:N)
                case "bench": case "pan": benchLeft = int.Parse(arg); benchPan = cmd == "pan"; benchTimes.Clear(); benchLast = 0; benchCalls = benchTris = 0; benchDrawn = Godot.Engine.GetFramesDrawn(); idle = 0; GD.Print($"do {step}"); return;
                case "shot": main.Snap(arg); break;
                // ---- steps for a match ----
                case "select": screen.SelectFirst(arg); result = Sel(); break;
                case "open": screen.Open(arg); result = $"panel {screen.OpenPanel ?? "none"}"; break;
                case "close": screen.Open("none"); break;
                case "tapsel": screen.TapSelected(); result = Sel(); break;
                case "tap": case "quick": { var q = arg.Split(','); screen.onTap(int.Parse(q[0]), int.Parse(q[1]), cmd == "quick"); result = Sel(); break; }
                case "key": // any key or chord, through the key table (access: Keys.cs): key:Enter, key:ShiftEnter, key:Ctrl+F, key:Comma, key:1
                    result = screen.PressChord(arg == "ShiftEnter" ? "Shift+Enter" : arg) ? "used" : "ignored";
                    break;
                case "found":
                {
                    var u = s.units.FirstOrDefault((x) => x.owner == me && x.type == "settler");
                    if (u == null) { result = "no settler"; break; }
                    screen.SelectUnit(u.id);
                    int before = s.cities.Count((c) => c.owner == me);
                    bool pressed = screen.PressId("found-city");
                    result = $"pressed {pressed}; cities {before} -> {s.cities.Count((c) => c.owner == me)}; {Sel()}";
                    break;
                }
                case "move":
                {
                    result = "no unit can move";
                    foreach (var u in s.units.Where((x) => x.owner == me && x.moves > 0 && !x.asleep).ToList())
                    {
                        screen.SelectUnit(u.id);
                        var reach = screen.Moves;
                        if (reach == null || reach.Count == 0) continue;
                        int to = reach.Keys.OrderByDescending((i) => Engine.dist(s, u.x, u.y, i % s.w, i / s.w)).First();
                        int fx = u.x, fy = u.y;
                        screen.onTap(to % s.w, to / s.w, false);
                        result = $"{Engine.unitDef(s, u).name} {fx},{fy} -> {u.x},{u.y} (asked {to % s.w},{to / s.w})";
                        break;
                    }
                    break;
                }
                case "attack":
                {
                    result = "nothing in reach to attack";
                    foreach (var u in s.units.Where((x) => x.owner == me && !Engine.isCivilian(x)).ToList())
                    {
                        screen.SelectUnit(u.id);
                        if (screen.UnitTargets.Count > 0)
                        {
                            var t = Engine.unitById(s, screen.UnitTargets.First())!;
                            double hp = t.hp, mine = u.hp; string name = Engine.unitDef(s, t).name;
                            screen.onTap(t.x, t.y, false);
                            bool confirm = screen.PressId("confirm-attack");
                            result = $"{Engine.unitDef(s, u).name} attacked {name}: confirm {confirm}; target {hp} -> {(s.units.Contains(t) ? Js.Str(t.hp) : "gone")}, own {mine} -> {(s.units.Contains(u) ? Js.Str(u.hp) : "gone")}";
                            break;
                        }
                        if (screen.CityTargets.Count > 0)
                        {
                            var c = Engine.cityById(s, screen.CityTargets.First())!;
                            double hp = c.hp;
                            screen.onTap(c.x, c.y, false);
                            bool confirm = screen.PressId("confirm-attack");
                            result = $"{Engine.unitDef(s, u).name} attacked {c.name}: confirm {confirm}; defences {hp} -> {c.hp}";
                            break;
                        }
                    }
                    break;
                }
                case "aim":
                {
                    result = "nothing in reach to attack";
                    foreach (var u in s.units.Where((x) => x.owner == me && !Engine.isCivilian(x)).ToList())
                    {
                        screen.SelectUnit(u.id);
                        if (screen.UnitTargets.Count > 0) { var t = Engine.unitById(s, screen.UnitTargets.First())!; screen.onTap(t.x, t.y, false); result = $"{Engine.unitDef(s, u).name} aims at {Engine.unitDef(s, t).name}"; break; }
                        if (screen.CityTargets.Count > 0) { var c = Engine.cityById(s, screen.CityTargets.First())!; screen.onTap(c.x, c.y, false); result = $"{Engine.unitDef(s, u).name} aims at {c.name}"; break; }
                    }
                    break;
                }
                case "spot":
                {
                    // taps the first highlighted spot (quarter placement or spell target)
                    var spots = screen.Spots;
                    if (spots == null || spots.Count == 0) { result = "no spots"; break; }
                    int i = spots.Keys.First();
                    screen.onTap(i % s.w, i / s.w, false); result = $"tapped {i % s.w},{i / s.w} of {spots.Count} spots";
                    break;
                }
                case "clickspot":
                {
                    // as spot, but with a real click where the last highlighted spot is drawn
                    var spots = screen.Spots;
                    if (spots == null || spots.Count == 0) { result = "no spots"; break; }
                    int i = spots.Keys.Last(); var at = TilePoint(i % s.w, i / s.w, 2, 0.5);
                    var hit = screen.Map.TileAt(at);
                    Click(screen.Map.Node.GetGlobalTransformWithCanvas() * at);
                    result = $"{(hit == (i % s.w, i / s.w) ? "OK" : "WRONG")}: spot {i % s.w},{i / s.w} of [{string.Join(" ", spots.Keys.Select((k) => $"{k % s.w},{k / s.w}"))}]; point {at} is tile {hit}; tile now holds {s.tiles[i].quarter ?? "nothing"}; queue [{string.Join(" | ", s.cities.Where((c) => c.owner == me).Select((c) => string.Join(",", c.queue.Select((q) => $"{q.id}@{q.x},{q.y}"))))}]";
                    break;
                }
                case "click": case "rclick": case "hover":
                {
                    // a real pointer event through the window, in window units: what a mouse would send
                    var q = arg.Split(','); var at = new Vector2(float.Parse(q[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture));
                    var vp = GetViewport();
                    vp.PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at });
                    if (cmd != "hover")
                    {
                        var b = cmd == "click" ? MouseButton.Left : MouseButton.Right;
                        vp.PushInput(new InputEventMouseButton { ButtonIndex = b, Pressed = true, Position = at, GlobalPosition = at, ButtonMask = b == MouseButton.Left ? MouseButtonMask.Left : MouseButtonMask.Right });
                        vp.PushInput(new InputEventMouseButton { ButtonIndex = b, Pressed = false, Position = at, GlobalPosition = at });
                    }
                    result = $"{Sel()}, panel {screen.OpenPanel ?? "none"}";
                    break;
                }
                case "unitrow":
                {
                    // selects the person's unit on an even (0) or odd (1) row that has the most neighbours it can step onto
                    Unit? best = null; int most = -1;
                    foreach (var u in s.units.Where((x) => x.owner == me && (x.y & 1) == int.Parse(arg) && x.moves > 0))
                    {
                        screen.SelectUnit(u.id);
                        int n = screen.Moves == null ? 0 : Engine.neighbors(s, Engine.idx(s, u.x, u.y)).Count((i) => screen.Moves.ContainsKey(i));
                        if (n > most) { most = n; best = u; }
                    }
                    if (best == null) { result = "no such unit"; break; }
                    screen.SelectUnit(best.id);
                    result = $"{Engine.unitDef(s, best).name} {best.id} at {best.x},{best.y}: {most} of 6 neighbours in reach; {Sel()}";
                    break;
                }
                case "nbr":
                {
                    // a real click on the k-th neighbour (the rules' order NW, NE, W, E, SW, SE) of the selected unit's tile:
                    // nbr:k or nbr:k,c,f to click the fraction f of the way from that tile's centre to its corner c (N, NE, SE, S, SW, NW)
                    var q = arg.Split(',');
                    var u = screen.Selected?.kind == "unit" ? Engine.unitById(s, screen.Selected.id) : null;
                    if (u == null) { result = "no unit selected"; break; }
                    int to = Engine.neighbors(s, Engine.idx(s, u.x, u.y))[int.Parse(q[0])], tx = to % s.w, ty = to / s.w;
                    bool lit = screen.Moves != null && screen.Moves.ContainsKey(to);
                    var at = TilePoint(tx, ty, q.Length > 2 ? int.Parse(q[1]) : -1, q.Length > 2 ? double.Parse(q[2], System.Globalization.CultureInfo.InvariantCulture) : 0);
                    var hit = screen.Map.TileAt(at);
                    int fx = u.x, fy = u.y;
                    Click(screen.Map.Node.GetGlobalTransformWithCanvas() * at);
                    bool ok = hit == (tx, ty) && (!lit || (u.x == tx && u.y == ty));
                    result = $"{(ok ? "OK" : "WRONG")}: from {fx},{fy} neighbour {q[0]} is {tx},{ty} ({(lit ? "lit" : "not lit")}); point {at} is tile {hit}; unit now at {u.x},{u.y}";
                    break;
                }
                case "pick":
                {
                    // every tile, at its centre and most of the way to each corner, is the tile the map picks there; and the tiles drawn
                    // around a tile are the ones the rules call its neighbours
                    var map = screen.Map; int bad = 0, n = 0, badN = 0, flat = 0;
                    double z = map.View.cam.zoom;
                    for (int ty = 0; ty < s.h; ty++) for (int tx = 0; tx < s.w; tx++)
                    {
                        for (int c = -1; c < 6; c++) { n++; var got = map.TileAt(TilePoint(tx, ty, c, 0.9)); if (got != (tx, ty)) { bad++; var gt = s.tiles[Engine.idx(s, got.x, got.y)]; if (!(gt.hills || gt.terrain == "mountain")) flat++; if (bad < 5) result += $"[{tx},{ty} corner {c}] "; } }
                        var near = Engine.neighbors(s, Engine.idx(s, tx, ty));
                        var a = map.TileToScreen(tx, ty);
                        for (int k = 0; k < 6; k++)
                        {
                            var (hx, hy) = MapRender.hexNeighbor(tx, ty, k);
                            if (Engine.idx(s, hx, hy) != near[k]) badN++;
                            // drawn one tile's width away (the ground is foreshortened down the screen)
                            var c0 = MapRender.tileCentre(tx, ty); var c1 = MapRender.tileCentre(hx, hy);
                            if (Math.Abs(Math.Sqrt((c1.x - c0.x) * (c1.x - c0.x) + (c1.y - c0.y) * (c1.y - c0.y)) - MapRender.TILE) > 1e-6) badN++;
                        }
                    }
                    result += $"{n - bad} of {n} points pick their tile ({bad - flat} of the rest pick a hill or mountain standing in front, {flat} something else); {badN} neighbour mismatches; zoom {z:F2}, camera {map.View.cam.x:F0},{map.View.cam.y:F0}";
                    break;
                }
                case "pick3":
                {
                    // as pick, for a map with a horizon: the camera goes over the whole world, and each tile is tried where it is on screen
                    var map = screen.Map; int bad = 0, n = 0, flat = 0; var tried = new HashSet<int>();
                    double cx0 = map.View.cam.x, cy0 = map.View.cam.y;
                    var rect = new Rect2(Vector2.Zero, map.Node.Size).Grow(-20);
                    for (int cy = 0; cy < s.h; cy += 3) for (int cx = 0; cx < s.w; cx += 5)
                    {
                        map.CenterOn(cx, cy);
                        for (int dy = -5; dy <= 5; dy++) for (int dx = -7; dx <= 7; dx++)
                        {
                            int i = Engine.idx(s, cx + dx, cy + dy), tx = i % s.w, ty = i / s.w;
                            for (int c = -1; c < 6; c++)
                            {
                                var at = TilePoint(tx, ty, c, 0.9); if (!rect.HasPoint(at)) continue;
                                n++; tried.Add(i); var got = map.TileAt(at);
                                if (got == (tx, ty)) continue;
                                bad++; var gt = s.tiles[Engine.idx(s, got.x, got.y)];
                                if (Map3D.Hex3.TopY(gt) <= Map3D.Hex3.TopY(s.tiles[i]) && !gt.hills) { flat++; if (flat < 5) result += $"[{tx},{ty} {s.tiles[i].terrain}{(s.tiles[i].hills ? "+hills" : "")} corner {c} picks {got} {gt.terrain}] "; }
                            }
                        }
                    }
                    map.View.cam.x = cx0; map.View.cam.y = cy0; map.Repaint();
                    result += $"{n - bad} of {n} points on screen pick their tile, over {tried.Count} of {s.tiles.Count} tiles ({bad - flat} of the rest pick higher ground standing in front, {flat} something else); zoom {map.View.cam.zoom:F2}";
                    break;
                }
                case "clicktile":
                {
                    // a real click where a tile is drawn; "city", "unit" or "open" for the capital, the player's first unit in the open, an empty tile beside it
                    int tx, ty;
                    var open = s.units.FirstOrDefault((e) => e.owner == me && s.tiles[Engine.idx(s, e.x, e.y)].city == null);
                    if (arg == "city") { var c = s.cities.First((e) => e.owner == me); tx = c.x; ty = c.y; }
                    else if (arg == "unit" && open != null) { tx = open.x; ty = open.y; }
                    else if (arg == "open" && open != null) { int nb = Engine.neighbors(s, Engine.idx(s, open.x, open.y)).First((i) => s.tiles[i].city == null && !s.units.Any((e) => e.x == i % s.w && e.y == i / s.w)); tx = nb % s.w; ty = nb / s.w; }
                    else { var q = arg.Split(','); tx = int.Parse(q[0]); ty = int.Parse(q[1]); }
                    screen.Map.CenterOn(tx, ty);
                    var at = TilePoint(tx, ty, -1, 0);
                    Click(screen.Map.Node.GetGlobalTransformWithCanvas() * at);
                    result = $"{tx},{ty}: {Sel()}";
                    break;
                }
                case "blob":
                {
                    // the lit tiles are the ones the rules say the selected unit can reach, and they hang together through neighbours
                    var u = screen.Selected?.kind == "unit" ? Engine.unitById(s, screen.Selected.id) : null;
                    if (u == null || screen.Moves == null) { result = "no unit selected"; break; }
                    var want = Engine.reachable(s, u); var lit = screen.Map.View.moves;
                    bool same = lit != null && lit.Count == want.Count && want.Keys.All(lit.ContainsKey);
                    var seen = new HashSet<int> { Engine.idx(s, u.x, u.y) }; var todo = new Queue<int>(seen);
                    while (todo.Count > 0) foreach (int nb in Engine.neighbors(s, todo.Dequeue())) if (want.ContainsKey(nb) && seen.Add(nb)) todo.Enqueue(nb);
                    result = $"{(same ? "OK" : "WRONG")}: {want.Count} tiles in reach of {u.x},{u.y}, {lit?.Count} lit, {seen.Count - 1} joined to the unit: {string.Join(" ", want.Keys.OrderBy((i) => i).Select((i) => $"{i % s.w},{i / s.w}"))}";
                    break;
                }
                case "lay":
                {
                    // for looking at rivers and roads: two rows of river below a tile and three rows of road above it (changes the map)
                    var q = arg.Split(','); int x0 = int.Parse(q[0]), y0 = int.Parse(q[1]);
                    for (int dy = -3; dy <= 3; dy++) for (int dx = -3; dx <= 3; dx++)
                    {
                        if (dy == 0 || dy == 1 || (dy < 0 && Math.Abs(dx) > 2)) continue;
                        var t = s.tiles[Engine.idx(s, x0 + dx, y0 + dy)];
                        if (t.terrain == "ocean" || t.terrain == "coast" || t.terrain == "mountain") t.terrain = "plains";
                        if (dy > 0) t.river = true; else t.road = true;
                    }
                    screen.Map.CenterOn(x0, y0); screen.refresh();
                    break;
                }
                case "dump": System.IO.File.WriteAllText(arg, Meridian.Core.Json.Text(s)); break;
                case "map": screen.UseMap3D(arg != "2d"); main.SetMap3D(arg != "2d"); result = $"{screen.Map.GetType().Name}, camera {screen.Map.View.cam.x:F0},{screen.Map.View.cam.y:F0} zoom {screen.Map.View.cam.zoom:F2}, {Sel()}"; break;
                case "mood": main.SetMood(arg); idle = 3; result = $"mood {Mood.Cur.Id} ({main.Shell.profile.settings.mood} in the profile)"; break;
                case "moodonly": Mood.Use(arg); result = $"mood {Mood.Cur.Id}, the map rebuilt in place"; break;
                case "rot": (screen.Map as Map3D.Map3DView)?.Rotate(int.Parse(arg)); break;
                case "pitch": if (screen.Map is Map3D.Map3DView m3) { m3.PitchOverride = float.Parse(arg, System.Globalization.CultureInfo.InvariantCulture); m3.Repaint(); } break;
                case "dark": s.dark.dread = 50; s.dark.band = 2; screen.refresh(); result = "dread 50: the Citadel rises as the round turns"; break;
                // a made-up state of the spell tree, opinions and dread, for pictures (none | closed | early | mid | late); the match is untouched
                case "deep": DeepModels.Sample = arg; if (screen.OpenPanel != null) screen.Open("none"); screen.refresh(); result = $"sample {DeepModels.Sample ?? "none (the match's own)"}"; break;
                // test-only states of the three systems in the match itself: dread:N   taint:N   mana:N   crystal:N   gold:N   spells:id,id (studied at once)   opinion:N (every met rival remembers a deed worth N)
                case "dread": s.dark.dread = double.Parse(arg, System.Globalization.CultureInfo.InvariantCulture); s.dark.band = s.dark.dread >= 100 ? 4 : s.dark.dread >= 75 ? 3 : s.dark.dread >= 50 ? 2 : s.dark.dread >= 25 ? 1 : 0; screen.refresh(); break;
                case "taint": s.players[me].taint = double.Parse(arg, System.Globalization.CultureInfo.InvariantCulture); screen.refresh(); break;
                case "mana": s.players[me].mana = double.Parse(arg, System.Globalization.CultureInfo.InvariantCulture); screen.refresh(); break;
                case "civic": // civic:N[,tradition]: banked culture, and the tradition being followed
                    { var q = arg.Split(','); s.players[me].culture = double.Parse(q[0], System.Globalization.CultureInfo.InvariantCulture); if (q.Length > 1) s.players[me].tradition = q[1]; screen.refresh(); result = $"culture {q[0]}, following {s.players[me].tradition ?? "nothing"}"; break; }
                case "gold": s.players[me].gold = double.Parse(arg, System.Globalization.CultureInfo.InvariantCulture); screen.refresh(); break;
                case "crystal": s.players[me].stock["crystal"] = double.Parse(arg, System.Globalization.CultureInfo.InvariantCulture); screen.refresh(); break;
                case "spells": { foreach (string id in arg.Split(',')) if (Engine.SPELL_BY_ID.ContainsKey(id) && !s.players[me].spells.Contains(id)) s.players[me].spells.Add(id); screen.refresh(); result = string.Join(",", s.players[me].spells); break; }
                case "opinion":
                {
                    double n = double.Parse(arg, System.Globalization.CultureInfo.InvariantCulture); int met = 0;
                    foreach (var o in s.players) if (o.id != me && o.alive && Engine.hasMet(s, me, o.id)) { if (n > 0) { Engine.remember(s, o.id, me, "trade", Math.Min(n, 20)); if (n > 20) Engine.remember(s, o.id, me, "gift", n - 20); } else Engine.remember(s, o.id, me, "settled", n); met++; }
                    screen.refresh(); result = $"{met} rivals met; opinions {string.Join(", ", s.players.Where((o) => o.id != me && o.alive && Engine.hasMet(s, me, o.id)).Select((o) => $"{o.race} {Js.Str(Engine.opinion(s, o.id, me))}"))}";
                    break;
                }
                case "meet": { int n = 0; foreach (var o in s.players) if (o.id != me && o.alive && !Engine.hasMet(s, me, o.id)) { foreach (var c in s.cities) if (c.owner == o.id) s.players[me].explored[Engine.idx(s, c.x, c.y)] = 1; n++; } Engine.contactRound(s); screen.refresh(); result = $"met {n} more"; break; }
                // ---- diplo: relations for checks and pictures ----
                case "calm": // peace with every rival, no truce or emergency in the way, and the computer players think nothing of the player
                {
                    s.wars.RemoveAll((w) => w.a == me || w.b == me); s.truces.RemoveAll((t) => t.a == me || t.b == me); s.emergencies.Clear();
                    s.memories.RemoveAll((m) => m.of == me || m.holder == me); s.offers.Clear(); s.pactOffers.Clear(); s.deals?.Clear();
                    screen.refresh(); result = "at peace with all"; break;
                }
                case "tier": // tier:<player>,<1|2|3>: an envoy (2), or a pact and an alliance (3), with that rival
                {
                    var q = arg.Split(','); int o = int.Parse(q[0]), n = int.Parse(q[1]);
                    if (n >= 2) { s.embassies.RemoveAll((e) => e.from == me && e.at == o); s.embassies.Add(new Embassy { from = me, at = o, turn = s.turn }); }
                    if (n >= 3) { s.pacts.RemoveAll((x) => (x.a == me && x.b == o) || (x.a == o && x.b == me)); s.pacts.Add(new Pact { a = me, b = o, until = int.MaxValue / 2 }); s.alliances.Add(new Alliance { a = me, b = o, kind = "research", since = s.turn }); }
                    screen.refresh(); result = $"access to {o}: {Engine.accessTier(s, me, o)}"; break;
                }
                case "rstock": // rstock:<player>,<resource>=N: a rival's stock, for the deal table
                {
                    var q = arg.Split(','); var kv = q[1].Split('='); s.players[int.Parse(q[0])].stock[kv[0]] = double.Parse(kv[1], System.Globalization.CultureInfo.InvariantCulture);
                    screen.refresh(); break;
                }
                case "rect": // rect:<name>[,<name>..]: where each control is on screen, as x,y,w,h in window units ("hidden" when not shown)
                    result = string.Join(" ", arg.Split(',').Select((n) => screen.FindChild(n, true, false) is Control c ? $"{n}={(c.IsVisibleInTree() ? $"{c.GetGlobalRect().Position.X:F0},{c.GetGlobalRect().Position.Y:F0},{c.GetGlobalRect().Size.X:F0},{c.GetGlobalRect().Size.Y:F0}" : "hidden")}" : $"{n}=none"));
                    break;
                case "diplo": // each rival as the rules see them, and the ledger
                    result = "\n" + string.Join("\n", s.players.Where((o) => o.id != me && o.alive).Select((o) => $"  {o.id} {o.race}: met {Engine.hasMet(s, me, o.id)}, tier {Engine.accessTier(s, me, o.id)}, war {Engine.atWar(s, me, o.id)}, pact {Engine.pactUntil(s, me, o.id)}, opinion {Js.Str(Engine.opinion(s, o.id, me))}, cause in {Engine.denounceCauseIn(s, me, o.id)}, ai {o.ai}"))
                        + "\n  ledger: " + string.Join(" | ", Engine.ledger(s, me).Select((l) => $"{l.kind}:{l.other}:{l.turnsLeft}"));
                    break;
                case "stats": result = screen.Map.Stats; break;
                case "sizes": result = "\n" + ((screen.Map as Map3D.Map3DView)?.SizeReport() ?? "no 3D map"); break;
                case "reveal": screen.Map.Reveal = arg != "0"; break;
                case "clock": Map3D.Map3DView.StepMs = double.Parse(arg, System.Globalization.CultureInfo.InvariantCulture); break;
                case "seq": { var q = arg.Split(','); seqPrefix = q[0]; seqLeft = int.Parse(q[1]); seqAt = 0; break; }
                case "weaken": { int n = 0; foreach (var u in s.units) if (u.owner != me) { u.hp = 4; n++; } screen.refresh(); result = $"{n} units of others at 4 health"; break; }
                case "nolod": Map3D.Map3DView.NoLod = arg != "off"; result = $"far models off: {Map3D.Map3DView.NoLod}"; break;
                case "wonderrow":
                {
                    // for looking at wonders as they stand in play: wonderrow:a+b+c[@N] puts each on a cleared tile of its own in a row,
                    // N rows (default 2) before the capital, every other tile between them, and centres on the middle one (changes the match)
                    var c = s.cities.FirstOrDefault((e) => e.owner == me && e.capital) ?? s.cities.First((e) => e.owner == me);
                    var parts = arg.Split('@'); var ids = parts[0].Split('+').Where((w) => w != "").ToList();
                    int row = parts.Length > 1 ? int.Parse(parts[1]) : 2, y = c.y + row;
                    s.units.RemoveAll((e) => Engine.dist(s, e.x, e.y, c.x, c.y) <= 8);
                    for (int dy = -1; dy <= 4; dy++) for (int dx = -2 * ids.Count - 3; dx <= 2 * ids.Count + 3; dx++)
                    {
                        var t = s.tiles[Engine.idx(s, c.x + dx, y + dy)];
                        if (Engine.idx(s, c.x + dx, y + dy) == Engine.idx(s, c.x, c.y)) continue;
                        t.terrain = "grassland"; t.hills = false; t.feature = null; t.river = false; t.road = false; t.improvement = null; t.resource = null;
                        t.quarter = null; t.ruin = false; t.lair = false; t.wonder = null; t.city ??= c.id;
                    }
                    for (int n = 0; n < ids.Count; n++) s.tiles[Engine.idx(s, c.x + 2 * n - (ids.Count - 1), y)].wonder = ids[n];
                    screen.Map.Reveal = true; screen.Map.CenterOn(c.x, y); screen.refresh();
                    result = $"{ids.Count} wonders before {c.name} at row {y}";
                    break;
                }
                case "show":
                {
                    // for looking at a race: the capital grown to a size-8 city with buildings and two quarters on a cleared plain, and
                    // one of every land unit in rows before it. show:full adds every building and quarter; show:wonders every wonder
                    // (one still being built); show:bare leaves the units out (changes the match)
                    var c = s.cities.FirstOrDefault((e) => e.owner == me && e.capital) ?? s.cities.First((e) => e.owner == me);
                    bool full = arg.Contains("full"), wonders = arg.Contains("wonders"), bare = arg.Contains("bare");
                    s.units.RemoveAll((e) => Engine.dist(s, e.x, e.y, c.x, c.y) <= 6);
                    foreach (var o in s.cities.Where((e) => e != c && Engine.dist(s, e.x, e.y, c.x, c.y) <= 5).ToList()) { s.tiles[Engine.idx(s, o.x, o.y)].city = null; s.cities.Remove(o); }
                    for (int i = 0; i < s.tiles.Count; i++)
                    {
                        int d = Engine.dist(s, i % s.w, i / s.w, c.x, c.y); if (d > 5 || d == 0) continue;
                        var t = s.tiles[i];
                        bool back = (i / s.w) < c.y - 1 || d == 5;
                        if (!back || t.terrain == "ocean" || t.terrain == "coast") { t.terrain = "grassland"; t.hills = false; t.feature = back && (i % 3 == 0) ? "forest" : null; }
                        t.river = false; t.road = false; t.improvement = null; t.resource = null; t.quarter = null; t.pillaged = false; t.ruin = false; t.lair = false; t.city = d <= 2 ? c.id : t.city;
                    }
                    c.quarters.Clear(); c.size = full ? 14 : 8; c.queue.Clear(); c.progress.Clear();
                    c.buildings = new List<string> { "walls", "granary", "monument", "tavern" };
                    if (full || wonders) c.buildings.AddRange(new[] { "watermill", "deepmine", "aqueduct" });
                    var near = Engine.neighbors(s, Engine.idx(s, c.x, c.y));   // NW, NE, W, E, SW, SE
                    void quarter(int i, string type, params string[] b)
                    {
                        var t = s.tiles[i]; t.quarter = type; t.city = c.id; t.feature = null; if (type == "harbour") t.terrain = "coast";
                        c.quarters.Add(new CityQuarter { type = type, x = i % s.w, y = i / s.w }); c.buildings.AddRange(b);
                    }
                    if (full)
                    {
                        quarter(near[0], "academy", "library", "college"); quarter(near[1], "forge", "workshop", "foundry"); quarter(near[2], "market", "bazaar", "countinghouse");
                        quarter(near[3], "sanctum", "shrine", "spire"); quarter(near[4], "plaza", "theatre", "greathall"); quarter(near[5], "garrison", "barracks", "armoury");
                        int h = Engine.neighbors(s, near[1])[1]; quarter(h, "harbour", "lighthouse", "shipyard");
                        foreach (int n2 in Engine.neighbors(s, h)) if (s.tiles[n2].quarter == null && s.tiles[n2].city != null && Engine.cityById(s, s.tiles[n2].city!.Value) == null) { }
                        foreach (int n2 in Engine.neighbors(s, h).Skip(0).Take(2)) if (s.tiles[n2].quarter == null && n2 != Engine.idx(s, c.x, c.y)) s.tiles[n2].terrain = "coast";
                    }
                    else if (!wonders) { quarter(near[0], "academy", "library"); quarter(near[1], "forge", "workshop"); }
                    if (wonders)
                    {
                        c.wonders = Engine.WONDERS.Select((w) => w.id).Where((id) => id != "skyspire").ToList();
                        // wonders1 / wonders2: half of them each, so every landmark can be seen clear of the others
                        Map3D.Cities.Gallery = arg.Contains("gallery");
                        if (arg.Contains("wonders1")) c.wonders = c.wonders.Take(5).ToList();
                        else if (arg.Contains("wonders2")) { c.wonders = c.wonders.Skip(5).ToList(); c.wonders.Add("skyspire"); c.wonders.Add("greatwork"); }
                        // wonders=a+b+c: just these, in this order (they need not be in the rules yet)
                        else if (arg.Contains("wonders=")) c.wonders = arg[(arg.IndexOf("wonders=") + 8)..].Split(' ')[0].Split('+').Where((w) => w != "" && w != "gallery").ToList();
                        if (arg.Contains("great")) c.wonders.Add("greatwork"); else if (!arg.Contains("wonders2")) { c.queue.Add(new QueueItem { kind = "wonder", id = "skyspire" }); c.progress["wonder:skyspire"] = 100; }
                        int qi = near[3]; c.queue.Add(new QueueItem { kind = "quarter", id = "market", x = qi % s.w, y = qi / s.w }); c.progress["quarter:market"] = 20;
                    }
                    int placed = 0;
                    if (!bare && !wonders)
                    {
                        var types = new Queue<string>(Engine.UNITS.Keys.Where((k) => Engine.UNITS[k].cls != "naval"));
                        foreach (int row in new[] { 1, 2, 3 }) for (int dx = -4; dx <= 4 && types.Count > 0; dx++)
                        {
                            int i = Engine.idx(s, c.x + dx, c.y + row), tx = i % s.w, ty = i / s.w;
                            if (s.tiles[i].quarter != null || s.tiles[i].city == null && false || Engine.dist(s, tx, ty, c.x, c.y) > 4 || s.units.Any((e) => e.x == tx && e.y == ty)) continue;
                            Engine.makeUnit(s, me, types.Dequeue(), tx, ty); placed++;
                        }
                    }
                    screen.Map.Reveal = true; screen.Map.CenterOn(c.x, c.y + (bare || wonders ? 0 : 1)); screen.refresh();
                    result = $"{s.players[me].race}: {c.name} size {c.size}, {c.buildings.Count} buildings, {c.quarters.Count} quarters, {c.wonders?.Count ?? 0} wonders, {placed} units";
                    break;
                }
                case "zoomcap": Map3D.Map3DView.ZoomLimit = double.Parse(arg, System.Globalization.CultureInfo.InvariantCulture); break;
                case "cullmargin": Map3D.Map3DView.CULL = float.Parse(arg, System.Globalization.CultureInfo.InvariantCulture); break;
                case "hold": Map3D.Map3DView.HoldClock(double.Parse(arg, System.Globalization.CultureInfo.InvariantCulture)); break;
                case "rig": Map3D.Map3DView.NoRig = arg == "off"; (screen.Map as Map3D.Map3DView)?.Rematerial(); result = $"figures move part by part: {!Map3D.Map3DView.NoRig}"; break;
                case "anim":
                {
                    // one named move of the unit at x,y, begun at the clock's present time: walk|attack|hit|ready (toward or from tx,ty),
                    // die (it is taken out of the match), fort, sleep, wake (its stance in the match is changed), spawn:<type>
                    // (a tile is x,y or one of the stage's: me, foe, west)
                    var q = new List<string>(); foreach (string w in arg.Split(',')) { if (w == "me") { q.Add(stageAt.x.ToString()); q.Add(stageAt.y.ToString()); } else if (w == "foe") { q.Add(stageFoe.x.ToString()); q.Add(stageFoe.y.ToString()); } else if (w == "west") { q.Add((((stageAt.x - 1) % s.w + s.w) % s.w).ToString()); q.Add(stageAt.y.ToString()); } else q.Add(w); }
                    int x = int.Parse(q[1]), y = int.Parse(q[2]); int tx = q.Count > 4 ? int.Parse(q[3]) : x + 1, ty = q.Count > 4 ? int.Parse(q[4]) : y;
                    var at = s.units.FirstOrDefault((e) => e.x == x && e.y == y);
                    var fm = screen.Map as Map3D.Map3DView;
                    if (fm == null) { result = "the flat map has no figures"; break; }
                    switch (q[0])
                    {
                        case "die": if (at != null) { fm.TestAnim("hit", x, y, tx, ty); s.units.Remove(at); fm.Refresh(); } result = $"removed {at?.type}"; break;
                        case "fort": if (at != null) { at.fortified = 1; at.asleep = false; fm.Refresh(); } result = $"fortified {at?.type}"; break;
                        case "sleep": if (at != null) { at.asleep = true; at.fortified = 0; fm.Refresh(); } result = $"asleep {at?.type}"; break;
                        case "wake": if (at != null) { at.asleep = false; at.fortified = 0; fm.Refresh(); } result = $"awake {at?.type}"; break;
                        default:
                            if (q[0].StartsWith("spawn")) { var nu = Engine.makeUnit(s, me, q.Count > 5 ? q[5] : "warrior", x, y); fm.Refresh(); result = $"made {nu.type}"; }
                            else result = fm.TestAnim(q[0], x, y, tx, ty);
                            break;
                    }
                    break;
                }
                case "bombard":
                {
                    // for looking at a city's shot: the viewer's capital fires at the stage's rival unit (only the picture; the match is unchanged)
                    var c = s.cities.FirstOrDefault((e) => e.owner == me && e.capital) ?? s.cities.First((e) => e.owner == me);
                    // bombard:dx,dy instead readies a real shot (changes the match): walls for the capital and a rival swordsman that many tiles
                    // from it, to be fired on with tap:<capital>;quick:<its tile>
                    if (arg != "")
                    {
                        var d = arg.Split(','); int fx = ((c.x + int.Parse(d[0])) % s.w + s.w) % s.w, fy = ((c.y + int.Parse(d[1])) % s.h + s.h) % s.h;
                        if (!c.buildings.Contains("walls")) c.buildings.Add("walls"); c.struck = false;
                        s.units.RemoveAll((e) => e.x == fx && e.y == fy);
                        Engine.makeUnit(s, (me + 1) % s.players.Count, "swordsman", fx, fy);
                        if (!Engine.atWar(s, me, (me + 1) % s.players.Count)) Engine.declareWar(s, me, (me + 1) % s.players.Count);
                        screen.Map.CenterOn(fx, fy); screen.refresh();
                        result = $"walls at {c.name} ({c.x},{c.y}); rival swordsman at {fx},{fy}";
                        break;
                    }
                    screen.Map.CityStrike(Engine.idx(s, c.x, c.y), Engine.idx(s, stageFoe.x, stageFoe.y));
                    result = $"bombard from {c.name} at {stageFoe.x},{stageFoe.y}";
                    break;
                }
                case "troops":
                {
                    // for looking at a race's figures up close: the listed types (a+b+c...) on cleared grass south of the capital, in rows of
                    // three, the camera zoomed in on them (changes the match). troops:<types>[,<zoom>]
                    var q = arg.Split(','); var types = q[0].Split('+'); double zoom = q.Length > 1 ? double.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture) : 5;
                    var c = s.cities.FirstOrDefault((e) => e.owner == me && e.capital) ?? s.cities.FirstOrDefault((e) => e.owner == me);
                    var first = s.units.First((e) => e.owner == me);
                    int x0 = c?.x ?? first.x, y0 = (c?.y ?? first.y) + 5;
                    int W(int x) => ((x % s.w) + s.w) % s.w; int H(int y) => ((y % s.h) + s.h) % s.h;
                    s.units.RemoveAll((e) => Engine.dist(s, e.x, e.y, x0, y0) <= 6);
                    for (int i = 0; i < s.tiles.Count; i++)
                    {
                        if (Engine.dist(s, i % s.w, i / s.w, x0, y0) > 5) continue;
                        var t = s.tiles[i]; if (t.city != null && s.cities.Any((e) => e.x == i % s.w && e.y == i / s.w)) continue;
                        t.terrain = "grassland"; t.hills = false; t.feature = null; t.river = false; t.road = false; t.improvement = null; t.quarter = null; t.resource = null; t.lair = false; t.ruin = false;
                    }
                    int rows = (types.Length + 2) / 3;
                    for (int n = 0; n < types.Length; n++)
                    {
                        int row = n / 3, col = n % 3, ux = W(x0 - (Math.Min(3, types.Length) - 1) / 2 + col), uy = H(y0 - rows / 2 + row);
                        // (a ship sits on water: its tile, and the ring round it, made coast)
                        if (Engine.UNITS[types[n]].cls == "naval") { s.tiles[Engine.idx(s, ux, uy)].terrain = "coast"; foreach (int nb in Engine.neighbors(s, Engine.idx(s, ux, uy))) if (s.tiles[nb].city == null) s.tiles[nb].terrain = "coast"; }
                        Engine.makeUnit(s, me, types[n], ux, uy);
                    }
                    screen.Open("none"); screen.Map.Reveal = true; Map3D.Map3DView.ZoomLimit = Math.Max(Map3D.Map3DView.ZoomLimit, zoom);
                    screen.Map.CenterOn(W(x0), H(y0 - rows / 2 + (rows - 1) / 2)); screen.Map.SetZoom(zoom); screen.refresh();
                    result = $"{s.players[me].race}: {string.Join(", ", types)} at {x0},{y0}";
                    break;
                }
                case "stage":
                {
                    // for looking at one figure move: the viewer's unit of a type on cleared ground (water for a ship) south of the capital,
                    // and a rival's unit N tiles east of it (changes the match). stage:<type>[,<rival's type>[,<tiles apart>]]
                    var q = arg.Split(','); string type = q[0], foe = q.Length > 1 ? q[1] : "warrior"; int gap = q.Length > 2 ? int.Parse(q[2]) : 1;
                    int rival = (me + 1) % s.players.Count;
                    var c = s.cities.FirstOrDefault((e) => e.owner == me && e.capital) ?? s.cities.FirstOrDefault((e) => e.owner == me);
                    var first = s.units.First((e) => e.owner == me);
                    int x0 = c?.x ?? first.x, y0 = (c?.y ?? first.y) + 5;
                    bool wet = Engine.UNITS[type].cls == "naval" || type.EndsWith("@sea");
                    type = type.Replace("@sea", "");
                    s.units.RemoveAll((e) => Engine.dist(s, e.x, e.y, x0, y0) <= 5);
                    for (int i = 0; i < s.tiles.Count; i++)
                    {
                        if (Engine.dist(s, i % s.w, i / s.w, x0, y0) > 4) continue;
                        var t = s.tiles[i]; if (t.city != null && s.cities.Any((e) => e.x == i % s.w && e.y == i / s.w)) continue;
                        t.terrain = wet ? "coast" : "grassland"; t.hills = false; t.feature = null; t.river = false; t.road = false; t.improvement = null; t.quarter = null; t.resource = null; t.lair = false; t.ruin = false;
                    }
                    int W(int x) => ((x % s.w) + s.w) % s.w; int H(int y) => ((y % s.h) + s.h) % s.h;
                    var mine = Engine.makeUnit(s, me, type, W(x0), H(y0));
                    if (wet && Engine.UNITS[type].cls != "naval") mine.embarked = true;
                    if (foe != "none") { var f = Engine.makeUnit(s, rival, foe, W(x0 + gap), H(y0)); if (wet && Engine.UNITS[foe].cls != "naval") f.embarked = true; }
                    if (!Engine.atWar(s, me, rival)) Engine.declareWar(s, me, rival);
                    stageAt = (W(x0), H(y0)); stageFoe = (W(x0 + gap), H(y0));
                    screen.Map.Reveal = true; screen.Map.CenterOn(W(x0), H(y0)); screen.refresh();
                    result = $"at={W(x0)},{H(y0)} foe={W(x0 + gap)},{H(y0)} {s.players[me].race} {type} against {s.players[rival].race} {foe}";
                    break;
                }
                case "dock":
                {
                    // for looking at a ship in port: dock:<x>,<y> clears the centre of the viewer's coastal city there, puts a galley on the
                    // water beside it, and sails it in through the same tap as a player would (changes the match)
                    var q = arg.Split(','); int cx = int.Parse(q[0]), cy = int.Parse(q[1]);
                    var c = s.cities.First((e) => e.x == cx && e.y == cy && e.owner == me);
                    int ci = Engine.idx(s, cx, cy);
                    int wet = Engine.neighbors(s, ci).First((n) => Engine.isWater(s.tiles[n]));
                    s.units.RemoveAll((e) => Engine.idx(s, e.x, e.y) == ci || Engine.idx(s, e.x, e.y) == wet);
                    if (!s.players[me].techs.Contains("shipbuilding")) s.players[me].techs.Add("shipbuilding");
                    var g = Engine.makeUnit(s, me, "galley", wet % s.w, wet / s.w);
                    screen.SelectUnit(g.id);
                    screen.onTap(cx, cy, false);
                    result = $"galley at {g.x},{g.y} (city {cx},{cy}), {g.moves} moves left";
                    break;
                }
                case "ferry":
                {
                    // for looking at ships that carry units: south of the capital, a shore of open land to the west and ocean to the east;
                    // the viewer's ship (ferry:<type>, a galley by default) on the ocean beside the shore with a warrior and a settler
                    // aboard, and a spearman on the shore two rows down, beside open ocean (changes the match)
                    string type = arg == "" ? "galley" : arg;
                    var c = s.cities.FirstOrDefault((e) => e.owner == me && e.capital) ?? s.cities.FirstOrDefault((e) => e.owner == me);
                    var first = s.units.First((e) => e.owner == me);
                    int x0 = c?.x ?? first.x, y0 = (c?.y ?? first.y) + 6;
                    int W(int x) => ((x % s.w) + s.w) % s.w; int H(int y) => ((y % s.h) + s.h) % s.h;
                    s.units.RemoveAll((e) => Engine.dist(s, e.x, e.y, x0, y0) <= 5);
                    for (int i = 0; i < s.tiles.Count; i++)
                    {
                        if (Engine.dist(s, i % s.w, i / s.w, x0, y0) > 4) continue;
                        var t = s.tiles[i]; if (s.cities.Any((e) => e.x == i % s.w && e.y == i / s.w)) continue;
                        int dx = ((i % s.w - x0 + s.w + s.w / 2) % s.w) - s.w / 2;
                        t.terrain = dx < 0 ? "grassland" : "ocean"; t.hills = false; t.feature = null; t.river = false; t.road = false; t.improvement = null; t.quarter = null; t.resource = null; t.lair = false; t.ruin = false;
                        if (dx >= 0) t.city = null;
                    }
                    var ship = Engine.makeUnit(s, me, type, W(x0), H(y0));
                    foreach (var kind in new[] { "warrior", "settler" }) { var cu = Engine.makeUnit(s, me, kind, W(x0), H(y0)); cu.carrier = ship.id; cu.embarked = false; }
                    var spear = Engine.makeUnit(s, me, "spearman", W(x0 - 1), H(y0 + 2));
                    stageAt = (W(x0), H(y0));
                    screen.Map.Reveal = true; screen.Map.CenterOn(W(x0), H(y0)); screen.refresh();
                    result = $"ship={W(x0)},{H(y0)} ({type}, {Engine.cargoCount(s, ship)} aboard) spearman={spear.x},{spear.y} shore west of x {W(x0)}";
                    break;
                }
                case "toast": result = main.Match?.LastToast ?? "none"; break;
                // ---- move orders over several turns ----
                case "seeall": foreach (var p in s.players) for (int i = 0; i < p.explored.Count; i++) p.explored[i] = 1; screen.refresh(); result = "every tile explored"; break;
                case "far":
                {
                    // tap (once: the preview) the nearest tile of open land the selected unit needs at least N turns to reach
                    int n = arg == "" ? 3 : int.Parse(arg);
                    var u = SelUnit();
                    int at = Engine.idx(s, u.x, u.y);
                    var tiles = Enumerable.Range(0, s.tiles.Count).Where((i) => Engine.isOpenLand(s.tiles[i]) && s.players[me].explored[i] != 0 && !s.units.Any((e) => Engine.idx(s, e.x, e.y) == i) && Engine.cityAtI(s, i) == null)
                        .OrderBy((i) => Engine.distI(s, at, i)).ThenBy((i) => i);
                    int found = -1;
                    foreach (int i in tiles) { if (Engine.distI(s, at, i) < n) continue; var pl = Engine.routeTo(s, u, i % s.w, i / s.w); if (pl.why == null && pl.turns >= n) { found = i; break; } if (Engine.distI(s, at, i) > n * 4 + 6) break; }
                    if (found < 0) { result = "NONE"; break; }
                    screen.onTap(found % s.w, found / s.w, false);
                    result = $"tapped {found % s.w},{found / s.w}; {GoInfo()}";
                    break;
                }
                case "oceanfar":
                {
                    // tap a tile the selected unit could reach only across the ocean
                    var u = SelUnit();
                    int at = Engine.idx(s, u.x, u.y), found = -1;
                    foreach (int i in Enumerable.Range(0, s.tiles.Count).Where((i) => Engine.isOpenLand(s.tiles[i]) && s.players[me].explored[i] != 0 && Engine.cityAtI(s, i) == null && !s.units.Any((e) => Engine.idx(s, e.x, e.y) == i)).OrderBy((i) => Engine.distI(s, at, i)).ThenBy((i) => i))
                        if (Engine.routeTo(s, u, i % s.w, i / s.w).why == Engine.ROUTE_OCEAN) { found = i; break; }
                    if (found < 0) foreach (var tk in new[] { "sailing" }) if (!s.players[me].techs.Contains(tk)) s.players[me].techs.Add(tk);
                    if (found < 0) foreach (int i in Enumerable.Range(0, s.tiles.Count).Where((i) => Engine.isOpenLand(s.tiles[i]) && s.players[me].explored[i] != 0 && Engine.cityAtI(s, i) == null && !s.units.Any((e) => Engine.idx(s, e.x, e.y) == i)).OrderBy((i) => Engine.distI(s, at, i)).ThenBy((i) => i))
                        if (Engine.routeTo(s, u, i % s.w, i / s.w).why == Engine.ROUTE_OCEAN) { found = i; break; }
                    if (found < 0) { result = "NONE: " + string.Join(", ", Enumerable.Range(0, s.tiles.Count).Where((i) => Engine.isOpenLand(s.tiles[i])).Select((i) => Engine.routeTo(s, u, i % s.w, i / s.w).why ?? "ok").GroupBy((w) => w).Select((g) => $"{g.Key} {g.Count()}")); break; }
                    screen.Map.CenterOn(found % s.w, found / s.w);
                    screen.onTap(found % s.w, found / s.w, false);
                    result = $"tapped {found % s.w},{found / s.w}; toast {screen.LastToast}; {GoInfo()}";
                    break;
                }
                case "goinfo": result = GoInfo(); break;
                case "holdtoast": screen.HoldToast(); result = screen.LastToast ?? "none"; break;
                case "selunit": { var u = s.units.FirstOrDefault((e) => e.owner == me && e.type == arg && e.carrier == null); if (u != null) screen.SelectUnit(u.id); result = u != null ? GoInfo() : "NONE"; break; }
                case "pickgo": { var u = s.units.FirstOrDefault((e) => e.owner == me && e.dest != null); if (u != null) screen.SelectUnit(u.id); result = u != null ? GoInfo() : "none under way"; break; }
                case "raider":
                {
                    // a raider on the next tile of the selected unit's way (or any free tile beside it), to stop it
                    var u = SelUnit();
                    var pl = u.dest != null ? Engine.routeTo(s, u, u.dest.Value % s.w, u.dest.Value / s.w) : null;
                    int at = Engine.idx(s, u.x, u.y);
                    // beside it, off its way if it can be, so that the way stays open and the enemy is what stops it
                    var spots = Engine.neighbors(s, at).OrderBy((i) => pl != null && pl.tiles.Contains(i) ? 1 : 0).ThenBy((i) => i);
                    int put = spots.FirstOrDefault((i) => Engine.isOpenLand(s.tiles[i]) && Engine.cityAtI(s, i) == null && !s.units.Any((e) => Engine.idx(s, e.x, e.y) == i), -1);
                    if (put < 0) { result = "NONE"; break; }
                    var r = Engine.makeUnit(s, Engine.NEUTRAL, "warrior", put % s.w, put / s.w); r.roams = "raider";
                    screen.refresh();
                    result = $"raider at {r.x},{r.y}";
                    break;
                }
                case "rungo": screen.RunGotos(); result = $"toast {screen.LastToast}; {GoInfo()}"; break;
                case "clash":
                {
                    // for looking at a fight between two races: three ranks of the viewer's soldiers facing three of a rival's (changes the match)
                    int rival = arg == "" ? (me + 1) % s.players.Count : int.Parse(arg);
                    var c = s.cities.FirstOrDefault((e) => e.owner == me && e.capital) ?? s.cities.First((e) => e.owner == me);
                    int x0 = c.x, y0 = c.y + 4;
                    s.units.RemoveAll((e) => Engine.dist(s, e.x, e.y, x0, y0) <= 5);
                    for (int i = 0; i < s.tiles.Count; i++) { if (Engine.dist(s, i % s.w, i / s.w, x0, y0) > 4) continue; var t = s.tiles[i]; if (t.city != null && s.cities.Any((e) => e.x == i % s.w && e.y == i / s.w)) continue; t.terrain = (i % 5 == 0) ? "plains" : "grassland"; t.hills = false; t.feature = null; t.river = false; t.improvement = null; t.quarter = null; t.resource = null; t.lair = false; t.ruin = false; }
                    string[][] ranks = { new[] { "warrior", "swordsman", "champion", "spearman", "pikeman" }, new[] { "archer", "horseman", "warlord", "knight", "crossbowman" }, new[] { "mage", "catapult", "scout" } };
                    for (int side = 0; side < 2; side++) for (int r = 0; r < ranks.Length; r++) for (int q = 0; q < ranks[r].Length; q++)
                    {
                        int tx = x0 - 2 + q + (r == 2 ? 1 : 0), ty = y0 + (side == 0 ? -r : 1 + r);
                        var u = Engine.makeUnit(s, side == 0 ? rival : me, ranks[r][q], ((tx % s.w) + s.w) % s.w, ((ty % s.h) + s.h) % s.h);
                        if (r == 0 && q % 2 == 0) u.hp = 55 + 10 * q;
                    }
                    if (!Engine.atWar(s, me, rival)) Engine.declareWar(s, me, rival);
                    screen.Map.Reveal = true; screen.Map.CenterOn(x0, y0); screen.refresh();
                    result = $"{s.players[me].race} against {s.players[rival].race} at {x0},{y0}";
                    break;
                }
                case "pillage":
                {
                    var c = s.cities.FirstOrDefault((e) => e.owner == me && e.capital) ?? s.cities.First((e) => e.owner == me);
                    int n = 0;
                    foreach (var q in c.quarters.Take(arg == "" ? 1 : int.Parse(arg))) { q.pillaged = true; s.tiles[Engine.idx(s, q.x, q.y)].pillaged = true; n++; }
                    screen.refresh(); result = $"{n} quarters of {c.name} pillaged";
                    break;
                }
                case "parade":
                {
                    // for looking at the figures: one unit of every kind round a tile, the viewer's and a rival's by turns; ships and two
                    // embarked units on the water nearby (changes the match)
                    var q = arg.Split(','); int x0 = int.Parse(q[0]), y0 = int.Parse(q[1]);
                    var land = new Queue<string>(Engine.UNITS.Keys.Where((k) => Engine.UNITS[k].cls != "naval"));
                    var sea = new Queue<string>(Engine.UNITS.Keys.Where((k) => Engine.UNITS[k].cls == "naval").Concat(new[] { "warrior", "settler", "horseman" }));
                    int n = 0, rival = (me + 1) % s.players.Count;
                    var tiles = Enumerable.Range(0, s.tiles.Count).Select((i) => (i, d: Engine.dist(s, x0, y0, i % s.w, i / s.w))).Where((e) => e.d <= 5).OrderBy((e) => e.d).ThenBy((e) => e.i);
                    foreach (var (i, d) in tiles)
                    {
                        var t = s.tiles[i]; int tx = i % s.w, ty = i / s.w;
                        if (t.city != null || t.terrain == "mountain" || s.units.Any((e) => e.x == tx && e.y == ty)) continue;
                        bool wet = t.terrain == "ocean" || t.terrain == "coast";
                        var from = wet ? sea : land;
                        if (from.Count == 0) continue;
                        string type = from.Dequeue();
                        var nu = Engine.makeUnit(s, n++ % 3 == 2 ? rival : me, type, tx, ty);
                        if (wet && Engine.UNITS[type].cls != "naval") nu.embarked = true;
                    }
                    screen.Map.CenterOn(x0, y0); screen.refresh();
                    result = $"{n} units placed; {land.Count + sea.Count} without a place";
                    break;
                }
                case "foe":
                {
                    // raiders beside the player's first soldier in the open (changes the match), to look at targets and fights
                    var mine = s.units.FirstOrDefault((x) => x.owner == me && !Engine.isCivilian(x) && s.tiles[Engine.idx(s, x.x, x.y)].city == null) ?? s.units.FirstOrDefault((x) => x.owner == me && !Engine.isCivilian(x));
                    if (mine == null) { result = "no soldier"; break; }
                    int made = 0;
                    foreach (int nb in Engine.neighbors(s, Engine.idx(s, mine.x, mine.y)))
                    {
                        var t = s.tiles[nb]; int tx = nb % s.w, ty = nb / s.w;
                        if (made >= (arg == "" ? 2 : int.Parse(arg)) || t.city != null || t.terrain == "mountain" || t.terrain == "ocean" || t.terrain == "coast" || s.units.Any((e) => e.x == tx && e.y == ty)) continue;
                        var f = Engine.makeUnit(s, Engine.NEUTRAL, made == 0 ? "warrior" : "archer", tx, ty); f.roams = "raider"; f.hp = 70; made++;
                    }
                    screen.SelectUnit(mine.id); screen.refresh();
                    result = $"{made} raiders beside the {mine.type} at {mine.x},{mine.y}; {screen.UnitTargets.Count} targets";
                    break;
                }
                case "nbrs":
                {
                    // real clicks on each of the six neighbours, from a tile in an even row and from one in an odd row: the selected unit
                    // is put back and rested before each (changes the match)
                    var u = screen.Selected?.kind == "unit" ? Engine.unitById(s, screen.Selected.id) : null;
                    if (u == null) { result = "no unit selected"; break; }
                    bool open(int i) { var t = s.tiles[i]; return t.city == null && t.terrain != "mountain" && t.terrain != "ocean" && t.terrain != "coast" && !t.hills && t.feature == null && !s.units.Any((e) => e != u && e.x == i % s.w && e.y == i / s.w); }
                    int okN = 0, n = 0;
                    for (int parity = 0; parity < 2; parity++)
                    {
                        int origin = Enumerable.Range(0, s.tiles.Count).Where((i) => (i / s.w) % 2 == parity && open(i) && Engine.neighbors(s, i).All(open)).OrderBy((i) => Engine.dist(s, u.x, u.y, i % s.w, i / s.w)).DefaultIfEmpty(-1).First();
                        if (origin < 0) { result += $"[no open tile in a row of parity {parity}] "; continue; }
                        for (int k = 0; k < 6; k++)
                        {
                            u.x = origin % s.w; u.y = origin / s.w; u.moves = Engine.unitDef(s, u).move; u.embarked = false;
                            screen.Map.CenterOn(u.x, u.y); screen.SelectUnit(u.id);
                            int to = Engine.neighbors(s, origin)[k], tx = to % s.w, ty = to / s.w;
                            var at = TilePoint(tx, ty, k % 2 == 0 ? -1 : k, 0.6);
                            var hit = screen.Map.TileAt(at);
                            Click(screen.Map.Node.GetGlobalTransformWithCanvas() * at);
                            n++; bool ok = hit == (tx, ty) && u.x == tx && u.y == ty; if (ok) okN++;
                            else result += $"[WRONG: from {origin % s.w},{origin / s.w} neighbour {k} is {tx},{ty}; point {at} picks {hit}; unit at {u.x},{u.y}] ";
                        }
                        result += $"row {origin / s.w} ({(parity == 0 ? "even" : "odd")}) from {origin % s.w},{origin / s.w}; ";
                    }
                    result = $"{(okN == n && n == 12 ? "OK" : "WRONG")}: {okN} of {n} neighbour clicks moved the unit there; " + result;
                    break;
                }
                case "roads":
                {
                    // the computer players lay no roads: join each realm's cities with them, to look at roads (changes the match)
                    int laid = 0;
                    foreach (var grp in s.cities.Where((c) => c.owner >= 0).GroupBy((c) => c.owner))
                    {
                        var cs = grp.ToList();
                        for (int k = 1; k < cs.Count; k++)
                        {
                            var b = cs[k]; var a = cs.Take(k).OrderBy((o) => Engine.dist(s, o.x, o.y, b.x, b.y)).First();
                            int at = Engine.idx(s, a.x, a.y), goal = Engine.idx(s, b.x, b.y);
                            for (int guard = 0; at != goal && guard < 40; guard++)
                            {
                                s.tiles[at].road = true; laid++;
                                var next = Engine.neighbors(s, at).Where((i) => { var t = s.tiles[i]; return t.terrain != "ocean" && t.terrain != "coast" && t.terrain != "mountain"; })
                                    .OrderBy((i) => Engine.dist(s, i % s.w, i / s.w, b.x, b.y)).ThenBy((i) => i).DefaultIfEmpty(-1).First();
                                if (next < 0 || Engine.dist(s, next % s.w, next / s.w, b.x, b.y) >= Engine.dist(s, at % s.w, at / s.w, b.x, b.y)) break;
                                at = next;
                            }
                            if (at == goal) s.tiles[goal].road = true;
                        }
                    }
                    screen.refresh(); result = $"{laid} tiles of road";
                    break;
                }
                case "find":
                {
                    // centres the map on the first thing of a kind (for pictures)
                    (int x, int y)? at = null; int skip = q0(arg, out string what);
                    bool civ(Unit e) => Engine.isCivilian(e);
                    IEnumerable<(int x, int y)> all = what switch
                    {
                        "ship" => s.units.Where((e) => Engine.UNITS[e.type].cls == "naval").Select((e) => (e.x, e.y)),
                        "embarked" => s.units.Where((e) => e.embarked).Select((e) => (e.x, e.y)),
                        "battle" => s.units.Where((e) => !civ(e) && e.owner >= 0 && s.units.Any((o) => !civ(o) && o.owner != e.owner && Engine.dist(s, e.x, e.y, o.x, o.y) == 1)).Select((e) => (e.x, e.y)),
                        "citadel" => s.cities.Where((c) => s.dark.city == c.id).Select((c) => (c.x, c.y)),
                        "bigcity" => s.cities.OrderByDescending((c) => c.size).Select((c) => (c.x, c.y)),
                        "walls" => s.cities.Where((c) => c.buildings.Contains("walls")).OrderByDescending((c) => c.size).Select((c) => (c.x, c.y)),
                        "free" => s.cities.Where((c) => c.owner == Engine.NEUTRAL && s.dark.city != c.id).Select((c) => (c.x, c.y)),
                        "stack" => s.units.Where((e) => civ(e) && s.units.Any((o) => !civ(o) && o.x == e.x && o.y == e.y) && s.tiles[Engine.idx(s, e.x, e.y)].city == null).Select((e) => (e.x, e.y)),
                        "lair" => Enumerable.Range(0, s.tiles.Count).Where((i) => s.tiles[i].lair).Select((i) => (i % s.w, i / s.w)),
                        "ruin" => Enumerable.Range(0, s.tiles.Count).Where((i) => s.tiles[i].ruin).Select((i) => (i % s.w, i / s.w)),
                        "road" => Enumerable.Range(0, s.tiles.Count).Where((i) => s.tiles[i].road && s.tiles[i].city == null).Select((i) => (i % s.w, i / s.w)),
                        "frontier" => Enumerable.Range(0, s.tiles.Count).Where((i) => Engine.tileOwner(s, s.tiles[i]) is int o && o >= 0 && Engine.neighbors(s, i).Any((n) => Engine.tileOwner(s, s.tiles[n]) is int o2 && o2 >= 0 && o2 != o)).Select((i) => (i % s.w, i / s.w)),
                        "seam" => Enumerable.Range(0, s.h).Where((y) => s.tiles[y * s.w].terrain != "ocean" && s.tiles[y * s.w + s.w - 1].terrain != "ocean").Select((y) => (0, y)).Concat(new[] { (0, 0) }),
                        _ => s.units.Where((e) => e.type == what).Select((e) => (e.x, e.y)).Concat(Enumerable.Range(0, s.tiles.Count).Where((i) => s.tiles[i].terrain == what || s.tiles[i].feature == what || s.tiles[i].improvement == what || s.tiles[i].quarter == what || s.tiles[i].resource == what).Select((i) => (i % s.w, i / s.w))),
                    };
                    var list = all.ToList();
                    if (list.Count > 0) at = list[Math.Min(skip, list.Count - 1)];
                    if (at is (int fx, int fy)) { screen.Map.CenterOn(fx, fy); result = $"{what} at {fx},{fy} ({list.Count} found)"; } else result = $"no {what}";
                    break;
                }
                case "edge":
                {
                    // for looking at the edge of what is known: a soldier of the viewer's put where land in sight, land seen before and the
                    // unknown all meet, with two raiders beside it, selected (changes the match)
                    var pl = s.players[me]; int best = -1, bestScore = -1;
                    for (int i = 0; i < s.tiles.Count; i++)
                    {
                        var t = s.tiles[i]; int x = i % s.w, y = i / s.w;
                        if (pl.explored[i] != 1 || t.terrain == "ocean" || t.terrain == "coast" || t.terrain == "mountain" || t.city != null || s.units.Any((e) => e.x == x && e.y == y)) continue;
                        int unk = 0, kn = 0, land = 0;
                        for (int dy = -4; dy <= 4; dy++) for (int dx = -4; dx <= 4; dx++)
                        {
                            int j = Engine.idx(s, x + dx, y + dy); if (Engine.dist(s, x, y, j % s.w, j / s.w) > 4) continue;
                            if (pl.explored[j] == 1) { kn++; if (s.tiles[j].terrain != "ocean" && s.tiles[j].terrain != "coast") land++; } else unk++;
                        }
                        int score = Math.Min(unk * 2, kn) + land;
                        if (unk >= 8 && score > bestScore) { bestScore = score; best = i; }
                    }
                    if (best < 0) { result = "no edge"; break; }
                    var mine = Engine.makeUnit(s, me, "swordsman", best % s.w, best / s.w);
                    int made = 0;
                    foreach (int nb in Engine.neighbors(s, best))
                    {
                        var t = s.tiles[nb]; int tx = nb % s.w, ty = nb / s.w;
                        if (made >= 2 || t.city != null || t.terrain == "mountain" || t.terrain == "ocean" || t.terrain == "coast" || s.units.Any((e) => e.x == tx && e.y == ty)) continue;
                        var f = Engine.makeUnit(s, Engine.NEUTRAL, made == 0 ? "warrior" : "archer", tx, ty); f.roams = "raider"; f.hp = 70; made++;
                    }
                    screen.Map.Reveal = false; screen.refresh(); screen.SelectUnit(mine.id); screen.Map.CenterOn(mine.x, mine.y); screen.refresh();
                    result = $"edge at {mine.x},{mine.y}: {made} raiders; {screen.UnitTargets.Count} targets";
                    break;
                }
                case "sampler":
                {
                    // for looking at the ground: a patch with every kind of terrain side by side, far from any city (changes the match)
                    int best = 0, bestD = -1;
                    for (int i = 0; i < s.tiles.Count; i++) { int d = s.cities.Count == 0 ? 0 : s.cities.Min((c) => Engine.dist(s, i % s.w, i / s.w, c.x, c.y)); int row = i / s.w; if (row < 5 || row > s.h - 6) continue; if (d > bestD) { bestD = d; best = i; } }
                    int x0 = best % s.w, y0 = best / s.w;
                    // rows from the north: tundra and peaks, peaks and woods, woods and hills, open land, marsh and desert, shore, sea
                    string[] rows = {
                        "T Tf Th M  M  Tf T  Th T ",
                        "M  M  Tf Gf M  M  Ph Dh M ",
                        "Gf Gf Gh Gf Pf P  Ph D  Dh",
                        "G  G  Gr Gr P  Pr P  D  D ",
                        "Gm Gm G  Gr Pm P  D  D  Dh",
                        "C  Gm C  Gr G  C  D  C  C ",
                        "O  C  C  C  C  C  C  O  O ",
                    };
                    s.units.RemoveAll((e) => Engine.dist(s, e.x, e.y, x0, y0) <= 6);
                    for (int r = 0; r < rows.Length; r++)
                    {
                        var cells = rows[r].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        for (int q = 0; q < cells.Length; q++)
                        {
                            int i = Engine.idx(s, x0 - 4 + q, y0 - 3 + r); var t = s.tiles[i]; string cell = cells[q];
                            if (t.city != null && s.cities.Any((e) => e.x == i % s.w && e.y == i / s.w)) continue;
                            t.terrain = cell[0] switch { 'T' => "tundra", 'M' => "mountain", 'P' => "plains", 'D' => "desert", 'C' => "coast", 'O' => "ocean", _ => "grassland" };
                            t.hills = cell.Contains('h'); t.feature = cell.Contains('f') ? "forest" : cell.Contains('m') ? "marsh" : null; t.river = cell.Contains('r');
                            t.road = r == 3 && q >= 4 && q <= 7; t.improvement = null; t.quarter = null; t.resource = null; t.lair = false; t.ruin = r == 2 && q == 5; t.pillaged = false;
                        }
                    }
                    Engine.makeUnit(s, me, "swordsman", x0 - 2, y0); Engine.makeUnit(s, me, "archer", x0 + 3, y0 - 1); Engine.makeUnit(s, (me + 1) % s.players.Count, "horseman", x0 + 1, y0 + 1);
                    screen.Map.Reveal = true; screen.Map.CenterOn(x0, y0); screen.refresh();
                    result = $"terrain sampler at {x0},{y0}";
                    break;
                }
                // ---- test-only: put the match into a state of the deeper rules, to look at how it is shown ----
                case "loyal":
                {
                    // loyal:N (the first city that is not the capital, else the capital) or loyal:N,capital
                    var q = arg.Split(',');
                    var c = (q.Length > 1 ? null : s.cities.FirstOrDefault((x) => x.owner == me && !x.capital)) ?? s.cities.First((x) => x.owner == me);
                    c.loyalty = double.Parse(q[0], System.Globalization.CultureInfo.InvariantCulture);
                    screen.SelectCity(c.id);
                    result = $"{c.name} at {c.x},{c.y} (id {c.id}) loyalty {c.loyalty} ({T.signed(Engine.loyaltyLines(s, c).total)} a turn), restless {Engine.cityRestless(c)}";
                    break;
                }
                case "breakaway": { var c = s.cities.First((x) => x.owner == me && !x.capital); Engine.breakAway(s, c, arg == "" ? Engine.NEUTRAL : int.Parse(arg)); screen.refresh(); result = $"{c.name} now held by {c.owner}"; break; }
                case "gov": { Engine.setGovernment(s, me, arg); s.players[me].govTurn = -99; screen.refresh(); result = $"government {s.players[me].government}, age {Engine.age(s)}, turmoil until {s.players[me].turmoilUntil?.ToString() ?? "none"}"; break; }
                case "hud":
                {
                    // hud:off hides everything but the map (for pictures of the map alone); hud:on shows it again
                    bool on = arg != "off"; int n = 0;
                    foreach (var ch in screen.GetChildren())
                    {
                        if (ch == screen.Map.Node) continue;
                        if (ch is CanvasItem ci) { ci.Visible = on; n++; } else if (ch is CanvasLayer cl) { cl.Visible = on; n++; }
                    }
                    result = $"{n} layers {(on ? "shown" : "hidden")}";
                    break;
                }
                case "sizeshow":
                {
                    // sizeshow:<types,+separated>[,capital|town]: my capital (or another city of mine) with these units on the tiles round it,
                    // one tile of forest among them, for judging how big things stand beside each other (changes the match)
                    var q = arg.Split(','); var types = q[0].Split('+'); bool town = q.Length > 1 && q[1] == "town";
                    var c = s.cities.Where((e) => e.owner == me && e.capital != town).OrderByDescending((e) => e.size).First();
                    var ring = Engine.neighbors(s, Engine.idx(s, c.x, c.y)).Where((i) => s.tiles[i].terrain != "ocean" && s.tiles[i].terrain != "coast" && Engine.cityAtI(s, i) == null).ToList();
                    s.units.RemoveAll((e) => Engine.dist(s, e.x, e.y, c.x, c.y) <= 1);
                    for (int n = 0; n < ring.Count; n++)
                    {
                        var t = s.tiles[ring[n]]; t.terrain = "grassland"; t.hills = false; t.improvement = null; t.quarter = null; t.resource = null; t.lair = false; t.ruin = false; t.river = false;
                        t.feature = n == ring.Count - 1 ? "forest" : null;
                        if (n < types.Length && n < ring.Count - 1) Engine.makeUnit(s, me, types[n], ring[n] % s.w, ring[n] / s.w);
                    }
                    if (ring.Count > types.Length + 1) Engine.makeUnit(s, me, "spearman", ring[^1] % s.w, ring[^1] / s.w);
                    screen.Map.Reveal = true; screen.Map.CenterOn(c.x, c.y); screen.refresh();
                    result = $"{c.name} size {c.size} at {c.x},{c.y}; ring {ring.Count}";
                    break;
                }
                case "besiege":
                {
                    // besiege:<type>[,walls[,hp]] (for looking at a city in combat): the nearest rival city, walled with that much health
                    // (and the city with hp), my unit of that type on open land beside it, at war with its owner, and the unit selected
                    var q = arg.Split(',');
                    var mine = s.cities.First((x) => x.owner == me);
                    var c = s.cities.Where((x) => x.owner != me && x.owner != Engine.NEUTRAL).OrderBy((x) => Engine.dist(s, x.x, x.y, mine.x, mine.y)).First();
                    if (q.Length > 1) { if (!c.buildings.Contains("walls")) c.buildings.Add("walls"); c.walls = double.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture); }
                    if (q.Length > 2) c.hp = double.Parse(q[2], System.Globalization.CultureInfo.InvariantCulture);
                    int at = Engine.neighbors(s, Engine.idx(s, c.x, c.y)).First((i) => Engine.isOpenLand(s.tiles[i]) && Engine.cityAtI(s, i) == null);
                    s.units.RemoveAll((e) => Engine.idx(s, e.x, e.y) == at);
                    var u = Engine.makeUnit(s, me, q[0], at % s.w, at / s.w);
                    if (!Engine.atWar(s, me, c.owner)) Engine.declareWar(s, me, c.owner);
                    screen.SelectUnit(u.id); screen.refresh();
                    result = $"{Engine.unitDef(s, u).name} at {u.x},{u.y} besieges {c.name} at {c.x},{c.y}: walls {c.walls}/{Engine.wallMaxHp(s, c)}, city {c.hp}; targets {string.Join(",", screen.CityTargets)}";
                    break;
                }
                case "storm":
                {
                    // storm (sieges and fates): the nearest rival city that is not a seat of power falls to my warrior through act(), as a
                    // person's attack would, and the fate sheet opens
                    var mine = s.cities.First((x) => x.owner == me);
                    var c = s.cities.Where((x) => x.owner != me && x.owner != Engine.NEUTRAL && x.seat == null).OrderBy((x) => Engine.dist(s, x.x, x.y, mine.x, mine.y)).FirstOrDefault()
                        ?? s.cities.Where((x) => x.owner != me && x.owner != Engine.NEUTRAL).OrderBy((x) => Engine.dist(s, x.x, x.y, mine.x, mine.y)).First();
                    if (!Engine.atWar(s, me, c.owner)) Engine.declareWar(s, me, c.owner);
                    c.hp = 0; c.walls = 0;
                    s.units.RemoveAll((e) => e.x == c.x && e.y == c.y);
                    int at = Engine.neighbors(s, Engine.idx(s, c.x, c.y)).First((i) => Engine.isOpenLand(s.tiles[i]) && Engine.cityAtI(s, i) == null);
                    s.units.RemoveAll((e) => Engine.idx(s, e.x, e.y) == at);
                    var u = Engine.makeUnit(s, me, "warrior", at % s.w, at / s.w);
                    screen.centre(c.x, c.y);
                    bool ok = screen.act(new Act { type = "attackCity", unit = u.id, city = c.id });
                    screen.refresh();
                    result = $"stormed {c.name}: {ok}, owner {c.owner}, fate for {c.fateFor}, from {c.takenFrom}";
                    break;
                }
                case "ring":
                {
                    // ring:N[,mine] (sieges): the nearest rival city ringed by three of my soldiers, N turns into its siege; with ",mine" my
                    // second city (or first) ringed by its nearest rival's soldiers instead
                    var q = arg.Split(',');
                    int turns = int.Parse(q[0]);
                    bool minebeset = q.Length > 1 && q[1] == "mine";
                    var home = s.cities.First((x) => x.owner == me);
                    City c; int by;
                    if (minebeset)
                    {
                        c = s.cities.Where((x) => x.owner == me).Skip(1).FirstOrDefault() ?? home;
                        by = s.cities.Where((x) => x.owner != me && x.owner != Engine.NEUTRAL).OrderBy((x) => Engine.dist(s, x.x, x.y, c.x, c.y)).First().owner;
                    }
                    else
                    {
                        c = s.cities.Where((x) => x.owner != me && x.owner != Engine.NEUTRAL).OrderBy((x) => Engine.dist(s, x.x, x.y, home.x, home.y)).First();
                        by = me;
                    }
                    if (!Engine.atWar(s, me, minebeset ? by : c.owner)) Engine.declareWar(s, me, minebeset ? by : c.owner);
                    int n = 0;
                    foreach (int i in Engine.neighbors(s, Engine.idx(s, c.x, c.y)))
                    {
                        if (n >= 3 || !Engine.isOpenLand(s.tiles[i]) || Engine.cityAtI(s, i) != null) continue;
                        s.units.RemoveAll((e) => Engine.idx(s, e.x, e.y) == i);
                        Engine.makeUnit(s, by, n == 1 ? "spearman" : "warrior", i % s.w, i / s.w); n++;
                    }
                    c.siege = turns; c.siegeBy = by;
                    foreach (var pl in s.players) pl.explored[Engine.idx(s, c.x, c.y)] = 1;
                    screen.centre(c.x, c.y); screen.SelectCity(c.id); screen.refresh();
                    result = $"{c.name} ringed by {n} of player {by}'s soldiers, siege {c.siege}; besieger now {Engine.besieger(s, c)}";
                    break;
                }
                case "walls":
                {
                    // walls:N[,hp] (the first city of mine gets walls with N health, N may be "full", and the city hp health) and is selected
                    var q = arg.Split(',');
                    var c = s.cities.First((x) => x.owner == me);
                    if (!c.buildings.Contains("walls")) c.buildings.Add("walls");
                    c.walls = q[0] == "full" ? Engine.wallMaxHp(s, c) : double.Parse(q[0], System.Globalization.CultureInfo.InvariantCulture);
                    if (q.Length > 1) c.hp = double.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture);
                    if (q.Length > 2 && q[2] == "hit") c.hitTurn = s.turn;
                    screen.SelectCity(c.id); screen.refresh();
                    result = $"{c.name} walls {c.walls}/{Engine.wallMaxHp(s, c)}, bar {Engine.wallShare(s, c)}";
                    break;
                }
                case "turmoil": { s.players[me].turmoilUntil = s.turn + int.Parse(arg) - 1; screen.refresh(); result = $"in turmoil {Engine.inTurmoil(s, me)} through turn {s.players[me].turmoilUntil}"; break; }
                case "stock": { foreach (string kv in arg.Split(',')) { var q = kv.Split('='); s.players[me].stock[q[0]] = double.Parse(q[1]); } Engine.refreshSupply(s, me); screen.refresh(); result = string.Join(", ", Engine.STRATEGICS.Select((k) => $"{k} {s.players[me].stock[k]}")); break; }
                case "short":
                {
                    // short:<resource>: the stock is emptied and a unit that draws on it stands by the capital
                    var p = s.players[me];
                    string? type = Engine.UNITS.Keys.FirstOrDefault((t) => Engine.raceCanTrain(p.race, t) && (Engine.unitDefFor(p.race, t).needs?.Get(arg, 0) ?? 0) > 0);
                    var cap = s.cities.First((x) => x.owner == me);
                    Unit? u = s.units.FirstOrDefault((x) => x.owner == me && (Engine.unitDef(s, x).needs?.Get(arg, 0) ?? 0) > 0);
                    if (u == null && type != null)
                    {
                        int at = Engine.neighbors(s, Engine.idx(s, cap.x, cap.y)).First((i) => Engine.isOpenLand(s.tiles[i]) && !s.units.Any((x) => Engine.idx(s, x.x, x.y) == i) && !s.cities.Any((x) => Engine.idx(s, x.x, x.y) == i));
                        u = Engine.makeUnit(s, me, type, at % s.w, at / s.w); u.hp = 60;
                    }
                    p.stock[arg] = 0; Engine.refreshSupply(s, me);
                    if (u != null) screen.SelectUnit(u.id); else screen.refresh();
                    result = $"short of [{string.Join(",", p.@short)}], unit {(u == null ? "none" : $"{Engine.unitDef(s, u).name} {u.id}")}";
                    break;
                }
                case "adopt": { foreach (string id in arg.Split(',')) s.players[me].policies.Add(id); screen.refresh(); result = $"policies {string.Join(",", s.players[me].policies)}"; break; }
                case "culture": s.players[me].culture = double.Parse(arg); screen.refresh(); break;
                case "learn": { foreach (string id in arg.Split(',')) if (!s.players[me].techs.Contains(id)) s.players[me].techs.Add(id); screen.refresh(); break; }
                case "log": // the last N lines of the person's log: which are alerts and which have a place
                    result = "\n" + string.Join("\n", s.log.Where((l) => l.player == me).TakeLast(int.Parse(arg)).Select((l) => $"  t{l.turn}{(l.alert ? " ALERT" : "")}{(l.x != null ? $" @{l.x},{l.y}" : "")}: {l.text}"));
                    break;
                case "holdsay": screen.toast(arg); screen.HoldToast(); break; // a message that stays up, for pictures of where it sits
                case "notes": result = "\n" + string.Join("\n", screen.NoteTexts().Select((t) => "  " + t)); break;
                case "centre": { var q = arg.Split(','); screen.Map.CenterOn(int.Parse(q[0]), int.Parse(q[1])); break; }
                case "zoom": screen.Map.SetZoom(double.Parse(arg, System.Globalization.CultureInfo.InvariantCulture)); result = $"zoom {screen.Map.View.cam.zoom:F3}"; break;
                case "list":
                    result = string.Join(" ", screen.FindChildren(arg + "*", "", true, false).OfType<Control>().Select((c) => c.Name + (c.Modulate.A < 1 || (c is BaseButton b && b.Disabled) ? "(off)" : "")));
                    break;
                case "tips": // every picture button on screen, and any that has no tooltip or no name of its own
                    {
                        var all = screen.FindChildren("*", "", true, false).OfType<IconButton>().Where((b) => b.IsVisibleInTree()).ToList();
                        var bad = all.Where((b) => string.IsNullOrEmpty(b.TooltipText) || b.Name.ToString().StartsWith("@")).Select((b) => b.Name.ToString()).ToList();
                        result = $"{all.Count} picture buttons ({string.Join(" ", all.Select((b) => b.Name.ToString()))}); without a tooltip or a name: {(bad.Count == 0 ? "none" : string.Join(" ", bad))}";
                    }
                    break;
                case "scroll":
                    foreach (var sc in screen.FindChildren("body", "", true, false).OfType<ScrollContainer>()) sc.ScrollVertical = int.Parse(arg);
                    break;
                case "explorer":
                {
                    // explorer: a scout at the capital told to explore on its own (changes the match); explorer:? reports on the viewer's explorers
                    var e = s.players[me].explored; double known = 100.0 * e.Count((x) => x != 0) / e.Count;
                    if (arg == "?") { result = $"map known {known:F1}%; explorers: {string.Join(" ", s.units.Where((u) => u.owner == me && Engine.unitDef(s, u).cls == "scout").Select((u) => $"{u.type}@{u.x},{u.y} hp {u.hp} exploring {u.exploring}"))}; toast {screen.LastToast ?? "none"}"; break; }
                    var c = s.cities.FirstOrDefault((x) => x.owner == me && x.capital) ?? s.cities.FirstOrDefault((x) => x.owner == me);
                    var at = c != null ? (c.x, c.y) : (s.units.First((x) => x.owner == me).x, s.units.First((x) => x.owner == me).y);
                    var nu = Engine.makeUnit(s, me, "scout", at.Item1, at.Item2);
                    Engine.applyAction(s, new Act { type = "explore", unit = nu.id, on = true });
                    screen.refresh(); result = $"scout {nu.id} exploring from {at.Item1},{at.Item2}; map known {known:F1}%";
                    break;
                }
                case "end": screen.endTurn(false); result = screen.MyTurn ? $"still my turn: {Sel()}, panel {screen.OpenPanel ?? "none"}" : "ended"; waitTurn = !screen.MyTurn; break;
                case "endany": screen.endTurn(true); result = screen.MyTurn ? "still my turn" : "ended"; waitTurn = !screen.MyTurn; break;
                case "turns":
                {
                    int n = int.Parse(arg);
                    if (n > 1) { var rest = steps.ToList(); steps.Clear(); steps.Enqueue($"turns:{n - 1}"); foreach (string r in rest) steps.Enqueue(r); }
                    if (screen.OpenPanel != null) screen.Open("none");
                    screen.endTurn(true); waitTurn = true; result = $"turn {s.turn}";
                    break;
                }
                case "wait": waitTurn = true; break;
                case "say":
                    result = $"turn {s.turn}, current {s.current}, my turn {screen.MyTurn}, cities {s.cities.Count((c) => c.owner == me)}, units {s.units.Count((u) => u.owner == me)}, research {s.players[me].research ?? "none"}, "
                        + $"queue [{string.Join(" | ", s.cities.Where((c) => c.owner == me).Select((c) => $"{c.name}: {string.Join(",", c.queue.Select((q) => q.id))}"))}], {Sel()}, panel {screen.OpenPanel ?? "none"}, toast {screen.LastToast ?? "none"}, faults {screen.Faults}";
                    break;
                // ---- access (Access.cs, Keys.cs, Palette.cs, MatchAccess.cs) ----
                // rebind:<action>,<key> (the Keys page waits for a key for the action and is given this one)   slide:<id>,<step> (a slider on the page)
                // access (the access settings in force)   measure:<id> (a control's size in interface units and on the screen, and its letters)
                // keyoverlay (what the key overlay lists)   sentry (a rival at war steps into view beside the capital)   hist (the bell's history as shown)
                case "rebind": { var q = arg.Split(',', 2); result = shell.StartCapture(q[0]) && shell.CaptureKey(q[1]) ? shell.LastBind ?? "" : "NOT BOUND"; break; }
                case "slide":
                {
                    var q = arg.Split(',');
                    var host = (main.Match != null ? main.Match.FindChild(q[0], true, false) : null) ?? shell.FindChild(q[0], true, false);
                    var sl = host as Godot.Range ?? host?.FindChildren("*", "Range", true, false).OfType<Godot.Range>().FirstOrDefault();
                    if (sl == null) { result = "NOT FOUND"; break; }
                    sl.Value = double.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture); result = $"value {sl.Value}";
                    break;
                }
                case "access":
                {
                    var st = shell.profile.settings;
                    result = $"uiScale {st.uiScale} (content scale {GetWindow().ContentScaleFactor:F2}), text {st.textSize} (x{Ui.TextScale:F2}), tips {st.tipDelay} ({ProjectSettings.GetSetting("gui/timers/tooltip_delay_sec")} s), "
                        + $"hover {st.hoverDelay}/{HoverCard.DelayMs} ms, lensAuto {st.lensAuto}/{Lenses.Auto}, colours {st.colours} (humans {Palette.Player("humans")}, elves {Palette.Player("elves")}, pattern {Palette.Pattern("elves")}), "
                        + $"moments {st.moments}/{Access.Moments}, follow {st.followUnit}/{Access.FollowUnit}, muted [{string.Join(",", st.muted)}], keys chosen [{string.Join(" ", st.keys.Select((kv) => $"{kv.Key}={string.Join("/", kv.Value)}"))}], "
                        + $"next-unit key {Keys.ShowAll("next-unit")}"
                        + (main.Match != null ? $"; panel {screen.OpenPanel ?? "none"}, toast {screen.LastToast ?? "none"}" : $"; page {shell.Screen}");
                    break;
                }
                case "measure":
                {
                    var n = ((main.Match != null ? main.Match.FindChild(arg, true, false) : null) ?? shell.FindChild(arg, true, false)) as Control;
                    if (n == null) { result = "NOT FOUND"; break; }
                    var lab = n as Label ?? n.FindChildren("*", "Label", true, false).OfType<Label>().FirstOrDefault();
                    var onScreen = n.GetGlobalTransformWithCanvas().Scale * n.Size * GetViewport().GetFinalTransform().Scale;
                    result = $"size {n.Size.X:F0}x{n.Size.Y:F0} units, {onScreen.X:F0}x{onScreen.Y:F0} on screen; font {(lab != null ? lab.GetThemeFontSize("font_size") : 0)}; window {GetWindow().Size.X}x{GetWindow().Size.Y}, view {GetViewport().GetVisibleRect().Size.X:F0}x{GetViewport().GetVisibleRect().Size.Y:F0}";
                    break;
                }
                case "keyoverlay": result = screen.KeyOverlayText(); break;
                case "seerival": // looks at the rival city nearest the person's capital, half way between the two (for pictures of borders)
                {
                    var cap = s.cities.First((e) => e.owner == me);
                    var rc = s.cities.Where((e) => e.owner != me && e.owner != Engine.NEUTRAL).OrderBy((e) => Engine.dist(s, e.x, e.y, cap.x, cap.y)).First();
                    screen.Map.CenterOn(rc.x, rc.y); result = $"{rc.name} of {s.players[rc.owner].race} at {rc.x},{rc.y}";
                    break;
                }
                case "pagescroll": foreach (var sc in shell.FindChildren("page-*", "ScrollContainer", true, false).OfType<ScrollContainer>()) sc.ScrollVertical = int.Parse(arg); break;
                case "sentry":
                {
                    int rival = s.players.First((o) => o.id != me && o.alive).id;
                    if (!Engine.atWar(s, me, rival)) Engine.declareWar(s, me, rival);
                    var c = s.cities.FirstOrDefault((e) => e.owner == me && e.capital) ?? s.cities.First((e) => e.owner == me);
                    var vis = Engine.visibleTiles(s, me);
                    int at = Enumerable.Range(0, s.tiles.Count).Where((i) => vis[i] != 0 && Engine.isOpenLand(s.tiles[i]) && Engine.dist(s, i % s.w, i / s.w, c.x, c.y) == 2
                        && !s.units.Any((u) => u.x == i % s.w && u.y == i / s.w) && !s.cities.Any((x) => x.x == i % s.w && x.y == i / s.w)).First();
                    var foe = Engine.makeUnit(s, rival, "warrior", at % s.w, at / s.w);
                    screen.refresh(); screen.refresh(); // the second look must not tell of it again
                    result = $"{s.players[rival].race} warrior #{foe.id} at {foe.x},{foe.y} near {c.name}; sentry [{string.Join(" | ", screen.SentryTexts())}]; toast {screen.LastToast ?? "none"}";
                    break;
                }
                case "hist": result = $"{screen.HistoryState()}; {Sel()}; camera {screen.Map.View.cam.x:F1},{screen.Map.View.cam.y:F1}; panel {screen.OpenPanel ?? "none"}"; break;
                // ---- ui-map: the hover card, the minimap, the context lenses and map pins ----
                case "hovercard":
                {
                    // the card for a tile, at the tile's place (hovercard:x,y), or what the card shows now (hovercard)
                    if (arg == "best") arg = screen.BestSite;
                    if (arg != "") { var q = arg.Split(','); screen.Map.CenterOn(int.Parse(q[0]), int.Parse(q[1])); bool ok = screen.ShowHoverCard(int.Parse(q[0]), int.Parse(q[1])); result = ok ? "shown" : "not shown (unexplored)"; }
                    else result = screen.HoverTile >= 0 ? $"shown for {screen.HoverTile % s.w},{screen.HoverTile / s.w}" : "hidden";
                    break;
                }
                case "hovertile":
                {
                    // where a tile is drawn, in window units (for a real hover:x,y), and the first explored land tile near the view's middle
                    var map = screen.Map; var mid = map.TileAt(map.Node.Size / 2);
                    int pick = Engine.idx(s, mid.x, mid.y);
                    if (arg != "") { var q = arg.Split(','); pick = Engine.idx(s, int.Parse(q[0]), int.Parse(q[1])); }
                    var at = map.Node.GetGlobalTransformWithCanvas() * map.TileToScreen(pick % s.w, pick / s.w);
                    hoverPoint = at;
                    result = $"tile {pick % s.w},{pick / s.w} at {at.X:F0},{at.Y:F0}";
                    break;
                }
                case "hoverthere":
                {
                    // a real pointer move onto the point found by hovertile (then wait: the card shows after HoverCard.DelayMs)
                    var vp = GetViewport();
                    vp.PushInput(new InputEventMouseMotion { Position = hoverPoint + new Vector2(3, 0), GlobalPosition = hoverPoint + new Vector2(3, 0) });
                    vp.PushInput(new InputEventMouseMotion { Position = hoverPoint, GlobalPosition = hoverPoint, Relative = new Vector2(-3, 0) });
                    result = $"pointer at {hoverPoint.X:F0},{hoverPoint.Y:F0}";
                    break;
                }
                case "unit":
                {
                    // unit:type[,neutral|N] makes a unit (the person's, a raider's or seat N's) on open land near the capital, and selects it if it is the person's
                    var q = arg.Split(','); int owner = q.Length > 1 ? (q[1] == "neutral" ? Engine.NEUTRAL : int.Parse(q[1])) : me;
                    var cap = s.cities.FirstOrDefault((c) => c.owner == me && c.capital) ?? s.cities.First((c) => c.owner == me);
                    int r = owner == me ? 1 : 3;
                    int at = Engine.within(s, cap.x, cap.y, r + 1).Where((i) => Engine.distI(s, i, Engine.idx(s, cap.x, cap.y)) >= r && Engine.isOpenLand(s.tiles[i]) && Engine.cityAtI(s, i) == null && !s.units.Any((e) => Engine.idx(s, e.x, e.y) == i)).DefaultIfEmpty(-1).First();
                    if (at < 0) { result = "no room"; break; }
                    var nu = Engine.makeUnit(s, owner, q[0], at % s.w, at / s.w);
                    if (owner == me) screen.SelectUnit(nu.id); else screen.refresh();
                    result = $"made {nu.type} #{nu.id} of {owner} at {nu.x},{nu.y}; {Sel()}";
                    break;
                }
                case "lens": screen.PressLens(arg); result = $"lens {screen.LensMode ?? "none"}, {screen.LensTiles} tiles marked"; break;
                case "lensinfo": result = $"lens {screen.LensMode ?? "none"}, {screen.LensTiles} tiles marked, auto {Lenses.Auto}, {Sel()}, best site {screen.BestSite}"; break;
                case "minimap":
                {
                    var mm = screen.FindChild("minimap", true, false) as Control; var view = screen.Minimap;
                    var bottom = screen.FindChild("bottom", true, false) as Control;
                    bool overlap = mm != null && bottom != null && mm.GetGlobalRect().Intersects(bottom.GetGlobalRect());
                    result = mm == null ? "NOT FOUND" : $"minimap at {mm.GetGlobalRect().Position.X:F0},{mm.GetGlobalRect().Position.Y:F0} size {mm.Size.X:F0}x{mm.Size.Y:F0}, picture {(view.Visible ? $"{view.Size.X:F0}x{view.Size.Y:F0}" : "folded")}, built {view.Builds} times, overlaps the bottom panel: {overlap}, frame on {view.FrameTiles}";
                    break;
                }
                case "minimapclick":
                {
                    // a real click at a fraction of the minimap's picture (minimapclick:fx,fy); says where the camera looked before and after
                    var q = arg.Split(','); var view = screen.Minimap; var map = screen.Map;
                    var before = map.TileAt(map.Node.Size / 2);
                    var local = new Vector2(view.Size.X * float.Parse(q[0], System.Globalization.CultureInfo.InvariantCulture), view.Size.Y * float.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture));
                    var want = view.TileAtPoint(local);
                    // (window units: through the stretch of the picture, for windows other than 1600x900)
                    Click(GetViewport().GetFinalTransform() * (view.GetGlobalTransformWithCanvas() * local));
                    minimapWant = want; minimapBefore = before;
                    result = $"clicked the minimap at tile {want.x},{want.y}; the view's middle was {before.x},{before.y}";
                    break;
                }
                case "minimapcheck":
                {
                    // after minimapclick and a frame: the camera looks at (or right beside) the tile clicked
                    var map = screen.Map; var now = map.TileAt(map.Node.Size / 2);
                    int d = Engine.dist(s, now.x, now.y, minimapWant.x, minimapWant.y);
                    result = $"{(d <= 2 && now != minimapBefore ? "MOVED" : "NOT MOVED")}: the view's middle is {now.x},{now.y} ({d} from {minimapWant.x},{minimapWant.y}, was {minimapBefore.x},{minimapBefore.y})";
                    break;
                }
                case "pin": { var q = arg.Split(',', 3); var p = screen.AddPin(int.Parse(q[0]), int.Parse(q[1]), q.Length > 2 ? q[2] : ""); result = $"pinned {p.label} at {p.x},{p.y}; {screen.Pins.Count} pins"; break; }
                case "pins": result = $"{screen.Pins.Count} pins [{screen.PinsText()}] key {screen.PinKey}"; break;
                case "pindel": result = screen.RemovePin(int.Parse(arg)) ? $"deleted; {screen.Pins.Count} pins" : "NO SUCH PIN"; break;
                case "pinrename": { var q = arg.Split(',', 2); result = screen.RenamePin(int.Parse(q[0]), q[1]) ? $"renamed: {screen.PinsText()}" : "NO SUCH PIN"; break; }
                                default: result = PanelsStep(cmd, arg) ?? "UNKNOWN STEP"; break; // panels: the steps of TestDriverPanels.cs
            }
        }
        catch (InvalidOperationException e) when (main.Match == null) { result = e.Message; }
        catch (Exception e) { result = $"EXCEPTION {e}"; }
        GD.Print($"do {step}{(result == "" ? "" : $" -> {result}")}");
        // a picture needs the frames after a change to be drawn first
        if (idle == 0) idle = steps.Count > 0 && steps.Peek().StartsWith("shot") ? 4 : 1;
    }
    int benchLeft; bool benchPan; ulong benchLast; readonly List<double> benchTimes = new(); long benchCalls, benchTris; int benchDrawn;
    /// One frame of a measurement: the time since the frame before, and what the renderer drew.
    void Bench()
    {
        ulong now = Time.GetTicksUsec();
        var vp = GetViewport(); var at = new Vector2(GetWindow().Size.X * 0.45f, GetWindow().Size.Y * 0.55f);
        if (benchLast == 0)
        {
            if (benchPan) { vp.PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at }); vp.PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = at, GlobalPosition = at, ButtonMask = MouseButtonMask.Left }); }
        }
        else
        {
            benchTimes.Add((now - benchLast) / 1000.0);
            benchCalls += (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame); benchTris += (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame);
            benchLeft--;
        }
        benchLast = now;
        if (benchPan)
        {
            // back and forth, so that a long run stays over the same country
            var rel = new Vector2((benchTimes.Count / 40) % 2 == 0 ? -6 : 6, (benchTimes.Count / 40) % 2 == 0 ? -2 : 2);
            vp.PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at, Relative = rel, ButtonMask = MouseButtonMask.Left });
        }
        if (benchLeft > 0) return;
        if (benchPan) vp.PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = at, GlobalPosition = at });
        int n = benchTimes.Count; var sorted = benchTimes.OrderBy((x) => x).ToList();
        GD.Print($"  {(benchPan ? "pan" : "bench")}: {n} frames, mean {benchTimes.Sum() / n:F1} ms, median {sorted[n / 2]:F1} ms, worst {sorted[^1]:F1} ms; {Godot.Engine.GetFramesDrawn() - benchDrawn} frames drawn; mean {benchCalls / n} draw calls, {benchTris / n} triangles; viewport {GetViewport().GetVisibleRect().Size}");
        idle = 1;
    }
    /// Where on the map control a point of a tile is: its centre, or the fraction f of the way to corner c.
    Vector2 TilePoint(int tx, int ty, int c, double f)
    {
        return screen.Map.TilePoint(tx, ty, c, f);
    }
    void Click(Vector2 at)
    {
        var vp = GetViewport();
        vp.PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at });
        vp.PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = at, GlobalPosition = at, ButtonMask = MouseButtonMask.Left });
        vp.PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = at, GlobalPosition = at });
    }
    string Full() { main.ToggleFullscreen(); return $"fullscreen {shell.profile.settings.fullscreen}, window mode {GetWindow().Mode}"; }
    static int q0(string arg, out string what) { var p = arg.Split(','); what = p[0]; return p.Length > 1 ? int.Parse(p[1]) : 0; }
    string Sel() => screen.Selected == null ? "nothing selected" : $"selected {screen.Selected.kind} {screen.Selected.id}";
}
