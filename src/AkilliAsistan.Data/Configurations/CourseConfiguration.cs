using AkilliAsistan.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AkilliAsistan.Data.Configurations;

public class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> builder)
    {
        builder.ToTable("courses", t =>
        {
            t.HasCheckConstraint("ck_courses_max_absence_percent", "max_absence_percent >= 0 AND max_absence_percent <= 100");
            t.HasCheckConstraint("ck_courses_total_sessions", "total_sessions > 0");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");

        builder.Property(x => x.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(x => x.Code)
            .HasColumnName("code")
            .HasMaxLength(30);

        builder.Property(x => x.Instructor)
            .HasColumnName("instructor")
            .HasMaxLength(100);

        builder.Property(x => x.MaxAbsencePercent)
            .HasColumnName("max_absence_percent")
            .HasColumnType("smallint")
            .HasDefaultValue((short)30)
            .IsRequired();

        builder.Property(x => x.TotalSessions)
            .HasColumnName("total_sessions")
            .HasColumnType("smallint")
            .HasDefaultValue((short)14)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz");

        builder.HasOne(x => x.User)
            .WithMany(u => u.Courses)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.UserId)
            .HasDatabaseName("ix_courses_user_id");
    }
}
