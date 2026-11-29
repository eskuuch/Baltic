using System.ComponentModel.DataAnnotations;

namespace BalticShore.Api.DTOs;

public class PollutionTypeRequest
{
    [Required]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
}