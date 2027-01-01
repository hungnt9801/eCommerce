# Handover N341 — chuỗi `gd3-3` / hàng `W33-2` — đóng lát `10`, `11`; lát `8c` đã thiết kế, chưa code

> Phiên `N341` · WP-33 · nhánh `feat/gd3-wp33-bao-cao-ton-kenh` · 02/01/2027.

## 1. Đã xong — việc + số đo

Baseline đầu phiên (`ac98ff89`): build 0 error 7 warning · unit 7306/7306 · hook test 49/49 · `kiem-link-tai-lieu.ps1` PASS · `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-33` exit 0.

| Lệnh (đo trong phiên) | Số đo |
|---|---|
| `dotnet test test/eCommerce.IntegrationTests` (cả bộ, tại `ac98ff89`) | 1493/1493, 0 skip, 42,4 phút ⇒ **đóng lát `10`** |
| `dotnet build eCommerce.slnx --no-incremental` (mã của `eb735709`) | 0 error, 7 warning (không thêm) |
| `dotnet test test/eCommerce.Tests --no-build` | 7320/7320 (+14) |
| `dotnet test test/eCommerce.IntegrationTests` (cả bộ, tại `eb735709`) | 1501/1501 (+8), 0 skip, 44 phút 14 giây |
| `tools/agents/negative-control.ps1`, `NC-469`…`NC-485` | 17/17 đỏ rồi xanh, không ca nào đỏ do lỗi biên dịch |
| `tools/kiem-openapi-drift.ps1` | exit 0, 150 → 151 path |
| `pnpm typecheck` · `pnpm lint` · `pnpm test` (`apps/admin-web`) | exit 0 · 0 error, 22 warning (`e2e/.run/**`) · 605/605 |
| `pwsh -File tools/kiem-tat-ca.ps1` (bản nhẹ) | **exit 1**, 28,4 phút: bước 1–13 xanh (integration 1501/1501), bước 14 đỏ (24/25 bất biến DB: 2 khách xoá mềm trên DB dev), bước 15 chưa chạy tới |

Không chạy: `pnpm build` (Windows không cho tạo symlink).

- Lát `11` (`D-767`, [`REP-003-arch`](../features/reporting/REP-003-arch.md) §9.1): cổng đọc tên kho ở Inventory, `GET inventory-turnover/warehouses`, tệp tồn kho có "Mã kho", "Tên kho". Commit `eb735709`. 0 migration, 0 quyền mới.
- Sửa kèm theo docreview vòng 14 #6: kỳ chưa tổng hợp mà có bộ lọc thì hai tệp xuất ghi đúng câu "chưa được tổng hợp".
- Tài liệu: [`rep-003`](../features/reporting/rep-003-bao-cao-ton-kho-hieu-suat-kenh.md) v0.34, `REP-003-arch` v0.33, [testplan](../tests/REP-003-testplan.md) §35, [docreview](../reviews/REP-003-docreview.md) vòng 14 `DOC-OK`.
- Lát `8c`: thiết kế xong ở `REP-003-arch` §5.7.4, §9.1 (ước +450/−180 dòng sản phẩm, khoảng 500 dòng test, hai commit). Không còn câu chờ DEC.

## 2. Chưa xong / cắt giữa

- `W33-2` còn **lát `8c`**. Không còn thì mới đóng được hàng.
- Đóng hàng còn cần cổng nhẹ exit 0, mà bước 14 đang đỏ vì câu chờ người #6.
- Không có tệp sửa dở, không tạo stash.

## 3. Migration đã áp

