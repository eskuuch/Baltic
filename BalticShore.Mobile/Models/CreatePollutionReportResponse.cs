namespace BalticShore.Mobile.Models;

public class CreatePollutionReportResponse
{
    public long ReportId { get; set; }
    public long AuthorId { get; set; }
    public long TypeId { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime DetectedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public string SyncStatus { get; set; } = string.Empty;
}