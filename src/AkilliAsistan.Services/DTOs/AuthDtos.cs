namespace AkilliAsistan.Services.DTOs;

public sealed record RegisterRequest(
    string FullName,
    string Email,
    string Password,
    int DefaultReminderMinutes = 60);

public sealed record LoginRequest(
    string Email,
    string Password);

public sealed record UserProfileDto(
    int Id,
    string FullName,
    string Email,
    int DefaultReminderMinutes,
    DateTime CreatedAt = default);
