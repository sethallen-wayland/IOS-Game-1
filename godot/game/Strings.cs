// Port of src/ui/strings.ts: every piece of interface text lives here so the game can be translated later.
// The entries the Godot screens use; keys match the TypeScript (T.match.making, T.match.city.growth, ...).
// Numbers are printed as JavaScript prints them (Js.Str), so the text is the same character for character.
using System;
using System.Collections.Generic;
using System.Linq;
using Meridian.Core;

namespace Meridian.Game;

#pragma warning disable CS8981 // keys keep the TypeScript names
public static partial class T
{
    public const string backTip = "Back (Esc)";
    static string N(double n) => Js.Str(n);
    static string S(double n) => n == 1 ? "" : "s";
    public static string signed(double n) => $"{(n >= 0 ? "+" : "")}{Js.Str(n)}";

    public const string title = "Meridian";
    public const string tagline = "Twelve peoples, one unbroken world";

    public const string preview = "Preview build · working title";

    public static class home
    {
        public const string @continue = "Continue", newGame = "New Game", daily = "Daily Challenge", races = "Races", settings = "Settings";
        public static string stars(double n, double of) => $"{N(n)} of {N(of)} mastery stars";
        public static string dailySub(string race, double streak, double? best) =>
            $"Today: {race}{(streak != 0 ? $" · {N(streak)}-day streak" : "")}{(best != null ? $" · best {N(best.Value)}" : "")}";
        public const string dailyReplace = "Tap again — this replaces your match in progress";
        public static string continueSub(string race, double turn) => $"{race} · turn {N(turn)}";
        // desktop only
        public const string quit = "Quit";
    }
    public static class newGame
    {
        public const string title = "New Game", race = "Race", size = "World", difficulty = "Opponents", start = "Start";
        public static readonly (string id, string label)[] sizes = { ("duel", "Duel"), ("small", "Small"), ("standard", "Standard"), ("large", "Large") };
        public static string sizeNote(double w, double h, double rivals, bool big) => $"{N(w)} × {N(h)} tiles · {N(rivals)} rival{S(rivals)} · up to 1,000 turns{(big ? " · best on a large screen" : "")}";
        public static readonly (string id, string label)[] diffs = { ("easy", "Easy"), ("normal", "Normal"), ("hard", "Hard") };
        public const string world = "Land";
        public static readonly (string id, string label)[] worlds = { ("continent", "Continent"), ("islands", "Islands"), ("truestart", "True Start") };
        public const string trueStartNote = "The known world of Meridian, the same every match: each people starts in its own homeland (the Rimeborn in the frozen north, the Ashari in the southern desert, the Nerethi on the eastern isles). Homelands of peoples not in the match lie open to settle.";
        public const string continentNote = "One great landmass shared by every people, with a few islets offshore.";
        public const string islandsNote = "Each people on an island of its own, open ocean between: rivals and much of the room to grow lie over the sea, and only ships cross it.";
        public const string locked = "Locked", trial = "Trial ready", replace = "This replaces your match in progress.";
    }
    public static class races
    {
        public const string title = "Races", free = "Included", owned = "Owned";
        public static string buy(string price) => $"Buy {price}";
        public const string trialReady = "Trial ready — start a new game", bundle = "All races";
        // the web adds "Removes ads." and offers "Try one match · watch an ad": the desktop version has no ads
        public const string bundleSub = "Every race, including future ones.";
        public const string bundleOwned = "You own every race", rule = "Breaks the rule", units = "Unique units", building = "Unique building", play = "Play";
        public static string from(string? tech) => tech != null ? $" ({tech})" : "";
        public static string special(string? tech) => tech != null ? $" (special unit, {tech})" : " (special unit)";
    }
    public static class shop
    {
        /// The label of the stand-in store's purchase button. This exact wording is required.
        public const string testTitle = "Test purchase — no money is taken";
        public const string testBody = "This preview build uses a stand-in for the store. Confirming simply unlocks the item on this device.";
        public const string cancel = "Cancel";
        public static string thanks(string name) => $"{name} unlocked";
    }
    public static class settings
    {
        public const string title = "Settings", sound = "Sound", fast = "Fast computer turns", on = "On", off = "Off", back = "Back";
        public const string volMaster = "Volume", volMusic = "Music", volEffects = "Effects", volAmbience = "Ambience";
        public const string restore = "Restore purchases";
        public static string restored(double n) => $"{N(n)} purchase{S(n)} restored";
        public const string reset = "Reset all data", resetConfirm = "Tap again to erase everything";
        public const string about = "Private preview. Purchases are stand-ins.";
        // desktop only
        public const string map3d = "3D map", fullscreen = "Full screen", vsync = "V-Sync", window = "Window size", keys = "F11 or Alt+Enter: full screen · F3: frame rate · Esc: back · Enter: confirm";
        public const string gfx = "Graphics quality", gfxAuto = "Auto", fpsCap = "Frame cap", showFps = "Show frame rate", copy = "Copy (F4)", copied = "Diagnostics copied: paste them into a message";
        public const string mood = "World mood", textures = "Textures";
        public static string moodName(string id) => id switch { "grim" => "Grim", "dusk" => "Dusk", "blighted" => "Blighted", _ => "Bright" };
        public static string gfxLowered(string level) => $"Graphics quality lowered to {level} to keep the game smooth. Settings can change it back.";
    }

