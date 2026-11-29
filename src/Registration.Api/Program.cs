using CourseRegistration.Contracts.Grpc;
using Microsoft.Extensions.Options;
using Registration.Api.Clients;
using Registration.Api.ErrorHandling;
using GrpcCourseCapacity = CourseRegistration.Contracts.Grpc.CourseCapacity;

var builder = WebApplication.CreateBuilder(args);
var courseCapacitySection = builder.Configuration.GetSection("CourseCapacity");
builder.Services
    .AddOptions<CourseCatalogGrpcOptions>()
    .Bind(courseCapacitySection)
    .Validate(
        options => Uri.TryCreate(options.Address, UriKind.Absolute, out _),
        "CourseCapacity:Address must be an absolute URI.")
    .Validate(
        options => options.DeadlineSeconds > 0,
        "CourseCapacity:DeadlineSeconds must be greater than zero.")
    .ValidateOnStart();

builder.Services.AddGrpcClient<GrpcCourseCapacity.CourseCapacityClient>((serviceProvider, options) =>
{
    var clientOptions = serviceProvider.GetRequiredService<IOptions<CourseCatalogGrpcOptions>>().Value;
    options.Address = new Uri(clientOptions.Address);
});
builder.Services.AddScoped<ICourseCatalogClient, GrpcCourseCatalogClient>();
builder.Services.AddControllers();

var app = builder.Build();

app.UseMiddleware<GrpcExceptionMiddleware>();

app.MapControllers();

app.Run();

public partial class Program
{
}
