using AkilliAsistan.Services.DTOs;

namespace AkilliAsistan.Services.Interfaces;

public interface IAttendanceService
{
    Task<IReadOnlyList<AttendanceRecordDto>> GetHistoryAsync(int userId, int? courseId = null, CancellationToken cancellationToken = default);
    Task<AttendanceRecordDto> RecordOrUpdateAsync(int userId, RecordAttendanceRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int userId, int recordId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PendingAttendanceItemDto>> GetPendingAttendancesAsync(int userId, DateTime localNow, int lookbackDays = 7, CancellationToken cancellationToken = default);
}