    public static class match
    {
        public const string gold = "Gold", lore = "Lore", mana = "Mana", fame = "Fame", tech = "Research", traditions = "Traditions", next = "Next unit", endTurn = "End Turn", endAnyway = "End anyway";
        public static class need
        {
            public const string unit = "Unit needs orders", research = "Choose research", queue = "Choose production", strike = "City can strike",
                promo = "Promotion ready", policy = "Fill a policy slot", government = "Choose government", tradition = "Choose a tradition";
        }
        public static class status
        {
            public const string orders = "Needs orders: tap a lit tile to move it, or choose below.";
            public const string settler = "Needs orders: move it to open land and found a city.";
            public const string builder = "Needs orders: move it onto a tile of your land and improve it.";
            public const string spent = "No moves left this turn.", skipped = "Skipped for this turn.";
            public const string asleep = "Asleep until you wake or move it.";
            public const string guarding = "Fortified. Holds this post until you wake or move it, or an enemy comes within two tiles.";
            public const string cityIdle = "Nothing in production. Tap Manage to choose what to build.";
            public static string cityMaking(string what, string when) => $"Producing {what} · {when}";
            public const string cityStrike = "Can strike an enemy in reach: tap a marked target.";
            public const string aboard = "Aboard a ship: it sails with the ship. Tap a lit tile beside the ship to land there, which ends its move.";
            public const string aboardSpent = "Aboard a ship. It can land on a later turn.";
        }
        /// Move orders that last more than one turn.
        public static class go
        {
            public const string moveHere = "Move here";
            public const string moveHereTip = "Send it there: it moves as far as it can now, then on at the start of each turn until it arrives.";
            public static string preview(double turns) => $"Route: {match.turns(Math.Max(1, turns))} to get there. Tap the tile again, or Move here, to send it.";
            public static string underWay(string place, double turns) => $"Moving to {place} · {match.turns(Math.Max(1, turns))}";
            public const string underWayTip = "Under way: it moves on by itself at the start of each turn. Stops if an enemy comes beside it.";
            public const string stop = "Stop", stopTip = "Call off the move order: the unit waits for orders again.";
            public static string place(string terrain, int x, int y) => $"{terrain.ToLowerInvariant()} ({x}, {y})";
            public static string enemy(string name) => $"{name} stopped: an enemy is beside it";
            public static string lost(string name, string why) => $"{name} stopped: {why}";
        }
        /// Ships that carry units.
        public static class ship
        {
            public static string hold(double n, double of) => $"{Js.Str(n)}/{Js.Str(of)}";
            public static string holdTip(double n, double of) => $"Carries {Js.Str(n)} of {Js.Str(of)}. Units aboard sail with the ship and go down with it if it is sunk.";
            public const string cargo = "Aboard";
            public const string empty = "Nothing aboard. A land unit beside the ship goes aboard by moving onto it; that takes one move.";
            public const string aboardFig = "Aboard";
            public static string aboard(string ship) => $"Aboard the {ship}";
            public const string land = "Land", landTip = "Pick this unit, then tap a lit tile beside the ship to land it there. Landing ends its move.";
            public const string pick = "Pick this unit.";
            public const string toShip = "Ship", toShipTip = "Back to the ship that carries this unit.";
            public const string noLanding = "No tile beside the ship to land on.";
            public const string spentLand = "Lands on a later turn";
        }
        public static class tip
        {
            public static string merge(string name, bool army) => army ? $"Join the {name} corps beside it to make an army: +{N(Engine.ARMY_STRENGTH)} strength, one unit, the upkeep of three." : $"Join the {name} beside it to make a corps: +{N(Engine.CORPS_STRENGTH)} strength, one unit, the upkeep of both.";
            public const string sleep = "Stay here every turn until you wake it, even if enemies come near.", fortify = "Dig in and hold this post. Wakes when an enemy comes within two tiles.", wake = "Wake this unit so it asks for orders again.";
            public const string skip = "Do nothing this turn only.", rest = "Stay put and heal each turn until back to full health.";
            public const string explore = "Explore unknown land by itself each turn.", swap = "Pick the next unit or the city on this tile.";
            public const string end = "End your turn.", endNeed = "Go to the next thing that needs you.", endAnyway = "End the turn and leave the rest as they are.";
            // the picture buttons of the redesigned bars: what each one does
            public const string turn = "The age of the world and the turn.", tech = "Open the research tree (R).", traditions = "Open the traditions tree (T): culture opens policy cards and governments.";
            public static string stat(string name, double have, double per) => $"{name}: {N(have)} · {signed(per)} a turn";
            public static string statFame(string name, double have) => $"{name}: {N(have)}";
            public static string swapMore(double n) => $"Pick the next unit or the city on this tile ({N(n)} more).";
            public static string rangedFig(double n, double reach) => $"Ranged strength {N(n)}, reach {N(reach)}";
            public const string found = "Found a city on this tile. The settler becomes its first people.";
            public const string pillage = "Wreck the improvement or quarter on this tile.";
            public const string disband = "Dismiss this unit for good.";
            public const string manage = "Open the city: its yields, growth and what it builds.";
            public const string gift = "Give gold to win influence with this city-state.";
            public static string buyTile(string city) => $"Buy this tile for {city}.";
            public const string confirmAttack = "Go ahead with the attack.", cancelAttack = "Call the attack off.";
            public const string cancelCast = "Put the spell away.", cancelPlace = "Go back to the city without placing the quarter.";
            public static string improve(string name, IEnumerable<string> yields) { var l = yields.ToList(); return l.Count > 0 ? $"Build a {name.ToLowerInvariant()}: {string.Join(", ", l)}." : $"Build a {name.ToLowerInvariant()}."; }
            public static readonly Dictionary<string, string> jobs = new()
            {
                ["road"] = "Lay a road: units move along it faster.", ["clear"] = "Clear the forest, jungle or marsh from this tile.", ["repair"] = "Repair what was pillaged here.",
            };
            public const string close = "Close (Esc)";
            public const string queueUp = "Build this sooner.", queueDown = "Build this later.", queueRemove = "Take this out of the queue.";
        }
        /// Short words under the picture buttons (the full wording is in their tooltips).
        public static class act
        {
            public const string upgrade = "Upgrade", stopExplore = "Stop", skip = "Skip", swap = "Swap", confirm = "Confirm?";
            public const string corps = "Form corps", army = "Form army";
        }
        /// The tooltips of the row of picture buttons at the top right.
        public static class lensTip
        {
            public const string realm = "Your realm: ways to win, government, policies, rivals and trade.";
            public static string spells(double left) => $"Spells · {N(left)} cast{S(left)} left this turn";
            public static string lens(string name, string what, bool on) => $"{name}: {what} ({(on ? "shown" : "hidden")})";
            public static readonly Dictionary<string, string> what = new()
            {
                ["yields"] = "what every tile gives", ["borders"] = "the edges of each realm's land", ["resources"] = "the badges of resources",
            };
        }
        public static string techReplaces(string @base, string desc) => $"replaces the {@base}: {desc}";
        public static string techOwn(string race) => $"marks what only the {race} get.";
        public static string techOnly(string race) => $"Only the {race}:";
        public static string techUnlocks(string what) => $"Unlocks: {what}";
        public static string civicNew(string name, string what) => $"New tradition: {name}. Unlocks {what}";
        public const string civicGo = "Set cards and government";
        public static string techNeeds(IEnumerable<string> list) => $"Needs: {string.Join(", ", list)}";
        public static string techCostTip(double cost) => $"Each of these costs {N(cost)} lore.";
        public const string techOpen = "Ready to research", techLocked = "Needs earlier research";
        public static string techStart(IEnumerable<string> list) => $"From the start: {string.Join("; ", list)}.";
        public const string sleep = "Sleep", wake = "Wake";
        public static string swap(double n) => $"Swap · {N(n)} more";
        public const string makingIdle = "Choose production";
        public static string blighted(int turns) => $"Blighted {turns}t";
        public static string making(string what, int? turns) => turns == null ? what : $"{what} · {turns} turn{(turns == 1 ? "" : "s")}";
        public const string chooseTech = "Choose now", techNone = "All known", chooseTrad = "Choose now", tradNone = "All completed";
        public static string turn(string age, double turn) => $"{age} · Turn {N(turn)}";
        public static string thinking(string race) => $"The {race} are moving…";
        /// The turn of a realm not yet met: who it is stays hidden.
        public const string thinkingUnknown = "An unknown realm is moving…";
        public const string skip = "Skip";
        public const string idle = "Tap a unit, city or tile.", hp = "Health", strength = "Strength";
        public static string ranged(double n, double r) => $"ranged {N(n)}, reach {N(r)}";
        public const string moves = "Moves";
        public static string xp(double xp, double level, double? next) => $"Experience {N(xp)} · level {N(level)}{(next != null && next != 0 ? $" · next at {N(next.Value)}" : "")}";
        public static string charges(double n) => $"{N(n)} charge{S(n)} left";
        public const string embarked = "Embarked";
        public static string fortified(double n) => $"Fortified +{N(n)}";
        public static string illSupplied(IEnumerable<string> names) => $"Ill-supplied: no {string.Join(" or ", names)} left. A quarter weaker, and it does not heal.";
        public static string stockPer(double inc, double draw) => draw != 0 ? $"+{N(inc)} −{N(draw)}" : $"+{N(inc)}";
        public static string stockTip(string name, double inc, double users, double? turns) =>
            $"{name}: +{N(inc)} a turn comes in. {(users != 0 ? $"{N(users)} unit{S(users)} or work{S(users)} draw 1 each every 5 turns." : "Nothing draws on it.")}{(turns == null ? "" : $" Runs dry in {N(turns.Value)} turn{S(turns.Value)}.")}";
        public const string stockShort = " None is left: what needs it is ill-supplied.";
        public const string restlessTag = "Restless";
        /// The top bar's mark while the government is changing hands (the tooltip is realm.turmoilNow).
        public static string turmoilLeft(double n) => n > 0 ? $"Turmoil · {N(n)} turn{S(n)} left" : "Turmoil · ends this turn";
        public const string thralls = "Thralls", raiders = "Raiders", shadow = "The Shadow";
        public static string carries(IEnumerable<string> items) => $"Carries {string.Join(", ", items)}";
        public const string noItems = "Carries no artifacts yet: heroes find them in ruins, lairs and the Citadel";
        public const string ruinNote = "A ruin. The first of your units to enter claims what it holds; heroes may find artifacts.";
        public const string lairNote = "A raider lair. It sends out raiders until one of your soldiers marches in.";
        public const string citadelNote = "While it stands, all Fame is cut by a tenth, and thralls march on every realm. Storm it for 60 Fame.";
        public static string spells(double left) => $"Spells · {N(left)}";
        public const string spellTitle = "Spells";
        public static string castHint(string name) => $"{name}: tap a highlighted tile";
        public static string spellInfo(double mana, double left, double of) => $"{N(mana)} mana · {N(left)} of {N(of)} casts left this turn · reach: 4 tiles from a city, Sanctum or hero";
        public const string noCasts = "No casts left this turn";
        public static string needMana(double n) => $"Needs {N(n)} mana";
        public static string manaCost(double n) => $"{N(n)} mana";
        public const string noTargets = "Nothing in reach to cast that on";
        public const string menuLabel = "Menu", dismiss = "Dismiss", noMoves = "No moves left", lastSeen = "Out of sight — what it holds now is unknown.";
        public static readonly Dictionary<string, string> cls = new()
        {
            ["melee"] = "Melee", ["ranged"] = "Ranged", ["anticav"] = "Anti-cavalry", ["cavalry"] = "Cavalry", ["siege"] = "Siege", ["arcane"] = "Arcane", ["scout"] = "Scout", ["naval"] = "Ship", ["civilian"] = "Civilian",
        };
        public const string found = "Found city", skipUnit = "Skip turn", fortify = "Fortify";
        public static string rest(double n) => $"Rest · +{N(n)}";
        public const string resting = "Resting until healed.";
        public static string heals(double n, string where) => $"Heals +{N(n)} a turn while it rests {where}.";
        public static readonly Dictionary<string, string> healWhere = new() { ["garrison"] = "in a city with a Garrison", ["city"] = "in a city", ["home"] = "in your lands", ["field"] = "in the field" };
        public static string repairs(double n) => $"Repairs +{N(n)} a turn";
        public const string noRepairs = "Under attack: no repairs", explore = "Explore", stopExplore = "Stop exploring", exploring = "Exploring on its own each turn.";
        public static string exploreDone(string name) => $"{name} has nothing left to explore";
        public static string exploreHurt(string name) => $"{name} stopped exploring: badly hurt";
        public const string disband = "Disband", disbandConfirm = "Tap again to disband";
        public const string pillage = "Pillage";
        public static string upgrade(string name, double cost) => $"Upgrade to {name} · {N(cost)} gold";
        public const string promote = "Choose a promotion";
        public static string promoteLevel(int n) => n >= 3 ? "Choose a promotion · capstone" : $"Choose a promotion · level {n} of 3";
        public static string corps(string name) => $"{name} corps";
        public static string army(string name) => $"{name} army";
        public const string builderHint = "Move onto a tile inside your borders to improve it.";
        public static readonly Dictionary<string, string> job = new() { ["road"] = "Road", ["clear"] = "Clear", ["repair"] = "Repair" };
        public const string attack = "Attack", strike = "Strike", cancel = "Cancel";
        public static string preview(double deal, double take) => $"You deal {N(deal)}{(take != 0 ? $", take {N(take)}" : ", take none")}";
        /// Against standing walls: they take the blow, not the city.
        public static string previewWalls(double deal, double take) => $"The walls take {N(deal)}{(take != 0 ? $", you take {N(take)}" : ", you take none")}";
        public static string wallHealth(double have, double max) => $"Walls {N(have)}/{N(max)}: they must fall before the city can be harmed. Siege engines break them fastest, archers at half, blades hardly at all.";
        public static string versus(double mine, double theirs) => $"Strength {N(mine)} against {N(theirs)}";
        public const string kills = "Defeats the target", captures = "Captures the city", dies = "Your unit would be lost";
        public const string size = "Size", capital = "Capital", freeTown = "Free town", manage = "Manage city", strikeReady = "The walls can strike: tap a target";
        public static string cityHealth(double hp, double max) => $"Defences {N(hp)}/{N(max)}";
        public static string cityStrength(double n) => $"Strength {N(n)}";
        public static string owner(string name) => $"Held by {name}";
        public const string unowned = "Unclaimed";
        public static string buyTile(double cost) => $"Buy tile · {N(cost)} gold";
        public const string unexplored = "Unexplored";
        public const string river = "River", road = "Road", hills = "Hills", pillaged = "pillaged";
        public static string tileYield(IEnumerable<string> parts) { var l = parts.ToList(); return l.Count > 0 ? string.Join(" · ", l) : "No yield"; }
        /// Keys in the order the buttons are shown.
        public static readonly Dictionary<string, string> lens = new() { ["yields"] = "Yields", ["borders"] = "Borders", ["resources"] = "Resources" };

