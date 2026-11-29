/**
 * **Static server Node built-in cho `packages/ui/storybook-static`** — story harness `UI-42` / `U42-3`.
 *
 * 🔒 KHÔNG thêm gói mới: dùng `node:http` + `node:fs` (built-in) để phục vụ build tĩnh Storybook.
 * Mục đích: `qa` mở story `Tokens/Catalog` (sáng/tối/compact) để chụp ảnh bằng Playwright — không
 * phụ thuộc `pnpm exec http-server` hay `storybook dev` (dev server không tất định về hash/HMR).
 *
 * Cách dùng: `node storybook-server.mjs` (mặc định PORT 6106) — Playwright `webServer` của
 * `playwright.story.config.ts` tự gọi. In `STORYBOOK_STATIC=<root>` ở stderr để chẩn đoán.
 */
import { createReadStream, existsSync, statSync } from "node:fs";
import { createServer } from "node:http";
import { dirname, extname, join, normalize, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const here = dirname(fileURLToPath(import.meta.url));
// support/ → visual(1) → e2e(2) → admin-web(3) → apps(4) → repo(5) → packages/ui/storybook-static
const ROOT = resolve(here, "..", "..", "..", "..", "..", "packages", "ui", "storybook-static");
const PORT = Number(process.env.STORY_PORT ?? 6106);

const MIME = {
  ".html": "text/html; charset=utf-8",
  ".js": "text/javascript; charset=utf-8",
  ".mjs": "text/javascript; charset=utf-8",
  ".css": "text/css; charset=utf-8",
  ".json": "application/json; charset=utf-8",
  ".svg": "image/svg+xml",
  ".png": "image/png",
  ".jpg": "image/jpeg",
  ".jpeg": "image/jpeg",
  ".gif": "image/gif",
  ".webp": "image/webp",
  ".woff": "font/woff",
  ".woff2": "font/woff2",
  ".ttf": "font/ttf",
  ".otf": "font/otf",
  ".map": "application/json; charset=utf-8",
  ".ico": "image/x-icon",
  ".txt": "text/plain; charset=utf-8",
};

if (!existsSync(ROOT)) {
  console.error(`[storybook-server] THIẾU build tĩnh: ${ROOT} — chạy "pnpm --filter @ecommerce/ui build-storybook" trước.`);
  process.exit(1);
}

console.error(`[storybook-server] STORYBOOK_STATIC=${ROOT} · PORT=${PORT}`);

const server = createServer((req, res) => {
  const urlPath = decodeURIComponent((req.url ?? "/").split("?")[0]);
  // Chặn path traversal: chuẩn hoá tương đối rồi ghép vào ROOT, kiểm tiền tố.
  const safeRel = normalize(urlPath).replace(/^(\.\.(\/|\\|$))+/, "");
  let filePath = join(ROOT, safeRel);

  if (!filePath.startsWith(ROOT)) {
    res.writeHead(403).end("forbidden");
    return;
  }

  if (existsSync(filePath) && statSync(filePath).isDirectory()) {
    filePath = join(filePath, "index.html");
  }

  if (!existsSync(filePath)) {
    // SPA fallback nhẹ: 404 rõ ràng (không phục vụ ảnh giả).
    res.writeHead(404, { "content-type": "text/plain; charset=utf-8" }).end(`not found: ${urlPath}`);
    return;
  }

  const ext = extname(filePath).toLowerCase();
  res.writeHead(200, {
    "content-type": MIME[ext] ?? "application/octet-stream",
    // Storybook hash assets bất biến; index.html/iframe.html phải tươi để đọc đúng index.json.
    "cache-control": ext === ".html" ? "no-store" : "public, max-age=31536000, immutable",
  });
  createReadStream(filePath).pipe(res);
});

server.listen(PORT, () => {
  console.error(`[storybook-server] listening http://localhost:${PORT}`);
});
