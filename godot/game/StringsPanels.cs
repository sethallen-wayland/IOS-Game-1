// The text of the panels group's additions: the top bar's breakdowns, the victory bars, the city panel's touches, the research
// search and hover cards, the Reports panel and the encyclopedia with its pages on the rules. Kept apart from Strings.cs only so
// that it merges cleanly; it is part of the same T table.
using System;
using System.Collections.Generic;
using System.Linq;
using Meridian.Core;
using static Meridian.Core.Engine;

#pragma warning disable CS8981 // keys keep the TypeScript names, as in Strings.cs
namespace Meridian.Game;

public static partial class T
{
    public static class panels
    {
        static string N(double n) => Js.Str(n);
        static string S(double n) => n == 1 ? "" : "s";

        // ---- the top bar's breakdowns ----
        public static class src
        {
            public static string head(string name, double have, double per) => $"{name}: {N(have)} · {signed(per)} a turn";
            public static string fameHead(double have) => $"Fame: {N(have)}";
            public const string total = "A turn", byCity = "By city", fameTotal = "Fame";
            /// The names of the lines the rules mark with "@".
            public static readonly Dictionary<string, string> special = new()
            {
                ["@percent"] = "Percent changes and rounding", ["@rounding"] = "Rounding", ["@unitUpkeep"] = "Unit upkeep", ["@buildingUpkeep"] = "Building upkeep",
                ["@manaUpkeep"] = "Upkeep paid in mana", ["@heroGifts"] = "Heroes' gifts",
            };
            public static string label(string l) => special.TryGetValue(l, out var n) ? n : l;
            public static readonly Dictionary<string, string> fame = new()
            {
                ["population"] = "Population (2 each)", ["techs"] = "Techs (5 each)", ["quarters"] = "Quarters (4 each)", ["buildings"] = "Buildings (2 each)",
                ["conquest"] = "Captured cities (30 each)", ["awards"] = "Awards and deeds", ["wonders"] = $"Wonders ({N(WONDER_FAME)} each)", ["allies"] = $"Allied city-states ({N(ALLY_FAME)} each)",
                ["policies"] = $"Traditions ({N(TRADITION_FAME)} each)", ["shadow"] = "The Citadel stands (−10%)", ["forum"] = "Eternal Forum (+15%)",
            };
            public static string stockHead(string name, double have) => $"{name}: {N(have)} in stock";
            public const string comesIn = "Comes in each turn", drawn = "Drawn: 1 each every 5 turns", nothingIn = "Nothing comes in.", nothingDrawn = "Nothing draws on it.";
            public static string net(double inc, double draw) => $"Each 5 turns: +{N(inc * SUPPLY_EVERY)} in, −{N(draw)} out";
            public static string dry(double? turns) => turns == null ? "It is holding or growing." : $"Runs dry in {N(turns.Value)} turn{S(turns.Value)}.";
            public const string lockHint = "Hold still to lock this tip (or press Alt), then point at an underlined word.";
            public static string cityShare(string city, double n) => $"{city} {signed(n)}";
        }

