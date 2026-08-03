namespace Academy.Learners.Application.RegisterLearner;

public sealed class LearnerEmailConflictException(string email)
    : Exception($"A learner with email '{email}' already exists.");
