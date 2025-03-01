namespace MediaStorage.Server.Api.Middlewares;

public sealed class ApiKeyAuthorizationMiddleware(RequestDelegate next)
{

	public async Task Invoke(HttpContext context, IConfiguration configuration)
	{
		if (!context.Request.Headers.TryGetValue("X-Api-Key", out var apiKey))
		{
			context.Response.StatusCode = StatusCodes.Status401Unauthorized;
			return;
		}

		if (!string.Equals(configuration.GetValue<string>("ApiKey"), apiKey, StringComparison.Ordinal))
		{
			context.Response.StatusCode = StatusCodes.Status401Unauthorized;
			return;
		}

		await next(context);
	}
}
