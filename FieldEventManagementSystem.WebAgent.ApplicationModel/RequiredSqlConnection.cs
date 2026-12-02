namespace FieldEventManagementSystem.WebAgent.ApplicationModel
{
    using Serilog;

    public static class RequiredSqlConnection
    {
        public const int ConnectTimeoutSeconds = 5;

        public static void EnsureConfigured(string? connectionString, string settingName)
        {
            if (!string.IsNullOrWhiteSpace(connectionString))
                return;

            var message = $"{settingName} is not configured. WebAgent will not start.";
            Log.Error(message);
            throw new InvalidOperationException(message);
        }

        public static void EnsureExists(string? connectionString, string settingName)
        {
            EnsureConfigured(connectionString, settingName);

            string? database = null;
            try
            {
                var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString)
                {
                    ConnectTimeout = ConnectTimeoutSeconds
                };
                database = string.IsNullOrWhiteSpace(builder.InitialCatalog) ? null : builder.InitialCatalog;
                if (string.IsNullOrWhiteSpace(database))
                {
                    var message = $"{settingName} does not contain a database name. WebAgent will not start.";
                    Log.Error(message);
                    throw new InvalidOperationException(message);
                }

                builder.InitialCatalog = "master";
                using var connection = new Microsoft.Data.SqlClient.SqlConnection(builder.ConnectionString);
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = """
                    IF DB_ID(@name) IS NULL
                    BEGIN
                        DECLARE @sql nvarchar(max) = N'CREATE DATABASE ' + QUOTENAME(@name);
                        EXEC(@sql);
                        SELECT CAST(1 AS int);
                    END
                    ELSE
                        SELECT CAST(0 AS int);
                    """;
                command.Parameters.Add(new Microsoft.Data.SqlClient.SqlParameter("@name", database));
                var created = Convert.ToInt32(command.ExecuteScalar()) == 1;
                if (created)
                    Log.Information(
                        "Database {Database} did not exist and was created ({Setting}). WebAgent will start.",
                        database,
                        settingName);

                builder.InitialCatalog = database;
                using var catalog = new Microsoft.Data.SqlClient.SqlConnection(builder.ConnectionString);
                catalog.Open();
            }
            catch (Exception exception) when (exception is not InvalidOperationException)
            {
                Log.Error(
                    exception,
                    "Cannot connect to database {Database} ({Setting}). WebAgent will not start.",
                    database ?? "(unknown)",
                    settingName);
                throw new InvalidOperationException(
                    $"Cannot connect to database '{database ?? "(unknown)"}' ({settingName}). WebAgent will not start.",
                    exception);
            }
        }
    }
}
