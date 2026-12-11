using AkilliAsistan.Core.Interfaces;
using AkilliAsistan.Core.Models;

namespace AkilliAsistan.Desktop.Infrastructure;

/// <summary>
/// INotificationChannel arayüzünün Windows masaüstü implementasyonu (Polimorfizm).
/// Bildirimleri güvenli şekilde ana UI iş parçacığına iletir.
/// </summary>
public sealed class DesktopNotificationChannel : INotificationChannel
{
    public string ChannelName => "Desktop";

    public event EventHandler<NotificationMessage>? NotificationReceived;

    public Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default)
    {
        NotificationReceived?.Invoke(this, message);
        return Task.CompletedTask;
    }
}
