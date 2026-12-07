using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.AiChat;

namespace Tabsan.EduSphere.Infrastructure.Persistence.Configurations;

// Plan M19.8: AI on or off per course and activity, and the AI use log.

internal sealed class AiRuleConfiguration : IEntityTypeConfiguration<AiRule>
{
    public void Configure(EntityTypeBuilder<AiRule> b)
    {
        b.ToTable("ai_rules");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Kind).HasConversion<byte>();
        b.HasIndex(x => new { x.CourseOfferingId, x.Kind, x.TargetId }).IsUnique().HasDatabaseName("IX_ai_rules_place");
        b.HasOne<CourseOffering>().WithMany().HasForeignKey(x => x.CourseOfferingId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class AiUseConfiguration : IEntityTypeConfiguration<AiUse>
{
    public void Configure(EntityTypeBuilder<AiUse> b)
    {
        b.ToTable("ai_uses");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Role).IsRequired().HasMaxLength(32);
        b.Property(x => x.Feature).HasConversion<byte>();
        b.Property(x => x.Outcome).HasConversion<byte>();
        b.Property(x => x.Kind).HasConversion<byte?>();
        b.HasIndex(x => new { x.TenantId, x.At }).HasDatabaseName("IX_ai_uses_tenant_at");
        b.HasIndex(x => new { x.CourseOfferingId, x.At }).HasDatabaseName("IX_ai_uses_offering_at");
    }
}
