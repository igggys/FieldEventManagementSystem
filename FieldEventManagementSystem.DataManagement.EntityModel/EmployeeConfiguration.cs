namespace FieldEventManagementSystem.DataManagement.EntityModel
{
    using FieldEventManagementSystem.DomainModel;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;

    public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
    {
        public void Configure(EntityTypeBuilder<Employee> builder)
        {
            builder.ToTable("Employees");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
            builder.Property(x => x.Email).HasMaxLength(256).IsRequired();
            builder.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            builder.Property(x => x.PhoneNumber).HasMaxLength(32).IsRequired();
            builder.Property(x => x.CreatedAt).IsRequired();
            builder.Property(x => x.EmployeeType).HasConversion<int>().HasDefaultValue(EmployeeType.Manager);
            builder.Property(x => x.EmployeeStatus).HasConversion<int>().HasDefaultValue(EmployeeStatus.Offline);

            builder.HasIndex(x => x.Email).IsUnique();
        }
    }
}
