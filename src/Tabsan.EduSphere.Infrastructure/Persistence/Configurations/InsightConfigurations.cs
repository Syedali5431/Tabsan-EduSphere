using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Insights;

namespace Tabsan.EduSphere.Infrastructure.Persistence.Configurations;

// Students at risk (kept checks) and saved custom reports.

internal sealed class StudentRiskFlagConfiguration : IEntityTypeConfiguration<StudentRiskFlag>
{
    public void Configure(EntityTypeBuilder<StudentRiskFlag> b)
    {
        b.ToTable("student_risk_flags");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Level).HasConversion<int>();
        b.Property(x => x.NotifiedLevel).HasConversion<int>();
        b.Property(x => x.AcknowledgedLevel).HasConversion<int?>();
        b.Property(x => x.ReasonsJson).IsRequired().HasMaxLength(StudentRiskFlag.MaxReasonsLength);
        b.Property(x => x.AcknowledgedNote).HasMaxLength(StudentRiskFlag.MaxNoteLength);
        b.HasIndex(x => new { x.OfferingId, x.StudentProfileId }).IsUnique().HasDatabaseName("IX_student_risk_flags_offering_student");
        b.HasIndex(x => new { x.StudentProfileId, x.Level }).HasDatabaseName("IX_student_risk_flags_student_level");
        b.HasOne<CourseOffering>().WithMany().HasForeignKey(x => x.OfferingId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<StudentProfile>().WithMany().HasForeignKey(x => x.StudentProfileId).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class CustomReportConfiguration : IEntityTypeConfiguration<CustomReport>
{
    public void Configure(EntityTypeBuilder<CustomReport> b)
    {
        b.ToTable("custom_reports");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).IsRequired().HasMaxLength(CustomReport.MaxNameLength);
        b.Property(x => x.Description).HasMaxLength(CustomReport.MaxDescriptionLength);
        b.Property(x => x.Source).IsRequired().HasMaxLength(40);
        b.Property(x => x.ColumnsJson).IsRequired().HasMaxLength(2000);
        b.Property(x => x.FiltersJson).IsRequired().HasMaxLength(4000);
        b.Property(x => x.SortColumn).HasMaxLength(60);
        b.Property(x => x.GroupByColumn).HasMaxLength(60);
        b.Property(x => x.Aggregate).IsRequired().HasMaxLength(10);
        b.Property(x => x.SharedWithRoles).IsRequired().HasMaxLength(100);
        b.Property(x => x.Schedule).HasConversion<int>();
        b.Ignore(x => x.SharedRoles);
        b.HasIndex(x => x.OwnerUserId).HasDatabaseName("IX_custom_reports_owner");
        b.HasIndex(x => x.NextSendAt).HasDatabaseName("IX_custom_reports_next_send");
    }
}
