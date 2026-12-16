"use client";

import { useRef, useState, type FormEvent } from "react";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { Input } from "@ecommerce/ui/primitives/Input";
import { FormField } from "@ecommerce/ui/primitives/Label";
import { Textarea } from "@ecommerce/ui/primitives/Textarea";

import {
  chongBamLap,
  dinhDangDiemCoDau,
  khoaLoiGhi,
  khoaTrangThaiYeuCau,
  type LoiBieuMauDieuChinh,
  type LoyaltyAdjustmentRequestDto,
} from "@/lib/loyalty";
import { guiDieuChinhCoKiem, type FetchFn } from "@/lib/loyalty-client";

/**
 * **FORM ĐIỀU CHỈNH ĐIỂM** — `POST /api/v1/loyalty/adjust` (`Loyalty.Adjust`, SRS §10 "Form điều chỉnh điểm").
 *
 * - `reason` + `ticketId` **bắt buộc** (trim; rỗng ⇒ lỗi tại chỗ, **0 request**); `amount ≠ 0`; `customerId` GUID.
 *   Server kiểm lại (`0017`) — hai lớp.
 * - Chống bấm lặp: single-flight (`chongBamLap`) **và** nút `disabled`/`loading` khi đang gửi (F7). `schema.d.ts` không
 *   khai `Idempotency-Key` cho route này; chống trùng ở server theo `ticketId`.
 * - Kết quả theo DTO: `Applied` (đã áp dụng) hay `PendingApproval` (chờ duyệt — điểm **chưa** đổi).
 * - Lỗi `0017/0009/0005/403` hiện thông điệp qua `khoaLoiGhi`; mã lạ hiện thông điệp server.
 * - Sau thành công `router.refresh()` và xoá form. Quyền hiển thị do trang quyết (UX; server vẫn kiểm, F9).
 */
export function LoyaltyAdjustForm({
  initialCustomerId,
  fetchFn,
}: {
  initialCustomerId: string;
  /** Chỉ để test; mặc định `fetch` toàn cục. */
  fetchFn?: FetchFn;
}) {
  const t = useTranslations("common.loyalty");
  const router = useRouter();

  const [customerId, setCustomerId] = useState(initialCustomerId);
  const [amount, setAmount] = useState("");
  const [reason, setReason] = useState("");
  const [ticketId, setTicketId] = useState("");
  const [loi, setLoi] = useState<LoiBieuMauDieuChinh>({});
  const [loiMay, setLoiMay] = useState<string | null>(null);
  const [dangGui, setDangGui] = useState(false);
  const [ketQua, setKetQua] = useState<LoyaltyAdjustmentRequestDto | null>(null);

  const thucHien = async (input: { customerId: string; amount: string; reason: string; ticketId: string }) => {
    setLoiMay(null);
    setKetQua(null);
    setDangGui(true);
    try {
      const kq = await guiDieuChinhCoKiem(input, fetchFn);
      if (kq.kieu === "khongHopLe") {
        setLoi(kq.loi);
        return;
      }
      setLoi({});
      if (kq.kieu === "ok") {
        setKetQua(kq.yeuCau);
        setAmount("");
        setReason("");
        setTicketId("");
        router.refresh();
        return;
      }
      const khoa = khoaLoiGhi(kq.maLoi, kq.status);
      setLoiMay(khoa ? t(`errors.${khoa}`) : kq.thongDiep || t("errors.generic"));
    } finally {
      setDangGui(false);
    }
  };
  // Khoá single-flight sống suốt đời component (không tạo lại mỗi lần render); luôn gọi bản `thucHien` mới nhất.
  const moiNhat = useRef(thucHien);
  moiNhat.current = thucHien;
  const [gui] = useState(() => chongBamLap((input: Parameters<typeof thucHien>[0]) => moiNhat.current(input)));

  async function onSubmit(event: FormEvent) {
    event.preventDefault();
    await gui({ customerId, amount, reason, ticketId });
  }

  const thongDiep = (truong: keyof LoiBieuMauDieuChinh, khoa: string): string | undefined => {
    const v = loi[truong];
    if (!v) return undefined;
    return t(`adjust.${khoa}${v === "required" ? "Required" : "Invalid"}`);
  };

  const trangThai = khoaTrangThaiYeuCau(ketQua?.status);

  return (
    <Card as="section" data-testid="loyalty-adjust">
      <h2 className="text-[13px] font-semibold">{t("adjust.title")}</h2>
      <p className="mt-1 text-[12px]" style={{ color: "var(--text-muted-strong)" }}>
        {t("adjust.intro")}
      </p>

      <form className="mt-3 space-y-3" onSubmit={onSubmit} noValidate data-testid="loyalty-adjust-form">
        <div className="grid gap-3 sm:grid-cols-2">
          <FormField label={t("adjust.customer")} required error={thongDiep("customerId", "customer")} htmlFor="loy-adj-customer">
            <Input
              id="loy-adj-customer"
              className="font-mono"
              value={customerId}
              onChange={(e) => setCustomerId(e.target.value)}
              autoComplete="off"
              spellCheck={false}
            />
          </FormField>
          <FormField
            label={t("adjust.amount")}
            required
            hint={t("adjust.amountHint")}
            error={thongDiep("amount", "amount")}
            htmlFor="loy-adj-amount"
          >
            <Input
              id="loy-adj-amount"
              inputMode="decimal"
              value={amount}
              onChange={(e) => setAmount(e.target.value)}
              autoComplete="off"
            />
          </FormField>
        </div>
        <FormField label={t("adjust.ticketId")} required error={thongDiep("ticketId", "ticket")} htmlFor="loy-adj-ticket">
          <Input id="loy-adj-ticket" value={ticketId} onChange={(e) => setTicketId(e.target.value)} autoComplete="off" />
        </FormField>
        <FormField label={t("adjust.reason")} required error={thongDiep("reason", "reason")} htmlFor="loy-adj-reason">
          <Textarea id="loy-adj-reason" rows={3} value={reason} onChange={(e) => setReason(e.target.value)} />
        </FormField>

        <Button type="submit" variant="primary" disabled={dangGui} loading={dangGui} labels={{ loading: t("adjust.submitting") }}>
          {t("adjust.submit")}
        </Button>
      </form>

      {loiMay ? (
        <Alert tone="danger" className="mt-3" data-testid="loyalty-adjust-error">
          {loiMay}
        </Alert>
      ) : null}

      {ketQua ? (
        <Alert tone={trangThai === "Applied" ? "success" : "info"} className="mt-3" data-testid="loyalty-adjust-result">
          <strong>{t("adjust.resultTitle")}.</strong>{" "}
          {trangThai === "Applied"
            ? t("adjust.resultApplied", { amount: dinhDangDiemCoDau(ketQua.amount) })
            : trangThai === "PendingApproval"
              ? t("adjust.resultPending", { amount: dinhDangDiemCoDau(ketQua.amount) })
              : t("adjust.resultOther", { status: ketQua.status ?? "—" })}
        </Alert>
      ) : null}
    </Card>
  );
}
