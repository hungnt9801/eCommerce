# Triển khai WP-52 — sinh 236 ảnh chuẩn Linux (chuỗi `ui-2`, phiên N183, 04/12/2026)

> Phiên `N183`, nhánh `feat/ui-wp52-ci-linux`, chuỗi `ui-2`, WP-52 hàng `U52-2` (sinh ảnh Linux + commit).
> Căn cứ: `D-405` ①(a) (sinh bằng container `mcr.microsoft.com/playwright:v1.64.1-noble` trên Linux engine máy dev)
> và `D-405` ② (hợp đồng UI = 27 route + axe + matrix; **207 ảnh story là cổng tay có bằng chứng**, không phải
> required check). Đặc tả: [`docs/ui/11-ci-linux.md`](../ui/11-ci-linux.md) · hàng chuỗi:
> [`docs/agents/bang-phien-ui-2.md`](../agents/bang-phien-ui-2.md) · khuôn hình thức:
> [`docs/ops/UI-51-ci-patch.md`](UI-51-ci-patch.md) · quyết định: [`docs/nhanh/decisions.md`](../nhanh/decisions.md)
> (`D-405`, `D-408`). Đây là **hàng `U52-2`**: sinh ảnh + commit ảnh; **không** sửa `ci.yml`, **không** đổi mã sản phẩm.

## 0. Cảnh báo phạm vi — đọc trước

- **Chỉ sinh lại ảnh chuẩn** trong `apps/admin-web/e2e/visual/__screenshots__/`, không hậu tố nền tảng (`D-331`).
  **0 dòng mã sản phẩm** bị đổi; thay đổi duy nhất ngoài ảnh là `D-408` (một dòng `mask` test-only ở ca `#5`, dưới đây).
- Bộ 236 ảnh là **ảnh chuẩn dùng chung**; sinh một lần trên Linux này để lần chạy CI Linux đầu tiên ở `U52-n1`
  là **phép thử chấp nhận**, không phải lượt sinh.
- **Story (207 ảnh) không vào CI** — là **cổng tay có bằng chứng** (`D-405` ②). Bản vá `ci.yml` (step `11b`) là việc
  **người** ở `U52-n1`; tệp này **không** chứa và **không** áp bản vá đó.
- **CHẶN CÒN MỞ** (xem §5): **2 lượt kiểm sạch liên tiếp CHƯA đạt** trên DB sạch; bộ visual chưa tất định theo trạng thái
  DB. Không được ghi "xanh" cho hàng này khi chưa có quyết định hướng.

## 1. Mục đích + phạm vi

- Sinh **236 PNG** chuẩn so ảnh bằng **Linux engine** của máy dev, đúng `D-405` ①(a):
  **29 ảnh non-story** (27 route + 2 `en-*`) + **207 ảnh `story-*`** = **236**.
- Tái sinh **đúng tại chỗ** trong `apps/admin-web/e2e/visual/__screenshots__/`, **không** thêm hậu tố nền tảng,
  **không** thêm/không xoá đường dẫn (BR-08: tập đường dẫn = manifest 236 dòng).
- **Không** đổi mã sản phẩm, **không** đổi ngưỡng `maxDiffPixelRatio 0.001`, viewport `1440×900`, `deviceScaleFactor 1`,
  `locale vi-VN`, `timezone Asia/Ho_Chi_Minh`, `animations: disabled`, **không** `test.skip`/`fixme`, **không**
  `continue-on-error`.
- Story là **cổng tay có bằng chứng**, **không** phải required check (`D-405` ②). Muốn đưa story vào CI phải có `D-xx` mới.

## 2. Môi trường đo được (dùng lại được, không suy đoán)

| Thành phần | Giá trị đo `N183` |
|---|---|
| Image dẫn xuất | `ecommerce-sinh-anh-linux:u52` (commit từ container `u52-build`), dung lượng **5,10 GB**, id `sha256:0d0045e23f87294ecfac329df1ca86ce208af6225b9bef02f0b9bf1b77663470` |
| Image nền | `mcr.microsoft.com/playwright:v1.64.1-noble`, digest `sha256:2f05f8a734509a7b3f26a912639488ee08f58a7b292d14d62271bcff9038768f` |
| Node | `node v24.16.0` |
| pnpm | `10.22.0` |
| .NET | `10.0.400` |
| Playwright | `1.64.1` |
| `fc-match Inter` | `wqy-zenhei.ttc: "WenQuanYi Zen Hei"` (Inter do `next/font` tự host — không lấy từ font hệ thống) |
| Nhân | `uname` → `Linux 6.18.40.1-microsoft-standard-WSL2 x86_64` |
| Bản phân phối | Ubuntu `24.04.5 LTS` |

