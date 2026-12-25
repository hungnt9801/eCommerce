import { useTranslations } from "next-intl";
import { Badge } from "@ecommerce/ui/primitives/Badge";

import { RETURN_AXES, RETURN_AXIS_VALUES, enumLabel, returnTone, type ReturnAxis } from "@/lib/order-return";

/** Nhãn của **một** trục; không có "use client" nên dùng được cả ở server và client component. */
export function ReturnBadge({ axis, value }: { axis: ReturnAxis; value: string | null | undefined }) {
  const t = useTranslations("common.orderReturns");

  return (
    <Badge tone={returnTone(value)} size="sm" data-testid={`return-badge-${axis}`}>
      {enumLabel(t, axis, RETURN_AXIS_VALUES[axis], value)}
    </Badge>
  );
}

/** Ba nhãn **riêng**, mỗi nhãn kèm tên trục (ADR-02: hàng đã về mà tiền chưa hoàn là bình thường). */
export function ReturnStatusSummary(props: Partial<Record<ReturnAxis, string | null>>) {
  const t = useTranslations("common.orderReturns");

  return (
    <span className="flex flex-wrap items-center gap-2">
      {RETURN_AXES.map((axis) => (
        <span key={axis} className="flex items-center gap-1">
          <span className="text-[11px] font-normal" style={{ color: "var(--text-muted-strong)" }}>
            {t(`axis.${axis}`)}
          </span>
          <ReturnBadge axis={axis} value={props[axis]} />
        </span>
      ))}
    </span>
  );
}
