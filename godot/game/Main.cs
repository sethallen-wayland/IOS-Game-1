using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Meridian.Core;
using Engine = Meridian.Core.Engine;

namespace Meridian.Game;

/// Entry point. For now there are no menus: it starts a match, and when one ends shows the result and offers another.
/// It is the match screen's host (IMatchHost) in the simplest way: nothing is stored between runs.
///
/// Testing arguments (after `--`):
///   --seed=N --size=duel|small|standard|large --player=K --turnlimit (end at the map size's turn limit, not 1,000)
///   --turns=N        the opening is played by the computer for every seat, then seat K becomes the person's
///   --window=WxH --zoom=F --center=x,y --reveal --lens=yields|noborders|noresources --tutorial (show the first-match hints)
///   --select=unit|city        select the person's first unit or city
///   --open=city|tech|spells|realm|notes|key|menu|news     open a panel
///   --input=click:x,y;drag:x,y,dx,dy;wheel:x,y,n;move:x,y   pointer events in window units, as a mouse would send them
///   --do=step;step;...   a scripted player, one step at a time through the same handlers as the buttons (see TestDriver.cs)
///   --autoplay       the person's seat is played by the computer through the screen's act(), until the match is over
///   --fast           the computer players get more time per frame and do not pause (for unattended runs)
///   --shot=/abs/path.png [--frames=N]   save a picture and quit: N frames after the start, or after --do / --autoplay have finished
///   --map=2d|3d      which map to show (3d unless told)
///   --dump=/abs/state.json   --maponly [--demo]   the bare map as before (with every highlight lit, for --demo)
public partial class Main : Node, IMatchHost
{
    MatchScreen? screen;
    IMapView map = null!;
    MapView? bare;
    bool map3d = true;
    State state = null!;
    Control? resultOverlay;
    readonly Dictionary<string, string> args = new();
    string? shot;
    int frames, shotAt = 12, doneAt = -1;
    string? testInput;
    bool demo, mapOnly, autoplay, fast, finished;
    string size = "small";
    int player;
    TestDriver? driver;

    // ---- IMatchHost: the least that works until the menus and saves exist ----
    public int Tutorial { get; set; }
    public bool Sound { get; private set; } = true;
    public bool Fast => fast;
    public int Saves { get; private set; }
    public void SaveProfile() { }
    public void SaveMatch(State s) => Saves++;
    public void SetSound(bool on) => Sound = on;
    public bool Map3D => map3d;
    public void SetMap3D(bool on) => map3d = on;
    public void Exit(bool abandon)
    {
        GD.Print($"exit (abandon {abandon})");
        NewMatch((long)(Time.GetUnixTimeFromSystem() * 1000) % 2147483647, 0);
    }
    public void Finished(State s)
    {
        finished = true;
        GD.Print($"finished: turn {s.turn}, winner {(s.winner == null ? "none" : s.players[s.winner.Value].race)}, victory {s.victory ?? "none"}, person alive {s.players[player].alive}, faults {screen?.Faults}");
        ShowResult(s);
    }

