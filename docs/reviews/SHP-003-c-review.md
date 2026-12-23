# Review code `SHP-003` — lát C/3: Web Admin — 23/12/2026

- Nhánh: `feat/gd3-wp28-cod` · base `15434a72` · head `6bbda497`
- Diff lát C: 19 tệp, +2.780 dòng không kể 2 tệp sinh của `packages/api-client` (mã sản phẩm +1.434, `messages` +354, test +992). Vượt mốc ~600, đã ghi ở `handover-n291.md` §1
- SRS: `docs/features/shipping/shp-003-cod-thu-ho-doi-cod.md` §9, §10, §12, "Trạng thái triển khai" · `D-643`, `D-644`
- Ngoài lát, chỉ đọc để đối chiếu: `ShipmentCodAdjuster.cs`, `ShipmentCodProviderStep.cs`, `app/api/proxy/[...path]/route.ts`, `packages/ui` (`Dialog`, `MoneyInput`, `FormField`), `playwright.config.ts`
- Cách kiểm: đọc code. Lượt này **không** chạy Vitest, Playwright hay build (hook của vai chặn `pnpm`); số "xanh" là số của `qa`, chưa đo lại
- `graph: codegraph_explore "CodActions gui guiYeuCau goiGhi khoaLoiCod ShipmentCodAdjuster FindReplayAsync ShipmentCodProviderStep"` → `CodView → CodActions → KhoiLoiCod → khoaLoiCod`; `FindReplayAsync` ném `Messaging:0001` khi cùng khoá mà khác nội dung, ở mọi trạng thái của dòng cũ. `gitnexus context CodActions` → chưa có trong chỉ mục

## Đã kiểm

| Nhóm | Kết quả |
|---|---|
| Chống bấm lặp | Cờ `useRef` + `disabled` chung cho mọi nút ghi; cờ đặt trước `await`, nhả trong `finally`. Hộp thoại không đóng được khi đang gọi |
| `RequestKey` | Sinh khi mở form, giữ khi bấm lại, đi trong body (D6). Đường sửa số sau khi hãng từ chối: **lỗi #1** |
| OTP | Chỉ trong body của `verify`; xoá khỏi state trước lời gọi, khi đóng hộp và khi mở lại; không vào URL, storage hay log. Route BFF chuyển tiếp nguyên văn, không ghi log |
| Quyền | Từng nút theo đúng quyền §9; `CloseUnknown` tách riêng (`D-562`); thiếu `.Cod.View` ⇒ 0 lời gọi. Server vẫn kiểm (`[Authorize]` ở method ghi) |
| Loading / empty / error | Đủ ở khối COD và màn lệch; lỗi lịch sử không che số tiền; có mã lỗi + mã tra cứu + thử lại |
| Tiền | `vi-VN`, 0 số thập phân; chênh lệch tính bằng `BigInt`, chỉ để hiển thị; ô nhập chặn số lẻ, số âm, quá 15 chữ số |
| Hợp đồng | Route, enum trạng thái (9), kết quả đối soát (6), sổ COD (5) khớp `schema.d.ts`; lịch sử server sắp mới trước nên câu "yêu cầu mới nhất" đúng |
| `D-643`, `D-644` | Đúng bản ghi; tra tối đa 20 vận đơn, lỗi đọc không sập bảng; hai chuỗi `codNote` đúng câu đã chốt |
| Test | E2E đếm lời gọi ghi tới API giả, qua BFF thật: đo đúng điều tên ca nói, trừ mục #7. Có 7 negative control đỏ→xanh cho `CodActions.tsx`. Một ca có đua thời gian: **lỗi #2** |

## Phát hiện