        public static class realm
        {
            public const string button = "Realm", title = "Your realm";
            public const string victory = "Ways to win", victoryInfo = "The first realm to reach any of these wins at once. If no one has by turn 1,000, the most Fame wins.";
            public static readonly Dictionary<string, string> kinds = new() { ["conquest"] = "Conquest", ["league"] = "League", ["lore"] = "Ascendancy", ["dominion"] = "Dominion" };
            public static readonly Dictionary<string, Func<double, string>> goals = new()
            {
                ["conquest"] = (n) => $"Hold all {N(n)} first cities",
                ["league"] = (n) => $"Be the ally of {N(n)} city-states", ["lore"] = (n) => "The Fifth Circle, 40 shaped tiles, then the Great Working", ["dominion"] = (n) => $"Hold {N(n)} shaped tiles",
            };
            public const string closed = "Not possible yet", closedLeague = "Too few city-states remain";
            public static string youHave(double have, double need) => $"You {N(have)}/{N(need)}";
            public static string rivalHas(string name, double have, double need) => $"{name} {N(have)}/{N(need)}";
            public const string government = "Government", noGovernment = "None yet", governLater = "Governments come with the age of Kingdoms.", current = "Current";
            public static string cost(string text) => $"Cost: {text}";
            public static string turmoilWarn(double n) => $"Changing your government brings {N(n)} turns of turmoil: no culture or lore, −2 contentment and −2 loyalty a turn in every city.";
            public const string turmoilConfirm = "Tap again: turmoil follows";
            public static string turmoilNow(double until) => $"In turmoil through turn {N(until)}: no culture or lore, −2 contentment and −2 loyalty a turn in every city.";
            public static string cause(string why) => $"Cause for war: {why}";
            public const string noCause = "No cause for war: declaring one is a surprise war, which every realm that knows you holds against you, and your people weary of it at once.";
            public static string allied(string kind, int level, string desc) => $"{kind} · level {level} of 3: {desc}";
            public static string allianceOffered(string kind, string desc) => $"They offer a {kind.ToLowerInvariant()}: {desc}.";
            public static string emergency(string race, int until, bool joined) => joined ? $"Emergency on the {race}: you have joined, at +3 strength against them, through turn {until}" : $"Emergency on the {race}: they took a capital. Go to war on them by turn {until} to fight at +3 and share the Fame if they lose a city.";
            public static string emergencyOnYou(int until) => $"An emergency is called on you for taking a capital: every realm has cause for war on you through turn {until}.";
            public static string suzerain(string name, string desc, bool mine) => mine ? $"Your ally's gift: {name}, {desc.ToLowerInvariant()}" : $"Its ally gets {name}: {desc.ToLowerInvariant()}";
            public const string policies = "Policy cards", stockpiles = "Stockpiles", governments = "Governments";
            public static readonly Dictionary<string, string> slotName = new() { ["martial"] = "Martial", ["economic"] = "Economic", ["civic"] = "Civic", ["wild"] = "Wild" };
            public const string emptySlot = "Empty: choose a card below", unslotFree = "Tap again to put it away", noCards = "Every card you hold is in a slot. Traditions open more.";
            public const string cardsInfo = "A card goes in a slot of its kind, or in a Wild slot.";
            public const string swapFree = "This turn cards can be taken out for free: a tradition was completed or the government changed.";
            public static string swapCost(double n) => $"Filling an empty slot is free. Taking a card out costs {N(n)} gold, except on the turn a tradition is completed or the government changes.";
            public static string unslotConfirm(double n) => $"Tap again to put it away for {N(n)} gold";
            public static string slotIt(string kind) => $"Into a {kind} slot";
            public static string cardOf(string kind) => $"{kind} card";
            public const string slotsFull = "Every slot that could take these is full. Tap a card in a slot twice to put it away and make room.";
            public static string moreCards(int n) => $"{n} more in Traditions";
            public static string slotsOf(int m, int e, int c, int w) => string.Join(" · ", new[] { (m, "Martial"), (e, "Economic"), (c, "Civic"), (w, "Wild") }.Where((x) => x.Item1 > 0).Select((x) => $"{x.Item1} {x.Item2}"));
            public static class trade
            {
                public const string title = "Trade", linked = "a trade route joins you: fair prices", unlinked = "no trade route between you: prices are a quarter worse";
                public const string nothing = "neither side has a resource to spare", needTrade = "Research Trade to buy and sell with them.";
                public static string gold(double n) => $"{N(n)} gold";
                public static string res(double n, string name) => $"{N(n)} {name.ToLowerInvariant()}";
                public static string buy(double n, string name, double gold) => $"Buy {N(n)} {name.ToLowerInvariant()} · {N(gold)} gold";
                public static string sell(double n, string name, double gold) => $"Sell {N(n)} {name.ToLowerInvariant()} · {N(gold)} gold";
                public static string offer(string give, string get) => $"They offer {give} for {get}.";
                public const string accept = "Accept trade";
                public const string you = "You", they = "They";
                public static string stocks(string who, IEnumerable<string> parts) => $"{who}: {string.Join(" · ", parts)}";
                public static string stock(string name, double have, double inc, double draw) => $"{name.ToLowerInvariant()} {N(have)} (+{N(inc)}{(draw != 0 ? $", −{N(draw)}" : "")} a turn)";
            }
            public const string rivals = "Rivals";
            public static string unmet(double n) => $"{N(n)} realm{S(n)} not yet met.";
            public const string noRivals = "You have met no one yet.";
            public const string peace = "At peace";
            public static string war(double n) => $"At war · {N(n)} turn{S(n)}";
            public static string truce(double t) => $"Truce until turn {N(t)}";
            public static string army(double mine, double theirs) => theirs > mine * 1.3 ? "Their army is stronger" : mine > theirs * 1.3 ? "Your army is stronger" : "Armies evenly matched";
            public const string declare = "Declare war", declareConfirm = "Tap again to declare war", offerPeace = "Offer peace", accept = "Accept peace", decline = "Decline", offered = "They offer peace.";
            public const string states = "City-states", noStates = "You have met no city-states yet. Send a unit close to one.";
            public static string influence(double n) => $"Influence {N(n)}";
            public static readonly Dictionary<string, string> standing = new() { ["ally"] = "Ally", ["friend"] = "Friend", ["none"] = "No ties" };
            public static string thresholds(double friend, double ally) => $"Friend at {N(friend)}, ally at {N(ally)} with the most influence of anyone.";
            public static string allyOf(string name) => $"Allied to the {name}";
            public static string gift(double cost, double n) => $"Gift {N(cost)} gold · +{N(n)}";
            public const string show = "Show";
            public const string routes = "Trade routes";
            public static string routeCount(double have, double cap) => $"{N(have)} of {N(cap)} in use";
            public const string routeHint = "Open a route from a city’s panel. Routes at home send food and production to the city they reach; routes abroad earn gold by its Markets and Harbour. Caravans lay road on their way, and a route that runs its course leaves a trading post that extends your reach. Each Market adds a route (up to three), and your first Harbour one more.";
            public static string routeLine(string from, string to) => $"{from} → {to}";
            public static string routeGives(RouteYield y) => y.domestic
                ? $"+{N(y.food)} food, +{N(y.production)} production there · +{N(y.gold)} gold"
                : $"+{N(y.gold)} gold{(y.lore != 0 ? $", +{N(y.lore)} lore" : "")}";
            public static string routeYield(RouteYield y, double until) => $"{routeGives(y)} · until turn {N(until)}";
            public const string raided = "Stopped: raiders or enemies on the way", endRoute = "End", endRouteTip = "End this trade route.";
            public const string wonders = "Wonders";
            public static string stands(string city, string who) => $"Stands in {city} ({who})";
            public const string yours = "yours", unbuilt = "Not yet built";
            public static string fameEach(double n) => $"Each wonder is worth {N(n)} Fame.";
            public const string atPeaceNote = "You are at peace. Declare war from Realm to attack.", atWarNote = "You are at war.";
            public static string stateNote(string kind, string friend, string ally) => $"{kind} city-state. Friends get {friend}; its ally gets {ally}.";
            public const string notMet = "Send a unit next to it to meet them.";
        }

