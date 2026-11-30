
using SQLite;

namespace BalticShore.Mobile.Models;

[Table("local_reports")]
public class LocalPollutionReport
{
    [PrimaryKey, AutoIncrement]
    public int LocalId { get; set; }

    public string ClientSyncId { get; set; } = Guid.NewGuid().ToString();

    public long AuthorId { get; set; }

    public long TypeId { get; set; }

    public string TypeName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public DateTime DetectedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public bool HasCoordinates { get; set; } = true;

    public string? LocationDescription { get; set; }

    public string Status { get; set; } = "Черновик";

    public string SyncStatus { get; set; } = "Ожидает синхронизации";

    public bool IsDraft { get; set; }

    public long? ServerReportId { get; set; }

    public string? SyncError { get; set; }

    public string? PhotoPath { get; set; }

    public string? PhotoFileName { get; set; }
}
