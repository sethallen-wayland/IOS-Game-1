using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Meridian.Core;
using Engine = Meridian.Core.Engine;

namespace Meridian.Game;

/// Entry point and the application shell's backbone: owns the profile and the storage, shows the menus (Shell) or a match
/// (MatchScreen, whose host it is), keeps the match saved, and looks after the window.
///
/// Arguments (after `--`):
///   --userdir=/abs/dir   keep the profile and the saved match there instead of user://      --fresh   start from an empty profile
///   --unlocked           every race open (as the project setting meridian/unlock_all)
///   --screen=title|new|store|settings|result   open on that page (result: of a short made-up match; --victory=KIND --lost)
///   --screen=icons [--race=ID]                 every picture the interface draws, under its name, in that race's theme; prints the text contrast of every theme and mood
///   --newseed=N          new matches begun from the menu use this seed
/// Testing arguments that skip the menu and go straight to a match, as before the menus existed (nothing is stored unless --userdir is given):
///   --seed=N --size=duel|small|standard|large --player=K --turnlimit (end at the map size's turn limit, not 1,000)
///   --turns=N        the opening is played by the computer for every seat, then seat K becomes the person's
///   --window=WxH --zoom=F --center=x,y --reveal --lens=yields|noborders|noresources --tutorial (show the first-match hints)
///   --select=unit|city        select the person's first unit or city
///   --open=city|tech|spells|spelltree|dread|realm|notes|key|menu|news     open a panel
///   --deep=closed|early|mid|late   show a made-up state of the spell tree, opinions and dread instead of the match's own (for pictures)
///   --input=click:x,y;drag:x,y,dx,dy;wheel:x,y,n;move:x,y   pointer events in window units, as a mouse would send them
///   --do=step;step;...   a scripted player, one step at a time through the same handlers as the buttons (see TestDriver.cs);
///                        on its own (or with --screen / --userdir / --fresh) the script starts at the menu
///   --autoplay       the person's seat is played by the computer through the screen's act(), until the match is over
///   --fast           the computer players get more time per frame and do not pause (for unattended runs)
///   --shot=/abs/path.png [--frames=N]   save a picture and quit: N frames after the start, or after --do / --autoplay have finished
///   --map=2d|3d      which map to show (3d unless told)
///   --mood=bright|grim|dusk|blighted   the look of the 3D world (as the setting "World mood")   --textures=on   the texture set (off in the game for now: the same models in flat colours)   --models=old   the old models
///   --music=on       play the music (off in the game for now)
///   --sizes=old      the old model sizes on the map (before MapScale), for comparing pictures
///   --gfx=low|medium|high|auto   graphics quality (straight-to-a-match runs use high unless told)   --scale=F   the 3D picture's share of the resolution
///   --adapter=NAME   pretend the graphics adapter is called this (for Auto)   --f3   show the diagnostics overlay   --rest   let the game rest when idle, as outside tests
///   --uiscale=80|90|100|115|130|150 --textsize=normal|large|larger --colours=standard|safe --moments=full|brief|off   the access settings (Access.cs)
///   --dump=/abs/state.json   --maponly [--demo]   the bare map as before (with every highlight lit, for --demo)
public partial class Main : Node, IMatchHost
{
    /// The app icon: the title page's compass on the page's dark ground (the same drawing as icon.svg).
    public const string IconSvg = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"-64 -64 128 128\" width=\"128\" height=\"128\"><rect x=\"-64\" y=\"-64\" width=\"128\" height=\"128\" rx=\"24\" fill=\"#1b2627\"/><circle r=\"52\" fill=\"#141d1e\"/><circle r=\"52\" fill=\"none\" stroke=\"#e8bd58\" stroke-width=\"3\"/><circle r=\"42\" fill=\"none\" stroke=\"#e8bd58\" stroke-width=\"1.5\" stroke-dasharray=\"2.5 5\"/><path d=\"M0-49 10 0 0 49-10 0Z\" fill=\"#b23a3a\" stroke=\"#e8bd58\" stroke-width=\"2\"/><path d=\"M-49 0 0-10 49 0 0 10Z\" fill=\"#f2ead6\" stroke=\"#e8bd58\" stroke-width=\"2\"/><path d=\"M0-49 0 49\" stroke=\"#e8bd58\" stroke-width=\"1.2\"/><circle r=\"5\" fill=\"#e8bd58\"/></svg>";

