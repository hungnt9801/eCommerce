import { Badge, type BadgeProps } from "@ecommerce/ui/primitives/Badge";

import { fulfillmentLabel, toneOf, type BadgeTone } from "@/lib/order";

/**
 * Bảng ánh xạ tone nghiệp vụ → tone của `Badge` primitive (BR-09).
 * `TONE_STYLE` hex cũ đã bỏ: màu do token `--<tone>-soft`/`-on-soft` của `Badge` lo.
 */
const BADGE_TONE: Record<BadgeTone, NonNullable<BadgeProps["tone"]>> = {
  success: "success",
  warn: "warning",
  danger: "danger",
  info: "info",
  muted: "neutral",
};

/**
 * **Một nhãn trạng thái** (đúng Nhanh): `statusLabel` do **server** suy từ 4 trục (`03 §3.5`) — UI **không**
 * tự ghép nhãn từ enum (hai bản ghép là mầm lệch: badge nói "Thành công" trong khi tab "Đang hoàn" đếm nó).
 * 📌 Màu suy từ **số trạng thái** (không từ chuỗi nhãn) — đổi câu chữ không làm badge đổi màu.
 * 🔒 `UI-49`/`U49-2` (`09-chuyen-dot-2.md` §3.4, BR-09): chỉ đổi lớp trình bày sang `Badge`; giữ props
 *    `{label,status,isCancelled}` và nhãn server.
 */
export function OrderStatusBadge({
  label,
  status,
  isCancelled,
}: {
  label: string;
  status: number | null | undefined;
  isCancelled: boolean;
}) {
  return (
    <Badge tone={BADGE_TONE[toneOf(status, isCancelled)]} size="sm">
      {label || fulfillmentLabel(status)}
    </Badge>
  );
}

export default OrderStatusBadge;
