import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import { Pagination, paginationRange, type PaginationLabels } from "./Pagination";

const labels: PaginationLabels = {
  range: (from, to, total) =>
    total === 0 ? `0 / ${total}` : `${from}–${to} / ${total}`,
  pageOf: (page, pageCount) => `Trang ${page}/${pageCount}`,
  pageSize: "Số dòng",
  prev: "Trước",
  next: "Sau",
};

function buttonDisabled(element: HTMLElement): boolean {
  return (element as HTMLButtonElement).disabled;
}

function renderPagination(
  props: Partial<Parameters<typeof Pagination>[0]> = {}
) {
  return render(<Pagination page={1} total={158} labels={labels} {...props} />);
}

describe("Pagination", () => {
  it("shows the 1–20 / 158 range and a real disabled prev button on page 1", () => {
    renderPagination();

    expect(screen.getByText("1–20 / 158")).toBeTruthy();
    expect(buttonDisabled(screen.getByRole("button", { name: "Trước" }))).toBe(true);
    expect(buttonDisabled(screen.getByRole("button", { name: "Sau" }))).toBe(false);
    expect(screen.getByText("Trang 1/8")).toBeTruthy();
  });

  it("disables next on the last page and emits the previous page", async () => {
    const user = userEvent.setup();
    const onPageChange = vi.fn();
    renderPagination({ page: 8, onPageChange });

    expect(screen.getByText("141–158 / 158")).toBeTruthy();
    expect(buttonDisabled(screen.getByRole("button", { name: "Sau" }))).toBe(true);

    await user.click(screen.getByRole("button", { name: "Trước" }));
    expect(onPageChange).toHaveBeenCalledTimes(1);
    expect(onPageChange).toHaveBeenCalledWith(7);
  });

  it("emits the next page without navigating itself", async () => {
    const user = userEvent.setup();
    const onPageChange = vi.fn();
    renderPagination({ page: 3, onPageChange });

    await user.click(screen.getByRole("button", { name: "Sau" }));
    expect(onPageChange).toHaveBeenCalledWith(4);
  });

  it("renders 0 / 0 with both buttons disabled when there is no data", () => {
    renderPagination({ total: 0 });

    expect(screen.getByText("0 / 0")).toBeTruthy();
    expect(buttonDisabled(screen.getByRole("button", { name: "Trước" }))).toBe(true);
    expect(buttonDisabled(screen.getByRole("button", { name: "Sau" }))).toBe(true);
    expect(screen.queryByText(/Trang/)).toBeNull();
  });

  it("emits page size 50 from the 20/50/100 select", async () => {
    const user = userEvent.setup();
    const onPageSizeChange = vi.fn();
    renderPagination({ onPageSizeChange });

    await user.click(screen.getByRole("combobox"));
    await user.click(screen.getByRole("option", { name: "50" }));

    expect(onPageSizeChange).toHaveBeenCalledWith(50);
  });

  it("locks every control when disabled", () => {
    renderPagination({ page: 2, disabled: true });

    expect(buttonDisabled(screen.getByRole("button", { name: "Trước" }))).toBe(true);
    expect(buttonDisabled(screen.getByRole("button", { name: "Sau" }))).toBe(true);
    expect(buttonDisabled(screen.getByRole("combobox"))).toBe(true);
  });

  it("computes clamped ranges when the page runs past the last page", () => {
    expect(paginationRange(99, 20, 158)).toEqual({
      from: 141,
      to: 158,
      page: 8,
      pageCount: 8,
    });
    expect(paginationRange(1, 50, 158)).toEqual({
      from: 1,
      to: 50,
      page: 1,
      pageCount: 4,
    });
    expect(paginationRange(1, 20, 0)).toEqual({
      from: 0,
      to: 0,
      page: 1,
      pageCount: 1,
    });
  });

  it("has no axe violations in the light and dark themes", async () => {
    const { container } = render(
      <div>
        <div data-theme="light">
          <Pagination page={2} total={158} labels={labels} />
        </div>
        <div data-theme="dark">
          <Pagination page={2} total={158} labels={labels} />
        </div>
      </div>
    );

    expect(await axe(container)).toHaveNoViolations();
  });
});
