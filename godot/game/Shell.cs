// Port of src/ui/main.ts: everything around a match. Title and menu, new game, the races and the stand-in store, settings and
// the result of a match, as Godot controls built in code and laid out for a desktop window (the web pages are one phone-wide
// column; here the same parts sit side by side where there is room). Names of controls are the ids of the web page.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using Engine = Meridian.Core.Engine;

namespace Meridian.Game;

public partial class Shell : Control
{
    readonly Main main;
    readonly IKeyValue kv;
    public Profile profile;
    public readonly IStore store;
    /// title | new | store | settings | result: the page on screen (for tests).
    public string Screen { get; private set; } = "";
    /// The last thing a flash said: for tests.
    public string? LastFlash { get; private set; }
    /// New matches use this seed instead of the clock (`--newseed=N`), so scripted runs can be repeated.
    public long? FixedSeed;

    Control pageHost = null!; TextureRect bg = null!; EmberBackdrop? embers;
    Control? modal; Action? modalYes, modalNo;
    PanelContainer toast = null!; Label toastLabel = null!; ulong toastToken;
    Action? onBack, onEnter;

    public Shell(Main main, IKeyValue kv, Profile profile)
    {
        this.main = main; this.kv = kv; this.profile = profile;
        store = new StandInStore(() => this.profile.owned, (o) => { this.profile.owned = o; persist(); }, confirmPurchase);
        Name = "Shell";
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = Ui.MakeTheme();
    }
#pragma warning disable CS8618
    public Shell() { } // for the engine only
#pragma warning restore CS8618

    void persist() => Profiles.saveProfile(kv, profile);
    static string N(double n) => Js.Str(n);

    public override void _Ready()
    {
        // the page's background: radial-gradient(120% 80% at 50% 0%, #24393b 0%, #141d1e 70%)
        var grad = new Gradient { Offsets = new[] { 0f, 0.72f }, Colors = new[] { Ui.Glow, Ui.Paper2 } };
        bg = new TextureRect
        {
            Name = "background", StretchMode = TextureRect.StretchModeEnum.Scale, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore,
            Texture = new GradientTexture2D { Gradient = grad, Width = 128, Height = 128, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0), FillTo = new Vector2(0.5f, 1.1f) },
        };
        bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(bg);
        embers = new EmberBackdrop { Name = "embers", Visible = Ui.Grim };
        embers.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(embers);
        pageHost = new Control { Name = "pages", MouseFilter = MouseFilterEnum.Ignore };
        pageHost.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(pageHost);

