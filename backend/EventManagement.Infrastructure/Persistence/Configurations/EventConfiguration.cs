using EventManagement.Domain.Entities;
using EventManagement.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventManagement.Infrastructure.Persistence.Configurations;

public class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.ToTable("Events", t =>
        {
            t.HasCheckConstraint("CK_Events_MaxCapacity_Positive", "[MaxCapacity] > 0");
            t.HasCheckConstraint("CK_Events_Price_NonNegative", "[Price] >= 0");
            t.HasCheckConstraint(
                "CK_Events_RegistrationCount_Bounds",
                "[CurrentRegistrationCount] >= 0 AND [CurrentRegistrationCount] <= [MaxCapacity]");
            t.HasCheckConstraint("CK_Events_TimeRange", "[EndTime] > [StartTime]");
        });

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(e => e.Description)
            .IsRequired()
            .HasMaxLength(4000);

        builder.Property(e => e.Venue)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(e => e.ImageUrl)
            .HasMaxLength(500);

        builder.Property(e => e.Price)
            .HasPrecision(10, 2)
            .HasDefaultValue(0m);

        builder.Property(e => e.RowVersion)
            .IsRowVersion();

        builder.HasOne(e => e.Category)
            .WithMany(c => c.Events)
            .HasForeignKey(e => e.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(e => e.OrganiserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.Status, e.EventDate });
        builder.HasIndex(e => e.CategoryId);
        builder.HasIndex(e => e.OrganiserId);
    }
}
