using AkilliAsistan.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AkilliAsistan.Data.Configurations;

public class ScheduleSlotConfiguration : IEntityTypeConfiguration<ScheduleSlot>
{
    public void Configure(EntityTypeBuilder<ScheduleSlot> builder)
    {
        builder.ToTable("schedule_slots", t =>
        {
            t.HasCheckConstraint("ck_schedule_slots_day_of_week", "day_of_week >= 1 AND day_of_week <= 7");
            t.HasCheckConstraint("ck_schedule_slots_time_range", "end_time > start_time");
            t.HasCheckConstraint("ck_schedule_slots_reminder", "reminder_minutes_before IS NULL OR reminder_minutes_before >= 0");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");

        builder.Property(x => x.CourseId)
            .HasColumnName("course_id")
            .IsRequired();

        builder.Property(x => x.DayOfWeek)
            .HasColumnName("day_of_week")
            .HasConversion<short>()
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(x => x.StartTime)
            .HasColumnName("start_time")
            .HasColumnType("time")
            .IsRequired();

        builder.Property(x => x.EndTime)
            .HasColumnName("end_time")
            .HasColumnType("time")
            .IsRequired();

        builder.Property(x => x.Classroom)
            .HasColumnName("classroom")
            .HasMaxLength(80);

        builder.Property(x => x.ReminderMinutesBefore)
            .HasColumnName("reminder_minutes_before");

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz");

        builder.HasOne(x => x.Course)
            .WithMany(c => c.ScheduleSlots)
            .HasForeignKey(x => x.CourseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.CourseId, x.DayOfWeek, x.StartTime })
            .HasDatabaseName("ix_schedule_slots_course_day_start");
    }
}