        // ---- the victory bars ----
        public static class vic
        {
            public const string info = "First to finish any of these wins. At turn 1,000 the most Fame wins.";
            public const string you = "You", leader = "Leads", unmet = "Realms you have not met are not shown.";
            public static string goal(string kind, double need) => kind switch
            {
                "conquest" => $"Hold all {N(need)} first cities",
                "league" => $"Ally {N(need)} city-states",
                "lore" => "The Fifth Circle, 40 shaped tiles, then the Great Working",
                "dominion" => $"Hold {N(need)} shaped tiles",
                _ => "The most Fame at the last turn",
            };
            public const string fame = "Fame";
            public static string have(double have, double need) => $"{N(have)}/{N(need)}";
            public const string closed = "Not possible yet", closedLeague = "Too few city-states remain";
            public static string nextConquest(string city, string race) => $"Your next step: take {city}, first city of the {race}.";
            public const string nextConquestFind = "Your next step: find the other realms and their first cities.";
            public const string nextConquestHold = "Your next step: hold your own capital; a realm must take every first city.";
            public static string nextLeague(string city, double influence, double need) => $"Your next step: win over {city} ({N(Math.Floor(influence))} of {N(need)} influence): gifts and trade routes.";
            public const string nextLeagueNone = "Your next step: meet more city-states.";
            public static string nextLore(string circle, string why) => $"Your next step: rise to the {circle}. {why}.";
            public static string nextLoreLand(double left) => $"Your next step: shape {N(left)} more tile{S(left)} of land.";
            public const string nextLoreWork = "Your next step: begin the Great Working in a city.";
            public static string nextDominion(double left) => $"Your next step: shape {N(left)} more tile{S(left)}. Workings shape at once, and a city whose land is all shaped presses into a weaker neighbour's.";
            public static string nextFame(string best) => $"Your next step: most of your Fame is from {best.ToLowerInvariant()}; more people, techs, quarters and wonders all add to it.";
            public const string fameBreakdown = "Your Fame";
            public const string closedNote = "Opens once every realm has a first city.";
        }

        // ---- the city panel ----
        public static class city
        {
            public const string prev = "Previous city (,)", next = "Next city (.)";
            public static string lastBuilt(string what, double turn) => $"Last built: {what} (turn {N(turn)})";
            public const string nothingBuilt = "Last built: nothing yet";
        }

        // ---- the research tree ----
        public static class tech
        {
            public const string search = "Search techs, units, buildings…", searchTrad = "Search traditions, policies…";
            public static string found(double n) => n == 1 ? "1 match" : $"{N(n)} matches";
            public const string none = "No match";
            public const string goal = "Goal", setGoal = "Set as goal", clearGoal = "Clear the goal";
            public static string goalTip(string name, double steps) => $"Goal: {name}, {N(steps)} step{S(steps)} away. Research follows the shortest path to it.";
            public static string goalChip(string name) => $"Goal: {name}";
            public const string goalHint = "Right-click a card for its page. Make a far tech the goal and research follows the shortest path to it.";
            public const string unlocks = "Unlocks", reveals = "Reveals", leadsTo = "Leads to", opens = "Opens";
            public static string spellTier(double tier) => $"Spells of tier {N(tier)} to study";
            public const string state = "State";
        }

        // ---- the Reports panel ----
        public static class reports
        {
            public const string title = "Reports", button = "Reports (O)";
            public static readonly (string id, string label, string icon)[] tabs = { ("cities", "Cities", "city"), ("units", "Units", "attack"), ("resources", "Resources", "supply") };
            public static readonly (string id, string label)[] cityCols = { ("name", "City"), ("size", "Size"), ("food", "Food"), ("production", "Prod."), ("gold", "Gold"), ("lore", "Lore"), ("grow", "Grows"), ("build", "Building"), ("left", "Done") };
            public static readonly (string id, string label)[] unitCols = { ("type", "Unit"), ("hp", "Health"), ("where", "Where"), ("state", "State") };
            public static readonly (string id, string label)[] resCols = { ("res", "Resource"), ("stock", "Stock"), ("in", "In a turn"), ("draw", "Draws"), ("left", "Lasts") };
            public const string needsOrders = "Needs orders only", sortTip = "Sort by this column; again to reverse.";
            public static string cityTip(string name) => $"Open {name}";
            public const string unitTip = "Select it and look at it";
            public static string at(int x, int y, string? city) => city != null ? $"near {city}" : $"{x},{y}";
            public const string housing = "No housing", never = "—", stalled = "stalled", nothing = "nothing";
            public static readonly Dictionary<string, string> states = new()
            {
                ["orders"] = "Needs orders", ["moving"] = "Under way", ["asleep"] = "Asleep", ["fortified"] = "Fortified", ["exploring"] = "Exploring", ["working"] = "Working",
                ["done"] = "Done this turn", ["resting"] = "Healing", ["aboard"] = "Aboard",
            };
            public static string counts(double cities, double units, double idle) => $"{N(cities)} cit{(cities == 1 ? "y" : "ies")} · {N(units)} unit{S(units)} · {N(idle)} need{(idle == 1 ? "s" : "")} orders";
            public const string noUnits = "No units.", noCities = "No cities.";
            public static string turnsLeft(double? t) => t == null ? "holding" : $"{N(t.Value)} turn{S(t.Value)}";
            public const string resNote = "Each unit that needed a resource to train, and each Foundry, draws 1 of it every 5 turns. Where each comes in and what draws on it is listed under it.";
        }

