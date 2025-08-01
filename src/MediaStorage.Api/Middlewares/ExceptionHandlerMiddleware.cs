namespace MediaStorage.Api.Middlewares;
using Microsoft.AspNetCore.Mvc;

public sealed class ExceptionHandlerMiddleware(ILogger<ExceptionHandlerMiddleware> logger, RequestDelegate next)
{
    public async Task Invoke(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (FluentValidation.ValidationException exception)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            context.Response.ContentType = "application/json";

            var problemDetails = new ValidationProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Bad Request",
                Detail = "One or more validation errors occurred.",
                Errors = exception.Errors.ToDictionary(x => x.PropertyName, x => new string[] { x.ErrorMessage })
            };

            await context.Response.WriteAsJsonAsync(problemDetails);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "An error occurred while processing the request. Trace: {TraceIdentifier}.", context.TraceIdentifier);

            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";

            var problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Internal Server Error",
                Detail = $"An error occurred while processing your request. Trace: {context.TraceIdentifier}.",
            };

            await context.Response.WriteAsJsonAsync(problemDetails);
        }
    }
}
