"use client";

import { useState, type ReactNode } from "react";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Badge } from "@ecommerce/ui/primitives/Badge";
import { DataTable, type DataTableColumn, type DataTableLabels } from "@ecommerce/ui/patterns/DataTable";
import { IconButton } from "@ecommerce/ui/primitives/IconButton";
import { Timeline, type TimelineItem, type TimelineLabels, type TimelineTone } from "@ecommerce/ui/patterns/Timeline";

import { docLoiApi } from "@/lib/api-error";
import {
  type NotificationQueueEventDto,
  type NotificationQueueItemDto,
  dinhDangNgayGio,
  laLoiCauHinh,
  moTaLoiThongBao,
  nhanKenh,
  nhanLoaiSuKien,
  nhanTrangThaiHangDoi,
} from "@/lib/notification";

function statusTone(status: number | undefined): "success" | "danger" | "warning" | "neutral" {
  if (status === 4) return "success";
  if (status === 7) return "danger";
  if (status === 6) return "warning";
  if (status === 5) return "neutral";
  return "neutral";
}

function eventTone(eventType: number | undefined): TimelineTone {
  if (eventType === 3) return "success";
  if (eventType === 5 || eventType === 6) return "danger";
  if (eventType === 12) return "warning";
  return "info";
}

/**
 * **BẢNG HÀNG ĐỢI + CHI TIẾT MỞ RỘNG** — `NOT-001` (SRS §10).
 *
 * 🚨 **CHE người nhận (`D-191`)**: chỉ hiển thị `recipientMasked` /
 * `renderedBodyMasked`; không ghép lại PII. Nội dung render qua `textContent`
 * (thẻ `<pre>`), **cấm** `dangerouslySetInnerHTML` (`D-199`).
 *
 * 🔒 Vá A-01: mở/đóng chi tiết bằng **nút có `aria-expanded`/`aria-controls`**,
 * không dùng `<tr onClick>`. `DataTable` không có dòng mở rộng nội tuyến nên
 * chi tiết hiển thị ở panel `footer` ngay dưới bảng (một dòng mở tại một thời
 * điểm); ghi `docDeviation` cho `U48-4`.
 */