        toastLabel = Ui.Text("", 13.5, Ui.Paper, 400, false, false);
        toastLabel.AddThemeColorOverride("font_color", Ui.Ink);
        toast = new PanelContainer { Name = "flash", Visible = false, MouseFilter = MouseFilterEnum.Ignore, ZIndex = 5 };
        toast.AddThemeStyleboxOverride("panel", Ui.Frame("well", new Color(Ui.Well, 0.95f), Ui.Trim, Ui.Grim ? 8 : 18, 1, 16, 8));
        toast.AddChild(toastLabel);
        AddChild(toast);
    }
    public override void _Process(double delta)
    {
        if (!toast.Visible) return;
        var ts = toast.GetCombinedMinimumSize();
        toast.Size = ts; toast.Position = new Vector2((float)Math.Round((Size.X - ts.X) / 2), Size.Y - ts.Y - Ui.Px(60));
    }

    /// Puts on the theme a page is to be built in (null: the neutral one of the menus) and repaints what outlives the pages.
    void wear(string? race)
    {
        var before = Ui.Cur;
        Ui.UseTheme(race);
        if (Ui.Cur != before || Theme == null) Restyle(false);
    }
    /// The world's mood or the theme changed: the background and the theme are made again, and (for a mood) the page on screen.
    public void Restyle(bool rebuild = true)
    {
        if (bg?.Texture is GradientTexture2D g) g.Gradient = new Gradient { Offsets = new[] { 0f, 0.72f }, Colors = new[] { Ui.Glow, Ui.Paper2 } };
        Theme = Ui.MakeTheme();
        if (embers != null) embers.Visible = Ui.Grim;
        toast.AddThemeStyleboxOverride("panel", Ui.Frame("well", new Color(Ui.Well, 0.95f), Ui.Trim, Ui.Grim ? 8 : 18, 1, 16, 8));
        toastLabel.AddThemeColorOverride("font_color", Ui.Ink);
        if (!Visible || !rebuild) return;
        switch (Screen) { case "settings": settings(); break; case "title": home(); break; case "keys": keysPage(); break; }
    }
    /// Drops the page on screen (a match is about to cover it).
    public void Clear() { closeModal(false); Ui.Clear(pageHost); Screen = ""; onBack = null; onEnter = null; }

    // ---------- small parts ----------
    public void flash(string text)
    {
        LastFlash = text;
        toastLabel.Text = text; toast.Visible = true; toast.Size = Vector2.Zero;
        ulong mine = ++toastToken;
        GetTree().CreateTimer(2.2).Timeout += () => { if (IsInstanceValid(this) && mine == toastToken) toast.Visible = false; };
    }
    /// Replaces what is on screen with a page: a column of `width` (CSS pixels) in the middle of the window, scrolling if it is too tall.
    void page(string name, double width, bool middle, Action? back, Action? enter, params Control?[] kids)
    {
        closeModal(false);
        Ui.Clear(pageHost);
        Screen = name; onBack = back; onEnter = enter;
        var scroll = new ScrollContainer { Name = $"page-{name}", HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = false };
        scroll.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var col = Ui.Col(0, kids);
        col.CustomMinimumSize = new Vector2(Ui.Px(width), 0);
        col.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        col.SizeFlagsVertical = middle ? SizeFlags.ShrinkCenter : SizeFlags.ShrinkBegin;
        var m = Ui.Margin(col, 16, middle ? 16 : 22, 16, 18);
        m.SizeFlagsHorizontal = SizeFlags.ExpandFill; m.SizeFlagsVertical = SizeFlags.ExpandFill;
        scroll.AddChild(m);
        pageHost.AddChild(scroll);
    }
    Control header(string title, Action back)
    {
        var b = Ui.Icon("back", "back", T.backTip, () => { Sfx.tap(); back(); }, null, "big");
        b.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var h = Ui.Text(title, 24, Ui.Lit, 700, true, false);
        h.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return Ui.Margin(Ui.Col(6, Ui.Row(12, b, h), new Ornament()), 0, 0, 0, 12);
    }
    static Label mid(string text, double px, Color color, int weight = 400, bool serif = false)
    {
        var l = Ui.Text(text, px, color, weight, serif);
        l.HorizontalAlignment = HorizontalAlignment.Center;
        return l;
    }
    static Control starRow(int n, Color ink)
    {
        var row = Ui.Row(1);
        for (int i = 0; i < 3; i++) row.AddChild(new IconView("star", 16, new Color(ink, i < n ? 1 : 0.3f), true));
        row.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return row;
    }
    static PanelContainer card(Color bg, Color border, int radius, int padX, int padY, Control kid, int borderWidth = 1)
    {
        var c = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        c.AddThemeStyleboxOverride("panel", Ui.Grim && bg == Ui.PanelBg ? Ui.Frame("panel", bg, border, radius, borderWidth, padX, padY, 18) : Ui.Frame("plate", bg, border, radius, borderWidth, padX, padY));
        c.AddChild(kid);
        return c;
    }

    // ---------- the stand-in purchase sheet ----------
    void showModal(Control body, Action yes, Action no)
    {
        closeModal(false);
        var dim = new ColorRect { Name = "modal", Color = new Color(4 / 255f, 8 / 255f, 9 / 255f, 0.66f), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var centre = new CenterContainer();
        centre.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var panel = card(Ui.PanelBg, Ui.Trim, 14, 20, 18, body);
        panel.CustomMinimumSize = new Vector2(Ui.Px(440), 0);
        centre.AddChild(panel); dim.AddChild(centre);
        modal = dim; modalYes = yes; modalNo = no;
        AddChild(dim);
        MoveChild(toast, -1);
    }
    void closeModal(bool answer = true)
    {
        if (modal == null) return;
        var no = modalNo;
        RemoveChild(modal); modal.QueueFree(); modal = null; modalYes = null; modalNo = null;
        // a sheet swept away by a change of page counts as cancelled
        if (!answer) no?.Invoke();
    }
    /// The store's question (main.ts confirmPurchase). The button that completes it says plainly that no money is taken.
    void confirmPurchase(Product product, Action<bool> answer)
    {
        bool answered = false;
        void reply(bool yes) { if (answered) return; answered = true; closeModal(); answer(yes); }
        var buy = Ui.Btn(T.shop.testTitle, "wide-primary", () => reply(true), "purchase-confirm");
        var cancel = Ui.Btn(T.shop.cancel, "wide", () => reply(false), "purchase-cancel");
        showModal(Ui.Col(6,
            mid(product.title, 22, Ui.Ink, 700, true),
            mid(product.price, 26, Ui.Ink, 700, true),
            Ui.Margin(mid(product.description, 14, Ui.Ink), 0, 0, 0, 2),
            Ui.Margin(mid(T.shop.testBody, 13.5, Ui.Ink2), 0, 0, 0, 10),
            buy, cancel), () => reply(true), () => reply(false));
    }

    // ---------- home ----------
    public void home()
    {
        wear(null);
        var saved = Profiles.loadMatch(kv);
        string today = Profiles.localDate();
        var daily = Profiles.dailyChallenge(today);
        int streak = Profiles.currentStreak(profile, today);
        double? best = profile.daily.bestDate == today ? profile.daily.best : null;
        bool dailyArmed = false;
        Label? dailySub = null;
        Tap big(string id, string icon, string label, string? sub, Action run, bool primary = false)
        {
            var t = primary ? new Tap(Ui.Primary, Ui.PrimaryEdge, 10, 16, 8, 1, Ui.PrimaryHover) : new Tap(Ui.Face, Ui.Edge, 10, 16, 8, 1, Ui.FaceHover);
            t.Name = id; t.CustomMinimumSize = new Vector2(0, Ui.Px(58));
            var ink = primary ? Ui.AccentInk : Ui.Ink;
            var b = Ui.Text(label, 19, ink, 600, true, false);
            var v = Ui.Col(0, b);
            if (sub != null) { var sl = Ui.Clip(sub, 13, primary ? ink : Ui.Ink2); v.AddChild(sl); if (id == "daily") dailySub = sl; }
            v.Alignment = BoxContainer.AlignmentMode.Center; v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            t.AddChild(Ui.Row(14, new IconView(icon, 24, primary ? ink : Ui.Lit, true) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, v));
            t.Pressed += () => { Sfx.tap(); run(); };
            return t;
        }
        void runDaily()
        {
            if (saved != null && saved.tag == daily.tag) { play(saved); return; }
            if (saved != null && !dailyArmed) { dailyArmed = true; if (dailySub != null) dailySub.Text = T.home.dailyReplace; return; }
            startDaily();
        }
        var title = mid(T.title, 46, Ui.Ink, 700, true);
        title.AddThemeColorOverride("font_shadow_color", Colors.Black);
        title.AddThemeConstantOverride("shadow_offset_x", 0); title.AddThemeConstantOverride("shadow_offset_y", 2);
        var compass = new Compass(92) { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        var menus = Ui.Col(10,
            saved != null ? big("continue", "play", T.home.@continue, T.home.continueSub(Engine.RACES[saved.players[0].race].name, saved.turn), () => play(saved), true) : null,
            big("new-game", "found", T.home.newGame, null, () => newGame(), saved == null),
            big("daily", "hourglass", T.home.daily, T.home.dailySub(Engine.RACES[daily.race].name, streak, best), runDaily),
            big("civs", "people", T.home.races, T.home.stars(Profiles.totalStars(profile), Engine.RACE_LIST.Count * 3), () => civs()),
            big("settings", "settings", T.home.settings, null, () => settings()),
            big("quit", "close", T.home.quit, null, () => main.SaveAndQuit()));
        page("title", 440, true, null, () => { Sfx.tap(); if (saved != null) play(saved); else newGame(); },
            Ui.Margin(Ui.Col(4, compass, title, mid(T.tagline, 15, Ui.Ink2, 400, true)), 0, 0, 0, 22),
            menus,
            Ui.Margin(mid(T.preview, 12, Ui.Ink2), 0, 22));
    }

    // ---------- new game ----------
    /// The race's emblem: its first own unit that is not its flier (every race has a flier, so it tells them apart least).
    public static string emblem(string race) => Engine.RACES[race].units.Keys.FirstOrDefault((k) => !Engine.UNITS[k].flying) ?? Engine.RACES[race].units.Keys.First();
    public static Control[] raceInfo(string r, double size = 14)
    {
        var d = Engine.RACES[r];
        return new Control[]
        {
            Ui.Text($"{T.races.rule}: {d.ruleText}", size, Ui.Ink),
            // every unit only this race fields: its own versions of common units, its flier, and its special unit, each with the
            // tech that brings it
            Ui.Text($"{T.races.units}: {string.Join("; ", d.units.Select((kv) => $"{kv.Value.name}{T.races.from(techOf(Engine.UNITS[kv.Key].tech))} — {kv.Value.note}").Concat(Engine.UNITS.Values.Where((u) => u.special && u.onlyRace == r).Select((u) => $"{u.name}{T.races.special(techOf(u.tech))} — {u.note}")))}", size - 0.5, Ui.Ink2),
            Ui.Text($"{T.races.building}: {d.building.name} — {d.building.desc}", size - 0.5, Ui.Ink2),
        };
    }
    static string? techOf(string? id) => id != null && Engine.TECHS.ContainsKey(id) ? Engine.TECHS[id].name : null;
    static List<string> opponents(long seed, string mine, int n)
    {
        var pool = Engine.RACE_LIST.Where((c) => c != mine).ToList();
        var o = new List<string>();
        uint x = unchecked((uint)seed);
        while (o.Count < n && pool.Count > 0)
        {
            x = unchecked((x ^ (x >> 15)) * 2246822507u + 0x9e3779b9u);
            int k = (int)(x % (uint)pool.Count);
            o.Add(pool[k]); pool.RemoveAt(k);
        }
        return o;
    }
    public void begin(string civ, string size, string difficulty, long seed, string? tag = null, string world = "continent")
    {
        int n = Engine.MAP_SIZES[size].players - 1;
        var players = new List<PlayerConfig> { new() { race = civ, ai = false, difficulty = difficulty } };
        players.AddRange(opponents(seed, civ, n).Select((c) => new PlayerConfig { race = c, ai = true, difficulty = difficulty }));
        Ai.resetAiMemo();
        var s = Engine.createGame(new GameConfig { endless = true, seed = seed, size = size, map = world, tag = tag, players = players });
        if (tag == null && profile.trial == civ && !Profiles.isUnlocked(profile, civ)) { profile.trial = null; persist(); }
        Profiles.saveMatch(kv, s);
        GD.Print($"Meridian: new match, seed {seed}, {size}, {difficulty}, {civ} against {string.Join(", ", players.Skip(1).Select((p) => p.race))}");
        play(s);
    }
    void startDaily()
    {
        var d = Profiles.dailyChallenge(Profiles.localDate());
        begin(d.race, "small", "normal", d.seed, d.tag);
    }
    long freshSeed() => FixedSeed ?? ((Engine.hashSeed(((long)(Time.GetUnixTimeFromSystem() * 1000)).ToString()) ^ (long)(Time.GetTicksUsec() & 0x7fffffff)) & 0xffffffffL);

    public void newGame(string? preset = null)
    {
        string civ = preset != null && Profiles.canPlay(profile, preset) ? preset : profile.trial ?? "humans";
        if (!Profiles.canPlay(profile, civ)) civ = "humans";
        string size = "small", difficulty = "normal", world = "continent";
        void render()
        {
            wear(Profiles.canPlay(profile, civ) ? civ : null); // the page tries on the look of the race chosen
            var grid = Ui.Grid(4);
            foreach (string c in Engine.RACE_LIST)
            {
                bool open = Profiles.canPlay(profile, c), sel = c == civ;
                var d = Engine.RACES[c];
                var t = sel ? new Tap(Ui.Card2, Ui.Lit, 10, 2, 8, 2, Ui.Card2) : new Tap(Ui.Face, Ui.Edge, 10, 2, 8, 1, Ui.FaceHover);
                t.Name = $"pick-{c}"; t.SizeFlagsHorizontal = SizeFlags.ExpandFill; t.CustomMinimumSize = new Vector2(0, Ui.Px(92));
                var token = new TokenView(emblem(c), d.color, d.ink, 36) { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
                if (!open) token.Modulate = new Color(0.6f, 0.6f, 0.6f, 0.6f);
                var name = mid(d.name, 13, open ? Ui.Ink : Ui.Ink2, 700);
                var status = mid(open ? (Profiles.isUnlocked(profile, c) ? "" : T.newGame.trial) : T.newGame.locked, 10.5, Ui.Ink2);
                status.Name = "status";
                var v = Ui.Col(3, token, name, status); v.Alignment = BoxContainer.AlignmentMode.Center;
                t.AddChild(v);
                string race = c;
                // a locked race cannot be picked: it leads to the store, where it can be unlocked
                t.Pressed += () => { Sfx.tap(); if (open) { civ = race; render(); } else civs(race); };
                grid.AddChild(t);
            }
            Control seg((string id, string label)[] labels, string cur, Action<string> set)
            {
                var row = Ui.Row(6);
                foreach (var (id, label) in labels)
                {
                    string k = id;
                    var b = Ui.Btn(label, id == cur ? "lens-on" : "act", () => { Sfx.tap(); set(k); render(); }, $"opt-{id}");
                    b.AddThemeFontSizeOverride("font_size", Ui.Fs(13.5));
                    b.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
                    b.CustomMinimumSize = new Vector2(0, Ui.Px(40));
                    b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                    row.AddChild(b);
                }
                return row;
            }
            var ms = Engine.MAP_SIZES[size];
            void start() { Sfx.tap(); if (!Profiles.canPlay(profile, civ)) { civs(civ); return; } begin(civ, size, difficulty, freshSeed(), null, world); }
            var infoHead = Ui.Row(10, new Portrait($"em-{civ}", Ui.Primary, Ui.AccentInk, 34), Ui.Text(Engine.RACES[civ].name, 18, Ui.Lit, 700, true, false));
            infoHead.GetChild<Control>(1).SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var info = card(Ui.Card, Ui.Line, 10, 12, 10, Ui.Col(4, new Control[] { infoHead }.Concat(raceInfo(civ)).ToArray()));
            info.Name = "civinfo"; info.CustomMinimumSize = new Vector2(0, Ui.Px(128));
            var left = Ui.Col(0, Ui.H4(T.newGame.race, 0), grid, Ui.Margin(info, 0, 10));
            left.CustomMinimumSize = new Vector2(Ui.Px(560), 0);
            var startBtn = Ui.Btn(T.newGame.start, "wide-primary", start, "start", "Enter");
            startBtn.AddThemeFontSizeOverride("font_size", Ui.Fs(17));
            startBtn.CustomMinimumSize = new Vector2(0, Ui.Px(52));
            var right = Ui.Col(0,
                Ui.H4(T.newGame.size, 0), seg(T.newGame.sizes, size, (v) => size = v),
                Ui.Margin(Ui.Named(Ui.Muted(T.newGame.sizeNote(ms.w, ms.h, ms.players - 1, size is "standard" or "large"), 13.5), "size-note"), 0, 6),
                Ui.H4(T.newGame.world, 18), seg(T.newGame.worlds, world, (v) => world = v),
                Ui.Margin(Ui.Named(Ui.Muted(world == "islands" ? T.newGame.islandsNote : world == "truestart" ? T.newGame.trueStartNote : T.newGame.continentNote, 13.5), "world-note"), 0, 6),
                Ui.H4(T.newGame.difficulty, 18), seg(T.newGame.diffs, difficulty, (v) => difficulty = v),
                Ui.Spacer(false, 0, 22),
                Profiles.loadMatch(kv) != null ? Ui.Margin(mid(T.newGame.replace, 13.5, Ui.Ink2), 0, 0, 0, 8) : null,
                startBtn);
            right.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var body = Ui.Row(28, left, right);
            page("new", 960, false, home, start, header(T.newGame.title, home), body);
        }
        render();
    }

    // ---------- races and the store ----------
    public void civs(string? focus = null)
    {
        wear(null);
        void buy(string id, string name) => store.Purchase(id, (r) => { if (r.ok) { Sfx.learn(); civs(focus); flash(T.shop.thanks(name)); } });
        var bundle = Catalogue.Find(Catalogue.BUNDLE_ID)!;
        bool ownsAll = profile.owned.Contains(Catalogue.BUNDLE_ID) || Engine.RACE_LIST.All((c) => Profiles.isUnlocked(profile, c));
        var grid = Ui.Grid(4);
        grid.AddThemeConstantOverride("h_separation", Ui.Px(12)); grid.AddThemeConstantOverride("v_separation", Ui.Px(12));
        Control? focused = null;
        foreach (string c in Engine.RACE_LIST)
        {
            var d = Engine.RACES[c];
            bool open = Profiles.isUnlocked(profile, c);
            var product = Catalogue.Find(Catalogue.raceProductId(c));
            string race = c;
            var h3 = Ui.Text(d.name, 20, Ui.C(d.ink), 700, true, false); h3.SizeFlagsHorizontal = SizeFlags.ExpandFill; h3.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var topBox = new StyleBoxFlat { BgColor = Ui.C(d.color), BorderColor = Ui.Edge, BorderWidthBottom = 1, CornerRadiusTopLeft = Ui.Px(11), CornerRadiusTopRight = Ui.Px(11) };
            topBox.ContentMarginLeft = topBox.ContentMarginRight = Ui.Px(12); topBox.ContentMarginTop = topBox.ContentMarginBottom = Ui.Px(7);
            var top = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
            top.AddThemeStyleboxOverride("panel", topBox);
            top.AddChild(Ui.Row(10, new TokenView(emblem(c), d.color, d.ink, 40), h3, starRow(Profiles.stars(profile, c), Ui.C(d.ink))));
            Control bottom;
            if (open)
            {
                var owned = Ui.Text(d.free ? T.races.free : T.races.owned, 15, Ui.Good, 600, false, false); owned.Name = "owned"; owned.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                bottom = Ui.Row(8, owned, Ui.Spacer(), Ui.Btn(T.races.play, "act", () => { Sfx.tap(); newGame(race); }, $"play-{c}"));
            }
            else
            {
                var buyBtn = Ui.Btn(T.races.buy(product!.price), "wide-primary", () => { Sfx.tap(); buy(product.id, d.name); }, $"buy-{c}");
                var lockNote = Ui.Text(T.newGame.locked, 15, Ui.Ink2, 600, false, false); lockNote.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                bottom = Ui.Row(8, lockNote, Ui.Spacer(), profile.trial == c ? Ui.Btn(T.races.trialReady, "act", () => { Sfx.tap(); newGame(race); }, $"trial-{c}") : null, buyBtn);
            }
            var fill = new Control { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ExpandFill };
            var inner = Ui.Col(0, top, Ui.Margin(Ui.Col(4, raceInfo(c, 13)), 12, 9, 12, 4), fill, Ui.Margin(bottom, 12, 4, 12, 11));
            var box = card(Ui.Card, c == focus ? Ui.Lit : Ui.Line, 12, 0, 0, inner, c == focus ? 2 : 1);
            box.Name = $"civ-{c}"; box.SizeFlagsHorizontal = SizeFlags.ExpandFill; box.SizeFlagsVertical = SizeFlags.Fill;
            // the stylebox's own margins are the border's width, so the coloured top meets the frame
            var sb = (StyleBoxFlat)box.GetThemeStylebox("panel"); sb.ContentMarginLeft = sb.ContentMarginRight = sb.ContentMarginTop = sb.ContentMarginBottom = c == focus ? 2 : 1;
            grid.AddChild(box);
            if (c == focus) focused = box;
        }
        Control banner;
        if (ownsAll)
        {
            var done = mid(T.races.bundleOwned, 15, Ui.Ink, 700); done.Name = "bundle-owned";
            banner = card(Ui.Card2, Ui.Trim, 12, 12, 12, done);
        }
        else
        {
            var price = Ui.Btn(bundle.price, "primary", () => { Sfx.tap(); buy(Catalogue.BUNDLE_ID, T.races.bundle); }, "buy-bundle");
            price.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var words = Ui.Col(1, Ui.Text(T.races.bundle, 15, Ui.Ink, 700), Ui.Text(T.races.bundleSub, 13, Ui.Ink2));
            words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            banner = card(Ui.Card2, Ui.Trim, 12, 12, 12, Ui.Row(12, words, price));
        }
        banner.Name = "bundle";
        page("store", 1400, false, home, null, header(T.races.title, home), Ui.Margin(banner, 0, 0, 0, 14), grid);
        if (focused != null)
        {
            var scroll = pageHost.GetChild<ScrollContainer>(0);
            var target = focused;
            // once the page has been laid out
            GetTree().CreateTimer(0.05).Timeout += () => { if (IsInstanceValid(scroll) && IsInstanceValid(target)) scroll.EnsureControlVisible(target); };
        }
    }

    // ---------- settings ----------
    static readonly string[] WINDOWS = { "1280x720", "1600x900", "1920x1080" };
    public void settings()
    {
        wear(null);
        var set = profile.settings;
        Tap line(string id, string label, Func<string> value, Func<bool> lit, Action press)
        {
            var t = new Tap(Ui.Face, Ui.Edge, 10, 14, 6, 1, Ui.FaceHover) { Name = id, CustomMinimumSize = new Vector2(0, Ui.Px(44)) };
            var l = Ui.Text(label, 15, Ui.Ink, 400, false, false); l.SizeFlagsHorizontal = SizeFlags.ExpandFill; l.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var v = Ui.Text(value(), 15, lit() ? Ui.Good : Ui.Ink, 700, false, false); v.Name = "value"; v.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            t.AddChild(Ui.Row(8, l, v));
            t.Pressed += () => { press(); persist(); Sfx.tap(); v.Text = value(); v.AddThemeColorOverride("font_color", lit() ? Ui.Good : Ui.Ink); };
            return t;
        }
        Tap toggle(string id, string label, Func<bool> get, Action<bool> put) => line(id, label, () => get() ? T.settings.on : T.settings.off, get, () => put(!get()));
        // a volume: label, slider (steps of 5%), percent; the effects slider plays a click as it is let go, at its new level
        Control volume(string id, string label, Func<int> get, Action<int> put, bool click = false)
        {
            var box = new PanelContainer { Name = id, CustomMinimumSize = new Vector2(0, Ui.Px(44)) };
            box.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Face, Ui.Edge, 10, 1, 14, 6));
            var l = Ui.Text(label, 15, Ui.Ink, 400, false, false); l.SizeFlagsVertical = SizeFlags.ShrinkCenter; l.CustomMinimumSize = new Vector2(Ui.Px(96), 0);
            var v = Ui.Text($"{get()}%", 15, Ui.Ink, 700, false, false); v.Name = "value"; v.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            v.CustomMinimumSize = new Vector2(Ui.Px(52), 0); v.HorizontalAlignment = HorizontalAlignment.Right;
            var sl = new HSlider { Name = "slider", MinValue = 0, MaxValue = 100, Step = 5, Value = get(), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, FocusMode = FocusModeEnum.All };
            var track = Ui.Box(Ui.Well, Ui.Edge, 4, 1, 0, 3);
            var fill = Ui.Box(Ui.Good, Ui.Good, 4, 1, 0, 3);
            sl.AddThemeStyleboxOverride("slider", track);
            sl.AddThemeStyleboxOverride("grabber_area", fill);
            sl.AddThemeStyleboxOverride("grabber_area_highlight", fill);
            sl.ValueChanged += (x) => { put((int)x); v.Text = $"{(int)x}%"; Main.ApplyVolumes(set); };
            sl.DragEnded += (changed) => { persist(); if (click) Sfx.tap(); };
            sl.FocusExited += persist;
            box.AddChild(Ui.Row(10, l, sl, v));
            return box;
        }
        var reset = Ui.Confirm("wide", T.settings.reset, T.settings.resetConfirm, () =>
        {
            profile = Profiles.defaultProfile(); persist(); Profiles.clearMatch(kv); Access.Apply(profile.settings, GetWindow()); Sfx.SetSound(true); Main.ApplyVolumes(profile.settings); Mood.Use(profile.settings.mood); Restyle(); main.ApplyDisplay(); main.Perf.ApplyQuality(); main.Perf.ShowOverlay(false); home();
        }, "reset");
        page("settings", 520, false, home, null,
            header(T.settings.title, home),
            Ui.Col(10,
                toggle("set-sound", T.settings.sound, () => set.sound, (v) => { set.sound = v; Sfx.SetSound(v); }),
                volume("set-vol-master", T.settings.volMaster, () => set.volMaster, (x) => set.volMaster = x, true),
                SoundScape.MusicOn ? volume("set-vol-music", T.settings.volMusic, () => set.volMusic, (x) => set.volMusic = x) : null,
                volume("set-vol-effects", T.settings.volEffects, () => set.volEffects, (x) => set.volEffects = x, true),
                volume("set-vol-ambience", T.settings.volAmbience, () => set.volAmbience, (x) => set.volAmbience = x),
                toggle("set-fast", T.settings.fast, () => set.fast, (v) => set.fast = v),
                toggle("set-map3d", T.settings.map3d, () => set.map3d, (v) => set.map3d = v),
                toggle("set-fullscreen", T.settings.fullscreen, () => set.fullscreen, (v) => { set.fullscreen = v; main.ApplyDisplay(); }),
                line("set-window", T.settings.window, () => set.window.Replace("x", " × "), () => false, () =>
                {
                    set.window = WINDOWS[(Math.Max(0, Array.IndexOf(WINDOWS, set.window)) + 1) % WINDOWS.Length];
                    main.ApplyDisplay();
                }),
                toggle("set-vsync", T.settings.vsync, () => set.vsync, (v) => { set.vsync = v; main.ApplyDisplay(); }),
                line("set-fpscap", T.settings.fpsCap, () => set.fpsCap is 60 or 120 ? set.fpsCap.ToString() : T.settings.off, () => false, () =>
                {
                    set.fpsCap = set.fpsCap == 60 ? 120 : set.fpsCap == 120 ? 0 : 60;
                    main.Perf.ApplyCap();
                }),
                line("set-gfx", T.settings.gfx, () => main.Perf.IsAuto ? $"{T.settings.gfxAuto} ({Gfx.L.Name})" : Gfx.L.Name, () => false, () =>
                {
                    // Auto, Low, Medium, High; choosing Auto again guesses afresh
                    set.gfx = set.gfx switch { "low" => "medium", "medium" => "high", "high" => "auto", _ => "low" };
                    if (set.gfx == "auto") set.gfxAuto = "";
                    main.Perf.ApplyQuality();
                }),
                line("set-mood", T.settings.mood, () => T.settings.moodName(set.mood), () => false, () => main.SetMood(Mood.Next(set.mood))),
                toggle("set-showfps", T.settings.showFps, () => set.showFps, (v) => { set.showFps = v; main.Perf.ShowOverlay(v); }),
                // access: the interface's size and letters, tooltips, colours, interruptions, muted notifications, keys (ShellAccess.cs)
                accessRows(line),
                Ui.Btn(T.settings.restore, "wide", () => { Sfx.tap(); flash(T.settings.restored(store.Restore().Count)); }, "restore"),
                reset),
            Ui.Margin(mid(T.settings.keys, 12, Ui.Ink2), 0, 22),
            Ui.Margin(mid(T.settings.about, 12, Ui.Ink2), 0, 6));
    }

    // ---------- for looking at the pictures and the themes (`--screen=icons`, `--screen=themes`) ----------
    /// Every picture the interface can draw, at the sizes it is used, under its name.
    public void iconSheet(string? race = null)
    {
        wear(race);
        var grid = Ui.Grid(15);
        grid.AddThemeConstantOverride("h_separation", Ui.Px(4)); grid.AddThemeConstantOverride("v_separation", Ui.Px(8));
        foreach (string k in Icons.AllKeys())
        {
            var big = new IconView(k, 26, Ui.Ink, !Icons.ICONS.ContainsKey(k)) { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
            var small = new IconView(k, 15, Ui.Ink, !Icons.ICONS.ContainsKey(k)) { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
            var name = mid(k, 9.5, Ui.Ink2); name.AutowrapMode = TextServer.AutowrapMode.Off; name.ClipText = true;
            var cell = Ui.Col(2, Ui.Row(6, big, small), name);
            ((HBoxContainer)cell.GetChild(0)).Alignment = BoxContainer.AlignmentMode.Center;
            cell.CustomMinimumSize = new Vector2(Ui.Px(86), 0);
            grid.AddChild(cell);
        }
        page("icons", 1400, false, home, null, grid);
    }

    // ---------- match and result ----------
    void play(State s) => main.Play(s);

    /// The end of a match (main.ts `result`): records it in the profile and shows who won, how, and the Fame of every realm.
    /// `me` is the seat the person played (always 0 for matches begun from the menu).
    /// `record` is false when coming back from the finished match's map: the match was recorded the first time.
    public void result(State s, int me = 0, bool record = true)
    {
        wear(null);
        var p = s.players[me];
        bool won = p.alive && s.winner == me;
        double myFame = Engine.fame(s, me);
        int gained = 0;
        if (record)
        {
            Profiles.clearMatch(kv);
            gained = Profiles.recordResult(profile, p.race, p.difficulty, won, myFame, s.tag);
            persist();
            if (won) Sfx.win(); else Sfx.lose();
        }
        var b = Engine.fameBreakdown(s, me);
        var rivals = s.players.Where((q) => q.alive && q.id != me).ToList();
        string? top = s.winner != null && s.winner != me ? Engine.RACES[s.players[s.winner.Value].race].name : null;
        string why = s.victory != null && T.result.how.TryGetValue(s.victory, out var how) && (won || top != null) ? (won ? how.mine : how.theirs(top!))
            : won ? (rivals.Count > 0 ? T.result.won : T.result.conquest) : !p.alive ? T.result.fell : top != null ? T.result.outscored(top) : "";

        PanelContainer rows(IEnumerable<Control> list)
        {
            var v = Ui.Col(0);
            var all = list.ToList();
            for (int k = 0; k < all.Count; k++) { v.AddChild(Ui.Margin(all[k], 0, 6, 0, 6)); if (k < all.Count - 1) v.AddChild(Ui.Rule()); }
            var c = card(Ui.Card, Ui.Line, 12, 14, 5, v);
            c.SizeFlagsHorizontal = SizeFlags.ExpandFill; c.SizeFlagsVertical = SizeFlags.ShrinkBegin;
            return c;
        }
        Control line(string label, double v, bool total = false) => Ui.Row(8, Ui.Text(label, total ? 18 : 15, Ui.Ink, total ? 700 : 400, total), Ui.Text(N(v), total ? 18 : 15, Ui.Ink, 700, total, false));
        var table = rows(Js.Sorted(s.players, (a, c) => Engine.fame(s, c.id) - Engine.fame(s, a.id)).Select((q) => (Control)Ui.Row(8, new Dot(Palette.PlayerColor(q.race)),
            Ui.Text($"{Engine.RACES[q.race].name}{(q.id == me ? T.result.you : "")}{(q.alive ? "" : T.result.fallen)}", 15, Ui.Ink, q.id == me ? 700 : 400), Ui.Text(N(Engine.fame(s, q.id)), 15, Ui.Ink, 700, false, false))));
        table.Name = "result-table";
        var lines = new List<Control> { line(T.result.population, b.population), line(T.result.techs, b.techs), line(T.result.quarters, b.quarters), line(T.result.buildings, b.buildings), line(T.result.conquest2, b.conquest), line(T.result.awards, b.awards) };
        if (b.wonders != 0) lines.Add(line(T.result.wonders, b.wonders));
        if (b.allies != 0) lines.Add(line(T.result.allies, b.allies));
        if (b.policies != 0) lines.Add(line(T.result.policies, b.policies));
        if (b.shadow != 0) lines.Add(line(T.result.shadow, b.shadow));
        lines.Add(line(T.result.total, myFame, true));
        var breakdown = rows(lines); breakdown.Name = "result-fame";

        var title = Ui.Named(mid(won ? T.result.victory : T.result.defeat, 46, won ? Ui.Good : Ui.Accent, 700, true), "result-title");
        title.AddThemeColorOverride("font_shadow_color", Colors.Black); title.AddThemeConstantOverride("shadow_offset_x", 0); title.AddThemeConstantOverride("shadow_offset_y", 2);
        void again() { Sfx.tap(); newGame(Profiles.canPlay(profile, p.race) ? p.race : null); }
        void goHome() { Sfx.tap(); home(); }
        void viewMap() { Sfx.tap(); main.ViewEnded(s); }
        var buttons = Ui.Col(8, Ui.Btn(T.result.again, "wide-primary", again, "again", "Enter"), Ui.Btn(T.result.viewMap, "wide", viewMap, "view-map"), Ui.Btn(T.result.home, "wide", goHome, "home", "Esc"));
        buttons.CustomMinimumSize = new Vector2(Ui.Px(420), 0); buttons.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        page("result", 820, true, goHome, again,
            title,
            why != "" ? mid(why, 15, Ui.Ink2, 400, true) : null,
            s.victory != null ? Ui.Margin(Ui.Named(mid(T.result.onTurn(T.result.kind[s.victory], Math.Min(s.turn, s.endless ? 1000 : s.maxTurns)), 15, Ui.Ink, 700), "result-kind"), 0, 8) : null,
            s.victory != null && T.result.explain.ContainsKey(s.victory) ? Ui.Margin(Ui.Named(mid(T.result.explain[s.victory], 13.5, Ui.Ink2), "result-explain"), 60, 6, 60, 0) : null,
            gained > 0 ? Ui.Margin(Ui.Named(mid($"★ {T.result.star}", 15, Ui.Gold, 700), "newstar"), 0, 10) : null,
            Ui.Margin(Ui.Row(14, table, breakdown), 0, 16, 0, 0),
            s.tag != null && s.tag.StartsWith("daily:") ? Ui.Margin(mid(T.result.dailyBest(profile.daily.best), 13.5, Ui.Ink2), 0, 10) : null,
            Ui.Margin(buttons, 0, 18));
    }

    // ---------- keys ----------
    /// Esc backs out and Enter confirms, on every page and on the purchase sheet. Returns false if the key did nothing.
    public bool PressKey(Key key)
    {
        if (!Visible) return false;
        if (key == Key.Escape)
        {
            if (modal != null) { modalNo?.Invoke(); return true; }
            if (onBack == null) return false;
            Sfx.tap(); onBack(); return true;
        }
        if (key == Key.Enter || key == Key.KpEnter)
        {
            if (modal != null) { modalYes?.Invoke(); return true; }
            if (onEnter == null) return false;
            onEnter(); return true;
        }
        return false;
    }
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey k || !k.Pressed || k.Echo || k.AltPressed || k.CtrlPressed || k.MetaPressed) return;
        if (PressKey(k.Keycode)) GetViewport().SetInputAsHandled();
    }
}

