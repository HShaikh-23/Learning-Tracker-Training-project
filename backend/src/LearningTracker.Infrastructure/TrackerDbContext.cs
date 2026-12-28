using Microsoft.EntityFrameworkCore;

namespace LearningTracker.Infrastructure;

public sealed class TrackerDbContext(DbContextOptions<TrackerDbContext> options) : DbContext(options)
{
    public DbSet<InitializationState> InitializationStates => Set<InitializationState>();
    public DbSet<LearnerRecord> Learners => Set<LearnerRecord>();
    public DbSet<CourseRecord> Courses => Set<CourseRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LearnerRecord>(entity =>
        {
            entity.ToTable("Learners");
            entity.HasKey(learner => learner.Id);
            entity.Property(learner => learner.Id).ValueGeneratedNever();
            entity.Property(learner => learner.Name).IsRequired();
            entity.Property(learner => learner.Email).IsRequired();
            entity.Property(learner => learner.NormalizedEmail).IsRequired();
            entity.HasIndex(learner => learner.NormalizedEmail).IsUnique();
        });

        modelBuilder.Entity<CourseRecord>(entity =>
        {
            entity.ToTable("Courses", table =>
                table.HasCheckConstraint("CK_Courses_Status", "\"Status\" IN ('NotStarted', 'InProgress', 'Completed')"));
            entity.HasKey(course => course.Id);
            entity.Property(course => course.Id).ValueGeneratedNever();
            entity.Property(course => course.Title).IsRequired();
            entity.Property(course => course.Status).IsRequired();
            entity.Property(course => course.DueDate).HasColumnType("TEXT").IsRequired();
            entity.HasOne<LearnerRecord>().WithMany().HasForeignKey(course => course.LearnerId)
                .IsRequired().OnDelete(DeleteBehavior.Cascade);
        });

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
