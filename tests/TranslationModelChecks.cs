#:project ..
#:package Microsoft.EntityFrameworkCore.Sqlite@10.0.12
#:property TargetFramework=net10.0
#:property PublishAot=false

// Add --gemini to send only the synthetic, published fixture text via the configured chatbot API.
// Use --fallback instead to simulate a Gemini quota error and run the real local model.
// --mysql makes the publication worker use a local, session-only MySQL translation table.
// dotnet run --file tests/TranslationModelChecks.cs -c Release -- --gemini --mysql --browser
using System.Data.Common;
using System.Diagnostics;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Playwright;
using MySql.Data.MySqlClient;
using web_robotics.Controllers;
using web_robotics.Data;
using web_robotics.Models;
using web_robotics.Services;

var root = Directory.CreateTempSubdirectory("robolab-model-");
try
{
    var builder = Host.CreateApplicationBuilder();
    builder.Environment.ContentRootPath = root.FullName;
    var useGemini = args.Contains("--gemini");
    var fallback = args.Contains("--fallback");
    if (useGemini && fallback) throw new ArgumentException("Choose either --gemini or --fallback.");
    var useMySql = args.Contains("--mysql");
    if (useGemini || useMySql) builder.Configuration.AddUserSecrets<AdminController>(optional: true).AddEnvironmentVariables();
    await using var mysql = useMySql ? new MySqlConnection(LocalMySql(builder.Configuration).ConnectionString) : null;
    builder.Configuration["Translation:Enabled"] = "true";
    if (fallback)
    {
        builder.Configuration["Chatbot:Gemini:ApiKey"] = "simulated-key";
        builder.Configuration["Translation:Gemini:Enabled"] = "true";
    }
    var transport = new CountingHandler(fallback);
    using var api = new HttpClient(transport);
    var gemini = useGemini || fallback ? new GeminiChatClient(api, builder.Configuration) : null;
    if (useGemini && !gemini!.IsConfigured) throw new Exception("Set the chatbot Gemini key before running the live check.");
    using var model = new HunyuanTranslator(builder.Configuration, builder.Environment, NullLogger<HunyuanTranslator>.Instance);
    if (!useGemini && !model.Available) throw new Exception("Install the local model before running this check.");
    const int segmentCount = 13;
    var watch = new Stopwatch();
    var writes = new TranslationWrites(segmentCount, watch);
    var options = new DbContextOptionsBuilder<MySqlRoboticsDbContext>().AddInterceptors(writes);
    if (mysql != null)
    {
        await mysql.OpenAsync();
        options.UseMySQL(mysql).AddInterceptors(new PreventReconnect());
    }
    else options.UseSqlite($"Data Source={Path.Combine(root.FullName, "translations.db")};Pooling=False");
    var cacheOptions = options.Options;
    using var cacheDb = new MySqlRoboticsDbContext(cacheOptions);
    if (mysql != null) await CreateTemporaryCache(mysql, cacheDb);
    else await cacheDb.Database.EnsureCreatedAsync();
    using var store = new TranslationStore(cacheOptions, builder.Environment, NullLogger<TranslationStore>.Instance);
    using var logs = LoggerFactory.Create(log => log.AddSimpleConsole().SetMinimumLevel(LogLevel.Warning));
    using var service = new TranslationService(model, store, logs.CreateLogger<TranslationService>(), gemini);
    using var worker = new TranslationWarmup(service, logs.CreateLogger<TranslationWarmup>());
    var http = new DefaultHttpContext { Request = { Form = new FormCollection(new()) } };
    void SetRole(string role) => http.User = AdminAccess.CreatePrincipal(
        new AdminAccount { Id = 1, Username = "Test", Role = role });
    using var db = new MySqlRoboticsDbContext(new DbContextOptionsBuilder<MySqlRoboticsDbContext>()
        .UseSqlite("Data Source=:memory:").Options, new HttpContextAccessor { HttpContext = http }, worker);
    await db.Database.OpenConnectionAsync();
    // SQLite's built-in upper() only handles ASCII. Our generated slugs
    // contain accented Vietnamese and both public controllers use UPPER.
    ((Microsoft.Data.Sqlite.SqliteConnection)db.Database.GetDbConnection())
        .CreateFunction("upper", (string? value) => value?.ToUpperInvariant());
    await db.Database.EnsureCreatedAsync();
    var admin = new AdminController(db, NullLogger<AdminController>.Instance, null!, new ReviewListUpdates(),
        new RoboticsDataService(db))
    {
        ControllerContext = new ControllerContext { HttpContext = http },
        TempData = new TempDataDictionary(http, new TestTempData())
    };
    var article = new KnowledgeArticle
    {
        Title = "Đánh giá độ lặp lại của cảm biến LiDAR trong kho",
        Category = "Cảm biến quang học", Author = "Nguyễn Văn An",
        Summary = "Nhóm thử nghiệm robot tự hành tại ba vị trí khác nhau.",
        ContentMarkdown = "Sau 25 lần thử, sai số trung bình giảm từ 4,8 cm xuống 2,1 cm.\n" +
            "Robot không sử dụng GPS khi chạy trong nhà. Bộ lọc EKF kết hợp dữ liệu từ IMU và encoder.",
        Tags = ["Định vị trong nhà"]
    };
    var project = new ProjectItem
    {
        Title = "Cánh tay robot phân loại linh kiện điện tử",
        Category = "Robot công nghiệp",
        Status = "Đang nghiên cứu", LeadResearcher = "Nguyễn Văn An", ImageUrl = "/images/robolab-favicon.png",
        ShortDescription = "RoboLab dùng camera RGB để nhận diện linh kiện trên băng tải.",
        Specifications = "Tải trọng tối đa 2,5 kg, tầm với 650 mm, nguồn 24 V DC.",
        ImageCaption = "Nguyên mẫu trong buổi thử nghiệm tại phòng Lab.",
        TechStack = "ROS 2, OpenCV, STM32",
        KeyFeatures = ["Phát hiện linh kiện bị lệch"],
        DetailedDescription = "Bộ điều khiển STM32 gửi dữ liệu qua CAN ở tần số 50 Hz.\n" +
            "Nhóm đã hoàn thành mô phỏng nhưng chưa thử nghiệm trên dây chuyền thực tế."
    };
    var fields = new[] { article.Title, article.Category, article.Summary, "#" + article.Tags.Single(), project.Title,
        project.ShortDescription, project.Specifications, project.ImageCaption, project.KeyFeatures.Single() };
    var html = string.Join("<br>", fields.Select(WebUtility.HtmlEncode)) + "<br>" +
        MarkdownContentHelper.RenderWithImages(article.ContentMarkdown) + "<br>" +
        MarkdownContentHelper.RenderWithImages(project.DetailedDescription, includeImageContent: true);
    await worker.StartAsync(default);
    SetRole(AdminAccount.User);
    if (admin.SaveArticle(article, article.Tags.Single(), null, null) is not RedirectToActionResult ||
        article.ReviewStatus != ArticleReviewStatus.Pending || db.Articles.Any())
        throw new Exception("Submission did not enter review");
    SetRole(AdminAccount.Administrator);
    var draftId = Guid.NewGuid();
    if (await admin.SaveProject(project, project.KeyFeatures.Single(), null, draftId, 0) is not RedirectToActionResult ||
        db.PublicProjects.Any()) throw new Exception("Project draft creation failed");
    var draft = await db.ProjectDrafts.SingleAsync();
    if (transport.Calls != 0 || await cacheDb.EnglishTranslations.AnyAsync())
        throw new Exception("A draft was translated before approval");
    try
    {
        watch.Start();
        await admin.DecideArticleReview(article.Id, true);
        await admin.SaveProject(draft.ReadContent(), project.KeyFeatures.Single(), null, draft.Id, draft.Revision, publish: true);
        Console.WriteLine($"Publish returned in {watch.ElapsedMilliseconds} ms");
        if (!db.Articles.Any() || !db.PublicProjects.Any()) throw new Exception("Publication failed");
        // Only the worker uses the cache connection until the last commit.
        await writes.Completed.Task.WaitAsync(TimeSpan.FromSeconds(120));
    }
    finally { await worker.StopAsync(default); }
    var records = await cacheDb.EnglishTranslations.AsNoTracking().ToListAsync();
    Console.WriteLine($"Gemini requests{(fallback ? " (simulated HTTP 429)" : "")}: {transport.Calls}");
    if (useGemini && transport.Calls != 2) throw new Exception("Expected one request per publication");
    if (fallback && transport.Calls == 0) throw new Exception("Gemini fallback was never triggered.");
    Console.WriteLine(string.Join(", ", records.GroupBy(x => x.Provider).Select(g => $"{g.Key}: {g.Count()}")));
    var expectedModel = useGemini ? builder.Configuration["Chatbot:Gemini:Model"]?.Trim() ?? "gemini-3.5-flash-lite" : "Hunyuan-MT-7B";
    if (records.Count != segmentCount || records.Count(x => x.Provider == "glossary") != 1 ||
        records.Count(x => x.Provider == expectedModel) != segmentCount - 1)
        throw new Exception("The intended model did not translate every non-glossary segment.");
    watch.Restart();
    var cached = await service.ReadyAsync(html, default);
    Console.WriteLine($"Warm read: {cached.Count} segments in {watch.Elapsed.TotalMilliseconds:F2} ms");
    if (cached.Count != segmentCount) throw new Exception("Some fields were skipped");
    foreach (var (source, english) in cached) Console.WriteLine($"{source} => {english}");
    void Require(string source, params string[] terms)
    {
        var result = cached[source];
        foreach (var term in terms)
            if (!result.Contains(term, StringComparison.OrdinalIgnoreCase))
                throw new Exception($"Expected '{term}' in '{result}'");
    }
    Require(article.Title, "repeatability", "LiDAR", "warehouse");
    Require(article.Category, "optical", "sensor");
    Require("#" + article.Tags.Single(), "#Indoor localization");
    var measurements = article.ContentMarkdown.Split('\n')[0];
    Require(measurements, "25", "4.8 cm", "2.1 cm");
    if (!Regex.IsMatch(cached[measurements], @"(?i)\b(decreas|reduc|drop|fell|declin).*4\.8 cm.*2\.1 cm"))
        throw new Exception("Review the direction of the change in " + cached[measurements]);
    Require(article.ContentMarkdown.Split('\n')[1], "not", "GPS", "EKF", "IMU", "encoder");
    Require(article.Summary, "robot", "three");
    if (useGemini && !Regex.IsMatch(cached[article.Summary],
        @"(?i)\b(team|group)\s+(?:has |is )?(?:test|evaluat|conduct|trial)|\brobot\w* (?:was|were|is|are) (?:test|evaluat)"))
        throw new Exception("Review the subject and verb in " + cached[article.Summary]);
    Require(project.Title, "arm", "electronic component");
    Require(project.ShortDescription, "RoboLab", "RGB", "conveyor");
    Require(project.ImageCaption, "prototype", "lab");
    Require(project.KeyFeatures.Single(), "detect", "misalign");
    Require(project.Specifications, "2.5 kg", "650 mm", "24 V DC");
    Require(project.DetailedDescription.Split('\n')[0], "STM32", "CAN", "50 Hz");
    var progress = project.DetailedDescription.Split('\n')[1];
    Require(progress, "simulation", "production line");
    // "Has not tested" and "has not yet tested" describe the same status.
    if (!Regex.IsMatch(cached[progress], @"(?i)\b(complet|finish)\w*.*\b(?:not|never)\s+(?:yet\s+)?(?:been\s+)?test"))
        throw new Exception("Review the simulation and testing status in " + cached[progress]);
    if (cached.Values.Any(v => v.StartsWith("Title:") || v.StartsWith("Feature:")))
        throw new Exception("A context label leaked into the translation");
    Console.WriteLine("Live model checks passed.");
    using var freshStore = new TranslationStore(cacheOptions, builder.Environment, NullLogger<TranslationStore>.Instance);
    using var freshService = new TranslationService(new OfflineModel(), freshStore, logs.CreateLogger<TranslationService>());
    watch.Restart();
    var reloaded = await freshService.ReadyAsync(html, default);
    watch.Stop();
    if (reloaded.Count != cached.Count || cached.Any(pair => reloaded.GetValueOrDefault(pair.Key) != pair.Value))
        throw new Exception("Database cache mismatch after restarting with both providers offline.");
    Console.WriteLine($"{(mysql != null ? "MySQL temporary table" : "SQLite")} fresh read: {reloaded.Count} segments in {watch.Elapsed.TotalMilliseconds:F2} ms");
    if (args.Contains("--browser"))
        await CheckPages(root.FullName, db, freshService, cached, article, project);
}
finally
{
    root.Delete(recursive: true);
}

