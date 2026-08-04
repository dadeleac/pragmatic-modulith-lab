using Academy.Notifications.Contracts;
using Academy.Notifications.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Academy.Notifications.Presentation;

[ApiController]
[Route("api/notifications")]
public sealed class NotificationsController(NotificationService notificationService) : ControllerBase
{
    [HttpGet("enrollments/{enrollmentId:guid}")]
    [ProducesResponseType<NotificationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NotificationDto>> GetByEnrollment(
        Guid enrollmentId,
        CancellationToken cancellationToken) =>
        Ok(await notificationService.GetByEnrollmentAsync(enrollmentId, cancellationToken));
}
