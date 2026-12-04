using Grpc.Core;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace Registration.Api.ErrorHandling;

public sealed class GrpcExceptionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (RpcException) when (context.RequestAborted.IsCancellationRequested)
        {
        }
        catch (RpcException exception)
        {
            var (statusCode, title) = MapStatus(exception.StatusCode);
            var problem = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Instance = context.Request.Path
            };

            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/problem+json";
            await JsonSerializer.SerializeAsync(
                context.Response.Body,
                problem,
                cancellationToken: context.RequestAborted);
        }
    }

    private static (int StatusCode, string Title) MapStatus(StatusCode statusCode) =>
        statusCode switch
        {
            StatusCode.InvalidArgument => (StatusCodes.Status400BadRequest, "Invalid request."),
            StatusCode.NotFound => (StatusCodes.Status404NotFound, "Course section or registration not found."),
            StatusCode.AlreadyExists => (StatusCodes.Status409Conflict, "Student is already registered in this course section."),
            StatusCode.ResourceExhausted => (StatusCodes.Status409Conflict, "Course section has no available seats."),
            StatusCode.Unavailable => (StatusCodes.Status503ServiceUnavailable, "Course Capacity Service is unavailable."),
            StatusCode.DeadlineExceeded => (StatusCodes.Status504GatewayTimeout, "Course Capacity Service timed out."),
            _ => (StatusCodes.Status502BadGateway, "Course Capacity Service returned an error.")
        };
}
