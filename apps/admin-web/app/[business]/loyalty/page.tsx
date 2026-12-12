import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";
import { PageTabs, type PageTabsItem, type PageTabsRenderProps } from "@ecommerce/ui/patterns/PageTabs";

import { getGrantedPermissions } from "@/lib/api";
import {
  LOYALTY_PAGE_SIZE,
  QUYEN,
  chuanHoaTab,
  laGuid,
  tabHienThi,
  type LoyaltyTab,
} from "@/lib/loyalty";
import { taiDoiSoat, taiLichSu, taiSoDu } from "@/lib/loyalty-server";
import {
  LoyaltyAccountCard,
  LoyaltyAccountEmpty,
} from "@/components/loyalty/LoyaltyAccountCard";
import { LoyaltyLedgerTable } from "@/components/loyalty/LoyaltyLedgerTable";
import { LoyaltyLoadError } from "@/components/loyalty/LoyaltyLoadError";
import { LoyaltyLookupForm } from "@/components/loyalty/LoyaltyLookupForm";
import { LoyaltyReconciliation } from "@/components/loyalty/LoyaltyReconciliation";
import { EmptyState } from "@ecommerce/ui/patterns/EmptyState";

/**
 * **ĐIỂM THƯỞNG — ADMIN** (`/{business}/loyalty`) — `LOY-001` / `W31-3` lượt 1 (phần ĐỌC).
 *
 * Tab (link, URL là nguồn trạng thái `?tab=&customerId=&page=`):
 * - `lookup` **Tra cứu tài khoản**: `GET balance` + `GET ledger` (phân trang 50, giảm dần).
 * - `reconciliation` **Đối soát**: `GET reconciliation` (chỉ đọc, `difference != 0` ⇒ ô đỏ).
 * - `adjust` / `pending`: chỗ đặt cho **lượt 2** (form điều chỉnh, duyệt/từ chối) — chưa có logic ghi.
 * Tab hiện theo quyền (`Loyalty.View`/`Adjust`/`Adjust.Approve`) — chỉ là trải nghiệm, server **vẫn** kiểm (F9).
 *
 * Ba trạng thái: loading (`loading.tsx`) · empty (khách chưa có tài khoản điểm — **bình thường**, không đỏ) · error
 * (thông điệp theo mã + "Thử lại"). 🚨 Không hiện `debt`/công nợ; `balance` = điểm tích luỹ, không phải "khả dụng".
 *
 * ⚠️ Không có route v1 cho "Lô sắp hết hạn" / "Lô tiêu mồ côi" của SRS §10 ⇒ không dựng (ghi `gaps`).
 */
