using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Playwright;
using web_robotics.Models;

namespace web_robotics.Services;

public sealed class MagazinePdf(IRazorViewEngine views, ITempDataProvider tempData,
    IWebHostEnvironment environment, IConfiguration configuration)
{
    private const string AssetHost = "magazine-assets.invalid";
    private static readonly FileExtensionContentTypeProvider ContentTypes = new();
    private static readonly SemaphoreSlim ExportSlots = new(2);

    public async Task<byte[]> Export(ActionContext action, MagazineReading reading, CancellationToken cancellationToken)
    {
        await ExportSlots.WaitAsync(cancellationToken);
        try
        {
            using var writer = new StringWriter();
            var view = views.GetView(null, "/Views/Magazines/Pdf.cshtml", isMainPage: false).View
                ?? throw new InvalidOperationException("The magazine PDF view could not be loaded.");
            var viewData = new ViewDataDictionary<MagazineReading>(new EmptyModelMetadataProvider(), action.ModelState) { Model = reading };
            viewData["MagazineImageOrigin"] = $"https://{AssetHost}";
            await view.RenderAsync(new ViewContext(action, view, viewData,
                new TempDataDictionary(action.HttpContext, tempData), writer, new HtmlHelperOptions()));

            using var playwright = await Playwright.CreateAsync();
            await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Channel = configuration["MagazinePdf:BrowserChannel"],
                Headless = true,
                Timeout = 15000
            });
            await using var context = await browser.NewContextAsync(new BrowserNewContextOptions
            {
                JavaScriptEnabled = false,
                ServiceWorkers = ServiceWorkerPolicy.Block
            });
            await context.RouteAsync("**/*", ServeImage);
            var page = await context.NewPageAsync();
            await page.SetContentAsync(writer.ToString(), new PageSetContentOptions
            {
                WaitUntil = WaitUntilState.Load,
                Timeout = 15000
            });
            cancellationToken.ThrowIfCancellationRequested();
            return await page.PdfAsync(new PagePdfOptions
            {
                Format = "A4", PrintBackground = true, DisplayHeaderFooter = true,
                HeaderTemplate = "<span></span>",
                FooterTemplate = "<div style='width:100%;text-align:center;font-size:9px'><span class='pageNumber'></span></div>",
                Margin = new Margin { Top = "17mm", Right = "18mm", Bottom = "19mm", Left = "18mm" }
            });
        }
        finally
        {
            ExportSlots.Release();
        }
    }

    private async Task ServeImage(IRoute route)
    {
        var url = new Uri(route.Request.Url);
        if (url.Host == AssetHost && route.Request.ResourceType == "image")
        {
            var path = Uri.UnescapeDataString(url.AbsolutePath);
            if ((path.StartsWith("/images/", StringComparison.Ordinal) || path.StartsWith("/uploads/", StringComparison.Ordinal))
                && ContentTypes.TryGetContentType(path, out var contentType) && contentType.StartsWith("image/", StringComparison.Ordinal))
            {
                var image = environment.WebRootFileProvider.GetFileInfo(path);
                if (image.Exists && image.PhysicalPath is not null)
                {
                    await route.FulfillAsync(new RouteFulfillOptions { Path = image.PhysicalPath, ContentType = contentType });
                    return;
                }
            }
        }
        await route.AbortAsync();
    }
}
