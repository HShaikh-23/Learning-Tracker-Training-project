using FluentAssertions;
using LearningTracker.Application.Abstractions;
using LearningTracker.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace LearningTracker.Api.Tests;

public class SeedDataTests
{
    private static readonly DateOnly Today = new(2025, 6, 15);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SeedsFreshAndExistingEmptyDatabasesOnce(bool existingEmptyDatabase)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<TrackerDbContext>().UseSqlite(connection).Options;
        await using var db = new TrackerDbContext(options);
        await db.Database.MigrateAsync();
        if (existingEmptyDatabase)
        {
            await db.Learners.AddAsync(new LearnerRecord { Id = Guid.NewGuid(), Name = "Temporary", Email = "temp@example.com", NormalizedEmail = "TEMP@EXAMPLE.COM" });
            await db.SaveChangesAsync();
            await db.Learners.ExecuteDeleteAsync();
            db.ChangeTracker.Clear();
        }

        await SeedData.InitializeAsync(db, Today, NullLogger.Instance);
        var learners = await db.Learners.AsNoTracking().ToListAsync();
        var courses = await db.Courses.AsNoTracking().ToListAsync();
        learners.Should().HaveCount(3);
        courses.Should().HaveCount(8);
        learners.Select(x => x.Email).Should().NotContain("alex@example.com");
        courses.Select(x => x.Status).Distinct().Should().BeEquivalentTo("NotStarted", "InProgress", "Completed");
        courses.Count(x => x.Status != "Completed" && x.DueDate < Today).Should().BeGreaterThanOrEqualTo(2);
        courses.Should().Contain(x => x.DueDate == Today);
        learners.Should().Contain(x => courses.All(course => course.LearnerId != x.Id));
        (await db.InitializationStates.SingleAsync()).Status.Should().Be(InitializationStatus.Completed);

        await db.Courses.ExecuteDeleteAsync();
        await db.Learners.ExecuteDeleteAsync();
        db.ChangeTracker.Clear();
        await SeedData.InitializeAsync(db, Today.AddDays(1), NullLogger.Instance);
        (await db.Learners.CountAsync()).Should().Be(0);
        (await db.Courses.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task ExistingDataIsPreservedAndPermanentlySkipped()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<TrackerDbContext>().UseSqlite(connection).Options;
        await using var db = new TrackerDbContext(options);
        await db.Database.MigrateAsync();
        var user = new LearnerRecord { Id = Guid.NewGuid(), Name = "Existing", Email = "user@example.com", NormalizedEmail = "USER@EXAMPLE.COM" };
        db.Learners.Add(user);
        await db.SaveChangesAsync();
        await SeedData.InitializeAsync(db, Today, NullLogger.Instance);
        (await db.Learners.CountAsync()).Should().Be(1);
        (await db.InitializationStates.SingleAsync()).Status.Should().Be(InitializationStatus.Skipped);
        await db.Learners.ExecuteDeleteAsync();
        db.ChangeTracker.Clear();
        await SeedData.InitializeAsync(db, Today, NullLogger.Instance);
        (await db.Learners.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task FailedInitializationRollsBackLogsAndCanRetry()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        var interceptor = new FailSecondSaveInterceptor();
        var options = new DbContextOptionsBuilder<TrackerDbContext>().UseSqlite(connection).AddInterceptors(interceptor).Options;
        await using var db = new TrackerDbContext(options);
        await db.Database.MigrateAsync();
        var logger = new RecordingLogger();
        var action = async () => await SeedData.InitializeAsync(db, Today, logger);
        await action.Should().ThrowAsync<InvalidOperationException>();
        logger.Errors.Should().BeGreaterThan(0);
        db.ChangeTracker.Clear();
        (await db.Learners.CountAsync()).Should().Be(0);
        (await db.Courses.CountAsync()).Should().Be(0);
        (await db.InitializationStates.CountAsync()).Should().Be(0);
        await SeedData.InitializeAsync(db, Today, logger);
        (await db.Learners.CountAsync()).Should().Be(3);
    }

    [Fact]
    public async Task HostUsesInjectedUtcDateAndPreservesEditsAcrossRestarts()
    {
        var path = Path.Combine(Path.GetTempPath(), $"tracker-host-{Guid.NewGuid():N}.db");
        try
        {
            WebApplicationFactory<Program> CreateFactory() => new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder =>
                {
                    builder.UseSetting("ConnectionStrings:Tracker", $"Data Source={path};Pooling=False");
                    builder.ConfigureServices(services =>
                    {
                        services.RemoveAll<IUtcClock>();
                        services.AddSingleton<IUtcClock>(new FixedClock());
                    });
                });

            await using (var first = CreateFactory())
            {
                using var scope = first.Services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<TrackerDbContext>();
                (await db.Courses.CountAsync(course => course.DueDate == Today)).Should().BeGreaterThan(0);
                var learner = await db.Learners.FirstAsync();
                learner.Name = "Edited name";
                await db.SaveChangesAsync();
            }

            await using (var second = CreateFactory())
            {
                using var scope = second.Services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<TrackerDbContext>();
                (await db.Learners.CountAsync()).Should().Be(3);
                (await db.Learners.CountAsync(learner => learner.Name == "Edited name")).Should().Be(1);
                (await db.Courses.CountAsync()).Should().Be(8);
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    private sealed class FixedClock : IUtcClock
    {
        public DateTimeOffset UtcNow => new(2025, 6, 15, 23, 30, 0, TimeSpan.Zero);
    }

    private sealed class FailSecondSaveInterceptor : SaveChangesInterceptor
    {
        private int saves;
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (++saves == 2) throw new InvalidOperationException("Simulated initialization failure");
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }

    private sealed class RecordingLogger : ILogger
    {
        public int Errors { get; private set; }
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Error && exception is not null) Errors++;
        }
    }
}
