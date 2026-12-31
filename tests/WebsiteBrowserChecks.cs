#:project ..
#:property TargetFramework=net10.0
#:property PublishAot=false

// dotnet run --file tests/WebsiteBrowserChecks.cs -- http://127.0.0.1:5391
// Read-only public routes. Avoid incrementing detail views or warming the model.
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

var origin = new Uri(args.Single());
if (!origin.IsLoopback) throw new ArgumentException("Expected local preview");
using var playwright = await Playwright.CreateAsync();
await using var browser = await playwright.Chromium.LaunchAsync(new()
{
    Headless = true, Channel = OperatingSystem.IsWindows() ? "msedge" : null
});
string[] pages = ["/", "/Projects", "/Projects/Completed", "/Knowledge", "/Research", "/Docs",
    "/tap-chi", "/Search", "/Search?q=AI%20projects", "/Home/About", "/Home/Contact",
    "/tai-khoan/dang-nhap", "/tai-khoan/dang-ky", "/tai-khoan/quen-mat-khau"];
var errors = new List<string>();
foreach (var width in new[] { 1440, 768, 360 })
{
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = width, Height = 812 },
        ReducedMotion = ReducedMotion.Reduce, HasTouch = width < 800 });
    page.SetDefaultTimeout(7000);
    int catalog = 0, math = 0;
    page.PageError += (_, error) => errors.Add($"{width} {page.Url} {error}");
    page.Response += (_, r) => {
        if (new Uri(r.Url).Authority == origin.Authority && r.Status >= 400)
            errors.Add($"{width} {r.Status} {new Uri(r.Url).AbsolutePath}");
    };
    await page.RouteAsync("**/*", route => {
        if (route.Request.Url.Contains("katex@")) math++;
        if (route.Request.Url.Contains("public.en.json")) catalog++;
        return new Uri(route.Request.Url).Authority == origin.Authority ? route.ContinueAsync() : route.AbortAsync();
    });
    await page.RouteAsync("**/translation/en", route => route.FulfillAsync(new() { Status = 204 }));
    foreach (var path in pages)
    {
        var response = await page.GotoAsync(new Uri(origin, path).AbsoluteUri);
        if (response?.Ok != true) { errors.Add($"Failed {path}"); continue; }
        await page.EvaluateAsync("async () => { await document.fonts.ready; }");
        var result = await page.EvaluateAsync<string[]>("""
            () => {
                const errors = [], doc = document.documentElement;
                if (doc.scrollWidth > innerWidth + 1) {
                    const wide = [...document.querySelectorAll('main *')].filter(x => x.getBoundingClientRect().right > innerWidth + 1);
                    errors.push('overflow ' + doc.scrollWidth + ' ' + wide.slice(0,4).map(x=> x.className));
                }
                if (!document.title || !document.querySelector('main')) errors.push('missing title or main');
                if (document.querySelector('img:not([alt])')) errors.push('image without alt');
                if (document.querySelector('img:not([loading=lazy])') && Array.from(document.images).some(i=>i.src && i.loading!=='lazy' && i.complete && !i.naturalWidth)) errors.push('broken image');
                const buttons = [...document.querySelectorAll('button')].filter(b=> b.offsetWidth && !(b.textContent.trim() || b.title || b.getAttribute('aria-label') || b.getAttribute('aria-labelledby')));
                if (buttons.length) errors.push('unnamed button ' + buttons.map(b => b.className));
                return errors;
            }
            """);
        errors.AddRange(result.Select(e => $"{width} {path} {e}"));
        if (path == "/" && math > 0) errors.Add("Loaded KaTeX on homepage");
    }
    if (catalog != 0) errors.Add("Loaded English catalog on Vietnamese pages");
    Console.WriteLine($"{width}px, {pages.Length} public routes checked. {string.Join(" / ",errors.Distinct().Take(8))}");
    await page.GotoAsync(origin.AbsoluteUri);
    async Task TogglePreference(string selector)
    {
        var button = page.Locator(selector);
        var inMenu = !await button.IsVisibleAsync();
        if (inMenu) await page.Locator("[data-lab-menu-open]").ClickAsync();
        await button.ClickAsync();
        if (inMenu)
        {
            await page.Keyboard.PressAsync("Escape");
            await Expect(page.Locator("#lab-menu")).ToBeHiddenAsync();
        }
    }
    await TogglePreference("#theme-toggle");
    await Expect(page.Locator("html")).ToHaveAttributeAsync("data-bs-theme", "light");
    var field = page.Locator(".lab-field-row").Filter(new() { HasText = "Trí tuệ nhân tạo" });
    await Expect(field.Locator(".lab-field-count")).ToHaveTextAsync("(3)");
    var grid = page.Locator("#home-project-results");
    var cards = grid.Locator(".lab-project-card");
    var aiCards = cards.Filter(new() { Has = page.Locator(".project-ai-label") });
    await Expect(cards).ToHaveCountAsync(4);
    await Expect(aiCards).ToHaveCountAsync(3);
    await Expect(page.Locator(".lab-feature-link .project-ai-label")).ToHaveCountAsync(3);
    await Expect(page.Locator(".lab-feature-link[href$='/lab-robot-agv'] .project-ai-label")).ToHaveCountAsync(0);
    await page.Locator("[data-slide-step='1']").ClickAsync();
    await Expect(page.Locator(".lab-feature-link:visible .project-ai-label")).ToBeVisibleAsync();
    static async Task<string[]> Links(ILocator links) => await links.EvaluateAllAsync<string[]>("nodes => nodes.map(n => n.pathname)");
    var aiLinks = (await Links(aiCards.Locator("h3 a"))).ToList();
    await field.ClickAsync();
    await Expect(page.Locator(".project-catalog article")).ToHaveCountAsync(3);
    await Expect(page.Locator(".project-ai-label")).ToHaveCountAsync(3);
    await Expect(page.Locator("html")).ToHaveAttributeAsync("data-bs-theme", "light");
    if (!aiLinks.SequenceEqual(await Links(page.Locator(".project-catalog h2 a"))))
        errors.Add("The AI field links to different projects from the homepage cards.");
    await page.GotoAsync(new Uri(origin, "/Search?q=AI%20projs").AbsoluteUri);
    await Expect(page.Locator(".site-result .project-ai-label")).ToHaveCountAsync(3);
    if (!aiLinks.SequenceEqual(await Links(page.Locator(".site-result h2 a"))))
        errors.Add("Site search disagrees with the homepage.");
    await page.GotoAsync(origin.AbsoluteUri);
    var en = width == 360;
    if (en)
    {
        await TogglePreference("[data-lang-toggle]");
        await Expect(page.Locator("html")).ToHaveAttributeAsync("lang","en");
        await Expect(page.Locator(".project-ai-label").First).ToHaveTextAsync("Uses AI");
        if (catalog != 1) errors.Add($"Unexpected number of catalog requests {catalog}");
    }
    var query = page.Locator("#home-project-query");
    await query.FillAsync(en ? "Which projects use AI?" : "ds da ai");
    await Expect(cards).ToHaveCountAsync(3);
    await Expect(aiCards).ToHaveCountAsync(3);
    await Expect(grid.Locator(".project-ai-label").First).ToHaveTextAsync(en ? "Uses AI" : "Ứng dụng AI");
    if (!aiLinks.SequenceEqual(await Links(cards.Locator("h3 a")))) errors.Add("Homepage search disagrees with AI field.");
    await query.FillAsync("");
    await Expect(cards).ToHaveCountAsync(4);
    await page.Locator(".lab-home-filter > summary").ClickAsync();
    await page.Locator("#home-project-domain").SelectOptionAsync("Trí tuệ nhân tạo (AI)");
    await Expect(aiCards).ToHaveCountAsync(3);
    await Expect(cards).ToHaveCountAsync(3);
    await page.Locator("#home-project-status").SelectOptionAsync("Đã hoàn thành");
    await Expect(grid.Locator("[data-clear-projects]")).ToBeVisibleAsync();
    await grid.Locator("[data-clear-projects]").ClickAsync();
    await Expect(cards).ToHaveCountAsync(4);
    await Expect(aiCards).ToHaveCountAsync(3);
    if (new Uri(page.Url).AbsolutePath != "/") errors.Add("Homepage search navigated away");
    if (await page.EvaluateAsync<bool>("document.documentElement.scrollWidth > innerWidth + 1")) errors.Add($"Homepage overflow {width}px");
    if (width == 768) { await page.CloseAsync(); continue; }
    await page.Locator(".lab-chat-open").ClickAsync();
    var input = page.Locator("#chatInput");
    await Expect(input).ToBeFocusedAsync();
    async Task Submit(Func<Task> action)
    {
        var result = await page.RunAndWaitForResponseAsync(action, r => r.Url.EndsWith("/Search/Chat"));
        if (result.Status == 429) throw new Exception("Chat rate limit reached. Allow one minute between repeated runs.");
        if (!result.Ok) throw new Exception($"Chat returned HTTP {result.Status}");
    }
    await Submit(() => page.Locator(".chat-starters button").Filter(new() { HasText = en ? "Which projects use AI?" : "Dự án nào sử dụng AI?" }).ClickAsync());
    var answer = page.Locator(".chat-message.bot").Last;
    await Expect(answer.Locator(".chat-text")).ToContainTextAsync(en ? "3 published projects" : "3 dự án");
    await Expect(answer.Locator(".chat-text a[href^='/Projects/Detail/']")).ToHaveCountAsync(3);
    if (!aiLinks.SequenceEqual(await Links(answer.Locator(".chat-text a")))) errors.Add("Chat disagrees with the homepage.");
    await Expect(answer.Locator(".chat-text a").Nth(1)).ToHaveAttributeAsync("href", "/Projects/Detail/lab-tai-tao-3d-vr");
    async Task Send(string q, string expected)
    {
        await input.FillAsync(q);
        await Submit(() => input.PressAsync("Enter"));
        await Expect(answer.Locator(".chat-text")).ToContainTextAsync(expected);
    }
    await Send(en ? "2nd" : "2", en ? "3D architectural" : "Tái tạo kiến trúc");
    await Send(en ? "specs?" : "thông số?", "1:1");
    await Send("Who leads OIA?", "Hồ Dân Bảo leads");
    await Send("ds da ai", "3 dự án");
    var overflow = await page.Locator("#chatMessagesContainer").EvaluateAsync<bool>("el => el.scrollWidth > el.clientWidth + 1");
    if (overflow) errors.Add("Chat overflow " + width);
    await input.PressAsync("Escape");
    await Expect(page.Locator("#aiAssistantModal")).ToBeHiddenAsync();
    await page.CloseAsync();
}
if (errors.Count > 0) throw new Exception(string.Join("\n", errors.Distinct()));
Console.WriteLine("Public routes, AI filters, language toggle and multi-turn chat passed.");
