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
        l.AddThemeFontSizeOverride("normal_font_size", Ui.Px(13)); l.AddThemeFontSizeOverride("bold_font_size", Ui.Px(13));
        l.AddThemeColorOverride("default_color", Ui.Ink2);
        l.AddThemeConstantOverride("line_separation", 2);
        l.Text = $"[color=#{Ui.Ink.ToHtml(false)}][b]{bold.Replace("[", "[lb]")}[/b][/color]{rest.Replace("[", "[lb]")}";
        return l;
    }

    void openRealm(bool keep = false)
    {
        if (busy) return;
        casting = null;
        if (!keep) Sfx.tap();
        int scroll = keep && shell?.Kind == "realm" ? shell.Scroll.ScrollVertical : 0;
        var p = s.players[ME];
        bool mine = myTurn();
        void go(Act a) { if (!mine) return; if (act(a)) { refresh(); if (!s.over) openRealm(true); } }
        Control offBtn(string id, string label, string? why, Action press, string kind = "act") => Ui.Off(Ui.Btn(label, kind, () => { if (Y(why)) { toast(why!); return; } press(); }, id), Y(why));
        var sh = MakeShell("realm", T.match.realm.title, CloseBtn("close-realm", () => { closeOverlay(); refresh(); }), 640);
        var kids = new List<Control?>();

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

        // government
        kids.Add(Ui.H4($"{T.match.realm.government} · {(Y(p.government) ? GOVERNMENTS.First((g) => g.id == p.government).name : T.match.realm.noGovernment)}", 14, "government"));
        if (age(s) < GOVERNMENT_AGE) kids.Add(Ui.Muted(T.match.realm.governLater, 13.5));
        else
        {
            if (!keep) armedGov = null;
            // each government shows what it gives and what it costs; a change of government warns of turmoil and asks twice
            if (inTurmoil(s, ME)) kids.Add(Ui.Named(Ui.Row(7, new IconView("turmoil", 16, Ui.Warn, true), Ui.Text(T.match.realm.turmoilNow(p.turmoilUntil!.Value), 13.5, Ui.Warn)), "turmoil-now"));
            else if (Y(p.government)) kids.Add(Ui.Named(Ui.Muted(T.match.realm.turmoilWarn(TURMOIL_TURNS), 13.5), "turmoil-warn"));
            kids.Add(Ui.Grid(2, GOVERNMENTS.Select((g) =>
            {
                bool current = p.government == g.id;
                string? why = current ? T.match.realm.current : governBlock(s, ME, g.id);
                bool armed = armedGov == g.id && !Y(why);
                return (Control?)Option($"gov-{g.id}", g.name, armed ? T.match.realm.turmoilConfirm : why ?? "", g.desc, Y(why) && !current, () =>
                {
                    if (Y(why)) { toast(why!); return; }
                    if (!mine) return;
                    if (bringsTurmoil(s, ME, g.id) && !armed) { armedGov = g.id; Sfx.tap(); toast(T.match.realm.turmoilWarn(TURMOIL_TURNS)); openRealm(true); return; }
                    armedGov = null; go(new Act { type = "govern", government = g.id });
                }, armed ? "turmoil" : "government", null, T.match.realm.cost(g.cost), current || armed);
            }).ToArray()));
        }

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

        // policies: opposed pairs side by side; the one closed by a choice stays in view, struck out
        var left = policiesLeft(s, ME);
        kids.Add(Ui.H4(T.match.realm.policies, 14, "policy"));
        kids.Add(Ui.Muted(left.Count > 0 ? T.match.realm.culture(Math.Floor(p.culture), policyCost(p.policies.Count), income(s, ME).culture) : T.match.realm.allPolicies, 13.5));
        kids.Add(Ui.Muted(T.match.realm.pairs, 13.5));
        var pairs = Ui.Col(6); pairs.Name = "policies";
        Control policy(PolicyDef x, PolicyDef opp)
        {
            bool has = p.policies.Contains(x.id), closed = p.policies.Contains(opp.id);
            string? why = has ? T.match.realm.adopted : closed ? T.match.realm.closedBy(opp.name) : adoptBlock(s, ME, x.id);
            var b = Option($"policy-{x.id}", x.name, has ? T.match.realm.adopted : closed ? T.match.realm.closedBy(opp.name) : Y(why) ? "" : T.match.realm.ready, x.desc, closed || (Y(why) && !has),
                () => { if (Y(why)) { toast(why!); return; } go(new Act { type = "adopt", policy = x.id }); }, has ? "check" : closed ? "closed" : "policy", null,
                has || closed ? null : T.match.realm.closes(opp.name), has, closed);
            b.SizeFlagsVertical = SizeFlags.Fill;
            return b;
        }
        foreach (var (a, b) in POLICY_PAIRS)
        {
            var pa = POLICIES.First((x) => x.id == a); var pb = POLICIES.First((x) => x.id == b);
            var or = Ui.Text(T.match.realm.versus, 12, Ui.Ink2, 600, false, false); or.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            pairs.AddChild(Ui.Row(7, policy(pa, pb), or, policy(pb, pa)));
        }
        kids.Add(pairs);

        // rivals
        kids.Add(Ui.H4(T.match.realm.rivals, 14, "attack"));
        var others = s.players.Where((o) => o.id != ME && o.alive).ToList();
        var met = others.Where((o) => hasMet(s, ME, o.id)).ToList();
        if (met.Count == 0) kids.Add(Ui.Muted(T.match.realm.noRivals, 13.5));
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
                row.Add(Y(why) ? Ui.Off(Ui.Btn(T.match.realm.declare, "act", () => toast(why!), $"war-{o.id}"), true)
                    : Ui.Confirm("danger", T.match.realm.declare, T.match.realm.declareConfirm, () => go(new Act { type = "declareWar", player = o.id }), $"war-{o.id}"));
            }
            string state = $"{(w != null ? T.match.realm.war(s.turn - w.since) : tr != 0 ? T.match.realm.truce(tr) : T.match.realm.peace)} · {T.match.realm.army(armyStrength(s, ME), armyStrength(s, o.id))}{(offer != null ? $" · {T.match.realm.offered}" : "")}";
            var block = new List<Control?> { Ui.Row(8, raceTag(o.id), Ui.Text(state, 12.5, Ui.Ink2)),
                OpinionBlock(regard, mine, (f) => { if (!mine) return; if (f()) { refresh(); if (!s.over) openRealm(true); } }),
                // war now would break a pact: what that costs is said before the button is pressed
                regard is { WarBreaksPact: true, WarWarning: not null } && w == null ? Ui.Named(Ui.Row(7, new IconView("pact", 15, Ui.Warn, true), Ui.Text(regard.WarWarning, 12.5, Ui.Warn)), $"war-warning-{o.id}") : null,
                Ui.Flow(row.ToArray()) };
            if (w == null)
            {
                // trade in gold and stockpiled resources
                string good(Bundle b) => b.kind == "gold" ? T.match.realm.trade.gold(b.n) : T.match.realm.trade.res(b.n, RESOURCE_NAME[b.kind]);
                var deal = dealFrom(s, o.id, ME);
                if (deal != null)
                {
                    string? why = dealBlock(s, o.id, ME, true);
                    var dealBox = Ui.Col(6, Ui.Tip(T.match.realm.trade.offer(good(deal.give), good(deal.get)), true), Ui.Flow(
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
                        var mineParts = part(p, mi, md); var theirParts = part(o, oi, od);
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
            kids.Add(Ui.Margin(RivalBox($"state-{c.id}",
                Ui.Col(1, Ui.Text($"{c.name} · {k.name}", 15, Ui.Ink, 700), Ui.Text(line, 12.5, Ui.Ink2)),
                Ui.Flow(offBtn($"gift-{c.id}", T.match.realm.gift(giftCost(age(s)), giftInfluence(s, ME)), why, () => go(new Act { type = "gift", city = c.id })),
                    Ui.Btn(T.match.realm.show, "act", () => { closeOverlay(); centre(c.x, c.y); select(Sel.City(c.id)); }, $"show-{c.id}"))), 0, 2, 0, 2));
        }

        // trade routes
        var routes = routesOf(s, ME);
        kids.Add(Ui.H4($"{T.match.realm.routes} · {T.match.realm.routeCount(routes.Count, routeCapacity(s, ME))}", 14, "route"));
        kids.Add(Ui.Muted(T.match.realm.routeHint, 13.5));
        foreach (var r in routes)
        {
            var from = cityById(s, r.from)!; var to = cityById(s, r.to)!; var ry = routeYield(s, r);
            var end = Ui.Icon("close", $"unroute-{r.from}", T.match.realm.endRouteTip, () => go(new Act { type = "unroute", from = r.from }), null, "mini");
            end.Disabled = !mine;
            kids.Add(QRow(null, T.match.realm.routeLine(from.name, to.name), ry.raided ? T.match.realm.raided : T.match.realm.routeYield(ry.gold, ry.lore, r.until), "route", null, end));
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
        Ui.Fill(sh.Body, kids);
        ShowPanel(sh);
        if (scroll != 0) { int keepAt = scroll; sh.Scroll.Fit(); Callable.From(() => { if (IsInstanceValid(sh.Scroll)) sh.Scroll.ScrollVertical = keepAt; }).CallDeferred(); }
    }
}
