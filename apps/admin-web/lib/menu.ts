/**
 * Mục menu mang **khoá** (`groupKey`/`labelKey`/`noteKey`), KHÔNG mang chuỗi tiếng Việt —
 * chuỗi hiển thị nằm ở `messages/*.json` và do `Sidebar` dịch (`docs/ui/03-i18n.md` §3.2,
 * `docs/ui/01-kien-truc-ui.md` §6.4.8). `vi` là bản gốc nên nhãn hiển thị **nguyên văn** như trước.
 */
export type MenuItemDef = {
  /** Khoá dịch `menu.item.<labelKey>`. */
  labelKey: string;
  href: string;
  permission?: string;
  /** Quyền cần **thêm** ngoài `permission` (route đòi cả hai thì menu cũng đòi cả hai). */
  alsoRequires?: string[];
  /** `false` = chưa làm — hiện mờ, KHÔNG phải link chết (bài học "menu nói dối" của repo). */
  enabled: boolean;
  /** Khoá dịch `menu.note.<noteKey>` cho mục chưa làm. */
  noteKey?: "comingSoon" | "notBuilt";
};

export type MenuGroupDef = {
  /** Khoá dịch `menu.group.<groupKey>`. */
  groupKey: string;
  items: MenuItemDef[];
};

/**
 * Menu sidebar — bản rút gọn của 180 mục Nhanh (docs/nhanh/01 §4), chỉ mở những màn **đã có**.
 * Mục chưa làm để `enabled: false` + nhãn "sắp có"/"chưa làm" ⇒ người dùng không bấm vào 404.
 */
