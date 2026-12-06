import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { PrintPreview, type PrintPreviewLabels } from "./PrintPreview";

const labels: PrintPreviewLabels = { toolbar: "Thanh công cụ in" };

describe("PrintPreview", () => {
  it("renders children inside the paper frame", () => {
    const { container } = render(
      <PrintPreview labels={labels}>
        <p>Nội dung in</p>
      </PrintPreview>
    );
    const paper = container.querySelector(".ui-print-preview__paper");
    expect(paper?.textContent).toBe("Nội dung in");
  });

  it("puts actions in the toolbar region labelled from labels.toolbar", () => {
    const { container } = render(
      <PrintPreview
        labels={labels}
        actions={<button type="button">In</button>}
      >
        <p>Nội dung in</p>
      </PrintPreview>
    );
    const toolbar = screen.getByRole("toolbar", { name: labels.toolbar });
    expect(toolbar.classList.contains("ui-print-preview__toolbar")).toBe(true);
    expect(
      screen.getByRole("button", { name: "In" }).closest(".ui-print-preview__toolbar")
    ).toBe(toolbar);
    expect(toolbar.parentElement).toBe(
      container.querySelector(".ui-print-preview")
    );
  });

  it("omits the toolbar when no actions are passed", () => {
    const { container } = render(
      <PrintPreview labels={labels}>
        <p>Nội dung in</p>
      </PrintPreview>
    );
    expect(container.querySelector(".ui-print-preview__toolbar")).toBeNull();
  });

  it("maps the receipt and a4 widths to data-width", () => {
    const { container, rerender } = render(
      <PrintPreview labels={labels} width="receipt">
        <p>Bill</p>
      </PrintPreview>
    );
    expect(
      container.querySelector(".ui-print-preview")?.getAttribute("data-width")
    ).toBe("receipt");

    rerender(
      <PrintPreview labels={labels} width="a4">
        <p>Phiếu kho</p>
      </PrintPreview>
    );
    expect(
      container.querySelector(".ui-print-preview")?.getAttribute("data-width")
    ).toBe("a4");
  });

  it("applies an explicit pixel width from a number", () => {
    const { container } = render(
      <PrintPreview labels={labels} width={640}>
        <p>Tuỳ chỉnh</p>
      </PrintPreview>
    );
    expect(
      container.querySelector(".ui-print-preview")?.getAttribute("data-width")
    ).toBe("custom");
    const paper = container.querySelector<HTMLElement>(
      ".ui-print-preview__paper"
    );
    expect(paper?.style.width).toBe("640px");
  });

  it("has no axe violations in the light and dark themes", async () => {
    const { container } = render(
      <div>
        <div data-theme="light">
          <PrintPreview
            labels={labels}
            width="receipt"
            actions={<button type="button">In</button>}
          >
            <p>Hoá đơn</p>
          </PrintPreview>
        </div>
        <div data-theme="dark">
          <PrintPreview
            labels={labels}
            width="a4"
            actions={<button type="button">In</button>}
          >
            <p>Phiếu kho</p>
          </PrintPreview>
        </div>
      </div>
    );
    expect(await axe(container)).toHaveNoViolations();
  });
});
