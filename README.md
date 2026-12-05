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

## iPhone and iPad app

The `ios/` folder is an Xcode project that wraps the game as a native app
(built with Capacitor). Building it needs a Mac with Xcode 15 or later and
CocoaPods (`sudo gem install cocoapods`).

```bash
npm install
```

```bash
npm run ios:sync
```

```bash
npm run ios:open
```

`ios:sync` builds the game and copies it into the Xcode project; run it again
after every change to the game. `ios:open` opens Xcode. There, pick the
**App** target, choose your team under Signing & Capabilities, select a
simulator or a plugged-in iPhone, and press Run.

Before the first upload to App Store Connect:

- Replace the placeholder identifier `com.example.meridian` with your own, in
  `capacitor.config.ts` and in Xcode (App target, General, Bundle Identifier).
  It cannot be changed after the first upload.
- The app icon and launch image live in `ios/App/App/Assets.xcassets`.
- Saves are kept on the device in the app's own storage. Deleting the app
  deletes them.
- Purchases and ads are still the test stand-ins in `src/platform`. Real
  ones need StoreKit and an ad network wired in behind the same interfaces.

## Before a store release

- Wrap with Capacitor (`dist/` is the web root) and build in Xcode / Android Studio.
- Replace the stand-ins in `src/platform/store.ts` and `ads.ts` with the store purchase and ad plugins; nothing else changes.
- Clear the name, add a privacy policy, store listings and age rating.
