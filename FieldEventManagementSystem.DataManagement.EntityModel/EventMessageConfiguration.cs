namespace FieldEventManagementSystem.DataManagement.EntityModel
{
    using FieldEventManagementSystem.DomainModel;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;

    public class EventMessageConfiguration : IEntityTypeConfiguration<EventMessage>
    {
        public void Configure(EntityTypeBuilder<EventMessage> builder)
        {
            builder.ToTable("EventMessages");
            builder.HasKey(x => x.EventId);

            builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
            builder.Property(x => x.Description).HasMaxLength(4000).IsRequired();
            builder.Property(x => x.Address).HasMaxLength(500).IsRequired();
            builder.Property(x => x.CreatedAt).IsRequired();
            builder.Property(x => x.EventStatus).HasConversion<int>().HasDefaultValue(EventStatus.Received);
            builder.Property(x => x.EventPriority).HasConversion<int>().HasDefaultValue(EventPriority.Normal);

            builder.OwnsOne(x => x.Coordinates, coordinates =>
            {
                coordinates.Property(c => c.Latitude).HasColumnName("Latitude").IsRequired();
                coordinates.Property(c => c.Longitude).HasColumnName("Longitude").IsRequired();
            });
            builder.Navigation(x => x.Coordinates).IsRequired();

            builder.HasOne(x => x.EventSource)
                .WithMany()
                .HasForeignKey("EventSourceId")
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Employee>()
                .WithMany()
                .HasForeignKey(x => x.AssignedEmployeeId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
