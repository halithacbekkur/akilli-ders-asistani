using AkilliAsistan.Services.DTOs;

namespace AkilliAsistan.Services.Interfaces;

public interface ICourseService
{
    Task<IReadOnlyList<CourseSummaryDto>> GetAllForUserAsync(int userId, CancellationToken cancellationToken = default);
    Task<CourseSummaryDto> GetByIdAsync(int userId, int courseId, CancellationToken cancellationToken = default);
    Task<CourseSummaryDto> CreateAsync(int userId, CreateCourseRequest request, CancellationToken cancellationToken = default);
    Task<CourseSummaryDto> UpdateAsync(int userId, UpdateCourseRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int userId, int courseId, CancellationToken cancellationToken = default);
}
