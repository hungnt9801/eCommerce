import { preload } from "react-dom";

/**
 * Preload hai tệp Inter dùng ngay ở lần vẽ đầu (`latin`, `vietnamese`) — `D-593` (2), thay phần
 * `<link rel="preload">` mà `next/font` từng tự sinh.
 *
 * `new URL("./x.woff2", import.meta.url)` là asset của webpack: Next cấu hình chung cho mọi bản biên dịch
 * `static/media/[name].[hash:8][ext]`, `publicPath` = `/_next/` và `url: "relative"` ⇒ chuỗi ra **đúng bằng**
 * `url()` trong CSS sinh từ `inter.css` (lệch một ký tự là trình duyệt tải thừa bản thứ hai).
 * Đối số của `new URL` phải là chuỗi viết thẳng, không ghép từ biến, thì webpack mới nhận ra.
 *
 * `crossOrigin` bắt buộc dù cùng origin: font luôn được tải ở chế độ CORS.
 */
export function preloadInter(): void {
  const tep = [
    new URL("./inter-latin.woff2", import.meta.url),
    new URL("./inter-vietnamese.woff2", import.meta.url),
  ];
  for (const url of tep) {
    preload(url.toString(), { as: "font", type: "font/woff2", crossOrigin: "anonymous" });
  }
}
