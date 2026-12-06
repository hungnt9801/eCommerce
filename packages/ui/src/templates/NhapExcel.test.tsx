import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import type { ReactElement } from "react";
import { describe, expect, it } from "vitest";

import * as NhapExcel from "../../stories/Templates/NhapExcel.stories";

/**
 * Mẫu trang nhập Excel (`Templates/NhapExcel`, BR-23/§3.6.4): render + axe
 * sáng/tối. `render()` chỉ dựng bước đầu (tệp); các story còn lại đi tiếp bằng
 * `play` của Storybook nên ở đây kiểm cấu trúc `PageHeader` + `ImportWizard`
 * 5 bước và dữ liệu giả (không API).
 */
interface TemplateStory {
  name: string;
  story: unknown;
}

const STORIES: TemplateStory[] = [
  { name: "Upload", story: NhapExcel.Upload },
  { name: "MapColumns", story: NhapExcel.MapColumns },
  { name: "PreviewErrors", story: NhapExcel.PreviewErrors },
  { name: "Result", story: NhapExcel.Result },
  { name: "AllOrNothing", story: NhapExcel.AllOrNothing },
];

function renderStory(story: unknown): ReactElement {
  const renderFn = (story as { render?: () => ReactElement }).render;
  if (!renderFn) throw new Error("Template story thiếu render()");
  return renderFn();
}

describe.each(STORIES)("Templates/NhapExcel — $name", ({ story }) => {
  it("axe — theme sáng không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    const { container } = render(renderStory(story));

    expect(await axe(container)).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    document.documentElement.setAttribute("data-theme", "dark");
    const { container } = render(renderStory(story));

    expect(await axe(container)).toHaveNoViolations();
  });
});

describe("Templates/NhapExcel — cấu trúc §3.6.4", () => {
  it("PageHeader → ImportWizard 5 bước", () => {
    const { container } = render(renderStory(NhapExcel.Upload));

    expect(
      screen.getByRole("heading", {
        level: 1,
        name: "Nhập đối soát COD từ tệp",
      })
    ).not.toBeNull();
    expect(container.querySelector(".ui-import-wizard")).not.toBeNull();
    expect(container.querySelectorAll(".ui-steps__item")).toHaveLength(5);
  });

  it("bước đầu là chọn tệp (upload input, chưa gọi API)", () => {
    render(renderStory(NhapExcel.Upload));

    expect(screen.getByTestId("ui-file-upload-input")).not.toBeNull();
    expect(
      screen.getByRole("button", { name: "Tiếp" })
    ).not.toBeNull();
  });
});
