
namespace BalticShore.Api.Models;

public class PollutionReport
{
    public Guid? ClientSyncId { get; set; }
    public long ReportId { get; set; }
    public long AuthorId { get; set; }
    public long TypeId { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime DetectedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = "Черновик";
    public string SyncStatus { get; set; } = "Ожидает синхронизации";
    public string? RejectionReason { get; set; }

    public User Author { get; set; } = null!;
    public PollutionType Type { get; set; } = null!;
    public Location Location { get; set; } = null!;
    public ICollection<Photo> Photos { get; set; } = new List<Photo>();
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
}
