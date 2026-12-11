namespace AkilliAsistan.Core.Enums;

/// <summary>
/// Bir ders oturumuna ait yoklama durumları.
/// </summary>
public enum AttendanceStatus : short
{
    Attended = 1,
    Absent = 2,
    CancelledOrExempt = 3
}
