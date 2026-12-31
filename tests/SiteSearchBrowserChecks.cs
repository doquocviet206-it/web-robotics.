#:project ..
#:property TargetFramework=net10.0
#:property PublishAot=false

// dotnet run --file tests/SiteSearchBrowserChecks.cs -- http://127.0.0.1:5391
using Microsoft.Playwright;

var origin = new Uri(args.Single());
if (!origin.IsLoopback) throw new ArgumentException("Expected a local development URL.");
using var playwright = await Playwright.CreateAsync();
await using var browser = await playwright.Chromium.LaunchAsync(new()
{
    Headless = true, Channel = OperatingSystem.IsWindows() ? "msedge" : null
});
var page = await browser.NewPageAsync();
var errors = new List<string>();
page.PageError += (_, error) => errors.Add(error);
await page.RouteAsync("**/*", route => new Uri(route.Request.Url).Authority == origin.Authority
    ? route.ContinueAsync() : route.AbortAsync());
await page.RouteAsync("**/translation/en", route => route.FulfillAsync(new() { Status = 204 }));
var input = page.Locator(".lab-nav-search input");
var list = page.Locator(".lab-nav-search [role=listbox]");
var first = list.Locator("[role=option]").First;
foreach (var width in new[] { 1440, 390 })
{
    await page.SetViewportSizeAsync(width, 850);
    await page.GotoAsync(origin.AbsoluteUri);
    await input.FillAsync("kiến thức");
    await Assertions.Expect(first).ToHaveAttributeAsync("href", "/Knowledge");
    await Assertions.Expect(list).ToBeVisibleAsync();
    var rect = await list.BoundingBoxAsync();
    if (rect == null || rect.X < -1 || rect.X + rect.Width > width + 1)
        throw new Exception("Suggestions exceed viewport");
    await input.PressAsync("ArrowDown");
    await Assertions.Expect(first).ToHaveAttributeAsync("aria-selected", "true");
    await input.PressAsync("Escape");
    await Assertions.Expect(list).ToBeHiddenAsync();
    await Assertions.Expect(input).ToHaveValueAsync("kiến thức");
    await input.FillAsync("tap chi");
    await Assertions.Expect(first).ToHaveAttributeAsync("href", "/tap-chi");
    await input.PressAsync("ArrowDown");
    await input.PressAsync("Enter");
    await page.WaitForURLAsync("**/tap-chi");
    await input.FillAsync("cho t xem kien thuc");
    await input.PressAsync("Enter");
    await Assertions.Expect(page.Locator(".search-groups [aria-current]")).ToContainTextAsync("Kiến thức");
    var results = page.Locator(".site-result h2 a");
    await Assertions.Expect(results.First).ToHaveAttributeAsync("href", new System.Text.RegularExpressions.Regex("^/Knowledge/Detail/"));
    if (await page.Locator("a[rel=next]").CountAsync() > 0)
    {
        var url = await results.First.GetAttributeAsync("href");
        await page.Locator("a[rel=next]").ClickAsync();
        if (url == await results.First.GetAttributeAsync("href")) throw new Exception("Pagination failed");
    }
    await input.FillAsync("bai viet ve SLAM");
    await Assertions.Expect(first).ToContainTextAsync("SLAM");
    var suggestion = await first.GetAttributeAsync("href");
    await input.PressAsync("Enter");
    await page.WaitForURLAsync("**/Search?*SLAM*");
    await Assertions.Expect(results.First).ToHaveAttributeAsync("href", suggestion!);
    Console.WriteLine($"Search menu, keyboard, category, paging and ranking passed at {width}px.");
}
if (errors.Count > 0) throw new Exception(string.Join(Environment.NewLine, errors));
