# Handover N233 — WP-20 / hàng `W20-1` (chuỗi `gd3-2`) — `SHP-001-arch.md` dựng xong, DOCREV vòng 2 còn 1 P2 ⇒ **DỞ DANG** (`dodang`)

> Phiên `N233` · chuỗi `gd3-2` · WP-20 · hàng `W20-1` (`loai=code`, bước F0–F2b, vai ORCH · arch · docrev · decider) · nhánh `feat/gd3-wp20-ghn` (đã ở đỉnh `8fe3c012`, tổ tiên là `origin/tich-hop/gd3-2`) · ngày 13/12/2026.
> Phiên thuần tài liệu: 0 tệp `.cs`, 0 migration ⇒ build/test **bỏ qua có lý do** "chưa có code ShippingHub". Chưa commit/push lúc viết (xem mục 7).

## 1. Đã xong — việc + số đo

| Lệnh (ORCH tự chạy lại) | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-2 check` | 0 | bảng khớp registry |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-20` (điều kiện vào) | 0 | XANH — mọi mã của WP-20 `Tạm duyệt` |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | 49/49 pass |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 0 tham chiếu chết |
| `npm --prefix tools run check:mermaid` | 0 | 215 khối · 0 lỗi |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/SHP-001-arch-docreview.md` | 0 | `DOC-CHANGES` · P1=0 · P2=1 · P3=2 còn mở (vòng 2) |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` | 0 | 185 dòng kiểm — `D-514`…`D-517` đạt |

