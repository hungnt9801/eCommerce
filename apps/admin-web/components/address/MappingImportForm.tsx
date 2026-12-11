"use client";

import { useRef, useState, type FormEvent } from "react";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card, CardTitle } from "@ecommerce/ui/primitives/Card";
import { DescriptionItem, DescriptionList } from "@ecommerce/ui/primitives/DescriptionList";
import { Dialog } from "@ecommerce/ui/primitives/Dialog";
import { Input } from "@ecommerce/ui/primitives/Input";
import { FormField } from "@ecommerce/ui/primitives/Label";

import {
  DO_DAI_CAN_CU,
  DO_DAI_TEN_NGUON,
  type ImportUnitMappingsDto,
  type LoiBieuMauNap,
  type UnitMappingImportDto,
  base64Cua,
  goiDiaChi,
  kiemBieuMauNap,
  sha256Hex,
} from "@/lib/address";
import { dateOnly, int } from "@/lib/format";
import { ImportResult } from "@/components/address/ImportResult";

type BanNhap = { than: ImportUnitMappingsDto; tenTep: string; kichThuoc: number };

/** Biểu mẫu nạp file ánh xạ + hộp thoại xác nhận hai bước. `FileSha256` tính ở client. */
export function MappingImportForm() {
  const t = useTranslations("common.addressMapping.import");
  const router = useRouter();
  const [sourceName, setSourceName] = useState("");
  const [legalBasis, setLegalBasis] = useState("");
  const [effectiveFrom, setEffectiveFrom] = useState("");
  const [tep, setTep] = useState<File | null>(null);
  const [loiO, setLoiO] = useState<LoiBieuMauNap>({});
  const [loi, setLoi] = useState<string | null>(null);
  const [banNhap, setBanNhap] = useState<BanNhap | null>(null);
  const [buoc, setBuoc] = useState<1 | 2>(1);
  const [dangDoc, setDangDoc] = useState(false);
  const [dangGui, setDangGui] = useState(false);
  const [ketQua, setKetQua] = useState<UnitMappingImportDto | null>(null);
  const sending = useRef(false);

  const thongDiepO = (key: keyof LoiBieuMauNap, max?: number) => {
    const loai = loiO[key];
    if (!loai) return undefined;
    return loai === "tooLong" ? t("tooLong", { max: String(max) }) : t("required");
  };

  async function xemLai(event: FormEvent) {
    event.preventDefault();
    if (sending.current) return;
    setLoi(null);
    setKetQua(null);

    const loiMoi = kiemBieuMauNap({ sourceName, legalBasis, effectiveFrom, tep });
    setLoiO(loiMoi);
    if (Object.keys(loiMoi).length > 0 || !tep) return;

    sending.current = true;
    setDangDoc(true);
    try {
      const noiDung = await tep.arrayBuffer();
      setBanNhap({
        than: {
          sourceName: sourceName.trim(),
          legalBasis: legalBasis.trim(),
          effectiveFrom,
          fileSha256: await sha256Hex(noiDung),
          contentBase64: base64Cua(noiDung),
        },
        tenTep: tep.name,
        kichThuoc: tep.size,
      });
      setBuoc(1);
    } catch {
      setLoi(t("readError"));
    } finally {
      sending.current = false;
      setDangDoc(false);
    }
  }

  async function nap() {
    if (sending.current || !banNhap) return;
    sending.current = true;
    setDangGui(true);

    const kq = await goiDiaChi<UnitMappingImportDto>("import-unit-mappings", banNhap.than);

    sending.current = false;
    setDangGui(false);
    setBanNhap(null);

    if (kq.ok) {
      setKetQua(kq.data);
    } else {
      setLoi(kq.mang ? t("network") : [kq.code, kq.message].filter(Boolean).join(" — "));
    }
    // Lô bị chặn cũng được ghi lại ⇒ tải lại bảng lô trong mọi trường hợp.
    router.refresh();
  }

  function dong(open: boolean) {
    if (!open && !sending.current) setBanNhap(null);
  }

  return (
    <Card as="section" className="space-y-3">
      <CardTitle as="h2">{t("title")}</CardTitle>
      <Alert tone="info">{t("sameFileNote")}</Alert>

      <form className="grid gap-2 md:grid-cols-2" onSubmit={(event) => void xemLai(event)} noValidate>
        <FormField label={t("sourceName")} htmlFor="mapping-source" required error={thongDiepO("sourceName", DO_DAI_TEN_NGUON)}>
          <Input id="mapping-source" value={sourceName} onChange={(e) => setSourceName(e.target.value)} />
        </FormField>
        <FormField label={t("legalBasis")} htmlFor="mapping-legal" required error={thongDiepO("legalBasis", DO_DAI_CAN_CU)}>
          <Input id="mapping-legal" value={legalBasis} onChange={(e) => setLegalBasis(e.target.value)} />
        </FormField>
        <FormField label={t("effectiveFrom")} htmlFor="mapping-effective" required error={thongDiepO("effectiveFrom")}>
          <Input id="mapping-effective" type="date" value={effectiveFrom} onChange={(e) => setEffectiveFrom(e.target.value)} />
        </FormField>
        <FormField label={t("file")} htmlFor="mapping-file" required hint={t("fileHint")} error={thongDiepO("file")}>
          <Input
            id="mapping-file"
            type="file"
            accept=".csv,text/csv"
            onChange={(e) => setTep(e.target.files?.[0] ?? null)}
          />
        </FormField>
        <div className="md:col-span-2">
          <Button type="submit" variant="primary" loading={dangDoc} disabled={dangDoc || dangGui} labels={{ loading: t("reading") }}>
            {t("submit")}
          </Button>
        </div>
      </form>

      {loi ? <Alert tone="danger">{loi}</Alert> : null}
      {ketQua ? <ImportResult lo={ketQua} /> : null}

      <Dialog
        open={banNhap !== null}
        onOpenChange={dong}
        dismissible={!dangGui}
        title={buoc === 1 ? t("step1Title") : t("step2Title")}
        description={buoc === 1 ? t("step1Description") : t("step2Description")}
        labels={{ close: t("close") }}
        footer={
          buoc === 1 ? (
            <>
              <Button type="button" variant="secondary" onClick={() => dong(false)}>
                {t("cancel")}
              </Button>
              <Button type="button" variant="primary" onClick={() => setBuoc(2)}>
                {t("next")}
              </Button>
            </>
          ) : (
            <>
              <Button type="button" variant="secondary" disabled={dangGui} onClick={() => setBuoc(1)}>
                {t("back")}
              </Button>
              <Button
                type="button"
                variant="danger"
                loading={dangGui}
                disabled={dangGui}
                labels={{ loading: t("submitting") }}
                onClick={() => void nap()}
              >
                {t("confirm")}
              </Button>
            </>
          )
        }
      >
        {banNhap && buoc === 1 ? (
          <DescriptionList>
            <DescriptionItem term={t("sourceName")}>{banNhap.than.sourceName}</DescriptionItem>
            <DescriptionItem term={t("legalBasis")}>{banNhap.than.legalBasis}</DescriptionItem>
            <DescriptionItem term={t("effectiveFrom")}>{dateOnly(banNhap.than.effectiveFrom)}</DescriptionItem>
            <DescriptionItem term={t("file")}>
              {banNhap.tenTep} ({t("bytes", { count: int(banNhap.kichThuoc) })})
            </DescriptionItem>
            <DescriptionItem term={t("sha256")}>
              <span className="break-all font-mono text-[11px]">{banNhap.than.fileSha256}</span>
            </DescriptionItem>
          </DescriptionList>
        ) : (
          <Alert tone="warning">{t("sameFileNote")}</Alert>
        )}
      </Dialog>
    </Card>
  );
}
