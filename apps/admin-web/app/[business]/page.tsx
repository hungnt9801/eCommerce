import Link from "next/link";
import type { ReactNode } from "react";
import { getLocale, getTranslations } from "next-intl/server";
import { apiGetSafe } from "@/lib/api";
import { int, money, qty, todayVn } from "@/lib/format";
import { lastDays, revenueQuery, type BaoCaoDoanhThuDto, type DiemDoanhThuDto, type TongQuanDashboardDto } from "@/lib/report";
import { StackedBarChart, type BarDiem } from "@/components/report/StackedBarChart";

/**
 * **Dashboard** (`/{business}`) — **4 KPI** của `WP-08` (`07 §WP-08`, `04 §5` màn #3).
 *
 * 🚨 **HAI LUẬT:**
 * 1. **Số đọc từ read-model** (`/api/v1/reports/dashboard`), không đếm lại từ danh sách: trang chủ mở thường
 *    xuyên, nên mỗi lần mở không được là một lần quét bảng chứng từ.
 * 2. **Không giả `0` khi chưa biết**: `ngayTongHopMoiNhat = null` ⇒ ô doanh thu hiện `—` + dòng *"chưa tổng
 *    hợp"*. `0 đồng` nghĩa là **hôm nay không bán được** — hai chuyện khác nhau và người quản lý ra quyết
 *    định khác nhau.
 *
 * i18n (`docs/ui/03-i18n.md` §6): mọi chuỗi qua `dashboard.*`; số/tiền/ngày truyền `locale`
 * (`const locale = await getLocale()`), `vi` giữ nguyên văn từng chữ ⇒ ảnh `vi` 0 pixel.
 */
