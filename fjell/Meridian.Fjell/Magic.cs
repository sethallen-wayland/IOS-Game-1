// The realm's magic and news: the Magic panel (the path to walk, what to study, the spells to cast, with a target chosen on
// the map), promotions on the unit card, the city's Working (shape land now, for mana), and the notices each turn brings.
using System.Numerics;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Fjell;

public sealed partial class Game
{
    bool magicOpen;
    string? casting;
    float magicScroll;
    readonly List<LogEntry> notices = new();
    int seenLog;

    /// The notices meant for the player since they last looked.
    void TakeNotices()
    {
        if (seenLog > s.log.Count) seenLog = 0;
        foreach (var l in s.log.Skip(seenLog)) if (l.player == sight.player && !Stale(l.text)) { var t = Worded(l.text); notices.RemoveAll(n => n.text == t); notices.Add(new LogEntry { turn = l.turn, text = t, x = l.x, y = l.y, player = l.player, alert = l.alert, kind = l.kind }); }   // a reminder said again replaces the old one
        seenLog = s.log.Count;
        while (notices.Count > 6) notices.RemoveAt(0);
    }

    /// Lines the rules still write about systems the magic rebuild took out of sight (tradition and tech boosts, research,
    /// traditions, governments): the player has nothing to do with them, so they are not shown.
    static readonly string[] STALE = { "Inspiration:", "Insight:", "Researched ", "Tradition completed", "your government stands" };
    static bool Stale(string t) => STALE.Any(p => t.StartsWith(p) || t.Contains(p));

    /// Small wording fixes for this screen: the panel's real name and key, "an", and a repair read as one.
    static string Worded(string t) => t
        .Replace("answer in Realm", "answer in Realms (V)")
        .Replace(" a Ascendancy", " an Ascendancy")
        .Replace(" completed Repair ", " repaired its ");

    void DrawNotices()
    {
        float x = 16, y = MathF.Max(70, firstStepsBottom + 10), w = 430;   // under the First steps list while it shows
        for (int k = 0; k < notices.Count; k++)
        {
            var n = notices[k];
            var lines = Wrap(n.text, fontSmall, w - 56);
            float h = 14 + lines.Count * 19;
            uiRects.Add((x, y, w, h));
            Eng.Box(x, y, w, h, 8, new Rgba(0.06f, 0.06f, 0.07f, 0.86f));
            Eng.Box(x, y, 4, h, 2, n.alert ? Bad : Gold);
            for (int j = 0; j < lines.Count; j++) Eng.Text(x + 14, y + 22 + j * 19, lines[j], fontSmall, Ink);
            if (Button(x + w - 30, y + 6, 22, 22, "×")) { notices.RemoveAt(k); return; }
            bool over = mx >= x && my >= y && mx < x + w - 34 && my < y + h;
            if (over && leftClick && !clickUsed && n.x is int nx && n.y is int ny) { clickUsed = true; var to = land.Nearest(Hex3.Centre(nx, ny), look) with { Y = 0 }; if (!scriptedRun && (to - look).Length() < 40) glideTo = to; else look = to; }
            y += h + 6;
        }
        if (notices.Count > 1 && Button(x, y, 110, 26, "Clear all")) notices.Clear();
    }

    List<string> Wrap(string text, int face, float width)
    {
        var lines = new List<string>(); string cur = "";
        foreach (var word in text.Split(' '))
        {
            string next = cur.Length == 0 ? word : cur + " " + word;
            if (Eng.Width(next, face) > width && cur.Length > 0) { lines.Add(cur); cur = word; }
            else cur = next;
        }
        if (cur.Length > 0) lines.Add(cur);
        return lines;
    }

    /// What the top bar asks of the player's magic, if anything.
    string? MagicWants()
    {
        var p = s.players[sight.player];
        if (p.school == null) return "Choose your path";
        if (p.study == null && openStudies(s, sight.player).Count > 0) return "Choose a spell to study";
        return null;
    }

