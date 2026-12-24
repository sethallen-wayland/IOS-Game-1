// Rule checks for the fate of a captured city (keep, sack, burn, give back) and for sieges (Siege.cs, state version 24).
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    /// Player 0 storms city `c` with a warrior from the tile west of it.
    static Unit Storm(State s, City c)
    {
        c.hp = 0; c.walls = 0;
        var w = U(s, 0, "warrior", c.x - 1, c.y);
        fightCity(s, w, c);
        return w;
    }
    /// Player 0's soldiers on `n` of the tiles around city `c`.
    static List<Unit> Ring(State s, City c, int n, string type = "warrior")
    {
        var ring = new List<Unit>();
        foreach (int i in neighbors(s, idx(s, c.x, c.y)).Take(n)) ring.Add(U(s, 0, type, i % s.w, i / s.w));
        return ring;
    }
    static void Rounds(State s) { applyAction(s, new Act { type = "endTurn" }); applyAction(s, new Act { type = "endTurn" }); }

    static void Siege()
    {
        Test("fate: a city taken by storm waits for its taker's choice, and is kept if the turn ends without one", () =>
        {
            var s = World(); C(s, 0, 3, 3); C(s, 1, 20, 20); var c = C(s, 1, 10, 10, 4);
            Storm(s, c);
            Eq((c.owner, c.fateFor, c.takenFrom), (0, (int?)0, (int?)1), "taken, its fate for player 0 to decide");
            True(canDo(s, new Act { type = "fate", city = c.id, fate = "keep" }) == null, "keeping it is allowed");
            True(canDo(s, new Act { type = "fate", city = c.id, fate = "loot" }) != null, "an unknown choice is refused");
            applyAction(s, new Act { type = "endTurn" });
            Eq((c.owner, c.fateFor), (0, (int?)null), "kept when the turn ended");
            True(canDo(s, new Act { type = "fate", city = c.id, fate = "sack" }) != null, "and too late to choose again");
        });
        Test("fate: sacking brings gold and leaves the city half its size, bare of buildings and restless", () =>
        {
            var s = World(); C(s, 0, 3, 3); C(s, 1, 20, 20); var c = C(s, 1, 10, 10, 6);
            Storm(s, c);
            c.buildings = new List<string> { "granary", "monument" };
            double gold = s.players[0].gold, worth = sackGold(s, c); int size = c.size;
            Eq(worth, Js.Round(SACK_BASE + SACK_PER_SIZE * size + SACK_PER_BUILDING * 2), "the sack's worth in the first age");
            applyAction(s, new Act { type = "fate", city = c.id, fate = "sack" });
            Eq(s.players[0].gold, gold + worth, "the gold");
            Eq((c.size, c.buildings.Count, c.owner, c.fateFor), (Math.Max(1, size / 2), 0, 0, (int?)null), "half its size, no buildings, still player 0's");
            True(c.loyalty <= LOYALTY_SACKED, "restless");
            True(s.memories.Any((m) => m.holder == 1 && m.of == 0 && m.kind == "sacked"), "its old owner remembers the sack");
        });
        Test("fate: burning razes the city and frees its land; a seat of power or a realm's only city cannot be burned", () =>
        {
            var s = World(); C(s, 0, 3, 3); var seat = C(s, 1, 20, 20); var c = C(s, 1, 10, 10, 3);
            Storm(s, c);
            int id = c.id; double gold = s.players[0].gold, worth = burnGold(s, c);
            applyAction(s, new Act { type = "fate", city = id, fate = "burn" });
            True(cityById(s, id) == null, "the city is gone");
            True(!s.tiles.Any((t) => t.city == id), "its land is free");
            Eq(s.players[0].gold, gold + worth, "half a sack's gold");
            True(s.memories.Any((m) => m.holder == 1 && m.of == 0 && m.kind == "burned"), "its old owner remembers the burning");
            Storm(s, seat);
            Eq(fateBlock(s, 0, seat, "burn"), "A seat of power cannot be burned", "a seat");
            var t = World(); var mine = C(t, 1, 20, 20); var lone = C(t, 1, 10, 10, 2);
            Storm(t, lone);
            Eq(fateBlock(t, 0, lone, "burn"), "Your only city cannot be burned", "player 0's only city");
        });
        Test("fate: a city can be given back to the realm that founded it, but not to the realm it was just taken from", () =>
        {
            var s = World(new[] { "humans", "elves", "orcs" }); C(s, 0, 3, 3); C(s, 1, 20, 20); C(s, 2, 25, 4);
            var c = C(s, 2, 10, 10, 3); c.owner = 1; // founded by the orcs, held by the elves
            Storm(s, c);
            Eq(returnTo(s, c, 0), (int?)2, "back to the orcs");
            var w = s.units.First((u) => u.owner == 0 && u.x == c.x && u.y == c.y);
            double fame = s.players[0].bonusFame;
            applyAction(s, new Act { type = "fate", city = c.id, fate = "return" });
            Eq((c.owner, c.fateFor), (2, (int?)null), "the orcs' again");
            True(!(w.x == c.x && w.y == c.y), "the taker's soldier stepped outside");
            True(opinion(s, 2, 0) > 0, "the orcs are grateful");
            Eq(s.players[0].bonusFame, fame + FREED_FAME, "Fame for it");
            var t = World(); C(t, 0, 3, 3); C(t, 1, 20, 20); var d = C(t, 1, 10, 10, 3);
            Storm(t, d);
            True(fateBlock(t, 0, d, "return") != null, "not back to the realm it was taken from");
        });
        Test("fate: computer players keep seats of power and decide before their turn ends", () =>
        {
            var s = World(new[] { "humans", "elves", "orcs" }); C(s, 1, 3, 3); var seat = C(s, 0, 20, 20); C(s, 0, 24, 12); C(s, 2, 4, 20);
            s.players[1].ai = true; s.current = 1;
            seat.hp = 0; seat.walls = 0;
            var w = U(s, 1, "warrior", 19, 20);
            fightCity(s, w, seat);
            Eq(seat.fateFor, (int?)1, "its fate waits");
            AiTurn(s);
            Eq((seat.owner, seat.fateFor), (1, (int?)null), "kept, and decided within the turn");
        });
        Test("siege: soldiers on three tiles around a city besiege it; it cannot mend or grow and its walls crumble", () =>
        {
            var s = World(); C(s, 0, 3, 3); C(s, 1, 20, 20); var c = C(s, 1, 10, 10, 3);
            c.buildings.Add("walls"); c.walls = WALL_HP; c.hp = 120; c.food = 5; c.hitTurn = -10;
            Ring(s, c, 2);
            applyAction(s, new Act { type = "endTurn" });
            Eq(c.siege, (int?)null, "two soldiers are not a siege");
            applyAction(s, new Act { type = "endTurn" });
            int third = neighbors(s, idx(s, c.x, c.y))[2]; U(s, 0, "warrior", third % s.w, third / s.w);
            double hp = c.hp;
            applyAction(s, new Act { type = "endTurn" });
            Eq((c.siege, c.siegeBy), ((int?)1, (int?)0), "three are");
            Eq(c.hp, hp, "no mending");
            Log1(s, 1, "is under siege");
            Rounds(s);
            Eq(c.siege, (int?)2, "a second turn");
            Eq(c.walls, WALL_HP - Math.Ceiling(wallMaxHp(s, c) * SIEGE_WALL_LOSS), "the walls crumble");
            True(c.food <= 5, "no growth");
        });
        Test("siege: when the ring breaks the siege is lifted", () =>
        {
            var s = World(); C(s, 0, 3, 3); C(s, 1, 20, 20); var c = C(s, 1, 10, 10, 3);
            var ring = Ring(s, c, 3);
            applyAction(s, new Act { type = "endTurn" });
            Eq(c.siege, (int?)1, "besieged");
            removeUnit(s, ring[0]);
            Rounds(s);
            Eq(c.siege, (int?)null, "lifted");
            Log1(s, 1, "siege of .* has been lifted");
        });
        Test("siege: a starved city without walls gives itself up with its buildings, but a realm's last city holds out", () =>
        {
            var s = World(); C(s, 0, 3, 3); C(s, 1, 20, 20); var c = C(s, 1, 10, 10, 5);
            c.buildings.Add("granary");
            Ring(s, c, 3);
            applyAction(s, new Act { type = "endTurn" });
            for (int k = 1; k < SIEGE_SURRENDER && c.owner == 1; k++) Rounds(s);
            Eq(c.owner, 0, $"given up after {SIEGE_SURRENDER} turns");
            True(c.buildings.Contains("granary"), "with its buildings");
            Eq(c.loyalty, LOYALTY_SURRENDERED, "and more loyal than one stormed");
            Eq(c.fateFor, (int?)0, "its fate is the taker's to decide");
            var t = World(); C(t, 0, 3, 3); var last = C(t, 1, 10, 10, 5);
            Ring(t, last, 3);
            applyAction(t, new Act { type = "endTurn" });
            for (int k = 0; k < SIEGE_SURRENDER + 3; k++) Rounds(t);
            Eq(last.owner, 1, "the last city never gives itself up");
            True(last.siege > SIEGE_SURRENDER, "though still besieged");
            Eq(last.hp >= 1, true, "starving, but standing");
        });
        Test("siege: a computer player leaves a walled city it besieges to starve rather than throw blades at its walls", () =>
        {
            var s = World(); C(s, 1, 3, 3); var c = C(s, 0, 10, 10, 3); C(s, 0, 20, 20);
            c.buildings.Add("walls"); c.walls = WALL_HP; c.siege = 2; c.siegeBy = 1;
            s.players[1].ai = true; s.current = 1;
            foreach (int i in neighbors(s, idx(s, c.x, c.y)).Take(3)) U(s, 1, "warrior", i % s.w, i / s.w);
            var acts = AiTurn(s);
            True(!acts.Any((a) => a.type == "attackCity" && a.city == c.id), "no blades thrown at the walls");
        });
    }
}
