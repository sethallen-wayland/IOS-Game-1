// The Realms panel: how near the player is to each way of winning, and the other realms, with war, peace, envoys, pacts
// and the offers they have made. A realm not yet met is shown only as an unknown realm, with nothing to do.
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Fjell;

public sealed partial class Game
{
    bool realmsOpen;
    float realmsScroll;
    int confirmWar = -1;

    static string Cap(string t) => t.Length == 0 ? t : char.ToUpperInvariant(t[0]) + t[1..];

    /// Offers waiting for the player's answer, for the top bar.
    int OffersWaiting() => s.players.Count(o => o.id != sight.player && o.alive && (
        canDo(s, new Act { type = "answer", player = o.id, accept = true }) == null ||
        canDo(s, new Act { type = "pactAnswer", player = o.id, accept = true }) == null ||
        canDo(s, new Act { type = "deal", player = o.id, accept = true }) == null));

    void RealmsPanel()
    {
        int me = sight.player;
        var p = s.players[me];
        float w = 400, x = scrW - w - 16, y = 70, h = scrH - y - 16;
        Panel(x, y, w, h);
        Eng.Text(x + 18, y + 32, "REALMS", fontHead, Gold);
        string fameHead = $"Fame {fame(s, me):0}   ·   {circleName(Math.Max(1, p.circle))}   ·   {s.turn} of {s.maxTurns} turns";
        Eng.Text(x + 18, y + 58, fameHead, fontSmall, Ink);
        // pointing at Fame: where it comes from
        if (mx >= x + 18 && mx < x + 18 + Eng.Width($"Fame {fame(s, me):0}", fontSmall) + 4 && my >= y + 42 && my < y + 64)
        {
            var b = fameBreakdown(s, me);
            var fl = new List<Line> { new("People in your cities", b.population), new("Crafts your Circles have opened", b.techs), new("Quarters", b.quarters), new("Buildings", b.buildings),
                new("Cities taken from their founders", b.conquest), new("Wonders", b.wonders), new("Allied city-states", b.allies), new("Deeds and awards", b.awards), new("The Citadel's shadow", b.shadow) }
                .Where(l => Math.Abs(l.n) >= 0.5).ToList();
            fameTip = fl;
        }
        if (Button(x + w - 40, y + 12, 26, 24, "×")) { realmsOpen = false; return; }

        float top = y + 74, bottom = y + h - 12;
        if (mx >= x && mx < x + w && my >= top && my < bottom && wheelNow != 0) realmsScroll = MathF.Max(0, realmsScroll - wheelNow * 40);
        Eng.Clip(x, top, w, bottom - top);
        float cy = top + 6 - realmsScroll;

        // the ways to win
        Eng.Text(x + 18, cy + 16, "THE WAYS TO WIN", fontSmall, Gold); cy += 26;
        var pr = victoryProgress(s, me);
        foreach (var (key, name) in new[] { ("conquest", "Conquest: hold every capital"), ("league", "League: allied city-states"), ("lore", "Ascendancy: the Circles and the Great Working"), ("dominion", "Dominion: shaped land") })
        {
            if (!pr.TryGetValue(key, out var g)) continue;
            Eng.Text(x + 20, cy + 15, name, fontSmall, g.open ? Ink : Ink2);
            string n = g.open ? $"{g.have}/{g.need}" : "closed";
            Eng.Text(x + w - 22 - Eng.Width(n, fontSmall), cy + 15, n, fontSmall, Ink2);
            Eng.Box(x + 20, cy + 21, w - 40, 4, 2, new Rgba(1, 1, 1, 0.08f));
            if (g.open && g.need > 0) Eng.Box(x + 20, cy + 21, (w - 40) * Math.Clamp(g.have / (float)g.need, 0, 1), 4, 2, Gold);
            cy += 32;
        }
        cy += 6;

        // the other realms
        Eng.Text(x + 18, cy + 16, "OTHER REALMS", fontSmall, Gold); cy += 26;
        foreach (var o in s.players)
        {
            if (o.id == me) continue;
            bool met = hasMet(s, me, o.id);
            string name = met ? Cap(knownName(s, me, o.id)) : "Unknown realm";
            string state = !o.alive ? "fallen" : !met ? "not yet met" : atWar(s, me, o.id) ? "at war with you" : "at peace with you";
            float rowTop = cy;
            if (met) Eng.Box(x + 16, cy + 4, 8, 8, 4, Rgba.Hex(uint.Parse(RACES[o.race].color.TrimStart('#'), System.Globalization.NumberStyles.HexNumber)));
            Eng.Text(x + 30, cy + 15, name, fontSmall, met ? Ink : Ink2);
            Eng.Text(x + w - 22 - Eng.Width(state, fontSmall), cy + 15, state, fontSmall, atWar(s, me, o.id) ? Bad : Ink2);
            cy += 24;
            if (!met || !o.alive) { cy += 6; continue; }
            // what their leader thinks of you, and their standing
            {
                double op = opinion(s, o.id, me);
                string mood = $"{moodText(op)}   ·   Fame {fame(s, o.id):0}   ·   {circleName(Math.Max(1, o.circle))}";
                Eng.Text(x + 30, cy + 13, mood, fontSmall, op <= -MOOD_AT ? Bad : op >= MOOD_AT ? Gold : Ink2);
                if (mx >= x + 30 && mx < x + w - 16 && my >= cy && my < cy + 20 && my >= top && my < bottom) moodTip = o.id;
                cy += 22;
                // how close they stand to a win, once they are halfway to one
                var theirs = victoryProgress(s, o.id);
                var best = EARLY_VICTORIES.Where(k => theirs.TryGetValue(k, out var g) && g.open && g.need > 0)
                    .Select(k => (k, g: theirs[k])).OrderByDescending(t => t.g.have / (double)t.g.need).FirstOrDefault();
                if (best.g != null && best.g.have * 2 >= best.g.need)
                {
                    string kn = best.k switch { "conquest" => "Conquest", "league" => "League", "lore" => "Ascendancy", _ => "Dominion" };
                    bool near = nearVictory(best.k, best.g);
                    Eng.Text(x + 30, cy + 13, near ? $"Close to a {kn} victory: {best.g.have}/{best.g.need}" : $"Nearest win: {kn} {best.g.have}/{best.g.need}", fontSmall, near ? Bad : Ink2);
                    cy += 22;
                }
            }

            // a deal they put to the player: what is on the table, before the buttons that answer it
            if (s.deals?.FirstOrDefault(dl => dl.from == o.id && dl.to == me) is Deal deal && cy >= top - 1 && cy + 20 <= bottom + 1)
            {
                foreach (var l in Wrap(DealText(deal), fontSmall, w - 60)) { Eng.Text(x + 30, cy + 15, l, fontSmall, Gold); cy += 19; }
                cy += 4;
            }
            // their offers first, then what the player may do
            var acts = new List<(string label, Act act, bool strong)>
            {
                ("Accept peace", new Act { type = "answer", player = o.id, accept = true }, true),
                ("Refuse peace", new Act { type = "answer", player = o.id, accept = false }, false),
                ("Accept pact", new Act { type = "pactAnswer", player = o.id, accept = true }, true),
                ("Refuse pact", new Act { type = "pactAnswer", player = o.id, accept = false }, false),
                ("Accept deal", new Act { type = "deal", player = o.id, accept = true }, true),
                ("Refuse deal", new Act { type = "deal", player = o.id, accept = false }, false),
                ("Offer peace", new Act { type = "peace", player = o.id }, false),
                ("Send envoy", new Act { type = "envoy", player = o.id }, false),
                ("Offer pact", new Act { type = "pact", player = o.id }, false),
                ("Research alliance", new Act { type = "ally", player = o.id, job = "research" }, false),
                ("Trade alliance", new Act { type = "ally", player = o.id, job = "trade" }, false),
                ("Military alliance", new Act { type = "ally", player = o.id, job = "military" }, false),
                ("Gift 50 gold", new Act { type = "giftGold", player = o.id, gold = 50 }, false),
                ("Denounce", new Act { type = "denounce", player = o.id }, false),
                ("Declare war", new Act { type = "declareWar", player = o.id }, false),
            };
            float bx = x + 30;
            foreach (var (label, act, strong) in acts)
            {
                if (canDo(s, act) != null) continue;
                float bw = BtnW(label);
                if (bx + bw > x + w - 16) { bx = x + 30; cy += 32; }
                bool visible = cy >= top - 1 && cy + 28 <= bottom + 1;
                string shown = label == "Declare war" && confirmWar == o.id ? "Click again: war" : label;
                bw = BtnW(shown);
                if (visible && MyTurn && Button(bx, cy, bw, 28, shown, true, 0, strong || shown != label))
                {
                    if (label == "Declare war" && confirmWar != o.id) confirmWar = o.id;
                    else { Act(act); confirmWar = -1; }
                }
                bx += bw + 6;
            }
            if (bx > x + 30) cy += 32;
            // trades they would take now, balanced with gold as they would have it
            if (MyTurn && !atWar(s, me, o.id))
                foreach (var (label, terms) in TradeOffers(o.id))
                {
                    bool visible = cy >= top - 1 && cy + 26 <= bottom + 1;
                    if (visible && Button(x + 30, cy, w - 60, 26, label, true)) { Act(new Act { type = "propose", player = o.id, terms = terms }); tradeCache.Clear(); }
                    cy += 30;
                }
            cy += 8;
            _ = rowTop;
        }
        // the city-states the realm knows: who each stands with, and the realm's influence; a click opens one
        var states = s.cities.Where(c => c.state != null && c.owner == NEUTRAL && c.state.met.Contains(me)).OrderBy(c => c.name).ToList();
        if (states.Count > 0)
        {
            cy += 4;
            Eng.Text(x + 18, cy + 16, "CITY-STATES", fontSmall, Gold); cy += 26;
            foreach (var c in states)
            {
                var st = c.state!;
                double mineInf = me < st.influence.Count ? st.influence[me] : 0;
                string ally = st.ally is int a ? (a == me ? "your ally" : hasMet(s, me, a) ? "ally of " + Cap(knownName(s, me, a)) : "ally of an unknown realm") : "no ally";
                bool hov = mx >= x + 14 && mx < x + w - 14 && my >= cy && my < cy + 22 && my >= top && my < bottom;
                if (hov) Eng.Box(x + 14, cy, w - 28, 22, 4, new Rgba(1, 1, 1, 0.07f));
                Eng.Text(x + 30, cy + 15, c.name, fontSmall, st.ally == me ? Gold : Ink);
                string right = $"{ally}   ·   you {mineInf:0}";
                Eng.Text(x + w - 22 - Eng.Width(right, fontSmall), cy + 15, right, fontSmall, Ink2);
                if (hov && leftClick && !clickUsed) { clickUsed = true; realmsOpen = false; Choose(c: c.id); Sfx.Tap(); }
                cy += 24;
            }
            cy += 8;
        }
        float used = cy + realmsScroll - top;
        realmsScroll = Math.Clamp(realmsScroll, 0, MathF.Max(0, used - (bottom - top)));
        Eng.Unclip();
        // pointing at a leader's mood: why they feel so, line by line, to the left of the panel
        if (moodTip is int who)
        {
            var ls = opinionLines(s, who, me).Where(l => Math.Abs(l.n) >= 0.5).ToList();
            if (ls.Count == 0) ls.Add(new Line("Nothing yet: you are new to each other", 0));
            float tw = ls.Max(l => Eng.Width(l.label, fontSmall)) + 80, th = 16 + ls.Count * 20, tx = x - tw - 10, ty = Math.Clamp(my - th / 2, 70, scrH - th - 16);
            Eng.Box(tx, ty, tw, th, 8, new Rgba(0.05f, 0.05f, 0.06f, 0.95f));
            for (int k = 0; k < ls.Count; k++)
            {
                var l = ls[k]; float ly = ty + 22 + k * 20;
                Eng.Text(tx + 12, ly, l.label, fontSmall, Ink);
                if (l.n != 0) { string n = l.n > 0 ? $"+{l.n:0}" : $"{l.n:0}"; Eng.Text(tx + tw - 12 - Eng.Width(n, fontSmall), ly, n, fontSmall, l.n > 0 ? Gold : Bad); }
            }
        }
        moodTip = null;
        if (fameTip is List<Line> ft && ft.Count > 0)
        {
            float tw = ft.Max(l => Eng.Width(l.label, fontSmall)) + 80, th = 16 + ft.Count * 20, tx = x - tw - 10, ty = y + 40;
            Eng.Box(tx, ty, tw, th, 8, new Rgba(0.05f, 0.05f, 0.06f, 0.95f));
            for (int k = 0; k < ft.Count; k++)
            {
                var l = ft[k]; float ly = ty + 22 + k * 20;
                Eng.Text(tx + 12, ly, l.label, fontSmall, Ink);
                string n = l.n > 0 ? $"+{l.n:0}" : $"{l.n:0}"; Eng.Text(tx + tw - 12 - Eng.Width(n, fontSmall), ly, n, fontSmall, l.n > 0 ? Gold : Bad);
            }
        }
        fameTip = null;
    }
    int? moodTip; List<Line>? fameTip;

