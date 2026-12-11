# Handover N222 — WP-31 / hàng `W31-1` (chuỗi `gd3-2`) — ARCH `LOY-001` + G2 theo M2 (`D-495`)

> Phiên `N222` · chuỗi `gd3-2` · WP-31 · hàng `W31-1` (`loai=code`, `F0–F2b`, vai ORCH · arch · ba · docrev · decider) · nhánh `feat/gd3-wp31-diem-thuong` · ngày 12/12/2026.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Commit |
|---|---|---|
| Baseline mở phiên (hàng thuần tài liệu, 0 `.cs`) | `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-31` exit 0 · `kiem-link-tai-lieu.ps1` PASS, 0 tham chiếu chết · `node --test .claude/hooks/test/hooks.test.mjs` **49/49** · build/test **bỏ qua có lý do**: hàng này chỉ sinh tài liệu | — |
| `arch` (F2) — `docs/features/loyalty/LOY-001-arch.md` | Lượt 1 chạm trần 30 lượt chưa ghi tệp ⇒ `SendMessage` bảo ghi ngay (đúng nợ trong memory) · lượt 2 sửa theo `D-490…D-494` · lượt 3 (cuối) sửa theo DOCREV vòng 6. `graph:` có trong tài liệu | `bd42aa8` |
| DEC (`decider`) | 4 lần gọi: 8 câu `AQ1…AQ8` → `D-490…D-493`; `AQ9` → `D-494`; M2 → `D-495`. `check-agent-artifact.ps1 -Kind decision` exit 0 cho từng `-Id` | `bd42aa8` |
| `ba` | Lượt 1: hunk (a)–(j) của `D-493` + 2 P3 vòng 5; lượt 2: hunk (k)–(p) của `D-494` ⇒ SRS **v0.10**. `check-feature-doc.ps1 -WP14` exit 0 (ORCH chạy lại): 16/16 mục, 24/24 BR có test, 53 TC | `bd42aa8` |
| DOCREV | Vòng 6: **`DOC-CHANGES`** (4 P1, 4 P2, 8 P3 — cổng ghi điểm có thể lộ route; `Points` luôn 0 ở `ICustomerDirectory`; A1 thiếu nhánh `DiemTich = 0`; A3 no-op bỏ lời gọi sổ khách). Vòng 7: **`DOC-OK`** · 0 P1 · 1 P2 · 6 P3 · `check-agent-artifact.ps1 -Kind docreview` exit 0 · diff SRS 0 hunk ngoài danh sách. DOCREV tự chạy SQL trên Postgres thật (`EXCLUDE … COALESCE`, `NULLS NOT DISTINCT` có lọc, CHECK, trigger) | `bd42aa8` |
| ORCH ghi biên bản | `docs/bien-ban-tam-duyet-gd3-b-2026-11-24.md`: dòng #3 `LOY-001` (DOCREV vòng 7, gia hạn v0.10 `D-495`) + **mục 5** "Tạm duyệt ARCH `LOY-001`" · `07` §13 một dòng | commit đóng phiên |
| Kiểm cuối | `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-31` exit 0 · `kiem-link-tai-lieu.ps1` · `check:mermaid` (xem commit đóng) | — |

Tệp đổi (đều `docs/**` hoặc `agents/state/**`): `docs/features/loyalty/LOY-001-arch.md` (mới) · `loy-001-diem-thuong.md` · `docs/reviews/LOY-001-docreview.md` · `docs/nhanh/decisions.md` · `docs/agents/hang-doi-xem-lai.md` · biên bản đợt B · `07` · `bang-phien-gd3-2.md` · `phien-gd3-2.json` · tệp này. **0** `.cs`, **0** migration.

## 2. Chưa xong / cắt giữa