        // ---- the encyclopedia ----
        public static class pedia
        {
            public const string title = "Encyclopedia", button = "Encyclopedia (F1)", search = "Search the encyclopedia…", back = "Back", seeAlso = "See also";
            public static string results(double n) => $"{N(n)} entr{(n == 1 ? "y" : "ies")}";
            public const string noMatch = "Nothing matches.";
            public const string tipFoot = "Click for its page.";
            public const string rightClick = "Right-click any unit, building or tech for its page.";
            public static readonly Dictionary<string, string> cats = new()
            {
                ["concept"] = "Rules", ["unit"] = "Units", ["building"] = "Buildings", ["quarter"] = "Quarters", ["wonder"] = "Wonders", ["tech"] = "Techs", ["trad"] = "Traditions",
                ["policy"] = "Policies", ["gov"] = "Governments", ["spell"] = "Spells", ["race"] = "Races", ["terrain"] = "Terrain", ["feature"] = "Features", ["res"] = "Resources", ["imp"] = "Improvements",
            };
            public static readonly Dictionary<string, string> cat1 = new()
            {
                ["concept"] = "Rule", ["unit"] = "Unit", ["building"] = "Building", ["quarter"] = "Quarter", ["wonder"] = "Wonder", ["tech"] = "Tech", ["trad"] = "Tradition",
                ["policy"] = "Policy card", ["gov"] = "Government", ["spell"] = "Spell", ["race"] = "Race", ["terrain"] = "Terrain", ["feature"] = "Feature", ["res"] = "Resource", ["imp"] = "Improvement",
            };
            // the facts of an entry
            public const string cls = "Class", strength = "Strength", ranged = "Ranged", moves = "Moves", sight = "Sight", cost = "Cost", upkeep = "Upkeep", needs = "Needs", tech = "Opens with",
                upgrades = "Upgrades to", tier = "Tier", manaCost = "Mana to train", yields = "Yields", housing = "Housing", contentment = "Contentment", quarter = "Stands in", after = "Needs first",
                requires = "Requires", leadsTo = "Leads to", unlocks = "Unlocks", boost = "Insight", slot = "Slot", tradition = "Tradition", governments = "Governments", policies = "Policy cards",
                school = "School", mana = "Mana", crystal = "Crystal", dread = "Dread", cooldown = "Cooldown", target = "Target", rule = "Rule", units = "Units", building = "Building",
                improvement = "Improvement", reveal = "Seen with", kind = "Kind", adjacency = "Adjacency", buildings = "Buildings", placed = "Placement", fame = "Fame", slots = "Slots", legacy = "Legacy of", given = "Given by";
            public static string costProd(double n) => $"{N(n)} production";
            public static string costLore(double n) => $"{N(n)} lore";
            public static string costCulture(double n) => $"{N(n)} culture";
            public static string goldTurn(double n) => $"{N(n)} gold a turn";
            public static string manaTurn(double n) => $"{N(n)} mana a turn";
            public static string range(double ranged, double range) => $"{N(ranged)}, reach {N(range)}";
            public static string turnsN(double n) => n == 0 ? "none" : $"{N(n)} turn{S(n)}";
            public static string raceVersion(string race, string name, string note) => $"The {race} train the {name} in its place: {note}.";
            public static string raceBuilding(string race, string name, string desc) => $"The {race} build the {name} in its place: {desc}.";
            public const string yourNumbers = "Numbers are for your people where they differ.";
            public static string onlyRace(string race) => $"Only the {race} train it.";
            public const string none = "—";
            public static string wonderFame(double n) => $"{N(n)} Fame";
            public static readonly Dictionary<string, string> targets = new()
            {
                ["ownUnit"] = "one of your units", ["enemyUnit"] = "an enemy unit", ["roamer"] = "a raider or thrall", ["ownCity"] = "one of your cities", ["rivalCity"] = "a rival's city",
                ["rivalSeen"] = "a rival you can see", ["tile"] = "any tile", ["ownTile"] = "a tile of yours", ["enemyTile"] = "an enemy's tile", ["realm"] = "your whole realm",
            };
            public static string slotCount(int martial, int economic, int civic, int wild) =>
                string.Join(", ", new[] { (martial, "martial"), (economic, "economic"), (civic, "civic"), (wild, "wild") }.Where((x) => x.Item1 > 0).Select((x) => $"{x.Item1} {x.Item2}"));
            public static string resourceKind(string kind) => kind switch { "luxury" => "Luxury", "strategic" => "Strategic", _ => "Bonus" };
            public const string placeCoast = "On the coast", placeMountain = "Beside a mountain", placeOasis = "With an oasis in the city's land", placeVolcano = "Within 2 tiles of a volcano",
                placeFields = "Beside a river or a farm", placeAnywhere = "Anywhere its land allows";
            public static string placeBeside(string q) => $"Beside a {q}";

