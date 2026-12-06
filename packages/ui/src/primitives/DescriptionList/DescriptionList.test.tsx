import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { DescriptionItem, DescriptionList } from "./DescriptionList";

function BasicList() {
  return (
    <DescriptionList columns={2}>
      <DescriptionItem term="Mã đơn">DH-2026-0012</DescriptionItem>
      <DescriptionItem term="Thành tiền" numeric>
        1,200,000
      </DescriptionItem>
    </DescriptionList>
  );
}

describe("DescriptionList / DescriptionItem", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <BasicList />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <BasicList />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("render cặp <dt>/<dd> đúng vai trò term/definition (BR-39)", () => {
    render(<BasicList />);

    const terms = screen.getAllByRole("term");
    const definitions = screen.getAllByRole("definition");

    expect(terms.map((node) => node.textContent)).toEqual([
      "Mã đơn",
      "Thành tiền",
    ]);
    expect(definitions.map((node) => node.textContent)).toEqual([
      "DH-2026-0012",
      "1,200,000",
    ]);
  });

  it("numeric áp lớp tabular, căn trái", () => {
    const { container } = render(
      <DescriptionList>
        <DescriptionItem term="Số lượng" numeric>
          1,250
        </DescriptionItem>
        <DescriptionItem term="Ghi chú">Không số</DescriptionItem>
      </DescriptionList>
    );

    const values = container.querySelectorAll(".ui-desc-list__value");
    expect(values[0]?.className).toContain("ui-desc-list__value--numeric");
    expect(values[1]?.className).not.toContain(
      "ui-desc-list__value--numeric"
    );
  });

  it("columns 1/2/3 áp đúng lớp lưới, mặc định 1", () => {
    const { container } = render(
      <div>
        <DescriptionList>
          <DescriptionItem term="A">a</DescriptionItem>
        </DescriptionList>
        <DescriptionList columns={2}>
          <DescriptionItem term="B">b</DescriptionItem>
        </DescriptionList>
        <DescriptionList columns={3}>
          <DescriptionItem term="C">c</DescriptionItem>
        </DescriptionList>
      </div>
    );

    expect(container.querySelector(".ui-desc-list--1")).not.toBeNull();
    expect(container.querySelector(".ui-desc-list--2")).not.toBeNull();
    expect(container.querySelector(".ui-desc-list--3")).not.toBeNull();
  });

  it("giá trị rỗng do bên gọi truyền — không tự in “—”", () => {
    const { container } = render(
      <DescriptionList>
        <DescriptionItem term="Mô tả">{""}</DescriptionItem>
      </DescriptionList>
    );

    const value = container.querySelector(".ui-desc-list__value");
    expect(value?.textContent).toBe("");
  });
});
