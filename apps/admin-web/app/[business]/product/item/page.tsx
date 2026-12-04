import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Button } from "@ecommerce/ui/primitives/Button";
import { EmptyState } from "@ecommerce/ui/patterns/EmptyState";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";
import { PageTabs, type PageTabsItem, type PageTabsRenderProps } from "@ecommerce/ui/patterns/PageTabs";

import { ApiError, apiGet } from "@/lib/api";
import { ProductFilterForm } from "@/components/product/ProductFilterForm";
import { ProductListTable, type ProductRow } from "@/components/product/ProductListTable";

type ProductPage = { items: ProductRow[]; total: number; page: number; pageSize: number };

/**
 * **Màn danh sách sản phẩm** (`/{business}/product/item`).
 *
 * 🔒 `UI-49`/`U49-2` (`docs/ui/09-chuyen-dot-2.md` §3.5, BR-03/BR-04/BR-05/BR-10): chỉ đổi **lớp trình bày**
 *    sang `PageHeader`/`PageTabs`/`ProductFilterForm`/`ProductListTable`/`EmptyState`/`ErrorState`; giữ nguyên
 *    `q,status,page`, `pageSize=20`, `GET /api/v1/products`, 8 cột và `tbody tr` lọc theo text.
 * 📌 Tổng số và phân trang vẫn do server trả; FE **không** đếm lại.
 */
export default async function ProductListPage({
  params,
  searchParams,
}: {
  params: Promise<{ business: string }>;
  searchParams: Promise<{ q?: string; status?: string; page?: string }>;
}) {
  const { business } = await params;
  const sp = await searchParams;
  const t = await getTranslations("common.products");
  const tc = await getTranslations("common");
  const tp = await getTranslations("common.pageHeader");

  const q = sp.q ?? "";
  const status = sp.status ?? "";
  const page = Math.max(1, Number(sp.page ?? "1") || 1);
  const pageSize = 20;

  const query = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
  if (q) query.set("q", q);
  if (status) query.set("status", status);

  let data: ProductPage = { items: [], total: 0, page, pageSize };
  let error: string | null = null;

  try {
    data = await apiGet<ProductPage>(`/api/v1/products?${query.toString()}`);
  } catch (e) {
    // Hiện **mã lỗi** (`HTTP · eCommerce:…`) chứ không chỉ "403".
    error =
      e instanceof ApiError
        ? e.code
          ? `${e.status} · ${e.code}`
          : `${e.status}`
        : tc("error");
  }

  const tabs: PageTabsItem[] = [
    { key: "", label: t("list.all") },
    { key: "Published", label: t("list.published") },
    { key: "Draft", label: t("list.draft") },
    { key: "Unpublished", label: t("list.unpublished") },
  ].map((tab) => {
    const params = new URLSearchParams();
    if (q) params.set("q", q);
    if (tab.key) params.set("status", tab.key);
    const qs = params.toString();
    return {
      value: tab.key,
      label: tab.label,
      // Badge chỉ ở tab "Tất cả" (đúng Nhanh) — các tab trạng thái không đếm.
      count: tab.key === "" ? data.total : undefined,
      href: `/${business}/product/item${qs ? `?${qs}` : ""}`,
    };
  });

  const renderTabLink = (_item: PageTabsItem, props: PageTabsRenderProps) => (
    <Link href={props.href} className={props.className} aria-current={props["aria-current"]}>
      {props.children}
    </Link>
  );

  const appliedCount = [q, status].filter(Boolean).length;
  const filtered = appliedCount > 0;
  const resetHref = `/${business}/product/item`;

  const currentParams = new URLSearchParams();
  if (q) currentParams.set("q", q);
  if (status) currentParams.set("status", status);
  if (page > 1) currentParams.set("page", String(page));
  const currentQuery = currentParams.toString();
  const currentHref = `/${business}/product/item${currentQuery ? `?${currentQuery}` : ""}`;

  const shown =
    data.total === 0
      ? "0"
      : `${(page - 1) * pageSize + 1}–${Math.min(page * pageSize, data.total)}`;

  return (
    <div className="space-y-3" data-testid="product-list">
      <PageHeader
        title={t("list.title")}
        description={
          <span className="tabular">{t("list.total", { shown, total: data.total })}</span>
        }
        labels={{ breadcrumb: tp("breadcrumb"), back: tp("back") }}
      />

      {/* 4 tab trạng thái — badge chỉ ở "Tất cả" */}
      <PageTabs
        items={tabs}
        value={status}
        renderLink={renderTabLink}
        labels={{ nav: t("list.tabsNav") }}
      />

      <ProductFilterForm
        action={`/${business}/product/item`}
        q={q}
        status={status}
        appliedCount={appliedCount}
        resetHref={resetHref}
      />

      {error ? (
        <div className="space-y-2">
          <ErrorState title={t("list.loadError", { code: error })} code={error} />
          <Button asChild variant="secondary">
            <Link href={currentHref}>{tc("retry")}</Link>
          </Button>
        </div>
      ) : data.items.length === 0 ? (
        filtered ? (
          <EmptyState
            title={t("list.emptyFiltered")}
            action={
              <Button asChild variant="ghost">
                <Link href={resetHref}>{t("list.reset")}</Link>
              </Button>
            }
          />
        ) : (
          <EmptyState title={t("list.empty")} />
        )
      ) : (
        <ProductListTable
          business={business}
          rows={data.items}
          q={q}
          status={status}
          page={page}
          total={data.total}
          pageSize={pageSize}
        />
      )}
    </div>
  );
}
