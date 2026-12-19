// Rule checks for the first phase of the combat rework: breaking away from enemy fighters, support, walls as a layer of their
// own, war weariness, and the spoils of pillage.
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    static void Combat()
    {
        // the farthest a unit can get this turn, in tiles
        int Reach(State s, Unit u) => reachable(s, u).Keys.Select((i) => distI(s, idx(s, u.x, u.y), i)).DefaultIfEmpty(0).Max();

        Test("combat: breaking away from enemy fighters costs a move", () =>
        {
            var s = World();
            var w = U(s, 0, "warrior", 10, 10);
            Eq(Reach(s, w), 2, "a free warrior goes 2 tiles");
            U(s, 1, "warrior", 11, 10);
            Eq(Reach(s, w), 1, "an engaged warrior gets 1 tile away");
            var h = U(s, 0, "horseman", 10, 15); Tech(s, 0, "riding");
            Eq(Reach(s, h), 4, "a free horseman goes 4");
            U(s, 1, "spearman", 11, 15);
            Eq(Reach(s, h), 3, "an engaged horseman 3: cavalry pays it too");
        });
        Test("combat: only fighters engage, and fliers and ships are free of it", () =>
        {
            var s = World(new[] { "drakkull", "humans" });
            var w = U(s, 0, "warrior", 10, 10); U(s, 1, "archer", 11, 10);
            Eq(Reach(s, w), 2, "an archer beside does not hold it");
            var d = U(s, 0, "drakerider", 10, 15); U(s, 1, "warrior", 11, 15);
            True(Reach(s, d) >= 4, "a Drake rider flies off");
            var f = World(); C(f, 0, 3, 3); C(f, 1, 20, 18);
            for (int x = 5; x <= 15; x++) T(f, x, 10).terrain = "coast";
            Tech(f, 0, "sailing", "shipbuilding");
            var g = U(f, 0, "galley", 8, 10); U(f, 1, "warrior", 8, 9);
            Eq(Reach(f, g), 4, "a galley is not held by soldiers on the shore");
        });
        Test("combat: a defender gains +2 for each friend beside it, but not inside a city", () =>
        {
            var s = World();
            var a = U(s, 0, "warrior", 9, 10); var d = U(s, 1, "warrior", 10, 10);
            True(!previewAttack(s, a, d).defLines.Any((l) => l.Item1 == "Support"), "alone: no support");
            U(s, 1, "warrior", 11, 10); U(s, 1, "archer", 10, 11);
            Eq(previewAttack(s, a, d).defLines.First((l) => l.Item1 == "Support").Item2, 4.0, "two friends: +4");
            var c = C(s, 1, 20, 10, 3); var g = U(s, 1, "warrior", 20, 10); U(s, 1, "warrior", 21, 10);
            var b = U(s, 0, "warrior", 19, 10);
            True(!previewAttack(s, b, g).defLines.Any((l) => l.Item1 == "Support"), "no support in a city");
        });
        Test("combat: walls fall first; siege engines break them at full strength, archers at half, blades at 15%", () =>
        {
            var s = World();
            var c = C(s, 1, 10, 10, 3); c.buildings.Add("walls"); c.walls = WALL_HP;
            Tech(s, 0, "engineering", "archery");
            var cat = U(s, 0, "catapult", 12, 10); var arch = U(s, 0, "archer", 12, 11); var sw = U(s, 0, "warrior", 11, 10);
            var pc = previewCityAttack(s, cat, c); var pa = previewCityAttack(s, arch, c); var pm = previewCityAttack(s, sw, c);
            True(pc.toWalls > 0 && pc.toDefender == 0, "the walls take the catapult's blow, not the city");
            Eq(pc.toWalls, Math.Min(WALL_HP, damage(pc.attStr - pc.defStr)), "full damage from a siege engine");
            Eq(pa.toWalls, Math.Max(1, Js.Round(damage(pa.attStr - pa.defStr) * 0.5)), "half from an archer");
            Eq(pm.toWalls, Math.Max(1, Js.Round(damage(pm.attStr - pm.defStr) * 0.15)), "15% from a blade");
            True(!pm.kills, "a city behind standing walls cannot be taken");
            double hp = c.hp;
            fightCity(s, cat, c);
            Eq((c.walls, c.hp), (WALL_HP - pc.toWalls, hp), "the walls are hurt, the city is not");
            c.walls = 0;
            var after = previewCityAttack(s, arch, c);
            True(after.toWalls == 0 && after.toDefender > 0, "once the walls are down, the city itself is hit");
        });
        Test("combat: walls mend when left alone, and a version 10 save keeps its walls", () =>
        {
            var s = World(); C(s, 0, 4, 4, 3);
            var c = C(s, 1, 10, 10, 3); c.buildings.Add("walls"); c.walls = 40; c.hitTurn = -10;
            applyAction(s, new Act { type = "endTurn" });
            Eq(c.walls, 40 + WALL_REPAIR, "walls mend");
            var old = createGame(new GameConfig { seed = 3, size = "duel", players = new List<PlayerConfig> { new() { race = "humans", ai = true }, new() { race = "elves", ai = true } } });
            var wc = old.cities[0]; wc.buildings.Add("walls"); wc.hp = 270; wc.walls = 0; old.version = 10;
            var back = Json.Parse<State>(Json.Text(old));
            True(migrate(back), "it loads");
            var bc = back.cities.First((x) => x.id == wc.id);
            Eq((bc.walls, bc.hp), (70.0, 200.0), "health over 200 becomes walls");
        });
        Test("combat: war weariness grows in war, faster for the one who declared it, and costs yields", () =>
        {
            var s = World(null, 30, 24, true);
            C(s, 0, 4, 4, 4); C(s, 1, 20, 18, 4);
            s.wars.Add(new War { a = 0, b = 1, since = s.turn });
            wearyRound(s, 0); wearyRound(s, 1);
            Eq((s.players[0].weariness, s.players[1].weariness), (WEARY_DECLARED, WEARY_WAR), "the aggressor tires faster");
            s.players[0].weariness = 2 * WEARY_STEP;
            True(s.cities.Where((c) => c.owner == 0).All((c) => cityYields(s, c).percentLines.Any((l) => l.label == "War weariness" && l.n == -2 * WEARY_PERCENT)), "-10% of every yield in every city");
            s.wars.Clear();
            wearyRound(s, 0);
            Eq(s.players[0].weariness, 2 * WEARY_STEP - WEARY_PEACE, "peace eases it");
            s.players[1].government = "republic"; s.wars.Add(new War { a = 1, b = 0, since = s.turn });
            double before = s.players[1].weariness; wearyRound(s, 1);
            Eq(s.players[1].weariness - before, WEARY_DECLARED * 1.5, "a Republic tires half again as fast");
        });
        Test("combat: a soldier lost to another realm adds weariness to its owner", () =>
        {
            var s = World();
            C(s, 0, 4, 4, 3); C(s, 1, 20, 18, 3);
            var a = U(s, 0, "swordsman", 10, 10); var d = U(s, 1, "warrior", 11, 10); d.hp = 1;
            fightUnit(s, a, d);
            Eq(s.players[1].weariness, WEARY_LOSS, "the loser's realm tires");
        });
        Test("combat: pillaging an improvement pays gold", () =>
        {
            var s = World();
            C(s, 0, 4, 4, 3); C(s, 1, 12, 10, 3);
            T(s, 13, 10).improvement = "farm";
            var u = U(s, 0, "warrior", 13, 10);
            double gold = s.players[0].gold;
            applyAction(s, new Act { type = "pillage", unit = u.id });
            Eq(s.players[0].gold - gold, PILLAGE_GOLD, "an improvement");
        });
    }
}
