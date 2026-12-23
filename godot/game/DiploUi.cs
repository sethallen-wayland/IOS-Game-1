// Diplomacy on the screen, after Civilization VI's (state version 23): the ribbon of met rivals under the top bar, the sheet that
// says what a war would cost before it is declared, the two-sided deal table with its meter, the ledger of what stands between
// realms, and the parts of each rival's card that depend on how well they are known (Engine.accessTier).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

/// A ring in the colour of a rival's mood toward the player, round their emblem; thicker when friendly or hostile.
public partial class MoodRing : Control
{
    readonly Color ring; readonly float width;
    public MoodRing(Color ring, float width) { this.ring = ring; this.width = width; MouseFilter = MouseFilterEnum.Ignore; }
    public MoodRing() : this(Colors.White, 2) { }
    public override void _Draw()
    {
        float r = Math.Min(Size.X, Size.Y) / 2;
        DrawArc(Size / 2, r - width / 2, 0, Mathf.Tau, 48, ring, width, true);
    }
}

public partial class MatchScreen
{
    // ---------- the rival ribbon, as a dropdown ----------
    PanelContainer ribbonBox = null!;
    VBoxContainer elRibbon = null!;
    /// True while the rivals dropdown is open.
    bool ribbonOpen;
    /// The rivals dropdown: one button under the top bar, left of the lens tray, with the met realms' small emblems on it;
    /// pressing it drops a list of every met realm (emblem, name, war or peace, mood, Fame), and a row opens that realm's sheet.
    void BuildRibbon()
    {
        ribbonBox = new PanelContainer { Name = "ribbon", Visible = false };
        ribbonBox.AddThemeStyleboxOverride("panel", Ui.Grim ? Ui.Frame("panel", new Color(Ui.PanelBg, 0.94f), Ui.Trim, 10, 1, 6, 3, 5) : Shadowed(Ui.Box(new Color(Ui.PanelBg, 0.88f), new Color(Ui.Trim, 0.7f), 18, 1, 8, 3), 5));
        elRibbon = Ui.Col(3); elRibbon.Name = "ribbon-row";
        ribbonBox.AddChild(elRibbon);
        AddChild(ribbonBox);
        // under the lens tray, the notices and the panels
        MoveChild(ribbonBox, lensTray.GetIndex());
    }
    /// Puts the dropdown left of the lens tray, under the top bar. Returns its rectangle (empty when hidden).
    Rect2 PlaceRibbon(float W, float topH, float m)
    {
        if (ribbonBox == null || !ribbonBox.Visible) return new Rect2();
        var rs = ribbonBox.GetCombinedMinimumSize();
        float right = lensTray.Position.X - Ui.Px(10);
        float x = Math.Max(m, right - rs.X);
        ribbonBox.Size = rs; ribbonBox.Position = new Vector2(x, topH + Ui.Px(8));
        // the hint and the banner keep clear of the closed button only: the open list drops over them
        var head = elRibbon.GetChildCount() > 0 ? elRibbon.GetChild<Control>(0).GetCombinedMinimumSize() : rs;
        return new Rect2(ribbonBox.Position, new Vector2(rs.X, head.Y + Ui.Px(8)));
    }
    /// The realms the player has met, in seat order.
    List<int> metRivals() => s.players.Where((o) => o.id != ME && o.alive && hasMet(s, ME, o.id)).Select((o) => o.id).ToList();
    /// True when a rival waits for an answer from the player: peace, a pact, an alliance or a deal.
    bool rivalWaits(int o) => offerFrom(s, o, ME) != null || pactOfferFrom(s, o, ME) != null || allianceOfferFrom(s, o, ME) != null || dealFrom(s, o, ME) != null;
    void RefreshRibbon()
    {
        if (elRibbon == null) return;
        var met = metRivals();
        ribbonBox.Visible = met.Count > 0;
        if (met.Count == 0) ribbonOpen = false;
        var kids = new List<Control?> { RibbonToggle(met) };
        if (ribbonOpen)
        {
            var list = Ui.Col(2); list.Name = "ribbon-list";
            foreach (var id in met) list.AddChild(RibbonBadge(id));
            kids.Add(list);
        }
        Ui.Fill(elRibbon, kids);
        if (IsInsideTree()) Callable.From(Place).CallDeferred();
    }
    /// Opens or closes the rivals dropdown.
    void ToggleRibbon(bool? open = null)
    {
        bool want = open ?? !ribbonOpen;
        if (want == ribbonOpen) return;
        ribbonOpen = want; Sfx.tap(); RefreshRibbon();
    }
    /// The dropdown's button: "Rivals", their small emblems (marked at war, or waiting for an answer), and an arrow.
    Control RibbonToggle(List<int> met)
    {
        var tap = new Tap(new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), 8, 6, 3, 0, new Color(Ui.Ink, 0.10f)) { Name = "ribbon-toggle" };
        var row = Ui.Row(6, Ui.Text(T.diplo.rivals, 13, Ui.Ink, 700, false, false));
        foreach (var id in met)
        {
            float d = Ui.Px(24);
            var stack = new Control { CustomMinimumSize = new Vector2(d, d), MouseFilter = MouseFilterEnum.Ignore, Name = $"ribbon-mini-{id}" };
            stack.AddChild(new MoodRing(MoodInk(moodName(opinion(s, id, ME))), Ui.Px(2)) { Size = new Vector2(d, d) });
            float e = d - Ui.Px(6);
            var o = s.players[id];
            stack.AddChild(new Portrait($"em-{o.race}", Palette.PlayerColor(o.race), Ui.C(Palette.Ink(o.race)), e / Ui.K) { Position = new Vector2((d - e) / 2, (d - e) / 2) });
            if (atWar(s, ME, id))
            {
                var w = new Panel { MouseFilter = MouseFilterEnum.Ignore, Position = new Vector2(-Ui.Px(1), d - Ui.Px(7)), Size = new Vector2(Ui.Px(8), Ui.Px(8)) };
                w.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Warn, Ui.Warn.Darkened(0.4f), 4, 1, 0, 0));
                stack.AddChild(w);
            }
            if (rivalWaits(id))
            {
                var dot = new Panel { MouseFilter = MouseFilterEnum.Ignore, Position = new Vector2(d - Ui.Px(7), 0), Size = new Vector2(Ui.Px(8), Ui.Px(8)) };
                dot.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Gold, Ui.Gold.Darkened(0.4f), 4, 1, 0, 0));
                stack.AddChild(dot);
            }
            row.AddChild(stack);
        }
        row.AddChild(new IconView(ribbonOpen ? "up" : "down", 13, Ui.Ink2, true));
        row.Alignment = BoxContainer.AlignmentMode.Center;
        tap.AddChild(row);
        tap.TooltipText = ribbonOpen ? T.diplo.rivalsClose : T.diplo.rivalsOpen(met.Count, met.Count(rivalWaits));
        tap.Pressed += () => { if (busy) return; ToggleRibbon(); };
        return tap;
    }
    /// One rival in the dropdown: their emblem in their colour, ringed by their mood, marked at war or under a pact, their name,
    /// war or peace and mood, their Fame, and a dot when they wait for an answer. The tooltip says what the player's access lets
    /// them see; a press opens their sheet.
    Control RibbonBadge(int id)
    {
        var o = s.players[id];
        double op = opinion(s, id, ME); string mood = moodName(op);
        Color ink = MoodInk(mood);
        bool war = atWar(s, ME, id), pact = pactUntil(s, ME, id) != 0, allied = allianceOf(s, ME, id) != null;
        float d = Ui.Px(36);
        var tap = new Tap(new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), 8, 4, 2, 0, new Color(Ui.Ink, 0.10f)) { Name = $"ribbon-{id}" };
        var stack = new Control { CustomMinimumSize = new Vector2(d, d), MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var ring = new MoodRing(ink, Ui.Px(mood is "hostile" or "friendly" ? 4 : mood == "neutral" ? 2 : 3)) { Size = new Vector2(d, d) };
        stack.AddChild(ring);
        float e = d - Ui.Px(9);
        var em = new Portrait($"em-{o.race}", Palette.PlayerColor(o.race), Ui.C(Palette.Ink(o.race)), e / Ui.K) { Position = new Vector2((d - e) / 2, (d - e) / 2) };
        stack.AddChild(em);
        // a small round mark at a corner of the emblem
        void mark(string icon, Color c, float x, float y, string name)
        {
            float ms = Ui.Px(15);
            var p = new PanelContainer { Name = name, MouseFilter = MouseFilterEnum.Ignore, Position = new Vector2(x, y), Size = new Vector2(ms, ms) };
            p.AddThemeStyleboxOverride("panel", Ui.Box(new Color(Ui.PanelBg, 0.95f), c, 8, 1, 0, 0));
            var cc = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
            cc.AddChild(new IconView(icon, 9, c, true));
            p.AddChild(cc);
            stack.AddChild(p);
        }
        if (war) mark("attack", Ui.Warn, -Ui.Px(2), d - Ui.Px(14), "war");
        if (pact || allied) mark("pact", Ui.Good, d - Ui.Px(13), d - Ui.Px(14), "seal");
        if (rivalWaits(id))
        {
            var dot = new Panel { Name = "waits", MouseFilter = MouseFilterEnum.Ignore, Position = new Vector2(d - Ui.Px(9), 0), Size = new Vector2(Ui.Px(9), Ui.Px(9)) };
            dot.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Gold, Ui.Gold.Darkened(0.4f), 5, 1, 0, 0));
            stack.AddChild(dot);
        }
        var w = warOf(s, ME, id); int tr = truceUntil(s, ME, id);
        string state = w != null ? T.diplo.atWar(s.turn - w.since) : tr != 0 ? T.diplo.truce(tr) : allied ? ALLIANCE_KINDS[allianceOf(s, ME, id)!.kind].name : pact ? T.diplo.pactTo(pactUntil(s, ME, id)) : T.diplo.peace;
        var name = Ui.Text(raceName(id), 13.5, Ui.Ink, 700, false, false);
        var line = Ui.Text($"{state} · {rivalView(s, ME, id).moodText.Split(":")[0]}{(rivalWaits(id) ? $" · {T.diplo.ribbonWaits}" : "")}", 11.5, war ? Ui.Warn : rivalWaits(id) ? Ui.Gold : Ui.Ink2, 400, false, false);
        line.Name = "state";
        var fameText = Ui.Text(N(Math.Floor(fame(s, id))), 11, Ui.Ink2, 700, false, false); fameText.Name = "fame";
        var row = Ui.Row(8, stack, Ui.Expand(Ui.Col(0, name, line)), Ui.Row(2, new IconView("fame", 10, Ui.Gold, true), fameText));
        tap.AddChild(row);
        tap.TooltipText = RibbonTip(id);
        tap.Pressed += () => { if (busy) return; ribbonOpen = false; RefreshRibbon(); openRivalSheet(id); };
        return tap;
    }
    /// What the ribbon's tooltip says of a rival, by how well the player knows them.
    string RibbonTip(int id)
    {
        var v = rivalView(s, ME, id);
        var w = warOf(s, ME, id); int tr = truceUntil(s, ME, id);
        string state = w != null ? T.diplo.atWar(s.turn - w.since) : tr != 0 ? T.diplo.truce(tr) : T.diplo.peace;
        var al = allianceOf(s, ME, id);
        string? pact = al != null ? ALLIANCE_KINDS[al.kind].name : v.pactUntil != 0 ? T.diplo.pactTo(v.pactUntil) : null;
        var lines = new List<string>
        {
            T.diplo.ribbonTip(v.name, v.moodText, T.signed(v.opinion), state, pact, armyStrength(s, ME), armyStrength(s, id), Math.Floor(fame(s, id))),
            $"{T.diplo.tier.GetValueOrDefault(v.access, "")}: {Wrapped(T.diplo.temper(v.temper))}",
        };
        if (v.access >= 2 && v.lines.Count > 0)
            lines.Add(Wrapped(T.diplo.topLines(v.lines.OrderByDescending((l) => Math.Abs(l.n)).Take(3).Select((l) => $"{l.label} {T.signed(l.n)}"))));
        if (v.stocks != null) lines.Add(Wrapped(T.diplo.stocks(StockWords(v.stocks, v.gold))));
        if (v.cities != null && v.realmYields != null) lines.Add(Wrapped(T.diplo.realm(v.cities.Count, YieldWords(v.realmYields))));
        if (v.trait != null) lines.Add(Wrapped(T.diplo.trait(v.trait)));
        if (rivalWaits(id)) lines.Add(T.diplo.ribbonWaits);
        lines.Add(T.diplo.ribbonOpen);
        return string.Join("\n", lines);
    }
    static string StockWords(JsMap<double> stocks, double? gold)
    {
        var parts = new List<string>();
        if (gold != null) parts.Add($"{N(gold.Value)} gold");
        foreach (var kv in stocks) if (kv.Value != 0) parts.Add($"{N(kv.Value)} {RESOURCE_NAME[kv.Key].ToLowerInvariant()}");
        return string.Join(", ", parts);
    }
    static string YieldWords(JsMap<double> y) => T.diplo.yields(y.Get("food", 0), y.Get("production", 0), y.Get("gold", 0), y.Get("lore", 0), y.Get("culture", 0));
    /// Scrolls the open Realm panel to a rival's card, once it has been laid out.
    async void ScrollToRival(int id)
    {
        var sh = shell;
        if (sh == null) return;
        for (int k = 0; k < 3; k++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (shell != sh || !IsInstanceValid(sh.Scroll)) return;
        var card = sh.Body.FindChild($"rival-{id}", true, false) as Control;
        if (card == null) return;
        float y = card.GetGlobalRect().Position.Y - sh.Body.GetGlobalRect().Position.Y;
        sh.Scroll.ScrollVertical = (int)Math.Max(0, y - Ui.Px(8));
    }

    // ---------- the parts of a rival's card that depend on access ----------
    /// The access tier, the temperament, the hidden trait (or that it is hidden), and what the tier shows of their realm.
    Control RivalKnown(int id)
    {
        var v = rivalView(s, ME, id);
        var col = Ui.Col(3); col.Name = $"known-{id}";
        Color tc = v.access >= 3 ? Ui.Good : v.access == 2 ? Ui.Lit : Ui.Ink2;
        var tag = Ui.Tipped(Ui.Tag(T.diplo.tier.GetValueOrDefault(v.access, ""), new Color(tc, 0.18f), tc), T.diplo.tierTip.GetValueOrDefault(v.access, ""));
        tag.Name = $"access-{id}";
        col.AddChild(Ui.Row(7, tag, Ui.Expand(Ui.Text(T.diplo.temper(v.temper), 12.5, Ui.Ink2))));
        col.GetChild<HBoxContainer>(0).GetChild<Label>(1).Name = $"temper-{id}";
        col.AddChild(Ui.Named(Ui.Row(6, new IconView("lock", 12, v.trait != null ? Ui.Gold : Ui.Ink2, true), Ui.Text(v.trait != null ? T.diplo.trait(v.trait) : T.diplo.traitHidden, 12.5, v.trait != null ? Ui.Gold : Ui.Ink2)), $"trait-{id}"));
        if (v.capital != null && v.capitalYields != null) col.AddChild(Ui.Named(Ui.Muted(T.diplo.capital(v.capital, YieldWords(v.capitalYields)), 12.5), $"capital-{id}"));
        if (v.cities != null && v.realmYields != null)
        {
            col.AddChild(Ui.Named(Ui.Muted(T.diplo.realm(v.cities.Count, YieldWords(v.realmYields)), 12.5), $"realmyields-{id}"));
            col.AddChild(Ui.Named(Ui.Muted(T.diplo.cityList(v.cities.Select((c) => $"{c.name} ({c.size})")), 12.5), $"cities-{id}"));
        }
        if (v.denouncedBy) col.AddChild(Ui.Named(Ui.Row(6, new IconView("attack", 13, Ui.Warn, true), Ui.Text(T.diplo.denouncedYou, 12.5, Ui.Warn)), $"denounced-by-{id}"));
        return col;
    }
    /// The orders on a rival's card for a realm at peace: an envoy, a denouncement (with its countdown) and the deal table.
    List<Control?> RivalOrders(int id, bool mine, Action<Act> go)
    {
        var o = new List<Control?>();
        var v = rivalView(s, ME, id);
        if (!v.envoy)
        {
            var b = Ui.Btn(T.diplo.envoy(envoyCost(s)), "act", () => { if (Y(v.envoyWhy)) { toast(v.envoyWhy!); return; } go(new Act { type = "envoy", player = id }); }, $"envoy-{id}", v.envoyWhy ?? T.diplo.envoyTip);
            o.Add(Ui.Off(b, Y(v.envoyWhy)));
        }
        if (v.denounceCauseIn < 0 && !v.atWar)
        {
            if (Y(v.denounceWhy)) o.Add(Ui.Off(Ui.Btn(T.diplo.denounce, "act", () => toast(v.denounceWhy!), $"denounce-{id}", v.denounceWhy), true));
            else o.Add(Ui.Tipped(Ui.Confirm("act", T.diplo.denounce, T.diplo.denounceArmed, () => go(new Act { type = "denounce", player = id }), $"denounce-{id}"), T.diplo.denounceTip(DENOUNCE_TURNS, DENOUNCE_CAUSE)));
        }
        o.Add(Ui.Btn(T.diplo.deal, "act", () => openDealTable(id, true), $"dealtable-{id}"));
        return o;
    }
    /// After a denouncement: how many turns until it gives cause for war.
    Control? DenounceCountdown(int id)
    {
        int n = denounceCauseIn(s, ME, id);
        if (n < 0 || atWar(s, ME, id)) return null;
        return Ui.Named(Ui.Row(7, new IconView("hourglass", 14, n > 0 ? Ui.Todo : Ui.Good, true), Ui.Text(T.diplo.countdown(n), 12.5, n > 0 ? Ui.Todo : Ui.Good, 600)), $"denounce-countdown-{id}");
    }

    // ---------- the ledger ----------
    static readonly Dictionary<string, string> LEDGER_ICON = new() { ["pact"] = "pact", ["alliance"] = "pact", ["denounced"] = "target", ["denouncedBy"] = "attack", ["envoy"] = "people", ["envoyHere"] = "people", ["pays"] = "gold", ["paid"] = "gold" };
    /// Every pact, alliance, denouncement, envoy and deal paying gold each turn that stands for the player, with its turns left.
    Control LedgerList(string name, bool heading = true)
    {
        var col = Ui.Col(3); col.Name = name;
        var all = ledger(s, ME);
        if (heading) col.AddChild(Ui.H4(T.diplo.ledger, 14, "records"));
        if (all.Count == 0) { col.AddChild(Ui.Muted(T.diplo.ledgerNone, 13)); return col; }
        int k = 0;
        foreach (var e in all)
        {
            Color c = e.kind is "denouncedBy" ? Ui.Warn : e.kind is "pays" ? Ui.Ink : e.kind is "paid" or "pact" or "alliance" ? Ui.Good : Ui.Ink;
            string left = e.turnsLeft is int t ? T.diplo.turnsLeft(t) : T.diplo.standing;
            var row = Ui.Row(8, new IconView(LEDGER_ICON.GetValueOrDefault(e.kind, "opinion"), 14, c, true), Ui.Expand(Ui.Text(e.text, 12.5, c)),
                Ui.Text(left, 12, e.turnsLeft == 1 ? Ui.Warn : Ui.Ink2, e.turnsLeft == 1 ? 700 : 400, false, false));
            row.Name = $"{name}-{e.kind}-{e.other}-{k++}";
            col.AddChild(row);
        }
        return col;
    }

    // ---------- the war sheet ----------
    /// What declaring war on a rival would bring, with Declare and Cancel: opened by the card's "Declare war" button.
    void openWarSheet(int id)
    {
        if (busy) return;
        Sfx.tap();
        string name = raceName(id);
        void back() { closeOverlay(); openRealm(false, "diplomacy"); ScrollToRival(id); }
        var f = warForecast(s, ME, id);
        var sh = MakeShell("war", T.diplo.warTitle(name), CloseBtn("close-war-sheet", back), 600);
        var col = Ui.Col(6); col.Name = "war-sheet";
        var r = RACES[s.players[id].race];
        col.AddChild(Ui.Row(10, new Portrait($"em-{s.players[id].race}", Palette.PlayerColor(s.players[id].race), Ui.C(Palette.Ink(s.players[id].race)), 40) { SizeFlagsVertical = SizeFlags.ShrinkCenter },
            Ui.Expand(Ui.Col(2, Ui.Text(name, 16, Ui.Ink, 700), Ui.Muted(T.diplo.warArmyLine(f.armyMine, f.armyTheirs), 12.5)))));
        Control section(string icon, string head, Color ink, params Control?[] kids)
        {
            var box = new PanelContainer();
            box.AddThemeStyleboxOverride("panel", Ui.Frame("well", Ui.Card, Ui.Line, 8, 1, 10, 7));
            var inner = Ui.Col(3, Ui.Row(6, new IconView(icon, 14, ink, true), Ui.Text(head.ToUpperInvariant(), 11, ink, 700, false, false)));
            foreach (var k in kids) if (k != null) inner.AddChild(k);
            box.AddChild(inner);
            return box;
        }
        // the cause, and what it costs
        bool just = f.causeKind is "wrong" or "emergency";
        string cost = f.causeKind == null ? T.diplo.warSurpriseCost(OPINION_SURPRISE, WEARY_SURPRISE) : f.causeKind == "denounce" ? T.diplo.warFormalCost(OPINION_FORMAL) : T.diplo.warWrongCost;
        Color causeInk = f.causeKind == null ? Ui.Warn : f.causeKind == "denounce" ? Ui.Todo : Ui.Good;
        var causeLine = Ui.Text(f.cause != null ? T.match.realm.cause(f.cause) : T.diplo.warSurprise, 13.5, causeInk, 700); causeLine.Name = "war-sheet-cause";
        col.AddChild(Ui.Named(section("target", T.diplo.warCause, causeInk, causeLine, Ui.Text(cost, 12.5, just ? Ui.Ink2 : causeInk)), "war-sheet-cause-box"));
        // what each realm will think
        var ops = Ui.Col(2); ops.Name = "war-sheet-opinion";
        foreach (var l in f.opinion)
        {
            var row = Ui.Row(6, new IconView("opinion", 12, l.n < 0 ? Ui.Warn : l.n > 0 ? Ui.Good : Ui.Ink2, true), Ui.Text(T.diplo.warLine(raceName(l.realm), l.n, l.why), 12.5, l.n < 0 ? Ui.Warn : l.n > 0 ? Ui.Good : Ui.Ink2));
            row.Name = $"war-sheet-op-{l.realm}";
            ops.AddChild(row);
        }
        col.AddChild(section("opinion", T.diplo.warOpinion, Ui.Lit, ops));
        col.AddChild(Ui.Named(section("turmoil", T.diplo.warWeary, f.weariness > 0 ? Ui.Warn : Ui.Lit, Ui.Text(T.diplo.warWearyLine(f.weariness, f.wearyPerTurn), 12.5, f.weariness > 0 ? Ui.Warn : Ui.Ink2)), "war-sheet-weary"));
        // what breaks, and who stands with them
        var breaks = new List<Control?>();
        if (f.breaksPact) breaks.Add(Ui.Text(T.diplo.warPact, 12.5, Ui.Warn));
        if (f.allianceEnds != null) breaks.Add(Ui.Text(T.diplo.warAlliance(ALLIANCE_KINDS[f.allianceEnds].name), 12.5, Ui.Warn));
        foreach (var (realm, kind) in f.theirAllies) breaks.Add(Ui.Text(T.diplo.warAllies(raceName(realm), ALLIANCE_KINDS[kind].name), 12.5, Ui.Todo));
        if (f.theirCityStates.Count > 0) breaks.Add(Ui.Text(T.diplo.warStates(f.theirCityStates.Select((c) => cityById(s, c)!.name)), 12.5, Ui.Ink2));
        if (f.routesCut > 0) breaks.Add(Ui.Text(T.diplo.warRoutes(f.routesCut), 12.5, Ui.Ink2));
        if (f.paymentsEnd > 0) breaks.Add(Ui.Text(T.diplo.warPays(f.paymentsEnd), 12.5, Ui.Ink2));
        if (f.embassyCloses) breaks.Add(Ui.Text(T.diplo.warEnvoy, 12.5, Ui.Ink2));
        if (breaks.Count == 0) breaks.Add(Ui.Muted(T.diplo.warNothing, 12.5));
        col.AddChild(Ui.Named(section("pact", T.diplo.warBreaks, breaks.Count > 0 && (f.breaksPact || f.allianceEnds != null) ? Ui.Warn : Ui.Lit, breaks.ToArray()), "war-sheet-breaks"));
        col.AddChild(section("strength", T.diplo.warArmies, Ui.Lit, Ui.Text(T.diplo.warArmyLine(f.armyMine, f.armyTheirs), 12.5, Ui.Ink2)));
        string? why = declareBlock(s, ME, id);
        var ok = Ui.Off(Ui.Btn(T.diplo.warOk, "danger", () =>
        {
            if (Y(why)) { toast(why!); return; }
            if (!myTurn()) return;
            if (act(new Act { type = "declareWar", player = id })) { refresh(); if (!s.over) { openRealm(false, "diplomacy"); ScrollToRival(id); } }
        }, "war-sheet-ok"), Y(why));
        var cancel = Ui.Btn(T.diplo.warCancel, "act", back, "war-sheet-cancel");
        col.AddChild(Ui.Margin(Ui.Row(8, ok, cancel), 0, 6));
        sh.Body.AddChild(col);
        ShowPanel(sh);
    }

    // ---------- the deal table ----------
    DealTerms dealDraft = new();
    int dealWith = -1;
    /// The two-sided deal table with a rival: what the player gives and what they give, a meter of whether they would accept,
    /// a button that asks what they would want, and Propose and Clear.
    void openDealTable(int id, bool fresh = false)
    {
        if (busy) return;
        if (fresh || dealWith != id) { dealDraft = new DealTerms { turns = DEAL_TURNS[0] }; dealWith = id; Sfx.tap(); }
        int scroll = shell?.Kind == "deal" ? shell.Scroll.ScrollVertical : 0;
        var o = s.players[id]; var p = s.players[ME];
        string name = raceName(id);
        void back() { closeOverlay(); openRealm(false, "diplomacy"); ScrollToRival(id); }
        void redraw() { Sfx.tap(); openDealTable(id); }
        var sh = MakeShell("deal", T.diplo.dealTitle(name), CloseBtn("close-deal", back), 700);
        var table = Ui.Col(8); table.Name = "deal-table";
        bool sees = accessTier(s, ME, id) >= 2 || scries(s, ME, id);
        // one row of a tray: a picture, a name, the amount with − and +, and what that side holds
        Control stepper(string key, string icon, string label, bool mine, double value, double step, double max, Action<double> set, string? hold)
        {
            string side = mine ? "give" : "get";
            var less = Ui.Icon("down", $"deal-{side}-{key}-less", label, () => { set(Math.Max(0, value - step)); redraw(); }, null, "mini");
            var more = Ui.Icon("up", $"deal-{side}-{key}-more", label, () => { set(Math.Min(max, value + step)); redraw(); }, null, "mini");
            var num = Ui.Text(N(value), 14, value > 0 ? Ui.Ink : Ui.Ink2, 700, false, false); num.CustomMinimumSize = new Vector2(Ui.Px(34), 0); num.HorizontalAlignment = HorizontalAlignment.Right;
            num.Name = $"deal-{side}-{key}";
            var words = Ui.Col(0, Ui.Text(label, 12.5, Ui.Ink, 600, false, false), hold != null ? Ui.Text(hold, 11, Ui.Ink2, 400, false, false) : null);
            words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            return Ui.Row(6, new IconView(icon, 15, Ui.Ink2, !Icons.ICONS.ContainsKey(icon) || icon is "gold"), words, less, num, more);
        }
        Control tray(bool mine)
        {
            var side = mine ? dealDraft.give : dealDraft.get; var who = mine ? p : o;
            bool known = mine || sees;
            var col = Ui.Col(5, Ui.Text((mine ? T.diplo.youGive : T.diplo.theyGive).ToUpperInvariant(), 11.5, Ui.Lit, 700, false, false));
            col.AddChild(stepper("gold", "gold", T.diplo.lump, mine, side.gold, 10, known ? Math.Floor(who.gold) : 5000, (v) => side.gold = v, known ? T.diplo.have(Math.Floor(who.gold)) : T.diplo.unknownStock));
            col.AddChild(stepper("perturn", "gold", T.diplo.perTurn, mine, side.perTurn, 1, PER_TURN_MAX, (v) => side.perTurn = v, T.diplo.perTurnFor(dealDraft.turns)));
            foreach (string k in STRATEGICS)
            {
                double held = who.stock.Get(k, 0);
                if (known && held < TRADE_LOT && side.goods.Get(k, 0) == 0) continue;
                col.AddChild(stepper(k, k, RESOURCE_NAME[k], mine, side.goods.Get(k, 0), TRADE_LOT, known ? Math.Floor(held / TRADE_LOT) * TRADE_LOT : 50, (v) => side.goods[k] = v, known ? T.diplo.have(held) : T.diplo.unknownStock));
            }
            var box = new PanelContainer { Name = mine ? "deal-tray-give" : "deal-tray-get", SizeFlagsHorizontal = SizeFlags.ExpandFill };
            box.AddThemeStyleboxOverride("panel", Ui.Frame("well", Ui.Card, mine ? Ui.Line : Ui.Trim, 8, 1, 10, 8));
            box.AddChild(col);
            return box;
        }
        table.AddChild(Ui.Row(10, tray(true), tray(false)));
        // between the trays: a pact, and how long gold each turn runs
        bool pactOn = dealDraft.give.pact || dealDraft.get.pact;
        var pactBtn = Ui.Btn((pactOn ? "✓ " : "") + T.diplo.pactLine(PACT_TURNS), pactOn ? "armed" : "act", () => { dealDraft.give.pact = !pactOn; dealDraft.get.pact = false; redraw(); }, "deal-pact");
        if (pactUntil(s, ME, id) != 0) { pactBtn.Disabled = true; pactBtn.TooltipText = pactUntil(s, ME, id) - s.turn > 100000 ? T.diplo.pactAllied : T.deep.pactHolds(pactUntil(s, ME, id) - s.turn, pactUntil(s, ME, id)); }
        var turns = Ui.Row(4, Ui.Text(T.diplo.perTurn + ":", 12.5, Ui.Ink2, 400, false, false));
        foreach (int t in DEAL_TURNS)
        {
            int tt = t;
            turns.AddChild(Ui.Btn(T.diplo.perTurnFor(t), dealDraft.turns == t ? "lens-on" : "lens", () => { dealDraft.turns = tt; redraw(); }, $"deal-turns-{t}"));
        }
        table.AddChild(Ui.Flow(pactBtn, turns));
        // the meter: the same reckoning the computer answers by
        string? block = dealTermsBlock(s, ME, id, dealDraft);
        var ev = dealEval(s, ME, id, dealDraft);
        double mark = tradeLinked(s, ME, id) ? 1 : NO_ROUTE_MARKUP;
        string meterText; Color meterInk;
        if (dealEmpty(dealDraft)) { meterText = T.diplo.empty; meterInk = Ui.Ink2; }
        else if (!o.ai) { meterText = T.diplo.meterPerson; meterInk = Ui.Ink2; }
        else if (block != null) { meterText = block; meterInk = Ui.Warn; }
        else if (ev.ok) { meterText = ev.margin >= 5 ? T.diplo.meterMargin(Math.Floor(ev.margin / mark)) : T.diplo.meterYes; meterInk = Ui.Good; }
        else if (ev.why == "They decline those terms") { meterText = T.diplo.meterShort(Math.Ceiling(-ev.margin)); meterInk = Ui.Todo; }
        else { meterText = ev.why ?? ""; meterInk = Ui.Warn; }
        double scale = Math.Max(50, Math.Max(ev.gets, ev.gives * mark + ev.pactPrice));
        var bar = new MarkedBar(-100, 100, dealEmpty(dealDraft) || !o.ai ? 0 : Math.Clamp(ev.margin / scale * 100, -100, 100), meterInk, true, 0, 10) { Name = "deal-meter-bar" };
        bar.Marks.Add((0, ev.ok));
        var meterLabel = Ui.Text(meterText, 13.5, meterInk, 700); meterLabel.Name = "deal-meter";
        var meter = new PanelContainer();
        meter.AddThemeStyleboxOverride("panel", Ui.Frame("well", Ui.PanelBg, meterInk, 8, 1, 10, 7));
        meter.AddChild(Ui.Col(4, meterLabel, bar));
        table.AddChild(meter);
        // the buttons
        var ask = Ui.Btn(T.diplo.ask, "act", () =>
        {
            var want = dealAsk(s, ME, id, dealDraft);
            if (want == null) { toast(T.diplo.askNone); return; }
            dealDraft = want; redraw();
        }, "deal-ask");
        if (!o.ai) ask.Disabled = true;
        var clear = Ui.Btn(T.diplo.clear, "act", () => { dealDraft = new DealTerms { turns = dealDraft.turns }; redraw(); }, "deal-clear");
        string? why = proposeBlock(s, ME, id, dealDraft);
        var propose = Ui.Off(Ui.Btn(T.diplo.propose, "primary", () =>
        {
            if (Y(why)) { toast(why!); return; }
            if (!myTurn()) return;
            if (act(new Act { type = "propose", player = id, terms = copyTerms(dealDraft) })) { dealDraft = new DealTerms { turns = dealDraft.turns }; refresh(); if (!s.over) back(); }
        }, "deal-propose"), Y(why));
        table.AddChild(Ui.Margin(Ui.Row(8, propose, ask, Ui.Spacer(), clear), 0, 2));
        sh.Body.AddChild(table);
        ShowPanel(sh);
        if (scroll != 0) { int keepAt = scroll; Callable.From(() => { if (IsInstanceValid(sh.Scroll)) sh.Scroll.ScrollVertical = keepAt; }).CallDeferred(); }
    }

    // ---------- the rival sheet ----------
    /// A rival's own sheet, opened from one of their cities on the map: who they are, what the player knows of them,
    /// what they think of the player and why, any cause for war, and the orders of their Diplomacy card (war, peace,
    /// an envoy, a denouncement, the deal table), with a way on to the full Diplomacy tab.
    void openRivalSheet(int id, int? fromCity = null)
    {
        if (busy || id == ME || id == NEUTRAL || !hasMet(s, ME, id)) return;
        Sfx.tap();
        bool mine = myTurn();
        string name = raceName(id);
        string race = s.players[id].race;
        void go(Act a) { if (!mine) return; if (act(a)) { refresh(); if (!s.over) openRivalSheet(id, fromCity); } }
        Control offBtn(string bid, string label, string? why, Action press, string kind = "act") => Ui.Off(Ui.Btn(label, kind, () => { if (Y(why)) { toast(why!); return; } press(); }, bid), Y(why));
        var sh = MakeShell("rival", T.diplo.rivalTitle(name), CloseBtn("close-rival", () => { closeOverlay(); refresh(); }), 600);
        var col = Ui.Col(8); col.Name = "rival-sheet";
        var w = warOf(s, ME, id); int tr = truceUntil(s, ME, id); var offer = offerFrom(s, id, ME);
        string state = $"{(w != null ? T.match.realm.war(s.turn - w.since) : tr != 0 ? T.match.realm.truce(tr) : T.match.realm.peace)} · {T.match.realm.army(armyStrength(s, ME), armyStrength(s, id))}{(offer != null ? $" · {T.match.realm.offered}" : "")}";
        var stateLine = Ui.Muted(state, 12.5); stateLine.Name = "rival-sheet-state";
        var city = fromCity is int cid ? cityById(s, cid) : null;
        col.AddChild(Ui.Row(10, new Portrait($"em-{race}", Palette.PlayerColor(race), Ui.C(Palette.Ink(race)), 48) { SizeFlagsVertical = SizeFlags.ShrinkCenter },
            Ui.Expand(Ui.Col(2, Ui.Text(name, 17, Ui.Ink, 700), stateLine, city != null ? Ui.Muted(T.diplo.rivalCity(city.name), 12) : null))));
        col.AddChild(RivalKnown(id));
        var dc = DenounceCountdown(id); if (dc != null) col.AddChild(dc);
        var regard = DeepModels.Opinion(s, ME, id, order);
        var ob = OpinionBlock(regard, mine, (f) => { if (!mine) return; if (f()) { refresh(); if (!s.over) openRivalSheet(id, fromCity); } });
        if (ob != null) col.AddChild(ob);
        if (w == null)
        {
            string? cause = casusBelli(s, ME, id);
            col.AddChild(Ui.Named(Ui.Row(7, new IconView(cause != null ? "target" : "opinion", 14, cause != null ? Ui.Good : Ui.Ink2, true), Ui.Text(cause != null ? T.match.realm.cause(cause) : T.match.realm.noCause, 12.5, cause != null ? Ui.Good : Ui.Ink2)), "rival-sheet-cause"));
            if (regard is { WarBreaksPact: true, WarWarning: not null })
                col.AddChild(Ui.Named(Ui.Row(7, new IconView("pact", 15, Ui.Warn, true), Ui.Text(regard.WarWarning, 12.5, Ui.Warn)), "rival-sheet-warning"));
        }
        var row = new List<Control?>();
        if (offer != null)
        {
            row.Add(Ui.Btn(T.match.realm.accept, "primary", () => go(new Act { type = "answer", player = id, accept = true }), $"accept-{id}"));
            row.Add(Ui.Btn(T.match.realm.decline, "act", () => go(new Act { type = "answer", player = id, accept = false }), $"decline-{id}"));
        }
        else if (w != null) row.Add(offBtn($"peace-{id}", T.match.realm.offerPeace, peaceBlock(s, ME, id), () => go(new Act { type = "peace", player = id })));
        else
        {
            string? why = declareBlock(s, ME, id);
            row.Add(Y(why) ? Ui.Off(Ui.Btn(T.diplo.declare, "act", () => toast(why!), $"war-{id}"), true)
                : Ui.Btn(T.diplo.declare, "danger", () => { if (mine) openWarSheet(id); }, $"war-{id}"));
            row.AddRange(RivalOrders(id, mine, go));
        }
        var orders = Ui.Flow(row.ToArray()); orders.Name = "rival-sheet-orders";
        col.AddChild(orders);
        col.AddChild(Ui.Margin(Ui.Row(8,
            Ui.Btn(T.diplo.rivalFull, "act", () => { closeOverlay(); openRealm(false, "diplomacy"); ScrollToRival(id); }, "rival-sheet-full"),
            Ui.Btn(T.diplo.rivalClose, "act", () => { closeOverlay(); refresh(); }, "rival-sheet-close")), 0, 6));
        sh.Body.AddChild(col);
        ShowPanel(sh);
    }
}
