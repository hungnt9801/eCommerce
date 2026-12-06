import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

import {
  Table,
  TableBody,
  TableCaption,
  TableCell,
  TableContainer,
  TableFooter,
  TableHead,
  TableHeader,
  TableRow,
} from "./Table";

function Sample() {
  return (
    <TableContainer>
      <Table>
        <TableCaption>Danh sách hàng hoá</TableCaption>
        <TableHeader>
          <TableRow>
            <TableHead sort="asc">Mã</TableHead>
            <TableHead>Tên</TableHead>
            <TableHead numeric sort="desc">
              Số lượng
            </TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          <TableRow selected>
            <TableCell>SP-0001</TableCell>
            <TableCell>Áo thun</TableCell>
            <TableCell numeric>42</TableCell>
          </TableRow>
          <TableRow>
            <TableCell>SP-0002</TableCell>
            <TableCell>Quần jean</TableCell>
            <TableCell numeric>12</TableCell>
          </TableRow>
        </TableBody>
        <TableFooter>
          <TableRow>
            <TableCell>Tổng</TableCell>
            <TableCell>2 mặt hàng</TableCell>
            <TableCell numeric>54</TableCell>
          </TableRow>
        </TableFooter>
      </Table>
    </TableContainer>
  );
}

describe("Table", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <Sample />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <Sample />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("render <table> thật với header scope=col (BR-30)", () => {
    render(<Sample />);

    expect(screen.getByRole("table")).not.toBeNull();
    const headers = screen.getAllByRole("columnheader");
    expect(headers).toHaveLength(3);
    for (const header of headers) {
      expect(header.getAttribute("scope")).toBe("col");
    }
  });

  it("aria-sort phản ánh prop sort, không tự sắp xếp", () => {
    render(<Sample />);

    const [code, , qty] = screen.getAllByRole("columnheader");
    expect(code.getAttribute("aria-sort")).toBe("ascending");
    expect(qty.getAttribute("aria-sort")).toBe("descending");
  });

  it("dòng selected có aria-selected=true", () => {
    render(<Sample />);

    const rows = screen.getAllByRole("row");
    const selected = rows.filter(
      (row) => row.getAttribute("aria-selected") === "true"
    );
    expect(selected).toHaveLength(1);
    expect(selected[0].className).toContain("ui-table__row--selected");
  });

  it("dòng interactive + Enter gọi onActivate", async () => {
    const user = userEvent.setup();
    const onActivate = vi.fn();

    render(
      <TableContainer>
        <Table interactive>
          <TableHeader>
            <TableRow>
              <TableHead>Mã</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            <TableRow onActivate={onActivate}>
              <TableCell>SP-0001</TableCell>
            </TableRow>
          </TableBody>
        </Table>
      </TableContainer>
    );

    await user.tab();
    expect(document.activeElement).toBe(screen.getByRole("row", { name: "SP-0001" }));

    await user.keyboard("{Enter}");
    expect(onActivate).toHaveBeenCalledTimes(1);
  });

  it("ô numeric căn phải qua lớp ngữ nghĩa", () => {
    render(<Sample />);

    const cell = screen.getByText("42");
    expect(cell.className).toContain("ui-table__cell--numeric");
  });
});
