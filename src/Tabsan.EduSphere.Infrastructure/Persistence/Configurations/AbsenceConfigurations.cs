using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tabsan.EduSphere.Domain.Attendance;

namespace Tabsan.EduSphere.Infrastructure.Persistence.Configurations;

// Absence alerts: one notice per student and day, with the family's explanation and the school's decision.

internal sealed class AbsenceNoticeConfiguration : IEntityTypeConfiguration<AbsenceNotice>
{
    public void Configure(EntityTypeBuilder<AbsenceNotice> b)
    {
        b.ToTable("absence_notices");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Courses).IsRequired().HasMaxLength(AbsenceNotice.MaxCoursesLength);
        b.Property(x => x.Status).HasConversion<int>();
        b.Property(x => x.Reason).HasConversion<int?>();
        b.Property(x => x.Note).HasMaxLength(AbsenceNotice.MaxNoteLength);
        b.Property(x => x.ReviewNote).HasMaxLength(AbsenceNotice.MaxNoteLength);
        b.HasIndex(x => new { x.StudentProfileId, x.Date }).IsUnique().HasDatabaseName("IX_absence_notices_student_date");
        b.HasIndex(x => new { x.Date, x.Status }).HasDatabaseName("IX_absence_notices_date_status");
    }
}
