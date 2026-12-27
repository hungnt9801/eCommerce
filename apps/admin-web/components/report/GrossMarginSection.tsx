import Link from "next/link";
import { getTranslations } from "next-intl/server";
import { Button } from "@ecommerce/ui/primitives/Button";
import { ErrorState } from "@ecommerce/ui/patterns/ErrorState";

import { GrossMarginView } from "@/components/report/GrossMarginView";
import { ApiError, apiGet } from "@/lib/api";
import { csvFileName, grossMarginQuery, type GrossMarginReportDto, type KyBaoCao } from "@/lib/report";

/** `status · mã lỗi` (hoặc thông điệp) của một lời gọi API hỏng. */
export function moTaLoi(e: unknown, khongGoiDuoc: string): string {
  return e instanceof ApiError ? `${e.status} · ${e.code ?? e.message}` : khongGoiDuoc;
}

/**
 * **Tải vùng lãi gộp** (`GET /api/v1/reports/gross-margin`). Page chỉ dựng component này khi người dùng có
 * `Reports.GrossMargin` (`D-568`). Lỗi được giữ trong vùng này, không ném lên trang.
 */
export async function GrossMarginSection({
  ky,
  sku,
  trang,
  homNay,
  basePath,
  params,
}: {
  ky: KyBaoCao;
  sku: string;
  trang: number;
  homNay: string;
  basePath: string;
  /** Tham số lọc hiện tại của trang (giữ lại khi phân trang, lọc SKU, thử lại). */
  params: Record<string, string>;
}) {
  const t = await getTranslations("common");

  let bc: GrossMarginReportDto;
  try {
    bc = await apiGet<GrossMarginReportDto>(`/api/v1/reports/gross-margin?${grossMarginQuery(ky, sku, trang)}`);
  } catch (e) {
    const retry = new URLSearchParams(Object.entries(params).filter(([, v]) => v));
    if (trang > 1) retry.set("skuPage", String(trang));

    return (
      <div data-testid="report-gross-margin" className="space-y-2">
        <ErrorState
          title={t("reports.revenue.grossMargin.loadErrorTitle")}
          description={t("reports.revenue.grossMargin.loadErrorDescription", {
            code: moTaLoi(e, t("reports.revenue.apiUnavailable")),
          })}
        />
        <Button asChild variant="secondary">
          <Link href={`${basePath}?${retry.toString()}`}>{t("retry")}</Link>
        </Button>
      </div>
    );
  }

  return (
    <GrossMarginView
      data={bc}
      sku={sku}
      trang={trang}
      homNay={homNay}
      basePath={basePath}
      params={params}
      fileName={csvFileName("lai-gop", ky)}
    />
  );
}
