/**
 * Hợp đồng dữ liệu + hàm thuần của hai màn `ADDR-003` (SRS §10.1 "Xác nhận địa chỉ", §10.3 "Nạp file ánh xạ").
 *
 * Type lấy từ `schema.d.ts` sinh tự động (`D-33`, `D-482`). Tệp này an toàn cho client: không import `lib/api`
 * (server-only).
 */
import type { components } from "@ecommerce/api-client/schema";

import { docLoiApi } from "./api-error";

type Schemas = components["schemas"];

export type AddressReviewDto = Schemas["eCommerce.Address.AddressReviewDto"];
export type AddressCandidateDto = Schemas["eCommerce.Address.AddressCandidateDto"];
export type ReviewWardDto = Schemas["eCommerce.Address.ReviewWardDto"];
export type ConfirmAddressReviewDto = Schemas["eCommerce.Address.ConfirmAddressReviewDto"];
export type RejectAddressReviewDto = Schemas["eCommerce.Address.RejectAddressReviewDto"];
export type ImportUnitMappingsDto = Schemas["eCommerce.Address.ImportUnitMappingsDto"];
export type UnitMappingImportDto = Schemas["eCommerce.Address.UnitMappingImportDto"];
export type AddressMappingDto = Schemas["eCommerce.Address.AddressMappingDto"];

/** `eCommerceConsts.Permissions.Addresses` (`GroupName` = "eCommerce"). */
export const QUYEN_DIA_CHI = {
  review: "eCommerce.Addresses.Normalization.Review",
  unitMappingImport: "eCommerce.Addresses.UnitMapping.Import",
  mappingView: "eCommerce.Addresses.Mapping.View",
} as const;

export const DUONG_DAN_API = "/api/v1/address-normalization";
/** Qua BFF — token chỉ ở server (`D-12`). */
export const DUONG_DAN_PROXY = "/api/proxy/v1/address-normalization";
export const CO_TRANG = 50;

export const TRANG_THAI_REVIEW = ["Pending", "Confirmed", "Rejected", "Expired"] as const;
export const LY_DO_REVIEW = [
  "NoMapping",
  "MultipleCandidates",
  "PartialMapping",
  "NameOnlyInput",
  "TargetClosed",
  "MappingSuperseded",
] as const;
export const LOAI_ANH_XA = ["Exact", "Partial", "RenamedOnly", "Withdrawn"] as const;
export const KET_CUC_LO = ["Applied", "RejectedInvalidFile", "RejectedHashConflict"] as const;

/** Mã lỗi mà review đang mở không còn dùng được ⇒ báo và tải lại hàng đợi. */
export const MA_TAI_LAI: readonly string[] = [
  "eCommerce:Address:0308",
  "eCommerce:Address:0103",
  "eCommerce:Address:0312",
];
export const MA_THIEU_SO_NHA = "eCommerce:Address:0105";
const MA_CO_THONG_DIEP = ["0006", "0103", "0105", "0308", "0309", "0311", "0312"];

/** Khoá i18n (trong `errors.*`) của một mã lỗi đã biết; `null` ⇒ hiện nguyên thông điệp server. */
export function khoaLoi(code: string | null | undefined): string | null {
  const duoi = code?.startsWith("eCommerce:Address:") ? code.slice("eCommerce:Address:".length) : "";
  return MA_CO_THONG_DIEP.includes(duoi) ? `errors.c${duoi}` : null;
}

// ── Trang dữ liệu phía server ────────────────────────────────────────────────────────────────────────

export type Trang<T> = { items: T[]; total: number; page: number; pageSize: number };

export type KetQuaTrang<T> =
  | { loai: "ok"; trang: Trang<T> }
  | { loai: "tuChoi" }
  | { loai: "loi"; chiTiet: string | null };

/**
 * Đọc một `ApiPage<T>`. Phản hồi thiếu (`null`/không có `items`) là **lỗi**, `items` rỗng là **empty**
 * (`D-372`); `403` là không có quyền (server kiểm, không đoán).
 */