    public override void _Ready()
    {
        foreach (string a in OS.GetCmdlineUserArgs())
        {
            if (!a.StartsWith("--")) continue;
            int eq = a.IndexOf('=');
            if (eq < 0) args[a[2..]] = ""; else args[a[2..eq]] = a[(eq + 1)..];
        }
        long seed = args.TryGetValue("seed", out var sv) && long.TryParse(sv, out long sn) ? sn : (long)(Time.GetUnixTimeFromSystem() * 1000) % 2147483647;
        size = args.TryGetValue("size", out var zv) && Engine.MAP_SIZES.ContainsKey(zv) ? zv : "small";
        int turns = args.TryGetValue("turns", out var tv) && int.TryParse(tv, out int tn) ? tn : 0;
        player = args.TryGetValue("player", out var pv) && int.TryParse(pv, out int pn) ? pn : 0;
        shot = args.GetValueOrDefault("shot");
        map3d = args.GetValueOrDefault("map", "3d") != "2d";
        demo = args.ContainsKey("demo"); mapOnly = demo || args.ContainsKey("maponly");
        autoplay = args.ContainsKey("autoplay"); fast = args.ContainsKey("fast");
        testInput = args.GetValueOrDefault("input");
        Tutorial = args.ContainsKey("tutorial") ? 0 : turns > 0 || autoplay || args.ContainsKey("do") ? MatchScreen.TUTORIAL_DONE : 0;
        if (args.TryGetValue("frames", out var fv) && int.TryParse(fv, out int fn)) shotAt = Math.Max(3, fn);
        if (args.TryGetValue("window", out var wv))
        {
            var q = wv.Split('x');
            if (q.Length == 2 && int.TryParse(q[0], out int ww) && int.TryParse(q[1], out int wh)) GetWindow().Size = new Vector2I(ww, wh);
        }
        NewMatch(seed, turns);
        if (args.TryGetValue("dump", out var dump)) System.IO.File.WriteAllText(dump, Meridian.Core.Json.Text(state));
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
            screen?.refresh();
        }
        if (demo) Demo(player);
        if (screen != null)
        {
            if (args.TryGetValue("select", out var sk)) screen.SelectFirst(sk);
            if (args.TryGetValue("open", out var op)) foreach (string o in op.Split(',')) screen.Open(o);
            if (args.TryGetValue("do", out var script)) { driver = new TestDriver(this, screen, script); AddChild(driver); }
        }
    }

    /// Starts a match (throwing away the one on screen). `turns` > 0: the computer plays every seat for that many turns first.
    void NewMatch(long seed, int turns)
    {
        if (screen != null) { RemoveChild(screen); screen.QueueFree(); screen = null; }
        if (resultOverlay != null) { RemoveChild(resultOverlay); resultOverlay.QueueFree(); resultOverlay = null; }
        finished = false;
        var races = Engine.RACES.Keys.Take(Engine.MAP_SIZES[size].players).ToList();
        if (args.TryGetValue("race", out var race) && Engine.RACES.ContainsKey(race)) { races.Remove(race); races.Insert(0, race); races = races.Take(Engine.MAP_SIZES[size].players).ToList(); }
        var config = new GameConfig { seed = seed, size = size, players = races.Select((r, k) => new PlayerConfig { race = r, ai = true, difficulty = "normal" }).ToList() };
        Ai.resetAiMemo();
        state = Engine.createGame(config);
        // as the web version does for a match in play: no early end at the map size's turn limit
        if (!args.ContainsKey("turnlimit")) state.endless = true;
        // play the opening with every player run by the computer
        for (int guard = 0; turns > 0 && state.turn <= turns && !state.over && guard < 4_000_000; guard++)
        {
            try { Engine.applyAction(state, Ai.aiNextAction(state)); }
            catch (GameError) { Engine.applyAction(state, new Act { type = "endTurn" }); }
        }
        player = Math.Clamp(player, 0, state.players.Count - 1);
        GD.Print($"Meridian: seed {seed}, {size}, turn {state.turn}, viewer {player} ({state.players[player].race})");
        if (mapOnly)
        {
            map = map3d ? new Map3D.Map3DView() : new MapView();
            map.Node.Name = "Map"; map.Fast = fast;
            AddChild(map.Node);
            map.Reveal = args.ContainsKey("reveal");
            map.SetState(state, player);
            var m0 = map;
            map.TileClicked += (x, y) => { GD.Print($"clicked {x},{y}"); m0.View.selected = Engine.idx(state, x, y); map.Repaint(); };
            return;
        }
        state.players[player].ai = false;
        screen = new MatchScreen(state, this, player) { Name = "Match", Autoplay = autoplay };
        if (fast) screen.AiBudgetMs = 60;
        AddChild(screen);
        map = screen.Map;
        map.Reveal = args.ContainsKey("reveal");
    }

    /// The result of a match, simply: who won and why, the table of Fame, and a way to play again (main.ts `result`, without the profile).
    void ShowResult(State s)
    {
        var me = s.players[player];
        bool won = me.alive && s.winner == player;
        double myFame = Engine.fame(s, player);
        var b = Engine.fameBreakdown(s, player);
        var rivals = s.players.Where((p) => p.alive && p.id != player).ToList();
        string? top = s.winner != null && s.winner != player ? Engine.RACES[s.players[s.winner.Value].race].name : null;
        string why = s.victory != null && T.result.how.TryGetValue(s.victory, out var how) && (won || top != null) ? (won ? how.mine : how.theirs(top!))
            : won ? (rivals.Count > 0 ? T.result.won : T.result.conquest) : !me.alive ? T.result.fell : top != null ? T.result.outscored(top) : "";

        var dim = new ColorRect { Name = "result", Color = new Color(4 / 255f, 8 / 255f, 9 / 255f, 0.78f), MouseFilter = Control.MouseFilterEnum.Stop, Theme = Ui.MakeTheme() };
        dim.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var centre = new CenterContainer();
        centre.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        dim.AddChild(centre);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(Ui.Px(520), 0) };
        panel.AddThemeStyleboxOverride("panel", Ui.Box(Ui.PanelBg, Ui.Trim, 14, 1, 22, 12));
        centre.AddChild(panel);
        var col = Ui.Col(6);
        panel.AddChild(col);
        Label mid(string text, double px, Color color, int weight = 400, bool serif = false) { var l = Ui.Text(text, px, color, weight, serif); l.HorizontalAlignment = HorizontalAlignment.Center; return l; }
        col.AddChild(Ui.Named(mid(won ? T.result.victory : T.result.defeat, 40, won ? Ui.Good : Ui.Accent, 700, true), "result-title"));
        if (why != "") col.AddChild(mid(why, 15, Ui.Ink2, 400, true));
        if (s.victory != null)
        {
            col.AddChild(Ui.Named(mid(T.result.onTurn(T.result.kind[s.victory], Math.Min(s.turn, s.endless ? 1000 : s.maxTurns)), 15, Ui.Ink, 700), "result-kind"));
            col.AddChild(Ui.Named(mid(T.result.explain[s.victory], 13.5, Ui.Ink2), "result-explain"));
        }
        PanelContainer card(IEnumerable<Control> rows)
        {
            var c = new PanelContainer();
            c.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Card, Ui.Line, 12, 1, 14, 6));
            var v = Ui.Col(0);
            var list = rows.ToList();
            for (int k = 0; k < list.Count; k++) { v.AddChild(Ui.Margin(list[k], 0, 5, 0, 5)); if (k < list.Count - 1) v.AddChild(Ui.Rule()); }
            c.AddChild(v);
            return c;
        }
        Control line(string label, double v, bool total = false) => Ui.Row(8, Ui.Text(label, total ? 18 : 15, Ui.Ink, total ? 700 : 400, total), Ui.Text(Js.Str(v), total ? 18 : 15, Ui.Ink, 700, total, false));
        col.AddChild(Ui.Margin(card(Js.Sorted(s.players, (a, c) => Engine.fame(s, c.id) - Engine.fame(s, a.id)).Select((p) => (Control)Ui.Row(8, new Dot(Ui.C(Engine.RACES[p.race].color)),
            Ui.Text($"{Engine.RACES[p.race].name}{(p.id == player ? T.result.you : "")}{(p.alive ? "" : T.result.fallen)}", 15, Ui.Ink, p.id == player ? 700 : 400), Ui.Text(Js.Str(Engine.fame(s, p.id)), 15, Ui.Ink, 700, false, false)))), 0, 8));
        var lines = new List<Control> { line(T.result.population, b.population), line(T.result.techs, b.techs), line(T.result.quarters, b.quarters), line(T.result.buildings, b.buildings), line(T.result.conquest2, b.conquest), line(T.result.awards, b.awards) };
        if (b.wonders != 0) lines.Add(line(T.result.wonders, b.wonders));
        if (b.allies != 0) lines.Add(line(T.result.allies, b.allies));
        if (b.policies != 0) lines.Add(line(T.result.policies, b.policies));
        if (b.shadow != 0) lines.Add(line(T.result.shadow, b.shadow));
        lines.Add(line(T.result.total, myFame, true));
        col.AddChild(Ui.Margin(card(lines), 0, 6));
        var again = Ui.Btn(T.result.again, "wide-primary", () => NewMatch((long)(Time.GetUnixTimeFromSystem() * 1000) % 2147483647, 0), "again");
        col.AddChild(Ui.Margin(again, 0, 8));
        resultOverlay = dim;
        AddChild(dim);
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

    /// Sends pointer events to the window as a mouse would, to check the screen without a person at it.
    void TestInput(string script)
    {
        foreach (string step in script.Split(';'))
        {
            var q = step.Split(':');
            var n = q.Length > 1 ? q[1].Split(',').Select((v) => float.Parse(v, CultureInfo.InvariantCulture)).ToArray() : Array.Empty<float>();
            var at = n.Length >= 2 ? new Vector2(n[0], n[1]) : Vector2.Zero;
            void button(MouseButton b, bool down, Vector2 p) => GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = b, Pressed = down, Position = p, GlobalPosition = p, ButtonMask = down && b == MouseButton.Left ? MouseButtonMask.Left : 0 });
            if (q[0] == "click") { GD.Print($"click at {at}: tile {map.TileAt(at)}"); button(MouseButton.Left, true, at); button(MouseButton.Left, false, at); }
            else if (q[0] == "rclick") { button(MouseButton.Right, true, at); button(MouseButton.Right, false, at); }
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
        if (screen != null) GD.Print($"after input: selected {screen.Selected?.kind} {screen.Selected?.id}, panel {screen.OpenPanel ?? "none"}, toast {screen.LastToast ?? "none"}");
    }

    /// Saves what the window shows.
    public Error Snap(string path)
    {
        var img = GetViewport().GetTexture()?.GetImage();
        var err = img != null && !img.IsEmpty() ? img.SavePng(path) : Error.Unavailable;
        GD.Print($"shot {path}: {img?.GetWidth()}x{img?.GetHeight()} {err}; {map.Stats}; faults {screen?.Faults ?? 0}");
        return err;
    }

    int lastTurnShown;
    public override void _Process(double delta)
    {
        frames++;
        if (screen != null) map = screen.Map;
        if (autoplay && !finished && state.turn >= lastTurnShown + 25) { lastTurnShown = state.turn; GD.Print($"  turn {state.turn}: fame {string.Join(", ", state.players.Select((p) => $"{p.race} {Js.Str(Engine.fame(state, p.id))}{(p.alive ? "" : "x")}"))}; {Time.GetTicksMsec() / 1000.0:F0}s"); }
        if (demo && shot != null && frames == shotAt - 6)
        {
            var u = state.units.FirstOrDefault((q) => q.owner == map.Player);
            if (u != null) { map.AddEffect(Engine.idx(state, u.x, u.y), "-24", "#b3261e", -250); map.AddEffect(Engine.idx(state, u.x + 1, u.y), "+10", "#7ddc6a", -100); }
        }
        if (frames == 4 && testInput != null) TestInput(testInput);
        // when to take the picture: after the script or the unattended match is over, else a few frames in
        bool waiting = (driver != null && !driver.Done) || (autoplay && !finished);
        if (waiting) return;
        if (doneAt < 0) doneAt = frames;
        if (shot == null) { if ((driver != null || autoplay) && frames >= doneAt + 3) { GD.Print($"done; faults {screen?.Faults ?? 0}"); GetTree().Quit(); } return; }
        if (frames < doneAt + shotAt) { if (mapOnly && testInput == null) map.Repaint(); return; }
        Snap(shot);
        GetTree().Quit();
    }
}
