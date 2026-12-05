# Stage 2, second half: the realm among others

Date: 2026-12-05. Built on the user's go-ahead ("start the second half of stage 2").
Every number here was the builder's call; change any of them freely.

## Intent

The first half made the world fight back. This half gives the player other
powers to deal with and long-term choices to make: who to fight, who to
court, how to rule, what to build that no one else can, and where gold flows.

## Approaches considered

1. **Thin layers on the existing rules (chosen).** City-states reuse the free
   towns; war and peace is one pairwise flag checked wherever units fight;
   governments, policies and wonders are yield lines in the city sum; trade
   routes are a list of city pairs. Small, testable, and the computer player
   can use all of it.
2. Caravan units that walk a route. More to watch, but slow on a phone and a
   lot of pathing for little decision. Rejected.
3. Full deal-making (tribute, alliances, shared wars). Rejected for now: the
   table of offers is large and hard to make the computer play fairly.

## Rules

### War and peace
- Every match starts with all players at peace. The wild (raiders, thralls,
  the Citadel, city-states) can always be fought.
- At peace you cannot attack, strike, pillage, firebolt or capture
  civilians of that player. Units may still pass through each other's land.
- Declaring war needs the two to have met (either has seen the other's
  city). It takes effect at once and cuts trade routes between the two.
- Peace can be offered after 5 turns of war. A computer rival accepts once
  the war has run 8 turns and it is not clearly stronger (army under 1.25
  times yours), or after 20 turns regardless. A human rival finds the offer
  waiting and may accept or decline.
- Peace brings a 10-turn truce in which neither may declare war.
- Computer players fight one war at a time, declare it when their army has
  picked a rival's city, and ask for peace when losing or stalled.

### City-states
- Every free town is a city-state of one of four kinds: Merchant (gold),
  Scholarly (lore), Martial (production, soldiers), Mystic (mana).
- Influence, 0 to 120, per player. Meeting one (a unit within 2 tiles):
  +10, or +20 for the first to arrive. A gift of gold (40 + 20 per age):
  +15. Clearing a raider lair within 6 tiles: +20. Slaying a raider or
  thrall within 4: +8. A trade route to it: +1 a turn. Otherwise it fades
  by 1 every second turn.
- Friend at 30. Ally at 60 with more influence than anyone else; one ally
  per city-state. Rewards go to the capital: +2/+5 gold, +2/+4 lore,
  +1/+2 production, +2/+4 mana. A Martial ally also sends a free soldier
  every 15 turns. Each ally is worth 8 Fame.
- Attacking a city-state wipes your influence there and costs 10 with all
  others; capturing one costs 15 more with the rest. It can still be taken.

### Governments and policies
- Culture now also fills a realm-wide store, on top of growing each city's
  borders as before.
- Policies cost 30, 60, 100, 150, 210, 280, 360, 450 culture. Eight exist:
  Tradition, Frontier, Commerce, Learning, Discipline, Masons, Patronage,
  Caravans. Each is worth 4 Fame.
- From the second age a realm picks a government: Monarchy, Republic,
  Warhost or Magocracy. It can be changed after 20 turns.

### Wonders
- Eight wonders, each standing once in the world: Terraced Gardens, Hall of
  Records, Sea Beacon, Anvil of Ages, Moonwell, Hall of Heroes, Grand
  Bazaar, Sky Spire. Built in a city queue like a building.
- When one is finished, anyone else building it gets the production already
  spent back as gold. A wonder is worth 12 Fame and passes with its city.

### Trade routes
- With Trade, a city may run one route to any found city within 12 tiles:
  your own, a city-state, or a rival you are not at war with.
- Routes in use: 1, plus 1 per city with a Market (up to 3), plus Caravans
  and the Grand Bazaar.
- Gold a turn: 2 + distance/3, +2 abroad, +1 with Caravans. A rival's city
  also gives +1 lore and earns its owner +1 gold.
- A raider or thrall within 2 tiles of either end stops the income. A route
  lasts 30 turns, and ends early if either city changes hands or war comes.

## Interface

A Realm button beside Spells opens one panel: government, policies, rivals
(declare war, offer or answer peace), city-states (gift), trade routes and
wonders. Wonders and trade routes are also in the city panel. A city-state's
sheet shows influence and a gift button. Notifications call out a policy
that can be adopted, a government to choose, and a peace offer.

## Left to later

Tribute and alliances between players; city-states asking for things;
shared vision; victory types (stage 3).
