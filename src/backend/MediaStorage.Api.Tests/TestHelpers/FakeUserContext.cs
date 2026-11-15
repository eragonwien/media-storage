using System.Security.Claims;
using Grpc.Core;
using MediaStorage.Api.Auth;

namespace MediaStorage.Api.Tests.TestHelpers;

public class FakeUserContext : IUserContext
{
    public UserIdentity CurrentIdentity { get; set; } = new("test_user_id", "test.user@gmail.com", "Test User", null);

    public UserIdentity GetUserIdentity(ClaimsPrincipal principal) => CurrentIdentity;
    public UserIdentity GetUserIdentity(ServerCallContext context) => CurrentIdentity;
}