    MatchScreen? screen;
    /// The match on screen, if one is.
    public MatchScreen? Match => screen;
    public Shell Shell { get; private set; } = null!;
    public Perf Perf { get; private set; } = null!;
    IKeyValue kv = new MemoryStorage();
    public IKeyValue Storage => kv;
    Profile profile => Shell.profile;
    IMapView? map;
    State state = null!;
    readonly Dictionary<string, string> args = new();
    string? shot;
    int frames, shotAt = 12, doneAt = -1;
    string? testInput;
    bool demo, mapOnly, autoplay, fast, finished, direct, quitting;
    string size = "small", world = "continent";
    int player;
    TestDriver? driver;
    public bool MatchFinished => finished;

    // ---- IMatchHost ----
    public int Tutorial { get => profile.tutorial; set => profile.tutorial = value; }
    public bool Sound => profile.settings.sound;
    public bool Fast => fast || profile.settings.fast;
    public int Saves { get; private set; }
    /// The longest the main thread has spent on one save of the match, in milliseconds (making the text; the file is written elsewhere).
    public double SlowestSaveMs { get; private set; }
    public double TotalSaveMs { get; private set; }
    public int TimedSaves { get; private set; }
    public void SaveProfile() => Profiles.saveProfile(kv, profile);
    public void SaveMatch(State s)
    {
        Saves++;
        // straight-to-a-match test runs keep nothing, so they do not pay for making the text every turn
        if (kv is MemoryStorage || s.over) return; // nor the map of a finished match, looked at from its result page
        double t0 = MapView.Now;
        Profiles.saveMatch(kv, s, later: true);
        double ms = MapView.Now - t0;
        SlowestSaveMs = Math.Max(SlowestSaveMs, ms); TotalSaveMs += ms; TimedSaves++;
    }
    public void SetSound(bool on) { profile.settings.sound = on; Sfx.SetSound(on); SaveProfile(); }
    public static void ApplyVolumes(ProfileSettings set) => Sfx.SetVolumes(set.volMaster / 100.0, set.volMusic / 100.0, set.volEffects / 100.0, set.volAmbience / 100.0);
    public bool Map3D => profile.settings.map3d;
    public void SetMap3D(bool on) { profile.settings.map3d = on; SaveProfile(); }
    public string MoodId => Mood.Cur.Id;
    /// Chooses the look of the world. The 3D map builds itself again in place (Mood.Changed); the menus take the mood's tint at once,
    /// and a match on screen gets a new screen on the same match, where the camera was, since its bars and panels were built in the old tint.
    public void SetMood(string id)
    {
        id = (Mood.Find(id) ?? Mood.Bright).Id;
        profile.settings.mood = id; SaveProfile();
        if (Mood.Cur.Id == id) return;
        Mood.Use(id);
        Shell.Restyle();
        if (screen != null && screen.Alive && !quitting) CallDeferred(nameof(Remount));
    }
    public bool Textures => Mood.TexturesOn;
    /// Turns the textures and textured models on or off, in whichever mood; rebuilt as for a new mood.
    public void SetTextures(bool on)
    {
        profile.settings.textures = on; SaveProfile();
        if (Mood.TexturesOn == on) return;
        Mood.UseTextures(on);
        Shell.Restyle();
        if (screen != null && screen.Alive && !quitting) CallDeferred(nameof(Remount));
    }
    void Remount()
    {
        var old = screen;
        if (old == null || !old.Alive || state == null) return;
        var cam = old.Map.View.cam; double cx = cam.x, cy = cam.y, cz = cam.zoom; bool reveal = old.Map.Reveal, auto = old.Autoplay;
        old.SaveNow(); old.Retire();
        RemoveMatch();
        screen = new MatchScreen(state, this, player) { Name = "Match", Autoplay = auto };
        if (fast) screen.AiBudgetMs = 60;
        AddChild(screen); MoveChild(screen, 0);
        map = screen.Map; map.Reveal = reveal;
        map.View.cam.x = cx; map.View.cam.y = cy; map.SetZoom(cz);
        GD.Print($"Meridian: world mood {Mood.Cur.Id}; the match screen was built again");
    }
    public void Exit(bool abandon)
    {
        GD.Print($"exit (abandon {abandon})");
        if (abandon) Profiles.clearMatch(kv); else if (kv is MemoryStorage && state != null && !state.over) Profiles.saveMatch(kv, state);
        RemoveMatch();
        Shell.Visible = true;
        Shell.home();
    }
    public void Finished(State s)
    {
        finished = true;
        GD.Print($"finished: turn {s.turn}, winner {(s.winner == null ? "none" : s.players[s.winner.Value].race)}, victory {s.victory ?? "none"}, person alive {s.players[player].alive}, faults {screen?.Faults}");
        RemoveMatch();
        Shell.Visible = true;
        Shell.result(s, player);
    }

