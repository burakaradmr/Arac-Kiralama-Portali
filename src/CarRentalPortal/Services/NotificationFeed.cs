namespace CarRentalPortal.Services;

/// <summary>SignalR ile yönetici paneline gönderilen bildirim.</summary>
public record NotificationItem(int Id, string Title, string Message, string Kind, string? Url, DateTime At)
{
    public string AtText => At.ToString("HH:mm");
}

/// <summary>
/// Son bildirimlerin bellek içi halka listesi. Yeni bağlanan yönetici geçmişi görür,
/// okunmamış sayısı oturumlar arasında korunur (tek sunucu, demo ölçeği).
/// </summary>
public class NotificationFeed
{
    private const int Capacity = 25;
    private readonly object _gate = new();
    private readonly List<NotificationItem> _items = new();
    private int _nextId;
    private int _unread;

    public NotificationItem Add(string title, string message, string kind = "info", string? url = null)
    {
        lock (_gate)
        {
            var item = new NotificationItem(++_nextId, title, message, kind, url, DateTime.Now);
            _items.Insert(0, item);
            if (_items.Count > Capacity)
                _items.RemoveAt(_items.Count - 1);
            _unread++;
            return item;
        }
    }

    public (List<NotificationItem> Items, int Unread) Snapshot()
    {
        lock (_gate)
            return (_items.ToList(), _unread);
    }

    public void MarkAllRead()
    {
        lock (_gate)
            _unread = 0;
    }
}
