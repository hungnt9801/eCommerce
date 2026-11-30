import type { StorybookConfig } from "@storybook/nextjs-vite";

/**
 * Storybook của `@ecommerce/ui` — catalog cho `U42-3`/`U44-n` (`01` §7.1).
 * Framework `@storybook/nextjs-vite` + `addon-a11y` + `addon-themes` (`D-329`).
 */
const config: StorybookConfig = {
  stories: [
    "../src/**/*.stories.@(ts|tsx)",
    "../stories/**/*.stories.@(ts|tsx)",
  ],
  addons: ["@storybook/addon-a11y", "@storybook/addon-themes"],
  framework: {
    name: "@storybook/nextjs-vite",
    options: {},
  },
};

export default config;
