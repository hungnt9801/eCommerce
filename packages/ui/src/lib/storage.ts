/**
 * Client storage adapter (`D-359` ①/AQ2). Patterns never touch
 * `window`/`localStorage` directly: the caller may pass a `UiStorage`, and the
 * only place that resolves the browser default is this file (D-359 ⑥).
 */

export interface UiStorage {
  getItem(key: string): string | null;
  setItem(key: string, value: string): void;
}

/**
 * Returns `window.localStorage` on the client, or `null` during SSR or when the
 * browser blocks storage (Safari private mode, quota errors). Reads must not
 * throw; callers guard `getItem`/`setItem` with their own try/catch.
 */
export function resolveDefaultStorage(): UiStorage | null {
  if (typeof window === "undefined") return null;
  try {
    return window.localStorage;
  } catch {
    return null;
  }
}
