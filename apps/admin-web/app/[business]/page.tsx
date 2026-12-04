import Link from "next/link";
import type { ReactNode } from "react";
import { getLocale, getTranslations } from "next-intl/server";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";
import { apiGetSafe } from "@/lib/api";
import { int, money, qty, todayVn } from "@/lib/format";
import {
  lastDays,
  revenueQuery,
  type BaoCaoDoanhThuDto,
  type DiemDoanhThuDto,
  type TongQuanDashboardDto,
} from "@/lib/report";
import { StackedBarChart, type BarDiem } from "@/components/report/StackedBarChart";
import { DashboardStats, type DashboardStatItem } from "@/components/dashboard/DashboardStats";

/**
 * **Dashboard** (`/{business}`) — **4 KPI** của `WP-08` (`07 §WP-08`, `04 §5` màn #3),
 * chuyển lớp trình bày ở `UI-49` §3.10 (`docs/ui/09-chuyen-dot-2.md`).
 *
 * 🚨 **HAI LUẬT:**
 * 1. **Số đọc từ read-model** (`/api/v1/reports/dashboard`), không đếm lại từ danh sách: trang chủ mở thường
 *    xuyên, nên mỗi lần mở không được là một lần quét bảng chứng từ.
 * 2. **Không giả `0` khi chưa biết**: `ngayTongHopMoiNhat = null` ⇒ ô doanh thu hiện `—` + dòng *"chưa tổng
 *    hợp"*. `0 đồng` nghĩa là **hôm nay không bán được** — hai chuyện khác nhau và người quản lý ra quyết
 *    định khác nhau.
 *
 * 🚨 **D-381:** 2 fallback `apiGetSafe` đổi sang `null` làm sentinel; `kpi === null || doanhThu7Ngay === null`
 *    ⇒ `ErrorState` + "Thử lại" (`<Link>` sibling) **vô điều kiện**, ẩn 4 thẻ + chart. `daTongHop=false` /
 *    `ngayTongHopMoiNhat=null` **vẫn là empty** (`—` + "chưa tổng hợp"), **không** `role=alert`, **không**
 *    `ErrorState`.
 *
 * i18n (`docs/ui/03-i18n.md` §6): mọi chuỗi qua `dashboard.*`; số/tiền/ngày truyền `locale`
 * (`const locale = await getLocale()`), `vi` giữ nguyên văn từng chữ ⇒ ảnh `vi` 0 pixel.
 */
