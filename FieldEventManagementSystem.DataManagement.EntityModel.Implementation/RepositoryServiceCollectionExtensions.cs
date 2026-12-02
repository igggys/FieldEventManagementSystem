namespace FieldEventManagementSystem.DataManagement.EntityModel.Implementation
{
    using FieldEventManagementSystem.DataManagement.EntityModel;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.DependencyInjection;

    public static class RepositoryServiceCollectionExtensions
    {
        public static IServiceCollection AddRepository(this IServiceCollection services, string connectionString)
        {
            services.AddDbContext<EntityModelContext>(options => options.UseSqlServer(connectionString));
            services.AddScoped<Repository>();
            return services;
        }
    }
}
