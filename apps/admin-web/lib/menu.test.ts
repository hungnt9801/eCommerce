import { describe, expect, it } from "vitest";
import en from "../messages/en.json";
import vi from "../messages/vi.json";
import { MENU, MENU_PERMISSIONS, menuDuocCap } from "./menu";

/**
 * Sidebar dịch khoá **động** (`menu.group.<groupKey>`, `menu.item.<labelKey>`, `menu.note.<noteKey>` —
 * `ShellChrome.tsx`), nên typecheck và `check:i18n` (chỉ so `vi` với `en`) không bắt được khoá đặt
 * nhầm chỗ ở **cả hai** tệp. Test này đối chiếu `MENU` với từng tệp dịch.
 */
describe.each([
  ["vi", vi.menu],
  ["en", en.menu],
])("MENU có đủ khoá dịch trong %s.json", (_locale, messages) => {
  const items = MENU.flatMap((group) => group.items);

  it.each([
    ["group", MENU.map((group) => group.groupKey)],
    ["item", items.map((item) => item.labelKey)],
    ["note", items.flatMap((item) => (item.noteKey ? [item.noteKey] : []))],
  ] as const)("menu.%s.*", (section, keys) => {
    const dictionary: Record<string, string> = messages[section];

    expect(keys.filter((key) => !dictionary[key])).toEqual([]);
  });
});

describe("menuDuocCap", () => {
  const keys = (granted: string[]) => menuDuocCap(new Set(granted)).flatMap((g) => g.items.map((i) => i.labelKey));

  it("mục phiếu trả cần đủ cả quyền xem phiếu lẫn quyền module Orders", () => {
    expect(keys(["eCommerce.Orders.Return.View"])).not.toContain("orderReturns");
    expect(keys(["eCommerce.Orders"])).not.toContain("orderReturns");
    expect(keys(["eCommerce.Orders", "eCommerce.Orders.Return.View"])).toContain("orderReturns");
    expect(MENU_PERMISSIONS).toContain("eCommerce.Orders.Return.View");
  });

  it("không có quyền nào thì chỉ còn mục không đòi quyền, không còn nhóm rỗng", () => {
    expect(keys([])).toEqual(["dashboard"]);
  });
});
