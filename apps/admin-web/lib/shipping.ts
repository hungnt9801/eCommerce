/**
 * **Vận đơn trong chi tiết đơn** — `SHP-001` / `W20-3` lượt 1 (`docs/features/shipping/shp-001-…` §6.2, §6.3, §10).
 *
 * 📌 Tệp thuần (không import `next-auth`/`@/lib/api`) ⇒ dùng được ở client component. Mọi lời gọi GHI đi qua BFF
 * `/api/proxy/v1/shipping/*` (token chỉ ở server — F2). `schema.d.ts` **không** khai header `Idempotency-Key` cho
 * 2 route ghi ⇒ FE **không** tự bịa header: chống tạo trùng nằm ở server (A5, unique index); FE chống bấm lặp
 * bằng `disabled` + single-flight ở component.
 */
import type { components } from "@ecommerce/api-client/schema";

import { docCorrelationId } from "./correlation";

type Schemas = components["schemas"];

export type ShipmentDto = Schemas["eCommerce.ShippingHub.Shipments.ShipmentDto"];
export type ShipmentCreateAttemptDto = Schemas["eCommerce.ShippingHub.Shipments.ShipmentCreateAttemptDto"];
export type ShipmentStatus = Schemas["eCommerce.ShippingHub.Shipments.ShipmentStatus"];
export type ShipmentAttemptResult = Schemas["eCommerce.ShippingHub.Shipments.ShipmentAttemptResult"];
export type ShipmentEventDto = Schemas["eCommerce.ShippingHub.Shipments.ShipmentEventDto"];
export type ShipmentEventStatus = Schemas["eCommerce.ShippingHub.Shipments.ShipmentEventStatus"];
export type ShipmentStatusSource = Schemas["eCommerce.ShippingHub.Shipments.ShipmentStatusSource"];

/** Trang kết quả ABP của 2 route danh sách (`{ items, totalCount }`). */
export type ShippingPage<T> = { items?: T[] | null; totalCount?: number };

/** `eCommerceConsts.Permissions.Shipping` (`GroupName` = "eCommerce"). */
export const QUYEN_VAN_DON = {
  view: "eCommerce.Shipping.Shipments.View",
  create: "eCommerce.Shipping.Shipments.Create",
  cancel: "eCommerce.Shipping.Shipments.Cancel",
} as const;

export const DUONG_DAN_API_VAN_DON = "/api/v1/shipping";
/** Qua BFF — token chỉ ở server (`D-12`). */
export const DUONG_DAN_PROXY_VAN_DON = "/api/proxy/v1/shipping";

/** `ShipmentStatus.Cancelled` — trạng thái hấp thụ (SRS §3.2 #7): vận đơn đã chết, đơn được tạo lại (Generation + 1). */
const TRANG_THAI_DA_HUY = 9;

/**
 * Vận đơn **hiện hành** của đơn = `Generation` lớn nhất (SRS §3.2 #1: `Generation = 1 + max`). Danh sách không
 * hứa thứ tự ⇒ FE tự chọn theo `generation`, không theo vị trí.
 */
export function chonVanDonHienHanh(items: readonly ShipmentDto[] | null | undefined): ShipmentDto | null {
  let tot: ShipmentDto | null = null;
  for (const it of items ?? []) {
    if (tot === null || (it.generation ?? 0) > (tot.generation ?? 0)) tot = it;
  }
  return tot;
}

/** Đơn đã có `Shipment` **hiệu lực** (chưa hấp thụ `Cancelled`) ⇒ nút "Tạo vận đơn" vô hiệu (SRS §10, A5). */
export function coVanDonHieuLuc(hienHanh: ShipmentDto | null): boolean {
  return hienHanh !== null && hienHanh.status !== TRANG_THAI_DA_HUY;
}

export type ChenhLechPhi = { huong: "cao" | "thap"; soTien: number } | null;

/**
 * **E8** — phí hãng báo (`shippingFee`) khác phí tạm tính (`estimatedShippingFee`). Chỉ so khi **cả hai** có; không
 * sửa số của hãng. Sai số dấu phẩy động (`double`) cắt ở 3 chữ số để `1000.0000001` không thành "chênh".
 */
