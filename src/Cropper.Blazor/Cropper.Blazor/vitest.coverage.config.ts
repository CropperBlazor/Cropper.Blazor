import { defineConfig } from "vitest/config";

export default defineConfig({
  esbuild: {
    sourcemap: "inline",
  },
  test: {
    globals: true,
    environment: "jsdom",
    include: ["Cropper/**/*.coverage.test.ts"],
    fileParallelism: false,
    isolate: false,
    pool: "forks",
    coverage: {
      provider: "istanbul",
      enabled: false,
      reportsDirectory: "./coverage",
      reporter: ["text", "html", "cobertura", "json"],
      all: true,
      include: [
        "Cropper/commands/cropperCanvasInteropCommands.ts",
        "Cropper/commands/cropperDataInteropCommands.ts",
        "Cropper/commands/cropperImageInteropCommands.ts",
        "Cropper/commands/cropperSelectionInteropCommands.ts",
        "Cropper/commands/cropperViewerInteropCommands.ts",
        "Cropper/constants/cropperInteropConstants.ts",
        "Cropper/helpers/blob-helper.ts",
        "Cropper/helpers/cropper-url-image-helper.ts",
        "Cropper/helpers/cropperEventHelpers.ts",
        "Cropper/helpers/cropperTemplateBuilder.ts",
        "Cropper/services/cropperBackgroundExports.ts",
        "Cropper/services/cropperEventDispatcher.ts",
        "Cropper/services/cropperOptionsApplier.ts",
      ],
      exclude: [
        "**/*.d.ts",
        "**/*.spec.*",
        "**/*.test.*",
        "Cropper/**/*.types.ts",
        "Cropper/types/**",
        "node_modules/**",
        "dist/**",
      ],
    },
  },
});
