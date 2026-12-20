# Handover N274 — WP-34 / hàng `T-34` (chuỗi `gd3-3`, `doc-gate` `ACC-001`) — XONG: DOCREV vòng 3 `DOC-OK` (0 P1 · 2 P2 · 5 P3), `ACC-001` v0.10, `D-581`…`D-589`

> Phiên `N274` (mở lại hàng `T-34` đang dở từ `N273`, phiên `N273` bị cắt sau DOCREV vòng 1) · chuỗi `gd3-3` · WP-34 · hàng `T-34` (`loai=doc-gate`, mã `ACC-001`, vai ba · docrev · decider) · nhánh `feat/gd3-wp28-tai-lieu-do-cung` (tiếp từ `39e33245`) · ngày 21/12/2026.
> Chuỗi việc: `N273` — `decider` `D-581`…`D-584` + `ba` v0.5/v0.6 + `docrev` vòng 1 `DOC-CHANGES` (1 P1 · 6 P2). `N274` — `ba` v0.7 (P1 + 6 P2 + P3) → `decider` `D-585` (Q17) → `ba` v0.8 → `docrev` vòng 2 `DOC-CHANGES` (1 P1 · 3 P2) → `decider` `D-586`, `D-587`, `D-588`, `D-589` → `ba` v0.9 + v0.10 → `docrev` vòng 3 `DOC-OK`. Dừng sửa ở `DOC-OK`, không gọi `ba` thêm (luật `doc-gate` §1 D2).

## 1. Đã xong — việc + số đo

Hàng chỉ sửa `docs/**` + `agents/state/**` (0 `.cs`, 0 migration) — build/test bỏ qua có lý do "hàng thuần tài liệu".

| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-3 check` | 0 | bảng khớp registry (đầu phiên) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` (baseline + cuối phiên) | 0 | PASS — 0 tham chiếu chết |
| `npm --prefix tools run check:mermaid` (baseline + cuối phiên) | 0 | 215 khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** (đầu phiên) |
| `pwsh -File tools/agents/check-feature-doc.ps1 -Path docs/features/accounting/acc-001-xuat-lieu-ke-toan-excel-csv.md -WP14` | 0 | `KET QUA: DAT` — 16/16 heading · 18/18 BR có test · mục đối chiếu Nhanh có (dòng 1272) · 0 TODO · v0.10, 1319 dòng (dòng "9 Open" là đếm cả chữ `Open` trong lịch sử §15.4/đối chiếu; §15.1 chỉ còn `Q12` mở) |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/ACC-001-docreview.md` | 0 | `verdict=DOC-OK · P1=0 · P2=2` · `KET QUA: DAT` (vòng 3) |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` | 0 | `KET QUA: DAT` (224 dòng, tới `D-589`) |

| Việc | Kết quả |
|---|---|
| `D-585` (Q17) | `RevenueNet` đọc qua method additive thứ 7 `IReportFactReader.GetDailySalesAsync` trên `RptAggDailySales` (0 cột, 0 migration); BR-08 (i) so theo ô `(BusinessDate, Nguon)`, ô thiếu = 0 ⇒ `0006`; `rep-001` §7.3 thêm một câu + dòng lịch sử v0.6 |
| `D-586` | Đối chiếu BR-08 chạy trên **sổ** (chép nguyên, 0 dung sai); `TotalNet/Tax/Gross` của run = Σ số in (`D-188` (2)), cấm đối chiếu; lệch in − sổ không phải `0006` — làm rõ `D-582` (3)(iii) |
| `D-587` (Q18) | `IdempotencyKey`: UNIQUE một phần `UX_AccExportRuns_Tenant_IdempotencyKey_Live … WHERE Status NOT IN (TuChoi, ThatBai, DaHuy)` (`NULLS NOT DISTINCT`); supersede dùng khoá `acc:supersede:{tenantId}:{supersedesRunId}`; `ExportRunDto.SupersededByRunId`; thua đua `23505` bắt theo `ConstraintName`, đọc lại ở UoW `requiresNew` |
| `D-588` (Q19) | Lần xuất bị `TuChoi` ghi dòng ở UoW `requiresNew` (còn giữ khoá phân tán) rồi mới ném; lỗi ghi dòng không nuốt |
| `D-589` (Q20) | Mọi kiểm dữ liệu (`0013`→`0014`→`0011` cột → `0002` → `0004`/`0011` dòng → `0003`) chạy ở `KiemTra` **trước** commit `DangTao`; đọc một lần, dùng lại; sau `DangTao` chỉ ném `0005`/`0006`/I-O |
| BA v0.7 → v0.10 | Hai thang (sổ/số in) ở BR-07/08, ADR-08/09, NFR-03, TC-02/10/39; UoW riêng ghi `DaHuy`/`ThatBai`/`TuChoi` rồi mới ném; 3 cột chụp kỳ + CHECK; `CreateProfileAsync`/`UpdateProfileAsync` + `Profile.Manage` (10 permission) + mã `0015` + `TC-42`; `TienThue` chép `VatAmount`; `ShippingFee` chưa có nguồn (`0011`); `WarningsJson`; 42 TC; `rep-001` §5.2.7 `TC-24`→`TC-26` |
| DOCREV vòng 1 → 3 | v0.6 `DOC-CHANGES` (1 P1 · 6 P2 · 8 P3) → v0.8 `DOC-CHANGES` (1 P1 · 3 P2 · 7 P3) → v0.10 **`DOC-OK`** (0 P1 · 2 P2 · 5 P3); vòng 1 (15) và vòng 2 (11) đóng hết |

