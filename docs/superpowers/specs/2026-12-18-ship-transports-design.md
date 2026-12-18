# Ship transports

## Why
Ships should matter for reaching other islands. Until now any land unit could become its own boat anywhere on water once its realm
knew Sailing (coast) and Cartography (ocean), so warships had no part in crossing the sea.

## Decided with the owner
- Embarking stays for **coastal water** (and so for inland water, which is coastal terrain: the map has no separate lake terrain).
- **Ocean** can only be crossed aboard a ship. A land unit may no longer embark onto an ocean tile by itself, whatever it knows.
- Capacity: Galley 2, Warship 3, Man-of-war 4.
- A unit boards by moving onto a tile where its own ship stands (at sea beside the shore, on coastal water it has embarked on, or in a city).
- A unit lands by moving from its ship onto an adjacent tile it could enter; landing ends its move.
- Units aboard cannot attack and go down with the ship if it is sunk.
- The ship's panel lists what it carries, with a way to land each one.
- Computer players ferry settlers and armies to other islands.

## Calls made by Claude (open to reversal)
- Cargo keeps the ship's tile as its own x,y, is marked with the carrying ship's id, and takes no part in occupancy, zone of control,
  sight-blocking or combat while aboard (its sight still counts). Moving a ship moves its cargo.
- Boarding costs one move and ends the unit's move only if it has none left; a unit aboard keeps no moves of its own for the sea
  (the ship does the moving). It may land on a later turn with its full moves, landing then ending its turn.
- A unit already embarked on coastal water may board a ship on an adjacent tile; a carried unit may step off onto coastal water
  (embarking again) where its realm knows Sailing.
- Upgrading, healing in place and fortifying are not available aboard. Units aboard heal as if moved.
- Amphibious races (coast is their ground) and flyers are unaffected: flyers already cross water; amphibious units still need a
  ship for ocean.
- A unit that is on ocean when an older save is loaded, not aboard any ship, is left as it is until it moves (it may move off the
  ocean, not further onto it). State version 9.

## Left to the builder
Exact interface layout, picture of cargo on the 3D ship, the computer players' planning (when to build a transport, how to gather
and land an army), and the balance tuning needed to keep every race between 8 and 30 wins of 60.