    void MagicPanel()
    {
        var p = s.players[sight.player];
        float w = 380, x = scrW - w - 16, y = 70, h = scrH - y - 16;
        Panel(x, y, w, h);
        Eng.Text(x + 18, y + 32, "MAGIC", fontHead, Gold);
        string head = $"{p.mana:0} mana   ·   casts {p.casts}/{castsAllowed(s, sight.player)} this turn   ·   {circleName(Math.Max(1, p.circle))}";
        Eng.Text(x + 18, y + 58, head, fontSmall, Ink);
        if (Button(x + w - 40, y + 12, 26, 24, "×")) { magicOpen = false; return; }

        float top = y + 74, bottom = y + h - 12;
        bool over = mx >= x && mx < x + w && my >= top && my < bottom;
        if (over && wheelNow != 0) magicScroll = MathF.Max(0, magicScroll - wheelNow * 40);
        Eng.Clip(x, top, w, bottom - top);
        float cy = top + 6 - magicScroll;

        void Head(string t) { Eng.Text(x + 18, cy + 16, t, fontSmall, Gold); cy += 26; }
        void Lines(string t, Rgba c) { foreach (var l in Wrap(t, fontSmall, w - 40)) { Eng.Text(x + 20, cy + 15, l, fontSmall, c); cy += 19; } cy += 4; }
        bool Row(string label, string sub, bool on, bool strong = false)
        {
            var subs = Wrap(sub, fontSmall, w - 56);   // a long line wraps inside the card, never past its edge
            if (subs.Count > 2) { subs = subs.Take(2).ToList(); subs[1] = subs[1].TrimEnd('.', ',', ' ') + "…"; }
            float rh = 26 + subs.Count * 18;
            bool visible = cy >= top - 1 && cy + rh <= bottom + 1;
            bool hit = visible && MyTurn && Button(x + 14, cy, w - 28, rh, "", on, 0, false);
            if (strong) Eng.Ring(x + 14, cy, w - 28, rh, 7, 2, Gold);
            Eng.Text(x + 26, cy + 19, label, fontSmall, on ? Ink : Ink2);
            for (int k = 0; k < subs.Count; k++) Eng.Text(x + 26, cy + 37 + k * 18, subs[k], fontSmall, Ink2);
            cy += rh + 4;
            return hit && on;
        }

        // the next Circle: the lore and the shaped land it needs, as two bars
        if (p.circle < CIRCLE_MAX)
        {
            int next = p.circle + 1;
            Head($"NEXT: THE {circleName(next).ToUpperInvariant()}");
            void Bar(string label, double have, double need)
            {
                Eng.Text(x + 20, cy + 15, label, fontSmall, Ink);
                string n = $"{Math.Min(have, need):0} / {need:0}";
                Eng.Text(x + w - 22 - Eng.Width(n, fontSmall), cy + 15, n, fontSmall, have >= need ? Gold : Ink2);
                Eng.Box(x + 20, cy + 22, w - 42, 5, 2.5f, new Rgba(1, 1, 1, 0.08f));
                Eng.Box(x + 20, cy + 22, (w - 42) * (float)Math.Clamp(have / Math.Max(1, need), 0, 1), 5, 2.5f, Gold);
                cy += 32;
            }
            Bar($"Lore  (+{inc.lore:0} a turn)", p.lore, CIRCLE_COST[next]);
            Bar("Shaped land", shapedCount(s, sight.player), CIRCLE_LAND[next]);
            cy += 4;
        }

        // the path: the first at once, a second from the third Circle
        Head("PATH");
        string walks = p.school == null ? "Your realm walks no path yet." : $"Your realm walks the path of {SCHOOL_BY_ID[p.school].name}" + (p.school2 != null ? $" and of {SCHOOL_BY_ID[p.school2].name}." : ".");
        Lines(walks, Ink);
        foreach (var sc in SCHOOLS)
        {
            if (pathBlock(s, sight.player, sc.id) != null) continue;
            var a = new Act { type = "path", job = sc.id };
            if (Row($"Walk the path of {sc.name}", sc.desc, canDo(s, a) == null, p.school == null)) Act(a);
        }

        // study
        Head("STUDY");
        if (p.study != null && SPELL_BY_ID.TryGetValue(p.study, out var st))
            Lines($"Studying {st.name}: {p.studyPts:0} of {studyCost(s, sight.player, st.id):0}, {studyTurns(s, sight.player, st.id)} turns.", Ink);
        else if (!openStudies(s, sight.player).Any()) Lines(p.school == null ? "Choose a path first: its spells open for study." : "Every spell open to you is known. Rising to the next Circle opens more.", Ink2);
        else Lines("Nothing is being studied: choose a spell below.", Bad);
        foreach (var d in openStudies(s, sight.player))
        {
            if (d.id == p.study) continue;
            var a = new Act { type = "study", spell = d.id };
            if (Row($"{d.name}  ·  {SCHOOL_BY_ID[d.school].name} {d.tier}", $"{studyTurns(s, sight.player, d.id)} turns  ·  {d.desc}", canDo(s, a) == null)) Act(a);
        }

        // spells known
        Head("SPELLS");
        if (p.spells.Count == 0) Lines("No spells studied yet.", Ink2);
        foreach (var id in p.spells)
        {
            if (!SPELL_BY_ID.TryGetValue(id, out var d)) continue;
            string? why = castReady(s, sight.player, id);
            string sub = why ?? $"{spellCost(s, sight.player, id):0} mana  ·  {d.desc}";
            if (Row(d.name + (casting == id ? "  (choose a tile)" : ""), sub, why == null, casting == id))
            {
                if (d.target is "realm" or "") { Act(new Act { type = "cast", spell = id, x = 0, y = 0 }); casting = null; }
                else { casting = id; magicOpen = false; }
            }
        }
        float used = cy + magicScroll - top;
        magicScroll = Math.Clamp(magicScroll, 0, MathF.Max(0, used - (bottom - top)));
        Eng.Unclip();
    }