export default async function DashboardPage({ params }: { params: Promise<{ business: string }> }) {
  const { business } = await params;
  const locale = await getLocale();
  const t = await getTranslations("dashboard");

  const homNay = todayVn();
  const bayNgay = lastDays(7, homNay);

  const kpi = await apiGetSafe<TongQuanDashboardDto>("/api/v1/reports/dashboard", {
    ngay: homNay,
    doanhThuHomNay: 0,
    doanhThuBanLeHomNay: 0,
    doanhThuDonHangHomNay: 0,
    soHoaDonBanLeHomNay: 0,
    soDonHangHomNay: 0,
    tongKhaDung: 0,
    soSkuSapHet: 0,
    ngayTonKhoMoiNhat: null,
    ngayTongHopMoiNhat: null,
    dinhNghiaTien: null,
  });

  const doanhThu7Ngay = await apiGetSafe<BaoCaoDoanhThuDto>(`/api/v1/reports/revenue?${revenueQuery(bayNgay)}`, {
    tuNgay: bayNgay.tu,
    denNgay: bayNgay.den,
    tongDoanhThu: 0,
    doanhThuBanLe: 0,
    doanhThuDonHang: 0,
    tongTienVat: 0,
    tongSoChungTu: 0,
    daTongHop: false,
    ngayTongHopMoiNhat: null,
    dinhNghiaTien: null,
    diem: [],
  });

  const coSoLieuDoanhThu = kpi.ngayTongHopMoiNhat !== null && kpi.ngayTongHopMoiNhat !== undefined;
  const coAnhTonKho = kpi.ngayTonKhoMoiNhat !== null && kpi.ngayTonKhoMoiNhat !== undefined;

  const barDiem: BarDiem[] = (doanhThu7Ngay.diem ?? []).map((d: DiemDoanhThuDto) => ({
    label: d.nhan ?? "",
    a: d.doanhThuBanLe ?? 0,
    b: d.doanhThuDonHang ?? 0,
    aTen: t("chart.retail"),
    bTen: t("chart.orders"),
  }));

  const cards = [
    {
      label: t("card.revenueToday"),
      value: coSoLieuDoanhThu ? money(kpi.doanhThuHomNay, locale) : "—",
      hint: coSoLieuDoanhThu
        ? t("card.revenueHint", {
            retail: money(kpi.doanhThuBanLeHomNay, locale),
            order: money(kpi.doanhThuDonHangHomNay, locale),
          })
        : t("card.notAggregated"),
      href: `/${business}/report/revenue`,
    },
    {
      label: t("card.retailInvoices"),
      value: coSoLieuDoanhThu ? int(kpi.soHoaDonBanLeHomNay, locale) : "—",
      hint: coSoLieuDoanhThu ? t("card.invoicesHint") : t("card.notAggregated"),
      href: `/${business}/pos/bill/list`,
    },
    {
      label: t("card.orders"),
      value: coSoLieuDoanhThu ? int(kpi.soDonHangHomNay, locale) : "—",
      hint: coSoLieuDoanhThu ? t("card.ordersHint") : t("card.notAggregated"),
      href: `/${business}/order/manage`,
    },
    {
      label: t("card.availableStock"),
      value: coAnhTonKho ? qty(kpi.tongKhaDung, locale) : "—",
      hint: coAnhTonKho ? t("card.lowStockHint", { count: kpi.soSkuSapHet ?? 0 }) : t("card.stockNotCaptured"),
      href: `/${business}/report/inventory`,
    },
  ];

  const richTags = {
    b: (chunks: ReactNode) => <b>{chunks}</b>,
    code: (chunks: ReactNode) => <code>{chunks}</code>,
  };

  return (
    <div className="space-y-4">
      <div className="flex items-baseline justify-between">
        <div>
          <h1 className="text-[20px] font-semibold">{t("title")}</h1>
          <p className="text-[12px]" style={{ color: "var(--text-muted)" }}>
            {t.rich("businessDay", {
              date: kpi.ngay ?? homNay,
              snapshot: kpi.ngayTongHopMoiNhat ?? t("snapshotNotRun"),
              b: (chunks) => <b>{chunks}</b>,
            })}
          </p>
        </div>
        <Link href={`/${business}/report/revenue`} className="nh-btn">
          {t("revenueReportLink")}
        </Link>
      </div>

      <div className="grid grid-cols-4 gap-3">
        {cards.map((card) => (
          <Link key={card.label} href={card.href} className="nh-card p-4 hover:shadow-sm">
            <div className="text-[12px]" style={{ color: "var(--text-muted)" }}>
              {card.label}
            </div>
            <div className="text-[26px] font-semibold tabular mt-1">{card.value}</div>
            <div className="text-[11px] mt-1" style={{ color: "var(--text-muted)" }}>
              {card.hint}
            </div>
          </Link>
        ))}
      </div>

      <div className="nh-card p-4">
        <div className="flex items-center justify-between mb-2">
          <h2 className="text-[15px] font-semibold">{t("revenue7d")}</h2>
          <span className="text-[12px]" style={{ color: "var(--text-muted)" }}>
            {doanhThu7Ngay.daTongHop
              ? t("revenue7dSummary", {
                  count: doanhThu7Ngay.tongSoChungTu ?? 0,
                  total: money(doanhThu7Ngay.tongDoanhThu, locale),
                })
              : t("card.notAggregated")}
          </span>
        </div>
        <StackedBarChart points={barDiem} aMau="var(--primary)" bMau="#94a3b8" />
      </div>

      <div className="nh-card p-5">
        <h2 className="text-[15px] font-semibold mb-2">{t("flowTitle")}</h2>
        <ul className="text-[13px] space-y-1 list-disc pl-5" style={{ color: "var(--text-muted)" }}>
          <li>{t.rich("flow.login", richTags)}</li>
          <li>{t.rich("flow.permissions", richTags)}</li>
          <li>{t.rich("flow.data", richTags)}</li>
          <li>{t.rich("flow.readModel", richTags)}</li>
          <li>{t.rich("flow.warning", richTags)}</li>
        </ul>
      </div>
    </div>
  );
}