export default async function LoyaltyPage({
  params,
  searchParams,
}: {
  params: Promise<{ business: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { business } = await params;
  const sp = await searchParams;
  const t = await getTranslations("common.loyalty");
  const tPage = await getTranslations("common.pageHeader");

  const mot = (k: string): string => (typeof sp[k] === "string" ? (sp[k] as string) : "");

  const granted = await getGrantedPermissions([QUYEN.view, QUYEN.adjust, QUYEN.approve]);
  const tabs = tabHienThi(granted);

  if (!granted.has(QUYEN.view) || tabs.length === 0) {
    return (
      <div className="space-y-3" data-testid="loyalty-denied">
        <PageHeader
          title={t("title")}
          labels={{ breadcrumb: tPage("breadcrumb"), back: tPage("back") }}
        />
        <Alert tone="warning">{t("denied")}</Alert>
      </div>
    );
  }

  const yeuCau = chuanHoaTab(mot("tab"));
  const tabHienTai: LoyaltyTab = tabs.includes(yeuCau) ? yeuCau : tabs[0];
  const customerId = mot("customerId").trim();
  const page = Math.max(1, Number(mot("page") || 1) || 1);

  const base = `/${business}/loyalty`;
  const tabItems: PageTabsItem[] = tabs.map((khoa) => ({
    value: khoa,
    label: t(`tabs.${khoa}`),
    href: `${base}?tab=${khoa}${customerId && (khoa === "lookup" || khoa === "reconciliation") ? `&customerId=${encodeURIComponent(customerId)}` : ""}`,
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

  return (
    <div className="space-y-3" data-testid="loyalty">
      <PageHeader
        title={t("title")}
        description={t("description")}
        labels={{ breadcrumb: tPage("breadcrumb"), back: tPage("back") }}
      />

      <PageTabs items={tabItems} value={tabHienTai} renderLink={renderTabLink} labels={{ nav: t("tabs.nav") }} />

      {tabHienTai === "lookup" ? (
        <TabTraCuu business={business} customerId={customerId} page={page} />
      ) : tabHienTai === "reconciliation" ? (
        <TabDoiSoat business={business} customerId={customerId} />
      ) : (
        // Lượt 2 (ghi): form điều chỉnh + duyệt/từ chối. Chưa có logic ghi ở lượt này.
        <EmptyState title={t(`tabs.${tabHienTai}`)} description={t("comingSoon")} data-testid={`loyalty-tab-${tabHienTai}`} />
      )}
    </div>
  );
}

async function TabTraCuu({
  business,
  customerId,
  page,
}: {
  business: string;
  customerId: string;
  page: number;
}) {
  const t = await getTranslations("common.loyalty");
  const hopLe = laGuid(customerId);

  const form = (
    <LoyaltyLookupForm
      action={`/${business}/loyalty`}
      tab="lookup"
      customerId={customerId}
      invalid={customerId !== "" && !hopLe}
      label={t("lookup.customerLabel")}
      submitLabel={t("lookup.submit")}
      resetHref={`/${business}/loyalty?tab=lookup`}
    />
  );

  if (!hopLe) {
    return (
      <div className="space-y-3">
        {form}
        {customerId === "" ? (
          <EmptyState title={t("lookup.intro")} size="sm" data-testid="loyalty-lookup-intro" />
        ) : null}
      </div>
    );
  }

  const [soDu, lichSu] = await Promise.all([
    taiSoDu(customerId),
    taiLichSu(customerId, page),
  ]);

  return (
    <div className="space-y-3">
      {form}

      {soDu.kieu === "ok" ? (
        <LoyaltyAccountCard business={business} balance={soDu.duLieu} />
      ) : soDu.kieu === "chuaCoTaiKhoan" ? (
        <LoyaltyAccountEmpty />
      ) : (
        <LoyaltyLoadError title={t("account.loadError")} maLoi={soDu.maLoi} />
      )}

      {lichSu.kieu === "ok" ? (
        <LoyaltyLedgerTable
          business={business}
          customerId={customerId}
          rows={lichSu.duLieu.items}
          page={page}
          total={lichSu.duLieu.total}
          pageSize={LOYALTY_PAGE_SIZE}
        />
      ) : lichSu.kieu === "chuaCoTaiKhoan" ? null : (
        <LoyaltyLoadError title={t("ledger.error")} maLoi={lichSu.maLoi} />
      )}
    </div>
  );
}

async function TabDoiSoat({ business, customerId }: { business: string; customerId: string }) {
  const t = await getTranslations("common.loyalty");
  const coLoc = customerId !== "";
  const hopLe = !coLoc || laGuid(customerId);

  const form = (
    <LoyaltyLookupForm
      action={`/${business}/loyalty`}
      tab="reconciliation"
      customerId={customerId}
      invalid={!hopLe}
      label={t("reconciliation.filterLabel")}
      submitLabel={t("reconciliation.submit")}
      resetHref={`/${business}/loyalty?tab=reconciliation`}
      resetLabel={t("reconciliation.reset")}
    />
  );

  if (!hopLe) return <div className="space-y-3">{form}</div>;

  const ketQua = await taiDoiSoat(coLoc ? customerId : undefined);

  return (
    <div className="space-y-3">
      <p className="text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
        {t("reconciliation.intro")}
      </p>
      {form}
      {ketQua.kieu === "ok" ? (
        <LoyaltyReconciliation business={business} data={ketQua.duLieu} />
      ) : ketQua.kieu === "chuaCoTaiKhoan" ? (
        <LoyaltyAccountEmpty />
      ) : (
        <LoyaltyLoadError title={t("reconciliation.error")} maLoi={ketQua.maLoi} />
      )}
    </div>
  );
}
