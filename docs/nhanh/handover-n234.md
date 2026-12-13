# Handover N234 — WP-20 / hàng `W20-1` (chuỗi `gd3-2`) — XONG: `SHP-001-arch.md` + SRS-delta S1…S17 đạt `DOC-OK`

> Phiên `N234` · chuỗi `gd3-2` · WP-20 · hàng `W20-1` (`loai=code`, bước F0–F2b, vai ORCH · arch · ba · docrev · decider) · nhánh `feat/gd3-wp20-ghn` (cơ sở `c41d611d`, tổ tiên là `origin/tich-hop/gd3-2`) · ngày 13/12/2026.
> Phiên thuần tài liệu: 0 tệp `.cs`, 0 migration ⇒ build/test **bỏ qua có lý do** "chưa có code ShippingHub".

## 1. Đã xong — việc + số đo

| Lệnh (ORCH tự chạy lại, không qua pipe) | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-2 check` | 0 | bảng khớp registry (đầu phiên) |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-20` | 0 | XANH — mọi mã WP-20 `Tạm duyệt` (đầu + cuối phiên) |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | 49/49 pass |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 0 tham chiếu chết |
| `npm --prefix tools run check:mermaid` | 0 | 215 khối · 0 lỗi |
| `check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/SHP-001-arch-docreview.md` | 0 | `DOC-OK` · P1=0 · P2=0 (vòng 3) |
| `check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/SHP-001-srs-delta-docreview.md` | 0 | `DOC-OK` · P1=0 · P2=0 (vòng 2; 3 P2 vòng 1 đã đóng) |
| `check-feature-doc.ps1 -WP14` `shp-001` / `shp-002` / `addr-002` | 0 / 0 / 0 | `KET QUA: DAT` (shp-001: 16/16 mục, 27/27 BR, 69 TC) |

Việc làm:
- **`ARCH` vòng 3 (hẹp)**: đóng **#25 P2** (`ShipmentFailureMapper` nhánh `AlreadyExisted`: đủ mã + phí + tiền tệ ⇒ attempt `DuplicateIgnored` + `Created`; thiếu bất kỳ ⇒ nhánh S11 `TransientFailure` + `0103` + `SubmitFailed`, **không** `Created` thiếu phí), #26, #27; thêm **S17**. 0 đổi schema/CHECK.
- **`BA`** áp **S1…S17** + cổng **G1–G4, G6** vào `shp-001` (v0.5.7 → v0.5.8; thêm TC-68/69 ⇒ 69 TC), `shp-002` (v0.3 → v0.4), `addr-002` (→ v0.8, TC-30/31), `sal-002` (→ v0.3, TC-30). Sau DOCREV sửa thêm 3 P2 đếm/câu chữ (addr-002 31 TC, sal-002 30 TC, shp-002 huỷ ⇒ `ShipmentCancelledEto`) + 1 P3.
- **`DECIDER`** (`TIEN_LE`, **không** thêm `D-xx`): câu `SHP-001-Q-N234-1` — `NULLS NOT DISTINCT` theo khuôn Loyalty (annotation `"Npgsql:NullsDistinct" = false`, migration do EF sinh, không `migrationBuilder.Sql`) thay vì SQL thô của Address; căn cứ `CLAUDE.md` §7, `D-495`/`D-503`. BA đã sửa `shp-001` §5.2 ghi chú cuối.
- **`DOCREV`** vòng 3 arch `DOC-OK` + báo cáo mới SRS-delta `DOC-OK`. Cổng G5 (`D-516`, `D-141` (1), `D-513` (1)) đạt ⇒ tạm duyệt `D-513` giữ hiệu lực cho `shp-001` v0.5.8.

## 2. Chưa xong / cắt giữa

Hàng `W20-1` **xong** (DoD: DOCREV `DOC-OK` + `check-agent-artifact` exit 0 + link PASS). Không có stash. `docs/ops/UI-52-deploy.md.n218-khong-dung` là untracked có từ trước — không đụng.

## 3. Migration đã áp

Không có (phiên thuần tài liệu; DDL chỉ chạy thử trong `BEGIN…ROLLBACK` của `docrev`, không `pg_dump` vì không áp).

## 4. Quyết định mới

Không có dòng `D-xx` mới. `SHP-001-Q-N234-1` = `TIEN_LE` (khuôn Loyalty, `D-495`/`D-503`, `CLAUDE.md` §7). `D-511` vẫn **ĐỀ XUẤT — chờ người** (mục 5).

## 5. Nợ / rủi ro

