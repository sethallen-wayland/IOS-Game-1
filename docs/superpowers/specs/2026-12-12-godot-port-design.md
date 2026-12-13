# Meridian in Godot: design

Date: 12 December 2026. Asked for by Seth ("Godot"), after asking what would be best for a PC and Mac version.

## Why

A PC and Mac version that looks and feels like a desktop game, in an engine with room to grow (better map
visuals, sound, controller and keyboard play, Steam). The web build stays as the phone version until the
Godot version can replace it.

## Goals

- The same game: every rule, race, number and computer-player decision as the TypeScript version.
- Runs as a native Windows, Mac and Linux application exported from Godot.
- The TypeScript version keeps working and stays the reference while the port is under way.

## Not goals (for now)

- New rules or balance changes as part of the port.
- Phone builds from Godot (see "Phones" below).
- Online play, Steam features, new art. Those come after the port matches the current game.

## Approaches considered

1. **Godot with C#, rules translated to C# and checked against the current game** (chosen).
   The rules and computer players become a plain C# library with no Godot code in it. A checker replays
   matches recorded from the TypeScript game and compares the whole world after every action.
   Fast (C# is in the same class as the browser's JavaScript engine), typed, and provably the same game.
2. **Godot with GDScript only.** Simplest export story (including phones), but GDScript is an interpreter
   roughly 50 to 100 times slower than what runs the game today. A computer player's turn takes up to
   33 ms now; in GDScript that is seconds per player, every round. Rejected for the computer players.
3. **Godot shell around the existing TypeScript rules** (run the JavaScript inside Godot). No translation,
   but it needs a JavaScript interpreter inside the game (slow, like option 2) or a web view (then Godot
   adds little over the existing web build). Rejected.

## My calls (Seth has not reviewed these; say so if any is wrong)

- **Godot 4.5.1, .NET edition, .NET 8.**
- **Rules in `godot/Meridian.Core`**, a C# library that does not reference Godot: it can be built and
  tested with plain `dotnet`, here and in CI. `godot/Meridian.Parity` is the checker.
- **Line-for-line translation**, same function and field names as the TypeScript (`godot/PORTING.md`),
  so a rule change can be made in both places side by side and saved matches have the same JSON shape.
- **The TypeScript stays the reference** until the Godot version ships. A rules change lands in
  TypeScript first, traces are re-recorded (`TRACE=1 npx vitest run tests/trace.test.ts`), and the C#
  must agree again.
- **Traces are not committed** (`godot/traces` is ignored): they are rebuilt from the TypeScript in
  about a minute.
- **Stages.** 1: rules and computer players in C#, agreeing with the TypeScript. 2: the Godot project:
  map, units, cities, a playable match. 3: menus, saves, the store and unlocks, settings, exports for
  Windows, Mac and Linux.

## What the checker proves, and what it does not

It replays five recorded computer-only matches (all eight races, all three difficulties, three map
sizes, one long match) and compares a fingerprint of the entire match state after actions; then it
has the C# computer players play the same matches and requires them to pick the same action every time.

It does not cover actions only a person takes (sleep, wake, rest, answering a trade or peace offer,
swapping the queue order, disbanding). Those are translated the same way but only checked by reading.
A recorded match with scripted human actions should be added before stage 2 leans on them.

## Phones

Godot's C# support exports to Windows, Mac and Linux fully. For Android and iOS it is marked
experimental by Godot. So this port does not replace the phone build yet; the existing web/Capacitor
build remains the phone version. When the desktop version is done there are two ways forward: ship
phones from Godot C# if it has matured, or keep the web build for phones. Because the rules are checked
to be identical, both can coexist.

## What cannot be checked from here

Running on a real Mac or Windows machine, signing and notarising a Mac build, Steam. The container can
build the C# and run Godot without a screen, and can export Linux/Windows builds if export templates
can be downloaded.

## Stage 1 result (12 December 2026)

The rules (`Meridian.Core`, one C# file per TypeScript module) and the computer players (`Ai.cs`) are
translated. `dotnet run -c Release --project godot/Meridian.Parity -- replay` and `-- ai` both pass on
all five recorded matches (12,820 actions): the match state is identical at every checkpoint and the C#
computer players choose the recorded action every time. A tampered recording makes both checks fail, so
the checker is not passing by accident. Slowest computer-player turn in C#: 52 ms (first turn, before
the code is warmed up), typically under 15 ms.

Known gaps: actions only a person takes are not in the recordings (see above). `Math.Pow` differs from
JavaScript in the last bit for some inputs; combat damage was checked to round identically, and the two
places the computer players use it have not produced a different choice in the recorded matches.

Things the translators noticed in the TypeScript and left as they are (worth a look some day):
a garrison never makes a melee attack even when it would kill; "Warlord nearby" counts any adjacent
own unit with an aura, civilians included; a city strike gives no experience for a kill.

## Actions a person takes: now covered

Two more recordings (`person-a`, `person-b`) mix in what a person might try on their turn: sleep,
fortify, wake, rest, explore, disband, queue changes, focus, rush, buying tiles, war, peace, trades,
answers, gifts, spells, routes. Each attempt is recorded with the game's answer (allowed, or the exact
refusal text), 2,000 attempts in all, about 1,440 of them refused. The C# gives the same answer every
time and the match state stays identical. Attempts are picked at random from a list, so rare cases
(accepting a trade, a spell that lands) appear only a few times or not at all.

