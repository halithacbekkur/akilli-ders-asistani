namespace AkilliAsistan.Services.Interfaces;

public interface INotificationCoordinator
{
    Task<int> CheckAndDispatchAsync(int userId, DateTime localNow, CancellationToken cancellationToken = default);
}