/// A unit token as a small picture (the page's tokenCanvas()).
public partial class TokenView : Control
{
    readonly string type, color, ink; readonly float size;
    public TokenView(string type, string color, string ink, double cssSize = 36)
    {
        this.type = type; this.color = color; this.ink = ink; size = Ui.Px(cssSize);
        CustomMinimumSize = new Vector2(size, size);
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }
    public TokenView() : this("warrior", "#888", "#fff") { }
    public override void _Draw() => MapRender.DrawToken(this, Size / 2, type, color, ink, size);
}

/// The compass of the title page (main.ts compass(), the same shapes as its SVG and as icon.svg).
public partial class Compass : Control
{
    readonly float size;
    public Compass(double cssSize) { size = Ui.Px(cssSize); CustomMinimumSize = new Vector2(size, size); MouseFilter = MouseFilterEnum.Ignore; }
    public Compass() : this(92) { }
    public override void _Draw()
    {
        float k = size / 100f;
        var lit = Ui.Lit;
        DrawSetTransform(Size / 2, 0, new Vector2(k, k));
        // a soft shadow under it
        DrawCircle(new Vector2(0, 3), 45, new Color(0, 0, 0, 0.28f), true, -1, true);
        DrawCircle(Vector2.Zero, 44, new Color(Ui.Paper2, 0.55f), true, -1, true);
        DrawArc(Vector2.Zero, 44, 0, Mathf.Tau, 96, lit, 2, true);
        for (int i = 0; i < 38; i++) { float a = i * Mathf.Tau / 38; DrawArc(Vector2.Zero, 36, a, a + Mathf.Tau / 38 * 0.34f, 4, lit, 1, true); }
        void diamond(Vector2[] pts, Color fill)
        {
            DrawColoredPolygon(pts, fill);
            DrawPolyline(pts.Append(pts[0]).ToArray(), lit, 1.5f, true);
        }
        diamond(new[] { new Vector2(0, -42), new Vector2(8, 0), new Vector2(0, 42), new Vector2(-8, 0) }, Ui.C("#b23a3a"));
        diamond(new[] { new Vector2(-42, 0), new Vector2(0, -8), new Vector2(42, 0), new Vector2(0, 8) }, Ui.C("#f2ead6"));
        DrawLine(new Vector2(0, -42), new Vector2(0, 42), lit, 1, true);
        DrawCircle(Vector2.Zero, 4, lit, true, -1, true);
    }
}
