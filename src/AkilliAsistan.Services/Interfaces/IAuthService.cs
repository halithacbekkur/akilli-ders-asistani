using AkilliAsistan.Services.DTOs;

namespace AkilliAsistan.Services.Interfaces;

public interface IAuthService
{
    Task<UserProfileDto> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<UserProfileDto> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<UserProfileDto> GetProfileAsync(int userId, CancellationToken cancellationToken = default);
    Task<UserProfileDto> UpdateDefaultReminderAsync(int userId, int defaultReminderMinutes, CancellationToken cancellationToken = default);
}
