using CourseCapacity.Service.Data;
using CourseCapacity.Service.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connectionString = CourseCapacityDatabase.CreateConnectionString(
    builder.Configuration,
    builder.Environment.ContentRootPath);
builder.Services.AddDbContext<CourseCapacityDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddGrpc();

var app = builder.Build();

app.MapGrpcService<CourseCapacityGrpcService>();

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<CourseCapacityDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.Run();
