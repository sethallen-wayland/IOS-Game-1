// The Reports panel (after the Godot game's Reports.cs): every city in a table that sorts by any column and opens the city on
// a click, and every unit with its health, where it is and what it is doing, chosen and looked at on a click.
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Fjell;

public sealed partial class Game
{
    bool reportsOpen;
    string reportsTab = "cities", reportsSort = "name"; bool reportsDesc;
    float reportsScroll;
    float unitCardTop = 9999;   // where the unit card begins this frame, so a centred panel stops short of it

    void ReportsPanel()
    {
        float w = Math.Min(760, scrW - 480), x = (scrW - w) / 2, y = 70, h = (selUnit != null ? unitCardTop - 10 : scrH - 16) - y;
        Panel(x, y, w, h);
        Eng.Text(x + 18, y + 32, "REPORTS", fontHead, Gold);
        if (Button(x + w - 44, y + 12, 28, 26, "×", true, 27)) { reportsOpen = false; return; }
        float tx = x + 140;
        foreach (var (k, label) in new[] { ("cities", "Cities"), ("units", "Units"), ("realm", "Realm"), ("events", "Events") })
        {
            if (Button(tx, y + 12, 90, 28, label, true, 0, reportsTab == k)) { reportsTab = k; reportsScroll = 0; }
            tx += 98;
        }
        float top = y + 56, bottom = y + h - 12;
        bool over = mx >= x && mx < x + w && my >= top && my < bottom;
        if (over && wheelNow != 0) reportsScroll = MathF.Max(0, reportsScroll - wheelNow * 40);
        if (reportsTab == "cities") CityTable(x, top, w, bottom); else if (reportsTab == "units") UnitTable(x, top, w, bottom); else if (reportsTab == "realm") RealmTable(x, top, w, bottom); else EventTable(x, top, w, bottom);
    }

