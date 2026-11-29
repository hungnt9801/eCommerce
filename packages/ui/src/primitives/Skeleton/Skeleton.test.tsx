import { render } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import { Skeleton } from "./Skeleton";

describe("Skeleton", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <Skeleton width={240} height={16} />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <Skeleton width="80%" height={16} />
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("mặc định aria-hidden", () => {
    const { container } = render(<Skeleton width={100} height={12} />);
    const skeleton = container.querySelector(".ui-skeleton");

    expect(skeleton?.getAttribute("aria-hidden")).toBe("true");
  });

  it("width/height number thành px, string giữ nguyên", () => {
    const { container } = render(
      <div>
        <Skeleton className="numeric" width={120} height={20} />
        <Skeleton className="stringy" width="50%" height="1rem" />
      </div>
    );

    const numeric = container.querySelector<HTMLElement>(".numeric");
    const stringy = container.querySelector<HTMLElement>(".stringy");

    expect(numeric?.style.width).toBe("120px");
    expect(numeric?.style.height).toBe("20px");
    expect(stringy?.style.width).toBe("50%");
    expect(stringy?.style.height).toBe("1rem");
  });

  it("radius ghi đè bo góc mặc định", () => {
    const { container } = render(
      <Skeleton className="rounded" radius="var(--radius-full)" />
    );
    const skeleton = container.querySelector<HTMLElement>(".rounded");

    expect(skeleton?.style.borderRadius).toBe("var(--radius-full)");
  });
});
