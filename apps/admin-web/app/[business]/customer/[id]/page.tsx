import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { DescriptionItem, DescriptionList } from "@ecommerce/ui/primitives/DescriptionList";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";
import { PageTabs, type PageTabsItem, type PageTabsRenderProps } from "@ecommerce/ui/patterns/PageTabs";

import { ApiError, apiGetSafe, getGrantedPermissions } from "@/lib/api";
import { amount, dateOnly, dateTime, int, money } from "@/lib/format";
import {
  CUSTOMER_DETAIL_TABS,
  detailTab,
  toPage,
  type CustomerCareDto,
  type CustomerDetailDto,
  type CustomerLevelDto,
  type DoiChieuSoDuDto,
} from "@/lib/customer";
import { QUYEN as QUYEN_DIEM } from "@/lib/loyalty";
import type { OrderListItemDto } from "@/lib/order";
import type { RetailBillDto } from "@/lib/pos";
import { SegmentForm } from "@/components/customer/SegmentForm";
import { CareForm } from "@/components/customer/CareForm";
import {
  CustomerDebtTable,
  CustomerInvoicesTable,
  CustomerOrdersTable,
} from "@/components/customer/CustomerTabTables";

const PAGE_SIZE = 20;

/**
 * **CHI TIẾT KHÁCH — 5 TAB** (`/{business}/customer/[id]`) — `WP-07`.
 *
 * 5 tab: **Tổng quan · Đơn hàng · Hoá đơn bán lẻ · Công nợ · Chăm sóc**.
 *
 * 🚨 **Số liệu lấy từ SERVER (không cộng ở FE):** `accumulatedAmount` / `debtBalance` là **cùng một**
 * đại lượng với tổng hoá đơn − tổng trả hàng. Nếu FE tự cộng từ danh sách thì có **hai định nghĩa** và
 * chúng lệch ngay khi có phiếu trả/huỷ (`XC-003` F2). 📌 Tab *"Công nợ"* còn hiện **cờ đối chiếu**
 * (`TienTichLuyKhop`/`CongNoKhop`) để người vận hành thấy ngay khi dữ liệu lệch.
 *
 * 🔒 D5/D6 (UI-48): giữ 5 tab `?tab=`, cảnh báo vượt hạn mức, payload/parse 2 form và UTC conversion;
 * chỉ đổi lớp trình bày sang pattern/primitive `@ecommerce/ui`.
 */