    static string SideText(DealSide d, int turns)
    {
        var parts = new List<string>();
        if (d.gold > 0) parts.Add($"{d.gold:0} gold");
        if (d.perTurn > 0) parts.Add($"{d.perTurn:0} gold a turn for {turns} turns");
        foreach (var (k, n) in d.goods) if (n > 0) parts.Add($"{n:0} {k}");
        if (d.pact) parts.Add("a pact");
        return parts.Count > 0 ? string.Join(", ", parts) : "nothing";
    }
    static string BundleText(Bundle b) => b.n > 0 ? $"{b.n:0} {b.kind}" : "nothing";
    static string DealText(Deal d) => d.terms is DealTerms t
        ? $"Their offer: they give {SideText(t.give, t.turns)}, for {SideText(t.get, t.turns)}."
        : $"Their offer: they give {BundleText(d.give)}, for {BundleText(d.get)}.";

    readonly Dictionary<int, (string key, List<(string label, DealTerms terms)> offers)> tradeCache = new();
    /// Up to two strategic trades a realm would sign now: selling five of what the player has plenty of, or buying five of
    /// what it lacks, each balanced with gold by dealAsk. Worked out again only when the turn or the log moves on.
    List<(string label, DealTerms terms)> TradeOffers(int them)
    {
        int me = sight.player;
        string key = $"{s.turn}:{s.log.Count}:{s.players[me].gold:0}";
        if (tradeCache.TryGetValue(them, out var c) && c.key == key) return c.offers;
        var res = new List<(string, DealTerms)>();
        try
        {
            var pm = s.players[me]; var po = s.players[them];
            foreach (var g in STRATEGICS)
            {
                if (res.Count >= 2) break;
                DealTerms? t = null; bool sell = false;
                if (pm.stock[g] >= 8) { t = new DealTerms(); t.give.goods[g] = 5; sell = true; }
                else if (pm.stock[g] < 3 && po.stock[g] >= 8) { t = new DealTerms(); t.get.goods[g] = 5; }
                if (t == null || dealAsk(s, me, them, t) is not DealTerms bal || proposeBlock(s, me, them, bal) != null) continue;
                string name = RESOURCE_NAME[g].ToLowerInvariant();
                string label = sell ? $"Sell 5 {name} for {SideText(bal.get, bal.turns)}" : $"Buy 5 {name} for {SideText(bal.give, bal.turns).Replace($"5 {g}, ", "")}";
                res.Add((label, bal));
            }
        }
        catch { }
        tradeCache[them] = (key, res);
        return res;
    }
}
