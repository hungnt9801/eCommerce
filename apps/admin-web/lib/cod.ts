/**
 * **COD thu hộ / đổi COD + lệch tiền** — `SHP-003` §10, §3.2, §6.2 (`docs/features/shipping/shp-003-cod-thu-ho-doi-cod.md`).
 *
 * 📌 Tệp thuần (không import `next-auth`/`@/lib/api`) ⇒ dùng được ở client component. Mọi lời gọi GHI đi qua BFF
 * (token chỉ ở server). 🔒 OTP chỉ đi trong body của `verify`: không log, không lưu, không đưa vào URL.
 */
import type { components } from "@ecommerce/api-client/schema";
import { money } from "@ecommerce/ui/lib/format";

import { docCorrelationId } from "./correlation";
import { DUONG_DAN_PROXY_VAN_DON, docDuLieu, type DuLieuLoi, type ShipmentDto } from "./shipping";

type Schemas = components["schemas"];

export type CodDto = Schemas["eCommerce.ShippingHub.Shipments.ShipmentCodDto"];
export type CodAdjustmentDto = Schemas["eCommerce.ShippingHub.Shipments.CodAdjustmentDto"];
export type CodAdjustmentStatus = Schemas["eCommerce.ShippingHub.Shipments.CodAdjustmentStatus"];
export type CodRecordStatus = Schemas["eCommerce.ShippingHub.Shipments.ShipmentCodRecordStatus"];
export type CodReconcileResultDto = Schemas["eCommerce.ShippingHub.Shipments.CodReconcileResultDto"];
export type CodRequestInput = Schemas["eCommerce.ShippingHub.Shipments.RequestCodAdjustmentDto"];
export type DiscrepancyDto = Schemas["eCommerce.ShippingHub.Shipments.DiscrepancyDto"];
export type DiscrepancyKind = Schemas["eCommerce.ShippingHub.Shipments.ShipmentDiscrepancyKind"];

export const QUYEN_COD = {
  view: "eCommerce.Shipping.Cod.View",
  adjust: "eCommerce.Shipping.Cod.Adjust",
  approve: "eCommerce.Shipping.Cod.Approve",
  reconcile: "eCommerce.Shipping.Cod.Reconcile",
  closeUnknown: "eCommerce.Shipping.Cod.CloseUnknown",
  discrepancyView: "eCommerce.Shipping.Discrepancies.View",
  discrepancyResolve: "eCommerce.Shipping.Discrepancies.Resolve",
} as const;

export type QuyenCod = { adjust: boolean; approve: boolean; reconcile: boolean; closeUnknown: boolean };

export function quyenCod(granted: ReadonlySet<string>): QuyenCod {
  return {
    adjust: granted.has(QUYEN_COD.adjust),
    approve: granted.has(QUYEN_COD.approve),
    reconcile: granted.has(QUYEN_COD.reconcile),
    closeUnknown: granted.has(QUYEN_COD.closeUnknown),
  };
}

// ── Trạng thái yêu cầu đổi (`CodAdjustmentStatus`, §3.1) ─────────────────────────────────────────────
export const TT = {
  requested: 0,
  pendingApproval: 1,
  otpSent: 2,
  otpFailed: 3,
  otpExpired: 4,
  confirmed: 5,
  unknown: 6,
  failed: 7,
  rejected: 8,
} as const satisfies Record<string, CodAdjustmentStatus>;

type Tone = "neutral" | "success" | "warning" | "danger" | "info" | "primary";

/** §10: `OtpFailed`/`Unknown` **khác màu** với lỗi (`danger`) — người dùng hiểu không phải lỗi hệ thống. */
export const TONE_COD: Record<CodAdjustmentStatus, Tone> = {
  0: "primary",
  1: "primary",
  2: "primary",
  3: "warning",
  4: "neutral",
  5: "success",
  6: "info",
  7: "danger",
  8: "neutral",
};

/** `ShipmentCodRecordStatus`: Pending · Collected · Remitted · Reconciled · Cancelled (§3.3). */
export const TONE_SO_COD: Record<CodRecordStatus, Tone> = {
  0: "neutral",
  1: "info",
  2: "info",
  3: "success",
  4: "neutral",
};

export type HanhDongCod = "otp" | "duyet" | "dong";

/** Hành động được phép hiện trên yêu cầu đang mở (ẩn nút ≠ kiểm quyền — server vẫn kiểm). */
export function hanhDongCod(status: CodAdjustmentStatus | undefined, quyen: QuyenCod): HanhDongCod | null {
  if (status === TT.pendingApproval) return quyen.approve ? "duyet" : null;
  if (status === TT.otpSent || status === TT.otpFailed) return quyen.adjust ? "otp" : null;
  if (status === TT.unknown) return quyen.closeUnknown ? "dong" : null;
  return null;
}