DoD của hàng (`DOCREV DOC-OK` + `check-agent-artifact -Kind docreview` exit 0 + `kiem-link-tai-lieu` PASS) **ĐẠT**. **Không** tạm duyệt `ACC-001` (mã đỏ cứng §2.1 hồ sơ uỷ quyền): `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-34` sẽ không qua cho tới khi người + kế toán ký. Bảng câu hỏi R3-3 cho kế toán nằm ở `ACC-001` §15.1a (`K1`–`K9`); `Q12` không chặn xuất file; chỉ tiêu thụ `IReportFactReader` theo `D-183` (nay 7 method).

## 2. Chưa xong / cắt giữa

Không có việc dở của hàng. Nợ tài liệu (mục 5) thuộc `ba`/`arch` trước khi code `WP-34`.

## 3. Migration đã áp

Không có (0 migration, không `pg_dump`, không chạm DB dev).

## 4. Quyết định mới

| Mã | Loại | Nội dung |
|---|---|---|
| `D-581` … `D-584` | `TẠM CHỐT (DEC)` (phiên `N273`) | Q14 `GetPeriodAsync` · Q15 chiết khấu/tiền điểm cấp chứng từ (`RptFactSalesDocuments` + `GetSalesDocumentsAsync`) · Q16 cột `KenhBan` = `ChannelCode` chứng từ · Q13 `DateFormat` là dữ liệu hồ sơ |
| `D-585` … `D-589` | `TẠM CHỐT (DEC)` · xem lại = release (M4) | Như bảng mục 1: Q17 `GetDailySalesAsync` · hai thang · Q18 khoá idempotency · Q19 dòng `TuChoi` · Q20 thứ tự kiểm |

