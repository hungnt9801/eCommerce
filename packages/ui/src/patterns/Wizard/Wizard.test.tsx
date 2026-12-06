import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { useState } from "react";
import { describe, expect, it, vi } from "vitest";

import {
  Wizard,
  WizardStep,
  type WizardLabels,
  type WizardStepDef,
} from "./Wizard";

const LABELS: WizardLabels = {
  next: "Tiếp",
  back: "Quay lại",
  submit: "Hoàn tất",
  cancel: "Huỷ",
  stepOf: (index, total) => `Bước ${index}/${total}`,
  stepError: "Bước này còn lỗi",
  stepsAriaLabel: "Các bước",
  stepStatus: {
    statusComplete: "Đã xong",
    statusCurrent: "Đang làm",
    statusUpcoming: "Chưa tới",
    statusError: "Có lỗi",
  },
};

const STEPS: WizardStepDef[] = [
  { id: "a", title: "Bước một", description: "Bước thứ nhất" },
  { id: "b", title: "Bước hai" },
  { id: "c", title: "Bước ba" },
];

interface HarnessProps {
  initial?: string;
  canGoNext?: (id: string) => boolean | Promise<boolean>;
  onSubmit?: () => void | Promise<void>;
  onCancel?: () => void;
  stepErrors?: Record<string, string>;
  allowStepClick?: boolean;
  onStepChange?: (id: string) => void;
}

function Harness({
  initial = "a",
  canGoNext,
  onSubmit,
  onCancel,
  stepErrors,
  allowStepClick,
  onStepChange,
}: HarnessProps) {
  const [current, setCurrent] = useState(initial);

  return (
    <>
      <Wizard
        steps={STEPS}
        current={current}
        onStepChange={(id) => {
          setCurrent(id);
          onStepChange?.(id);
        }}
        canGoNext={canGoNext}
        onSubmit={onSubmit}
        onCancel={onCancel}
        stepErrors={stepErrors}
        allowStepClick={allowStepClick}
        labels={LABELS}
      >
        <WizardStep id="a">
          <label>
            Mã sản phẩm
            <input aria-label="Mã sản phẩm" defaultValue="" />
          </label>
        </WizardStep>
        <WizardStep id="b">
          <p>Nội dung bước hai</p>
        </WizardStep>
        <WizardStep id="c">
          <p>Nội dung bước ba</p>
        </WizardStep>
      </Wizard>
    </>
  );
}

function nextButton(): HTMLButtonElement {
  return screen.getByRole("button", { name: LABELS.next }) as HTMLButtonElement;
}

