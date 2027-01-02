// First contact and the end of a match (after the Godot game's Intro.cs and result page): when the player meets another
// people, a sheet introduces them (who they are, the rule they break, their own units and building); when the match ends,
// or the player's last city falls, a sheet says who won and how, with the map to look over and a way back to the menu.
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Fjell;

public sealed partial class Game
{
    static readonly Dictionary<string, string> Who = new()
    {
        ["humans"] = "Restless builders and traders of the green heartlands, the Ardeni raise crowded cities and fill them with guilds and quarters.",
        ["elves"] = "The Sylvaren are an old people of the great forest. They build within the woods and never fell a tree.",
        ["dwarves"] = "The Durn carve their halls under the mountains, deep-mining stone and iron and walking the high passes others cannot cross.",
        ["orcs"] = "Clans of the eastern steppe, the Gorrakh live for the fight and grow sullen when too long at peace.",
        ["darkelves"] = "The Nyxari of the dark wooded hills pay their way in mana as readily as in gold, and their sorcerers rule.",
        ["lizardfolk"] = "Cold-blooded and patient, the Sszathi glide through the southern marshes and jungles as if they were open road.",
        ["halflings"] = "Small folk of the western hills, the Hollin keep their burrows hidden and their pantries full.",
        ["drakkull"] = "Drake-riders of the southern fire hills, the Drakkull nest by volcanoes and fly where others march.",
        ["seaelves"] = "The Nerethi of the eastern isles are a people of the tide, as much at home on the waves as on land.",
        ["ashari"] = "Desert wanderers of the southern sands, the Ashari raise cities around oases and call up djinn from the dunes.",
        ["rimeborn"] = "Hardy folk of the frozen north, the Rimeborn thrive where snow and tundra kill others, and ride armoured bears to war.",
        ["barrowed"] = "The Barrowed rise from the misty northern moors: the dead who would not rest, at home in marsh and frozen fen.",
    };
    static readonly Dictionary<string, (string mine, string theirs)> How = new()
    {
        ["conquest"] = ("Every seat of power is yours.", "{0} hold every seat of power."),
        ["wonders"] = ("Your wonders will outlast the age.", "{0} raised enough wonders to be remembered above all."),
        ["league"] = ("The city-states stand with you.", "The city-states stand with {1}."),
        ["lore"] = ("The Great Working is finished.", "{0} finished the Great Working."),
        ["dominion"] = ("The land itself answers to you.", "The land itself answers to {1}."),
        ["fame"] = ("Your people stand above the rest.", "{0} earned more Fame."),
        ["last"] = ("No rival remains.", "{0} are the last realm standing."),
    };
    static readonly Dictionary<string, string> Kind = new()
    {
        ["conquest"] = "Conquest victory", ["wonders"] = "Wonder victory", ["league"] = "League victory", ["lore"] = "Ascendancy",
        ["dominion"] = "Dominion", ["fame"] = "Fame victory", ["last"] = "Last realm standing",
    };

    /// The result sheet is put aside while the player looks over the map.
    bool resultAside;

    /// Realms met and not yet introduced (kept in the save as Player.greeted, so none is missed).
    int? FreshContact()
    {
        var p = s.players[sight.player];
        p.greeted ??= new();
        return (p.metRealms ?? new()).Where(id => id != sight.player && id >= 0 && id < s.players.Count && s.players[id].alive && !p.greeted.Contains(id))
            .OrderBy(id => p.metOn.TryGetValue(id.ToString(), out var on) ? on : 0).ThenBy(id => id).Select(id => (int?)id).FirstOrDefault();
    }