- Image dựng **một lần**; các lượt sinh/kiểm đều chạy trong cùng image để phép đo tái lập.
- Container làm việc: `u52-sinh-anh`; DB sạch riêng: `ecommerce_u52`; mount `/var/run/docker.sock` cho
  `e2e/support/psql.ts`.

## 3. Quy trình tái lập (đã chạy thật, theo thứ tự)

1. **Chuẩn bị** — `pwsh -File tools/sinh-anh-linux.ps1 -CheDo ChuanBi`
   - Tạo container `u52-sinh-anh`, mount `/var/run/docker.sock`, copy `git archive HEAD` vào `/work`, DB sạch `ecommerce_u52`.
2. **Dựng môi trường trong container** — `-CheDo Chay -Phase prepare`
   - `pnpm install --frozen-lockfile` · `dotnet build` · chạy `DbMigrator` · `pnpm build` · `build-storybook`
     (kết thúc **exit 0**).
3. **Trước MỖI lượt đo** (bắt buộc):
   - `docker exec ecommerce-redis redis-cli FLUSHALL` **rồi** drop/create DB `ecommerce_u52`.
   - Vì sao: nếu không xoá Redis, cache OpenIddict giữ application của DB cũ ⇒ **mọi luồng** đỏ
     `EntityNotFoundException OpenIddictApplication` (đã đo). Reset Redis + DB là điều kiện để 8 luồng E2E xanh.
4. **E2E trên DB sạch** — `pnpm --filter @ecommerce/admin-web e2e` (8 luồng) → **8/8 xanh**.
   - Đúng thứ tự của `tools/kiem-tat-ca.ps1 -DayDu`: **E2E trước visual**.
5. **Sinh ảnh** — `-CheDo Chay -Phase sinh` (lượt `--update` **duy nhất**):
   - Route: **92/92 xanh** (**6,8 phút**).
   - Story: **386/386 xanh** (**15,0 phút**).
6. **Kéo ảnh ra** — `-CheDo CopyRa`, rồi kiểm mốc trước khi commit:
   - **163/236 PNG đổi byte**, **73 byte trùng** (đúng cho phép §7.3 của `docs/ui/11-ci-linux.md`).
   - **0 `A`/`D`/tệp lạ**; tập đường dẫn đổi **⊆** danh sách 236 của `f486072` (BR-08).
   - Commit ảnh (một commit ảnh-only) — xem §6.
7. **Báo cáo axe** (đi kèm lượt sinh):
   - Route: `tong.dem.critical = 0`, `soRouteBoQua = 0`.
   - Matrix: `tong.tongDem.critical = 0`, `soRouteBoQua = 0`.
   - Đây là số của **lượt sinh**, dùng làm bằng chứng cổng tay; **không** phải kết luận a11y PASS (`D-405` ②:
     8 `serious` là nợ kế thừa; P1 của `U52-3 a11y` = critical + serious).

### 3.1 Manifest SHA-256

- **236 dòng** (29 route + 207 story) tại `artifacts/agents/u52/manifest-sha256.txt`.
- `artifacts/` **gitignored** — không commit; đây là bằng chứng cục bộ của lượt sinh, kèm dòng tóm tắt trong tài liệu
  (không dán 236 dòng vào đây).
- Tóm tắt: **236 tệp / 163 đổi byte / 73 trùng byte / 0 thêm / 0 xoá**.

## 4. Sự cố đã xử lý trong U52-2 (ghi lại để lần sau không lặp)

1. **Cờ ngắn của `docker` bị PowerShell nuốt** — trong `tools/sinh-anh-linux.ps1`, `Invoke-Docker` là **advanced function**
   nên cờ ngắn `-d/-v/-f/-p` bị hiểu thành common parameter, không tới `docker`. Đã đổi sang cờ dài
   `--detach/--volume/--tag/--file/--parents`.
2. **Container không có `/work`** — image commit tay (không build từ Dockerfile) không sẵn `/work`; script tạo `/work`
   trước khi giải nén `git archive`.
3. **`D-408`** — ca `#5 product/inventory` lệch vì bảng auto-layout co bề rộng cột theo `tbody` (chứa `runId` mới mỗi lượt;
   đo **2 445 px**, ratio **0.01** > `0.001`). Áp recipe `D-338`: thêm **một** dòng mask hẹp `main table thead` cho ca `#5`
   (cùng hình thức các ca `#4/#6/#8/#13/#19/#21/#24`), sinh lại **duy nhất** `05-product-inventory.png`. Không đổi
   `support/manhinh.ts`, không nới ngưỡng, không bỏ ca.

## 5. CHẶN CÒN MỞ — 2 lượt sạch liên tiếp CHƯA đạt (không giấu)

