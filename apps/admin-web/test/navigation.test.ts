import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { THOI_GIAN_CHO_DIEU_HUONG_MS, dieuHuongSauKhiTao, type RouterToiThieu } from "../lib/navigation";

/**
 * **Hồi quy `D-423` / `U52-b8` — lưới hard-nav sau khi tạo mới.**
 *
 * 🚨 Vì sao test này tồn tại: Next `15.5.28` nhúng React canary dính lỗi reconciler (`facebook/react#35821`);
 * `router.push` sau `POST 201` phát RSC 200 nhưng **URL không commit** (trang đứng ở `/…/new`). Helper
 * `dieuHuongSauKhiTao` giữ soft-nav, rồi **chỉ** `window.location.assign(href)` khi pathname vẫn **nguyên nguồn**
 * sau `timeoutMs` — pathname đã đổi thì **không** được cướp điều hướng (`D-423` ⑥(4)).
 *
 * 📌 Test chạy `environment: "node"` (không có DOM): mỗi ca tự `vi.stubGlobal("window", …)` với `location` giả và
 * `assign` là `vi.fn()`; dùng fake timer để khẳng định **đúng mốc** `timeoutMs`.
 */
function cuaSoGia(pathname: string): { pathname: string; assign: ReturnType<typeof vi.fn> } {
  const location = { pathname, assign: vi.fn() };

  // `window.setTimeout` gọi lại `setTimeout` **toàn cục** (đang là fake timer của Vitest) ⇒ `advanceTimersByTime`
  // điều khiển được lưới hard-nav mà không phải chờ 3 giây thật.
  vi.stubGlobal("window", {
    location,
    setTimeout: (ham: () => void, ms: number) => setTimeout(ham, ms),
  });

  return location;
}

function routerGia(): RouterToiThieu & { push: ReturnType<typeof vi.fn> } {
  return { push: vi.fn() };
}

const HREF = "/230222/inventory/bill/8f0c6b0e-1111-4111-8111-222233334444";
const NGUON = "/230222/inventory/bill/new";

describe("dieuHuongSauKhiTao (D-423 / U52-b8)", () => {
  beforeEach(() => {
    vi.useFakeTimers();
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    vi.useRealTimers();
  });

  it("không có `window` (SSR) ⇒ chỉ `router.push`, KHÔNG gọi `assign`", () => {
    expect(typeof window).toBe("undefined");

    const router = routerGia();
    dieuHuongSauKhiTao(router, HREF);

    expect(router.push).toHaveBeenCalledTimes(1);
    expect(router.push).toHaveBeenCalledWith(HREF);
    // Không có `window` để mà `assign`; khẳng định thêm là không có global window nào bị tạo.
    expect((globalThis as { window?: unknown }).window).toBeUndefined();
  });

  it("pathname VẪN nguyên nguồn sau 3000 ms ⇒ `assign` gọi ĐÚNG MỘT lần với `href`", () => {
    const location = cuaSoGia(NGUON);
    const router = routerGia();

    dieuHuongSauKhiTao(router, HREF);
    expect(router.push).toHaveBeenCalledWith(HREF);

    // Chưa tới hạn ⇒ chưa hard-nav.
    vi.advanceTimersByTime(THOI_GIAN_CHO_DIEU_HUONG_MS - 1);
    expect(location.assign).not.toHaveBeenCalled();

    vi.advanceTimersByTime(1);
    expect(location.assign).toHaveBeenCalledTimes(1);
    expect(location.assign).toHaveBeenCalledWith(HREF);

    // Hẹn đúng MỘT lần: chạy thêm thời gian không gọi lại.
    vi.advanceTimersByTime(30_000);
    expect(location.assign).toHaveBeenCalledTimes(1);
  });

  it("pathname ĐÃ ĐỔI trước khi hết giờ ⇒ KHÔNG gọi `assign` (không cướp điều hướng)", () => {
    const location = cuaSoGia(NGUON);
    const router = routerGia();

    dieuHuongSauKhiTao(router, HREF);

    // Soft-nav đã commit (hoặc người dùng đã đi nơi khác) trước khi lưới an toàn nổ.
    location.pathname = HREF;

    vi.advanceTimersByTime(THOI_GIAN_CHO_DIEU_HUONG_MS);
    expect(location.assign).not.toHaveBeenCalled();
  });

  it("`timeoutMs` tuỳ biến 500: chỉ nổ ở 500 ms, không nổ ở 499 ms", () => {
    const location = cuaSoGia(NGUON);
    const router = routerGia();

    dieuHuongSauKhiTao(router, HREF, { timeoutMs: 500 });

    vi.advanceTimersByTime(499);
    expect(location.assign).not.toHaveBeenCalled();

    vi.advanceTimersByTime(1);
    expect(location.assign).toHaveBeenCalledTimes(1);
    expect(location.assign).toHaveBeenCalledWith(HREF);
  });
});
