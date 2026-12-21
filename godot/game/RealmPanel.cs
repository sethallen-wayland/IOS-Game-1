// The realm panel (match.ts openRealm): ways to win, government, policies, rivals (war, peace, trade), city-states, trade routes and wonders.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

public partial class MatchScreen
{
    /// .rival: a framed block for one rival or city-state.
    static PanelContainer RivalBox(string? id, params Control?[] kids)
    {
        var box = new PanelContainer();
        if (id != null) box.Name = id;
        box.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Card, Ui.Line, 8, 1, 9, 7));
        box.AddChild(Ui.Col(6, kids));
        return box;
    }
    /// A line that starts with a name in bold (p.log with a leading b on the page).
    static Control BoldLine(string bold, string rest)
    {
        var l = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false, MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        l.AddThemeFontOverride("normal_font", Ui.Font()); l.AddThemeFontOverride("bold_font", Ui.Font(700));
        l.AddThemeFontSizeOverride("normal_font_size", Ui.Fs(13)); l.AddThemeFontSizeOverride("bold_font_size", Ui.Fs(13));
        l.AddThemeColorOverride("default_color", Ui.Ink2);
        l.AddThemeConstantOverride("line_separation", 2);
        l.Text = $"[color=#{Ui.Ink.ToHtml(false)}][b]{bold.Replace("[", "[lb]")}[/b][/color]{rest.Replace("[", "[lb]")}";
        return l;
    }

    static readonly Dictionary<string, string> SLOT_ICON = new() { ["martial"] = "attack", ["economic"] = "gold", ["civic"] = "culture", ["wild"] = "star" };
    static Color SlotColor(string kind) => kind switch { "martial" => Ui.C("#c8664f"), "economic" => Ui.Gold, "civic" => Ui.C("#5f9bd0"), _ => Ui.C("#a57fd6") };
    /// One policy slot: a band of its kind's colour, the card in it (or that it stands empty), and what the card does.
    Control SlotCard(string kind, string? card, bool armed, Action press, double fee)
    {
        Color tint = SlotColor(kind);
        var t = new Tap(card != null ? Ui.Face : Ui.Well, armed ? Ui.Warn : card != null ? tint.Lerp(Ui.PanelBg, 0.35f) : Ui.Line, 8, 9, 7, armed ? 2 : 1)
            { Name = card != null ? $"slot-{card}" : $"slot-{kind}-empty", SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, Ui.Px(56)) };
        var band = new Panel { CustomMinimumSize = new Vector2(Ui.Px(4), 0), SizeFlagsVertical = SizeFlags.Fill, MouseFilter = MouseFilterEnum.Ignore };
        band.AddThemeStyleboxOverride("panel", Ui.Box(tint, tint, 2, 0, 0, 0));
        var head = Ui.Row(5, new IconView(SLOT_ICON[kind], 12, tint, true) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, Ui.Text(T.match.realm.slotName[kind].ToUpperInvariant(), 10.5, tint, 700, false, false));
        var words = Ui.Col(1, head);
        if (card != null)
        {
            var d = POLICY_BY_ID[card];
            words.AddChild(Ui.Text(d.name, 13.5, Ui.Ink, 700));
            words.AddChild(Ui.Text(armed ? (fee > 0 ? T.match.realm.unslotConfirm(fee) : T.match.realm.unslotFree) : d.desc, 12, armed ? Ui.Warn : Ui.Ink2));
        }
        else words.AddChild(Ui.Text(T.match.realm.emptySlot, 13, Ui.Ink2, 600));
        words.SizeFlagsHorizontal = SizeFlags.ExpandFill; words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        t.AddChild(Ui.Row(9, band, words));
        t.Pressed += press;
        return t;
    }

    /// The Realm panel's tabs, in order: id, label, icon.
    static readonly (string id, string label, string icon)[] REALM_TABS = { ("overview", "Overview", "star"), ("government", "Government", "government"), ("diplomacy", "Diplomacy", "opinion"), ("trade", "Trade & wonders", "route") };
    string realmTab = "overview";
    /// A row of tabs: the chosen one lit, each with a dot when something there wants attention.
    Control TabStrip(string name, string current, (string id, string label, string icon)[] tabs, Func<string, bool> wants, Action<string> pick)
    {
        var row = Ui.Row(6); row.Name = name;
        foreach (var (id, label, icon) in tabs)
        {
            bool on = id == current;
            var t = new Tap(on ? Ui.Card2.Lerp(Ui.Lit, 0.16f) : Ui.Face, on ? Ui.Lit : Ui.Edge, 8, 10, 6, on ? 2 : 1) { Name = $"tab-{id}", SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, Ui.Px(38)) };
            var inner = Ui.Row(6, new IconView(icon, 15, on ? Ui.Lit : Ui.Ink2, true) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, Ui.Text(label, 13, on ? Ui.Ink : Ui.Ink2, 700, false, false));
            inner.Alignment = BoxContainer.AlignmentMode.Center;
            if (wants(id) && !on)
            {
                var dot = new Panel { Name = "dot", CustomMinimumSize = new Vector2(Ui.Px(7), Ui.Px(7)), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
                dot.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Gold, Ui.Gold, 4, 0, 0, 0));
                inner.AddChild(dot);
            }
            t.AddChild(inner);
            t.TooltipText = label;
            t.Pressed += () => { if (!on) pick(id); };
            row.AddChild(t);
        }
        return row;
    }

    void openRealm(bool keep = false, string? tab = null)
    {
        if (busy) return;
        casting = null;
        if (!keep) Sfx.tap();
        if (tab != null) realmTab = tab; else if (!keep) realmTab = "overview";
        int scroll = keep && shell?.Kind == "realm" ? shell.Scroll.ScrollVertical : 0;
        var p = s.players[ME];
        bool mine = myTurn();
        void go(Act a) { if (!mine) return; if (act(a)) { refresh(); if (!s.over) openRealm(true); } }
        Control offBtn(string id, string label, string? why, Action press, string kind = "act") => Ui.Off(Ui.Btn(label, kind, () => { if (Y(why)) { toast(why!); return; } press(); }, id), Y(why));
        var sh = MakeShell("realm", T.match.realm.title, CloseBtn("close-realm", () => { closeOverlay(); refresh(); }), 640);
        var pages = REALM_TABS.ToDictionary((t) => t.id, (t) => new List<Control?>());
        var kids = pages["overview"];

        // ways to win
        kids.Add(Ui.H4(T.match.realm.victory, 2, "star")); kids.Add(Ui.Muted(T.match.realm.victoryInfo, 13.5));
        var mineP = victoryProgress(s, ME);
        var rivalsP = s.players.Where((o) => o.id != ME && o.alive).Select((o) => (o, pr: victoryProgress(s, o.id))).ToList();
        var victories = Ui.Col(3); victories.Name = "victories";
        foreach (string k in EARLY_VICTORIES)
        {
            var me = mineP[k];
            var lead = Js.Sorted(rivalsP.Where((x) => hasMet(s, ME, x.o.id)), (a, b) => b.pr[k].have - a.pr[k].have).Select((x) => ((Player o, JsMap<Progress> pr)?)x).FirstOrDefault();
            double need = k == "conquest" && !me.open ? s.players.Count : me.need;
            bool show = me.open && lead != null && lead.Value.pr[k].have > (k == "conquest" ? 1 : 0);
            victories.AddChild(BoldLine(T.match.realm.kinds[k], $" · {T.match.realm.goals[k](need)} · {(me.open ? T.match.realm.youHave(me.have, me.need) : k == "league" ? T.match.realm.closedLeague : T.match.realm.closed)}{(show ? $" · {T.match.realm.rivalHas(RACES[lead!.Value.o.race].name, lead.Value.pr[k].have, lead.Value.pr[k].need)}" : "")}"));
        }
        kids.Add(victories);
        // diplo: what stands between this realm and others
        kids.Add(LedgerList("ledger-overview"));

        // this age: how much momentum, what it will make of the next age, and a golden age's dedication
        {
            int a = age(s);
            kids.Add(Ui.H4(T.match.era.title(p.era), 14, p.era == "golden" ? "star" : "turns"));
            if (a < 4)
            {
                double g = goldenAt(a), l = leanBelow(a);
                kids.Add(Ui.Muted(T.match.era.momentum(p.momentum, g, l, p.era == "lean"), 13.5));
                var bar = new Bar(Math.Min(1, p.momentum / g), p.momentum >= g ? Ui.Gold : p.momentum < l ? Ui.Warn : Ui.Lit, 0, 6) { Name = "momentum" };
                kids.Add(Ui.Margin(bar, 0, 2, 0, 4));
            }
            if (p.era == "golden")
            {
                if (p.dedication != null) kids.Add(Ui.Named(Ui.Row(7, new IconView("star", 14, Ui.Gold, true), Ui.Text(T.match.era.dedicated(DEDICATIONS[p.dedication].name, DEDICATIONS[p.dedication].desc), 13, Ui.Gold)), "dedication"));
                else kids.Add(Ui.Grid(2, DEDICATION_LIST.Select((d) => (Control?)Option($"dedicate-{d.id}", d.name, T.match.era.dedicate, d.desc, false,
                    () => go(new Act { type = "dedicate", job = d.id }), "star")).ToArray()));
            }
        }

        // government: its slots, filled with cards; the governments traditions have opened, each with what it gives and costs
        kids = pages["government"];
        var gov = govOf(s, ME);
        kids.Add(Ui.H4($"{T.match.realm.government} · {gov.name}", 2, "government"));
        if (!keep) { armedGov = null; armedCard = null; }
        if (inTurmoil(s, ME)) kids.Add(Ui.Named(Ui.Row(7, new IconView("turmoil", 16, Ui.Warn, true), Ui.Text(T.match.realm.turmoilNow(p.turmoilUntil!.Value), 13.5, Ui.Warn)), "turmoil-now"));
        kids.Add(Ui.Muted($"{gov.desc}. {T.match.realm.cost(gov.cost)}", 13.5));
        {
            // the slots, in their colours; a filled one shows its card and, tapped twice, puts it away
            var slots = slotsOf(s, ME);
            var placed = new Dictionary<string, List<string>> { ["martial"] = new(), ["economic"] = new(), ["civic"] = new(), ["wild"] = new() };
            foreach (var id in p.policies)
            {
                string k = POLICY_BY_ID[id].slot;
                if (k != "wild" && placed[k].Count < slots[k]) placed[k].Add(id); else placed["wild"].Add(id);
            }
            double fee = unslotCost(s, ME);
            kids.Add(Ui.Muted(fee == 0 ? T.match.realm.swapFree : T.match.realm.swapCost(fee), 13));
            var grid = new List<Control?>();
            foreach (string k in SLOT_KINDS)
                for (int n = 0; n < slots[k]; n++)
                {
                    string? card = n < placed[k].Count ? placed[k][n] : null;
                    grid.Add(SlotCard(k, card, card != null && armedCard == card, () =>
                    {
                        if (!mine || card == null) return;
                        string? why = unslotBlock(s, ME, card);
                        if (Y(why)) { toast(why!); return; }
                        if (armedCard != card) { armedCard = card; Sfx.tap(); openRealm(true); return; }
                        armedCard = null; go(new Act { type = "unslot", policy = card });
                    }, fee));
                }
            var slotGrid = Ui.Grid(2, grid.ToArray()); slotGrid.Name = "slots";
            kids.Add(slotGrid);
        }

        // cards open to the realm and not in a slot, by kind
        {
            var open = POLICIES.Where((x) => cardOpen(s, ME, x.id) && !p.policies.Contains(x.id)).ToList();
            kids.Add(Ui.H4(T.match.realm.policies, 14, "policy"));
            int closed = POLICIES.Count((x) => x.legacyOf == null && !cardOpen(s, ME, x.id));
            kids.Add(Ui.Row(8, Ui.Expand(Ui.Muted(open.Count == 0 ? T.match.realm.noCards : T.match.realm.cardsInfo, 13.5)),
                closed > 0 ? Ui.Btn(T.match.realm.moreCards(closed), "quiet", openTraditions, "open-traditions") : null));
            if (open.Count > 0 && open.All((x) => Y(slotBlock(s, ME, x.id)))) kids.Add(Ui.Named(Ui.Muted(T.match.realm.slotsFull, 13.5), "slots-full"));
            var cards = new List<Control?>();
            foreach (var x in open)
            {
                string? why = slotBlock(s, ME, x.id);
                var kindTag = Ui.Row(4, new IconView(SLOT_ICON[x.slot], 11, SlotColor(x.slot), true) { SizeFlagsVertical = SizeFlags.ShrinkCenter },
                    Ui.Text(Y(why) ? T.match.realm.cardOf(T.match.realm.slotName[x.slot]) : T.match.realm.slotIt(T.match.realm.slotName[x.slot]), 12, SlotColor(x.slot), 600, false, false));
                cards.Add(Option($"policy-{x.id}", x.name, null, x.desc, Y(why),
                    () => { if (Y(why)) { toast(why!); return; } go(new Act { type = "slot", policy = x.id }); }, SLOT_ICON[x.slot], kindTag));
            }
            if (cards.Count > 0) { var cg = Ui.Grid(2, cards.ToArray()); cg.Name = "policies"; kids.Add(cg); }
        }

        // governments
        {
            kids.Add(Ui.H4(T.match.realm.governments, 14, "realm"));
            if (Y(p.government) && p.government != "chiefdom" && !inTurmoil(s, ME)) kids.Add(Ui.Named(Ui.Muted(T.match.realm.turmoilWarn(TURMOIL_TURNS), 13.5), "turmoil-warn"));
            kids.Add(Ui.Grid(2, GOVERNMENTS.Where((g) => g.id != "chiefdom").Select((g) =>
            {
                bool current = gov.id == g.id;
                string? why = current ? T.match.realm.current : governBlock(s, ME, g.id);
                bool armed = armedGov == g.id && !Y(why);
                return (Control?)Option($"gov-{g.id}", g.name, armed ? T.match.realm.turmoilConfirm : why ?? T.match.realm.slotsOf(g.martial, g.economic, g.civic, g.wild), g.desc, Y(why) && !current, () =>
                {
                    if (Y(why)) { toast(why!); return; }
                    if (!mine) return;
                    if (bringsTurmoil(s, ME, g.id) && !armed) { armedGov = g.id; Sfx.tap(); toast(T.match.realm.turmoilWarn(TURMOIL_TURNS)); openRealm(true); return; }
                    armedGov = null; go(new Act { type = "govern", government = g.id });
                }, armed ? "turmoil" : "government", null, T.match.realm.cost(g.cost), current || armed);
            }).ToArray()));
        }

        kids = pages["overview"];
        // stockpiles: what is held, what comes in and what draws on it, and how long it will last
        {
            var inc = stockIncome(s, ME); var draw = stockDraw(s, ME);
            var held = STRATEGICS.Where((k) => p.stock.Get(k, 0) != 0 || inc.Get(k, 0) != 0 || draw.Get(k, 0) != 0).ToList();
            if (held.Count > 0)
            {
                kids.Add(Ui.H4(T.match.realm.stockpiles, 14, "supply"));
                var list = Ui.Col(3); list.Name = "stockpiles";
                foreach (string k in held)
                {
                    double runs = stockTurnsLeft(p.stock.Get(k, 0), inc.Get(k, 0), draw.Get(k, 0));
                    bool empty = p.@short.Contains(k), down = inc.Get(k, 0) * SUPPLY_EVERY < draw.Get(k, 0);
                    string tip = T.match.stockTip(RESOURCE_NAME[k], inc.Get(k, 0), draw.Get(k, 0), double.IsFinite(runs) && p.stock.Get(k, 0) > 0 ? Math.Ceiling(runs) : null) + (empty ? T.match.stockShort : "");
                    list.AddChild(Ui.Named(Ui.Row(9, new IconView(empty ? "illsupplied" : k, 16, empty || down ? Ui.Warn : Ui.Ink2, true),
                        Ui.Text(N(p.stock.Get(k, 0)), 14, empty ? Ui.Warn : Ui.Ink, 700, false, false), Ui.Text(tip, 13, empty || down ? Ui.Warn : Ui.Ink2)), $"stock-{k}"));
                }
                kids.Add(list);
            }
        }

        // rivals
        kids = pages["diplomacy"];
        kids.Add(Ui.H4(T.match.realm.rivals, 2, "attack"));
        var others = s.players.Where((o) => o.id != ME && o.alive).ToList();
        var met = others.Where((o) => hasMet(s, ME, o.id)).ToList();
        if (met.Count == 0) kids.Add(Ui.Muted(T.match.realm.noRivals, 13.5));
        else kids.Add(LedgerList("ledger")); // diplo
        // emergencies called on a realm for taking a capital
        foreach (var e in s.emergencies.Where((e) => e.until >= s.turn && e.target != ME && hasMet(s, ME, e.target)))
            kids.Add(Ui.Named(Ui.Row(7, new IconView("target", 16, Ui.Warn, true), Ui.Text(T.match.realm.emergency(raceName(e.target), e.until, atWar(s, ME, e.target)), 13, Ui.Warn)), $"emergency-{e.target}"));
        if (s.emergencies.Any((e) => e.until >= s.turn && e.target == ME))
            kids.Add(Ui.Named(Ui.Row(7, new IconView("target", 16, Ui.Warn, true), Ui.Text(T.match.realm.emergencyOnYou(s.emergencies.First((e) => e.target == ME).until), 13, Ui.Warn)), "emergency-me"));
        foreach (var o in met)
        {
            var w = warOf(s, ME, o.id); int tr = truceUntil(s, ME, o.id); var offer = offerFrom(s, o.id, ME);
            var row = new List<Control?>();
            var regard = DeepModels.Opinion(s, ME, o.id, order);
            if (offer != null)
            {
                row.Add(Ui.Btn(T.match.realm.accept, "primary", () => go(new Act { type = "answer", player = o.id, accept = true }), $"accept-{o.id}"));
                row.Add(Ui.Btn(T.match.realm.decline, "act", () => go(new Act { type = "answer", player = o.id, accept = false }), $"decline-{o.id}"));
            }
            else if (w != null) row.Add(offBtn($"peace-{o.id}", T.match.realm.offerPeace, peaceBlock(s, ME, o.id), () => go(new Act { type = "peace", player = o.id })));
            else
            {
                string? why = declareBlock(s, ME, o.id);
                // diplo: the war sheet says what war would cost before it is declared
                row.Add(Y(why) ? Ui.Off(Ui.Btn(T.diplo.declare, "act", () => toast(why!), $"war-{o.id}"), true)
                    : Ui.Btn(T.diplo.declare, "danger", () => { if (mine) openWarSheet(o.id); }, $"war-{o.id}"));
                row.AddRange(RivalOrders(o.id, mine, go));
            }
            string state = $"{(w != null ? T.match.realm.war(s.turn - w.since) : tr != 0 ? T.match.realm.truce(tr) : T.match.realm.peace)} · {T.match.realm.army(armyStrength(s, ME), armyStrength(s, o.id))}{(offer != null ? $" · {T.match.realm.offered}" : "")}";
            var block = new List<Control?> { Ui.Row(8, raceTag(o.id), Ui.Text(state, 12.5, Ui.Ink2)), RivalKnown(o.id), DenounceCountdown(o.id),
                OpinionBlock(regard, mine, (f) => { if (!mine) return; if (f()) { refresh(); if (!s.over) openRealm(true); } }),
                // war now would break a pact: what that costs is said before the button is pressed
                regard is { WarBreaksPact: true, WarWarning: not null } && w == null ? Ui.Named(Ui.Row(7, new IconView("pact", 15, Ui.Warn, true), Ui.Text(regard.WarWarning, 12.5, Ui.Warn)), $"war-warning-{o.id}") : null,
                Ui.Flow(row.ToArray()) };
            if (w == null)
            {
                // cause for war, or the cost of a surprise
                string? cause = casusBelli(s, ME, o.id);
                block.Insert(4, Ui.Named(Ui.Row(7, new IconView(cause != null ? "target" : "opinion", 14, cause != null ? Ui.Good : Ui.Ink2, true), Ui.Text(cause != null ? T.match.realm.cause(cause) : T.match.realm.noCause, 12.5, cause != null ? Ui.Good : Ui.Ink2)), $"cause-{o.id}"));
                // alliances: one standing, one offered to us, or the three that may be offered under a pact
                var al = allianceOf(s, ME, o.id);
                var alOffer = allianceOfferFrom(s, o.id, ME);
                if (al != null)
                    block.Add(Ui.Named(Ui.Row(7, new IconView("pact", 15, Ui.Good, true), Ui.Text(T.match.realm.allied(ALLIANCE_KINDS[al.kind].name, allianceLevel(s, al), ALLIANCE_KINDS[al.kind].desc), 12.5, Ui.Good)), $"alliance-{o.id}"));
                else if (alOffer != null)
                    block.Add(Ui.Named(Ui.Col(6, Ui.Tip(T.match.realm.allianceOffered(ALLIANCE_KINDS[alOffer.kind!].name, ALLIANCE_KINDS[alOffer.kind!].desc), true), Ui.Flow(
                        Ui.Btn(T.match.realm.accept, "primary", () => go(new Act { type = "pactAnswer", player = o.id, accept = true }), $"ally-yes-{o.id}"),
                        Ui.Btn(T.match.realm.decline, "act", () => go(new Act { type = "pactAnswer", player = o.id, accept = false }), $"ally-no-{o.id}"))), $"alliance-offer-{o.id}"));
                else if (pactUntil(s, ME, o.id) != 0)
                {
                    var abtns = ALLIANCE_KINDS.Select((kv) => (Control?)Ui.Tipped(offBtn($"ally-{kv.Key}-{o.id}", kv.Value.name, allianceBlock(s, ME, o.id, kv.Key), () => go(new Act { type = "ally", player = o.id, job = kv.Key })), kv.Value.desc)).ToArray();
                    var arow = Ui.Flow(abtns); arow.Name = $"alliances-{o.id}";
                    block.Add(arow);
                }
                // trade in gold and stockpiled resources
                string good(Bundle b) => b.kind == "gold" ? T.match.realm.trade.gold(b.n) : T.match.realm.trade.res(b.n, RESOURCE_NAME[b.kind]);
                var deal = dealFrom(s, o.id, ME);
                if (deal != null)
                {
                    string? why = dealBlock(s, o.id, ME, true);
                    var dealBox = Ui.Col(6, Ui.Tip(deal.terms != null ? T.diplo.offer(dealSideText(deal.terms.give, deal.terms.turns), dealSideText(deal.terms.get, deal.terms.turns)) : T.match.realm.trade.offer(good(deal.give), good(deal.get)), true), Ui.Flow(
                        offBtn($"deal-yes-{o.id}", T.match.realm.trade.accept, why, () => go(new Act { type = "deal", player = o.id, accept = true }), "primary"),
                        Ui.Btn(T.match.realm.decline, "act", () => go(new Act { type = "deal", player = o.id, accept = false }), $"deal-no-{o.id}")));
                    dealBox.Name = $"deal-{o.id}";
                    block.Add(dealBox);
                }
                if (!p.techs.Contains("trade")) block.Add(Ui.Muted(T.match.realm.trade.needTrade, 13));
                else
                {
                    var btns = new List<Control?>();
                    // what each side holds, earns and draws, so a trade can be judged
                    {
                        var od = stockDraw(s, o.id); var oi = stockIncome(s, o.id); var md = stockDraw(s, ME); var mi = stockIncome(s, ME);
                        var dealt = STRATEGICS.Where((r) => tradeQuote(s, ME, o.id, "buy", r) != null).ToList();
                        List<string> part(Player who, JsMap<double> inc, JsMap<double> draw) => dealt.Where((r) => who.stock.Get(r, 0) != 0 || inc.Get(r, 0) != 0 || draw.Get(r, 0) != 0)
                            .Select((r) => T.match.realm.trade.stock(RESOURCE_NAME[r], who.stock.Get(r, 0), inc.Get(r, 0), draw.Get(r, 0) / SUPPLY_EVERY)).ToList();
                        // diplo: their stocks only from access 2 (an envoy, a trade route or a pact), or while scried
                        var mineParts = part(p, mi, md); var theirParts = accessTier(s, ME, o.id) >= 2 || scries(s, ME, o.id) ? part(o, oi, od) : new List<string>();
                        if (mineParts.Count > 0 || theirParts.Count > 0)
                            block.Add(Ui.Named(Ui.Muted(string.Join(" — ", new[] { mineParts.Count > 0 ? T.match.realm.trade.stocks(T.match.realm.trade.you, mineParts) : "", theirParts.Count > 0 ? T.match.realm.trade.stocks(T.match.realm.trade.they, theirParts) : "" }.Where((x) => x != "")), 13), $"stocks-{o.id}"));
                    }
                    foreach (string r in STRATEGICS)
                    {
                        void offerBtn(string id, Act a, string label) => btns.Add(offBtn(id, label, canDo(s, a), () => go(a)));
                        if (o.stock.Get(r, 0) >= TRADE_LOT && tradeQuote(s, ME, o.id, "buy", r) is double g)
                            offerBtn($"buy-{r}-{o.id}", new Act { type = "trade", player = o.id, give = new Bundle { kind = "gold", n = g }, get = new Bundle { kind = r, n = TRADE_LOT } }, T.match.realm.trade.buy(TRADE_LOT, RESOURCE_NAME[r], g));
                        if (p.stock.Get(r, 0) >= TRADE_LOT && tradeQuote(s, ME, o.id, "sell", r) is double g2 && g2 > 0)
                            offerBtn($"sell-{r}-{o.id}", new Act { type = "trade", player = o.id, give = new Bundle { kind = r, n = TRADE_LOT }, get = new Bundle { kind = "gold", n = g2 } }, T.match.realm.trade.sell(TRADE_LOT, RESOURCE_NAME[r], g2));
                    }
                    block.Add(Ui.Muted($"{T.match.realm.trade.title} · {(tradeLinked(s, ME, o.id) ? T.match.realm.trade.linked : T.match.realm.trade.unlinked)}{(btns.Count > 0 ? "" : $" · {T.match.realm.trade.nothing}")}", 13));
                    if (btns.Count > 0) { var tradeRow = Ui.Flow(btns.ToArray()); tradeRow.Name = $"trade-{o.id}"; block.Add(tradeRow); }
                }
            }
            kids.Add(Ui.Margin(RivalBox($"rival-{o.id}", block.ToArray()), 0, 2, 0, 2));
        }
        if (others.Count > met.Count) kids.Add(Ui.Muted(T.match.realm.unmet(others.Count - met.Count), 13.5));

        // city-states
        kids.Add(Ui.H4(T.match.realm.states, 14, "city"));
        var states = cityStates(s).Where((c) => c.state!.met.Contains(ME)).ToList();
        kids.Add(Ui.Muted(states.Count == 0 ? T.match.realm.noStates : T.match.realm.thresholds(FRIEND_AT, ALLY_AT), 13.5));
        foreach (var c in states)
        {
            var k = STATE_KINDS[c.state!.kind];
            string st = standing(s, c, ME);
            var ally = s.players.FirstOrDefault((o) => o.alive && standing(s, c, o.id) == "ally");
            string? why = giftBlock(s, ME, c);
            string line = $"{T.match.realm.influence(c.state.influence[ME])} · {T.match.realm.standing[st]}{(st != "none" ? $" ({(st == "ally" ? k.ally : k.friend)})" : "")}{(ally != null && ally.id != ME ? $" · {T.match.realm.allyOf(RACES[ally.race].name)}" : "")}";
            var bonus = STATE_BONUSES.TryGetValue(c.state.bonus, out var bd) ? bd : null;
            kids.Add(Ui.Margin(RivalBox($"state-{c.id}",
                Ui.Col(1, Ui.Text($"{c.name} · {k.name}", 15, Ui.Ink, 700), Ui.Text(line, 12.5, Ui.Ink2),
                    bonus != null ? Ui.Row(6, new IconView("star", 12, st == "ally" ? Ui.Good : Ui.Gold, true), Ui.Text(T.match.realm.suzerain(bonus.name, bonus.desc, st == "ally"), 12.5, st == "ally" ? Ui.Good : Ui.Gold)) : null),
                Ui.Flow(offBtn($"gift-{c.id}", T.match.realm.gift(giftCost(age(s)), giftInfluence(s, ME)), why, () => go(new Act { type = "gift", city = c.id })),
                    Ui.Btn(T.match.realm.show, "act", () => { closeOverlay(); centre(c.x, c.y); select(Sel.City(c.id)); }, $"show-{c.id}"))), 0, 2, 0, 2));
        }

        // trade routes
        kids = pages["trade"];
        var routes = routesOf(s, ME);
        kids.Add(Ui.H4($"{T.match.realm.routes} · {T.match.realm.routeCount(routes.Count, routeCapacity(s, ME))}", 2, "route"));
        kids.Add(Ui.Muted(T.match.realm.routeHint, 13.5));
        foreach (var r in routes)
        {
            var from = cityById(s, r.from)!; var to = cityById(s, r.to)!; var ry = routeYield(s, r);
            var end = Ui.Icon("close", $"unroute-{r.from}", T.match.realm.endRouteTip, () => go(new Act { type = "unroute", from = r.from }), null, "mini");
            end.Disabled = !mine;
            kids.Add(QRow(null, T.match.realm.routeLine(from.name, to.name), ry.raided ? T.match.realm.raided : T.match.realm.routeYield(ry, r.until), "route", null, end));
        }

        // wonders
        kids.Add(Ui.H4(T.match.realm.wonders, 14, "wonder")); kids.Add(Ui.Muted(T.match.realm.fameEach(WONDER_FAME), 13.5));
        var wonderList = Ui.Col(3); wonderList.Name = "wonderlist";
        foreach (var w in WONDERS)
        {
            var at = wonderCity(s, w.id);
            bool seen = at != null && (at.owner == ME || p.explored[idx(s, at.x, at.y)] != 0);
            wonderList.AddChild(BoldLine(w.name, $" · {w.desc} · {(at != null ? T.match.realm.stands(seen ? at.name : "?", at.owner == ME ? T.match.realm.yours : raceName(at.owner)) : p.techs.Contains(w.tech) ? T.match.realm.unbuilt : T.match.needs(TECHS[w.tech].name))}"));
        }
        kids.Add(wonderList);
        // the tabs, above the scrolling page; a dot where something waits for an answer
        bool wants(string id) => id switch
        {
            "overview" => golden(s, ME) && p.dedication == null,
            "government" => DeepModels.CardsIdle(s, ME),
            "diplomacy" => s.players.Any((o) => o.id != ME && (offerFrom(s, o.id, ME) != null || pactOfferFrom(s, o.id, ME) != null || allianceOfferFrom(s, o.id, ME) != null || dealFrom(s, o.id, ME) != null)),
            _ => false,
        };
        sh.Top.AddChild(TabStrip("realm-tabs", realmTab, REALM_TABS, wants, (id) => { realmTab = id; Sfx.tap(); shell!.Scroll.ScrollVertical = 0; openRealm(true, id); }));
        Ui.Fill(sh.Body, pages[realmTab]);
        // one height for every tab, so the panel does not jump as they change
        sh.Wanted = new Vector2(sh.Width, Ui.Px(780));
        ShowPanel(sh);
        if (scroll != 0) { int keepAt = scroll; sh.Scroll.Fit(); Callable.From(() => { if (IsInstanceValid(sh.Scroll)) sh.Scroll.ScrollVertical = keepAt; }).CallDeferred(); }
    }
}
