using FieldEventManagementSystem.WebAgent.ApplicationModel;

namespace FieldEventManagementSystem.WebAgent.Tests
{
    public class RequiredSqlConnectionTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public void Missing_connection_string_prevents_startup(string? connectionString)
        {
            var exception = Assert.Throws<InvalidOperationException>(
                () => RequiredSqlConnection.EnsureConfigured(connectionString, "SqlConnection:ConnectionString"));

            Assert.Contains("SqlConnection:ConnectionString is not configured", exception.Message);
            Assert.Contains("WebAgent will not start", exception.Message);
        }

        [Fact]
        public void Connection_string_without_database_name_prevents_startup()
        {
            const string connectionString =
                "Data Source=127.0.0.1,1;User ID=sa;Password=invalid;Trust Server Certificate=True;Connect Timeout=1";

            var exception = Assert.Throws<InvalidOperationException>(
                () => RequiredSqlConnection.EnsureExists(connectionString, "SqlConnection:ConnectionString"));

            Assert.Contains("does not contain a database name", exception.Message);
        }

        [Fact]
        public void Unreachable_server_prevents_startup()
        {
            const string connectionString =
                "Data Source=127.0.0.1,1;Initial Catalog=FieldEventManagementSystemDB;User ID=sa;Password=invalid;Trust Server Certificate=True;Connect Timeout=1";

            var exception = Assert.Throws<InvalidOperationException>(
                () => RequiredSqlConnection.EnsureExists(connectionString, "SqlConnection:ConnectionString"));

            Assert.Contains("Cannot connect to database", exception.Message);
            Assert.Contains("WebAgent will not start", exception.Message);
            Assert.NotNull(exception.InnerException);
        }
    }
}
