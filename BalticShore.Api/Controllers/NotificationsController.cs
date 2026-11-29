using System.Security.Claims;
using BalticShore.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BalticShore.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public NotificationsController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyNotifications(
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!long.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        var notifications = await _db.Notifications
            .AsNoTracking()
            .Where(x => x.RecipientId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new
            {
                notificationId = x.NotificationId,
                text = x.Text,
                createdAt = x.CreatedAt,
                isRead = x.IsRead
            })
            .ToListAsync(cancellationToken);

        return Ok(notifications);
    }

    [HttpPut("{id:long}/read")]
    public async Task<IActionResult> MarkAsRead(
        long id,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!long.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        var notification = await _db.Notifications
            .FirstOrDefaultAsync(
                x => x.NotificationId == id && x.RecipientId == userId,
                cancellationToken);

        if (notification == null)
        {
            return NotFound(new
            {
                message = "Уведомление не найдено."
            });
        }

        notification.IsRead = true;

        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            notificationId = notification.NotificationId,
            isRead = notification.IsRead
        });
    }
}