import { RACE_LIST, RACES } from '../engine/data';

export interface Product { id: string; title: string; price: string; description: string }
export type PurchaseResult = { ok: true; id: string } | { ok: false; reason: 'cancelled' | 'failed' };

export interface Store {
  products(): Promise<Product[]>;
  purchase(id: string): Promise<PurchaseResult>;
  restore(): Promise<string[]>;
  owned(): string[];
}

export const BUNDLE_ID = 'bundle.all';
export const raceProductId = (race: string) => `race.${race}`;

export const CATALOGUE: Product[] = [
  ...RACE_LIST.filter((c) => !RACES[c].free).map((c) => ({
    id: raceProductId(c), title: RACES[c].name, price: '$1.99', description: `Play as the ${RACES[c].name}`,
  })),
  { id: BUNDLE_ID, title: 'All races', price: '$5.99', description: 'Every race, including future ones' },
];

/**
 * Stand-in for the App Store / Google Play purchase systems. It asks the player to confirm on a
 * clearly labelled test sheet and records ownership locally. Replaced by the store plugin at wrap time.
 */
export function createWebStore(opts: {
  load(): string[];
  save(owned: string[]): void;
  confirm(product: Product): Promise<boolean>;
}): Store {
  return {
    async products() { return CATALOGUE; },
    async purchase(id) {
      const product = CATALOGUE.find((p) => p.id === id);
      if (!product) return { ok: false, reason: 'failed' };
      if (!(await opts.confirm(product))) return { ok: false, reason: 'cancelled' };
      const owned = opts.load();
      if (!owned.includes(id)) opts.save([...owned, id]);
      return { ok: true, id };
    },
    async restore() { return opts.load(); },
    owned() { return opts.load(); },
  };
}