        public const string notes = "Needs you", noNotes = "Nothing needs you.";
        public const string news = "News", dismissNews = "Dismiss", showOnMap = "Show", newsKept = "You can read these again under the bell, in History.";
        public const string history = "History", clearHistory = "Clear", noHistory = "Nothing has happened yet.";
        public static string turnNo(double n) => $"Turn {N(n)}";

        public static class key
        {
            public const string title = "Map key";
            public static readonly Dictionary<string, string> heads = new()
            {
                ["luxury"] = "Luxuries (purple)", ["strategic"] = "Strategic resources (grey)", ["bonus"] = "Bonus resources (green)", ["improvement"] = "Improvements (square)", ["place"] = "Places",
            };
            public static readonly Dictionary<string, string> kindNote = new()
            {
                ["luxury"] = "Each different luxury you have improved keeps your people more content.",
                ["strategic"] = "Stockpiled each turn once improved. Some units need them, and they can be traded.",
                ["bonus"] = "Extra food, production or gold on the tile once improved.",
            };
            public static readonly Dictionary<string, string> kind = new()
            {
                ["luxury"] = "a luxury: each different one you improve keeps your people more content",
                ["strategic"] = "a strategic resource: improved, it adds to your stockpile for units and trade",
                ["bonus"] = "a bonus resource: improved, the tile yields more",
            };
            public static string resource(string name, string kind, string imp) => $"{name} is {kind}. A builder improves it with a {imp.ToLowerInvariant()}.";
            public static string improve(string imp) => $"Improve with a {imp.ToLowerInvariant()}";
            public static string yields(IEnumerable<string> list) => string.Join(", ", list);
            public const string ruin = "Ruin", lair = "Raider lair";
        }

        public static class note
        {
            public const string research = "Choose what to research";
            public static string queue(string c) => $"{c} needs a build order";
            public static string promo(string u) => $"{u} has earned a promotion";
            public static string unrest(string c) => $"{c} is in unrest";
            public static string restless(string c, double n) => $"{c} is restless (loyalty {N(n)})";
            public static string leaving(string c, double n) => $"{c} is about to break away (loyalty {N(n)})";
            public static string @short(string res, double n) => $"No {res.ToLowerInvariant()} left: {N(n)} unit{(n == 1 ? " is" : "s are")} ill-supplied";
            public static string attacked(string c) => $"{c} was attacked";
            public static string strike(string c) => $"{c} can strike an enemy";
            public const string policy = "A policy slot is empty and a card can fill it", government = "Choose a government", tradition = "Choose a tradition to follow";
            public static string offer(string race) => $"The {race} offer peace";
            public static string deal(string race) => $"The {race} offer a trade";
            public static string broke(string what, double have, double per) => $"Running out of {what} ({N(have)}, {N(per)} a turn): units will disband. Disband some yourself or raise your income.";
            public static string fallen(string hero, double turns) => $"{hero} returns in {N(turns)} turn{S(turns)}";
        }

        public static class menu
        {
            public const string resume = "Resume", exit = "Save and exit", abandon = "Abandon match", abandonConfirm = "Tap again to abandon", sound = "Sound", map3d = "3D map", mood = "World mood", textures = "Textures";
            public const string keys = "Keys: Enter end turn or next task · Shift+Enter end anyway · N next unit · F fortify or sleep · R research · Esc back";
        }

