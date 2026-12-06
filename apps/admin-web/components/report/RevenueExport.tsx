"use client";

import { useTranslations } from "next-intl";

import { ExportCsvButton } from "@/components/report/ExportCsvButton";

/**
 * **Nút xuất CSV của Báo cáo doanh thu** (`UI-49` §3.6, BR-05/BR-12) — wrapper `"use client"`
 * để nhãn (và nhãn của `ExportButton`) đọc qua `next-intl`, không truyền hàm từ page server.
 *
 * `ExportCsvButton` bên dưới chỉ còn là adapter mỏng trên `ExportButton`, giữ nguyên props
 * `{fileName, headers, rows, label?}` và định dạng CSV `buildCsv` (BOM + `;` + CRLF, `D-36`).
 */
export function RevenueExport({
  fileName,
  headers,
  rows,
}: {
  fileName: string;
  headers: string[];
  rows: string[][];
}) {
  const t = useTranslations("common.reports.revenue");
  return <ExportCsvButton fileName={fileName} headers={headers} rows={rows} label={t("export")} />;
}
