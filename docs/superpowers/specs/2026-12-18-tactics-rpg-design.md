# Tactics RPG on hexes (working title: "Hexfall") — design

Status: draft for approval, 2026-12-18.

## Intent

A party-based, story-driven fantasy RPG in the spirit of Baldur's Gate 3: you lead a small party
through scenes, talk, choose, and fight turn-based D&D-style battles. Fights are played on the
hex grid and 3D hex map Meridian already has. The story is **highly dynamic**: many interlocking
webs of choices, where what you do in one place changes who is alive, who trusts you, what
fights look like and which scenes exist later, across the whole game.

Why: the owner wants Godot to be the platform for their games, likes BG3's tactics and
reactive storytelling, and already has a hex engine and 3D hex renderer worth reusing.

## Goals

- Tactics-first: one excellent, fully playable hex encounter before anything else is widened.
- A narrative engine in which choices, combat outcomes and relationships all write to one
  shared world state, and all content reads from it (see "Story engine").
- Rules faithful in spirit to D&D 5e, implemented as pure, seeded, unit-tested C#.
- A first slice that proves the web: a small set of scenes whose content visibly changes
  depending on earlier choices and earlier fight results.

## Non-goals (for now)

Multiplayer; voice acting; cinematics; full character creation (the slice uses premade
heroes); full 5e coverage (classes, spells and monsters are added a few at a time);
a procedurally generated world.

## Anti-goals (would be failure even if it "works")

- A story that is a linear script with cosmetic choices ("illusion of choice" everywhere).
- A branching tree that explodes: authoring cost growing with every new choice.
- Combat that is a re-skin of Meridian's strategy combat rather than a tactical D&D encounter.
- Breaking Meridian: its rules, parity tool and web version stay untouched.

## Constraints

- Godot 4.5, C#, all code in `godot/` (owner's standing rule: no new work in `src/`).
- Rules libraries are pure C# (no Godot types), seeded and deterministic, so they can be
  tested headless like `Meridian.Core`.
