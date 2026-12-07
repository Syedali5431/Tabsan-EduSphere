using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tabsan.EduSphere.Domain.Facilities;
using Tabsan.EduSphere.Domain.Identity;
using Tabsan.EduSphere.Domain.Lms;
using Tabsan.EduSphere.Domain.Messaging;
using Tabsan.EduSphere.Domain.Sports;

namespace Tabsan.EduSphere.Infrastructure.Persistence.Configurations;

// Plan M19.10–M19.14: booking rooms and equipment, message templates and groups, sports, the notebook, sign-in cards.

internal sealed class BookableResourceConfiguration : IEntityTypeConfiguration<BookableResource>
{
    public void Configure(EntityTypeBuilder<BookableResource> b)
    {
        b.ToTable("bookable_resources");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Kind).HasConversion<byte>();
        b.Property(x => x.Name).IsRequired().HasMaxLength(BookableResource.MaxNameLength);
        b.Property(x => x.Details).HasMaxLength(BookableResource.MaxDetailsLength);
        b.HasIndex(x => x.TenantId).HasDatabaseName("IX_bookable_resources_tenant");
        b.HasIndex(x => x.RoomId).IsUnique().HasFilter("[RoomId] IS NOT NULL").HasDatabaseName("IX_bookable_resources_room");
    }
}

internal sealed class ResourceBookingConfiguration : IEntityTypeConfiguration<ResourceBooking>
{
    public void Configure(EntityTypeBuilder<ResourceBooking> b)
    {
        b.ToTable("resource_bookings");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Status).HasConversion<byte>();
        b.Property(x => x.Purpose).IsRequired().HasMaxLength(ResourceBooking.MaxPurposeLength);
        b.Property(x => x.DecisionNote).HasMaxLength(ResourceBooking.MaxNoteLength);
        b.Ignore(x => x.Holds);
        b.HasIndex(x => new { x.ResourceId, x.Date }).HasDatabaseName("IX_resource_bookings_resource_date");
        b.HasIndex(x => new { x.ByUserId, x.Date }).HasDatabaseName("IX_resource_bookings_user_date");
        b.HasIndex(x => x.SeriesId).HasDatabaseName("IX_resource_bookings_series");
        b.HasOne<BookableResource>().WithMany().HasForeignKey(x => x.ResourceId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class MessageTemplateConfiguration : IEntityTypeConfiguration<MessageTemplate>
{
    public void Configure(EntityTypeBuilder<MessageTemplate> b)
    {
        b.ToTable("message_templates");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).IsRequired().HasMaxLength(MessageTemplate.MaxNameLength);
        b.Property(x => x.Subject).IsRequired().HasMaxLength(Conversation.MaxSubjectLength);
        b.Property(x => x.Body).IsRequired().HasMaxLength(ConversationMessage.MaxBodyLength);
        b.HasIndex(x => x.OwnerUserId).HasDatabaseName("IX_message_templates_owner");
        b.HasIndex(x => new { x.TenantId, x.IsShared }).HasDatabaseName("IX_message_templates_shared");
    }
}

internal sealed class MessageGroupConfiguration : IEntityTypeConfiguration<MessageGroup>
{
    public void Configure(EntityTypeBuilder<MessageGroup> b)
    {
        b.ToTable("message_groups");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).IsRequired().HasMaxLength(MessageGroup.MaxNameLength);
        b.Property(x => x.Kind).HasConversion<byte>();
        b.Property(x => x.Who).HasConversion<byte>();
        b.HasIndex(x => x.OwnerUserId).HasDatabaseName("IX_message_groups_owner");
        b.HasIndex(x => new { x.TenantId, x.IsShared }).HasDatabaseName("IX_message_groups_shared");
    }
}

internal sealed class MessageGroupMemberConfiguration : IEntityTypeConfiguration<MessageGroupMember>
{
    public void Configure(EntityTypeBuilder<MessageGroupMember> b)
    {
        b.ToTable("message_group_members");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => new { x.GroupId, x.UserId }).IsUnique().HasDatabaseName("IX_message_group_members_group_user");
        b.HasOne<MessageGroup>().WithMany().HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> b)
    {
        b.ToTable("sport_teams");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).IsRequired().HasMaxLength(Team.MaxNameLength);
        b.Property(x => x.Sport).IsRequired().HasMaxLength(Team.MaxSportLength);
        b.Property(x => x.Season).HasMaxLength(Team.MaxSeasonLength);
        b.Property(x => x.Details).HasMaxLength(Team.MaxDetailsLength);
        b.HasIndex(x => x.TenantId).HasDatabaseName("IX_sport_teams_tenant");
    }
}

