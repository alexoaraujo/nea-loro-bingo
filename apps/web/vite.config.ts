import { defineConfig } from "vitest/config";
import react from "@vitejs/plugin-react";

export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      "/api": {
        target: process.env.VITE_API_PROXY ?? "https://localhost:7001",
        changeOrigin: true,
        secure: false
      },
      "/hubs": {
        target: process.env.VITE_API_PROXY ?? "https://localhost:7001",
        changeOrigin: true,
        secure: false,
        ws: true
      }
    }
  },
  test: {
    environment: "jsdom",
    include: ["src/**/*.test.ts", "src/**/*.test.tsx"]
  }
});
