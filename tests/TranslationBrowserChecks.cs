#:project ..
#:property TargetFramework=net10.0
#:property PublishAot=false

// dotnet run --file tests/TranslationBrowserChecks.cs -- http://127.0.0.1:5391
using Microsoft.Playwright;

var origin = new Uri(args.First());
if (!origin.IsLoopback) throw new ArgumentException("Expected a local development URL.");
using var playwright = await Playwright.CreateAsync();
await using var browser = await playwright.Chromium.LaunchAsync(new()
{
    Headless = true, Channel = OperatingSystem.IsWindows() ? "msedge" : null
});
var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1440, Height = 950 } });
var errors = new List<string>();
page.PageError += (_, error) => errors.Add(error);
await page.RouteAsync("**/*", route => new Uri(route.Request.Url).Authority == origin.Authority
    ? route.ContinueAsync() : route.AbortAsync());
var misses = new List<string>();
await page.RouteAsync("**/translation/en", route =>
{
    misses.Add(route.Request.PostData ?? "?");
    return route.FulfillAsync(new() { Status = 503 });
});
var toggle = page.Locator("[data-lang-toggle]");
var blocks = page.Locator(".project-dossier-paragraph");
await page.GotoAsync(new Uri(origin, "Projects/Detail/lab-robot-agv").AbsoluteUri);
var original = await blocks.AllTextContentsAsync();
if (original.Count < 15) throw new Exception("AGV fixture missing");
var elapsed = await page.EvaluateAsync<double>("""
    async () => {
        const started = performance.now();
        document.querySelector('[data-lang-toggle]').click();
        await new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)));
        return performance.now() - started;
    }
    """);
await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("lang", "en");
var english = await blocks.AllTextContentsAsync();
if (original.Zip(english).Any(p => p.First == p.Second) || english.Count != original.Count ||
    !english[0].StartsWith("In a small warehouse") || !english[2].Contains("0.3 m/s") ||
    !english.Any(t => t.Contains("map → odom → base_link → laser")))
    throw new Exception("AGV text did not switch completely.");
await Assertions.Expect(page.Locator("a[download]").First).ToContainTextAsync("Download");
await Assertions.Expect(page.Locator("[data-mt-status]")).ToBeHiddenAsync();
Console.WriteLine($"AGV: {original.Count} paragraphs in {elapsed:F1} ms to second animation frame without scrolling.");
await toggle.ClickAsync();
if (!original.SequenceEqual(await blocks.AllTextContentsAsync())) throw new Exception("Original text not restored");
await toggle.ClickAsync();
await page.ReloadAsync();
await Assertions.Expect(blocks.First).ToHaveTextAsync(english.First());
foreach (var path in new[] { "Projects/Detail/lab-platform-oia", "Projects/Detail/lab-filmbot",
    "Projects/Detail/lab-tai-tao-3d-vr", "Knowledge/Detail/lab-blog-ground-plane-estimation", "Docs", "Projects" })
{
    var response = await page.GotoAsync(new Uri(origin, path).AbsoluteUri);
    if (response?.Status != 200) throw new Exception(path);
    await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("lang", "en");
    await Assertions.Expect(page.Locator("[data-mt-status]")).ToBeHiddenAsync();
}
if (misses.Count > 0) throw new Exception("Unexpected AI requests: " + string.Join(" | ", misses.Take(4)));
Console.WriteLine("All four dossiers, sample article, documents and projects used zero AI calls.");
if (args.Contains("--all-articles"))
{
    var links = new HashSet<string>();
    var next = new Uri(origin, "Knowledge").AbsoluteUri;
    while (next != null)
    {
        await page.GotoAsync(next);
        await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("lang", "en");
        foreach (var link in await page.Locator(".editorial-article-card h3 a").AllAsync())
            links.Add(new Uri(origin, (await link.GetAttributeAsync("href"))!).AbsoluteUri);
        var pager = page.Locator(".pagination [rel=next]");
        next = await pager.CountAsync() == 0 ? null : new Uri(origin, (await pager.GetAttributeAsync("href"))!).AbsoluteUri;
    }
    if (links.Count == 0) throw new Exception("No articles found");
    foreach (var link in links)
    {
        await page.GotoAsync(link);
        await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("lang", "en");
        await Assertions.Expect(page.Locator(".reading-copy")).ToBeAttachedAsync();
    }
    Console.WriteLine($"Checked {links.Count} article pages. Uncached AI requests: {misses.Count}.");
    if (misses.Count > 0) throw new Exception(string.Join(" | ", misses.Take(5)));
    await page.GotoAsync(new Uri(origin, "Projects").AbsoluteUri);
    await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("lang", "en");
}
var search = page.Locator("form[data-catalog-search] input[name=search]");
await search.FillAsync("AGV");
await page.WaitForURLAsync("**/Projects?*search=AGV*");
await Assertions.Expect(search).ToHaveValueAsync("AGV");
await Assertions.Expect(page.Locator("#project-results")).ToContainTextAsync("two driven wheels");
await toggle.ClickAsync();

// A synthetic article in this isolated page exercises dynamic translation without changing the database.
await page.EvaluateAsync("""
    () => {
        const section = document.createElement('section');
        section.id = 'test-article';
        section.dataset.mt = '';
        section.dataset.mtCache = JSON.stringify({
            'Cập nhật thuật toán bám đường - thử nghiệm': 'Line tracking algorithm update - trials',
            'Cảm biến quang học': 'Optical sensor'
        });
        section.style.marginTop = '300vh';
        section.innerHTML = '<h2>Cập nhật thuật toán bám đường - thử nghiệm</h2>' +
            '<select><option value="Cảm biến quang học">Cảm biến quang học</option></select>' +
            '<p>Đoạn mới bên dưới</p><p>Đoạn mới bên dưới</p><p>Đoạn khác</p>';
        document.querySelector('main').appendChild(section);
    }
    """);
var dynamicBlocks = page.Locator("#test-article p");
await toggle.ClickAsync();
await Assertions.Expect(page.Locator("#test-article h2")).ToHaveTextAsync("Line tracking algorithm update - trials");
await Assertions.Expect(page.Locator("#test-article option")).ToHaveTextAsync("Optical sensor");
await Assertions.Expect(page.Locator("#test-article select")).ToHaveValueAsync("Cảm biến quang học");
await Assertions.Expect(page.Locator("[data-mt-status]")).ToContainTextAsync("Some text remains in Vietnamese.");
if (misses.Count != 2) throw new Exception("Expected 2 unique requests below the fold, got " + misses.Count);
await toggle.ClickAsync();
await Assertions.Expect(page.Locator("#test-article h2")).ToHaveTextAsync("Cập nhật thuật toán bám đường - thử nghiệm");
await page.UnrouteAsync("**/translation/en");
var started = new TaskCompletionSource();
var release = new TaskCompletionSource();
await page.RouteAsync("**/translation/en", async route =>
{
    started.TrySetResult();
    await release.Task;
    await route.FulfillAsync(new() { Json = new { english = "Late result" } });
});
await toggle.ClickAsync();
await started.Task.WaitAsync(TimeSpan.FromSeconds(10));
await toggle.ClickAsync();
release.SetResult();
await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
await Assertions.Expect(dynamicBlocks.First).ToHaveTextAsync("Đoạn mới bên dưới");
await Assertions.Expect(page.Locator("[data-mt-status]")).ToBeHiddenAsync();
if (errors.Count != 0) throw new Exception(string.Join(Environment.NewLine, errors));
Console.WriteLine("Persistence, AJAX, eager translation, duplicate suppression, fallback and cancellation passed.");