    /// The result page's "View the map": the finished match again, the whole map shown and nothing to order (MatchScreen.ViewOnly).
    public void ViewEnded(State s)
    {
        RemoveMatch();
        state = s; finished = true;
        screen = new MatchScreen(s, this, player) { Name = "Match", ViewOnly = true };
        AddChild(screen); MoveChild(screen, 0);
        map = screen.Map; map.Reveal = true;
        Shell.Visible = false;
    }
    public void BackToResult(State s)
    {
        RemoveMatch();
        Shell.Visible = true;
        Shell.result(s, player, record: false);
    }

    public override void _Ready()
    {
        foreach (string a in OS.GetCmdlineUserArgs())
        {
            if (!a.StartsWith("--")) continue;
            int eq = a.IndexOf('=');
            if (eq < 0) args[a[2..]] = ""; else args[a[2..eq]] = a[(eq + 1)..];
        }
        GetTree().AutoAcceptQuit = false; // closing the window saves first (see _Notification)
        // on a phone or tablet the screen is small and dense: lay the interface out on the smallest window it is made for
        // (960×540), so that it is stretched to a readable size rather than drawn at a desktop's
        if (OS.HasFeature("mobile") || args.ContainsKey("handheld")) GetTree().Root.ContentScaleSize = new Vector2I(960, 540);
        try { var icon = new Image(); if (icon.LoadSvgFromString(IconSvg, 2) == Error.Ok) DisplayServer.SetIcon(icon); } catch { /* the window keeps the engine's icon */ }
        Profiles.UNLOCK_ALL = args.ContainsKey("unlocked") || OS.GetCmdlineArgs().Contains("--unlocked") || ProjectSettings.GetSetting("meridian/unlock_all", false).AsBool();

        long seed = args.TryGetValue("seed", out var sv) && long.TryParse(sv, out long sn) ? sn : (long)(Time.GetUnixTimeFromSystem() * 1000) % 2147483647;
        size = args.TryGetValue("size", out var zv) && Engine.MAP_SIZES.ContainsKey(zv) ? zv : "small";
        world = args.TryGetValue("world", out var worldArg) && worldArg is "islands" or "truestart" ? worldArg : "continent";
        int turns = args.TryGetValue("turns", out var tv) && int.TryParse(tv, out int tn) ? tn : 0;
        player = args.TryGetValue("player", out var pv) && int.TryParse(pv, out int pn) ? pn : 0;
        shot = args.GetValueOrDefault("shot");
        demo = args.ContainsKey("demo"); mapOnly = demo || args.ContainsKey("maponly");
        autoplay = args.ContainsKey("autoplay"); fast = args.ContainsKey("fast");
        testInput = args.GetValueOrDefault("input");
        DeepModels.Sample = args.GetValueOrDefault("deep");
        if (args.TryGetValue("frames", out var fv) && int.TryParse(fv, out int fn)) shotAt = Math.Max(3, fn);

        // straight to a match, as the test arguments always have; otherwise the menus
        bool menuAsked = args.ContainsKey("screen") || args.ContainsKey("userdir") || args.ContainsKey("fresh");
        direct = new[] { "seed", "size", "turns", "player", "autoplay", "maponly", "demo", "select", "open", "input", "dump", "race", "turnlimit" }.Any(args.ContainsKey) || (args.ContainsKey("do") && !menuAsked);
        if (args.ContainsKey("screen")) direct = false;

        // where things are kept: the user folder, a folder a test names, or (for runs that must leave nothing behind) memory
        bool testRun = direct || args.ContainsKey("screen") || args.ContainsKey("do") || shot != null;
        if (args.TryGetValue("userdir", out var ud) && ud != "") kv = new FileStorage(ud);
        else if (!testRun || args.ContainsKey("fresh")) kv = new FileStorage(ProjectSettings.GlobalizePath("user://"));
        if (args.ContainsKey("fresh")) { kv.Remove(Profiles.PROFILE_KEY); kv.Remove(Profiles.MATCH_KEY); }
        var loaded = Profiles.loadProfile(kv);
        if (args.TryGetValue("mood", out var moodArg) && Mood.Find(moodArg) != null) loaded.settings.mood = moodArg;
        if (args.TryGetValue("models", out var modArg)) Mood.ModelsOn = modArg != "old";
        // the textures are off in the game for now (the setting is hidden, whatever a saved profile says); --textures=on for pictures
        Mood.TexturesOn = args.TryGetValue("textures", out var texArg) && texArg == "on";
        if (args.TryGetValue("sizes", out var sizeArg)) Meridian.Game.Map3D.MapScale.On = sizeArg != "old";
        Mood.Use(loaded.settings.mood);
        // access (Access.cs): --uiscale=130 --textsize=large --colours=safe --moments=brief for pictures and tests, then the settings in force
        if (args.TryGetValue("uiscale", out var usv) && int.TryParse(usv, out int usn)) loaded.settings.uiScale = usn;
        if (args.TryGetValue("textsize", out var tsv)) loaded.settings.textSize = tsv;
        if (args.TryGetValue("colours", out var cov)) loaded.settings.colours = cov;
        if (args.TryGetValue("moments", out var mov)) loaded.settings.moments = mov;
        Access.Apply(loaded.settings, GetWindow());
        if (args.TryGetValue("map", out var mv)) loaded.settings.map3d = mv != "2d";
        else if (direct) loaded.settings.map3d = true;
        if (direct) loaded.tutorial = args.ContainsKey("tutorial") ? 0 : turns > 0 || autoplay || args.ContainsKey("do") ? MatchScreen.TUTORIAL_DONE : 0;
        else if (args.ContainsKey("tutorial")) loaded.tutorial = 0;

        // the first use of the JSON reader and writer costs a tenth of a second: pay it now, off the main thread, not at the first save
        if (kv is not MemoryStorage) System.Threading.Tasks.Task.Run(() =>
        {
            try
            {
                // one of everything a match holds (no rules are run here: they are not made for two threads)
                var tiny = new State { tiles = { new Tile() }, units = { new Unit() }, cities = { new City() }, players = { new Player() }, log = { new LogEntry() }, wars = { new War() }, truces = { new Truce() }, offers = { new Offer() }, routes = { new Route() }, deals = new() { new Deal() } };
                Meridian.Core.Json.Parse<State>(Meridian.Core.Json.Text(tiny));
            }
            catch { /* only a warm-up */ }
        });
        if (args.TryGetValue("music", out var musicArg)) SoundScape.MusicOn = musicArg == "on";
        AddChild(new Sfx { Name = "Sfx" });
        Sfx.SetSound(loaded.settings.sound);
        ApplyVolumes(loaded.settings);
        AddChild(new SoundScape { Name = "SoundScape", Context = () => screen != null && screen.Alive ? Mood.Cur.Id : "menu" });
        Shell = new Shell(this, kv, loaded) { Visible = false };
        if (args.TryGetValue("newseed", out var ns) && long.TryParse(ns, out long nsv)) Shell.FixedSeed = nsv;
        AddChild(Shell);
        // graphics: the level of the settings (test runs that go straight to a match keep the full picture unless told), the overlay, resting
        Perf = new Perf(this) { RestAllowed = !testRun || args.ContainsKey("rest"), AdapterOverride = args.GetValueOrDefault("adapter") };
        if (args.TryGetValue("gfx", out var gv)) { if (Gfx.Parse(gv) is Quality gq) Perf.Forced = gq; else loaded.settings.gfx = "auto"; }
        else if (direct && !args.ContainsKey("adapter")) Perf.Forced = Quality.High;
        if (args.TryGetValue("scale", out var sc) && float.TryParse(sc, NumberStyles.Float, CultureInfo.InvariantCulture, out float scf)) Gfx.ScaleOverride = scf;
        if (args.ContainsKey("f3")) loaded.settings.showFps = true;
        AddChild(Perf);

        if (args.TryGetValue("window", out var wv))
        {
            var q = wv.Split('x');
            if (q.Length == 2 && int.TryParse(q[0], out int ww) && int.TryParse(q[1], out int wh)) GetWindow().Size = new Vector2I(ww, wh);
        }
        else if (!testRun) ApplyDisplay();
        GD.Print($"Meridian: storage {(kv is FileStorage fs ? fs.Dir : "in memory")}; {Sfx.Describe}{(Profiles.UNLOCK_ALL ? "; everything unlocked" : "")}");

        if (!direct)
        {
            Shell.Visible = true;
            switch (args.GetValueOrDefault("screen", "title"))
            {
                case "new": Shell.newGame(args.GetValueOrDefault("race")); break;
                case "store": Shell.civs(args.GetValueOrDefault("race")); break;
                case "settings": Shell.settings(); break;
                case "icons": GD.Print(Ui.ContrastAll()); GD.Print(Palette.ContrastReport()); Shell.iconSheet(args.GetValueOrDefault("race")); break;
                case "result": Shell.result(MadeUpResult(seed), 0); break;
                default: Shell.home(); break;
            }
            if (args.TryGetValue("do", out var menuScript)) { driver = new TestDriver(this, menuScript); AddChild(driver); }
            return;
        }

        NewMatch(seed, turns);
        if (args.TryGetValue("dump", out var dump)) System.IO.File.WriteAllText(dump, Meridian.Core.Json.Text(state));
        if (args.TryGetValue("zoom", out var zo) && double.TryParse(zo, NumberStyles.Float, CultureInfo.InvariantCulture, out double zf)) map!.SetZoom(zf);
        if (args.TryGetValue("center", out var cv))
        {
            var q = cv.Split(',');
            if (q.Length == 2 && int.TryParse(q[0], out int cx) && int.TryParse(q[1], out int cy)) map!.CenterOn(cx, cy);
        }
        if (args.TryGetValue("lens", out var lv))
        {
            foreach (string l in lv.Split(','))
            {
                if (l == "yields") map!.View.lens.yields = true;
                else if (l == "noborders") map!.View.lens.borders = false;
                else if (l == "noresources") map!.View.lens.resources = false;
            }
            screen?.refresh();
        }
        // --try=fog=0,glow=0: parts of the 3D picture on or off for a test picture (see Map3DView.Try)
        if (args.TryGetValue("try", out var tryArg) && map is Map3D.Map3DView tm)
            foreach (string t in tryArg.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                var q = t.Split('=');
                if (q.Length == 2 && float.TryParse(q[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float tv2)) tm.Try(q[0], tv2);
            }
        if (demo) Demo(player);
        if (screen != null)
        {
            if (args.TryGetValue("select", out var sk)) screen.SelectFirst(sk);
            if (args.TryGetValue("open", out var op)) foreach (string o in op.Split(',')) screen.Open(o);
            if (args.TryGetValue("do", out var script)) { driver = new TestDriver(this, script); AddChild(driver); }
        }
    }

    // ---------- the window ----------
    /// Makes the window what the settings say: full screen or a window of the chosen size, and V-Sync.
    public void ApplyDisplay()
    {
        try
        {
            var set = profile.settings;
            var w = GetWindow();
            var want = set.fullscreen ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
            bool wasFull = w.Mode is Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen;
            if (wasFull != set.fullscreen) w.Mode = want;
            if (!set.fullscreen && !args.ContainsKey("window"))
            {
                var q = set.window.Split('x');
                if (q.Length == 2 && int.TryParse(q[0], out int ww) && int.TryParse(q[1], out int wh) && ww >= 640 && wh >= 360 && w.Size != new Vector2I(ww, wh))
                {
                    w.Size = new Vector2I(ww, wh);
                    var area = DisplayServer.ScreenGetUsableRect(w.CurrentScreen);
                    if (area.Size.X > 0) w.Position = area.Position + (area.Size - w.Size) / 2;
                }
            }
            var vs = set.vsync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled;
            if (DisplayServer.WindowGetVsyncMode() != vs) DisplayServer.WindowSetVsyncMode(vs);
            Perf?.ApplyCap();
        }
        catch (Exception e) { GD.Print($"Meridian: display settings not applied ({e.Message})"); }
    }
    public void ToggleFullscreen()
    {
        profile.settings.fullscreen = !profile.settings.fullscreen;
        ApplyDisplay();
        SaveProfile();
        if (Shell.Visible && Shell.Screen == "settings") Shell.settings();
    }
    public override void _Input(InputEvent e)
    {
        if (e is not InputEventKey k || !k.Pressed || k.Echo) return;
        if (k.Keycode == Key.F11 || ((k.Keycode == Key.Enter || k.Keycode == Key.KpEnter) && k.AltPressed)) { ToggleFullscreen(); GetViewport().SetInputAsHandled(); }
    }
    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest) SaveAndQuit();
        // leaving the window is when a desktop game is most likely to be killed without warning
        else if (what == NotificationApplicationFocusOut || what == NotificationWMWindowFocusOut) SaveNow(true);
    }
    /// Writes the match in progress (and the profile) now; `later` leaves the file itself to the writer thread.
    public void SaveNow(bool later)
    {
        if (Shell == null || quitting) return;
        if (screen != null && screen.Alive && state != null && !state.over && kv is not MemoryStorage) { Profiles.saveMatch(kv, state, later); Saves++; }
    }
    /// Closing the window or choosing Quit: the match is saved, so there is nothing to ask.
    public void SaveAndQuit()
    {
        if (quitting) return;
        SaveNow(false);
        SaveProfile();
        quitting = true;
        kv.Flush();
        if (screen != null && state != null) GD.Print($"quit: saved turn {state.turn}, current {state.current}, hash {Meridian.Core.Json.Hash(Meridian.Core.Json.Canon(state))}");
        GetTree().Quit();
    }
    public override void _ExitTree() => kv.Flush();

    // ---------- matches ----------
    void RemoveMatch()
    {
        if (screen != null) { RemoveChild(screen); screen.QueueFree(); screen = null; }
        else if (map != null && map.Node.GetParent() == this) { RemoveChild(map.Node); map.Node.QueueFree(); }
        map = null;
    }
    /// Shows a match from the menus: a new one or the saved one. The person plays seat 0, as in the web version.
    public void Play(State s)
    {
        try
        {
            if (!s.over) s.endless = true; // matches saved before the turn limit went still run on
            // a save that reads as JSON but is not a match the rules can use is found out here, before it is on screen
            foreach (var p in s.players) Engine.fame(s, p.id);
            foreach (var u in s.units) Engine.unitDef(s, u);
            RemoveMatch();
            state = s; player = 0; finished = false;
            screen = new MatchScreen(s, this, 0) { Name = "Match", Autoplay = autoplay };
            if (fast) screen.AiBudgetMs = 60;
            AddChild(screen); MoveChild(screen, 0);
            map = screen.Map;
            map.Reveal = args.ContainsKey("reveal");
            Shell.Visible = false;
            Shell.Clear();
        }
        catch (Exception e)
        {
            GD.PrintErr($"Meridian: the saved match could not be opened and was discarded: {e.Message}");
            Profiles.clearMatch(kv);
            RemoveMatch();
            Shell.Visible = true;
            Shell.home();
        }
    }
    /// A short match played out by the computer and called finished, to look at the result page (`--screen=result`).
    State MadeUpResult(long seed)
    {
        Ai.resetAiMemo();
        var races = Engine.RACE_LIST.Take(Engine.MAP_SIZES[size].players).ToList();
        var s = Engine.createGame(new GameConfig { seed = seed, size = size, map = world, endless = true, players = races.Select((r) => new PlayerConfig { race = r, ai = true, difficulty = "normal" }).ToList() });
        int until = args.TryGetValue("turns", out var tv) && int.TryParse(tv, out int tn) ? tn : 40;
        for (int guard = 0; s.turn <= until && !s.over && guard < 4_000_000; guard++)
        {
            try { Engine.applyAction(s, Ai.aiNextAction(s)); }
            catch (GameError) { Engine.applyAction(s, new Act { type = "endTurn" }); }
        }
        s.players[0].ai = false;
        if (!s.over)
        {
            s.over = true;
            s.winner = args.ContainsKey("lost") ? 1 : 0;
            s.victory = args.TryGetValue("victory", out var vk) && T.result.kind.ContainsKey(vk) ? vk : "lore";
        }
        return s;
    }

    /// Starts a match (throwing away the one on screen). `turns` > 0: the computer plays every seat for that many turns first.
    void NewMatch(long seed, int turns)
    {
        RemoveMatch();
        finished = false;
        var races = Engine.RACES.Keys.Take(Engine.MAP_SIZES[size].players).ToList();
        if (args.TryGetValue("race", out var race) && Engine.RACES.ContainsKey(race)) { races.Remove(race); races.Insert(0, race); races = races.Take(Engine.MAP_SIZES[size].players).ToList(); }
        var config = new GameConfig { seed = seed, size = size, map = world, players = races.Select((r, k) => new PlayerConfig { race = r, ai = true, difficulty = "normal" }).ToList() };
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
            map = Map3D ? new Map3D.Map3DView() : new MapView();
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
        AddChild(screen); MoveChild(screen, 0);
        map = screen.Map;
        map.Reveal = args.ContainsKey("reveal");
    }

    /// Lights up every kind of highlight around the viewer's first unit, to check them by eye.
    void Demo(int player)
    {
        if (map == null) return;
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
        if (map == null) return;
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
        GD.Print($"shot {path}: {img?.GetWidth()}x{img?.GetHeight()} {err}; {map?.Stats ?? $"page {Shell.Screen}"}; faults {screen?.Faults ?? 0}");
        return err;
    }

    int lastTurnShown;
    public override void _Process(double delta)
    {
        frames++;
        if (screen != null) map = screen.Map;
        if (autoplay && !finished && state != null && state.turn >= lastTurnShown + 25) { lastTurnShown = state.turn; GD.Print($"  turn {state.turn}: fame {string.Join(", ", state.players.Select((p) => $"{p.race} {Js.Str(Engine.fame(state, p.id))}{(p.alive ? "" : "x")}"))}; {Time.GetTicksMsec() / 1000.0:F0}s"); }
        if (demo && shot != null && frames == shotAt - 6)
        {
            var u = map == null ? null : state.units.FirstOrDefault((q) => q.owner == map.Player);
            if (u != null && map != null) { map.AddEffect(Engine.idx(state, u.x, u.y), "-24", "#b3261e", -250); map.AddEffect(Engine.idx(state, u.x + 1, u.y), "+10", "#7ddc6a", -100); }
        }
        if (frames == 4 && testInput != null) TestInput(testInput);
        // when to take the picture: after the script or the unattended match is over, else a few frames in
        bool waiting = (driver != null && !driver.Done) || (autoplay && !finished);
        if (waiting) return;
        if (doneAt < 0) doneAt = frames;
        if (shot == null) { if ((driver != null || autoplay) && frames >= doneAt + 3) { GD.Print($"done; faults {screen?.Faults ?? 0}"); GetTree().Quit(); } return; }
        if (frames < doneAt + shotAt) { if (mapOnly && testInput == null) map?.Repaint(); return; }
        Snap(shot);
        GetTree().Quit();
    }
}
