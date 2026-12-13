/**
 * **Hãng vận chuyển + bảng giá ước tính** — `SHP-001` / `W20-3` lượt 2 (`docs/features/shipping/shp-001-…` §6.2, §10).
 *
 * 📌 Tệp thuần (không import `next-auth`/`@/lib/api`) ⇒ dùng được ở client component. Mọi lời gọi GHI đi qua BFF
 * `/api/proxy/v1/shipping/*` (token chỉ ở server — F2). 🚨 BR-015: `CarrierDto`/`UpsertCarrierDto` **không** có
 * token/secret — FE không có ô nhập token và không bịa trường ngoài hợp đồng.
 */
import type { components } from "@ecommerce/api-client/schema";

import { docLoiApi } from "./api-error";
import { docCorrelationId } from "./correlation";
import { docDuLieu, type DuLieuLoi, DUONG_DAN_PROXY_VAN_DON } from "./shipping";

type Schemas = components["schemas"];

export type CarrierDto = Schemas["eCommerce.ShippingHub.Shipments.CarrierDto"];
export type UpsertCarrierDto = Schemas["eCommerce.ShippingHub.Shipments.UpsertCarrierDto"];
export type CarrierAddressModel = Schemas["eCommerce.ShippingHub.Carriers.CarrierAddressModel"];
export type ShippingRateDto = Schemas["eCommerce.ShippingHub.Shipments.ShippingRateDto"];
export type ShippingRateSource = Schemas["eCommerce.ShippingHub.Carriers.ShippingRateSource"];
export type ImportShippingRatesDto = Schemas["eCommerce.ShippingHub.Shipments.ImportShippingRatesDto"];
export type ImportShippingRateRowDto = Schemas["eCommerce.ShippingHub.Shipments.ImportShippingRateRowDto"];
export type ImportShippingRatesResultDto = Schemas["eCommerce.ShippingHub.Shipments.ImportShippingRatesResultDto"];

/** `eCommerceConsts.Permissions.Shipping` (`GroupName` = "eCommerce") — SRS §9. */
export const QUYEN_HANG_VAN_CHUYEN = {
  carriersView: "eCommerce.Shipping.Carriers.View",
  carriersManage: "eCommerce.Shipping.Carriers.Manage",
  ratesView: "eCommerce.Shipping.Rates.View",
  ratesManage: "eCommerce.Shipping.Rates.Manage",
} as const;

export const MO_HINH_DIA_CHI = [0, 1, 2] as const satisfies readonly CarrierAddressModel[];
export const CO_TRANG_BANG_GIA = 50;
/** `ImportShippingRatesDto.ImportMaxRows` (server cũng chặn). */
export const TOI_DA_DONG_NHAP = 5000;

/** Khối cấu hình tra token/`ShopId` — theo quy ước SRS §6.4 (`ShippingHub:Providers:<hãng>`); DTO không trả `ConfigKey`. */
export function khoiCauHinhHang(providerCode: string | null | undefined): string {
  return `ShippingHub:Providers:${(providerCode ?? "").trim().toLowerCase()}`;
}

export type KetQuaCatalog<T> =
  | { kieu: "ok"; du: T }
  | {
      kieu: "loi";
      maLoi: string | null;
      status: number | null;
      thongDiep: string;
      duLieu: DuLieuLoi;
      /** Header `X-Correlation-Id` của phản hồi (qua BFF) — `D-531` Q28; `null` nếu không có. */
      correlationId: string | null;
    };

async function goiCatalog<T>(method: "PUT" | "POST", url: string, body: unknown, fetchFn: typeof fetch): Promise<KetQuaCatalog<T>> {
  try {
    const res = await fetchFn(url, { method, headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) });
    if (res.ok) return { kieu: "ok", du: (await res.json()) as T };

    const raw: unknown = await res.json().catch(() => null);
    const loi = docLoiApi(raw, res.status);
    return {
      kieu: "loi",
      maLoi: loi.code,
      status: res.status,
      thongDiep: loi.message,
      duLieu: docDuLieu(raw),
      correlationId: docCorrelationId(res.headers),
    };
  } catch {
    return { kieu: "loi", maLoi: null, status: null, thongDiep: "", duLieu: {}, correlationId: null };
  }
}

/** `PUT /api/v1/shipping/carriers` — quyền `Carriers.Manage`; chỉ đổi hãng ĐÃ có (hãng lạ ⇒ `0101`). */
export function guiCapNhatHang(dto: UpsertCarrierDto, fetchFn: typeof fetch = fetch) {
  return goiCatalog<CarrierDto>("PUT", `${DUONG_DAN_PROXY_VAN_DON}/carriers`, dto, fetchFn);
}

/** `POST /api/v1/shipping/rates/import` — quyền `Rates.Manage`; idempotent theo hash nội dung (server). */
export function guiNhapBangGia(dto: ImportShippingRatesDto, fetchFn: typeof fetch = fetch) {
  return goiCatalog<ImportShippingRatesResultDto>("POST", `${DUONG_DAN_PROXY_VAN_DON}/rates/import`, dto, fetchFn);
}

// ── Đọc tệp CSV nhập bảng giá ─────────────────────────────────────────────────────────────────────────

