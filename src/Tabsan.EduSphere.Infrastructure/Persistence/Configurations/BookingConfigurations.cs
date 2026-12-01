using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Community;

namespace Tabsan.EduSphere.Infrastructure.Persistence.Configurations;

// Bookings: parent–teacher interviews and office hours.

internal sealed class BookingScheduleConfiguration : IEntityTypeConfiguration<BookingSchedule>
{
    public void Configure(EntityTypeBuilder<BookingSchedule> b)
    {
        b.ToTable("booking_schedules");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Title).IsRequired().HasMaxLength(BookingSchedule.MaxTitleLength);
        b.Property(x => x.Details).HasMaxLength(BookingSchedule.MaxDetailsLength);
        b.Property(x => x.Location).HasMaxLength(200);
        b.Property(x => x.MeetingLink).HasMaxLength(500);
        b.Property(x => x.Audience).HasConversion<int>();
        b.HasIndex(x => x.OfferingId).HasDatabaseName("IX_booking_schedules_offering");
        b.HasOne<CourseOffering>().WithMany().HasForeignKey(x => x.OfferingId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class BookingSlotConfiguration : IEntityTypeConfiguration<BookingSlot>
{
    public void Configure(EntityTypeBuilder<BookingSlot> b)
    {
        b.ToTable("booking_slots");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => new { x.ScheduleId, x.StartsAt }).HasDatabaseName("IX_booking_slots_schedule_start");
        b.HasIndex(x => x.StartsAt).HasDatabaseName("IX_booking_slots_start");
        b.HasOne<BookingSchedule>().WithMany().HasForeignKey(x => x.ScheduleId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class SlotBookingConfiguration : IEntityTypeConfiguration<SlotBooking>
{
    public void Configure(EntityTypeBuilder<SlotBooking> b)
    {
        b.ToTable("slot_bookings");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Note).HasMaxLength(SlotBooking.MaxNoteLength);
        b.Ignore(x => x.IsActive);
        // One booking per time, and one per student per schedule, while they stand.
        b.HasIndex(x => x.SlotId).IsUnique().HasFilter("[CancelledAt] IS NULL").HasDatabaseName("IX_slot_bookings_slot_active");
        b.HasIndex(x => new { x.ScheduleId, x.StudentProfileId }).IsUnique().HasFilter("[CancelledAt] IS NULL").HasDatabaseName("IX_slot_bookings_student_active");
        b.HasIndex(x => x.StudentProfileId).HasDatabaseName("IX_slot_bookings_student");
        // A removed time takes its (cancelled) bookings with it; the schedule's own delete reaches them through the times.
        b.HasOne<BookingSlot>().WithMany().HasForeignKey(x => x.SlotId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<StudentProfile>().WithMany().HasForeignKey(x => x.StudentProfileId).OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class NewsCommentConfiguration : IEntityTypeConfiguration<NewsComment>
{
    public void Configure(EntityTypeBuilder<NewsComment> b)
    {
        b.ToTable("news_comments");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Body).IsRequired().HasMaxLength(NewsComment.MaxBodyLength);
        b.Ignore(x => x.IsVisible);
        b.HasIndex(x => new { x.PostId, x.CreatedAt }).HasDatabaseName("IX_news_comments_post");
        b.HasOne<NewsPost>().WithMany().HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.Cascade);
    }
}
