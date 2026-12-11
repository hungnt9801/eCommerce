# Handover N210 — WP-53 / hàng `W53-5` (chuỗi `gd3-2`) — DỞ DANG: G6 chưa đạt (CI Linux đỏ đúng ảnh `#20 report/inventory`)

> Phiên `N210` · chuỗi `gd3-2` · WP-53 · hàng `W53-5` (`loai=dong-wp`, bước `F6-G6`) · nhánh `feat/gd3-wp53-doi-mat-khau` ·
> đỉnh trước phiên `38fb571` · ngày 11/12/2026. **1** tệp công cụ đổi (`tools/kiem-e2e.ps1`), 0 mã sản phẩm · **0** migration ·
> **chưa** fast-forward `tich-hop/gd3-2`.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline | build **0 error**, 9 warning · unit **2719/2719** · link PASS · hook **49/49** | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `kiem-link-tai-lieu.ps1` · `node --test .claude/hooks/test/hooks.test.mjs` |
| `ops` — sửa phép đo `S8-P10`/`S8-P14` (`D-448` ①(2)) | hằng 7 s dùng chung, chờ theo đồng hồ, in thời gian thật, chẩn đoán chỉ thông tin | commit `2522f77` |
| Một lượt e2e máy dev (`D-448` ①(3)(ii)) | **167/167**, exit 0; `S8-P10` 0,9 s, `S8-P14` 0,9 s | `pwsh -File tools/kiem-e2e.ps1` |
| Negative control (`D-448` ①(3)(iii)) | `NC-054940`: `'2'` → `'9'` **đỏ** exit 1 (166/167, `S8-P10` 7,3 s, có dòng `[S8-P10-CHAN-DOAN]`) → khôi phục **xanh** exit 0 (167/167, `S8-P10` **3,8 s**) | `tools/agents/negative-control.ps1`; log `artifacts/negative-control/20261211-054622-*.log` |
| G6 trên CI Linux (`D-447` ①(2), dispatch **một** lần) | run **`48666447484`** (head **`d8ee717`**, attempt 1): `openapi-drift` ✅ · `e2e-playwright` ✅ · `cong-15-buoc` ❌ ở **bước 27** so ảnh: 91 đạt, **1 đỏ** `#20 report/inventory` (1357 px, retry cùng số) | `artifacts/agents/n210-ci/` |

Số đo **tham khảo cho đúng head `d8ee717`** (không phải G6, không mượn sang head sau — `D-449`): bước 1–26 xanh; `S8-P10` **3,6 s**,
`S8-P14` 1,7 s; E2E HTML 167/167; hiệu năng DataTable 2/2 story; `TC-23` `luot-1` 1 passed + `luot-2` 1 passed; 8 luồng.

**Vì sao sửa `S8-P10` không phải nới (`D-448` ①(3)(i)):**

- Đường cầu nối: outbox + inbox bật tại `eCommerceEntityFrameworkCoreModule.cs:90-91`, nhịp `AbpEventBusBoxes:PeriodSeconds` mặc định 2 s
  (`:100-101`) → `OrderPaymentStatusHandler.cs:47-50`.
- `PeriodSeconds` không bị đè trong cấu hình chạy CI (chỉ ba probe outbox tự đặt, mỗi probe trong tiến trình `pwsh` con).
- Hạn 7 s = `NFR-XC-002-001` (≤ 2 s) + `NFR-XC-002-013` (< 5 s). Điều kiện `-eq '2'`/`'5'` giữ nguyên.
- `S8-P10` đo 3,8 s (máy dev) và 3,6 s (CI): quá hạn cũ ~3 s ⇒ nguyên nhân đỏ ở `N209` là trễ hai nhịp, không phải mất sự kiện.

## 2. Chưa xong / cắt giữa

- `W53-5` còn: xử lý ảnh `#20` (`D-449`) → một lượt CI trọn xanh → FF `tich-hop/gd3-2` → `07` §13 dòng "xong".
- Sau bước 27 nếu còn bước nào thì **chưa chạy** trên Linux ở head này.
- `docs/ops/WEB-001-deploy.md` chưa cập nhật số đo `N210` (§5.2 còn lệch `D-447` ①(4)). Chủ `ops` (`N211`).
- Không có stash, không có phần đỏ chưa commit.

