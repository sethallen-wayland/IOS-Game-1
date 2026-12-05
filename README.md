# Meridian (working title)

A turn-based fantasy strategy game played solo against computer opponents: eight races, cities with quarters and buildings,
a forty-tech research tree, and octagon-tiled worlds that wrap in both directions.
Built as a web app so it can be wrapped for the App Store and Google Play later.

This is a **private preview build**: purchases and ads are clearly labelled stand-ins and no money is taken.

## Run it

```bash
npm install
npm run dev        # open the printed address on your phone (same Wi-Fi) or desktop
```

```bash
npm test           # rules, computer-player and profile tests
npm run build      # production build in dist/
npm run e2e        # phone and desktop browser smoke test (run after build)
```

`BALANCE=1 N=200 SIZE=small npx vitest run tests/balance.test.ts` prints race win rates from computer-only matches.
`npm run build:single` writes `dist/single.html`, one self-contained file for sharing a preview.

## Layout

| Folder | What it holds |
|---|---|
| `src/engine` | The rules. Pure and seeded: no DOM, no timers, state is plain JSON, every change goes through `applyAction`. |
| `src/ai` | The computer player. Reads state, returns one legal action at a time. |
| `src/ui` | Canvas map, match screen, menus. All text is in `strings.ts`. |
| `src/platform` | Storage, purchase and ad interfaces with web stand-ins. |
| `src/profile.ts` | Owned races, mastery stars, daily challenge, settings, saved match. |
| `docs/superpowers` | Design and build plan. |

## Before a store release

- Wrap with Capacitor (`dist/` is the web root) and build in Xcode / Android Studio.
- Replace the stand-ins in `src/platform/store.ts` and `ads.ts` with the store purchase and ad plugins; nothing else changes.
- Clear the name, add a privacy policy, store listings and age rating.
