import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Button } from "@ecommerce/ui/primitives/Button";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";
import { PageTabs, type PageTabsItem, type PageTabsRenderProps } from "@ecommerce/ui/patterns/PageTabs";

import { apiGetSafe } from "@/lib/api";
import { money } from "@/lib/format";
import {
  toPage,
  type CustomerDto,
  type CustomerLevelDto,
  type CustomerTabCountsDto,
} from "@/lib/customer";
import { CustomerFilterForm } from "@/components/customer/CustomerFilterForm";
import { CustomerListTable } from "@/components/customer/CustomerListTable";

const PAGE_SIZE = 30;

type LocState = {
  q: string;
  tab: string;
  type: string;
  levelId: string;
  conNo: string;
  page: number;
};

/**
 * **Màn DS KHÁCH — 5 TAB PHÂN KHÚC** (`/{business}/customer/list`) — `WP-07`.
 *
 * 🔑 Vì sao **tab là dữ liệu**: `GET /api/v1/customers/tabs` và `GET /api/v1/customers?tab=` dùng **cùng**
 * một định nghĩa ở BE (`CustomerTabs`) — badge và nội dung **không thể** lệch nhau (`D-41`).
 * 📌 Lọc **server-side**: 20.000 khách không thể tải hết rồi lọc ở client.
 *
 * 🔒 D5/D6 (UI-48): giữ `pageSize=30` (`D-371` Q3), tham số `q,tab,type,levelId,conNo,page`,
 * lời gọi API và link chi tiết; chỉ đổi lớp trình bày sang pattern/primitive `@ecommerce/ui`.
 */
export default async function CustomerListPage({
  params,
  searchParams,
}: {
  params: Promise<{ business: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { business } = await params;
  const sp = await searchParams;
  const t = await getTranslations("common.customers.list");
  const tPage = await getTranslations("common.pageHeader");
  const tCommon = await getTranslations("common");

  const mot = (ten: string): string => (typeof sp[ten] === "string" ? (sp[ten] as string) : "");

  const boLoc: LocState = {
    q: mot("q"),
    tab: mot("tab") || "all",
    type: mot("type"),
    levelId: mot("levelId"),
    conNo: mot("conNo"),
    page: Math.max(1, Number(mot("page") || 1)),
  };

  const qs = new URLSearchParams();
  if (boLoc.q) qs.set("q", boLoc.q);
  if (boLoc.type) qs.set("type", boLoc.type);
  if (boLoc.levelId) qs.set("levelId", boLoc.levelId);
  if (boLoc.conNo === "1") qs.set("conNo", "true");
  qs.set("skipCount", String((boLoc.page - 1) * PAGE_SIZE));
  qs.set("maxResultCount", String(PAGE_SIZE));

  const qsTab = new URLSearchParams(qs);
  qsTab.set("tab", boLoc.tab);

  // `null` là **sentinel lỗi** (`D-372`): `apiGetSafe` nuốt lỗi nên `try/catch` cũ là dead code.
  const raw = await apiGetSafe<Parameters<typeof toPage<CustomerDto>>[0]>(
    `/api/v1/customers?${qsTab.toString()}`,
    null,
  );
  const loi = raw === null;
  const trang = toPage<CustomerDto>(raw);

  const dem = await apiGetSafe<CustomerTabCountsDto>("/api/v1/customers/tabs", {
    total: 0,
    tabs: [],
  });
  const caps = await apiGetSafe<CustomerLevelDto[]>("/api/v1/customer-levels", []);

  const link = (sua: Partial<LocState>): string => {
    const gop = { ...boLoc, ...sua };
    const q = new URLSearchParams();
    if (gop.q) q.set("q", gop.q);
    if (gop.tab && gop.tab !== "all") q.set("tab", gop.tab);
    if (gop.type) q.set("type", gop.type);
    if (gop.levelId) q.set("levelId", gop.levelId);
    if (gop.conNo === "1") q.set("conNo", "1");
    q.set("page", String(gop.page));
    return `/${business}/customer/list?${q.toString()}`;
  };

  const nhanTab = (key: string, nhanApi: string | null | undefined): string => {
    switch (key) {
      case "all":
        return t("tabs.all");
      case "retail":
        return t("tabs.retail");
      case "wholesale":
        return t("tabs.wholesale");
      case "agency":
        return t("tabs.agency");
      case "debt":
        return t("tabs.debt");
      default:
        return nhanApi ?? key;
    }
  };

  const tabs: PageTabsItem[] = (dem.tabs ?? []).map((tab) => {
    const khoa = tab.key ?? "";
    return {
      value: khoa,
      label: nhanTab(khoa, tab.label),
      href: link({ tab: khoa, page: 1 }),
      // `0` vẫn hiện badge xám (BR-13); `undefined` mới không render.
      count: tab.count ?? 0,
    };
  });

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

  const appliedCount = [boLoc.q, boLoc.type, boLoc.levelId, boLoc.conNo].filter(Boolean).length;

  return (
    <div className="space-y-3" data-testid="customer-list">
      <PageHeader
        title={t("title")}
        description={t("profiles", { total: money(trang.total) })}
        labels={{ breadcrumb: tPage("breadcrumb"), back: tPage("back") }}
        actions={
          <Button asChild variant="secondary">
            <Link href={`/${business}/settings/staff`}>{t("staffLink")}</Link>
          </Button>
        }
      />

      <PageTabs
        items={tabs}
        value={boLoc.tab}
        renderLink={renderTabLink}
        labels={{ nav: t("tabs.nav") }}
      />

      {loi ? (
        <div className="space-y-2">
          <ErrorState title={t("loadError")} description={t("network")} />
          <Button asChild variant="secondary">
            <Link href={link({ page: boLoc.page })}>{tCommon("retry")}</Link>
          </Button>
        </div>
      ) : (
        <>
          <CustomerFilterForm
            action={`/${business}/customer/list`}
            q={boLoc.q}
            tab={boLoc.tab}
            type={boLoc.type}
            levelId={boLoc.levelId}
            conNo={boLoc.conNo}
            levels={caps}
            appliedCount={appliedCount}
            resetHref={`/${business}/customer/list`}
          />

          <CustomerListTable
            business={business}
            rows={trang.items}
            levels={caps}
            filters={{
              q: boLoc.q,
              tab: boLoc.tab,
              type: boLoc.type,
              levelId: boLoc.levelId,
              conNo: boLoc.conNo,
            }}
            page={boLoc.page}
            total={trang.total}
          />
        </>
      )}
    </div>
  );
}
