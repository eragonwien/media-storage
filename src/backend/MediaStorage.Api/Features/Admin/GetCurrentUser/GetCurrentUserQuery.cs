using System.Security.Claims;
using MediaStorage.Shared.Contracts.Admin;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Admin.GetCurrentUser;

public sealed record GetCurrentUserQuery(ClaimsPrincipal? Principal) : IQuery<CurrentUserDto>;
