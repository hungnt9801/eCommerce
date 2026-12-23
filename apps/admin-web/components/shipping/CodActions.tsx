"use client";

import { useEffect, useRef, useState, type ReactNode } from "react";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Dialog } from "@ecommerce/ui/primitives/Dialog";
import { Input } from "@ecommerce/ui/primitives/Input";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Textarea } from "@ecommerce/ui/primitives/Textarea";
import { MoneyInput } from "@ecommerce/ui/patterns/MoneyInput";

import {
  LY_DO_TOI_DA,
  MA_CHUA_CAU_HINH,
  MA_OTP_KHOA,
  OTP_HOP_LE,
  TT,
  chenhLechCod,
  demNguocOtp,
  guiDoiCod,
  guiDoiSoatCod,
  guiDongUnknown,
  guiDuyet,
  guiOtp,
  guiTuChoi,
  hanhDongCod,
  khoaLoiCod,
  lyDoHopLe,
  tienCod,
  type CodAdjustmentDto,
  type KetQuaCod,
  type LoiCod,
  type QuyenCod,
} from "@/lib/cod";
import { MaTraCuu } from "./MaTraCuu";
import { useNhipRefresh } from "./ShipmentActions";

type Dich = ReturnType<typeof useTranslations>;
type Hop = "yeuCau" | "otp" | "duyet" | "dong" | null;

/** Lỗi ghi: mã biết ⇒ khoá i18n; `403` ⇒ quyền; còn lại ⇒ thông điệp server / chung. Luôn kèm mã lỗi + mã tra cứu. */
export function KhoiLoiCod({ t, loi }: { t: Dich; loi: LoiCod }) {
  const khoa = khoaLoiCod(loi.maLoi);
  const text = khoa
    ? t(`errors.${khoa}`)
    : loi.status === 403
      ? t("errors.forbidden")
      : loi.status === null
        ? t("errors.network")
        : loi.thongDiep || t("errors.generic");
  return (
    <Alert tone="danger" data-testid="cod-action-error">
      <div>{text}</div>
      {loi.maLoi ? <div className="tabular text-[11px]">{t("errors.withCode", { code: loi.maLoi })}</div> : null}
      <MaTraCuu
        label={loi.correlationId ? t("errors.correlation", { id: loi.correlationId }) : null}
        testId="cod-action-error-correlation"
      />
    </Alert>
  );
}

function OLyDo({
  t,
  id,
  nhan,
  value,
  onChange,
  loi,
  disabled,
}: {
  t: Dich;
  id: string;
  nhan: string;
  value: string;
  onChange: (v: string) => void;
  loi: boolean;
  disabled: boolean;
}) {
  return (
    <FormField label={nhan} htmlFor={id} error={loi ? t("reasonTooShort") : undefined}>
      <Textarea
        id={id}
        value={value}
        onChange={(e) => onChange(e.target.value)}
        invalid={loi}
        maxLength={LY_DO_TOI_DA}
        disabled={disabled}
        data-testid={id}
      />
    </FormField>
  );
}

/** Đếm ngược tới hạn OTP (nhịp 1 giây) — chỉ gợi ý, server quyết hết hạn. */
function DemNguoc({ t, hetHanUtc }: { t: Dich; hetHanUtc: string | null | undefined }) {
  const [bayGio, setBayGio] = useState(() => Date.now());
  useEffect(() => {
    const id = setInterval(() => setBayGio(Date.now()), 1000);
    return () => clearInterval(id);
  }, []);
  const d = demNguocOtp(hetHanUtc, bayGio);
  if (!d) return null;
  return (
    <p className="tabular text-[12px]" role="timer" data-testid="cod-otp-countdown">
      {d.hetHan ? t("otp.expired") : t("otp.countdown", { time: d.conLai })}
    </p>
  );
}

/**
 * **Mọi thao tác ghi COD** (§10): đổi tiền thu hộ · OTP · duyệt/từ chối · đóng `Unknown` · đối soát ngay.
 * 🔒 Một cờ single-flight + `disabled` chung cho mọi nút ghi. `requestKey` sinh khi **mở** form, giữ nguyên khi bấm
 * lại. OTP ở ô `password`, chặn sao chép, xoá ngay sau mỗi lần gửi; không log.
 */
