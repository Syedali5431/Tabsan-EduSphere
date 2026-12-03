using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tabsan.EduSphere.Domain.Community;
using Tabsan.EduSphere.Domain.Medical;

namespace Tabsan.EduSphere.Infrastructure.Persistence.Configurations;

// Plan M19.4 (medical records) and M19.5 (excursions).

internal sealed class MedicalConditionConfiguration : IEntityTypeConfiguration<MedicalCondition>
{
    public void Configure(EntityTypeBuilder<MedicalCondition> b)
    {
        b.ToTable("medical_conditions");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Kind).HasConversion<int>();
        b.Property(x => x.Severity).HasConversion<int>();
        b.Property(x => x.Name).IsRequired().HasMaxLength(MedicalCondition.MaxNameLength);
        b.Property(x => x.Symptoms).HasMaxLength(MedicalCondition.MaxSymptomsLength);
        b.Property(x => x.CarePlan).HasMaxLength(MedicalCondition.MaxCarePlanLength);
        b.Property(x => x.Notes).HasMaxLength(MedicalCondition.MaxNotesLength);
        b.HasIndex(x => x.StudentProfileId).HasDatabaseName("IX_medical_conditions_student");
    }
}

internal sealed class StudentMedicationConfiguration : IEntityTypeConfiguration<StudentMedication>
{
    public void Configure(EntityTypeBuilder<StudentMedication> b)
    {
        b.ToTable("student_medications");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).IsRequired().HasMaxLength(StudentMedication.MaxNameLength);
        b.Property(x => x.Dosage).HasMaxLength(StudentMedication.MaxDosageLength);
        b.Property(x => x.Instructions).HasMaxLength(StudentMedication.MaxInstructionsLength);
        b.HasIndex(x => x.StudentProfileId).HasDatabaseName("IX_student_medications_student");
        b.HasIndex(x => new { x.HeldAtSchool, x.ExpiresOn }).HasDatabaseName("IX_student_medications_expiry");
    }
}

internal sealed class MedicalProfileConfiguration : IEntityTypeConfiguration<MedicalProfile>
{
    public void Configure(EntityTypeBuilder<MedicalProfile> b)
    {
        b.ToTable("medical_profiles");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.DoctorName).HasMaxLength(MedicalProfile.MaxDoctorLength);
        b.Property(x => x.DoctorPhone).HasMaxLength(MedicalProfile.MaxPhoneLength);
        b.Property(x => x.Notes).HasMaxLength(MedicalProfile.MaxNotesLength);
        b.HasIndex(x => x.StudentProfileId).IsUnique().HasDatabaseName("IX_medical_profiles_student");
    }
}

internal sealed class SickBayVisitConfiguration : IEntityTypeConfiguration<SickBayVisit>
{
    public void Configure(EntityTypeBuilder<SickBayVisit> b)
    {
        b.ToTable("sick_bay_visits");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Outcome).HasConversion<int>();
        b.Property(x => x.Complaint).IsRequired().HasMaxLength(SickBayVisit.MaxComplaintLength);
        b.Property(x => x.Treatment).HasMaxLength(SickBayVisit.MaxTreatmentLength);
        b.HasIndex(x => new { x.StudentProfileId, x.VisitedAt }).HasDatabaseName("IX_sick_bay_visits_student_time");
    }
}

internal sealed class ExcursionConfiguration : IEntityTypeConfiguration<Excursion>
{
    public void Configure(EntityTypeBuilder<Excursion> b)
    {
        b.ToTable("excursions");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Status).HasConversion<int>();
        b.Property(x => x.Purpose).IsRequired().HasMaxLength(Excursion.MaxPurposeLength);
        b.Property(x => x.RiskAssessment).HasMaxLength(Excursion.MaxRiskLength);
        b.Property(x => x.Transport).HasMaxLength(Excursion.MaxTransportLength);
        b.Property(x => x.Supervision).HasMaxLength(Excursion.MaxSupervisionLength);
        b.Property(x => x.ConsentText).IsRequired().HasMaxLength(Excursion.MaxConsentLength);
        b.Property(x => x.DecisionNote).HasMaxLength(Excursion.MaxReasonLength);
        b.Property(x => x.Cost).HasPrecision(10, 2);
        b.HasIndex(x => x.EventId).IsUnique().HasDatabaseName("IX_excursions_event");
        b.HasIndex(x => new { x.TenantId, x.Status }).HasDatabaseName("IX_excursions_tenant_status");
    }
}

internal sealed class ExcursionApprovalConfiguration : IEntityTypeConfiguration<ExcursionApproval>
{
    public void Configure(EntityTypeBuilder<ExcursionApproval> b)
    {
        b.ToTable("excursion_approvals");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Decision).HasConversion<int>();
        b.Property(x => x.Step).IsRequired().HasMaxLength(ExcursionApproval.MaxStepLength);
        b.Property(x => x.Note).HasMaxLength(Excursion.MaxReasonLength);
        b.HasIndex(x => new { x.ExcursionId, x.Order }).IsUnique().HasDatabaseName("IX_excursion_approvals_excursion_order");
    }
}

internal sealed class ExcursionPermissionConfiguration : IEntityTypeConfiguration<ExcursionPermission>
{
    public void Configure(EntityTypeBuilder<ExcursionPermission> b)
    {
        b.ToTable("excursion_permissions");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Consent).HasConversion<int>();
        b.Property(x => x.Payment).HasConversion<int>();
        b.Property(x => x.PayMethod).HasConversion<int>();
        b.Property(x => x.SignedName).HasMaxLength(ExcursionPermission.MaxNameLength);
        b.Property(x => x.ParentNote).HasMaxLength(ExcursionPermission.MaxNoteLength);
        b.Property(x => x.PaymentReference).HasMaxLength(ExcursionPermission.MaxReferenceLength);
        b.Property(x => x.AmountPaid).HasPrecision(10, 2);
        b.Ignore(x => x.Cleared);
        b.HasIndex(x => new { x.ExcursionId, x.StudentProfileId }).IsUnique().HasDatabaseName("IX_excursion_permissions_excursion_student");
        b.HasIndex(x => x.StudentProfileId).HasDatabaseName("IX_excursion_permissions_student");
    }
}
