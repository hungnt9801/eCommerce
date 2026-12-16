/**
 * **Gọi API GHI điểm thưởng từ trình duyệt** — `LOY-001` / `W31-3` lượt 2. Đi qua BFF `/api/proxy/v1/loyalty/*`
 * (token chỉ ở server, F2). 🚨 Chỉ 3 route ghi có trong `schema.d.ts`: `adjust` · `adjustments/{id}/approve` ·
 * `adjustments/{id}/reject`. `schema.d.ts` **không** khai header `Idempotency-Key` cho các route này (chống trùng
 * nằm ở server: khoá `LoyaltyAdjustment:{tenant}:{customer}:{ticketId}`) ⇒ FE **không** tự bịa header; chống bấm lặp
 * bằng single-flight + `disabled` ở component.
 *
 * `fetchFn` truyền được để test (mặc định `fetch` toàn cục). Không import `next-auth`/`@/lib/api` ⇒ dùng được ở client.
 */
import { docLoiApi } from "@/lib/api-error";
import {
  kiemDieuChinh,
  kiemLyDoTuChoi,
  type AdjustPointsDto,
  type LoiBieuMauDieuChinh,
  type LoyaltyAdjustmentRequestDto,
  type RejectAdjustmentDto,
} from "@/lib/loyalty";

export type KetQuaGhi =
  | { kieu: "ok"; yeuCau: LoyaltyAdjustmentRequestDto }
  | { kieu: "loi"; maLoi: string | null; status: number | null; thongDiep: string };

export type FetchFn = (input: string, init?: RequestInit) => Promise<Response>;

async function post(
  url: string,
  body: unknown | undefined,
  fetchFn: FetchFn,
): Promise<KetQuaGhi> {
  try {
    const res = await fetchFn(url, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: body === undefined ? undefined : JSON.stringify(body),
    });

    if (!res.ok) {
      const failure = docLoiApi(await res.json().catch(() => null), res.status);
      return { kieu: "loi", maLoi: failure.code, status: res.status, thongDiep: failure.message };
    }

    return { kieu: "ok", yeuCau: (await res.json()) as LoyaltyAdjustmentRequestDto };
  } catch {
    return { kieu: "loi", maLoi: null, status: null, thongDiep: "" };
  }
}

/** `POST /api/v1/loyalty/adjust` — `Loyalty.Adjust`. Body đã qua `kiemDieuChinh`. */
export function guiDieuChinh(body: AdjustPointsDto, fetchFn: FetchFn = fetch): Promise<KetQuaGhi> {
  return post("/api/proxy/v1/loyalty/adjust", body, fetchFn);
}

/** `POST /api/v1/loyalty/adjustments/{id}/approve` — `Loyalty.Adjust.Approve`. */
export function guiDuyet(id: string, fetchFn: FetchFn = fetch): Promise<KetQuaGhi> {
  return post(`/api/proxy/v1/loyalty/adjustments/${encodeURIComponent(id)}/approve`, undefined, fetchFn);
}

/**
 * `POST /api/v1/loyalty/adjustments/{id}/reject` — `Loyalty.Adjust.Approve`. `reason` **chỉ** nằm trong body
 * (`RejectAdjustmentDto`), không đưa lên URL/log. FE không tự kiểm "người duyệt khác người tạo" (server quyết, 403).
 */
export function guiTuChoi(id: string, reason: string, fetchFn: FetchFn = fetch): Promise<KetQuaGhi> {
  const body: RejectAdjustmentDto = { reason };
  return post(`/api/proxy/v1/loyalty/adjustments/${encodeURIComponent(id)}/reject`, body, fetchFn);
}

/** Kết quả của đường "kiểm rồi mới gửi": `khongHopLe` ⇒ **0 request** đã đi. */
export type KetQuaGhiCoKiem = KetQuaGhi | { kieu: "khongHopLe"; loi: LoiBieuMauDieuChinh };

/**
 * Đường **duy nhất** form điều chỉnh dùng: kiểm client (trim, `reason`/`ticketId` bắt buộc, `amount ≠ 0`, GUID) rồi
 * mới `POST adjust`. Thiếu một trường ⇒ trả `khongHopLe`, **không** gọi `fetch`.
 */
export async function guiDieuChinhCoKiem(
  input: { customerId: string; amount: string; reason: string; ticketId: string },
  fetchFn: FetchFn = fetch,
): Promise<KetQuaGhiCoKiem> {
  const kq = kiemDieuChinh(input);
  if (!kq.ok) return { kieu: "khongHopLe", loi: kq.loi };
  return guiDieuChinh(kq.body, fetchFn);
}

/** Đường duy nhất của "Từ chối": `reason` rỗng/khoảng trắng ⇒ `khongHopLe`, **0** request. */
export async function guiTuChoiCoKiem(
  id: string,
  lyDoTho: string,
  fetchFn: FetchFn = fetch,
): Promise<KetQuaGhiCoKiem> {
  const reason = kiemLyDoTuChoi(lyDoTho);
  if (reason === null) return { kieu: "khongHopLe", loi: { reason: "required" } };
  return guiTuChoi(id, reason, fetchFn);
}