Mọi dòng nằm trong `docs/agents/hang-doi-xem-lai.md`. Cách lùi: một commit `docs/**` (hiện) hoặc sửa migration tạo bảng `WP-34` chưa merge. **Chờ người (không chặn):** kế toán duyệt lô M4 `D-566`…`D-589`; bảng câu hỏi R3-3 §15.1a (`K1`–`K9`; `K5` hạn lưu); ký biên bản người cho `ACC-001` (mã đỏ); chủ dự án quyết có thêm nợ "tự huỷ run `DangTao` quá hạn" không (`D-589` (4) — đang dùng huỷ tay).

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | **P2 vòng 3 #1:** E5 "`409` + `RunId`" (§1, §3, §12, TC-12 (vi)) không có mã lỗi ở §6.3; repo chỉ trả `409` khi mã được `Map` sang `Conflict` (`eCommerceHttpApiHostModule.cs:334-360`) ⇒ thêm mã (vd `0016`) hoặc chuyển E5 thành `200` + DTO | `ba` → `docrev` kiểm nhanh · trước `arch` `WP-34` |
| 2 | **P2 vòng 3 #2:** §3 "commit ở UoW này" và §12 "ghi run + artifact trong cùng transaction" chưa nói INSERT `DangTao` chạy ở UoW `requiresNew` riêng + `CompleteAsync` ngay (nếu ghi ở UoW chính: `23505` nổi lên sau khi method trả về nên nhánh trả A2 không chạy; `0005`/`0006` rollback luôn dòng `DangTao`). Khuôn: `AddressNormalizationAppService.cs:316-349` | `ba` · cùng đợt #1 |
| 3 | P3 vòng 3: §4.1 chưa vẽ lại bước kiểm run sống **trong** khoá (`D-587` (5)) · Basic Flow đặt idempotency (bước 3) sau `KiemTra` (bước 2) · cờ `D-572` ⇒ `0011` chưa có trong ba chỗ liệt kê thứ tự · NFR-09 "100 % đúng một dòng" vs luồng thua đua `23505` (0 dòng) · TC-12 (vii) chưa nói cách ép hai luồng đua (negative control có thể xanh giả) | `ba` · cùng đợt |
| 4 | `rep-001` đã ký 06/12/2026 nhưng v0.6 thêm `GetDailySalesAsync` (§7.3) + `RptFactSalesDocuments` (§5.1/§5.2.7) — additive, **chờ lô ký `gd3-3` hàng `T-n`**; `rep-002` §6.3 và `rep-003` TC-35 mỗi tệp một dòng | người · `T-n` |
| 5 | Tài liệu qua 10 phiên bản nhưng **chưa** `arch`/`qa` chạm code; các kết luận về `requiresNew`/`23505`/`SaveChanges` là tĩnh (suy từ tiền lệ `AddressNormalizationAppService`); D4 (SQL) không có khối `sql` nên chưa chạy `psql` | `arch`/`qa` · `WP-34` code |
| 6 | Bảng `AccExportRuns` không có hạn lưu/dọn dòng `TuChoi` (không `D-xx` nào quy định) — nêu cùng `K5` khi kế toán duyệt | kế toán + người |
| 7 | Hook báo "thiếu khối JSON" dương tính giả (ba ×3, docrev ×2, decider ×1 phiên này — cả sáu vai đều trả khối JSON) — cùng họ nợ N260…N272 | `ops` |
| 8 | Nợ mở từ `N272` (`REP-003` P2 vòng 7, hai ngưỡng BA tự đặt, `REP-002`/`REP-001` lệch chữ) vẫn nguyên — không chạm ở phiên này | `ba`/`arch` · trước release |
| 9 | Nhánh theo dõi `origin/tich-hop/gd3-3`; push phải ghi rõ `git push origin feat/gd3-wp28-tai-lieu-do-cung` | ORCH · mỗi phiên |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG T-34 → mở T-29 (WP-29, `REC-003` — đối soát COD: `decider` ra một câu DEC chọn-một cho P2 #1; BA nêu rõ cần file bảng kê thật R3-4 trước WP code).**

- Đứng trên nhánh `feat/gd3-wp28-tai-lieu-do-cung`; `PH next` → `T-29`. `ACC-001` v0.10 là mã đỏ ⇒ **không** tạm duyệt; nợ #1/#2/#3 mục 5 làm khi mở lại `ACC-001` (không chặn `T-29`).

```text
Trạng thái phiên: XONG T-34 → mở T-29 (REC-003).
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

- `feat/gd3-wp28-tai-lieu-do-cung` · tiếp từ `39e33245`; commit `634fc9ed` (điểm xanh giữa phiên, đã push) + commit đóng `N274` (SHA: `git log -1`) chỉ chạm `docs/**`, `agents/state/**`. Đẩy **nhánh WP** `origin/feat/gd3-wp28-tai-lieu-do-cung`; **không** đẩy `tich-hop/gd3-3`, không PR, không `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên N274) | Ghi chú |
|---|---|---|
| ORCH | — | `PH`, tự chạy lại `check-feature-doc`, `check-agent-artifact`, link, mermaid sau từng vai |
| `decider` | 5 | `D-585`, `D-586`, `D-587`, `D-588`, `D-589` (tuần tự, không song song) |
| `ba` | 3 | v0.7–v0.8 (sửa vòng 1 + áp `D-585`) · v0.9 (vòng 2 + `D-586`) · v0.10 (áp `D-587`…`D-589`) |
| `docrev` | 2 | vòng 2 `DOC-CHANGES`, vòng 3 `DOC-OK` (ngữ cảnh sạch mỗi lần) |

Ghi ngoài vùng lọt: 0 (`git status` chỉ có `docs/**`, `agents/state/**`). Cảnh báo "thiếu khối JSON" (ba, decider) là dương tính giả (§5 #7). Hạn mức `/usage`: chưa đo.
