"use client";

import { useCallback, useEffect, useRef, useState, type RefObject } from "react";
import { money } from "@/lib/format";
import type { DongDraft, TabHoaDon } from "@/lib/pos";

type SanPham = {
  sku: string;
  name: string;
  price: number | null;
  barcode?: string | null;
};

/** Ô tìm/quét + danh sách gợi ý — sở hữu `q/ketQuaTim/dangTim`, thêm dòng vào tab đang mở. */
export function ProductSearchPanel({
  tab,
  capNhat,
  inputRef,
}: {
  tab: TabHoaDon;
  capNhat: (id: string, sua: (t: TabHoaDon) => TabHoaDon) => void;
  inputRef: RefObject<HTMLInputElement | null>;
}) {
  const [q, setQ] = useState("");
  const [ketQuaTim, setKetQuaTim] = useState<SanPham[]>([]);
  const [dangTim, setDangTim] = useState(false);
  const hopTim = useRef<HTMLDivElement | null>(null);

  // ── Tìm sản phẩm / quét mã vạch ────────────────────────────────────────────────────────────────
  useEffect(() => {
    const tu = q.trim();

    if (tu.length < 2) {
      setKetQuaTim([]);
      return;
    }

    const hen = setTimeout(async () => {
      setDangTim(true);
      try {
        // 📌 Ưu tiên **tra mã vạch** khi chuỗi trông như mã (không dấu cách, ≥ 6 ký tự): barcode là
        // thứ máy quét gửi vào; tra theo `q` trước sẽ ra danh sách rồi bắt thu ngân bấm chọn — chậm hơn.
        if (/^[0-9A-Za-z._-]{6,}$/.test(tu)) {
          const tra = await fetch(`/api/proxy/v1/products/lookup?barcode=${encodeURIComponent(tu)}`);

          if (tra.ok) {
            const sp = (await tra.json()) as {
              id?: string;
              name?: string;
              sku?: string | null;
              barcode?: string | null;
              price?: number | null;
            };

            if (sp.sku) {
              setKetQuaTim([{ sku: sp.sku, name: sp.name ?? sp.sku, price: sp.price ?? null, barcode: sp.barcode }]);
              return;
            }
          }
        }

        const res = await fetch(`/api/proxy/v1/products?q=${encodeURIComponent(tu)}&pageSize=8`);

        if (!res.ok) {
          setKetQuaTim([]);
          return;
        }

        const body = (await res.json()) as { items?: Array<Record<string, unknown>> | null };
        const ds = (body.items ?? [])
          .map((x) => ({
            sku: typeof x.sku === "string" ? x.sku : "",
            name: typeof x.name === "string" ? x.name : "",
            price: typeof x.price === "number" ? x.price : null,
            barcode: typeof x.barcode === "string" ? x.barcode : null,
          }))
          .filter((x) => x.sku.length > 0);

        setKetQuaTim(ds);
      } finally {
        setDangTim(false);
      }
    }, 250);

    return () => clearTimeout(hen);
  }, [q]);

  // Bấm ra ngoài khối này thì đóng danh sách gợi ý.
  useEffect(() => {
    function xuLy(e: MouseEvent) {
      if (hopTim.current && !hopTim.current.contains(e.target as Node)) {
        setKetQuaTim([]);
      }
    }

    document.addEventListener("mousedown", xuLy);
    return () => document.removeEventListener("mousedown", xuLy);
  }, []);

  const themDong = useCallback(
    (sp: SanPham) => {
      if (!tab) return;

      capNhat(tab.clientBillId, (t) => {
        const cu = t.lines.findIndex((d) => d.sku === sp.sku);

        if (cu >= 0) {
          // 📌 "Quét 2 lần = SL 2" — đúng Nhanh; thu ngân không phải sửa cột SL cho món thường.
          const lines = t.lines.map((d, i) => (i === cu ? { ...d, quantity: d.quantity + 1 } : d));
          return { ...t, lines };
        }

        const dong: DongDraft = {
          sku: sp.sku,
          productName: sp.name,
          quantity: 1,
          unitPrice: sp.price ?? 0,
          discountAmount: 0,
          vatPercent: null,
        };

        return { ...t, lines: [...t.lines, dong] };
      });

      setQ("");
      setKetQuaTim([]);
      inputRef.current?.focus();
    },
    [capNhat, inputRef, tab],
  );

  return (
    <div ref={hopTim} className="relative">
      <input
        ref={inputRef}
        className="nh-input w-full"
        placeholder="Quét mã vạch hoặc gõ tên/mã/SKU (F3)…"
        value={q}
        onChange={(e) => setQ(e.target.value)}
        onKeyDown={(e) => {
          if (e.key === "Enter" && ketQuaTim.length > 0) {
            e.preventDefault();
            themDong(ketQuaTim[0]);
          }
        }}
      />

      {q.trim().length >= 2 && (
        <div
          className="absolute z-20 left-0 right-0 mt-1 nh-card shadow-lg max-h-[280px] overflow-auto"
          style={{ background: "var(--bg-surface)" }}
        >
          {dangTim && (
            <div className="px-3 py-2 text-[12px]" style={{ color: "var(--text-muted)" }}>
              Đang tìm…
            </div>
          )}

          {!dangTim && ketQuaTim.length === 0 && (
            <div className="px-3 py-2 text-[12px]" style={{ color: "var(--text-muted)" }}>
              Không thấy sản phẩm có SKU khớp “{q.trim()}”.
            </div>
          )}

          {ketQuaTim.map((sp) => (
            <button
              key={sp.sku}
              type="button"
              onClick={() => themDong(sp)}
              className="w-full text-left px-3 py-2 hover:bg-[#f8fafc] border-b last:border-b-0"
              style={{ borderColor: "var(--border)" }}
            >
              <div className="flex items-center justify-between gap-3">
                <span className="text-[13px] font-medium">{sp.name}</span>
                <span className="text-[12px] tabular" style={{ color: "var(--text-muted)" }}>
                  {sp.sku}
                </span>
              </div>
              <div className="text-[11px] tabular" style={{ color: "var(--text-muted)" }}>
                {sp.barcode ? `Barcode ${sp.barcode} · ` : ""}
                {sp.price === null ? "CHƯA có giá" : `${money(sp.price)} đ`}
              </div>
            </button>
          ))}
        </div>
      )}
    </div>
  );
}
