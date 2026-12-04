"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { useTranslations } from "next-intl";
import { Alert } from "@ecommerce/ui/primitives/Alert";
import { Button } from "@ecommerce/ui/primitives/Button";
import { docLoiApi } from "@/lib/api-error";

type KetQua = { ok: boolean; text: string; code?: string | null };

/**
 * **Nút ghi sổ / huỷ phiếu** trên màn chi tiết phiếu (màn #8).
 *
 * 🚨 Ba bất biến của `WP-04` mà UI **phải** tôn trọng (nếu không, người dùng mất niềm tin):
 * 1. **Ghi sổ mới đổi tồn** — phiếu `Draft` không ảnh hưởng kho ⇒ chữ dưới nút nói rõ.
 * 2. **Ghi sổ lần hai bị chặn** (`eCommerce:Inventory:0010`) — nút biến mất khi `Posted`;
 *    nếu tab khác đã ghi sổ trước, lời gọi này trả **403 + mã** và UI hiện **mã**, không hiện "lỗi 403".
 * 3. **Phiếu đã ghi sổ không huỷ được** (`0013`) — chỉ tạo phiếu đảo.
 *
 * 🔒 `WP-47`/`U47-3` (`docs/ui/07-shell-thi-diem.md` §3.9): **0 đổi API/hành vi** — cùng lời gọi
 *    `/api/proxy/v1/stock/bills/{id}/{post|cancel}`, cùng điều kiện `Draft`, cùng mã lỗi; chỉ đổi lớp trình
 *    bày (kết quả dùng `Alert` token hoá, chuỗi qua `next-intl` `common.billActions`).
 */
export function BillActions({
  billId,
  status,
  onDoneHref,
}: {
  billId: string;
  status: string;
  /** Đích quay về sau khi huỷ; bỏ trống ⇒ ở lại trang chi tiết và làm mới. */
  onDoneHref?: string;
}) {
  const t = useTranslations("common.billActions");
  const router = useRouter();
  const [dangChay, setDangChay] = useState<"post" | "cancel" | null>(null);
  const [ketQua, setKetQua] = useState<KetQua | null>(null);

  async function goi(action: "post" | "cancel") {
    setDangChay(action);
    setKetQua(null);

    try {
      const res = await fetch(`/api/proxy/v1/stock/bills/${billId}/${action}`, { method: "POST" });

      const raw = await res.text();
      let body: unknown = null;
      try {
        body = raw.length > 0 ? JSON.parse(raw) : null;
      } catch {
        body = null;
      }

      if (!res.ok) {
        const loi = docLoiApi(body, res.status);
        setKetQua({ ok: false, text: loi.message, code: loi.code });
        return;
      }

      if (action === "post") {
        const soButToan =
          body && typeof body === "object" && "postedEntries" in body
            ? Number((body as { postedEntries?: number }).postedEntries ?? 0)
            : 0;

        setKetQua({ ok: true, text: t("postedOk", { count: String(soButToan) }) });
        router.refresh();
        return;
      }

      setKetQua({ ok: true, text: t("cancelledOk") });

      if (onDoneHref) {
        router.push(onDoneHref);
      } else {
        router.refresh();
      }
    } catch {
      setKetQua({ ok: false, text: t("proxyError") });
    } finally {
      setDangChay(null);
    }
  }

  return (
    <div className="space-y-2">
      <div className="flex items-center gap-2">
        {status === "Draft" ? (
          <>
            <Button
              type="button"
              variant="primary"
              style={{ paddingInline: "14px" }}
              disabled={dangChay !== null}
              onClick={() => goi("post")}
            >
              {dangChay === "post" ? t("posting") : t("post")}
            </Button>
            <Button
              type="button"
              variant="secondary"
              style={{ paddingInline: "14px" }}
              disabled={dangChay !== null}
              onClick={() => goi("cancel")}
            >
              {dangChay === "cancel" ? t("cancelling") : t("cancel")}
            </Button>
          </>
        ) : (
          <span className="text-[12px]" style={{ color: "var(--text-muted)" }}>
            {status === "Posted" ? t("postedOnly") : t("cancelledOnly")}
          </span>
        )}
      </div>

      {status === "Draft" && (
        <p className="text-[11px]" style={{ color: "var(--text-muted)" }}>
          {t.rich("repostBlocked", { code: (chunks) => <code>{chunks}</code> })}
        </p>
      )}

      {ketQua && (
        <Alert tone={ketQua.ok ? "success" : "danger"}>
          <div>{ketQua.text}</div>
          {ketQua.code && (
            <div className="mt-0.5 tabular" style={{ fontSize: 11 }}>
              {t("codeLabel")} <code>{ketQua.code}</code>
            </div>
          )}
        </Alert>
      )}
    </div>
  );
}

export default BillActions;