## 3. Migration đã áp

**Không có.**

## 4. Quyết định mới

- `D-449` — **TẠM CHỐT (DEC)**, có dòng trong `docs/agents/hang-doi-xem-lai.md`: run `48666447484` ghi đỏ; không dispatch lại; `N211`
  tái hiện `#20` trong container chuẩn → mask hẹp đúng node đã chứng minh + sinh lại đúng 1 PNG → một dispatch mới.
  `check-agent-artifact.ps1 -Kind decision -Id D-449` đạt.
- **0** `D-xx` người chốt.

## 5. Nợ / rủi ro

1. **Ảnh `#20` đỏ** — chủ `ops` + `qa` (`N211`). Nguyên nhân **chưa chứng minh** (CI không tải ảnh diff). Nghi vấn số 1: ảnh tồn chụp
   một lần mỗi ngày VN, đua với probe giữ chỗ ⇒ dòng "… đang tạm giữ trong tổng số trên." đổi số. Giả thuyết ngày UTC/VN: mã không ủng hộ.
   Diff FE của WP-53 không chạm trang này.
2. `tools/test-cong-kiem.ps1` trên máy dev: 74/76 (`kiem-ngan-sach-bundle` B2, `nen-tang` Y1) — do `ops` đo, **chưa** chạy lại trên
   worktree sạch; bước tương ứng trên CI xanh ở head `d8ee717`. Chủ `ops`.
3. `XC-002`: dòng 93 và bảng §14 (dòng 962) tả mốc cuối của `NFR-XC-002-001` khác nhau (relay phát / handler chạy). Chủ `ba`, không chặn.
4. Nợ từ `N209` §5 còn nguyên: mục 3 (`main` có lượt đỏ không do WP-53), mục 4, mục 5 (chưa có máy chặn hai vế fast-forward của `D-447` ①(5)).

**Chờ người** (không chặn):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Cho thêm bước `actions/upload-artifact` cho `apps/admin-web/e2e/visual/.run/test-results` khi CI đỏ? (sửa `ci.yml` là việc người) | **Có** — lần sau có ảnh diff, không phải tái hiện bằng container | `N211` tái hiện bằng container theo `D-449` | tự sửa `ci.yml` trên `main`, hoặc trả lời sau `/chay-phien-code chuoi=gd3-2` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-53 → mở lại `W53-5`.**

- `ops`: tái hiện `#20` trong container chuẩn (`docs/ops/UI-52-deploy.md` §5.1, DB thử vứt đi): xanh với DB như ảnh chuẩn, **phải đỏ** khi
  ảnh tồn hôm nay có `Reserved > 0`; lưu diff vào `artifacts/agents/n211-ve/`. Không khớp (`D-449`) ⇒ gọi lại `decider`, không mask.
- `qa`: mask hẹp node đã chứng minh + `toHaveCount(1)` chỉ ở khối `#20` của `01-tinh.spec.ts`; `ops` sinh lại đúng 1 PNG, 2 lượt sạch.
- ORCH: commit, push, dispatch **đúng một** lần (`D-447` ①(2)–(5)).

```text
Trạng thái phiên: DỞ DANG WP-53 → mở lại W53-5.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- Nhánh `feat/gd3-wp53-doi-mat-khau`; head đã đo CI `d8ee717`; commit đóng phiên nằm trên đó (chỉ `docs/**`, `agents/state/**`). Đã push.
- **Không** mở PR, **không** FF `tich-hop/gd3-2`.

**Hàng rào agent**

| Vai | Lượt | Ghi chú |
|---|---:|---|
| `ops` | 1 | sửa phép đo; hook cảnh báo thiếu khối JSON cuối (báo cáo trả qua kênh hand-back có khối JSON) |
| `decider` | 1 | `D-449` |

Ghi ngoài vùng: **0**. Hạn mức: chưa đo.
