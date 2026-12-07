using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tabsan.EduSphere.Domain.LiveClasses;
using Tabsan.EduSphere.Domain.Teams;

namespace Tabsan.EduSphere.Infrastructure.Persistence.Configurations;

// Microsoft Teams link — settings, account matches, channel links, meeting imports and saved messages. Keys are not store-generated.

internal sealed class TeamsSettingConfiguration : IEntityTypeConfiguration<TeamsSetting>
{
    public void Configure(EntityTypeBuilder<TeamsSetting> b)
    {
        b.ToTable("teams_settings");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.DirectoryTenantId).HasMaxLength(200);
        b.Property(x => x.ClientId).HasMaxLength(200);
        b.Property(x => x.SecretEncrypted).HasMaxLength(2000);
        b.Ignore(x => x.IsComplete);
        b.HasIndex(x => x.TenantId).IsUnique().HasDatabaseName("IX_teams_settings_tenant");
    }
}

internal sealed class TeamsAccountLinkConfiguration : IEntityTypeConfiguration<TeamsAccountLink>
{
    public void Configure(EntityTypeBuilder<TeamsAccountLink> b)
    {
        b.ToTable("teams_account_links");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.MicrosoftUserId).HasMaxLength(100);
        b.Property(x => x.MicrosoftEmail).HasMaxLength(256);
        b.Property(x => x.DisplayName).HasMaxLength(200);
        b.HasIndex(x => x.UserId).HasDatabaseName("IX_teams_account_links_user");
        b.HasIndex(x => new { x.TenantId, x.MicrosoftUserId }).HasDatabaseName("IX_teams_account_links_ms_user");
        b.HasIndex(x => new { x.TenantId, x.MicrosoftEmail }).HasDatabaseName("IX_teams_account_links_ms_email");
        b.HasOne<Domain.Identity.User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class TeamsChannelLinkConfiguration : IEntityTypeConfiguration<TeamsChannelLink>
{
    public void Configure(EntityTypeBuilder<TeamsChannelLink> b)
    {
        b.ToTable("teams_channel_links");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.TeamId).IsRequired().HasMaxLength(100);
        b.Property(x => x.ChannelId).IsRequired().HasMaxLength(200);
        b.Property(x => x.ChannelName).HasMaxLength(200);
        b.Property(x => x.LastError).HasMaxLength(500);
        b.HasIndex(x => new { x.CourseOfferingId, x.ChannelId }).IsUnique().HasDatabaseName("IX_teams_channel_links_offering_channel");
        b.HasOne<Domain.Academic.CourseOffering>().WithMany().HasForeignKey(x => x.CourseOfferingId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class TeamsMeetingImportConfiguration : IEntityTypeConfiguration<TeamsMeetingImport>
{
    public void Configure(EntityTypeBuilder<TeamsMeetingImport> b)
    {
        b.ToTable("teams_meeting_imports");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Source).IsRequired().HasMaxLength(20);
        b.Property(x => x.OrganizerId).HasMaxLength(256);
        b.Property(x => x.MeetingId).HasMaxLength(500);
        b.Property(x => x.ChatThreadId).HasMaxLength(200);
        b.Property(x => x.LastError).HasMaxLength(500);
        b.HasIndex(x => x.LiveSessionId).IsUnique().HasDatabaseName("IX_teams_meeting_imports_session");
        b.HasOne<LiveSession>().WithMany().HasForeignKey(x => x.LiveSessionId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class TeamsChatMessageConfiguration : IEntityTypeConfiguration<TeamsChatMessage>
{
    public void Configure(EntityTypeBuilder<TeamsChatMessage> b)
    {
        b.ToTable("teams_chat_messages");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.ThreadId).IsRequired().HasMaxLength(200);
        b.Property(x => x.ExternalMessageId).IsRequired().HasMaxLength(100);
        b.Property(x => x.ReplyToId).HasMaxLength(100);
        b.Property(x => x.SenderMicrosoftId).HasMaxLength(100);
        b.Property(x => x.SenderName).IsRequired().HasMaxLength(200);
        b.Property(x => x.Body).IsRequired().HasMaxLength(TeamsChatMessage.MaxBody);
        b.Property(x => x.AttachmentsJson).HasMaxLength(4000);
        b.HasIndex(x => new { x.ThreadId, x.ExternalMessageId }).IsUnique().HasDatabaseName("IX_teams_chat_messages_thread_message");
        b.HasIndex(x => new { x.CourseOfferingId, x.SentAt }).HasDatabaseName("IX_teams_chat_messages_offering_sent");
        b.HasIndex(x => new { x.CourseOfferingId, x.ReplyToId }).HasDatabaseName("IX_teams_chat_messages_offering_reply");
        b.HasIndex(x => x.LiveSessionId).HasDatabaseName("IX_teams_chat_messages_session");
        b.HasOne<Domain.Academic.CourseOffering>().WithMany().HasForeignKey(x => x.CourseOfferingId).OnDelete(DeleteBehavior.Cascade);
        // No keys to the class or channel link: saved messages stay when a class or channel link is removed.
        b.HasIndex(x => x.ChannelLinkId).HasDatabaseName("IX_teams_chat_messages_channel");
    }
}
