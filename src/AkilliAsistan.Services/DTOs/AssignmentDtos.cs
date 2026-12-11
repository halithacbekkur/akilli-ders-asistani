namespace AkilliAsistan.Services.DTOs;

public sealed record CreateAssignmentRequest(
    int? CourseId,
    string Title,
    string? Description,
    DateTime DueDate);

public sealed record UpdateAssignmentRequest(
    int Id,
    int? CourseId,
    string Title,
    string? Description,
    DateTime DueDate,
    bool IsCompleted);

public sealed record AssignmentDto(
    int Id,
    int? CourseId,
    string? CourseName,
    string Title,
    string? Description,
    DateTime DueDate,
    bool IsCompleted);
