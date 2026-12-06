"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import { useTranslations } from "next-intl";
import { Combobox, type ComboboxItem } from "@ecommerce/ui/primitives/Combobox";
import type { components } from "@ecommerce/api-client/schema";
import { money } from "@/lib/format";

type ProductItem = components["schemas"]["eCommerce.HttpApi.Dtos.ProductListItemDto"];

export type PickedProduct = {
  id: string;
  code: string;
  name: string;
  sku: string;
  /** Giá bán (để hiển thị trong danh sách chọn) — **không** gửi lên API phiếu kho (dòng phiếu không có giá). */
  price: number | null;
};

/**
 * **ProductPicker** cho dòng phiếu kho (04 §5 màn #8) — gõ tên/mã/SKU, chọn 1 sản phẩm ⇒ điền **SKU** vào dòng.
 *
 * 🔒 Giữ **T3** (thành phần nghiệp vụ sống ở app); ruột dùng `Combobox` T1
 * (`docs/ui/07-shell-thi-diem.md` §3.9 hàng 2, vá A-12: kết quả có `role="option"`,
 * duyệt được bằng ↑/↓, `Esc` trả focus về nút mở).
 * 📌 Gọi qua **BFF** `/api/proxy/v1/products` (D-12: access token không rời server) — **không** đổi API.
 * 📌 `q` < 2 ký tự thì **không** gọi API: gõ từng ký tự mà mỗi ký tự một request là tự làm nghẽn.
 * ⚠️ Sản phẩm **chưa có SKU** (chưa tạo ĐVT gốc) thì không chọn được — đó là dữ liệu chưa đủ, không phải lỗi UI.
 */
export function ProductPicker({
  onPick,
  placeholder,
}: {
  onPick: (product: PickedProduct) => void;
  placeholder?: string;
}) {
  const t = useTranslations("common.inventoryBillNew.picker");
  const [items, setItems] = useState<PickedProduct[]>([]);
  const [dangTai, setDangTai] = useState(false);
  const [loi, setLoi] = useState(false);
  const [giaTri, setGiaTri] = useState<string | null>(null);
  const henRef = useRef<ReturnType<typeof setTimeout> | null>(null);
  const luotRef = useRef(0);

  useEffect(
    () => () => {
      if (henRef.current) clearTimeout(henRef.current);
    },
    [],
  );

  const timKiem = useCallback(async (tuKhoa: string) => {
    const luot = ++luotRef.current;
    setDangTai(true);
    setLoi(false);

    try {
      const res = await fetch(`/api/proxy/v1/products?q=${encodeURIComponent(tuKhoa)}&pageSize=8`);
      if (luot !== luotRef.current) return;

      if (!res.ok) {
        setLoi(true);
        setItems([]);
        return;
      }

      const body = (await res.json()) as { items?: ProductItem[] | null };
      if (luot !== luotRef.current) return;

      setItems(
        (body.items ?? [])
          .filter((p): p is ProductItem & { sku: string } => typeof p.sku === "string" && p.sku.length > 0)
          .map((p) => ({ id: p.id ?? "", code: p.code ?? "", name: p.name ?? "", sku: p.sku, price: p.price ?? null })),
      );
    } catch {
      if (luot !== luotRef.current) return;
      setLoi(true);
      setItems([]);
    } finally {
      if (luot === luotRef.current) setDangTai(false);
    }
  }, []);

  // Combobox gọi `onSearch` mỗi lần gõ; debounce 300 ms + ngưỡng 2 ký tự như trước.
  const timKiemSau = useCallback(
    (q: string) => {
      if (henRef.current) clearTimeout(henRef.current);
      const tuKhoa = q.trim();

      if (tuKhoa.length < 2) {
        luotRef.current += 1; // huỷ lượt đang bay nếu có
        setItems([]);
        setLoi(false);
        setDangTai(false);
        return;
      }

      setDangTai(true);
      setLoi(false);
      henRef.current = setTimeout(() => {
        void timKiem(tuKhoa);
      }, 300);
    },
    [timKiem],
  );

  function chon(giaTriChon: string) {
    const product = items.find((p) => p.sku === giaTriChon);
    // Luôn xoá lựa chọn để trigger hiện lại placeholder: chọn xong là điền vào dòng, không giữ "đã chọn".
    setGiaTri(null);
    if (!product) return;
    onPick(product);
    setItems([]);
  }

  const tuyChon: ComboboxItem[] = items.map((p) => ({
    value: p.sku,
    keywords: [p.code, p.sku],
    label: (
      <span className="block">
        <span className="block text-[13px] font-medium">{p.name}</span>
        <span className="block text-[11px] tabular" style={{ color: "var(--text-muted)" }}>
          {p.sku} · {p.code}
          {typeof p.price === "number" ? ` · ${money(p.price)} đ` : ""}
        </span>
      </span>
    ),
  }));

  return (
    <Combobox
      items={tuyChon}
      labels={{ empty: t("empty"), clear: t("clear"), loading: t("loading"), error: t("error") }}
      value={giaTri}
      onValueChange={(value) => {
        if (typeof value === "string") chon(value);
      }}
      onSearch={timKiemSau}
      loading={dangTai}
      error={loi}
      placeholder={placeholder ?? t("placeholder")}
      searchPlaceholder={placeholder ?? t("placeholder")}
      ariaLabel={t("aria")}
    />
  );
}
