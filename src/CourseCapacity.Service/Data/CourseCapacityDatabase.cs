using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace CourseCapacity.Service.Data;

internal static class CourseCapacityDatabase
{
    internal static string CreateConnectionString(IConfiguration configuration, string contentRootPath)
    {
        var configuredConnectionString = configuration.GetConnectionString("CourseCapacity")
            ?? throw new InvalidOperationException("Connection string 'CourseCapacity' is missing.");
        var connectionString = new SqliteConnectionStringBuilder(configuredConnectionString);

        if (!Path.IsPathRooted(connectionString.DataSource))
        {
            connectionString.DataSource = Path.Combine(contentRootPath, connectionString.DataSource);
        }

        connectionString.DataSource = Path.GetFullPath(connectionString.DataSource);
        var databaseDirectory = Path.GetDirectoryName(connectionString.DataSource)
            ?? throw new InvalidOperationException("The course capacity database path has no parent directory.");
        Directory.CreateDirectory(databaseDirectory);

        return connectionString.ToString();
    }
}
