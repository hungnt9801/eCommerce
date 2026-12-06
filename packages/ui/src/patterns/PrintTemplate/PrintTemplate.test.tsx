import { render, screen, within } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import {
  PrintTemplate,
  type PrintLineColumn,
  type PrintLineRow,
} from "./PrintTemplate";

const columns: PrintLineColumn[] = [
  { key: "name", label: "Sản phẩm" },
  { key: "qty", label: "SL", align: "right" },
  { key: "amount", label: "Thành tiền", align: "right" },
];

const rows: PrintLineRow[] = [
  { name: "Áo thun", qty: "2,000", amount: "300.000" },
  { name: "Quần jean", qty: "1,000", amount: "450.000" },
];

function FullDocument() {
  return (
    <PrintTemplate>
      <PrintTemplate.Header title="HOÁ ĐƠN BÁN LẺ" subtitle="HD-0001" compact />
      <PrintTemplate.Meta
        items={[
          { label: "Số", value: "HD-0001" },
          { label: "Ngày", value: "02/12/2026" },
        ]}
        columns={2}
      />
      <PrintTemplate.Lines
        columns={columns}
        rows={rows}
        footerRows={[{ name: "Tổng", qty: "3,000", amount: "750.000" }]}
        labels={{ caption: "Dòng hàng" }}
      />
      <PrintTemplate.Totals
        rows={[
          { label: "Tiền hàng", value: "750.000" },
          { label: "PHẢI TRẢ", value: "750.000", strong: true },
        ]}
      />
      <PrintTemplate.Signatures roles={["Người lập phiếu", "Người giao hàng", "Thủ kho"]} />
      <PrintTemplate.Note>Ghi chú: giao trong giờ hành chính.</PrintTemplate.Note>
      <PrintTemplate.Footer>Cảm ơn quý khách — hẹn gặp lại!</PrintTemplate.Footer>
    </PrintTemplate>
  );
}

describe("PrintTemplate", () => {
  it("renders the document blocks in order", () => {
    const { container } = render(<FullDocument />);
    const title = screen.getByRole("heading", { level: 1 });
    expect(title.textContent).toBe("HOÁ ĐƠN BÁN LẺ");
    expect(container.querySelectorAll(".ui-print-template__meta-row")).toHaveLength(2);
    expect(screen.getByText("Người giao hàng")).not.toBeNull();
    expect(
      screen.getByText("Cảm ơn quý khách — hẹn gặp lại!")
    ).not.toBeNull();
  });

  it("renders nothing for barcode/QR slots by default", () => {
    const { container } = render(
      <PrintTemplate>
        <PrintTemplate.Footer>Hết</PrintTemplate.Footer>
      </PrintTemplate>
    );
    expect(container.querySelector(".ui-print-template__codes")).toBeNull();
  });

  it("renders the reserved slots only when provided", () => {
    const { container } = render(
      <PrintTemplate
        barcodeSlot={<span>Mã vạch</span>}
        qrSlot={<span>Mã QR</span>}
      >
        <PrintTemplate.Footer>Hết</PrintTemplate.Footer>
      </PrintTemplate>
    );
    const codes = container.querySelector(".ui-print-template__codes");
    expect(codes?.textContent).toBe("Mã vạchMã QR");
  });

  it("adds the a4 marker that carries break-after: page", () => {
    const { container, rerender } = render(
      <PrintTemplate width="a4">
        <PrintTemplate.Footer>Phiếu kho</PrintTemplate.Footer>
      </PrintTemplate>
    );
    expect(
      container.querySelector(".ui-print-template")?.getAttribute("data-width")
    ).toBe("a4");

    rerender(
      <PrintTemplate width="receipt">
        <PrintTemplate.Footer>Bill</PrintTemplate.Footer>
      </PrintTemplate>
    );
    expect(
      container.querySelector(".ui-print-template")?.getAttribute("data-width")
    ).toBe("receipt");
  });

  it("renders one row per line and right-aligns numeric columns", () => {
    const { container } = render(<FullDocument />);
    const bodyRows = container.querySelectorAll(
      ".ui-print-template__table tbody tr"
    );
    expect(bodyRows).toHaveLength(rows.length);

    const firstCells = within(bodyRows[0] as HTMLElement).getAllByRole("cell");
    expect(firstCells).toHaveLength(columns.length);
    expect(firstCells[1]?.getAttribute("data-align")).toBe("right");
    expect(firstCells[2]?.getAttribute("data-align")).toBe("right");
    expect(firstCells[0]?.getAttribute("data-align")).toBe("left");

    const headers = container.querySelectorAll(
      ".ui-print-template__table thead th"
    );
    expect(headers).toHaveLength(columns.length);
    headers.forEach((header) => {
      expect(header.getAttribute("scope")).toBe("col");
    });

    expect(
      container.querySelectorAll(".ui-print-template__table tfoot tr")
    ).toHaveLength(1);
  });

  it("renders an empty row when there are no lines", () => {
    const { container } = render(
      <PrintTemplate.Lines
        columns={columns}
        rows={[]}
        labels={{ empty: "Chưa có dòng hàng." }}
      />
    );
    const bodyRows = container.querySelectorAll(
      ".ui-print-template__table tbody tr"
    );
    expect(bodyRows).toHaveLength(1);
    expect(screen.getByText("Chưa có dòng hàng.")).not.toBeNull();
  });

  it("emphasises the strong total row", () => {
    const { container } = render(
      <PrintTemplate.Totals
        rows={[
          { label: "Tiền hàng", value: "750.000" },
          { label: "PHẢI TRẢ", value: "750.000", strong: true },
        ]}
      />
    );
    const strong = container.querySelector(
      ".ui-print-template__total--strong"
    );
    expect(strong?.textContent).toContain("PHẢI TRẢ");
    expect(
      container.querySelectorAll(".ui-print-template__total--strong")
    ).toHaveLength(1);
  });

  it("has no axe violations in the light and dark themes", async () => {
    const { container } = render(
      <div>
        <div data-theme="light">
          <FullDocument />
        </div>
        <div data-theme="dark">
          <FullDocument />
        </div>
      </div>
    );
    expect(await axe(container)).toHaveNoViolations();
  });
});
