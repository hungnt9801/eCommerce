# Doc review — SAL-006 Trả hàng / RMA và hoàn tiền (một phần / toàn bộ)

**VERDICT: DOC-OK** (vòng 7: 0 P1 · 0 P2 · 2 P3)

> 3 P2 và 5 P3 của vòng 6 đã đóng hết. Lượt sửa v1.12 không sinh lỗi mới về tiền, trạng thái hay khoá. Còn hai P3, không chặn ký.

| | |
|---|---|
| Tài liệu | `docs/features/sales/sal-006-tra-hang-rma-hoan-tien.md` (2865 dòng, v1.12) |
| Ngày · vòng | 23/12/2026 · vòng 7 (chỉ các hunk v1.11 → v1.12: `git diff -U0 cc47cff3 HEAD`, HEAD `d6dbad6b`) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | mọi hunk của diff trên + quanh hunk: dòng 200–280, 890–915, 1176–1213; `SAL-006-arch.md` vòng 4: mọi hunk + dòng 60–252, 255–325, 353–436, 560–656; `decisions.md` `D-534`, `D-650`…`D-657` |
| Máy | `check-feature-doc.ps1 -WP14` → exit 0 (16/16 heading, 23/23 BR có test, mục đối chiếu dòng 2830) · `check:mermaid` → 215 khối, 0 lỗi · `kiem-link-tai-lieu.ps1` → 1851 link + 4524 backtick, 0 chết |

