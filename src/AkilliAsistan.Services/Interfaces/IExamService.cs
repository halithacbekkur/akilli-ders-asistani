using AkilliAsistan.Services.DTOs;

namespace AkilliAsistan.Services.Interfaces;

public interface IExamService
{
    Task<IReadOnlyList<ExamDto>> GetAllForUserAsync(int userId, CancellationToken cancellationToken = default);
    Task<ExamDto> CreateAsync(int userId, CreateExamRequest request, CancellationToken cancellationToken = default);
    Task<ExamDto> UpdateAsync(int userId, UpdateExamRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int userId, int examId, CancellationToken cancellationToken = default);
}
