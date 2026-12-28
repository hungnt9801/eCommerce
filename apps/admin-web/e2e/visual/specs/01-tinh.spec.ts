/**
 * **27 ảnh chuẩn — phần TĨNH (19 route)** (`UI-41` / `U41-3`, `D-331`).
 *
 * Mỗi ca = một route của `docs/ui/00-kiem-ke.md` §2.2 (bỏ dòng #1 `/` vì chỉ `redirect`):
 *  ① đi đúng đường người dùng (`dangNhap` qua form → cookie httpOnly, `support/ui.ts`);
 *  ② khẳng định **nội dung thật** (tiêu đề/nhãn của route) — ảnh không bao giờ là ca rỗng;
 *  ③ `expect(page).toHaveScreenshot()` tên tất định `<số>-<slug>.png`.
 *
 * 📌 8 route động (cần id/query) nằm ở `02-dong.spec.ts`. Tổng = 19 + 8 = **27**.
 */
import { expect, test, type Locator, type Page } from "@playwright/test";
import { dangNhap, duong } from "../../support/ui";
import { chup, maskChung } from "../support/manhinh";

type Ca = {
  slug: string;
  ten: string;
  /** `null` = trang `/login` (chưa có phiên — KHÔNG đăng nhập trước). */
  url: string | null;
  kiem: (page: Page) => Promise<void>;
  mask?: (page: Page) => Locator[];
  /** CSS HẸP thêm trước khi chụp (chỉ ca cần chuẩn hoá bề rộng — `D-386`). */
  style?: string;
};