        public const string techTitle = "Research";
        public static string noticesMore(int n) => $"+{n} more";
        /// First contact: the introduction to a newly met people.
        public static class intro
        {
            public const string title = "First contact", greet = "Greet them", seeCapital = "Show their capital", met = "Met on turn";
            public static string heading(string name) => $"You have met the {name}";
            public const string homeland = "Homeland", rival = "Their leader watches you closely: what they think of you starts here.";
            public static readonly Dictionary<string, string> who = new()
            {
                ["humans"] = "Restless builders and traders of the green heartlands, the Ardeni raise crowded cities and fill them with guilds and quarters.",
                ["elves"] = "The Sylvaren are an old people of the great forest. They build within the woods and never fell a tree.",
                ["dwarves"] = "The Durn carve their halls under the mountains, deep-mining stone and iron and walking the high passes others cannot cross.",
                ["orcs"] = "Clans of the eastern steppe, the Gorrakh live for the fight and grow sullen when too long at peace.",
                ["darkelves"] = "The Nyxari of the dark wooded hills pay their way in mana as readily as in gold, and their sorcerers rule.",
                ["lizardfolk"] = "Cold-blooded and patient, the Sszathi glide through the southern marshes and jungles as if they were open road.",
                ["halflings"] = "Small folk of the western hills, the Hollin keep their burrows hidden and their pantries full.",
                ["drakkull"] = "Drake-riders of the southern fire hills, the Drakkull nest by volcanoes and fly where others march.",
                ["seaelves"] = "The Nerethi of the eastern isles are a people of the tide, as much at home on the waves as on land.",
                ["ashari"] = "Desert wanderers of the southern sands, the Ashari raise cities around oases and call up djinn from the dunes.",
                ["rimeborn"] = "Hardy folk of the frozen north, the Rimeborn thrive where snow and tundra kill others, and ride armoured bears to war.",
                ["barrowed"] = "The Barrowed rise from the misty northern moors: the dead who would not rest, at home in marsh and frozen fen.",
            };
            public static readonly Dictionary<string, string> home = new()
            {
                ["humans"] = "the grasslands at the heart of the central continent", ["elves"] = "the great forest of the central continent",
                ["dwarves"] = "the mountains below the frozen north", ["orcs"] = "the eastern steppe", ["darkelves"] = "the dark wooded hills of the south-centre",
                ["lizardfolk"] = "the marshes and jungles of the southern continent", ["halflings"] = "the western hills", ["drakkull"] = "the volcanic fire hills of the south-east",
                ["seaelves"] = "the eastern isles", ["ashari"] = "the southern desert", ["rimeborn"] = "the frozen north", ["barrowed"] = "the northern moors",
            };
        }
        public static string specialUnit(string note) => $"special unit, at most {Meridian.Core.Engine.SPECIAL_LIMIT} at once. {note}";
        public const string noticeHint = "(Right-click to put this away for the turn.)", noticesClear = "Put every notification away for this turn.";
        public const string sheetHide = "Minimize", sheetShow = "Details", sheetHideTip = "Fold this panel down to its bar of buttons.", sheetShowTip = "Open this panel again.";
        public const string boosted = "Boosted: 40% off";
        public static string boostTip(string deed, bool trad) => $"{(trad ? "Inspiration" : "Insight")}: {deed} to take 40% off its cost.";
        public static string boostedTip(bool trad) => $"{(trad ? "Inspiration" : "Insight")} earned: it costs 40% less.";
        public const string tradTitle = "Traditions", tradDone = "Completed", following = "Following", tradOpen = "Ready to follow", tradLocked = "Needs earlier traditions";
        public const string tradInfo = "Culture completes traditions. Each opens policy cards or a government; a completed tradition lets you change cards for free that turn.";
        public static string tradProgress(double have, double per) => $"{N(have)} culture banked · {signed(per)} a turn";
        public static string tradCostTip(double cost) => $"Each of these costs {N(cost)} culture.";
        public static string techProgress(double have, double per) => $"{N(have)} lore banked · {signed(per)} a turn";
        public const string known = "Known", researching = "Researching";
        public static string queued(double n) => $"Queued {N(n)}";
        public static string turns(double n) => double.IsFinite(n) ? $"{N(n)} turn{S(n)}" : "never";
        public static string needs(string name) => $"Needs {name}";
        public const string close = "Close";
        public static string tier(double n) => $"Tier {N(n)}";
        public static readonly Dictionary<string, string> terrain = new()
        {
            ["grassland"] = "Grassland", ["plains"] = "Plains", ["desert"] = "Desert", ["tundra"] = "Tundra", ["mountain"] = "Mountain", ["coast"] = "Coast", ["ocean"] = "Ocean",
            ["glacier"] = "Glacier", ["packice"] = "Pack ice",
        };
        public const string volcano = "Volcano";
        public static readonly Dictionary<string, string> feature = new()
        {
            ["forest"] = "Forest", ["marsh"] = "Marsh", ["jungle"] = "Jungle", ["oasis"] = "Oasis", ["ashfield"] = "Ashfield", ["reef"] = "Reef",
        };
        /// What each biome does, shown on the tile's panel.
        public static readonly Dictionary<string, string> biomeNote = new()
        {
            ["volcano"] = "A volcano. It may erupt: units beside it take 30 damage, improvements are wrecked and the land turns to ash.",
            ["glacier"] = "Glacier. No one can cross it on foot.",
            ["packice"] = "Pack ice. Ships need Admiralty to cross it; no boat can carry a unit onto it.",
            ["jungle"] = "Jungle. Soldiers outside their own borders catch fever here and lose 5 health a turn.",
            ["oasis"] = "An oasis. Fresh water for a city beside it, and gold for its trade routes.",
            ["ashfield"] = "Ashfield. Rich in ore and good for Forges, but nothing grows.",
            ["reef"] = "A reef. Boats that enter stop here until their owner knows Navigation; ships on it defend at +5.",
        };
        public static readonly Dictionary<string, string> yieldName = new()
        {
            ["food"] = "Food", ["production"] = "Production", ["gold"] = "Gold", ["lore"] = "Lore", ["culture"] = "Culture", ["mana"] = "Mana",
        };

        public static class city
        {
            public static string growth(double have, double need, double net, double? turns) => $"Food store {N(have)}/{N(need)} · {signed(net)} a turn{(turns == null ? "" : $" · grows in {N(turns.Value)}")}";
            public const string full = "Housing is full: the city cannot grow", crowded = "Nearly full: growth is halved";
            public static string housing(double size, double cap) => $"Housing {N(size)}/{N(cap)}";
            public static string content(double need, double have) => $"Contentment {N(have)}/{N(need)}";
            public const string contentOk = "Content", orcs = "The Gorrakh ignore contentment";
            public static string loyalty(double n, double per) => $"Loyalty {N(n)}/100 · {signed(per)} a turn";
            public const string loyaltySteady = "nothing moves it";
            public const string restless = "Restless: a quarter of every yield is lost", leaving = "About to break away", breaksAt = "At 0 the city breaks away", capitalStays = "A capital never breaks away";
            public const string unrest = "Unrest: nothing grows or is built";
            public static string percent(double n) => $"{signed(n)}% to all yields";
            public static string culture(double have, double need, double turns) => $"Culture {N(have)}/{N(need)} · next tile in {N(turns)}";
            public const string focus = "Focus";
            public static readonly Dictionary<string, string> focuses = new() { ["balanced"] = "Balanced", ["food"] = "Food", ["production"] = "Production", ["gold"] = "Gold" };
            public const string queue = "Build queue", empty = "Nothing queued. Pick something below.";
            public static string rush(double cost) => $"Rush · {N(cost)} gold";
            public static string rushMana(double cost) => $"Rush · {N(cost)} mana";
            public const string waiting = "Waiting";
            public static string drakes(double have, double limit, bool near, bool riding) =>
                $"Drake riders: {N(have)} of {N(limit)}. {(near ? "This city is near a mountain and adds one to the limit." : "This city is not within 2 tiles of a mountain.")}{(riding ? "" : " Research Riding to train them.")}";
            public static string progress(double have, double cost) => $"{N(have)}/{N(cost)}";
            public const string units = "Units", wonders = "Wonders", route = "Trade route";
            public static string routeTo(string name) => $"Trading with {name}";
            public const string noRoutes = "No city in reach, or no free route.", buildings = "Buildings", quarters = "Quarters", repairs = "Repairs", place = "Choose a tile";
            public static string placing(string name) => $"Choose a tile for the {name}. Numbers show what it would give there.";
            public static string placingWonder(string name) => $"Choose a tile for {name}: the lit tiles are where it may stand (an improvement there is cleared, and the city no longer works the tile)";
            public static string buy(double gold) => $"Buy · {N(gold)}";
            public static string buyTip(double gold) => $"Buy it now for {N(gold)} gold, without the queue.";
            public const string wonderTile = "Each wonder stands on a tile of its own that meets its rule: beside its quarter, by the water, by a river or a farm. A city may hold any number. Only one realm can build each wonder, wonders cannot be bought, and if a rival finishes one first your work goes into the next thing in the queue. The city no longer works the tile.";
            public static string besideQuarter(string q) => $"beside the {q}";
            public const string landmark = "its own tile";
            public static readonly Dictionary<string, string> placingKey = new()
            {
                ["food"] = "food", ["production"] = "production", ["gold"] = "gold", ["lore"] = "lore", ["culture"] = "culture", ["mana"] = "mana", ["strength"] = "city strength",
            };
            /// The best and the least a quarter would give on the tiles open to it (the map shows each tile's own number).
            public static string placingRange(double lo, double hi, string what) => lo == hi ? $"+{N(hi)} {what} on every open tile" : $"+{N(lo)} to +{N(hi)} {what}, by tile";
            public const string noSpots = "No free tile for this quarter";
            public const string queueFull = "The queue is full", settlerNote = "Founds a city; costs 1 population", builderNote = "Improves tiles: 3 charges";
            public static string unitLine(string cls, double str, double ranged, double move) => $"{cls} · strength {N(str)}{(ranged != 0 ? $", ranged {N(ranged)}" : "")} · move {N(move)}";
            public const string garrisonNote = "Trains better soldiers", noAdjacency = "no adjacency";
            public static string quarterLimit(double have, double limit) => $"{N(have)} of {N(limit)}";
            public const string built = "Built", nothing = "Research more to unlock this.";
            public const string breakdown = "Tap a yield to see where it comes from.";
            public static string focusTip(string name) => $"Citizens work the tiles that give the most {name.ToLowerInvariant()}.";
            public const string focusBalanced = "Citizens work a balance of food, production and gold.";
            public static string buildCost(double cost) => $"{N(cost)} production";
        }
    }

    public static readonly string[] tutorial =
    {
        "Tap your Settler, then Found city to raise your capital.",
        "Open Research and choose a goal. The path to it is queued for you.",
        "Tap your city, press Manage city, and queue something to build.",
        "Send your Warrior to explore: tap it, then a highlighted tile.",
        "Press End Turn. The world wraps: keep scrolling in any direction.",
    };

