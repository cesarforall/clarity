namespace Clarity.Core.Models;

public class AppConfiguration
{
    public ApiSettings Api { get; set; } = new();
    public Auth0Settings Auth0 { get; set; } = new();
    public DatabaseSettings Database { get; set; } = new();
    public SyncSettings Sync { get; set; } = new();
    public NotificationSettings Notifications { get; set; } = new();
}

public class ApiSettings
{
    public string BaseUrl { get; set; } = string.Empty;
    public int Timeout { get; set; } = 30;
}

public class Auth0Settings
{
    public string Domain { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string RedirectUri { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;
}

public class DatabaseSettings
{
    public string DatabaseName { get; set; } = "clarity.db";
    public bool EnableAutoMigration { get; set; } = true;
}

public class SyncSettings
{
    public bool AutoSyncEnabled { get; set; } = true;
    public int SyncIntervalMinutes { get; set; } = 15;
    public bool SyncOnStartup { get; set; } = true;
    public bool SyncOnBackground { get; set; } = false;
    public int MaxBatchSize { get; set; } = 50;
    public int MaxRetryAttempts { get; set; } = 5;
    public int[] RetryDelays { get; set; } = new[] { 0, 30, 60, 120, 300 };
}

public class NotificationSettings
{
    public bool Enabled { get; set; } = true;
    public bool PomodoroCompleted { get; set; } = true;
    public bool SyncFailed { get; set; } = true;
}
