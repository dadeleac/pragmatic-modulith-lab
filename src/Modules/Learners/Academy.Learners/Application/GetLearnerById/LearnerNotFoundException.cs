namespace Academy.Learners.Application.GetLearnerById;

public sealed class LearnerNotFoundException(Guid learnerId)
    : Exception($"Learner '{learnerId}' was not found.");
