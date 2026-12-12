using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Meridian.Core;
using Engine = Meridian.Core.Engine;

namespace Meridian.Game;

/// Entry point. For now: starts a match and shows its map full-window.
/// Testing arguments (after `--`): --seed=N --size=duel|small|standard|large --turns=N --reveal --zoom=F --center=x,y --shot=/abs/path.png
/// and --dump=/abs/state.json --player=K --lens=yields|noborders|noresources --demo (highlights and effects) --frames=N (shot after N frames, default 12)
/// --input=click:x,y;drag:x,y,dx,dy;wheel:x,y,n (pointer events sent to the map, in window pixels) --window=WxH.
public partial class Main : Node
{
    MapView map = null!;
    string? shot;
    int frames, shotAt = 12;
    string? testInput;
    bool demo;
    State state = null!;

    public override void _Ready()
    {
        var args = new Dictionary<string, string>();
        foreach (string a in OS.GetCmdlineUserArgs())
        {
            if (!a.StartsWith("--")) continue;
            int eq = a.IndexOf('=');
            if (eq < 0) args[a[2..]] = ""; else args[a[2..eq]] = a[(eq + 1)..];
        }
        long seed = args.TryGetValue("seed", out var sv) && long.TryParse(sv, out long sn) ? sn : (long)(Time.GetUnixTimeFromSystem() * 1000) % 2147483647;
        string size = args.TryGetValue("size", out var zv) && Engine.MAP_SIZES.ContainsKey(zv) ? zv : "small";
        int turns = args.TryGetValue("turns", out var tv) && int.TryParse(tv, out int tn) ? tn : 0;
        int player = args.TryGetValue("player", out var pv) && int.TryParse(pv, out int pn) ? pn : 0;
        shot = args.GetValueOrDefault("shot");
        demo = args.ContainsKey("demo");
        testInput = args.GetValueOrDefault("input");
        if (args.TryGetValue("frames", out var fv) && int.TryParse(fv, out int fn)) shotAt = Math.Max(3, fn);
        if (args.TryGetValue("window", out var wv))
        {
            var q = wv.Split('x');
            if (q.Length == 2 && int.TryParse(q[0], out int ww) && int.TryParse(q[1], out int wh)) GetWindow().Size = new Vector2I(ww, wh);
        }

        var races = Engine.RACES.Keys.Take(Engine.MAP_SIZES[size].players).ToList();
        var config = new GameConfig { seed = seed, size = size, players = races.Select((r, k) => new PlayerConfig { race = r, ai = turns > 0 || k > 0, difficulty = "normal" }).ToList() };
        Ai.resetAiMemo();
        state = Engine.createGame(config);
        // play the opening with every player run by the computer
        for (int guard = 0; turns > 0 && state.turn <= turns && !state.over && guard < 4_000_000; guard++)
        {
            try { Engine.applyAction(state, Ai.aiNextAction(state)); }
            catch (GameError) { Engine.applyAction(state, new Act { type = "endTurn" }); }
        }
        player = Math.Clamp(player, 0, state.players.Count - 1);
        if (args.TryGetValue("dump", out var dump)) System.IO.File.WriteAllText(dump, Meridian.Core.Json.Text(state));

        map = new MapView { Name = "Map" };
        AddChild(map);
        map.Reveal = args.ContainsKey("reveal");
        map.SetState(state, player);
        if (args.TryGetValue("zoom", out var zo) && double.TryParse(zo, NumberStyles.Float, CultureInfo.InvariantCulture, out double zf)) map.SetZoom(zf);
        if (args.TryGetValue("center", out var cv))
        {
            var q = cv.Split(',');
            if (q.Length == 2 && int.TryParse(q[0], out int cx) && int.TryParse(q[1], out int cy)) map.CenterOn(cx, cy);
        }
        if (args.TryGetValue("lens", out var lv))
        {
            foreach (string l in lv.Split(','))
            {
                if (l == "yields") map.View.lens.yields = true;
                else if (l == "noborders") map.View.lens.borders = false;
                else if (l == "noresources") map.View.lens.resources = false;
            }
        }
        if (demo) Demo(player);
        map.TileClicked += (x, y) => { GD.Print($"clicked {x},{y}"); map.View.selected = Engine.idx(state, x, y); map.Repaint(); };
        GD.Print($"Meridian: seed {seed}, {size}, turn {state.turn}, viewer {player} ({state.players[player].race})");
    }

