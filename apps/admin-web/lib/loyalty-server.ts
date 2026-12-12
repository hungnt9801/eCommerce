/**
 * **Gọi API điểm thưởng phía server** (RSC) — `LOY-001` / `W31-3`. Token chỉ ở server (F2); hàm thuần ở `lib/loyalty.ts`.
 * 🚨 Chỉ đúng các route `/api/v1/loyalty/*` có trong `schema.d.ts`.
 */
import { ApiError, apiGet } from "@/lib/api";
import {
  LOYALTY_PAGE_SIZE,
  phanLoaiLoi,
  toPage,
  type KetQuaTai,
  type AdjustmentStatusKey,
  type LoyaltyAdjustmentRequestDto,
  type LoyaltyBalanceDto,
  type LoyaltyLedgerEntryDto,
  type LoyaltyReconciliationDto,
  type Page,
} from "@/lib/loyalty";

// ── Gọi API (server component) ───────────────────────────────────────────────────────────────────────
async function boc<T>(goi: () => Promise<T>): Promise<KetQuaTai<T>> {
  try {
    return { kieu: "ok", duLieu: await goi() };
  } catch (e) {
    return e instanceof ApiError ? phanLoaiLoi(e.code, e.status) : phanLoaiLoi(null, null);
  }
}

/** `GET /api/v1/loyalty/balance?customerId=` — `Loyalty.View`. */
export function taiSoDu(customerId: string): Promise<KetQuaTai<LoyaltyBalanceDto>> {
  return boc(() =>
    apiGet<LoyaltyBalanceDto>(`/api/v1/loyalty/balance?customerId=${encodeURIComponent(customerId)}`),
  );
}

/** `GET /api/v1/loyalty/ledger` — `Loyalty.View`; `OccurredAtUtc` giảm dần (mặc định BE). */
export function taiLichSu(
  customerId: string,
  page: number,
): Promise<KetQuaTai<Page<LoyaltyLedgerEntryDto>>> {
  const qs = new URLSearchParams({
    CustomerId: customerId,
    Page: String(page),
    PageSize: String(LOYALTY_PAGE_SIZE),
  });
  return boc(async () =>
    toPage(
      await apiGet<{
        items?: LoyaltyLedgerEntryDto[] | null;
        total?: number;
        page?: number;
        pageSize?: number;
      }>(`/api/v1/loyalty/ledger?${qs.toString()}`),
    ),
  );
}

/** `GET /api/v1/loyalty/reconciliation[?customerId=]` — `Loyalty.View`; bỏ `customerId` = quét toàn tenant. */
export function taiDoiSoat(customerId?: string): Promise<KetQuaTai<LoyaltyReconciliationDto>> {
  const qs = customerId ? `?customerId=${encodeURIComponent(customerId)}` : "";
  return boc(() => apiGet<LoyaltyReconciliationDto>(`/api/v1/loyalty/reconciliation${qs}`));
}

/** `GET /api/v1/loyalty/adjustments` — `Loyalty.Adjust`. `status` rỗng = bỏ lọc; mặc định gọi với `PendingApproval`. */
export function taiDieuChinh(
  status: AdjustmentStatusKey | "all",
  page: number,
): Promise<KetQuaTai<Page<LoyaltyAdjustmentRequestDto>>> {
  const qs = new URLSearchParams({ Page: String(page), PageSize: String(LOYALTY_PAGE_SIZE) });
  if (status !== "all") qs.set("Status", status);
  return boc(async () =>
    toPage(
      await apiGet<{
        items?: LoyaltyAdjustmentRequestDto[] | null;
        total?: number;
        page?: number;
        pageSize?: number;
      }>(`/api/v1/loyalty/adjustments?${qs.toString()}`),
    ),
  );
}
