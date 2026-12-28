using FluentAssertions;
using LearningTracker.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LearningTracker.Api.Tests;

public class LearnerPersistenceTests
{
    [Fact]
    public async Task PersistsUpdatesAndDeletesLearnerAndNormalizesEmail()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<TrackerDbContext>().UseSqlite(connection).Options;
        await using var db = new TrackerDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var repository = new LearnerRepository(db);
        var learner = new LearnerRecord { Id = Guid.NewGuid(), Name = "Alex", Email = " Alex@Example.com " };

        await repository.AddAsync(learner);
        db.ChangeTracker.Clear();
        var found = await repository.GetAsync(learner.Id);
        found.Should().NotBeNull();
        found!.Email.Should().Be("Alex@Example.com");
        found.NormalizedEmail.Should().Be("ALEX@EXAMPLE.COM");
        found.Name = "Alex Lee";
        (await repository.UpdateAsync(found)).Should().BeTrue();
        (await repository.ListAsync()).Should().ContainSingle(x => x.Name == "Alex Lee");
        (await repository.DeleteAsync(learner.Id)).Should().BeTrue();
        (await repository.DeleteAsync(learner.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task UniqueEmailIndexRejectsConflictsAcrossContexts()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<TrackerDbContext>().UseSqlite(connection).Options;
        await using var first = new TrackerDbContext(options);
        await using var second = new TrackerDbContext(options);
        await first.Database.EnsureCreatedAsync();
        await new LearnerRepository(first).AddAsync(new LearnerRecord
            { Id = Guid.NewGuid(), Name = "One", Email = "test@example.com" });

        var duplicate = async () => await new LearnerRepository(second).AddAsync(new LearnerRecord
            { Id = Guid.NewGuid(), Name = "Two", Email = " TEST@example.com " });

        await duplicate.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task ConcurrentDuplicateWritesAllowOnlyOneLearner()
    {
        var path = Path.Combine(Path.GetTempPath(), $"tracker-{Guid.NewGuid():N}.db");
        try
        {
            var options = new DbContextOptionsBuilder<TrackerDbContext>()
                .UseSqlite($"Data Source={path};Default Timeout=10;Pooling=False").Options;
            await using (var setup = new TrackerDbContext(options))
                await setup.Database.EnsureCreatedAsync();

            async Task<Exception?> InsertAsync(string email)
            {
                await using var context = new TrackerDbContext(options);
                return await Record.ExceptionAsync(() => new LearnerRepository(context).AddAsync(
                    new LearnerRecord { Id = Guid.NewGuid(), Name = "Learner", Email = email }));
            }

            var results = await Task.WhenAll(InsertAsync("one@example.com"), InsertAsync(" ONE@example.com "));
            results.Count(error => error is null).Should().Be(1);
            results.Count(error => error is DbUpdateException).Should().Be(1);
            await using var verify = new TrackerDbContext(options);
            (await verify.Learners.CountAsync()).Should().Be(1);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task UpdatingAnotherLearnerToExistingEmailFails()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<TrackerDbContext>().UseSqlite(connection).Options;
        await using var db = new TrackerDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var repository = new LearnerRepository(db);
        await repository.AddAsync(new LearnerRecord { Id = Guid.NewGuid(), Name = "One", Email = "one@example.com" });
        var second = new LearnerRecord { Id = Guid.NewGuid(), Name = "Two", Email = "two@example.com" };
        await repository.AddAsync(second);
        second.Email = " ONE@example.com ";

        var update = async () => await repository.UpdateAsync(second);
        await update.Should().ThrowAsync<DbUpdateException>();
    }
}
