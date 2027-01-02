// Tips: a short hint the first time something comes up (the first unit to move, the first city, the first war...), one at
// a time above the bottom of the screen, each shown once ever (remembered in the settings file, so a second match does not
// repeat them). Settings > "Tips" turns them off. Scripted runs show none unless --tips is given.
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Fjell;

public sealed partial class Game
{
    record Tip(string id, string text, Func<bool> when);
    List<Tip>? tipList;
    string? tipNow;

    List<Tip> Tips()
    {
        Player me() => s.players[sight.player];
        bool mine(Unit? u) => u != null && u.owner == sight.player;
        Unit? sel() => selUnit is int id ? unitById(s, id) : null;
        return tipList ??= new List<Tip>
        {
            new("found", "Press B, or Found city on the card, to build your capital where the settler stands. The numbers on the land rate each site: higher is better.",
                () => sel() is Unit u && mine(u) && u.type == "settler" && !s.cities.Any(c => c.owner == sight.player)),
            new("move", "Right-click a tile to send the chosen unit there. A dotted path shows the way and how many turns it takes.",
                () => sel() is Unit u && mine(u) && u.type != "settler" && u.moves > 0),
            new("city", "Your city works the tiles ringed in gold. Choose what to build on the right. As your realm rises through the Circles, each city shapes the land around it.",
                () => selCity != null),
            new("path", "Open Magic (M) and choose a path. It decides how your cities shape the land and which spells you can study.",
                () => me().school == null && s.turn >= 3 && s.cities.Any(c => c.owner == sight.player)),
            new("war", "You are at war. With a soldier chosen, point at an enemy: the preview shows both sides' strength before you strike with a right-click.",
                () => s.players.Any(o => o.id != sight.player && o.alive && atWar(s, sight.player, o.id))),
            new("circle", "A new Circle of Power: more of your land can be shaped, and new buildings and units open. Realms (V) shows every way to win.",
                () => me().circle >= 2),
            new("fame", $"If no one has won by turn {s.maxTurns}, the realm with the most Fame wins. Realms (V) shows how close each realm is to every victory.",
                () => s.turn >= s.maxTurns * 5 / 8),
            new("working", "A city can shape its next tile at once for mana: press Shape the land in its panel, once a turn for the whole realm. Shaped land gives its path's yield and mana.",
                () => selCity is int wc && cityById(s, wc) is City c && canDo(s, new Act { type = "shape", city = c.id }) == null),
            new("trade", "This city can open a trade route: pick a destination in its panel. Routes abroad earn gold and warm the realm at the other end.",
                () => selCity is int tc && cityById(s, tc) is City c && routeFrom(s, c.id) == null && routeTargets(s, sight.player, c).Any()),
            new("offer", "A realm has put an offer to you. Open Realms (V) to see the terms and accept or refuse them.",
                () => s.deals?.Any(d => d.to == sight.player) == true),
        };
    }

    /// The tip to show now, if any, drawn as a small card with a button that puts it away for good.
    void DrawTip(bool sheet)
    {
        if (!prefs.tips || s.over || sheet || !MyTurn || casting != null || (scriptedRun && !Host.Flag("tips"))) return;
        prefs.tipsSeen ??= new();
        // a tip whose moment has passed (the settler has founded its city) gives way; it may come back if the moment does
        if (tipNow == null || prefs.tipsSeen.Contains(tipNow) || Tips().FirstOrDefault(t => t.id == tipNow) is not Tip cur || !cur.when())
            tipNow = Tips().FirstOrDefault(t => !prefs.tipsSeen.Contains(t.id) && t.when())?.id;
        if (tipNow == null || Tips().FirstOrDefault(t => t.id == tipNow) is not Tip tip) return;
        float W = scrW, H = scrH, w = 540;
        var lines = Wrap(tip.text, fontSmall, w - 150);
        float h = Math.Max(56, 22 + lines.Count * 19), x = (W - w) / 2, y = H - 200 - h;
        if (selCity != null || magicOpen || realmsOpen || reportsOpen) x = MathF.Max(16, MathF.Min(x, W - 400 - w));   // clear of a side panel
        uiRects.Add((x, y, w, h));
        Eng.Box(x, y, w, h, 10, new Rgba(0.06f, 0.06f, 0.07f, 0.93f));
        Eng.Box(x, y, 4, h, 2, Gold);
        Eng.Text(x + 18, y + 20, "TIP", fontSmall, Gold);
        for (int k = 0; k < lines.Count; k++) Eng.Text(x + 56, y + 20 + k * 19, lines[k], fontSmall, Ink);
        if (Button(x + w - 86, y + (h - 30) / 2, 72, 30, "Got it"))
        {
            prefs.tipsSeen.Add(tip.id); tipNow = null; SavePrefs();
        }
    }

