using FieldEventManagementSystem.WebAgent.ApplicationModel;
using Serilog;

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.AddSerilog();
    builder.AddNServiceBus();
    builder.Services.AddApplicationModel(builder.Configuration);
    var app = builder.Build();
    app.AddUsings();
    app.Run();
}
catch (Exception exception)
{
    Log.Fatal(exception, "WebAgent failed to start.");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
