// Rule checks for the walls' health bar over a city's name plate: only walled cities have one, it is the walls' share of their
// full health (Bastions included), it drops as siege engines break them, and it fills again as they mend.
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    static void WallBar()
    {
        Test("wall bar: a city without walls has none; with walls it starts whole", () =>
        {
            var s = World();
            var c = C(s, 1, 10, 10, 3);
            Eq(wallShare(s, c), (double?)null, "no walls, no bar");
            c.buildings.Add("walls"); c.walls = WALL_HP;
            Eq(wallShare(s, c), (double?)1.0, "whole walls, a full bar");
        });
        Test("wall bar: a siege engine's blow takes its share off the bar, and the bar never goes below empty", () =>
        {
            var s = World();
            var c = C(s, 1, 10, 10, 3); c.buildings.Add("walls"); c.walls = WALL_HP;
            Tech(s, 0, "engineering");
            var cat = U(s, 0, "catapult", 12, 10);
            double hit = previewCityAttack(s, cat, c).toWalls;
            fightCity(s, cat, c);
            Eq(wallShare(s, c), (double?)((WALL_HP - hit) / WALL_HP), "the bar is the walls left over their full health");
            c.walls = -5;
            Eq(wallShare(s, c), (double?)0.0, "broken walls: an empty bar, not a negative one");
        });
        Test("wall bar: Bastions raise the walls' full health, so the same walls fill less of the bar", () =>
        {
            var s = World();
            var c = C(s, 0, 10, 10, 3); c.buildings.Add("walls"); c.walls = WALL_HP;
            Tech(s, 0, "bastions");
            Eq(wallShare(s, c), (double?)(WALL_HP / (WALL_HP + BASTION_WALLS)), "100 of 150");
        });
        Test("wall bar: walls left alone mend, and the bar fills with them", () =>
        {
            var s = World(); C(s, 0, 4, 4, 3);
            var c = C(s, 1, 10, 10, 3); c.buildings.Add("walls"); c.walls = 40; c.hitTurn = -10;
            double before = wallShare(s, c)!.Value;
            applyAction(s, new Act { type = "endTurn" }); applyAction(s, new Act { type = "endTurn" });
            True(wallShare(s, c)!.Value > before, $"the bar grows from {before}");
        });
        Test("combat bars: the blow shown before an attack is the blow dealt, to the walls first and then to the city", () =>
        {
            var s = World();
            var c = C(s, 1, 10, 10, 3); c.buildings.Add("walls"); c.walls = 30;
            Tech(s, 0, "engineering");
            var cat = U(s, 0, "catapult", 11, 10);
            var pv = previewCityAttack(s, cat, c);
            double walls = c.walls, hp = c.hp;
            fightCity(s, cat, c);
            Eq((c.walls, c.hp), (Math.Max(0, walls - pv.toWalls), hp - pv.toDefender), "walls and city lose what the bars showed");
            c.walls = 0; var cat2 = U(s, 0, "catapult", 9, 10);
            var pv2 = previewCityAttack(s, cat2, c); hp = c.hp;
            fightCity(s, cat2, c);
            Eq(c.hp, hp - pv2.toDefender, "with the walls down, the city loses what its bar showed");
        });
        Test("combat bars: a city that was hit is in combat this turn and the next, then not, if left alone", () =>
        {
            var s = World(); C(s, 0, 4, 4, 3);
            var c = C(s, 1, 10, 10, 3);
            True(!underAttack(s, c), "untouched");
            Tech(s, 0, "engineering");
            fightCity(s, U(s, 0, "catapult", 11, 10), c);
            True(underAttack(s, c), "hit this turn");
            s.turn += 1; True(underAttack(s, c), "and the next");
            s.turn += 1; True(!underAttack(s, c), "then the bars go back to the plate's small ones");
        });
    }
}
