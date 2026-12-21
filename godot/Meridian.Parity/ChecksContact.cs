// Rule checks for first contact: two realms meet however they come within sight of each other (units on land, ships at sea,
// land or a city in sight, or war), both are told at once, and each only once; an older save keeps who has been introduced.
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    static void Contact()
    {
        string Met0(State s, int o) => $"^First contact: you have met the {RACES[s.players[o].race].name}$";

        Test("contact: realms far apart have not met; a unit moving within sight meets, and both are told at once", () =>
        {
            var s = World(null, 30, 24, true);
            var mine = U(s, 0, "warrior", 5, 5); U(s, 1, "warrior", 9, 5);
            contactRound(s);
            True(!hasMet(s, 0, 1) && !s.log.Any((l) => l.kind == "contact"), "not yet");
            applyAction(s, new Act { type = "move", unit = mine.id, x = 6, y = 5 });
            applyAction(s, new Act { type = "move", unit = mine.id, x = 7, y = 5 });
            True(hasMet(s, 0, 1) && hasMet(s, 1, 0), "met, both ways");
            Eq(Log1(s, 0, Met0(s, 1)).kind, "contact", "the mover is told, as first contact");
            Log1(s, 1, Met0(s, 0));
            Eq((s.players[0].metOn["1"], s.players[1].metOn["0"]), (s.turn, s.turn), "on this turn, on both sides");
            True(s.players[0].metRealms.SequenceEqual(new[] { 1 }) && s.players[1].metRealms.SequenceEqual(new[] { 0 }), "kept on both sides");
        });
        Test("contact: told once only, however often they see each other after", () =>
        {
            var s = World(null, 30, 24, true);
            C(s, 0, 2, 22); C(s, 1, 27, 1);
            var mine = U(s, 0, "warrior", 5, 5); U(s, 1, "warrior", 7, 5);
            for (int k = 0; k < 3; k++) contactRound(s);
            applyAction(s, new Act { type = "move", unit = mine.id, x = 4, y = 5 });
            applyAction(s, new Act { type = "endTurn" }); applyAction(s, new Act { type = "endTurn" });
            Log1(s, 0, Met0(s, 1)); Log1(s, 1, Met0(s, 0));
        });
        Test("contact: a unit of theirs seeing yours is enough: the one who was seen is told too", () =>
        {
            var s = World(null, 30, 24, true);
            U(s, 0, "settler", 5, 5); var theirs = U(s, 1, "scout", 10, 5);
            int sight = unitSight(s, theirs);
            theirs.x = 5 + sight; contactRound(s);
            True(hasMet(s, 0, 1), $"their scout (sight {sight}) sees the settler");
            Log1(s, 0, Met0(s, 1)); Log1(s, 1, Met0(s, 0));
        });
        Test("contact: ships meeting at sea, far from any land of either, meet", () =>
        {
            var s = Sea((0, 0, 3, 23), (26, 0, 29, 23));
            Tech(s, 0, "sailing", "shipbuilding", "cartography"); Tech(s, 1, "sailing", "shipbuilding", "cartography");
            var g = U(s, 0, "galley", 12, 10); U(s, 1, "galley", 17, 10);
            contactRound(s);
            True(!hasMet(s, 0, 1), "not yet");
            applyAction(s, new Act { type = "move", unit = g.id, x = 13, y = 10 });
            applyAction(s, new Act { type = "move", unit = g.id, x = 14, y = 10 });
            applyAction(s, new Act { type = "move", unit = g.id, x = 15, y = 10 });
            True(hasMet(s, 0, 1), "the galleys meet");
            Log1(s, 0, Met0(s, 1)); Log1(s, 1, Met0(s, 0));
        });
        Test("contact: seeing their land is enough, before any city or unit of theirs is in sight", () =>
        {
            var s = World(null, 30, 24, true);
            var c = C(s, 1, 10, 12);
            int border = idx(s, 14, 12), at = idx(s, 16, 12);
            s.tiles[border].city = c.id;
            True(dist(s, 16, 12, 14, 12) == 2 && dist(s, 16, 12, c.x, c.y) > 3, "a spot that sees their land but not their city");
            U(s, 0, "warrior", at % s.w, at / s.w);
            True(visibleTiles(s, 0)[border] != 0 && visibleTiles(s, 0)[idx(s, c.x, c.y)] == 0, "their land in sight, their city not");
            contactRound(s);
            True(hasMet(s, 0, 1), "met at the border");
            var l = Log1(s, 0, Met0(s, 1));
            Eq((l.x, l.y), ((int?)(border % s.w), (int?)(border / s.w)), "told where: the land seen (their capital is out of sight)");
            Log1(s, 1, Met0(s, 0));
        });
        Test("contact: finding their city counts, as it always has; so does war; a fallen realm is not met", () =>
        {
            var s = World(new[] { "humans", "elves", "orcs" }, 30, 24, true);
            var c = C(s, 1, 20, 20); c.capital = true;
            s.players[0].explored[idx(s, 20, 20)] = 1;
            s.wars.Add(new War { a = 0, b = 2, since = 1 });
            contactRound(s);
            var l = Log1(s, 0, Met0(s, 1));
            Eq((l.x, l.y), ((int?)20, (int?)20), "at their capital, which has been found");
            Log1(s, 0, Met0(s, 2)); Log1(s, 2, Met0(s, 0));
            True(!hasMet(s, 1, 2), "the other two have not met");
            var t = World(null, 30, 24, true);
            U(t, 0, "warrior", 5, 5); U(t, 1, "warrior", 6, 5); t.players[1].alive = false;
            contactRound(t);
            True(!t.log.Any((x) => x.kind == "contact"), "nobody is told of a fallen realm");
        });
        Test("contact: a version 21 save keeps who has been met as introduced, and tells of any met but not yet told", () =>
        {
            var s = World(new[] { "humans", "elves", "orcs" }, 30, 24, true);
            C(s, 1, 20, 20); C(s, 2, 5, 20);
            s.players[0].explored[idx(s, 20, 20)] = 1; s.players[0].explored[idx(s, 5, 20)] = 1;
            s.players[0].metRealms = new List<int> { 1 }; s.players[1].metRealms = new List<int> { 0 }; s.players[0].metOn["1"] = 1; s.players[1].metOn["0"] = 1;
            s.version = 21; s.turn = 9;
            var back = Json.Parse<State>(Json.Text(s).Replace("\"greeted\":[],", ""));
            True(migrate(back) && back.version == STATE_VERSION, "brought up to date");
            True(back.players[0].greeted.SequenceEqual(new[] { 1 }), "the realm already met counts as introduced");
            True(back.players[0].metRealms.Contains(2) && !back.players[0].greeted.Contains(2), "the one found but never told is met now, not yet introduced");
            Log1(back, 0, Met0(back, 2));
            True(Logs(back, 0, Met0(back, 1)).Count == 0, "and nobody is told twice");
        });
        Test("contact: in a played match every meeting is told once to each side, and every realm met is in metRealms", () =>
        {
            var races = Balance.RacesFor("small", 4);
            var all = new List<LogEntry>();
            var end = Balance.Play(2468, "small", races, (st, a) => { foreach (var l in st.log) if (l.kind == "contact" && !all.Contains(l)) all.Add(l); }, 120);
            True(all.Count > 0, "some realms met");
            foreach (var g in all.GroupBy((l) => (l.player, l.text))) Eq(g.Count(), 1, $"told once: {g.Key}");
            foreach (var p in end.players) foreach (var o in end.players)
                if (p.id != o.id && p.alive && o.alive && hasMet(end, p.id, o.id)) True(p.metRealms.Contains(o.id), $"{p.race} has {o.race} in metRealms");
        });
        Test("contact: a notice never names a people its reader has not met (wonders, borders, cities taken or lost)", () =>
        {
            var s = World(new[] { "humans", "elves", "orcs" }, 30, 24, true);
            s.players[0].metRealms = new List<int> { 1 }; s.players[1].metRealms = new List<int> { 0 };
            Eq(knownAs(s, 0, 1, "have", "has"), "The Sylvaren have", "a realm met is named");
            Eq(knownAs(s, 0, 2, "have", "has"), "An unknown realm has", "one not met is not");
            Eq(knownName(s, 0, 2), "an unknown realm", "nor inside a sentence");
            Eq(noticeKind("An unknown realm has raised the Great Library"), "wonder", "still a wonder notice");
            var w = World(null, 30, 24, true); var c = C(w, 0, 10, 10, 9);
            Tech(w, 0, "runes", "scholarship", "academies", "irrigation", "farming", "storytelling");
            for (int x = 7; x <= 13; x++) for (int y = 7; y <= 13; y++) T(w, x, y).city = c.id;
            T(w, 12, 10).quarter = "academy"; c.quarters.Add(new CityQuarter { type = "academy", x = 12, y = 10 });
            foreach (var q in w.players) { q.metRealms.Clear(); for (int i = 0; i < q.explored.Count; i++) q.explored[i] = 0; }
            var next = neighbors(w, idx(w, 12, 10)).First((i) => i != idx(w, 11, 10) && i != idx(w, 10, 10) && w.tiles[i].quarter == null);
            applyAction(w, new Act { type = "queue", city = c.id, item = new QueueItem { kind = "wonder", id = "records", x = next % w.w, y = next / w.w } });
            c.progress[itemKey(c.queue[0])] = 9999; produce(w, c, 0);
            True(!hasMet(w, 1, 0), "the other realm has not met the builder");
            Eq(Log1(w, 1, "raised").text.Split(" raised")[0], "An unknown realm has", "a wonder raised by a realm not met: the builder is not named");
            var races = Balance.RacesFor("small", 4);
            var seen = new HashSet<LogEntry>(); var bad = new List<string>();
            Balance.Play(97531, "small", races, (st, a) =>
            {
                foreach (var l in st.log)
                {
                    if (!seen.Add(l) || l.player is not int to || to < 0) continue;
                    foreach (var o in st.players)
                        if (o.id != to && !hasMet(st, to, o.id) && l.text.Contains(RACES[o.race].name, StringComparison.Ordinal)) bad.Add($"{st.players[to].race}: {l.text}");
                }
            }, 150);
            True(bad.Count == 0, $"no unmet people named ({bad.Count}: {string.Join(" | ", bad.Take(3))})");
        });
    }
}
