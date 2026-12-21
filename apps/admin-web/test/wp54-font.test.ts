import { execFileSync } from "node:child_process";
import { existsSync, readdirSync, readFileSync } from "node:fs";
import path from "node:path";
import ts from "typescript";
import { preload } from "react-dom";
import { describe, expect, it, vi } from "vitest";
import { preloadInter } from "@/app/fonts/preload-inter";

vi.mock("react-dom", () => ({ preload: vi.fn() }));

/**
 * **`WP-54` — hai ca máy của `D-593`** (`R-WP54-13` = `BR-13`):
 * (a) Inter tự host: nguồn không còn `next/font/google`, `fonts.googleapis`, `fonts.gstatic` (và `.next` nếu đã build);
 * (b) `D-593` (c): trọng số chữ chỉ 300/400/500/600/700 hoặc `normal`/`bold`/`bolder`/`lighter`. Inter giờ là **một dải
 *     biến thiên** `300 700` nên giá trị trung gian (450, 550…) sẽ render khác 5 mặt tĩnh cũ.
 *
 * Từ khoá toàn cục `inherit`/`initial`/`unset`/`revert` cũng được nhận: chúng không đưa vào giá trị mới.
 * Chú thích không tính (`fonts/inter.css` và `fonts/README.md` nhắc Google có chủ đích).
 */
const WEB = path.resolve(__dirname, "..");
const UI_SRC = path.resolve(WEB, "../../packages/ui/src");

const GOOGLE = /next\/font\/google|fonts\.googleapis|fonts\.gstatic/;
const TRONG_SO = new Set(["300", "400", "500", "600", "700", "normal", "bold", "bolder", "lighter"]);
const TOAN_CUC = new Set(["inherit", "initial", "unset", "revert"]);
const BIEN_TRONG_SO = /^var\(\s*--fw-(regular|medium|semibold|bold)\s*\)$/;

function liet(thuMuc: string, duoi: RegExp): string[] {
  return readdirSync(thuMuc, { withFileTypes: true }).flatMap((muc) => {
    const day = path.join(thuMuc, muc.name);
    if (muc.isDirectory()) return muc.name === "node_modules" ? [] : liet(day, duoi);
    return duoi.test(muc.name) ? [day] : [];
  });
}

/** Mã nguồn đi vào ứng dụng: admin-web + `packages/ui/src` (bỏ tệp test). */
function tepNguon(): string[] {
  const duoi = /\.(css|tsx?|jsx?|mjs|cjs)$/;
  return [
    ...["app", "components", "lib", "i18n", "types"].flatMap((d) => liet(path.join(WEB, d), duoi)),
    path.join(WEB, "middleware.ts"),
    path.join(WEB, "next.config.ts"),
    ...liet(UI_SRC, duoi),
  ].filter((t) => !/\.test\.[tj]sx?$/.test(t));
}

