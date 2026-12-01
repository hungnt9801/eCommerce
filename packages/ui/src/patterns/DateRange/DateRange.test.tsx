import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { useState } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { DateRange, type DateRangeLabels, type DateRangeValue } from "./DateRange";

const LABELS: DateRangeLabels = {
  placeholder: "Chọn khoảng ngày",
  clear: "Xoá khoảng ngày",
  invalidRange: "Ngày kết thúc phải sau ngày bắt đầu",
  from: "Từ",
  to: "Đến",
  ariaLabel: "Khoảng ngày",
  prevMonth: "Tháng trước",
  nextMonth: "Tháng sau",
};

function Harness({
  initial,
  onChange,
}: {
  initial?: DateRangeValue;
  onChange?: (value: DateRangeValue) => void;
}) {
  const [value, setValue] = useState<DateRangeValue>(
    initial ?? { from: null, to: null }
  );
  return (
    <div>
      <DateRange
        value={value}
        onChange={(next) => {
          setValue(next);
          onChange?.(next);
        }}
        labels={LABELS}
      />
      <output data-testid="raw">
        {value.from ? value.from.getDate() : "-"}/
        {value.to ? value.to.getDate() : "-"}
      </output>
    </div>
  );
}

function trigger(): HTMLElement {
  return screen.getByRole("button", { name: /Khoảng ngày/ });
}

async function openCalendar() {
  const user = userEvent.setup();
  await user.click(trigger());
  const dialog = await screen.findByRole("dialog");
  return { user, dialog };
}

function dayButton(dialog: HTMLElement, day: number): HTMLButtonElement {
  const buttons = Array.from(
    dialog.querySelectorAll<HTMLButtonElement>(
      ".rdp-day:not(.rdp-outside) .rdp-day_button"
    )
  );
  const match = buttons.find((button) => button.textContent === String(day));
  if (!match) throw new Error(`Day ${day} not found`);
  return match;
}

afterEach(() => {
  vi.useRealTimers();
});

describe("DateRange", () => {
  it("shows both ends as dd/MM/YYYY in vi and en", () => {
    const value = { from: new Date(2026, 0, 5), to: new Date(2026, 0, 10) };
    const { unmount } = render(
      <DateRange value={value} onChange={() => undefined} labels={LABELS} locale="vi" />
    );
    expect(trigger().textContent).toContain("05/01/2026 – 10/01/2026");
    unmount();

    render(
      <DateRange value={value} onChange={() => undefined} labels={LABELS} locale="en" />
    );
    expect(trigger().textContent).toContain("05/01/2026 – 10/01/2026");
  });

  it("marks to < from invalid, shows labels.invalidRange and never swaps", () => {
    const onChange = vi.fn();
    render(
      <DateRange
        value={{ from: new Date(2026, 0, 10), to: new Date(2026, 0, 5) }}
        onChange={onChange}
        labels={LABELS}
      />
    );

    expect(trigger().textContent).toContain("10/01/2026 – 05/01/2026");
    expect(screen.getByRole("alert").textContent).toBe(LABELS.invalidRange);
    expect(
      document.querySelector(".ui-date-range")?.getAttribute("aria-invalid")
    ).toBe("true");
    expect(onChange).not.toHaveBeenCalled();
  });

  it("emits the cleared pair and shows the placeholder", async () => {
    const user = userEvent.setup();
    const onChange = vi.fn();
    render(
      <Harness
        initial={{ from: new Date(2026, 0, 5), to: new Date(2026, 0, 10) }}
        onChange={onChange}
      />
    );

    await user.click(screen.getByRole("button", { name: LABELS.clear }));

    expect(onChange).toHaveBeenCalledWith({ from: null, to: null });
    expect(screen.getByTestId("raw").textContent).toBe("-/-");
    expect(trigger().textContent).toContain(LABELS.placeholder);
  });

  it("presets emit a calendar-day pair ending today", () => {
    vi.useFakeTimers();
    vi.setSystemTime(new Date(2026, 11, 1, 10, 30));
    const onChange = vi.fn();
    render(
      <DateRange
        value={{ from: null, to: null }}
        onChange={onChange}
        labels={LABELS}
        presets={[{ label: "7 ngày qua", days: 7 }]}
      />
    );

    fireEvent.click(screen.getByRole("button", { name: "7 ngày qua" }));

    expect(onChange).toHaveBeenCalledTimes(1);
    const emitted = onChange.mock.calls[0][0] as DateRangeValue;
    expect(emitted.from?.getFullYear()).toBe(2026);
    expect(emitted.from?.getMonth()).toBe(10);
    expect(emitted.from?.getDate()).toBe(25);
    expect(emitted.to?.getMonth()).toBe(11);
    expect(emitted.to?.getDate()).toBe(1);
  });

  it("selects a range with the calendar and emits the pair (user-event)", async () => {
    const onChange = vi.fn();
    render(<Harness onChange={onChange} />);
    const first = await openCalendar();
    await first.user.click(dayButton(first.dialog, 5));

    await waitFor(() => expect(onChange).toHaveBeenCalled());
    const firstValue = onChange.mock.calls[0][0] as DateRangeValue;
    expect(firstValue.from?.getDate()).toBe(5);
    expect(firstValue.to?.getDate()).toBe(5);

    const second = await openCalendar();
    await second.user.click(dayButton(second.dialog, 10));

    await waitFor(() => expect(onChange).toHaveBeenCalledTimes(2));
    const secondValue = onChange.mock.calls[1][0] as DateRangeValue;
    expect(secondValue.from?.getDate()).toBe(5);
    expect(secondValue.to?.getDate()).toBe(10);
  });

  it("has no axe violations in the light and dark themes", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    const light = render(<Harness />);
    const lightCal = await openCalendar();
    expect(await axe(lightCal.dialog)).toHaveNoViolations();
    light.unmount();

    const inverted = render(
      <DateRange
        value={{ from: new Date(2026, 0, 10), to: new Date(2026, 0, 5) }}
        onChange={() => undefined}
        labels={LABELS}
      />
    );
    expect(await axe(inverted.container)).toHaveNoViolations();
    inverted.unmount();

    document.documentElement.setAttribute("data-theme", "dark");
    render(<Harness />);
    const darkCal = await openCalendar();
    expect(await axe(darkCal.dialog)).toHaveNoViolations();
  });
});