Trên DB sạch `ecommerce_u52`, **hai lượt kiểm sạch liên tiếp (không `--update`) chưa cùng xanh**. Số đo:

| Lượt | Trạng thái DB | Kết quả |
|---|---|---|
| Sạch (trước `D-408`) | reset DB chuẩn | **91/92** — chỉ `#5` đỏ |
| Sạch (sau `D-408`) | reset DB chuẩn | **91/92** — `#13 pos/bill/list` đỏ **1 619 px (ratio 0.01)** |
| DB tích luỹ fixture lượt trước | 22 phiếu > `PAGE_SIZE 20` | `#5/#6/#8/#13` lệch lớn (**33–49 %** pixel) do **chiều cao bảng** đổi |

- `#13`: khối lọc (`Trạng thái` + nút `Lọc`) **dịch ngang 12 px** giữa hai lượt; nghi khác biệt trạng thái tải/dữ liệu
  của thanh lọc — **chưa kết luận**.
- Nguyên nhân gốc: bộ visual **chưa tất định theo trạng thái DB** — fixture được tạo mới mỗi lượt và `runId` **17 chữ số**
  đổi mỗi lượt.
- **Cần người/`decider` quyết định hướng**: thêm wait/fixed-width/mask cho vùng dao động, hay chấp nhận phép thử `U52-n1`
  trên CI (`D-405` ①(a): lần CI Linux đầu tiên là phép thử chấp nhận). **Không** tự nới ngưỡng, không bỏ ca để xanh.

## 6. Đường lùi

- **Ảnh**: `git checkout f486072 -- apps/admin-web/e2e/visual/__screenshots__` — trả đúng tập 236 ảnh về mốc trước chuỗi
  (`f486072` = "đóng chuỗi ui-1 + mở chuỗi ui-2"). Ảnh chỉ là dữ liệu đo, không có dữ liệu nghiệp vụ.
- **Image/container**: `-CheDo Don` để dọn container, rồi `docker rmi ecommerce-sinh-anh-linux:u52` (và container
  `u52-build` nếu còn). Không ảnh hưởng môi trường dev khác.
- **DB `ecommerce_u52`**: chỉ chứa fixture, **không có dữ liệu thật** ⇒ drop được. Không đụng DB dev/production.
- **`D-408`**: lùi bằng cách xoá **đúng một dòng** `mask: (page) => [page.locator("main table thead")]` (+ comment)
  trong ca `#5` của `apps/admin-web/e2e/visual/specs/01-tinh.spec.ts`, rồi sinh lại `05-product-inventory.png`
  trong môi trường Linux chuẩn. `git revert` commit `D-408` (test-only) nếu cần.
- **Commit ảnh**: `git revert` đúng commit ảnh (một commit ảnh-only, không gộp việc khác); không `force-push`.

## 7. Ghi rõ ranh giới việc

- **Story không vào CI** — 207 ảnh `story-*` là **cổng tay có bằng chứng** ở `U52-2`/`U52-3`, không phải required check
  (`D-405` ②).
- **Bản vá `ci.yml` step `11b`** (đọc `axe-summary.json` + `axe-matrix-summary.json`, `critical = 0` và
  `soRouteBoQua = 0`, fail-closed khi thiếu báo cáo) là việc **người** ở **`U52-n1`**, **một commit riêng**; **không**
  thuộc tệp này và `ops` không sửa `.github/workflows/ci.yml`.
- **Không** đổi branch protection, **không** đổi tên/required check.

## 8. Liên kết

- Đặc tả: [`docs/ui/11-ci-linux.md`](../ui/11-ci-linux.md) — §1.4 (BR-01/02/06/07/08/09/10/12/13), §3.1, §3.2, §4.
- Hàng chuỗi: [`docs/agents/bang-phien-ui-2.md`](../agents/bang-phien-ui-2.md) — `U52-2`/`U52-n1`.
- Khuôn hình thức: [`docs/ops/UI-51-ci-patch.md`](UI-51-ci-patch.md) · [`docs/ops/UI-51-deploy.md`](UI-51-deploy.md).
- Quyết định: [`docs/nhanh/decisions.md`](../nhanh/decisions.md) — `D-405` (①(a) sinh Linux, ② story là cổng tay),
  `D-408` (mask `thead` ca `#5`), `D-331` (một bộ ảnh, không hậu tố nền tảng), `D-338`/`D-364` (recipe mask hẹp).
- Công cụ: `tools/sinh-anh-linux.ps1` (các chế độ `ChuanBi`/`Chay`/`CopyRa`/`Don`) · `tools/kiem-tat-ca.ps1 -DayDu`
  (thứ tự E2E trước visual).
