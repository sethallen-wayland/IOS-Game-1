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
        public static string ascendHow(int land) =>
            $"In the Fifth Circle, with {land} shaped tiles, a realm may begin the Great Working in one of its cities. Every realm is told when it begins, and if it is finished the realm ascends and wins. Taking or besieging that city stops it.";
    }
}
