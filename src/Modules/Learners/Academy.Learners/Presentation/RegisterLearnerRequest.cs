using System.ComponentModel.DataAnnotations;
using Academy.Learners.Domain;

namespace Academy.Learners.Presentation;

public sealed record RegisterLearnerRequest(
    [param: Required, StringLength(Learner.MaximumEmailLength), EmailAddress]
    string? Email,
    [param: Required, StringLength(Learner.MaximumNameLength, MinimumLength = Learner.MinimumNameLength)]
    string? Name);