const boChuThichCss = (css: string) => css.replace(/\/\*[\s\S]*?\*\//g, " ");

function duyet(ten: string, ma: string, tham: (nut: ts.Node) => void): void {
  const goc = ts.createSourceFile(ten, ma, ts.ScriptTarget.Latest, true, /x$/.test(ten) ? ts.ScriptKind.TSX : ts.ScriptKind.TS);
  const di = (nut: ts.Node) => {
    tham(nut);
    ts.forEachChild(nut, di);
  };
  di(goc);
}

/** Phần chữ viết của một nút (chuỗi, mảnh template, chữ JSX) — chú thích không phải nút nên không lọt vào. */
function chuCua(nut: ts.Node): string | null {
  if (ts.isStringLiteralLike(nut) || ts.isJsxText(nut)) return nut.text;
  if (ts.isTemplateHead(nut) || ts.isTemplateMiddle(nut) || ts.isTemplateTail(nut)) return nut.text;
  return null;
}

function thamChieuGoogle(ten: string, ma: string): boolean {
  if (ten.endsWith(".css")) return GOOGLE.test(boChuThichCss(ma));
  // Lọc thô trước khi dựng cây cú pháp (phần đắt nhất của ca quét): văn bản không khớp VÀ không có dấu `\\`
  // (không chuỗi nào giải mã ra khác bản thô) thì không nút chữ nào khớp được ⇒ phạm vi kiểm giữ nguyên.
  if (!GOOGLE.test(ma) && !ma.includes("\\")) return false;
  let thay = false;
  duyet(ten, ma, (nut) => {
    const chu = chuCua(nut);
    if (chu !== null && GOOGLE.test(chu)) thay = true;
  });
  return thay;
}

const hopLe = (v: string) => TRONG_SO.has(v) || TOAN_CUC.has(v) || BIEN_TRONG_SO.test(v);

interface KetQua {
  loi: string[];
  soKhaiBao: number;
}

function kiemGiaTri(kq: KetQua, noi: string, giaTri: string): void {
  kq.soKhaiBao += 1;
  const v = giaTri.replace(/!important/g, "").trim();
  if (!hopLe(v)) kq.loi.push(`${noi}: ${giaTri.trim()}`);
}

/** `font:` rút gọn — trọng số đứng trước cỡ chữ; không xác định được cỡ chữ thì coi là không kiểm được. */
function kiemRutGon(kq: KetQua, noi: string, giaTri: string): void {
  const v = giaTri.replace(/!important/g, "").trim();
  if (TOAN_CUC.has(v)) return;
  kq.soKhaiBao += 1;
  const manh = v.split(/\s+/);
  const viTriCo = manh.findIndex((m) => /^\d*\.?\d+(px|rem|em|pt|%)(\/|$)/.test(m));
  const xau = viTriCo < 0 || manh.slice(0, viTriCo).some((m) => (/^\d+$/.test(m) || m.startsWith("var(")) && !hopLe(m));
  if (xau) kq.loi.push(`${noi}: font: ${v}`);
}

function quetCss(kq: KetQua, ten: string, css: string): void {
  let than = boChuThichCss(css);

  // `@font-face`: `font-weight` là MỘT giá trị hoặc DẢI hai giá trị (`300 700`), mỗi đầu vẫn thuộc tập cho phép.
  than = than.replace(/@font-face\s*\{[^}]*\}/g, (khoi) => {
    for (const m of khoi.matchAll(/font-weight\s*:\s*([^;}]+)/g)) {
      kq.soKhaiBao += 1;
      const dai = m[1]!.trim().split(/\s+/);
      if (dai.length > 2 || dai.some((v) => !TRONG_SO.has(v))) kq.loi.push(`${ten} @font-face: ${m[1]!.trim()}`);
    }
    return " ";
  });

  for (const m of than.matchAll(/(?<![\w-])font-weight\s*:\s*([^;}]+)/g)) kiemGiaTri(kq, ten, m[1]!);
  for (const m of than.matchAll(/(--(?:fw|font-weight)-[\w-]+)\s*:\s*([^;}]+)/g)) kiemGiaTri(kq, `${ten} ${m[1]}`, m[2]!);
  for (const m of than.matchAll(/(?<![\w-])font\s*:\s*([^;}]+)/g)) kiemRutGon(kq, ten, m[1]!);
  for (const m of than.matchAll(/["']wght["']\s+([\d.]+)/g)) kiemGiaTri(kq, `${ten} wght`, m[1]!);
}

/** Các giá trị có thể có của một biểu thức; `null` = không đọc được tĩnh. */
function laGiaTri(bt: ts.Expression): string[] | null {
  if (ts.isNumericLiteral(bt) || ts.isStringLiteralLike(bt)) return [bt.text];
  if (ts.isParenthesizedExpression(bt) || ts.isAsExpression(bt) || ts.isSatisfiesExpression(bt)) return laGiaTri(bt.expression);
  const nhanh = ts.isConditionalExpression(bt)
    ? [bt.whenTrue, bt.whenFalse]
    : ts.isBinaryExpression(bt) &&
        (bt.operatorToken.kind === ts.SyntaxKind.QuestionQuestionToken || bt.operatorToken.kind === ts.SyntaxKind.BarBarToken)
      ? [bt.left, bt.right]
      : null;
  if (nhanh === null) return ts.isIdentifier(bt) && bt.text === "undefined" ? [] : null;
  const con = nhanh.map(laGiaTri);
  return con.every((c): c is string[] => c !== null) ? con.flat() : null;
}

const tenThuocTinh = (ten: ts.PropertyName | ts.JsxAttributeName) =>
  ts.isIdentifier(ten) || ts.isStringLiteral(ten) ? ten.text : "";

function quetTs(kq: KetQua, ten: string, ma: string): void {
  const kiemBieuThuc = (bt: ts.Expression) => {
    const giaTri = laGiaTri(bt);
    if (giaTri === null) {
      kq.soKhaiBao += 1;
      kq.loi.push(`${ten}: fontWeight không đọc được tĩnh: ${bt.getText()}`);
      return;
    }
    for (const v of giaTri) kiemGiaTri(kq, ten, v);
  };

  duyet(ten, ma, (nut) => {
    if (ts.isPropertyAssignment(nut) && ["fontWeight", "font-weight"].includes(tenThuocTinh(nut.name))) {
      kiemBieuThuc(nut.initializer);
    } else if (ts.isShorthandPropertyAssignment(nut) && nut.name.text === "fontWeight") {
      kiemBieuThuc(nut.name);
    } else if (ts.isJsxAttribute(nut) && tenThuocTinh(nut.name) === "fontWeight" && nut.initializer) {
      const gt = ts.isJsxExpression(nut.initializer) ? nut.initializer.expression : nut.initializer;
      if (gt) kiemBieuThuc(gt as ts.Expression);
    } else if (
      ts.isBinaryExpression(nut) &&
      nut.operatorToken.kind === ts.SyntaxKind.EqualsToken &&
      ts.isPropertyAccessExpression(nut.left)
    ) {
      if (nut.left.name.text === "fontWeight") kiemBieuThuc(nut.right);
      if (nut.left.name.text === "font" && ts.isStringLiteralLike(nut.right)) kiemRutGon(kq, ten, nut.right.text);
    }

    const chu = chuCua(nut);
    if (chu === null) return;
    // Lớp Tailwind ngoài 300–700, và giá trị tuỳ ý `font-[450]` / `[font-weight:450]`.
    for (const m of chu.matchAll(/(?<![\w-])font-(thin|extralight|extrabold|black)(?![\w-])/g)) kiemGiaTri(kq, ten, m[0]);
    for (const m of chu.matchAll(/(?<![\w-])font-\[(?:weight:)?(\d+|var\(--[\w-]+\))\]/g)) kiemGiaTri(kq, ten, m[1]!);
    if (/font-weight\s*:|["']wght["']/.test(chu)) quetCss(kq, ten, chu);
  });
}

function quetTrongSo(ten: string, ma: string): KetQua {
  const kq: KetQua = { loi: [], soKhaiBao: 0 };
  if (ten.endsWith(".css")) quetCss(kq, ten, ma);
  else quetTs(kq, ten, ma);
  return kq;
}

const tuongDoi = (t: string) => path.relative(WEB, t).replaceAll("\\", "/");

/**
 * Đọc hơn 800 tệp trong **một tiến trình con có 64 luồng I/O**, trả nội dung đúng thứ tự.
 * Đĩa lạnh (HDD) thì thời gian nằm ở số lần mở tệp: đọc lần lượt vượt hạn của ca. libuv mặc định chỉ có 4 luồng và cỡ
 * bể chỉ đặt được trước lần dùng đầu ⇒ cần tiến trình mới. Tệp đọc lỗi ⇒ tiến trình con thoát khác 0 ⇒ ca đỏ.
 */
function docSongSong(tep: string[]): string[] {
  const ma = `const fs = require("node:fs");
const tep = JSON.parse(fs.readFileSync(0, "utf8"));
Promise.all(tep.map((t) => fs.promises.readFile(t, "utf8"))).then((nd) => process.stdout.write(JSON.stringify(nd)));`;
  const ra = execFileSync(process.execPath, ["-e", ma], {
    input: JSON.stringify(tep),
    env: { ...process.env, UV_THREADPOOL_SIZE: "64" },
    encoding: "utf8",
    maxBuffer: Infinity,
  });
  return JSON.parse(ra) as string[];
}

describe("WP-54 BR-13 — Inter tự host (D-593)", () => {
  it("nguồn (và .next nếu đã build) không tham chiếu Google Fonts", () => {
    const nguon = tepNguon();
    expect(nguon.map(tuongDoi)).toEqual(expect.arrayContaining(["app/layout.tsx", "app/fonts/inter.css"]));

    const banDung = [".next/static", ".next/server"]
      .map((d) => path.join(WEB, d))
      .filter((d) => existsSync(d))
      .flatMap((d) => liet(d, /\.(css|js|html|json|rsc)$/));

    const noiDung = docSongSong([...nguon, ...banDung]);
    const viPham = [
      ...nguon.filter((t, i) => thamChieuGoogle(t, noiDung[i]!)),
      ...banDung.filter((_, i) => /fonts\.(googleapis|gstatic)/.test(noiDung[nguon.length + i]!)),
    ].map(tuongDoi);

    expect(viPham).toEqual([]);
  });

  it("bộ dò Google Fonts bắt được import và URL, bỏ qua chú thích", () => {
    expect(thamChieuGoogle("a.tsx", 'import { Inter } from "next/font/google";')).toBe(true);
    expect(thamChieuGoogle("a.css", '@import url("https://fonts.googleapis.com/css2?family=Inter");')).toBe(true);
    expect(thamChieuGoogle("a.tsx", 'const a = <link href="https://fonts.gstatic.com" />;')).toBe(true);
    expect(thamChieuGoogle("a.ts", 'export const u = "https://fonts\\u002egstatic.com";')).toBe(true);
    expect(thamChieuGoogle("a.tsx", "// thay next/font/google\nexport const a = 1;")).toBe(false);
    expect(thamChieuGoogle("a.css", "/* fonts.gstatic.com */ a { color: red; }")).toBe(false);
  });
});

describe("WP-54 BR-13 — trọng số chữ trong dải Inter (D-593 (c))", () => {
  it("mọi font-weight / fontWeight / --fw-* chỉ là 300-700 chẵn trăm hoặc từ khoá", () => {
    const ketQua = tepNguon().map((t) => quetTrongSo(tuongDoi(t), readFileSync(t, "utf8")));

    expect(ketQua.flatMap((k) => k.loi)).toEqual([]);
    // Chống quét rỗng: hôm nay có hơn một trăm khai báo.
    expect(ketQua.reduce((tong, k) => tong + k.soKhaiBao, 0)).toBeGreaterThan(100);
  });

  it.each([
    ["a.css", ".x { font-weight: 450; }"],
    ["a.css", ".x { font-weight: 800 !important; }"],
    ["a.css", ":root { --fw-medium: 550; }"],
    ["a.css", "@font-face { font-weight: 300 800; }"],
    ["a.css", ".x { font: 650 13px/1.4 sans-serif; }"],
    ["a.css", ".x { font-weight: var(--fw-heavy); }"],
    ["a.tsx", "const s = { fontWeight: 550 };"],
    ["a.tsx", 'const s = { fontWeight: manh ? 600 : "450" };'],
    ["a.tsx", "const s = { fontWeight: dam };"],
    ["a.tsx", "const a = <text fontWeight={900} />;"],
    ["a.tsx", 'const a = <b className="text-sm font-black" />;'],
    ["a.tsx", 'const a = <b className="font-[450]" />;'],
  ])("bộ quét đỏ với %s: %s", (ten, ma) => {
    expect(quetTrongSo(ten, ma).loi).toHaveLength(1);
  });

  it.each([
    ["a.css", "@font-face { font-weight: 300 700; }"],
    ["a.css", ".x { font-weight: var(--fw-semibold); } .y { font: inherit; font-weight: inherit; }"],
    ["a.tsx", 'const s = { fontWeight: manh ? 600 : "var(--fw-regular)" };'],
    ["a.tsx", 'const a = <b className="font-normal font-semibold font-mono" />;'],
  ])("bộ quét xanh với %s: %s", (ten, ma) => {
    expect(quetTrongSo(ten, ma).loi).toEqual([]);
  });
});

describe("WP-54 D-593 (2) — preload Inter", () => {
  it("preload đúng hai tệp latin + vietnamese mà inter.css dùng (as=font, woff2, crossOrigin)", () => {
    preloadInter();
    const goi = vi.mocked(preload).mock.calls;
    const tep = goi.map(([url]) => path.posix.basename(url));
    expect(tep).toEqual(["inter-latin.woff2", "inter-vietnamese.woff2"]);
    const css = readFileSync(path.join(WEB, "app/fonts/inter.css"), "utf8");
    for (const ten of tep) expect(css).toContain(`url("./${ten}")`);
    for (const [, tuyChon] of goi) expect(tuyChon).toEqual({ as: "font", type: "font/woff2", crossOrigin: "anonymous" });
  });

  it("RootLayout gọi preloadInter", () => {
    expect(readFileSync(path.join(WEB, "app/layout.tsx"), "utf8")).toMatch(/^\s*preloadInter\(\);/m);
  });
});
