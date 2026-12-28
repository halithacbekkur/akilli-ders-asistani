using AkilliAsistan.Core.Entities;
using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Data.Context;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AkilliAsistan.Services.Implementations;

public sealed class AssignmentService : IAssignmentService
{
    private readonly AppDbContext _db;

    public AssignmentService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<AssignmentDto>> GetAllForUserAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        var items = await _db.Assignments
            .AsNoTracking()
            .Include(a => a.Course)
            .Where(a => a.UserId == userId)
            .OrderBy(a => a.IsCompleted)
            .ThenBy(a => a.DueDate)
            .ToListAsync(cancellationToken);

        return items.Select(MapDto).ToList();
    }

    public async Task<AssignmentDto> CreateAsync(
        int userId,
        CreateAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateAssignmentInput(request.Title, request.Description);

        Course? course = null;
        if (request.CourseId.HasValue)
        {
            course = await _db.Courses
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == request.CourseId.Value && c.UserId == userId, cancellationToken)
                ?? throw new NotFoundException("Seçilen ders bulunamadı.");
        }

        var assignment = new Assignment
        {
            UserId = userId,
            CourseId = course?.Id,
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            DueDate = DayOfWeekMapper.EnsureUtc(request.DueDate),
            IsCompleted = false
        };

        _db.Assignments.Add(assignment);
        await _db.SaveChangesAsync(cancellationToken);

        return new AssignmentDto(
            assignment.Id,
            assignment.CourseId,
            course?.Name,
            assignment.Title,
            assignment.Description,
            assignment.DueDate.ToLocalTime(),
            assignment.IsCompleted);
    }

    public async Task<AssignmentDto> UpdateAsync(
        int userId,
        UpdateAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateAssignmentInput(request.Title, request.Description);

        var assignment = await _db.Assignments
            .FirstOrDefaultAsync(a => a.Id == request.Id && a.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Güncellenecek ödev/görev bulunamadı.");

        string? courseName = null;
        if (request.CourseId.HasValue)
        {
            var course = await _db.Courses
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == request.CourseId.Value && c.UserId == userId, cancellationToken)
                ?? throw new NotFoundException("Seçilen ders bulunamadı.");
            courseName = course.Name;
        }

        assignment.CourseId = request.CourseId;
        assignment.Title = request.Title.Trim();
        assignment.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        assignment.DueDate = DayOfWeekMapper.EnsureUtc(request.DueDate);
        assignment.IsCompleted = request.IsCompleted;

        await _db.SaveChangesAsync(cancellationToken);
        return new AssignmentDto(
            assignment.Id,
            assignment.CourseId,
            courseName,
            assignment.Title,
            assignment.Description,
            assignment.DueDate.ToLocalTime(),
            assignment.IsCompleted);
    }

    public async Task<AssignmentDto> ToggleCompleteAsync(
        int userId,
        int assignmentId,
        CancellationToken cancellationToken = default)
    {
        var assignment = await _db.Assignments
            .Include(a => a.Course)
            .FirstOrDefaultAsync(a => a.Id == assignmentId && a.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Ödev/görev bulunamadı.");

        assignment.IsCompleted = !assignment.IsCompleted;
        await _db.SaveChangesAsync(cancellationToken);
        return MapDto(assignment);
    }

    public async Task DeleteAsync(int userId, int assignmentId, CancellationToken cancellationToken = default)
    {
        var assignment = await _db.Assignments
            .FirstOrDefaultAsync(a => a.Id == assignmentId && a.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Silinecek ödev/görev bulunamadı.");

        _db.Assignments.Remove(assignment);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static void ValidateAssignmentInput(string title, string? description)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(title))
        {
            errors.Add("Ödev/görev başlığı boş bırakılamaz.");
        }
        else if (title.Trim().Length > 150)
        {
            errors.Add("Ödev/görev başlığı en fazla 150 karakter olabilir.");
        }

        if (!string.IsNullOrWhiteSpace(description) && description.Trim().Length > 500)
        {
            errors.Add("Ödev açıklaması en fazla 500 karakter olabilir.");
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }
    }

    internal static AssignmentDto MapDto(Assignment a)
        => new(a.Id, a.CourseId, a.Course?.Name, a.Title, a.Description, a.DueDate.ToLocalTime(), a.IsCompleted);
}
