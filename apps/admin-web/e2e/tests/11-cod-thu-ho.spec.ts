import { expect, test, type Locator, type Page } from "@playwright/test";

import vi from "../../messages/vi.json";
import {
  BUSINESS_GIA,
  ID_DON,
  ID_VAN_DON,
  ID_YEU_CAU,
  loiApi,
  moApiGiaCod,
  yeuCauGia,
  type ApiGiaCod,
} from "../support/api-gia-cod";

/**
 * **`SHP-003` — thao tác trên đường tiền của khối "Tiền thu hộ"** (`W28-4`; nợ `N291` §5 #1, `D-643` ⑥).
 *
 * Trình duyệt thật + BFF thật + API giả (xem `support/api-gia-cod.ts`). Mỗi ca đếm lời gọi ghi tới API: thứ đo là
 * "bao nhiêu lệnh đổi tiền rời khỏi màn", không phải chữ trên nút.
 */
let api: ApiGiaCod;
const chu = vi.common.cod;

test.beforeAll(async () => {
  test.setTimeout(180_000);
  api = await moApiGiaCod();
});

test.afterAll(async () => {
  await api?.dong();
});

test.beforeEach(() => api.lamSach());

async function dangNhapGia(page: Page): Promise<void> {
  await page.goto(`${api.url}/login`);
  await page.locator('input[name="username"]').fill("e2e@cod.local");
  await page.locator('input[name="password"]').fill("khong-co-that");
  await page.getByRole("button", { name: "Đăng nhập" }).click();
  await page.waitForURL((u) => !u.pathname.startsWith("/login"));
}

/** Nút do server render đã hiện trước khi React gắn sự kiện; bấm lúc đó là bấm vào hư không. Chờ đúng thời điểm hydrate. */
async function choHydrate(page: Page): Promise<void> {
  await page.waitForFunction(() => {
    const el = document.querySelector('[data-testid="cod-actions"]');
    return !!el && Object.keys(el).some((k) => k.startsWith("__reactProps"));
  });
}

async function moTabVanDon(page: Page): Promise<void> {
  await dangNhapGia(page);
  await page.goto(`${api.url}/${BUSINESS_GIA}/order/manage/${ID_DON}?tab=shipment`);
  await expect(page.getByTestId("cod-panel")).toBeVisible();
  await choHydrate(page);
}

/** Ba lần bấm trong CÙNG một tác vụ JS — nhanh hơn mọi người dùng, không cho React kịp vẽ lại giữa hai lần. */
async function bamDon(nut: Locator): Promise<void> {
  await nut.evaluate((el) => {
    const b = el as HTMLButtonElement;
    b.click();
    b.click();
    b.click();
  });
}

/** Chờ lời gọi đầu tới API, rồi chờ thêm cho lời gọi thừa (nếu có) kịp tới. */
async function choDungMotLoiGoi(page: Page): Promise<void> {
  await expect.poll(() => api.ghi.length).toBeGreaterThanOrEqual(1);
  await page.waitForTimeout(2000);
  expect(api.ghi).toHaveLength(1);
}

async function dienForm(page: Page, soMoi = "300000"): Promise<void> {
  await page.getByTestId("cod-change").click();
  await expect(page.getByTestId("cod-dialog-yeuCau")).toBeVisible();
  await page.locator("#cod-new-amount").fill(soMoi);
  await page.locator("#cod-new-amount").blur();
  await page.locator("#cod-reason").fill("Khách thêm một món vào đơn");
}

test("gửi yêu cầu đổi: bấm dồn ⇒ đúng 1 lời gọi, nút khoá trong lúc chờ", async ({ page }) => {
  api.traLoi(() => ({ body: yeuCauGia(5), treMs: 1500 }));
  await moTabVanDon(page);
  await dienForm(page);

  const nut = page.getByTestId("cod-change-submit");
  await bamDon(nut);
  await expect(nut).toBeDisabled();
  await choDungMotLoiGoi(page);
  expect(api.ghi[0]!.path).toBe(`/api/v1/shipping/shipments/${ID_VAN_DON}/cod-adjustments`);
  expect(api.ghi[0]!.body).toMatchObject({ newCodAmount: 300000, currency: "VND" });
});

test("duyệt rồi từ chối bấm dồn ⇒ đúng 1 lời gọi", async ({ page }) => {
  api.datYeuCauMo(yeuCauGia(1));
  api.traLoi(() => ({ body: yeuCauGia(5), treMs: 1500 }));
  await moTabVanDon(page);
  await page.getByTestId("cod-review").click();
  await page.locator("#cod-reject-reason").fill("Không đủ chứng từ đối chiếu");

  await page.getByTestId("cod-dialog-duyet").evaluate((hop) => {
    hop.querySelector<HTMLButtonElement>('[data-testid="cod-approve"]')!.click();
    hop.querySelector<HTMLButtonElement>('[data-testid="cod-approve"]')!.click();
    hop.querySelector<HTMLButtonElement>('[data-testid="cod-reject"]')!.click();
  });
  await choDungMotLoiGoi(page);
  expect(api.ghi[0]!.path).toBe(`/api/v1/shipping/cod-adjustments/${ID_YEU_CAU}/approve`);
});

