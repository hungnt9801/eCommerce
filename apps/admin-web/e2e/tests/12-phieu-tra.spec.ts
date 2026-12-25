/**
 * **Luồng ⑫ — phiếu trả hàng** (`SAL-006` §10, `SAL-006-arch` §7; nợ `handover-n306` §5 #3, #4).
 *
 * Trình duyệt thật + BFF thật + Host thật. Đơn **đã giao** được gieo bằng SQL (chưa có API tạo đơn). `page.route` chỉ dùng
 * để ép phản hồi hỏng **phía trình duyệt**; ca "mất phản hồi" vẫn chuyển request tới server (`route.fetch`) rồi mới cắt.
 * `afterAll` xoá đúng dữ liệu của spec: bộ ảnh chuẩn chạy sau E2E trên cùng DB.
 */
import { expect, test, type Browser, type Locator, type Page, type Route } from "@playwright/test";
import { layToken, taoKho } from "../support/api";
import { API } from "../support/env";
import { psql } from "../support/psql";
import { ngauNhien, taoTaiKhoanThu, xoaTaiKhoanThu, type TaiKhoanThu } from "../support/tai-khoan-thu";
import { dangNhap, duong } from "../support/ui";

const RUN = ngauNhien(3);
const SKU = `E2E-RT-${RUN}`;
const NHAN_NGUOI = "rt";
const DON_GIA = 100_000;

let khoId = "";
const donDaGieo: string[] = [];

type Phieu = {
  id: string;
  status: string;
  goodsStatus: string;
  refundStatus: string;
  refundedAmount: number;
  refundProposedAmount: number;
};

/** Đơn `FulfillmentStatus = Delivered (5)` kèm mốc giao trong lịch sử (cửa sổ đổi trả tính từ mốc này). */
function gieoDonDaGiao(opts: { coKho?: boolean; soLuong?: number } = {}): { id: string; number: string } {
  const id = crypto.randomUUID();
  const number = `E2E-RT-${ngauNhien(5)}`;
  const soLuong = opts.soLuong ?? 2;
  const tong = DON_GIA * soLuong;
  const kho = opts.coKho === false ? "null" : `'${khoId}'`;

  psql(`
insert into "OrdOrders" ("Id","TenantId","Number","ChannelCode","CustomerId","Status","PaymentStatus","Currency",
 "Subtotal","DiscountTotal","TaxTotal","ShippingTotal","GrandTotal","ExtraProperties","ConcurrencyStamp",
 "CreationTime","IsDeleted","CheckoutIdempotencyKey","ClosureVersion","FulfillmentStatus","FulfillmentVersion",
 "IsCancelled","PaymentVersion","ReconciliationStatus","ReconciliationVersion","ReturnStatus","RowVersion",
 "Source","Type","WarehouseId")
values ('${id}',null,'${number}','web',null,4,0,'VND',${tong},0,0,0,${tong},'{}','e2ert',now(),false,'e2ert-${id}',
 0,5,0,false,0,1,0,0,0,1,1,${kho});

insert into "OrdOrderLines" ("Id","TenantId","OrderId","Sku","Quantity","UnitPrice","DiscountAmount","TaxAmount",
 "ReturnedQuantity","CreationTime","IsDeleted")
values (gen_random_uuid(),null,'${id}','${SKU}',${soLuong},${DON_GIA},0,0,0,now(),false);

insert into "OrdStatusHistory" ("Id","TenantId","OrderId","Axis","FromStatus","ToStatus","ActorType","ReasonCode",
 "CorrelationId","EventId","VersionAfter","OccurredAtUtc","CreationTime","IsDeleted")
values (gen_random_uuid(),null,'${id}','Fulfillment',4,5,'Staff','E2E','e2ert',gen_random_uuid(),1,now(),now(),false);
`);

  donDaGieo.push(id);
  return { id, number };
}