/** Cột CSV (tiêu đề dòng 1, không phân biệt hoa/thường) — trùng tên trường `ImportShippingRateRowDto`. */
export const COT_CSV_BANG_GIA = [
  "providerServiceId",
  "fromProvinceCode",
  "toProvinceCode",
  "weightFromGrams",
  "weightToGrams",
  "baseFee",
  "baseFeeCurrency",
  "extraFeePerKg",
  "effectiveFrom",
  "effectiveTo",
] as const;

export type LoiDongCsv = { dong: number; truong: string; loai: "required" | "invalid" };
export type KetQuaDocCsv = {
  rows: ImportShippingRateRowDto[];
  loi: LoiDongCsv[];
  /** Thiếu cột bắt buộc ở tiêu đề / vượt trần / rỗng ⇒ không nhập được. */
  loiTep: "emptyFile" | "missingHeader" | "tooManyRows" | null;
};

const NGAY = /^\d{4}-\d{2}-\d{2}$/;
const BAT_BUOC_TIEU_DE = ["providerServiceId", "fromProvinceCode", "baseFee", "baseFeeCurrency", "effectiveFrom"];

function soKhong(v: string, nguyen: boolean): number | null {
  if (!/^\d+(\.\d+)?$/.test(v)) return null;
  const n = Number(v);
  return nguyen && !Number.isInteger(n) ? null : n;
}

/**
 * Đọc CSV (dấu phẩy, số dạng `66000` hoặc `66000.5` — **không** dấu nghìn) thành `rows`. Lớp kiểm **client**: thiếu/sai
 * kiểu ⇒ báo theo dòng + trường; server kiểm lại (dịch vụ có thật, khung vô lý). Không tự làm tròn phí (F5).
 */
export function docCsvBangGia(text: string): KetQuaDocCsv {
  const noiDung = text.charCodeAt(0) === 0xfeff ? text.slice(1) : text; // bỏ BOM của Excel
  const dong = noiDung.split(/\r?\n/).filter((l) => l.trim() !== "");
  const kq: KetQuaDocCsv = { rows: [], loi: [], loiTep: null };
  if (dong.length === 0) return { ...kq, loiTep: "emptyFile" };

  const tieuDe = dong[0].split(",").map((c) => c.trim().toLowerCase());
  const viTri = new Map(COT_CSV_BANG_GIA.map((c) => [c, tieuDe.indexOf(c.toLowerCase())]));
  if (BAT_BUOC_TIEU_DE.some((c) => (viTri.get(c as (typeof COT_CSV_BANG_GIA)[number]) ?? -1) < 0)) {
    return { ...kq, loiTep: "missingHeader" };
  }
  if (dong.length - 1 > TOI_DA_DONG_NHAP) return { ...kq, loiTep: "tooManyRows" };

  dong.slice(1).forEach((raw, i) => {
    const o = raw.split(",").map((c) => c.trim());
    const lay = (c: (typeof COT_CSV_BANG_GIA)[number]) => {
      const idx = viTri.get(c) ?? -1;
      return idx < 0 ? "" : (o[idx] ?? "");
    };
    const so = i + 2;
    const loi = (truong: string, loai: LoiDongCsv["loai"]) => kq.loi.push({ dong: so, truong, loai });

    const svc = lay("providerServiceId");
    const tu = lay("fromProvinceCode");
    const den = lay("toProvinceCode");
    const cur = lay("baseFeeCurrency").toUpperCase();
    const wf = lay("weightFromGrams") === "" ? 0 : soKhong(lay("weightFromGrams"), true);
    const wt = lay("weightToGrams") === "" ? null : soKhong(lay("weightToGrams"), true);
    const phi = soKhong(lay("baseFee"), false);
    const them = lay("extraFeePerKg") === "" ? null : soKhong(lay("extraFeePerKg"), false);
    const hl = lay("effectiveFrom");
    const hlDen = lay("effectiveTo");

    const truocDo = kq.loi.length;
    if (!svc) loi("providerServiceId", "required");
    if (!tu) loi("fromProvinceCode", "required");
    if (!/^[A-Z]{3}$/.test(cur)) loi("baseFeeCurrency", cur ? "invalid" : "required");
    if (wf === null) loi("weightFromGrams", "invalid");
    if (lay("weightToGrams") !== "" && wt === null) loi("weightToGrams", "invalid");
    if (phi === null) loi("baseFee", lay("baseFee") ? "invalid" : "required");
    if (lay("extraFeePerKg") !== "" && them === null) loi("extraFeePerKg", "invalid");
    if (!NGAY.test(hl)) loi("effectiveFrom", hl ? "invalid" : "required");
    if (hlDen !== "" && !NGAY.test(hlDen)) loi("effectiveTo", "invalid");

    if (kq.loi.length === truocDo) {
      kq.rows.push({
        providerServiceId: svc,
        fromProvinceCode: tu,
        toProvinceCode: den || null,
        weightFromGrams: wf ?? 0,
        weightToGrams: wt,
        baseFee: phi ?? 0,
        baseFeeCurrency: cur,
        extraFeePerKg: them,
        effectiveFrom: hl,
        effectiveTo: hlDen || null,
      });
    }
  });

  return kq;
}