            /// The pages on the rules: id, title, the words that link to it, and its paragraphs.
            public static readonly (string id, string title, string[] words, Func<string[]> text)[] concepts =
            {
                ("circles", "Circles of Power", new[] { "Circle", "Circles of Power", "Fifth Circle" }, () => new[]
                {
                    "A realm rises through five Circles of Power in place of a tree of research. Each Circle opens a whole tier at once: troops, buildings, quarters and spells.",
                    $"Rising costs lore and asks for shaped land in your borders: the Second Circle {N(CIRCLE_COST[2])} lore and {N(CIRCLE_LAND[2])} shaped tiles, the Third {N(CIRCLE_COST[3])} and {N(CIRCLE_LAND[3])}, the Fourth {N(CIRCLE_COST[4])} and {N(CIRCLE_LAND[4])}, the Fifth {N(CIRCLE_COST[5])} and {N(CIRCLE_LAND[5])}. Your realm rises as soon as it has both.",
                    "The crafts each Circle opens add to your Fame, and the world's age follows the Circle of the realm that leads. The Magic panel (M) shows both bars for your next Circle.",
                }),
                ("shaping", "Shaping the land", new[] { "shaping", "shaped land", "shape", "Working" }, () => new[]
                {
                    "Every city slowly shapes the tiles it holds to its realm's path of magic, and the ground itself changes: Life turns desert and tundra to plains and plains to grass and forest; Flame lays ash; Shadow sinks open ground into marsh; Sight keeps the ground and lights it.",
                    "A shaped tile gives +1 of its path's yield when worked (Life food, Flame production, Sight lore, Shadow mana), and every two shaped tiles in a city's land give it +1 mana, worked or not. Each tile of Shadow adds to the world's dread.",
                    "A city gathers 1 shaping a turn, +2 with a Sanctum, +1 for every 4 of its people, +1 at the Third Circle and +1 at the Fifth; each tile needs more than the last. A Working shapes a city's next tile at once for mana (more at each Circle), one Working a turn.",
                    $"When all of a city's own land is shaped, its shaping presses into a rival city's borders nearby, if that city holds at least {N(PUSH_LEAD)} fewer shaped tiles: the tile changes hands. Shape your own land to hold such pressure back.",
                }),
                ("paths", "Paths of magic", new[] { "path", "paths", "school", "second path" }, () => new[]
                {
                    "Each people leans to one of four schools of magic: Life, Flame, Sight or Shadow. Your realm may choose its path once, at any time, in the Magic panel; until then it walks the one its people lean to.",
                    $"A path gives every city +1 of its yield (Life food, Flame production, Sight lore, Shadow mana), decides how your land is shaped, and opens its spells. At the {circleName(SECOND_PATH_CIRCLE)} a realm may take a second path: its cities then shape every other tile to it.",
                }),
                ("mana", "Mana and spells", new[] { "mana", "spell", "spells", "cast" }, () => new[]
                {
                    "Mana comes from shaped land, from a Shadow path, from some buildings and quarters, and from the capital of some peoples. Spells, Workings and the upkeep of some units spend it.",
                    "Study one spell at a time in the Magic panel; spells open with your paths and Circles. A realm may cast one spell a turn, and one more for each active Sanctum quarter. Most spells are aimed: choose the spell, then the unit, city or tile.",
                }),
                ("combat", "Combat", new[] { "combat", "flanking", "support", "fortified", "rough ground" }, () => new[]
                {
                    "When one unit attacks another, each side's strength is added up from its lines: the unit's own strength, then health, promotions, the ground and the friends around it. The attack preview lists every line before you confirm.",
                    $"Each blow does about 30 damage when the two sides are even, and about 4% more for every point of strength the striker has over the other (4% less for every point it lacks): {N(damage(0))} at even strength, {N(damage(10))} at +10, {N(damage(-10))} at −10.",
                    "A defender on hills, forest, jungle or marsh gets +3 (rough ground); behind a river against a melee attack +5; each turn spent fortified +3. Every friendly soldier beside the target adds +2 to the attacker (flanking); every friendly soldier beside a defender in the open adds support.",
                    $"A wounded unit fights weaker. A unit whose strategic resource has run out is ill-supplied: {N(ILL_SUPPLIED)}% weaker and it does not heal. Corps and armies add strength.",
                    "Ranged units strike without taking a blow back. Cities defend with their own strength and walls, which must fall before the city can be harmed; a melee unit takes a city at no defences.",
                }),
                ("sieges", "Sieges and captured cities", new[] { "siege", "besieged", "sack", "burn", "captured city" }, () => new[]
                {
                    $"Soldiers of a realm at war with a city's owner that stand on {N(SIEGE_RING)} of the open tiles around it (or on all of them, if it has fewer) besiege it. A besieged city cannot mend or grow and builds at half speed.",
                    $"From the second turn its walls lose {N(SIEGE_WALL_LOSS * 100)}% of their full strength each turn, then the city {N(SIEGE_HP_LOSS * 100)}% of its health, and from the third it shrinks every other turn. Once its walls are gone and the siege has lasted {N(SIEGE_SURRENDER)} turns ({N(SIEGE_SURRENDER_CAPITAL)} for a capital), it gives itself up, keeping its people and buildings. A realm's last city never does.",
                    "A city you take chooses its fate before your turn ends: keep it; sack it for gold, leaving it half its size, bare and restless; burn it to the ground for half that gold, which every realm that knows you holds against you; or give it back to the realm that founded it, which earns their gratitude and Fame. A seat of power can never be burned. Choose nothing and you keep it.",
                }),
                ("loyalty", "Loyalty", new[] { "loyalty", "restless", "break away" }, () => new[]
                {
                    $"Every city has loyalty from 0 to {N(LOYALTY_MAX)}. It moves each turn by contentment, garrisons, distance from the capital (more than {N(LOYAL_REACH)} tiles away costs 1 a tile), the culture of nearby rival cities.",
                    $"Below {N(RESTLESS_AT)} a city is restless and loses {N(RESTLESS_PENALTY)}% of every yield. Below {N(LOYALTY_BRINK)} a city that is not the capital is about to break away, and at 0 it leaves to the realm with the most pull over it, or stands free.",
                    $"A city taken by force starts at {N(LOYALTY_CAPTURED)}. Turmoil takes 2.",
                    "The city panel shows a city's loyalty, what moves it, and when it breaks.",
                }),
                ("dread", "Dread", new[] { "dread", "taint", "Citadel" }, () => new[]
                {
                    deep.dreadInfo(4).Replace("every 4 turns", "every few turns (fewer on bigger maps)"),
                    "At 25, 50, 75 and 100 a new step of the dark comes into force: raiders grow bolder, thralls rise, and at the last the Citadel rises. Each step's effect is listed in the dread panel (press the meter on the top bar).",
                    deep.taintInfo + " The realm with the most taint is the one the dark marks, and others hold it against it.",
                }),
                ("victories", "Victories", new[] { "victory", "victories", "Great Work" }, () => new[]
                {
                    result.explain["conquest"], result.explain["league"], result.explain["lore"], result.explain["dominion"], result.explain["fame"],
                    "The Realm panel's Overview shows each way to win as bars for every realm you have met, and your next step.",
                }),
                ("trade", "Trade routes", new[] { "trade route", "caravan" }, () => new[]
                {
                    "With Trade, a city may send one caravan along a route to another city in reach. A route at home feeds its destination with food and production; a route abroad earns gold (more for the destination's Markets and Harbour) and lore from a realm that knows more.",
                    "Caravans lay road along their way, one tile a turn, and a route that runs its course leaves a trading post that extends reach from there. A raider or an enemy soldier anywhere on the way stops the route.",
                    "A route to a city-state adds influence with it every turn.",
                }),
                ("fame", "Fame", new[] { "fame" }, () => new[]
                {
                    "Fame is the score of a realm: if no one has won by the last turn, the most Fame wins.",
                    $"Each person in your cities is worth 2, each craft your Circles have opened 5, each quarter 4, each building 2, each city captured from its founder 30, each wonder {N(WONDER_FAME)}, each allied city-state {N(ALLY_FAME)}, plus awards for deeds. While the Citadel stands every realm loses a tenth.",
                    "Hover Fame on the top bar to see your own.",
                }),
                ("contentment", "Contentment", new[] { "contentment", "discontent", "unrest" }, () => new[]
                {
                    "A city's people need contentment as it grows; luxuries you have improved, buildings, policies and wonders supply it.",
                    "A city short of contentment loses 15% of every yield for each point short (up to four), and at three short it falls into unrest: nothing grows or is built.",
                }),
                ("upkeep", "Upkeep", new[] { "upkeep" }, () => new[]
                {
                    "Every soldier costs gold each turn by its tier (a corps or army more), and so does each building with an upkeep. Some units cost mana too.",
                    "If your gold or mana runs out while upkeep is due, units disband. Hover gold on the top bar to see what your realm pays.",
                }),
                ("stocks", "Strategic resources", new[] { "strategic resource", "ill-supplied", "stockpile" }, () => new[]
                {
                    match.key.kindNote["strategic"],
                    $"Each improved deposit adds 1 a turn to its stock (up to {N(STOCK_CAP)}). Each unit that needed the resource to train, and each Foundry for iron, draws 1 every {N(SUPPLY_EVERY)} turns.",
                    $"When a stock is empty and income does not cover the draw, the units that need it are ill-supplied: {N(ILL_SUPPLIED)}% weaker and unable to heal. The Reports panel lists every stock with its income and draw.",
                }),
                ("turmoil", "Turmoil", new[] { "turmoil" }, () => new[]
                {
                    match.realm.turmoilWarn(3).Replace("3 turns", "a few turns"),
                }),
                ("weariness", "War weariness", new[] { "war weariness", "weariness" }, () => new[]
                {
                    $"Each war wears on a realm's people, more for the one that declared it. Every step of weariness takes {N(WEARY_PERCENT)}% from every yield of every city; it fades in peace.",
                }),
            };
        }
    }
}
