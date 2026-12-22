# Handover N284 — chuỗi `gd3-3` / hàng `W28-1` — CHẶN: probe cổng tài liệu `Code` của WP-28 đỏ, cần người áp 3 chỗ sửa ghi chép

> Phiên `N284` · chuỗi `gd3-3` · hàng `W28-1` (loại `code`, F0–F2b) · nhánh `feat/gd3-wp28-cod` (cắt từ `origin/tich-hop/gd3-3` = `15434a72`) · ngày 22/12/2026.
> Thuần tài liệu: 0 `.cs`, 0 migration, 0 sửa `.github/**`. Chưa làm bước nào của `W28-1` (BA/DOCREV chưa chạy).

## 1. Đã xong — việc + số đo

Build và test .NET **bỏ qua có lý do**: phiên không đổi `.cs`.

| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-28` | **1** | `SHP-003: ket luan = 'Chua'`; ô "Cổng tài liệu" của WP-28 trong `07` chứa chữ "chưa" |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | 49/49 pass |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 0 tham chiếu chết (đầu phiên) |
| `npm --prefix tools run check:mermaid` | 0 | 215 khối, 0 lỗi |
| `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-3 check` | 0 | bảng khớp registry (đầu và cuối phiên) |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` | 0 | DẠT (231 dòng) |

Việc đã làm: tạo nhánh WP, `PH start` (N284), chạy probe, gọi `decider` một lần (ghi `D-622`), `PH blocked`.

## 2. Chưa xong / cắt giữa

`W28-1` chưa bắt đầu F0–F2b. Việc dở: **người** áp ba chỗ sửa ghi chép dưới đây (hoặc mở vùng ghi), rồi chạy lại hàng.

Nguyên nhân probe đỏ: chế độ `Code` chỉ đọc `docs/bien-ban-tam-duyet-gd3-*.md` (cột "Kết luận DEC" phải bắt đầu `Tạm duyệt`) và nguồn người ở GĐ1; nó **không** đọc `docs/bien-ban-duyet-gd3-*.md`. Chữ ký "Đã duyệt" của NTH cho `SHP-003` (biên bản `gd3-3` 22/12/2026, dòng 10) vì vậy chưa tới được cổng `Code`. `N283` bỏ sót bước đồng bộ này.

`decider` trả `TAM_CHOT` `D-622`: được phản ánh chữ ký người vào hai tệp, theo khuôn `D-489` (LOY-001), ghi **yếu hơn** sự thật ("Tạm duyệt", không ghi "Đã duyệt", không thêm cột `Người ký`). Nhưng vùng ghi của `decider` (`.claude/scopes.json`) không gồm hai tệp đó nên hook chặn. Tôi (ORCH) **không** ghi thay: biên bản tạm duyệt là đầu vào của chính cổng đang chặn và `SHP-003` là mã đỏ cứng; để người quyết.

Ba chỗ cần áp (văn bản đầy đủ nằm ở báo cáo của `decider`, tóm tắt ở đây):

| # | Tệp | Sửa |
|---|---|---|
| (a) | `docs/bien-ban-tam-duyet-gd3-a-2026-11-22.md` dòng #6 `SHP-003` | cột "Kết luận DEC" mở đầu `**Tạm duyệt có điều kiện — ghi theo chữ ký NGƯỜI, KHÔNG phải quyết định của DEC**`, dẫn biên bản `gd3-3` :10, `D-596`…`D-608`, `D-622`; điều kiện còn giữ: BA sửa guard §3.2 #1 + `BR-007` + `TC-43` trước `W28-2` (`D-599`), K6 hỏi decider (`D-601`), M4 + Q1–Q4/Q9 trước release |
| (b) | cùng tệp, mục Tóm tắt | tạm duyệt 5/9 → 6/9; chưa 4/9 → 3/9; "0/9 có chữ ký người" → "2/9 (SHP-003, SAL-006)"; thêm đường lùi dòng #6 |
| (c) | `docs/nhanh/07-ke-hoach-trien-khai.md` dòng WP-28 (~758), ô "Cổng tài liệu" | viết lại, **không còn chuỗi "chưa"** (probe so không phân biệt hoa thường: cả "chưa đo", "chưa xác minh") |

