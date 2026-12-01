import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Input } from "../../primitives/Input/Input";
import { getFormFieldId } from "../FormItem/FormItem";
import { FormErrorSummary } from "./FormErrorSummary";

const LABELS = {
  summaryTitle: "Không lưu được — kiểm tra các trường được đánh dấu.",
  summaryMore: (remaining: number) => `và ${remaining} lỗi khác`,
};

const ERRORS_FIELDS = ["code", "unitPrice", "quantity", "phone", "email", "note", "tag"];

function Harness({ count = 2 }: { count?: number }) {
  const errors = ERRORS_FIELDS.slice(0, count).map((name) => ({
    name,
    message: `${name} không hợp lệ.`,
  }));
  return (
    <div>
      <FormErrorSummary errors={errors} labels={LABELS} />
      {ERRORS_FIELDS.slice(0, count).map((name) => (
        <label key={name} htmlFor={getFormFieldId(name)}>
          {name}
          <Input id={getFormFieldId(name)} name={name} />
        </label>
      ))}
    </div>
  );
}

describe("FormErrorSummary", () => {
  it("renders nothing when there are no errors", () => {
    const { container } = render(
      <FormErrorSummary errors={[]} labels={LABELS} />
    );
    expect(container.firstChild).toBeNull();
  });

  it("announces as an alert and moves focus to the chosen field", async () => {
    const user = userEvent.setup();
    render(<Harness />);

    expect(screen.getByRole("alert")).toBeTruthy();
    expect(screen.getByText(LABELS.summaryTitle)).toBeTruthy();

    const buttons = screen.getAllByRole("button");
    await user.click(buttons[1]);
    expect(document.activeElement).toBe(
      document.getElementById(getFormFieldId("unitPrice"))
    );
  });

  it("supports keyboard activation of an error link", async () => {
    const user = userEvent.setup();
    render(<Harness />);

    await user.tab();
    expect(document.activeElement).toBe(screen.getAllByRole("button")[0]);
    await user.keyboard("{Enter}");
    expect(document.activeElement).toBe(
      document.getElementById(getFormFieldId("code"))
    );
  });

  it("caps the visible rows and shows the remaining count", () => {
    render(<Harness count={7} />);
    expect(screen.getAllByRole("button")).toHaveLength(5);
    expect(screen.getByText("và 2 lỗi khác")).toBeTruthy();
  });

  it("has no axe violations in the light and dark themes", async () => {
    const light = render(
      <div data-theme="light">
        <Harness />
      </div>
    );
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    const dark = render(
      <div data-theme="dark">
        <Harness />
      </div>
    );
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});
