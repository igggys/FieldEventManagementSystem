namespace FieldEventManagementSystem.DataManagement.EntityModel
{
    using FieldEventManagementSystem.DomainModel;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;

    public class EventSourceConfiguration : IEntityTypeConfiguration<EventSource>
    {
        public void Configure(EntityTypeBuilder<EventSource> builder)
        {
            builder.ToTable("EventSources");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
            builder.Property(x => x.SourceType).HasConversion<int>();
            builder.HasIndex(x => x.SourceType).IsUnique();
        }
    }
}
