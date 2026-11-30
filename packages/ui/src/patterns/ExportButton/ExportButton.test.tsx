import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { axe } from "jest-axe";
import { afterEach, describe, expect, it, vi } from "vitest";

import {
  ExportButton,
  type ExportButtonLabels,
  type ExportPayload,
} from "./ExportButton";
import { buildCsv, escapeCsvCell, serializeCsv } from "./csv";

const labels: ExportButtonLabels = {
  export: "Xuất dữ liệu",
  exporting: "Đang xuất…",
  empty: "Không có dữ liệu để xuất",
  scopeHint: (count) => `Chỉ xuất ${count} dòng đang tải`,
  error: "Không xuất được tệp",
};

interface Row {
  id: string;
  name: string;
  price: number;
  quote: string;
}

const columns = [
  { key: "name", label: "Tên hàng", csvValue: (row: Row) => row.name },
  { key: "price", label: "Giá bán", csvValue: (row: Row) => String(row.price) },
];

const rows: Row[] = [
  { id: "p1", name: "Áo sơ mi", price: 249000, quote: "" },
  { id: "p2", name: 'Quần "slim"', price: 459000, quote: "" },
];

afterEach(() => {
  vi.restoreAllMocks();
});

describe("csv helpers", () => {
  it("quotes every cell and doubles embedded quotes", () => {
    expect(escapeCsvCell('Quần "slim"')).toBe('"Quần ""slim"""');
    expect(escapeCsvCell("phở; bò")).toBe('"phở; bò"');
  });

  it("joins cells with semicolons and CRLF", () => {
    expect(serializeCsv([["a", "b"], ["c", "d"]])).toBe(
      '"a";"b"\r\n"c";"d"'
    );
  });

  it("builds a BOM + header + body file with a trailing CRLF", () => {
    const csv = buildCsv(columns, rows);
    expect(csv.startsWith("﻿")).toBe(true);
    expect(csv).toContain('"Tên hàng";"Giá bán"');
    expect(csv).toContain('"Áo sơ mi";"249000"');
    expect(csv).toContain('"Quần ""slim""";"459000"');
    expect(csv.endsWith("\r\n")).toBe(true);
  });
});

describe("ExportButton", () => {
  it("is disabled with an explanation when there is nothing to export", () => {
    render(
      <ExportButton<Row>
        columns={columns}
        rows={[]}
        screenSlug="products"
        labels={labels}
      />
    );
    const button = screen.getByRole("button", { name: "Xuất dữ liệu" });
    expect((button as HTMLButtonElement).disabled).toBe(true);
    expect(button.getAttribute("title")).toBe("Không có dữ liệu để xuất");
    expect(button.getAttribute("aria-describedby")).toBeTruthy();
    expect(screen.getAllByText("Không có dữ liệu để xuất")).toHaveLength(1);
  });

  it("emits the CSV payload with BOM, semicolons and CRLF", async () => {
    const onExport = vi.fn();
    render(
      <ExportButton<Row>
        columns={columns}
        rows={rows}
        screenSlug="products"
        labels={labels}
        onExport={onExport}
      />
    );

    fireEvent.click(screen.getByRole("button", { name: "Xuất dữ liệu" }));
    await waitFor(() => expect(onExport).toHaveBeenCalledTimes(1));

    const payload = onExport.mock.calls[0]?.[0] as ExportPayload<Row>;
    expect(payload.filename).toMatch(/^products-\d{4}-\d{2}-\d{2}\.csv$/);
    expect(payload.rows).toHaveLength(2);
    expect(payload.csv.startsWith("﻿")).toBe(true);
    expect(payload.csv).toContain('"Tên hàng";"Giá bán"');
    expect(payload.csv).toContain("\r\n");
    expect(payload.csv).toContain('"Quần ""slim"""');
    const bytes = new Uint8Array(await payload.blob.arrayBuffer());
    expect([bytes[0], bytes[1], bytes[2]]).toEqual([0xef, 0xbb, 0xbf]);
    expect(await payload.blob.text()).toBe(payload.csv.slice(1));
  });

  it("shows loading/aria-busy and ignores a second click", async () => {
    const onExport = vi.fn();
    render(
      <ExportButton<Row>
        columns={columns}
        rows={rows}
        labels={labels}
        onExport={onExport}
      />
    );

    const button = screen.getByRole("button", { name: "Xuất dữ liệu" });
    fireEvent.click(button);
    const busy = screen.getByRole("button", { name: "Đang xuất…" });
    expect(busy.getAttribute("aria-busy")).toBe("true");
    fireEvent.click(busy);

    await waitFor(() => expect(onExport).toHaveBeenCalledTimes(1));
    await waitFor(() =>
      expect(
        screen
          .getByRole("button", { name: "Xuất dữ liệu" })
          .getAttribute("aria-busy")
      ).toBeNull()
    );
  });

  it("uses selection rows and stays disabled until something is selected", async () => {
    const onExport = vi.fn();
    const { rerender } = render(
      <ExportButton<Row>
        columns={columns}
        rows={rows}
        scope="selection"
        labels={labels}
        onExport={onExport}
      />
    );
    expect(
      (screen.getByRole("button", { name: "Xuất dữ liệu" }) as HTMLButtonElement)
        .disabled
    ).toBe(true);

    rerender(
      <ExportButton<Row>
        columns={columns}
        rows={rows}
        selectedRows={[rows[1] as Row]}
        scope="selection"
        labels={labels}
        onExport={onExport}
      />
    );
    fireEvent.click(screen.getByRole("button", { name: "Xuất dữ liệu" }));
    await waitFor(() => expect(onExport).toHaveBeenCalledTimes(1));
    const payload = onExport.mock.calls[0]?.[0] as ExportPayload<Row>;
    expect(payload.rows).toEqual([rows[1]]);
    expect(payload.csv).not.toContain("Áo sơ mi");
  });

  it("warns when only the loaded rows can be exported", () => {
    render(
      <ExportButton<Row>
        columns={columns}
        rows={rows}
        total={1284}
        labels={labels}
        onExport={() => {}}
      />
    );
    expect(screen.getByText("Chỉ xuất 2 dòng đang tải")).toBeTruthy();
  });

  it("downloads a Blob using the URL API when onExport is absent", async () => {
    const createObjectURL = vi.fn(() => "blob:mock");
    Object.assign(URL, {
      createObjectURL,
      revokeObjectURL: vi.fn(),
    });
    const click = vi
      .spyOn(HTMLAnchorElement.prototype, "click")
      .mockImplementation(() => {});

    render(
      <ExportButton<Row>
        columns={columns}
        rows={rows}
        labels={labels}
      />
    );
    fireEvent.click(screen.getByRole("button", { name: "Xuất dữ liệu" }));

    await waitFor(() => expect(click).toHaveBeenCalledTimes(1));
    expect(createObjectURL).toHaveBeenCalledTimes(1);
  });

  it("has no axe violations in the light and dark themes", async () => {
    const { container } = render(
      <div>
        <div data-theme="light">
          <ExportButton<Row>
            columns={columns}
            rows={rows}
            total={1284}
            labels={labels}
            onExport={() => {}}
          />
        </div>
        <div data-theme="dark">
          <ExportButton<Row>
            columns={columns}
            rows={rows}
            labels={labels}
            onExport={() => {}}
          />
        </div>
      </div>
    );
    expect(await axe(container)).toHaveNoViolations();
  });
});