static MySqlConnectionStringBuilder LocalMySql(IConfiguration configuration)
{
    var configured = new MySqlConnectionStringBuilder(configuration.GetConnectionString("MySqlDatabase")
        ?? throw new InvalidOperationException("Configure a local MySqlDatabase to use --mysql."));
    var host = configured.Server.Equals("localhost", StringComparison.OrdinalIgnoreCase) ? "127.0.0.1" : configured.Server;
    if (!IPAddress.TryParse(host, out var address) || !IPAddress.IsLoopback(address) || configured.DnsSrv ||
        string.IsNullOrWhiteSpace(configured.Database))
        throw new InvalidOperationException("--mysql requires one loopback MySQL server and an existing database.");
    return new MySqlConnectionStringBuilder
    {
        Server = address.ToString(), Port = configured.Port, Database = configured.Database,
        UserID = configured.UserID, Password = configured.Password, SslMode = configured.SslMode, Pooling = false
    };
}

static async Task CreateTemporaryCache(MySqlConnection connection, MySqlRoboticsDbContext db)
{
    // Shadow the permanent table on this non-pooled connection only.
    var migration = new web_robotics.Migrations.MySql.EnglishTranslationCache();
    var ddl = db.GetService<IMigrationsSqlGenerator>().Generate(migration.UpOperations).Single().CommandText.Trim();
    if (!ddl.StartsWith("CREATE TABLE `ban_dich_tieng_anh`", StringComparison.Ordinal) || ddl.TrimEnd(';').Contains(';'))
        throw new InvalidOperationException("Expected one translation table in the cache migration.");
    await using var create = connection.CreateCommand();
    create.CommandText = ddl.Replace("CREATE TABLE", "CREATE TEMPORARY TABLE", StringComparison.Ordinal);
    await create.ExecuteNonQueryAsync();
}