    /// Lights up every kind of highlight around the viewer's first unit, to check them by eye.
    void Demo(int player)
    {
        var v = map.View;
        var u = state.units.FirstOrDefault((q) => q.owner == player && !Engine.isCivilian(q)) ?? state.units.FirstOrDefault((q) => q.owner == player);
        if (u == null) return;
        v.selected = Engine.idx(state, u.x, u.y);
        v.moves = Engine.reachable(state, u);
        v.worked = new HashSet<int> { Engine.idx(state, u.x - 2, u.y - 1), Engine.idx(state, u.x - 2, u.y) };
        v.spots = new Dictionary<int, double> { [Engine.idx(state, u.x + 2, u.y + 2)] = 2, [Engine.idx(state, u.x + 3, u.y + 2)] = 0 };
        foreach (var e in state.units) if (e.owner != player && Engine.dist(state, e.x, e.y, u.x, u.y) <= 6) v.unitTargets.Add(e.id);
        foreach (var c in state.cities) if (c.owner != player && Engine.dist(state, c.x, c.y, u.x, u.y) <= 8) v.cityTargets.Add(c.id);
        map.Repaint();
    }

    /// Sends pointer events to the map as the window would, to check the camera without a person at the mouse.
    void TestInput(string script)
    {
        map.TileHovered += (x, y) => GD.Print($"hover {x},{y}");
        foreach (string step in script.Split(';'))
        {
            var q = step.Split(':');
            var n = q.Length > 1 ? q[1].Split(',').Select((v) => float.Parse(v, CultureInfo.InvariantCulture)).ToArray() : Array.Empty<float>();
            var at = n.Length >= 2 ? new Vector2(n[0], n[1]) : Vector2.Zero;
            void button(MouseButton b, bool down, Vector2 p) => GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = b, Pressed = down, Position = p, GlobalPosition = p, ButtonMask = down && b == MouseButton.Left ? MouseButtonMask.Left : 0 });
            if (q[0] == "click") { GD.Print($"click at {at}: expect tile {map.TileAt(at)}"); button(MouseButton.Left, true, at); button(MouseButton.Left, false, at); }
            else if (q[0] == "wheel") { GD.Print($"wheel at {at}: tile {map.TileAt(at)}, zoom {map.View.cam.zoom:F3}"); for (int k = 0; k < Math.Abs((int)n[2]); k++) button(n[2] > 0 ? MouseButton.WheelUp : MouseButton.WheelDown, true, at); GD.Print($"  after: tile {map.TileAt(at)}, zoom {map.View.cam.zoom:F3}"); }
            else if (q[0] == "drag")
            {
                GD.Print($"drag from {at}: tile {map.TileAt(at)}");
                button(MouseButton.Left, true, at);
                var to = at;
                for (int k = 0; k < 10; k++) { var rel = new Vector2(n[2], n[3]) / 10; to += rel; GetViewport().PushInput(new InputEventMouseMotion { Position = to, GlobalPosition = to, Relative = rel, ButtonMask = MouseButtonMask.Left }); }
                button(MouseButton.Left, false, to);
                GD.Print($"  after: tile under the pointer {map.TileAt(to)}, camera {map.View.cam.x:F1},{map.View.cam.y:F1}");
            }
            else if (q[0] == "move") GetViewport().PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at });
        }
    }

    public override void _Process(double delta)
    {
        frames++;
        if (shot == null) return;
        if (demo && frames == shotAt - 6)
        {
            var u = state.units.FirstOrDefault((q) => q.owner == map.Player);
            if (u != null) { map.AddEffect(Engine.idx(state, u.x, u.y), "-24", "#b3261e", -250); map.AddEffect(Engine.idx(state, u.x + 1, u.y), "+10", "#7ddc6a", -100); }
        }
        if (frames == 4 && testInput != null) TestInput(testInput);
        if (frames < shotAt - 1 && testInput == null) map.Repaint(); // draw a few times so the time reported is not the first, slow one
        if (frames != shotAt) return;
        var img = GetViewport().GetTexture()?.GetImage();
        var err = img != null && !img.IsEmpty() ? img.SavePng(shot) : Error.Unavailable;
        GD.Print($"shot {shot}: {img?.GetWidth()}x{img?.GetHeight()} {err}; map drawn in {map.LastDrawMs:F1} ms, {map.LastDrawVertices} vertices in {map.LastFlushes} meshes ({map.LastFlushMs:F1} ms sending them)");
        GetTree().Quit();
    }
}