Việc làm:
- **`ARCH`** viết `docs/features/shipping/SHP-001-arch.md` (~485 dòng, 0 `TODO`): module `ShippingHub` 5 project (thêm `Domain.Shared`), controller tường minh ở `src/eCommerce.HttpApi`, 5 bảng `Shp*` + 8 unique `NULLS NOT DISTINCT` (tên ≤ 63 ký tự) + CHECK có tên, 17 tệp ngoài `modules/ShippingHub`, ba vị từ `D-511` ở **một** tệp `ShipmentAttempts.cs`, đường lùi, 8 lát `W20-2a…2h` (≤ ~600 dòng/lát), cổng G1–G6 trước `migrations add`. `D-232` **không áp** cho ShippingHub (cửa mã `D-110` là interface riêng `ICarrierAddressCodeDirectory`).
- **`DOCREV` vòng 1**: `DOC-CHANGES` 2 P1 · 7 P2 · 15 P3 (P1 #1 thiếu `[UnitOfWork(isTransactional:false)]` trên controller; P1 #2 tự mâu thuẫn "không NÉM sau `Submitting`"). **`ARCH` vòng 2** sửa đủ 24/24 + một lượt hẹp áp `D-517`. **`DOCREV` vòng 2**: 24/24 đã sửa thật; 19 ca DDL chạy trên PG 17.12 (`BEGIN…ROLLBACK`) đúng thiết kế; **còn 1 P2 mới #25 + 2 P3 (#26, #27)**.
- **`DECIDER`** chốt AQ1–AQ8 (mục 4).

## 2. Chưa xong / cắt giữa

**`W20-1` chưa đạt DoD** (DOCREV `DOC-OK`): còn **#25 P2** — `ShipmentFailureMapper` thiếu nhánh `AlreadyExisted = true`; TC-06/A1 đòi `Status = Created` + attempt `DuplicateIgnored`, mà CHECK mới `CK_ShpShipments_PhiKhiCoTrangThaiHang` bắt `Created` phải có phí (đo PG: phí `NULL` ⇒ `23514`) ⇒ job thử lại gặp "đã tồn tại" không kèm phí ⇒ UoW #3 rollback ⇒ kẹt `Submitting`. Cần: nhánh `AlreadyExisted` (có mã + phí ⇒ `Created` + attempt `DuplicateIgnored` lưu mã; thiếu mã/phí ⇒ nhánh S11, **không bao giờ** `Created` khi thiếu phí), SRS-delta **S17** (A1 :969 / TC-06), ca unit. Kèm P3 #26 (header dòng 4 thiếu `D-517`), #27 (§10 dòng 482 "không còn chỗ NÉM sau `Submitting`" quá tuyệt đối — §5.1 bước 7 vẫn ném `0105`/`0103` sau commit).

Lý do dừng: `arch` đã dùng hết **trần 2 vòng** (vòng 3 hẹp áp `D-517` là quyết định mới, không phải lặp lỗi cũ; ORCH ghi nhận để rev biết). Phiên sau mở vòng `arch` mới có kèm quyết định về #25 (nếu cần chọn nhánh thiếu phí ⇒ `decider` trước).

Cây làm việc: các tệp mới/đổi nằm ở mục 7; không có stash; `docs/ops/UI-52-deploy.md.n218-khong-dung` là untracked có từ trước phiên — không đụng.

## 3. Migration đã áp

Không có (phiên thuần tài liệu; DDL chỉ chạy thử trong `BEGIN…ROLLBACK`, không `pg_dump` vì không áp).

## 4. Quyết định mới

| D-xx | Trạng thái | Nội dung |
|---|---|---|
| `D-514` | TẠM CHỐT (DEC, uỷ quyền) | `AQ1`: dựng ngay `IOrderShippingDirectory` ở `Sales.Application.Contracts` (lát `W20-2b`, namespace `eCommerce.Sales`); `Delivery = null` ⇒ ShippingHub NÉM `0107` tới khi `SAL-002` có snapshot; ghi việc `Sales.Domain` bắc cầu vào B2, test kiến trúc theo kiểu dùng. Chặn release. |
| `D-515` | TẠM CHỐT (DEC, uỷ quyền) | `AQ3/AQ4/AQ7`: ngoại lệ `ShippingHub.Application → Messaging.Domain` (chỉ namespace `Idempotency`); 3 ETO `Shipment*` là **thông báo** (không coverage probe; nợ đường bắt kịp cho `SAL-003`); thêm project `ShippingHub.Domain.Shared`. |
| `D-516` | TẠM CHỐT (DEC, uỷ quyền) | `AQ5/AQ6`: cổng G1–G5 trước `migrations add` (F2/F7/F8/F11 của `shp-002` **đã đạt**); `StatusSource` giữ `NOT NULL`, thêm `Command = 4` (DEC **không** theo khuyến nghị nullable của ARCH — đã đo CHECK BR-004 lọt `NULL`); `ShippingFee` nullable + CHECK fail-closed, cấm mặc định 0. |
| `D-517` | TẠM CHỐT (DEC, uỷ quyền) | `AQ8` phương án **(c)**: ca "Success có mã, thiếu phí" ghi mã vào cột mới `ShpShipmentCreateAttempts.ProviderTrackingCode varchar(64) NULL` (+ CHECK attempt `Created` ⇒ có mã), **không** ghi `ShpShipments.ProviderTrackingCode`; thêm G6 + SRS-delta S16. |
| `AQ2` | TIỀN LỆ `D-110`/`D-232` | Không dòng mới: cửa mã `ICarrierAddressCodeDirectory` ở `W20-2a`. |

`D-511` vẫn **ĐỀ XUẤT — chờ người** (xem mục 5).

## 5. Nợ / rủi ro

1. **#25 P2 + #26/#27 P3** của `SHP-001-arch-docreview.md` (mục 2) — chủ: `arch` (+ `ba` cho S17).
2. **SRS-delta S1…S17 chưa ghi vào `shp-001`/`shp-002`/`addr-002`/`sal-002`** (liệt kê ở arch §9.1) — chủ `ba`, **trước `migrations add` `W20-2c`**; sau đó `docrev` kiểm nhanh (G5/G6, `D-513` (1)) — nếu SRS sửa mà không qua DOCREV thì tạm duyệt `D-141` mất hiệu lực.
3. **R6 (mới)**: job thử lại cùng `ClientOrderCode` kể cả khi attempt trước đã có mã; GHN có chống trùng không là `Q3` chưa xác minh (không có sandbox). Cần một `D-xx` riêng trước release (decider ghi chú, không tự đổi vị từ `D-511`).
4. **`Q21`/`D-511` chờ người** — hỏi **trước `W20-5`**; code (b), ba vị từ ở `ShipmentAttempts.cs` (arch §3.4).
5. **Điều kiện "chặn release"**: `IOrderShippingDirectory.Delivery = null` (đến `SAL-002`), mọi đơn thật ném `0107`; sandbox GHN/OTP (R3-2) do người; API production **cấm**.
6. Chưa đo (arch ghi "giả định", `be` đo ở `W20-2f`): gói retry trong `Directory.Packages.props`, TTL khoá ABP 10.7; ba dòng dẫn lấy từ docreview (`LoyaltyController.cs:86-88`, `AddressCarrierContractGuardTests.cs:129`, `PostgreSqlSchemaTests.cs:244`).
7. Hàng rào: hook `guard-code-lookup` chặn Grep/Read của `arch`/`docrev` vài lần dù đã gọi `codegraph_explore` ⇒ các vai ghi chỗ chưa kiểm là "giả định"; `docrev`/`arch` chạm trần lượt lần đầu (30/60) nên phải gọi `SendMessage` bảo ghi tệp (đã có trong bộ nhớ).

**Chờ người (gom một lần):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | `SHP-001-Q21`/`D-511` (còn từ N232): nới `D-109` (4) — job không nhặt `SubmitFailed` khi **mọi** attempt `Rejected`? | **(a′)** | Code theo (b); vị từ ở một chỗ | Dán sau `/chay-phien-code chuoi=gd3-2`: "D-511: duyệt (a′)" hoặc "D-511: giữ (b)" |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W20-1` → mở lại `W20-1` (đóng #25 rồi chuyển `W20-2`).**

- Hàng vẫn `🟨 dodang` (cùng nhánh `feat/gd3-wp20-ghn`): `arch` vòng mới sửa #25/#26/#27 trong `SHP-001-arch.md` (nếu chọn nhánh thiếu phí cho `AlreadyExisted` còn mơ hồ ⇒ `decider` trước); `ba` ghi S1…S17 (G1–G6) vào SRS; `docrev` kiểm nhanh ⇒ cần `DOC-OK` + `check-agent-artifact.ps1 -Kind docreview` exit 0 + `kiem-link-tai-lieu.ps1` PASS ⇒ `PH done`.
- Sau đó `W20-2` (`be`): lát `W20-2a`, `2b`, `2d` làm được ngay; `W20-2c` (migration, một chủ) chờ G1–G6.

```text
Trạng thái phiên: DỞ DANG W20-1 → mở lại W20-1.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp20-ghn` · cơ sở `8fe3c012` · tệp của phiên: `docs/features/shipping/SHP-001-arch.md` (mới), `docs/reviews/SHP-001-arch-docreview.md` (mới), `docs/nhanh/decisions.md` (D-514…D-517), `docs/agents/hang-doi-xem-lai.md`, `docs/nhanh/handover-n233.md`, `docs/nhanh/07-ke-hoach-trien-khai.md`, `docs/agents/bang-phien-gd3-2.md`, `agents/state/phien-gd3-2.json` — commit đóng phiên: nguồn sự thật `git log -1`.
- Push nhánh WP `origin/feat/gd3-wp20-ghn`. **Không** đẩy `tich-hop/gd3-2` (chỉ ở hàng `dong-wp`), **không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi | Ghi chú |
|---|---|---|
| `arch` | 3 (vòng 1 · vòng 2 · lượt hẹp `D-517`) | vòng 1 chạm trần 30 lượt, phải `SendMessage` bảo ghi tệp |
| `docrev` | 2 | vòng 1 chạm trần 60 lượt, phải `SendMessage` bảo ghi báo cáo |
| `decider` | 2 (AQ1–AQ7 · AQ8) | chỉ ghi `decisions.md` + `hang-doi-xem-lai.md` |

`artifacts/agents/canh-bao.jsonl`: cảnh báo "thiếu khối JSON cuối" của `arch` là do kênh hand-back (báo cáo có đủ khối JSON); `ngoaiVung` = 0 — mọi lần `git status` sau vai chỉ có tệp thuộc vùng ghi của vai đó. Hạn mức `/usage`: chưa đo.