    void CityTable(float x, float top, float w, float bottom)
    {
        var rows = s.cities.Where(c => c.owner == sight.player).Select(c =>
        {
            var yl = cityYields(s, c);
            double prod = Math.Max(1, besieged(s, c) ? Math.Floor(yl.total.Get("production", 0) / 2) : yl.total.Get("production", 0));
            string making = c.queue.Count == 0 ? "nothing" : itemName(s, c, c.queue[0]);
            double left = c.queue.Count == 0 ? 0 : Math.Max(1, Math.Ceiling((itemCost(s, c, c.queue[0]) - c.progress.Get(itemKey(c.queue[0]), 0)) / prod));
            return (c, size: (double)c.size, food: yl.total.Get("food", 0), prod: yl.total.Get("production", 0), gold: yl.total.Get("gold", 0),
                lore: yl.total.Get("lore", 0), mana: yl.total.Get("mana", 0), making, left);
        }).ToList();
        IEnumerable<(City c, double size, double food, double prod, double gold, double lore, double mana, string making, double left)> sorted = reportsSort switch
        {
            "size" => rows.OrderBy(r => r.size), "food" => rows.OrderBy(r => r.food), "prod" => rows.OrderBy(r => r.prod), "gold" => rows.OrderBy(r => r.gold),
            "lore" => rows.OrderBy(r => r.lore), "mana" => rows.OrderBy(r => r.mana), "making" => rows.OrderBy(r => r.making), _ => rows.OrderBy(r => r.c.name),
        };
        if (reportsDesc) sorted = sorted.Reverse();
        var cols = new (string key, string label, float width)[] { ("name", "City", 0), ("size", "Size", 56), ("food", "Food", 60), ("prod", "Prod.", 60), ("gold", "Gold", 60), ("lore", "Lore", 60), ("mana", "Mana", 60), ("making", "Making", 200) };
        float fixedW = cols.Sum(c => c.width), nameW = w - 36 - fixedW;
        float cx = x + 18;
        foreach (var (key, label, width) in cols)
        {
            float cw = width == 0 ? nameW : width;
            string l = label;
            bool hit = leftClick && !clickUsed && mx >= cx && mx < cx + cw && my >= top && my < top + 24;
            if (hit) { clickUsed = true; if (reportsSort == key) reportsDesc = !reportsDesc; else { reportsSort = key; reportsDesc = key != "name" && key != "making"; } Sfx.Tap(); }
            float lx = key == "name" ? cx : key == "making" ? cx + 16 : cx + cw - Eng.Width(l, fontSmall) - 8;
            Eng.Text(lx, top + 17, l, fontSmall, reportsSort == key ? Gold : Ink2);
            if (reportsSort == key) Eng.Box(lx, top + 21, Eng.Width(l, fontSmall), reportsDesc ? 2 : 1, 1, Gold);   // the sorted column, underlined (thick: high first)
            cx += cw;
        }
        float rowH = 30;
        var list = sorted.ToList();
        // the realm's totals, kept in view above the rows
        if (list.Count > 1)
        {
            Eng.Box(x + 12, top + 28, w - 24, rowH - 2, 5, new Rgba(0.93f, 0.74f, 0.41f, 0.10f));
            cx = x + 18;
            string[] tot = { $"All {list.Count} cities", $"{list.Sum(r => r.size):0}", $"{list.Sum(r => r.food):0}", $"{list.Sum(r => r.prod):0}", $"{list.Sum(r => r.gold):0}", $"{list.Sum(r => r.lore):0}", $"{list.Sum(r => r.mana):0}", "" };
            for (int k = 0; k < cols.Length - 1; k++)
            {
                float cw = cols[k].width == 0 ? nameW : cols[k].width;
                Eng.Text(k == 0 ? cx : cx + cw - Eng.Width(tot[k], fontSmall) - 8, top + 48, tot[k], fontSmall, Gold);
                cx += cw;
            }
            top += rowH;
        }
        float ry = top + 30 - reportsScroll;
        reportsScroll = Math.Clamp(reportsScroll, 0, MathF.Max(0, list.Count * rowH - (bottom - top - 30)));
        Eng.Clip(x, top + 28, w, bottom - top - 28);
        foreach (var r in list)
        {
            if (ry + rowH > top + 28 && ry < bottom)
            {
                bool hov = mx >= x + 12 && mx < x + w - 12 && my >= ry && my < ry + rowH - 2 && my > top + 28;
                Eng.Box(x + 12, ry, w - 24, rowH - 2, 5, new Rgba(1, 1, 1, hov ? 0.09f : 0.04f));
                if (hov && leftClick && !clickUsed) { clickUsed = true; reportsOpen = false; Choose(c: r.c.id); look = land.Nearest(Hex3.Centre(r.c.x, r.c.y), look) with { Y = 0 }; Sfx.Tap(); }
                cx = x + 18;
                string[] cells = { r.c.name, $"{r.size:0}", $"{r.food:0}", $"{r.prod:0}", $"{r.gold:0}", $"{r.lore:0}", $"{r.mana:0}", r.c.queue.Count == 0 ? "Nothing" : $"{r.making} · {r.left:0}" };
                for (int k = 0; k < cols.Length; k++)
                {
                    float cw = cols[k].width == 0 ? nameW : cols[k].width;
                    var ink = k == 7 && r.c.queue.Count == 0 ? Bad : k == 0 ? Ink : Ink2;
                    string t = cells[k];
                    while (t.Length > 3 && Eng.Width(t, fontSmall) > cw - 10) t = t[..^2] + "…";
                    Eng.Text(k == 0 ? cx : k == 7 ? cx + 16 : cx + cw - Eng.Width(t, fontSmall) - 8, ry + 20, t, fontSmall, ink);
                    if (k == 0 && r.c.capital) Eng.Diamond(cx + Eng.Width(t, fontSmall) + 10, ry + 15, 4, Rgba.Hex(0xd9a514));
                    cx += cw;
                }
            }
            ry += rowH;
        }
        Eng.Unclip();
        if (list.Count == 0) Eng.Text(x + 18, top + 56, "No cities yet.", fontSmall, Ink2);
    }

