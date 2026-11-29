namespace BalticShore.Mobile.Models;

public class ModerationReport
{
    public long ReportId { get; set; }
    public long AuthorId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public long TypeId { get; set; }
    public string TypeName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime DetectedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? RejectionReason { get; set; }
    public ModerationLocation? Location { get; set; }
    public List<ModerationPhoto> Photos { get; set; } = new();

    public string DetectedAtText =>
        $"Обнаружено: {DetectedAt.ToLocalTime():dd.MM.yyyy HH:mm}";

    public string LocationText =>
        Location == null
            ? "Координаты отсутствуют"
            : $"{Location.Latitude:F6}, {Location.Longitude:F6}";

    public string PhotoCountText =>
        $"Фотографий: {Photos.Count}";
}

public class ModerationLocation
{
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public string? Description { get; set; }
}

public class ModerationPhoto
{
    public long PhotoId { get; set; }
    public long ReportId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty;
}