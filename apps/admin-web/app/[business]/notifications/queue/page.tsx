import { getTranslations } from "next-intl/server";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";

import { ApiError, apiGet } from "@/lib/api";
import { vnDateToUtcIso } from "@/lib/format";
import {
  type NotificationQueueItemDto,
  taoQueueQueryString,
  toPage,
} from "@/lib/notification";
import { QueueFilterForm } from "@/components/notifications/QueueFilterForm";
import { QueuePager } from "@/components/notifications/QueuePager";
import { QueueTable } from "@/components/notification/QueueTable";

/**
 * **HÀNG ĐỢI THÔNG BÁO** (`/{business}/notifications/queue`) — `NOT-001`.
 *
 * Lọc **server-side** (`Status`, `ChannelKind`, `TuNgayUtc`, `DenNgayUtc`),
 * cỡ trang **50** (`D-371` Q3). Che PII (`D-191`). Ba trạng thái: loading
 * (`loading.tsx`) · empty (hướng dẫn) · error (`Thử lại`).
 *
 * 🔒 D5/D6: tên tham số/URL/lời gọi API/`PageSize=50` giữ nguyên.
 */
const PAGE_SIZE = 50;

export default async function NotificationQueuePage({
  params,
  searchParams,
}: {
  params: Promise<{ business: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { business } = await params;
  const sp = await searchParams;
  const t = await getTranslations("common.notifications.queue");
  const tPage = await getTranslations("common.pageHeader");

  const mot = (k: string): string => (typeof sp[k] === "string" ? (sp[k] as string) : "");

  const status = mot("status");
  const channel = mot("channel");
  const from = mot("from");
  const to = mot("to");
  const page = Math.max(1, Number(mot("page") || 1) || 1);

  const loc = {
    status: status === "" ? null : Number(status),
    channelKind: channel === "" ? null : Number(channel),
    // Ngày người dùng chọn là **giờ VN** ⇒ đổi sang UTC trước khi gửi.
    tuNgayUtc: from ? vnDateToUtcIso(from) : null,
    denNgayUtc: to ? vnDateToUtcIso(to, true) : null,
    page,
    pageSize: PAGE_SIZE,
  };

  let trang = { items: [] as NotificationQueueItemDto[], total: 0, page, pageSize: PAGE_SIZE };
  let loi: string | null = null;

  try {
    const raw = await apiGet<{
      items?: NotificationQueueItemDto[] | null;
      total?: number;
      page?: number;
      pageSize?: number;
    }>(`/api/v1/notifications/queue?${taoQueueQueryString(loc)}`);
    trang = toPage(raw);
  } catch (e) {
    loi =
      e instanceof ApiError
        ? e.code
          ? `${e.status} · ${e.code}`
          : `${e.status} · ${e.message}`
        : "không gọi được API (mất mạng hoặc host chưa chạy?)";
  }

  const appliedCount = [status, channel, from, to].filter(Boolean).length;

  return (
    <div className="space-y-3" data-testid="notif-queue">
      <PageHeader
        title={t("title")}
        description={t("total", { total: trang.total })}
        labels={{ breadcrumb: tPage("breadcrumb"), back: tPage("back") }}
      />

      <QueueFilterForm
        action={`/${business}/notifications/queue`}
        status={status}
        channel={channel}
        from={from}
        to={to}
        appliedCount={appliedCount}
        resetHref={`/${business}/notifications/queue`}
      />

      <QueueTable items={trang.items} error={loi} />

      <QueuePager
        business={business}
        page={page}
        total={trang.total}
        pageSize={PAGE_SIZE}
        status={status}
        channel={channel}
        from={from}
        to={to}
      />

      <p className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
        {t("note")}
      </p>
    </div>
  );
}
