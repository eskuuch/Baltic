using System.ComponentModel.DataAnnotations;

namespace BalticShore.Api.DTOs;

public class CreatePollutionReportRequest
{
    public Guid? ClientSyncId { get; set; }
    [Required]
    public long? TypeId { get; set; }

    [Required]
    public string Description { get; set; } = string.Empty;

    [Required]
    public DateTime? DetectedAt { get; set; }

    [Required]
    [Range(typeof(decimal), "-90", "90")]
    public decimal? Latitude { get; set; }

    [Required]
    [Range(typeof(decimal), "-180", "180")]
    public decimal? Longitude { get; set; }

    public string? LocationDescription { get; set; }
}