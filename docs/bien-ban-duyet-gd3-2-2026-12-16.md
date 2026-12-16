# Biên bản duyệt chuỗi gd3-2 — 4 mã code GĐ3 trước merge main

- Ngày: 16/12/2026 · Chuỗi `gd3-2` (`D-424`) · Căn cứ: `D-407`, `D-422`, `D-496`, `D-555`
- Đối chiếu: biên bản tạm duyệt [đợt A](bien-ban-tam-duyet-gd3-a-2026-11-22.md) (dòng 3–5) và [đợt B](bien-ban-tam-duyet-gd3-b-2026-11-24.md) (dòng 3)
- Merge `main` ≠ release: mọi điều kiện ở cột "Điều kiện còn giữ" vẫn chặn release.

| MÃ | Tài liệu | Kết luận | Điều kiện còn giữ (trước release) | Người ký | Ngày |
|---|---|---|---|---|---|
| ADDR-003 | [addr-003](features/address/addr-003-chuan-hoa-dia-chi-3-cap-2-cap.md) · [review](reviews/ADDR-003-review.md) | Đã duyệt | PII `freeText` do pháp chế quyết (R3-5, Q21) — chặn release; `D-468` giữ snapshot tới Q21 (`D-555`); nguồn file ĐVHC production (`D-93`, R3-7); P2 #13 job soát lại trước multi-tenant thật | NTH | 16/12/2026 |
| LOY-001 | [loy-001](features/loyalty/loy-001-diem-thuong.md) · [review](reviews/LOY-001-review.md) | Đã duyệt | Kế toán duyệt M4 `D-164`…`D-168`; Setting P1 `LOY-001-Q6`; P13 `reviewBefore = release`; CR POS `D-168` | NTH | 16/12/2026 |
| SHP-001 | [shp-001](features/shipping/shp-001-adapter-ghn-tinh-phi-van-don.md) · [review](reviews/SHP-001-review.md) | Đã duyệt | API production GHN cấm (M5); sandbox + OTP GHN (R3-2); `reason` huỷ + chống trùng `client_order_code` (R6) chưa xác minh; `Delivery = null` ⇒ `0107` tới `WEB-003`/`SAL-002`; TTL 300 s (`D-116`); `D-511` (a′) đã áp (`D-555`) | NTH | 16/12/2026 |
| SHP-002 | [shp-002](features/shipping/shp-002-webhook-trang-thai-van-don.md) · [review](reviews/SHP-002-review.md) | Đã duyệt | P10 endpoint webhook ẩn danh **để sang `gd3-3`** — merge với endpoint đóng (`D-555`); P4 ghi nhận doanh thu; kế toán duyệt `IsConfirmedByCarrier` (`D-550`); B1 (`D-552`); TC-27/TC-40 (`D-549`); payload GHN/GHTK thật | NTH | 16/12/2026 |
| WEB-001 | [web-001](features/web/web-001-ui-admin-khung-dang-nhap-phan-quyen.md) · [review](reviews/WEB-001-review.md) | Đã duyệt | Đã duyệt đặc tả ở hàng `W53-0n` (10/12/2026); `D-430` (grant `password` ở BFF) hết hạn khi bật PKCE, cấm production | NTH | 16/12/2026 |

Người duyệt: NTH — 16/12/2026