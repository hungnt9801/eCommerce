import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card, CardTitle } from "@ecommerce/ui/primitives/Card";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";
import { PageHeader } from "@ecommerce/ui/patterns/PageHeader";
import { Can } from "@ecommerce/ui/patterns/PermissionGate";

import {
  CO_TRANG,
  DUONG_DAN_API,
  QUYEN_DIA_CHI,
  type AddressMappingDto,
  type UnitMappingImportDto,
  taiTrang,
} from "@/lib/address";
import { apiGet, getGrantedPermissions } from "@/lib/api";
import { AddressPager } from "@/components/address/AddressPager";
import { MappingFilterForm } from "@/components/address/MappingFilterForm";
import { MappingImportForm } from "@/components/address/MappingImportForm";
import { ImportsTable, MappingsTable } from "@/components/address/MappingTables";

/**
 * **NẠP FILE ÁNH XẠ** (`/{business}/address/mapping`) — `ADDR-003` §10.3, host.
 * Nạp cần `Addresses.UnitMapping.Import`; hai bảng cần `Addresses.Mapping.View` (API kiểm, `403` ⇒ báo không có
 * quyền). "Xem trước số địa chỉ phải soát lại" hoãn (`D-459`).
 */
export default async function AddressMappingPage({
  params,
  searchParams,
}: {
  params: Promise<{ business: string }>;
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const { business } = await params;
  const sp = await searchParams;
  const t = await getTranslations("common.addressMapping");
  const tPage = await getTranslations("common.pageHeader");
  const tCommon = await getTranslations("common");

  const mot = (k: string): string => (typeof sp[k] === "string" ? (sp[k] as string).trim() : "");
  const soTrang = (k: string) => Math.max(1, Math.trunc(Number(mot(k))) || 1);
  const page = soTrang("page");
  const mpage = soTrang("mpage");
  const loc = {
    fromSchemaVersion: mot("fromSchemaVersion"),
    toSchemaVersion: mot("toSchemaVersion"),
    fromLevel: mot("fromLevel"),
    fromCode: mot("fromCode"),
    includeInactive: mot("includeInactive") === "true" ? "true" : "",
  };
  const basePath = `/${business}/address/mapping`;
  const filtered = Object.values(loc).some(Boolean);

  const mappingQuery = new URLSearchParams({ page: String(mpage), pageSize: String(CO_TRANG) });
  for (const [key, value] of Object.entries(loc)) {
    if (value) mappingQuery.set(key, value);
  }

  const [granted, lo, dong] = await Promise.all([
    getGrantedPermissions([QUYEN_DIA_CHI.unitMappingImport]),
    taiTrang<UnitMappingImportDto>(() =>
      apiGet(`${DUONG_DAN_API}/unit-mapping-imports?page=${page}&pageSize=${CO_TRANG}`),
    ),
    taiTrang<AddressMappingDto>(() => apiGet(`${DUONG_DAN_API}/mappings?${mappingQuery.toString()}`)),
  ]);

  const urlParams: Record<string, string> = { ...loc, page: String(page), mpage: String(mpage) };
  const retryHref = `${basePath}?${new URLSearchParams(urlParams).toString()}`;

  const khoiLoi = (chiTiet: string | null) => (
    <div className="space-y-2">
      <ErrorState title={t("loadError")} description={chiTiet ?? t("network")} />
      <Button asChild variant="secondary">
        <Link href={retryHref}>{tCommon("retry")}</Link>
      </Button>
    </div>
  );

  return (
    <div className="space-y-3" data-testid="address-mapping">
      <PageHeader title={t("title")} labels={{ breadcrumb: tPage("breadcrumb"), back: tPage("back") }} />

      <Can
        permission={QUYEN_DIA_CHI.unitMappingImport}
        granted={granted}
        fallback={<Alert tone="info">{t("importDenied")}</Alert>}
      >
        <MappingImportForm />
      </Can>

      <Card as="section" className="space-y-2">
        <CardTitle as="h2">{t("imports.caption")}</CardTitle>
        {lo.loai === "tuChoi" ? (
          <Alert tone="info">{t("viewDenied")}</Alert>
        ) : lo.loai === "loi" ? (
          khoiLoi(lo.chiTiet)
        ) : (
          <>
            <ImportsTable items={lo.trang.items} />
            <AddressPager
              basePath={basePath}
              params={urlParams}
              page={page}
              total={lo.trang.total}
              pageSize={lo.trang.pageSize}
            />
          </>
        )}
      </Card>

      <Card as="section" className="space-y-2">
        <CardTitle as="h2">{t("mappings.caption")}</CardTitle>
        {dong.loai === "tuChoi" ? (
          <Alert tone="info">{t("viewDenied")}</Alert>
        ) : (
          <>
            <MappingFilterForm
              action={basePath}
              fromSchemaVersion={loc.fromSchemaVersion}
              toSchemaVersion={loc.toSchemaVersion}
              fromLevel={loc.fromLevel}
              fromCode={loc.fromCode}
              includeInactive={loc.includeInactive === "true"}
              filtered={filtered}
            />
            {dong.loai === "loi" ? (
              khoiLoi(dong.chiTiet)
            ) : (
              <>
                <MappingsTable items={dong.trang.items} filtered={filtered} />
                <AddressPager
                  basePath={basePath}
                  params={urlParams}
                  pageParam="mpage"
                  page={mpage}
                  total={dong.trang.total}
                  pageSize={dong.trang.pageSize}
                />
              </>
            )}
          </>
        )}
      </Card>
    </div>
  );
}
