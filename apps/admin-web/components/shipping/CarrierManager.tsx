"use client";

import { useRef, useState } from "react";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Badge } from "@ecommerce/ui/primitives/Badge";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Dialog } from "@ecommerce/ui/primitives/Dialog";
import { Input } from "@ecommerce/ui/primitives/Input";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Switch } from "@ecommerce/ui/primitives/Switch";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@ecommerce/ui/primitives/Select";
import { DataTable, type DataTableColumn } from "@ecommerce/ui/patterns/DataTable";

import {
  MO_HINH_DIA_CHI,
  guiCapNhatHang,
  khoiCauHinhHang,
  type CarrierAddressModel,
  type CarrierDto,
} from "@/lib/shipping-catalog";
import { MaTraCuu } from "./MaTraCuu";
import { thongDiepLoiCatalog, useNhanBang, type LoiCatalog } from "./catalogShared";

/**
 * **Bảng hãng + form sửa cấu hình** (SRS `SHP-001` §10 "Màn hình cấu hình hãng"). 🚨 BR-015: **không** có ô nhập/hiển thị
 * token/secret — `CarrierDto` không mang secret; cột "Khối cấu hình" chỉ chỉ đường tra (token ở cấu hình/secret ngoài).
 * `PUT` chỉ đổi hãng ĐÃ có (hãng lạ ⇒ `0101`). Ẩn nút ≠ kiểm quyền (F6): server vẫn kiểm `Carriers.Manage`.
 * 🔒 Chống bấm lặp 2 lớp: `disabled` + cờ single-flight (`useRef`).
 */
