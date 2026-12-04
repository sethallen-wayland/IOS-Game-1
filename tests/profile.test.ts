import { describe, expect, it } from 'vitest';
import { createGame } from '../src/engine';
import { createStorage } from '../src/platform/storage';
import { BUNDLE_ID, CATALOGUE, createWebStore } from '../src/platform/store';
import {
  adsRemoved, canPlay, clearMatch, currentStreak, dailyChallenge, defaultProfile, isUnlocked, loadMatch, loadProfile,
  localDate, recordResult, saveMatch, saveProfile, stars,
} from '../src/profile';

const broken = { getItem() { throw new Error('denied'); }, setItem() { throw new Error('quota'); }, removeItem() { throw new Error('denied'); } };
const fake = () => { const m = new Map<string, string>(); return { getItem: (k: string) => m.get(k) ?? null, setItem: (k: string, v: string) => void m.set(k, v), removeItem: (k: string) => void m.delete(k) }; };

describe('storage', () => {
  it('falls back to memory when the browser store throws or is missing', () => {
    for (const kv of [createStorage(broken), createStorage(null)]) {
      kv.set('a', '1');
      expect(kv.get('a')).toBe('1');
      kv.remove('a');
      expect(kv.get('a')).toBeNull();
    }
  });
  it('round-trips a match and discards corrupt or outdated ones', () => {
    const kv = createStorage(fake());
    const s = createGame({ seed: 3, size: 'small', players: [{ civ: 'rome', ai: false, difficulty: 'normal' }, { civ: 'egypt', ai: true, difficulty: 'normal' }] });
    saveMatch(kv, s);
    expect(loadMatch(kv)).toEqual(s);
    for (const bad of ['{not json', 'null', '[]', JSON.stringify({ ...s, version: 0 }), JSON.stringify({ ...s, tiles: [] }), JSON.stringify({ ...s, current: 9 })]) {
      kv.set('meridian.match', bad);
      expect(loadMatch(kv)).toBeNull();
      expect(kv.get('meridian.match')).toBeNull();
    }
    saveMatch(kv, s); clearMatch(kv);
    expect(loadMatch(kv)).toBeNull();
  });
  it('recovers a default profile from bad data', () => {
    const kv = createStorage(fake());
    kv.set('meridian.profile', '{"version":7}');
    expect(loadProfile(kv)).toEqual(defaultProfile());
    const p = defaultProfile(); p.owned.push('civ.maya');
    saveProfile(kv, p);
    expect(loadProfile(kv).owned).toEqual(['civ.maya']);
  });
});

describe('shop', () => {
  it('unlocks one civilization, or all with the bundle; cancelling changes nothing', async () => {
    const p = defaultProfile();
    let answer = false;
    const store = createWebStore({ load: () => p.owned, save: (o) => { p.owned = o; }, confirm: async () => answer });
    expect((await store.products()).length).toBe(6);
    expect(CATALOGUE.find((x) => x.id === BUNDLE_ID)!.price).toBe('$5.99');
    expect(await store.purchase('civ.maya')).toEqual({ ok: false, reason: 'cancelled' });
    expect(isUnlocked(p, 'maya')).toBe(false);
    expect(adsRemoved(p)).toBe(false);
    answer = true;
    expect(await store.purchase('civ.maya')).toEqual({ ok: true, id: 'civ.maya' });
    expect(isUnlocked(p, 'maya')).toBe(true);
    expect(isUnlocked(p, 'japan')).toBe(false);
    expect(adsRemoved(p)).toBe(true);
    expect(await store.purchase('nope')).toEqual({ ok: false, reason: 'failed' });
    await store.purchase(BUNDLE_ID);
    expect(isUnlocked(p, 'japan')).toBe(true);
    expect(isUnlocked(p, 'rome')).toBe(true);
  });
  it('lets a trial civilization be played without owning it', () => {
    const p = defaultProfile();
    expect(canPlay(p, 'persia')).toBe(false);
    p.trial = 'persia';
    expect(canPlay(p, 'persia')).toBe(true);
    expect(isUnlocked(p, 'persia')).toBe(false);
  });
});

describe('coming back', () => {
  it('awards one star per difficulty won', () => {
    const p = defaultProfile();
    expect(recordResult(p, { civ: 'rome', difficulty: 'normal', won: false, fame: 50 })).toBe(0);
    expect(recordResult(p, { civ: 'rome', difficulty: 'normal', won: true, fame: 200 })).toBe(1);
    expect(recordResult(p, { civ: 'rome', difficulty: 'normal', won: true, fame: 210 })).toBe(0);
    expect(recordResult(p, { civ: 'rome', difficulty: 'hard', won: true, fame: 210 })).toBe(1);
    expect(stars(p, 'rome')).toBe(2);
    expect(p.matches).toBe(4);
  });
  it('fixes the daily challenge for a date and counts a streak of consecutive days', () => {
    expect(dailyChallenge('2026-12-04')).toEqual(dailyChallenge('2026-12-04'));
    expect(dailyChallenge('2026-12-04').seed).not.toBe(dailyChallenge('2026-12-05').seed);
    expect(dailyChallenge('2026-12-04').civ).not.toBe(dailyChallenge('2026-12-05').civ);
    expect(localDate(new Date(2026, 0, 5))).toBe('2026-01-05');
    const p = defaultProfile();
    const play = (date: string, fame: number) => recordResult(p, { civ: 'rome', difficulty: 'normal', won: false, fame, tag: `daily:${date}` });
    play('2026-12-04', 100); play('2026-12-04', 80);
    expect(p.daily).toMatchObject({ streak: 1, best: 100 });
    play('2026-12-05', 60);
    expect(p.daily).toMatchObject({ streak: 2, best: 60 });
    expect(currentStreak(p, '2026-12-06')).toBe(2);
    expect(currentStreak(p, '2026-12-07')).toBe(0);
    play('2026-12-31', 10); play('2027-01-01', 10);
    expect(p.daily.streak).toBe(2);
    play('2027-01-05', 10);
    expect(p.daily.streak).toBe(1);
  });
});
