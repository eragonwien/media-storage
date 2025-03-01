using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace MediaStorage.Server.Api.Security;

public sealed class ApiKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
	public ApiKeyAuthenticationHandler(
		IOptionsMonitor<AuthenticationSchemeOptions> options,
		ILoggerFactory logger,
		UrlEncoder encoder)
		: base(options, logger, encoder)
	{
	}

	protected override Task<AuthenticateResult> HandleAuthenticateAsync()
	{
		if (!this.Request.Headers.TryGetValue("X-Api-Key", out var apiKey))
		{
			return Task.FromResult(AuthenticateResult.Fail("API key not found."));
		}

		var configuration = this.Context.RequestServices.GetRequiredService<IConfiguration>();

		if (!string.Equals(configuration.GetValue<string>("ApiKey"), apiKey, StringComparison.Ordinal))
		{
			return Task.FromResult(AuthenticateResult.Fail("Invalid API key."));
		}

		var claims = new[] { new Claim(ClaimTypes.Name, "API Key User") };
		var identity = new ClaimsIdentity(claims, Scheme.Name);
		var principal = new ClaimsPrincipal(identity);
		var ticket = new AuthenticationTicket(principal, Scheme.Name);

		return Task.FromResult(AuthenticateResult.Success(ticket));
	}
}