export const MENU: MenuGroupDef[] = [
  {
    groupKey: "overview",
    items: [{ labelKey: "dashboard", href: "", enabled: true }],
  },
  {
    groupKey: "goods",
    items: [
      { labelKey: "products", href: "product/item", permission: "eCommerce.Products", enabled: true },
      { labelKey: "brand", href: "product/brand", permission: "eCommerce.Products", enabled: false, noteKey: "comingSoon" },
      { labelKey: "category", href: "product/category", permission: "eCommerce.Categories", enabled: false, noteKey: "comingSoon" },
      { labelKey: "inventory", href: "product/inventory", permission: "eCommerce.Inventory", enabled: true },
    ],
  },
  {
    groupKey: "inventory",
    items: [
      { labelKey: "stockInOut", href: "inventory/bill", permission: "eCommerce.Inventory", enabled: true },
      { labelKey: "stockCount", href: "inventory/check", permission: "eCommerce.Inventory", enabled: false, noteKey: "notBuilt" },
      {
        labelKey: "stockTransfer",
        href: "inventory/bill/new?kind=transfer",
        permission: "eCommerce.Inventory",
        enabled: true,
      },
    ],
  },
  {
    groupKey: "sales",
    items: [
      // ✅ `WP-06` — POS + trả hàng đã có màn thật; quyền tách theo việc (`eCommerce.Pos.Sell`/`.Return`),
      // nhưng **menu** chỉ cần quyền **đọc** (`eCommerce.Pos`) — thiếu quyền ghi thì nút trong màn báo mã lỗi.
      { labelKey: "pos", href: "pos/bill", permission: "eCommerce.Pos", enabled: true },
      { labelKey: "orders", href: "order/manage", permission: "eCommerce.Orders", enabled: true },
      { labelKey: "returns", href: "pos/return", permission: "eCommerce.Pos", enabled: true },
      // `SAL-006` — phiếu trả hàng của đơn (khác "Trả hàng" tại quầy). API đòi cả quyền module lẫn quyền xem phiếu.
      {
        labelKey: "orderReturns",
        href: "order/returns",
        permission: "eCommerce.Orders.Return.View",
        alsoRequires: ["eCommerce.Orders"],
        enabled: true,
      },
      { labelKey: "retailInvoices", href: "pos/bill/list", permission: "eCommerce.Pos", enabled: true },
    ],
  },
  {
    groupKey: "promotion",
    items: [
      // ✅ `PRO-002` W24-3 — màn dựng cây điều kiện (list · tạo · chi tiết). Menu mở bằng quyền ĐỌC; nút
      // tạo/lưu cây kiểm `Promotions.Manage`, nút duyệt kiểm `Promotions.Approve` riêng trong màn.
      {
        labelKey: "promotions",
        href: "promotion",
        permission: "eCommerce.Promotions.View",
        enabled: true,
      },
    ],
  },
  {
    groupKey: "customer",
    items: [
      // ✅ `WP-07` — DS khách 5 tab phân khúc + chi tiết 5 tab.
      { labelKey: "customers", href: "customer/list", permission: "eCommerce.Customers", enabled: true },
      // ✅ `LOY-001` W31-3 — Điểm thưởng: tra cứu + đối soát (đọc). Menu mở bằng quyền ĐỌC `Loyalty.View`;
      // tab điều chỉnh/duyệt (lượt 2) kiểm `Loyalty.Adjust`/`Loyalty.Adjust.Approve` riêng trong màn.
      { labelKey: "loyalty", href: "loyalty", permission: "eCommerce.Loyalty.View", enabled: true },
      // 🔒 Quyền **riêng** `eCommerce.Settings` (không dùng `eCommerce.Customers`): màn này đổi **phạm vi
      // dữ liệu** và **cấp quyền** — người sửa hồ sơ khách không đương nhiên được nới quyền của mình.
      { labelKey: "staff", href: "settings/staff", permission: "eCommerce.Settings", enabled: true },
    ],
  },
  {
    groupKey: "report",
    items: [
      // ✅ `WP-08` — doanh thu + tồn kho đọc read-model (`Rpt*`) do job tổng hợp ghi.
      // 🔒 Quyền **riêng** `eCommerce.Reports` (không dùng `eCommerce.Pos`/`eCommerce.Orders`): báo cáo là số
      // liệu **toàn tenant**, và người bán hàng không đương nhiên được xem doanh thu của cả cửa hàng.
      { labelKey: "revenue", href: "report/revenue", permission: "eCommerce.Reports", enabled: true },
      { labelKey: "reportInventory", href: "report/inventory", permission: "eCommerce.Reports", enabled: true },
    ],
  },
  {
    groupKey: "notification",
    items: [
      // ✅ `WP-22` W22-3 — Mẫu thông báo (NOT-001), quyền đọc `Notification.Templates.View`.
      {
        labelKey: "notifTemplates",
        href: "notifications/templates",
        permission: "eCommerce.Notification.Templates.View",
        enabled: true,
      },
      // ✅ Hàng đợi gửi — quyền đọc `Notification.Queue.View` (người nhận đã che, D-191).
      {
        labelKey: "notifQueue",
        href: "notifications/queue",
        permission: "eCommerce.Notification.Queue.View",
        enabled: true,
      },
      // ✅ Lô gửi — tạo/duyệt tách quyền (D-198). Menu mở bằng quyền TẠO; nút duyệt kiểm riêng trong màn.
      {
        labelKey: "notifBatches",
        href: "notifications/batches",
        permission: "eCommerce.Notification.Batches.Create",
        enabled: true,
      },
    ],
  },
  {
    groupKey: "address",
    items: [
      // `ADDR-003` §10.1 — hàng đợi xác nhận (tenant).
      {
        labelKey: "addressReview",
        href: "address/review",
        permission: "eCommerce.Addresses.Normalization.Review",
        enabled: true,
      },
      // `ADDR-003` §10.3 — quyền host: người dùng tenant không được cấp nên không thấy mục.
      {
        labelKey: "addressMapping",
        href: "address/mapping",
        permission: "eCommerce.Addresses.Mapping.View",
        enabled: true,
      },
    ],
  },
  {
    groupKey: "shipping",
    items: [
      // ✅ `SHP-001` W20-3 — cấu hình hãng (không token — BR-015). Menu mở bằng quyền ĐỌC; nút sửa kiểm `Carriers.Manage`.
      {
        labelKey: "shippingCarriers",
        href: "shipping/carriers",
        permission: "eCommerce.Shipping.Carriers.View",
        enabled: true,
      },
      // ✅ `SHP-001` W20-3 — bảng giá TẠM TÍNH (ADR-04). Menu mở bằng quyền ĐỌC; nhập kiểm `Rates.Manage`.
      {
        labelKey: "shippingRates",
        href: "shipping/rates",
        permission: "eCommerce.Shipping.Rates.View",
        enabled: true,
      },
      // `SHP-003` §10 — lệch tiền COD. Menu mở bằng quyền ĐỌC; nút "đã xử lý" kiểm `Discrepancies.Resolve`.
      {
        labelKey: "shippingDiscrepancies",
        href: "shipping/discrepancies",
        permission: "eCommerce.Shipping.Discrepancies.View",
        enabled: true,
      },
    ],
  },
];

/** Quyền cần hỏi server để dựng menu (gom 1 lần, không N+1). */
const permissionSet = new Set<string>();
for (const group of MENU) {
  for (const item of group.items) {
    if (item.permission) {
      permissionSet.add(item.permission);
    }
    item.alsoRequires?.forEach((permission) => permissionSet.add(permission));
  }
}
export const MENU_PERMISSIONS: string[] = Array.from(permissionSet).sort();

/** Ẩn mục thiếu quyền, ẩn nhóm rỗng (đúng quy tắc menu 2 tầng của Nhanh). */
export function menuDuocCap(granted: ReadonlySet<string>): MenuGroupDef[] {
  return MENU.map((group) => ({
    ...group,
    items: group.items.filter((item) =>
      [item.permission, ...(item.alsoRequires ?? [])].every((permission) => !permission || granted.has(permission)),
    ),
  })).filter((group) => group.items.length > 0);
}
