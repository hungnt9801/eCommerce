# Handover N210 — WP-53 / hàng `W53-5` (chuỗi `gd3-2`)

> Phiên `N210` · chuỗi `gd3-2` · WP-53 · hàng `W53-5` (`loai=dong-wp`, bước `F6-G6`) · nhánh `feat/gd3-wp53-doi-mat-khau` ·
> đỉnh trước phiên `38fb571` · ngày 11/12/2026. Bản này ghi **trước khi push** theo `D-448` ①(3); phần đóng phiên bổ sung sau lượt CI.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline | build **0 error**, 9 warning · unit **2719/2719** · link PASS · hook **49/49** | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `kiem-link-tai-lieu.ps1` · `node --test .claude/hooks/test/hooks.test.mjs` |
| `ops` — sửa phép đo `S8-P10`/`S8-P14` (`D-448` ①(2)) | một tệp `tools/kiem-e2e.ps1`: hằng 7 s dùng chung, chờ theo đồng hồ, in thời gian thật, chẩn đoán chỉ thông tin | commit `2522f77` |
| Một lượt e2e máy dev (`D-448` ①(3)(ii)) | **167/167**, exit 0; `S8-P10` 0,9 s, `S8-P14` 0,9 s | `pwsh -File tools/kiem-e2e.ps1` |
| Negative control (`D-448` ①(3)(iii)) | `NC-054940`: đột biến `'2'` → `'9'` **đỏ** exit 1 (166/167, `S8-P10` `PaymentStatus = 2 sau 7,3 s (han 7 s)`, có dòng `[S8-P10-CHAN-DOAN]`) → khôi phục **xanh** exit 0 (167/167, `S8-P10` **3,8 s**, `S8-P14` 2,8 s) | `tools/agents/negative-control.ps1`; log `artifacts/negative-control/20261211-054622-*.log` |

**Vì sao không phải nới (`D-448` ①(3)(i)):**

- Đường cầu nối: outbox + inbox bật tại `eCommerceEntityFrameworkCoreModule.cs:90-91`, nhịp `AbpEventBusBoxes:PeriodSeconds` mặc định 2 s
  (`:100-101`) → `OrderPaymentStatusHandler.cs:47-50`.
- `PeriodSeconds` không bị đè trong cấu hình chạy CI (chỉ ba probe outbox tự đặt, mỗi probe chạy trong tiến trình `pwsh` con).
- Hạn 7 s = `NFR-XC-002-001` (≤ 2 s) + `NFR-XC-002-013` (< 5 s). Điều kiện `-eq '2'`/`'5'` giữ nguyên.
- Lượt xanh sau khôi phục đo `S8-P10` = **3,8 s**: quá hạn cũ ~3 s trên chính máy dev.
