using AkilliAsistan.Core.Entities;
using AkilliAsistan.Core.Exceptions;
using AkilliAsistan.Data.Context;
using AkilliAsistan.Services.DTOs;
using AkilliAsistan.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AkilliAsistan.Services.Implementations;

public sealed class CourseService : ICourseService
{
    private readonly AppDbContext _db;
    private readonly IAbsenceCalculator _absenceCalculator;

    public CourseService(AppDbContext db, IAbsenceCalculator absenceCalculator)
    {
        _db = db;
        _absenceCalculator = absenceCalculator;
    }

    public async Task<IReadOnlyList<CourseSummaryDto>> GetAllForUserAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        var courses = await _db.Courses
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .Include(c => c.AttendanceRecords)
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

        return courses
            .Select(c => MapSummary(c, _absenceCalculator.Calculate(c, c.AttendanceRecords)))
            .ToList();
    }

    public async Task<CourseSummaryDto> GetByIdAsync(
        int userId,
        int courseId,
        CancellationToken cancellationToken = default)
    {
        var course = await _db.Courses
            .AsNoTracking()
            .Where(c => c.UserId == userId && c.Id == courseId)
            .Include(c => c.AttendanceRecords)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Ders bulunamadı.");

        return MapSummary(course, _absenceCalculator.Calculate(course, course.AttendanceRecords));
    }

    public async Task<CourseSummaryDto> CreateAsync(
        int userId,
        CreateCourseRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateCourseInput(request.Name, request.Code, request.Instructor, request.MaxAbsencePercent, request.TotalSessions);

        var course = new Course
        {
            UserId = userId,
            Name = request.Name.Trim(),
            Code = NormalizeOptional(request.Code),
            Instructor = NormalizeOptional(request.Instructor),
            MaxAbsencePercent = request.MaxAbsencePercent,
            TotalSessions = request.TotalSessions
        };

        _db.Courses.Add(course);
        await _db.SaveChangesAsync(cancellationToken);

        return MapSummary(course, _absenceCalculator.Calculate(course, Array.Empty<AttendanceRecord>()));
    }

    public async Task<CourseSummaryDto> UpdateAsync(
        int userId,
        UpdateCourseRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateCourseInput(request.Name, request.Code, request.Instructor, request.MaxAbsencePercent, request.TotalSessions);

        var course = await _db.Courses
            .Include(c => c.AttendanceRecords)
            .FirstOrDefaultAsync(c => c.Id == request.Id && c.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Güncellenecek ders bulunamadı.");

        course.Name = request.Name.Trim();
        course.Code = NormalizeOptional(request.Code);
        course.Instructor = NormalizeOptional(request.Instructor);
        course.MaxAbsencePercent = request.MaxAbsencePercent;
        course.TotalSessions = request.TotalSessions;

        await _db.SaveChangesAsync(cancellationToken);

        return MapSummary(course, _absenceCalculator.Calculate(course, course.AttendanceRecords));
    }

    public async Task DeleteAsync(int userId, int courseId, CancellationToken cancellationToken = default)
    {
        var course = await _db.Courses
            .FirstOrDefaultAsync(c => c.Id == courseId && c.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Silinecek ders bulunamadı.");

        _db.Courses.Remove(course);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static void ValidateCourseInput(string name, string? code, string? instructor, short maxAbsencePercent, short totalSessions)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(name))
        {
            errors.Add("Ders adı boş bırakılamaz.");
        }
        else if (name.Trim().Length > 120)
        {
            errors.Add("Ders adı en fazla 120 karakter olabilir.");
        }

        if (!string.IsNullOrWhiteSpace(code) && code.Trim().Length > 30)
        {
            errors.Add("Ders kodu en fazla 30 karakter olabilir.");
        }

        if (!string.IsNullOrWhiteSpace(instructor) && instructor.Trim().Length > 100)
        {
            errors.Add("Öğretim üyesi adı en fazla 100 karakter olabilir.");
        }

        if (maxAbsencePercent < 0 || maxAbsencePercent > 100)
        {
            errors.Add("Devamsızlık sınırı 0 ile 100 arasında olmalıdır.");
        }

        if (totalSessions <= 0 || totalSessions > 300)
        {
            errors.Add("Toplam ders sayısı 1 ile 300 arasında olmalıdır.");
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }
    }

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static CourseSummaryDto MapSummary(Course c, CourseAbsenceStats stats)
        => new(c.Id, c.Name, c.Code, c.Instructor, c.MaxAbsencePercent, c.TotalSessions, stats);
}
