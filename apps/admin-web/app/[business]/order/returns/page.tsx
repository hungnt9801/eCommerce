import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { EmptyState } from "@ecommerce/ui/patterns/EmptyState";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";

import { apiGet } from "@/lib/api";
import { dateOnly, vnDateToUtcIso } from "@/lib/format";
import { toPage, type Page } from "@/lib/order";
import {
  RETURN_API,
  RETURN_AXIS_VALUES,
  RETURN_PAGE_SIZE,
  appliedReturnFilters,
  enumLabel,
  readReturnError,
  readReturnFilter,
  returnApiQuery,
  returnUrlParams,
  type OrderReturnDto,
  type ReturnError,
  type ReturnFilterKey,
} from "@/lib/order-return";
import { AddressPager } from "@/components/address/AddressPager";
import { ReturnFilterForm } from "@/components/order-return/ReturnFilterForm";
import { ReturnListTable } from "@/components/order-return/ReturnListTable";

/**
 * **DS phiếu trả** (`/{business}/order/returns`, `SAL-006` §10): lọc và phân trang ở server, ghi rõ bộ lọc
 * đang áp, không cộng tổng từ danh sách đã lọc.
 */
export default async function OrderReturnListPage({
  params,
  searchParams,
}: {
  params: Promise<{ business: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { business } = await params;
  const filter = readReturnFilter(await searchParams);
  const t = await getTranslations("common.orderReturns");
  const tc = await getTranslations("common");
  const tp = await getTranslations("common.pageHeader");
  const basePath = `/${business}/order/returns`;
  const urlParams = returnUrlParams(filter);

  let trang: Page<OrderReturnDto> | null = null;
  let loi: ReturnError | null = null;

  try {
    trang = toPage<OrderReturnDto>(
      await apiGet<{ items?: OrderReturnDto[] | null; totalCount?: number }>(`${RETURN_API}?${returnApiQuery(filter)}`),
    );
  } catch (e) {
    loi = readReturnError(e);
  }

  const applied = appliedReturnFilters(filter);
  const filterText = (key: ReturnFilterKey, value: string): string => {
    if (key === "orderId") return `${t("fields.order")}: ${value.slice(0, 8)}`;
    if (key === "from" || key === "to") return `${t(`filters.${key}`)}: ${dateOnly(vnDateToUtcIso(value))}`;
    return `${t(`axis.${key}`)}: ${enumLabel(t, key, RETURN_AXIS_VALUES[key], value)}`;
  };
  const clearLink = (
    <Button asChild variant="ghost">
      <Link href={basePath}>{tc("dataTable.clearFilters")}</Link>
    </Button>
  );

  return (
    <div className="space-y-3" data-testid="return-list">
      <PageHeader
        title={t("list.title")}
        description={trang ? t("list.total", { total: String(trang.total) }) : undefined}
        labels={{ breadcrumb: tp("breadcrumb"), back: tp("back") }}
      />

      <ReturnFilterForm action={basePath} filter={filter} />

      <p className="text-[12px]" style={{ color: "var(--text-muted-strong)" }} data-testid="return-applied-filters">
        {applied.length > 0
          ? t("list.applied", { filters: applied.map((f) => filterText(f.key, f.value)).join(" · ") })
          : t("list.noFilter")}
      </p>

      {loi?.kind === "denied" ? (
        <Alert tone="info" data-testid="return-view-denied">
          {t("viewDenied")}
        </Alert>
      ) : loi?.kind === "invalid" ? (
        <div className="space-y-2" data-testid="return-filter-invalid">
          <Alert tone="warning" title={t("list.invalidFilter")}>
            {loi.message}
          </Alert>
          {clearLink}
        </div>
      ) : loi ? (
        <div className="space-y-2" data-testid="return-list-error">
          <ErrorState
            title={t("list.loadError")}
            description={loi.message ?? t("network")}
            code={loi.code ?? (loi.status ? `HTTP ${loi.status}` : undefined)}
          />
          <Button asChild variant="secondary">
            <Link href={`${basePath}?${new URLSearchParams({ ...urlParams, page: String(filter.page) })}`}>
              {tc("retry")}
            </Link>
          </Button>
        </div>
      ) : trang && trang.items.length === 0 ? (
        <div data-testid="return-empty">
          {applied.length > 0 || filter.page > 1 ? (
            <EmptyState title={t("list.emptyFiltered")} action={clearLink} />
          ) : (
            <EmptyState title={t("list.empty")} description={t("list.emptyHint")} />
          )}
        </div>
      ) : trang ? (
        <ReturnListTable business={business} rows={trang.items} />
      ) : null}

      {trang ? (
        <AddressPager
          basePath={basePath}
          params={urlParams}
          page={filter.page}
          total={trang.total}
          pageSize={RETURN_PAGE_SIZE}
        />
      ) : null}
    </div>
  );
}