test("đóng yêu cầu chưa xác định và đối soát ngay: bấm dồn ⇒ đúng 1 lời gọi mỗi thao tác", async ({ page }) => {
  api.datYeuCauMo(yeuCauGia(6));
  api.traLoi(() => ({ body: yeuCauGia(7), treMs: 1500 }));
  await moTabVanDon(page);
  await page.getByTestId("cod-close-unknown").click();
  await page.locator("#cod-close-reason").fill("Hãng xác nhận qua điện thoại là không đổi");
  await bamDon(page.getByTestId("cod-close-unknown-submit"));
  await choDungMotLoiGoi(page);
  expect(api.ghi[0]!.path).toBe(`/api/v1/shipping/cod-adjustments/${ID_YEU_CAU}/close-unknown`);

  api.lamSach();
  api.datYeuCauMo(yeuCauGia(6));
  api.traLoi(() => ({ body: { outcome: 4 }, treMs: 1500 }));
  await page.reload();
  await choHydrate(page);
  await expect(page.getByTestId("cod-reconcile")).toBeEnabled();
  await bamDon(page.getByTestId("cod-reconcile"));
  await choDungMotLoiGoi(page);
  expect(api.ghi[0]!.path).toBe(`/api/v1/shipping/shipments/${ID_VAN_DON}/cod-reconcile`);
});

test("gửi lại từ cùng một form giữ nguyên RequestKey; mở form mới sinh khoá mới", async ({ page }) => {
  api.traLoi(() => loiApi(409, "eCommerce:Messaging:0002"));
  await moTabVanDon(page);
  await dienForm(page);

  const nut = page.getByTestId("cod-change-submit");
  await nut.click();
  await expect(page.getByTestId("cod-action-error")).toContainText("eCommerce:Messaging:0002");
  await nut.click();
  await expect.poll(() => api.ghi.length).toBe(2);
  const khoa = api.ghi[0]!.body!.requestKey as string;
  expect(khoa).toMatch(/^[0-9a-f-]{36}$/);
  expect(api.ghi[1]!.body!.requestKey).toBe(khoa);

  // Lời gọi thứ hai tới API trước khi phản hồi về trình duyệt; đang gọi thì hộp thoại nuốt `Escape`.
  await expect(nut).toBeEnabled();
  await page.keyboard.press("Escape");
  await expect(page.getByTestId("cod-dialog-yeuCau")).toBeHidden();
  await dienForm(page);
  await page.getByTestId("cod-change-submit").click();
  await expect.poll(() => api.ghi.length).toBe(3);
  expect(api.ghi[2]!.body!.requestKey).not.toBe(khoa);
});

test("hãng từ chối số tiền rồi gửi lại cùng form ⇒ cả hai lỗi đều chỉ đóng và mở lại, RequestKey không đổi", async ({
  page,
}) => {
  // Chữ viết thẳng, không lấy từ `vi.json`: ca này phải đỏ khi câu hướng dẫn bị bỏ khỏi bản dịch.
  const HUONG_DAN = "Đóng hộp thoại và mở lại để gửi số mới";
  api.traLoi(() => loiApi(400, "eCommerce:Shipping:0308"));
  await moTabVanDon(page);
  await dienForm(page);

  const hop = page.getByTestId("cod-dialog-yeuCau");
  const loi = hop.getByTestId("cod-action-error");
  const nut = page.getByTestId("cod-change-submit");
  await nut.click();
  await expect(loi).toContainText("eCommerce:Shipping:0308");
  await expect(loi).toContainText(HUONG_DAN);

  // Sau lần từ chối, dòng cũ giữ khoá này ⇒ server trả xung đột khoá cho nội dung mới.
  api.traLoi(() => loiApi(409, "eCommerce:Messaging:0001"));
  await page.locator("#cod-new-amount").fill("200000");
  await page.locator("#cod-new-amount").blur();
  await expect(nut).toBeEnabled();
  await nut.click();
  await expect(loi).toContainText("eCommerce:Messaging:0001");
  await expect(loi).toContainText(HUONG_DAN);

  expect(api.ghi).toHaveLength(2);
  expect(api.ghi[1]!.body).toMatchObject({ newCodAmount: 200000 });
  expect(api.ghi[1]!.body!.requestKey).toBe(api.ghi[0]!.body!.requestKey);

  // Ô nhập quá 15 chữ số chỉ báo số quá lớn, không mượn câu của `0308`.
  await page.locator("#cod-new-amount").fill("1234567890123456");
  await page.locator("#cod-new-amount").blur();
  await expect(hop).toContainText("Số tiền quá lớn.");
});