- **Licensing:** D&D rules content limited to the 5e SRD 5.1 (CC-BY 4.0): its classes, spells,
  monsters and mechanics, with attribution. No Wizards of the Coast settings, named characters
  or non-SRD monsters (no Baldur's Gate, Faerun, beholders, mind flayers). The world and story
  are original.
- No new projects inside the Meridian solution's existing `.csproj` files; new code goes in new
  projects.

## Approaches considered

1. **Tactics first, story engine designed in from day one (chosen).** Build the hex combat
   slice, with the shared world-state/ledger in place from the start so combat already writes
   outcomes to it and reads story effects (ambush, allies). Trade-off: story content comes a
   little later than combat; the narrative data model must be right early.
2. Story engine first. Gets the web of choices proven fast but with nothing to play; the hard
   technical risk (hex tactics feel) is left until late.
3. Build inside Meridian as a mode. Reuses the UI shell but drags in 4X state (cities, realms,
   wrapping world) that an RPG does not want, and risks the frozen port's parity checks.

The owner chose tactics first (approach 1) and added that the story must be a dynamic web of
choices affecting the entire game.

## Architecture

New code, side by side with Meridian:

| Project | Holds | Depends on |
|---|---|---|
| `godot/Hexfall.Hex` | Hex math (neighbours, distance, range, line of sight, pathfinding) on a **bounded** map, plus height levels. Written fresh using `Meridian.Core/Grid.cs` as the reference for the coordinate scheme (pointy-top, odd rows shifted right). | nothing |
| `godot/Hexfall.Rules` | 5e subset: abilities, d20 rolls, advantage, AC, attacks, saves, conditions, spell slots, initiative, reactions (opportunity attacks), action economy, AoE shapes on hexes. Seeded RNG. | Hex |
| `godot/Hexfall.Story` | Narrative engine (below): world state, ledger, storylets, dialogue graphs, quests, relationships, save format. | Rules (for check resolution) |
| `godot/Hexfall.Tests` | Headless tests for all of the above, plus story validator / fuzzer. | all |
| `godot/hexfall` | The Godot game: 3D hex battlefield, party UI, dialogue UI, scene flow. Adapts ideas and code from `godot/game/map3d` (terrain, figures, highlights, overlays) by copying what is needed, not by editing Meridian. | all |

Decision for the builder to revisit: copying from `game/map3d` instead of extracting a shared
library avoids touching Meridian now; if both games end up needing the same renderer, extract it
later as its own task.

## Combat slice

- One encounter: four premade heroes (fighter, rogue, wizard, cleric) against goblin-type
  enemies on a hand-built 3D hex map with height levels. One hex = 5 ft.
- Turn order by initiative; each turn has movement, an action, a bonus action and a reaction.
- Attacks and spells: d20 + modifier against AC, saves, advantage/disadvantage, crits,
  damage types, resistances, concentration, spell slots, short rest rules deferred.
- Tactics that matter on hexes: opportunity attacks when leaving reach, high-ground advantage,
  half and three-quarter cover from line of sight, area-of-effect previews on the hex grid,
  forced movement (shove, thunderwave) including falling damage off heights.
- Enemy AI: simple scored-action AI (focus wounded, seek cover, protect casters), deterministic
  given the seed.
- Visible dice: rolls are shown, with modifiers explained, so the player can read the odds.

## Story engine (the "web of choices")

Core idea: **quality-based storylets over one shared world state**, with hand-authored key
beats on top, instead of a hand-drawn branching tree. This keeps authoring cost roughly linear
in content while letting any earlier fact change any later scene.

- **World state:** typed flags and counters, quest states, per-character relationship values
  (approval, trust, fear), faction standing, NPC status (alive, dead, fled, hostile, ally),
  inventory and party roster.
- **Ledger:** an append-only record of significant facts ("spared the goblin chief",
  "burned the granary", "cleric healed the wounded villager first", with scene and turn).
  Combat results feed it automatically (who died, who was spared, who fled, who was
  betrayed); dialogue and exploration feed it explicitly.
- **Storylets:** a scene is data with preconditions on world state / ledger, content (a dialogue
  graph, possibly a combat setup), and effects on world state. The game picks which scenes are
  available and which variant of a scene plays from the current state. Dead or hostile NPCs
  change who is present; relationships change what companions say, refuse or do.
- **Reactivity both ways:** story → combat (ambush, reinforcements, allies fighting beside you,
  who is hostile, terrain changes) and combat → story (casualties, wounds, spared enemies
  returning later).
- **Skill checks in dialogue** use the same rules library as combat (d20, modifiers, advantage).
- **Content format:** plain data files under `godot/hexfall/story/` (JSON) authored by hand,
  loaded by `Hexfall.Story`. Text lives in a string table so it can be localised.
- **Save/load:** the world state plus ledger plus RNG state serialise to JSON; a save restores
  the exact situation.
- **Tooling (part of the slice, because webs are easy to break):**
  - a *validator* that flags undefined flags, unreachable scenes, dead ends and contradictory
    preconditions;
  - a *playthrough fuzzer* that plays thousands of random choice sequences headless and reports
    which scenes and endings are reachable and how often.

## First playable slice

A "road to the village" chapter, about 6–8 scenes, original setting (placeholder names):

1. Opening scene with three NPCs and two factions; a choice of how to approach a standoff
   (parley, intimidate, ambush, side with one faction).
2. The encounter, whose enemies, allies, starting positions and terrain depend on step 1.
3. Aftermath scenes whose cast, dialogue and options depend on who survived, who was spared
   and what the party did in the fight.
4. A later scene that references a choice from scene 1 *and* a combat outcome from scene 2.

Success: two different playthroughs produce visibly different scenes 3 and 4 from the same
starting point, and the fuzzer reports every authored scene reachable.

## Decided by the owner

- Tactics first; hex grid like Meridian's; Godot and C#.
- Story must be highly dynamic: multiple webs of choices that affect the whole game.

## My calls (the owner can overrule)

- Original setting and story; the SRD only for rules content (licensing).
- Desktop-first controls (mouse and keyboard), with input kept behind an abstraction so a touch
  scheme can be added; Meridian targets iOS, but a tactical UI is its own design problem.
- Storylet/ledger engine instead of a hand-drawn branching tree.
- Premade heroes in the slice; character creation later.
- New projects with copied rendering code, rather than editing or extracting from Meridian.

## Added after the builder check (my calls, marked)

- **Plan scope (call):** the plan delivers the combat slice, the story engine with its tooling,
  and the 6-8 scene slice. Engine and save format are built to scale to a full campaign
  (versioned save schema, content in data files), but campaign content is not planned yet.
- **Hex code (call):** `Hexfall.Hex` is new code, not shared with Meridian. It uses the same
  pointy-top, odd-rows-right layout and provides conversion to cube coordinates; the map is
  bounded, not wrapped. Meridian's grid is a reference only; no parity with it is required.
- **Storylet selection (call):** when several scenes qualify, pick by authored priority, then
  by specificity (more satisfied conditions wins), then authored order; a seeded RNG breaks
  remaining ties. Scenes can be marked "must play" (key beats) or "ambient".
- **Authoring (call):** hand-written JSON with the validator and fuzzer as the safety net; no
  Godot editor plugin or graph tool in the slice. Revisit if content volume demands it.
- **Saves (call):** saves between scenes and at the start of any combat turn, each carrying a
  schema version; no promise yet that old saves survive content updates.
- **Rules scope (call):** the slice uses a minimal SRD set: four classes at level 3, about eight
  spells (e.g. Magic Missile, Thunderwave, Cure Wounds, Bless, Sleep, Fire Bolt), two or three
  enemy types, and the conditions those need (prone, frightened, asleep, concentration).
- **Feel bar (call):** "excellent" for the slice means readable and responsive: clear previews of
  movement, range, cover and hit chance, simple move/attack animations, a controllable camera,
  and basic sound. No VFX polish pass or custom art in the slice.

## Left to the builder

Exact class layout, JSON schema details, pathfinding and line-of-sight algorithms, UI layout,
art direction for figures (the Meridian figures are procedural/placeholder), balance numbers.

## Open for the owner (needed before content, not before the engine)

- The setting, tone and central premise of the story: what is the game *about*?
- Whether the party is fixed premade heroes or the player's own created characters in a later phase.
