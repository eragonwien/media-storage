using MediaStorage.Shared.Contracts.Admin;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Admin.GetUsers;

public sealed record GetUsersQuery : IQuery<List<UserSummaryDto>>;
