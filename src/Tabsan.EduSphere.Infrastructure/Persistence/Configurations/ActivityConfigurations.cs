using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Lms;

namespace Tabsan.EduSphere.Infrastructure.Persistence.Configurations;

// Course activities: wikis (pages and their revisions), glossaries, databases (fields and entries) and lessons (pages and attempts).

internal sealed class CourseActivityConfiguration : IEntityTypeConfiguration<CourseActivity>
{
    public void Configure(EntityTypeBuilder<CourseActivity> b)
    {
        b.ToTable("course_activities");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Kind).HasConversion<byte>();
        b.Property(x => x.Title).IsRequired().HasMaxLength(CourseActivity.MaxTitleLength);
        b.Property(x => x.Description).HasMaxLength(CourseActivity.MaxDescriptionLength);
        b.HasIndex(x => x.OfferingId).HasDatabaseName("IX_course_activities_offering");
        b.HasOne<CourseOffering>().WithMany().HasForeignKey(x => x.OfferingId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class WikiPageConfiguration : IEntityTypeConfiguration<WikiPage>
{
    public void Configure(EntityTypeBuilder<WikiPage> b)
    {
        b.ToTable("wiki_pages");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Title).IsRequired().HasMaxLength(WikiPage.MaxTitleLength);
        b.Property(x => x.Body).IsRequired();
        b.Property(x => x.Version).IsConcurrencyToken();
        b.HasIndex(x => new { x.ActivityId, x.Title }).IsUnique().HasDatabaseName("IX_wiki_pages_activity_title");
        b.HasOne<CourseActivity>().WithMany().HasForeignKey(x => x.ActivityId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class WikiRevisionConfiguration : IEntityTypeConfiguration<WikiRevision>
{
    public void Configure(EntityTypeBuilder<WikiRevision> b)
    {
        b.ToTable("wiki_revisions");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Body).IsRequired();
        b.HasIndex(x => new { x.PageId, x.Version }).HasDatabaseName("IX_wiki_revisions_page_version");
        b.HasOne<WikiPage>().WithMany().HasForeignKey(x => x.PageId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class GlossaryEntryConfiguration : IEntityTypeConfiguration<GlossaryEntry>
{
    public void Configure(EntityTypeBuilder<GlossaryEntry> b)
    {
        b.ToTable("glossary_entries");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Term).IsRequired().HasMaxLength(GlossaryEntry.MaxTermLength);
        b.Property(x => x.Definition).IsRequired().HasMaxLength(GlossaryEntry.MaxDefinitionLength);
        b.Property(x => x.Aliases).HasMaxLength(GlossaryEntry.MaxAliasesLength);
        b.HasIndex(x => new { x.ActivityId, x.Term }).HasDatabaseName("IX_glossary_entries_activity_term");
        b.HasOne<CourseActivity>().WithMany().HasForeignKey(x => x.ActivityId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class DatabaseFieldConfiguration : IEntityTypeConfiguration<DatabaseField>
{
    public void Configure(EntityTypeBuilder<DatabaseField> b)
    {
        b.ToTable("database_fields");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).IsRequired().HasMaxLength(DatabaseField.MaxNameLength);
        b.Property(x => x.FieldType).HasConversion<byte>();
        b.Property(x => x.Options).HasMaxLength(DatabaseField.MaxOptionsLength);
        b.HasIndex(x => new { x.ActivityId, x.Position }).HasDatabaseName("IX_database_fields_activity_position");
        b.HasOne<CourseActivity>().WithMany().HasForeignKey(x => x.ActivityId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class DatabaseRecordConfiguration : IEntityTypeConfiguration<DatabaseRecord>
{
    public void Configure(EntityTypeBuilder<DatabaseRecord> b)
    {
        b.ToTable("database_records");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.ValuesJson).IsRequired();
        b.HasIndex(x => new { x.ActivityId, x.CreatedAt }).HasDatabaseName("IX_database_records_activity_created");
        b.HasOne<CourseActivity>().WithMany().HasForeignKey(x => x.ActivityId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class LessonPageConfiguration : IEntityTypeConfiguration<LessonPage>
{
    public void Configure(EntityTypeBuilder<LessonPage> b)
    {
        b.ToTable("lesson_pages");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Title).IsRequired().HasMaxLength(LessonPage.MaxTitleLength);
        b.Property(x => x.Body).IsRequired();
        b.Property(x => x.Question).HasMaxLength(1000);
        b.Property(x => x.ChoicesJson).IsRequired();
        b.HasIndex(x => new { x.ActivityId, x.Position }).HasDatabaseName("IX_lesson_pages_activity_position");
        b.HasOne<CourseActivity>().WithMany().HasForeignKey(x => x.ActivityId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class LessonAttemptConfiguration : IEntityTypeConfiguration<LessonAttempt>
{
    public void Configure(EntityTypeBuilder<LessonAttempt> b)
    {
        b.ToTable("lesson_attempts");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Ignore(x => x.ScorePercent);
        b.HasIndex(x => new { x.ActivityId, x.StudentProfileId }).HasDatabaseName("IX_lesson_attempts_activity_student");
        b.HasOne<CourseActivity>().WithMany().HasForeignKey(x => x.ActivityId).OnDelete(DeleteBehavior.Cascade);
    }
}
