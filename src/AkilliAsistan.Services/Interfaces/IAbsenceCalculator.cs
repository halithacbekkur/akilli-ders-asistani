using AkilliAsistan.Core.Entities;
using AkilliAsistan.Services.DTOs;

namespace AkilliAsistan.Services.Interfaces;

public interface IAbsenceCalculator
{
    CourseAbsenceStats Calculate(Course course, IEnumerable<AttendanceRecord> records);
}
