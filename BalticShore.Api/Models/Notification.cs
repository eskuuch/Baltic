
namespace BalticShore.Api.Models;

public class Notification
{
    public long NotificationId { get; set; }
    public long RecipientId { get; set; }
    public string Text { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }

    public User Recipient { get; set; } = null!;
}
