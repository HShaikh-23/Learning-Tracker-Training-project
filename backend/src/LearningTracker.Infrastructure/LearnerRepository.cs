using Microsoft.EntityFrameworkCore;

namespace LearningTracker.Infrastructure;

public sealed class LearnerRepository(TrackerDbContext db)
{
    public async Task AddAsync(LearnerRecord learner, CancellationToken cancellationToken = default)
    {
        Normalize(learner);
        db.Learners.Add(learner);
        await db.SaveChangesAsync(cancellationToken);
        db.Entry(learner).State = EntityState.Detached;
    }

    public Task<LearnerRecord?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Learners.AsNoTracking().SingleOrDefaultAsync(learner => learner.Id == id, cancellationToken);

    public async Task<IReadOnlyList<LearnerRecord>> ListAsync(CancellationToken cancellationToken = default) =>
        await db.Learners.AsNoTracking().ToListAsync(cancellationToken);

    public async Task<bool> UpdateAsync(LearnerRecord learner, CancellationToken cancellationToken = default)
    {
        var existing = await db.Learners.FindAsync([learner.Id], cancellationToken);
        if (existing is null) return false;
        Normalize(learner);
        db.Entry(existing).CurrentValues.SetValues(learner);
        await db.SaveChangesAsync(cancellationToken);
        db.Entry(existing).State = EntityState.Detached;
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var existing = await db.Learners.FindAsync([id], cancellationToken);
        if (existing is null) return false;
        db.Learners.Remove(existing);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static void Normalize(LearnerRecord learner)
    {
        learner.Name = learner.Name.Trim();
        learner.Email = learner.Email.Trim();
        learner.NormalizedEmail = learner.Email.ToUpperInvariant();
    }
}