Không có. Không chạm DB dev.

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-768` | TẠM CHỐT (DEC) | Lát `8c` được đổi hoặc bỏ đúng danh sách ca đích danh; số ca unit và integration, tính riêng, không được giảm |
| `D-769` | TẠM CHỐT (DEC) | Dấu vân không lấy ngày ngoài khoảng (canh bằng danh sách kỳ đã chốt); giữ trường log `BalanceRescanned` |

Cả hai đã vào [hàng đợi xem lại](../agents/hang-doi-xem-lai.md). `check-agent-artifact.ps1 -Kind decision` đạt.

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Việc đã làm tiếp |
|---|---|---|---|
| 1 | `D-756`: giữ ngưỡng 30 s của chốt kỳ hay nới? | **Nới lên 120 s** và bỏ `8c`: thiết kế đã xong cho thấy `8c` sửa đường chốt tiền với hơn 600 dòng. Không trả lời thì 30 s vẫn hiệu lực và `8c` được làm | làm lát `11`, thiết kế `8c` |
| 2 | `REP-003-AQ13`: màn tuổi tồn không lọc phải dưới mấy giây? | **Mức riêng, ví dụ 5 s** | chặn release |
| 3 | `D-765`…`D-769` và các dòng tạm chốt còn lại nêu ở [handover N339](handover-n339.md) §5 #3 | **Chấp nhận** | đã code `D-765`…`D-767` |
| 4 | Ký các dòng chờ ký ở `rep-003` §15.4 (thêm #22) | **Ký** | chặn merge `main`, không chặn code trên nhánh |
| 5 | Lọc báo cáo tồn theo danh mục (`REP-003-Q35`) | **Hoãn** khỏi `WP-33` | đã làm không có bộ lọc |
| 6 | Cho xoá mềm hai khách thử `e2e_loy_*` trên DB dev? | **Cho xoá**, sau `pg_dump`. **Câu này giờ chặn đóng `W33-2`** (cổng nhẹ bước 14) | chưa đụng |
| 7 | Hook `guard-write-scope` chặn vai ghi `artifacts/<phiên>/` | **Sửa** (chỉ người sửa `.claude/**`) | `qa` dùng vùng `tools/probe-*.ps1`, ORCH xoá sau khi chạy |
| 8 | `D-712` còn ở hàng đợi dù `rep-001` v0.9 đã ký | **Đưa ra** | không chặn |
| 9 | `D-745` (7) cần máy đo giống production | Cấp **trước** release | đo trên máy dev |
| 10 | `pnpm build` cục bộ đỏ vì Windows không cho tạo symlink | **Bật Developer Mode** | không viết màn phiên này |

### Nợ

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | `REP-003-arch` v0.33 §5.7.4 (thiết kế `8c`) chưa qua `docrev`; v0.32 và `rep-003` v0.34 cũng chưa | `docrev` · trước khi `be` code `8c` |
| 2 | Chưa có `rev` cho code lát `10`, `11` | `rev` · `W33-4` |
| 3 | NFR-006 (xuất 12 tháng × 20 kênh dưới 60 s) chưa đo; chưa mở tệp xuất bằng Excel thật | `qa` · trước release |
| 4 | Không có đối chứng âm cho lọc tenant và xoá mềm của cổng tên kho (ABP áp, không có dòng để đột biến) | `rev` xem lại · `W33-4` |
| 5 | `D-767` ⑥ (iv): trang `report/turnover` không gọi `/api/app/warehouse` | `qa` · lát `F1` (`W33-3`) |
| 6 | Docreview vòng 14 còn P3 #8, #9, #10 | `arch`, `ba` · trước F2b |
| 7 | `TC53` đỏ khi chạy lọc nhóm `TC*`; `TC-35` vế `ACC-001`, `TC-11` chưa kiểm đủ | như [handover N340](handover-n340.md) §5 |
| 8 | Chưa chạy `DbMigrator` trên DB dev nên role `admin` chưa có quyền mới | `be` · trước khi thử `F1` |
| 9 | Job dọn muốn xoá thật phải mở việc riêng, đủ bốn điều kiện ở `D-765` | ngoài `WP-33` |
| 10 | Nợ còn lại của [handover N339](handover-n339.md) §5 và testplan §33.4 | như ở đó |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-33` → mở lại `WP-33` (`W33-2`).**

- Nếu người đã trả lời `D-756` là nới ngưỡng: bỏ `8c`, chỉ còn đưa cổng nhẹ về xanh (câu #6) rồi đóng hàng.
- Chưa trả lời: `docrev` §5.7.4 → `be` commit 1 (không đổi hành vi) → `be` commit 2 (đổi thứ tự chốt kỳ), `ba` sửa SRS §13 hàng log "Chốt kỳ xong" cùng commit → `qa`.
- Mốc số ca trước `8c` cho `D-768`: unit 7320, integration 1501 (tại `eb735709`).

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp33-bao-cao-ton-kenh`, đã đẩy lên `origin`. **Chưa** đưa vào `tich-hop/gd3-3`, không PR, không đụng `main`. SHA: `git log -1`.

## Hàng rào agent

| Vai | Lượt gọi | Ghi chú |
|---|---|---|
| `arch` | 5 | lát `11`; sửa theo docreview; trạng thái; thiết kế `8c`; áp `D-769` |
| `ba` | 2 | `rep-003` v0.33, v0.34 |
| `qa` | 2 | ca lát `11` và script đối chứng âm; testplan §35 |
| `decider` | 2 | `D-768`, `D-769` |
| `docrev` | 1 | vòng 14, `DOC-OK` |
| `be` | 1 | lát `11` |
| `fe` | 1 | sinh `api-client` |

Một cảnh báo ghi ngoài vùng: `be` ghi hai tệp `packages/api-client`. ORCH đã `git restore` và giao `fe` sinh lại. Hạn mức `/usage`: chưa đo.
