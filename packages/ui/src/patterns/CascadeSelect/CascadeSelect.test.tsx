import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { UserEvent } from "@testing-library/user-event";
import { axe } from "jest-axe";
import { useState } from "react";
import { describe, expect, it, vi } from "vitest";

import {
  CascadeSelect,
  type CascadeLevel,
  type CascadeOption,
  type CascadeSelectLabels,
  type CascadeSelectProps,
} from "./CascadeSelect";

const LABELS: CascadeSelectLabels = {
  loading: "Đang tải…",
  empty: "Không có lựa chọn",
  error: "Không tải được danh sách",
  retry: "Thử lại",
  clear: "Xoá",
};

const PROVINCES: CascadeOption[] = [
  { value: "hanoi", label: "Hà Nội" },
  { value: "hcm", label: "TP. Hồ Chí Minh" },
];

const WARDS: Record<string, CascadeOption[]> = {
  hanoi: [{ value: "hoan-kien", label: "Phường Hoàn Kiếm" }],
  hcm: [{ value: "ben-thanh", label: "Phường Bến Thành" }],
};

function makeLevels(
  loadProvinces: CascadeLevel["loadOptions"] = () => Promise.resolve(PROVINCES),
  loadWards: CascadeLevel["loadOptions"] = (parent) =>
    Promise.resolve(parent ? (WARDS[parent] ?? []) : [])
): CascadeLevel[] {
  return [
    {
      key: "province",
      label: "Tỉnh/Thành phố",
      placeholder: "Chọn tỉnh/thành",
      loadOptions: loadProvinces,
    },
    {
      key: "ward",
      label: "Phường/Xã",
      placeholder: "Chọn phường/xã",
      searchable: true,
      loadOptions: loadWards,
    },
  ];
}

function Harness({
  levels,
  initial,
  onChange,
}: {
  levels: CascadeLevel[];
  initial?: (string | null)[];
  onChange?: CascadeSelectProps["onChange"];
}) {
  const [value, setValue] = useState<(string | null)[]>(
    initial ?? levels.map(() => null)
  );
  return (
    <CascadeSelect
      levels={levels}
      value={value}
      onChange={(next, meta) => {
        setValue(next);
        onChange?.(next, meta);
      }}
      labels={LABELS}
    />
  );
}

async function chooseSelectOption(
  user: UserEvent,
  triggerName: string,
  optionName: string
): Promise<void> {
  await user.click(await screen.findByRole("combobox", { name: triggerName }));
  await user.click(await screen.findByRole("option", { name: optionName }));
}

async function chooseComboboxOption(
  user: UserEvent,
  triggerName: string | RegExp,
  optionName: string
): Promise<void> {
  const trigger = screen.getByRole("button", { name: triggerName });
  await waitFor(() => expect((trigger as HTMLButtonElement).disabled).toBe(false));
  await user.click(trigger);
  await user.click(await screen.findByRole("option", { name: optionName }));
}

