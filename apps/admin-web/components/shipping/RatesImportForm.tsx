"use client";

import { useRef, useState, type FormEvent } from "react";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card, CardTitle } from "@ecommerce/ui/primitives/Card";
import { Input } from "@ecommerce/ui/primitives/Input";
import { FormField } from "@ecommerce/ui/primitives/Label";

import { int } from "@/lib/format";
import {
  COT_CSV_BANG_GIA,
  docCsvBangGia,
  guiNhapBangGia,
  type ImportShippingRatesResultDto,
  type KetQuaDocCsv,
} from "@/lib/shipping-catalog";
import { MaTraCuu } from "./MaTraCuu";
import { thongDiepLoiCatalog, type LoiCatalog } from "./catalogShared";

const TOI_DA_LOI_HIEN = 10;

/**
 * **Nhập bảng giá** (`POST rates/import`, quyền `Rates.Manage`): tệp CSV → `rows` JSON. Hai lớp kiểm: client đọc/kiểm kiểu
 * từng dòng (báo theo dòng + trường), server kiểm lại (dịch vụ có thật, khung vô lý — all-or-nothing). Nhập **idempotent**
 * theo hash nội dung (server): nhập lại cùng tệp ⇒ `alreadyImported`, 0 dòng ghi thêm. 🔒 Chống bấm lặp: `disabled` + single-flight.
 */
export function RatesImportForm({ defaultProvider }: { defaultProvider: string }) {
  const router = useRouter();
  const t = useTranslations("common.shippingCatalog.rates.import");
  const ts = useTranslations("common.shipping");
  const dash = useTranslations("common")("notAvailable");

  const [provider, setProvider] = useState(defaultProvider);
  const [tep, setTep] = useState<File | null>(null);
  const [doc, setDoc] = useState<KetQuaDocCsv | null>(null);
  const [daCham, setDaCham] = useState(false);
  const [dangGoi, setDangGoi] = useState(false);
  const [loi, setLoi] = useState<LoiCatalog | null>(null);
  const [ketQua, setKetQua] = useState<ImportShippingRatesResultDto | null>(null);
  const baoDangGoi = useRef(false);

  const thieuHang = provider.trim().length === 0;

  async function chonTep(f: File | null) {
    setTep(f);
    setKetQua(null);
    setLoi(null);
    setDoc(f ? docCsvBangGia(await f.text()) : null);
  }

  async function nhap(event: FormEvent) {
    event.preventDefault();
    setDaCham(true);
    if (baoDangGoi.current || thieuHang || !doc || doc.loiTep || doc.loi.length > 0 || doc.rows.length === 0) return;
    baoDangGoi.current = true;
    setDangGoi(true);
    setLoi(null);
    setKetQua(null);

    try {
      const kq = await guiNhapBangGia({ providerCode: provider.trim(), rows: doc.rows });
      if (kq.kieu === "loi") {
        setLoi(kq);
        return;
      }
      setKetQua(kq.du);
      router.refresh();
    } finally {
      baoDangGoi.current = false;
      setDangGoi(false);
    }
  }

  const coLoiDoc = doc !== null && (doc.loiTep !== null || doc.loi.length > 0);

  return (
    <Card as="section" className="space-y-3" data-testid="rates-import">
      <CardTitle as="h2">{t("title")}</CardTitle>
      <p className="text-[12px]" style={{ color: "var(--text-muted)" }}>
        {t("help", { columns: COT_CSV_BANG_GIA.join(", ") })}
      </p>

      <form className="space-y-2" onSubmit={(e) => void nhap(e)} noValidate>
        <div className="grid gap-2 md:grid-cols-2">
          <FormField
            label={t("provider")}
            htmlFor="rates-import-provider"
            required
            error={daCham && thieuHang ? t("required") : undefined}
          >
            <Input
              id="rates-import-provider"
              value={provider}
              maxLength={32}
              disabled={dangGoi}
              onChange={(e) => setProvider(e.target.value)}
              data-testid="rates-import-provider"
            />
          </FormField>
          <FormField
            label={t("file")}
            htmlFor="rates-import-file"
            required
            error={daCham && !tep ? t("required") : undefined}
          >
            <Input
              id="rates-import-file"
              type="file"
              accept=".csv,text/csv"
              disabled={dangGoi}
              onChange={(e) => void chonTep(e.target.files?.[0] ?? null)}
              data-testid="rates-import-file"
            />
          </FormField>
        </div>

        {doc && !coLoiDoc && (
          <Alert tone="info" data-testid="rates-import-preview">
            {t("preview", { n: int(doc.rows.length) })}
          </Alert>
        )}
        {doc?.loiTep && (
          <Alert tone="danger" data-testid="rates-import-file-error">
            {t(`fileErrors.${doc.loiTep}`)}
          </Alert>
        )}
        {doc && doc.loi.length > 0 && (
          <Alert tone="danger" data-testid="rates-import-row-errors">
            <div>{t("rowErrors", { n: int(doc.loi.length) })}</div>
            <ul className="list-disc pl-4 text-[12px]">
              {doc.loi.slice(0, TOI_DA_LOI_HIEN).map((l) => (
                <li key={`${l.dong}-${l.truong}`}>{t("rowError", { line: l.dong, field: l.truong, kind: t(`kinds.${l.loai}`) })}</li>
              ))}
            </ul>
          </Alert>
        )}

        <Button
          type="submit"
          variant="primary"
          disabled={dangGoi || coLoiDoc}
          loading={dangGoi}
          labels={{ loading: t("importing") }}
          data-testid="rates-import-submit"
        >
          {t("submit")}
        </Button>
      </form>

      {loi && (
        <Alert tone="danger" data-testid="rates-import-error">
          <div>{thongDiepLoiCatalog(ts, loi, dash)}</div>
          {loi.maLoi && <div className="tabular text-[11px]">{ts("errors.withCode", { code: loi.maLoi })}</div>}
          <MaTraCuu
            label={loi.correlationId ? ts("errors.correlation", { id: loi.correlationId }) : null}
            testId="rates-import-error-correlation"
          />
        </Alert>
      )}
      {ketQua && (
        <Alert tone="success" data-testid="rates-import-result">
          <div>
            {t("result", {
              total: int(ketQua.totalRows ?? 0),
              inserted: int(ketQua.inserted ?? 0),
              skipped: int(ketQua.skippedExisting ?? 0),
            })}
          </div>
          {ketQua.alreadyImported && <div className="text-[12px]">{t("alreadyImported")}</div>}
        </Alert>
      )}
    </Card>
  );
}
