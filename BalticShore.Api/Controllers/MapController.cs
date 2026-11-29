using BalticShore.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BalticShore.Api.Controllers;

[ApiController]
[Route("api/map")]
[AllowAnonymous]
public class MapController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public MapController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet("reports")]
    public async Task<IActionResult> GetReports(
        [FromQuery] long? typeId,
        [FromQuery] DateTime? detectedFrom,
        [FromQuery] DateTime? detectedTo,
        CancellationToken cancellationToken)
    {
        if (detectedFrom.HasValue &&
            detectedTo.HasValue &&
            detectedFrom.Value > detectedTo.Value)
        {
            return BadRequest(new
            {
                message = "Начальная дата не может быть позже конечной."
            });
        }

        var query = _db.PollutionReports
            .AsNoTracking()
            .Where(x =>
                x.Status == "Одобрено" &&
                x.Location != null);

        if (typeId.HasValue)
        {
            query = query.Where(x => x.TypeId == typeId.Value);
        }

        if (detectedFrom.HasValue)
        {
            query = query.Where(
                x => x.DetectedAt >= detectedFrom.Value);
        }

        if (detectedTo.HasValue)
        {
            query = query.Where(
                x => x.DetectedAt <= detectedTo.Value);
        }

        var reports = await query
            .OrderByDescending(x => x.DetectedAt)
            .Select(x => new
            {
                reportId = x.ReportId,
                typeId = x.TypeId,
                typeName = x.Type.Name,
                description = x.Description,
                detectedAt = x.DetectedAt,
                location = new
                {
                    latitude = x.Location!.Latitude,
                    longitude = x.Location!.Longitude,
                    description = x.Location.Description
                },
                photoCount = x.Photos.Count()
            })
            .ToListAsync(cancellationToken);

        return Ok(reports);
    }

    [HttpGet("reports/{id:long}")]
    public async Task<IActionResult> GetReport(
        long id,
        CancellationToken cancellationToken)
    {
        var report = await _db.PollutionReports
            .AsNoTracking()
            .Where(x =>
                x.ReportId == id &&
                x.Status == "Одобрено" &&
                x.Location != null)
            .Select(x => new
            {
                reportId = x.ReportId,
                typeId = x.TypeId,
                typeName = x.Type.Name,
                description = x.Description,
                detectedAt = x.DetectedAt,
                createdAt = x.CreatedAt,
                location = new
                {
                    latitude = x.Location!.Latitude,
                    longitude = x.Location!.Longitude,
                    description = x.Location.Description
                },
                photos = x.Photos.Select(photo => new
                {
                    photoId = photo.PhotoId,
                    fileName = photo.FileName,
                    format = photo.Format
                }).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (report == null)
        {
            return NotFound(new
            {
                message = "Одобренное сообщение не найдено."
            });
        }

        return Ok(report);
    }
}