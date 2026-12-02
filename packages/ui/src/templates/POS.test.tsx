import { render, screen, within } from "@testing-library/react";
import { axe } from "jest-axe";
import type { ReactElement } from "react";
import { describe, expect, it } from "vitest";

import * as POS from "../../stories/Templates/POS.stories";

/**
 * Mẫu trang POS (`Templates/POS`, UI-50 §6.1): render từng story rồi quét axe
 * ở theme sáng + tối (0 vi phạm) và kiểm cấu trúc — 3 tab hoá đơn, `Tabs` ngữ
 * nghĩa, `ToggleGroup` 3 chế độ, giỏ `EditableGrid` **không** cột STT nhưng
 * mọi `<tr>` dữ liệu mang `data-pos-dong`, `<tfoot>` không mang, rail thanh
 * toán có `Select` + 2 nút `Lưu (F9)`/`Lưu + in (F10)`.
 * `Empty` = giỏ rỗng + "Chưa có món nào" (**không** `role="alert"`);
 * `Error` = `Alert` danger + "Thử lại"; `Narrow` = 1 cột, DOM main trước rail.
 */
interface TemplateStory {
  name: string;
  story: unknown;
}

const STORIES: TemplateStory[] = [
  { name: "Default", story: POS.Default },
  { name: "Loading", story: POS.Loading },
  { name: "Empty", story: POS.Empty },
  { name: "Error", story: POS.Error },
  { name: "Narrow", story: POS.Narrow },
];

function renderStory(story: unknown): ReactElement {
  const renderFn = (story as { render?: () => ReactElement }).render;
  if (!renderFn) throw new Error("Template story thiếu render()");
  return renderFn();
}

describe.each(STORIES)("Templates/POS — $name", ({ story }) => {
  it("axe — theme sáng không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    const { container } = render(renderStory(story));

    expect(await axe(container)).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "dark");
    const { container } = render(renderStory(story));

    expect(await axe(container)).toHaveNoViolations();
  });
});

describe("Templates/POS — cấu trúc UI-50 §6.1", () => {
  it("3 tab hoá đơn ngữ nghĩa + ToggleGroup 3 chế độ", () => {
    const { container } = render(renderStory(POS.Default));

    const tabs = screen.getAllByRole("tab");
    expect(tabs).toHaveLength(3);
    expect(tabs[0].getAttribute("aria-selected")).toBe("true");

    const modes = screen.getByRole("radiogroup", { name: "Chế độ nhập" });
    expect(within(modes).getAllByRole("radio")).toHaveLength(3);
    expect(
      within(modes).getByRole("radio", { name: "Quét mã" }).getAttribute(
        "aria-checked"
      )
    ).toBe("true");

    expect(
      container.querySelector('[data-pos-template="true"]')
    ).not.toBeNull();
  });

  it("giỏ không có cột STT nhưng mọi <tr> dữ liệu có data-pos-dong", () => {
    const { container } = render(renderStory(POS.Default));

    expect(
      screen.queryByRole("columnheader", { name: "STT" })
    ).toBeNull();

    const rows = Array.from(
      container.querySelectorAll("tbody tr[data-pos-dong]")
    );
    expect(rows.map((row) => row.getAttribute("data-pos-dong"))).toEqual([
      "SKU-001",
      "SKU-002",
      "SKU-003",
    ]);

    const footer = container.querySelector("tfoot tr");
    expect(footer).not.toBeNull();
    expect(footer?.hasAttribute("data-pos-dong")).toBe(false);
    expect(footer?.textContent).toContain("2.617.000");
  });

  it("rail thanh toán có Select nhãn chương trình + nút F9/F10", () => {
    const { container } = render(renderStory(POS.Default));

    expect(
      screen.getByRole("combobox", { name: "Phương thức thanh toán" })
    ).not.toBeNull();

    const save = screen.getByRole("button", { name: /^Lưu F9$/ });
    const savePrint = screen.getByRole("button", { name: /^Lưu \+ in F10$/ });
    expect(save.getAttribute("aria-keyshortcuts")).toBe("F9");
    expect(savePrint.getAttribute("aria-keyshortcuts")).toBe("F10");

    const template = container.querySelector<HTMLElement>(
      '[data-pos-template="true"]'
    );
    expect(template).not.toBeNull();
    expect(container.querySelector("main")?.textContent).toContain(
      "Bán lẻ tại quầy"
    );
  });

  it("Empty là giỏ rỗng + câu nhắc, không phải lỗi", () => {
    const { container } = render(renderStory(POS.Empty));

    expect(container.textContent).toContain("Chưa có món nào");
    expect(container.querySelectorAll("tbody tr[data-pos-dong]")).toHaveLength(
      0
    );
    expect(container.querySelector('[role="alert"]')).toBeNull();
    expect(container.querySelector(".ui-error-state")).toBeNull();
  });

  it("Loading dùng skeleton giỏ + nút lưu loading", () => {
    const { container } = render(renderStory(POS.Loading));

    expect(screen.getByRole("status").textContent).toContain("Đang tải giỏ…");
    expect(
      container
        .querySelector(".ui-editable-grid__scroll")
        ?.getAttribute("aria-busy")
    ).toBe("true");

    const save = screen.getByRole("button", { name: "Đang lưu…" });
    expect((save as HTMLButtonElement).disabled).toBe(true);
    expect(save.getAttribute("aria-busy")).toBe("true");
  });

  it("Error dùng Alert danger + Thử lại", () => {
    const { container } = render(renderStory(POS.Error));

    const alert = screen.getByRole("alert");
    expect(alert.textContent).toContain("Không lưu được hoá đơn");
    expect(screen.getByRole("button", { name: "Thử lại" })).not.toBeNull();
    expect(container.querySelectorAll("tbody tr[data-pos-dong]")).toHaveLength(
      0
    );
  });

  it("Narrow là 1 cột, DOM main đứng trước rail", () => {
    const { container } = render(renderStory(POS.Narrow));

    const template = container.querySelector<HTMLElement>(
      '[data-pos-template="true"]'
    );
    expect(template?.getAttribute("data-narrow")).toBe("true");

    const grid = template?.querySelector<HTMLElement>("[data-pos-body]");
    expect(grid?.style.gridTemplateColumns).toContain("1fr");
    expect(grid?.style.gridTemplateColumns).not.toContain("340px");

    const section = container.querySelector("section");
    const aside = container.querySelector("[data-pos-rail]");
    expect(section).not.toBeNull();
    expect(aside).not.toBeNull();
    expect(
      section!.compareDocumentPosition(aside!) &
        Node.DOCUMENT_POSITION_FOLLOWING
    ).toBeTruthy();
  });

  it("axe — compact (toolbar Storybook) không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    document.documentElement.setAttribute("data-density", "compact");
    try {
      const { container } = render(renderStory(POS.Default));
      expect(await axe(container)).toHaveNoViolations();
    } finally {
      document.documentElement.removeAttribute("data-density");
    }
  });
});
