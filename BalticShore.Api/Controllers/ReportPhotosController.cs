using System.Security.Claims;
using BalticShore.Api.Data;
using BalticShore.Api.DTOs;
using BalticShore.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BalticShore.Api.Controllers;

[ApiController]
[Route("api/reports/{reportId:long}/photos")]
[Authorize]
public class ReportPhotosController : ControllerBase
{
    private const long MaxFileSize = 10 * 1024 * 1024;

    private readonly ApplicationDbContext _db;
    private readonly string _photosDirectory;

    public ReportPhotosController(
        ApplicationDbContext db,
        IWebHostEnvironment environment)
    {
        _db = db;
        _photosDirectory = Path.Combine(
            environment.ContentRootPath,
            "App_Data",
            "Photos");
    }

    [HttpPost]
    [Authorize(Roles = "RegisteredUser")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxFileSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxFileSize)]
    public async Task<IActionResult> Upload(
        long reportId,
        [FromForm] UploadPhotoRequest request,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!long.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        if (request.File == null || request.File.Length == 0)
        {
            return BadRequest(new { message = "Выберите фотографию." });
        }

        if (request.File.Length > MaxFileSize)
        {
            return BadRequest(new { message = "Размер фотографии не должен превышать 10 МБ." });
        }

        var report = await _db.PollutionReports
            .FirstOrDefaultAsync(
                x => x.ReportId == reportId && x.AuthorId == userId,
                cancellationToken);

        if (report == null)
        {
            return NotFound(new { message = "Сообщение не найдено." });
        }

        if (report.Status != "Ожидает модерации")
        {
            return Conflict(new
            {
                message = "Добавлять фотографии можно только к сообщениям, ожидающим модерации."
            });
        }

        var originalFileName = Path.GetFileName(request.File.FileName);
        var extension = Path.GetExtension(originalFileName).ToLowerInvariant();

        if (extension != ".jpg" &&
            extension != ".jpeg" &&
            extension != ".png")
        {
            return BadRequest(new
            {
                message = "Допускаются только фотографии JPG, JPEG и PNG."
            });
        }

        var header = new byte[8];

        await using (var input = request.File.OpenReadStream())
        {
            var bytesRead = await input.ReadAsync(
                header.AsMemory(0, header.Length),
                cancellationToken);

            var isJpeg = bytesRead >= 3 &&
                         header[0] == 0xFF &&
                         header[1] == 0xD8 &&
                         header[2] == 0xFF;

            var isPng = bytesRead == 8 &&
                        header[0] == 0x89 &&
                        header[1] == 0x50 &&
                        header[2] == 0x4E &&
                        header[3] == 0x47 &&
                        header[4] == 0x0D &&
                        header[5] == 0x0A &&
                        header[6] == 0x1A &&
                        header[7] == 0x0A;

            if (!((isJpeg && (extension == ".jpg" || extension == ".jpeg")) ||
                  (isPng && extension == ".png")))
            {
                return BadRequest(new
                {
                    message = "Содержимое файла не соответствует формату фотографии."
                });
            }

            Directory.CreateDirectory(_photosDirectory);

            var format = isPng ? "PNG" : "JPEG";
            var storageKey = $"{Guid.NewGuid():N}{extension}";
            var filePath = Path.Combine(_photosDirectory, storageKey);

            try
            {
                await using (var output = new FileStream(
                    filePath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    81920,
                    true))
                {
                    await request.File.CopyToAsync(output, cancellationToken);
                }

                var photo = new Photo
                {
                    ReportId = reportId,
                    StorageKey = storageKey,
                    FileName = originalFileName.Length > 255
                        ? originalFileName[..255]
                        : originalFileName,
                    Format = format,
                    AddedAt = DateTime.UtcNow
                };

                _db.Photos.Add(photo);

                await _db.SaveChangesAsync(cancellationToken);

                return Created(
                    $"/api/reports/{reportId}/photos/{photo.PhotoId}",
                    new
                    {
                        photoId = photo.PhotoId,
                        reportId = photo.ReportId,
                        fileName = photo.FileName,
                        format = photo.Format,
                        addedAt = photo.AddedAt
                    });
            }
            catch
            {
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }

                throw;
            }
        }
    }

    [HttpGet("{photoId:long}")]
    public async Task<IActionResult> Download(
        long reportId,
        long photoId,
        CancellationToken cancellationToken)
    {
        var photo = await _db.Photos
            .Include(x => x.Report)
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.PhotoId == photoId && x.ReportId == reportId,
                cancellationToken);

        if (photo == null)
        {
            return NotFound(new { message = "Фотография не найдена." });
        }

        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isOwner = long.TryParse(userIdValue, out var userId) &&
                      photo.Report.AuthorId == userId;

        if (!isOwner && !User.IsInRole("Moderator"))
        {
            return Forbid();
        }

        var rootPath = Path.GetFullPath(_photosDirectory);
        var filePath = Path.GetFullPath(
            Path.Combine(rootPath, photo.StorageKey));

        if (!filePath.StartsWith(
                rootPath + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
        {
            return NotFound();
        }

        if (!System.IO.File.Exists(filePath))
        {
            return NotFound(new { message = "Файл фотографии не найден в хранилище." });
        }

        var contentType = photo.Format == "PNG"
            ? "image/png"
            : "image/jpeg";

        return PhysicalFile(filePath, contentType, photo.FileName);
    }
}