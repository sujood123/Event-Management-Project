using EventManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventManagement.Infrastructure.Persistence.Configurations;

public class EventCategoryConfiguration : IEntityTypeConfiguration<EventCategory>
{
    public void Configure(EntityTypeBuilder<EventCategory> builder)
    {
        builder.ToTable("EventCategories");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(c => c.Description)
            .HasMaxLength(500);

        builder.Property(c => c.IsActive)
            .HasDefaultValue(true);

        builder.HasIndex(c => c.Name)
            .IsUnique();

        var seedDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        builder.HasData(
            new EventCategory
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111101"),
                Name = "Technical Conference",
                Description = "Large-scale technology conferences, keynotes, and engineering summits.",
                IsActive = true,
                CreatedAt = seedDate
            },
            new EventCategory
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111102"),
                Name = "Internal Training",
                Description = "Employee upskilling, certification bootcamps, and onboarding sessions.",
                IsActive = true,
                CreatedAt = seedDate
            },
            new EventCategory
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111103"),
                Name = "Workshop",
                Description = "Hands-on interactive technical and leadership workshops.",
                IsActive = true,
                CreatedAt = seedDate
            },
            new EventCategory
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111104"),
                Name = "Webinar",
                Description = "Live online seminars, knowledge-sharing talks, and Q&A sessions.",
                IsActive = true,
                CreatedAt = seedDate
            },
            new EventCategory
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111105"),
                Name = "Hackathon",
                Description = "Collaborative coding marathons and innovation challenges.",
                IsActive = true,
                CreatedAt = seedDate
            },
            new EventCategory
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111106"),
                Name = "Cultural Event",
                Description = "Team celebrations, annual day, town halls, and community gatherings.",
                IsActive = true,
                CreatedAt = seedDate
            }
        );
    }
}