export default async function CustomerDetailPage({
  params,
  searchParams,
}: {
  params: Promise<{ business: string; id: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { business, id } = await params;
  const sp = await searchParams;
  const t = await getTranslations("common.customers.detail");
  const tTabs = await getTranslations("common.customers.detailTabs");
  const tType = await getTranslations("common.customers.enums.type");
  const tPage = await getTranslations("common.pageHeader");
  const tCommon = await getTranslations("common");
  const tLoyalty = await getTranslations("common.loyalty");

  const tab = detailTab(typeof sp.tab === "string" ? sp.tab : null);

  let loi: string | null = null;
  let khach: CustomerDetailDto | null = null;

  try {
    khach = await apiGetSafe<CustomerDetailDto | null>(`/api/v1/customers/${id}`, null);

    if (khach === null) {
      loi = t("loadError");
    }
  } catch (e) {
    loi = e instanceof ApiError ? `${e.status} · ${e.code ?? e.message}` : t("network");
  }

  if (!khach) {
    return (
      <div className="space-y-2">
        <ErrorState title={t("loadError")} description={loi ?? t("noData")} />
        <Button asChild variant="secondary">
          <Link href={`/${business}/customer/list`}>{t("back")}</Link>
        </Button>
      </div>
    );
  }

  const caps = await apiGetSafe<CustomerLevelDto[]>("/api/v1/customer-levels", []);

  const nhanLoai = (value: string | null | undefined): string => {
    switch (value) {
      case "Retail":
        return tType("retail");
      case "Wholesale":
        return tType("wholesale");
      case "Agency":
        return tType("agency");
      default:
        return value ?? tCommon("notAvailable");
    }
  };

  const moTa = [
    nhanLoai(khach.type),
    khach.levelName ? t("levelSuffix", { level: khach.levelName }) : t("noLevel"),
    khach.identityUserId ? "" : t("guest"),
    `${t("points")} ${amount(khach.points)}`,
    `${t("accumulated")} ${money(khach.accumulatedAmount)}`,
    `${t("debt")} ${money(khach.debtBalance)}${
      khach.debtLimit > 0 ? t("debtLimitSuffix", { amount: money(khach.debtLimit) }) : t("noDebtLimitSuffix")
    }`,
  ]
    .filter(Boolean)
    .join(" · ");

  const nhanTab = (key: string): string => {
    switch (key) {
      case "don-hang":
        return tTabs("donHang");
      case "hoa-don":
        return tTabs("hoaDon");
      case "cong-no":
        return tTabs("congNo");
      case "cham-soc":
        return tTabs("chamSoc");
      default:
        return tTabs("tongQuan");
    }
  };

  const tabs: PageTabsItem[] = CUSTOMER_DETAIL_TABS.map((tabItem) => ({
    value: tabItem.key,
    label: nhanTab(tabItem.key),
    href: `/${business}/customer/${khach.id}?tab=${tabItem.key}`,
  }));

  const renderTabLink = (_item: PageTabsItem, props: PageTabsRenderProps) => (
    <Link
      href={props.href}
      className={props.className}
      aria-current={props["aria-current"]}
      aria-disabled={props["aria-disabled"]}
    >
      {props.children}
    </Link>
  );

  // `LOY-001` W31-3 (D-502 Q3): liên kết "Xem điểm" chỉ hiện khi có `Loyalty.View` (UX; server vẫn kiểm).
  const coQuyenXemDiem = (await getGrantedPermissions([QUYEN_DIEM.view])).has(QUYEN_DIEM.view);

  return (
    <div className="space-y-3" data-testid="customer-detail">
      <PageHeader
        title={khach.name}
        description={moTa}
        backHref={`/${business}/customer/list`}
        actions={
          coQuyenXemDiem ? (
            <Button asChild variant="secondary">
              <Link href={`/${business}/loyalty?tab=lookup&customerId=${encodeURIComponent(khach.id)}`}>
                {tLoyalty("viewPoints")}
              </Link>
            </Button>
          ) : undefined
        }
        labels={{ breadcrumb: tPage("breadcrumb"), back: t("back") }}
      />

      {khach.vuotHanMucNo ? <Alert tone="danger">{t("overLimit")}</Alert> : null}

      <PageTabs
        items={tabs}
        value={tab}
        renderLink={renderTabLink}
        labels={{ nav: tTabs("nav") }}
      />

      {tab === "tong-quan" && (
        <div className="space-y-3">
          <Card as="section">
            <DescriptionList columns={3}>
              <DescriptionItem term={t("fields.phone")}>
                {khach.phone ?? tCommon("notAvailable")}
              </DescriptionItem>
              <DescriptionItem term={t("fields.email")}>
                {khach.email ?? tCommon("notAvailable")}
              </DescriptionItem>
              <DescriptionItem term={t("fields.taxCode")}>
                {khach.taxCode ?? tCommon("notAvailable")}
              </DescriptionItem>
              <DescriptionItem term={t("fields.birthday")}>
                {khach.birthday ? dateOnly(khach.birthday) : tCommon("notAvailable")}
              </DescriptionItem>
              <DescriptionItem term={t("fields.created")}>
                {dateTime(khach.creationTime)}
              </DescriptionItem>
              <DescriptionItem term={t("fields.onlineOrders")}>{int(khach.soDonHang)}</DescriptionItem>
              <DescriptionItem term={t("fields.retailInvoices")}>
                {int(khach.soHoaDonBanLe)}
              </DescriptionItem>
              <DescriptionItem term={t("fields.retailTotal")}>{money(khach.tongBanLe)}</DescriptionItem>
            </DescriptionList>
          </Card>

          <SegmentForm khach={khach} caps={caps} />
        </div>
      )}

      {tab === "don-hang" && <TabDonHang business={business} customerId={khach.id} />}

      {tab === "hoa-don" && <TabHoaDon business={business} customerId={khach.id} />}

      {tab === "cong-no" && <TabCongNo khach={khach} />}

      {tab === "cham-soc" && (
        <div className="space-y-3">
          <CareForm customerId={khach.id} />
          <TabChamSoc customerId={khach.id} />
        </div>
      )}
    </div>
  );
}

async function TabDonHang({ business, customerId }: { business: string; customerId: string }) {
  const qs = new URLSearchParams({ customerId, pageSize: String(PAGE_SIZE), page: "1" });

  const raw = await apiGetSafe<{ items?: OrderListItemDto[] | null; totalCount?: number } | null>(
    `/api/v1/orders?${qs.toString()}`,
    null,
  );
  const trang = toPage<OrderListItemDto>(raw);

  return <CustomerOrdersTable business={business} rows={trang.items} total={trang.total} />;
}

async function TabHoaDon({ business, customerId }: { business: string; customerId: string }) {
  const qs = new URLSearchParams({ customerId, maxResultCount: String(PAGE_SIZE), skipCount: "0" });

  const raw = await apiGetSafe<{ items?: RetailBillDto[] | null; totalCount?: number } | null>(
    `/api/v1/pos/bills?${qs.toString()}`,
    null,
  );
  const trang = toPage<RetailBillDto>(raw);

  return <CustomerInvoicesTable business={business} rows={trang.items} total={trang.total} />;
}

async function TabCongNo({ khach }: { khach: CustomerDetailDto }) {
  const t = await getTranslations("common.customers.detail");
  const tCommon = await getTranslations("common");

  const doiChieu = await apiGetSafe<DoiChieuSoDuDto | null>(`/api/v1/customers/${khach.id}/balance`, null);
  const congNo = khach.congNo ?? [];
  const khop = Boolean(doiChieu?.congNoKhop && doiChieu?.tienTichLuyKhop);
  // SAL-006 W30-2d: `tienTichLuyKhop` so cả đơn giao vận; chỉ nối thêm hai số hạng khi có phát sinh.
  const coDonGiao = Boolean(doiChieu?.tongDonHang || doiChieu?.tongTraDonHang);

  return (
    <div className="space-y-3">
      <Card as="section">
        <DescriptionList columns={3}>
          <DescriptionItem term={t("debtFields.debtBook")}>{money(khach.debtBalance)}</DescriptionItem>
          <DescriptionItem term={t("debtFields.debtLimit")}>
            {khach.debtLimit > 0 ? money(khach.debtLimit) : t("debtFields.notSet")}
          </DescriptionItem>
          <DescriptionItem term={t("debtFields.invoiceDebt")}>
            {doiChieu ? money(doiChieu.tongNoHoaDon) : tCommon("notAvailable")}
          </DescriptionItem>
          <DescriptionItem term={t("debtFields.overdueDebt")}>
            {khach.coNoQuaHan ? t("debtFields.yes") : t("debtFields.no")}
          </DescriptionItem>
        </DescriptionList>
      </Card>

      {doiChieu ? (
        <Alert tone={khop ? "success" : "danger"}>
          {t(coDonGiao ? "reconcileWithOrders" : "reconcile", {
            debt: t(doiChieu.congNoKhop ? "reconcileDebtMatch" : "reconcileDebtMismatch"),
            accumulated: t(doiChieu.tienTichLuyKhop ? "reconcileAccumMatch" : "reconcileAccumMismatch"),
            invoices: money(doiChieu.tongHoaDon),
            returns: money(doiChieu.tongTraHang),
            orders: money(doiChieu.tongDonHang),
            orderReturns: money(doiChieu.tongTraDonHang),
          })}
        </Alert>
      ) : null}

      <CustomerDebtTable rows={congNo} />
    </div>
  );
}

async function TabChamSoc({ customerId }: { customerId: string }) {
  const t = await getTranslations("common.customers.care");
  const tCare = await getTranslations("common.customers.enums.care");
  const tCommon = await getTranslations("common");

  const ds = await apiGetSafe<CustomerCareDto[]>(`/api/v1/customers/${customerId}/care`, []);

  return (
    <Card as="section">
      <h2 className="mb-2 text-[13px] font-semibold">
        {t("history", { count: String(ds.length) })}
      </h2>

      {ds.length === 0 ? (
        <p style={{ color: "var(--text-muted-strong)" }}>{t("historyEmpty")}</p>
      ) : (
        <ul className="space-y-2">
          {ds.map((c) => (
            <li key={c.id} className="border-t pt-2" style={{ borderColor: "var(--border)" }}>
              <div className="flex flex-wrap gap-2">
                <b>{c.type ? tCare(c.type.toLowerCase()) : tCommon("notAvailable")}</b>
                <span style={{ color: "var(--text-muted-strong)" }}>{dateTime(c.occurredAtUtc)}</span>
                {c.nextFollowUpAtUtc ? (
                  <span className="text-[11px]" style={{ color: "var(--link-text)" }}>
                    {t("followUpAt", { date: dateOnly(c.nextFollowUpAtUtc) })}
                  </span>
                ) : null}
              </div>
              <div>{c.content}</div>
            </li>
          ))}
        </ul>
      )}
    </Card>
  );
}
