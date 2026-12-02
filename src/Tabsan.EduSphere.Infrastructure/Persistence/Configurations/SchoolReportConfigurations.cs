using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tabsan.EduSphere.Domain.SchoolReports;

namespace Tabsan.EduSphere.Infrastructure.Persistence.Configurations;

// Plan M20.1: school reports. Deleting a round takes what was written with it (published rounds cannot be deleted).

internal sealed class ReportRoundConfiguration : IEntityTypeConfiguration<ReportRound>
{
    public void Configure(EntityTypeBuilder<ReportRound> b)
    {
        b.ToTable("report_rounds");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).IsRequired().HasMaxLength(ReportRound.MaxNameLength);
        b.Property(x => x.Message).HasMaxLength(ReportRound.MaxMessageLength);
        b.Property(x => x.ResultTypes).HasMaxLength(ReportRound.MaxResultTypesLength);
        b.Property(x => x.Status).HasConversion<byte>();
        b.Ignore(x => x.Types);
        b.HasIndex(x => new { x.TenantId, x.PeriodTo }).HasDatabaseName("IX_report_rounds_tenant_period");
    }
}

internal sealed class ReportCourseConfiguration : IEntityTypeConfiguration<ReportCourse>
{
    public void Configure(EntityTypeBuilder<ReportCourse> b)
    {
        b.ToTable("report_courses");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Status).HasConversion<byte>();
        b.Property(x => x.Note).HasMaxLength(ReportCourse.MaxNoteLength);
        b.Ignore(x => x.TeacherWrites);
        b.HasIndex(x => new { x.RoundId, x.CourseOfferingId }).IsUnique().HasDatabaseName("IX_report_courses_round_course");
        b.HasOne<ReportRound>().WithMany().HasForeignKey(x => x.RoundId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class SubjectReportConfiguration : IEntityTypeConfiguration<SubjectReport>
{
    public void Configure(EntityTypeBuilder<SubjectReport> b)
    {
        b.ToTable("subject_reports");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Comment).HasMaxLength(SubjectReport.MaxCommentLength);
        b.Property(x => x.Effort).HasConversion<byte?>();
        b.Property(x => x.Behaviour).HasConversion<byte?>();
        b.HasIndex(x => new { x.RoundId, x.CourseOfferingId, x.StudentProfileId }).IsUnique().HasDatabaseName("IX_subject_reports_round_course_student");
        b.HasIndex(x => x.StudentProfileId).HasDatabaseName("IX_subject_reports_student");
        b.HasOne<ReportRound>().WithMany().HasForeignKey(x => x.RoundId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class StudentReportConfiguration : IEntityTypeConfiguration<StudentReport>
{
    public void Configure(EntityTypeBuilder<StudentReport> b)
    {
        b.ToTable("student_reports");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.GeneralComment).HasMaxLength(StudentReport.MaxCommentLength);
        b.Property(x => x.HeldReason).HasMaxLength(StudentReport.MaxReasonLength);
        b.Ignore(x => x.IsWithFamily);
        b.HasIndex(x => new { x.RoundId, x.StudentProfileId }).IsUnique().HasDatabaseName("IX_student_reports_round_student");
        b.HasIndex(x => new { x.StudentProfileId, x.PublishedAt }).HasDatabaseName("IX_student_reports_student_published");
        b.HasOne<ReportRound>().WithMany().HasForeignKey(x => x.RoundId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ReportClassTeacherConfiguration : IEntityTypeConfiguration<ReportClassTeacher>
{
    public void Configure(EntityTypeBuilder<ReportClassTeacher> b)
    {
        b.ToTable("report_class_teachers");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => new { x.RoundId, x.DepartmentId, x.Level }).IsUnique().HasDatabaseName("IX_report_class_teachers_class");
        b.HasOne<ReportRound>().WithMany().HasForeignKey(x => x.RoundId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ReportPhraseConfiguration : IEntityTypeConfiguration<ReportPhrase>
{
    public void Configure(EntityTypeBuilder<ReportPhrase> b)
    {
        b.ToTable("report_phrases");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Text).IsRequired().HasMaxLength(ReportPhrase.MaxTextLength);
        b.HasIndex(x => x.OwnerUserId).HasDatabaseName("IX_report_phrases_owner");
    }
}