    // ---------------------------------------------------------------- First steps: the opening goals, ticked off as they are met

    record Step(string goal, string how, Func<bool> done);
    List<Step>? stepList;

    List<Step> Steps()
    {
        Player me() => s.players[sight.player];
        int mine() => s.cities.Count(c => c.owner == sight.player);
        return stepList ??= new List<Step>
        {
            new("Found your capital", "Choose your settler and press B.", () => mine() > 0),
            new("Choose what your capital builds", "Click the city, then pick from the list on the right.", () => s.cities.Any(c => c.owner == sight.player && c.queue.Count > 0)),
            new("Choose a path of magic", "Open Magic (M) and pick the path your realm will follow.", () => me().school != null),
            new("Study your first spell", "In Magic (M), choose a spell to study; lore pays for it.", () => me().study != null || me().spells.Count > 0),
            new("Meet another realm", "Send your scout out: press X with it chosen to explore.", () => s.players.Any(o => o.id != sight.player && hasMet(s, sight.player, o.id))),
            new("Found a second city", "Build a Settler in your capital and pick a site rated high.", () => mine() >= 2),
            new("Shape your first tile", "Cities shape the land as your realm rises; Shape the land in a city panel does it at once.", () => shapedCount(s, sight.player) > 0),
            new("Reach the Second Circle", "Gather lore, then rise a Circle in Magic (M).", () => me().circle >= 2),
        };
    }

    /// The First steps list, top left, while a new player still has goals left; each ticks off when met, and the list can be put away.
    float firstStepsBottom;
    void DrawFirstSteps(bool sheet)
    {
        firstStepsBottom = 0;
        if (!prefs.tips || !prefs.firstSteps || s.over || sheet || pinsOpen || pediaOpen || (scriptedRun && !Host.Flag("tips"))) return;
        var steps = Steps();
        int done = steps.Count(st => st.done());
        if (done == steps.Count) { prefs.firstSteps = false; SavePrefs(); return; }
        float x = 16, y = 70, w = 330;
        var next = steps.First(st => !st.done());
        var how = Wrap(next.how, fontSmall, w - 36);
        float h = 46 + steps.Count * 21 + 8 + how.Count * 18 + 10;
        uiRects.Add((x, y, w, h)); firstStepsBottom = y + h;
        Eng.Box(x, y, w, h, 10, new Rgba(0.06f, 0.06f, 0.07f, 0.9f));
        Eng.Text(x + 16, y + 26, $"FIRST STEPS   {done}/{steps.Count}", fontSmall, Gold);
        if (Button(x + w - 64, y + 8, 52, 24, "Hide")) { prefs.firstSteps = false; SavePrefs(); return; }
        float ly = y + 50;
        foreach (var st in steps)
        {
            bool ok = st.done(), isNext = st == next;
            Eng.Box(x + 16, ly - 11, 12, 12, 3, ok ? Gold : new Rgba(1, 1, 1, isNext ? 0.35f : 0.12f));
            Eng.Text(x + 38, ly, st.goal, fontSmall, ok ? Ink2 : isNext ? Ink : Ink2);
            ly += 21;
        }
        ly += 6;
        foreach (var l in how) { Eng.Text(x + 18, ly, l, fontSmall, Gold); ly += 18; }
    }
}