export function CodActions({
  shipmentId,
  codAmount,
  currency,
  open,
  coMaHang,
  quyen,
}: {
  shipmentId: string;
  codAmount: number | undefined;
  currency: string | null | undefined;
  /** Yêu cầu chưa hoàn tất (tối đa một) — có thì **không** hiện form đổi (tránh `0313`). */
  open: CodAdjustmentDto | null;
  coMaHang: boolean;
  quyen: QuyenCod;
}) {
  const t = useTranslations("common.cod");
  const dash = useTranslations("common")("notAvailable");
  const router = useRouter();
  const nhipRefresh = useNhipRefresh();

  const [hop, setHop] = useState<Hop>(null);
  const [dich, setDich] = useState<CodAdjustmentDto | null>(null);
  const [soMoi, setSoMoi] = useState<string | null>(null);
  const [lyDo, setLyDo] = useState("");
  const [otp, setOtp] = useState("");
  const [daCham, setDaCham] = useState(false);
  const [dangGoi, setDangGoi] = useState(false);
  const [loi, setLoi] = useState<LoiCod | null>(null);
  const [chuaCauHinh, setChuaCauHinh] = useState<LoiCod | null>(null);
  const [ketQua, setKetQua] = useState<string | null>(null);
  const dangChay = useRef(false);
  const requestKey = useRef("");

  const hanhDong = open ? hanhDongCod(open.status, quyen) : null;

  function moHop(loai: Exclude<Hop, null>, muc: CodAdjustmentDto | null) {
    if (loai === "yeuCau") requestKey.current = crypto.randomUUID();
    setDich(muc);
    setSoMoi(null);
    setLyDo("");
    setOtp("");
    setDaCham(false);
    setLoi(null);
    setKetQua(null);
    setHop(loai);
  }

  function dong() {
    if (dangChay.current) return;
    setHop(null);
    setOtp("");
    setLoi(null);
  }

  async function gui<T>(goi: () => Promise<KetQuaCod<T>>, xong: (data: T) => void) {
    if (dangChay.current) return;
    dangChay.current = true;
    setDangGoi(true);
    setLoi(null);
    setKetQua(null);
    try {
      const kq = await goi();
      if (kq.kieu === "ok") xong(kq.data);
      else if (kq.maLoi === MA_CHUA_CAU_HINH) {
        setChuaCauHinh(kq);
        setHop(null);
      } else setLoi(kq);
      // Cả khi lỗi: yêu cầu có thể đã được ghi (`Unknown`, `Failed`…) ⇒ đọc lại dữ liệu thật.
      router.refresh();
      nhipRefresh();
    } finally {
      dangChay.current = false;
      setDangGoi(false);
    }
  }

  /** Sau bước 1/duyệt/OTP: hãng cần OTP ⇒ mở bước 2; còn lại đóng hộp thoại và báo trạng thái thật. */
  function nhanYeuCau(a: CodAdjustmentDto) {
    setKetQua(t("resultStatus", { status: t(`status.${a.status ?? 0}`) }));
    if (a.status === TT.otpSent && quyen.adjust) {
      setDich(a);
      setOtp("");
      setDaCham(false);
      setHop("otp");
    } else setHop(null);
  }

  const soHopLe = soMoi !== null && Number(soMoi) !== codAmount;
  const thieuLyDo = !lyDoHopLe(lyDo);

  function guiYeuCau() {
    setDaCham(true);
    if (!soHopLe || thieuLyDo) return;
    void gui(
      () =>
        guiDoiCod(shipmentId, {
          requestKey: requestKey.current,
          newCodAmount: Number(soMoi),
          currency,
          reason: lyDo.trim(),
        }),
      nhanYeuCau,
    );
  }

  function guiMaOtp() {
    setDaCham(true);
    if (!dich?.id || !OTP_HOP_LE.test(otp) || dangChay.current) return;
    const ma = otp;
    setOtp("");
    setDaCham(false);
    void gui(() => guiOtp(dich.id as string, ma), nhanYeuCau);
  }

  function guiLyDo(goi: (id: string, lyDo: string) => Promise<KetQuaCod<CodAdjustmentDto>>) {
    setDaCham(true);
    if (!dich?.id || thieuLyDo) return;
    void gui(() => goi(dich.id as string, lyDo), nhanYeuCau);
  }

  const nutDong = (
    <Button type="button" variant="secondary" disabled={dangGoi} onClick={dong}>
      {t("close")}
    </Button>
  );
  const chenh = dich ? chenhLechCod(dich.oldCodAmount, dich.newCodAmount) : null;

  function hopThoai(ten: Exclude<Hop, null>, tieuDe: string, footer: ReactNode, than: ReactNode) {
    return (
      <Dialog
        open={hop === ten}
        onOpenChange={(mo) => !mo && dong()}
        dismissible={!dangGoi}
        title={tieuDe}
        labels={{ close: t("close") }}
        size="sm"
        data-testid={`cod-dialog-${ten}`}
        footer={footer}
      >
        <div className="space-y-2">
          {than}
          {loi ? <KhoiLoiCod t={t} loi={loi} /> : null}
        </div>
      </Dialog>
    );
  }

  return (
    <div className="space-y-2" data-testid="cod-actions">
      {chuaCauHinh ? (
        <Alert tone="warning" data-testid="cod-not-configured">
          <div className="font-semibold">{t("notConfigured.title")}</div>
          <ul className="list-disc pl-6">
            <li>{t("notConfigured.enabled")}</li>
            <li>{t("notConfigured.apiPath")}</li>
            <li>{t("notConfigured.settings")}</li>
          </ul>
          {chuaCauHinh.duLieu.missing ? <div>{t("notConfigured.missing", { key: chuaCauHinh.duLieu.missing })}</div> : null}
          <MaTraCuu
            label={chuaCauHinh.correlationId ? t("errors.correlation", { id: chuaCauHinh.correlationId }) : null}
            testId="cod-not-configured-correlation"
          />
        </Alert>
      ) : null}

      {ketQua ? (
        <Alert tone="info" data-testid="cod-result">
          {ketQua}
        </Alert>
      ) : null}
      {loi && hop === null ? <KhoiLoiCod t={t} loi={loi} /> : null}

      <div className="flex flex-wrap items-center gap-2">
        {quyen.adjust && !open && coMaHang && !chuaCauHinh ? (
          <Button type="button" variant="primary" disabled={dangGoi} onClick={() => moHop("yeuCau", null)} data-testid="cod-change">
            {t("change")}
          </Button>
        ) : null}
        {hanhDong === "otp" ? (
          <Button type="button" variant="primary" disabled={dangGoi} onClick={() => moHop("otp", open)} data-testid="cod-enter-otp">
            {t("otp.open")}
          </Button>
        ) : null}
        {hanhDong === "duyet" ? (
          <Button type="button" variant="primary" disabled={dangGoi} onClick={() => moHop("duyet", open)} data-testid="cod-review">
            {t("approve.open")}
          </Button>
        ) : null}
        {hanhDong === "dong" ? (
          <Button type="button" variant="secondary" disabled={dangGoi} onClick={() => moHop("dong", open)} data-testid="cod-close-unknown">
            {t("closeUnknown.open")}
          </Button>
        ) : null}
        {quyen.reconcile && coMaHang ? (
          <Button
            type="button"
            variant="secondary"
            disabled={dangGoi}
            loading={dangGoi && hop === null}
            labels={{ loading: t("sending") }}
            onClick={() => void gui(() => guiDoiSoatCod(shipmentId), (r) => setKetQua(t(`reconcile.outcome.${r.outcome ?? 0}`)))}
            data-testid="cod-reconcile"
          >
            {t("reconcile.action")}
          </Button>
        ) : null}
      </div>
      {!coMaHang ? (
        <p className="text-[11px]" style={{ color: "var(--text-muted)" }} data-testid="cod-no-tracking">
          {t("noTracking")}
        </p>
      ) : null}

      {hopThoai(
        "yeuCau",
        t("change"),
        <>
          {nutDong}
          <Button type="button" variant="primary" disabled={dangGoi} loading={dangGoi} labels={{ loading: t("sending") }} onClick={guiYeuCau} data-testid="cod-change-submit">
            {t("form.submit")}
          </Button>
        </>,
        <>
          <p className="tabular">{t("form.current", { amount: tienCod(codAmount, currency, dash) })}</p>
          <FormField
            label={t("form.newAmount")}
            htmlFor="cod-new-amount"
            error={daCham && !soHopLe ? t("form.amountInvalid") : undefined}
          >
            <MoneyInput
              id="cod-new-amount"
              value={soMoi}
              onValueChange={setSoMoi}
              disabled={dangGoi}
              invalid={daCham && !soHopLe}
              labels={{ invalidInteger: t("errors.S0111"), tooLarge: t("form.amountTooLarge") }}
              data-testid="cod-new-amount"
            />
          </FormField>
          <OLyDo t={t} id="cod-reason" nhan={t("form.reason")} value={lyDo} onChange={setLyDo} loi={daCham && thieuLyDo} disabled={dangGoi} />
          <Alert tone="warning" data-testid="cod-threshold-warning">
            {soMoi !== null && Number(soMoi) === 0 ? t("form.zeroWarning") : t("form.thresholdWarning")}
          </Alert>
        </>,
      )}

      {hopThoai(
        "otp",
        t("otp.title"),
        <>
          {nutDong}
          <Button
            type="button"
            variant="primary"
            disabled={dangGoi || loi?.maLoi === MA_OTP_KHOA}
            loading={dangGoi}
            labels={{ loading: t("sending") }}
            onClick={guiMaOtp}
            data-testid="cod-otp-submit"
          >
            {t("otp.submit")}
          </Button>
        </>,
        <>
          <Alert tone="info" data-testid="cod-otp-recipient">
            {t("otp.recipient")}
          </Alert>
          <DemNguoc t={t} hetHanUtc={dich?.otpExpiresAtUtc} />
          <FormField label={t("otp.label")} htmlFor="cod-otp" error={daCham && !OTP_HOP_LE.test(otp) ? t("otp.format") : undefined}>
            <Input
              id="cod-otp"
              type="password"
              inputMode="numeric"
              autoComplete="off"
              maxLength={6}
              value={otp}
              onChange={(e) => setOtp(e.target.value.replace(/\D/g, ""))}
              onCopy={(e) => e.preventDefault()}
              onCut={(e) => e.preventDefault()}
              onDragStart={(e) => e.preventDefault()}
              disabled={dangGoi}
              data-testid="cod-otp"
            />
          </FormField>
        </>,
      )}

      {hopThoai(
        "duyet",
        t("approve.title"),
        <>
          {nutDong}
          <Button type="button" variant="danger" disabled={dangGoi} onClick={() => guiLyDo(guiTuChoi)} data-testid="cod-reject">
            {t("approve.reject")}
          </Button>
          <Button
            type="button"
            variant="primary"
            disabled={dangGoi}
            loading={dangGoi}
            labels={{ loading: t("sending") }}
            onClick={() => dich?.id && void gui(() => guiDuyet(dich.id as string), nhanYeuCau)}
            data-testid="cod-approve"
          >
            {t("approve.approve")}
          </Button>
        </>,
        <>
          <Alert tone="danger" data-testid="cod-audit-warning">
            {t("approve.audit")}
          </Alert>
          <p className="tabular" data-testid="cod-approve-diff">
            {t("fromTo", { from: tienCod(dich?.oldCodAmount, dich?.currency, dash), to: tienCod(dich?.newCodAmount, dich?.currency, dash) })}
            {chenh ? ` (${t(`difference.${chenh.huong}`, { amount: chenh.soTien })})` : ""}
          </p>
          <p>{t("approve.reason", { reason: dich?.reason ?? dash })}</p>
          <p>{t("approve.requester", { user: dich?.requestedBy?.slice(0, 8) ?? dash })}</p>
          <p className="text-[11px]" style={{ color: "var(--text-muted)" }}>
            {t("approve.selfNote")}
          </p>
          <OLyDo t={t} id="cod-reject-reason" nhan={t("approve.rejectReason")} value={lyDo} onChange={setLyDo} loi={daCham && thieuLyDo} disabled={dangGoi} />
        </>,
      )}

      {hopThoai(
        "dong",
        t("closeUnknown.title"),
        <>
          {nutDong}
          <Button
            type="button"
            variant="danger"
            disabled={dangGoi}
            loading={dangGoi}
            labels={{ loading: t("sending") }}
            onClick={() => guiLyDo(guiDongUnknown)}
            data-testid="cod-close-unknown-submit"
          >
            {t("closeUnknown.confirm")}
          </Button>
        </>,
        <>
          <Alert tone="warning">{t("closeUnknown.description")}</Alert>
          <OLyDo t={t} id="cod-close-reason" nhan={t("closeUnknown.reason")} value={lyDo} onChange={setLyDo} loi={daCham && thieuLyDo} disabled={dangGoi} />
        </>,
      )}
    </div>
  );
}
