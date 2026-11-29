using System.Globalization;

namespace BalticShore.Mobile.Models;

public class MapReport
{
    public long ReportId { get; set; }
    public long TypeId { get; set; }
    public string TypeName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime DetectedAt { get; set; }
    public MapReportLocation? Location { get; set; }
    public int PhotoCount { get; set; }

    public string CoordinatesText =>
        Location == null
            ? "Координаты отсутствуют"
            : $"Координаты: {Location.Latitude.ToString("F6", CultureInfo.InvariantCulture)}, {Location.Longitude.ToString("F6", CultureInfo.InvariantCulture)}";

    public string LocationDescriptionText =>
        string.IsNullOrWhiteSpace(Location?.Description)
            ? "Местоположение не указано"
            : Location.Description;

    public string DetectedAtText =>
        $"Обнаружено: {DetectedAt.ToLocalTime():dd.MM.yyyy HH:mm}";
}

public class MapReportLocation
{
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public string? Description { get; set; }
}