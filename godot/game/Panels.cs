// The panels that open over the map (match.ts "overlays"): the frame they share, and spells, notes with history, news, the map key and the menu.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

public partial class MatchScreen
{
    /// A panel: a framed box with a heading row, lines that stay put, and a body that scrolls when it is too tall.
    sealed class Shell
    {
        public string Kind = "";
        public PanelContainer Root = null!;
        public HBoxContainer Head = null!;
        public VBoxContainer Top = null!;
        public AutoScroll Scroll = null!;
        public VBoxContainer Body => Scroll.Body;
        public float Width;
        /// Fills the right-hand side of the window (the city panel) instead of sitting in the middle.
        public bool Side;
        /// A panel sized by what it holds rather than by a text column (the research tree): the size it would like.
        public Vector2? Wanted;
    }
    Shell? shell;
    /// The strip a scrolling panel leaves free at the foot of the screen, where a message shows without covering it.
    const double FOOT = 54;

    Shell MakeShell(string kind, string title, Control? headRight, double widthCss, bool side = false)
    {
        var sh = new Shell { Kind = kind, Width = Ui.Px(widthCss), Side = side };
        sh.Root = new PanelContainer { Name = $"panel-{kind}" };
        var box = Ui.Frame("panel", Ui.PanelBg, Ui.Trim, 14, Ui.Look.Frame, 16, 12, 20);
        sh.Root.AddThemeStyleboxOverride("panel", box);
        var h2 = Ui.Text(title, 21, Ui.Lit, 700, true, false); h2.SizeFlagsVertical = SizeFlags.ShrinkCenter; h2.SizeFlagsHorizontal = SizeFlags.ExpandFill; h2.ClipText = true;
        sh.Head = Ui.Row(10, h2, headRight);
        sh.Top = Ui.Col(5);
        sh.Scroll = new AutoScroll(5) { Name = "body" };
        if (side) sh.Scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        else sh.Scroll.MaxHeight = () => Size.Y - Ui.Px(14) - Ui.Px(FOOT) - (sh.Root.GetCombinedMinimumSize().Y - sh.Scroll.CustomMinimumSize.Y);
        sh.Root.AddChild(Ui.Col(5, sh.Head, new Ornament(), sh.Top, sh.Scroll));
        return sh;
    }
    /// The round button at the top right of a panel that puts it away.
    static IconButton CloseBtn(string name, Action press) => Ui.Icon("close", name, T.match.tip.close, press, null, "bar");
    /// A picture in a small well: what an option or a queued thing is.
    static Control IconTile(string icon, double css = 36, Color? ink = null)
    {
        var p = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(Ui.Px(css), Ui.Px(css)) };
        p.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Well, Ui.Line, 9, 1, 0, 0));
        var v = new IconView(icon, css * 0.58, ink ?? Ui.Ink, !Icons.ICONS.ContainsKey(icon)) { SizeFlagsHorizontal = SizeFlags.ShrinkCenter, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        p.AddChild(v);
        return p;
    }
    /// What something costs to build and how long it will take, as pictures with numbers.
    static Control CostLine(double cost, string turns) =>
        Ui.Row(4, new IconView("production", 12), Ui.Text(N(cost), 12, Ui.Gold, 600, false, false), Ui.Spacer(false, 3), new IconView("hourglass", 11, Ui.Gold, true), Ui.Text(turns, 12, Ui.Gold, 600, false, false));
    void ShowPanel(Shell sh)
    {
        Ui.Clear(overlay);
        shell = sh;
        overlay.AddChild(sh.Root);
        overlay.Color = new Color(4 / 255f, 8 / 255f, 9 / 255f, sh.Side ? 0.3f : 0.66f);
        overlay.Visible = true;
        Map.KeyboardEnabled = false;
        PlacePanel();
    }
    void closeOverlay()
    {
        overlay.Visible = false;
        Ui.Clear(overlay);
        shell = null; panelCity = null;
        Map.KeyboardEnabled = true;
    }
    void PlacePanel()
    {
        var sh = shell;
        if (sh == null || !overlay.Visible) return;
        float W = Size.X, H = Size.Y, pad = Ui.Px(14);
        var root = sh.Root;
        if (sh.Side)
        {
            float w = Math.Min(sh.Width, W - 2 * pad);
            root.Position = new Vector2(W - w - Ui.Px(12), Ui.Px(12)); root.Size = new Vector2(w, H - 2 * Ui.Px(12));
        }
        else if (sh.Wanted is Vector2 want)
        {
            var size = new Vector2(Math.Min(want.X, W - 2 * pad), Math.Min(want.Y, H - 2 * pad));
            root.Size = size; root.Position = ((new Vector2(W, H) - size) / 2).Round();
        }
        else
        {
            float w = Math.Min(sh.Width, W - 2 * pad);
            sh.Scroll.Fit();
            root.Size = new Vector2(w, 0);
            float foot = Ui.Px(FOOT);
            float h = Math.Min(root.GetCombinedMinimumSize().Y, H - pad - foot);
            root.Size = new Vector2(w, h); root.Position = new Vector2((float)Math.Round((W - w) / 2), (float)Math.Round(pad + (H - pad - foot - h) / 2));
        }
    }

    /// button.option: a name, a line in gold (its price, or in red why not), and a quiet line of detail.
    /// (`icon`: a picture at its left; `cost`: shown in place of `tag`, as pictures with numbers.)
    /// (`price`: a last line in red, what choosing it costs; `lit`: framed in the accent, chosen or waiting for a second press;
    /// `struck`: its name is struck through, closed for good.)
    static Tap Option(string id, string name, string? tag, string? sub, bool off, Action press, string? icon = null, Control? cost = null, string? price = null, bool lit = false, bool struck = false)
    {
        var t = new Tap(Ui.Face, lit ? Ui.Lit : Ui.Edge, 8, 9, 7, lit ? 2 : 1) { Name = id, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, Ui.Px(56)) };
        var title = Ui.Text(name, 13.5, Ui.Ink, 700);
        if (struck) Ui.Strike(title);
        var words = Ui.Col(1, title, cost ?? (Y(tag) ? Ui.Text(tag!, 12, off ? Ui.Warn : Ui.Gold, 600) : null), Y(sub) ? Ui.Text(sub!, 12, Ui.Ink2) : null, Y(price) ? Ui.Text(price!, 12, Ui.Warn) : null);
        words.SizeFlagsHorizontal = SizeFlags.ExpandFill; words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        if (icon != null) t.AddChild(Ui.Row(10, IconTile(icon), words)); else t.AddChild(words);
        Ui.Off(t, off);
        t.Pressed += press;
        return t;
    }
    static Button Wide(string text, string kind, Action press, string? name = null)
    {
        var b = Ui.Btn(text, kind, press, name);
        b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        b.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return b;
    }
    /// .qrow: a name with a quiet line under it, and small buttons on the right.
    static Control QRow(string? id, string name, string sub, params Control?[] buttons) => QRow(id, name, sub, null, null, buttons);
    /// (`icon`: a picture at its left; `frac`: a bar of how far along it is.)
    static Control QRow(string? id, string name, string sub, string? icon, double? frac, params Control?[] buttons)
    {
        var words = Ui.Col(2, Ui.Text(name, 14.5, Ui.Ink, 700), frac != null ? new Bar(frac.Value, Ui.C(Icons.ICONS["production"].color), 0, 5) : null, Ui.Text(sub, 12, Ui.Ink2));
        var row = Ui.Row(5, icon != null ? Ui.Margin(IconTile(icon, 38), 0, 0, 5, 0) : null, Ui.Expand(words));
        foreach (var b in buttons) if (b != null) { b.SizeFlagsVertical = SizeFlags.ShrinkCenter; row.AddChild(b); }
        var col = Ui.Col(4, row, Ui.Rule());
        if (id != null) col.Name = id;
        return col;
    }

    // ---------- spells ----------
    void openSpells() => openSpells(false);
    /// The spells that can be cast this turn, under the way into the spell tree. A spell on a tile is then aimed on the map;
    /// a spell on the whole realm has no tile to choose, so its button is pressed twice and it is cast from here.
    void openSpells(bool keep)
    {
        if (!myTurn()) return;
        if (!keep) { Sfx.tap(); armedCast = null; }
        var m = DeepModels.Casting(s, ME, order);
        var sh = MakeShell("spells", T.match.spellTitle, CloseBtn("close-spells", closeOverlay), 500);
        sh.Top.AddChild(Ui.Muted(T.deep.castInfo(m.Mana, m.Crystal, m.Left, m.Allowed)));
        sh.Top.AddChild(StudyRow(DeepModels.Spells(s, ME, order)));
        if (m.Spells.Count == 0) sh.Body.AddChild(Ui.Muted(T.deep.noSpells));
        foreach (var d in m.Spells)
        {
            string? why = d.Why;
            bool armed = d.Direct && armedCast == d.Id && why == null;
            string price = T.deep.castPrice(d.Mana, d.Crystal, d.Dread);
            sh.Body.AddChild(Option($"spell-{d.Id}", d.Name, why ?? (armed ? T.deep.castAgain : d.Direct ? $"{price} · {T.deep.castRealm}" : price), d.Desc, why != null, () =>
            {
                if (why != null) { toast(why); return; }
                if (d.Direct)
                {
                    if (!armed) { armedCast = d.Id; Sfx.tap(); openSpells(true); return; }
                    armedCast = null;
                    if (m.Cast(d.Id, 0, 0)) { closeOverlay(); toast(T.deep.castDone(d.Name)); refresh(); }
                    return;
                }
                closeOverlay(); sel = null; clearPending(); placing = null; casting = d.Id;
                refresh();
                if (casting == null) toast(T.match.noTargets);
            }, Icons.ForSpell(d.Id, d.School), null, null, armed));
        }
        ShowPanel(sh);
    }

    // ---------- what needs the player, and what has happened ----------
    void openNotes()
    {
        if (busy) return;
        casting = null;
        Sfx.tap();
        var list = notes();
        var mine = s.log.Where((l) => l.player == ME).ToList();
        // access: the sentry's sightings join the history (kept by the screen, not in the match), and the history can be filtered by kind
        mine = mine.Concat(sentryLog).OrderBy((l) => l.turn).ToList();
        var all = mine.Skip(Math.Max(0, mine.Count - 120)).Reverse().ToList();
        var past = historyFilter == null ? all : all.Where((l) => Access.KindOf(l.kind) == historyFilter).ToList();
        historyShown = past;
        var sh = MakeShell("notes", T.match.notes, CloseBtn("close-notes", closeOverlay), 520);
        if (list.Count == 0) sh.Body.AddChild(Ui.Muted(T.match.noNotes));
        for (int k = 0; k < list.Count; k++)
        {
            var n = list[k];
            sh.Body.AddChild(Ui.Margin(Wide(n.text, "wide", () => { closeOverlay(); n.go(); }, $"note-{k}"), 0, k == 0 ? 2 : 4));
        }
        var head = Ui.Row(8, Ui.Expand(Ui.H4(T.match.history, 0)));
        if (past.Count > 0)
        {
            var clear = Ui.Btn(T.match.clearHistory, "act", () => { s.log = s.log.Where((l) => l.player != ME).ToList(); sentryLog.Clear(); seenLog = s.log.Count > 0 ? s.log[^1] : null; save(); openNotes(); }, "clear-history");
            clear.CustomMinimumSize = new Vector2(0, Ui.Px(32)); clear.AddThemeFontSizeOverride("font_size", Ui.Fs(13));
            head.AddChild(clear);
        }
        sh.Body.AddChild(Ui.Margin(head, 0, 12, 0, 2));
        if (all.Count > 0) sh.Body.AddChild(Ui.Margin(HistoryFilters(all), 0, 2, 0, 6));
        if (past.Count == 0) sh.Body.AddChild(Ui.Muted(T.match.noHistory));
        else
        {
            var history = Ui.Col(0); history.Name = "history";
            int hk = 0;
            foreach (var l in past)
            {
                bool there = true; // access: every line can be tapped: its place, or the panel its kind concerns (HistoryGo)
                var when = Ui.Text(T.match.turnNo(l.turn), 11, Ui.Ink2, 600, false, false); when.CustomMinimumSize = new Vector2(Ui.Px(58), 0); when.SizeFlagsVertical = SizeFlags.ShrinkBegin;
                var line = Ui.Row(6, when, Ui.Text(l.text, 13, l.alert ? Ui.Todo : Ui.Ink));
                if (there)
                {
                    var tap = new Tap(new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), 4, 2, 5, 0, new Color(1, 1, 1, 0.06f));
                    tap.AddChild(line);
                    tap.Name = $"hist-{hk++}";
                    tap.Pressed += () => HistoryGo(l);
                    history.AddChild(tap);
                }
                else history.AddChild(Ui.Margin(line, 2, 5, 2, 5));
                history.AddChild(Ui.Rule(new Color(1, 1, 1, 0.06f)));
            }
            sh.Body.AddChild(history);
        }
        ShowPanel(sh);
    }

    /// News the player has to see: it stays up until dismissed.
    void openNews(List<LogEntry> list)
    {
        Sfx.tap();
        var sh = MakeShell("news", T.match.news, Ui.Btn(T.match.dismissNews, "primary", () => { closeOverlay(); refresh(); }, "news-ok"), 520);
        foreach (var l in list)
        {
            var box = new StyleBoxFlat { BgColor = new Color(1, 1, 1, 0.04f), BorderColor = Ui.Todo, BorderWidthLeft = Ui.Px(3) };
            box.SetCornerRadiusAll(Ui.Px(6)); box.ContentMarginLeft = box.ContentMarginRight = Ui.Px(10); box.ContentMarginTop = box.ContentMarginBottom = Ui.Px(8);
            var row = new PanelContainer();
            row.AddThemeStyleboxOverride("panel", box);
            var text = Ui.Text(l.text, 14); text.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            Button? showBtn = null;
            if (l.x != null && l.y != null)
            {
                showBtn = Ui.Btn(T.match.showOnMap, "act", () => { closeOverlay(); centre(l.x.Value, l.y.Value); select(Sel.Tile(idx(s, l.x.Value, l.y.Value))); });
                showBtn.CustomMinimumSize = new Vector2(0, Ui.Px(34)); showBtn.SizeFlagsVertical = SizeFlags.ShrinkCenter; showBtn.AddThemeFontSizeOverride("font_size", Ui.Fs(13));
            }
            row.AddChild(Ui.Row(8, text, showBtn));
            sh.Body.AddChild(Ui.Margin(row, 0, 3, 0, 3));
        }
        sh.Body.AddChild(Ui.Muted(T.match.newsKept, 13));
        ShowPanel(sh);
    }

    /// A key to the pictures on the map.
    void openKey()
    {
        var K = CloseBtn("close-key", closeOverlay);
        var sh = MakeShell("key", T.match.key.title, K, 520);
        Control row(BadgeView pic, string name, string note) => Ui.Margin(Ui.Row(10, pic, Ui.Expand(Ui.Col(0, Ui.Text(name, 13, Ui.Ink, 700), Ui.Text(note, 12, Ui.Ink2)))), 0, 3, 0, 3);
        bool first = true;
        foreach (string kind in new[] { "luxury", "strategic", "bonus" })
        {
            sh.Body.AddChild(Ui.H4(T.match.key.heads[kind], first ? 2 : 14)); first = false;
            sh.Body.AddChild(Ui.Muted(T.match.key.kindNote[kind], 13));
            foreach (var (r, rk) in RESOURCE_KIND) if (rk == kind) sh.Body.AddChild(row(new BadgeView(r, MapRender.RES_COLOR[kind]), RESOURCE_NAME[r], T.match.key.improve(IMPROVEMENTS[RESOURCE_IMPROVEMENT[r]].name)));
        }
        sh.Body.AddChild(Ui.H4(T.match.key.heads["improvement"]));
        foreach (var (id, imp) in IMPROVEMENTS)
            sh.Body.AddChild(row(new BadgeView(id, "#8a6a3c", true), imp.name, T.match.key.yields(YIELDS.Where((k) => imp.yields.Get(k, 0) != 0).Select((k) => $"+{N(imp.yields[k])} {T.match.yieldName[k].ToLowerInvariant()}"))));
        sh.Body.AddChild(Ui.H4(T.match.key.heads["place"]));
        sh.Body.AddChild(row(new BadgeView("ruin", "#6e3b22"), T.match.key.ruin, T.match.ruinNote));
        sh.Body.AddChild(row(new BadgeView("lair", "#6e3b22"), T.match.key.lair, T.match.lairNote));
        ShowPanel(sh);
    }

    // ---------- the menu ----------
    void openMenu()
    {
        Sfx.tap();
        var sh = MakeShell("menu", T.match.turn(AGES[age(s)], s.turn), null, 460);
        var scores = Ui.Col(0); scores.Name = "scores";
        // realms not yet met are listed last, as unknown: neither their people nor their Fame are shown
        var board = s.players.Where((pl) => hasMet(s, ME, pl.id)).Concat(s.players.Where((pl) => !hasMet(s, ME, pl.id))).ToList();
        for (int k = 0; k < board.Count; k++)
        {
            var pl = board[k];
            if (!hasMet(s, ME, pl.id))
                scores.AddChild(Ui.Named(Ui.Margin(Ui.Row(8, new Dot(Ui.C("#6b6b6b")), Ui.Text(T.result.unknown, 15, Ui.Ink2, 400),
                    Ui.Text(T.result.unknownFame, 15, Ui.Ink2, 700, false, false)), 0, 6, 0, 6), "score-unknown"));
            else
                scores.AddChild(Ui.Named(Ui.Margin(Ui.Row(8, new Dot(Palette.PlayerColor(pl.race)), Ui.Text($"{RACES[pl.race].name}{(pl.id == ME ? T.result.you : "")}{(pl.alive ? "" : T.result.fallen)}", 15, Ui.Ink, pl.id == ME ? 700 : 400),
                    Ui.Text(N(fame(s, pl.id)), 15, Ui.Ink, 700, false, false)), 0, 6, 0, 6), $"score-{pl.race}"));
            if (k < board.Count - 1) scores.AddChild(Ui.Rule());
        }
        sh.Body.AddChild(scores);
        sh.Body.AddChild(Ui.Margin(Ui.Note(RACES[s.players[ME].race].ruleText), 0, 4, 0, 4));
        sh.Body.AddChild(Wide(T.match.menu.resume, "wide-primary", closeOverlay, "resume"));
        Button soundBtn = null!;
        soundBtn = Wide($"{T.match.menu.sound}: {(host.Sound ? T.settings.on : T.settings.off)}", "wide", () => { bool on = !host.Sound; host.SetSound(on); soundBtn.Text = $"{T.match.menu.sound}: {(on ? T.settings.on : T.settings.off)}"; }, "sound");
        sh.Body.AddChild(Ui.Margin(soundBtn, 0, 4));
        Button mapBtn = null!;
        mapBtn = Wide($"{T.match.menu.map3d}: {(host.Map3D ? T.settings.on : T.settings.off)}", "wide", () => { bool on = !host.Map3D; host.SetMap3D(on); UseMap3D(on); mapBtn.Text = $"{T.match.menu.map3d}: {(on ? T.settings.on : T.settings.off)}"; }, "map3d");
        sh.Body.AddChild(Ui.Margin(mapBtn, 0, 4));
        // the world's mood: the next of the four; the host builds the map (and this screen, in the mood's tint) again
        sh.Body.AddChild(Ui.Margin(Wide($"{T.match.menu.mood}: {T.settings.moodName(host.MoodId)}", "wide", () => { Sfx.tap(); host.SetMood(Mood.Next(host.MoodId)); }, "mood"), 0, 4));
        sh.Body.AddChild(Ui.Margin(Wide(T.match.key.title, "wide", openKey, "map-key"), 0, 4));
        // panels: the encyclopedia and the reports
        sh.Body.AddChild(Ui.Margin(Wide(T.panels.pedia.title, "wide", () => openPedia(), "menu-pedia"), 0, 4));
        sh.Body.AddChild(Ui.Margin(Wide(T.panels.reports.title, "wide", () => openReports(), "menu-reports"), 0, 4));
        sh.Body.AddChild(Ui.Margin(Wide(T.match.menu.exit, "wide", () => { save(true); destroy(); host.Exit(false); }, "save-exit"), 0, 4));
        var abandon = Ui.Confirm("wide", T.match.menu.abandon, T.match.menu.abandonConfirm, () => { destroy(); host.Exit(true); }, "abandon");
        abandon.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        sh.Body.AddChild(Ui.Margin(abandon, 0, 4));
        sh.Body.AddChild(Ui.Margin(Wide(T.keys.overlayTitle + $" ({Keys.ShowAll("key-overlay")})", "wide", openKeysOverlay, "keys-overlay"), 0, 4));
        sh.Body.AddChild(Ui.Margin(Ui.Muted(Keys.Summary(), 12.5), 0, 8)); // access: the keys in force (Keys.cs)
        ShowPanel(sh);
    }
    /// Stops the screen for good (the match is being left).
    void destroy()
    {
        SoundScape.Silence();
        alive = false; saveAt = 0; finishAt = 0; busy = false;
        Map.KeyboardEnabled = false;
    }
}
