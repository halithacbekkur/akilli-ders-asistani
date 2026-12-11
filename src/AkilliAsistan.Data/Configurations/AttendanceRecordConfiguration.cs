using AkilliAsistan.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AkilliAsistan.Data.Configurations;

public class AttendanceRecordConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> builder)
    {
        builder.ToTable("attendance_records", t =>
            t.HasCheckConstraint("ck_attendance_records_status", "status IN (1, 2, 3)"));

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");

        builder.Property(x => x.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(x => x.CourseId)
            .HasColumnName("course_id")
            .IsRequired();

        builder.Property(x => x.ScheduleSlotId)
            .HasColumnName("schedule_slot_id");

        builder.Property(x => x.SessionDate)
            .HasColumnName("session_date")
            .HasColumnType("date")
            .IsRequired();

        builder.Property(x => x.Status)
            .HasColumnName("status")
            .HasConversion<short>()
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(x => x.Note)
            .HasColumnName("note")
            .HasMaxLength(250);

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz");

        builder.HasOne(x => x.User)
            .WithMany(u => u.AttendanceRecords)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Course)
            .WithMany(c => c.AttendanceRecords)
            .HasForeignKey(x => x.CourseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.ScheduleSlot)
            .WithMany(s => s.AttendanceRecords)
            .HasForeignKey(x => x.ScheduleSlotId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(x => new { x.ScheduleSlotId, x.SessionDate })
            .IsUnique()
            .HasFilter("schedule_slot_id IS NOT NULL")
            .HasDatabaseName("ux_attendance_slot_date");

        builder.HasIndex(x => new { x.UserId, x.CourseId, x.SessionDate })
            .HasDatabaseName("ix_attendance_user_course_date");
    }
}
