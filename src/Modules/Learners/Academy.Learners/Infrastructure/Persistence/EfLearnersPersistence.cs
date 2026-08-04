using Academy.Database;
using Academy.Learners.Application.Directory;
using Academy.Learners.Application.GetLearnerById;
using Academy.Learners.Application.ListLearners;
using Academy.Learners.Application.RegisterLearner;
using Academy.Learners.Contracts;
using Academy.Learners.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Academy.Learners.Infrastructure.Persistence;

internal sealed class EfLearnersPersistence :
    IRegisterLearnerPersistence,
    IGetLearnerByIdReader,
    IListLearnersReader,
    ILearnerExistencePersistence
{
    private readonly DatabaseSession databaseSession;

    public EfLearnersPersistence(
        LearnersDbContext dbContext,
        DatabaseSession databaseSession)
    {
        this.dbContext = dbContext;
        this.databaseSession = databaseSession;
    }

    private readonly LearnersDbContext dbContext;
    public async Task<bool> TryAddAsync(
        Learner learner,
        CancellationToken cancellationToken)
    {
        dbContext.Learners.Add(learner);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: LearnersDbContext.LearnerEmailUniqueIndexName
            })
        {
            dbContext.Entry(learner).State = EntityState.Detached;
            return false;
        }
    }

    public Task<LearnerDto?> FindAsync(
        Guid learnerId,
        CancellationToken cancellationToken)
    {
        return dbContext.Learners
            .AsNoTracking()
            .Where(learner => learner.Id == learnerId)
            .Select(learner => new LearnerDto(
                learner.Id,
                learner.Email,
                learner.Name,
                learner.RegisteredAtUtc))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<LearnerPage> ReadAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Learners.AsNoTracking();
        var offset = checked((page - 1) * pageSize);
        var totalCount = await query.LongCountAsync(cancellationToken);
        var items = await query
            .OrderBy(learner => learner.Email)
            .ThenBy(learner => learner.Id)
            .Skip(offset)
            .Take(pageSize)
            .Select(learner => new LearnerDto(
                learner.Id,
                learner.Email,
                learner.Name,
                learner.RegisteredAtUtc))
            .ToListAsync(cancellationToken);

        return new LearnerPage(items, page, pageSize, totalCount);
    }

    public async Task<bool> ExistsAsync(
        Guid learnerId,
        CancellationToken cancellationToken)
    {
        await databaseSession.EnlistAsync(dbContext, cancellationToken);
        return await dbContext.Learners
            .AsNoTracking()
            .AnyAsync(learner => learner.Id == learnerId, cancellationToken);
    }
}
