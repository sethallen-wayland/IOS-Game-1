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
///   end   endany   wait (for the person's turn)   frames:N   shot:/abs/path.png   say (prints where the match stands)
///   turns:N (end N turns, giving any orders the turn needs through `endany`)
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
    string Sel() => screen.Selected == null ? "nothing selected" : $"selected {screen.Selected.kind} {screen.Selected.id}";
}
