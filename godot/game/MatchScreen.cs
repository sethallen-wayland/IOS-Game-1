// Port of src/ui/match.ts: everything the player does in a match. This file holds the match loop, what a tap on the map does,
// the bars and the sheet for the selected thing; the panels are in CityPanel.cs, TechPanel.cs, RealmPanel.cs and Panels.cs.
// Rules stay in Meridian.Core: the screen only asks (canDo and the query functions) and applies actions.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

/// What the match screen needs from whoever shows it (match.ts MatchHost; `profile` is spread into Tutorial, Sound and Fast).
public interface IMatchHost
{
    /// profile.tutorial: the step of the first-match hints the player is on; MatchScreen.TUTORIAL_DONE when they are over.
    int Tutorial { get; set; }
    /// profile.settings.sound
    bool Sound { get; }
    /// profile.settings.fast: shorter pauses while the computer players move.
    bool Fast { get; }
    void SaveProfile();
    void SaveMatch(State s);
    /// Called once when the match is over for the player (won, lost or eliminated).
    void Finished(State s);
    /// From the map of a finished match (MatchScreen.ViewOnly): back to its result page.
    void BackToResult(State s);
    /// Leave to the home screen; `abandon` discards the saved match.
    void Exit(bool abandon);
    void SetSound(bool on);
    /// profile.settings.map3d: the map as a 3D scene (else the flat painted one).
    bool Map3D { get; }
    void SetMap3D(bool on);
    /// profile.settings.mood: the look of the world (Mood.cs). Setting it rebuilds the map, and the screen in the mood's tint.
    string MoodId { get; }
    void SetMood(string id);
    /// profile.settings.textures: the texture set and textured models, in any mood.
    bool Textures { get; }
    void SetTextures(bool on);
}

/// What is selected: a unit or city (by id) or a tile (by index).
public sealed class Sel
{
    public string kind = ""; public int id;
    public static Sel Unit(int id) => new() { kind = "unit", id = id };
    public static Sel City(int id) => new() { kind = "city", id = id };
    public static Sel Tile(int i) => new() { kind = "tile", id = i };
    public bool Same(Sel? o) => o != null && o.kind == kind && o.id == id;
}

public partial class MatchScreen : Control
{
    public const int TUTORIAL_DONE = 99;
    static readonly string[] YIELDS = { "food", "production", "gold", "lore", "culture", "mana" };

    readonly State s;
    readonly IMatchHost host;
    /// The seat the person plays.
    readonly int ME;
    public IMapView Map { get; private set; } = null!;
    /// What both kinds of map show: the camera, the selection and the lit tiles survive a change from one to the other.
    readonly View mapView = new();
    public State State => s;

    // ---- what the web version keeps in closures ----
    Sel? sel;
    int? pendingUnit, pendingCity; bool pendingStrike;
    /// A tile beyond this turn's reach that the selected unit was shown the way to: tapped again (or Move here), it is sent there.
    int? routeTile;
    /// The way shown on the map for the selected unit (a preview, or its order under way), or null.
    RoutePlan? routeShown;
    (int city, string type)? placing;
    string? casting;
    int? panelCity;
    string? shownYield;
    Dictionary<int, double>? moves;
    HashSet<int> unitTargets = new(), cityTargets = new();
    Dictionary<int, double>? spots;
    /// What the numbers on the placement spots count: a yield, or "strength" (a Garrison). Null for spell targets.
    string? spotsKind;
    /// The government whose button has been pressed once, where the change brings turmoil (the realm panel asks twice).
    string? armedGov, armedCard;
    HashSet<int>? worked;
    bool busy, skipAI, alive = true;
    readonly HashSet<int> skipped = new();
    LogEntry? seenLog;
    double toastUntil, saveAt, finishAt, aiResume;
    int aiShown = -2;
    byte[] vis => Map.View.vis;
    byte[]? hidden => Map.View.hidden;
    Lens lens => Map.View.lens;

    // ---- for tests and unattended runs ----
    /// The person's seat is played by the computer, through the same act() the buttons use.
    public bool Autoplay;
    /// How long the computer players may think in one frame (the web gives them 14 ms between paints).
    public double AiBudgetMs = 14;
    public bool Busy => busy;
    public bool Alive => alive;
    /// Stops the screen for good without leaving the match (the host is about to put a new screen on the same match).
    public void Retire() => destroy();
    public bool MyTurn => myTurn();
    /// Saves the match through the host at once (the window is closing or has lost focus), if there is a match to save.
    public void SaveNow() { if (alive && !s.over) save(true); }
    public string? OpenPanel => overlay.Visible ? shell?.Kind : null;
    /// Things that went wrong while running (exceptions caught so the window keeps going): tests check it is zero.
    public int Faults { get; private set; }

    // ---- controls ----
    PanelContainer topBar = null!, bottom = null!, elHint = null!, elBanner = null!, elToast = null!, lensTray = null!;
    IconButton btnNotes = null!, btnMenu = null!;
    Label elTurn = null!, toastLabel = null!, bannerLabel = null!, hintLabel = null!;
    HBoxContainer elStats = null!, elLens = null!, bottomBar = null!;
    AutoScroll sheetScroll = null!;
    /// The tab on the bottom-right panel that folds its details away (leaving the bar of Research, Traditions and End Turn).
    Tap sheetTab = null!;
    bool sheetFolded;
    ColorRect overlay = null!;

    public MatchScreen(State state, IMatchHost host, int me = 0)
    {
        s = state; this.host = host; ME = Math.Clamp(me, 0, state.players.Count - 1);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        // the interface wears the theme of the race the person plays (Theme.cs); the menus put the neutral one back on
        Ui.UseTheme(s.players[ME].race);
        Theme = Ui.MakeTheme();
        seenLog = s.log.Count > 0 ? s.log[^1] : null;
    }
#pragma warning disable CS8618
    public MatchScreen() { s = new State(); host = null!; } // for the engine only
#pragma warning restore CS8618

    static double Now => MapView.Now;
    static bool Y(string? reason) => !string.IsNullOrEmpty(reason);
    static string N(double n) => Js.Str(n);
    /// A realm's people as this player knows them: "Unknown realm" until they have met (no name of a people not yet met is shown).
    string raceName(int owner) => owner == NEUTRAL ? T.match.freeTown : !hasMet(s, ME, owner) ? T.result.unknown : RACES[s.players[owner].race].name;
    string unitSide(Unit u) => u.roams == "thrall" ? T.match.thralls : u.roams != null || (u.owner == NEUTRAL && s.tiles[idx(s, u.x, u.y)].lair) ? T.match.raiders : raceName(u.owner);
    Control sideTag(string text, string color) => Ui.Tag(text, Ui.C(color), Colors.White);
    Control raceTag(int owner, string extra = "")
    {
        var r = owner == NEUTRAL || !hasMet(s, ME, owner) ? null : RACES[s.players[owner].race];
        return Ui.Tag($"{raceName(owner)}{extra}", Ui.C(r != null ? Palette.Player(r.id) : "#8a8170"), Ui.C(r != null ? Palette.Ink(r.id) : "#fff"));
    }
    bool myTurn() => !busy && alive && !s.over && s.current == ME;

