import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { dateOnly, dateTimeDMY } from "@ecommerce/ui/lib/format";

import type { BaoCaoDoanhThuDto } from "@/lib/report";

/**
 * **Độ tươi số liệu** (`REP-002` §10, TC-43): "đang xem bản nào" và "bản đó tính lúc nào" là hai thông tin
 * độc lập. Cảnh báo *số cũ* chỉ theo `isStale` của server (`D-686`), FE không tự so ngưỡng.
 */
export function RevenueFreshness({
  data,
}: {
  data: Pick<BaoCaoDoanhThuDto, "ngayTongHopMoiNhat" | "asOfUtc" | "isStale"> | null;
}) {
  const t = useTranslations("common.reports.revenue.freshness");

  const cau = [
    data?.ngayTongHopMoiNhat ? t("upTo", { date: dateOnly(data.ngayTongHopMoiNhat) }) : "",
    data?.asOfUtc ? t("asOf", { time: dateTimeDMY(data.asOfUtc) }) : "",
  ].filter(Boolean);

  return (
    <>
      {cau.length > 0 ? (
        <div data-testid="report-freshness" className="text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
          {cau.join(" · ")}
        </div>
      ) : null}
      {data?.isStale === true ? (
        <Alert tone="warning" title={t("staleTitle")}>
          {t("staleBody")}
        </Alert>
      ) : null}
    </>
  );
}
