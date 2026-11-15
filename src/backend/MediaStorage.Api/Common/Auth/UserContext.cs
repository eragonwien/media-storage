using System.Security.Claims;
using Grpc.Core;

namespace MediaStorage.Api.Common.Auth;

public class UserContext : IUserContext
{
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
        if (httpContext?.User != null)
        {
            return GetUserIdentity(httpContext.User);
        }

        throw new RpcException(new Status(StatusCode.Unauthenticated, "Authentication required"));
    }
}
