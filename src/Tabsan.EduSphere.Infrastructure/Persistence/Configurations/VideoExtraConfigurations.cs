using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tabsan.EduSphere.Domain.Lms;

namespace Tabsan.EduSphere.Infrastructure.Persistence.Configurations;

// Videos' captions and questions.

internal sealed class VideoCaptionConfiguration : IEntityTypeConfiguration<VideoCaption>
{
    public void Configure(EntityTypeBuilder<VideoCaption> b)
    {
        b.ToTable("video_captions");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Language).IsRequired().HasMaxLength(12);
        b.Property(x => x.Label).IsRequired().HasMaxLength(60);
        b.Property(x => x.Vtt).IsRequired();
        b.HasIndex(x => x.VideoId).HasDatabaseName("IX_video_captions_video");
        b.HasOne<ContentVideo>().WithMany().HasForeignKey(x => x.VideoId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class VideoQuestionConfiguration : IEntityTypeConfiguration<VideoQuestion>
{
    public void Configure(EntityTypeBuilder<VideoQuestion> b)
    {
        b.ToTable("video_questions");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Question).IsRequired().HasMaxLength(VideoQuestion.MaxQuestionLength);
        b.Property(x => x.ChoicesJson).IsRequired();
        b.Property(x => x.Explanation).HasMaxLength(VideoQuestion.MaxExplanationLength);
        b.HasIndex(x => new { x.VideoId, x.AtSeconds }).HasDatabaseName("IX_video_questions_video_time");
        b.HasOne<ContentVideo>().WithMany().HasForeignKey(x => x.VideoId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class VideoQuestionAnswerConfiguration : IEntityTypeConfiguration<VideoQuestionAnswer>
{
    public void Configure(EntityTypeBuilder<VideoQuestionAnswer> b)
    {
        b.ToTable("video_question_answers");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => new { x.QuestionId, x.StudentProfileId }).IsUnique().HasDatabaseName("IX_video_question_answers_question_student");
        b.HasOne<VideoQuestion>().WithMany().HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Cascade);
    }
}
