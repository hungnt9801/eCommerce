# Review code `REP-002` — lát C/3 (FE, test, i18n, spec E2E) — 28/12/2026

VERDICT: CHANGES

- Phiên: N318, WP-32, W32-4 bước F5
- Diff: `git show bc322504 -- apps` và `git diff bc322504 HEAD -- apps test` (head `9649c977`)
- P1: 0 · P2: 1 · P3: 7
- Vì sao `CHANGES` khi không có P1: #1 là P2 chạm số tiền hiển thị và trái BR-REP-002-013. Đây là lỗi có từ trước `bc322504`, sửa nhỏ.
- Sửa #1 **trước** khi `qa` làm ảnh `#19`: `D-716` ①(4)(e) bắt làm lại ảnh nếu giao diện còn đổi.
- Không chạy build hay test; các số đo dưới đây đọc từ testplan và log CI.

## Lát c1 — mã màn (`bc322504`)

Đã đọc: `page.tsx`, `GrossMarginSection.tsx`, `GrossMarginView.tsx`, `RevenueFreshness.tsx`, `RevenueStats.tsx`, `RevenueTable.tsx`, `lib/report.ts`.
Đối chiếu `REP-002` §10, `REP-002-arch` §9.2, `D-714`.

| Mục | Kết quả |
|---|---|
| Quyền (`D-568`) | Đạt. Không có `Reports.GrossMargin` thì không dựng vùng và không gọi API; hỏi quyền hỏng thì coi như không có quyền. Server vẫn là chỗ chặn |
| Lỗi tách vùng | Đạt. Lỗi `gross-margin` nằm trong `ErrorState` của vùng, không ném lên trang |
| `null` ra `—`, `daTongHop = false` không ra `0` | Đạt ở vùng lãi gộp. Vùng doanh thu **không** đạt: #1 |
| Năm cờ, nhãn thiếu phí, "đang hiện n / tổng SKU", nhãn khi lọc SKU | Đạt, câu chữ khớp §10 |
| Cầu nối và mọi số tiền | Đạt. Lấy nguyên từ server, FE không tính lại |
| Số cũ | Đạt. Chỉ theo `isStale`, không có ngưỡng 900 trong FE |
| Phân trang và lọc SKU | Đạt. Lọc thì bỏ `skuPage`; đổi trang giữ các bộ lọc |
| Hợp đồng | Đạt. Kiểu lấy từ `schema.d.ts`, không khai tay |
| Vùng lãi gộp chỉ hiện khi `/revenue` tải được (nợ 7 của handover N317) | Chấp nhận. Arch chỉ đòi chiều ngược lại, và độ tươi của lãi gộp lấy từ `/revenue` (`D-714` (6)) |

## Lát c2 — test, i18n, spec E2E

| Mục | Kết quả |
|---|---|
| `TC-23` có bị nới không (`D-649` ①(3)) | **Không nới.** 15 s và 120 s giữ nguyên, không `retries`, không bỏ lượt, không bỏ qua phản hồi nào. `docXongTruocKhiRoiTrang()` thêm một đường **đỏ** mới (mạng không lặng trong 15 s) và làm nhiều body được quét hơn. Thông báo lỗi chỉ in phương thức, loại, `pathname` |
| `TC-23` có căn cứ để sửa không (`D-715` ①(4)) | Có. Tái hiện 6/60 và 7/60, sau sửa 0/60. `WEB-001-testplan.md` §9 ghi đúng rằng việc này là nguyên nhân trên CI mới là suy ra |
| `08-xuat-csv.spec.ts` | Chỉ bỏ một `import` thừa |
| Ca unit mới: `TC94_b…`, `TC04_doanh_thu_diem_thang…` | Đạt. Khẳng định số cụ thể; hai đối chứng âm ghi đủ `exit 1` rồi `exit 0` |
| `report-gross-margin.test.ts` | Phủ quyền, năm cờ, `null`, TC-79, TC-91 ⑦, TC-17, độ tươi. Hai chỗ hở: #6 |
| i18n | vi và en cùng bộ khoá ở phần mới; hai chuỗi cũ sai đã sửa đúng; không còn chỗ nào gọi khoá `moneyDefinitionFallback` đã xoá |
| Testplan trỏ tới ca có thật | Lấy mẫu 40 tên ca, thuộc 16 trong 17 BR có test (trừ BR-001): cả 40 đều tồn tại. Hàng BR-013 ghi "có", nhưng chưa ca nào phủ vùng doanh thu: #1 |
| Câu chữ bằng chứng (`D-715` ⑥, `D-716` ①(2)) | Đạt. `handover-n317.md`, bảng phiên và `07` đều ghi run đỏ ở bước 27; handover và bảng phiên ghi rõ chưa ai xem màn, cổng cục bộ chưa chạy; không có câu nào bị cấm. Khớp log CI: unit 6546, integration 638 + 602 + 20, E2E 8/8, so ảnh 93 đạt 1 trượt. Chưa đối chiếu: E2E `173/173`, Vitest `603/603`, `129075` pixel |

