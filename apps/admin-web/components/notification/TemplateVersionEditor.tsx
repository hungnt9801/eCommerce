"use client";

import { useMemo, useRef, useState } from "react";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { AlertDialog } from "@ecommerce/ui/primitives/AlertDialog";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { DescriptionItem, DescriptionList } from "@ecommerce/ui/primitives/DescriptionList";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Input } from "@ecommerce/ui/primitives/Input";
import { Textarea } from "@ecommerce/ui/primitives/Textarea";

import { docLoiApi } from "@/lib/api-error";
import {
  type NotificationTemplateDto,
  type PreviewResultDto,
  PLACEHOLDER_WHITELIST,
  kiemTraNoiDung,
  moTaLoiThongBao,
  nhanBodyFormat,
  nhanKenh,
  nhanKieuPlaceholder,
  nhanMucDich,
  nhanTrangThaiTemplate,
  placeholdersSuDung,
  templateChuaPublish,
} from "@/lib/notification";

type Truong = "subject" | "body";

/**
 * **SOẠN & PUBLISH VERSION** — `NOT-001` (`PublishVersionAsync` + `PreviewAsync`).
 *
 * Vá A-06: hộp thoại xác nhận dùng `AlertDialog` (focus trap, `Esc`=Huỷ, trả
 * focus về trigger, không đóng khi click overlay). `AlertDialog` không có prop
 * `loading` (`D-371` Q4) ⇒ caller tự giữ **single-flight** bằng ref + giữ hộp
 * mở khi lỗi.
 *
 * 🔒 D5/D6: giữ `POST .../preview` và `POST .../versions` (khoá `placeholders`
 * = `placeholdersSuDung(subject, body)`), chặn xem trước khi chưa publish và
 * fallback chỉ-đọc khi thiếu quyền.
 */
