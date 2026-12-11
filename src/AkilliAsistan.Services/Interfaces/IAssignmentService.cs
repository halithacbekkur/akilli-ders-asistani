using AkilliAsistan.Services.DTOs;

namespace AkilliAsistan.Services.Interfaces;

public interface IAssignmentService
{
    Task<IReadOnlyList<AssignmentDto>> GetAllForUserAsync(int userId, CancellationToken cancellationToken = default);
    Task<AssignmentDto> CreateAsync(int userId, CreateAssignmentRequest request, CancellationToken cancellationToken = default);
    Task<AssignmentDto> UpdateAsync(int userId, UpdateAssignmentRequest request, CancellationToken cancellationToken = default);
    Task<AssignmentDto> ToggleCompleteAsync(int userId, int assignmentId, CancellationToken cancellationToken = default);
    Task DeleteAsync(int userId, int assignmentId, CancellationToken cancellationToken = default);
}
