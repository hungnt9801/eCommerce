"use client";

import { useCallback, useEffect, useState } from "react";
import { docLoiApi } from "@/lib/api-error";
import { money } from "@/lib/format";
import {
  type CreateRetailBillResultDto,
  type OutboxItem,
  type TabHoaDon,
  dayVaoOutbox,
  docOutbox,
  docTabs,
  luuTab,
  tabMoi,
  thanhPayload,
  xoaOutbox,
  xoaTab,
} from "@/lib/pos";

type ThamSo = {
  business: string;
  warehouseId: string;
  sessionId: string | null;
  onTabCreated?: () => void;
};

/** State + thao tác tab/outbox của POS — **cửa duy nhất** đọc/ghi IndexedDB qua `lib/pos`. */
export function usePosTabs({ business, warehouseId, sessionId, onTabCreated }: ThamSo) {
  const [tabs, setTabs] = useState<TabHoaDon[]>([]);
  const [activeId, setActiveId] = useState<string | null>(null);
  const [outbox, setOutbox] = useState<OutboxItem[]>([]);
  const [thongBao, setThongBao] = useState<string | null>(null);
  const [loiHeThong, setLoiHeThong] = useState<string | null>(null);
  const [dangTai, setDangTai] = useState(true);

  const tab = tabs.find((t) => t.clientBillId === activeId) ?? null;

  // ── Khôi phục tab + outbox từ IndexedDB (F5 không mất tab) ─────────────────────────────────────
  useEffect(() => {
    let huy = false;

    (async () => {
      try {
        const daLuu = await docTabs();
        const cho = await docOutbox();

        if (huy) return;

        if (daLuu.length === 0) {
          const moi = tabMoi();
          setTabs([moi]);
          setActiveId(moi.clientBillId);
          await luuTab(moi);
        } else {
          // 🔒 Giữ **THỨ TỰ tab** như lúc thu ngân đang làm: `getAll()` của IndexedDB trả theo khoá
          // (`clientBillId` = UUID ngẫu nhiên) ⇒ không sắp lại thì sau F5 tab **đổi chỗ** (đã đo được).
          const daSap = [...daLuu].sort((a, b) => (a.taoLuc ?? "").localeCompare(b.taoLuc ?? ""));

          setTabs(daSap);
          setActiveId(daSap[0].clientBillId);
        }

        setOutbox(cho);
      } catch (e) {
        setLoiHeThong(
          e instanceof Error ? e.message : "Không đọc được IndexedDB ⇒ tab hoá đơn KHÔNG được lưu trên máy.",
        );
      } finally {
        setDangTai(false);
      }
    })();

    return () => {
      huy = true;
    };
  }, []);

  const capNhat = useCallback((id: string, sua: (t: TabHoaDon) => TabHoaDon) => {
    setTabs((cu) => {
      const moi = cu.map((t) => (t.clientBillId === id ? sua(t) : t));
      const daSua = moi.find((t) => t.clientBillId === id);

      if (daSua) {
        // 📌 Lưu bất đồng bộ: lỗi ghi IndexedDB KHÔNG được làm sập màn bán hàng (đang có khách chờ).
        void luuTab(daSua).catch(() => setLoiHeThong("Không ghi được IndexedDB ⇒ tab có thể mất khi F5."));
      }

      return moi;
    });
  }, []);

  const themTab = useCallback(() => {
    const moi = tabMoi();
    setTabs((cu) => [...cu, moi]);
    setActiveId(moi.clientBillId);
    void luuTab(moi);
    onTabCreated?.();
  }, [onTabCreated]);

  const dongTab = useCallback(
    (id: string) => {
      setTabs((cu) => {
        const moi = cu.filter((t) => t.clientBillId !== id);

        if (moi.length === 0) {
          const thay = tabMoi();
          void luuTab(thay);
          setActiveId(thay.clientBillId);
          return [thay];
        }

        if (activeId === id) {
          setActiveId(moi[0].clientBillId);
        }

        return moi;
      });

      void xoaTab(id);
    },
    [activeId],
  );

  const luuOffline = useCallback(
    async (payload: ReturnType<typeof thanhPayload>, clientBillId: string) => {
      const item: OutboxItem = { clientBillId, payload, luc: new Date().toISOString() };

      try {
        await dayVaoOutbox(item);
        setOutbox((cu) => [...cu.filter((x) => x.clientBillId !== clientBillId), item]);
        setThongBao(
          "MẤT MẠNG — hoá đơn đã lưu trên MÁY và xếp hàng đồng bộ. Bấm “Đồng bộ” khi có mạng (không tạo trùng).",
        );
        dongTab(clientBillId);
      } catch {
        capNhat(clientBillId, (t) => ({
          ...t,
          trangThai: "error",
          loi: "KHÔNG lưu được vào IndexedDB ⇒ hoá đơn CHƯA được ghi ở đâu cả. Báo quản lý NGAY.",
        }));
      }
    },
    [capNhat, dongTab],
  );

  // ── LƯU (F9) / LƯU + IN (F10) ────────────────────────────────────────────────────────────────
  const luu = useCallback(
    async (inAn: boolean) => {
      if (!tab) return;

      if (tab.lines.length === 0) {
        setThongBao("Hoá đơn CHƯA có dòng hàng — quét mã hoặc tìm sản phẩm trước (F3).");
        return;
      }

      const payload = thanhPayload({ ...tab, trangThai: "saving" }, warehouseId, sessionId);

      capNhat(tab.clientBillId, (t) => ({ ...t, trangThai: "saving", loi: null }));

      try {
        const res = await fetch("/api/proxy/v1/pos/bills", {
          method: "POST",
          headers: { "Content-Type": "application/json", "Idempotency-Key": tab.clientBillId },
          body: JSON.stringify(payload),
        });

        if (res.status === 401 || res.status === 403) {
          const body = await res.json().catch(() => null);
          const failure = docLoiApi(body, res.status);

          capNhat(tab.clientBillId, (t) => ({
            ...t,
            trangThai: "error",
            loi: failure.code ? `${failure.code} — ${failure.message}` : failure.message,
          }));

          return;
        }

        if (!res.ok) {
          const body = await res.json().catch(() => null);
          const failure = docLoiApi(body, res.status);

          // 📌 5xx = server/sự cố ⇒ **đưa vào outbox** thay vì bắt thu ngân nhập lại (đúng tinh thần offline).
          if (res.status >= 500) {
            await luuOffline(payload, tab.clientBillId);
            return;
          }

          capNhat(tab.clientBillId, (t) => ({
            ...t,
            trangThai: "error",
            loi: failure.code ? `${failure.code} — ${failure.message}` : failure.message,
          }));

          return;
        }

        const ketQua = (await res.json()) as CreateRetailBillResultDto;
        const soHoaDon = ketQua.bill?.number ?? "(không có số)";

        setThongBao(
          ketQua.alreadyExisted
            ? `Hoá đơn ${soHoaDon} ĐÃ được lưu trước đó (gửi lại) — không tạo hoá đơn thứ hai.`
            : `Đã lưu hoá đơn ${soHoaDon} · phải trả ${money(ketQua.bill?.totalPayment ?? 0)} đ` +
                (Number(ketQua.bill?.debtAmount ?? 0) > 0 ? ` · còn nợ ${money(ketQua.bill?.debtAmount)} đ` : ""),
        );

        dongTab(tab.clientBillId);

        if (inAn && ketQua.bill?.id) {
          window.open(`/${business}/print/bill/${ketQua.bill.id}`, "_blank", "width=420,height=640");
        }
      } catch {
        // 🚨 MẤT MẠNG: `fetch` ném `TypeError` ⇒ lưu máy, KHÔNG báo "lỗi hệ thống" (thu ngân sẽ tưởng mất bill).
        await luuOffline(payload, tab.clientBillId);
      }
    },
    [business, capNhat, dongTab, luuOffline, sessionId, tab, warehouseId],
  );

  const dongBo = useCallback(async () => {
    if (outbox.length === 0) {
      setThongBao("Không có hoá đơn nào đang chờ đồng bộ.");
      return;
    }

    let thanhCong = 0;
    let thatBai = 0;

    for (const item of outbox) {
      try {
        const res = await fetch("/api/proxy/v1/pos/bills", {
          method: "POST",
          headers: { "Content-Type": "application/json", "Idempotency-Key": item.clientBillId },
          body: JSON.stringify(item.payload),
        });

        // 📌 200 **và** lỗi nghiệp vụ 403: gửi lại hoá đơn đã tồn tại là **thành công** với outbox
        //    (hoá đơn đã ở server, chỉ là mình chưa biết) — trừ khi mã là trùng-khoá-khác-nội-dung.
        if (res.ok) {
          thanhCong++;
          await xoaOutbox(item.clientBillId);
          continue;
        }

        const body = await res.json().catch(() => null);
        const failure = docLoiApi(body, res.status);

        if (failure.code === "eCommerce:Pos:0026") {
          thanhCong++;
          await xoaOutbox(item.clientBillId);
          continue;
        }

        thatBai++;
        setLoiHeThong(`Hoá đơn ${item.clientBillId.slice(0, 8)}… lỗi ${failure.code ?? res.status}: ${failure.message}`);
      } catch {
        thatBai++;
      }
    }

    setOutbox(await docOutbox().catch(() => []));
    setThongBao(`Đồng bộ xong: ${thanhCong} thành công · ${thatBai} còn chờ (mất mạng lại).`);
  }, [outbox]);

  return {
    tabs,
    activeId,
    setActiveId,
    outbox,
    thongBao,
    loiHeThong,
    setThongBao,
    setLoiHeThong,
    dangTai,
    capNhat,
    themTab,
    dongTab,
    luu,
    dongBo,
  };
}