Không. `W31-1` đạt DoD (DOCREV `DOC-OK` + DEC M2). Việc **dặn trước** cho `W31-2a` (điều kiện `D-495` (4)):
- ORCH gọi `arch` **đầu** `W31-2a`, trước `be`, chỉ sửa chữ: P2 #1 (hàng A2 ~dòng 130, §3.2 #3, ca (d)) · P3 #2 (header v0.10, bỏ ghi chú "SRS-delta", §9.1 "S1–S5 đã áp, S6 hoãn") · P3 #3 (thoát `\|` ở ~130, ~379) · P3 #4 (một câu ~300). ORCH soát `git diff -U0` arch: hunk khác ⇒ DOCREV kiểm nhanh trước khi `be` code.

## 3. Migration đã áp

Không có. **Mốc cứng** trước `migrations add` `Added_Loyalty_Points` (`W31-2a`): `pg_dump` + 5 unique `NULLS NOT DISTINCT` (3 index không lọc khai `AreNullsDistinct(false)` — repo **chưa có tiền lệ**, `be` kiểm SQL migration sinh ra, thiếu thì SQL thô; 2 index có lọc SQL thô; test `indnullsnotdistinct`).

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-490` | `TẠM CHỐT (DEC)` | Phạm vi WP-31: hook Sales `D-133` + cột `CustomerLedgerPostedAtUtc` + B1/B2 + CR `D-167` + `BR-022` giao **WP-30**; worker mồ côi `D-164` (3) + `IOrderExistenceProbe` **vào** `W31-2c`. 2 ngoại lệ ranh giới đích danh (`Messaging.Idempotency`, `IOrderExistenceProbe`). `ICustomerLedger` thêm 2 method `…CoKetQuaAsync`, không `[Obsolete]` |
| `D-491` | `TẠM CHỐT (DEC)` | POS: client gửi `PointsEarned`/`PointsReversed` lệch ⇒ bỏ qua + log, không ném (FE không gửi). Trả hàng: `f_i(q)=Round2(Amount_i×q/Quantity_i)`, `T=Σf_i(Qty)`, `V`/`V_trước` theo `ReturnedQuantity` |
| `D-492` | `TẠM CHỐT (DEC)` | Tỉ lệ điểm→tiền hoãn tới `ACC-001`, 0 cột tiền; seed rule theo `Loyalty:SeedRule:*` (production người điền trước release) |
| `D-493` | `TẠM CHỐT (DEC)` | BA sửa SRS ngay ở `W31-1` (hunk (a)–(j)) |
| `D-494` | `TẠM CHỐT (DEC)` | Mở rộng: hunk (k)–(p) (S1–S5); S6 (trích dẫn cũ) hoãn tới as-built **trước `W31-4`** |
| `D-495` | `TẠM CHỐT (DEC)` — M2, `reviewBefore` = merge `main` · release | Tạm duyệt có điều kiện `LOY-001-arch.md` + gia hạn `D-489` sang SRS v0.10. P2 #1: `HuyDiemBanLeInput.RetailReturnIds` (0 schema) |

Không có `D-xx` chờ người.

## 5. Nợ / rủi ro

1. **S6 + P3 #5/#6** (trích dẫn cũ ở SRS: `eCommerceDbContext.cs` dòng 35/377–379 → `:431-432`, "5 migration", `AlreadyProcessed` → `TraVeKetQuaCu`, tên method cũ `GhiNhanTraHangAsync`, `|amount|` chưa thoát) — chủ `ba`, **trước `W31-4`**; chưa sửa ⇒ ORCH chặn mở `W31-4`.
2. **Nợ ngoài phạm vi (chưa quyết):** POS hoàn tiền theo `UnitPrice` **trước** chiết khấu dòng (`RetailReturn.cs:258`, `RetailReturnAppService.cs:131-132`) ⇒ `GoodsAmount`, tiền hoàn và phần trừ `AccumulatedAmount` có thể lớn hơn số khách đã trả. Chủ: arch `Pos`/BA (WP-06); cần một câu DEC riêng có đối chiếu Nhanh. Công thức `D-491` không phụ thuộc `GoodsAmount`.
3. **Có thể đang lộ route:** `CustomerReturnGateway`/`PosStockGateway` kế thừa `ApplicationService`, `openapi.v1.json:19994,20069` có tag của chúng (DOCREV vòng 6). ORCH chạy `route-check` ở `W31-2b`; nếu đúng là lỗi thật ⇒ ghi `D-xx` riêng, không sửa lẫn WP-31.
4. **Điểm chặn release** (`D-489`/`D-495`): M4 kế toán `D-164…D-168` (gồm tỉ lệ 1 điểm = 1.000 đ hard-code ở Pos) · Setting P1 `LOY-001-Q6` · P13 `Q3/Q4/Q5` + seed production · CR POS merge trước/cùng migration `Loy*` đầu tiên · nợ WP-30 (`BR-022`, `TC-14` phần Sales, `TC-32/33/51`) và WP-34 (`TC-43…47`). Merge `main` cần biên bản **người** ký (`D-115` ⑤).
5. Hàng rào agent báo "thiếu khối JSON cuối" cho `arch`, `ba` — **dương tính giả** (cả hai báo cáo có khối JSON; cùng mẫu `N221`).
6. Cột vai của hàng `W31-1` trong `bang-phien-gd3-2.md` chưa có `ba` như `D-493` (1) yêu cầu — bảng chỉ sửa bằng script `PH`, ORCH không sửa tay; không chặn việc.
7. Còn nguyên nợ `N220` §5 và `N221` §5 (#6–#9; tệp rác `docs/ops/UI-52-deploy.md.n218-khong-dung` untracked, không `git add`).
8. `git push` luôn `git push origin feat/gd3-wp31-diem-thuong` (upstream của nhánh là `tich-hop/gd3-2`).

**Chờ người** (không chặn việc đang làm):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Xoá tệp rác `docs/ops/UI-52-deploy.md.n218-khong-dung` | **Xoá** | đã loại khỏi mọi commit | tự xoá |
| 2 | Câu cũ `N220` §5, `N217`/`N218` (PR nháp `tich-hop/gd3-2` → `main`) | như `N220` | — | như `N220` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W31-1` → mở `W31-2a`** (`code`, F3 BE: khung module `modules/Loyalty/*` + migration `Added_Loyalty_Points`; **chủ migration duy nhất**). Đầu phiên: `arch` sửa chữ theo §2 → soát `git diff -U0` → `pg_dump` trước khi áp DB → `be`. Lưu ý: arch đề xuất tách `W31-2` thành `2a/2b/2c`; **bảng phiên hiện có thể chưa có các hàng này** — `PH next` quyết hàng kế, không tự thêm hàng.

```text
Trạng thái phiên: XONG W31-1 → mở hàng kế của chuỗi gd3-2.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp31-diem-thuong`: `bd42aa8` (nội dung W31-1) đã push; commit đóng phiên + push — nguồn sự thật `git log -1`.
- `tich-hop/gd3-2` giữ `3da19e7`: `W31-1` **không** phải hàng `dong-wp` ⇒ không đẩy.
- **Không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên này) | Ghi chú |
|---|---|---|
| `arch` | 3 (1 + 2 `SendMessage`) | lượt 1 chạm trần 30 lượt, chưa ghi tệp; 0 ghi ngoài vùng |
| `ba` | 2 | 0 ghi ngoài vùng |
| `docrev` | 2 (vòng 6 + 7) | tự chạy SQL trên container Postgres (`BEGIN…ROLLBACK`, bảng TEMP) |
| `decider` | 4 | ghi `decisions.md` + `hang-doi-xem-lai.md` |
| ORCH | — | biên bản đợt B, `07` §13, handover |

Số lần chặn dừng: 0. Cảnh báo "thiếu JSON": 2 (dương tính giả, §5.5). Ngoài vùng lọt: 0. Hạn mức `/usage`: chưa đo.
