
namespace BalticShore.Api.Models;

public class Comment
{
    public long CommentId { get; set; }
    public long ReportId { get; set; }
    public long AuthorId { get; set; }
    public string Text { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public PollutionReport Report { get; set; } = null!;
    public User Author { get; set; } = null!;
}
