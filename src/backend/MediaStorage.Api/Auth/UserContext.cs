using System.Security.Claims;
using Grpc.Core;

namespace MediaStorage.Api.Auth;

public class UserContext : IUserContext
{
    private readonly IConfiguration _configuration;

    public UserContext(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public UserIdentity GetUserIdentity(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated == true)
        {
            var userId = principal.FindFirst("sub")?.Value 
                ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            var email = principal.FindFirst("email")?.Value 
                ?? principal.FindFirst(ClaimTypes.Email)?.Value;

            if (!string.IsNullOrWhiteSpace(userId) && !string.IsNullOrWhiteSpace(email))
            {
                var name = principal.FindFirst("name")?.Value ?? principal.FindFirst(ClaimTypes.Name)?.Value;
                var picture = principal.FindFirst("picture")?.Value;
                return new UserIdentity(userId, email.Trim().ToLowerInvariant(), name, picture);
            }
        }

        throw new RpcException(new Status(StatusCode.Unauthenticated, "User is not authenticated or required claims ('sub', 'email') are missing."));
    }

    public UserIdentity GetUserIdentity(ServerCallContext context)
    {
        var httpContext = context.GetHttpContext();
        if (httpContext?.User?.Identity?.IsAuthenticated == true)
        {
            try
            {
                return GetUserIdentity(httpContext.User);
            }
            catch
            {
                // Fall through to test token check if enabled
            }
        }

        // Support test token format: "Bearer test:<userId>:<email>[:<name>]" when enabled
        var allowTestTokens = _configuration.GetValue<bool>("Auth:AllowTestTokens");
        if (allowTestTokens && httpContext != null)
        {
            var authHeader = httpContext.Request.Headers.Authorization.ToString();
            if (authHeader.StartsWith("Bearer test:", StringComparison.OrdinalIgnoreCase))
            {
                var tokenValue = authHeader["Bearer test:".Length..].Trim();
                var parts = tokenValue.Split(':', 3);
                if (parts.Length >= 2)
                {
                    var userId = parts[0];
                    var email = parts[1].ToLowerInvariant();
                    var name = parts.Length > 2 ? parts[2] : null;
                    return new UserIdentity(userId, email, name, null);
                }
            }
        }

        throw new RpcException(new Status(StatusCode.Unauthenticated, "Authentication required"));
    }
}