1. **Rủi ro chưa đo (chủ `be`, `W20-2c`)**: Loyalty từng phải dùng SQL thô cho `NULLS NOT DISTINCT` trên **2 unique index có bộ lọc** (`LoyaltyDbContextModelCreatingExtensions.cs:11-13,138`); `ShpShipments`/`ShpShipmentCreateAttempts` cũng có 2 index partial. Sau `migrations add` **đọc lại migration** + test `pg_index.indnullsnotdistinct` đủ 8 index (`PostgreSqlSchemaTests.cs:244`: 127 → 135). Nếu EF không sinh cho 2 index partial ⇒ `decider` quyết ngoại lệ SQL thô, **không** tự viết tay.
2. **S15 phần `sal-003`** (nợ "đường bắt kịp" cho consumer, `D-515` (2)(iii)): mới ghi ở `shp-001` §7.1; tệp `sal-003` ngoài danh sách phiên này — chủ `ba` khi tới WP của `sal-003`.
3. **P3 còn mở**: arch #28 (header dòng 6 còn "SRS v0.5.7", §9.1 chưa ghi "đã áp"); SRS-delta P3 (`shp-001` cột `Result` vế "`None`/`AlreadyExisted` ⇒ `DuplicateIgnored`" còn có thể hiểu là chỉ khi `FailureKind = None`; TC-06 dùng `Success = false`). Không chặn.
4. **Nợ cũ không do phiên này**: `sal-002` thiếu mục "Đối chiếu mô hình Nhanh" + 5 BR chưa có test (`check-feature-doc` không `-WP14` exit 1 trước và sau).
5. **R6**: job thử lại cùng `ClientOrderCode` kể cả khi attempt trước đã có mã; GHN chống trùng (Q3) chưa xác minh ⇒ cần `D-xx` riêng trước release.
6. **Chặn release**: `IOrderShippingDirectory.Delivery = null` (đến `SAL-002`) ⇒ mọi đơn thật ném `0107`; sandbox GHN/OTP do người; API production cấm. Chưa đo: gói retry trong `Directory.Packages.props`, TTL khoá ABP 10.7 (`be` đo ở `W20-2f`).
7. Cảnh báo "thiếu khối JSON cuối" của `ba`/`docrev` trong `canh-bao.jsonl` do kênh hand-back (các báo cáo đều có khối JSON); `ngoaiVung` = 0.

**Chờ người (gom một lần):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | `SHP-001-Q21`/`D-511` (còn từ N232): nới `D-109` (4) — job không nhặt `SubmitFailed` khi **mọi** attempt `Rejected`? | **(a′)** | Code theo (b); ba vị từ ở một chỗ `ShipmentAttempts.cs` | Dán sau `/chay-phien-code chuoi=gd3-2`: "D-511: duyệt (a′)" hoặc "D-511: giữ (b)" — hỏi **trước `W20-5`** |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W20-1` → mở `W20-2` (`be`, F3 BE).**

- Lát làm được ngay: `W20-2a` (cửa mã `ICarrierAddressCodeDirectory`), `W20-2b` (`IOrderShippingDirectory`, `D-514`), `W20-2d` (hàm thuần Domain + `ShipmentFailureMapper` có ca `AlreadyExisted`). `W20-2c` (migration, một chủ): G1–G6 đã đạt — **`pg_dump` trước khi áp** + đọc lại migration (mục 5.1). Mỗi lát ≤ ~600 dòng, commit + push nhánh WP sau mỗi lát xanh.
- Điều kiện vào: `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-20` exit 0 (đang xanh).

```text
Trạng thái phiên: XONG W20-1 → mở W20-2.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp20-ghn` · cơ sở `c41d611d` · tệp của phiên: `docs/features/shipping/SHP-001-arch.md`, `shp-001-…`, `shp-002-…`, `docs/features/address/addr-002-…`, `docs/features/sales/sal-002-…`, `docs/reviews/SHP-001-arch-docreview.md`, `docs/reviews/SHP-001-srs-delta-docreview.md` (mới), `docs/nhanh/handover-n234.md`, `docs/nhanh/07-ke-hoach-trien-khai.md`, `docs/agents/bang-phien-gd3-2.md`, `agents/state/phien-gd3-2.json` — commit đóng phiên: nguồn sự thật `git log -1`.
- Push nhánh WP `origin/feat/gd3-wp20-ghn`. **Không** đẩy `tich-hop/gd3-2` (chỉ ở hàng `dong-wp`), **không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi | Ghi chú |
|---|---|---|
| `arch` | 1 (vòng 3 hẹp) | 20 lượt công cụ, không chạm trần |
| `ba` | 3 (áp S1…S17 · quyết định NND · sửa P2 vòng 1) | lượt đầu 146 lượt công cụ — chạm gần trần, vẫn xong |
| `decider` | 1 | `TIEN_LE`, không ghi `decisions.md` |
| `docrev` | 2 (vòng 3 + kiểm lại) | ghi hai báo cáo lần lượt, không chạm trần |

`artifacts/agents/canh-bao.jsonl`: 2 cảnh báo "thiếu khối JSON cuối" (kênh hand-back, báo cáo có đủ khối); `ngoaiVung` = 0. Hạn mức `/usage`: chưa đo.
