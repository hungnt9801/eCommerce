import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { Input } from "@ecommerce/ui/primitives/Input";
import { EmptyState } from "@ecommerce/ui/patterns/EmptyState";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";
import { Can } from "@ecommerce/ui/patterns/PermissionGate";

import { ApiError, apiGet, getGrantedPermissions } from "@/lib/api";
import { DUONG_DAN_API_VAN_DON, type ShippingPage } from "@/lib/shipping";
import { CO_TRANG_BANG_GIA, QUYEN_HANG_VAN_CHUYEN, type ShippingRateDto } from "@/lib/shipping-catalog";
import { AddressPager } from "@/components/address/AddressPager";
import { MaTraCuu } from "@/components/shipping/MaTraCuu";
import { RatesImportForm } from "@/components/shipping/RatesImportForm";
import { RatesTable } from "@/components/shipping/RatesTable";

const LABEL_STYLE = { color: "var(--text-muted-strong)" };

/**
 * **BẢNG GIÁ ƯỚC TÍNH** (`/{business}/shipping/rates`) — `SHP-001` §10 "Màn hình bảng giá ước tính".
 * 🟡 Cảnh báo CỐ ĐỊNH (ADR-04): chỉ để TẠM TÍNH, phí chốt là phí hãng báo — luôn hiện, kể cả khi bảng rỗng/lỗi.
 * Đọc `Rates.View`; nhập (`POST rates/import`) cần `Rates.Manage`. Lọc/phân trang qua URL (GET form).
 */
export default async function ShippingRatesPage({
  params,
  searchParams,
}: {
  params: Promise<{ business: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { business } = await params;
  const sp = await searchParams;
  const t = await getTranslations("common.shippingCatalog.rates");
  const tPage = await getTranslations("common.pageHeader");
  const tc = await getTranslations("common");
  const ts = await getTranslations("common.shipping");

  const mot = (k: string): string => (typeof sp[k] === "string" ? (sp[k] as string).trim() : "");
  const page = Math.max(1, Math.trunc(Number(mot("page"))) || 1);
  const loc = {
    providerCode: mot("providerCode"),
    fromProvinceCode: mot("fromProvinceCode"),
    toProvinceCode: mot("toProvinceCode"),
    effectiveOn: /^\d{4}-\d{2}-\d{2}$/.test(mot("effectiveOn")) ? mot("effectiveOn") : "",
  };
  const filtered = Object.values(loc).some(Boolean);
  const basePath = `/${business}/shipping/rates`;
  const urlParams: Record<string, string> = { ...loc, page: String(page) };

  const granted = await getGrantedPermissions([QUYEN_HANG_VAN_CHUYEN.ratesView, QUYEN_HANG_VAN_CHUYEN.ratesManage]);

  const header = (
    <>
      <PageHeader title={t("title")} labels={{ breadcrumb: tPage("breadcrumb"), back: tPage("back") }} />
      <Alert tone="warning" data-testid="rates-estimate-warning">
        {t("estimateWarning")}
      </Alert>
    </>
  );

  if (!granted.has(QUYEN_HANG_VAN_CHUYEN.ratesView)) {
    return (
      <div className="space-y-3" data-testid="shipping-rates">
        {header}
        <Alert tone="info" data-testid="rates-view-denied">
          {t("viewDenied")}
        </Alert>
      </div>
    );
  }

  const query = new URLSearchParams({ SkipCount: String((page - 1) * CO_TRANG_BANG_GIA), MaxResultCount: String(CO_TRANG_BANG_GIA) });
  if (loc.providerCode) query.set("ProviderCode", loc.providerCode);
  if (loc.fromProvinceCode) query.set("FromProvinceCode", loc.fromProvinceCode);
  if (loc.toProvinceCode) query.set("ToProvinceCode", loc.toProvinceCode);
  if (loc.effectiveOn) query.set("EffectiveOn", loc.effectiveOn);

  let trang: { items: ShippingRateDto[]; total: number } | null = null;
  let loi: { text: string; code: string | null; correlationId: string | null } | null = null;
  try {
    const kq = await apiGet<ShippingPage<ShippingRateDto>>(`${DUONG_DAN_API_VAN_DON}/rates?${query.toString()}`);
    if (!Array.isArray(kq?.items)) throw new Error("shape");
    trang = { items: kq.items, total: kq.totalCount ?? kq.items.length };
  } catch (e) {
    loi =
      e instanceof ApiError
        ? { text: e.message, code: e.code ?? `HTTP ${e.status}`, correlationId: e.correlationId }
        : { text: t("network"), code: null, correlationId: null };
  }

  const filterForm = (
    <form className="flex flex-wrap items-end gap-2" action={basePath} method="get" data-testid="rates-filter">
      {(
        [
          ["providerCode", "provider", 120, "text"],
          ["fromProvinceCode", "fromProvince", 120, "text"],
          ["toProvinceCode", "toProvince", 120, "text"],
          ["effectiveOn", "effectiveOn", 150, "date"],
        ] as const
      ).map(([name, nhan, rong, kieu]) => (
        <label key={name} className="block">
          <span className="text-[11px]" style={LABEL_STYLE}>
            {t(`filter.${nhan}`)}
          </span>
          <Input className="mt-0.5" style={{ width: rong }} type={kieu} name={name} defaultValue={loc[name]} maxLength={32} />
        </label>
      ))}
      <Button type="submit" variant="primary">
        {t("filter.submit")}
      </Button>
      {filtered ? (
        <Button asChild variant="ghost">
          <Link href={basePath}>{t("filter.reset")}</Link>
        </Button>
      ) : null}
    </form>
  );

  return (
    <div className="space-y-3" data-testid="shipping-rates">
      {header}

      <Can
        permission={QUYEN_HANG_VAN_CHUYEN.ratesManage}
        granted={granted}
        fallback={<Alert tone="info">{t("import.denied")}</Alert>}
      >
        <RatesImportForm defaultProvider={loc.providerCode || "ghn"} />
      </Can>

      <Card as="section" className="space-y-2">
        {filterForm}
        {loi ? (
          <div className="space-y-2" data-testid="rates-error">
            <ErrorState title={t("loadError")} description={loi.text} code={loi.code ?? undefined} />
            <MaTraCuu
              label={loi.correlationId ? ts("errors.correlation", { id: loi.correlationId }) : null}
              testId="rates-error-correlation"
            />
            <Button asChild variant="secondary">
              <Link href={`${basePath}?${new URLSearchParams(urlParams).toString()}`} data-testid="rates-retry">
                {tc("retry")}
              </Link>
            </Button>
          </div>
        ) : trang && trang.items.length === 0 ? (
          <div data-testid="rates-empty">
            <EmptyState
              title={filtered ? t("empty.filtered") : t("empty.title")}
              description={filtered ? undefined : t("empty.description")}
            />
          </div>
        ) : trang ? (
          <>
            <RatesTable items={trang.items} filtered={filtered} />
            <AddressPager
              basePath={basePath}
              params={urlParams}
              page={page}
              total={trang.total}
              pageSize={CO_TRANG_BANG_GIA}
            />
          </>
        ) : null}
      </Card>
    </div>
  );
}
