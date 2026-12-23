import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { EmptyState } from "@ecommerce/ui/patterns/EmptyState";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";

import { ApiError, apiGet, getGrantedPermissions } from "@/lib/api";
import { CO_TRANG_LECH, LOAI_LECH_COD, QUYEN_COD, traVanDon, type DiscrepancyDto } from "@/lib/cod";
import { DUONG_DAN_API_VAN_DON, QUYEN_VAN_DON, type ShipmentDto, type ShippingPage } from "@/lib/shipping";
import { AddressPager } from "@/components/address/AddressPager";
import { DiscrepancyTable } from "@/components/shipping/DiscrepancyTable";
import { MaTraCuu } from "@/components/shipping/MaTraCuu";

const LABEL_STYLE = { color: "var(--text-muted-strong)" };
const SELECT_STYLE = { borderColor: "var(--border-strong)", background: "var(--surface-card)", color: "var(--text)" };

/**
 * **LỆCH TIỀN COD** (`/{business}/shipping/discrepancies`) — `SHP-003` §10, route của `SHP-002`
 * (`GET /api/v1/shipping/discrepancies`, mới nhất trước). Lọc theo loại + đã/chưa xử lý qua URL (GET form).
 * loading = `loading.tsx` · empty (không có dòng lệch — KHÔNG phải lỗi) · error (`ErrorState` + mã + thử lại).
 */
export default async function ShippingDiscrepanciesPage({
  params,
  searchParams,
}: {
  params: Promise<{ business: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { business } = await params;
  const sp = await searchParams;
  const t = await getTranslations("common.cod");
  const tPage = await getTranslations("common.pageHeader");
  const tc = await getTranslations("common");

  const mot = (k: string): string => (typeof sp[k] === "string" ? (sp[k] as string) : "");
  const page = Math.max(1, Math.trunc(Number(mot("page"))) || 1);
  const kind = LOAI_LECH_COD.find((k) => String(k) === mot("kind")) ?? LOAI_LECH_COD[0];
  const trangThai = mot("resolved") === "true" || mot("resolved") === "all" ? mot("resolved") : "false";
  const basePath = `/${business}/shipping/discrepancies`;
  const urlParams: Record<string, string> = { kind: String(kind), resolved: trangThai, page: String(page) };

  const granted = await getGrantedPermissions([
    QUYEN_COD.discrepancyView,
    QUYEN_COD.discrepancyResolve,
    QUYEN_VAN_DON.view,
  ]);
  const header = <PageHeader title={t("discrepancy.title")} labels={{ breadcrumb: tPage("breadcrumb"), back: tPage("back") }} />;

  if (!granted.has(QUYEN_COD.discrepancyView)) {
    return (
      <div className="space-y-3" data-testid="shipping-discrepancies">
        {header}
        <Alert tone="info" data-testid="discrepancies-view-denied">
          {t("discrepancy.viewDenied")}
        </Alert>
      </div>
    );
  }

  const query = new URLSearchParams({
    Kind: String(kind),
    SkipCount: String((page - 1) * CO_TRANG_LECH),
    MaxResultCount: String(CO_TRANG_LECH),
  });
  if (trangThai !== "all") query.set("Resolved", trangThai);

  let trang: { items: DiscrepancyDto[]; total: number } | null = null;
  let loi: { text: string; code: string | null; correlationId: string | null } | null = null;
  try {
    const kq = await apiGet<ShippingPage<DiscrepancyDto>>(`${DUONG_DAN_API_VAN_DON}/discrepancies?${query.toString()}`);
    if (!Array.isArray(kq?.items)) throw new Error("shape");
    trang = { items: kq.items, total: kq.totalCount ?? kq.items.length };
  } catch (e) {
    loi =
      e instanceof ApiError
        ? { text: e.message, code: e.code ?? `HTTP ${e.status}`, correlationId: e.correlationId }
        : { text: t("errors.network"), code: null, correlationId: null };
  }

  // `D-643` (2): mã vận đơn + liên kết đơn; đọc lỗi/thiếu quyền không làm sập bảng.
  const vanDon = await traVanDon(trang?.items ?? [], granted.has(QUYEN_VAN_DON.view), (id) =>
    apiGet<ShipmentDto>(`${DUONG_DAN_API_VAN_DON}/shipments/${encodeURIComponent(id)}`),
  );

  const boLoc = [
    {
      name: "kind",
      label: t("discrepancy.kind"),
      value: String(kind),
      options: LOAI_LECH_COD.map((k) => [String(k), t(`discrepancy.kinds.${k}`)]),
    },
    {
      name: "resolved",
      label: t("discrepancy.resolution"),
      value: trangThai,
      options: [
        ["false", t("discrepancy.open")],
        ["true", t("discrepancy.resolved")],
        ["all", t("discrepancy.all")],
      ],
    },
  ];

  return (
    <div className="space-y-3" data-testid="shipping-discrepancies">
      {header}
      <Card as="section" className="space-y-2">
        <form className="flex flex-wrap items-end gap-2" action={basePath} method="get" data-testid="discrepancies-filter">
          {boLoc.map((f) => (
            <label key={f.name} className="block">
              <span className="block text-[11px]" style={LABEL_STYLE}>
                {f.label}
              </span>
              <select name={f.name} defaultValue={f.value} className="mt-0.5 rounded border px-2 py-1" style={SELECT_STYLE}>
                {f.options.map(([v, l]) => (
                  <option key={v} value={v}>
                    {l}
                  </option>
                ))}
              </select>
            </label>
          ))}
          <Button type="submit" variant="primary">
            {t("discrepancy.filter")}
          </Button>
        </form>

        {loi ? (
          <div className="space-y-2" data-testid="discrepancies-error">
            <ErrorState title={t("discrepancy.loadError")} description={loi.text} code={loi.code ?? undefined} />
            <MaTraCuu
              label={loi.correlationId ? t("errors.correlation", { id: loi.correlationId }) : null}
              testId="discrepancies-error-correlation"
            />
            <Button asChild variant="secondary">
              <Link href={`${basePath}?${new URLSearchParams(urlParams).toString()}`} data-testid="discrepancies-retry">
                {tc("retry")}
              </Link>
            </Button>
          </div>
        ) : trang && trang.items.length === 0 ? (
          <div data-testid="discrepancies-empty">
            <EmptyState title={t("discrepancy.empty")} description={t("discrepancy.emptyHint")} />
          </div>
        ) : trang ? (
          <DiscrepancyTable
            items={trang.items}
            canResolve={granted.has(QUYEN_COD.discrepancyResolve)}
            vanDon={vanDon}
            business={business}
          />
        ) : null}
        {trang ? (
          <AddressPager basePath={basePath} params={urlParams} page={page} total={trang.total} pageSize={CO_TRANG_LECH} />
        ) : null}
      </Card>
    </div>
  );
}
