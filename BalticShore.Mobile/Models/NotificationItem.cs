namespace BalticShore.Mobile.Models;

public class NotificationItem
{
    public long NotificationId { get; set; }
    public string Text { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }

    public string ReadStatus => IsRead ? "Прочитано" : "Новое";

    public string CreatedAtText =>
        CreatedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
}