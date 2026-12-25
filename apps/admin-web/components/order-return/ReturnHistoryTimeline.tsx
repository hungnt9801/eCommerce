"use client";

import { useTranslations } from "next-intl";
import { Timeline, type TimelineItem, type TimelineLabels } from "@ecommerce/ui/patterns/Timeline";

import {
  ACTOR_TYPES,
  HISTORY_AXIS,
  RETURN_AXIS_VALUES,
  enumLabel,
  type OrderReturnHistoryDto,
} from "@/lib/order-return";

/** Nhật ký chuyển trạng thái, server trả mới nhất trước. Không hiện `actorId`. */
export function ReturnHistoryTimeline({ history }: { history: OrderReturnHistoryDto[] }) {
  const t = useTranslations("common.orderReturns");
  const to = useTranslations("common.orders.detail");
  const tc = useTranslations("common");

  const items: TimelineItem[] = history.map((entry) => {
    const axis = HISTORY_AXIS[entry.axis ?? ""];
    const status = (value: string | null | undefined): string =>
      axis ? enumLabel(t, axis, RETURN_AXIS_VALUES[axis], value) : (value ?? tc("notAvailable"));

    return {
      id: entry.id ?? `${entry.occurredAtUtc}-${entry.axis}-${entry.versionAfter}`,
      time: entry.occurredAtUtc ?? "",
      title: (
        <>
          {axis ? t(`axis.${axis}`) : entry.axis}: {status(entry.fromStatus)} → <b>{status(entry.toStatus)}</b>
        </>
      ),
      actor: enumLabel(t, "actor", ACTOR_TYPES, entry.actorType),
      description: (
        <>
          {entry.reasonCode ? <code>{entry.reasonCode}</code> : null}
          {entry.reasonText ? ` · ${entry.reasonText}` : ""}
        </>
      ),
    };
  });

  const labels: TimelineLabels = {
    empty: t("detail.historyEmpty"),
    loadMore: to("timeline.loadMore"),
    retry: tc("retry"),
    error: to("timeline.error"),
    loading: tc("loading"),
    tone: (tone) => to(`timeline.tone.${tone}`),
  };

  return <Timeline items={items} labels={labels} />;
}