describe("CascadeSelect", () => {
  it("loads the root level on mount and cascades to the child", async () => {
    const loadProvinces = vi.fn(() => Promise.resolve(PROVINCES));
    const loadWards = vi.fn((parent: string | null) =>
      Promise.resolve(parent ? (WARDS[parent] ?? []) : [])
    );
    const onChange = vi.fn();
    const user = userEvent.setup();
    render(
      <Harness
        levels={makeLevels(loadProvinces, loadWards)}
        onChange={onChange}
      />
    );

    expect(loadProvinces).toHaveBeenCalledWith(
      null,
      expect.objectContaining({ signal: expect.any(AbortSignal) })
    );

    await chooseSelectOption(user, "Tỉnh/Thành phố", "Hà Nội");
    expect(onChange).toHaveBeenCalledWith(["hanoi", null], {
      level: 0,
      option: { value: "hanoi", label: "Hà Nội" },
    });
    await waitFor(() => expect(loadWards).toHaveBeenCalledWith(
      "hanoi",
      expect.objectContaining({ signal: expect.any(AbortSignal) })
    ));

    await chooseComboboxOption(user, /Phường\/Xã/, "Phường Hoàn Kiếm");
    expect(onChange).toHaveBeenLastCalledWith(["hanoi", "hoan-kien"], {
      level: 1,
      option: { value: "hoan-kien", label: "Phường Hoàn Kiếm" },
    });
  });

  it("disables the child level until a parent is chosen", async () => {
    render(<Harness levels={makeLevels()} />);

    const child = screen.getByRole("button", { name: /Phường\/Xã/ });
    expect((child as HTMLButtonElement).disabled).toBe(true);
  });

  it("trims deeper levels when an earlier level changes", async () => {
    const onChange = vi.fn();
    const user = userEvent.setup();
    render(
      <Harness
        levels={makeLevels()}
        initial={["hcm", "ben-thanh"]}
        onChange={onChange}
      />
    );

    await chooseSelectOption(user, "Tỉnh/Thành phố", "Hà Nội");

    expect(onChange).toHaveBeenLastCalledWith(["hanoi", null], {
      level: 0,
      option: { value: "hanoi", label: "Hà Nội" },
    });
  });

  it("moves focus to the child after its options load", async () => {
    const user = userEvent.setup();
    render(<Harness levels={makeLevels()} />);

    await chooseSelectOption(user, "Tỉnh/Thành phố", "Hà Nội");

    const child = screen.getByRole("button", { name: /Phường\/Xã/ });
    await waitFor(() => expect(document.activeElement).toBe(child));
  });

  it("shows an error with retry and recovers", async () => {
    const loadProvinces = vi
      .fn()
      .mockRejectedValueOnce(new Error("network"))
      .mockResolvedValueOnce(PROVINCES);
    const user = userEvent.setup();
    render(<Harness levels={makeLevels(loadProvinces)} />);

    expect(await screen.findByText(LABELS.error)).toBeTruthy();
    await user.click(screen.getByRole("button", { name: LABELS.retry }));

    await waitFor(() => expect(loadProvinces).toHaveBeenCalledTimes(2));
    const trigger = await screen.findByRole("combobox", {
      name: "Tỉnh/Thành phố",
    });
    await waitFor(() =>
      expect((trigger as HTMLButtonElement).disabled).toBe(false)
    );
    await user.click(trigger);
    expect(await screen.findByRole("option", { name: "Hà Nội" })).toBeTruthy();
  });

  it("shows the empty state for a child with no options", async () => {
    const user = userEvent.setup();
    render(<Harness levels={makeLevels(undefined, () => Promise.resolve([]))} />);

    await chooseSelectOption(user, "Tỉnh/Thành phố", "Hà Nội");

    const child = screen.getByRole("button", { name: /Phường\/Xã/ });
    await waitFor(() => expect((child as HTMLButtonElement).disabled).toBe(false));
    await user.click(child);
    expect(await screen.findByText(LABELS.empty)).toBeTruthy();
  });

  it("aborts the previous child request when the parent changes", async () => {
    const signals: AbortSignal[] = [];
    const loadWards = vi.fn(
      (_parent: string | null, context: { signal: AbortSignal }) => {
        signals.push(context.signal);
        return new Promise<CascadeOption[]>(() => undefined);
      }
    );
    const levels = makeLevels(undefined, loadWards);

    const { rerender } = render(
      <CascadeSelect
        levels={levels}
        value={["hanoi", null]}
        onChange={() => undefined}
        labels={LABELS}
      />
    );

    await waitFor(() => expect(signals.length).toBe(1));
    rerender(
      <CascadeSelect
        levels={levels}
        value={["hcm", null]}
        onChange={() => undefined}
        labels={LABELS}
      />
    );

    await waitFor(() => expect(signals.length).toBe(2));
    expect(signals[0]?.aborted).toBe(true);
    expect(signals[1]?.aborted).toBe(false);
  });

  it("ignores a stale child response and applies the latest one", async () => {
    const resolvers = new Map<string, (items: CascadeOption[]) => void>();
    const loadWards = vi.fn(
      (parent: string | null) =>
        new Promise<CascadeOption[]>((resolve) => {
          resolvers.set(parent ?? "null", resolve);
        })
    );
    const user = userEvent.setup();
    render(<Harness levels={makeLevels(undefined, loadWards)} />);

    await chooseSelectOption(user, "Tỉnh/Thành phố", "Hà Nội");
    await waitFor(() => expect(resolvers.has("hanoi")).toBe(true));
    await chooseSelectOption(user, "Tỉnh/Thành phố", "TP. Hồ Chí Minh");
    await waitFor(() => expect(resolvers.has("hcm")).toBe(true));

    resolvers.get("hanoi")?.([{ value: "cu", label: "Kết quả cũ" }]);
    resolvers.get("hcm")?.([{ value: "moi", label: "Kết quả mới" }]);

    const child = screen.getByRole("button", { name: /Phường\/Xã/ });
    await waitFor(() => expect((child as HTMLButtonElement).disabled).toBe(false));
    await user.click(child);
    expect(await screen.findByRole("option", { name: "Kết quả mới" })).toBeTruthy();
    expect(screen.queryByRole("option", { name: "Kết quả cũ" })).toBeNull();
  });

  it("renders hidden named inputs when name is set", () => {
    const { container } = render(
      <CascadeSelect
        levels={makeLevels()}
        value={["hanoi", null]}
        onChange={() => undefined}
        labels={LABELS}
        name="address"
      />
    );

    const hidden = container.querySelectorAll<HTMLInputElement>(
      'input[type="hidden"]'
    );
    expect(Array.from(hidden).map((input) => input.name)).toEqual([
      "address[0]",
      "address[1]",
    ]);
  });

  it("requires levels and labels at the type level", () => {
    // @ts-expect-error — CascadeSelect.levels is required (BR-37)
    const missingLevels = <CascadeSelect value={[]} onChange={() => undefined} labels={LABELS} />;
    // @ts-expect-error — CascadeSelect.labels is required (BR-37)
    const missingLabels = <CascadeSelect levels={makeLevels()} value={[]} onChange={() => undefined} />;
    expect([missingLevels, missingLabels]).toHaveLength(2);
  });

  it("has no axe violations in the light and dark themes", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    const light = render(<Harness levels={makeLevels()} />);
    await waitFor(() => expect(screen.getAllByRole("combobox").length).toBe(1));
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    document.documentElement.setAttribute("data-theme", "dark");
    const dark = render(<Harness levels={makeLevels()} />);
    await waitFor(() => expect(screen.getAllByRole("combobox").length).toBe(1));
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});