    void UnitTable(float x, float top, float w, float bottom)
    {
        var units = s.units.Where(u => u.owner == sight.player).OrderBy(u => unitDef(s, u).name).ThenBy(u => u.id).ToList();
        string State(Unit u) => u.carrier != null ? "aboard a ship" : u.asleep ? "asleep" : u.fortified > 0 ? "fortified" : u.exploring ? "exploring"
            : u.dest != null ? "on the move" : u.resting ? "healing" : u.guard ? "on guard" : u.moves > 0 ? "waiting for orders" : "done this turn";
        string Where(Unit u)
        {
            var c = s.cities.Where(c => c.owner == sight.player).OrderBy(c => dist(s, c.x, c.y, u.x, u.y)).FirstOrDefault();
            if (c == null) return "";
            int d = dist(s, c.x, c.y, u.x, u.y);
            return d == 0 ? $"in {c.name}" : $"{d} from {c.name}";
        }
        float rowH = 30, ry = top + 30 - reportsScroll;
        reportsScroll = Math.Clamp(reportsScroll, 0, MathF.Max(0, units.Count * rowH - (bottom - top - 30)));
        Eng.Text(x + 18, top + 17, "Unit", fontSmall, Ink2); Eng.Text(x + w * 0.38f, top + 17, "Health", fontSmall, Ink2); Eng.Text(x + w * 0.28f, top + 17, "Strength", fontSmall, Ink2);
        Eng.Text(x + w * 0.5f, top + 17, "Where", fontSmall, Ink2); Eng.Text(x + w * 0.74f, top + 17, "Doing", fontSmall, Ink2);
        Eng.Clip(x, top + 28, w, bottom - top - 28);
        foreach (var u in units)
        {
            if (ry + rowH > top + 28 && ry < bottom)
            {
                bool hov = mx >= x + 12 && mx < x + w - 12 && my >= ry && my < ry + rowH - 2 && my > top + 28;
                Eng.Box(x + 12, ry, w - 24, rowH - 2, 5, new Rgba(1, 1, 1, hov ? 0.09f : 0.04f));
                if (hov && leftClick && !clickUsed) { clickUsed = true; reportsOpen = false; Choose(u: u.id); look = land.Nearest(Hex3.Centre(u.x, u.y), look) with { Y = 0 }; Sfx.Tap(); }
                Eng.Text(x + 18, ry + 20, unitDef(s, u).name, fontSmall, Ink);
                if (unitDef(s, u).strength > 0) Eng.Text(x + w * 0.28f, ry + 20, $"{unitDef(s, u).strength:0}", fontSmall, Ink2);
                Eng.Box(x + w * 0.38f, ry + 11, 60, 7, 3, new Rgba(1, 1, 1, 0.08f));
                Eng.Box(x + w * 0.38f, ry + 11, 60 * (float)Math.Clamp(u.hp / 100, 0, 1), 7, 3, u.hp > 60 ? Rgba.Hex(0x5f9e4a) : u.hp > 30 ? Rgba.Hex(0xd6a21f) : Rgba.Hex(0xc2452f));
                Eng.Text(x + w * 0.5f, ry + 20, Where(u), fontSmall, Ink2);
                string st = State(u);
                Eng.Text(x + w * 0.74f, ry + 20, st, fontSmall, st == "waiting for orders" ? Gold : Ink2);
            }
            ry += rowH;
        }
        Eng.Unclip();
        if (units.Count == 0) Eng.Text(x + 18, top + 56, "No units.", fontSmall, Ink2);
    }

    /// Everything the realm has been told, newest first: a click goes to where it happened.
    void EventTable(float x, float top, float w, float bottom)
    {
        var rows = s.log.Where(l => l.player == sight.player && !Stale(l.text)).Reverse().Take(400).ToList();
        float rowH = 26, ry = top + 8 - reportsScroll;
        reportsScroll = Math.Clamp(reportsScroll, 0, MathF.Max(0, rows.Count * rowH - (bottom - top - 8)));
        Eng.Clip(x, top, w, bottom - top);
        int lastTurn = -1;
        foreach (var l in rows)
        {
            if (ry + rowH > top && ry < bottom)
            {
                bool go = l.x is int && l.y is int;
                bool hov = go && mx >= x + 12 && mx < x + w - 12 && my >= ry && my < ry + rowH - 2 && my > top;
                if (hov) Eng.Box(x + 12, ry, w - 24, rowH - 2, 5, new Rgba(1, 1, 1, 0.07f));
                if (l.turn != lastTurn) Eng.Text(x + 18, ry + 18, $"Turn {l.turn}", fontSmall, Gold);
                string t = Worded(l.text);
                float tw = w - 130;
                while (t.Length > 3 && Eng.Width(t, fontSmall) > tw) t = t[..^2] + "…";
                Eng.Text(x + 100, ry + 18, t, fontSmall, l.alert ? Bad : go ? Ink : Ink2);
                if (hov && leftClick && !clickUsed && l.x is int lx && l.y is int ly)
                {
                    clickUsed = true; reportsOpen = false;
                    var to = land.Nearest(Hex3.Centre(lx, ly), look) with { Y = 0 };
                    if (!scriptedRun && (to - look).Length() < 40) glideTo = to; else look = to;
                    Sfx.Tap();
                }
            }
            lastTurn = l.turn;
            ry += rowH;
        }
        Eng.Unclip();
        if (rows.Count == 0) Eng.Text(x + 18, top + 30, "Nothing has happened yet.", fontSmall, Ink2);
    }

