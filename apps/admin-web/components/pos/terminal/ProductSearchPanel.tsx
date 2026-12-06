"use client";

import { useCallback, useEffect, useId, useRef, useState, type RefObject } from "react";
import { useTranslations } from "next-intl";
import { Button } from "@ecommerce/ui/primitives/Button";
import { Card } from "@ecommerce/ui/primitives/Card";
import { Input } from "@ecommerce/ui/primitives/Input";
import { Kbd } from "@ecommerce/ui/primitives/Kbd";
import { ToggleGroup, ToggleGroupItem } from "@ecommerce/ui/primitives/ToggleGroup";
import { money } from "@/lib/format";
import type { DongDraft, TabHoaDon } from "@/lib/pos";

type SanPham = {
  sku: string;
  name: string;
  price: number | null;
  barcode?: string | null;
};

/** 3 chế độ quét — định nghĩa tạm của `D-387` (BR-07); không đổi payload/API/`pageSize`. */
type CheDoTim = "scan" | "search" | "quantity";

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
  const t = useTranslations("common.pos");
  const [q, setQ] = useState("");
  const [ketQuaTim, setKetQuaTim] = useState<SanPham[]>([]);
  const [dangTim, setDangTim] = useState(false);
  const [cheDo, setCheDo] = useState<CheDoTim>("scan");
  const [soLuong, setSoLuong] = useState(1);
  const [dangMo, setDangMo] = useState(true);
  const [chiSoChon, setChiSoChon] = useState(0);
  const hopTim = useRef<HTMLDivElement | null>(null);
  const listId = useId();

  const moDanhSach = dangMo && q.trim().length >= 2;

  // Bàn phím ↑/↓ di chuyển `option`; đổi kết quả ⇒ quay về mục đầu.
  useEffect(() => {
    setChiSoChon(0);
  }, [ketQuaTim]);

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
        // 📌 Chế độ `search` bỏ nhánh barcode; `scan`/`quantity` ưu tiên **tra mã vạch** khi chuỗi
        // trông như mã (không dấu cách, ≥ 6 ký tự): barcode là thứ máy quét gửi vào; tra theo `q`
        // trước sẽ ra danh sách rồi bắt thu ngân bấm chọn — chậm hơn.
        if (cheDo !== "search" && /^[0-9A-Za-z._-]{6,}$/.test(tu)) {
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
  }, [q, cheDo]);

  // Bấm ra ngoài khối này thì đóng danh sách gợi ý.
  useEffect(() => {
    function xuLy(e: MouseEvent) {
      if (hopTim.current && !hopTim.current.contains(e.target as Node)) {
        setKetQuaTim([]);
        setDangMo(false);
      }
    }

    document.addEventListener("mousedown", xuLy);
    return () => document.removeEventListener("mousedown", xuLy);
  }, []);

  const themDong = useCallback(
    (sp: SanPham, soLuongThem = 1) => {
      if (!tab) return;

      const sl = soLuongThem > 0 ? soLuongThem : 1;

      capNhat(tab.clientBillId, (t0) => {
        const cu = t0.lines.findIndex((d) => d.sku === sp.sku);

        if (cu >= 0) {
          // 📌 "Quét 2 lần = SL 2" — đúng Nhanh; chế độ `quantity` cộng đúng SL đã nhập.
          const lines = t0.lines.map((d, i) => (i === cu ? { ...d, quantity: d.quantity + sl } : d));
          return { ...t0, lines };
        }

        const dong: DongDraft = {
          sku: sp.sku,
          productName: sp.name,
          quantity: sl,
          unitPrice: sp.price ?? 0,
          discountAmount: 0,
          vatPercent: null,
        };

        return { ...t0, lines: [...t0.lines, dong] };
      });

      setQ("");
      setKetQuaTim([]);
      setDangMo(false);
      if (cheDo === "quantity") setSoLuong(1);
      inputRef.current?.focus();
    },
    [capNhat, cheDo, inputRef, tab],
  );

  const soLuongThem = cheDo === "quantity" ? soLuong : 1;

  return (
    <div ref={hopTim} className="flex flex-wrap items-center gap-2">
      <div className="relative min-w-0 flex-1">
        <Input
          ref={inputRef}
          className="w-full pr-12"
          placeholder={t("search.placeholder")}
          value={q}
          role="combobox"
          aria-label={t("search.label")}
          aria-autocomplete="list"
          aria-expanded={moDanhSach}
          aria-controls={ketQuaTim.length > 0 ? listId : undefined}
          aria-activedescendant={
            moDanhSach && ketQuaTim.length > 0 && chiSoChon < ketQuaTim.length
              ? `${listId}-${chiSoChon}`
              : undefined
          }
          aria-keyshortcuts="F3"
          autoComplete="off"
          spellCheck={false}
          onChange={(e) => {
            setQ(e.target.value);
            setDangMo(true);
          }}
          onKeyDown={(e) => {
            if (e.key === "Escape") {
              if (moDanhSach) {
                e.preventDefault();
                setDangMo(false);
              }
              inputRef.current?.focus();
              return;
            }

            if (!moDanhSach || ketQuaTim.length === 0) return;

            if (e.key === "ArrowDown") {
              e.preventDefault();
              setChiSoChon((i) => Math.min(i + 1, ketQuaTim.length - 1));
              return;
            }

            if (e.key === "ArrowUp") {
              e.preventDefault();
              setChiSoChon((i) => Math.max(i - 1, 0));
              return;
            }

            if (e.key === "Enter") {
              e.preventDefault();
              themDong(ketQuaTim[chiSoChon] ?? ketQuaTim[0], soLuongThem);
            }
          }}
        />
        <span className="pointer-events-none absolute inset-y-0 right-2 flex items-center" aria-hidden="true">
          <Kbd>F3</Kbd>
        </span>

        {moDanhSach && (
          <Card padding="none" className="absolute z-20 left-0 right-0 mt-1 shadow-lg! max-h-[280px] overflow-auto">
            {dangTim && (
              <div className="px-3 py-2 text-[12px] text-[var(--text-muted)]">{t("search.loading")}</div>
            )}

            {!dangTim && ketQuaTim.length === 0 && (
              <div className="px-3 py-2 text-[12px] text-[var(--text-muted)]">
                {t("search.noResult", { q: q.trim() })}
              </div>
            )}

            {ketQuaTim.length > 0 && (
              <div id={listId} role="listbox" aria-label={t("search.label")}>
                {ketQuaTim.map((sp, i) => (
                  <div
                    key={sp.sku}
                    id={`${listId}-${i}`}
                    role="option"
                    aria-selected={i === chiSoChon}
                    tabIndex={-1}
                    onMouseEnter={() => setChiSoChon(i)}
                    className={`border-b border-[var(--border)] last:border-b-0 ${
                      i === chiSoChon ? "bg-[var(--surface-row-hover)]" : ""
                    }`}
                  >
                    {/* E2E `04-ban-le.spec.ts` chọn theo `getByRole("button", { name: /tên SP/ })`. */}
                    <Button
                      type="button"
                      variant="ghost"
                      onClick={() => themDong(sp, soLuongThem)}
                      className="w-full text-left px-3 py-2"
                      style={{
                        height: "auto",
                        padding: "8px 12px",
                        flexDirection: "column",
                        alignItems: "stretch",
                        justifyContent: "flex-start",
                        gap: 0,
                        whiteSpace: "normal",
                      }}
                    >
                      <div className="flex items-center justify-between gap-3">
                        <span className="text-[13px] font-medium">{sp.name}</span>
                        <span className="text-[12px] tabular text-[var(--text-muted)]">{sp.sku}</span>
                      </div>
                      <div className="text-[11px] tabular text-[var(--text-muted)]">
                        {sp.barcode ? `${t("search.barcode", { code: sp.barcode })} · ` : ""}
                        {sp.price === null ? t("search.noPrice") : money(sp.price)}
                      </div>
                    </Button>
                  </div>
                ))}
              </div>
            )}
          </Card>
        )}
      </div>

      {cheDo === "quantity" && (
        <Input
          type="number"
          min={0.001}
          step="0.001"
          className="w-20 tabular text-right"
          aria-label={t("cart.quantity")}
          value={Number.isFinite(soLuong) ? soLuong : 1}
          onChange={(e) => setSoLuong(Number(e.target.value))}
        />
      )}

      <ToggleGroup
        type="single"
        value={cheDo}
        onValueChange={(v) => {
          if (v) setCheDo(v as CheDoTim);
        }}
        aria-label={t("search.mode")}
        size="sm"
      >
        <ToggleGroupItem value="scan">{t("search.modeScan")}</ToggleGroupItem>
        <ToggleGroupItem value="search">{t("search.modeSearch")}</ToggleGroupItem>
        <ToggleGroupItem value="quantity">{t("search.modeQuantity")}</ToggleGroupItem>
      </ToggleGroup>
    </div>
  );
}
