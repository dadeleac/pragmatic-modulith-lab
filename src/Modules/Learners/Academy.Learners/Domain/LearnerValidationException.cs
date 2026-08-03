namespace Academy.Learners.Domain;

public sealed class LearnerValidationException(string message) : Exception(message);