// ── Tiền ─────────────────────────────────────────────────────────────────────────────────────────────
/** `vi-VN`, VND 0 chữ số thập phân; thiếu số ⇒ `dash`. Chỉ định dạng, không tính. */
export function tienCod(so: number | null | undefined, donVi: string | null | undefined, dash: string): string {
  if (so === null || so === undefined) return dash;
  return `${money(so)}${donVi ? ` ${donVi}` : ""}`;
}

/** Chênh lệch chỉ để **hiển thị** (server tự so tiền). Tính trên số nguyên đồng (`BigInt`); số lẻ ⇒ `null`. */
export function chenhLechCod(
  cu: number | undefined,
  moi: number | undefined,
): { huong: "tang" | "giam" | "khong"; soTien: string } | null {
  if (!Number.isSafeInteger(cu) || !Number.isSafeInteger(moi)) return null;
  const chenh = BigInt(moi as number) - BigInt(cu as number);
  const huong = chenh > BigInt(0) ? "tang" : chenh < BigInt(0) ? "giam" : "khong";
  return { huong, soTien: money(Number(chenh < BigInt(0) ? -chenh : chenh)) };
}

// ── OTP + lý do ──────────────────────────────────────────────────────────────────────────────────────
/** Đồng hồ đếm ngược tới `otpExpiresAtUtc` (`mm:ss`). Đồng hồ máy chỉ để gợi ý — server quyết hết hạn. */
export function demNguocOtp(hetHanUtc: string | null | undefined, bayGio: number): { conLai: string; hetHan: boolean } | null {
  const moc = hetHanUtc ? Date.parse(hetHanUtc) : Number.NaN;
  if (Number.isNaN(moc)) return null;
  const giay = Math.max(0, Math.floor((moc - bayGio) / 1000));
  const conLai = `${String(Math.floor(giay / 60)).padStart(2, "0")}:${String(giay % 60).padStart(2, "0")}`;
  return { conLai, hetHan: giay === 0 };
}

export const OTP_HOP_LE = /^\d{6}$/;
export const LY_DO_TOI_THIEU = 10;
export const LY_DO_TOI_DA = 512;

/** `0312`: lý do sau khi cắt khoảng trắng phải ≥ 10 ký tự (server kiểm lại, kể cả bản đã che). */
export function lyDoHopLe(lyDo: string): boolean {
  return lyDo.trim().length >= LY_DO_TOI_THIEU;
}

// ── Lỗi ──────────────────────────────────────────────────────────────────────────────────────────────
export const MA_CHUA_CAU_HINH = "eCommerce:Shipping:0101";
/** Lần sai OTP chạm trần ⇒ yêu cầu đã khoá, không cho gửi tiếp. */
export const MA_OTP_KHOA = "eCommerce:Shipping:0306";

const KHOA_LOI: Record<string, string> = {
  "eCommerce:Shipping:0101": "S0101",
  "eCommerce:Shipping:0111": "S0111",
  ...Object.fromEntries(
    Array.from({ length: 15 }, (_, i) => `03${String(i + 1).padStart(2, "0")}`).map((n) => [`eCommerce:Shipping:${n}`, `S${n}`]),
  ),
  "eCommerce:Messaging:0001": "M0001",
  "eCommerce:Messaging:0002": "M0002",
  "eCommerce:Lock:0001": "L0001",
};

/** Mã lỗi → khoá `common.cod.errors.*`; mã lạ ⇒ `null`. */
export function khoaLoiCod(code: string | null | undefined): string | null {
  return code ? (KHOA_LOI[code] ?? null) : null;
}

export type LoiCod = {
  kieu: "loi";
  maLoi: string | null;
  status: number | null;
  thongDiep: string;
  duLieu: DuLieuLoi;
  correlationId: string | null;
};
export type KetQuaCod<T> = { kieu: "ok"; data: T } | LoiCod;

