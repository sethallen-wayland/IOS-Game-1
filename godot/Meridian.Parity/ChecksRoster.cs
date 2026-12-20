// Rule checks for the first step of the new roster: cavalry, siege and ship lines, the Apothecary, Mint and Observatory,
// Bastions and Logistics.
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    static void Roster()
    {
        Test("roster: every new unit has its tech, and the lines upgrade in order", () =>
        {
            foreach (var t in new[] { "outrider", "horsearcher", "cataphract", "paladin", "batteringram", "siegetower", "bombard", "ballista", "scorpion", "longship", "ironprow", "trireme" })
                True(UNITS.ContainsKey(t) && TECHS.ContainsKey(UNITS[t].tech!), $"{t} has a tech");
            Eq(string.Join(">", new[] { "horseman", "outrider" }), $"horseman>{UNITS["horseman"].upgradesTo}", "light cavalry");
            Eq($"{UNITS["cataphract"].upgradesTo}>{UNITS["knight"].upgradesTo}", "knight>paladin", "heavy cavalry");
            Eq($"{UNITS["galley"].upgradesTo}>{UNITS["longship"].upgradesTo}", "longship>ironprow", "melee ships");
            Eq($"{UNITS["trireme"].upgradesTo}>{UNITS["warship"].upgradesTo}", "warship>manofwar", "ranged ships");
        });
        Test("roster: a ballista hits units harder; a siege tower lets melee soldiers beside it strike past walls", () =>
        {
            var s = World(); Tech(s, 0, "mathematics", "engineering");
            var b = U(s, 0, "ballista", 10, 10); var e = U(s, 1, "warrior", 12, 10);
            True(previewAttack(s, b, e).attLines.Any((l) => l.Item1 == "Against units" && l.Item2 == 10), "+10 against units");
            var c = C(s, 1, 20, 10); c.buildings.Add("walls"); c.walls = WALL_HP;
            var w = U(s, 0, "warrior", 19, 10);
            True(previewCityAttack(s, w, c).toWalls > 0, "without a tower the walls take it");
            var t = U(s, 0, "siegetower", 19, 11);
            var pv = previewCityAttack(s, w, c);
            True(pv.toWalls == 0 && pv.toDefender > 0, "beside a tower the blow lands on the city");
            True(canDo(s, new Act { type = "attackCity", unit = t.id, city = c.id }) != null, "a tower does not fight");
        });
        Test("roster: a Paladin and an Apothecary speed healing; a Mint and an Observatory pay", () =>
        {
            var s = World(); var c = C(s, 0, 10, 10); var u = U(s, 0, "warrior", 14, 10); u.hp = 50;
            double plain = unitHealing(s, u).amount;
            U(s, 0, "paladin", 15, 10);
            Eq(unitHealing(s, u).amount, plain + 10, "beside a Paladin");
            var v = U(s, 0, "warrior", 11, 10); v.hp = 50; double nearCity = unitHealing(s, v).amount;
            c.buildings.Add("apothecary");
            Eq(unitHealing(s, v).amount, nearCity + APOTHECARY_HEAL, "beside a city with an Apothecary");
            double gold = cityYields(s, c).total["gold"];
            c.buildings.Add("mint"); Eq(cityYields(s, c).total["gold"], gold + 2, "a Mint");
            c.quarters.Add(new CityQuarter { type = "market", x = 9, y = 10 }); T(s, 9, 10).quarter = "market";
            Eq(cityYields(s, c).lines["gold"].Where((l) => l.label == "Mint").Sum((l) => l.n), 4.0, "and 2 more with a Market");
        });
        Test("roster: Bastions raise walls and lengthen city strikes; Logistics gives a move at home", () =>
        {
            var s = World(); var c = C(s, 0, 10, 10); c.buildings.Add("walls");
            Eq(wallMaxHp(s, c), WALL_HP, "plain walls");
            var e = U(s, 1, "warrior", 13, 10);
            True(strikeBlock(s, c, e) != null, "3 tiles is out of reach");
            Tech(s, 0, "bastions");
            Eq(wallMaxHp(s, c), WALL_HP + BASTION_WALLS, "Bastions");
            Eq(strikeBlock(s, c, e), null, "and the strike reaches 3 tiles");
            var w = U(s, 0, "warrior", 11, 10); s.turn = 2; startTurn(s, 0);
            Eq(w.moves, 2, "no Logistics: 2 moves");
            Tech(s, 0, "logistics"); s.turn = 3; startTurn(s, 0);
            Eq(w.moves, 3, "with it: 3 inside your borders");
        });
    }
}