    // ---------- building the screen ----------
    public override void _Ready()
    {
        MakeMap(host.Map3D);

        // the top bar: whose realm this is, what it has, the age and turn, the bell and the menu
        topBar = new PanelContainer { Name = "topbar" };
        StyleBox barBox = Ui.Grim ? new GrimFrame("bar", Ui.BarBg, Ui.Edge, Ui.Trim, 0, Ui.Look.Frame, 0, 0) { Shadow = Ui.Px(6), ShadowY = 2 }
            : new StyleBoxFlat { BgColor = Ui.BarBg, BorderColor = Ui.Trim, BorderWidthBottom = Ui.Cur.Frame, ShadowColor = new Color(0, 0, 0, 0.4f), ShadowSize = Ui.Px(6), ShadowOffset = new Vector2(0, 2) };
        barBox.ContentMarginLeft = Ui.Px(12); barBox.ContentMarginRight = Ui.Px(10); barBox.ContentMarginTop = Ui.Px(5); barBox.ContentMarginBottom = Ui.Px(5) + (Ui.Grim ? Ui.Look.Frame + 2 : 0);
        topBar.AddThemeStyleboxOverride("panel", barBox);
        var myRace = RACES[s.players[ME].race];
        var emblem = Ui.Tipped(new Portrait(Ui.Look.Emblem, Palette.PlayerColor(myRace.id), Palette.InkColor(myRace.id), 32) { Name = "emblem", SizeFlagsVertical = SizeFlags.ShrinkCenter }, myRace.name);
        elTurn = Ui.Text("", 14.5, Ui.Lit, 600, true, false); elTurn.Name = "turn"; elTurn.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var turnBox = Ui.Tipped(Ui.Row(6, new IconView("hourglass", 14, Ui.Trim, true), elTurn), T.match.tip.turn);
        elStats = Ui.Row(20); elStats.Name = "statrow"; elStats.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        btnNotes = Ui.Icon("bell", "notes", T.match.notes, () => openNotes(), null, "bar");
        btnMenu = Ui.Icon("menu", "menu", T.match.menuLabel, () => openMenu(), null, "bar");
        topBar.AddChild(Ui.Row(14, emblem, elStats, turnBox, Ui.Spacer(false, 2), btnNotes, btnMenu));
        AddChild(topBar);

        // the map's lenses and the realm: a row of picture buttons at the right, under the bar
        lensTray = new PanelContainer { Name = "lenstray" };
        lensTray.AddThemeStyleboxOverride("panel", Ui.Grim ? Ui.Frame("panel", new Color(Ui.PanelBg, 0.94f), Ui.Trim, 10, 1, 6, 5, 5) : Shadowed(Ui.Box(new Color(Ui.PanelBg, 0.88f), new Color(Ui.Trim, 0.7f), 26, 1, 6, 5), 5));
        elLens = Ui.Row(6); elLens.Name = "lenses";
        lensTray.AddChild(elLens);
        AddChild(lensTray);
        BuildNoticeHolder();
        BuildRibbon(); // diplo: the ribbon of met rivals (DiploUi.cs)
        BuildLensMenu();
        if (ViewOnly) Callable.From(BuildViewBack).CallDeferred(); // the map of a finished match: a way back to its result

        // the hint of the first match
        elHint = new PanelContainer { Name = "hint", Visible = false };
        elHint.AddThemeStyleboxOverride("panel", Ui.Grim ? Ui.Frame("plate", Ui.Card, Ui.Trim, 10, 2, 12, 5, 6) : Shadowed(Ui.Box(Ui.Card, Ui.Trim, 10, 1, 12, 5), 6));
        hintLabel = Ui.Text("", 13.5);
        hintLabel.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var hintIcon = new IconView("compass", 18, Ui.Lit, true);
        elHint.AddChild(Ui.Row(10, hintIcon, hintLabel, Ui.Icon("close", "hint-close", T.match.dismiss, () => { host.Tutorial = TUTORIAL_DONE; host.SaveProfile(); refreshBars(); }, null, "mini", "bare")));
        AddChild(elHint);

        // whose turn it is while the computer players move
        elBanner = new PanelContainer { Name = "banner", Visible = false };
        StyleBox bannerBox = Ui.Grim ? Ui.Frame("plate", Ui.Light, Ui.Edge, 10, 1, 4, 4, 8) : Shadowed(Ui.Box(Ui.Light, null, 22, 0, 4, 4), 8); bannerBox.ContentMarginLeft = Ui.Px(16);
        elBanner.AddThemeStyleboxOverride("panel", bannerBox);
        bannerLabel = Ui.Text("", 13.5, Ui.LightInk, 500, false, false); bannerLabel.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        elBanner.AddChild(Ui.Row(10, bannerLabel, Ui.Btn(T.match.skip, "dark", () => { skipAI = true; }, "skip-ai")));
        AddChild(elBanner);

        // the sheet for what is selected, above Research and End Turn
        bottom = new PanelContainer { Name = "bottom" };
        bottom.AddThemeStyleboxOverride("panel", Ui.Grim ? Ui.Frame("panel", Ui.PanelBg, Ui.Trim, 12, Ui.Look.Frame, 0, 0, 14) : Shadowed(Ui.Box(Ui.PanelBg, Ui.Trim, 12, Ui.Cur.Frame, 0, 0), 14));
        sheetScroll = new AutoScroll(5) { Name = "sheet", MaxHeight = () => Size.Y * 0.46f };
        bottomBar = Ui.Row(8); bottomBar.Name = "bottombar";
        var barWell = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        StyleBox wellBox = Ui.Grim ? new GrimFrame("well", Ui.Paper2, Ui.Line, Ui.Trim, 3, 1, 0, 0) : new StyleBoxFlat { BgColor = Ui.Paper2, BorderColor = Ui.Line, BorderWidthTop = 1 };
        wellBox.ContentMarginLeft = wellBox.ContentMarginRight = Ui.Px(10); wellBox.ContentMarginTop = wellBox.ContentMarginBottom = Ui.Px(8);
        barWell.AddThemeStyleboxOverride("panel", wellBox);
        barWell.AddChild(bottomBar);
        // (the frame's own width is kept clear, so the well under the buttons meets it without covering it)
        bottom.AddChild(Ui.Margin(Ui.Col(0, Ui.Margin(sheetScroll, 13, 11, 3, 9), barWell), 0, 0, 0, 0));
        { var bb = bottom.GetThemeStylebox("panel"); bb.ContentMarginLeft = bb.ContentMarginRight = bb.ContentMarginTop = bb.ContentMarginBottom = bb is GrimFrame gf ? gf.Rim : Ui.Cur.Frame; }
        AddChild(bottom);
        // a small tab on the panel's top edge folds the details away and opens them again
        sheetTab = new Tap(Ui.PanelBg, Ui.Trim, 8, 10, 3) { Name = "sheet-fold" };
        sheetTab.Pressed += () => { sheetFolded = !sheetFolded; Sfx.tap(); FoldSheet(); };
        AddChild(sheetTab);
        FoldSheet();

        elToast = new PanelContainer { Name = "toast", Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        elToast.AddThemeStyleboxOverride("panel", Ui.Frame("well", new Color(Ui.Well, 0.95f), Ui.Trim, Ui.Grim ? 8 : 18, 1, 14, 8, Ui.Grim ? 6 : 0));
        toastLabel = Ui.Text("", 13.5, Ui.Ink, 400, false, false); toastLabel.HorizontalAlignment = HorizontalAlignment.Center;
        elToast.AddChild(toastLabel);

        BuildMapExtras(); // ui-map: minimap, pins panel, hover card

        overlay = new ColorRect { Name = "overlay", Color = new Color(4 / 255f, 8 / 255f, 9 / 255f, 0.66f), Visible = false, MouseFilter = MouseFilterEnum.Stop };
        overlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(overlay);
        AddChild(elToast); // above panels, as on the page (z-index 5 inside the match, but reasons must be readable over a panel too)
        // panels: the layer the rich tooltips float on, and the encyclopedia they lead to (RichTips.cs, Pedia.cs)
        Pedia.Build(s, ME);
        richTips = new RichTipLayer { Name = "richtiplayer", OpenEntry = (id) => openPedia(id) };
        AddChild(richTips);

        Ai.resetAiMemo();
        Map.SetState(s, ME);
        Resized += Place;
        RegisterKeys(); // access: what the keys do (MatchAccess.cs, Keys.cs)
        refresh();
        Place();
        if (s.players[s.current].ai) startComputers(); else beginTurn();
    }
    static StyleBoxFlat Shadowed(StyleBoxFlat b, int size) { b.ShadowColor = new Color(0, 0, 0, 0.5f); b.ShadowSize = Ui.Px(size); b.ShadowOffset = new Vector2(0, Ui.Px(3)); return b; }

    /// Puts the floating parts where they belong for the size of the window. Called every frame: their sizes follow their contents.
    void Place()
    {
        float W = Size.X, H = Size.Y, m = Ui.Px(12);
        if (W <= 0 || H <= 0) return;
        float topH = topBar.GetCombinedMinimumSize().Y;
        topBar.Position = Vector2.Zero; topBar.Size = new Vector2(W, topH);
        var ls = lensTray.GetCombinedMinimumSize();
        lensTray.Size = ls; lensTray.Position = new Vector2(W - ls.X - m, topH + Ui.Px(10));
        // the notification stack hangs down the right edge under the lens tray
        // diplo: the ribbon of met rivals sits left of the lens tray; the hint and the banner keep clear of it
        var rib = PlaceRibbon(W, topH, m);
        float under = PlaceLensMenu(W, m, lensTray.Position.Y + ls.Y + Ui.Px(6)); // the open lens grid pushes the notices down
        var ns = elNotices.GetCombinedMinimumSize();
        elNotices.Size = ns; elNotices.Position = new Vector2(W - ns.X - m - Ui.Px(4), Math.Max(lensTray.Position.Y + ls.Y + Ui.Px(12), under + Ui.Px(8)));
        if (elHint.Visible)
        {
            float hw = Math.Min(Ui.Px(560), W - ls.X - 3 * m);
            if (rib.Size.X > 0) hw = Math.Min(hw, rib.Position.X - 2 * m); // diplo
            elHint.Size = new Vector2(hw, 0); elHint.Size = new Vector2(hw, elHint.GetCombinedMinimumSize().Y);
            elHint.Position = new Vector2(m, topH + Ui.Px(10));
        }
        if (elBanner.Visible)
        {
            var bs = elBanner.GetCombinedMinimumSize();
            elBanner.Size = bs; elBanner.Position = new Vector2((float)Math.Round((W - bs.X) / 2), topH + Ui.Px(10));
            if (rib.Size.X > 0 && elBanner.Position.X + bs.X > rib.Position.X) elBanner.Position = new Vector2(elBanner.Position.X, rib.End.Y + Ui.Px(6)); // diplo
        }
        if (elToast.Visible)
        {
            var ts = elToast.GetCombinedMinimumSize();
            elToast.Size = ts;
            // Over an open panel the message sits at the foot of the screen, clear of the panel's title, status line and close button.
            float ty = overlay.Visible ? H - ts.Y - Ui.Px(10) : topH + Ui.Px(elBanner.Visible ? 58 : 14);
            if (!overlay.Visible && rib.Size.X > 0 && (W + ts.X) / 2 > rib.Position.X) ty = Math.Max(ty, (elBanner.Visible ? elBanner.Position.Y + elBanner.Size.Y : rib.End.Y) + Ui.Px(6)); // diplo
            elToast.Position = new Vector2((float)Math.Round((W - ts.X) / 2), ty);
        }
        float bw = Math.Min(Ui.Px(470), W - 2 * m);
        bottom.Size = new Vector2(bw, 0);
        float bh = bottom.GetCombinedMinimumSize().Y;
        bottom.Size = new Vector2(bw, bh); bottom.Position = new Vector2(W - bw - m, H - bh - m);
        var tabSize = sheetTab.GetCombinedMinimumSize();
        sheetTab.Size = tabSize; sheetTab.Position = new Vector2(bottom.Position.X + bw - tabSize.X - Ui.Px(14), bottom.Position.Y - tabSize.Y + Ui.Px(1));
        PlaceMinimap(); // ui-map
        PlacePanel();
        PlaceViewBack(W, topH);
    }

    /// Folds the bottom-right panel down to its bar, or opens it again; the tab says which it will do.
    void FoldSheet()
    {
        ((Control)sheetScroll.GetParent()).Visible = !sheetFolded;
        Ui.Clear(sheetTab);
        sheetTab.AddChild(Ui.Row(4, new IconView(sheetFolded ? "up" : "down", 12, Ui.Ink2, true), Ui.Text(sheetFolded ? T.match.sheetShow : T.match.sheetHide, 11.5, Ui.Ink2, 600, false, false)));
        sheetTab.TooltipText = sheetFolded ? T.match.sheetShowTip : T.match.sheetHideTip;

    }
    public override void _Process(double delta)
    {
        if (host == null) return;
        double now = Now;
        if (elToast.Visible && now > toastUntil) elToast.Visible = false;
        if (saveAt > 0 && now >= saveAt) { saveAt = 0; if (alive) host.SaveMatch(s); }
        if (finishAt > 0 && now >= finishAt) { finishAt = 0; host.Finished(s); }
        if (busy) stepComputers();
        else if (Autoplay && alive) stepAutoplay();
        Place();
        ProcessHover(); // ui-map
        if (now >= ambienceAt) { ambienceAt = now + 400; Ambience(); }
    }
    double ambienceAt;

    // ---------- the sound of the land ----------
    /// The kinds of land around the middle of the view, as the ambience's layers (SoundScape): each layer's share of the explored
    /// tiles within a few tiles of the middle, lifted so that a little of something is still heard, plus the mood's own bed.
    void Ambience()
    {
        if (!alive || Map == null) { SoundScape.Silence(); return; }
        var size = Map.Node.Size;
        if (size.X < 1) return;
        var (cx, cy) = Map.TileAt(size / 2);
        var count = new Dictionary<string, float>();
        int seen = 0, all = 0;
        var explored = s.players[ME].explored;
        for (int dy = -4; dy <= 4; dy++)
            for (int dx = -6; dx <= 6; dx++)
            {
                int y = cy + dy;
                if (y < 0 || y >= s.h) continue;
                all++;
                int i = idx(s, cx + dx, y);
                if (!Map.Reveal && (i >= explored.Count || explored[i] != 1)) continue;
                seen++;
                foreach (var (layer, w) in LandSound(s.tiles[i])) count[layer] = count.GetValueOrDefault(layer) + w;
            }
        var mix = new Dictionary<string, float>();
        if (seen > 0)
        {
            float known = (float)seen / Math.Max(1, all);
            foreach (var (k, n) in count) mix[k] = MathF.Pow(n / seen, 0.6f) * (0.35f + 0.65f * known);
        }
        var mood = Mood.Cur.Id;
        if (mood is "grim" or "dusk" or "blighted") mix[mood] = 0.7f;
        SoundScape.SetMix(mix);
    }
    static IEnumerable<(string, float)> LandSound(Tile t)
    {
        switch (t.terrain)
        {
            case "ocean": case "coast": yield return ("sea", 1); yield break;
            case "packice": case "glacier": case "snow": yield return ("highwind", 1); yield break;
            case "mountain": yield return ("highwind", 1); yield break;
            case "tundra": yield return ("highwind", 0.6f); yield return ("wind", 0.4f); break;
            case "desert": yield return ("wind", 1); break;
            default: break;
        }
        switch (t.feature)
        {
            case "forest": yield return ("forest", 1); yield break;
            case "jungle": yield return ("jungle", 1); yield break;
            case "marsh": yield return ("marsh", 1); yield break;
        }
        if (t.terrain is "grassland" or "plains") { if (t.hills) { yield return ("fields", 0.6f); yield return ("wind", 0.4f); } else yield return ("fields", 1); }
    }

    // ---------- small things ----------
    int? selTile()
    {
        if (sel == null) return null;
        if (sel.kind == "tile") return sel.id;
        if (sel.kind == "unit") { var u = unitById(s, sel.id); return u != null ? idx(s, u.x, u.y) : null; }
        var c = cityById(s, sel.id); return c != null ? idx(s, c.x, c.y) : null;
    }
    public void centre(int x, int y) => Map.CenterOn(x, y);
    public void toast(string text)
    {
        var font = Ui.Font();
        float max = Math.Max(200, Size.X * 0.6f), w = font.GetStringSize(text, HorizontalAlignment.Left, -1, Ui.Fs(13.5)).X;
        toastLabel.AutowrapMode = w > max ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
        toastLabel.CustomMinimumSize = new Vector2(w > max ? max : 0, 0);
        toastLabel.Text = text;
        elToast.Visible = true; elToast.Size = Vector2.Zero;
        toastUntil = Now + 4200;
        LastToast = text;
    }
    /// Keeps the current message up: for test pictures only.
    public void HoldToast() => toastUntil = double.MaxValue;
    /// The last thing a toast said: for tests.
    public string? LastToast { get; private set; }
    void tutorial(int step)
    {
        if (host.Tutorial == step) { host.Tutorial = step >= T.tutorial.Length - 1 ? TUTORIAL_DONE : step + 1; host.SaveProfile(); }
    }
    /// Saving a large world is slow, so writes are gathered.
    void save(bool now = false)
    {
        saveAt = 0;
        if (now) { host.SaveMatch(s); return; }
        saveAt = Now + 1200;
    }

    // ---------- actions ----------
    /// The one way the person's orders reach the rules: checks, applies, shows the damage, saves.
    public bool act(Act a)
    {
        if (!myTurn()) return false;
        string? why = canDo(s, a);
        if (Y(why)) { Sfx.deny(); toast(why!); return false; }
        var fx = damageBefore(a);
        int techs = s.players[ME].techs.Count;
        var mover = a.type is "move" or "goto" ? unitById(s, a.unit) : null;
        var kinds = mover != null ? Sfx.KindOf(unitDef(s, mover)) : ("foot", "melee");
        try { applyAction(s, a); } catch (GameError e) { Sfx.deny(); toast(e.Message); return false; }
        routeTile = null;
        damageAfter(fx);
        switch (a.type)
        {
            case "move": Sfx.move(kinds.Item1); tutorial(3); break;
            case "goto": if (a.on) Sfx.move(kinds.Item1); else Sfx.tap(); break;
            case "attack": case "attackCity": case "strike": case "pillage": break; // damageAfter sounds the blow
            case "research": Sfx.tap(); tutorial(1); break;
            case "queue": Sfx.tap(); tutorial(2); break;
            case "found": Sfx.found(); tutorial(0); break;
            case "work": case "rush": case "upgrade": case "buyTile": Sfx.build(); break;
            case "promote": case "cast": Sfx.magic(); break;
        }
        if (s.players[ME].techs.Count > techs) Sfx.learn();
        if (s.over || !s.players[ME].alive) { refresh(); finish(); return true; }
        save();
        return true;
    }
    /// Builds the map of the kind asked for (dropping the one shown), on the same view.
    void MakeMap(bool threeD)
    {
        bool keys = Map?.KeyboardEnabled ?? true;
        if (Map != null) { RemoveChild(Map.Node); Map.Node.QueueFree(); }
        Map = threeD ? new Map3D.Map3DView(mapView) : new MapView(mapView);
        Map.Node.Name = "Map";
        Map.Fast = host.Fast || Autoplay;
        Map.KeyboardEnabled = keys;
        AddChild(Map.Node); MoveChild(Map.Node, 0);
        Map.TileClicked += (x, y) => onTap(x, y, false);
        Map.TileQuickClicked += (x, y) => onTap(x, y, true);
        HookHover(); // ui-map
    }
    /// Changes between the 3D and the flat map in the middle of a match.
    public void UseMap3D(bool on)
    {
        if (Map is Map3D.Map3DView == on) return;
        MakeMap(on);
        Map.Attach(s, ME);
        Place();
        refresh();
    }
    sealed class Fx { public List<(Unit u, double hp, int i)> units = new(); public List<(City c, double hp, int owner)> cities = new(); public int striker = -1, at = -1, city = -1; public string blow = "melee"; }
    Fx damageBefore(Act a)
    {
        var fx = new Fx();
        void addU(int id) { var u = unitById(s, id); if (u != null) fx.units.Add((u, u.hp, idx(s, u.x, u.y))); }
        if (a.type == "attack") { addU(a.unit); addU(a.target); fx.striker = a.unit; if (fx.units.Count == 2) fx.at = fx.units[1].i; }
        if (a.type == "attackCity") { addU(a.unit); var c = cityById(s, a.city); if (c != null) { fx.cities.Add((c, c.hp, c.owner)); fx.striker = a.unit; fx.at = idx(s, c.x, c.y); } }
        if (a.type == "strike") { addU(a.target); var c = cityById(s, a.city); if (c != null && fx.units.Count == 1) { fx.city = idx(s, c.x, c.y); fx.at = fx.units[0].i; fx.blow = "ranged"; } }
        if (a.type == "pillage") fx.blow = "melee";
        if (fx.striker >= 0 && unitById(s, fx.striker) is Unit su) fx.blow = Sfx.KindOf(unitDef(s, su)).attack;
        return fx;
    }
    /// Shows and sounds a fight: the blow, anyone killed, a city taken.
    void damageAfter(Fx fx)
    {
        if (fx.units.Count > 0 || fx.cities.Count > 0) Sfx.attack(fx.blow);
        if (fx.units.Any((e) => !s.units.Contains(e.u))) Sfx.death();
        foreach (var e in fx.cities) if (e.c.owner != e.owner) Sfx.captured();
        if (fx.striker >= 0 && fx.at >= 0) Map.Strike(fx.striker, fx.at);
        if (fx.city >= 0 && fx.at >= 0) Map.CityStrike(fx.city, fx.at);
        for (int k = 0; k < fx.units.Count; k++)
        {
            var e = fx.units[k];
            double lost = e.hp - (s.units.Contains(e.u) ? e.u.hp : 0);
            if (lost > 0) Map.AddEffect(e.i, $"-{N(lost)}", "#b3261e", k * 120);
        }
        foreach (var e in fx.cities) { double lost = e.hp - e.c.hp; if (lost > 0) Map.AddEffect(idx(s, e.c.x, e.c.y), $"-{N(lost)}", "#b3261e"); }
    }

    void select(Sel? next) { sel = next; clearPending(); casting = null; refresh(); }
    void clearPending() { pendingUnit = null; pendingCity = null; pendingStrike = false; routeTile = null; }
    // (a unit aboard a ship rides along: it is landed from the ship's sheet, and does not ask for orders on its own)
    bool canAct(Unit u) => u.owner == ME && !skipped.Contains(u.id) && !u.asleep && !u.exploring && u.dest == null && u.moves > 0 && u.carrier == null;
    /// Skip a unit for this turn only.
    void hold(Unit u) => skipped.Add(u.id);
    /// Put a unit to sleep until it is woken, moved, or an enemy comes near.
    void sleepUnit(Unit u, bool guard = false) { if (myTurn() && act(new Act { type = "sleep", unit = u.id, guard = guard })) { Sfx.tap(); selectNext(true); } }
    /// The player's units and city on one tile, in the order Swap steps through them.
    List<Sel> stack(int i)
    {
        var here = s.units.Where((u) => u.owner == ME && idx(s, u.x, u.y) == i && u.carrier == null).ToList();
        var list = here.Where((u) => !isCivilian(u)).Concat(here.Where((u) => isCivilian(u))).Select((u) => Sel.Unit(u.id)).ToList();
        var c = s.cities.FirstOrDefault((x) => x.owner == ME && idx(s, x.x, x.y) == i);
        if (c != null) list.Add(Sel.City(c.id));
        return list;
    }
    Control? swapButton()
    {
        int? i = selTile();
        if (i == null || sel == null || sel.kind == "tile") return null;
        var all = stack(i.Value);
        int at = all.FindIndex((o) => o.Same(sel));
        if (at < 0 || all.Count < 2) return null;
        var b = Order("swap", "swap", T.match.act.swap, T.match.tip.swapMore(all.Count - 1), () => { Sfx.tap(); select(all[(at + 1) % all.Count]); });
        b.Badge = (all.Count - 1).ToString();
        return b;
    }
    /// What a city is producing and how long it will take.
    (bool idle, string? name, int? turns) making(City c)
    {
        var item = c.queue.Count > 0 ? c.queue[0] : null;
        if (item == null) return (true, null, null);
        string name = itemName(s, c, item);
        int? turns = Y(waitBlock(s, c, item)) ? null : (int)Math.Max(1, Math.Ceiling((itemCost(s, c, item) - c.progress.Get(itemKey(item), 0)) / Math.Max(1, cityYields(s, c).total.Get("production", 0))));
        return (false, name, turns);
    }
    /// Moves every unit that was told to explore on its own.
    void runExplorers()
    {
        if (!myTurn()) return;
        bool any = false;
        foreach (var u in s.units.ToList())
        {
            if (u.owner != ME || !u.exploring) continue;
            string name = unitDef(s, u).name;
            void stop(string text) { applyAction(s, new Act { type = "explore", unit = u.id, on = false }); toast(text); }
            for (int k = 0; k < 6 && u.moves > 0 && unitById(s, u.id) != null; k++)
            {
                // (the explorer steers clear of the foes it sees; it is handed back only when badly hurt)
                if (u.hp < 50) { stop(T.match.exploreHurt(name)); break; }
                var a = Ai.exploreStep(s, u);
                if (a == null || Y(canDo(s, a))) { if (k == 0) stop(T.match.exploreDone(name)); break; }
                applyAction(s, a); any = true;
            }
        }
        if (any) save();
    }
    /// Moves on every unit under a move order (as explorers are moved), saying which stopped and why.
    void runGotos()
    {
        if (!myTurn()) return;
        bool any = false;
        var said = new List<string>();
        foreach (var u in s.units.ToList())
        {
            if (u.owner != ME || u.dest == null || u.moves <= 0 || !s.units.Contains(u)) continue;
            int to = u.dest.Value;
            string? why = gotoHalt(s, u, to);
            try
            {
                if (why != null) applyAction(s, new Act { type = "goto", unit = u.id, on = false });
                else
                {
                    applyAction(s, new Act { type = "goto", unit = u.id, x = to % s.w, y = to / s.w, on = true });
                    if (s.units.Contains(u) && u.dest == null && idx(s, u.x, u.y) != to) why = gotoHalt(s, u, to);
                }
            }
            catch (GameError e) { why = e.Message; u.dest = null; }
            any = true;
            if (why != null) said.Add(stopNote(u, why));
        }
        if (said.Count > 0) toast(string.Join(" · ", said));
        if (any) save();
    }
    string stopNote(Unit u, string why) => why == ROUTE_ENEMY ? T.match.go.enemy(unitDef(s, u).name) : T.match.go.lost(unitDef(s, u).name, why);
    /// Sends the unit to a tile beyond this turn's reach: it goes as far as it can now, and on each turn after.
    void sendTo(Unit u, int to)
    {
        routeTile = null;
        if (!act(new Act { type = "goto", unit = u.id, x = to % s.w, y = to / s.w, on = true })) { refresh(); return; }
        if (s.units.Contains(u) && u.dest == null && idx(s, u.x, u.y) != to) { var why = gotoHalt(s, u, to); if (Y(why)) toast(stopNote(u, why!)); }
        if (!s.units.Contains(u)) sel = null;
        refresh();
    }
    void selectNext(bool pan, bool asked = false)
    {
        var mine = s.units.Where(canAct).ToList();
        if (mine.Count == 0) { select(null); return; }
        int cur = sel?.kind == "unit" ? mine.FindIndex((u) => u.id == sel.id) : -1;
        var next = mine[(cur + 1) % mine.Count];
        // access: the camera follows a unit selected by itself only if the setting says so; asked for (N, the End Turn button) it always does
        if (pan && (asked || Access.FollowUnit)) centre(next.x, next.y);
        select(Sel.Unit(next.id));
    }

    // ---------- notifications ----------
    sealed class Note { public string text = ""; public Action go = () => { }; public bool blocking; public string? need; }
    List<Note> notes()
    {
        var list = new List<Note>();
        var p = s.players[ME];
        if (!Y(p.research) && availableTechs(s, ME).Count > 0) list.Add(new Note { text = T.match.note.research, go = openTech, blocking = true, need = T.match.need.research });
        if (DeepModels.StudyIdle(s, ME)) list.Add(new Note { text = T.deep.noteStudy, go = openSpellTree, blocking = true, need = T.deep.needStudy });
        foreach (var c in s.cities)
        {
            if (c.owner != ME) continue;
            void open() { centre(c.x, c.y); openCity(c.id); }
            void show() { closeOverlay(); centre(c.x, c.y); select(Sel.City(c.id)); }
            if (c.fateFor == ME) list.Add(new Note { text = T.siege.note(c.name), go = () => { closeOverlay(); centre(c.x, c.y); openFate(c); }, blocking = true, need = T.siege.need });
            if (c.siege is int sg && sg > 0) list.Add(new Note { text = T.siege.noteBesieged(c.name, sg, Math.Max(0, surrenderAfter(c) - sg)), go = show });
            if (c.queue.Count == 0) list.Add(new Note { text = T.match.note.queue(c.name), go = open, blocking = true, need = T.match.need.queue });
            if (cityYields(s, c).unrest) list.Add(new Note { text = T.match.note.unrest(c.name), go = open });
            if (!c.capital && c.loyalty < LOYALTY_BRINK) list.Add(new Note { text = T.match.note.leaving(c.name, Math.Floor(c.loyalty)), go = open });
            else if (cityRestless(c)) list.Add(new Note { text = T.match.note.restless(c.name, Math.Floor(c.loyalty)), go = open });
            if (canStrike(c) && s.units.Any((u) => !Y(strikeBlock(s, c, u)))) list.Add(new Note { text = T.match.note.strike(c.name), go = show, blocking = true, need = T.match.need.strike });
            if (c.hitTurn >= s.turn - 1 && c.hitTurn >= 0 && s.units.Any((e) => hostile(s, e.owner, ME) && !isCivilian(e) && dist(s, c.x, c.y, e.x, e.y) <= 3))
                list.Add(new Note { text = T.match.note.attacked(c.name), go = show });
        }
        foreach (var u in s.units)
            if (u.owner == ME && promoChoices(s, u).Count > 0)
                list.Add(new Note { text = T.match.note.promo(unitDef(s, u).name), go = () => { closeOverlay(); centre(u.x, u.y); select(Sel.Unit(u.id)); }, blocking = true, need = T.match.need.promo });
        foreach (string k in p.@short) { int n = s.units.Count((u) => u.owner == ME && unitShort(s, u).Contains(k)); if (n > 0) list.Add(new Note { text = T.match.note.@short(RESOURCE_NAME[k], n), go = () => openRealm() }); }
        if (!Y(p.tradition) && availableTraditions(s, ME).Count > 0) list.Add(new Note { text = T.match.note.tradition, go = openTraditions, blocking = true, need = T.match.need.tradition });
        if (DeepModels.CardsIdle(s, ME)) list.Add(new Note { text = T.match.note.policy, go = () => openRealm(false, "government"), blocking = true, need = T.match.need.policy });
        {
            var inc = income(s, ME);
            if (p.gold + inc.gold < 0 && inc.gold < 0) list.Add(new Note { text = T.match.note.broke(T.match.gold.ToLowerInvariant(), p.gold, inc.gold), go = closeOverlay });
            if (p.mana + inc.mana < 0 && inc.mana < 0) list.Add(new Note { text = T.match.note.broke(T.match.mana.ToLowerInvariant(), p.mana, inc.mana), go = closeOverlay });
        }
        foreach (var d in s.deals ?? new List<Deal>()) if (d.to == ME) list.Add(new Note { text = T.match.note.deal(raceName(d.from)), go = () => openRealm(false, "diplomacy") });
        foreach (var o in s.offers) if (o.to == ME && !o.refused) list.Add(new Note { text = T.match.note.offer(raceName(o.from)), go = () => openRealm(false, "diplomacy") });
        foreach (int o in DeepModels.PactOffers(s, ME)) list.Add(new Note { text = T.deep.notePact(raceName(o)), go = () => openRealm(false, "diplomacy") });
        foreach (var f in p.fallen) list.Add(new Note { text = T.match.note.fallen(unitDefFor(p.race, f.type).name, Math.Max(1, f.back - s.turn)), go = closeOverlay });
        return list;
    }
    /// The next thing that needs the player before the turn can end: its label and how to get there.
    (string label, Action go)? nextNeed()
    {
        if (s.units.Any(canAct)) return (T.match.need.unit, () => { closeOverlay(); selectNext(true, true); });
        var n = notes().FirstOrDefault((x) => x.blocking);
        return n != null ? (n.need ?? n.text, n.go) : null;
    }

    // ---------- the map ----------
    /// A tap on a tile. `quick` is the right mouse button: act at once, without the preview.
    public void onTap(int tx, int ty, bool quick)
    {
        if (busy || s.over || !alive) return;
        if (PinTap(tx, ty)) return; // ui-map: a pin waiting for its tile
        if (ribbonOpen) { ribbonOpen = false; RefreshRibbon(); } // a click on the map closes the rivals dropdown
        if (lensMenuOpen) { lensMenuOpen = false; refreshBars(); } // and the lenses
        int i = idx(s, tx, ty);
        if (casting != null)
        {
            string spell = casting;
            casting = null;
            if (spots != null && spots.ContainsKey(i)) DeepModels.Casting(s, ME, order).Cast(spell, tx, ty);
            refresh();
            return;
        }
        if (placing != null)
        {
            var c = cityById(s, placing.Value.city);
            if (c != null && spots != null && spots.ContainsKey(i))
            {
                string type = placing.Value.type;
                placing = null;
                bool wonder = type.StartsWith("wonder:");
                act(new Act { type = "queue", city = c.id, item = new QueueItem { kind = wonder ? "wonder" : "quarter", id = wonder ? type[7..] : type, x = i % s.w, y = i / s.w } });
                openCity(c.id);
            }
            else { int id = placing.Value.city; placing = null; openCity(id); }
            return;
        }
        var hid = hidden;
        bool explored = s.players[ME].explored[i] != 0;
        var here = s.units.Where((u) => idx(s, u.x, u.y) == i && u.carrier == null && canSeeUnit(s, ME, u) && !(hid != null && hid[i] != 0 && s.tiles[i].city != null && u.owner != ME && s.cities.Any((c) => c.x == u.x && c.y == u.y))).ToList();
        var cityHere = explored && !(hid != null && hid[i] != 0) ? s.cities.FirstOrDefault((c) => idx(s, c.x, c.y) == i) : null;
        if (sel?.kind == "unit")
        {
            var u = unitById(s, sel.id);
            if (u != null && u.owner == ME)
            {
                var foe = here.FirstOrDefault((e) => unitTargets.Contains(e.id));
                if (cityHere != null && cityTargets.Contains(cityHere.id))
                {
                    if (pendingCity == cityHere.id || quick) { doAttack(new Act { type = "attackCity", unit = u.id, city = cityHere.id }); return; }
                    clearPending(); pendingCity = cityHere.id; Sfx.tap(); refresh(); return;
                }
                if (foe != null)
                {
                    if (pendingUnit == foe.id || quick) { doAttack(new Act { type = "attack", unit = u.id, target = foe.id }); return; }
                    clearPending(); pendingUnit = foe.id; Sfx.tap(); refresh(); return;
                }
                if (moves != null && moves.ContainsKey(i))
                {
                    if (act(new Act { type = "move", unit = u.id, x = tx, y = ty })) refresh();
                    return;
                }
                // beyond this turn's reach: the way there and how many turns it takes; the same tile again sends the unit
                // (tiles holding the player's own units or city are picked as before, unless the tap is a quick one)
                bool ownHere = here.Any((e) => e.owner == ME) || cityHere?.owner == ME;
                if (myTurn() && u.carrier == null && explored && idx(s, u.x, u.y) != i && (quick || !ownHere))
                {
                    var plan = routeTo(s, u, tx, ty);
                    if (plan.why == null)
                    {
                        if (routeTile == i || quick) { sendTo(u, i); return; }
                        clearPending(); routeTile = i; Sfx.tap(); refresh(); return;
                    }
                    if (routeWaterWhy(plan.why)) { Sfx.tap(); routeTile = null; toast(plan.why); refresh(); return; }
                }
                // a tap within the unit's reach that it cannot go to, for a reason worth telling (the ocean, a full ship, no Sailing):
                // the reason, and the unit stays picked
                if (!quick && myTurn() && u.moves > 0 && cityHere == null && here.All((e) => e.owner == ME && unitDef(s, e).capacity > 0)
                    && distI(s, idx(s, u.x, u.y), i) <= Math.Max(1, Math.Ceiling(u.moves)) && idx(s, u.x, u.y) != i)
                {
                    string? why = moveBlock(s, u, i);
                    if (Y(why) && why != "Cannot move there") { Sfx.tap(); toast(why!); return; }
                }
            }
        }
        if (sel?.kind == "city")
        {
            var c = cityById(s, sel.id);
            var foe = here.FirstOrDefault((e) => unitTargets.Contains(e.id));
            if (c != null && foe != null)
            {
                if (pendingUnit == foe.id || quick) { doAttack(new Act { type = "strike", city = c.id, target = foe.id }); return; }
                clearPending(); pendingUnit = foe.id; pendingStrike = true; Sfx.tap(); refresh(); return;
            }
        }
        if (quick) return;
        Sfx.tap();
        if (cityHere != null && cityHere.owner == ME && sel?.kind == "city" && sel.id == cityHere.id) { openCity(cityHere.id); return; }
        // a second click on a rival's selected city opens their realm's sheet, as a second click on your own opens the city
        if (cityHere != null && cityHere.owner != ME && cityHere.owner != NEUTRAL && hasMet(s, ME, cityHere.owner) && sel?.kind == "city" && sel.id == cityHere.id) { openRivalSheet(cityHere.owner, cityHere.id); return; }
        var opts = new List<Sel>();
        foreach (var u in here.Where((x) => !isCivilian(x))) opts.Add(Sel.Unit(u.id));
        foreach (var u in here.Where((x) => isCivilian(x))) opts.Add(Sel.Unit(u.id));
        if (cityHere != null) opts.Add(Sel.City(cityHere.id));
        opts.Add(Sel.Tile(i));
        int at = -1;
        if (sel != null && selTile() == i) at = opts.FindIndex((o) => o.Same(sel));
        select(opts[(at + 1) % opts.Count]);
    }
    void doAttack(Act a)
    {
        if (act(a))
        {
            clearPending();
            if (sel?.kind == "unit" && unitById(s, sel.id) == null) sel = null;
            refresh();
        }
    }

    public void endTurn(bool anyway = false)
    {
        if (!myTurn()) return;
        var need = anyway ? null : nextNeed();
        if (need != null) { Sfx.tap(); need.Value.go(); return; }
        tutorial(4);
        sel = null; clearPending(); placing = null; casting = null;
        closeOverlay();
        try { applyAction(s, new Act { type = "endTurn" }); } catch (GameError e) { toast(e.Message); return; }
        Sfx.turn();
        sentryStack.Clear(); // access: the sentry's notices are for the turn they were seen in (MatchAccess.cs)
        startComputers();
    }

    // ---------- the computer players ----------
    void startComputers()
    {
        busy = true; skipAI = false; aiResume = 0; aiShown = -2;
        refresh();
    }
    /// One frame's worth of the computer players' moves (match.ts runComputers, which waits between paints instead).
    void stepComputers()
    {
        if (Now < aiResume) return;
        if (!(alive && !s.over && s.players[ME].alive && s.players[s.current].ai))
        {
            elBanner.Visible = false;
            busy = false;
            if (!alive) return;
            save(true);
            if (s.over || !s.players[ME].alive) { refresh(); finish(); return; }
            beginTurn();
            return;
        }
        int pid = s.current;
        if (aiShown != pid) { aiShown = pid; bannerLabel.Text = hasMet(s, ME, pid) ? T.match.thinking(raceName(pid)) : T.match.thinkingUnknown; elBanner.Visible = true; elBanner.Size = Vector2.Zero; }
        double t0 = Now;
        bool shown = false;
        while (alive && !s.over && s.current == pid && Now - t0 < AiBudgetMs)
        {
            Act a;
            try { a = Ai.aiNextAction(s); }
            catch (Exception e) { Fault("computer player", e); a = new Act { type = "endTurn" }; }
            var fx = damageBefore(a);
            bool watch = !skipAI && fx.units.Any((e) => vis[e.i] != 0);
            try { applyAction(s, a); }
            catch (Exception e)
            {
                if (e is not GameError) Fault($"computer player's {a.type}", e);
                applyAction(s, new Act { type = "endTurn" });
            }
            if (watch || fx.cities.Any((e) => vis[idx(s, e.c.x, e.c.y)] != 0)) { damageAfter(fx); shown = true; break; }
        }
        Map.Refresh();
        Sentry(); // access: enemies coming into view while the others move (MatchAccess.cs)
        aiResume = shown && !skipAI ? Now + (host.Fast ? 80 : 300) : 0;
    }
    void Fault(string where, Exception e) { Faults++; GD.PushError($"Meridian: {where} failed: {e}"); }

    /// The person's seat played by the computer, for unattended runs: every order goes through act(), as a button's would.
    void stepAutoplay()
    {
        if (!myTurn()) return;
        if (overlay.Visible) closeOverlay();
        double t0 = Now;
        for (int n = 0; n < 400 && myTurn() && Now - t0 < AiBudgetMs; n++)
        {
            Act a;
            try { a = Ai.aiNextAction(s); }
            catch (Exception e) { Fault("autoplay", e); a = new Act { type = "endTurn" }; }
            if (a.type == "endTurn" || !act(a)) { endTurn(true); break; }
        }
        if (myTurn()) refresh();
    }

    List<LogEntry> freshNews()
    {
        int at = seenLog != null ? s.log.IndexOf(seenLog) : -1;
        var fresh = s.log.Skip(at + 1).Where((l) => l.player == ME).ToList();
        seenLog = s.log.Count > 0 ? s.log[^1] : null;
        return fresh;
    }
    void beginTurn()
    {
        skipped.Clear();
        var news = freshNews();
        var alerts = news.Where((l) => l.alert).ToList(); var minor = news.Where((l) => !l.alert).ToList();
        if (!Autoplay)
        {
            if (alerts.Count > 0) Sfx.notify();
            else if (news.Any((l) => l.kind is "production" or "wonder" && l.text.Contains(" completed "))) Sfx.built();
            else if (s.turn > 1) Sfx.turnStart();
        }
        minor = minor.Where((l) => !Access.Muted.Contains(Access.KindOf(l.kind))).ToList(); // access: muted kinds stay quiet
        if (minor.Count > 0 && s.turn > 1) toast(string.Join(" · ", minor.Skip(Math.Max(0, minor.Count - 2)).Select((l) => l.text)));
        // show what rest and repairs gave back
        foreach (var u in s.units) if (u.owner == ME && u.healed is double hl && hl != 0) Map.AddEffect(idx(s, u.x, u.y), $"+{N(hl)}", "#7ddc6a");
        foreach (var c in s.cities) if (c.owner == ME && c.repaired is double rp && rp != 0) Map.AddEffect(idx(s, c.x, c.y), $"+{N(rp)}", "#7ddc6a", 150);
        runExplorers();
        runGotos();
        selectNext(false);
        refresh();
        ShowAlerts(alerts); // access: a sheet, a brief message or only the notification, as the setting "Big moments" says
        NoteNewCivics(news); ShowNewCivics(); // a new tradition: to the traditions tree, after any sheet above (TechPanel.cs)
    }
    void finish()
    {
        if (!alive) return;
        alive = false;
        saveAt = 0;
        finishAt = Now + 700;
        Map.Repaint();
    }

    // ---------- refreshing ----------
    /// Works out again everything that is shown, from the state. Called after every change, as on the page.
    public void refresh()
    {
        Map.Refresh();
        Sentry(); // access: enemies coming into view near the person's cities and units (MatchAccess.cs)
        var hid = hidden;
        moves = null; unitTargets = new HashSet<int>(); cityTargets = new HashSet<int>(); spots = null; spotsKind = null; worked = null;
        if (sel?.kind == "unit")
        {
            var u = unitById(s, sel.id);
            if (u == null || !canSeeUnit(s, ME, u)) sel = null;
            else if (u.owner == ME && myTurn())
            {
                moves = reachable(s, u);
                foreach (var e in s.units) if (e.owner != ME && !Y(attackBlock(s, u, e))) unitTargets.Add(e.id);
                foreach (var c in s.cities) if (c.owner != ME && !Y(cityAttackBlock(s, u, c)) && !(hid != null && hid[idx(s, c.x, c.y)] != 0)) cityTargets.Add(c.id);
            }
        }
        if (sel?.kind == "city")
        {
            var c = cityById(s, sel.id);
            if (c == null || (hid != null && hid[idx(s, c.x, c.y)] != 0)) sel = null;
            else if (c.owner == ME)
            {
                worked = new HashSet<int>(cityYields(s, c).worked);
                if (myTurn() && canStrike(c)) foreach (var e in s.units) if (!Y(strikeBlock(s, c, e))) unitTargets.Add(e.id);
            }
        }
        if (placing != null)
        {
            var c = cityById(s, placing.Value.city);
            if (c != null && placing.Value.type.StartsWith("wonder:")) { spots = new Dictionary<int, double>(); spotsKind = null; foreach (int i in wonderSpots(s, c, placing.Value.type[7..])) spots[i] = -1; }
            else if (c != null) { spots = new Dictionary<int, double>(); foreach (int i in quarterSpots(s, c, placing.Value.type)) { var qp = quarterPreview(s, c, placing.Value.type, i); spots[i] = qp.n; spotsKind = qp.key; } }
        }
        if (casting != null && placing == null)
        {
            spots = new Dictionary<int, double>();
            foreach (int i in DeepModels.CastTiles(s, ME, casting)) spots[i] = -1;
            if (spots.Count == 0) { casting = null; spots = null; }
        }
        // the way shown for the selected unit: a preview of where it was pointed, or its order under way
        routeShown = null;
        int? routeEnd = null; bool underWay = false;
        if (sel?.kind == "unit" && unitById(s, sel.id) is Unit ru && ru.owner == ME)
        {
            if (routeTile != null && myTurn())
            {
                var pl = routeTo(s, ru, routeTile.Value % s.w, routeTile.Value / s.w);
                if (pl.why == null) { routeShown = pl; routeEnd = routeTile; } else routeTile = null;
            }
            else if (ru.dest != null)
            {
                var pl = routeTo(s, ru, ru.dest.Value % s.w, ru.dest.Value / s.w);
                routeShown = pl.why == null ? pl : null; routeEnd = ru.dest; underWay = true;
            }
        }
        else routeTile = null;
        if (pendingUnit != null && !unitTargets.Contains(pendingUnit.Value)) clearPending();
        if (pendingCity != null && !cityTargets.Contains(pendingCity.Value)) clearPending();
        var v = Map.View;
        v.selected = selTile(); v.moves = moves; v.unitTargets = unitTargets; v.cityTargets = cityTargets; v.spots = spots; v.spotsKind = spotsKind; v.worked = worked;
        // panels: while the city panel is open the city's range is lit as well as the tiles it works
        if (moves == null && panelCity != null && overlay.Visible && cityById(s, panelCity.Value) is City rc && rc.owner == ME) v.moves = CityRange(rc);
        v.pending = pendingUnit != null || pendingCity != null ? new Pending { unit = pendingUnit, city = pendingCity } : null;
        v.blow = null;
        if (pendingCity != null && Selected is { kind: "unit" } bs && unitById(s, bs.id) is Unit bu && cityById(s, pendingCity.Value) is City bc)
        {
            var bp = previewCityAttack(s, bu, bc);
            v.blow = new CityBlow { city = bc.id, toWalls = bp.toWalls, toCity = bp.toDefender };
        }
        v.route = routeShown?.tiles; v.routeStops = routeShown?.stops; v.routeEnd = routeEnd; v.routeUnderWay = underWay;
        MapExtrasRefresh(); // ui-map: context lens, pins, minimap
        Map.Repaint();
        refreshBars();
        renderSheet();
        if (panelCity != null && overlay.Visible) renderCity();
    }

    /// One readout of the top bar: a picture, how much there is, and what a turn adds. Its name is in its tooltip.
    Control stat(string id, string label, double value, double? per = null)
    {
        bool yield = Icons.ICONS.ContainsKey(id);
        var line = Ui.Row(5, new IconView(id, 17, yield ? null : Ui.Ink2, !yield), Ui.Text(N(value), 15.5, Ui.Ink, 700, false, false));
        if (per != null) { var pt = Ui.Text(T.signed(per.Value), 12, per < 0 ? Ui.Warn : Ui.Good, 600, false, false); pt.SizeFlagsVertical = SizeFlags.ShrinkCenter; line.AddChild(pt); }
        line.Name = $"stat-{id}";
        line.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        // panels: the tooltip takes the readout apart by source (PanelsBreakdown.cs)
        return StatTip(line, id, label, value, per);
    }
    /// A stock of the top bar: how much is held, then what comes in and what is drawn each turn; red when it is running down or out.
    Control stockStat(string k, Player p, double inc, double draw)
    {
        double have = p.stock.Get(k, 0), left = stockTurnsLeft(have, inc, draw);
        bool empty = p.@short.Contains(k), down = inc * SUPPLY_EVERY < draw;
        var line = Ui.Row(5, new IconView(k, 17, empty ? Ui.Warn : Ui.Ink2, true), Ui.Text(N(have), 15.5, empty ? Ui.Warn : Ui.Ink, 700, false, false));
        var pt = Ui.Text(T.match.stockPer(inc, draw / SUPPLY_EVERY), 12, down ? Ui.Warn : Ui.Good, 600, false, false); pt.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        line.AddChild(pt);
        line.Name = $"stat-{k}"; line.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        // panels: where it comes in and what draws on it (PanelsBreakdown.cs)
        return StockTip(line, k, p, inc, draw);
    }
    void refreshBars()
    {
        var p = s.players[ME];
        var inc = income(s, ME);
        elTurn.Text = T.match.turn(AGES[age(s)], s.turn);
        var kids = new List<Control?> { stat("gold", T.match.gold, p.gold, inc.gold), stat("lore", T.match.lore, p.lore, inc.lore) };
        if (p.mana != 0 || inc.mana != 0 || p.race == "darkelves") kids.Add(stat("mana", T.match.mana, p.mana, inc.mana));
        // stocks: what is held, what comes in each turn, and what is drawn each turn
        var si = stockIncome(s, ME); var sd = stockDraw(s, ME);
        foreach (string k in STRATEGICS) if (p.stock.Get(k, 0) != 0 || si.Get(k, 0) != 0 || sd.Get(k, 0) != 0) kids.Add(stockStat(k, p, si.Get(k, 0), sd.Get(k, 0)));
        kids.Add(stat("fame", T.match.fame, fame(s, ME)));
        kids.Add(DreadMeter(DeepModels.Dread(s, ME)));
        if (inTurmoil(s, ME))
        {
            // the government is changing hands: how long it lasts, and in the tooltip what it costs meanwhile
            var pill = new PanelContainer { Name = "turmoil", SizeFlagsVertical = SizeFlags.ShrinkCenter };
            pill.AddThemeStyleboxOverride("panel", Ui.Box(new Color(Ui.Warn, 0.16f), Ui.Warn, 12, 1, 8, 2));
            pill.AddChild(Ui.Row(5, new IconView("turmoil", 14, Ui.Warn, true), Ui.Text(T.match.turmoilLeft(p.turmoilUntil!.Value - s.turn), 12.5, Ui.Warn, 700, false, false)));
            kids.Add(Ui.Tipped(pill, T.match.realm.turmoilNow(p.turmoilUntil.Value)));
        }
        if (RivalNearWin() is Control near) kids.Add(near);
        Ui.Fill(elStats, kids);
        RefreshRibbon(); // diplo

        // the two trees, side by side: research paid with lore, traditions with culture
        Tap treeBtn(bool trad)
        {
            string? cur = trad ? p.tradition : p.research;
            bool needs = !Y(cur) && (trad ? availableTraditions(s, ME).Count : availableTechs(s, ME).Count) > 0;
            double bank = trad ? p.culture : p.lore, per = Math.Max(1, trad ? inc.culture : inc.lore);
            double cost = Y(cur) ? (trad ? traditionCostFor(s, ME, cur!) : techCostFor(s, ME, cur!)) : 1;
            string name = Y(cur) ? (trad ? TRADITIONS[cur!].name : TECHS[cur!].name) : "";
            // compact: the bar holds both trees beside the end of turn, so the name of what is studied goes in the tooltip
            string text = Y(cur) ? T.match.turns(Math.Max(1, Math.Ceiling((cost - bank) / per))) : needs ? (trad ? T.match.chooseTrad : T.match.chooseTech) : (trad ? T.match.tradNone : T.match.techNone);
            bool nudge = needs && myTurn();
            var btn = new Tap(Ui.Face, nudge ? Ui.Lit : Ui.Edge, 10, 9, 4, nudge ? 2 : 1) { Name = trad ? "traditions" : "tech", Disabled = busy, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 0.8f, CustomMinimumSize = new Vector2(0, Ui.Px(48)), TooltipText = (Y(cur) ? name + "\n" : "") + (trad ? T.match.tip.traditions : T.match.tip.tech) };
            Color ink = nudge ? Ui.Lit : Ui.Ink;
            var head = Ui.Text((trad ? T.match.traditions : T.match.tech).ToUpperInvariant(), 10, Ui.Ink2, 600, false, false);
            var body = Ui.Clip(text, 13, ink, 700);
            var col = Ui.Col(0, head, body); col.Alignment = BoxContainer.AlignmentMode.Center; col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            if (Y(cur)) col.AddChild(Ui.Margin(new Bar(bank / Math.Max(1, cost), Ui.C(Icons.ICONS[trad ? "culture" : "lore"].color), 0, 4), 0, 2, 0, 0));
            string icon = Y(cur) ? (trad ? Icons.TRADITION_ICON.GetValueOrDefault(cur!, "records") : Icons.TECH_ICON.GetValueOrDefault(cur!, "flask")) : trad ? "records" : "flask";
            btn.AddChild(Ui.Row(7, new IconView(icon, 20, ink, true), col));
            btn.Pressed += trad ? openTraditions : openTech;
            Ui.Off(btn, busy);
            return btn;
        }
        var btnTech = treeBtn(false); var btnTrad = treeBtn(true);

        var list = myTurn() ? notes() : new List<Note>();
        btnNotes.Badge = list.Count > 0 ? list.Count.ToString() : null;
        btnNotes.Set("bell", null, list.Any((n) => n.blocking) ? "armed" : "plain");
        RefreshNotices(list);
        IntroduceContacts();
        ShowNewCivics();
        AskFates();

        var need = myTurn() ? nextNeed() : null;
        var btnEnd = Ui.Btn(need != null ? need.Value.label : T.match.endTurn, need != null ? "armed" : "bar-primary", () => endTurn(), "end-turn", need != null ? T.match.tip.endNeed : T.match.tip.end);
        btnEnd.CustomMinimumSize = new Vector2(0, Ui.Px(48)); btnEnd.AddThemeFontSizeOverride("font_size", Ui.Fs(14));
        btnEnd.SizeFlagsHorizontal = SizeFlags.ExpandFill; btnEnd.SizeFlagsStretchRatio = 1.25f; btnEnd.ClipText = true; btnEnd.Disabled = busy;
        Button? btnNext = null;
        if (need != null)
        {
            btnNext = Ui.Icon("skip", "end-anyway", T.match.tip.endAnyway, () => endTurn(true), null, "tile");
            btnNext.CustomMinimumSize = new Vector2(btnNext.CustomMinimumSize.X, Ui.Px(48)); btnNext.Disabled = busy;
        }
        Ui.Fill(bottomBar, new Control?[] { btnTech, btnTrad, btnNext, btnEnd });

        // the realm (and spells, once any is known), a divider, then the three lenses of the map
        var lensKids = new List<Control?> { Ui.Icon("realm", "realm", T.match.lensTip.realm, () => openRealm(), null, "round", "quiet") };
        var castable = DeepModels.Casting(s, ME, order); var spellTree = DeepModels.Spells(s, ME, order);
        if (castable.Spells.Count > 0 || spellTree.Open)
        {
            // with spells to cast: the list of them, which leads on to the tree; before any is studied: straight to the tree
            bool any = castable.Spells.Count > 0;
            var sp = Ui.Icon("spells", "spells", any ? T.deep.lensStudy(castable.Left) : T.deep.lensTree, () => { if (any && myTurn()) openSpells(); else openSpellTree(); }, null, "round", "quiet");
            sp.Badge = spellTree.Idle ? "!" : any ? N(castable.Left) : null;
            lensKids.Add(sp);
        }
        lensKids.AddRange(PanelsLensButtons()); // panels: Reports and the encyclopedia
        foreach (var b in lensKids) ((Button)b!).Disabled = busy;
        lensKids.Add(new ColorRect { Color = new Color(Ui.Trim, 0.6f), CustomMinimumSize = new Vector2(1, Ui.Px(24)), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
        // the eight lenses sit behind one button, which drops them as a grid under the tray (LensMenu.cs)
        lensKids.Add(LensMenuButton());
        Ui.Fill(elLens, lensKids);
        RefreshLensMenu();

        int step = host.Tutorial;
        if (step >= 0 && step < T.tutorial.Length && !busy && !ViewOnly) { hintLabel.Text = T.tutorial[step]; elHint.Visible = true; }
        else elHint.Visible = false;
    }

    static string strengthText(List<(string, double)> lines) => string.Join(", ", lines.Select((l, k) => k == 0 ? $"{l.Item1} {N(l.Item2)}" : $"{l.Item1} {T.signed(l.Item2)}"));
    IEnumerable<Control> previewBox(Preview pv, string targetName, Action go, string label)
    {
        string head = $"{targetName}: {(pv.toWalls > 0 ? T.match.previewWalls(pv.toWalls, pv.toAttacker) : T.match.preview(pv.toDefender, pv.toAttacker))}{(pv.kills ? $" · {(label == T.match.attack && pendingCity != null ? T.match.captures : T.match.kills)}" : "")}{(pv.dies ? $" · {T.match.dies}" : "")}";
        yield return Ui.Row(8, new IconView("attack", 18, Ui.Warn, true), Ui.Text(head, 15, Ui.Warn, 600));
        yield return Ui.Note($"{T.match.versus(pv.attStr, pv.defStr)} — {strengthText(pv.attLines)} / {strengthText(pv.defLines)}");
        yield return SheetRow(Ui.Icon(label == T.match.strike ? "strike" : "attack", "confirm-attack", T.match.tip.confirmAttack, go, label, "tile", "primary"),
            Ui.Icon("close", "cancel-attack", T.match.tip.cancelAttack, () => { clearPending(); refresh(); }, T.match.cancel, "tile"));
    }
    static Control SheetRow(params Control?[] kids) => Ui.Margin(Ui.Flow(kids), 0, 5, 0, 0);
    /// The head of the sheet: the picture of what is selected, its name and whose it is, and its figures in a row.
    static Control Head(string title, Control? tag, Portrait? picture = null, Control? figures = null)
    {
        var h3 = Ui.Clip(title, 18, Ui.Ink, 700); h3.AddThemeFontOverride("font", Ui.Font(700, true)); h3.TooltipText = title;
        if (tag != null) tag.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var col = Ui.Col(6, Ui.Row(8, h3, tag), figures);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill; col.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return Ui.Margin(Ui.Row(12, picture, col), 0, 0, 9, 2);
    }
    /// A figure of the selected thing: a picture, a number, and what they mean as a tooltip.
    static Control Fig(string icon, string text, string tip, Color? ink = null) => Ui.Chip(icon, text, tip, ink, 14, 15, !Icons.ICONS.ContainsKey(icon));
    /// Health or defences: a picture, a bar and the number.
    static Control Health(string icon, double have, double max, string tip)
    {
        double f = max > 0 ? have / max : 0;
        Color c = f > 0.6 ? Ui.Good : f > 0.3 ? Ui.Todo : Ui.Warn;
        return Ui.Tipped(Ui.Row(5, new IconView(icon, 15, c, true), new Bar(f, c, 62, 7), Ui.Text(N(have), 14, Ui.Ink, 600, false, false)), tip);
    }
    static HFlowContainer Figures(params Control?[] kids)
    {
        var f = Ui.Flow(kids);
        f.AddThemeConstantOverride("h_separation", Ui.Px(14)); f.AddThemeConstantOverride("v_separation", Ui.Px(4));
        return f;
    }
    (Color bg, Color ink) teamColours(int owner, string? neutral = null)
    {
        if (owner == NEUTRAL) return (Ui.C(neutral ?? "#8a8170"), Colors.White);
        var r = RACES[s.players[owner].race];
        return (Palette.PlayerColor(r.id), Palette.InkColor(r.id));
    }
    /// An order for the selected thing: a picture over a word, with a tooltip that says what it does.
    static IconButton Order(string glyph, string name, string label, string tip, Action press, string tone = "plain") => Ui.Icon(glyph, name, tip, press, label, "tile", tone);

    /// The sheet at the bottom: what is selected, what it can do.
    void renderSheet()
    {
        var kids = new List<Control?>();
        var p = s.players[ME];
        bool mine = myTurn();
        if (casting != null)
        {
            var d = DeepModels.Casting(s, ME, order).Find(casting);
            kids.Add(Ui.Row(8, new IconView(Icons.ForSpell(casting, d?.School), 18, Ui.Lit, true), Ui.Text(T.match.castHint(d?.Name ?? casting)))); if (d != null) kids.Add(Ui.Note(d.Desc));
            kids.Add(SheetRow(Order("close", "cancel-cast", T.match.cancel, T.match.tip.cancelCast, () => { casting = null; refresh(); })));
        }
        else if (placing != null)
        {
            bool wonderPlace = placing.Value.type.StartsWith("wonder:");
            string placeName = wonderPlace ? (WONDER_BY_ID.TryGetValue(placing.Value.type[7..], out var wd) && wd != null ? wd.name : GREAT_WORK.name) : QUARTERS[placing.Value.type].name;
            kids.Add(Ui.Row(8, new IconView(wonderPlace ? Icons.ForItem("wonder", placing.Value.type[7..]) : Icons.ForItem("quarter", placing.Value.type), 18, Ui.Lit, true), Ui.Text(wonderPlace ? T.match.city.placingWonder(placeName) : T.match.city.placing(placeName))));
            if (spots != null && spots.Count > 0 && spotsKind != null)
            {
                // what the numbers on the map count, and how far apart the best and the worst tile are
                bool isYield = Icons.ICONS.ContainsKey(spotsKind);
                kids.Add(Ui.Named(Ui.Row(8, new IconView(isYield ? spotsKind : "strength", 16, isYield ? null : Ui.Ink2, !isYield),
                    Ui.Text(T.match.city.placingRange(spots.Values.Min(), spots.Values.Max(), T.match.city.placingKey[spotsKind]), 13, Ui.Ink2)), "place-preview"));
            }
            kids.Add(SheetRow(Order("close", "cancel-place", T.match.cancel, T.match.tip.cancelPlace, () => { int id = placing!.Value.city; placing = null; openCity(id); })));
        }
        else if (sel == null)
        {
            kids.Add(Ui.Muted(T.match.idle));
            var log = s.log.Where((l) => l.player == ME).ToList();
            foreach (var l in log.Skip(Math.Max(0, log.Count - 3))) kids.Add(Ui.Text(l.text, 13, Ui.Ink2));
        }
        else if (sel.kind == "unit") unitSheet(kids, unitById(s, sel.id)!, p, mine);
        else if (sel.kind == "city") citySheet(kids, cityById(s, sel.id)!, mine);
        else tileSheet(kids, sel.id, p, mine);
        Ui.Fill(sheetScroll.Body, kids);
    }

    void unitSheet(List<Control?> kids, Unit u, Player p, bool mine)
    {
        var d = unitDef(s, u);
        string neutralColour = u.roams == "thrall" ? "#2a1838" : u.roams != null || s.tiles[idx(s, u.x, u.y)].lair ? "#6e3b22" : "#8a8170";
        var (tc, ti) = teamColours(u.owner, neutralColour);
        var figs = Figures(Health("heart", u.hp, 100, $"{T.match.hp} {N(u.hp)}/100"));
        if (d.cls != "civilian")
        {
            figs.AddChild(Fig("strength", N(d.strength + corpsStrength(u)), $"{T.match.strength} {N(d.strength + corpsStrength(u))}"));
            if (d.ranged > 0) figs.AddChild(Fig("ranged", N(d.ranged), T.match.tip.rangedFig(d.ranged, unitRange(s, u))));
        }
        if (u.owner == ME) figs.AddChild(Fig("moves", $"{N(u.moves)}/{N(u.embarked ? 3 : d.move + promoSum(u, "move"))}", T.match.moves, u.moves > 0 ? null : Ui.Ink2));
        if (u.fortified != 0 && d.cls != "civilian") figs.AddChild(Fig("fortify", $"+{N(u.fortified * 3)}", T.match.fortified(u.fortified * 3), Ui.Good));
        if (u.embarked) figs.AddChild(Fig("boats", T.match.embarked, T.match.embarked, Ui.Ink2));
        var carrier = carrierOf(s, u);
        if (carrier != null) figs.AddChild(Fig("boats", T.match.ship.aboardFig, T.match.ship.aboard(unitDef(s, carrier).name), Ui.Ink2));
        if (d.capacity > 0 && (u.owner == ME || canSeeUnit(s, ME, u))) { int n = cargoCount(s, u); figs.AddChild(Ui.Named(Fig("boats", T.match.ship.hold(n, d.capacity), T.match.ship.holdTip(n, d.capacity), n > 0 ? null : Ui.Ink2), "ship-hold")); }
        kids.Add(PediaLink(Head(u.corps == 2 ? T.match.army(d.name) : u.corps == 1 ? T.match.corps(d.name) : d.name, u.owner == NEUTRAL ? sideTag(unitSide(u), neutralColour) : raceTag(u.owner), new Portrait(Icons.ForItem("unit", u.type), tc, ti), figs), $"unit:{u.type}")); // panels: right-click for its page
        if (u.owner == ME && mine)
        {
            string? tip = u.carrier != null ? (u.moves > 0 ? T.match.status.aboard : T.match.status.aboardSpent)
                : u.resting ? null : u.asleep ? (u.guard ? T.match.status.guarding : T.match.status.asleep) : u.exploring ? T.match.exploring : u.dest != null ? T.match.go.underWayTip : u.moves <= 0 ? T.match.status.spent : skipped.Contains(u.id) ? T.match.status.skipped
                : u.type == "settler" ? T.match.status.settler : u.type == "builder" ? T.match.status.builder : T.match.status.orders;
            if (tip != null) kids.Add(Ui.Tip(tip, canAct(u) || (u.carrier != null && u.moves > 0), "unit-tip"));
        }
        if (d.capacity > 0 && u.owner == ME) kids.Add(cargoList(u, mine));
        var lacks = unitShort(s, u);
        if (lacks.Count > 0)
            kids.Add(Ui.Named(Ui.Row(7, new IconView("illsupplied", 16, Ui.Warn, true), Ui.Text(T.match.illSupplied(lacks.Select((k) => RESOURCE_NAME[k].ToLowerInvariant())), 13, Ui.Warn)), "unit-short"));
        if (u.owner == ME && u.hp < 100 && lacks.Count == 0) { var hl = unitHealing(s, u); kids.Add(Ui.Note((u.resting ? $"{T.match.resting} " : "") + T.match.heals(hl.amount, T.match.healWhere[hl.where]))); }
        if (u.owner == ME && d.cls != "civilian")
        {
            int lvl = levelEarned(u);
            kids.Add(Ui.Row(6, new IconView("star", 13, Ui.Ink2, true), Ui.Stats(T.match.xp(u.xp, lvl, lvl < XP_LEVELS.Count ? XP_LEVELS[lvl] : null) + (u.promos.Count > 0 ? $" · {string.Join(", ", u.promos.Select((id) => PROMO_BY_ID[id].name))}" : ""), Ui.Ink2)));
        }
        if (u.type == "builder" && u.owner == ME) kids.Add(Ui.Row(6, new IconView("builder", 13, Ui.Ink2, true), Ui.Stats(T.match.charges(u.charges ?? 0), Ui.Ink2)));
        if (d.hero && u.owner == ME) kids.Add(Ui.Stats(u.items != null && u.items.Count > 0 ? T.match.carries(u.items.Select((id) => $"{ARTIFACT_BY_ID[id].name} ({ARTIFACT_BY_ID[id].desc.ToLowerInvariant()})")) : T.match.noItems, Ui.Ink2));
        if (Y(d.note)) kids.Add(Ui.Note(d.note!));
        if (u.owner != ME && u.owner != NEUTRAL && !atWar(s, ME, u.owner)) kids.Add(Ui.Note(T.match.realm.atPeaceNote));
        if (!(u.owner == ME && mine)) return;

        var choices = promoChoices(s, u);
        if (pendingUnit != null)
        {
            var t = unitById(s, pendingUnit.Value)!;
            kids.AddRange(previewBox(previewAttack(s, u, t), unitDef(s, t).name, () => doAttack(new Act { type = "attack", unit = u.id, target = t.id }), T.match.attack));
            return;
        }
        if (pendingCity != null)
        {
            var c = cityById(s, pendingCity.Value)!;
            kids.AddRange(previewBox(previewCityAttack(s, u, c), c.name, () => doAttack(new Act { type = "attackCity", unit = u.id, city = c.id }), T.match.attack));
            return;
        }
        if (routeTile != null && routeShown != null)
        {
            int to = routeTile.Value;
            kids.Add(Ui.Named(Ui.Row(8, new IconView("route", 18, Ui.Lit, true), Ui.Text(T.match.go.preview(routeShown.turns), 15, Ui.Ink, 600)), "goto-preview"));
            kids.Add(SheetRow(Order("moves", "goto-confirm", T.match.go.moveHere, T.match.go.moveHereTip, () => sendTo(u, to), "primary"),
                Order("close", "goto-cancel", T.match.cancel, T.match.go.stopTip, () => { routeTile = null; Sfx.tap(); refresh(); })));
            return;
        }
        if (u.dest != null)
        {
            int to = u.dest.Value;
            var tt = s.tiles[to];
            var dc = cityAtI(s, to);
            string place = dc != null ? dc.name : T.match.go.place(T.match.terrain[tt.terrain], to % s.w, to / s.w);
            kids.Add(Ui.Named(Ui.Row(8, new IconView("route", 18, Ui.Lit, true), Ui.Text(T.match.go.underWay(place, routeShown?.turns ?? 0), 15, Ui.Ink, 600),
                Order("stop", "goto-stop", T.match.go.stop, T.match.go.stopTip, () => { if (act(new Act { type = "goto", unit = u.id, on = false })) refresh(); }, "armed")), "goto-line"));
        }
        if (choices.Count > 0)
        {
            var strip = Ui.Flow();
            foreach (var c in choices)
            {
                var chip = new Tap(Ui.Face, Ui.Lit, 10, 10, 5) { Name = $"promo-{c.id}" };
                chip.AddChild(Ui.Row(8, new IconView(c.tier == 3 ? "star" : "promote", 18, Ui.Lit, true), Ui.Col(0, Ui.Text(c.name, 13.5, Ui.Ink, 700, false, false), Ui.Text(c.desc, 11.5, Ui.Ink2, 400, false, false))));
                chip.Pressed += () => { if (act(new Act { type = "promote", unit = u.id, promo = c.id })) refresh(); };
                strip.AddChild(chip);
            }
            kids.Add(Ui.Margin(Ui.Col(4, Ui.Text(T.match.promoteLevel(u.promos.Count + 1).ToUpperInvariant(), 11, Ui.Trim, 600), strip), 0, 4, 0, 2));
        }
        var row = new List<Control?>();
        if (u.type == "settler")
        {
            string? prob = u.moves <= 0 ? T.match.noMoves : foundBlock(s, ME, u.x, u.y);
            row.Add(Ui.Off(Order("found", "found-city", T.match.found, Y(prob) ? prob! : T.match.tip.found, () =>
            {
                if (Y(prob)) { toast(prob!); return; }
                int at = idx(s, u.x, u.y);
                if (act(new Act { type = "found", unit = u.id })) { var c2 = s.cities.FirstOrDefault((c) => idx(s, c.x, c.y) == at); sel = c2 != null ? Sel.City(c2.id) : null; refresh(); }
            }, "primary"), Y(prob)));
        }
        if (u.type == "builder")
        {
            var jobs = u.moves > 0 ? jobsHere(s, u) : new List<string>();
            foreach (string j in jobs)
            {
                string jn = T.match.job.TryGetValue(j, out var jt) ? jt : IMPROVEMENTS[j].name;
                string jtip = IMPROVEMENTS.TryGetValue(j, out var imp) ? T.match.tip.improve(imp.name, YIELDS.Where((k) => imp.yields.Get(k, 0) != 0).Select((k) => $"+{N(imp.yields[k])} {T.match.yieldName[k].ToLowerInvariant()}")) : T.match.tip.jobs[j];
                row.Add(Order(j == "clear" ? "clear" : Icons.Has(j) ? j : "builder", $"job-{j}", jn, jtip, () => { if (act(new Act { type = "work", unit = u.id, job = j })) { if (unitById(s, u.id) == null) sel = null; refresh(); } }, "primary"));
            }
            if (jobs.Count == 0 && u.moves > 0) kids.Add(Ui.Note(T.match.builderHint));
        }
        // join a unit of the same type beside it, to make a corps or an army
        var join = s.units.Where((o) => mergeBlock(s, u, o) == null).OrderByDescending((o) => o.corps).FirstOrDefault();
        if (join != null)
            row.Add(Order("people", "merge", join.corps == 1 ? T.match.act.army : T.match.act.corps, T.match.tip.merge(unitDef(s, join).name, join.corps == 1), () =>
            {
                if (act(new Act { type = "merge", unit = u.id, target = join.id })) { sel = Sel.Unit(join.id); refresh(); }
            }, "primary"));
        if (!Y(pillageBlock(s, u))) row.Add(Order("pillage", "pillage", T.match.pillage, T.match.tip.pillage, () => { if (act(new Act { type = "pillage", unit = u.id })) refresh(); }));
        var next = d.upgradesTo != null && !isCivilian(u) ? unitDefFor(p.race, d.upgradesTo) : null;
        string? up = next != null ? upgradeBlock(s, u) : null;
        if (d.upgradesTo != null && next != null && (!Y(next.tech) || p.techs.Contains(next.tech!)))
            row.Add(Ui.Off(Order("upgrade", "upgrade", T.match.act.upgrade, T.match.upgrade(next.name, upgradeCost(s, u) ?? 0) + (Y(up) ? $" — {up}" : ""), () => { if (Y(up)) { toast(up!); return; } if (act(new Act { type = "upgrade", unit = u.id })) refresh(); }), Y(up)));
        if (carrier != null) row.Add(Order("boats", "to-ship", T.match.ship.toShip, T.match.ship.toShipTip, () => { Sfx.tap(); select(Sel.Unit(carrier.id)); }));
        if (!isCivilian(u) && carrier == null)
            row.Add(Order(u.exploring ? "stop" : "explore", "explore", u.exploring ? T.match.act.stopExplore : T.match.explore, u.exploring ? T.match.stopExplore : T.match.tip.explore, () =>
            {
                if (!act(new Act { type = "explore", unit = u.id, on = !u.exploring })) return;
                if (u.exploring) { runExplorers(); selectNext(true); } else refresh();
            }, u.exploring ? "armed" : "plain"));
        if (u.hp < 100 && !u.resting && carrier == null) row.Add(Order("rest", "rest", T.match.rest(unitHealing(s, u).amount), T.match.tip.rest, () => { if (act(new Act { type = "rest", unit = u.id })) selectNext(true); }));
        if (u.asleep) row.Add(Order("wake", "wake", T.match.wake, T.match.tip.wake, () => { if (act(new Act { type = "wake", unit = u.id })) refresh(); }));
        else if (!isCivilian(u) && carrier == null) row.Add(Order("fortify", "fortify", T.match.fortify, T.match.tip.fortify, () => sleepUnit(u, true)));
        if (!u.asleep) row.Add(Order("sleep", "sleep", T.match.sleep, T.match.tip.sleep, () => sleepUnit(u)));
        if (canAct(u)) row.Add(Order("skip", "skip-unit", T.match.act.skip, T.match.tip.skip, () => { hold(u); selectNext(true); }));
        row.Add(swapButton());
        row.Add(Ui.ConfirmIcon("disband", "disband", T.match.tip.disband, T.match.disband, T.match.act.confirm, () => { if (act(new Act { type = "disband", unit = u.id })) { sel = null; refresh(); } }));
        kids.Add(SheetRow(row.ToArray()));
    }

    /// A ship's hold: each unit aboard, to pick it, and to land it (picked, its landing tiles light up beside the ship).
    Control cargoList(Unit ship, bool mine)
    {
        var cargo = cargoOf(s, ship);
        if (cargo.Count == 0) return Ui.Named(Ui.Note(T.match.ship.empty), "cargo-empty");
        var col = Ui.Col(4, Ui.Text(T.match.ship.cargo.ToUpperInvariant(), 11, Ui.Trim, 600));
        int k = 0;
        foreach (var c in cargo)
        {
            var cd = unitDef(s, c);
            var (tc, ti) = teamColours(c.owner);
            var chip = new Tap(Ui.Face, Ui.Lit, 10, 8, 5) { Name = $"cargo-{k}", TooltipText = T.match.ship.pick };
            var info = Ui.Col(0, Ui.Text(cd.name, 13.5, Ui.Ink, 700, false, false),
                Ui.Text($"{T.match.hp} {N(c.hp)} · {T.match.moves} {N(c.moves)}/{N(cd.move + promoSum(c, "move"))}", 11.5, Ui.Ink2, 400, false, false));
            info.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var line = Ui.Row(8, new Portrait(Icons.ForItem("unit", c.type), tc, ti, 30), info);
            chip.AddChild(line);
            var picked = c;
            chip.Pressed += () => { Sfx.tap(); select(Sel.Unit(picked.id)); };
            Control? land = null;
            if (mine)
            {
                bool can = c.moves > 0 && reachable(s, c).Count > 0;
                string tip = c.moves <= 0 ? T.match.ship.spentLand : can ? T.match.ship.landTip : T.match.ship.noLanding;
                land = Ui.Off(Order("land", $"land-{k}", T.match.ship.land, tip, () => { if (!can) { toast(tip); return; } Sfx.tap(); select(Sel.Unit(picked.id)); }, "primary"), !can);
            }
            var row = Ui.Row(8, chip, land);
            chip.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            col.AddChild(row);
            k++;
        }
        return Ui.Named(Ui.Margin(col, 0, 4, 0, 2), "cargo-list");
    }

    string defences(City c) => T.match.cityHealth(c.hp, cityMaxHp(c)) + (c.owner == ME && c.hp < cityMaxHp(c) ? $" ({(underAttack(s, c) ? T.match.noRepairs : T.match.repairs(cityRepair(s, c)))})" : "");
    /// The picture of what a city is making, with how far along it is.
    Control makingRow(City c)
    {
        var item = c.queue[0];
        double cost = itemCost(s, c, item), have = c.progress.Get(itemKey(item), 0);
        var mk = making(c);
        return Ui.Named(Ui.Meter(Icons.ForItem(item.kind, item.id), T.match.status.cityMaking(mk.name!, mk.turns == null ? T.match.city.waiting : T.match.turns(mk.turns.Value)), have / Math.Max(1, cost), Ui.C(Icons.ICONS["production"].color), null, T.match.city.progress(have, cost)), "city-tip");
    }

    void citySheet(List<Control?> kids, City c, bool mine)
    {
        bool seen = c.owner == ME || vis[idx(s, c.x, c.y)] != 0;
        var (tc, ti) = c.dark ? (Ui.C("#2a1838"), Colors.White) : teamColours(c.owner);
        double str = cityStrength(s, c).Sum((l) => l.Item2);
        HFlowContainer? figs = null;
        if (seen)
        {
            figs = Figures(Health("shield", c.hp, cityMaxHp(c), defences(c)), wallMaxHp(s, c) > 0 ? Health("walls", c.walls, wallMaxHp(s, c), T.match.wallHealth(c.walls, wallMaxHp(s, c))) : null, Fig("strength", N(str), T.match.cityStrength(str)), Fig("people", N(c.size), $"{T.match.size} {c.size}"));
            if (c.capital) figs.AddChild(Fig("star", T.match.capital, T.match.capital, Ui.Lit));
        }
        kids.Add(Head(c.name, c.dark ? sideTag(T.match.shadow, "#2a1838") : raceTag(c.owner), new Portrait("city", tc, ti), figs));
        if (c.dark) kids.Add(Ui.Note(T.match.citadelNote));
        if (c.state != null && c.owner == NEUTRAL)
        {
            var k = STATE_KINDS[c.state.kind];
            kids.Add(Ui.Note(T.match.realm.stateNote(k.name, k.friend, k.ally)));
            if (c.state.met.Contains(ME))
            {
                string? why = giftBlock(s, ME, c);
                kids.Add(Ui.Stats($"{T.match.realm.influence(c.state.influence[ME])} · {T.match.realm.standing[standing(s, c, ME)]}"));
                kids.Add(SheetRow(Ui.Off(Order("gift", "gift", T.match.realm.gift(giftCost(age(s)), giftInfluence(s, ME)), Y(why) ? why! : T.match.tip.gift, () => { if (!mine) return; if (Y(why)) { toast(why!); return; } if (act(new Act { type = "gift", city = c.id })) refresh(); }), Y(why))));
            }
            else kids.Add(Ui.Muted(T.match.realm.notMet));
        }
        else if (c.owner != ME && c.owner != NEUTRAL)
        {
            kids.Add(Ui.Note(atWar(s, ME, c.owner) ? T.match.realm.atWarNote : T.match.realm.atPeaceNote));
            // a siege: whose, and how long until it gives itself up
            if (c.siege is int sg && sg > 0)
                kids.Add(Ui.Named(Ui.Text(c.siegeBy == ME ? T.siege.panelBesieging(sg, Math.Max(0, surrenderAfter(c) - sg)) : T.siege.panelBesieged(sg, c.siegeBy is int b ? knownName(s, ME, b) : "?"), 12.5, Ui.Warn, 600), "rival-siege"));
            // their realm's sheet: war, peace, envoys and deals without going through the Realm panel
            if (hasMet(s, ME, c.owner)) { int owner = c.owner, cid = c.id; kids.Add(SheetRow(Order("people", $"rival-sheet-{owner}", T.diplo.rivalOpen, T.diplo.rivalOpenTip, () => openRivalSheet(owner, cid)))); }
        }
        if (c.owner != ME && vis[idx(s, c.x, c.y)] == 0) kids.Add(Ui.Note(T.match.lastSeen));
        if (c.owner != ME) return;

        var y = cityYields(s, c).total;
        var yrow = Figures(); yrow.Name = "city-yields";
        foreach (string k in YIELDS.Where((q) => y.Get(q, 0) != 0)) yrow.AddChild(Fig(k, N(y[k]), T.match.yieldName[k]));
        kids.Add(Ui.Margin(yrow, 0, 2, 0, 2));
        if (pendingStrike && pendingUnit != null)
        {
            var t = unitById(s, pendingUnit.Value)!;
            kids.AddRange(previewBox(previewStrike(s, c, t), unitDef(s, t).name, () => doAttack(new Act { type = "strike", city = c.id, target = t.id }), T.match.strike));
            return;
        }
        if (c.queue.Count == 0) kids.Add(Ui.Tip(T.match.status.cityIdle, true, "city-tip"));
        else kids.Add(makingRow(c));
        if (unitTargets.Count > 0) kids.Add(Ui.Tip(T.match.status.cityStrike, true));
        kids.Add(SheetRow(Order("city", "open-city", T.match.manage, T.match.tip.manage, () => openCity(c.id), "primary"), swapButton()));
    }

    void tileSheet(List<Control?> kids, int i, Player p, bool mine)
    {
        if (p.explored[i] == 0) { kids.Add(Ui.Muted(T.match.unexplored)); return; }
        var t = s.tiles[i];
        bool concealed = hidden != null && hidden[i] != 0;
        var seenTile = concealed ? new Tile { terrain = t.terrain, hills = t.hills, feature = t.feature, river = t.river, resource = t.resource, road = t.road, pillaged = t.pillaged, city = t.city, ruin = t.ruin, lair = t.lair } : t;
        var y = concealed ? tileYield(s, ME, seenTile) : tileYieldAt(s, ME, i);
        string? res = t.resource != null && resourceVisible(s, ME, t) ? RESOURCE_NAME[t.resource] : null;
        string name = string.Join(" · ", new[] { t.volcano ? T.match.volcano : T.match.terrain[t.terrain], t.hills ? T.match.hills : null, t.feature != null ? T.match.feature[t.feature] : null, res }.Where((x) => Y(x)));
        var yrow = Figures(); yrow.Name = "tile-yields";
        foreach (string k in YIELDS.Where((q) => y.Get(q, 0) != 0)) yrow.AddChild(Fig(k, N(y[k]), T.match.yieldName[k]));
        if (yrow.GetChildCount() == 0) yrow.AddChild(Ui.Text(T.match.tileYield(Array.Empty<string>()), 13, Ui.Ink2, 400, false, false));
        kids.Add(PediaLink(Head(name, null, null, yrow), res != null ? $"res:{t.resource}" : t.feature != null ? $"feature:{t.feature}" : $"terrain:{t.terrain}")); // panels: right-click for its page
        if (res != null && t.resource != null) kids.Add(Ui.Row(8, new BadgeView(t.resource, MapRender.RES_COLOR[RESOURCE_KIND[t.resource]]), Ui.Note(T.match.key.resource(RESOURCE_NAME[t.resource], T.match.key.kind[RESOURCE_KIND[t.resource]], IMPROVEMENTS[RESOURCE_IMPROVEMENT[t.resource]].name))));
        string? biome = t.volcano ? "volcano" : t.feature != null && T.match.biomeNote.ContainsKey(t.feature) ? t.feature : T.match.biomeNote.ContainsKey(t.terrain) ? t.terrain : null;
        if (biome != null) kids.Add(Ui.Note(T.match.biomeNote[biome]));
        if (t.ruin) kids.Add(Ui.Note(T.match.ruinNote));
        if (t.lair) kids.Add(Ui.Note(T.match.lairNote));
        int? o = concealed ? null : tileOwner(s, t);
        var extra = new[]
        {
            t.river ? T.match.river : null, t.road ? T.match.road : null,
            t.improvement != null && !concealed ? $"{IMPROVEMENTS[t.improvement].name}{(t.pillaged ? $" ({T.match.pillaged})" : "")}" : null,
            t.quarter != null && !concealed ? $"{QUARTERS[t.quarter].name}{(t.pillaged ? $" ({T.match.pillaged})" : "")}" : null,
            o == null ? T.match.unowned : T.match.owner(raceName(o.Value)),
        }.Where((x) => Y(x));
        kids.Add(Ui.Stats(string.Join(" · ", extra), Ui.Ink2));
        if (mine && t.city == null)
        {
            int x = i % s.w, ty = i / s.w;
            var buyer = Js.Sorted(s.cities.Where((c) => c.owner == ME && !Y(claimBlock(s, c, x, ty))), (a, b) => tilePrice(s, a, i) - tilePrice(s, b, i)).FirstOrDefault();
            if (buyer != null)
            {
                var buy = new Act { type = "buyTile", city = buyer.id, x = x, y = ty };
                string? why = canDo(s, buy);
                kids.Add(SheetRow(Ui.Off(Order("buytile", "buy-tile", T.match.buyTile(tilePrice(s, buyer, i)), Y(why) ? why! : T.match.tip.buyTile(buyer.name), () => { if (Y(why)) { toast(why!); return; } if (act(buy)) refresh(); }), Y(why))));
            }
        }
    }

    // ---------- keys ----------
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey k || !k.Pressed || k.Echo || !alive) return;
        if (GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit) return;
        // access: keys go through the key table (Keys.cs), which the person can change; Alt+Enter is left to the window
        if (k.AltPressed) return;
        if (!PressChord(Keys.Chord(k))) return;
        GetViewport().SetInputAsHandled();
    }
    /// What a key does (match.ts onKey), through the key table. Returns false for keys the screen does not use.
    public bool PressKey(Key key, bool shift = false) => PressChord(Keys.Chord(key, shift));

    // ---------- for tests: reach the same handlers a person would ----------
    /// Opens a panel by name: city | tech | spells | spelltree | dread | realm | notes | key | menu | news.
    public void Open(string panel)
    {
        switch (panel)
        {
            case "city": { var c = (sel?.kind == "city" ? cityById(s, sel.id) : null) ?? s.cities.FirstOrDefault((x) => x.owner == ME && x.capital) ?? s.cities.FirstOrDefault((x) => x.owner == ME); if (c != null) { centre(c.x, c.y); openCity(c.id); } break; }
            case "tech": openTech(); break;
            case "traditions": openTraditions(); break;
            case "spells": openSpells(); break;
            case "spelltree": openSpellTree(); break;
            case "intro": { var o = s.players.FirstOrDefault((q) => q.id != ME && q.alive); if (o != null) openIntro(o.id); break; }
            case "dread": openDread(); break;
            case "realm": openRealm(); break;
            case "realm-government": openRealm(false, "government"); break;
            case "realm-diplomacy": openRealm(false, "diplomacy"); break;
            case "realm-trade": openRealm(false, "trade"); break;
            case "notes": openNotes(); break;
            case "key": openKey(); break;
            case "keys": openKeysOverlay(); break; // access: the key overlay (F1)
            case "menu": openMenu(); break;
            case "news": { var mine = s.log.Where((l) => l.player == ME).ToList(); var alerts = mine.Where((l) => l.alert).ToList(); openNews((alerts.Count > 0 ? alerts : mine).TakeLast(4).ToList()); break; }
            case "none": closeOverlay(); refresh(); break;
            // panels
            case "reports": openReports(); break;
            case "pedia": openPedia(); break;
        }
    }
    /// Selects the player's first unit or city (and looks at it), or nothing.
    public void SelectFirst(string kind)
    {
        if (kind == "unit") { var u = s.units.FirstOrDefault(canAct) ?? s.units.FirstOrDefault((x) => x.owner == ME); if (u != null) { centre(u.x, u.y); select(Sel.Unit(u.id)); } }
        else if (kind == "city") { var c = s.cities.FirstOrDefault((x) => x.owner == ME && x.capital) ?? s.cities.FirstOrDefault((x) => x.owner == ME); if (c != null) { centre(c.x, c.y); select(Sel.City(c.id)); } }
        else if (kind.StartsWith("rival-") && int.TryParse(kind[6..], out int rid)) { var c = s.cities.FirstOrDefault((x) => x.owner == rid && x.capital) ?? s.cities.FirstOrDefault((x) => x.owner == rid); if (c != null) { centre(c.x, c.y); select(Sel.City(c.id)); } }
        else select(null);
    }
    /// Clicks the tile of what is selected, as a second click on it would: for tests.
    public void TapSelected() { if (sel?.kind == "city" && cityById(s, sel.id) is City c) onTap(c.x, c.y, false); else if (sel?.kind == "unit" && unitById(s, sel.id) is Unit u) onTap(u.x, u.y, false); }
    public void SelectCity(int id) { var c = cityById(s, id); if (c != null) { centre(c.x, c.y); select(Sel.City(id)); } }
    public void SelectUnit(int id) { var u = unitById(s, id); if (u != null) { centre(u.x, u.y); select(Sel.Unit(id)); } }
    public Sel? Selected => sel;
    /// What the bell lists just now (a blocking one is marked): for tests.
    public IEnumerable<string> NoteTexts() => notes().Select((n) => (n.blocking ? "[blocks] " : "") + n.text);
    public IReadOnlyDictionary<int, double>? Moves => moves;
    public IReadOnlyCollection<int> UnitTargets => unitTargets;
    public IReadOnlyCollection<int> CityTargets => cityTargets;
    public IReadOnlyDictionary<int, double>? Spots => spots;
    /// The way shown for the selected unit, and the tile a preview points at: for tests.
    public RoutePlan? RouteShown => routeShown;
    public int? RouteTile => routeTile;
    /// Runs the start-of-turn moves of units under orders again: for tests.
    public void RunGotos() { runGotos(); refresh(); }
    /// Presses the control with a name (the ids of the web page: found-city, end-turn, build-warrior, tech-bronze ...).
    public bool PressId(string id) => Ui.Press(FindChild(id, true, false));
}
