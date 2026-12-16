/** Ca quét mã nguồn: `D-435` (không `next/link`/`prefetch` ở màn đổi mật khẩu), `TC-28a/b` (`D-430`). */
import { readFileSync, readdirSync } from "node:fs";
import path from "node:path";
import { describe, expect, it } from "vitest";

const goc = path.resolve(__dirname, "..");
const doc = (rel: string) => readFileSync(path.join(goc, rel), "utf8");
const lietKe = (dir: string): string[] =>
  readdirSync(path.join(goc, dir), { withFileTypes: true }).flatMap((e) =>
    e.isDirectory() ? lietKe(`${dir}/${e.name}`) : [`${dir}/${e.name}`],
  );

describe("D-435 — tập quét của màn đổi mật khẩu", () => {
  // Mọi tệp `components/login/*` mà cây màn import cũng thuộc tập (bắc cầu).
  const tap = new Set([
    ...lietKe("app/login/change-password"),
    ...lietKe("components/login").filter((f) => path.basename(f).startsWith("ChangePassword")),
  ]);
  for (const tep of tap) {
    for (const m of doc(tep).matchAll(/from\s+["'](?:@\/components\/login|\.)\/([\w-]+)["']/g)) {
      const cung = `components/login/${m[1]}.tsx`;
      if (lietKe("components/login").includes(cung)) tap.add(cung);
    }
  }

  it("tập không rỗng, 0 import next/link, 0 prefetch(", () => {
    expect([...tap]).toContain("app/login/change-password/page.tsx");
    for (const tep of tap) {
      expect(doc(tep), tep).not.toMatch(/(from|import\()\s*["']next\/link["']/);
      expect(doc(tep), tep).not.toContain("prefetch(");
    }
  });
});

describe("TC-28 — BR-008 và ngoại lệ tạm D-430", () => {
  // Phạm vi §14 TC-28a: mã runtime, trừ `*.test.*` và (tường minh) client test `e2e/support/api.ts`.
  const khop = [...lietKe("app"), ...lietKe("lib"), ...lietKe("components"), "middleware.ts"]
    .filter((f) => !/\.test\./.test(f) && f !== "e2e/support/api.ts")
    .map((f) => ({ f, n: doc(f).match(/grant_type["']?\s*[:=]\s*["']?password\b/g)?.length ?? 0 }))
    .filter((x) => x.n > 0);

  it("TC-28a — chỉ lib/auth.ts, tối đa 1 chỗ (chỉ được giảm)", () => {
    expect(khop.map((x) => x.f)).toEqual(["lib/auth.ts"]);
    expect(khop[0].n).toBeLessThanOrEqual(1);
  });

  it.fails("TC-28b — BR-008 nguyên văn: 0 grant password (đỏ khi D-430 hết lý do)", () => {
    expect(khop).toEqual([]);
  });
});