const CAS: Ca[] = [
  {
    slug: "02-login",
    ten: "#2 /login — form đăng nhập",
    url: "/login",
    kiem: async (page) => {
      await expect(page.getByText("Quản trị bán hàng đa kênh")).toBeVisible();
      await expect(page.getByRole("button", { name: "Đăng nhập" })).toBeVisible();
    },
  },
  {
    slug: "03-dashboard",
    ten: "#3 dashboard — 4 KPI + biểu đồ 7 ngày",
    url: duong(""),
    kiem: async (page) => {
      await expect(page.getByRole("heading", { name: "Tổng quan", level: 1 })).toBeVisible();
      await expect(page.getByRole("heading", { name: "Doanh thu 7 ngày" })).toBeVisible();
    },
    // KPI + biểu đồ + mốc ngày phụ thuộc dữ liệu/read-model: che GIÁ TRỊ, giữ nhãn + khung thẻ.
    // D-386 (`U49-5`): dòng mô tả đầu trang VÀ câu tổng hợp 7 ngày là **nút văn bản GHÉP** ngày+tiền
    // ⇒ `maskChung`/`maskNgay` chỉ khớp nguyên nút nên KHÔNG che; mask đúng 3 node (không mask h1/h2/nhãn).
    mask: (page) => [
      page.locator("main .grid.grid-cols-4"),
      page.locator('main svg[role="img"]'),
      page.locator("main p b"),
      page.getByText(/^tổng .* chứng từ$|^chưa tổng hợp$/),
      page.locator("main .ui-page-header__description"),
      page.locator("#dashboard-revenue-chart-summary"),
      page.locator(".ui-card:has(#dashboard-revenue-chart) > div:first-child > span"),
    ],
  },
  {
    slug: "04-product-item",
    ten: "#4 product/item — DS sản phẩm + tab",
    url: duong("/product/item"),
    kiem: async (page) => {
      await expect(page.getByPlaceholder("Tên, mã sản phẩm, SKU…")).toBeVisible();
      await expect(page.getByRole("button", { name: "Lọc" })).toBeVisible();
    },
    // Badge đếm của tab "Tất cả" + dòng tab: số hồ sơ tăng mỗi lượt ⇒ nhãn tab dịch ⇒ đỏ giả nếu chỉ che badge.
    // Che cả dòng tiêu đề (h1 + tổng) và dòng tab để bề rộng không đổi giữa các lượt (F-02 P2 chấp nhận).
    mask: (page) => [
      page.locator("main .flex.flex-wrap.items-center.gap-2"),
      page.locator("main .flex.flex-wrap.gap-1"),
      page.locator("main a span.rounded-full"),
      // D-338 (đo 2 lượt): bảng `nh-table` auto-layout — bề rộng cột co theo nội dung `tbody` (DB dev trôi)
      // ⇒ nhãn header dịch (diff 1680 px). `maskChung` chỉ che `tbody`; mask `thead`. Gỡ khi DB tất định.
      page.locator("main table thead"),
    ],
  },
  {
    slug: "05-product-inventory",
    ten: "#5 product/inventory — tồn kho 9 chiều",
    url: duong("/product/inventory"),
    kiem: async (page) => {
      await expect(page.getByRole("heading", { name: "Tồn kho" })).toBeVisible();
    },
    // D-408 (`U52-2`): bảng tồn auto-layout — bề rộng cột co theo nội dung `tbody` (dòng tồn mang `runId` mới
    // mỗi lượt) ⇒ nhãn `thead` dịch ngang (đo N183: 2 445 px, ratio 0.01 > 0.001). `maskChung` chỉ che `tbody`; mask `thead`.
    // Cùng recipe `D-338` đã áp cho #4/#6/#13/#19; gỡ khi DB tất định (`U42-4`/`U51-n`).
    mask: (page) => [page.locator("main table thead")],
  },
  {
    slug: "06-order-manage",
    ten: "#6 order/manage — DS đơn + 14 tab",
    url: duong("/order/manage"),
    kiem: async (page) => {
      await expect(page.getByRole("heading", { name: "Đơn hàng" })).toBeVisible();
      await expect(page.getByText("hàng đợi việc thật của nhân viên")).toBeVisible();
    },
    // D-338: bảng `<table class="w-full">` auto-layout, `thead th` KHÔNG cố định bề rộng ⇒ bề rộng cột co theo
    // nội dung `tbody` (DB dev trôi mỗi lượt E2E) ⇒ nhãn cột dịch ngang ⇒ ảnh đỏ giả nếu không che header.
    // `maskChung` chỉ che `tbody`, không chặn dịch layout của `thead`; mask `thead` (chỉ TÔ, không đổi layout).
    // Gỡ khi có DB tất định (`U42-4`/`U51-4`).
    mask: (page) => [page.locator("main table thead")],
  },
  {
    slug: "08-inventory-bill",
    ten: "#8 inventory/bill — DS phiếu kho",
    url: duong("/inventory/bill"),
    kiem: async (page) => {
      await expect(page.getByRole("heading", { name: "Phiếu kho" })).toBeVisible();
      await expect(page.getByRole("link", { name: "+ Tạo phiếu" })).toBeVisible();
    },
    // D-364: bảng auto-layout co theo nội dung tbody (InvStockDocuments tích luỹ trên DB dev) ⇒ mask thead như #4/#6.
    // D-403 (`U51-4`): badge đếm `PageTabs` render markup MỚI `.ui-count-badge`/`.ui-page-tabs__count` — `maskChung`
    // chỉ khớp markup CŨ `(n)`/`.tabular` nên CHỮ SỐ badge lộ ra ⇒ đỏ giả (chuẩn 425/0/425/0 vs DB dev 815/1/814/0).
    // Đo: `main .ui-count-badge` khớp ĐÚNG 4 node (toàn bộ badge `PageTabs` của #8; không có badge khác) ⇒ che CHỈ
    // chữ số badge, KHÔNG mask cả hàng tab (vẫn so nhãn/active/màu). Gỡ khi DB tất định (`U42-4`/seed `U51-n`).
    mask: (page) => [page.locator("main table thead"), page.locator("main .ui-count-badge")],
    // D-403: bề rộng badge CỐ ĐỊNH 40 px (2.5rem) ⇒ bbox mask tất định khi số chữ số đổi (1→4+). Đo với style:
    // computed width = 40 px cho count 1/2/3/4 chữ số; `overflow:hidden` che phần dư. Chỉ áp ca #8, KHÔNG sửa
    // `support/manhinh.ts`. Gỡ cùng điều kiện mask (DB tất định hoặc `PageTabs`/`CountBadge` cố định bề rộng trong `packages/ui`).
    style: "main .ui-page-tabs__count{display:inline-block;width:2.5rem;text-align:center;overflow:hidden}",
  },
  {
    slug: "09-inventory-bill-new",
    ten: "#9 inventory/bill/new — tạo phiếu kho",
    url: duong("/inventory/bill/new"),
    kiem: async (page) => {
      await expect(page.getByRole("heading", { name: "Tạo phiếu kho" })).toBeVisible();
    },
    // `<select>` hiển thị giá trị đang chọn: kho đầu tiên có thể là kho fixture (mang runId).
    // D-373: `Số phiếu` sinh theo ngày ở server (`PN-YYYYMMDD-n`) — mask ô NHẬP (không mask text).
    mask: (page) => [
      page.locator("main select"),
      // U51-2: 2 `<select>` ở BillForm đổi sang Radix Select (render `<button class="ui-select__trigger">`) ⇒ mask cũ
      // `main select` không còn khớp; che thêm trigger để vùng chọn kho (giá trị fixture mang runId) không lộ.
      page.locator("main .ui-select__trigger"),
      page.locator('main input[type="date"]'),
      page.getByLabel("Số phiếu"),
    ],
  },
  {
    slug: "13-pos-bill-list",
    ten: "#13 pos/bill/list — DS hoá đơn bán lẻ",
    url: duong("/pos/bill/list"),
    kiem: async (page) => {
      await expect(page.getByRole("heading", { name: "Hoá đơn bán lẻ" })).toBeVisible();
    },
    // D-338 (đo 2 lượt: --update → E2E → clean): bảng hoá đơn auto-layout, bề rộng cột co theo nội dung
    // `tbody` (DB dev trôi) ⇒ nhãn header dịch (diff 2267 px). `maskChung` chỉ che `tbody`; mask `thead`.
    mask: (page) => [page.locator("main table thead")],
    // D-409: select lọc kho lấy bề rộng max-content của option dài nhất (mang runId) vì `.ui-input{width:100%}` lấn `w-[200px]`; ép 200px để bbox tất định (test-only; nợ CSS sản phẩm).
    style: "main form select[name='warehouseId']{width:200px!important}",
  },
  {
    slug: "14-pos-return",
    ten: "#14 pos/return — trả hàng từ hoá đơn",
    url: duong("/pos/return"),
    kiem: async (page) => {
      await expect(page.getByRole("heading", { name: "Trả hàng" })).toBeVisible();
      await expect(page.getByPlaceholder("POS-20261104-0001")).toBeVisible();
    },
  },
  {
    slug: "16-customer-list",
    ten: "#16 customer/list — DS khách + 5 tab",
    url: duong("/customer/list"),
    kiem: async (page) => {
      await expect(page.getByRole("heading", { name: "Khách hàng", level: 1 })).toBeVisible();
    },
  },
  {
    slug: "18-settings-staff",
    ten: "#18 settings/staff — nhân viên + ma trận quyền",
    url: duong("/settings/staff"),
    kiem: async (page) => {
      await expect(page.getByRole("heading", { name: "Nhân viên & quyền" })).toBeVisible();
      // D-396: selector chuẩn hoá phải khớp **đúng 1** bảng trên DOM — bảng nhân viên 8 cột
      // (ma trận quyền = 1 + số role; bảng phạm vi = 3 cột). Khớp ≠1 ⇒ dừng, không đoán selector mới.
      await expect(
        page.locator("main table:has(th:nth-child(8))"),
        "D-396: selector 8 cột phải khớp đúng 1 bảng (bảng nhân viên)",
      ).toHaveCount(1);
    },
    // D-396 (`U50-5`): mask `tbody` của `maskChung` có CHIỀU CAO = f(số dòng dữ liệu dev) ⇒ ảnh đỏ
    // khi staff 1→N. Chuẩn hoá hình học vùng dữ liệu: ẩn dòng thứ 2 trở đi + ô empty cao đúng `--row-h`
    // (52 px) ⇒ `tbody` luôn cao 1 dòng. Chỉ áp bảng nhân viên 8 cột (không chạm ma trận/phạm vi).
    style:
      "main table:has(th:nth-child(8)) tbody tr:nth-child(n+2){display:none}" +
      "main table:has(th:nth-child(8)) .ui-datatable__empty{padding:0;height:var(--row-h);vertical-align:middle}",
  },
  {
    slug: "19-report-revenue",
    ten: "#19 report/revenue — báo cáo doanh thu + biểu đồ",
    url: duong("/report/revenue"),
    kiem: async (page) => {
      await expect(page.getByRole("heading", { name: "Doanh thu", exact: true })).toBeVisible();
      await expect(page.getByRole("heading", { name: "Biểu đồ doanh thu" })).toBeVisible();
      // D-486: selector `main form b` của `style`/mask bên dưới phải trúng đúng 1 phần tử (đo N218) — trượt ⇒ đỏ.
      await expect(page.locator("main form b")).toHaveCount(1);
      // D-716 ①(4)(c): cảnh báo *Số cũ* đẩy cả trang xuống nên mask không cứu được ⇒ dòng độ tươi phải có, cảnh báo phải vắng.
      await expect(page.getByTestId("report-freshness")).toBeVisible();
      await expect(page.getByText("Số cũ", { exact: true })).toHaveCount(0);
      // D-718 (3): mask bên dưới che cả hàng giá trị nên ảnh không phân biệt được `—` với số ⇒ bốn ô tổng phải là số.
      const oTong = page.locator("main .ui-stat-card__value");
      for (const i of [0, 1, 2, 3]) {
        await expect(oTong.nth(i)).toHaveText(/^\d{1,3}(\.\d{3})*$/);
      }
    },
    // Khoảng ngày mặc định = 30 ngày cuộn ⇒ đổi theo NGÀY; mốc tổng hợp + số + biểu đồ đổi theo dữ liệu.
    mask: (page) => [
      page.locator('main input[type="date"]'),
      page.locator("main form b"),
      page.locator('main svg[role="img"]'),
      page.getByText(/đơn · .*huỷ · giá trị/),
      // D-338 (đo 2 lượt): bảng tổng hợp auto-layout — bề rộng cột co theo nội dung `tbody` (DB dev trôi)
      // ⇒ nhãn header dịch (diff 1710 px). `maskChung` chỉ che `tbody`; mask `thead`.
      page.locator("main table thead"),
      // D-385 (`U49-5`): 4 ô KPI `StatCard` + câu tổng hợp dưới tiêu đề biểu đồ do `money()` sinh.
      // D-718 (2), khuôn `D-420`: mask CẢ HÀNG value (`__value-row`, rộng theo card) — bbox `__value` rộng theo SỐ CHỮ SỐ
      // (ô *Đơn hàng* từ 15.000 về `0` theo `D-700`). Ảnh không canh giá trị số; `kiem` canh ô là số.
      page.locator("main .ui-stat-card__value-row"),
      page.locator("#report-revenue-chart-summary"),
      // D-716 ①(4)(b): dòng độ tươi mang ngày + giờ tổng hợp, đổi mỗi lượt.
      page.getByTestId("report-freshness"),
    ],
    // D-386 (`U49-5`): `<input type="date">` rộng theo **glyph ngày đang hiển thị** (Chrome đo được
    // 153 px vs 152 px giữa 2 giá trị) ⇒ hàng lọc lệch ~1 px khi sang ngày. Chuẩn hoá HẸP bề rộng ô ngày
    // (chỉ trang #19, không mask nhãn/khung); gỡ khi có DB/đồng hồ tất định (`U42-4`/`U51-4`).
    // D-486 (cùng cơ chế `D-450`): `<b>{ngày}</b>` canh phải (`ml-auto`) rộng theo glyph ngày (73 px đo N218) ⇒ bbox
    // mask + vị trí trái của nó đổi theo ngày chạy. `tabular-nums` cho đúng `b` này (không ép `width`, không mask thêm).
    // D-487: giữ `tnum` CÓ ĐIỀU KIỆN (đo 2 ngày nhiều `5`/`7` ở vùng x1221–1403,y207–221); lệch ⇒ đổi sang ghim chữ số.
    style: 'main form input[type="date"]{width:153px}main form b{font-variant-numeric:tabular-nums}',
  },
  {
    slug: "20-report-inventory",
    ten: "#20 report/inventory — báo cáo tồn (ảnh chụp mới nhất)",
    url: duong("/report/inventory"),
    kiem: async (page) => {
      await expect(page.getByRole("heading", { name: "Tồn kho" })).toBeVisible();
      await expect(page.getByText("Ngày chụp (để trống = mới nhất)")).toBeVisible();
      // D-450: selector của `style`/`mask` bên dưới phải trúng đúng 1 nút — trượt (0 hoặc ≥ 2) ⇒ đỏ.
      await expect(page.locator("main form b")).toHaveCount(1);
    },
    // D-450 (cùng cơ chế `D-386`): `<b>{ngayChup}</b>` ở nhóm phải hàng lọc rộng theo **glyph ngày**
    // (đo N211: 83 px → 76 px giữa 2 ngày ⇒ nút "Xem" dịch +7 px). Chuẩn hoá HẸP: chữ số đều bề rộng
    // cho đúng `<b>` này (không ép `width`, không mask thêm nhãn/nút); gỡ khi DB/đồng hồ tất định (`U42-4`/`U51-4`).
    // D-451: đối chứng âm (bỏ dòng `style`) đo ở ngày glyph hẹp 2026-12-11, nơi lệch lớn nhất so ảnh chuẩn.
    style: "main form b{font-variant-numeric:tabular-nums}",
    // D-338 (N195): bảng tồn auto-layout — bề rộng cột co theo nội dung `tbody` (DB dev trôi)
    // ⇒ nhãn header dịch. `maskChung` chỉ che `tbody`; mask `thead`. Gỡ khi DB tất định.
    // D-420 (N196): mask CẢ HÀNG value (`__value-row`, flex block-level, rộng cố định theo card) thay vì
    // `.ui-stat-card__value` — bbox span value rộng theo SỐ CHỮ SỐ của giá trị (baseline "—" 15 px vs CI có
    // dữ liệu số 46 px ⇒ lệch 1740 px). KHÔNG đổi ngưỡng; gỡ khi DB/đồng hồ tất định (`U42-4`/`U51-4`).
    mask: (page) => [
      page.locator('main input[type="date"]'),
      page.locator("main form b"),
      page.locator("main .ui-stat-card__value-row"),
      page.locator("main table thead"),
    ],
  },
  {
    slug: "21-promotion",
    ten: "#21 promotion — DS khuyến mãi",
    url: duong("/promotion"),
    kiem: async (page) => {
      await expect(page.getByRole("heading", { name: "Khuyến mãi", level: 1 })).toBeVisible();
    },
    // D-338 (đo 2 lượt): bảng `nh-table` auto-layout — bề rộng cột co theo nội dung `tbody` (DB dev trôi)
    // ⇒ nhãn header dịch. `maskChung` chỉ che `tbody`; mask `thead`. Gỡ khi DB tất định (`U42-4`/`U51-4`).
    mask: (page) => [page.locator("main table thead")],
  },
  {
    slug: "22-promotion-new",
    ten: "#22 promotion/new — tạo khuyến mãi",
    url: duong("/promotion/new"),
    kiem: async (page) => {
      await expect(page.getByRole("heading", { name: "Tạo khuyến mãi" })).toBeVisible();
    },
    mask: (page) => [page.locator('main input[type="date"]')],
  },
  {
    slug: "24-templates",
    ten: "#24 notifications/templates — DS mẫu thông báo",
    url: duong("/notifications/templates"),
    kiem: async (page) => {
      await expect(page.getByRole("heading", { name: "Mẫu thông báo" })).toBeVisible();
    },
    // D-338 (đo 2 lượt): bảng mẫu auto-layout — bề rộng cột co theo nội dung `tbody` (DB dev trôi)
    // ⇒ nhãn header dịch. `maskChung` chỉ che `tbody`; mask `thead`. Gỡ khi DB tất định (`U42-4`/`U51-4`).
    mask: (page) => [page.locator("main table thead")],
  },
  {
    slug: "25-templates-new",
    ten: "#25 notifications/templates/new — tạo mẫu",
    url: duong("/notifications/templates/new"),
    kiem: async (page) => {
      await expect(page.getByRole("heading", { name: "Tạo mẫu thông báo" })).toBeVisible();
    },
  },
  {
    slug: "27-notifications-queue",
    ten: "#27 notifications/queue — hàng đợi + timeline",
    url: duong("/notifications/queue"),
    kiem: async (page) => {
      await expect(page.getByRole("heading", { name: "Hàng đợi thông báo" })).toBeVisible();
    },
    // D-396 (`U50-5`): mask `tbody` cao = f(số dòng) ⇒ đỏ khi hàng đợi 1→0 (ô empty cao hơn 1 dòng).
    // Trang chỉ 1 bảng; ẩn dòng thứ 2 trở đi + ô empty cao đúng `--row-h` (52 px) ⇒ `tbody` 1 dòng.
    style:
      "main table tbody tr:nth-child(n+2){display:none}" +
      "main .ui-datatable__empty{padding:0;height:var(--row-h);vertical-align:middle}",
  },
  {
    slug: "28-notifications-batches",
    ten: "#28 notifications/batches — tạo/duyệt lô",
    url: duong("/notifications/batches"),
    kiem: async (page) => {
      await expect(page.getByRole("heading", { name: "Lô gửi thông báo" })).toBeVisible();
    },
    // Dropdown mẫu hiển thị mẫu đầu tiên — có thể là mẫu fixture (mang runId).
    // D-373: cảnh báo mốc 200 template (`batches.truncated`, vi.json:273) chỉ hiện khi DB vượt 200.
    mask: (page) => [
      page.locator("main select"),
      page.getByText(/^Đang có \d+\/\d+ template/),
    ],
  },
];

for (const ca of CAS) {
  test(ca.ten, async ({ page }) => {
    if (ca.url === null) {
      throw new Error("Ca tĩnh phải có URL.");
    }

    if (ca.url !== "/login") {
      await dangNhap(page);
    }

    await page.goto(ca.url);
    await ca.kiem(page);
    if (ca.style) {
      await page.addStyleTag({ content: ca.style });
    }
    await chup(page, `${ca.slug}.png`, [...maskChung(page), ...(ca.mask?.(page) ?? [])]);
  });
}
