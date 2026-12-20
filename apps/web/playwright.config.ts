import { defineConfig } from "@playwright/test";

export default defineConfig({
  testDir: "./e2e",
  testMatch: "**/*.spec.ts",
  timeout: 30_000,
  expect: { timeout: 5_000 },
  fullyParallel: true,
  reporter: "line",
  use: {
    browserName: "chromium",
    headless: true,
    timezoneId: "America/Sao_Paulo",
    viewport: { width: 1280, height: 900 }
  }
});
