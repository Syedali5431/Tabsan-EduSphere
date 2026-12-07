using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tabsan.EduSphere.Domain.Identity;
using Tabsan.EduSphere.Domain.Messaging;

namespace Tabsan.EduSphere.Infrastructure.Persistence.Configurations;

// Messaging: conversations, the people in them and their messages.

internal sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> b)
    {
        b.ToTable("conversations");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Subject).IsRequired().HasMaxLength(Conversation.MaxSubjectLength);
        b.HasMany(x => x.Participants).WithOne().HasForeignKey(p => p.ConversationId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.LastMessageAt).HasDatabaseName("IX_conversations_last_message");
    }
}

internal sealed class ConversationParticipantConfiguration : IEntityTypeConfiguration<ConversationParticipant>
{
    public void Configure(EntityTypeBuilder<ConversationParticipant> b)
    {
        b.ToTable("conversation_participants");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => new { x.ConversationId, x.UserId }).IsUnique().HasDatabaseName("IX_conversation_participants_conversation_user");
        b.HasIndex(x => new { x.UserId, x.ArchivedAt }).HasDatabaseName("IX_conversation_participants_user");
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ConversationMessageConfiguration : IEntityTypeConfiguration<ConversationMessage>
{
    public void Configure(EntityTypeBuilder<ConversationMessage> b)
    {
        b.ToTable("conversation_messages");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Body).IsRequired().HasMaxLength(ConversationMessage.MaxBodyLength);
        b.HasOne<Conversation>().WithMany().HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.SenderUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ConversationId, x.CreatedAt }).HasDatabaseName("IX_conversation_messages_conversation_time");
    }
}

// Message safeguarding: reports and flags, paused messaging, each school's settings.

internal sealed class MessageReportConfiguration : IEntityTypeConfiguration<MessageReport>
{
    public void Configure(EntityTypeBuilder<MessageReport> b)
    {
        b.ToTable("message_reports");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Reason).HasConversion<byte>();
        b.Property(x => x.Status).HasConversion<byte>();
        b.Property(x => x.Outcome).HasConversion<byte>();
        b.Property(x => x.Note).HasMaxLength(MessageReport.MaxNoteLength);
        b.Property(x => x.ReviewNote).HasMaxLength(MessageReport.MaxNoteLength);
        b.Property(x => x.MatchedWords).HasMaxLength(MessageReport.MaxWordsLength);
        b.HasIndex(x => new { x.TenantId, x.Status, x.CreatedAt }).HasDatabaseName("IX_message_reports_tenant_status_created");
        b.HasIndex(x => x.MessageId).HasDatabaseName("IX_message_reports_message");
        b.HasIndex(x => x.SenderUserId).HasDatabaseName("IX_message_reports_sender");
        b.HasOne<ConversationMessage>().WithMany().HasForeignKey(x => x.MessageId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class MessagingPauseConfiguration : IEntityTypeConfiguration<MessagingPause>
{
    public void Configure(EntityTypeBuilder<MessagingPause> b)
    {
        b.ToTable("messaging_pauses");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => new { x.UserId, x.Until }).HasDatabaseName("IX_messaging_pauses_user_until");
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class MessagingSettingsConfiguration : IEntityTypeConfiguration<MessagingSettings>
{
    public void Configure(EntityTypeBuilder<MessagingSettings> b)
    {
        b.ToTable("messaging_settings");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.WatchWords).IsRequired().HasMaxLength(MessagingSettings.MaxWatchWordsLength);
        b.HasIndex(x => x.TenantId).IsUnique().HasDatabaseName("IX_messaging_settings_tenant");
    }
}