    /// While a spell waits for its target, a banner says so; a click on the map casts it there.
    void CastingBanner()
    {
        if (casting == null || !SPELL_BY_ID.TryGetValue(casting, out var d)) return;
        string what = d.target switch
        {
            "ownUnit" => "one of your units", "ownCity" => "one of your cities", "ownTile" => "a tile of your land",
            "enemyUnit" => "an enemy unit", "enemyCity" => "an enemy city", _ => "a tile",
        };
        Note($"{d.name}: click {what}  (Esc or right-click to cancel)", 70, Gold);
        if (keysNow.Contains(27)) { keysNow.Remove(27); casting = null; }
    }
    bool CastAt(int x, int y)
    {
        if (casting == null) return false;
        var a = new Act { type = "cast", spell = casting, x = x, y = y };
        string? why = canDo(s, a);
        if (why != null) { Toast(why); return true; }
        Act(a); casting = null;
        return true;
    }

    /// The promotions a unit has earned, as buttons on its card.
    float Promotions(Unit u, float x, float y, float w)
    {
        if (!MyTurn || u.owner != sight.player || !promoOwed(u)) return y;
        var choices = promoChoices(s, u);
        if (choices.Count == 0) return y;
        Eng.Text(x, y + 14, "PROMOTION EARNED", fontSmall, Gold);
        float bx = x + Eng.Width("PROMOTION EARNED", fontSmall) + 14;
        foreach (var c in choices)
        {
            float bw = BtnW(c.name);
            if (bx + bw > x + w) break;
            if (Button(bx, y, bw, 24, c.name, true, 0, true)) { Act(new Act { type = "promote", unit = u.id, promo = c.id }); }
            bx += bw + 6;
        }
        return y + 30;
    }
}