    /// The spell tree, what rivals think, and dread.
    public static class deep
    {
        // ---- the spell tree ----
        public const string treeTitle = "Spell tree", mastery = "Mastery", cast = "Cast", studied = "Studied", studyingWord = "Studying", open = "Ready to study", locked = "Locked";
        public const string treeInfo = "Mana income is study. Each spell needs the one above it. A school's tier 2 spell opens its caster (Cleric, Battlemage, Seer, Warlock) and its tier 4 spell the greater one; any tier 3 spell opens the Archmage.";
        public const string choose = "Choose a spell to study", nothingOpen = "Nothing more can be studied yet", notYourTurn = "Wait for your turn";
        public const string treeTip = "The four schools of magic: choose what to study, and see what each spell does.";
        public const string toCast = "Cast spells", toCastTip = "The spells you have studied, to cast this turn.";
        public static string masteryOf(string school) => $"Mastery of {school}";
        public static string schoolCount(double n, double of) => $"{N(n)}/{N(of)}";
        public static string affinityTag(double cut) => $"−{N(cut)}%";
        public static string affinityTip(string race, string school, double cut) => $"The {race} lean to {school}: its spells take {N(cut)}% less study.";
        public static string tierTip(double tier, double cost, bool mastery, bool open) =>
            $"{(mastery ? "The mastery of each school: studied and cast as tier 4" : $"Tier {N(tier)}")} · {N(cost)} study{(open ? "" : " · not open to study yet")}";
        public static string studying(string name, double have, double need, double turns) => $"Studying {name} · {N(Math.Floor(have))}/{N(need)} · {match.turns(turns)}";
        public static string studyingTip(double progress, double turns) => $"Being studied: {N(Math.Round(progress * 100))}% done, {match.turns(turns)} left";
        public static string openTip(double turns) => $"Ready to study: {match.turns(turns)} at your present mana income. Press to study it.";
        public static string studyCost(double n) => $"Study: {N(n)}";
        public static string studyCostAffinity(double n, string race, double cut) => $"Study: {N(n)} ({N(cut)}% less: the {race} lean to this school)";
        public static string castCost(double mana, double crystal, double dread, double cooldown) =>
            $"Cast: {N(mana)} mana{(crystal > 0 ? $", {N(crystal)} crystal" : "")}{(dread > 0 ? $" · adds {N(dread)} dread, and as much to your taint" : "")}{(cooldown > 0 ? $" · then {match.turns(cooldown)} before it can be cast again" : "")}";
        public static string cannotCast(string why) => $"Cannot be cast now: {why}";
        public static string studiedToast(string name) => $"{name} is studied: cast it from Spells";
        public static string rate(double n) => $"+{N(n)} study a turn";
        public static string rateTip(double n) => $"Study gained each turn: your mana income before upkeep ({N(n)}), and never less than 1. The mana itself is still yours to spend.";
        public static string crystalTip(double n) => $"Crystal held: {N(n)}. Tier 3 spells take 1 crystal to cast; tier 4 spells and masteries take 2.";
        // ---- casting ----
        public static string castInfo(double mana, double crystal, double left, double of) => $"{N(mana)} mana · {N(crystal)} crystal · {N(left)} of {N(of)} casts left this turn · reach: 4 tiles from a city, Sanctum or hero";
        public static string castPrice(double mana, double crystal, double dread) => $"{N(mana)} mana{(crystal > 0 ? $" · {N(crystal)} crystal" : "")}{(dread > 0 ? $" · +{N(dread)} dread" : "")}";
        public const string castRealm = "Cast on your whole realm", castAgain = "Press again to cast", noSpells = "No spell is studied yet: choose one in the spell tree.";
        public static string castDone(string name) => $"{name} is cast";
        public static string lensStudy(double left) => $"Spells · {N(left)} cast{S(left)} left this turn · and the spell tree";
        public const string lensTree = "Spell tree · choose what to study";
        // ---- the bell, and End Turn ----
        public const string noteStudy = "No spell is being studied", needStudy = "Choose a spell to study";
        public static string notePact(string race) => $"The {race} offer a pact";
        // ---- opinion ----
        public const string opinionOf = "Their opinion of you", noLines = "Nothing has yet happened between you that they remember.", lasts = "while it lasts", feared = "Feared";
        public const string fearedTip = "Feared as the leader: every realm thinks worse of them, and those who dislike them may league against them.";
        public static string fades(double n) => $"fades in {match.turns(n)}";
        public static string moodTip(double at) => $"From −100 to 100. At −{N(at)} or lower a realm is hostile: quick to war, and it will not trade. At +{N(at)} or higher it is friendly, and a pact can be offered. Each thing they remember fades by 1 a turn.";
        public static string scaleHostile(double at) => $"hostile −{N(at)}";
        public static string scaleFriendly(double at) => $"+{N(at)} friendly";
        public static string pactOffer(double turns) => $"Offer a pact ({N(turns)} turns)";
        public static string pactTip(double turns) => $"Neither of you may declare war on the other for {N(turns)} turns. Breaking it is remembered by every realm.";
        public static string pactHolds(double left, double until) => $"Pact: {match.turns(left)} left (until turn {N(until)})";
        public static string pactOffered(string race, double turns) => $"The {race} offer a pact: {N(turns)} turns without war between you.";
        public const string pactAccept = "Sign the pact";
        public static string giftSend(double gold, double gain) => $"Gift {N(gold)} gold ({signed(gain)})";
        public const string giftTip = "Send gold as a gift: 1 opinion for every 10 gold, up to what gifts can do. It fades in time.";
        public static string giftLess(double step) => $"{N(step)} gold less";
        public static string giftMore(double step) => $"{N(step)} gold more";
        public static string giftBest(double gold) => $"Most useful: {N(gold)}";
        public const string giftBestTip = "The most gold worth sending now: more would buy no further opinion.";
        public static string scryStocks(string gold, string mana, IEnumerable<string> held) { var l = held.ToList(); return $"Scry: {gold} gold, {mana} mana{(l.Count > 0 ? $"; {string.Join(", ", l)}" : "")}"; }
        public static string scryStudy(string spell, double turns) => $"Studying {spell}, {match.turns(turns)}";
        public const string scryNoStudy = "Studying nothing", foreNothing = "nothing";
        public static string scryOpinion(string race, string n, string mood) => $"They think {n} of the {race} ({mood})";
        public static string foreBuilds(string city, string item) => $"Foresight: {city} is making {item}";
        // ---- dread ----
        public const string dreadTitle = "Dread", thresholds = "What it brings", taintTitle = "Your taint", causes = "What feeds it, and what lowers it";
        public const string inForce = "In force", reached = "Reached", notYet = "Not yet", showCitadel = "Show the Citadel", dreadMore = "Press for more.";
        public const string dreadFallen = "The Citadel has been thrown down: the dark power is gone, and dread with it.";
        public static string dreadInfo(double every) => $"Dread is the world’s fear, from 0 to 100, shared by every realm. It rises by 1 every {N(every)} turns and with war and ruin, and falls when thralls and lairs are destroyed. Throwing down the Citadel ends it for good.";
        public static string stepLine(double at, string name, string effect, bool inForce, bool reached) => $"{(inForce ? "[in force]" : reached ? "[reached]" : "[not yet]")} {N(at)} · {name}: {effect}";
        public static string taintLine(double taint, string text) => $"Your taint {N(Math.Floor(taint))} · {text}";
        public static string taintOf(double mine, double worst) => $"{N(Math.Floor(mine))} of your own making · the most any realm carries is {N(Math.Floor(worst))}";
        public const string taintInfo = "Taint is your own share of the dread: what your deeds added, less what they lifted.";
        public static string dreadTip(double v, double max) => $"Dread {N(v)} of {N(max)}";
        public static string warPact(string warning) => warning;
    }

    public static class result
    {
        public const string victory = "Victory", defeat = "Defeat", fell = "Your last city has fallen.";
        public const string viewMap = "View the map", backToResult = "Back to the result";
        public static string outscored(string race) => $"The {race} earned more Fame.";
        public const string won = "Your people stand above the rest.";
        public static readonly Dictionary<string, (string mine, Func<string, string> theirs)> how = new()
        {
            ["conquest"] = ("Every seat of power is yours.", (r) => $"The {r} hold every seat of power."),
            ["wonders"] = ("Your wonders will outlast the age.", (r) => $"The {r} raised enough wonders to be remembered above all."),
            ["league"] = ("The city-states stand with you.", (r) => $"The city-states stand with the {r}."),
            ["lore"] = ("The Great Working is finished.", (r) => $"The {r} finished the Great Working."),
            ["dominion"] = ("The land itself answers to you.", (r) => $"The land itself answers to the {r}."),
        };
        public const string conquest = "No rival remains.";
        public static readonly Dictionary<string, string> kind = new()
        {
            ["conquest"] = "Conquest victory", ["wonders"] = "Wonder victory", ["league"] = "League victory", ["lore"] = "Ascendancy", ["dominion"] = "Dominion", ["fame"] = "Fame victory", ["last"] = "Last realm standing",
        };
        public static string onTurn(string kind, double turn) => $"{kind} · turn {N(turn)}";
        public static readonly Dictionary<string, string> explain = new()
        {
            ["conquest"] = "Conquest: one realm holds every realm's first capital at once. Guard your own capital to deny it.",
            ["league"] = "League: one realm is the ally of most city-states. Gifts and trade routes win them over.",
            ["lore"] = "Ascendancy: a realm rises to the Fifth Circle, holds 40 shaped tiles, and completes the Great Working in one of its cities. Every realm is told when it begins; taking or besieging that city stops it.",
            ["dominion"] = "Dominion: a realm holds shaped land over about 8% of the world's land. A city whose own land is all shaped presses into the borders of a rival city with less shaped land; shape your own to hold it back.",
            ["fame"] = "Fame: nobody won outright by the last turn, so the realm with the most Fame wins.",
            ["last"] = "Every other realm has fallen.",
        };
        public const string population = "Population", techs = "Techs", quarters = "Quarters", buildings = "Buildings", conquest2 = "Captured cities", awards = "Awards and deeds",
            shadow = "The Citadel stands", wonders = "Wonders", allies = "Allied city-states", policies = "Policies", total = "Fame";
        public const string star = "New mastery star earned", again = "Play again", home = "Home";
        public static string dailyBest(double n) => $"Today's best: {N(n)}";
        public const string you = " (you)", fallen = " — fallen";
        /// A realm not yet met, on the scoreboard: neither its people nor its Fame are known.
        public const string unknown = "Unknown realm", unknownFame = "?";
    }

