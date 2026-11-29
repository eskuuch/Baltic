using System.ComponentModel.DataAnnotations;

namespace BalticShore.Api.DTOs;

public class RejectReportRequest
{
    [Required]
    [StringLength(500, MinimumLength = 3)]
    public string Reason { get; set; } = string.Empty;
}