    /// The realm as a whole: its strategic stocks, war weariness, and the world's dread with the realm's own taint.
    void RealmTable(float x, float top, float w, float bottom)
    {
        var p = s.players[sight.player];
        float cy = top + 8 - reportsScroll, lx = x + 18, rx = x + w - 18;
        Eng.Clip(x, top, w, bottom - top);
        void Head(string t) { Eng.Text(lx, cy + 16, t, fontSmall, Gold); cy += 26; }
        void Row(string a, string b, Rgba ink) { Eng.Text(lx + 6, cy + 16, a, fontSmall, Ink); Eng.Text(rx - Eng.Width(b, fontSmall), cy + 16, b, fontSmall, ink); cy += 22; }

        Head("STRATEGIC RESOURCES");
        var sb = stockBreakdown(s, sight.player);
        foreach (var k in STRATEGICS)
        {
            double have = p.stock.Get(k, 0); var b = sb.TryGetValue(k, out var bb) ? bb : null;
            double inc = b?.income ?? 0, draw = b?.draw ?? 0;
            bool shortNow = have <= 0 && draw > inc;
            string right = $"{have:0} in store   ·   +{inc:0} a turn" + (draw > 0 ? $"   ·   units draw {draw:0} every {SUPPLY_EVERY} turns" : "");
            if (shortNow) right = "none left: units that need it are ill-supplied";
            Row(RESOURCE_NAME[k], right, shortNow ? Bad : Ink2);
        }
        cy += 8;
        Head("WAR WEARINESS");
        double weary = Math.Min(WEARY_MAX, Math.Floor(p.weariness / WEARY_STEP));
        Row(weary > 0 ? "Your people tire of war" : "Your people are not weary of war", weary > 0 ? $"-{WEARY_PERCENT * weary:0}% to every yield" : "no loss", weary > 0 ? Bad : Ink2);
        cy += 8;
        Head("DREAD");
        if (s.dark.fallen) Row("The Citadel has been thrown down: dread is gone", "", Ink2);
        else
        {
            // where the Citadel stands, once the realm has seen its ground
            if (s.dark.city is int dc && cityById(s, dc) is City cit && sight.Known(idx(s, cit.x, cit.y)))
            {
                if (Button(rx - 150, cy - 30, 150, 26, "Show the Citadel", true))
                {
                    reportsOpen = false;
                    var to = land.Nearest(Hex3.Centre(cit.x, cit.y), look) with { Y = 0 };
                    if (!scriptedRun && (to - look).Length() < 40) glideTo = to; else look = to;
                }
            }
            Eng.Text(lx + 6, cy + 16, $"The world's dread: {s.dark.dread:0} of {DREAD_MAX:0}", fontSmall, Ink);
            Eng.Box(lx + 260, cy + 8, rx - lx - 260, 6, 3, new Rgba(1, 1, 1, 0.08f));
            Eng.Box(lx + 260, cy + 8, (rx - lx - 260) * (float)Math.Clamp(s.dark.dread / DREAD_MAX, 0, 1), 6, 3, new Rgba(0.62f, 0.36f, 0.85f));
            cy += 24;
            foreach (var d in DREAD_STEPS)
            {
                bool on = s.dark.band > DREAD_STEPS.IndexOf(d);
                string line = $"{d.at}  {d.name}: {d.effect}";
                foreach (var l in Wrap(line, fontSmall, w - 60)) { Eng.Text(lx + 6, cy + 16, l, fontSmall, on ? Bad : Ink2); cy += 19; }
                cy += 3;
            }
            double worst = s.players.Where(o => o.alive).Select(o => o.taint).DefaultIfEmpty(0).Max();
            Row("Your taint (your own share of the dread)", $"{Math.Floor(p.taint):0}   ·   the most any realm carries: {Math.Floor(worst):0}", Ink2);
        }
        reportsScroll = Math.Clamp(reportsScroll, 0, MathF.Max(0, cy + reportsScroll - bottom));
        Eng.Unclip();
    }
}
