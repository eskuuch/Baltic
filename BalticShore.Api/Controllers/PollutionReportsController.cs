
using System.Security.Claims;
using BalticShore.Api.Data;
using BalticShore.Api.DTOs;
using BalticShore.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BalticShore.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = "RegisteredUser")]
public class PollutionReportsController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public PollutionReportsController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreatePollutionReportRequest request,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!long.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        if (request.ClientSyncId.HasValue)
        {
            var existingReport = await _db.PollutionReports
                .FirstOrDefaultAsync(
                    x => x.ClientSyncId == request.ClientSyncId,
                    cancellationToken);

            if (existingReport != null)
            {
                if (existingReport.AuthorId != userId)
                {
                    return Conflict(new
                    {
                        message = "Идентификатор синхронизации уже используется."
                    });
                }

                return Ok(new
                {
                    reportId = existingReport.ReportId,
                    authorId = existingReport.AuthorId,
                    typeId = existingReport.TypeId,
                    description = existingReport.Description,
                    detectedAt = existingReport.DetectedAt,
                    createdAt = existingReport.CreatedAt,
                    status = existingReport.Status,
                    syncStatus = existingReport.SyncStatus
                });
            }
        }

        if (string.IsNullOrWhiteSpace(request.Description))
        {
            return BadRequest(new
            {
                message = "Описание сообщения не может быть пустым."
            });
        }

        var pollutionTypeExists = await _db.PollutionTypes
            .AnyAsync(
                x => x.TypeId == request.TypeId!.Value,
                cancellationToken);

        if (!pollutionTypeExists)
        {
            return BadRequest(new
            {
                message = "Указанный тип загрязнения не найден."
            });
        }

        var detectedAt = request.DetectedAt!.Value;

        if (detectedAt.Kind == DateTimeKind.Unspecified)
        {
            return BadRequest(new
            {
                message = "Дата обнаружения должна содержать часовой пояс."
            });
        }

        var report = new PollutionReport
        {
            AuthorId = userId,
            TypeId = request.TypeId.Value,
            ClientSyncId = request.ClientSyncId,
            Description = request.Description.Trim(),
            DetectedAt = detectedAt.ToUniversalTime(),
            CreatedAt = DateTime.UtcNow,
            Status = "Ожидает модерации",
            SyncStatus = "Отправлено",
            Location = new Location
            {
                Latitude = request.Latitude!.Value,
                Longitude = request.Longitude!.Value,
                Description = request.LocationDescription
            }
        };

        _db.PollutionReports.Add(report);

        await _db.SaveChangesAsync(cancellationToken);

        return Created($"/api/reports/{report.ReportId}", new
        {
            reportId = report.ReportId,
            authorId = report.AuthorId,
            typeId = report.TypeId,
            description = report.Description,
            detectedAt = report.DetectedAt,
            createdAt = report.CreatedAt,
            status = report.Status,
            syncStatus = report.SyncStatus
        });
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyReports(
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!long.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        var reports = await _db.PollutionReports
            .AsNoTracking()
            .Where(x => x.AuthorId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new
            {
                reportId = x.ReportId,
                typeId = x.TypeId,
                typeName = x.Type.Name,
                description = x.Description,
                detectedAt = x.DetectedAt,
                createdAt = x.CreatedAt,
                status = x.Status,
                syncStatus = x.SyncStatus,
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
                    format = photo.Format,
                    addedAt = photo.AddedAt
                }).ToList()
            })
            .ToListAsync(cancellationToken);

        return Ok(reports);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetReport(
        long id,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!long.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        var report = await _db.PollutionReports
            .AsNoTracking()
            .Where(x => x.ReportId == id && x.AuthorId == userId)
            .Select(x => new
            {
                reportId = x.ReportId,
                typeId = x.TypeId,
                typeName = x.Type.Name,
                description = x.Description,
                detectedAt = x.DetectedAt,
                createdAt = x.CreatedAt,
                status = x.Status,
                syncStatus = x.SyncStatus,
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
                    format = photo.Format,
                    addedAt = photo.AddedAt
                }).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (report == null)
        {
            return NotFound(new
            {
                message = "Сообщение не найдено."
            });
        }

        return Ok(report);
    }
}
