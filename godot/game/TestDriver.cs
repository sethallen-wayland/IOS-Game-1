using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using Engine = Meridian.Core.Engine;

namespace Meridian.Game;

/// A scripted player for checking the match screen without a person (`--do=step;step;...`). Each step goes through what a person
/// would use: taps on map tiles, presses of the buttons by their names (the ids of the web page), and keys. One step a frame.
///   select:unit|city|none   open:<panel>   close   press:<id>   tap:x,y   quick:x,y   key:Enter|ShiftEnter|Esc|N|R|F
///   found (the settler founds a city)   move (the first unit that can, to a tile in reach)   attack (the first unit with a target: tap, then confirm)
///   aim (as attack, but stops at the preview)   spot (tap the first highlighted spot: quarter placement, spell target)
///   click:x,y   rclick:x,y   hover:x,y (real pointer events, in window units)
///   list:<prefix> (names of the controls that start with it; faded or disabled ones are marked)   scroll:N (the open panel, to N units down)
///   end   endany   wait (for the person's turn)   frames:N   shot:/abs/path.png   say (prints where the match stands)
///   turns:N (end N turns, giving any orders the turn needs through `endany`)
///   unitrow:0|1 (select a unit on an even or odd row)   nbr:k[,corner,fraction] (real click on the selected unit's k-th neighbour)
///   pick (every tile is picked at its centre and corners)   blob (the lit tiles are the rules' reach)   centre:x,y   zoom:F
///   clickspot (a real click on the last highlighted spot)   lay:x,y (rivers and roads around a tile, to look at)   dump:/abs/state.json
public partial class TestDriver : Node
{
    readonly Main main; readonly MatchScreen screen; readonly Queue<string> steps;
    int idle; bool waitTurn;
    public bool Done => steps.Count == 0 && idle <= 0 && !waitTurn;
    State s => screen.State;

    public TestDriver(Main main, MatchScreen screen, string script)
    {
        this.main = main; this.screen = screen;
        steps = new Queue<string>(script.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }
#pragma warning disable CS8618
    public TestDriver() { steps = new(); }
#pragma warning restore CS8618

    public override void _Process(double delta)
    {
        if (idle > 0) { idle--; return; }
        if (waitTurn) { if (screen.Alive && !screen.MyTurn) return; waitTurn = false; idle = 2; return; }
        if (steps.Count == 0) return;
        string step = steps.Dequeue();
        int colon = step.IndexOf(':');
        string cmd = colon < 0 ? step : step[..colon], arg = colon < 0 ? "" : step[(colon + 1)..];
        string result = "";
        int me = screen.Map.Player;
        try
        {
            switch (cmd)
            {
                case "select": screen.SelectFirst(arg); result = Sel(); break;
                case "open": screen.Open(arg); result = $"panel {screen.OpenPanel ?? "none"}"; break;
                case "close": screen.Open("none"); break;
                case "press": result = screen.PressId(arg) ? "pressed" : "NOT FOUND"; break;
                case "tap": case "quick": { var q = arg.Split(','); screen.onTap(int.Parse(q[0]), int.Parse(q[1]), cmd == "quick"); result = Sel(); break; }
                case "key":
                    result = screen.PressKey(arg switch { "Enter" or "ShiftEnter" => Key.Enter, "Esc" => Key.Escape, "N" => Key.N, "R" => Key.R, "F" => Key.F, _ => Key.None }, arg == "ShiftEnter") ? "used" : "ignored";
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
                    Click(screen.Map.GetGlobalTransformWithCanvas() * at);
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
                    Click(screen.Map.GetGlobalTransformWithCanvas() * at);
                    bool ok = hit == (tx, ty) && (!lit || (u.x == tx && u.y == ty));
                    result = $"{(ok ? "OK" : "WRONG")}: from {fx},{fy} neighbour {q[0]} is {tx},{ty} ({(lit ? "lit" : "not lit")}); point {at} is tile {hit}; unit now at {u.x},{u.y}";
                    break;
                }
                case "pick":
                {
                    // every tile, at its centre and most of the way to each corner, is the tile the map picks there; and the tiles drawn
                    // around a tile are the ones the rules call its neighbours
                    var map = screen.Map; int bad = 0, n = 0, badN = 0;
                    double z = map.View.cam.zoom;
                    for (int ty = 0; ty < s.h; ty++) for (int tx = 0; tx < s.w; tx++)
                    {
                        for (int c = -1; c < 6; c++) { n++; if (map.TileAt(TilePoint(tx, ty, c, 0.9)) != (tx, ty)) { bad++; if (bad < 5) result += $"[{tx},{ty} corner {c}] "; } }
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
                    result += $"{n - bad} of {n} points pick their tile; {badN} neighbour mismatches; zoom {z:F2}, camera {map.View.cam.x:F0},{map.View.cam.y:F0}";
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
                case "centre": { var q = arg.Split(','); screen.Map.CenterOn(int.Parse(q[0]), int.Parse(q[1])); break; }
                case "zoom": screen.Map.SetZoom(double.Parse(arg, System.Globalization.CultureInfo.InvariantCulture)); result = $"zoom {screen.Map.View.cam.zoom:F3}"; break;
                case "list":
                    result = string.Join(" ", screen.FindChildren(arg + "*", "", true, false).OfType<Control>().Select((c) => c.Name + (c.Modulate.A < 1 || (c is BaseButton b && b.Disabled) ? "(off)" : "")));
                    break;
                case "scroll":
                    foreach (var sc in screen.FindChildren("body", "ScrollContainer", true, false).OfType<ScrollContainer>()) sc.ScrollVertical = int.Parse(arg);
                    break;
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
                case "frames": idle = int.Parse(arg); break;
                case "shot": main.Snap(arg); break;
                case "say":
                    result = $"turn {s.turn}, current {s.current}, my turn {screen.MyTurn}, cities {s.cities.Count((c) => c.owner == me)}, units {s.units.Count((u) => u.owner == me)}, research {s.players[me].research ?? "none"}, "
                        + $"queue [{string.Join(" | ", s.cities.Where((c) => c.owner == me).Select((c) => $"{c.name}: {string.Join(",", c.queue.Select((q) => q.id))}"))}], {Sel()}, panel {screen.OpenPanel ?? "none"}, toast {screen.LastToast ?? "none"}, faults {screen.Faults}";
                    break;
                default: result = "UNKNOWN STEP"; break;
            }
        }
        catch (Exception e) { result = $"EXCEPTION {e}"; }
        GD.Print($"do {step}{(result == "" ? "" : $" -> {result}")}");
        // a picture needs the frames after a change to be drawn first
        if (idle == 0) idle = steps.Count > 0 && steps.Peek().StartsWith("shot") ? 4 : 1;
    }
    /// Where on the map control a point of a tile is: its centre, or the fraction f of the way to corner c.
    Vector2 TilePoint(int tx, int ty, int c, double f)
    {
        var at = screen.Map.TileToScreen(tx, ty); double z = screen.Map.View.cam.zoom;
        if (c >= 0) at += new Vector2((float)(MapRender.HEX[c][0] * f * z), (float)(MapRender.HEX[c][1] * f * z * MapRender.TILT));
        return at;
    }
    void Click(Vector2 at)
    {
        var vp = GetViewport();
        vp.PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at });
        vp.PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = at, GlobalPosition = at, ButtonMask = MouseButtonMask.Left });
        vp.PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = at, GlobalPosition = at });
    }
    string Sel() => screen.Selected == null ? "nothing selected" : $"selected {screen.Selected.kind} {screen.Selected.id}";
}
