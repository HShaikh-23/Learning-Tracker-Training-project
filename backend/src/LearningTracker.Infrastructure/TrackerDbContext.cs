using Microsoft.EntityFrameworkCore;

namespace LearningTracker.Infrastructure;

public sealed class TrackerDbContext(DbContextOptions<TrackerDbContext> options) : DbContext(options)
{
    public DbSet<InitializationState> InitializationStates => Set<InitializationState>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InitializationState>(entity =>
        {
            entity.ToTable("InitializationState", table =>
            {
                table.HasCheckConstraint("CK_InitializationState_Id", "\"Id\" = 1");
                table.HasCheckConstraint("CK_InitializationState_Status", "\"Status\" IN ('Completed', 'Skipped')");
            });
            entity.HasKey(state => state.Id);
            entity.Property(state => state.Id).ValueGeneratedNever();
            entity.Property(state => state.Status).HasConversion<string>().IsRequired();
        });
    }
}