Sau khi áp: `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-28` phải exit 0, rồi `kiem-link-tai-lieu.ps1`, rồi `PH` đặt lại hàng (`W28-1` đang `bi-chan`; mở lại bằng lệnh `release`/`start` của `phien.ps1` do người chọn) và chạy `/chay-phien-code chuoi=gd3-3`.

## 3. Migration đã áp

Không có (0 migration, không `pg_dump`).

## 4. Quyết định mới

| D-xx | Trạng thái | Nội dung |
|---|---|---|
| `D-622` | `TẠM CHỐT (DEC)`, `reviewBefore = release` | đồng bộ ghi chép theo chữ ký người cho dòng #6 + ô WP-28 của `07`; không sửa probe, không nới cổng; nợ QA: chế độ `Code` của probe không đọc biên bản người `gd3` |

Không có quyết định của người trong phiên này. Dòng `D-622` đã nằm trong `decisions.md` nhưng **phần thực thi chưa áp** (xem §2).

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | Áp ba chỗ sửa §2 (hoặc cho `decider` thêm vùng ghi hai tệp đó trong `.claude/scopes.json`) | người · trước khi chạy lại `W28-1` |
| 2 | Lỗi cùng loại sẽ lặp ở WP-30/32/33/34 (`SAL-006`, `REP-002`, `REP-003`, `ACC-001`): mã đã ký nhưng dòng tạm duyệt còn "Chưa". Cách bền: sửa probe cho chế độ `Code` đọc biên bản người `gd3` (nợ QA trong `D-622`; `tools/probe-*` ngoài vùng của `ops`) | người chọn: sửa probe (QA) hay đồng bộ từng WP |
| 3 | `D-601` (K6 = (c)): hỏi lại `decider` ở `W28-1` nếu hệ thống tự đếm số người giữ quyền duyệt | `W28-1` |
| 4 | Điều kiện trước release: kế toán duyệt lô M4 `D-562`…`D-590`; Q1–Q4, Q9 của `SHP-003` chờ nhà cung cấp | người + kế toán |

**Chờ người (gom một lần):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Có đồng ý phản ánh chữ ký người vào dòng #6 biên bản tạm duyệt + ô `07` WP-28 theo `D-622` không, và ai áp? | **Có** — người tự áp ba chỗ §2 (một commit tài liệu), vì `SHP-003` đã được ký thật | `decider` ghi `D-622`; `W28-1` ở `bi-chan` | dán sau `/chay-phien-code chuoi=gd3-3` ở phiên kế: "đã áp (a)(b)(c), commit <sha>" |
| 2 | Sửa `probe-cong-tai-lieu.ps1` để cổng `Code` đọc biên bản người `gd3` (tránh lặp ở 4 WP sau)? | **Có**, giao `qa`, một PR nhỏ có ca thử | Không (ngoài vùng) | dán quyết định ở phiên kế |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W28-1` (bị chặn, chưa làm F0–F2b) → mở lại `W28-1` sau khi người áp §2.**

- Người áp (a)(b)(c) hoặc trả lời "làm theo khuyến nghị" kèm ai áp; chạy probe `-CheDo Code -WP WP-28` → exit 0.
- Mở lại hàng (`W28-1` đang `bi-chan`), rồi BA sửa guard §3.2 #1 + `BR-007` + `TC-43` (`D-599`) → DOCREV → hỏi decider K6 (`D-601`).
- `PH next` hiện exit 3 (chỉ còn hàng chờ người/bị chặn: `W28-1`, `W32-n`, `G3-n`); các hàng WP-30/32/33/34 phụ thuộc `W28-1` hoặc `T-n` nên chưa chạy.

Khối câu mở phiên (đúng một):

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

Nhánh `feat/gd3-wp28-cod`; mã cuối: xem `git log -1` (commit đóng `N284`). Đẩy lên `origin/feat/gd3-wp28-cod`; **không** fast-forward vào `tich-hop/gd3-3` (hàng chưa xong), không PR, không `main`, không sửa `.github/**`.

## Hàng rào agent

| Vai | Lượt gọi | Ghi chú |
|---|---|---|
| `decider` | 1 | ghi `D-622` (`check-agent-artifact` DẠT); hook chặn ghi 2 tệp ngoài vùng — đúng thiết kế, không lọt |
| `ba` · `docrev` · `arch` · `be` · `fe` · `qa` · `rev` · `ops` | 0 | chưa tới bước |

Cảnh báo ghi ngoài vùng: 0 lọt. Hạn mức `/usage`: chưa đo.
