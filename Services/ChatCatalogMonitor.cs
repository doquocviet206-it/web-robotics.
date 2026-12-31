using System.Threading.Channels;

namespace web_robotics.Services;

// Notifications carry no content. Every scan resolves the current public catalog
// in its own scope, independently of the request that published the change.
public sealed class ChatCatalogMonitor(IServiceScopeFactory scopes, ILogger<ChatCatalogMonitor> logger)
    : BackgroundService
{
    private readonly Channel<byte> _changes = Channel.CreateBounded<byte>(
        new BoundedChannelOptions(1) { SingleReader = true, FullMode = BoundedChannelFullMode.DropWrite });

    public void Observe(Data.MySqlRoboticsDbContext db) => db.PublicCatalogChanged += NotifyChanged;

    private void NotifyChanged() => _changes.Writer.TryWrite(0);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Scheduled releases and changes made outside this process have no local save event.
        using var timer = new Timer(_ => NotifyChanged(), null, TimeSpan.Zero, TimeSpan.FromMinutes(5));
        while (await _changes.Reader.WaitToReadAsync(stoppingToken))
        {
            // Coalesce bursts of edits. A commit during the scan queues one more pass.
            await Task.Delay(250, stoppingToken);
            _changes.Reader.TryRead(out _);
            try
            {
                await ScanAsync(stoppingToken);
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("RoboLab AI catalog check failed ({Reason}). Will retry on the next scan.",
                    error.GetType().Name);
            }
        }
    }

    private async Task ScanAsync(CancellationToken token)
    {
        using var scan = scopes.CreateScope();
        var repairs = scan.ServiceProvider.GetRequiredService<ChatCatalogRepairs>();
        var knowledge = scan.ServiceProvider.GetRequiredService<RoboticsChatKnowledge>();
        var assistant = scan.ServiceProvider.GetRequiredService<RoboticsAssistantService>();
        // Always test the normal path first. Otherwise a successful repair would
        // disappear on the following scan and the same failure would recur.
        knowledge.TrialRoutes = new HashSet<ChatCatalogRepairs.Target>();
        var targets = knowledge.PublicTargets().ToList();
        var candidates = new HashSet<ChatCatalogRepairs.Target>();
        foreach (var target in targets)
            if (!await knowledge.CheckTargetAsync(target, assistant, token)) candidates.Add(target);

        var verified = new List<ChatCatalogRepairs.Target>();
        if (candidates.Count > 0)
        {
            // Re-read published rows in a second scope. Test candidate routes
            // privately before atomically replacing the serving snapshot.
            using var retry = scopes.CreateScope();
            var fresh = retry.ServiceProvider.GetRequiredService<RoboticsChatKnowledge>();
            var replay = retry.ServiceProvider.GetRequiredService<RoboticsAssistantService>();
            fresh.TrialRoutes = candidates;
            foreach (var target in candidates)
                if (await fresh.CheckTargetAsync(target, replay, token)) verified.Add(target);
        }
        token.ThrowIfCancellationRequested();
        repairs.Replace(verified);
        if (verified.Count == candidates.Count)
            logger.LogInformation("RoboLab AI matched all {Checked} public catalog entries, verified {Repaired} repairs.",
                targets.Count, verified.Count);
        else
        {
            var failed = candidates.Except(verified).GroupBy(target => target.Section);
            var counts = failed.Select(group => $"{group.Key}={group.Count()}");
            logger.LogWarning("RoboLab AI verified {Repaired} repairs. {Missing} of {Checked} entries still unmatched ({Sections}).",
                verified.Count, candidates.Count - verified.Count, targets.Count, string.Join(", ", counts));
        }
    }
}