| # | Mức | Vị trí | Phát hiện | Bằng chứng | Khuyến nghị |
|---|---|---|---|---|---|
| 1 | P2 | `apps/admin-web/components/shipping/CodActions.tsx:155,182-185,215` · `messages/vi.json:1885,1893` · `messages/en.json:1885,1893` | Hãng từ chối số tiền (`0308`) thì form vẫn mở với khoá cũ. Người dùng sửa số rồi gửi lại ⇒ `Messaging:0001`, màn báo "cần điều tra thủ công". Gửi lại bao nhiêu lần cũng vậy, tới khi đóng và mở lại form; không chỗ nào nói điều đó | Xem "Đường tới lỗi #1" | Xem "Đề nghị #1" |
| 2 | P2 | `apps/admin-web/e2e/tests/11-cod-thu-ho.spec.ts:141-148` | Ca `RequestKey` nhấn `Escape` khi lời gọi thứ hai có thể chưa xong ⇒ phím bị nuốt, hộp không đóng, ca đỏ. CI có `retries: 1` nên lỗi hiện dưới dạng "flaky" | Xem "Đường tới lỗi #2" | Sau khi `api.ghi.length` bằng 2, thêm `await expect(nut).toBeEnabled()` rồi mới nhấn `Escape` |
| 3 | P3 | `CodActions.tsx:52` · `messages/vi.json:1872` | API đứt giữa chừng ⇒ route BFF ném, trả `500` không có mã ⇒ màn khẳng định "Không thực hiện được thao tác tiền thu hộ", trong khi lệnh có thể đã tới hãng. Câu cho mất mạng (`errors.network`) nói đúng: tải lại để xem | `route.ts` không bắt lỗi `fetch`; `goiGhi` trả `maLoi: null, status: 500` | `status >= 500` không có mã ⇒ dùng câu "chưa rõ kết quả, tải lại để xem trạng thái" |
| 4 | P3 | `CodActions.tsx:365-404` · `messages/vi.json:1880` | OTP quá hạn: server đóng yêu cầu (`OtpExpired`), nhưng hộp OTP vẫn mở, nút vẫn bấm được và chỉ báo "không đúng hoặc đã hết hiệu lực". §12: muốn tiếp phải tạo yêu cầu mới. Chỉ `0306` khoá nút | `ExpireOtpAsync` ném `0303`; sau `router.refresh()` `open` là `null` nhưng `hop` không đổi | Khi hộp OTP đang mở mà `open` không còn là `dich`: khoá nút, báo tạo yêu cầu mới |
| 5 | P3 | `CodActions.tsx:411-424` | Bấm **Từ chối** thì vòng xoay "Đang gửi…" hiện trên nút **Duyệt**. Dễ làm người duyệt tưởng đã duyệt nhầm một yêu cầu tiền | `loading={dangGoi}` chỉ có ở nút duyệt | Nhớ thao tác đang chạy, đặt `loading` đúng nút |
| 6 | P3 | `CodActions.tsx:246-262,388-401` | Bốn hộp thoại không truyền `description`: trình đọc màn hình chỉ đọc tiêu đề, bỏ qua "được ghi audit" và "OTP gửi tới điện thoại tài khoản hãng". Ô OTP không nằm trong `<form>` nên Enter không gửi | `Dialog.tsx:182-184`; các hộp thoại khác của app có `description` | Đưa câu chính vào `description`; bọc ô OTP trong `<form onSubmit>` đi qua `guiMaOtp` |
| 7 | P3 | `11-cod-thu-ho.spec.ts:172,210-211,229` | Ca OTP không quét log BFF dù `api.log()` có sẵn, nên không bắt được trường hợp ai đó thêm log body vào route. Ca `0302` giả lập `409`, §12 ghi `400` | Đọc spec | Thêm `expect(api.log()).not.toContain(OTP)`; đổi `409` thành `400` |
| 8 | P3 | `apps/admin-web/app/[business]/shipping/discrepancies/page.tsx:40` | Mở màn chỉ thấy "Lệch số tiền"; dòng "Hãng chưa áp số mới" và "Chưa rõ kết quả" không hiện và không có dấu hiệu nào ⇒ kế toán có thể thấy bảng rỗng dù còn dòng chưa xử lý | Mặc định `LOAI_LECH_COD[0]`, API lọc một loại mỗi lần | Khi rỗng, nói rõ đang lọc loại nào và còn hai loại khác; lọc nhiều loại thì gom vào CR của `D-643` |
| 9 | P3 | `apps/admin-web/e2e/support/api-gia-cod.ts:169` | `COD_E2E_DEV=1` chạy `next dev` trên cùng thư mục `.next` với bản build ⇒ lượt `pnpm e2e` sau đó có thể chạy trên bản build đã bị ghi đè. Không ảnh hưởng CI (không đặt biến này) | Không đặt thư mục build riêng. **Chưa tái hiện** | Ghi vào chú thích: chạy lại `pnpm build` sau khi dùng |

### Đường tới lỗi #1

1. Mở form ⇒ khoá `K`. Nhập số vượt giới hạn của hãng, gửi.
2. BE ghi dòng với khoá `K`, gọi hãng, hãng trả `AmountInvalid` ⇒ yêu cầu `Failed`, ném `0308` (`ShipmentCodProviderStep.cs`, `CloseAsync`; đúng §12).
3. `gui()` giữ form mở và hiện "…vượt giới hạn của hãng". Người dùng sửa số ngay tại đó, gửi: vẫn khoá `K`, nội dung khác.
4. `FindReplayAsync` (`ShipmentCodAdjuster.cs:196-202`) thấy dòng cũ khác nội dung ⇒ `Messaging:0001`.

Cùng kết cục khi mất phản hồi ở lần gửi đầu (dòng đã ghi) rồi người dùng đổi số hoặc lý do.

Không sai tiền: server chặn đúng. Lỗi là màn chỉ sai việc cần làm trên một luồng bình thường. Hôm nay chưa tới được, vì chưa có adapter COD nên mọi lần gửi dừng ở `0101`. Bản ghi nợ ở `handover-n291` §5 không có mục này.

### Đề nghị #1

- Sửa chữ, không đổi hợp đồng: thêm vào `S0308` và `M0001` (vi, en) câu "Đóng hộp thoại và mở lại để gửi số mới", cùng khuôn với `S0302` và `S0315` đang có.
- Không tự sinh khoá mới khi gửi lại: trái §10/D6, và khi mất phản hồi sẽ bỏ mất chống trùng.
- Thêm một ca e2e: `0308` ⇒ hộp lỗi có câu hướng dẫn đó.

### Đường tới lỗi #2

`api-gia-cod.ts:145` ghi lời gọi vào `ghi` **trước** khi trả lời. `expect.poll` có thể thấy `ghi.length === 2` khi phản hồi còn đang qua BFF về trình duyệt. Lúc đó `dangGoi` là `true`, `dismissible` là `false`, `Dialog.tsx:141-146` chặn `Escape`. Phím chỉ nhấn một lần ⇒ `toBeHidden` chờ hết 15 giây rồi đỏ.

Suy ra từ code, chưa tái hiện; `--repeat-each=3` xanh 27/27 của `qa` không loại trừ được, vì khe chỉ dài bằng một lượt phản hồi. Máy CI chậm hơn thì khe rộng hơn.

## Còn chưa đo

- Ảnh chuẩn và axe: menu và tab "Vận đơn" đã đổi, testplan hoãn sang `W28-5`/G6.
- `pnpm build` trên Linux (nợ của `N291`).

## Kết luận

P1 = 0. `CHANGES` vì #1 là P2 chạm luồng idempotency (`.claude/agents/rev.md` §6). Cần sửa trước khi đóng lát: #1 (bốn chuỗi) và #2 (một dòng). Các mục P3 không chặn.

VERDICT: CHANGES
