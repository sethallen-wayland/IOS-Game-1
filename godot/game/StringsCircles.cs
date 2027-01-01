// The text of the Circles of Power and the shaping of the land (CirclePanel.cs). Part of the same T table as Strings.cs.
using System;
using System.Collections.Generic;
using Meridian.Core;
using static Meridian.Core.Engine;

#pragma warning disable CS8981 // keys keep the lower-case style of Strings.cs
namespace Meridian.Game;

public static partial class T
{
    public static class circles
    {
        public const string title = "Circles of Power";
        public const string fifth = "Ascendant";
        public static string landShort(double n) => $"Shape {N(n)}";
        public static string tip(string circle, string school) => $"Your realm stands in the {circle}, on the path of {school}.\nLore and shaped land raise you to the next Circle (R).";
        public static string standing(string circle) => $"Your realm stands in the {circle}";
        public static string school(string name, string desc) => $"Your path is {name}: {desc.ToLowerInvariant()}.";
        public static string shapingHow(string school, string effect) =>
            $"Every city you hold slowly shapes the land in its borders to {school}: {effect}. Each city also draws 1 mana for every 2 shaped tiles in its borders. A Sanctum quarter and a bigger city shape faster.";
        public static readonly Dictionary<string, string> shapeEffect = new()
        {
            ["life"] = "desert and tundra turn to plains, plains to grassland and open grassland to forest, and a worked shaped tile gives +1 food",
            ["flame"] = "open ground smoulders into ash fields, and a worked shaped tile gives +1 production",
            ["sight"] = "the ground keeps its form and glimmers with ley-light, and a worked shaped tile gives +1 lore",
            ["shadow"] = "open lowland sinks into marsh, a worked shaped tile gives +1 more mana, and each tile shaped feeds the Dread",
        };
        public static string nextHead(string circle) => $"To rise to the {circle}";
        public static string loreLine(double have, double need, double turns) => $"Lore {N(have)} of {N(need)}" + (have >= need ? "" : $" · about {N(turns)} turn{S(turns)}");
        public static string landLine(double have, double need) => $"Shaped land {N(have)} of {N(need)} tiles";
        public const string rises = "Your realm rises as soon as it has both, at the start of a turn, and everything the Circle opens comes at once.";
        public const string listHead = "The five Circles";
        public static string costs(double lore, int land) => $"  ·  {N(lore)} lore, {land} shaped tiles";
        public const string ascendHead = "Ascendancy";
        public const string magic = "Magic", chooseSpell = "Choose", noSpell = "Nothing to study";
        public const string magicTip = "Open the spells of your paths (T).";
        public const string notePath = "Choose your realm's path of magic";
        public const string noteSecond = "The Third Circle opens a second path of magic";
        public const string pickHead = "Choose your path";
        public const string pickSecondHead = "Choose a second path";
        public static string pickHow(string race) => $"Your path decides how your cities shape the land, the spells you can study, and a boon every city gets. Your people lean to {race}: its spells cost a quarter less to study. You choose once.";
        public const string pickSecondHow = "A second path: every other tile your cities shape goes to it, its spells open for study, and every city gets its boon too. You choose once.";
        public const string raceMark = "  ★";
        public static string pathCard(string desc, string effect, string n, string yield) => $"{desc}. Land: {effect}. Every city: +{n} {yield}.";
        public static string secondNow(string school, string effect) => $"Your second path is {school}: every other tile goes to it ({effect}).";
        public const string workHead = "Workings";
        public static string workHow(double cost, bool used) => $"Once a turn your realm may spend {N(cost)} mana for a city to shape its next tile at once." + (used ? " You have done so this turn." : "");
        public static string workCity(string name, int shaped, int turns) => $"{name}: {shaped} shaped · next by itself in {turns} turn{S(turns)}";
        public static string workBtn(double cost) => $"Shape now · {N(cost)} mana";
        public static string ascendHow(int land) =>
            $"In the Fifth Circle, with {land} shaped tiles, a realm may begin the Great Working in one of its cities. Every realm is told when it begins, and if it is finished the realm ascends and wins. Taking or besieging that city stops it.";
    }
}