async function goiGhi<T>(duongDan: string, body: unknown, fetchFn: typeof fetch): Promise<KetQuaCod<T>> {
  try {
    const res = await fetchFn(`${DUONG_DAN_PROXY_VAN_DON}${duongDan}`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
    if (res.ok) return { kieu: "ok", data: (await res.json()) as T };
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

const yeuCau = (id: string) => `/cod-adjustments/${encodeURIComponent(id)}`;
const vanDon = (id: string) => `/shipments/${encodeURIComponent(id)}`;

/** Bước 1. `requestKey` do form sinh MỘT lần khi mở và giữ nguyên khi bấm lại (`D-120`). */
export function guiDoiCod(shipmentId: string, input: CodRequestInput, fetchFn: typeof fetch = fetch) {
  return goiGhi<CodAdjustmentDto>(`${vanDon(shipmentId)}/cod-adjustments`, input, fetchFn);
}

export function guiOtp(adjustmentId: string, otp: string, fetchFn: typeof fetch = fetch) {
  return goiGhi<CodAdjustmentDto>(`${yeuCau(adjustmentId)}/verify`, { otp }, fetchFn);
}

export function guiDuyet(adjustmentId: string, fetchFn: typeof fetch = fetch) {
  return goiGhi<CodAdjustmentDto>(`${yeuCau(adjustmentId)}/approve`, undefined, fetchFn);
}

export function guiTuChoi(adjustmentId: string, lyDo: string, fetchFn: typeof fetch = fetch) {
  return goiGhi<CodAdjustmentDto>(`${yeuCau(adjustmentId)}/reject`, { reason: lyDo.trim() }, fetchFn);
}

export function guiDongUnknown(adjustmentId: string, lyDo: string, fetchFn: typeof fetch = fetch) {
  return goiGhi<CodAdjustmentDto>(`${yeuCau(adjustmentId)}/close-unknown`, { reason: lyDo.trim() }, fetchFn);
}

export function guiDoiSoatCod(shipmentId: string, fetchFn: typeof fetch = fetch) {
  return goiGhi<CodReconcileResultDto>(`${vanDon(shipmentId)}/cod-reconcile`, undefined, fetchFn);
}

/** `SHP-002`: đánh dấu dòng lệch đã xử lý — **không** đổi trạng thái yêu cầu hay số tiền. */
export function guiXuLyLech(discrepancyId: string, resolutionNote: string, fetchFn: typeof fetch = fetch) {
  return goiGhi<DiscrepancyDto>(
    `/discrepancies/${encodeURIComponent(discrepancyId)}/resolve`,
    { resolutionNote: resolutionNote.trim() },
    fetchFn,
  );
}

/** Các loại lệch thuộc tiền COD: `AmountMismatch` (3) · `CodAdjustNotApplied` (6) · `CodAdjustUnknown` (7). */
export const LOAI_LECH_COD = [3, 6, 7] as const satisfies readonly DiscrepancyKind[];
export const CO_TRANG_LECH = 20;

// ── Mã vận đơn + đơn của dòng lệch (`D-643` (2)) ─────────────────────────────────────────────────────
/** `DiscrepancyDto` chưa có mã vận đơn/đơn hàng ⇒ đọc `GET shipments/{id}`, tối đa chừng này vận đơn mỗi trang. */
export const TOI_DA_TRA_VAN_DON = 20;

export type VanDonTraCuu = Record<string, Pick<ShipmentDto, "providerTrackingCode" | "orderId">>;

/** `shipmentId` khác nhau của trang, giữ thứ tự xuất hiện, cắt ở `TOI_DA_TRA_VAN_DON`. */
export function idVanDonCanTra(items: readonly DiscrepancyDto[]): string[] {
  const ids = items.map((i) => i.shipmentId).filter((id): id is string => Boolean(id));
  return [...new Set(ids)].slice(0, TOI_DA_TRA_VAN_DON);
}

/** Đọc song song. Thiếu quyền ⇒ 0 lời gọi; vận đơn đọc lỗi ⇒ vắng trong kết quả (dòng dùng đường lùi). */
export async function traVanDon(
  items: readonly DiscrepancyDto[],
  coQuyenXem: boolean,
  doc: (shipmentId: string) => Promise<ShipmentDto>,
): Promise<VanDonTraCuu> {
  if (!coQuyenXem) return {};
  const ids = idVanDonCanTra(items);
  const kq = await Promise.allSettled(ids.map(async (id) => doc(id)));
  const bang: VanDonTraCuu = {};
  kq.forEach((r, i) => {
    if (r.status === "fulfilled") bang[ids[i]!] = r.value;
  });
  return bang;
}

/** Chữ + liên kết đơn của một dòng lệch; không tra được ⇒ 8 ký tự đầu của `shipmentId`, không liên kết. */
export function nhanVanDon(
  shipmentId: string | undefined,
  bang: VanDonTraCuu,
  business: string,
  dash: string,
): { text: string; href: string | null } {
  const v = shipmentId ? bang[shipmentId] : undefined;
  return {
    text: v?.providerTrackingCode || shipmentId?.slice(0, 8) || dash,
    href: v?.orderId ? `/${business}/order/manage/${encodeURIComponent(v.orderId)}` : null,
  };
}
