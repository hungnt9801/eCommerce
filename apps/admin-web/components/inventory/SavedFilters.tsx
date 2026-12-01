"use client";

/**
 * **Chuyển bộ lọc đã lưu v1 → v2** — `docs/ui/01-kien-truc-ui.md` §13.4.
 *
 * Trước `UI-47`, `SavedFilters` tự vẽ danh sách bộ lọc và lưu `{ten, search}`
 * dưới khoá `nh:bill-filters:v1`. Màn `inventory/bill` nay dùng `FilterBar` của
 * `@ecommerce/ui` (lưu `{id, name, filters}`), nên đọc v1 **một lần** rồi chuyển
 * sang khoá mới `nh:filters:v2:<business>:inventory-bill`.
 *
 * ⚠️ Bộ lọc là **tiện ích** (mất cũng chỉ phiền, không mất dữ liệu nghiệp vụ)
 * ⇒ không backfill phức tạp; localStorage hỏng/chế độ riêng tư thì bỏ qua,
 * không làm sập màn.
 */

const LEGACY_STORAGE_KEY = "nh:bill-filters:v1";

/** Khoá v2 do app cấp cho `FilterBar.storageKey` (§13.4). */
export function savedFiltersStorageKey(business: string): string {
  return `nh:filters:v2:${business}:inventory-bill`;
}

type LegacySavedFilter = { ten?: unknown; search?: unknown };

function isLegacySavedFilter(entry: unknown): entry is { ten: string; search: string } {
  if (entry == null || typeof entry !== "object") return false;
  const candidate = entry as LegacySavedFilter;
  return typeof candidate.ten === "string" && typeof candidate.search === "string";
}

/**
 * Đọc v1 **một lần** (chỉ khi khoá v2 chưa có), chuyển `search` (chuỗi truy vấn
 * `?status=…`) sang `filters` (object), ghi v2 rồi xoá v1. Gọi trong effect
 * trước khi `FilterBar` đọc storage; idempotent (v2 có sẵn ⇒ không làm gì).
 */
export function migrateLegacySavedFilters(storageKey: string): void {
  if (typeof window === "undefined") return;

  let store: Storage | null = null;
  try {
    store = window.localStorage;
  } catch {
    return;
  }

  try {
    if (store.getItem(storageKey) !== null) return;
    const legacyRaw = store.getItem(LEGACY_STORAGE_KEY);
    if (legacyRaw === null) return;

    const parsed: unknown = JSON.parse(legacyRaw);
    if (!Array.isArray(parsed)) return;

    const migrated = parsed.filter(isLegacySavedFilter).map((entry, index) => {
      const query = entry.search.startsWith("?") ? entry.search.slice(1) : entry.search;
      const filters: Record<string, string> = {};
      for (const [key, value] of new URLSearchParams(query)) {
        // `page` thuộc trạng thái xem, không thuộc bộ lọc (§13.4).
        if (key === "page") continue;
        filters[key] = value;
      }
      return { id: `legacy-${index}-${entry.ten}`, name: entry.ten, filters };
    });

    if (migrated.length > 0) {
      store.setItem(storageKey, JSON.stringify(migrated));
    }
    store.removeItem(LEGACY_STORAGE_KEY);
  } catch {
    // localStorage hỏng / chế độ riêng tư: bỏ qua, không chặn màn hình.
  }
}
