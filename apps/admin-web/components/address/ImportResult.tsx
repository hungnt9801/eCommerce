"use client";

import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { DescriptionItem, DescriptionList } from "@ecommerce/ui/primitives/DescriptionList";

import { type UnitMappingImportDto } from "@/lib/address";
import { dateTime, int } from "@/lib/format";

const SO_DEM = [
  "soNhomMoi",
  "soNhomThayThe",
  "soNhomGiuNguyen",
  "soDongThem",
  "soDongNgungHieuLuc",
  "soDongKhongConHieuLuc",
] as const;

/** Số đếm của lô vừa nạp (hoặc lô cũ được trả lại khi nạp trùng tệp — `D-100`). */
export function ImportResult({ lo }: { lo: UnitMappingImportDto }) {
  const t = useTranslations("common.addressMapping.result");
  const khongHieuLuc = lo.soDongKhongConHieuLuc ?? 0;

  return (
    <div className="space-y-2" data-testid="mapping-import-result">
      <Alert tone="success">{t("done", { source: lo.sourceName ?? "", at: dateTime(lo.importedAtUtc) })}</Alert>
      {khongHieuLuc > 0 ? <Alert tone="warning">{t("inactiveRows", { count: int(khongHieuLuc) })}</Alert> : null}
      <DescriptionList columns={3}>
        {SO_DEM.map((key) => (
          <DescriptionItem key={key} term={t(key)} numeric>
            {int(lo[key] ?? 0)}
          </DescriptionItem>
        ))}
      </DescriptionList>
    </div>
  );
}
