# Doc review — «REP-002» «Báo cáo doanh thu và lãi gộp»

**VERDICT: DOC-OK**

| | |
|---|---|
| Tài liệu | `docs/features/reporting/rep-002-bao-cao-doanh-thu-lai-gop.md` (**v0.20**, 1353 dòng), `docs/features/reporting/REP-002-arch.md` (**v0.8**, 961 dòng). v0.20 và v0.8 là bản làm việc chưa commit |
| Ngày · vòng | 27/12/2026 · **vòng 12** — kiểm nhanh phần đổi SRS v0.18 → v0.20, `REP-002-arch` v0.6 → v0.8, sau khi lát 2d2a, 2d2b, 2g đã commit (`W32-2`, phiên N315) |
| Người kiểm | agent `docrev` (ngữ cảnh sạch) |
| Đã đọc | Diff của hai tệp (`ee4498a3` và phần chưa commit). SRS nguyên văn: 312–328. Arch nguyên văn: 325–366, 523–558, 600–626, 672–702, 716–760. `D-707`…`D-710` nguyên văn. Phần không đổi chỉ `Grep` |
| Máy | `check-feature-doc.ps1 -WP14` trên `rep-002` → ĐẠT (16/16 heading, 18/18 BR có test) · `kiem-link-tai-lieu.ps1` → PASS, 0 tham chiếu chết · `check:mermaid` không chạy: phần đổi không có khối Mermaid |

Kết quả: **0 P1 · 1 P2 · 7 P3**. Phần đổi khớp code ở HEAD. Nên sửa #1 trước khi dùng runbook. Ngoài phần đổi có một lỗ hổng của code cần `decider`, xem mục "Việc ngoài phần đổi".

## Trả lời các điểm được hỏi

| Điểm | Kết luận |
|---|---|
| `D-707`, nhánh `GiuOMo` | **Khớp code** (`XepNgayGhiNhan.cs:62-66`): ghi và đối chiếu cùng qua `BaoDongNgay.Xep`; chỉ đường ghi log `Warning`, và chỉ khi có đơn |
| `D-708`, hai câu `DinhNghiaTien` | **Khớp nguyên văn** giữa SRS §11 và `ReportingConsts.cs:13-25`; một hàm chọn, dùng ở cả ba chỗ |
| `D-709`, mốc trống | **Khớp** (`AggDailySales.cs:178-201`): ngưỡng `hôm nay − 30` lấy từ hằng, đã có mốc thì luật không đổi. TC-94 (d) có cả ca unit lẫn PostgreSQL |
| `D-710`, chưa có mốc mà kỳ gần đây đã chốt | **Khớp**: `ChonNgayDuocGhi` ném `0011` cho ngày bắt buộc. Lý do "gọi tay không gỡ được" đúng. Thiếu một điều kiện: #2 |
| `asOfUtc`, `isStale` cùng `null` | **Khớp** (`ReportAppService.cs:388-404`). Nguồn có mốc nhưng chưa có lượt nào chạy tới hôm nay cũng ra `null` |
| Nhịp job 1–1440 | **Khớp** (`ReportingSettingDefinitionProvider.cs:38-42`). Khoá cũ không còn trong code và `appsettings.json` |
| Số dòng, mã commit ở §9.1 và "Trạng thái triển khai" | **Đúng.** Cộng lại từ `git show --numstat`: 2d2a 164 + 491, 2d2b 242 + 1263, 2g 257 + 589 |
| Runbook "chốt kỳ có ngày cuối ở tương lai hoặc là hôm nay" | Nguyên nhân mô tả đúng với code. Cách gỡ chưa đủ: #1 |

## Đã kiểm

