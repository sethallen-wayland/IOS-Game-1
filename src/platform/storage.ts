export interface KeyValue {
  get(key: string): string | null;
  set(key: string, value: string): void;
  remove(key: string): void;
}

/** Wraps a browser store; if it is missing, blocked or full, values are kept in memory so the game keeps running. */
export function createStorage(backend?: Pick<Storage, 'getItem' | 'setItem' | 'removeItem'> | null): KeyValue {
  const mem = new Map<string, string>();
  return {
    get(key) {
      if (mem.has(key)) return mem.get(key)!;
      try { return backend ? backend.getItem(key) : null; } catch { return null; }
    },
    set(key, value) {
      try {
        if (!backend) throw new Error('no backend');
        backend.setItem(key, value);
        mem.delete(key);
      } catch { mem.set(key, value); }
    },
    remove(key) {
      mem.delete(key);
      try { backend?.removeItem(key); } catch { /* nothing to remove */ }
    },
  };
}

export function browserStorage(): KeyValue {
  let backend: Storage | null = null;
  try { backend = globalThis.localStorage ?? null; } catch { backend = null; }
  return createStorage(backend);
}