async function goiApi<T>(method: string, path: string, body?: unknown): Promise<T> {
  const res = await fetch(`${API}${path}`, {
    method,
    headers: {
      Authorization: `Bearer ${await layToken()}`,
      ...(body === undefined ? {} : { "Content-Type": "application/json" }),
    },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const raw = await res.text();
  if (!res.ok) throw new Error(`${method} ${path} → HTTP ${res.status}: ${raw.slice(0, 400)}`);
  return (raw ? JSON.parse(raw) : null) as T;
}

const docPhieu = (id: string) => goiApi<Phieu>("GET", `/api/v1/order-returns/${id}`);

/** Phiếu dựng sẵn bằng API cho các ca không đo bước tạo. */
async function taoPhieuApi(donId: string): Promise<string> {
  const don = await goiApi<{ lines: Array<{ id: string }> }>("GET", `/api/v1/orders/${donId}`);
  const phieu = await goiApi<Phieu>("POST", "/api/v1/order-returns", {
    orderId: donId,
    warehouseId: khoId,
    reasonCode: "DOI_Y",
    idempotencyKey: crypto.randomUUID(),
    lines: [{ orderLineId: don.lines[0]!.id, quantity: 2 }],
  });
  return phieu.id;
}

const dem = (sql: string): number => Number(psql(sql).split(/\r?\n/)[0]);
const soPhieuCuaDon = (donId: string) => dem(`select count(*) from "OrdReturns" where "OrderId" = '${donId}';`);

/** Nút server render hiện trước khi React gắn sự kiện; bấm lúc đó là bấm vào hư không. */
async function choHydrate(o: Locator): Promise<void> {
  await expect(o).toBeVisible();
  await expect.poll(() => o.evaluate((el) => Object.keys(el).some((k) => k.startsWith("__reactProps")))).toBe(true);
}

async function bam(o: Locator): Promise<void> {
  await choHydrate(o);
  await o.click();
}

/** Ba lần bấm trong CÙNG một tác vụ JS — không cho React kịp vẽ lại giữa hai lần. */
async function bamDon(o: Locator): Promise<void> {
  await choHydrate(o);
  await o.evaluate((el) => {
    const b = el as HTMLButtonElement;
    b.click();
    b.click();
    b.click();
  });
}

/** Đếm (và có thể làm hỏng) mọi lời gọi **ghi** phiếu trả rời trình duyệt. */
async function theoDoiGhi(page: Page, xuLy?: (route: Route) => Promise<void>) {
  const goi: Array<{ path: string; body: Record<string, unknown> | null }> = [];
  await page.route("**/api/proxy/v1/order-returns**", async (route) => {
    const req = route.request();
    if (req.method() !== "POST") return route.continue();
    goi.push({ path: new URL(req.url()).pathname, body: req.postData() ? req.postDataJSON() : null });
    return xuLy ? xuLy(route) : route.continue();
  });
  return goi;
}

/** Server xử lý xong nhưng phản hồi không về tới trình duyệt. */
async function matPhanHoi(route: Route): Promise<void> {
  const res = await route.fetch();
  expect(res.status()).toBe(200);
  await route.abort("connectionreset");
}

const cham = async (route: Route) => {
  await new Promise((r) => setTimeout(r, 800));
  await route.continue();
};

async function moTaoPhieu(page: Page, donId: string): Promise<void> {
  await page.goto(duong(`/order/manage/${donId}`));
  await bam(page.getByTestId("order-return-create"));
  await expect(page.getByTestId("order-return-form")).toBeVisible();
}

/**
 * Chọn bằng **bàn phím**. Danh sách của `Select` đang mở ngoài khung nhìn (hai ca "mở trong khung nhìn" bên dưới giữ lỗi đó
 * ở trạng thái đỏ); các ca còn lại đo luồng phiếu trả nên đi đường bàn phím, không phụ thuộc vị trí danh sách.
 */
async function chon(page: Page, o: Locator, ten: string): Promise<void> {
  await choHydrate(o);
  await o.press("Enter");
  await page.getByRole("option", { name: ten }).press("Enter");
  await expect(o).toContainText(ten);
}

async function dienTaoPhieu(page: Page, soLuong = "2"): Promise<void> {
  await page.getByRole("spinbutton", { name: `SL trả ${SKU}` }).fill(soLuong);
  await chon(page, page.locator("#return-create-reason"), "Hàng lỗi, hư hỏng");
}

async function dienNhanHang(page: Page, tong: string): Promise<void> {
  await page.getByRole("spinbutton", { name: `Tổng đã nhận ${SKU}` }).fill(tong);
  await chon(page, page.getByRole("combobox", { name: `Cách xử lý ${SKU}` }), "Nhập lại kho");
}

const xong = (page: Page) => page.getByTestId("return-action-done");
const loi = (page: Page) => page.getByTestId("return-action-error");
const nut = (page: Page, id: string) => page.getByTestId(`return-action-${id}`);

test.beforeAll(async () => {
  khoId = (await taoKho(`E2ERT${RUN}`.toUpperCase(), `Kho trả hàng ${RUN}`)).id;
});

test.afterAll(() => {
  const don = donDaGieo.map((x) => `'${x}'`).join(",") || "null";
  try {
    xoaTaiKhoanThu(NHAN_NGUOI);
  } finally {
    psql(`
delete from "PayRefunds" where "Id" in (select "PaymentRefundId" from "OrdRefunds" where "ReturnId" in
  (select "Id" from "OrdReturns" where "OrderId" in (${don})));
delete from "OrdRefunds" where "ReturnId" in (select "Id" from "OrdReturns" where "OrderId" in (${don}));
delete from "OrdReturnHistory" where "ReturnId" in (select "Id" from "OrdReturns" where "OrderId" in (${don}));
delete from "OrdReturnLines" where "ReturnId" in (select "Id" from "OrdReturns" where "OrderId" in (${don}));
delete from "OrdReturns" where "OrderId" in (${don});
delete from "OrdStatusHistory" where "OrderId" in (${don});
delete from "OrdOrderLines" where "OrderId" in (${don});
delete from "OrdOrders" where "Id" in (${don});
delete from "InvStockLedger" where "Sku" = '${SKU}';
delete from "InvItems" where "Sku" = '${SKU}';
create temp table _ct as select "StockDocumentId" id from "InvStockDocumentLines" where "Sku" = '${SKU}';
delete from "InvStockDocumentLines" where "Sku" = '${SKU}';
delete from "InvStockDocuments" where "Id" in (select id from _ct);
delete from "InvWarehouses" where "Id" = '${khoId}';
`);
  }
});

test("danh sách lý do trả mở trong khung nhìn (chọn được bằng chuột)", async ({ page }) => {
  const don = gieoDonDaGiao();
  await dangNhap(page);
  await moTaoPhieu(page, don.id);
  await page.locator("#return-create-reason").click();
  await expect(page.getByRole("option", { name: "Hàng lỗi, hư hỏng" })).toBeInViewport({ timeout: 5_000 });
});

test("danh sách cách xử lý ở form nhận hàng mở trong khung nhìn", async ({ page }) => {
  const don = gieoDonDaGiao();
  const phieuId = await taoPhieuApi(don.id);
  await goiApi("POST", `/api/v1/order-returns/${phieuId}/approve`);
  await dangNhap(page);
  await page.goto(duong(`/order/returns/${phieuId}`));
  await bam(nut(page, "receive"));
  await page.getByRole("combobox", { name: `Cách xử lý ${SKU}` }).click();
  await expect(page.getByRole("option", { name: "Nhập lại kho" })).toBeInViewport({ timeout: 5_000 });
});

test("tạo ở chi tiết đơn → duyệt → nhận hàng → hoàn tay → đóng; bấm dồn mỗi bước đúng 1 lời gọi", async ({ page }) => {
  const don = gieoDonDaGiao();
  await dangNhap(page);
  const goi = await theoDoiGhi(page, cham);

  await moTaoPhieu(page, don.id);
  await dienTaoPhieu(page);
  await bamDon(page.getByTestId("order-return-submit"));
  const taoXong = page.getByTestId("order-return-created");
  await expect(taoXong).toContainText("Đã tạo phiếu trả");
  expect(goi).toHaveLength(1);
  expect(soPhieuCuaDon(don.id)).toBe(1);

  await taoXong.getByRole("link", { name: "Mở phiếu trả" }).click();
  await expect(page).toHaveURL(/\/order\/returns\/[0-9a-f-]{36}$/);
  const phieuId = page.url().split("/").pop()!;

  await bamDon(nut(page, "approve"));
  await expect(xong(page)).toContainText("Đã duyệt phiếu.");
  await expect(nut(page, "approve")).toHaveCount(0);
  expect(goi).toHaveLength(2);

  await bam(nut(page, "receive"));
  await dienNhanHang(page, "2");
  await bamDon(page.getByTestId("return-submit-receive"));
  await expect(xong(page)).toContainText("Đã ghi nhận hàng về.");
  expect(goi).toHaveLength(3);
  expect(goi[2]!.body).toMatchObject({ receiptRevision: 1 });
  expect(dem(`select coalesce(sum("OnHand"),0)::int from "InvItems" where "Sku" = '${SKU}';`)).toBe(2);

  await expect(nut(page, "refundGateway")).toHaveCount(0); // cổng tắt
  await bam(nut(page, "refundManual"));
  await expect(page.getByTestId("return-collection-warning")).toBeVisible(); // đơn chưa ghi nhận đã thu
  await page.locator("#return-evidence").fill(`UNC-${RUN}`);
  await bamDon(page.getByTestId("return-submit-refundManual"));
  await expect(xong(page)).toContainText("Đã ghi nhận hoàn tiền.");
  expect(goi).toHaveLength(4);
  expect(goi[3]!.body).toMatchObject({ attemptNo: 1, soTien: 200000, evidenceReference: `UNC-${RUN}` });

  await bamDon(nut(page, "close"));
  await expect(xong(page)).toContainText("Đã đóng phiếu.");
  expect(goi).toHaveLength(5);
  expect(await docPhieu(phieuId)).toMatchObject({
    status: "Closed",
    goodsStatus: "Received",
    refundStatus: "Succeeded",
    refundedAmount: 200000,
  });
});

test("mất phản hồi khi tạo: giữ form, gửi lại cùng khoá, không sinh phiếu thứ hai", async ({ page }) => {
  const don = gieoDonDaGiao();
  await dangNhap(page);
  let hong = true;
  const goi = await theoDoiGhi(page, (route) => (hong ? matPhanHoi(route) : route.continue()));

  await moTaoPhieu(page, don.id);
  await dienTaoPhieu(page);
  await page.getByTestId("order-return-submit").click();
  await expect(page.getByTestId("order-return-error")).toContainText("Chưa rõ phiếu đã được tạo hay chưa");
  await expect(page.getByTestId("order-return-form")).toBeVisible();
  await expect(page.getByRole("spinbutton", { name: `SL trả ${SKU}` })).toHaveValue("2");

  hong = false;
  await page.getByTestId("order-return-submit").click();
  await expect(page.getByTestId("order-return-created")).toContainText("không tạo thêm phiếu mới");
  expect(goi).toHaveLength(2);
  expect(goi[1]!.body!.idempotencyKey).toBe(goi[0]!.body!.idempotencyKey);
  expect(soPhieuCuaDon(don.id)).toBe(1);
});

test("409 thật (phiếu đã đổi ở nơi khác) ⇒ báo lỗi và tải lại phiếu", async ({ page }) => {
  const don = gieoDonDaGiao();
  const phieuId = await taoPhieuApi(don.id);
  await dangNhap(page);
  const goi = await theoDoiGhi(page);
  await page.goto(duong(`/order/returns/${phieuId}`));
  await choHydrate(nut(page, "approve"));

  await goiApi("POST", `/api/v1/order-returns/${phieuId}/approve`); // người khác duyệt trước
  const traVe = page.waitForResponse((r) => r.url().endsWith(`/order-returns/${phieuId}/approve`));
  await nut(page, "approve").click();
  expect((await traVe).status()).toBe(409);

  await expect(loi(page)).toContainText("eCommerce:Sales:0010");
  await expect(nut(page, "approve")).toHaveCount(0);
  await expect(nut(page, "receive")).toBeVisible();
  expect(goi).toHaveLength(1);
});

test("401 giữ form nhận hàng; 502 đóng form và cảnh báo; hàng về đủ → chốt tiền hoàn → đóng", async ({ page }) => {
  const don = gieoDonDaGiao();
  const phieuId = await taoPhieuApi(don.id);
  await goiApi("POST", `/api/v1/order-returns/${phieuId}/approve`);
  await dangNhap(page);
  let gia: number | null = 401;
  const goi = await theoDoiGhi(page, (route) =>
    gia === null ? route.continue() : route.fulfill({ status: gia, contentType: "text/plain", body: "" }),
  );
  await page.goto(duong(`/order/returns/${phieuId}`));

  await bam(nut(page, "receive"));
  await dienNhanHang(page, "2");
  await page.getByTestId("return-submit-receive").click();
  await expect(loi(page)).toContainText("Phiên đăng nhập đã hết");
  await expect(page.getByTestId("return-panel-receive")).toBeVisible();
  await expect(page.getByRole("spinbutton", { name: `Tổng đã nhận ${SKU}` })).toHaveValue("2");

  gia = 502;
  await page.getByTestId("return-submit-receive").click();
  await expect(loi(page)).toContainText("Chưa xác định được thao tác");
  await expect(page.getByTestId("return-panel-receive")).toHaveCount(0);
  await expect(page.getByTestId("return-reload")).toBeVisible();
  expect(goi).toHaveLength(2);
  expect(goi[1]!.body).toEqual(goi[0]!.body);

  gia = null;
  await bam(nut(page, "receive"));
  await dienNhanHang(page, "2");
  await page.getByTestId("return-submit-receive").click();
  await expect(xong(page)).toContainText("Đã ghi nhận hàng về.");

  await bam(nut(page, "settle"));
  await page.locator("#return-reason").fill("Khách đồng ý không hoàn thêm");
  await bamDon(page.getByTestId("return-submit-settle"));
  await expect(xong(page)).toContainText("Đã chốt tiền hoàn.");
  await bam(nut(page, "close"));
  await expect(xong(page)).toContainText("Đã đóng phiếu.");
  expect(goi).toHaveLength(5);
  expect(await docPhieu(phieuId)).toMatchObject({ status: "Closed", refundedAmount: 0 });
});

test("mất mạng khi hoàn tay: cảnh báo, tải lại thấy đã hoàn, không gửi lại", async ({ page }) => {
  const don = gieoDonDaGiao();
  const phieuId = await taoPhieuApi(don.id);
  await goiApi("POST", `/api/v1/order-returns/${phieuId}/approve`);
  await dangNhap(page);
  await page.goto(duong(`/order/returns/${phieuId}`));
  await bam(nut(page, "receive"));
  await dienNhanHang(page, "2");
  await page.getByTestId("return-submit-receive").click();
  await expect(xong(page)).toContainText("Đã ghi nhận hàng về.");

  const goi = await theoDoiGhi(page, matPhanHoi);
  await bam(nut(page, "refundManual"));
  await page.locator("#return-evidence").fill(`UNC-MM-${RUN}`);
  await page.getByTestId("return-submit-refundManual").click();

  await expect(loi(page)).toContainText("Chưa xác định được thao tác");
  await expect(page.getByTestId("return-panel-refundManual")).toHaveCount(0);
  // Phiếu vừa tải lại đã hoàn đủ: hết nút hoàn, hiện nút đóng.
  await expect(nut(page, "refundManual")).toHaveCount(0);
  await expect(nut(page, "close")).toBeVisible();
  expect(goi).toHaveLength(1);
  expect((await docPhieu(phieuId)).refundedAmount).toBe(200000);
});

test("từ chối (lý do ngắn bị chặn ở form) và huỷ phiếu", async ({ page }) => {
  const [tuChoi, huy] = [gieoDonDaGiao(), gieoDonDaGiao()];
  const [idTuChoi, idHuy] = [await taoPhieuApi(tuChoi.id), await taoPhieuApi(huy.id)];
  await dangNhap(page);
  const goi = await theoDoiGhi(page);

  await page.goto(duong(`/order/returns/${idTuChoi}`));
  await bam(nut(page, "reject"));
  await page.locator("#return-reason").fill("ab");
  await page.getByTestId("return-submit-reject").click();
  await expect(page.getByTestId("return-input-problem")).toBeVisible();
  expect(goi).toHaveLength(0);
  await page.locator("#return-reason").fill("Hàng đã qua sử dụng");
  await bamDon(page.getByTestId("return-submit-reject"));
  await expect(xong(page)).toContainText("Đã từ chối phiếu.");
  await expect(nut(page, "approve")).toHaveCount(0);

  await page.goto(duong(`/order/returns/${idHuy}`));
  await bam(nut(page, "cancel"));
  await page.locator("#return-reason").fill("Khách đổi ý giữ lại hàng");
  await bamDon(page.getByTestId("return-submit-cancel"));
  await expect(xong(page)).toContainText("Đã huỷ phiếu.");

  expect(goi).toHaveLength(2);
  expect((await docPhieu(idTuChoi)).status).toBe("Rejected");
  expect((await docPhieu(idHuy)).status).toBe("Cancelled");

  // Danh sách hiện đủ hai phiếu với nhãn trạng thái.
  await page.goto(duong(`/order/returns?orderId=${huy.id}`));
  await expect(page.getByRole("row").filter({ hasText: huy.number })).toContainText("Đã huỷ");
});

async function dangNhapVoi(browser: Browser, tk: TaiKhoanThu): Promise<Page> {
  const ctx = await browser.newContext({ baseURL: test.info().project.use.baseURL, locale: "vi-VN" });
  const page = await ctx.newPage();
  await page.goto("/login");
  await page.locator('input[name="username"]').fill(tk.email);
  await page.locator('input[name="password"]').fill(tk.matKhau);
  await page.getByRole("button", { name: "Đăng nhập" }).click();
  await expect(page).not.toHaveURL(/\/login/, { timeout: 30_000 });
  return page;
}

test("D-679 · vai không có quyền xem kho: chỉ chọn được kho của đơn; đơn chưa gán kho thì không mở form", async ({
  browser,
}) => {
  const coKho = gieoDonDaGiao();
  const khongKho = gieoDonDaGiao({ coKho: false });
  const tk = taoTaiKhoanThu({ nhan: NHAN_NGUOI, buocDoi: false });
  for (const quyen of ["eCommerce.Orders", "eCommerce.Orders.Return.View", "eCommerce.Orders.Return.Request"]) {
    psql(`
insert into "AbpPermissionGrants" ("Id","TenantId","Name","ProviderName","ProviderKey")
select gen_random_uuid(), null, '${quyen}', 'U', u."Id"::text from "AbpUsers" u where u."Email" = '${tk.email}';
`);
  }

  const page = await dangNhapVoi(browser, tk);
  try {
    await page.goto(duong(`/order/manage/${khongKho.id}`));
    await expect(page.getByTestId("order-return-no-warehouse")).toContainText("Không đọc được danh sách kho");
    await expect(page.getByTestId("order-return-create")).toHaveCount(0);

    await moTaoPhieu(page, coKho.id);
    await expect(page.locator("#return-create-warehouse")).toContainText(khoId.slice(0, 8));
    await page.locator("#return-create-warehouse").click();
    await expect(page.getByRole("option")).toHaveCount(1);
    await page.keyboard.press("Escape");
    await dienTaoPhieu(page);
    await page.getByTestId("order-return-submit").click();
    await expect(page.getByTestId("order-return-created")).toContainText("Đã tạo phiếu trả");
    expect(soPhieuCuaDon(coKho.id)).toBe(1);
    expect(soPhieuCuaDon(khongKho.id)).toBe(0);
  } finally {
    await page.context().close();
  }
});
