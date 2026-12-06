import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { UserEvent } from "@testing-library/user-event";
import { axe } from "jest-axe";
import { useState } from "react";
import { describe, expect, it, vi } from "vitest";

import {
  SelectAsync,
  type SelectAsyncLabels,
  type SelectAsyncOption,
  type SelectAsyncPage,
  type SelectAsyncProps,
} from "./SelectAsync";

const LABELS: SelectAsyncLabels = {
  loading: "Đang tải…",
  empty: "Không có kết quả",
  error: "Không tải được dữ liệu",
  retry: "Thử lại",
  clear: "Xoá",
  placeholder: "Chọn sản phẩm",
};

const OPTIONS: SelectAsyncOption[] = [
  { value: "sp01", label: "Sản phẩm 01" },
  { value: "sp02", label: "Sản phẩm 02" },
];

function Harness({
  initial = null,
  onChange,
  ...rest
}: Partial<Omit<SelectAsyncProps, "value" | "onValueChange" | "loadOptions">> &
  Pick<SelectAsyncProps, "loadOptions"> & {
    initial?: string | string[] | null;
    onChange?: (value: string | string[] | null) => void;
  }) {
  const [value, setValue] = useState<string | string[] | null>(initial);
  return (
    <SelectAsync
      ariaLabel="Chọn sản phẩm"
      labels={LABELS}
      {...rest}
      value={value}
      onValueChange={(next) => {
        setValue(next);
        onChange?.(next);
      }}
    />
  );
}

async function openCombobox(user: UserEvent): Promise<HTMLElement> {
  await user.click(screen.getByRole("button", { name: "Chọn sản phẩm" }));
  return screen.findByRole("combobox");
}

function popupOf(input: HTMLElement): HTMLElement {
  return input.closest(".ui-popover") as HTMLElement;
}

