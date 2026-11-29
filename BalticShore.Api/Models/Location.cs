
namespace BalticShore.Api.Models;

public class Location
{
    public long LocationId { get; set; }
    public long ReportId { get; set; }
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public string? Description { get; set; }

    public PollutionReport Report { get; set; } = null!;
}