## Hexes instead of octagons (Seth, 12 December 2026: "Switch both versions to hexes")

A rules change, made in the TypeScript first and mirrored in C#, so the two stay one game.

- Pointy-top hexes in odd-r offset coordinates: same w x h tile array, odd rows sit half a tile to the
  right. Neighbour order: NW, NE, W, E, SW, SE. The world still wraps both ways; map heights must be even.
- Distance is hex distance on the wrapped world. Radii keep their numbers, so a 2-tile reach is 19
  tiles (was 25) and a 3-tile reach is 37 (was 49). My call: no numbers are retuned until the balance
  matches have been run on hexes.
- Saved matches from the square grid cannot be loaded (state version is bumped).
- Order of work: rules and computer players in TypeScript; then the web game's 2D and 3D maps and tap
  picking; then `Grid.cs` and the other C# files, re-recorded matches, and the checker; then the Godot
  map; then balance.

### Hex rules: result (13 December 2026)

- TypeScript: `grid.ts` (`neighbors`, `dist`, `within`) is hex; rivers follow the six neighbours;
  `createGame` refuses an odd map height; state version 6. Everything else already went through the
  grid functions. `npm test`: 140 passed, 8 skipped (10 new hex tests, including distance checked
  against breadth-first search on wrapped maps).
- One number changed (my call via the translator, open to change): a start or town site needs 4 of
  its 6 neighbours open (was 5 of 8).
- C#: the same changes in `Grid.cs`, `Mapgen.cs`, `Index.cs`. Re-recorded matches: replay and
  computer-player checks pass on all seven.
- Balance on hexes (120 small matches, wins per 60 seats): halflings 22, darkelves 20, elves 14,
  orcs 14, drakkull 14, dwarves 13, lizardfolk 13, humans 10. All inside 12.5%-50%, so nothing is
  retuned. Endings: fame 69, wonders 43, league 8.
- What feels different: cities start with 6 tiles (was 8) and reach 37 at radius 3 (was 49);
  flanking tops out at +10 (was +14); quarter adjacency runs lower; no free diagonal, so journeys
  and ranges cover less ground.
- Still to do: the web game's 2D and 3D maps and tap picking; the Godot map.

### Web maps on hexes: result (13 December 2026)

Layout: `TILE = 64` (hex width), `HEX_H = TILE*2/sqrt(3)`, row pitch `ROW = HEX_H*0.75`, tile centre
`x*TILE + (y odd ? TILE : TILE/2)`, `y*ROW + HEX_H/2`; picking takes the nearest centre. The 2D and 3D
maps, camera wrap and taps all use it. Two additions by the translator, kept: where three river or
road tiles form a triangle one link is dropped (six-way links otherwise drew a lattice), and a river
draws one mouth to the sea. Checked: 84 of 84 real taps per mode landed on the intended neighbour;
`npm test` 140 passed; browser smoke test 16 steps. Rows sit closer together on screen than before,
so trees and mountains overlap the row behind more.

## 3D map with models for everything (Seth, 13 December 2026: chose "A")

Seth asked for "way better graphics, with full 3D models for everything" and, shown two samples of the
same scene, chose A: every model built in code (no bought or downloaded art). Godot only; the web game
keeps its look.

My calls:
- The 3D map is a second map view beside the 2D one, behind one interface, so the match screen does not
  care which is showing. 3D is the default; the 2D map stays as an option in the menu and for testing.
- Flat-shaded low-poly in one palette; team colour on bases, banners, roofs and trim; races told apart
  by silhouette kits (build, headgear, weapons, mounts, city roofs), not only colour.
- City names, health bars, production labels and damage numbers stay 2D, drawn over the 3D view.
- Unit movement is a slide with a hop, attacks a lunge; no skeletal animation.
- Order: (1) terrain, features, rivers, roads, borders, fog, resources, improvements, cities that grow,
  all unit types in a shared kit, highlights, picking, camera and wrap; (2) race kits for all eight
  races, quarters, buildings shown in cities, wonders; (3) water, lighting and animation polish, speed.
- Nothing can be judged for frame rate here (software rendering only); draw calls and triangle counts
  are the measure until it runs on a real machine.
