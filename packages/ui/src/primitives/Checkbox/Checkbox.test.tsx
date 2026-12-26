import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { createRef } from "react";
import { describe, expect, it, vi } from "vitest";

import { Checkbox } from "./Checkbox";

describe("Checkbox", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <Checkbox aria-label="Chọn dòng" />
        <Checkbox aria-label="Đã chọn" defaultChecked />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <Checkbox aria-label="Chọn dòng" />
        <Checkbox aria-label="Đã chọn" defaultChecked />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("Space bật/tắt và gọi onCheckedChange", async () => {
    const user = userEvent.setup();
    const onCheckedChange = vi.fn();
    render(<Checkbox aria-label="Chọn dòng" onCheckedChange={onCheckedChange} />);
    const checkbox = screen.getByRole("checkbox", { name: "Chọn dòng" });
    checkbox.focus();

    await user.keyboard(" ");
    expect(checkbox.getAttribute("aria-checked")).toBe("true");

    await user.keyboard(" ");
    expect(checkbox.getAttribute("aria-checked")).toBe("false");
    expect(onCheckedChange).toHaveBeenCalledTimes(2);
  });

  it("invalid đặt aria-invalid", () => {
    render(<Checkbox aria-label="Không hợp lệ" invalid />);
    const checkbox = screen.getByRole("checkbox", { name: "Không hợp lệ" });

    expect(checkbox.getAttribute("aria-invalid")).toBe("true");
  });

  it("disabled không đổi trạng thái", async () => {
    const user = userEvent.setup();
    render(<Checkbox aria-label="Đang khoá" disabled />);
    const checkbox = screen.getByRole("checkbox", { name: "Đang khoá" });

    await user.click(checkbox);

    expect(checkbox.getAttribute("aria-checked")).toBe("false");
    expect(checkbox.hasAttribute("disabled")).toBe(true);
  });

  describe("formControl={false}", () => {
    const attributes = (element: HTMLElement) => {
      const entries = Array.from(element.attributes).map(
        ({ name, value }) => [name, value] as const
      );
      return Object.fromEntries(entries);
    };

    it.each([
      ["chưa chọn", { checked: false }],
      ["đã chọn", { checked: true }],
      ["chọn một phần", { checked: "indeterminate" as const }],
      ["khoá", { checked: true, disabled: true }],
      ["lỗi", { checked: false, invalid: true }],
    ])("markup giống hệt bản mặc định — %s", (_, props) => {
      const { container: standard } = render(
        <Checkbox aria-label="Chọn dòng" className="them" {...props} />
      );
      const { container: light } = render(
        <Checkbox
          aria-label="Chọn dòng"
          className="them"
          {...props}
          formControl={false}
        />
      );

      const a = standard.firstElementChild as HTMLElement;
      const b = light.firstElementChild as HTMLElement;
      expect(attributes(b)).toEqual(attributes(a));
      expect(b.innerHTML).toBe(a.innerHTML);
      expect(light.childElementCount).toBe(standard.childElementCount);
    });

    it("không dựng <input> ẩn lúc mount (mặc định thì có)", () => {
      const createElement = vi.spyOn(document, "createElement");
      const inputs = () =>
        createElement.mock.calls.filter(([tag]) => tag === "input").length;
      try {
        render(<Checkbox aria-label="Nhẹ" checked formControl={false} />);
        expect(inputs()).toBe(0);

        render(<Checkbox aria-label="Mặc định" checked />);
        expect(inputs()).toBe(1);
      } finally {
        createElement.mockRestore();
      }
    });

    it("Space và chuột bật/tắt, Enter không; ref trỏ vào nút", async () => {
      const user = userEvent.setup();
      const onCheckedChange = vi.fn();
      const ref = createRef<HTMLButtonElement>();
      render(
        <Checkbox
          ref={ref}
          aria-label="Chọn dòng"
          checked={false}
          onCheckedChange={onCheckedChange}
          formControl={false}
        />
      );
      const checkbox = screen.getByRole("checkbox", { name: "Chọn dòng" });
      expect(ref.current).toBe(checkbox);

      await user.tab();
      expect(document.activeElement).toBe(checkbox);
      await user.keyboard("{Enter}");
      expect(onCheckedChange).not.toHaveBeenCalled();
      await user.keyboard(" ");
      await user.click(checkbox);
      expect(onCheckedChange.mock.calls).toEqual([[true], [true]]);
      // Controlled: the box itself never moves without the caller.
      expect(checkbox.getAttribute("aria-checked")).toBe("false");
    });

    it("axe — không vi phạm ở cả hai theme", async () => {
      const { container } = render(
        <>
          {["light", "dark"].map((theme) => (
            <div key={theme} data-theme={theme}>
              <Checkbox aria-label={`Chọn ${theme}`} formControl={false} />
            </div>
          ))}
        </>
      );
      expect(await axe(container)).toHaveNoViolations();
    });
  });

  it("mặc định vẫn gửi giá trị trong <form>", () => {
    const { container } = render(
      <form>
        <Checkbox aria-label="Cộng dồn" name="isCumulative" defaultChecked />
      </form>
    );
    const form = container.querySelector("form") as HTMLFormElement;
    expect(new FormData(form).get("isCumulative")).toBe("on");
  });
});
