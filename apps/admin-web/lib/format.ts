/**
 * Hàm hiển thị số/ngày nay nằm ở `@ecommerce/ui` (`docs/ui/01-kien-truc-ui.md` §6.4.6).
 *
 * Tệp này là **lớp re-export mỏng** để `import { money } from "@/lib/format"` giữ
 * nguyên: các hàm hiển thị mặc định locale `"vi"`, nên mọi điểm gọi **1 tham số**
 * vẫn render **y hệt** trước đây (ảnh `vi` 0 pixel, `test/format.test.ts` không sửa).
 *
 * `vnDateToUtcIso`/`todayVn` **giữ tại app**: biên ngày `+07:00` là bất biến nghiệp
 * vụ, không thuộc gói trình bày.
 */
import { TIME_ZONE, amount, dateOnly, dateTime, int, money, qty } from "@ecommerce/ui/lib/format";

export { TIME_ZONE, amount, dateOnly, dateTime, int, money, qty };

/**
 * Ngày (YYYY-MM-DD) → **UTC** theo giờ Việt Nam, dùng cho tham số `fromUtc`/`toUtc`.
 * 📌 `cuoiNgay = true` ⇒ 23:59:59.999 để "đến ngày 03/11" bao trùm cả ngày, không lọt phiếu chiều.
 */
export function vnDateToUtcIso(ngay: string, cuoiNgay = false): string | null {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(ngay)) return null;
  // `+07:00` cố định: Việt Nam **không** có DST — dùng offset cứng để không phụ thuộc TZ của máy chạy.
  const d = new Date(`${ngay}T${cuoiNgay ? "23:59:59.999" : "00:00:00.000"}+07:00`);
  return Number.isNaN(d.getTime()) ? null : d.toISOString();
}

/** Hôm nay theo giờ Việt Nam, dạng `YYYY-MM-DD` (dùng cho `defaultValue` của ô ngày). */
export function todayVn(): string {
  const parts = new Intl.DateTimeFormat("en-CA", {
    timeZone: TIME_ZONE,
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
  }).format(new Date());
  return parts; // en-CA ⇒ YYYY-MM-DD
}
