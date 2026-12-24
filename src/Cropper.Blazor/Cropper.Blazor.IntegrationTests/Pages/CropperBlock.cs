using OpenQA.Selenium;

namespace Cropper.Blazor.IntegrationTests.Pages;

internal sealed class CropperBlock : BasePageObject
{
    public CropperBlock(SeleniumTestFixture fixture) : base(fixture)
    {
    }

    public void ScrollToCropper()
    {
        Fixture.ExecuteScript<object>("document.querySelector('cropper-canvas')?.scrollIntoView({ block: 'center', inline: 'center' });");
    }

    public void ScrollToCustomElementsPanel()
    {
        ClickByTestId("inspector-tab-elements");
        Fixture.WaitForElement(By.CssSelector("[data-testid='v2-custom-elements-panel']"));
        Fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"v2-custom-elements-panel\"]')?.scrollIntoView({ block: 'center', inline: 'center' });");
    }

    public T GetProperty<T>(string selector, string propertyName)
    {
        return Fixture.ExecuteScript<T>(
            "const element = document.querySelector(arguments[0]); return element ? element[arguments[1]] : null;",
            selector,
            propertyName);
    }

    public string GetAttribute(string selector, string attributeName)
    {
        return Fixture.ExecuteScript<string>(
            "const element = document.querySelector(arguments[0]); return element?.getAttribute(arguments[1]) ?? '';",
            selector,
            attributeName);
    }

    public long GetSelectionCount()
    {
        return Fixture.ExecuteScript<long>("return document.querySelectorAll('.img-container cropper-selection').length;");
    }

    public decimal GetSelectionWidth(int index = 0)
    {
        object value = Fixture.ExecuteScript<object>(
            "const list = Array.from(document.querySelectorAll('.img-container cropper-selection')); return list[arguments[0]]?.width ?? 0;",
            index);
        return Convert.ToDecimal(value);
    }

    public decimal GetSelectionHeight(int index = 0)
    {
        object value = Fixture.ExecuteScript<object>(
            "const list = Array.from(document.querySelectorAll('.img-container cropper-selection')); return list[arguments[0]]?.height ?? 0;",
            index);
        return Convert.ToDecimal(value);
    }

    public decimal GetSelectionAspectRatio(int index = 0)
    {
        object value = Fixture.ExecuteScript<object>(
            "const list = Array.from(document.querySelectorAll('.img-container cropper-selection'));" +
            "const s = list[arguments[0]]; return (!s || !s.height) ? 0 : s.width / s.height;",
            index);
        return Convert.ToDecimal(value);
    }

    public decimal GetActiveSelectionDimension(string dimension)
    {
        object value = Fixture.ExecuteScript<object>(
            "const list = Array.from(document.querySelectorAll('cropper-selection'));" +
            "const s = list.find(item => item.active) ?? list[0];" +
            "return !s ? 0 : (arguments[0] === 'width' ? s.width : s.height);",
            dimension);
        return Convert.ToDecimal(value);
    }

    public decimal GetImageZoomRatio()
    {
        object value = Fixture.ExecuteScript<object>(
            "const img = document.querySelector('cropper-image');" +
            "if (!img) return 0; const t = img.$getTransform(); return Math.hypot(t[0] || 0, t[1] || 0);");
        return Convert.ToDecimal(value);
    }

    public IReadOnlyCollection<object> GetImageTransform()
    {
        return Fixture.ExecuteScript<IReadOnlyCollection<object>>(
            "return Array.from(document.querySelector('cropper-image').$getTransform());");
    }

    public string GetSelectionShape(int index = 0)
    {
        return Fixture.ExecuteScript<string>(
            "const list = Array.from(document.querySelectorAll('.img-container cropper-selection'));" +
            "return list[arguments[0]]?.getAttribute('data-cropper-face') ?? 'default';",
            index);
    }

    public string GetContainerClasses()
    {
        return Fixture.ExecuteScript<string>("return document.querySelector('.img-container')?.className ?? '';");
    }

    public void DispatchNativeSelectionDrag(double x, double y, double width, double height)
    {
        Fixture.ExecuteScript<object>(
            "const canvas = document.querySelector('cropper-canvas');" +
            "const bounds = canvas.getBoundingClientRect();" +
            "const sx = bounds.left + arguments[0]; const sy = bounds.top + arguments[1];" +
            "canvas.dispatchEvent(new CustomEvent('action', { bubbles: true, cancelable: true, detail: { action: 'select', startX: sx, startY: sy, endX: sx + arguments[2], endY: sy + arguments[3] } }));",
            x, y, width, height);
    }

    public void WaitForSelectionWidthInRange(int index, decimal minWidth, decimal maxWidth)
    {
        Fixture.Wait.Until(_ =>
        {
            decimal width = GetSelectionWidth(index);
            return width >= minWidth && width <= maxWidth;
        });
    }

    public void WaitForSelectionVisible()
    {
        Fixture.Wait.Until(_ => Fixture.ExecuteScript<bool>(
            "const s = document.querySelector('cropper-selection'); return !!s && !s.hidden && Math.round(s.width ?? 0) > 0 && Math.round(s.height ?? 0) > 0;"));
    }

    public void WaitForSelectionDimension(string dimension, int expectedValue, int tolerance = 2)
    {
        Fixture.Wait.Until(_ => Math.Abs(GetActiveSelectionDimension(dimension) - expectedValue) <= tolerance);
    }

    public void WaitForSelectionCount(long expectedCount)
    {
        Fixture.Wait.Until(_ => GetSelectionCount() == expectedCount);
    }

    public void WaitForTransformChange(IReadOnlyCollection<object> previousTransform)
    {
        string previous = string.Join(",", previousTransform);
        Fixture.Wait.Until(_ => string.Join(",", GetImageTransform()) != previous);
    }

    public bool IsSelectionWithinImageBounds(double tolerance = 1.5)
    {
        return Fixture.ExecuteScript<bool>(
            "const canvas = document.querySelector('cropper-canvas');" +
            "const image = document.querySelector('cropper-image');" +
            "const sel = document.querySelector('cropper-selection');" +
            "if (!canvas || !image || !sel) return false;" +
            "const c = canvas.getBoundingClientRect();" +
            "const img = image.getBoundingClientRect();" +
            "const sLeft = c.left + sel.x; const sTop = c.top + sel.y;" +
            "const sRight = sLeft + sel.width; const sBottom = sTop + sel.height;" +
            "const t = arguments[0];" +
            "return sLeft >= img.left - t && sTop >= img.top - t && sRight <= img.right + t && sBottom <= img.bottom + t" +
            " && sLeft >= c.left - t && sTop >= c.top - t && sRight <= c.right + t && sBottom <= c.bottom + t;",
            tolerance);
    }

    public bool DoesImageCoverCanvas(double tolerance = 1.5)
    {
        return Fixture.ExecuteScript<bool>(
            "const canvas = document.querySelector('cropper-canvas');" +
            "const image = document.querySelector('cropper-image');" +
            "if (!canvas || !image) return false;" +
            "const c = canvas.getBoundingClientRect();" +
            "const img = image.getBoundingClientRect();" +
            "const t = arguments[0];" +
            "return img.left <= c.left + t && img.top <= c.top + t && img.right >= c.right - t && img.bottom >= c.bottom - t;",
            tolerance);
    }

    public bool DoesImageMeetContainFit(double tolerance = 1.5)
    {
        return Fixture.ExecuteScript<bool>(
            "const canvas = document.querySelector('cropper-canvas');" +
            "const image = document.querySelector('cropper-image');" +
            "if (!canvas || !image) return false;" +
            "const c = canvas.getBoundingClientRect();" +
            "const img = image.getBoundingClientRect();" +
            "const t = arguments[0];" +
            "return img.width >= c.width - t || img.height >= c.height - t;",
            tolerance);
    }

    public void MoveSelectionTo(double x, double y)
    {
        Fixture.ExecuteScript<object>(
            "const sel = document.querySelector('cropper-selection');" +
            "if (sel) sel.$change(arguments[0], arguments[1], sel.width, sel.height);",
            x, y);
    }

    public void WaitForPreviewImages()
    {
        Fixture.Wait.Until(_ => Fixture.ExecuteScript<bool>(
            "const selectors = ['.preview-lg', '.preview-md', '.preview-sm', '.preview-xs'];" +
            "return selectors.every(selector => {" +
            "const preview = document.querySelector(`.img-preview${selector}`);" +
            "const viewer = preview?.querySelector('cropper-viewer');" +
            "return !!viewer && preview.clientWidth > 0 && preview.clientHeight > 0 && viewer.clientWidth > 0 && viewer.clientHeight > 0;" +
            "});"));
    }
}
