import { render, screen } from "@testing-library/react";
import { axe } from "jest-axe";
import { describe, expect, it } from "vitest";

import {
  Card,
  CardActions,
  CardContent,
  CardDescription,
  CardFooter,
  CardHeader,
  CardTitle,
} from "./Card";

describe("Card", () => {
  it("axe — theme sáng không vi phạm", async () => {
    const { container } = render(
      <div data-theme="light">
        <Card>
          <CardHeader>
            <div>
              <CardTitle>Tiêu đề thẻ</CardTitle>
              <CardDescription>Mô tả thẻ</CardDescription>
            </div>
            <CardActions>
              <button type="button">Sửa</button>
            </CardActions>
          </CardHeader>
          <CardContent>Nội dung</CardContent>
          <CardFooter>
            <button type="button">Lưu</button>
          </CardFooter>
        </Card>
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("axe — theme tối không vi phạm", async () => {
    const { container } = render(
      <div data-theme="dark">
        <Card>
          <CardTitle as="h2">Tiêu đề thẻ</CardTitle>
          <CardContent>Nội dung</CardContent>
        </Card>
      </div>
    );

    const results = await axe(container);

    expect(results).toHaveNoViolations();
  });

  it("CardTitle mặc định là h3", () => {
    render(<CardTitle>Tiêu đề</CardTitle>);

    expect(
      screen.getByRole("heading", { level: 3, name: "Tiêu đề" })
    ).not.toBeNull();
  });

  it("CardTitle honour as=h2/h4", () => {
    render(
      <>
        <CardTitle as="h2">Cấp hai</CardTitle>
        <CardTitle as="h4">Cấp bốn</CardTitle>
      </>
    );

    expect(
      screen.getByRole("heading", { level: 2, name: "Cấp hai" })
    ).not.toBeNull();
    expect(
      screen.getByRole("heading", { level: 4, name: "Cấp bốn" })
    ).not.toBeNull();
  });

  it("padding none bỏ padding thẻ", () => {
    const { container } = render(<Card padding="none">Nội dung</Card>);

    expect(container.firstElementChild?.className).toContain("ui-card--flush");
  });
});