export async function taiTrang<T>(doc: () => Promise<unknown>): Promise<KetQuaTrang<T>> {
  try {
    const raw = (await doc()) as Partial<Trang<T>> | null;

    if (!raw || !Array.isArray(raw.items)) {
      return { loai: "loi", chiTiet: null };
    }

    return {
      loai: "ok",
      trang: { items: raw.items, total: raw.total ?? 0, page: raw.page ?? 1, pageSize: raw.pageSize ?? CO_TRANG },
    };
  } catch (e) {
    const loi = (e ?? {}) as { status?: number; code?: string | null; message?: string };
    if (loi.status === 403) return { loai: "tuChoi" };
    return { loai: "loi", chiTiet: loi.status ? `${loi.status} · ${loi.code ?? loi.message ?? ""}` : null };
  }
}

// ── Gọi API phía client (qua BFF) ────────────────────────────────────────────────────────────────────

export type KetQuaGoi<T> =
  | { ok: true; data: T }
  | { ok: false; mang: true }
  | { ok: false; mang: false; code: string | null; message: string };

/** Gọi `/api/proxy/v1/address-normalization/<duongDan>`; `body` có ⇒ `POST` JSON. Không ném. */
export async function goiDiaChi<T>(duongDan: string, body?: unknown): Promise<KetQuaGoi<T>> {
  try {
    const res = await fetch(
      `${DUONG_DAN_PROXY}/${duongDan}`,
      body === undefined
        ? undefined
        : { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) },
    );

    if (!res.ok) {
      const loi = docLoiApi(await res.json().catch(() => null), res.status);
      return { ok: false, mang: false, code: loi.code, message: loi.message };
    }

    return { ok: true, data: (await res.json()) as T };
  } catch {
    return { ok: false, mang: true };
  }
}

// ── Hàng đợi xác nhận ───────────────────────────────────────────────────────────────────────────────

export type BoLocReview = {
  status: string;
  reasonCode: string;
  tuNgayUtc: string | null;
  denNgayUtc: string | null;
  sourceEntityType: string;
  page: number;
};

export function queryHangDoi(loc: BoLocReview): string {
  const q = new URLSearchParams();
  q.set("status", loc.status || "Pending");
  if (loc.reasonCode) q.set("reasonCode", loc.reasonCode);
  if (loc.tuNgayUtc) q.set("tuNgayUtc", loc.tuNgayUtc);
  if (loc.denNgayUtc) q.set("denNgayUtc", loc.denNgayUtc);
  if (loc.sourceEntityType) q.set("sourceEntityType", loc.sourceEntityType);
  q.set("page", String(loc.page));
  q.set("pageSize", String(CO_TRANG));
  return q.toString();
}

/** Ba nhãn chuỗi tự do của cột "địa chỉ gốc" (`D-453`, `D-105`). */
export function chuoiTuDo(review: AddressReviewDto): "co" | "daXoa" | "khongCo" {
  if (review.trangThaiChuoiTuDo === "CoChuoi") return "co";
  if (review.trangThaiChuoiTuDo === "DaXoa") return "daXoa";
  return "khongCo";
}

/** `"Tên (mã)"`; thiếu cả hai ⇒ `null`. */
export function tenVaMa(ten: string | null | undefined, ma: string | null | undefined): string | null {
  if (ten && ma) return `${ten} (${ma})`;
  return ten || ma || null;
}

/** Địa chỉ gốc một dòng cho bảng: xã, huyện, tỉnh. */
export function diaChiGocTomTat(review: AddressReviewDto): string {
  const s = review.inputSnapshot;
  const phan = [
    s?.legacyWardName || s?.legacyWardCode,
    s?.legacyDistrictName || s?.legacyDistrictCode,
    s?.legacyProvinceName || s?.legacyProvinceCode,
  ].filter(Boolean);
  return phan.join(", ");
}

/** Ứng viên cấp tỉnh (`level = 1`, `wardCode` null) ⇒ CSKH tự chọn xã (`D-458`, `D-462`). */
export function laCapTinh(ungVien: AddressCandidateDto): boolean {
  return ungVien.level === 1 || !ungVien.wardCode;
}

export function khoaUngVien(ungVien: AddressCandidateDto): string {
  return `${ungVien.provinceCode ?? ""}|${ungVien.wardCode ?? ""}`;
}