export function CarrierManager({ items, canManage }: { items: CarrierDto[]; canManage: boolean }) {
  const router = useRouter();
  const t = useTranslations("common.shippingCatalog.carriers");
  const ts = useTranslations("common.shipping");
  const dash = useTranslations("common")("notAvailable");
  const labels = useNhanBang(t("caption"), t("empty.title"), t("empty.title"), t("loadError"));

  const [dangSua, setDangSua] = useState<CarrierDto | null>(null);
  const [ten, setTen] = useState("");
  const [bat, setBat] = useState(false);
  const [moHinh, setMoHinh] = useState<CarrierAddressModel>(0);
  const [dangGoi, setDangGoi] = useState(false);
  const [loi, setLoi] = useState<LoiCatalog | null>(null);
  const baoDangGoi = useRef(false);

  function mo(hang: CarrierDto) {
    setDangSua(hang);
    setTen(hang.displayName ?? "");
    setBat(hang.isEnabled ?? false);
    setMoHinh(hang.addressModel ?? 0);
    setLoi(null);
  }

  function dong(open: boolean) {
    if (dangGoi || open) return;
    setDangSua(null);
    setLoi(null);
  }

  async function luu() {
    if (baoDangGoi.current || !dangSua?.providerCode) return;
    baoDangGoi.current = true;
    setDangGoi(true);
    setLoi(null);

    try {
      const kq = await guiCapNhatHang({
        providerCode: dangSua.providerCode,
        displayName: ten.trim() || null,
        isEnabled: bat,
        addressModel: moHinh,
      });
      if (kq.kieu === "loi") {
        setLoi(kq);
        return;
      }
      setDangSua(null);
      router.refresh();
    } finally {
      baoDangGoi.current = false;
      setDangGoi(false);
    }
  }

  const columns: DataTableColumn<CarrierDto>[] = [
    {
      key: "providerCode",
      header: t("providerCode"),
      width: 130,
      rowHeader: true,
      cell: (r) => <span className="font-mono">{r.providerCode ?? dash}</span>,
    },
    { key: "displayName", header: t("displayName"), width: 200, cell: (r) => r.displayName || dash },
    {
      key: "isEnabled",
      header: t("isEnabled"),
      width: 110,
      cell: (r) => <Badge tone={r.isEnabled ? "success" : "neutral"}>{r.isEnabled ? t("enabled") : t("disabled")}</Badge>,
    },
    { key: "addressModel", header: t("addressModel"), width: 170, cell: (r) => t(`addressModels.${r.addressModel ?? 0}`) },
    {
      key: "configKey",
      header: t("configKey"),
      width: 260,
      cell: (r) => <span className="font-mono text-[11px]">{khoiCauHinhHang(r.providerCode)}</span>,
    },
    ...(canManage
      ? [
          {
            key: "actions",
            header: t("actions"),
            width: 90,
            cell: (r: CarrierDto) => (
              <Button type="button" variant="secondary" onClick={() => mo(r)} data-testid={`carrier-edit-${r.providerCode}`}>
                {t("edit")}
              </Button>
            ),
          } satisfies DataTableColumn<CarrierDto>,
        ]
      : []),
  ];

  return (
    <div className="space-y-2">
      <DataTable<CarrierDto>
        rows={items}
        columns={columns}
        rowKey={(r) => r.id ?? r.providerCode ?? ""}
        labels={labels}
        loading={false}
        emptyVariant="empty"
        data-testid="carriers-table"
      />

      <Dialog
        open={dangSua !== null}
        onOpenChange={dong}
        dismissible={!dangGoi}
        title={t("form.title", { code: dangSua?.providerCode ?? dash })}
        description={t("form.description")}
        labels={{ close: t("form.close") }}
        size="sm"
        data-testid="carrier-form"
        footer={
          <>
            <Button type="button" variant="secondary" disabled={dangGoi} onClick={() => dong(false)}>
              {t("form.dismiss")}
            </Button>
            <Button
              type="button"
              variant="primary"
              disabled={dangGoi}
              loading={dangGoi}
              labels={{ loading: t("form.saving") }}
              onClick={luu}
              data-testid="carrier-save"
            >
              {t("form.save")}
            </Button>
          </>
        }
      >
        <div className="space-y-2">
          <FormField label={t("providerCode")} htmlFor="carrier-provider">
            <Input id="carrier-provider" value={dangSua?.providerCode ?? ""} readOnly data-testid="carrier-provider" />
          </FormField>
          <FormField label={t("displayName")} htmlFor="carrier-name">
            <Input
              id="carrier-name"
              value={ten}
              maxLength={256}
              disabled={dangGoi}
              onChange={(e) => setTen(e.target.value)}
              data-testid="carrier-name"
            />
          </FormField>
          <div className="flex items-center gap-2">
            <Switch
              id="carrier-enabled"
              checked={bat}
              disabled={dangGoi}
              onCheckedChange={setBat}
              aria-label={t("isEnabled")}
              data-testid="carrier-enabled"
            />
            <label htmlFor="carrier-enabled" className="text-[13px]">
              {t("isEnabled")}
            </label>
          </div>
          <FormField label={t("addressModel")} htmlFor="carrier-model">
            <Select value={String(moHinh)} disabled={dangGoi} onValueChange={(v) => setMoHinh(Number(v) as CarrierAddressModel)}>
              <SelectTrigger id="carrier-model" data-testid="carrier-model">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {MO_HINH_DIA_CHI.map((m) => (
                  <SelectItem key={m} value={String(m)}>
                    {t(`addressModels.${m}`)}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </FormField>
          <p className="text-[11px]" style={{ color: "var(--text-muted)" }}>
            {t("form.noSecret")}
          </p>
          {loi && (
            <Alert tone="danger" data-testid="carrier-error">
              <div>{thongDiepLoiCatalog(ts, loi, dash)}</div>
              {loi.maLoi && <div className="tabular text-[11px]">{ts("errors.withCode", { code: loi.maLoi })}</div>}
              <MaTraCuu
                label={loi.correlationId ? ts("errors.correlation", { id: loi.correlationId }) : null}
                testId="carrier-error-correlation"
              />
            </Alert>
          )}
        </div>
      </Dialog>
    </div>
  );
}