static async Task CheckPages(string root, RoboticsDbContext db, TranslationService service,
    Dictionary<string, string> cached, KnowledgeArticle article, ProjectItem project)
{
    // Load the real controllers and precompiled Razor views against this test's
    // in-memory database. No production startup, credentials or remote requests.
    var builder = WebApplication.CreateBuilder(new WebApplicationOptions
    {
        ApplicationName = typeof(AdminController).Assembly.GetName().Name,
        ContentRootPath = root, WebRootPath = Path.GetFullPath("wwwroot")
    });
    builder.Logging.SetMinimumLevel(LogLevel.Error);
    builder.Services.AddControllersWithViews();
    builder.Services.AddSingleton(db);
    builder.Services.AddSingleton(service);
    builder.Services.AddScoped<RoboticsDataService>();
    builder.Services.AddDbContext<AdminAccountDbContext>(options => options.UseSqlite("Data Source=:memory:"));
    builder.Services.AddSingleton<SiteSettingsService>();
    builder.Services.AddHttpClient<GeminiChatClient>();
    await using var app = builder.Build();
    app.Urls.Clear();
    app.Urls.Add("http://127.0.0.1:0");
    var articlePath = "/Knowledge/Detail/" + article.Slug;
    var projectPath = "/Projects/Detail/" + project.Slug;
    app.UseStaticFiles();
    app.Use(async (ctx, next) =>
    {
        if (ctx.Request.Method == "GET" && (ctx.Request.Path == articlePath || ctx.Request.Path == projectPath))
            await next(ctx);
        else ctx.Response.StatusCode = 404;
    });
    app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
    await app.StartAsync();
    var origin = app.Urls.Single();
    using var playwright = await Playwright.CreateAsync();
    await using var browser = await playwright.Chromium.LaunchAsync(new() { Channel = "msedge" });
    var page = await browser.NewPageAsync();
    var missing = new List<string>();
    await page.RouteAsync("**/*", route =>
    {
        if (route.Request.Url == origin + "/translation/en") missing.Add(route.Request.PostData ?? "?");
        return route.Request.Url.StartsWith(origin + "/") ? route.ContinueAsync() : route.AbortAsync();
    });
    var remaining = cached.Keys.ToHashSet();
    foreach (var (path, title) in new[] { (articlePath, article.Title), (projectPath, project.Title) })
    {
        var response = await page.GotoAsync(origin + path);
        if (response?.Status != 200) throw new Exception($"GET {path} returned {response?.Status}");
        var toggle = page.Locator("[data-lang-toggle]");
        var heading = page.Locator("main h1");
        await Assertions.Expect(heading).ToHaveTextAsync(title);
        var elapsed = await page.EvaluateAsync<double>("""
            async expected => {
                const start = performance.now();
                document.querySelector('[data-lang-toggle]').click();
                const frame = () => new Promise(resolve => requestAnimationFrame(resolve));
                do {
                    await frame();
                    if (performance.now() - start > 5000) throw new Error('English heading did not render');
                } while (document.querySelector('main h1').textContent.trim() !== expected);
                await frame();
                return performance.now() - start;
            }
            """, cached[title]);
        await Assertions.Expect(heading).ToHaveTextAsync(cached[title]);
        Console.WriteLine($"Edge {(path == articlePath ? "article" : "project")} VI to EN: {elapsed:F1} ms to frame after translation");
        if (!(await page.TitleAsync()).StartsWith(cached[title])) throw new Exception("Untranslated tab title");
        var content = await page.Locator("main").TextContentAsync() ?? "";
        if (!content.Contains(article.Author)) throw new Exception("Author name changed");
        foreach (var (source, en) in cached)
            if (content.Contains(en) && !content.Contains(source)) remaining.Remove(source);
        await toggle.ClickAsync();
        await Assertions.Expect(heading).ToHaveTextAsync(title);
    }
    if (remaining.Count + missing.Count > 0)
        throw new Exception("Missing in browser: " + string.Join(" | ", remaining.Concat(missing)));
    Console.WriteLine($"Edge rendered all {cached.Count} new translations with zero extra AI calls and restored VI.");
}

