import { CIV_LIST, CIVS } from './engine/data';
import { hashSeed } from './engine/rng';
import { STATE_VERSION, type CivId, type Difficulty, type State } from './engine/types';
import type { KeyValue } from './platform/storage';
import { BUNDLE_ID, civProductId } from './platform/store';

const PROFILE_KEY = 'meridian.profile';
const MATCH_KEY = 'meridian.match';
const DIFFS: Difficulty[] = ['easy', 'normal', 'hard'];

export interface Profile {
  version: 1;
  owned: string[];
  /** For each civilization, which difficulties have been won: [easy, normal, hard]. */
  mastery: Partial<Record<CivId, boolean[]>>;
  matches: number;
  /** A locked civilization unlocked for one match by a rewarded ad. */
  trial: CivId | null;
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

export function isUnlocked(p: Profile, civ: CivId): boolean {
  return CIVS[civ].free || p.owned.includes(BUNDLE_ID) || p.owned.includes(civProductId(civ));
}
export const canPlay = (p: Profile, civ: CivId) => isUnlocked(p, civ) || p.trial === civ;
export const adsRemoved = (p: Profile) => p.owned.length > 0;
export const stars = (p: Profile, civ: CivId) => (p.mastery[civ] ?? []).filter(Boolean).length;
export const totalStars = (p: Profile) => CIV_LIST.reduce((n, c) => n + stars(p, c), 0);

export function localDate(d: Date = new Date()): string {
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
}

function dayNumber(date: string): number {
  const [y, m, d] = date.split('-').map(Number);
  return Math.round(Date.UTC(y, m - 1, d) / 86400000);
}

export function dailyChallenge(date: string): { seed: number; civ: CivId; tag: string } {
  return { seed: hashSeed(`meridian-daily-${date}`), civ: CIV_LIST[dayNumber(date) % CIV_LIST.length], tag: `daily:${date}` };
}

/** The streak as it stands today: it lapses if neither today nor yesterday was played. */
export function currentStreak(p: Profile, today: string): number {
  if (!p.daily.lastPlayed) return 0;
  return dayNumber(today) - dayNumber(p.daily.lastPlayed) <= 1 ? p.daily.streak : 0;
}

export interface MatchResult { civ: CivId; difficulty: Difficulty; won: boolean; fame: number; tag?: string }

/** Updates the profile for a finished match and returns how many new stars it earned. */
export function recordResult(p: Profile, r: MatchResult): number {
  p.matches++;
  let gained = 0;
  if (r.won) {
    const row = p.mastery[r.civ] ?? [false, false, false];
    const i = DIFFS.indexOf(r.difficulty);
    if (!row[i]) { row[i] = true; gained = 1; }
    p.mastery[r.civ] = row;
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
