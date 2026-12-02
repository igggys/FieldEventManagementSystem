namespace FieldEventManagementSystem.DataManagement.EntityModel
{
    using FieldEventManagementSystem.DomainModel;
    using Microsoft.EntityFrameworkCore;

    public class EntityModelContext : DbContext
    {
        public EntityModelContext(DbContextOptions<EntityModelContext> options)
            : base(options)
        {
        }

        public DbSet<Employee> Employees => Set<Employee>();

        public DbSet<EventSource> EventSources => Set<EventSource>();

        public DbSet<EventMessage> EventMessages => Set<EventMessage>();

        public DbSet<EventHistory> EventHistories => Set<EventHistory>();

        public DbSet<EventClaimRequest> EventClaimRequests => Set<EventClaimRequest>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(EntityModelContext).Assembly);
        }
    }
}