export function chenhLechPhi(thucTe: number | null | undefined, tamTinh: number | null | undefined): ChenhLechPhi {
  if (thucTe === null || thucTe === undefined || tamTinh === null || tamTinh === undefined) return null;
  const chenh = Math.round((thucTe - tamTinh) * 1000) / 1000;
  if (chenh === 0) return null;
  return { huong: chenh > 0 ? "cao" : "thap", soTien: Math.abs(chenh) };
}

// ── Lỗi `eCommerce:Shipping:0101…0113` (D-524: server NÉM mã + WithData, FE map thông điệp) ──────────

const MA_LOI_VAN_DON = new Set([
  "0101", "0102", "0103", "0104", "0105", "0106", "0107", "0108", "0109", "0110", "0111", "0112", "0113",
]);

/** `eCommerce:Shipping:0103` → `S0103` (khoá `common.shipping.errors.*`); mã lạ/`null` → `null`. */
export function khoaLoiVanDon(code: string | null | undefined): string | null {
  const m = code ? /^eCommerce:Shipping:(\d{4})$/.exec(code) : null;
  return m && MA_LOI_VAN_DON.has(m[1]) ? `S${m[1]}` : null;
}

export type DuLieuLoi = Record<string, string>;

export type KetQuaVanDon =
  | { kieu: "ok"; vanDon: ShipmentDto }
  | {
      kieu: "loi";
      maLoi: string | null;
      status: number | null;
      thongDiep: string;
      duLieu: DuLieuLoi;
      /** Header `X-Correlation-Id` của phản hồi (qua BFF) — `D-531` Q28; `null` nếu không có. */
      correlationId: string | null;
    };

/** `error.data` của ABP (`WithData`) → bản đồ chuỗi để nội suy `{reason}`, `{provider}`, `{n}`, `{from}`, `{to}`. */
export function docDuLieu(body: unknown): DuLieuLoi {
  const data = (body as { error?: { data?: unknown } } | null)?.error?.data;
  const kq: DuLieuLoi = {};
  if (data && typeof data === "object") {
    for (const [k, v] of Object.entries(data as Record<string, unknown>)) {
      if (typeof v === "string" || typeof v === "number") kq[k] = String(v);
    }
  }
  return kq;
}

async function goiGhi(url: string, body: unknown, fetchFn: typeof fetch): Promise<KetQuaVanDon> {
  try {
    const res = await fetchFn(url, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(body),
    });

    if (res.ok) {
      return { kieu: "ok", vanDon: (await res.json()) as ShipmentDto };
    }

    const raw = (await res.json().catch(() => null)) as {
      error?: { code?: string | null; message?: string | null } | null;
    } | null;
    return {
      kieu: "loi",
      maLoi: raw?.error?.code ?? null,
      status: res.status,
      thongDiep: raw?.error?.message ?? "",
      duLieu: docDuLieu(raw),
      correlationId: docCorrelationId(res.headers),
    };
  } catch {
    return { kieu: "loi", maLoi: null, status: null, thongDiep: "", duLieu: {}, correlationId: null };
  }
}

/** `POST /api/v1/shipping/orders/{orderId}/shipments` — quyền `Shipments.Create`; có thể chờ tới p99 ~12 s. */
export function guiTaoVanDon(orderId: string, note: string | null = null, fetchFn: typeof fetch = fetch) {
  return goiGhi(
    `${DUONG_DAN_PROXY_VAN_DON}/orders/${encodeURIComponent(orderId)}/shipments`,
    { note },
    fetchFn,
  );
}

/** `POST /api/v1/shipping/shipments/{id}/cancel` — quyền `Shipments.Cancel`; `reason` **bắt buộc** (đã cắt khoảng trắng). */
export function guiHuyVanDon(shipmentId: string, reason: string, fetchFn: typeof fetch = fetch) {
  return goiGhi(
    `${DUONG_DAN_PROXY_VAN_DON}/shipments/${encodeURIComponent(shipmentId)}/cancel`,
    { reason: reason.trim() },
    fetchFn,
  );
}
