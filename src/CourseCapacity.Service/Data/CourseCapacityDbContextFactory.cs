using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace CourseCapacity.Service.Data;

public sealed class CourseCapacityDbContextFactory : IDesignTimeDbContextFactory<CourseCapacityDbContext>
{
    public CourseCapacityDbContext CreateDbContext(string[] args)
    {
        var contentRootPath = FindContentRootPath();
        var configuration = new ConfigurationBuilder()
            .SetBasePath(contentRootPath)
            .AddJsonFile("appsettings.json", optional: false)
            .Build();
        var connectionString = CourseCapacityDatabase.CreateConnectionString(configuration, contentRootPath);
        var options = new DbContextOptionsBuilder<CourseCapacityDbContext>()
            .UseSqlite(connectionString)
            .Options;

        return new CourseCapacityDbContext(options);
    }

    private static string FindContentRootPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "CourseCapacity.Service.csproj")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Could not locate CourseCapacity.Service.csproj from the application output directory.");
    }
}
