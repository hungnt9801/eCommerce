# UI-47 — Việc ngoài phạm vi hàng `U47-1` (ghi nhận, không làm)

- **Ngày:** 01/12/2026 · **Vai:** `ux` (phiên N154, hàng `U47-1`, chuỗi `ui-1`) · **Đặc tả:** [`docs/ui/07-shell-thi-diem.md`](../ui/07-shell-thi-diem.md)
- **Căn cứ:** hàng `U47-1` chỉ giao shell (Topbar 52px, BusinessSwitcher, tìm kiếm + CommandPalette `Ctrl+K`, menu người dùng theme/ngôn ngữ/mật độ;
  Sidebar 2 cấp ~256px thu gọn) + `PermissionGate`/skip-link + ánh xạ 6 màn kho. Các mục dưới **thấy trong** `04-web-admin-nextjs.md`/`01`/`00b`
  nhưng **không** thuộc hàng ⇒ ghi lại cho WP sau, **không** đưa vào đặc tả `07`.

| # | Việc | Nguồn | Vì sao ngoài phạm vi | Đề xuất WP |
|---|---|---|---|---|
| 1 | **Thông báo (badge)** + **trợ giúp** trên Topbar | `04` §4.3 ("Phải: thông báo (badge), trợ giúp, avatar + menu") | Hàng `U47-1` chỉ ghi "menu người dùng"; không có màn thông báo/trợ giúp trong lộ trình | `WP-48` (thông báo) / sau |
| 2 | **Hồ sơ + đổi mật khẩu** trong menu người dùng | `04` §4.3 | Không có màn `/profile`; hàng chỉ ghi theme/ngôn ngữ/mật độ + đăng xuất | sau `WP-50` (cần màn hồ sơ) |
| 3 | **Tìm dữ liệu** trong CommandPalette (SP/đơn/KH) | `04` §4.3 | Cần endpoint tìm + debounce + quyền; hàng là shell, chưa có màn tìm | `WP-49`/sau (`07` §1.5 Q3) |
| 4 | **Danh sách nhiều doanh nghiệp** (nạp động) cho `BusinessSwitcher` | `04` §4.3; `07` §1.5 Q2 | Hiện app chỉ có `business` từ URL; chưa có API danh sách DN trong phạm vi | khi có API DN (BE) |
| 5 | **Công tắc ngôn ngữ** trong app (ghi cookie `NEXT_LOCALE`) | `03-i18n.md` §4; hàng `U47-1` ghi "ngôn ngữ" nhưng `D-346` nói chỉ Storybook | Mâu thuẫn cần `D-xx` (`07` §1.5 Q1) | sau khi `decider` chốt |
| 6 | **Thay `<Can>` ở 7 chỗ P-14 của màn WP-48** (promotion/notifications) nếu ORCH muốn tách khỏi `U47-2` | `00-kiem-ke.md` P-14 | Đặc tả `07` đưa vào `U47-2` (nhỏ, 0 đổi hành vi); nếu `fe` muốn giữ `U47-2` thuần shell ⇒ dời sang `U48` | `WP-48` |
| 7 | **Bỏ `.nh-*`** / bật theme tối app-wide | `D-344` P2-#1 | Cố định tới `WP-51` | `WP-51` |

> Không mục nào ở trên được coi là "đã làm" ở `U47-1`. Nếu ORCH muốn đưa mục nào vào `WP-47` ⇒ cập nhật hàng bảng phiên trước khi làm.
