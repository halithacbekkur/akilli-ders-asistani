using AkilliAsistan.Core.Enums;

namespace AkilliAsistan.Services.Implementations;

/// <summary>
/// .NET DayOfWeek ile ISO-8601 gün numaralandırması arasında dönüşüm sağlar.
/// </summary>
internal static class DayOfWeekMapper
{
    public static IsoDayOfWeek ToIsoDayOfWeek(DayOfWeek dayOfWeek)
        => dayOfWeek == DayOfWeek.Sunday ? IsoDayOfWeek.Sunday : (IsoDayOfWeek)(int)dayOfWeek;

    public static DateTime EnsureUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Local).ToUniversalTime()
    };
}
