
namespace BalticShore.Api.Models;

public class Photo
{
    public long PhotoId { get; set; }
    public long ReportId { get; set; }
    public string StorageKey { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty;
    public DateTime AddedAt { get; set; }

    public PollutionReport Report { get; set; } = null!;
}