export function TemplateVersionEditor({
  template,
  coQuyenPublish,
}: {
  business: string;
  template: NotificationTemplateDto;
  coQuyenPublish: boolean;
}) {
  const t = useTranslations("common.notifications.templates");
  const te = useTranslations("common.notifications.enums");
  const router = useRouter();
  const templateId = template.id ?? "";

  const [subject, setSubject] = useState("");
  const [body, setBody] = useState("");
  const [sampleData, setSampleData] = useState<Record<string, string>>({});

  const [truongDangChon, setTruongDangChon] = useState<Truong>("body");
  const subjectRef = useRef<HTMLInputElement>(null);
  const bodyRef = useRef<HTMLTextAreaElement>(null);

  const [dangPreview, setDangPreview] = useState(false);
  const [preview, setPreview] = useState<PreviewResultDto | null>(null);
  const [loiPreview, setLoiPreview] = useState<string | null>(null);

  const [hienXacNhan, setHienXacNhan] = useState(false);
  const [dangPublish, setDangPublish] = useState(false);
  const [loiPublish, setLoiPublish] = useState<string | null>(null);
  const [daPublish, setDaPublish] = useState<number | null>(null);
  const sendingRef = useRef(false);

  const chuaPublish = templateChuaPublish(template);
  const kiemTra = useMemo(() => kiemTraNoiDung(subject, body), [subject, body]);
  const dungPlaceholder = useMemo(() => rutAll(subject, body), [subject, body]);

  const biChan = kiemTra.ngoaiWhitelist.length > 0 || kiemTra.ngoacNhonMo;
  const rong = subject.trim() === "" && body.trim() === "";
  const ngoaiDanhMuc = kiemTra.ngoaiWhitelist.map((ten) => `{{${ten}}}`).join(", ");

  function chenPlaceholder(ten: string) {
    const doan = `{{${ten}}}`;
    if (truongDangChon === "subject") {
      const el = subjectRef.current;
      const vt = el?.selectionStart ?? subject.length;
      setSubject((cu) => cu.slice(0, vt) + doan + cu.slice(vt));
      requestAnimationFrame(() => el?.focus());
    } else {
      const el = bodyRef.current;
      const vt = el?.selectionStart ?? body.length;
      setBody((cu) => cu.slice(0, vt) + doan + cu.slice(vt));
      requestAnimationFrame(() => el?.focus());
    }
  }

  async function xemTruoc() {
    if (dangPreview) return;
    setDangPreview(true);
    setLoiPreview(null);
    setPreview(null);

    try {
      const res = await fetch("/api/proxy/v1/notifications/templates/preview", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ templateId, sampleData }),
      });

      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        setLoiPreview(moTaLoiThongBao(failure.code) ?? failure.code ?? failure.message);
        return;
      }

      setPreview((await res.json()) as PreviewResultDto);
    } catch {
      setLoiPreview(t("edit.network"));
    } finally {
      setDangPreview(false);
    }
  }

  async function publish() {
    if (sendingRef.current || biChan) return;
    sendingRef.current = true;
    setDangPublish(true);
    setLoiPublish(null);

    const payload = {
      templateId,
      subject: subject.trim() === "" ? null : subject,
      bodyText: body,
      bodyFormat: 0,
      placeholders: placeholdersSuDung(subject, body),
    };

    try {
      const res = await fetch(
        `/api/proxy/v1/notifications/templates/${encodeURIComponent(templateId)}/versions`,
        {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify(payload),
        },
      );

      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        setLoiPublish(
          moTaLoiThongBao(failure.code) ??
            (failure.code ? `${failure.code} — ${failure.message}` : failure.message),
        );
        return;
      }

      const version = (await res.json()) as { version?: number };
      setDaPublish(version?.version ?? null);
      setHienXacNhan(false);
      router.refresh();
    } catch {
      setLoiPublish(t("edit.network"));
    } finally {
      setDangPublish(false);
      sendingRef.current = false;
    }
  }

  function onDialogOpenChange(open: boolean) {
    if (!open) {
      if (sendingRef.current) return;
      setHienXacNhan(false);
      return;
    }
    setHienXacNhan(true);
  }

  return (
    <div className="space-y-3">
      <Card as="section">
        <DescriptionList columns={3}>
          <DescriptionItem term={t("edit.channel")}>{nhanKenh(template.channelKind, te)}</DescriptionItem>
          <DescriptionItem term={t("edit.language")}>{template.locale ?? "—"}</DescriptionItem>
          <DescriptionItem term={t("edit.purpose")}>{nhanMucDich(template.purpose, te)}</DescriptionItem>
          <DescriptionItem term={t("edit.status")}>
            {nhanTrangThaiTemplate(template.status, te)}
          </DescriptionItem>
          <DescriptionItem term={t("edit.format")}>{nhanBodyFormat(0, te)}</DescriptionItem>
          <DescriptionItem term={t("edit.version")}>
            {template.currentPublishedVersionId ? (
              <span className="font-mono">
                {template.currentPublishedVersionId.slice(0, 8)}…
              </span>
            ) : (
              <b style={{ color: "var(--warning-on-soft)" }}>{t("edit.notPublished")}</b>
            )}
          </DescriptionItem>
        </DescriptionList>
      </Card>

      {chuaPublish ? <Alert tone="warning">{t("edit.chuaPublishWarn")}</Alert> : null}

      <Card as="section" className="space-y-2">
        <h3 className="text-[13px] font-semibold">{t("edit.section")}</h3>

        <FormField label={t("edit.subject")} htmlFor="template-subject">
          <Input
            ref={subjectRef}
            id="template-subject"
            value={subject}
            maxLength={512}
            onFocus={() => setTruongDangChon("subject")}
            onChange={(event) => setSubject(event.target.value)}
            placeholder={t("edit.subjectPlaceholder")}
            className="w-full"
          />
        </FormField>

        <FormField label={t("edit.body")} htmlFor="template-body">
          <Textarea
            ref={bodyRef}
            id="template-body"
            rows={8}
            value={body}
            onFocus={() => setTruongDangChon("body")}
            onChange={(event) => setBody(event.target.value)}
            placeholder={t("edit.bodyPlaceholder")}
            className="w-full"
          />
        </FormField>

        <div className="text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
          {t("edit.insertLabel")}{" "}
          <b>
            {truongDangChon === "subject" ? t("edit.insertIntoSubject") : t("edit.insertIntoBody")}
          </b>{" "}
          ({t("edit.insertHint")}):
        </div>
        <div className="flex flex-wrap gap-1.5">
          {PLACEHOLDER_WHITELIST.map((p) => (
            <Button
              key={p.name}
              type="button"
              variant="secondary"
              size="sm"
              onClick={() => chenPlaceholder(p.name ?? "")}
              title={`{{${p.name}}}`}
            >
              <span className="font-mono">{`{{${p.name}}}`}</span>
              <span className="ml-1" style={{ color: "var(--text-muted-strong)" }}>
                · {nhanKieuPlaceholder(p.kind, te)}
              </span>
            </Button>
          ))}
        </div>

        {biChan ? (
          <Alert tone="danger">
            <b>{t("edit.blockedTitle")}</b>{" "}
            {kiemTra.ngoaiWhitelist.length > 0 ? (
              <>{t("edit.blockedOutside", { list: ngoaiDanhMuc })} </>
            ) : null}
            {kiemTra.ngoacNhonMo ? (
              <>
                {t("edit.blockedOpenBefore")} <span className="font-mono">{"{{"}</span>{" "}
                {t("edit.blockedOpenAfter")}{" "}
              </>
            ) : null}
            {t("edit.blockedHint")}
          </Alert>
        ) : null}
      </Card>

      <Card as="section" className="space-y-2">
        <h3 className="text-[13px] font-semibold">{t("edit.sampleTitle")}</h3>
        {dungPlaceholder.length === 0 ? (
          <p className="text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("edit.sampleHint")}
          </p>
        ) : (
          <div className="flex flex-wrap gap-2">
            {dungPlaceholder.map((ten) => (
              <FormField key={ten} label={`{{${ten}}}`} htmlFor={`sample-${ten}`}>
                <Input
                  id={`sample-${ten}`}
                  value={sampleData[ten] ?? ""}
                  onChange={(event) =>
                    setSampleData((cu) => ({ ...cu, [ten]: event.target.value }))
                  }
                  className="w-[160px]"
                />
              </FormField>
            ))}
          </div>
        )}

        <div className="flex items-center gap-2">
          <Button
            type="button"
            variant="secondary"
            onClick={() => void xemTruoc()}
            disabled={dangPreview || chuaPublish}
            loading={dangPreview}
            labels={{ loading: t("edit.previewing") }}
            title={chuaPublish ? t("edit.previewDisabled") : t("edit.previewHint")}
          >
            {t("edit.preview")}
          </Button>
          <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
            {t("edit.previewHint")}
          </span>
        </div>

        {loiPreview ? <Alert tone="danger">{loiPreview}</Alert> : null}

        {preview ? (
          <div className="space-y-1 border-t pt-2" style={{ borderColor: "var(--border)" }}>
            <div className="text-[11px] font-semibold" style={{ color: "var(--text-muted-strong)" }}>
              {t("edit.previewBanner")}
            </div>
            <div className="text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
              {t("edit.previewSubject")}
            </div>
            <div className="text-[13px] font-medium">{preview.subject || "—"}</div>
            <div className="text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
              {t("edit.previewBody")}
            </div>
            {/* 🚨 textContent, KHÔNG dangerouslySetInnerHTML (D-199) */}
            <pre
              className="ui-card text-[13px]"
              style={{ whiteSpace: "pre-wrap", wordBreak: "break-word", margin: 0 }}
            >
              {preview.body || "—"}
            </pre>
            {preview.bodyFingerprint ? (
              <div className="text-[10px] font-mono" style={{ color: "var(--text-muted-strong)" }}>
                {t("edit.fingerprint")} {preview.bodyFingerprint.slice(0, 16)}…
              </div>
            ) : null}
          </div>
        ) : null}
      </Card>

      <Card as="section" className="space-y-2">
        <h3 className="text-[13px] font-semibold">{t("edit.publish")}</h3>
        <p className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
          {t("edit.publishHint")}
        </p>

        {daPublish != null ? (
          <Alert tone="success">{t("edit.published", { version: daPublish })}</Alert>
        ) : null}

        {loiPublish ? <Alert tone="danger">{loiPublish}</Alert> : null}

        <div className="flex items-center gap-2">
          <Button
            type="button"
            variant="primary"
            onClick={() => setHienXacNhan(true)}
            disabled={!coQuyenPublish || dangPublish || biChan || rong}
            title={
              !coQuyenPublish
                ? t("edit.publishDisabled")
                : biChan
                  ? t("edit.publishBlocked")
                  : rong
                    ? t("edit.publishEmpty")
                    : t("edit.publishTitle")
            }
          >
            {t("edit.publish")}
          </Button>
          {!coQuyenPublish ? (
            <span className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
              {t("edit.publishDisabled")}
            </span>
          ) : null}
        </div>
      </Card>

      <AlertDialog
        open={hienXacNhan}
        onOpenChange={onDialogOpenChange}
        title={t("edit.confirmTitle")}
        description={
          <>
            {t("edit.confirmDesc")}{" "}
            <span style={{ color: "var(--text-muted-strong)" }}>
              {t("edit.confirmPlaceholders", {
                list:
                  placeholdersSuDung(subject, body)
                    .map((p) => `{{${p.name}}}`)
                    .join(", ") || t("edit.confirmNoPlaceholders"),
              })}
            </span>
          </>
        }
        labels={{ confirm: t("edit.confirm"), cancel: t("edit.cancel") }}
        onConfirm={() => void publish()}
      >
        {loiPublish ? <Alert tone="danger">{loiPublish}</Alert> : null}
      </AlertDialog>

      <p className="text-[11px]" style={{ color: "var(--text-muted-strong)" }}>
        {t("edit.footer", { code: template.code ?? "" })}
      </p>
    </div>
  );
}

/** Rút tên placeholder trong subject+body (giữ thứ tự) — dùng cho ô dữ liệu mẫu. */
function rutAll(subject: string, body: string): string[] {
  const out: string[] = [];
  for (const text of [subject, body]) {
    let i = 0;
    while (i < text.length) {
      const mo = text.indexOf("{{", i);
      if (mo < 0) break;
      const dong = text.indexOf("}}", mo + 2);
      if (dong < 0) break;
      const ten = text.slice(mo + 2, dong).trim();
      if (ten && !out.includes(ten)) out.push(ten);
      i = dong + 2;
    }
  }
  return out;
}
