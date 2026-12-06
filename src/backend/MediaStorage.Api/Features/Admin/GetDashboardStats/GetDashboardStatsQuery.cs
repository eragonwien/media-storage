using MediaStorage.Shared.Contracts.Admin;
using MediaStorage.Shared.Cqrs;

namespace MediaStorage.Api.Features.Admin.GetDashboardStats;

public sealed record GetDashboardStatsQuery : IQuery<DashboardStatsDto>;