graph: `codegraph_explore "TaoDiem GetDoanhThuAsync DaTongHop BaoCaoDoanhThuDto RevenueTable daTongHop"` -> `GetDoanhThuAsync` (`ReportAppService.cs:62-117`) đặt `DaTongHop = dong.Count > 0` nhưng luôn trả đủ điểm do `TaoDiem` dựng với giá trị `0`; `RevenueReportPage` đưa thẳng các điểm đó vào `RevenueTable`

graph: `codegraph_explore "AddressPager getGrantedPermissions RevenueReportPage"` -> `AddressPager` dùng `router.push`, bỏ tham số rỗng; `getGrantedPermissions` trả tập rỗng khi gọi hỏng

## Phát hiện

| # | Mức | Vị trí | Vấn đề | Đường tới lỗi | Đề nghị sửa |
|---|---|---|---|---|---|
| 1 | P2 | `apps/admin-web/app/[business]/report/revenue/page.tsx:92` | **(F2 của `qa`) Khoảng chưa tổng hợp vẫn hiện doanh thu `0`, và CSV doanh thu xuất ra toàn số `0`.** Trái BR-REP-002-013 và §10. Bốn ô tổng đã đúng là `—`, còn biểu đồ, câu tóm tắt, bảng và CSV (`:105-112`) dùng thẳng các điểm `0` của server. Lỗi có từ trước `WP-32` | Mở khoảng `09/2026`: server trả `daTongHop=false` kèm 30 điểm `0`. Trang ghi *"Tổng doanh thu 0"* và bảng 30 dòng `0`, ngay dưới khối nói "không phải 0 đồng". Tệp CSV không có khối đó, nên người nhận tệp đọc thành doanh thu bằng 0. Phần CSV suy từ mã, chưa bấm thử. Không tìm thấy ca test nào dựng trang này với `daTongHop: false` | Khi `!daTongHop`: không dựng biểu đồ và bảng, đưa mảng rỗng cho CSV. Tối thiểu là `const diem = daTongHop ? (bc?.diem ?? []) : []`. Thêm ca có `daTongHop: false` **kèm các điểm `0`** như server thật, khẳng định trang không có số `0` và CSV không có dòng dữ liệu |
| 2 | P3 | `apps/admin-web/components/report/RevenueFilterForm.tsx:81` | **(F1 của `qa`) Bấm link chỉ đổi query có lúc không đổi màn.** Chưa xác nhận là lỗi sản phẩm: mới đo trên `next start` cục bộ, trong khi bản build dùng `output: standalone`. Có cả ở `order/manage`, nơi `WP-32` không đụng. Theo mô tả của `qa`, URL và nội dung cùng giữ nguyên nên số không bị gắn nhầm bộ lọc | Bấm *Bỏ lọc* hoặc *Mặc định 30 ngày*: màn giữ nguyên, người dùng phải tải lại trang. *Thử lại* cũng là link nên có thể bị theo, chưa đo | Không chặn `REP-002`. Đo lại trên bản standalone hoặc container Linux, và trên commit trước `bc322504`. Còn lỗi thì mở nợ P2 riêng cho cả Web Admin; đừng vá riêng màn này |
| 3 | P3 | `apps/admin-web/lib/report.ts:116` | Gom theo tháng thì nhãn *tạm tính* có thể sai: server trả `DenNgay` của điểm tháng là cuối tháng, kể cả khi khoảng đang xem dừng sớm hơn (`ReportAppService.cs:523-531`) | Hôm nay `28/12`, xem `01/11`–`10/12` theo tháng ở bảng doanh thu: điểm `2026-12` chỉ gồm các ngày đã qua mà vẫn ghi *(tạm tính)*. §10: chỉ điểm có ngày hôm nay mới mang nhãn | Gắn nhãn chỉ khi hôm nay cũng nằm trong khoảng `tu`–`den` đang xem. Thêm ca |
| 4 | P3 | `apps/admin-web/lib/report.ts:145` | CSV lãi gộp không mang cảnh báo nào của màn: không cột ghi chú, không nhãn *tạm tính*, không số đơn thiếu phí | Kỳ có 3/8 đơn thiếu phí ship: màn cảnh báo "lãi gộp đang cao hơn thật", tệp CSV chỉ còn con số cao hơn đó | Thêm cột *Ghi chú* như bảng trên màn, kèm nhãn thiếu phí và *tạm tính* của từng điểm |
| 5 | P3 | `apps/admin-web/lib/report.ts:160` | Cột *Tỷ lệ lãi gộp* trong CSV là tỷ số thô, dấu chấm thập phân, tới 16 chữ số | `11/2026` xuất `0.3684210526315789` trong khi màn ghi `36,84%`. Excel bản Việt có thể không đọc số này là số (chưa thử) | Xuất phần trăm đã làm tròn hai số lẻ, ghi `%` ở tiêu đề. Dấu thập phân thì sửa chung cho mọi CSV |
| 6 | P3 | `apps/admin-web/lib/report-gross-margin.test.ts:249` | Tên ca nói "cột lãi gộp `—`" nhưng thân ca không kiểm cột đó. Tham số `revenueLoi` (`:138`) không ca nào dùng | Ai đó đổi cột lãi gộp của hàng SKU sang `lineGrossMarginAmount` thì test vẫn xanh, trong khi `D-570` (4) đòi `—` | Thêm khẳng định ô lãi gộp của hàng SKU là `—`. Thêm ca `/revenue` hỏng hoặc bỏ tham số |
| 7 | P3 | `docs/tests/WEB-001-testplan.md:89` | Bằng chứng `TC-23` còn thiếu hai chỗ: `NC-LANG` đỏ ở lượt 1 nhưng xanh lại ở lượt 2; chưa chạy trọn `tools/e2e.ps1` sau khi sửa. Testplan đã ghi rõ cả hai | Lỗi chỉ hiện khi hai lượt chạy nối tiếp, hoặc chỉ trên Linux, sẽ tới lượt G6 mới thấy | Chạy `pwsh -File tools/e2e.ps1` một lần trước khi dispatch `W32-5`, ghi kết quả vào §9 |
| 8 | P3 | `bc322504` (+907 −31, 12 tệp) | Diff vượt mức khoảng 600 dòng. `D-716` đã ghi nhận và lát này đọc theo hai phần | Không gây lỗi; chỉ làm khó đọc | Không tách lại commit đã đẩy. Lần sau tách vùng tổng kỳ và vùng SKU |

## Chưa kiểm

- Trạng thái ⬜ ở `REP-002` §10 cho phần lãi gộp: đã là nợ 4 của handover N317, `ba` sửa.
- Ảnh `#19` và mask (`D-716` ①(4)) chưa làm nên chưa đọc được; cần `rev` xem lại `git diff --name-only` trên `__screenshots__/` khi có.
- Tiếng Anh, theme tối, màn hẹp: `qa` cũng chưa kiểm.
