using AkilliAsistan.Core.Enums;
using AkilliAsistan.Services.DTOs;

namespace AkilliAsistan.Services.Interfaces;

public interface IScheduleService
{
    Task<IReadOnlyList<ScheduleSlotDto>> GetWeeklyScheduleAsync(int userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ScheduleSlotDto>> GetSlotsForDayAsync(int userId, IsoDayOfWeek dayOfWeek, CancellationToken cancellationToken = default);
    Task<ScheduleSlotDto> CreateAsync(int userId, CreateScheduleSlotRequest request, CancellationToken cancellationToken = default);
    Task<ScheduleSlotDto> UpdateAsync(int userId, UpdateScheduleSlotRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int userId, int slotId, CancellationToken cancellationToken = default);
}
