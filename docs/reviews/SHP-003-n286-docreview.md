# Doc review — N286, kiểm nhanh vòng cuối `W28-1`: `shp-003` v0.16 · `SHP-003-arch` vòng 4 · `sal-003` CR-1.1

**VERDICT: DOC-OK** (tổng 3 tài liệu — **0 P1 · 0 P2 · 19 P3**, trong đó 6 P3 mới, 13 P3 chép từ vòng trước; 11 phát hiện vòng trước **đã đóng** đúng)

> Tên tệp: ORCH giao tên `SHP-003-docreview-n286` (đuôi .md), nhưng vùng ghi của vai `docrev` (`.claude/scopes.json`) chỉ cho `docs/reviews/*-docreview.md` (hook chặn) ⇒ ghi ở `docs/reviews/SHP-003-n286-docreview.md`.

| Tài liệu | Verdict riêng | P1 | P2 | P3 (mới + còn) |
|---|---|---|---|---|
| `docs/features/shipping/shp-003-cod-thu-ho-doi-cod.md` v0.16 | **DOC-OK** | 0 | 0 | 15 (2 mới: #32, #33 · 13 còn) |
| `docs/features/shipping/SHP-003-arch.md` vòng 4 | **DOC-OK** | 0 | 0 | 3 (mới: #15, #16, #17) |
| `docs/features/sales/sal-003-state-machine-4-truc.md` CR-1.1 | **DOC-OK** | 0 | 0 | 1 (mới: #6) |

> Các phần đã sửa nói cùng một thứ tự kiểm ở cả 3 tệp: **khoá → tra phát lại → `0313` → `0302` → `0304` → `0308` → quyết định duyệt → INSERT** —
> SRS §1 bước 3 :90, §4.1 sơ đồ :256-277, §6.2 `0309`, Q17 :1391; arch §2.2 :112, §3.6 `0308` :199, §5.1 9 (a)–(g) :282-289, §7.1 BR-07 :370.
> Mã `0309` (ii) ở SRS §6.2 và arch §3.6 :200 cùng nghĩa: xung đột `xmin` khi ghi chuyển trạng thái `ShpCodAdjustments` (S5). Chuỗi kiểm trước INSERT không ra `0309`; `23505` của INSERT
> về `0313` hoặc về (a) — khớp arch 9 (g) :289. Mã `eCommerce:Order:0013` ↔ HTTP `409` khớp ở `sal-003` §6.2, §7.5, `TC-28`, arch §6 `W28-2f` :350, §7.2 :397, `D-626` (3), `D-632` (2).
> Mã tiền tệ `Currency.TryFromCode` ⇒ `0013` khớp code thật. Không phần nào trái `D-624`…`D-633`.
> Các P3 mới đều là chữ hoặc dữ liệu test: dữ liệu mẫu của `TC-62` (e) không nói 3 yêu cầu trước đó đã hấp thụ chưa (nếu chưa thì ra `0313` thay vì `0304`), DoD còn đếm thiếu,
> arch còn ghi CR-1 "chưa tạm duyệt", và chữ "app service" ở §2.2 lệch với §7.1.

| | |
|---|---|
| Tài liệu | (1) `shp-003-cod-thu-ho-doi-cod.md` **v0.16** (1498 dòng) · (2) `SHP-003-arch.md` **vòng 4** (463 dòng, gắn SRS v0.16) · (3) `sal-003-state-machine-4-truc.md` **CR-1.1** — cả ba là thay đổi chưa commit trên nhánh `feat/gd3-wp28-cod` (so `HEAD` = `db73a4fd`) |
| Ngày · vòng | 22/12/2026 · phiên **N286**, chuỗi `gd3-3`, hàng `W28-1` — kiểm nhanh vòng cuối. Phạm vi ORCH giao: **chỉ phần đổi** (`git diff HEAD`, +66/−44 trên 3 tệp) + đối chiếu P3 còn mở của 3 bản docreview trước + mâu thuẫn chéo |
| Người kiểm | agent `docrev` (ngữ cảnh sạch; không đọc lời giải thích của BA/ARCH) |
| Đã đọc | `git diff HEAD` toàn bộ 3 tệp; SRS dòng 86–93 (§1 Pre/Post, bước 1–10, A1–A7, E1–E18, BR-001…023), 243–308 (§4.1 trọn sơ đồ), §6.2 dòng `0308`/`0309`/`Lock:0001` (qua diff + grep), `TC-43`/`TC-58`/`TC-62` :1219/:1234/:1238 (grep), §14.3 :1342, Q17 :1391, §15.4 :1452-1460; arch 188–211 (§3.6), 264–310 (§5.1, §5.2), dòng 112–118, 346–352, 364–384, 397, 414 (grep); `sal-003` §6.2 :619, §7.5 :670-715 (diff), §14.1 :926-927, §14.3 :993-998, §15.1 Q8, §15.4 CR-1.1; `decisions.md` dòng 652–661 (`D-624`…`D-633`); 3 docreview trước (toàn văn) |
| Máy | `pwsh -File tools/agents/check-feature-doc.ps1 -Path docs/features/shipping/shp-003-cod-thu-ho-doi-cod.md -WP14` → **exit 0** (16/16 heading, 23/23 BR có test, đối chiếu Nhanh dòng 1464, 9 câu `Open`, 0 TODO) · `... -Path docs/features/sales/sal-003-state-machine-4-truc.md -WP14` → **exit 1** (`3/22 BR chua co test o 14: BR-SAL-003-019, -021, -022`; `thieu muc "Doi chieu mo hinh Nhanh"`) — **nợ `SAL-003-Q8` (`D-633`)**, không tính vào CR theo `D-633` (3) · `npm --prefix tools run check:mermaid` → **215 khối, 0 lỗi** · arch: `check-feature-doc` không áp dụng (`-arch`) |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | **SRS:** thứ tự ở §1 bước 3 :90 = §4.1 :256 (khoá) → :266-270 (tra `IdempotencyKey`, `Messaging:0001`/`0313`) → :272-274 (đọc `Shipment` trong khoá, (a)(b)(c) ném) → :276 (d) duyệt → :277 INSERT ✓; INSERT và lời gọi GHN nay **nằm trong** nhánh "khong co dong - yeu cau moi" và "qua a b c" (đóng #30) ✓; nhả khoá :290, giành lại ở bước 8 :292 = §1 bước 8 ✓; `Lock:0001` ⇒ `409` khớp §6.2 :780 ✓. §6.2 `0309` (ii) = xung đột `xmin` (S5) ✓, câu "chuỗi kiểm trước INSERT không ra `0309`" khớp E3/E4/E18 + 9 (g) ✓. Q17 :1391 "§1 bước 3 (b)" (đóng #29) ✓. `TC-62` (e) kỳ vọng `0304` = §1 bước 3 "(b trước c — `D-625` (3))" :90, E18 :92, §12 :1086 ✓; nhưng §14.3 :1342 vẫn chỉ nêu `TC-62` (b)–(d) (#33). **Arch:** §2.2 :112 thứ tự = §5.1 :282-289 ✓; §3.6 `0308` :199 "bước 9 (e) … sau (a), `0313` (b), `0302` (c), `0304` (d)" (đóng #13) ✓; §7.1 BR-07 :370 tách trần (9 (d)) với policy (9 (f)) (đóng #14) ✓; nhưng §2.2 ghi "app service đếm", §7.1 ghi `ShipmentCodAdjuster` (#15). **`sal-003`:** header :11, §7.5 ghi chú "Map HTTP", bảng ánh xạ, `TC-28`, §15.4 CR-1.1 cùng nói "`W28-2f` map `0013` ⇒ `409` + `TC-28`" ✓; §14.3 :995 còn "27 test case" khi §14.1 đã có 28 ca (#6) | 0 P1/P2 · 3 P3 (#33 SRS, #15 arch, #6 `sal-003`) |
| D2 chéo tài liệu / code / D-xx | **SRS ↔ arch:** `0309` SRS §6.2 ↔ arch §3.6 :200 + §5.2 :307 ✓; `0308` SRS §6.2 + E18 ↔ arch §3.6 :199 ✓; "`23505` ⇒ `0313` hoặc đọc lại như (a)" ↔ arch 9 (g) :289 ✓; arch vòng 4 gắn SRS v0.16 ✓ (§5.1 tiêu đề còn "v0.15" — v0.16 không đổi §1 nên không lệch). **`sal-003` ↔ arch:** `TC-28` ↔ arch §6 `W28-2f` :350 "ca map Host `0013` ⇒ `409`" + §7.2 :397 ✓; nhưng arch §6 :352 và R9 :414 vẫn ghi CR-1 "chưa tạm duyệt" trong khi `sal-003` :11 + `D-632` đã tạm duyệt (#16); arch nhắc "ca map" không có ID, trong khi `TC-28` của `shp-003` là ca khác ở `W28-2c` (#17). **D-xx:** `D-624` (trần trước ngưỡng, về `0` vẫn `0304`) ↔ Q17, `TC-62` (e) ✓; `D-625` (3) "đủ trần + không đổi ⇒ `0304`" ✓; `D-626` (3) + `D-632` (2) #2–#5 ↔ `sal-003` §7.5 từng mục ✓; `D-633` (1) dòng Q8 đúng nội dung + `Open` + hạn trước release ✓. **Code (đồ thị + `Read`):** `Currency.TryFromCode(string?, out Currency?)` `Currency.cs:78-88` trả `false` cho mã rỗng/lạ ✓; `FromCode` `:67-76` ném `MoneyErrorCodes.UnsupportedCurrency` ✓; `ShipmentCodComparer.cs:30` dùng `TryFromCode` ✓; `Money.CompareTo` `:112-121` ném `CurrencyMismatch` ✓; `Order.cs:121` `decimal? CodAmount`, `:153` `string Currency` ✓; host chỉ map `SalesErrorCodes` (`eCommerceHttpApiHostModule.cs:571`, `:573`), 0 map `OrderErrorCodes` ⇒ câu "`0013` là mã `Order` đầu tiên được map" đúng ✓ | 2 P3 (#16, #17 arch) |
| D3 cơ chế thực thi | `TC-62` (e) đỏ khi đảo (b)/(c) ✓ — nhưng dữ liệu mẫu "trần `3` đã có 3 yêu cầu" không nói 3 yêu cầu đã hấp thụ; yêu cầu thứ 3 còn mở (như `TC-58` (c) `OtpSent`) ⇒ bước 3 ra `0313` trước (b) (#32). `TC-28` (`sal-003`) đỏ khi thiếu map (mặc định ABP ≠ `409`) ✓. Thứ tự (a)…(g) của arch giữ bằng `TC-58` (c)(d) + `TC-62` (e) ✓ | 1 P3 (#32) |
| D4 SQL / lệnh chạy được | Diff 3 tệp **không** thêm/sửa khối `sql`/`powershell`/`bash`; khối `csharp` `sal-003` §7.5 chỉ thêm một dòng chú thích | không có khối sql — 0 phát hiện |
| D5 test/probe/tệp có thật | `ShipmentCodComparer.cs:30`, `Currency.cs:67-76`, `Money.cs:112-121`, `Order.cs:121`, `:153` — đo đúng dòng ✓; `eCommerceHttpApiHostModule` khối map `SalesErrorCodes` :571/:573 ✓; `TC-28` (`sal-003`) mới, không trùng ID trong `sal-003` (§14.1 hết ở `TC-27` :926) ✓; `TC-62` (e) — không thêm ID, 68 TC ✓; `SalesModuleKienTrucTests` "không có danh sách ngoại lệ" (đo ở `SAL-003-cr1` vòng 1) ✓ | 0 phát hiện |
| D6 nhãn tin cậy | `TC-28` gắn "⬜ kế hoạch lát `W28-2f`" ✓; §15.4 v0.16 / CR-1.1 / arch vòng 4 ghi "chỉ sửa chữ, không đổi hành vi/`D-xx`" — đúng với diff ✓; không có ✅ mới | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | #3 guard sai làm gì: `0013` cho mọi nhánh lệch (`TryFromCode` false, mã khác, `null`, so-và-đặt lệch) ✓ · #4/#5: khoá `CodAdjustConfirmed:{tenantId}:{adjustmentId}` giữ ✓ · #7 tiền: `Money.Cua(…).CompareTo`, không `==` trên `decimal` ✓ · #11–#14 Mermaid §4.1: nhãn `«…»`, 0 `;`, 0 `<…>`, `check:mermaid` 0 lỗi ✓. Đối chiếu Nhanh của SRS không đổi; `sal-003` thiếu mục — nợ `SAL-003-Q8` (`D-633`) | 0 phát hiện |

graph: `codegraph_explore "Currency.TryFromCode Currency.FromCode ShipmentCodComparer Money.CompareTo"` → `Currency.cs:78-88` `TryFromCode(string? code, out Currency? currency)` trả `false` cho mã rỗng hoặc chưa đăng ký; `FromCode` `:67-76` ném `UnsupportedCurrency`; `Money.CompareTo` `:112-121` gọi `YeuCauCungLoaiTien` (ném `CurrencyMismatch`); 5 bên gọi `TryFromCode` gồm `ShipmentCodComparer` (`Read` :26-34 xác nhận dòng 30). Căn cứ: hàng #2 của `sal-003` §7.5 chạy được đúng như viết và ra `0013`, không lọt `eCommerce:Money:*`.
graph: `codegraph_explore "LockErrorCodes eCommerce:Lock:0001 options.Map HttpStatusCode.Conflict"` → `LockErrorCodes` ở `shared/eCommerce.Kernel/Locking/LockErrorCodes.cs:17` (`KhongGianhDuocKhoa` :20), 15 bên gọi. Căn cứ: nhãn "409 Lock 0001" mới thêm ở sơ đồ §4.1 dùng mã có thật (HTTP `409` theo SRS §6.2 :780, không đổi ở v0.16).

## Phát hiện — `shp-003` v0.16 (DOC-OK)

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 32 | P3 | §14.1 `TC-62` ca (e) (dòng 1238); cùng khuôn `TC-43` ca (e) (dòng 1219) | "trần `3` đã có 3 yêu cầu trong cùng ngày" không nói 3 yêu cầu đó **đã hấp thụ**. Nếu yêu cầu thứ 3 còn mở (vd `OtpSent`, như `TC-58` (c)), bước 3 ném `0313` **trước** (b) trần ⇒ code đúng vẫn cho ca đỏ, hoặc người viết test đảo thứ tự cho xanh. Không sai tiền (mọi nhánh đều 0 dòng) | Ghi "3 yêu cầu đã hấp thụ (vd `Rejected`/`Failed`/`OtpExpired` — đếm theo `D-600`/`D-624`), 0 yêu cầu chưa hấp thụ" cho `TC-62` (e) và `TC-43` (e) |
| 33 | P3 | §14.3 DoD (dòng 1342) | "`TC-62` (b)–(d) xanh — số không đổi ⇒ `0308`" chưa nêu ca (e) mới (đủ trần + không đổi ⇒ `0304`); §15.4 v0.16 nói đã thêm (e) | Đổi thành "`TC-62` (b)–(e) xanh — số không đổi ⇒ `0308`; đủ trần + không đổi ⇒ `0304` (`D-625` (3))" |
| 24 | P3 | §8.2 bảng khoá, hàng `shipping:shipment:{tenantId}:{shipmentId}` (dòng 985) | Còn từ vòng 2 (grep thấy `ShipmentOverride` :985): ghi "dùng lại" mà không luồng nào giành khoá này | Bỏ hàng hoặc nêu luồng giành + vị trí trong thứ tự khoá |
| 13 | P3 | §8.2 #6 (dòng 975) | Còn (grep thấy "`RowVersion` + `UPDATE WHERE`" :975): trái S5; "guard §3.2 #4" sai số cạnh | Như vòng 3 #13 |
| 12 | P3 | §7.2 job nhặt yêu cầu treo (dòng 892) | Còn (grep thấy "`AttemptCount` tăng" :892): bảng không có cột này | Bỏ hoặc nêu cột thật |
| 6 | P3 | §14.1 `TC-43` ca (c) (dòng 1219) | Còn (grep thấy "(c) ngưỡng `X`, chênh lệch ≤ `X`"): không cố định trần có giá trị | Ghi "(trần có giá trị, chưa vượt)" |
| 9 | P3 | D8, §6.4, §7.1 | Còn từ vòng 18/12 #1 (không đo lại): số dòng trích dẫn trôi | Cập nhật một lượt hoặc trích tên symbol |
| 10 | P3 | §0, §3.3 `Pending → Cancelled`, §7.2 | Còn từ vòng 18/12 #2 (không đo lại) | Ghi cạnh do job đối soát COD quét (arch §5.5 (c)) |
| 11 | P3 | §6.2 `0101` | Còn từ vòng 18/12 #3 (không đo lại): thông điệp khác `SHP-001` | Dùng đúng thông điệp `SHP-001` |
| 14 | P3 | §3.2 #18, §6.1, `IShipmentCodReconciler` | Còn từ vòng 18/12 #6 (không đo lại) | Chép câu arch §3.7 "bên gọi giữ khoá" vào §8.2 |
| 16 | P3 | §3.3 bước 1, §6.2 `0310` | Còn từ vòng 18/12 #8 (không đo lại) | Một câu nối với `rec-003` Q10 |
| 17 | P3 | §5.2 hàng index `D-125` | Còn từ vòng 18/12 #9 (không đo lại) | Ghi rõ điều kiện `TenantId = @uuid` |
| 18 | P3 | §5.2 SQL theo kỳ, §6.1 | Còn từ vòng 18/12 #10 (không đo lại) | Đổi sang so hàng hoặc ghi chấp nhận |
| 19 | P3 | §14.1 `TC-65` ca (6) | Còn từ vòng 18/12 #11 (không đo lại): fixture vi phạm `CK_ShpShipments_BR004` | Đổi thành `OutForDelivery` + `PendingConfirmStatus = 7` |
| 20 | P3 | §11 mục 12 | Còn từ vòng 18/12 #12 (không đo lại): thiếu `TC-67` | Thêm `TC-67` |

## Phát hiện — `SHP-003-arch` vòng 4 (DOC-OK)

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 15 | P3 | §2.2 hàng `Domain` (dòng 112) ↔ §7.1 BR-07 (dòng 370), §6 `W28-2b` (dòng 346) | §2.2: "`0304` (**app service** đếm `[startUtc, endUtc)` — R6 — rồi ném, trước khi gọi policy)"; §7.1 + §6: bước 9 (d) nằm trong `ShipmentCodAdjuster.RequestAsync`. Nếu hiểu "app service" là `ShipmentCodAppService` (một lớp khác, cũng ở §2.2 :113) thì `be` có thể đếm trần **ngoài** khoá/guard, trước tra phát lại — trái S13 (`TC-58` (c) sẽ đỏ, nên lỗi không lọt qua mà không ai biết) | Đổi "app service" ⇒ "`ShipmentCodAdjuster` (bước 9 (d), trong `xuLy`)" |
| 16 | P3 | §6 ghi chú ⚠️ dưới `W28-2f` (dòng 352); §8 R9 (dòng 414) | Vẫn ghi CR-1 `SAL-003` "chờ DOCREV + tạm duyệt M2, **chưa** duyệt (`sal-003` dòng 11)" / "chưa tạm duyệt ⇒ không mở lát". `sal-003` :11 nay ghi "tạm duyệt M2 theo `D-632`"; điều kiện mở `W28-2f` thật là `D-632` (3): CR-1 tạm duyệt + G2 người (`D-631`) + `W28-2c` xong. Arch chặt hơn nên không gây lỗi, nhưng `be` đọc arch sẽ không thấy điều kiện G2 | Đổi thành "mở `W28-2f` khi đủ `D-632` (3): CR-1 tạm duyệt + G2 người `D-631` + `W28-2c` xong" |
| 17 | P3 | §6 `W28-2f` cột TC (dòng 350); §7.2 "Endpoint/Host HTTP" (dòng 397) | Ca map `0013` ⇒ `409` ghi "ca map Host" không có ID; `sal-003` đặt ID **`TC-28`** (`sal-003`), trùng số với `TC-28` của `shp-003` (lát `W28-2c`, cùng arch §6). `qa`/`rev` đối chiếu theo ID dễ gán nhầm | Ghi "`sal-003` `TC-28`" ở hai chỗ (giữ tiền tố tài liệu) |

## Phát hiện — `sal-003` CR-1.1 (DOC-OK)

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 6 | P3 | §14.3 DoD (dòng 995) | "**27 test case** ở §14.1 pass" — CR-1.1 thêm `TC-28` (:927) ⇒ §14.1 có 28 ca; DoD đếm 27 có thể bỏ sót ca map Host | Đổi thành "**28 test case**" (hoặc ghi "27 + `TC-28` của CR-1") |

## Không kiểm được

- **Thân ngoài diff** của cả 3 tệp: không đọc lại theo lời gọi ORCH (trừ SRS §1, §4.1, arch §3.6, §5.1–§5.2 để đối chiếu thứ tự). SRS P3 #9–#11, #14, #16–#20 chép từ vòng trước, **không** đo lại; #6, #12, #13, #24 chỉ xác nhận còn chữ bằng grep.
- **`sal-003` `-WP14` exit 1:** nợ `SAL-003-Q8` (`D-633`), trả ở `W30-1` — không tính vào CR-1.1 theo `D-633` (3).
- **D4:** 3 tệp không thêm lệnh/SQL; migration EF chưa sinh (`W28-2a`).
- **HTTP mặc định của ABP** cho `BusinessException` chưa map (cơ sở để `TC-28` đỏ khi thiếu map): dựa vào ghi chú có sẵn ở `shp-003` §6.2 (`403`), không đo lại ở vòng này.
- **Tạm duyệt/chữ ký** (`D-631`, `D-632`): việc của người/ORCH, docrev không duyệt.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở đã chép lại vào các bảng "Phát hiện". -->

### `SHP-003-docreview.md` vòng 3 (v0.15): DOC-OK, 0 P1 · 0 P2 · 17 P3. Kiểm lại trên v0.16

| # | Trạng thái (v0.16) | Mức lúc đó | Bằng chứng |
|---|---|---|---|
| 29 | **đã đóng** | P3 | Q17 :1391 "NÉM `0304` ở §1 bước 3 (b)", cột áp "§1 bước 3 (b) (trong `xuLy`, sau tra phát lại, trước (c) `0308` và (d) duyệt)" |
| 30 | **đã đóng** | P3 | §4.1 :256 giành khoá trước `ThucThiAsync`; INSERT :277 + gọi GHN :281 nằm trong nhánh "khong co dong" → "qua a b c"; nhả khoá :290, giành lại bước 8 :292 |
| 31 | **đã đóng** | P3 | `TC-62` (e) :1238 đủ trần + `New = Old` ⇒ `0304`, đỏ khi đảo (b)/(c); BR thêm BR-07 (phát sinh #32, #33 ở trên) |
| 26 | **đã đóng** | P3 | §6.2 `0309` (ii) "xung đột `xmin` khi ghi chuyển trạng thái `ShpCodAdjustments` (S5 …)"; 0 chữ "`UPDATE … WHERE` 0 dòng" trong dòng này |
| 24, 13, 12, 6 | còn — chép lên | P3 | grep thấy chữ cũ ở :985, :975, :892, :1219 |
| 9–11, 14, 16–20 | còn — chép lên | P3 | không đo lại |

### `SHP-003-arch-docreview.md` vòng 2 (arch vòng 3): DOC-OK, 0 P1 · 0 P2 · 2 P3. Kiểm lại trên arch vòng 4

| # | Trạng thái (arch vòng 4) | Mức lúc đó | Bằng chứng |
|---|---|---|---|
| 13 | **đã đóng** | P3 | §3.6 `0308` :199 "số mới = số hiện tại ở bước 9 (e) trong `xuLy`, sau tra phát lại (a), `0313` (b), `0302` (c) và `0304` (d)" = §5.1 :282-287 |
| 14 | **đã đóng** (phát sinh #15) | P3 | §2.2 :112 "`CodApprovalPolicy` (hàm thuần, **không** ném và **không** đếm trần … bước 9 (f))"; §7.1 BR-07 :370 "trần: `ShipmentCodAdjuster` bước 9 (d) ném `0304`; ngưỡng/về 0: `CodApprovalPolicy` bước 9 (f)" |

### `SAL-003-cr1-docreview.md` vòng 1 (CR-1): DOC-OK, 0 P1 · 1 P2 · 4 P3. Kiểm lại trên CR-1.1

| # | Trạng thái (CR-1.1) | Mức lúc đó | Bằng chứng |
|---|---|---|---|
| 1 | **đã đóng — thành nợ có mã** `SAL-003-Q8` (`D-633`) | P2 | §15.1 Q8 "`check-feature-doc -WP14` exit 1 — BR-019/021/022 …; trả ở `W30-1` — `D-633`", `Open`, hạn trước release; máy vẫn exit 1 (ghi ở dòng "Máy") |
| 2 | **đã đóng** | P3 | §7.5 "Map HTTP (`D-626` (3), `D-632`)": `W28-2f` thêm `options.Map(OrderErrorCodes.CodKhongKhopVanDon, HttpStatusCode.Conflict)` + `TC-28` :927; khớp arch §6 :350, §7.2 :397 |
| 3 | **đã đóng** | P3 | đoạn Handler: `OrderPaymentStatusHandler` "**chỉ** là khuôn cấu trúc … **khác** nó: nuốt lỗi …"; "test kiến trúc **mới** (`SHP-003-arch.md` §2.1 …)" |
| 4 | **đã đóng** | P3 | hàng #5: log `Information` có `AdjustmentId`, `OrderId`, COD cũ/mới + audit ABP; `adjustmentId` chỉ cho dấu vết, 0 cột mới; chú thích chữ ký :679 |
| 5 | **đã đóng** | P3 | hàng #2 `Currency.TryFromCode(Order.Currency, out var tienDon)` false hoặc `Code` lệch ⇒ `0013`; cấm `FromCode`; hàng #4 `Money.Cua(Order.CodAmount.Value, tienDon).CompareTo(codCu)` — đo khớp code (mục graph) |