graph: `codegraph_explore "OrderReturnService DuyetAsync OrdReturnHistory OccurredAtUtc … Dong"` → `DuyetAsync` ghi đúng một dòng `Lifecycle` sang `Approved` kèm giờ (`OrderReturnService.cs:164`); chỉ `Requested` mới duyệt được (`OrderReturn.cs:178`), nên mốc hạn ở §3.2 #4 là duy nhất. `Dong` chặn `Awaiting`/`PartiallyReceived` không xét cấu hình (`OrderReturn.cs:291`): khớp E11 mới.
graph: `codegraph_explore "PaymentRefund Reason max length … HoanTienAsync payments:refund lock"` → tên khoá ở §8.2 đúng (`PaymentAppService.cs:298`); khoá nhả khi method trả về: khớp AQ11.

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | Grep `lồng`, `hoàn tay vẫn`, `luôn được`, `chính sách yêu cầu`, `NotReturned`, `ReturnDeadlineDays` trên cả tệp: không còn câu cũ trái luật mới. So E11, §3.1 #6, BR-015, §6.2, §12, TC-21 | 0 phát hiện |
| D2 chéo tài liệu / code / D-xx | So với arch vòng 4: mốc hạn, trần số lần, thứ tự khoá, nhãn lát của TC-21/49/50/51/54/55/56, cờ worker, AQ11, AQ12: khớp. `D-656`, `D-657` giữ đủ vế | 0 phát hiện |
| D3 cơ chế thực thi | Mỗi luật mới hỏi "ca nào đỏ": mốc giờ duyệt có TC-55 (vii)(viii), đóng sớm có TC-21 (ii), khoá có TC-29. Cờ worker thì chưa có ca | 1 phát hiện (#1) |
| D4 SQL chạy được | Không có khối `sql`; v1.12 không đổi cột, CHECK hay index nào so với bản đã chạy ở vòng 6 | 0 phát hiện |
| D5 test/probe/tệp có thật | `OrderReturn.cs:286-293`, `PaymentAppService.cs:297`, `:298`, `:469-553`, `PaymentErrorCodes.cs:80`: đúng dòng. §14.1 vẫn 56 ca | 0 phát hiện |
| D6 nhãn tin cậy | Phần mới đều ghi "kế hoạch" + lát hoặc "chờ người ký G2" | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Guard mới ghi rõ sai thì làm gì; dòng "Có" ở §15.4 29, 31, 32 có nguồn và nhãn chờ ký; hàng `D-656`/`D-657` ở mục đối chiếu cập nhật đúng lát | 1 phát hiện (#2) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P3 | §11 hàng "Cờ `appsettings` mới" (dòng 871) | "Bật `GatewayRefundEnabled` thì phải bật luôn cờ này" chỉ là lời dặn. Bật cổng mà quên worker ⇒ phiếu `Unknown` không bao giờ được hỏi lại, hoàn tay lẫn qua cổng đều bị cấm. Cũng không có ca nào kiểm "cờ tắt ⇒ không đăng ký worker, có log". Hôm nay chưa xảy ra vì cấm bật cổng ở production | Thêm thành điều kiện thứ năm trước khi bật cổng (cùng SAL-006-arch §5.6). TC-51 thêm vế: cờ worker tắt ⇒ 0 worker, có log |
| 2 | P3 | §15.4 dòng 1 | "Shop không tích điểm đặt tỉ lệ 0" chỉ đúng khi DB chưa có luật điểm: seed bỏ qua nếu đã có luật còn hiệu lực (`LoyaltyProgramRuleDataSeedContributor.cs:60-66`), và chưa có màn sửa luật | Thêm vế: "đặt **trước** lần seed đầu; đã có luật thì phải sửa bằng script được duyệt" |

## Không kiểm được

- Không đọc lại phần không đổi từ v1.11 (theo lời gọi); kết luận các vòng trước cho phần đó giữ nguyên.
- Không chạy `dotnet test` (phần đổi chỉ là tài liệu).
- Số dòng `PayRefunds` chưa rõ kết quả và ba nhóm dữ liệu cũ của `AQ7` ở môi trường thật: chưa đếm.

## Vòng trước

<!-- Cột 2 KHÔNG phải "Mức": check-agent-artifact.ps1 đếm P1/P2 theo cột 2 của mọi bảng. Phát hiện còn mở phải chép lại vào bảng "Phát hiện". -->

Ghi chú kiểm chi tiết của vòng 1–6 nằm ở bản trước của tệp này trong git; ở đây chỉ giữ trạng thái từng mục.

### Vòng 6 (23/12/2026, v1.11 — kết luận lúc đó DOC-CHANGES, 0 P1 · 3 P2 · 5 P3)

| # vòng 6 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng — E11, §6.2, §3.1 #6, §12 cấm đóng bất kể cấu hình; TC-21 (ii) | P2 |
| 2 | đã đóng — ADR-12, BR-016, §8.2, F13, TC-29 chỉ cấm lồng hai khoá của Sales; bảng khoá có `payments:refund:*` | P2 |
| 3 | đã đóng — hàng riêng ở §12, thông điệp mới ở §6.2, AQ12 ở §15.1; hết câu "luôn được" | P2 |
| 4 | đã đóng — §11 dẫn bốn điều kiện, AQ11 ở §15.1 | P3 |
| 5 | đã đóng — Q22, §11 không cho shop tắt cờ | P3 |
| 6 | đã đóng — §10 ba hàng | P3 |
| 7 | đã đóng — arch §10.1 dẫn §15.4 (còn sót hai dòng mới, ghi ở báo cáo của arch) | P3 |
| 8 | đã đóng — AQ11: phần giữ khoá chặn phát hành | P3 |

### Vòng 5 (23/12/2026, v1.9 — kết luận lúc đó DOC-CHANGES, 0 P1 · 7 P2 · 6 P3)

| # vòng 5 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1–7 | đã đóng ở vòng 6 | P2 |
| 8–13 | đã đóng ở vòng 6 | P3 |

### Vòng 4 (18/12/2026, v1.8 — kết luận lúc đó DOC-OK, 0 P1 · 0 P2 · 5 P3)

| # vòng 4 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1–5 | đã đóng ở vòng 5 | P3 |

### Vòng 3 (21/11/2026, v1.7 — kết luận lúc đó DOC-OK, 0 P1 · 2 P2 · 5 P3)

| # vòng 3 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1–2 | đã đóng ở vòng 4 | P2 |
| 3–6 | đã đóng ở vòng 4 | P3 |
| 7 | đã đóng ở vòng 5 — `D-565` | P3 |

### Vòng 2 (21/11/2026, v1.6 — kết luận lúc đó DOC-CHANGES, 1 P1 · 3 P2 · 9 P3)

| # vòng 2 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 | đã đóng ở vòng 3 (`D-139`); phần đơn vị đếm đóng ở vòng 4 | P1 |
| 2 | đã đóng ở vòng 3 phần mã (`D-140`); phần HTTP đóng ở vòng 4 | P2 |
| 3 | đã đóng ở vòng 3 | P2 |
| 4 | đã đóng ở vòng 3 phần tài liệu; dòng đính chính đóng ở vòng 5 (`D-565`) | P2 |
| 5–13 | đã đóng ở vòng 3 (chỗ dẫn cũ của #6 đóng ở vòng 4) | P3 |

### Vòng 1 (v1.3 — trạng thái chốt ở vòng 2)

| # vòng 1 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1–3 | đã đóng ở vòng 2 | P1 |
| 4 | đóng ở vòng 3 phần mã; phần HTTP đóng ở vòng 4 | P2 |
| 5–13 | đã đóng ở vòng 2 | P2 |
| 14–24 | đã đóng ở vòng 2 | P3 |
