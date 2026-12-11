namespace AkilliAsistan.Services.DTOs;

public sealed record CreateExamRequest(
    int? CourseId,
    string Title,
    DateTime ExamDate,
    string? Location,
    string? Notes);

public sealed record UpdateExamRequest(
    int Id,
    int? CourseId,
    string Title,
    DateTime ExamDate,
    string? Location,
    string? Notes);

public sealed record ExamDto(
    int Id,
    int? CourseId,
    string? CourseName,
    string Title,
    DateTime ExamDate,
    string? Location,
    string? Notes);
