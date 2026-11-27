# Quickstart: Cropper.Blazor v2

## 1. Install & Register Services

1. Add the `Cropper.Blazor` package/project reference.
2. Add the Cropper.js v2 script to `index.html` / `App.razor` / `_Host.cshtml` (no `cropper.min.css` needed):
   ```html
   <script src="_content/Cropper.Blazor/cropper.min.js"></script>
   ```
3. Register services in `Program.cs`:
   ```csharp
   builder.Services.AddCropper();
   ```
   *(For Blazor Server hosting with `MapStaticAssets()` on .NET 9/10, ensure `app.MapStaticAssets();` is called before `app.MapFallbackToFile("index.html");` so fingerprinted `_framework/*.wasm` and `.pdb` assets resolve cleanly.)*

## 2. Render Cropper + Live `<CropperViewer>`

```razor
@using Cropper.Blazor.Components
@using Cropper.Blazor.Models
@inject IUrlImageInterop UrlImageInterop

<CropperComponent @ref="_cropper"
                  Src="@_imageSrc"
                  Options="_options"
                  CropperState="_state" />

<CropperViewer CropperState="_state" Style="width: 240px; height: 135px;" />
```

## 3. Non-Blocking Async Export (Selected Selection)

```csharp
private async Task ExportSelectedAsync()
{
    var exportOptions = new GetCroppedCanvasOptions
    {
        MaxWidth = 4096,
        MaxHeight = 4096,
        ImageSmoothingEnabled = true
    };

    await _cropper!.GetSelectionCanvasInBackgroundAsync(
        exportOptions,
        async (croppedCanvas, ct) =>
        {
            try
            {
                ImageReceiver receiver = await _cropper.GetCanvasDataInBackgroundAsync(
                    croppedCanvas,
                    type: "image/png",
                    number: 1f,
                    maximumReceiveChunkSize: 65536,
                    cancellationToken: ct);

                using MemoryStream ms = await receiver.GetImageChunkStreamAsync(ct);
                _resultDataUrl = "data:image/png;base64," + Convert.ToBase64String(ms.ToArray());
                await InvokeAsync(StateHasChanged);
            }
            finally
            {
                croppedCanvas.Dispose();
            }
        });
}
```

## 4. Verification & Clean-Before-Push Commands

```powershell
# Default verification (100% TS + C# unit tests, ESLint, Webpack, Client build; excl. E2E/SuperLinter/Codecov)
powershell -ExecutionPolicy Bypass -File .\.specify\scripts\powershell\verify-feature.ps1

# Optional E2E Selenium tests (Page Object Model)
dotnet test Cropper.Blazor.IntegrationTests/Cropper.Blazor.IntegrationTests.csproj

# Mandatory clean before committing/pushing
powershell -ExecutionPolicy Bypass -File .\.specify\scripts\powershell\clean-generated.ps1
```

