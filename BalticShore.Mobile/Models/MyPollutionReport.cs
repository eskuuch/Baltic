
using System.Text.Json.Serialization;

namespace BalticShore.Mobile.Models;

public class MyPollutionReport
{
    public long ReportId { get; set; }

    public long TypeId { get; set; }

    public string TypeName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public DateTime DetectedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public string Status { get; set; } = string.Empty;

    public string SyncStatus { get; set; } = string.Empty;

    public string? RejectionReason { get; set; }

    public ReportLocation? Location { get; set; }

    public int LocalId { get; set; }

    public bool IsDraft { get; set; }

    public bool HasCoordinates { get; set; } = true;

    public List<ReportPhoto> Photos { get; set; } = new();

    [JsonIgnore]
    public string? LocalPhotoPath { get; set; }

    [JsonIgnore]
    public string? LocalPhotoFileName { get; set; }

    [JsonIgnore]
    public bool HasPhoto =>
        !string.IsNullOrWhiteSpace(LocalPhotoPath) ||
        Photos.Count > 0;

    public string DetectedAtText =>
        $"Обнаружено: {DetectedAt.ToLocalTime():dd.MM.yyyy HH:mm}";

    public string CreatedAtText =>
        $"Создано: {CreatedAt.ToLocalTime():dd.MM.yyyy HH:mm}";

    public string CoordinatesText =>
        Location == null
            ? "Координаты отсутствуют"
            : $"Координаты: {Location.Latitude:F6}, {Location.Longitude:F6}";

    public string LocationDescriptionText =>
        string.IsNullOrWhiteSpace(Location?.Description)
            ? "Местоположение не указано"
            : Location.Description;
}

public class ReportLocation
{
    public decimal Latitude { get; set; }

    public decimal Longitude { get; set; }

    public string? Description { get; set; }
}

public class ReportPhoto
{
    public long PhotoId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string Format { get; set; } = string.Empty;

    public DateTime AddedAt { get; set; }
}