export function coAnhXaMotPhan(ds: AddressCandidateDto[]): boolean {
  return ds.some((u) => u.mappingKind === "Partial");
}

/** Ô "Số nhà, đường" chỉ hiện khi địa chỉ nguồn còn thô (`D-469`, `D-483`). */
export function hienOSoNha(review: AddressReviewDto): boolean {
  return review.trangThaiDiaChiNguon === "ChuaChuanHoa";
}

export function thieuSoNha(review: AddressReviewDto, soNha: string): boolean {
  return hienOSoNha(review) && review.canNhapSoNhaDuong === true && soNha.trim() === "";
}

export type LuaChonXacNhan = {
  ungVien: AddressCandidateDto | null;
  /** Xã CSKH chọn dưới ứng viên cấp tỉnh. */
  xaDaChon: string | null;
  soNha: string;
};

export function maXaDich(chon: LuaChonXacNhan): string {
  if (!chon.ungVien) return "";
  return (laCapTinh(chon.ungVien) ? chon.xaDaChon : chon.ungVien.wardCode) ?? "";
}

export function xacNhanDuoc(review: AddressReviewDto, chon: LuaChonXacNhan): boolean {
  return review.status === "Pending" && maXaDich(chon) !== "" && !thieuSoNha(review, chon.soNha);
}

/** `chosenProvinceCode` chỉ gửi cho ứng viên cấp tỉnh; `streetLine` chỉ gửi khi ô hiện và khác rỗng. */
export function thanXacNhan(review: AddressReviewDto, chon: LuaChonXacNhan): ConfirmAddressReviewDto {
  const than: ConfirmAddressReviewDto = {
    reviewLedgerId: review.reviewLedgerId,
    chosenWardCode: maXaDich(chon),
  };
  if (chon.ungVien && laCapTinh(chon.ungVien)) than.chosenProvinceCode = chon.ungVien.provinceCode;
  const soNha = chon.soNha.trim();
  if (hienOSoNha(review) && soNha) than.streetLine = soNha;
  return than;
}

// ── Nạp file ánh xạ ─────────────────────────────────────────────────────────────────────────────────

export const DO_DAI_TEN_NGUON = 128;
export const DO_DAI_CAN_CU = 512;

export type BieuMauNap = {
  sourceName: string;
  legalBasis: string;
  effectiveFrom: string;
  tep: { name: string; size: number } | null;
};

export type LoiBieuMauNap = Partial<
  Record<"sourceName" | "legalBasis" | "effectiveFrom" | "file", "required" | "tooLong">
>;

export function kiemBieuMauNap(mau: BieuMauNap): LoiBieuMauNap {
  const loi: LoiBieuMauNap = {};
  const nguon = mau.sourceName.trim();
  const canCu = mau.legalBasis.trim();

  if (!nguon) loi.sourceName = "required";
  else if (nguon.length > DO_DAI_TEN_NGUON) loi.sourceName = "tooLong";

  if (!canCu) loi.legalBasis = "required";
  else if (canCu.length > DO_DAI_CAN_CU) loi.legalBasis = "tooLong";

  if (!/^\d{4}-\d{2}-\d{2}$/.test(mau.effectiveFrom)) loi.effectiveFrom = "required";
  if (!mau.tep || mau.tep.size === 0) loi.file = "required";

  return loi;
}

/** SHA-256 (hex thường) của đúng các byte tệp gửi lên — server đối chiếu `FileSha256`. */
export async function sha256Hex(noiDung: ArrayBuffer): Promise<string> {
  const bam = await crypto.subtle.digest("SHA-256", noiDung);
  return Array.from(new Uint8Array(bam), (b) => b.toString(16).padStart(2, "0")).join("");
}

export function base64Cua(noiDung: ArrayBuffer): string {
  const bytes = new Uint8Array(noiDung);
  const KHOI = 0x8000;
  let chuoi = "";
  for (let i = 0; i < bytes.length; i += KHOI) {
    chuoi += String.fromCharCode(...bytes.subarray(i, i + KHOI));
  }
  return btoa(chuoi);
}
