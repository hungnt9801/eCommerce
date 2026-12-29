# Handover N323 — chuỗi `gd3-3` / hàng `W33-n`, `W33-1` — nhận chữ ký người, mở đường cho `W33-2`

> Phiên `N323` · WP-33 · nhánh `feat/gd3-wp33-bao-cao-ton-kenh` · 29/12/2026.

## 1. Đã xong — việc + số đo

| Lệnh | Số đo |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | 0 error, 7 warning |
| `dotnet test test/eCommerce.Tests --no-build` | 6557/6557 |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | PASS |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-33` | exit 0 |
| `check-agent-artifact.ps1 -Kind docreview` (`REP-003`, `REP-003-arch`, `REP-001`) | exit 0 cả ba |
| `check-agent-artifact.ps1 -Kind decision` (`decisions.md`, 281 dòng) | đạt |

Build và test đo một lần đầu phiên; phiên này không đổi tệp `.cs`, FE hay CI nên không đo lại.

- Người (NTH) đã ký: [biên bản 29/12/2026](../bien-ban-duyet-gd3-3-wp33-2026-12-29.md), nội dung ở commit `04e17462`. `git diff 04e17462 HEAD` trên `docs/features`, `docs/reviews` rỗng trước khi nhận chữ ký.
- `decider` ghi ba dòng người chốt: `D-732`, `D-733`, `D-734`; dọn [hàng đợi xem lại](../agents/hang-doi-xem-lai.md) (`D-725`, `D-727` sang "Đã xử lý").
- `W33-n` và `W33-1` đã đánh dấu xong.

## 2. Chưa xong / cắt giữa

`WP-33` còn `W33-2` (chưa bắt đầu) đến `W33-5`. Không có tệp sửa dở, không tạo stash.

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

| Loại | Dòng | Nội dung |
|---|---|---|
| `ĐÃ CHỐT (người)` | `D-732` | ký `rep-003` v0.13, G2 `REP-003-arch` v0.4, `rep-001` v0.11; được code mọi lát `W33-2` |
| `ĐÃ CHỐT (người)` | `D-733` | ký tuổi tồn theo `D-725`, giữ API năm nhóm; làm lát 9c |
| `ĐÃ CHỐT (người)` | `D-734` | ghi `Order.WarehouseId` thuộc WP nối "đơn → vận đơn" của `D-702`, không làm trong `WP-33` |

`D-720`…`D-724`, `D-726`, `D-728`…`D-731` vẫn `TẠM CHỐT`, chờ duyệt lô M4 trước release.

## 5. Nợ / rủi ro

### Chờ người

| # | Câu | Khuyến nghị | Việc đã làm tiếp |
|---|---|---|---|
| 1 | `rep-001` v0.8 (mã `0021` khi cờ tắt, `D-705`) có nằm trong chữ ký v0.11 không? Biên bản ghi "gồm v0.9–v0.11", header tài liệu ghi v0.8 chưa ký | **Có**, ghi một dòng bổ sung vào biên bản 29/12 | không chặn `W33-2`; `D-705` vẫn ở hàng đợi |
| 2 | Số WP và thứ tự của WP nối "đơn → vận đơn" (`D-702`, nay gồm cả `D-734`)? | chưa có | `WP-33` không phụ thuộc; cờ `Reporting:DonHangTheoMocGiao` tắt ở production |

Các câu chờ người khác của [handover N320](handover-n320.md) §5 vẫn còn.

### Nợ

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | NFR-013: chốt kỳ ≤ 30 s chưa đo; ước lượng cũ đã 18 s riêng phần quét. Vượt thì lát 5 không đóng, gọi lại `decider` (`D-732`) | `be`, `qa` · lát 5 của `W33-2` |
| 2 | Chữ trạng thái trong tài liệu đã ký còn cũ: `rep-003` §15.4 "chờ người ký", Q23 `Open`; header `rep-001` "chưa ký" | `ba` · lần sửa tài liệu kế tiếp |
| 3 | P3 còn lại của docreview: SRS vòng 9 #5–#8, arch vòng 2 #5–#8 | `ba`, `arch` · `W33-2` |
| 4 | `W33-2` ước 14 lát BE cộng lát 9c; `WP-32` từng vượt ước lượng 1,4–3 lần | ORCH · khi chia lát |
| 5 | Chạy `tools/backfill-inventory.ps1` chỉ đọc trên DB thật, phải ra 0 lệch (`D-721`) | `ops` · trước release |
| 6 | Chưa đo: tốc độ ghi 50.000 dòng/ngày; hành vi khi Redis lỗi lúc xin khoá | `qa` · `W33-4` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `WP-33` → mở lại `WP-33` (`W33-2`).**

- `W33-2` bắt đầu từ lát `1a` rồi `1b` trong [`REP-003-arch`](../features/reporting/REP-003-arch.md) §9.1.
- Lát `1b` có migration đầu tiên: `pg_dump` trước khi áp.

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp33-bao-cao-ton-kenh`, đẩy lên `origin`. **Chưa** đưa vào `tich-hop/gd3-3`, không PR, không đụng `main`. SHA: `git log -1`.

## Hàng rào agent

`decider` 1 lượt (`D-732`…`D-734`). Không có cảnh báo hàng rào mới. Hạn mức `/usage`: chưa đo.
