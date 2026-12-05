import { RACE_LIST, RACES } from './engine/data';
import { hashSeed } from './engine/rng';
import { STATE_VERSION, type RaceId, type Difficulty, type State } from './engine/types';
import type { KeyValue } from './platform/storage';
import { BUNDLE_ID, raceProductId } from './platform/store';

const PROFILE_KEY = 'meridian2.profile';
const MATCH_KEY = 'meridian2.match';
const DIFFS: Difficulty[] = ['easy', 'normal', 'hard'];

export interface Profile {
  version: 1;
  owned: string[];
  /** For each race, which difficulties have been won: [easy, normal, hard]. */
  mastery: Partial<Record<RaceId, boolean[]>>;
  matches: number;
  /** A locked race unlocked for one match by a rewarded ad. */
  trial: RaceId | null;
  daily: { lastPlayed: string | null; streak: number; bestDate: string | null; best: number };
  settings: { sound: boolean; fast: boolean };
  tutorial: number;
}

export const TUTORIAL_DONE = 99;

export function defaultProfile(): Profile {
  return {
    version: 1, owned: [], mastery: {}, matches: 0, trial: null,
    daily: { lastPlayed: null, streak: 0, bestDate: null, best: 0 },
    settings: { sound: true, fast: false }, tutorial: 0,
  };
}

export function loadProfile(kv: KeyValue): Profile {
  try {
    const raw = kv.get(PROFILE_KEY);
    if (!raw) return defaultProfile();
    const p = JSON.parse(raw);
    if (!p || p.version !== 1 || !Array.isArray(p.owned)) return defaultProfile();
    const d = defaultProfile();
    return { ...d, ...p, daily: { ...d.daily, ...p.daily }, settings: { ...d.settings, ...p.settings }, mastery: p.mastery ?? {} };
  } catch {
    return defaultProfile();
  }
}

export const saveProfile = (kv: KeyValue, p: Profile) => kv.set(PROFILE_KEY, JSON.stringify(p));

/** Set at build time (VITE_UNLOCK_ALL=1) for a private build with everything open and no ads. */
export const UNLOCK_ALL = (import.meta as { env?: Record<string, string> }).env?.VITE_UNLOCK_ALL === '1';
export function isUnlocked(p: Profile, race: RaceId): boolean {
  return UNLOCK_ALL || RACES[race].free || p.owned.includes(BUNDLE_ID) || p.owned.includes(raceProductId(race));
}
export const canPlay = (p: Profile, race: RaceId) => isUnlocked(p, race) || p.trial === race;
export const adsRemoved = (p: Profile) => UNLOCK_ALL || p.owned.length > 0;
export const stars = (p: Profile, race: RaceId) => (p.mastery[race] ?? []).filter(Boolean).length;
export const totalStars = (p: Profile) => RACE_LIST.reduce((n, c) => n + stars(p, c), 0);

export function localDate(d: Date = new Date()): string {
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
}

function dayNumber(date: string): number {
  const [y, m, d] = date.split('-').map(Number);
  return Math.round(Date.UTC(y, m - 1, d) / 86400000);
}

export function dailyChallenge(date: string): { seed: number; race: RaceId; tag: string } {
  return { seed: hashSeed(`meridian2-daily-${date}`), race: RACE_LIST[dayNumber(date) % RACE_LIST.length], tag: `daily:${date}` };
}

/** The streak as it stands today: it lapses if neither today nor yesterday was played. */
export function currentStreak(p: Profile, today: string): number {
  if (!p.daily.lastPlayed) return 0;
  return dayNumber(today) - dayNumber(p.daily.lastPlayed) <= 1 ? p.daily.streak : 0;
}

export interface MatchResult { race: RaceId; difficulty: Difficulty; won: boolean; fame: number; tag?: string }

/** Updates the profile for a finished match and returns how many new stars it earned. */
export function recordResult(p: Profile, r: MatchResult): number {
  p.matches++;
  let gained = 0;
  if (r.won) {
    const row = p.mastery[r.race] ?? [false, false, false];
    const i = DIFFS.indexOf(r.difficulty);
    if (!row[i]) { row[i] = true; gained = 1; }
    p.mastery[r.race] = row;
  }
  if (r.tag?.startsWith('daily:')) {
    const date = r.tag.slice(6);
    if (p.daily.lastPlayed !== date) {
      const gap = p.daily.lastPlayed ? dayNumber(date) - dayNumber(p.daily.lastPlayed) : 99;
      p.daily.streak = gap === 1 ? p.daily.streak + 1 : 1;
      p.daily.lastPlayed = date;
    }
    if (p.daily.bestDate !== date || r.fame > p.daily.best) { p.daily.bestDate = date; p.daily.best = r.fame; }
  }
  return gained;
}

export const saveMatch = (kv: KeyValue, s: State) => kv.set(MATCH_KEY, JSON.stringify(s));
export const clearMatch = (kv: KeyValue) => kv.remove(MATCH_KEY);

/** The match in progress, or null. Anything unreadable or from another format is thrown away. */
export function loadMatch(kv: KeyValue): State | null {
  const raw = kv.get(MATCH_KEY);
  if (!raw) return null;
  try {
    const s = JSON.parse(raw) as State;
    const ok = s && s.version === STATE_VERSION && Array.isArray(s.tiles) && s.tiles.length === s.w * s.h
      && Array.isArray(s.players) && s.players.length > 0 && Array.isArray(s.units) && Array.isArray(s.cities)
      && typeof s.current === 'number' && !!s.players[s.current] && !s.over;
    if (ok) return s;
  } catch { /* fall through */ }
  kv.remove(MATCH_KEY);
  return null;
}
