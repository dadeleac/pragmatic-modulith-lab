using System.ComponentModel.DataAnnotations;

namespace Academy.Learners.Presentation;

public sealed record RegisterLearnerRequest(
    [param: Required, EmailAddress]
    string? Email,
    [param: Required]
    string? Name);