describe("Wizard", () => {
  it("renders the active step, indicator and 1-based announcement", () => {
    render(<Harness />);

    expect(
      screen.getByRole("heading", { name: "Bước một", level: 2 })
    ).toBeTruthy();
    expect(screen.getByTestId("ui-wizard-announce").textContent).toBe(
      "Bước 1/3"
    );
    const list = screen.getByRole("list", { name: "Các bước" });
    expect(list.querySelector('[aria-current="step"]')).toBeTruthy();
    expect(
      screen
        .getByText("Nội dung bước hai")
        .closest(".ui-wizard__step")
        ?.hasAttribute("hidden")
    ).toBe(true);
  });

  it("keeps the typed value when moving forward and back", async () => {
    const user = userEvent.setup();
    render(<Harness />);

    const input = screen.getByLabelText("Mã sản phẩm");
    await user.type(input, "SP-0001");
    await user.click(nextButton());

    expect(
      screen.getByRole("heading", { name: "Bước hai" })
    ).toBeTruthy();
    expect(screen.getByTestId("ui-wizard-announce").textContent).toBe(
      "Bước 2/3"
    );

    await user.click(screen.getByRole("button", { name: LABELS.back }));

    expect(
      screen.getByRole("heading", { name: "Bước một" })
    ).toBeTruthy();
    expect(
      (screen.getByLabelText("Mã sản phẩm") as HTMLInputElement).value
    ).toBe("SP-0001");
  });

  it("focuses the step title after a step change", async () => {
    const user = userEvent.setup();
    render(<Harness />);

    await user.click(nextButton());

    await waitFor(() =>
      expect(document.activeElement).toBe(
        screen.getByTestId("ui-wizard-title")
      )
    );
  });

  it("blocks Tiếp when canGoNext resolves false", async () => {
    const user = userEvent.setup();
    const onChange = vi.fn();
    const gate = vi.fn(async () => false);
    render(<Harness canGoNext={gate} onStepChange={onChange} />);

    await user.click(nextButton());

    await waitFor(() => expect(gate).toHaveBeenCalledWith("a"));
    expect(onChange).not.toHaveBeenCalled();
    expect(screen.getByRole("heading", { name: "Bước một" })).toBeTruthy();
  });

  it("calls a pending canGoNext once even when Tiếp is clicked twice", async () => {
    const user = userEvent.setup();
    const onChange = vi.fn();
    let resolveGate: ((allowed: boolean) => void) | undefined;
    const gate = vi.fn(
      () =>
        new Promise<boolean>((resolve) => {
          resolveGate = resolve;
        })
    );
    render(<Harness canGoNext={gate} onStepChange={onChange} />);

    await user.click(nextButton());
    await user.click(nextButton());

    expect(gate).toHaveBeenCalledTimes(1);
    resolveGate?.(true);

    await waitFor(() =>
      expect(screen.getByRole("heading", { name: "Bước hai" })).toBeTruthy()
    );
    expect(onChange).toHaveBeenCalledTimes(1);
    expect(onChange).toHaveBeenCalledWith("b");
  });

  it("shows a danger Alert at the top of a step with errors", () => {
    const { container } = render(
      <Harness
        initial="b"
        stepErrors={{ b: "Mã cửa hàng đã tồn tại." }}
      />
    );

    const alert = screen.getByRole("alert");
    expect(alert.textContent).toContain(LABELS.stepError as string);
    expect(alert.textContent).toContain("Mã cửa hàng đã tồn tại.");
    expect(
      container.querySelector('[data-status="error"]')
    ).toBeTruthy();
  });

  it("does not make steps clickable by default", () => {
    render(<Harness onStepChange={() => undefined} />);

    expect(
      screen.queryByRole("button", { name: "Bước hai" })
    ).toBeNull();
  });

  it("changes step from the indicator when allowStepClick is set", async () => {
    const user = userEvent.setup();
    const onChange = vi.fn();
    render(<Harness initial="c" allowStepClick onStepChange={onChange} />);

    await user.click(screen.getByRole("button", { name: "Bước một" }));

    expect(onChange).toHaveBeenCalledWith("a");
  });

  it("calls onSubmit once from the last step even on a double click", async () => {
    const user = userEvent.setup();
    let resolveSubmit: (() => void) | undefined;
    const onSubmit = vi.fn(
      () =>
        new Promise<void>((resolve) => {
          resolveSubmit = resolve;
        })
    );
    render(<Harness initial="c" onSubmit={onSubmit} />);

    const submit = screen.getByRole("button", {
      name: LABELS.submit,
    }) as HTMLButtonElement;
    await user.click(submit);
    await user.click(submit);

    expect(onSubmit).toHaveBeenCalledTimes(1);
    resolveSubmit?.();
    await waitFor(() => expect(submit.getAttribute("aria-busy")).toBeNull());
  });

  it("calls onCancel from the ghost action", async () => {
    const user = userEvent.setup();
    const onCancel = vi.fn();
    render(<Harness onCancel={onCancel} />);

    await user.click(screen.getByRole("button", { name: LABELS.cancel }));
    expect(onCancel).toHaveBeenCalledTimes(1);
  });

  it("requires steps and labels at the type level", () => {
    // @ts-expect-error — Wizard.steps is required (BR-37)
    const missingSteps = <Wizard current="a" labels={LABELS} />;
    // @ts-expect-error — Wizard.labels is required (BR-37)
    const missingLabels = <Wizard steps={STEPS} current="a" />;
    expect(missingSteps).toBeTruthy();
    expect(missingLabels).toBeTruthy();
  });

  it("has no axe violations in the light and dark themes", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    const light = render(
      <Harness
        initial="b"
        stepErrors={{ b: "Khoá API không đúng định dạng." }}
      />
    );
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    document.documentElement.setAttribute("data-theme", "dark");
    const dark = render(<Harness />);
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});
