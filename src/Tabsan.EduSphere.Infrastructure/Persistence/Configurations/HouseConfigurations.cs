using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Pastoral;

namespace Tabsan.EduSphere.Infrastructure.Persistence.Configurations;

// House points: houses, members and points.

internal sealed class HouseConfiguration : IEntityTypeConfiguration<House>
{
    public void Configure(EntityTypeBuilder<House> b)
    {
        b.ToTable("houses");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).IsRequired().HasMaxLength(House.MaxNameLength);
        b.Property(x => x.Colour).IsRequired().HasMaxLength(7);
        b.Property(x => x.Motto).HasMaxLength(120);
        b.HasIndex(x => new { x.TenantId, x.Name }).HasDatabaseName("IX_houses_tenant_name");
    }
}

internal sealed class HouseMemberConfiguration : IEntityTypeConfiguration<HouseMember>
{
    public void Configure(EntityTypeBuilder<HouseMember> b)
    {
        b.ToTable("house_members");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => x.StudentProfileId).IsUnique().HasDatabaseName("IX_house_members_student");
        b.HasIndex(x => x.HouseId).HasDatabaseName("IX_house_members_house");
        b.HasOne<House>().WithMany().HasForeignKey(x => x.HouseId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<StudentProfile>().WithMany().HasForeignKey(x => x.StudentProfileId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class HousePointAwardConfiguration : IEntityTypeConfiguration<HousePointAward>
{
    public void Configure(EntityTypeBuilder<HousePointAward> b)
    {
        b.ToTable("house_point_awards");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Reason).IsRequired().HasMaxLength(HousePointAward.MaxReasonLength);
        b.Ignore(x => x.Counts);
        b.HasIndex(x => new { x.HouseId, x.AwardedAt }).HasDatabaseName("IX_house_point_awards_house");
        b.HasIndex(x => x.StudentProfileId).HasDatabaseName("IX_house_point_awards_student");
        b.HasOne<House>().WithMany().HasForeignKey(x => x.HouseId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<StudentProfile>().WithMany().HasForeignKey(x => x.StudentProfileId).OnDelete(DeleteBehavior.NoAction);
    }
}
