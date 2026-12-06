"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Input } from "@ecommerce/ui/primitives/Input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@ecommerce/ui/primitives/Select";

import { docLoiApi } from "@/lib/api-error";
import { dieuHuongSauKhiTao } from "@/lib/navigation";
import {
  type CreateTemplateDto,
  type NotificationTemplateDto,
  moTaLoiThongBao,
  nhanKenh,
  nhanMucDich,
} from "@/lib/notification";

/**
 * **SOẠN MẪU THÔNG BÁO MỚI** — `NOT-001` (`CreateAsync`).
 *
 * Form dùng `FormField` (`D-366`), không `react-hook-form`. `BodyFormat` chỉ
 * `Text` (0) — BE ném `0020` nếu HTML (`D-199`). Chống bấm lặp bằng
 * `Button loading` + single-flight.
 *
 * 🔒 D5/D6: giữ nguyên `POST /api/v1/notifications/templates`, payload và
 * `router.push` sang màn soạn; chỉ đổi lớp trình bày.
 */
export function TemplateForm({ business }: { business: string }) {
  const t = useTranslations("common.notifications.templates");
  const te = useTranslations("common.notifications.enums");
  const router = useRouter();
  const [dangGui, setDangGui] = useState(false);
  const [loi, setLoi] = useState<string | null>(null);

  async function tao(form: FormData) {
    if (dangGui) return;
    setDangGui(true);
    setLoi(null);

    const body: CreateTemplateDto = {
      code: ((form.get("code") as string) || "").trim(),
      name: ((form.get("name") as string) || "").trim(),
      channelKind: Number(form.get("channelKind") ?? 0) as CreateTemplateDto["channelKind"],
      locale: ((form.get("locale") as string) || "vi").trim() || "vi",
      purpose: Number(form.get("purpose") ?? 0) as CreateTemplateDto["purpose"],
      // GĐ3 chỉ Text (0). Không cho chọn HTML — BE ném 0020.
      bodyFormat: 0,
    };

    if (!body.code || !body.name) {
      setLoi(t("create.required"));
      setDangGui(false);
      return;
    }

    try {
      const res = await fetch("/api/proxy/v1/notifications/templates", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body),
      });

      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        const moTa = moTaLoiThongBao(failure.code);
        setLoi(moTa ?? (failure.code ? `${failure.code} — ${failure.message}` : failure.message));
        return;
      }

      const created = (await res.json()) as NotificationTemplateDto;
      if (!created?.id) {
        setLoi(t("create.noId"));
        return;
      }

      dieuHuongSauKhiTao(router, `/${business}/notifications/templates/${created.id}`);
    } catch {
      setLoi(t("create.network"));
    } finally {
      setDangGui(false);
    }
  }

  return (
    <Card as="section" className="max-w-[720px]">
      <form className="space-y-3" action={(fd) => void tao(fd)}>
        <h2 className="text-[13px] font-semibold">{t("create.section")}</h2>

        <div className="flex flex-wrap items-end gap-3">
          <FormField label={t("create.code")} htmlFor="template-code" required>
            <Input
              id="template-code"
              name="code"
              required
              maxLength={64}
              placeholder={t("create.codePlaceholder")}
              className="w-[220px]"
            />
          </FormField>

          <FormField label={t("create.name")} htmlFor="template-name" required>
            <Input
              id="template-name"
              name="name"
              required
              maxLength={256}
              placeholder={t("create.namePlaceholder")}
              className="w-[260px]"
            />
          </FormField>
        </div>

        <div className="flex flex-wrap items-end gap-3">
          <FormField label={t("create.channel")} htmlFor="template-channel">
            <Select name="channelKind" defaultValue="0">
              <SelectTrigger id="template-channel" className="w-[150px]">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="0">{nhanKenh(0, te)}</SelectItem>
                <SelectItem value="1">{nhanKenh(1, te)}</SelectItem>
                <SelectItem value="2">{nhanKenh(2, te)}</SelectItem>
              </SelectContent>
            </Select>
          </FormField>

          <FormField label={t("create.locale")} htmlFor="template-locale">
            <Input
              id="template-locale"
              name="locale"
              defaultValue="vi"
              maxLength={8}
              className="w-[90px]"
            />
          </FormField>

          <FormField label={t("create.purpose")} htmlFor="template-purpose">
            <Select name="purpose" defaultValue="0">
              <SelectTrigger id="template-purpose" className="w-[190px]">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="0">{nhanMucDich(0, te)}</SelectItem>
                <SelectItem value="1">{nhanMucDich(1, te)}</SelectItem>
                <SelectItem value="2">{nhanMucDich(2, te)}</SelectItem>
              </SelectContent>
            </Select>
          </FormField>

          <FormField label={t("create.bodyFormat")} htmlFor="template-body-format">
            <Input
              id="template-body-format"
              value={t("create.bodyFormatValue")}
              readOnly
              disabled
              className="w-[160px]"
            />
          </FormField>
        </div>

        <p className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
          {t("create.textOnly")}
        </p>

        {loi ? <Alert tone="danger">{loi}</Alert> : null}

        <div className="flex items-center gap-2">
          <Button
            type="submit"
            variant="primary"
            loading={dangGui}
            labels={{ loading: t("create.submitting") }}
          >
            {t("create.submit")}
          </Button>
          <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("create.note")}
          </span>
        </div>
      </form>
    </Card>
  );
}
