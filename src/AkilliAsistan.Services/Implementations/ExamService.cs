using AkilliAsistan.Core.Entities;
using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Data.Context;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AkilliAsistan.Services.Implementations;

public sealed class ExamService : IExamService
{
    private readonly AppDbContext _db;

    public ExamService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ExamDto>> GetAllForUserAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        var exams = await _db.Exams
            .AsNoTracking()
            .Include(e => e.Course)
            .Where(e => e.UserId == userId)
            .OrderBy(e => e.ExamDate)
            .ToListAsync(cancellationToken);

        return exams.Select(MapDto).ToList();
    }

    public async Task<ExamDto> CreateAsync(
        int userId,
        CreateExamRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateExamInput(request.Title, request.Location, request.Notes);

        Course? course = null;
        if (request.CourseId.HasValue)
        {
            course = await _db.Courses
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == request.CourseId.Value && c.UserId == userId, cancellationToken)
                ?? throw new NotFoundException("Seçilen ders bulunamadı.");
        }

        var exam = new Exam
        {
            UserId = userId,
            CourseId = course?.Id,
            Title = request.Title.Trim(),
            ExamDate = DayOfWeekMapper.EnsureUtc(request.ExamDate),
            Location = string.IsNullOrWhiteSpace(request.Location) ? null : request.Location.Trim(),
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim()
        };

        _db.Exams.Add(exam);
        await _db.SaveChangesAsync(cancellationToken);

        return new ExamDto(
            exam.Id,
            exam.CourseId,
            course?.Name,
            exam.Title,
            exam.ExamDate.ToLocalTime(),
            exam.Location,
            exam.Notes);
    }

    public async Task<ExamDto> UpdateAsync(
        int userId,
        UpdateExamRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateExamInput(request.Title, request.Location, request.Notes);

        var exam = await _db.Exams
            .FirstOrDefaultAsync(e => e.Id == request.Id && e.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Güncellenecek sınav bulunamadı.");

        string? courseName = null;
        if (request.CourseId.HasValue)
        {
            var course = await _db.Courses
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == request.CourseId.Value && c.UserId == userId, cancellationToken)
                ?? throw new NotFoundException("Seçilen ders bulunamadı.");
            courseName = course.Name;
        }

        exam.CourseId = request.CourseId;
        exam.Title = request.Title.Trim();
        exam.ExamDate = DayOfWeekMapper.EnsureUtc(request.ExamDate);
        exam.Location = string.IsNullOrWhiteSpace(request.Location) ? null : request.Location.Trim();
        exam.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

        await _db.SaveChangesAsync(cancellationToken);
        return new ExamDto(
            exam.Id,
            exam.CourseId,
            courseName,
            exam.Title,
            exam.ExamDate.ToLocalTime(),
            exam.Location,
            exam.Notes);
    }

    public async Task DeleteAsync(int userId, int examId, CancellationToken cancellationToken = default)
    {
        var exam = await _db.Exams
            .FirstOrDefaultAsync(e => e.Id == examId && e.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Silinecek sınav bulunamadı.");

        _db.Exams.Remove(exam);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static void ValidateExamInput(string title, string? location, string? notes)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(title))
        {
            errors.Add("Sınav başlığı boş bırakılamaz.");
        }
        else if (title.Trim().Length > 150)
        {
            errors.Add("Sınav başlığı en fazla 150 karakter olabilir.");
        }

        if (!string.IsNullOrWhiteSpace(location) && location.Trim().Length > 100)
        {
            errors.Add("Sınav yeri en fazla 100 karakter olabilir.");
        }

        if (!string.IsNullOrWhiteSpace(notes) && notes.Trim().Length > 300)
        {
            errors.Add("Sınav notu en fazla 300 karakter olabilir.");
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }
    }

    internal static ExamDto MapDto(Exam e)
        => new(e.Id, e.CourseId, e.Course?.Name, e.Title, e.ExamDate.ToLocalTime(), e.Location, e.Notes);
}
