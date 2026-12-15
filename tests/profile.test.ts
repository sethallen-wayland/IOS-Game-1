import { describe, expect, it } from 'vitest';
import { createGame } from '../src/engine';
import { createStorage } from '../src/platform/storage';
import { BUNDLE_ID, CATALOGUE, createWebStore, raceProductId } from '../src/platform/store';
import {
  adsRemoved, canPlay, currentStreak, dailyChallenge, defaultProfile, isUnlocked, loadMatch, loadProfile, recordResult, saveMatch, saveProfile, stars,
} from '../src/profile';

const game = () => createGame({ seed: 5, size: 'duel', players: [{ race: 'humans', ai: false, difficulty: 'normal' }, { race: 'orcs', ai: true, difficulty: 'normal' }] });

describe('profile and shop', () => {
  it('sells five races and a bundle under race ids', () => {
    expect(CATALOGUE.map((p) => p.id)).toEqual(['race.orcs', 'race.darkelves', 'race.lizardfolk', 'race.halflings', 'race.drakkull', BUNDLE_ID]);
    expect(CATALOGUE[0].price).toBe('$1.99'); expect(CATALOGUE[5].price).toBe('$5.99');
  });
  it('unlocks by purchase, bundle or one-match trial', async () => {
    const p = defaultProfile();
    expect(isUnlocked(p, 'humans')).toBe(true); expect(isUnlocked(p, 'drakkull')).toBe(false); expect(adsRemoved(p)).toBe(false);
    const store = createWebStore({ load: () => p.owned, save: (o) => { p.owned = o; }, confirm: async () => true });
    expect(await store.purchase(raceProductId('drakkull'))).toEqual({ ok: true, id: 'race.drakkull' });
    expect(isUnlocked(p, 'drakkull')).toBe(true); expect(isUnlocked(p, 'orcs')).toBe(false); expect(adsRemoved(p)).toBe(true);
    p.trial = 'orcs'; expect(canPlay(p, 'orcs')).toBe(true);
    p.owned = [BUNDLE_ID]; expect(isUnlocked(p, 'halflings')).toBe(true);
    const no = createWebStore({ load: () => [], save: () => {}, confirm: async () => false });
    expect(await no.purchase('race.orcs')).toEqual({ ok: false, reason: 'cancelled' });
    expect(await no.purchase('nope')).toEqual({ ok: false, reason: 'failed' });
  });
  it('records mastery per race and the daily streak', () => {
    const p = defaultProfile();
    expect(recordResult(p, { race: 'elves', difficulty: 'hard', won: true, fame: 100 })).toBe(1);
    expect(recordResult(p, { race: 'elves', difficulty: 'hard', won: true, fame: 100 })).toBe(0);
    expect(stars(p, 'elves')).toBe(1); expect(stars(p, 'humans')).toBe(0);
    recordResult(p, { race: 'humans', difficulty: 'easy', won: false, fame: 80, tag: 'daily:2026-12-05' });
    recordResult(p, { race: 'humans', difficulty: 'easy', won: false, fame: 60, tag: 'daily:2026-12-06' });
    expect(p.daily.streak).toBe(2); expect(currentStreak(p, '2026-12-07')).toBe(2); expect(currentStreak(p, '2026-12-08')).toBe(0);
    expect(dailyChallenge('2026-12-05')).toEqual(dailyChallenge('2026-12-05'));
  });
  it('saves and loads a match, and throws away old or broken saves', () => {
    const kv = createStorage(null); const s = game();
    saveMatch(kv, s);
    expect(JSON.stringify(loadMatch(kv))).toBe(JSON.stringify(s));
    // version 5 was the square-grid map: it must not load as a hex map;
    // version 6 had no loyalty, upkeep stocks or turmoil
    for (const bad of ['{', JSON.stringify({ ...s, version: 1 }), JSON.stringify({ ...s, version: 5 }), JSON.stringify({ ...s, version: 6 }), JSON.stringify({ ...s, tiles: [] }), JSON.stringify({ ...s, over: true })]) {
      kv.set('meridian2.match', bad);
      expect(loadMatch(kv)).toBeNull(); expect(kv.get('meridian2.match')).toBeNull();
    }
  });
  it('keeps working when storage fails', () => {
    const kv = createStorage({ getItem: () => { throw new Error('blocked'); }, setItem: () => { throw new Error('full'); }, removeItem: () => { throw new Error('blocked'); } });
    expect(loadProfile(kv)).toEqual(defaultProfile());
    const p = defaultProfile(); p.matches = 3;
    saveProfile(kv, p);
    expect(loadProfile(kv).matches).toBe(3);
    saveMatch(kv, game()); expect(loadMatch(kv)).not.toBeNull();
  });
});
