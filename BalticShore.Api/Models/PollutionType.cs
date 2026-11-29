
namespace BalticShore.Api.Models;

public class PollutionType
{
    public long TypeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public ICollection<PollutionReport> Reports { get; set; } = new List<PollutionReport>();
}
