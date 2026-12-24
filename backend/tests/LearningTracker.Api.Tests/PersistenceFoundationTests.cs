using FluentAssertions;
using LearningTracker.Application.Abstractions;
using LearningTracker.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LearningTracker.Api.Tests;

public class PersistenceFoundationTests
{
    [Fact]
    public async Task HostUsesSqliteWithForeignKeysAndProvidesUtcClock()
    {
        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseSetting(
                "ConnectionStrings:Tracker", "Data Source=:memory:;Foreign Keys=False"));
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TrackerDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<IUtcClock>();

        db.Database.IsSqlite().Should().BeTrue();
        new SqliteConnectionStringBuilder(db.Database.GetConnectionString()).DataSource.Should().Be(":memory:");
        await db.Database.OpenConnectionAsync();
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = "PRAGMA foreign_keys;";
        Convert.ToInt32(await command.ExecuteScalarAsync()).Should().Be(1);
        clock.UtcNow.Offset.Should().Be(TimeSpan.Zero);
        clock.UtcNow.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(10));
    }

    [Theory]
    [InlineData(InitializationStatus.Completed)]
    [InlineData(InitializationStatus.Skipped)]
    public async Task InitializationStatePersistsAndAllowsOnlyOneRecord(InitializationStatus status)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<TrackerDbContext>().UseSqlite(connection).Options;

        await using (var db = new TrackerDbContext(options))
        {
            await db.Database.EnsureCreatedAsync();
            db.InitializationStates.Add(new InitializationState { Id = 1, Status = status });
            await db.SaveChangesAsync();
        }

        await using var reloaded = new TrackerDbContext(options);
        (await reloaded.InitializationStates.SingleAsync()).Status.Should().Be(status);
        reloaded.InitializationStates.Add(new InitializationState { Id = 2, Status = InitializationStatus.Skipped });
        var save = async () => await reloaded.SaveChangesAsync();
        await save.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task InitializationStateRejectsInvalidStatuses()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<TrackerDbContext>().UseSqlite(connection).Options;
        await using var db = new TrackerDbContext(options);
        await db.Database.EnsureCreatedAsync();
        db.InitializationStates.Add(new InitializationState { Id = 1, Status = (InitializationStatus)99 });

        var save = async () => await db.SaveChangesAsync();

        await save.Should().ThrowAsync<DbUpdateException>();
    }
}
