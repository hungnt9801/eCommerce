/**
 * Pure, locale-aware display formatters.
 *
 * No React/Next imports: this module is imported by client components (tables,
 * POS) and by unit tests. The locale is always an explicit argument with a
 * default of "vi", so existing one-argument callers keep the exact vi-VN output.
 *
 * Number locales: vi -> vi-VN, en -> en-US.
 * Date locales:   vi -> vi-VN, en -> en-GB (keeps dd/MM/YYYY and 24h HH:mm).
 * Missing/unknown locale falls back to the vi-VN output.
 * Money/amount are always VND: separators change with locale, the currency does not.
 */

export const TIME_ZONE = "Asia/Ho_Chi_Minh";

const DASH = "—"; // em dash, shown for null/NaN values

function isEnglish(locale: string): boolean {
  return locale.toLowerCase().startsWith("en");
}

function numberLocale(locale: string): string {
  return isEnglish(locale) ? "en-US" : "vi-VN";
}

function dateLocale(locale: string): string {
  return isEnglish(locale) ? "en-GB" : "vi-VN";
}

const numberFormatters = new Map<string, Intl.NumberFormat>();

function getNumberFormatter(locale: string, maximumFractionDigits: number): Intl.NumberFormat {
  const intlLocale = numberLocale(locale);
  const cacheKey = `${intlLocale}:${maximumFractionDigits}`;
  let formatter = numberFormatters.get(cacheKey);
  if (!formatter) {
    formatter = new Intl.NumberFormat(intlLocale, { maximumFractionDigits });
    numberFormatters.set(cacheKey, formatter);
  }
  return formatter;
}

const dateFormatters = new Map<string, Intl.DateTimeFormat>();

function getDateFormatter(locale: string, withTime: boolean): Intl.DateTimeFormat {
  const intlLocale = dateLocale(locale);
  const cacheKey = `${intlLocale}:${withTime ? "datetime" : "date"}`;
  let formatter = dateFormatters.get(cacheKey);
  if (!formatter) {
    const options: Intl.DateTimeFormatOptions = {
      timeZone: TIME_ZONE,
      day: "2-digit",
      month: "2-digit",
      year: "numeric",
    };
    if (withTime) {
      options.hour = "2-digit";
      options.minute = "2-digit";
    }
    formatter = new Intl.DateTimeFormat(intlLocale, options);
    dateFormatters.set(cacheKey, formatter);
  }
  return formatter;
}

const timeFormatters = new Map<string, Intl.DateTimeFormat>();

function getTimeFormatter(locale: string): Intl.DateTimeFormat {
  const intlLocale = dateLocale(locale);
  let formatter = timeFormatters.get(intlLocale);
  if (!formatter) {
    formatter = new Intl.DateTimeFormat(intlLocale, {
      timeZone: TIME_ZONE,
      hour: "2-digit",
      minute: "2-digit",
      hourCycle: "h23",
    });
    timeFormatters.set(intlLocale, formatter);
  }
  return formatter;
}

function formatNumber(
  value: number | null | undefined,
  locale: string,
  maximumFractionDigits: number,
  guardNegativeZero: boolean
): string {
  if (value === null || value === undefined || Number.isNaN(value)) return DASH;
  // `-0` after (0 - 0) would print as "-0"; normalize it for clean columns.
  const normalized = guardNegativeZero && Object.is(value, -0) ? 0 : value;
  return getNumberFormatter(locale, maximumFractionDigits).format(normalized);
}

/** Quantity: up to 3 decimals (`1,5` / `1.234,567`). */
export function qty(value: number | null | undefined, locale: string = "vi"): string {
  return formatNumber(value, locale, 3, true);
}

/** Money amount: up to 2 decimals (line totals, unit prices). Always VND. */
export function amount(value: number | null | undefined, locale: string = "vi"): string {
  return formatNumber(value, locale, 2, true);
}

/** Integer (row counts, record totals). */
export function int(value: number | null | undefined, locale: string = "vi"): string {
  return formatNumber(value, locale, 0, false);
}

/** VND money: no decimals. Always VND. */
export function money(value: number | null | undefined, locale: string = "vi"): string {
  return formatNumber(value, locale, 0, false);
}

function formatDate(iso: string | null | undefined, locale: string, withTime: boolean): string {
  if (!iso) return DASH;
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return DASH;
  return getDateFormatter(locale, withTime).format(date);
}

/** Date and time in Asia/Ho_Chi_Minh, `dd/MM/YYYY HH:mm` (24h) in both locales. */
export function dateTime(iso: string | null | undefined, locale: string = "vi"): string {
  return formatDate(iso, locale, true);
}

/** Date only in Asia/Ho_Chi_Minh, `dd/MM/YYYY` in both locales. */
export function dateOnly(iso: string | null | undefined, locale: string = "vi"): string {
  return formatDate(iso, locale, false);
}

/** Time only in Asia/Ho_Chi_Minh, `HH:mm` (24h) in both locales. */
export function timeOnly(iso: string | null | undefined, locale: string = "vi"): string {
  if (!iso) return DASH;
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return DASH;
  return getTimeFormatter(locale).format(date);
}

/**
 * `dd/MM/YYYY HH:mm` in Asia/Ho_Chi_Minh — the order used by timelines and
 * audit rows (§3.13). Composed from the two display helpers above so both
 * parts stay locale-aware and 24h; falls back to the dash for bad input.
 */
export function dateTimeDMY(
  iso: string | null | undefined,
  locale: string = "vi"
): string {
  const date = dateOnly(iso, locale);
  const time = timeOnly(iso, locale);
  if (date === DASH || time === DASH) return DASH;
  return `${date} ${time}`;
}

const fileStampFormatter = new Intl.DateTimeFormat("en-CA", {
  timeZone: TIME_ZONE,
  year: "numeric",
  month: "2-digit",
  day: "2-digit",
});

/**
 * Calendar date as `YYYY-MM-DD` in Asia/Ho_Chi_Minh — the file-name format
 * (`09` §5.3: CSV name stamp). Locale-independent on purpose; validates the
 * value like the display formatters and returns the dash for bad input.
 */
export function dateStamp(value: Date | string = new Date()): string {
  const date = typeof value === "string" ? new Date(value) : value;
  if (Number.isNaN(date.getTime())) return DASH;
  return fileStampFormatter.format(date);
}
