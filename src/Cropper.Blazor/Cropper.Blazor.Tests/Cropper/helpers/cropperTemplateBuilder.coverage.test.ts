import { describe, expect, it } from "vitest";
import { ACTION_MOVE, ACTION_NONE, ACTION_SELECT } from "cropperjs";
import {
  booleanAttribute,
  escapeAttribute,
  getCanvasAction,
  getInitialCoverage,
  getSelectionMoveAction,
  numberAttribute,
  slottableAttribute,
  stringAttribute,
} from "../../../Cropper.Blazor/Cropper/helpers/cropperOptionResolvers";
import {
  buildCropperTemplate,
  getResizeHandles,
  resizeHandleAttributes,
} from "../../../Cropper.Blazor/Cropper/helpers/cropperTemplateBuilder";

describe("cropperTemplateBuilder coverage", () => {
  // --- action and attribute helpers ---
    it("resolves canvas drag actions and selection move actions", () => {
      expect(getCanvasAction("crop")).toBe(ACTION_SELECT);
      expect(getCanvasAction(ACTION_SELECT)).toBe(ACTION_SELECT);
      expect(getCanvasAction(ACTION_MOVE)).toBe(ACTION_MOVE);
      expect(getCanvasAction("rotate")).toBe("rotate");
      expect(getCanvasAction("scale")).toBe("scale");
      expect(getCanvasAction("transform")).toBe("transform");
      expect(getCanvasAction("ne-resize")).toBe("ne-resize");
      expect(getCanvasAction("none")).toBe(ACTION_NONE);
      expect(getCanvasAction("other")).toBe(ACTION_NONE);
      expect(getCanvasAction(null)).toBe(ACTION_NONE);

      expect(getSelectionMoveAction(ACTION_NONE)).toBe(ACTION_NONE);
      expect(getSelectionMoveAction(ACTION_MOVE)).toBe(ACTION_MOVE);
      expect(getSelectionMoveAction(ACTION_SELECT)).toBe(ACTION_SELECT);
      expect(getSelectionMoveAction("rotate")).toBe("rotate");
      expect(getSelectionMoveAction("scale")).toBe("scale");
      expect(getSelectionMoveAction("transform")).toBe("transform");
      expect(getSelectionMoveAction("ne-resize")).toBe("ne-resize");
      expect(getSelectionMoveAction(undefined)).toBe(ACTION_MOVE);
      expect(getSelectionMoveAction(null)).toBe(ACTION_MOVE);
      expect(getSelectionMoveAction("other")).toBe(ACTION_MOVE);
    });

    it("computes initial coverage from autoCrop and autoCropArea", () => {
      expect(getInitialCoverage({ autoCrop: false } as any)).toBe(0);
      expect(getInitialCoverage({ autoCropArea: 0.8 } as any)).toBe(0.8);
      expect(getInitialCoverage({} as any)).toBe(0.5);
    });

    it("formats and escapes boolean, numeric, and string HTML attributes", () => {
      expect(booleanAttribute("hidden", true)).toBe("hidden");
      expect(booleanAttribute("hidden", false)).toBe("");
      expect(numberAttribute("x", 12)).toBe('x="12"');
      expect(numberAttribute("x", null)).toBe("");
      expect(escapeAttribute('a&b"c<d>')).toBe("a&amp;b&quot;c&lt;d&gt;");
      expect(stringAttribute("alt", "")).toBe("");
      expect(stringAttribute("alt", "hi")).toBe('alt="hi"');
      expect(slottableAttribute(false)).toBe('slottable="false"');
      expect(slottableAttribute(true)).toBe("");
      expect(slottableAttribute(undefined)).toBe("");
    });

    it("builds resize handles and attributes based on options", () => {
      expect(getResizeHandles({ cropBoxResizable: false } as any)).toBe("");
      expect(resizeHandleAttributes({ resizeHandleHidden: true } as any)).toContain("hidden");
      expect(resizeHandleAttributes({ resizeHandleOptions: { plain: true } } as any)).toContain(
        "plain",
      );
      expect(
        buildCropperTemplate({
          moveHandleOptions: { action: "rotate", plain: true },
          resizeHandleOptions: { plain: true },
        } as any),
      ).toContain('action="rotate" plain');
    });

  // --- buildCropperTemplate ---
    it("builds default template when options are null or empty", () => {
      expect(buildCropperTemplate(null)).toContain("<cropper-canvas");

      const defaultTpl = buildCropperTemplate({} as any);
      expect(defaultTpl).toContain("<cropper-canvas");
      expect(defaultTpl).toContain("<cropper-shade");
      expect(defaultTpl).toContain("<cropper-grid");
      expect(defaultTpl).toContain("<cropper-crosshair");
    });

    it("omits optional visual elements and serializes full v2 nested options", () => {
      const minimalTpl = buildCropperTemplate({
        correlationId: "cid-1",
        modal: false,
        guides: false,
        center: false,
        highlight: false,
        autoCrop: false,
        canvasOptions: {
          hidden: true,
          background: false,
          disabled: true,
          scaleStep: 0.2,
          themeColor: "#111",
          shadowRootMode: "open",
          slottable: true,
        },
        imageOptions: {
          hidden: true,
          rotatable: false,
          scalable: false,
          skewable: false,
          translatable: false,
          initialFit: "contain",
          maxFit: "cover",
          minFit: "contain",
          maxInset: "0",
          minInset: "0",
          zoomAroundCenter: true,
          alt: "img",
          crossOrigin: "anonymous",
          loading: "lazy",
          decoding: "async",
          elementtiming: "hero-img",
          fetchPriority: "high",
          referrerPolicy: "no-referrer",
          srcSet: "a.jpg 1x, b.jpg 2x",
          sizes: "100vw",
          themeColor: "#123",
          shadowRootMode: "open",
          slottable: true,
        },
        shadeOptions: {
          hidden: false,
          x: 1,
          y: 2,
          width: 3,
          height: 4,
          borderRadius: "5px",
          themeColor: "#222",
          shadowRootMode: "open",
          slottable: true,
        },
        handleOptions: {
          action: "rotate",
          hidden: true,
          plain: false,
          themeColor: "#333",
          shadowRootMode: "open",
          slottable: true,
        },
        selectionOptions: {
          active: true,
          hidden: true,
          x: 1,
          y: 2,
          width: 3,
          height: 4,
          initialCoverage: 0.7,
          aspectRatio: 1,
          borderRadius: "4px",
          initialAspectRatio: 1,
          dynamic: true,
          linked: true,
          maxInset: "1px",
          minInset: "1px",
          movable: false,
          resizable: false,
          resizeAroundCenter: true,
          zoomable: true,
          zoomAroundCenter: true,
          multiple: true,
          keyboard: true,
          outlined: true,
          precise: true,
          themeColor: "#abc",
          shadowRootMode: "open",
          slottable: true,
        },
        gridOptions: {
          hidden: true,
          rows: 4,
          columns: 4,
          bordered: false,
          covered: false,
          themeColor: "#444",
          shadowRootMode: "open",
          slottable: true,
        },
        crosshairOptions: {
          hidden: true,
          centered: false,
          themeColor: "#555",
          shadowRootMode: "open",
          slottable: true,
        },
        moveHandleOptions: {
          action: "none",
          hidden: true,
          themeColor: "#666",
          shadowRootMode: "open",
          slottable: true,
        },
        resizeHandleOptions: {
          hidden: true,
          themeColor: "#777",
          shadowRootMode: "open",
          slottable: true,
        },
      } as any);

      expect(minimalTpl).not.toContain("<cropper-shade");
      expect(minimalTpl).not.toContain("<cropper-grid");
      expect(minimalTpl).not.toContain("<cropper-crosshair");
      expect(minimalTpl).toContain('crossorigin="anonymous"');
      expect(minimalTpl).toContain('loading="lazy"');
      expect(minimalTpl).toContain('decoding="async"');
      expect(minimalTpl).toContain('fetchpriority="high"');
      expect(minimalTpl).toContain('referrerpolicy="no-referrer"');
      expect(minimalTpl).toContain('srcset="a.jpg 1x, b.jpg 2x"');
      expect(minimalTpl).toContain('sizes="100vw"');
      expect(minimalTpl).toContain('shadow-root-mode="open"');
      expect(minimalTpl).toContain('action="rotate"');
      expect(minimalTpl).toContain("active");
    });

    it("renders multiple selectionsOptions with indexed IDs and per-selection nested child options", () => {
      const multiTpl = buildCropperTemplate({
        correlationId: "multi-1",
        selectionsOptions: [
          {
            x: 10,
            y: 20,
            width: 100,
            height: 80,
            active: true,
            gridOptions: { rows: 4, columns: 4 },
            crosshairOptions: { centered: false },
            moveHandleOptions: { action: "move" },
            resizeHandleOptions: { themeColor: "#abc" },
          },
          {
            x: 150,
            y: 60,
            width: 90,
            height: 90,
            resizable: false,
          },
        ],
      } as any);

      expect(multiTpl).toContain('id="cropper-selection-multi-1"');
      expect(multiTpl).toContain('id="cropper-selection-multi-1-1"');
      expect(multiTpl).toContain('rows="4"');
      expect(multiTpl).toContain('theme-color="#abc"');
    });

    it('emits slottable="false" when slottable is disabled on canvas or selection', () => {
      const tpl = buildCropperTemplate({
        canvasOptions: { slottable: false },
        selectionOptions: { slottable: false },
      } as any);

      expect(tpl).toMatch(/<cropper-canvas[^>]*slottable="false"/);
      expect(tpl).toMatch(/<cropper-selection[^>]*slottable="false"/);
    });
});