    // ---------- diplomacy: the rival ribbon, the war sheet, the deal table, the ledger and access (group "diplo") ----------
    public static class diplo
    {
        public static readonly Dictionary<int, string> tier = new() { [1] = "Met", [2] = "Envoy", [3] = "Allied" };
        public static readonly Dictionary<int, string> tierTip = new()
        {
            [1] = "Met: you see who they are, war or peace, their pact, the armies compared, their temperament, and their mood toward you with its total. Send an envoy, open a trade route or sign a pact to see more.",
            [2] = "Envoy, trade route or pact: you also see what makes up their opinion, their stocks and gold, their capital's yields, and gossip about them.",
            [3] = "Allied: you also see all their cities and yields, and their hidden trait.",
        };
        public static string ribbonTip(string name, string mood, string opinion, string state, string? pact, double mine, double theirs, double fame) =>
            $"{name} · {mood} ({opinion}) · {state}{(pact != null ? $" · {pact}" : "")} · armies {N(mine)} to {N(theirs)} · Fame {N(fame)}";
        public const string ribbonWaits = "They wait for your answer", ribbonOpen = "Click for their realm";
        public const string rivals = "Rivals", rivalsClose = "Close the list of rivals";
        public static string rivalsOpen(int n, int waiting) => $"The {N(n)} realm{S(n)} you have met{(waiting > 0 ? $" ({N(waiting)} wait{(waiting == 1 ? "s" : "")} for your answer)" : "")}: click for the list";
        public static string atWar(double turns) => $"at war {N(turns)} turn{S(turns)}";
        public static string truce(double until) => $"truce until turn {N(until)}";
        public const string peace = "at peace";
        public static string pactTo(double until) => $"pact until turn {N(until)}";
        public static string allied(string kind) => kind;
        public static string topLines(IEnumerable<string> l) => $"What makes it up: {string.Join(", ", l)}";
        public static string stocks(string list) => $"They hold {list}";
        public static string capital(string name, string y) => $"Their capital {name}: {y}";
        public static string realm(int cities, string y) => $"{N(cities)} cit{(cities == 1 ? "y" : "ies")}: {y}";
        public static string trait(string t) => $"Hidden trait: {t}";
        public const string traitHidden = "Hidden trait: unknown until you are allied (or scry them)";
        public static string temper(string t) => $"Temperament: {t}";
        public const string linesHidden = "What makes up their opinion is hidden: send an envoy, open a trade route or sign a pact to see it.";
        public static string yields(double food, double prod, double gold, double lore, double culture) => $"{N(food)} food, {N(prod)} production, {N(gold)} gold, {N(lore)} lore, {N(culture)} culture";
        public static string cityList(IEnumerable<string> l) => $"Cities: {string.Join(", ", l)}";
        // actions on the card
        public static string envoy(double cost) => $"Send an envoy · {N(cost)} gold";
        public const string envoyTip = "An envoy at their court lets you see what makes up their opinion, their stocks and their capital, and hear gossip about them. They think a little better of you for it.";
        public const string envoyThere = "Your envoy is at their court";
        public const string denounce = "Denounce", denounceArmed = "Tap again to denounce them";
        public static string denounceTip(int turns, int cause) => $"Denounce them before the world: they think worse of you, every realm that knows you both hears of it, and in {N(cause)} turns you have cause for war on them (it stands {N(turns)} turns).";
        public static string countdown(int n) => n > 0 ? $"You denounced them: cause for war in {N(n)} turn{S(n)}" : "You denounced them: you have cause for war";
        public const string denouncedYou = "They have denounced you";
        public const string declare = "Declare war…", deal = "Propose a deal…";
        // the war sheet
        public static string warTitle(string name) => $"War on the {name}?";
        public const string warCause = "Cause", warSurprise = "No cause: a surprise war";
        public static string warSurpriseCost(double op, double weary) => $"Every realm that knows you thinks {N(-op)} worse of you, and your people's weariness rises by {N(weary)} at once.";
        public static string warFormalCost(double op) => $"Every realm that knows you thinks {N(-op)} worse of you (half a surprise war), with no weariness at once.";
        public const string warWrongCost = "A just war: no realm thinks the worse of you for it.";
        public const string warOpinion = "What each realm will think";
        public static string warLine(string name, double n, string why) => $"{name}: {(n == 0 ? "no change" : T.signed(n))} ({why})";
        public const string warWeary = "Weariness";
        public static string warWearyLine(double now, double perTurn) => now > 0 ? $"+{N(now)} at once, then +{N(perTurn)} a turn while the war lasts" : $"+{N(perTurn)} a turn while the war lasts";
        public const string warBreaks = "What breaks";
        public const string warPact = "Your pact with them is broken: they and every realm that knows you will remember it";
        public static string warAlliance(string kind) => $"Your {kind.ToLowerInvariant()} with them ends";
        public static string warAllies(string name, string kind) => $"The {name} are their allies ({kind.ToLowerInvariant()})";
        public static string warStates(IEnumerable<string> names) => $"City-states allied to them: {string.Join(", ", names)}";
        public static string warRoutes(int n) => $"{N(n)} trade route{S(n)} between you will be cut";
        public static string warPays(int n) => $"{N(n)} deal{S(n)} paying gold each turn will end";
        public const string warEnvoy = "Envoys are sent home";
        public const string warNothing = "No pact, alliance, route or deal stands between you";
        public const string warArmies = "Armies";
        public static string warArmyLine(double mine, double theirs) => $"Yours {N(mine)}, theirs {N(theirs)}{(mine >= theirs * 1.25 ? " · you are stronger" : theirs >= mine * 1.25 ? " · they are stronger" : " · evenly matched")}";
        public const string warOk = "Declare war", warCancel = "Cancel";
        // the rival sheet, opened from a rival's city on the map
        public static string rivalTitle(string name) => $"The {name}";
        public const string rivalOpen = "Their realm", rivalOpenTip = "See this realm: what you know of them, what they think of you, and war, peace or a deal";
        public const string rivalFull = "Full diplomacy", rivalClose = "Close";
        public static string rivalCity(string city) => $"Seen from {city}";
        // the deal table
        public static string dealTitle(string name) => $"A deal with the {name}";
        public const string youGive = "You give", theyGive = "They give";
        public const string lump = "Gold", perTurn = "Gold a turn", pact = "A pact";
        public static string perTurnFor(int turns) => $"for {N(turns)} turns";
        public static string have(double n) => $"have {N(n)}";
        public const string unknownStock = "?";
        public static string pactLine(int turns) => $"A pact: {N(turns)} turns without war";
        public const string ask = "What would you want for this?", clear = "Clear", propose = "Propose";
        public const string askNone = "No amount of gold would make this a deal for them";
        public const string meterYes = "They would accept", meterPerson = "A person answers this on their own turn";
        public static string meterShort(double gold) => $"They want about {N(gold)} gold more";
        public static string meterMargin(double gold) => $"They would accept, with {N(gold)} gold to spare";
        public const string empty = "Put something on the table";
        public static string offer(string give, string get) => $"They offer {give} for {get}.";
        // the ledger
        public const string ledger = "Agreements and grievances", ledgerNone = "No pacts, alliances, denouncements, envoys or deals stand.";
        public static string turnsLeft(int n) => n == 1 ? "1 turn left" : $"{N(n)} turns left";
        public const string standing = "while it stands";
        public const string pactAllied = "Pact: it holds as long as your alliance stands";
    }

