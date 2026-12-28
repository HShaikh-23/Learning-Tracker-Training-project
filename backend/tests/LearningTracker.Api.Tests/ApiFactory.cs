using System.Collections.Concurrent;
using LearningTracker.Application.Abstractions;
using LearningTracker.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace LearningTracker.Api.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection keepAliveConnection;
    private readonly TestClock clock;

    public ApiFactory(DateTimeOffset? utcNow = null)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = $"learning-tracker-tests-{Guid.NewGuid():N}",
            Mode = SqliteOpenMode.Memory,
            Cache = SqliteCacheMode.Shared,
            ForeignKeys = true
        }.ToString();
        keepAliveConnection = new SqliteConnection(connectionString);
        keepAliveConnection.Open();
        clock = new TestClock(utcNow ?? new DateTimeOffset(2025, 6, 15, 12, 0, 0, TimeSpan.Zero));
    }

    public ApiTestLoggerProvider LogProvider { get; } = new();
    public bool FailClockReads
    {
        get => clock.FailReads;
        set => clock.FailReads = value;
    }

    public DateTimeOffset UtcNow
    {
        get => clock.UtcNow;
        set => clock.Value = value;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Tracker", keepAliveConnection.ConnectionString);
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IUtcClock>();
            services.AddSingleton<IUtcClock>(clock);
        });
        builder.ConfigureLogging(logging => logging.AddProvider(LogProvider));
    }

    public async Task ClearDataAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TrackerDbContext>();
        await db.Courses.ExecuteDeleteAsync();
        await db.Learners.ExecuteDeleteAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await keepAliveConnection.DisposeAsync();
    }

    private sealed class TestClock(DateTimeOffset utcNow) : IUtcClock
    {
        public DateTimeOffset Value { get; set; } = utcNow;
        public bool FailReads { get; set; }
        public DateTimeOffset UtcNow => FailReads
            ? throw new InvalidOperationException("Simulated test clock failure.")
            : Value;
    }
}

public sealed record ApiTestLog(string Category, LogLevel Level, string Message, IReadOnlyDictionary<string, object?> Properties);

public sealed class ApiTestLoggerProvider : ILoggerProvider
{
    private readonly ConcurrentQueue<ApiTestLog> logs = new();

    public IReadOnlyCollection<ApiTestLog> Logs => logs.ToArray();

    public ILogger CreateLogger(string categoryName) => new ApiTestLogger(categoryName, logs);

    public void Dispose()
    {
    }

    private sealed class ApiTestLogger(string category, ConcurrentQueue<ApiTestLog> logs) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var properties = state is IEnumerable<KeyValuePair<string, object?>> values
                ? values.Where(value => value.Key != "{OriginalFormat}")
                    .ToDictionary(value => value.Key, value => value.Value)
                : new Dictionary<string, object?>();
            logs.Enqueue(new ApiTestLog(category, logLevel, formatter(state, exception), properties));
        }
    }
}