    /// The introduction to a newly met people. True while it is open (nothing else is drawn under it).
    /// The opening of a match: who the player leads, how a match is won, and the first few things to do. Shown once (the
    /// player's own number in Player.greeted marks it as seen, so a saved game does not show it again).
    bool Welcomed() { var p = s.players[sight.player]; return p.greeted != null && p.greeted.Contains(sight.player); }
    bool WelcomePanel()
    {
        if (!MyTurn || s.over || Welcomed() || s.turn > 3) return false;
        var me = s.players[sight.player]; var d = RACES[me.race];
        float w = 600, x = (scrW - w) / 2, y = 100;
        var lines = new List<(string t, int face, Rgba c)>();
        void Add(string t, int face, Rgba c) { foreach (var l in Wrap(t, face, w - 48)) lines.Add((l, face, c)); }
        Add(Who.GetValueOrDefault(me.race, ""), fontBody, Ink);
        Add($"Your rule: {d.ruleText}", fontSmall, Ink2);
        lines.Add(("", fontSmall, Ink));
        lines.Add(("HOW A MATCH IS WON", fontSmall, Gold));
        Add("Conquest: hold every realm's capital.  League: ally with the city-states.  Ascendancy: rise through the five Circles of Power and finish the Great Working.  Dominion: shape a great share of the world with your magic.  If no one has won by turn " + s.maxTurns + ", the realm with the most Fame wins.", fontSmall, Ink);
        lines.Add(("", fontSmall, Ink));
        lines.Add(("YOUR FIRST STEPS", fontSmall, Gold));
        Add("1.  Found your capital: your settler is chosen, and the lens shows the best sites. Press B to found it where it stands.", fontSmall, Ink);
        Add("2.  Choose your path of magic in the Magic panel (M). It decides how your cities shape the land around them.", fontSmall, Ink);
        Add("3.  Send your warrior out to lift the clouds and find your neighbours. A scout, built in your city, explores on its own (X).", fontSmall, Ink);
        Add("4.  Press Return to end your turn. Tab jumps to whatever still waits for orders.", fontSmall, Ink);
        lines.Add(("", fontSmall, Ink));
        Add("F1 opens the encyclopedia and ? lists every key.", fontSmall, Ink2);
        float h = 104 + lines.Sum(l => Eng.LineHeight(l.face)) + 60;
        Panel(x, y, w, h);
        var col = Pal.Realm(s, sight.player);
        Eng.Box(x, y, w, 4, 2, Rg(col));
        Eng.Text(x + 24, y + 36, "A NEW REALM", fontSmall, Gold);
        Eng.Box(x + 24, y + 50, 40, 40, 20, Rg(col));
        Eng.Text(x + 76, y + 78, $"You lead the {d.name}", fontHead, Ink);
        float cy = y + 104;
        foreach (var (t, face, c) in lines) { cy += Eng.LineHeight(face); Eng.Text(x + 24, cy, t, face, c); }
        cy += 20;
        if (Button(x + 24, cy, 140, 34, "Begin", true, 13, true)) { me.greeted ??= new(); me.greeted.Add(sight.player); }
        return true;
    }

    bool IntroPanel()
    {
        if (!MyTurn || s.over || FreshContact() is not int realm) return false;
        var o = s.players[realm]; var d = RACES[o.race];
        float w = 560, x = (scrW - w) / 2, y = 110;
        var lines = new List<(string t, int face, Rgba c)>();
        void Add(string t, int face, Rgba c) { foreach (var l in Wrap(t, face, w - 48)) lines.Add((l, face, c)); }
        Add(Who.GetValueOrDefault(o.race, ""), fontBody, Ink);
        lines.Add(("", fontSmall, Ink));
        Add($"Their rule: {d.ruleText}", fontSmall, Ink);
        var units = d.units.Select(kv => $"{kv.Value.name} ({kv.Value.note})").Concat(UNITS.Values.Where(u => u.special && u.onlyRace == o.race).Select(u => $"{u.name} ({u.note})"));
        Add($"Their own units: {string.Join("; ", units)}", fontSmall, Ink2);
        Add($"Their own building: {d.building.name} ({d.building.desc})", fontSmall, Ink2);
        lines.Add(("", fontSmall, Ink));
        Add("Their leader watches you closely: what they think of you starts here.", fontSmall, Ink2);
        float h = 118 + lines.Sum(l => Eng.LineHeight(l.face)) + 56;
        Panel(x, y, w, h);
        var col = Pal.Realm(s, realm);
        Eng.Box(x, y, w, 4, 2, Rg(col));
        Eng.Text(x + 24, y + 36, "FIRST CONTACT", fontSmall, Gold);
        Eng.Box(x + 24, y + 50, 40, 40, 20, Rg(col));
        Eng.Text(x + 76, y + 76, $"You have met the {d.name}", fontHead, Ink);
        var p = s.players[sight.player];
        if (p.metOn.TryGetValue(realm.ToString(), out var on)) Eng.Text(x + 76, y + 96, $"Met on turn {on}", fontSmall, Ink2);
        float cy = y + 124;
        foreach (var (t, face, c) in lines) { cy += Eng.LineHeight(face); Eng.Text(x + 24, cy, t, face, c); }
        cy += 18;
        void Greeted() { p.greeted ??= new(); if (!p.greeted.Contains(realm)) p.greeted.Add(realm); }
        if (Button(x + 24, cy, 140, 34, "Greet them", true, 13, true)) Greeted();
        var cap = s.cities.FirstOrDefault(c => c.owner == realm && c.capital);
        if (cap != null && sight.Known(idx(s, cap.x, cap.y)) && Button(x + 176, cy, 180, 34, "Show their capital"))
        {
            Greeted(); look = land.Nearest(Hex3.Centre(cap.x, cap.y), look) with { Y = 0 }; Choose(c: cap.id);
        }
        return true;
    }

