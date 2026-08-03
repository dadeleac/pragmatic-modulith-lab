using Academy.Learners.Domain;

namespace Academy.Learners.Application.RegisterLearner;

public interface IRegisterLearnerPersistence
{
    Task<bool> TryAddAsync(Learner learner, CancellationToken cancellationToken);
}
