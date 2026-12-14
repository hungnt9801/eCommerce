/**
 * `SHP-002` / `D-537` — phần **thuần** (không I/O) của khối "nguồn trạng thái" + timeline sự kiện vận đơn trên panel
 * `OrderShipmentPanel`. Tách ra để test được và để panel chỉ còn việc dựng.
 *
 * Số enum khớp `ShipmentStatusSource` / `ShipmentEventStatus` (enum lưu DB — chỉ thêm ở cuối, D-17); giá trị lạ/thiếu
 * ⇒ khoá `unknown` (nhãn trung lập), **không** ném lỗi.
 */
import type { ShipmentEventDto } from "./shipping";

export type KhoaNguonTrangThai = "webhook" | "reconciliation" | "manual" | "pull" | "command" | "unknown";

const NGUON: Record<number, Exclude<KhoaNguonTrangThai, "unknown">> = {
  0: "webhook",
  1: "reconciliation",
  2: "manual",
  3: "pull",
  4: "command",
};

/** `ShipmentDto.statusSource` → khoá i18n `shipping.source.<khoa>`. */
export function khoaNguonTrangThai(nguon: number | null | undefined): KhoaNguonTrangThai {
  if (nguon === null || nguon === undefined) return "unknown";
  return NGUON[nguon] ?? "unknown";
}

export type KhoaSuKien =
  | "received"
  | "applied"
  | "duplicate"
  | "ignoredStale"
  | "rejected"
  | "unmatched"
  | "pendingConfirmation"
  | "unknown";

const SU_KIEN: Record<number, Exclude<KhoaSuKien, "unknown">> = {
  0: "received",
  1: "applied",
  2: "duplicate",
  3: "ignoredStale",
  4: "rejected",
  5: "unmatched",
  6: "pendingConfirmation",
};

export type ToneSuKien = "info" | "success" | "warning" | "danger";

/** `ShipmentEventDto.status` → khoá i18n `shipping.events.kind.<khoa>`. */
export function khoaSuKien(status: number | null | undefined): KhoaSuKien {
  if (status === null || status === undefined) return "unknown";
  return SU_KIEN[status] ?? "unknown";
}

/**
 * Màu theo trạng thái xử lý (nghĩa nằm ở **chữ**, không chỉ màu). `pendingConfirmation` (cảnh báo/vàng — "chờ đối soát
 * xác nhận") và `ignoredStale` (thông tin/xanh dương — "tin cũ, bỏ qua", KHÔNG phải lỗi) **khác** nhau (D-537).
 */
export function toneSuKien(khoa: KhoaSuKien): ToneSuKien {
  switch (khoa) {
    case "applied":
      return "success";
    case "pendingConfirmation":
    case "unmatched":
      return "warning";
    case "rejected":
      return "danger";
    default:
      return "info";
  }
}

/** Mốc hiển thị = giờ hãng báo nếu có, ngược lại giờ ta nhận (khớp thứ tự sắp của server). */
export function mocSuKien(e: Pick<ShipmentEventDto, "providerOccurredAtUtc" | "receivedAtUtc">): string {
  return e.providerOccurredAtUtc ?? e.receivedAtUtc ?? "";
}

/** Mới nhất trước (như "Lịch sử gọi hãng"); mốc thiếu/không đọc được dồn xuống cuối, ổn định theo thứ tự gốc. */
export function sapXepSuKienMoiNhatTruoc<T extends Pick<ShipmentEventDto, "providerOccurredAtUtc" | "receivedAtUtc">>(
  items: readonly T[],
): T[] {
  const ms = (e: T) => {
    const t = Date.parse(mocSuKien(e));
    return Number.isNaN(t) ? Number.NEGATIVE_INFINITY : t;
  };
  return items
    .map((e, i) => ({ e, i, t: ms(e) }))
    .sort((a, b) => (a.t === b.t ? a.i - b.i : b.t - a.t))
    .map((x) => x.e);
}
