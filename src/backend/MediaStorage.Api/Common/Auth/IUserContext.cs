using System.Security.Claims;
using Grpc.Core;

namespace MediaStorage.Api.Common.Auth;

public record UserIdentity(string UserId, string Email, string? DisplayName, string? PictureUrl);

public interface IUserContext
{
    UserIdentity GetUserIdentity(ClaimsPrincipal principal);
    UserIdentity GetUserIdentity(ServerCallContext context);
}
