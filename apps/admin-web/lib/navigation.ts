/**
 * Điều hướng **sau khi tạo mới** thành công — lưới an toàn cho lỗi reconciler của React canary
 * nhúng trong Next `15.5.28` (`facebook/react#35821`, sửa ở `#36134`; Next 15.5.x chưa có bản sửa).
 *
 * 📌 **TRIỆU CHỨNG (đo được, `D-423`):** `POST` tạo phiếu trả `201` có `id`; `router.push('/…/<id>')`
 * phát request RSC trả `200` nhưng URL **không commit** — trang vẫn đứng ở `/…/new`. Nguyên nhân nằm ở
 * tầng framework (transition suspend trên Flight/RSC wakeable resolve đồng bộ ⇒ mất ping), gated bởi
 * `loading.tsx`; `D-423` chọn workaround phía sản phẩm, **không** nâng Next / không bỏ `loading.tsx`.
 *
 * 📌 **CÁCH LÀM:** vẫn để `router.push` chạy soft-nav như bình thường; ghi `pathname` **nguồn** trước,
 * rồi hẹn **một** lần `timeoutMs` (mặc định `3000`). Trong callback **chỉ** hard-nav
 * (`window.location.assign`) khi `pathname` vẫn **bằng** nguồn — tức soft-nav chưa commit và người dùng
 * chưa đi nơi khác. Pathname đã đổi ⇒ **no-op**, không cướp điều hướng của người dùng (`D-423` ⑥(4)).
 *
 * `timeoutMs = 3000` vì < `expect.timeout` 15 000 của E2E (còn 12 s tải/render) và > độ trễ transition
 * bình thường trên CI. Hàm này gọi được trong test thuần (truyền router giả).
 */

/** Phần router cần dùng — `AppRouterInstance` của Next thoả mãn cấu trúc này. */
export interface RouterToiThieu {
  push(href: string): void;
}

export interface TuyChonDieuHuong {
  /** Thời gian chờ soft-nav commit trước khi hard-nav. Mặc định `3000` ms (`D-423`). */
  timeoutMs?: number;
}

export const THOI_GIAN_CHO_DIEU_HUONG_MS = 3000;

/**
 * Điều hướng tới `href` sau khi tạo thành công, kèm lưới an toàn hard-nav.
 *
 * @param router Router của App Router (`useRouter()`).
 * @param href Đường dẫn đích (tuyệt đối trong app, vd `/<business>/inventory/bill/<id>`).
 * @param options `timeoutMs` — mặc định `3000` ms.
 */
export function dieuHuongSauKhiTao(
  router: RouterToiThieu,
  href: string,
  options: TuyChonDieuHuong = {},
): void {
  // SSR: không có `window` ⇒ chỉ soft-nav, không chạm API trình duyệt.
  if (typeof window === "undefined") {
    router.push(href);
    return;
  }

  const timeoutMs = options.timeoutMs ?? THOI_GIAN_CHO_DIEU_HUONG_MS;
  const pathnameNguon = window.location.pathname;

  router.push(href);

  window.setTimeout(() => {
    // Chỉ hard-nav khi vẫn đứng nguyên ở pathname nguồn (soft-nav chưa commit).
    // Pathname đã đổi ⇒ người dùng/transition đã đi tiếp, không can thiệp.
    if (window.location.pathname === pathnameNguon) {
      window.location.assign(href);
    }
  }, timeoutMs);
}
