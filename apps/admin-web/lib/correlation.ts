/**
 * **Mã tra cứu (`CorrelationId`)** — `D-531` Q28 (a), `XC-005` BR-XC-005-001 (Host trả header `X-Correlation-Id`).
 *
 * 📌 Tệp thuần (không import `next-auth`/`@/lib/api`) ⇒ dùng được ở route handler, server component và client component.
 * 🔒 Allowlist **một** tên header; giá trị phải khớp `^[A-Za-z0-9-]{1,64}$` (không cho ký tự điều khiển/HTML lọt ra UI
 * hay vào header phản hồi của BFF).
 */
export const TEN_HEADER_CORRELATION = "X-Correlation-Id";

const MAU_CORRELATION = /^[A-Za-z0-9-]{1,64}$/;

/** Giá trị header hợp lệ → chính nó; thiếu/sai dạng → `null`. */
export function docCorrelationId(headers: Pick<Headers, "get"> | null | undefined): string | null {
  const v = headers?.get(TEN_HEADER_CORRELATION);
  return typeof v === "string" && MAU_CORRELATION.test(v) ? v : null;
}

/**
 * Header phản hồi BFF được chuyển tiếp từ Host: **chỉ** `X-Correlation-Id` (hợp lệ). Không chép cả bộ header — không
 * lọt `Set-Cookie`/header nội bộ.
 */
export function chonHeaderPhanHoi(upstream: Pick<Headers, "get">): Record<string, string> {
  const id = docCorrelationId(upstream);
  return id === null ? {} : { [TEN_HEADER_CORRELATION]: id };
}