describe("SelectAsync", () => {
  it("loads the default page on mount and renders the options", async () => {
    const loadOptions = vi.fn().mockResolvedValue({ items: OPTIONS });
    const user = userEvent.setup();
    render(<Harness loadOptions={loadOptions} />);

    expect(loadOptions).toHaveBeenCalledWith(
      "",
      expect.objectContaining({ signal: expect.any(AbortSignal) })
    );

    const input = await openCombobox(user);
    expect(await screen.findByText("Sản phẩm 01")).toBeTruthy();
    expect(screen.getByText("Sản phẩm 02")).toBeTruthy();
    expect(popupOf(input)).toBeTruthy();
  });

  it("shows the loading state while the request is pending", async () => {
    const loadOptions = vi.fn(
      () => new Promise<SelectAsyncPage>(() => undefined)
    );
    const user = userEvent.setup();
    render(<Harness loadOptions={loadOptions} />);

    await openCombobox(user);
    expect(await screen.findByText(LABELS.loading)).toBeTruthy();
    expect(screen.queryByText(LABELS.empty)).toBeNull();
  });

  it("shows the empty state (not an error) when the page has no items", async () => {
    const loadOptions = vi.fn().mockResolvedValue({ items: [] });
    const user = userEvent.setup();
    render(<Harness loadOptions={loadOptions} />);

    await openCombobox(user);
    expect(await screen.findByText(LABELS.empty)).toBeTruthy();
    expect(screen.queryByRole("alert")).toBeNull();
    expect(screen.queryByText(LABELS.loading)).toBeNull();
  });

  it("shows an error with retry and recovers on retry", async () => {
    const loadOptions = vi
      .fn()
      .mockRejectedValueOnce(new Error("network"))
      .mockResolvedValueOnce({ items: OPTIONS });
    const user = userEvent.setup();
    render(<Harness loadOptions={loadOptions} />);

    expect(await screen.findByText(LABELS.error)).toBeTruthy();
    const retry = screen.getByRole("button", { name: LABELS.retry });
    await user.click(retry);

    expect(loadOptions).toHaveBeenCalledTimes(2);
    await screen.findByRole("button", { name: "Chọn sản phẩm" });
    await user.click(screen.getByRole("button", { name: "Chọn sản phẩm" }));
    expect(await screen.findByText("Sản phẩm 01")).toBeTruthy();
    expect(screen.queryByText(LABELS.error)).toBeNull();
  });

  it("drops a late response for a superseded query (only the latest shows)", async () => {
    const pending = new Map<string, (page: SelectAsyncPage) => void>();
    const loadOptions = vi.fn(
      (query: string) =>
        new Promise<SelectAsyncPage>((resolve) => {
          pending.set(query, resolve);
        })
    );
    const user = userEvent.setup();
    render(<Harness loadOptions={loadOptions} debounceMs={0} />);

    const input = await openCombobox(user);
    await user.type(input, "a");
    await waitFor(() => expect(pending.has("a")).toBe(true));
    await user.type(input, "b");
    await waitFor(() => expect(pending.has("ab")).toBe(true));

    pending.get("a")?.({ items: [{ value: "a", label: "Kết quả A" }] });
    pending.get("ab")?.({ items: [{ value: "ab", label: "Kết quả AB" }] });

    expect(await screen.findByText("Kết quả AB")).toBeTruthy();
    await waitFor(() => expect(screen.queryByText("Kết quả A")).toBeNull());
  });

  it("resolves the initial label through loadSelected", async () => {
    const loadOptions = vi.fn().mockResolvedValue({ items: [] });
    const loadSelected = vi
      .fn()
      .mockResolvedValue({ value: "sp42", label: "Sản phẩm 42" });
    render(
      <Harness
        initial="sp42"
        loadOptions={loadOptions}
        loadSelected={loadSelected}
      />
    );

    expect(await screen.findByText("Sản phẩm 42")).toBeTruthy();
    expect(loadSelected).toHaveBeenCalledWith("sp42");
  });

  it("multiple: chips render and a chip can be removed", async () => {
    const loadOptions = vi.fn().mockResolvedValue({ items: [] });
    const loadSelected = vi.fn((value: string) =>
      Promise.resolve({
        value,
        label: value === "sp01" ? "Sản phẩm 01" : "Sản phẩm 02",
      })
    );
    const onChange = vi.fn();
    const user = userEvent.setup();
    render(
      <Harness
        multiple
        initial={["sp01", "sp02"]}
        loadOptions={loadOptions}
        loadSelected={loadSelected}
        onChange={onChange}
      />
    );

    expect(await screen.findByText("Sản phẩm 01")).toBeTruthy();
    const removeButtons = screen.getAllByRole("button", { name: LABELS.clear });
    await user.click(removeButtons[0]);

    expect(onChange).toHaveBeenCalledWith(["sp02"]);
  });

  it("minChars gates typed searches but still loads the default page", async () => {
    const loadOptions = vi.fn().mockResolvedValue({ items: [] });
    const user = userEvent.setup();
    render(<Harness loadOptions={loadOptions} minChars={2} debounceMs={0} />);

    expect(loadOptions).toHaveBeenCalledWith("", expect.anything());

    const input = await openCombobox(user);
    await user.type(input, "a");
    await waitFor(() =>
      expect(loadOptions.mock.calls.some((call) => call[0] === "a")).toBe(false)
    );
    await user.type(input, "b");
    await waitFor(() =>
      expect(loadOptions.mock.calls.some((call) => call[0] === "ab")).toBe(true)
    );
  });

  it("has no axe violations in the light and dark themes", async () => {
    const loadOptions = vi.fn().mockResolvedValue({ items: OPTIONS });

    document.documentElement.setAttribute("data-theme", "light");
    const lightUser = userEvent.setup();
    const light = render(<Harness loadOptions={loadOptions} />);
    const lightInput = await openCombobox(lightUser);
    expect(await screen.findByText("Sản phẩm 01")).toBeTruthy();
    expect(await axe(popupOf(lightInput))).toHaveNoViolations();
    light.unmount();

    document.documentElement.setAttribute("data-theme", "dark");
    const darkUser = userEvent.setup();
    render(<Harness loadOptions={loadOptions} />);
    const darkInput = await openCombobox(darkUser);
    expect(await screen.findByText("Sản phẩm 01")).toBeTruthy();
    expect(await axe(popupOf(darkInput))).toHaveNoViolations();
  });
});
