import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Accordion, AccordionItem } from "./Accordion";
import {
  Collapsible,
  CollapsibleContent,
  CollapsibleTrigger,
} from "./Collapsible";

function BasicAccordion() {
  return (
    <Accordion type="single" collapsible>
      <AccordionItem value="general" title="Thông tin chung">
        Nội dung chung
      </AccordionItem>
      <AccordionItem value="price" title="Giá bán">
        Nội dung giá
      </AccordionItem>
    </Accordion>
  );
}

describe("Accordion / Collapsible", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <BasicAccordion />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <BasicAccordion />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("Enter mở mục và aria-expanded đổi (BR-35/§4)", async () => {
    const user = userEvent.setup();
    render(<BasicAccordion />);

    const trigger = screen.getByRole("button", { name: "Thông tin chung" });
    expect(trigger.getAttribute("aria-expanded")).toBe("false");

    trigger.focus();
    await user.keyboard("{Enter}");

    expect(trigger.getAttribute("aria-expanded")).toBe("true");
    expect(screen.getByText("Nội dung chung")).not.toBeNull();
  });

  it("Space gập mục đang mở (BR-35/§4)", async () => {
    const user = userEvent.setup();
    render(
      <Accordion type="single" collapsible defaultValue="general">
        <AccordionItem value="general" title="Thông tin chung">
          Nội dung chung
        </AccordionItem>
      </Accordion>
    );

    const trigger = screen.getByRole("button", { name: "Thông tin chung" });
    expect(trigger.getAttribute("aria-expanded")).toBe("true");

    trigger.focus();
    await user.keyboard(" ");

    expect(trigger.getAttribute("aria-expanded")).toBe("false");
  });

  it("headingAs đổi cấp tiêu đề của trigger (BR-35)", () => {
    render(
      <Accordion type="single" collapsible>
        <AccordionItem value="a" title="Thông tin chung" headingAs="h4">
          Nội dung
        </AccordionItem>
      </Accordion>
    );

    expect(
      screen.getByRole("heading", { level: 4, name: "Thông tin chung" })
    ).not.toBeNull();
  });

  it("Collapsible mở/gập bằng click và Enter", async () => {
    const user = userEvent.setup();
    render(
      <Collapsible>
        <CollapsibleTrigger>Xem thêm</CollapsibleTrigger>
        <CollapsibleContent>Chi tiết ẩn</CollapsibleContent>
      </Collapsible>
    );

    const trigger = screen.getByRole("button", { name: "Xem thêm" });
    expect(trigger.getAttribute("aria-expanded")).toBe("false");

    await user.click(trigger);
    expect(trigger.getAttribute("aria-expanded")).toBe("true");
    expect(screen.getByText("Chi tiết ẩn")).not.toBeNull();

    trigger.focus();
    await user.keyboard("{Enter}");
    expect(trigger.getAttribute("aria-expanded")).toBe("false");
  });

  it("Collapsible axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <Collapsible defaultOpen>
          <CollapsibleTrigger>Xem thêm</CollapsibleTrigger>
          <CollapsibleContent>Chi tiết ẩn</CollapsibleContent>
        </Collapsible>
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });
});