export default async function DashboardPage({ params }: { params: Promise<{ business: string }> }) {
  const { business } = await params;
  const locale = await getLocale();
  const t = await getTranslations("dashboard");
  const tc = await getTranslations("common");

  const homNay = todayVn();
  const bayNgay = lastDays(7, homNay);

  // D-381: `null` là sentinel lỗi — KHÔNG fallback về số 0.
  const kpi = await apiGetSafe<TongQuanDashboardDto | null>("/api/v1/reports/dashboard", null);
  const doanhThu7Ngay = await apiGetSafe<BaoCaoDoanhThuDto | null>(
    `/api/v1/reports/revenue?${revenueQuery(bayNgay)}`,
    null
  );

  const header = (
    <PageHeader
      title={t("title")}
      description={
        kpi
          ? t.rich("businessDay", {
              date: kpi.ngay ?? homNay,
              snapshot: kpi.ngayTongHopMoiNhat ?? t("snapshotNotRun"),
              b: (chunks) => <b>{chunks}</b>,
            })
          : undefined
      }
      labels={{ breadcrumb: tc("pageHeader.breadcrumb"), back: tc("pageHeader.back") }}
      actions={
        <Button asChild variant="secondary">
          <Link href={`/${business}/report/revenue`}>{t("revenueReportLink")}</Link>
        </Button>
      }
    />
  );

  if (kpi === null || doanhThu7Ngay === null) {
    return (
      <div data-testid="dashboard" className="space-y-4">
        {header}
        <div className="space-y-2">
          <ErrorState
            title={t("loadErrorTitle")}
            description={t("loadErrorDescription")}
          />
          <Button asChild variant="secondary">
            <Link href={`/${business}`}>{tc("retry")}</Link>
          </Button>
        </div>
      </div>
    );
  }

  const coSoLieuDoanhThu = kpi.ngayTongHopMoiNhat !== null && kpi.ngayTongHopMoiNhat !== undefined;
  const coAnhTonKho = kpi.ngayTonKhoMoiNhat !== null && kpi.ngayTonKhoMoiNhat !== undefined;

  const barDiem: BarDiem[] = (doanhThu7Ngay.diem ?? []).map((d: DiemDoanhThuDto) => ({
    label: d.nhan ?? "",
    a: d.doanhThuBanLe ?? 0,
    b: d.doanhThuDonHang ?? 0,
    aTen: t("chart.retail"),
    bTen: t("chart.orders"),
  }));

  const statItems: DashboardStatItem[] = [
    {
      key: "revenue",
      label: t("card.revenueToday"),
      value: coSoLieuDoanhThu ? money(kpi.doanhThuHomNay, locale) : tc("notAvailable"),
      href: `/${business}/report/revenue`,
    },
    {
      key: "invoices",
      label: t("card.retailInvoices"),
      value: coSoLieuDoanhThu ? int(kpi.soHoaDonBanLeHomNay, locale) : tc("notAvailable"),
      href: `/${business}/pos/bill/list`,
    },
    {
      key: "orders",
      label: t("card.orders"),
      value: coSoLieuDoanhThu ? int(kpi.soDonHangHomNay, locale) : tc("notAvailable"),
      href: `/${business}/order/manage`,
    },
    {
      key: "stock",
      label: t("card.availableStock"),
      value: coAnhTonKho ? qty(kpi.tongKhaDung, locale) : tc("notAvailable"),
      href: `/${business}/report/inventory`,
    },
  ];

  const emptyHints = [
    !coSoLieuDoanhThu ? t("card.notAggregated") : null,
    !coAnhTonKho ? t("card.stockNotCaptured") : null,
  ].filter((hint): hint is string => hint !== null);

  const richTags = {
    b: (chunks: ReactNode) => <b>{chunks}</b>,
    code: (chunks: ReactNode) => <code>{chunks}</code>,
  };

  return (
    <div data-testid="dashboard" className="space-y-4">
      {header}

      <DashboardStats items={statItems} />

      {emptyHints.length > 0 ? (
        <p className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
          {emptyHints.join(" · ")}
        </p>
      ) : null}

      <Card>
        <div className="flex items-center justify-between mb-2">
          <h2 className="text-[15px] font-semibold">{t("revenue7d")}</h2>
          <span className="text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
            {doanhThu7Ngay.daTongHop
              ? t("revenue7dSummary", {
                  count: doanhThu7Ngay.tongSoChungTu ?? 0,
                  total: money(doanhThu7Ngay.tongDoanhThu, locale),
                })
              : t("card.notAggregated")}
          </span>
        </div>
        <StackedBarChart
          points={barDiem}
          aMau="var(--action-primary)"
          bMau="var(--link-text)"
          id="dashboard-revenue-chart"
        />
      </Card>

      <Card>
        <h2 className="text-[15px] font-semibold mb-2">{t("flowTitle")}</h2>
        <ul className="text-[13px] space-y-1 list-disc pl-5" style={{ color: "var(--text-muted-strong)" }}>
          <li>{t.rich("flow.login", richTags)}</li>
          <li>{t.rich("flow.permissions", richTags)}</li>
          <li>{t.rich("flow.data", richTags)}</li>
          <li>{t.rich("flow.readModel", richTags)}</li>
          <li>{t.rich("flow.warning", richTags)}</li>
        </ul>
      </Card>
    </div>
  );
}
