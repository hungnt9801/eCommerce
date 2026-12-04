"use client";

import { useTranslations } from "next-intl";
import { ExportButton, type ExportButtonColumn } from "@ecommerce/ui/patterns/ExportButton";

import { buildCsv } from "@/lib/report";

/**
 * **Nút xuất CSV** (`D-36`, `UI-49` BR-12) — **adapter mỏng trên `ExportButton`**.
 *
 * 🔒 Giữ **nguyên** tên/export/props `{fileName, headers, rows, label?}` và hành vi CSV:
 *    `buildCsv` ở `@/lib/report` (BOM UTF-8 + `;` + CRLF) để Excel bản Việt đọc đúng dấu.
 *    Cột của `ExportButton` sinh từ `headers`, `csvValue = row[i]` — bảng và CSV vẫn cùng
 *    một nguồn nhãn nên không thể lệch.
 */
export function ExportCsvButton({
  fileName,
  headers,
  rows,
  label,
}: {
  fileName: string;
  headers: string[];
  rows: string[][];
  label?: string;
}) {
  const t = useTranslations("common.reports.revenue");
  const nhan = label ?? t("export");

  const columns: ExportButtonColumn<string[]>[] = headers.map((header, index) => ({
    key: `col-${index}`,
    label: header,
    csvValue: (row) => row[index] ?? "",
  }));

  const xuat = (): void => {
    const blob = new Blob([buildCsv(headers, rows)], { type: "text/csv;charset=utf-8" });
    const url = URL.createObjectURL(blob);

    const a = document.createElement("a");
    a.href = url;
    a.download = fileName;
    a.rel = "noopener";
    a.style.display = "none";
    document.body.appendChild(a);
    a.click();
    a.remove();

    URL.revokeObjectURL(url);
  };

  return (
    <ExportButton<string[]>
      columns={columns}
      rows={rows}
      filename={fileName}
      labels={{
        export: nhan,
        exporting: t("exporting"),
        empty: t("exportEmpty"),
        scopeHint: (count) => t("exportScopeHint", { count: String(count) }),
        error: t("exportError"),
      }}
      onExport={xuat}
    />
  );
}
