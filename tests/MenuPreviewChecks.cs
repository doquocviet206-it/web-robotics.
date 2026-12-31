#:package Microsoft.Playwright@1.57.0
#:property TargetFramework=net10.0
#:property PublishAot=false

// dotnet run --file tests/MenuPreviewChecks.cs -- http://localhost:5191
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

var origin = new Uri(args[0]);
if (!origin.IsLoopback) throw new ArgumentException("Expected a local preview.");
using var playwright = await Playwright.CreateAsync();
await using var browser = await playwright.Chromium.LaunchAsync(new()
{
    Headless = true, Channel = OperatingSystem.IsWindows() ? "msedge" : null
});
var page = await browser.NewPageAsync(new()
{
    ViewportSize = new() { Width = 1536, Height = 696 },
    ReducedMotion = ReducedMotion.NoPreference
});
page.SetDefaultTimeout(8000);
var errors = new List<string>();
page.PageError += (_, e) => errors.Add(e);
await page.AddInitScriptAsync("localStorage.setItem('robolab-theme','light')");
await page.GotoAsync(origin.AbsoluteUri, new() { WaitUntil = WaitUntilState.DOMContentLoaded });
var open = page.Locator("[data-lab-menu-open]");
var menu = page.Locator("#lab-menu");
var frame = menu.Locator(".lab-menu-visual");
var current = frame.Locator(".lab-menu-scene.is-current");
var robot = frame.Locator(".robot-figure img").First;
var source = await page.Locator(".lab-hero .robot-figure img").First.GetAttributeAsync("src");
var featured = await page.Locator(".lab-feature-link img").EvaluateAllAsync<string[]>("imgs => imgs.map(img => img.src)");
if (featured.Length < 2) throw new Exception("Expected at least two public featured covers in this fixture.");
async Task Capture(string name)
{
    if (args.Length < 2) return;
    await page.WaitForTimeoutAsync(500);
    await page.ScreenshotAsync(new() { Path = Path.Combine(args[1], name + ".png") });
}
await page.EvaluateAsync("""
    () => {
        window.changes = [];
        const menu = document.querySelector('#lab-menu');
        new MutationObserver(() => {
            const value = menu.querySelector('.lab-menu-scene.is-current')?.src || '';
            if (menu.open && window.changes.at(-1)?.value !== value)
                window.changes.push({ value, time: performance.now() });
        }).observe(menu, {subtree:true, attributes:true, attributeFilter:['class','open']});
    }
    """);
await open.ClickAsync();
await Expect(robot).ToBeVisibleAsync();
await Expect(robot).ToHaveAttributeAsync("src", source!);
await Expect(frame.Locator("button, .lab-menu-playback")).ToHaveCountAsync(0);
await Expect(current).ToHaveCountAsync(0);
await Expect(page.Locator("#dial-rim")).ToHaveCountAsync(1);
await Capture("menu-home");
await Expect(current).ToHaveAttributeAsync("src", featured[0]);
await Capture("menu-project");
await Expect(current).ToHaveAttributeAsync("src", featured[1]);
var times = await page.EvaluateAsync<double[]>("() => window.changes.map(x => x.time)");
var intervals = times.Skip(1).Select((t,i) => t - times[i]).ToArray();
Console.WriteLine($"Scene intervals in ms: {string.Join(", ",intervals.Select(t => Math.Round(t)))}");
if (intervals.Length != 2 || intervals.Any(t => t < 2950 || t > 3500)) throw new Exception("Wrong scene timing.");
await frame.ClickAsync();
await Expect(frame).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("is-paused"));
await page.WaitForTimeoutAsync(3200);
await Expect(current).ToHaveAttributeAsync("src", featured[1]);
await frame.PressAsync("Space");
var links = menu.Locator("[data-menu-image]");
await links.Nth(3).HoverAsync();
await Expect(current).ToHaveAttributeAsync("src", (await links.Nth(3).GetAttributeAsync("data-menu-image"))!);
await page.WaitForTimeoutAsync(3200);
await Expect(current).ToHaveAttributeAsync("src", (await links.Nth(3).GetAttributeAsync("data-menu-image"))!);
await page.Mouse.MoveAsync(5,5);
if (featured.Length > 2) await Expect(current).ToHaveAttributeAsync("src", featured[2]);
else await Expect(current).ToHaveCountAsync(0);
await links.First.FocusAsync();
await Expect(current).ToHaveCountAsync(0);
await page.Keyboard.PressAsync("Escape");
await Expect(menu).ToBeHiddenAsync();
await open.ClickAsync();
await Expect(current).ToHaveCountAsync(0);
await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
await Expect(frame).ToBeDisabledAsync();
await page.WaitForTimeoutAsync(3200);
await Expect(current).ToHaveCountAsync(0);
await page.SetViewportSizeAsync(390,844);
await Expect(frame).ToBeHiddenAsync();
await Expect(menu.Locator("#lab-menu-query")).ToBeVisibleAsync();
await page.Keyboard.PressAsync("Escape");
await Expect(open).ToBeFocusedAsync();

await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.NoPreference });
await page.SetViewportSizeAsync(1366,768);
await page.GotoAsync(new Uri(origin,"/Projects").AbsoluteUri, new() { WaitUntil = WaitUntilState.DOMContentLoaded });
await open.ClickAsync();
await Expect(robot).ToBeVisibleAsync();
await Expect(robot).ToHaveAttributeAsync("src", new System.Text.RegularExpressions.Regex(@"/images/robot-showcase\.jpg"));
await Expect(current).ToHaveCountAsync(0);
await Expect(current).ToHaveCountAsync(1);
await Expect(menu.Locator("#lab-menu-query")).ToBeVisibleAsync();
await page.Keyboard.PressAsync("Escape");
await Expect(menu).ToBeHiddenAsync();
if (errors.Count > 0) throw new Exception(string.Join("\n",errors));
Console.WriteLine("Menu timing, pause, hover, focus, reopen, reduced motion and mobile checks passed.");