internal sealed class TeamMemberConfiguration : IEntityTypeConfiguration<TeamMember>
{
    public void Configure(EntityTypeBuilder<TeamMember> b)
    {
        b.ToTable("sport_team_members");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Position).HasMaxLength(TeamMember.MaxPositionLength);
        b.HasIndex(x => new { x.TeamId, x.StudentProfileId }).IsUnique().HasDatabaseName("IX_sport_team_members_team_student");
        b.HasIndex(x => x.StudentProfileId).HasDatabaseName("IX_sport_team_members_student");
        b.HasOne<Team>().WithMany().HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class FixtureConfiguration : IEntityTypeConfiguration<Fixture>
{
    public void Configure(EntityTypeBuilder<Fixture> b)
    {
        b.ToTable("sport_fixtures");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Kind).HasConversion<byte>();
        b.Property(x => x.Status).HasConversion<byte>();
        b.Property(x => x.Title).HasMaxLength(Fixture.MaxTitleLength);
        b.Property(x => x.Place).HasMaxLength(Fixture.MaxPlaceLength);
        b.Property(x => x.Notes).HasMaxLength(Fixture.MaxNotesLength);
        b.Property(x => x.CancelReason).HasMaxLength(Fixture.MaxNotesLength);
        b.Property(x => x.Report).HasMaxLength(Fixture.MaxReportLength);
        b.Ignore(x => x.Outcome);
        b.HasIndex(x => new { x.TeamId, x.StartsAt }).HasDatabaseName("IX_sport_fixtures_team_start");
        b.HasOne<Team>().WithMany().HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class FixtureReplyConfiguration : IEntityTypeConfiguration<FixtureReply>
{
    public void Configure(EntityTypeBuilder<FixtureReply> b)
    {
        b.ToTable("sport_fixture_replies");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Answer).HasConversion<byte>();
        b.Property(x => x.Note).HasMaxLength(FixtureReply.MaxNoteLength);
        b.HasIndex(x => new { x.FixtureId, x.StudentProfileId }).IsUnique().HasDatabaseName("IX_sport_fixture_replies_fixture_student");
        b.HasOne<Fixture>().WithMany().HasForeignKey(x => x.FixtureId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class SportChoiceRoundConfiguration : IEntityTypeConfiguration<SportChoiceRound>
{
    public void Configure(EntityTypeBuilder<SportChoiceRound> b)
    {
        b.ToTable("sport_choice_rounds");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).IsRequired().HasMaxLength(SportChoiceRound.MaxNameLength);
        b.Property(x => x.Details).HasMaxLength(SportChoiceRound.MaxDetailsLength);
        b.Property(x => x.Status).HasConversion<byte>();
        b.HasIndex(x => x.TenantId).HasDatabaseName("IX_sport_choice_rounds_tenant");
    }
}

internal sealed class SportOptionConfiguration : IEntityTypeConfiguration<SportOption>
{
    public void Configure(EntityTypeBuilder<SportOption> b)
    {
        b.ToTable("sport_options");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).IsRequired().HasMaxLength(SportOption.MaxNameLength);
        b.Property(x => x.Details).HasMaxLength(SportOption.MaxDetailsLength);
        b.HasIndex(x => x.RoundId).HasDatabaseName("IX_sport_options_round");
        b.HasOne<SportChoiceRound>().WithMany().HasForeignKey(x => x.RoundId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class SportChoiceConfiguration : IEntityTypeConfiguration<SportChoice>
{
    public void Configure(EntityTypeBuilder<SportChoice> b)
    {
        b.ToTable("sport_choices");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Choices).IsRequired().HasMaxLength(SportChoice.MaxChoicesLength);
        b.Ignore(x => x.ChosenOptionIds);
        b.HasIndex(x => new { x.RoundId, x.StudentProfileId }).IsUnique().HasDatabaseName("IX_sport_choices_round_student");
        b.HasIndex(x => x.StudentProfileId).HasDatabaseName("IX_sport_choices_student");
        b.HasOne<SportChoiceRound>().WithMany().HasForeignKey(x => x.RoundId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class StudentNoteConfiguration : IEntityTypeConfiguration<StudentNote>
{
    public void Configure(EntityTypeBuilder<StudentNote> b)
    {
        b.ToTable("student_notes");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Title).IsRequired().HasMaxLength(StudentNote.MaxTitleLength);
        b.Property(x => x.Body).IsRequired(); // up to 20 000 characters
        b.Property(x => x.PageTitle).HasMaxLength(StudentNote.MaxPageTitleLength);
        b.Property(x => x.PagePath).HasMaxLength(StudentNote.MaxPagePathLength);
        b.HasIndex(x => new { x.UserId, x.CourseOfferingId }).HasDatabaseName("IX_student_notes_user_course");
    }
}

internal sealed class SignInCardConfiguration : IEntityTypeConfiguration<SignInCard>
{
    public void Configure(EntityTypeBuilder<SignInCard> b)
    {
        b.ToTable("sign_in_cards");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.CodeHash).IsRequired().HasMaxLength(64);
        b.HasIndex(x => x.CodeHash).IsUnique().HasDatabaseName("IX_sign_in_cards_hash");
        b.HasIndex(x => x.UserId).HasDatabaseName("IX_sign_in_cards_user");
    }
}

internal sealed class CardSignInWindowConfiguration : IEntityTypeConfiguration<CardSignInWindow>
{
    public void Configure(EntityTypeBuilder<CardSignInWindow> b)
    {
        b.ToTable("card_sign_in_windows");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => x.CourseOfferingId).IsUnique().HasDatabaseName("IX_card_sign_in_windows_course");
    }
}
