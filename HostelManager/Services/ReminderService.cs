namespace HostelManager.Services;

// Background job that wakes up every hour and runs daily reminders at or after ReminderTime (Section 11).
public class ReminderService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<ReminderService> _logger;

    public ReminderService(
        IServiceScopeFactory scopeFactory,
        IConfiguration config,
        ILogger<ReminderService> logger)
    {
        _scopeFactory = scopeFactory;
        _config = config;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Read ReminderTime from appsettings.json (default 08:00).
                string timeText = _config["ReminderTime"] ?? "08:00";
                TimeSpan reminderTime = TimeSpan.TryParse(timeText, out TimeSpan parsed)
                    ? parsed
                    : new TimeSpan(8, 0, 0);

                if (DateTime.Now.TimeOfDay >= reminderTime)
                {
                    // Create a fresh DI scope so we can safely use scoped services like HostelDbContext.
                    using IServiceScope scope = _scopeFactory.CreateScope();
                    var runner = scope.ServiceProvider.GetRequiredService<ReminderRunner>();
                    await runner.RunAsync(null);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while running daily payment reminders.");
            }

            // Wait 1 hour before waking up again.
            try
            {
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
