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
}
