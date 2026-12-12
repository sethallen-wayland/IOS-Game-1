# Porting the rules from TypeScript to C#

`Meridian.Core` is a line-for-line port of `src/engine/*.ts` and `src/ai/ai.ts`. The TypeScript is the
reference: a C# match must reach exactly the same state after every action. `Meridian.Parity` replays
matches recorded from the TypeScript (`tests/trace.test.ts`) and compares.

So: **translate, do not redesign.** Keep the order of statements, the order of loops, every call to
`rand`, and the exact arithmetic. Do not "improve" anything, even an obvious bug: report it instead.

## Layout

- One C# file per TypeScript module: `data.ts` -> `Data.cs`, `ai.ts` -> `Ai.cs`, and so on.
- Engine modules: `namespace Meridian.Core; public static partial class Engine { ... }`.
  The AI: `public static partial class Ai` in the same namespace, with `using static Meridian.Core.Engine;`.
- Every exported TypeScript function, constant and type keeps **its exact name** (camelCase functions,
  UPPER_CASE tables) and parameter order, as a `public static` member. Module-private helpers keep their
  names too and are `static` (private is fine; if two modules have a private helper of the same name,
  suffix the later one with the module name, e.g. `scoreRealm`).
- Do not create new projects or change the `.csproj` files.

## Types (see `Types.cs`, already written)

- String unions (`Terrain`, `UnitType`, `RaceId`, ...) are plain `string`.
- Interfaces are classes with public **fields** in the TypeScript's names.
- Optional `boolean` -> plain `bool` (false means absent). Optional number -> `int?` / `double?`.
  Optional string / array / object -> nullable reference.
- `Action` is the class `Act` (one class, `type` plus the fields that kind uses; ints default 0).
  Build with object initialisers: `new Act { type = "move", unit = u.id, x = x, y = y }`.
- Ids, coordinates, tile indexes, turns, counts are `int`. Amounts that can ever hold a fraction are
  `double` (`hp`, `moves`, `xp`, `food`, `gold`, `lore`, `mana`, `culture`, progress, stock, influence).
  For definition tables in `Data.cs`: costs, strengths, yields, multipliers are `double`; ranges, move
  points, tile radii and anything used as an index or loop bound are `int`.
- `Record<string, number>` -> `JsMap<double>` (keeps insertion order, like a JS object; `m.Get(k, 0)`
  for `m[k] ?? 0`). `Record<number, T>` in state -> `SortedDictionary<int, T>`.
- Errors: `throw new Error(msg)` -> `throw new GameError(msg)`.
- Small anonymous result objects: use a named class or a C# tuple; keep field names.

## JavaScript behaviour that must be reproduced (helpers in `Js.cs`)

- `/` is always floating point. In C#, `int / int` truncates: make sure one side is `double` wherever
  the TypeScript divides. When unsure, declare the local as `double`.
- `Math.round(x)` -> `Js.Round(x)` (halves round up). **Never** `Math.Round`. `Math.floor` -> `Math.Floor`
  (or `Js.FloorI` for an int). `Math.ceil` -> `Math.Ceiling` / `Js.CeilI`.
- `arr.sort(cmp)` -> `Js.Sort(list, (a, b) => ...)` (stable; comparator returns `double`). Never
  `List.Sort` or `OrderBy` with a different tie order. `arr.sort()` on strings -> `Js.SortStrings`.
- `filter/map/find/some/every/reduce` -> LINQ `Where/Select/FirstOrDefault/Any/All/Aggregate` (these
  keep order). `find` on a value type list: mind that `FirstOrDefault` gives 0, not undefined.
- `Set` / `Map`: `HashSet` / `Dictionary` are fine for lookups. If the code **iterates** one, the order
  must be insertion order: a `Dictionary` or `HashSet` that never has anything removed iterates in insertion
  order in .NET; if entries are removed, keep a `List` beside it or use `JsMap`.
- `for (const k in obj)` / `Object.keys(obj)` on a `JsMap` iterate in insertion order (JsMap does this).
  On an object with whole-number keys JavaScript iterates in ascending numeric order (`SortedDictionary`).
- Truthiness: `if (x)` on a number is `x != 0` (and not null); on a string is non-empty and not null.
  `a ?? b`, `a?.b` behave the same on nullable types. `x || y` on numbers is `x != 0 ? x : y`.
- Numbers inside template strings: `Js.Str(n)` (so 3 prints as "3", not "3.0"; no locale).
- `%` behaves the same. `>>> 0`, `| 0`, `Math.imul` -> see `Rng.cs`.
- `Infinity` -> `double.PositiveInfinity`. `arr.indexOf` -> `IndexOf`. `arr.includes` -> `Contains`.
  `arr.splice`/`slice` -> `Js.Splice` / `Js.Slice` or `RemoveAt`/`GetRange`.
- Deleting an optional field (`delete u.asleep`, `u.x = undefined`) -> set `false` / `null`.
  If the TypeScript tells `undefined` apart from `false`/`0` for an optional **bool**, say so in your report.
- Text shown to players (log lines, reasons returned by `canDo`-style checks) must match character for character.

## Already ported

`Types.cs` (types.ts), `Rng.cs` (rng.ts), `Grid.cs` (grid.ts: `Dim` is always the `State`), `Js.cs`, `Json.cs`.

## Checking your file

Other modules may not exist yet, so the whole project may not build. Run
`cd godot/Meridian.Core && dotnet build 2>&1 | grep "YourFile.cs" | sort -u | head -50`
and fix every error in your file that is not simply "name does not exist" for something another module provides.
