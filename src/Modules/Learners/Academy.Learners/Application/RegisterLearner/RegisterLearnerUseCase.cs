using Academy.Learners.Contracts;
using Academy.Learners.Domain;

namespace Academy.Learners.Application.RegisterLearner;

public sealed class RegisterLearnerUseCase(
    IRegisterLearnerPersistence persistence,
    TimeProvider timeProvider)
{
    public async Task<LearnerDto> ExecuteAsync(
        RegisterLearnerCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var now = timeProvider.GetUtcNow();
        var learner = Learner.Register(
            Guid.CreateVersion7(now),
            command.Email,
            command.Name,
            now);

        var wasAdded = await persistence.TryAddAsync(learner, cancellationToken);

        if (!wasAdded)
        {
            throw new LearnerEmailConflictException(learner.Email);
        }

        return new LearnerDto(
            learner.Id,
            learner.Email,
            learner.Name,
            learner.RegisteredAtUtc);
    }
}