    /// The end of the match for the player: won, lost, or fallen. True while the sheet is open.
    bool ResultPanel()
    {
        var me = s.players[sight.player];
        bool fallen = !me.alive;
        if (!s.over && !fallen) return false;
        if (resultAside)
        {
            if (Button(scrW - 188, 62, 172, 34, "Back to the result")) resultAside = false;
            return false;
        }
        bool won = s.over && s.winner == sight.player;
        string key = s.victory ?? (s.over ? "fame" : "");
        string who = s.winner is int wi ? knownName(s, sight.player, wi) : "";
        string title = won ? "Victory" : "Defeat";
        string line = fallen && !won ? "Your last city has fallen."
            : How.TryGetValue(key, out var hw) ? (won ? hw.mine : string.Format(hw.theirs, Cap(who), who)) : "";
        string sub = s.over ? $"{Kind.GetValueOrDefault(key, "The match is over")} · turn {s.turn}" : $"Turn {s.turn}";
        // the standings: every realm the player has met (the rest stay unknown), by Fame
        var rows = s.players.Select((p, i) => (p, i)).Where(t => t.i == sight.player || (me.metRealms ?? new()).Contains(t.i) || resultAside)
            .OrderByDescending(t => t.i == s.winner ? 1 : 0).ThenByDescending(t => fame(s, t.i)).ToList();
        int unmet = s.players.Count - rows.Count;
        bool chart = fameByTurn.Count >= 3 && ReferenceEquals(fameOf, s);
        float w = 620, h = 272 + rows.Count * 26 + (unmet > 0 ? 24 : 0) + (chart ? 186 : 0), x = (scrW - w) / 2, y = Math.Max(70, (scrH - h) / 2 - 30);
        Panel(x, y, w, h);
        Eng.Box(x, y, w, 4, 2, won ? Gold : Bad);
        float tw = Eng.Width(title.ToUpperInvariant(), fontBig);
        Eng.Text(x + (w - tw) / 2, y + 84, title.ToUpperInvariant(), fontBig, won ? Gold : Bad);
        float cy = y + 122;
        foreach (var l in Wrap(line, fontBody, w - 60)) { Eng.Text(x + (w - Eng.Width(l, fontBody)) / 2, cy, l, fontBody, Ink); cy += Eng.LineHeight(fontBody); }
        Eng.Text(x + (w - Eng.Width(sub, fontSmall)) / 2, cy + 6, sub, fontSmall, Ink2);
        cy += 40;
        float[] cx = { x + 30, x + 300, x + 380, x + 460, x + 540 };
        string[] head = { "Realm", "Fame", "Cities", "Circle", "Shaped" };
        for (int k = 0; k < head.Length; k++) Eng.Text(cx[k], cy, head[k].ToUpperInvariant(), fontSmall, Gold);
        cy += 8; Eng.Line(x + 24, cy, x + w - 24, cy, 1, new Rgba(0.93f, 0.74f, 0.41f, 0.35f));
        foreach (var (p, i) in rows)
        {
            cy += 26;
            if (i == sight.player) Eng.Box(x + 20, cy - 18, w - 40, 24, 4, new Rgba(0.93f, 0.74f, 0.41f, 0.10f));
            Eng.Box(cx[0], cy - 12, 10, 10, 5, Rg(Pal.Realm(s, i)));
            string nm = (i == sight.player ? "You: " : "") + Cap(knownName(s, sight.player, i)) + (i == s.winner ? "  (winner)" : !p.alive ? "  (fallen)" : "");
            Eng.Text(cx[0] + 18, cy, nm, fontSmall, p.alive ? Ink : Ink2);
            Eng.Text(cx[1], cy, Math.Round(fame(s, i)).ToString(), fontSmall, Ink);
            Eng.Text(cx[2], cy, s.cities.Count(c => c.owner == i).ToString(), fontSmall, Ink);
            Eng.Text(cx[3], cy, p.circle.ToString(), fontSmall, Ink);
            Eng.Text(cx[4], cy, shapedCount(s, i).ToString(), fontSmall, Ink);
        }
        if (unmet > 0) { cy += 24; Eng.Text(cx[0], cy, $"{unmet} realm{(unmet == 1 ? "" : "s")} you never met", fontSmall, Ink2); }
        // Fame through the match, a line for each realm met (the player's the thickest)
        if (chart)
        {
            float gx = x + 60, gy = cy + 50, gw = w - 90, gh = 116;
            int t0 = fameByTurn.Keys.First(), t1 = Math.Max(fameByTurn.Keys.Last(), t0 + 1);
            double top = Math.Max(10, fameByTurn.Values.SelectMany((v) => rows.Select(r => r.i < v.Length ? v[r.i] : 0)).DefaultIfEmpty(10).Max());
            Eng.Text(x + 30, gy - 8, "FAME THROUGH THE MATCH", fontSmall, Gold);
            Eng.Line(gx, gy + gh, gx + gw, gy + gh, 1, new Rgba(1, 1, 1, 0.18f));
            Eng.Line(gx, gy + 4, gx, gy + gh, 1, new Rgba(1, 1, 1, 0.18f));
            string topL = $"{top:0}"; Eng.Text(gx - 8 - Eng.Width(topL, fontSmall), gy + 14, topL, fontSmall, Ink2);
            Eng.Text(gx, gy + gh + 18, $"turn {t0}", fontSmall, Ink2);
            string endL = $"turn {t1}"; Eng.Text(gx + gw - Eng.Width(endL, fontSmall), gy + gh + 18, endL, fontSmall, Ink2);
            foreach (var (p, i) in rows.OrderBy(r => r.i == sight.player ? 1 : 0))
            {
                var col = Rg(Pal.Realm(s, i)); float lw = i == sight.player ? 3 : 1.6f;
                float? px = null, py = null;
                foreach (var (t, v) in fameByTurn)
                {
                    if (i >= v.Length) continue;
                    float qx = gx + gw * (t - t0) / (float)(t1 - t0), qy = gy + gh - (float)(gh - 6) * (float)(v[i] / top);
                    if (px is float ax && py is float ay) Eng.Line(ax, ay, qx, qy, lw, col);
                    px = qx; py = qy;
                }
            }
            cy += 186;
        }
        float by = y + h - 56;
        if (Button(x + 30, by, 170, 36, "View the map")) { resultAside = true; sight = new Sight(s, sight.player, true); land.Dispose(); land = new Land(sight); land.Update(); land.Veil(); }
        if (Button(x + (w - 170) / 2, by, 170, 36, "Play again")) { resultAside = false; NewGame(me.race); }
        if (Button(x + w - 200, by, 170, 36, "Main menu", true, 13, true)) { resultAside = false; OpenMenu(); }
        return true;
    }
}
