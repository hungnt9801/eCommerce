import { cookies } from "next/headers";
import { getRequestConfig } from "next-intl/server";

/**
 * No-routing i18n (docs/ui/01-kien-truc-ui.md §6.4.1-6.4.2, docs/ui/03-i18n.md §3.5).
 *
 * Locale source = the `NEXT_LOCALE` cookie only (`vi`/`en`). No URL prefix,
 * no middleware, no `Accept-Language`: routes and E2E selectors stay unchanged.
 *
 * `vi` is always loaded because it is the fallback catalogue used by
 * `getMessageFallback` (BR-11: never render a raw key). `en` is loaded on demand.
 */

const LOCALES = ["vi", "en"] as const;
const DEFAULT_LOCALE = "vi";

/**
 * Walk the `vi` catalogue by `namespace` + `key` so a message that is missing in
 * the active locale still renders Vietnamese instead of a raw dotted key.
 */
function traKhoa(root: unknown, namespace: string | undefined, key: string): string {
  const path = namespace ? `${namespace}.${key}` : key;
  let current: unknown = root;
  for (const segment of path.split(".")) {
    if (current && typeof current === "object" && segment in (current as Record<string, unknown>)) {
      current = (current as Record<string, unknown>)[segment];
    } else {
      return "—";
    }
  }
  return typeof current === "string" ? current : "—";
}

export default getRequestConfig(async () => {
  const raw = (await cookies()).get("NEXT_LOCALE")?.value;
  const locale = (LOCALES as readonly string[]).includes(raw ?? "")
    ? (raw as (typeof LOCALES)[number])
    : DEFAULT_LOCALE;

  const vi = (await import("../messages/vi.json")).default;
  const messages = locale === "vi" ? vi : (await import("../messages/en.json")).default;

  return {
    locale,
    messages,
    timeZone: "Asia/Ho_Chi_Minh",
    onError: (error) => {
      if (process.env.NODE_ENV !== "production") {
        console.error(error);
      }
    },
    getMessageFallback: ({ namespace, key }) => traKhoa(vi, namespace, key),
  };
});
