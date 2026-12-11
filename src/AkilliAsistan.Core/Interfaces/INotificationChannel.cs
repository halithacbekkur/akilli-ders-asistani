using AkilliAsistan.Core.Models;

namespace AkilliAsistan.Core.Interfaces;

/// <summary>
/// Masaüstü toast, Telegram vb. bildirim kanalları için ortak arayüz.
/// </summary>
public interface INotificationChannel
{
    string ChannelName { get; }
    Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default);
}
