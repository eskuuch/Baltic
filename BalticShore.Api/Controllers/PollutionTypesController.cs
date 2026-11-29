using BalticShore.Api.Data;
using BalticShore.Api.DTOs;
using BalticShore.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BalticShore.Api.Controllers;

[ApiController]
[Route("api/pollution-types")]
public class PollutionTypesController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public PollutionTypesController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var types = await _db.PollutionTypes
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new
            {
                typeId = x.TypeId,
                name = x.Name,
                description = x.Description
            })
            .ToListAsync(cancellationToken);

        return Ok(types);
    }

    [HttpPost]
    [Authorize(Roles = "Moderator")]
    public async Task<IActionResult> Create(
        [FromBody] PollutionTypeRequest request,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest(new { message = "Название типа обязательно." });
        }

        var type = new PollutionType
        {
            Name = name,
            Description = request.Description?.Trim()
        };

        _db.PollutionTypes.Add(type);
        await _db.SaveChangesAsync(cancellationToken);

        return Created("/api/pollution-types", new
        {
            typeId = type.TypeId,
            name = type.Name,
            description = type.Description
        });
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = "Moderator")]
    public async Task<IActionResult> Update(
        long id,
        [FromBody] PollutionTypeRequest request,
        CancellationToken cancellationToken)
    {
        var type = await _db.PollutionTypes
            .FirstOrDefaultAsync(x => x.TypeId == id, cancellationToken);

        if (type == null)
        {
            return NotFound(new { message = "Тип загрязнения не найден." });
        }

        var name = request.Name.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest(new { message = "Название типа обязательно." });
        }

        type.Name = name;
        type.Description = request.Description?.Trim();

        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            typeId = type.TypeId,
            name = type.Name,
            description = type.Description
        });
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = "Moderator")]
    public async Task<IActionResult> Delete(
        long id,
        CancellationToken cancellationToken)
    {
        var type = await _db.PollutionTypes
            .FirstOrDefaultAsync(x => x.TypeId == id, cancellationToken);

        if (type == null)
        {
            return NotFound(new { message = "Тип загрязнения не найден." });
        }

        var hasReports = await _db.PollutionReports
            .AnyAsync(x => x.TypeId == id, cancellationToken);

        if (hasReports)
        {
            return Conflict(new
            {
                message = "Нельзя удалить тип загрязнения, который используется в сообщениях."
            });
        }

        _db.PollutionTypes.Remove(type);
        await _db.SaveChangesAsync(cancellationToken);

        return NoContent();
    }
}