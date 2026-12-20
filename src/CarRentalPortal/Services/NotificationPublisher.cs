using CarRentalPortal.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace CarRentalPortal.Services;

/// <summary>Bildirimi feed'e ekler ve bağlı tüm yöneticilere SignalR üzerinden yayınlar.</summary>
public class NotificationPublisher
{
    private readonly IHubContext<NotificationHub> _hub;
    private readonly NotificationFeed _feed;
    private readonly ILogger<NotificationPublisher> _logger;

    public NotificationPublisher(IHubContext<NotificationHub> hub, NotificationFeed feed, ILogger<NotificationPublisher> logger)
    {
        _hub = hub;
        _feed = feed;
        _logger = logger;
    }

    public async Task PublishAsync(string title, string message, string? url = null, string kind = "info")
    {
        var item = _feed.Add(title, message, kind, url);
        try
        {
            await _hub.Clients.Group(NotificationHub.AdminGroup).SendAsync("notification", item);
        }
        catch (Exception ex)
        {
            // Bildirim gitmemesi ana işlemi bozmamalı (ör. SignalR bağlantısı yok).
            _logger.LogWarning(ex, "SignalR bildirimi gonderilemedi: {Title}", title);
        }
    }
}