sealed class TranslationWrites(int expected, Stopwatch watch) : SaveChangesInterceptor
{
    private int count;
    public TaskCompletionSource Completed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result,
        CancellationToken cancellationToken = default)
    {
        count += result;
        Console.WriteLine($"{watch.Elapsed.TotalSeconds:F2}s: committed {count}/{expected} translations");
        if (count >= expected) Completed.TrySetResult();
        return ValueTask.FromResult(result);
    }
}

sealed class OfflineModel : IEnglishTranslator
{
    public bool Available => false;
    public Task<string> TranslateAsync(string source, CancellationToken token) =>
        throw new Exception("A saved translation should be available offline.");
}

// A new session would no longer own the temporary table. Fail before EF can reconnect.
sealed class PreventReconnect : DbConnectionInterceptor
{
    public override InterceptionResult ConnectionOpening(DbConnection connection, ConnectionEventData eventData,
        InterceptionResult result) => throw new InvalidOperationException("Lost the temporary MySQL session.");

    public override ValueTask<InterceptionResult> ConnectionOpeningAsync(DbConnection connection, ConnectionEventData eventData,
        InterceptionResult result, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("Lost the temporary MySQL session.");
}

sealed class TestTempData : ITempDataProvider
{
    public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
    public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
}

sealed class CountingHandler(bool simulateLimit) : DelegatingHandler(new SocketsHttpHandler { AllowAutoRedirect = false })
{
    public int Calls;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        Interlocked.Increment(ref Calls);
        if (simulateLimit) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests));
        return base.SendAsync(request, token);
    }
}
