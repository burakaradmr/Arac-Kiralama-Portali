using CarRentalPortal.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace CarRentalPortal.Hubs;

/// <summary>Yönetici paneline canlı bildirim akışı. Yalnız Admin rolü bağlanabilir.</summary>
[Authorize(Roles = "Admin")]
public class NotificationHub : Hub
{
    public const string AdminGroup = "admins";
    private readonly NotificationFeed _feed;

    public NotificationHub(NotificationFeed feed) => _feed = feed;

    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, AdminGroup);
        var snap = _feed.Snapshot();
        await Clients.Caller.SendAsync("init", snap.Items, snap.Unread);
        await base.OnConnectedAsync();
    }

    /// <summary>Sayfa yenilenince son bildirim listesini döner.</summary>
    public List<NotificationItem> Recent() => _feed.Snapshot().Items;

    /// <summary>Tüm bildirimleri okundu işaretler ve sayaç görüntüsünü sıfırlar.</summary>
    public async Task MarkAllRead()
    {
        _feed.MarkAllRead();
        // Aynı anda açık diğer yönetici sekmelerinin rozeti de sıfırlansın.
        await Clients.Group(AdminGroup).SendAsync("read");
    }
}
