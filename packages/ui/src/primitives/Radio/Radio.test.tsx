import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Radio, RadioGroup } from "./Radio";

describe("Radio / RadioGroup", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <RadioGroup aria-label="Kênh bán" defaultValue="shop">
          <Radio value="shop" aria-label="Cửa hàng" />
          <Radio value="web" aria-label="Website" />
        </RadioGroup>
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <RadioGroup aria-label="Kênh bán" defaultValue="shop">
          <Radio value="shop" aria-label="Cửa hàng" />
          <Radio value="web" aria-label="Website" />
        </RadioGroup>
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("aria-labelledby đặt tên cho nhóm", async () => {
    const { container } = render(
      <>
        <span id="kenh-ban">Kênh bán</span>
        <RadioGroup aria-labelledby="kenh-ban" defaultValue="shop">
          <Radio value="shop" aria-label="Cửa hàng" />
          <Radio value="web" aria-label="Website" />
        </RadioGroup>
      </>
    );

    const radio = screen.getByRole("radio", { name: "Cửa hàng" });
    expect(radio.getAttribute("aria-checked")).toBe("true");
    expect(await axe(container)).toHaveNoViolations();
  });

  it("mũi tên di chuyển + chọn mục kế tiếp", async () => {
    const user = userEvent.setup();
    render(
      <RadioGroup aria-label="Kênh bán" defaultValue="shop">
        <Radio value="shop" aria-label="Cửa hàng" />
        <Radio value="web" aria-label="Website" />
        <Radio value="marketplace" aria-label="Sàn TMĐT" />
      </RadioGroup>
    );
    const shop = screen.getByRole("radio", { name: "Cửa hàng" });
    shop.focus();

    // Giữ phím (không nhả ngay) để Radix chọn mục khi focus chuyển sang.
    await user.keyboard("{ArrowDown>}");

    const web = screen.getByRole("radio", { name: "Website" });
    await waitFor(() => expect(web.getAttribute("aria-checked")).toBe("true"));
    expect(document.activeElement).toBe(web);
  });

  it("Space chọn mục đang focus", async () => {
    const user = userEvent.setup();
    render(
      <RadioGroup aria-label="Kênh bán" defaultValue="shop">
        <Radio value="shop" aria-label="Cửa hàng" />
        <Radio value="web" aria-label="Website" />
      </RadioGroup>
    );
    const web = screen.getByRole("radio", { name: "Website" });
    web.focus();

    await user.keyboard(" ");

    expect(web.getAttribute("aria-checked")).toBe("true");
  });

  it("invalid đặt aria-invalid trên mục", () => {
    render(
      <RadioGroup aria-label="Trạng thái">
        <Radio value="bad" aria-label="Không hợp lệ" invalid />
      </RadioGroup>
    );

    expect(
      screen.getByRole("radio", { name: "Không hợp lệ" }).getAttribute("aria-invalid")
    ).toBe("true");
  });
});
