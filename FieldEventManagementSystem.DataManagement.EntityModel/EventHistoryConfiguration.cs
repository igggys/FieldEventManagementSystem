namespace FieldEventManagementSystem.DataManagement.EntityModel
{
    using FieldEventManagementSystem.DomainModel;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;

    public class EventHistoryConfiguration : IEntityTypeConfiguration<EventHistory>
    {
        public void Configure(EntityTypeBuilder<EventHistory> builder)
        {
            builder.ToTable("EventHistories");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Comment).HasMaxLength(2000);
            builder.Property(x => x.CreatedAt).IsRequired();
            builder.Property(x => x.StatusBefore).HasConversion<int>();
            builder.Property(x => x.StatusAfter).HasConversion<int>();

            builder.HasOne<EventMessage>()
                .WithMany()
                .HasForeignKey(x => x.EventId)
                .HasPrincipalKey(x => x.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne<Employee>()
                .WithMany()
                .HasForeignKey(x => x.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => x.EventId);
            builder.HasIndex(x => x.EmployeeId);
        }
    }
}
