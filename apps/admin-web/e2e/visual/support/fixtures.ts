/**
 * **FIXTURE TẤT ĐỊNH CHO 7 ROUTE ĐỘNG** (`UI-41` / `U41-3`, `D-333`).
 *
 * 🔑 Nguyên tắc:
 *  - Dữ liệu nền dựng bằng **API thật** (`/api/v1/*`, `/api/app/warehouse`) — không mock, không stub;
 *  - Có **đúng 2 ngoại lệ SQL** (không có API tạo dùng được): **đơn hàng** (`D-49`, `e2e/support/don-hang.ts`) và
 *    **rule điểm thưởng** (`damBaoRuleFixture`, `e2e/support/diem-thuong.ts` — không có endpoint quản trị rule, `D-492`,
 *    `D-505`, `D-507`) — KHÔNG thêm câu SQL nào khác (`D-333` ⑥: thêm `psql` ghi ngoài hai ngoại lệ này ⇒ review đỏ);
 *  - Phần nào không dựng được ⇒ ghi vào `loi[<route>]` để spec `test.skip` + testplan ghi
 *    "chưa chụp được" — **tuyệt đối không** chụp ảnh giả (route không có dữ liệu thật).
 *
 * 📌 `runId` do `e2e/global-setup.ts` sinh và ghi `e2e/.run/state.json` — **không** tự sinh lại ở đây
 * (mỗi worker là một tiến trình, hằng số nạp module sẽ khác globalSetup).
 */
import { randomInt, randomUUID } from "node:crypto";
import { API } from "../../support/env";
import { layToken, nhapKho, taoKho } from "../../support/api";
import { damBaoRuleFixture } from "../../support/diem-thuong";
import { gieoDonHang } from "../../support/don-hang";
import { docTrangThai } from "../../support/state";
import { duong } from "../../support/ui";

export type Fixture = {
  runId: string;
  warehouse: { id: string; code: string; name: string };
  sku: string;
  order?: { id: string; number: string };
  stockBill?: { id: string; number: string };
  retailBill?: { id: string; number: string };
  customer?: { id: string; name: string; phone: string };
  promotion?: { id: string; code: string; name: string };
  template?: { id: string; code: string; name: string };
  /** Khoá = slug route cần dữ liệu (`07-order-detail`, `15-print-bill`…). */
  loi: Record<string, string>;
};

/** Gọi API thật bằng token seed — **hạ tầng**, không phải đường người dùng (như `support/api.ts`). */
async function goi<T>(method: string, duongDan: string, body?: unknown): Promise<T> {
  const res = await fetch(`${API}${duongDan}`, {
    method,
    headers: {
      Authorization: `Bearer ${await layToken()}`,
      ...(body === undefined ? {} : { "Content-Type": "application/json" }),
    },
    body: body === undefined ? undefined : JSON.stringify(body),
  });

  const raw = await res.text();

  if (!res.ok) {
    throw new Error(`${method} ${duongDan} → HTTP ${res.status}: ${raw.slice(0, 400)}`);
  }

  return (raw.length === 0 ? null : JSON.parse(raw)) as T;
}

function ghiLoi(loi: Record<string, string>, route: string, e: unknown): void {
  loi[route] = e instanceof Error ? e.message : String(e);
}

/**
 * Dựng **một bộ** fixture cho một lượt chạy. Mỗi lời gọi tạo kho riêng ⇒ chạy song song/nhiều lần không
 * đụng nhau (cùng lý do `support/api.ts` `taoKho`).
 */