    // ---------- access: interface size, text size, colours, interruptions, notifications (Access.cs, ShellAccess.cs, MatchAccess.cs) ----------
    public static class access
    {
        public const string heading = "Interface and access", interruptions = "Interruptions";
        public const string uiScale = "Interface size", uiScaleTip = "Makes every button, panel and letter larger or smaller. The map itself is drawn the same.";
        public const string textSize = "Text size", tipDelay = "Tooltip delay", hoverDelay = "Hover card delay", lensAuto = "Lenses follow the selected unit";
        public const string colours = "Colours", moments = "Big moments", follow = "Camera follows the next unit";
        public const string muted = "Muted notifications", mutedNote = "Muted kinds stay out of the stack down the right edge but are kept in the history.";
        public const string keysPage = "Keys";
        public static string textSizeName(string id) => id switch { "large" => "Large", "larger" => "Larger", _ => "Normal" };
        public static string delayName(string id) => id switch { "short" => "Short", "long" => "Long", _ => "Normal" };
        public static string ms(double n) => n <= 0 ? "At once" : $"{N(n / 1000)} s";
        public static string coloursName(string id) => id == "safe" ? "Colour-blind safe" : "Standard";
        public static string momentsName(string id) => id switch { "brief" => "Brief message", "off" => "Notification only", _ => "Full sheet" };
        public static string kindName(string id) => id switch { "war" => "War", "cities" => "Cities", "research" => "Research", "diplomacy" => "Diplomacy", "magic" => "Magic", _ => "Other" };
        public static string muteTip(string kind, bool on) => on ? $"{kind} notifications are muted: tap to show them again" : $"Tap to keep {kind.ToLowerInvariant()} notifications out of the stack";
        public const string all = "All", filterTip = "Show only this kind of event";
        /// The first contact, told briefly instead of with the introduction.
        public static string met(IEnumerable<string> names) => $"You have met {string.Join(", ", names)}. The bell's history has more.";
        /// An enemy coming into view near your land or units.
        public static string sentry(string who, string unit, string near) => $"{who} {unit} sighted near {near}";
        public const string sentryTip = "Enemies sighted near your cities or units this turn";
        public static string nearUnit(string unit) => $"your {unit}";
    }
    public static class keys
    {
        public const string title = "Keys", intro = "Tap an action, then press the key you want for it. Esc cancels. A key another action has is swapped between the two.";
        public const string waiting = "Press a key…", reset = "Reset all keys", resetDone = "Every key is back to its default", none = "—", or = " or ";
        public const string bindTip = "Tap, then press a new key", fixedTip = "This key cannot be changed", numEnter = "Num Enter", space = "Space", comma = "Comma", period = "Full stop";
        public static string pressNow(string action) => $"Press the new key for “{action}”. Esc cancels.";
        public static string swapped(string key, string other, string now) => $"{key} was {other}'s key: {other} now has {now}";
        public static string taken(string key, string other) => $"{key} is kept for {other}";
        public static string group(string id) => id switch { "turn" => "Turn", "units" => "Units", "cities" => "Cities", "panels" => "Panels", _ => "Map" };
        public const string endTurn = "End turn, or go to what needs you", endAnyway = "End the turn anyway", back = "Back, cancel, close";
        public const string nextUnit = "Next unit", skipUnit = "Skip this unit", fortify = "Fortify or sleep", centre = "Centre on the selected unit";
        public const string nextCity = "Next city", prevCity = "Previous city", research = "Research", traditions = "Traditions", realm = "Realm", diplomacy = "Diplomacy";
        public const string notes = "What needs you, and the history", search = "Search the encyclopedia", overlay = "Show the keys", minimap = "Minimap", pin = "Pin a note on the map";
        public const string pedia = "Encyclopedia", reports = "Reports";
        public static string lens(int n) => n switch { 1 => "Lens: yields", 2 => "Lens: borders", 3 => "Lens: resources", _ => $"Lens {n}" };
        public static string summary(IEnumerable<(string key, string what)> keys, string overlay) => $"Keys: {string.Join(" · ", keys.Select((k) => $"{k.key} {k.what.ToLowerInvariant()}"))} · {overlay} all keys";
        public const string overlayTitle = "Keys", overlayNote = "Keys can be changed in Settings → Keys.";
    }

    // ---- map extras (ui-map): the tile hover card, the minimap, the context lenses and map pins ----
    // the top bar's warning when a rival you have met is close to a victory (RivalNear.cs)
    public static class rivalNear
    {
        public static string pill(string who, string kind, int have, int need) => $"{who}: {kind} {have}/{need}";
        public static string tip(string who, string kind, int have, int need, int mine) =>
            $"The {who} are close to a {kind} victory ({have} of {need}; you have {mine}). Click for the ways to win.";
    }
    // the one button for the map lenses (LensMenu.cs)
    public static class lensMenu
    {
        public const string none = "none on", label = "Lenses";
        public static string tip(string on, bool open) => open ? "Close the lenses" : $"Map lenses (1-7): what the map shows. On: {on}";
        public static string key(int k) => $"key {k}";
    }
    public static class mapx
    {
        // the hover card
        public static string workedBy(string city) => $"Worked by {city}";
        public static string inBorders(string city) => $"In the lands of {city}";
        public const string notWorked = "Not worked";
        public static string moveCost(double n) => $"Move cost {N(n)}";
        public const string impassable = "Impassable on foot";
        public const string roadMove = "Road: half a move between road tiles";
        public static string unitLine(string side, string name, double hp) => $"{side} {name} · {N(hp)} health";
        public const string noYield = "No yield";
        public const string fogged = "Last seen";
        // the context lenses
        public static readonly Dictionary<string, string> lens = new() { ["settler"] = "Settler", ["builder"] = "Builder", ["threat"] = "Threat", ["dread"] = "Dread", ["pins"] = "Pins" };
        public static readonly Dictionary<string, string> lensWhat = new()
        {
            ["settler"] = "how good each explored tile is for a new city (green good, amber fair, red poor)",
            ["builder"] = "tiles in your borders a builder can still improve",
            ["threat"] = "where enemy units can move (orange) or strike (red) next turn",
            ["dread"] = "blighted cities, lairs and the Citadel's reach",
            ["pins"] = "your map pins: add, rename, jump to and delete them",
        };
        public static string lensTip(string name, string what, bool on, int key) => $"{name} lens ({N(key)}): {what} ({(on ? "shown" : "hidden")})";
        public static readonly Dictionary<string, string> grade = new() { ["good"] = "Good city site", ["fair"] = "Fair city site", ["poor"] = "Poor city site" };
        public static string siteScore(string grade, double n) => $"{grade} · score {N(n)}";
        public static string cannotSettle(string why) => $"No city here: {why}";
        public static string rFood(double n) => $"{T.signed(n)} food and production around";
        public static string rGold(double n) => $"{T.signed(n)} from gold around";
        public static string rRes(double n) => $"{T.signed(n)} resources in reach";
        public const string rWater = "+5 fresh water (river or oasis)";
        public const string rCoast = "+1.5 on the coast";
        public const string rNoCoast = "-6 the Nerethi need the shore";
        public static string rFar(double n) => $"{T.signed(n)} far from the capital (loyalty)";
        public static string rClaimed(double n) => $"{T.signed(n)} tiles already claimed";
        public static string rVolcano(double n) => $"{T.signed(n)} beside a volcano";
        public const string rPeaks = "+6 peaks for the drake riders";
        public static string canBuild(string jobs) => $"A builder can make: {jobs}";
        public static string threatReach(string who) => $"In reach of {who} next turn";
        public static string threatStrike(string who) => $"Can be struck by {who} next turn";
        public static string blighted(double until) => $"Blighted: half the food is lost until turn {N(until)}";
        public const string lairHere = "A lair: raiders gather here";
        public const string citadelReach = "Within the Citadel's blight";
        public const string citadelHere = "The Citadel";
        public static string dreadNow(double n) => $"Dread {N(n)} of 100";
        // the minimap
        public const string minimap = "Minimap: click or drag to look there";
        public const string minimapTitle = "World";
        public const string minimapHide = "Hide the minimap", minimapShow = "Show the minimap";
        // map pins
        public const string pinsTitle = "Map pins", pinHere = "Pin here", pinPlace = "Click a tile to place the pin (Esc cancels)", noPins = "No pins yet";
        public const string pinLabel = "Label", pinDefault = "Pin", jump = "Jump to", rename = "Rename", delete = "Delete", close = "Close";
        public static readonly Dictionary<string, string> pinIcon = new() { ["star"] = "Star", ["target"] = "Target", ["found"] = "City site", ["attack"] = "Battle", ["compass"] = "Explore" };
        public static string pinAt(string label, int x, int y) => $"{label} ({x},{y})";
    }
}
