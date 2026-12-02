namespace FieldEventManagementSystem.DataManagement.EntityModel
{
    using FieldEventManagementSystem.DomainModel;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;

    public class EventClaimRequestConfiguration : IEntityTypeConfiguration<EventClaimRequest>
    {
        public void Configure(EntityTypeBuilder<EventClaimRequest> builder)
        {
            builder.ToTable("EventClaimRequests");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.CreatedAt).IsRequired();
            builder.Property(x => x.Status).HasConversion<int>().HasDefaultValue(EventClaimStatus.Pending);

            builder.HasOne<EventMessage>()
                .WithMany()
                .HasForeignKey(x => x.EventId)
                .HasPrincipalKey(x => x.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne<Employee>()
                .WithMany()
                .HasForeignKey(x => x.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Employee>()
                .WithMany()
                .HasForeignKey(x => x.ResolvedByEmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => x.EventId);
            builder.HasIndex(x => x.EmployeeId);
        }
    }
}
