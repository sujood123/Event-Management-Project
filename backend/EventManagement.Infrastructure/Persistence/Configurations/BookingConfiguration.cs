using EventManagement.Domain.Entities;
using EventManagement.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventManagement.Infrastructure.Persistence.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.BookingReference)
            .IsRequired()
            .HasMaxLength(32);

        builder.HasIndex(b => b.BookingReference)
            .IsUnique();

        // Prevents duplicate active (Confirmed or Waitlisted) bookings per user & event,
        // while allowing users to re-register if a previous booking was Cancelled (Status = 2).
        builder.HasIndex(b => new { b.EventId, b.UserId })
            .IsUnique()
            .HasFilter("[Status] <> 2");

        builder.HasIndex(b => new { b.EventId, b.Status, b.WaitlistPosition });
        builder.HasIndex(b => new { b.UserId, b.BookedAt });

        builder.HasOne(b => b.Event)
            .WithMany(e => e.Bookings)
            .HasForeignKey(b => b.EventId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
