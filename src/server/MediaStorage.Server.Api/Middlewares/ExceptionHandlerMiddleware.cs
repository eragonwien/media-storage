using Microsoft.AspNetCore.Mvc;

namespace MediaStorage.Server.Api.Middlewares;

public sealed class ExceptionHandlerMiddleware(ILogger<ExceptionHandlerMiddleware> logger, RequestDelegate next)
{
	public async Task Invoke(HttpContext context)
	{
		try
		{
			await next(context);
		}
		catch (Exception exception)
		{
			logger.LogError(exception, $"An error occurred while processing the request. Trace: {context.TraceIdentifier}");

			context.Response.StatusCode = StatusCodes.Status500InternalServerError;
			context.Response.ContentType = "application/json";
			
			var problemDetails = new ProblemDetails
			{
				Status = StatusCodes.Status500InternalServerError,
				Title = $"An error occurred while processing your request. Trace: {context.TraceIdentifier}",
				Detail = exception.Message,
			};

			await context.Response.WriteAsJsonAsync(problemDetails);
		}
	}
}
