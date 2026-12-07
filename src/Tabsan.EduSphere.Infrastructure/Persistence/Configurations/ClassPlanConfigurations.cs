using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tabsan.EduSphere.Domain.Classes;

namespace Tabsan.EduSphere.Infrastructure.Persistence.Configurations;

// Plan M19.9: the class builder.

internal sealed class ClassPlanConfiguration : IEntityTypeConfiguration<ClassPlan>
{
    public void Configure(EntityTypeBuilder<ClassPlan> b)
    {
        b.ToTable("class_plans");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).IsRequired().HasMaxLength(ClassPlan.MaxNameLength);
        b.Property(x => x.Status).HasConversion<byte>();
        b.HasIndex(x => new { x.ProgramId, x.Level }).HasDatabaseName("IX_class_plans_program_level");
    }
}

internal sealed class PlannedClassConfiguration : IEntityTypeConfiguration<PlannedClass>
{
    public void Configure(EntityTypeBuilder<PlannedClass> b)
    {
        b.ToTable("planned_classes");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).IsRequired().HasMaxLength(PlannedClass.MaxNameLength);
        b.HasIndex(x => x.PlanId).HasDatabaseName("IX_planned_classes_plan");
        b.HasOne<ClassPlan>().WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ClassPlanStudentConfiguration : IEntityTypeConfiguration<ClassPlanStudent>
{
    public void Configure(EntityTypeBuilder<ClassPlanStudent> b)
    {
        b.ToTable("class_plan_students");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Label).HasMaxLength(ClassPlanStudent.MaxLabelLength);
        b.HasIndex(x => new { x.PlanId, x.StudentProfileId }).IsUnique().HasDatabaseName("IX_class_plan_students_plan_student");
        b.HasIndex(x => x.StudentProfileId).HasDatabaseName("IX_class_plan_students_student");
        b.HasOne<ClassPlan>().WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ClassRequestConfiguration : IEntityTypeConfiguration<ClassRequest>
{
    public void Configure(EntityTypeBuilder<ClassRequest> b)
    {
        b.ToTable("class_requests");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.OtherName).IsRequired().HasMaxLength(ClassRequest.MaxOtherLength);
        b.Property(x => x.Note).HasMaxLength(ClassRequest.MaxNoteLength);
        b.Property(x => x.Kind).HasConversion<byte>();
        b.Property(x => x.Source).HasConversion<byte>();
        b.Ignore(x => x.Counts);
        b.HasIndex(x => new { x.PlanId, x.StudentProfileId }).HasDatabaseName("IX_class_requests_plan_student");
        b.HasOne<ClassPlan>().WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Cascade);
    }
}
