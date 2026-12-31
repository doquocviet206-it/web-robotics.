#:project ..
#:package Microsoft.EntityFrameworkCore.Sqlite@10.0.12
#:property TargetFramework=net10.0
#:property PublishAot=false

// dotnet run --file tests/TranslationChecks.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using web_robotics.Data;
using web_robotics.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using web_robotics.Controllers;
using web_robotics.Services;

static void Check(bool ok, string message)
{
    if (!ok) throw new InvalidOperationException(message);
}

var root = Directory.CreateTempSubdirectory("robolab-check-");
try
{
    var environment = Host.CreateApplicationBuilder().Environment;
    environment.ContentRootPath = root.FullName;
    var catalog = root.CreateSubdirectory("wwwroot/i18n");
    await File.WriteAllTextAsync(Path.Combine(catalog.FullName, "public.en.json"),
        """{"Đoạn mẫu có sẵn":"Built-in sample"}""");
    var engine = new FakeTranslator();
    var options = new DbContextOptionsBuilder<MySqlRoboticsDbContext>()
        .UseSqlite($"Data Source={Path.Combine(root.FullName, "translations.db")};Pooling=False").Options;
    using var setup = new MySqlRoboticsDbContext(options);
    await setup.Database.EnsureCreatedAsync();
    TranslationStore CreateStore() => new(options, environment, NullLogger<TranslationStore>.Instance);
    using var store = CreateStore();
    using var service = new TranslationService(engine, store, NullLogger<TranslationService>.Instance);
    var controller = new TranslationController(service, NullLogger<TranslationController>.Instance);
    const string text = "Lập bản đồ & định vị SLAM";
    const string html = "<p>L&#7853;p bản  đồ &amp;   định vị SLAM</p><p>Địa chỉ dev@example.com</p>";
    Check(await controller.English(null, default) is BadRequestResult, "Missing input");
    Check(await controller.English(new string('đ', 4097), default) is BadRequestResult, "Oversized input");
    Check(await controller.English(text, default) is NoContentResult, "Not registered");
    service.RegisterHtml(html);
    Check(await controller.English("Địa chỉ dev@example.com", default) is NoContentResult, "PII");
    Check(await controller.English(text + "!", default) is NoContentResult, "Changed source");
    Check(engine.Calls == 0, "Unpublished input reached the model");
    var batch = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => service.GetEnglishAsync(text, default)));
    Check(batch.All(x => x == "SLAM mapping & localization") && engine.Calls == 1, "Single inference and HTML decoding");

    using var fresh = CreateStore();
    using var restarted = new TranslationService(engine, fresh, NullLogger<TranslationService>.Instance);
    Check(await restarted.GetEnglishAsync(text, default) == null, "No cache access without current registration");
    restarted.RegisterHtml(html);
    Check(await restarted.GetEnglishAsync(text, default) == batch[0] && engine.Calls == 1, "Database cache");
    restarted.RegisterHtml("Đoạn mẫu có sẵn");
    Check(await restarted.GetEnglishAsync("Đoạn mẫu có sẵn", default) == "Built-in sample" && engine.Calls == 1,
        "Public catalog should not require model inference");
    service.RegisterHtml("<h2>Định vị mới</h2>");
    using var canceled = new CancellationTokenSource();
    canceled.Cancel();
    try
    {
        await service.GetEnglishAsync("Định vị mới", canceled.Token);
        throw new Exception("Canceled inference ran");
    }
    catch (OperationCanceledException) { }
    engine.Fail = true;
    Check(await controller.English("Định vị mới", default) is StatusCodeResult { StatusCode: 503 }, "Inference error");
    engine.Fail = false;
    Check(await controller.English("Định vị mới", default) is OkObjectResult && engine.Calls == 3, "Retry after failure");
    service.RegisterHtml("<h2>Định vị AMCL</h2><p>Định vị AMCL (Adaptive Monte Carlo Localization)</p>");
    Check(await service.GetEnglishAsync("Định vị AMCL", default) == "AMCL localization", "Unexpected acronym expansion");
    Check(await service.GetEnglishAsync("Định vị AMCL (Adaptive Monte Carlo Localization)", default)
        == "AMCL (Adaptive Monte Carlo Localization)", "Author-provided expansion lost");
    const string measurements = "Tải trọng 2,5 kg, tầm với 650 mm, nguồn 24 V.";
    service.RegisterHtml(measurements);
    engine.Result = "Payload 2.5 kg, reach 650 cm, supply 24 V.";
    Check(await controller.English(measurements, default) is NoContentResult, "Changed unit accepted");
    engine.Result = "Payload 25 kg, reach 650 mm, supply 24 V.";
    Check(await controller.English(measurements, default) is NoContentResult, "Changed decimal accepted");
    engine.Result = "Payload 2.5 kg, reach 650 mm, supply 24 V.";
    Check(await service.GetEnglishAsync(measurements, default) == engine.Result, "Invalid results must not poison the cache");
    engine.Result = "Localization by camera";
    service.RegisterHtml("Định vị bằng LiDAR");
    Check(await controller.English("Định vị bằng LiDAR", default) is NoContentResult, "Missing identifier accepted");
    const string trials = "Sau 25 lần thử, sai số là 2,1 cm.";
    service.RegisterHtml(trials);
    engine.Result = "After 15 trials, the error was 2.1 cm.";
    Check(await controller.English(trials, default) is NoContentResult, "Changed trial count accepted");
    engine.Result = "The error was 2.1 cm after 25 trials.";
    Check(await service.GetEnglishAsync(trials, default) == engine.Result, "Reordered numbers should be accepted");
    engine.Result = null;
    service.RegisterHtml("Phát hiện sai số", TranslationKind.Feature);
    Check(await service.GetEnglishAsync("Phát hiện sai số", default) == "Error detection", "Feature context on demand");
    service.RegisterHtml("Cập nhật mô hình", TranslationKind.Title);
    Check(await service.GetEnglishAsync("Cập nhật mô hình", default) == "Model update", "Title context on demand");
    engine.Available = false;
    Check(await controller.English(text, default) is OkObjectResult, "Offline cache");
    service.RegisterHtml("Đoạn chưa dịch");
    Check(await controller.English("Đoạn chưa dịch", default) is StatusCodeResult { StatusCode: 503 }, "Disabled");
    Console.WriteLine("Translation authorization, decoding, cache, concurrency, cancellation and failure checks passed.");

    engine.Available = true;
    using var worker = new TranslationWarmup(service, NullLogger<TranslationWarmup>.Instance);
    await worker.StartAsync(default);
    using var db = new MySqlRoboticsDbContext(new DbContextOptionsBuilder<MySqlRoboticsDbContext>()
        .UseSqlite("Data Source=:memory:").Options, new HttpContextAccessor { HttpContext = new DefaultHttpContext() }, worker);
    await db.Database.OpenConnectionAsync();
    await db.Database.EnsureCreatedAsync();
    var article = new KnowledgeArticle
    {
        Slug = "draft", Title = "Bản nháp riêng tư", ReviewStatus = ArticleReviewStatus.Pending
    };
    var baseline = engine.Calls;
    db.Articles.Add(article);
    var hidden = new ProjectItem { Slug = "hidden", Title = "Dự án đang ẩn" };
    var scheduled = new ProjectItem { Slug = "scheduled", Title = "Dự án chưa đến lịch" };
    db.Projects.AddRange(hidden, scheduled);
    db.Entry(hidden).Property(p => p.IsHidden).CurrentValue = true;
    db.Entry(scheduled).Property(p => p.PublishUtc).CurrentValue = DateTime.UtcNow.AddDays(1);
    await db.SaveChangesAsync();
    article.Title = "Đo vận tốc";
    article.Summary = "Thực nghiệm với bánh xe";
    article.ContentMarkdown = "Đoạn đầu\n\nĐoạn cuối\n\nĐoạn đầu\n\nĐoạn mẫu có sẵn";
    article.ReviewStatus = ArticleReviewStatus.Published;
    await db.SaveChangesAsync();
    var htmlPage = $"<h1>{article.Title}</h1><p>{article.Summary}</p>" +
        MarkdownContentHelper.RenderWithImages(article.ContentMarkdown);
    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(6));
    while ((await service.ReadyAsync(htmlPage, deadline.Token)).Count < 4)
        await Task.Delay(20, deadline.Token);
    Check(engine.Calls == baseline + 4, "Only unique published paragraphs should be translated");
    const string edited = "Đoạn bổ sung";
    Check((await restarted.ReadyAsync(edited, default)).Count == 0, "Unexpected old translation");
    article.ContentMarkdown += "\n\n" + edited;
    db.SaveChanges();
    while ((await service.ReadyAsync("<p>Đoạn bổ sung</p>", deadline.Token)).Count == 0)
        await Task.Delay(20, deadline.Token);
    Check(engine.Calls == baseline + 5, "A partial edit retranslates only changed text");
    Check(await restarted.GetEnglishAsync(edited, default) != null && engine.Calls == baseline + 5,
        "Stale miss on a second server repeated an inference");
    db.Entry(hidden).Property(p => p.IsHidden).CurrentValue = false;
    hidden.Title = "Dự án đã công khai";
    hidden.Category = "Robot dưới nước";
    hidden.ImageUrl = "/uploads/projects/guide.pdf";
    hidden.ImageContent = "Ghi chú ảnh không hiển thị";
    hidden.KeyFeatures = ["Đo vận tốc"];
    await db.SaveChangesAsync();
    while ((await service.ReadyAsync($"<h1>{hidden.Title}</h1><span>{hidden.Category}</span>", deadline.Token)).Count < 2)
        await Task.Delay(20, deadline.Token);
    await worker.StopAsync(default);
    Check(engine.Calls == baseline + 7, "Publish project and custom category, reuse cached feature");
    Console.WriteLine("Publication, draft/hidden/scheduled exclusion, HTML cache and incremental translation passed.");
}
finally
{
    root.Delete(recursive: true);
}

sealed class FakeTranslator : IEnglishTranslator
{
    public bool Available { get; set; } = true;
    public bool Fail { get; set; }
    public string? Result { get; set; }
    public int Calls;
    public async Task<string> TranslateAsync(string source, CancellationToken token)
    {
        Interlocked.Increment(ref Calls);
        if (Fail) throw new HttpRequestException();
        await Task.Delay(25, token);
        return Result ?? source switch
        {
            "Lập bản đồ & định vị SLAM" => "SLAM mapping & localization",
            "Tiêu đề: Cập nhật mô hình" => "Title: Model update",
            "Tính năng: Phát hiện sai số" => "Feature: Error detection",
            "Định vị AMCL" => "AMCL (Automatic Mapping and Control) localization",
            "Định vị AMCL (Adaptive Monte Carlo Localization)" => "AMCL (Adaptive Monte Carlo Localization)",
            _ => "Mapping & localization"
        };
    }
}
