using FieldEventManagementSystem.BackendApplication.ApplicationModel;
using Serilog;

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.AddSerilog();
    builder.AddNServiceBus();
    builder.Services.AddApplicationModel(builder.Configuration);
    var app = builder.Build();
    app.AddUsings();
    await app.InitializeDatabaseAsync();
    app.Run();
}
catch (Exception exception)
{
    Log.Fatal(exception, "BackendApplication failed to start.");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
