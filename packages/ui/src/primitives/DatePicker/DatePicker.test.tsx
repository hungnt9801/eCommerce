import { useState } from "react";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import { DatePicker, type DatePickerValue } from "./DatePicker";

const labels = {
  ariaLabel: "Chọn ngày",
  prevMonth: "Tháng trước",
  nextMonth: "Tháng sau",
};

function Single({
  locale = "vi",
  onChange,
  min,
}: {
  locale?: string;
  onChange?: (value: DatePickerValue) => void;
  min?: Date;
}) {
  const [value, setValue] = useState<DatePickerValue>(null);
  return (
    <DatePicker
      value={value}
      onChange={(next) => {
        setValue(next);
        onChange?.(next);
      }}
      locale={locale}
      min={min}
      placeholder="Chọn ngày"
      labels={labels}
    />
  );
}

async function openCalendar() {
  const user = userEvent.setup();
  const trigger = screen.getByRole("button", { name: labels.ariaLabel });
  await user.click(trigger);
  const dialog = await screen.findByRole("dialog");
  return { user, trigger, dialog };
}

describe("DatePicker", () => {
  it("axe — theme sáng không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    render(<Single />);
    const { dialog } = await openCalendar();

    const results = await axe(dialog);
    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "dark");
    render(<Single />);
    const { dialog } = await openCalendar();

    const results = await axe(dialog);
    expect(results).toHaveNoViolations();
  });

  it("trigger hiển thị dd/MM/YYYY với cả locale vi và en", () => {
    const date = new Date(2026, 0, 5);
    const { unmount } = render(
      <DatePicker value={date} locale="vi" placeholder="Chọn ngày" labels={labels} />
    );
    expect(
      screen.getByRole("button", { name: new RegExp(labels.ariaLabel) }).textContent
    ).toContain("05/01/2026");
    unmount();

    render(
      <DatePicker value={date} locale="en" placeholder="Chọn ngày" labels={labels} />
    );
    expect(
      screen.getByRole("button", { name: new RegExp(labels.ariaLabel) }).textContent
    ).toContain("05/01/2026");
  });

  it("range hiển thị cả hai đầu", () => {
    render(
      <DatePicker
        mode="range"
        value={{ from: new Date(2026, 0, 5), to: new Date(2026, 0, 10) }}
        locale="vi"
        placeholder="Chọn khoảng"
        labels={labels}
      />
    );
    expect(
      screen.getByRole("button", { name: new RegExp(labels.ariaLabel) }).textContent
    ).toContain("05/01/2026 – 10/01/2026");
  });

  it("bàn phím: mũi tên di chuyển, Enter chọn ngày và đóng", async () => {
    const onChange = vi.fn();
    render(<Single onChange={onChange} />);
    const { user, dialog } = await openCalendar();

    // RDP keeps a roving tabindex on the "focused" day; focus it explicitly
    // (nav buttons are focused first by the modal) then move and select.
    const focusedDay = dialog.querySelector<HTMLButtonElement>(
      '.rdp-day_button[tabindex="0"]'
    );
    expect(focusedDay).not.toBeNull();
    focusedDay?.focus();

    await user.keyboard("{ArrowRight}{Enter}");

    await waitFor(() => expect(onChange).toHaveBeenCalled());
    expect(onChange.mock.calls[0][0]).toBeInstanceOf(Date);
  });

  it("Esc đóng và trả focus về trigger (BR-09)", async () => {
    render(<Single />);
    const { user, trigger } = await openCalendar();

    await user.keyboard("{Escape}");
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
    await waitFor(() => expect(document.activeElement).toBe(trigger));
  });

  it("focus trap: Tab không thoát khỏi lịch khi mở", async () => {
    render(<Single />);
    const { user, dialog } = await openCalendar();

    for (let index = 0; index < 4; index += 1) {
      await user.tab();
      expect(dialog.contains(document.activeElement)).toBe(true);
    }
  });

  it("min tương lai vô hiệu hoá mọi ngày của tháng hiện tại", async () => {
    render(<Single min={new Date(2100, 0, 1)} />);
    const { dialog } = await openCalendar();

    const dayButtons = Array.from(
      dialog.querySelectorAll<HTMLButtonElement>(".rdp-day_button")
    );
    expect(dayButtons.length).toBeGreaterThan(0);
    expect(dayButtons.every((button) => button.disabled)).toBe(true);
  });

  it("labels bắt buộc ở kiểu TS (BR-24)", () => {
    // @ts-expect-error — thiếu toàn bộ `labels`
    const noLabels = <DatePicker />;
    // @ts-expect-error — thiếu `labels.prevMonth`/`labels.nextMonth`
    const partialLabels = <DatePicker labels={{ ariaLabel: "Chọn ngày" }} />;
    expect(noLabels).toBeTruthy();
    expect(partialLabels).toBeTruthy();
  });
});
