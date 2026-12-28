import { Suspense } from "react";
import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { Chart, type ChartLabels, type ChartRow, type ChartSeries } from "@ecommerce/ui/patterns/Chart";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { PageSkeleton } from "@ecommerce/ui/patterns/PageSkeleton";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";
import { apiGet, apiGetSafe, getGrantedPermissions } from "@/lib/api";
import { amount, money, todayVn } from "@/lib/format";
import {
  csvFileName,
  lastDays,
  NGUON_VALUE,
  QUYEN_LAI_GOP,
  rangeQuery,
  revenueQuery,
  type BaoCaoDoanhThuDto,
  type DiemDoanhThuDto,
  type NguonBaoCao,
  type TongQuanDonHangDto,
} from "@/lib/report";
import { GrossMarginSection, moTaLoi } from "@/components/report/GrossMarginSection";
import { RevenueExport } from "@/components/report/RevenueExport";
import { RevenueFilterForm } from "@/components/report/RevenueFilterForm";
import { RevenueFreshness } from "@/components/report/RevenueFreshness";
import { RevenueOrderTable, RevenueTable } from "@/components/report/RevenueTable";
import { RevenueStats } from "@/components/report/RevenueStats";

/**
 * **Báo cáo doanh thu** (`/{business}/report/revenue`) — `WP-08`, chuyển lớp trình bày ở
 * `UI-49` §3.6 (`docs/ui/09-chuyen-dot-2.md`).
 *
 * 📌 Đọc `GET /api/v1/reports/revenue` — **read-model** (`RptAggDailySales`), không đọc chứng từ sống.
 * 🚨 `daTongHop = false` ⇒ `Alert tone="info"` *"chưa tổng hợp"* (kể cả “không phải 0 đồng”), **KHÔNG**
 *    hiện `0 đồng` và **không** phải error. Lỗi tải ⇒ `ErrorState` + "Thử lại".
 * 🔒 D5/D6: giữ `?tu,den,nguon,theoThang`, 2 lời gọi API doanh thu, cột CSV/bảng, `csvFileName` và `—`/`0`.
 * 📌 `WP-32` (`REP-002` §10): người có `Reports.GrossMargin` thấy thêm vùng lãi gộp (`?sku,skuPage`), tải và
 *    báo lỗi riêng (`GrossMarginSection`) để không kéo đổ vùng doanh thu.
 */
