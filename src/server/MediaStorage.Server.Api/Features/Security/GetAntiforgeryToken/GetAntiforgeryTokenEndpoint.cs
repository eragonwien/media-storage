using Microsoft.AspNetCore.Antiforgery;

namespace MediaStorage.Server.Api.Features.Security.GetAntiforgeryToken;

public static class GetAntiforgeryTokenEndpoint
{
	public static void MapGetAntiforgeryTokenEndpoint(this IEndpointRouteBuilder builder)
	{
		builder.MapGet(
			"/api/v1/security/antiforgery/token",
			(
				IAntiforgery antiforgery,
				HttpContext context,
				CancellationToken cancellationToken = default) =>
			{
				var token = antiforgery.GetAndStoreTokens(context).RequestToken;

				return Results.Ok(token);
			})
			.Produces<string>(StatusCodes.Status200OK)
			.Produces(StatusCodes.Status401Unauthorized)
			.ProducesProblem(StatusCodes.Status500InternalServerError)
			.RequireAuthorization()
			.WithOpenApi();
	}
}
