using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Achievements;
using Tabsan.EduSphere.Domain.Identity;

namespace Tabsan.EduSphere.Infrastructure.Persistence.Configurations;

// Badges and their awards, and students' portfolios.

internal sealed class BadgeConfiguration : IEntityTypeConfiguration<Badge>
{
    public void Configure(EntityTypeBuilder<Badge> b)
    {
        b.ToTable("badges");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).IsRequired().HasMaxLength(Badge.MaxNameLength);
        b.Property(x => x.Description).HasMaxLength(Badge.MaxDescriptionLength);
        b.Property(x => x.Criteria).HasMaxLength(Badge.MaxCriteriaLength);
        b.Property(x => x.Emblem).IsRequired().HasMaxLength(20);
        b.Property(x => x.Color).IsRequired().HasMaxLength(7);
        b.Property(x => x.Rule).HasConversion<byte>();
        b.HasIndex(x => new { x.TenantId, x.OfferingId }).HasDatabaseName("IX_badges_tenant_offering");
        b.HasOne<CourseOffering>().WithMany().HasForeignKey(x => x.OfferingId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class BadgeAwardConfiguration : IEntityTypeConfiguration<BadgeAward>
{
    public void Configure(EntityTypeBuilder<BadgeAward> b)
    {
        b.ToTable("badge_awards");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Note).HasMaxLength(BadgeAward.MaxNoteLength);
        b.Property(x => x.VerificationCode).IsRequired().HasMaxLength(BadgeAward.CodeLength);
        b.HasIndex(x => x.VerificationCode).IsUnique().HasDatabaseName("IX_badge_awards_code");
        b.HasIndex(x => new { x.BadgeId, x.UserId }).HasDatabaseName("IX_badge_awards_badge_user");
        b.HasIndex(x => x.UserId).HasDatabaseName("IX_badge_awards_user");
        b.HasOne<Badge>().WithMany().HasForeignKey(x => x.BadgeId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PortfolioConfiguration : IEntityTypeConfiguration<Portfolio>
{
    public void Configure(EntityTypeBuilder<Portfolio> b)
    {
        b.ToTable("portfolios");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Title).IsRequired().HasMaxLength(Portfolio.MaxTitleLength);
        b.Property(x => x.Summary).HasMaxLength(Portfolio.MaxSummaryLength);
        b.Property(x => x.Visibility).HasConversion<byte>();
        b.Property(x => x.ShareCode).HasMaxLength(BadgeAward.CodeLength);
        b.HasIndex(x => x.OwnerUserId).HasDatabaseName("IX_portfolios_owner");
        b.HasIndex(x => x.ShareCode).IsUnique().HasFilter("[ShareCode] IS NOT NULL").HasDatabaseName("IX_portfolios_share_code");
        b.HasOne<User>().WithMany().HasForeignKey(x => x.OwnerUserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PortfolioEntryConfiguration : IEntityTypeConfiguration<PortfolioEntry>
{
    public void Configure(EntityTypeBuilder<PortfolioEntry> b)
    {
        b.ToTable("portfolio_entries");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Kind).HasConversion<byte>();
        b.Property(x => x.Title).IsRequired().HasMaxLength(PortfolioEntry.MaxTitleLength);
        b.Property(x => x.Body).HasMaxLength(PortfolioEntry.MaxBodyLength);
        b.Property(x => x.Url).HasMaxLength(PortfolioEntry.MaxUrlLength);
        b.HasIndex(x => new { x.PortfolioId, x.Position }).HasDatabaseName("IX_portfolio_entries_portfolio_position");
        b.HasOne<Portfolio>().WithMany().HasForeignKey(x => x.PortfolioId).OnDelete(DeleteBehavior.Cascade);
    }
}