test("hãng cần OTP ⇒ tự mở hộp OTP sau khi gửi; đổi một bước ⇒ không mở", async ({ page }) => {
  api.traLoi(() => ({ body: yeuCauGia(2) }));
  await moTabVanDon(page);
  await dienForm(page);
  await page.getByTestId("cod-change-submit").click();
  await expect(page.getByTestId("cod-dialog-otp")).toBeVisible();
  await expect(page.getByTestId("cod-dialog-yeuCau")).toBeHidden();

  api.traLoi(() => ({ body: yeuCauGia(5, { requiresOtp: false }) }));
  await page.reload();
  await choHydrate(page);
  await dienForm(page);
  await page.getByTestId("cod-change-submit").click();
  await expect(page.getByTestId("cod-result")).toContainText(chu.status["5"]);
  await expect(page.getByTestId("cod-dialog-otp")).toBeHidden();
});

test("OTP: ô mật khẩu, chặn sao chép/cắt/kéo, xoá ngay sau khi gửi, bấm dồn 1 lời gọi, không ra URL/console", async ({
  page,
}) => {
  const OTP = "482915";
  const urls: string[] = [];
  const nhatKy: string[] = [];
  page.on("request", (r) => urls.push(r.url()));
  page.on("console", (m) => nhatKy.push(m.text()));

  api.datYeuCauMo(yeuCauGia(2));
  api.traLoi(() => ({ ...loiApi(400, "eCommerce:Shipping:0303"), treMs: 1500 }));
  await moTabVanDon(page);
  await page.getByTestId("cod-enter-otp").click();

  const o = page.locator("#cod-otp");
  await expect(o).toHaveAttribute("type", "password");
  await expect(o).toHaveAttribute("autocomplete", "off");
  await o.fill(OTP);
  const biChan = await o.evaluate((el) => {
    const chan = (ev: Event) => !el.dispatchEvent(ev);
    return {
      copy: chan(new ClipboardEvent("copy", { bubbles: true, cancelable: true })),
      cut: chan(new ClipboardEvent("cut", { bubbles: true, cancelable: true })),
      keo: chan(new DragEvent("dragstart", { bubbles: true, cancelable: true })),
    };
  });
  expect(biChan).toEqual({ copy: true, cut: true, keo: true });

  await bamDon(page.getByTestId("cod-otp-submit"));
  await expect(o).toHaveValue("");
  await choDungMotLoiGoi(page);
  expect(api.ghi[0]).toEqual({ path: `/api/v1/shipping/cod-adjustments/${ID_YEU_CAU}/verify`, body: { otp: OTP } });

  // Sai OTP: hộp vẫn mở, ô trống, mã lỗi hiện.
  await expect(page.getByTestId("cod-dialog-otp").getByTestId("cod-action-error")).toContainText(
    "eCommerce:Shipping:0303",
  );
  await expect(o).toHaveValue("");
  expect(urls.filter((u) => u.includes(OTP))).toEqual([]);
  expect(nhatKy.filter((d) => d.includes(OTP))).toEqual([]);
});

test("D-643: sau 0101 không còn nút đổi, hiện hướng dẫn cấu hình và khoá thiếu", async ({ page }) => {
  api.traLoi(() => loiApi(400, "eCommerce:Shipping:0101", { missing: "ShippingHub.Cod.OtpTtlSeconds" }));
  await moTabVanDon(page);
  await dienForm(page);
  await page.getByTestId("cod-change-submit").click();

  const huongDan = page.getByTestId("cod-not-configured");
  await expect(huongDan).toContainText(chu.notConfigured.title);
  await expect(huongDan).toContainText("ShippingHub.Cod.OtpTtlSeconds");
  await expect(page.getByTestId("cod-dialog-yeuCau")).toBeHidden();
  await expect(page.getByTestId("cod-change")).toHaveCount(0);
});

test("D-643: 0302 khi duyệt hiện ngay trong hộp duyệt", async ({ page }) => {
  api.datYeuCauMo(yeuCauGia(1));
  api.traLoi(() => loiApi(409, "eCommerce:Shipping:0302"));
  await moTabVanDon(page);
  await page.getByTestId("cod-review").click();
  await page.getByTestId("cod-approve").click();

  const loi = page.getByTestId("cod-dialog-duyet").getByTestId("cod-action-error");
  await expect(loi).toContainText("eCommerce:Shipping:0302");
  await expect(loi).toContainText(chu.errors.S0302);
});

test("menu có mục lệch tiền COD và mở được màn (trạng thái rỗng)", async ({ page }) => {
  await dangNhapGia(page);
  await page.goto(`${api.url}/${BUSINESS_GIA}/shipping/discrepancies`);
  await expect(page.getByTestId("discrepancies-empty")).toBeVisible();
  await expect(page.locator(`a[href="/${BUSINESS_GIA}/shipping/discrepancies"]`).first()).toBeAttached();
});