export default async function RevenueReportPage({
  params,
  searchParams,
}: {
  params: Promise<{ business: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { business } = await params;
  const sp = await searchParams;
  const t = await getTranslations("common");

  const mot = (key: string): string => {
    const giaTri = sp[key];
    return typeof giaTri === "string" ? giaTri : "";
  };

  const homNay = todayVn();
  const macDinh = lastDays(30, homNay);

  const tu = mot("tu") || macDinh.tu;
  const den = mot("den") || macDinh.den;
  const theoThang = mot("theoThang") === "true";
  const nguonKhoa = mot("nguon");
  const nguon: NguonBaoCao | undefined =
    nguonKhoa === "pos" ? NGUON_VALUE.pos : nguonKhoa === "order" ? NGUON_VALUE.order : undefined;

  const ky = { tu, den, theoThang, nguon };
  const sku = mot("sku").trim();
  const skuPage = Math.max(1, Math.trunc(Number(mot("skuPage"))) || 1);
  const xemLaiGop = (await getGrantedPermissions([QUYEN_LAI_GOP])).has(QUYEN_LAI_GOP);

  let bc: BaoCaoDoanhThuDto | null = null;
  let loi: string | null = null;

  try {
    bc = await apiGet<BaoCaoDoanhThuDto>(`/api/v1/reports/revenue?${revenueQuery(ky)}`);
  } catch (e) {
    loi = moTaLoi(e, t("reports.revenue.apiUnavailable"));
  }

  const don = await apiGetSafe<TongQuanDonHangDto>(`/api/v1/reports/orders/summary?${rangeQuery(ky)}`, {
    tuNgay: tu,
    denNgay: den,
    tongDon: 0,
    soDonHuy: 0,
    giaTriDon: 0,
    theoTrangThai: [],
  });

  const daTongHop = bc?.daTongHop === true;
  // BR-REP-002-013: chưa tổng hợp thì server vẫn trả đủ điểm `0` ⇒ biểu đồ, câu tóm tắt và CSV không được dùng.
  const diem: DiemDoanhThuDto[] = daTongHop ? (bc?.diem ?? []) : [];
  const theoTrangThai = don.theoTrangThai ?? [];

  // CSV: cột của bảng và của CSV là **cùng một nguồn nhãn**; số thô, không dấu phân cách nghìn.
  const cot = [
    t("reports.revenue.table.period"),
    t("reports.revenue.table.retail"),
    t("reports.revenue.table.orders"),
    t("reports.revenue.table.total"),
    t("reports.revenue.table.vat"),
    t("reports.revenue.table.documents"),
  ];
  const csvRows = diem.map((d) => [
    d.nhan ?? "",
    String(d.doanhThuBanLe ?? 0),
    String(d.doanhThuDonHang ?? 0),
    String(d.tongDoanhThu ?? 0),
    String(d.tienVat ?? 0),
    String(d.soChungTu ?? 0),
  ]);

  const chartData: ChartRow[] = diem.map((d) => ({
    label: d.nhan ?? "",
    values: { retail: d.doanhThuBanLe ?? 0, orders: d.doanhThuDonHang ?? 0 },
  }));
  const series: ChartSeries[] = [
    { key: "retail", name: t("chart.series.primary"), tone: "primary" },
    { key: "orders", name: t("chart.series.secondary"), tone: "secondary" },
  ];
  const chartLabels: ChartLabels = {
    imgAlt: t("chart.imgAlt", { name: t("reports.revenue.title") }),
    showTable: t("chart.showTable"),
    tableCaption: t("chart.tableCaption"),
    columnLabel: t("chart.columnLabel"),
    columnTotal: t("chart.columnTotal"),
    empty: t("chart.empty"),
    loading: t("chart.loading"),
  };
  const tongBanLe = diem.reduce((sum, d) => sum + (d.doanhThuBanLe ?? 0), 0);
  const tongDonHang = diem.reduce((sum, d) => sum + (d.doanhThuDonHang ?? 0), 0);
  const summary =
    diem.length === 0
      ? t("chart.empty")
      : t("reports.revenue.chartSummary", {
          total: money(tongBanLe + tongDonHang),
          retail: money(tongBanLe),
          orders: money(tongDonHang),
        });

  const basePath = `/${business}/report/revenue`;
  const thamSo = { tu, den, nguon: nguonKhoa, theoThang: theoThang ? "true" : "", sku };

  // "Thử lại" là điều hướng server (ErrorState không nhận `onRetry` từ page server).
  const retryQuery = new URLSearchParams();
  retryQuery.set("tu", tu);
  retryQuery.set("den", den);
  if (nguonKhoa) retryQuery.set("nguon", nguonKhoa);
  if (theoThang) retryQuery.set("theoThang", "true");
  const retryHref = `/${business}/report/revenue?${retryQuery.toString()}`;

  return (
    <div data-testid="report-revenue" className="space-y-4">
      <PageHeader
        title={t("reports.revenue.title")}
        description={t.rich("reports.revenue.description", {
          b: (chunks) => <b>{chunks}</b>,
        })}
        labels={{ breadcrumb: t("pageHeader.breadcrumb"), back: t("pageHeader.back") }}
        actions={
          <>
            <RevenueExport fileName={csvFileName("doanh-thu", ky)} headers={cot} rows={csvRows} />
            <Button asChild variant="secondary">
              <Link href={`/${business}/report/inventory`}>{t("reports.revenue.linkInventory")}</Link>
            </Button>
          </>
        }
      />

      <RevenueFilterForm
        business={business}
        tu={tu}
        den={den}
        nguon={nguonKhoa}
        theoThang={theoThang}
        snapshot={bc?.ngayTongHopMoiNhat ?? t("notAvailable")}
      />

      {loi ? (
        <div className="space-y-2">
          <ErrorState
            title={t("reports.revenue.loadErrorTitle")}
            description={t("reports.revenue.loadErrorDescription", { code: loi })}
          />
          <Button asChild variant="secondary">
            <Link href={retryHref}>{t("retry")}</Link>
          </Button>
        </div>
      ) : (
        <>
          {!daTongHop ? (
            <Alert tone="info" title={t("reports.revenue.notAggregatedTitle")}>
              {t.rich("reports.revenue.notAggregatedBody", {
                b: (chunks) => <b>{chunks}</b>,
                code: (chunks) => <code>{chunks}</code>,
              })}
            </Alert>
          ) : null}

          <RevenueFreshness data={bc} />

          <RevenueStats data={bc} daTongHop={daTongHop} />

          <Card>
            <div className="flex items-center justify-between mb-2">
              <h2 className="text-[15px] font-semibold">{t("reports.revenue.chartTitle")}</h2>
            </div>
            <Chart
              id="report-revenue-chart"
              kind="bar"
              data={chartData}
              series={series}
              summary={summary}
              labels={chartLabels}
              formatValue={(value) => amount(value)}
              alternativeTableId="revenue-table"
            />
          </Card>

          {daTongHop ? <RevenueTable rows={diem} homNay={homNay} /> : null}

          {xemLaiGop ? (
            <Suspense
              key={`${new URLSearchParams(thamSo).toString()}|${skuPage}`}
              fallback={<PageSkeleton variant="list" label={t("reports.revenue.grossMargin.loading")} />}
            >
              <GrossMarginSection
                ky={ky}
                sku={sku}
                trang={skuPage}
                homNay={homNay}
                basePath={basePath}
                params={thamSo}
              />
            </Suspense>
          ) : null}

          <Card className="space-y-1 text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
            <div className="font-medium" style={{ color: "var(--text)" }}>
              {t("reports.revenue.moneyDefinition")}
            </div>
            <div>{bc?.dinhNghiaTien ?? t("notAvailable")}</div>
            <div>
              {t.rich("reports.revenue.moneyDefinitionNote", {
                b: (chunks) => <b>{chunks}</b>,
              })}
            </div>
          </Card>

          <RevenueOrderTable
            rows={theoTrangThai}
            tongDon={don.tongDon}
            soDonHuy={don.soDonHuy}
            giaTriDon={don.giaTriDon}
          />

          <div className="text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
            {t.rich("reports.revenue.permission", {
              code: (chunks) => <code>{chunks}</code>,
              sources: `${t("reports.revenue.pos")} · ${t("reports.revenue.orders")}`,
            })}
          </div>
        </>
      )}
    </div>
  );
}
