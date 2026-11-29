namespace BalticShore.Mobile.Models;

public class CreatePollutionReportRequest
{
    public long TypeId { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime DetectedAt { get; set; }
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public string? LocationDescription { get; set; }
    public Guid? ClientSyncId { get; set; }
}