| Nhóm | Cách kiểm | Kết quả |
|---|---|---|
| D1 tự mâu thuẫn | `Grep` `asOfUtc`, `isStale`, `NhipJobPhut` trong SRS; so arch §5.3, §5.7, §7.4, §10 K9 với nhau | 2 P3 (#3, #6) |
| D2 chéo tài liệu / code / D-xx | `D-707`…`D-710` so từng ý; đọc code job, mốc, xếp ngày, bộ nạp, chốt kỳ, Setting; `Grep` khoá cũ trong toàn repo | 2 P3 (#4, #8) |
| D3 cơ chế thực thi | Mô phỏng hai hàng runbook mới theo `XacDinhTuDong`, `ChonNgayDuocGhi`, `GhiNhanKhoang`, `ChupAnhTonKhoAsync`: ngày cuối ở tương lai, ngày cuối là hôm nay, cờ tắt, tồn kho rỗng | #1; 2 P3 (#2, #7) |
| D4 SQL chạy được | Phần đổi không có khối `sql`/`powershell`/`bash` | 0 phát hiện |
| D5 test/probe/tệp có thật | `Grep` tên ca TC-35, 43, 93, 94, 99 trong `test/**`: có đủ, TC-99 ⑭ có ở integration. Các vị trí `file:dòng` mới của v0.20 đúng | 0 phát hiện |
| D6 nhãn tin cậy | Mục "Trạng thái triển khai" ghi rõ chưa qua `rev`, chưa đo bốn câu liệt kê tenant. Hàng runbook mới ghi "suy từ code, chưa đo" | 0 phát hiện |
| D7 14 quy tắc + đối chiếu Nhanh | Phần đổi: giá trị sai thì làm gì, tên khoá phân tán, cách vận hành. Mục đối chiếu Nhanh còn ở :1222 | 1 P3 (#5) |

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đề nghị |
|---|---|---|---|---|
| 1 | P2 | Arch §7.4 :697 | **Làm đúng cách gỡ này vẫn có thể để lại một ngày thiếu doanh thu, không có lỗi báo ra.** Ví dụ: job đã chạy ngày D, 10:00 chốt kỳ có ngày cuối là D hoặc sau D. Phần còn lại của ngày D bị bỏ qua, mốc vẫn là D. Tới D+5 mới mở lại kỳ: lượt tự động chạy từ `min(mốc + 1, hôm nay − 2)` = D+1 (`KhoangTongHop.cs`, `XacDinhTuDong`), nên ngày D không được tính lại. Chứng từ sau 10:00 ngày D vắng khỏi báo cáo. Chỉ lộ khi chốt lại kỳ (`0014`); cờ tắt thì không chốt được nên không ai thấy. Suy từ code, chưa đo. | Sửa câu "Gỡ như hàng trên": mở lại kỳ, **rebuild `DoanhThu` từ ngày chốt nhầm (ngày của mốc) tới hôm nay**, chờ một lượt job thành công, chốt lại sau khi kỳ kết thúc. |
| 2 | P3 | Arch §7.4 :696-697; SRS §4.2 :325 | "Chốt lại" chỉ làm được khi cờ `Reporting:DonHangTheoMocGiao` bật. Production đang để cờ tắt, nên mở lại kỳ rồi thì nhận `0021` cho tới khi bật cờ. Hai hàng mới và câu ở SRS không nhắc. | Thêm vào ba chỗ: "cờ tắt thì chưa chốt lại được (`0021`)". |
| 3 | P3 | Arch §5.7 :525, :534, :538; §5.4 :478 | Đầu tệp nói §5.7 đã khớp code 2g, nhưng mục này vẫn tả code cũ là hiện tại: "Hiện trạng: worker chạy một lượt ở ngữ cảnh host", "Khoá toàn cục như hôm nay", `GhiNhanKhoang` "không xét `denNgay`". §10 K9 lại ghi đã sửa. `ReportAppService.cs:74`, `:103`, `:249` nay là `:79`, `:110`, `:256`. | Đổi "Hiện trạng" thành "Trước lát 2g", thêm "đã làm ở `4218e79e`" vào hàng "Mốc trống", cập nhật ba số dòng. |
| 4 | P3 | SRS §11 :895 ↔ `docs/ops/REP-001-deploy.md:45`, `:79` | Tài liệu vận hành vẫn bảo đặt `Reporting:NhipJobPhut` trong `.env`, mặc định 15, `<= 0` thì về 15. Từ 2g khoá đó không được đọc: người vận hành đặt nhịp mà không có tác dụng, cũng không có lỗi. | Sửa hai hàng đó theo §11, muộn nhất ở `W32-5`. |
| 5 | P3 | SRS §11 :895 | "Không cần khởi động lại" chỉ đúng khi đổi Setting trong DB hoặc tệp cấu hình có nạp lại. Đặt `Settings:Reporting.NhipJobPhut` bằng biến môi trường, cách repo đang triển khai, thì phải khởi động lại Host. | Thêm: "đặt qua biến môi trường thì phải khởi động lại Host". |
| 6 | P3 | SRS §14.1 TC-43 :1042 ↔ §6.2 :677 | §6.2 nay nói **một trong hai** nguồn chưa có lượt nào thì cả hai trường `null`. TC-43 vẫn chỉ ghi "chưa có lượt nào". Code đã có ca đúng (`TC43_con_nguon_chua_co_luot__ca_hai_null`), chỉ SRS chưa ghi. | Sửa vế đầu TC-43: "chưa có lượt nào, hoặc một trong hai nguồn chưa có ⇒ cả hai `null`". |
| 7 | P3 | Arch §7.4 :697 | "Riêng ngày đã chạy job rồi mới chốt: không lỗi" sai khi tồn kho rỗng. Chụp ra 0 dòng thì mốc `TonKho` không tiến, lượt sau chụp lại và `ChupAnhTonKhoAsync` ném `0011` trước khi đếm (`TongHopBaoCaoService.cs:165-182`, `:695`). | Thêm "trừ khi chưa có dòng tồn kho nào: ảnh tồn chụp lại mỗi nhịp và vẫn ném `0011`". |
| 8 | P3 | SRS §13, hàng `D-707` (v0.19) | SRS ghi trường log là `Ngay`, code ghi `NgayGiuOMo` (`TongHopBaoCaoService.cs:468`). Lọc log theo tên trong SRS sẽ không ra dòng nào. | Đổi `Ngay` thành `NgayGiuOMo` ở §13. |

## Việc ngoài phần đổi (không tính phát hiện)

- **Job ngừng từ 3 ngày trở lên thì ngày của mốc bị thiếu doanh thu.** Mốc = D nghĩa là đã chạy *trong* ngày D, chưa chắc đã đủ ngày D. Job chết lúc 10:00 ngày D, sống lại ở D+3: khoảng tự động bắt đầu từ D+1, chứng từ từ 10:00 tới hết ngày D không vào báo cáo và không có lỗi. TC-94 (b) chỉ đòi các ngày sau mốc nên vẫn xanh. `LookbackNgay = 1` thì phần sau lượt cuối của mỗi ngày cũng bị sót. Đây là gốc của #1. Suy từ code, chưa đo. **Hỏi `decider`** trước khi đóng `W32-2`; hướng sửa: lượt tự động luôn gồm cả ngày của mốc, xếp là ngày đọc lại.
- Nhãn ⬜ và "as-built" cũ trong thân SRS đã có câu dẫn ở mục "Trạng thái triển khai". Đủ dùng tới khi đóng `W32-2`.

## Vòng trước (vòng 11, 27/12/2026: 0 P1, 1 P2, 3 P3)

<!-- Cột 2 KHÔNG phải "Mức". -->

| # vòng 11 | Trạng thái | Mức lúc đó |
|---|---|---|
| 1 (tắt cờ sau khi chốt kỳ thì cả lượt ném `0011`) | **đã đóng** — `D-707`, BR-017, §12, §13, arch §5.4, §7.4; code `a95052f1`; TC-99 ⑫ ⑬ ⑭ | P2 |
| 2 (chế độ cờ tắt gần như mất test) | **đã đóng** — arch §9.1 hàng 2d2b, §10 K5 | P3 |
| 3 (câu cờ bật sai với kỳ đã chốt cũ) | **đã đóng** — `D-708`, §11, `ReportingConsts.cs:18-25` | P3 |
| 4 (rebuild log theo ngày hay theo lượt) | **đã đóng** — SRS §13 | P3 |

Nguyên văn vòng 11: `git show ffd39434:docs/reviews/REP-002-docreview.md`. Vòng 8, 9, 10: `git show c993fd31:docs/reviews/REP-002-docreview.md`.

## Nguồn đồ thị đã dùng

- `graph: mcp__codegraph__codegraph_explore "ReportingAggregationWorker TongHopBaoCaoService NhipJobPhut StaleSeconds AsOfUtc IsStale MocTrong"` → nhịp đọc ở ngữ cảnh host cuối mỗi lượt (`:152-168`); danh sách tenant lấy từ bốn bảng (`:223-241`); Setting nhịp job không có phạm vi tenant.
- `graph: mcp__codegraph__codegraph_explore "ClosePeriodAsync ReportAdminAppService ReportingLockKeys TongHopTheoTenant ReportingConsts DinhNghiaTheoCo KhongChotKhiTatCo ReopenPeriodAsync"` → `0021` đứng sau nhánh `AlreadyClosed` (`:225-237`); mở kỳ không xét cờ; khoá host giữ nguyên `report:tong-hop`.
- `graph: mcp__codegraph__codegraph_explore "XepNgayGhiNhan Tinh GiuOMo MocVanDon TuNgayTao BaoDongNgay Xep NapDonMamAsync DemDonGiaoKhongVanDonAsync"` → nhánh `GiuOMo` ở `XepNgayGhiNhan.cs:62-66`; đơn mầm lấy theo mốc giao hoặc lúc xác nhận.

## Không kiểm được

- Không chạy build, test hay SQL (cổng đang chạy nền). #1, #7 và lỗ hổng ở "Việc ngoài phần đổi" suy từ đọc code, chưa tái hiện.
- Không đọc toàn văn hai tệp; phạm vi được giao là phần đổi.
