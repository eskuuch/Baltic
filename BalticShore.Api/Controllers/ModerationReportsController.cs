using BalticShore.Api.Data;
using BalticShore.Api.DTOs;
using BalticShore.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BalticShore.Api.Controllers;

[ApiController]
[Route("api/moderation/reports")]
[Authorize(Roles = "Moderator")]
public class ModerationReportsController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public ModerationReportsController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet("pending")]
    public async Task<IActionResult> GetPending(
        CancellationToken cancellationToken)
    {
        var reports = await _db.PollutionReports
            .AsNoTracking()
            .Where(x => x.Status == "Ожидает модерации")
            .OrderBy(x => x.CreatedAt)
            .Select(x => new
            {
                reportId = x.ReportId,
                authorId = x.AuthorId,
                authorName = x.Author.Name,
                typeId = x.TypeId,
                typeName = x.Type.Name,
                description = x.Description,
                detectedAt = x.DetectedAt,
                createdAt = x.CreatedAt,
                status = x.Status,
                location = x.Location == null ? null : new
                {
                    latitude = x.Location.Latitude,
                    longitude = x.Location.Longitude,
                    description = x.Location.Description
                },
                photos = x.Photos.Select(photo => new
                {
                    photoId = photo.PhotoId,
                    fileName = photo.FileName,
                    format = photo.Format
                }).ToList()
            })
            .ToListAsync(cancellationToken);

        return Ok(reports);
    }

    [HttpPost("{id:long}/approve")]
    [HttpGet("processed")]
    public async Task<IActionResult> GetProcessed(
    CancellationToken cancellationToken)
    {
        var reports = await _db.PollutionReports
            .AsNoTracking()
            .Where(x => x.Status == "Одобрено" || x.Status == "Отклонено")
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new
            {
                reportId = x.ReportId,
                authorId = x.AuthorId,
                authorName = x.Author.Name,
                typeId = x.TypeId,
                typeName = x.Type.Name,
                description = x.Description,
                detectedAt = x.DetectedAt,
                createdAt = x.CreatedAt,
                status = x.Status,
                rejectionReason = x.RejectionReason,
                location = x.Location == null ? null : new
                {
                    latitude = x.Location.Latitude,
                    longitude = x.Location.Longitude,
                    description = x.Location.Description
                },
                photos = x.Photos.Select(photo => new
                {
                    photoId = photo.PhotoId,
                    fileName = photo.FileName,
                    format = photo.Format
                }).ToList()
            })
            .ToListAsync(cancellationToken);

        return Ok(reports);
    }
    public async Task<IActionResult> Approve(
        long id,
        CancellationToken cancellationToken)
    {
        var report = await _db.PollutionReports
            .FirstOrDefaultAsync(x => x.ReportId == id, cancellationToken);

        if (report == null)
        {
            return NotFound(new { message = "Сообщение не найдено." });
        }

        if (report.Status != "Ожидает модерации")
        {
            return Conflict(new
            {
                message = "Можно одобрить только сообщения, ожидающие модерации."
            });
        }

        report.Status = "Одобрено";
        report.RejectionReason = null;

        _db.Notifications.Add(new Notification
        {
            RecipientId = report.AuthorId,
            Text = $"Ваше сообщение №{report.ReportId} одобрено модератором.",
            CreatedAt = DateTime.UtcNow,
            IsRead = false
        });

        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            reportId = report.ReportId,
            status = report.Status
        });
    }

    [HttpPost("{id:long}/reject")]
    public async Task<IActionResult> Reject(
        long id,
        [FromBody] RejectReportRequest request,
        CancellationToken cancellationToken)
    {
        var report = await _db.PollutionReports
            .FirstOrDefaultAsync(x => x.ReportId == id, cancellationToken);

        if (report == null)
        {
            return NotFound(new { message = "Сообщение не найдено." });
        }

        if (report.Status != "Ожидает модерации")
        {
            return Conflict(new
            {
                message = "Можно отклонить только сообщения, ожидающие модерации."
            });
        }

        var reason = request.Reason.Trim();

        if (string.IsNullOrWhiteSpace(reason))
        {
            return BadRequest(new
            {
                message = "Необходимо указать причину отклонения."
            });
        }

        report.Status = "Отклонено";
        report.RejectionReason = reason;

        _db.Notifications.Add(new Notification
        {
            RecipientId = report.AuthorId,
            Text = $"Ваше сообщение №{report.ReportId} отклонено. Причина: {reason}",
            CreatedAt = DateTime.UtcNow,
            IsRead = false
        });

        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            reportId = report.ReportId,
            status = report.Status,
            rejectionReason = report.RejectionReason
        });
    }

    [HttpPost("{id:long}/archive")]
    public async Task<IActionResult> Archive(
        long id,
        CancellationToken cancellationToken)
    {
        var report = await _db.PollutionReports
            .FirstOrDefaultAsync(x => x.ReportId == id, cancellationToken);

        if (report == null)
        {
            return NotFound(new { message = "Сообщение не найдено." });
        }

        if (report.Status != "Одобрено" && report.Status != "Отклонено")
        {
            return Conflict(new
            {
                message = "Архивировать можно только одобренные или отклонённые сообщения."
            });
        }

        report.Status = "Архивировано";

        _db.Notifications.Add(new Notification
        {
            RecipientId = report.AuthorId,
            Text = $"Ваше сообщение №{report.ReportId} перемещено в архив.",
            CreatedAt = DateTime.UtcNow,
            IsRead = false
        });

        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            reportId = report.ReportId,
            status = report.Status
        });
    }
   
}