import { useState } from "react";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import { Rating, type RatingLabels } from "./Rating";

const labels: RatingLabels = {
  value: (n) => `${n} trên 5 sao`,
};

function Controlled({ initial = 3 }: { initial?: number }) {
  const [value, setValue] = useState(initial);

  return (
    <Rating value={value} onValueChange={setValue} labels={labels} />
  );
}

describe("Rating", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <Rating value={3} onValueChange={() => {}} labels={labels} />
        <Rating value={3.5} readOnly labels={labels} />
        <Rating value={0} readOnly size="sm" labels={labels} />
      </div>
    );

    expect(await axe(container)).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <Rating value={4} onValueChange={() => {}} labels={labels} />
        <Rating value={2.5} readOnly labels={labels} />
      </div>
    );

    expect(await axe(container)).toHaveNoViolations();
  });

  it("readOnly dùng role=img + aria-label = labels.value(n) (BR-40)", () => {
    render(<Rating value={3} readOnly labels={labels} />);

    const image = screen.getByRole("img", { name: labels.value(3) });
    expect(image.getAttribute("aria-label")).toBe("3 trên 5 sao");
  });

  it("readOnly nhận nửa sao (0.5)", () => {
    const { container } = render(<Rating value={3.5} readOnly labels={labels} />);

    const half = container.querySelectorAll('.ui-rating__star[data-fill="half"]');
    expect(half.length).toBe(1);
    expect(
      container.querySelectorAll('.ui-rating__star[data-fill="full"]').length
    ).toBe(3);
  });

  it("chế độ chọn dùng RadioGroup: 5 radio có nhãn (BR-40)", () => {
    render(<Rating value={2} onValueChange={() => {}} labels={labels} />);

    const radios = screen.getAllByRole("radio");
    expect(radios).toHaveLength(5);
    expect(radios[0].getAttribute("aria-label")).toBe("1 trên 5 sao");
    expect(radios[1].getAttribute("aria-checked")).toBe("true");
  });

  it("mũi tên đổi giá trị qua user-event (BR-40/§4)", async () => {
    const user = userEvent.setup();
    render(<Controlled initial={3} />);

    const checked = screen.getByRole("radio", { name: "3 trên 5 sao" });
    checked.focus();
    await user.keyboard("{ArrowRight}");

    expect(
      screen
        .getByRole("radio", { name: "4 trên 5 sao" })
        .getAttribute("aria-checked")
    ).toBe("true");
  });

  it("bấm một sao gọi onValueChange với số", async () => {
    const user = userEvent.setup();
    const onValueChange = vi.fn();
    render(<Rating value={1} onValueChange={onValueChange} labels={labels} />);

    await user.click(screen.getByRole("radio", { name: "5 trên 5 sao" }));

    expect(onValueChange).toHaveBeenCalledWith(5);
  });

  it("size sm/md áp lớp kích thước", () => {
    const { container } = render(
      <div>
        <Rating value={2} readOnly size="sm" labels={labels} />
        <Rating value={2} readOnly size="md" labels={labels} />
      </div>
    );

    expect(container.querySelectorAll(".ui-rating--sm")).toHaveLength(1);
    expect(container.querySelectorAll(".ui-rating--md")).toHaveLength(1);
  });

  it("labels.value bắt buộc ở kiểu TS (BR-40/§5)", () => {
    const element = (
      // @ts-expect-error — thiếu `labels` phải là lỗi biên dịch (BR-40)
      <Rating value={3} readOnly />
    );

    expect(element).not.toBeNull();
  });
});