export function QueueTable({
  items,
  error,
}: {
  items: NotificationQueueItemDto[];
  error: string | null;
}) {
  const t = useTranslations("common.notifications.queue");
  const tc = useTranslations("common.dataTable");
  const te = useTranslations("common.notifications.enums");
  const router = useRouter();

  const [moId, setMoId] = useState<string | null>(null);
  const [events, setEvents] = useState<Record<string, NotificationQueueEventDto[]>>({});
  const [dangTai, setDangTai] = useState<string | null>(null);
  const [loiTheoId, setLoiTheoId] = useState<Record<string, string>>({});

  async function moDong(item: NotificationQueueItemDto) {
    const id = item.id ?? "";
    if (!id) return;

    if (moId === id) {
      setMoId(null);
      return;
    }
    setMoId(id);

    if (events[id] || dangTai === id) return;

    setDangTai(id);
    setLoiTheoId((cu) => {
      if (!(id in cu)) return cu;
      const con = { ...cu };
      delete con[id];
      return con;
    });

    try {
      const res = await fetch(`/api/proxy/v1/notifications/queue/${encodeURIComponent(id)}/events`);
      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        setLoiTheoId((cu) => ({
          ...cu,
          [id]: moTaLoiThongBao(failure.code) ?? failure.code ?? failure.message,
        }));
        return;
      }
      const ds = (await res.json()) as NotificationQueueEventDto[];
      const sapXep = [...(ds ?? [])].sort((a, b) =>
        (a.occurredAtUtc ?? "").localeCompare(b.occurredAtUtc ?? ""),
      );
      setEvents((cu) => ({ ...cu, [id]: sapXep }));
    } catch {
      setLoiTheoId((cu) => ({ ...cu, [id]: t("details.network") }));
    } finally {
      setDangTai(null);
    }
  }

  const dataTableLabels: DataTableLabels = {
    caption: t("table.caption"),
    loading: tc("loading"),
    empty: t("table.empty"),
    emptyFiltered: t("table.emptyFiltered"),
    error: t("table.error"),
    retry: tc("retry"),
    selectRow: (rowName) => tc("selectRow", { rowName }),
    selectAllPage: tc("selectAllPage"),
    selectAllMatching: (count) => tc("selectAllMatching", { count: String(count) }),
    clearSelection: tc("clearSelection"),
    sortAsc: (column) => tc("sortAsc", { column }),
    sortDesc: (column) => tc("sortDesc", { column }),
    sortNone: (column) => tc("sortNone", { column }),
    groupCount: (count) => tc("groupCount", { count: String(count) }),
    totalRow: tc("totalRow"),
    clearFilters: tc("clearFilters"),
  };

  const timelineLabels: TimelineLabels = {
    empty: t("timeline.empty"),
    loadMore: t("timeline.loadMore"),
    retry: t("timeline.retry"),
    error: t("timeline.error"),
    loading: t("timeline.loading"),
    tone: (tone) => t(`timeline.tone.${tone}`),
  };

  const columns: DataTableColumn<NotificationQueueItemDto>[] = [
    {
      key: "expand",
      header: t("table.columns.expand"),
      width: 40,
      hideable: false,
      cell: (row) => {
        const id = row.id ?? "";
        const dangMo = moId === id;
        return (
          <IconButton
            aria-label={t("expandRow", { id })}
            aria-expanded={dangMo}
            aria-controls={`queue-detail-${id}`}
            variant="ghost"
            size="sm"
            onClick={() => void moDong(row)}
          >
            <span aria-hidden="true">{dangMo ? "▾" : "▸"}</span>
          </IconButton>
        );
      },
    },
    {
      key: "recipient",
      header: t("table.columns.recipient"),
      width: 170,
      cell: (row) => <span className="font-mono text-[12px]">{row.recipientMasked || "—"}</span>,
    },
    {
      key: "channel",
      header: t("table.columns.channel"),
      width: 100,
      cell: (row) => nhanKenh(row.channelKind, te),
    },
    {
      key: "source",
      header: t("table.columns.source"),
      width: 150,
      cell: (row) =>
        row.sourceEventType || (
          <span style={{ color: "var(--text-muted-strong)" }}>
            {(row.templateId ?? "").slice(0, 8)}…
          </span>
        ),
    },
    {
      key: "status",
      header: t("table.columns.status"),
      width: 140,
      cell: (row) => (
        <Badge tone={statusTone(row.status)}>{nhanTrangThaiHangDoi(row.status, te)}</Badge>
      ),
    },
    {
      key: "scheduled",
      header: t("table.columns.scheduled"),
      width: 150,
      cell: (row) => <span className="tabular">{dinhDangNgayGio(row.scheduledAtUtc)}</span>,
    },
    {
      key: "attempts",
      header: t("table.columns.attempts"),
      width: 80,
      numeric: true,
      cell: (row) => row.attemptCount ?? 0,
    },
    {
      key: "lastError",
      header: t("table.columns.lastError"),
      width: 200,
      cell: (row) =>
        row.lastErrorCode ? (
          <span className="font-mono text-[11px]" style={{ color: "var(--danger-on-soft)" }}>
            {row.lastErrorCode}
          </span>
        ) : (
          <span style={{ color: "var(--text-muted-strong)" }}>—</span>
        ),
    },
  ];

  const moItem = moId ? items.find((item) => (item.id ?? "") === moId) ?? null : null;

  function chiTiet(item: NotificationQueueItemDto): ReactNode {
    const id = item.id ?? "";
    const ds = events[id];
    const loiMa = item.lastErrorCode ?? null;
    const coLoiCauHinh =
      (loiMa && laLoiCauHinh(loiMa)) ||
      (ds ?? []).some((event) => event.errorCode && laLoiCauHinh(event.errorCode));

    const timeline: TimelineItem[] = (ds ?? []).map((event) => ({
      id: event.id ?? `${id}-${event.occurredAtUtc}`,
      time: event.occurredAtUtc ?? "",
      title: nhanLoaiSuKien(event.eventType, te),
      tone: eventTone(event.eventType),
      description: (
        <span className="text-[11px]">
          {event.fromStatus != null || event.toStatus != null ? (
            <>
              {event.fromStatus != null ? nhanTrangThaiHangDoi(event.fromStatus, te) : "—"}{" "}
              → {event.toStatus != null ? nhanTrangThaiHangDoi(event.toStatus, te) : "—"}
            </>
          ) : null}
          {event.errorCode ? (
            <span className="font-mono" style={{ color: "var(--danger-on-soft)" }}>
              {" "}
              {event.errorCode}
            </span>
          ) : null}
          {event.reasonMasked ? <span> · {event.reasonMasked}</span> : null}
          {event.correlationId ? (
            <span className="font-mono" style={{ color: "var(--text-muted-strong)" }}>
              {" "}
              · corr {event.correlationId.slice(0, 12)}…
            </span>
          ) : null}
        </span>
      ),
    }));

    return (
      <div id={`queue-detail-${id}`} className="p-3 space-y-3 text-[12px]">
        {coLoiCauHinh ? (
          <Alert tone="warning">{moTaLoiThongBao("eCommerce:Notification:0012")}</Alert>
        ) : null}

        <div className="space-y-1">
          <div style={{ color: "var(--text-muted-strong)" }}>{t("details.renderedTitle")}</div>
          <div className="font-medium">{item.renderedSubject || t("details.noSubject")}</div>
          {/* 🚨 textContent, KHÔNG dangerouslySetInnerHTML (D-199) */}
          <pre
            className="ui-card"
            style={{ whiteSpace: "pre-wrap", wordBreak: "break-word", margin: 0 }}
          >
            {item.renderedBodyMasked || t("details.noBody")}
          </pre>
        </div>

        <div>
          <div className="font-semibold mb-1">{t("details.timelineReadonly")}</div>
          {loiTheoId[id] ? (
            <Alert tone="danger">{loiTheoId[id]}</Alert>
          ) : (
            <Timeline
              items={timeline}
              loading={dangTai === id}
              labels={timelineLabels}
            />
          )}
        </div>

        <div className="font-mono text-[10px]" style={{ color: "var(--text-muted-strong)" }}>
          {t("details.correlation", { id: item.correlationId || "—" })}
        </div>
      </div>
    );
  }

  return (
    <DataTable<NotificationQueueItemDto>
      rows={items}
      columns={columns}
      rowKey={(row) => row.id ?? ""}
      labels={dataTableLabels}
      loading={false}
      error={error ?? undefined}
      onRetry={() => router.refresh()}
      emptyVariant="empty"
      footer={moItem ? chiTiet(moItem) : null}
    />
  );
}