export async function taoFixture(): Promise<Fixture> {
  const runId = docTrangThai().runId;

  if (!runId) {
    throw new Error(
      "Thiếu runId trong e2e/.run/state.json — `global-setup.ts` chưa chạy. " +
        "Chạy `playwright test -c e2e/visual/playwright.visual.config.ts` (globalSetup kế thừa root config).",
    );
  }

  // 🔑 Hậu tố **mỗi lời gọi** — `02-dong` (ảnh) và `03-axe` (a11y) đều gọi `taoFixture()` trong CÙNG một
  // lượt Playwright, nên mã kho/SKU/phiếu/đơn/KM/mẫu phải khác nhau giữa hai lời gọi. Nếu chỉ dùng `runId`,
  // lời gọi thứ hai đỏ ngay ở `taoKho` (unique `(TenantId, Code)`).
  // D-486: hậu tố CHỈ gồm chữ số thập phân (8 chữ số, giữ độ dài 8 ⇒ số đơn vẫn 33 ký tự, `PN-…` giữ độ dài): hex `a–f` làm
  // bề rộng chuỗi ngẫu nhiên; chữ số thì `ghimChuSo` (`D-487`, `support/manhinh.ts`) đưa về cùng glyph `0`. 10^8 giá trị/lượt.
  const nhan = randomInt(0, 1e8).toString().padStart(8, "0");
  const sku = `QA-${runId}-${nhan}`;
  const warehouse = await taoKho(`QA-${runId}-${nhan}`, `Kho QA ${runId} ${nhan}`);
  const fixture: Fixture = { runId, warehouse, sku, loi: {} };

  // Định danh khách fixture **CỐ ĐỊNH qua các lượt** (`D-343`): cùng `idempotencyKey` ⇒
  // `CustomerAppService.CreateAsync` trả khách CŨ thay vì đẻ khách mới mỗi lượt (`D-53`: mọi khách phải có
  // chứng từ). Số ĐT/tên đã `SELECT` trước khi dùng — chưa thuộc khách nào (`D-343` ①(c)).
  const KHACH_FIXTURE = {
    idempotencyKey: "kh-fixture-ui41-v1",
    name: "Khách QA fixture UI41",
    phone: "0900000041",
  } as const;

  // ① Đơn hàng — ngoại lệ SQL thứ nhất (`D-49`; đơn chưa có API tạo dùng được).
  // 📌 Truyền `${runId}-${nhan}` (26) để `number` = `E2E-DH-<17>-<8 chữ số>` = **33 ký tự** đúng baseline #7.
  // `nhan` random 8 chữ số mỗi `taoFixture()` ⇒ nhiều lần gọi/retry không trùng `IX_OrdOrders_TenantId_Number`.
  try {
    fixture.order = gieoDonHang(sku, `${runId}-${nhan}`);
  } catch (e) {
    ghiLoi(fixture.loi, "07-order-detail", e);
  }

  // ② Phiếu kho (tạo + ghi sổ) — nền cho chi tiết phiếu + mẫu in phiếu.
  try {
    const phieu = await nhapKho({
      warehouseId: warehouse.id,
      sku,
      quantity: 10,
      unitPrice: 15000,
      number: `PN-${runId}-${nhan}`,
    });
    fixture.stockBill = phieu;
  } catch (e) {
    ghiLoi(fixture.loi, "10-inventory-bill-detail", e);
    ghiLoi(fixture.loi, "11-inventory-bill-print", e);
  }

  // ③ Khách hàng — **TRƯỚC** hoá đơn bán lẻ (`D-343`): lời gọi tạo khách dùng định danh CỐ ĐỊNH nên
  // **idempotent** qua các lượt (lượt sau nhận lại khách CŨ, không đẻ khách mồ côi mỗi lượt — `D-53` ①c).
  // `id`/`name` lấy từ phản hồi (kể cả khi là khách của lượt trước).
  try {
    const khach = await goi<{ id: string; name: string }>("POST", "/api/v1/customers", {
      name: KHACH_FIXTURE.name,
      phone: KHACH_FIXTURE.phone,
      idempotencyKey: KHACH_FIXTURE.idempotencyKey,
    });
    fixture.customer = { id: khach.id, name: khach.name, phone: KHACH_FIXTURE.phone };
  } catch (e) {
    ghiLoi(fixture.loi, "17-customer-detail", e);
  }

  // ④-0 Rule điểm thưởng hiệu lực (`D-507` ①(1)) — ngoại lệ SQL thứ hai (không có API quản trị rule: `D-492` (2)).
  // WP-31: hoá đơn bán lẻ CÓ khách đi qua cổng Loyalty, DB dựng bằng `DbMigrator` Production KHÔNG có rule hiệu lực ⇒ ném
  // `eCommerce:Loyalty:0002` (fail-closed) ⇒ hoá đơn fixture không tạo được ⇒ #17 mất "Tích luỹ" + 4 ca skip im lặng.
  // Gọi MỘT lần, NGOÀI mọi `try`/`ghiLoi`: lỗi (kể cả `23P01` rule chồng khung) phải làm `taoFixture()` đỏ to, KHÔNG rơi về `test.skip`.
  // Đã có rule hiệu lực (DB dev/QA đã seed) ⇒ trả `null`, không chèn. KHÔNG vô hiệu hoá ở đây: hàm được gọi nhiều lần
  // (`02-dong`, `03-axe`, `07-matrix`) và không được sửa `specs/**` để có `afterAll`; rule mang nhãn `vis_<runId>_<nhãn>`.
  damBaoRuleFixture(`vis_${runId}_${nhan}`);

  // ④ Hoá đơn bán lẻ (in khổ hẹp) — cần ca đang mở + tồn vừa nhập + **khách fixture** (`customerId`)
  // để khách có chứng từ (`PosRetailBills`) theo `D-53` ①c, thay vì sinh khách mồ côi mỗi lượt.
  try {
    const ca = await goi<{ id: string }>("POST", "/api/v1/pos/sessions/open", {
      warehouseId: warehouse.id,
      openingCash: 0,
    });

    const ketQua = await goi<{ bill: { id: string; number: string } }>("POST", "/api/v1/pos/bills", {
      clientBillId: randomUUID(),
      warehouseId: warehouse.id,
      cashSessionId: ca.id,
      customerId: fixture.customer?.id,
      lines: [{ sku, quantity: 1, unitPrice: 15000 }],
      payments: [{ method: 1, amount: 15000 }], // 1 = Cash (`Enums.Pos.cs`)
    });

    fixture.retailBill = ketQua.bill;
  } catch (e) {
    ghiLoi(fixture.loi, "15-print-bill", e);
  }

  // ⑤ Khuyến mãi — % phải kèm `maxDiscountAmount` (rule domain; probe 29/11/2026).
  try {
    const batDau = new Date(Date.now() - 24 * 3600 * 1000).toISOString();
    const ketThuc = new Date(Date.now() + 30 * 24 * 3600 * 1000).toISOString();

    const km = await goi<{ id: string; code: string; name: string }>("POST", "/api/v1/promotion", {
      code: `QA-${runId}-${nhan}`,
      name: `KM QA ${runId}`,
      kind: 1, // Discount
      isCumulative: false,
      priority: 1,
      startsAtUtc: batDau,
      endsAtUtc: ketThuc,
      discountKind: 0, // Percentage
      discountValue: 10,
      maxDiscountAmount: 50000,
      currency: "VND",
    });
    fixture.promotion = { id: km.id, code: km.code, name: km.name };
  } catch (e) {
    ghiLoi(fixture.loi, "23-promotion-detail", e);
  }

  // ⑥ Mẫu thông báo (Text — `D-199`).
  try {
    const mau = await goi<{ id: string; code: string; name: string }>("POST", "/api/v1/notifications/templates", {
      // D-374: mã mẫu sắp **đầu** danh sách (code `0A-` < `QA-`) để route chi tiết tìm được trong 200 bản ghi
      // đầu khi DB dev tích luỹ > 200 mẫu; cùng độ dài với `QA-`, không đổi chỗ khác.
      code: `0A-${runId}-${nhan}`,
      name: `Mẫu QA ${runId}`,
      channelKind: 0, // Email
      locale: "vi",
      purpose: 0, // Transactional
      bodyFormat: 0, // Text
    });
    fixture.template = { id: mau.id, code: mau.code, name: mau.name };
  } catch (e) {
    ghiLoi(fixture.loi, "26-template-detail", e);
  }

  return fixture;
}

/** Đường dẫn POS gắn **đúng** kho của fixture (nếu để trống, trang chọn kho active đầu tiên — không tất định). */
export function duongPos(fixture: Fixture): string {
  return `${duong("/pos/bill")}?warehouseId=${fixture.warehouse.id}`;
}
