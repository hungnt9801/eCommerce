"use client";

import { useCallback, useState } from "react";
import { docLoiApi } from "@/lib/api-error";
import { money } from "@/lib/format";
import type { CashSessionDto } from "@/lib/pos";

/** Khối mở ca / kết ca — sở hữu form + 2 thao tác ca; `div.nh-card` giữ trên container. */
export function CashSessionBar({
  session,
  moKetCa,
  warehouseId,
  onSessionChange,
  onDismiss,
  onNotice,
  onError,
}: {
  session: CashSessionDto | null;
  moKetCa: boolean;
  warehouseId: string;
  onSessionChange: (session: CashSessionDto) => void;
  onDismiss: () => void;
  onNotice: (message: string) => void;
  onError: (message: string) => void;
}) {
  const [tienBanGiao, setTienBanGiao] = useState(0);
  const [chiPhiKhac, setChiPhiKhac] = useState(0);
  const [tienDauCa, setTienDauCa] = useState(0);
  const [dangMoCa, setDangMoCa] = useState(false);

  const moCa = useCallback(async () => {
    setDangMoCa(true);
    try {
      const res = await fetch("/api/proxy/v1/pos/sessions/open", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ warehouseId, openingCash: tienDauCa }),
      });

      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        onError(`Mở ca lỗi ${failure.code ?? res.status}: ${failure.message}`);
        return;
      }

      onSessionChange((await res.json()) as CashSessionDto);
      onNotice(`Đã MỞ CA với tiền đầu ca ${money(tienDauCa)} đ.`);
    } catch {
      onError("Không gọi được API mở ca (mất mạng?).");
    } finally {
      setDangMoCa(false);
    }
  }, [onError, onNotice, onSessionChange, tienDauCa, warehouseId]);

  const ketCa = useCallback(async () => {
    if (!session?.id) return;

    try {
      const res = await fetch(`/api/proxy/v1/pos/sessions/${session.id}/close`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ handoverCash: tienBanGiao, otherExpense: chiPhiKhac }),
      });

      if (!res.ok) {
        const failure = docLoiApi(await res.json().catch(() => null), res.status);
        onError(`Kết ca lỗi ${failure.code ?? res.status}: ${failure.message}`);
        return;
      }

      const da = (await res.json()) as CashSessionDto;
      onSessionChange(da);
      onDismiss();
      onNotice(
        `ĐÃ KẾT CA ${da.number} · tiền cuối ca ${money(da.expectedCash)} đ · chênh lệch ${money(da.variance)} đ.`,
      );
    } catch {
      onError("Không gọi được API kết ca (mất mạng?).");
    }
  }, [chiPhiKhac, onDismiss, onError, onNotice, onSessionChange, session?.id, tienBanGiao]);

  if (!moKetCa && session) return null;

  return (
    <div className="nh-card p-3 flex flex-wrap items-end gap-3">
      {!session ? (
        <>
          <div className="text-[13px] font-medium">
            Chưa mở ca ⇒ <b>không bán được</b> (tiền mặt phải có ca để đối chiếu khi kết ca).
          </div>
          <label className="text-[12px]">
            <div style={{ color: "var(--text-muted)" }}>Tiền đầu ca</div>
            <input
              className="nh-input tabular"
              type="number"
              min={0}
              value={tienDauCa}
              onChange={(e) => setTienDauCa(Number(e.target.value))}
              style={{ width: 160 }}
            />
          </label>
          <button type="button" className="nh-btn" disabled={dangMoCa} onClick={() => void moCa()}>
            {dangMoCa ? "Đang mở…" : "Mở ca"}
          </button>
        </>
      ) : (
        <>
          <div className="text-[13px] font-medium">
            Kết ca {session.number} — nhập <b>tiền bàn giao thực tế</b> (đếm két).
          </div>
          <label className="text-[12px]">
            <div style={{ color: "var(--text-muted)" }}>Tiền bàn giao</div>
            <input
              className="nh-input tabular"
              type="number"
              min={0}
              value={tienBanGiao}
              onChange={(e) => setTienBanGiao(Number(e.target.value))}
              style={{ width: 160 }}
            />
          </label>
          <label className="text-[12px]">
            <div style={{ color: "var(--text-muted)" }}>Chi phí khác (tiền mặt)</div>
            <input
              className="nh-input tabular"
              type="number"
              min={0}
              value={chiPhiKhac}
              onChange={(e) => setChiPhiKhac(Number(e.target.value))}
              style={{ width: 150 }}
            />
          </label>
          <button type="button" className="nh-btn" onClick={() => void ketCa()}>
            Kết ca (không quay ngược được)
          </button>
          <button type="button" className="nh-btn" onClick={onDismiss}>
            Đóng
          </button>
        </>
      )}
    </div>
  );
}
